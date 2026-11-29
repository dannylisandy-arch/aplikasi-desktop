using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Windows.Forms;

namespace GaleriPro
{
    class PhotoSize
    {
        public string Name;
        public float W, H; // mm (potret)
        public PhotoSize(string n, float w, float h) { Name = n; W = w; H = h; }
        public override string ToString() { return Name; }
    }

    class PaperItem
    {
        public PaperSize Size;
        public PaperItem(PaperSize s) { Size = s; }
        public override string ToString()
        {
            return Size.PaperName + "  (" + Math.Round(Size.Width * 0.254) + " x " + Math.Round(Size.Height * 0.254) + " mm)";
        }
    }

    class PrintCell
    {
        public int Item;
        public RectangleF Rect; // 1/100 inci, koordinat halaman
    }

    // Jendela Print dengan preview: print biasa & ukuran foto (pas foto, 2R-10R)
    class PrintForm : DarkDialog
    {
        List<string> files;
        Bitmap overrideImg; // gambar yang sedang diedit di viewer (belum disimpan)
        Dictionary<int, Bitmap> previewCache = new Dictionary<int, Bitmap>();
        PrintDocument doc = new PrintDocument();
        List<List<PrintCell>> pages = new List<List<PrintCell>>();
        int pageIndex;
        string layoutError;

        PrintPreviewControl ppc;
        Panel side;
        ComboBox cboPrinter, cboPaper, cboOrient, cboFitNormal, cboPhoto;
        RadioButton rbNormal, rbPhoto;
        NumericUpDown numCopies, numMargin, numPerPhoto, numCustW, numCustH;
        CheckBox chkFillPage, chkCut, chkRotate, chkGray, chkCaption, chkPhotoFill;
        Label lblPage, lblInfo, lblCust;
        Button btnPrint, btnPrev, btnNext;
        System.Windows.Forms.Timer refresh;
        bool loading = true;

        static readonly PhotoSize[] Sizes = {
            new PhotoSize("Pas foto 2 x 3 cm", 20, 30),
            new PhotoSize("Pas foto 3 x 4 cm", 30, 40),
            new PhotoSize("Pas foto 4 x 6 cm", 40, 60),
            new PhotoSize("2R  (6 x 9 cm)", 60, 90),
            new PhotoSize("3R  (8,9 x 12,7 cm)", 89, 127),
            new PhotoSize("4R  (10,2 x 15,2 cm)", 102, 152),
            new PhotoSize("5R  (12,7 x 17,8 cm)", 127, 178),
            new PhotoSize("6R  (15,2 x 20,3 cm)", 152, 203),
            new PhotoSize("8R  (20,3 x 25,4 cm)", 203, 254),
            new PhotoSize("10R (25,4 x 30,5 cm)", 254, 305),
            new PhotoSize("Ukuran kustom...", 0, 0)
        };

        public PrintForm(List<string> files, Bitmap overrideFirst) : base("Print", 1000, 660)
        {
            this.files = files;
            if (overrideFirst != null) overrideImg = ImageUtil.Clone32(overrideFirst);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(860, 600);
            StartPosition = FormStartPosition.CenterParent;

            side = new Panel();
            side.Dock = DockStyle.Right;
            side.Width = 330;
            side.BackColor = Theme.Panel;
            side.AutoScroll = true;

            ppc = new PrintPreviewControl();
            ppc.Dock = DockStyle.Fill;
            ppc.AutoZoom = true;
            ppc.BackColor = Color.FromArgb(28, 29, 33);
            ppc.UseAntiAlias = true;
            ppc.Document = doc;
            ppc.StartPageChanged += delegate { UpdatePageLabel(); };

            int y = 10;
            Lbl("Printer", 12, y); y += 20;
            cboPrinter = Combo(12, y, 300); y += 30;
            foreach (string p in PrinterSettings.InstalledPrinters) cboPrinter.Items.Add(p);
            Lbl("Kertas", 12, y); y += 20;
            cboPaper = Combo(12, y, 300); y += 30;
            Lbl("Arah kertas", 12, y + 4);
            cboOrient = Combo(100, y, 110);
            cboOrient.Items.AddRange(new object[] { "Potret", "Lanskap" });
            Lbl("Salinan", 220, y + 4);
            numCopies = Num(1, 999, 1, 272, y, 40); side.Controls.Add(numCopies); y += 34;

            rbNormal = new RadioButton(); rbNormal.Text = "Print biasa (1 foto per halaman)";
            rbNormal.Location = new Point(12, y); rbNormal.Width = 300; rbNormal.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            side.Controls.Add(rbNormal); y += 26;
            Lbl("Tata letak", 32, y + 4);
            cboFitNormal = Combo(110, y, 202);
            cboFitNormal.Items.AddRange(new object[] { "Pas halaman (foto utuh)", "Isi penuh (sedikit terpotong)" });
            y += 30;
            chkCaption = Chk("Tulis nama file di bawah foto", 32, y); y += 30;

            rbPhoto = new RadioButton(); rbPhoto.Text = "Ukuran foto (pas foto / cetak foto)";
            rbPhoto.Location = new Point(12, y); rbPhoto.Width = 300; rbPhoto.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            side.Controls.Add(rbPhoto); y += 26;
            Lbl("Ukuran", 32, y + 4);
            cboPhoto = Combo(110, y, 202);
            foreach (PhotoSize s in Sizes) cboPhoto.Items.Add(s);
            y += 30;
            lblCust = Lbl("Kustom (mm)", 32, y + 4);
            numCustW = Num(5, 600, 50, 120, y, 60); side.Controls.Add(numCustW);
            Lbl("x", 186, y + 4);
            numCustH = Num(5, 600, 70, 200, y, 60); side.Controls.Add(numCustH);
            y += 30;
            Lbl("Jumlah per foto", 32, y + 4);
            numPerPhoto = Num(1, 500, 4, 140, y, 60); side.Controls.Add(numPerPhoto);
            chkFillPage = Chk("Penuhi halaman", 208, y + 2); chkFillPage.Width = 110;
            y += 30;
            chkPhotoFill = Chk("Isi penuh kotak (potong rapi seperti studio)", 32, y); y += 24;
            chkCut = Chk("Garis potong", 32, y); y += 30;

            Lbl("Margin (mm)", 12, y + 4);
            numMargin = Num(0, 50, 10, 100, y, 56); side.Controls.Add(numMargin); y += 30;
            chkRotate = Chk("Putar otomatis agar lebih besar", 12, y); y += 24;
            chkGray = Chk("Hitam putih (hemat tinta)", 12, y); y += 30;

            lblInfo = Lbl("", 12, y); lblInfo.Size = new Size(300, 36); lblInfo.ForeColor = Theme.Dim; y += 40;

            btnPrev = SideBtn("<", 12, y, 34);
            btnPrev.Click += delegate { if (ppc.StartPage > 0) ppc.StartPage--; };
            lblPage = Lbl("Halaman 1 / 1", 52, y + 6); lblPage.Width = 150; lblPage.TextAlign = ContentAlignment.TopCenter;
            btnNext = SideBtn(">", 206, y, 34);
            btnNext.Click += delegate { if (ppc.StartPage < pages.Count - 1) ppc.StartPage++; };
            y += 38;
            btnPrint = SideBtn("Print", 12, y, 146);
            btnPrint.Height = 34;
            btnPrint.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnPrint.Click += delegate { DoPrint(); };
            Button cancel = SideBtn("Tutup", 166, y, 146);
            cancel.Height = 34;
            cancel.Click += delegate { Close(); };
            CancelButton = cancel;
            y += 44;
            Label foot = Lbl(AppInfo.Title + "  |  " + AppInfo.Credit, 12, y); foot.ForeColor = Theme.Dim; foot.Width = 300;

            Controls.Add(ppc);
            Controls.Add(side);

            refresh = new System.Windows.Forms.Timer();
            refresh.Interval = 250;
            refresh.Tick += delegate { refresh.Stop(); Recompute(); };

            doc.BeginPrint += OnBeginPrint;
            doc.PrintPage += OnPrintPage;
            doc.DocumentName = AppInfo.Name + " - " + (files.Count == 1 ? Path.GetFileName(files[0]) : files.Count + " foto");

            LoadSettings();
            Finish();
            btnPrint.BackColor = Theme.Accent; btnPrint.ForeColor = Color.White;
            loading = false;
            HookChanges(side);
            rbPhoto.CheckedChanged += delegate
            {
                if (loading) return;
                bool ph = rbPhoto.Checked;
                loading = true;
                numMargin.Value = Math.Max(0, Math.Min(50, Db.GetSettingInt(ph ? "PrintMarginPhoto" : "PrintMargin", ph ? 5 : 10)));
                loading = false;
                Changed();
            };
            cboPrinter.SelectedIndexChanged += delegate { FillPapers(); };
            Shown += delegate { Recompute(); };
            FormClosed += delegate
            {
                refresh.Stop();
                foreach (Bitmap b in previewCache.Values) b.Dispose();
                previewCache.Clear();
                if (overrideImg != null) overrideImg.Dispose();
                doc.Dispose();
            };
        }

        // ---------- pembuat kontrol ----------
        Label Lbl(string t, int x, int y)
        {
            Label l = new Label(); l.Text = t; l.Location = new Point(x, y); l.AutoSize = true; l.ForeColor = Theme.Text;
            side.Controls.Add(l); return l;
        }

        ComboBox Combo(int x, int y, int w)
        {
            ComboBox c = new ComboBox(); c.DropDownStyle = ComboBoxStyle.DropDownList; c.Location = new Point(x, y); c.Width = w;
            c.MaxDropDownItems = 16;
            side.Controls.Add(c); return c;
        }

        CheckBox Chk(string t, int x, int y)
        {
            CheckBox c = new CheckBox(); c.Text = t; c.Location = new Point(x, y); c.Width = 290; c.ForeColor = Theme.Text;
            side.Controls.Add(c); return c;
        }

        Button SideBtn(string t, int x, int y, int w)
        {
            Button b = new Button(); b.Text = t; b.Location = new Point(x, y); b.Size = new Size(w, 28);
            side.Controls.Add(b); return b;
        }

        void HookChanges(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is ComboBox && c != cboPrinter) ((ComboBox)c).SelectedIndexChanged += delegate { Changed(); };
                else if (c is NumericUpDown) ((NumericUpDown)c).ValueChanged += delegate { Changed(); };
                else if (c is CheckBox) ((CheckBox)c).CheckedChanged += delegate { Changed(); };
                else if (c is RadioButton) ((RadioButton)c).CheckedChanged += delegate { Changed(); };
            }
        }

        void Changed()
        {
            if (loading) return;
            UpdateEnabled();
            refresh.Stop(); refresh.Start();
        }

        void UpdateEnabled()
        {
            bool photo = rbPhoto.Checked;
            cboFitNormal.Enabled = !photo; chkCaption.Enabled = !photo;
            cboPhoto.Enabled = photo; numPerPhoto.Enabled = photo && !chkFillPage.Checked; chkFillPage.Enabled = photo;
            chkCut.Enabled = photo; chkPhotoFill.Enabled = photo;
            bool cust = photo && cboPhoto.SelectedIndex == Sizes.Length - 1;
            numCustW.Enabled = cust; numCustH.Enabled = cust; lblCust.Enabled = cust;
        }

        // ---------- pengaturan ----------
        void LoadSettings()
        {
            string printer = Db.GetSetting("PrintPrinter", "");
            string def = "";
            try { def = new PrinterSettings().PrinterName; } catch { }
            int pi = cboPrinter.Items.IndexOf(printer.Length > 0 ? printer : def);
            if (pi < 0) pi = cboPrinter.Items.IndexOf(def);
            if (cboPrinter.Items.Count > 0) cboPrinter.SelectedIndex = pi >= 0 ? pi : 0;
            FillPapers();
            cboOrient.SelectedIndex = Db.GetSetting("PrintLandscape", "0") == "1" ? 1 : 0;
            bool photo = Db.GetSetting("PrintMode", "normal") == "photo";
            rbPhoto.Checked = photo; rbNormal.Checked = !photo;
            cboFitNormal.SelectedIndex = Db.GetSetting("PrintFill", "0") == "1" ? 1 : 0;
            int ps = Db.GetSettingInt("PrintPhotoSize", 1);
            cboPhoto.SelectedIndex = Math.Max(0, Math.Min(Sizes.Length - 1, ps));
            numCustW.Value = Math.Max(5, Math.Min(600, Db.GetSettingInt("PrintCustW", 50)));
            numCustH.Value = Math.Max(5, Math.Min(600, Db.GetSettingInt("PrintCustH", 70)));
            numPerPhoto.Value = Math.Max(1, Math.Min(500, Db.GetSettingInt("PrintPerPhoto", 4)));
            chkFillPage.Checked = Db.GetSetting("PrintFillPage", "0") == "1";
            chkPhotoFill.Checked = Db.GetSetting("PrintPhotoFill", "1") == "1";
            chkCut.Checked = Db.GetSetting("PrintCut", "1") == "1";
            numMargin.Value = Math.Max(0, Math.Min(50, Db.GetSettingInt(photo ? "PrintMarginPhoto" : "PrintMargin", photo ? 5 : 10)));
            chkRotate.Checked = Db.GetSetting("PrintRotate", "1") == "1";
            chkGray.Checked = Db.GetSetting("PrintGray", "0") == "1";
            chkCaption.Checked = Db.GetSetting("PrintCaption", "0") == "1";
            UpdateEnabled();
        }

        void SaveSettings()
        {
            if (cboPrinter.SelectedItem != null) Db.SetSetting("PrintPrinter", cboPrinter.SelectedItem.ToString());
            PaperItem pp = cboPaper.SelectedItem as PaperItem;
            if (pp != null) Db.SetSetting("PrintPaper", pp.Size.PaperName);
            Db.SetSetting("PrintLandscape", cboOrient.SelectedIndex == 1 ? "1" : "0");
            Db.SetSetting("PrintMode", rbPhoto.Checked ? "photo" : "normal");
            Db.SetSetting("PrintFill", cboFitNormal.SelectedIndex == 1 ? "1" : "0");
            Db.SetSetting("PrintPhotoSize", cboPhoto.SelectedIndex.ToString());
            Db.SetSetting("PrintCustW", ((int)numCustW.Value).ToString());
            Db.SetSetting("PrintCustH", ((int)numCustH.Value).ToString());
            Db.SetSetting("PrintPerPhoto", ((int)numPerPhoto.Value).ToString());
            Db.SetSetting("PrintFillPage", chkFillPage.Checked ? "1" : "0");
            Db.SetSetting("PrintPhotoFill", chkPhotoFill.Checked ? "1" : "0");
            Db.SetSetting("PrintCut", chkCut.Checked ? "1" : "0");
            Db.SetSetting(rbPhoto.Checked ? "PrintMarginPhoto" : "PrintMargin", ((int)numMargin.Value).ToString());
            Db.SetSetting("PrintRotate", chkRotate.Checked ? "1" : "0");
            Db.SetSetting("PrintGray", chkGray.Checked ? "1" : "0");
            Db.SetSetting("PrintCaption", chkCaption.Checked ? "1" : "0");
            Db.SaveSettings();
        }

        void FillPapers()
        {
            bool old = loading; loading = true;
            cboPaper.Items.Clear();
            try
            {
                if (cboPrinter.SelectedItem != null) doc.PrinterSettings.PrinterName = cboPrinter.SelectedItem.ToString();
                if (doc.PrinterSettings.IsValid)
                {
                    string want = Db.GetSetting("PrintPaper", "A4");
                    int sel = -1, a4 = -1;
                    foreach (PaperSize s in doc.PrinterSettings.PaperSizes)
                    {
                        if (s.Width <= 0 || s.Height <= 0) continue;
                        int i = cboPaper.Items.Add(new PaperItem(s));
                        if (sel < 0 && string.Equals(s.PaperName, want, StringComparison.OrdinalIgnoreCase)) sel = i;
                        if (a4 < 0 && s.Kind == PaperKind.A4) a4 = i;
                    }
                    if (cboPaper.Items.Count > 0) cboPaper.SelectedIndex = sel >= 0 ? sel : (a4 >= 0 ? a4 : 0);
                }
            }
            catch { }
            loading = old;
            if (!loading) Changed();
        }

        // ---------- tata letak ----------
        static float MmToHi(double mm) { return (float)(mm / 25.4 * 100.0); }

        void Recompute()
        {
            if (IsDisposed) return;
            UpdateEnabled();
            try { ppc.InvalidatePreview(); } catch { }
        }

        void ApplyPageSettings()
        {
            PaperItem pp = cboPaper.SelectedItem as PaperItem;
            if (pp != null) doc.DefaultPageSettings.PaperSize = pp.Size;
            doc.DefaultPageSettings.Landscape = cboOrient.SelectedIndex == 1;
            doc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
            doc.PrinterSettings.Copies = (short)Math.Max(1, Math.Min(999, (int)numCopies.Value));
            doc.PrinterSettings.Collate = true;
        }

        SizeF PageSize()
        {
            PaperSize ps = doc.DefaultPageSettings.PaperSize;
            float w = ps.Width, h = ps.Height;
            if (doc.DefaultPageSettings.Landscape) { float t = w; w = h; h = t; }
            return new SizeF(w, h);
        }

        void BuildLayout()
        {
            pages.Clear();
            layoutError = null;
            SizeF page = PageSize();
            float m = MmToHi((double)numMargin.Value);
            RectangleF area = new RectangleF(m, m, page.Width - 2 * m, page.Height - 2 * m);
            if (area.Width < 20 || area.Height < 20) { layoutError = "Margin terlalu besar untuk kertas ini."; return; }

            if (!rbPhoto.Checked)
            {
                for (int i = 0; i < files.Count; i++)
                {
                    PrintCell c = new PrintCell(); c.Item = i; c.Rect = area;
                    List<PrintCell> pg = new List<PrintCell>(); pg.Add(c);
                    pages.Add(pg);
                }
                return;
            }

            float cw, ch;
            PhotoSize sz = cboPhoto.SelectedItem as PhotoSize;
            if (sz == null || sz.W <= 0) { cw = MmToHi((double)numCustW.Value); ch = MmToHi((double)numCustH.Value); }
            else { cw = MmToHi(sz.W); ch = MmToHi(sz.H); }
            float gap = chkCut.Checked ? MmToHi(2) : MmToHi(1);
            int colsA = (int)Math.Floor((area.Width + gap) / (cw + gap)), rowsA = (int)Math.Floor((area.Height + gap) / (ch + gap));
            int colsB = (int)Math.Floor((area.Width + gap) / (ch + gap)), rowsB = (int)Math.Floor((area.Height + gap) / (cw + gap));
            int nA = Math.Max(0, colsA) * Math.Max(0, rowsA), nB = Math.Max(0, colsB) * Math.Max(0, rowsB);
            if (nA == 0 && nB == 0)
            {
                layoutError = "Ukuran foto lebih besar dari kertas. Pilih kertas lebih besar, ubah arah kertas, atau kecilkan margin.";
                return;
            }
            bool swap = nB > nA;
            int cols = swap ? colsB : colsA, rows = swap ? rowsB : rowsA;
            float w = swap ? ch : cw, h = swap ? cw : ch;
            float totalW = cols * w + (cols - 1) * gap, totalH = rows * h + (rows - 1) * gap;
            float x0 = area.X + (area.Width - totalW) / 2, y0 = area.Y + (area.Height - totalH) / 2;
            int perPage = cols * rows;
            int copies = chkFillPage.Checked ? perPage : (int)numPerPhoto.Value;

            List<int> seq = new List<int>();
            for (int i = 0; i < files.Count; i++) for (int k = 0; k < copies; k++) seq.Add(i);
            List<PrintCell> cur = null;
            for (int s = 0; s < seq.Count; s++)
            {
                int slot = s % perPage;
                if (slot == 0) { cur = new List<PrintCell>(); pages.Add(cur); }
                int r = slot / cols, c = slot % cols;
                PrintCell cell = new PrintCell();
                cell.Item = seq[s];
                cell.Rect = new RectangleF(x0 + c * (w + gap), y0 + r * (h + gap), w, h);
                cur.Add(cell);
            }
        }

        void OnBeginPrint(object sender, PrintEventArgs e)
        {
            ApplyPageSettings();
            BuildLayout();
            pageIndex = 0;
            if (layoutError != null || pages.Count == 0)
            {
                if (!doc.PrintController.IsPreview) e.Cancel = true;
            }
            BeginInvoke(new MethodInvoker(UpdateInfo));
        }

        void UpdateInfo()
        {
            if (IsDisposed) return;
            if (layoutError != null)
            {
                lblInfo.Text = layoutError; lblInfo.ForeColor = Color.FromArgb(255, 110, 90);
                btnPrint.Enabled = false;
            }
            else
            {
                string t = files.Count + " foto  ->  " + pages.Count + " halaman";
                if (rbPhoto.Checked && pages.Count > 0) t += "  (" + pages[0].Count + " foto per halaman)";
                if (numCopies.Value > 1) t += "  x " + numCopies.Value + " salinan";
                lblInfo.Text = t; lblInfo.ForeColor = Theme.Dim;
                btnPrint.Enabled = pages.Count > 0;
            }
            if (ppc.StartPage > Math.Max(0, pages.Count - 1)) ppc.StartPage = Math.Max(0, pages.Count - 1);
            UpdatePageLabel();
        }

        void UpdatePageLabel()
        {
            int n = Math.Max(1, pages.Count);
            lblPage.Text = "Halaman " + Math.Min(n, ppc.StartPage + 1) + " / " + n;
            btnPrev.Enabled = ppc.StartPage > 0;
            btnNext.Enabled = ppc.StartPage < pages.Count - 1;
        }

        Bitmap GetImage(int item, bool forPrint)
        {
            if (item == 0 && overrideImg != null) return ImageUtil.Clone32(overrideImg);
            if (forPrint)
            {
                try { return ImageUtil.Load(files[item]); } catch { return null; }
            }
            Bitmap b;
            if (!previewCache.TryGetValue(item, out b))
            {
                b = ImageUtil.MakePreview(files[item], 1400, 1400);
                if (b == null) return null;
                previewCache[item] = b;
                if (previewCache.Count > 40)
                {
                    foreach (int k in new List<int>(previewCache.Keys))
                        if (k != item) { previewCache[k].Dispose(); previewCache.Remove(k); break; }
                }
            }
            return ImageUtil.Clone32(b);
        }

        void OnPrintPage(object sender, PrintPageEventArgs e)
        {
            Graphics g = e.Graphics;
            if (layoutError != null || pageIndex >= pages.Count)
            {
                if (layoutError != null)
                    using (Font f = new Font("Segoe UI", 14f))
                        g.DrawString(layoutError, f, Brushes.Firebrick, new RectangleF(50, 50, e.PageBounds.Width - 100, 300));
                e.HasMorePages = false;
                return;
            }
            bool preview = doc.PrintController.IsPreview;
            if (!preview) g.TranslateTransform(-e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool photo = rbPhoto.Checked;
            bool fill = photo ? chkPhotoFill.Checked : cboFitNormal.SelectedIndex == 1;
            int lastItem = -1;
            Bitmap img = null;
            try
            {
                foreach (PrintCell c in pages[pageIndex])
                {
                    if (c.Item != lastItem)
                    {
                        if (img != null) img.Dispose();
                        img = GetImage(c.Item, !preview);
                        lastItem = c.Item;
                        if (img != null && chkRotate.Checked)
                        {
                            bool imgLand = img.Width > img.Height, cellLand = c.Rect.Width > c.Rect.Height;
                            if (img.Width != img.Height && imgLand != cellLand) img.RotateFlip(RotateFlipType.Rotate90FlipNone);
                        }
                    }
                    RectangleF r = c.Rect;
                    if (!photo && chkCaption.Checked)
                    {
                        float capH = 28;
                        using (Font f = new Font("Segoe UI", 9f))
                        using (StringFormat sf = new StringFormat())
                        {
                            sf.Alignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter;
                            g.DrawString(Path.GetFileName(files[c.Item]), f, Brushes.Black, new RectangleF(r.X, r.Bottom - capH + 6, r.Width, capH), sf);
                        }
                        r = new RectangleF(r.X, r.Y, r.Width, r.Height - capH);
                    }
                    if (img != null) DrawPhoto(g, img, r, fill, chkGray.Checked);
                    else g.DrawString("Gagal membaca foto", SystemFonts.DefaultFont, Brushes.Red, r.Location);
                    if (photo && chkCut.Checked)
                    {
                        using (Pen p = new Pen(Color.FromArgb(150, 150, 150), 0))
                        {
                            p.DashStyle = DashStyle.Dash;
                            RectangleF cr = c.Rect;
                            cr.Inflate(MmToHi(0.6), MmToHi(0.6));
                            g.DrawRectangle(p, cr.X, cr.Y, cr.Width, cr.Height);
                        }
                    }
                }
            }
            finally { if (img != null) img.Dispose(); }
            pageIndex++;
            e.HasMorePages = pageIndex < pages.Count;
        }

        static void DrawPhoto(Graphics g, Bitmap img, RectangleF r, bool fill, bool gray)
        {
            float iw = img.Width, ih = img.Height;
            RectangleF src = new RectangleF(0, 0, iw, ih), dst;
            if (fill)
            {
                float ra = r.Width / r.Height, ia = iw / ih;
                if (ia > ra) { float nw = ih * ra; src = new RectangleF((iw - nw) / 2, 0, nw, ih); }
                else { float nh = iw / ra; src = new RectangleF(0, (ih - nh) / 2, iw, nh); }
                dst = r;
            }
            else
            {
                float s = Math.Min(r.Width / iw, r.Height / ih);
                float w = iw * s, h = ih * s;
                dst = new RectangleF(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
            }
            using (ImageAttributes ia2 = new ImageAttributes())
            {
                ia2.SetWrapMode(WrapMode.TileFlipXY);
                if (gray)
                {
                    float[][] m = {
                        new float[] { 0.299f, 0.299f, 0.299f, 0, 0 }, new float[] { 0.587f, 0.587f, 0.587f, 0, 0 },
                        new float[] { 0.114f, 0.114f, 0.114f, 0, 0 }, new float[] { 0, 0, 0, 1, 0 }, new float[] { 0, 0, 0, 0, 1 } };
                    ia2.SetColorMatrix(new ColorMatrix(m));
                }
                PointF[] dp = { new PointF(dst.Left, dst.Top), new PointF(dst.Right, dst.Top), new PointF(dst.Left, dst.Bottom) };
                g.DrawImage(img, dp, src, GraphicsUnit.Pixel, ia2);
            }
        }

        void DoPrint()
        {
            if (cboPrinter.Items.Count == 0)
            {
                MessageBox.Show(this, "Belum ada printer terpasang di Windows.", AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!doc.PrinterSettings.IsValid)
            {
                MessageBox.Show(this, "Printer tidak valid / tidak terhubung.", AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (layoutError != null) { MessageBox.Show(this, layoutError, AppInfo.Title); return; }
            SaveSettings();
            Cursor = Cursors.WaitCursor;
            try
            {
                ApplyPageSettings();
                doc.Print();
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Gagal mencetak: " + ex.Message, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { if (!IsDisposed) Cursor = Cursors.Default; }
        }
    }
}
