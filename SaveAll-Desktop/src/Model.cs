// SaveAll Desktop - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace SaveAllDesktop
{
    class Job
    {
        public string Id, Kind, Url, Title, Dir, Status, Phase, Speed, Eta, File, Msg, Meta, Preset, AdSrc, Mode, TFile, Category;
        // Dari extension browser: header/cookie login/subtitle. Hanya di memori (cookie tidak pernah ditulis ke disk).
        public Dictionary<string, object> Extra;
        public double Pct;
        public long Size, Got, Created;
        public bool Playlist;
        public int AutoRetry;          // percobaan ulang otomatis (hanya di memori)

        public Job()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 12);
            Kind = "file"; Url = ""; Title = ""; Dir = ""; Status = "queued"; Phase = ""; Speed = ""; Eta = ""; File = "";
            Msg = ""; Meta = ""; Preset = "best"; AdSrc = ""; Mode = "auto"; TFile = ""; Category = "";
            Created = DateTime.UtcNow.Ticks;
        }

        public bool Active { get { return Status == "running" || Status == "select"; } }

        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case "queued": return L.T("Antre", "Queued");
                    case "running": return Phase.Length > 0 && Speed.Length == 0 ? Phase : L.T("Mengunduh", "Downloading");
                    case "select": return L.T("Pilih isi torrent", "Choose torrent files");
                    case "paused": return L.T("Dijeda", "Paused");
                    case "done": return L.T("Selesai", "Done");
                    case "cancelled": return L.T("Dibatalkan", "Cancelled");
                    case "error": return L.T("Gagal", "Failed");
                }
                return Status;
            }
        }

        public string KindText
        {
            get
            {
                if (Kind == "torrent") return "Torrent";
                if (Kind == "debrid") return "AllDebrid";
                if (Kind == "download") return Preset == "mp3" || Preset == "m4a" ? "Audio" : "Video";
                return AdSrc.Length > 0 ? "AllDebrid" : "File";
            }
        }

        public Dictionary<string, object> ToDict()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["id"] = Id; d["kind"] = Kind; d["url"] = Url; d["title"] = Title; d["dir"] = Dir; d["status"] = Status;
            d["file"] = File; d["msg"] = Msg; d["meta"] = Meta; d["preset"] = Preset; d["adsrc"] = AdSrc; d["mode"] = Mode;
            d["pct"] = Pct; d["size"] = Size; d["got"] = Got; d["created"] = Created.ToString(CultureInfo.InvariantCulture); d["playlist"] = Playlist;
            if (TFile.Length > 0) d["tfile"] = TFile;
            if (Category.Length > 0) d["cat"] = Category;
            return d;
        }

        public static Job FromDict(Dictionary<string, object> d)
        {
            Job j = new Job();
            j.Id = Json.Str(d, "id"); j.Kind = Json.Str(d, "kind"); j.Url = Json.Str(d, "url"); j.Title = Json.Str(d, "title");
            j.Dir = Json.Str(d, "dir"); j.Status = Json.Str(d, "status"); j.File = Json.Str(d, "file"); j.Msg = Json.Str(d, "msg");
            j.Meta = Json.Str(d, "meta"); j.Preset = Json.Str(d, "preset"); j.AdSrc = Json.Str(d, "adsrc"); j.Mode = Json.Str(d, "mode");
            j.Pct = Json.Num(d, "pct"); j.Size = (long)Json.Num(d, "size"); j.Got = (long)Json.Num(d, "got"); j.Playlist = Json.Bool(d, "playlist");
            j.TFile = Json.Str(d, "tfile");
            j.Category = Json.Str(d, "cat");
            long c;
            if (long.TryParse(Json.Str(d, "created"), out c)) j.Created = c;
            if (j.Id.Length == 0) j.Id = Guid.NewGuid().ToString("N").Substring(0, 12);
            if (j.Preset.Length == 0) j.Preset = "best";
            if (j.Mode.Length == 0) j.Mode = "auto";
            // Saat aplikasi dibuka lagi: yang tadinya berjalan menjadi "dijeda" (bisa dilanjutkan) atau antre
            if (j.Status == "running" || j.Status == "select")
                j.Status = j.Meta.Length > 0 ? "paused" : "queued";
            return j;
        }
    }

    // Kategori unduhan (seperti IDM): jenis file -> folder sendiri. Folder kosong = folder simpan bawaan.
    class Category
    {
        public string Id, Exts, Dir;

        public Category(string id, string exts) { Id = id; Exts = exts; Dir = ""; }

        public string Name
        {
            get
            {
                switch (Id)
                {
                    case "video": return "Video";
                    case "audio": return "Audio";
                    case "program": return "Program";
                    case "arsip": return L.T("Arsip", "Archives");
                    case "dokumen": return L.T("Dokumen", "Documents");
                    case "gambar": return L.T("Gambar", "Images");
                    case "torrent": return "Torrent";
                }
                return Id;
            }
        }

        public bool Has(string ext)
        {
            if (string.IsNullOrEmpty(ext)) return false;
            foreach (string e in Exts.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (string.Equals(e.Trim().TrimStart('.'), ext, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static List<Category> Defaults()
        {
            List<Category> l = new List<Category>();
            l.Add(new Category("video", "mp4, mkv, avi, mov, webm, flv, wmv, m4v, ts, 3gp, mpg, mpeg"));
            l.Add(new Category("audio", "mp3, m4a, flac, wav, aac, ogg, opus, wma"));
            l.Add(new Category("program", "exe, msi, apk, dmg, pkg, deb, rpm, appimage"));
            l.Add(new Category("arsip", "zip, rar, 7z, tar, gz, bz2, xz, iso"));
            l.Add(new Category("dokumen", "pdf, doc, docx, xls, xlsx, ppt, pptx, txt, csv, epub"));
            l.Add(new Category("gambar", "jpg, jpeg, png, gif, webp, bmp, heic, svg"));
            l.Add(new Category("torrent", "torrent"));
            return l;
        }
    }

    // Sumber pencarian torrent Torznab (Jackett / Prowlarr)
    class TSource
    {
        public string Name = "", Url = "", Key = "";
        public bool On = true;

        public TSource Copy()
        {
            TSource t = new TSource();
            t.Name = Name; t.Url = Url; t.Key = Key; t.On = On;
            return t;
        }

        public static bool ValidUrl(string u)
        {
            return u != null && u.Length <= 1000 && System.Text.RegularExpressions.Regex.IsMatch(u, @"^https?://\S+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
    }

    class Settings
    {
        public const int MaxTSources = 5;
        public bool TsIA = true;
        public List<TSource> TSources = new List<TSource>();
        public string Dir = Paths.DefaultDownloads, Lang = "id", Theme = "light", AdKey = "", Seed = "off", TzUrl = "", TzKey = "";
        public int MaxParallel = 3, Conns = 8;
        public bool ExtTipShown = false;
        public bool ProgressWin = true, ProgAutoClose = true;      // jendela progres per unduhan (seperti IDM)
        public List<Category> Cats = Category.Defaults();
        public bool Clipboard = true, Autostart = false, CloseToTray = true, TorrentViaAd = false, HostersViaAd = true, Doh = true, AskTorrent = true;

        static string FilePath { get { return Path.Combine(Paths.Config, "settings.json"); } }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (!System.IO.File.Exists(FilePath)) return s;
                Dictionary<string, object> d = Json.Read(System.IO.File.ReadAllText(FilePath, Encoding.UTF8));
                if (d == null) return s;
                if (Json.Str(d, "dir").Length > 0) s.Dir = Json.Str(d, "dir");
                s.Lang = Json.Str(d, "lang") == "en" ? "en" : "id";
                s.Theme = Json.Str(d, "theme") == "dark" ? "dark" : "light";
                s.Seed = Json.Str(d, "seed") == "r1" || Json.Str(d, "seed") == "r2" ? Json.Str(d, "seed") : "off";
                s.MaxParallel = Clamp((int)Json.Num(d, "maxParallel"), 1, 10, 3);
                s.Conns = Clamp((int)Json.Num(d, "conns"), 1, 16, 8);
                if (Json.Has(d, "clipboard")) s.Clipboard = Json.Bool(d, "clipboard");
                if (Json.Has(d, "autostart")) s.Autostart = Json.Bool(d, "autostart");
                if (Json.Has(d, "closeToTray")) s.CloseToTray = Json.Bool(d, "closeToTray");
                if (Json.Has(d, "torrentViaAd")) s.TorrentViaAd = Json.Bool(d, "torrentViaAd");
                if (Json.Has(d, "hostersViaAd")) s.HostersViaAd = Json.Bool(d, "hostersViaAd");
                if (Json.Has(d, "doh")) s.Doh = Json.Bool(d, "doh");
                if (Json.Has(d, "askTorrent")) s.AskTorrent = Json.Bool(d, "askTorrent");
                s.ExtTipShown = Json.Bool(d, "extTipShown");
                if (Json.Has(d, "progressWin")) s.ProgressWin = Json.Bool(d, "progressWin");
                if (Json.Has(d, "progAutoClose")) s.ProgAutoClose = Json.Bool(d, "progAutoClose");
                s.AdKey = Unprotect(Json.Str(d, "adKey"));
                s.TzUrl = Json.Str(d, "tzUrl");
                s.TzKey = Unprotect(Json.Str(d, "tzKey"));
                if (Json.Has(d, "tsIA")) s.TsIA = Json.Bool(d, "tsIA");
                foreach (object o in Json.Arr(d, "tsources"))
                {
                    Dictionary<string, object> t = o as Dictionary<string, object>;
                    if (t == null || s.TSources.Count >= MaxTSources) continue;
                    string u = Json.Str(t, "url");
                    if (!TSource.ValidUrl(u)) continue;
                    TSource x = new TSource();
                    x.Name = Fmt.Clip(Json.Str(t, "name"), 40); x.Url = u; x.Key = Unprotect(Json.Str(t, "key"));
                    x.On = !Json.Has(t, "on") || Json.Bool(t, "on");
                    s.TSources.Add(x);
                }
                if (s.TSources.Count == 0 && TSource.ValidUrl(s.TzUrl))          // pindahan dari v1.2.7 ke bawah (1 sumber)
                {
                    TSource x = new TSource();
                    x.Name = "Torznab"; x.Url = s.TzUrl; x.Key = s.TzKey;
                    s.TSources.Add(x);
                }
                object[] cs = Json.Arr(d, "cats");
                if (cs != null)
                {
                    foreach (object o in cs)
                    {
                        Dictionary<string, object> c = o as Dictionary<string, object>;
                        if (c == null) continue;
                        Category k = s.Cat(Json.Str(c, "id"));
                        if (k == null) continue;
                        if (Json.Has(c, "exts")) k.Exts = Fmt.Clip(Json.Str(c, "exts"), 1000);
                        string cd = Json.Str(c, "dir");
                        k.Dir = Paths.IsLocal(cd) ? cd : "";
                    }
                }
            }
            catch (Exception) { }
            return s;
        }

        static int Clamp(int v, int lo, int hi, int def)
        {
            if (v == 0) return def;
            return Math.Max(lo, Math.Min(hi, v));
        }

        public void Save()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["dir"] = Dir; d["lang"] = Lang; d["theme"] = Theme; d["seed"] = Seed; d["maxParallel"] = MaxParallel; d["conns"] = Conns;
            d["clipboard"] = Clipboard; d["autostart"] = Autostart; d["closeToTray"] = CloseToTray; d["torrentViaAd"] = TorrentViaAd;
            d["hostersViaAd"] = HostersViaAd; d["doh"] = Doh; d["askTorrent"] = AskTorrent; d["extTipShown"] = ExtTipShown; d["adKey"] = Protect(AdKey);
            TzUrl = TSources.Count > 0 ? TSources[0].Url : ""; TzKey = TSources.Count > 0 ? TSources[0].Key : "";
            d["tzUrl"] = TzUrl; d["tzKey"] = Protect(TzKey);                 // tetap ditulis agar versi lama masih bisa membaca
            d["tsIA"] = TsIA;
            d["progressWin"] = ProgressWin; d["progAutoClose"] = ProgAutoClose;
            List<Dictionary<string, object>> ts = new List<Dictionary<string, object>>();
            foreach (TSource t in TSources)
            {
                Dictionary<string, object> x = new Dictionary<string, object>();
                x["name"] = t.Name; x["url"] = t.Url; x["key"] = Protect(t.Key); x["on"] = t.On;
                ts.Add(x);
            }
            d["tsources"] = ts;
            List<Dictionary<string, object>> cs = new List<Dictionary<string, object>>();
            foreach (Category c in Cats)
            {
                Dictionary<string, object> x = new Dictionary<string, object>();
                x["id"] = c.Id; x["exts"] = c.Exts; x["dir"] = c.Dir;
                cs.Add(x);
            }
            d["cats"] = cs;
            try { System.IO.File.WriteAllText(FilePath, Json.Write(d), Encoding.UTF8); }
            catch (Exception) { }
            SetAutostart(Autostart);
        }

        // API key disimpan terenkripsi untuk akun Windows ini (DPAPI), bukan teks biasa
        static string Protect(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            try
            {
                byte[] b = ProtectedData.Protect(Encoding.UTF8.GetBytes(s), Encoding.UTF8.GetBytes("SaveAll Desktop"), DataProtectionScope.CurrentUser);
                return "dpapi:" + Convert.ToBase64String(b);
            }
            catch (Exception) { return ""; }
        }

        static string Unprotect(string s)
        {
            if (string.IsNullOrEmpty(s) || !s.StartsWith("dpapi:")) return "";
            try
            {
                byte[] b = ProtectedData.Unprotect(Convert.FromBase64String(s.Substring(6)), Encoding.UTF8.GetBytes("SaveAll Desktop"), DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(b);
            }
            catch (Exception) { return ""; }
        }

        public static void SetAutostart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
                {
                    if (on) k.SetValue("SaveAll Desktop", "\"" + System.Windows.Forms.Application.ExecutablePath + "\" --tray");
                    else if (k.GetValue("SaveAll Desktop") != null) k.DeleteValue("SaveAll Desktop", false);
                }
            }
            catch (Exception) { }
        }

        public Category Cat(string id)
        {
            foreach (Category c in Cats) if (c.Id == id) return c;
            return null;
        }

        // Kategori dari nama file / jenis unduhan. "" = tanpa kategori.
        public string CatFor(string name, string kind, string mode)
        {
            if (kind == "torrent" || kind == "debrid") return "torrent";
            string ext = "";
            try
            {
                ext = Path.GetExtension(name ?? "").TrimStart('.').ToLowerInvariant();
                if (ext == "html" || ext == "htm")               // mis. rapidgator.net/file/.../film.mkv.html
                    ext = Path.GetExtension(Path.GetFileNameWithoutExtension(name)).TrimStart('.').ToLowerInvariant();
            }
            catch (Exception) { }
            foreach (Category c in Cats) if (c.Has(ext)) return c.Id;
            if (kind == "download") return mode == "audio" ? "audio" : "video";
            return "";
        }

        // Folder untuk kategori: folder kategori bila diisi, selain itu folder simpan bawaan
        public string DirFor(string cat)
        {
            Category c = Cat(cat);
            return c != null && Paths.IsLocal(c.Dir) ? c.Dir : Dir;
        }

        public static bool ValidKey(string k)
        {
            if (string.IsNullOrEmpty(k) || k.Length < 10 || k.Length > 80) return false;
            foreach (char c in k) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) return false;
            return true;
        }
    }

    static class JobStore
    {
        static string FilePath { get { return Path.Combine(Paths.Config, "downloads.json"); } }

        public static List<Job> Load()
        {
            List<Job> list = new List<Job>();
            try
            {
                if (!File.Exists(FilePath)) return list;
                object o = Json.ReadAny(File.ReadAllText(FilePath, Encoding.UTF8));
                object[] arr = o as object[];
                if (arr == null) return list;
                foreach (object x in arr)
                {
                    Dictionary<string, object> d = x as Dictionary<string, object>;
                    if (d != null) list.Add(Job.FromDict(d));
                }
            }
            catch (Exception) { }
            return list;
        }

        public static void Save(List<Job> jobs)
        {
            try
            {
                List<Dictionary<string, object>> arr = new List<Dictionary<string, object>>();
                int n = 0;
                foreach (Job j in jobs)
                {
                    if (n++ >= 2000) break;          // riwayat dibatasi 2000 baris
                    arr.Add(j.ToDict());
                }
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, Json.Write(arr), Encoding.UTF8);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception) { }
        }
    }
}
