using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GaleriPro
{
    class MetaInfo
    {
        public int Rating;
        public string Label = "";
        public string Tags = "";
        public bool IsEmpty { get { return Rating == 0 && Label.Length == 0 && Tags.Length == 0; } }
    }

    // Katalog rating/label/tag + pengaturan, disimpan di %AppData%\GaleriPro
    static class Db
    {
        static Dictionary<string, MetaInfo> map = new Dictionary<string, MetaInfo>(StringComparer.OrdinalIgnoreCase);
        static Dictionary<string, string> settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // perubahan proses ini saja; digabung ke file saat simpan (aman dipakai bersamaan oleh mode tray)
        static Dictionary<string, MetaInfo> dirtyMeta = new Dictionary<string, MetaInfo>(StringComparer.OrdinalIgnoreCase);
        static HashSet<string> dirtySettings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static string Dir;
        static string metaFile, settingsFile;
        public static readonly string[] Labels = { "", "Merah", "Kuning", "Hijau", "Biru", "Ungu" };

        public static void Init()
        {
            Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GaleriPro");
            try { Directory.CreateDirectory(Dir); } catch { }
            metaFile = Path.Combine(Dir, "katalog.tsv");
            settingsFile = Path.Combine(Dir, "pengaturan.ini");
            LoadMeta();
            LoadSettings();
        }

        static string Clean(string s)
        {
            if (s == null) return "";
            return s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        static void LoadMeta()
        {
            map = ReadMeta();
        }

        static Dictionary<string, MetaInfo> ReadMeta()
        {
            Dictionary<string, MetaInfo> map = new Dictionary<string, MetaInfo>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(metaFile)) return map;
                foreach (string line in File.ReadAllLines(metaFile, Encoding.UTF8))
                {
                    string[] p = line.Split('\t');
                    if (p.Length < 4 || p[0].Length == 0) continue;
                    MetaInfo m = new MetaInfo();
                    int r; int.TryParse(p[1], out r);
                    m.Rating = Math.Max(0, Math.Min(5, r));
                    m.Label = Array.IndexOf(Labels, p[2]) >= 0 ? p[2] : "";
                    m.Tags = Clean(p[3]);
                    if (!m.IsEmpty) map[p[0]] = m;
                }
            }
            catch { }
            return map;
        }

        static void SaveMeta()
        {
            try
            {
                Dictionary<string, MetaInfo> disk = ReadMeta();
                foreach (KeyValuePair<string, MetaInfo> kv in dirtyMeta)
                {
                    if (kv.Value == null || kv.Value.IsEmpty) disk.Remove(kv.Key);
                    else disk[kv.Key] = kv.Value;
                }
                dirtyMeta.Clear();
                map = disk;
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, MetaInfo> kv in map)
                    sb.Append(kv.Key).Append('\t').Append(kv.Value.Rating).Append('\t')
                      .Append(kv.Value.Label).Append('\t').Append(kv.Value.Tags).Append("\r\n");
                WriteAtomic(metaFile, sb.ToString());
            }
            catch { }
        }

        public static void WriteAtomic(string path, string text)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text, Encoding.UTF8);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static MetaInfo Get(string path)
        {
            MetaInfo m;
            if (map.TryGetValue(path, out m)) return m;
            return null;
        }

        static MetaInfo GetOrNew(string path)
        {
            MetaInfo m;
            if (!map.TryGetValue(path, out m)) { m = new MetaInfo(); map[path] = m; }
            return m;
        }

        static void Commit(string path, MetaInfo m)
        {
            if (m.IsEmpty) map.Remove(path);
            dirtyMeta[path] = m.IsEmpty ? null : m;
            SaveMeta();
        }

        public static void SetRating(string path, int r)
        {
            MetaInfo m = GetOrNew(path); m.Rating = Math.Max(0, Math.Min(5, r)); Commit(path, m);
        }

        public static void SetLabel(string path, string label)
        {
            MetaInfo m = GetOrNew(path); m.Label = Array.IndexOf(Labels, label) >= 0 ? label : ""; Commit(path, m);
        }

        public static void SetTags(string path, string tags)
        {
            MetaInfo m = GetOrNew(path); m.Tags = Clean(tags); Commit(path, m);
        }

        public static void SetAll(string path, int rating, string label, string tags, bool save)
        {
            MetaInfo m = GetOrNew(path);
            m.Rating = Math.Max(0, Math.Min(5, rating));
            m.Label = Array.IndexOf(Labels, label) >= 0 ? label : "";
            m.Tags = Clean(tags);
            if (m.IsEmpty) map.Remove(path);
            dirtyMeta[path] = m.IsEmpty ? null : m;
            if (save) SaveMeta();
        }

        public static void Flush() { SaveMeta(); }

        public static void Move(string oldPath, string newPath)
        {
            MetaInfo m;
            if (map.TryGetValue(oldPath, out m)) { map.Remove(oldPath); map[newPath] = m; dirtyMeta[oldPath] = null; dirtyMeta[newPath] = m; SaveMeta(); }
        }

        public static void CopyMeta(string src, string dst)
        {
            MetaInfo m;
            if (map.TryGetValue(src, out m))
            {
                MetaInfo n = new MetaInfo(); n.Rating = m.Rating; n.Label = m.Label; n.Tags = m.Tags;
                map[dst] = n; dirtyMeta[dst] = n; SaveMeta();
            }
        }

        public static void Remove(string path)
        {
            if (map.Remove(path)) { dirtyMeta[path] = null; SaveMeta(); }
        }

        // ---- pengaturan ----
        static void LoadSettings()
        {
            settings = ReadSettings();
        }

        static Dictionary<string, string> ReadSettings()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(settingsFile)) return d;
                foreach (string line in File.ReadAllLines(settingsFile, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) d[line.Substring(0, i)] = line.Substring(i + 1);
                }
            }
            catch { }
            return d;
        }

        // baca langsung dari file (nilai terbaru dari proses lain)
        public static string GetSettingFresh(string key, string def)
        {
            if (dirtySettings.Contains(key)) return GetSetting(key, def);
            string v;
            return ReadSettings().TryGetValue(key, out v) ? v : def;
        }

        public static string GetSetting(string key, string def)
        {
            string v;
            return settings.TryGetValue(key, out v) ? v : def;
        }

        public static int GetSettingInt(string key, int def)
        {
            int v;
            return int.TryParse(GetSetting(key, ""), out v) ? v : def;
        }

        public static void SetSetting(string key, string value)
        {
            settings[key] = Clean(value);
            dirtySettings.Add(key);
        }

        public static void SaveSettings()
        {
            try
            {
                Dictionary<string, string> disk = ReadSettings();
                foreach (string k in dirtySettings) { string v; if (settings.TryGetValue(k, out v)) disk[k] = v; }
                dirtySettings.Clear();
                settings = disk;
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string> kv in settings)
                    sb.Append(kv.Key).Append('=').Append(kv.Value).Append("\r\n");
                WriteAtomic(settingsFile, sb.ToString());
            }
            catch { }
        }
    }

    static class ShellUtil
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        [DllImport("shell32.dll")]
        static extern void SHChangeNotify(int wEventId, int uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public static readonly string[] AssocExts = { ".jpg", ".jpeg", ".jpe", ".jfif", ".png", ".bmp", ".gif", ".tif", ".tiff" };
        const string LegacyProgId = "GaleriPro.Gambar"; // v1.0.1, dipertahankan agar default lama tetap jalan
        public static readonly string[] IconKeys = { "jpg", "png", "bmp", "gif", "tif" };

        // .jpeg/.jpe/.jfif memakai tipe jpg, .tiff memakai tif
        public static string TypeKey(string ext)
        {
            switch (ext.ToLowerInvariant())
            {
                case ".jpg": case ".jpeg": case ".jpe": case ".jfif": return "jpg";
                case ".png": return "png";
                case ".bmp": case ".dib": return "bmp";
                case ".gif": return "gif";
                case ".tif": case ".tiff": return "tif";
            }
            return "jpg";
        }

        public static string ProgIdFor(string ext) { return "GaleriPro." + TypeKey(ext); }

        static string TypeName(string key)
        {
            switch (key)
            {
                case "png": return "Gambar PNG";
                case "bmp": return "Gambar BMP";
                case "gif": return "Gambar GIF";
                case "tif": return "Gambar TIFF";
            }
            return "Gambar JPEG";
        }

        static string IconFor(string key, string exe)
        {
            string ico = Path.Combine(Path.GetDirectoryName(exe), Path.Combine("icons", key + ".ico"));
            return File.Exists(ico) ? "\"" + ico + "\"" : "\"" + exe + "\",0";
        }

        static bool IsOurs(string progId)
        {
            return progId != null && progId.StartsWith("GaleriPro.", StringComparison.OrdinalIgnoreCase);
        }

        public static bool SetWallpaper(string bmpPath)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
            {
                if (k != null) { k.SetValue("WallpaperStyle", "10"); k.SetValue("TileWallpaper", "0"); }
            }
            return SystemParametersInfo(20, 0, bmpPath, 3);
        }

        public static void RegisterOpenWith()
        {
            string exe = System.Windows.Forms.Application.ExecutablePath;
            string cmd = "\"" + exe + "\" \"%1\"";
            // satu ProgID per jenis file, masing-masing dengan ikon berlabel (JPG, PNG, BMP, GIF, TIF)
            List<string> progs = new List<string>(IconKeys);
            progs.Add("legacy");
            foreach (string key in progs)
            {
                string pid = key == "legacy" ? LegacyProgId : "GaleriPro." + key;
                string tk = key == "legacy" ? "jpg" : key;
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + pid))
                {
                    k.SetValue("", TypeName(tk) + " (GaleriPro)");
                    k.SetValue("FriendlyTypeName", TypeName(tk));
                    using (RegistryKey i = k.CreateSubKey("DefaultIcon")) i.SetValue("", IconFor(tk, exe));
                    using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", cmd);
                }
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Applications\GaleriPro.exe"))
            {
                k.SetValue("FriendlyAppName", "GaleriPro");
                using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", cmd);
                using (RegistryKey st = k.CreateSubKey("SupportedTypes"))
                    foreach (string e in AssocExts) st.SetValue(e, "");
            }
            foreach (string e in AssocExts)
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + e + @"\OpenWithProgids"))
                {
                    k.SetValue(ProgIdFor(e), new byte[0], RegistryValueKind.None);
                    k.DeleteValue(LegacyProgId, false);
                }
            }
            // Terdaftar di Default Programs / Default Apps Windows
            using (RegistryKey cap = Registry.CurrentUser.CreateSubKey(@"Software\GaleriPro\Capabilities"))
            {
                cap.SetValue("ApplicationName", "GaleriPro");
                cap.SetValue("ApplicationDescription", "Penampil & pengelola foto - Credit to Danny Lisandy");
                cap.SetValue("ApplicationIcon", "\"" + exe + "\",0");
                using (RegistryKey fa = cap.CreateSubKey("FileAssociations"))
                    foreach (string e in AssocExts) fa.SetValue(e, ProgIdFor(e));
            }
            using (RegistryKey ra = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications"))
                ra.SetValue("GaleriPro", @"Software\GaleriPro\Capabilities");
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        static bool IsWin7OrOlder
        {
            get
            {
                Version v = Environment.OSVersion.Version;
                return v.Major < 6 || (v.Major == 6 && v.Minor <= 1);
            }
        }

        // Jadikan GaleriPro aplikasi foto default.
        // Win7: langsung (UserChoice belum dilindungi hash). Win8/10/11: Windows melarang aplikasi
        // mengubah default sendiri, jadi halaman Default Apps dibuka langsung ke GaleriPro.
        // Hasil: true bila sudah langsung jadi default.
        public static bool SetDefault(IWin32Window owner, bool fromInstaller)
        {
            RegisterOpenWith();
            if (IsWin7OrOlder)
            {
                int fail = 0;
                foreach (string e in AssocExts)
                {
                    try
                    {
                        string uc = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\" + e + @"\UserChoice";
                        Registry.CurrentUser.DeleteSubKeyTree(uc, false);
                        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(uc)) k.SetValue("Progid", ProgIdFor(e));
                        using (RegistryKey c = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + e)) c.SetValue("", ProgIdFor(e));
                    }
                    catch { fail++; }
                }
                SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
                if (fail == 0)
                {
                    if (!fromInstaller)
                        MessageBox.Show(owner, "GaleriPro sekarang aplikasi default untuk JPG, PNG, BMP, GIF dan TIFF.", AppInfo.Title,
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return true;
                }
                OpenControlPanelAssoc();
                MessageBox.Show(owner, "Sebagian format belum bisa diubah otomatis.\r\nDi jendela yang terbuka, centang semua format lalu klik Save.",
                    AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            Version v = Environment.OSVersion.Version;
            bool opened = false;
            try
            {
                if (v.Major >= 10) { Process.Start("ms-settings:defaultapps?registeredAppUser=GaleriPro"); opened = true; }
            }
            catch { }
            if (!opened) opened = OpenControlPanelAssoc();
            string msg = v.Major >= 10
                ? "Windows 10/11 tidak mengizinkan aplikasi menjadikan dirinya default secara otomatis.\r\n\r\n" +
                  "Di jendela Settings yang terbuka:\r\n" +
                  "- Windows 11: klik tombol 'Set default' di bagian atas (atau klik tiap format .jpg/.png lalu pilih GaleriPro).\r\n" +
                  "- Windows 10: klik 'Photo viewer' / 'Penampil foto' lalu pilih GaleriPro.\r\n" +
                  "  Bila belum muncul, klik 'Choose default apps by file type' lalu pilih GaleriPro untuk .jpg, .png, dst."
                : "Di jendela yang terbuka, centang semua format (.jpg, .png, ...) lalu klik Save.";
            if (!opened) msg = "Buka Control Panel > Default Programs > Set your default programs, pilih GaleriPro, lalu 'Set this program as default'.";
            MessageBox.Show(owner, msg, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        static bool OpenControlPanelAssoc()
        {
            try
            {
                Process.Start("control.exe", "/name Microsoft.DefaultPrograms /page pageDefaultProgram\\pageAdvancedSettings?pszAppName=GaleriPro");
                return true;
            }
            catch { return false; }
        }

        public static void UnregisterOpenWith()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\" + LegacyProgId, false); } catch { }
            foreach (string key in IconKeys)
                try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\GaleriPro." + key, false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\Applications\GaleriPro.exe"); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\GaleriPro\Capabilities", false); } catch { }
            try
            {
                using (RegistryKey ra = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications", true))
                    if (ra != null) ra.DeleteValue("GaleriPro", false);
            }
            catch { }
            foreach (string e in AssocExts)
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + e + @"\OpenWithProgids", true))
                        if (k != null) { k.DeleteValue(ProgIdFor(e), false); k.DeleteValue(LegacyProgId, false); }
                }
                catch { }
                // kembalikan default hanya bila memang milik GaleriPro
                try
                {
                    string uc = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\" + e + @"\UserChoice";
                    bool ours = false;
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(uc))
                        if (k != null && IsOurs(k.GetValue("Progid") as string)) ours = true;
                    if (ours && IsWin7OrOlder) Registry.CurrentUser.DeleteSubKeyTree(uc, false);
                }
                catch { }
                try
                {
                    using (RegistryKey c = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + e, true))
                        if (c != null && IsOurs(c.GetValue("") as string)) c.DeleteValue("", false);
                }
                catch { }
            }
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }
    }
}
