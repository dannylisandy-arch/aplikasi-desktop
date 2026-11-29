using System;
using System.Collections.Generic;
using System.IO;
using System.Collections.Concurrent;
using System.Threading;

namespace MediaPro
{
    internal enum PlayState { Idle = 0, Opening = 1, Buffering = 2, Playing = 3, Paused = 4, Stopped = 5, Ended = 6, Error = 7 }

    /// <summary>Pembungkus libVLC. Semua pemanggilan dilakukan dari UI thread.</summary>
    internal sealed class VlcPlayer : IDisposable
    {
        private IntPtr inst;
        private IntPtr mp;
        private IntPtr eq;

        public string VlcVersion = "";
        public static readonly string VlcDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vlc");

        private VlcPlayer() { }

        public static VlcPlayer TryCreate(IntPtr hwnd, bool normalize, bool forceStereo, out string error)
        {
            error = null;
            if (!File.Exists(Path.Combine(VlcDir, "libvlc.dll")))
            {
                error = "File vlc\\libvlc.dll tidak ditemukan.\r\nJalankan BUAT-INSTALLER.bat saat build, atau salin libvlc.dll, libvlccore.dll dan folder plugins dari VLC 3.0 (32-bit) ke folder:\r\n" + VlcDir;
                return null;
            }
            try
            {
                Win32.SetDllDirectory(VlcDir);
                List<string> argList = new List<string>(new string[]
                {
                    "--no-video-title-show",
                    "--no-snapshot-preview",
                    "--no-osd",
                    "--quiet",
                    "--no-stats",
                    "--sub-autodetect-file",
                    "--sub-autodetect-fuzzy=3",
                    // Output DirectSound (ada di Windows 7 s.d. 11): volume diatur pada buffer
                    // MediaPro sendiri dan langsung berlaku. Output bawaan VLC (WASAPI/mmdevice)
                    // mengubah volume sesi aplikasi di mixer Windows secara tidak langsung, yang
                    // diingat Windows dan bisa diubah driver/aplikasi lain, sehingga volume bisa
                    // mengecil atau hilang saat slider digeser. ",any" = cadangan otomatis.
                    "--aout=directsound,any"
                });
                if (forceStereo)
                {
                    // Banyak laptop/driver (Realtek, headset "7.1 virtual") melaporkan speaker 5.1/7.1
                    // walau yang terpasang hanya 2 speaker/headset. Film WEB (Netflix dll.) bersuara
                    // 5.1 dan dialognya ada di kanal tengah, yang lalu hilang/sangat pelan. Dengan
                    // ini VLC sendiri menggabungkan 5.1 ke stereo (tengah masuk kiri+kanan).
                    argList.Add("--directx-audio-speaker=Stereo");
                }
                if (normalize)
                {
                    // Normalisasi volume (compressor): film/siaran WEB (Netflix, dll.) punya
                    // rentang dinamis lebar - dialog sangat pelan, musik/sorak keras. Bagian di
                    // atas -26 dB ditekan 4:1 lalu semuanya diangkat +12 dB: dialog naik banyak,
                    // puncak keras tetap di bawah batas (tidak pecah). normvol (v1.0.9) tetap
                    // tidak dipakai karena membuat volume memompa.
                    argList.Add("--audio-filter=compressor");
                    argList.Add("--compressor-rms-peak=0.0");
                    argList.Add("--compressor-attack=15");
                    argList.Add("--compressor-release=250");
                    argList.Add("--compressor-threshold=-26");
                    argList.Add("--compressor-ratio=4");
                    argList.Add("--compressor-knee=6");
                    argList.Add("--compressor-makeup-gain=12");
                }
                string[] args = argList.ToArray();
                VlcPlayer p = new VlcPlayer();
                p.inst = LibVlc.libvlc_new(args.Length, args);
                if (p.inst == IntPtr.Zero) { error = "libvlc_new gagal. Pastikan folder vlc\\plugins lengkap."; return null; }
                p.mp = LibVlc.libvlc_media_player_new(p.inst);
                if (p.mp == IntPtr.Zero) { LibVlc.libvlc_release(p.inst); error = "Gagal membuat media player VLC."; return null; }
                LibVlc.libvlc_media_player_set_hwnd(p.mp, hwnd);
                // Matikan input mouse/keyboard VLC supaya klik, dobel-klik dan tombol diterima aplikasi.
                LibVlc.libvlc_video_set_mouse_input(p.mp, 0);
                LibVlc.libvlc_video_set_key_input(p.mp, 0);
                p.VlcVersion = Utf8.FromPtr(LibVlc.libvlc_get_version());
                return p;
            }
            catch (DllNotFoundException)
            {
                error = "libvlc.dll gagal dimuat. Pastikan memakai VLC 3.0 versi 32-bit (win32) dan folder vlc lengkap.";
            }
            catch (BadImageFormatException)
            {
                error = "Versi libvlc.dll tidak cocok (kemungkinan 64-bit). MediaPro memakai VLC 3.0 32-bit (win32).";
            }
            catch (EntryPointNotFoundException)
            {
                error = "libvlc.dll bukan versi 3.0.x. Gunakan VLC 3.0.x (32-bit).";
            }
            catch (Exception ex)
            {
                error = "Gagal memuat VLC: " + ex.Message;
            }
            return null;
        }

        public static bool IsUrl(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            int i = s.IndexOf("://", StringComparison.Ordinal);
            if (i < 2) return false;
            string scheme = s.Substring(0, i).ToLowerInvariant();
            return scheme == "http" || scheme == "https" || scheme == "rtsp" || scheme == "rtmp" ||
                   scheme == "mms" || scheme == "mmsh" || scheme == "udp" || scheme == "rtp" || scheme == "ftp";
        }

        public bool Play(string source, IList<string> options)
        {
            if (mp == IntPtr.Zero) return false;
            IntPtr m = IsUrl(source)
                ? LibVlc.libvlc_media_new_location(inst, Utf8.Z(source))
                : LibVlc.libvlc_media_new_path(inst, Utf8.Z(source));
            if (m == IntPtr.Zero) return false;
            if (options != null)
                foreach (string o in options) LibVlc.libvlc_media_add_option(m, Utf8.Z(o));
            LibVlc.libvlc_media_player_set_media(mp, m);
            LibVlc.libvlc_media_release(m);
            return LibVlc.libvlc_media_player_play(mp) == 0;
        }

        public PlayState State { get { return mp == IntPtr.Zero ? PlayState.Idle : (PlayState)LibVlc.libvlc_media_player_get_state(mp); } }
        public bool IsActive { get { PlayState s = State; return s == PlayState.Playing || s == PlayState.Paused || s == PlayState.Opening || s == PlayState.Buffering; } }
        public long Length { get { return mp == IntPtr.Zero ? 0 : Math.Max(0, LibVlc.libvlc_media_player_get_length(mp)); } }
        public long Time
        {
            get { return mp == IntPtr.Zero ? 0 : Math.Max(0, LibVlc.libvlc_media_player_get_time(mp)); }
            set { if (mp != IntPtr.Zero) LibVlc.libvlc_media_player_set_time(mp, Math.Max(0, value)); }
        }
        public float Position
        {
            get { return mp == IntPtr.Zero ? 0f : LibVlc.libvlc_media_player_get_position(mp); }
            set { if (mp != IntPtr.Zero) LibVlc.libvlc_media_player_set_position(mp, Math.Max(0f, Math.Min(1f, value))); }
        }
        public bool Seekable { get { return mp != IntPtr.Zero && LibVlc.libvlc_media_player_is_seekable(mp) != 0; } }

        public void Pause(bool pause) { if (mp != IntPtr.Zero) LibVlc.libvlc_media_player_set_pause(mp, pause ? 1 : 0); }
        public void Stop() { if (mp != IntPtr.Zero) LibVlc.libvlc_media_player_stop(mp); }
        public void NextFrame() { if (mp != IntPtr.Zero) LibVlc.libvlc_media_player_next_frame(mp); }
        public void SetRate(float r) { if (mp != IntPtr.Zero) LibVlc.libvlc_media_player_set_rate(mp, r); }
        /// <summary>
        /// v = nilai slider 0-200. libVLC memakai kurva pangkat tiga (amplitudo = (vol/100)^3).
        /// Di sini dipetakan supaya slider terasa rata: di bawah 100% amplitudo = (v/100)^2
        /// (50% = -12 dB, 20% = -28 dB); di atas 100% penguat naik rata dalam dB sampai
        /// +12 dB (4x) di 200% (150% = +6 dB). Naik selalu lebih keras.
        /// </summary>
        public static int ToVlcVolume(int v)
        {
            v = Math.Max(0, Math.Min(200, v));
            if (v == 0) return 0;
            double x = v / 100.0;
            double send = v <= 100
                ? 100.0 * Math.Pow(x, 2.0 / 3.0)
                : 100.0 * Math.Pow(10.0, (12.0 * (v - 100) / 100.0) / 60.0); // gain VLC = (send/100)^3
            return Math.Max(1, Math.Min(200, (int)Math.Round(send)));
        }

        public void SetVolume(int v)
        {
            if (mp == IntPtr.Zero) return;
            LibVlc.libvlc_audio_set_volume(mp, ToVlcVolume(v));
        }
        public void SetMute(bool m) { if (mp != IntPtr.Zero) LibVlc.libvlc_audio_set_mute(mp, m ? 1 : 0); }
        /// <summary>Volume yang benar-benar dipakai VLC (0-200), -1 bila output audio belum ada.</summary>
        public int GetVolume() { return mp == IntPtr.Zero ? -1 : LibVlc.libvlc_audio_get_volume(mp); }
        /// <summary>1 bisu, 0 tidak, -1 bila output audio belum ada.</summary>
        public int GetMute() { return mp == IntPtr.Zero ? -1 : LibVlc.libvlc_audio_get_mute(mp); }
        public void SetAudioDelayMs(long ms) { if (mp != IntPtr.Zero) LibVlc.libvlc_audio_set_delay(mp, ms * 1000); }
        public void SetSubDelayMs(long ms) { if (mp != IntPtr.Zero) LibVlc.libvlc_video_set_spu_delay(mp, ms * 1000); }
        public void SetChannel(int ch) { if (mp != IntPtr.Zero) LibVlc.libvlc_audio_set_channel(mp, ch); }

        public List<TrackItem> AudioTracks() { return mp == IntPtr.Zero ? new List<TrackItem>() : Utf8.ReadTracks(LibVlc.libvlc_audio_get_track_description(mp)); }
        public int AudioTrack { get { return mp == IntPtr.Zero ? -1 : LibVlc.libvlc_audio_get_track(mp); } set { if (mp != IntPtr.Zero) LibVlc.libvlc_audio_set_track(mp, value); } }
        public List<TrackItem> SubTracks() { return mp == IntPtr.Zero ? new List<TrackItem>() : Utf8.ReadTracks(LibVlc.libvlc_video_get_spu_description(mp)); }
        public int SubTrack { get { return mp == IntPtr.Zero ? -1 : LibVlc.libvlc_video_get_spu(mp); } set { if (mp != IntPtr.Zero) LibVlc.libvlc_video_set_spu(mp, value); } }

        /// <summary>type 0 = subtitle, 1 = audio.</summary>
        public bool AddSlave(int type, string filePath)
        {
            if (mp == IntPtr.Zero) return false;
            string uri = new Uri(filePath).AbsoluteUri;
            return LibVlc.libvlc_media_player_add_slave(mp, type, Utf8.Z(uri), true) == 0;
        }

        public bool HasVideo
        {
            get
            {
                if (mp == IntPtr.Zero) return false;
                uint w, h;
                try { return LibVlc.libvlc_video_get_size(mp, 0, out w, out h) == 0 && w > 0 && h > 0; }
                catch { return false; }
            }
        }

        public void SetAspect(string ratio) { if (mp != IntPtr.Zero) LibVlc.libvlc_video_set_aspect_ratio(mp, Utf8.Z(ratio)); }
        public void SetCrop(string geo) { if (mp != IntPtr.Zero) LibVlc.libvlc_video_set_crop_geometry(mp, Utf8.Z(geo)); }
        public void SetScale(float f) { if (mp != IntPtr.Zero) LibVlc.libvlc_video_set_scale(mp, f); }
        public void SetDeinterlace(string mode) { if (mp != IntPtr.Zero) LibVlc.libvlc_video_set_deinterlace(mp, Utf8.Z(mode)); }
        public bool Snapshot(string path) { return mp != IntPtr.Zero && LibVlc.libvlc_video_take_snapshot(mp, 0, Utf8.Z(path), 0, 0) == 0; }

        // Penyesuaian warna: 0 enable, 1 contrast, 2 brightness, 3 hue, 4 saturation, 5 gamma
        public void SetAdjust(bool enable, float contrast, float brightness, float hue, float saturation, float gamma)
        {
            if (mp == IntPtr.Zero) return;
            LibVlc.libvlc_video_set_adjust_int(mp, 0, enable ? 1 : 0);
            if (!enable) return;
            LibVlc.libvlc_video_set_adjust_float(mp, 1, contrast);
            LibVlc.libvlc_video_set_adjust_float(mp, 2, brightness);
            LibVlc.libvlc_video_set_adjust_float(mp, 3, hue);
            LibVlc.libvlc_video_set_adjust_float(mp, 4, saturation);
            LibVlc.libvlc_video_set_adjust_float(mp, 5, gamma);
        }

        // Marquee (OSD): 0 enable, 1 text, 2 color, 3 opacity, 4 position, 5 refresh, 6 size, 7 timeout, 8 x, 9 y
        public void Osd(string text)
        {
            if (mp == IntPtr.Zero) return;
            try
            {
                LibVlc.libvlc_video_set_marquee_int(mp, 2, 0xFFFFFF);
                LibVlc.libvlc_video_set_marquee_int(mp, 3, 230);
                LibVlc.libvlc_video_set_marquee_int(mp, 4, 5);
                LibVlc.libvlc_video_set_marquee_int(mp, 6, 26);
                LibVlc.libvlc_video_set_marquee_int(mp, 7, 1800);
                LibVlc.libvlc_video_set_marquee_int(mp, 8, 24);
                LibVlc.libvlc_video_set_marquee_int(mp, 9, 20);
                LibVlc.libvlc_video_set_marquee_string(mp, 1, Utf8.Z(text));
                LibVlc.libvlc_video_set_marquee_int(mp, 0, 1);
            }
            catch { }
        }

        public static List<string> EqualizerPresets()
        {
            List<string> list = new List<string>();
            try
            {
                uint n = LibVlc.libvlc_audio_equalizer_get_preset_count();
                for (uint i = 0; i < n; i++) list.Add(Utf8.FromPtr(LibVlc.libvlc_audio_equalizer_get_preset_name(i)));
            }
            catch { }
            return list;
        }

        /// <summary>-1 = matikan equalizer.</summary>
        public void SetEqualizer(int preset)
        {
            if (mp == IntPtr.Zero) return;
            IntPtr old = eq;
            if (preset < 0)
            {
                LibVlc.libvlc_media_player_set_equalizer(mp, IntPtr.Zero);
                eq = IntPtr.Zero;
            }
            else
            {
                eq = LibVlc.libvlc_audio_equalizer_new_from_preset((uint)preset);
                if (eq != IntPtr.Zero) LibVlc.libvlc_media_player_set_equalizer(mp, eq);
            }
            if (old != IntPtr.Zero) LibVlc.libvlc_audio_equalizer_release(old);
        }

        public void Dispose()
        {
            try
            {
                if (mp != IntPtr.Zero)
                {
                    LibVlc.libvlc_media_player_stop(mp);
                    LibVlc.libvlc_media_player_release(mp);
                    mp = IntPtr.Zero;
                }
                if (eq != IntPtr.Zero) { LibVlc.libvlc_audio_equalizer_release(eq); eq = IntPtr.Zero; }
                if (inst != IntPtr.Zero) { LibVlc.libvlc_release(inst); inst = IntPtr.Zero; }
            }
            catch { }
        }
    }

    /// <summary>
    /// Antrian kerja VLC di thread terpisah: perintah yang bisa lama (buka file, stop, tutup)
    /// tidak lagi membekukan jendela saat disk sibuk (mis. sedang download) atau file lambat dibaca.
    /// </summary>
    internal sealed class VlcWorker
    {
        private readonly BlockingCollection<Action> queue = new BlockingCollection<Action>();
        private readonly Thread thread;
        private int pending;

        public VlcWorker()
        {
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Name = "MediaPro-VLC";
            thread.Start();
        }

        public bool Busy { get { return Thread.VolatileRead(ref pending) > 0; } }

        public void Post(Action work)
        {
            Interlocked.Increment(ref pending);
            try { queue.Add(work); }
            catch { Interlocked.Decrement(ref pending); }
        }

        private void Loop()
        {
            foreach (Action a in queue.GetConsumingEnumerable())
            {
                try { a(); } catch { }
                finally { Interlocked.Decrement(ref pending); }
            }
        }

        /// <summary>Selesaikan antrian lalu berhenti (maks. waktu tunggu, supaya aplikasi tetap bisa ditutup).</summary>
        public void Finish(int timeoutMs)
        {
            try { queue.CompleteAdding(); } catch { }
            try { thread.Join(timeoutMs); } catch { }
        }
    }
}
