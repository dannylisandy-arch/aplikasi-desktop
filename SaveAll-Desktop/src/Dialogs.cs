// SaveAll Desktop - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SaveAllDesktop
{
    // Dasar dialog: skala DPI, tema, tombol OK/Batal
    class BaseDialog : Form
    {
        protected MainForm Main;

        public BaseDialog(MainForm main, string title, int w, int h)
        {
            Main = main;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = title + " - SaveAll Desktop";
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(w, h);
            Icon = main != null ? main.Icon : Icons.App();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (Main != null) Main.Th.Apply(this);
        }

        protected Label Lbl(string text, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = text;
            l.UseMnemonic = false;
            l.SetBounds(x, y, w, 20);
            Controls.Add(l);
            return l;
        }

        protected Label Note(string text, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.Tag = "muted";
            l.UseMnemonic = false;
            l.SetBounds(x, y, w, h);
            Controls.Add(l);
            return l;
        }

        protected Button Btn(string text, int x, int y, int w, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, 30);
            if (primary) b.Tag = "primary";
            Controls.Add(b);
            return b;
        }

        protected CheckBox Chk(string text, int x, int y, int w, bool on)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.Checked = on;
            c.UseMnemonic = false;
            c.SetBounds(x, y, w, 22);
            Controls.Add(c);
            return c;
        }

        protected ComboBox Combo(int x, int y, int w, string[] items, int sel)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.Items.AddRange(items);
            c.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, sel));
            c.SetBounds(x, y, w, 24);
            Controls.Add(c);
            return c;
        }

        protected void OkCancel(string ok, int y)
        {
            Button b1 = Btn(ok, ClientSize.Width - 236, y, 110, true);
            Button b2 = Btn(L.T("Batal", "Cancel"), ClientSize.Width - 118, y, 100, false);
            b1.Click += delegate { if (Check()) { DialogResult = DialogResult.OK; Close(); } };
            b2.DialogResult = DialogResult.Cancel;
            AcceptButton = b1;
            CancelButton = b2;
        }

        protected virtual bool Check() { return true; }
    }

    // ------------------------------------------------------------------ Tambah link
    class AddForm : BaseDialog
    {
        public List<string> Links = new List<string>();
        public string Mode = "auto", Preset = "best", Folder = "", Cat = "auto";
        public bool ViaAd, DirFixed;
        TextBox box, dir;
        ComboBox kind, quality, cat;
        bool setting;
        CheckBox viaAd;
        Label count, dirNote;
        static readonly Regex LinkRe = new Regex(@"(https?://[^\s""'<>]{4,2000}|magnet:\?[^\s""'<>]{10,4000})", RegexOptions.IgnoreCase);

        public AddForm(MainForm main, string text) : base(main, L.T("Tambah link", "Add links"), 620, 462)
        {
            Lbl(L.T("Tempel link di sini, satu per baris (video, file, Rapidgator, magnet, .torrent):",
                "Paste links here, one per line (video, file, Rapidgator, magnet, .torrent):"), 16, 14, 590);
            box = new TextBox();
            box.Multiline = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.WordWrap = false;
            box.SetBounds(16, 38, 588, 170);
            box.Text = (text ?? "").Length > 20000 ? text.Substring(0, 20000) : (text ?? "");
            box.TextChanged += delegate { Count(); };
            Controls.Add(box);
            count = Note("", 16, 212, 400, 20);
            LinkLabel demo = new LinkLabel();
            demo.Text = L.T("Isi contoh link (demo)", "Fill in sample links (demo)");
            demo.SetBounds(420, 212, 184, 20);
            demo.TextAlign = ContentAlignment.MiddleRight;
            demo.LinkClicked += delegate { LoadDemo(); };
            Controls.Add(demo);

            Lbl(L.T("Jenis", "Type"), 16, 244, 120);
            kind = Combo(140, 241, 220, new string[] { L.T("Otomatis", "Automatic"), L.T("Video (yt-dlp)", "Video (yt-dlp)"),
                L.T("Audio MP3", "Audio MP3"), L.T("File langsung", "Direct file"), "Torrent / magnet" }, 0);
            Lbl(L.T("Kualitas video", "Video quality"), 16, 276, 120);
            quality = Combo(140, 273, 220, new string[] { L.T("Terbaik", "Best"), "1080p", "720p", "480p", "360p" }, 0);
            Lbl(L.T("Kategori", "Category"), 16, 308, 120);
            List<string> cn = new List<string>();
            cn.Add(L.T("Otomatis (sesuai jenis file)", "Automatic (by file type)"));
            foreach (Category c in main.S.Cats) cn.Add(c.Name);
            cn.Add(L.T("Tanpa kategori", "No category"));
            cat = Combo(140, 305, 220, cn.ToArray(), 0);
            LinkLabel cats = new LinkLabel();
            cats.Text = L.T("Atur kategori & folder…", "Categories & folders…");
            cats.SetBounds(372, 308, 232, 20);
            cats.LinkClicked += delegate
            {
                using (CategoriesForm f = new CategoriesForm(main)) { if (f.ShowDialog(this) == DialogResult.OK) { main.S.Save(); CatChanged(); } }
            };
            Controls.Add(cats);
            Lbl(L.T("Simpan ke", "Save to"), 16, 340, 120);
            dir = new TextBox();
            dir.SetBounds(140, 337, 370, 24);
            dir.Text = main.S.Dir;
            dir.TextChanged += delegate { if (!setting) DirFixed = true; };
            Controls.Add(dir);
            Button pick = Btn(L.T("Pilih…", "Browse…"), 516, 335, 88, false);
            pick.Click += delegate
            {
                using (FolderBrowserDialog f = new FolderBrowserDialog())
                {
                    f.SelectedPath = Directory.Exists(dir.Text) ? dir.Text : main.S.Dir;
                    if (f.ShowDialog(this) == DialogResult.OK) { dir.Text = f.SelectedPath; DirFixed = true; }
                }
            };
            cat.SelectedIndexChanged += delegate { CatChanged(); };
            dirNote = Note("", 140, 362, 464, 18);
            viaAd = Chk(L.T("Torrent lewat AllDebrid (butuh API key di Pengaturan)", "Torrents via AllDebrid (needs the API key in Settings)"), 16, 384, 588, main.S.TorrentViaAd);
            viaAd.Enabled = Settings.ValidKey(main.S.AdKey);
            OkCancel(L.T("Unduh", "Download"), 418);
            CatChanged();
            Count();
        }

        string CatId()
        {
            int i = cat.SelectedIndex;
            if (i <= 0) return "auto";
            if (i > Main.S.Cats.Count) return "none";
            return Main.S.Cats[i - 1].Id;
        }

        // Kategori dipilih: kolom "Simpan ke" ikut folder kategorinya (kecuali folder dipilih sendiri)
        void CatChanged()
        {
            string id = CatId();
            setting = true;
            if (!DirFixed) dir.Text = id == "auto" || id == "none" ? Main.S.Dir : Main.S.DirFor(id);
            setting = false;
            dirNote.Text = id == "auto" && !DirFixed
                ? L.T("Tiap link masuk ke folder kategorinya (bila diatur), selain itu ke folder ini.", "Each link goes to its category folder (if set), otherwise to this folder.")
                : "";
        }

        void Count()
        {
            int n = LinkRe.Matches(box.Text).Count;
            count.Text = n == 0 ? L.T("Belum ada link yang valid.", "No valid links yet.") : string.Format(L.T("{0} link ditemukan", "{0} link(s) found"), n);
        }

        void LoadDemo()
        {
            string f = Path.Combine(Path.Combine(Paths.AppDir, "demo"), "contoh-link.txt");
            try
            {
                List<string> l = new List<string>();
                foreach (string line in File.ReadAllLines(f))
                    if (!line.TrimStart().StartsWith("#") && line.Trim().Length > 0) l.Add(line.Trim());
                box.Text = string.Join("\r\n", l.ToArray());
            }
            catch (Exception) { box.Text = "https://archive.org/download/BigBuckBunny_124/Content/big_buck_bunny_720p_surround.mp4"; }
        }

        protected override bool Check()
        {
            Links.Clear();
            foreach (Match m in LinkRe.Matches(box.Text))
            {
                if (!Links.Contains(m.Value)) Links.Add(m.Value);
                if (Links.Count >= 500) break;                  // batas sekali tambah
            }
            if (Links.Count == 0) { MessageBox.Show(this, L.T("Tidak ada link yang valid.", "No valid links."), Text); return false; }
            string d = dir.Text.Trim();
            if (!Paths.IsLocal(d)) { MessageBox.Show(this, L.T("Pilih folder di komputer ini (bukan lokasi jaringan).", "Choose a folder on this computer (not a network location)."), Text); return false; }
            try { Directory.CreateDirectory(d); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); return false; }
            Folder = d;
            Cat = CatId();
            if (Cat != "auto" && Cat != "none") DirFixed = true;      // kategori dipilih: pakai folder di kolom ini
            string[] modes = { "auto", "video", "audio", "file", "torrent" };
            string[] presets = { "best", "h1080", "h720", "h480", "h360" };
            Mode = modes[kind.SelectedIndex];
            Preset = Mode == "audio" ? "mp3" : presets[quality.SelectedIndex];
            ViaAd = viaAd.Checked && viaAd.Enabled;
            return true;
        }
    }

    // ------------------------------------------------------------------ Pilih isi torrent
    class TorrentFilesForm : BaseDialog
    {
        public List<int> Selected = new List<int>();
        CheckedListBox box;
        readonly List<int> idx = new List<int>();

        public TorrentFilesForm(MainForm main, string name, object[] files) : base(main, L.T("Pilih isi torrent", "Choose torrent files"), 620, 440)
        {
            Lbl(Fmt.Clip(name, 90), 16, 12, 590).Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            box = new CheckedListBox();
            box.CheckOnClick = true;
            box.SetBounds(16, 40, 588, 310);
            Controls.Add(box);
            foreach (object o in files)
            {
                Dictionary<string, object> f = o as Dictionary<string, object>;
                if (f == null) continue;
                idx.Add((int)Json.Num(f, "i"));
                box.Items.Add(Json.Str(f, "p") + "   (" + Fmt.Size(Json.Num(f, "s")) + ")", true);
            }
            Button all = Btn(L.T("Pilih semua", "Select all"), 16, 360, 120, false);
            all.Click += delegate { for (int i = 0; i < box.Items.Count; i++) box.SetItemChecked(i, true); };
            Button none = Btn(L.T("Kosongkan", "Select none"), 142, 360, 120, false);
            none.Click += delegate { for (int i = 0; i < box.Items.Count; i++) box.SetItemChecked(i, false); };
            OkCancel(L.T("Unduh", "Download"), 396);
        }

        protected override bool Check()
        {
            Selected.Clear();
            foreach (int i in box.CheckedIndices) Selected.Add(idx[i]);
            if (Selected.Count == 0) { MessageBox.Show(this, L.T("Pilih minimal satu file.", "Select at least one file."), Text); return false; }
            return true;
        }
    }

    // ------------------------------------------------------------------ Pengaturan
    class SettingsForm : BaseDialog
    {
        TextBox dir, key;
        Label tsInfo;
        NumericUpDown par, conns;
        CheckBox clip, auto, tray, torAd, hostAd, doh, ask, prog;
        ComboBox lang, theme, seed;
        Label keyInfo, hostLbl;

        public SettingsForm(MainForm main) : base(main, L.T("Pengaturan", "Settings"), 640, 676)
        {
            Settings s = main.S;
            int y = 14;
            Lbl(L.T("Folder simpan bawaan", "Default save folder"), 16, y + 3, 170);
            dir = new TextBox(); dir.SetBounds(190, y, 340, 24); dir.Text = s.Dir; Controls.Add(dir);
            Button pick = Btn(L.T("Pilih…", "Browse…"), 536, y - 2, 88, false);
            pick.Click += delegate
            {
                using (FolderBrowserDialog f = new FolderBrowserDialog())
                {
                    f.SelectedPath = Directory.Exists(dir.Text) ? dir.Text : Paths.DefaultDownloads;
                    if (f.ShowDialog(this) == DialogResult.OK) dir.Text = f.SelectedPath;
                }
            };
            y += 34;
            Lbl(L.T("Unduhan bersamaan", "Simultaneous downloads"), 16, y + 3, 170);
            par = new NumericUpDown(); par.Minimum = 1; par.Maximum = 10; par.Value = s.MaxParallel; par.SetBounds(190, y, 70, 24); Controls.Add(par);
            Lbl(L.T("Koneksi per file", "Connections per file"), 290, y + 3, 150);
            conns = new NumericUpDown(); conns.Minimum = 1; conns.Maximum = 16; conns.Value = s.Conns; conns.SetBounds(450, y, 70, 24); Controls.Add(conns);
            y += 34;
            Lbl(L.T("Bahasa", "Language"), 16, y + 3, 170);
            lang = Combo(190, y, 140, new string[] { "Indonesia", "English" }, s.Lang == "en" ? 1 : 0);
            Lbl(L.T("Tema", "Theme"), 360, y + 3, 80);
            theme = Combo(450, y, 140, new string[] { L.T("Terang", "Light"), L.T("Gelap", "Dark") }, s.Theme == "dark" ? 1 : 0);
            y += 36;
            clip = Chk(L.T("Pantau clipboard: tawarkan unduh saat link disalin", "Watch the clipboard: offer to download copied links"), 16, y, 600, s.Clipboard); y += 26;
            auto = Chk(L.T("Jalankan saat Windows mulai (di ikon pojok kanan bawah)", "Start with Windows (in the tray)"), 16, y, 600, s.Autostart); y += 26;
            tray = Chk(L.T("Tombol tutup (X) menyembunyikan ke ikon, tidak keluar", "The close (X) button hides to the tray instead of exiting"), 16, y, 600, s.CloseToTray); y += 26;
            prog = Chk(L.T("Tampilkan jendela progres untuk setiap unduhan (seperti IDM)", "Show a progress window for each download (like IDM)"), 16, y, 600, s.ProgressWin); y += 26;
            doh = Chk(L.T("DNS aman (melewati blokir DNS provider)", "Secure DNS (bypasses provider DNS blocking)"), 16, y, 600, s.Doh); y += 34;

            Lbl("Torrent", 16, y, 200).Font = new Font("Segoe UI", 9.5f, FontStyle.Bold); y += 24;
            ask = Chk(L.T("Tanyakan file mana yang diunduh (torrent berisi banyak file)", "Ask which files to download (multi-file torrents)"), 16, y, 600, s.AskTorrent); y += 28;
            Lbl(L.T("Setelah selesai", "After finishing"), 16, y + 3, 170);
            seed = Combo(190, y, 300, new string[] { L.T("Langsung berhenti (tidak berbagi)", "Stop right away (no seeding)"),
                L.T("Berbagi sampai rasio 1", "Seed up to ratio 1"), L.T("Berbagi sampai rasio 2", "Seed up to ratio 2") }, s.Seed == "r1" ? 1 : s.Seed == "r2" ? 2 : 0);
            y += 32;
            Lbl(L.T("Sumber cari torrent", "Torrent search sources"), 16, y + 5, 170);
            Button tsb = Btn(L.T("Atur sumber…", "Manage sources…"), 190, y, 150, false);
            tsInfo = Note(SourcesForm.Summary(s), 348, y + 5, 276, 20);
            tsb.Click += delegate
            {
                using (SourcesForm f = new SourcesForm(main)) f.ShowDialog(this);
                tsInfo.Text = SourcesForm.Summary(main.S);
            };
            y += 38;

            Lbl("AllDebrid", 16, y, 200).Font = new Font("Segoe UI", 9.5f, FontStyle.Bold); y += 24;
            Lbl("API key", 16, y + 3, 170);
            key = new TextBox(); key.SetBounds(190, y, 290, 24); key.Text = s.AdKey; key.UseSystemPasswordChar = true; Controls.Add(key);
            Button eye = Btn(L.T("Lihat", "Show"), 486, y - 2, 60, false);
            eye.Click += delegate { key.UseSystemPasswordChar = !key.UseSystemPasswordChar; eye.Text = key.UseSystemPasswordChar ? L.T("Lihat", "Show") : L.T("Sembunyi", "Hide"); };
            Button test = Btn(L.T("Cek", "Check"), 552, y - 2, 72, false);
            test.Click += delegate { CheckKey(); };
            y += 30;
            keyInfo = Note("", 190, y, 430, 20); y += 22;
            LinkLabel get = new LinkLabel();
            get.Text = L.T("Ambil API key di alldebrid.com/apikeys", "Get an API key at alldebrid.com/apikeys");
            get.SetBounds(190, y, 430, 20);
            get.LinkClicked += delegate { try { Process.Start("https://alldebrid.com/apikeys/"); } catch (Exception) { } };
            Controls.Add(get);
            y += 24;
            torAd = Chk(L.T("Torrent selalu lewat AllDebrid", "Torrents always via AllDebrid"), 16, y, 600, s.TorrentViaAd); y += 26;
            hostAd = Chk(L.T("Link file hosting (Rapidgator, 1fichier, Nitroflare, dll.) lewat AllDebrid", "File hosting links (Rapidgator, 1fichier, Nitroflare, etc.) via AllDebrid"), 16, y, 600, s.HostersViaAd); y += 34;

            hostLbl = Note(NativeHost.IsRegistered
                ? L.T("Extension SaveAll di browser memakai mesin unduh SaveAll Desktop (install.bat tidak perlu lagi).", "The SaveAll browser extension uses the SaveAll Desktop engine (install.bat is no longer needed).")
                : L.T("Extension SaveAll belum terhubung ke SaveAll Desktop.", "The SaveAll extension is not linked to SaveAll Desktop yet."), 16, y, 470, 36);
            Button reg = Btn(L.T("Hubungkan ulang", "Relink"), 492, y, 132, false);
            reg.Click += delegate
            {
                string err;
                bool ok = NativeHost.Register(out err);
                hostLbl.Text = ok ? L.T("Terhubung. Tutup lalu buka lagi browsernya.", "Linked. Close and reopen the browser.") : err;
            };
            y += 40;
            Button catb = Btn(L.T("Kategori & folder…", "Categories & folders…"), 16, y + 40, 190, false);
            catb.Click += delegate { using (CategoriesForm f = new CategoriesForm(main)) f.ShowDialog(this); };
            Button extb = Btn(L.T("Pasang extension…", "Install extension…"), 492, y, 132, false);
            extb.Click += delegate { main.ShowExtensions(); };
            Button upd = Btn(L.T("Perbarui yt-dlp", "Update yt-dlp"), 16, y, 150, false);
            Label updInfo = Note(AppInfo.Variant == "win7" ? L.T("Versi Windows 7: yt-dlp dibatasi ke versi terakhir untuk Python 3.8.", "Windows 7 edition: yt-dlp is limited to the last version for Python 3.8.") : "", 172, y + 2, 310, 34);
            upd.Click += delegate
            {
                upd.Enabled = false;
                updInfo.Text = L.T("Memperbarui… (bisa beberapa menit)", "Updating… (can take a few minutes)");
                main.Eng.Request("update", null, 700000, delegate(Dictionary<string, object> r)
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        upd.Enabled = true;
                        updInfo.Text = Json.Has(r, "error") ? Fmt.Clip(Json.Str(r, "error"), 120) : "yt-dlp " + Json.Str(r, "ytdlp") + " OK";
                        main.Ping();
                    }));
                });
            };
            OkCancel(L.T("Simpan", "Save"), ClientSize.Height - 44);
        }

        void CheckKey()
        {
            string k = key.Text.Trim();
            if (!Settings.ValidKey(k)) { keyInfo.Text = L.T("Format API key tidak valid.", "Invalid API key format."); keyInfo.ForeColor = Main.Th.Err; return; }
            keyInfo.Text = L.T("Memeriksa…", "Checking…");
            Dictionary<string, object> a = new Dictionary<string, object>();
            a["apikey"] = k;
            Main.Eng.Request("adcheck", a, 40000, delegate(Dictionary<string, object> r)
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (IsDisposed) return;
                    if (Json.Has(r, "error")) { keyInfo.Text = Fmt.Clip(Json.Str(r, "error"), 90); keyInfo.ForeColor = Main.Th.Err; return; }
                    string until = "";
                    double u = Json.Num(r, "until");
                    if (u > 0) until = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(u).ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture);
                    keyInfo.Text = Json.Bool(r, "premium")
                        ? "OK: " + Json.Str(r, "user") + " · Premium " + L.T("sampai ", "until ") + until
                        : Json.Str(r, "user") + L.T(" · belum premium", " · not premium");
                    keyInfo.ForeColor = Json.Bool(r, "premium") ? Main.Th.Ok : Main.Th.Err;
                }));
            });
        }

        protected override bool Check()
        {
            string d = dir.Text.Trim();
            if (!Paths.IsLocal(d)) { MessageBox.Show(this, L.T("Pilih folder di komputer ini (bukan lokasi jaringan).", "Choose a folder on this computer (not a network location)."), Text); return false; }
            string k = key.Text.Trim();
            if (k.Length > 0 && !Settings.ValidKey(k)) { MessageBox.Show(this, L.T("Format API key AllDebrid tidak valid.", "Invalid AllDebrid API key format."), Text); return false; }
            Settings s = Main.S;
            s.Dir = d; s.MaxParallel = (int)par.Value; s.Conns = (int)conns.Value;
            s.Lang = lang.SelectedIndex == 1 ? "en" : "id"; s.Theme = theme.SelectedIndex == 1 ? "dark" : "light";
            s.Clipboard = clip.Checked; s.Autostart = auto.Checked; s.CloseToTray = tray.Checked; s.Doh = doh.Checked; s.ProgressWin = prog.Checked;
            s.AskTorrent = ask.Checked; s.Seed = seed.SelectedIndex == 1 ? "r1" : seed.SelectedIndex == 2 ? "r2" : "off";
            s.AdKey = k; s.TorrentViaAd = torAd.Checked && k.Length > 0; s.HostersViaAd = hostAd.Checked;
            return true;
        }
    }

    // ------------------------------------------------------------------ Kategori & folder (seperti IDM)
    class CategoriesForm : BaseDialog
    {
        List<TextBox> exts = new List<TextBox>(), dirs = new List<TextBox>();

        public CategoriesForm(MainForm main) : base(main, L.T("Kategori & folder", "Categories & folders"), 680, 120 + main.S.Cats.Count * 62)
        {
            Note(L.T("Jenis file yang kategorinya punya folder otomatis disimpan ke folder itu. Folder kosong = folder simpan bawaan (" + main.S.Dir + ").",
                "File types whose category has a folder are saved there automatically. Empty folder = default save folder (" + main.S.Dir + ")."), 16, 10, 648, 34);
            int y = 50;
            foreach (Category c in main.S.Cats)
            {
                Label n = Lbl(c.Name, 16, y + 3, 90);
                n.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                TextBox d = new TextBox();
                d.SetBounds(110, y, 386, 24);
                d.Text = c.Dir;
                Controls.Add(d);
                Button pick = Btn(L.T("Pilih…", "Browse…"), 502, y - 2, 80, false);
                Button clear = Btn(L.T("Kosongkan", "Clear"), 586, y - 2, 78, false);
                TextBox e = new TextBox();
                e.SetBounds(110, y + 28, 554, 24);
                e.Text = c.Exts;
                Controls.Add(e);
                TextBox dd = d;
                pick.Click += delegate
                {
                    using (FolderBrowserDialog f = new FolderBrowserDialog())
                    {
                        f.SelectedPath = Directory.Exists(dd.Text) ? dd.Text : Main.S.Dir;
                        if (f.ShowDialog(this) == DialogResult.OK) dd.Text = f.SelectedPath;
                    }
                };
                clear.Click += delegate { dd.Text = ""; };
                dirs.Add(d); exts.Add(e);
                y += 62;
            }
            Button fill = Btn(L.T("Isi otomatis (subfolder)", "Fill in (subfolders)"), 16, ClientSize.Height - 44, 190, false);
            fill.Click += delegate
            {
                for (int i = 0; i < dirs.Count; i++)
                    if (dirs[i].Text.Trim().Length == 0) dirs[i].Text = Path.Combine(Main.S.Dir, Main.S.Cats[i].Name);
            };
            OkCancel(L.T("Simpan", "Save"), ClientSize.Height - 44);
        }

        protected override bool Check()
        {
            for (int i = 0; i < dirs.Count; i++)
            {
                string d = dirs[i].Text.Trim();
                if (d.Length > 0 && !Paths.IsLocal(d))
                {
                    MessageBox.Show(this, L.T("Pilih folder di komputer ini (bukan lokasi jaringan): ", "Choose a folder on this computer (not a network location): ") + Main.S.Cats[i].Name, Text);
                    return false;
                }
            }
            for (int i = 0; i < dirs.Count; i++)
            {
                Main.S.Cats[i].Dir = dirs[i].Text.Trim();
                string e = Regex.Replace(exts[i].Text.ToLowerInvariant(), @"[^a-z0-9,; ]", "");
                Main.S.Cats[i].Exts = Fmt.Clip(e, 1000);
            }
            Main.S.Save();
            return true;
        }
    }

    // ------------------------------------------------------------------ Cari torrent
    class SearchForm : BaseDialog
    {
        public List<string> Picked = new List<string>();
        TextBox q;
        ListView res;
        Label info;
        Button go;

        public SearchForm(MainForm main) : base(main, L.T("Cari torrent", "Search torrents"), 820, 520)
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(640, 400);
            q = new TextBox(); q.SetBounds(16, 16, 520, 26); q.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; Controls.Add(q);
            go = Btn(L.T("Cari", "Search"), 544, 14, 100, true); go.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            go.Click += delegate { Search(); };
            AcceptButton = go;
            Button srcb = Btn(L.T("Sumber…", "Sources…"), 652, 14, 152, false); srcb.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            srcb.Click += delegate
            {
                using (SourcesForm f = new SourcesForm(main)) f.ShowDialog(this);
                info.Text = SourcesForm.Summary(main.S);
            };
            info = Note(SourcesForm.Summary(main.S), 16, 48, 780, 20);
            info.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            res = new ListView();
            res.View = View.Details; res.FullRowSelect = true; res.CheckBoxes = false; res.HideSelection = false;
            res.SetBounds(16, 72, 788, 390);
            res.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            res.Columns.Add(L.T("Nama", "Name"), 420);
            res.Columns.Add(L.T("Ukuran", "Size"), 80, HorizontalAlignment.Right);
            res.Columns.Add("Seed", 60, HorizontalAlignment.Right);
            res.Columns.Add("Leech", 60, HorizontalAlignment.Right);
            res.Columns.Add(L.T("Sumber", "Source"), 140);
            res.DoubleClick += delegate { Pick(); };
            Controls.Add(res);
            Button add = Btn(L.T("Unduh yang dipilih", "Download selected"), 584, 472, 220, true);
            add.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            add.Click += delegate { Pick(); };
            Note(L.T("Unduh hanya konten yang legal. Alamat IP Anda terlihat oleh pengguna lain di torrent yang sama.",
                "Only download legal content. Your IP address is visible to other users of the same torrent."), 16, 478, 560, 34).Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        }

        void Search()
        {
            string text = q.Text.Trim();
            if (text.Length < 2) return;
            go.Enabled = false;
            info.Text = L.T("Mencari…", "Searching…");
            res.Items.Clear();
            List<object> srcs = SourcesForm.Build(Main.S, null);
            if (srcs.Count == 0)
            {
                go.Enabled = true;
                info.Text = L.T("Belum ada sumber yang aktif. Klik \"Sumber…\" lalu nyalakan Internet Archive atau tambah sumber Torznab.",
                    "No source is enabled. Click \"Sources…\" and enable Internet Archive or add a Torznab source.");
                return;
            }
            Dictionary<string, object> a = new Dictionary<string, object>();
            a["q"] = text;
            a["sources"] = srcs.ToArray();
            Main.Eng.Request("tsearch", a, 90000, delegate(Dictionary<string, object> r)
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (IsDisposed) return;
                    go.Enabled = true;
                    if (Json.Has(r, "error")) { info.Text = Json.Str(r, "error"); return; }
                    res.BeginUpdate();
                    foreach (object o in Json.Arr(r, "results"))
                    {
                        Dictionary<string, object> it = o as Dictionary<string, object>;
                        if (it == null) continue;
                        string link = Json.Str(it, "link");
                        if (!Regex.IsMatch(link, @"^(https?://|magnet:\?)", RegexOptions.IgnoreCase)) continue;
                        ListViewItem li = new ListViewItem(new string[] { Json.Str(it, "name"), Fmt.Size(Json.Num(it, "size")),
                            Json.Has(it, "seeders") ? Json.Str(it, "seeders") : "-", Json.Has(it, "leechers") ? Json.Str(it, "leechers") : "-",
                            Json.Str(it, "src").Length > 0 ? Json.Str(it, "src") : "Internet Archive" });
                        li.Tag = link;
                        res.Items.Add(li);
                    }
                    res.EndUpdate();
                    object[] errs = Json.Arr(r, "errors");
                    info.Text = string.Format(L.T("{0} hasil", "{0} results"), res.Items.Count) +
                        (errs.Length > 0 ? " · " + Fmt.Clip(string.Join(" | ", Array.ConvertAll<object, string>(errs, delegate(object x) { return Convert.ToString(x); })), 200) : "");
                }));
            });
        }

        void Pick()
        {
            foreach (ListViewItem it in res.SelectedItems) Picked.Add((string)it.Tag);
            if (Picked.Count > 0) Close();
        }
    }

    // ------------------------------------------------------------------ Sumber cari torrent (Internet Archive + Torznab)
    class SourcesForm : BaseDialog
    {
        List<TSource> work = new List<TSource>();
        CheckBox ia;
        ListView lv;
        TextBox name, url, key;
        Button eye, save, del, test;
        Label st;
        int editing = -1;
        bool filling;

        public static string Summary(Settings s)
        {
            List<string> on = new List<string>();
            if (s.TsIA) on.Add("Internet Archive");
            foreach (TSource t in s.TSources) if (t.On) on.Add(t.Name.Length > 0 ? t.Name : "Torznab");
            return on.Count == 0 ? L.T("Sumber: belum ada yang aktif", "Sources: none enabled")
                : L.T("Sumber: ", "Sources: ") + Fmt.Clip(string.Join(", ", on.ToArray()), 120);
        }

        // Daftar sumber untuk perintah "tsearch" mesin unduh. only != null: hanya sumber itu (untuk tombol Tes).
        public static List<object> Build(Settings s, TSource only)
        {
            List<object> srcs = new List<object>();
            if (only == null && s.TsIA)
            {
                Dictionary<string, object> a = new Dictionary<string, object>();
                a["type"] = "ia";
                srcs.Add(a);
            }
            List<TSource> list = new List<TSource>();
            if (only != null) list.Add(only); else foreach (TSource t in s.TSources) if (t.On) list.Add(t);
            foreach (TSource t in list)
            {
                if (!TSource.ValidUrl(t.Url)) continue;
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["type"] = "torznab"; d["url"] = t.Url; d["key"] = t.Key; d["name"] = t.Name.Length > 0 ? t.Name : "Torznab";
                srcs.Add(d);
            }
            return srcs;
        }

        public SourcesForm(MainForm main) : base(main, L.T("Sumber cari torrent", "Torrent search sources"), 660, 520)
        {
            foreach (TSource t in main.S.TSources) work.Add(t.Copy());
            int y = 12;
            ia = Chk(L.T("Internet Archive (konten legal / domain publik, tanpa pengaturan)", "Internet Archive (legal / public domain content, no setup)"), 16, y, 620, main.S.TsIA);
            y += 30;
            Lbl(string.Format(L.T("Sumber Torznab (Jackett / Prowlarr), maksimal {0}. Centang = dipakai saat mencari.", "Torznab sources (Jackett / Prowlarr), up to {0}. Checked = used when searching."), Settings.MaxTSources), 16, y, 628);
            y += 22;
            lv = new ListView();
            lv.View = View.Details; lv.FullRowSelect = true; lv.CheckBoxes = true; lv.HideSelection = false; lv.MultiSelect = false;
            lv.SetBounds(16, y, 628, 120);
            lv.Columns.Add(L.T("Nama", "Name"), 170);
            lv.Columns.Add(L.T("Alamat", "Address"), 430);
            lv.ItemChecked += delegate(object o, ItemCheckedEventArgs e)
            {
                if (filling) return;
                int i = e.Item.Index;
                if (i >= 0 && i < work.Count) work[i].On = e.Item.Checked;
            };
            lv.SelectedIndexChanged += delegate { Pick(); };
            Controls.Add(lv);
            y += 128;

            Lbl(L.T("Nama", "Name"), 16, y + 3, 110);
            name = new TextBox(); name.SetBounds(130, y, 200, 24); name.MaxLength = 40; Controls.Add(name);
            y += 30;
            Lbl(L.T("Alamat Torznab", "Torznab address"), 16, y + 3, 110);
            url = new TextBox(); url.SetBounds(130, y, 514, 24); url.MaxLength = 1000; Controls.Add(url);
            y += 30;
            Lbl("API key", 16, y + 3, 110);
            key = new TextBox(); key.SetBounds(130, y, 300, 24); key.MaxLength = 200; key.UseSystemPasswordChar = true; Controls.Add(key);
            eye = Btn(L.T("Lihat", "Show"), 436, y - 3, 80, false);
            eye.Click += delegate { key.UseSystemPasswordChar = !key.UseSystemPasswordChar; eye.Text = key.UseSystemPasswordChar ? L.T("Lihat", "Show") : L.T("Sembunyi", "Hide"); };
            y += 34;
            save = Btn(L.T("Tambah", "Add"), 130, y, 110, true);
            save.Click += delegate { SaveItem(); };
            Button fresh = Btn(L.T("Baru", "New"), 246, y, 80, false);
            fresh.Click += delegate { lv.SelectedItems.Clear(); Clear(); };
            del = Btn(L.T("Hapus", "Remove"), 332, y, 80, false);
            del.Click += delegate { Remove(); };
            test = Btn(L.T("Tes", "Test"), 418, y, 80, false);
            test.Click += delegate { Test(); };
            y += 36;
            st = Note("", 16, y, 628, 20);
            y += 24;
            Note(L.T("Cara mendapatkan alamat: pasang Jackett atau Prowlarr (gratis) di komputer ini, tambah indexer di sana, lalu salin alamat Torznab & API key-nya.\n" +
                "Jackett : http://127.0.0.1:9117/api/v2.0/indexers/all/results/torznab  (API key di pojok kanan atas halaman Jackett)\n" +
                "Prowlarr: http://127.0.0.1:9696/1/api  (angka = nomor indexer; API key di Settings > General)",
                "How to get an address: install Jackett or Prowlarr (free) on this computer, add indexers there, then copy the Torznab address & API key.\n" +
                "Jackett : http://127.0.0.1:9117/api/v2.0/indexers/all/results/torznab  (API key at the top right of the Jackett page)\n" +
                "Prowlarr: http://127.0.0.1:9696/1/api  (number = indexer id; API key in Settings > General)"), 16, y, 628, 66);
            y += 68;
            LinkLabel lj = new LinkLabel();
            lj.Text = L.T("Unduh Jackett (github.com/Jackett/Jackett)", "Get Jackett (github.com/Jackett/Jackett)");
            lj.SetBounds(16, y, 300, 20);
            lj.LinkClicked += delegate { try { Process.Start("https://github.com/Jackett/Jackett/releases/latest"); } catch (Exception) { } };
            Controls.Add(lj);
            LinkLabel lp = new LinkLabel();
            lp.Text = L.T("Unduh Prowlarr (prowlarr.com)", "Get Prowlarr (prowlarr.com)");
            lp.SetBounds(330, y, 300, 20);
            lp.LinkClicked += delegate { try { Process.Start("https://prowlarr.com/#downloads"); } catch (Exception) { } };
            Controls.Add(lp);
            Note(L.T("Unduh hanya konten yang legal.", "Only download legal content."), 16, ClientSize.Height - 40, 300, 20);
            OkCancel(L.T("Simpan", "Save"), ClientSize.Height - 46);
            Fill();
            Clear();
        }

        void Fill()
        {
            filling = true;
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (TSource t in work)
            {
                ListViewItem li = new ListViewItem(new string[] { t.Name.Length > 0 ? t.Name : "Torznab", t.Url });
                li.Checked = t.On;
                lv.Items.Add(li);
            }
            lv.EndUpdate();
            filling = false;
        }

        void Clear()
        {
            editing = -1;
            name.Text = ""; url.Text = ""; key.Text = "";
            save.Text = L.T("Tambah", "Add");
            del.Enabled = false;
            st.Text = work.Count >= Settings.MaxTSources ? L.T("Sudah maksimal. Hapus salah satu untuk menambah yang baru.", "Maximum reached. Remove one to add a new one.") : "";
        }

        void Pick()
        {
            if (lv.SelectedIndices.Count == 0) return;
            int i = lv.SelectedIndices[0];
            if (i < 0 || i >= work.Count) return;
            editing = i;
            name.Text = work[i].Name; url.Text = work[i].Url; key.Text = work[i].Key;
            save.Text = L.T("Simpan ubahan", "Update");
            del.Enabled = true;
            st.Text = "";
        }

        TSource FromFields()
        {
            string u = url.Text.Trim();
            if (!TSource.ValidUrl(u))
            {
                st.ForeColor = Main.Th.Err;
                st.Text = L.T("Alamat Torznab harus diawali http:// atau https://", "The Torznab address must start with http:// or https://");
                return null;
            }
            TSource t = new TSource();
            t.Name = Fmt.Clip(name.Text.Trim(), 40);
            if (t.Name.Length == 0) { try { t.Name = Fmt.Clip(new Uri(u).Host, 40); } catch (Exception) { t.Name = "Torznab"; } }
            t.Url = u; t.Key = key.Text.Trim();
            return t;
        }

        void SaveItem()
        {
            TSource t = FromFields();
            if (t == null) return;
            if (editing >= 0 && editing < work.Count) { t.On = work[editing].On; work[editing] = t; }
            else
            {
                if (work.Count >= Settings.MaxTSources) { st.ForeColor = Main.Th.Err; st.Text = L.T("Maksimal 5 sumber Torznab.", "At most 5 Torznab sources."); return; }
                work.Add(t);
            }
            Fill();
            Clear();
            st.ForeColor = Main.Th.Ok;
            st.Text = L.T("Tersimpan di daftar. Klik Simpan di bawah untuk memakainya.", "Added to the list. Click Save below to use it.");
        }

        void Remove()
        {
            if (editing < 0 || editing >= work.Count) return;
            work.RemoveAt(editing);
            Fill();
            Clear();
        }

        void Test()
        {
            TSource t = FromFields();
            if (t == null) return;
            test.Enabled = false;
            st.ForeColor = Main.Th.Muted;
            st.Text = L.T("Menguji sumber…", "Testing the source…");
            Dictionary<string, object> a = new Dictionary<string, object>();
            a["q"] = "ubuntu";
            a["sources"] = Build(Main.S, t).ToArray();
            Main.Eng.Request("tsearch", a, 60000, delegate(Dictionary<string, object> r)
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (IsDisposed) return;
                    test.Enabled = true;
                    object[] errs = Json.Arr(r, "errors");
                    if (Json.Has(r, "error") || errs.Length > 0)
                    {
                        st.ForeColor = Main.Th.Err;
                        st.Text = L.T("Gagal: ", "Failed: ") + Fmt.Clip(Json.Has(r, "error") ? Json.Str(r, "error") : Convert.ToString(errs[0]), 160);
                        return;
                    }
                    st.ForeColor = Main.Th.Ok;
                    st.Text = string.Format(L.T("Berhasil: {0} hasil untuk kata \"ubuntu\".", "OK: {0} results for \"ubuntu\"."), Json.Arr(r, "results").Length);
                }));
            });
        }

        protected override bool Check()
        {
            Main.S.TsIA = ia.Checked;
            Main.S.TSources = work;
            Main.S.Save();
            return true;
        }
    }

    // ------------------------------------------------------------------ Jendela progres satu unduhan (seperti IDM)
    class BarPanel : Panel
    {
        public double Pct;
        public Color Fore = Color.FromArgb(34, 170, 80), Back2 = Color.FromArgb(232, 232, 240);

        public BarPanel() { DoubleBuffered = true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Back2)) e.Graphics.FillRectangle(b, ClientRectangle);
            int w = (int)Math.Round(ClientSize.Width * Math.Max(0.0, Math.Min(100.0, Pct)) / 100.0);
            if (w > 0) using (SolidBrush f = new SolidBrush(Fore)) e.Graphics.FillRectangle(f, 0, 0, w, ClientSize.Height);
        }
    }

    class ProgressForm : BaseDialog
    {
        public readonly Job J;
        Label head, url, vStatus, vSize, vGot, vSpeed, vEta, vDir, pct, msg;
        BarPanel bar;
        Button bPause, bCancel, bOpen, bFolder, bHide;
        CheckBox autoClose;
        Timer closer;

        public ProgressForm(MainForm main, Job j) : base(main, L.T("Unduhan", "Download"), 580, 374)
        {
            J = j;
            ShowInTaskbar = true;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            head = Lbl("", 16, 12, 548);
            head.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            head.Height = 24;
            head.AutoEllipsis = true;
            url = Note("", 16, 36, 548, 20);
            url.AutoEllipsis = true;
            int y = 64;
            vStatus = Row(L.T("Status", "Status"), ref y);
            vSize = Row(L.T("Ukuran file", "File size"), ref y);
            vGot = Row(L.T("Terunduh", "Downloaded"), ref y);
            vSpeed = Row(L.T("Kecepatan", "Transfer rate"), ref y);
            vEta = Row(L.T("Sisa waktu", "Time left"), ref y);
            vDir = Row(L.T("Disimpan di", "Saved in"), ref y);
            y += 6;
            bar = new BarPanel();
            bar.SetBounds(16, y, 486, 18);
            Controls.Add(bar);
            pct = Lbl("", 506, y, 58);
            pct.TextAlign = ContentAlignment.MiddleRight;
            y += 26;
            msg = Note("", 16, y, 548, 66);   // pesan gagal bisa 4 baris (mis. petunjuk login X)
            msg.AutoEllipsis = true;
            y += 70;
            bPause = Btn(L.T("Jeda", "Pause"), 16, y, 110, false);
            bPause.Click += delegate
            {
                string a = J.Status == "running" ? "pause" : (J.Status == "error" || J.Status == "cancelled") ? "retry" : "resume";
                Main.JobAction(J, a);
            };
            bCancel = Btn(L.T("Batal", "Cancel"), 132, y, 100, false);
            bCancel.Click += delegate { Main.JobAction(J, "cancel"); };
            bOpen = Btn(L.T("Buka file", "Open file"), 16, y, 110, true);
            bOpen.Click += delegate { Main.JobAction(J, "openfile"); Close(); };
            bFolder = Btn(L.T("Buka folder", "Open folder"), 132, y, 110, false);
            bFolder.Click += delegate { Main.JobAction(J, "open"); Close(); };
            bHide = Btn(L.T("Sembunyikan", "Hide"), 464, y, 100, false);
            bHide.Click += delegate { Close(); };
            CancelButton = bHide;
            y += 40;
            autoClose = Chk(L.T("Tutup otomatis bila selesai", "Close automatically when done"), 16, y, 300, main.S.ProgAutoClose);
            autoClose.CheckedChanged += delegate { Main.S.ProgAutoClose = autoClose.Checked; Main.S.Save(); };
            LinkLabel all = new LinkLabel();
            all.Text = L.T("Buka daftar unduhan", "Open the download list");
            all.SetBounds(364, y + 2, 200, 20);
            all.TextAlign = ContentAlignment.MiddleRight;
            all.LinkClicked += delegate { Main.ShowMain(); };
            Controls.Add(all);
            closer = new Timer();
            closer.Interval = 2000;
            closer.Tick += delegate { closer.Stop(); if (!IsDisposed) Close(); };
            FormClosed += delegate { closer.Stop(); closer.Dispose(); };
        }

        Label Row(string k, ref int y)
        {
            Note(k, 16, y, 130, 20);
            Label v = Lbl("", 150, y, 414);
            v.AutoEllipsis = true;
            y += 22;
            return v;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Sync();
        }

        public void Sync()
        {
            if (IsDisposed) return;
            Job j = J;
            string t = j.Title.Length > 0 ? j.Title : j.Url;
            bool run = j.Status == "running";
            Text = (run && j.Pct > 0 ? ((int)Math.Floor(j.Pct)).ToString(CultureInfo.InvariantCulture) + "% " : "") + Fmt.Clip(t, 80) + " - SaveAll Desktop";
            head.Text = t;
            url.Text = j.AdSrc.Length > 0 ? j.AdSrc : j.Url;
            vStatus.Text = j.StatusText + (run && j.Phase.Length > 0 ? " · " + j.Phase : "");
            vStatus.ForeColor = j.Status == "error" ? Main.Th.Err : j.Status == "done" ? Main.Th.Ok : Main.Th.Text;
            vSize.Text = j.Size > 0 ? Fmt.Size(j.Size) : "-";
            vGot.Text = j.Got > 0 ? Fmt.Size(j.Got) : (j.Status == "done" && j.Size > 0 ? Fmt.Size(j.Size) : "-");
            vSpeed.Text = run && j.Speed.Length > 0 ? j.Speed : "-";
            vEta.Text = run && j.Eta.Length > 0 ? j.Eta : "-";
            vDir.Text = j.File.Length > 0 ? j.File : (j.Dir.Length > 0 ? j.Dir : Main.S.Dir);
            bar.Pct = j.Pct;
            bar.Fore = j.Status == "error" ? Main.Th.Err : j.Status == "paused" ? Color.FromArgb(234, 179, 8) : Main.Th.Bar;
            bar.Back2 = Main.Th.BarBack;
            bar.Invalidate();
            pct.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", j.Pct);
            msg.Text = j.Msg;
            msg.ForeColor = j.Status == "error" ? Main.Th.Err : Main.Th.Muted;
            bool done = j.Status == "done";
            bOpen.Visible = done;
            bFolder.Visible = done;
            bPause.Visible = !done;
            bCancel.Visible = !done && j.Status != "cancelled";
            bPause.Text = run ? L.T("Jeda", "Pause") : (j.Status == "error" || j.Status == "cancelled") ? L.T("Coba lagi", "Retry") : L.T("Lanjut", "Resume");
            // yt-dlp (video) tidak bisa dijeda; antre/pilih file belum bisa dilanjutkan
            bPause.Enabled = j.Status != "queued" && j.Status != "select" && !(run && j.Kind != "file" && j.Kind != "torrent");
            if (done && autoClose.Checked && !closer.Enabled) closer.Start();
        }
    }

    // ------------------------------------------------------------------ Tentang / changelog / bantuan
    class AboutForm : BaseDialog
    {
        public AboutForm(MainForm main) : base(main, L.T("Tentang", "About"), 640, 540)
        {
            PictureBox logo = new PictureBox();
            logo.Image = Icons.App().ToBitmap();
            logo.SizeMode = PictureBoxSizeMode.Zoom;
            logo.SetBounds(16, 14, 44, 44);
            Controls.Add(logo);
            Label n = Lbl("SaveAll Desktop", 70, 14, 400);
            n.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            n.Height = 30;
            Lbl("v" + AppInfo.Version + " · " + AppInfo.VariantLabel + " · " + AppInfo.Credit, 70, 44, 550);
            TabControl tabs = new TabControl();
            tabs.SetBounds(16, 72, 608, 410);
            tabs.TabPages.Add(Page(L.T("Changelog", "Changelog"), Changelog()));
            tabs.TabPages.Add(Page(L.T("Pintasan & bantuan", "Shortcuts & help"), Help()));
            tabs.TabPages.Add(Page(L.T("Mesin unduh", "Engine"), EngineText(main)));
            Controls.Add(tabs);
            Button ok = Btn("OK", 524, 494, 100, true);
            ok.DialogResult = DialogResult.OK;
            AcceptButton = ok;
            CancelButton = ok;
        }

        static TabPage Page(string title, string text)
        {
            TabPage p = new TabPage(title);
            TextBox t = new TextBox();
            t.Multiline = true; t.ReadOnly = true; t.ScrollBars = ScrollBars.Vertical; t.Dock = DockStyle.Fill;
            t.BorderStyle = BorderStyle.None;
            t.Text = text.Replace("\n", "\r\n");
            p.Controls.Add(t);
            return p;
        }

        static string Changelog()
        {
            string f = Path.Combine(Paths.AppDir, "CHANGELOG.txt");
            try { if (File.Exists(f)) return File.ReadAllText(f); } catch (Exception) { }
            return "v" + AppInfo.Version;
        }

        static string Help()
        {
            return L.T(
                "Ctrl+N\tTambah link\nCtrl+V\tTempel link dari clipboard\nSpasi\tJeda / lanjutkan\nF5\tCoba lagi\nDel\tHapus dari daftar\n" +
                "Ctrl+O\tBuka folder\nCtrl+F\tCari torrent\nCtrl+,\tPengaturan\nCtrl+A\tPilih semua\nF1\tBantuan ini\n\n" +
                "Cara pakai:\n- Salin link (video, file, Rapidgator, magnet). SaveAll menawarkan unduh lewat ikon di pojok kanan bawah.\n" +
                "- Atau klik Tambah link dan tempel banyak link sekaligus.\n- Seret link dari browser ke jendela SaveAll.\n" +
                "- Extension SaveAll di browser (tombol Download di atas video) memakai mesin unduh yang sama.\n" +
                "- Klik kanan unduhan torrent yang macet (0 peer) lalu pilih Kirim ke AllDebrid.",
                "Ctrl+N\tAdd links\nCtrl+V\tPaste links from the clipboard\nSpace\tPause / resume\nF5\tRetry\nDel\tRemove from the list\n" +
                "Ctrl+O\tOpen folder\nCtrl+F\tSearch torrents\nCtrl+,\tSettings\nCtrl+A\tSelect all\nF1\tThis help\n\n" +
                "How to use:\n- Copy a link (video, file, Rapidgator, magnet). SaveAll offers to download it from the tray icon.\n" +
                "- Or click Add links and paste many links at once.\n- Drag a link from the browser onto the SaveAll window.\n" +
                "- The SaveAll browser extension (Download button on videos) uses the same engine.\n" +
                "- Right-click a stuck torrent (0 peers) and choose Send to AllDebrid.");
        }

        static string EngineText(MainForm main)
        {
            return (main.HostInfo.Length > 0 ? main.HostInfo : L.T("Mesin unduh belum siap.", "The download engine is not ready yet.")) + "\n\n" +
                L.T("Folder aplikasi: ", "App folder: ") + Paths.AppDir + "\n" +
                L.T("Pengaturan: ", "Settings: ") + Paths.Config + "\n" +
                L.T("Data helper: ", "Helper data: ") + Paths.HelperData + "\n\n" +
                (AppInfo.Variant == "win7"
                    ? L.T("Versi Windows 7/8: memakai Python 3.8 dan yt-dlp versi terakhir untuk Python 3.8, tanpa Deno. Unduh YouTube terbatas atau tidak berfungsi; file, torrent, AllDebrid, gambar dan banyak situs video lain tetap bisa.",
                        "Windows 7/8 edition: uses Python 3.8 and the last yt-dlp for Python 3.8, without Deno. YouTube downloads are limited or may not work; files, torrents, AllDebrid, images and many other video sites still work.")
                    : L.T("Versi Windows 10/11: Python 3.12, yt-dlp terbaru, Deno, ffmpeg dan aria2.", "Windows 10/11 edition: Python 3.12, latest yt-dlp, Deno, ffmpeg and aria2.")) +
                (AppInfo.Variant == "win10" && AppInfo.IsOldWindows ? "\n\n" + L.T("PERINGATAN: Windows ini lebih lama dari Windows 10. Pasang versi Windows 7.", "WARNING: this Windows is older than Windows 10. Install the Windows 7 edition.") : "");
        }
    }

    // ------------------------------------------------------------------ Pasang extension browser
    class ExtensionForm : BaseDialog
    {
        List<AddonInfo> addons = Addons.All();
        List<CheckBox> picks = new List<CheckBox>();
        Panel step;
        Label stepTitle, stepPath, stepNote;
        Button stepCopy, stepNext;
        List<AddonInfo> queue = new List<AddonInfo>();
        int qi;

        public ExtensionForm(MainForm main) : base(main, L.T("Pasang add-on ke browser (SaveAll + ShieldAll + ReachAll)", "Add the add-ons to your browser (SaveAll + ShieldAll + ReachAll)"), 680, 720)
        {
            Lbl(L.T("Pilih add-on, lalu klik Pasang di baris browser Anda. Ketiganya ikut SaveAll Desktop dan diperbarui otomatis setiap SaveAll Desktop di-update.",
                "Pick the add-ons, then click Install on your browser's row. All three come with SaveAll Desktop and update automatically whenever SaveAll Desktop is updated."), 16, 12, 640).Height = 36;
            int y = 54;
            foreach (AddonInfo a in addons)
            {
                string sv = a.Version(false);
                CheckBox c = Chk(a.Name + "  v" + (sv.Length > 0 ? sv : "?"), 16, y, 170, sv.Length > 0);
                c.Enabled = sv.Length > 0;
                c.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                picks.Add(c);
                Note(a.Desc, 190, y + 3, 470, 20);
                y += 28;
            }
            y += 8;
            List<BrowserInfo> found = Browsers.Find();
            if (found.Count == 0) { Note(L.T("Tidak ada browser yang dikenali di komputer ini.", "No supported browser was found on this computer."), 16, y, 600, 20); y += 28; }
            foreach (BrowserInfo b in found)
            {
                BrowserInfo bi = b;
                Label n = Lbl(bi.Name, 16, y + 6, 170);
                n.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                Note(bi.Firefox ? L.T("Dari Firefox Add-ons (klik Add to Firefox di tiap add-on)", "From Firefox Add-ons (click Add to Firefox on each add-on)")
                    : L.T("Load unpacked, dipandu satu per satu", "Load unpacked, guided one by one"), 190, y + 6, 330, 20);
                Button go = Btn(L.T("Pasang", "Install"), 544, y, 110, true);
                go.Click += delegate { Open(bi); };
                y += 34;
            }
            y += 6;

            // Panel langkah demi langkah (muncul setelah Pasang diklik)
            step = new Panel();
            step.SetBounds(16, y, 640, 150);
            step.BorderStyle = BorderStyle.FixedSingle;
            step.Visible = false;
            Controls.Add(step);
            stepTitle = new Label(); stepTitle.SetBounds(10, 8, 618, 22); stepTitle.Font = new Font("Segoe UI", 10f, FontStyle.Bold); step.Controls.Add(stepTitle);
            stepPath = new Label(); stepPath.SetBounds(10, 32, 618, 20); stepPath.AutoEllipsis = true; step.Controls.Add(stepPath);
            stepNote = new Label(); stepNote.SetBounds(10, 54, 618, 56); step.Controls.Add(stepNote);
            stepCopy = new Button(); stepCopy.Text = L.T("Salin alamat lagi", "Copy address again"); stepCopy.SetBounds(10, 112, 150, 28); step.Controls.Add(stepCopy);
            stepCopy.Click += delegate { CopyCurrent(); };
            stepNext = new Button(); stepNext.SetBounds(468, 112, 160, 28); step.Controls.Add(stepNext);
            stepNext.Click += delegate { qi++; ShowStep(); };
            y += 158;

            Label how = Note(L.T(
                "Sekali saja di Chrome / Edge / Opera / Brave / Vivaldi:\n" +
                "  - Nyalakan \"Developer mode\" di halaman extension (pojok kanan atas).\n" +
                "  - Klik Remove pada add-on lama: GrabAll (nama lama SaveAll), dan SaveAll / ShieldAll / ReachAll dari folder lain.\n" +
                "  - Folder yang dipilih: " + Addons.Folder + "\\SaveAll, \\ShieldAll, \\ReachAll (bukan folder di Program Files).\n" +
                "  - Setelah semua terpasang, tutup browser sampai benar-benar keluar lalu buka lagi.\n" +
                "Update berikutnya otomatis: buka SaveAll Desktop versi baru, lalu tutup & buka lagi browser.",
                "Once in Chrome / Edge / Opera / Brave / Vivaldi:\n" +
                "  - Turn on \"Developer mode\" on the extensions page (top right).\n" +
                "  - Remove old add-ons: GrabAll (SaveAll's old name), and SaveAll / ShieldAll / ReachAll from other folders.\n" +
                "  - Folders to pick: " + Addons.Folder + "\\SaveAll, \\ShieldAll, \\ReachAll (not the Program Files folder).\n" +
                "  - When all are installed, close the browser completely and open it again.\n" +
                "Later updates are automatic: open the new SaveAll Desktop, then close & reopen the browser."), 16, y, 640, 120);
            how.Tag = null;
            Button folder = Btn(L.T("Buka folder add-on", "Open add-on folder"), 16, ClientSize.Height - 44, 170, false);
            folder.Click += delegate
            {
                Addons.SyncInstalled(true);
                try { Clipboard.SetText(Addons.Folder); } catch (Exception) { }
                try { Process.Start("explorer.exe", "\"" + Addons.Folder + "\""); } catch (Exception) { }
            };
            Button ok = Btn(L.T("Tutup", "Close"), ClientSize.Width - 118, ClientSize.Height - 44, 100, false);
            ok.DialogResult = DialogResult.OK;
            CancelButton = ok;
        }

        void OpenFolder(string d)
        {
            if (!Directory.Exists(d) || !File.Exists(Path.Combine(d, "manifest.json")))
            {
                MessageBox.Show(this, L.T("Folder add-on tidak ditemukan. Pasang ulang SaveAll Desktop.", "The add-on folder was not found. Reinstall SaveAll Desktop."), Text);
                return;
            }
            try { Clipboard.SetText(d); } catch (Exception) { }
            try { Process.Start("explorer.exe", "\"" + d + "\""); } catch (Exception) { }
        }

        void Open(BrowserInfo b)
        {
            try
            {
                if (b.Firefox)
                {
                    Process.Start(b.Exe, "\"" + b.ExtPage + "\"");
                    step.Visible = true;
                    stepTitle.Text = L.T("Firefox: halaman add-on Danny Lisandy terbuka", "Firefox: the Danny Lisandy add-ons page is open");
                    stepPath.Text = b.ExtPage;
                    stepNote.Text = L.T("Klik \"Add to Firefox\" pada SaveAll, ShieldAll dan ReachAll, lalu tutup & buka lagi Firefox. Firefox memperbarui sendiri dari Firefox Add-ons.",
                        "Click \"Add to Firefox\" on SaveAll, ShieldAll and ReachAll, then close & reopen Firefox. Firefox updates them itself from Firefox Add-ons.");
                    stepCopy.Visible = false;
                    stepNext.Visible = true;
                    stepNext.Text = L.T("Selesai", "Done");
                    queue.Clear(); qi = 0;
                    return;
                }
                queue.Clear();
                List<string> errs = new List<string>();
                for (int i = 0; i < addons.Count; i++)
                {
                    if (!picks[i].Checked) continue;
                    string e;
                    if (Addons.Sync(addons[i], true, out e)) queue.Add(addons[i]);
                    else errs.Add(addons[i].Name + ": " + e);
                }
                if (errs.Count > 0) MessageBox.Show(this, string.Join("\n", errs.ToArray()), Text);
                if (queue.Count == 0) return;
                ProcessStartInfo psi = new ProcessStartInfo(b.Exe, b.ExtPage);
                psi.UseShellExecute = false;
                Process.Start(psi);
                qi = 0;
                step.Visible = true;
                stepCopy.Visible = true;
                ShowStep();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("Browser tidak bisa dibuka: ", "Could not open the browser: ") + ex.Message + "\n\n" +
                    L.T("Buka sendiri alamat ini di browser: ", "Open this address in the browser yourself: ") + b.ExtPage, Text);
            }
        }

        void CopyCurrent()
        {
            if (qi < 0 || qi >= queue.Count) return;
            try { Clipboard.SetText(queue[qi].Dest); } catch (Exception) { }
        }

        void ShowStep()
        {
            if (qi >= queue.Count)
            {
                if (queue.Count == 0) { step.Visible = false; return; }
                stepTitle.Text = L.T("Selesai! Semua add-on sudah dipasang.", "Done! All add-ons are installed.");
                stepPath.Text = "";
                stepNote.Text = L.T("Tutup browser sampai benar-benar keluar (juga ikon di dekat jam), lalu buka lagi. Ikon SaveAll, ShieldAll dan ReachAll muncul di toolbar (klik ikon puzzle untuk menyematkannya).",
                    "Close the browser completely (also the icon near the clock), then open it again. The SaveAll, ShieldAll and ReachAll icons appear in the toolbar (click the puzzle icon to pin them).");
                stepCopy.Visible = false;
                stepNext.Visible = false;
                return;
            }
            AddonInfo a = queue[qi];
            CopyCurrent();
            stepCopy.Visible = true;
            stepNext.Visible = true;
            stepTitle.Text = string.Format(L.T("Add-on {0} dari {1}: {2}", "Add-on {0} of {1}: {2}"), qi + 1, queue.Count, a.Name);
            stepPath.Text = a.Dest;
            stepNote.Text = L.T("Di halaman extension browser klik \"Load unpacked\". Di jendela pilih folder: klik kolom alamat di atas, tekan Ctrl+V (alamat di atas sudah disalin), Enter, lalu \"Select Folder\". Sudah muncul di daftar? Klik tombol di kanan.",
                "On the browser's extensions page click \"Load unpacked\". In the folder window click the address bar, press Ctrl+V (the address above is copied), Enter, then \"Select Folder\". Shows up in the list? Click the button on the right.");
            stepNext.Text = qi + 1 < queue.Count ? L.T("Berikutnya »", "Next »") : L.T("Selesai", "Finish");
        }
    }
}
