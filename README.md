# Unir-PDFs-Drive  ༼ つ ◕_◕ ༽つ

Aplicación de consola para Windows que **junta en un solo PDF por mes** todos los comprobantes (facturas, recibos) que se van dejando en una carpeta, por ejemplo una carpeta sincronizada con Google Drive. Así no hace falta imprimir cada comprobante por separado.

Proyecto de 2021–2022, hecho en C# con .NET Framework 4.7.2.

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

## Requisitos

- Windows con **.NET Framework 4.7.2** o posterior (viene con Windows 10/11).
- Para compilar: **Visual Studio 2019/2022** (o sus Build Tools) con el paquete de .NET Framework 4.7.2. Las librerías (iTextSharp 5.5.13.4, BouncyCastle.Cryptography 2.7.0, PDFsharp 1.50) se bajan de NuGet al compilar.

## Compilar

Desde Visual Studio: abrir `Unir-PDFs-Drive.sln` y compilar en **Release**.

Desde la terminal (Developer PowerShell de Visual Studio):

```powershell
msbuild "Unir-PDFs-Drive.sln" -t:restore -p:RestorePackagesConfig=true
```

```powershell
msbuild "Unir-PDFs-Drive.sln" -p:Configuration=Release -p:SignManifests=false -p:SignAssembly=false
```

El proyecto está configurado para firmar el manifiesto de ClickOnce con un certificado que no está en el repo; por eso, para compilar en otra PC, hay que apagar la firma con esas dos propiedades. El ejecutable queda en `UnirPdfsDrive\bin\Release\`.

Para correr las pruebas automáticas (después de compilar):

```powershell
dotnet test "UnirPdfsDrive.Pruebas\bin\Release\net472\UnirPdfsDrive.Pruebas.dll"
```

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
