using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace PDFStudio
{
    /// <summary>
    /// Satu jendela PDF Studio per pengguna. Bila PDF diklik dua kali saat aplikasi sudah terbuka,
    /// path file dikirim ke jendela yang sudah ada (lewat named pipe lokal) dan dibuka sebagai tab baru.
    /// Pipe hanya bisa diakses akun Windows yang sama.
    /// </summary>
    internal static class SingleInstance
    {
        private static Mutex mutex;
        private static volatile bool stopping;

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processId);

        private static string Id
        {
            get
            {
                var sid = WindowsIdentity.GetCurrent().User;
                return "PDFStudio_" + (sid != null ? sid.Value : Environment.UserName);
            }
        }

        public static bool TryBecomePrimary()
        {
            try
            {
                bool created;
                mutex = new Mutex(true, "Local\\" + Id, out created);
                if (!created) { mutex.Dispose(); mutex = null; }
                return created;
            }
            catch
            {
                return true; // bila gagal membuat mutex, jalan seperti biasa
            }
        }

        /// <summary>Kirim daftar file ke jendela utama. false = gagal (aplikasi lalu jalan sendiri).</summary>
        public static bool SendToPrimary(string[] files)
        {
            try
            {
                AllowSetForegroundWindow(-1); // izinkan jendela utama tampil ke depan
                using (var client = new NamedPipeClientStream(".", Id, PipeDirection.Out))
                {
                    client.Connect(3000);
                    // argumen perintah (mis. --merge) dikirim apa adanya, path file dijadikan path lengkap
                    string payload = string.Join("\n", (files ?? new string[0])
                        .Select(a => a.StartsWith("--") ? a : FullPath(a)));
                    byte[] bytes = Encoding.UTF8.GetBytes(payload);
                    client.Write(bytes, 0, bytes.Length);
                    client.Flush();
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void StartServer(Action<string[], bool> onFiles)
        {
            var t = new Thread(() => Loop(onFiles)) { IsBackground = true, Name = "PDFStudio-Pipe" };
            t.Start();
        }

        public static void Stop()
        {
            stopping = true;
            try
            {
                if (mutex != null) { mutex.ReleaseMutex(); mutex.Dispose(); mutex = null; }
            }
            catch { }
        }

        private static void Loop(Action<string[], bool> onFiles)
        {
            PipeSecurity security = null;
            try
            {
                security = new PipeSecurity();
                security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,
                    PipeAccessRights.FullControl, AccessControlType.Allow));
            }
            catch { security = null; }

            while (!stopping)
            {
                try
                {
                    using (var server = security != null
                        ? new NamedPipeServerStream(Id, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None, 4096, 4096, security)
                        : new NamedPipeServerStream(Id, PipeDirection.In, 1))
                    {
                        server.WaitForConnection();
                        string text;
                        using (var ms = new MemoryStream())
                        {
                            var buf = new byte[4096];
                            int n;
                            while ((n = server.Read(buf, 0, buf.Length)) > 0)
                            {
                                ms.Write(buf, 0, n);
                                if (ms.Length > 64 * 1024) break; // batas aman
                            }
                            text = Encoding.UTF8.GetString(ms.ToArray());
                        }

                        string[] lines = text.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(x => x.Trim()).ToArray();
                        bool merge = lines.Contains("--merge");
                        // Hanya terima path file .pdf yang benar-benar ada.
                        string[] files = lines
                            .Where(x => x.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) && File.Exists(x))
                            .Take(50)
                            .ToArray();
                        onFiles(files, merge);
                    }
                }
                catch
                {
                    if (!stopping) Thread.Sleep(300);
                }
            }
        }

        private static string FullPath(string f)
        {
            try { return Path.GetFullPath(f); } catch { return f; }
        }
    }
}
