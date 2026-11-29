using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ArsipPro
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                MessageBox.Show("Terjadi kesalahan tak terduga:\r\n" + e.Exception.Message + "\r\n\r\nKirim tampilan ini ke Claude bila berulang.",
                    AppInfo.TitleWithVersion, MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Settings.Load();
            try
            {
                Run(args);
            }
            finally
            {
                Engine.CleanupTemp();
            }
        }

        static void Run(string[] args)
        {
            if (args.Length == 0) { Application.Run(new MainForm(null)); return; }

            string mode = args[0].ToLowerInvariant();
            List<string> paths = new List<string>();
            int start = mode.StartsWith("/") ? 1 : 0;
            for (int i = start; i < args.Length; i++)
            {
                string p = args[i];
                try { p = Path.GetFullPath(p); } catch { continue; }
                if (File.Exists(p) || Directory.Exists(p)) paths.Add(p);
            }
            if (start == 0)
            {
                // tanpa switch: arsip -> buka; file biasa -> buat arsip
                if (paths.Count == 1 && File.Exists(paths[0]) && Engine.IsArchiveFile(paths[0]))
                {
                    Application.Run(new MainForm(paths[0]));
                    return;
                }
                if (paths.Count == 0) { Application.Run(new MainForm(null)); return; }
                mode = "/add";
            }
            if (paths.Count == 0)
            {
                MessageBox.Show("File tidak ditemukan.", AppInfo.TitleWithVersion, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            switch (mode)
            {
                case "/add":
                case "/zip":
                    {
                        List<string> all = Collector.Collect(mode, paths);
                        if (all == null) return; // dikirim ke proses lain
                        if (mode == "/zip") Actions.QuickZip(null, all);
                        else Actions.CreateWithDialog(null, all);
                        return;
                    }
                case "/xhere":
                    Actions.QuickExtract(null, paths[0], Path.GetDirectoryName(paths[0]), false);
                    return;
                case "/xfolder":
                    Actions.QuickExtract(null, paths[0], Path.Combine(Path.GetDirectoryName(paths[0]), ExtractDialog.ArchiveBaseName(paths[0])), true);
                    return;
                case "/xask":
                    Actions.ExtractWithDialog(null, paths[0], null, null);
                    return;
                default:
                    Application.Run(new MainForm(paths[0]));
                    return;
            }
        }
    }

    // Menggabungkan banyak file yang dipilih di Explorer (Explorer menjalankan 1 proses per file)
    static class Collector
    {
        public static List<string> Collect(string mode, List<string> mine)
        {
            string name = "ArsipPro_" + mode.Trim('/') + "_" + Process.GetCurrentProcess().SessionId + "_" + Environment.UserName;
            bool owner;
            Mutex m = new Mutex(true, name + "_m", out owner);
            if (!owner)
            {
                try
                {
                    using (NamedPipeClientStream c = new NamedPipeClientStream(".", name, PipeDirection.Out))
                    {
                        c.Connect(3000);
                        byte[] data = Encoding.UTF8.GetBytes(string.Join("\n", mine.ToArray()) + "\n");
                        c.Write(data, 0, data.Length);
                        c.Flush();
                    }
                    return null;
                }
                catch
                {
                    return mine; // gagal kirim: proses ini jalan sendiri
                }
            }
            List<string> all = new List<string>(mine);
            try
            {
                DateTime last = DateTime.Now;
                while ((DateTime.Now - last).TotalMilliseconds < 700 && all.Count < 5000)
                {
                    using (NamedPipeServerStream s = new NamedPipeServerStream(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
                    {
                        IAsyncResult ar = s.BeginWaitForConnection(null, null);
                        if (!ar.AsyncWaitHandle.WaitOne(700))
                        {
                            break;
                        }
                        s.EndWaitForConnection(ar);
                        using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                        {
                            string text = sr.ReadToEnd();
                            if (text.Length > 200000) text = text.Substring(0, 200000);
                            foreach (string l in text.Split('\n'))
                            {
                                string p = l.Trim();
                                if (p.Length == 0) continue;
                                try { p = Path.GetFullPath(p); } catch { continue; }
                                if ((File.Exists(p) || Directory.Exists(p)) && !all.Contains(p)) all.Add(p);
                            }
                        }
                        last = DateTime.Now;
                    }
                }
            }
            catch { }
            finally
            {
                try { m.ReleaseMutex(); } catch { }
            }
            return all;
        }
    }

    // Aksi tingkat tinggi yang dipakai jendela utama dan menu klik kanan
    public static class Actions
    {
        static void Err(IWin32Window owner, string title, RunResult r)
        {
            if (r == null) return;
            if (r.Canceled) { MessageBox.Show(owner, "Dibatalkan.", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            MessageBox.Show(owner, title + "\r\n\r\n" + r.ErrorSummary, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        static bool IsPwProblem(RunResult r, ArchiveListing L)
        {
            return r.WrongPassword || (L.Entries.Count == 0 && r.AllText.ToLowerInvariant().Contains("encrypted"));
        }

        // Tes satu file terenkripsi (terkecil) dengan password tertentu
        static bool TestPw(string archive, string entryPath, string pw)
        {
            string list = Engine.WriteListFile(new string[] { entryPath });
            try
            {
                RunResult t = Engine.Run7z("t", Engine.PassArg(pw) + " " + Engine.Q(archive) + " " + Engine.Q("@" + list), null, null, null);
                return t.ExitCode == 0 || !t.WrongPassword;
            }
            finally { try { File.Delete(list); } catch { } }
        }

        // Pastikan password benar sebelum ekstrak: coba password tersimpan dulu, lalu tanya user.
        // Mengembalikan false bila batal / gagal.
        public static bool EnsurePassword(IWin32Window owner, string archive, ref string password, out ArchiveListing listing)
        {
            listing = null;
            PasswordStore.PendingSave = null;
            string name = Path.GetFileName(archive);
            ArchiveListing L;
            Cursor.Current = Cursors.WaitCursor;
            RunResult r = Ops.List(archive, password, out L);
            if (IsPwProblem(r, L))
            {
                // nama file ikut terenkripsi (7Z -mhe / RAR -hp)
                bool found = false;
                if (string.IsNullOrEmpty(password))
                {
                    foreach (string cand in PasswordStore.Candidates)
                    {
                        ArchiveListing L2;
                        RunResult r2 = Ops.List(archive, cand, out L2);
                        if (!IsPwProblem(r2, L2)) { password = cand; r = r2; L = L2; found = true; break; }
                    }
                }
                Cursor.Current = Cursors.Default;
                bool wrong = !found && !string.IsNullOrEmpty(password);
                while (!found)
                {
                    string pw = PasswordDialog.Ask(owner, name, wrong);
                    if (pw == null) return false;
                    Cursor.Current = Cursors.WaitCursor;
                    ArchiveListing L3;
                    RunResult r3 = Ops.List(archive, pw, out L3);
                    Cursor.Current = Cursors.Default;
                    if (!IsPwProblem(r3, L3)) { password = pw; r = r3; L = L3; found = true; }
                    else wrong = true;
                }
                PasswordStore.OnPasswordWorked(password, archive);
            }
            Cursor.Current = Cursors.Default;
            if (!r.Ok && L.Entries.Count == 0)
            {
                Err(owner, "Gagal membuka arsip:\r\n" + archive, r);
                return false;
            }
            listing = L;
            // File terenkripsi tapi nama terlihat (ZIP / RAR biasa): tes satu file terkecil
            ArchiveEntry smallest = null;
            foreach (ArchiveEntry e in L.Entries)
            {
                if (e.Encrypted && !e.IsDir && (smallest == null || e.Size < smallest.Size)) smallest = e;
            }
            if (smallest == null || L.HeadersEncrypted) return true;

            Cursor.Current = Cursors.WaitCursor;
            if (!string.IsNullOrEmpty(password) && TestPw(archive, smallest.Path, password))
            {
                Cursor.Current = Cursors.Default;
                PasswordStore.OnPasswordWorked(password, archive);
                return true;
            }
            if (string.IsNullOrEmpty(password))
            {
                foreach (string cand in PasswordStore.Candidates)
                {
                    if (TestPw(archive, smallest.Path, cand))
                    {
                        Cursor.Current = Cursors.Default;
                        password = cand;
                        PasswordStore.MarkUsed(cand);
                        return true;
                    }
                }
            }
            Cursor.Current = Cursors.Default;
            bool wrong2 = !string.IsNullOrEmpty(password);
            while (true)
            {
                string pw = PasswordDialog.Ask(owner, name, wrong2);
                if (pw == null) return false;
                Cursor.Current = Cursors.WaitCursor;
                bool ok = TestPw(archive, smallest.Path, pw);
                Cursor.Current = Cursors.Default;
                if (ok)
                {
                    password = pw;
                    PasswordStore.OnPasswordWorked(pw, archive);
                    return true;
                }
                wrong2 = true;
            }
        }

        public static string QuickOverwriteMode
        {
            get
            {
                string m = Settings.Get("QuickOverwrite", "ask");
                return System.Array.IndexOf(OverwriteDialog.ModeCodes, m) >= 0 ? m : "ask";
            }
        }

        public static bool RunExtract(IWin32Window owner, string archive, ExtractOptions o, IList<string> names)
        {
            // File tujuan sudah ada? tanyakan dulu (Timpa / Lewati / Ganti nama)
            JobWork job = ExtractPlanner.Plan(owner, archive, o, names);
            if (job == null) return false;
            RunResult r = ProgressForm.RunJob(owner, "Mengekstrak", job);
            if (r == null) return false;
            if (!r.Ok)
            {
                if (r.WrongPassword) MessageBox.Show(owner, "Password salah.", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                else Err(owner, "Ekstrak gagal / ada error:", r);
                return false;
            }
            if (r.ExitCode == 1) MessageBox.Show(owner, "Selesai dengan peringatan:\r\n\r\n" + r.ErrorSummary, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (o.DeleteArchive)
            {
                foreach (string v in Ops.VolumeFiles(archive)) Ops.RecycleFileOrFolder(v);
            }
            if (o.OpenAfter) OpenFolder(o.Dest);
            return true;
        }

        public static void QuickExtract(IWin32Window owner, string archive, string dest, bool openAfter)
        {
            string pw = "";
            ArchiveListing L;
            if (!EnsurePassword(owner, archive, ref pw, out L)) return;
            ExtractOptions o = new ExtractOptions();
            o.Dest = dest; o.KeepPaths = true; o.Overwrite = QuickOverwriteMode; o.Password = pw;
            o.OpenAfter = openAfter && Settings.GetBool("ExtractOpen", true);
            RunExtract(owner, archive, o, null);
        }

        public static void ExtractWithDialog(IWin32Window owner, string archive, IList<string> names, string knownPassword)
        {
            string pw = knownPassword ?? "";
            ArchiveListing L;
            if (!EnsurePassword(owner, archive, ref pw, out L)) return;
            ExtractOptions o;
            using (ExtractDialog d = new ExtractDialog(archive, names != null && names.Count > 0, pw.Length > 0, pw))
            {
                if (owner == null) d.StartPosition = FormStartPosition.CenterScreen;
                if (d.ShowDialog(owner) != DialogResult.OK) return;
                o = d.Options;
            }
            if (o.Password.Length == 0) o.Password = pw;
            RunExtract(owner, archive, o, names);
        }

        public static string CreateWithDialog(IWin32Window owner, IList<string> sources)
        {
            CreateOptions o;
            using (CreateDialog d = new CreateDialog(sources, CreateDialog.SuggestName(sources), false))
            {
                if (owner == null) d.StartPosition = FormStartPosition.CenterScreen;
                if (d.ShowDialog(owner) != DialogResult.OK) return null;
                o = d.Options;
            }
            return RunCreate(owner, o, null) ? o.ArchivePath : null;
        }

        public static bool RunCreate(IWin32Window owner, CreateOptions o, string workDir)
        {
            RunResult r = ProgressForm.RunJob(owner, "Membuat arsip", delegate(ProgressForm pf) { return Ops.Create(pf, o, workDir); });
            if (r == null) return false;
            if (!r.Ok) { Err(owner, "Gagal membuat arsip:", r); return false; }
            if (o.SavePassword) { PasswordStore.Add(Path.GetFileName(o.ArchivePath), o.Password); Settings.SetBool("SavePwDefault", true); Settings.Save(); }
            if (r.ExitCode == 1) MessageBox.Show(owner, "Selesai dengan peringatan (ada file yang dilewati):\r\n\r\n" + r.ErrorSummary, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (o.DeleteSource)
            {
                foreach (string s in o.Sources) Ops.RecycleFileOrFolder(s);
            }
            if (owner == null)
            {
                string shown = File.Exists(o.ArchivePath) ? o.ArchivePath : o.ArchivePath + ".001";
                SelectInExplorer(shown);
            }
            return true;
        }

        public static void QuickZip(IWin32Window owner, IList<string> sources)
        {
            CreateOptions o = new CreateOptions();
            o.Format = 0; o.Level = 3;
            string p = CreateDialog.SuggestName(sources);
            p = Path.Combine(Path.GetDirectoryName(p), Path.GetFileNameWithoutExtension(p) + ".zip");
            int n = 2;
            string basePath = p.Substring(0, p.Length - 4);
            while (File.Exists(p)) { p = basePath + " (" + n + ").zip"; n++; }
            o.ArchivePath = p;
            o.Sources.AddRange(sources);
            RunCreate(owner, o, null);
        }

        public static void OpenFolder(string dir)
        {
            try { if (Directory.Exists(dir)) Process.Start("explorer.exe", Engine.Q(dir)); } catch { }
        }

        public static void SelectInExplorer(string file)
        {
            try { if (File.Exists(file)) Process.Start("explorer.exe", "/select," + Engine.Q(file)); } catch { }
        }

        public static void OpenFile(IWin32Window owner, string path)
        {
            if (Engine.IsRiskyToOpen(path))
            {
                DialogResult r = MessageBox.Show(owner,
                    "File ini dapat menjalankan program:\r\n" + Path.GetFileName(path) +
                    "\r\n\r\nBuka hanya bila Anda yakin asal arsip ini aman. Tetap buka?",
                    AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (r != DialogResult.Yes) return;
            }
            try
            {
                ProcessStartInfo si = new ProcessStartInfo(path);
                si.UseShellExecute = true;
                si.WorkingDirectory = Path.GetDirectoryName(path);
                Process.Start(si);
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, "Tidak bisa membuka file:\r\n" + ex.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
