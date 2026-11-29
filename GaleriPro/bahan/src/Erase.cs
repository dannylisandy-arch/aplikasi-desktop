using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GaleriPro
{
    // ================== Mesin hapus objek ==================
    static class EraseEngine
    {
        internal static int[] ReadPixels(Bitmap b, Rectangle r)
        {
            BitmapData d = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int[] px = new int[r.Width * r.Height];
                for (int y = 0; y < r.Height; y++)
                    Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), px, y * r.Width, r.Width);
                return px;
            }
            finally { b.UnlockBits(d); }
        }

        internal static void WritePixels(Bitmap b, Rectangle r, int[] px)
        {
            BitmapData d = b.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < r.Height; y++)
                    Marshal.Copy(px, y * r.Width, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), r.Width);
            }
            finally { b.UnlockBits(d); }
        }

        // batas coretan di koordinat mask
        public static Rectangle MaskBounds(Bitmap mask)
        {
            int[] px = ReadPixels(mask, new Rectangle(0, 0, mask.Width, mask.Height));
            int w = mask.Width, h = mask.Height, x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (((px[row + x] >> 24) & 0xFF) > 8)
                    {
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
                }
            }
            if (x1 < 0) return Rectangle.Empty;
            return Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
        }

        internal static Rectangle FullRegion(Bitmap mask, Size orig, Rectangle mb, int margin)
        {
            float sx = (float)orig.Width / mask.Width, sy = (float)orig.Height / mask.Height;
            Rectangle r = Rectangle.FromLTRB((int)(mb.Left * sx) - margin, (int)(mb.Top * sy) - margin,
                (int)Math.Ceiling(mb.Right * sx) + margin, (int)Math.Ceiling(mb.Bottom * sy) + margin);
            r.Intersect(new Rectangle(0, 0, orig.Width, orig.Height));
            return r;
        }

        static void BoxBlur(float[] a, int w, int h, int r)
        {
            if (r < 1) return;
            float[] t = new float[a.Length];
            for (int y = 0; y < h; y++)
            {
                int row = y * w; float sum = 0; int cnt = 0;
                for (int x = -r; x < w; x++)
                {
                    int addX = x + r;
                    if (addX < w) { sum += a[row + addX]; cnt++; }
                    int remX = x - r - 1;
                    if (remX >= 0) { sum -= a[row + remX]; cnt--; }
                    if (x >= 0) t[row + x] = cnt > 0 ? sum / cnt : 0;
                }
            }
            for (int x = 0; x < w; x++)
            {
                float sum = 0; int cnt = 0;
                for (int y = -r; y < h; y++)
                {
                    int addY = y + r;
                    if (addY < h) { sum += t[addY * w + x]; cnt++; }
                    int remY = y - r - 1;
                    if (remY >= 0) { sum -= t[remY * w + x]; cnt--; }
                    if (y >= 0) a[y * w + x] = cnt > 0 ? sum / cnt : 0;
                }
            }
        }

        // alpha coretan untuk wilayah fb (koordinat foto asli), dirender ke ukuran tw x th, diperlebar & dihaluskan
        internal static float[] RegionAlpha(Bitmap mask, Size orig, Rectangle fb, int tw, int th, int grow)
        {
            float sx = (float)mask.Width / orig.Width, sy = (float)mask.Height / orig.Height;
            using (Bitmap t = new Bitmap(tw, th, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(t))
                {
                    g.InterpolationMode = InterpolationMode.Bilinear;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(mask, new Rectangle(0, 0, tw, th), new RectangleF(fb.X * sx, fb.Y * sy, fb.Width * sx, fb.Height * sy), GraphicsUnit.Pixel);
                }
                int[] px = ReadPixels(t, new Rectangle(0, 0, tw, th));
                float[] a = new float[px.Length];
                for (int i = 0; i < px.Length; i++) a[i] = ((px[i] >> 24) & 0xFF) / 255f;
                BoxBlur(a, tw, th, grow);
                for (int i = 0; i < a.Length; i++) a[i] = Math.Min(1f, a[i] * 2.5f);
                return a;
            }
        }

        internal static Bitmap Blend(Bitmap orig, Bitmap fill, Rectangle fb, float[] alpha)
        {
            Bitmap outp = ImageUtil.Clone32(orig);
            int[] o = ReadPixels(outp, fb);
            int[] f = ReadPixels(fill, new Rectangle(0, 0, fb.Width, fb.Height));
            for (int i = 0; i < o.Length; i++)
            {
                float a = alpha[i];
                if (a <= 0.001f) continue;
                int oc = o[i], fc = f[i];
                if (a >= 0.999f) { o[i] = (oc & unchecked((int)0xFF000000)) | (fc & 0xFFFFFF); continue; }
                int r = (int)(((oc >> 16) & 0xFF) * (1 - a) + ((fc >> 16) & 0xFF) * a);
                int g = (int)(((oc >> 8) & 0xFF) * (1 - a) + ((fc >> 8) & 0xFF) * a);
                int b = (int)((oc & 0xFF) * (1 - a) + (fc & 0xFF) * a);
                o[i] = (oc & unchecked((int)0xFF000000)) | (r << 16) | (g << 8) | b;
            }
            WritePixels(outp, fb, o);
            return outp;
        }

        // ---------- Hapus objek offline: isi dari sekeliling ----------
        public static Bitmap QuickErase(Bitmap src, Bitmap mask)
        {
            Rectangle mb = MaskBounds(mask);
            if (mb.IsEmpty) throw new Exception("Coret dulu objek yang mau dihapus.");
            int grow = Math.Max(2, Math.Max(src.Width, src.Height) / 500);
            Rectangle fb = FullRegion(mask, src.Size, mb, grow * 4 + 10);
            if (fb.Width < 3 || fb.Height < 3) throw new Exception("Area coretan terlalu kecil.");
            double area = (double)fb.Width * fb.Height;
            double f = area > 1200000 ? Math.Sqrt(area / 1200000.0) : 1.0;
            int ww = Math.Max(3, (int)(fb.Width / f)), hh = Math.Max(3, (int)(fb.Height / f));
            using (Bitmap work = new Bitmap(ww, hh, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(work))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(src, new Rectangle(0, 0, ww, hh), fb, GraphicsUnit.Pixel);
                }
                float[] aw = RegionAlpha(mask, src.Size, fb, ww, hh, Math.Max(1, (int)(grow / f)));
                bool[] hole = new bool[aw.Length];
                int holes = 0;
                for (int i = 0; i < aw.Length; i++) if (aw[i] > 0.03f) { hole[i] = true; holes++; }
                if (holes > 600000) throw new Exception("Area coretan terlalu besar. Hapus sebagian demi sebagian (coret lebih kecil).");
                int[] px = ReadPixels(work, new Rectangle(0, 0, ww, hh));
                OnionFill(px, hole, ww, hh);
                WritePixels(work, new Rectangle(0, 0, ww, hh), px);
                Bitmap fill = (ww == fb.Width && hh == fb.Height) ? ImageUtil.Clone32(work) : ImageUtil.Resize(work, fb.Width, fb.Height);
                try
                {
                    float[] a = RegionAlpha(mask, src.Size, fb, fb.Width, fb.Height, grow);
                    return Blend(src, fill, fb, a);
                }
                finally { fill.Dispose(); }
            }
        }

        static void OnionFill(int[] px, bool[] hole, int w, int h)
        {
            bool[] known = new bool[hole.Length];
            List<int> unknown = new List<int>();
            for (int i = 0; i < hole.Length; i++) { if (hole[i]) unknown.Add(i); else known[i] = true; }
            if (unknown.Count == hole.Length) { for (int i = 0; i < px.Length; i++) px[i] = unchecked((int)0xFF808080); return; }
            int[] dx = { -1, 1, 0, 0, -1, 1, -1, 1 }, dy = { 0, 0, -1, 1, -1, -1, 1, 1 };
            float[] wt = { 1, 1, 1, 1, 0.7f, 0.7f, 0.7f, 0.7f };
            int guard = 0;
            while (unknown.Count > 0 && guard++ < 20000)
            {
                List<int> next = new List<int>();
                List<int> idx = new List<int>(), val = new List<int>();
                foreach (int i in unknown)
                {
                    int x = i % w, y = i / w;
                    float ws = 0, rs = 0, gs = 0, bs = 0;
                    for (int k = 0; k < 8; k++)
                    {
                        int nx = x + dx[k], ny = y + dy[k];
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int j = ny * w + nx;
                        if (!known[j]) continue;
                        int c = px[j];
                        ws += wt[k]; rs += ((c >> 16) & 0xFF) * wt[k]; gs += ((c >> 8) & 0xFF) * wt[k]; bs += (c & 0xFF) * wt[k];
                    }
                    if (ws > 0)
                    {
                        idx.Add(i);
                        val.Add(unchecked((int)0xFF000000) | ((int)(rs / ws) << 16) | ((int)(gs / ws) << 8) | (int)(bs / ws));
                    }
                    else next.Add(i);
                }
                if (idx.Count == 0) break;
                for (int k = 0; k < idx.Count; k++) { px[idx[k]] = val[k]; known[idx[k]] = true; }
                unknown = next;
            }
            // haluskan bagian yang diisi
            int[] tmp = new int[px.Length];
            for (int pass = 0; pass < 3; pass++)
            {
                Array.Copy(px, tmp, px.Length);
                for (int i = 0; i < hole.Length; i++)
                {
                    if (!hole[i]) continue;
                    int x = i % w, y = i / w, n = 0, rs = 0, gs = 0, bs = 0;
                    for (int yy = Math.Max(0, y - 1); yy <= Math.Min(h - 1, y + 1); yy++)
                        for (int xx = Math.Max(0, x - 1); xx <= Math.Min(w - 1, x + 1); xx++)
                        {
                            int c = tmp[yy * w + xx];
                            rs += (c >> 16) & 0xFF; gs += (c >> 8) & 0xFF; bs += c & 0xFF; n++;
                        }
                    px[i] = unchecked((int)0xFF000000) | ((rs / n) << 16) | ((gs / n) << 8) | (bs / n);
                }
            }
        }
    }
}
