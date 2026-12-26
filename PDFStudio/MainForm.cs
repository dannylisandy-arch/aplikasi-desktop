using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using PdfSharp.Drawing;

namespace PDFStudio
{
    internal class MainForm : Form
    {
        private enum Tool { None, AddText, Whiteout, Sign }

        private class UndoItem
        {
            public byte[] Data;
            public string Password;
        }

        // ---- dokumen ----
        /// <summary>Satu PDF yang terbuka = satu tab.</summary>
        private class DocTab
        {
            public byte[] Work;                 // isi PDF yang sedang dikerjakan (di memori)
            public string FilePath;             // null = belum pernah disimpan (mis. PDF contoh)
            public string DisplayName = "";
            public string Password;             // hanya di memori, tidak pernah disimpan ke disk
            public PdfiumViewer.PdfDocument View;
            public readonly List<UndoItem> Undo = new List<UndoItem>();
            public int PageIndex;
            public float Zoom = 1f;
            public bool Dirty;
            public long SavedSize;              // ukuran file saat dibuka / terakhir disimpan
            public TabPage Tab;
        }

        private readonly List<DocTab> docs = new List<DocTab>();
        private DocTab cur;
        private TabControl tabs;
        private bool suppressTabEvent;

        // Akses singkat ke dokumen pada tab aktif
        private byte[] work { get { return cur == null ? null : cur.Work; } set { cur.Work = value; } }
        private string filePath { get { return cur == null ? null : cur.FilePath; } set { cur.FilePath = value; } }
        private string displayName { get { return cur == null ? "" : cur.DisplayName; } set { cur.DisplayName = value; } }
        private string password { get { return cur == null ? null : cur.Password; } set { cur.Password = value; } }
        private PdfiumViewer.PdfDocument view { get { return cur == null ? null : cur.View; } set { cur.View = value; } }
        private List<UndoItem> undo { get { return cur.Undo; } }
        private int pageIndex { get { return cur == null ? 0 : cur.PageIndex; } set { if (cur != null) cur.PageIndex = value; } }
        private float zoom { get { return cur == null ? 1f : cur.Zoom; } set { if (cur != null) cur.Zoom = value; } }
        private bool dirty { get { return cur != null && cur.Dirty; } set { if (cur != null) cur.Dirty = value; } }
        private bool busy;
        private Tool tool = Tool.None;
        private Bitmap signature;
        private bool suppressThumbEvent;
        private readonly List<string> pendingFiles = new List<string>();
        private ToolStripMenuItem recentMenu;

        // ---- UI ----
        private MenuStrip menu;
        private ToolStrip bar;
        private StatusStrip status;
        private ToolStripStatusLabel lblStatus, lblPage, lblVersion, lblCredit;
        private ToolStripTextBox txtPage;
        private ToolStripLabel lblCount, lblTool;
        private ListView thumbs;
        private ImageList thumbImages;
        private PageView viewer;
        private SplitContainer split;
        private readonly List<ToolStripItem> docItems = new List<ToolStripItem>();

        private readonly List<string> mergeQueue = new List<string>();
        private Timer mergeTimer;

        public MainForm(string startFile) : this(startFile, null) { }

        public MainForm(string startFile, string[] mergeFiles)
        {
            Text = AppInfo.Title;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Font = new Font("Segoe UI", 9f);
            Size = new Size(1200, 820);
            MinimumSize = new Size(800, 500);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            AllowDrop = true;

            BuildUi();
            UpdateUi();

            DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += (s, e) =>
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files == null) return;
                foreach (var f in files)
                    if (f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) OpenPath(f);
            };
            FormClosing += (s, e) =>
            {
                if (busy) { e.Cancel = true; return; }
                foreach (var d in docs.ToList())
                {
                    if (!d.Dirty) continue;
                    SwitchTo(d);
                    if (!ConfirmDiscard()) { e.Cancel = true; return; }
                }
            };
            if (!string.IsNullOrEmpty(startFile)) Shown += (s, e) => OpenPath(startFile);
            if (mergeFiles != null) Shown += (s, e) => QueueMerge(mergeFiles);
        }

        // =================================================================
        //  Pembuatan tampilan
        // =================================================================

        private ToolStripMenuItem Item(string text, Action action, Keys keys = Keys.None, bool needsDoc = true)
        {
            var it = new ToolStripMenuItem(text);
            if (keys != Keys.None) it.ShortcutKeys = keys;
            it.Click += (s, e) => { if (!busy) action(); };
            if (needsDoc) docItems.Add(it);
            return it;
        }

        private ToolStripButton Btn(string text, string tip, Action action, bool needsDoc = true)
        {
            var b = new ToolStripButton(text) { DisplayStyle = ToolStripItemDisplayStyle.Text, ToolTipText = tip };
            b.Click += (s, e) => { if (!busy) action(); };
            if (needsDoc) docItems.Add(b);
            return b;
        }

        private ToolStripMenuItem MenuOf(string text, params ToolStripItem[] items)
        {
            var m = new ToolStripMenuItem(text);
            m.DropDownItems.AddRange(items);
            return m;
        }

        private static ToolStripSeparator Sep() { return new ToolStripSeparator(); }

        private void BuildUi()
        {
            recentMenu = new ToolStripMenuItem("File &Terakhir Dibuka");
            recentMenu.DropDownOpening += (s, e) => RebuildRecentMenu();
            RebuildRecentMenu();

            menu = new MenuStrip();
            menu.Items.AddRange(new ToolStripItem[]
            {
                MenuOf("&File",
                    Item("&Buka PDF...", OpenDialog, Keys.Control | Keys.O, false),
                    Item("Buka PDF &Contoh (data demo)", OpenDemo, Keys.None, false),
                    recentMenu,
                    Sep(),
                    Item("&Tutup Tab", () => CloseTab(cur), Keys.Control | Keys.W),
                    Item("Tutup Semua Tab", CloseAllTabs),
                    Sep(),
                    Item("&Simpan", () => Save(false), Keys.Control | Keys.S),
                    Item("Simpan Sebagai...", () => Save(true), Keys.Control | Keys.Shift | Keys.S),
                    Sep(),
                    Item("&Cetak...", PrintDoc, Keys.Control | Keys.P),
                    Item("&Properti Dokumen (Metadata)...", ShowProperties, Keys.Control | Keys.I),
                    Sep(),
                    Item("&Keluar", Close, Keys.Alt | Keys.F4, false)),
                MenuOf("&Edit",
                    Item("&Batalkan", Undo, Keys.Control | Keys.Z),
                    Sep(),
                    Item("Tambah &Teks", () => SetTool(Tool.AddText), Keys.Control | Keys.T),
                    Item("Tutup && &Ganti Teks", () => SetTool(Tool.Whiteout), Keys.Control | Keys.G),
                    Item("Tanda Tanga&n...", StartSignature, Keys.Control | Keys.K),
                    Sep(),
                    Item("Selesai Edit (Esc)", () => SetTool(Tool.None))),
                MenuOf("&Halaman",
                    Item("Putar Halaman Ini ke Kanan", () => RotatePages(new[] { pageIndex }, 90), Keys.Control | Keys.R),
                    Item("Putar Halaman Ini ke Kiri", () => RotatePages(new[] { pageIndex }, -90), Keys.Control | Keys.L),
                    Item("Putar Semua Halaman ke Kanan", () => RotatePages(Enumerable.Range(0, view.PageCount), 90)),
                    Sep(),
                    Item("Hapus Halaman Ini", () => DeletePages(new List<int> { pageIndex })),
                    Item("Hapus Beberapa Halaman...", DeletePagesDialog),
                    Item("Ekstrak Halaman ke PDF Baru...", ExtractPagesDialog),
                    Sep(),
                    Item("Halaman Sebelumnya", () => ShowPage(pageIndex - 1, false), Keys.Control | Keys.Up),
                    Item("Halaman Berikutnya", () => ShowPage(pageIndex + 1, false), Keys.Control | Keys.Down)),
                MenuOf("&Alat",
                    Item("&Gabung PDF...", MergeDialog, Keys.None, false),
                    Item("&Pisah PDF...", SplitDialog),
                    Sep(),
                    Item("Kompres Ringan (kualitas tetap)", CompressLight),
                    Item("Kompres && Ubah ke Abu-abu / Hitam Putih...", RasterizeDialog),
                    Sep(),
                    Item("&Watermark...", WatermarkDialog),
                    Sep(),
                    Item("Kunci dengan Password...", ProtectDialog),
                    Item("Hapus Password", Unprotect)),
                MenuOf("&Konversi",
                    Item("PDF ke &Word (.docx)...", ToWord),
                    Item("PDF ke &Gambar (PNG/JPG)...", ToImages),
                    Item("Gambar ke &PDF...", ImagesToPdf, Keys.None, false),
                    Sep(),
                    Item("&OCR - Jadikan Teks Bisa Dicari...", RunOcr)),
                MenuOf("&Tampilan",
                    Item("Perbesar", () => SetZoom(zoom * 1.25f), Keys.Control | Keys.Oemplus),
                    Item("Perkecil", () => SetZoom(zoom / 1.25f), Keys.Control | Keys.OemMinus),
                    Item("Pas Lebar", FitWidth, Keys.Control | Keys.D0),
                    Item("Tab Berikutnya", () => CycleTab(1), Keys.Control | Keys.Tab),
                    Item("Tab Sebelumnya", () => CycleTab(-1), Keys.Control | Keys.Shift | Keys.Tab),
                    Item("Ukuran Asli (100%)", () => SetZoom(1f), Keys.Control | Keys.D1)),
                MenuOf("&Bantuan",
                    Item("Jadikan Aplikasi PDF &Default...", MakeDefaultApp, Keys.None, false),
                    Item("Hapus PDF Studio dari Daftar Aplikasi PDF", RemoveDefaultApp, Keys.None, false),
                    Sep(),
                    Item("Cara Memasang Data OCR", ShowOcrHelp, Keys.None, false),
                    Item("Tentang && Changelog", () => Dialogs.ShowAbout(this), Keys.F1, false))
            });

            txtPage = new ToolStripTextBox { Width = 40, TextBoxTextAlign = HorizontalAlignment.Center };
            txtPage.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                int n;
                if (int.TryParse(txtPage.Text, out n)) ShowPage(n - 1, false);
                e.SuppressKeyPress = true;
            };
            docItems.Add(txtPage);
            lblCount = new ToolStripLabel("/ 0");
            lblTool = new ToolStripLabel("") { ForeColor = Color.DarkRed, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };

            bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(4, 2, 4, 2) };
            bar.Items.AddRange(new ToolStripItem[]
            {
                Btn("Buka", "Buka PDF (Ctrl+O)", OpenDialog, false),
                Btn("Simpan", "Simpan (Ctrl+S)", () => Save(false)),
                Btn("Batalkan", "Batalkan (Ctrl+Z)", Undo),
                Sep(),
                Btn("◄", "Halaman sebelumnya", () => ShowPage(pageIndex - 1, false)),
                txtPage, lblCount,
                Btn("►", "Halaman berikutnya", () => ShowPage(pageIndex + 1, false)),
                Sep(),
                Btn("-", "Perkecil", () => SetZoom(zoom / 1.25f)),
                Btn("+", "Perbesar", () => SetZoom(zoom * 1.25f)),
                Btn("Pas Lebar", "Pas lebar layar", FitWidth),
                Sep(),
                Btn("Tambah Teks", "Klik di halaman untuk menambah teks", () => SetTool(Tool.AddText)),
                Btn("Ganti Teks", "Tarik kotak di atas teks untuk menutup & mengganti", () => SetTool(Tool.Whiteout)),
                Btn("Tanda Tangan", "Buat tanda tangan lalu klik di halaman", StartSignature),
                Sep(),
                Btn("Abu-abu / Kompres", "Ubah ke abu-abu / hitam putih untuk mengecilkan ukuran", RasterizeDialog),
                Btn("Gabung", "Gabung beberapa PDF", MergeDialog, false),
                Btn("Ke Word", "Konversi ke Word", ToWord),
                Btn("OCR", "Jadikan teks hasil scan bisa dicari", RunOcr),
                Sep(),
                lblTool
            });

            thumbImages = new ImageList { ImageSize = new Size(90, 120), ColorDepth = ColorDepth.Depth24Bit };
            thumbs = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.LargeIcon,
                LargeImageList = thumbImages,
                MultiSelect = true,     // Ctrl/Shift + klik = pilih beberapa halaman
                HideSelection = false,
                BackColor = Color.FromArgb(240, 240, 242)
            };
            thumbs.SelectedIndexChanged += (s, e) =>
            {
                if (suppressThumbEvent || thumbs.SelectedIndices.Count != 1) return;
                ShowPage(thumbs.SelectedIndices[0], false);
            };
            thumbs.MouseUp += (s, e) =>
            {
                if (e.Button != MouseButtons.Right || view == null || busy) return;
                var hit = thumbs.HitTest(e.Location).Item;
                if (hit == null) return;
                if (!hit.Selected)
                {
                    // klik kanan pada halaman yang belum dipilih -> pilih halaman itu saja
                    thumbs.SelectedIndices.Clear();
                    hit.Selected = true;
                }
                ShowPageMenu(SelectedPages(), thumbs.PointToScreen(e.Location), null);
            };
            thumbs.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete && view != null && !busy) { DeletePages(SelectedPages()); e.Handled = true; }
            };

            viewer = new PageView { Dock = DockStyle.Fill };
            viewer.PointPicked += OnPointPicked;
            viewer.RectPicked += OnRectPicked;
            viewer.RightClicked += pt =>
            {
                if (view == null || busy || tool != Tool.None) return;
                ShowPageMenu(new List<int> { pageIndex }, pt, viewer.LastRightClickPoint);
            };
            viewer.FlipRequested += dir =>
            {
                if (view == null || busy) return;
                int target = pageIndex + dir;
                if (target < 0 || target >= view.PageCount) return;
                ShowPage(target, false);
                if (dir < 0) viewer.ScrollToEnd();
            };
            viewer.MouseWheel += (s, e) =>
            {
                if ((ModifierKeys & Keys.Control) == Keys.Control) SetZoom(e.Delta > 0 ? zoom * 1.1f : zoom / 1.1f);
            };

            split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
            split.Panel1.Controls.Add(thumbs);
            tabs = new TabControl { Dock = DockStyle.Top, Height = 24, Padding = new Point(10, 3), ShowToolTips = true };
            tabs.SelectedIndexChanged += (s, e) =>
            {
                if (suppressTabEvent || tabs.SelectedIndex < 0) return;
                var d = docs.FirstOrDefault(x => x.Tab == tabs.SelectedTab);
                if (d != null && d != cur) SwitchTo(d);
            };
            tabs.MouseUp += (s, e) =>
            {
                // Klik tengah = tutup tab; klik kanan = menu
                for (int i = 0; i < tabs.TabCount; i++)
                {
                    if (!tabs.GetTabRect(i).Contains(e.Location)) continue;
                    var d = docs.FirstOrDefault(x => x.Tab == tabs.TabPages[i]);
                    if (d == null) return;
                    if (e.Button == MouseButtons.Middle) CloseTab(d);
                    else if (e.Button == MouseButtons.Right)
                    {
                        var cm = new ContextMenuStrip();
                        cm.Items.Add("Tutup tab ini", null, (a, b) => CloseTab(d));
                        cm.Items.Add("Tutup tab lainnya", null, (a, b) => { foreach (var o in docs.Where(x => x != d).ToList()) if (!CloseTab(o)) break; });
                        cm.Items.Add("Tutup semua tab", null, (a, b) => CloseAllTabs());
                        cm.Show(tabs, e.Location);
                    }
                    return;
                }
            };
            tabs.Visible = false;
            split.Panel2.Controls.Add(viewer);
            split.Panel2.Controls.Add(tabs);

            lblStatus = new ToolStripStatusLabel("Siap. Buka PDF (Ctrl+O), seret file PDF ke jendela ini, atau coba File > Buka PDF Contoh.") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            lblPage = new ToolStripStatusLabel("");
            lblVersion = new ToolStripStatusLabel("v" + AppInfo.Version)
            {
                BorderSides = ToolStripStatusLabelBorderSides.All,
                BackColor = Color.FromArgb(30, 90, 170),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            lblCredit = new ToolStripStatusLabel(AppInfo.Credit) { ForeColor = Color.DimGray };
            status = new StatusStrip();
            status.Items.AddRange(new ToolStripItem[] { lblStatus, lblPage, lblVersion, lblCredit });

            Controls.Add(split);
            Controls.Add(bar);
            Controls.Add(menu);
            Controls.Add(status);
            MainMenuStrip = menu;

            Load += (s, e) => { split.SplitterDistance = 140; };
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && tool != Tool.None) { SetTool(Tool.None); return true; }
            if (work != null && !busy && !(ActiveControl is TextBoxBase) && !txtPage.Focused)
            {
                if (keyData == Keys.PageDown) { ShowPage(pageIndex + 1, false); return true; }
                if (keyData == Keys.PageUp) { ShowPage(pageIndex - 1, false); return true; }
                if (viewer.Focused)
                {
                    if (keyData == Keys.Down) { viewer.ScrollByKey(1, false); return true; }
                    if (keyData == Keys.Up) { viewer.ScrollByKey(-1, false); return true; }
                    if (keyData == Keys.Space) { viewer.ScrollByKey(1, true); return true; }
                    if (keyData == (Keys.Shift | Keys.Space)) { viewer.ScrollByKey(-1, true); return true; }
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void UpdateUi()
        {
            bool has = work != null && view != null;
            foreach (var it in docItems) it.Enabled = has && !busy;
            menu.Enabled = !busy;
            bar.Enabled = !busy;
            split.Enabled = !busy;
            string name = has ? displayName + (dirty ? " *" : "") + " - " : "";
            if (cur != null && cur.Tab != null)
            {
                string cap = cur.DisplayName + (cur.Dirty ? " *" : "");
                if (cur.Tab.Text != cap) cur.Tab.Text = cap;
                cur.Tab.ToolTipText = cur.FilePath ?? cur.DisplayName;
            }
            Text = name + AppInfo.Title;
            if (has)
            {
                lblPage.Text = "Halaman " + (pageIndex + 1) + " / " + view.PageCount + "   |   " +
                               SizeText() + "   |   " + (int)Math.Round(zoom * 100) + "%" +
                               (password != null ? "   |   [berpassword]" : "");
                lblCount.Text = "/ " + view.PageCount;
                txtPage.Text = (pageIndex + 1).ToString();
            }
            else
            {
                lblPage.Text = "";
                lblCount.Text = "/ 0";
                txtPage.Text = "";
            }
        }

        private void SetStatus(string s) { lblStatus.Text = s; }

        /// <summary>"Ukuran: 2,70 MB" atau, bila ada perubahan, "Ukuran: 2,70 MB -> 2,61 MB (-3%)".</summary>
        private string SizeText()
        {
            if (cur == null || work == null) return "";
            long before = cur.SavedSize, now = work.Length;
            if (!cur.Dirty || before <= 0 || before == now) return "Ukuran: " + Util.FormatSize(now);
            return "Ukuran: " + Util.FormatSize(before) + " -> " + Util.FormatSize(now) + "  (" + Percent(before, now) + ")";
        }

        private static string Percent(long before, long now)
        {
            double p = 100.0 * (now - before) / before;
            if (Math.Abs(p) < 0.5) return now >= before ? "+" + Util.FormatSize(now - before) : "-" + Util.FormatSize(before - now);
            return (p > 0 ? "+" : "") + p.ToString("0") + "%";
        }

        private void Error(string what, Exception ex)
        {
            SetStatus(what + " gagal.");
            MessageBox.Show(what + " gagal:\n\n" + ex.Message, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void Info(string msg)
        {
            MessageBox.Show(msg, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private string BaseName
        {
            get { return Path.GetFileNameWithoutExtension(string.IsNullOrEmpty(displayName) ? "Dokumen" : displayName); }
        }

        // =================================================================
        //  Buka / muat / simpan
        // =================================================================

        private void OpenDialog()
        {
            using (var od = new OpenFileDialog { Filter = "PDF (*.pdf)|*.pdf|Semua file|*.*", Title = "Buka PDF (bisa pilih beberapa file)", Multiselect = true })
                if (od.ShowDialog(this) == DialogResult.OK)
                    foreach (var f in od.FileNames) OpenPath(f);
        }

        private void OpenPath(string path)
        {
            try
            {
                string full = Path.GetFullPath(path);
                var open = docs.FirstOrDefault(d => d.FilePath != null &&
                    string.Equals(Path.GetFullPath(d.FilePath), full, StringComparison.OrdinalIgnoreCase));
                if (open != null)
                {
                    SwitchTo(open);
                    if (open.Dirty) { SetStatus("File ini sudah terbuka (ada perubahan belum disimpan)."); return; }
                    // Muat ulang dari disk, siapa tahu file baru saja ditimpa hasil proses
                    byte[] fresh = File.ReadAllBytes(path);
                    string fpw = open.Password;
                    if (!TryUnlock(fresh, ref fpw)) return;
                    open.Work = fresh; open.Password = fpw; open.Undo.Clear(); open.SavedSize = fresh.Length;
                    Reload(open.PageIndex, false);
                    SetStatus("Dibuka: " + path);
                    return;
                }
                byte[] data = File.ReadAllBytes(path);
                string pw = null;
                if (!TryUnlock(data, ref pw)) return;
                LoadDocument(data, pw, path, Path.GetFileName(path));
                RecentFiles.Add(path);
                SetStatus("Dibuka: " + path);
            }
            catch (Exception ex)
            {
                Error("Membuka file", ex);
            }
        }

        /// <summary>Isi submenu File Terakhir Dibuka (maks. 10).</summary>
        private void RebuildRecentMenu()
        {
            recentMenu.DropDownItems.Clear();
            var list = RecentFiles.Load();
            if (list.Count == 0)
            {
                recentMenu.DropDownItems.Add(new ToolStripMenuItem("(belum ada)") { Enabled = false });
                return;
            }
            for (int i = 0; i < list.Count; i++)
            {
                string path = list[i];
                string folder = Path.GetDirectoryName(path) ?? "";
                if (folder.Length > 45) folder = folder.Substring(0, 20) + "..." + folder.Substring(folder.Length - 22);
                // tanda & di nama file harus digandakan supaya tidak dianggap tombol pintas
                string label = "&" + ((i + 1) % 10) + "   " + Path.GetFileName(path).Replace("&", "&&");
                var it = new ToolStripMenuItem(label)
                {
                    ToolTipText = path,
                    ShortcutKeyDisplayString = folder
                };
                if (!File.Exists(path)) it.ForeColor = Color.Gray;
                it.Click += (s, e) => OpenRecent(path);
                recentMenu.DropDownItems.Add(it);
            }
            recentMenu.DropDownItems.Add(new ToolStripSeparator());
            var clear = new ToolStripMenuItem("Hapus Riwayat");
            clear.Click += (s, e) =>
            {
                if (MessageBox.Show("Hapus daftar file terakhir dibuka?\n(File PDF-nya sendiri tidak terhapus.)", AppInfo.Title,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                RecentFiles.Clear();
                SetStatus("Riwayat file dihapus.");
            };
            recentMenu.DropDownItems.Add(clear);
        }

        private void OpenRecent(string path)
        {
            if (busy) return;
            if (!File.Exists(path))
            {
                if (MessageBox.Show("File tidak ditemukan (mungkin sudah dipindah atau dihapus):\n" + path +
                                    "\n\nHapus dari riwayat?", AppInfo.Title, MessageBoxButtons.YesNo,
                                    MessageBoxIcon.Warning) == DialogResult.Yes)
                    RecentFiles.Remove(path);
                return;
            }
            OpenPath(path);
        }

        private void OpenDemo()
        {
            try
            {
                LoadDocument(DemoPdf.Create(), null, null, DemoPdf.FileName);
                SetStatus("PDF contoh dibuka. Silakan coba semua fitur — simpan dengan Ctrl+S bila ingin menyimpannya.");
            }
            catch (Exception ex)
            {
                Error("Membuat PDF contoh", ex);
            }
        }

        /// <summary>Coba buka; bila PDF berpassword, minta password sampai benar atau dibatalkan.</summary>
        private bool TryUnlock(byte[] data, ref string pw)
        {
            string prompt = "PDF ini dikunci. Masukkan password untuk membukanya:";
            while (true)
            {
                try
                {
                    using (Util.LoadPdfium(data, pw)) { }
                    return true;
                }
                catch (PdfiumViewer.PdfException ex) when (ex.Error == PdfiumViewer.PdfError.PasswordProtected)
                {
                    pw = Dialogs.AskPassword(this, prompt, false);
                    if (pw == null) return false;
                    prompt = "Password salah. Coba lagi:";
                }
            }
        }

        private void LoadDocument(byte[] data, string pw, string path, string name)
        {
            SetTool(Tool.None);
            var d = new DocTab { Work = data, Password = pw, FilePath = path, DisplayName = name, SavedSize = data.Length };
            d.View = Util.LoadPdfium(data, pw);      // gagal di sini = tab tidak dibuat
            d.Tab = new TabPage(name) { ToolTipText = path ?? name };
            docs.Add(d);
            suppressTabEvent = true;
            try { tabs.TabPages.Add(d.Tab); tabs.Visible = true; }
            finally { suppressTabEvent = false; }
            SwitchTo(d);
        }

        private void SwitchTo(DocTab d)
        {
            SetTool(Tool.None);
            cur = d;
            suppressTabEvent = true;
            try { if (d != null && tabs.SelectedTab != d.Tab) tabs.SelectedTab = d.Tab; }
            finally { suppressTabEvent = false; }
            if (d == null)
            {
                thumbs.Items.Clear();
                thumbImages.Images.Clear();
                viewer.ClearPage();
                UpdateUi();
                return;
            }
            BuildThumbs();
            ShowPage(d.PageIndex, false);
        }

        private void CycleTab(int dir)
        {
            if (docs.Count < 2) return;
            int i = (docs.IndexOf(cur) + dir + docs.Count) % docs.Count;
            SwitchTo(docs[i]);
        }

        /// <summary>Tutup satu tab (tanya simpan bila ada perubahan). false = dibatalkan.</summary>
        private bool CloseTab(DocTab d)
        {
            if (d == null || busy) return false;
            if (d.Dirty)
            {
                SwitchTo(d);
                if (!ConfirmDiscard()) return false;
            }
            int idx = docs.IndexOf(d);
            docs.Remove(d);
            if (d.View != null) d.View.Dispose();
            suppressTabEvent = true;
            try { tabs.TabPages.Remove(d.Tab); d.Tab.Dispose(); tabs.Visible = docs.Count > 0; }
            finally { suppressTabEvent = false; }
            if (cur == d || cur == null)
                SwitchTo(docs.Count == 0 ? null : docs[Math.Min(idx, docs.Count - 1)]);
            if (docs.Count == 0) SetStatus("Semua tab ditutup. Buka PDF dengan Ctrl+O.");
            return true;
        }

        private void CloseAllTabs()
        {
            foreach (var d in docs.ToList())
                if (!CloseTab(d)) return;
        }

        private void Reload(int page, bool keepScroll)
        {
            if (view != null) view.Dispose();
            view = Util.LoadPdfium(work, password);
            BuildThumbs();
            ShowPage(page, keepScroll);
        }

        private void BuildThumbs()
        {
            thumbs.BeginUpdate();
            try
            {
                thumbs.Items.Clear();
                thumbImages.Images.Clear();
                int n = view.PageCount;
                const int maxThumbs = 400; // dokumen sangat tebal: sisanya tanpa gambar kecil agar tetap cepat
                for (int i = 0; i < n; i++)
                {
                    int img = -1;
                    if (i < maxThumbs)
                    {
                        SizeF sz = view.PageSizes[i];
                        float dpi = Math.Min(86f / sz.Width, 116f / sz.Height) * 72f;
                        using (var page = Util.RenderPage(view, i, dpi))
                        using (var canvas = new Bitmap(90, 120))
                        {
                            using (var g = Graphics.FromImage(canvas))
                            {
                                g.Clear(Color.FromArgb(240, 240, 242));
                                int x = (90 - page.Width) / 2, y = (120 - page.Height) / 2;
                                g.DrawImage(page, x, y, page.Width, page.Height);
                                g.DrawRectangle(Pens.Silver, x, y, page.Width - 1, page.Height - 1);
                            }
                            thumbImages.Images.Add(canvas);
                            img = thumbImages.Images.Count - 1;
                        }
                    }
                    thumbs.Items.Add(new ListViewItem((i + 1).ToString(), img));
                }
            }
            finally
            {
                thumbs.EndUpdate();
            }
        }

        private void ShowPage(int index, bool keepScroll)
        {
            if (view == null) { viewer.ClearPage(); UpdateUi(); return; }
            index = Math.Max(0, Math.Min(view.PageCount - 1, index));
            bool samePage = index == pageIndex;
            pageIndex = index;
            float dpi = 96f * zoom;
            viewer.SetPage(Util.RenderPage(view, pageIndex, dpi), dpi / 72f, keepScroll && samePage);

            suppressThumbEvent = true;
            try
            {
                thumbs.SelectedIndices.Clear();
                if (pageIndex < thumbs.Items.Count)
                {
                    thumbs.Items[pageIndex].Selected = true;
                    thumbs.EnsureVisible(pageIndex);
                }
            }
            finally { suppressThumbEvent = false; }
            UpdateUi();
        }

        private void SetZoom(float z)
        {
            if (view == null) return;
            zoom = Math.Max(0.25f, Math.Min(4f, z));
            ShowPage(pageIndex, false);
        }

        private void FitWidth()
        {
            if (view == null) return;
            float pageWidthPx = view.PageSizes[pageIndex].Width / 72f * 96f;
            SetZoom((viewer.ClientSize.Width - 40) / pageWidthPx);
        }

        private bool Save(bool saveAs)
        {
            if (work == null) return false;
            string target = filePath;
            if (saveAs || string.IsNullOrEmpty(target))
            {
                using (var sd = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = BaseName + ".pdf", OverwritePrompt = true })
                {
                    if (sd.ShowDialog(this) != DialogResult.OK) return false;
                    target = sd.FileName;
                }
            }
            try
            {
                Util.SafeWrite(target, work);
                filePath = target;
                displayName = Path.GetFileName(target);
                dirty = false;
                cur.SavedSize = work.Length;
                RecentFiles.Add(target);
                UpdateUi();
                SetStatus("Tersimpan: " + target);
                return true;
            }
            catch (Exception ex)
            {
                Error("Menyimpan", ex);
                return false;
            }
        }

        private bool ConfirmDiscard()
        {
            if (work == null || !dirty) return true;
            var r = MessageBox.Show("Perubahan pada \"" + displayName + "\" belum disimpan.\nSimpan dulu?",
                AppInfo.Title, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return false;
            if (r == DialogResult.Yes) return Save(false);
            return true;
        }

        private void PrintDoc()
        {
            try
            {
                using (var pd = view.CreatePrintDocument())
                using (var dlg = new PrintDialog { Document = pd, AllowSomePages = true, UseEXDialog = true })
                {
                    pd.DocumentName = displayName;
                    dlg.PrinterSettings.MinimumPage = 1;
                    dlg.PrinterSettings.MaximumPage = view.PageCount;
                    dlg.PrinterSettings.FromPage = 1;
                    dlg.PrinterSettings.ToPage = view.PageCount;
                    if (dlg.ShowDialog(this) == DialogResult.OK) pd.Print();
                }
            }
            catch (Exception ex) { Error("Mencetak", ex); }
        }

        // =================================================================
        //  Perubahan dokumen (dengan undo)
        // =================================================================

        private void Commit(string description, Func<byte[], byte[]> op, string newPassword = "<sama>")
        {
            if (work == null) return;
            try
            {
                Cursor = Cursors.WaitCursor;
                long sizeBefore = work.Length;
                byte[] result = op(work);
                undo.Add(new UndoItem { Data = work, Password = password });
                if (undo.Count > 30) undo.RemoveAt(0);
                work = result;
                if (newPassword != "<sama>") password = newPassword;
                dirty = true;
                Reload(pageIndex, true);
                SetStatus(description + "  |  " + Util.FormatSize(sizeBefore) + " -> " + Util.FormatSize(result.Length) +
                          " (" + Percent(sizeBefore, result.Length) + ")  |  Ctrl+Z batal, Ctrl+S simpan");
            }
            catch (Exception ex)
            {
                Error(description, ex);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void Undo()
        {
            if (undo.Count == 0) { SetStatus("Tidak ada yang bisa dibatalkan."); return; }
            var last = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            work = last.Data;
            password = last.Password;
            dirty = true;
            Reload(pageIndex, true);
            SetStatus("Perubahan terakhir dibatalkan.");
        }

        // ---- alat edit di halaman ----

        private void SetTool(Tool t)
        {
            tool = t;
            if (viewer == null) return;
            switch (t)
            {
                case Tool.AddText:
                    viewer.Mode = PickMode.Click;
                    lblTool.Text = "Mode TAMBAH TEKS: klik di halaman (Esc = selesai)";
                    break;
                case Tool.Whiteout:
                    viewer.Mode = PickMode.Drag;
                    lblTool.Text = "Mode GANTI TEKS: tarik kotak di atas teks lama (Esc = selesai)";
                    break;
                case Tool.Sign:
                    viewer.Mode = PickMode.Click;
                    lblTool.Text = "Mode TANDA TANGAN: klik tempat tanda tangan (Esc = selesai)";
                    break;
                default:
                    viewer.Mode = PickMode.None;
                    lblTool.Text = "";
                    break;
            }
        }

        private void StartSignature()
        {
            using (var f = new SignatureForm())
            {
                if (f.ShowDialog(this) != DialogResult.OK || f.Result == null) return;
                if (signature != null) signature.Dispose();
                signature = f.Result;
            }
            SetTool(Tool.Sign);
        }

        private SizeF CurrentPageSize { get { return view.PageSizes[pageIndex]; } }

        private void AddTextAt(PointF pt)
        {
            if (view == null) return;
            SizeF ps = CurrentPageSize;
            int page = pageIndex;
            string pw = password;
            var spec = Dialogs.AskText(this, "Tambah Teks", false, 12);
            if (spec == null) return;
            var rect = new XRect(pt.X, pt.Y, Math.Max(40, ps.Width - pt.X - 10), Math.Max(20, ps.Height - pt.Y - 5));
            Commit("Teks ditambahkan", d => PdfOps.AddText(d, pw, page, rect, spec.Text, spec.Size, spec.Color, null));
        }

        private void OnPointPicked(PointF pt)
        {
            if (view == null) return;
            SizeF ps = CurrentPageSize;
            int page = pageIndex;
            string pw = password;

            if (tool == Tool.AddText)
            {
                AddTextAt(pt);
            }
            else if (tool == Tool.Sign && signature != null)
            {
                double w = 150, h = w * signature.Height / signature.Width;
                if (h > 90) { h = 90; w = h * signature.Width / signature.Height; }
                var rect = new XRect(pt.X - w / 2, pt.Y - h / 2, w, h);
                var sig = signature;
                Commit("Tanda tangan ditempel", d => PdfOps.AddImage(d, pw, page, rect, sig));
            }
        }

        /// <summary>Kotak teks baru: garis dasar & tepi (kiri/kanan) disamakan dengan tulisan lama.</summary>
        private static XRect TextRectFor(TextProbeResult old, TextSpec spec, RectangleF area)
        {
            double ascent = spec.Family == "Times New Roman" ? 0.891 : spec.Family == "Courier New" ? 0.833 : 0.905;
            double lines = Math.Max(1, spec.Text.Split('\n').Length);
            double height = Math.Max(area.Height, spec.Size * 1.3 * lines + 2);
            double y = old.Baseline - ascent * spec.Size;
            double need = spec.Text.Length * spec.Size * 0.62;   // perkiraan lebar teks baru
            double left, width;
            if (spec.Align == 2)
            {
                width = Math.Max(old.Bounds.Right - area.Left, need);
                left = old.Bounds.Right - width;                    // tepi kanan = tepi kanan lama
            }
            else if (spec.Align == 1)
            {
                width = Math.Max(area.Width, need);
                left = (old.Bounds.Left + old.Bounds.Right) / 2 - width / 2;
            }
            else
            {
                left = old.Bounds.Left;                             // tepi kiri = tepi kiri lama
                width = Math.Max(area.Right - old.Bounds.Left, need);
            }
            return new XRect(left, y, Math.Max(10, width), height);
        }

        private void OnRectPicked(RectangleF r)
        {
            if (view == null || tool != Tool.Whiteout) return;
            int page = pageIndex;
            string pw = password;

            // baca tulisan lama di dalam kotak (teks asli PDF; tidak ada pada halaman hasil scan)
            List<TextProbeResult> items;
            try { items = TextProbe.ProbeItems(work, pw, page, r); } catch { items = new List<TextProbeResult>(); }
            TextProbe.SampleColors(view, page, items);

            if (items.Count > 1)
            {
                // ---- banyak tulisan sekaligus ----
                var news = Dialogs.AskReplaceMany(this, items);
                if (news == null) return;
                var ops = new List<ReplaceOp>();
                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i];
                    if (news[i] == it.Text) continue;              // tidak diubah
                    var spec = new TextSpec
                    {
                        Text = news[i], Size = it.Size, Color = it.Color, Family = it.Family,
                        Bold = it.Bold, Align = it.Numeric ? 2 : 0
                    };
                    var wb = it.Bounds;
                    wb.Inflate(1.2f, 1.2f);
                    ops.Add(new ReplaceOp
                    {
                        White = new XRect(wb.X, wb.Y, wb.Width, wb.Height),
                        TextRect = TextRectFor(it, spec, wb),
                        Text = spec.Text, Size = spec.Size, Color = spec.Color,
                        Family = spec.Family, Bold = spec.Bold, Align = spec.Align
                    });
                }
                if (ops.Count == 0) { SetStatus("Tidak ada tulisan yang diubah."); return; }
                Commit(ops.Count + " tulisan diganti", d => PdfOps.ReplaceMany(d, pw, page, ops));
                return;
            }

            // ---- satu tulisan (atau tidak terdeteksi) ----
            TextProbeResult old = items.Count == 1 ? items[0] : null;
            double suggested = Math.Max(6, Math.Min(48, r.Height * 0.7));
            var one = Dialogs.AskReplace(this, old, suggested);
            if (one == null) return;

            RectangleF wr = r;
            if (old != null)
            {
                var ob = old.Bounds;
                ob.Inflate(1.2f, 1.2f);
                wr = RectangleF.Union(r, ob);
            }
            var white = new XRect(wr.X, wr.Y, wr.Width, wr.Height);
            XRect textRect = old != null
                ? TextRectFor(old, one, wr)
                : new XRect(r.X + 1, r.Y + Math.Max(0, (r.Height - one.Size * 1.15) / 2),
                            Math.Max(20, r.Width - 2), Math.Max(r.Height, one.Size * 1.6));

            Commit(one.Text.Trim().Length == 0 ? "Bagian dihapus (ditutup putih)" : "Teks diganti",
                d => PdfOps.AddText(d, pw, page, textRect, one.Text, one.Size, one.Color, white,
                                    one.Family, one.Bold, one.Align));
        }

        // ---- halaman ----

        private void RotatePages(IEnumerable<int> pages, int deg)
        {
            var list = pages.ToList();
            string pw = password;
            Commit(list.Count == 1 ? "Halaman diputar" : "Semua halaman diputar", d => PdfOps.Rotate(d, pw, list, deg));
        }

        /// <summary>Halaman yang dipilih di thumbnail (urut). Bila tidak ada, halaman yang sedang tampil.</summary>
        private List<int> SelectedPages()
        {
            var list = thumbs.SelectedIndices.Cast<int>().OrderBy(i => i).ToList();
            if (list.Count == 0) list.Add(pageIndex);
            return list;
        }

        /// <summary>Menu klik kanan untuk halaman.</summary>
        private void ShowPageMenu(List<int> pages, Point screen, PointF? clickOnPage)
        {
            string label = pages.Count == 1 ? "Halaman " + (pages[0] + 1) : pages.Count + " Halaman Terpilih";
            var cm = new ContextMenuStrip { Font = Font };
            var title = new ToolStripMenuItem(label) { Enabled = false };
            cm.Items.Add(title);
            cm.Items.Add(new ToolStripSeparator());

            // ---- edit isi halaman (hanya dari klik kanan di halaman yang tampil) ----
            if (clickOnPage.HasValue && pages.Count == 1)
            {
                PointF at = clickOnPage.Value;
                var addHere = new ToolStripMenuItem("Tambah Teks di Sini...") { Font = new Font(Font, FontStyle.Bold) };
                addHere.Click += (s, e) => AddTextAt(at);
                cm.Items.Add(addHere);
            }
            if (pages.Count == 1)
            {
                var replace = new ToolStripMenuItem("Ganti / Hapus Teks (tarik kotak)") { ShortcutKeyDisplayString = "Ctrl+G" };
                replace.Click += (s, e) => { ShowPage(pages[0], true); SetTool(Tool.Whiteout); };
                var addText = new ToolStripMenuItem("Tambah Teks (klik di halaman)") { ShortcutKeyDisplayString = "Ctrl+T" };
                addText.Click += (s, e) => { ShowPage(pages[0], true); SetTool(Tool.AddText); };
                var sign = new ToolStripMenuItem("Tanda Tangan...") { ShortcutKeyDisplayString = "Ctrl+K" };
                sign.Click += (s, e) => { ShowPage(pages[0], true); StartSignature(); };
                cm.Items.Add(replace);
                cm.Items.Add(addText);
                cm.Items.Add(sign);
                cm.Items.Add(new ToolStripSeparator());
            }
            var del = new ToolStripMenuItem(pages.Count == 1 ? "Hapus Halaman Ini" : "Hapus " + pages.Count + " Halaman Ini")
            {
                ShortcutKeyDisplayString = "Del",
                ForeColor = Color.DarkRed
            };
            del.Click += (s, e) => DeletePages(pages);
            cm.Items.Add(del);
            cm.Items.Add(new ToolStripSeparator());
            var right = new ToolStripMenuItem("Putar ke Kanan");
            right.Click += (s, e) => RotatePages(pages, 90);
            var left = new ToolStripMenuItem("Putar ke Kiri");
            left.Click += (s, e) => RotatePages(pages, -90);
            cm.Items.Add(right);
            cm.Items.Add(left);
            cm.Items.Add(new ToolStripSeparator());
            var ext = new ToolStripMenuItem("Ekstrak ke PDF Baru...");
            ext.Click += (s, e) => ExtractPages(pages);
            cm.Items.Add(ext);
            var merge = new ToolStripMenuItem("Gabung dengan PDF Lain...");
            merge.Click += (s, e) => MergeDialog();
            cm.Items.Add(merge);
            cm.Items.Add(new ToolStripSeparator());
            var prop = new ToolStripMenuItem("Properti Dokumen (Metadata)...") { ShortcutKeyDisplayString = "Ctrl+I" };
            prop.Click += (s, e) => ShowProperties();
            cm.Items.Add(prop);
            cm.Closed += (s, e) => BeginInvoke(new Action(() => cm.Dispose()));
            cm.Show(screen);
        }

        private void ShowProperties()
        {
            if (view == null) return;
            try
            {
                var meta = PdfOps.ReadMeta(work, password);
                var edit = Dialogs.ShowProperties(this, meta, displayName, filePath, work.Length,
                    view.PageSizes[0], password != null);
                if (edit == null) return;
                string pw = password;
                Commit(edit.ClearAll ? "Semua metadata dihapus" : "Metadata diubah",
                    d => PdfOps.SetMeta(d, pw, edit.Title, edit.Author, edit.Subject, edit.Keywords, edit.ClearAll));
            }
            catch (Exception ex) { Error("Membaca properti dokumen", ex); }
        }

        private void ExtractPages(List<int> pages)
        {
            try { SaveNewFile(PdfOps.ExtractPages(work, password, pages), "_ekstrak", -1); }
            catch (Exception ex) { Error("Ekstrak halaman", ex); }
        }

        private void DeletePages(List<int> pages)
        {
            if (view.PageCount <= 1) { Info("Dokumen hanya punya 1 halaman, tidak bisa dihapus."); return; }
            if (pages.Count >= view.PageCount) { Info("Tidak bisa menghapus semua halaman. Sisakan minimal 1 halaman."); return; }
            string pw = password;
            Commit(pages.Count + " halaman dihapus", d => PdfOps.DeletePages(d, pw, pages));
        }

        private void DeletePagesDialog()
        {
            string s = Dialogs.AskPages(this, "Hapus Halaman", "Halaman yang akan DIHAPUS:", (pageIndex + 1).ToString());
            if (s == null) return;
            try { DeletePages(Util.ParsePages(s, view.PageCount)); }
            catch (ArgumentException ex) { Info(ex.Message); }
        }

        private void ExtractPagesDialog()
        {
            string s = Dialogs.AskPages(this, "Ekstrak Halaman", "Halaman yang akan diambil menjadi PDF baru:", "1-" + view.PageCount);
            if (s == null) return;
            try
            {
                var pages = Util.ParsePages(s, view.PageCount);
                byte[] res = PdfOps.ExtractPages(work, password, pages);
                SaveNewFile(res, "_ekstrak", -1);
            }
            catch (ArgumentException ex) { Info(ex.Message); }
            catch (Exception ex) { Error("Ekstrak halaman", ex); }
        }

        // =================================================================
        //  Proses panjang (berjalan di latar belakang)
        // =================================================================

        private async Task<T> RunBusy<T>(string message, Func<IProgress<string>, T> fn)
        {
            busy = true;
            UseWaitCursor = true;
            SetTool(Tool.None);
            UpdateUi();
            SetStatus(message);
            var progress = new Progress<string>(SetStatus);
            try
            {
                return await Task.Run(() => fn(progress));
            }
            finally
            {
                busy = false;
                UseWaitCursor = false;
                UpdateUi();
                if (pendingFiles.Count > 0)
                {
                    var files = pendingFiles.ToArray();
                    pendingFiles.Clear();
                    BeginInvoke(new Action(() => { foreach (var f in files) OpenPath(f); }));
                }
            }
        }

        /// <summary>Simpan hasil ke file baru, tampilkan perbandingan ukuran, tawarkan membuka hasilnya.</summary>
        private void SaveNewFile(byte[] result, string suffix, long sizeBefore, string baseName = null)
        {
            using (var sd = new SaveFileDialog
            {
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = Util.SafeFileName((baseName ?? BaseName) + suffix + ".pdf"),
                OverwritePrompt = true
            })
            {
                if (sd.ShowDialog(this) != DialogResult.OK) { SetStatus("Dibatalkan, hasil tidak disimpan."); return; }
                string target = Path.GetFullPath(sd.FileName);
                if (docs.Any(d => d.Dirty && d.FilePath != null &&
                        string.Equals(Path.GetFullPath(d.FilePath), target, StringComparison.OrdinalIgnoreCase)))
                {
                    Info("File itu sedang terbuka di tab lain dan punya perubahan yang belum disimpan.\nPilih nama file lain.");
                    return;
                }
                Util.SafeWrite(sd.FileName, result);
                string msg = "Hasil disimpan:\n" + sd.FileName;
                if (sizeBefore > 0)
                {
                    double saved = 100.0 * (sizeBefore - result.Length) / sizeBefore;
                    msg += "\n\nUkuran: " + Util.FormatSize(sizeBefore) + "  →  " + Util.FormatSize(result.Length) +
                           (saved > 0 ? "   (hemat " + saved.ToString("0") + "%)" : "   (tidak lebih kecil; coba resolusi lebih rendah / hitam putih)");
                }
                SetStatus("Hasil disimpan: " + sd.FileName);
                if (MessageBox.Show(msg + "\n\nBuka hasilnya sekarang?", AppInfo.Title, MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information) == DialogResult.Yes)
                    OpenPath(sd.FileName);
            }
        }

        private async void CompressLight()
        {
            byte[] data = work; string pw = password;
            try
            {
                var res = await RunBusy("Mengompres...", p => PdfOps.CompressLight(data, pw));
                SaveNewFile(res, "_kompres", data.Length);
            }
            catch (Exception ex) { Error("Kompres", ex); }
        }

        private async void RasterizeDialog()
        {
            var o = Dialogs.AskRaster(this);
            if (o == null) return;
            byte[] data = work; string pw = password;
            string suffix = o.Mode == RasterMode.Gray ? "_abuabu" : o.Mode == RasterMode.BlackWhite ? "_hitamputih"
                          : o.Mode == RasterMode.Auto ? "_kompres" : "_kompres";
            try
            {
                var res = await RunBusy("Memproses...", p =>
                    PdfOps.RasterizeToTarget(data, pw, o.Mode, o.Dpi, o.Quality, o.Threshold, o.MaxBytes, p));
                string info = "Resolusi dipakai: " + res.Dpi + " dpi";
                if (o.Mode == RasterMode.Auto) info += "\nHalaman foto (dijadikan abu-abu): " + res.PhotoPages;
                if (o.MaxBytes > 0 && !res.TargetMet)
                    info += "\n\nPERHATIAN: belum bisa di bawah " + Util.FormatSize(o.MaxBytes) +
                            " walau resolusi sudah diturunkan. Coba mode Hitam putih, turunkan kualitas JPEG, " +
                            "atau pecah PDF menjadi 2 file (Alat > Pisah PDF).";
                Info(info);
                SaveNewFile(res.Data, suffix, data.Length);
            }
            catch (Exception ex) { Error("Kompres & ubah warna", ex); }
        }

        private void WatermarkDialog()
        {
            var o = Dialogs.AskWatermark(this);
            if (o == null) return;
            string pw = password;
            Commit("Watermark dipasang", d => PdfOps.Watermark(d, pw, o.Text, o.Size, o.Opacity, o.Color, o.Diagonal));
        }

        private void ProtectDialog()
        {
            string np = Dialogs.AskPassword(this,
                "Password ini dibutuhkan untuk membuka PDF.\nCatat baik-baik — password yang lupa tidak bisa dipulihkan.", true);
            if (np == null) return;
            string pw = password;
            Commit("PDF dikunci dengan password", d => PdfOps.Protect(d, pw, np), np);
        }

        private void Unprotect()
        {
            if (password == null) { Info("PDF ini tidak dikunci password."); return; }
            string pw = password;
            Commit("Password dihapus", d => PdfOps.Unprotect(d, pw), null);
        }

        private void MergeDialog()
        {
            MergeFiles(null);
        }

        /// <summary>prefill = daftar file awal (dari Explorer); null = file dari tab yang terbuka.</summary>
        private async void MergeFiles(IEnumerable<string> prefill)
        {
            var start = prefill ?? docs.Where(d => !d.Dirty && d.FilePath != null).Select(d => d.FilePath);
            var req = Dialogs.AskMergeFiles(this, start);
            if (req == null) return;
            var files = req.Files;
            try
            {
                var res = await RunBusy("Menggabungkan...", p => PdfOps.Merge(files, p));
                string baseName = Path.GetFileNameWithoutExtension(files[0]) + "_gabungan";
                if (req.Preview)
                {
                    // buka sebagai tab baru yang belum disimpan
                    LoadDocument(res, null, null, Util.SafeFileName(baseName + ".pdf"));
                    cur.Dirty = true;
                    UpdateUi();
                    SetStatus("PRATINJAU hasil gabungan " + files.Count + " file (" + view.PageCount + " halaman, " +
                              Util.FormatSize(res.Length) + "). Periksa dulu, lalu Ctrl+S untuk menyimpan.");
                }
                else SaveNewFile(res, "_gabungan", -1, Path.GetFileNameWithoutExtension(files[0]));
            }
            catch (Exception ex) { Error("Gabung PDF", ex); }
        }

        private async void SplitDialog()
        {
            string s = Dialogs.AskSplit(this);
            if (s == null) return;
            List<List<int>> groups;
            try
            {
                groups = s.Length == 0
                    ? Enumerable.Range(0, view.PageCount).Select(i => new List<int> { i }).ToList()
                    : Util.ParseGroups(s, view.PageCount);
            }
            catch (ArgumentException ex) { Info(ex.Message); return; }

            string folder;
            using (var fb = new FolderBrowserDialog { Description = "Pilih folder untuk menyimpan hasil pisah PDF" })
            {
                if (filePath != null) fb.SelectedPath = Path.GetDirectoryName(filePath);
                if (fb.ShowDialog(this) != DialogResult.OK) return;
                folder = fb.SelectedPath;
            }

            byte[] data = work; string pw = password; string baseName = Util.SafeFileName(BaseName);
            try
            {
                int count = await RunBusy("Memisahkan...", p =>
                {
                    var parts = PdfOps.Split(data, pw, groups);
                    for (int i = 0; i < parts.Count; i++)
                        Util.SafeWrite(Path.Combine(folder, baseName + "_bagian" + (i + 1).ToString("000") + ".pdf"), parts[i]);
                    return parts.Count;
                });
                SetStatus(count + " file disimpan di " + folder);
                if (MessageBox.Show(count + " file PDF disimpan di:\n" + folder + "\n\nBuka foldernya?", AppInfo.Title,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    OpenFolder(folder);
            }
            catch (Exception ex) { Error("Pisah PDF", ex); }
        }

        private async void ToWord()
        {
            bool? withImages = Dialogs.AskWordMode(this);
            if (withImages == null) return;
            string target;
            using (var sd = new SaveFileDialog { Filter = "Dokumen Word (*.docx)|*.docx", FileName = Util.SafeFileName(BaseName + ".docx"), OverwritePrompt = true })
            {
                if (sd.ShowDialog(this) != DialogResult.OK) return;
                target = sd.FileName;
            }
            byte[] data = work; string pw = password; bool img = withImages.Value;
            try
            {
                int imagePages = await RunBusy("Konversi ke Word...", p => WordExport.Export(data, pw, target, img, p));
                string msg = "File Word disimpan:\n" + target;
                if (!img && imagePages > 0)
                    msg += "\n\n" + imagePages + " halaman tidak punya teks (kemungkinan hasil scan) sehingga dimasukkan sebagai gambar." +
                           "\nJalankan Konversi > OCR dulu bila ingin teksnya bisa diedit.";
                SetStatus("Word disimpan: " + target);
                if (MessageBox.Show(msg + "\n\nBuka di Word sekarang?", AppInfo.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    OpenWithShell(target);
            }
            catch (Exception ex) { Error("Konversi ke Word", ex); }
        }

        private async void ToImages()
        {
            var o = Dialogs.AskImageExport(this);
            if (o == null) return;
            string folder;
            using (var fb = new FolderBrowserDialog { Description = "Pilih folder untuk menyimpan gambar" })
            {
                if (filePath != null) fb.SelectedPath = Path.GetDirectoryName(filePath);
                if (fb.ShowDialog(this) != DialogResult.OK) return;
                folder = fb.SelectedPath;
            }
            byte[] data = work; string pw = password; string baseName = Util.SafeFileName(BaseName);
            try
            {
                int n = await RunBusy("Menyimpan gambar...", p => PdfOps.ExportImages(data, pw, folder, baseName, o.Jpg, o.Dpi, p));
                SetStatus(n + " gambar disimpan di " + folder);
                if (MessageBox.Show(n + " gambar disimpan di:\n" + folder + "\n\nBuka foldernya?", AppInfo.Title,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    OpenFolder(folder);
            }
            catch (Exception ex) { Error("PDF ke gambar", ex); }
        }

        private async void ImagesToPdf()
        {
            string[] files;
            using (var od = new OpenFileDialog
            {
                Filter = "Gambar (*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff)|*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff",
                Multiselect = true,
                Title = "Pilih gambar (urutan sesuai nama file)"
            })
            {
                if (od.ShowDialog(this) != DialogResult.OK) return;
                files = od.FileNames.OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
            }
            try
            {
                var res = await RunBusy("Membuat PDF dari gambar...", p => PdfOps.ImagesToPdf(files, p));
                SaveNewFile(res, "", -1, Path.GetFileNameWithoutExtension(files[0]));
            }
            catch (Exception ex) { Error("Gambar ke PDF", ex); }
        }

        private async void RunOcr()
        {
            var o = Dialogs.AskOcr(this);
            if (o == null) return;
            var missing = OcrService.MissingLanguages(o.Lang);
            if (missing.Count > 0)
            {
                ShowOcrHelp(missing);
                return;
            }
            string target;
            using (var sd = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = Util.SafeFileName(BaseName + "_ocr.pdf"), OverwritePrompt = true })
            {
                if (sd.ShowDialog(this) != DialogResult.OK) return;
                target = sd.FileName;
            }
            byte[] data = work; string pw = password;
            try
            {
                var res = await RunBusy("Menyiapkan OCR...", p => OcrService.Run(data, pw, o.Lang, o.Dpi, p));
                Util.SafeWrite(target, res.Pdf);
                string txt = Path.ChangeExtension(target, ".txt");
                File.WriteAllText(txt, res.Text, System.Text.Encoding.UTF8);
                SetStatus("OCR selesai: " + target);
                if (MessageBox.Show("OCR selesai.\n\nPDF (teks bisa dicari): " + target + "\nTeks: " + txt +
                                    "\n\nBuka PDF hasil OCR sekarang?", AppInfo.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    OpenPath(target);
            }
            catch (DllNotFoundException ex)
            {
                Error("OCR", new Exception("Komponen OCR tidak lengkap. Pasang \"Microsoft Visual C++ Redistributable 2015-2019\" (x86 dan x64), lalu coba lagi.\n\n" + ex.Message));
            }
            catch (Exception ex) { Error("OCR", ex); }
        }

        private void ShowOcrHelp() { ShowOcrHelp(null); }

        private void ShowOcrHelp(List<string> missing)
        {
            Directory.CreateDirectory(OcrService.TessdataPath);
            string msg = (missing != null && missing.Count > 0
                    ? "Data bahasa OCR belum terpasang: " + string.Join(", ", missing.Select(m => m + ".traineddata")) + "\n\n"
                    : "") +
                "Cara memasang data OCR (sekali saja):\n" +
                "1. Buka github.com/tesseract-ocr/tessdata_fast\n" +
                "2. Unduh file  ind.traineddata  (Indonesia) dan  eng.traineddata  (Inggris)\n" +
                "3. Salin kedua file ke folder:\n   " + OcrService.TessdataPath + "\n\n" +
                "Buka folder tersebut sekarang?";
            if (MessageBox.Show(msg, AppInfo.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                OpenFolder(OcrService.TessdataPath);
        }

        // =================================================================
        //  Satu jendela untuk semua PDF + aplikasi default
        // =================================================================

        /// <summary>Dipanggil dari thread pipe saat PDF diklik dua kali sementara aplikasi sudah terbuka.</summary>
        public void ReceiveFromOtherInstance(string[] files, bool merge)
        {
            for (int i = 0; i < 100 && !IsHandleCreated; i++) System.Threading.Thread.Sleep(100);
            if (!IsHandleCreated || IsDisposed) return;
            try
            {
                if (merge) BeginInvoke(new Action(() => QueueMerge(files)));
                else BeginInvoke(new Action(() => OpenFromOtherInstance(files)));
            }
            catch { }
        }

        /// <summary>
        /// Klik kanan beberapa PDF di Explorer > Gabungkan: Windows menjalankan satu perintah per file,
        /// jadi file dikumpulkan dulu sebentar (1,2 detik) lalu dialog Gabung dibuka sekali saja.
        /// </summary>
        private void QueueMerge(string[] files)
        {
            if (files == null) return;
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            TopMost = true;
            TopMost = false;
            Activate();
            foreach (var f in files)
                if (!mergeQueue.Contains(f, StringComparer.OrdinalIgnoreCase) && mergeQueue.Count < 200) mergeQueue.Add(f);
            if (mergeTimer == null)
            {
                mergeTimer = new Timer { Interval = 1200 };
                mergeTimer.Tick += (s, e) =>
                {
                    if (busy) return;                 // tunggu proses lain selesai, timer coba lagi
                    mergeTimer.Stop();
                    var list = mergeQueue.OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase).ToList();
                    mergeQueue.Clear();
                    if (list.Count > 0) MergeFiles(list);
                };
            }
            mergeTimer.Stop();
            mergeTimer.Start();
            SetStatus(mergeQueue.Count + " file siap digabung...");
        }

        private void OpenFromOtherInstance(string[] files)
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            TopMost = true;
            TopMost = false;
            Activate();
            if (files == null || files.Length == 0) return;
            if (busy)
            {
                pendingFiles.AddRange(files);
                SetStatus(files.Length + " file akan dibuka setelah proses selesai...");
                return;
            }
            foreach (var f in files) OpenPath(f);
        }

        private void MakeDefaultApp()
        {
            try { FileAssoc.MakeDefaultInteractive(this, false); SetStatus("Pengaturan aplikasi PDF default selesai."); }
            catch (Exception ex) { Error("Mengatur aplikasi default", ex); }
        }

        private void RemoveDefaultApp()
        {
            if (MessageBox.Show("Hapus PDF Studio dari daftar aplikasi pembuka PDF?\n" +
                                "(File PDF Anda tidak terpengaruh.)", AppInfo.Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            FileAssoc.Unregister();
            Info("PDF Studio sudah dihapus dari daftar aplikasi PDF.\nPilih aplikasi PDF lain lewat klik kanan file PDF > Open with.");
        }

        private static void OpenFolder(string folder)
        {
            try { Process.Start("explorer.exe", "\"" + folder + "\""); } catch { }
        }

        private void OpenWithShell(string file)
        {
            try { Process.Start(new ProcessStartInfo(file) { UseShellExecute = true }); }
            catch (Exception ex) { Error("Membuka file", ex); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (var d in docs) if (d.View != null) d.View.Dispose();
                if (signature != null) signature.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
