using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace PDFStudio
{
    /// <summary>Form dialog sederhana: baris label + kontrol, tombol OK/Batal di bawah.</summary>
    internal class SimpleForm : Form
    {
        private readonly TableLayoutPanel table;
        private readonly int fieldWidth;
        public Func<bool> Validator;

        public SimpleForm(string title, int fieldWidth = 300)
        {
            this.fieldWidth = fieldWidth;
            Text = title;
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            table = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Padding = new Padding(12),
                Location = new Point(0, 0)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Controls.Add(table);
        }

        public T Add<T>(string label, T control, int height = 0) where T : Control
        {
            int row = table.RowCount++;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            control.Width = label == null ? fieldWidth + 120 : fieldWidth;
            if (height > 0) control.Height = height;
            control.Margin = new Padding(3, 4, 3, 4);
            if (label == null)
            {
                table.Controls.Add(control, 0, row);
                table.SetColumnSpan(control, 2);
            }
            else
            {
                table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 8, 3) }, 0, row);
                table.Controls.Add(control, 1, row);
            }
            return control;
        }

        public Label Note(string text)
        {
            var l = new Label { Text = text, AutoSize = true, ForeColor = Color.DimGray, MaximumSize = new Size(fieldWidth + 120, 0) };
            int row = table.RowCount++;
            table.Controls.Add(l, 0, row);
            table.SetColumnSpan(l, 2);
            return l;
        }

        public bool ShowModal(IWin32Window owner, string okText = "OK")
        {
            var flow = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(3, 10, 3, 3) };
            var cancel = new Button { Text = "Batal", DialogResult = DialogResult.Cancel, Width = 90 };
            var ok = new Button { Text = okText, Width = 110 };
            ok.Click += (s, e) =>
            {
                if (Validator != null && !Validator()) return;
                DialogResult = DialogResult.OK;
            };
            flow.Controls.Add(cancel);
            flow.Controls.Add(ok);
            int row = table.RowCount++;
            table.Controls.Add(flow, 0, row);
            table.SetColumnSpan(flow, 2);
            AcceptButton = ok;
            CancelButton = cancel;
            return ShowDialog(owner) == DialogResult.OK;
        }

        public static Control PasswordField(out TextBox box)
        {
            var panel = new Panel { Height = 27 };
            var tb = new TextBox { UseSystemPasswordChar = true, Left = 0, Top = 2, Width = 220, MaxLength = 64 };
            var eye = new Button { Text = "Lihat", Left = 226, Top = 1, Width = 72, Height = 24, TabStop = false };
            eye.Click += (s, e) =>
            {
                tb.UseSystemPasswordChar = !tb.UseSystemPasswordChar;
                eye.Text = tb.UseSystemPasswordChar ? "Lihat" : "Sembunyi";
            };
            panel.Controls.Add(tb);
            panel.Controls.Add(eye);
            box = tb;
            return panel;
        }

        protected static bool Warn(string msg)
        {
            MessageBox.Show(msg, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        public static NumericUpDown Num(int min, int max, int value)
        {
            return new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, value)) };
        }

        public static ComboBox Combo(params string[] items)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            c.Items.AddRange(items);
            c.SelectedIndex = 0;
            return c;
        }
    }

    internal class TextSpec
    {
        public string Text;
        public double Size;
        public Color Color;
        public string Family = "Arial";
        public bool Bold;
        public int Align;            // 0 kiri, 1 tengah, 2 kanan
    }

    internal static class Dialogs
    {
        public static string AskPassword(IWin32Window owner, string prompt, bool confirm)
        {
            var f = new SimpleForm("Password");
            f.Note(prompt);
            TextBox p1, p2 = null;
            f.Add("Password", SimpleForm.PasswordField(out p1));
            if (confirm) f.Add("Ulangi password", SimpleForm.PasswordField(out p2));
            f.Validator = () =>
            {
                if (p1.Text.Length == 0) return Warn("Password belum diisi.");
                if (confirm && p1.Text.Length < 4) return Warn("Password minimal 4 karakter.");
                if (confirm && p1.Text != p2.Text) return Warn("Kedua password tidak sama.");
                return true;
            };
            using (f) return f.ShowModal(owner) ? p1.Text : null;
        }

        private static bool Warn(string msg)
        {
            MessageBox.Show(msg, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        public static TextSpec AskText(IWin32Window owner, string title, bool allowEmpty, double defaultSize)
        {
            var f = new SimpleForm(title);
            var tb = f.Add("Teks", new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true }, 80);
            var size = f.Add("Ukuran huruf", SimpleForm.Num(5, 120, (int)Math.Round(defaultSize)));
            Color color = Color.Black;
            var btnColor = f.Add("Warna", new Button { Text = "Hitam", BackColor = Color.Black, ForeColor = Color.White });
            btnColor.Click += (s, e) =>
            {
                using (var cd = new ColorDialog { Color = color, FullOpen = true })
                {
                    if (cd.ShowDialog(f) != DialogResult.OK) return;
                    color = cd.Color;
                    btnColor.BackColor = color;
                    btnColor.ForeColor = color.GetBrightness() < 0.5f ? Color.White : Color.Black;
                    btnColor.Text = "Warna dipilih";
                }
            };
            if (allowEmpty) f.Note("Kosongkan teks bila hanya ingin menghapus (menutup putih) bagian tersebut.");
            f.Validator = () => allowEmpty || tb.Text.Trim().Length > 0 || Warn("Teks belum diisi.");
            using (f)
            {
                if (!f.ShowModal(owner)) return null;
                return new TextSpec { Text = tb.Text, Size = (double)size.Value, Color = color };
            }
        }

        public class MetaEdit
        {
            public string Title, Author, Subject, Keywords;
            public bool ClearAll;
        }

        private static string Tgl(DateTime d)
        {
            return d == DateTime.MinValue || d.Year < 1980 ? "-" : d.ToString("dd-MM-yyyy  HH:mm:ss");
        }

        /// <summary>Tampilkan properti & metadata. null = tidak ada perubahan.</summary>
        public static MetaEdit ShowProperties(IWin32Window owner, PdfMeta m, string fileName, string filePath,
            long sizeBytes, SizeF firstPage, bool encrypted)
        {
            var f = new SimpleForm("Properti Dokumen - " + fileName, 340);
            Func<string, TextBox> ro = v => new TextBox { Text = string.IsNullOrEmpty(v) ? "-" : v, ReadOnly = true, BackColor = SystemColors.Control, BorderStyle = BorderStyle.FixedSingle };

            f.Note("INFORMASI FILE");
            f.Add("Nama file", ro(fileName));
            f.Add("Lokasi", ro(filePath ?? "(belum disimpan)"));
            f.Add("Ukuran", ro(Util.FormatSize(sizeBytes)));
            f.Add("Jumlah halaman", ro(m.Pages.ToString()));
            double wmm = firstPage.Width * 25.4 / 72, hmm = firstPage.Height * 25.4 / 72;
            f.Add("Ukuran halaman 1", ro(string.Format("{0:0} x {1:0} mm{2}", wmm, hmm, PaperName(wmm, hmm))));
            f.Add("Versi PDF", ro(m.Version > 0 ? (m.Version / 10) + "." + (m.Version % 10) : "-"));
            f.Add("Password", ro(encrypted ? "Ya, dikunci password" : "Tidak"));
            f.Add("Dibuat", ro(Tgl(m.Created)));
            f.Add("Diubah", ro(Tgl(m.Modified)));
            f.Add("Aplikasi pembuat", ro(m.Creator));
            f.Add("PDF producer", ro(m.Producer));
            f.Note("PDF producer = komponen penyimpan PDF (PDFsharp, open source) yang dipakai PDF Studio; " +
                   "ditulis otomatis setiap file disimpan.");
            f.Add("Metadata XMP", ro(m.HasXmp ? "Ada (tersembunyi)" : "Tidak ada"));

            f.Note("METADATA (bisa diubah)");
            var title = f.Add("Judul", new TextBox { Text = m.Title, MaxLength = 500 });
            var author = f.Add("Penulis", new TextBox { Text = m.Author, MaxLength = 500 });
            var subject = f.Add("Subjek", new TextBox { Text = m.Subject, MaxLength = 500 });
            var keywords = f.Add("Kata kunci", new TextBox { Text = m.Keywords, MaxLength = 500 });
            var clear = f.Add(null, new CheckBox { Text = "Hapus SEMUA metadata (privasi: nama penulis, aplikasi, tanggal, XMP)" });
            clear.CheckedChanged += (s, e) =>
            {
                title.Enabled = author.Enabled = subject.Enabled = keywords.Enabled = !clear.Checked;
            };
            f.Note("Perubahan baru tersimpan ke file setelah Simpan (Ctrl+S). Bisa dibatalkan dengan Ctrl+Z.");

            using (f)
            {
                if (!f.ShowModal(owner, "Terapkan")) return null;
                bool changed = clear.Checked || title.Text != m.Title || author.Text != m.Author ||
                               subject.Text != m.Subject || keywords.Text != m.Keywords;
                if (!changed) return null;
                return new MetaEdit
                {
                    Title = title.Text.Trim(),
                    Author = author.Text.Trim(),
                    Subject = subject.Text.Trim(),
                    Keywords = keywords.Text.Trim(),
                    ClearAll = clear.Checked
                };
            }
        }

        private static string PaperName(double w, double h)
        {
            double a = Math.Min(w, h), b = Math.Max(w, h);
            Func<double, double, bool> near = (x, y) => Math.Abs(a - x) <= 3 && Math.Abs(b - y) <= 3;
            string name = near(210, 297) ? "A4" : near(148, 210) ? "A5" : near(297, 420) ? "A3" :
                          near(216, 279) ? "Letter" : near(216, 356) ? "Legal" : near(215, 330) ? "F4 / Folio" : null;
            if (name == null) return "";
            return "  (" + name + (w > h ? ", landscape" : "") + ")";
        }

        /// <summary>Dialog Ganti Teks: terisi otomatis dari teks lama (bila terdeteksi).</summary>
        public static TextSpec AskReplace(IWin32Window owner, TextProbeResult old, double defaultSize)
        {
            var f = new SimpleForm("Ganti Teks");
            if (old != null)
                f.Note("Teks lama terdeteksi: \"" + (old.Text.Length > 60 ? old.Text.Substring(0, 60) + "..." : old.Text) +
                       "\"  - ukuran, huruf, posisi dan warna sudah disamakan.");
            else
                f.Note("Teks lama tidak terdeteksi (mungkin hasil scan / gambar). Ketik teks baru dan atur sendiri ukurannya.");

            var tb = f.Add("Teks baru", new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true,
                                                      Text = old != null ? old.Text : "" }, 60);
            var family = f.Add("Jenis huruf", SimpleForm.Combo("Arial", "Times New Roman", "Courier New"));
            var size = f.Add("Ukuran huruf", new NumericUpDown { Minimum = 4, Maximum = 120, DecimalPlaces = 1, Increment = 0.5m,
                Value = (decimal)Math.Max(4, Math.Min(120, old != null ? old.Size : defaultSize)) });
            var bold = f.Add(null, new CheckBox { Text = "Tebal (bold)", Checked = old != null && old.Bold });
            var align = f.Add("Rata", SimpleForm.Combo("Kiri", "Tengah", "Kanan"));
            CheckBox fmt = null;
            if (old != null && old.Numeric && old.ThousandSep != '\0')
                fmt = f.Add(null, new CheckBox { Text = "Pemisah ribuan otomatis (\"" + old.ThousandSep + "\" seperti aslinya)", Checked = true });

            Color color = old != null ? old.Color : Color.Black;
            var btnColor = f.Add("Warna", new Button { Text = color.ToArgb() == Color.Black.ToArgb() ? "Hitam" : "Warna asli",
                                                       BackColor = color, ForeColor = color.GetBrightness() < 0.5f ? Color.White : Color.Black });
            btnColor.Click += (s, e) =>
            {
                using (var cd = new ColorDialog { Color = color, FullOpen = true })
                {
                    if (cd.ShowDialog(f) != DialogResult.OK) return;
                    color = cd.Color;
                    btnColor.BackColor = color;
                    btnColor.ForeColor = color.GetBrightness() < 0.5f ? Color.White : Color.Black;
                    btnColor.Text = "Warna dipilih";
                }
            };
            if (old != null)
            {
                family.SelectedIndex = old.Family == "Times New Roman" ? 1 : old.Family == "Courier New" ? 2 : 0;
                align.SelectedIndex = old.Numeric ? 2 : 0;
            }
            f.Note("Kosongkan teks bila hanya ingin menghapus (menutup putih) bagian tersebut.");
            f.Shown += (s, e) => { tb.Focus(); tb.SelectAll(); };
            using (f)
            {
                if (!f.ShowModal(owner)) return null;
                string text = tb.Text;
                if (fmt != null && fmt.Checked) text = TextProbe.FormatThousands(text, old.ThousandSep);
                return new TextSpec
                {
                    Text = text,
                    Size = (double)size.Value,
                    Color = color,
                    Family = (string)family.SelectedItem,
                    Bold = bold.Checked,
                    Align = align.SelectedIndex
                };
            }
        }

        /// <summary>
        /// Ganti banyak tulisan sekaligus: tabel Teks lama / Teks baru. Hasil: teks baru per tulisan
        /// (sama dengan teks lama = tidak diubah, kosong = dihapus). null = batal.
        /// </summary>
        public static List<string> AskReplaceMany(IWin32Window owner, List<TextProbeResult> items)
        {
            var f = new SimpleForm("Ganti Teks - " + items.Count + " tulisan", 560);
            f.Note("Ditemukan " + items.Count + " tulisan di dalam kotak. Ubah kolom TEKS BARU yang perlu saja " +
                   "(klik dua kali atau langsung ketik). Yang tidak diubah dibiarkan seperti aslinya; " +
                   "kosongkan untuk menghapus tulisan itu.");
            var grid = new DataGridView
            {
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = SystemColors.Window
            };
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "No", ReadOnly = true, FillWeight = 12 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Teks lama", ReadOnly = true, FillWeight = 90 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "TEKS BARU", FillWeight = 90 });
            grid.Columns[1].DefaultCellStyle.ForeColor = Color.DimGray;
            grid.Columns[2].DefaultCellStyle.Font = new Font(f.Font, FontStyle.Bold);
            for (int i = 0; i < items.Count; i++)
            {
                int r = grid.Rows.Add((i + 1).ToString(), items[i].Text, items[i].Text);
                if (items[i].Numeric) grid.Rows[r].Cells[2].Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            f.Add(null, grid, 330);
            bool anySep = items.Any(it => it.Numeric && it.ThousandSep != '\0');
            CheckBox fmt = null;
            if (anySep) fmt = f.Add(null, new CheckBox { Text = "Pemisah ribuan otomatis untuk angka (3000000 jadi 3,000,000)", Checked = true });
            f.Shown += (s, e) =>
            {
                if (grid.Rows.Count > 0) { grid.CurrentCell = grid.Rows[0].Cells[2]; grid.Focus(); }
            };
            using (f)
            {
                if (!f.ShowModal(owner, "Ganti")) return null;
                grid.EndEdit();
                var res = new List<string>();
                for (int i = 0; i < items.Count; i++)
                {
                    string v = Convert.ToString(grid.Rows[i].Cells[2].Value) ?? "";
                    if (v != items[i].Text && fmt != null && fmt.Checked && items[i].Numeric)
                        v = TextProbe.FormatThousands(v, items[i].ThousandSep);
                    res.Add(v);
                }
                return res;
            }
        }

        public static string AskPages(IWin32Window owner, string title, string note, string defaultValue)
        {
            var f = new SimpleForm(title);
            f.Note(note);
            var tb = f.Add("Halaman", new TextBox { Text = defaultValue });
            f.Note("Contoh: 1-3,5,8-10   (8- artinya halaman 8 sampai akhir)");
            using (f) return f.ShowModal(owner) ? tb.Text : null;
        }

        public class RasterOptions
        {
            public RasterMode Mode;
            public int Dpi;
            public int Quality;
            public int Threshold;
            public long MaxBytes;
        }

        // pilihan terakhir diingat selama aplikasi terbuka
        private static int lastRasterMode = 0, lastRasterDpi = 0, lastQuality = 35, lastThreshold = 165;
        private static decimal lastMaxMb = 2.0m;

        public static RasterOptions AskRaster(IWin32Window owner)
        {
            var f = new SimpleForm("Kompres & Ubah Warna");
            var mode = f.Add("Hasil", SimpleForm.Combo(
                "Otomatis: teks hitam putih + foto abu-abu (disarankan)",
                "Hitam putih semua (paling kecil)",
                "Abu-abu semua",
                "Tetap berwarna (kompres kuat)"));
            var dpi = f.Add("Resolusi maksimal", SimpleForm.Combo("150 dpi (seimbang)", "100 dpi (paling kecil)",
                "120 dpi", "200 dpi (lebih tajam)", "300 dpi (kualitas cetak)"));
            var q = f.Add("Kualitas JPEG foto (%)", SimpleForm.Num(20, 95, lastQuality));
            var thr = f.Add("Ambang hitam putih", SimpleForm.Num(60, 230, lastThreshold));
            var maxMb = f.Add("Ukuran maksimal (MB)", new NumericUpDown
            {
                Minimum = 0, Maximum = 500, DecimalPlaces = 1, Increment = 0.5m, Value = lastMaxMb
            });
            mode.SelectedIndex = lastRasterMode;
            dpi.SelectedIndex = lastRasterDpi;
            EventHandler sync = (s, e) =>
            {
                thr.Enabled = mode.SelectedIndex == 0 || mode.SelectedIndex == 1;
                q.Enabled = mode.SelectedIndex != 1;
            };
            mode.SelectedIndexChanged += sync;
            sync(null, EventArgs.Empty);
            f.Note("Ukuran maksimal: isi 0 bila tidak dibatasi. Bila diisi (mis. 2), aplikasi otomatis menurunkan " +
                   "resolusi sedikit demi sedikit sampai file muat di bawah batas itu (bisa beberapa kali proses).\n" +
                   "Mode Otomatis: halaman dokumen jadi hitam putih (kecil & tajam), halaman berisi foto jadi abu-abu " +
                   "supaya fotonya tetap terlihat jelas.\n" +
                   "Catatan: halaman diubah menjadi gambar, teks tidak bisa diseleksi lagi (jalankan OCR bila perlu).\n" +
                   "Ambang hitam putih: makin besar makin banyak bagian yang jadi hitam (tulisan tipis lebih terbaca).");
            using (f)
            {
                if (!f.ShowModal(owner, "Proses")) return null;
                lastRasterMode = mode.SelectedIndex;
                lastRasterDpi = dpi.SelectedIndex;
                lastQuality = (int)q.Value;
                lastThreshold = (int)thr.Value;
                lastMaxMb = maxMb.Value;
                int[] dpis = { 150, 100, 120, 200, 300 };
                RasterMode[] modes = { RasterMode.Auto, RasterMode.BlackWhite, RasterMode.Gray, RasterMode.Color };
                return new RasterOptions
                {
                    Mode = modes[mode.SelectedIndex],
                    Dpi = dpis[dpi.SelectedIndex],
                    Quality = (int)q.Value,
                    Threshold = (int)thr.Value,
                    // 1 MB = 1024 x 1024 byte, sama seperti yang ditampilkan Windows Explorer
                    MaxBytes = (long)(maxMb.Value * 1024m * 1024m)
                };
            }
        }

        public class WatermarkOptions
        {
            public string Text;
            public double Size;
            public int Opacity;
            public Color Color;
            public bool Diagonal;
        }

        public static WatermarkOptions AskWatermark(IWin32Window owner)
        {
            var f = new SimpleForm("Watermark");
            var tb = f.Add("Teks", new TextBox { Text = "RAHASIA" });
            var size = f.Add("Ukuran huruf", SimpleForm.Num(10, 200, 64));
            var op = f.Add("Transparansi (%)", SimpleForm.Num(5, 100, 25));
            var col = f.Add("Warna", SimpleForm.Combo("Merah", "Abu-abu", "Biru", "Hitam"));
            var diag = f.Add(null, new CheckBox { Text = "Miring (diagonal)", Checked = true });
            f.Validator = () => tb.Text.Trim().Length > 0 || Warn("Teks watermark belum diisi.");
            using (f)
            {
                if (!f.ShowModal(owner, "Pasang")) return null;
                Color[] colors = { Color.Red, Color.Gray, Color.RoyalBlue, Color.Black };
                return new WatermarkOptions
                {
                    Text = tb.Text.Trim(),
                    Size = (double)size.Value,
                    Opacity = (int)op.Value,
                    Color = colors[col.SelectedIndex],
                    Diagonal = diag.Checked
                };
            }
        }

        public class MergeRequest
        {
            public List<string> Files;
            public bool Preview;      // true = buka hasil sebagai tab dulu (belum disimpan)
        }

        /// <summary>Pilih, urutkan & pratinjau file PDF yang akan digabung.</summary>
        public static MergeRequest AskMergeFiles(IWin32Window owner, IEnumerable<string> openFiles)
        {
            var f = new SimpleForm("Gabung PDF", 600);

            // ---- daftar file (kiri) + pratinjau (kanan) ----
            var box = new Panel { Height = 330 };
            var list = new ListBox { Left = 0, Top = 0, Width = 360, Height = 330, HorizontalScrollbar = true, IntegralHeight = false };
            var pic = new PictureBox { Left = 372, Top = 0, Width = 225, Height = 270, BorderStyle = BorderStyle.FixedSingle,
                                       SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(90, 90, 96) };
            var info = new Label { Left = 372, Top = 274, Width = 225, Height = 20, TextAlign = ContentAlignment.MiddleCenter,
                                   Text = "Pilih file untuk melihat isinya" };
            var prev = new Button { Text = "<  Sebelumnya", Left = 372, Top = 298, Width = 110, Height = 28 };
            var next = new Button { Text = "Berikutnya  >", Left = 487, Top = 298, Width = 110, Height = 28 };
            box.Controls.AddRange(new Control[] { list, pic, info, prev, next });
            f.Add("File (urut)", box, 330);
            var total = f.Note("");

            var bar = new FlowLayoutPanel { AutoSize = true };
            Button add = new Button { Text = "Tambah...", Width = 80 }, del = new Button { Text = "Hapus", Width = 70 },
                   up = new Button { Text = "Naik", Width = 60 }, down = new Button { Text = "Turun", Width = 60 },
                   sortName = new Button { Text = "Urut Nama", Width = 85 },
                   preview = new Button { Text = "Pratinjau Hasil...", Width = 120, Font = new Font(f.Font, FontStyle.Bold) };
            bar.Controls.AddRange(new Control[] { add, del, up, down, sortName, preview });
            f.Add("", bar);
            f.Note("Pratinjau Hasil: hasil gabungan dibuka sebagai tab baru (belum disimpan) untuk diperiksa dulu, " +
                   "lalu simpan dengan Ctrl+S. Gabungkan: langsung simpan ke file baru.");

            // ---- pratinjau halaman file terpilih ----
            PdfiumViewer.PdfDocument pvDoc = null;
            string pvFile = null;
            int pvPage = 0;
            var pageCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            Action closePreview = () =>
            {
                if (pvDoc != null) { pvDoc.Dispose(); pvDoc = null; }
                pvFile = null;
                var old = pic.Image; pic.Image = null; if (old != null) old.Dispose();
            };
            Action render = () =>
            {
                var old = pic.Image; pic.Image = null; if (old != null) old.Dispose();
                if (pvDoc == null) { prev.Enabled = next.Enabled = false; return; }
                pvPage = Math.Max(0, Math.Min(pvDoc.PageCount - 1, pvPage));
                SizeF sz = pvDoc.PageSizes[pvPage];
                float dpi = Math.Min(pic.Width / sz.Width, pic.Height / sz.Height) * 72f * 1.5f;
                pic.Image = Util.RenderPage(pvDoc, pvPage, dpi);
                long size = 0;
                try { size = new FileInfo(pvFile).Length; } catch { }
                info.Text = "Hal " + (pvPage + 1) + " / " + pvDoc.PageCount + "   |   " + Util.FormatSize(size);
                prev.Enabled = pvPage > 0;
                next.Enabled = pvPage < pvDoc.PageCount - 1;
            };
            Action<string> showFile = path =>
            {
                if (path == pvFile) return;
                closePreview();
                if (path == null) { info.Text = "Pilih file untuk melihat isinya"; render(); return; }
                try
                {
                    pvDoc = PdfiumViewer.PdfDocument.Load(path);
                    pvFile = path;
                    pvPage = 0;
                    render();
                }
                catch (PdfiumViewer.PdfException ex) when (ex.Error == PdfiumViewer.PdfError.PasswordProtected)
                {
                    info.Text = "Dikunci password - buka kuncinya dulu";
                    prev.Enabled = next.Enabled = false;
                }
                catch (Exception ex)
                {
                    info.Text = "Tidak bisa dibaca: " + ex.Message;
                    prev.Enabled = next.Enabled = false;
                }
            };
            Action updateTotal = () =>
            {
                int pages = 0; bool unknown = false;
                foreach (string p in list.Items)
                {
                    int n;
                    if (!pageCounts.TryGetValue(p, out n))
                    {
                        n = -1;
                        try { using (var d = PdfiumViewer.PdfDocument.Load(p)) n = d.PageCount; } catch { }
                        pageCounts[p] = n;
                    }
                    if (n < 0) unknown = true; else pages += n;
                }
                total.Text = list.Items.Count + " file  |  total " + pages + " halaman" +
                             (unknown ? "  (ada file yang tidak bisa dibaca / berpassword)" : "");
            };

            if (openFiles != null)
                foreach (var p in openFiles)
                    if (!string.IsNullOrEmpty(p) && File.Exists(p) && !list.Items.Contains(p)) list.Items.Add(p);

            list.SelectedIndexChanged += (s, e) => showFile(list.SelectedItem as string);
            prev.Click += (s, e) => { pvPage--; render(); };
            next.Click += (s, e) => { pvPage++; render(); };
            add.Click += (s, e) =>
            {
                using (var od = new OpenFileDialog { Filter = "PDF (*.pdf)|*.pdf", Multiselect = true })
                    if (od.ShowDialog(f) == DialogResult.OK)
                    {
                        foreach (var p in od.FileNames) if (!list.Items.Contains(p)) list.Items.Add(p);
                        updateTotal();
                    }
            };
            del.Click += (s, e) =>
            {
                if (list.SelectedIndex < 0) return;
                int i = list.SelectedIndex;
                list.Items.RemoveAt(i);
                if (list.Items.Count > 0) list.SelectedIndex = Math.Min(i, list.Items.Count - 1);
                else showFile(null);
                updateTotal();
            };
            up.Click += (s, e) => Move(list, -1);
            down.Click += (s, e) => Move(list, 1);
            sortName.Click += (s, e) =>
            {
                var items = list.Items.Cast<string>().OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase).ToList();
                list.Items.Clear();
                foreach (var p in items) list.Items.Add(p);
            };
            bool wantPreview = false;
            preview.Click += (s, e) =>
            {
                if (list.Items.Count < 2) { Warn("Pilih minimal 2 file PDF."); return; }
                wantPreview = true;
                f.DialogResult = DialogResult.OK;
            };
            f.Shown += (s, e) => { updateTotal(); if (list.Items.Count > 0) list.SelectedIndex = 0; };
            f.FormClosed += (s, e) => closePreview();
            f.Validator = () => list.Items.Count >= 2 || Warn("Pilih minimal 2 file PDF.");

            using (f)
            {
                if (!f.ShowModal(owner, "Gabungkan")) return null;
                return new MergeRequest { Files = list.Items.Cast<string>().ToList(), Preview = wantPreview };
            }
        }

        private static void Move(ListBox list, int dir)
        {
            int i = list.SelectedIndex, j = i + dir;
            if (i < 0 || j < 0 || j >= list.Items.Count) return;
            object item = list.Items[i];
            list.Items.RemoveAt(i);
            list.Items.Insert(j, item);
            list.SelectedIndex = j;
        }

        /// <summary>null = batal; "" = tiap halaman jadi 1 file; selain itu = rentang.</summary>
        public static string AskSplit(IWin32Window owner)
        {
            var f = new SimpleForm("Pisah PDF");
            var each = f.Add(null, new RadioButton { Text = "Setiap halaman menjadi 1 file", Checked = true });
            var byRange = f.Add(null, new RadioButton { Text = "Sesuai rentang halaman (tiap koma = 1 file)" });
            var tb = f.Add("Rentang", new TextBox { Text = "1-3,4-6", Enabled = false });
            byRange.CheckedChanged += (s, e) => tb.Enabled = byRange.Checked;
            f.Note("Contoh rentang: 1-3,4-6,7-  menghasilkan 3 file.");
            using (f)
            {
                if (!f.ShowModal(owner, "Pisahkan")) return null;
                return each.Checked ? "" : tb.Text;
            }
        }

        public class ImageExportOptions { public bool Jpg; public int Dpi; }

        public static ImageExportOptions AskImageExport(IWin32Window owner)
        {
            var f = new SimpleForm("PDF ke Gambar");
            var fmt = f.Add("Format", SimpleForm.Combo("PNG (tajam)", "JPG (lebih kecil)"));
            var dpi = f.Add("Resolusi", SimpleForm.Combo("150 dpi", "96 dpi", "200 dpi", "300 dpi"));
            using (f)
            {
                if (!f.ShowModal(owner, "Lanjut")) return null;
                int[] d = { 150, 96, 200, 300 };
                return new ImageExportOptions { Jpg = fmt.SelectedIndex == 1, Dpi = d[dpi.SelectedIndex] };
            }
        }

        public class OcrOptions { public string Lang; public int Dpi; }

        public static OcrOptions AskOcr(IWin32Window owner)
        {
            var f = new SimpleForm("OCR - Jadikan Teks Bisa Dicari");
            var lang = f.Add("Bahasa", SimpleForm.Combo("Indonesia + Inggris", "Indonesia", "Inggris"));
            var dpi = f.Add("Resolusi baca", SimpleForm.Combo("300 dpi (disarankan)", "200 dpi (lebih cepat)", "400 dpi (huruf kecil)"));
            f.Note("Hasil: PDF baru yang teksnya bisa dicari & disalin, ditambah file .txt berisi teks hasil OCR.");
            using (f)
            {
                if (!f.ShowModal(owner, "Mulai OCR")) return null;
                string[] langs = { "ind+eng", "ind", "eng" };
                int[] d = { 300, 200, 400 };
                return new OcrOptions { Lang = langs[lang.SelectedIndex], Dpi = d[dpi.SelectedIndex] };
            }
        }

        public static bool? AskWordMode(IWin32Window owner)
        {
            var f = new SimpleForm("PDF ke Word");
            var textOnly = f.Add(null, new RadioButton { Text = "Teks saja (bisa diedit, ukuran kecil)", Checked = true });
            f.Add(null, new RadioButton { Text = "Teks + gambar tiap halaman (tampilan asli ikut disertakan)" });
            f.Note("Halaman hasil scan tanpa teks otomatis dimasukkan sebagai gambar. Jalankan OCR dulu bila ingin teksnya.");
            using (f)
            {
                if (!f.ShowModal(owner, "Konversi")) return null;
                return !textOnly.Checked;
            }
        }

        public static void ShowAbout(IWin32Window owner)
        {
            using (var f = new Form
            {
                Text = "Tentang " + AppInfo.Name,
                Size = new Size(560, 480),
                StartPosition = FormStartPosition.CenterParent,
                Font = new Font("Segoe UI", 9f),
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false
            })
            {
                var head = new Label
                {
                    Dock = DockStyle.Top,
                    Height = 70,
                    Padding = new Padding(12, 10, 12, 0),
                    Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                    Text = AppInfo.Title + "\n" + AppInfo.Credit
                };
                var box = new TextBox
                {
                    Dock = DockStyle.Fill,
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    BackColor = Color.White,
                    Text = "CHANGELOG\r\n\r\n" + AppInfo.Changelog.Replace("\r\n", "\n").Replace("\n", "\r\n") +
                           "\r\n\r\nKomponen open source: PDFium (PdfiumViewer), PDFsharp, Tesseract OCR, Open XML SDK."
                };
                var ok = new Button { Text = "Tutup", Dock = DockStyle.Bottom, Height = 32, DialogResult = DialogResult.OK };
                f.Controls.Add(box);
                f.Controls.Add(head);
                f.Controls.Add(ok);
                f.AcceptButton = ok;
                f.ShowDialog(owner);
            }
        }
    }

    // ======================================================================
    //  Tanda tangan: gambar dengan mouse atau muat dari file PNG/JPG
    // ======================================================================

    internal class SignatureForm : Form
    {
        private class Canvas : Panel
        {
            public Canvas() { DoubleBuffered = true; }
        }

        private readonly Canvas canvas;
        private Bitmap ink;
        private Point? last;
        private Color penColor = Color.Black;
        public Bitmap Result { get; private set; }

        public SignatureForm()
        {
            Text = "Tanda Tangan";
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 300);

            var info = new Label { Text = "Gambar tanda tangan dengan mouse di kotak putih, atau muat dari file gambar.", Left = 12, Top = 10, AutoSize = true };
            canvas = new Canvas { Left = 12, Top = 32, Width = 536, Height = 200, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Cross };
            ink = NewInk();

            var clear = new Button { Text = "Bersihkan", Left = 12, Top = 248, Width = 85 };
            var load = new Button { Text = "Muat Gambar...", Left = 102, Top = 248, Width = 110 };
            var color = new ComboBox { Left = 218, Top = 250, Width = 90, DropDownStyle = ComboBoxStyle.DropDownList };
            color.Items.AddRange(new object[] { "Hitam", "Biru" });
            color.SelectedIndex = 0;
            var use = new Button { Text = "Pakai", Left = 368, Top = 248, Width = 90 };
            var cancel = new Button { Text = "Batal", Left = 462, Top = 248, Width = 86, DialogResult = DialogResult.Cancel };

            canvas.Paint += (s, e) => e.Graphics.DrawImage(ink, 0, 0);
            canvas.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) last = e.Location; };
            canvas.MouseUp += (s, e) => last = null;
            canvas.MouseMove += (s, e) =>
            {
                if (last == null || e.Button != MouseButtons.Left) return;
                using (var g = Graphics.FromImage(ink))
                using (var pen = new Pen(penColor, 3f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.DrawLine(pen, last.Value, e.Location);
                }
                last = e.Location;
                canvas.Invalidate();
            };
            clear.Click += (s, e) => { ink.Dispose(); ink = NewInk(); canvas.Invalidate(); };
            color.SelectedIndexChanged += (s, e) => penColor = color.SelectedIndex == 0 ? Color.Black : Color.FromArgb(20, 40, 160);
            load.Click += (s, e) => LoadImage();
            use.Click += (s, e) =>
            {
                Result = Trim(ink);
                if (Result == null)
                {
                    MessageBox.Show("Tanda tangan masih kosong.", AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
            };

            Controls.AddRange(new Control[] { info, canvas, clear, load, color, use, cancel });
            CancelButton = cancel;
        }

        private Bitmap NewInk()
        {
            return new Bitmap(canvas.Width, canvas.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        }

        private void LoadImage()
        {
            using (var od = new OpenFileDialog { Filter = "Gambar (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp" })
            {
                if (od.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    using (var src = Image.FromFile(od.FileName))
                    {
                        var fresh = NewInk();
                        using (var g = Graphics.FromImage(fresh))
                        {
                            float k = Math.Min((float)fresh.Width / src.Width, (float)fresh.Height / src.Height);
                            k = Math.Min(k, 1f);
                            int w = (int)(src.Width * k), h = (int)(src.Height * k);
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.DrawImage(src, (fresh.Width - w) / 2, (fresh.Height - h) / 2, w, h);
                        }
                        MakeWhiteTransparent(fresh);
                        ink.Dispose();
                        ink = fresh;
                        canvas.Invalidate();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gambar tidak bisa dibuka:\n" + ex.Message, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        /// <summary>Latar putih/terang dari foto atau scan tanda tangan dibuat transparan.</summary>
        private static void MakeWhiteTransparent(Bitmap bmp)
        {
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.A > 0 && c.R > 215 && c.G > 215 && c.B > 215) bmp.SetPixel(x, y, Color.Transparent);
                }
        }

        private static Bitmap Trim(Bitmap src)
        {
            int minX = src.Width, minY = src.Height, maxX = -1, maxY = -1;
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    if (src.GetPixel(x, y).A > 20)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
            if (maxX < 0) return null;
            var rect = Rectangle.FromLTRB(Math.Max(0, minX - 4), Math.Max(0, minY - 4),
                Math.Min(src.Width, maxX + 5), Math.Min(src.Height, maxY + 5));
            return src.Clone(rect, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && ink != null) ink.Dispose();
            base.Dispose(disposing);
        }
    }
}
