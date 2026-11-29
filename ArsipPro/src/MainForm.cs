using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ArsipPro
{
    class FolderNode
    {
        public string Path = "";
        public List<string> SubDirs = new List<string>();
        public List<ArchiveEntry> Files = new List<ArchiveEntry>();
        public ArchiveEntry DirEntry;
        public long TotalSize, TotalPacked;
        public DateTime Modified = DateTime.MinValue;
    }

    class ParentArchive
    {
        public string Path, Password, Folder;
    }

    public class MainForm : Form
    {
        // ---- state ----
        string archivePath;
        string password = "";
        ArchiveListing listing;
        Dictionary<string, FolderNode> folders = new Dictionary<string, FolderNode>(StringComparer.OrdinalIgnoreCase);
        string currentFolder = "";
        Stack<ParentArchive> parents = new Stack<ParentArchive>();
        bool navigatingTree;

        // ---- UI ----
        MenuStrip menu;
        ToolStrip tools;
        Panel header, addressBar, welcome;
        Label lblApp, lblBadge, lblCredit;
        TextBox txtPath, txtSearch;
        Button btnUp;
        SplitContainer split;
        TreeView tree;
        ListView list;
        ImageList icons = new ImageList();
        StatusStrip status;
        ToolStripStatusLabel stLeft, stRight;
        ListBox recentBox;
        ContextMenuStrip listMenu;
        int sortColumn = 0;
        bool sortAsc = true;
        List<ToolStripItem> needArchive = new List<ToolStripItem>();
        List<ToolStripItem> needWritable = new List<ToolStripItem>();

        public MainForm(string openPath)
        {
            Text = AppInfo.TitleWithVersion;
            Font = new Font("Segoe UI", 9f);
            Size = new Size(Settings.GetInt("WinW", 1060), Settings.GetInt("WinH", 680));
            MinimumSize = new Size(760, 480);
            StartPosition = FormStartPosition.CenterScreen;
            if (Settings.GetBool("WinMax", false)) WindowState = FormWindowState.Maximized;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            AllowDrop = true;
            KeyPreview = true;

            icons.ColorDepth = ColorDepth.Depth32Bit;
            icons.ImageSize = new Size(16, 16);

            BuildMenu();
            BuildToolbar();
            BuildHeader();
            BuildBody();
            BuildStatus();

            // urutan dock: yang ditambahkan terakhir berada paling atas
            Controls.Add(split);
            Controls.Add(welcome);
            Controls.Add(addressBar);
            Controls.Add(tools);
            Controls.Add(header);
            Controls.Add(menu);
            Controls.Add(status);
            MainMenuStrip = menu;

            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;

            ApplyTheme();
            ShowWelcome(true);
            UpdateCommands();
            if (!Engine.SevenZipAvailable)
            {
                Shown += delegate
                {
                    MessageBox.Show(this, "Komponen 7-Zip (folder 7zip\\7z.exe dan 7z.dll) tidak ditemukan.\r\n" +
                        "Instal ulang ArsipPro dengan Setup, atau jalankan 1-AMBIL-KOMPONEN.bat lalu 2-BUILD.bat.",
                        AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                };
            }
            if (!string.IsNullOrEmpty(openPath))
            {
                Shown += delegate { OpenArchive(openPath, null); };
            }
        }

        // ===================== BANGUN UI =====================
        ToolStripMenuItem Mi(string text, Keys keys, EventHandler h)
        {
            ToolStripMenuItem m = new ToolStripMenuItem(text);
            if (keys != Keys.None) m.ShortcutKeys = keys;
            if (h != null) m.Click += h;
            return m;
        }

        ToolStripMenuItem MiDisp(string text, string disp, EventHandler h)
        {
            ToolStripMenuItem m = new ToolStripMenuItem(text);
            m.ShortcutKeyDisplayString = disp;
            m.Click += h;
            return m;
        }

        void BuildMenu()
        {
            menu = new MenuStrip();
            menu.Dock = DockStyle.Top;

            ToolStripMenuItem file = new ToolStripMenuItem("&File");
            file.DropDownItems.Add(Mi("Buat arsip baru...", Keys.Control | Keys.N, delegate { NewArchive(); }));
            file.DropDownItems.Add(Mi("Buka arsip...", Keys.Control | Keys.O, delegate { OpenArchiveDialog(); }));
            ToolStripMenuItem recent = new ToolStripMenuItem("File terakhir");
            recent.DropDownItems.Add("(kosong)");
            recent.DropDownOpening += delegate { FillRecentMenu(recent); };
            file.DropDownItems.Add(recent);
            ToolStripMenuItem close = Mi("Tutup arsip", Keys.Control | Keys.W, delegate { CloseArchive(); });
            file.DropDownItems.Add(close); needArchive.Add(close);
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(Mi("Keluar", Keys.Alt | Keys.F4, delegate { Close(); }));

            ToolStripMenuItem cmd = new ToolStripMenuItem("&Perintah");
            ToolStripMenuItem add = Mi("Tambah file ke arsip...", Keys.Alt | Keys.A, delegate { AddFilesDialog(); });
            ToolStripMenuItem ex = Mi("Ekstrak ke...", Keys.Alt | Keys.E, delegate { ExtractDialogCmd(); });
            ToolStripMenuItem exHere = Mi("Ekstrak di sini", Keys.Alt | Keys.W, delegate { ExtractHere(false); });
            ToolStripMenuItem exFolder = Mi("Ekstrak ke folder nama arsip", Keys.None, delegate { ExtractHere(true); });
            ToolStripMenuItem test = Mi("Tes arsip", Keys.Alt | Keys.T, delegate { TestArchive(); });
            ToolStripMenuItem view = MiDisp("Lihat / buka file", "Enter", delegate { OpenSelected(); });
            ToolStripMenuItem del = MiDisp("Hapus dari arsip", "Del", delegate { DeleteSelected(); });
            ToolStripMenuItem ren = MiDisp("Ganti nama", "F2", delegate { RenameSelected(); });
            ToolStripMenuItem conv = Mi("Konversi ke format lain / SFX...", Keys.None, delegate { ConvertArchive(); });
            ToolStripMenuItem info = Mi("Info arsip", Keys.Control | Keys.I, delegate { ShowInfo(); });
            ToolStripMenuItem selAll = MiDisp("Pilih semua", "Ctrl+A", delegate { SelectAll(); });
            cmd.DropDownItems.AddRange(new ToolStripItem[] { add, new ToolStripSeparator(), ex, exHere, exFolder, test,
                new ToolStripSeparator(), view, del, ren, selAll, new ToolStripSeparator(), conv, info });
            needArchive.AddRange(new ToolStripItem[] { add, ex, exHere, exFolder, test, view, del, ren, conv, info, selAll });
            needWritable.AddRange(new ToolStripItem[] { add, del, ren });

            ToolStripMenuItem tl = new ToolStripMenuItem("A&lat");
            tl.DropDownItems.Add(Mi("Cari file di arsip", Keys.Control | Keys.F, delegate { if (txtSearch.Enabled) txtSearch.Focus(); }));
            tl.DropDownItems.Add(Mi("Hitung checksum file (CRC32 / SHA-256)...", Keys.None, delegate { ChecksumFiles(); }));
            ToolStripMenuItem selHash = Mi("Checksum file terpilih di arsip", Keys.None, delegate { ChecksumSelected(); });
            tl.DropDownItems.Add(selHash); needArchive.Add(selHash);
            tl.DropDownItems.Add(Mi("Password tersimpan...", Keys.Control | Keys.P, delegate { using (PasswordManagerDialog d = new PasswordManagerDialog()) d.ShowDialog(this); }));
            tl.DropDownItems.Add(new ToolStripSeparator());
            tl.DropDownItems.Add(Mi("Jadikan ArsipPro aplikasi default...", Keys.None, delegate { MakeDefault(); }));
            ToolStripMenuItem ctx = new ToolStripMenuItem("Menu klik kanan Explorer");
            ctx.DropDownOpening += delegate
            {
                ctx.DropDownItems.Clear();
                bool on = FileAssoc.ContextMenuInstalled;
                ctx.DropDownItems.Add(Mi((on ? "Pasang ulang" : "Pasang") + " menu klik kanan", Keys.None, delegate { ContextMenuSet(true); }));
                ctx.DropDownItems.Add(Mi("Hapus menu klik kanan (pengguna ini)", Keys.None, delegate { ContextMenuSet(false); }));
                Theme.Apply(menu);
            };
            ctx.DropDownItems.Add("...");
            tl.DropDownItems.Add(ctx);
            tl.DropDownItems.Add(new ToolStripSeparator());
            tl.DropDownItems.Add(Mi("Buat data demo", Keys.None, delegate { CreateDemo(); }));
            tl.DropDownItems.Add(Mi("Pengaturan...", Keys.None, delegate { OpenSettings(); }));

            ToolStripMenuItem vw = new ToolStripMenuItem("Ta&mpilan");
            vw.DropDownItems.Add(Mi("Tema gelap / terang", Keys.Control | Keys.T, delegate { Settings.DarkTheme = !Settings.DarkTheme; Settings.Save(); ApplyTheme(); }));
            ToolStripMenuItem refresh = Mi("Muat ulang", Keys.F5, delegate { Reload(); });
            vw.DropDownItems.Add(refresh); needArchive.Add(refresh);
            ToolStripMenuItem treeToggle = Mi("Tampilkan pohon folder", Keys.None, null);
            treeToggle.Checked = Settings.GetBool("ShowTree", true);
            treeToggle.Click += delegate
            {
                treeToggle.Checked = !treeToggle.Checked;
                Settings.SetBool("ShowTree", treeToggle.Checked); Settings.Save();
                split.Panel1Collapsed = !treeToggle.Checked;
            };
            vw.DropDownItems.Add(treeToggle);

            ToolStripMenuItem help = new ToolStripMenuItem("&Bantuan");
            help.DropDownItems.Add(Mi("Bantuan & pintasan", Keys.F1, delegate { TextDialog.Show(this, "Bantuan - " + AppInfo.TitleWithVersion, AppInfo.Shortcuts); }));
            help.DropDownItems.Add(Mi("Changelog", Keys.None, delegate { TextDialog.Show(this, "Changelog " + AppInfo.TitleWithVersion, AppInfo.Changelog); }));
            help.DropDownItems.Add(Mi("Tentang ArsipPro", Keys.None, delegate { using (AboutDialog d = new AboutDialog()) d.ShowDialog(this); }));

            menu.Items.AddRange(new ToolStripItem[] { file, cmd, tl, vw, help });
        }

        ToolStripButton Tb(string text, string icon, string tip, EventHandler h)
        {
            ToolStripButton b = new ToolStripButton(text, Icons.Make(icon, 32), h);
            b.TextImageRelation = TextImageRelation.ImageAboveText;
            b.ImageScaling = ToolStripItemImageScaling.None;
            b.ToolTipText = tip;
            b.AutoSize = false;
            b.Size = new Size(78, 58);
            return b;
        }

        void BuildToolbar()
        {
            tools = new ToolStrip();
            tools.Dock = DockStyle.Top;
            tools.GripStyle = ToolStripGripStyle.Hidden;
            tools.Padding = new Padding(6, 2, 6, 2);
            ToolStripButton bNew = Tb("Baru", "new", "Buat arsip baru (Ctrl+N)", delegate { NewArchive(); });
            ToolStripButton bOpen = Tb("Buka", "open", "Buka arsip (Ctrl+O)", delegate { OpenArchiveDialog(); });
            ToolStripButton bAdd = Tb("Tambah", "add", "Tambah file ke arsip (Alt+A)", delegate { AddFilesDialog(); });
            ToolStripButton bEx = Tb("Ekstrak ke", "extract", "Ekstrak ke folder pilihan (Alt+E)", delegate { ExtractDialogCmd(); });
            ToolStripButton bHere = Tb("Ekstrak sini", "extracthere", "Ekstrak di samping file arsip (Alt+W)", delegate { ExtractHere(false); });
            ToolStripButton bTest = Tb("Tes", "test", "Tes keutuhan arsip (Alt+T)", delegate { TestArchive(); });
            ToolStripButton bView = Tb("Lihat", "view", "Lihat / buka file (Enter)", delegate { OpenSelected(); });
            ToolStripButton bDel = Tb("Hapus", "delete", "Hapus file dari arsip (Del)", delegate { DeleteSelected(); });
            ToolStripButton bInfo = Tb("Info", "info", "Info arsip (Ctrl+I)", delegate { ShowInfo(); });
            ToolStripButton bConv = Tb("Konversi", "convert", "Konversi ke ZIP / 7Z / SFX", delegate { ConvertArchive(); });
            ToolStripButton bHash = Tb("Checksum", "hash", "Hitung CRC32 / SHA-256 file", delegate { ChecksumFiles(); });
            tools.Items.AddRange(new ToolStripItem[] { bNew, bOpen, new ToolStripSeparator(), bAdd, bEx, bHere, bTest, bView, bDel,
                new ToolStripSeparator(), bInfo, bConv, bHash });
            needArchive.AddRange(new ToolStripItem[] { bAdd, bEx, bHere, bTest, bView, bDel, bInfo, bConv });
            needWritable.AddRange(new ToolStripItem[] { bAdd, bDel });
        }

        void BuildHeader()
        {
            header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 40;
            header.Tag = "card";
            lblApp = new Label(); lblApp.Text = AppInfo.Name; lblApp.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            lblApp.AutoSize = true; lblApp.Location = new Point(12, 7);
            lblBadge = new Label(); lblBadge.Text = "v" + AppInfo.Version; lblBadge.Tag = "badge";
            lblBadge.Font = new Font("Segoe UI", 8f, FontStyle.Bold); lblBadge.TextAlign = ContentAlignment.MiddleCenter;
            lblBadge.Size = new Size(54, 20); lblBadge.Location = new Point(112, 11);
            lblCredit = new Label(); lblCredit.Text = AppInfo.Credit; lblCredit.Tag = "muted"; lblCredit.AutoSize = true;
            lblCredit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            header.Controls.Add(lblApp); header.Controls.Add(lblBadge); header.Controls.Add(lblCredit);
            header.Resize += delegate { lblCredit.Location = new Point(header.Width - lblCredit.Width - 14, 12); };
            lblApp.SizeChanged += delegate { lblBadge.Left = lblApp.Right + 6; };
        }

        void BuildBody()
        {
            addressBar = new Panel();
            addressBar.Dock = DockStyle.Top;
            addressBar.Height = 36;
            addressBar.Padding = new Padding(8, 5, 8, 5);
            btnUp = new Button();
            btnUp.Image = Icons.Make("up", 18);
            btnUp.SetBounds(8, 5, 34, 26);
            btnUp.Click += delegate { GoUp(); };
            new ToolTip().SetToolTip(btnUp, "Naik satu folder (Backspace)");
            txtPath = new TextBox(); txtPath.ReadOnly = true; txtPath.SetBounds(48, 6, 500, 24);
            txtPath.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            txtSearch = new TextBox(); txtSearch.SetBounds(560, 6, 220, 24);
            txtSearch.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            SetCue(txtSearch, "Cari file di arsip... (Ctrl+F)");
            txtSearch.TextChanged += delegate { FillList(); };
            txtSearch.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { txtSearch.Text = ""; list.Focus(); e.SuppressKeyPress = true; }
                if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Enter) { list.Focus(); e.SuppressKeyPress = true; }
            };
            addressBar.Controls.Add(btnUp); addressBar.Controls.Add(txtPath); addressBar.Controls.Add(txtSearch);
            addressBar.Resize += delegate
            {
                txtSearch.Left = addressBar.Width - txtSearch.Width - 8;
                txtPath.Width = Math.Max(100, txtSearch.Left - txtPath.Left - 8);
            };

            split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.SplitterWidth = 4;
            split.Panel1Collapsed = !Settings.GetBool("ShowTree", true);

            tree = new TreeView();
            tree.Dock = DockStyle.Fill;
            tree.BorderStyle = BorderStyle.None;
            tree.HideSelection = false;
            tree.ImageList = icons;
            tree.AfterSelect += delegate(object s, TreeViewEventArgs e)
            {
                if (navigatingTree || e.Node == null) return;
                Navigate(e.Node.Name);
            };
            split.Panel1.Controls.Add(tree);

            list = new ListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.BorderStyle = BorderStyle.None;
            list.SmallImageList = icons;
            list.AllowColumnReorder = true;
            list.Columns.Add("Nama", 280);
            list.Columns.Add("Ukuran", 90, HorizontalAlignment.Right);
            list.Columns.Add("Terkompres", 90, HorizontalAlignment.Right);
            list.Columns.Add("Rasio", 56, HorizontalAlignment.Right);
            list.Columns.Add("Diubah", 130);
            list.Columns.Add("Jenis", 150);
            list.Columns.Add("CRC", 80);
            list.Columns.Add("Kunci", 50);
            list.Columns.Add("Lokasi", 200);
            list.DoubleClick += delegate { OpenSelected(); };
            list.KeyDown += OnListKeyDown;
            list.ColumnClick += delegate(object s, ColumnClickEventArgs e)
            {
                if (sortColumn == e.Column) sortAsc = !sortAsc; else { sortColumn = e.Column; sortAsc = true; }
                list.ListViewItemSorter = new EntryComparer(sortColumn, sortAsc);
                list.Sort();
            };
            list.SelectedIndexChanged += delegate { UpdateStatus(); };
            list.ItemDrag += OnItemDrag;
            list.AllowDrop = true;
            list.DragEnter += OnDragEnter;
            list.DragDrop += OnDragDrop;
            split.Panel2.Controls.Add(list);
            split.Size = new Size(1000, 500);
            split.Panel1MinSize = 120;
            split.SplitterDistance = 230;

            listMenu = new ContextMenuStrip();
            listMenu.Items.Add(MiDisp("Lihat / buka", "Enter", delegate { OpenSelected(); }));
            listMenu.Items.Add(Mi("Ekstrak terpilih ke...", Keys.None, delegate { ExtractDialogCmd(); }));
            listMenu.Items.Add(Mi("Ekstrak terpilih di sini", Keys.None, delegate { ExtractHere(false); }));
            listMenu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem cDel = MiDisp("Hapus dari arsip", "Del", delegate { DeleteSelected(); });
            ToolStripMenuItem cRen = MiDisp("Ganti nama", "F2", delegate { RenameSelected(); });
            listMenu.Items.Add(cDel); listMenu.Items.Add(cRen);
            listMenu.Items.Add(Mi("Tambah file ke folder ini...", Keys.None, delegate { AddFilesDialog(); }));
            listMenu.Items.Add(new ToolStripSeparator());
            listMenu.Items.Add(Mi("Checksum file terpilih", Keys.None, delegate { ChecksumSelected(); }));
            listMenu.Items.Add(Mi("Salin nama", Keys.None, delegate { CopyNames(); }));
            listMenu.Opening += delegate
            {
                bool w = IsWritable;
                cDel.Enabled = w; cRen.Enabled = w && list.SelectedItems.Count == 1;
            };
            list.ContextMenuStrip = listMenu;

            BuildWelcome();
        }

        void BuildWelcome()
        {
            welcome = new Panel();
            welcome.Dock = DockStyle.Fill;
            welcome.AutoScroll = true;
            Panel card = new Panel(); card.Tag = "card"; card.Size = new Size(640, 400);
            welcome.Controls.Add(card);
            welcome.Resize += delegate
            {
                card.Left = Math.Max(10, (welcome.ClientSize.Width - card.Width) / 2);
                card.Top = Math.Max(10, (welcome.ClientSize.Height - card.Height) / 2);
            };
            PictureBox pic = new PictureBox(); pic.Image = Icons.Make("box", 64); pic.SetBounds(28, 24, 64, 64);
            card.Controls.Add(pic);
            Label t = new Label(); t.Text = "Selamat datang di " + AppInfo.Name; t.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            t.SetBounds(108, 26, 500, 34); card.Controls.Add(t);
            Label badge = new Label(); badge.Text = "v" + AppInfo.Version; badge.Tag = "badge"; badge.TextAlign = ContentAlignment.MiddleCenter;
            badge.Font = new Font("Segoe UI", 8f, FontStyle.Bold); badge.SetBounds(110, 64, 54, 20); card.Controls.Add(badge);
            Label sub = new Label(); sub.Text = "ZIP, RAR, 7Z, TAR, GZ, ISO dan lainnya  -  " + AppInfo.Credit; sub.Tag = "muted";
            sub.SetBounds(170, 65, 450, 20); card.Controls.Add(sub);

            Button b1 = Ui.Btn(card, "Buka arsip...", 28, 108, 180); b1.Height = 40; b1.Tag = "accent";
            b1.Click += delegate { OpenArchiveDialog(); };
            Button b2 = Ui.Btn(card, "Buat arsip baru...", 218, 108, 180); b2.Height = 40;
            b2.Click += delegate { NewArchive(); };
            Button b3 = Ui.Btn(card, "Ekstrak arsip...", 408, 108, 200); b3.Height = 40;
            b3.Click += delegate
            {
                string p = PickArchive();
                if (p != null) Actions.ExtractWithDialog(this, p, null, null);
            };
            Label hint = new Label(); hint.Text = "Tips: seret file arsip ke sini untuk membuka, atau seret file/folder biasa untuk membuat arsip baru.";
            hint.Tag = "muted"; hint.SetBounds(28, 158, 590, 20); card.Controls.Add(hint);
            Label rt = new Label(); rt.Text = "File terakhir:"; rt.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            rt.SetBounds(28, 190, 300, 20); card.Controls.Add(rt);
            recentBox = new ListBox(); recentBox.SetBounds(28, 214, 580, 130); recentBox.HorizontalScrollbar = true;
            recentBox.DoubleClick += delegate { if (recentBox.SelectedItem != null) OpenArchive((string)recentBox.SelectedItem, null); };
            recentBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && recentBox.SelectedItem != null) OpenArchive((string)recentBox.SelectedItem, null);
            };
            card.Controls.Add(recentBox);
            Button clr = Ui.Btn(card, "Hapus riwayat", 28, 352, 120);
            clr.Click += delegate { Settings.ClearRecent(); FillRecentBox(); };
            Button demo = Ui.Btn(card, "Buat data demo", 158, 352, 130);
            demo.Click += delegate { CreateDemo(); };
            Button help = Ui.Btn(card, "Bantuan (F1)", 298, 352, 110);
            help.Click += delegate { TextDialog.Show(this, "Bantuan - " + AppInfo.TitleWithVersion, AppInfo.Shortcuts); };
        }

        void BuildStatus()
        {
            status = new StatusStrip();
            stLeft = new ToolStripStatusLabel("Siap"); stLeft.Spring = true; stLeft.TextAlign = ContentAlignment.MiddleLeft;
            stRight = new ToolStripStatusLabel(AppInfo.TitleWithVersion);
            status.Items.Add(stLeft); status.Items.Add(stRight);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        static void SetCue(TextBox tb, string cue)
        {
            tb.HandleCreated += delegate { try { SendMessage(tb.Handle, 0x1501, (IntPtr)1, cue); } catch { } };
        }

        void ApplyTheme()
        {
            Theme.Apply(this);
            Theme.StyleContextMenu(listMenu);
            menu.Renderer = new ToolStripProfessionalRenderer(new ArsipColorTable());
            status.Renderer = new ToolStripProfessionalRenderer(new ArsipColorTable());
            status.BackColor = Theme.Panel; stLeft.ForeColor = Theme.Fore; stRight.ForeColor = Theme.Muted;
            header.BackColor = Theme.Panel;
            addressBar.BackColor = Theme.Back;
            txtPath.BackColor = Theme.InputBack;
            welcome.BackColor = Theme.Back;
        }

        // ===================== ARSIP =====================
        bool IsOpen { get { return archivePath != null && listing != null; } }

        string ArchiveType { get { return listing == null ? "" : listing.Type; } }

        bool IsWritable
        {
            get
            {
                return IsOpen && parents.Count == 0 && Engine.IsWritableType(ArchiveType) && !listing.MultiVolume;
            }
        }

        string WhyNotWritable()
        {
            if (!IsOpen) return "Belum ada arsip yang terbuka.";
            if (parents.Count > 0) return "Ini arsip di dalam arsip (hanya-baca). Ekstrak dulu bila ingin mengubahnya.";
            if (listing.MultiVolume) return "Arsip pecahan (multi-volume) tidak bisa diubah langsung.";
            return "Format " + ArchiveType.ToUpperInvariant() + " tidak bisa diubah (hanya bisa dibuka & diekstrak).\r\n" +
                   "Gunakan Konversi untuk mengubahnya ke ZIP atau 7Z lebih dulu.";
        }

        void UpdateCommands()
        {
            bool open = IsOpen;
            bool w = IsWritable;
            foreach (ToolStripItem it in needArchive) it.Enabled = open;
            foreach (ToolStripItem it in needWritable) it.Enabled = w;
            txtSearch.Enabled = open;
            btnUp.Enabled = open;
        }

        void ShowWelcome(bool show)
        {
            welcome.Visible = show;
            split.Visible = !show;
            addressBar.Visible = !show;
            if (show) FillRecentBox();
        }

        void FillRecentBox()
        {
            recentBox.Items.Clear();
            foreach (string r in Settings.Recent) recentBox.Items.Add(r);
        }

        void FillRecentMenu(ToolStripMenuItem recent)
        {
            recent.DropDownItems.Clear();
            List<string> r = Settings.Recent;
            if (r.Count == 0) { ToolStripMenuItem e = new ToolStripMenuItem("(kosong)"); e.Enabled = false; recent.DropDownItems.Add(e); }
            int i = 1;
            foreach (string p in r)
            {
                string path = p;
                recent.DropDownItems.Add(Mi("&" + (i % 10) + "  " + Ui.Esc(path), Keys.None, delegate { OpenArchive(path, null); }));
                i++;
            }
            if (r.Count > 0)
            {
                recent.DropDownItems.Add(new ToolStripSeparator());
                recent.DropDownItems.Add(Mi("Hapus riwayat", Keys.None, delegate { Settings.ClearRecent(); }));
            }
            Theme.Apply(menu);
        }

        string PickArchive()
        {
            using (OpenFileDialog od = new OpenFileDialog())
            {
                od.Title = "Buka arsip";
                od.Filter = "Semua arsip|*.zip;*.rar;*.7z;*.tar;*.gz;*.tgz;*.bz2;*.tbz2;*.xz;*.txz;*.iso;*.cab;*.arj;*.lzh;*.lha;*.z;*.wim;*.jar;*.apk;*.001;*.exe|" +
                            "ZIP|*.zip|RAR|*.rar|7Z|*.7z|TAR / GZ / XZ|*.tar;*.gz;*.tgz;*.xz;*.txz;*.bz2|ISO|*.iso|Semua file|*.*";
                if (od.ShowDialog(this) != DialogResult.OK) return null;
                return od.FileName;
            }
        }

        void OpenArchiveDialog()
        {
            string p = PickArchive();
            if (p != null) { parents.Clear(); OpenArchive(p, null); }
        }

        public bool OpenArchive(string path, string pw)
        {
            if (!File.Exists(path))
            {
                MessageBox.Show(this, "File tidak ditemukan:\r\n" + path, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            string p = pw ?? "";
            bool wrong = false;
            Queue<string> cands = null;
            PasswordStore.PendingSave = null;
            for (int attempt = 0; attempt < 8 + PasswordStore.MaxAutoTry; attempt++)
            {
                ArchiveListing L;
                Cursor = Cursors.WaitCursor;
                stLeft.Text = "Membaca " + Path.GetFileName(path) + "...";
                status.Refresh();
                RunResult r = Ops.List(path, p, out L);
                Cursor = Cursors.Default;
                if (r.WrongPassword && L.Entries.Count == 0)
                {
                    // coba dulu password tersimpan (otomatis), baru tanya user
                    if (cands == null) cands = new Queue<string>(string.IsNullOrEmpty(pw) ? PasswordStore.Candidates : new List<string>());
                    if (cands.Count > 0) { p = cands.Dequeue(); stLeft.Text = "Mencoba password tersimpan..."; continue; }
                    string np = PasswordDialog.Ask(this, Path.GetFileName(path), wrong);
                    if (np == null) { stLeft.Text = "Dibatalkan"; return false; }
                    p = np; wrong = true;
                    continue;
                }
                if (!r.Ok && L.Entries.Count == 0 && L.Type.Length == 0)
                {
                    stLeft.Text = "Gagal membuka";
                    MessageBox.Show(this, "Tidak bisa membuka arsip:\r\n" + path + "\r\n\r\n" + r.ErrorSummary, AppInfo.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
                archivePath = path;
                password = p;
                listing = L;
                if (p.Length > 0 && L.HeadersEncrypted) PasswordStore.OnPasswordWorked(p, path);
                if (parents.Count == 0) Settings.AddRecent(path);
                BuildFolders();
                BuildTree();
                txtSearch.Text = "";
                ShowWelcome(false);
                Navigate("");
                UpdateCommands();
                string extra = parents.Count > 0 ? "  [arsip di dalam arsip - hanya baca]" : "";
                Text = Path.GetFileName(path) + " - " + AppInfo.TitleWithVersion + extra;
                if (r.ExitCode == 1 || (!r.Ok && L.Entries.Count > 0))
                    stLeft.Text = "Arsip dibuka dengan peringatan (mungkin rusak sebagian). Coba Tes arsip.";
                return true;
            }
            return false;
        }

        void Reload()
        {
            if (!IsOpen) return;
            string keep = currentFolder;
            if (OpenArchive(archivePath, password) && folders.ContainsKey(keep)) Navigate(keep);
        }

        void CloseArchive()
        {
            if (parents.Count > 0)
            {
                ParentArchive pa = parents.Pop();
                if (OpenArchive(pa.Path, pa.Password) && folders.ContainsKey(pa.Folder)) Navigate(pa.Folder);
                return;
            }
            archivePath = null; listing = null; password = "";
            folders.Clear(); list.Items.Clear(); tree.Nodes.Clear();
            Text = AppInfo.TitleWithVersion;
            ShowWelcome(true);
            UpdateCommands();
            stLeft.Text = "Siap";
            stRight.Text = AppInfo.TitleWithVersion;
        }

        FolderNode EnsureFolder(string path)
        {
            FolderNode f;
            if (folders.TryGetValue(path, out f)) return f;
            f = new FolderNode(); f.Path = path;
            folders[path] = f;
            if (path.Length > 0)
            {
                int i = path.LastIndexOf('\\');
                string parent = i >= 0 ? path.Substring(0, i) : "";
                FolderNode pf = EnsureFolder(parent);
                pf.SubDirs.Add(path);
            }
            return f;
        }

        void BuildFolders()
        {
            folders.Clear();
            EnsureFolder("");
            foreach (ArchiveEntry e in listing.Entries)
            {
                if (e.IsDir)
                {
                    FolderNode f = EnsureFolder(e.Path);
                    f.DirEntry = e;
                    f.Modified = e.Modified;
                }
                else
                {
                    int i = e.Path.LastIndexOf('\\');
                    string parent = i >= 0 ? e.Path.Substring(0, i) : "";
                    EnsureFolder(parent).Files.Add(e);
                }
            }
            ComputeTotals(folders[""]);
        }

        void ComputeTotals(FolderNode f)
        {
            long s = 0, p = 0;
            foreach (ArchiveEntry e in f.Files) { s += e.Size; p += e.Packed; }
            foreach (string d in f.SubDirs)
            {
                FolderNode c = folders[d];
                ComputeTotals(c);
                s += c.TotalSize; p += c.TotalPacked;
            }
            f.TotalSize = s; f.TotalPacked = p;
        }

        void BuildTree()
        {
            tree.BeginUpdate();
            tree.Nodes.Clear();
            ShellIcons.Ensure(icons, "<dir>");
            ShellIcons.Ensure(icons, ".zip");
            TreeNode root = new TreeNode(Path.GetFileName(archivePath));
            root.Name = "";
            root.ImageKey = ".zip"; root.SelectedImageKey = ".zip";
            tree.Nodes.Add(root);
            int count = 0;
            AddTreeChildren(root, folders[""], ref count);
            root.Expand();
            tree.EndUpdate();
        }

        void AddTreeChildren(TreeNode node, FolderNode f, ref int count)
        {
            List<string> subs = new List<string>(f.SubDirs);
            subs.Sort(StringComparer.CurrentCultureIgnoreCase);
            foreach (string d in subs)
            {
                if (count > 20000) return; // batas aman untuk arsip sangat besar
                count++;
                int i = d.LastIndexOf('\\');
                TreeNode n = new TreeNode(i >= 0 ? d.Substring(i + 1) : d);
                n.Name = d; n.ImageKey = "<dir>"; n.SelectedImageKey = "<dir>";
                node.Nodes.Add(n);
                AddTreeChildren(n, folders[d], ref count);
            }
        }

        void Navigate(string folder)
        {
            if (!folders.ContainsKey(folder)) folder = "";
            currentFolder = folder;
            txtPath.Text = Path.GetFileName(archivePath) + (folder.Length > 0 ? "\\" + folder : "\\");
            FillList();
            navigatingTree = true;
            if (folder.Length == 0) { if (tree.Nodes.Count > 0) tree.SelectedNode = tree.Nodes[0]; }
            else
            {
                TreeNode[] found = tree.Nodes.Find(folder, true);
                if (found.Length > 0) { tree.SelectedNode = found[0]; found[0].EnsureVisible(); }
            }
            navigatingTree = false;
        }

        ListViewItem MakeItem(ArchiveEntry e, FolderNode dirNode, bool showLocation)
        {
            bool dir = dirNode != null;
            string key = ShellIcons.KeyFor(e.Name, dir);
            ShellIcons.Ensure(icons, key);
            ListViewItem it = new ListViewItem(e.Name, key);
            long size = dir ? dirNode.TotalSize : e.Size;
            long packed = dir ? dirNode.TotalPacked : e.Packed;
            it.SubItems.Add(Engine.FormatSize(size));
            it.SubItems.Add(packed > 0 || !dir ? Engine.FormatSize(packed) : "");
            it.SubItems.Add(size > 0 && packed > 0 ? Math.Round(packed * 100.0 / size) + "%" : "");
            DateTime m = dir ? dirNode.Modified : e.Modified;
            it.SubItems.Add(m == DateTime.MinValue ? "" : m.ToString("yyyy-MM-dd HH:mm"));
            it.SubItems.Add(ShellIcons.TypeName(e.Name, dir));
            it.SubItems.Add(e.Crc);
            it.SubItems.Add(e.Encrypted ? "Ya" : "");
            string loc = "";
            if (showLocation)
            {
                int i = e.Path.LastIndexOf('\\');
                loc = i >= 0 ? e.Path.Substring(0, i) : "\\";
            }
            it.SubItems.Add(loc);
            it.Tag = e;
            return it;
        }

        ArchiveEntry DirEntryFor(FolderNode f)
        {
            if (f.DirEntry != null) return f.DirEntry;
            ArchiveEntry e = new ArchiveEntry();
            e.Path = f.Path; e.IsDir = true; e.Implicit = true;
            int i = f.Path.LastIndexOf('\\');
            e.Name = i >= 0 ? f.Path.Substring(i + 1) : f.Path;
            return e;
        }

        void FillList()
        {
            if (!IsOpen) return;
            list.BeginUpdate();
            list.ListViewItemSorter = null;
            list.Items.Clear();
            List<ListViewItem> items = new List<ListViewItem>();
            string q = txtSearch.Text.Trim();
            if (q.Length > 0)
            {
                string prefix = currentFolder.Length > 0 ? currentFolder + "\\" : "";
                int n = 0;
                foreach (ArchiveEntry e in listing.Entries)
                {
                    if (prefix.Length > 0 && !e.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                    if (e.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    FolderNode dn = null;
                    if (e.IsDir) folders.TryGetValue(e.Path, out dn);
                    items.Add(MakeItem(e, e.IsDir ? (dn ?? new FolderNode()) : null, true));
                    if (++n >= 20000) break;
                }
            }
            else
            {
                FolderNode f = folders[currentFolder];
                foreach (string d in f.SubDirs)
                {
                    FolderNode dn = folders[d];
                    items.Add(MakeItem(DirEntryFor(dn), dn, false));
                }
                foreach (ArchiveEntry e in f.Files) items.Add(MakeItem(e, null, false));
            }
            list.Items.AddRange(items.ToArray());
            list.ListViewItemSorter = new EntryComparer(sortColumn, sortAsc);
            list.Sort();
            list.EndUpdate();
            UpdateStatus();
        }

        void UpdateStatus()
        {
            if (!IsOpen) return;
            int sel = list.SelectedItems.Count;
            long total = 0;
            foreach (ListViewItem it in list.SelectedItems)
            {
                ArchiveEntry e = (ArchiveEntry)it.Tag;
                FolderNode dn;
                if (e.IsDir && folders.TryGetValue(e.Path, out dn)) total += dn.TotalSize; else total += e.Size;
            }
            int files = 0, dirs = 0;
            foreach (ArchiveEntry e in listing.Entries) { if (e.IsDir) dirs++; else files++; }
            if (sel > 0) stLeft.Text = sel + " dipilih, " + Engine.FormatSize(total);
            else stLeft.Text = list.Items.Count + " item di folder ini  |  total " + files + " file, " + Math.Max(dirs, folders.Count - 1) + " folder, " +
                               Engine.FormatSize(folders[""].TotalSize);
            bool enc = listing.HeadersEncrypted;
            if (!enc) foreach (ArchiveEntry e in listing.Entries) if (e.Encrypted) { enc = true; break; }
            stRight.Text = ArchiveType.ToUpperInvariant() + (enc ? "  |  terkunci password" : "") + (listing.Solid ? "  |  solid" : "") +
                           (IsWritable ? "" : "  |  hanya baca") + "  |  " + AppInfo.TitleWithVersion;
        }

        void GoUp()
        {
            if (!IsOpen) return;
            if (txtSearch.Text.Length > 0) { txtSearch.Text = ""; return; }
            if (currentFolder.Length == 0)
            {
                if (parents.Count > 0) CloseArchive();
                return;
            }
            string old = currentFolder;
            int i = currentFolder.LastIndexOf('\\');
            Navigate(i >= 0 ? currentFolder.Substring(0, i) : "");
            foreach (ListViewItem it in list.Items)
            {
                if (((ArchiveEntry)it.Tag).Path == old) { it.Selected = true; it.Focused = true; it.EnsureVisible(); break; }
            }
        }

        void OnListKeyDown(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { OpenSelected(); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Back) { GoUp(); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Delete) { DeleteSelected(); e.Handled = true; }
            else if (e.KeyCode == Keys.F2) { RenameSelected(); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.A) { SelectAll(); e.Handled = true; e.SuppressKeyPress = true; }
        }

        void SelectAll()
        {
            list.BeginUpdate();
            foreach (ListViewItem it in list.Items) it.Selected = true;
            list.EndUpdate();
            list.Focus();
        }

        List<ArchiveEntry> Selected()
        {
            List<ArchiveEntry> r = new List<ArchiveEntry>();
            foreach (ListViewItem it in list.SelectedItems) r.Add((ArchiveEntry)it.Tag);
            return r;
        }

        // Nama untuk perintah 7z. Folder: nama folder (isi ikut) + pola isinya.
        List<string> NamesFor(List<ArchiveEntry> sel)
        {
            List<string> names = new List<string>();
            foreach (ArchiveEntry e in sel)
            {
                names.Add(e.Path);
                if (e.IsDir) names.Add(e.Path + "\\*");
            }
            return names;
        }

        bool AnyEncrypted(List<ArchiveEntry> sel)
        {
            if (listing.HeadersEncrypted) return true;
            foreach (ArchiveEntry e in sel)
            {
                if (e.Encrypted) return true;
                if (e.IsDir)
                {
                    string pre = e.Path + "\\";
                    foreach (ArchiveEntry x in listing.Entries) if (x.Encrypted && x.Path.StartsWith(pre, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            return false;
        }

        // Pastikan password tersedia & benar bila item terpilih terenkripsi
        bool EnsurePw(List<ArchiveEntry> sel)
        {
            if (!AnyEncrypted(sel) || listing.HeadersEncrypted) return true;
            string pw = password;
            ArchiveListing L;
            if (!Actions.EnsurePassword(this, archivePath, ref pw, out L)) return false;
            password = pw;
            return true;
        }

        // ===================== PERINTAH =====================
        void NewArchive()
        {
            List<string> src = new List<string>();
            string p = Actions.CreateWithDialog(this, src);
            if (p != null && File.Exists(p)) { parents.Clear(); OpenArchive(p, null); }
        }

        void AddFilesDialog()
        {
            if (!IsWritable) { MessageBox.Show(this, WhyNotWritable(), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (OpenFileDialog od = new OpenFileDialog())
            {
                od.Multiselect = true;
                od.Title = "Pilih file untuk ditambahkan ke " + Path.GetFileName(archivePath) +
                           (currentFolder.Length > 0 ? " \\" + currentFolder : "");
                if (od.ShowDialog(this) != DialogResult.OK) return;
                AddFiles(new List<string>(od.FileNames));
            }
        }

        void AddFiles(List<string> files)
        {
            if (!IsWritable) { MessageBox.Show(this, WhyNotWritable(), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            List<string> ok = new List<string>();
            foreach (string f in files)
            {
                if (string.Equals(Path.GetFullPath(f), Path.GetFullPath(archivePath), StringComparison.OrdinalIgnoreCase)) continue;
                ok.Add(f);
            }
            if (ok.Count == 0) return;
            bool enc = listing.HeadersEncrypted;
            if (!enc) foreach (ArchiveEntry e in listing.Entries) if (e.Encrypted) { enc = true; break; }
            string pw = enc ? password : "";
            if (enc && string.IsNullOrEmpty(pw))
            {
                if (!EnsurePw(listing.Entries)) return;
                pw = password;
            }
            string arc = archivePath, type = ArchiveType, folder = currentFolder;
            bool hdr = listing.HeadersEncrypted;
            RunResult r = ProgressForm.RunJob(this, "Menambahkan", delegate(ProgressForm pf) { return Ops.Add(pf, arc, type, ok, folder, pw, hdr); });
            AfterModify(r, "Gagal menambahkan file:");
        }

        void AfterModify(RunResult r, string errTitle)
        {
            if (r == null) return;
            if (!r.Ok)
            {
                MessageBox.Show(this, r.Canceled ? "Dibatalkan." : errTitle + "\r\n\r\n" + r.ErrorSummary, AppInfo.Name, MessageBoxButtons.OK,
                    r.Canceled ? MessageBoxIcon.Information : MessageBoxIcon.Error);
            }
            else if (r.ExitCode == 1)
                MessageBox.Show(this, "Selesai dengan peringatan:\r\n\r\n" + r.ErrorSummary, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Reload();
        }

        void ExtractDialogCmd()
        {
            if (!IsOpen) return;
            List<ArchiveEntry> sel = Selected();
            if (sel.Count > 0 && !EnsurePw(sel)) return;
            if (sel.Count == 0 && !EnsurePw(listing.Entries)) return;
            Actions.ExtractWithDialog(this, archivePath, sel.Count > 0 ? NamesFor(sel) : null, password);
        }

        void ExtractHere(bool ownFolder)
        {
            if (!IsOpen) return;
            List<ArchiveEntry> sel = Selected();
            if (!EnsurePw(sel.Count > 0 ? sel : listing.Entries)) return;
            ExtractOptions o = new ExtractOptions();
            string dir = parents.Count > 0 ? Path.GetDirectoryName(RootArchivePath()) : Path.GetDirectoryName(archivePath);
            o.Dest = ownFolder ? Path.Combine(dir, ExtractDialog.ArchiveBaseName(archivePath)) : dir;
            o.KeepPaths = true; o.Overwrite = Actions.QuickOverwriteMode; o.Password = password;
            o.OpenAfter = Settings.GetBool("ExtractOpen", true);
            Actions.RunExtract(this, archivePath, o, sel.Count > 0 ? NamesFor(sel) : null);
        }

        string RootArchivePath()
        {
            string p = archivePath;
            foreach (ParentArchive pa in parents) p = pa.Path; // elemen terakhir = arsip paling luar
            return p;
        }

        void TestArchive()
        {
            if (!IsOpen) return;
            if (!EnsurePw(listing.Entries)) return;
            string arc = archivePath, pw = password;
            RunResult r = ProgressForm.RunJob(this, "Mengetes arsip", delegate(ProgressForm pf) { return Ops.Test(pf, arc, pw); });
            if (r == null) return;
            if (r.Canceled) return;
            if (r.ExitCode == 0)
                MessageBox.Show(this, "Arsip OK - tidak ditemukan kerusakan.\r\n" + Path.GetFileName(arc), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                TextDialog.Show(this, "Hasil tes - ada masalah", (r.WrongPassword ? "PASSWORD SALAH\r\n\r\n" : "") + r.ErrorSummary + "\r\n\r\n--- detail ---\r\n" + r.AllText);
        }

        void OpenSelected()
        {
            if (!IsOpen) return;
            List<ArchiveEntry> sel = Selected();
            if (sel.Count == 0) return;
            ArchiveEntry e = sel[0];
            if (e.IsDir) { txtSearch.Text = ""; Navigate(e.Path); return; }
            if (e.Size > 2L * 1024 * 1024 * 1024)
            {
                if (MessageBox.Show(this, "File ini besar (" + Engine.FormatSize(e.Size) + "). Ekstrak ke folder sementara untuk dibuka?", AppInfo.Name,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            }
            List<ArchiveEntry> one = new List<ArchiveEntry>(); one.Add(e);
            if (!EnsurePw(one)) return;
            string tmp = null;
            string arc = archivePath, pw = password;
            List<string> names = new List<string>(); names.Add(e.Path);
            RunResult r = ProgressForm.RunJob(this, "Membuka file", delegate(ProgressForm pf) { return Ops.ExtractToTemp(pf, arc, names, pw, false, out tmp); });
            if (r == null || !r.Ok)
            {
                if (r != null && !r.Canceled) MessageBox.Show(this, "Gagal membuka file:\r\n\r\n" + r.ErrorSummary, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            string f = Path.Combine(tmp, e.Name);
            if (!File.Exists(f))
            {
                string[] got = Directory.GetFiles(tmp);
                if (got.Length == 0) return;
                f = got[0];
            }
            if (Engine.IsArchiveFile(f) && parents.Count < 8)
            {
                // arsip di dalam arsip: buka di jendela ini (hanya-baca)
                ParentArchive pa = new ParentArchive(); pa.Path = archivePath; pa.Password = password; pa.Folder = currentFolder;
                parents.Push(pa);
                if (!OpenArchive(f, null)) { parents.Pop(); }
                return;
            }
            Actions.OpenFile(this, f);
            stLeft.Text = "Dibuka dari salinan sementara. Perubahan pada file itu TIDAK otomatis tersimpan ke arsip.";
        }

        void DeleteSelected()
        {
            if (!IsOpen) return;
            if (!IsWritable) { MessageBox.Show(this, WhyNotWritable(), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            List<ArchiveEntry> sel = Selected();
            if (sel.Count == 0) return;
            if (Settings.GetBool("ConfirmDelete", true))
            {
                string what = sel.Count == 1 ? "\"" + sel[0].Name + "\"" : sel.Count + " item";
                if (MessageBox.Show(this, "Hapus " + what + " dari arsip?\r\nTindakan ini tidak bisa dibatalkan.", AppInfo.Name,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            }
            // folder implisit: hapus semua isinya
            List<string> names = new List<string>();
            foreach (ArchiveEntry e in sel)
            {
                if (e.IsDir && e.Implicit)
                {
                    string pre = e.Path + "\\";
                    foreach (ArchiveEntry x in listing.Entries) if (x.Path.StartsWith(pre, StringComparison.OrdinalIgnoreCase)) names.Add(x.Path);
                }
                else names.Add(e.Path);
            }
            if (listing.HeadersEncrypted && string.IsNullOrEmpty(password)) { if (!EnsurePw(listing.Entries)) return; }
            string arc = archivePath, pw = password;
            RunResult r = ProgressForm.RunJob(this, "Menghapus", delegate(ProgressForm pf) { return Ops.Delete(pf, arc, names, pw); });
            AfterModify(r, "Gagal menghapus:");
        }

        void RenameSelected()
        {
            if (!IsOpen) return;
            if (!IsWritable) { MessageBox.Show(this, WhyNotWritable(), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            List<ArchiveEntry> sel = Selected();
            if (sel.Count != 1) return;
            ArchiveEntry e = sel[0];
            if (e.IsDir && e.Implicit)
            {
                MessageBox.Show(this, "Folder ini tidak punya entri sendiri di arsip sehingga tidak bisa diganti namanya langsung.", AppInfo.Name);
                return;
            }
            string nn = InputDialog.Ask(this, "Ganti nama", "Nama baru untuk \"" + e.Name + "\":", e.Name);
            if (nn == null) return;
            nn = nn.Trim();
            if (nn == e.Name) return;
            if (!Engine.IsValidFileName(nn))
            {
                MessageBox.Show(this, "Nama tidak valid. Jangan gunakan \\ / : * ? \" < > |", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int i = e.Path.LastIndexOf('\\');
            string newPath = (i >= 0 ? e.Path.Substring(0, i + 1) : "") + nn;
            foreach (ArchiveEntry x in listing.Entries)
            {
                if (string.Equals(x.Path, newPath, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, "Sudah ada item dengan nama itu.", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            if (listing.HeadersEncrypted && string.IsNullOrEmpty(password)) { if (!EnsurePw(listing.Entries)) return; }
            string arc = archivePath, pw = password, oldp = e.Path;
            RunResult r = ProgressForm.RunJob(this, "Ganti nama", delegate(ProgressForm pf) { return Ops.Rename(pf, arc, oldp, newPath, pw); });
            AfterModify(r, "Gagal mengganti nama:");
        }

        void ShowInfo()
        {
            if (!IsOpen) return;
            int files = 0, dirs = 0, encFiles = 0;
            long size = 0, packed = 0;
            Dictionary<string, int> methods = new Dictionary<string, int>();
            foreach (ArchiveEntry e in listing.Entries)
            {
                if (e.IsDir) { dirs++; continue; }
                files++; size += e.Size; packed += e.Packed;
                if (e.Encrypted) encFiles++;
                if (e.Method.Length > 0) { int c; methods.TryGetValue(e.Method, out c); methods[e.Method] = c + 1; }
            }
            long phys = listing.PhysicalSize;
            try { if (phys == 0) phys = new FileInfo(archivePath).Length; } catch { }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("File arsip     : " + archivePath);
            sb.AppendLine("Format         : " + ArchiveType.ToUpperInvariant());
            sb.AppendLine("Ukuran arsip   : " + Engine.FormatSize(phys) + " (" + phys.ToString("N0") + " byte)");
            sb.AppendLine("Isi            : " + files + " file, " + Math.Max(dirs, folders.Count - 1) + " folder");
            sb.AppendLine("Ukuran asli    : " + Engine.FormatSize(size) + " (" + size.ToString("N0") + " byte)");
            if (size > 0 && packed > 0) sb.AppendLine("Rasio kompresi : " + Math.Round(packed * 100.0 / size, 1) + "%  (hemat " + Engine.FormatSize(Math.Max(0, size - packed)) + ")");
            sb.AppendLine("Solid          : " + (listing.Solid ? "Ya" : "Tidak"));
            sb.AppendLine("Multi-volume   : " + (listing.MultiVolume ? "Ya (" + listing.Volumes + " volume)" : "Tidak"));
            sb.AppendLine("Password       : " + (listing.HeadersEncrypted ? "Ya (nama file juga terenkripsi)" : (encFiles > 0 ? "Ya (" + encFiles + " file terenkripsi)" : "Tidak")));
            sb.AppendLine("Bisa diubah    : " + (IsWritable ? "Ya" : "Tidak (hanya baca)"));
            if (methods.Count > 0)
            {
                sb.Append("Metode         : ");
                bool first = true;
                foreach (KeyValuePair<string, int> kv in methods) { if (!first) sb.Append(", "); sb.Append(kv.Key + " (" + kv.Value + ")"); first = false; }
                sb.AppendLine();
            }
            if (listing.Comment.Length > 0) sb.AppendLine("\r\nKomentar arsip:\r\n" + listing.Comment);
            try
            {
                FileInfo fi = new FileInfo(archivePath);
                sb.AppendLine("Dibuat         : " + fi.CreationTime.ToString("yyyy-MM-dd HH:mm"));
                sb.AppendLine("Diubah         : " + fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm"));
            }
            catch { }
            TextDialog.Show(this, "Info arsip - " + Path.GetFileName(archivePath), sb.ToString());
        }

        void ConvertArchive()
        {
            if (!IsOpen) return;
            if (!EnsurePw(listing.Entries)) return;
            string arc = archivePath, pw = password;
            string tmp = null;
            RunResult r = ProgressForm.RunJob(this, "Menyiapkan konversi", delegate(ProgressForm pf) { return Ops.ExtractToTemp(pf, arc, null, pw, true, out tmp); });
            if (r == null || !r.Ok)
            {
                if (r != null && !r.Canceled) MessageBox.Show(this, "Gagal membaca isi arsip:\r\n\r\n" + r.ErrorSummary, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try
            {
                List<string> src = new List<string>();
                foreach (string d in Directory.GetDirectories(tmp)) src.Add(d);
                foreach (string f in Directory.GetFiles(tmp)) src.Add(f);
                string baseDir = parents.Count > 0 ? Path.GetDirectoryName(RootArchivePath()) : Path.GetDirectoryName(archivePath);
                string sug = Path.Combine(baseDir, ExtractDialog.ArchiveBaseName(archivePath) + " (konversi).7z");
                CreateOptions o;
                using (CreateDialog d = new CreateDialog(src, sug, true))
                {
                    d.Text = "Konversi " + Path.GetFileName(archivePath) + " - " + AppInfo.TitleWithVersion;
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    o = d.Options;
                }
                if (Actions.RunCreate(this, o, null))
                {
                    if (MessageBox.Show(this, "Konversi selesai:\r\n" + o.ArchivePath + "\r\n\r\nTampilkan di Explorer?", AppInfo.Name,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        Actions.SelectInExplorer(File.Exists(o.ArchivePath) ? o.ArchivePath : o.ArchivePath + ".001");
                }
            }
            finally
            {
                try { Directory.Delete(tmp, true); } catch { }
            }
        }

        void ChecksumFiles()
        {
            using (OpenFileDialog od = new OpenFileDialog())
            {
                od.Multiselect = true; od.Title = "Pilih file untuk dihitung checksum-nya";
                if (od.ShowDialog(this) != DialogResult.OK) return;
                ShowHash(new List<string>(od.FileNames));
            }
        }

        void ShowHash(List<string> files)
        {
            RunResult r = ProgressForm.RunJob(this, "Checksum", delegate(ProgressForm pf) { return Ops.Hash(pf, files); });
            if (r == null || r.Canceled) return;
            TextDialog.Show(this, "Checksum CRC32 & SHA-256", r.Output.Trim() + (r.Ok ? "" : "\r\n\r\n" + r.ErrorSummary));
        }

        void ChecksumSelected()
        {
            if (!IsOpen) return;
            List<ArchiveEntry> sel = new List<ArchiveEntry>();
            foreach (ArchiveEntry e in Selected()) if (!e.IsDir) sel.Add(e);
            if (sel.Count == 0) { MessageBox.Show(this, "Pilih file (bukan folder) di daftar.", AppInfo.Name); return; }
            if (!EnsurePw(sel)) return;
            string arc = archivePath, pw = password, tmp = null;
            List<string> names = new List<string>();
            foreach (ArchiveEntry e in sel) names.Add(e.Path);
            RunResult r = ProgressForm.RunJob(this, "Menyiapkan", delegate(ProgressForm pf) { return Ops.ExtractToTemp(pf, arc, names, pw, true, out tmp); });
            if (r == null || !r.Ok) return;
            List<string> files = new List<string>();
            foreach (ArchiveEntry e in sel)
            {
                string f = Path.Combine(tmp, e.Path);
                if (File.Exists(f)) files.Add(f);
            }
            if (files.Count > 0) ShowHash(files);
            try { Directory.Delete(tmp, true); } catch { }
        }

        void CopyNames()
        {
            StringBuilder sb = new StringBuilder();
            foreach (ArchiveEntry e in Selected()) sb.AppendLine(e.Path);
            if (sb.Length > 0) { try { Clipboard.SetText(sb.ToString()); } catch { } }
        }

        void MakeDefault()
        {
            try
            {
                string msg = FileAssoc.MakeDefault();
                MessageBox.Show(this, msg, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Gagal: " + ex.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void ContextMenuSet(bool on)
        {
            try
            {
                if (on) FileAssoc.InstallContextMenu(); else FileAssoc.RemoveContextMenu();
                MessageBox.Show(this, on ? "Menu klik kanan ArsipPro terpasang. Klik kanan file/folder di Explorer untuk mencoba."
                                         : "Menu klik kanan untuk pengguna ini dihapus.\r\n(Menu yang dipasang oleh Setup dihapus lewat uninstall.)",
                    AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Gagal: " + ex.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void OpenSettings()
        {
            using (SettingsDialog d = new SettingsDialog())
            {
                if (d.ShowDialog(this) == DialogResult.OK) ApplyTheme();
            }
        }

        void CreateDemo()
        {
            string dir;
            RunResult r = Demo.Create(this, out dir);
            if (r == null) return;
            if (!r.Ok && !r.Canceled) { MessageBox.Show(this, "Data demo gagal dibuat:\r\n\r\n" + r.ErrorSummary, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
            if (r.Canceled) return;
            PasswordStore.Add("Demo ArsipPro (demo123)", Demo.Password);
            MessageBox.Show(this, "Data demo dibuat di:\r\n" + dir + "\r\n\r\n" + Demo.Description, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Actions.OpenFolder(dir);
            string zip = Path.Combine(dir, "Demo-ZIP.zip");
            if (File.Exists(zip)) { parents.Clear(); OpenArchive(zip, null); }
        }

        // ===================== DRAG & DROP =====================
        void OnDragEnter(object s, DragEventArgs e)
        {
            if (e.Data.GetDataPresent("ArsipProInternal")) { e.Effect = DragDropEffects.None; return; }
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        void OnDragDrop(object s, DragEventArgs e)
        {
            if (e.Data.GetDataPresent("ArsipProInternal")) return;
            string[] fs = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (fs == null || fs.Length == 0) return;
            List<string> files = new List<string>(fs);
            BeginInvoke((MethodInvoker)delegate { HandleDrop(files); });
        }

        void HandleDrop(List<string> files)
        {
            bool single = files.Count == 1 && File.Exists(files[0]) && Engine.IsArchiveFile(files[0]);
            if (!IsOpen)
            {
                if (single) { parents.Clear(); OpenArchive(files[0], null); }
                else
                {
                    string p = Actions.CreateWithDialog(this, files);
                    if (p != null && File.Exists(p)) OpenArchive(p, null);
                }
                return;
            }
            if (IsWritable)
            {
                string where = Path.GetFileName(archivePath) + (currentFolder.Length > 0 ? "\\" + currentFolder : "");
                string q = "Tambahkan " + files.Count + " item ke:\r\n" + where + " ?";
                if (single) q += "\r\n\r\n(Pilih No untuk MEMBUKA arsip yang diseret.)";
                DialogResult r = MessageBox.Show(this, q, AppInfo.Name, single ? MessageBoxButtons.YesNoCancel : MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.Yes) AddFiles(files);
                else if (r == DialogResult.No && single) { parents.Clear(); OpenArchive(files[0], null); }
                return;
            }
            if (single) { parents.Clear(); OpenArchive(files[0], null); return; }
            MessageBox.Show(this, WhyNotWritable(), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void OnItemDrag(object s, ItemDragEventArgs e)
        {
            if (!IsOpen) return;
            List<ArchiveEntry> sel = Selected();
            if (sel.Count == 0) return;
            if (!EnsurePw(sel)) return;
            string arc = archivePath, pw = password, tmp = null;
            List<string> names = NamesFor(sel);
            RunResult r = ProgressForm.RunJob(this, "Menyiapkan file", delegate(ProgressForm pf) { return Ops.ExtractToTemp(pf, arc, names, pw, true, out tmp); });
            if (r == null || !r.Ok)
            {
                if (r != null && !r.Canceled) MessageBox.Show(this, "Gagal:\r\n" + r.ErrorSummary, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            List<string> paths = new List<string>();
            foreach (ArchiveEntry a in sel)
            {
                string p = Path.Combine(tmp, a.Path);
                if (File.Exists(p) || Directory.Exists(p)) paths.Add(p);
            }
            if (paths.Count == 0) return;
            DataObject d = new DataObject();
            d.SetData(DataFormats.FileDrop, paths.ToArray());
            d.SetData("ArsipProInternal", "1");
            list.DoDragDrop(d, DragDropEffects.Copy);
        }

        // ===================== LAIN-LAIN =====================
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Settings.SetBool("WinMax", WindowState == FormWindowState.Maximized);
            if (WindowState == FormWindowState.Normal)
            {
                Settings.Set("WinW", Width.ToString());
                Settings.Set("WinH", Height.ToString());
            }
            Settings.Save();
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Backspace di luar kotak teks = naik folder
            if (keyData == Keys.Back && IsOpen && !(ActiveControl is TextBox)) { GoUp(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    class EntryComparer : IComparer
    {
        int col; bool asc;
        public EntryComparer(int c, bool a) { col = c; asc = a; }

        public int Compare(object x, object y)
        {
            ArchiveEntry a = (ArchiveEntry)((ListViewItem)x).Tag;
            ArchiveEntry b = (ArchiveEntry)((ListViewItem)y).Tag;
            if (a.IsDir != b.IsDir) return a.IsDir ? -1 : 1;  // folder selalu di atas
            int r;
            switch (col)
            {
                case 1: r = a.Size.CompareTo(b.Size); break;
                case 2: r = a.Packed.CompareTo(b.Packed); break;
                case 3:
                    double ra = a.Size > 0 ? (double)a.Packed / a.Size : 0, rb = b.Size > 0 ? (double)b.Packed / b.Size : 0;
                    r = ra.CompareTo(rb); break;
                case 4: r = a.Modified.CompareTo(b.Modified); break;
                case 5: r = string.Compare(Path.GetExtension(a.Name), Path.GetExtension(b.Name), StringComparison.OrdinalIgnoreCase); break;
                case 6: r = string.Compare(a.Crc, b.Crc, StringComparison.OrdinalIgnoreCase); break;
                case 7: r = a.Encrypted.CompareTo(b.Encrypted); break;
                case 8: r = string.Compare(a.Path, b.Path, StringComparison.CurrentCultureIgnoreCase); break;
                default: r = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); break;
            }
            if (r == 0 && col != 0) r = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            return asc ? r : -r;
        }
    }
}
