using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace GaleriPro
{
    // ================== Kerangka alat edit generik ==================
    enum PKind { Slider, Choice, Color, Text, Check }

    class TParam
    {
        public string Name; public PKind Kind; public int Min, Max, Def;
        public string[] Choices; public Color DefColor; public string DefText = ""; public bool DefCheck;

        public static TParam S(string n, int min, int max, int def) { TParam p = new TParam(); p.Name = n; p.Kind = PKind.Slider; p.Min = min; p.Max = max; p.Def = def; return p; }
        public static TParam C(string n, params string[] ch) { TParam p = new TParam(); p.Name = n; p.Kind = PKind.Choice; p.Choices = ch; return p; }
        public static TParam Col(string n, Color c) { TParam p = new TParam(); p.Name = n; p.Kind = PKind.Color; p.DefColor = c; return p; }
        public static TParam T(string n, string def) { TParam p = new TParam(); p.Name = n; p.Kind = PKind.Text; p.DefText = def; return p; }
        public static TParam B(string n, bool def) { TParam p = new TParam(); p.Name = n; p.Kind = PKind.Check; p.DefCheck = def; return p; }
    }

    class TVals
    {
        public object[] V;
        public int I(int i) { return (int)V[i]; }
        public float F(int i) { return (int)V[i]; }
        public Color Col(int i) { return (Color)V[i]; }
        public string S(int i) { return (string)V[i]; }
        public bool B(int i) { return (bool)V[i]; }
    }

    delegate Bitmap TOp(Bitmap src, TVals v, float scale);
    delegate void ToolHandler(EditTool t);

    class EditTool
    {
        public string Group, Name, Icon, Help = "";
        public TParam[] Params = new TParam[0];
        public TOp Op;
        public bool SelAware = true;
        public string Action; // alat khusus yang ditangani viewer (kuas, teks, crop, dll)

        public TVals Defaults()
        {
            TVals v = new TVals();
            v.V = new object[Params.Length];
            for (int i = 0; i < Params.Length; i++)
            {
                TParam p = Params[i];
                if (p.Kind == PKind.Slider) v.V[i] = p.Def;
                else if (p.Kind == PKind.Choice) v.V[i] = 0;
                else if (p.Kind == PKind.Color) v.V[i] = p.DefColor;
                else if (p.Kind == PKind.Text) v.V[i] = p.DefText;
                else v.V[i] = p.DefCheck;
            }
            return v;
        }
    }

    // ================== Daftar alat (Edit Mode) ==================
    static class EditTools
    {
        public static readonly List<EditTool> All = new List<EditTool>();
        public static readonly string[] Groups = { "Kreatif (ala CapCut)", "Seleksi", "Perbaikan", "Tambah", "Geometri", "Eksposur / Pencahayaan", "Warna", "Detail" };

        static EditTool Act(string g, string n, string icon, string action, string help)
        {
            EditTool t = new EditTool(); t.Group = g; t.Name = n; t.Icon = icon; t.Action = action; t.Help = help;
            All.Add(t); return t;
        }

        static EditTool Tool(string g, string n, string icon, string help, TOp op, params TParam[] ps)
        {
            EditTool t = new EditTool(); t.Group = g; t.Name = n; t.Icon = icon; t.Op = op; t.Params = ps; t.Help = help;
            All.Add(t); return t;
        }

        static EditTools()
        {
            Act("Kreatif (ala CapCut)", "Studio Kreatif", "studio", "studio", "Filter sekali klik, efek, teks bergaya, stiker, kanvas & bingkai, hapus latar.");
            Act("Kreatif (ala CapCut)", "Kolase Foto", "collage", "collage", "Gabungkan 2-9 foto dalam satu tata letak.");
            Act("Seleksi", "Pilih area (seret di foto)", "crop", "sel-area", "Seret di foto. Alat edit lain bisa diterapkan hanya pada area ini.");
            Act("Seleksi", "Pilih semua", "fit", "sel-all", "");
            Act("Seleksi", "Hapus seleksi", "delete", "sel-none", "");

            Act("Perbaikan", "Mata Merah", "view", "redeye", "Coret mata yang merah.");
            Act("Perbaikan", "Alat Perbaikan (hapus objek)", "erase", "erase", "");
            Act("Perbaikan", "Perbaiki Foto Lama", "restore", "restore", "");
            Act("Perbaikan", "Hapus Efek Kaca / Silau", "glass", "glass", "");

            Act("Tambah", "Teks", "text", "text", "");
            Tool("Tambah", "Watermark", "text", "Tulisan transparan, mis. nama / hak cipta.", Ops.Watermark,
                TParam.T("Teks", "© " + Environment.UserName),
                TParam.C("Posisi", "Kanan bawah", "Kiri bawah", "Tengah", "Kanan atas", "Kiri atas", "Ubin berulang (miring)"),
                TParam.S("Ukuran (%)", 2, 30, 6), TParam.S("Opasitas (%)", 5, 100, 55), TParam.Col("Warna", Color.White));
            EditTool brd = Tool("Tambah", "Bingkai", "fit", "Menambah bingkai di sekeliling foto.", Ops.Borders,
                TParam.S("Tebal (%)", 1, 30, 5), TParam.Col("Warna", Color.White), TParam.S("Sudut membulat (%)", 0, 50, 0));
            brd.SelAware = false;
            Tool("Tambah", "Vignette", "photo", "Menggelapkan / menerangkan tepi foto.", Ops.Vignette,
                TParam.S("Kekuatan", -100, 100, 50), TParam.S("Ukuran", 0, 100, 45), TParam.S("Kehalusan", 0, 100, 60));
            Tool("Tambah", "Efek Khusus", "restore", "", Ops.Effects,
                TParam.C("Efek", "Sepia", "Negatif", "Emboss", "Sketsa pensil", "Mosaik", "Posterize", "Foto lama", "Cross-process", "Lomo", "Kartun"),
                TParam.S("Kekuatan (%)", 0, 100, 100));
            Act("Tambah", "Alat Gambar", "edit", "draw", "Pena, garis, panah, kotak, elips, stabilo.");

            EditTool rot = Tool("Geometri", "Putar", "rotr", "Luruskan foto miring.", Ops.Rotate,
                TParam.S("Sudut (x0,1 derajat)", -450, 450, 0), TParam.C("Tepi", "Potong otomatis (tanpa tepi kosong)", "Isi putih", "Isi hitam"));
            rot.SelAware = false;
            EditTool rq = Act("Geometri", "Putar 90° kiri", "rotl", "rot-l", ""); rq.SelAware = false;
            EditTool rq2 = Act("Geometri", "Putar 90° kanan", "rotr", "rot-r", ""); rq2.SelAware = false;
            Tool("Geometri", "Balik", "fit", "", Ops.Flip, TParam.C("Arah", "Horizontal (cermin)", "Vertikal"));
            Act("Geometri", "Crop", "crop", "crop", "");
            EditTool per = Tool("Geometri", "Koreksi Perspektif", "fit", "Luruskan bangunan / dokumen yang miring.", Ops.Perspective,
                TParam.S("Vertikal", -100, 100, 0), TParam.S("Horizontal", -100, 100, 0), TParam.B("Potong tepi kosong", true));
            per.SelAware = false;
            EditTool lens = Tool("Geometri", "Koreksi Distorsi Lensa", "fit", "Positif = koreksi barrel (melengkung keluar).", Ops.Lens,
                TParam.S("Jumlah", -100, 100, 0), TParam.B("Potong tepi kosong", true));
            lens.SelAware = false;
            Act("Geometri", "Ubah Ukuran", "fit", "resize", "");

            Tool("Eksposur / Pencahayaan", "Eksposur", "info", "", Ops.Exposure,
                TParam.S("Eksposur", -100, 100, 0), TParam.S("Kontras", -100, 100, 0), TParam.S("Isi cahaya", 0, 100, 0));
            Tool("Eksposur / Pencahayaan", "Levels", "info", "", Ops.Levels,
                TParam.S("Titik hitam", 0, 250, 0), TParam.S("Titik putih", 5, 255, 255), TParam.S("Gamma (x0,01)", 10, 300, 100),
                TParam.C("Kanal", "RGB", "Merah", "Hijau", "Biru"));
            Tool("Eksposur / Pencahayaan", "Auto Levels", "info", "", Ops.AutoLevels,
                TParam.S("Kekuatan", 0, 100, 80), TParam.C("Mode", "Per kanal (perbaiki warna)", "Kontras saja"));
            Tool("Eksposur / Pencahayaan", "Kurva Nada", "info", "", Ops.Curves,
                TParam.S("Bayangan", -100, 100, 0), TParam.S("Gelap", -100, 100, 0), TParam.S("Terang", -100, 100, 0), TParam.S("Sorotan", -100, 100, 0));
            Tool("Eksposur / Pencahayaan", "Pencahayaan (bayangan / sorotan)", "info", "Terangkan bagian gelap & pulihkan bagian terlalu terang.", Ops.Lighting,
                TParam.S("Terangkan bayangan", 0, 100, 40), TParam.S("Pulihkan sorotan", 0, 100, 20));
            Act("Eksposur / Pencahayaan", "Dodge & Burn (kuas)", "edit", "dodge", "Terangkan / gelapkan area dengan kuas.");

            Tool("Warna", "White Balance", "restore", "", Ops.WhiteBalance,
                TParam.S("Suhu (biru - kuning)", -100, 100, 0), TParam.S("Tint (hijau - magenta)", -100, 100, 0), TParam.B("Otomatis (abu-abu netral)", false));
            Tool("Warna", "Warna Lanjutan", "restore", "", Ops.AdvancedColor,
                TParam.S("Hue (rona)", -180, 180, 0), TParam.S("Saturasi", -100, 100, 0), TParam.S("Vibrance", -100, 100, 0), TParam.S("Kecerahan", -100, 100, 0));
            Tool("Warna", "Keseimbangan Warna", "restore", "", Ops.ColorBalance,
                TParam.C("Rentang", "Semua", "Bayangan", "Tengah", "Sorotan"),
                TParam.S("Cyan - Merah", -100, 100, 0), TParam.S("Magenta - Hijau", -100, 100, 0), TParam.S("Kuning - Biru", -100, 100, 0));
            Tool("Warna", "Hitam Putih", "restore", "", Ops.BlackWhite,
                TParam.S("Merah (%)", -50, 200, 40), TParam.S("Hijau (%)", -50, 200, 40), TParam.S("Biru (%)", -50, 200, 20),
                TParam.S("Kontras", -100, 100, 0), TParam.C("Nada", "Netral", "Sepia", "Biru (cyanotype)", "Hijau teh"));
            Tool("Warna", "Split Tone", "restore", "", Ops.SplitTone,
                TParam.S("Hue sorotan", 0, 360, 45), TParam.S("Saturasi sorotan", 0, 100, 25),
                TParam.S("Hue bayangan", 0, 360, 210), TParam.S("Saturasi bayangan", 0, 100, 25), TParam.S("Keseimbangan", -100, 100, 0));

            Tool("Detail", "Pertajam", "info", "", Ops.Sharpen,
                TParam.S("Jumlah (%)", 0, 300, 80), TParam.S("Radius", 1, 10, 2), TParam.S("Ambang", 0, 50, 3));
            Tool("Detail", "Blur", "info", "", Ops.Blur,
                TParam.C("Jenis", "Halus (gaussian)", "Gerak horizontal"), TParam.S("Radius", 1, 60, 4));
            Tool("Detail", "Noise", "info", "", Ops.Noise,
                TParam.C("Mode", "Kurangi noise / bintik", "Tambah grain (film)"), TParam.S("Jumlah", 0, 100, 40));
            Tool("Detail", "Kejernihan (Clarity)", "info", "Kontras lokal: detail lebih tegas / lebih lembut.", Ops.Clarity,
                TParam.S("Jumlah", -100, 100, 40));
        }

        // hasil hanya dipakai di dalam area seleksi, tepi dihaluskan
        public static Bitmap SelBlend(Bitmap orig, Bitmap res, RectangleF a)
        {
            if (orig.Width != res.Width || orig.Height != res.Height) return ImageUtil.Clone32(res);
            int w = orig.Width, h = orig.Height;
            byte[] o = PhotoRestore.Read(orig), r = PhotoRestore.Read(res);
            float fe = Math.Max(2f, Math.Min(a.Width, a.Height) * 0.04f);
            int xa = Math.Max(0, (int)a.Left), xb = Math.Min(w, (int)Math.Ceiling(a.Right));
            int ya = Math.Max(0, (int)a.Top), yb = Math.Min(h, (int)Math.Ceiling(a.Bottom));
            for (int y = ya; y < yb; y++)
                for (int x = xa; x < xb; x++)
                {
                    float d = Math.Min(Math.Min(x - a.Left, a.Right - x), Math.Min(y - a.Top, a.Bottom - y));
                    float al = Math.Max(0, Math.Min(1, d / fe));
                    int i = (y * w + x) * 4;
                    for (int c = 0; c < 4; c++) o[i + c] = PhotoRestore.Clip(o[i + c] * (1 - al) + r[i + c] * al);
                }
            return PhotoRestore.Write(o, w, h);
        }
    }

    // ================== Algoritma ==================
    static class Ops
    {
        static byte Cl(float v) { return PhotoRestore.Clip(v); }
        static float Lum(byte[] p, int i) { return 0.299f * p[i + 2] + 0.587f * p[i + 1] + 0.114f * p[i]; }

        static void ApplyLut(byte[] px, byte[] lr, byte[] lg, byte[] lb)
        {
            for (int i = 0; i < px.Length; i += 4) { px[i] = lb[px[i]]; px[i + 1] = lg[px[i + 1]]; px[i + 2] = lr[px[i + 2]]; }
        }

        // blur kotak per kanal (separable)
        static byte[] BoxBlur(byte[] src, int w, int h, int r, bool vertical)
        {
            byte[] tmp = new byte[src.Length];
            int stride = w * 4;
            for (int y = 0; y < h; y++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int sum = 0, cnt = 0;
                    for (int x = -r; x < w; x++)
                    {
                        if (x + r < w) { sum += src[y * stride + (x + r) * 4 + c]; cnt++; }
                        if (x - r - 1 >= 0) { sum -= src[y * stride + (x - r - 1) * 4 + c]; cnt--; }
                        if (x >= 0) tmp[y * stride + x * 4 + c] = (byte)(sum / Math.Max(1, cnt));
                    }
                }
            }
            if (!vertical) return tmp;
            byte[] outp = new byte[src.Length];
            for (int x = 0; x < w; x++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int sum = 0, cnt = 0;
                    for (int y = -r; y < h; y++)
                    {
                        if (y + r < h) { sum += tmp[(y + r) * stride + x * 4 + c]; cnt++; }
                        if (y - r - 1 >= 0) { sum -= tmp[(y - r - 1) * stride + x * 4 + c]; cnt--; }
                        if (y >= 0) outp[y * stride + x * 4 + c] = (byte)(sum / Math.Max(1, cnt));
                    }
                }
            }
            return outp;
        }

        static byte[] Gauss(byte[] px, int w, int h, int r)
        {
            r = Math.Max(1, r);
            byte[] a = BoxBlur(px, w, h, r, true);
            a = BoxBlur(a, w, h, r, true);
            return BoxBlur(a, w, h, Math.Max(1, r / 2), true);
        }

        static float[] LumBlur(byte[] px, int w, int h, int r)
        {
            float[] l = new float[w * h];
            for (int i = 0, j = 0; j < l.Length; i += 4, j++) l[j] = Lum(px, i) / 255f;
            float[] t = new float[l.Length];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < h; y++)
                {
                    float sum = 0; int cnt = 0;
                    for (int x = -r; x < w; x++)
                    {
                        if (x + r < w) { sum += l[y * w + x + r]; cnt++; }
                        if (x - r - 1 >= 0) { sum -= l[y * w + x - r - 1]; cnt--; }
                        if (x >= 0) t[y * w + x] = sum / Math.Max(1, cnt);
                    }
                }
                for (int x = 0; x < w; x++)
                {
                    float sum = 0; int cnt = 0;
                    for (int y = -r; y < h; y++)
                    {
                        if (y + r < h) { sum += t[(y + r) * w + x]; cnt++; }
                        if (y - r - 1 >= 0) { sum -= t[(y - r - 1) * w + x]; cnt--; }
                        if (y >= 0) l[y * w + x] = sum / Math.Max(1, cnt);
                    }
                }
            }
            return l;
        }

        static void Sample(byte[] s, int w, int h, float x, float y, byte[] o, int oi)
        {
            if (x < 0 || y < 0 || x > w - 1 || y > h - 1) { o[oi] = 255; o[oi + 1] = 255; o[oi + 2] = 255; o[oi + 3] = 0; return; }
            int x0 = (int)x, y0 = (int)y, x1 = Math.Min(w - 1, x0 + 1), y1 = Math.Min(h - 1, y0 + 1);
            float tx = x - x0, ty = y - y0;
            int a = (y0 * w + x0) * 4, b = (y0 * w + x1) * 4, c = (y1 * w + x0) * 4, d = (y1 * w + x1) * 4;
            for (int k = 0; k < 4; k++)
            {
                float top = s[a + k] * (1 - tx) + s[b + k] * tx, bot = s[c + k] * (1 - tx) + s[d + k] * tx;
                o[oi + k] = Cl(top * (1 - ty) + bot * ty);
            }
        }

        // ---------- Tambah ----------
        public static Bitmap Watermark(Bitmap src, TVals v, float scale)
        {
            Bitmap b = ImageUtil.Clone32(src);
            string text = v.S(0);
            if (string.IsNullOrEmpty(text)) return b;
            int pos = v.I(1);
            float size = Math.Max(6f, Math.Min(b.Width, b.Height) * v.I(2) / 100f);
            int alpha = (int)(v.I(3) * 2.55f);
            Color col = v.Col(4);
            using (Graphics g = Graphics.FromImage(b))
            using (Font f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush fg = new SolidBrush(Color.FromArgb(alpha, col)))
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(alpha / 2, col.GetBrightness() > 0.5f ? Color.Black : Color.White)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                SizeF ts = g.MeasureString(text, f);
                float m = size * 0.6f, off = Math.Max(1f, size * 0.06f);
                if (pos == 5)
                {
                    g.TranslateTransform(b.Width / 2f, b.Height / 2f);
                    g.RotateTransform(-30);
                    float diag = (float)Math.Sqrt(b.Width * (double)b.Width + b.Height * (double)b.Height);
                    for (float y = -diag / 2; y < diag / 2; y += ts.Height * 3f)
                        for (float x = -diag / 2; x < diag / 2; x += ts.Width + size * 2)
                        {
                            g.DrawString(text, f, sh, x + off, y + off);
                            g.DrawString(text, f, fg, x, y);
                        }
                    return b;
                }
                float px = b.Width - ts.Width - m, py = b.Height - ts.Height - m;
                if (pos == 1) { px = m; }
                else if (pos == 2) { px = (b.Width - ts.Width) / 2; py = (b.Height - ts.Height) / 2; }
                else if (pos == 3) { py = m; }
                else if (pos == 4) { px = m; py = m; }
                g.DrawString(text, f, sh, px + off, py + off);
                g.DrawString(text, f, fg, px, py);
            }
            return b;
        }

        public static Bitmap Borders(Bitmap src, TVals v, float scale)
        {
            int t = Math.Max(1, (int)(Math.Min(src.Width, src.Height) * v.I(0) / 100f));
            Bitmap b = new Bitmap(src.Width + t * 2, src.Height + t * 2, PixelFormat.Format32bppArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(v.Col(1));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int rad = (int)(Math.Min(src.Width, src.Height) * v.I(2) / 200f);
                if (rad > 0)
                {
                    using (GraphicsPath p = new GraphicsPath())
                    using (TextureBrush tb = new TextureBrush(src, WrapMode.Clamp))
                    {
                        int d = rad * 2;
                        p.AddArc(t, t, d, d, 180, 90); p.AddArc(t + src.Width - d, t, d, d, 270, 90);
                        p.AddArc(t + src.Width - d, t + src.Height - d, d, d, 0, 90); p.AddArc(t, t + src.Height - d, d, d, 90, 90);
                        p.CloseFigure();
                        tb.TranslateTransform(t, t);
                        g.FillPath(tb, p);
                    }
                }
                else g.DrawImage(src, t, t, src.Width, src.Height);
            }
            return b;
        }

        public static Bitmap Vignette(Bitmap src, TVals v, float scale)
        {
            int w = src.Width, h = src.Height;
            byte[] px = PhotoRestore.Read(src);
            float amt = v.I(0) / 100f, inner = v.I(1) / 100f * 0.85f, feather = 0.15f + v.I(2) / 100f * 0.85f;
            float cx = w / 2f, cy = h / 2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / cx, dy = (y - cy) / cy;
                    float d = (float)Math.Sqrt((dx * dx + dy * dy) / 2);
                    float t = Math.Max(0, Math.Min(1, (d - inner) / feather));
                    t = t * t * (3 - 2 * t);
                    if (t <= 0) continue;
                    int i = (y * w + x) * 4;
                    for (int c = 0; c < 3; c++)
                        px[i + c] = amt >= 0 ? Cl(px[i + c] * (1 - t * amt)) : Cl(px[i + c] + (255 - px[i + c]) * t * -amt);
                }
            return PhotoRestore.Write(px, w, h);
        }

        public static Bitmap Effects(Bitmap src, TVals v, float scale)
        {
            int w = src.Width, h = src.Height;
            byte[] o = PhotoRestore.Read(src);
            byte[] px = (byte[])o.Clone();
            int e = v.I(0);
            float strength = v.I(1) / 100f;
            switch (e)
            {
                case 0: Tone(px, 1); break;
                case 1: for (int i = 0; i < px.Length; i += 4) { px[i] = (byte)(255 - px[i]); px[i + 1] = (byte)(255 - px[i + 1]); px[i + 2] = (byte)(255 - px[i + 2]); } break;
                case 2:
                    {
                        int st = w * 4;
                        for (int y = 1; y < h - 1; y++)
                            for (int x = 1; x < w - 1; x++)
                            {
                                int i = y * st + x * 4;
                                float d = Lum(o, i + st + 4) - Lum(o, i - st - 4);
                                byte g = Cl(128 + d * 1.5f);
                                px[i] = g; px[i + 1] = g; px[i + 2] = g;
                            }
                        break;
                    }
                case 3:
                    {
                        byte[] gray = new byte[px.Length];
                        for (int i = 0; i < px.Length; i += 4) { byte g = Cl(Lum(o, i)); gray[i] = gray[i + 1] = gray[i + 2] = (byte)(255 - g); gray[i + 3] = 255; }
                        byte[] bl = Gauss(gray, w, h, Math.Max(2, (int)(Math.Min(w, h) / 120f)));
                        for (int i = 0; i < px.Length; i += 4)
                        {
                            float b0 = Lum(o, i), inv = bl[i];
                            float r = inv >= 255 ? 255 : Math.Min(255, b0 * 255 / (256 - inv));
                            byte g = Cl(r); px[i] = g; px[i + 1] = g; px[i + 2] = g;
                        }
                        break;
                    }
                case 4:
                    {
                        int bs = Math.Max(2, (int)(Math.Min(w, h) / 60f));
                        for (int by = 0; by < h; by += bs)
                            for (int bx = 0; bx < w; bx += bs)
                            {
                                int sb = 0, sg = 0, sr = 0, n = 0;
                                for (int y = by; y < Math.Min(h, by + bs); y++)
                                    for (int x = bx; x < Math.Min(w, bx + bs); x++) { int i = (y * w + x) * 4; sb += o[i]; sg += o[i + 1]; sr += o[i + 2]; n++; }
                                for (int y = by; y < Math.Min(h, by + bs); y++)
                                    for (int x = bx; x < Math.Min(w, bx + bs); x++) { int i = (y * w + x) * 4; px[i] = (byte)(sb / n); px[i + 1] = (byte)(sg / n); px[i + 2] = (byte)(sr / n); }
                            }
                        break;
                    }
                case 5: Posterize(px, 5); break;
                case 6:
                    {
                        Tone(px, 1);
                        for (int i = 0; i < px.Length; i += 4) for (int c = 0; c < 3; c++) px[i + c] = Cl(px[i + c] * 0.85f + 25);
                        Random rnd = new Random(7);
                        for (int i = 0; i < px.Length; i += 4) { float n = (float)(rnd.NextDouble() - 0.5) * 30; for (int c = 0; c < 3; c++) px[i + c] = Cl(px[i + c] + n); }
                        VignetteInPlace(px, w, h, 0.55f);
                        break;
                    }
                case 7:
                    for (int i = 0; i < px.Length; i += 4)
                    {
                        float b = px[i] / 255f, g = px[i + 1] / 255f, r = px[i + 2] / 255f;
                        r = r * r * (3 - 2 * r); g = g * 1.05f; b = b * 0.75f + 0.12f;
                        px[i] = Cl(b * 255); px[i + 1] = Cl(g * 255); px[i + 2] = Cl(r * 255);
                    }
                    break;
                case 8:
                    PhotoRestore.Saturation(px, 1.45f);
                    for (int i = 0; i < px.Length; i += 4) for (int c = 0; c < 3; c++) { float t = px[i + c] / 255f; t = t * t * (3 - 2 * t); px[i + c] = Cl(t * 255); }
                    VignetteInPlace(px, w, h, 0.75f);
                    break;
                case 9:
                    {
                        byte[] sm = Gauss(o, w, h, Math.Max(1, (int)(Math.Min(w, h) / 300f)));
                        Array.Copy(sm, px, px.Length);
                        Posterize(px, 6);
                        int st = w * 4;
                        for (int y = 1; y < h - 1; y++)
                            for (int x = 1; x < w - 1; x++)
                            {
                                int i = y * st + x * 4;
                                float gx = Lum(sm, i + 4) - Lum(sm, i - 4), gy = Lum(sm, i + st) - Lum(sm, i - st);
                                if (gx * gx + gy * gy > 900) { px[i] = 20; px[i + 1] = 20; px[i + 2] = 20; }
                            }
                        break;
                    }
            }
            if (strength < 1f)
                for (int i = 0; i < px.Length; i += 4) for (int c = 0; c < 3; c++) px[i + c] = Cl(o[i + c] + (px[i + c] - o[i + c]) * strength);
            return PhotoRestore.Write(px, w, h);
        }

        static void Posterize(byte[] px, int levels)
        {
            float step = 255f / (levels - 1);
            for (int i = 0; i < px.Length; i += 4) for (int c = 0; c < 3; c++) px[i + c] = Cl((float)Math.Round(px[i + c] / step) * step);
        }

        static void VignetteInPlace(byte[] px, int w, int h, float amt)
        {
            float cx = w / 2f, cy = h / 2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / cx, dy = (y - cy) / cy;
                    float d = (float)Math.Sqrt((dx * dx + dy * dy) / 2);
                    float t = Math.Max(0, Math.Min(1, (d - 0.35f) / 0.7f));
                    int i = (y * w + x) * 4;
                    for (int c = 0; c < 3; c++) px[i + c] = Cl(px[i + c] * (1 - t * t * amt));
                }
        }

        // nada monokrom: 0 netral, 1 sepia, 2 biru, 3 hijau teh
        static void Tone(byte[] px, int tone)
        {
            for (int i = 0; i < px.Length; i += 4)
            {
                float l = Lum(px, i);
                float r = l, g = l, b = l;
                if (tone == 1) { r = l * 1.07f + 20; g = l * 0.95f + 8; b = l * 0.78f; }
                else if (tone == 2) { r = l * 0.82f; g = l * 0.95f + 5; b = l * 1.08f + 22; }
                else if (tone == 3) { r = l * 0.95f + 6; g = l * 1.02f + 10; b = l * 0.82f; }
                px[i] = Cl(b); px[i + 1] = Cl(g); px[i + 2] = Cl(r);
            }
        }

        // ---------- Geometri ----------
        public static Bitmap Rotate(Bitmap src, TVals v, float scale)
        {
            float ang = v.I(0) / 10f;
            int mode = v.I(1);
            Bitmap b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            b.SetResolution(96, 96);
            double rad = Math.Abs(ang) * Math.PI / 180, cs = Math.Cos(rad), sn = Math.Sin(rad);
            float zoom = 1f;
            if (mode == 0)
                zoom = (float)Math.Max((src.Width * cs + src.Height * sn) / src.Width, (src.Width * sn + src.Height * cs) / src.Height);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(mode == 2 ? Color.Black : Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TranslateTransform(src.Width / 2f, src.Height / 2f);
                g.RotateTransform(ang);
                g.ScaleTransform(zoom, zoom);
                g.DrawImage(src, -src.Width / 2f, -src.Height / 2f, src.Width, src.Height);
            }
            return b;
        }

        public static Bitmap Flip(Bitmap src, TVals v, float scale)
        {
            Bitmap b = ImageUtil.Clone32(src);
            b.RotateFlip(v.I(0) == 0 ? RotateFlipType.RotateNoneFlipX : RotateFlipType.RotateNoneFlipY);
            return b;
        }

        public static Bitmap Perspective(Bitmap src, TVals v, float scale)
        {
            int w = src.Width, h = src.Height;
            byte[] s = PhotoRestore.Read(src), o = new byte[s.Length];
            float kv = v.I(0) / 100f * 0.35f, kh = v.I(1) / 100f * 0.35f;
            float z = v.B(2) ? 1f / (1f + Math.Max(Math.Abs(kv), Math.Abs(kh))) : 1f;
            float cx = (w - 1) / 2f, cy = (h - 1) / 2f;
            for (int y = 0; y < h; y++)
            {
                float vv = (y - cy) / cy;
                for (int x = 0; x < w; x++)
                {
                    float u = (x - cx) / cx;
                    float su = u * (1 + kv * vv) * z, sv = vv * (1 + kh * u) * z;
                    Sample(s, w, h, cx + su * cx, cy + sv * cy, o, (y * w + x) * 4);
                }
            }
            return PhotoRestore.Write(o, w, h);
        }

        public static Bitmap Lens(Bitmap src, TVals v, float scale)
        {
            int w = src.Width, h = src.Height;
            byte[] s = PhotoRestore.Read(src), o = new byte[s.Length];
            float k = v.I(0) / 100f * 0.4f;
            float z = v.B(1) && k > 0 ? 1f / (1f + k) : 1f;
            float cx = (w - 1) / 2f, cy = (h - 1) / 2f, hd = (float)Math.Sqrt(cx * cx + cy * cy);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / hd, dy = (y - cy) / hd;
                    float f = (1 + k * (dx * dx + dy * dy)) * z;
                    Sample(s, w, h, cx + dx * f * hd, cy + dy * f * hd, o, (y * w + x) * 4);
                }
            return PhotoRestore.Write(o, w, h);
        }

        // ---------- Eksposur ----------
        public static Bitmap Exposure(Bitmap src, TVals v, float scale)
        {
            byte[] px = PhotoRestore.Read(src);
            float f = (float)Math.Pow(2, v.I(0) / 50.0), c = 1 + v.I(1) / 100f, fill = v.I(2) / 100f;
            byte[] lut = new byte[256];
            for (int i = 0; i < 256; i++)
            {
                float x = i / 255f * f;
                if (fill > 0) x = x + fill * 0.7f * (float)Math.Pow(Math.Max(0, 1 - x), 3) * Math.Min(1, x * 6 + 0.15f);
                x = (x - 0.5f) * c + 0.5f;
                lut[i] = Cl(x * 255);
            }
            ApplyLut(px, lut, lut, lut);
            return PhotoRestore.Write(px, src.Width, src.Height);
        }

        public static Bitmap Levels(Bitmap src, TVals v, float scale)
        {
            byte[] px = PhotoRestore.Read(src);
            int bp = v.I(0), wp = Math.Max(bp + 1, v.I(1));
            float gm = v.I(2) / 100f;
            int ch = v.I(3);
            byte[] lut = new byte[256], id = new byte[256];
            for (int i = 0; i < 256; i++)
            {
                id[i] = (byte)i;
                float t = Math.Max(0, Math.Min(1, (i - bp) / (float)(wp - bp)));
                lut[i] = Cl((float)Math.Pow(t, 1 / gm) * 255);
            }
            if (ch == 0) ApplyLut(px, lut, lut, lut);
            else ApplyLut(px, ch == 1 ? lut : id, ch == 2 ? lut : id, ch == 3 ? lut : id);
            return PhotoRestore.Write(px, src.Width, src.Height);
        }

        public static Bitmap AutoLevels(Bitmap src, TVals v, float scale)
        {
            byte[] px = PhotoRestore.Read(src);
            float s = v.I(0) / 100f;
            if (v.I(1) == 0) PhotoRestore.AutoLevels(px, s);
            else
            {
                int[] hist = new int[256]; int n = px.Length / 4;
                for (int i = 0; i < px.Length; i += 4) hist[Cl(Lum(px, i))]++;
                int cut = (int)(n * 0.005), acc = 0, lo = 0, hi = 255;
                for (int i = 0; i < 256; i++) { acc += hist[i]; if (acc > cut) { lo = i; break; } }
                acc = 0;
                for (int i = 255; i >= 0; i--) { acc += hist[i]; if (acc > cut) { hi = i; break; } }
                if (hi - lo > 10)
                {
                    byte[] lut = new byte[256];
                    for (int i = 0; i < 256; i++) lut[i] = Cl(i + ((i - lo) * 255f / (hi - lo) - i) * s);
                    ApplyLut(px, lut, lut, lut);
                }
            }
            return PhotoRestore.Write(px, src.Width, src.Height);
        }

        public static Bitmap Curves(Bitmap src, TVals v, float scale)
        {
            byte[] px = PhotoRestore.Read(src);
            float[] xs = { 0f, 0.15f, 0.38f, 0.62f, 0.85f, 1f };
            float[] ys = { 0f, 0.15f + v.I(0) / 100f * 0.13f, 0.38f + v.I(1) / 100f * 0.15f, 0.62f + v.I(2) / 100f * 0.15f, 0.85f + v.I(3) / 100f * 0.13f, 1f };
            byte[] lut = new byte[256];
            for (int i = 0; i < 256; i++)
            {
                float x = i / 255f;
                int k = 0;
                while (k < 4 && x > xs[k + 1]) k++;
                float t = (x - xs[k]) / (xs[k + 1] - xs[k]);
                float m0 = k == 0 ? (ys[1] - ys[0]) / (xs[1] - xs[0]) : (ys[k + 1] - ys[k - 1]) / (xs[k + 1] - xs[k - 1]);
                float m1 = k == 4 ? (ys[5] - ys[4]) / (xs[5] - xs[4]) : (ys[k + 2] - ys[k]) / (xs[k + 2] - xs[k]);
                float dx = xs[k + 1] - xs[k];
                float t2 = t * t, t3 = t2 * t;
                float y = (2 * t3 - 3 * t2 + 1) * ys[k] + (t3 - 2 * t2 + t) * dx * m0 + (-2 * t3 + 3 * t2) * ys[k + 1] + (t3 - t2) * dx * m1;
                lut[i] = Cl(y * 255);
            }
            ApplyLut(px, lut, lut, lut);
            return PhotoRestore.Write(px, src.Width, src.Height);
        }

        public static Bitmap Lighting(Bitmap src, TVals v, float scale)
        {
            int w = src.Width, h = src.Height;
            byte[] px = PhotoRestore.Read(src);
            float sh = v.I(0) / 100f, hl = v.I(1) / 100f;
            float[] bl = LumBlur(px, w, h, Math.Max(2, Math.Min(w, h) / 40));
            for (int i = 0, j = 0; j < bl.Length; i += 4, j++)
            {
                float l = Lum(px, i) / 255f, b = bl[j];
                float nl = l + sh * 0.75f * (1 - b) * (1 - b) * (1 - l) - hl * 0.6f * b * b * l;
                float k = Math.Max(0, Math.Min(4, nl / Math.Max(0.004f, l)));
                px[i] = Cl(px[i] * k); px[i + 1] = Cl(px[i + 1] * k); px[i + 2] = Cl(px[i + 2] * k);
            }
            return PhotoRestore.Write(px, w, h);
        }

        // ---------- Warna ----------
        public static Bitmap WhiteBalance(Bitmap src, TVals v, float scale)
        {
            byte[] px = PhotoRestore.Read(src);
            float gr = 1, gg = 1, gb = 1;
            if (v.B(2))
            {
                double sb = 0, sg = 0, sr = 0; long n = 0;
                for (int i = 0; i < px.Length; i += 16) { sb += px[i]; sg += px[i + 1]; sr += px[i + 2]; n++; }
                if (n > 0 && sb > 0 && sg > 0 && sr > 0)
                {
                    double gray = (sb + sg + sr) / 3;
                    gb = (float)Math.Max(0.5, Math.Min(2, gray / sb)); gg = (float)Math.Max(0.5, Math.Min(2, gray / sg)); gr = (float)Math.Max(0.5, Math.Min(2, gray / sr));
                }
            }
            float t = v.I(0) / 100f, ti = v.I(1) / 100f;
            gr *= 1 + t * 0.25f + ti * 0.08f; gb *= 1 - t * 0.25f + ti * 0.08f; gg *= 1 - ti * 0.2f;
            byte[] lr = new byte[256], lg = new byte[256], lb = new byte[256];
            for (int i = 0; i < 256; i++) { lr[i] = Cl(i * gr); lg[i] = Cl(i * gg); lb[i] = Cl(i * gb); }
            ApplyLut(px, lr, lg, lb);
            return PhotoRestore.Write(px, src.Width, src.Height);
        }

        public static Bitmap AdvancedColor(Bitmap src, TVals v, float scale)
        {
            byte[] px = PhotoRestore.Read(src);
            double a = v.I(0) * Math.PI / 180;
            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
            float sat = 1 + v.I(1) / 100f, vib = v.I(2) / 100f, br = v.I(3) / 100f * 70f;
            for (int i = 0; i < px.Length; i += 4)
            {
                float b = px[i], g = px[i + 1], r = px[i + 2];
                float Y = 0.299f * r + 0.587f * g + 0.114f * b;
                float I = 0.596f * r - 0.274f * g - 0.322f * b;
                float Q = 0.211f * r - 0.523f * g + 0.312f * b;
                float I2 = I * ca - Q * sa, Q2 = I * sa + Q * ca;
                float chroma = Math.Min(1f, (float)Math.Sqrt(I2 * I2 + Q2 * Q2) / 120f);
                float k = sat * (1 + vib * (1 - chroma));
                I2 *= k; Q2 *= k; Y += br;
                px[i + 2] = Cl(Y + 0.956f * I2 + 0.621f * Q2);
                px[i + 1] = Cl(Y - 0.272f * I2 - 0.647f * Q2);
                px[i] = Cl(Y - 1.106f * I2 + 1.703f * Q2);
            }
            return PhotoRestore.Write(px, src.Width, src.Height);
        }

        public static Bitmap ColorBalance(Bitmap src, TVals v, float scale)
        {
            byte[] px = PhotoRestore.Read(src);
            int range = v.I(0);
            float cr = v.I(1) * 0.6f, mg = v.I(2) * 0.6f, yb = v.I(3) * 0.6f;
            for (int i = 0; i < px.Length; i += 4)
            {
                float l = Lum(px, i) / 255f, wgt = 1;
                if (range == 1) wgt = (1 - l) * (1 - l);
                else if (range == 2) wgt = Math.Max(0, 1 - Math.Abs(l - 0.5f) * 2);
                else if (range == 3) wgt = l * l;
                px[i + 2] = Cl(px[i + 2] + cr * wgt);
                px[i + 1] = Cl(px[i + 1] + mg * wgt);
                px[i] = Cl(px[i] + yb * wgt);
            }
            return PhotoRestore.Write(px, src.Width, src.Height);
        }

        public static Bitmap BlackWhite(Bitmap src, TVals v, float scale)
        {
            byte[] px = PhotoRestore.Read(src);
            float wr = v.I(0), wg = v.I(1), wb = v.I(2), sum = wr + wg + wb;
            if (Math.Abs(sum) < 1) sum = 1;
            float c = 1 + v.I(3) / 100f;
            for (int i = 0; i < px.Length; i += 4)
            {
                float l = (px[i + 2] * wr + px[i + 1] * wg + px[i] * wb) / sum;
                l = (l - 128) * c + 128;
                byte g = Cl(l);
                px[i] = g; px[i + 1] = g; px[i + 2] = g;
            }
            if (v.I(4) > 0) Tone(px, v.I(4));
            return PhotoRestore.Write(px, src.Width, src.Height);
        }

        static void HueRgb(float hue, out float r, out float g, out float b)
        {
            float h = (hue % 360) / 60f;
            float x = 1 - Math.Abs(h % 2 - 1);
            r = g = b = 0;
            if (h < 1) { r = 1; g = x; } else if (h < 2) { r = x; g = 1; } else if (h < 3) { g = 1; b = x; }
            else if (h < 4) { g = x; b = 1; } else if (h < 5) { r = x; b = 1; } else { r = 1; b = x; }
            r -= 0.5f; g -= 0.5f; b -= 0.5f;
        }

        public static Bitmap SplitTone(Bitmap src, TVals v, float scale)
        {
            byte[] px = PhotoRestore.Read(src);
            float hr, hg, hb, sr, sg, sb;
            HueRgb(v.I(0), out hr, out hg, out hb);
            HueRgb(v.I(2), out sr, out sg, out sb);
            float hs = v.I(1) / 100f * 110f, ss = v.I(3) / 100f * 110f, bal = v.I(4) / 100f;
            for (int i = 0; i < px.Length; i += 4)
            {
                float l = Lum(px, i) / 255f;
                float wh = l * l * (1 + bal), ws = (1 - l) * (1 - l) * (1 - bal);
                px[i + 2] = Cl(px[i + 2] + hr * hs * wh + sr * ss * ws);
                px[i + 1] = Cl(px[i + 1] + hg * hs * wh + sg * ss * ws);
                px[i] = Cl(px[i] + hb * hs * wh + sb * ss * ws);
            }
            return PhotoRestore.Write(px, src.Width, src.Height);
        }

        // ---------- Detail ----------
        public static Bitmap Sharpen(Bitmap src, TVals v, float scale)
        {
            int w = src.Width, h = src.Height;
            byte[] px = PhotoRestore.Read(src);
            int r = Math.Max(1, (int)Math.Round(v.I(1) * scale));
            byte[] bl = BoxBlur(BoxBlur(px, w, h, r, true), w, h, Math.Max(1, r / 2), true);
            float amt = v.I(0) / 100f; int thr = v.I(2);
            for (int i = 0; i < px.Length; i += 4)
                for (int c = 0; c < 3; c++)
                {
                    int d = px[i + c] - bl[i + c];
                    if (Math.Abs(d) > thr) px[i + c] = Cl(px[i + c] + d * amt);
                }
            return PhotoRestore.Write(px, w, h);
        }

        public static Bitmap Blur(Bitmap src, TVals v, float scale)
        {
            int w = src.Width, h = src.Height;
            byte[] px = PhotoRestore.Read(src);
            int r = Math.Max(1, (int)Math.Round(v.I(1) * scale));
            byte[] o;
            if (v.I(0) == 0) o = Gauss(px, w, h, r);
            else { o = BoxBlur(px, w, h, r, false); o = BoxBlur(o, w, h, r, false); }
            return PhotoRestore.Write(o, w, h);
        }

        public static Bitmap Noise(Bitmap src, TVals v, float scale)
        {
            int w = src.Width, h = src.Height;
            byte[] px = PhotoRestore.Read(src);
            int amt = v.I(1);
            if (v.I(0) == 0)
            {
                PhotoRestore.MedianPass(px, w, h, 0, amt);
                if (amt > 60) PhotoRestore.MedianPass(px, w, h, 0, amt - 40);
            }
            else
            {
                Random rnd = new Random(1234);
                float a = amt * 0.9f;
                for (int i = 0; i < px.Length; i += 4)
                {
                    float n = (float)(rnd.NextDouble() + rnd.NextDouble() - 1) * a;
                    px[i] = Cl(px[i] + n); px[i + 1] = Cl(px[i + 1] + n); px[i + 2] = Cl(px[i + 2] + n);
                }
            }
            return PhotoRestore.Write(px, w, h);
        }

        public static Bitmap Clarity(Bitmap src, TVals v, float scale)
        {
            int w = src.Width, h = src.Height;
            byte[] px = PhotoRestore.Read(src);
            float amt = v.I(0) / 100f * 1.6f;
            float[] bl = LumBlur(px, w, h, Math.Max(3, Math.Min(w, h) / 60));
            for (int i = 0, j = 0; j < bl.Length; i += 4, j++)
            {
                float l = Lum(px, i) / 255f;
                float wgt = Math.Max(0.25f, 1 - Math.Abs(l - 0.5f) * 1.6f);
                float nl = l + (l - bl[j]) * amt * wgt;
                float k = Math.Max(0, Math.Min(3, nl / Math.Max(0.004f, l)));
                px[i] = Cl(px[i] * k); px[i + 1] = Cl(px[i + 1] * k); px[i + 2] = Cl(px[i + 2] * k);
            }
            return PhotoRestore.Write(px, w, h);
        }
    }

    // ================== Efek kuas (Dodge/Burn, Mata merah) ==================
    static class BrushFx
    {
        public static Bitmap Apply(Bitmap src, Bitmap mask, string action, int mode, int strength)
        {
            Rectangle mb = EraseEngine.MaskBounds(mask);
            if (mb.IsEmpty) throw new Exception("Coret dulu area yang mau diubah.");
            int grow = Math.Max(2, Math.Max(src.Width, src.Height) / 600);
            Rectangle fb = EraseEngine.FullRegion(mask, src.Size, mb, grow * 3 + 4);
            float[] a = EraseEngine.RegionAlpha(mask, src.Size, fb, fb.Width, fb.Height, grow);
            int[] p = EraseEngine.ReadPixels(src, fb);
            float s = strength / 100f;
            for (int i = 0; i < p.Length; i++)
            {
                float al = Math.Min(1f, a[i]);
                if (al <= 0.001f) continue;
                int c = p[i];
                float r = (c >> 16) & 0xFF, g = (c >> 8) & 0xFF, b = c & 0xFF;
                if (action == "redeye")
                {
                    if (r > 60 && r > g * 1.35f && r > b * 1.35f)
                    {
                        float nr = (g + b) / 2f * 0.9f;
                        r = r + (nr - r) * al;
                    }
                }
                else
                {
                    bool dodge = mode == 0;
                    float l = (0.299f * r + 0.587f * g + 0.114f * b) / 255f;
                    float k = dodge ? 1 + 0.8f * s * al * (1 - l * 0.6f) : 1 - 0.55f * s * al * (0.4f + l * 0.6f);
                    r *= k; g *= k; b *= k;
                }
                p[i] = (c & unchecked((int)0xFF000000)) | (PhotoRestore.Clip(r) << 16) | (PhotoRestore.Clip(g) << 8) | PhotoRestore.Clip(b);
            }
            Bitmap outp = ImageUtil.Clone32(src);
            EraseEngine.WritePixels(outp, fb, p);
            return outp;
        }
    }

    // ================== Dialog alat generik dengan preview ==================
    class ToolDialog : DarkDialog
    {
        EditTool tool;
        Bitmap small;
        float scale;
        RectangleF sel;
        PictureBox picBefore, picAfter;
        Control[] inputs;
        CheckBox chkSel;
        System.Windows.Forms.Timer t;
        bool loading = true;
        public TVals Values;
        public bool OnlySel;

        public ToolDialog(Bitmap src, EditTool tool, RectangleF selection) : base(tool.Name, 760, 400 + tool.Params.Length * 36)
        {
            this.tool = tool;
            sel = selection;
            double sc = Math.Min(1.0, Math.Min(720.0 / src.Width, 600.0 / src.Height));
            scale = (float)sc;
            small = ImageUtil.Resize(src, Math.Max(1, (int)(src.Width * sc)), Math.Max(1, (int)(src.Height * sc)));
            Values = tool.Defaults();

            L("Sebelum", 12, 8, 200);
            Label la = L("Sesudah", 388, 8, 200); la.ForeColor = Theme.Star;
            picBefore = Pic(12, 28); picAfter = Pic(388, 28);
            picBefore.Image = ImageUtil.Clone32(small);
            int y = 340;
            if (tool.Help.Length > 0) { Label hl = L(tool.Help, 12, y, 736); hl.ForeColor = Theme.Dim; }
            y += 24;
            inputs = new Control[tool.Params.Length];
            for (int i = 0; i < tool.Params.Length; i++)
            {
                inputs[i] = Input(tool.Params[i], i, y);
                y += 36;
            }
            chkSel = new CheckBox();
            chkSel.Text = "Hanya area terpilih (seret di foto sebelum membuka alat ini)";
            chkSel.Location = new Point(12, y); chkSel.Width = 520;
            chkSel.Enabled = tool.SelAware && sel.Width >= 2 && sel.Height >= 2;
            chkSel.Checked = chkSel.Enabled;
            chkSel.CheckedChanged += delegate { Changed(); };
            Controls.Add(chkSel);
            y += 30;
            Button reset = Btn("Reset", 12, y, 90, DialogResult.None);
            reset.Click += delegate { SetDefaults(); };
            AcceptButton = Btn("Terapkan", 572, y, 84, DialogResult.OK);
            CancelButton = Btn("Batal", 664, y, 84, DialogResult.Cancel);
            ClientSize = new Size(760, y + 40);
            t = new System.Windows.Forms.Timer(); t.Interval = 160;
            t.Tick += delegate { t.Stop(); UpdatePreview(); };
            Finish();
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
            p.SizeMode = PictureBoxSizeMode.Zoom; p.BackColor = Color.Black;
            Controls.Add(p);
            return p;
        }

        Control Input(TParam p, int idx, int y)
        {
            L(p.Name, 12, y + 6, 196);
            if (p.Kind == PKind.Slider)
            {
                TrackBar tb = new TrackBar();
                tb.Minimum = p.Min; tb.Maximum = p.Max; tb.Value = Math.Max(p.Min, Math.Min(p.Max, p.Def));
                tb.TickFrequency = Math.Max(1, (p.Max - p.Min) / 20); tb.SmallChange = 1; tb.LargeChange = Math.Max(1, (p.Max - p.Min) / 20);
                tb.Location = new Point(206, y); tb.Width = 480; tb.BackColor = Theme.Panel;
                Controls.Add(tb);
                Label v = L(tb.Value.ToString(), 692, y + 6, 56);
                tb.ValueChanged += delegate { v.Text = tb.Value.ToString(); Values.V[idx] = tb.Value; Changed(); };
                return tb;
            }
            if (p.Kind == PKind.Choice)
            {
                ComboBox cb = new ComboBox(); cb.DropDownStyle = ComboBoxStyle.DropDownList;
                cb.Items.AddRange(p.Choices); cb.SelectedIndex = 0;
                cb.Location = new Point(206, y + 2); cb.Width = 300;
                cb.SelectedIndexChanged += delegate { Values.V[idx] = cb.SelectedIndex; Changed(); };
                Controls.Add(cb);
                return cb;
            }
            if (p.Kind == PKind.Color)
            {
                Panel sw = new Panel();
                sw.Location = new Point(206, y + 2); sw.Size = new Size(46, 26); sw.BackColor = p.DefColor;
                sw.BorderStyle = BorderStyle.FixedSingle; sw.Cursor = Cursors.Hand;
                sw.Click += delegate
                {
                    using (ColorDialog d = new ColorDialog())
                    {
                        d.Color = sw.BackColor; d.FullOpen = true;
                        if (d.ShowDialog(this) == DialogResult.OK) { sw.BackColor = d.Color; Values.V[idx] = d.Color; Changed(); }
                    }
                };
                Controls.Add(sw);
                int x = 262;
                foreach (Color c in new Color[] { Color.White, Color.Black, Color.FromArgb(230, 40, 40), Color.FromArgb(255, 210, 0), Color.FromArgb(30, 120, 240), Color.FromArgb(120, 120, 120) })
                {
                    Color cc = c;
                    Panel q = new Panel(); q.Location = new Point(x, y + 4); q.Size = new Size(22, 22); q.BackColor = c;
                    q.BorderStyle = BorderStyle.FixedSingle; q.Cursor = Cursors.Hand;
                    q.Click += delegate { sw.BackColor = cc; Values.V[idx] = cc; Changed(); };
                    Controls.Add(q);
                    x += 28;
                }
                return sw;
            }
            if (p.Kind == PKind.Text)
            {
                TextBox tx = new TextBox(); tx.Location = new Point(206, y + 2); tx.Width = 480; tx.Text = p.DefText; tx.MaxLength = 200;
                tx.TextChanged += delegate { Values.V[idx] = tx.Text; Changed(); };
                Controls.Add(tx);
                return tx;
            }
            CheckBox ck = new CheckBox(); ck.Text = ""; ck.Location = new Point(206, y + 4); ck.Checked = p.DefCheck;
            ck.CheckedChanged += delegate { Values.V[idx] = ck.Checked; Changed(); };
            Controls.Add(ck);
            return ck;
        }

        void SetDefaults()
        {
            loading = true;
            for (int i = 0; i < tool.Params.Length; i++)
            {
                TParam p = tool.Params[i];
                Control c = inputs[i];
                if (c is TrackBar) ((TrackBar)c).Value = Math.Max(p.Min, Math.Min(p.Max, p.Def));
                else if (c is ComboBox) ((ComboBox)c).SelectedIndex = 0;
                else if (c is TextBox) ((TextBox)c).Text = p.DefText;
                else if (c is CheckBox) ((CheckBox)c).Checked = p.DefCheck;
                else if (c is Panel) c.BackColor = p.DefColor;
            }
            Values = tool.Defaults();
            loading = false;
            Changed();
        }

        void Changed()
        {
            if (loading) return;
            t.Stop(); t.Start();
        }

        void UpdatePreview()
        {
            OnlySel = chkSel.Enabled && chkSel.Checked;
            Cursor = Cursors.WaitCursor;
            try
            {
                Bitmap nb = tool.Op(small, Values, scale);
                if (OnlySel)
                {
                    Bitmap bl = EditTools.SelBlend(small, nb, new RectangleF(sel.X * scale, sel.Y * scale, sel.Width * scale, sel.Height * scale));
                    nb.Dispose(); nb = bl;
                }
                Image old = picAfter.Image;
                picAfter.Image = nb;
                if (old != null) old.Dispose();
            }
            catch { }
            finally { Cursor = Cursors.Default; }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            OnlySel = chkSel.Enabled && chkSel.Checked;
            base.OnFormClosing(e);
        }
    }

    // ================== Dialog kuas (hapus objek, mata merah, dodge & burn) ==================
    class BrushDialog : DarkDialog
    {
        TrackBar tbSize, tbStrength;
        ComboBox cboMode;
        Label lblSize, lblStatus;
        Button btnDo, btnClear;
        public IndexHandler BrushChanged;
        public MethodInvoker DoErase, DoClear;
        public int Mode { get { return cboMode != null ? cboMode.SelectedIndex : 0; } }
        public int Strength { get { return tbStrength != null ? tbStrength.Value : 50; } }

        public BrushDialog(int brush, string title, string help, string doText, string[] modes, bool strength)
            : base(title, 360, 268 + (modes != null ? 34 : 0) + (strength ? 34 : 0))
        {
            L("1. " + help, 12, 10, 336);
            Label h2 = L("   Klik kanan / Shift+seret = hapus coretan.  Roda mouse = ukuran kuas.", 12, 30, 336);
            h2.ForeColor = Theme.Dim; h2.Height = 34;
            L("Ukuran kuas", 12, 72, 80);
            tbSize = new TrackBar();
            tbSize.Minimum = 4; tbSize.Maximum = 300; tbSize.TickFrequency = 25;
            tbSize.Value = Math.Max(4, Math.Min(300, brush));
            tbSize.Location = new Point(92, 66); tbSize.Width = 210; tbSize.BackColor = Theme.Panel;
            Controls.Add(tbSize);
            lblSize = L(tbSize.Value + " px", 304, 72, 50);
            tbSize.ValueChanged += delegate { lblSize.Text = tbSize.Value + " px"; if (BrushChanged != null) BrushChanged(tbSize.Value); };
            int y = 108;
            if (modes != null)
            {
                L("Mode", 12, y + 4, 80);
                cboMode = new ComboBox(); cboMode.DropDownStyle = ComboBoxStyle.DropDownList;
                cboMode.Items.AddRange(modes); cboMode.SelectedIndex = 0;
                cboMode.Location = new Point(92, y); cboMode.Width = 256;
                Controls.Add(cboMode);
                y += 34;
            }
            if (strength)
            {
                L("Kekuatan", 12, y + 6, 80);
                tbStrength = new TrackBar();
                tbStrength.Minimum = 5; tbStrength.Maximum = 100; tbStrength.Value = 40; tbStrength.TickFrequency = 10;
                tbStrength.Location = new Point(92, y); tbStrength.Width = 256; tbStrength.BackColor = Theme.Panel;
                Controls.Add(tbStrength);
                y += 34;
            }
            L("2. Terapkan:", 12, y + 4, 336);
            y += 28;
            btnDo = Btn(doText, 12, y, 336, DialogResult.None);
            btnDo.Height = 34;
            btnDo.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnDo.Click += delegate { if (DoErase != null) DoErase(); };
            y += 42;
            btnClear = Btn("Bersihkan Coretan", 12, y, 164, DialogResult.None);
            btnClear.Click += delegate { if (DoClear != null) DoClear(); };
            Button done = Btn("Selesai", 184, y, 164, DialogResult.None);
            done.Click += delegate { Close(); };
            y += 40;
            lblStatus = L("Offline. Ctrl+Z = undo.", 12, y, 336);
            lblStatus.ForeColor = Theme.Dim; lblStatus.Height = 40; lblStatus.AutoEllipsis = false;
            ClientSize = new Size(360, y + 44);
            Finish();
            btnDo.BackColor = Theme.Accent; btnDo.ForeColor = Color.White;
        }

        public void SetBusy(bool busy, string status)
        {
            btnDo.Enabled = !busy; btnClear.Enabled = !busy;
            lblStatus.Text = status;
            lblStatus.ForeColor = busy ? Theme.Star : Theme.Dim;
        }

        public void SetBrush(int v)
        {
            v = Math.Max(tbSize.Minimum, Math.Min(tbSize.Maximum, v));
            if (tbSize.Value != v) tbSize.Value = v;
        }
    }

    // ================== Alat gambar ==================
    class DrawShape
    {
        public int Kind; // 0 pena, 1 garis, 2 panah, 3 kotak, 4 elips, 5 stabilo, 6 kotak isi
        public List<PointF> Pts = new List<PointF>();
        public Color Col;
        public float Width;
    }

    static class DrawRender
    {
        public static void Draw(Graphics g, List<DrawShape> shapes)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (DrawShape s in shapes)
            {
                if (s.Pts.Count == 0) continue;
                Color c = s.Kind == 5 ? Color.FromArgb(110, s.Col) : s.Col;
                using (Pen p = new Pen(c, Math.Max(1f, s.Width)))
                {
                    p.StartCap = s.Kind == 5 ? LineCap.Flat : LineCap.Round;
                    p.EndCap = s.Kind == 5 ? LineCap.Flat : LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    PointF a = s.Pts[0], b = s.Pts[s.Pts.Count - 1];
                    RectangleF r = RectangleF.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
                    switch (s.Kind)
                    {
                        case 0:
                        case 5:
                            if (s.Pts.Count == 1) using (SolidBrush br = new SolidBrush(c)) g.FillEllipse(br, a.X - s.Width / 2, a.Y - s.Width / 2, s.Width, s.Width);
                            else g.DrawLines(p, s.Pts.ToArray());
                            break;
                        case 1: g.DrawLine(p, a, b); break;
                        case 2:
                            using (AdjustableArrowCap cap = new AdjustableArrowCap(3.2f, 3.2f, true))
                            {
                                p.CustomEndCap = cap;
                                g.DrawLine(p, a, b);
                            }
                            break;
                        case 3: g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height); break;
                        case 4: g.DrawEllipse(p, r); break;
                        case 6: using (SolidBrush br = new SolidBrush(c)) g.FillRectangle(br, r); break;
                    }
                }
            }
            g.SmoothingMode = old;
        }
    }

    class DrawDialog : DarkDialog
    {
        ComboBox cboKind;
        TrackBar tbWidth;
        Panel swatch;
        public MethodInvoker DoUndo, DoApply;
        public bool Applied;
        public int Kind { get { return cboKind.SelectedIndex; } }
        public Color Col { get { return swatch.BackColor; } }
        public int PenWidth { get { return tbWidth.Value; } }

        public DrawDialog() : base("Alat Gambar", 360, 236)
        {
            L("Seret di foto untuk menggambar.", 12, 10, 336);
            L("Alat", 12, 40, 60);
            cboKind = new ComboBox(); cboKind.DropDownStyle = ComboBoxStyle.DropDownList;
            cboKind.Items.AddRange(new object[] { "Pena bebas", "Garis", "Panah", "Kotak", "Elips", "Stabilo", "Kotak isi (tutup)" });
            cboKind.SelectedIndex = Math.Max(0, Math.Min(6, Db.GetSettingInt("DrawKind", 2)));
            cboKind.Location = new Point(80, 36); cboKind.Width = 268;
            Controls.Add(cboKind);
            L("Warna", 12, 76, 60);
            swatch = new Panel(); swatch.Location = new Point(80, 72); swatch.Size = new Size(40, 26);
            int lc; swatch.BackColor = int.TryParse(Db.GetSetting("DrawColor", ""), out lc) ? Color.FromArgb(lc) : Color.FromArgb(230, 40, 40);
            swatch.BorderStyle = BorderStyle.FixedSingle; swatch.Cursor = Cursors.Hand;
            swatch.Click += delegate
            {
                using (ColorDialog d = new ColorDialog()) { d.Color = swatch.BackColor; d.FullOpen = true; if (d.ShowDialog(this) == DialogResult.OK) swatch.BackColor = d.Color; }
            };
            Controls.Add(swatch);
            int x = 128;
            foreach (Color c in new Color[] { Color.FromArgb(230, 40, 40), Color.FromArgb(255, 210, 0), Color.FromArgb(40, 180, 70), Color.FromArgb(30, 120, 240), Color.White, Color.Black, Color.FromArgb(255, 120, 0) })
            {
                Color cc = c;
                Panel q = new Panel(); q.Location = new Point(x, 74); q.Size = new Size(22, 22); q.BackColor = c;
                q.BorderStyle = BorderStyle.FixedSingle; q.Cursor = Cursors.Hand;
                q.Click += delegate { swatch.BackColor = cc; };
                Controls.Add(q);
                x += 30;
            }
            L("Tebal", 12, 116, 60);
            tbWidth = new TrackBar(); tbWidth.Minimum = 1; tbWidth.Maximum = 60; tbWidth.Value = Math.Max(1, Math.Min(60, Db.GetSettingInt("DrawWidth", 6)));
            tbWidth.TickFrequency = 5; tbWidth.Location = new Point(80, 110); tbWidth.Width = 268; tbWidth.BackColor = Theme.Panel;
            Controls.Add(tbWidth);
            Button undo = Btn("Undo coretan", 12, 156, 110, DialogResult.None);
            undo.Click += delegate { if (DoUndo != null) DoUndo(); };
            Button ok = Btn("Terapkan", 130, 156, 106, DialogResult.None);
            ok.Click += delegate { Applied = true; Close(); };
            Button cancel = Btn("Batal", 244, 156, 104, DialogResult.None);
            cancel.Click += delegate { Close(); };
            Label n = L("Enter = terapkan, Esc = batal. Tebal dalam piksel layar.", 12, 196, 336);
            n.ForeColor = Theme.Dim;
            Finish();
            ok.BackColor = Theme.Accent; ok.ForeColor = Color.White;
            FormClosing += delegate
            {
                Db.SetSetting("DrawKind", cboKind.SelectedIndex.ToString());
                Db.SetSetting("DrawColor", swatch.BackColor.ToArgb().ToString());
                Db.SetSetting("DrawWidth", tbWidth.Value.ToString());
            };
        }
    }

    // ================== Panel Edit Mode (kanan) ==================
    class EditPanel : Panel
    {
        public ToolHandler Clicked;
        Dictionary<string, Panel> bodies = new Dictionary<string, Panel>();

        public EditPanel()
        {
            Width = 236;
            BackColor = Color.FromArgb(34, 36, 40);
            AutoScroll = true;
            Padding = new Padding(6, 4, 6, 4);
            Label title = new Label();
            title.Text = "Edit Mode";
            title.Dock = DockStyle.Top; title.Height = 30;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            title.ForeColor = Theme.Text; title.BackColor = Theme.Panel2;

            List<Control> order = new List<Control>();
            order.Add(title);
            foreach (string g in EditTools.Groups)
            {
                string gg = g;
                Label head = new Label();
                head.Text = "–  " + g;
                head.Dock = DockStyle.Top; head.Height = 30;
                head.TextAlign = ContentAlignment.BottomLeft;
                head.Font = new Font("Segoe UI", 10f);
                head.ForeColor = Theme.Text; head.Cursor = Cursors.Hand;
                Panel body = new Panel();
                body.Dock = DockStyle.Top;
                body.BackColor = Color.FromArgb(26, 27, 31);
                body.Padding = new Padding(1);
                List<Button> items = new List<Button>();
                foreach (EditTool t in EditTools.All)
                {
                    if (t.Group != g) continue;
                    EditTool tt = t;
                    Button b = new Button();
                    b.Text = "     " + t.Name;
                    b.TextAlign = ContentAlignment.MiddleLeft;
                    b.Dock = DockStyle.Top; b.Height = 27;
                    b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
                    b.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 90, 140);
                    b.BackColor = Color.FromArgb(26, 27, 31); b.ForeColor = Theme.Text;
                    b.Image = Icons.Get(t.Icon, 16); b.ImageAlign = ContentAlignment.MiddleLeft;
                    b.Cursor = Cursors.Hand;
                    b.Click += delegate { if (Clicked != null) Clicked(tt); };
                    items.Add(b);
                }
                for (int i = items.Count - 1; i >= 0; i--) body.Controls.Add(items[i]);
                body.Height = items.Count * 27 + 2;
                bodies[g] = body;
                head.Click += delegate
                {
                    body.Visible = !body.Visible;
                    head.Text = (body.Visible ? "–  " : "+  ") + gg;
                };
                order.Add(head);
                order.Add(body);
            }
            for (int i = order.Count - 1; i >= 0; i--) Controls.Add(order[i]);
        }
    }
}
