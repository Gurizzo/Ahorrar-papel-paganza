using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using MergePDF;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Path = System.IO.Path;

namespace UnirPdfsDrive.Pruebas
{
    [TestClass]
    public class PruebasUnidorDePdfs
    {
        // Se corre "el 10/12/2026", así que el mes de trabajo es noviembre de 2026.
        private static readonly DateTime Fecha = new DateTime(2026, 12, 10);

        private string _raiz;
        private string RutaDelMes => Path.Combine(_raiz, "2026_11", "ComprobantesMes_11.pdf");

        [TestInitialize]
        public void Preparar()
        {
            _raiz = Path.Combine(Path.GetTempPath(), "unir-pdfs-pruebas-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_raiz);
        }

        [TestCleanup]
        public void Limpiar()
        {
            if (Directory.Exists(_raiz))
                Directory.Delete(_raiz, true);
        }

        [TestMethod]
        public void DosPdfSinPdfDelMes_CreaElPdfConTodasLasPaginasEnOrden()
        {
            CrearPdf(Path.Combine(_raiz, "a.pdf"), "A", 1);
            CrearPdf(Path.Combine(_raiz, "b.pdf"), "B", 2);

            ResultadoDeUnion resultado = Unir();

            Assert.IsFalse(resultado.HuboError, resultado.Error);
            CollectionAssert.AreEqual(new[] { "A1", "B1", "B2" }, LeerPaginas(RutaDelMes));
            CollectionAssert.AreEqual(new string[0], ArchivosDeEntrada());
        }

        [TestMethod]
        public void PdfNuevoConPdfDelMesExistente_PoneLasPaginasViejasPrimero()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaDelMes));
            CrearPdf(RutaDelMes, "V", 3);
            CrearPdf(Path.Combine(_raiz, "nuevo.pdf"), "N", 1);

            ResultadoDeUnion resultado = Unir();

            Assert.IsFalse(resultado.HuboError, resultado.Error);
            CollectionAssert.AreEqual(new[] { "V1", "V2", "V3", "N1" }, LeerPaginas(RutaDelMes));
            CollectionAssert.AreEqual(new string[0], ArchivosDeEntrada());
            Assert.IsFalse(File.Exists(RutaDelMes + ".tmp"));
        }

        [TestMethod]
        public void EntradaVaciaConPdfDelMes_NoTocaElPdf()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaDelMes));
            CrearPdf(RutaDelMes, "V", 2);
            byte[] antes = File.ReadAllBytes(RutaDelMes);

            ResultadoDeUnion resultado = Unir();

            Assert.IsFalse(resultado.HuboError, resultado.Error);
            Assert.IsFalse(resultado.SeCreoOActualizo);
            CollectionAssert.AreEqual(antes, File.ReadAllBytes(RutaDelMes));
        }

        [TestMethod]
        public void EntradaVaciaSinPdfDelMes_NoCreaNada()
        {
            ResultadoDeUnion resultado = Unir();

            Assert.IsFalse(resultado.HuboError, resultado.Error);
            Assert.IsFalse(resultado.SeCreoOActualizo);
            Assert.AreEqual(0, Directory.GetFileSystemEntries(_raiz).Length);
        }

        [TestMethod]
        public void ArchivoQueNoEsPdf_SeSalteaYSeAvisaSinDejarRespaldo()
        {
            File.WriteAllText(Path.Combine(_raiz, "notas.txt"), "texto de prueba");
            File.WriteAllBytes(Path.Combine(_raiz, "vacio.pdf"), new byte[0]);
            CrearPdf(Path.Combine(_raiz, "a.pdf"), "A", 1);

            ResultadoDeUnion resultado = Unir();

            Assert.IsFalse(resultado.HuboError, resultado.Error);
            CollectionAssert.AreEqual(new[] { "A1" }, LeerPaginas(RutaDelMes));
            CollectionAssert.AreEqual(new[] { "notas.txt", "vacio.pdf" }, ArchivosDeEntrada());
            Assert.AreEqual(2, resultado.Avisos.Count(a => a.StartsWith("Se salteó")));
            Assert.IsFalse(File.Exists(Path.Combine(_raiz, UnidorDePdfs.NombreRespaldoViejo)));
        }

        [TestMethod]
        public void RespaldoViejoColgado_NoTrancaLaCorridaYNoSeDuplica()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaDelMes));
            CrearPdf(RutaDelMes, "V", 1);
            CrearPdf(Path.Combine(_raiz, UnidorDePdfs.NombreRespaldoViejo), "V", 1);
            CrearPdf(Path.Combine(_raiz, "nuevo.pdf"), "N", 1);

            ResultadoDeUnion resultado = Unir();

            Assert.IsFalse(resultado.HuboError, resultado.Error);
            CollectionAssert.AreEqual(new[] { "V1", "N1" }, LeerPaginas(RutaDelMes));
            CollectionAssert.AreEqual(new[] { UnidorDePdfs.NombreRespaldoViejo }, ArchivosDeEntrada());
        }

        [TestMethod]
        public void PdfConCompresionCompleta_CopiaTodasLasPaginas()
        {
            CrearPdf(Path.Combine(_raiz, "comprimido.pdf"), "C", 3, compresionCompleta: true);
            CrearPdf(Path.Combine(_raiz, "normal.pdf"), "D", 1);

            ResultadoDeUnion resultado = Unir();

            Assert.IsFalse(resultado.HuboError, resultado.Error);
            CollectionAssert.AreEqual(new[] { "C1", "C2", "C3", "D1" }, LeerPaginas(RutaDelMes));
            CollectionAssert.AreEqual(new string[0], ArchivosDeEntrada());
        }

        [TestMethod]
        public void FallaAlUnir_NoBorraEntradasNiTocaElPdfDelMes()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaDelMes));
            CrearPdf(RutaDelMes, "V", 1);
            byte[] antes = File.ReadAllBytes(RutaDelMes);
            CrearPdf(Path.Combine(_raiz, "a.pdf"), "A", 1);

            ResultadoDeUnion resultado;
            // El PDF del mes bloqueado hace que falle la lectura durante la unión.
            using (new FileStream(RutaDelMes, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                resultado = Unir();
            }

            Assert.IsTrue(resultado.HuboError);
            CollectionAssert.AreEqual(new[] { "a.pdf" }, ArchivosDeEntrada());
            CollectionAssert.AreEqual(antes, File.ReadAllBytes(RutaDelMes));
            Assert.IsFalse(File.Exists(RutaDelMes + ".tmp"));
        }

        [TestMethod]
        public void CarpetaDeSalidaDistinta_EscribeAhi()
        {
            string entrada = Path.Combine(_raiz, "entrada");
            string salida = Path.Combine(_raiz, "salida");
            Directory.CreateDirectory(entrada);
            CrearPdf(Path.Combine(entrada, "a.pdf"), "A", 1);

            ResultadoDeUnion resultado = new UnidorDePdfs().Unir(entrada, salida, Fecha);

            Assert.IsFalse(resultado.HuboError, resultado.Error);
            CollectionAssert.AreEqual(new[] { "A1" },
                LeerPaginas(Path.Combine(salida, "2026_11", "ComprobantesMes_11.pdf")));
            Assert.AreEqual(0, Directory.GetFiles(entrada).Length);
        }

        [TestMethod]
        public void CorridaEnEnero_UsaDiciembreDelAnioAnterior()
        {
            CrearPdf(Path.Combine(_raiz, "a.pdf"), "A", 1);

            ResultadoDeUnion resultado = new UnidorDePdfs().Unir(_raiz, _raiz, new DateTime(2027, 1, 5));

            Assert.IsFalse(resultado.HuboError, resultado.Error);
            Assert.IsTrue(File.Exists(Path.Combine(_raiz, "2026_12", "ComprobantesMes_12.pdf")));
        }

        private ResultadoDeUnion Unir() => new UnidorDePdfs().Unir(_raiz, _raiz, Fecha);

        private string[] ArchivosDeEntrada() =>
            Directory.GetFiles(_raiz).Select(Path.GetFileName).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();

        internal static void CrearPdf(string ruta, string prefijo, int paginas, bool compresionCompleta = false)
        {
            using (var flujo = new FileStream(ruta, FileMode.Create))
            {
                var documento = new Document();
                PdfWriter escritor = PdfWriter.GetInstance(documento, flujo);
                if (compresionCompleta)
                    escritor.SetFullCompression();
                documento.Open();
                for (int i = 1; i <= paginas; i++)
                {
                    if (i > 1)
                        documento.NewPage();
                    documento.Add(new Paragraph(prefijo + i));
                }
                documento.Close();
            }
        }

        internal static string[] LeerPaginas(string ruta)
        {
            var lector = new PdfReader(ruta);
            try
            {
                var textos = new List<string>();
                for (int i = 1; i <= lector.NumberOfPages; i++)
                    textos.Add(PdfTextExtractor.GetTextFromPage(lector, i).Trim());
                return textos.ToArray();
            }
            finally
            {
                lector.Close();
            }
        }
    }
}
