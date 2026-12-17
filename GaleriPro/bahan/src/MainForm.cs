using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;

namespace GaleriPro
{
    class ItemTag
    {
        public bool IsDir;
        public string Path;
        public long Size;
        public DateTime Modified;
    }

    class MainForm : Form
    {
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);

        // ---- kontrol ----
        MenuStrip menu;
        ToolStrip tool;
        ToolStripTextBox txtAddress, txtSearch;
        ToolStripComboBox cboRating;
        TreeView tree;
        ListView list;
        PictureBox preview;
        TextBox info;
        SplitContainer splitMain, splitRight;
        StatusStrip status;
        ToolStripStatusLabel lblCount, lblSel;
        ToolStripMenuItem mnuFav, mnuSort, mnuSize, mnuViewThumb, mnuViewDetail, mnuPreview;
        System.Windows.Forms.Timer selTimer;

        // ---- data ----
        string currentDir;
        List<ItemTag> dirs = new List<ItemTag>();
        List<ItemTag> files = new List<ItemTag>();
        List<string> shown = new List<string>();
        Dictionary<string, ListViewItem> itemMap = new Dictionary<string, ListViewItem>(StringComparer.OrdinalIgnoreCase);
        Stack<string> history = new Stack<string>();
        ImageList thumbs;
        Dictionary<string, int> thumbIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int thumbSize = 128;
        int gen = 0, previewGen = 0;
        int sortMode = 0;
        bool sortDesc = false;
        bool draggingOut = false;
        string startPath;

        public MainForm(string startPath)
        {
            this.startPath = startPath;
            Text = AppInfo.Title + "  -  " + AppInfo.Credit;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            KeyPreview = true;
            AllowDrop = true;

            thumbSize = Math.Max(96, Math.Min(256, Db.GetSettingInt("ThumbSize", 128)));
            sortMode = Math.Max(0, Math.Min(3, Db.GetSettingInt("Sort", 0)));
            sortDesc = Db.GetSetting("SortDesc", "0") == "1";

            Width = Math.Max(800, Db.GetSettingInt("W", 1200));
            Height = Math.Max(550, Db.GetSettingInt("H", 760));
            StartPosition = FormStartPosition.CenterScreen;
            if (Db.GetSetting("Max", "0") == "1") WindowState = FormWindowState.Maximized;

            BuildUi();
            CreateImageList();
            if (Db.GetSetting("View", "T") == "D") SetView(false);
            if (Db.GetSetting("Preview", "1") == "0") TogglePreview();

            selTimer = new System.Windows.Forms.Timer();
            selTimer.Interval = 180;
            selTimer.Tick += delegate { selTimer.Stop(); UpdatePreview(); };

            Load += OnLoadForm;
            HandleCreated += delegate { Icons.DarkTitleBar(this); };
            FormClosing += OnClosingForm;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
        }

        // ================== UI ==================
        void BuildUi()
        {
            // --- Menu ---
            menu = new MenuStrip();
            ToolStripMenuItem mFile = new ToolStripMenuItem("&File");
            mFile.DropDownItems.Add(Mi("Buka Folder...", Keys.Control | Keys.O, delegate { BrowseFolder(); }));
            mFile.DropDownItems.Add(Mi("Buka File Gambar...", Keys.Control | Keys.Shift | Keys.O, delegate { OpenFileDlg(); }));
            mFile.DropDownItems.Add(Mi("Buka Folder Demo Foto", Keys.None, delegate { OpenDemo(); }));
            mFile.DropDownItems.Add(Mi("Tempel Gambar dari Clipboard", Keys.Control | Keys.V, delegate { PasteImage(); }));
            mFile.DropDownItems.Add(Mi("Buka Folder Screenshot", Keys.None, delegate { Directory.CreateDirectory(ScreenCapture.Folder); Navigate(ScreenCapture.Folder); }));
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add(Mi("Lihat (Viewer)", Keys.None, delegate { OpenViewer(false); }));
            mFile.DropDownItems.Add(Mi("Salin ke Folder...", Keys.Control | Keys.Shift | Keys.C, delegate { CopyMoveTo(false); }));
            mFile.DropDownItems.Add(Mi("Pindah ke Folder...", Keys.Control | Keys.Shift | Keys.M, delegate { CopyMoveTo(true); }));
            mFile.DropDownItems.Add(Mi("Ganti Nama", Keys.F2, delegate { BeginRename(); }));
            mFile.DropDownItems.Add(Mi("Hapus (Recycle Bin)", Keys.Delete, delegate { DeleteSelected(); }));
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add(Mi("Tampilkan di Explorer", Keys.Control | Keys.E, delegate { ShowInExplorer(); }));
            mFile.DropDownItems.Add(Mi("Jadikan Wallpaper", Keys.Control | Keys.W, delegate { SetWallpaper(); }));
            ToolStripMenuItem mPrint = Mi("Print... (biasa / ukuran foto)", Keys.Control | Keys.P, delegate { PrintSelected(); });
            mPrint.Image = Icons.Get("print", 16);
            mFile.DropDownItems.Add(mPrint);
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add(Mi("Keluar", Keys.Alt | Keys.F4, delegate { Close(); }));

            ToolStripMenuItem mView = new ToolStripMenuItem("&Lihat");
            mnuViewThumb = Mi("Thumbnail", Keys.F7, delegate { SetView(true); });
            mnuViewDetail = Mi("Detail", Keys.F8, delegate { SetView(false); });
            mnuViewThumb.Checked = true;
            mView.DropDownItems.Add(mnuViewThumb);
            mView.DropDownItems.Add(mnuViewDetail);
            mnuSize = new ToolStripMenuItem("Ukuran Thumbnail");
            foreach (int s in new int[] { 96, 128, 160, 200, 256 })
            {
                int sz = s;
                ToolStripMenuItem it = Mi(s + " px", Keys.None, delegate { SetThumbSize(sz); });
                it.Tag = s; it.Checked = s == thumbSize;
                mnuSize.DropDownItems.Add(it);
            }
            mView.DropDownItems.Add(mnuSize);
            mnuSort = new ToolStripMenuItem("Urutkan");
            string[] sorts = { "Nama", "Tanggal diubah", "Ukuran", "Tipe" };
            for (int i = 0; i < sorts.Length; i++)
            {
                int m = i;
                ToolStripMenuItem it = Mi(sorts[i], Keys.None, delegate { sortMode = m; UpdateSortMenu(); ApplyFilter(); });
                it.Tag = i;
                mnuSort.DropDownItems.Add(it);
            }
            mnuSort.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem desc = Mi("Menurun (Z-A / terbaru)", Keys.None, delegate { sortDesc = !sortDesc; UpdateSortMenu(); ApplyFilter(); });
            desc.Tag = "desc";
            mnuSort.DropDownItems.Add(desc);
            mView.DropDownItems.Add(mnuSort);
            mnuPreview = Mi("Panel Pratinjau && Info", Keys.F9, delegate { TogglePreview(); });
            mnuPreview.Checked = true;
            mView.DropDownItems.Add(mnuPreview);
            mView.DropDownItems.Add(new ToolStripSeparator());
            mView.DropDownItems.Add(Mi("Slideshow", Keys.F6, delegate { OpenViewer(true); }));
            mView.DropDownItems.Add(Mi("Muat Ulang", Keys.F5, delegate { RefreshFolder(true); }));
            mView.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem startLast = Mi("Saat dibuka, mulai dari folder terakhir (bukan Desktop)", Keys.None, delegate
            {
                bool on = Db.GetSetting("StartLast", "0") != "1";
                Db.SetSetting("StartLast", on ? "1" : "0"); Db.SaveSettings();
            });
            mView.DropDownItems.Add(startLast);
            mView.DropDownOpening += delegate { startLast.Checked = Db.GetSetting("StartLast", "0") == "1"; };

            ToolStripMenuItem mEdit = new ToolStripMenuItem("&Edit");
            mEdit.DropDownItems.Add(Mi("Pilih Semua", Keys.Control | Keys.A, delegate { SelectAll(); }));
            ToolStripMenuItem mRate = new ToolStripMenuItem("Rating");
            for (int r = 0; r <= 5; r++)
            {
                int rr = r;
                mRate.DropDownItems.Add(Mi(r == 0 ? "Tanpa rating" : r + " bintang", Keys.Control | (Keys)((int)Keys.D0 + r), delegate { SetRating(rr); }));
            }
            mEdit.DropDownItems.Add(mRate);
            ToolStripMenuItem mLabel = new ToolStripMenuItem("Label Warna");
            foreach (string l in Db.Labels)
            {
                string ll = l;
                mLabel.DropDownItems.Add(Mi(l.Length == 0 ? "Tanpa label" : l, Keys.None, delegate { SetLabel(ll); }));
            }
            mEdit.DropDownItems.Add(mLabel);
            mEdit.DropDownItems.Add(Mi("Tag / Kata Kunci...", Keys.Control | Keys.T, delegate { EditTags(); }));
            mEdit.DropDownItems.Add(new ToolStripSeparator());
            mEdit.DropDownItems.Add(Mi("Putar Kiri", Keys.Control | Keys.L, delegate { RotateSelected(RotateFlipType.Rotate270FlipNone); }));
            mEdit.DropDownItems.Add(Mi("Putar Kanan", Keys.Control | Keys.R, delegate { RotateSelected(RotateFlipType.Rotate90FlipNone); }));

            ToolStripMenuItem mTools = new ToolStripMenuItem("&Alat");
            mTools.DropDownItems.Add(Mi("Proses Batch (ganti nama / ukuran / format)...", Keys.Control | Keys.B, delegate { OpenBatch(); }));
            ToolStripMenuItem stu = Mi("Studio Kreatif ala CapCut (foto terpilih)...", Keys.None, delegate { OpenStudio(); });
            stu.Image = Icons.Get("studio", 16);
            mTools.DropDownItems.Add(stu);
            ToolStripMenuItem col = Mi("Buat Kolase dari foto terpilih (2-9)...", Keys.None, delegate { OpenCollage(); });
            col.Image = Icons.Get("collage", 16);
            mTools.DropDownItems.Add(col);

            mTools.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem prt = Mi("Print Screen langsung ke GaleriPro", Keys.None, delegate { TogglePrintScreen(); });
            prt.Image = Icons.Get("camera", 16);
            mTools.DropDownOpening += delegate { prt.Checked = TrayManager.Enabled; };
            mTools.DropDownItems.Add(prt);
            mTools.DropDownItems.Add(Mi("Pengaturan Screenshot (folder, format)...", Keys.None, delegate { using (ShotSettingsDialog d = new ShotSettingsDialog()) d.ShowDialog(this); }));
            mTools.DropDownItems.Add(Mi("Tangkap Area Layar Sekarang", Keys.None, delegate { CaptureNow(2); }));
            mTools.DropDownItems.Add(Mi("Tangkap Layar Penuh Sekarang", Keys.None, delegate { CaptureNow(0); }));
            mTools.DropDownItems.Add(new ToolStripSeparator());
            mTools.DropDownItems.Add(Mi("Jadikan aplikasi foto default", Keys.None, delegate
            {
                try { ShellUtil.SetDefault(this, false); }
                catch (Exception ex) { Info("Gagal: " + ex.Message); }
            }));
            mTools.DropDownItems.Add(Mi("Daftarkan ke menu 'Open with' Windows", Keys.None, delegate { RegisterOpenWith(true); }));
            mTools.DropDownItems.Add(Mi("Hapus dari menu 'Open with'", Keys.None, delegate { RegisterOpenWith(false); }));
            mTools.DropDownItems.Add(Mi("Buka folder data aplikasi", Keys.None, delegate { SafeExplorer(Db.Dir, false); }));

            mnuFav = new ToolStripMenuItem("F&avorit");
            ToolStripMenuItem mHelp = new ToolStripMenuItem("&Bantuan");
            mHelp.DropDownItems.Add(Mi("Pintasan Keyboard", Keys.None, delegate { ShowShortcuts(); }));
            mHelp.DropDownItems.Add(Mi("Tentang && Changelog", Keys.F1, delegate { new AboutDialog().ShowDialog(this); }));

            menu.Items.AddRange(new ToolStripItem[] { mFile, mView, mEdit, mTools, mnuFav, mHelp });
            ToolStripLabel badge = new ToolStripLabel(Theme.Badge);
            badge.Alignment = ToolStripItemAlignment.Right;
            badge.BackColor = Theme.Accent;
            badge.ForeColor = Color.White;
            badge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            badge.ToolTipText = AppInfo.Title + " - " + AppInfo.Credit;
            menu.Items.Add(badge);
            Theme.Apply(menu);
            badge.ForeColor = Color.White;
            BuildFavMenu();

            // --- Toolbar ---
            tool = new ToolStrip();
            tool.GripStyle = ToolStripGripStyle.Hidden;
            tool.Padding = new Padding(6, 4, 6, 4);
            tool.ImageScalingSize = new Size(20, 20);
            tool.Items.Add(Tb("back", "", "Kembali (Backspace)", delegate { GoBack(); }));
            tool.Items.Add(Tb("up", "", "Folder induk (Alt+Atas)", delegate { GoUp(); }));
            tool.Items.Add(Tb("refresh", "", "Muat ulang (F5)", delegate { RefreshFolder(true); }));
            tool.Items.Add(new ToolStripSeparator());
            txtAddress = new ToolStripTextBox();
            txtAddress.AutoSize = false;
            txtAddress.Width = 380;
            txtAddress.BackColor = Theme.Panel2; txtAddress.ForeColor = Theme.Text;
            txtAddress.BorderStyle = BorderStyle.FixedSingle;
            txtAddress.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; GoAddress(); }
            };
            tool.Items.Add(txtAddress);
            tool.Items.Add(Tb("forward", "", "Buka alamat folder (Enter)", delegate { GoAddress(); }));
            tool.Items.Add(new ToolStripSeparator());
            tool.Items.Add(new ToolStripLabel("Cari:"));
            txtSearch = new ToolStripTextBox();
            txtSearch.AutoSize = false;
            txtSearch.Width = 150;
            txtSearch.BackColor = Theme.Panel2; txtSearch.ForeColor = Theme.Text;
            txtSearch.BorderStyle = BorderStyle.FixedSingle;
            txtSearch.ToolTipText = "Cari nama file atau tag";
            txtSearch.TextChanged += delegate { ApplyFilter(); };
            tool.Items.Add(txtSearch);
            cboRating = new ToolStripComboBox();
            cboRating.DropDownStyle = ComboBoxStyle.DropDownList;
            cboRating.Items.AddRange(new object[] { "Semua rating", ">= 1 bintang", ">= 2 bintang", ">= 3 bintang", ">= 4 bintang", "5 bintang" });
            cboRating.SelectedIndex = 0;
            cboRating.BackColor = Theme.Panel2; cboRating.ForeColor = Theme.Text;
            cboRating.FlatStyle = FlatStyle.Flat;
            cboRating.SelectedIndexChanged += delegate { ApplyFilter(); };
            tool.Items.Add(cboRating);
            tool.Items.Add(new ToolStripSeparator());
            tool.Items.Add(Tb("view", "Lihat", "Buka di viewer (Enter)", delegate { OpenViewer(false); }));
            tool.Items.Add(Tb("play", "Slideshow", "Slideshow (F6)", delegate { OpenViewer(true); }));
            tool.Items.Add(Tb("batch", "Batch", "Proses banyak file (Ctrl+B)", delegate { OpenBatch(); }));
            tool.Items.Add(Tb("print", "Print", "Print foto terpilih (Ctrl+P)", delegate { PrintSelected(); }));
            tool.Items.Add(Tb("delete", "Hapus", "Hapus ke Recycle Bin (Del)", delegate { DeleteSelected(); }));
            Theme.Apply(tool);

            // --- Tree ---
            tree = new TreeView();
            tree.Dock = DockStyle.Fill;
            tree.BackColor = Theme.Panel;
            tree.ForeColor = Theme.Text;
            tree.BorderStyle = BorderStyle.None;
            tree.HideSelection = false;
            tree.ShowLines = false;
            tree.FullRowSelect = true;
            tree.ItemHeight = 22;
            tree.BeforeExpand += OnTreeExpand;
            tree.AfterSelect += delegate(object s, TreeViewEventArgs e)
            {
                if (e.Action != TreeViewAction.Unknown && e.Node.Tag is string) Navigate((string)e.Node.Tag);
            };
            FillTreeRoots();

            // --- List ---
            list = new ListView();
            list.Dock = DockStyle.Fill;
            list.BackColor = Theme.Back;
            list.ForeColor = Theme.Text;
            list.BorderStyle = BorderStyle.None;
            list.View = View.LargeIcon;
            list.MultiSelect = true;
            list.HideSelection = false;
            list.LabelEdit = true;
            list.OwnerDraw = true;
            list.FullRowSelect = true;
            list.Columns.Add("Nama", 260);
            list.Columns.Add("Ukuran", 80, HorizontalAlignment.Right);
            list.Columns.Add("Diubah", 130);
            list.Columns.Add("Tipe", 60);
            list.Columns.Add("Rating", 60);
            list.Columns.Add("Label", 70);
            list.Columns.Add("Tag", 200);
            list.DrawItem += OnDrawItem;
            list.DrawSubItem += delegate(object s, DrawListViewSubItemEventArgs e) { e.DrawDefault = true; };
            list.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e) { e.DrawDefault = true; };
            list.ItemActivate += delegate { ActivateItem(); };
            list.SelectedIndexChanged += delegate { selTimer.Stop(); selTimer.Start(); };
            list.AfterLabelEdit += OnAfterLabelEdit;
            list.BeforeLabelEdit += delegate(object s, LabelEditEventArgs e)
            {
                ItemTag t = list.Items[e.Item].Tag as ItemTag;
                if (t == null || t.IsDir) e.CancelEdit = true;
            };
            list.ItemDrag += OnItemDrag;
            list.KeyDown += OnListKey;
            list.MouseUp += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right) ShowContextMenu(e.Location);
            };
            list.HandleCreated += delegate { SetSpacing(); };
            list.Resize += delegate { list.Invalidate(); };

            // --- Preview ---
            preview = new PictureBox();
            preview.Dock = DockStyle.Top;
            preview.Height = 260;
            preview.SizeMode = PictureBoxSizeMode.Zoom;
            preview.BackColor = Color.FromArgb(22, 23, 26);
            preview.DoubleClick += delegate { OpenViewer(false); };
            info = new TextBox();
            info.Dock = DockStyle.Fill;
            info.Multiline = true;
            info.ReadOnly = true;
            info.ScrollBars = ScrollBars.Vertical;
            info.BackColor = Theme.Panel;
            info.ForeColor = Theme.Text;
            info.BorderStyle = BorderStyle.None;
            info.Font = new Font("Segoe UI", 9f);

            splitRight = new SplitContainer();
            splitRight.Dock = DockStyle.Fill;
            splitRight.BackColor = Theme.Panel2;
            splitRight.Panel1.Controls.Add(list);
            Panel infoPanel = new Panel();
            infoPanel.Dock = DockStyle.Fill;
            infoPanel.Padding = new Padding(8);
            infoPanel.BackColor = Theme.Panel;
            infoPanel.Controls.Add(info);
            infoPanel.Controls.Add(preview);
            splitRight.Panel2.Controls.Add(infoPanel);

            splitMain = new SplitContainer();
            splitMain.Dock = DockStyle.Fill;
            splitMain.BackColor = Theme.Panel2;
            splitMain.Panel1.Controls.Add(tree);
            splitMain.Panel2.Controls.Add(splitRight);

            // --- Status ---
            status = new StatusStrip();
            lblCount = new ToolStripStatusLabel("");
            lblSel = new ToolStripStatusLabel("");
            lblSel.Spring = true;
            lblSel.TextAlign = ContentAlignment.MiddleLeft;
            ToolStripStatusLabel lblCredit = new ToolStripStatusLabel(AppInfo.Credit);
            ToolStripStatusLabel lblVer = new ToolStripStatusLabel(Theme.Badge);
            lblVer.BackColor = Theme.Accent;
            status.Items.AddRange(new ToolStripItem[] { lblCount, lblSel, lblCredit, lblVer });
            Theme.Apply(status);
            lblVer.ForeColor = Color.White;
            lblCredit.ForeColor = Theme.Dim;

            Controls.Add(splitMain);
            Controls.Add(tool);
            Controls.Add(menu);
            Controls.Add(status);
            MainMenuStrip = menu;
        }

        ToolStripMenuItem Mi(string text, Keys keys, EventHandler click)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(text);
            // Del, F2 dan Ctrl+A hanya ditampilkan (ditangani di daftar) supaya kotak teks tetap normal
            if (keys == Keys.Delete) it.ShortcutKeyDisplayString = "Del";
            else if (keys == Keys.F2) it.ShortcutKeyDisplayString = "F2";
            else if (keys == (Keys.Control | Keys.A)) it.ShortcutKeyDisplayString = "Ctrl+A";
            else if (keys == (Keys.Control | Keys.V)) it.ShortcutKeyDisplayString = "Ctrl+V";
            else if (keys != Keys.None)
            {
                try { it.ShortcutKeys = keys; }
                catch { it.ShortcutKeyDisplayString = keys.ToString(); }
            }
            it.Click += click;
            return it;
        }

        ToolStripButton Tb(string text, string tip, EventHandler click)
        {
            ToolStripButton b = new ToolStripButton(text);
            b.ToolTipText = tip;
            b.DisplayStyle = ToolStripItemDisplayStyle.Text;
            b.Click += click;
            return b;
        }

        ToolStripButton Tb(string icon, string text, string tip, EventHandler click)
        {
            ToolStripButton b = new ToolStripButton(text, Icons.Get(icon, 20));
            b.ToolTipText = tip;
            b.DisplayStyle = text.Length == 0 ? ToolStripItemDisplayStyle.Image : ToolStripItemDisplayStyle.ImageAndText;
            b.Padding = new Padding(3, 2, 3, 2);
            b.Click += click;
            return b;
        }

        void OnLoadForm(object sender, EventArgs e)
        {
            try { splitMain.SplitterDistance = Math.Max(150, Db.GetSettingInt("TreeW", 240)); } catch { }
            try { splitRight.SplitterDistance = Math.Max(300, splitRight.Width - Db.GetSettingInt("InfoW", 300)); } catch { }
            SetSpacing();

            string target = null, openFile = null;
            if (!string.IsNullOrEmpty(startPath))
            {
                try
                {
                    string full = Path.GetFullPath(startPath.Trim('"'));
                    if (Directory.Exists(full)) target = full;
                    else if (File.Exists(full)) { target = Path.GetDirectoryName(full); openFile = full; }
                }
                catch { }
            }
            if (target == null)
            {
                // default: selalu mulai dari Desktop (bisa diubah: Lihat > Saat dibuka, mulai dari folder terakhir)
                string last = Db.GetSetting("Last", "");
                if (Db.GetSetting("StartLast", "0") == "1" && Directory.Exists(last)) target = last;
                else target = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            }
            if (!Directory.Exists(target)) target = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            Navigate(target);
            if (openFile != null)
            {
                SelectPath(openFile);
                int idx = IndexOfShown(openFile);
                if (idx >= 0) ShowViewer(idx, false);
                else ShowViewerSingle(openFile);
            }
        }

        void OnClosingForm(object sender, FormClosingEventArgs e)
        {
            gen++;
            if (WindowState == FormWindowState.Normal) { Db.SetSetting("W", Width.ToString()); Db.SetSetting("H", Height.ToString()); }
            Db.SetSetting("Max", WindowState == FormWindowState.Maximized ? "1" : "0");
            Db.SetSetting("ThumbSize", thumbSize.ToString());
            Db.SetSetting("View", list.View == View.Details ? "D" : "T");
            Db.SetSetting("Sort", sortMode.ToString());
            Db.SetSetting("SortDesc", sortDesc ? "1" : "0");
            Db.SetSetting("Preview", splitRight.Panel2Collapsed ? "0" : "1");
            Db.SetSetting("TreeW", splitMain.SplitterDistance.ToString());
            if (!splitRight.Panel2Collapsed) Db.SetSetting("InfoW", (splitRight.Width - splitRight.SplitterDistance).ToString());
            if (currentDir != null) Db.SetSetting("Last", currentDir);
            Db.SaveSettings();
        }

        // ================== Tree ==================
        void AddRoot(string text, string path)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;
            TreeNode n = new TreeNode(text);
            n.Tag = path;
            n.Nodes.Add(new TreeNode("..."));
            tree.Nodes.Add(n);
        }

        void FillTreeRoots()
        {
            tree.Nodes.Clear();
            AddRoot("Desktop", Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            AddRoot("Gambar Saya", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
            AddRoot("Dokumen", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            AddRoot("Unduhan", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType == DriveType.CDRom) { AddRoot("CD/DVD (" + d.Name.TrimEnd('\\') + ")", d.Name); continue; }
                    string label = "";
                    if (d.DriveType != DriveType.Network && d.IsReady) label = d.VolumeLabel;
                    if (label.Length == 0) label = d.DriveType == DriveType.Removable ? "Removable" : (d.DriveType == DriveType.Network ? "Jaringan" : "Disk Lokal");
                    TreeNode n = new TreeNode(label + " (" + d.Name.TrimEnd('\\') + ")");
                    n.Tag = d.Name;
                    n.Nodes.Add(new TreeNode("..."));
                    tree.Nodes.Add(n);
                }
                catch { }
            }
        }

        void OnTreeExpand(object sender, TreeViewCancelEventArgs e)
        {
            TreeNode n = e.Node;
            if (n.Nodes.Count == 1 && n.Nodes[0].Tag == null && n.Nodes[0].Text == "...")
            {
                n.Nodes.Clear();
                string path = n.Tag as string;
                try
                {
                    List<DirectoryInfo> subs = new List<DirectoryInfo>();
                    foreach (DirectoryInfo d in new DirectoryInfo(path).GetDirectories())
                    {
                        if ((d.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                        subs.Add(d);
                    }
                    subs.Sort(delegate(DirectoryInfo a, DirectoryInfo b) { return ImageUtil.NaturalCompare(a.Name, b.Name); });
                    tree.BeginUpdate();
                    foreach (DirectoryInfo d in subs)
                    {
                        TreeNode c = new TreeNode(d.Name);
                        c.Tag = d.FullName;
                        c.Nodes.Add(new TreeNode("..."));
                        n.Nodes.Add(c);
                    }
                    tree.EndUpdate();
                }
                catch { }
            }
        }

        // ================== Navigasi ==================
        public void Navigate(string path) { Navigate(path, true); }

        void Navigate(string path, bool pushHistory)
        {
            try { path = Path.GetFullPath(path); } catch { return; }
            if (!Directory.Exists(path))
            {
                MessageBox.Show(this, "Folder tidak ditemukan:\r\n" + path, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (pushHistory && currentDir != null && !string.Equals(currentDir, path, StringComparison.OrdinalIgnoreCase))
                history.Push(currentDir);
            bool sameDir = currentDir != null && string.Equals(currentDir, path, StringComparison.OrdinalIgnoreCase);
            currentDir = path;
            txtAddress.Text = path;
            if (!sameDir) ClearThumbs();
            ScanFolder();
            ApplyFilter();
        }

        void ScanFolder()
        {
            dirs.Clear(); files.Clear();
            try
            {
                DirectoryInfo di = new DirectoryInfo(currentDir);
                foreach (DirectoryInfo d in di.GetDirectories())
                {
                    if ((d.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                    ItemTag t = new ItemTag(); t.IsDir = true; t.Path = d.FullName; t.Modified = d.LastWriteTime;
                    dirs.Add(t);
                }
                foreach (FileInfo f in di.GetFiles())
                {
                    if ((f.Attributes & FileAttributes.Hidden) != 0) continue;
                    if (!ImageUtil.IsImage(f.Name)) continue;
                    ItemTag t = new ItemTag(); t.Path = f.FullName; t.Size = f.Length; t.Modified = f.LastWriteTime;
                    files.Add(t);
                }
            }
            catch (Exception ex)
            {
                lblSel.Text = "Tidak bisa membuka folder: " + ex.Message;
            }
        }

        public void RefreshFolder(bool reloadThumbs)
        {
            if (currentDir == null) return;
            List<string> sel = SelectedPaths();
            if (reloadThumbs) ClearThumbs();
            if (!Directory.Exists(currentDir)) { GoUp(); return; }
            ScanFolder();
            ApplyFilter();
            foreach (string p in sel) SelectPath(p);
        }

        void GoBack()
        {
            while (history.Count > 0)
            {
                string p = history.Pop();
                if (Directory.Exists(p)) { Navigate(p, false); return; }
            }
        }

        void GoUp()
        {
            if (currentDir == null) return;
            DirectoryInfo parent = Directory.GetParent(currentDir);
            if (parent != null)
            {
                string from = currentDir;
                Navigate(parent.FullName);
                SelectPath(from);
            }
        }

        void GoAddress()
        {
            string p = txtAddress.Text.Trim().Trim('"');
            if (p.Length == 0) return;
            try
            {
                p = Environment.ExpandEnvironmentVariables(p);
                if (File.Exists(p)) { Navigate(Path.GetDirectoryName(Path.GetFullPath(p))); SelectPath(p); return; }
            }
            catch { }
            Navigate(p);
        }

        void BrowseFolder()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "Pilih folder foto";
                if (currentDir != null) d.SelectedPath = currentDir;
                if (d.ShowDialog(this) == DialogResult.OK) Navigate(d.SelectedPath);
            }
        }

        void OpenFileDlg()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = ImageUtil.OpenFilter;
                if (currentDir != null) d.InitialDirectory = currentDir;
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    Navigate(Path.GetDirectoryName(d.FileName));
                    SelectPath(d.FileName);
                    int idx = IndexOfShown(d.FileName);
                    if (idx >= 0) ShowViewer(idx, false); else ShowViewerSingle(d.FileName);
                }
            }
        }

        void OpenDemo()
        {
            string src = Path.Combine(AppInfo.ExeDir, "Demo Foto");
            string dst = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "GaleriPro Demo");
            try
            {
                if (!Directory.Exists(src))
                {
                    MessageBox.Show(this, "Folder 'Demo Foto' tidak ditemukan di folder aplikasi.", AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Directory.CreateDirectory(dst);
                foreach (string f in Directory.GetFiles(src))
                {
                    string target = Path.Combine(dst, Path.GetFileName(f));
                    if (!File.Exists(target)) File.Copy(f, target);
                }
                string metaFile = Path.Combine(dst, "_demo-meta.txt");
                if (File.Exists(metaFile))
                {
                    foreach (string line in File.ReadAllLines(metaFile))
                    {
                        string[] p = line.Split('\t');
                        if (p.Length < 4) continue;
                        string fp = Path.Combine(dst, Path.GetFileName(p[0]));
                        if (!File.Exists(fp) || Db.Get(fp) != null) continue;
                        int r; int.TryParse(p[1], out r);
                        Db.SetAll(fp, r, p[2], p[3], false);
                    }
                    Db.Flush();
                }
                Navigate(dst);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Gagal membuka demo: " + ex.Message, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ================== Daftar & filter ==================
        int CompareItems(ItemTag a, ItemTag b)
        {
            int c;
            switch (sortMode)
            {
                case 1: c = a.Modified.CompareTo(b.Modified); break;
                case 2: c = a.Size.CompareTo(b.Size); break;
                case 3:
                    c = string.Compare(Path.GetExtension(a.Path), Path.GetExtension(b.Path), StringComparison.OrdinalIgnoreCase);
                    if (c == 0) c = ImageUtil.NaturalCompare(Path.GetFileName(a.Path), Path.GetFileName(b.Path));
                    break;
                default: c = ImageUtil.NaturalCompare(Path.GetFileName(a.Path), Path.GetFileName(b.Path)); break;
            }
            return sortDesc ? -c : c;
        }

        void UpdateSortMenu()
        {
            foreach (ToolStripItem it in mnuSort.DropDownItems)
            {
                ToolStripMenuItem m = it as ToolStripMenuItem;
                if (m == null) continue;
                if (m.Tag is int) m.Checked = (int)m.Tag == sortMode;
                else if ("desc".Equals(m.Tag)) m.Checked = sortDesc;
            }
        }

        void ApplyFilter()
        {
            if (currentDir == null) return;
            UpdateSortMenu();
            string q = txtSearch.Text.Trim();
            int minR = cboRating.SelectedIndex;
            bool filtering = q.Length > 0 || minR > 0;

            List<ItemTag> fs = new List<ItemTag>();
            foreach (ItemTag t in files)
            {
                MetaInfo m = Db.Get(t.Path);
                int r = m != null ? m.Rating : 0;
                if (r < minR) continue;
                if (q.Length > 0)
                {
                    string name = Path.GetFileName(t.Path);
                    bool hit = name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!hit && m != null) hit = m.Tags.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                                                 || m.Label.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!hit) continue;
                }
                fs.Add(t);
            }
            fs.Sort(CompareItems);
            List<ItemTag> ds = new List<ItemTag>(dirs);
            ds.Sort(delegate(ItemTag a, ItemTag b) { return ImageUtil.NaturalCompare(Path.GetFileName(a.Path), Path.GetFileName(b.Path)); });

            shown.Clear();
            itemMap.Clear();
            list.BeginUpdate();
            list.Items.Clear();
            List<ListViewItem> items = new List<ListViewItem>();
            if (!filtering)
            {
                foreach (ItemTag d in ds)
                {
                    ListViewItem it = new ListViewItem(Path.GetFileName(d.Path));
                    it.Tag = d;
                    it.SubItems.Add("");
                    it.SubItems.Add(d.Modified.ToString("dd-MM-yyyy HH:mm"));
                    it.SubItems.Add("Folder");
                    it.SubItems.Add(""); it.SubItems.Add(""); it.SubItems.Add("");
                    items.Add(it);
                }
            }
            foreach (ItemTag f in fs)
            {
                MetaInfo m = Db.Get(f.Path);
                ListViewItem it = new ListViewItem(Path.GetFileName(f.Path));
                it.Tag = f;
                it.SubItems.Add(ImageUtil.SizeText(f.Size));
                it.SubItems.Add(f.Modified.ToString("dd-MM-yyyy HH:mm"));
                it.SubItems.Add(Path.GetExtension(f.Path).TrimStart('.').ToUpperInvariant());
                it.SubItems.Add(m != null && m.Rating > 0 ? m.Rating + "/5" : "");
                it.SubItems.Add(m != null ? m.Label : "");
                it.SubItems.Add(m != null ? m.Tags : "");
                items.Add(it);
                shown.Add(f.Path);
                itemMap[f.Path] = it;
            }
            list.Items.AddRange(items.ToArray());
            list.EndUpdate();

            lblCount.Text = fs.Count + " foto" + (filtering ? " (difilter dari " + files.Count + ")" : "") + (ds.Count > 0 && !filtering ? ", " + ds.Count + " folder" : "");
            UpdateSelStatus();
        }

        void UpdateRowMeta(string path)
        {
            ListViewItem it;
            if (!itemMap.TryGetValue(path, out it)) return;
            MetaInfo m = Db.Get(path);
            it.SubItems[4].Text = m != null && m.Rating > 0 ? m.Rating + "/5" : "";
            it.SubItems[5].Text = m != null ? m.Label : "";
            it.SubItems[6].Text = m != null ? m.Tags : "";
            InvalidateItem(it);
        }

        // ================== Thumbnail ==================
        void CreateImageList()
        {
            ImageList old = thumbs;
            thumbs = new ImageList();
            thumbs.ColorDepth = ColorDepth.Depth32Bit;
            thumbs.ImageSize = new Size(thumbSize, thumbSize);
            IntPtr forceHandle = thumbs.Handle; // handle dibuat sekarang agar gambar langsung disalin
            list.LargeImageList = thumbs;
            if (old != null) old.Dispose();
            thumbIndex.Clear();
        }

        void ClearThumbs()
        {
            gen++;
            ClearThumbQueue();
            CreateImageList();
        }

        void SetSpacing()
        {
            if (!list.IsHandleCreated) return;
            int cx = thumbSize + 24, cy = thumbSize + 48;
            SendMessage(list.Handle, 0x1000 + 53, IntPtr.Zero, (IntPtr)((cy << 16) | (cx & 0xFFFF)));
            list.Invalidate();
        }

        void SetThumbSize(int s)
        {
            thumbSize = s;
            foreach (ToolStripItem it in mnuSize.DropDownItems)
            {
                ToolStripMenuItem m = it as ToolStripMenuItem;
                if (m != null && m.Tag is int) m.Checked = (int)m.Tag == s;
            }
            ClearThumbs();
            if (list.View == View.LargeIcon)
            {
                // memaksa ListView menghitung ulang tata letak
                list.View = View.Details; list.View = View.LargeIcon;
            }
            SetSpacing();
            ApplyFilter();
        }

        // v1.2.4: thumbnail hanya dibuat untuk item yang TAMPIL di layar (diminta dari OnDrawItem),
        // bukan seluruh isi folder sekaligus. Folder berisi ratusan foto besar tidak lagi membuat jendela macet.
        readonly object thumbLock = new object();
        List<string> thumbQueue = new List<string>();
        HashSet<string> thumbRequested = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool thumbWorking;
        const int ThumbQueueMax = 120;

        void RequestThumb(string path)
        {
            if (thumbIndex.ContainsKey(path) || thumbRequested.Contains(path)) return;
            thumbRequested.Add(path);
            lock (thumbLock)
            {
                thumbQueue.Add(path);
                // item yang sudah lewat (digulir cepat) dibuang; diminta lagi bila tampil kembali
                while (thumbQueue.Count > ThumbQueueMax) { thumbRequested.Remove(thumbQueue[0]); thumbQueue.RemoveAt(0); }
                if (thumbWorking) return;
                thumbWorking = true;
            }
            Color back = Theme.Back;
            Thread th = new Thread(delegate()
            {
                while (true)
                {
                    string p;
                    int cg, cs;
                    lock (thumbLock)
                    {
                        if (thumbQueue.Count == 0 || IsDisposed) { thumbWorking = false; return; }
                        // yang terakhir diminta = yang sedang dilihat, dikerjakan lebih dulu
                        p = thumbQueue[thumbQueue.Count - 1];
                        thumbQueue.RemoveAt(thumbQueue.Count - 1);
                        cg = gen; cs = thumbSize;
                    }
                    Bitmap b = ImageUtil.MakeThumb(p, cs, back);
                    string path = p;
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate { AddThumb(path, b, cg); }));
                    }
                    catch
                    {
                        if (b != null) b.Dispose();
                        lock (thumbLock) thumbWorking = false;
                        return;
                    }
                }
            });
            th.IsBackground = true;
            th.Priority = ThreadPriority.BelowNormal;
            th.Start();
        }

        void ClearThumbQueue()
        {
            lock (thumbLock) thumbQueue.Clear();
            thumbRequested.Clear();
        }

        void AddThumb(string path, Bitmap b, int g)
        {
            if (g != gen || IsDisposed) { if (b != null) b.Dispose(); return; }
            thumbRequested.Remove(path);
            if (b == null) thumbIndex[path] = -2;
            else
            {
                thumbs.Images.Add(b);
                thumbIndex[path] = thumbs.Images.Count - 1;
                b.Dispose();
            }
            ListViewItem it;
            if (itemMap.TryGetValue(path, out it) && list.View == View.LargeIcon) InvalidateItem(it);
        }

        void InvalidateItem(ListViewItem it)
        {
            try
            {
                Rectangle b = it.Bounds;
                list.Invalidate(new Rectangle(b.X, b.Y, b.Width, Math.Max(b.Height, thumbSize + 44)));
            }
            catch { }
        }

        public void InvalidateThumbs(IEnumerable<string> paths)
        {
            // GDI ImageList tidak bisa ganti satu gambar dgn mudah: hapus indeks, muat ulang (gambar lama tetap di list)
            foreach (string p in paths) { thumbIndex.Remove(p); thumbRequested.Remove(p); }
            list.Invalidate();
        }

        // ================== Gambar item ==================
        void OnDrawItem(object sender, DrawListViewItemEventArgs e)
        {
            if (list.View != View.LargeIcon) { e.DrawDefault = true; return; }
            Graphics g = e.Graphics;
            Rectangle r = new Rectangle(e.Bounds.X, e.Bounds.Y, e.Bounds.Width, Math.Max(e.Bounds.Height, thumbSize + 40));
            ItemTag t = e.Item.Tag as ItemTag;
            bool sel = e.Item.Selected;
            using (SolidBrush bg = new SolidBrush(sel ? Color.FromArgb(0, 90, 140) : Theme.Back))
                g.FillRectangle(bg, r);
            if (sel) using (Pen p = new Pen(Theme.Accent)) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            else if ((e.State & ListViewItemStates.Focused) != 0 && list.Focused)
                using (Pen p = new Pen(Theme.Panel2)) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);

            Rectangle img = new Rectangle(r.X + (r.Width - thumbSize) / 2, r.Y + 4, thumbSize, thumbSize);
            if (t == null) return;
            if (t.IsDir) DrawFolder(g, img);
            else
            {
                int idx;
                if (thumbIndex.TryGetValue(t.Path, out idx) && idx >= 0 && idx < thumbs.Images.Count)
                    thumbs.Draw(g, img.X, img.Y, thumbSize, thumbSize, idx);
                else
                {
                    using (SolidBrush b = new SolidBrush(Theme.Panel)) g.FillRectangle(b, img.X + 8, img.Y + 8, img.Width - 16, img.Height - 16);
                    bool failed = thumbIndex.ContainsKey(t.Path);
                    if (!failed) RequestThumb(t.Path);
                    string msg = failed ? "Tidak bisa dibaca" : "Memuat...";
                    TextRenderer.DrawText(g, msg, list.Font, img, Theme.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                }
                MetaInfo m = Db.Get(t.Path);
                if (m != null && m.Label.Length > 0)
                    using (SolidBrush lb = new SolidBrush(Theme.LabelColor(m.Label)))
                        g.FillRectangle(lb, img.X, img.Bottom - 5, img.Width, 5);
                if (m != null && m.Rating > 0) DrawStars(g, r.X + (r.Width - 5 * 12) / 2, img.Bottom + 20, m.Rating);
                DrawExtBadge(g, Theme.ExtLabel(t.Path), img.Right - 3, img.Bottom - 7);
            }
            Rectangle txt = new Rectangle(r.X + 2, img.Bottom + 2, r.Width - 4, 18);
            TextRenderer.DrawText(g, e.Item.Text, list.Font, txt, sel ? Color.White : Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        static Font badgeFont = new Font("Segoe UI", 8f, FontStyle.Bold);

        // label jenis file di pojok thumbnail (seperti ACDSee)
        public static void DrawExtBadge(Graphics g, string ext, int right, int bottom)
        {
            if (string.IsNullOrEmpty(ext)) return;
            Size ts = TextRenderer.MeasureText(g, ext, badgeFont, new Size(200, 50), TextFormatFlags.NoPadding);
            Rectangle br = new Rectangle(right - ts.Width - 8, bottom - ts.Height - 2, ts.Width + 8, ts.Height + 2);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(235, Theme.ExtColor(ext)))) g.FillRectangle(b, br);
            TextRenderer.DrawText(g, ext, badgeFont, br, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        public static void DrawColorBadge(Graphics g, string text, Color c, int left, int top)
        {
            Size ts = TextRenderer.MeasureText(g, text, badgeFont, new Size(200, 50), TextFormatFlags.NoPadding);
            Rectangle br = new Rectangle(left, top, ts.Width + 10, ts.Height + 4);
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, br);
            TextRenderer.DrawText(g, text, badgeFont, br, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }

        static void DrawFolder(Graphics g, Rectangle r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = r.Width * 3 / 4, h = r.Height * 9 / 16;
            int x = r.X + (r.Width - w) / 2, y = r.Y + (r.Height - h) / 2;
            using (SolidBrush b1 = new SolidBrush(Color.FromArgb(214, 160, 40)))
            using (SolidBrush b2 = new SolidBrush(Color.FromArgb(246, 196, 70)))
            {
                g.FillRectangle(b1, x, y - h / 8, w * 2 / 5, h / 4);
                g.FillRectangle(b1, x, y, w, h);
                g.FillRectangle(b2, x, y + h / 5, w, h * 4 / 5);
            }
            g.SmoothingMode = SmoothingMode.Default;
        }

        public static void DrawStars(Graphics g, int x, int y, int rating)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush on = new SolidBrush(Theme.Star))
            using (SolidBrush off = new SolidBrush(Color.FromArgb(70, 70, 75)))
            {
                for (int i = 0; i < 5; i++)
                    g.FillPolygon(i < rating ? on : off, StarPoints(x + i * 12 + 5, y + 5, 5.5f, 2.3f));
            }
            g.SmoothingMode = old;
        }

        static PointF[] StarPoints(float cx, float cy, float outer, float inner)
        {
            PointF[] pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5;
                float rr = i % 2 == 0 ? outer : inner;
                pts[i] = new PointF(cx + (float)(Math.Cos(a) * rr), cy + (float)(Math.Sin(a) * rr));
            }
            return pts;
        }

        void SetView(bool thumbsView)
        {
            list.View = thumbsView ? View.LargeIcon : View.Details;
            mnuViewThumb.Checked = thumbsView;
            mnuViewDetail.Checked = !thumbsView;
            if (thumbsView) SetSpacing();
            list.Invalidate();
        }

        void TogglePreview()
        {
            splitRight.Panel2Collapsed = !splitRight.Panel2Collapsed;
            mnuPreview.Checked = !splitRight.Panel2Collapsed;
            if (!splitRight.Panel2Collapsed) UpdatePreview();
        }

        // ================== Seleksi & pratinjau ==================
        List<string> SelectedPaths()
        {
            List<string> r = new List<string>();
            foreach (ListViewItem it in list.SelectedItems)
            {
                ItemTag t = it.Tag as ItemTag;
                if (t != null && !t.IsDir) r.Add(t.Path);
            }
            return r;
        }

        void SelectPath(string path)
        {
            ListViewItem it;
            if (itemMap.TryGetValue(path, out it))
            {
                it.Selected = true;
                it.Focused = true;
                it.EnsureVisible();
            }
        }

        int IndexOfShown(string path)
        {
            for (int i = 0; i < shown.Count; i++)
                if (string.Equals(shown[i], path, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        void SelectAll()
        {
            if (txtSearch.Focused || txtAddress.Focused) return;
            list.BeginUpdate();
            foreach (ListViewItem it in list.Items) { ItemTag t = it.Tag as ItemTag; it.Selected = t != null && !t.IsDir; }
            list.EndUpdate();
        }

        void UpdateSelStatus()
        {
            List<string> sel = SelectedPaths();
            if (sel.Count == 0) { lblSel.Text = currentDir ?? ""; return; }
            long total = 0;
            foreach (ListViewItem it in list.SelectedItems) { ItemTag t = it.Tag as ItemTag; if (t != null) total += t.Size; }
            lblSel.Text = sel.Count + " dipilih (" + ImageUtil.SizeText(total) + ")" + (sel.Count == 1 ? "  -  " + Path.GetFileName(sel[0]) : "");
        }

        void UpdatePreview()
        {
            UpdateSelStatus();
            if (splitRight.Panel2Collapsed) return;
            List<string> sel = SelectedPaths();
            int g = ++previewGen;
            if (sel.Count != 1)
            {
                SetPreviewImage(null);
                info.Text = sel.Count == 0 ? "Pilih foto untuk melihat pratinjau dan info." : sel.Count + " foto dipilih.";
                return;
            }
            string path = sel[0];
            int w = Math.Max(100, preview.Width), h = Math.Max(100, preview.Height);
            ThreadPool.QueueUserWorkItem(delegate
            {
                Bitmap b = ImageUtil.MakePreview(path, w, h);
                List<KeyValuePair<string, string>> ex = ImageUtil.ReadExif(path);
                try
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        if (g != previewGen || IsDisposed) { if (b != null) b.Dispose(); return; }
                        SetPreviewImage(b);
                        info.Text = BuildInfo(path, ex);
                    }));
                }
                catch { if (b != null) b.Dispose(); }
            });
        }

        string BuildInfo(string path, List<KeyValuePair<string, string>> ex)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append(Path.GetFileName(path)).Append("\r\n\r\n");
            try
            {
                FileInfo fi = new FileInfo(path);
                sb.Append("Ukuran file: ").Append(ImageUtil.SizeText(fi.Length)).Append("\r\n");
                sb.Append("Diubah: ").Append(fi.LastWriteTime.ToString("dd-MM-yyyy HH:mm")).Append("\r\n");
            }
            catch { }
            foreach (KeyValuePair<string, string> kv in ex) sb.Append(kv.Key).Append(": ").Append(kv.Value).Append("\r\n");
            MetaInfo m = Db.Get(path);
            sb.Append("\r\nRating: ").Append(m != null && m.Rating > 0 ? m.Rating + " / 5" : "-").Append("\r\n");
            sb.Append("Label: ").Append(m != null && m.Label.Length > 0 ? m.Label : "-").Append("\r\n");
            sb.Append("Tag: ").Append(m != null && m.Tags.Length > 0 ? m.Tags : "-").Append("\r\n");
            sb.Append("\r\nFolder: ").Append(Path.GetDirectoryName(path));
            return sb.ToString();
        }

        void SetPreviewImage(Image img)
        {
            Image old = preview.Image;
            preview.Image = img;
            if (old != null) old.Dispose();
        }

        // ================== Aksi ==================
        void ActivateItem()
        {
            if (list.SelectedItems.Count == 0) return;
            ItemTag t = list.SelectedItems[0].Tag as ItemTag;
            if (t == null) return;
            if (t.IsDir) Navigate(t.Path);
            else OpenViewer(false);
        }

        void OpenViewer(bool slideshow)
        {
            if (shown.Count == 0) return;
            List<string> sel = SelectedPaths();
            int idx = sel.Count > 0 ? IndexOfShown(sel[0]) : 0;
            if (idx < 0) idx = 0;
            ShowViewer(idx, slideshow);
        }

        void ShowViewer(int idx, bool slideshow)
        {
            ViewerForm v = new ViewerForm(new List<string>(shown), idx, slideshow);
            v.FormClosed += delegate
            {
                if (v.ChangedFiles.Count > 0 || v.DeletedFiles.Count > 0 || v.MetaChanged)
                {
                    InvalidateThumbs(v.ChangedFiles);
                    RefreshFolder(false);
                    UpdatePreview();
                }
                if (v.LastPath != null) { list.SelectedItems.Clear(); SelectPath(v.LastPath); }
            };
            v.Show();
        }

        void OpenStudio()
        {
            List<string> s = SelectedPaths();
            if (s.Count == 0) { Info("Pilih satu foto dulu."); return; }
            List<string> one = new List<string>();
            one.Add(s[0]);
            ViewerForm v = new ViewerForm(one, 0, false);
            v.StartStudio = true;
            v.FormClosed += delegate { RefreshFolder(false); };
            v.Show();
        }

        void OpenCollage()
        {
            List<string> s = SelectedPaths();
            if (s.Count < 2) { Info("Pilih 2 sampai 9 foto dulu (Ctrl+klik atau Shift+klik), lalu pilih Buat Kolase."); return; }
            if (s.Count > 9) { Info("Maksimal 9 foto. Dipakai 9 foto pertama yang dipilih."); s.RemoveRange(9, s.Count - 9); }
            string result = null;
            using (CollageForm c = new CollageForm(s))
                if (c.ShowDialog(this) == DialogResult.OK) result = c.ResultPath;
            if (result == null) return;
            RefreshFolder(false);
            List<string> one = new List<string>();
            one.Add(result);
            ViewerForm v = new ViewerForm(one, 0, false);
            v.StartToastFile = result;
            v.StartToastTitle = "Kolase tersimpan";
            v.Show();
        }

        void ShowViewerSingle(string path)
        {
            List<string> one = new List<string>();
            one.Add(path);
            new ViewerForm(one, 0, false).Show();
        }

        void SetRating(int r)
        {
            List<string> sel = SelectedPaths();
            foreach (string p in sel) { Db.SetRating(p, r); UpdateRowMeta(p); }
            if (sel.Count > 0) UpdatePreview();
        }

        void SetLabel(string l)
        {
            List<string> sel = SelectedPaths();
            foreach (string p in sel) { Db.SetLabel(p, l); UpdateRowMeta(p); }
            if (sel.Count > 0) UpdatePreview();
        }

        void EditTags()
        {
            List<string> sel = SelectedPaths();
            if (sel.Count == 0) { Info("Pilih foto dulu."); return; }
            MetaInfo m = Db.Get(sel[0]);
            string cur = m != null ? m.Tags : "";
            string v = InputDialog.Ask(this, "Tag / Kata Kunci", "Tag untuk " + sel.Count + " foto (pisahkan dengan koma):", cur);
            if (v == null) return;
            foreach (string p in sel) { Db.SetTags(p, v); UpdateRowMeta(p); }
            UpdatePreview();
        }

        void RotateSelected(RotateFlipType type)
        {
            List<string> sel = SelectedPaths();
            if (sel.Count == 0) return;
            List<string> done = new List<string>();
            int failed = 0;
            Cursor = Cursors.WaitCursor;
            foreach (string p in sel)
            {
                if (!ImageUtil.CanSave(p)) { failed++; continue; }
                try
                {
                    using (Bitmap b = ImageUtil.Load(p))
                    {
                        b.RotateFlip(type);
                        ImageUtil.Save(b, p, 95, p);
                    }
                    done.Add(p);
                }
                catch { failed++; }
            }
            Cursor = Cursors.Default;
            InvalidateThumbs(done);
            UpdatePreview();
            if (failed > 0) Info(failed + " file gagal diputar (format tidak didukung / read-only).");
        }

        void CopyMoveTo(bool move)
        {
            List<string> sel = SelectedPaths();
            if (sel.Count == 0) { Info("Pilih foto dulu."); return; }
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = (move ? "Pindahkan " : "Salin ") + sel.Count + " foto ke folder:";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string destDir = d.SelectedPath;
                if (string.Equals(Path.GetFullPath(destDir).TrimEnd('\\'), currentDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                { Info("Folder tujuan sama dengan folder saat ini."); return; }
                int ok = 0, fail = 0;
                foreach (string p in sel)
                {
                    try
                    {
                        string dst = ImageUtil.UniquePath(Path.Combine(destDir, Path.GetFileName(p)));
                        if (move) { File.Move(p, dst); Db.Move(p, dst); }
                        else { File.Copy(p, dst); Db.CopyMeta(p, dst); }
                        ok++;
                    }
                    catch { fail++; }
                }
                if (move) RefreshFolder(false);
                Info(ok + " foto berhasil " + (move ? "dipindah" : "disalin") + (fail > 0 ? ", " + fail + " gagal." : "."));
            }
        }

        void DeleteSelected()
        {
            if (txtSearch.Focused || txtAddress.Focused) return;
            List<string> sel = SelectedPaths();
            if (sel.Count == 0) return;
            if (MessageBox.Show(this, "Hapus " + sel.Count + " foto ke Recycle Bin?", AppInfo.Title,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int idx = list.SelectedIndices.Count > 0 ? list.SelectedIndices[0] : 0;
            foreach (string p in sel)
            {
                try
                {
                    FileSystem.DeleteFile(p, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                    Db.Remove(p);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex) { Info("Gagal menghapus " + Path.GetFileName(p) + ": " + ex.Message); }
            }
            RefreshFolder(false);
            if (list.Items.Count > 0)
            {
                int i = Math.Min(idx, list.Items.Count - 1);
                list.Items[i].Selected = true; list.Items[i].Focused = true; list.Items[i].EnsureVisible();
            }
        }

        void BeginRename()
        {
            if (txtSearch.Focused || txtAddress.Focused) return;
            if (list.SelectedItems.Count == 0) return;
            ItemTag t = list.SelectedItems[0].Tag as ItemTag;
            if (t == null || t.IsDir) return;
            list.SelectedItems[0].BeginEdit();
        }

        void OnAfterLabelEdit(object sender, LabelEditEventArgs e)
        {
            if (e.Label == null) return;
            ListViewItem it = list.Items[e.Item];
            ItemTag t = it.Tag as ItemTag;
            e.CancelEdit = true;
            if (t == null || t.IsDir) return;
            string name = e.Label.Trim();
            string oldExt = Path.GetExtension(t.Path);
            if (!ImageUtil.IsImage(name)) name = name + oldExt;
            if (!ImageUtil.ValidFileName(name)) { Info("Nama file tidak valid."); return; }
            string dst = Path.Combine(Path.GetDirectoryName(t.Path), name);
            if (string.Equals(dst, t.Path, StringComparison.Ordinal)) return;
            if (File.Exists(dst) && !string.Equals(dst, t.Path, StringComparison.OrdinalIgnoreCase)) { Info("File dengan nama itu sudah ada."); return; }
            try
            {
                File.Move(t.Path, dst);
                Db.Move(t.Path, dst);
                int ti;
                if (thumbIndex.TryGetValue(t.Path, out ti)) { thumbIndex.Remove(t.Path); thumbIndex[dst] = ti; }
                itemMap.Remove(t.Path); itemMap[dst] = it;
                int si = IndexOfShown(t.Path); if (si >= 0) shown[si] = dst;
                t.Path = dst;
                it.Text = name;
                UpdatePreview();
            }
            catch (Exception ex) { Info("Gagal ganti nama: " + ex.Message); }
        }

        void ShowInExplorer()
        {
            List<string> sel = SelectedPaths();
            if (sel.Count > 0) SafeExplorer(sel[0], true);
            else if (currentDir != null) SafeExplorer(currentDir, false);
        }

        static void SafeExplorer(string path, bool select)
        {
            try
            {
                if (path.IndexOf('"') >= 0) return;
                if (select) Process.Start("explorer.exe", "/select,\"" + path + "\"");
                else if (Directory.Exists(path)) Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch { }
        }

        void SetWallpaper()
        {
            List<string> sel = SelectedPaths();
            if (sel.Count == 0) { Info("Pilih satu foto dulu."); return; }
            try
            {
                string wp = Path.Combine(Db.Dir, "wallpaper.bmp");
                using (Bitmap b = ImageUtil.Load(sel[0]))
                {
                    Bitmap toSave = b;
                    Rectangle screen = Screen.PrimaryScreen.Bounds;
                    bool resized = false;
                    if (b.Width > screen.Width * 2 || b.Height > screen.Height * 2)
                    {
                        double s = Math.Min((double)screen.Width * 2 / b.Width, (double)screen.Height * 2 / b.Height);
                        toSave = ImageUtil.Resize(b, (int)(b.Width * s), (int)(b.Height * s));
                        resized = true;
                    }
                    ImageUtil.Save(toSave, wp, 95, null);
                    if (resized) toSave.Dispose();
                }
                if (ShellUtil.SetWallpaper(wp)) Info("Wallpaper berhasil diganti.");
                else Info("Windows menolak mengganti wallpaper.");
            }
            catch (Exception ex) { Info("Gagal: " + ex.Message); }
        }

        void OpenBatch()
        {
            List<string> sel = SelectedPaths();
            List<string> target = sel.Count > 0 ? sel : new List<string>(shown);
            if (target.Count == 0) { Info("Tidak ada foto di folder ini."); return; }
            using (BatchDialog d = new BatchDialog(target, currentDir))
            {
                d.ShowDialog(this);
                if (d.Changed)
                {
                    ClearThumbs();
                    RefreshFolder(false);
                }
            }
        }

        void InvalidateItemPath(string p)
        {
            ListViewItem it;
            if (itemMap.TryGetValue(p, out it)) InvalidateItem(it);
        }

        void PrintSelected()
        {
            List<string> sel = SelectedPaths();
            if (sel.Count == 0) { Info("Pilih foto yang mau di-print dulu (Ctrl+A = semua)."); return; }
            if (sel.Count > 300) { Info("Maksimal 300 foto sekali print."); return; }
            using (PrintForm pf = new PrintForm(sel, null)) pf.ShowDialog(this);
        }

        void TogglePrintScreen()
        {
            if (TrayManager.Enabled)
            {
                TrayManager.Disable(true);
                Info("Print Screen ke GaleriPro dimatikan. Tombol PrtScn kembali normal seperti bawaan Windows.");
            }
            else
            {
                TrayManager.Enable();
                Info("Print Screen ke GaleriPro aktif (ikon GaleriPro ada di tray dekat jam):\r\n\r\n" +
                     "PrtScn = layar penuh\r\nAlt+PrtScn = jendela aktif\r\nCtrl+PrtScn = pilih area\r\n\r\n" +
                     "Hasil langsung terbuka di editor dan tersimpan di folder screenshot (atur di Alat > Pengaturan Screenshot).\r\n" +
                     "Ikut berjalan otomatis saat Windows dinyalakan.\r\n\r\n" +
                     "Windows 11: bila yang muncul masih Snipping Tool, matikan 'Use the Print screen key to open screen capture' " +
                     "di Settings > Accessibility > Keyboard.");
            }
        }

        void CaptureNow(int mode)
        {
            FormWindowState st = WindowState;
            WindowState = FormWindowState.Minimized;
            Application.DoEvents();
            Thread.Sleep(350);
            try
            {
                Bitmap b = mode == 2 ? ScreenCapture.SelectArea() : ScreenCapture.FullScreen();
                WindowState = st;
                if (b != null) ScreenCapture.PlayShutter();
                if (b != null) ScreenCapture.SaveAndOpen(b, mode == 2 ? "Screenshot area" : "Screenshot layar");
            }
            catch (Exception ex) { WindowState = st; Info("Gagal menangkap layar: " + ex.Message); }
        }

        void PasteImage()
        {
            if (txtSearch.Focused || txtAddress.Focused) return;
            try
            {
                if (!Clipboard.ContainsImage()) { Info("Clipboard tidak berisi gambar."); return; }
                Image ci = Clipboard.GetImage();
                if (ci == null) { Info("Clipboard tidak berisi gambar."); return; }
                Bitmap b = new Bitmap(ci);
                ci.Dispose();
                ScreenCapture.SaveAndOpen(b, "Gambar dari clipboard");
            }
            catch (Exception ex) { Info("Gagal menempel gambar: " + ex.Message); }
        }

        void RegisterOpenWith(bool reg)
        {
            try
            {
                if (reg)
                {
                    ShellUtil.RegisterOpenWith();
                    Info("GaleriPro sudah terdaftar di menu 'Open with'.\r\nUntuk menjadikan default pakai menu Alat > Jadikan aplikasi foto default.");
                }
                else { ShellUtil.UnregisterOpenWith(); Info("GaleriPro dihapus dari menu 'Open with'."); }
            }
            catch (Exception ex) { Info("Gagal: " + ex.Message); }
        }

        // ================== Favorit ==================
        List<string> GetFavs()
        {
            List<string> r = new List<string>();
            foreach (string s in Db.GetSetting("Favorit", "").Split('|')) if (s.Length > 0) r.Add(s);
            return r;
        }

        void BuildFavMenu()
        {
            mnuFav.DropDownItems.Clear();
            mnuFav.DropDownItems.Add(Mi("Tambah folder ini ke Favorit", Keys.Control | Keys.D, delegate
            {
                if (currentDir == null) return;
                List<string> f = GetFavs();
                foreach (string x in f) if (string.Equals(x, currentDir, StringComparison.OrdinalIgnoreCase)) return;
                f.Add(currentDir);
                Db.SetSetting("Favorit", string.Join("|", f.ToArray())); Db.SaveSettings();
                BuildFavMenu();
            }));
            mnuFav.DropDownItems.Add(Mi("Hapus folder ini dari Favorit", Keys.None, delegate
            {
                List<string> f = GetFavs();
                f.RemoveAll(delegate(string x) { return string.Equals(x, currentDir, StringComparison.OrdinalIgnoreCase); });
                Db.SetSetting("Favorit", string.Join("|", f.ToArray())); Db.SaveSettings();
                BuildFavMenu();
            }));
            List<string> favs = GetFavs();
            if (favs.Count > 0) mnuFav.DropDownItems.Add(new ToolStripSeparator());
            foreach (string f in favs)
            {
                string ff = f;
                mnuFav.DropDownItems.Add(Mi(f, Keys.None, delegate { Navigate(ff); }));
            }
            Theme.ApplyItem(mnuFav);
        }

        // ================== Keyboard, menu konteks, drag-drop ==================
        void OnListKey(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Back) { GoBack(); e.Handled = true; }
            else if (e.KeyCode == Keys.Up && e.Alt) { GoUp(); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { ActivateItem(); e.Handled = true; }
            else if (e.KeyCode == Keys.Delete) { DeleteSelected(); e.Handled = true; }
            else if (e.KeyCode == Keys.F2) { BeginRename(); e.Handled = true; }
            else if (e.KeyCode == Keys.A && e.Control) { SelectAll(); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.V && e.Control) { PasteImage(); e.Handled = true; e.SuppressKeyPress = true; }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Alt | Keys.Up)) { GoUp(); return true; }
            if (keyData == (Keys.Alt | Keys.Left)) { GoBack(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void ShowContextMenu(Point pt)
        {
            ContextMenuStrip cm = new ContextMenuStrip();
            cm.Items.Add(Mi("Lihat", Keys.None, delegate { OpenViewer(false); }));
            cm.Items.Add(Mi("Slideshow", Keys.None, delegate { OpenViewer(true); }));
            cm.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem rate = new ToolStripMenuItem("Rating");
            for (int r = 0; r <= 5; r++) { int rr = r; rate.DropDownItems.Add(Mi(r == 0 ? "Tanpa rating" : r + " bintang", Keys.None, delegate { SetRating(rr); })); }
            cm.Items.Add(rate);
            ToolStripMenuItem lab = new ToolStripMenuItem("Label Warna");
            foreach (string l in Db.Labels) { string ll = l; lab.DropDownItems.Add(Mi(l.Length == 0 ? "Tanpa label" : l, Keys.None, delegate { SetLabel(ll); })); }
            cm.Items.Add(lab);
            cm.Items.Add(Mi("Tag...", Keys.None, delegate { EditTags(); }));
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add(Mi("Studio Kreatif (ala CapCut)...", Keys.None, delegate { OpenStudio(); }));
            cm.Items.Add(Mi("Buat Kolase dari foto terpilih...", Keys.None, delegate { OpenCollage(); }));
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add(Mi("Putar Kiri", Keys.None, delegate { RotateSelected(RotateFlipType.Rotate270FlipNone); }));
            cm.Items.Add(Mi("Putar Kanan", Keys.None, delegate { RotateSelected(RotateFlipType.Rotate90FlipNone); }));
            cm.Items.Add(Mi("Proses Batch...", Keys.None, delegate { OpenBatch(); }));
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add(Mi("Salin ke...", Keys.None, delegate { CopyMoveTo(false); }));
            cm.Items.Add(Mi("Pindah ke...", Keys.None, delegate { CopyMoveTo(true); }));
            cm.Items.Add(Mi("Ganti Nama", Keys.None, delegate { BeginRename(); }));
            cm.Items.Add(Mi("Hapus", Keys.None, delegate { DeleteSelected(); }));
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add(Mi("Print...", Keys.None, delegate { PrintSelected(); }));
            cm.Items.Add(Mi("Jadikan Wallpaper", Keys.None, delegate { SetWallpaper(); }));
            cm.Items.Add(Mi("Tampilkan di Explorer", Keys.None, delegate { ShowInExplorer(); }));
            Theme.Apply(cm);
            cm.Show(list, pt);
        }

        void OnItemDrag(object sender, ItemDragEventArgs e)
        {
            List<string> sel = SelectedPaths();
            if (sel.Count == 0) return;
            draggingOut = true;
            try
            {
                DragDropEffects r = list.DoDragDrop(new DataObject(DataFormats.FileDrop, sel.ToArray()), DragDropEffects.Copy | DragDropEffects.Move);
                if (r == DragDropEffects.Move) RefreshFolder(false);
            }
            finally { draggingOut = false; }
        }

        void OnDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = !draggingOut && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        void OnDragDrop(object sender, DragEventArgs e)
        {
            if (draggingOut) return;
            string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths == null || paths.Length == 0) return;
            string p = paths[0];
            if (Directory.Exists(p)) Navigate(p);
            else if (File.Exists(p))
            {
                Navigate(Path.GetDirectoryName(p));
                SelectPath(p);
                if (ImageUtil.IsImage(p)) { int i = IndexOfShown(p); if (i >= 0) ShowViewer(i, false); }
            }
        }

        void ShowShortcuts()
        {
            Info("BROWSER\r\n" +
                 "Enter = buka viewer / masuk folder\r\nBackspace / Alt+Kiri = kembali\r\nAlt+Atas = folder induk\r\n" +
                 "F2 = ganti nama, Del = hapus, F5 = muat ulang, F6 = slideshow\r\nCtrl+0..5 = rating, Ctrl+T = tag, Ctrl+B = batch\r\n" +
                 "Ctrl+L / Ctrl+R = putar, F7 / F8 = thumbnail / detail, F9 = panel info, Ctrl+P = print\r\n\r\n" +
                 "VIEWER\r\n" +
                 "Kiri/Kanan, PgUp/PgDn, roda mouse = foto sebelumnya/berikutnya\r\nHome/End = foto pertama/terakhir\r\n" +
                 "Ctrl+roda, + / - = zoom, * atau F = pas layar, 1 = ukuran asli\r\n" +
                 "F11 / Enter = layar penuh, Spasi = slideshow, I = info EXIF, B = filmstrip, T = tambah teks, E = hapus objek\r\n" +
                 "Seret di foto = pilih area, C / Enter = crop area, klik kanan + seret = geser foto\r\n" +
                 "L / R = putar, O = perbaiki foto lama, G = hapus efek kaca, Ctrl+Z = undo, Ctrl+S = simpan, Ctrl+0..5 = rating, Del = hapus, Esc = tutup\r\n\r\n" +
                 "SCREENSHOT (bila Print Screen ke GaleriPro aktif)\r\n" +
                 "PrtScn = layar penuh, Alt+PrtScn = jendela aktif, Ctrl+PrtScn = pilih area\r\nCtrl+V di browser = tempel gambar dari clipboard");
        }

        void Info(string msg)
        {
            MessageBox.Show(this, msg, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
