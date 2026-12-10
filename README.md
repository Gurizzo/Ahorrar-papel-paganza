# Unir-PDFs-Drive  ༼ つ ◕_◕ ༽つ

Aplicación de consola para Windows que **junta en un solo PDF por mes** todos los comprobantes (facturas, recibos) que se van dejando en una carpeta, por ejemplo una carpeta sincronizada con Google Drive. Así no hace falta imprimir cada comprobante por separado.

Proyecto de 2021–2022, hecho en C# con .NET Framework 4.7.2.

[![CI](https://github.com/Gurizzo/Unir-PDFs-Drive/actions/workflows/ci.yml/badge.svg)](https://github.com/Gurizzo/Unir-PDFs-Drive/actions/workflows/ci.yml)

## Demo

Las dos demos hacen lo mismo con datos inventados: tres PDF de ejemplo en una unidad `G:` de prueba se unen en `2026_11\ComprobantesMes_11.pdf` y se borran de la carpeta de entrada.

### Con IA (versión actual)

![Demo con IA: tres comprobantes de ejemplo se unen en el PDF del mes y la app avisa qué unió](docs/demo.gif)

**Descargar:** [UnirPdfsDrive-v1.0.1.zip](https://github.com/Gurizzo/Unir-PDFs-Drive/releases/latest/download/UnirPdfsDrive-v1.0.1.zip) (en la [página de Releases](https://github.com/Gurizzo/Unir-PDFs-Drive/releases)). Se descomprime en cualquier carpeta, se edita `UnirPdfsDrive.exe.config` con las carpetas propias (ver [Cómo usarla](#cómo-usarla)) y se ejecuta `UnirPdfsDrive.exe`. No necesita instalación.

### Sin IA (versión original, 2022)

![Demo sin IA: el código original une los tres comprobantes de ejemplo sin mostrar ningún mensaje](docs/demo-sin-ia.gif)

El código original de la rama [`codigo-sin-ia-legacy`](https://github.com/Gurizzo/Unir-PDFs-Drive/tree/codigo-sin-ia-legacy) no muestra mensajes y la carpeta de salida está fija en `G:\Mi unidad\Facturas`.

**Descargar:** [UnirPdfsDrive-sin-ia.zip](https://github.com/Gurizzo/Unir-PDFs-Drive/releases/download/sin-ia/UnirPdfsDrive-sin-ia.zip) (Release [Versión original (sin IA)](https://github.com/Gurizzo/Unir-PDFs-Drive/releases/tag/sin-ia)). Es el mismo código original; solo se cambiaron el ícono y el nombre (ejecutable y metadatos). **Es solo para comparar**: tiene el error que podía borrar PDF sin copiarlos (corregido en v1.0.0), así que hay que usarla únicamente con copias de prueba.

## Qué hace

Cada vez que se ejecuta:

1. Toma los PDF de la carpeta de entrada (sin entrar en subcarpetas). Los archivos que no son PDF, o los PDF que no se pueden leer (vacíos, dañados o protegidos con contraseña), se saltean con un aviso y **quedan en la carpeta**.
2. Si no hay ningún PDF nuevo, no hace nada.
3. Calcula el **mes anterior** a la fecha de hoy (si se corre el 10/12/2026, trabaja con noviembre de 2026).
4. En la carpeta de salida crea, si no existe, una subcarpeta `aaaa_MM` (por ejemplo `2026_11`) y dentro el archivo `ComprobantesMes_<mes>.pdf`.
5. Si ese PDF del mes ya existía, sus páginas van **primero** y los comprobantes nuevos se agregan al final.
6. Cuando el PDF del mes quedó guardado y verificado (tiene todas las páginas), **borra** los PDF que unió. Si algo falla, no borra nada y el PDF del mes queda como estaba.

Los PDF originales no se guardan aparte: quedan solo dentro del PDF unido.

Al terminar muestra qué unió y qué salteó. Código de salida: `0` todo bien, `1` terminó pero salteó archivos, `2` error (no se borró nada).

## Temas que trabaja

**Desde el código original (2021–2022)**

- **Unir PDF con iTextSharp 5**: `PdfReader`, `PdfCopy` y `Document` para copiar las páginas de varios PDF a uno nuevo. Hoy está en `UnidorDePdfs.EscribirUnion` ([`UnirPdfsDrive/UnidorDePdfs.cs`](UnirPdfsDrive/UnidorDePdfs.cs)).
- **Archivos y carpetas con `System.IO`**: listar los archivos de la carpeta de entrada, crear la subcarpeta del mes y borrar los PDF ya unidos (`Directory`, `File`, `FileInfo`), en `UnidorDePdfs.Unir`.
- **Configuración con `App.config`**: las carpetas se leen con `ConfigurationManager.AppSettings` en [`UnirPdfsDrive/Program.cs`](UnirPdfsDrive/Program.cs); el archivo es [`UnirPdfsDrive/App.config`](UnirPdfsDrive/App.config) (junto al `.exe` se llama `UnirPdfsDrive.exe.config`).
- **Fechas**: el mes anterior con `DateTime.AddMonths(-1)` y el nombre de carpeta `aaaa_MM` con `ToString("yyyy_MM")`, en `UnidorDePdfs.Unir`.
- **Paquetes NuGet con `packages.config`** en un proyecto de .NET Framework de estilo viejo ([`UnirPdfsDrive/packages.config`](UnirPdfsDrive/packages.config)).

**Sumado después (con IA, desde el 10/12/2026)**

- **Lógica separada de la consola**: la clase `UnidorDePdfs` recibe carpetas y fecha (sin rutas fijas) y devuelve un `ResultadoDeUnion` con lo unido y los avisos, para poder probarla.
- **Escritura segura**: el PDF del mes se arma en un `.tmp`, se cuentan sus páginas con `PdfReader.NumberOfPages` y recién entonces se reemplaza con `File.Replace` / `File.Move` y se borran las entradas (`UnidorDePdfs.EscribirUnion`, `ReemplazarArchivo`).
- **Validación de entradas**: los archivos que no son PDF, vacíos, dañados o con contraseña se saltean con aviso (`UnidorDePdfs.BuscarPdfValidos`, `ValidarPdf`).
- **Códigos de salida**: `Main` devuelve `0`, `1` o `2` según el resultado ([`UnirPdfsDrive/Program.cs`](UnirPdfsDrive/Program.cs)).
- **Pruebas automáticas con MSTest**: 10 pruebas que generan PDF inventados en una carpeta temporal ([`UnirPdfsDrive.Pruebas/PruebasUnidorDePdfs.cs`](UnirPdfsDrive.Pruebas/PruebasUnidorDePdfs.cs)), en un proyecto de estilo SDK que convive con el proyecto viejo en la misma solución.
- **CI con GitHub Actions**: restaura, compila con MSBuild y corre las pruebas en cada push y PR ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)).
- **Ícono generado por script**: SVG hecho a mano convertido a `.ico` multi-tamaño con Python, ffmpeg y un navegador sin ventana ([`assets/generar-icono.py`](assets/generar-icono.py)).
- **Release y licencia**: `.zip` listo para usar en los Releases y licencia AGPL-3.0 por usar iTextSharp 5.

## Requisitos

- Windows con **.NET Framework 4.7.2** o posterior (viene con Windows 10/11).
- Para compilar: **Visual Studio 2019/2022** (o sus Build Tools) con el paquete de .NET Framework 4.7.2. Las librerías (iTextSharp 5.5.13.4, BouncyCastle.Cryptography 2.7.0) se bajan de NuGet al compilar.

## Compilar

Desde Visual Studio: abrir `Unir-PDFs-Drive.sln` y compilar en **Release**.

Desde la terminal (Developer PowerShell de Visual Studio):

```powershell
msbuild "Unir-PDFs-Drive.sln" -t:restore -p:RestorePackagesConfig=true
```

```powershell
msbuild "Unir-PDFs-Drive.sln" -p:Configuration=Release
```

El ejecutable queda en `UnirPdfsDrive\bin\Release\`.

Para correr las pruebas automáticas (después de compilar):

```powershell
dotnet test "UnirPdfsDrive.Pruebas\bin\Release\net472\UnirPdfsDrive.Pruebas.dll"
```

El CI de GitHub Actions corre estos mismos tres comandos en cada push y PR a `master`.

## Cómo usarla

1. Editar `UnirPdfsDrive.exe.config` (junto al `.exe`):
   - `DirectorioDeCreacion`: la carpeta donde se dejan los PDF.
   - `DirectorioDeSalida`: la carpeta donde se crean las subcarpetas `aaaa_MM` con el PDF de cada mes. Puede ser la misma.

   ```xml
   <add key="DirectorioDeCreacion" value="C:\Ejemplo\Comprobantes" />
   <add key="DirectorioDeSalida" value="C:\Ejemplo\Comprobantes" />
   ```

2. Dejar los PDF del mes en esa carpeta.
3. Ejecutar `UnirPdfsDrive.exe` (a mano o con el Programador de tareas de Windows, por ejemplo una vez por mes).

## Limitaciones conocidas

- Une solo los PDF del nivel superior de la carpeta de entrada; no entra en subcarpetas.
- Todos los comprobantes que se unen van al PDF del **mes anterior**, sin importar la fecha de cada comprobante.
- Los PDF protegidos con contraseña se saltean (quedan en la carpeta con un aviso).
- Si quedó un `Respaldo.pdf` de una versión anterior en la carpeta, se saltea con un aviso: revisarlo y borrarlo a mano.
- Usa iTextSharp 5, que está discontinuado y tiene licencia AGPL.

## Código original (sin IA)

La rama [`codigo-sin-ia-legacy`](https://github.com/Gurizzo/Unir-PDFs-Drive/tree/codigo-sin-ia-legacy) tiene el código tal como lo escribió el autor, sin IA: es el último commit del 13/02/2022 (el mismo de la etiqueta `v0.1.0`). En esa versión la app se llamaba "Ahorrar papel" y todo estaba en un solo `Program.cs`: la carpeta de entrada se leía de `App.config` y la de salida estaba fija en el código (`G:\Mi unidad\Facturas`).

Desde el 10/12/2026, con IA, se renombró el proyecto a Unir-PDFs-Drive, se corrigió la pérdida de PDF (incluidos los PDF con compresión completa), se separó la lógica en `UnidorDePdfs` y se sumaron pruebas, CI, licencia, ícono propio, demo y Releases.

## Licencia

[GNU AGPL v3.0](LICENSE). La app usa y redistribuye en el `.zip` del Release [iTextSharp 5.5.13.4](https://www.nuget.org/packages/iTextSharp/5.5.13.4) (AGPL) y [BouncyCastle.Cryptography 2.7.0](https://www.nuget.org/packages/BouncyCastle.Cryptography/2.7.0) (MIT).

El ícono es un diseño propio, hecho a mano en [`assets/icono.svg`](assets/icono.svg); no usa recursos de terceros.
