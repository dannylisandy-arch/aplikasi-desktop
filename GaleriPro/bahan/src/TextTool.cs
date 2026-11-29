using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GaleriPro
{
    class TextSpec
    {
        public string Text = "Teks";
        public string FontName = "Segoe UI";
        public float Size = 40;
        public bool Bold = true, Italic, Outline = true, Box;
        public Color Color = Color.White;
        public Color OutlineColor = Color.Black;
        public Color BoxColor = Color.FromArgb(170, 0, 0, 0);
        public PointF Pos;
    }

    static class TextRender
    {
        static Dictionary<string, FontFamily> families = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);

        static FontFamily Family(string name)
        {
            FontFamily f;
            if (families.TryGetValue(name, out f)) return f;
            try { f = new FontFamily(name); }
            catch
            {
                try { f = new FontFamily("Segoe UI"); } catch { f = FontFamily.GenericSansSerif; }
            }
            families[name] = f;
            return f;
        }

        static FontStyle Style(TextSpec t, FontFamily ff)
        {
            FontStyle st = FontStyle.Regular;
            if (t.Bold) st |= FontStyle.Bold;
            if (t.Italic) st |= FontStyle.Italic;
            if (ff.IsStyleAvailable(st)) return st;
            if (ff.IsStyleAvailable(FontStyle.Regular)) return FontStyle.Regular;
            if (ff.IsStyleAvailable(FontStyle.Bold)) return FontStyle.Bold;
            return st;
        }

        static GraphicsPath Path(TextSpec t)
        {
            GraphicsPath gp = new GraphicsPath();
            if (string.IsNullOrEmpty(t.Text)) return gp;
            FontFamily ff = Family(t.FontName);
            using (StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                gp.AddString(t.Text.Replace("\r\n", "\n"), ff, (int)Style(t, ff), Math.Max(4f, t.Size), t.Pos, sf);
            }
            return gp;
        }

        public static RectangleF Bounds(TextSpec t)
        {
            using (GraphicsPath gp = Path(t))
            {
                RectangleF b = gp.GetBounds();
                float pad = t.Box ? t.Size * 0.25f : (t.Outline ? t.Size * 0.08f : 2);
                b.Inflate(pad, pad);
                return b;
            }
        }

        // menggambar di koordinat gambar (transform zoom diatur pemanggil)
        public static void Draw(Graphics g, TextSpec t)
        {
            using (GraphicsPath gp = Path(t))
            {
                if (gp.PointCount == 0) return;
                SmoothingMode oldS = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (t.Box)
                {
                    RectangleF b = gp.GetBounds();
                    float pad = t.Size * 0.25f;
                    b.Inflate(pad, pad);
                    using (GraphicsPath rr = Rounded(b, t.Size * 0.2f))
                    using (SolidBrush bb = new SolidBrush(t.BoxColor))
                        g.FillPath(bb, rr);
                }
                if (t.Outline)
                {
                    using (Pen op = new Pen(t.OutlineColor, Math.Max(1.5f, t.Size * 0.12f)))
                    {
                        op.LineJoin = LineJoin.Round;
                        g.DrawPath(op, gp);
                    }
                }
                using (SolidBrush fb = new SolidBrush(t.Color)) g.FillPath(fb, gp);
                g.SmoothingMode = oldS;
            }
        }

        static GraphicsPath Rounded(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Max(1f, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // Jendela pengaturan teks (non-modal: teks bisa digeser di foto selama jendela ini terbuka)
    class TextDialog : DarkDialog
    {
        TextSpec spec;
        TextBox txt;
        ComboBox cboFont;
        NumericUpDown numSize;
        CheckBox chkBold, chkItalic, chkOutline, chkBox;
        Panel swText, swOutline, swBox;
        bool loading;
        public bool Applied;
        public MethodInvoker Changed;

        public TextDialog(TextSpec spec) : base("Tambah Teks", 400, 372)
        {
            this.spec = spec;
            loading = true;
            L("Teks (Enter = baris baru, Ctrl+Enter = terapkan):", 12, 10, 376);
            txt = new TextBox();
            txt.Multiline = true; txt.AcceptsReturn = true; txt.ScrollBars = ScrollBars.Vertical;
            txt.Location = new Point(12, 32); txt.Size = new Size(376, 66);
            txt.Text = spec.Text; txt.MaxLength = 2000;
            txt.TextChanged += delegate { Push(); };
            txt.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && e.Control) { e.SuppressKeyPress = true; Applied = true; Close(); }
                else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; Close(); }
            };
            Controls.Add(txt);

            L("Font", 12, 112, 60);
            cboFont = new ComboBox();
            cboFont.DropDownStyle = ComboBoxStyle.DropDownList;
            cboFont.Location = new Point(72, 108); cboFont.Width = 196;
            cboFont.MaxDropDownItems = 20;
            List<string> names = new List<string>();
            foreach (FontFamily f in FontFamily.Families) names.Add(f.Name);
            cboFont.Items.AddRange(names.ToArray());
            int fi = names.IndexOf(spec.FontName);
            if (fi < 0) fi = names.IndexOf("Arial");
            cboFont.SelectedIndex = fi >= 0 ? fi : (names.Count > 0 ? 0 : -1);
            cboFont.SelectedIndexChanged += delegate { Push(); };
            Controls.Add(cboFont);
            L("Ukuran", 280, 112, 50);
            numSize = Num(6, 3000, (int)spec.Size, 330, 108, 58);
            numSize.ValueChanged += delegate { Push(); };
            Controls.Add(numSize);

            chkBold = Chk("Tebal", 12, 146, spec.Bold);
            chkItalic = Chk("Miring", 100, 146, spec.Italic);
            chkOutline = Chk("Garis tepi", 190, 146, spec.Outline);
            chkBox = Chk("Kotak latar", 290, 146, spec.Box);

            L("Warna teks", 12, 186, 90);
            swText = Swatch(104, 182, spec.Color, delegate(Color c) { spec.Color = c; });
            int x = 140;
            foreach (Color c in new Color[] { Color.White, Color.Black, Color.FromArgb(230, 40, 40), Color.FromArgb(255, 210, 0),
                                               Color.FromArgb(40, 180, 70), Color.FromArgb(30, 120, 240), Color.FromArgb(255, 120, 0), Color.FromArgb(200, 60, 200) })
            {
                Color cc = c;
                Panel q = new Panel();
                q.Location = new Point(x, 184); q.Size = new Size(22, 22); q.BackColor = c; q.Cursor = Cursors.Hand;
                q.BorderStyle = BorderStyle.FixedSingle;
                q.Click += delegate { spec.Color = cc; swText.BackColor = cc; Changed2(); };
                Controls.Add(q);
                x += 28;
            }
            L("Warna garis", 12, 224, 90);
            swOutline = Swatch(104, 220, spec.OutlineColor, delegate(Color c) { spec.OutlineColor = c; });
            L("Warna kotak", 160, 224, 90);
            swBox = Swatch(252, 220, Color.FromArgb(255, spec.BoxColor), delegate(Color c) { spec.BoxColor = Color.FromArgb(spec.BoxColor.A, c); });

            Label hint = L("Seret teks di foto untuk memindahkannya. Ukuran dalam piksel foto.", 12, 262, 376);
            hint.ForeColor = Theme.Dim;
            hint.Height = 36;

            Button ok = Btn("Terapkan", 212, 318, 84, DialogResult.None);
            ok.Click += delegate { Applied = true; Close(); };
            Button cancel = Btn("Batal", 304, 318, 84, DialogResult.None);
            cancel.Click += delegate { Close(); };
            VersionFooter(350);
            Finish();
            loading = false;
            Shown += delegate { txt.Focus(); txt.SelectAll(); };
        }

        delegate void ColorSetter(Color c);

        CheckBox Chk(string text, int x, int y, bool val)
        {
            CheckBox c = new CheckBox();
            c.Text = text; c.Location = new Point(x, y); c.Width = 96; c.Checked = val;
            c.CheckedChanged += delegate { Push(); };
            Controls.Add(c);
            return c;
        }

        Panel Swatch(int x, int y, Color c, ColorSetter set)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y); p.Size = new Size(30, 26); p.BackColor = c;
            p.BorderStyle = BorderStyle.FixedSingle; p.Cursor = Cursors.Hand;
            p.Click += delegate
            {
                using (ColorDialog d = new ColorDialog())
                {
                    d.Color = p.BackColor; d.FullOpen = true;
                    if (d.ShowDialog(this) == DialogResult.OK) { p.BackColor = d.Color; set(d.Color); Changed2(); }
                }
            };
            Controls.Add(p);
            return p;
        }

        void Push()
        {
            if (loading) return;
            spec.Text = txt.Text;
            if (cboFont.SelectedItem != null) spec.FontName = cboFont.SelectedItem.ToString();
            spec.Size = (float)numSize.Value;
            spec.Bold = chkBold.Checked; spec.Italic = chkItalic.Checked;
            spec.Outline = chkOutline.Checked; spec.Box = chkBox.Checked;
            Changed2();
        }

        void Changed2()
        {
            if (Changed != null) Changed();
        }
    }
}
