using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace MediaPro
{
    internal sealed class VideoPanel : Panel
    {
        public VideoPanel()
        {
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.Black;
        }
    }

    internal sealed class MainForm : Form, IMessageFilter
    {
        // ---------- data ----------
        private static readonly HashSet<string> VideoExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            ".avi", ".mkv", ".mp4", ".m4v", ".mov", ".wmv", ".flv", ".f4v", ".webm", ".mpg", ".mpeg", ".mpe", ".ts", ".m2ts", ".mts",
            ".vob", ".3gp", ".3g2", ".ogv", ".rm", ".rmvb", ".asf", ".divx", ".xvid", ".hevc", ".h264", ".h265", ".dat", ".m2v", ".dv", ".mxf" };
        private static readonly HashSet<string> AudioExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            ".mp3", ".wav", ".flac", ".aac", ".m4a", ".ogg", ".oga", ".opus", ".wma", ".ape", ".ac3", ".dts", ".mka", ".aif", ".aiff",
            ".amr", ".mid", ".midi", ".mpc", ".wv", ".tta", ".alac", ".mp2", ".au" };
        private static readonly HashSet<string> SubExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            ".srt", ".ass", ".ssa", ".sub", ".idx", ".vtt", ".smi", ".sami", ".txt", ".usf" };
        private static readonly HashSet<string> ListExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".m3u", ".m3u8", ".pls" };

        private static readonly string[] AspectNames = { "Bawaan", "16:9", "4:3", "16:10", "21:9", "2.35:1", "1:1", "5:4", "Isi layar (stretch)" };
        private static readonly string[] AspectValues = { null, "16:9", "4:3", "16:10", "21:9", "235:100", "1:1", "5:4", "FILL" };
        private static readonly string[] CropNames = { "Tanpa crop", "16:9", "4:3", "16:10", "2.35:1", "1:1" };
        private static readonly string[] CropValues = { null, "16:9", "4:3", "16:10", "235:100", "1:1" };
        private static readonly string[] ZoomNames = { "Pas layar", "50%", "100% (asli)", "200%" };
        private static readonly float[] ZoomValues = { 0f, 0.5f, 1f, 2f };
        private static readonly string[] DeintNames = { "Mati", "Yadif", "Yadif 2x", "Blend", "Bob", "Linear" };
        private static readonly string[] DeintValues = { null, "yadif", "yadif2x", "blend", "bob", "linear" };
        private static readonly string[] ChannelNames = { "Stereo", "Stereo terbalik", "Kiri saja", "Kanan saja", "Dolby Surround" };
        private static readonly int[] ChannelValues = { 1, 2, 3, 4, 5 };
        private static readonly float[] Rates = { 0.25f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f, 3f, 4f };

        private readonly string[] startArgs;
        private readonly AppSettings cfg;
        private VlcPlayer player;
        private readonly VlcWorker worker = new VlcWorker();
        private bool vlcStarting;
        private string vlcError;
        private readonly List<string> playlist = new List<string>();
        private int current = -1;
        private readonly Random rnd = new Random();

        // ---------- UI ----------
        private readonly ToolTip tip = new ToolTip();
        private MenuStrip menu;
        private ContextMenuStrip ctx;
        private VideoPanel videoHost;
        private Panel bar, plPanel;
        private Splitter splitter;
        private ListBox plList;
        private Label plHeader, lblTime, lblStatus, lblVol;
        private SeekBar seek;
        private VolumeBar vol;
        private IconButton bOpen, bPrev, bPlay, bStop, bNext, bSnap, bPlaylist, bFull, bVol;
        private readonly Timer timer = new Timer();
        private readonly Timer clickTimer = new Timer();
        private readonly Timer volTimer = new Timer();
        private DateTime volReapplyAt = DateTime.MinValue;
        private int lastVolPush = Environment.TickCount - 1000;
        private ToolStripMenuItem miTopMost, miShuffle, miVisual, miAutoFolder, miNormalize, miStereo;

        // ---------- state ----------
        private bool fullscreen, plWasVisible, cursorHidden, awake;
        private FormWindowState prevState;
        private Rectangle prevBounds;
        private bool endHandled, startedApplied;
        private long pendingResume;
        private float rate = 1f;
        private bool muted;
        private long subDelay, audioDelay;
        private long abA = -1, abB = -1;
        private int aspectIndex, cropIndex, zoomIndex, deintIndex, channelIndex, eqIndex = -1;
        private int repeatMode; // 0 tidak, 1 satu file, 2 semua
        private bool shuffle, audioVisual = true, autoFolder = true, normalize = true, forceStereo = true, pauseAfterStart;
        private DateTime statusUntil = DateTime.MinValue;
        private DateTime lastMove = DateTime.Now;
        private Point lastCursor;
        private PlayState lastState = PlayState.Idle;
        private string idleText;
        private bool loadingPrefs;

        public MainForm(string[] args)
        {
            startArgs = args ?? new string[0];
            cfg = AppSettings.Load();
            idleText = AppInfo.Name + "  v" + AppInfo.Version + "   ·   " + AppInfo.Credit;

            Text = AppInfo.Name + " v" + AppInfo.Version;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = Theme.UiFont;
            MinimumSize = new Size(640, 400);
            Size = new Size(1100, 680);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = false;
            AllowDrop = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUi();
            LoadPrefs();

            timer.Interval = 200;
            timer.Tick += OnTick;
            clickTimer.Interval = Math.Max(150, SystemInformation.DoubleClickTime);
            clickTimer.Tick += delegate { clickTimer.Stop(); TogglePause(); };
            volTimer.Interval = 45;
            volTimer.Tick += delegate { PushVolume(); };

            DragEnter += OnDragEnter;
            DragDrop += delegate(object s, DragEventArgs e) { DropFiles(e, true); };
            Shown += OnShownFirst;
            Application.AddMessageFilter(this);
        }

        // =====================================================================
        // UI
        // =====================================================================
        private void BuildUi()
        {
            videoHost = new VideoPanel();
            videoHost.Dock = DockStyle.Fill;
            videoHost.AllowDrop = true;
            videoHost.Paint += PaintVideoHost;
            videoHost.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && player != null && current >= 0) clickTimer.Start();
            };
            videoHost.MouseDoubleClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) { clickTimer.Stop(); ToggleFullscreen(); }
            };
            videoHost.Resize += delegate { if (AspectValues[aspectIndex] == "FILL") ApplyAspect(); };
            videoHost.DragEnter += OnDragEnter;
            videoHost.DragDrop += delegate(object s, DragEventArgs e) { DropFiles(e, true); };

            splitter = new Splitter();
            splitter.Dock = DockStyle.Right;
            splitter.Width = 4;
            splitter.BackColor = Theme.Border;
            splitter.MinExtra = 300;
            splitter.MinSize = 180;

            BuildPlaylistPanel();
            BuildBar();
            BuildMenu();
            BuildContextMenu();

            Controls.Add(videoHost);
            Controls.Add(splitter);
            Controls.Add(plPanel);
            Controls.Add(bar);
            Controls.Add(menu);
            MainMenuStrip = menu;
        }

        private void BuildBar()
        {
            bar = new Panel();
            bar.Dock = DockStyle.Bottom;
            bar.Height = 62;
            bar.BackColor = Theme.Panel;
            bar.AllowDrop = true;
            bar.DragEnter += OnDragEnter;
            bar.DragDrop += delegate(object s, DragEventArgs e) { DropFiles(e, true); };

            seek = new SeekBar();
            seek.Scrub += delegate
            {
                if (player != null && player.IsActive && player.Seekable)
                {
                    player.Position = (float)seek.ScrubValue;
                    long len = player.Length;
                    lblTime.Text = Fmt.Time((long)(len * seek.ScrubValue)) + " / " + Fmt.Time(len);
                }
            };
            seek.HoverText = delegate(double v)
            {
                if (player == null) return null;
                long len = player.Length;
                return len > 0 ? Fmt.Time((long)(len * v)) : null;
            };

            bOpen = new IconButton(IconKind.Open, "Buka file (Ctrl+O)", tip);
            bPrev = new IconButton(IconKind.Prev, "Sebelumnya (Page Up)", tip);
            bPlay = new IconButton(IconKind.Play, "Putar / Jeda (Spasi)", tip);
            bPlay.Big = true;
            bPlay.Size = new Size(36, 36);
            bStop = new IconButton(IconKind.Stop, "Stop (S)", tip);
            bNext = new IconButton(IconKind.Next, "Berikutnya (Page Down)", tip);
            bSnap = new IconButton(IconKind.Snapshot, "Screenshot (Ctrl+E)", tip);
            bPlaylist = new IconButton(IconKind.Playlist, "Playlist (Ctrl+L)", tip);
            bFull = new IconButton(IconKind.Fullscreen, "Layar penuh (Enter)", tip);
            bVol = new IconButton(IconKind.Volume, "Bisu (M)", tip);

            bOpen.Click += delegate { OpenFilesDialog(); };
            bPrev.Click += delegate { Prev(); };
            bPlay.Click += delegate { TogglePause(); };
            bStop.Click += delegate { StopPlayback(); };
            bNext.Click += delegate { Next(true); };
            bSnap.Click += delegate { Snapshot(); };
            bPlaylist.Click += delegate { TogglePlaylist(); };
            bFull.Click += delegate { ToggleFullscreen(); };
            bVol.Click += delegate { ToggleMute(); };

            vol = new VolumeBar();
            vol.Size = new Size(96, 16);
            vol.ValueChanged += delegate { ApplyVolume(!loadingPrefs); };
            tip.SetToolTip(vol, "Volume (roda mouse / Atas-Bawah). Di atas 100% = penguat");

            lblTime = MakeLabel("00:00 / 00:00", Theme.Text);
            lblTime.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblStatus = MakeLabel(idleText, Theme.TextDim);
            lblStatus.AutoEllipsis = true;
            lblVol = MakeLabel("100%", Theme.TextDim);
            lblVol.TextAlign = ContentAlignment.MiddleLeft;

            bar.Controls.AddRange(new Control[] { seek, bOpen, bPrev, bPlay, bStop, bNext, lblTime, lblStatus, bSnap, bPlaylist, bFull, bVol, vol, lblVol });
            bar.Resize += delegate { LayoutBar(); };
            LayoutBar();
        }

        private static Label MakeLabel(string text, Color c)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = c;
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.AutoSize = false;
            return l;
        }

        private void LayoutBar()
        {
            int w = bar.ClientSize.Width;
            seek.SetBounds(8, 4, Math.Max(10, w - 16), 16);
            int y = 25;
            int x = 8;
            bOpen.Location = new Point(x, y); x += 38;
            bPrev.Location = new Point(x, y); x += 36;
            bPlay.Location = new Point(x, y - 3); x += 40;
            bStop.Location = new Point(x, y); x += 36;
            bNext.Location = new Point(x, y); x += 42;
            lblTime.SetBounds(x, y, 130, 30); x += 134;

            int r = w - 8;
            lblVol.SetBounds(r - 42, y, 42, 30); r -= 44;
            vol.Location = new Point(r - vol.Width, y + 7); r -= vol.Width + 2;
            bVol.Location = new Point(r - 34, y); r -= 38;
            bFull.Location = new Point(r - 34, y); r -= 36;
            bPlaylist.Location = new Point(r - 34, y); r -= 36;
            bSnap.Location = new Point(r - 34, y); r -= 40;
            lblStatus.SetBounds(x, y, Math.Max(0, r - x), 30);
        }

        private void BuildPlaylistPanel()
        {
            plPanel = new Panel();
            plPanel.Dock = DockStyle.Right;
            plPanel.Width = 300;
            plPanel.BackColor = Theme.Panel;
            plPanel.AllowDrop = true;

            plHeader = MakeLabel("  PLAYLIST", Theme.Accent);
            plHeader.Dock = DockStyle.Top;
            plHeader.Height = 30;
            plHeader.Font = Theme.UiBold;
            plHeader.BackColor = Theme.Panel2;

            plList = new ListBox();
            plList.Dock = DockStyle.Fill;
            plList.BorderStyle = BorderStyle.None;
            plList.BackColor = Theme.Back;
            plList.ForeColor = Theme.Text;
            plList.DrawMode = DrawMode.OwnerDrawFixed;
            plList.ItemHeight = 24;
            plList.IntegralHeight = false;
            plList.SelectionMode = SelectionMode.MultiExtended;
            plList.AllowDrop = true;
            plList.DrawItem += DrawPlaylistItem;
            plList.DoubleClick += delegate { if (plList.SelectedIndex >= 0) PlayIndex(plList.SelectedIndex); };
            plList.DragEnter += OnDragEnter;
            plList.DragDrop += delegate(object s, DragEventArgs e) { DropFiles(e, false); };

            FlowLayoutPanel tools = new FlowLayoutPanel();
            tools.Dock = DockStyle.Bottom;
            tools.Height = 64;
            tools.Padding = new Padding(4, 4, 4, 2);
            tools.BackColor = Theme.Panel;
            AddTool(tools, "+ File", "Tambah file ke playlist", delegate { AddFilesDialog(); });
            AddTool(tools, "+ Folder", "Tambah folder (termasuk subfolder)", delegate { AddFolderDialog(false); });
            AddTool(tools, "Hapus", "Hapus item terpilih (Delete)", delegate { RemoveSelected(); });
            AddTool(tools, "Kosongkan", "Kosongkan playlist", delegate { ClearPlaylist(); });
            AddTool(tools, "Naik", "Pindah ke atas", delegate { MoveSelected(-1); });
            AddTool(tools, "Turun", "Pindah ke bawah", delegate { MoveSelected(1); });
            AddTool(tools, "Simpan", "Simpan playlist (.m3u8)", delegate { SavePlaylistDialog(); });
            AddTool(tools, "Muat", "Muat playlist (.m3u/.m3u8/.pls)", delegate { LoadPlaylistDialog(); });

            plPanel.Controls.Add(plList);
            plPanel.Controls.Add(tools);
            plPanel.Controls.Add(plHeader);
        }

        private void AddTool(FlowLayoutPanel p, string text, string hint, EventHandler h)
        {
            FlatTextButton b = new FlatTextButton(text);
            b.Width = 67;
            b.Margin = new Padding(2);
            b.Click += h;
            tip.SetToolTip(b, hint);
            p.Controls.Add(b);
        }

        private void DrawPlaylistItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= playlist.Count) return;
            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool cur = e.Index == current;
            Color back = sel ? Color.FromArgb(60, 60, 72) : (e.Index % 2 == 0 ? Theme.Back : Color.FromArgb(30, 30, 34));
            using (SolidBrush b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
            if (cur)
                using (SolidBrush a = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(a, e.Bounds.X, e.Bounds.Y, 3, e.Bounds.Height);
            Rectangle numR = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, 34, e.Bounds.Height);
            Rectangle txtR = new Rectangle(e.Bounds.X + 40, e.Bounds.Y, e.Bounds.Width - 46, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, (e.Index + 1).ToString(CultureInfo.InvariantCulture), Theme.UiFont, numR, Theme.TextDim,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics, DisplayName(e.Index), cur ? Theme.UiBold : Theme.UiFont, txtR, cur ? Theme.Accent : Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        // ---------------- Menu ----------------
        private ToolStripMenuItem Item(string text, string keys, EventHandler h)
        {
            ToolStripMenuItem mi = new ToolStripMenuItem(text);
            if (!string.IsNullOrEmpty(keys)) mi.ShortcutKeyDisplayString = keys;
            if (h != null) mi.Click += h;
            return mi;
        }

        private ToolStripMenuItem TopMenu(string text)
        {
            ToolStripMenuItem mi = new ToolStripMenuItem(text);
            mi.ForeColor = Theme.Text;
            return mi;
        }

        /// <summary>Submenu pilihan tunggal; tanda centang diperbarui tiap kali dibuka.</summary>
        private ToolStripMenuItem Radio(string text, string[] names, Func<int> getCur, Action<int> set)
        {
            ToolStripMenuItem parent = new ToolStripMenuItem(text);
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem mi = new ToolStripMenuItem(names[i]);
                mi.Click += delegate { set(idx); };
                parent.DropDownItems.Add(mi);
            }
            parent.DropDownOpening += delegate
            {
                int c = getCur();
                for (int i = 0; i < parent.DropDownItems.Count; i++)
                {
                    ToolStripMenuItem mi = parent.DropDownItems[i] as ToolStripMenuItem;
                    if (mi != null) mi.Checked = i == c;
                }
            };
            return parent;
        }

        private ToolStripMenuItem DynamicMenu(string text, Action<ToolStripMenuItem> fill)
        {
            ToolStripMenuItem parent = new ToolStripMenuItem(text);
            ToolStripMenuItem placeholder = new ToolStripMenuItem("(kosong)");
            placeholder.Enabled = false;
            parent.DropDownItems.Add(placeholder);
            parent.DropDownOpening += delegate { fill(parent); };
            return parent;
        }

        private ToolStripMenuItem SpeedMenu()
        {
            string[] names = new string[Rates.Length];
            for (int i = 0; i < Rates.Length; i++) names[i] = Rates[i].ToString("0.##", CultureInfo.InvariantCulture) + "x";
            ToolStripMenuItem m = Radio("Kecepatan", names,
                delegate { for (int i = 0; i < Rates.Length; i++) if (Math.Abs(Rates[i] - rate) < 0.001f) return i; return -1; },
                delegate(int i) { SetRate(Rates[i]); });
            m.DropDownItems.Add(new ToolStripSeparator());
            m.DropDownItems.Add(Item("Lebih cepat +0.1", "C", delegate { SetRate(rate + 0.1f); }));
            m.DropDownItems.Add(Item("Lebih lambat -0.1", "X", delegate { SetRate(rate - 0.1f); }));
            m.DropDownItems.Add(Item("Normal", "Z", delegate { SetRate(1f); }));
            return m;
        }

        private ToolStripMenuItem AspectMenu()
        {
            return Radio("Rasio aspek", AspectNames, delegate { return aspectIndex; }, delegate(int i) { aspectIndex = i; ApplyAspect(); Osd("Rasio aspek: " + AspectNames[i]); });
        }

        private void BuildMenu()
        {
            menu = new MenuStrip();
            menu.Renderer = new DarkRenderer();
            menu.BackColor = Theme.Back;
            menu.ForeColor = Theme.Text;
            menu.Padding = new Padding(4, 2, 0, 2);
            menu.ShowItemToolTips = true;

            ToolStripMenuItem mFile = TopMenu("File");
            mFile.DropDownItems.Add(Item("Buka file...", "Ctrl+O", delegate { OpenFilesDialog(); }));
            mFile.DropDownItems.Add(Item("Buka folder...", "Ctrl+F", delegate { AddFolderDialog(true); }));
            mFile.DropDownItems.Add(Item("Buka URL / stream...", "Ctrl+U", delegate { OpenUrlDialog(); }));
            mFile.DropDownItems.Add(DynamicMenu("File terakhir", FillRecent));
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add(Item("Screenshot", "Ctrl+E", delegate { Snapshot(); }));
            mFile.DropDownItems.Add(Item("Buka folder screenshot", null, delegate { OpenSnapshotFolder(); }));
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add(Item("Keluar", "Alt+F4", delegate { Close(); }));

            ToolStripMenuItem mPlay = TopMenu("Putar");
            mPlay.DropDownItems.Add(Item("Putar / Jeda", "Spasi", delegate { TogglePause(); }));
            mPlay.DropDownItems.Add(Item("Stop", "S", delegate { StopPlayback(); }));
            mPlay.DropDownItems.Add(Item("Sebelumnya", "PgUp", delegate { Prev(); }));
            mPlay.DropDownItems.Add(Item("Berikutnya", "PgDn", delegate { Next(true); }));
            mPlay.DropDownItems.Add(new ToolStripSeparator());
            mPlay.DropDownItems.Add(Item("Maju 5 detik", "Kanan", delegate { SeekBy(5000); }));
            mPlay.DropDownItems.Add(Item("Mundur 5 detik", "Kiri", delegate { SeekBy(-5000); }));
            mPlay.DropDownItems.Add(Item("Lompat ke waktu...", "Ctrl+G", delegate { JumpDialog(); }));
            mPlay.DropDownItems.Add(Item("Maju 1 frame", "F", delegate { NextFrame(); }));
            mPlay.DropDownItems.Add(SpeedMenu());
            ToolStripMenuItem mAb = new ToolStripMenuItem("Ulang A-B");
            mAb.DropDownItems.Add(Item("Set titik A", "[", delegate { SetA(); }));
            mAb.DropDownItems.Add(Item("Set titik B", "]", delegate { SetB(); }));
            mAb.DropDownItems.Add(Item("Hapus ulang A-B", "\\", delegate { ClearAB(); }));
            mPlay.DropDownItems.Add(mAb);
            mPlay.DropDownItems.Add(new ToolStripSeparator());
            mPlay.DropDownItems.Add(Radio("Ulangi", new string[] { "Tidak", "Ulangi file ini", "Ulangi semua" },
                delegate { return repeatMode; }, delegate(int i) { repeatMode = i; Osd("Ulangi: " + (i == 0 ? "tidak" : (i == 1 ? "file ini" : "semua"))); }));
            miShuffle = Item("Acak", null, delegate { shuffle = !shuffle; miShuffle.Checked = shuffle; Osd(shuffle ? "Acak: aktif" : "Acak: mati"); });
            mPlay.DropDownItems.Add(miShuffle);

            ToolStripMenuItem mVideo = TopMenu("Video");
            mVideo.DropDownItems.Add(Item("Layar penuh", "Enter", delegate { ToggleFullscreen(); }));
            miTopMost = Item("Selalu di atas", "Ctrl+T", delegate { ToggleTopMost(); });
            mVideo.DropDownItems.Add(miTopMost);
            mVideo.DropDownItems.Add(new ToolStripSeparator());
            mVideo.DropDownItems.Add(AspectMenu());
            mVideo.DropDownItems.Add(Radio("Crop", CropNames, delegate { return cropIndex; }, delegate(int i) { cropIndex = i; if (player != null) player.SetCrop(CropValues[i]); Osd("Crop: " + CropNames[i]); }));
            mVideo.DropDownItems.Add(Radio("Zoom", ZoomNames, delegate { return zoomIndex; }, delegate(int i) { zoomIndex = i; if (player != null) player.SetScale(ZoomValues[i]); Osd("Zoom: " + ZoomNames[i]); }));
            mVideo.DropDownItems.Add(Radio("Deinterlace", DeintNames, delegate { return deintIndex; }, delegate(int i) { deintIndex = i; if (player != null) player.SetDeinterlace(DeintValues[i]); Osd("Deinterlace: " + DeintNames[i]); }));
            mVideo.DropDownItems.Add(Item("Penyesuaian warna...", null, delegate { ShowAdjust(); }));

            ToolStripMenuItem mAudio = TopMenu("Audio");
            mAudio.DropDownItems.Add(DynamicMenu("Trek audio", FillAudioTracks));
            mAudio.DropDownItems.Add(Item("Muat audio eksternal...", null, delegate { LoadExternalAudio(); }));
            mAudio.DropDownItems.Add(DynamicMenu("Equalizer", FillEqualizer));
            miNormalize = Item("Normalisasi volume (suara rata)", null, delegate { ToggleNormalize(); });
            miNormalize.ToolTipText = "Suara kecil (dialog) diangkat, suara keras (ledakan, iklan, musik) diredam, level antar file disamakan";
            mAudio.DropDownItems.Add(miNormalize);
            miStereo = Item("Paksa stereo (dialog film 5.1 jelas)", null, delegate { ToggleForceStereo(); });
            miStereo.ToolTipText = "Gabungkan suara 5.1/7.1 ke 2 speaker/headset. Matikan hanya bila memakai speaker 5.1 sungguhan";
            mAudio.DropDownItems.Add(miStereo);
            mAudio.DropDownItems.Add(Radio("Kanal", ChannelNames, delegate { return channelIndex; }, delegate(int i) { channelIndex = i; if (player != null) player.SetChannel(ChannelValues[i]); Osd("Kanal: " + ChannelNames[i]); }));
            ToolStripMenuItem mAsync = new ToolStripMenuItem("Sinkron audio");
            mAsync.DropDownItems.Add(Item("Audio lebih awal -0.1 dtk", "Ctrl+<", delegate { ChangeAudioDelay(-100); }));
            mAsync.DropDownItems.Add(Item("Audio lebih lambat +0.1 dtk", "Ctrl+>", delegate { ChangeAudioDelay(100); }));
            mAsync.DropDownItems.Add(Item("Reset", null, delegate { ChangeAudioDelay(-audioDelay); }));
            mAudio.DropDownItems.Add(mAsync);
            mAudio.DropDownItems.Add(new ToolStripSeparator());
            mAudio.DropDownItems.Add(Item("Volume naik", "Atas", delegate { ChangeVolume(5); }));
            mAudio.DropDownItems.Add(Item("Volume turun", "Bawah", delegate { ChangeVolume(-5); }));
            mAudio.DropDownItems.Add(Item("Bisu", "M", delegate { ToggleMute(); }));
            miVisual = Item("Visualisasi saat memutar musik", null, delegate { audioVisual = !audioVisual; miVisual.Checked = audioVisual; Osd(audioVisual ? "Visualisasi aktif (file berikutnya)" : "Visualisasi mati (file berikutnya)"); });
            mAudio.DropDownItems.Add(miVisual);

            ToolStripMenuItem mSub = TopMenu("Subtitle");
            mSub.DropDownItems.Add(DynamicMenu("Trek subtitle", FillSubTracks));
            mSub.DropDownItems.Add(Item("Muat file subtitle...", null, delegate { LoadSubtitleDialog(); }));
            mSub.DropDownItems.Add(Item("Ganti trek subtitle", "L", delegate { CycleSubtitle(); }));
            mSub.DropDownItems.Add(new ToolStripSeparator());
            mSub.DropDownItems.Add(Item("Subtitle lebih awal -0.5 dtk", "<", delegate { ChangeSubDelay(-500); }));
            mSub.DropDownItems.Add(Item("Subtitle lebih lambat +0.5 dtk", ">", delegate { ChangeSubDelay(500); }));
            mSub.DropDownItems.Add(Item("Reset sinkron subtitle", null, delegate { ChangeSubDelay(-subDelay); }));

            ToolStripMenuItem mList = TopMenu("Playlist");
            mList.DropDownItems.Add(Item("Tampilkan / sembunyikan", "Ctrl+L", delegate { TogglePlaylist(); }));
            mList.DropDownItems.Add(Item("Tambah file...", null, delegate { AddFilesDialog(); }));
            mList.DropDownItems.Add(Item("Tambah folder...", null, delegate { AddFolderDialog(false); }));
            mList.DropDownItems.Add(Item("Simpan playlist...", null, delegate { SavePlaylistDialog(); }));
            mList.DropDownItems.Add(Item("Muat playlist...", null, delegate { LoadPlaylistDialog(); }));
            mList.DropDownItems.Add(Item("Kosongkan", null, delegate { ClearPlaylist(); }));
            mList.DropDownItems.Add(new ToolStripSeparator());
            miAutoFolder = Item("Buka 1 file: lanjut otomatis ke episode berikutnya (judul sama)", null, delegate
            {
                autoFolder = !autoFolder;
                miAutoFolder.Checked = autoFolder;
                Osd(autoFolder ? "Lanjut otomatis ke episode berikutnya: aktif" : "Lanjut otomatis ke episode berikutnya: mati");
            });
            mList.DropDownItems.Add(miAutoFolder);

            ToolStripMenuItem mHelp = TopMenu("Bantuan");
            mHelp.DropDownItems.Add(Item("Jadikan pemutar default...", null, delegate { DefaultApp.Run(this); }));
            mHelp.DropDownItems.Add(new ToolStripSeparator());
            mHelp.DropDownItems.Add(Item("Pintasan keyboard", "F1", delegate { new TextDialog("Pintasan Keyboard", AppInfo.Shortcuts).ShowDialog(this); }));
            mHelp.DropDownItems.Add(Item("Riwayat versi (changelog)", null, delegate { new TextDialog("Riwayat Versi", AppInfo.Changelog).ShowDialog(this); }));
            mHelp.DropDownItems.Add(Item("Tentang " + AppInfo.Name, null, delegate { new AboutDialog(player != null ? player.VlcVersion : null).ShowDialog(this); }));

            menu.Items.AddRange(new ToolStripItem[] { mFile, mPlay, mVideo, mAudio, mSub, mList, mHelp });

            ToolStripLabel badge = new ToolStripLabel("v" + AppInfo.Version);
            badge.Alignment = ToolStripItemAlignment.Right;
            badge.ForeColor = Theme.Accent;
            badge.Font = Theme.UiBold;
            badge.ToolTipText = AppInfo.Name + " versi " + AppInfo.Version + " — " + AppInfo.Credit;
            menu.Items.Add(badge);
        }

        private void BuildContextMenu()
        {
            ctx = new ContextMenuStrip();
            ctx.Renderer = new DarkRenderer();
            ctx.Items.Add(Item("Putar / Jeda", "Spasi", delegate { TogglePause(); }));
            ctx.Items.Add(Item("Stop", "S", delegate { StopPlayback(); }));
            ctx.Items.Add(Item("Berikutnya", "PgDn", delegate { Next(true); }));
            ctx.Items.Add(new ToolStripSeparator());
            ctx.Items.Add(Item("Buka file...", "Ctrl+O", delegate { OpenFilesDialog(); }));
            ctx.Items.Add(Item("Buka URL...", "Ctrl+U", delegate { OpenUrlDialog(); }));
            ctx.Items.Add(new ToolStripSeparator());
            ctx.Items.Add(Item("Layar penuh", "Enter", delegate { ToggleFullscreen(); }));
            ctx.Items.Add(Item("Screenshot", "Ctrl+E", delegate { Snapshot(); }));
            ctx.Items.Add(Item("Playlist", "Ctrl+L", delegate { TogglePlaylist(); }));
            ctx.Items.Add(new ToolStripSeparator());
            ctx.Items.Add(DynamicMenu("Trek audio", FillAudioTracks));
            ctx.Items.Add(DynamicMenu("Trek subtitle", FillSubTracks));
            ctx.Items.Add(Item("Muat subtitle...", null, delegate { LoadSubtitleDialog(); }));
            ctx.Items.Add(AspectMenu());
            ctx.Items.Add(SpeedMenu());
            ctx.Items.Add(new ToolStripSeparator());
            ctx.Items.Add(Item("Selalu di atas", "Ctrl+T", delegate { ToggleTopMost(); }));
            videoHost.ContextMenuStrip = ctx;
        }

        private void FillRecent(ToolStripMenuItem parent)
        {
            parent.DropDownItems.Clear();
            if (cfg.Recent.Count == 0)
            {
                ToolStripMenuItem none = new ToolStripMenuItem("(belum ada)");
                none.Enabled = false;
                parent.DropDownItems.Add(none);
                return;
            }
            int n = 1;
            foreach (string p in cfg.Recent)
            {
                string path = p;
                string label = VlcPlayer.IsUrl(path) ? path : Path.GetFileName(path);
                if (label.Length > 70) label = label.Substring(0, 67) + "...";
                ToolStripMenuItem mi = new ToolStripMenuItem(n + ". " + label.Replace("&", "&&"));
                mi.ToolTipText = path;
                mi.Click += delegate { OpenPaths(new string[] { path }, true); };
                parent.DropDownItems.Add(mi);
                n++;
            }
            parent.DropDownItems.Add(new ToolStripSeparator());
            parent.DropDownItems.Add(Item("Hapus daftar", null, delegate { cfg.Recent.Clear(); cfg.Save(); }));
        }

        private void FillTracks(ToolStripMenuItem parent, List<TrackItem> tracks, int cur, Action<TrackItem> pick)
        {
            parent.DropDownItems.Clear();
            if (tracks.Count == 0)
            {
                ToolStripMenuItem none = new ToolStripMenuItem("(tidak ada)");
                none.Enabled = false;
                parent.DropDownItems.Add(none);
                return;
            }
            foreach (TrackItem t in tracks)
            {
                TrackItem tr = t;
                ToolStripMenuItem mi = new ToolStripMenuItem(string.IsNullOrEmpty(tr.Name) ? ("Trek " + tr.Id) : tr.Name.Replace("&", "&&"));
                mi.Checked = tr.Id == cur;
                mi.Click += delegate { pick(tr); };
                parent.DropDownItems.Add(mi);
            }
        }

        private void FillAudioTracks(ToolStripMenuItem parent)
        {
            if (player == null) { FillTracks(parent, new List<TrackItem>(), -1, null); return; }
            FillTracks(parent, player.AudioTracks(), player.AudioTrack, delegate(TrackItem t) { player.AudioTrack = t.Id; Osd("Audio: " + t.Name); });
        }

        private void FillSubTracks(ToolStripMenuItem parent)
        {
            if (player == null) { FillTracks(parent, new List<TrackItem>(), -1, null); return; }
            FillTracks(parent, player.SubTracks(), player.SubTrack, delegate(TrackItem t) { player.SubTrack = t.Id; Osd("Subtitle: " + t.Name); });
            parent.DropDownItems.Add(new ToolStripSeparator());
            parent.DropDownItems.Add(Item("Muat file subtitle...", null, delegate { LoadSubtitleDialog(); }));
        }

        private void FillEqualizer(ToolStripMenuItem parent)
        {
            parent.DropDownItems.Clear();
            ToolStripMenuItem off = new ToolStripMenuItem("Mati");
            off.Checked = eqIndex < 0;
            off.Click += delegate { SetEq(-1, "Mati"); };
            parent.DropDownItems.Add(off);
            parent.DropDownItems.Add(new ToolStripSeparator());
            if (player == null) return;
            List<string> presets = VlcPlayer.EqualizerPresets();
            for (int i = 0; i < presets.Count; i++)
            {
                int idx = i;
                string name = presets[i];
                ToolStripMenuItem mi = new ToolStripMenuItem(name);
                mi.Checked = eqIndex == i;
                mi.Click += delegate { SetEq(idx, name); };
                parent.DropDownItems.Add(mi);
            }
        }

        // =====================================================================
        // Lifecycle
        // =====================================================================
        private void LoadPrefs()
        {
            loadingPrefs = true;
            vol.Value = Math.Max(0, Math.Min(200, cfg.GetInt("Volume", 100)));
            lblVol.Text = vol.Value + "%";
            shuffle = cfg.GetBool("Shuffle", false);
            miShuffle.Checked = shuffle;
            repeatMode = Math.Max(0, Math.Min(2, cfg.GetInt("Repeat", 0)));
            audioVisual = cfg.GetBool("AudioVisual", true);
            autoFolder = cfg.GetBool("AutoFolder", true);
            miAutoFolder.Checked = autoFolder;
            miVisual.Checked = audioVisual;
            normalize = cfg.GetBool("Normalize", true);
            miNormalize.Checked = normalize;
            forceStereo = cfg.GetBool("ForceStereo", true);
            miStereo.Checked = forceStereo;
            bool showPl = cfg.GetBool("ShowPlaylist", true);
            plPanel.Visible = showPl;
            splitter.Visible = showPl;
            bPlaylist.Active = showPl;
            plPanel.Width = Math.Max(180, Math.Min(600, cfg.GetInt("PlaylistWidth", 300)));
            if (cfg.GetBool("TopMost", false)) { TopMost = true; miTopMost.Checked = true; }

            int x = cfg.GetInt("WinX", int.MinValue), y = cfg.GetInt("WinY", int.MinValue);
            int w = cfg.GetInt("WinW", 1100), h = cfg.GetInt("WinH", 680);
            if (x != int.MinValue && y != int.MinValue)
            {
                Rectangle r = new Rectangle(x, y, Math.Max(640, w), Math.Max(400, h));
                foreach (Screen s in Screen.AllScreens)
                    if (s.WorkingArea.IntersectsWith(r)) { StartPosition = FormStartPosition.Manual; Bounds = r; break; }
            }
            if (cfg.GetBool("Maximized", false)) WindowState = FormWindowState.Maximized;
            loadingPrefs = false;
        }

        private void OnShownFirst(object sender, EventArgs e)
        {
            // Mesin VLC disiapkan di thread terpisah supaya jendela langsung bisa dipakai
            // walau disk sedang sibuk (download, antivirus, dll).
            IntPtr hwnd = videoHost.Handle;
            vlcStarting = true;
            lblStatus.Text = "Menyiapkan mesin pemutar...";
            statusUntil = DateTime.MaxValue;
            timer.Start();
            bool norm = normalize, stereo = forceStereo;
            worker.Post(delegate
            {
                string err;
                VlcPlayer p = VlcPlayer.TryCreate(hwnd, norm, stereo, out err);
                try { BeginInvoke(new Action(delegate { OnVlcReady(p, err); })); }
                catch { if (p != null) p.Dispose(); }
            });
        }

        private void OnVlcReady(VlcPlayer p, string err)
        {
            vlcStarting = false;
            player = p;
            vlcError = err;
            if (player == null)
            {
                lblStatus.Text = "Mesin pemutar VLC belum terpasang — lihat README.txt";
                lblStatus.ForeColor = Theme.Danger;
                videoHost.Invalidate();
            }
            else
            {
                PushVolume();
                lblStatus.Text = idleText;
            }
            if (startArgs.Length > 0) OpenPaths(startArgs, true);
            else RestoreLastPlaylist();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel) return;
            timer.Stop();
            volTimer.Stop();
            SaveResume();
            if (fullscreen) ExitFullscreen();
            cfg.SetInt("Volume", vol.Value);
            cfg.SetBool("Shuffle", shuffle);
            cfg.SetInt("Repeat", repeatMode);
            cfg.SetBool("AudioVisual", audioVisual);
            cfg.SetBool("Normalize", normalize);
            cfg.SetBool("ForceStereo", forceStereo);
            cfg.SetBool("AutoFolder", autoFolder);
            cfg.SetBool("ShowPlaylist", plPanel.Visible);
            cfg.SetInt("PlaylistWidth", plPanel.Width);
            cfg.SetBool("TopMost", miTopMost.Checked);
            cfg.SetBool("Maximized", WindowState == FormWindowState.Maximized);
            Rectangle b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            cfg.SetInt("WinX", b.X); cfg.SetInt("WinY", b.Y); cfg.SetInt("WinW", b.Width); cfg.SetInt("WinH", b.Height);
            cfg.Save();
            SaveLastPlaylist();
            Application.RemoveMessageFilter(this);
            SetAwake(false);
            if (cursorHidden) { Cursor.Show(); cursorHidden = false; }
            if (player != null)
            {
                VlcPlayer p = player;
                player = null;
                worker.Post(delegate { p.Dispose(); });
            }
            worker.Finish(3000);
        }

        // =====================================================================
        // Timer
        // =====================================================================
        private void OnTick(object sender, EventArgs e)
        {
            if (DateTime.Now > statusUntil && lblStatus.Text != idleText && player != null)
            {
                lblStatus.Text = current >= 0 && player.IsActive ? DisplayName(current) : idleText;
                statusUntil = DateTime.MaxValue;
            }
            if (fullscreen) FullscreenTick();
            if (player == null) return;
            if (worker.Busy) return; // VLC sedang membuka / menghentikan file: jangan ganggu, jendela tetap responsif

            PlayState st = player.State;
            if (st == PlayState.Playing && !startedApplied)
            {
                startedApplied = true;
                ApplyAfterStart();
            }
            if (volReapplyAt != DateTime.MinValue && DateTime.Now >= volReapplyAt)
            {
                // Sekali saja, ~1,5 dtk setelah file mulai: output audio VLC kadang baru siap
                // sesudah status Playing dan memakai volume bawaannya sendiri.
                volReapplyAt = DateTime.MinValue;
                PushVolume();
            }

            long len = player.Length;
            long t = player.Time;
            if (!seek.Dragging) seek.Value = len > 0 ? (double)t / len : 0;
            if (!seek.Dragging) lblTime.Text = Fmt.Time(t) + " / " + Fmt.Time(len);

            if (abA >= 0 && abB > abA && t >= abB && st == PlayState.Playing) player.Time = abA;

            bPlay.Kind = st == PlayState.Playing || st == PlayState.Opening || st == PlayState.Buffering ? IconKind.Pause : IconKind.Play;

            if (st == PlayState.Ended && !endHandled)
            {
                endHandled = true;
                OnEnded();
                return;
            }
            if (st == PlayState.Error && !endHandled)
            {
                endHandled = true;
                Osd("Gagal memutar: " + DisplayName(current));
                if (playlist.Count > 1) { int n = NextIndex(false); if (n >= 0 && n != current) PlayIndex(n); }
                return;
            }

            if (st != lastState)
            {
                lastState = st;
                videoHost.Invalidate();
                UpdateTitle();
            }
            SetAwake(st == PlayState.Playing && player.HasVideo);
        }

        private void ApplyAfterStart()
        {
            PushVolume();
            volReapplyAt = DateTime.Now.AddMilliseconds(1500);
            if (Math.Abs(rate - 1f) > 0.001f) player.SetRate(rate);
            ApplyAspect();
            if (cropIndex > 0) player.SetCrop(CropValues[cropIndex]);
            if (zoomIndex > 0) player.SetScale(ZoomValues[zoomIndex]);
            if (deintIndex > 0) player.SetDeinterlace(DeintValues[deintIndex]);
            if (channelIndex > 0) player.SetChannel(ChannelValues[channelIndex]);
            if (AdjustDialog.Enabled) PushAdjust();
            if (pauseAfterStart) { pauseAfterStart = false; player.Pause(true); }
            if (pendingResume > 0)
            {
                long len = player.Length;
                if (player.Seekable && (len == 0 || pendingResume < len - 5000))
                {
                    player.Time = pendingResume;
                    Osd("Melanjutkan dari " + Fmt.Time(pendingResume) + "  (Home = dari awal)");
                }
                pendingResume = 0;
            }
            else Osd(DisplayName(current));
            videoHost.Invalidate();
        }

        private void OnEnded()
        {
            if (current >= 0 && current < playlist.Count) cfg.SetResume(playlist[current], 0);
            if (repeatMode == 1 && current >= 0) { PlayIndex(current); return; }
            int n = NextIndex(false);
            if (n >= 0) PlayIndex(n);
            else
            {
                seek.Value = 0;
                bPlay.Kind = IconKind.Play;
                SetAwake(false);
                videoHost.Invalidate();
                UpdateTitle();
                Status("Playlist selesai");
            }
        }

        private void SetAwake(bool on)
        {
            if (on == awake) return;
            awake = on;
            try { Win32.SetThreadExecutionState(on ? (Win32.ES_CONTINUOUS | Win32.ES_SYSTEM_REQUIRED | Win32.ES_DISPLAY_REQUIRED) : Win32.ES_CONTINUOUS); } catch { }
        }

        // =====================================================================
        // Playback
        // =====================================================================
        private bool EnsurePlayer()
        {
            if (player != null) return true;
            if (vlcStarting) { Status("Mesin pemutar sedang disiapkan, tunggu sebentar..."); return false; }
            MessageBox.Show(this, (vlcError ?? "Mesin VLC belum siap.") + "\r\n\r\nLihat README.txt bagian \"Mesin pemutar VLC\".", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void PlayIndex(int i)
        {
            if (!EnsurePlayer()) return;
            if (i < 0 || i >= playlist.Count) return;
            SaveResume();
            current = i;
            string src = playlist[i];
            bool url = VlcPlayer.IsUrl(src);
            if (!url && !File.Exists(src))
            {
                Status("File tidak ditemukan: " + src);
                plList.Invalidate();
                return;
            }
            List<string> opts = new List<string>();
            string ext = url ? "" : Path.GetExtension(src);
            if (audioVisual && AudioExt.Contains(ext))
            {
                opts.Add(":audio-visual=visual");
                opts.Add(":effect-list=spectrum");
            }
            endHandled = false;
            startedApplied = false;
            subDelay = 0;
            audioDelay = 0;
            ClearAB(false);
            long ms;
            pendingResume = (!url && cfg.Resume.TryGetValue(src, out ms)) ? ms : 0;
            VlcPlayer vp = player;
            string name = DisplayName(i);
            worker.Post(delegate
            {
                bool ok = vp.Play(src, opts);
                if (!ok) { try { BeginInvoke(new Action(delegate { Status("Gagal membuka: " + name); })); } catch { } }
            });
            cfg.AddRecent(src);
            plList.Invalidate();
            if (i < plList.Items.Count) { plList.ClearSelected(); plList.SelectedIndex = i; }
            UpdateTitle();
            videoHost.Invalidate();
        }

        private void SaveResume()
        {
            if (player == null || worker.Busy || current < 0 || current >= playlist.Count) return;
            string src = playlist[current];
            if (VlcPlayer.IsUrl(src) || !player.IsActive) return;
            long len = player.Length, t = player.Time;
            if (len > 60000 && t > 10000 && t < len - 15000) cfg.SetResume(src, t);
            else cfg.SetResume(src, 0);
        }

        private void TogglePause()
        {
            if (!EnsurePlayer()) return;
            PlayState st = player.State;
            if (st == PlayState.Playing) { player.Pause(true); Osd("Jeda"); }
            else if (st == PlayState.Paused) { player.Pause(false); Osd("Putar"); }
            else if (current >= 0 && current < playlist.Count) PlayIndex(current);
            else if (playlist.Count > 0) PlayIndex(0);
            else OpenFilesDialog();
        }

        private void StopPlayback()
        {
            if (player == null) return;
            SaveResume();
            VlcPlayer vp = player;
            worker.Post(delegate { vp.Stop(); });
            seek.Value = 0;
            lblTime.Text = "00:00 / 00:00";
            bPlay.Kind = IconKind.Play;
            SetAwake(false);
            videoHost.Invalidate();
            UpdateTitle();
            Status("Stop");
        }

        private int NextIndex(bool manual)
        {
            if (playlist.Count == 0) return -1;
            if (shuffle && playlist.Count > 1)
            {
                int n;
                do { n = rnd.Next(playlist.Count); } while (n == current);
                return n;
            }
            if (current + 1 < playlist.Count) return current + 1;
            if (repeatMode == 2) return 0;
            return -1;
        }

        private void Next(bool manual)
        {
            int n = NextIndex(manual);
            if (n >= 0) PlayIndex(n);
            else Status("Sudah di akhir playlist");
        }

        private void Prev()
        {
            if (playlist.Count == 0) return;
            if (player != null && player.IsActive && player.Time > 5000) { player.Time = 0; Osd("Dari awal"); return; }
            int p = current - 1;
            if (p < 0) p = repeatMode == 2 ? playlist.Count - 1 : 0;
            PlayIndex(p);
        }

        private void SeekBy(long delta)
        {
            if (player == null || !player.IsActive || !player.Seekable) return;
            long len = player.Length;
            long t = player.Time + delta;
            if (t < 0) t = 0;
            if (len > 0 && t > len - 500) t = len - 500;
            player.Time = t;
            Osd((delta >= 0 ? ">> " : "<< ") + Fmt.Time(t) + " / " + Fmt.Time(len));
        }

        private void JumpDialog()
        {
            if (player == null || !player.IsActive) return;
            using (InputDialog d = new InputDialog("Lompat ke Waktu", "Masukkan waktu (jam:menit:detik, menit:detik, atau detik):", Fmt.Time(player.Time)))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                long ms = Fmt.ParseTime(d.Value);
                if (ms < 0) { Status("Format waktu tidak valid"); return; }
                player.Time = ms;
                Osd("Lompat ke " + Fmt.Time(ms));
            }
        }

        private void NextFrame()
        {
            if (player == null || !player.IsActive) return;
            player.NextFrame();
            Osd("Frame berikutnya");
        }

        private void SetRate(float r)
        {
            r = (float)Math.Round(Math.Max(0.25f, Math.Min(4f, r)), 2);
            rate = r;
            if (player != null) player.SetRate(r);
            Osd("Kecepatan " + r.ToString("0.##", CultureInfo.InvariantCulture) + "x");
        }

        private void SetA()
        {
            if (player == null || !player.IsActive) return;
            abA = player.Time;
            if (abB >= 0 && abB <= abA) abB = -1;
            UpdateAbMarks();
            Osd("Titik A: " + Fmt.Time(abA));
        }

        private void SetB()
        {
            if (player == null || !player.IsActive) return;
            long t = player.Time;
            if (abA < 0 || t <= abA) { Osd("Set titik A dulu (tombol [ )"); return; }
            abB = t;
            UpdateAbMarks();
            Osd("Ulang A-B: " + Fmt.Time(abA) + " - " + Fmt.Time(abB));
        }

        private void ClearAB() { ClearAB(true); }
        private void ClearAB(bool notify)
        {
            abA = -1; abB = -1;
            UpdateAbMarks();
            if (notify) Osd("Ulang A-B dihapus");
        }

        private void UpdateAbMarks()
        {
            long len = player != null ? player.Length : 0;
            seek.MarkA = abA >= 0 && len > 0 ? (double)abA / len : -1;
            seek.MarkB = abB >= 0 && len > 0 ? (double)abB / len : -1;
            seek.Invalidate();
        }

        // ---------- audio ----------
        private void ChangeVolume(int d) { vol.Value = vol.Value + d; }

        private void ApplyVolume(bool notify)
        {
            lblVol.Text = vol.Value + "%";
            if (muted && vol.Value > 0 && !loadingPrefs) muted = false;
            // Dikirim ke VLC LANGSUNG saat slider digeser, paling sering tiap 40 ms.
            // v1.0.10-1.0.13 hanya memakai Timer: selama mouse menggeser slider, Windows terus
            // mengirim pesan gerak mouse + gambar ulang, dan pesan timer (prioritas terendah)
            // baru diproses setelah mouse dilepas - akibatnya suara baru berubah saat dilepas.
            // Timer kini hanya untuk nilai terakhir bila geseran berhenti di tengah jeda 40 ms.
            if (player != null)
            {
                int now = Environment.TickCount;
                if (unchecked(now - lastVolPush) >= 40 || unchecked(now - lastVolPush) < 0) PushVolume();
                else if (!volTimer.Enabled) volTimer.Start();
            }
            bVol.Kind = muted || vol.Value == 0 ? IconKind.Mute : IconKind.Volume;
            if (notify) Osd("Volume " + vol.Value + "%" + (vol.Value > 100 ? " (penguat)" : ""));
        }

        /// <summary>Satu-satunya jalur yang mengirim volume + bisu ke VLC.</summary>
        private void PushVolume()
        {
            volTimer.Stop();
            lastVolPush = Environment.TickCount;
            if (player == null) return;
            player.SetVolume(vol.Value);
            player.SetMute(muted);
        }

        private void ToggleNormalize()
        {
            if (vlcStarting) { Status("Mesin pemutar sedang disiapkan, tunggu sebentar..."); return; }
            normalize = !normalize;
            miNormalize.Checked = normalize;
            cfg.SetBool("Normalize", normalize);
            cfg.Save();
            RestartEngine(normalize ? "Normalisasi volume: AKTIF" : "Normalisasi volume: MATI");
        }

        private void ToggleForceStereo()
        {
            if (vlcStarting) { Status("Mesin pemutar sedang disiapkan, tunggu sebentar..."); return; }
            forceStereo = !forceStereo;
            miStereo.Checked = forceStereo;
            cfg.SetBool("ForceStereo", forceStereo);
            cfg.Save();
            RestartEngine(forceStereo ? "Paksa stereo: AKTIF" : "Paksa stereo: MATI (ikut pengaturan speaker Windows)");
        }

        /// <summary>Filter audio libVLC hanya bisa dipasang saat mesin dibuat, jadi mesin dibuat ulang
        /// lalu file yang sedang diputar dilanjutkan dari posisi yang sama.</summary>
        private void RestartEngine(string message)
        {
            if (player == null) { Status(message + " (berlaku saat mesin pemutar siap)"); return; }
            VlcPlayer old = player;
            bool wasActive = !worker.Busy && old.IsActive && current >= 0 && current < playlist.Count;
            bool wasPaused = wasActive && old.State == PlayState.Paused;
            long t = wasActive ? old.Time : 0;
            int idx = current;
            player = null;
            vlcStarting = true;
            lblStatus.Text = "Menerapkan pengaturan audio...";
            statusUntil = DateTime.MaxValue;
            IntPtr hwnd = videoHost.Handle;
            bool norm = normalize, stereo = forceStereo;
            worker.Post(delegate
            {
                old.Dispose();
                string err;
                VlcPlayer p = VlcPlayer.TryCreate(hwnd, norm, stereo, out err);
                try { BeginInvoke(new Action(delegate { OnEngineRestarted(p, err, wasActive, idx, t, wasPaused, message); })); }
                catch { if (p != null) p.Dispose(); }
            });
        }

        private void OnEngineRestarted(VlcPlayer p, string err, bool resume, int idx, long t, bool paused, string message)
        {
            vlcStarting = false;
            player = p;
            vlcError = err;
            if (player == null)
            {
                lblStatus.Text = "Mesin pemutar VLC gagal dimuat ulang — lihat README.txt";
                lblStatus.ForeColor = Theme.Danger;
                videoHost.Invalidate();
                return;
            }
            PushVolume();
            if (eqIndex >= 0) player.SetEqualizer(eqIndex);
            Status(message);
            if (resume && idx >= 0 && idx < playlist.Count)
            {
                PlayIndex(idx);
                pendingResume = t > 0 ? t : 0;
                pauseAfterStart = paused;
            }
            else videoHost.Invalidate();
        }

        private void ToggleMute()
        {
            muted = !muted;
            PushVolume();
            bVol.Kind = muted ? IconKind.Mute : IconKind.Volume;
            Osd(muted ? "Bisu" : "Suara aktif  " + vol.Value + "%");
        }

        private void ChangeAudioDelay(long d)
        {
            if (player == null) return;
            audioDelay += d;
            player.SetAudioDelayMs(audioDelay);
            Osd("Sinkron audio: " + Sec(audioDelay));
        }

        private void ChangeSubDelay(long d)
        {
            if (player == null) return;
            subDelay += d;
            player.SetSubDelayMs(subDelay);
            Osd("Sinkron subtitle: " + Sec(subDelay));
        }

        private static string Sec(long ms)
        {
            return (ms / 1000.0).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + " dtk";
        }

        private void SetEq(int idx, string name)
        {
            eqIndex = idx;
            if (player != null) player.SetEqualizer(idx);
            Osd("Equalizer: " + name);
        }

        private void CycleSubtitle()
        {
            if (player == null || !player.IsActive) return;
            List<TrackItem> tracks = player.SubTracks();
            if (tracks.Count == 0) { Osd("Tidak ada subtitle"); return; }
            int cur = player.SubTrack;
            int pos = 0;
            for (int i = 0; i < tracks.Count; i++) if (tracks[i].Id == cur) pos = i;
            TrackItem next = tracks[(pos + 1) % tracks.Count];
            player.SubTrack = next.Id;
            Osd("Subtitle: " + next.Name);
        }

        private void LoadSubtitleDialog()
        {
            if (player == null || !player.IsActive) { Status("Putar video dulu, lalu muat subtitle"); return; }
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Muat Subtitle";
                d.Filter = "Subtitle|*.srt;*.ass;*.ssa;*.sub;*.idx;*.vtt;*.smi;*.sami;*.txt;*.usf|Semua file|*.*";
                SetDialogDir(d);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                LoadSubtitle(d.FileName);
            }
        }

        private void LoadSubtitle(string path)
        {
            if (player == null) return;
            Osd(player.AddSlave(0, path) ? "Subtitle dimuat: " + Path.GetFileName(path) : "Gagal memuat subtitle");
        }

        private void LoadExternalAudio()
        {
            if (player == null || !player.IsActive) { Status("Putar video dulu"); return; }
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Muat Audio Eksternal";
                d.Filter = "Audio|" + Pattern(AudioExt) + "|Semua file|*.*";
                SetDialogDir(d);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                Osd(player.AddSlave(1, d.FileName) ? "Audio dimuat: " + Path.GetFileName(d.FileName) : "Gagal memuat audio");
            }
        }

        // ---------- video ----------
        private void ApplyAspect()
        {
            if (player == null) return;
            string v = AspectValues[aspectIndex];
            if (v == "FILL")
            {
                Size s = videoHost.ClientSize;
                v = s.Width > 0 && s.Height > 0 ? s.Width + ":" + s.Height : null;
            }
            player.SetAspect(v);
        }

        private void CycleAspect()
        {
            aspectIndex = (aspectIndex + 1) % AspectNames.Length;
            ApplyAspect();
            Osd("Rasio aspek: " + AspectNames[aspectIndex]);
        }

        private void ShowAdjust()
        {
            AdjustDialog d = new AdjustDialog(delegate(bool en, float c, float b, float h, float s, float g)
            {
                if (player != null) player.SetAdjust(en, c, b, h, s, g);
            });
            d.Show(this);
        }

        private void PushAdjust()
        {
            if (player == null) return;
            player.SetAdjust(AdjustDialog.Enabled, AdjustDialog.Contrast / 100f, AdjustDialog.Brightness / 100f,
                AdjustDialog.Hue, AdjustDialog.Saturation / 100f, AdjustDialog.Gamma / 100f);
        }

        private void Snapshot()
        {
            if (player == null || !player.IsActive || !player.HasVideo) { Status("Tidak ada video untuk di-screenshot"); return; }
            try
            {
                string dir = SnapshotDir();
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "MediaPro_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture) + ".png");
                Osd(player.Snapshot(file) ? "Screenshot disimpan: " + Path.GetFileName(file) : "Screenshot gagal");
            }
            catch (Exception ex) { Status("Screenshot gagal: " + ex.Message); }
        }

        private static string SnapshotDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "MediaPro");
        }

        private void OpenSnapshotFolder()
        {
            try
            {
                string dir = SnapshotDir();
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex) { Status(ex.Message); }
        }

        // ---------- window ----------
        private void ToggleTopMost()
        {
            miTopMost.Checked = !miTopMost.Checked;
            if (!fullscreen) TopMost = miTopMost.Checked;
            Osd(miTopMost.Checked ? "Selalu di atas: aktif" : "Selalu di atas: mati");
        }

        private void TogglePlaylist()
        {
            if (fullscreen) return;
            bool show = !plPanel.Visible;
            plPanel.Visible = show;
            splitter.Visible = show;
            bPlaylist.Active = show;
            bPlaylist.Invalidate();
        }

        private void ToggleFullscreen()
        {
            if (fullscreen) ExitFullscreen(); else EnterFullscreen();
        }

        private void EnterFullscreen()
        {
            if (fullscreen) return;
            prevState = WindowState;
            prevBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            plWasVisible = plPanel.Visible;
            SuspendLayout();
            menu.Visible = false;
            plPanel.Visible = false;
            splitter.Visible = false;
            bar.Visible = false;
            bar.Dock = DockStyle.None;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Normal;
            Bounds = Screen.FromControl(this).Bounds;
            TopMost = true;
            ResumeLayout(true);
            fullscreen = true;
            bFull.Active = true;
            lastMove = DateTime.Now;
            lastCursor = Cursor.Position;
            Osd("Layar penuh — Esc untuk keluar");
        }

        private void ExitFullscreen()
        {
            if (!fullscreen) return;
            fullscreen = false;
            if (cursorHidden) { Cursor.Show(); cursorHidden = false; }
            SuspendLayout();
            FormBorderStyle = FormBorderStyle.Sizable;
            TopMost = miTopMost.Checked;
            bar.Dock = DockStyle.Bottom;
            bar.SendToBack();
            bar.Visible = true;
            menu.Visible = true;
            menu.SendToBack();
            plPanel.Visible = plWasVisible;
            splitter.Visible = plWasVisible;
            if (prevState == FormWindowState.Maximized) WindowState = FormWindowState.Maximized;
            else { WindowState = FormWindowState.Normal; Bounds = prevBounds; }
            ResumeLayout(true);
            bFull.Active = false;
            bFull.Invalidate();
        }

        private void FullscreenTick()
        {
            Point screenPt = Cursor.Position;
            if (screenPt != lastCursor) { lastCursor = screenPt; lastMove = DateTime.Now; }
            Point p = PointToClient(screenPt);
            bool inside = ClientRectangle.Contains(p);
            bool near = inside && p.Y > ClientSize.Height - bar.Height - 40;
            bool idle = player == null || !player.IsActive;
            if (near || idle || seek.Dragging || ctx.Visible)
            {
                if (!bar.Visible)
                {
                    bar.SetBounds(0, ClientSize.Height - bar.Height, ClientSize.Width, bar.Height);
                    bar.Visible = true;
                    bar.BringToFront();
                }
            }
            else if (bar.Visible && (DateTime.Now - lastMove).TotalMilliseconds > 1500)
            {
                bar.Visible = false;
            }

            bool hide = inside && !near && !idle && !ctx.Visible && (DateTime.Now - lastMove).TotalMilliseconds > 2500;
            if (hide && !cursorHidden) { Cursor.Hide(); cursorHidden = true; }
            else if (!hide && cursorHidden) { Cursor.Show(); cursorHidden = false; }
        }

        private void UpdateTitle()
        {
            string baseTitle = AppInfo.Name + " v" + AppInfo.Version;
            if (player != null && current >= 0 && current < playlist.Count && player.IsActive)
                Text = DisplayName(current) + " - " + baseTitle;
            else Text = baseTitle;
        }

        private void Status(string msg)
        {
            lblStatus.Text = msg;
            statusUntil = DateTime.Now.AddSeconds(3);
        }

        private void Osd(string msg)
        {
            Status(msg);
            if (player != null && player.IsActive) player.Osd(msg);
        }

        // =====================================================================
        // Files & playlist
        // =====================================================================
        private string DisplayName(int i)
        {
            if (i < 0 || i >= playlist.Count) return "";
            string s = playlist[i];
            if (VlcPlayer.IsUrl(s)) return s;
            try { return Path.GetFileName(s); } catch { return s; }
        }

        private static string Pattern(HashSet<string> set)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string e in set) { if (sb.Length > 0) sb.Append(';'); sb.Append('*').Append(e); }
            return sb.ToString();
        }

        private string MediaFilter()
        {
            HashSet<string> all = new HashSet<string>(VideoExt, StringComparer.OrdinalIgnoreCase);
            all.UnionWith(AudioExt);
            all.UnionWith(ListExt);
            return "Semua media|" + Pattern(all) + "|Video|" + Pattern(VideoExt) + "|Audio|" + Pattern(AudioExt) + "|Playlist|" + Pattern(ListExt) + "|Semua file|*.*";
        }

        private void SetDialogDir(FileDialog d)
        {
            string last = cfg.Get("LastDir", "");
            if (last.Length > 0 && Directory.Exists(last)) d.InitialDirectory = last;
        }

        private void RememberDir(string file)
        {
            try { string dir = Path.GetDirectoryName(file); if (!string.IsNullOrEmpty(dir)) cfg.Set("LastDir", dir); } catch { }
        }

        private void OpenFilesDialog()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Buka File Media";
                d.Multiselect = true;
                d.Filter = MediaFilter();
                SetDialogDir(d);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                RememberDir(d.FileName);
                OpenPaths(d.FileNames, true);
            }
        }

        private void AddFilesDialog()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Tambah ke Playlist";
                d.Multiselect = true;
                d.Filter = MediaFilter();
                SetDialogDir(d);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                RememberDir(d.FileName);
                OpenPaths(d.FileNames, false);
            }
        }

        private void AddFolderDialog(bool replace)
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "Pilih folder berisi video / musik (subfolder ikut dibaca)";
                string last = cfg.Get("LastDir", "");
                if (last.Length > 0 && Directory.Exists(last)) d.SelectedPath = last;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                cfg.Set("LastDir", d.SelectedPath);
                OpenPaths(new string[] { d.SelectedPath }, replace);
            }
        }

        private void OpenUrlDialog()
        {
            using (InputDialog d = new InputDialog("Buka URL / Stream", "Alamat (http, https, rtsp, rtmp, mms, udp, ftp):", ""))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string u = d.Value;
                if (!VlcPlayer.IsUrl(u) || u.Length > 4000 || u.IndexOfAny(new char[] { '\r', '\n', '\t' }) >= 0)
                {
                    MessageBox.Show(this, "Alamat tidak valid. Contoh: https://contoh.com/video.mp4", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                OpenPaths(new string[] { u }, true);
            }
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void DropFiles(DragEventArgs e, bool replace)
        {
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;
            // Subtitle yang dijatuhkan saat video diputar langsung dimuat.
            if (files.Length == 1 && File.Exists(files[0]) && SubExt.Contains(Path.GetExtension(files[0])) && player != null && player.IsActive)
            {
                LoadSubtitle(files[0]);
                return;
            }
            Activate();
            OpenPaths(files, replace);
        }

        /// <summary>Tambahkan file/folder/playlist/URL. replace = ganti playlist lalu langsung putar.</summary>
        private void OpenPaths(string[] paths, bool replace)
        {
            List<string> items = new List<string>();
            string singleFile = null;
            foreach (string raw in paths)
            {
                if (string.IsNullOrEmpty(raw)) continue;
                string p = raw.Trim().Trim('"');
                if (VlcPlayer.IsUrl(p)) { items.Add(p); continue; }
                try
                {
                    if (Directory.Exists(p)) { CollectFolder(p, items, 0); continue; }
                    if (!File.Exists(p)) continue;
                    string ext = Path.GetExtension(p);
                    if (ListExt.Contains(ext)) items.AddRange(ReadPlaylistFile(p));
                    else if (!SubExt.Contains(ext))
                    {
                        items.Add(Path.GetFullPath(p));
                        if (paths.Length == 1) singleFile = Path.GetFullPath(p);
                    }
                }
                catch { }
            }
            if (items.Count == 0) { Status("Tidak ada file media yang bisa diputar"); return; }

            int first;
            string autoMsg = null;
            if (replace)
            {
                SaveResume();
                playlist.Clear();
                current = -1;
                first = 0;
                // Buka 1 file: masukkan juga file lain di folder yang sama (urut nama alami),
                // supaya otomatis lanjut ke episode / lagu berikutnya seperti GOM/KMPlayer.
                if (autoFolder && singleFile != null)
                {
                    List<string> sib = FolderSiblings(singleFile);
                    int idx = sib.FindIndex(delegate(string x) { return string.Equals(x, singleFile, StringComparison.OrdinalIgnoreCase); });
                    if (sib.Count > 1 && idx >= 0)
                    {
                        items = sib;
                        first = idx;
                        autoMsg = "Lanjut otomatis: " + (sib.Count - idx - 1) + " episode/file berikutnya dari judul yang sama";
                    }
                }
            }
            else first = playlist.Count;
            playlist.AddRange(items);
            RefreshList();
            if (replace || player == null || !player.IsActive) PlayIndex(first);
            else Status(items.Count + " item ditambahkan ke playlist");
            if (autoMsg != null) Status(autoMsg);
        }

        private static readonly Regex RxBrackets = new Regex(@"\[[^\]]*\]|\{[^}]*\}|\([^)]*\)", RegexOptions.Compiled);
        private static readonly Regex RxQuality = new Regex(@"(?i)\b(\d{3,4}p|4k|8k|uhd|fhd|hd|[xh]\s?26[45]|hevc|avc|10bit|8bit|hdr10?|aac\d?|ac3|e?ac3|dts|ddp?\d?|web\s?dl|webrip|bluray|brrip|bdrip|hdtv|dvdrip|hdrip|\d\s\d(?=\s|$))\b", RegexOptions.Compiled);
        private static readonly Regex RxMarker = new Regex(@"(?i)(s\d{1,2}\s*e\d{1,4}|\b(ep|eps|episode|episodio|part|bagian|chapter|ch|vol|e)\s*\d{1,4}\b|\b\d{1,2}x\d{1,3}\b)", RegexOptions.Compiled);
        private static readonly Regex RxNumber = new Regex(@"\d+", RegexOptions.Compiled);
        private static readonly Regex RxSep = new Regex(@"[\s\-\u2013\u2014:#,]+", RegexOptions.Compiled);

        /// <summary>
        /// Kunci serial dari nama file: teks sebelum nomor episode, tanpa tag [grup]/(1080p)/x264, huruf kecil.
        /// "Naruto Episode 02.mp4" -> "naruto", "Breaking.Bad.S01E02.720p.mkv" -> "breaking bad".
        /// null = tidak ada nomor episode (mis. film tunggal "Inception 2010.mkv").
        /// </summary>
        internal static string SeriesKey(string fileName)
        {
            string n = Path.GetFileNameWithoutExtension(fileName).Replace('_', ' ').Replace('.', ' ');
            n = RxBrackets.Replace(n, " ");
            n = RxQuality.Replace(n, " ");
            int cut = -1;
            Match mk = RxMarker.Match(n);
            if (mk.Success) cut = mk.Index;
            else
            {
                foreach (Match x in RxNumber.Matches(n))
                {
                    string v = x.Value;
                    if (v.Length > 4) continue;
                    int year;
                    if (v.Length == 4 && int.TryParse(v, out year) && year >= 1900 && year <= 2099) continue;
                    cut = x.Index;
                    break;
                }
            }
            if (cut < 0) return null;
            return RxSep.Replace(n.Substring(0, cut), " ").Trim().ToLowerInvariant();
        }

        /// <summary>
        /// File satu serial di folder yang sama (video dengan video, audio dengan audio), urut nama alami.
        /// Hanya file dengan judul serial yang sama (Episode 1, 2, 3...) - file lain di folder tidak ikut.
        /// </summary>
        private static List<string> FolderSiblings(string file)
        {
            List<string> list = new List<string>();
            try
            {
                string dir = Path.GetDirectoryName(file);
                string ext = Path.GetExtension(file);
                bool isVideo = VideoExt.Contains(ext), isAudio = AudioExt.Contains(ext);
                if (string.IsNullOrEmpty(dir) || (!isVideo && !isAudio)) return list;
                string key = SeriesKey(file);
                if (key == null) return list; // film tunggal: tidak menarik file lain
                foreach (string f in Directory.GetFiles(dir))
                {
                    string e = Path.GetExtension(f);
                    if (!((isVideo && VideoExt.Contains(e)) || (isAudio && AudioExt.Contains(e)))) continue;
                    try { if ((File.GetAttributes(f) & FileAttributes.Hidden) != 0) continue; } catch { continue; }
                    if (SeriesKey(f) != key) continue;
                    list.Add(Path.GetFullPath(f));
                    if (list.Count > 5000) { list.Clear(); return list; }
                }
                list.Sort(delegate(string a, string b) { return Win32.StrCmpLogicalW(Path.GetFileName(a), Path.GetFileName(b)); });
            }
            catch { list.Clear(); }
            return list;
        }

        private void CollectFolder(string dir, List<string> into, int depth)
        {
            if (depth > 8 || into.Count > 10000) return;
            try
            {
                List<string> files = new List<string>();
                foreach (string f in Directory.GetFiles(dir))
                {
                    string ext = Path.GetExtension(f);
                    if (VideoExt.Contains(ext) || AudioExt.Contains(ext)) files.Add(f);
                }
                files.Sort(delegate(string a, string b) { return Win32.StrCmpLogicalW(a, b); });
                into.AddRange(files);
                List<string> subs = new List<string>(Directory.GetDirectories(dir));
                subs.Sort(delegate(string a, string b) { return Win32.StrCmpLogicalW(a, b); });
                foreach (string s in subs)
                {
                    try { if ((File.GetAttributes(s) & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue; } catch { continue; }
                    CollectFolder(s, into, depth + 1);
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        private List<string> ReadPlaylistFile(string path)
        {
            List<string> result = new List<string>();
            string baseDir = Path.GetDirectoryName(Path.GetFullPath(path));
            string[] lines;
            try
            {
                FileInfo fi = new FileInfo(path);
                if (fi.Length > 20 * 1024 * 1024) return result; // batas aman 20 MB
                Encoding enc = Path.GetExtension(path).Equals(".m3u", StringComparison.OrdinalIgnoreCase) ? Encoding.Default : Encoding.UTF8;
                lines = File.ReadAllLines(path, enc);
            }
            catch { return result; }

            bool pls = Path.GetExtension(path).Equals(".pls", StringComparison.OrdinalIgnoreCase);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                if (pls)
                {
                    if (!line.StartsWith("File", StringComparison.OrdinalIgnoreCase)) continue;
                    int eq = line.IndexOf('=');
                    if (eq < 0) continue;
                    line = line.Substring(eq + 1).Trim();
                }
                if (VlcPlayer.IsUrl(line)) { result.Add(line); continue; }
                try
                {
                    string local = line;
                    if (line.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) local = new Uri(line).LocalPath;
                    if (!Path.IsPathRooted(local)) local = Path.Combine(baseDir, local);
                    local = Path.GetFullPath(local);
                    string ext = Path.GetExtension(local);
                    if (File.Exists(local) && !ListExt.Contains(ext)) result.Add(local);
                }
                catch { }
                if (result.Count > 10000) break;
            }
            return result;
        }

        private void WritePlaylistFile(string path)
        {
            List<string> lines = new List<string>();
            lines.Add("#EXTM3U");
            foreach (string s in playlist)
            {
                lines.Add("#EXTINF:-1," + (VlcPlayer.IsUrl(s) ? s : Path.GetFileNameWithoutExtension(s)));
                lines.Add(s);
            }
            File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
        }

        private void SavePlaylistDialog()
        {
            if (playlist.Count == 0) { Status("Playlist kosong"); return; }
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Title = "Simpan Playlist";
                d.Filter = "Playlist M3U8|*.m3u8";
                d.FileName = "Playlist.m3u8";
                SetDialogDir(d);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try { WritePlaylistFile(d.FileName); Status("Playlist disimpan"); }
                catch (Exception ex) { MessageBox.Show(this, "Gagal menyimpan: " + ex.Message, AppInfo.Name); }
            }
        }

        private void LoadPlaylistDialog()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Muat Playlist";
                d.Filter = "Playlist|*.m3u;*.m3u8;*.pls";
                SetDialogDir(d);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                OpenPaths(new string[] { d.FileName }, true);
            }
        }

        private static string LastPlaylistPath() { return Path.Combine(AppSettings.Dir, "last-playlist.m3u8"); }

        private void SaveLastPlaylist()
        {
            try
            {
                Directory.CreateDirectory(AppSettings.Dir);
                WritePlaylistFile(LastPlaylistPath());
                cfg.SetInt("LastIndex", current);
                cfg.Save();
            }
            catch { }
        }

        private void RestoreLastPlaylist()
        {
            try
            {
                string p = LastPlaylistPath();
                if (!File.Exists(p)) return;
                List<string> items = ReadPlaylistFile(p);
                if (items.Count == 0) return;
                playlist.AddRange(items);
                int li = cfg.GetInt("LastIndex", -1);
                current = li >= 0 && li < playlist.Count ? li : -1;
                RefreshList();
                Status("Playlist terakhir dipulihkan (" + items.Count + " item). Tekan Spasi untuk memutar.");
            }
            catch { }
        }

        private void RefreshList()
        {
            plList.BeginUpdate();
            plList.Items.Clear();
            for (int i = 0; i < playlist.Count; i++) plList.Items.Add(i);
            plList.EndUpdate();
            plHeader.Text = "  PLAYLIST  (" + playlist.Count + ")";
        }

        private void RemoveSelected()
        {
            if (plList.SelectedIndices.Count == 0) return;
            List<int> idx = new List<int>();
            foreach (int i in plList.SelectedIndices) idx.Add(i);
            idx.Sort();
            for (int k = idx.Count - 1; k >= 0; k--)
            {
                int i = idx[k];
                playlist.RemoveAt(i);
                if (i == current) current = -1;
                else if (i < current) current--;
            }
            RefreshList();
        }

        private void ClearPlaylist()
        {
            if (playlist.Count == 0) return;
            if (MessageBox.Show(this, "Kosongkan playlist?", AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            StopPlayback();
            playlist.Clear();
            current = -1;
            RefreshList();
        }

        private void MoveSelected(int dir)
        {
            if (plList.SelectedIndices.Count != 1) { Status("Pilih satu item untuk dipindah"); return; }
            int i = plList.SelectedIndex;
            int j = i + dir;
            if (j < 0 || j >= playlist.Count) return;
            string tmp = playlist[i];
            playlist[i] = playlist[j];
            playlist[j] = tmp;
            if (current == i) current = j;
            else if (current == j) current = i;
            plList.ClearSelected();
            plList.SelectedIndex = j;
            plList.Invalidate();
        }

        // =====================================================================
        // Painting
        // =====================================================================
        public static void DrawBadge(Graphics g, string text, float x, float y)
        {
            SizeF sz = g.MeasureString(text, Theme.UiBold);
            RectangleF r = new RectangleF(x, y, sz.Width + 12, sz.Height + 4);
            using (GraphicsPath p = Theme.Round(r, r.Height / 2))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(60, 255, 170, 0)))
            using (Pen pen = new Pen(Theme.Accent))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }
            using (SolidBrush t = new SolidBrush(Theme.Accent)) g.DrawString(text, Theme.UiBold, t, x + 6, y + 2);
        }

        private void PaintVideoHost(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle rc = videoHost.ClientRectangle;
            if (rc.Width < 10 || rc.Height < 10) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (LinearGradientBrush bg = new LinearGradientBrush(rc, Color.FromArgb(18, 18, 22), Color.FromArgb(6, 6, 8), 90f))
                g.FillRectangle(bg, rc);

            using (StringFormat center = new StringFormat())
            {
                center.Alignment = StringAlignment.Center;
                center.Trimming = StringTrimming.EllipsisCharacter;
                PaintHostContent(g, rc, center);
            }
        }

        private void PaintHostContent(Graphics g, Rectangle rc, StringFormat center)
        {
            bool active = player != null && player.IsActive;
            float cx = rc.Width / 2f, cy = rc.Height / 2f;

            if (active)
            {
                // Mode musik (tanpa gambar video)
                using (SolidBrush acc = new SolidBrush(Color.FromArgb(40, 255, 170, 0))) g.FillEllipse(acc, cx - 60, cy - 90, 120, 120);
                using (SolidBrush acc = new SolidBrush(Theme.Accent))
                {
                    g.FillEllipse(acc, cx - 22, cy - 14, 22, 16);
                    g.FillRectangle(acc, cx - 4, cy - 66, 5, 58);
                    g.FillPolygon(acc, new PointF[] { new PointF(cx + 1, cy - 66), new PointF(cx + 26, cy - 52), new PointF(cx + 26, cy - 42), new PointF(cx + 1, cy - 54) });
                }
                using (Font f = new Font("Segoe UI", 13f, FontStyle.Bold))
                using (SolidBrush w = new SolidBrush(Theme.Text))
                    g.DrawString(DisplayName(current), f, w, new RectangleF(20, cy + 46, rc.Width - 40, 28), center);
                using (SolidBrush d = new SolidBrush(Theme.TextDim))
                    g.DrawString("Sedang memutar", Theme.UiFont, d, new RectangleF(20, cy + 76, rc.Width - 40, 20), center);
                return;
            }

            // Layar sambutan
            float s = Math.Min(90f, rc.Height / 5f);
            using (SolidBrush acc = new SolidBrush(Theme.Accent)) g.FillEllipse(acc, cx - s / 2, cy - s - 40, s, s);
            using (SolidBrush dark = new SolidBrush(Color.FromArgb(25, 25, 25)))
                g.FillPolygon(dark, new PointF[] {
                    new PointF(cx - s * 0.16f, cy - s - 40 + s * 0.27f),
                    new PointF(cx - s * 0.16f, cy - 40 - s * 0.27f),
                    new PointF(cx + s * 0.26f, cy - 40 - s / 2) });
            using (Font title = new Font("Segoe UI", 22f, FontStyle.Bold))
            using (SolidBrush w = new SolidBrush(Theme.Text))
            {
                SizeF ts = g.MeasureString(AppInfo.Name, title);
                float tx = cx - (ts.Width + 70) / 2;
                g.DrawString(AppInfo.Name, title, w, tx, cy - 26);
                DrawBadge(g, "v" + AppInfo.Version, tx + ts.Width + 4, cy - 26 + ts.Height / 2 - 11);
            }
            using (SolidBrush d = new SolidBrush(Theme.TextDim))
            {
                g.DrawString("Seret file atau folder video / musik ke sini, atau tekan Ctrl+O", Theme.UiFont, d, new RectangleF(10, cy + 22, rc.Width - 20, 20), center);
                g.DrawString("Klik kanan untuk menu  ·  F1 untuk pintasan keyboard", Theme.UiFont, d, new RectangleF(10, cy + 42, rc.Width - 20, 20), center);
            }
            if (player == null && vlcError != null)
                using (SolidBrush r = new SolidBrush(Theme.Danger))
                    g.DrawString("Mesin pemutar VLC belum terpasang. " + vlcError.Split('\r')[0], Theme.UiBold, r, new RectangleF(10, cy + 70, rc.Width - 20, 40), center);
            using (SolidBrush a = new SolidBrush(Theme.Accent))
                g.DrawString(AppInfo.Credit, Theme.UiBold, a, new RectangleF(10, rc.Height - 30, rc.Width - 20, 20), center);
        }

        // =====================================================================
        // Keyboard & mouse wheel
        // =====================================================================
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (ActiveControl is TextBox) return base.ProcessCmdKey(ref msg, keyData);
            bool listFocus = plList.Focused;
            switch (keyData)
            {
                case Keys.Space: TogglePause(); return true;
                case Keys.Enter:
                    if (listFocus && plList.SelectedIndex >= 0) PlayIndex(plList.SelectedIndex); else ToggleFullscreen();
                    return true;
                case Keys.Alt | Keys.Enter: ToggleFullscreen(); return true;
                case Keys.Escape: if (fullscreen) { ExitFullscreen(); return true; } break;
                case Keys.Left: SeekBy(-5000); return true;
                case Keys.Right: SeekBy(5000); return true;
                case Keys.Control | Keys.Left: SeekBy(-30000); return true;
                case Keys.Control | Keys.Right: SeekBy(30000); return true;
                case Keys.Shift | Keys.Left: SeekBy(-60000); return true;
                case Keys.Shift | Keys.Right: SeekBy(60000); return true;
                case Keys.Up: if (listFocus) break; ChangeVolume(5); return true;
                case Keys.Down: if (listFocus) break; ChangeVolume(-5); return true;
                case Keys.Home: if (player != null && player.IsActive) { player.Time = 0; Osd("Dari awal"); } return true;
                case Keys.Delete: if (listFocus) { RemoveSelected(); return true; } break;
                case Keys.M: ToggleMute(); return true;
                case Keys.S: StopPlayback(); return true;
                case Keys.PageUp: Prev(); return true;
                case Keys.PageDown: Next(true); return true;
                case Keys.C: SetRate(rate + 0.1f); return true;
                case Keys.X: SetRate(rate - 0.1f); return true;
                case Keys.Z: SetRate(1f); return true;
                case Keys.F: NextFrame(); return true;
                case Keys.A: CycleAspect(); return true;
                case Keys.L: CycleSubtitle(); return true;
                case Keys.OemOpenBrackets: SetA(); return true;
                case Keys.OemCloseBrackets: SetB(); return true;
                case Keys.OemPipe: ClearAB(); return true;
                case Keys.Oemcomma: ChangeSubDelay(-500); return true;
                case Keys.OemPeriod: ChangeSubDelay(500); return true;
                case Keys.Control | Keys.Oemcomma: ChangeAudioDelay(-100); return true;
                case Keys.Control | Keys.OemPeriod: ChangeAudioDelay(100); return true;
                case Keys.Control | Keys.O: OpenFilesDialog(); return true;
                case Keys.Control | Keys.F: AddFolderDialog(true); return true;
                case Keys.Control | Keys.U: OpenUrlDialog(); return true;
                case Keys.Control | Keys.L: TogglePlaylist(); return true;
                case Keys.Control | Keys.E: Snapshot(); return true;
                case Keys.Control | Keys.G: JumpDialog(); return true;
                case Keys.Control | Keys.T: ToggleTopMost(); return true;
                case Keys.F1: new TextDialog("Pintasan Keyboard", AppInfo.Shortcuts).ShowDialog(this); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public bool PreFilterMessage(ref Message m)
        {
            const int WM_MOUSEWHEEL = 0x020A;
            if (m.Msg != WM_MOUSEWHEEL || Form.ActiveForm != this) return false;
            Point pt = Cursor.Position;
            bool overVideo = videoHost.RectangleToScreen(videoHost.ClientRectangle).Contains(pt);
            bool overBar = bar.Visible && bar.RectangleToScreen(bar.ClientRectangle).Contains(pt);
            if (!overVideo && !overBar) return false;
            int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
            ChangeVolume(delta > 0 ? 5 : -5);
            return true;
        }
    }
}
