using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace PDFStudio
{
    /// <summary>Satu tulisan (kata / frasa / angka) yang ditemukan di dalam kotak yang ditarik pengguna.</summary>
    internal class TextProbeResult
    {
        public string Text;
        public double Size;          // ukuran huruf (point)
        public RectangleF Bounds;    // batas tulisan, koordinat point dari kiri-atas halaman
        public double Baseline;      // garis dasar tulisan (point dari atas halaman)
        public bool Bold;
        public string Family;        // Arial / Times New Roman / Courier New
        public bool Numeric;         // angka (mis. 297,520,000)
        public char ThousandSep;     // ',' atau '.' atau '\0'
        public Color Color = Color.Black;
    }

    /// <summary>
    /// Membaca teks asli PDF lewat PDFium (fungsi FPDFText_*), supaya "Ganti Teks" bisa
    /// otomatis mengisi teks lama, ukuran, posisi, jenis & tebal huruf. Hanya membaca, tidak mengubah.
    /// Tulisan dipisah per baris dan per kolom (jarak antar-huruf yang lebar), jadi satu kotak
    /// berisi tabel menghasilkan beberapa tulisan terpisah.
    /// </summary>
    internal static class TextProbe
    {
        private const string Lib = "pdfium.dll";
        public const int MaxItems = 300;

        [DllImport(Lib)] private static extern IntPtr FPDF_LoadMemDocument(IntPtr data, int size, [MarshalAs(UnmanagedType.LPStr)] string password);
        [DllImport(Lib)] private static extern void FPDF_CloseDocument(IntPtr doc);
        [DllImport(Lib)] private static extern IntPtr FPDF_LoadPage(IntPtr doc, int index);
        [DllImport(Lib)] private static extern void FPDF_ClosePage(IntPtr page);
        [DllImport(Lib)] private static extern double FPDF_GetPageHeight(IntPtr page);
        [DllImport(Lib)] private static extern IntPtr FPDFText_LoadPage(IntPtr page);
        [DllImport(Lib)] private static extern void FPDFText_ClosePage(IntPtr textPage);
        [DllImport(Lib)] private static extern int FPDFText_CountChars(IntPtr textPage);
        [DllImport(Lib)] private static extern uint FPDFText_GetUnicode(IntPtr textPage, int index);
        [DllImport(Lib)] private static extern double FPDFText_GetFontSize(IntPtr textPage, int index);
        [DllImport(Lib)] private static extern int FPDFText_GetCharBox(IntPtr textPage, int index,
            out double left, out double right, out double bottom, out double top);
        [DllImport(Lib)] private static extern uint FPDFText_GetFontInfo(IntPtr textPage, int index,
            byte[] buffer, uint buflen, out int flags);

        private class Ch
        {
            public int Index;
            public char C;
            public float L, R, Top, Bottom;
            public double PdfSize;
            public bool SpaceBefore;
        }

        /// <summary>Semua tulisan di dalam kotak (urut baca). Kosong = tidak ada teks asli (mis. hasil scan).</summary>
        public static List<TextProbeResult> ProbeItems(byte[] data, string password, int pageIndex, RectangleF rect)
        {
            var result = new List<TextProbeResult>();
            IntPtr buf = IntPtr.Zero, doc = IntPtr.Zero, page = IntPtr.Zero, tp = IntPtr.Zero;
            try
            {
                buf = Marshal.AllocHGlobal(data.Length);
                Marshal.Copy(data, 0, buf, data.Length);
                doc = FPDF_LoadMemDocument(buf, data.Length, password);
                if (doc == IntPtr.Zero) return result;
                page = FPDF_LoadPage(doc, pageIndex);
                if (page == IntPtr.Zero) return result;
                tp = FPDFText_LoadPage(page);
                if (tp == IntPtr.Zero) return result;

                double ph = FPDF_GetPageHeight(page);
                int n = FPDFText_CountChars(tp);

                // 1. kumpulkan huruf di dalam kotak
                var chars = new List<Ch>();
                bool pendingSpace = false;
                for (int i = 0; i < n && chars.Count < 20000; i++)
                {
                    uint u = FPDFText_GetUnicode(tp, i);
                    double l, r, b, t;
                    bool hasBox = FPDFText_GetCharBox(tp, i, out l, out r, out b, out t) != 0 && r > l && t > b;
                    if (u == ' ' || u == '\r' || u == '\n' || !hasBox) { pendingSpace = true; continue; }
                    if (u < 32 || u > 0xFFFF) continue;
                    float top = (float)(ph - t), bottom = (float)(ph - b);
                    float cx = (float)((l + r) / 2), cy = (top + bottom) / 2;
                    if (!rect.Contains(cx, cy)) { pendingSpace = true; continue; }
                    chars.Add(new Ch
                    {
                        Index = i, C = (char)u, L = (float)l, R = (float)r, Top = top, Bottom = bottom,
                        PdfSize = FPDFText_GetFontSize(tp, i), SpaceBefore = pendingSpace
                    });
                    pendingSpace = false;
                }
                if (chars.Count == 0) return result;

                // 2. pecah menjadi tulisan: baris berbeda, atau jarak horizontal lebar (kolom lain)
                var groups = new List<List<Ch>>();
                List<Ch> cur = null;
                foreach (var c in chars)
                {
                    bool split = cur == null;
                    if (!split)
                    {
                        var p = cur[cur.Count - 1];
                        float hRef = Math.Max(1f, cur.Max(x => x.Bottom - x.Top));
                        bool otherLine = Math.Abs(c.Bottom - p.Bottom) > hRef * 0.6f &&
                                         (c.Top > p.Bottom || c.Bottom < p.Top || Math.Abs(c.Bottom - p.Bottom) > hRef);
                        float gap = c.L - p.R;
                        bool farGap = gap > hRef * 1.1f || gap < -hRef * 2f;   // kolom lain / lompat mundur
                        split = otherLine || farGap;
                    }
                    if (split) { cur = new List<Ch>(); groups.Add(cur); }
                    cur.Add(c);
                    if (groups.Count > MaxItems) break;
                }

                // 3. hitung sifat tiap tulisan
                foreach (var g in groups.Take(MaxItems))
                {
                    var sb = new StringBuilder();
                    for (int k = 0; k < g.Count; k++)
                    {
                        if (k > 0 && g[k].SpaceBefore) sb.Append(' ');
                        sb.Append(g[k].C);
                    }
                    string text = Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
                    if (text.Length == 0) continue;
                    result.Add(Describe(tp, g, text));
                }
                return result;
            }
            catch (DllNotFoundException) { return result; }
            catch (EntryPointNotFoundException) { return result; }
            finally
            {
                if (tp != IntPtr.Zero) FPDFText_ClosePage(tp);
                if (page != IntPtr.Zero) FPDF_ClosePage(page);
                if (doc != IntPtr.Zero) FPDF_CloseDocument(doc);
                if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf);
            }
        }

        private static TextProbeResult Describe(IntPtr tp, List<Ch> g, string text)
        {
            var sizes = new List<double>();
            var est = new List<double>();
            var bottoms = new List<double>();
            foreach (var c in g)
            {
                sizes.Add(c.PdfSize);
                // ukuran dari tinggi huruf, sesuai jenisnya:
                // huruf besar / angka / huruf bertiang ~ 0,72 em, huruf kecil biasa ~ 0,52 em, huruf berekor ~ 0,73 em
                double h = c.Bottom - c.Top, factor = 0;
                if (char.IsDigit(c.C) || char.IsUpper(c.C) || "bdfhklt".IndexOf(c.C) >= 0) factor = 0.72;
                else if ("acemnorsuvwxz".IndexOf(c.C) >= 0) factor = 0.52;
                else if ("gjpqy".IndexOf(c.C) >= 0) factor = 0.73;
                if (factor > 0 && h > 0) est.Add(h / factor);
                if (char.IsLetterOrDigit(c.C) && "gjpqyQ".IndexOf(c.C) < 0) bottoms.Add(c.Bottom);
            }
            float minX = g.Min(c => c.L), maxX = g.Max(c => c.R), minY = g.Min(c => c.Top), maxY = g.Max(c => c.Bottom);

            var res = new TextProbeResult
            {
                Text = text,
                Bounds = RectangleF.FromLTRB(minX, minY, maxX, maxY),
                Family = "Arial"
            };
            double fs = Median(sizes), e = Median(est);
            if (e <= 0) e = (maxY - minY) / 0.95;
            res.Size = (fs >= 4 && fs <= 96 && Math.Abs(fs - e) / e < 0.25) ? fs : Math.Max(4, e);
            res.Size = Math.Round(res.Size * 2) / 2;
            res.Baseline = bottoms.Count > 0 ? Median(bottoms) : maxY;

            try
            {
                var name = new byte[256];
                int flags;
                uint len = FPDFText_GetFontInfo(tp, g[0].Index, name, (uint)name.Length, out flags);
                if (len > 1 && len <= name.Length)
                {
                    string fn = Encoding.UTF8.GetString(name, 0, (int)len - 1);
                    if (fn.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        fn.IndexOf("Black", StringComparison.OrdinalIgnoreCase) >= 0 || (flags & 0x40000) != 0)
                        res.Bold = true;
                    if (fn.IndexOf("Times", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        fn.IndexOf("Roman", StringComparison.OrdinalIgnoreCase) >= 0 || (flags & 0x2) != 0)
                        res.Family = "Times New Roman";
                    else if (fn.IndexOf("Courier", StringComparison.OrdinalIgnoreCase) >= 0 || (flags & 0x1) != 0)
                        res.Family = "Courier New";
                }
            }
            catch (EntryPointNotFoundException) { }

            string digits = text.Replace("Rp", "").Replace(" ", "").Trim('(', ')', '-');
            res.Numeric = digits.Length > 0 && digits.All(c => char.IsDigit(c) || c == ',' || c == '.');
            if (res.Numeric)
            {
                var m = Regex.Match(digits, @"\d([.,])\d{3}(?!\d)");
                if (m.Success) res.ThousandSep = m.Groups[1].Value[0];
            }
            return res;
        }

        /// <summary>Isi Color tiap tulisan: rata-rata piksel gelap di dalam batasnya (hitam bila tidak berwarna).</summary>
        public static void SampleColors(PdfiumViewer.PdfDocument view, int pageIndex, List<TextProbeResult> items)
        {
            if (items == null || items.Count == 0) return;
            try
            {
                const float dpi = 144f, k = dpi / 72f;
                using (var bmp = Util.RenderPage(view, pageIndex, dpi))
                {
                    var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                    int stride = Math.Abs(data.Stride);
                    var px = new byte[stride * bmp.Height];
                    Marshal.Copy(data.Scan0, px, 0, px.Length);
                    bmp.UnlockBits(data);
                    foreach (var it in items)
                    {
                        var r = Rectangle.Intersect(new Rectangle(0, 0, bmp.Width, bmp.Height),
                            Rectangle.FromLTRB((int)(it.Bounds.Left * k), (int)(it.Bounds.Top * k),
                                               (int)Math.Ceiling(it.Bounds.Right * k), (int)Math.Ceiling(it.Bounds.Bottom * k)));
                        long sr = 0, sg = 0, sb = 0, cnt = 0;
                        for (int y = r.Top; y < r.Bottom; y++)
                            for (int x = r.Left; x < r.Right; x++)
                            {
                                int i = y * stride + x * 3;
                                int b = px[i], g = px[i + 1], rr = px[i + 2];
                                if ((rr * 299 + g * 587 + b * 114) / 1000 < 150) { sr += rr; sg += g; sb += b; cnt++; }
                            }
                        if (cnt == 0) { it.Color = Color.Black; continue; }
                        int R = (int)(sr / cnt), G = (int)(sg / cnt), B = (int)(sb / cnt);
                        int spread = Math.Max(R, Math.Max(G, B)) - Math.Min(R, Math.Min(G, B));
                        it.Color = spread < 35 ? Color.Black : Color.FromArgb(R, G, B);
                    }
                }
            }
            catch { }
        }

        /// <summary>"3000000" -> "3,000,000" (pemisah sama seperti aslinya).</summary>
        public static string FormatThousands(string s, char sep)
        {
            if (sep == '\0' || string.IsNullOrEmpty(s)) return s;
            string t = s.Trim();
            bool neg = t.StartsWith("-");
            string d = neg ? t.Substring(1) : t;
            if (d.Length <= 3 || !d.All(char.IsDigit)) return s;
            var sb = new StringBuilder();
            int lead = d.Length % 3;
            if (lead > 0) sb.Append(d, 0, lead);
            for (int i = lead; i < d.Length; i += 3)
            {
                if (sb.Length > 0) sb.Append(sep);
                sb.Append(d, i, 3);
            }
            return (neg ? "-" : "") + sb;
        }

        private static double Median(List<double> v)
        {
            if (v.Count == 0) return 0;
            var s = v.OrderBy(x => x).ToList();
            return s[s.Count / 2];
        }
    }
}
