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
    // ListView tanpa kedip saat progres diperbarui
    class BufferedListView : ListView
    {
        public BufferedListView()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
    }

    class MainForm : Form
    {
        public Settings S;
        public Engine Eng = new Engine();
        public Theme Th;
        readonly List<Job> jobs;
        readonly Dictionary<string, ListViewItem> rows = new Dictionary<string, ListViewItem>();
        ToolStrip tools;
        ListView list;
        Label detail, badge, creditLbl;
        StatusStrip status;
        ToolStripStatusLabel stEngine, stTotal;
        ComboBox filter;
        NotifyIcon tray;
        ContextMenuStrip rowMenu, trayMenu;
        Dictionary<string, ProgressForm> progs = new Dictionary<string, ProgressForm>();
        ToolStripMenuItem trayClip;
        Timer saveTimer, clipTimer, uiTimer;
        bool dirty, quitting, startHidden;
        string lastClip = "", hostInfo = "";
        HashSet<string> adDomains;
        Font headFont;
        DateTime adDomainsAt = DateTime.MinValue;
        static readonly Regex LinkRe = new Regex(@"(https?://[^\s""'<>]{4,2000}|magnet:\?[^\s""'<>]{10,4000})", RegexOptions.IgnoreCase);
        static readonly Regex FileExt = new Regex(@"\.(zip|rar|7z|tar|gz|bz2|xz|iso|img|exe|msi|apk|dmg|pdf|epub|docx?|xlsx?|pptx?|mp3|flac|wav|m4a|aac|ogg|mp4|mkv|avi|mov|wmv|webm|m4v|ts|jpe?g|png|gif|webp|bmp|srt|ass|bin|dat)$", RegexOptions.IgnoreCase);
        static readonly string[] VideoSites = { "youtube.com", "youtu.be", "tiktok.com", "instagram.com", "facebook.com", "fb.watch", "x.com", "twitter.com",
            "vimeo.com", "dailymotion.com", "twitch.tv", "soundcloud.com", "bilibili.com", "reddit.com", "threads.net", "threads.com", "pinterest.com" };

        public MainForm(Settings s, bool hidden)
        {
            S = s;
            startHidden = hidden;
            L.En = S.Lang == "en";
            Th = Theme.Make(S.Theme == "dark");
            jobs = JobStore.Load();
            Text = AppInfo.Title;
            Icon = Icons.App();
            MinimumSize = new Size(760, 420);
            Size = new Size(1040, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            KeyPreview = true;
            AllowDrop = true;
            Build();
            ApplyTheme();
            foreach (Job j in jobs) AddRow(j);
            RefreshTotals();
            Eng.Message += delegate(Dictionary<string, object> m) { if (IsHandleCreated) BeginInvoke(new MsgHandler(OnEngineMessage), m); };
            Eng.Stopped += delegate(object o, EventArgs e) { if (IsHandleCreated && !quitting) BeginInvoke(new MethodInvoker(OnEngineStopped)); };
            Load += delegate(object o, EventArgs e) { StartEngine(); };
            Shown += delegate(object o, EventArgs e) { if (startHidden) Hide(); };
        }

        // ------------------------------------------------------------------ tampilan
        void Build()
        {
            Panel head = new Panel();
            head.Dock = DockStyle.Top;
            head.Height = 46;
            head.Tag = "panel";
            head.Padding = new Padding(12, 8, 12, 8);
            PictureBox logo = new PictureBox();
            logo.Image = Icons.App().ToBitmap();
            logo.SizeMode = PictureBoxSizeMode.Zoom;
            logo.SetBounds(12, 8, 30, 30);
            Label name = new Label();
            name.Text = "SaveAll Desktop";
            name.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            name.AutoSize = true;
            name.Location = new Point(48, 10);
            badge = new Label();
            badge.Text = "v" + AppInfo.Version + " · " + AppInfo.VariantLabel;
            badge.AutoSize = true;
            badge.ForeColor = Color.White;
            badge.Padding = new Padding(6, 2, 6, 2);
            badge.Cursor = Cursors.Hand;
            badge.Click += delegate(object o, EventArgs e) { ShowAbout(); };
            creditLbl = new Label();
            creditLbl.Text = AppInfo.Credit;
            creditLbl.Tag = "muted";
            creditLbl.AutoSize = true;
            creditLbl.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            head.Controls.Add(logo);
            head.Controls.Add(name);
            head.Controls.Add(badge);
            head.Controls.Add(creditLbl);
            head.Layout += delegate(object o, LayoutEventArgs e)
            {
                badge.Location = new Point(name.Right + 8, 15);
                creditLbl.Location = new Point(head.Width - creditLbl.Width - 12, 15);
            };

            tools = new ToolStrip();
            tools.GripStyle = ToolStripGripStyle.Hidden;
            tools.ImageScalingSize = new Size(16, 16);
            tools.Padding = new Padding(8, 2, 8, 2);
            AddTool("add", L.T("Tambah link", "Add links"), L.T("Tambah satu atau banyak link (Ctrl+N)", "Add one or many links (Ctrl+N)"), delegate { ShowAdd(""); }, true);
            tools.Items.Add(new ToolStripSeparator());
            AddTool("play", L.T("Lanjut", "Resume"), L.T("Lanjutkan / mulai (Spasi)", "Resume / start (Space)"), delegate { ForSelected("resume"); }, false);
            AddTool("pause", L.T("Jeda", "Pause"), L.T("Jeda (Spasi)", "Pause (Space)"), delegate { ForSelected("pause"); }, false);
            AddTool("stop", L.T("Batal", "Cancel"), L.T("Batalkan unduhan", "Cancel the download"), delegate { ForSelected("cancel"); }, false);
            AddTool("retry", L.T("Coba lagi", "Retry"), L.T("Coba lagi (F5)", "Retry (F5)"), delegate { ForSelected("retry"); }, false);
            AddTool("trash", L.T("Hapus", "Delete"), L.T("Hapus dari daftar (Del)", "Remove from the list (Del)"), delegate { ForSelected("delete"); }, false);
            tools.Items.Add(new ToolStripSeparator());
            AddTool("folder", L.T("Buka folder", "Open folder"), L.T("Buka folder file (Ctrl+O)", "Open the file's folder (Ctrl+O)"), delegate { ForSelected("open"); }, false);
            AddTool("search", L.T("Cari torrent", "Search torrents"), L.T("Cari torrent (Ctrl+F)", "Search torrents (Ctrl+F)"), delegate { ShowSearch(); }, false);
            AddTool("ext", L.T("Extension browser", "Browser extension"), L.T("Pasang extension SaveAll di Chrome, Edge, Opera, Firefox", "Install the SaveAll extension in Chrome, Edge, Opera, Firefox"), delegate { ShowExtensions(); }, false);
            AddTool("gear", L.T("Pengaturan", "Settings"), L.T("Pengaturan (Ctrl+,)", "Settings (Ctrl+,)"), delegate { ShowSettings(); }, false);
            AddTool("info", L.T("Tentang", "About"), L.T("Tentang, changelog & bantuan (F1)", "About, changelog & help (F1)"), delegate { ShowAbout(); }, false);
            ToolStripControlHost fh = new ToolStripControlHost(filter = new ComboBox());
            filter.DropDownStyle = ComboBoxStyle.DropDownList;
            filter.Width = 170;
            filter.Items.AddRange(new object[] { L.T("Semua", "All"), L.T("Sedang berjalan", "Active"), L.T("Selesai", "Done"), L.T("Gagal", "Failed") });
            foreach (Category c in S.Cats) filter.Items.Add(L.T("Kategori: ", "Category: ") + c.Name);   // seperti IDM
            filter.SelectedIndex = 0;
            filter.SelectedIndexChanged += delegate(object o, EventArgs e) { Rebuild(); };
            fh.Alignment = ToolStripItemAlignment.Right;
            tools.Items.Add(fh);

            list = new BufferedListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.BorderStyle = BorderStyle.None;
            list.OwnerDraw = true;
            list.Columns.Add(L.T("Nama file", "File name"), 330);
            list.Columns.Add(L.T("Jenis", "Type"), 70);
            list.Columns.Add(L.T("Ukuran", "Size"), 80, HorizontalAlignment.Right);
            list.Columns.Add(L.T("Progres", "Progress"), 130);
            list.Columns.Add(L.T("Kecepatan", "Speed"), 85, HorizontalAlignment.Right);
            list.Columns.Add(L.T("Sisa", "Left"), 65, HorizontalAlignment.Right);
            list.Columns.Add(L.T("Status", "Status"), 160);
            list.Columns.Add(L.T("Disimpan di", "Saved in"), 220);
            list.DrawColumnHeader += DrawHeader;
            list.DrawItem += delegate(object o, DrawListViewItemEventArgs e) { };
            list.DrawSubItem += DrawCell;
            list.SelectedIndexChanged += delegate(object o, EventArgs e) { ShowDetail(); };
            list.DoubleClick += delegate(object o, EventArgs e)
            {
                if (list.SelectedItems.Count == 1)
                {
                    Job dj = (Job)list.SelectedItems[0].Tag;
                    if (dj.Status != "done") { ShowProgress(dj); return; }       // belum selesai: buka jendela progres
                }
                ForSelected("openfile");
            };
            list.MouseUp += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Right && list.SelectedItems.Count > 0) rowMenu.Show(list, e.Location); };

            rowMenu = new ContextMenuStrip();
            AddMenu(rowMenu, L.T("Jendela progres", "Progress window"), "progress");
            AddMenu(rowMenu, L.T("Buka file", "Open file"), "openfile");
            AddMenu(rowMenu, L.T("Buka folder", "Open folder"), "open");
            rowMenu.Items.Add(new ToolStripSeparator());
            AddMenu(rowMenu, L.T("Lanjut", "Resume"), "resume");
            AddMenu(rowMenu, L.T("Jeda", "Pause"), "pause");
            AddMenu(rowMenu, L.T("Coba lagi", "Retry"), "retry");
            AddMenu(rowMenu, L.T("Kirim ke AllDebrid", "Send to AllDebrid"), "todebrid");
            AddMenu(rowMenu, L.T("Batal", "Cancel"), "cancel");
            rowMenu.Items.Add(new ToolStripSeparator());
            AddMenu(rowMenu, L.T("Salin link", "Copy link"), "copy");
            AddMenu(rowMenu, L.T("Hapus dari daftar", "Remove from the list"), "delete");

            detail = new Label();
            detail.Dock = DockStyle.Bottom;
            detail.Height = 40;
            detail.Padding = new Padding(10, 4, 10, 4);
            detail.Tag = "panel";
            detail.AutoEllipsis = true;
            detail.UseMnemonic = false;

            status = new StatusStrip();
            stEngine = new ToolStripStatusLabel(L.T("Menyalakan mesin unduh…", "Starting the download engine…"));
            stEngine.Spring = true;
            stEngine.TextAlign = ContentAlignment.MiddleLeft;
            stTotal = new ToolStripStatusLabel("");
            status.Items.Add(stEngine);
            status.Items.Add(stTotal);

            Controls.Add(list);
            Controls.Add(detail);
            Controls.Add(tools);
            Controls.Add(head);
            Controls.Add(status);

            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add(L.T("Buka SaveAll Desktop", "Open SaveAll Desktop"), null, delegate { ShowMain(); });
            trayMenu.Items.Add(L.T("Tambah link…", "Add links…"), null, delegate { ShowMain(); ShowAdd(""); });
            trayClip = new ToolStripMenuItem(L.T("Pantau clipboard", "Watch clipboard"));
            trayClip.Checked = S.Clipboard;
            trayClip.Click += delegate { S.Clipboard = !S.Clipboard; trayClip.Checked = S.Clipboard; S.Save(); };
            trayMenu.Items.Add(trayClip);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(L.T("Keluar", "Exit"), null, delegate { Quit(); });
            tray = new NotifyIcon();
            tray.Icon = Icon;
            tray.Text = "SaveAll Desktop v" + AppInfo.Version;
            tray.ContextMenuStrip = trayMenu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ShowMain(); };
            tray.BalloonTipClicked += delegate
            {
                string t = tray.Tag as string;
                tray.Tag = null;
                if (!string.IsNullOrEmpty(t)) { ShowMain(); ShowAdd(t); }
            };

            saveTimer = new Timer();
            saveTimer.Interval = 2000;
            saveTimer.Tick += delegate { if (dirty) { dirty = false; JobStore.Save(jobs); } };
            saveTimer.Start();
            clipTimer = new Timer();
            clipTimer.Interval = 1200;
            clipTimer.Tick += delegate { CheckClipboard(); };
            clipTimer.Start();
            uiTimer = new Timer();
            uiTimer.Interval = 30 * 60 * 1000;
            uiTimer.Tick += delegate { LoadAdDomains(false); };
            uiTimer.Start();

            DragEnter += delegate(object o, DragEventArgs e) { if (e.Data.GetDataPresent(DataFormats.Text) || e.Data.GetDataPresent("UniformResourceLocator")) e.Effect = DragDropEffects.Copy; };
            DragDrop += delegate(object o, DragEventArgs e)
            {
                string t = e.Data.GetData(DataFormats.Text) as string;
                if (!string.IsNullOrEmpty(t)) ShowAdd(t);
            };
        }

        void AddTool(string icon, string text, string tip, EventHandler click, bool bold)
        {
            ToolStripButton b = new ToolStripButton(text, Icons.Make(icon, icon == "add" ? Color.White : Th.Accent2, 16), click);
            b.ToolTipText = tip;
            b.Tag = icon;
            b.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            if (bold)
            {
                b.Font = new Font(Font, FontStyle.Bold);
                b.BackColor = Th.Accent2;
                b.ForeColor = Color.White;
            }
            tools.Items.Add(b);
        }

        void AddMenu(ContextMenuStrip m, string text, string action)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(text);
            it.Tag = action;
            it.Click += delegate { ForSelected(action); };
            m.Items.Add(it);
        }

        public void ApplyTheme()
        {
            Th = Theme.Make(S.Theme == "dark");
            Th.Apply(this);
            badge.BackColor = Th.Accent2;
            badge.ForeColor = Color.White;
            tools.Renderer = new ToolStripProfessionalRenderer(new ThemeColors(Th));
            status.Renderer = new ToolStripProfessionalRenderer(new ThemeColors(Th));
            rowMenu.Renderer = new ToolStripProfessionalRenderer(new ThemeColors(Th));
            trayMenu.Renderer = new ToolStripProfessionalRenderer(new ThemeColors(Th));
            rowMenu.ForeColor = Th.Text; trayMenu.ForeColor = Th.Text;
            foreach (ToolStripItem it in tools.Items)
            {
                ToolStripButton b = it as ToolStripButton;
                if (b == null) continue;
                string ic = b.Tag as string;
                if (ic == "add") { b.BackColor = Th.Accent2; b.ForeColor = Color.White; }
                else { b.ForeColor = Th.Text; b.Image = Icons.Make(ic, Th.Dark ? Color.FromArgb(196, 181, 253) : Th.Accent2, 16); }
            }
            list.BackColor = Th.Back;
            list.ForeColor = Th.Text;
            list.Invalidate();
        }

        void DrawHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (SolidBrush bg = new SolidBrush(Th.Panel)) e.Graphics.FillRectangle(bg, e.Bounds);
            using (Pen p = new Pen(Th.Line)) e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                (e.Header.TextAlign == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left);
            Rectangle r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height);
            if (headFont == null) headFont = new Font(Font, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, headFont, r, Th.Muted, f);
        }

        void DrawCell(object sender, DrawListViewSubItemEventArgs e)
        {
            Job j = e.Item.Tag as Job;
            bool sel = e.Item.Selected;
            Color back = sel ? Th.Select : (e.ItemIndex % 2 == 1 ? Th.Panel : Th.Back);
            using (SolidBrush bg = new SolidBrush(back)) e.Graphics.FillRectangle(bg, e.Bounds);
            if (j == null) return;
            Rectangle r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height);
            if (e.ColumnIndex == 3)
            {
                Rectangle bar = new Rectangle(r.X, r.Y + r.Height / 2 - 6, r.Width, 12);
                using (SolidBrush b = new SolidBrush(Th.BarBack)) e.Graphics.FillRectangle(b, bar);
                int w = (int)(bar.Width * Math.Max(0, Math.Min(100, j.Pct)) / 100.0);
                Color c = j.Status == "error" ? Th.Err : j.Status == "paused" ? Color.FromArgb(234, 179, 8) : Th.Bar;
                if (w > 0) using (SolidBrush b = new SolidBrush(c)) e.Graphics.FillRectangle(b, bar.X, bar.Y, w, bar.Height);
                TextRenderer.DrawText(e.Graphics, j.Pct.ToString("0.0", CultureInfo.InvariantCulture) + "%", Font, bar,
                    w > bar.Width / 2 ? Color.White : Th.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }
            Color fc = sel ? Th.SelectText : Th.Text;
            if (e.ColumnIndex == 6) fc = j.Status == "error" ? Th.Err : j.Status == "done" ? Th.Ok : (sel ? Th.SelectText : Th.Muted);
            if (e.ColumnIndex == 1 || e.ColumnIndex == 7) fc = sel ? Th.SelectText : Th.Muted;
            TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine |
                (list.Columns[e.ColumnIndex].TextAlign == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, r, fc, f);
        }

        bool InFilter(Job j)
        {
            switch (filter.SelectedIndex)
            {
                case 1: return j.Status == "running" || j.Status == "queued" || j.Status == "paused" || j.Status == "select";
                case 2: return j.Status == "done";
                case 3: return j.Status == "error" || j.Status == "cancelled";
            }
            int ci = filter.SelectedIndex - 4;
            if (ci >= 0 && ci < S.Cats.Count) return j.Category == S.Cats[ci].Id;
            return true;
        }

        void AddRow(Job j)
        {
            if (!InFilter(j)) return;
            ListViewItem it = new ListViewItem(new string[] { "", "", "", "", "", "", "", "" });
            it.Tag = j;
            rows[j.Id] = it;
            Fill(it, j);
            list.Items.Insert(0, it);
        }

        void Rebuild()
        {
            list.BeginUpdate();
            list.Items.Clear();
            rows.Clear();
            for (int i = 0; i < jobs.Count; i++) AddRow(jobs[i]);   // yang terbaru di atas
            list.EndUpdate();
        }

        void Fill(ListViewItem it, Job j)
        {
            string title = j.Title.Length > 0 ? j.Title : j.Url;
            it.SubItems[0].Text = title;
            it.SubItems[1].Text = j.KindText;
            it.SubItems[2].Text = j.Size > 0 ? Fmt.Size(j.Size) : "";
            it.SubItems[3].Text = "";
            it.SubItems[4].Text = j.Status == "running" ? j.Speed : "";
            it.SubItems[5].Text = j.Status == "running" ? j.Eta : "";
            it.SubItems[6].Text = j.StatusText;
            it.SubItems[7].Text = j.Dir.Length > 0 ? j.Dir : S.Dir;
        }

        void Upd(Job j)
        {
            dirty = true;
            ListViewItem it;
            if (rows.TryGetValue(j.Id, out it))
            {
                if (!InFilter(j)) { list.Items.Remove(it); rows.Remove(j.Id); }
                else { Fill(it, j); list.Invalidate(it.Bounds); }
            }
            else AddRow(j);
            if (list.SelectedItems.Count == 1 && list.SelectedItems[0].Tag == j) ShowDetail();
            ProgressForm pf;
            if (progs.TryGetValue(j.Id, out pf) && !pf.IsDisposed) pf.Sync();
            RefreshTotals();
        }

        void ShowDetail()
        {
            if (list.SelectedItems.Count != 1) { detail.Text = ""; return; }
            Job j = (Job)list.SelectedItems[0].Tag;
            string where = j.File.Length > 0 ? j.File : (j.Dir.Length > 0 ? j.Dir : S.Dir);
            string msg = j.Msg.Length > 0 ? j.Msg : (j.Phase.Length > 0 ? j.Phase : "");
            detail.Text = (j.AdSrc.Length > 0 ? j.AdSrc : j.Url) + "\n" + (msg.Length > 0 ? msg + "  ·  " : "") + where;
            detail.ForeColor = j.Status == "error" ? Th.Err : Th.Text;
        }

        void RefreshTotals()
        {
            int run = 0, done = 0, fail = 0;
            foreach (Job j in jobs)
            {
                if (j.Status == "running" || j.Status == "select") run++;
                else if (j.Status == "done") done++;
                else if (j.Status == "error") fail++;
            }
            stTotal.Text = string.Format(L.T("{0} berjalan · {1} selesai · {2} gagal", "{0} active · {1} done · {2} failed"), run, done, fail);
            tray.Text = Fmt.Clip("SaveAll Desktop v" + AppInfo.Version + (run > 0 ? " · " + run + L.T(" berjalan", " active") : ""), 63);
        }

        // ------------------------------------------------------------------ mesin unduh
        void StartEngine()
        {
            string err;
            NativeHost.Register(out err);                 // helper untuk extension SaveAll di browser
            if (!Eng.Start())
            {
                stEngine.Text = L.T("Mesin unduh gagal dinyalakan: ", "The download engine failed to start: ") + Eng.LastError;
                return;
            }
            Dictionary<string, object> cfg = new Dictionary<string, object>();
            cfg["doh"] = S.Doh;
            Eng.Request("config", cfg, 15000, delegate(Dictionary<string, object> r) { });
            Ping();
            LoadAdDomains(false);
            Schedule();
            System.Threading.Thread at = new System.Threading.Thread(delegate() { Addons.SyncInstalled(); });
            at.IsBackground = true;                      // perbarui ShieldAll & ReachAll yang sudah terpasang
            at.Start();
            if (!S.ExtTipShown && !startHidden && !extOpen)       // pertama kali dibuka: tawarkan pasang extension browser
            {
                S.ExtTipShown = true;
                S.Save();
                BeginInvoke(new MethodInvoker(delegate { ShowExtensions(); }));
            }
        }

        public void Ping()
        {
            Eng.Request("ping", null, 60000, delegate(Dictionary<string, object> r)
            {
                if (!IsHandleCreated) return;
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (Json.Has(r, "error")) { stEngine.Text = L.T("Mesin unduh: ", "Download engine: ") + Json.Str(r, "error"); return; }
                    hostInfo = string.Format("Helper v{0} · yt-dlp {1} · ffmpeg {2} · aria2 {3} · Deno {4} · Python {5}",
                        Json.Str(r, "host_version"), Json.Str(r, "ytdlp").Length > 0 ? Json.Str(r, "ytdlp") : "-",
                        Json.Bool(r, "ffmpeg") ? "OK" : "-", Json.Bool(r, "aria2") ? "OK" : "-",
                        Json.Bool(r, "deno") ? "OK" : "-", Json.Str(r, "python"));
                    stEngine.Text = L.T("Siap", "Ready") + " · " + hostInfo;
                    if (S.Dir.Length == 0) S.Dir = Json.Str(r, "default_dir");
                }));
            });
        }

        public string HostInfo { get { return hostInfo; } }

        void OnEngineStopped()
        {
            stEngine.Text = L.T("Mesin unduh berhenti. Klik Lanjut untuk menyalakan lagi.", "The download engine stopped. Click Resume to start it again.");
            foreach (Job j in jobs)
                if (j.Active) { j.Status = j.Meta.Length > 0 ? "paused" : "error"; j.Msg = L.T("Mesin unduh berhenti.", "The download engine stopped."); Upd(j); }
        }

        Job Find(string id)
        {
            foreach (Job j in jobs) if (j.Id == id) return j;
            return null;
        }

        void OnEngineMessage(Dictionary<string, object> m)
        {
            string type = Json.Str(m, "type");
            Job j = Find(Json.Str(m, "id"));
            if (j == null) return;
            switch (type)
            {
                case "progress":
                    if (j.Status != "running" && j.Status != "select") return;
                    j.Status = "running";
                    j.Pct = Json.Num(m, "pct");
                    j.Speed = Json.Str(m, "speed");
                    j.Eta = Json.Str(m, "eta");
                    j.Phase = Json.Str(m, "phase");
                    if (Json.Num(m, "size") > 0) j.Size = (long)Json.Num(m, "size");
                    if (Json.Num(m, "got") > 0) j.Got = (long)Json.Num(m, "got");
                    string vt = Json.Str(m, "title");
                    if (vt.Length > 0 && j.Kind == "download" && j.Title != vt) { j.Title = Fmt.Clip(vt, 200); dirty = true; }   // judul asli video
                    break;
                case "started":
                    j.File = Json.Str(m, "file");
                    j.Meta = Json.Str(m, "meta");
                    if (Json.Num(m, "size") > 0) j.Size = (long)Json.Num(m, "size");
                    if (Json.Str(m, "name").Length > 0) j.Title = Json.Str(m, "name");
                    else if (j.File.Length > 0 && j.Kind == "file") j.Title = SafeName(j.File);
                    break;
                case "magnet":
                    if (Json.Str(m, "url").Length > 0) j.Url = Json.Str(m, "url");
                    break;
                case "tfiles":
                    j.Status = "select";
                    if (Json.Str(m, "name").Length > 0) j.Title = Json.Str(m, "name");
                    Upd(j);
                    AskTorrentFiles(j, m);
                    return;
                case "paused":
                    j.Status = "paused";
                    j.Meta = Json.Str(m, "meta");
                    j.Speed = ""; j.Eta = "";
                    if (Json.Has(m, "pct")) j.Pct = Json.Num(m, "pct");
                    break;
                case "done":
                    j.Status = "done";
                    j.Pct = 100;
                    j.Speed = ""; j.Eta = ""; j.Phase = "";
                    j.File = Json.Str(m, "file");
                    j.Msg = Json.Str(m, "warning");
                    if (Json.Num(m, "size") > 0) j.Size = (long)Json.Num(m, "size");
                    if (j.File.Length > 0 && (j.Kind == "file" || (j.Kind == "download" && File.Exists(j.File)))) j.Title = SafeName(j.File);
                    Balloon(L.T("Selesai", "Done"), j.Title.Length > 0 ? j.Title : j.Url, null);
                    break;
                case "error":
                    string msg = Json.Str(m, "msg");
                    // Mode otomatis: situs yang tidak dikenali yt-dlp dicoba sebagai unduhan file biasa
                    if (j.Kind == "download" && j.Mode == "auto" && Regex.IsMatch(msg, "Unsupported URL|tidak didukung|not supported", RegexOptions.IgnoreCase))
                    {
                        j.Kind = "file";
                        j.Status = "queued";
                        j.Msg = "";
                        Upd(j);
                        Schedule();
                        return;
                    }
                    // Link AllDebrid yang servernya diam/macet: buka ulang link aslinya (dapat server baru), maks. 2x
                    if (j.AdSrc.Length > 0 && j.AutoRetry < 2 && j.Meta.Length == 0 &&
                        Regex.IsMatch(msg, "tidak menjawab|tidak ada data masuk|timed out|time out", RegexOptions.IgnoreCase))
                    {
                        j.AutoRetry++;
                        j.Url = j.AdSrc;
                        j.Status = "queued";
                        j.Pct = 0;
                        j.Msg = string.Format(L.T("Server macet, dicoba ulang otomatis ({0}/2)…", "Server stalled, retrying automatically ({0}/2)…"), j.AutoRetry);
                        Upd(j);
                        Schedule();
                        return;
                    }
                    j.Status = "error";
                    j.Msg = msg;
                    j.Speed = ""; j.Eta = "";
                    break;
                case "cancelled":
                    j.Status = "cancelled";
                    j.Speed = ""; j.Eta = ""; j.Meta = "";
                    break;
                case "debrid_up":
                    if (Json.Str(m, "name").Length > 0) j.Title = Json.Str(m, "name");
                    if (Json.Num(m, "size") > 0) j.Size = (long)Json.Num(m, "size");
                    j.Phase = L.T("Diterima AllDebrid…", "Accepted by AllDebrid…");
                    break;
                case "debrid_dup":
                    j.Status = "cancelled";
                    j.Msg = L.T("Torrent ini sudah sedang diunduh lewat AllDebrid.", "This torrent is already being downloaded via AllDebrid.");
                    break;
                case "debrid_done":
                    DebridDone(j, m);
                    break;
                default:
                    return;
            }
            Upd(j);
            if (j.Status != "running" && j.Status != "select") Schedule();
        }

        void DebridDone(Job j, Dictionary<string, object> m)
        {
            j.Status = "done";
            j.Pct = 100;
            j.Speed = ""; j.Eta = ""; j.Phase = "";
            int n = 0;
            string baseDir = j.Dir.Length > 0 ? j.Dir : S.Dir;
            foreach (object o in Json.Arr(m, "files"))
            {
                Dictionary<string, object> f = o as Dictionary<string, object>;
                if (f == null) continue;
                string url = Json.Str(f, "url");
                string sub = Json.Str(f, "sub");
                if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || sub.Contains("..")) continue;
                Job k = new Job();
                k.Kind = "file";
                k.Url = url;
                k.Title = Json.Str(f, "name");
                k.Size = (long)Json.Num(f, "size");
                k.Dir = sub.Length > 0 ? Path.Combine(baseDir, sub.Replace('/', '\\')) : baseDir;
                k.AdSrc = j.AdSrc.Length > 0 ? j.AdSrc : j.Url;
                k.Mode = "file";
                jobs.Add(k);
                AddRow(k);
                n++;
            }
            j.Msg = string.Format(L.T("Selesai di AllDebrid. {0} file diunduh ke komputer.", "Finished at AllDebrid. {0} file(s) are being downloaded."), n);
        }

        void AskTorrentFiles(Job j, Dictionary<string, object> m)
        {
            List<int> sel = null;
            if (S.AskTorrent)
            {
                if (!Visible) ShowMain();
                using (TorrentFilesForm f = new TorrentFilesForm(this, j.Title, Json.Arr(m, "files")))
                {
                    if (f.ShowDialog(this) == DialogResult.OK) sel = f.Selected;
                }
            }
            else
            {
                sel = new List<int>();
                foreach (object o in Json.Arr(m, "files"))
                {
                    Dictionary<string, object> f = o as Dictionary<string, object>;
                    if (f != null) sel.Add((int)Json.Num(f, "i"));
                }
            }
            if (sel == null || sel.Count == 0) { Act(j, "cancel"); return; }
            j.Status = "running";
            Upd(j);
            Dictionary<string, object> a = new Dictionary<string, object>();
            a["id"] = j.Id;
            a["sel"] = sel.ToArray();
            Eng.Request("tselect", a, 30000, delegate(Dictionary<string, object> r) { });
        }

        // ------------------------------------------------------------------ antrean
        void Schedule()
        {
            int running = 0;
            foreach (Job j in jobs) if (j.Active) running++;
            foreach (Job j in jobs)
            {
                if (running >= S.MaxParallel) break;
                if (j.Status != "queued") continue;
                running++;
                StartJob(j, false);
            }
            RefreshTotals();
        }

        void StartJob(Job j, bool resume)
        {
            j.Status = "running";
            j.Msg = "";
            j.Phase = L.T("Memulai…", "Starting…");
            Upd(j);
            if (j.Kind == "file" && j.AdSrc.Length > 0 && !resume && (j.Url == j.AdSrc || j.Url.Length == 0))
            {
                Unlock(j);                       // link file hosting: buka lewat AllDebrid dulu
                return;
            }
            Dictionary<string, object> m = new Dictionary<string, object>();
            m["cmd"] = j.Kind;
            m["id"] = j.Id;
            m["url"] = j.Url;
            m["dir"] = j.Dir.Length > 0 ? j.Dir : S.Dir;
            if (j.Kind == "file")
            {
                m["conns"] = S.Conns;
                if (j.Title.Length > 0 && j.AdSrc.Length > 0) m["filename"] = j.Title;
                m["headers"] = new Dictionary<string, object>();
            }
            else if (j.Kind == "download")
            {
                m["preset"] = j.Preset;
                m["playlist"] = j.Playlist;
            }
            else if (j.Kind == "torrent")
            {
                m["seed"] = S.Seed;
                m["ask"] = true;
                m["headers"] = new Dictionary<string, object>();
            }
            else if (j.Kind == "debrid")
            {
                if (!Settings.ValidKey(S.AdKey)) { Fail(j, L.T("Isi API key AllDebrid dulu di Pengaturan.", "Enter the AllDebrid API key in Settings first.")); return; }
                m["apikey"] = S.AdKey;
            }
            if (j.TFile.Length > 0 && (j.Kind == "torrent" || j.Kind == "debrid")) m["tfile"] = j.TFile;
            if (j.Extra != null)
            {
                foreach (KeyValuePair<string, object> kv in j.Extra)
                {
                    if (kv.Key == "headers" && (j.Kind == "file" || j.Kind == "torrent" || j.Kind == "download")) m["headers"] = kv.Value;
                    else if (kv.Key == "cookies" && j.Kind == "download") m["cookies"] = kv.Value;
                    else if ((kv.Key == "subs" || kv.Key == "thumb" || kv.Key == "subLangs") && j.Kind == "download") m[kv.Key] = kv.Value;
                    else if (kv.Key == "filename" && j.Kind == "file" && j.AdSrc.Length == 0) m["filename"] = kv.Value;
                }
            }
            if (resume && j.Meta.Length > 0 && (j.Kind == "file" || j.Kind == "torrent")) m["resume_meta"] = j.Meta;
            if (!Eng.Send(m)) Fail(j, L.T("Mesin unduh tidak berjalan: ", "The download engine is not running: ") + Eng.LastError);
        }

        void Fail(Job j, string msg)
        {
            j.Status = "error";
            j.Msg = msg;
            j.Speed = ""; j.Eta = "";
            Upd(j);
            Schedule();
        }

        void Unlock(Job j)
        {
            j.Phase = L.T("Membuka link lewat AllDebrid…", "Opening the link via AllDebrid…");
            Upd(j);
            Dictionary<string, object> a = new Dictionary<string, object>();
            a["apikey"] = S.AdKey;
            a["url"] = j.AdSrc;
            Eng.Request("adunlock", a, 400000, delegate(Dictionary<string, object> r)
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (j.Status != "running") return;
                    string url = Json.Str(r, "url");
                    if (Json.Has(r, "error") || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        Fail(j, "AllDebrid: " + (Json.Has(r, "error") ? Json.Str(r, "error") : L.T("tidak memberi link unduhan.", "gave no download link.")));
                        return;
                    }
                    j.Url = url;
                    if (Json.Str(r, "filename").Length > 0) j.Title = Json.Str(r, "filename");
                    if (Json.Num(r, "size") > 0) j.Size = (long)Json.Num(r, "size");
                    StartJob(j, true);
                }));
            });
        }

        // ------------------------------------------------------------------ menambah link
        public void AddLinks(List<string> links, string mode, string preset, string dir, bool viaAd)
        {
            AddLinks(links, mode, preset, dir, viaAd, "auto", false);
        }

        // cat: "auto" = sesuai jenis file, "none" = tanpa kategori, selain itu id kategori.
        // dirFixed: folder dipilih sendiri di dialog (tidak diganti folder kategori).
        public void AddLinks(List<string> links, string mode, string preset, string dir, bool viaAd, string cat, bool dirFixed)
        {
            int added = 0;
            Job last = null;
            foreach (string raw in links)
            {
                string u = raw.Trim();
                if (u.Length < 8 || u.Length > 4000) continue;
                if (!Regex.IsMatch(u, @"^(https?://|magnet:\?)", RegexOptions.IgnoreCase)) continue;
                Job j = new Job();
                j.Url = u;
                j.Dir = dir;
                j.Mode = mode;
                j.Preset = preset;
                bool isTorrent = u.StartsWith("magnet:", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(PathOf(u), @"\.torrent$", RegexOptions.IgnoreCase) || mode == "torrent";
                string host = HostOf(u);
                if (isTorrent)
                {
                    j.Kind = (viaAd || S.TorrentViaAd) && Settings.ValidKey(S.AdKey) ? "debrid" : "torrent";
                    j.Title = TitleOfMagnet(u);
                }
                else if (mode != "video" && mode != "audio" && S.HostersViaAd && Settings.ValidKey(S.AdKey) && IsAdHost(host))
                {
                    j.Kind = "file";
                    j.AdSrc = u;
                }
                else if (mode == "file" || (mode == "auto" && FileExt.IsMatch(PathOf(u)) && !IsVideoSite(host)))
                {
                    j.Kind = "file";
                }
                else
                {
                    j.Kind = "download";
                    if (mode == "audio" && preset != "m4a") j.Preset = "mp3";
                }
                if (j.Title.Length == 0) j.Title = Fmt.Clip(SafeName(PathOf(u)), 200);
                j.Category = cat == "none" ? "" : cat == "auto" ? S.CatFor(j.Title, j.Kind, mode) : cat;
                if (!dirFixed) j.Dir = S.DirFor(j.Category);
                jobs.Add(j);
                AddRow(j);
                last = j;
                added++;
            }
            dirty = true;
            if (added > 0) Schedule();
            if (added == 1 && S.ProgressWin) ShowProgress(last);
        }

        // Unduhan yang dikirim extension SaveAll di browser (seperti IDM): langsung masuk daftar, tanpa dialog
        static readonly string[] ExtraKeys = { "headers", "cookies", "subs", "thumb", "subLangs", "filename" };

        void AddFromExtension(Dictionary<string, object> d)
        {
            object[] items = Json.Arr(d, "items");
            if (items == null) return;
            int added = 0;
            string first = "";
            Job last = null;
            foreach (object o in items)
            {
                if (added >= 100) break;
                Dictionary<string, object> it = o as Dictionary<string, object>;
                if (it == null) continue;
                string kind = Json.Str(it, "kind");
                string u = Json.Str(it, "url").Trim();
                string tdata = Json.Str(it, "tdata");
                if (kind != "file" && kind != "download" && kind != "torrent") continue;
                bool okUrl = u.Length >= 8 && u.Length <= 8192 && Regex.IsMatch(u, @"^(https?://|magnet:\?)", RegexOptions.IgnoreCase);
                if (!okUrl && !(kind == "torrent" && tdata.Length > 0)) continue;
                if (!okUrl) u = "";
                Job j = new Job();
                j.Url = u;
                j.Mode = kind == "download" ? "video" : kind;
                string dir = Json.Str(it, "dir");
                j.Dir = Paths.IsLocal(dir) && dir.IndexOf("..", StringComparison.Ordinal) < 0 ? dir : "";
                string title = Json.Str(it, "title");
                if (kind == "torrent")
                {
                    if (tdata.Length > 0)
                    {
                        j.TFile = SaveTorrent(j.Id, tdata);
                        if (j.TFile.Length == 0) continue;
                    }
                    j.Kind = (Json.Bool(it, "viaAd") || S.TorrentViaAd) && Settings.ValidKey(S.AdKey) ? "debrid" : "torrent";
                    if (title.Length == 0 && u.Length > 0) title = TitleOfMagnet(u);
                }
                else if (kind == "file")
                {
                    j.Kind = "file";
                    if (S.HostersViaAd && Settings.ValidKey(S.AdKey) && u.Length > 0 && IsAdHost(HostOf(u))) j.AdSrc = u;
                    string fn = Json.Str(it, "filename");
                    if (fn.Length > 0) title = fn;
                }
                else
                {
                    j.Kind = "download";
                    string pr = Json.Str(it, "preset");
                    if (Regex.IsMatch(pr, @"^[a-z0-9_]{1,20}$")) j.Preset = pr;
                    j.Playlist = Json.Bool(it, "playlist");
                }
                foreach (string k in ExtraKeys)
                {
                    if (!Json.Has(it, k)) continue;
                    if (j.Extra == null) j.Extra = new Dictionary<string, object>();
                    j.Extra[k] = it[k];
                }
                if (Json.Has(it, "referer") && Json.Str(it, "referer").StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    if (j.Extra == null) j.Extra = new Dictionary<string, object>();
                    Dictionary<string, object> h = j.Extra.ContainsKey("headers") ? j.Extra["headers"] as Dictionary<string, object> : null;
                    if (h == null) { h = new Dictionary<string, object>(); j.Extra["headers"] = h; }
                    if (!h.ContainsKey("Referer") || Convert.ToString(h["Referer"]).Length == 0) h["Referer"] = Json.Str(it, "referer");
                }
                if (title.Length == 0) title = SafeName(PathOf(u));
                j.Title = Fmt.Clip(title.Length > 0 ? title : "torrent", 200);
                j.Category = S.CatFor(j.Title, j.Kind, j.Mode);
                if (j.Dir.Length == 0) j.Dir = S.DirFor(j.Category);   // folder dari browser (dipilih/otomatis) didahulukan
                jobs.Add(j);
                AddRow(j);
                if (added == 0) first = j.Title;
                last = j;
                added++;
            }
            if (added == 0) return;
            dirty = true;
            Schedule();
            if (added == 1 && S.ProgressWin) { ShowProgress(last); return; }     // seperti IDM: jendela progres langsung muncul
            Balloon(L.T("Ditambahkan dari browser", "Added from the browser"),
                added == 1 ? first : string.Format(L.T("{0} unduhan", "{0} downloads"), added), null);
        }

        static string SaveTorrent(string id, string b64)
        {
            try
            {
                byte[] data = Convert.FromBase64String(b64);
                if (data.Length < 20 || data.Length > 20 * 1024 * 1024 || data[0] != (byte)'d') return "";
                string dir = Path.Combine(Paths.Config, "torrents");
                Directory.CreateDirectory(dir);
                string p = Path.Combine(dir, Regex.Replace(id, "[^0-9a-zA-Z]", "") + ".torrent");
                File.WriteAllBytes(p, data);
                return p;
            }
            catch (Exception) { return ""; }
        }

        static string SafeName(string p)
        {
            try
            {
                string s = p ?? "";
                int i = Math.Max(s.LastIndexOf('/'), s.LastIndexOf('\\'));
                s = i >= 0 ? s.Substring(i + 1) : s;
                return Uri.UnescapeDataString(s);
            }
            catch (Exception) { return ""; }
        }

        static string PathOf(string u)
        {
            try { return new Uri(u).AbsolutePath; }
            catch (Exception) { return ""; }
        }

        static string HostOf(string u)
        {
            try
            {
                string h = new Uri(u).Host.ToLowerInvariant();
                return h.StartsWith("www.") ? h.Substring(4) : h;
            }
            catch (Exception) { return ""; }
        }

        static string TitleOfMagnet(string u)
        {
            Match m = Regex.Match(u, @"[?&]dn=([^&]+)", RegexOptions.IgnoreCase);
            if (!m.Success) return "";
            try { return Fmt.Clip(Uri.UnescapeDataString(m.Groups[1].Value.Replace('+', ' ')), 200); }
            catch (Exception) { return ""; }
        }

        static bool IsVideoSite(string h)
        {
            foreach (string s in VideoSites) if (h == s || h.EndsWith("." + s)) return true;
            return false;
        }

        bool IsAdHost(string h)
        {
            if (adDomains == null || h.Length == 0 || IsVideoSite(h)) return false;
            for (string d = h; d.Contains("."); d = d.Substring(d.IndexOf('.') + 1))
                if (adDomains.Contains(d)) return true;
            return false;
        }

        public void LoadAdDomains(bool force)
        {
            if (!Settings.ValidKey(S.AdKey) || !S.HostersViaAd) return;
            if (!force && adDomains != null && (DateTime.Now - adDomainsAt).TotalHours < 24) return;
            Dictionary<string, object> a = new Dictionary<string, object>();
            a["apikey"] = S.AdKey;
            Eng.Request("adhosts", a, 40000, delegate(Dictionary<string, object> r)
            {
                if (Json.Has(r, "error")) return;
                HashSet<string> set = new HashSet<string>();
                foreach (object o in Json.Arr(r, "domains"))
                {
                    string d = Convert.ToString(o, CultureInfo.InvariantCulture);
                    if (Regex.IsMatch(d, @"^[a-z0-9.-]{3,80}$") && !IsVideoSite(d)) set.Add(d);
                }
                BeginInvoke(new MethodInvoker(delegate { adDomains = set; adDomainsAt = DateTime.Now; }));
            });
        }

        // ------------------------------------------------------------------ aksi
        void ForSelected(string action)
        {
            List<Job> sel = new List<Job>();
            foreach (ListViewItem it in list.SelectedItems) sel.Add((Job)it.Tag);
            if (sel.Count == 0) return;
            if (action == "delete" && sel.Count > 1 &&
                MessageBox.Show(this, string.Format(L.T("Hapus {0} unduhan dari daftar?", "Remove {0} downloads from the list?"), sel.Count),
                    "SaveAll Desktop", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (action == "progress") { ShowProgress(sel[0]); return; }
            if (action == "copy")
            {
                List<string> u = new List<string>();
                foreach (Job j in sel) u.Add(j.AdSrc.Length > 0 ? j.AdSrc : j.Url);
                try { Clipboard.SetText(string.Join("\r\n", u.ToArray())); lastClip = Clipboard.GetText(); } catch (Exception) { }
                return;
            }
            foreach (Job j in sel) Act(j, action);
            Schedule();
        }

        void Act(Job j, string action)
        {
            Dictionary<string, object> m;
            switch (action)
            {
                case "resume":
                    if (j.Status == "paused") StartJob(j, true);
                    else if (j.Status == "error" || j.Status == "cancelled") { j.Status = "queued"; Upd(j); }
                    break;
                case "retry":
                    if (j.Active) return;
                    if (j.AdSrc.Length > 0) j.Url = j.AdSrc;     // link AllDebrid kedaluwarsa: buka ulang dari link aslinya
                    j.Status = "queued"; j.Pct = 0; j.Msg = ""; j.Meta = "";
                    Upd(j);
                    break;
                case "pause":
                    if (j.Status != "running" || (j.Kind != "file" && j.Kind != "torrent")) return;
                    m = new Dictionary<string, object>();
                    m["cmd"] = "pause"; m["id"] = j.Id;
                    Eng.Send(m);
                    break;
                case "cancel":
                    if (j.Status == "done") return;
                    if (j.Status == "queued" || j.Status == "error") { j.Status = "cancelled"; Upd(j); return; }
                    m = new Dictionary<string, object>();
                    m["cmd"] = "cancel"; m["id"] = j.Id;
                    if (j.Meta.Length > 0) m["meta"] = j.Meta;
                    Eng.Send(m);
                    if (j.Status == "paused") { j.Status = "cancelled"; j.Meta = ""; Upd(j); }
                    break;
                case "todebrid":
                    if (j.Kind != "torrent" || j.Status == "done") return;
                    if (!Settings.ValidKey(S.AdKey)) { MessageBox.Show(this, L.T("Isi API key AllDebrid dulu di Pengaturan.", "Enter the AllDebrid API key in Settings first."), "SaveAll Desktop"); return; }
                    if (j.Active)
                    {
                        m = new Dictionary<string, object>();
                        m["cmd"] = "cancel"; m["id"] = j.Id;
                        Eng.Send(m);
                    }
                    Job k = new Job();
                    k.Kind = "debrid"; k.Url = j.Url; k.Title = j.Title; k.Dir = j.Dir; k.Mode = "torrent";
                    jobs.Remove(j);
                    RemoveRow(j);
                    jobs.Add(k);
                    AddRow(k);
                    break;
                case "delete":
                    if (j.Active || j.Status == "paused")
                    {
                        m = new Dictionary<string, object>();
                        m["cmd"] = "cancel"; m["id"] = j.Id;
                        if (j.Meta.Length > 0) m["meta"] = j.Meta;
                        Eng.Send(m);
                    }
                    jobs.Remove(j);
                    RemoveRow(j);
                    CloseProgress(j);
                    dirty = true;
                    RefreshTotals();
                    break;
                case "open":
                case "openfile":
                    OpenPath(j, action == "openfile");
                    break;
            }
        }

        // ------------------------------------------------------------------ jendela progres per unduhan (seperti IDM)
        public void ShowProgress(Job j)
        {
            if (j == null || !jobs.Contains(j)) return;
            ProgressForm f;
            if (progs.TryGetValue(j.Id, out f) && !f.IsDisposed)
            {
                if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal;
                f.Activate();
                return;
            }
            if (progs.Count >= 8) return;                                   // jangan menumpuk terlalu banyak jendela
            int n = progs.Count;
            f = new ProgressForm(this, j);
            string id = j.Id;
            progs[id] = f;
            f.FormClosed += delegate { progs.Remove(id); };
            f.Show();
            f.Location = new Point(f.Location.X + 26 * n, f.Location.Y + 26 * n);
            // Dikirim dari browser: tampil di depan sebentar, lalu kembali normal (tidak selalu di atas)
            f.TopMost = true;
            f.Activate();
            ProgressForm ff = f;
            Timer t = new Timer();
            t.Interval = 1500;
            t.Tick += delegate { t.Stop(); t.Dispose(); if (!ff.IsDisposed) ff.TopMost = false; };
            t.Start();
        }

        void CloseProgress(Job j)
        {
            ProgressForm f;
            if (progs.TryGetValue(j.Id, out f) && !f.IsDisposed) f.Close();
        }

        // Tombol di jendela progres
        public void JobAction(Job j, string action)
        {
            if (!jobs.Contains(j)) return;
            Act(j, action);
            Schedule();
        }

        void RemoveRow(Job j)
        {
            ListViewItem it;
            if (rows.TryGetValue(j.Id, out it)) { list.Items.Remove(it); rows.Remove(j.Id); }
        }

        void OpenPath(Job j, bool file)
        {
            string p = j.File;
            string dir = j.Dir.Length > 0 ? j.Dir : S.Dir;
            try
            {
                if (file && j.Status == "done" && File.Exists(p) && Paths.IsLocal(p))
                {
                    // File unduhan tidak dijalankan otomatis: .exe/.bat dll. hanya ditunjukkan di folder
                    if (Regex.IsMatch(p, @"\.(exe|msi|bat|cmd|com|scr|ps1|vbs|js|jar|lnk|reg|hta)$", RegexOptions.IgnoreCase))
                        Process.Start("explorer.exe", "/select,\"" + p + "\"");
                    else Process.Start(p);
                    return;
                }
                if (File.Exists(p) && Paths.IsLocal(p)) { Process.Start("explorer.exe", "/select,\"" + p + "\""); return; }
                if (Directory.Exists(p) && Paths.IsLocal(p)) { Process.Start("explorer.exe", "\"" + p + "\""); return; }
                if (Directory.Exists(dir) && Paths.IsLocal(dir)) Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "SaveAll Desktop"); }
        }

        // ------------------------------------------------------------------ clipboard & tray
        void CheckClipboard()
        {
            if (!S.Clipboard) return;
            string t;
            try { t = Clipboard.ContainsText() ? Clipboard.GetText() : ""; }
            catch (Exception) { return; }
            if (t == null || t == lastClip || t.Length > 20000) return;
            lastClip = t;
            MatchCollection mc = LinkRe.Matches(t);
            if (mc.Count == 0) return;
            string first = mc[0].Value;
            if (!first.StartsWith("magnet:", StringComparison.OrdinalIgnoreCase) && !FileExt.IsMatch(PathOf(first)) && !IsVideoSite(HostOf(first)) && !IsAdHost(HostOf(first)))
                return;                                              // hanya link yang jelas bisa diunduh
            tray.Tag = t;
            Balloon(L.T("Link disalin", "Link copied"), Fmt.Clip(first, 120) + "\n" + L.T("Klik di sini untuk mengunduh dengan SaveAll.", "Click here to download it with SaveAll."), t);
        }

        void Balloon(string title, string text, string tag)
        {
            if (tag == null) tray.Tag = null;
            tray.BalloonTipTitle = title;
            tray.BalloonTipText = Fmt.Clip(text, 250);
            tray.ShowBalloonTip(5000);
        }

        public void ShowMain()
        {
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        // Pesan dari instance kedua (mis. "SaveAll.exe <link>" atau dibuka lagi)
        public void FromOtherInstance(string text)
        {
            if (text == null) return;
            string t = text.Trim();
            if (t.StartsWith("{"))
            {
                Dictionary<string, object> d = null;
                try { d = Json.Read(t); } catch (Exception) { }
                if (d != null && Json.Str(d, "type") == "jobs") { AddFromExtension(d); return; }
            }
            ShowMain();
            if (t == "--guide")                      // dari installer: tampilkan panduan pasang add-on ke browser
            {
                S.ExtTipShown = true;
                S.Save();
                ShowExtensions();
                return;
            }
            if (t.Length > 0 && t != "--show" && t != "--tray") ShowAdd(t);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Control && e.KeyCode == Keys.N) { ShowAdd(""); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.V && !(ActiveControl is TextBox))
            {
                string t = "";
                try { t = Clipboard.GetText(); } catch (Exception) { }
                ShowAdd(t); e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.O) { ForSelected("open"); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.F) { ShowSearch(); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.Oemcomma) { ShowSettings(); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.A) { foreach (ListViewItem it in list.Items) it.Selected = true; e.Handled = true; }
            else if (e.KeyCode == Keys.Delete && list.Focused) { ForSelected("delete"); e.Handled = true; }
            else if (e.KeyCode == Keys.F5) { ForSelected("retry"); e.Handled = true; }
            else if (e.KeyCode == Keys.F1) { ShowAbout(); e.Handled = true; }
            else if (e.KeyCode == Keys.Space && list.Focused && list.SelectedItems.Count > 0)
            {
                Job j = (Job)list.SelectedItems[0].Tag;
                ForSelected(j.Status == "running" ? "pause" : "resume");
                e.Handled = true;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!quitting && S.CloseToTray && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                Balloon("SaveAll Desktop", L.T("SaveAll tetap berjalan di sini (ikon di pojok kanan bawah).", "SaveAll keeps running here (icon at the bottom right)."), null);
                return;
            }
            if (!quitting && e.CloseReason != CloseReason.UserClosing)
            {
                // Windows dimatikan / logoff: jeda semua tanpa bertanya, simpan, lalu tutup
                quitting = true;
                PauseAllAndSave();
                tray.Visible = false;
                Eng.Stop();
                base.OnFormClosing(e);
                return;
            }
            if (!quitting) { e.Cancel = true; Quit(); return; }
            base.OnFormClosing(e);
        }

        public void Quit()
        {
            int active = 0;
            foreach (Job j in jobs) if (j.Active) active++;
            if (active > 0 && Visible &&
                MessageBox.Show(this, string.Format(L.T("{0} unduhan masih berjalan. Jeda semua lalu keluar?", "{0} downloads are still running. Pause all and exit?"), active),
                    "SaveAll Desktop", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            quitting = true;
            PauseAllAndSave();
            tray.Visible = false;
            Eng.Stop();
            BeginInvoke(new MethodInvoker(delegate { Application.Exit(); }));   // keluar setelah event penutupan selesai
        }

        void PauseAllAndSave()
        {
            int active = 0;
            foreach (Job j in jobs)
            {
                if (!j.Active) continue;
                active++;
                Dictionary<string, object> m = new Dictionary<string, object>();
                m["cmd"] = j.Kind == "file" || j.Kind == "torrent" ? "pause" : "cancel";
                m["id"] = j.Id;
                Eng.Send(m);
                j.Status = j.Kind == "file" || j.Kind == "torrent" ? "paused" : "queued";
            }
            if (active > 0) System.Threading.Thread.Sleep(1500);   // beri waktu helper menyimpan data jeda
            JobStore.Save(jobs);
        }

        // ------------------------------------------------------------------ dialog
        public void ShowAdd(string text)
        {
            using (AddForm f = new AddForm(this, text))
            {
                if (f.ShowDialog(this) == DialogResult.OK) AddLinks(f.Links, f.Mode, f.Preset, f.Folder, f.ViaAd, f.Cat, f.DirFixed);
            }
        }

        void ShowSettings()
        {
            using (SettingsForm f = new SettingsForm(this))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
            }
            L.En = S.Lang == "en";
            S.Save();
            ApplyTheme();
            trayClip.Checked = S.Clipboard;
            Dictionary<string, object> cfg = new Dictionary<string, object>();
            cfg["doh"] = S.Doh;
            Eng.Request("config", cfg, 15000, delegate(Dictionary<string, object> r) { });
            LoadAdDomains(true);
            Schedule();
            list.Invalidate();
        }

        void ShowSearch()
        {
            using (SearchForm f = new SearchForm(this))
            {
                f.ShowDialog(this);
                if (f.Picked.Count > 0) AddLinks(f.Picked, "torrent", "best", S.Dir, false, "auto", false);
            }
        }

        bool extOpen;

        public void ShowExtensions()
        {
            if (extOpen) return;                     // jangan tampil dua kali (pertama kali dibuka + dari installer)
            extOpen = true;
            try { using (ExtensionForm f = new ExtensionForm(this)) f.ShowDialog(this); }
            finally { extOpen = false; }
        }

        void ShowAbout()
        {
            using (AboutForm f = new AboutForm(this)) f.ShowDialog(this);
        }
    }
}
