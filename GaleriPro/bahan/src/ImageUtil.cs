using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;

namespace GaleriPro
{
    static class ImageUtil
    {
        public static readonly string[] Exts = { ".jpg", ".jpeg", ".jpe", ".jfif", ".png", ".bmp", ".dib", ".gif", ".tif", ".tiff", ".ico" };
        public static readonly string[] SaveExts = { ".jpg", ".png", ".bmp", ".gif", ".tif" };
        public const string OpenFilter = "Gambar|*.jpg;*.jpeg;*.jpe;*.jfif;*.png;*.bmp;*.dib;*.gif;*.tif;*.tiff;*.ico|Semua file|*.*";
        public const string SaveFilter = "JPEG (*.jpg)|*.jpg|PNG (*.png)|*.png|BMP (*.bmp)|*.bmp|GIF (*.gif)|*.gif|TIFF (*.tif)|*.tif";

        public static bool IsImage(string path)
        {
            string e = Path.GetExtension(path);
            if (string.IsNullOrEmpty(e)) return false;
            return Array.IndexOf(Exts, e.ToLowerInvariant()) >= 0;
        }

        static FileStream OpenShared(string path)
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        }

        public static int GetOrientation(Image img)
        {
            try
            {
                if (Array.IndexOf(img.PropertyIdList, 0x0112) >= 0)
                {
                    PropertyItem p = img.GetPropertyItem(0x0112);
                    if (p.Value != null && p.Value.Length >= 2) return BitConverter.ToUInt16(p.Value, 0);
                }
            }
            catch { }
            return 1;
        }

        public static void ApplyOrientation(Image bmp, int o)
        {
            RotateFlipType t;
            switch (o)
            {
                case 2: t = RotateFlipType.RotateNoneFlipX; break;
                case 3: t = RotateFlipType.Rotate180FlipNone; break;
                case 4: t = RotateFlipType.Rotate180FlipX; break;
                case 5: t = RotateFlipType.Rotate90FlipX; break;
                case 6: t = RotateFlipType.Rotate90FlipNone; break;
                case 7: t = RotateFlipType.Rotate270FlipX; break;
                case 8: t = RotateFlipType.Rotate270FlipNone; break;
                default: return;
            }
            bmp.RotateFlip(t);
        }

        // Muat gambar penuh ke memori (file tidak dikunci), orientasi EXIF diterapkan
        public static Bitmap Load(string path)
        {
            bool a;
            return Load(path, out a);
        }

        public static Bitmap Load(string path, out bool hasAlpha)
        {
            byte[] data = File.ReadAllBytes(path);
            using (MemoryStream ms = new MemoryStream(data))
            using (Image img = Image.FromStream(ms, true, true))
            {
                hasAlpha = (img.Flags & (int)ImageFlags.HasAlpha) != 0 || Image.IsAlphaPixelFormat(img.PixelFormat);
                int o = GetOrientation(img);
                Bitmap bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
                bmp.SetResolution(96, 96);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.DrawImage(img, new Rectangle(0, 0, img.Width, img.Height));
                }
                ApplyOrientation(bmp, o);
                return bmp;
            }
        }

        public static Size GetSize(string path)
        {
            try
            {
                using (FileStream fs = OpenShared(path))
                using (Image img = Image.FromStream(fs, false, false))
                {
                    int o = GetOrientation(img);
                    if (o >= 5 && o <= 8) return new Size(img.Height, img.Width);
                    return img.Size;
                }
            }
            catch { return Size.Empty; }
        }

        // Thumbnail persegi (size x size), gambar di tengah. Jika gagal kembalikan null.
        public static Bitmap MakeThumb(string path, int size, Color back)
        {
            try
            {
                using (FileStream fs = OpenShared(path))
                using (Image img = Image.FromStream(fs, false, false))
                {
                    int orient = GetOrientation(img);
                    Bitmap scaled = null;
                    if (size <= 160) scaled = FromEmbeddedThumb(img, size, orient);
                    if (scaled == null) scaled = ScaleToFit(img, size, size, orient);
                    Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(back);
                        g.DrawImage(scaled, (size - scaled.Width) / 2, (size - scaled.Height) / 2, scaled.Width, scaled.Height);
                    }
                    scaled.Dispose();
                    return bmp;
                }
            }
            catch { return null; }
        }

        // Thumbnail JPEG tertanam (EXIF) jauh lebih cepat untuk folder besar
        static Bitmap FromEmbeddedThumb(Image img, int size, int orient)
        {
            try
            {
                if (Array.IndexOf(img.PropertyIdList, 0x501B) < 0) return null;
                PropertyItem p = img.GetPropertyItem(0x501B);
                if (p.Value == null || p.Value.Length < 100) return null;
                using (MemoryStream ms = new MemoryStream(p.Value))
                using (Image t = Image.FromStream(ms, false, true))
                {
                    if (Math.Max(t.Width, t.Height) < size * 0.75) return null;
                    // rasio harus sama dgn foto asli (hindari thumbnail berbingkai hitam)
                    double r1 = (double)img.Width / img.Height, r2 = (double)t.Width / t.Height;
                    if (Math.Abs(r1 - r2) > 0.05) return null;
                    return ScaleToFit(t, size, size, orient);
                }
            }
            catch { return null; }
        }

        // Pratinjau dengan ukuran maksimum, rasio dipertahankan
        public static Bitmap MakePreview(string path, int maxW, int maxH)
        {
            try
            {
                using (FileStream fs = OpenShared(path))
                using (Image img = Image.FromStream(fs, false, false))
                {
                    return ScaleToFit(img, maxW, maxH, GetOrientation(img));
                }
            }
            catch { return null; }
        }

        static Bitmap ScaleToFit(Image img, int maxW, int maxH, int orientation)
        {
            bool swap = orientation >= 5 && orientation <= 8;
            int w = img.Width, h = img.Height;
            int boxW = swap ? maxH : maxW, boxH = swap ? maxW : maxH;
            double s = Math.Min((double)boxW / w, (double)boxH / h);
            if (s > 1) s = 1;
            int tw = Math.Max(1, (int)Math.Round(w * s)), th = Math.Max(1, (int)Math.Round(h * s));
            Bitmap small = new Bitmap(tw, th, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(small))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(img, new Rectangle(0, 0, tw, th));
            }
            ApplyOrientation(small, orientation);
            return small;
        }

        // ---------- Simpan ----------
        public static string NormalizeSaveExt(string path)
        {
            string e = (Path.GetExtension(path) ?? "").ToLowerInvariant();
            if (e == ".jpeg" || e == ".jpe" || e == ".jfif") return ".jpg";
            if (e == ".tiff") return ".tif";
            if (e == ".dib") return ".bmp";
            return e;
        }

        public static bool CanSave(string path)
        {
            return Array.IndexOf(SaveExts, NormalizeSaveExt(path)) >= 0;
        }

        static ImageCodecInfo GetEncoder(ImageFormat fmt)
        {
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders())
                if (c.FormatID == fmt.Guid) return c;
            return null;
        }

        public static ImageFormat FormatFor(string ext)
        {
            switch (ext)
            {
                case ".jpg": return ImageFormat.Jpeg;
                case ".png": return ImageFormat.Png;
                case ".bmp": return ImageFormat.Bmp;
                case ".gif": return ImageFormat.Gif;
                case ".tif": return ImageFormat.Tiff;
            }
            return ImageFormat.Png;
        }

        // Simpan aman: tulis ke file sementara dulu lalu ganti. exifSource = file asal untuk menyalin EXIF.
        public static void Save(Bitmap bmp, string path, int jpegQuality, string exifSource)
        {
            string ext = NormalizeSaveExt(path);
            if (!CanSave(path)) throw new Exception("Format simpan tidak didukung: " + ext);
            ImageFormat fmt = FormatFor(ext);
            Bitmap toSave = bmp;
            bool own = false;
            if (fmt.Guid == ImageFormat.Jpeg.Guid || fmt.Guid == ImageFormat.Bmp.Guid)
            {
                // JPEG/BMP tanpa alpha: ratakan ke latar putih
                toSave = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format24bppRgb);
                toSave.SetResolution(96, 96);
                using (Graphics g = Graphics.FromImage(toSave)) { g.Clear(Color.White); g.DrawImage(bmp, 0, 0, bmp.Width, bmp.Height); }
                own = true;
            }
            try
            {
                if (exifSource != null && fmt.Guid == ImageFormat.Jpeg.Guid) CopyExif(exifSource, toSave);
                string dir = Path.GetDirectoryName(Path.GetFullPath(path));
                string tmp = Path.Combine(dir, "~gp" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
                if (fmt.Guid == ImageFormat.Jpeg.Guid)
                {
                    ImageCodecInfo enc = GetEncoder(ImageFormat.Jpeg);
                    EncoderParameters ep = new EncoderParameters(1);
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)Math.Max(10, Math.Min(100, jpegQuality)));
                    toSave.Save(tmp, enc, ep);
                }
                else toSave.Save(tmp, fmt);
                if (File.Exists(path))
                {
                    FileAttributes a = File.GetAttributes(path);
                    if ((a & FileAttributes.ReadOnly) != 0) { File.Delete(tmp); throw new Exception("File bersifat read-only."); }
                    File.Delete(path);
                }
                File.Move(tmp, path);
            }
            finally
            {
                if (own) toSave.Dispose();
            }
        }

        static void CopyExif(string source, Image target)
        {
            try
            {
                if (!File.Exists(source)) return;
                using (FileStream fs = OpenShared(source))
                using (Image src = Image.FromStream(fs, false, false))
                {
                    foreach (PropertyItem p in src.PropertyItems)
                    {
                        // lewati thumbnail tertanam & ukuran lama
                        if (p.Id == 0x501B || p.Id == 0x5090 || p.Id == 0x5091 || p.Id == 0xA002 || p.Id == 0xA003 ||
                            p.Id == 0x0201 || p.Id == 0x0202 || p.Id == 0x0100 || p.Id == 0x0101) continue;
                        try
                        {
                            if (p.Id == 0x0112) { p.Value = BitConverter.GetBytes((ushort)1); p.Len = 2; p.Type = 3; }
                            target.SetPropertyItem(p);
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        // ---------- Edit ----------
        public static Bitmap Clone32(Bitmap src)
        {
            Bitmap b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b)) g.DrawImage(src, 0, 0, src.Width, src.Height);
            return b;
        }

        public static Bitmap Resize(Bitmap src, int w, int h)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
            using (ImageAttributes ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(src, new Rectangle(0, 0, w, h), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
            }
            return b;
        }

        public static Bitmap Crop(Bitmap src, Rectangle r)
        {
            r.Intersect(new Rectangle(0, 0, src.Width, src.Height));
            if (r.Width < 1 || r.Height < 1) return Clone32(src);
            Bitmap b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
                g.DrawImage(src, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);
            return b;
        }

        public static Bitmap ApplyMatrix(Bitmap src, ColorMatrix cm)
        {
            Bitmap b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            b.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(b))
            using (ImageAttributes ia = new ImageAttributes())
            {
                ia.SetColorMatrix(cm);
                g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
            }
            return b;
        }

        // bright -100..100, contrast -100..100, sat -100..100
        public static Bitmap Adjust(Bitmap src, int bright, int contrast, int sat)
        {
            float br = bright / 200f;
            float c = 1f + contrast / 100f;
            float s = 1f + sat / 100f;
            float lr = 0.3086f, lg = 0.6094f, lb = 0.0820f;
            float sr = (1 - s) * lr, sg = (1 - s) * lg, sb = (1 - s) * lb;
            float t = (1f - c) / 2f + br;
            float[][] m = {
                new float[] { c * (sr + s), c * sr, c * sr, 0, 0 },
                new float[] { c * sg, c * (sg + s), c * sg, 0, 0 },
                new float[] { c * sb, c * sb, c * (sb + s), 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { t, t, t, 0, 1 }
            };
            return ApplyMatrix(src, new ColorMatrix(m));
        }

        public static Bitmap Grayscale(Bitmap src) { return Adjust(src, 0, 0, -100); }

        public static Bitmap Sepia(Bitmap src)
        {
            float[][] m = {
                new float[] { 0.393f, 0.349f, 0.272f, 0, 0 },
                new float[] { 0.769f, 0.686f, 0.534f, 0, 0 },
                new float[] { 0.189f, 0.168f, 0.131f, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { 0, 0, 0, 0, 1 }
            };
            return ApplyMatrix(src, new ColorMatrix(m));
        }

        public static Bitmap Invert(Bitmap src)
        {
            float[][] m = {
                new float[] { -1, 0, 0, 0, 0 },
                new float[] { 0, -1, 0, 0, 0 },
                new float[] { 0, 0, -1, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { 1, 1, 1, 0, 1 }
            };
            return ApplyMatrix(src, new ColorMatrix(m));
        }

        // ---------- Info / EXIF ----------
        static string Ascii(PropertyItem p)
        {
            if (p.Value == null) return "";
            return System.Text.Encoding.ASCII.GetString(p.Value).Trim('\0', ' ');
        }

        static double Rational(PropertyItem p, out uint num, out uint den)
        {
            num = 0; den = 0;
            if (p.Value == null || p.Value.Length < 8) return 0;
            num = BitConverter.ToUInt32(p.Value, 0);
            den = BitConverter.ToUInt32(p.Value, 4);
            return den == 0 ? 0 : (double)num / den;
        }

        public static List<KeyValuePair<string, string>> ReadExif(string path)
        {
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            try
            {
                using (FileStream fs = OpenShared(path))
                using (Image img = Image.FromStream(fs, false, false))
                {
                    int o = GetOrientation(img);
                    bool swap = o >= 5 && o <= 8;
                    list.Add(new KeyValuePair<string, string>("Dimensi", (swap ? img.Height : img.Width) + " x " + (swap ? img.Width : img.Height) + " px"));
                    list.Add(new KeyValuePair<string, string>("Format", FormatName(img.RawFormat)));
                    list.Add(new KeyValuePair<string, string>("Warna", Image.GetPixelFormatSize(img.PixelFormat) + " bit"));
                    int[] ids = img.PropertyIdList;
                    string make = "", model = "";
                    foreach (int id in ids)
                    {
                        PropertyItem p;
                        try { p = img.GetPropertyItem(id); } catch { continue; }
                        uint n, d;
                        switch (id)
                        {
                            case 0x010F: make = Ascii(p); break;
                            case 0x0110: model = Ascii(p); break;
                            case 0x9003: list.Add(new KeyValuePair<string, string>("Tanggal ambil", Ascii(p))); break;
                            case 0x829A:
                                double ex = Rational(p, out n, out d);
                                if (ex > 0) list.Add(new KeyValuePair<string, string>("Shutter", ex < 1 && n > 0 ? "1/" + Math.Round(1 / ex) + " dtk" : ex.ToString("0.#", CultureInfo.InvariantCulture) + " dtk"));
                                break;
                            case 0x829D:
                                double f = Rational(p, out n, out d);
                                if (f > 0) list.Add(new KeyValuePair<string, string>("Aperture", "f/" + f.ToString("0.0", CultureInfo.InvariantCulture)));
                                break;
                            case 0x8827:
                                if (p.Value != null && p.Value.Length >= 2) list.Add(new KeyValuePair<string, string>("ISO", BitConverter.ToUInt16(p.Value, 0).ToString()));
                                break;
                            case 0x920A:
                                double fl = Rational(p, out n, out d);
                                if (fl > 0) list.Add(new KeyValuePair<string, string>("Focal", fl.ToString("0.#", CultureInfo.InvariantCulture) + " mm"));
                                break;
                            case 0x9209:
                                if (p.Value != null && p.Value.Length >= 2) list.Add(new KeyValuePair<string, string>("Flash", (BitConverter.ToUInt16(p.Value, 0) & 1) == 1 ? "Menyala" : "Tidak"));
                                break;
                        }
                    }
                    string cam = (make + " " + model).Trim();
                    if (model.StartsWith(make, StringComparison.OrdinalIgnoreCase) && make.Length > 0) cam = model;
                    if (cam.Length > 0) list.Insert(3, new KeyValuePair<string, string>("Kamera", cam));
                }
            }
            catch
            {
                list.Add(new KeyValuePair<string, string>("Status", "Gambar tidak bisa dibaca / rusak"));
            }
            return list;
        }

        public static string FormatName(ImageFormat f)
        {
            if (f.Guid == ImageFormat.Jpeg.Guid) return "JPEG";
            if (f.Guid == ImageFormat.Png.Guid) return "PNG";
            if (f.Guid == ImageFormat.Bmp.Guid || f.Guid == ImageFormat.MemoryBmp.Guid) return "BMP";
            if (f.Guid == ImageFormat.Gif.Guid) return "GIF";
            if (f.Guid == ImageFormat.Tiff.Guid) return "TIFF";
            if (f.Guid == ImageFormat.Icon.Guid) return "ICO";
            return "Lainnya";
        }

        public static string SizeText(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            if (bytes < 1024L * 1024 * 1024) return (bytes / 1048576.0).ToString("0.0") + " MB";
            return (bytes / 1073741824.0).ToString("0.00") + " GB";
        }

        // Pengurutan nama alami (foto2 < foto10)
        public static int NaturalCompare(string a, string b)
        {
            int i = 0, j = 0;
            while (i < a.Length && j < b.Length)
            {
                if (char.IsDigit(a[i]) && char.IsDigit(b[j]))
                {
                    int si = i, sj = j;
                    while (i < a.Length && char.IsDigit(a[i])) i++;
                    while (j < b.Length && char.IsDigit(b[j])) j++;
                    string na = a.Substring(si, i - si).TrimStart('0'), nb = b.Substring(sj, j - sj).TrimStart('0');
                    if (na.Length != nb.Length) return na.Length.CompareTo(nb.Length);
                    int c = string.CompareOrdinal(na, nb);
                    if (c != 0) return c;
                }
                else
                {
                    int c = char.ToLowerInvariant(a[i]).CompareTo(char.ToLowerInvariant(b[j]));
                    if (c != 0) return c;
                    i++; j++;
                }
            }
            return (a.Length - i).CompareTo(b.Length - j);
        }

        public static string UniquePath(string path)
        {
            if (!File.Exists(path)) return path;
            string dir = Path.GetDirectoryName(path), name = Path.GetFileNameWithoutExtension(path), ext = Path.GetExtension(path);
            for (int n = 1; n < 100000; n++)
            {
                string p = Path.Combine(dir, name + " (" + n + ")" + ext);
                if (!File.Exists(p)) return p;
            }
            return path;
        }

        public static bool ValidFileName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Trim().Length == 0) return false;
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
            if (name == "." || name == ".." || name.EndsWith(".") || name.EndsWith(" ")) return false;
            string stem = Path.GetFileNameWithoutExtension(name).ToUpperInvariant();
            string[] reserved = { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "LPT1", "LPT2", "LPT3" };
            return Array.IndexOf(reserved, stem) < 0;
        }
    }

    // ---------- Tema gelap ----------
    static class Theme
    {
        public static readonly Color Back = Color.FromArgb(30, 32, 36);
        public static readonly Color Panel = Color.FromArgb(40, 43, 48);
        public static readonly Color Panel2 = Color.FromArgb(52, 56, 62);
        public static readonly Color Text = Color.FromArgb(230, 232, 235);
        public static readonly Color Dim = Color.FromArgb(150, 155, 162);
        public static readonly Color Accent = Color.FromArgb(0, 150, 220);
        public static readonly Color Star = Color.FromArgb(255, 196, 0);

        public static Color LabelColor(string label)
        {
            switch (label)
            {
                case "Merah": return Color.FromArgb(230, 70, 70);
                case "Kuning": return Color.FromArgb(240, 200, 40);
                case "Hijau": return Color.FromArgb(70, 190, 90);
                case "Biru": return Color.FromArgb(60, 140, 240);
                case "Ungu": return Color.FromArgb(160, 90, 220);
            }
            return Color.Empty;
        }

        public static Color ExtColor(string ext)
        {
            switch (ext)
            {
                case "JPG": return Color.FromArgb(45, 127, 249);
                case "PNG": return Color.FromArgb(32, 160, 96);
                case "BMP": return Color.FromArgb(142, 91, 216);
                case "GIF": return Color.FromArgb(224, 117, 45);
                case "TIF": return Color.FromArgb(208, 64, 96);
            }
            return Color.FromArgb(110, 115, 125);
        }

        public static string ExtLabel(string path)
        {
            string e = (System.IO.Path.GetExtension(path) ?? "").TrimStart('.').ToUpperInvariant();
            if (e == "JPEG" || e == "JPE" || e == "JFIF") return "JPG";
            if (e == "TIFF") return "TIF";
            if (e == "DIB") return "BMP";
            return e;
        }

        public static void Apply(System.Windows.Forms.ToolStrip ts)
        {
            ts.Renderer = new System.Windows.Forms.ToolStripProfessionalRenderer(new DarkColors());
            ts.BackColor = Panel;
            ts.ForeColor = Text;
            foreach (System.Windows.Forms.ToolStripItem it in ts.Items) ApplyItem(it);
        }

        public static void ApplyItem(System.Windows.Forms.ToolStripItem it)
        {
            it.ForeColor = Text;
            System.Windows.Forms.ToolStripDropDownItem dd = it as System.Windows.Forms.ToolStripDropDownItem;
            if (dd != null)
            {
                dd.DropDown.BackColor = Panel;
                foreach (System.Windows.Forms.ToolStripItem c in dd.DropDownItems) ApplyItem(c);
            }
        }

        public static string Badge { get { return " v" + AppInfo.Version + " "; } }
    }

    class DarkColors : System.Windows.Forms.ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Theme.Panel2; } }
        public override Color MenuItemBorder { get { return Theme.Accent; } }
        public override Color MenuBorder { get { return Theme.Panel2; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.Panel2; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.Panel2; } }
        public override Color MenuItemPressedGradientBegin { get { return Theme.Panel2; } }
        public override Color MenuItemPressedGradientEnd { get { return Theme.Panel2; } }
        public override Color MenuStripGradientBegin { get { return Theme.Panel; } }
        public override Color MenuStripGradientEnd { get { return Theme.Panel; } }
        public override Color ToolStripDropDownBackground { get { return Theme.Panel; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Panel; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Panel; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Panel; } }
        public override Color ToolStripGradientBegin { get { return Theme.Panel; } }
        public override Color ToolStripGradientMiddle { get { return Theme.Panel; } }
        public override Color ToolStripGradientEnd { get { return Theme.Panel; } }
        public override Color ToolStripBorder { get { return Theme.Panel; } }
        public override Color StatusStripGradientBegin { get { return Theme.Panel; } }
        public override Color StatusStripGradientEnd { get { return Theme.Panel; } }
        public override Color SeparatorDark { get { return Theme.Panel2; } }
        public override Color SeparatorLight { get { return Theme.Panel2; } }
        public override Color ButtonSelectedHighlight { get { return Theme.Panel2; } }
        public override Color ButtonSelectedGradientBegin { get { return Theme.Panel2; } }
        public override Color ButtonSelectedGradientMiddle { get { return Theme.Panel2; } }
        public override Color ButtonSelectedGradientEnd { get { return Theme.Panel2; } }
        public override Color ButtonSelectedBorder { get { return Theme.Accent; } }
        public override Color ButtonPressedGradientBegin { get { return Theme.Accent; } }
        public override Color ButtonPressedGradientMiddle { get { return Theme.Accent; } }
        public override Color ButtonPressedGradientEnd { get { return Theme.Accent; } }
        public override Color ButtonCheckedGradientBegin { get { return Theme.Accent; } }
        public override Color ButtonCheckedGradientMiddle { get { return Theme.Accent; } }
        public override Color ButtonCheckedGradientEnd { get { return Theme.Accent; } }
        public override Color CheckBackground { get { return Theme.Accent; } }
        public override Color CheckSelectedBackground { get { return Theme.Accent; } }
        public override Color CheckPressedBackground { get { return Theme.Accent; } }
    }
}
