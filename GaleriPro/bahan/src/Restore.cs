using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GaleriPro
{
    class RestoreSettings
    {
        public int Dust = 45;      // debu & goresan 0-100
        public int Noise = 30;     // bintik / noise 0-100
        public int Fade = 70;      // warna pudar / menguning 0-100
        public int Contrast = 70;  // kontras otomatis 0-100
        public int Color = 25;     // warna -100..100
        public int Sharpen = 35;   // ketajaman 0-100
        public int Output;         // 0 warna, 1 hitam putih, 2 sepia

        public static RestoreSettings None()
        {
            RestoreSettings s = new RestoreSettings();
            s.Dust = 0; s.Noise = 0; s.Fade = 0; s.Contrast = 0; s.Color = 0; s.Sharpen = 0; s.Output = 0;
            return s;
        }

        public RestoreSettings Copy() { return (RestoreSettings)MemberwiseClone(); }
    }

    // Perbaikan foto lama (offline, tanpa AI)
    static class PhotoRestore
    {
        internal static byte[] Read(Bitmap b)
        {
            Rectangle r = new Rectangle(0, 0, b.Width, b.Height);
            BitmapData d = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                byte[] px = new byte[b.Width * b.Height * 4];
                for (int y = 0; y < b.Height; y++)
                    Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), px, y * b.Width * 4, b.Width * 4);
                return px;
            }
            finally { b.UnlockBits(d); }
        }

        internal static Bitmap Write(byte[] px, int w, int h)
        {
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            b.SetResolution(96, 96);
            BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < h; y++)
                    Marshal.Copy(px, y * w * 4, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), w * 4);
            }
            finally { b.UnlockBits(d); }
            return b;
        }

        internal static byte Clip(float v) { return v < 0 ? (byte)0 : (v > 255 ? (byte)255 : (byte)(v + 0.5f)); }

        public static Bitmap Apply(Bitmap src, RestoreSettings s)
        {
            int w = src.Width, h = src.Height;
            byte[] px = Read(src);
            if (s.Dust > 0 || s.Noise > 0)
            {
                MedianPass(px, w, h, s.Dust, s.Noise);
                if (s.Dust > 60) MedianPass(px, w, h, s.Dust, 0);
            }
            if (s.Fade > 0) WhiteBalance(px, s.Fade / 100f);
            if (s.Contrast > 0) AutoLevels(px, s.Contrast / 100f);
            if (s.Color != 0 && s.Output == 0) Saturation(px, 1f + s.Color / 100f);
            if (s.Sharpen > 0) Sharpen(px, w, h, s.Sharpen / 100f * 1.4f);
            if (s.Output == 1) Gray(px, false);
            else if (s.Output == 2) Gray(px, true);
            return Write(px, w, h);
        }

        // median 3x3: ganti piksel "debu/gores" yang jauh beda dari sekitarnya, dan haluskan noise
        internal static void MedianPass(byte[] px, int w, int h, int dust, int noise)
        {
            if (w < 3 || h < 3) return;
            byte[] src = (byte[])px.Clone();
            int thr = dust > 0 ? (int)(150 - dust * 1.3) : int.MaxValue;
            float nz = noise / 100f * 0.85f;
            int[] v = new int[9];
            int[] m = new int[3];
            int stride = w * 4;
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * stride + x * 4;
                    int diff = 0;
                    for (int c = 0; c < 3; c++)
                    {
                        int k = 0;
                        for (int yy = -1; yy <= 1; yy++)
                        {
                            int row = i + yy * stride + c;
                            v[k++] = src[row - 4]; v[k++] = src[row]; v[k++] = src[row + 4];
                        }
                        // insertion sort 9 nilai
                        for (int a = 1; a < 9; a++)
                        {
                            int t = v[a], b = a - 1;
                            while (b >= 0 && v[b] > t) { v[b + 1] = v[b]; b--; }
                            v[b + 1] = t;
                        }
                        m[c] = v[4];
                        diff += Math.Abs(src[i + c] - v[4]);
                    }
                    if (diff > thr)
                    {
                        px[i] = (byte)m[0]; px[i + 1] = (byte)m[1]; px[i + 2] = (byte)m[2];
                    }
                    else if (nz > 0)
                    {
                        for (int c = 0; c < 3; c++)
                            px[i + c] = Clip(src[i + c] + (m[c] - src[i + c]) * nz);
                    }
                }
            }
        }

        // hilangkan warna kuning/pudar (gray world)
        static void WhiteBalance(byte[] px, float s)
        {
            double sb = 0, sg = 0, sr = 0; long n = 0;
            for (int i = 0; i < px.Length; i += 16) { sb += px[i]; sg += px[i + 1]; sr += px[i + 2]; n++; }
            if (n == 0) return;
            double ab = sb / n, ag = sg / n, ar = sr / n, gray = (ab + ag + ar) / 3;
            if (ab < 1 || ag < 1 || ar < 1) return;
            float gb = (float)Math.Max(0.6, Math.Min(1.8, gray / ab)), gg = (float)Math.Max(0.6, Math.Min(1.8, gray / ag)), gr = (float)Math.Max(0.6, Math.Min(1.8, gray / ar));
            gb = 1 + (gb - 1) * s; gg = 1 + (gg - 1) * s; gr = 1 + (gr - 1) * s;
            byte[] lb = new byte[256], lg = new byte[256], lr = new byte[256];
            for (int v = 0; v < 256; v++) { lb[v] = Clip(v * gb); lg[v] = Clip(v * gg); lr[v] = Clip(v * gr); }
            for (int i = 0; i < px.Length; i += 4) { px[i] = lb[px[i]]; px[i + 1] = lg[px[i + 1]]; px[i + 2] = lr[px[i + 2]]; }
        }

        // kontras otomatis per kanal (hilangkan kesan pudar)
        internal static void AutoLevels(byte[] px, float s)
        {
            int total = px.Length / 4;
            byte[][] luts = new byte[3][];
            for (int c = 0; c < 3; c++)
            {
                int[] hist = new int[256];
                for (int i = c; i < px.Length; i += 4) hist[px[i]]++;
                int cut = (int)(total * 0.005), acc = 0, lo = 0, hi = 255;
                for (int v = 0; v < 256; v++) { acc += hist[v]; if (acc > cut) { lo = v; break; } }
                acc = 0;
                for (int v = 255; v >= 0; v--) { acc += hist[v]; if (acc > cut) { hi = v; break; } }
                byte[] lut = new byte[256];
                for (int v = 0; v < 256; v++)
                {
                    float t = hi - lo < 12 ? v : (v - lo) * 255f / (hi - lo);
                    lut[v] = Clip(v + (Math.Max(0, Math.Min(255, t)) - v) * s);
                }
                luts[c] = lut;
            }
            for (int i = 0; i < px.Length; i += 4) { px[i] = luts[0][px[i]]; px[i + 1] = luts[1][px[i + 1]]; px[i + 2] = luts[2][px[i + 2]]; }
        }

        internal static void Saturation(byte[] px, float k)
        {
            for (int i = 0; i < px.Length; i += 4)
            {
                float b = px[i], g = px[i + 1], r = px[i + 2];
                float l = 0.299f * r + 0.587f * g + 0.114f * b;
                px[i] = Clip(l + (b - l) * k); px[i + 1] = Clip(l + (g - l) * k); px[i + 2] = Clip(l + (r - l) * k);
            }
        }

        static void Sharpen(byte[] px, int w, int h, float amt)
        {
            if (w < 3 || h < 3) return;
            byte[] src = (byte[])px.Clone();
            int stride = w * 4;
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * stride + x * 4;
                    for (int c = 0; c < 3; c++)
                    {
                        int j = i + c;
                        int sum = src[j - stride - 4] + src[j - stride] + src[j - stride + 4] + src[j - 4] + src[j] + src[j + 4] +
                                  src[j + stride - 4] + src[j + stride] + src[j + stride + 4];
                        float blur = sum / 9f;
                        px[j] = Clip(src[j] + (src[j] - blur) * amt);
                    }
                }
            }
        }

        static void Gray(byte[] px, bool sepia)
        {
            for (int i = 0; i < px.Length; i += 4)
            {
                float l = 0.299f * px[i + 2] + 0.587f * px[i + 1] + 0.114f * px[i];
                if (!sepia) { byte g = Clip(l); px[i] = g; px[i + 1] = g; px[i + 2] = g; }
                else { px[i + 2] = Clip(l * 1.07f + 20); px[i + 1] = Clip(l * 0.95f + 8); px[i] = Clip(l * 0.78f); }
            }
        }
    }

    // ================== Dialog perbaikan foto lama ==================
    class RestoreDialog : DarkDialog
    {
        Bitmap small;
        PictureBox picBefore, picAfter;
        TrackBar tbDust, tbNoise, tbFade, tbContrast, tbColor, tbSharpen;
        ComboBox cboOut;
        System.Windows.Forms.Timer t;
        bool loading = true;
        public RestoreSettings Settings = new RestoreSettings();

        public RestoreDialog(Bitmap src) : base("Perbaiki Foto Lama", 760, 640)
        {
            double sc = Math.Min(1.0, Math.Min(720.0 / src.Width, 600.0 / src.Height));
            small = ImageUtil.Resize(src, Math.Max(1, (int)(src.Width * sc)), Math.Max(1, (int)(src.Height * sc)));

            L("Sebelum", 12, 8, 200);
            Label la = L("Sesudah", 388, 8, 200); la.ForeColor = Theme.Star;
            picBefore = Pic(12, 28); picAfter = Pic(388, 28);
            picBefore.Image = ImageUtil.Clone32(small);

            int y = 344;
            tbDust = Row("Debu & goresan", y, 0, 100); y += 36;
            tbNoise = Row("Kurangi bintik / noise", y, 0, 100); y += 36;
            tbFade = Row("Perbaiki warna pudar / kuning", y, 0, 100); y += 36;
            tbContrast = Row("Kontras otomatis", y, 0, 100); y += 36;
            tbColor = Row("Warna (saturasi)", y, -100, 100); y += 36;
            tbSharpen = Row("Ketajaman", y, 0, 100); y += 40;

            L("Hasil", 12, y + 4, 60);
            cboOut = new ComboBox(); cboOut.DropDownStyle = ComboBoxStyle.DropDownList;
            cboOut.Items.AddRange(new object[] { "Berwarna", "Hitam putih", "Sepia (klasik)" });
            cboOut.Location = new Point(212, y); cboOut.Width = 160;
            cboOut.SelectedIndexChanged += delegate { Changed(); };
            Controls.Add(cboOut);
            Label tip = L("Bagian robek / bolong: setelah ini pakai Hapus Objek (E).", 388, y + 4, 360);
            tip.ForeColor = Theme.Dim;
            y += 40;

            Button auto = Btn("Otomatis", 12, y, 100, DialogResult.None);
            auto.Click += delegate { SetValues(new RestoreSettings()); };
            Button reset = Btn("Reset", 118, y, 80, DialogResult.None);
            reset.Click += delegate { SetValues(RestoreSettings.None()); };
            AcceptButton = Btn("Terapkan", 572, y, 84, DialogResult.OK);
            CancelButton = Btn("Batal", 664, y, 84, DialogResult.Cancel);

            t = new System.Windows.Forms.Timer(); t.Interval = 150;
            t.Tick += delegate { t.Stop(); UpdatePreview(); };
            Finish();
            SetValues(new RestoreSettings());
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

        TrackBar Row(string name, int y, int min, int max)
        {
            L(name, 12, y + 6, 196);
            TrackBar tb = new TrackBar();
            tb.Minimum = min; tb.Maximum = max; tb.TickFrequency = 10; tb.SmallChange = 5; tb.LargeChange = 10;
            tb.Location = new Point(206, y); tb.Width = 480; tb.BackColor = Theme.Panel;
            Controls.Add(tb);
            Label v = L("0", 692, y + 6, 56);
            tb.ValueChanged += delegate { v.Text = tb.Value.ToString(); Changed(); };
            return tb;
        }

        void SetValues(RestoreSettings s)
        {
            bool old = loading; loading = true;
            tbDust.Value = s.Dust; tbNoise.Value = s.Noise; tbFade.Value = s.Fade;
            tbContrast.Value = s.Contrast; tbColor.Value = s.Color; tbSharpen.Value = s.Sharpen;
            cboOut.SelectedIndex = s.Output;
            loading = old;
            Changed();
        }

        void Read()
        {
            Settings.Dust = tbDust.Value; Settings.Noise = tbNoise.Value; Settings.Fade = tbFade.Value;
            Settings.Contrast = tbContrast.Value; Settings.Color = tbColor.Value; Settings.Sharpen = tbSharpen.Value;
            Settings.Output = Math.Max(0, cboOut.SelectedIndex);
        }

        void Changed()
        {
            if (loading) return;
            t.Stop(); t.Start();
        }

        void UpdatePreview()
        {
            Read();
            Cursor = Cursors.WaitCursor;
            try
            {
                Bitmap nb = PhotoRestore.Apply(small, Settings);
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
