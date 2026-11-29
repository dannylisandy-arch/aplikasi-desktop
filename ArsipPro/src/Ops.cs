using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace ArsipPro
{
    // Semua operasi arsip. Dipanggil di thread latar (lewat ProgressForm).
    public static class Ops
    {
        // PENTING: jangan pakai "--" bila ada argumen @daftar, karena setelah "--" 7-Zip/RAR
        // menganggap "@daftar" sebagai nama file biasa (bug v1.0.0/v1.2.0). Path arsip selalu absolut
        // (diawali huruf drive), jadi tidak mungkin terbaca sebagai switch.
        // Password hanya untuk perintah yang MENGUBAH arsip: tanpa dummy, agar file baru tidak terenkripsi tanpa sengaja
        static string RealPass(string pw)
        {
            if (string.IsNullOrEmpty(pw)) return "";
            return Engine.Q("-p" + pw) + " ";
        }

        static void TryDelete(string f)
        {
            try { if (File.Exists(f)) File.Delete(f); } catch { }
        }

        public static RunResult List(string archive, string password, out ArchiveListing listing)
        {
            RunResult r = Engine.Run7z("l", "-slt " + Engine.PassArg(password) + " -- " + Engine.Q(archive), null, null, null);
            listing = Engine.ParseList(r.Output);
            return r;
        }

        public static RunResult Extract(ProgressForm pf, string archive, ExtractOptions o, IList<string> names)
        {
            string list = null;
            StringBuilder a = new StringBuilder();
            a.Append("-bsp1 -y ").Append(o.Overwrite).Append(" -snz ");
            a.Append(Engine.PassArg(o.Password)).Append(' ');
            a.Append(Engine.Q("-o" + o.Dest)).Append(' ').Append(Engine.Q(archive));
            if (names != null && names.Count > 0)
            {
                list = Engine.WriteListFile(names);
                a.Append(' ').Append(Engine.Q("@" + list));
            }
            try
            {
                Directory.CreateDirectory(o.Dest);
                pf.SetStage("Mengekstrak " + Path.GetFileName(archive));
                return Engine.Run7z(o.KeepPaths ? "x" : "e", a.ToString(), null, pf.Report, pf.CancelEvent);
            }
            finally { if (list != null) TryDelete(list); }
        }

        public static RunResult Test(ProgressForm pf, string archive, string password)
        {
            pf.SetStage("Mengetes " + Path.GetFileName(archive));
            return Engine.Run7z("t", "-bsp1 " + Engine.PassArg(password) + " -- " + Engine.Q(archive), null, pf.Report, pf.CancelEvent);
        }

        public static RunResult Delete(ProgressForm pf, string archive, IList<string> names, string password)
        {
            string list = Engine.WriteListFile(names);
            try
            {
                pf.SetStage("Menghapus dari arsip...");
                return Engine.Run7z("d", "-bsp1 " + RealPass(password) + Engine.Q(archive) + " " + Engine.Q("@" + list),
                    null, pf.Report, pf.CancelEvent);
            }
            finally { TryDelete(list); }
        }

        public static RunResult Rename(ProgressForm pf, string archive, string oldPath, string newPath, string password)
        {
            pf.SetStage("Mengganti nama...");
            return Engine.Run7z("rn", "-bsp1 " + RealPass(password) + "-- " + Engine.Q(archive) + " " + Engine.Q(oldPath) + " " + Engine.Q(newPath),
                null, pf.Report, pf.CancelEvent);
        }

        public static RunResult Hash(ProgressForm pf, IList<string> files)
        {
            string list = Engine.WriteListFile(files);
            try
            {
                pf.SetStage("Menghitung checksum...");
                return Engine.Run7z("h", "-bsp1 -scrcCRC32 -scrcSHA256 " + Engine.Q("@" + list), null, pf.Report, pf.CancelEvent);
            }
            finally { TryDelete(list); }
        }

        // Tambah file ke arsip yang ada. innerFolder = folder aktif di dalam arsip ("" = akar)
        public static RunResult Add(ProgressForm pf, string archive, string type, IList<string> files, string innerFolder,
                                    string password, bool archiveHasEncryption)
        {
            string staging = null;
            string list = null;
            try
            {
                string workDir = null;
                List<string> items = new List<string>();
                if (!string.IsNullOrEmpty(innerFolder))
                {
                    // Salin ke struktur sementara <temp>\<folder arsip>\... lalu tambahkan dengan path relatif
                    pf.SetStage("Menyiapkan file...");
                    staging = Engine.NewTempDir();
                    string target = Path.Combine(staging, innerFolder);
                    Directory.CreateDirectory(target);
                    foreach (string f in files)
                    {
                        if (pf.Canceled) { RunResult c = new RunResult(); c.Canceled = true; return c; }
                        string dst = Path.Combine(target, Path.GetFileName(f.TrimEnd('\\')));
                        if (Directory.Exists(f)) FileSystem.CopyDirectory(f, dst, true);
                        else File.Copy(f, dst, true);
                    }
                    workDir = staging;
                    string top = innerFolder.Split('\\')[0];
                    items.Add(top);
                }
                else items.AddRange(files);

                list = Engine.WriteListFile(items);
                StringBuilder a = new StringBuilder();
                a.Append("-bsp1 ");
                if (!string.IsNullOrEmpty(password))
                {
                    a.Append(RealPass(password));
                    if (type.ToLowerInvariant() == "zip") a.Append("-mem=AES256 ");
                    if (type.ToLowerInvariant() == "7z" && archiveHasEncryption) a.Append("-mhe=on ");
                }
                a.Append(Engine.Q(archive)).Append(' ').Append(Engine.Q("@" + list));
                pf.SetStage("Menambahkan ke " + Path.GetFileName(archive));
                return Engine.Run7z("a", a.ToString(), workDir, pf.Report, pf.CancelEvent);
            }
            finally
            {
                if (list != null) TryDelete(list);
                if (staging != null) { try { Directory.Delete(staging, true); } catch { } }
            }
        }

        static readonly string[] Mx = new string[] { "-mx0", "-mx1", "-mx3", "-mx5", "-mx7", "-mx9" };

        public static RunResult Create(ProgressForm pf, CreateOptions o, string workDir)
        {
            if (o.Format == 6) return CreateRar(pf, o, workDir);
            string list = Engine.WriteListFile(o.Sources);
            string tmpTarDir = null;
            try
            {
                TryDelete(o.ArchivePath);
                if (o.Format >= 3 && o.Format <= 5)
                {
                    // TAR.GZ / TAR.XZ / TAR.BZ2: buat .tar sementara, lalu kompres
                    tmpTarDir = Engine.NewTempDir();
                    string baseName = Path.GetFileName(o.ArchivePath);
                    int cut = baseName.ToLowerInvariant().LastIndexOf(".tar.");
                    string tarName = (cut > 0 ? baseName.Substring(0, cut) : Path.GetFileNameWithoutExtension(baseName)) + ".tar";
                    string tarPath = Path.Combine(tmpTarDir, tarName);
                    pf.SetStage("Membuat TAR...");
                    RunResult r1 = Engine.Run7z("a", "-bsp1 -ttar " + Engine.Q(tarPath) + " " + Engine.Q("@" + list), workDir, pf.Report, pf.CancelEvent);
                    if (!r1.Ok) return r1;
                    string t = o.Format == 3 ? "gzip" : (o.Format == 4 ? "xz" : "bzip2");
                    string lv = Mx[o.Level] == "-mx0" ? "-mx1" : Mx[o.Level];
                    pf.SetStage("Mengompres " + t.ToUpperInvariant() + "...");
                    RunResult r2 = Engine.Run7z("a", "-bsp1 -t" + t + " " + lv + " -- " + Engine.Q(o.ArchivePath) + " " + Engine.Q(tarPath),
                        null, pf.Report, pf.CancelEvent);
                    if (r2.Canceled) TryDelete(o.ArchivePath);
                    return r2;
                }

                StringBuilder a = new StringBuilder();
                a.Append("-bsp1 ");
                string type = o.Format == 0 ? "zip" : (o.Format == 1 ? "7z" : "tar");
                a.Append("-t").Append(type).Append(' ');
                if (o.Format != 2) a.Append(Mx[o.Level]).Append(' ');
                if (o.Password.Length > 0 && o.Format != 2)
                {
                    a.Append(RealPass(o.Password));
                    if (o.Format == 0) a.Append("-mem=AES256 ");
                    if (o.Format == 1 && o.EncryptNames) a.Append("-mhe=on ");
                }
                if (o.VolumeMB > 0) a.Append("-v").Append(o.VolumeMB).Append("m ");
                if (o.Sfx && o.Format == 1) a.Append(Engine.Q("-sfx" + Engine.SfxModule)).Append(' ');
                if (o.Format == 1 || o.Format == 0) a.Append("-mmt=on ");
                a.Append(Engine.Q(o.ArchivePath)).Append(' ').Append(Engine.Q("@" + list));
                pf.SetStage("Membuat " + Path.GetFileName(o.ArchivePath));
                RunResult r = Engine.Run7z("a", a.ToString(), workDir, pf.Report, pf.CancelEvent);
                if (r.Canceled || !r.Ok) CleanupPartial(o.ArchivePath, o.VolumeMB > 0);
                return r;
            }
            finally
            {
                TryDelete(list);
                if (tmpTarDir != null) { try { Directory.Delete(tmpTarDir, true); } catch { } }
            }
        }

        static void CleanupPartial(string path, bool volumes)
        {
            TryDelete(path);
            if (!volumes) return;
            for (int i = 1; i < 10000; i++)
            {
                string v = path + "." + i.ToString("000");
                if (!File.Exists(v)) break;
                TryDelete(v);
            }
        }

        // RAR dibuat lewat Rar.exe resmi dari WinRAR yang terpasang
        static RunResult CreateRar(ProgressForm pf, CreateOptions o, string workDir)
        {
            string rar = Engine.RarExe;
            if (rar == null)
            {
                RunResult n = new RunResult(); n.ExitCode = 2;
                n.Error = "WinRAR (Rar.exe) tidak ditemukan. Instal WinRAR resmi untuk membuat arsip RAR.";
                return n;
            }
            string list = Engine.WriteListFile(o.Sources);
            try
            {
                TryDelete(o.ArchivePath);
                StringBuilder a = new StringBuilder();
                a.Append("a -idc -y -r -ep1 -scfl ");
                int[] lv = new int[] { 0, 1, 2, 3, 4, 5 };
                a.Append("-m").Append(lv[o.Level]).Append(' ');
                if (o.Password.Length > 0) a.Append(Engine.Q((o.EncryptNames ? "-hp" : "-p") + o.Password)).Append(' ');
                if (o.VolumeMB > 0) a.Append("-v").Append(o.VolumeMB).Append("m ");
                if (o.Sfx) a.Append("-sfx ");
                string target = o.ArchivePath;
                if (o.Sfx && target.ToLowerInvariant().EndsWith(".exe")) target = target.Substring(0, target.Length - 4) + ".rar";
                a.Append(Engine.Q(target)).Append(' ').Append(Engine.Q("@" + list));
                pf.SetStage("Membuat RAR " + Path.GetFileName(o.ArchivePath));
                RunResult r = Engine.Run(rar, a.ToString(), workDir, pf.Report, pf.CancelEvent);
                if (r.Canceled) TryDelete(target);
                return r;
            }
            finally { TryDelete(list); }
        }

        // Ekstrak item terpilih ke folder sementara (untuk lihat file / drag keluar / konversi)
        public static RunResult ExtractToTemp(ProgressForm pf, string archive, IList<string> names, string password, bool keepPaths, out string tempDir)
        {
            tempDir = Engine.NewTempDir();
            ExtractOptions o = new ExtractOptions();
            o.Dest = tempDir; o.KeepPaths = keepPaths; o.Overwrite = "-aoa"; o.Password = password;
            return Extract(pf, archive, o, names);
        }

        public static void RecycleFileOrFolder(string p)
        {
            try
            {
                if (Directory.Exists(p)) FileSystem.DeleteDirectory(p, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                else if (File.Exists(p)) FileSystem.DeleteFile(p, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            }
            catch { }
        }

        // Semua volume dari arsip pecahan (untuk dihapus setelah ekstrak)
        public static List<string> VolumeFiles(string archive)
        {
            List<string> r = new List<string>();
            r.Add(archive);
            try
            {
                string dir = Path.GetDirectoryName(archive);
                string name = Path.GetFileName(archive);
                System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(name, @"^(.*\.)(\d{3})$");
                if (m.Success)
                {
                    foreach (string f in Directory.GetFiles(dir, m.Groups[1].Value + "???"))
                        if (!r.Contains(f) && System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f), @"\.\d{3}$")) r.Add(f);
                }
                m = System.Text.RegularExpressions.Regex.Match(name, @"^(.*)\.part\d+\.rar$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    foreach (string f in Directory.GetFiles(dir, m.Groups[1].Value + ".part*.rar"))
                        if (!r.Contains(f)) r.Add(f);
                }
            }
            catch { }
            return r;
        }
    }
}
