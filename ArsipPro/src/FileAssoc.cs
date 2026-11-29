using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ArsipPro
{
    // Asosiasi file & menu klik kanan untuk pengguna saat ini (HKCU, tanpa admin)
    public static class FileAssoc
    {
        public static readonly string[] AssocExts = new string[] {
            ".zip", ".rar", ".7z", ".tar", ".gz", ".tgz", ".bz2", ".tbz2", ".xz", ".txz", ".iso", ".cab",
            ".arj", ".lzh", ".lha", ".z", ".wim", ".001" };

        public const string ProgIdPrefix = "ArsipPro.";

        [DllImport("shell32.dll")]
        static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        static string ExePath { get { return Process.GetCurrentProcess().MainModule.FileName; } }

        public static bool IsWin7OrOlder
        {
            get
            {
                Version v = Environment.OSVersion.Version;
                return v.Major < 6 || (v.Major == 6 && v.Minor <= 1);
            }
        }

        static void RegisterProgIds(RegistryKey classes)
        {
            string exe = ExePath;
            foreach (string ext in AssocExts)
            {
                string pid = ProgIdPrefix + ext.TrimStart('.').ToUpperInvariant();
                using (RegistryKey k = classes.CreateSubKey(pid))
                {
                    k.SetValue("", "Arsip " + ext.TrimStart('.').ToUpperInvariant() + " (ArsipPro)");
                    using (RegistryKey di = k.CreateSubKey("DefaultIcon")) di.SetValue("", "\"" + exe + "\",0");
                    using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\" \"%1\"");
                }
                using (RegistryKey e = classes.CreateSubKey(ext + @"\OpenWithProgids"))
                    e.SetValue(pid, new byte[0], RegistryValueKind.None);
            }
            using (RegistryKey app = classes.CreateSubKey(@"Applications\ArsipPro.exe\shell\open\command"))
                app.SetValue("", "\"" + exe + "\" \"%1\"");
        }

        static void RegisterCapabilities(RegistryKey root)
        {
            using (RegistryKey cap = root.CreateSubKey(@"Software\ArsipPro\Capabilities"))
            {
                cap.SetValue("ApplicationName", "ArsipPro");
                cap.SetValue("ApplicationDescription", "ArsipPro - kompres & ekstrak ZIP, RAR, 7Z");
                using (RegistryKey fa = cap.CreateSubKey("FileAssociations"))
                {
                    foreach (string ext in AssocExts) fa.SetValue(ext, ProgIdPrefix + ext.TrimStart('.').ToUpperInvariant());
                }
            }
            using (RegistryKey ra = root.CreateSubKey(@"Software\RegisteredApplications"))
                ra.SetValue("ArsipPro", @"Software\ArsipPro\Capabilities");
        }

        // Jadikan default untuk pengguna ini. Win7: langsung. Win8+: buka Pengaturan Windows (aturan Windows).
        public static string MakeDefault()
        {
            using (RegistryKey classes = Registry.CurrentUser.CreateSubKey(@"Software\Classes"))
            {
                RegisterProgIds(classes);
                RegisterCapabilities(Registry.CurrentUser);
                if (IsWin7OrOlder)
                {
                    using (RegistryKey backup = Registry.CurrentUser.CreateSubKey(@"Software\ArsipPro\PreviousDefaults"))
                    {
                        foreach (string ext in AssocExts)
                        {
                            using (RegistryKey e = classes.CreateSubKey(ext))
                            {
                                string old = e.GetValue("") as string;
                                if (!string.IsNullOrEmpty(old) && !old.StartsWith(ProgIdPrefix) && backup.GetValue(ext) == null)
                                    backup.SetValue(ext, old);
                                e.SetValue("", ProgIdPrefix + ext.TrimStart('.').ToUpperInvariant());
                            }
                            try
                            {
                                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\" + ext + @"\UserChoice", false);
                            }
                            catch { }
                        }
                    }
                }
            }
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
            if (IsWin7OrOlder) return "ArsipPro sekarang menjadi aplikasi default untuk ZIP, RAR, 7Z dan format arsip lain.";
            Version v = Environment.OSVersion.Version;
            try
            {
                if (v.Major >= 10) Process.Start("ms-settings:defaultapps?registeredAppUser=ArsipPro");
                else Process.Start("control.exe", "/name Microsoft.DefaultPrograms /page pageDefaultProgram");
            }
            catch
            {
                try { Process.Start("ms-settings:defaultapps"); } catch { }
            }
            return "Windows 8/10/11 tidak mengizinkan aplikasi mengubah default sendiri.\r\n" +
                   "Jendela Pengaturan Windows sudah dibuka: pilih ArsipPro untuk .zip, .rar, .7z, dst.\r\n\r\n" +
                   "Cara cepat lain: klik kanan file .zip > Open with > Choose another app > ArsipPro > centang 'Always use this app'.";
        }

        // ===== Menu klik kanan Explorer (per pengguna) =====
        public static bool ContextMenuInstalled
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\*\shell\ArsipPro.Add"))
                    if (k != null) return true;
                using (RegistryKey k2 = Registry.LocalMachine.OpenSubKey(@"Software\Classes\*\shell\ArsipPro.Add"))
                    return k2 != null;
            }
        }

        public static void InstallContextMenu()
        {
            string exe = ExePath;
            using (RegistryKey classes = Registry.CurrentUser.CreateSubKey(@"Software\Classes"))
            {
                Verb(classes, @"*\shell\ArsipPro.Add", "ArsipPro: Tambah ke arsip...", "\"" + exe + "\" /add \"%1\"", exe);
                Verb(classes, @"Directory\shell\ArsipPro.Add", "ArsipPro: Tambah ke arsip...", "\"" + exe + "\" /add \"%1\"", exe);
                Verb(classes, @"Directory\shell\ArsipPro.Zip", "ArsipPro: Kompres jadi ZIP", "\"" + exe + "\" /zip \"%1\"", exe);
                foreach (string ext in AssocExts)
                {
                    string b = @"SystemFileAssociations\" + ext + @"\shell\";
                    Verb(classes, b + "ArsipPro.XHere", "ArsipPro: Ekstrak di sini", "\"" + exe + "\" /xhere \"%1\"", exe);
                    Verb(classes, b + "ArsipPro.XFolder", "ArsipPro: Ekstrak ke folder sendiri", "\"" + exe + "\" /xfolder \"%1\"", exe);
                    Verb(classes, b + "ArsipPro.XAsk", "ArsipPro: Ekstrak ke...", "\"" + exe + "\" /xask \"%1\"", exe);
                }
            }
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        static void Verb(RegistryKey classes, string path, string text, string cmd, string exe)
        {
            using (RegistryKey k = classes.CreateSubKey(path))
            {
                k.SetValue("MUIVerb", text);
                k.SetValue("Icon", "\"" + exe + "\",0");
                using (RegistryKey c = k.CreateSubKey("command")) c.SetValue("", cmd);
            }
        }

        public static void RemoveContextMenu()
        {
            using (RegistryKey classes = Registry.CurrentUser.OpenSubKey(@"Software\Classes", true))
            {
                if (classes == null) return;
                List<string> paths = new List<string>();
                paths.Add(@"*\shell\ArsipPro.Add");
                paths.Add(@"Directory\shell\ArsipPro.Add");
                paths.Add(@"Directory\shell\ArsipPro.Zip");
                foreach (string ext in AssocExts)
                {
                    string b = @"SystemFileAssociations\" + ext + @"\shell\";
                    paths.Add(b + "ArsipPro.XHere"); paths.Add(b + "ArsipPro.XFolder"); paths.Add(b + "ArsipPro.XAsk");
                }
                foreach (string p in paths) { try { classes.DeleteSubKeyTree(p, false); } catch { } }
            }
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }
    }
}
