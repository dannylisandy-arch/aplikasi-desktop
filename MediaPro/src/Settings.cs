using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MediaPro
{
    /// <summary>Pengaturan disimpan di %AppData%\MediaPro (per pengguna Windows).</summary>
    internal sealed class AppSettings
    {
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MediaPro");
        private static readonly string IniPath = Path.Combine(Dir, "settings.ini");
        private static readonly string RecentPath = Path.Combine(Dir, "recent.txt");
        private static readonly string ResumePath = Path.Combine(Dir, "resume.txt");

        private readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public readonly List<string> Recent = new List<string>();
        public readonly Dictionary<string, long> Resume = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> resumeOrder = new List<string>();

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (File.Exists(IniPath))
                    foreach (string line in File.ReadAllLines(IniPath, Encoding.UTF8))
                    {
                        int i = line.IndexOf('=');
                        if (i > 0) s.values[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                    }
                if (File.Exists(RecentPath))
                    foreach (string line in File.ReadAllLines(RecentPath, Encoding.UTF8))
                        if (line.Trim().Length > 0 && s.Recent.Count < 15) s.Recent.Add(line.Trim());
                if (File.Exists(ResumePath))
                    foreach (string line in File.ReadAllLines(ResumePath, Encoding.UTF8))
                    {
                        int t = line.IndexOf('\t');
                        long ms;
                        if (t > 0 && long.TryParse(line.Substring(0, t), NumberStyles.Integer, CultureInfo.InvariantCulture, out ms))
                        {
                            string path = line.Substring(t + 1);
                            if (!s.Resume.ContainsKey(path)) { s.Resume[path] = ms; s.resumeOrder.Add(path); }
                        }
                    }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                List<string> lines = new List<string>();
                foreach (KeyValuePair<string, string> kv in values) lines.Add(kv.Key + "=" + kv.Value);
                File.WriteAllLines(IniPath, lines.ToArray(), Encoding.UTF8);
                File.WriteAllLines(RecentPath, Recent.ToArray(), Encoding.UTF8);
                List<string> res = new List<string>();
                foreach (string p in resumeOrder)
                    if (Resume.ContainsKey(p)) res.Add(Resume[p].ToString(CultureInfo.InvariantCulture) + "\t" + p);
                File.WriteAllLines(ResumePath, res.ToArray(), Encoding.UTF8);
            }
            catch { }
        }

        public string Get(string key, string def) { string v; return values.TryGetValue(key, out v) ? v : def; }
        public void Set(string key, string v) { values[key] = (v ?? "").Replace("\r", " ").Replace("\n", " "); }

        public int GetInt(string key, int def)
        {
            int v;
            return int.TryParse(Get(key, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }
        public void SetInt(string key, int v) { Set(key, v.ToString(CultureInfo.InvariantCulture)); }
        public bool GetBool(string key, bool def) { string v = Get(key, def ? "1" : "0"); return v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase); }
        public void SetBool(string key, bool v) { Set(key, v ? "1" : "0"); }

        public void AddRecent(string path)
        {
            if (string.IsNullOrEmpty(path) || path.IndexOf('\n') >= 0) return;
            Recent.RemoveAll(delegate(string x) { return string.Equals(x, path, StringComparison.OrdinalIgnoreCase); });
            Recent.Insert(0, path);
            while (Recent.Count > 15) Recent.RemoveAt(Recent.Count - 1);
        }

        public void SetResume(string path, long ms)
        {
            if (string.IsNullOrEmpty(path) || path.IndexOf('\n') >= 0) return;
            if (ms <= 0) { Resume.Remove(path); resumeOrder.Remove(path); return; }
            Resume[path] = ms;
            resumeOrder.Remove(path);
            resumeOrder.Insert(0, path);
            while (resumeOrder.Count > 300) { Resume.Remove(resumeOrder[resumeOrder.Count - 1]); resumeOrder.RemoveAt(resumeOrder.Count - 1); }
        }
    }

    internal static class Fmt
    {
        public static string Time(long ms)
        {
            if (ms < 0) ms = 0;
            long t = ms / 1000;
            long h = t / 3600, m = (t / 60) % 60, s = t % 60;
            return h > 0 ? string.Format("{0}:{1:00}:{2:00}", h, m, s) : string.Format("{0:00}:{1:00}", m, s);
        }

        /// <summary>Terima "1:02:03", "12:30", "90" (detik).</summary>
        public static long ParseTime(string s)
        {
            if (string.IsNullOrEmpty(s)) return -1;
            string[] parts = s.Trim().Split(':');
            long total = 0;
            foreach (string p in parts)
            {
                int v;
                if (!int.TryParse(p.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) || v < 0) return -1;
                total = total * 60 + v;
            }
            return parts.Length > 3 ? -1 : total * 1000;
        }
    }
}
