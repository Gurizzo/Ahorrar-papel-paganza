using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MergePDF
{
    /// <summary>
    /// Resultado de una corrida: qué se unió, qué se salteó y si hubo un error.
    /// </summary>
    public class ResultadoDeUnion
    {
        public string RutaPdfDelMes { get; set; }
        public bool SeCreoOActualizo { get; set; }
        public int PaginasTotales { get; set; }
        public List<string> ArchivosUnidos { get; } = new List<string>();
        public List<string> Avisos { get; } = new List<string>();
        public string Error { get; set; }

        public bool HuboError => Error != null;
    }

    /// <summary>
    /// Une en un solo PDF por mes los PDF de la carpeta de entrada.
    ///
    /// Garantías:
    /// - Los archivos que no son PDF, o que no se pueden leer, se saltean, se avisan y no se borran.
    /// - El PDF del mes no se toca hasta que el nuevo está completo y verificado (se escribe en un temporal).
    /// - Si algo falla durante la unión, no se borra ningún archivo de entrada y no queda ningún temporal.
    /// - Si no hay PDF nuevos, no se crea ni se modifica nada.
    /// </summary>
    public class UnidorDePdfs
    {
        /// <summary>Nombre del respaldo que dejaban las versiones anteriores en la carpeta de salida.</summary>
        public const string NombreRespaldoViejo = "Respaldo.pdf";

        public ResultadoDeUnion Unir(string carpetaEntrada, string carpetaSalida, DateTime fecha)
        {
            var resultado = new ResultadoDeUnion();
            DateTime mesDeTrabajo = fecha.AddMonths(-1);
            string carpetaDelMes = Path.Combine(carpetaSalida, mesDeTrabajo.ToString("yyyy_MM"));
            string rutaPdfDelMes = Path.Combine(carpetaDelMes, "ComprobantesMes_" + mesDeTrabajo.Month + ".pdf");
            resultado.RutaPdfDelMes = rutaPdfDelMes;

            if (!Directory.Exists(carpetaEntrada))
            {
                resultado.Error = "No existe la carpeta de entrada: " + carpetaEntrada;
                return resultado;
            }

            List<string> pdfValidos = BuscarPdfValidos(carpetaEntrada, carpetaSalida, resultado);
            if (pdfValidos.Count == 0)
            {
                resultado.Avisos.Add("No hay PDF nuevos para unir: no se creó ni se modificó nada.");
                return resultado;
            }

            var fuentes = new List<string>();
            if (File.Exists(rutaPdfDelMes))
                fuentes.Add(rutaPdfDelMes);
            fuentes.AddRange(pdfValidos);

            Directory.CreateDirectory(carpetaDelMes);
            string rutaTemporal = rutaPdfDelMes + ".tmp";
            try
            {
                int paginasEsperadas = EscribirUnion(fuentes, rutaTemporal);
                int paginasEscritas = ContarPaginas(rutaTemporal);
                if (paginasEscritas != paginasEsperadas)
                    throw new InvalidOperationException(
                        "El PDF unido tiene " + paginasEscritas + " páginas y se esperaban " + paginasEsperadas + ".");

                ReemplazarArchivo(rutaTemporal, rutaPdfDelMes);
                resultado.PaginasTotales = paginasEscritas;
                resultado.SeCreoOActualizo = true;
            }
            catch (Exception ex)
            {
                BorrarSiExiste(rutaTemporal);
                resultado.Error = "No se pudo crear el PDF del mes (" + ex.Message + "). No se borró ningún archivo de entrada.";
                return resultado;
            }

            // Recién ahora, con el PDF del mes guardado, se borran las entradas que se unieron.
            foreach (string pdf in pdfValidos)
            {
                try
                {
                    File.Delete(pdf);
                    resultado.ArchivosUnidos.Add(Path.GetFileName(pdf));
                }
                catch (Exception ex)
                {
                    resultado.ArchivosUnidos.Add(Path.GetFileName(pdf));
                    resultado.Avisos.Add("Se unió " + Path.GetFileName(pdf) + " pero no se pudo borrar (" + ex.Message +
                                         "). Borralo a mano para que no se agregue dos veces.");
                }
            }
            return resultado;
        }

        private static List<string> BuscarPdfValidos(string carpetaEntrada, string carpetaSalida, ResultadoDeUnion resultado)
        {
            var validos = new List<string>();
            bool entradaEsLaSalida = MismaCarpeta(carpetaEntrada, carpetaSalida);
            IEnumerable<FileInfo> archivos = new DirectoryInfo(carpetaEntrada).GetFiles()
                .OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase);

            foreach (FileInfo archivo in archivos)
            {
                if (!string.Equals(archivo.Extension, ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    if (!archivo.Name.EndsWith(".pdf.tmp", StringComparison.OrdinalIgnoreCase))
                        resultado.Avisos.Add("Se salteó " + archivo.Name + ": no es un PDF. Quedó en la carpeta.");
                    continue;
                }

                if (entradaEsLaSalida && string.Equals(archivo.Name, NombreRespaldoViejo, StringComparison.OrdinalIgnoreCase))
                {
                    resultado.Avisos.Add("Se salteó " + archivo.Name + ": es el respaldo que dejaba una versión anterior. " +
                                         "Revisalo y borralo a mano.");
                    continue;
                }

                try
                {
                    ValidarPdf(archivo.FullName);
                    validos.Add(archivo.FullName);
                }
                catch (Exception ex)
                {
                    resultado.Avisos.Add("Se salteó " + archivo.Name + ": no se pudo leer como PDF (" + ex.Message +
                                         "). Quedó en la carpeta.");
                }
            }
            return validos;
        }

        /// <summary>Une las fuentes en <paramref name="rutaDestino"/> y devuelve la cantidad de páginas copiadas.</summary>
        private static int EscribirUnion(List<string> fuentes, string rutaDestino)
        {
            int paginasCopiadas = 0;
            using (var flujo = new FileStream(rutaDestino, FileMode.Create, FileAccess.Write))
            {
                var documento = new Document();
                var copia = new PdfCopy(documento, flujo);
                copia.CloseStream = false;
                documento.Open();
                try
                {
                    foreach (string fuente in fuentes)
                    {
                        var lector = new PdfReader(fuente);
                        try
                        {
                            for (int pagina = 1; pagina <= lector.NumberOfPages; pagina++)
                            {
                                copia.AddPage(copia.GetImportedPage(lector, pagina));
                                paginasCopiadas++;
                            }
                            copia.FreeReader(lector);
                        }
                        finally
                        {
                            lector.Close();
                        }
                    }
                }
                finally
                {
                    if (documento.IsOpen())
                        documento.Close();
                }
            }
            return paginasCopiadas;
        }

        private static void ValidarPdf(string ruta)
        {
            var lector = new PdfReader(ruta);
            try
            {
                if (lector.NumberOfPages < 1)
                    throw new InvalidDataException("no tiene páginas");
                if (lector.IsEncrypted() && !lector.IsOpenedWithFullPermissions)
                    throw new InvalidDataException("está protegido con contraseña");
            }
            finally
            {
                lector.Close();
            }
        }

        private static int ContarPaginas(string ruta)
        {
            var lector = new PdfReader(ruta);
            try
            {
                return lector.NumberOfPages;
            }
            finally
            {
                lector.Close();
            }
        }

        private static void ReemplazarArchivo(string origen, string destino)
        {
            if (File.Exists(destino))
                File.Replace(origen, destino, null);
            else
                File.Move(origen, destino);
        }

        private static void BorrarSiExiste(string ruta)
        {
            try
            {
                if (File.Exists(ruta))
                    File.Delete(ruta);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static bool MismaCarpeta(string a, string b)
        {
            string normalizarRuta(string ruta) =>
                Path.GetFullPath(ruta).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return string.Equals(normalizarRuta(a), normalizarRuta(b), StringComparison.OrdinalIgnoreCase);
        }
    }
}
