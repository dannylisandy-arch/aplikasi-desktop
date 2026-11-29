using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace GaleriPro
{
    class DarkDialog : Form
    {
        public DarkDialog(string title, int w, int h)
        {
            SuspendLayout();
            Text = title + " - " + AppInfo.Title;
            Font = new Font("Segoe UI", 9f);
            BackColor = Theme.Panel;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(w, h);
            HandleCreated += delegate { Icons.DarkTitleBar(this); };
        }

        protected void Finish()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            StyleAll(this);
            ResumeLayout(false);
            PerformLayout();
        }

        static void StyleAll(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is TextBox || c is NumericUpDown || c is ComboBox) { c.BackColor = Theme.Panel2; c.ForeColor = Theme.Text; }
                else if (c is Button)
                {
                    Button b = (Button)c;
                    b.FlatStyle = FlatStyle.Flat;
                    b.BackColor = Theme.Panel2;
                    b.ForeColor = Theme.Text;
                    b.FlatAppearance.BorderColor = Theme.Accent;
                }
                else if (c is GroupBox) c.ForeColor = Theme.Text;
                if (c.HasChildren) StyleAll(c);
            }
        }

        protected Label L(string text, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = text; l.Location = new Point(x, y); l.Size = new Size(w, 20);
            l.AutoEllipsis = true;
            Controls.Add(l);
            return l;
        }

        protected Button Btn(string text, int x, int y, int w, DialogResult r)
        {
            Button b = new Button();
            b.Text = text; b.Location = new Point(x, y); b.Size = new Size(w, 28);
            b.DialogResult = r;
            Controls.Add(b);
            return b;
        }

        protected static NumericUpDown Num(int min, int max, int val, int x, int y, int w)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = min; n.Maximum = max; n.Value = Math.Max(min, Math.Min(max, val));
            n.Location = new Point(x, y); n.Width = w;
            return n;
        }

        protected Label VersionFooter(int y)
        {
            Label l = L(AppInfo.Title + "  |  " + AppInfo.Credit, 12, y, ClientSize.Width - 24);
            l.ForeColor = Theme.Dim;
            return l;
        }
    }

    // ================== Input sederhana ==================
    static class InputDialog
    {
        public static string Ask(IWin32Window owner, string title, string prompt, string value)
        {
            using (InputForm f = new InputForm(title, prompt, value))
                return f.ShowDialog(owner) == DialogResult.OK ? f.Value : null;
        }

        class InputForm : DarkDialog
        {
            TextBox tb;
            public string Value { get { return tb.Text; } }
            public InputForm(string title, string prompt, string value) : base(title, 420, 130)
            {
                L(prompt, 12, 12, 396);
                tb = new TextBox();
                tb.Location = new Point(12, 38); tb.Width = 396; tb.Text = value ?? "";
                tb.MaxLength = 500;
                Controls.Add(tb);
                AcceptButton = Btn("OK", 236, 86, 84, DialogResult.OK);
                CancelButton = Btn("Batal", 324, 86, 84, DialogResult.Cancel);
                Finish();
            }
        }
    }

    // ================== Ubah ukuran ==================
    class ResizeDialog : DarkDialog
    {
        NumericUpDown nw, nh;
        CheckBox keep;
        int ow, oh;
        bool busy;
        public int NewWidth { get { return (int)nw.Value; } }
        public int NewHeight { get { return (int)nh.Value; } }

        public ResizeDialog(int w, int h) : base("Ubah Ukuran", 340, 210)
        {
            ow = w; oh = h;
            L("Ukuran sekarang: " + w + " x " + h + " px", 12, 12, 316);
            L("Lebar (px)", 12, 44, 90);
            nw = Num(1, 30000, w, 110, 42, 100); Controls.Add(nw);
            L("Tinggi (px)", 12, 76, 90);
            nh = Num(1, 30000, h, 110, 74, 100); Controls.Add(nh);
            keep = new CheckBox(); keep.Text = "Pertahankan rasio"; keep.Checked = true;
            keep.Location = new Point(12, 106); keep.Width = 200;
            Controls.Add(keep);
            int x = 12;
            foreach (int p in new int[] { 25, 50, 75 })
            {
                int pp = p;
                Button b = Btn(p + "%", x, 134, 60, DialogResult.None);
                b.Click += delegate { busy = true; nw.Value = Math.Max(1, ow * pp / 100); nh.Value = Math.Max(1, oh * pp / 100); busy = false; };
                x += 66;
            }
            nw.ValueChanged += delegate
            {
                if (busy || !keep.Checked) return;
                busy = true; nh.Value = Math.Max(1, Math.Min(30000, (int)Math.Round((double)nw.Value * oh / ow))); busy = false;
            };
            nh.ValueChanged += delegate
            {
                if (busy || !keep.Checked) return;
                busy = true; nw.Value = Math.Max(1, Math.Min(30000, (int)Math.Round((double)nh.Value * ow / oh))); busy = false;
            };
            AcceptButton = Btn("OK", 156, 172, 84, DialogResult.OK);
            CancelButton = Btn("Batal", 244, 172, 84, DialogResult.Cancel);
            Finish();
        }
    }

    // ================== Kecerahan / kontras / saturasi ==================
    class AdjustDialog : DarkDialog
    {
        TrackBar tbB, tbC, tbS;
        Label lbB, lbC, lbS;
        PictureBox pic;
        Bitmap small;
        System.Windows.Forms.Timer t;
        public int Brightness { get { return tbB.Value; } }
        public int Contrast { get { return tbC.Value; } }
        public int Saturation { get { return tbS.Value; } }

        public AdjustDialog(Bitmap src) : base("Penyesuaian Warna", 560, 520)
        {
            double s = Math.Min(1.0, Math.Min(536.0 / src.Width, 330.0 / src.Height));
            small = ImageUtil.Resize(src, Math.Max(1, (int)(src.Width * s)), Math.Max(1, (int)(src.Height * s)));
            pic = new PictureBox();
            pic.Location = new Point(12, 12); pic.Size = new Size(536, 330);
            pic.SizeMode = PictureBoxSizeMode.Zoom; pic.BackColor = Color.Black;
            pic.Image = ImageUtil.Clone32(small);
            Controls.Add(pic);
            tbB = Track(352, "Kecerahan", out lbB);
            tbC = Track(392, "Kontras", out lbC);
            tbS = Track(432, "Saturasi", out lbS);
            t = new System.Windows.Forms.Timer(); t.Interval = 60;
            t.Tick += delegate { t.Stop(); UpdatePreview(); };
            Button reset = Btn("Reset", 12, 478, 84, DialogResult.None);
            reset.Click += delegate { tbB.Value = 0; tbC.Value = 0; tbS.Value = 0; };
            AcceptButton = Btn("Terapkan", 376, 478, 84, DialogResult.OK);
            CancelButton = Btn("Batal", 464, 478, 84, DialogResult.Cancel);
            Finish();
            FormClosed += delegate { t.Stop(); if (pic.Image != null) pic.Image.Dispose(); small.Dispose(); };
        }

        TrackBar Track(int y, string name, out Label val)
        {
            L(name, 12, y + 6, 80);
            TrackBar tb = new TrackBar();
            tb.Minimum = -100; tb.Maximum = 100; tb.Value = 0; tb.TickFrequency = 25;
            tb.Location = new Point(96, y); tb.Width = 400;
            tb.BackColor = Theme.Panel;
            Controls.Add(tb);
            Label v = L("0", 500, y + 6, 48);
            val = v;
            tb.ValueChanged += delegate { v.Text = tb.Value.ToString(); t.Stop(); t.Start(); };
            return tb;
        }

        void UpdatePreview()
        {
            Bitmap nb = ImageUtil.Adjust(small, tbB.Value, tbC.Value, tbS.Value);
            Image old = pic.Image;
            pic.Image = nb;
            if (old != null) old.Dispose();
        }
    }

    // ================== Batch ==================
    class BatchDialog : DarkDialog
    {
        List<string> files;
        CheckBox chkRename, chkResize, chkConvert, chkRotate;
        TextBox txtPattern, txtOut, log;
        NumericUpDown numStart, numMax, numQ;
        ComboBox cboFmt, cboRot;
        RadioButton rbOut, rbOver;
        ProgressBar bar;
        Button btnStart, btnClose, btnBrowse;
        volatile bool cancel, running;
        public bool Changed;

        public BatchDialog(List<string> files, string currentDir) : base("Proses Batch", 560, 560)
        {
            this.files = files;
            Label head = L(files.Count + " foto akan diproses (foto terpilih, atau semua foto di folder bila tidak ada yang dipilih).", 12, 10, 536);
            head.Height = 34;

            chkRename = Chk("Ganti nama berpola", 12, 46);
            L("Pola:", 32, 74, 40);
            txtPattern = new TextBox(); txtPattern.Location = new Point(76, 72); txtPattern.Width = 200; txtPattern.Text = "Foto_###";
            Controls.Add(txtPattern);
            L("Mulai:", 290, 74, 44);
            numStart = Num(0, 999999, 1, 336, 72, 80); Controls.Add(numStart);
            Label hint = L("# = nomor urut (### = 001), {nama} = nama asli, {tgl} = tanggal file (yyyyMMdd)", 32, 98, 516);
            hint.ForeColor = Theme.Dim;

            chkResize = Chk("Ubah ukuran: sisi terpanjang maksimal", 12, 126);
            chkResize.Width = 260;
            numMax = Num(16, 20000, 1920, 280, 124, 90); Controls.Add(numMax);
            L("px (hanya mengecilkan)", 376, 128, 170);

            chkConvert = Chk("Konversi format ke", 12, 158);
            cboFmt = new ComboBox(); cboFmt.DropDownStyle = ComboBoxStyle.DropDownList;
            cboFmt.Items.AddRange(new object[] { "JPG", "PNG", "BMP", "GIF", "TIFF" }); cboFmt.SelectedIndex = 0;
            cboFmt.Location = new Point(170, 156); cboFmt.Width = 90; Controls.Add(cboFmt);
            L("Kualitas JPG:", 280, 160, 90);
            numQ = Num(10, 100, 90, 372, 156, 60); Controls.Add(numQ);

            chkRotate = Chk("Putar", 12, 190);
            cboRot = new ComboBox(); cboRot.DropDownStyle = ComboBoxStyle.DropDownList;
            cboRot.Items.AddRange(new object[] { "90 ke kanan", "90 ke kiri", "180" }); cboRot.SelectedIndex = 0;
            cboRot.Location = new Point(170, 188); cboRot.Width = 120; Controls.Add(cboRot);

            rbOut = new RadioButton(); rbOut.Text = "Simpan hasil ke folder:"; rbOut.Checked = true;
            rbOut.Location = new Point(12, 228); rbOut.Width = 170; Controls.Add(rbOut);
            txtOut = new TextBox(); txtOut.Location = new Point(184, 226); txtOut.Width = 280;
            txtOut.Text = Path.Combine(currentDir ?? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Hasil Batch");
            Controls.Add(txtOut);
            btnBrowse = Btn("Pilih...", 470, 224, 78, DialogResult.None);
            btnBrowse.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.SelectedPath = Directory.Exists(txtOut.Text) ? txtOut.Text : (currentDir ?? "");
                    if (d.ShowDialog(this) == DialogResult.OK) txtOut.Text = d.SelectedPath;
                }
            };
            rbOver = new RadioButton(); rbOver.Text = "Timpa / ganti nama file asli langsung (tidak bisa di-undo)";
            rbOver.Location = new Point(12, 256); rbOver.Width = 520; Controls.Add(rbOver);

            bar = new ProgressBar(); bar.Location = new Point(12, 290); bar.Size = new Size(536, 18); Controls.Add(bar);
            log = new TextBox(); log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical;
            log.Location = new Point(12, 314); log.Size = new Size(536, 170); Controls.Add(log);

            btnStart = Btn("Mulai", 376, 494, 84, DialogResult.None);
            btnStart.Click += delegate { Start(); };
            btnClose = Btn("Tutup", 464, 494, 84, DialogResult.None);
            btnClose.Click += delegate { if (running) cancel = true; else Close(); };
            VersionFooter(532);
            Finish();
            FormClosing += delegate(object s, FormClosingEventArgs e) { if (running) { cancel = true; e.Cancel = true; } };
        }

        CheckBox Chk(string text, int x, int y)
        {
            CheckBox c = new CheckBox(); c.Text = text; c.Location = new Point(x, y); c.Width = 156;
            Controls.Add(c);
            return c;
        }

        void Log(string s)
        {
            log.AppendText(s + "\r\n");
        }

        static string MakeName(string pattern, int number, string file)
        {
            string orig = Path.GetFileNameWithoutExtension(file);
            string date = "";
            try { date = File.GetLastWriteTime(file).ToString("yyyyMMdd"); } catch { }
            string s = pattern.Replace("{nama}", orig).Replace("{tgl}", date);
            int i = s.IndexOf('#');
            if (i < 0) s = s + "_" + number;
            else
            {
                int j = i;
                while (j < s.Length && s[j] == '#') j++;
                s = s.Substring(0, i) + number.ToString().PadLeft(j - i, '0') + s.Substring(j);
            }
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            s = s.Trim().TrimEnd('.');
            return s.Length == 0 ? "Foto_" + number : s;
        }

        void Start()
        {
            bool rename = chkRename.Checked, resize = chkResize.Checked, convert = chkConvert.Checked, rotate = chkRotate.Checked;
            if (!rename && !resize && !convert && !rotate) { MessageBox.Show(this, "Pilih minimal satu proses.", AppInfo.Title); return; }
            bool overwrite = rbOver.Checked;
            string outDir = txtOut.Text.Trim();
            if (!overwrite)
            {
                try { outDir = Path.GetFullPath(outDir); Directory.CreateDirectory(outDir); }
                catch (Exception ex) { MessageBox.Show(this, "Folder hasil tidak valid: " + ex.Message, AppInfo.Title); return; }
            }
            else if (MessageBox.Show(this, "File asli akan ditimpa/diganti nama dan TIDAK bisa dikembalikan. Lanjutkan?", AppInfo.Title,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            string pattern = txtPattern.Text;
            if (rename && pattern.Trim().Length == 0) { MessageBox.Show(this, "Pola nama masih kosong.", AppInfo.Title); return; }
            int start = (int)numStart.Value, maxSide = (int)numMax.Value, q = (int)numQ.Value;
            string[] fmtExt = { ".jpg", ".png", ".bmp", ".gif", ".tif" };
            string newExt = fmtExt[cboFmt.SelectedIndex];
            RotateFlipType rot = cboRot.SelectedIndex == 0 ? RotateFlipType.Rotate90FlipNone :
                                 cboRot.SelectedIndex == 1 ? RotateFlipType.Rotate270FlipNone : RotateFlipType.Rotate180FlipNone;
            List<string> todo = new List<string>(files);

            running = true; cancel = false;
            btnStart.Enabled = false; btnClose.Text = "Batal";
            bar.Maximum = todo.Count; bar.Value = 0;
            log.Clear();
            Log("Mulai memproses " + todo.Count + " foto...");

            Thread th = new Thread(delegate()
            {
                int ok = 0, fail = 0;
                bool imageOps = resize || convert || rotate;
                for (int i = 0; i < todo.Count; i++)
                {
                    if (cancel) break;
                    string file = todo[i];
                    string msg;
                    try
                    {
                        string name = rename ? MakeName(pattern, start + i, file) : Path.GetFileNameWithoutExtension(file);
                        string ext;
                        if (!imageOps) ext = Path.GetExtension(file);
                        else if (convert) ext = newExt;
                        else ext = ImageUtil.CanSave(file) ? ImageUtil.NormalizeSaveExt(file) : ".png";
                        string dir = overwrite ? Path.GetDirectoryName(file) : outDir;
                        string target = Path.Combine(dir, name + ext);
                        bool same = string.Equals(target, file, StringComparison.OrdinalIgnoreCase);
                        if (!same) target = ImageUtil.UniquePath(target);

                        if (imageOps)
                        {
                            using (Bitmap b = ImageUtil.Load(file))
                            {
                                Bitmap work = b;
                                if (rotate) work.RotateFlip(rot);
                                Bitmap resized = null;
                                if (resize && Math.Max(work.Width, work.Height) > maxSide)
                                {
                                    double s = (double)maxSide / Math.Max(work.Width, work.Height);
                                    resized = ImageUtil.Resize(work, (int)Math.Round(work.Width * s), (int)Math.Round(work.Height * s));
                                    work = resized;
                                }
                                ImageUtil.Save(work, target, q, file);
                                if (resized != null) resized.Dispose();
                            }
                            if (overwrite && !same)
                            {
                                File.Delete(file);
                                string f0 = file, t0 = target;
                                Invoke(new MethodInvoker(delegate { Db.Move(f0, t0); }));
                            }
                            else if (!overwrite)
                            {
                                string f0 = file, t0 = target;
                                Invoke(new MethodInvoker(delegate { Db.CopyMeta(f0, t0); }));
                            }
                        }
                        else
                        {
                            if (overwrite)
                            {
                                if (!same)
                                {
                                    File.Move(file, target);
                                    string f0 = file, t0 = target;
                                    Invoke(new MethodInvoker(delegate { Db.Move(f0, t0); }));
                                }
                            }
                            else
                            {
                                File.Copy(file, target);
                                string f0 = file, t0 = target;
                                Invoke(new MethodInvoker(delegate { Db.CopyMeta(f0, t0); }));
                            }
                        }
                        ok++;
                        msg = "OK  " + Path.GetFileName(file) + "  ->  " + Path.GetFileName(target);
                    }
                    catch (Exception ex)
                    {
                        fail++;
                        msg = "GAGAL  " + Path.GetFileName(file) + ": " + ex.Message;
                    }
                    int done = i + 1;
                    string m = msg;
                    try { BeginInvoke(new MethodInvoker(delegate { Log(m); bar.Value = Math.Min(bar.Maximum, done); })); } catch { }
                }
                int okF = ok, failF = fail;
                try
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        running = false;
                        Changed = Changed || okF > 0;
                        Log((cancel ? "Dibatalkan. " : "Selesai. ") + okF + " berhasil, " + failF + " gagal.");
                        btnStart.Enabled = true; btnClose.Text = "Tutup";
                        if (!overwrite && okF > 0) Log("Hasil ada di: " + outDir);
                    }));
                }
                catch { running = false; }
            });
            th.IsBackground = true;
            th.Start();
        }
    }

    // ================== Tentang ==================
    class AboutDialog : DarkDialog
    {
        public AboutDialog() : base("Tentang", 520, 470)
        {
            Label name = L(AppInfo.Name, 12, 12, 200);
            name.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            name.Height = 40;
            Label badge = new Label();
            badge.Text = Theme.Badge; badge.AutoSize = true;
            badge.BackColor = Theme.Accent; badge.ForeColor = Color.White;
            badge.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            badge.Location = new Point(190, 24);
            Controls.Add(badge);
            L("Penampil & pengelola foto untuk Windows 7 / 8 / 10 / 11", 12, 56, 496);
            Label credit = L(AppInfo.Credit, 12, 78, 496);
            credit.ForeColor = Theme.Star;
            credit.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            L("Data rating/tag & pengaturan: " + Db.Dir, 12, 100, 496);
            L("Changelog:", 12, 128, 200);
            TextBox ch = new TextBox();
            ch.Multiline = true; ch.ReadOnly = true; ch.ScrollBars = ScrollBars.Vertical;
            ch.Location = new Point(12, 150); ch.Size = new Size(496, 270);
            ch.Text = AppInfo.Changelog;
            Controls.Add(ch);
            AcceptButton = CancelButton = Btn("Tutup", 424, 430, 84, DialogResult.OK);
            Finish();
        }
    }
}
