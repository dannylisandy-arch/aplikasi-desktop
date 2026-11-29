using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using PdfSharp.Drawing;
using Tesseract;

namespace PDFStudio
{
    internal class OcrResult
    {
        public byte[] Pdf;
        public string Text;
    }

    /// <summary>
    /// OCR dengan Tesseract. Hasilnya PDF berisi gambar halaman + lapisan teks tak terlihat,
    /// sehingga teksnya bisa dicari (Ctrl+F) dan disalin.
    /// </summary>
    internal static class OcrService
    {
        public static string TessdataPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata"); }
        }

        /// <summary>Daftar bahasa yang file .traineddata-nya belum ada. "ind+eng" -> cek ind & eng.</summary>
        public static List<string> MissingLanguages(string lang)
        {
            return lang.Split('+')
                .Where(l => !File.Exists(Path.Combine(TessdataPath, l + ".traineddata")))
                .ToList();
        }

        public static OcrResult Run(byte[] data, string pw, string lang, int dpi, IProgress<string> progress)
        {
            var keep = new List<IDisposable>();
            var text = new StringBuilder();
            try
            {
                using (var engine = new TesseractEngine(TessdataPath, lang, EngineMode.Default))
                using (var pdfium = Util.LoadPdfium(data, pw))
                using (var doc = new PdfSharp.Pdf.PdfDocument())
                {
                    doc.Options.CompressContentStreams = true;
                    // Hampir transparan penuh: tak terlihat, tapi tetap bisa dicari & diseleksi.
                    var invisible = new XSolidBrush(XColor.FromArgb(1, 255, 255, 255));
                    var fonts = new Dictionary<int, XFont>();
                    int n = pdfium.PageCount;

                    for (int i = 0; i < n; i++)
                    {
                        if (progress != null) progress.Report("OCR halaman " + (i + 1) + " dari " + n + " (mohon tunggu)...");
                        var sz = pdfium.PageSizes[i];
                        var page = doc.AddPage();
                        page.Width = XUnit.FromPoint(sz.Width);
                        page.Height = XUnit.FromPoint(sz.Height);

                        using (var raw = Util.RenderPage(pdfium, i, dpi))
                        using (var gray = Util.ToGray(raw))
                        {
                            var ms = new MemoryStream(Util.ToJpeg(gray, 70));
                            keep.Add(ms);
                            var ximg = XImage.FromStream(ms);
                            keep.Add(ximg);
                            double k = sz.Width / gray.Width; // point per pixel

                            using (var gfx = XGraphics.FromPdfPage(page))
                            {
                                gfx.DrawImage(ximg, 0, 0, sz.Width, sz.Height);

                                using (var pix = PixConverter.ToPix(gray))
                                using (var tp = engine.Process(pix))
                                {
                                    text.AppendLine("===== Halaman " + (i + 1) + " =====");
                                    text.AppendLine(tp.GetText());

                                    using (var it = tp.GetIterator())
                                    {
                                        it.Begin();
                                        do
                                        {
                                            Rect r;
                                            if (!it.TryGetBoundingBox(PageIteratorLevel.Word, out r)) continue;
                                            string word = it.GetText(PageIteratorLevel.Word);
                                            if (string.IsNullOrWhiteSpace(word)) continue;
                                            word = word.Trim();

                                            double x = r.X1 * k, y = r.Y1 * k, w = r.Width * k, h = r.Height * k;
                                            if (w <= 0 || h <= 0) continue;

                                            int fs = Math.Max(1, (int)Math.Round(h));
                                            XFont f;
                                            if (!fonts.TryGetValue(fs, out f)) { f = PdfOps.Font(fs); fonts[fs] = f; }
                                            double mw = gfx.MeasureString(word, f).Width;
                                            if (mw <= 0) continue;

                                            var state = gfx.Save();
                                            gfx.TranslateTransform(x, y);
                                            gfx.ScaleTransform(w / mw, 1);
                                            gfx.DrawString(word, f, invisible, 0, 0, XStringFormats.TopLeft);
                                            gfx.Restore(state);
                                        }
                                        while (it.Next(PageIteratorLevel.Word));
                                    }
                                }
                            }
                        }
                    }

                    if (progress != null) progress.Report("Menyimpan hasil OCR...");
                    return new OcrResult { Pdf = PdfOps.ToBytes(doc), Text = text.ToString() };
                }
            }
            finally
            {
                foreach (var d in keep) d.Dispose();
            }
        }
    }
}
