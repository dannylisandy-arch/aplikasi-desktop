using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Threading;
using System.IO;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;

namespace GaleriPro
{
    class Canvas : Panel
    {
        public Canvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
        }
    }

    delegate Bitmap EditOp(Bitmap src);

    class ViewerForm : Form
    {
        List<string> files;
        int index;
        string path;
        Bitmap img;
        string loadError;
        float zoom = 1f, offX, offY;
        bool fit = true;
        Bitmap cache; float cacheZoom = -1;
        bool panning; Point panStart; float panOffX, panOffY;
        // seleksi area untuk crop (koordinat foto)
        RectangleF sel = RectangleF.Empty;
        int selDrag;           // 0 tidak, 1 baru, 2 geser, 3-10 tepi/sudut
        PointF selDownImg; RectangleF selDownRect; Point downPt; bool downMoved;
        float cropRatio;       // 0 = bebas, selain itu lebar/tinggi
        bool HasSel { get { return sel.Width >= 2 && sel.Height >= 2; } }
        List<Bitmap> undo = new List<Bitmap>();
        bool dirty;
        bool showInfo = true, full;
        FormWindowState prevState; Rectangle prevBounds;
        System.Windows.Forms.Timer slide;
        int jpegQuality;

        Canvas canvas;
        ToolStrip bar;
        ToolStripLabel lblHint;
        ToolStripSplitButton btnSlide;
        ToolStripButton btnFilm;
        ToolStripLabel lblZoom;
        FilmStrip film;
        BufferedPanel infoBar;
        int hoverSide;
        bool hasAlpha;
        string fileMeta = "";
        TextureBrush checker;
        static readonly Color CanvasBack = Color.FromArgb(20, 21, 24);

        public List<string> ChangedFiles = new List<string>();
        public List<string> DeletedFiles = new List<string>();
        public bool MetaChanged;
        public string LastPath;
        public string StartHint;
        public string StartToastFile;
        public string StartToastTitle;
        public bool StartStudio;
        public bool CloseAfterSave;   // editor screenshot: tutup otomatis setelah disimpan

        // alat teks
        TextSpec pendingText;
        TextDialog textDlg;
        bool textPlace, textDrag, closing;
        Point textDragStart;
        PointF textPosStart;

        bool TextBusy { get { return textPlace || pendingText != null; } }
        bool ToolBusy { get { return TextBusy || eraseMode || bgBusy || drawMode; } }

        // alat gambar
        bool drawMode;
        List<DrawShape> shapes = new List<DrawShape>();
        DrawShape curShape;
        DrawDialog drawDlg;

        // overlay tampilan
        bool showHist, showLoupe, showNav = true, showClip, navDrag;
        int[] hR, hG, hB, hL;
        Bitmap navThumb, clipBmp;

        MenuStrip menu;
        EditPanel editPanel;
        string brushAction = "erase";
        bool bgBusy;
        string bgMsg = "";

        // hapus objek
        bool eraseMode, eraseDrawing, eraseUnpaint, aiRunning;
        Bitmap maskBmp;
        float maskScale = 1f;
        int brush = 40;
        PointF lastMaskPt;
        Point mousePos = new Point(-1000, -1000);
        BrushDialog eraseDlg;

        public ViewerForm(List<string> files, int index, bool slideshow)
        {
            this.files = files;
            this.index = Math.Max(0, Math.Min(files.Count - 1, index));
            jpegQuality = Math.Max(50, Math.Min(100, Db.GetSettingInt("JpegQ", 92)));
            Text = AppInfo.Title;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BackColor = CanvasBack;
            Font = new Font("Segoe UI", 9f);
            Width = 1100; Height = 760;
            StartPosition = FormStartPosition.CenterScreen;
            if (Db.GetSetting("ViewerMax", "1") == "1") WindowState = FormWindowState.Maximized;

            canvas = new Canvas();
            canvas.Dock = DockStyle.Fill;
            canvas.BackColor = CanvasBack;
            canvas.Paint += OnPaintCanvas;
            canvas.Resize += delegate { if (fit) ZoomFit(); else Clamp(); canvas.Invalidate(); };
            canvas.MouseDown += OnMouseDownCanvas;
            canvas.MouseMove += OnMouseMoveCanvas;
            canvas.MouseUp += OnMouseUpCanvas;
            canvas.MouseWheel += OnWheel;
            canvas.MouseEnter += delegate { if (!canvas.Focused && ActiveForm == this) canvas.Focus(); };
            canvas.DoubleClick += delegate { if (!HasSel && !ToolBusy && hoverSide == 0) ToggleFull(); };
            canvas.MouseLeave += delegate
            {
                mousePos = new Point(-1000, -1000);
                if (hoverSide != 0 || showLoupe) { hoverSide = 0; canvas.Invalidate(); }
            };

            film = new FilmStrip(files);
            film.Dock = DockStyle.Bottom;
            film.Picked = delegate(int i) { GoTo(i); canvas.Focus(); };
            film.Visible = Db.GetSetting("ViewerFilm", "1") == "1";

            infoBar = new BufferedPanel();
            infoBar.Dock = DockStyle.Bottom;
            infoBar.Height = 28;
            infoBar.BackColor = Theme.Panel;
            infoBar.Paint += OnPaintInfoBar;

            using (Bitmap cb = new Bitmap(16, 16))
            {
                using (Graphics cg = Graphics.FromImage(cb))
                {
                    cg.Clear(Color.FromArgb(200, 200, 200));
                    using (SolidBrush w = new SolidBrush(Color.FromArgb(240, 240, 240)))
                    { cg.FillRectangle(w, 0, 0, 8, 8); cg.FillRectangle(w, 8, 8, 8, 8); }
                }
                checker = new TextureBrush(new Bitmap(cb));
            }

            BuildBar();
            BuildMenu();
            editPanel = new EditPanel();
            editPanel.Dock = DockStyle.Right;
            editPanel.Visible = Db.GetSetting("EditPanel", "1") == "1";
            editPanel.Clicked = RunTool;
            showHist = Db.GetSetting("ShowHist", "0") == "1";
            showNav = Db.GetSetting("ShowNav", "1") == "1";
            btnFilm.Checked = film.Visible;
            Controls.Add(canvas);
            Controls.Add(editPanel);
            Controls.Add(film);
            Controls.Add(infoBar);
            Controls.Add(bar);
            Controls.Add(menu);
            MainMenuStrip = menu;
            HandleCreated += delegate { Icons.DarkTitleBar(this); };

            slide = new System.Windows.Forms.Timer();
            slide.Interval = Math.Max(1000, Db.GetSettingInt("SlideMs", 3000));
            slide.Tick += delegate { Next(true); };

            Shown += delegate
            {
                LoadCurrent();
                canvas.Focus();
                if (StartHint != null) lblHint.Text = StartHint;
                if (StartToastFile != null) SaveToast.ShowFor(this, StartToastTitle ?? (CloseAfterSave ? "Screenshot tersimpan - edit lalu Ctrl+S (editor tertutup sendiri)" : "Screenshot tersimpan - edit lalu Ctrl+S"), StartToastFile);
                if (StartStudio) BeginInvoke((MethodInvoker)delegate { DoStudio(); });
                if (slideshow) StartSlide();
            };
            FormClosing += OnClosingViewer;
        }

        // ================== Toolbar ==================
        ToolStripButton B(string icon, string tip, EventHandler click)
        {
            ToolStripButton b = new ToolStripButton(Icons.Get(icon, 22));
            b.ToolTipText = tip;
            b.DisplayStyle = ToolStripItemDisplayStyle.Image;
            b.Padding = new Padding(4, 2, 4, 2);
            b.Click += click;
            return b;
        }

        ToolStripMenuItem M(string text, EventHandler click)
        {
            ToolStripMenuItem m = new ToolStripMenuItem(text);
            m.Click += click;
            return m;
        }

        ToolStripMenuItem M(string text, string icon, EventHandler click)
        {
            ToolStripMenuItem m = M(text, click);
            m.Image = Icons.Get(icon, 16);
            return m;
        }

        void BuildBar()
        {
            bar = new ToolStrip();
            bar.GripStyle = ToolStripGripStyle.Hidden;
            bar.Padding = new Padding(6, 4, 6, 4);
            bar.ImageScalingSize = new Size(22, 22);
            bar.AutoSize = true;
            bar.Items.Add(B("prev", "Foto sebelumnya (Kiri / PgUp)", delegate { Prev(); }));
            bar.Items.Add(B("next", "Foto berikutnya (Kanan / PgDn)", delegate { Next(false); }));
            bar.Items.Add(new ToolStripSeparator());
            bar.Items.Add(B("zoomout", "Perkecil (-)", delegate { ZoomCenter(1f / 1.25f); }));
            bar.Items.Add(B("zoomin", "Perbesar (+)", delegate { ZoomCenter(1.25f); }));
            bar.Items.Add(B("fit", "Pas layar (F)", delegate { ZoomFit(); canvas.Invalidate(); }));
            bar.Items.Add(B("actual", "Ukuran asli 100% (1)", delegate { ZoomActual(); }));
            bar.Items.Add(new ToolStripSeparator());
            bar.Items.Add(B("rotl", "Putar kiri (L)", delegate { Rotate(RotateFlipType.Rotate270FlipNone); }));
            bar.Items.Add(B("rotr", "Putar kanan (R)", delegate { Rotate(RotateFlipType.Rotate90FlipNone); }));
            ToolStripSplitButton crop = new ToolStripSplitButton("Crop", Icons.Get("crop", 22));
            crop.DisplayStyle = ToolStripItemDisplayStyle.Image;
            crop.ToolTipText = "Crop: seret di foto untuk memilih area, lalu klik ini (atau Enter). Panah = pilih rasio";
            crop.ButtonClick += delegate { StartCrop(); };
            string[] rn = { "Bebas", "1:1  (kotak)", "3:4  (pas foto potret)", "4:3", "2:3  (4R potret)", "3:2  (4R lanskap)", "9:16  (story)", "16:9  (layar lebar)" };
            float[] rv = { 0, 1f, 3f / 4f, 4f / 3f, 2f / 3f, 3f / 2f, 9f / 16f, 16f / 9f };
            for (int ri = 0; ri < rn.Length; ri++)
            {
                float rr = rv[ri];
                ToolStripMenuItem mi = M("Rasio " + rn[ri], delegate { SetCropRatio(rr); });
                mi.Tag = rr;
                crop.DropDownItems.Add(mi);
            }
            crop.DropDownOpening += delegate
            {
                foreach (ToolStripItem it in crop.DropDownItems)
                {
                    ToolStripMenuItem mi = it as ToolStripMenuItem;
                    if (mi != null && mi.Tag is float) mi.Checked = Math.Abs((float)mi.Tag - cropRatio) < 0.001f;
                }
            };
            bar.Items.Add(crop);
            bar.Items.Add(B("text", "Tambah teks (T): klik di foto", delegate { StartText(); }));
            bar.Items.Add(B("erase", "Hapus objek (E): coret objek lalu Enter", delegate { StartErase(); }));
            bar.Items.Add(B("restore", "Perbaiki foto lama (O): debu, goresan, warna pudar, kontras", delegate { DoRestore(); }));
            bar.Items.Add(B("glass", "Hapus efek kaca / silau (G): foto dari balik kaca bingkai, etalase, layar", delegate { DoGlass(); }));
            bar.Items.Add(B("studio", "Studio Kreatif ala CapCut (K): filter, efek, teks bergaya, stiker, kanvas & bingkai, hapus latar", delegate { DoStudio(); }));

            ToolStripDropDownButton edit = new ToolStripDropDownButton("Edit", Icons.Get("edit", 22));
            edit.ToolTipText = "Edit & efek";
            edit.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            edit.DropDownItems.Add(M("Putar Kiri (L)", "rotl", delegate { Rotate(RotateFlipType.Rotate270FlipNone); }));
            edit.DropDownItems.Add(M("Putar Kanan (R)", "rotr", delegate { Rotate(RotateFlipType.Rotate90FlipNone); }));
            edit.DropDownItems.Add(M("Putar 180", delegate { Rotate(RotateFlipType.Rotate180FlipNone); }));
            edit.DropDownItems.Add(M("Balik Horizontal", delegate { Rotate(RotateFlipType.RotateNoneFlipX); }));
            edit.DropDownItems.Add(M("Balik Vertikal", delegate { Rotate(RotateFlipType.RotateNoneFlipY); }));
            edit.DropDownItems.Add(new ToolStripSeparator());
            edit.DropDownItems.Add(M("Crop area terpilih (C / Enter)", "crop", delegate { StartCrop(); }));
            edit.DropDownItems.Add(M("Tambah Teks (T)", "text", delegate { StartText(); }));
            edit.DropDownItems.Add(M("Hapus Objek (E)", "erase", delegate { StartErase(); }));
            edit.DropDownItems.Add(M("Perbaiki Foto Lama... (O)", "restore", delegate { DoRestore(); }));
            edit.DropDownItems.Add(M("Hapus Efek Kaca / Silau... (G)", "glass", delegate { DoGlass(); }));
            edit.DropDownItems.Add(M("Studio Kreatif ala CapCut... (K)", "studio", delegate { DoStudio(); }));
            edit.DropDownItems.Add(M("Kolase Foto...", "collage", delegate { DoCollage(); }));
            edit.DropDownItems.Add(M("Ubah Ukuran...", "fit", delegate { DoResize(); }));
            edit.DropDownItems.Add(M("Kecerahan / Kontras / Saturasi...", "edit", delegate { DoAdjust(); }));
            edit.DropDownItems.Add(new ToolStripSeparator());
            edit.DropDownItems.Add(M("Hitam Putih (Grayscale)", delegate { Apply(delegate(Bitmap bm) { return ImageUtil.Grayscale(bm); }); }));
            edit.DropDownItems.Add(M("Sepia", delegate { Apply(delegate(Bitmap bm) { return ImageUtil.Sepia(bm); }); }));
            edit.DropDownItems.Add(M("Negatif", delegate { Apply(delegate(Bitmap bm) { return ImageUtil.Invert(bm); }); }));
            edit.DropDownItems.Add(new ToolStripSeparator());
            edit.DropDownItems.Add(M("Undo (Ctrl+Z)", "undo", delegate { Undo(); }));
            bar.Items.Add(edit);
            bar.Items.Add(B("batch", "Panel Edit Mode (Ctrl+E)", delegate { ToggleEditPanel(); }));
            bar.Items.Add(B("undo", "Undo (Ctrl+Z)", delegate { Undo(); }));
            bar.Items.Add(new ToolStripSeparator());

            ToolStripSplitButton save = new ToolStripSplitButton("Simpan", Icons.Get("save", 22));
            save.ToolTipText = "Simpan (Ctrl+S)";
            save.DisplayStyle = ToolStripItemDisplayStyle.Image;
            save.ButtonClick += delegate { Save(); };
            save.DropDownItems.Add(M("Simpan (Ctrl+S)", "save", delegate { Save(); }));
            save.DropDownItems.Add(M("Simpan Sebagai... (Ctrl+Shift+S)", delegate { SaveAs(); }));
            ToolStripMenuItem q = new ToolStripMenuItem("Kualitas JPEG");
            foreach (int v in new int[] { 70, 80, 90, 92, 95, 100 })
            {
                int vv = v;
                q.DropDownItems.Add(M(v + "%", delegate { jpegQuality = vv; Db.SetSetting("JpegQ", vv.ToString()); Db.SaveSettings(); }));
            }
            q.DropDownOpening += delegate { foreach (ToolStripMenuItem it in q.DropDownItems) it.Checked = it.Text == jpegQuality + "%"; };
            save.DropDownItems.Add(q);
            bar.Items.Add(save);
            bar.Items.Add(B("print", "Print (Ctrl+P): print biasa / ukuran foto", delegate { DoPrint(); }));
            bar.Items.Add(B("delete", "Hapus ke Recycle Bin (Del)", delegate { DeleteCurrent(); }));
            ToolStripDropDownButton rate = new ToolStripDropDownButton("Rating", Icons.Get("star", 22, Theme.Star));
            rate.DisplayStyle = ToolStripItemDisplayStyle.Image;
            rate.ToolTipText = "Rating bintang (Ctrl+0..5)";
            for (int r = 0; r <= 5; r++) { int rr = r; rate.DropDownItems.Add(M(r == 0 ? "Tanpa rating  (Ctrl+0)" : r + " bintang  (Ctrl+" + r + ")", delegate { SetRating(rr); })); }
            bar.Items.Add(rate);
            bar.Items.Add(new ToolStripSeparator());

            btnSlide = new ToolStripSplitButton("Slideshow", Icons.Get("play", 22));
            btnSlide.DisplayStyle = ToolStripItemDisplayStyle.Image;
            btnSlide.ToolTipText = "Slideshow (Spasi)";
            btnSlide.ButtonClick += delegate { if (slide.Enabled) StopSlide(); else StartSlide(); };
            foreach (int sec in new int[] { 2, 3, 5, 8, 10 })
            {
                int ss = sec;
                btnSlide.DropDownItems.Add(M("Jeda " + sec + " detik", delegate { slide.Interval = ss * 1000; Db.SetSetting("SlideMs", (ss * 1000).ToString()); Db.SaveSettings(); }));
            }
            btnSlide.DropDownOpening += delegate
            {
                foreach (ToolStripItem it in btnSlide.DropDownItems)
                {
                    ToolStripMenuItem mi = it as ToolStripMenuItem;
                    if (mi != null) mi.Checked = mi.Text == "Jeda " + (slide.Interval / 1000) + " detik";
                }
            };
            bar.Items.Add(btnSlide);
            bar.Items.Add(B("full", "Layar penuh (F11 / Enter / klik ganda)", delegate { ToggleFull(); }));
            btnFilm = B("film", "Tampilkan/sembunyikan filmstrip (B)", delegate { ToggleFilm(); });
            bar.Items.Add(btnFilm);
            bar.Items.Add(B("info", "Info EXIF (I)", delegate { ShowExif(); }));

            ToolStripLabel badge = new ToolStripLabel(Theme.Badge);
            badge.Alignment = ToolStripItemAlignment.Right;
            badge.BackColor = Theme.Accent;
            badge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            badge.ToolTipText = AppInfo.Title + " - " + AppInfo.Credit;
            badge.Margin = new Padding(6, 0, 2, 0);
            bar.Items.Add(badge);
            lblZoom = new ToolStripLabel("100%");
            lblZoom.Alignment = ToolStripItemAlignment.Right;
            lblZoom.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblZoom.ToolTipText = "Zoom";
            bar.Items.Add(lblZoom);
            lblHint = new ToolStripLabel("");
            lblHint.Alignment = ToolStripItemAlignment.Right;
            bar.Items.Add(lblHint);
            Theme.Apply(bar);
            bar.BackColor = Theme.Panel;
            badge.ForeColor = Color.White;
            lblHint.ForeColor = Theme.Star;
        }

        // ================== Perbaikan foto lama ==================
        void DoRestore()
        {
            if (img == null || ToolBusy) return;
            StopSlide();
            if (full) ToggleFull();
            CancelCrop();
            RestoreSettings rs;
            using (RestoreDialog d = new RestoreDialog(img))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                rs = d.Settings.Copy();
            }
            RunBackground("Memperbaiki foto...  mohon tunggu", delegate(Bitmap b) { return PhotoRestore.Apply(b, rs); });
        }

        void DoGlass()
        {
            if (img == null || ToolBusy) return;
            StopSlide();
            if (full) ToggleFull();
            RectangleF area = HasSel ? sel : RectangleF.Empty;
            GlassSettings gs;
            using (GlassDialog d = new GlassDialog(img, area))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                gs = d.Settings.Copy();
            }
            CancelCrop();
            RunBackground("Menghapus efek kaca...  mohon tunggu", delegate(Bitmap b) { return GlassFix.Apply(b, gs); });
        }

        // proses berat di latar agar jendela tidak macet
        void RunBackground(string msg, EditOp op)
        {
            if (img == null || bgBusy) return;
            bgBusy = true; bgMsg = msg;
            lblHint.Text = msg + "  ";
            canvas.Cursor = Cursors.WaitCursor;
            canvas.Invalidate();
            Bitmap src = ImageUtil.Clone32(img);
            Thread th = new Thread(delegate()
            {
                Bitmap res = null; string err = null;
                try { res = op(src); }
                catch (Exception ex) { err = ex.Message; }
                finally { src.Dispose(); }
                try
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        bgBusy = false;
                        if (IsDisposed) { if (res != null) res.Dispose(); return; }
                        lblHint.Text = "";
                        canvas.Cursor = Cursors.Cross;
                        if (err != null) MessageBox.Show(this, "Gagal: " + err, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        else if (res != null) { Bitmap r = res; Apply(delegate(Bitmap b) { return r; }); }
                        canvas.Invalidate();
                    }));
                }
                catch { if (res != null) res.Dispose(); }
            });
            th.IsBackground = true;
            th.Start();
        }

        void DoPrint()
        {
            if (path == null || ToolBusy) return;
            StopSlide();
            if (full) ToggleFull();
            List<string> one = new List<string>();
            one.Add(path);
            using (PrintForm pf = new PrintForm(one, dirty ? img : null)) pf.ShowDialog(this);
            canvas.Focus();
        }

        void ToggleFilm()
        {
            film.Visible = !film.Visible;
            btnFilm.Checked = film.Visible;
            Db.SetSetting("ViewerFilm", film.Visible ? "1" : "0");
            if (film.Visible) film.SetCurrent(index);
        }

        void ShowExif()
        {
            if (path == null) return;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append(Path.GetFileName(path)).Append("\r\n").Append(fileMeta).Append("\r\n\r\n");
            foreach (KeyValuePair<string, string> kv in ImageUtil.ReadExif(path)) sb.Append(kv.Key).Append(": ").Append(kv.Value).Append("\r\n");
            sb.Append("\r\nFolder: ").Append(Path.GetDirectoryName(path));
            MessageBox.Show(this, sb.ToString(), "Info - " + AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void OnPaintInfoBar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Panel);
            using (Pen top = new Pen(Color.FromArgb(55, 58, 64))) g.DrawLine(top, 0, 0, infoBar.Width, 0);
            if (path == null) return;
            int h = infoBar.Height;
            Font bold = new Font(Font, FontStyle.Bold);
            string name = Path.GetFileName(path) + (dirty ? "  *" : "");
            Size ns = TextRenderer.MeasureText(name, bold);
            int x = 10;
            TextRenderer.DrawText(g, name, bold, new Rectangle(x, 0, Math.Min(ns.Width + 4, infoBar.Width / 2), h), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            x += Math.Min(ns.Width + 4, infoBar.Width / 2) + 12;
            string meta = (img != null ? img.Width + " x " + img.Height + " px   \u00B7   " : "") + fileMeta;
            string right = (index + 1) + " / " + files.Count + "      " + Math.Round(zoom * 100) + "%";
            Size rs = TextRenderer.MeasureText(right, Font);
            int rx = infoBar.Width - rs.Width - 12;
            TextRenderer.DrawText(g, right, Font, new Rectangle(rx, 0, rs.Width + 4, h), Theme.Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            MetaInfo m = Db.Get(path);
            int starsX = rx - 76;
            int metaRight = starsX - 24;
            if (m != null && m.Rating > 0) MainForm.DrawStars(g, starsX, (h - 11) / 2, m.Rating);
            if (m != null && m.Label.Length > 0)
                using (SolidBrush lb = new SolidBrush(Theme.LabelColor(m.Label))) g.FillEllipse(lb, starsX - 18, (h - 10) / 2, 10, 10);
            TextRenderer.DrawText(g, meta, Font, new Rectangle(x, 0, Math.Max(0, metaRight - x), h), Theme.Dim,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            bold.Dispose();
        }

        void RefreshStatus()
        {
            if (lblZoom != null) lblZoom.Text = img != null ? Math.Round(zoom * 100) + "%" : "";
            if (infoBar != null) infoBar.Invalidate();
        }

        // ================== Muat ==================
        void LoadCurrent()
        {
            CancelCrop();
            ClearUndo();
            dirty = false;
            if (img != null) { img.Dispose(); img = null; }
            ResetCache();
            loadError = null;
            if (files.Count == 0) { Close(); return; }
            path = files[index];
            LastPath = path;
            OverlaysDirty();
            film.Paused = true;
            try { img = ImageUtil.Load(path, out hasAlpha); }
            catch (Exception ex) { loadError = "Tidak bisa membuka gambar:\r\n" + ex.Message; }
            fileMeta = "";
            try
            {
                FileInfo fi = new FileInfo(path);
                fileMeta = ImageUtil.SizeText(fi.Length) + "   \u00B7   " + fi.LastWriteTime.ToString("dd-MM-yyyy HH:mm");
            }
            catch { }
            ZoomFit();
            UpdateTitle();
            film.SetCurrent(index);
            canvas.Invalidate();
            // v1.2.4: foto yang dibuka digambar dulu, baru thumbnail filmstrip (hanya yang tampil) dimuat
            try { if (canvas.IsHandleCreated) canvas.Update(); } catch { }
            if (IsHandleCreated) BeginInvoke(new MethodInvoker(delegate { if (!IsDisposed) film.Paused = false; }));
            else film.Paused = false;
        }

        void UpdateTitle()
        {
            Text = (dirty ? "* " : "") + Path.GetFileName(path) + "  (" + (index + 1) + "/" + files.Count + ")  -  " + AppInfo.Title;
            RefreshStatus();
        }

        bool ConfirmDiscard()
        {
            if (!dirty) return true;
            StopSlide();
            DialogResult r = MessageBox.Show(this, "Simpan perubahan pada " + Path.GetFileName(path) + "?", AppInfo.Title,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return false;
            if (r == DialogResult.Yes) return Save();
            return true;
        }

        void Next(bool fromSlide)
        {
            if (ToolBusy) return;
            if (files.Count < 2) return;
            if (!fromSlide && !ConfirmDiscard()) return;
            if (fromSlide && dirty) { StopSlide(); return; }
            index = (index + 1) % files.Count;
            LoadCurrent();
        }

        void Prev()
        {
            if (ToolBusy) return;
            if (files.Count < 2 || !ConfirmDiscard()) return;
            index = (index - 1 + files.Count) % files.Count;
            LoadCurrent();
        }

        void GoTo(int i)
        {
            if (ToolBusy) return;
            if (files.Count == 0 || i == index || !ConfirmDiscard()) return;
            index = Math.Max(0, Math.Min(files.Count - 1, i));
            LoadCurrent();
        }

        // ================== Zoom & gambar ==================
        void ResetCache()
        {
            if (cache != null) { cache.Dispose(); cache = null; }
            cacheZoom = -1;
        }

        void ZoomFit()
        {
            fit = true;
            if (img == null) return;
            float cw = Math.Max(1, canvas.ClientSize.Width), ch = Math.Max(1, canvas.ClientSize.Height);
            zoom = Math.Min(1f, Math.Min(cw / img.Width, ch / img.Height));
            Clamp();
        }

        void ZoomActual()
        {
            if (img == null) return;
            ZoomAt(1f / zoom, new Point(canvas.ClientSize.Width / 2, canvas.ClientSize.Height / 2));
        }

        void ZoomCenter(float factor)
        {
            ZoomAt(factor, new Point(canvas.ClientSize.Width / 2, canvas.ClientSize.Height / 2));
        }

        void ZoomAt(float factor, Point anchor)
        {
            if (img == null) return;
            float nz = Math.Max(0.02f, Math.Min(32f, zoom * factor));
            float ix = (anchor.X - offX) / zoom, iy = (anchor.Y - offY) / zoom;
            zoom = nz;
            offX = anchor.X - ix * zoom;
            offY = anchor.Y - iy * zoom;
            fit = false;
            Clamp();
            canvas.Invalidate();
        }

        void Clamp()
        {
            if (img == null) return;
            float w = img.Width * zoom, h = img.Height * zoom;
            float cw = canvas.ClientSize.Width, ch = canvas.ClientSize.Height;
            if (w <= cw) offX = (cw - w) / 2; else offX = Math.Min(0, Math.Max(cw - w, offX));
            if (h <= ch) offY = (ch - h) / 2; else offY = Math.Min(0, Math.Max(ch - h, offY));
        }

        void OnPaintCanvas(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(CanvasBack);
            if (img == null)
            {
                TextRenderer.DrawText(g, loadError ?? "", Font, canvas.ClientRectangle, Color.Silver,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                DrawInfo(g);
                return;
            }
            float w = img.Width * zoom, h = img.Height * zoom;
            // bayangan halus di sekeliling foto
            if (!full)
            {
                for (int i = 1; i <= 6; i++)
                    using (Pen sp = new Pen(Color.FromArgb(34 - i * 5, 0, 0, 0), 1))
                        g.DrawRectangle(sp, offX - i, offY - i, w + i * 2 - 1, h + i * 2 - 1);
            }
            if (hasAlpha)
            {
                RectangleF cr = RectangleF.Intersect(new RectangleF(offX, offY, w, h), canvas.ClientRectangle);
                if (cr.Width > 0 && cr.Height > 0) g.FillRectangle(checker, cr);
            }
            if (zoom < 1f)
            {
                if (cache == null || cacheZoom != zoom)
                {
                    ResetCache();
                    int cw = Math.Max(1, (int)Math.Round(w)), ch = Math.Max(1, (int)Math.Round(h));
                    cache = new Bitmap(cw, ch, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (Graphics cg = Graphics.FromImage(cache))
                    {
                        cg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        cg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        cg.DrawImage(img, new Rectangle(0, 0, cw, ch));
                    }
                    cacheZoom = zoom;
                }
                g.DrawImageUnscaled(cache, (int)Math.Round(offX), (int)Math.Round(offY));
            }
            else
            {
                RectangleF dest = new RectangleF(offX, offY, w, h);
                RectangleF vis = RectangleF.Intersect(dest, canvas.ClientRectangle);
                if (vis.Width > 0 && vis.Height > 0)
                {
                    RectangleF src = new RectangleF((vis.X - offX) / zoom, (vis.Y - offY) / zoom, vis.Width / zoom, vis.Height / zoom);
                    g.InterpolationMode = zoom >= 2.5f ? InterpolationMode.NearestNeighbor : InterpolationMode.Bilinear;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(img, vis, src, GraphicsUnit.Pixel);
                }
            }
            if (showClip) DrawClip(g, w, h);
            if (drawMode && shapes.Count > 0)
            {
                GraphicsState ds = g.Save();
                g.TranslateTransform(offX, offY);
                g.ScaleTransform(zoom, zoom);
                DrawRender.Draw(g, shapes);
                g.Restore(ds);
            }
            if (HasSel && !ToolBusy) DrawSelection(g);
            if (bgBusy)
            {
                using (Font bf = new Font("Segoe UI", 13f, FontStyle.Bold))
                {
                    Size ms = TextRenderer.MeasureText(bgMsg, bf);
                    Rectangle box = new Rectangle((canvas.ClientSize.Width - ms.Width) / 2 - 20, (canvas.ClientSize.Height - ms.Height) / 2 - 14, ms.Width + 40, ms.Height + 28);
                    using (SolidBrush bb = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) g.FillRectangle(bb, box);
                    TextRenderer.DrawText(g, bgMsg, bf, box, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
            if (eraseMode && maskBmp != null)
            {
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ColorMatrix cm = new ColorMatrix();
                    cm.Matrix33 = 0.5f;
                    ia.SetColorMatrix(cm);
                    g.InterpolationMode = InterpolationMode.Bilinear;
                    g.DrawImage(maskBmp, new Rectangle((int)Math.Round(offX), (int)Math.Round(offY), (int)Math.Round(w), (int)Math.Round(h)),
                        0, 0, maskBmp.Width, maskBmp.Height, GraphicsUnit.Pixel, ia);
                }
                if (!aiRunning && canvas.ClientRectangle.Contains(mousePos))
                {
                    SmoothingMode sm = g.SmoothingMode;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (Pen pb = new Pen(Color.FromArgb(160, 0, 0, 0), 3)) g.DrawEllipse(pb, mousePos.X - brush / 2f, mousePos.Y - brush / 2f, brush, brush);
                    using (Pen pw = new Pen(Color.White, 1.3f)) g.DrawEllipse(pw, mousePos.X - brush / 2f, mousePos.Y - brush / 2f, brush, brush);
                    g.SmoothingMode = sm;
                }
                if (aiRunning)
                {
                    string msg = "Memproses...  mohon tunggu";
                    using (Font bf = new Font("Segoe UI", 13f, FontStyle.Bold))
                    {
                        Size ms = TextRenderer.MeasureText(msg, bf);
                        Rectangle box = new Rectangle((canvas.ClientSize.Width - ms.Width) / 2 - 20, (canvas.ClientSize.Height - ms.Height) / 2 - 14, ms.Width + 40, ms.Height + 28);
                        using (SolidBrush bb = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) g.FillRectangle(bb, box);
                        TextRenderer.DrawText(g, msg, bf, box, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }
                }
            }
            if (pendingText != null)
            {
                GraphicsState gs = g.Save();
                g.TranslateTransform(offX, offY);
                g.ScaleTransform(zoom, zoom);
                TextRender.Draw(g, pendingText);
                g.Restore(gs);
                RectangleF tb = TextRender.Bounds(pendingText);
                RectangleF sr = new RectangleF(offX + tb.X * zoom, offY + tb.Y * zoom, tb.Width * zoom, tb.Height * zoom);
                using (Pen dp = new Pen(Theme.Accent, 1)) { dp.DashStyle = DashStyle.Dash; g.DrawRectangle(dp, sr.X, sr.Y, sr.Width, sr.Height); }
            }
            DrawArrows(g);
            DrawNavigator(g);
            if (showHist) DrawHistogram(g);
            if (showLoupe) DrawLoupe(g);
            DrawInfo(g);
            if (lblZoom != null && lblZoom.Text != Math.Round(zoom * 100) + "%") RefreshStatus();
        }

        // panah bulat kiri/kanan saat mouse di tepi gambar
        void DrawArrows(Graphics g)
        {
            if (hoverSide == 0 || files.Count < 2 || HasSel || selDrag != 0) return;
            int d = 46;
            int cx = hoverSide < 0 ? 18 : canvas.ClientSize.Width - 18 - d;
            int cy = canvas.ClientSize.Height / 2 - d / 2;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillEllipse(b, cx, cy, d, d);
            using (Pen p = new Pen(Color.FromArgb(70, 255, 255, 255), 1)) g.DrawEllipse(p, cx, cy, d, d);
            g.DrawImage(Icons.Get(hoverSide < 0 ? "prev" : "next", 26, Color.White), cx + (d - 26) / 2, cy + (d - 26) / 2, 26, 26);
            g.SmoothingMode = old;
        }

        int SideAt(Point p)
        {
            if (files.Count < 2 || HasSel || selDrag != 0 || ToolBusy) return 0;
            int zone = Math.Min(110, canvas.ClientSize.Width / 6);
            if (p.X < zone) return -1;
            if (p.X > canvas.ClientSize.Width - zone) return 1;
            return 0;
        }

        void DrawInfo(Graphics g)
        {
            // di mode normal info ada di status bar bawah; overlay hanya di layar penuh
            if (!showInfo || path == null || !full) return;
            string t = Path.GetFileName(path) + "   " + (index + 1) + " / " + files.Count;
            if (img != null) t += "   " + img.Width + " x " + img.Height + "   " + Math.Round(zoom * 100) + "%";
            if (dirty) t += "   (belum disimpan)";
            Size sz = TextRenderer.MeasureText(t, Font);
            MetaInfo m = Db.Get(path);
            int extra = m != null && m.Rating > 0 ? 70 : 0;
            Rectangle box = new Rectangle(8, 8, sz.Width + 16 + extra, sz.Height + 10);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(160, 0, 0, 0))) g.FillRectangle(b, box);
            if (m != null && m.Label.Length > 0) using (SolidBrush lb = new SolidBrush(Theme.LabelColor(m.Label))) g.FillRectangle(lb, box.X, box.Y, 4, box.Height);
            TextRenderer.DrawText(g, t, Font, new Point(16, 13), Color.White);
            if (extra > 0) MainForm.DrawStars(g, 16 + sz.Width + 4, 8 + (box.Height - 11) / 2, m.Rating);
            if (slide.Enabled)
                TextRenderer.DrawText(g, "Slideshow - Spasi untuk berhenti", Font, new Point(16, box.Bottom + 6), Color.Silver);
        }

        // ================== Mouse ==================
        void OnMouseDownCanvas(object sender, MouseEventArgs e)
        {
            canvas.Focus();
            if (e.Button == MouseButtons.Left && NavRect().Contains(e.Location)) { navDrag = true; NavJump(e.Location); return; }
            if (drawMode && img != null && drawDlg != null && e.Button == MouseButtons.Left && (ModifierKeys & Keys.Control) == 0)
            {
                curShape = new DrawShape();
                curShape.Kind = drawDlg.Kind; curShape.Col = drawDlg.Col; curShape.Width = drawDlg.PenWidth / zoom;
                curShape.Pts.Add(ScreenToImg(e.Location));
                shapes.Add(curShape);
                canvas.Invalidate();
                return;
            }
            if (eraseMode && img != null && maskBmp != null && (ModifierKeys & Keys.Control) == 0)
            {
                if (aiRunning || (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right)) return;
                eraseDrawing = true;
                eraseUnpaint = e.Button == MouseButtons.Right || (ModifierKeys & Keys.Shift) != 0;
                lastMaskPt = ToMask(e.Location);
                PaintMask(lastMaskPt, lastMaskPt);
                canvas.Invalidate();
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (TextBusy && img != null)
            {
                PointF ip = new PointF((e.X - offX) / zoom, (e.Y - offY) / zoom);
                if (pendingText == null) BeginText(ip);
                else
                {
                    RectangleF tb = TextRender.Bounds(pendingText);
                    if (!tb.Contains(ip)) pendingText.Pos = new PointF(ip.X, ip.Y - pendingText.Size * 0.5f);
                    textDrag = true; textDragStart = e.Location; textPosStart = pendingText.Pos;
                    canvas.Cursor = Cursors.SizeAll;
                    canvas.Invalidate();
                }
                return;
            }
            if (img == null) return;
            bool bigger = img.Width * zoom > canvas.ClientSize.Width || img.Height * zoom > canvas.ClientSize.Height;
            // geser foto: klik kanan / tengah / Ctrl+seret
            if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && (ModifierKeys & Keys.Control) != 0))
            {
                if (bigger) { panning = true; panStart = e.Location; panOffX = offX; panOffY = offY; canvas.Cursor = Cursors.SizeAll; }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            // kiri: pilih / ubah area seleksi
            downPt = e.Location; downMoved = false;
            PointF ipt = ScreenToImg(e.Location);
            int hit = HitSel(e.Location);
            if (hit != 0) { selDrag = hit; selDownImg = ipt; selDownRect = sel; }
            else { selDrag = 1; selDownImg = ClampImg(ipt); }
        }

        void OnMouseMoveCanvas(object sender, MouseEventArgs e)
        {
            mousePos = e.Location;
            if (navDrag) { NavJump(e.Location); return; }
            if (curShape != null)
            {
                PointF ip = ScreenToImg(e.Location);
                if (curShape.Kind == 0 || curShape.Kind == 5) curShape.Pts.Add(ip);
                else if (curShape.Pts.Count == 1) curShape.Pts.Add(ip);
                else curShape.Pts[curShape.Pts.Count - 1] = ip;
                canvas.Invalidate();
                return;
            }
            if (showLoupe) canvas.Invalidate();
            if (eraseMode)
            {
                mousePos = e.Location;
                if (eraseDrawing && maskBmp != null)
                {
                    PointF p = ToMask(e.Location);
                    PaintMask(lastMaskPt, p);
                    lastMaskPt = p;
                }
                if (!panning) { canvas.Invalidate(); return; }
            }
            if (textDrag && pendingText != null)
            {
                pendingText.Pos = new PointF(textPosStart.X + (e.X - textDragStart.X) / zoom, textPosStart.Y + (e.Y - textDragStart.Y) / zoom);
                canvas.Invalidate();
                return;
            }
            if (selDrag != 0)
            {
                if (!downMoved && Math.Abs(e.X - downPt.X) + Math.Abs(e.Y - downPt.Y) < 5) return;
                downMoved = true;
                DragSel(ScreenToImg(e.Location));
                canvas.Invalidate();
                return;
            }
            if (panning)
            {
                offX = panOffX + (e.X - panStart.X);
                offY = panOffY + (e.Y - panStart.Y);
                Clamp();
                canvas.Invalidate();
                return;
            }
            if (ToolBusy) return;
            int side = SideAt(e.Location);
            if (side != hoverSide) { hoverSide = side; canvas.Invalidate(); }
            int h = HitSel(e.Location);
            Cursor cur = Cursors.Cross;
            if (side != 0) cur = Cursors.Hand;
            else if (h == 2) cur = Cursors.SizeAll;
            else if (h == 3 || h == 4) cur = Cursors.SizeWE;
            else if (h == 5 || h == 6) cur = Cursors.SizeNS;
            else if (h == 7 || h == 10) cur = Cursors.SizeNWSE;
            else if (h == 8 || h == 9) cur = Cursors.SizeNESW;
            if (canvas.Cursor != cur) canvas.Cursor = cur;
        }

        void OnMouseUpCanvas(object sender, MouseEventArgs e)
        {
            if (navDrag) { navDrag = false; return; }
            if (curShape != null) { curShape = null; canvas.Invalidate(); return; }
            if (eraseDrawing) { eraseDrawing = false; return; }
            if (textDrag) { textDrag = false; canvas.Cursor = Cursors.IBeam; return; }
            if (selDrag != 0)
            {
                int mode = selDrag;
                selDrag = 0;
                if (!downMoved && mode == 1)
                {
                    // klik biasa: hapus seleksi, atau navigasi di tepi
                    if (HasSel) { CancelCrop(); return; }
                    int side = SideAt(downPt);
                    if (side < 0) Prev(); else if (side > 0) Next(false);
                    return;
                }
                if (!HasSel) sel = RectangleF.Empty;
                UpdateSelHint();
                canvas.Invalidate();
                return;
            }
            panning = false;
            canvas.Cursor = eraseMode ? Cursors.Cross : (ToolBusy ? Cursors.Default : Cursors.Cross);
        }

        void OnWheel(object sender, MouseEventArgs e)
        {
            if (eraseMode && (ModifierKeys & Keys.Control) == 0) { SetBrush(brush + (e.Delta > 0 ? 6 : -6)); return; }
            if ((ModifierKeys & Keys.Control) != 0 || HasSel)
                ZoomAt(e.Delta > 0 ? 1.2f : 1f / 1.2f, e.Location);
            else if (e.Delta < 0) Next(false);
            else Prev();
        }

        PointF ScreenToImg(Point p)
        {
            return new PointF((p.X - offX) / zoom, (p.Y - offY) / zoom);
        }

        PointF ClampImg(PointF p)
        {
            if (img == null) return p;
            return new PointF(Math.Max(0, Math.Min(img.Width, p.X)), Math.Max(0, Math.Min(img.Height, p.Y)));
        }

        RectangleF ImgToScreen(RectangleF r)
        {
            return new RectangleF(offX + r.X * zoom, offY + r.Y * zoom, r.Width * zoom, r.Height * zoom);
        }

        // 0 = luar, 2 = dalam, 3 kiri, 4 kanan, 5 atas, 6 bawah, 7 kiri-atas, 8 kanan-atas, 9 kiri-bawah, 10 kanan-bawah
        int HitSel(Point p)
        {
            if (!HasSel || ToolBusy) return 0;
            RectangleF r = ImgToScreen(sel);
            float t = 7;
            bool l = Math.Abs(p.X - r.Left) <= t, rt = Math.Abs(p.X - r.Right) <= t;
            bool tp = Math.Abs(p.Y - r.Top) <= t, bt = Math.Abs(p.Y - r.Bottom) <= t;
            bool inX = p.X >= r.Left - t && p.X <= r.Right + t, inY = p.Y >= r.Top - t && p.Y <= r.Bottom + t;
            if (l && tp) return 7; if (rt && tp) return 8; if (l && bt) return 9; if (rt && bt) return 10;
            if (l && inY) return 3; if (rt && inY) return 4; if (tp && inX) return 5; if (bt && inX) return 6;
            if (r.Contains(p)) return 2;
            return 0;
        }

        // persegi dari titik jangkar a ke b, mengikuti rasio & batas foto
        RectangleF RectFrom(PointF a, PointF b)
        {
            b = ClampImg(b);
            float w = b.X - a.X, h = b.Y - a.Y;
            if (cropRatio > 0)
            {
                float aw = Math.Abs(w), ah = Math.Abs(h);
                if (aw / cropRatio > ah) ah = aw / cropRatio; else aw = ah * cropRatio;
                // batasi agar tetap di dalam foto
                float maxW = w >= 0 ? img.Width - a.X : a.X, maxH = h >= 0 ? img.Height - a.Y : a.Y;
                float sc = Math.Min(1f, Math.Min(maxW / Math.Max(0.01f, aw), maxH / Math.Max(0.01f, ah)));
                aw *= sc; ah *= sc;
                w = w >= 0 ? aw : -aw; h = h >= 0 ? ah : -ah;
            }
            return RectangleF.FromLTRB(Math.Min(a.X, a.X + w), Math.Min(a.Y, a.Y + h), Math.Max(a.X, a.X + w), Math.Max(a.Y, a.Y + h));
        }

        void DragSel(PointF ip)
        {
            RectangleF r = selDownRect;
            float dx = ip.X - selDownImg.X, dy = ip.Y - selDownImg.Y;
            switch (selDrag)
            {
                case 1: sel = RectFrom(selDownImg, ip); break;
                case 2:
                    float nx = Math.Max(0, Math.Min(img.Width - r.Width, r.X + dx));
                    float ny = Math.Max(0, Math.Min(img.Height - r.Height, r.Y + dy));
                    sel = new RectangleF(nx, ny, r.Width, r.Height);
                    break;
                case 7: sel = RectFrom(new PointF(r.Right, r.Bottom), ip); break;
                case 8: sel = RectFrom(new PointF(r.Left, r.Bottom), ip); break;
                case 9: sel = RectFrom(new PointF(r.Right, r.Top), ip); break;
                case 10: sel = RectFrom(new PointF(r.Left, r.Top), ip); break;
                default:
                    if (cropRatio > 0)
                    {
                        // tepi dengan rasio: perlakukan seperti sudut berlawanan
                        if (selDrag == 3) sel = RectFrom(new PointF(r.Right, r.Top), new PointF(ip.X, r.Bottom));
                        else if (selDrag == 4) sel = RectFrom(new PointF(r.Left, r.Top), new PointF(ip.X, r.Bottom));
                        else if (selDrag == 5) sel = RectFrom(new PointF(r.Left, r.Bottom), new PointF(r.Right, ip.Y));
                        else sel = RectFrom(new PointF(r.Left, r.Top), new PointF(r.Right, ip.Y));
                    }
                    else
                    {
                        PointF c = ClampImg(ip);
                        float L = r.Left, T = r.Top, R = r.Right, Bm = r.Bottom;
                        if (selDrag == 3) L = c.X; else if (selDrag == 4) R = c.X; else if (selDrag == 5) T = c.Y; else Bm = c.Y;
                        sel = RectangleF.FromLTRB(Math.Min(L, R), Math.Min(T, Bm), Math.Max(L, R), Math.Max(T, Bm));
                    }
                    break;
            }
            UpdateSelHint();
        }

        void SetCropRatio(float r)
        {
            cropRatio = r;
            if (img == null || r <= 0) { canvas.Invalidate(); return; }
            // buat / sesuaikan seleksi di tengah dengan rasio baru
            RectangleF basis = HasSel ? sel : new RectangleF(0, 0, img.Width, img.Height);
            float w = basis.Width, h = basis.Height;
            if (w / h > r) w = h * r; else h = w / r;
            if (!HasSel) { w *= 0.9f; h *= 0.9f; }
            float cx = basis.X + basis.Width / 2, cy = basis.Y + basis.Height / 2;
            float x = Math.Max(0, Math.Min(img.Width - w, cx - w / 2)), y = Math.Max(0, Math.Min(img.Height - h, cy - h / 2));
            sel = new RectangleF(x, y, w, h);
            UpdateSelHint();
            canvas.Invalidate();
            canvas.Focus();
        }

        void UpdateSelHint()
        {
            if (lblHint == null) return;
            if (HasSel) lblHint.Text = "Area " + (int)Math.Round(sel.Width) + " x " + (int)Math.Round(sel.Height) + " px  -  klik Crop / Enter = potong, Esc = batal  ";
            else if (lblHint.Text.StartsWith("Area ")) lblHint.Text = "";
        }

        void DrawSelection(Graphics g)
        {
            RectangleF r = ImgToScreen(sel);
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
            using (Region reg = new Region(canvas.ClientRectangle))
            {
                reg.Exclude(r);
                g.FillRegion(dim, reg);
            }
            using (Pen thirds = new Pen(Color.FromArgb(90, 255, 255, 255), 1))
            {
                for (int i = 1; i <= 2; i++)
                {
                    g.DrawLine(thirds, r.X + r.Width * i / 3, r.Y, r.X + r.Width * i / 3, r.Bottom);
                    g.DrawLine(thirds, r.X, r.Y + r.Height * i / 3, r.Right, r.Y + r.Height * i / 3);
                }
            }
            using (Pen p = new Pen(Color.White, 1.5f)) { p.DashStyle = DashStyle.Dash; g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height); }
            PointF[] hs = {
                new PointF(r.Left, r.Top), new PointF(r.Right, r.Top), new PointF(r.Left, r.Bottom), new PointF(r.Right, r.Bottom),
                new PointF(r.Left + r.Width / 2, r.Top), new PointF(r.Left + r.Width / 2, r.Bottom),
                new PointF(r.Left, r.Top + r.Height / 2), new PointF(r.Right, r.Top + r.Height / 2) };
            using (SolidBrush hb = new SolidBrush(Color.White))
            using (Pen hp = new Pen(Theme.Accent, 1))
                foreach (PointF h in hs) { g.FillRectangle(hb, h.X - 4, h.Y - 4, 8, 8); g.DrawRectangle(hp, h.X - 4, h.Y - 4, 8, 8); }
            string t = (int)Math.Round(sel.Width) + " x " + (int)Math.Round(sel.Height) + "   -   klik Crop / Enter";
            Size ts = TextRenderer.MeasureText(t, Font);
            float ly = r.Bottom + 8 + ts.Height > canvas.ClientSize.Height ? r.Top - ts.Height - 10 : r.Bottom + 8;
            Rectangle tb = new Rectangle((int)r.X, (int)Math.Max(0, ly), ts.Width + 12, ts.Height + 6);
            using (SolidBrush bb = new SolidBrush(Theme.Accent)) g.FillRectangle(bb, tb);
            TextRenderer.DrawText(g, t, Font, tb, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        // ================== Edit ==================
        void PushUndo(Bitmap b)
        {
            undo.Add(b);
            while (undo.Count > 10) { undo[0].Dispose(); undo.RemoveAt(0); }
        }

        void ClearUndo()
        {
            foreach (Bitmap b in undo) b.Dispose();
            undo.Clear();
        }

        void Apply(EditOp op)
        {
            if (img == null) return;
            sel = RectangleF.Empty;
            StopSlide();
            Cursor = Cursors.WaitCursor;
            try
            {
                Bitmap nb = op(img);
                bool same = nb.Width == img.Width && nb.Height == img.Height;
                PushUndo(img);
                img = nb;
                dirty = true;
                ResetCache();
                OverlaysDirty();
                if (same && !fit) Clamp(); else ZoomFit();
                UpdateTitle();
                canvas.Invalidate();
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal: " + ex.Message, AppInfo.Title); }
            finally { Cursor = Cursors.Default; }
        }

        void Rotate(RotateFlipType t)
        {
            Apply(delegate(Bitmap b) { Bitmap c = ImageUtil.Clone32(b); c.RotateFlip(t); return c; });
        }

        void Undo()
        {
            if (undo.Count == 0) return;
            if (img != null) img.Dispose();
            img = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            dirty = undo.Count > 0;
            ResetCache();
            OverlaysDirty();
            ZoomFit();
            UpdateTitle();
            canvas.Invalidate();
        }

        // ================== Hapus objek ==================
        void StartErase() { StartBrush("erase"); }

        void StartBrush(string action)
        {
            if (img == null || ToolBusy) return;
            brushAction = action;
            StopSlide();
            if (full) ToggleFull();
            CancelCrop();
            eraseMode = true;
            brush = Math.Max(4, Math.Min(300, Db.GetSettingInt("EraseBrush", 40)));
            NewMask();
            canvas.Cursor = Cursors.Cross;
            if (action == "redeye")
            {
                lblHint.Text = "Coret mata yang merah  -  Enter = perbaiki, Esc = selesai  ";
                eraseDlg = new BrushDialog(brush, "Mata Merah", "Coret / klik pada mata yang merah.", "Perbaiki Mata Merah (Enter)", null, false);
            }
            else if (action == "dodge")
            {
                lblHint.Text = "Coret area yang mau diterangkan / digelapkan  -  Enter = terapkan, Esc = selesai  ";
                eraseDlg = new BrushDialog(brush, "Dodge & Burn", "Coret area yang mau diubah.", "Terapkan (Enter)",
                    new string[] { "Terangkan (Dodge)", "Gelapkan (Burn)" }, true);
            }
            else
            {
                lblHint.Text = "Coret objek yang mau dihapus  -  Enter = hapus, Esc = selesai  ";
                eraseDlg = new BrushDialog(brush, "Hapus Objek", "Coret objek yang mau dihapus (seret mouse).", "Hapus (Enter)", null, false);
            }
            eraseDlg.BrushChanged = delegate(int v) { brush = v; canvas.Invalidate(); };
            eraseDlg.DoErase = DoQuickErase;
            eraseDlg.DoClear = delegate { NewMask(); canvas.Invalidate(); canvas.Focus(); };
            eraseDlg.FormClosed += delegate { eraseDlg = null; EndErase(); };
            eraseDlg.StartPosition = FormStartPosition.Manual;
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            eraseDlg.Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - eraseDlg.Width - 20, Right - eraseDlg.Width - 30)), Math.Max(wa.Top, Top + 100));
            eraseDlg.Show(this);
            canvas.Focus();
            canvas.Invalidate();
        }

        void NewMask()
        {
            if (maskBmp != null) { maskBmp.Dispose(); maskBmp = null; }
            if (img == null) return;
            maskScale = Math.Min(1f, 2048f / Math.Max(img.Width, img.Height));
            maskBmp = new Bitmap(Math.Max(1, (int)Math.Round(img.Width * maskScale)), Math.Max(1, (int)Math.Round(img.Height * maskScale)), PixelFormat.Format32bppArgb);
        }

        void EndErase()
        {
            if (aiRunning) return;
            eraseMode = false; eraseDrawing = false;
            if (maskBmp != null) { maskBmp.Dispose(); maskBmp = null; }
            Db.SetSetting("EraseBrush", brush.ToString());
            if (closing || IsDisposed) return;
            canvas.Cursor = Cursors.Default;
            lblHint.Text = "";
            canvas.Invalidate();
        }

        void SetBrush(int v)
        {
            brush = Math.Max(4, Math.Min(300, v));
            if (eraseDlg != null) eraseDlg.SetBrush(brush);
            canvas.Invalidate();
        }

        PointF ToMask(Point s)
        {
            return new PointF((s.X - offX) / zoom * maskScale, (s.Y - offY) / zoom * maskScale);
        }

        void PaintMask(PointF a, PointF b)
        {
            if (maskBmp == null) return;
            float width = Math.Max(1f, brush / zoom * maskScale);
            using (Graphics g = Graphics.FromImage(maskBmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (eraseUnpaint) g.CompositingMode = CompositingMode.SourceCopy;
                Color c = eraseUnpaint ? Color.Transparent : Color.FromArgb(255, 255, 40, 60);
                using (Pen p = new Pen(c, width))
                using (SolidBrush br = new SolidBrush(c))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                    if (Math.Abs(a.X - b.X) < 0.01f && Math.Abs(a.Y - b.Y) < 0.01f)
                        g.FillEllipse(br, a.X - width / 2, a.Y - width / 2, width, width);
                    else g.DrawLine(p, a, b);
                }
            }
        }

        void DoQuickErase()
        {
            if (!eraseMode || aiRunning || img == null || maskBmp == null) return;
            if (EraseEngine.MaskBounds(maskBmp).IsEmpty)
            {
                MessageBox.Show(this, "Coret dulu area yang mau diubah (seret mouse).", AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string act = brushAction;
            int md = eraseDlg != null ? eraseDlg.Mode : 0, st = eraseDlg != null ? eraseDlg.Strength : 50;
            aiRunning = true;
            if (eraseDlg != null) eraseDlg.SetBusy(true, "Memproses...");
            lblHint.Text = "Memproses...  ";
            canvas.Cursor = Cursors.WaitCursor;
            canvas.Invalidate();
            Bitmap src = ImageUtil.Clone32(img);
            Bitmap mk = new Bitmap(maskBmp);
            Thread th = new Thread(delegate()
            {
                Bitmap result = null;
                string err = null;
                try { result = act == "erase" ? EraseEngine.QuickErase(src, mk) : BrushFx.Apply(src, mk, act, md, st); }
                catch (Exception ex) { err = ex.Message; }
                finally { src.Dispose(); mk.Dispose(); }
                try { BeginInvoke(new MethodInvoker(delegate { EraseDone(result, err); })); }
                catch { if (result != null) result.Dispose(); }
            });
            th.IsBackground = true;
            th.Start();
        }

        void EraseDone(Bitmap result, string err)
        {
            aiRunning = false;
            if (IsDisposed || closing) { if (result != null) result.Dispose(); return; }
            canvas.Cursor = eraseMode ? Cursors.Cross : Cursors.Default;
            if (eraseDlg != null) eraseDlg.SetBusy(false, err == null ? "Selesai. Coret lagi bila masih tersisa. Ctrl+Z = undo." : "Gagal - lihat pesan.");
            lblHint.Text = eraseMode ? "Coret objek yang mau dihapus  -  Enter = hapus, Esc = selesai  " : "";
            if (err != null)
            {
                MessageBox.Show(this, err, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                canvas.Invalidate();
                if (eraseDlg == null) EndErase();
                return;
            }
            Bitmap r = result;
            Apply(delegate(Bitmap b) { return r; });
            if (eraseMode && eraseDlg != null) NewMask(); else EndErase();
            canvas.Invalidate();
        }

        // ================== Teks ==================
        void StartText()
        {
            if (img == null || ToolBusy) return;
            StopSlide();
            if (full) ToggleFull();
            CancelCrop();
            textPlace = true;
            canvas.Cursor = Cursors.IBeam;
            lblHint.Text = "Klik di foto untuk menaruh teks  -  Esc = batal  ";
            canvas.Focus();
        }

        void BeginText(PointF ip)
        {
            pendingText = new TextSpec();
            string lastFont = Db.GetSetting("TextFont", "Segoe UI");
            pendingText.FontName = lastFont;
            pendingText.Size = Math.Max(14, Math.Min(img.Width, img.Height) / 14);
            int lastColor;
            if (int.TryParse(Db.GetSetting("TextColor", ""), out lastColor)) pendingText.Color = Color.FromArgb(lastColor);
            pendingText.Pos = new PointF(ip.X, ip.Y - pendingText.Size * 0.5f);
            textDlg = new TextDialog(pendingText);
            textDlg.Changed = delegate { canvas.Invalidate(); };
            textDlg.FormClosed += OnTextDialogClosed;
            textDlg.StartPosition = FormStartPosition.Manual;
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            textDlg.Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - textDlg.Width - 20, Right - textDlg.Width - 30)), Math.Max(wa.Top, Top + 100));
            lblHint.Text = "Seret teks untuk memindahkan  -  Enter = terapkan, Esc = batal  ";
            textDlg.Show(this);
            canvas.Invalidate();
        }

        void CancelText()
        {
            if (textDlg != null) { textDlg.Applied = false; textDlg.Close(); return; }
            textPlace = false; pendingText = null;
            canvas.Cursor = Cursors.Default;
            lblHint.Text = "";
            canvas.Invalidate();
        }

        void OnTextDialogClosed(object sender, FormClosedEventArgs e)
        {
            bool ok = textDlg != null && textDlg.Applied;
            TextSpec t = pendingText;
            textDlg = null; pendingText = null; textPlace = false; textDrag = false;
            if (closing || IsDisposed) return;
            canvas.Cursor = Cursors.Default;
            lblHint.Text = "";
            if (ok && t != null && t.Text.Trim().Length > 0)
            {
                Db.SetSetting("TextFont", t.FontName);
                Db.SetSetting("TextColor", t.Color.ToArgb().ToString());
                Apply(delegate(Bitmap b)
                {
                    Bitmap c = ImageUtil.Clone32(b);
                    using (Graphics g = Graphics.FromImage(c))
                    {
                        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                        TextRender.Draw(g, t);
                    }
                    return c;
                });
            }
            canvas.Invalidate();
            Activate();
            canvas.Focus();
        }

        void StartCrop()
        {
            if (ToolBusy || img == null) return;
            StopSlide();
            if (HasSel) { ApplyCrop(); return; }
            if (full) ToggleFull();
            lblHint.Text = "Seret di foto untuk memilih area, lalu klik Crop / Enter  (panah Crop = pilih rasio)  ";
            canvas.Cursor = Cursors.Cross;
        }

        void CancelCrop()
        {
            sel = RectangleF.Empty; selDrag = 0;
            if (lblHint != null && lblHint.Text.StartsWith("Area ")) lblHint.Text = "";
            if (canvas != null) canvas.Invalidate();
        }

        void ApplyCrop()
        {
            if (!HasSel || img == null) return;
            Rectangle r = Rectangle.Round(sel);
            r.Intersect(new Rectangle(0, 0, img.Width, img.Height));
            CancelCrop();
            if (lblHint != null) lblHint.Text = "";
            if (r.Width < 2 || r.Height < 2) return;
            Apply(delegate(Bitmap b) { return ImageUtil.Crop(b, r); });
        }

        void DoResize()
        {
            if (img == null) return;
            using (ResizeDialog d = new ResizeDialog(img.Width, img.Height))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                int w = d.NewWidth, h = d.NewHeight;
                if (w == img.Width && h == img.Height) return;
                Apply(delegate(Bitmap b) { return ImageUtil.Resize(b, w, h); });
            }
        }

        void DoAdjust()
        {
            if (img == null) return;
            using (AdjustDialog d = new AdjustDialog(img))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                int br = d.Brightness, ct = d.Contrast, st = d.Saturation;
                if (br == 0 && ct == 0 && st == 0) return;
                Apply(delegate(Bitmap b) { return ImageUtil.Adjust(b, br, ct, st); });
            }
        }

        bool Save()
        {
            if (img == null) return false;
            if (!dirty)
            {
                if (CloseAfterSave && !closing) { SavedAndClose("Sudah tersimpan", path); return true; }
                SaveToast.ShowFor(this, "Sudah tersimpan (tidak ada perubahan)", path);
                return true;
            }
            if (!ImageUtil.CanSave(path)) return SaveAs();
            try
            {
                Cursor = Cursors.WaitCursor;
                ImageUtil.Save(img, path, jpegQuality, path);
                dirty = false;
                ClearUndo();
                if (!ChangedFiles.Contains(path)) ChangedFiles.Add(path);
                film.Forget(path);
                UpdateTitle();
                canvas.Invalidate();
                if (CloseAfterSave && !closing) { SavedAndClose("Tersimpan", path); return true; }
                SaveToast.ShowFor(this, "Tersimpan", path);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Gagal menyimpan: " + ex.Message + "\r\nCoba 'Simpan Sebagai' ke folder lain.", AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally { Cursor = Cursors.Default; }
        }

        // simpan selesai -> notifikasi di pojok layar, lalu jendela editor ditutup
        void SavedAndClose(string title, string file)
        {
            SaveToast.ShowOnScreen(this, title + " - editor ditutup", file);
            BeginInvoke((MethodInvoker)delegate { if (!IsDisposed) Close(); });
        }

        bool SaveAs()
        {
            if (img == null) return false;
            StopSlide();
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = ImageUtil.SaveFilter;
                string ext = ImageUtil.NormalizeSaveExt(path);
                int fi = Array.IndexOf(ImageUtil.SaveExts, ext);
                d.FilterIndex = fi >= 0 ? fi + 1 : 1;
                d.InitialDirectory = Path.GetDirectoryName(path);
                d.FileName = Path.GetFileNameWithoutExtension(path) + "_edit";
                d.OverwritePrompt = true;
                d.AddExtension = true;
                if (d.ShowDialog(this) != DialogResult.OK) return false;
                string target = d.FileName;
                if (!ImageUtil.CanSave(target)) target = target + ImageUtil.SaveExts[Math.Max(0, d.FilterIndex - 1)];
                try
                {
                    Cursor = Cursors.WaitCursor;
                    ImageUtil.Save(img, target, jpegQuality, path);
                    Db.CopyMeta(path, target);
                    if (!ChangedFiles.Contains(target)) ChangedFiles.Add(target);
                    if (string.Equals(target, path, StringComparison.OrdinalIgnoreCase)) { dirty = false; ClearUndo(); }
                    UpdateTitle();
                    if (CloseAfterSave && !dirty && !closing) { SavedAndClose("Tersimpan sebagai file baru", target); return true; }
                    SaveToast.ShowFor(this, "Tersimpan sebagai file baru", target);
                    return true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Gagal menyimpan: " + ex.Message, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
                finally { Cursor = Cursors.Default; }
            }
        }

        void DeleteCurrent()
        {
            if (path == null || !File.Exists(path)) return;
            StopSlide();
            if (MessageBox.Show(this, "Hapus " + Path.GetFileName(path) + " ke Recycle Bin?", AppInfo.Title,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                if (img != null) { img.Dispose(); img = null; }
                FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                Db.Remove(path);
                DeletedFiles.Add(path);
                dirty = false;
                files.RemoveAt(index);
                film.Forget(path);
                if (files.Count == 0) { LastPath = null; Close(); return; }
                if (index >= files.Count) index = files.Count - 1;
                LoadCurrent();
            }
            catch (OperationCanceledException) { LoadCurrent(); }
            catch (Exception ex) { MessageBox.Show(this, "Gagal menghapus: " + ex.Message, AppInfo.Title); LoadCurrent(); }
        }

        void SetRating(int r)
        {
            if (path == null) return;
            Db.SetRating(path, r);
            MetaChanged = true;
            canvas.Invalidate();
        }

        // ================== Slideshow & layar penuh ==================
        void StartSlide()
        {
            if (files.Count < 2) return;
            if (!full) ToggleFull();
            slide.Start();
            btnSlide.Image = Icons.Get("pause", 22);
            canvas.Invalidate();
        }

        void StopSlide()
        {
            if (slide == null || !slide.Enabled) return;
            slide.Stop();
            btnSlide.Image = Icons.Get("play", 22);
            canvas.Invalidate();
        }

        void ToggleFull()
        {
            if (!full)
            {
                prevState = WindowState;
                if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
                prevBounds = Bounds;
                bar.Visible = false;
                menu.Visible = false;
                editPanel.Visible = false;
                film.Visible = false;
                infoBar.Visible = false;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = Screen.FromControl(this).Bounds;
                full = true;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                Bounds = prevBounds;
                WindowState = prevState;
                bar.Visible = true;
                menu.Visible = true;
                editPanel.Visible = Db.GetSetting("EditPanel", "1") == "1";
                infoBar.Visible = true;
                film.Visible = Db.GetSetting("ViewerFilm", "1") == "1";
                if (film.Visible) film.SetCurrent(index);
                full = false;
            }
            canvas.Focus();
        }

        // ================== Panel Edit Mode & alat generik ==================
        void ToggleEditPanel()
        {
            if (full) ToggleFull();
            editPanel.Visible = !editPanel.Visible;
            Db.SetSetting("EditPanel", editPanel.Visible ? "1" : "0");
        }

        void RunTool(EditTool t)
        {
            if (img == null) return;
            if (t.Action != null)
            {
                switch (t.Action)
                {
                    case "sel-area": CancelCrop(); lblHint.Text = "Seret di foto untuk memilih area. Alat edit bisa diterapkan hanya di area itu.  "; canvas.Focus(); return;
                    case "sel-all": SelectAllArea(); return;
                    case "sel-none": CancelCrop(); return;
                    case "redeye": StartBrush("redeye"); return;
                    case "erase": StartBrush("erase"); return;
                    case "dodge": StartBrush("dodge"); return;
                    case "restore": DoRestore(); return;
                    case "glass": DoGlass(); return;
                    case "text": StartText(); return;
                    case "studio": DoStudio(); return;
                    case "collage": DoCollage(); return;
                    case "draw": StartDraw(); return;
                    case "rot-l": if (!ToolBusy) Rotate(RotateFlipType.Rotate270FlipNone); return;
                    case "rot-r": if (!ToolBusy) Rotate(RotateFlipType.Rotate90FlipNone); return;
                    case "crop": StartCrop(); return;
                    case "resize": if (!ToolBusy) DoResize(); return;
                }
                return;
            }
            if (ToolBusy) return;
            StopSlide();
            if (full) ToggleFull();
            TVals vals; bool only;
            RectangleF area = HasSel ? sel : RectangleF.Empty;
            using (ToolDialog d = new ToolDialog(img, t, area))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                vals = d.Values; only = d.OnlySel;
            }
            EditTool tool = t;
            RunBackground(t.Name + "...  mohon tunggu", delegate(Bitmap b)
            {
                Bitmap r = tool.Op(b, vals, 1f);
                if (only)
                {
                    Bitmap bl = EditTools.SelBlend(b, r, area);
                    r.Dispose();
                    return bl;
                }
                return r;
            });
        }

        void SelectAllArea()
        {
            if (img == null || ToolBusy) return;
            sel = new RectangleF(0, 0, img.Width, img.Height);
            UpdateSelHint();
            canvas.Invalidate();
        }

        // ================== Studio Kreatif & Kolase (ala CapCut) ==================
        void DoStudio()
        {
            if (img == null || ToolBusy) return;
            StopSlide();
            if (full) ToggleFull();
            CancelCrop();
            Bitmap res = null;
            bool tr = false;
            try
            {
                using (StudioForm f = new StudioForm(img))
                {
                    if (f.ShowDialog(this) != DialogResult.OK || f.Result == null) return;
                    res = f.Result; tr = f.Transparent;
                }
            }
            catch (OutOfMemoryException) { MessageBox.Show(this, "Memori tidak cukup untuk membuka Studio Kreatif pada foto sebesar ini. Perkecil foto dulu (Ubah Ukuran).", AppInfo.Title); return; }
            Bitmap r2 = res;
            Apply(delegate(Bitmap b) { return r2; });
            if (tr)
            {
                hasAlpha = true;
                canvas.Invalidate();
                lblHint.Text = "Latar transparan: simpan sebagai PNG (Ctrl+Shift+S) agar transparannya tidak hilang  ";
            }
            canvas.Focus();
        }

        void DoCollage()
        {
            if (ToolBusy) return;
            StopSlide();
            List<string> list = new List<string>();
            if (path != null && File.Exists(path)) list.Add(path);
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = ImageUtil.OpenFilter;
                d.Multiselect = true;
                d.Title = "Pilih foto untuk kolase (total 2-9 foto, Ctrl+klik untuk memilih banyak)";
                if (path != null) d.InitialDirectory = Path.GetDirectoryName(path);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                foreach (string fp in d.FileNames)
                {
                    bool dup = false;
                    foreach (string x in list) if (string.Equals(x, fp, StringComparison.OrdinalIgnoreCase)) dup = true;
                    if (!dup && ImageUtil.IsImage(fp)) list.Add(fp);
                }
            }
            if (list.Count < 2) { MessageBox.Show(this, "Pilih minimal 2 foto untuk kolase.", AppInfo.Title); return; }
            if (list.Count > 9) { list.RemoveRange(9, list.Count - 9); MessageBox.Show(this, "Maksimal 9 foto. Dipakai 9 foto pertama.", AppInfo.Title); }
            string result = null;
            using (CollageForm c = new CollageForm(list))
                if (c.ShowDialog(this) == DialogResult.OK) result = c.ResultPath;
            if (result == null) return;
            if (!ChangedFiles.Contains(result)) ChangedFiles.Add(result);
            List<string> one = new List<string>();
            one.Add(result);
            ViewerForm v = new ViewerForm(one, 0, false);
            v.StartToastFile = result;
            v.StartToastTitle = "Kolase tersimpan";
            v.Show();
        }

        // ================== Alat gambar ==================
        void StartDraw()
        {
            if (img == null || ToolBusy) return;
            StopSlide();
            if (full) ToggleFull();
            CancelCrop();
            drawMode = true;
            shapes.Clear();
            drawDlg = new DrawDialog();
            drawDlg.DoUndo = UndoShape;
            drawDlg.FormClosed += delegate { EndDraw(); };
            drawDlg.StartPosition = FormStartPosition.Manual;
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            drawDlg.Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - drawDlg.Width - 20, Right - drawDlg.Width - 260)), Math.Max(wa.Top, Top + 110));
            lblHint.Text = "Seret di foto untuk menggambar  -  Enter = terapkan, Esc = batal  ";
            canvas.Cursor = Cursors.Cross;
            drawDlg.Show(this);
            canvas.Focus();
        }

        void UndoShape()
        {
            if (shapes.Count > 0) { shapes.RemoveAt(shapes.Count - 1); canvas.Invalidate(); }
        }

        void EndDraw()
        {
            bool ok = drawDlg != null && drawDlg.Applied;
            drawDlg = null;
            drawMode = false; curShape = null;
            List<DrawShape> list = new List<DrawShape>(shapes);
            shapes.Clear();
            if (closing || IsDisposed) return;
            lblHint.Text = "";
            if (ok && list.Count > 0)
            {
                Apply(delegate(Bitmap b)
                {
                    Bitmap c = ImageUtil.Clone32(b);
                    using (Graphics g = Graphics.FromImage(c)) DrawRender.Draw(g, list);
                    return c;
                });
            }
            canvas.Invalidate();
            Activate();
            canvas.Focus();
        }

        // ================== Overlay: histogram, kaca pembesar, navigator, eksposur ==================
        void OverlaysDirty()
        {
            hR = null;
            if (navThumb != null) { navThumb.Dispose(); navThumb = null; }
            if (clipBmp != null) { clipBmp.Dispose(); clipBmp = null; }
        }

        Bitmap Small(int max)
        {
            double s = Math.Min(1.0, (double)max / Math.Max(img.Width, img.Height));
            return ImageUtil.Resize(img, Math.Max(1, (int)(img.Width * s)), Math.Max(1, (int)(img.Height * s)));
        }

        void DrawHistogram(Graphics g)
        {
            if (img == null) return;
            if (hR == null)
            {
                hR = new int[256]; hG = new int[256]; hB = new int[256]; hL = new int[256];
                using (Bitmap sm = Small(320))
                {
                    byte[] px = PhotoRestore.Read(sm);
                    for (int i = 0; i < px.Length; i += 4)
                    {
                        hB[px[i]]++; hG[px[i + 1]]++; hR[px[i + 2]]++;
                        hL[PhotoRestore.Clip(0.299f * px[i + 2] + 0.587f * px[i + 1] + 0.114f * px[i])]++;
                    }
                }
            }
            Rectangle r = new Rectangle(canvas.ClientSize.Width - 286, 10, 276, 132);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(190, 15, 16, 19))) g.FillRectangle(bg, r);
            int max = 1;
            for (int i = 2; i < 254; i++) max = Math.Max(max, Math.Max(hL[i], Math.Max(hR[i], Math.Max(hG[i], hB[i]))));
            Rectangle a = new Rectangle(r.X + 10, r.Y + 22, 256, 100);
            SmoothingMode sm0 = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            PointF[] lp = new PointF[258];
            lp[0] = new PointF(a.Left, a.Bottom);
            for (int i = 0; i < 256; i++) lp[i + 1] = new PointF(a.Left + i, a.Bottom - Math.Min(a.Height, hL[i] * (float)a.Height / max));
            lp[257] = new PointF(a.Left + 255, a.Bottom);
            using (SolidBrush lb = new SolidBrush(Color.FromArgb(110, 200, 200, 200))) g.FillPolygon(lb, lp);
            int[][] ch = { hR, hG, hB };
            Color[] cols = { Color.FromArgb(200, 255, 70, 70), Color.FromArgb(200, 70, 220, 90), Color.FromArgb(200, 80, 140, 255) };
            for (int c = 0; c < 3; c++)
            {
                PointF[] pts = new PointF[256];
                for (int i = 0; i < 256; i++) pts[i] = new PointF(a.Left + i, a.Bottom - Math.Min(a.Height, ch[c][i] * (float)a.Height / max));
                using (Pen p = new Pen(cols[c], 1)) g.DrawLines(p, pts);
            }
            g.SmoothingMode = sm0;
            TextRenderer.DrawText(g, "Histogram", Font, new Point(r.X + 8, r.Y + 3), Color.Silver);
        }

        Rectangle NavRect()
        {
            if (!showNav || img == null || full) return Rectangle.Empty;
            if (img.Width * zoom <= canvas.ClientSize.Width && img.Height * zoom <= canvas.ClientSize.Height) return Rectangle.Empty;
            double s = Math.Min(180.0 / img.Width, 130.0 / img.Height);
            int nw = Math.Max(10, (int)(img.Width * s)), nh = Math.Max(10, (int)(img.Height * s));
            return new Rectangle(canvas.ClientSize.Width - nw - 14, canvas.ClientSize.Height - nh - 14, nw, nh);
        }

        void NavJump(Point p)
        {
            Rectangle nr = NavRect();
            if (nr.IsEmpty || img == null) { navDrag = false; return; }
            float ix = (p.X - nr.X) / (float)nr.Width * img.Width, iy = (p.Y - nr.Y) / (float)nr.Height * img.Height;
            offX = canvas.ClientSize.Width / 2f - ix * zoom;
            offY = canvas.ClientSize.Height / 2f - iy * zoom;
            fit = false;
            Clamp();
            canvas.Invalidate();
        }

        void DrawNavigator(Graphics g)
        {
            Rectangle nr = NavRect();
            if (nr.IsEmpty) return;
            if (navThumb == null) navThumb = Small(200);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(200, 15, 16, 19))) g.FillRectangle(bg, nr.X - 4, nr.Y - 4, nr.Width + 8, nr.Height + 8);
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.DrawImage(navThumb, nr);
            float sx = (float)nr.Width / img.Width, sy = (float)nr.Height / img.Height;
            RectangleF vis = new RectangleF(nr.X + (-offX / zoom) * sx, nr.Y + (-offY / zoom) * sy,
                canvas.ClientSize.Width / zoom * sx, canvas.ClientSize.Height / zoom * sy);
            vis.Intersect(nr);
            using (Pen p = new Pen(Color.FromArgb(255, 80, 80), 2)) g.DrawRectangle(p, vis.X, vis.Y, vis.Width, vis.Height);
        }

        void DrawLoupe(Graphics g)
        {
            if (img == null || mousePos.X < 0 || ToolBusy && !eraseMode) return;
            PointF ip = ScreenToImg(mousePos);
            if (ip.X < 0 || ip.Y < 0 || ip.X > img.Width || ip.Y > img.Height) return;
            int R = 90;
            float mz = Math.Min(8f, Math.Max(2f, zoom * 3f));
            RectangleF src = new RectangleF(ip.X - R / mz, ip.Y - R / mz, 2 * R / mz, 2 * R / mz);
            Rectangle dst = new Rectangle(mousePos.X - R, mousePos.Y - R, 2 * R, 2 * R);
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(dst);
                Region old = g.Clip;
                g.SetClip(gp);
                g.Clear(Color.Black);
                g.InterpolationMode = mz >= 3 ? InterpolationMode.NearestNeighbor : InterpolationMode.Bilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(img, dst, src, GraphicsUnit.Pixel);
                g.Clip = old;
            }
            SmoothingMode sm0 = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Color.White, 2)) g.DrawEllipse(p, dst);
            g.SmoothingMode = sm0;
            TextRenderer.DrawText(g, "x" + Math.Round(mz / zoom, 1), Font, new Point(dst.Right - 30, dst.Bottom - 6), Color.White);
        }

        void DrawClip(Graphics g, float w, float h)
        {
            if (img == null) return;
            if (clipBmp == null)
            {
                using (Bitmap sm = Small(1400))
                {
                    byte[] px = PhotoRestore.Read(sm);
                    for (int i = 0; i < px.Length; i += 4)
                    {
                        int mx = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2]));
                        if (mx >= 252) { px[i] = 0; px[i + 1] = 0; px[i + 2] = 255; px[i + 3] = 170; }
                        else if (mx <= 3) { px[i] = 255; px[i + 1] = 90; px[i + 2] = 0; px[i + 3] = 170; }
                        else px[i + 3] = 0;
                    }
                    clipBmp = PhotoRestore.Write(px, sm.Width, sm.Height);
                }
            }
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(clipBmp, new RectangleF(offX, offY, w, h));
        }

        // ================== Menu bar ==================
        ToolStripMenuItem Mn(string text, string keys, EventHandler click)
        {
            ToolStripMenuItem m = new ToolStripMenuItem(text);
            if (keys != null) m.ShortcutKeyDisplayString = keys;
            if (click != null) m.Click += click;
            return m;
        }

        void BuildMenu()
        {
            menu = new MenuStrip();
            ToolStripMenuItem f = new ToolStripMenuItem("&File");
            f.DropDownItems.Add(Mn("Buka...", "Ctrl+O", delegate { OpenFile(); }));
            f.DropDownItems.Add(Mn("Tutup", "Ctrl+W", delegate { Close(); }));
            f.DropDownItems.Add(new ToolStripSeparator());
            f.DropDownItems.Add(Mn("Simpan", "Ctrl+S", delegate { Save(); }));
            f.DropDownItems.Add(Mn("Simpan Sebagai...", "Ctrl+Shift+S", delegate { SaveAs(); }));
            f.DropDownItems.Add(Mn("Ekspor (simpan salinan)...", null, delegate { SaveAs(); }));
            f.DropDownItems.Add(new ToolStripSeparator());
            f.DropDownItems.Add(Mn("Print Foto...", "Ctrl+P", delegate { DoPrint(); }));
            f.DropDownItems.Add(Mn("Print Semua Foto...", "Ctrl+Shift+P", delegate { PrintAll(); }));
            f.DropDownItems.Add(new ToolStripSeparator());
            f.DropDownItems.Add(Mn("Buka Folder Ini di Galeri", "Ctrl+G", delegate { OpenFolderInGallery(); }));
            f.DropDownItems.Add(Mn("Tampilkan di Explorer", null, delegate { if (path != null && path.IndexOf('"') < 0) try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\""); } catch { } }));
            f.DropDownItems.Add(Mn("Properti (EXIF)", "Alt+Enter", delegate { ShowExif(); }));
            f.DropDownItems.Add(new ToolStripSeparator());
            f.DropDownItems.Add(Mn("Keluar", "Ctrl+W", delegate { Close(); }));

            ToolStripMenuItem e = new ToolStripMenuItem("&Edit");
            e.DropDownItems.Add(Mn("Potong File", "Ctrl+X", delegate { ClipFile(true); }));
            e.DropDownItems.Add(Mn("Salin File", null, delegate { ClipFile(false); }));
            e.DropDownItems.Add(Mn("Salin Gambar", "Ctrl+C", delegate { CopyImage(); }));
            e.DropDownItems.Add(Mn("Tempel (gambar dari clipboard)", "Ctrl+V", delegate { PasteImage(); }));
            e.DropDownItems.Add(new ToolStripSeparator());
            e.DropDownItems.Add(Mn("Undo", "Ctrl+Z", delegate { if (!ToolBusy) Undo(); }));
            e.DropDownItems.Add(new ToolStripSeparator());
            e.DropDownItems.Add(Mn("Hapus", "Del", delegate { DeleteCurrent(); }));
            e.DropDownItems.Add(Mn("Ganti Nama...", "F2", delegate { RenameCurrent(); }));
            e.DropDownItems.Add(Mn("Salin ke Folder...", "Alt+C", delegate { CopyMoveTo(false); }));
            e.DropDownItems.Add(Mn("Pindah ke Folder...", "Alt+M", delegate { CopyMoveTo(true); }));
            e.DropDownItems.Add(Mn("Tag / Keterangan...", "Ctrl+Alt+D", delegate { EditTagsCurrent(); }));
            e.DropDownItems.Add(new ToolStripSeparator());
            e.DropDownItems.Add(Mn("Pilih Seluruh Area", "Ctrl+A", delegate { SelectAllArea(); }));
            e.DropDownItems.Add(Mn("Hapus Seleksi", "Ctrl+Q", delegate { CancelCrop(); }));
            e.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem rate = new ToolStripMenuItem("Rating");
            for (int r = 0; r <= 5; r++) { int rr = r; rate.DropDownItems.Add(Mn(r == 0 ? "Tanpa rating" : r + " bintang", "Ctrl+" + r, delegate { SetRating(rr); })); }
            e.DropDownItems.Add(rate);
            ToolStripMenuItem lab = new ToolStripMenuItem("Label Warna");
            foreach (string l in Db.Labels) { string ll = l; lab.DropDownItems.Add(Mn(l.Length == 0 ? "Tanpa label" : l, null, delegate { SetLabelCurrent(ll); })); }
            e.DropDownItems.Add(lab);

            ToolStripMenuItem v = new ToolStripMenuItem("&Lihat");
            ToolStripMenuItem vh = Mn("Histogram", "Ctrl+Shift+H", delegate { HandleKey(Keys.Control | Keys.Shift | Keys.H); });
            ToolStripMenuItem vl = Mn("Kaca Pembesar", "Ctrl+Shift+A", delegate { HandleKey(Keys.Control | Keys.Shift | Keys.A); });
            ToolStripMenuItem vn = Mn("Navigator", "Ctrl+Shift+N", delegate { HandleKey(Keys.Control | Keys.Shift | Keys.N); });
            ToolStripMenuItem vc = Mn("Peringatan Eksposur", "Ctrl+Shift+W", delegate { HandleKey(Keys.Control | Keys.Shift | Keys.W); });
            ToolStripMenuItem vp = Mn("Panel Edit Mode", "Ctrl+E", delegate { ToggleEditPanel(); });
            ToolStripMenuItem vf = Mn("Filmstrip", "B", delegate { ToggleFilm(); });
            v.DropDownItems.AddRange(new ToolStripItem[] { vh, vl, vn, vc, new ToolStripSeparator(), vp, vf });
            v.DropDownItems.Add(Mn("Properti (EXIF)", "Alt+Enter", delegate { ShowExif(); }));
            v.DropDownItems.Add(new ToolStripSeparator());
            v.DropDownItems.Add(Mn("Layar Penuh", "F11", delegate { ToggleFull(); }));
            ToolStripMenuItem z = new ToolStripMenuItem("Zoom");
            z.DropDownItems.Add(Mn("Perbesar", "+", delegate { ZoomCenter(1.25f); }));
            z.DropDownItems.Add(Mn("Perkecil", "-", delegate { ZoomCenter(0.8f); }));
            z.DropDownItems.Add(Mn("Pas Layar", "F", delegate { ZoomFit(); canvas.Invalidate(); }));
            z.DropDownItems.Add(Mn("Ukuran Asli (100%)", "1", delegate { ZoomActual(); }));
            v.DropDownItems.Add(z);
            ToolStripMenuItem nav = new ToolStripMenuItem("Navigasi");
            nav.DropDownItems.Add(Mn("Foto Pertama", "Home", delegate { GoTo(0); }));
            nav.DropDownItems.Add(Mn("Sebelumnya", "Kiri", delegate { Prev(); }));
            nav.DropDownItems.Add(Mn("Berikutnya", "Kanan", delegate { Next(false); }));
            nav.DropDownItems.Add(Mn("Foto Terakhir", "End", delegate { GoTo(files.Count - 1); }));
            v.DropDownItems.Add(nav);
            ToolStripMenuItem aa = new ToolStripMenuItem("Auto Advance (slideshow)");
            aa.DropDownItems.Add(Mn("Mulai / Berhenti", "Spasi", delegate { if (slide.Enabled) StopSlide(); else StartSlide(); }));
            foreach (int sec in new int[] { 2, 3, 5, 8, 10 })
            {
                int ss = sec;
                aa.DropDownItems.Add(Mn("Jeda " + sec + " detik", null, delegate { slide.Interval = ss * 1000; Db.SetSetting("SlideMs", (ss * 1000).ToString()); Db.SaveSettings(); }));
            }
            v.DropDownItems.Add(aa);
            v.DropDownItems.Add(new ToolStripSeparator());
            v.DropDownItems.Add(Mn("Muat Ulang", "F5", delegate { Reload(); }));
            v.DropDownOpening += delegate
            {
                vh.Checked = showHist; vl.Checked = showLoupe; vn.Checked = showNav; vc.Checked = showClip;
                vp.Checked = editPanel.Visible; vf.Checked = film.Visible;
            };

            ToolStripMenuItem t = new ToolStripMenuItem("&Alat");
            t.DropDownItems.Add(Mn("Slideshow", "Spasi", delegate { if (slide.Enabled) StopSlide(); else StartSlide(); }));
            t.DropDownItems.Add(new ToolStripSeparator());
            t.DropDownItems.Add(Mn("Studio Kreatif (ala CapCut)...", "K", delegate { DoStudio(); }));
            t.DropDownItems.Add(Mn("Kolase Foto...", null, delegate { DoCollage(); }));
            t.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem ext = new ToolStripMenuItem("Editor Eksternal");
            ext.DropDownItems.Add(Mn("Buka di Paint", null, delegate { OpenExternal(true); }));
            ext.DropDownItems.Add(Mn("Buka dengan program lain...", null, delegate { OpenExternal(false); }));
            t.DropDownItems.Add(ext);
            t.DropDownItems.Add(new ToolStripSeparator());
            t.DropDownItems.Add(Mn("Jadikan Wallpaper", null, delegate { SetWallpaperCurrent(); }));
            ToolStripMenuItem cap = new ToolStripMenuItem("Tangkap Layar");
            cap.DropDownItems.Add(Mn("Pilih Area...", null, delegate { CaptureNow(true); }));
            cap.DropDownItems.Add(Mn("Layar Penuh", null, delegate { CaptureNow(false); }));
            t.DropDownItems.Add(cap);
            t.DropDownItems.Add(new ToolStripSeparator());
            t.DropDownItems.Add(Mn("Asosiasi File (jadikan aplikasi foto default)...", null, delegate { try { ShellUtil.SetDefault(this, false); } catch (Exception ex) { MessageBox.Show(this, ex.Message, AppInfo.Title); } }));
            ToolStripMenuItem prt = Mn("Print Screen langsung ke GaleriPro", null, delegate
            {
                if (TrayManager.Enabled) TrayManager.Disable(true); else TrayManager.Enable();
            });
            t.DropDownItems.Add(prt);
            t.DropDownItems.Add(Mn("Pengaturan Screenshot...", null, delegate { using (ShotSettingsDialog d = new ShotSettingsDialog()) d.ShowDialog(this); }));
            ToolStripMenuItem q = new ToolStripMenuItem("Kualitas JPEG");
            foreach (int qv in new int[] { 70, 80, 90, 92, 95, 100 })
            {
                int qq = qv;
                q.DropDownItems.Add(Mn(qv + "%", null, delegate { jpegQuality = qq; Db.SetSetting("JpegQ", qq.ToString()); Db.SaveSettings(); }));
            }
            t.DropDownItems.Add(q);
            t.DropDownOpening += delegate
            {
                prt.Checked = TrayManager.Enabled;
                foreach (ToolStripItem it in q.DropDownItems) { ToolStripMenuItem mi = it as ToolStripMenuItem; if (mi != null) mi.Checked = mi.Text == jpegQuality + "%"; }
            };

            ToolStripMenuItem h = new ToolStripMenuItem("&Bantuan");
            h.DropDownItems.Add(Mn("Pintasan Keyboard", "F1", delegate { ShowHelp(); }));
            h.DropDownItems.Add(Mn("Tentang && Changelog", null, delegate { using (AboutDialog d = new AboutDialog()) d.ShowDialog(this); }));

            menu.Items.AddRange(new ToolStripItem[] { f, e, v, t, h });
            Theme.Apply(menu);
        }

        // ================== Aksi file ==================
        void OpenFile()
        {
            if (ToolBusy || !ConfirmDiscard()) return;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = ImageUtil.OpenFilter;
                if (path != null) d.InitialDirectory = Path.GetDirectoryName(path);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                ShowList(d.FileName);
            }
        }

        // daftar gambar satu folder (urut nama seperti Explorer), idx = posisi file yang diklik
        public static List<string> FolderImages(string file, out int idx)
        {
            List<string> list = new List<string>();
            try
            {
                // v1.2.4: hanya daftar NAMA file (untuk tombol berikut/sebelumnya); isi gambar tidak dibaca.
                // Atribut ikut dari satu kali baca folder, tanpa membuka tiap file.
                foreach (FileInfo fi in new DirectoryInfo(Path.GetDirectoryName(file)).GetFiles())
                    if (ImageUtil.IsImage(fi.Name) && (fi.Attributes & FileAttributes.Hidden) == 0) list.Add(fi.FullName);
            }
            catch { }
            list.Sort(delegate(string a, string b) { return ImageUtil.NaturalCompare(Path.GetFileName(a), Path.GetFileName(b)); });
            string f = file;
            idx = list.FindIndex(delegate(string x) { return string.Equals(x, f, StringComparison.OrdinalIgnoreCase); });
            if (idx < 0) { list.Insert(0, file); idx = 0; }
            return list;
        }

        void ShowList(string file)
        {
            int idx;
            List<string> list = FolderImages(file, out idx);
            dirty = false;
            files.Clear(); files.AddRange(list);
            index = idx;
            LoadCurrent();
        }

        // v1.2.3: gambar baru dari Explorer dibuka di jendela ini (tidak membuka jendela baru).
        // false = jendela sedang sibuk / user memilih Batal, buka di jendela lain.
        public bool ShowFile(string file)
        {
            if (IsDisposed || ToolBusy || aiRunning || bgBusy) return false;
            if (!ConfirmDiscard()) return false;
            StopSlide();
            ShowList(file);
            return true;
        }

        void OpenFolderInGallery()
        {
            try
            {
                string dir = path != null ? Path.GetDirectoryName(path) : null;
                if (dir != null && Directory.Exists(dir)) System.Diagnostics.Process.Start(Application.ExecutablePath, "\"" + dir + "\"");
                else System.Diagnostics.Process.Start(Application.ExecutablePath);
            }
            catch { }
        }

        void PrintAll()
        {
            if (files.Count == 0 || ToolBusy) return;
            StopSlide();
            using (PrintForm pf = new PrintForm(new List<string>(files), null)) pf.ShowDialog(this);
        }

        void ClipFile(bool cut)
        {
            if (path == null || !File.Exists(path)) return;
            if (dirty && !ConfirmDiscard()) return;
            try
            {
                DataObject d = new DataObject();
                System.Collections.Specialized.StringCollection sc = new System.Collections.Specialized.StringCollection();
                sc.Add(path);
                d.SetFileDropList(sc);
                d.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(cut ? 2 : 5)));
                Clipboard.SetDataObject(d, true);
                lblHint.Text = (cut ? "File dipotong" : "File disalin") + " - tempel (Ctrl+V) di Explorer  ";
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal: " + ex.Message, AppInfo.Title); }
        }

        void CopyImage()
        {
            if (img == null) return;
            try
            {
                using (Bitmap b = new Bitmap(img.Width, img.Height, PixelFormat.Format24bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.White); g.DrawImage(img, 0, 0, img.Width, img.Height); }
                    Clipboard.SetImage(b);
                }
                lblHint.Text = "Gambar disalin ke clipboard  ";
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal menyalin: " + ex.Message, AppInfo.Title); }
        }

        void PasteImage()
        {
            try
            {
                if (!Clipboard.ContainsImage()) { MessageBox.Show(this, "Clipboard tidak berisi gambar.", AppInfo.Title); return; }
                Image ci = Clipboard.GetImage();
                if (ci == null) return;
                Bitmap b = new Bitmap(ci);
                ci.Dispose();
                ScreenCapture.SaveAndOpen(b, "Gambar dari clipboard");
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal menempel: " + ex.Message, AppInfo.Title); }
        }

        void RenameCurrent()
        {
            if (path == null || ToolBusy) return;
            if (dirty && !ConfirmDiscard()) return;
            string v = InputDialog.Ask(this, "Ganti Nama", "Nama file baru:", Path.GetFileNameWithoutExtension(path));
            if (v == null) return;
            string name = v.Trim();
            if (!ImageUtil.IsImage(name)) name += Path.GetExtension(path);
            if (!ImageUtil.ValidFileName(name)) { MessageBox.Show(this, "Nama file tidak valid.", AppInfo.Title); return; }
            string dst = Path.Combine(Path.GetDirectoryName(path), name);
            if (string.Equals(dst, path, StringComparison.Ordinal)) return;
            if (File.Exists(dst) && !string.Equals(dst, path, StringComparison.OrdinalIgnoreCase)) { MessageBox.Show(this, "File dengan nama itu sudah ada.", AppInfo.Title); return; }
            try
            {
                File.Move(path, dst);
                Db.Move(path, dst);
                film.Forget(path);
                DeletedFiles.Add(path);
                ChangedFiles.Add(dst);
                files[index] = dst;
                path = dst; LastPath = dst;
                UpdateTitle();
                film.Invalidate();
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal ganti nama: " + ex.Message, AppInfo.Title); }
        }

        void CopyMoveTo(bool move)
        {
            if (path == null || ToolBusy) return;
            if (dirty && !ConfirmDiscard()) return;
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = (move ? "Pindahkan " : "Salin ") + Path.GetFileName(path) + " ke folder:";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string dst = ImageUtil.UniquePath(Path.Combine(d.SelectedPath, Path.GetFileName(path)));
                    if (move)
                    {
                        File.Move(path, dst);
                        Db.Move(path, dst);
                        DeletedFiles.Add(path);
                        film.Forget(path);
                        files.RemoveAt(index);
                        if (files.Count == 0) { LastPath = null; Close(); return; }
                        if (index >= files.Count) index = files.Count - 1;
                        LoadCurrent();
                    }
                    else
                    {
                        File.Copy(path, dst);
                        Db.CopyMeta(path, dst);
                        lblHint.Text = "Disalin ke " + dst + "  ";
                    }
                }
                catch (Exception ex) { MessageBox.Show(this, "Gagal: " + ex.Message, AppInfo.Title); }
            }
        }

        void EditTagsCurrent()
        {
            if (path == null) return;
            MetaInfo m = Db.Get(path);
            string v = InputDialog.Ask(this, "Tag / Keterangan", "Tag untuk foto ini (pisahkan dengan koma):", m != null ? m.Tags : "");
            if (v == null) return;
            Db.SetTags(path, v);
            MetaChanged = true;
            infoBar.Invalidate();
        }

        void SetLabelCurrent(string l)
        {
            if (path == null) return;
            Db.SetLabel(path, l);
            MetaChanged = true;
            infoBar.Invalidate(); film.Invalidate();
        }

        void Reload()
        {
            if (path == null || ToolBusy) return;
            if (dirty && MessageBox.Show(this, "Buang perubahan dan muat ulang dari file?", AppInfo.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            dirty = false;
            LoadCurrent();
        }

        void OpenExternal(bool paint)
        {
            if (path == null) return;
            if (dirty && !ConfirmDiscard()) return;
            if (path.IndexOf('"') >= 0) return;
            try
            {
                if (paint) System.Diagnostics.Process.Start("mspaint.exe", "\"" + path + "\"");
                else System.Diagnostics.Process.Start("rundll32.exe", "shell32.dll,OpenAs_RunDLL " + path);
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal membuka: " + ex.Message, AppInfo.Title); }
        }

        void SetWallpaperCurrent()
        {
            if (img == null) return;
            try
            {
                string wp = Path.Combine(Db.Dir, "wallpaper.bmp");
                ImageUtil.Save(img, wp, 95, null);
                if (ShellUtil.SetWallpaper(wp)) lblHint.Text = "Wallpaper diganti  ";
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal: " + ex.Message, AppInfo.Title); }
        }

        void CaptureNow(bool area)
        {
            FormWindowState st = WindowState;
            WindowState = FormWindowState.Minimized;
            Application.DoEvents();
            Thread.Sleep(350);
            try
            {
                Bitmap b = area ? ScreenCapture.SelectArea() : ScreenCapture.FullScreen();
                WindowState = st;
                if (b != null) ScreenCapture.PlayShutter();
                if (b != null) ScreenCapture.SaveAndOpen(b, area ? "Screenshot area" : "Screenshot layar");
            }
            catch (Exception ex) { WindowState = st; MessageBox.Show(this, "Gagal: " + ex.Message, AppInfo.Title); }
        }

        void ShowHelp()
        {
            MessageBox.Show(this,
                "NAVIGASI: Kiri/Kanan, PgUp/PgDn, roda mouse, Home/End, klik panah di tepi\r\n" +
                "ZOOM: Ctrl+roda, + / -, F = pas layar, 1 = 100%; geser: klik kanan + seret / navigator\r\n" +
                "LIHAT: F11/Enter = layar penuh, B = filmstrip, Ctrl+E = panel Edit Mode, I = info EXIF\r\n" +
                "  Ctrl+Shift+H histogram, Ctrl+Shift+A kaca pembesar, Ctrl+Shift+N navigator, Ctrl+Shift+W eksposur\r\n" +
                "SELEKSI: seret = pilih area, Ctrl+A = seluruh area, Ctrl+Q / Esc = hapus seleksi, C / Enter = crop\r\n" +
                "EDIT: L / R = putar, T = teks, E = hapus objek, O = foto lama, G = efek kaca, Ctrl+Z = undo\r\n" +
                "KREATIF: K = Studio Kreatif ala CapCut (filter, efek, teks bergaya, stiker, kanvas, hapus latar); Kolase di menu Alat\r\n" +
                "FILE: Ctrl+O buka, Ctrl+G buka folder ini di Galeri, Ctrl+S simpan, Ctrl+Shift+S simpan sebagai, Ctrl+P print, Ctrl+Shift+P print semua\r\n" +
                "  Ctrl+C salin gambar, Ctrl+X potong file, Ctrl+V tempel, F2 ganti nama, Alt+C salin ke, Alt+M pindah ke\r\n" +
                "  Del hapus, Ctrl+0..5 rating, Ctrl+Alt+D tag, F5 muat ulang, Spasi slideshow, Esc / Ctrl+W tutup\r\n\r\n" +
                AppInfo.Title + "  -  " + AppInfo.Credit, "Pintasan Keyboard - " + AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ================== Keyboard ==================
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (HandleKey(keyData)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        bool HandleKey(Keys k)
        {
            if (drawMode)
            {
                if (k == Keys.Escape) { if (drawDlg != null) { drawDlg.Applied = false; drawDlg.Close(); } return true; }
                if (k == Keys.Enter) { if (drawDlg != null) { drawDlg.Applied = true; drawDlg.Close(); } return true; }
                if (k == (Keys.Control | Keys.Z)) { UndoShape(); return true; }
                return false;
            }
            if (eraseMode)
            {
                if (k == Keys.Escape) { if (eraseDlg != null) eraseDlg.Close(); else EndErase(); return true; }
                if (k == Keys.OemOpenBrackets) { SetBrush(brush - 6); return true; }
                if (k == Keys.OemCloseBrackets) { SetBrush(brush + 6); return true; }
                if (k == (Keys.Control | Keys.Z)) { if (!aiRunning) Undo(); return true; }
                if (k == Keys.Enter) { DoQuickErase(); return true; }
                return false;
            }
            if (TextBusy)
            {
                if (k == Keys.Escape) { CancelText(); return true; }
                if (k == Keys.Enter && textDlg != null) { textDlg.Applied = true; textDlg.Close(); return true; }
                return false;
            }
            if (HasSel)
            {
                if (k == Keys.Enter) { ApplyCrop(); return true; }
                if (k == Keys.Escape) { CancelCrop(); return true; }
            }
            switch (k)
            {
                case Keys.Right: case Keys.PageDown: case Keys.Down: Next(false); return true;
                case Keys.Left: case Keys.PageUp: case Keys.Up: Prev(); return true;
                case Keys.Home: GoTo(0); return true;
                case Keys.End: GoTo(files.Count - 1); return true;
                case Keys.Add: case Keys.Oemplus: case Keys.Control | Keys.Oemplus: case Keys.Control | Keys.Add: ZoomCenter(1.25f); return true;
                case Keys.Subtract: case Keys.OemMinus: case Keys.Control | Keys.OemMinus: case Keys.Control | Keys.Subtract: ZoomCenter(0.8f); return true;
                case Keys.Multiply: case Keys.F: ZoomFit(); canvas.Invalidate(); return true;
                case Keys.D1: case Keys.NumPad1: ZoomActual(); return true;
                case Keys.F11: case Keys.Enter: ToggleFull(); return true;
                case Keys.Space: if (slide.Enabled) StopSlide(); else StartSlide(); return true;
                case Keys.Escape:
                    if (slide.Enabled) { StopSlide(); if (full) ToggleFull(); return true; }
                    if (full) { ToggleFull(); return true; }
                    Close(); return true;
                case Keys.Delete: DeleteCurrent(); return true;
                case Keys.I: if (full) { showInfo = !showInfo; canvas.Invalidate(); } else ShowExif(); return true;
                case Keys.B: if (!full) ToggleFilm(); return true;
                case Keys.T: StartText(); return true;
                case Keys.K: DoStudio(); return true;
                case Keys.E: StartErase(); return true;
                case Keys.O: DoRestore(); return true;
                case Keys.G: DoGlass(); return true;
                case Keys.L: Rotate(RotateFlipType.Rotate270FlipNone); return true;
                case Keys.R: Rotate(RotateFlipType.Rotate90FlipNone); return true;
                case Keys.C: StartCrop(); return true;
                case Keys.Control | Keys.Z: Undo(); return true;
                case Keys.Control | Keys.P: DoPrint(); return true;
                case Keys.Control | Keys.Shift | Keys.P: PrintAll(); return true;
                case Keys.Control | Keys.O: OpenFile(); return true;
                case Keys.Control | Keys.G: OpenFolderInGallery(); return true;
                case Keys.Control | Keys.W: Close(); return true;
                case Keys.Alt | Keys.Enter: ShowExif(); return true;
                case Keys.Control | Keys.X: ClipFile(true); return true;
                case Keys.Control | Keys.C: CopyImage(); return true;
                case Keys.Control | Keys.V: PasteImage(); return true;
                case Keys.F2: case Keys.Alt | Keys.R: RenameCurrent(); return true;
                case Keys.Alt | Keys.C: CopyMoveTo(false); return true;
                case Keys.Alt | Keys.M: CopyMoveTo(true); return true;
                case Keys.Control | Keys.Alt | Keys.D: EditTagsCurrent(); return true;
                case Keys.Control | Keys.A: SelectAllArea(); return true;
                case Keys.Control | Keys.Q: CancelCrop(); return true;
                case Keys.Control | Keys.Shift | Keys.H: showHist = !showHist; Db.SetSetting("ShowHist", showHist ? "1" : "0"); canvas.Invalidate(); return true;
                case Keys.Control | Keys.Shift | Keys.A: showLoupe = !showLoupe; canvas.Invalidate(); return true;
                case Keys.Control | Keys.Shift | Keys.N: showNav = !showNav; Db.SetSetting("ShowNav", showNav ? "1" : "0"); canvas.Invalidate(); return true;
                case Keys.Control | Keys.Shift | Keys.W: showClip = !showClip; canvas.Invalidate(); return true;
                case Keys.Control | Keys.E: ToggleEditPanel(); return true;
                case Keys.F5: Reload(); return true;
                case Keys.F1: ShowHelp(); return true;
                case Keys.Control | Keys.S: Save(); return true;
                case Keys.Control | Keys.Shift | Keys.S: SaveAs(); return true;
                case Keys.Control | Keys.D0: case Keys.Control | Keys.NumPad0: SetRating(0); return true;
                case Keys.Control | Keys.D1: case Keys.Control | Keys.NumPad1: SetRating(1); return true;
                case Keys.Control | Keys.D2: case Keys.Control | Keys.NumPad2: SetRating(2); return true;
                case Keys.Control | Keys.D3: case Keys.Control | Keys.NumPad3: SetRating(3); return true;
                case Keys.Control | Keys.D4: case Keys.Control | Keys.NumPad4: SetRating(4); return true;
                case Keys.Control | Keys.D5: case Keys.Control | Keys.NumPad5: SetRating(5); return true;
            }
            return false;
        }

        void OnClosingViewer(object sender, FormClosingEventArgs e)
        {
            if (aiRunning || bgBusy)
            {
                MessageBox.Show(this, "Tunggu sampai proses selesai.", AppInfo.Title);
                e.Cancel = true; return;
            }
            if (textDlg != null) { closing = true; textDlg.Applied = false; textDlg.Close(); closing = false; }
            if (eraseDlg != null) { closing = true; eraseDlg.Close(); closing = false; }
            if (drawDlg != null) { closing = true; drawDlg.Applied = false; drawDlg.Close(); closing = false; }
            Db.SetSetting("EditPanel", editPanel.Visible || full ? (full ? Db.GetSetting("EditPanel", "1") : "1") : "0");
            OverlaysDirty();
            if (!ConfirmDiscard()) { e.Cancel = true; return; }
            slide.Stop();
            if (!full) Db.SetSetting("ViewerMax", WindowState == FormWindowState.Maximized ? "1" : "0");
            Db.SaveSettings();
            ClearUndo();
            ResetCache();
            if (img != null) { img.Dispose(); img = null; }
            if (checker != null) checker.Dispose();
        }
    }
}
