using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ArsipPro
{
    // Pengaturan per pengguna: %AppData%\ArsipPro\settings.ini (key=value)
    public static class Settings
    {
        static Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static bool loaded;

        public static string Folder
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppInfo.Name);
                try { if (!Directory.Exists(d)) Directory.CreateDirectory(d); } catch { }
                return d;
            }
        }

        static string FilePath { get { return Path.Combine(Folder, "settings.ini"); } }

        public static void Load()
        {
            loaded = true;
            values.Clear();
            try
            {
                if (!File.Exists(FilePath)) return;
                string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                foreach (string line in lines)
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    values[line.Substring(0, i).Trim()] = line.Substring(i + 1);
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string> kv in values)
                {
                    string v = kv.Value == null ? "" : kv.Value.Replace("\r", " ").Replace("\n", " ");
                    sb.Append(kv.Key).Append('=').Append(v).Append("\r\n");
                }
                File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        public static string Get(string key, string def)
        {
            if (!loaded) Load();
            string v;
            if (values.TryGetValue(key, out v)) return v;
            return def;
        }

        public static void Set(string key, string value)
        {
            if (!loaded) Load();
            values[key] = value == null ? "" : value;
        }

        public static int GetInt(string key, int def)
        {
            int r;
            if (int.TryParse(Get(key, def.ToString()), out r)) return r;
            return def;
        }

        public static bool GetBool(string key, bool def)
        {
            string v = Get(key, def ? "1" : "0");
            return v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        public static void SetBool(string key, bool v) { Set(key, v ? "1" : "0"); }

        public static bool DarkTheme
        {
            get { return GetBool("DarkTheme", false); }
            set { SetBool("DarkTheme", value); }
        }

        public static List<string> Recent
        {
            get
            {
                List<string> r = new List<string>();
                string s = Get("Recent", "");
                foreach (string p in s.Split('|'))
                {
                    if (p.Length > 0 && !r.Contains(p)) r.Add(p);
                }
                return r;
            }
        }

        public static void AddRecent(string path)
        {
            List<string> r = Recent;
            r.Remove(path);
            r.Insert(0, path);
            while (r.Count > 10) r.RemoveAt(r.Count - 1);
            Set("Recent", string.Join("|", r.ToArray()));
            Save();
        }

        public static void ClearRecent()
        {
            Set("Recent", "");
            Save();
        }
    }
}
