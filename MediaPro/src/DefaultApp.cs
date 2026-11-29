using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MediaPro
{
    /// <summary>
    /// Menjadikan MediaPro pemutar default.
    /// Windows 7: langsung diterapkan untuk pengguna ini (tanpa hak admin).
    /// Windows 8/10/11: Windows melarang aplikasi mengubah default sendiri, jadi MediaPro
    /// didaftarkan lalu halaman Default Apps dibuka agar pengguna tinggal memilih.
    /// </summary>
    internal static class DefaultApp
    {
        public static readonly string[] Exts = {
            ".avi", ".mkv", ".mp4", ".m4v", ".mov", ".wmv", ".flv", ".f4v", ".webm", ".mpg", ".mpeg", ".ts", ".m2ts", ".mts",
            ".vob", ".3gp", ".ogv", ".rm", ".rmvb", ".asf", ".divx", ".mp3", ".wav", ".flac", ".aac", ".m4a", ".ogg", ".opus",
            ".wma", ".ape", ".ac3", ".mka", ".m3u", ".m3u8", ".pls" };

        private const string CapKey = @"Software\MediaPro\Capabilities";

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

        public static bool IsWin7OrOlder
        {
            get { Version v = Environment.OSVersion.Version; return v.Major < 6 || (v.Major == 6 && v.Minor < 2); }
        }

        private static readonly string[] AudioExts = { ".mp3", ".wav", ".flac", ".aac", ".m4a", ".ogg", ".opus", ".wma", ".ape", ".ac3", ".mka" };
        private static readonly string[] ListExts = { ".m3u", ".m3u8", ".pls" };

        private static string ProgIdFor(string ext) { return "MediaPro" + ext; }

        private static string Describe(string ext)
        {
            string u = ext.Substring(1).ToUpperInvariant();
            if (Array.IndexOf(ListExts, ext) >= 0) return "Playlist " + u + " (MediaPro)";
            if (Array.IndexOf(AudioExts, ext) >= 0) return "Audio " + u + " (MediaPro)";
            return "Video " + u + " (MediaPro)";
        }

        /// <summary>Daftarkan ProgID per jenis file (ikon berlabel format) + Capabilities di HKCU (tanpa admin).</summary>
        private static void Register()
        {
            string exe = Application.ExecutablePath;
            string iconDir = Path.Combine(Path.GetDirectoryName(exe), "icons");
            RegistryKey cu = Registry.CurrentUser;
            using (RegistryKey k = cu.CreateSubKey(CapKey))
            {
                k.SetValue("ApplicationName", AppInfo.Name);
                k.SetValue("ApplicationDescription", "Pemutar video & musik. " + AppInfo.Credit);
                k.SetValue("ApplicationIcon", exe + ",0");
            }
            using (RegistryKey ra = cu.CreateSubKey(@"Software\RegisteredApplications")) ra.SetValue(AppInfo.Name, CapKey);
            using (RegistryKey fa = cu.CreateSubKey(CapKey + @"\FileAssociations"))
            {
                foreach (string e in Exts)
                {
                    string pid = ProgIdFor(e);
                    string ico = Path.Combine(iconDir, e.Substring(1) + ".ico");
                    using (RegistryKey k = cu.CreateSubKey(@"Software\Classes\" + pid)) k.SetValue("", Describe(e));
                    using (RegistryKey k = cu.CreateSubKey(@"Software\Classes\" + pid + @"\DefaultIcon")) k.SetValue("", File.Exists(ico) ? ico : exe + ",0");
                    using (RegistryKey k = cu.CreateSubKey(@"Software\Classes\" + pid + @"\shell\open\command")) k.SetValue("", "\"" + exe + "\" \"%1\"");
                    using (RegistryKey k = cu.CreateSubKey(@"Software\Classes\" + e + @"\OpenWithProgids")) k.SetValue(pid, "");
                    fa.SetValue(e, pid);
                }
            }
        }

        public static void Run(IWin32Window owner)
        {
            try
            {
                if (IsWin7OrOlder)
                {
                    if (MessageBox.Show(owner, "Jadikan " + AppInfo.Name + " pemutar default untuk " + Exts.Length +
                        " jenis file video, musik dan playlist?", AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    Register();
                    foreach (string e in Exts)
                    {
                        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + e)) k.SetValue("", ProgIdFor(e));
                        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\" + e + @"\UserChoice", false);
                    }
                    SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
                    MessageBox.Show(owner, "Selesai. File video & musik sekarang langsung terbuka dengan " + AppInfo.Name + ".",
                        AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Register();
                SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
                MessageBox.Show(owner, "Windows 8/10/11 tidak mengizinkan aplikasi mengubah pemutar default sendiri.\r\n\r\n" +
                    "Halaman Default Apps akan dibuka. Pilih \"" + AppInfo.Name + "\" untuk Video player dan Music player " +
                    "(Windows 11: klik " + AppInfo.Name + " lalu \"Set default\").", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Version v = Environment.OSVersion.Version;
                if (v.Major >= 10) Process.Start("ms-settings:defaultapps?registeredAppUser=" + Uri.EscapeDataString(AppInfo.Name));
                else Process.Start("control.exe", "/name Microsoft.DefaultPrograms /page pageDefaultProgram");
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, "Gagal mengatur pemutar default: " + ex.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
