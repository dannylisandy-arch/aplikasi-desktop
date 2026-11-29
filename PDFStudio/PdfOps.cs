using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using PdfSharp.Pdf.Security;

namespace PDFStudio
{
    public enum RasterMode { Gray, BlackWhite, Color, Auto }

    internal class RasterResult
    {
        public byte[] Data;
        public int Dpi;
        public int PhotoPages;
        public int Attempts;
        public bool TargetMet;
    }

    /// <summary>Satu penggantian: tutup putih area lama, tulis teks baru.</summary>
    internal class ReplaceOp
    {
        public XRect White;
        public XRect TextRect;
        public string Text;
        public double Size;
        public Color Color;
        public string Family;
        public bool Bold;
        public int Align;
    }

    internal class PdfMeta
    {
        public string Title, Author, Subject, Keywords, Creator, Producer;
        public DateTime Created, Modified;
        public int Version, Pages;
        public bool HasXmp;
    }

    /// <summary>Semua operasi PDF. Input & output berupa byte[] (semua di memori, tanpa file sementara).</summary>
    internal static class PdfOps
    {
        // ---------- dasar ----------

        public static PdfDocument Open(byte[] data, string password, PdfDocumentOpenMode mode)
        {
            var ms = new MemoryStream(data, false);
            return string.IsNullOrEmpty(password)
                ? PdfReader.Open(ms, mode)
                : PdfReader.Open(ms, password, mode);
        }

        public static byte[] ToBytes(PdfDocument doc)
        {
            return ToBytes(doc, true);
        }

        /// <summary>
        /// stamp = true: "Aplikasi pembuat" diisi PDF Studio (bila kosong / masih tertulis PDFsharp,
        /// pembuat asli seperti Word / CamScanner tetap dipertahankan) dan tanggal diubah = sekarang.
        /// stamp = false dipakai untuk "Hapus SEMUA metadata".
        /// </summary>
        public static byte[] ToBytes(PdfDocument doc, bool stamp)
        {
            if (stamp)
            {
                string creator = doc.Info.Creator ?? "";
                if (creator.Length == 0 || creator.StartsWith("PDFsharp", StringComparison.OrdinalIgnoreCase))
                    doc.Info.Creator = AppInfo.Title + " - " + AppInfo.Credit;
                doc.Info.ModificationDate = DateTime.Now;
            }
            using (var ms = new MemoryStream())
            {
                doc.Save(ms, false);
                return ms.ToArray();
            }
        }

        public static XFont Font(double size, bool bold = false)
        {
            return Font("Arial", size, bold);
        }

        public static XFont Font(string family, double size, bool bold)
        {
            return new XFont(string.IsNullOrEmpty(family) ? "Arial" : family, size,
                bold ? XFontStyle.Bold : XFontStyle.Regular, new XPdfFontOptions(PdfFontEncoding.Unicode));
        }

        private static XColor ToX(Color c, int alpha = 255)
        {
            return XColor.FromArgb(alpha, c.R, c.G, c.B);
        }

        /// <summary>Gambar -> stream PNG (transparansi & 1-bit hitam putih tetap terjaga) untuk XImage.FromStream.</summary>
        private static MemoryStream ImageToStream(Image image)
        {
            var ms = new MemoryStream();
            image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            ms.Position = 0;
            return ms;
        }

        // ---------- halaman ----------

        public static byte[] Rotate(byte[] data, string pw, IEnumerable<int> pages, int degrees)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            {
                foreach (int i in pages)
                {
                    var p = doc.Pages[i];
                    p.Rotate = ((p.Rotate + degrees) % 360 + 360) % 360;
                }
                return ToBytes(doc);
            }
        }

        public static byte[] DeletePages(byte[] data, string pw, IList<int> pages)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            {
                if (pages.Distinct().Count() >= doc.PageCount)
                    throw new InvalidOperationException("Tidak bisa menghapus semua halaman.");
                foreach (int i in pages.Distinct().OrderByDescending(x => x))
                    doc.Pages.RemoveAt(i);
                return ToBytes(doc);
            }
        }

        public static byte[] ExtractPages(byte[] data, string pw, IList<int> pages)
        {
            using (var src = Open(data, pw, PdfDocumentOpenMode.Import))
            using (var dst = new PdfDocument())
            {
                foreach (int i in pages) dst.AddPage(src.Pages[i]);
                return ToBytes(dst);
            }
        }

        public static byte[] Merge(IList<string> files, IProgress<string> progress)
        {
            using (var dst = new PdfDocument())
            {
                for (int f = 0; f < files.Count; f++)
                {
                    if (progress != null) progress.Report("Menggabungkan file " + (f + 1) + " dari " + files.Count + "...");
                    try
                    {
                        using (var src = PdfReader.Open(files[f], PdfDocumentOpenMode.Import))
                        {
                            for (int i = 0; i < src.PageCount; i++) dst.AddPage(src.Pages[i]);
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException("Gagal membaca " + Path.GetFileName(files[f]) +
                            ".\nBila file ini dikunci password, buka kuncinya dulu.\n\n" + ex.Message);
                    }
                }
                return ToBytes(dst);
            }
        }

        public static List<byte[]> Split(byte[] data, string pw, List<List<int>> groups)
        {
            var result = new List<byte[]>();
            using (var src = Open(data, pw, PdfDocumentOpenMode.Import))
            {
                foreach (var g in groups)
                {
                    using (var dst = new PdfDocument())
                    {
                        foreach (int i in g) dst.AddPage(src.Pages[i]);
                        result.Add(ToBytes(dst));
                    }
                }
            }
            return result;
        }

        // ---------- edit isi halaman ----------

        /// <summary>Tambah teks. Bila whiteout diisi, area itu ditutup putih dulu (untuk "ganti teks").</summary>
        public static byte[] AddText(byte[] data, string pw, int pageIndex, XRect textRect, string text,
            double size, Color color, XRect? whiteout)
        {
            return AddText(data, pw, pageIndex, textRect, text, size, color, whiteout, "Arial", false, 0);
        }

        /// <summary>align: 0 = kiri, 1 = tengah, 2 = kanan.</summary>
        public static byte[] AddText(byte[] data, string pw, int pageIndex, XRect textRect, string text,
            double size, Color color, XRect? whiteout, string family, bool bold, int align)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            {
                var page = doc.Pages[pageIndex];
                using (var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
                {
                    if (whiteout.HasValue) gfx.DrawRectangle(XBrushes.White, whiteout.Value);
                    if (!string.IsNullOrEmpty(text))
                    {
                        var tf = new XTextFormatter(gfx);
                        tf.Alignment = align == 2 ? XParagraphAlignment.Right
                                     : align == 1 ? XParagraphAlignment.Center : XParagraphAlignment.Left;
                        tf.DrawString(text, Font(family, size, bold), new XSolidBrush(ToX(color)), textRect, XStringFormats.TopLeft);
                    }
                }
                return ToBytes(doc);
            }
        }

        /// <summary>Ganti banyak tulisan sekaligus di satu halaman (satu kali simpan).</summary>
        public static byte[] ReplaceMany(byte[] data, string pw, int pageIndex, IList<ReplaceOp> ops)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            {
                var page = doc.Pages[pageIndex];
                using (var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
                {
                    foreach (var op in ops) gfx.DrawRectangle(XBrushes.White, op.White);
                    foreach (var op in ops)
                    {
                        if (string.IsNullOrEmpty(op.Text)) continue;
                        var tf = new XTextFormatter(gfx);
                        tf.Alignment = op.Align == 2 ? XParagraphAlignment.Right
                                     : op.Align == 1 ? XParagraphAlignment.Center : XParagraphAlignment.Left;
                        tf.DrawString(op.Text, Font(op.Family, op.Size, op.Bold), new XSolidBrush(ToX(op.Color)),
                            op.TextRect, XStringFormats.TopLeft);
                    }
                }
                return ToBytes(doc);
            }
        }

        public static byte[] AddImage(byte[] data, string pw, int pageIndex, XRect rect, Image image)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            using (var ms = ImageToStream(image))
            using (var ximg = XImage.FromStream(ms))
            {
                var page = doc.Pages[pageIndex];
                using (var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
                {
                    gfx.DrawImage(ximg, rect);
                }
                return ToBytes(doc);
            }
        }

        public static byte[] Watermark(byte[] data, string pw, string text, double size, int opacityPercent,
            Color color, bool diagonal)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            {
                var font = Font(size, true);
                var brush = new XSolidBrush(ToX(color, Math.Max(5, Math.Min(255, opacityPercent * 255 / 100))));
                foreach (PdfPage page in doc.Pages)
                {
                    double w = page.Width.Point, h = page.Height.Point;
                    using (var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
                    {
                        gfx.TranslateTransform(w / 2, h / 2);
                        if (diagonal) gfx.RotateTransform(-Math.Atan2(h, w) * 180.0 / Math.PI);
                        gfx.DrawString(text, font, brush, new XPoint(0, 0), XStringFormats.Center);
                    }
                }
                return ToBytes(doc);
            }
        }

        // ---------- kompres / hitam putih / abu-abu ----------

        /// <summary>Kompres tanpa mengubah kualitas (struktur & stream dikompres ulang).</summary>
        public static byte[] CompressLight(byte[] data, string pw)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            {
                ApplyCompression(doc);
                return ToBytes(doc);
            }
        }

        private static void ApplyCompression(PdfDocument doc)
        {
            doc.Options.NoCompression = false;
            doc.Options.CompressContentStreams = true;
            doc.Options.FlateEncodeMode = PdfFlateEncodeMode.BestCompression;
            doc.Options.UseFlateDecoderForJpegImages = PdfUseFlateDecoderForJpegImages.Automatic;
            doc.Options.EnableCcittCompressionForBilevelImages = true;
        }

        /// <summary>
        /// Setiap halaman dirender ulang menjadi gambar (abu-abu / hitam putih / warna) lalu dikompres.
        /// Ukuran jauh lebih kecil, tetapi teks menjadi gambar (bisa dijalankan OCR sesudahnya).
        /// </summary>
        /// <summary>
        /// Kompres dengan batas ukuran. maxBytes = 0: sekali proses di maxDpi.
        /// maxBytes > 0: mulai dari maxDpi, bila hasil masih terlalu besar resolusi diturunkan
        /// (diperkirakan dari ukuran hasil) sampai muat, paling banyak 6 kali percobaan.
        /// </summary>
        public static RasterResult RasterizeToTarget(byte[] data, string pw, RasterMode mode, int maxDpi, int jpegQuality,
            int bwThreshold, long maxBytes, IProgress<string> progress)
        {
            int dpi = maxDpi;
            RasterResult result = null;
            for (int attempt = 1; attempt <= 6; attempt++)
            {
                string prefix = maxBytes > 0 ? "Percobaan " + attempt + " (" + dpi + " dpi) - " : "";
                int photos;
                byte[] bytes = Rasterize(data, pw, mode, dpi, jpegQuality, bwThreshold, progress, prefix, out photos);
                result = new RasterResult
                {
                    Data = bytes,
                    Dpi = dpi,
                    PhotoPages = photos,
                    Attempts = attempt,
                    TargetMet = maxBytes <= 0 || bytes.Length <= maxBytes
                };
                if (result.TargetMet || dpi <= 60) return result;

                // ukuran file kira-kira sebanding dpi^1.3 -> tebak resolusi yang pas, sedikit di bawahnya
                double ratio = (double)maxBytes / bytes.Length;
                int next = (int)Math.Floor(dpi * Math.Pow(ratio, 0.77) * 0.97);
                if (next >= dpi) next = dpi - 5;
                dpi = Math.Max(60, next);
            }
            return result;
        }

        public static byte[] Rasterize(byte[] data, string pw, RasterMode mode, int dpi, int jpegQuality,
            int bwThreshold, IProgress<string> progress)
        {
            int photos;
            return Rasterize(data, pw, mode, dpi, jpegQuality, bwThreshold, progress, "", out photos);
        }

        /// <summary>
        /// Mode Auto: halaman teks -> hitam putih (CCITT, sangat kecil),
        /// halaman foto -> abu-abu bersih pada 75% resolusi (JPEG).
        /// </summary>
        public static byte[] Rasterize(byte[] data, string pw, RasterMode mode, int dpi, int jpegQuality,
            int bwThreshold, IProgress<string> progress, string prefix, out int photoPages)
        {
            photoPages = 0;
            var keep = new List<IDisposable>();
            try
            {
                using (var pdfium = Util.LoadPdfium(data, pw))
                using (var dst = new PdfDocument())
                {
                    ApplyCompression(dst);
                    int n = pdfium.PageCount;
                    for (int i = 0; i < n; i++)
                    {
                        if (progress != null) progress.Report(prefix + "Memproses halaman " + (i + 1) + " dari " + n + "...");
                        XImage ximg;
                        using (var bmp = Util.RenderPage(pdfium, i, dpi))
                        {
                            RasterMode pageMode = mode;
                            if (mode == RasterMode.Auto)
                            {
                                pageMode = Util.IsPhotoPage(bmp) ? RasterMode.Gray : RasterMode.BlackWhite;
                                if (pageMode == RasterMode.Gray) photoPages++;
                            }

                            if (mode == RasterMode.Auto && pageMode == RasterMode.Gray)
                            {
                                byte[] jpg;
                                using (var small = Util.Scale(bmp, 0.75))
                                using (var gray = Util.ToGrayClean(small))
                                    jpg = Util.ToJpeg(gray, jpegQuality);
                                var ms = new MemoryStream(jpg);
                                keep.Add(ms);
                                ximg = XImage.FromStream(ms);
                            }
                            else if (pageMode == RasterMode.BlackWhite)
                            {
                                Bitmap bw;
                                using (var gray = Util.ToGray(bmp)) bw = Util.ToBlackWhite(gray, bwThreshold);
                                var bwStream = ImageToStream(bw);
                                bw.Dispose();
                                keep.Add(bwStream);
                                ximg = XImage.FromStream(bwStream);
                            }
                            else
                            {
                                byte[] jpg;
                                if (mode == RasterMode.Gray)
                                    using (var gray = Util.ToGray(bmp)) jpg = Util.ToJpeg(gray, jpegQuality);
                                else
                                    jpg = Util.ToJpeg(bmp, jpegQuality);
                                var ms = new MemoryStream(jpg);
                                keep.Add(ms);
                                ximg = XImage.FromStream(ms);
                            }
                        }
                        keep.Add(ximg);

                        SizeF sz = pdfium.PageSizes[i];
                        var page = dst.AddPage();
                        page.Width = XUnit.FromPoint(sz.Width);
                        page.Height = XUnit.FromPoint(sz.Height);
                        using (var gfx = XGraphics.FromPdfPage(page))
                            gfx.DrawImage(ximg, 0, 0, sz.Width, sz.Height);
                    }
                    if (progress != null) progress.Report(prefix + "Menyimpan hasil...");
                    return ToBytes(dst);
                }
            }
            finally
            {
                foreach (var d in keep) d.Dispose();
            }
        }

        // ---------- password ----------

        public static byte[] Protect(byte[] data, string pw, string newPassword)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            {
                var s = doc.SecuritySettings;
                s.DocumentSecurityLevel = PdfDocumentSecurityLevel.Encrypted128Bit;
                s.UserPassword = newPassword;
                s.OwnerPassword = newPassword;
                return ToBytes(doc);
            }
        }

        public static PdfMeta ReadMeta(byte[] data, string pw)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.ReadOnly))
            {
                var i = doc.Info;
                return new PdfMeta
                {
                    Title = i.Title ?? "",
                    Author = i.Author ?? "",
                    Subject = i.Subject ?? "",
                    Keywords = i.Keywords ?? "",
                    Creator = i.Creator ?? "",
                    Producer = i.Producer ?? "",
                    Created = i.CreationDate,
                    Modified = i.ModificationDate,
                    Version = doc.Version,
                    Pages = doc.PageCount,
                    HasXmp = doc.Internals.Catalog.Elements.ContainsKey("/Metadata")
                };
            }
        }

        /// <summary>Ubah judul/penulis/subjek/kata kunci. clearAll = hapus SEMUA metadata (privasi).</summary>
        public static byte[] SetMeta(byte[] data, string pw, string title, string author, string subject,
            string keywords, bool clearAll)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            {
                if (clearAll)
                {
                    doc.Info.Elements.Clear();
                    doc.Internals.Catalog.Elements.Remove("/Metadata"); // metadata XMP tersembunyi
                }
                else
                {
                    doc.Info.Title = title ?? "";
                    doc.Info.Author = author ?? "";
                    doc.Info.Subject = subject ?? "";
                    doc.Info.Keywords = keywords ?? "";
                }
                return ToBytes(doc, !clearAll);
            }
        }

        public static byte[] Unprotect(byte[] data, string pw)
        {
            using (var doc = Open(data, pw, PdfDocumentOpenMode.Modify))
            {
                doc.SecuritySettings.DocumentSecurityLevel = PdfDocumentSecurityLevel.None;
                return ToBytes(doc);
            }
        }

        // ---------- gambar ----------

        public static byte[] ImagesToPdf(IList<string> files, IProgress<string> progress)
        {
            var keep = new List<IDisposable>();
            try
            {
                using (var doc = new PdfDocument())
                {
                    ApplyCompression(doc);
                    for (int f = 0; f < files.Count; f++)
                    {
                        if (progress != null) progress.Report("Gambar " + (f + 1) + " dari " + files.Count + "...");
                        var img = XImage.FromFile(files[f]);
                        keep.Add(img);
                        double iw = img.PixelWidth, ih = img.PixelHeight;
                        bool landscape = iw > ih;
                        var page = doc.AddPage();
                        // A4 = 595 x 842 point; diputar bila gambar melebar.
                        double pw = landscape ? 842 : 595, ph = landscape ? 595 : 842, m = 20;
                        page.Width = XUnit.FromPoint(pw);
                        page.Height = XUnit.FromPoint(ph);
                        double k = Math.Min((pw - 2 * m) / iw, (ph - 2 * m) / ih);
                        double w = iw * k, h = ih * k;
                        using (var gfx = XGraphics.FromPdfPage(page))
                            gfx.DrawImage(img, (pw - w) / 2, (ph - h) / 2, w, h);
                    }
                    return ToBytes(doc);
                }
            }
            finally
            {
                foreach (var d in keep) d.Dispose();
            }
        }

        public static int ExportImages(byte[] data, string pw, string folder, string baseName, bool jpg, int dpi,
            IProgress<string> progress)
        {
            using (var pdfium = Util.LoadPdfium(data, pw))
            {
                int n = pdfium.PageCount;
                for (int i = 0; i < n; i++)
                {
                    if (progress != null) progress.Report("Menyimpan gambar halaman " + (i + 1) + " dari " + n + "...");
                    using (var bmp = Util.RenderPage(pdfium, i, dpi))
                    {
                        string file = Path.Combine(folder, baseName + "_hal" + (i + 1).ToString("000") + (jpg ? ".jpg" : ".png"));
                        if (jpg) File.WriteAllBytes(file, Util.ToJpeg(bmp, 90));
                        else bmp.Save(file, System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
                return n;
            }
        }
    }
}
