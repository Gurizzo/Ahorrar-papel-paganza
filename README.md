# Ahorrar-papel-paganza  ༼ つ ◕_◕ ༽つ

Aplicación de consola para Windows que **junta en un solo PDF por mes** todos los comprobantes (facturas, recibos) que se van dejando en una carpeta, por ejemplo una carpeta sincronizada con Google Drive. Así no hace falta imprimir cada comprobante por separado.

Proyecto de 2021–2022, hecho en C# con .NET Framework 4.7.2.

## Qué hace

Cada vez que se ejecuta:

1. Toma todos los archivos de la carpeta de entrada (sin entrar en subcarpetas).
2. Calcula el **mes anterior** a la fecha de hoy (si se corre el 10/12/2026, trabaja con noviembre de 2026).
3. Crea, si no existe, una subcarpeta `aaaa_MM` (por ejemplo `2026_11`) y dentro el archivo `ComprobantesMes_<mes>.pdf`.
4. Si ese PDF del mes ya existía, sus páginas van **primero** y los comprobantes nuevos se agregan al final.
5. **Borra** los archivos de la carpeta de entrada.

Los PDF originales no se guardan: quedan solo dentro del PDF unido.

## Requisitos

- Windows con **.NET Framework 4.7.2** o posterior (viene con Windows 10/11).
- Para compilar: **Visual Studio 2019/2022** (o sus Build Tools) con el paquete de .NET Framework 4.7.2. Las librerías (iTextSharp 5.5.13.2, PDFsharp 1.50, BouncyCastle 1.8.6.1) se bajan de NuGet al compilar.

## Compilar

Desde Visual Studio: abrir `Ahorrar papel paganza.sln` y compilar en **Release**.

Desde la terminal (Developer PowerShell de Visual Studio):

```powershell
msbuild "Ahorrar papel paganza.sln" -t:restore -p:RestorePackagesConfig=true
```

```powershell
msbuild "Ahorrar papel paganza.sln" -p:Configuration=Release -p:SignManifests=false -p:SignAssembly=false
```

El proyecto está configurado para firmar el manifiesto de ClickOnce con un certificado que no está en el repo; por eso, para compilar en otra PC, hay que apagar la firma con esas dos propiedades. El ejecutable queda en `Ahorrar papel paganza\bin\Release\`.

## Cómo usarla

1. Editar `Ahorrar papel paganza.exe.config` (junto al `.exe`) y poner en `DirectorioDeCreacion` la carpeta donde se dejan los PDF:

   ```xml
   <add key="DirectorioDeCreacion" value="C:\Ejemplo\Comprobantes" />
   ```

2. Dejar los PDF del mes en esa carpeta.
3. Ejecutar `Ahorrar papel paganza.exe` (a mano o con el Programador de tareas de Windows, por ejemplo una vez por mes).

> **Atención:** la carpeta de **salida** todavía está fija en el código (`Program.cs`) y apunta a una carpeta de Google Drive en la unidad `G:`. Si esa unidad no existe, la app falla. Para usar otra carpeta hay que cambiar el código y recompilar.

## Limitaciones conocidas

Comprobadas al probarla el 10/12/2026 (ver `CLAUDE.md`):

- **Puede perder páginas.** Cuenta las páginas de cada PDF buscando texto dentro del archivo; con PDF comprimidos (los que generan muchos sistemas actuales) cuenta 0 páginas, no copia nada y **igual borra el original**.
- Si en la carpeta hay un archivo que no es PDF, se corta con error.
- Si la carpeta está vacía y todavía no existe el PDF del mes, se corta con error y deja un PDF vacío; a partir de ahí, las siguientes ejecuciones también fallan hasta borrar a mano ese PDF y el archivo `Respaldo.pdf` que queda en la carpeta principal de salida.

Recomendación: **guardar una copia de los comprobantes** antes de usarla hasta que se corrijan estos puntos.
