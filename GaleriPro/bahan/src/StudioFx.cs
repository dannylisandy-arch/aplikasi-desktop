using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace GaleriPro
{
    // ================== Mesin "Studio Kreatif" (ala CapCut) ==================
    // Semua parameter relatif terhadap ukuran foto, jadi pratinjau kecil dan hasil akhir terlihat sama.

    class FilterPreset
    {
        public string Name;
        public float Br, Ct, Sat, Warm, Tint, Fade, Sepia, Split, Vig, Grain;
        public bool Mono;
        public Color Shadow = Color.Gray, High = Color.Gray;
        public FilterPreset(string n) { Name = n; }
    }

    class BgSpec
    {
        public bool On;
        public bool Auto = true;          // warna latar = warna dominan di tepi foto
        public Color Key = Color.White;   // warna latar yang dipilih (klik di foto)
        public int Tol = 22;              // toleransi 0..100
        public int Feather = 3;           // kehalusan tepi 0..20
        public bool FromEdge = true;      // hanya area yang tersambung dari tepi
        public int Rep;                   // 0 transparan, 1 putih, 2 hitam, 3 warna, 4 blur foto
        public Color RepColor = Color.FromArgb(0, 150, 220);
    }

    class CanvasSpec
    {
        public float Ratio;               // 0 = asli, selain itu lebar/tinggi
        public int Bg;                    // 0 blur foto, 1 putih, 2 hitam, 3 warna
        public Color BgColor = Color.FromArgb(255, 214, 0);
        public int Frame;                 // 0 tanpa, 1 garis putih, 2 polaroid, 3 sudut membulat, 4 film, 5 bayangan
        public int PhotoScale = 100;      // 50..100 %
        public bool IsNone { get { return Ratio <= 0 && Frame == 0 && PhotoScale >= 100; } }
    }

    // Layer teks / stiker / gambar yang bisa digeser, diputar dan diubah ukurannya
    class Layer
    {
        public int Kind;                  // 0 teks, 1 stiker, 2 gambar (logo/PNG)
        public float Cx = 0.5f, Cy = 0.5f;// posisi tengah, relatif kanvas (0..1)
        public float Size = 0.1f;         // relatif sisi terpendek kanvas
        public float Rot;                 // derajat
        public int Opacity = 100;
        public bool FlipX;
        public string Text = "";
        public string FontName = "Arial Black";
        public int Style;                 // gaya teks
        public string Sticker = "heart";
        public Color Color = Color.White;
        public Bitmap Img;
        public int Version;

        // cache gambar lokal layer
        internal Bitmap Cache;
        internal string CacheKey;
        internal RectangleF CacheRect;

        public Layer Clone()
        {
            Layer l = (Layer)MemberwiseClone();
            l.Cache = null; l.CacheKey = null;
            if (Img != null) l.Img = new Bitmap(Img);
            l.Cx = Math.Min(0.95f, Cx + 0.04f); l.Cy = Math.Min(0.95f, Cy + 0.04f);
            return l;
        }

        public void Changed() { Version++; }

        public void DisposeAll()
        {
            if (Cache != null) { Cache.Dispose(); Cache = null; }
            if (Img != null) { Img.Dispose(); Img = null; }
        }
    }

    class StickerDef
    {
        public string Id, Name, DefText;
        public Color Col;
        public float Wf = 1f, Hf = 1f;   // perbandingan lebar/tinggi kotak
        public StickerDef(string id, string name, Color c) { Id = id; Name = name; Col = c; }
    }

    static class StudioFx
    {
        public static readonly List<FilterPreset> Filters = new List<FilterPreset>();
        public static readonly string[] Effects = { "Vinyet", "Grain Film", "Glow Lembut", "Light Leak", "Tilt-shift", "Tajamkan", "Kabut" };
        public static readonly string[] TextStyles = { "Klasik", "Kuning Tebal", "Neon", "Kotak Gelap", "Pita Warna", "Bayangan", "Gradasi", "Komik", "Polos", "Garis" };
        static readonly Color[] TextColors = {
            Color.White, Color.FromArgb(255, 214, 0), Color.FromArgb(0, 240, 220), Color.White, Color.FromArgb(230, 40, 80),
            Color.White, Color.FromArgb(255, 80, 160), Color.FromArgb(255, 70, 50), Color.White, Color.White };
        public static readonly List<StickerDef> Stickers = new List<StickerDef>();

        public static Color TextDefaultColor(int style) { return TextColors[Math.Max(0, Math.Min(TextColors.Length - 1, style))]; }

        static FilterPreset F(string n, float br, float ct, float sat, float warm, float tint, float fade)
        {
            FilterPreset p = new FilterPreset(n);
            p.Br = br; p.Ct = ct; p.Sat = sat; p.Warm = warm; p.Tint = tint; p.Fade = fade;
            Filters.Add(p);
            return p;
        }

        static StickerDef S(string id, string name, Color c)
        {
            StickerDef s = new StickerDef(id, name, c);
            Stickers.Add(s);
            return s;
        }

        static StudioFx()
        {
            FilterPreset p;
            F("Asli", 0, 0, 0, 0, 0, 0);
            F("Cerah", 0.05f, 0.12f, 0.25f, 0.1f, 0, 0);
            F("Hangat", 0.02f, 0.05f, 0.1f, 0.6f, 0.05f, 0);
            F("Sejuk", 0, 0.05f, 0, -0.6f, -0.05f, 0);
            p = F("Vintage", 0.02f, -0.05f, -0.25f, 0.35f, 0.05f, 0.5f); p.Vig = 0.35f; p.Grain = 0.25f;
            p = F("Film", 0, 0.08f, -0.1f, 0.15f, 0, 0.35f); p.Grain = 0.4f; p.Split = 0.25f; p.Shadow = Color.FromArgb(40, 110, 120); p.High = Color.FromArgb(240, 200, 150);
            F("Pudar", 0.04f, -0.15f, -0.3f, 0.05f, 0, 0.7f);
            p = F("Sinematik", -0.03f, 0.15f, -0.1f, 0, 0, 0.15f); p.Split = 0.45f; p.Shadow = Color.FromArgb(20, 120, 140); p.High = Color.FromArgb(255, 170, 90); p.Vig = 0.3f;
            p = F("Hitam Putih", 0, 0.1f, 0, 0, 0, 0); p.Mono = true;
            p = F("Noir", -0.04f, 0.4f, 0, 0, 0, 0); p.Mono = true; p.Vig = 0.5f; p.Grain = 0.2f;
            p = F("Sepia", 0.02f, 0, 0, 0, 0, 0.2f); p.Sepia = 1f; p.Vig = 0.25f;
            F("Pastel", 0.08f, -0.2f, -0.15f, 0.1f, 0.12f, 0.45f);
            p = F("Senja", 0, 0.1f, 0.15f, 0.7f, 0.2f, 0.1f); p.Split = 0.3f; p.Shadow = Color.FromArgb(110, 60, 140); p.High = Color.FromArgb(255, 180, 100);
            p = F("Moody", -0.08f, 0.2f, -0.35f, -0.1f, 0, 0.25f); p.Vig = 0.4f;
            F("Segar", 0.04f, 0.1f, 0.4f, -0.1f, -0.08f, 0);
            p = F("Lomo", 0, 0.35f, 0.45f, 0.1f, 0, 0); p.Vig = 0.7f;
            F("Salju", 0.12f, -0.05f, -0.3f, -0.35f, 0, 0.2f);
            p = F("Emas", 0.03f, 0.1f, 0.05f, 0.45f, 0.1f, 0.1f); p.Split = 0.3f; p.Shadow = Color.FromArgb(90, 70, 40); p.High = Color.FromArgb(255, 215, 130);

            S("heart", "Hati", Color.FromArgb(235, 50, 80));
            S("star", "Bintang", Color.FromArgb(255, 200, 0));
            S("sparkle", "Kilau", Color.FromArgb(255, 240, 150));
            S("crown", "Mahkota", Color.FromArgb(255, 190, 30));
            S("smile", "Senyum", Color.FromArgb(255, 205, 40));
            S("fire", "Api", Color.FromArgb(255, 110, 20));
            S("bolt", "Petir", Color.FromArgb(255, 220, 0));
            S("sun", "Matahari", Color.FromArgb(255, 180, 0));
            S("flower", "Bunga", Color.FromArgb(255, 110, 170));
            S("music", "Not Musik", Color.White);
            S("pin", "Lokasi", Color.FromArgb(230, 45, 45));
            S("check", "Centang", Color.FromArgb(40, 180, 90));
            S("cross", "Silang", Color.FromArgb(225, 50, 50));
            S("arrow", "Panah", Color.White);
            S("ring", "Lingkaran", Color.FromArgb(240, 40, 40));
            StickerDef s;
            s = S("bubble", "Balon Kata", Color.White); s.DefText = "Wow!"; s.Wf = 1.3f;
            s = S("burst", "Label Ledakan", Color.FromArgb(230, 30, 50)); s.DefText = "SALE";
            s = S("pill", "Label Bulat", Color.FromArgb(0, 150, 220)); s.DefText = "BARU"; s.Wf = 1.8f; s.Hf = 0.7f;
            s = S("ribbon", "Pita", Color.FromArgb(220, 30, 60)); s.DefText = "PROMO"; s.Wf = 2.0f; s.Hf = 0.6f;
            s = S("badge", "Lencana", Color.FromArgb(255, 170, 0)); s.DefText = "DISKON\n50%";
        }

        public static StickerDef FindSticker(string id)
        {
            foreach (StickerDef s in Stickers) if (s.Id == id) return s;
            return Stickers[0];
        }

        static float Cl(float v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        static byte B(float v) { return PhotoRestore.Clip(v * 255f); }

        // ---------- Filter ----------
        public static void ApplyFilter(byte[] px, int w, int h, FilterPreset f, float k)
        {
            if (f == null || k <= 0.001f || f.Name == "Asli") return;
            float cx = w / 2f, cy = h / 2f;
            float sr = f.Shadow.R / 255f - 0.5f, sg = f.Shadow.G / 255f - 0.5f, sb = f.Shadow.B / 255f - 0.5f;
            float hr = f.High.R / 255f - 0.5f, hg = f.High.G / 255f - 0.5f, hb = f.High.B / 255f - 0.5f;
            int i = 0;
            for (int y = 0; y < h; y++)
            {
                float dy = (y - cy) / Math.Max(1f, cy);
                for (int x = 0; x < w; x++, i += 4)
                {
                    float b0 = px[i] / 255f, g0 = px[i + 1] / 255f, r0 = px[i + 2] / 255f;
                    float r = r0 + f.Br, g = g0 + f.Br, b = b0 + f.Br;
                    float c = 1f + f.Ct;
                    r = (r - 0.5f) * c + 0.5f; g = (g - 0.5f) * c + 0.5f; b = (b - 0.5f) * c + 0.5f;
                    r += f.Warm * 0.08f; b -= f.Warm * 0.08f; g += f.Tint * 0.05f; r -= f.Tint * 0.02f;
                    float lum = 0.299f * r + 0.587f * g + 0.114f * b;
                    if (f.Mono) { r = g = b = lum; }
                    else
                    {
                        float s = 1f + f.Sat;
                        r = lum + (r - lum) * s; g = lum + (g - lum) * s; b = lum + (b - lum) * s;
                    }
                    if (f.Sepia > 0)
                    {
                        float l2 = Cl(lum);
                        r += (l2 * 1.07f - r) * f.Sepia; g += (l2 * 0.74f - g) * f.Sepia; b += (l2 * 0.43f - b) * f.Sepia;
                    }
                    if (f.Split > 0)
                    {
                        float l2 = Cl(lum), ws = (1 - l2) * f.Split, wh = l2 * f.Split;
                        r += sr * ws + hr * wh; g += sg * ws + hg * wh; b += sb * ws + hb * wh;
                    }
                    if (f.Fade > 0)
                    {
                        float m = 1 - f.Fade * 0.22f, a = f.Fade * 0.11f;
                        r = r * m + a; g = g * m + a; b = b * m + a;
                    }
                    if (f.Vig > 0)
                    {
                        float dx = (x - cx) / Math.Max(1f, cx);
                        float d = (float)Math.Sqrt(dx * dx + dy * dy) / 1.414f;
                        float t = Cl((d - 0.35f) / 0.65f);
                        float v = 1 - f.Vig * t * t * 1.1f;
                        r *= v; g *= v; b *= v;
                    }
                    if (f.Grain > 0)
                    {
                        float n = (Hash(i) - 0.5f) * f.Grain * 0.14f;
                        r += n; g += n; b += n;
                    }
                    px[i + 2] = B(r0 + (Cl(r) - r0) * k);
                    px[i + 1] = B(g0 + (Cl(g) - g0) * k);
                    px[i] = B(b0 + (Cl(b) - b0) * k);
                }
            }
        }

        static float Hash(int i)
        {
            uint h = (uint)i * 2654435761u;
            h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }

        // ---------- Blur cepat (perkecil lalu perbesar) ----------
        public static Bitmap Scaled(Bitmap src, int w, int h, InterpolationMode m)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
            using (ImageAttributes ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = m;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(src, new Rectangle(0, 0, w, h), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
            }
            return b;
        }

        // frac = jari-jari blur relatif sisi terpendek
        public static Bitmap SoftBlur(Bitmap src, float frac)
        {
            int md = Math.Min(src.Width, src.Height);
            float rad = Math.Max(1.5f, frac * md);
            int sw = Math.Max(2, (int)(src.Width / rad)), sh = Math.Max(2, (int)(src.Height / rad));
            using (Bitmap small = Scaled(src, sw, sh, InterpolationMode.HighQualityBicubic))
            using (Bitmap mid = Scaled(small, Math.Max(2, sw * 3), Math.Max(2, sh * 3), InterpolationMode.HighQualityBilinear))
                return Scaled(mid, src.Width, src.Height, InterpolationMode.HighQualityBilinear);
        }

        static byte[] BlurPx(byte[] px, int w, int h, float frac)
        {
            using (Bitmap a = PhotoRestore.Write(px, w, h))
            using (Bitmap b = SoftBlur(a, frac))
                return PhotoRestore.Read(b);
        }

        // ---------- Efek ----------
        public static void ApplyEffect(string name, byte[] px, int w, int h, float k)
        {
            if (k <= 0.001f) return;
            int n = px.Length;
            float cx = w / 2f, cy = h / 2f;
            switch (name)
            {
                case "Vinyet":
                    for (int y = 0, i = 0; y < h; y++)
                    {
                        float dy = (y - cy) / Math.Max(1f, cy);
                        for (int x = 0; x < w; x++, i += 4)
                        {
                            float dx = (x - cx) / Math.Max(1f, cx);
                            float d = (float)Math.Sqrt(dx * dx + dy * dy) / 1.414f;
                            float t = Cl((d - 0.3f) / 0.7f);
                            float v = 1 - k * 0.85f * t * t;
                            px[i] = (byte)(px[i] * v); px[i + 1] = (byte)(px[i + 1] * v); px[i + 2] = (byte)(px[i + 2] * v);
                        }
                    }
                    break;
                case "Grain Film":
                    for (int i = 0; i < n; i += 4)
                    {
                        float g = (Hash(i + 7) - 0.5f) * k * 70f;
                        px[i] = PhotoRestore.Clip(px[i] + g); px[i + 1] = PhotoRestore.Clip(px[i + 1] + g); px[i + 2] = PhotoRestore.Clip(px[i + 2] + g);
                    }
                    break;
                case "Glow Lembut":
                    {
                        byte[] bl = BlurPx(px, w, h, 0.025f);
                        for (int i = 0; i < n; i += 4)
                            for (int c = 0; c < 3; c++)
                            {
                                float a = px[i + c] / 255f, b = bl[i + c] / 255f;
                                float scr = 1 - (1 - a) * (1 - b);
                                px[i + c] = B(a + (scr - a) * k * 0.9f);
                            }
                    }
                    break;
                case "Light Leak":
                    {
                        float diag = (float)Math.Sqrt(w * (double)w + h * (double)h);
                        for (int y = 0, i = 0; y < h; y++)
                            for (int x = 0; x < w; x++, i += 4)
                            {
                                float d1 = (float)Math.Sqrt(x * (double)x + y * (double)y) / (diag * 0.75f);
                                float d2 = (float)Math.Sqrt((w - x) * (double)(w - x) + (h - y) * (double)(h - y)) / (diag * 0.45f);
                                float a1 = Cl(1 - d1); a1 *= a1;
                                float a2 = Cl(1 - d2); a2 *= a2;
                                float lr = Cl(a1 * 1.0f + a2 * 0.95f), lg = Cl(a1 * 0.5f + a2 * 0.35f), lb = Cl(a1 * 0.15f + a2 * 0.6f);
                                float r = px[i + 2] / 255f, g = px[i + 1] / 255f, b = px[i] / 255f;
                                px[i + 2] = B(r + ((1 - (1 - r) * (1 - lr)) - r) * k);
                                px[i + 1] = B(g + ((1 - (1 - g) * (1 - lg)) - g) * k);
                                px[i] = B(b + ((1 - (1 - b) * (1 - lb)) - b) * k);
                            }
                    }
                    break;
                case "Tilt-shift":
                    {
                        byte[] bl = BlurPx(px, w, h, 0.014f);
                        for (int y = 0, i = 0; y < h; y++)
                        {
                            float t = Cl((Math.Abs(y / (float)Math.Max(1, h - 1) - 0.5f) - 0.1f) / 0.28f) * k;
                            for (int x = 0; x < w; x++, i += 4)
                                for (int c = 0; c < 3; c++)
                                    px[i + c] = (byte)(px[i + c] + (bl[i + c] - px[i + c]) * t);
                        }
                    }
                    break;
                case "Tajamkan":
                    {
                        byte[] bl = BlurPx(px, w, h, 0.004f);
                        for (int i = 0; i < n; i += 4)
                            for (int c = 0; c < 3; c++)
                                px[i + c] = PhotoRestore.Clip(px[i + c] + (px[i + c] - bl[i + c]) * k * 1.6f);
                    }
                    break;
                case "Kabut":
                    for (int i = 0; i < n; i += 4)
                        for (int c = 0; c < 3; c++)
                        {
                            float v = px[i + c] / 255f;
                            v = v * (1 - 0.35f * k) + 0.33f * k * (0.75f + 0.25f * v);
                            px[i + c] = B(v);
                        }
                    break;
            }
        }

        // ---------- Hapus latar (tanpa AI, berdasarkan warna) ----------
        public static Color EdgeColor(byte[] px, int w, int h)
        {
            int[] cnt = new int[4096];
            long[] sr = new long[4096], sg = new long[4096], sb = new long[4096];
            int step = Math.Max(1, (w + h) / 800);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int x = 0; x < w; x += step) { Acc(px, x, pass == 0 ? 0 : h - 1, w, cnt, sr, sg, sb); }
                for (int y = 0; y < h; y += step) { Acc(px, pass == 0 ? 0 : w - 1, y, w, cnt, sr, sg, sb); }
            }
            int best = 0;
            for (int i = 1; i < 4096; i++) if (cnt[i] > cnt[best]) best = i;
            int c = Math.Max(1, cnt[best]);
            return Color.FromArgb((int)(sr[best] / c), (int)(sg[best] / c), (int)(sb[best] / c));
        }

        static void Acc(byte[] px, int x, int y, int w, int[] cnt, long[] sr, long[] sg, long[] sb)
        {
            int i = (y * w + x) * 4;
            int k = ((px[i + 2] >> 4) << 8) | ((px[i + 1] >> 4) << 4) | (px[i] >> 4);
            cnt[k]++; sr[k] += px[i + 2]; sg[k] += px[i + 1]; sb[k] += px[i];
        }

        public static void RemoveBg(byte[] px, int w, int h, BgSpec s, Bitmap original)
        {
            Color key = s.Auto ? EdgeColor(px, w, h) : s.Key;
            float T = 8f + s.Tol * 2.4f, soft = 10f + s.Tol * 0.5f;
            int n = w * h;
            byte[] mask = new byte[n];
            for (int j = 0; j < n; j++) mask[j] = 255;
            int kr = key.R, kg = key.G, kb = key.B;
            if (s.FromEdge)
            {
                bool[] seen = new bool[n];
                int[] stack = new int[Math.Max(16, Math.Min(n, 4 * (w + h) + 1024))];
                int sp = 0;
                for (int x = 0; x < w; x++) { Seed(x, ref stack, ref sp, seen); Seed((h - 1) * w + x, ref stack, ref sp, seen); }
                for (int y = 0; y < h; y++) { Seed(y * w, ref stack, ref sp, seen); Seed(y * w + w - 1, ref stack, ref sp, seen); }
                while (sp > 0)
                {
                    int p = stack[--sp];
                    float d = Dist(px, p * 4, kr, kg, kb);
                    if (d >= T + soft) continue;
                    mask[p] = d <= T ? (byte)0 : (byte)(255 * (d - T) / soft);
                    if (d > T) continue;               // tepi lembut: tidak menyebar
                    int x = p % w, y = p / w;
                    if (x > 0) Seed(p - 1, ref stack, ref sp, seen);
                    if (x < w - 1) Seed(p + 1, ref stack, ref sp, seen);
                    if (y > 0) Seed(p - w, ref stack, ref sp, seen);
                    if (y < h - 1) Seed(p + w, ref stack, ref sp, seen);
                }
            }
            else
            {
                for (int p = 0; p < n; p++)
                {
                    float d = Dist(px, p * 4, kr, kg, kb);
                    if (d <= T) mask[p] = 0;
                    else if (d < T + soft) mask[p] = (byte)(255 * (d - T) / soft);
                }
            }
            int rad = (int)Math.Round(s.Feather * 0.0012f * Math.Min(w, h));
            if (rad >= 1) { mask = BlurMask(mask, w, h, rad); mask = BlurMask(mask, w, h, Math.Max(1, rad / 2)); }

            byte[] fill = null;
            if (s.Rep == 4 && original != null)
            {
                using (Bitmap bb = SoftBlur(original, 0.05f)) fill = PhotoRestore.Read(bb);
            }
            Color rc = s.Rep == 1 ? Color.White : (s.Rep == 2 ? Color.Black : s.RepColor);
            for (int p = 0, i = 0; p < n; p++, i += 4)
            {
                int a = px[i + 3] * mask[p] / 255;
                if (s.Rep == 0) { px[i + 3] = (byte)a; continue; }
                float t = a / 255f;
                int fb = fill != null ? fill[i] : rc.B, fg = fill != null ? fill[i + 1] : rc.G, fr = fill != null ? fill[i + 2] : rc.R;
                px[i] = (byte)(px[i] * t + fb * (1 - t));
                px[i + 1] = (byte)(px[i + 1] * t + fg * (1 - t));
                px[i + 2] = (byte)(px[i + 2] * t + fr * (1 - t));
                px[i + 3] = 255;
            }
        }

        static void Seed(int p, ref int[] stack, ref int sp, bool[] seen)
        {
            if (seen[p]) return;
            seen[p] = true;
            if (sp >= stack.Length) Array.Resize(ref stack, stack.Length * 2);
            stack[sp++] = p;
        }

        static float Dist(byte[] px, int i, int kr, int kg, int kb)
        {
            int dr = px[i + 2] - kr, dg = px[i + 1] - kg, db = px[i] - kb;
            return (float)Math.Sqrt(dr * dr * 0.9 + dg * dg * 1.2 + db * db * 0.9);
        }

        static byte[] BlurMask(byte[] m, int w, int h, int r)
        {
            byte[] t = new byte[m.Length], o = new byte[m.Length];
            for (int y = 0; y < h; y++)
            {
                int sum = 0, cnt = 0, row = y * w;
                for (int x = -r; x < w; x++)
                {
                    if (x + r < w) { sum += m[row + x + r]; cnt++; }
                    if (x - r - 1 >= 0) { sum -= m[row + x - r - 1]; cnt--; }
                    if (x >= 0) t[row + x] = (byte)(sum / Math.Max(1, cnt));
                }
            }
            for (int x = 0; x < w; x++)
            {
                int sum = 0, cnt = 0;
                for (int y = -r; y < h; y++)
                {
                    if (y + r < h) { sum += t[(y + r) * w + x]; cnt++; }
                    if (y - r - 1 >= 0) { sum -= t[(y - r - 1) * w + x]; cnt--; }
                    if (y >= 0) o[y * w + x] = (byte)(sum / Math.Max(1, cnt));
                }
            }
            return o;
        }

        // ---------- Kanvas & bingkai ----------
        public static Bitmap RenderCanvas(Bitmap photo, CanvasSpec cv, out RectangleF photoRect)
        {
            int iw = photo.Width, ih = photo.Height;
            photoRect = new RectangleF(0, 0, iw, ih);
            if (cv.IsNone) return photo;
            float md = Math.Min(iw, ih);
            float pl = 0, pt = 0, pr = 0, pb = 0;
            switch (cv.Frame)
            {
                case 1: pl = pt = pr = pb = 0.035f * md; break;
                case 2: pl = pt = pr = 0.05f * md; pb = 0.2f * md; break;
                case 3: pl = pt = pr = pb = 0.045f * md; break;
                case 4: pl = pr = 0.02f * md; pt = pb = 0.12f * md; break;
                case 5: pl = pt = pr = pb = 0.08f * md; break;
            }
            float bw = iw + pl + pr, bh = ih + pt + pb;
            float W = bw, H = bh;
            if (cv.Ratio > 0)
            {
                if (bw / bh > cv.Ratio) { W = bw; H = bw / cv.Ratio; } else { H = bh; W = bh * cv.Ratio; }
            }
            float sc = Math.Max(0.5f, Math.Min(1f, cv.PhotoScale / 100f));
            W /= sc; H /= sc;
            int CW = Math.Max(1, (int)Math.Round(W)), CH = Math.Max(1, (int)Math.Round(H));
            // batasi ukuran kanvas agar tidak kehabisan memori
            if ((long)CW * CH > 60000000L) { double f = Math.Sqrt(60000000.0 / ((double)CW * CH)); CW = (int)(CW * f); CH = (int)(CH * f); }
            Bitmap c = new Bitmap(CW, CH, PixelFormat.Format32bppArgb);
            c.SetResolution(96, 96);
            float bx = (CW - bw) / 2f, by = (CH - bh) / 2f;
            RectangleF box = new RectangleF(bx, by, bw, bh);
            RectangleF pr2 = new RectangleF(bx + pl, by + pt, iw, ih);
            photoRect = pr2;
            using (Graphics g = Graphics.FromImage(c))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                // latar kanvas
                if (cv.Bg == 0)
                {
                    float s = Math.Max(CW / (float)iw, CH / (float)ih);
                    int dw = (int)Math.Ceiling(iw * s), dh = (int)Math.Ceiling(ih * s);
                    using (Bitmap cover = Scaled(photo, Math.Max(2, dw / 4), Math.Max(2, dh / 4), InterpolationMode.HighQualityBicubic))
                    using (Bitmap bl = SoftBlur(cover, 0.06f))
                    {
                        g.Clear(Color.Black);
                        g.DrawImage(bl, (CW - dw) / 2f, (CH - dh) / 2f, dw, dh);
                    }
                    using (SolidBrush dk = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillRectangle(dk, 0, 0, CW, CH);
                }
                else g.Clear(cv.Bg == 1 ? Color.White : (cv.Bg == 2 ? Color.Black : cv.BgColor));

                switch (cv.Frame)
                {
                    case 1:
                        g.FillRectangle(Brushes.White, box);
                        break;
                    case 2:
                        Shadow(g, box, md * 0.02f, 70);
                        g.FillRectangle(Brushes.White, box);
                        break;
                    case 4:
                        g.FillRectangle(Brushes.Black, box);
                        {
                            float hh = 0.05f * md, hw = 0.035f * md, gap = 0.075f * md;
                            using (SolidBrush hb = new SolidBrush(Color.FromArgb(235, 235, 230)))
                                for (float x = box.X + gap * 0.4f; x + hw < box.Right; x += gap)
                                {
                                    using (GraphicsPath a = Round(new RectangleF(x, box.Y + (pt - hh) / 2f, hw, hh), hw * 0.25f)) g.FillPath(hb, a);
                                    using (GraphicsPath a = Round(new RectangleF(x, box.Bottom - pb + (pb - hh) / 2f, hw, hh), hw * 0.25f)) g.FillPath(hb, a);
                                }
                        }
                        break;
                    case 5:
                        Shadow(g, pr2, md * 0.035f, 120);
                        break;
                }
                if (cv.Frame == 3)
                {
                    Shadow(g, pr2, md * 0.02f, 60);
                    using (TextureBrush tb = new TextureBrush(photo, WrapMode.Clamp))
                    using (GraphicsPath rp = Round(pr2, md * 0.07f))
                    {
                        tb.TranslateTransform(pr2.X, pr2.Y);
                        g.FillPath(tb, rp);
                    }
                }
                else g.DrawImage(photo, pr2.X, pr2.Y, iw, ih);
            }
            return c;
        }

        static void Shadow(Graphics g, RectangleF r, float size, int alpha)
        {
            for (int i = 6; i >= 1; i--)
            {
                float grow = size * i / 6f;
                RectangleF s = new RectangleF(r.X - grow * 0.5f, r.Y - grow * 0.2f, r.Width + grow, r.Height + grow * 1.2f);
                using (GraphicsPath p = Round(s, grow))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Max(1, alpha / 10), 0, 0, 0)))
                    g.FillPath(b, p);
            }
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Max(0.5f, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ---------- Layer ----------
        static Dictionary<string, FontFamily> fams = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
        public static FontFamily Family(string name)
        {
            FontFamily f;
            if (fams.TryGetValue(name ?? "", out f)) return f;
            try { f = new FontFamily(name); }
            catch { try { f = new FontFamily("Arial"); } catch { f = FontFamily.GenericSansSerif; } }
            fams[name ?? ""] = f;
            return f;
        }

        static FontStyle Bold(FontFamily ff)
        {
            if (ff.IsStyleAvailable(FontStyle.Bold)) return FontStyle.Bold;
            if (ff.IsStyleAvailable(FontStyle.Regular)) return FontStyle.Regular;
            return FontStyle.Italic;
        }

        static GraphicsPath TextPath(string text, string font, float em)
        {
            GraphicsPath gp = new GraphicsPath();
            string t = string.IsNullOrEmpty(text) ? " " : text.Replace("\r\n", "\n");
            FontFamily ff = Family(font);
            using (StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                sf.Alignment = StringAlignment.Center;
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                gp.AddString(t, ff, (int)Bold(ff), Math.Max(2f, em), new PointF(0, 0), sf);
            }
            RectangleF b = gp.GetBounds();
            using (Matrix m = new Matrix())
            {
                m.Translate(-(b.X + b.Width / 2f), -(b.Y + b.Height / 2f));
                gp.Transform(m);
            }
            return gp;
        }

        static Color Lerp(Color a, Color b, float t)
        {
            return Color.FromArgb(a.A, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        static Color Dark(Color c, float t) { return Lerp(c, Color.Black, t); }

        // ukuran kotak lokal layer (px) bila unit = sisi terpendek kanvas
        static RectangleF LocalBounds(Layer l, float unit)
        {
            float s = Math.Max(2f, l.Size * unit);
            if (l.Kind == 0)
            {
                using (GraphicsPath gp = TextPath(l.Text, l.FontName, s))
                {
                    RectangleF b = gp.GetBounds();
                    float pad = s * (l.Style == 2 ? 0.45f : 0.32f);
                    b.Inflate(pad, pad);
                    if (l.Style == 7 || l.Style == 1 || l.Style == 5) { b.Width += s * 0.12f; b.Height += s * 0.12f; }
                    return b;
                }
            }
            if (l.Kind == 2 && l.Img != null)
            {
                float hh = s * l.Img.Height / Math.Max(1f, l.Img.Width);
                return new RectangleF(-s / 2f, -hh / 2f, s, hh);
            }
            StickerDef d = FindSticker(l.Sticker);
            float w = s * d.Wf, h = s * d.Hf;
            return new RectangleF(-w / 2f - s * 0.04f, -h / 2f - s * 0.04f, w + s * 0.08f, h + s * 0.08f);
        }

        static Bitmap LayerBitmap(Layer l, float unit, out RectangleF rect)
        {
            string key = ((int)Math.Round(unit)).ToString() + "|" + l.Version;
            if (l.Cache != null && l.CacheKey == key) { rect = l.CacheRect; return l.Cache; }
            if (l.Cache != null) { l.Cache.Dispose(); l.Cache = null; }
            RectangleF b = LocalBounds(l, unit);
            b.Inflate(2, 2);
            int bw = Math.Max(1, Math.Min(8000, (int)Math.Ceiling(b.Width))), bh = Math.Max(1, Math.Min(8000, (int)Math.Ceiling(b.Height)));
            Bitmap bmp = new Bitmap(bw, bh, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.TranslateTransform(-b.X, -b.Y);
                float s = Math.Max(2f, l.Size * unit);
                if (l.Kind == 0) DrawText(g, l, s);
                else if (l.Kind == 2) { if (l.Img != null) { RectangleF r = LocalBounds(l, unit); g.DrawImage(l.Img, r); } }
                else DrawSticker(g, l, s);
            }
            l.Cache = bmp; l.CacheKey = key; l.CacheRect = b;
            rect = b;
            return bmp;
        }

        public static void DrawLayer(Graphics g, Layer l, RectangleF canvas)
        {
            float unit = Math.Min(canvas.Width, canvas.Height);
            RectangleF lr;
            Bitmap b = LayerBitmap(l, unit, out lr);
            GraphicsState st = g.Save();
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TranslateTransform(canvas.X + l.Cx * canvas.Width, canvas.Y + l.Cy * canvas.Height);
            g.RotateTransform(l.Rot);
            if (l.FlipX && l.Kind != 0) g.ScaleTransform(-1, 1);
            if (l.Opacity >= 100) g.DrawImage(b, lr);
            else
            {
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ColorMatrix cm = new ColorMatrix();
                    cm.Matrix33 = Math.Max(0, l.Opacity) / 100f;
                    ia.SetColorMatrix(cm);
                    g.DrawImage(b, new Rectangle((int)Math.Round(lr.X), (int)Math.Round(lr.Y), b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, ia);
                }
            }
            g.Restore(st);
        }

        // titik layar -> koordinat lokal layer
        public static PointF ToLocal(Layer l, RectangleF canvas, PointF p)
        {
            float cx = canvas.X + l.Cx * canvas.Width, cy = canvas.Y + l.Cy * canvas.Height;
            double a = -l.Rot * Math.PI / 180;
            float dx = p.X - cx, dy = p.Y - cy;
            return new PointF((float)(dx * Math.Cos(a) - dy * Math.Sin(a)), (float)(dx * Math.Sin(a) + dy * Math.Cos(a)));
        }

        public static PointF ToScreen(Layer l, RectangleF canvas, PointF lp)
        {
            float cx = canvas.X + l.Cx * canvas.Width, cy = canvas.Y + l.Cy * canvas.Height;
            double a = l.Rot * Math.PI / 180;
            return new PointF(cx + (float)(lp.X * Math.Cos(a) - lp.Y * Math.Sin(a)), cy + (float)(lp.X * Math.Sin(a) + lp.Y * Math.Cos(a)));
        }

        public static RectangleF Bounds(Layer l, RectangleF canvas)
        {
            return LocalBounds(l, Math.Min(canvas.Width, canvas.Height));
        }

        // ---------- Gaya teks ----------
        static void DrawText(Graphics g, Layer l, float em)
        {
            using (GraphicsPath gp = TextPath(l.Text, l.FontName, em))
            {
                float ow = Math.Max(1f, em * 0.12f);
                Color c = l.Color;
                RectangleF tb = gp.GetBounds();
                switch (l.Style)
                {
                    case 0:
                        using (Pen p = OutPen(Color.Black, ow)) g.DrawPath(p, gp);
                        Fill(g, gp, c);
                        break;
                    case 1:
                        Offset(g, gp, em * 0.07f, em * 0.07f, Color.FromArgb(160, 0, 0, 0), ow * 1.6f);
                        using (Pen p = OutPen(Color.Black, ow * 1.6f)) g.DrawPath(p, gp);
                        Fill(g, gp, c);
                        break;
                    case 2:
                        for (int i = 5; i >= 1; i--)
                            using (Pen p = OutPen(Color.FromArgb(38, c), ow * i * 1.3f)) g.DrawPath(p, gp);
                        using (Pen p = OutPen(c, ow * 0.7f)) g.DrawPath(p, gp);
                        Fill(g, gp, Lerp(c, Color.White, 0.75f));
                        break;
                    case 3:
                        {
                            RectangleF r = tb; r.Inflate(em * 0.28f, em * 0.2f);
                            using (GraphicsPath rp = Round(r, em * 0.22f))
                            using (SolidBrush bb = new SolidBrush(Color.FromArgb(185, 0, 0, 0))) g.FillPath(bb, rp);
                            Fill(g, gp, c);
                        }
                        break;
                    case 4:
                        {
                            RectangleF r = tb; r.Inflate(em * 0.3f, em * 0.2f);
                            using (GraphicsPath rp = Round(r, em * 0.12f))
                            using (SolidBrush bb = new SolidBrush(c)) g.FillPath(bb, rp);
                            Fill(g, gp, IsLight(c) ? Color.FromArgb(30, 30, 30) : Color.White);
                        }
                        break;
                    case 5:
                        for (int i = 3; i >= 1; i--)
                            Offset(g, gp, em * 0.03f * i, em * 0.04f * i, Color.FromArgb(45, 0, 0, 0), 0);
                        Fill(g, gp, c);
                        break;
                    case 6:
                        using (Pen p = OutPen(Color.White, ow * 0.9f)) g.DrawPath(p, gp);
                        {
                            RectangleF r = tb; if (r.Height < 1) r.Height = 1;
                            using (LinearGradientBrush lg = new LinearGradientBrush(new PointF(r.X, r.Y), new PointF(r.X, r.Bottom + 1), c, Lerp(c, Color.FromArgb(255, 215, 70), 0.85f)))
                                g.FillPath(lg, gp);
                        }
                        break;
                    case 7:
                        for (int i = 7; i >= 1; i--)
                            Offset(g, gp, em * 0.012f * i, em * 0.014f * i, Dark(c, 0.15f), ow * 1.3f);
                        using (Pen p = OutPen(Color.Black, ow * 1.3f)) g.DrawPath(p, gp);
                        Fill(g, gp, Color.White);
                        break;
                    case 9:
                        using (Pen p = OutPen(c, ow * 0.6f)) g.DrawPath(p, gp);
                        break;
                    default:
                        Fill(g, gp, c);
                        break;
                }
            }
        }

        static bool IsLight(Color c) { return c.R * 0.299 + c.G * 0.587 + c.B * 0.114 > 170; }

        static Pen OutPen(Color c, float w)
        {
            Pen p = new Pen(c, Math.Max(0.5f, w));
            p.LineJoin = LineJoin.Round;
            return p;
        }

        static void Fill(Graphics g, GraphicsPath gp, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, gp);
        }

        static void Offset(Graphics g, GraphicsPath gp, float dx, float dy, Color c, float pen)
        {
            using (GraphicsPath cp = (GraphicsPath)gp.Clone())
            using (Matrix m = new Matrix())
            {
                m.Translate(dx, dy);
                cp.Transform(m);
                if (pen > 0) using (Pen p = OutPen(c, pen)) g.DrawPath(p, cp);
                Fill(g, cp, c);
            }
        }

        // ---------- Stiker (vektor, kotak 100 x 100 berpusat di 0) ----------
        static void DrawSticker(Graphics g, Layer l, float size)
        {
            StickerDef d = FindSticker(l.Sticker);
            GraphicsState st = g.Save();
            g.ScaleTransform(size / 100f, size / 100f);
            Color c = l.Color;
            using (SolidBrush br = new SolidBrush(c))
            using (Pen line = new Pen(Dark(c, 0.35f), 4f))
            using (Pen black = new Pen(Color.FromArgb(40, 40, 40), 5f))
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                line.LineJoin = LineJoin.Round; black.LineJoin = LineJoin.Round;
                switch (d.Id)
                {
                    case "heart":
                        using (GraphicsPath p = Heart())
                        {
                            g.FillPath(br, p);
                            using (Pen wp = new Pen(Color.White, 5f)) { wp.LineJoin = LineJoin.Round; g.DrawPath(wp, p); }
                        }
                        using (SolidBrush hl = new SolidBrush(Color.FromArgb(140, 255, 255, 255))) g.FillEllipse(hl, -32, -26, 14, 10);
                        break;
                    case "star":
                        {
                            PointF[] s = Icons.Star(0, 4, 50, 21);
                            g.FillPolygon(br, s);
                            g.DrawPolygon(line, s);
                        }
                        break;
                    case "sparkle":
                        g.FillPolygon(br, Star4(0, 0, 48, 9));
                        g.FillPolygon(br, Star4(32, -30, 16, 4));
                        g.FillPolygon(br, Star4(-30, 30, 11, 3));
                        break;
                    case "crown":
                        {
                            PointF[] cr = { new PointF(-46, 28), new PointF(-46, -22), new PointF(-22, 4), new PointF(0, -38), new PointF(22, 4), new PointF(46, -22), new PointF(46, 28) };
                            g.FillPolygon(br, cr);
                            g.DrawPolygon(line, cr);
                            using (SolidBrush band = new SolidBrush(Dark(c, 0.3f))) g.FillRectangle(band, -46, 18, 92, 12);
                            g.FillEllipse(br, -52, -30, 12, 12); g.FillEllipse(br, -6, -46, 12, 12); g.FillEllipse(br, 40, -30, 12, 12);
                            using (SolidBrush gem = new SolidBrush(Color.FromArgb(230, 40, 70))) g.FillEllipse(gem, -6, 2, 12, 12);
                        }
                        break;
                    case "smile":
                        g.FillEllipse(br, -48, -48, 96, 96);
                        g.DrawEllipse(line, -48, -48, 96, 96);
                        using (SolidBrush dk = new SolidBrush(Color.FromArgb(60, 40, 20)))
                        {
                            g.FillEllipse(dk, -22, -22, 12, 18); g.FillEllipse(dk, 10, -22, 12, 18);
                        }
                        using (Pen sm = new Pen(Color.FromArgb(60, 40, 20), 7f)) { sm.StartCap = LineCap.Round; sm.EndCap = LineCap.Round; g.DrawArc(sm, -28, -18, 56, 50, 25, 130); }
                        break;
                    case "fire":
                        using (GraphicsPath f = Flame(1f)) g.FillPath(br, f);
                        using (GraphicsPath f = Flame(0.55f))
                        using (SolidBrush y = new SolidBrush(Color.FromArgb(255, 220, 60))) { using (Matrix m = new Matrix()) { m.Translate(0, 18); f.Transform(m); } g.FillPath(y, f); }
                        break;
                    case "bolt":
                        {
                            PointF[] b = { new PointF(10, -50), new PointF(-30, 6), new PointF(-4, 6), new PointF(-14, 50), new PointF(30, -10), new PointF(4, -10) };
                            g.FillPolygon(br, b);
                            g.DrawPolygon(line, b);
                        }
                        break;
                    case "sun":
                        using (Pen ray = new Pen(c, 7f))
                        {
                            ray.StartCap = LineCap.Round; ray.EndCap = LineCap.Round;
                            for (int i = 0; i < 12; i++)
                            {
                                double a = i * Math.PI / 6;
                                g.DrawLine(ray, (float)(Math.Cos(a) * 34), (float)(Math.Sin(a) * 34), (float)(Math.Cos(a) * 48), (float)(Math.Sin(a) * 48));
                            }
                        }
                        g.FillEllipse(br, -27, -27, 54, 54);
                        break;
                    case "flower":
                        for (int i = 0; i < 5; i++)
                        {
                            GraphicsState ps = g.Save();
                            g.RotateTransform(i * 72);
                            g.FillEllipse(br, -15, -50, 30, 46);
                            g.Restore(ps);
                        }
                        using (SolidBrush ctr = new SolidBrush(Color.FromArgb(255, 210, 40))) g.FillEllipse(ctr, -15, -15, 30, 30);
                        break;
                    case "music":
                        g.FillEllipse(br, -40, 18, 26, 20);
                        g.FillEllipse(br, 14, 8, 26, 20);
                        g.FillRectangle(br, -18, -36, 6, 62);
                        g.FillRectangle(br, 36, -46, 6, 62);
                        g.FillPolygon(br, new PointF[] { new PointF(-18, -36), new PointF(42, -46), new PointF(42, -32), new PointF(-18, -22) });
                        break;
                    case "pin":
                        using (GraphicsPath p = new GraphicsPath())
                        {
                            p.AddArc(-34, -50, 68, 68, 150, 240);
                            p.AddLine(29, 1, 0, 50);
                            p.CloseFigure();
                            g.FillPath(br, p);
                        }
                        g.FillEllipse(white, -13, -29, 26, 26);
                        break;
                    case "check":
                        g.FillEllipse(br, -48, -48, 96, 96);
                        using (Pen ck = new Pen(Color.White, 11f)) { ck.StartCap = LineCap.Round; ck.EndCap = LineCap.Round; ck.LineJoin = LineJoin.Round; g.DrawLines(ck, new PointF[] { new PointF(-24, 2), new PointF(-6, 20), new PointF(26, -16) }); }
                        break;
                    case "cross":
                        g.FillEllipse(br, -48, -48, 96, 96);
                        using (Pen ck = new Pen(Color.White, 11f)) { ck.StartCap = LineCap.Round; ck.EndCap = LineCap.Round; g.DrawLine(ck, -20, -20, 20, 20); g.DrawLine(ck, 20, -20, -20, 20); }
                        break;
                    case "arrow":
                        {
                            PointF[] a = { new PointF(-48, -12), new PointF(10, -12), new PointF(10, -34), new PointF(48, 0), new PointF(10, 34), new PointF(10, 12), new PointF(-48, 12) };
                            g.FillPolygon(br, a);
                            g.DrawPolygon(black, a);
                        }
                        break;
                    case "ring":
                        using (Pen rp = new Pen(c, 8f)) g.DrawEllipse(rp, -45, -45, 90, 90);
                        break;
                    case "bubble":
                        using (GraphicsPath p = new GraphicsPath())
                        {
                            p.AddEllipse(-62, -46, 124, 78);
                            using (GraphicsPath tail = new GraphicsPath())
                            {
                                tail.AddPolygon(new PointF[] { new PointF(-22, 22), new PointF(-40, 50), new PointF(2, 28) });
                                g.FillPath(br, tail);
                                g.DrawPath(black, tail);
                            }
                            g.FillPath(br, p);
                            g.DrawPath(black, p);
                        }
                        g.FillPolygon(br, new PointF[] { new PointF(-20, 20), new PointF(-36, 44), new PointF(0, 26) });
                        BadgeText(g, l.Text, l.FontName, new RectangleF(-52, -38, 104, 60), IsLight(c) ? Color.FromArgb(30, 30, 30) : Color.White);
                        break;
                    case "burst":
                        {
                            PointF[] s = new PointF[32];
                            for (int i = 0; i < 32; i++)
                            {
                                double a = -Math.PI / 2 + i * Math.PI / 16;
                                float r = i % 2 == 0 ? 50 : 40;
                                s[i] = new PointF((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
                            }
                            g.FillPolygon(br, s);
                            using (Pen wp = new Pen(Color.White, 3f)) g.DrawPolygon(wp, s);
                            BadgeText(g, l.Text, l.FontName, new RectangleF(-34, -28, 68, 56), IsLight(c) ? Color.FromArgb(30, 30, 30) : Color.White);
                        }
                        break;
                    case "pill":
                        {
                            RectangleF r = new RectangleF(-88, -33, 176, 66);
                            using (GraphicsPath p = Round(r, 33)) { g.FillPath(br, p); using (Pen wp = new Pen(Color.White, 4f)) g.DrawPath(wp, p); }
                            BadgeText(g, l.Text, l.FontName, new RectangleF(-74, -26, 148, 52), IsLight(c) ? Color.FromArgb(30, 30, 30) : Color.White);
                        }
                        break;
                    case "ribbon":
                        {
                            using (SolidBrush dk = new SolidBrush(Dark(c, 0.35f)))
                            {
                                g.FillPolygon(dk, new PointF[] { new PointF(-100, -18), new PointF(-76, -18), new PointF(-76, 26), new PointF(-100, 26), new PointF(-88, 4) });
                                g.FillPolygon(dk, new PointF[] { new PointF(100, -18), new PointF(76, -18), new PointF(76, 26), new PointF(100, 26), new PointF(88, 4) });
                            }
                            g.FillRectangle(br, -82, -28, 164, 46);
                            BadgeText(g, l.Text, l.FontName, new RectangleF(-74, -24, 148, 38), IsLight(c) ? Color.FromArgb(30, 30, 30) : Color.White);
                        }
                        break;
                    case "badge":
                        {
                            PointF[] s = new PointF[24];
                            for (int i = 0; i < 24; i++)
                            {
                                double a = -Math.PI / 2 + i * Math.PI / 12;
                                float r = i % 2 == 0 ? 50 : 45;
                                s[i] = new PointF((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
                            }
                            g.FillPolygon(br, s);
                            using (Pen wp = new Pen(Color.White, 3f)) g.DrawEllipse(wp, -38, -38, 76, 76);
                            BadgeText(g, l.Text, l.FontName, new RectangleF(-32, -30, 64, 60), IsLight(c) ? Color.FromArgb(30, 30, 30) : Color.White);
                        }
                        break;
                }
            }
            g.Restore(st);
        }

        static void BadgeText(Graphics g, string text, string font, RectangleF box, Color c)
        {
            if (string.IsNullOrEmpty(text)) return;
            using (GraphicsPath gp = TextPath(text, font, 40))
            {
                RectangleF b = gp.GetBounds();
                float s = Math.Min(box.Width / Math.Max(1f, b.Width), box.Height / Math.Max(1f, b.Height));
                using (Matrix m = new Matrix())
                {
                    m.Translate(box.X + box.Width / 2f, box.Y + box.Height / 2f);
                    m.Scale(s, s);
                    gp.Transform(m);
                }
                Fill(g, gp, c);
            }
        }

        static PointF[] Star4(float cx, float cy, float outer, float inner)
        {
            PointF[] p = new PointF[8];
            for (int i = 0; i < 8; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 4;
                float r = i % 2 == 0 ? outer : inner;
                p[i] = new PointF(cx + (float)(Math.Cos(a) * r), cy + (float)(Math.Sin(a) * r));
            }
            return p;
        }

        static GraphicsPath Heart()
        {
            GraphicsPath p = new GraphicsPath();
            p.AddBezier(0, -24, -10, -50, -52, -46, -48, -10);
            p.AddBezier(-48, -10, -45, 14, -18, 30, 0, 46);
            p.AddBezier(0, 46, 18, 30, 45, 14, 48, -10);
            p.AddBezier(48, -10, 52, -46, 10, -50, 0, -24);
            p.CloseFigure();
            return p;
        }

        static GraphicsPath Flame(float k)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddBezier(0, -50 * k, 30 * k, -20 * k, 44 * k, 0, 36 * k, 26 * k);
            p.AddBezier(36 * k, 26 * k, 28 * k, 48 * k, -28 * k, 48 * k, -36 * k, 26 * k);
            p.AddBezier(-36 * k, 26 * k, -44 * k, 4 * k, -20 * k, -6 * k, -10 * k, -24 * k);
            p.AddBezier(-10 * k, -24 * k, -4 * k, -14 * k, 6 * k, -30 * k, 0, -50 * k);
            p.CloseFigure();
            return p;
        }
    }
}
