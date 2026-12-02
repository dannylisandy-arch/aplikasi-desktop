// SaveAll Desktop - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy.
// Catatan: ditulis untuk compiler C# 5 bawaan .NET Framework 4 (tanpa $"", ?., =>, nameof).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace SaveAllDesktop
{
    static class AppInfo
    {
        public const string Name = "SaveAll Desktop";
        public const string Version = "1.2.17";
        public const string Credit = "Credit to Danny Lisandy";
        static string variant;

        // "win10" (Windows 10/11, lengkap) atau "win7" (Windows 7/8, terbatas). Ditulis oleh 2-BUILD.bat.
        public static string Variant
        {
            get
            {
                if (variant == null)
                {
                    variant = "win10";
                    try
                    {
                        string f = Path.Combine(Paths.AppDir, "variant.txt");
                        if (File.Exists(f) && File.ReadAllText(f).Trim().ToLowerInvariant() == "win7") variant = "win7";
                    }
                    catch (Exception) { }
                }
                return variant;
            }
        }

        public static string VariantLabel
        {
            get { return Variant == "win7" ? L.T("Windows 7/8 (terbatas)", "Windows 7/8 (limited)") : "Windows 10/11"; }
        }

        public static string Title
        {
            get { return Name + " v" + Version + " - " + VariantLabel; }
        }

        public static bool IsOldWindows
        {
            get { return Environment.OSVersion.Version.Major < 10; }
        }
    }

    // Bahasa tampilan: Indonesia (bawaan) / Inggris
    static class L
    {
        public static bool En;
        public static string T(string id, string en) { return En ? en : id; }
    }

    static class Paths
    {
        public static string AppDir
        {
            get { return Path.GetDirectoryName(Application.ExecutablePath); }
        }

        // Pengaturan & daftar unduhan SaveAll Desktop
        public static string Config
        {
            get { return Ensure(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SaveAll Desktop")); }
        }

        // Folder data helper (sama dengan helper extension SaveAll, supaya torrent/jeda tetap nyambung)
        public static string HelperData
        {
            get { return Ensure(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GrabAll")); }
        }

        // Paket yt-dlp yang diperbarui (dipakai lebih dulu daripada bawaan installer)
        public static string Pkgs
        {
            get { return Path.Combine(HelperData, AppInfo.Variant == "win7" ? "pkgs-py38" : "pkgs-py312"); }
        }

        public static string Engine { get { return Path.Combine(AppDir, "engine"); } }
        public static string Python { get { return Path.Combine(Path.Combine(Engine, "python"), "python.exe"); } }
        public static string HostScript { get { return Path.Combine(Engine, "graball_host.py"); } }
        public static string Bin { get { return Path.Combine(Engine, "bin"); } }

        public static string DefaultDownloads
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                return Directory.Exists(p) ? p : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            }
        }

        public static string Ensure(string dir)
        {
            try { Directory.CreateDirectory(dir); } catch (Exception) { }
            return dir;
        }

        // Lokasi jaringan (\\server\...) tidak dibuka/ditulis demi keamanan
        public static bool IsLocal(string p)
        {
            if (string.IsNullOrEmpty(p)) return false;
            if (p.StartsWith("\\\\") || p.StartsWith("//")) return false;
            return p.Length > 2 && p[1] == ':';
        }
    }

    static class Json
    {
        static readonly JavaScriptSerializer js = Make();

        static JavaScriptSerializer Make()
        {
            JavaScriptSerializer j = new JavaScriptSerializer();
            j.MaxJsonLength = int.MaxValue;
            j.RecursionLimit = 64;
            return j;
        }

        public static string Write(object o)
        {
            lock (js) return js.Serialize(o);
        }

        public static object ReadAny(string s)
        {
            lock (js) return js.DeserializeObject(s);
        }

        public static Dictionary<string, object> Read(string s)
        {
            return ReadAny(s) as Dictionary<string, object>;
        }

        public static string Str(IDictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null) return Convert.ToString(v, CultureInfo.InvariantCulture);
            return "";
        }

        public static double Num(IDictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return 0;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
            catch (Exception) { return 0; }
        }

        public static bool Has(IDictionary<string, object> d, string k)
        {
            object v;
            return d != null && d.TryGetValue(k, out v) && v != null;
        }

        public static bool Bool(IDictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return false;
            if (v is bool) return (bool)v;
            return Convert.ToString(v, CultureInfo.InvariantCulture) == "1";
        }

        public static object[] Arr(IDictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v)) return new object[0];
            object[] a = v as object[];
            if (a != null) return a;
            System.Collections.ArrayList al = v as System.Collections.ArrayList;
            return al != null ? al.ToArray() : new object[0];
        }
    }

    static class Fmt
    {
        public static string Size(double b)
        {
            if (b <= 0) return "";
            string[] u = { "B", "KB", "MB", "GB", "TB" };
            int i = 0;
            while (b >= 1024 && i < u.Length - 1) { b /= 1024; i++; }
            return (i == 0 ? b.ToString("0", CultureInfo.InvariantCulture) : b.ToString("0.0", CultureInfo.InvariantCulture)) + " " + u[i];
        }

        // Teks dari internet ditampilkan apa adanya (tanda & di menu tidak jadi pintasan)
        public static string Menu(string s)
        {
            return (s ?? "").Replace("&", "&&");
        }

        public static string Clip(string s, int n)
        {
            s = s ?? "";
            return s.Length <= n ? s : s.Substring(0, n - 1) + "…";
        }
    }

    // Tema terang / gelap
    class Theme
    {
        public Color Back, Panel, Text, Muted, Accent, Accent2, Line, Select, SelectText, Ok, Err, Bar, BarBack;
        public bool Dark;

        public static Theme Make(bool dark)
        {
            Theme t = new Theme();
            t.Dark = dark;
            if (dark)
            {
                t.Back = Color.FromArgb(24, 24, 32); t.Panel = Color.FromArgb(34, 34, 46); t.Text = Color.FromArgb(235, 235, 245);
                t.Muted = Color.FromArgb(160, 160, 180); t.Line = Color.FromArgb(55, 55, 72); t.Select = Color.FromArgb(70, 60, 120);
                t.SelectText = Color.White; t.BarBack = Color.FromArgb(50, 50, 66);
            }
            else
            {
                t.Back = Color.White; t.Panel = Color.FromArgb(246, 245, 252); t.Text = Color.FromArgb(25, 25, 35);
                t.Muted = Color.FromArgb(105, 105, 120); t.Line = Color.FromArgb(225, 222, 238); t.Select = Color.FromArgb(225, 216, 252);
                t.SelectText = Color.FromArgb(25, 25, 35); t.BarBack = Color.FromArgb(232, 232, 240);
            }
            t.Accent = Color.FromArgb(219, 39, 119); t.Accent2 = Color.FromArgb(124, 58, 237);
            t.Ok = Color.FromArgb(22, 163, 74); t.Err = Color.FromArgb(220, 38, 38); t.Bar = Color.FromArgb(34, 170, 80);
            return t;
        }

        public void Apply(Control root)
        {
            root.BackColor = Back;
            root.ForeColor = Text;
            foreach (Control c in root.Controls) ApplyTo(c);
        }

        void ApplyTo(Control c)
        {
            if (c is TextBox || c is ComboBox || c is NumericUpDown || c is ListBox || c is CheckedListBox)
            {
                c.BackColor = Dark ? Color.FromArgb(44, 44, 58) : Color.White;
                c.ForeColor = Text;
            }
            else if (c is Button)
            {
                Button b = (Button)c;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Line;
                if (b.Tag as string == "primary") { b.BackColor = Accent2; b.ForeColor = Color.White; }
                else { b.BackColor = Panel; b.ForeColor = Text; }
            }
            else if (c is ListView)
            {
                c.BackColor = Back; c.ForeColor = Text;
            }
            else if (c is ToolStrip || c is StatusStrip || c is MenuStrip)
            {
                c.BackColor = Panel; c.ForeColor = Text;
            }
            else if (c is System.Windows.Forms.Panel || c is GroupBox || c is TabPage || c is FlowLayoutPanel || c is TableLayoutPanel || c is SplitContainer)
            {
                c.BackColor = c.Tag as string == "panel" ? Panel : Back;
                c.ForeColor = Text;
            }
            else if (c is Label || c is CheckBox || c is RadioButton || c is PictureBox)
            {
                if (!(c is LinkLabel)) c.ForeColor = c.Tag as string == "muted" ? Muted : Text;
                c.BackColor = c.Tag as string == "panel" ? Panel : Color.Transparent;
            }
            foreach (Control k in c.Controls) ApplyTo(k);
        }
    }

    class ThemeColors : ProfessionalColorTable
    {
        readonly Theme t;
        public ThemeColors(Theme t) { this.t = t; UseSystemColors = false; }
        public override Color ToolStripGradientBegin { get { return t.Panel; } }
        public override Color ToolStripGradientMiddle { get { return t.Panel; } }
        public override Color ToolStripGradientEnd { get { return t.Panel; } }
        public override Color ToolStripBorder { get { return t.Line; } }
        public override Color MenuItemSelected { get { return t.Select; } }
        public override Color MenuItemBorder { get { return t.Accent2; } }
        public override Color ButtonSelectedHighlight { get { return t.Select; } }
        public override Color ButtonSelectedGradientBegin { get { return t.Select; } }
        public override Color ButtonSelectedGradientMiddle { get { return t.Select; } }
        public override Color ButtonSelectedGradientEnd { get { return t.Select; } }
        public override Color ButtonPressedGradientBegin { get { return t.Select; } }
        public override Color ButtonPressedGradientMiddle { get { return t.Select; } }
        public override Color ButtonPressedGradientEnd { get { return t.Select; } }
        public override Color ToolStripDropDownBackground { get { return t.Panel; } }
        public override Color ImageMarginGradientBegin { get { return t.Panel; } }
        public override Color ImageMarginGradientMiddle { get { return t.Panel; } }
        public override Color ImageMarginGradientEnd { get { return t.Panel; } }
        public override Color SeparatorDark { get { return t.Line; } }
        public override Color SeparatorLight { get { return t.Line; } }
        public override Color StatusStripGradientBegin { get { return t.Panel; } }
        public override Color StatusStripGradientEnd { get { return t.Panel; } }
    }

    // Ikon digambar sendiri (tidak bergantung pada font simbol/emoji yang tidak ada di Windows 7)
    static class Icons
    {
        public static Bitmap Make(string kind, Color c, int size)
        {
            Bitmap b = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float s = size / 16f;
                using (Pen p = new Pen(c, 1.8f * s))
                using (SolidBrush br = new SolidBrush(c))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    switch (kind)
                    {
                        case "add":
                            g.DrawLine(p, 8 * s, 3 * s, 8 * s, 13 * s); g.DrawLine(p, 3 * s, 8 * s, 13 * s, 8 * s); break;
                        case "play":
                            g.FillPolygon(br, new PointF[] { new PointF(4 * s, 3 * s), new PointF(13 * s, 8 * s), new PointF(4 * s, 13 * s) }); break;
                        case "pause":
                            g.FillRectangle(br, 4 * s, 3 * s, 3 * s, 10 * s); g.FillRectangle(br, 9 * s, 3 * s, 3 * s, 10 * s); break;
                        case "stop":
                            g.DrawLine(p, 4 * s, 4 * s, 12 * s, 12 * s); g.DrawLine(p, 12 * s, 4 * s, 4 * s, 12 * s); break;
                        case "retry":
                            g.DrawArc(p, 3 * s, 3 * s, 10 * s, 10 * s, 30, 280);
                            g.FillPolygon(br, new PointF[] { new PointF(10 * s, 1.5f * s), new PointF(14 * s, 4.5f * s), new PointF(9.5f * s, 6 * s) }); break;
                        case "folder":
                            g.FillPolygon(br, new PointF[] { new PointF(2 * s, 4 * s), new PointF(6 * s, 4 * s), new PointF(7.5f * s, 5.5f * s),
                                new PointF(14 * s, 5.5f * s), new PointF(14 * s, 13 * s), new PointF(2 * s, 13 * s) }); break;
                        case "search":
                            g.DrawEllipse(p, 2.5f * s, 2.5f * s, 7.5f * s, 7.5f * s); g.DrawLine(p, 9 * s, 9 * s, 13.5f * s, 13.5f * s); break;
                        case "gear":
                            g.DrawEllipse(p, 4.5f * s, 4.5f * s, 7 * s, 7 * s);
                            for (int i = 0; i < 8; i++)
                            {
                                double a = i * Math.PI / 4;
                                g.DrawLine(p, (float)(8 * s + Math.Cos(a) * 4.5 * s), (float)(8 * s + Math.Sin(a) * 4.5 * s),
                                    (float)(8 * s + Math.Cos(a) * 6.5 * s), (float)(8 * s + Math.Sin(a) * 6.5 * s));
                            }
                            break;
                        case "info":
                            g.DrawEllipse(p, 2 * s, 2 * s, 12 * s, 12 * s); g.DrawLine(p, 8 * s, 7 * s, 8 * s, 11.5f * s);
                            g.FillEllipse(br, 7 * s, 3.8f * s, 2 * s, 2 * s); break;
                        case "trash":
                            g.DrawLine(p, 3 * s, 4.5f * s, 13 * s, 4.5f * s); g.DrawLine(p, 6.5f * s, 2.5f * s, 9.5f * s, 2.5f * s);
                            g.DrawLines(p, new PointF[] { new PointF(4.5f * s, 5 * s), new PointF(5.5f * s, 13.5f * s), new PointF(10.5f * s, 13.5f * s), new PointF(11.5f * s, 5 * s) }); break;
                        case "ext":
                            g.DrawRectangle(p, 3 * s, 5 * s, 8 * s, 8 * s);
                            g.DrawEllipse(p, 5.5f * s, 1.8f * s, 3 * s, 3 * s);
                            g.DrawEllipse(p, 11 * s, 7.5f * s, 3 * s, 3 * s); break;
                        case "down":
                            g.DrawLine(p, 8 * s, 2 * s, 8 * s, 10 * s); g.DrawLine(p, 4.5f * s, 7 * s, 8 * s, 10.5f * s); g.DrawLine(p, 11.5f * s, 7 * s, 8 * s, 10.5f * s);
                            g.DrawLine(p, 3 * s, 13.5f * s, 13 * s, 13.5f * s); break;
                    }
                }
            }
            return b;
        }

        // Ikon aplikasi (dipakai bila app.ico tidak ada): kotak gradasi dengan panah unduh
        public static Icon App()
        {
            try
            {
                Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ic != null) return ic;
            }
            catch (Exception) { }
            Bitmap b = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(b))
            using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), Color.FromArgb(219, 39, 119), Color.FromArgb(124, 58, 237), 45f))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillRectangle(lg, 2, 2, 28, 28);
                using (Bitmap d = Make("down", Color.White, 22)) g.DrawImage(d, 5, 5);
            }
            return Icon.FromHandle(b.GetHicon());
        }
    }
}
