using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace ArsipPro
{
    public class CreateOptions
    {
        public string ArchivePath = "";
        public int Format;           // 0 ZIP, 1 7Z, 2 TAR, 3 TAR.GZ, 4 TAR.XZ, 5 TAR.BZ2, 6 RAR
        public int Level = 3;        // 0..5
        public string Password = "";
        public bool EncryptNames;
        public int VolumeMB;         // 0 = tidak dipecah
        public bool Sfx;
        public bool DeleteSource;
        public bool SavePassword;
        public List<string> Sources = new List<string>();
    }

    public class CreateDialog : Form
    {
        public static readonly string[] FormatExt = new string[] { ".zip", ".7z", ".tar", ".tar.gz", ".tar.xz", ".tar.bz2", ".rar" };
        public static readonly string[] LevelNames = new string[] { "Simpan (tanpa kompresi)", "Tercepat", "Cepat", "Normal", "Maksimum", "Ultra" };

        public static string[] FormatNames()
        {
            return new string[] { "ZIP (paling kompatibel)", "7Z (paling kecil)", "TAR", "TAR.GZ", "TAR.XZ", "TAR.BZ2",
                Engine.RarExe != null ? "RAR (lewat WinRAR)" : "RAR (perlu WinRAR terpasang)" };
        }

        TextBox path;
        ComboBox fmt, lvl, vol;
        PasswordBox pw1, pw2;
        CheckBox encNames, sfx, delSrc, savePw;
        ListBox list;
        Label lblInfo;
        bool fixedSources;

        public CreateDialog(IList<string> sources, string suggestedPath, bool sourcesFixed)
        {
            fixedSources = sourcesFixed;
            Ui.SetupDialog(this, "Buat arsip - " + AppInfo.TitleWithVersion, 600, 520);

            Ui.Lbl(this, "Nama & lokasi arsip:", 16, 12, 300);
            path = Ui.Txt(this, suggestedPath, 16, 34, 478);
            Button br = Ui.Btn(this, "Simpan ke...", 500, 32, 84);
            br.Click += delegate { BrowseTarget(); };

            Ui.Lbl(this, "Format:", 16, 70, 100);
            fmt = Ui.Cmb(this, 120, 67, 200, FormatNames(), Settings.GetInt("DefaultFormat", 0));
            Ui.Lbl(this, "Kompresi:", 336, 70, 70);
            lvl = Ui.Cmb(this, 410, 67, 174, LevelNames, Settings.GetInt("DefaultLevel", 3));

            Ui.Lbl(this, "Pecah per (MB):", 16, 104, 100);
            vol = new ComboBox();
            vol.DropDownStyle = ComboBoxStyle.DropDown;
            vol.SetBounds(120, 101, 200, 24);
            vol.Items.AddRange(new string[] { "Tidak dipecah", "10", "100", "700 (CD)", "1024 (1 GB)", "4092 (FAT32)", "4480 (DVD)" });
            vol.SelectedIndex = 0;
            Controls.Add(vol);

            Ui.Lbl(this, "Password (kosongkan bila tidak perlu):", 16, 140, 280);
            pw1 = PasswordBox.Add(this, 16, 162, 180);
            Ui.Lbl(this, "Ulangi password:", 300, 140, 200);
            pw2 = PasswordBox.Add(this, 300, 162, 284);
            PasswordStore.AddPickerButton(this, pw1, 202, 162, 90, pw2);
            encNames = Ui.Chk(this, "Enkripsi juga nama file (7Z / RAR)", 16, 194, 280, true);
            sfx = Ui.Chk(this, "Buat arsip self-extract (.exe) - 7Z", 300, 194, 284, false);
            savePw = Ui.Chk(this, "Simpan password ke daftar tersimpan", 16, 218, 280, Settings.GetBool("SavePwDefault", true));
            delSrc = Ui.Chk(this, "Hapus file asli sesudahnya (Recycle Bin)", 300, 218, 284, false);

            Ui.Lbl(this, "File & folder yang dimasukkan:", 16, 250, 300);
            list = new ListBox();
            list.SetBounds(16, 272, 470, 170);
            list.HorizontalScrollbar = true;
            list.SelectionMode = SelectionMode.MultiExtended;
            list.AllowDrop = true;
            Controls.Add(list);
            foreach (string s in sources) AddSource(s);
            Button addF = Ui.Btn(this, "Tambah file", 494, 272, 90);
            Button addD = Ui.Btn(this, "Tambah folder", 494, 308, 90);
            Button rem = Ui.Btn(this, "Buang", 494, 344, 90);
            addF.Click += delegate
            {
                using (OpenFileDialog od = new OpenFileDialog())
                {
                    od.Multiselect = true; od.Title = "Pilih file";
                    if (od.ShowDialog(this) == DialogResult.OK) foreach (string f in od.FileNames) AddSource(f);
                }
            };
            addD.Click += delegate
            {
                using (FolderBrowserDialog fb = new FolderBrowserDialog())
                {
                    if (fb.ShowDialog(this) == DialogResult.OK) AddSource(fb.SelectedPath);
                }
            };
            rem.Click += delegate
            {
                List<object> sel = new List<object>();
                foreach (object o in list.SelectedItems) sel.Add(o);
                foreach (object o in sel) list.Items.Remove(o);
            };
            list.DragEnter += delegate(object s, DragEventArgs e)
            {
                e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            };
            list.DragDrop += delegate(object s, DragEventArgs e)
            {
                string[] fs = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (fs != null) foreach (string f in fs) AddSource(f);
            };
            if (fixedSources)
            {
                addF.Enabled = false; addD.Enabled = false; rem.Enabled = false; list.Enabled = false;
                delSrc.Enabled = false;
            }

            lblInfo = Ui.Lbl(this, "", 16, 450, 568);
            lblInfo.Tag = "muted"; lblInfo.Height = 20;
            Ui.OkCancel(this, 478, "Buat arsip");
            fmt.SelectedIndexChanged += delegate { OnFormatChanged(); };
            Theme.Apply(this);
            OnFormatChanged();
        }

        void AddSource(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            foreach (object o in list.Items) if (string.Equals((string)o, s, StringComparison.OrdinalIgnoreCase)) return;
            if (list.Items.Count >= 5000) return;
            list.Items.Add(s);
        }

        void BrowseTarget()
        {
            using (SaveFileDialog sd = new SaveFileDialog())
            {
                sd.Title = "Simpan arsip sebagai";
                sd.OverwritePrompt = false;
                try
                {
                    sd.InitialDirectory = Path.GetDirectoryName(path.Text);
                    sd.FileName = Path.GetFileName(path.Text);
                }
                catch { }
                sd.Filter = "Semua file|*.*";
                if (sd.ShowDialog(this) == DialogResult.OK) { path.Text = sd.FileName; OnFormatChanged(); }
            }
        }

        void OnFormatChanged()
        {
            int f = fmt.SelectedIndex;
            bool tarLike = f >= 2 && f <= 5;
            pw1.Enabled = !tarLike; pw2.Enabled = !tarLike; savePw.Enabled = !tarLike;
            encNames.Enabled = f == 1 || f == 6;
            sfx.Enabled = (f == 1 && File.Exists(Engine.SfxModule)) || (f == 6 && Engine.RarExe != null);
            if (!sfx.Enabled) sfx.Checked = false;
            vol.Enabled = f == 0 || f == 1 || f == 2 || f == 6;
            lvl.Enabled = f != 2;
            // sesuaikan ekstensi nama arsip
            string p = path.Text.Trim();
            if (p.Length > 0)
            {
                string low = p.ToLowerInvariant();
                foreach (string e in new string[] { ".tar.gz", ".tar.xz", ".tar.bz2", ".zip", ".7z", ".tar", ".rar", ".exe" })
                {
                    if (low.EndsWith(e)) { p = p.Substring(0, p.Length - e.Length); break; }
                }
                path.Text = p + FormatExt[Math.Max(0, f)];
            }
            if (f == 6 && Engine.RarExe == null)
                lblInfo.Text = "RAR adalah format milik RARLAB: untuk MEMBUAT .rar perlu WinRAR resmi terpasang. Membuka/ekstrak RAR tetap bisa.";
            else if (f == 0)
                lblInfo.Text = "ZIP berpassword memakai AES-256 (dibuka ArsipPro/7-Zip/WinRAR; Explorer bawaan Windows tidak bisa).";
            else if (f == 1)
                lblInfo.Text = "7Z memberi ukuran paling kecil. Password memakai AES-256.";
            else if (tarLike)
                lblInfo.Text = "Format TAR tidak mendukung password. Cocok untuk Linux/server.";
            else lblInfo.Text = "";
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK)
            {
                string err = Validate2();
                if (err != null)
                {
                    MessageBox.Show(this, err, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    e.Cancel = true; return;
                }
                string target = Options.ArchivePath;
                if (File.Exists(target))
                {
                    DialogResult r = MessageBox.Show(this, "File arsip sudah ada:\r\n" + target + "\r\n\r\nTimpa (ganti) file itu?",
                        AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (r != DialogResult.Yes) { e.Cancel = true; return; }
                }
                Settings.Set("DefaultFormat", fmt.SelectedIndex.ToString());
                Settings.Set("DefaultLevel", lvl.SelectedIndex.ToString());
                Settings.Save();
            }
            base.OnFormClosing(e);
        }

        string Validate2()
        {
            string p = path.Text.Trim();
            try
            {
                if (p.Length == 0 || !Path.IsPathRooted(p)) return "Tentukan nama & lokasi arsip lengkap (mis. D:\\Data\\arsip.zip).";
                if (!Engine.IsValidFileName(Path.GetFileName(p))) return "Nama file arsip tidak valid.";
                string dir = Path.GetDirectoryName(p);
                if (!Directory.Exists(dir)) return "Folder tujuan tidak ada:\r\n" + dir;
            }
            catch { return "Lokasi arsip tidak valid."; }
            if (list.Items.Count == 0) return "Belum ada file/folder yang dimasukkan.";
            if (fmt.SelectedIndex == 6 && Engine.RarExe == null)
                return "Membuat arsip RAR butuh WinRAR resmi terpasang di komputer ini (Rar.exe).\r\nPilih ZIP atau 7Z, atau instal WinRAR terlebih dahulu.";
            if (pw1.Enabled && pw1.Text != pw2.Text) return "Password dan ulangi password tidak sama.";
            if (pw1.Enabled && pw1.Text.Length > 0 && pw1.Text.Length < 4) return "Password minimal 4 karakter.";
            if (pw1.Text.IndexOfAny(new char[] { '\r', '\n', '\0' }) >= 0) return "Password berisi karakter yang tidak diizinkan.";
            if (vol.Enabled && ParseVolume() < 0) return "Ukuran pecahan harus angka MB antara 1 dan 1000000.";
            // jangan memasukkan arsip ke dalam dirinya sendiri
            foreach (object o in list.Items)
            {
                if (string.Equals(Path.GetFullPath((string)o), Path.GetFullPath(p), StringComparison.OrdinalIgnoreCase))
                    return "File arsip tujuan tidak boleh sama dengan file sumber.";
            }
            return null;
        }

        int ParseVolume()
        {
            string t = vol.Text.Trim();
            if (t.Length == 0 || vol.SelectedIndex == 0 || t.StartsWith("Tidak")) return 0;
            int sp = t.IndexOf(' ');
            if (sp > 0) t = t.Substring(0, sp);
            int v;
            if (!int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return -1;
            if (v < 1 || v > 1000000) return -1;
            return v;
        }

        public CreateOptions Options
        {
            get
            {
                CreateOptions o = new CreateOptions();
                o.ArchivePath = Path.GetFullPath(path.Text.Trim());
                o.Format = Math.Max(0, fmt.SelectedIndex);
                o.Level = Math.Max(0, lvl.SelectedIndex);
                o.Password = pw1.Enabled ? pw1.Text : "";
                o.SavePassword = savePw.Enabled && savePw.Checked && o.Password.Length > 0;
                o.EncryptNames = encNames.Enabled && encNames.Checked && o.Password.Length > 0;
                o.VolumeMB = vol.Enabled ? Math.Max(0, ParseVolume()) : 0;
                o.Sfx = sfx.Enabled && sfx.Checked;
                o.DeleteSource = delSrc.Enabled && delSrc.Checked;
                if (o.Sfx && o.ArchivePath.ToLowerInvariant().EndsWith(".7z"))
                    o.ArchivePath = o.ArchivePath.Substring(0, o.ArchivePath.Length - 3) + ".exe";
                if (o.Sfx && o.ArchivePath.ToLowerInvariant().EndsWith(".rar"))
                    o.ArchivePath = o.ArchivePath.Substring(0, o.ArchivePath.Length - 4) + ".exe";
                foreach (object s in list.Items) o.Sources.Add((string)s);
                return o;
            }
        }

        public static string SuggestName(IList<string> sources)
        {
            if (sources.Count == 0) return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Arsip.zip");
            string first = sources[0].TrimEnd('\\');
            string dir = Path.GetDirectoryName(first);
            if (string.IsNullOrEmpty(dir)) dir = first;
            string name;
            if (sources.Count == 1) name = Directory.Exists(first) ? Path.GetFileName(first) : Path.GetFileNameWithoutExtension(first);
            else name = Path.GetFileName(dir);
            if (string.IsNullOrEmpty(name)) name = "Arsip";
            return Path.Combine(dir, name + FormatExt[Math.Max(0, Math.Min(FormatExt.Length - 1, Settings.GetInt("DefaultFormat", 0)))]);
        }
    }
}
