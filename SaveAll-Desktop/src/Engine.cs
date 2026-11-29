// SaveAll Desktop - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy.
// Mesin unduh: helper SaveAll (graball_host.py) dengan Python bawaan installer, lewat stdin/stdout
// memakai format pesan yang sama dengan extension (4 byte panjang + JSON UTF-8).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace SaveAllDesktop
{
    delegate void MsgHandler(Dictionary<string, object> m);

    class Engine
    {
        Process proc;
        Stream input;
        readonly object writeLock = new object();
        readonly object waitLock = new object();
        readonly Dictionary<string, MsgHandler> waits = new Dictionary<string, MsgHandler>();
        int seq;
        public event MsgHandler Message;      // pesan unduhan (progress, done, error, ...) - dari thread lain
        public event EventHandler Stopped;
        public string LastError = "";
        public string StdErrTail = "";

        public bool Running
        {
            get
            {
                try { return proc != null && !proc.HasExited; }
                catch (Exception) { return false; }
            }
        }

        public bool Start()
        {
            if (Running) return true;
            if (!File.Exists(Paths.Python) || !File.Exists(Paths.HostScript))
            {
                LastError = L.T("Komponen mesin unduh tidak lengkap (folder engine). Pasang ulang SaveAll Desktop.",
                    "Download engine components are missing (engine folder). Reinstall SaveAll Desktop.");
                return false;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Paths.Python, "-u \"" + Paths.HostScript + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardInput = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.WorkingDirectory = Paths.HelperData;
                psi.EnvironmentVariables["SAVEALL_DATA"] = Paths.HelperData;
                psi.EnvironmentVariables["SAVEALL_PKGS"] = Paths.Pkgs;
                psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
                string path = psi.EnvironmentVariables["PATH"] ?? "";
                psi.EnvironmentVariables["PATH"] = Paths.Bin + ";" + path;
                proc = Process.Start(psi);
                input = proc.StandardInput.BaseStream;
                Thread t = new Thread(ReadLoop);
                t.IsBackground = true;
                t.Start(proc.StandardOutput.BaseStream);
                Thread e = new Thread(ErrLoop);
                e.IsBackground = true;
                e.Start(proc.StandardError);
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                proc = null;
                return false;
            }
        }

        void ErrLoop(object o)
        {
            StreamReader r = (StreamReader)o;
            try
            {
                string line;
                while ((line = r.ReadLine()) != null)
                {
                    string t = StdErrTail + line + "\n";
                    StdErrTail = t.Length > 2000 ? t.Substring(t.Length - 2000) : t;
                }
            }
            catch (Exception) { }
        }

        static byte[] ReadExact(Stream s, int n)
        {
            byte[] b = new byte[n];
            int got = 0;
            while (got < n)
            {
                int k = s.Read(b, got, n - got);
                if (k <= 0) return null;
                got += k;
            }
            return b;
        }

        void ReadLoop(object o)
        {
            Stream s = (Stream)o;
            try
            {
                while (true)
                {
                    byte[] head = ReadExact(s, 4);
                    if (head == null) break;
                    int n = BitConverter.ToInt32(head, 0);
                    if (n < 0 || n > 64 * 1024 * 1024) break;        // pesan tidak wajar: hentikan
                    byte[] body = ReadExact(s, n);
                    if (body == null) break;
                    Dictionary<string, object> m;
                    try { m = Json.Read(Encoding.UTF8.GetString(body)); }
                    catch (Exception) { continue; }
                    if (m == null) continue;
                    string rid = Json.Str(m, "rid");
                    if (rid.Length > 0)
                    {
                        MsgHandler cb = null;
                        lock (waitLock)
                        {
                            if (waits.TryGetValue(rid, out cb)) waits.Remove(rid);
                        }
                        if (cb != null) cb(m);
                        continue;
                    }
                    MsgHandler h = Message;
                    if (h != null) h(m);
                }
            }
            catch (Exception) { }
            lock (waitLock)
            {
                foreach (KeyValuePair<string, MsgHandler> kv in waits)
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["error"] = L.T("Mesin unduh berhenti.", "The download engine stopped.");
                    try { kv.Value(err); } catch (Exception) { }
                }
                waits.Clear();
            }
            EventHandler st = Stopped;
            if (st != null) st(this, EventArgs.Empty);
        }

        public bool Send(Dictionary<string, object> m)
        {
            if (!Running && !Start()) return false;
            byte[] body = Encoding.UTF8.GetBytes(Json.Write(m));
            byte[] head = BitConverter.GetBytes(body.Length);
            lock (writeLock)
            {
                try
                {
                    input.Write(head, 0, 4);
                    input.Write(body, 0, body.Length);
                    input.Flush();
                    return true;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    return false;
                }
            }
        }

        // Permintaan dengan jawaban (ping, info, adunlock, tsearch, ...). cb dipanggil dari thread lain.
        public void Request(string cmd, Dictionary<string, object> args, int timeoutMs, MsgHandler cb)
        {
            Dictionary<string, object> m = args ?? new Dictionary<string, object>();
            string rid = "r" + Interlocked.Increment(ref seq);
            m["cmd"] = cmd;
            m["rid"] = rid;
            lock (waitLock) waits[rid] = cb;
            if (!Send(m))
            {
                lock (waitLock) waits.Remove(rid);
                Dictionary<string, object> err = new Dictionary<string, object>();
                err["error"] = LastError.Length > 0 ? LastError : L.T("Mesin unduh tidak berjalan.", "The download engine is not running.");
                cb(err);
                return;
            }
            Timer timer = null;
            timer = new Timer(delegate(object state)
            {
                MsgHandler c = null;
                lock (waitLock)
                {
                    if (waits.TryGetValue(rid, out c)) waits.Remove(rid);
                }
                if (c != null)
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["error"] = L.T("Waktu habis menunggu jawaban mesin unduh.", "Timed out waiting for the download engine.");
                    c(err);
                }
                timer.Dispose();
            }, null, timeoutMs, Timeout.Infinite);
        }

        // Tutup: unduhan yang masih berjalan diminta berhenti (dijeda), lalu proses diakhiri
        public void Stop()
        {
            try { if (input != null) input.Close(); } catch (Exception) { }
            try
            {
                if (proc != null && !proc.WaitForExit(4000))
                {
                    // hentikan juga proses anak (yt-dlp, aria2) supaya tidak tertinggal
                    ProcessStartInfo k = new ProcessStartInfo("taskkill", "/PID " + proc.Id + " /T /F");
                    k.CreateNoWindow = true;
                    k.UseShellExecute = false;
                    Process tk = Process.Start(k);
                    if (tk != null) tk.WaitForExit(5000);
                    if (!proc.HasExited) proc.Kill();
                }
            }
            catch (Exception) { }
        }
    }
}
