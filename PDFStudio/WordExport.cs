using System;
using System.IO;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace PDFStudio
{
    /// <summary>
    /// PDF -> Word (.docx). Halaman yang punya teks diambil teksnya (bisa diedit di Word).
    /// Halaman tanpa teks (hasil scan) dimasukkan sebagai gambar; jalankan OCR dulu bila ingin teksnya.
    /// </summary>
    internal static class WordExport
    {
        private const long EmuPerInch = 914400;

        public static int Export(byte[] data, string pw, string outFile, bool alwaysAddImage, IProgress<string> progress)
        {
            int imagePages = 0;
            using (var pdf = Util.LoadPdfium(data, pw))
            using (var wd = WordprocessingDocument.Create(outFile, WordprocessingDocumentType.Document))
            {
                var main = wd.AddMainDocumentPart();
                main.Document = new Document(new Body());
                var body = main.Document.Body;
                int n = pdf.PageCount;

                for (int i = 0; i < n; i++)
                {
                    if (progress != null) progress.Report("Konversi ke Word: halaman " + (i + 1) + " dari " + n + "...");
                    string text = Clean(pdf.GetPdfText(i));
                    bool hasText = text.Trim().Length >= 3;

                    if (!hasText || alwaysAddImage)
                    {
                        AddPageImage(main, body, pdf, i);
                        imagePages++;
                    }
                    if (hasText)
                    {
                        foreach (string line in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                            body.Append(new Paragraph(new Run(new Text(line) { Space = SpaceProcessingModeValues.Preserve })));
                    }
                    if (i < n - 1)
                        body.Append(new Paragraph(new Run(new Break { Type = BreakValues.Page })));
                }
                main.Document.Save();
            }
            return imagePages;
        }

        /// <summary>Hapus karakter kontrol yang tidak boleh ada di XML Word.</summary>
        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
                if (c == '\t' || c == '\n' || c == '\r' || c >= ' ') sb.Append(c);
            return sb.ToString();
        }

        private static void AddPageImage(MainDocumentPart main, Body body, PdfiumViewer.PdfDocument pdf, int page)
        {
            byte[] jpg;
            System.Drawing.SizeF sz = pdf.PageSizes[page];
            using (var bmp = Util.RenderPage(pdf, page, 150)) jpg = Util.ToJpeg(bmp, 80);

            var part = main.AddImagePart(ImagePartType.Jpeg);
            using (var ms = new MemoryStream(jpg)) part.FeedData(ms);
            string relId = main.GetIdOfPart(part);

            // Lebar maksimal 6,3 inci (area tulis A4), tinggi maksimal 9 inci.
            double wIn = sz.Width / 72.0, hIn = sz.Height / 72.0;
            double k = Math.Min(1.0, Math.Min(6.3 / wIn, 9.0 / hIn));
            long cx = (long)(wIn * k * EmuPerInch), cy = (long)(hIn * k * EmuPerInch);
            uint id = (uint)(page + 1);

            var drawing = new Drawing(
                new DW.Inline(
                    new DW.Extent { Cx = cx, Cy = cy },
                    new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
                    new DW.DocProperties { Id = id, Name = "Halaman " + id },
                    new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                    new A.Graphic(
                        new A.GraphicData(
                            new PIC.Picture(
                                new PIC.NonVisualPictureProperties(
                                    new PIC.NonVisualDrawingProperties { Id = 0U, Name = "hal" + id + ".jpg" },
                                    new PIC.NonVisualPictureDrawingProperties()),
                                new PIC.BlipFill(
                                    new A.Blip { Embed = relId, CompressionState = A.BlipCompressionValues.Print },
                                    new A.Stretch(new A.FillRectangle())),
                                new PIC.ShapeProperties(
                                    new A.Transform2D(
                                        new A.Offset { X = 0L, Y = 0L },
                                        new A.Extents { Cx = cx, Cy = cy }),
                                    new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle }))
                        ) { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" })
                ) { DistanceFromTop = 0U, DistanceFromBottom = 0U, DistanceFromLeft = 0U, DistanceFromRight = 0U });

            body.Append(new Paragraph(new Run(drawing)));
        }
    }
}
