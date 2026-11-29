using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PDFStudio
{
    /// <summary>
    /// Mendaftarkan PDF Studio sebagai aplikasi pembuka PDF (hanya di akun pengguna ini, tanpa hak admin).
    /// Windows 7: langsung dijadikan default.
    /// Windows 8/10/11: Windows mewajibkan pengguna memilih sendiri, jadi ditampilkan dialog "Open with".
    /// </summary>
    internal static class FileAssoc
    {
        private const string ProgId = "PDFStudio.Document";
        private const string AppKey = @"Software\PDFStudio\Capabilities";

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OPENASINFO
        {
            [MarshalAs(UnmanagedType.LPWStr)] public string pcszFile;
            [MarshalAs(UnmanagedType.LPWStr)] public string pcszClass;
            public int oaifInFlags;
        }

        private const int OAIF_ALLOW_REGISTRATION = 0x1;
        private const int OAIF_REGISTER_EXT = 0x2;
        private const int OAIF_FORCE_REGISTRATION = 0x8;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHOpenWithDialog(IntPtr hwndParent, ref OPENASINFO info);

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public static bool IsWindows7OrOlder
        {
            get
            {
                // Tanpa manifest, Windows 8/10/11 melaporkan versi 6.2, Windows 7 = 6.1.
                var v = Environment.OSVersion.Version;
                return v.Major < 6 || (v.Major == 6 && v.Minor <= 1);
            }
        }

        /// <summary>true bila exe dijalankan dari folder Downloads/Temp (sebaiknya dipindah dulu).</summary>
        public static bool RunningFromTemporaryPlace
        {
            get
            {
                string p = Application.ExecutablePath.ToLowerInvariant();
                return p.Contains(@"\downloads\") || p.StartsWith(Path.GetTempPath().ToLowerInvariant()) || p.Contains(@"\desktop\");
            }
        }

        public static void Register()
        {
            string exe = Application.ExecutablePath;
            string cmd = "\"" + exe + "\" \"%1\"";
            string icon = "\"" + exe + "\",0";

            Set(@"Software\Classes\" + ProgId, "", "Dokumen PDF (PDF Studio)");
            Set(@"Software\Classes\" + ProgId, "FriendlyTypeName", "Dokumen PDF");
            Set(@"Software\Classes\" + ProgId + @"\DefaultIcon", "", icon);
            Set(@"Software\Classes\" + ProgId + @"\shell\open\command", "", cmd);
            Set(@"Software\Classes\.pdf\OpenWithProgids", ProgId, "");

            Set(@"Software\Classes\Applications\PDFStudio.exe", "FriendlyAppName", "PDF Studio");
            Set(@"Software\Classes\Applications\PDFStudio.exe\shell\open\command", "", cmd);
            Set(@"Software\Classes\Applications\PDFStudio.exe\SupportedTypes", ".pdf", "");
            Set(@"Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Edit", "", "Edit dengan PDF Studio");
            Set(@"Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Edit", "Icon", icon);
            Set(@"Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Edit\command", "", cmd);
            Set(@"Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Merge", "", "Gabungkan dengan PDF Studio");
            Set(@"Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Merge", "Icon", icon);
            Set(@"Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Merge", "MultiSelectModel", "Player");
            Set(@"Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Merge\command", "", "\"" + exe + "\" --merge \"%1\"");

            Set(AppKey, "ApplicationName", "PDF Studio");
            Set(AppKey, "ApplicationDescription", "Baca, edit, gabung, kompres & konversi PDF. " + AppInfo.Credit);
            Set(AppKey, "ApplicationIcon", icon);
            Set(AppKey + @"\FileAssociations", ".pdf", ProgId);
            Set(@"Software\RegisteredApplications", "PDF Studio", AppKey);
            Notify();
        }

        /// <summary>Windows 7: langsung jadikan default.</summary>
        public static void SetDefaultWindows7()
        {
            // Simpan aplikasi PDF lama supaya bisa dikembalikan saat PDF Studio dihapus
            Try(() =>
            {
                string prev = null;
                using (var uc = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.pdf\UserChoice"))
                    if (uc != null) prev = uc.GetValue("Progid") as string;
                if (string.IsNullOrEmpty(prev))
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\.pdf")) if (k != null) prev = k.GetValue("") as string;
                if (string.IsNullOrEmpty(prev))
                    using (var k = Registry.ClassesRoot.OpenSubKey(".pdf")) if (k != null) prev = k.GetValue("") as string;
                if (!string.IsNullOrEmpty(prev) && prev != ProgId) Set(@"Software\PDFStudio\Settings", "PrevPdfDefault", prev);
            });
            Set(@"Software\Classes\.pdf", "", ProgId);
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.pdf\UserChoice", false);
            }
            catch { /* bila dikunci aplikasi lain, abaikan */ }
            Notify();
        }

        /// <summary>Tampilkan dialog "Open with" Windows untuk file PDF. false = gagal/dibatalkan.</summary>
        public static bool ShowOpenWithDialog(IWin32Window owner)
        {
            string sample = Path.Combine(Path.GetTempPath(), "Pilih-aplikasi-PDF.pdf");
            try
            {
                File.WriteAllBytes(sample, DemoPdf.Create());
                var info = new OPENASINFO
                {
                    pcszFile = sample,
                    pcszClass = null,
                    oaifInFlags = OAIF_ALLOW_REGISTRATION | OAIF_REGISTER_EXT | OAIF_FORCE_REGISTRATION
                };
                int hr = SHOpenWithDialog(owner == null ? IntPtr.Zero : owner.Handle, ref info);
                Notify();
                return hr == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                try { File.Delete(sample); } catch { }
            }
        }

        public static void OpenDefaultAppsSettings()
        {
            string[] targets =
            {
                "ms-settings:defaultapps?registeredAppUser=PDF%20Studio",
                "ms-settings:defaultapps"
            };
            foreach (var t in targets)
            {
                try { Process.Start(new ProcessStartInfo(t) { UseShellExecute = true }); return; }
                catch { }
            }
            try { Process.Start("control.exe", "/name Microsoft.DefaultPrograms"); } catch { }
        }

        /// <summary>Alur lengkap "jadikan default" (dipakai menu aplikasi dan installer).</summary>
        public static void MakeDefaultInteractive(IWin32Window owner, bool fromInstaller)
        {
            if (!fromInstaller && RunningFromTemporaryPlace &&
                MessageBox.Show(owner, "PDF Studio sedang dijalankan dari folder Downloads/Desktop/Temp:\n" + Application.ExecutablePath +
                                "\n\nSebaiknya pasang dengan PDFStudio-Setup.exe (otomatis ke C:\\Program Files), " +
                                "karena bila folder ini dipindah/dihapus, PDF tidak bisa dibuka.\n\nTetap lanjutkan dari lokasi ini?",
                                AppInfo.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            Register();
            if (IsWindows7OrOlder)
            {
                SetDefaultWindows7();
                MessageBox.Show(owner, "Selesai! PDF Studio sekarang menjadi aplikasi default untuk file PDF.\n\n" +
                    "Klik dua kali file PDF akan membukanya di PDF Studio (sebagai tab bila aplikasi sudah terbuka).",
                    AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            MessageBox.Show(owner, "Windows 10/11 mewajibkan Anda memilih sendiri aplikasi PDF.\n\n" +
                "Di jendela berikutnya:\n1. Pilih  PDF Studio\n2. Centang \"Always use this app\" (bila ada)\n3. Klik OK",
                AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (!ShowOpenWithDialog(owner))
            {
                OpenDefaultAppsSettings();
                MessageBox.Show(owner, "Bila jendela pilihan tidak muncul, atur di Settings yang baru terbuka:\n" +
                    "cari  .pdf  lalu pilih  PDF Studio.", AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        public static void Unregister()
        {
            var cu = Registry.CurrentUser;
            string prev = null;
            Try(() => { using (var k = cu.OpenSubKey(@"Software\PDFStudio\Settings")) if (k != null) prev = k.GetValue("PrevPdfDefault") as string; });
            Try(() => cu.DeleteSubKeyTree(@"Software\Classes\" + ProgId, false));
            Try(() => cu.DeleteSubKeyTree(@"Software\Classes\Applications\PDFStudio.exe", false));
            Try(() => cu.DeleteSubKeyTree(@"Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Edit", false));
            Try(() => cu.DeleteSubKeyTree(@"Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Merge", false));
            Try(() => cu.DeleteSubKeyTree(@"Software\PDFStudio", false));
            Try(() => { using (var k = cu.OpenSubKey(@"Software\Classes\.pdf\OpenWithProgids", true)) if (k != null) k.DeleteValue(ProgId, false); });
            Try(() => { using (var k = cu.OpenSubKey(@"Software\RegisteredApplications", true)) if (k != null) k.DeleteValue("PDF Studio", false); });
            Try(() =>
            {
                using (var k = cu.OpenSubKey(@"Software\Classes\.pdf", true))
                    if (k != null && (k.GetValue("") as string) == ProgId)
                    {
                        if (!string.IsNullOrEmpty(prev)) k.SetValue("", prev);   // kembalikan aplikasi PDF lama
                        else k.DeleteValue("", false);
                    }
            });
            Notify();
        }

        private static void Set(string key, string name, string value)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(key))
                k.SetValue(name, value);
        }

        private static void Try(Action a)
        {
            try { a(); } catch { }
        }

        private static void Notify()
        {
            try { SHChangeNotify(0x08000000 /* SHCNE_ASSOCCHANGED */, 0, IntPtr.Zero, IntPtr.Zero); } catch { }
        }
    }
}
