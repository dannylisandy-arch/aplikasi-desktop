using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace PDFStudio
{
    /// <summary>
    /// Riwayat file yang pernah dibuka (maksimal 10), disimpan per pengguna di
    /// %AppData%\PDF Studio\recent.txt. Hanya berisi lokasi file, bukan isi dokumen.
    /// </summary>
    internal static class RecentFiles
    {
        public const int Max = 10;

        private static string StorePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "PDF Studio", "recent.txt");
            }
        }

        public static List<string> Load()
        {
            try
            {
                if (!File.Exists(StorePath)) return new List<string>();
                return File.ReadAllLines(StorePath, Encoding.UTF8)
                    .Select(l => l.Trim())
                    .Where(l => l.Length > 0 && l.Length < 1000 && l.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(Max)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
        }

        public static void Add(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                string full = Path.GetFullPath(path);
                var list = Load();
                list.RemoveAll(p => string.Equals(p, full, StringComparison.OrdinalIgnoreCase));
                list.Insert(0, full);
                Save(list);
            }
            catch { }
        }

        public static void Remove(string path)
        {
            var list = Load();
            list.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
            Save(list);
        }

        public static void Clear()
        {
            Save(new List<string>());
        }

        private static void Save(List<string> list)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(StorePath));
                File.WriteAllLines(StorePath, list.Take(Max).ToArray(), Encoding.UTF8);
            }
            catch { }
        }
    }
}
