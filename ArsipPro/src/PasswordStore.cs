using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace ArsipPro
{
    public class SavedPassword
    {
        public string Label = "";
        public string Password = "";
        public DateTime LastUsed = DateTime.Now;
    }

    // Daftar password tersimpan. Dienkripsi Windows DPAPI (CurrentUser):
    // hanya bisa dibuka oleh akun Windows yang sama di komputer yang sama.
    public static class PasswordStore
    {
        public const int MaxItems = 200;
        public const int MaxAutoTry = 50;
        static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ArsipPro|Credit to Danny Lisandy|pw-v1");
        static List<SavedPassword> cache;

        // password yang diketik user dengan centang "simpan"; disimpan hanya bila terbukti benar
        public static string PendingSave;

        static string FilePath { get { return Path.Combine(Settings.Folder, "passwords.dat"); } }

        static void Load()
        {
            if (cache != null) return;
            cache = new List<SavedPassword>();
            try
            {
                if (!File.Exists(FilePath)) return;
                byte[] enc = File.ReadAllBytes(FilePath);
                byte[] raw = ProtectedData.Unprotect(enc, Entropy, DataProtectionScope.CurrentUser);
                string text = Encoding.UTF8.GetString(raw);
                foreach (string line in text.Split('\n'))
                {
                    string[] p = line.TrimEnd('\r').Split('\t');
                    if (p.Length < 2) continue;
                    SavedPassword s = new SavedPassword();
                    s.Label = Encoding.UTF8.GetString(Convert.FromBase64String(p[0]));
                    s.Password = Encoding.UTF8.GetString(Convert.FromBase64String(p[1]));
                    long t;
                    if (p.Length > 2 && long.TryParse(p[2], out t)) s.LastUsed = new DateTime(t);
                    if (s.Password.Length > 0 && cache.Count < MaxItems) cache.Add(s);
                }
            }
            catch
            {
                // file rusak / dari akun lain: mulai kosong, file lama tidak ditimpa sampai ada simpan baru
                cache = new List<SavedPassword>();
            }
        }

        static void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                foreach (SavedPassword s in cache)
                {
                    sb.Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(s.Label))).Append('\t')
                      .Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(s.Password))).Append('\t')
                      .Append(s.LastUsed.Ticks).Append('\n');
                }
                byte[] enc = ProtectedData.Protect(Encoding.UTF8.GetBytes(sb.ToString()), Entropy, DataProtectionScope.CurrentUser);
                string tmp = FilePath + ".tmp";
                File.WriteAllBytes(tmp, enc);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch { }
        }

        public static List<SavedPassword> All
        {
            get
            {
                Load();
                List<SavedPassword> r = new List<SavedPassword>(cache);
                r.Sort(delegate(SavedPassword a, SavedPassword b) { return b.LastUsed.CompareTo(a.LastUsed); });
                return r;
            }
        }

        public static int Count { get { Load(); return cache.Count; } }

        public static void Add(string label, string password)
        {
            if (string.IsNullOrEmpty(password)) return;
            Load();
            foreach (SavedPassword s in cache)
            {
                if (s.Password == password)
                {
                    if (!string.IsNullOrEmpty(label)) s.Label = label;
                    s.LastUsed = DateTime.Now;
                    Save();
                    return;
                }
            }
            SavedPassword n = new SavedPassword();
            n.Label = string.IsNullOrEmpty(label) ? "Password " + (cache.Count + 1) : label;
            n.Password = password;
            cache.Add(n);
            if (cache.Count > MaxItems)
            {
                // buang yang paling lama tidak dipakai
                SavedPassword oldest = cache[0];
                foreach (SavedPassword s in cache) if (s.LastUsed < oldest.LastUsed) oldest = s;
                cache.Remove(oldest);
            }
            Save();
        }

        public static void Update(SavedPassword item, string label, string password)
        {
            Load();
            item.Label = label;
            item.Password = password;
            Save();
        }

        public static void Remove(SavedPassword item)
        {
            Load();
            cache.Remove(item);
            Save();
        }

        public static void Clear()
        {
            Load();
            cache.Clear();
            Save();
        }

        public static void MarkUsed(string password)
        {
            if (string.IsNullOrEmpty(password)) return;
            Load();
            foreach (SavedPassword s in cache)
            {
                if (s.Password == password) { s.LastUsed = DateTime.Now; Save(); return; }
            }
        }

        public static bool Contains(string password)
        {
            Load();
            foreach (SavedPassword s in cache) if (s.Password == password) return true;
            return false;
        }

        // Dipanggil setelah password terbukti benar
        public static void OnPasswordWorked(string password, string archivePath)
        {
            if (string.IsNullOrEmpty(password)) return;
            if (PendingSave != null && PendingSave == password)
            {
                string label = Path.GetFileName(archivePath ?? "");
                Add(label, password);
            }
            else MarkUsed(password);
            PendingSave = null;
        }

        public static bool AutoTry
        {
            get { return Settings.GetBool("AutoTryPasswords", true); }
            set { Settings.SetBool("AutoTryPasswords", value); Settings.Save(); }
        }

        // Daftar password untuk dicoba otomatis (yang terakhir dipakai dulu)
        public static List<string> Candidates
        {
            get
            {
                List<string> r = new List<string>();
                if (!AutoTry) return r;
                foreach (SavedPassword s in All)
                {
                    if (!r.Contains(s.Password)) r.Add(s.Password);
                    if (r.Count >= MaxAutoTry) break;
                }
                return r;
            }
        }

        // Tombol "Tersimpan..." di samping kotak password: pilih dari daftar
        public static Button AddPickerButton(Control parent, PasswordBox target, int x, int y, int w, PasswordBox target2 = null)
        {
            Button b = new Button();
            b.Text = "Tersimpan...";
            b.SetBounds(x, y - 1, w, 27);
            parent.Controls.Add(b);
            new ToolTip().SetToolTip(b, "Pilih dari daftar password tersimpan");
            b.Click += delegate
            {
                ContextMenuStrip cm = new ContextMenuStrip();
                List<SavedPassword> all = All;
                if (all.Count == 0)
                {
                    ToolStripMenuItem e = new ToolStripMenuItem("(belum ada password tersimpan)");
                    e.Enabled = false;
                    cm.Items.Add(e);
                }
                foreach (SavedPassword s in all)
                {
                    SavedPassword item = s;
                    ToolStripMenuItem mi = new ToolStripMenuItem(Ui.Esc(item.Label) + "   (" + Mask(item.Password) + ")");
                    mi.Click += delegate { target.Text = item.Password; if (target2 != null) target2.Text = item.Password; target.Box.Focus(); };
                    cm.Items.Add(mi);
                }
                cm.Items.Add(new ToolStripSeparator());
                ToolStripMenuItem manage = new ToolStripMenuItem("Kelola password tersimpan...");
                manage.Click += delegate { using (PasswordManagerDialog d = new PasswordManagerDialog()) d.ShowDialog(parent.FindForm()); };
                cm.Items.Add(manage);
                Theme.StyleContextMenu(cm);
                cm.Show(b, new Point(0, b.Height));
            };
            return b;
        }

        public static string Mask(string pw)
        {
            if (string.IsNullOrEmpty(pw)) return "";
            if (pw.Length <= 2) return new string('*', pw.Length);
            return pw.Substring(0, 1) + new string('*', Math.Min(8, pw.Length - 2)) + pw.Substring(pw.Length - 1);
        }
    }

    // Dialog minta password: ketik, atau pilih dari daftar tersimpan
    public class PasswordDialog : Form
    {
        PasswordBox pb;
        ListBox saved;
        CheckBox chkSave;
        List<SavedPassword> items;
        public string Password { get { return pb.Text; } }

        public PasswordDialog(string fileName, bool wrongBefore)
        {
            Ui.SetupDialog(this, "Masukkan password - " + AppInfo.TitleWithVersion, 460, 330);
            Label l = Ui.Lbl(this, (wrongBefore ? "Password salah. Coba lagi untuk:" : "Arsip ini terkunci password:"), 16, 12, 428);
            Label f = Ui.Lbl(this, fileName, 16, 32, 428); f.Tag = "muted"; f.AutoEllipsis = true;
            pb = PasswordBox.Add(this, 16, 58, 428);
            chkSave = Ui.Chk(this, "Simpan password ini ke daftar (terenkripsi)", 16, 88, 428, Settings.GetBool("SavePwDefault", true));

            Ui.Lbl(this, "Atau pilih dari password tersimpan (klik dua kali):", 16, 118, 428);
            saved = new ListBox();
            saved.SetBounds(16, 140, 428, 120);
            saved.IntegralHeight = false;
            Controls.Add(saved);
            FillSaved();
            saved.SelectedIndexChanged += delegate
            {
                if (saved.SelectedIndex >= 0 && saved.SelectedIndex < items.Count)
                {
                    pb.Text = items[saved.SelectedIndex].Password;
                    chkSave.Checked = false;
                }
            };
            saved.DoubleClick += delegate { if (saved.SelectedIndex >= 0) { DialogResult = DialogResult.OK; Close(); } };

            Button manage = Ui.Btn(this, "Kelola daftar...", 16, 284, 120);
            manage.Click += delegate
            {
                using (PasswordManagerDialog d = new PasswordManagerDialog()) d.ShowDialog(this);
                FillSaved();
            };
            Ui.OkCancel(this, 284, "OK");
            Theme.Apply(this);
            if (wrongBefore) l.ForeColor = Color.FromArgb(239, 68, 68);
        }

        void FillSaved()
        {
            items = PasswordStore.All;
            saved.Items.Clear();
            foreach (SavedPassword s in items) saved.Items.Add(s.Label + "   (" + PasswordStore.Mask(s.Password) + ")");
            if (items.Count == 0) saved.Items.Add("(belum ada password tersimpan)");
            saved.Enabled = items.Count > 0;
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); pb.Box.Focus(); }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK)
            {
                Settings.SetBool("SavePwDefault", chkSave.Checked);
                Settings.Save();
                PasswordStore.PendingSave = chkSave.Checked && pb.Text.Length > 0 ? pb.Text : null;
            }
            base.OnFormClosing(e);
        }

        public static string Ask(IWin32Window owner, string fileName, bool wrongBefore)
        {
            using (PasswordDialog d = new PasswordDialog(fileName, wrongBefore))
            {
                if (d.ShowDialog(owner) != DialogResult.OK) return null;
                return d.Password;
            }
        }
    }

    // Kelola daftar password tersimpan
    public class PasswordManagerDialog : Form
    {
        ListView lv;
        CheckBox showAll, autoTry;

        public PasswordManagerDialog()
        {
            Ui.SetupDialog(this, "Password tersimpan - " + AppInfo.TitleWithVersion, 560, 420);
            Label info = Ui.Lbl(this, "Password disimpan terenkripsi (Windows DPAPI) dan hanya bisa dibuka akun Windows ini.", 16, 12, 528);
            info.Tag = "muted";
            lv = new ListView();
            lv.View = View.Details; lv.FullRowSelect = true; lv.HideSelection = false; lv.MultiSelect = true;
            lv.SetBounds(16, 38, 420, 280);
            lv.Columns.Add("Nama / keterangan", 220);
            lv.Columns.Add("Password", 180);
            Controls.Add(lv);
            lv.DoubleClick += delegate { EditSelected(); };

            Button add = Ui.Btn(this, "Tambah...", 446, 38, 98);
            Button edit = Ui.Btn(this, "Ubah...", 446, 74, 98);
            Button del = Ui.Btn(this, "Hapus", 446, 110, 98);
            Button copy = Ui.Btn(this, "Salin", 446, 146, 98);
            Button clr = Ui.Btn(this, "Hapus semua", 446, 288, 98);
            add.Click += delegate
            {
                string[] r = EditDialog("Tambah password", "", "");
                if (r != null) { PasswordStore.Add(r[0], r[1]); Fill(); }
            };
            edit.Click += delegate { EditSelected(); };
            del.Click += delegate
            {
                if (lv.SelectedItems.Count == 0) return;
                if (MessageBox.Show(this, "Hapus " + lv.SelectedItems.Count + " password dari daftar?", AppInfo.Name,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                List<SavedPassword> sel = new List<SavedPassword>();
                foreach (ListViewItem it in lv.SelectedItems) sel.Add((SavedPassword)it.Tag);
                foreach (SavedPassword s in sel) PasswordStore.Remove(s);
                Fill();
            };
            copy.Click += delegate
            {
                if (lv.SelectedItems.Count == 0) return;
                try { Clipboard.SetText(((SavedPassword)lv.SelectedItems[0].Tag).Password); } catch { }
            };
            clr.Click += delegate
            {
                if (PasswordStore.Count == 0) return;
                if (MessageBox.Show(this, "Hapus SEMUA password tersimpan?", AppInfo.Name, MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                PasswordStore.Clear(); Fill();
            };

            showAll = Ui.Chk(this, "Tampilkan password", 16, 326, 260, false);
            showAll.CheckedChanged += delegate { Fill(); };
            autoTry = Ui.Chk(this, "Coba password tersimpan secara otomatis saat membuka arsip", 16, 350, 528, PasswordStore.AutoTry);
            autoTry.CheckedChanged += delegate { PasswordStore.AutoTry = autoTry.Checked; };
            Button close = Ui.Btn(this, "Tutup", 444, 378, 100);
            close.DialogResult = DialogResult.OK; close.Tag = "accent";
            AcceptButton = close; CancelButton = close;
            Theme.Apply(this);
            Fill();
        }

        void Fill()
        {
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (SavedPassword s in PasswordStore.All)
            {
                ListViewItem it = new ListViewItem(s.Label);
                it.SubItems.Add(showAll.Checked ? s.Password : PasswordStore.Mask(s.Password));
                it.Tag = s;
                lv.Items.Add(it);
            }
            lv.EndUpdate();
        }

        void EditSelected()
        {
            if (lv.SelectedItems.Count == 0) return;
            SavedPassword s = (SavedPassword)lv.SelectedItems[0].Tag;
            string[] r = EditDialog("Ubah password", s.Label, s.Password);
            if (r != null) { PasswordStore.Update(s, r[0], r[1]); Fill(); }
        }

        string[] EditDialog(string title, string label, string pw)
        {
            using (Form f = new Form())
            {
                Ui.SetupDialog(f, title, 420, 180);
                Ui.Lbl(f, "Nama / keterangan (mis. nama klien atau arsip):", 16, 12, 388);
                TextBox tl = Ui.Txt(f, label, 16, 34, 388);
                Ui.Lbl(f, "Password:", 16, 68, 388);
                PasswordBox p = PasswordBox.Add(f, 16, 90, 388);
                p.Text = pw;
                Ui.OkCancel(f, 136, "Simpan");
                Theme.Apply(f);
                while (true)
                {
                    if (f.ShowDialog(this) != DialogResult.OK) return null;
                    if (p.Text.Length == 0 || p.Text.IndexOfAny(new char[] { '\r', '\n', '\0' }) >= 0)
                    {
                        MessageBox.Show(this, "Password kosong atau berisi karakter tidak valid.", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        continue;
                    }
                    return new string[] { tl.Text.Trim(), p.Text };
                }
            }
        }
    }
}
