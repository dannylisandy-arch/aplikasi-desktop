using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace GaleriPro
{
    // Studio Kreatif (ala CapCut): filter sekali klik, efek, teks bergaya, stiker, kanvas & bingkai, hapus latar.
    class StudioForm : Form
    {
        public Bitmap Result;
        public bool Transparent;

        Bitmap fullBase, prevBase, prevRender, thumbBase;
        RectangleF prevPhotoRect;
        FilterPreset filter;
        int filterAmt = 100;
        Dictionary<string, int> fx = new Dictionary<string, int>();
        string curFx;
        BgSpec bg = new BgSpec();
        CanvasSpec cv = new CanvasSpec();
        List<Layer> layers = new List<Layer>();
        Layer selL;
        List<Bitmap> thumbs = new List<Bitmap>();

        BufferedPanel view;
        Panel optHost, propPanel, propBox;
        FlowLayoutPanel tabBar;
        Dictionary<string, Panel> tabs = new Dictionary<string, Panel>();
        List<Button> tabBtns = new List<Button>();
        System.Windows.Forms.Timer renderTimer;
        bool picking, showOrig, loading, snapX, snapY;
        string status = "";

        // seret layer
        int dragMode;            // 1 geser, 2 ubah ukuran + putar
        PointF dragStart;
        float startCx, startCy, startSize, startRot, startDist, startAng;

        // kontrol
        TrackBar trkFilter, trkFx, trkTol, trkFeather, trkScale, trkSize, trkRot, trkOp;
        Label lblFx, lblKind, lblNoSel;
        List<Button> filterBtns = new List<Button>(), fxBtns = new List<Button>(), styleBtns = new List<Button>();
        List<Button> ratioBtns = new List<Button>(), cbgBtns = new List<Button>(), frameBtns = new List<Button>(), repBtns = new List<Button>();
        CheckBox chkBgOn, chkEdge;
        Panel swKey, swLayer;
        TextBox txtLayer;
        ComboBox cboFont;
        Button btnFlip;

        static readonly Color ViewBack = Color.FromArgb(20, 21, 24);
        static readonly Color OptBack = Color.FromArgb(34, 36, 40);

        public StudioForm(Bitmap src)
        {
            Text = "Studio Kreatif (ala CapCut) - " + AppInfo.Title;
            Font = new Font("Segoe UI", 9f);
            BackColor = Theme.Back; ForeColor = Theme.Text;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            MinimumSize = new Size(980, 680);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(1280, wa.Width - 40), Math.Min(840, wa.Height - 40));
            if (wa.Width < 1250 || wa.Height < 760) WindowState = FormWindowState.Maximized;
            HandleCreated += delegate { Icons.DarkTitleBar(this); };

            fullBase = ImageUtil.Clone32(src);
            int lim = 1000;
            float s = Math.Min(1f, lim / (float)Math.Max(src.Width, src.Height));
            prevBase = s < 1f ? StudioFx.Scaled(fullBase, (int)(src.Width * s), (int)(src.Height * s), InterpolationMode.HighQualityBicubic) : ImageUtil.Clone32(fullBase);
            int side = Math.Min(prevBase.Width, prevBase.Height);
            using (Bitmap sq = ImageUtil.Crop(prevBase, new Rectangle((prevBase.Width - side) / 2, (prevBase.Height - side) / 2, side, side)))
                thumbBase = StudioFx.Scaled(sq, 72, 72, InterpolationMode.HighQualityBicubic);
            filter = StudioFx.Filters[0];

            renderTimer = new System.Windows.Forms.Timer();
            renderTimer.Interval = 70;
            renderTimer.Tick += delegate { renderTimer.Stop(); DoRender(); };

            BuildUi();
            DoRender();
            ShowTab("Filter");
        }

        // ================== UI ==================
        void BuildUi()
        {
            SuspendLayout();
            view = new BufferedPanel();
            view.Dock = DockStyle.Fill;
            view.BackColor = ViewBack;
            view.Paint += OnViewPaint;
            view.MouseDown += OnViewDown;
            view.MouseMove += OnViewMove;
            view.MouseUp += OnViewUp;
            view.MouseWheel += OnViewWheel;
            view.MouseDoubleClick += delegate { if (selL != null && selL.Kind != 2 && txtLayer.Visible) { txtLayer.Focus(); txtLayer.SelectAll(); } };
            view.MouseEnter += delegate { if (!(ActiveControl is TextBox)) view.Focus(); };

            BuildProps();

            optHost = new Panel();
            optHost.Dock = DockStyle.Bottom; optHost.Height = 158;
            optHost.BackColor = OptBack;

            tabBar = new FlowLayoutPanel();
            tabBar.Dock = DockStyle.Bottom; tabBar.Height = 46;
            tabBar.BackColor = Theme.Panel;
            tabBar.Padding = new Padding(8, 6, 8, 4);
            foreach (string t in new string[] { "Filter", "Efek", "Teks", "Stiker", "Kanvas & Bingkai", "Hapus Latar" })
            {
                string tt = t;
                Button b = new Button();
                b.Text = t; b.Size = new Size(t.Length > 8 ? 150 : 104, 32);
                b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
                b.BackColor = Theme.Panel2; b.ForeColor = Theme.Text;
                b.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                b.Margin = new Padding(0, 0, 6, 0); b.Cursor = Cursors.Hand;
                b.Tag = t;
                b.Click += delegate { ShowTab(tt); };
                tabBtns.Add(b);
                tabBar.Controls.Add(b);
            }

            tabs["Filter"] = BuildFilterTab();
            tabs["Efek"] = BuildFxTab();
            tabs["Teks"] = BuildTextTab();
            tabs["Stiker"] = BuildStickerTab();
            tabs["Kanvas & Bingkai"] = BuildCanvasTab();
            tabs["Hapus Latar"] = BuildBgTab();
            foreach (Panel p in tabs.Values) { p.Dock = DockStyle.Fill; p.Visible = false; optHost.Controls.Add(p); }

            Panel top = new Panel();
            top.Dock = DockStyle.Top; top.Height = 48; top.BackColor = Theme.Panel;
            Label title = new Label();
            title.Text = "Studio Kreatif";
            title.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            title.Location = new Point(12, 10); title.AutoSize = true;
            top.Controls.Add(title);
            Label sub = new Label();
            sub.Text = "filter • efek • teks • stiker • kanvas • hapus latar";
            sub.ForeColor = Theme.Dim; sub.AutoSize = true; sub.Location = new Point(150, 17);
            top.Controls.Add(sub);
            FlowLayoutPanel right = new FlowLayoutPanel();
            right.FlowDirection = FlowDirection.RightToLeft;
            right.Dock = DockStyle.Right; right.Width = 520; right.Padding = new Padding(0, 8, 8, 0);
            Button ok = TopBtn("Terapkan  ✔", 130, true);
            ok.Click += delegate { Finish(); };
            Button cancel = TopBtn("Batal", 80, false);
            cancel.DialogResult = DialogResult.Cancel;
            Button reset = TopBtn("Reset", 80, false);
            reset.Click += delegate { ResetAll(); };
            Button cmp = TopBtn("Tahan: lihat asli", 140, false);
            cmp.MouseDown += delegate { showOrig = true; view.Invalidate(); };
            cmp.MouseUp += delegate { showOrig = false; view.Invalidate(); };
            cmp.MouseLeave += delegate { if (showOrig) { showOrig = false; view.Invalidate(); } };
            right.Controls.Add(ok); right.Controls.Add(cancel); right.Controls.Add(reset); right.Controls.Add(cmp);
            top.Controls.Add(right);
            CancelButton = cancel;

            Controls.Add(view);
            Controls.Add(propPanel);
            Controls.Add(optHost);
            Controls.Add(tabBar);
            Controls.Add(top);
            ResumeLayout(false);
            SyncProps();
        }

        Button TopBtn(string text, int w, bool accent)
        {
            Button b = new Button();
            b.Text = text; b.Size = new Size(w, 32);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = accent ? Theme.Accent : Theme.Dim;
            b.FlatAppearance.BorderSize = accent ? 0 : 1;
            b.BackColor = accent ? Theme.Accent : Theme.Panel2;
            b.ForeColor = accent ? Color.White : Theme.Text;
            if (accent) b.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            b.Margin = new Padding(6, 0, 0, 0);
            b.Cursor = Cursors.Hand;
            return b;
        }

        void ShowTab(string name)
        {
            foreach (KeyValuePair<string, Panel> kv in tabs) kv.Value.Visible = kv.Key == name;
            foreach (Button b in tabBtns)
            {
                bool on = (string)b.Tag == name;
                b.BackColor = on ? Theme.Accent : Theme.Panel2;
                b.ForeColor = on ? Color.White : Theme.Text;
            }
            if (name != "Hapus Latar" && picking) { picking = false; view.Cursor = Cursors.Default; }
        }

        Panel Tab()
        {
            Panel p = new Panel();
            p.BackColor = OptBack;
            return p;
        }

        Panel Row(int height)
        {
            Panel r = new Panel();
            r.Dock = DockStyle.Top; r.Height = height;
            r.BackColor = OptBack;
            return r;
        }

        FlowLayoutPanel Strip()
        {
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.Dock = DockStyle.Fill;
            f.WrapContents = false;
            f.AutoScroll = true;
            f.BackColor = OptBack;
            f.Padding = new Padding(4, 0, 4, 0);
            return f;
        }

        Label Lbl(Control parent, string text, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = text; l.Location = new Point(x, y); l.Size = new Size(w, 20);
            l.ForeColor = Theme.Text; l.AutoEllipsis = true;
            parent.Controls.Add(l);
            return l;
        }

        TrackBar Track(Control parent, int x, int y, int w, int min, int max, int val)
        {
            TrackBar t = new TrackBar();
            t.AutoSize = false;
            t.Location = new Point(x, y); t.Size = new Size(w, 28);
            t.Minimum = min; t.Maximum = max; t.Value = Math.Max(min, Math.Min(max, val));
            t.TickStyle = TickStyle.None;
            t.BackColor = parent.BackColor;
            parent.Controls.Add(t);
            return t;
        }

        Button Thumb(string text, Bitmap img, EventHandler click)
        {
            Button b = new Button();
            b.Size = new Size(86, 104);
            b.Image = img;
            b.Text = text;
            b.UseMnemonic = false;
            b.TextImageRelation = TextImageRelation.ImageAboveText;
            b.ImageAlign = ContentAlignment.TopCenter;
            b.TextAlign = ContentAlignment.BottomCenter;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 2;
            b.FlatAppearance.BorderColor = Theme.Panel;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 70, 110);
            b.BackColor = Theme.Panel; b.ForeColor = Theme.Text;
            b.Font = new Font("Segoe UI", 8.25f);
            b.Margin = new Padding(3, 4, 3, 4);
            b.Cursor = Cursors.Hand;
            b.Padding = new Padding(0, 3, 0, 2);
            b.Click += click;
            if (img != null) thumbs.Add(img);
            return b;
        }

        static void MarkThumb(List<Button> group, Button sel)
        {
            foreach (Button b in group) b.FlatAppearance.BorderColor = b == sel ? Theme.Accent : Theme.Panel;
        }

        Button Tog(Control parent, List<Button> group, string text, int x, int y, int w, EventHandler click)
        {
            Button b = new Button();
            b.Text = text; b.Location = new Point(x, y); b.Size = new Size(w, 28);
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(70, 74, 80);
            b.BackColor = Theme.Panel2; b.ForeColor = Theme.Text;
            b.Cursor = Cursors.Hand; b.UseMnemonic = false;
            Button me = b;
            b.Click += delegate { MarkTog(group, me); };
            b.Click += click;
            group.Add(b);
            parent.Controls.Add(b);
            return b;
        }

        static void MarkTog(List<Button> group, Button sel)
        {
            foreach (Button b in group)
            {
                b.BackColor = b == sel ? Theme.Accent : Theme.Panel2;
                b.ForeColor = b == sel ? Color.White : Theme.Text;
            }
        }

        Button Plain(Control parent, string text, int x, int y, int w, EventHandler click)
        {
            Button b = new Button();
            b.Text = text; b.Location = new Point(x, y); b.Size = new Size(w, 28);
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Theme.Accent;
            b.BackColor = Theme.Panel2; b.ForeColor = Theme.Text;
            b.Cursor = Cursors.Hand; b.UseMnemonic = false;
            b.Click += click;
            parent.Controls.Add(b);
            return b;
        }

        Panel Swatch(Control parent, int x, int y, Color c)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y); p.Size = new Size(26, 26);
            p.BackColor = c; p.BorderStyle = BorderStyle.FixedSingle;
            parent.Controls.Add(p);
            return p;
        }

        // ---------- Tab Filter ----------
        Panel BuildFilterTab()
        {
            Panel p = Tab();
            FlowLayoutPanel strip = Strip();
            Panel row = Row(32);
            Lbl(row, "Intensitas filter", 10, 7, 110);
            trkFilter = Track(row, 120, 3, 260, 0, 100, 100);
            Label val = Lbl(row, "100%", 384, 7, 50);
            Lbl(row, "Klik filter untuk mencoba. Tahan \"lihat asli\" di atas untuk membandingkan.", 450, 7, 520).ForeColor = Theme.Dim;
            trkFilter.ValueChanged += delegate { filterAmt = trkFilter.Value; val.Text = filterAmt + "%"; ScheduleRender(); };
            foreach (FilterPreset f in StudioFx.Filters)
            {
                FilterPreset ff = f;
                byte[] t = PhotoRestore.Read(thumbBase);
                StudioFx.ApplyFilter(t, thumbBase.Width, thumbBase.Height, f, 1f);
                Bitmap tb = PhotoRestore.Write(t, thumbBase.Width, thumbBase.Height);
                Button b = null;
                b = Thumb(f.Name, tb, delegate { filter = ff; MarkThumb(filterBtns, FindBtn(filterBtns, ff.Name)); ScheduleRender(); });
                filterBtns.Add(b);
                strip.Controls.Add(b);
            }
            MarkThumb(filterBtns, filterBtns[0]);
            p.Controls.Add(strip);
            p.Controls.Add(row);
            return p;
        }

        static Button FindBtn(List<Button> list, string text)
        {
            foreach (Button b in list) if (b.Text == text || b.Text == "● " + text) return b;
            return null;
        }

        // ---------- Tab Efek ----------
        Panel BuildFxTab()
        {
            Panel p = Tab();
            FlowLayoutPanel strip = Strip();
            Panel row = Row(32);
            lblFx = Lbl(row, "Pilih efek di bawah", 10, 7, 150);
            trkFx = Track(row, 160, 3, 260, 0, 100, 0);
            trkFx.Enabled = false;
            Label val = Lbl(row, "", 424, 7, 46);
            trkFx.ValueChanged += delegate
            {
                if (curFx == null || loading) return;
                fx[curFx] = trkFx.Value; val.Text = trkFx.Value + "%";
                UpdateFxLabels();
                ScheduleRender();
            };
            Plain(row, "Hapus semua efek", 480, 2, 140, delegate
            {
                fx.Clear(); loading = true; trkFx.Value = 0; loading = false; val.Text = "";
                UpdateFxLabels(); ScheduleRender();
            });
            Lbl(row, "Efek bisa digabung; atur kekuatan masing-masing.", 630, 7, 360).ForeColor = Theme.Dim;
            foreach (string e in StudioFx.Effects)
            {
                string ee = e;
                byte[] t = PhotoRestore.Read(thumbBase);
                StudioFx.ApplyEffect(e, t, thumbBase.Width, thumbBase.Height, 0.9f);
                Bitmap tb = PhotoRestore.Write(t, thumbBase.Width, thumbBase.Height);
                Button b = Thumb(e, tb, delegate
                {
                    curFx = ee;
                    int v;
                    if (!fx.TryGetValue(ee, out v) || v == 0) { v = 60; fx[ee] = v; }
                    loading = true; trkFx.Enabled = true; trkFx.Value = v; loading = false;
                    val.Text = v + "%"; lblFx.Text = ee;
                    MarkThumb(fxBtns, FindBtn(fxBtns, ee));
                    UpdateFxLabels();
                    ScheduleRender();
                });
                b.Tag = e;
                fxBtns.Add(b);
                strip.Controls.Add(b);
            }
            p.Controls.Add(strip);
            p.Controls.Add(row);
            return p;
        }

        void UpdateFxLabels()
        {
            foreach (Button b in fxBtns)
            {
                string n = (string)b.Tag;
                int v;
                b.Text = fx.TryGetValue(n, out v) && v > 0 ? "● " + n : n;
            }
        }

        // ---------- Tab Teks ----------
        Panel BuildTextTab()
        {
            Panel p = Tab();
            FlowLayoutPanel strip = Strip();
            Panel row = Row(32);
            Button add = Plain(row, "+  Tambah Teks", 10, 2, 130, delegate { AddText(0); });
            add.BackColor = Theme.Accent; add.ForeColor = Color.White;
            Lbl(row, "Klik gaya: berlaku untuk teks terpilih, atau membuat teks baru. Ketik isi teks di panel kanan.", 152, 7, 700).ForeColor = Theme.Dim;
            for (int i = 0; i < StudioFx.TextStyles.Length; i++)
            {
                int ii = i;
                Layer demo = new Layer();
                demo.Kind = 0; demo.Text = "Aa"; demo.Style = i; demo.Color = StudioFx.TextDefaultColor(i); demo.Size = 0.42f;
                demo.FontName = PickDefaultFont();
                Bitmap tb = new Bitmap(72, 72);
                using (Graphics g = Graphics.FromImage(tb))
                {
                    g.Clear(Color.FromArgb(70, 110, 140));
                    StudioFx.DrawLayer(g, demo, new RectangleF(0, 0, 72, 72));
                }
                demo.DisposeAll();
                Button b = Thumb(StudioFx.TextStyles[i], tb, delegate
                {
                    if (selL != null && selL.Kind == 0)
                    {
                        selL.Style = ii; selL.Color = StudioFx.TextDefaultColor(ii); selL.Changed();
                        SyncProps(); view.Invalidate();
                    }
                    else AddText(ii);
                    MarkThumb(styleBtns, styleBtns[ii]);
                });
                styleBtns.Add(b);
                strip.Controls.Add(b);
            }
            p.Controls.Add(strip);
            p.Controls.Add(row);
            return p;
        }

        static string fontDefault;
        static string PickDefaultFont()
        {
            if (fontDefault != null) return fontDefault;
            fontDefault = "Arial";
            try
            {
                using (InstalledFontCollection ic = new InstalledFontCollection())
                    foreach (FontFamily f in ic.Families)
                        if (f.Name == "Arial Black") { fontDefault = "Arial Black"; break; }
            }
            catch { }
            return fontDefault;
        }

        void AddText(int style)
        {
            Layer l = new Layer();
            l.Kind = 0; l.Text = "Ketik teks"; l.Style = style; l.Color = StudioFx.TextDefaultColor(style);
            l.FontName = Db.GetSetting("StudioFont", PickDefaultFont());
            l.Size = 0.09f;
            l.Cy = 0.5f + 0.06f * (layers.Count % 5) - 0.12f;
            layers.Add(l);
            SelectLayer(l);
            txtLayer.Focus(); txtLayer.SelectAll();
        }

        // ---------- Tab Stiker ----------
        Panel BuildStickerTab()
        {
            Panel p = Tab();
            FlowLayoutPanel strip = Strip();
            Panel row = Row(32);
            Plain(row, "Dari file (logo / PNG)...", 10, 2, 170, delegate { AddImageLayer(); });
            Lbl(row, "Klik stiker untuk menambah. Seret = pindah, bulatan biru = ubah ukuran & putar, bulatan merah = hapus.", 192, 7, 760).ForeColor = Theme.Dim;
            foreach (StickerDef d in StudioFx.Stickers)
            {
                StickerDef dd = d;
                Layer demo = new Layer();
                demo.Kind = 1; demo.Sticker = d.Id; demo.Color = d.Col; demo.Text = d.DefText ?? ""; demo.FontName = PickDefaultFont();
                demo.Size = 0.78f / Math.Max(d.Wf, d.Hf);
                Bitmap tb = new Bitmap(72, 72);
                using (Graphics g = Graphics.FromImage(tb))
                {
                    g.Clear(Color.FromArgb(52, 56, 62));
                    StudioFx.DrawLayer(g, demo, new RectangleF(0, 0, 72, 72));
                }
                demo.DisposeAll();
                Button b = Thumb(d.Name, tb, delegate { AddSticker(dd); });
                strip.Controls.Add(b);
            }
            p.Controls.Add(strip);
            p.Controls.Add(row);
            return p;
        }

        void AddSticker(StickerDef d)
        {
            Layer l = new Layer();
            l.Kind = 1; l.Sticker = d.Id; l.Color = d.Col; l.Text = d.DefText ?? ""; l.FontName = PickDefaultFont();
            l.Size = d.Wf > 1.2f ? 0.16f : 0.22f;
            l.Cx = 0.5f + 0.05f * (layers.Count % 4) - 0.08f; l.Cy = 0.45f;
            layers.Add(l);
            SelectLayer(l);
        }

        void AddImageLayer()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Gambar (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif";
                d.Title = "Pilih logo / gambar (PNG transparan paling bagus)";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Bitmap b = ImageUtil.Load(d.FileName);
                    if (Math.Max(b.Width, b.Height) > 2000)
                    {
                        float s = 2000f / Math.Max(b.Width, b.Height);
                        Bitmap r = StudioFx.Scaled(b, (int)(b.Width * s), (int)(b.Height * s), InterpolationMode.HighQualityBicubic);
                        b.Dispose(); b = r;
                    }
                    else { Bitmap r = ImageUtil.Clone32(b); b.Dispose(); b = r; }
                    Layer l = new Layer();
                    l.Kind = 2; l.Img = b; l.Size = 0.3f;
                    layers.Add(l);
                    SelectLayer(l);
                }
                catch (Exception ex) { MessageBox.Show(this, "Gagal membuka gambar: " + ex.Message, AppInfo.Title); }
            }
        }

        // ---------- Tab Kanvas ----------
        Panel BuildCanvasTab()
        {
            Panel p = Tab();
            p.Padding = new Padding(0, 6, 0, 0);
            Lbl(p, "Rasio", 10, 12, 60);
            string[] rn = { "Asli", "1:1", "4:5", "3:4", "9:16", "16:9", "4:3" };
            float[] rv = { 0, 1f, 0.8f, 0.75f, 9f / 16f, 16f / 9f, 4f / 3f };
            for (int i = 0; i < rn.Length; i++)
            {
                float r = rv[i];
                Tog(p, ratioBtns, rn[i], 74 + i * 64, 8, 60, delegate { cv.Ratio = r; ScheduleRender(); });
            }
            Lbl(p, "Ukuran foto", 540, 12, 80);
            trkScale = Track(p, 620, 8, 200, 50, 100, 100);
            Label sv = Lbl(p, "100%", 824, 12, 50);
            trkScale.ValueChanged += delegate { cv.PhotoScale = trkScale.Value; sv.Text = trkScale.Value + "%"; ScheduleRender(); };

            Lbl(p, "Latar", 10, 50, 60);
            Tog(p, cbgBtns, "Blur foto", 74, 46, 90, delegate { cv.Bg = 0; ScheduleRender(); });
            Tog(p, cbgBtns, "Putih", 168, 46, 70, delegate { cv.Bg = 1; ScheduleRender(); });
            Tog(p, cbgBtns, "Hitam", 242, 46, 70, delegate { cv.Bg = 2; ScheduleRender(); });
            Panel sw = null;
            Tog(p, cbgBtns, "Warna...", 316, 46, 80, delegate
            {
                Color c;
                if (PickColor(cv.BgColor, out c)) { cv.BgColor = c; sw.BackColor = c; }
                cv.Bg = 3; ScheduleRender();
            });
            sw = Swatch(p, 402, 47, cv.BgColor);
            Lbl(p, "Latar terlihat bila rasio diubah, ukuran foto < 100%, atau bingkai tertentu.", 440, 50, 520).ForeColor = Theme.Dim;

            Lbl(p, "Bingkai", 10, 88, 60);
            string[] fn = { "Tanpa", "Garis Putih", "Polaroid", "Sudut Bulat", "Film", "Bayangan" };
            for (int i = 0; i < fn.Length; i++)
            {
                int fi = i;
                Tog(p, frameBtns, fn[i], 74 + i * 98, 84, 94, delegate { cv.Frame = fi; ScheduleRender(); });
            }
            MarkTog(ratioBtns, ratioBtns[0]); MarkTog(cbgBtns, cbgBtns[0]); MarkTog(frameBtns, frameBtns[0]);
            return p;
        }

        bool PickColor(Color start, out Color result)
        {
            result = start;
            using (ColorDialog d = new ColorDialog())
            {
                d.Color = start; d.FullOpen = true;
                if (d.ShowDialog(this) != DialogResult.OK) return false;
                result = d.Color;
                return true;
            }
        }

        // ---------- Tab Hapus Latar ----------
        Panel BuildBgTab()
        {
            Panel p = Tab();
            chkBgOn = new CheckBox();
            chkBgOn.Text = "Aktifkan hapus latar";
            chkBgOn.Location = new Point(10, 10); chkBgOn.Size = new Size(160, 22);
            chkBgOn.ForeColor = Theme.Text;
            chkBgOn.CheckedChanged += delegate { if (loading) return; bg.On = chkBgOn.Checked; ScheduleRender(); };
            p.Controls.Add(chkBgOn);
            Plain(p, "Pilih warna latar (klik di foto)", 176, 6, 210, delegate
            {
                picking = true; view.Cursor = Cursors.Cross;
                status = "Klik bagian latar pada foto untuk mengambil warnanya  -  Esc = batal";
                view.Invalidate();
            });
            Plain(p, "Otomatis (warna tepi)", 392, 6, 160, delegate { bg.Auto = true; BgOn(); UpdateKeySwatch(); });
            swKey = Swatch(p, 558, 7, Color.White);
            chkEdge = new CheckBox();
            chkEdge.Text = "Hanya latar yang tersambung dari tepi foto";
            chkEdge.Checked = true;
            chkEdge.Location = new Point(596, 10); chkEdge.Size = new Size(300, 22);
            chkEdge.ForeColor = Theme.Text;
            chkEdge.CheckedChanged += delegate { if (loading) return; bg.FromEdge = chkEdge.Checked; BgOn(); };
            p.Controls.Add(chkEdge);

            Lbl(p, "Toleransi warna", 10, 48, 100);
            trkTol = Track(p, 110, 44, 220, 0, 100, bg.Tol);
            Label tv = Lbl(p, bg.Tol.ToString(), 334, 48, 36);
            trkTol.ValueChanged += delegate { bg.Tol = trkTol.Value; tv.Text = bg.Tol.ToString(); BgOn(); };
            Lbl(p, "Halus tepi", 390, 48, 70);
            trkFeather = Track(p, 460, 44, 160, 0, 20, bg.Feather);
            trkFeather.ValueChanged += delegate { bg.Feather = trkFeather.Value; BgOn(); };

            Lbl(p, "Ganti latar", 10, 86, 100);
            Tog(p, repBtns, "Transparan", 110, 82, 96, delegate { bg.Rep = 0; BgOn(); });
            Tog(p, repBtns, "Putih", 210, 82, 66, delegate { bg.Rep = 1; BgOn(); });
            Tog(p, repBtns, "Hitam", 280, 82, 66, delegate { bg.Rep = 2; BgOn(); });
            Panel rs = null;
            Tog(p, repBtns, "Warna...", 350, 82, 80, delegate
            {
                Color c;
                if (PickColor(bg.RepColor, out c)) { bg.RepColor = c; rs.BackColor = c; }
                bg.Rep = 3; BgOn();
            });
            rs = Swatch(p, 436, 83, bg.RepColor);
            Tog(p, repBtns, "Blur foto", 470, 82, 90, delegate { bg.Rep = 4; BgOn(); });
            MarkTog(repBtns, repBtns[0]);

            Label hint = Lbl(p, "Tanpa AI: paling bagus untuk latar polos (tembok, kain, langit, layar hijau). Naikkan toleransi bila latar masih tersisa. Transparan = simpan sebagai PNG.", 10, 120, 960);
            hint.ForeColor = Theme.Dim;
            UpdateKeySwatch();
            return p;
        }

        void BgOn()
        {
            if (!bg.On) { bg.On = true; loading = true; chkBgOn.Checked = true; loading = false; }
            ScheduleRender();
        }

        void UpdateKeySwatch()
        {
            if (swKey == null) return;
            if (bg.Auto)
            {
                byte[] px = PhotoRestore.Read(prevBase);
                swKey.BackColor = StudioFx.EdgeColor(px, prevBase.Width, prevBase.Height);
            }
            else swKey.BackColor = bg.Key;
        }

        // ---------- Panel properti layer ----------
        void BuildProps()
        {
            propPanel = new Panel();
            propPanel.Dock = DockStyle.Right; propPanel.Width = 252;
            propPanel.BackColor = OptBack;
            propPanel.Padding = new Padding(10);

            lblNoSel = new Label();
            lblNoSel.Dock = DockStyle.Fill;
            lblNoSel.ForeColor = Theme.Dim;
            lblNoSel.Text = "LAYER\r\n\r\nKlik teks atau stiker di foto untuk mengedit.\r\n\r\nTips:\r\n" +
                "• Seret = pindahkan\r\n• Bulatan biru = ubah ukuran & putar\r\n• Bulatan merah = hapus\r\n" +
                "• Roda mouse = ubah ukuran\r\n• Panah = geser halus\r\n• Del = hapus, Ctrl+D = duplikat\r\n" +
                "• Klik 2x teks = ubah tulisan\r\n\r\nTahan tombol \"lihat asli\" untuk membandingkan dengan foto awal.";
            propPanel.Controls.Add(lblNoSel);

            propBox = new Panel();
            propBox.Dock = DockStyle.Fill;
            propBox.BackColor = OptBack;
            propBox.Visible = false;
            propPanel.Controls.Add(propBox);

            lblKind = Lbl(propBox, "Teks", 0, 0, 230);
            lblKind.Font = new Font("Segoe UI", 10f, FontStyle.Bold);

            txtLayer = new TextBox();
            txtLayer.Multiline = true; txtLayer.AcceptsReturn = true;
            txtLayer.Location = new Point(0, 26); txtLayer.Size = new Size(230, 58);
            txtLayer.BackColor = Theme.Panel2; txtLayer.ForeColor = Theme.Text;
            txtLayer.MaxLength = 500;
            txtLayer.TextChanged += delegate { if (loading || selL == null) return; selL.Text = txtLayer.Text; selL.Changed(); view.Invalidate(); };
            propBox.Controls.Add(txtLayer);

            cboFont = new ComboBox();
            cboFont.DropDownStyle = ComboBoxStyle.DropDownList;
            cboFont.Location = new Point(0, 90); cboFont.Size = new Size(230, 24);
            cboFont.BackColor = Theme.Panel2; cboFont.ForeColor = Theme.Text;
            cboFont.MaxDropDownItems = 16;
            foreach (string f in FontList()) cboFont.Items.Add(f);
            cboFont.SelectedIndexChanged += delegate
            {
                if (loading || selL == null || cboFont.SelectedItem == null) return;
                selL.FontName = (string)cboFont.SelectedItem; selL.Changed();
                Db.SetSetting("StudioFont", selL.FontName);
                view.Invalidate();
            };
            propBox.Controls.Add(cboFont);

            Plain(propBox, "Warna...", 0, 122, 100, delegate
            {
                if (selL == null) return;
                Color c;
                if (PickColor(selL.Color, out c)) { selL.Color = c; selL.Changed(); swLayer.BackColor = c; view.Invalidate(); }
            });
            swLayer = Swatch(propBox, 108, 123, Color.White);
            btnFlip = Plain(propBox, "Balik ⇄", 142, 122, 88, delegate { if (selL == null) return; selL.FlipX = !selL.FlipX; view.Invalidate(); });

            Lbl(propBox, "Ukuran", 0, 162, 80);
            trkSize = Track(propBox, 0, 182, 230, 2, 300, 10);
            trkSize.ValueChanged += delegate { if (loading || selL == null) return; selL.Size = trkSize.Value / 100f; selL.Changed(); view.Invalidate(); };
            Lbl(propBox, "Putar", 0, 214, 80);
            trkRot = Track(propBox, 0, 234, 230, -180, 180, 0);
            trkRot.ValueChanged += delegate { if (loading || selL == null) return; selL.Rot = trkRot.Value; view.Invalidate(); };
            Lbl(propBox, "Transparansi (opasitas)", 0, 266, 200);
            trkOp = Track(propBox, 0, 286, 230, 10, 100, 100);
            trkOp.ValueChanged += delegate { if (loading || selL == null) return; selL.Opacity = trkOp.Value; view.Invalidate(); };

            Plain(propBox, "Duplikat", 0, 326, 112, delegate { DuplicateSel(); });
            Plain(propBox, "Hapus", 118, 326, 112, delegate { DeleteSel(); });
            Plain(propBox, "Ke Depan", 0, 360, 112, delegate { Reorder(1); });
            Plain(propBox, "Ke Belakang", 118, 360, 112, delegate { Reorder(-1); });
            Plain(propBox, "Ke Tengah", 0, 394, 112, delegate { if (selL == null) return; selL.Cx = 0.5f; selL.Cy = 0.5f; view.Invalidate(); });
            Plain(propBox, "Lurus (0°)", 118, 394, 112, delegate { if (selL == null) return; selL.Rot = 0; SyncProps(); view.Invalidate(); });
        }

        static List<string> FontList()
        {
            string[] want = { "Arial Black", "Arial", "Impact", "Segoe UI", "Bahnschrift", "Calibri", "Cambria", "Comic Sans MS", "Georgia",
                "Times New Roman", "Trebuchet MS", "Verdana", "Tahoma", "Courier New", "Consolas", "Franklin Gothic Medium",
                "Segoe Script", "Segoe Print", "Lucida Handwriting", "Gabriola", "Ink Free", "Showcard Gothic", "Cooper Black", "Brush Script MT" };
            HashSet<string> have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try { using (InstalledFontCollection ic = new InstalledFontCollection()) foreach (FontFamily f in ic.Families) have.Add(f.Name); }
            catch { }
            List<string> r = new List<string>();
            foreach (string w in want) if (have.Count == 0 || have.Contains(w)) r.Add(w);
            if (r.Count == 0) r.Add("Arial");
            return r;
        }

        void SelectLayer(Layer l)
        {
            selL = l;
            SyncProps();
            view.Invalidate();
        }

        void SyncProps()
        {
            loading = true;
            try
            {
                bool has = selL != null;
                propBox.Visible = has; lblNoSel.Visible = !has;
                if (!has) return;
                bool txt = selL.Kind == 0 || (selL.Kind == 1 && StudioFx.FindSticker(selL.Sticker).DefText != null);
                lblKind.Text = selL.Kind == 0 ? "Teks - " + StudioFx.TextStyles[Math.Max(0, Math.Min(StudioFx.TextStyles.Length - 1, selL.Style))]
                    : (selL.Kind == 1 ? "Stiker - " + StudioFx.FindSticker(selL.Sticker).Name : "Gambar / Logo");
                txtLayer.Visible = txt;
                if (txt && txtLayer.Text != selL.Text) txtLayer.Text = selL.Text;
                cboFont.Visible = txt;
                if (txt)
                {
                    int i = cboFont.Items.IndexOf(selL.FontName);
                    if (i < 0) { cboFont.Items.Add(selL.FontName); i = cboFont.Items.Count - 1; }
                    cboFont.SelectedIndex = i;
                }
                swLayer.BackColor = selL.Color;
                btnFlip.Enabled = selL.Kind != 0;
                trkSize.Value = Math.Max(trkSize.Minimum, Math.Min(trkSize.Maximum, (int)Math.Round(selL.Size * 100)));
                float r = selL.Rot;
                while (r > 180) r -= 360; while (r < -180) r += 360;
                trkRot.Value = (int)Math.Round(r);
                trkOp.Value = Math.Max(10, Math.Min(100, selL.Opacity));
            }
            finally { loading = false; }
        }

        void DuplicateSel()
        {
            if (selL == null) return;
            Layer c = selL.Clone();
            layers.Add(c);
            SelectLayer(c);
        }

        void DeleteSel()
        {
            if (selL == null) return;
            layers.Remove(selL);
            selL.DisposeAll();
            SelectLayer(null);
        }

        void Reorder(int dir)
        {
            if (selL == null) return;
            int i = layers.IndexOf(selL);
            int j = Math.Max(0, Math.Min(layers.Count - 1, i + dir));
            if (i < 0 || i == j) return;
            layers.RemoveAt(i);
            layers.Insert(j, selL);
            view.Invalidate();
        }

        void ResetAll()
        {
            filter = StudioFx.Filters[0]; MarkThumb(filterBtns, filterBtns[0]);
            fx.Clear(); curFx = null; UpdateFxLabels(); MarkThumb(fxBtns, null);
            loading = true; trkFx.Value = 0; trkFx.Enabled = false; trkFilter.Value = 100; trkScale.Value = 100; loading = false;
            filterAmt = 100;
            bg = new BgSpec();
            loading = true; chkBgOn.Checked = false; chkEdge.Checked = true; trkTol.Value = bg.Tol; trkFeather.Value = bg.Feather; loading = false;
            MarkTog(repBtns, repBtns[0]); UpdateKeySwatch();
            cv = new CanvasSpec();
            MarkTog(ratioBtns, ratioBtns[0]); MarkTog(cbgBtns, cbgBtns[0]); MarkTog(frameBtns, frameBtns[0]);
            foreach (Layer l in layers) l.DisposeAll();
            layers.Clear();
            SelectLayer(null);
            ScheduleRender();
        }

        // ================== Render ==================
        void ScheduleRender()
        {
            renderTimer.Stop();
            renderTimer.Start();
        }

        Bitmap RenderBase(Bitmap src, out RectangleF photoRect)
        {
            int w = src.Width, h = src.Height;
            byte[] px = PhotoRestore.Read(src);
            if (bg.On) StudioFx.RemoveBg(px, w, h, bg, src);
            StudioFx.ApplyFilter(px, w, h, filter, filterAmt / 100f);
            foreach (string e in StudioFx.Effects)
            {
                int v;
                if (fx.TryGetValue(e, out v) && v > 0) StudioFx.ApplyEffect(e, px, w, h, v / 100f);
            }
            Bitmap photo = PhotoRestore.Write(px, w, h);
            Bitmap c = StudioFx.RenderCanvas(photo, cv, out photoRect);
            if (c != photo) photo.Dispose();
            return c;
        }

        void DoRender()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                RectangleF pr;
                Bitmap r = RenderBase(prevBase, out pr);
                if (prevRender != null) prevRender.Dispose();
                prevRender = r;
                prevPhotoRect = pr;
            }
            catch (Exception ex) { status = "Gagal membuat pratinjau: " + ex.Message; }
            finally { Cursor = Cursors.Default; }
            view.Invalidate();
        }

        void Finish()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                status = "Memproses ukuran penuh...  mohon tunggu";
                view.Refresh();
                RectangleF pr;
                Bitmap c = RenderBase(fullBase, out pr);
                if (layers.Count > 0)
                {
                    using (Graphics g = Graphics.FromImage(c))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        RectangleF cr = new RectangleF(0, 0, c.Width, c.Height);
                        foreach (Layer l in layers) StudioFx.DrawLayer(g, l, cr);
                    }
                }
                Result = c;
                Transparent = bg.On && bg.Rep == 0 && cv.IsNone;
                DialogResult = DialogResult.OK;
            }
            catch (OutOfMemoryException)
            {
                MessageBox.Show(this, "Memori tidak cukup untuk foto sebesar ini. Coba perkecil foto dulu (Ubah Ukuran).", AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Gagal: " + ex.Message, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { Cursor = Cursors.Default; status = ""; }
        }

        // ================== Pratinjau ==================
        RectangleF Disp(Bitmap b)
        {
            if (b == null) return RectangleF.Empty;
            float vw = view.ClientSize.Width - 32, vh = view.ClientSize.Height - 32;
            if (vw < 10 || vh < 10) return RectangleF.Empty;
            float s = Math.Min(vw / b.Width, vh / b.Height);
            s = Math.Min(s, 3f);
            float w = b.Width * s, h = b.Height * s;
            return new RectangleF((view.ClientSize.Width - w) / 2f, (view.ClientSize.Height - h) / 2f, w, h);
        }

        void OnViewPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(ViewBack);
            Bitmap show = showOrig ? prevBase : prevRender;
            if (show == null) return;
            RectangleF d = Disp(show);
            using (HatchBrush hb = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.FromArgb(205, 205, 205), Color.White))
                g.FillRectangle(hb, d);
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(show, d);
            if (!showOrig)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                foreach (Layer l in layers) StudioFx.DrawLayer(g, l, d);
                if (dragMode == 1)
                {
                    using (Pen gp = new Pen(Color.FromArgb(200, 255, 0, 200), 1f))
                    {
                        if (snapX) g.DrawLine(gp, d.X + d.Width / 2f, d.Y, d.X + d.Width / 2f, d.Bottom);
                        if (snapY) g.DrawLine(gp, d.X, d.Y + d.Height / 2f, d.Right, d.Y + d.Height / 2f);
                    }
                }
                if (selL != null && layers.Contains(selL)) DrawSelection(g, selL, d);
            }
            else DrawBadge(g, "FOTO ASLI");
            if (picking) DrawBadge(g, status);
            else if (status.Length > 0 && Cursor == Cursors.WaitCursor) DrawBadge(g, status);
        }

        void DrawBadge(Graphics g, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            Size sz = TextRenderer.MeasureText(text, Font);
            Rectangle r = new Rectangle((view.ClientSize.Width - sz.Width) / 2 - 12, 10, sz.Width + 24, sz.Height + 10);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) g.FillRectangle(b, r);
            TextRenderer.DrawText(g, text, Font, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        void DrawSelection(Graphics g, Layer l, RectangleF d)
        {
            RectangleF b = StudioFx.Bounds(l, d);
            PointF[] pts = {
                StudioFx.ToScreen(l, d, new PointF(b.Left, b.Top)), StudioFx.ToScreen(l, d, new PointF(b.Right, b.Top)),
                StudioFx.ToScreen(l, d, new PointF(b.Right, b.Bottom)), StudioFx.ToScreen(l, d, new PointF(b.Left, b.Bottom)) };
            using (Pen pk = new Pen(Color.FromArgb(160, 0, 0, 0), 3f)) g.DrawPolygon(pk, pts);
            using (Pen pw = new Pen(Color.White, 1.4f)) { pw.DashStyle = DashStyle.Dash; g.DrawPolygon(pw, pts); }
            DrawHandle(g, pts[2], Theme.Accent, false);
            DrawHandle(g, pts[1], Color.FromArgb(220, 50, 50), true);
        }

        static void DrawHandle(Graphics g, PointF p, Color c, bool x)
        {
            float r = 10;
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, p.X - r, p.Y - r, r * 2, r * 2);
            using (Pen w = new Pen(Color.White, 2f))
            {
                g.DrawEllipse(w, p.X - r, p.Y - r, r * 2, r * 2);
                if (x) { g.DrawLine(w, p.X - 4, p.Y - 4, p.X + 4, p.Y + 4); g.DrawLine(w, p.X + 4, p.Y - 4, p.X - 4, p.Y + 4); }
                else { g.DrawArc(w, p.X - 5, p.Y - 5, 10, 10, 200, 250); }
            }
        }

        static float Dist(PointF a, PointF b) { float dx = a.X - b.X, dy = a.Y - b.Y; return (float)Math.Sqrt(dx * dx + dy * dy); }

        // 0 tidak kena, 1 badan layer, 2 pegangan ukuran/putar, 3 tombol hapus
        int HitSelected(Point p)
        {
            if (selL == null || prevRender == null) return 0;
            RectangleF d = Disp(prevRender);
            RectangleF b = StudioFx.Bounds(selL, d);
            if (Dist(p, StudioFx.ToScreen(selL, d, new PointF(b.Right, b.Bottom))) <= 13) return 2;
            if (Dist(p, StudioFx.ToScreen(selL, d, new PointF(b.Right, b.Top))) <= 13) return 3;
            if (b.Contains(StudioFx.ToLocal(selL, d, p))) return 1;
            return 0;
        }

        Layer HitLayer(Point p)
        {
            if (prevRender == null) return null;
            RectangleF d = Disp(prevRender);
            for (int i = layers.Count - 1; i >= 0; i--)
                if (StudioFx.Bounds(layers[i], d).Contains(StudioFx.ToLocal(layers[i], d, p))) return layers[i];
            return null;
        }

        void OnViewDown(object sender, MouseEventArgs e)
        {
            view.Focus();
            if (prevRender == null || e.Button != MouseButtons.Left) return;
            RectangleF d = Disp(prevRender);
            if (picking)
            {
                float cx = (e.X - d.X) / d.Width * prevRender.Width, cy = (e.Y - d.Y) / d.Height * prevRender.Height;
                int px = (int)(cx - prevPhotoRect.X), py = (int)(cy - prevPhotoRect.Y);
                if (px >= 0 && py >= 0 && px < prevBase.Width && py < prevBase.Height)
                {
                    bg.Key = prevBase.GetPixel(px, py);
                    bg.Auto = false;
                    picking = false; status = ""; view.Cursor = Cursors.Default;
                    UpdateKeySwatch();
                    BgOn();
                }
                view.Invalidate();
                return;
            }
            int h = HitSelected(e.Location);
            if (h == 3) { DeleteSel(); return; }
            if (h == 0)
            {
                Layer l = HitLayer(e.Location);
                if (l == null) { SelectLayer(null); return; }
                SelectLayer(l);
                h = 1;
            }
            dragStart = e.Location;
            startCx = selL.Cx; startCy = selL.Cy; startSize = selL.Size; startRot = selL.Rot;
            PointF c = new PointF(d.X + selL.Cx * d.Width, d.Y + selL.Cy * d.Height);
            startDist = Math.Max(4f, Dist(e.Location, c));
            startAng = (float)Math.Atan2(e.Y - c.Y, e.X - c.X);
            dragMode = h == 2 ? 2 : 1;
        }

        void OnViewMove(object sender, MouseEventArgs e)
        {
            if (prevRender == null) return;
            RectangleF d = Disp(prevRender);
            if (dragMode == 1 && selL != null)
            {
                float nx = startCx + (e.X - dragStart.X) / d.Width, ny = startCy + (e.Y - dragStart.Y) / d.Height;
                snapX = Math.Abs(nx - 0.5f) < 0.012f; snapY = Math.Abs(ny - 0.5f) < 0.012f;
                if (snapX) nx = 0.5f;
                if (snapY) ny = 0.5f;
                selL.Cx = Math.Max(-0.2f, Math.Min(1.2f, nx));
                selL.Cy = Math.Max(-0.2f, Math.Min(1.2f, ny));
                view.Invalidate();
                return;
            }
            if (dragMode == 2 && selL != null)
            {
                PointF c = new PointF(d.X + selL.Cx * d.Width, d.Y + selL.Cy * d.Height);
                float dist = Math.Max(2f, Dist(e.Location, c));
                float ang = (float)Math.Atan2(e.Y - c.Y, e.X - c.X);
                selL.Size = Math.Max(0.02f, Math.Min(3f, startSize * dist / startDist));
                float rot = startRot + (float)((ang - startAng) * 180 / Math.PI);
                while (rot > 180) rot -= 360; while (rot < -180) rot += 360;
                for (int k = -180; k <= 180; k += 90) if (Math.Abs(rot - k) < 4) rot = k;
                selL.Rot = rot;
                selL.Changed();
                view.Invalidate();
                return;
            }
            if (picking) return;
            int h = HitSelected(e.Location);
            Cursor cur = Cursors.Default;
            if (h == 2) cur = Cursors.SizeNWSE;
            else if (h == 3) cur = Cursors.Hand;
            else if (h == 1 || HitLayer(e.Location) != null) cur = Cursors.SizeAll;
            if (view.Cursor != cur) view.Cursor = cur;
        }

        void OnViewUp(object sender, MouseEventArgs e)
        {
            if (dragMode != 0) { dragMode = 0; snapX = snapY = false; SyncProps(); view.Invalidate(); }
        }

        void OnViewWheel(object sender, MouseEventArgs e)
        {
            if (selL == null) return;
            selL.Size = Math.Max(0.02f, Math.Min(3f, selL.Size * (e.Delta > 0 ? 1.08f : 1f / 1.08f)));
            selL.Changed();
            SyncProps();
            view.Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            bool typing = ActiveControl is TextBox || ActiveControl is ComboBox;
            if (keyData == Keys.Escape)
            {
                if (picking) { picking = false; status = ""; view.Cursor = Cursors.Default; view.Invalidate(); return true; }
                if (selL != null) { SelectLayer(null); view.Focus(); return true; }
            }
            if (!typing && selL != null)
            {
                float st = 0.002f;
                switch (keyData)
                {
                    case Keys.Delete: DeleteSel(); return true;
                    case Keys.Control | Keys.D: DuplicateSel(); return true;
                    case Keys.Left: selL.Cx -= st; view.Invalidate(); return true;
                    case Keys.Right: selL.Cx += st; view.Invalidate(); return true;
                    case Keys.Up: selL.Cy -= st; view.Invalidate(); return true;
                    case Keys.Down: selL.Cy += st; view.Invalidate(); return true;
                    case Keys.Shift | Keys.Left: selL.Cx -= st * 5; view.Invalidate(); return true;
                    case Keys.Shift | Keys.Right: selL.Cx += st * 5; view.Invalidate(); return true;
                    case Keys.Shift | Keys.Up: selL.Cy -= st * 5; view.Invalidate(); return true;
                    case Keys.Shift | Keys.Down: selL.Cy += st * 5; view.Invalidate(); return true;
                }
            }
            if (keyData == (Keys.Control | Keys.Enter)) { Finish(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            renderTimer.Stop();
            renderTimer.Dispose();
            foreach (Layer l in layers) l.DisposeAll();
            layers.Clear();
            foreach (Bitmap b in thumbs) b.Dispose();
            thumbs.Clear();
            if (prevRender != null) prevRender.Dispose();
            if (prevBase != null) prevBase.Dispose();
            if (fullBase != null) fullBase.Dispose();
            if (thumbBase != null) thumbBase.Dispose();
            base.OnFormClosed(e);
        }
    }
}
