using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GaleriPro
{
    // ================== Tangkap layar ==================
    static class ScreenCapture
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT r, int size);

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        public static string DefaultFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "GaleriPro Screenshot"); }
        }

        public static string Folder
        {
            get
            {
                string f = Db.GetSettingFresh("ShotFolder", "");
                try { if (f.Length > 0 && Path.IsPathRooted(f)) return f; } catch { }
                return DefaultFolder;
            }
        }

        public const string DefaultPattern = "{tahun}-{bulan}-{tanggal}_{jam}-{menit}";

        public static string Pattern { get { string p = Db.GetSettingFresh("ShotPattern", ""); return p.Trim().Length == 0 ? DefaultPattern : p; } }

        // nama file dari pola: {tahun} {bulan} {tanggal} {jam} {menit} {detik}
        public static string MakeName(string pattern, DateTime t)
        {
            string s = (pattern ?? "").Replace("{tahun}", t.ToString("yyyy")).Replace("{bulan}", t.ToString("MM")).Replace("{tanggal}", t.ToString("dd"))
                .Replace("{jam}", t.ToString("HH")).Replace("{menit}", t.ToString("mm")).Replace("{detik}", t.ToString("ss"));
            foreach (char ch in Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_');
            s = s.Trim().TrimEnd('.');
            if (s.Length > 150) s = s.Substring(0, 150);
            return s.Length == 0 ? t.ToString("yyyy-MM-dd_HH-mm") : s;
        }

        public static bool Sound { get { return Db.GetSettingFresh("ShotSound", "1") == "1"; } }
        static System.Media.SoundPlayer player;

        // bunyi "klik" rana kamera: sound\shutter.wav (bisa diganti sendiri),
        // kalau tidak ada pakai suara yang tertanam di GaleriPro.exe. Tanpa bunyi sistem.
        public static void PlayShutter()
        {
            if (!Sound) return;
            try
            {
                if (player == null)
                {
                    string f = Path.Combine(Path.Combine(AppInfo.ExeDir, "sound"), "shutter.wav");
                    if (File.Exists(f)) player = new System.Media.SoundPlayer(f);
                    else
                    {
                        Stream st = typeof(ScreenCapture).Assembly.GetManifestResourceStream("GaleriPro.shutter.wav");
                        if (st == null) return;
                        player = new System.Media.SoundPlayer(st);
                    }
                    player.Load();
                }
                player.Play();
            }
            catch { }
        }

        public static bool AsJpg { get { return Db.GetSettingFresh("ShotFormat", "png") == "jpg"; } }
        public static bool CopyToClipboard { get { return Db.GetSettingFresh("ShotClipboard", "1") == "1"; } }
        public static bool AutoClose { get { return Db.GetSettingFresh("ShotAutoClose", "1") == "1"; } }
        public static bool OpenEditor { get { return Db.GetSettingFresh("ShotOpen", "1") == "1"; } }

        public static Bitmap CaptureRect(Rectangle r)
        {
            if (r.Width < 1 || r.Height < 1) return null;
            Bitmap b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b))
                g.CopyFromScreen(r.Left, r.Top, 0, 0, r.Size, CopyPixelOperation.SourceCopy);
            return b;
        }

        public static Bitmap FullScreen()
        {
            return CaptureRect(SystemInformation.VirtualScreen);
        }

        public static Bitmap ActiveWindow()
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero) return FullScreen();
            RECT r;
            bool ok = false;
            try
            {
                // Windows Vista+: ukuran jendela tanpa bayangan
                if (Environment.OSVersion.Version.Major >= 6 && DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(RECT))) == 0) ok = true;
                else ok = GetWindowRect(h, out r);
            }
            catch { ok = GetWindowRect(h, out r); }
            if (!ok) return FullScreen();
            Rectangle rect = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            rect.Intersect(SystemInformation.VirtualScreen);
            if (rect.Width < 2 || rect.Height < 2) return FullScreen();
            return CaptureRect(rect);
        }

        public static Bitmap SelectArea()
        {
            Bitmap full = FullScreen();
            if (full == null) return null;
            using (AreaSelectForm f = new AreaSelectForm(full))
            {
                if (f.ShowDialog() != DialogResult.OK || f.Selection.Width < 2 || f.Selection.Height < 2) { full.Dispose(); return null; }
                Bitmap part = ImageUtil.Crop(full, f.Selection);
                full.Dispose();
                return part;
            }
        }

        // simpan PNG ke Gambar\GaleriPro Screenshot, salin ke clipboard, lalu buka di editor
        public static string SaveAndOpen(Bitmap b, string source)
        {
            return SaveAndOpen(b, source, true);
        }

        // forceOpen = true dari jendela GaleriPro (tempel / tangkap sekarang); dari tombol PrtScn ikut pengaturan
        public static string SaveAndOpen(Bitmap b, string source, bool forceOpen)
        {
            if (b == null) return null;
            string folder = Folder;
            try { Directory.CreateDirectory(folder); }
            catch { folder = DefaultFolder; Directory.CreateDirectory(folder); }
            string ext = AsJpg ? ".jpg" : ".png";
            string file = ImageUtil.UniquePath(Path.Combine(folder, MakeName(Pattern, DateTime.Now) + ext));
            ImageUtil.Save(b, file, 92, null);
            if (CopyToClipboard) { try { Clipboard.SetImage(b); } catch { } }
            b.Dispose();
            if (!forceOpen && !OpenEditor) return file;
            List<string> one = new List<string>();
            one.Add(file);
            ViewerForm v = new ViewerForm(one, 0, false);
            v.StartHint = source + " tersimpan di " + folder + "  -  edit lalu Ctrl+S  ";
            v.StartToastFile = file;
            v.CloseAfterSave = AutoClose;
            v.Show();
            try { v.TopMost = true; v.Activate(); v.TopMost = false; } catch { }
            return file;
        }
    }

    // Layar beku + seret untuk memilih area
    class AreaSelectForm : Form
    {
        Bitmap shot;
        Point a, b;
        bool dragging, has;
        public Rectangle Selection;

        public AreaSelectForm(Bitmap shot)
        {
            this.shot = shot;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = SystemInformation.VirtualScreen;
            TopMost = true;
            ShowInTaskbar = false;
            Cursor = Cursors.Cross;
            KeyPreview = true;
            Text = "Pilih area - " + AppInfo.Title;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            Shown += delegate { Activate(); };
        }

        Rectangle Sel()
        {
            return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.DrawImageUnscaled(shot, 0, 0);
            Rectangle r = Sel();
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            using (Region reg = new Region(ClientRectangle))
            {
                if (has) reg.Exclude(r);
                g.FillRegion(dim, reg);
            }
            if (has)
            {
                using (Pen p = new Pen(Theme.Accent, 2)) g.DrawRectangle(p, r);
                string t = r.Width + " x " + r.Height;
                Size ts = TextRenderer.MeasureText(t, Font);
                Rectangle tb = new Rectangle(r.X, Math.Max(0, r.Y - ts.Height - 6), ts.Width + 10, ts.Height + 4);
                using (SolidBrush bb = new SolidBrush(Theme.Accent)) g.FillRectangle(bb, tb);
                TextRenderer.DrawText(g, t, Font, tb, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            string help = "Seret untuk memilih area  -  Esc = batal  -  " + AppInfo.Title;
            Size hs = TextRenderer.MeasureText(help, Font);
            Rectangle primary = Screen.PrimaryScreen.Bounds;
            int hx = primary.X - Bounds.X + (primary.Width - hs.Width) / 2, hy = primary.Y - Bounds.Y + 24;
            using (SolidBrush hb = new SolidBrush(Color.FromArgb(200, 20, 21, 24))) g.FillRectangle(hb, hx - 12, hy - 6, hs.Width + 24, hs.Height + 12);
            TextRenderer.DrawText(g, help, Font, new Point(hx, hy), Color.White);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { DialogResult = DialogResult.Cancel; return; }
            if (e.Button != MouseButtons.Left) return;
            dragging = true; has = true; a = b = e.Location; Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging) return;
            b = e.Location; Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!dragging) return;
            dragging = false; b = e.Location;
            Rectangle r = Sel();
            if (r.Width < 3 || r.Height < 3) { has = false; Invalidate(); return; }
            Selection = r;
            DialogResult = DialogResult.OK;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    // ================== Hook tombol Print Screen (Windows 7 - 11) ==================
    delegate void PrintHandler(int mode); // 0 = layar penuh, 1 = jendela aktif, 2 = pilih area

    class KeyboardHook : IDisposable
    {
        delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);

        [StructLayout(LayoutKind.Sequential)]
        struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr extra; }

        LowLevelKeyboardProc proc; // disimpan agar tidak dibersihkan GC
        IntPtr hook = IntPtr.Zero;
        bool down;
        public PrintHandler Pressed;

        public bool Install()
        {
            proc = Callback;
            hook = SetWindowsHookEx(13, proc, GetModuleHandle("user32.dll"), 0);
            return hook != IntPtr.Zero;
        }

        static bool IsDown(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

        IntPtr Callback(int n, IntPtr w, IntPtr l)
        {
            if (n >= 0)
            {
                KBDLLHOOKSTRUCT k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(l, typeof(KBDLLHOOKSTRUCT));
                // Win+PrtScn tetap milik Windows
                if (k.vkCode == 0x2C && !IsDown(0x5B) && !IsDown(0x5C))
                {
                    int msg = w.ToInt32();
                    bool isDown = msg == 0x100 || msg == 0x104;
                    int mode = (k.flags & 0x20) != 0 || IsDown(0x12) ? 1 : (IsDown(0x11) ? 2 : 0);
                    if (isDown)
                    {
                        if (!down) { down = true; Fire(mode); }
                    }
                    else
                    {
                        if (!down) Fire(mode);
                        down = false;
                    }
                    return (IntPtr)1; // tombol ditelan
                }
            }
            return CallNextHookEx(hook, n, w, l);
        }

        void Fire(int mode)
        {
            PrintHandler h = Pressed;
            if (h != null) { try { h(mode); } catch { } }
        }

        public void Dispose()
        {
            if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
        }
    }

    // ================== Mode tray (berjalan di latar) ==================
    class TrayApp : ApplicationContext
    {
        NotifyIcon icon;
        KeyboardHook kb;
        Control invoker;
        bool busy;
        EventWaitHandle exitEvt;

        public TrayApp(EventWaitHandle exitEvt)
        {
            this.exitEvt = exitEvt;
            invoker = new Control();
            IntPtr force = invoker.Handle;

            icon = new NotifyIcon();
            try { icon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { icon.Icon = SystemIcons.Application; }
            icon.Text = "GaleriPro v" + AppInfo.Version + " - tekan PrtScn";
            ContextMenuStrip cm = new ContextMenuStrip();
            cm.Items.Add(Item("Tangkap Layar Penuh   (PrtScn)", delegate { Capture(0); }));
            cm.Items.Add(Item("Tangkap Jendela Aktif   (Alt+PrtScn)", delegate { Capture(1); }));
            cm.Items.Add(Item("Tangkap Area   (Ctrl+PrtScn)", delegate { Capture(2); }));
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add(Item("Buka GaleriPro", delegate { OpenMain(null); }));
            cm.Items.Add(Item("Buka Folder Screenshot", delegate { OpenMain(ScreenCapture.Folder); }));
            cm.Items.Add(Item("Pengaturan Screenshot (folder, format)...", delegate { using (ShotSettingsDialog d = new ShotSettingsDialog()) d.ShowDialog(); }));
            cm.Items.Add(Item("Pengaturan Print Screen Windows...", delegate { OpenWinSettings(); }));
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add(Item("Matikan Print Screen ke GaleriPro", delegate { TrayManager.Disable(false); ExitTray(); }));
            cm.Items.Add(Item("Keluar (sampai Windows dinyalakan ulang)", delegate { ExitTray(); }));
            Theme.Apply(cm);
            icon.ContextMenuStrip = cm;
            icon.DoubleClick += delegate { OpenMain(null); };
            icon.Visible = true;

            kb = new KeyboardHook();
            kb.Pressed = delegate(int mode)
            {
                try { invoker.BeginInvoke(new MethodInvoker(delegate { Capture(mode); })); } catch { }
            };
            if (!kb.Install())
                icon.ShowBalloonTip(5000, AppInfo.Title, "Tombol Print Screen tidak bisa dipasang. Gunakan menu ikon tray ini.", ToolTipIcon.Warning);
            else if (Db.GetSetting("PrtScnTipShown", "0") != "1")
            {
                icon.ShowBalloonTip(6000, AppInfo.Title + " siap",
                    "PrtScn = layar penuh, Alt+PrtScn = jendela, Ctrl+PrtScn = area.\r\nHasil langsung terbuka di editor GaleriPro.", ToolTipIcon.Info);
                Db.SetSetting("PrtScnTipShown", "1"); Db.SaveSettings();
            }

            // dimatikan dari jendela GaleriPro lain
            Thread t = new Thread(delegate()
            {
                try
                {
                    exitEvt.WaitOne();
                    invoker.BeginInvoke(new MethodInvoker(ExitTray));
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        ToolStripMenuItem Item(string text, EventHandler click)
        {
            ToolStripMenuItem m = new ToolStripMenuItem(text);
            m.Click += click;
            return m;
        }

        void Capture(int mode)
        {
            if (busy) return;
            busy = true;
            try
            {
                Bitmap b;
                string name;
                if (mode == 1) { b = ScreenCapture.ActiveWindow(); name = "Screenshot jendela"; }
                else if (mode == 2) { Thread.Sleep(120); b = ScreenCapture.SelectArea(); name = "Screenshot area"; }
                else { b = ScreenCapture.FullScreen(); name = "Screenshot layar"; }
                if (b != null)
                {
                    ScreenCapture.PlayShutter();
                    bool open = ScreenCapture.OpenEditor;
                    string f = ScreenCapture.SaveAndOpen(b, name, false);
                    if (!open && f != null)
                        icon.ShowBalloonTip(3000, AppInfo.Title, name + " tersimpan:\r\n" + f, ToolTipIcon.Info);
                }
            }
            catch (Exception ex)
            {
                icon.ShowBalloonTip(4000, AppInfo.Title, "Gagal menangkap layar: " + ex.Message, ToolTipIcon.Error);
            }
            finally { busy = false; }
        }

        void OpenMain(string folder)
        {
            try
            {
                if (folder != null) Directory.CreateDirectory(folder);
                if (folder != null) Process.Start(Application.ExecutablePath, "\"" + folder + "\"");
                else Process.Start(Application.ExecutablePath);
            }
            catch { }
        }

        static void OpenWinSettings()
        {
            try
            {
                if (Environment.OSVersion.Version.Major >= 10) Process.Start("ms-settings:easeofaccess-keyboard");
                else MessageBox.Show("Di Windows 7/8 tidak ada pengaturan khusus; PrtScn langsung ditangani GaleriPro.", AppInfo.Title);
            }
            catch { }
        }

        void ExitTray()
        {
            if (kb != null) { kb.Dispose(); kb = null; }
            if (icon != null) { icon.Visible = false; icon.Dispose(); icon = null; }
            ExitThread();
        }
    }

    // Menyalakan / mematikan mode Print Screen (tray + jalan otomatis saat Windows start)
    static class TrayManager
    {
        public const string MutexName = "GaleriPro.Tray.v1";
        public const string ExitName = "GaleriPro.Tray.Exit.v1";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "GaleriPro Print Screen";

        public static bool Enabled { get { return Db.GetSettingFresh("PrtScn", "0") == "1"; } }

        // hentikan proses tray (pengaturan tetap), dipakai installer saat update
        public static void StopTray()
        {
            try { using (EventWaitHandle e = EventWaitHandle.OpenExisting(ExitName)) e.Set(); } catch { }
        }

        public static bool IsRunning
        {
            get
            {
                try { using (Mutex m = Mutex.OpenExisting(MutexName)) return true; }
                catch { return false; }
            }
        }

        public static void Enable()
        {
            Db.SetSetting("PrtScn", "1"); Db.SaveSettings();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                    k.SetValue(RunName, "\"" + Application.ExecutablePath + "\" /tray");
            }
            catch { }
            if (!IsRunning)
            {
                try { Process.Start(Application.ExecutablePath, "/tray"); } catch { }
            }
        }

        public static void Disable(bool signalTray)
        {
            Db.SetSetting("PrtScn", "0"); Db.SaveSettings();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                    if (k != null) k.DeleteValue(RunName, false);
            }
            catch { }
            if (signalTray) StopTray();
        }

        // dipanggil dari Program.Main untuk argumen /tray
        public static void RunTray()
        {
            bool created;
            using (Mutex m = new Mutex(true, MutexName, out created))
            {
                if (!created) return;
                using (EventWaitHandle exitEvt = new EventWaitHandle(false, EventResetMode.AutoReset, ExitName))
                {
                    Application.Run(new TrayApp(exitEvt));
                }
                GC.KeepAlive(m);
            }
        }
    }

    // ================== Pengaturan Screenshot ==================
    class ShotSettingsDialog : DarkDialog
    {
        TextBox txtFolder;
        RadioButton rbPng, rbJpg;
        CheckBox chkClip, chkOpen, chkSound, chkClose;

        ComboBox cboName;
        TextBox txtPattern;
        Label lblPreview;
        static readonly string[] Presets = {
            "{tahun}-{bulan}-{tanggal}_{jam}-{menit}", "{tahun}-{bulan}-{tanggal}_{jam}-{menit}-{detik}",
            "Screenshot_{tahun}-{bulan}-{tanggal}_{jam}-{menit}-{detik}", "{tahun}{bulan}{tanggal}_{jam}{menit}{detik}" };

        void UpdatePreview()
        {
            if (lblPreview == null) return;
            lblPreview.Text = "Contoh: " + ScreenCapture.MakeName(txtPattern.Text, DateTime.Now) + (rbJpg != null && rbJpg.Checked ? ".jpg" : ".png");
        }

        public ShotSettingsDialog() : base("Pengaturan Screenshot", 460, 406)
        {
            L("Folder penyimpanan screenshot", 12, 12, 436);
            txtFolder = new TextBox();
            txtFolder.Location = new Point(12, 34); txtFolder.Width = 340;
            txtFolder.Text = ScreenCapture.Folder;
            Controls.Add(txtFolder);
            Button browse = Btn("Pilih...", 358, 32, 90, DialogResult.None);
            browse.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.Description = "Pilih folder untuk menyimpan screenshot";
                    d.ShowNewFolderButton = true;
                    if (Directory.Exists(txtFolder.Text)) d.SelectedPath = txtFolder.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) txtFolder.Text = d.SelectedPath;
                }
            };
            Button def = Btn("Kembalikan ke folder bawaan", 12, 64, 200, DialogResult.None);
            def.Click += delegate { txtFolder.Text = ScreenCapture.DefaultFolder; };
            Button openF = Btn("Buka folder", 218, 64, 110, DialogResult.None);
            openF.Click += delegate
            {
                try { Directory.CreateDirectory(txtFolder.Text); Process.Start("explorer.exe", "\"" + txtFolder.Text.Replace("\"", "") + "\""); } catch { }
            };

            L("Format file", 12, 106, 100);
            rbPng = new RadioButton(); rbPng.Text = "PNG (tajam, cocok untuk teks)"; rbPng.Location = new Point(110, 104); rbPng.Width = 210;
            rbJpg = new RadioButton(); rbJpg.Text = "JPG (lebih kecil)"; rbJpg.Location = new Point(322, 104); rbJpg.Width = 130;
            if (ScreenCapture.AsJpg) rbJpg.Checked = true; else rbPng.Checked = true;
            rbJpg.CheckedChanged += delegate { UpdatePreview(); };
            Controls.Add(rbPng); Controls.Add(rbJpg);

            chkClip = new CheckBox(); chkClip.Text = "Salin juga ke clipboard (bisa langsung Ctrl+V di WhatsApp/Word)";
            chkClip.Location = new Point(12, 136); chkClip.Width = 436; chkClip.Checked = ScreenCapture.CopyToClipboard;
            Controls.Add(chkClip);
            chkOpen = new CheckBox(); chkOpen.Text = "Langsung buka di editor GaleriPro setelah menekan PrtScn";
            chkOpen.Location = new Point(12, 162); chkOpen.Width = 436; chkOpen.Checked = ScreenCapture.OpenEditor;
            Controls.Add(chkOpen);
            chkSound = new CheckBox(); chkSound.Text = "Bunyi \"klik\" kamera saat menangkap layar";
            chkSound.Location = new Point(12, 188); chkSound.Width = 436; chkSound.Checked = ScreenCapture.Sound;
            chkSound.CheckedChanged += delegate { if (chkSound.Checked) { Db.SetSetting("ShotSound", "1"); ScreenCapture.PlayShutter(); } };
            Controls.Add(chkSound);
            chkClose = new CheckBox(); chkClose.Text = "Tutup jendela editor otomatis setelah disimpan (Ctrl+S)";
            chkClose.Location = new Point(12, 214); chkClose.Width = 436; chkClose.Checked = ScreenCapture.AutoClose;
            Controls.Add(chkClose);

            L("Nama file", 12, 248, 100);
            cboName = new ComboBox(); cboName.DropDownStyle = ComboBoxStyle.DropDownList;
            cboName.Items.AddRange(new object[] {
                "tahun-bulan-tanggal_jam-menit", "tahun-bulan-tanggal_jam-menit-detik", "Screenshot_tahun-bulan-tanggal_jam-menit-detik",
                "tahunbulantanggal_jammenitdetik", "Kustom (ketik sendiri)" });
            cboName.Location = new Point(110, 244); cboName.Width = 338;
            Controls.Add(cboName);
            L("Pola", 12, 282, 100);
            txtPattern = new TextBox(); txtPattern.Location = new Point(110, 278); txtPattern.Width = 338; txtPattern.MaxLength = 120;
            txtPattern.Text = ScreenCapture.Pattern;
            Controls.Add(txtPattern);
            Label tok = L("Kode: {tahun} {bulan} {tanggal} {jam} {menit} {detik}  - teks lain bebas, mis. Kantor_{tanggal}", 12, 308, 436);
            tok.ForeColor = Theme.Dim;
            lblPreview = L("", 12, 330, 436);
            lblPreview.ForeColor = Theme.Star;
            int pi = Array.IndexOf(Presets, txtPattern.Text);
            cboName.SelectedIndex = pi >= 0 ? pi : 4;
            cboName.SelectedIndexChanged += delegate
            {
                if (cboName.SelectedIndex < Presets.Length) txtPattern.Text = Presets[cboName.SelectedIndex];
                txtPattern.ReadOnly = cboName.SelectedIndex < Presets.Length;
                UpdatePreview();
            };
            txtPattern.ReadOnly = cboName.SelectedIndex < Presets.Length;
            txtPattern.TextChanged += delegate { UpdatePreview(); };
            UpdatePreview();
            Button save = Btn("Simpan", 272, 364, 84, DialogResult.OK);
            save.Click += delegate
            {
                string f = txtFolder.Text.Trim().Trim('"');
                try
                {
                    if (f.Length == 0 || !Path.IsPathRooted(f)) throw new Exception("Isi folder lengkap, contoh D:\\Screenshot");
                    f = Path.GetFullPath(f);
                    Directory.CreateDirectory(f);
                    string test = Path.Combine(f, "~galeripro_test.tmp");
                    File.WriteAllText(test, "ok");
                    File.Delete(test);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Folder tidak bisa dipakai: " + ex.Message, AppInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
                Db.SetSetting("ShotFolder", string.Equals(f, ScreenCapture.DefaultFolder, StringComparison.OrdinalIgnoreCase) ? "" : f);
                Db.SetSetting("ShotFormat", rbJpg.Checked ? "jpg" : "png");
                Db.SetSetting("ShotClipboard", chkClip.Checked ? "1" : "0");
                Db.SetSetting("ShotOpen", chkOpen.Checked ? "1" : "0");
                Db.SetSetting("ShotSound", chkSound.Checked ? "1" : "0");
                Db.SetSetting("ShotAutoClose", chkClose.Checked ? "1" : "0");
                Db.SetSetting("ShotPattern", txtPattern.Text.Trim() == ScreenCapture.DefaultPattern ? "" : txtPattern.Text.Trim());
                Db.SaveSettings();
            };
            AcceptButton = save;
            CancelButton = Btn("Batal", 364, 364, 84, DialogResult.Cancel);
            Finish();
        }
    }
}
