using System;
using System.Configuration;

namespace MergePDF
{
    class Program
    {
        // Códigos de salida: 0 = todo bien, 1 = terminó pero salteó archivos, 2 = error (no se borró nada).
        static int Main(string[] args)
        {
            string carpetaEntrada = ConfigurationManager.AppSettings["DirectorioDeCreacion"];
            string carpetaSalida = ConfigurationManager.AppSettings["DirectorioDeSalida"];

            if (string.IsNullOrWhiteSpace(carpetaEntrada) || string.IsNullOrWhiteSpace(carpetaSalida))
            {
                Console.Error.WriteLine("Falta configurar DirectorioDeCreacion o DirectorioDeSalida en UnirPdfsDrive.exe.config.");
                return 2;
            }

            ResultadoDeUnion resultado;
            try
            {
                resultado = new UnidorDePdfs().Unir(carpetaEntrada, carpetaSalida, DateTime.Now);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Error inesperado: " + ex.Message + ". No se borró ningún archivo de entrada.");
                return 2;
            }

            foreach (string aviso in resultado.Avisos)
                Console.WriteLine("Aviso: " + aviso);

            if (resultado.HuboError)
            {
                Console.Error.WriteLine("Error: " + resultado.Error);
                return 2;
            }

            if (resultado.SeCreoOActualizo)
                Console.WriteLine("Listo: " + resultado.RutaPdfDelMes + " (" + resultado.PaginasTotales + " páginas). Archivos unidos (" +
                                  resultado.ArchivosUnidos.Count + "): " + string.Join(", ", resultado.ArchivosUnidos));

            bool salteoArchivos = resultado.Avisos.Exists(a => a.StartsWith("Se salteó") || a.Contains("no se pudo borrar"));
            return salteoArchivos ? 1 : 0;
        }
    }
}
