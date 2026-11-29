using System;
using System.Drawing;
using System.Windows.Forms;

namespace MediaPro
{
    internal static class DarkForm
    {
        public static void Apply(Form f, string title, int w, int h)
        {
            f.Text = title;
            f.BackColor = Theme.Panel;
            f.ForeColor = Theme.Text;
            f.Font = Theme.UiFont;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.ShowInTaskbar = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.ClientSize = new Size(w, h);
            try { f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        }

        public static Label MakeLabel(string text, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = Theme.Text;
            l.BackColor = Color.Transparent;
            l.SetBounds(x, y, w, 20);
            return l;
        }

        public static TextBox MakeBox(int x, int y, int w)
        {
            TextBox t = new TextBox();
            t.BackColor = Theme.Panel2;
            t.ForeColor = Theme.Text;
            t.BorderStyle = BorderStyle.FixedSingle;
            t.SetBounds(x, y, w, 24);
            return t;
        }
    }

    internal sealed class InputDialog : Form
    {
        private readonly TextBox box;
        public string Value { get { return box.Text.Trim(); } }

        public InputDialog(string title, string prompt, string initial)
        {
            DarkForm.Apply(this, title, 460, 128);
            Controls.Add(DarkForm.MakeLabel(prompt, 14, 14, 430));
            box = DarkForm.MakeBox(14, 40, 430);
            box.Text = initial ?? "";
            Controls.Add(box);
            FlatTextButton ok = new FlatTextButton("OK");
            ok.SetBounds(262, 84, 88, 28);
            ok.DialogResult = DialogResult.OK;
            ok.BackColor = Theme.AccentDark;
            FlatTextButton cancel = new FlatTextButton("Batal");
            cancel.SetBounds(356, 84, 88, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
            Shown += delegate { box.Focus(); box.SelectAll(); };
        }
    }

    internal sealed class TextDialog : Form
    {
        public TextDialog(string title, string text)
        {
            DarkForm.Apply(this, title, 600, 460);
            TextBox t = new TextBox();
            t.Multiline = true;
            t.ReadOnly = true;
            t.ScrollBars = ScrollBars.Vertical;
            t.BackColor = Theme.Back;
            t.ForeColor = Theme.Text;
            t.BorderStyle = BorderStyle.FixedSingle;
            t.Font = new Font("Consolas", 9.5f);
            t.Text = text;
            t.SetBounds(12, 12, 576, 398);
            t.SelectionStart = 0;
            Controls.Add(t);
            FlatTextButton ok = new FlatTextButton("Tutup");
            ok.SetBounds(500, 420, 88, 28);
            ok.DialogResult = DialogResult.OK;
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = ok;
        }
    }

    internal sealed class AboutDialog : Form
    {
        public AboutDialog(string vlcVersion)
        {
            DarkForm.Apply(this, "Tentang " + AppInfo.Name, 420, 250);
            Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                using (Font big = new Font("Segoe UI", 18f, FontStyle.Bold))
                using (SolidBrush w = new SolidBrush(Theme.Text))
                using (SolidBrush dim = new SolidBrush(Theme.TextDim))
                using (SolidBrush acc = new SolidBrush(Theme.Accent))
                {
                    g.FillEllipse(acc, 20, 22, 46, 46);
                    using (SolidBrush dark = new SolidBrush(Color.FromArgb(25, 25, 25)))
                        g.FillPolygon(dark, new PointF[] { new PointF(37, 33), new PointF(37, 57), new PointF(56, 45) });
                    g.DrawString(AppInfo.Name, big, w, 76, 22);
                    MainForm.DrawBadge(g, "v" + AppInfo.Version, 80, 60);
                    g.DrawString("Media player untuk Windows 7, 8, 8.1, 10 dan 11", Theme.UiFont, dim, 22, 96);
                    g.DrawString("Mesin putar: libVLC " + (string.IsNullOrEmpty(vlcVersion) ? "(belum terpasang)" : vlcVersion), Theme.UiFont, dim, 22, 118);
                    g.DrawString("Hak cipta libVLC: VideoLAN (LGPL 2.1).", Theme.UiFont, dim, 22, 140);
                    g.DrawString(AppInfo.Credit, Theme.UiBold, acc, 22, 172);
                }
            };
            FlatTextButton ok = new FlatTextButton("Tutup");
            ok.SetBounds(318, 210, 88, 28);
            ok.DialogResult = DialogResult.OK;
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = ok;
        }
    }

    internal sealed class AdjustDialog : Form
    {
        public delegate void AdjustChanged(bool enable, float contrast, float brightness, float hue, float saturation, float gamma);
        private readonly TrackBar tContrast, tBright, tHue, tSat, tGamma;
        private readonly CheckBox chk;
        private readonly AdjustChanged changed;

        // Nilai disimpan sebagai int x100 (hue dalam derajat).
        public static int Contrast = 100, Brightness = 100, Hue = 0, Saturation = 100, Gamma = 100;
        public static bool Enabled;

        public AdjustDialog(AdjustChanged onChanged)
        {
            changed = onChanged;
            DarkForm.Apply(this, "Penyesuaian Warna Video", 420, 330);
            chk = new CheckBox();
            chk.Text = "Aktifkan penyesuaian warna";
            chk.ForeColor = Theme.Text;
            chk.Checked = Enabled;
            chk.SetBounds(16, 12, 300, 22);
            chk.CheckedChanged += delegate { Push(); };
            Controls.Add(chk);
            int y = 44;
            tBright = Add("Kecerahan", 0, 200, Brightness, ref y);
            tContrast = Add("Kontras", 0, 200, Contrast, ref y);
            tSat = Add("Saturasi", 0, 300, Saturation, ref y);
            tHue = Add("Hue (derajat)", -180, 180, Hue, ref y);
            tGamma = Add("Gamma", 10, 300, Gamma, ref y);
            FlatTextButton reset = new FlatTextButton("Reset");
            reset.SetBounds(16, 290, 88, 28);
            reset.Click += delegate
            {
                tBright.Value = 100; tContrast.Value = 100; tSat.Value = 100; tHue.Value = 0; tGamma.Value = 100;
                Push();
            };
            FlatTextButton ok = new FlatTextButton("Tutup");
            ok.SetBounds(316, 290, 88, 28);
            ok.DialogResult = DialogResult.OK;
            Controls.Add(reset);
            Controls.Add(ok);
            CancelButton = ok;
        }

        private TrackBar Add(string label, int min, int max, int val, ref int y)
        {
            Controls.Add(DarkForm.MakeLabel(label, 16, y + 6, 110));
            TrackBar t = new TrackBar();
            t.Minimum = min;
            t.Maximum = max;
            t.Value = Math.Max(min, Math.Min(max, val));
            t.TickStyle = TickStyle.None;
            t.BackColor = Theme.Panel;
            t.SetBounds(126, y, 280, 30);
            t.Scroll += delegate { if (!chk.Checked) chk.Checked = true; else Push(); };
            Controls.Add(t);
            y += 46;
            return t;
        }

        private void Push()
        {
            Enabled = chk.Checked;
            Brightness = tBright.Value; Contrast = tContrast.Value; Saturation = tSat.Value; Hue = tHue.Value; Gamma = tGamma.Value;
            if (changed != null)
                changed(Enabled, Contrast / 100f, Brightness / 100f, Hue, Saturation / 100f, Gamma / 100f);
        }
    }
}
