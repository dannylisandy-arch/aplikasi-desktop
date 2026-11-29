using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace ArsipPro
{
    public delegate void ProgressHandler(int percent, string info);

    public class ArchiveEntry
    {
        public string Path = "";       // path lengkap di dalam arsip, pemisah '\'
        public string Name = "";
        public bool IsDir;
        public bool Implicit;          // folder yang tidak punya entri sendiri di arsip
        public long Size;
        public long Packed;
        public DateTime Modified = DateTime.MinValue;
        public string Crc = "";
        public bool Encrypted;
        public string Method = "";
        public string Attributes = "";
    }

    public class ArchiveListing
    {
        public string Type = "";
        public long PhysicalSize;
        public bool Solid;
        public bool MultiVolume;
        public int Volumes;
        public string Comment = "";
        public bool HeadersEncrypted;
        public List<ArchiveEntry> Entries = new List<ArchiveEntry>();
    }

    public class RunResult
    {
        public int ExitCode;
        public string Output = "";
        public string Error = "";
        public bool Canceled;

        public bool Ok { get { return !Canceled && (ExitCode == 0 || ExitCode == 1); } }
        public string AllText { get { return Output + "\r\n" + Error; } }

        public bool WrongPassword
        {
            get { return Engine.LooksLikeWrongPassword(AllText); }
        }

        // Ringkasan error yang bisa dibaca user
        public string ErrorSummary
        {
            get
            {
                StringBuilder sb = new StringBuilder();
                string[] lines = AllText.Replace("\r", "").Split('\n');
                int n = 0;
                bool takeNext = false;
                foreach (string l0 in lines)
                {
                    string l = l0.Trim();
                    if (l.Length == 0) continue;
                    string low = l.ToLowerInvariant();
                    if (takeNext && !low.StartsWith("scan warnings") && !low.StartsWith("warnings:") && !low.StartsWith("errors:"))
                    {
                        // baris sesudah WARNING/ERROR biasanya berisi nama file yang bermasalah
                        sb.AppendLine("   -> " + l);
                        takeNext = false;
                        n++;
                        continue;
                    }
                    takeNext = false;
                    if (low.StartsWith("warning:") || low.StartsWith("error:")) takeNext = true;
                    if (low.Contains("error") || low.Contains("cannot") || low.Contains("can not") ||
                        low.Contains("wrong") || low.Contains("unsupported") || low.Contains("not implemented") ||
                        low.Contains("warning") || low.Contains("is not archive") || low.Contains("unexpected"))
                    {
                        sb.AppendLine(l);
                        n++;
                        if (n > 25) { sb.AppendLine("..."); break; }
                    }
                }
                if (sb.Length == 0) sb.AppendLine("Kode keluar: " + ExitCode);
                return sb.ToString();
            }
        }
    }

    public static class Engine
    {
        public static readonly string[] ArchiveExts = new string[] {
            ".zip", ".rar", ".7z", ".tar", ".gz", ".tgz", ".bz2", ".tbz", ".tbz2", ".xz", ".txz",
            ".z", ".taz", ".lzma", ".iso", ".cab", ".arj", ".lzh", ".lha", ".wim", ".jar", ".apk",
            ".dmg", ".cpio", ".rpm", ".deb", ".zst", ".001", ".xpi", ".epub", ".msi", ".vhd", ".udf" };

        // Format yang bisa dimodifikasi (tambah/hapus/rename) oleh 7-Zip
        public static readonly string[] WritableTypes = new string[] { "zip", "7z", "tar", "wim" };

        public static string AppDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string SevenZipExe
        {
            get { return System.IO.Path.Combine(System.IO.Path.Combine(AppDir, "7zip"), "7z.exe"); }
        }

        public static string SfxModule
        {
            get { return System.IO.Path.Combine(System.IO.Path.Combine(AppDir, "7zip"), "7z.sfx"); }
        }

        public static bool SevenZipAvailable
        {
            get { return File.Exists(SevenZipExe) && File.Exists(System.IO.Path.Combine(System.IO.Path.Combine(AppDir, "7zip"), "7z.dll")); }
        }

        static string rarCache;
        static bool rarSearched;

        // Rar.exe dari WinRAR (opsional, untuk MEMBUAT arsip .rar). Format RAR milik RARLAB
        // sehingga pembuatan RAR hanya bisa lewat WinRAR resmi yang sudah terpasang.
        public static string RarExe
        {
            get
            {
                if (rarSearched) return rarCache;
                rarSearched = true;
                List<string> cands = new List<string>();
                try
                {
                    string[] keys = new string[] { @"SOFTWARE\WinRAR", @"SOFTWARE\WOW6432Node\WinRAR" };
                    foreach (string k in keys)
                    {
                        using (RegistryKey rk = Registry.LocalMachine.OpenSubKey(k))
                        {
                            if (rk == null) continue;
                            foreach (string vn in new string[] { "exe64", "exe32" })
                            {
                                string v = rk.GetValue(vn) as string;
                                if (!string.IsNullOrEmpty(v)) cands.Add(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(v), "Rar.exe"));
                            }
                        }
                    }
                }
                catch { }
                string pf = Environment.GetEnvironmentVariable("ProgramW6432");
                if (!string.IsNullOrEmpty(pf)) cands.Add(System.IO.Path.Combine(pf, @"WinRAR\Rar.exe"));
                cands.Add(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"WinRAR\Rar.exe"));
                string pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
                if (!string.IsNullOrEmpty(pf86)) cands.Add(System.IO.Path.Combine(pf86, @"WinRAR\Rar.exe"));
                foreach (string c in cands)
                {
                    try { if (File.Exists(c)) { rarCache = c; break; } } catch { }
                }
                return rarCache;
            }
        }

        public static bool IsArchiveFile(string path)
        {
            string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
            foreach (string e in ArchiveExts) if (e == ext) return true;
            if (Regex.IsMatch(ext, @"^\.(r\d\d|z\d\d|\d\d\d)$")) return true;
            return false;
        }

        public static bool IsWritableType(string type)
        {
            string t = (type ?? "").ToLowerInvariant();
            foreach (string w in WritableTypes) if (w == t) return true;
            return false;
        }

        public static bool LooksLikeWrongPassword(string text)
        {
            string t = (text ?? "").ToLowerInvariant();
            return t.Contains("wrong password") || t.Contains("can not open encrypted archive") ||
                   t.Contains("cannot open encrypted archive") || t.Contains("incorrect password") ||
                   t.Contains("the specified password is incorrect") || t.Contains("checksum error in the encrypted file");
        }

        // Quoting argumen sesuai aturan CommandLineToArgvW
        public static string Q(string arg)
        {
            if (arg == null) arg = "";
            if (arg.Length > 0 && arg.IndexOfAny(new char[] { ' ', '\t', '"' }) < 0) return arg;
            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            int bs = 0;
            foreach (char c in arg)
            {
                if (c == '\\') { bs++; continue; }
                if (c == '"') { sb.Append('\\', bs * 2 + 1); sb.Append('"'); bs = 0; continue; }
                if (bs > 0) { sb.Append('\\', bs); bs = 0; }
                sb.Append(c);
            }
            if (bs > 0) sb.Append('\\', bs * 2);
            sb.Append('"');
            return sb.ToString();
        }

        // Password selalu dikirim (dummy bila tidak ada) supaya 7-Zip tidak menunggu input di konsol
        public static string PassArg(string password)
        {
            if (string.IsNullOrEmpty(password)) return "-p" + "__arsippro_no_password__";
            return Q("-p" + password);
        }

        // File daftar (UTF-8) untuk banyak nama file -> aman dari batas panjang command line
        public static string WriteListFile(IList<string> names)
        {
            string dir = TempRoot;
            string f = System.IO.Path.Combine(dir, "list_" + Guid.NewGuid().ToString("N") + ".txt");
            StringBuilder sb = new StringBuilder();
            foreach (string n in names) sb.Append(n).Append("\r\n");
            File.WriteAllText(f, sb.ToString(), new UTF8Encoding(false));
            return f;
        }

        public static string TempRoot
        {
            get
            {
                string d = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ArsipPro_" + Process.GetCurrentProcess().Id);
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }

        public static string NewTempDir()
        {
            string d = System.IO.Path.Combine(TempRoot, Guid.NewGuid().ToString("N").Substring(0, 12));
            Directory.CreateDirectory(d);
            return d;
        }

        public static void CleanupTemp()
        {
            try
            {
                string d = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ArsipPro_" + Process.GetCurrentProcess().Id);
                if (Directory.Exists(d)) Directory.Delete(d, true);
            }
            catch { }
            // bersihkan sisa folder temp lama (proses yang sudah tidak jalan, lebih dari 1 hari)
            try
            {
                foreach (string d in Directory.GetDirectories(System.IO.Path.GetTempPath(), "ArsipPro_*"))
                {
                    try
                    {
                        if (Directory.GetLastWriteTime(d) < DateTime.Now.AddDays(-1)) Directory.Delete(d, true);
                    }
                    catch { }
                }
            }
            catch { }
        }

        // ================== MENJALANKAN PROSES ==================
        public static RunResult Run(string exe, string args, string workDir, ProgressHandler progress, ManualResetEvent cancel)
        {
            RunResult r = new RunResult();
            Process p = new Process();
            p.StartInfo.FileName = exe;
            p.StartInfo.Arguments = args;
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.CreateNoWindow = true;
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            p.StartInfo.RedirectStandardInput = true;
            p.StartInfo.StandardOutputEncoding = Encoding.UTF8;
            p.StartInfo.StandardErrorEncoding = Encoding.UTF8;
            if (!string.IsNullOrEmpty(workDir)) p.StartInfo.WorkingDirectory = workDir;
            p.Start();
            try { p.StandardInput.Close(); } catch { }

            StringBuilder outSb = new StringBuilder();
            StringBuilder errSb = new StringBuilder();
            StreamReader so = p.StandardOutput;
            StreamReader se = p.StandardError;

            Thread tOut = new Thread(delegate() { ReadStream(so, outSb, progress); });
            Thread tErr = new Thread(delegate() { ReadStream(se, errSb, null); });
            tOut.IsBackground = true; tErr.IsBackground = true;
            tOut.Start(); tErr.Start();

            while (!p.WaitForExit(150))
            {
                if (cancel != null && cancel.WaitOne(0))
                {
                    try { p.Kill(); } catch { }
                    r.Canceled = true;
                    break;
                }
            }
            try { p.WaitForExit(); } catch { }
            tOut.Join(3000); tErr.Join(3000);
            try { r.ExitCode = p.ExitCode; } catch { r.ExitCode = -1; }
            p.Dispose();
            lock (outSb) r.Output = outSb.ToString();
            lock (errSb) r.Error = errSb.ToString();
            return r;
        }

        static readonly Regex PctRe = new Regex(@"^\s*(\d{1,3})%\s*(.*)$");

        static void ReadStream(StreamReader sr, StringBuilder store, ProgressHandler progress)
        {
            char[] buf = new char[4096];
            StringBuilder seg = new StringBuilder();
            try
            {
                int n;
                while ((n = sr.Read(buf, 0, buf.Length)) > 0)
                {
                    for (int i = 0; i < n; i++)
                    {
                        char c = buf[i];
                        if (c == '\b' || c == '\r' || c == '\n')
                        {
                            Flush(seg, store, progress, c == '\n');
                        }
                        else seg.Append(c);
                    }
                }
                Flush(seg, store, progress, true);
            }
            catch { }
        }

        static void Flush(StringBuilder seg, StringBuilder store, ProgressHandler progress, bool newline)
        {
            if (seg.Length == 0) { if (newline) lock (store) { if (store.Length < 2000000) store.Append("\r\n"); } return; }
            string s = seg.ToString();
            seg.Length = 0;
            Match m = PctRe.Match(s);
            if (m.Success)
            {
                if (progress != null)
                {
                    int pct;
                    int.TryParse(m.Groups[1].Value, out pct);
                    if (pct > 100) pct = 100;
                    string info = m.Groups[2].Value.Trim();
                    // format 7z: "12 + nama\file" / "12 - nama"
                    Match m2 = Regex.Match(info, @"^\d+\s+[+\-=UTAR]\s+(.*)$");
                    if (m2.Success) info = m2.Groups[1].Value;
                    progress(pct, info);
                }
                return;
            }
            if (s.Trim().Length == 0) return;
            lock (store)
            {
                if (store.Length < 2000000) { store.Append(s); if (newline) store.Append("\r\n"); }
            }
        }

        // cmd = perintah 7z (x, e, a, d, rn, t, l, h); rest = switch + arsip + file.
        // Switch umum disisipkan langsung setelah perintah supaya "--" di 'rest' tetap aman.
        public static RunResult Run7z(string cmd, string rest, string workDir, ProgressHandler progress, ManualResetEvent cancel)
        {
            if (!SevenZipAvailable)
            {
                RunResult r = new RunResult();
                r.ExitCode = 2;
                r.Error = "Komponen 7-Zip tidak ditemukan di folder:\r\n" + System.IO.Path.Combine(AppDir, "7zip") +
                          "\r\nInstal ulang ArsipPro atau jalankan 1-AMBIL-KOMPONEN.bat lalu build ulang.";
                return r;
            }
            return Run(SevenZipExe, cmd + " -sccUTF-8 -scsUTF-8 -bb0 " + rest, workDir, progress, cancel);
        }

        // ================== DAFTAR ISI ARSIP ==================
        public static ArchiveListing ParseList(string output)
        {
            ArchiveListing L = new ArchiveListing();
            string[] lines = output.Replace("\r", "").Split('\n');
            bool inEntries = false;
            bool inHeader = false;
            ArchiveEntry cur = null;
            foreach (string line in lines)
            {
                if (!inEntries)
                {
                    if (line == "--") { inHeader = true; continue; }
                    if (line.StartsWith("----------")) { inEntries = true; inHeader = false; continue; }
                    if (inHeader)
                    {
                        string k, v;
                        if (!SplitKv(line, out k, out v)) continue;
                        if (k == "Type") L.Type = v;
                        else if (k == "Physical Size") long.TryParse(v, out L.PhysicalSize);
                        else if (k == "Solid") L.Solid = v == "+";
                        else if (k == "Multivolume") L.MultiVolume = v == "+";
                        else if (k == "Volumes") int.TryParse(v, out L.Volumes);
                        else if (k == "Comment") L.Comment = v;
                        else if (k == "Encrypted") L.HeadersEncrypted = v == "+";
                    }
                    continue;
                }
                if (line.Length == 0) { if (cur != null) { AddEntry(L, cur); cur = null; } continue; }
                string key, val;
                if (!SplitKv(line, out key, out val)) continue;
                if (key == "Path") { if (cur != null) AddEntry(L, cur); cur = new ArchiveEntry(); cur.Path = val; continue; }
                if (cur == null) continue;
                switch (key)
                {
                    case "Folder": cur.IsDir = val == "+"; break;
                    case "Size": long.TryParse(val, out cur.Size); break;
                    case "Packed Size": long.TryParse(val, out cur.Packed); break;
                    case "Modified": cur.Modified = ParseDate(val); break;
                    case "CRC": cur.Crc = val; break;
                    case "Encrypted": cur.Encrypted = val == "+"; break;
                    case "Method": cur.Method = val; break;
                    case "Attributes":
                        cur.Attributes = val;
                        if (val.StartsWith("D")) cur.IsDir = true;
                        break;
                }
            }
            if (cur != null) AddEntry(L, cur);
            return L;
        }

        static void AddEntry(ArchiveListing L, ArchiveEntry e)
        {
            string p = e.Path.Replace('/', '\\').Trim('\\');
            if (p.Length == 0) return;
            e.Path = p;
            int i = p.LastIndexOf('\\');
            e.Name = i >= 0 ? p.Substring(i + 1) : p;
            L.Entries.Add(e);
        }

        static bool SplitKv(string line, out string k, out string v)
        {
            int i = line.IndexOf(" = ");
            if (i < 0)
            {
                if (line.EndsWith(" =")) { k = line.Substring(0, line.Length - 2); v = ""; return true; }
                k = null; v = null; return false;
            }
            k = line.Substring(0, i);
            v = line.Substring(i + 3);
            return true;
        }

        static DateTime ParseDate(string v)
        {
            if (string.IsNullOrEmpty(v)) return DateTime.MinValue;
            string s = v.Length >= 19 ? v.Substring(0, 19) : v;
            DateTime d;
            if (DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            return DateTime.MinValue;
        }

        public static string FormatSize(long b)
        {
            if (b < 1024) return b + " B";
            double v = b / 1024.0;
            string[] u = new string[] { "KB", "MB", "GB", "TB" };
            int i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
            return v.ToString(v >= 100 ? "0" : "0.0", CultureInfo.InvariantCulture) + " " + u[i];
        }

        public static bool IsValidFileName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Trim().Length == 0) return false;
            if (name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0) return false;
            if (name == "." || name == "..") return false;
            if (name.Length > 240) return false;
            return true;
        }

        // Ekstensi yang dapat menjalankan kode -> minta konfirmasi sebelum dibuka
        public static bool IsRiskyToOpen(string path)
        {
            string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
            string[] risky = new string[] { ".exe", ".com", ".bat", ".cmd", ".scr", ".pif", ".msi", ".msp", ".js", ".jse",
                ".vbs", ".vbe", ".wsf", ".wsh", ".ps1", ".psm1", ".hta", ".lnk", ".url", ".reg", ".cpl", ".jar", ".dll",
                ".sys", ".inf", ".scf", ".application", ".gadget", ".msc", ".docm", ".xlsm", ".pptm", ".iso", ".vhd" };
            foreach (string r in risky) if (r == ext) return true;
            return false;
        }
    }
}
