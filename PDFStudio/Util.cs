using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace PDFStudio
{
    internal static class Util
    {
        /// <summary>Batas sisi gambar render, mencegah kehabisan memori pada halaman raksasa.</summary>
        private const int MaxRenderSide = 9000;

        public static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / 1024.0 / 1024.0).ToString("0.00") + " MB";
        }

        public static PdfiumViewer.PdfDocument LoadPdfium(byte[] data, string password)
        {
            // Dimuat dari memori supaya file asli tidak terkunci dan bisa ditimpa saat simpan.
            var ms = new MemoryStream(data, false);
            return PdfiumViewer.PdfDocument.Load(ms, password);
        }

        public static Bitmap RenderPage(PdfiumViewer.PdfDocument doc, int page, float dpi)
        {
            SizeF sz = doc.PageSizes[page];
            float w = sz.Width / 72f * dpi;
            float h = sz.Height / 72f * dpi;
            float max = Math.Max(w, h);
            if (max > MaxRenderSide)
            {
                float k = MaxRenderSide / max;
                dpi *= k; w *= k; h *= k;
            }
            int iw = Math.Max(1, (int)Math.Round(w));
            int ih = Math.Max(1, (int)Math.Round(h));
            var img = doc.Render(page, iw, ih, dpi, dpi, PdfiumViewer.PdfRenderFlags.Annotations);

            // Pastikan latar putih (bukan transparan) dan formatnya Bitmap biasa.
            var bmp = new Bitmap(iw, ih, PixelFormat.Format24bppRgb);
            bmp.SetResolution(dpi, dpi);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                g.DrawImage(img, 0, 0, iw, ih);
            }
            img.Dispose();
            return bmp;
        }

        /// <summary>Perkecil/perbesar gambar (kualitas tinggi), resolusi ikut disesuaikan.</summary>
        public static Bitmap Scale(Bitmap src, double k)
        {
            int w = Math.Max(1, (int)Math.Round(src.Width * k));
            int h = Math.Max(1, (int)Math.Round(src.Height * k));
            var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            bmp.SetResolution((float)(src.HorizontalResolution * k), (float)(src.VerticalResolution * k));
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.DrawImage(src, new Rectangle(0, 0, w, h));
            }
            return bmp;
        }

        /// <summary>
        /// Abu-abu + latar kertas dibuat putih bersih (kontras dinaikkan).
        /// Noda/warna kusam kertas hasil scan hilang, sehingga JPEG jauh lebih kecil.
        /// </summary>
        public static Bitmap ToGrayClean(Image src)
        {
            const float k = 255f / 190f;      // rentang 25..215 direntangkan ke 0..255
            const float t = -25f / 190f;
            var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);
            bmp.SetResolution(src.HorizontalResolution, src.VerticalResolution);
            var cm = new ColorMatrix(new[]
            {
                new[] { 0.299f * k, 0.299f * k, 0.299f * k, 0f, 0f },
                new[] { 0.587f * k, 0.587f * k, 0.587f * k, 0f, 0f },
                new[] { 0.114f * k, 0.114f * k, 0.114f * k, 0f, 0f },
                new[] { 0f, 0f, 0f, 1f, 0f },
                new[] { t, t, t, 0f, 1f }
            });
            using (var g = Graphics.FromImage(bmp))
            using (var ia = new ImageAttributes())
            {
                g.Clear(Color.White);
                ia.SetColorMatrix(cm);
                g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height), 0, 0, src.Width, src.Height,
                    GraphicsUnit.Pixel, ia);
            }
            return bmp;
        }

        /// <summary>
        /// true bila halaman berisi foto. Halaman diperkecil ke 100x140, dibagi 10x14 blok;
        /// blok "foto" = lebih dari separuh pikselnya bernada tengah (bukan putih kertas / hitam tulisan).
        /// Halaman foto bila lebih dari 16% blok adalah blok foto.
        /// </summary>
        public static bool IsPhotoPage(Bitmap page)
        {
            const int W = 100, H = 140, B = 10;
            using (var small = new Bitmap(W, H, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                    g.DrawImage(page, new Rectangle(0, 0, W, H));
                }
                var data = small.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                int stride = Math.Abs(data.Stride);
                var buf = new byte[stride * H];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                small.UnlockBits(data);

                int photoBlocks = 0, blocks = 0;
                for (int by = 0; by < H; by += B)
                    for (int bx = 0; bx < W; bx += B)
                    {
                        int mid = 0;
                        for (int y = by; y < by + B; y++)
                            for (int x = bx; x < bx + B; x++)
                            {
                                int i = y * stride + x * 3;
                                int v = (buf[i] + buf[i + 1] + buf[i + 2]) / 3;
                                if (v > 38 && v < 204) mid++;
                            }
                        blocks++;
                        if (mid > B * B / 2) photoBlocks++;
                    }
                return photoBlocks > blocks * 0.16;
            }
        }

        public static Bitmap ToGray(Image src)
        {
            var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);
            bmp.SetResolution(src.HorizontalResolution, src.VerticalResolution);
            var cm = new ColorMatrix(new[]
            {
                new[] { 0.299f, 0.299f, 0.299f, 0f, 0f },
                new[] { 0.587f, 0.587f, 0.587f, 0f, 0f },
                new[] { 0.114f, 0.114f, 0.114f, 0f, 0f },
                new[] { 0f, 0f, 0f, 1f, 0f },
                new[] { 0f, 0f, 0f, 0f, 1f }
            });
            using (var g = Graphics.FromImage(bmp))
            using (var ia = new ImageAttributes())
            {
                g.Clear(Color.White);
                ia.SetColorMatrix(cm);
                g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height), 0, 0, src.Width, src.Height,
                    GraphicsUnit.Pixel, ia);
            }
            return bmp;
        }

        /// <summary>Gambar 24-bit -> 1-bit hitam putih (sangat kecil). threshold 0-255.</summary>
        public static Bitmap ToBlackWhite(Bitmap src24, int threshold)
        {
            int w = src24.Width, h = src24.Height;
            var bw = new Bitmap(w, h, PixelFormat.Format1bppIndexed);
            bw.SetResolution(src24.HorizontalResolution, src24.VerticalResolution);

            var sData = src24.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            var dData = bw.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format1bppIndexed);
            try
            {
                int sStride = Math.Abs(sData.Stride), dStride = Math.Abs(dData.Stride);
                var sBuf = new byte[sStride * h];
                var dBuf = new byte[dStride * h];
                Marshal.Copy(sData.Scan0, sBuf, 0, sBuf.Length);
                for (int y = 0; y < h; y++)
                {
                    int sRow = y * sStride, dRow = y * dStride;
                    for (int x = 0; x < w; x++)
                    {
                        int i = sRow + x * 3; // urutan B, G, R
                        int lum = (sBuf[i] * 114 + sBuf[i + 1] * 587 + sBuf[i + 2] * 299) / 1000;
                        if (lum >= threshold) dBuf[dRow + (x >> 3)] |= (byte)(0x80 >> (x & 7)); // 1 = putih
                    }
                }
                Marshal.Copy(dBuf, 0, dData.Scan0, dBuf.Length);
            }
            finally
            {
                src24.UnlockBits(sData);
                bw.UnlockBits(dData);
            }
            return bw;
        }

        public static byte[] ToJpeg(Image img, long quality)
        {
            var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            using (var ep = new EncoderParameters(1))
            using (var ms = new MemoryStream())
            {
                ep.Param[0] = new EncoderParameter(Encoder.Quality, Math.Max(10L, Math.Min(100L, quality)));
                img.Save(ms, codec, ep);
                return ms.ToArray();
            }
        }

        /// <summary>
        /// "1-3,5,8-" (nomor halaman mulai 1) -> daftar indeks halaman (mulai 0), tanpa duplikat.
        /// </summary>
        public static List<int> ParsePages(string text, int pageCount)
        {
            var result = new List<int>();
            foreach (var group in ParseGroups(text, pageCount))
                foreach (int p in group)
                    if (!result.Contains(p)) result.Add(p);
            return result;
        }

        /// <summary>"1-3,4-6,7" -> [[0,1,2],[3,4,5],[6]] (dipakai untuk pisah PDF).</summary>
        public static List<List<int>> ParseGroups(string text, int pageCount)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Nomor halaman belum diisi.");
            var groups = new List<List<int>>();
            foreach (var raw in text.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                int a, b;
                int dash = part.IndexOf('-');
                if (dash < 0)
                {
                    a = b = ParseNum(part, pageCount);
                }
                else
                {
                    string left = part.Substring(0, dash).Trim();
                    string right = part.Substring(dash + 1).Trim();
                    a = left.Length == 0 ? 1 : ParseNum(left, pageCount);
                    b = right.Length == 0 ? pageCount : ParseNum(right, pageCount);
                }
                if (a > b) { int t = a; a = b; b = t; }
                var g = new List<int>();
                for (int p = a; p <= b; p++) g.Add(p - 1);
                groups.Add(g);
            }
            if (groups.Count == 0) throw new ArgumentException("Nomor halaman tidak valid.");
            return groups;
        }

        private static int ParseNum(string s, int pageCount)
        {
            int n;
            if (!int.TryParse(s, out n)) throw new ArgumentException("'" + s + "' bukan nomor halaman.");
            if (n < 1 || n > pageCount)
                throw new ArgumentException("Halaman " + n + " tidak ada (dokumen ini " + pageCount + " halaman).");
            return n;
        }

        /// <summary>Tulis file lewat file sementara dulu, agar file lama tidak rusak bila gagal di tengah jalan.</summary>
        public static void SafeWrite(string path, byte[] data)
        {
            string tmp = path + ".tmp-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            File.WriteAllBytes(tmp, data);
            if (File.Exists(path))
                File.Replace(tmp, path, null);
            else
                File.Move(tmp, path);
        }

        public static string SafeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name;
        }
    }
}
