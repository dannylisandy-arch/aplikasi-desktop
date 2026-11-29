using System;
using System.Drawing;
using System.Windows.Forms;

namespace GaleriPro
{
    class GlassSettings
    {
        public int Strength = 60;    // hapus kabut / silau kaca 0-100
        public int Highlights = 40;  // turunkan pantulan terang 0-100
        public int Color = 30;       // kembalikan warna 0-100
        public int Contrast = 35;    // kontras 0-100
        public bool OnlySel;
        public RectangleF Area;      // koordinat foto (bila OnlySel)

        public GlassSettings Copy() { return (GlassSettings)MemberwiseClone(); }
    }

    // Hapus efek kaca / silau / pantulan (offline). Model: foto = asli * t + putih * (1 - t)
    static class GlassFix
    {
        static void BoxBlur(float[] a, int w, int h, int r)
        {
            if (r < 1) return;
            float[] t = new float[a.Length];
            for (int y = 0; y < h; y++)
            {
                int row = y * w; float sum = 0; int cnt = 0;
                for (int x = -r; x < w; x++)
                {
                    if (x + r < w) { sum += a[row + x + r]; cnt++; }
                    if (x - r - 1 >= 0) { sum -= a[row + x - r - 1]; cnt--; }
                    if (x >= 0) t[row + x] = sum / Math.Max(1, cnt);
                }
            }
            for (int x = 0; x < w; x++)
            {
                float sum = 0; int cnt = 0;
                for (int y = -r; y < h; y++)
                {
                    if (y + r < h) { sum += t[(y + r) * w + x]; cnt++; }
                    if (y - r - 1 >= 0) { sum -= t[(y - r - 1) * w + x]; cnt--; }
                    if (y >= 0) a[y * w + x] = sum / Math.Max(1, cnt);
                }
            }
        }

        static float[] MinFilter(float[] a, int w, int h, int r)
        {
            float[] o = new float[a.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float m = 255;
                    for (int yy = Math.Max(0, y - r); yy <= Math.Min(h - 1, y + r); yy++)
                        for (int xx = Math.Max(0, x - r); xx <= Math.Min(w - 1, x + r); xx++)
                        { float v = a[yy * w + xx]; if (v < m) m = v; }
                    o[y * w + x] = m;
                }
            return o;
        }

        public static Bitmap Apply(Bitmap src, GlassSettings s)
        {
            int w = src.Width, h = src.Height;
            byte[] px = PhotoRestore.Read(src);
            byte[] orig = s.OnlySel ? (byte[])px.Clone() : null;

            // peta "kabut putih" di resolusi kecil
            int lw = Math.Max(2, Math.Min(w, 420));
            float f = (float)lw / w;
            int lh = Math.Max(2, (int)Math.Round(h * f));
            float[] dark = new float[lw * lh];
            for (int y = 0; y < lh; y++)
            {
                int sy = Math.Min(h - 1, (int)(y / f));
                for (int x = 0; x < lw; x++)
                {
                    int sx = Math.Min(w - 1, (int)(x / f));
                    int i = (sy * w + sx) * 4;
                    dark[y * lw + x] = Math.Min(px[i], Math.Min(px[i + 1], px[i + 2]));
                }
            }
            dark = MinFilter(dark, lw, lh, 2);
            int r = Math.Max(3, lw / 30);
            BoxBlur(dark, lw, lh, r);
            BoxBlur(dark, lw, lh, r);

            // cahaya pantulan (A) = titik paling terang
            int[] hist = new int[256]; int n = 0;
            for (int i = 0; i < px.Length; i += 32) { hist[Math.Max(px[i], Math.Max(px[i + 1], px[i + 2]))]++; n++; }
            int acc = 0, A = 255;
            for (int v = 255; v >= 0; v--) { acc += hist[v]; if (acc > n * 0.01) { A = Math.Max(150, v); break; } }

            float omega = s.Strength / 100f * 0.92f;
            float hl = s.Highlights / 100f;
            for (int y = 0; y < h; y++)
            {
                float fy = Math.Min(lh - 1.001f, y * f);
                int y0 = (int)fy; float ty = fy - y0;
                for (int x = 0; x < w; x++)
                {
                    float fx = Math.Min(lw - 1.001f, x * f);
                    int x0 = (int)fx; float tx = fx - x0;
                    int k = y0 * lw + x0;
                    float v = (dark[k] * (1 - tx) + dark[k + 1] * tx) * (1 - ty) + (dark[k + lw] * (1 - tx) + dark[k + lw + 1] * tx) * ty;
                    float t = Math.Max(0.22f, 1f - omega * v / A);
                    int i = (y * w + x) * 4;
                    float b = (px[i] - A) / t + A, g = (px[i + 1] - A) / t + A, rr = (px[i + 2] - A) / t + A;
                    if (hl > 0)
                    {
                        float l = 0.299f * rr + 0.587f * g + 0.114f * b;
                        if (l > 185)
                        {
                            float nl = 185 + (l - 185) * (1 - hl * 0.75f);
                            float k2 = nl / l;
                            b *= k2; g *= k2; rr *= k2;
                        }
                    }
                    px[i] = PhotoRestore.Clip(b); px[i + 1] = PhotoRestore.Clip(g); px[i + 2] = PhotoRestore.Clip(rr);
                }
            }
            if (s.Contrast > 0) PhotoRestore.AutoLevels(px, s.Contrast / 100f);
            if (s.Color > 0) PhotoRestore.Saturation(px, 1f + s.Color / 100f * 0.8f);

            if (orig != null)
            {
                // hanya area terpilih, tepi dihaluskan
                RectangleF a = s.Area;
                float fe = Math.Max(2f, Math.Min(a.Width, a.Height) * 0.04f);
                int xa = Math.Max(0, (int)a.Left), xb = Math.Min(w, (int)Math.Ceiling(a.Right));
                int ya = Math.Max(0, (int)a.Top), yb = Math.Min(h, (int)Math.Ceiling(a.Bottom));
                byte[] outp = orig;
                for (int y = ya; y < yb; y++)
                    for (int x = xa; x < xb; x++)
                    {
                        float d = Math.Min(Math.Min(x - a.Left, a.Right - x), Math.Min(y - a.Top, a.Bottom - y));
                        float al = Math.Max(0, Math.Min(1, d / fe));
                        int i = (y * w + x) * 4;
                        for (int c = 0; c < 3; c++) outp[i + c] = PhotoRestore.Clip(orig[i + c] * (1 - al) + px[i + c] * al);
                    }
                px = outp;
            }
            return PhotoRestore.Write(px, w, h);
        }
    }

    class GlassDialog : DarkDialog
    {
        Bitmap small;
        float scale;
        PictureBox picBefore, picAfter;
        TrackBar tbStrength, tbHigh, tbColor, tbContrast;
        CheckBox chkSel;
        System.Windows.Forms.Timer t;
        bool loading = true;
        RectangleF area;
        public GlassSettings Settings = new GlassSettings();

        public GlassDialog(Bitmap src, RectangleF selection) : base("Hapus Efek Kaca / Silau", 760, 560)
        {
            area = selection;
            double sc = Math.Min(1.0, Math.Min(720.0 / src.Width, 600.0 / src.Height));
            scale = (float)sc;
            small = ImageUtil.Resize(src, Math.Max(1, (int)(src.Width * sc)), Math.Max(1, (int)(src.Height * sc)));
            L("Sebelum", 12, 8, 200);
            Label la = L("Sesudah", 388, 8, 200); la.ForeColor = Theme.Star;
            picBefore = Pic(12, 28); picAfter = Pic(388, 28);
            picBefore.Image = ImageUtil.Clone32(small);
            int y = 344;
            tbStrength = Row("Hapus kabut / silau kaca", y); y += 36;
            tbHigh = Row("Turunkan pantulan terang", y); y += 36;
            tbColor = Row("Kembalikan warna", y); y += 36;
            tbContrast = Row("Kontras", y); y += 38;
            chkSel = new CheckBox();
            chkSel.Text = "Hanya area terpilih (seret di foto sebelum membuka alat ini)";
            chkSel.Location = new Point(12, y); chkSel.Width = 520;
            chkSel.Enabled = area.Width >= 2 && area.Height >= 2;
            chkSel.Checked = chkSel.Enabled;
            chkSel.CheckedChanged += delegate { Changed(); };
            Controls.Add(chkSel);
            y += 34;
            Button auto = Btn("Otomatis", 12, y, 100, DialogResult.None);
            auto.Click += delegate { SetValues(new GlassSettings()); };
            Button kuat = Btn("Silau berat", 118, y, 100, DialogResult.None);
            kuat.Click += delegate { GlassSettings g = new GlassSettings(); g.Strength = 90; g.Highlights = 70; g.Color = 45; g.Contrast = 50; SetValues(g); };
            AcceptButton = Btn("Terapkan", 572, y, 84, DialogResult.OK);
            CancelButton = Btn("Batal", 664, y, 84, DialogResult.Cancel);
            t = new System.Windows.Forms.Timer(); t.Interval = 150;
            t.Tick += delegate { t.Stop(); UpdatePreview(); };
            Finish();
            SetValues(new GlassSettings());
            loading = false;
            UpdatePreview();
            FormClosed += delegate
            {
                t.Stop();
                if (picBefore.Image != null) picBefore.Image.Dispose();
                if (picAfter.Image != null) picAfter.Image.Dispose();
                small.Dispose();
            };
        }

        PictureBox Pic(int x, int y)
        {
            PictureBox p = new PictureBox();
            p.Location = new Point(x, y); p.Size = new Size(360, 300);
            p.SizeMode = PictureBoxSizeMode.Zoom; p.BackColor = System.Drawing.Color.Black;
            Controls.Add(p);
            return p;
        }

        TrackBar Row(string name, int y)
        {
            L(name, 12, y + 6, 196);
            TrackBar tb = new TrackBar();
            tb.Minimum = 0; tb.Maximum = 100; tb.TickFrequency = 10; tb.SmallChange = 5; tb.LargeChange = 10;
            tb.Location = new Point(206, y); tb.Width = 480; tb.BackColor = Theme.Panel;
            Controls.Add(tb);
            Label v = L("0", 692, y + 6, 56);
            tb.ValueChanged += delegate { v.Text = tb.Value.ToString(); Changed(); };
            return tb;
        }

        void SetValues(GlassSettings s)
        {
            bool old = loading; loading = true;
            tbStrength.Value = s.Strength; tbHigh.Value = s.Highlights; tbColor.Value = s.Color; tbContrast.Value = s.Contrast;
            loading = old;
            Changed();
        }

        void Read()
        {
            Settings.Strength = tbStrength.Value; Settings.Highlights = tbHigh.Value;
            Settings.Color = tbColor.Value; Settings.Contrast = tbContrast.Value;
            Settings.OnlySel = chkSel.Checked && chkSel.Enabled;
            Settings.Area = area;
        }

        void Changed()
        {
            if (loading) return;
            t.Stop(); t.Start();
        }

        void UpdatePreview()
        {
            Read();
            GlassSettings p = Settings.Copy();
            p.Area = new RectangleF(area.X * scale, area.Y * scale, area.Width * scale, area.Height * scale);
            Cursor = Cursors.WaitCursor;
            try
            {
                Bitmap nb = GlassFix.Apply(small, p);
                Image old = picAfter.Image;
                picAfter.Image = nb;
                if (old != null) old.Dispose();
            }
            catch { }
            finally { Cursor = Cursors.Default; }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Read();
            base.OnFormClosing(e);
        }
    }
}
