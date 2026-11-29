using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ArsipPro
{
    public static class Theme
    {
        public static bool Dark { get { return Settings.DarkTheme; } }

        public static Color Back { get { return Dark ? Color.FromArgb(30, 32, 36) : Color.FromArgb(246, 247, 250); } }
        public static Color Panel { get { return Dark ? Color.FromArgb(40, 43, 48) : Color.White; } }
        public static Color Fore { get { return Dark ? Color.FromArgb(232, 234, 237) : Color.FromArgb(28, 30, 34); } }
        public static Color Muted { get { return Dark ? Color.FromArgb(160, 165, 172) : Color.FromArgb(105, 110, 120); } }
        public static Color Accent { get { return Color.FromArgb(37, 99, 235); } }
        public static Color AccentSoft { get { return Dark ? Color.FromArgb(45, 62, 100) : Color.FromArgb(219, 231, 254); } }
        public static Color Border { get { return Dark ? Color.FromArgb(62, 66, 74) : Color.FromArgb(214, 218, 225); } }
        public static Color InputBack { get { return Dark ? Color.FromArgb(50, 54, 60) : Color.White; } }

        public static void Apply(Control root)
        {
            ApplyOne(root);
            foreach (Control c in root.Controls) Apply(c);
        }

        static void ApplyOne(Control c)
        {
            if (c is Form) { c.BackColor = Back; c.ForeColor = Fore; return; }
            if (c.Tag is string && ((string)c.Tag) == "accent")
            {
                c.BackColor = Accent; c.ForeColor = Color.White;
                Button ab = c as Button;
                if (ab != null) { ab.FlatStyle = FlatStyle.Flat; ab.FlatAppearance.BorderColor = Accent; }
                return;
            }
            if (c.Tag is string && ((string)c.Tag) == "muted") { c.ForeColor = Muted; return; }
            if (c.Tag is string && ((string)c.Tag) == "badge") { c.BackColor = Accent; c.ForeColor = Color.White; return; }
            if (c is TextBox || c is ComboBox || c is NumericUpDown || c is ListBox)
            {
                c.BackColor = InputBack; c.ForeColor = Fore; return;
            }
            if (c is ListView || c is TreeView)
            {
                c.BackColor = Panel; c.ForeColor = Fore; return;
            }
            if (c is Button)
            {
                Button b = (Button)c;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Border;
                b.BackColor = Panel; b.ForeColor = Fore;
                return;
            }
            if (c is ToolStrip)
            {
                ToolStrip ts = (ToolStrip)c;
                ts.Renderer = new ToolStripProfessionalRenderer(new ArsipColorTable());
                ts.BackColor = Panel; ts.ForeColor = Fore;
                foreach (ToolStripItem it in ts.Items) StyleItem(it);
                return;
            }
            if (c is System.Windows.Forms.Panel && c.Tag is string && ((string)c.Tag) == "card") { c.BackColor = Panel; c.ForeColor = Fore; return; }
            if (c is SplitContainer) { c.BackColor = Border; return; }
            c.BackColor = c.Parent != null ? c.Parent.BackColor : Back;
            c.ForeColor = Fore;
        }

        static void StyleItem(ToolStripItem it)
        {
            it.ForeColor = Fore;
            ToolStripDropDownItem dd = it as ToolStripDropDownItem;
            if (dd != null)
            {
                dd.DropDown.BackColor = Panel;
                dd.DropDown.ForeColor = Fore;
                foreach (ToolStripItem sub in dd.DropDownItems) StyleItem(sub);
            }
            ToolStripTextBox tb = it as ToolStripTextBox;
            if (tb != null) { tb.BackColor = InputBack; tb.ForeColor = Fore; }
        }

        public static void StyleContextMenu(ContextMenuStrip cm)
        {
            cm.Renderer = new ToolStripProfessionalRenderer(new ArsipColorTable());
            cm.BackColor = Panel; cm.ForeColor = Fore;
            foreach (ToolStripItem it in cm.Items) StyleItem(it);
        }
    }

    public class ArsipColorTable : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Theme.AccentSoft; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color MenuItemPressedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color MenuItemPressedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color MenuItemBorder { get { return Theme.Accent; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color ToolStripDropDownBackground { get { return Theme.Panel; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Panel; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Panel; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Panel; } }
        public override Color MenuStripGradientBegin { get { return Theme.Panel; } }
        public override Color MenuStripGradientEnd { get { return Theme.Panel; } }
        public override Color ToolStripGradientBegin { get { return Theme.Panel; } }
        public override Color ToolStripGradientMiddle { get { return Theme.Panel; } }
        public override Color ToolStripGradientEnd { get { return Theme.Panel; } }
        public override Color ToolStripBorder { get { return Theme.Border; } }
        public override Color ButtonSelectedHighlight { get { return Theme.AccentSoft; } }
        public override Color ButtonSelectedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color ButtonSelectedGradientMiddle { get { return Theme.AccentSoft; } }
        public override Color ButtonSelectedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color ButtonPressedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color ButtonPressedGradientMiddle { get { return Theme.AccentSoft; } }
        public override Color ButtonPressedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color ButtonSelectedBorder { get { return Theme.Accent; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Panel; } }
        public override Color StatusStripGradientBegin { get { return Theme.Panel; } }
        public override Color StatusStripGradientEnd { get { return Theme.Panel; } }
    }

    // Ikon toolbar digambar sendiri dengan GDI+ (tidak bergantung font simbol/emoji)
    public static class Icons
    {
        public static Bitmap Make(string kind, int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                float s = size / 24f;
                g.ScaleTransform(s, s);
                Color blue = Color.FromArgb(37, 99, 235);
                Color green = Color.FromArgb(22, 163, 74);
                Color red = Color.FromArgb(220, 38, 38);
                Color amber = Color.FromArgb(217, 119, 6);
                Color gray = Color.FromArgb(100, 116, 139);
                Color purple = Color.FromArgb(124, 58, 237);
                switch (kind)
                {
                    case "box": Box(g, amber); break;
                    case "open": Folder(g, amber); break;
                    case "new": Box(g, amber); Badge(g, green, "+"); break;
                    case "add": Box(g, blue); Badge(g, green, "+"); break;
                    case "extract": Box(g, blue); ArrowUp(g, green); break;
                    case "extracthere": Folder(g, amber); ArrowDown(g, green); break;
                    case "test": Box(g, gray); Check(g, green); break;
                    case "delete": Cross(g, red); break;
                    case "view": Eye(g, purple); break;
                    case "info": Circle(g, blue, "i"); break;
                    case "up": ArrowUpBig(g, gray); break;
                    case "convert": Convert(g, purple); break;
                    case "lock": Lock(g, amber); break;
                    case "hash": Circle(g, gray, "#"); break;
                    case "rename": Pencil(g, blue); break;
                    case "sfx": Box(g, purple); Badge(g, blue, "e"); break;
                    case "refresh": Refresh(g, blue); break;
                    case "help": Circle(g, green, "?"); break;
                }
            }
            return bmp;
        }

        static void Box(Graphics g, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (SolidBrush d = new SolidBrush(ControlPaint.Dark(c, 0.1f)))
            using (Pen p = new Pen(Color.FromArgb(120, 0, 0, 0), 1f))
            {
                g.FillRectangle(b, 3, 7, 18, 14);
                g.FillRectangle(d, 2, 4, 20, 5);
                g.DrawRectangle(p, 3, 7, 18, 14);
                g.DrawRectangle(p, 2, 4, 20, 5);
                using (SolidBrush z = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                {
                    for (int y = 4; y < 20; y += 3) g.FillRectangle(z, 11, y, 2, 2);
                }
            }
        }

        static void Folder(Graphics g, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (SolidBrush l = new SolidBrush(ControlPaint.Light(c, 0.4f)))
            {
                g.FillRectangle(b, 2, 5, 8, 4);
                g.FillRectangle(b, 2, 7, 20, 13);
                g.FillRectangle(l, 3, 10, 18, 9);
            }
        }

        static void Badge(Graphics g, Color c, string t)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, 12, 12, 12, 12);
            DrawText(g, t, 12, 12, 12, Color.White, 8f);
        }

        static void ArrowUp(Graphics g, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillPolygon(b, new PointF[] { new PointF(18, 10), new PointF(24, 17), new PointF(20, 17), new PointF(20, 23), new PointF(16, 23), new PointF(16, 17), new PointF(12, 17) });
            }
        }

        static void ArrowDown(Graphics g, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillPolygon(b, new PointF[] { new PointF(16, 9), new PointF(20, 9), new PointF(20, 15), new PointF(24, 15), new PointF(18, 23), new PointF(12, 15), new PointF(16, 15) });
            }
        }

        static void ArrowUpBig(Graphics g, Color c)
        {
            using (Pen p = new Pen(c, 3f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                g.DrawLine(p, 12, 20, 12, 5);
                g.DrawLine(p, 12, 5, 6, 11);
                g.DrawLine(p, 12, 5, 18, 11);
            }
        }

        static void Check(Graphics g, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, 11, 11, 13, 13);
            using (Pen p = new Pen(Color.White, 2f))
            {
                g.DrawLines(p, new PointF[] { new PointF(14, 17.5f), new PointF(16.5f, 20), new PointF(21, 14.5f) });
            }
        }

        static void Cross(Graphics g, Color c)
        {
            using (Pen p = new Pen(c, 3.5f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                g.DrawLine(p, 5, 5, 19, 19);
                g.DrawLine(p, 19, 5, 5, 19);
            }
        }

        static void Eye(Graphics g, Color c)
        {
            using (Pen p = new Pen(c, 2f))
            {
                GraphicsPath gp = new GraphicsPath();
                gp.AddBezier(2, 12, 7, 4, 17, 4, 22, 12);
                gp.AddBezier(22, 12, 17, 20, 7, 20, 2, 12);
                g.DrawPath(p, gp);
                gp.Dispose();
            }
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, 8.5f, 8.5f, 7, 7);
        }

        static void Circle(Graphics g, Color c, string t)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, 2, 2, 20, 20);
            DrawText(g, t, 2, 2, 20, Color.White, 11f);
        }

        static void Convert(Graphics g, Color c)
        {
            using (Pen p = new Pen(c, 2.5f))
            {
                p.EndCap = LineCap.ArrowAnchor;
                g.DrawArc(p, 4, 4, 16, 16, 200, 140);
                g.DrawArc(p, 4, 4, 16, 16, 20, 140);
            }
        }

        static void Lock(Graphics g, Color c)
        {
            using (Pen p = new Pen(Color.FromArgb(100, 116, 139), 2.5f)) g.DrawArc(p, 7, 3, 10, 12, 180, 180);
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, 5, 10, 14, 11);
        }

        static void Pencil(Graphics g, Color c)
        {
            using (Pen p = new Pen(c, 4f))
            {
                p.EndCap = LineCap.Triangle;
                g.DrawLine(p, 19, 5, 7, 17);
            }
            using (Pen p2 = new Pen(Color.FromArgb(100, 116, 139), 1.5f)) g.DrawLine(p2, 3, 21, 21, 21);
        }

        static void Refresh(Graphics g, Color c)
        {
            using (Pen p = new Pen(c, 2.5f))
            {
                p.EndCap = LineCap.ArrowAnchor;
                g.DrawArc(p, 4, 4, 16, 16, 30, 300);
            }
        }

        static void DrawText(Graphics g, string t, float x, float y, float w, Color c, float size)
        {
            using (Font f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Point))
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(t, f, b, new RectangleF(x, y, w, w), sf);
            }
        }
    }

    // Ikon file bawaan Windows berdasarkan ekstensi (tidak menyentuh disk)
    public static class ShellIcons
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SHGetFileInfo(string pszPath, uint attr, ref SHFILEINFO psfi, uint cb, uint flags);

        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr h);

        const uint SHGFI_ICON = 0x100, SHGFI_SMALLICON = 0x1, SHGFI_USEFILEATTRIBUTES = 0x10, SHGFI_TYPENAME = 0x400;
        const uint FILE_ATTRIBUTE_DIRECTORY = 0x10, FILE_ATTRIBUTE_NORMAL = 0x80;

        static Dictionary<string, string> typeNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static string KeyFor(string name, bool isDir)
        {
            if (isDir) return "<dir>";
            string ext = System.IO.Path.GetExtension(name);
            if (string.IsNullOrEmpty(ext)) return "<none>";
            return ext.ToLowerInvariant();
        }

        public static void Ensure(ImageList il, string key)
        {
            if (il.Images.ContainsKey(key)) return;
            Icon ic = Get(key == "<dir>" ? "folder" : (key == "<none>" ? "file" : "file" + key), key == "<dir>");
            if (ic != null) { il.Images.Add(key, ic); ic.Dispose(); }
            else il.Images.Add(key, Icons.Make(key == "<dir>" ? "open" : "box", 16));
        }

        static Icon Get(string fakeName, bool dir)
        {
            try
            {
                SHFILEINFO fi = new SHFILEINFO();
                IntPtr r = SHGetFileInfo(fakeName, dir ? FILE_ATTRIBUTE_DIRECTORY : FILE_ATTRIBUTE_NORMAL, ref fi,
                    (uint)Marshal.SizeOf(fi), SHGFI_ICON | SHGFI_SMALLICON | SHGFI_USEFILEATTRIBUTES);
                if (r == IntPtr.Zero || fi.hIcon == IntPtr.Zero) return null;
                Icon ic = (Icon)Icon.FromHandle(fi.hIcon).Clone();
                DestroyIcon(fi.hIcon);
                return ic;
            }
            catch { return null; }
        }

        public static string TypeName(string name, bool isDir)
        {
            string key = KeyFor(name, isDir);
            string t;
            if (typeNames.TryGetValue(key, out t)) return t;
            t = isDir ? "Folder" : "File";
            try
            {
                SHFILEINFO fi = new SHFILEINFO();
                string fake = isDir ? "folder" : (key == "<none>" ? "file" : "file" + key);
                SHGetFileInfo(fake, isDir ? FILE_ATTRIBUTE_DIRECTORY : FILE_ATTRIBUTE_NORMAL, ref fi,
                    (uint)Marshal.SizeOf(fi), SHGFI_TYPENAME | SHGFI_USEFILEATTRIBUTES);
                if (!string.IsNullOrEmpty(fi.szTypeName)) t = fi.szTypeName;
            }
            catch { }
            typeNames[key] = t;
            return t;
        }
    }
}
