using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace GaleriPro
{
    // v1.2.3: gambar yang diklik dari Windows Explorer selalu tampil di SATU jendela viewer.
    // Proses GaleriPro pertama memegang mutex + pipe lokal; klik berikutnya hanya mengirim path file
    // ke proses itu lalu keluar, sehingga tidak muncul jendela ganda.
    static class SingleInstance
    {
        static Mutex mutex;
        static Control invoker;
        static ViewerForm viewer;
        static int openViewers;
        static ApplicationContext ctx;
        const int MaxMsg = 4096;

        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

        // nama unik per user + sesi Windows (user lain di komputer yang sama tidak tercampur)
        static string Key
        {
            get
            {
                string who = (Environment.UserDomainName ?? "") + "\\" + (Environment.UserName ?? "");
                string h;
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] d = sha.ComputeHash(Encoding.UTF8.GetBytes(who.ToLowerInvariant()));
                    h = BitConverter.ToString(d, 0, 8).Replace("-", "");
                }
                int sid = 0;
                try { sid = System.Diagnostics.Process.GetCurrentProcess().SessionId; } catch { }
                return "GaleriPro.Open.v1." + sid + "." + h;
            }
        }

        // true = proses ini yang pertama (menjadi penerima)
        public static bool TryClaim()
        {
            try
            {
                bool created;
                Mutex m = new Mutex(true, "Local\\" + Key, out created);
                if (created) { mutex = m; return true; }
                m.Close();
            }
            catch { }
            return false;
        }

        // kirim path ke proses GaleriPro yang sudah jalan. false = gagal, buka sendiri.
        public static bool Send(string file)
        {
            byte[] data = Encoding.UTF8.GetBytes(file);
            if (data.Length > MaxMsg) return false;
            for (int i = 0; i < 12; i++)
            {
                try
                {
                    using (NamedPipeClientStream c = new NamedPipeClientStream(".", Key, PipeDirection.Out))
                    {
                        c.Connect(250);
                        try { AllowSetForegroundWindow(-1); } catch { }
                        c.Write(data, 0, data.Length);
                        c.Flush();
                        return true;
                    }
                }
                catch { Thread.Sleep(100); }
            }
            return false;
        }

        // dipanggil di thread UI sebelum Application.Run
        public static void StartServer()
        {
            if (mutex == null || invoker != null) return;
            invoker = new Control();
            IntPtr force = invoker.Handle;
            string key = Key;
            Thread th = new Thread(delegate()
            {
                while (true)
                {
                    try
                    {
                        using (NamedPipeServerStream s = new NamedPipeServerStream(key, PipeDirection.In, 1))
                        {
                            s.WaitForConnection();
                            MemoryStream ms = new MemoryStream();
                            byte[] buf = new byte[1024];
                            int n;
                            while ((n = s.Read(buf, 0, buf.Length)) > 0)
                            {
                                ms.Write(buf, 0, n);
                                if (ms.Length > MaxMsg) break;
                            }
                            if (ms.Length > 0 && ms.Length <= MaxMsg)
                            {
                                string p = Encoding.UTF8.GetString(ms.ToArray());
                                invoker.BeginInvoke(new MethodInvoker(delegate { Received(p); }));
                            }
                        }
                    }
                    catch { Thread.Sleep(300); }
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        static void Received(string p)
        {
            // pesan dari luar divalidasi: path lengkap, file ada, ekstensi gambar
            try
            {
                if (p.IndexOf('\0') >= 0 || p.Length > 1024 || !Path.IsPathRooted(p)) return;
                string full = Path.GetFullPath(p);
                if (!File.Exists(full) || !ImageUtil.IsImage(full)) return;
                OpenFile(full);
            }
            catch { }
        }

        // mode dibuka dari Explorer: hanya jendela viewer, tanpa jendela galeri kosong di belakangnya
        public static void RunViewer(string file)
        {
            ctx = new ApplicationContext();
            OpenFile(file);
            Application.Run(ctx);
        }

        public static void OpenFile(string file)
        {
            if (viewer != null && !viewer.IsDisposed && viewer.ShowFile(file)) { BringUp(viewer); return; }
            int idx;
            List<string> list = ViewerForm.FolderImages(file, out idx);
            ViewerForm v = new ViewerForm(list, idx, false);
            viewer = v;
            openViewers++;
            v.FormClosed += delegate
            {
                openViewers--;
                if (viewer == v) viewer = null;
                if (ctx != null && openViewers <= 0) ctx.ExitThread();
            };
            v.Show();
            BringUp(v);
        }

        static void BringUp(Form f)
        {
            try
            {
                if (IsIconic(f.Handle)) ShowWindow(f.Handle, 9); // SW_RESTORE
                SetForegroundWindow(f.Handle);
                f.Activate();
            }
            catch { }
        }
    }
}
