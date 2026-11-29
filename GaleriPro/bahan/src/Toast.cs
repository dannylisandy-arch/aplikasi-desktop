using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GaleriPro
{
    // Notifikasi kecil di pojok kanan bawah jendela: "Tersimpan" + lokasi file + tombol Buka folder.
    // Hilang sendiri setelah beberapa detik, tidak mencuri fokus keyboard.
    class SaveToast : Form
    {
        static SaveToast current;
        string file;
        Timer timer;

        public static void ShowFor(Form owner, string title, string file)
        {
            try
            {
                if (owner == null || owner.IsDisposed || string.IsNullOrEmpty(file)) return;
                if (current != null && !current.IsDisposed) current.Close();
                current = new SaveToast(owner, title, file);
                current.Show(owner);
            }
            catch { }
        }

        // tanpa pemilik: tetap tampil di pojok kanan bawah layar walau jendela editor sudah ditutup
        public static void ShowOnScreen(Form near, string title, string file)
        {
            try
            {
                if (string.IsNullOrEmpty(file)) return;
                if (current != null && !current.IsDisposed) current.Close();
                current = new SaveToast(null, title, file);
                Rectangle wa = near != null && !near.IsDisposed ? Screen.FromControl(near).WorkingArea : Screen.PrimaryScreen.WorkingArea;
                current.Location = new Point(wa.Right - current.Width - 16, wa.Bottom - current.Height - 16);
                current.TopMost = true;
                current.Show();
            }
            catch { }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        SaveToast(Form owner, string title, string file)
        {
            this.file = file;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Panel2;
            ForeColor = Theme.Text;
            Font = owner != null ? owner.Font : new Font("Segoe UI", 9f);
            Size = new Size(460, 104);
            Padding = new Padding(1);

            if (owner != null)
            {
                Rectangle ob = owner.WindowState == FormWindowState.Minimized ? Screen.FromControl(owner).WorkingArea : owner.Bounds;
                Location = new Point(Math.Max(ob.Left, ob.Right - Width - 24), Math.Max(ob.Top, ob.Bottom - Height - 70));
            }

            Label t = new Label();
            t.Text = "✔  " + title;
            t.Font = new Font(Font.FontFamily, Font.Size + 1.5f, FontStyle.Bold);
            t.ForeColor = Color.FromArgb(90, 210, 120);
            t.Location = new Point(14, 10); t.Size = new Size(430, 22);
            t.UseMnemonic = false;
            Controls.Add(t);

            Label n = new Label();
            n.Text = Path.GetFileName(file);
            n.Location = new Point(14, 34); n.Size = new Size(430, 18);
            n.AutoEllipsis = true; n.UseMnemonic = false;
            Controls.Add(n);

            Label d = new Label();
            d.Text = "di folder: " + Path.GetDirectoryName(file);
            d.ForeColor = Theme.Dim;
            d.Location = new Point(14, 52); d.Size = new Size(430, 18);
            d.AutoEllipsis = true; d.UseMnemonic = false;
            Controls.Add(d);

            Button open = new Button();
            open.Text = "Buka folder";
            open.Location = new Point(250, 72); open.Size = new Size(110, 26);
            open.FlatStyle = FlatStyle.Flat; open.BackColor = Theme.Accent; open.ForeColor = Color.White;
            open.FlatAppearance.BorderSize = 0;
            open.Click += delegate { OpenFolder(); Close(); };
            Controls.Add(open);

            Button close = new Button();
            close.Text = "Tutup";
            close.Location = new Point(366, 72); close.Size = new Size(80, 26);
            close.FlatStyle = FlatStyle.Flat; close.BackColor = Theme.Panel; close.ForeColor = Theme.Text;
            close.FlatAppearance.BorderColor = Theme.Dim;
            close.Click += delegate { Close(); };
            Controls.Add(close);

            timer = new Timer();
            timer.Interval = 7000;
            timer.Tick += delegate { timer.Stop(); if (!Bounds.Contains(Cursor.Position)) Close(); else timer.Start(); };
            timer.Start();

            Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.Accent)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            };
            FormClosed += delegate { timer.Stop(); timer.Dispose(); if (current == this) current = null; };
        }

        void OpenFolder()
        {
            try
            {
                if (File.Exists(file)) Process.Start("explorer.exe", "/select,\"" + file + "\"");
                else
                {
                    string dir = Path.GetDirectoryName(file);
                    if (Directory.Exists(dir)) Process.Start("explorer.exe", "\"" + dir + "\"");
                }
            }
            catch { }
        }
    }
}
