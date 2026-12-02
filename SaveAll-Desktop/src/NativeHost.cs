// SaveAll Desktop - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy.
// Mendaftarkan helper bawaan SaveAll Desktop untuk extension SaveAll di browser (Chrome, Edge, Opera, Brave,
// Vivaldi, Chromium, Firefox). Menggantikan helper\install.bat: tidak perlu Python/pip terpisah.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SaveAllDesktop
{
    static class NativeHost
    {
        const string HostName = "com.graball.host";
        static readonly string[] OldNames = { "com.vidgrab.host" };
        const string ChromeExtId = "genpninhdedajmecfmeidfogmilhkfmf";
        const string OperaExtId = "ocimfikaljldjlkhbbbddmhcdoemhjmc";     // SaveAll dari toko Opera (addons.opera.com)
        const string FirefoxId = "graball@graball.local";
        static readonly string[] ChromeKeys = {
            "Software\\Google\\Chrome\\NativeMessagingHosts",
            "Software\\Microsoft\\Edge\\NativeMessagingHosts",
            "Software\\BraveSoftware\\Brave-Browser\\NativeMessagingHosts",
            "Software\\Chromium\\NativeMessagingHosts",
            "Software\\Vivaldi\\NativeMessagingHosts"
        };   // Opera & Opera GX membaca kunci milik Chrome
        const string FirefoxKey = "Software\\Mozilla\\NativeMessagingHosts";

        static string Dir { get { return Paths.Ensure(Path.Combine(Paths.HelperData, "desktop-host")); } }

        static string Q(string s) { return s.Replace("\\", "\\\\").Replace("\"", "\\\""); }

        public static bool Register(out string error)
        {
            error = "";
            try
            {
                string bat = Path.Combine(Dir, "run_host.bat");
                StringBuilder b = new StringBuilder();
                b.Append("@echo off\r\n");
                b.Append("set \"SAVEALL_DATA=" + Paths.HelperData + "\"\r\n");
                b.Append("set \"SAVEALL_PKGS=" + Paths.Pkgs + "\"\r\n");
                b.Append("set \"SAVEALL_DESKTOP=" + System.Reflection.Assembly.GetEntryAssembly().Location + "\"\r\n");   // extension bisa kirim unduhan ke aplikasi ini
                b.Append("set \"PYTHONIOENCODING=utf-8\"\r\n");
                b.Append("set \"PATH=" + Paths.Bin + ";%PATH%\"\r\n");
                b.Append("\"" + Paths.Python + "\" -u \"" + Paths.HostScript + "\" %*\r\n");
                File.WriteAllText(bat, b.ToString(), Encoding.Default);

                string chrome = "{\"name\":\"" + HostName + "\",\"description\":\"SaveAll helper (SaveAll Desktop)\",\"path\":\"" + Q(bat) +
                    "\",\"type\":\"stdio\",\"allowed_origins\":[\"chrome-extension://" + ChromeExtId + "/\",\"chrome-extension://" + OperaExtId + "/\"]}";
                string firefox = "{\"name\":\"" + HostName + "\",\"description\":\"SaveAll helper (SaveAll Desktop)\",\"path\":\"" + Q(bat) +
                    "\",\"type\":\"stdio\",\"allowed_extensions\":[\"" + FirefoxId + "\"]}";
                string mc = Path.Combine(Dir, HostName + ".json");
                string mf = Path.Combine(Dir, HostName + ".firefox.json");
                File.WriteAllText(mc, chrome, new UTF8Encoding(false));
                File.WriteAllText(mf, firefox, new UTF8Encoding(false));

                foreach (string k in ChromeKeys)
                    using (RegistryKey r = Registry.CurrentUser.CreateSubKey(k + "\\" + HostName)) r.SetValue("", mc);
                using (RegistryKey r = Registry.CurrentUser.CreateSubKey(FirefoxKey + "\\" + HostName)) r.SetValue("", mf);
                foreach (string n in OldNames) Remove(n);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        static void Remove(string name)
        {
            foreach (string k in ChromeKeys)
                try { Registry.CurrentUser.DeleteSubKeyTree(k + "\\" + name); } catch (Exception) { }
            try { Registry.CurrentUser.DeleteSubKeyTree(FirefoxKey + "\\" + name); } catch (Exception) { }
        }

        // Hanya dilepas bila pendaftaran sekarang memang milik SaveAll Desktop (bukan helper install.bat)
        public static void Unregister()
        {
            try
            {
                using (RegistryKey r = Registry.CurrentUser.OpenSubKey(ChromeKeys[0] + "\\" + HostName))
                {
                    string v = r == null ? "" : Convert.ToString(r.GetValue("") ?? "");
                    if (v.IndexOf("desktop-host", StringComparison.OrdinalIgnoreCase) < 0) return;
                }
            }
            catch (Exception) { return; }
            Remove(HostName);
        }

        public static bool IsRegistered
        {
            get
            {
                try
                {
                    using (RegistryKey r = Registry.CurrentUser.OpenSubKey(ChromeKeys[0] + "\\" + HostName))
                    {
                        string v = r == null ? "" : Convert.ToString(r.GetValue("") ?? "");
                        return v.IndexOf("desktop-host", StringComparison.OrdinalIgnoreCase) >= 0 && File.Exists(v);
                    }
                }
                catch (Exception) { return false; }
            }
        }
    }
}

namespace SaveAllDesktop
{
    // Browser yang terpasang di komputer ini (untuk tombol "Pasang extension")
    class BrowserInfo
    {
        public string Name, Exe, ExtPage;
        public bool Firefox;
    }

    static class Browsers
    {
        static string AppPath(string exe)
        {
            foreach (RegistryKey root in new RegistryKey[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                try
                {
                    using (RegistryKey k = root.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\App Paths\\" + exe))
                    {
                        string p = k == null ? "" : Convert.ToString(k.GetValue("") ?? "").Trim('"');
                        if (p.Length > 0 && File.Exists(p)) return p;
                    }
                }
                catch (Exception) { }
            }
            return "";
        }

        static string First(params string[] paths)
        {
            foreach (string p in paths)
                if (!string.IsNullOrEmpty(p) && Path.IsPathRooted(p) && File.Exists(p)) return p;
            return "";
        }

        public static List<BrowserInfo> Find()
        {
            string la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string pf = Environment.GetEnvironmentVariable("ProgramFiles") ?? "";
            string pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? "";
            string pfw = Environment.GetEnvironmentVariable("ProgramW6432") ?? "";
            List<BrowserInfo> list = new List<BrowserInfo>();
            Add(list, "Google Chrome", "chrome://extensions", false, First(AppPath("chrome.exe"),
                Path.Combine(pfw, "Google\\Chrome\\Application\\chrome.exe"), Path.Combine(pf86, "Google\\Chrome\\Application\\chrome.exe"),
                Path.Combine(la, "Google\\Chrome\\Application\\chrome.exe")));
            Add(list, "Microsoft Edge", "edge://extensions", false, First(AppPath("msedge.exe"),
                Path.Combine(pf86, "Microsoft\\Edge\\Application\\msedge.exe"), Path.Combine(pfw, "Microsoft\\Edge\\Application\\msedge.exe")));
            Add(list, "Opera", "opera://extensions", false, First(Path.Combine(la, "Programs\\Opera\\opera.exe"),
                Path.Combine(la, "Programs\\Opera\\launcher.exe"), Path.Combine(pf, "Opera\\opera.exe")));
            Add(list, "Opera GX", "opera://extensions", false, First(Path.Combine(la, "Programs\\Opera GX\\opera.exe"),
                Path.Combine(la, "Programs\\Opera GX\\launcher.exe")));
            Add(list, "Brave", "brave://extensions", false, First(AppPath("brave.exe"),
                Path.Combine(pfw, "BraveSoftware\\Brave-Browser\\Application\\brave.exe"), Path.Combine(la, "BraveSoftware\\Brave-Browser\\Application\\brave.exe")));
            Add(list, "Vivaldi", "vivaldi://extensions", false, First(AppPath("vivaldi.exe"), Path.Combine(la, "Vivaldi\\Application\\vivaldi.exe")));
            Add(list, "Mozilla Firefox", Addons.FirefoxCollection, true, First(AppPath("firefox.exe"),
                Path.Combine(pfw, "Mozilla Firefox\\firefox.exe"), Path.Combine(pf86, "Mozilla Firefox\\firefox.exe")));
            return list;
        }

        static void Add(List<BrowserInfo> list, string name, string page, bool ff, string exe)
        {
            if (exe.Length == 0) return;
            BrowserInfo b = new BrowserInfo();
            b.Name = name; b.Exe = exe; b.ExtPage = page; b.Firefox = ff;
            list.Add(b);
        }

        // Folder extension (Chrome/Opera/Edge) yang dibawa installer
        public static string ExtensionDir
        {
            get { return Path.Combine(Paths.AppDir, "extension"); }
        }
    }

    // Add-on yang dibawa SaveAll Desktop: SaveAll + ShieldAll + ReachAll, dipasang sekali jalan
    class AddonInfo
    {
        public string Name, Desc, Src, Dest;
        public string[] Legacy = new string[0];   // folder lama (mis. TanpaIklan / LintasVPN): tetap diperbarui bila sudah ada
        public bool Copy;                 // false = dipakai langsung dari folder aplikasi

        public string Version(bool installed)
        {
            return Addons.ReadVersion(installed ? Dest : Src);
        }
    }

    static class Addons
    {
        public const string FirefoxCollection = "https://addons.mozilla.org/firefox/collections/20281384/Danny-Lisandy-Add-ons/";

        static string Base
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ekstensi"); }
        }

        // Folder add-on untuk "Load unpacked", satu folder bernama jelas per add-on:
        //   %LOCALAPPDATA%\Ekstensi\SaveAll, \ShieldAll, \ReachAll
        // (di luar Program Files, karena ShieldAll perlu menulis indeks aturan blokir di foldernya).
        // Folder lama (Program Files\SaveAll Desktop\extension, Ekstensi\TanpaIklan, Ekstensi\LintasVPN) tetap
        // diperbarui bila sudah ada, jadi add-on yang terlanjur dipasang dari sana tidak tertinggal versinya.
        public static string Folder
        {
            get { return Base; }
        }

        public static List<AddonInfo> All()
        {
            List<AddonInfo> l = new List<AddonInfo>();
            string src = Path.Combine(Paths.AppDir, "addons");
            AddonInfo a = new AddonInfo();
            a.Name = "SaveAll"; a.Copy = true;
            a.Desc = L.T("Tombol Download di atas video & gambar, kirim unduhan ke SaveAll Desktop", "Download button on videos & images, sends downloads to SaveAll Desktop");
            a.Src = Browsers.ExtensionDir; a.Dest = Path.Combine(Base, "SaveAll");
            l.Add(a);
            a = new AddonInfo();
            a.Name = "ShieldAll"; a.Copy = true;
            a.Desc = L.T("Blokir iklan, pelacak, iklan YouTube, situs phishing & virus", "Blocks ads, trackers, YouTube ads, phishing & virus sites");
            a.Src = Path.Combine(src, "ShieldAll"); a.Dest = Path.Combine(Base, "ShieldAll");
            a.Legacy = new string[] { Path.Combine(Base, "TanpaIklan") };
            l.Add(a);
            a = new AddonInfo();
            a.Name = "ReachAll"; a.Copy = true;
            a.Desc = L.T("Proxy gratis per negara (otomatis tercepat atau pilih sendiri)", "Free proxy per country (fastest automatically or pick one)");
            a.Src = Path.Combine(src, "ReachAll"); a.Dest = Path.Combine(Base, "ReachAll");
            a.Legacy = new string[] { Path.Combine(Base, "LintasVPN") };
            l.Add(a);
            return l;
        }

        public static string ReadVersion(string dir)
        {
            try
            {
                string f = Path.Combine(dir, "manifest.json");
                if (!File.Exists(f)) return "";
                Match m = Regex.Match(File.ReadAllText(f), "\"version\"\\s*:\\s*\"([0-9.]{1,20})\"");
                return m.Success ? m.Groups[1].Value : "";
            }
            catch (Exception) { return ""; }
        }

        // Salin add-on ke folder tetap pengguna. create=false: hanya perbarui yang sudah pernah dipasang.
        // Folder di Program Files tidak bisa ditulisi browser, padahal ShieldAll perlu menulis indeks aturan blokir.
        public static bool Sync(AddonInfo a, bool create, out string err)
        {
            err = "";
            if (!a.Copy) return File.Exists(Path.Combine(a.Src, "manifest.json"));
            foreach (string old in a.Legacy)
            {
                string e2;
                try { if (ReadVersion(old).Length > 0) SyncDir(a.Src, old, false, out e2); } catch (Exception) { }
            }
            return SyncDir(a.Src, a.Dest, create, out err);
        }

        static bool SyncDir(string src, string dest, bool create, out string err)
        {
            err = "";
            string sv = ReadVersion(src);
            if (sv.Length == 0) { err = L.T("File add-on tidak ditemukan di folder SaveAll Desktop.", "Add-on files not found in the SaveAll Desktop folder."); return false; }
            string dv = ReadVersion(dest);
            if (dv.Length == 0 && !create) return false;
            if (dv == sv) return true;
            try
            {
                string full = Path.GetFullPath(dest);
                if (!full.StartsWith(Path.GetFullPath(Base), StringComparison.OrdinalIgnoreCase)) { err = "path"; return false; }
                if (Directory.Exists(full)) Directory.Delete(full, true);      // termasuk _metadata lama, dibuat ulang browser
                CopyDir(src, full, 0);
                return true;
            }
            catch (Exception ex)
            {
                err = ex.Message + L.T(" (tutup browser lalu coba lagi)", " (close the browser and try again)");
                return false;
            }
        }

        static void CopyDir(string src, string dst, int depth)
        {
            if (depth > 8) return;
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
            foreach (string d in Directory.GetDirectories(src))
            {
                string n = Path.GetFileName(d);
                if (n == "_metadata") continue;
                CopyDir(d, Path.Combine(dst, n), depth + 1);
            }
        }

        // Dipanggil saat SaveAll Desktop dibuka: add-on yang sudah terpasang ikut diperbarui.
        // all=true (installer): semua folder add-on langsung disiapkan, supaya siap dipilih di "Load unpacked".
        public static void SyncInstalled(bool all)
        {
            foreach (AddonInfo a in All())
            {
                string e;
                try { Sync(a, all, out e); } catch (Exception) { }
            }
            if (all) WriteReadme();
        }

        public static void SyncInstalled()
        {
            SyncInstalled(false);
        }

        // Petunjuk singkat di folder Ekstensi
        static void WriteReadme()
        {
            try
            {
                string t = "\uFEFFADD-ON BROWSER DARI SAVEALL DESKTOP - Credit to Danny Lisandy\r\n\r\n" +
                    "Di Chrome / Edge / Opera / Brave: halaman extension > Developer mode > Load unpacked,\r\n" +
                    "lalu pilih SATU folder di bawah ini untuk tiap add-on:\r\n\r\n" +
                    "  SaveAll    -> " + Path.Combine(Base, "SaveAll") + "\r\n" +
                    "  ShieldAll  -> " + Path.Combine(Base, "ShieldAll") + "\r\n" +
                    "  ReachAll   -> " + Path.Combine(Base, "ReachAll") + "\r\n\r\n" +
                    "Hapus dulu (Remove) add-on lama bernama GrabAll, atau SaveAll / ShieldAll / ReachAll yang dipasang\r\n" +
                    "dari folder lain. Folder ini diperbarui otomatis setiap SaveAll Desktop di-update.\r\n";
                File.WriteAllText(Path.Combine(Base, "BACA-SAYA.txt"), t, new System.Text.UTF8Encoding(false));
            }
            catch (Exception) { }
        }
    }
}
