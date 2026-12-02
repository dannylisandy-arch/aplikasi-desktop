// SaveAll Desktop - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy.
using System;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("SaveAll Desktop")]
[assembly: AssemblyDescription("SaveAll Desktop - download video, audio, files & torrents. Credit to Danny Lisandy.")]
[assembly: AssemblyCompany("Danny Lisandy")]
[assembly: AssemblyProduct("SaveAll Desktop")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Danny Lisandy. Credit to Danny Lisandy.")]
[assembly: AssemblyVersion("1.2.15.0")]
[assembly: AssemblyFileVersion("1.2.15.0")]

namespace SaveAllDesktop
{
    static class Program
    {
        const string MutexName = "Local\\SaveAllDesktop-DannyLisandy";
        const string PipeName = "SaveAllDesktop-DannyLisandy";
        static MainForm main;

        [STAThread]
        static int Main(string[] args)
        {
            // Dipanggil oleh installer: daftar / lepas helper untuk extension browser (tanpa membuka jendela)
            if (args.Length > 0 && args[0] == "--register")
            {
                string err;
                bool ok = NativeHost.Register(out err);
                try { Addons.SyncInstalled(true); } catch (Exception) { }   // siapkan folder add-on (Ekstensi\SaveAll, ShieldAll, ReachAll)
                return ok ? 0 : 1;
            }
            if (args.Length > 0 && args[0] == "--unregister")
            {
                NativeHost.Unregister();
                Settings.SetAutostart(false);
                return 0;
            }

            bool hidden = args.Length > 0 && args[0] == "--tray";      // --guide (dari installer): buka + panduan add-on
            string pass = string.Join("\n", args);
            bool first;
            using (Mutex mx = new Mutex(true, MutexName, out first))
            {
                if (!first)
                {
                    SendToFirst(pass.Length > 0 ? pass : "--show");
                    return 0;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Report(e.Exception); };
                Settings st = Settings.Load();
                main = new MainForm(st, hidden);
                Thread t = new Thread(PipeLoop);
                t.IsBackground = true;
                t.Start();
                if (!hidden && pass.Length > 0)
                    main.Shown += delegate { main.FromOtherInstance(pass); };
                Application.Run(main);
                GC.KeepAlive(mx);
            }
            return 0;
        }

        static void Report(Exception ex)
        {
            try
            {
                File.AppendAllText(Path.Combine(Paths.Config, "error.log"), DateTime.Now.ToString("s") + "  " + ex + "\r\n\r\n");
            }
            catch (Exception) { }
            MessageBox.Show(L.T("Terjadi kesalahan. Kirim tampilan ini ke Claude:\n\n", "An error occurred. Send this screen to Claude:\n\n") + ex.Message,
                "SaveAll Desktop", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // Instance kedua (mis. dibuka lagi dari Start Menu) mengirim pesan ke yang pertama lalu keluar
        static void SendToFirst(string text)
        {
            try
            {
                using (NamedPipeClientStream c = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))
                {
                    c.Connect(2000);
                    byte[] b = Encoding.UTF8.GetBytes(text.Length > 60000 ? text.Substring(0, 60000) : text);
                    c.Write(b, 0, b.Length);
                    c.Flush();
                }
            }
            catch (Exception) { }
        }

        static void PipeLoop()
        {
            while (true)
            {
                try
                {
                    // Pipa hanya untuk pengguna ini (keamanan bawaan Windows): hanya-terima, maks 16 MB per pesan
                    // (pesan JSON dari extension browser lewat helper; teks biasa dari instance kedua)
                    using (NamedPipeServerStream s = new NamedPipeServerStream(PipeName, PipeDirection.In, 1))
                    {
                        s.WaitForConnection();
                        MemoryStream ms = new MemoryStream();
                        byte[] buf = new byte[65536];
                        int n;
                        bool tooBig = false;
                        while ((n = s.Read(buf, 0, buf.Length)) > 0)
                        {
                            if (ms.Length + n > 16 * 1024 * 1024) { tooBig = true; break; }
                            ms.Write(buf, 0, n);
                        }
                        if (tooBig) continue;
                        string text = Encoding.UTF8.GetString(ms.ToArray());
                        for (int w = 0; w < 150 && (main == null || !main.IsHandleCreated); w++) Thread.Sleep(100);
                        if (main != null && main.IsHandleCreated)
                            main.BeginInvoke(new MethodInvoker(delegate { main.FromOtherInstance(text); }));
                    }
                }
                catch (Exception)
                {
                    Thread.Sleep(500);
                }
            }
        }
    }
}
