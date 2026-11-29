using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ArsipPro
{
    public static class Ui
    {
        public static Label Lbl(Control parent, string text, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = text; l.SetBounds(x, y, w, 20); l.UseMnemonic = false;
            parent.Controls.Add(l);
            return l;
        }

        public static TextBox Txt(Control parent, string text, int x, int y, int w)
        {
            TextBox t = new TextBox();
            t.Text = text; t.SetBounds(x, y, w, 24);
            parent.Controls.Add(t);
            return t;
        }

        public static Button Btn(Control parent, string text, int x, int y, int w)
        {
            Button b = new Button();
            b.Text = text; b.SetBounds(x, y, w, 30);
            parent.Controls.Add(b);
            return b;
        }

        public static CheckBox Chk(Control parent, string text, int x, int y, int w, bool val)
        {
            CheckBox c = new CheckBox();
            c.Text = text; c.SetBounds(x, y, w, 22); c.Checked = val; c.UseMnemonic = false;
            parent.Controls.Add(c);
            return c;
        }

        public static ComboBox Cmb(Control parent, int x, int y, int w, string[] items, int sel)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.SetBounds(x, y, w, 24);
            c.Items.AddRange(items);
            if (sel >= 0 && sel < items.Length) c.SelectedIndex = sel;
            parent.Controls.Add(c);
            return c;
        }

        public static void SetupDialog(Form f, string title, int w, int h)
        {
            f.Text = title;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.ClientSize = new Size(w, h);
            f.Font = new Font("Segoe UI", 9f);
            f.ShowInTaskbar = false;
        }

        public static void OkCancel(Form f, int y, string okText)
        {
            int w = f.ClientSize.Width;
            Button ok = Btn(f, okText, w - 232, y, 106);
            ok.DialogResult = DialogResult.OK; ok.Tag = "accent";
            Button cancel = Btn(f, "Batal", w - 118, y, 100);
            cancel.DialogResult = DialogResult.Cancel;
            f.AcceptButton = ok; f.CancelButton = cancel;
        }

        public static string Esc(string s)
        {
            return (s ?? "").Replace("&", "&&");
        }
    }

    // Kotak password dengan tombol lihat/sembunyi
    public class PasswordBox : Panel
    {
        public TextBox Box;
        Button eye;

        public PasswordBox()
        {
            Height = 26;
            Box = new TextBox();
            Box.UseSystemPasswordChar = true;
            eye = new Button();
            eye.Image = Icons.Make("view", 16);
            eye.Width = 30;
            eye.TabStop = false;
            ToolTip tt = new ToolTip();
            tt.SetToolTip(eye, "Lihat / sembunyikan password");
            eye.Click += delegate
            {
                Box.UseSystemPasswordChar = !Box.UseSystemPasswordChar;
                Box.Focus();
                Box.SelectionStart = Box.Text.Length;
            };
            Controls.Add(Box); Controls.Add(eye);
            Resize += delegate { Layout2(); };
            Layout2();
        }

        void Layout2()
        {
            Box.SetBounds(0, 1, Math.Max(20, Width - 34), 24);
            eye.SetBounds(Width - 31, 0, 30, 25);
        }

        public override string Text
        {
            get { return Box.Text; }
            set { Box.Text = value; }
        }

        public static PasswordBox Add(Control parent, int x, int y, int w)
        {
            PasswordBox p = new PasswordBox();
            p.SetBounds(x, y, w, 26);
            parent.Controls.Add(p);
            return p;
        }
    }

    public class InputDialog : Form
    {
        TextBox tb;
        public string Value { get { return tb.Text; } }

        public InputDialog(string title, string prompt, string value)
        {
            Ui.SetupDialog(this, title, 420, 130);
            Ui.Lbl(this, prompt, 16, 14, 388);
            tb = Ui.Txt(this, value, 16, 40, 388);
            Ui.OkCancel(this, 84, "OK");
            Theme.Apply(this);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            tb.Focus();
            string ext = Path.GetExtension(tb.Text);
            tb.Select(0, Math.Max(0, tb.Text.Length - ext.Length));
        }

        public static string Ask(IWin32Window owner, string title, string prompt, string value)
        {
            using (InputDialog d = new InputDialog(title, prompt, value))
            {
                if (d.ShowDialog(owner) != DialogResult.OK) return null;
                return d.Value;
            }
        }
    }

    public class TextDialog : Form
    {
        public TextDialog(string title, string text)
        {
            Ui.SetupDialog(this, title, 640, 460);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(400, 300);
            TextBox tb = new TextBox();
            tb.Multiline = true; tb.ReadOnly = true; tb.ScrollBars = ScrollBars.Both; tb.WordWrap = false;
            tb.Font = new Font("Consolas", 9.5f);
            tb.Text = text;
            tb.SetBounds(12, 12, 616, 390);
            tb.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(tb);
            Button copy = Ui.Btn(this, "Salin", 412, 414, 100);
            copy.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            copy.Click += delegate { try { Clipboard.SetText(tb.Text.Length > 0 ? tb.Text : " "); } catch { } };
            Button close = Ui.Btn(this, "Tutup", 522, 414, 106);
            close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            close.DialogResult = DialogResult.OK; close.Tag = "accent";
            AcceptButton = close; CancelButton = close;
            Theme.Apply(this);
            tb.BackColor = Theme.InputBack;
        }

        public static void Show(IWin32Window owner, string title, string text)
        {
            using (TextDialog d = new TextDialog(title, text)) d.ShowDialog(owner);
        }
    }

    public class ExtractOptions
    {
        public string Dest = "";
        public bool SubFolder = true;
        public bool KeepPaths = true;
        public string Overwrite = "ask";    // ask tanya dulu, -aoa timpa, -aos lewati, -aou ganti nama, newer timpa bila lebih baru
        public bool OpenAfter = true;
        public bool DeleteArchive;
        public string Password = "";
    }

    public class ExtractDialog : Form
    {
        TextBox dest;
        CheckBox sub, keep, open, del;
        ComboBox ow;
        PasswordBox pb;
        string archiveBase;

        public ExtractDialog(string archivePath, bool selectionOnly, bool needPassword, string knownPassword)
        {
            Ui.SetupDialog(this, "Ekstrak - " + AppInfo.TitleWithVersion, 520, 360);
            archiveBase = ArchiveBaseName(archivePath);
            Label t = Ui.Lbl(this, selectionOnly ? "Ekstrak file yang dipilih dari:" : "Ekstrak semua isi dari:", 16, 12, 488);
            Label a = Ui.Lbl(this, Path.GetFileName(archivePath), 16, 32, 488); a.Tag = "muted"; a.AutoEllipsis = true;

            Ui.Lbl(this, "Folder tujuan:", 16, 62, 200);
            string def = Settings.Get("LastExtractDir", "");
            if (def.Length == 0 || !Directory.Exists(def)) def = Path.GetDirectoryName(archivePath);
            dest = Ui.Txt(this, def, 16, 84, 400);
            Button br = Ui.Btn(this, "Pilih...", 424, 82, 80);
            br.Click += delegate
            {
                using (FolderBrowserDialog fb = new FolderBrowserDialog())
                {
                    fb.SelectedPath = dest.Text;
                    fb.ShowNewFolderButton = true;
                    if (fb.ShowDialog(this) == DialogResult.OK) dest.Text = fb.SelectedPath;
                }
            };
            sub = Ui.Chk(this, "Buat subfolder \"" + archiveBase + "\"", 16, 116, 488, Settings.GetBool("ExtractSub", true));
            keep = Ui.Chk(this, "Pertahankan struktur folder di dalam arsip", 16, 140, 488, Settings.GetBool("ExtractKeep", true));
            Ui.Lbl(this, "Jika file sudah ada:", 16, 170, 140);
            ow = Ui.Cmb(this, 160, 167, 344, OverwriteDialog.ModeNames, Settings.GetInt("ExtractOverwrite2", 0));
            open = Ui.Chk(this, "Buka folder tujuan setelah selesai", 16, 200, 488, Settings.GetBool("ExtractOpen", true));
            del = Ui.Chk(this, "Hapus file arsip setelah berhasil diekstrak", 16, 224, 488, false);
            if (selectionOnly) del.Enabled = false;
            Ui.Lbl(this, needPassword ? "Password (arsip ini terkunci):" : "Password (isi bila arsip terkunci):", 16, 256, 488);
            pb = PasswordBox.Add(this, 16, 278, 300);
            PasswordStore.AddPickerButton(this, pb, 324, 278, 110);
            pb.Text = knownPassword ?? "";
            Ui.OkCancel(this, 316, "Ekstrak");
            Theme.Apply(this);
        }

        public static string ArchiveBaseName(string archivePath)
        {
            string n = Path.GetFileName(archivePath);
            string low = n.ToLowerInvariant();
            string[] multi = new string[] { ".tar.gz", ".tar.bz2", ".tar.xz", ".tar.zst" };
            foreach (string m in multi) if (low.EndsWith(m)) return n.Substring(0, n.Length - m.Length);
            n = Path.GetFileNameWithoutExtension(n);
            // nama.part1.rar / nama.7z.001 / nama.zip.001
            System.Text.RegularExpressions.Match mm = System.Text.RegularExpressions.Regex.Match(n, @"^(.*)\.part\d+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mm.Success) n = mm.Groups[1].Value;
            string e2 = Path.GetExtension(n).ToLowerInvariant();
            if (e2 == ".7z" || e2 == ".zip" || e2 == ".rar" || e2 == ".tar") n = Path.GetFileNameWithoutExtension(n);
            if (n.Length == 0) n = "Ekstrak";
            return n;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK)
            {
                string d = dest.Text.Trim();
                bool ok = false;
                try { ok = d.Length > 0 && Path.IsPathRooted(d); } catch { ok = false; }
                if (!ok)
                {
                    MessageBox.Show(this, "Folder tujuan tidak valid.", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    e.Cancel = true; return;
                }
            }
            base.OnFormClosing(e);
        }

        public ExtractOptions Options
        {
            get
            {
                ExtractOptions o = new ExtractOptions();
                o.Dest = dest.Text.Trim();
                o.SubFolder = sub.Checked;
                o.KeepPaths = keep.Checked;
                o.Overwrite = OverwriteDialog.ModeCodes[Math.Max(0, ow.SelectedIndex)];
                o.OpenAfter = open.Checked;
                o.DeleteArchive = del.Checked && del.Enabled;
                o.Password = pb.Text;
                Settings.Set("LastExtractDir", o.Dest);
                Settings.SetBool("ExtractSub", o.SubFolder);
                Settings.SetBool("ExtractKeep", o.KeepPaths);
                Settings.Set("ExtractOverwrite2", Math.Max(0, ow.SelectedIndex).ToString());
                Settings.SetBool("ExtractOpen", o.OpenAfter);
                Settings.Save();
                if (o.SubFolder) o.Dest = Path.Combine(o.Dest, archiveBase);
                return o;
            }
        }
    }

    public class SettingsDialog : Form
    {
        CheckBox dark, openAfter, confirmDel;
        ComboBox fmt, lvl, quickOw;

        public SettingsDialog()
        {
            Ui.SetupDialog(this, "Pengaturan - " + AppInfo.TitleWithVersion, 460, 300);
            dark = Ui.Chk(this, "Tema gelap", 16, 16, 420, Settings.DarkTheme);
            openAfter = Ui.Chk(this, "Buka folder tujuan setelah ekstrak", 16, 42, 420, Settings.GetBool("ExtractOpen", true));
            confirmDel = Ui.Chk(this, "Konfirmasi sebelum menghapus file dari arsip", 16, 68, 420, Settings.GetBool("ConfirmDelete", true));
            Ui.Lbl(this, "Format arsip baru (bawaan):", 16, 104, 200);
            fmt = Ui.Cmb(this, 220, 101, 220, CreateDialog.FormatNames(), Settings.GetInt("DefaultFormat", 0));
            Ui.Lbl(this, "Level kompresi (bawaan):", 16, 138, 200);
            lvl = Ui.Cmb(this, 220, 135, 220, CreateDialog.LevelNames, Settings.GetInt("DefaultLevel", 3));
            Ui.Lbl(this, "Ekstrak cepat bila file sudah ada:", 16, 172, 200);
            quickOw = Ui.Cmb(this, 220, 169, 220, OverwriteDialog.ModeNames, OverwriteDialog.IndexOf(Actions.QuickOverwriteMode));
            Label hintQ = Ui.Lbl(this, "(dipakai Ekstrak di sini, Ekstrak ke folder, dan menu klik kanan)", 16, 196, 428); hintQ.Tag = "muted";
            Label info = Ui.Lbl(this, "Pengaturan tersimpan di: " + Settings.Folder, 16, 222, 428);
            info.Tag = "muted"; info.AutoEllipsis = true;
            Ui.OkCancel(this, 254, "Simpan");
            Theme.Apply(this);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK)
            {
                Settings.DarkTheme = dark.Checked;
                Settings.SetBool("ExtractOpen", openAfter.Checked);
                Settings.SetBool("ConfirmDelete", confirmDel.Checked);
                Settings.Set("DefaultFormat", fmt.SelectedIndex.ToString());
                Settings.Set("DefaultLevel", lvl.SelectedIndex.ToString());
                Settings.Set("QuickOverwrite", OverwriteDialog.ModeCodes[Math.Max(0, quickOw.SelectedIndex)]);
                Settings.Save();
            }
            base.OnFormClosing(e);
        }
    }

    public class AboutDialog : Form
    {
        public AboutDialog()
        {
            Ui.SetupDialog(this, "Tentang " + AppInfo.Name, 440, 300);
            PictureBox pic = new PictureBox();
            pic.Image = Icons.Make("box", 64); pic.SetBounds(20, 20, 64, 64);
            Controls.Add(pic);
            Label n = Ui.Lbl(this, AppInfo.Name, 100, 22, 180);
            n.Font = new Font("Segoe UI", 18f, FontStyle.Bold); n.Height = 36;
            Label badge = new Label();
            badge.Text = "v" + AppInfo.Version; badge.Tag = "badge"; badge.TextAlign = ContentAlignment.MiddleCenter;
            badge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            badge.SetBounds(282, 30, 64, 22);
            Controls.Add(badge);
            Label d = Ui.Lbl(this, "Aplikasi kompres & ekstrak ZIP, RAR, 7Z dan format lain.", 100, 62, 320); d.Tag = "muted"; d.Height = 36;
            Label c = Ui.Lbl(this, AppInfo.Credit, 100, 104, 320); c.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            string eng = "Mesin arsip: 7-Zip (7z.dll, LGPL + batasan unRAR) - www.7-zip.org";
            Label e = Ui.Lbl(this, eng, 20, 150, 400); e.Tag = "muted";
            string rar = Engine.RarExe != null ? "Pembuatan RAR: aktif (WinRAR terdeteksi)" : "Pembuatan RAR: tidak aktif (perlu WinRAR terpasang)";
            Label r = Ui.Lbl(this, rar, 20, 172, 400); r.Tag = "muted";
            Label os = Ui.Lbl(this, "Windows: " + Environment.OSVersion.VersionString + (Environment.Is64BitOperatingSystem ? " (64-bit)" : " (32-bit)"), 20, 194, 400);
            os.Tag = "muted";
            Button cl = Ui.Btn(this, "Changelog", 20, 252, 110);
            cl.Click += delegate { TextDialog.Show(this, "Changelog " + AppInfo.TitleWithVersion, AppInfo.Changelog); };
            Button ok = Ui.Btn(this, "Tutup", 320, 252, 100);
            ok.DialogResult = DialogResult.OK; ok.Tag = "accent";
            AcceptButton = ok; CancelButton = ok;
            Theme.Apply(this);
        }
    }
}
