using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace GaleriPro
{
    // Kolase foto (ala CapCut): 2-9 foto, pilihan tata letak, rasio, jarak, sudut bulat, warna latar.
    class CollageForm : Form
    {
        class Cell { public int Img; public float Fx = 0.5f, Fy = 0.5f, Zoom = 1f; }

        public string ResultPath;

        List<string> files;
        List<Bitmap> prev = new List<Bitmap>();
        List<Cell> cells = new List<Cell>();
        List<List<RectangleF>> layouts = new List<List<RectangleF>>();
        int curLayout;
        float ratio = 1f;
        int gap = 14, radius = 0, outLong = 2048;
        Color back = Color.White;

        BufferedPanel view;
        List<Button> layoutBtns = new List<Button>(), ratioBtns = new List<Button>();
        List<Bitmap> thumbs = new List<Bitmap>();
        int swapSel = -1, downCell = -1;
        Point downPt;
        bool moved;
        float downFx, downFy;

        public CollageForm(List<string> paths)
        {
            files = new List<string>(paths);
            if (files.Count > 9) files.RemoveRange(9, files.Count - 9);
            Text = "Kolase Foto - " + AppInfo.Title;
            Font = new Font("Segoe UI", 9f);
            BackColor = Theme.Back; ForeColor = Theme.Text;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(900, 640);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(1180, wa.Width - 40), Math.Min(820, wa.Height - 40));
            HandleCreated += delegate { Icons.DarkTitleBar(this); };

            for (int i = 0; i < files.Count; i++)
            {
                Bitmap b = ImageUtil.MakePreview(files[i], 1200, 1200);
                if (b == null) { b = new Bitmap(64, 64); using (Graphics g = Graphics.FromImage(b)) g.Clear(Color.Gray); }
                prev.Add(b);
                Cell c = new Cell(); c.Img = i;
                cells.Add(c);
            }
            BuildLayouts(files.Count);
            BuildUi();
        }

        // ================== Tata letak ==================
        static int[] Balanced(int n, int groups)
        {
            groups = Math.Max(1, Math.Min(n, groups));
            int[] r = new int[groups];
            for (int i = 0; i < n; i++) r[i % groups]++;
            Array.Reverse(r);
            return r;
        }

        static List<RectangleF> Rows(int[] counts)
        {
            List<RectangleF> l = new List<RectangleF>();
            float h = 1f / counts.Length;
            for (int r = 0; r < counts.Length; r++)
                for (int c = 0; c < counts[r]; c++)
                    l.Add(new RectangleF(c / (float)counts[r], r * h, 1f / counts[r], h));
            return l;
        }

        static List<RectangleF> Cols(int[] counts)
        {
            List<RectangleF> l = new List<RectangleF>();
            foreach (RectangleF r in Rows(counts)) l.Add(new RectangleF(r.Y, r.X, r.Height, r.Width));
            return l;
        }

        static List<RectangleF> Map(List<RectangleF> src, RectangleF area)
        {
            List<RectangleF> l = new List<RectangleF>();
            foreach (RectangleF r in src) l.Add(new RectangleF(area.X + r.X * area.Width, area.Y + r.Y * area.Height, r.Width * area.Width, r.Height * area.Height));
            return l;
        }

        void BuildLayouts(int n)
        {
            layouts.Clear();
            if (n <= 1) { List<RectangleF> one = new List<RectangleF>(); one.Add(new RectangleF(0, 0, 1, 1)); layouts.Add(one); return; }
            int k = (int)Math.Ceiling(Math.Sqrt(n));
            layouts.Add(Rows(Balanced(n, k)));
            layouts.Add(Cols(Balanced(n, k)));
            if (n <= 4) { layouts.Add(Rows(new int[] { n })); layouts.Add(Cols(new int[] { n })); }
            if (n == 2)
            {
                List<RectangleF> a = new List<RectangleF>();
                a.Add(new RectangleF(0, 0, 0.62f, 1)); a.Add(new RectangleF(0.62f, 0, 0.38f, 1));
                layouts.Add(a);
            }
            if (n >= 3)
            {
                int rest = n - 1;
                List<RectangleF> bl = new List<RectangleF>();
                bl.Add(new RectangleF(0, 0, 0.6f, 1));
                bl.AddRange(Map(rest <= 3 ? Rows(Balanced(rest, rest)) : Rows(Balanced(rest, (int)Math.Ceiling(Math.Sqrt(rest)))), new RectangleF(0.6f, 0, 0.4f, 1)));
                layouts.Add(bl);
                List<RectangleF> bt = new List<RectangleF>();
                bt.Add(new RectangleF(0, 0, 1, 0.6f));
                bt.AddRange(Map(rest <= 4 ? Rows(new int[] { rest }) : Rows(Balanced(rest, 2)), new RectangleF(0, 0.6f, 1, 0.4f)));
                layouts.Add(bt);
                List<RectangleF> bc = new List<RectangleF>();
                bc.AddRange(Map(rest <= 3 ? Rows(Balanced(rest, rest)) : Rows(Balanced(rest, (rest + 1) / 2)), new RectangleF(0, 0, 0.4f, 1)));
                bc.Insert(0, new RectangleF(0.4f, 0, 0.6f, 1));
                layouts.Add(bc);
            }
            if (n == 6)
            {
                List<RectangleF> big = new List<RectangleF>();
                float t = 1f / 3f;
                big.Add(new RectangleF(0, 0, 2 * t, 2 * t));
                big.Add(new RectangleF(2 * t, 0, t, t)); big.Add(new RectangleF(2 * t, t, t, t));
                big.Add(new RectangleF(0, 2 * t, t, t)); big.Add(new RectangleF(t, 2 * t, t, t)); big.Add(new RectangleF(2 * t, 2 * t, t, t));
                layouts.Add(big);
            }
        }

        // ================== UI ==================
        void BuildUi()
        {
            SuspendLayout();
            view = new BufferedPanel();
            view.Dock = DockStyle.Fill;
            view.BackColor = Color.FromArgb(20, 21, 24);
            view.Paint += OnViewPaint;
            view.MouseDown += OnDown;
            view.MouseMove += OnMove;
            view.MouseUp += OnUp;
            view.MouseWheel += OnWheel;
            view.MouseEnter += delegate { view.Focus(); };

            Panel opt = new Panel();
            opt.Dock = DockStyle.Bottom; opt.Height = 196;
            opt.BackColor = Color.FromArgb(34, 36, 40);

            FlowLayoutPanel strip = new FlowLayoutPanel();
            strip.Dock = DockStyle.Top; strip.Height = 92;
            strip.WrapContents = false; strip.AutoScroll = true;
            strip.Padding = new Padding(6, 4, 6, 0);
            for (int i = 0; i < layouts.Count; i++)
            {
                int ii = i;
                Bitmap tb = LayoutThumb(layouts[i]);
                thumbs.Add(tb);
                Button b = new Button();
                b.Size = new Size(70, 70); b.Image = tb;
                b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 2;
                b.FlatAppearance.BorderColor = Theme.Panel;
                b.BackColor = Theme.Panel; b.Cursor = Cursors.Hand;
                b.Margin = new Padding(3);
                b.Click += delegate { curLayout = ii; MarkBorder(layoutBtns, ii); view.Invalidate(); };
                layoutBtns.Add(b);
                strip.Controls.Add(b);
            }
            MarkBorder(layoutBtns, 0);

            Panel row = new Panel();
            row.Dock = DockStyle.Fill;
            row.BackColor = opt.BackColor;
            Lbl(row, "Rasio", 10, 10, 50);
            string[] rn = { "1:1", "4:5", "3:4", "9:16", "16:9", "4:3" };
            float[] rv = { 1f, 0.8f, 0.75f, 9f / 16f, 16f / 9f, 4f / 3f };
            for (int i = 0; i < rn.Length; i++)
            {
                float r = rv[i]; int ii = i;
                Button b = Btn(row, rn[i], 64 + i * 60, 6, 56);
                b.Click += delegate { ratio = r; MarkFill(ratioBtns, ii); view.Invalidate(); };
                ratioBtns.Add(b);
            }
            MarkFill(ratioBtns, 0);
            Lbl(row, "Jarak", 440, 10, 44);
            TrackBar tg = Track(row, 484, 6, 150, 0, 60, gap);
            tg.ValueChanged += delegate { gap = tg.Value; view.Invalidate(); };
            Lbl(row, "Sudut", 644, 10, 44);
            TrackBar tr = Track(row, 688, 6, 150, 0, 80, radius);
            tr.ValueChanged += delegate { radius = tr.Value; view.Invalidate(); };

            Lbl(row, "Latar", 10, 50, 50);
            Panel sw = new Panel();
            sw.Location = new Point(64, 47); sw.Size = new Size(28, 26); sw.BackColor = back; sw.BorderStyle = BorderStyle.FixedSingle;
            row.Controls.Add(sw);
            Button col = Btn(row, "Pilih warna...", 98, 46, 110);
            col.Click += delegate
            {
                using (ColorDialog d = new ColorDialog())
                {
                    d.Color = back; d.FullOpen = true;
                    if (d.ShowDialog(this) == DialogResult.OK) { back = d.Color; sw.BackColor = back; view.Invalidate(); }
                }
            };
            Btn(row, "Putih", 214, 46, 60).Click += delegate { back = Color.White; sw.BackColor = back; view.Invalidate(); };
            Btn(row, "Hitam", 278, 46, 60).Click += delegate { back = Color.Black; sw.BackColor = back; view.Invalidate(); };
            Btn(row, "Acak urutan", 350, 46, 100).Click += delegate { Shuffle(); };
            Lbl(row, "Ukuran hasil", 470, 50, 84);
            ComboBox cbo = new ComboBox();
            cbo.DropDownStyle = ComboBoxStyle.DropDownList;
            cbo.Location = new Point(556, 47); cbo.Size = new Size(170, 24);
            cbo.BackColor = Theme.Panel2; cbo.ForeColor = Theme.Text;
            cbo.Items.AddRange(new object[] { "1080 px (medsos)", "2048 px", "3000 px (cetak)" });
            cbo.SelectedIndex = 1;
            cbo.SelectedIndexChanged += delegate { outLong = cbo.SelectedIndex == 0 ? 1080 : (cbo.SelectedIndex == 1 ? 2048 : 3000); };
            row.Controls.Add(cbo);
            Label hint = Lbl(row, "Klik satu foto lalu klik foto lain = tukar posisi.  Seret di dalam kotak = geser bagian foto.  Roda mouse = zoom foto.", 10, 82, 960);
            hint.ForeColor = Theme.Dim;

            opt.Controls.Add(row);
            opt.Controls.Add(strip);

            Panel top = new Panel();
            top.Dock = DockStyle.Top; top.Height = 48; top.BackColor = Theme.Panel;
            Label title = new Label();
            title.Text = "Kolase Foto  (" + files.Count + " foto)";
            title.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            title.AutoSize = true; title.Location = new Point(12, 10);
            top.Controls.Add(title);
            FlowLayoutPanel right = new FlowLayoutPanel();
            right.FlowDirection = FlowDirection.RightToLeft;
            right.Dock = DockStyle.Right; right.Width = 360; right.Padding = new Padding(0, 8, 8, 0);
            Button save = new Button();
            save.Text = "Simpan && Buka  ✔"; save.Size = new Size(150, 32);
            save.FlatStyle = FlatStyle.Flat; save.FlatAppearance.BorderSize = 0;
            save.BackColor = Theme.Accent; save.ForeColor = Color.White;
            save.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            save.Click += delegate { SaveCollage(); };
            Button cancel = new Button();
            cancel.Text = "Batal"; cancel.Size = new Size(80, 32);
            cancel.FlatStyle = FlatStyle.Flat; cancel.FlatAppearance.BorderColor = Theme.Dim;
            cancel.BackColor = Theme.Panel2; cancel.ForeColor = Theme.Text;
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Margin = new Padding(6, 0, 0, 0);
            right.Controls.Add(save); right.Controls.Add(cancel);
            top.Controls.Add(right);
            CancelButton = cancel;

            Controls.Add(view);
            Controls.Add(opt);
            Controls.Add(top);
            ResumeLayout(false);
        }

        Label Lbl(Control p, string text, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = text; l.Location = new Point(x, y); l.Size = new Size(w, 20);
            l.ForeColor = Theme.Text; l.AutoEllipsis = true;
            p.Controls.Add(l);
            return l;
        }

        Button Btn(Control p, string text, int x, int y, int w)
        {
            Button b = new Button();
            b.Text = text; b.Location = new Point(x, y); b.Size = new Size(w, 28);
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(70, 74, 80);
            b.BackColor = Theme.Panel2; b.ForeColor = Theme.Text; b.Cursor = Cursors.Hand;
            p.Controls.Add(b);
            return b;
        }

        TrackBar Track(Control p, int x, int y, int w, int min, int max, int val)
        {
            TrackBar t = new TrackBar();
            t.AutoSize = false; t.Location = new Point(x, y); t.Size = new Size(w, 28);
            t.Minimum = min; t.Maximum = max; t.Value = val; t.TickStyle = TickStyle.None;
            t.BackColor = p.BackColor;
            p.Controls.Add(t);
            return t;
        }

        static void MarkBorder(List<Button> l, int sel)
        {
            for (int i = 0; i < l.Count; i++) l[i].FlatAppearance.BorderColor = i == sel ? Theme.Accent : Theme.Panel;
        }

        static void MarkFill(List<Button> l, int sel)
        {
            for (int i = 0; i < l.Count; i++) { l[i].BackColor = i == sel ? Theme.Accent : Theme.Panel2; l[i].ForeColor = i == sel ? Color.White : Theme.Text; }
        }

        static Bitmap LayoutThumb(List<RectangleF> rects)
        {
            Bitmap b = new Bitmap(56, 56);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(230, 232, 235));
                using (SolidBrush br = new SolidBrush(Color.FromArgb(0, 130, 200)))
                    foreach (RectangleF r in rects)
                        g.FillRectangle(br, 3 + r.X * 50 + 1.5f, 3 + r.Y * 50 + 1.5f, r.Width * 50 - 3, r.Height * 50 - 3);
            }
            return b;
        }

        void Shuffle()
        {
            Random rnd = new Random();
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                int t = cells[i].Img; cells[i].Img = cells[j].Img; cells[j].Img = t;
            }
            foreach (Cell c in cells) { c.Fx = c.Fy = 0.5f; c.Zoom = 1f; }
            swapSel = -1;
            view.Invalidate();
        }

        // ================== Render ==================
        List<RectangleF> CellRects(float W, float H, float ox, float oy)
        {
            List<RectangleF> res = new List<RectangleF>();
            float gp = gap / 1000f * Math.Min(W, H);
            foreach (RectangleF r in layouts[curLayout])
            {
                float x = ox + gp + r.X * (W - gp), y = oy + gp + r.Y * (H - gp);
                float x2 = ox + r.Right * (W - gp), y2 = oy + r.Bottom * (H - gp);
                res.Add(new RectangleF(x, y, Math.Max(1, x2 - x), Math.Max(1, y2 - y)));
            }
            return res;
        }

        void Render(Graphics g, float W, float H, float ox, float oy, List<Bitmap> imgs)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (SolidBrush bb = new SolidBrush(back)) g.FillRectangle(bb, ox, oy, W, H);
            List<RectangleF> rects = CellRects(W, H, ox, oy);
            float rad = radius / 1000f * Math.Min(W, H);
            for (int i = 0; i < rects.Count && i < cells.Count; i++)
            {
                Cell c = cells[i];
                Bitmap img = imgs[c.Img];
                RectangleF cr = rects[i];
                float s = Math.Max(cr.Width / img.Width, cr.Height / img.Height) * c.Zoom;
                float dw = img.Width * s, dh = img.Height * s;
                float x0 = cr.X - (dw - cr.Width) * c.Fx, y0 = cr.Y - (dh - cr.Height) * c.Fy;
                if (rad < 0.5f)
                {
                    GraphicsState st = g.Save();
                    g.SetClip(cr);
                    g.DrawImage(img, x0, y0, dw, dh);
                    g.Restore(st);
                }
                else
                {
                    using (TextureBrush tb = new TextureBrush(img, WrapMode.Clamp))
                    using (GraphicsPath p = StudioFx.Round(cr, rad))
                    {
                        tb.TranslateTransform(x0, y0);
                        tb.ScaleTransform(s, s);
                        g.FillPath(tb, p);
                    }
                }
            }
        }

        RectangleF Disp()
        {
            float vw = view.ClientSize.Width - 40, vh = view.ClientSize.Height - 40;
            float W = ratio >= 1 ? 1000 : 1000 * ratio, H = ratio >= 1 ? 1000 / ratio : 1000;
            float s = Math.Min(vw / W, vh / H);
            if (s <= 0) return RectangleF.Empty;
            return new RectangleF((view.ClientSize.Width - W * s) / 2f, (view.ClientSize.Height - H * s) / 2f, W * s, H * s);
        }

        void OnViewPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(view.BackColor);
            RectangleF d = Disp();
            if (d.Width < 2) return;
            Render(g, d.Width, d.Height, d.X, d.Y, prev);
            if (swapSel >= 0)
            {
                List<RectangleF> rects = CellRects(d.Width, d.Height, d.X, d.Y);
                if (swapSel < rects.Count)
                    using (Pen p = new Pen(Theme.Accent, 4f)) g.DrawRectangle(p, rects[swapSel].X, rects[swapSel].Y, rects[swapSel].Width, rects[swapSel].Height);
                string t = "Klik foto lain untuk menukar posisi  -  klik lagi = batal";
                Size sz = TextRenderer.MeasureText(t, Font);
                Rectangle r = new Rectangle((view.ClientSize.Width - sz.Width) / 2 - 10, 6, sz.Width + 20, sz.Height + 8);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) g.FillRectangle(b, r);
                TextRenderer.DrawText(g, t, Font, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        int CellAt(Point p)
        {
            RectangleF d = Disp();
            List<RectangleF> rects = CellRects(d.Width, d.Height, d.X, d.Y);
            for (int i = 0; i < rects.Count; i++) if (rects[i].Contains(p)) return i;
            return -1;
        }

        void OnDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            downCell = CellAt(e.Location);
            downPt = e.Location; moved = false;
            if (downCell >= 0) { downFx = cells[downCell].Fx; downFy = cells[downCell].Fy; }
        }

        void OnMove(object sender, MouseEventArgs e)
        {
            if (downCell < 0 || e.Button != MouseButtons.Left) { view.Cursor = CellAt(e.Location) >= 0 ? Cursors.Hand : Cursors.Default; return; }
            if (!moved && Math.Abs(e.X - downPt.X) + Math.Abs(e.Y - downPt.Y) < 5) return;
            moved = true;
            RectangleF d = Disp();
            RectangleF cr = CellRects(d.Width, d.Height, d.X, d.Y)[downCell];
            Cell c = cells[downCell];
            Bitmap img = prev[c.Img];
            float s = Math.Max(cr.Width / img.Width, cr.Height / img.Height) * c.Zoom;
            float ovx = img.Width * s - cr.Width, ovy = img.Height * s - cr.Height;
            if (ovx > 1) c.Fx = Math.Max(0, Math.Min(1, downFx - (e.X - downPt.X) / ovx));
            if (ovy > 1) c.Fy = Math.Max(0, Math.Min(1, downFy - (e.Y - downPt.Y) / ovy));
            view.Cursor = Cursors.SizeAll;
            view.Invalidate();
        }

        void OnUp(object sender, MouseEventArgs e)
        {
            int dc = downCell;
            downCell = -1;
            if (dc < 0 || moved) { moved = false; return; }
            if (swapSel < 0) swapSel = dc;
            else if (swapSel == dc) swapSel = -1;
            else
            {
                int t = cells[swapSel].Img; cells[swapSel].Img = cells[dc].Img; cells[dc].Img = t;
                cells[swapSel].Fx = cells[swapSel].Fy = 0.5f; cells[swapSel].Zoom = 1f;
                cells[dc].Fx = cells[dc].Fy = 0.5f; cells[dc].Zoom = 1f;
                swapSel = -1;
            }
            view.Invalidate();
        }

        void OnWheel(object sender, MouseEventArgs e)
        {
            int i = CellAt(e.Location);
            if (i < 0) return;
            cells[i].Zoom = Math.Max(1f, Math.Min(4f, cells[i].Zoom * (e.Delta > 0 ? 1.1f : 1f / 1.1f)));
            view.Invalidate();
        }

        // ================== Simpan ==================
        void SaveCollage()
        {
            string dir = Path.GetDirectoryName(files[0]);
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "JPEG (*.jpg)|*.jpg|PNG (*.png)|*.png";
                d.InitialDirectory = dir;
                d.FileName = "Kolase_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm");
                d.AddExtension = true; d.OverwritePrompt = true;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string target = d.FileName;
                if (!ImageUtil.CanSave(target)) target += d.FilterIndex == 2 ? ".png" : ".jpg";
                List<Bitmap> full = new List<Bitmap>();
                Cursor = Cursors.WaitCursor;
                try
                {
                    int W = ratio >= 1 ? outLong : (int)Math.Round(outLong * ratio);
                    int H = ratio >= 1 ? (int)Math.Round(outLong / ratio) : outLong;
                    int need = Math.Min(4000, (int)(outLong * 1.3f));
                    for (int i = 0; i < files.Count; i++)
                    {
                        Bitmap b = ImageUtil.MakePreview(files[i], need, need);
                        full.Add(b ?? new Bitmap(prev[i]));
                    }
                    using (Bitmap outB = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                    {
                        outB.SetResolution(96, 96);
                        using (Graphics g = Graphics.FromImage(outB)) Render(g, W, H, 0, 0, full);
                        ImageUtil.Save(outB, target, 92, null);
                    }
                    ResultPath = target;
                    DialogResult = DialogResult.OK;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Gagal menyimpan kolase: " + ex.Message, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    foreach (Bitmap b in full) b.Dispose();
                    Cursor = Cursors.Default;
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (Bitmap b in prev) b.Dispose();
            foreach (Bitmap b in thumbs) b.Dispose();
            prev.Clear(); thumbs.Clear();
            base.OnFormClosed(e);
        }
    }
}
