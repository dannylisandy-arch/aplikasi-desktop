using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace MediaPro
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct TrackDesc
    {
        public int id;
        public IntPtr name;
        public IntPtr next;
    }

    internal sealed class TrackItem
    {
        public int Id;
        public string Name;
        public TrackItem(int id, string name) { Id = id; Name = name; }
    }

    /// <summary>P/Invoke ke libvlc.dll (VLC 3.0.x, 32-bit).</summary>
    internal static class LibVlc
    {
        private const string L = "libvlc.dll";
        private const CallingConvention C = CallingConvention.Cdecl;

        [DllImport(L, CallingConvention = C)] public static extern IntPtr libvlc_new(int argc, string[] argv);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_release(IntPtr inst);
        [DllImport(L, CallingConvention = C)] public static extern IntPtr libvlc_get_version();

        [DllImport(L, CallingConvention = C)] public static extern IntPtr libvlc_media_new_path(IntPtr inst, byte[] path);
        [DllImport(L, CallingConvention = C)] public static extern IntPtr libvlc_media_new_location(IntPtr inst, byte[] mrl);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_add_option(IntPtr media, byte[] opt);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_release(IntPtr media);

        [DllImport(L, CallingConvention = C)] public static extern IntPtr libvlc_media_player_new(IntPtr inst);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_player_release(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_player_set_media(IntPtr mp, IntPtr media);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_player_set_hwnd(IntPtr mp, IntPtr hwnd);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_media_player_play(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_player_set_pause(IntPtr mp, int pause);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_player_stop(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_media_player_get_state(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern long libvlc_media_player_get_length(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern long libvlc_media_player_get_time(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_player_set_time(IntPtr mp, long ms);
        [DllImport(L, CallingConvention = C)] public static extern float libvlc_media_player_get_position(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_player_set_position(IntPtr mp, float pos);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_media_player_is_seekable(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_media_player_set_rate(IntPtr mp, float rate);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_media_player_next_frame(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_media_player_set_equalizer(IntPtr mp, IntPtr eq);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_media_player_add_slave(IntPtr mp, int type, byte[] uri, [MarshalAs(UnmanagedType.I1)] bool select);

        [DllImport(L, CallingConvention = C)] public static extern int libvlc_audio_set_volume(IntPtr mp, int vol);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_audio_get_volume(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_audio_set_mute(IntPtr mp, int mute);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_audio_get_mute(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern IntPtr libvlc_audio_get_track_description(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_audio_get_track(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_audio_set_track(IntPtr mp, int id);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_audio_set_delay(IntPtr mp, long us);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_audio_set_channel(IntPtr mp, int channel);

        [DllImport(L, CallingConvention = C)] public static extern IntPtr libvlc_video_get_spu_description(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_video_get_spu(IntPtr mp);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_video_set_spu(IntPtr mp, int id);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_video_set_spu_delay(IntPtr mp, long us);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_track_description_list_release(IntPtr list);

        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_mouse_input(IntPtr mp, uint on);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_key_input(IntPtr mp, uint on);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_video_get_size(IntPtr mp, uint num, out uint px, out uint py);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_aspect_ratio(IntPtr mp, byte[] ratio);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_crop_geometry(IntPtr mp, byte[] geometry);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_scale(IntPtr mp, float factor);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_deinterlace(IntPtr mp, byte[] mode);
        [DllImport(L, CallingConvention = C)] public static extern int libvlc_video_take_snapshot(IntPtr mp, uint num, byte[] path, uint w, uint h);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_adjust_int(IntPtr mp, uint option, int value);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_adjust_float(IntPtr mp, uint option, float value);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_marquee_int(IntPtr mp, uint option, int value);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_video_set_marquee_string(IntPtr mp, uint option, byte[] text);

        [DllImport(L, CallingConvention = C)] public static extern uint libvlc_audio_equalizer_get_preset_count();
        [DllImport(L, CallingConvention = C)] public static extern IntPtr libvlc_audio_equalizer_get_preset_name(uint index);
        [DllImport(L, CallingConvention = C)] public static extern IntPtr libvlc_audio_equalizer_new_from_preset(uint index);
        [DllImport(L, CallingConvention = C)] public static extern void libvlc_audio_equalizer_release(IntPtr eq);
    }

    internal static class Win32
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetDllDirectory(string path);

        [DllImport("kernel32.dll")]
        public static extern uint SetThreadExecutionState(uint flags);

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        public static extern int StrCmpLogicalW(string a, string b);

        public const uint ES_CONTINUOUS = 0x80000000;
        public const uint ES_SYSTEM_REQUIRED = 0x00000001;
        public const uint ES_DISPLAY_REQUIRED = 0x00000002;
    }

    internal static class Utf8
    {
        /// <summary>String -> byte[] UTF-8 diakhiri NUL (untuk parameter char* libvlc).</summary>
        public static byte[] Z(string s)
        {
            if (s == null) return null;
            byte[] raw = Encoding.UTF8.GetBytes(s);
            byte[] z = new byte[raw.Length + 1];
            Buffer.BlockCopy(raw, 0, z, 0, raw.Length);
            return z;
        }

        public static string FromPtr(IntPtr p)
        {
            if (p == IntPtr.Zero) return "";
            int len = 0;
            while (Marshal.ReadByte(p, len) != 0) { len++; if (len > 65536) break; }
            byte[] buf = new byte[len];
            Marshal.Copy(p, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }

        public static List<TrackItem> ReadTracks(IntPtr list)
        {
            List<TrackItem> result = new List<TrackItem>();
            IntPtr cur = list;
            int guard = 0;
            while (cur != IntPtr.Zero && guard < 200)
            {
                TrackDesc d = (TrackDesc)Marshal.PtrToStructure(cur, typeof(TrackDesc));
                result.Add(new TrackItem(d.id, FromPtr(d.name)));
                cur = d.next;
                guard++;
            }
            if (list != IntPtr.Zero) LibVlc.libvlc_track_description_list_release(list);
            return result;
        }
    }
}
