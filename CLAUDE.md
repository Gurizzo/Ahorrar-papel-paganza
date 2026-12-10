# CLAUDE.md — Unir-PDFs-Drive

Reglas generales en `~/.claude/CLAUDE.md`. Este archivo cuenta lo propio de este repo.

## Qué es
App de consola (C#, .NET Framework 4.7.2, proyecto de estilo viejo con `packages.config`) que une en un solo PDF por mes los comprobantes que se dejan en una carpeta (pensada para una carpeta de Google Drive). Repo **público**, de 2021–2022, sin cambios desde el 13/02/2022.

Flujo de `Program.Main` → `MergePDF(List<string>)`:
1. Lee todos los archivos (nivel superior) de `DirectorioDeCreacion` (`App.config`).
2. Mes de trabajo = `DateTime.Now.AddMonths(-1)`; carpeta `aaaa_MM`, archivo `ComprobantesMes_<M>.pdf`.
3. Si el PDF del mes existe, lo copia a `Respaldo.pdf` (en la carpeta raíz de salida) y lo pone primero en la lista.
4. Une todo con iTextSharp (`PdfCopy`) y **borra todos los archivos** de la carpeta de entrada.

## Estructura
- `Unir-PDFs-Drive.sln` — solución.
- `UnirPdfsDrive/Program.cs` — todo el código (namespace `MergePDF`).
- `UnirPdfsDrive/App.config` — clave `DirectorioDeCreacion` (carpeta de entrada).
- `UnirPdfsDrive/packages.config` — iTextSharp 5.5.13.2, PDFsharp 1.50.5147, BouncyCastle 1.8.6.1.
- `1606572206558.ico` — ícono (está repetido en la raíz y en el proyecto).

## Compilar
Con MSBuild de Visual Studio 2022 (`C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe`):

```powershell
msbuild "Unir-PDFs-Drive.sln" -t:restore -p:RestorePackagesConfig=true
msbuild "Unir-PDFs-Drive.sln" -p:Configuration=Release -p:SignManifests=false -p:SignAssembly=false
```

- Sin `SignManifests=false` **y** `SignAssembly=false` falla con `MSB3323`: el `.csproj` pide firmar el manifiesto ClickOnce con un certificado (`.pfx`) que no está en el repo ni en el almacén de certificados. No subir nunca ese `.pfx`.
- `dotnet build` no sirve (proyecto viejo de .NET Framework con `packages.config`).
- `packages/`, `bin/` y `obj/` están en `.gitignore`.

## Pruebas
**No tiene pruebas automáticas.** Se prueba a mano.

La carpeta de salida está fija en `Program.cs` en la unidad `G:`. Para probar sin tocar datos reales, montar una `G:` falsa con `subst` apuntando a una carpeta temporal, copiar `bin\Release` a otra carpeta y correr el `.exe` con la configuración por defecto (que apunta a la misma carpeta raíz de `G:`):

```powershell
subst G: C:\Temp\prueba-gdrive   # crear antes la carpeta y la subcarpeta de Facturas que usa Program.cs
# ... dejar PDF de prueba, correr el .exe, revisar el resultado ...
subst G: /D
```

Para revisar el resultado se puede cargar `itextsharp.dll` desde PowerShell 5.1 (`Add-Type`) y usar `PdfReader.NumberOfPages` y `PdfTextExtractor.GetTextFromPage`. Usar PDF inventados, nunca comprobantes reales.

### Resultado de la prueba del 10/12/2026 (PC, Windows 11, VS 2022)
Compilación Release OK (con las dos propiedades de arriba). Corridas con PDF de prueba sin comprimir y uno con compresión completa:

| Caso | Resultado |
|---|---|
| 2 PDF (1 y 2 páginas), sin PDF del mes previo | OK: `2026_11/ComprobantesMes_11.pdf` con 3 páginas en orden; entrada vaciada |
| 1 PDF nuevo con PDF del mes ya existente | OK: 4 páginas, las viejas primero |
| Entrada vacía, con PDF del mes existente | OK: el PDF queda igual |
| Entrada vacía, sin PDF del mes | **Falla** (`The document has no pages`) y deja un PDF de 0 bytes |
| Archivo `.txt` en la entrada (o el PDF de 0 bytes anterior) | **Falla** (`PDF header signature not found`) y deja `Respaldo.pdf` |
| Corrida siguiente con `Respaldo.pdf` colgado | **Falla** siempre (`File.Copy` sin sobrescribir) hasta borrarlo a mano |
| PDF con compresión completa (object streams) | **Pierde datos**: se copian 0 páginas de ese PDF y el original se borra igual |

## Decisiones
- El 10/12/2026 el repo pasó a llamarse Unir-PDFs-Drive: solución `Unir-PDFs-Drive.sln`, proyecto y ejecutable `UnirPdfsDrive` (`RootNamespace` `UnirPdfsDrive`). El namespace del código sigue siendo `MergePDF` para no renombrar código existente.
- La entrada se configura en `App.config`; la salida quedó fija en el código (el README de 2021 ya prometía una interfaz para elegir carpetas, nunca se hizo).
- `Respaldo.pdf` se escribe en la carpeta raíz de salida; solo se borra solo si la carpeta de entrada es esa misma carpeta (como en la configuración por defecto).

## Pendientes
- **Bug de pérdida de datos:** `TotalPageCount` cuenta páginas con una regex sobre el archivo crudo. Cambiarlo por `reader.NumberOfPages` y no borrar la entrada si algo falló.
- Ignorar los archivos que no sean `.pdf` y no crear el PDF si no hay páginas.
- Usar `File.Copy(..., true)` o un archivo temporal para el respaldo, y borrarlo al terminar.
- Sacar la ruta de salida y la de `Respaldo.pdf` a `App.config`.
- Código muerto: la sobrecarga `MergePDF(string, string)` (ruta fija a `D:`), el `using PdfSharp` (PDFsharp no se usa) y `mesActual.AddYears(-1)` (no hace nada; `AddMonths(-1)` ya resuelve enero).
- El `.csproj` todavía tiene la configuración de firma ClickOnce (`ManifestKeyFile`, `ManifestCertificateThumbprint`, `SignManifests`, `SignAssembly`); conviene limpiarla. (`PublishUrl` ya quedó genérico: `publish\`.)
- Dependencias viejas: BouncyCastle 1.8.6.1 tiene 4 avisos de vulnerabilidad moderada (NU1902) e iTextSharp 5 está discontinuado (AGPL). Si se arregla, evaluar migrar.
- Pruebas automáticas propuestas (requieren separar la lógica de las rutas fijas): proyecto de pruebas (MSTest/xUnit) que genere PDF en una carpeta temporal y verifique orden y cantidad de páginas, agregado a un PDF existente, PDF comprimido, entrada vacía, archivo no PDF y cambio de año (correr en enero → carpeta de diciembre del año anterior).
- No hay Release, `docs/demo.gif` ni modo demo para el portfolio.
