using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ArsipPro
{
    // Data demo: contoh file + contoh arsip yang menunjukkan semua fitur
    public static class Demo
    {
        public const string Password = "demo123";

        public static string Description =
            "Isi demo:\r\n" +
            "- Contoh File\\ : dokumen, CSV, gambar, subfolder\r\n" +
            "- Demo-ZIP.zip : ZIP biasa\r\n" +
            "- Demo-7Z.7z : 7Z kompresi maksimum\r\n" +
            "- Demo-Password.7z : password '" + Password + "', nama file ikut terenkripsi\r\n" +
            "- Demo-Password.zip : ZIP AES-256, password '" + Password + "'\r\n" +
            "- Demo-Pecahan.7z.001, .002, ... : arsip dipecah per 1 MB\r\n" +
            "- Demo-TAR.tar.gz : format Linux\r\n" +
            "- Demo-RAR.rar : hanya bila WinRAR terpasang\r\n\r\n" +
            "Password demo123 otomatis ditambahkan ke daftar password tersimpan (Ctrl+P),\r\n" +
            "jadi arsip demo berpassword langsung terbuka tanpa mengetik.\r\n\r\n" +
            "Hapus data demo cukup dengan menghapus folder ini.";

        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ArsipPro-Demo"); }
        }

        static void MakeSamples(string root)
        {
            string src = Path.Combine(root, "Contoh File");
            Directory.CreateDirectory(Path.Combine(src, "Laporan"));
            Directory.CreateDirectory(Path.Combine(src, "Gambar"));
            Directory.CreateDirectory(Path.Combine(src, "Data Besar"));
            File.WriteAllText(Path.Combine(src, "Baca Saya.txt"),
                "Ini contoh file untuk mencoba " + AppInfo.TitleWithVersion + ".\r\n" + AppInfo.Credit + "\r\n", Encoding.UTF8);
            StringBuilder csv = new StringBuilder("Tanggal,Keterangan,Masuk,Keluar\r\n");
            Random rnd = new Random(7);
            DateTime d = new DateTime(2026, 1, 1);
            for (int i = 0; i < 400; i++)
            {
                csv.AppendFormat("{0:yyyy-MM-dd},Transaksi {1},{2},{3}\r\n", d.AddDays(i % 300), i + 1, rnd.Next(0, 5000000), rnd.Next(0, 3000000));
            }
            File.WriteAllText(Path.Combine(Path.Combine(src, "Laporan"), "Keuangan 2026.csv"), csv.ToString(), Encoding.UTF8);
            File.WriteAllText(Path.Combine(Path.Combine(src, "Laporan"), "Catatan Rapat.txt"),
                "Catatan rapat contoh.\r\n- Poin 1\r\n- Poin 2\r\n- Poin 3\r\n", Encoding.UTF8);
            for (int k = 0; k < 3; k++)
            {
                using (Bitmap b = new Bitmap(320, 200))
                using (Graphics g = Graphics.FromImage(b))
                {
                    Color[] cs = new Color[] { Color.FromArgb(37, 99, 235), Color.FromArgb(22, 163, 74), Color.FromArgb(217, 119, 6) };
                    g.Clear(cs[k]);
                    using (Font f = new Font("Segoe UI", 20f, FontStyle.Bold))
                        g.DrawString("ArsipPro Demo " + (k + 1), f, Brushes.White, 20, 80);
                    b.Save(Path.Combine(Path.Combine(src, "Gambar"), "Contoh Gambar " + (k + 1) + ".png"), ImageFormat.Png);
                }
            }
            // file ~2.5 MB yang sulit dikompres -> agar demo pecahan menghasilkan beberapa volume
            byte[] data = new byte[2600000];
            new Random(42).NextBytes(data);
            File.WriteAllBytes(Path.Combine(Path.Combine(src, "Data Besar"), "data-acak.bin"), data);
        }

        public static RunResult Create(IWin32Window owner, out string folder)
        {
            string root = Folder;
            folder = root;
            if (Directory.Exists(root))
            {
                DialogResult q = MessageBox.Show(owner, "Folder demo sudah ada:\r\n" + root + "\r\n\r\nBuat ulang (isi lama ditimpa)?", AppInfo.Name,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (q != DialogResult.Yes) return null;
                try { Directory.Delete(root, true); } catch { }
            }
            Directory.CreateDirectory(root);
            return ProgressForm.RunJob(owner, "Membuat data demo", delegate(ProgressForm pf)
            {
                pf.SetStage("Membuat contoh file...");
                MakeSamples(root);
                string src = Path.Combine(root, "Contoh File");
                List<string> all = new List<string>();
                all.Add(src);
                List<string> small = new List<string>();
                small.Add(Path.Combine(src, "Baca Saya.txt"));
                small.Add(Path.Combine(src, "Laporan"));
                small.Add(Path.Combine(src, "Gambar"));

                RunResult r = Make(pf, Path.Combine(root, "Demo-ZIP.zip"), 0, 3, "", false, 0, small); if (!r.Ok) return r;
                r = Make(pf, Path.Combine(root, "Demo-7Z.7z"), 1, 5, "", false, 0, small); if (!r.Ok) return r;
                r = Make(pf, Path.Combine(root, "Demo-Password.7z"), 1, 3, Password, true, 0, small); if (!r.Ok) return r;
                r = Make(pf, Path.Combine(root, "Demo-Password.zip"), 0, 3, Password, false, 0, small); if (!r.Ok) return r;
                r = Make(pf, Path.Combine(root, "Demo-Pecahan.7z"), 1, 0, "", false, 1, all); if (!r.Ok) return r;
                r = Make(pf, Path.Combine(root, "Demo-TAR.tar.gz"), 3, 3, "", false, 0, small); if (!r.Ok) return r;
                if (Engine.RarExe != null)
                {
                    RunResult rr = Make(pf, Path.Combine(root, "Demo-RAR.rar"), 6, 3, "", false, 0, small);
                    if (!rr.Ok) { /* RAR opsional, abaikan */ }
                }
                return r;
            });
        }

        static RunResult Make(ProgressForm pf, string path, int fmt, int level, string pw, bool encNames, int volMb, List<string> src)
        {
            CreateOptions o = new CreateOptions();
            o.ArchivePath = path; o.Format = fmt; o.Level = level; o.Password = pw; o.EncryptNames = encNames;
            o.VolumeMB = volMb; o.Sources.AddRange(src);
            return Ops.Create(pf, o, null);
        }
    }
}
