using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("MediaPro Player")]
[assembly: AssemblyDescription("Media player untuk Windows 7 ke atas. Credit to Danny Lisandy")]
[assembly: AssemblyCompany("Danny Lisandy")]
[assembly: AssemblyProduct("MediaPro Player")]
[assembly: AssemblyCopyright("Credit to Danny Lisandy")]
[assembly: AssemblyVersion("1.0.14.0")]
[assembly: AssemblyFileVersion("1.0.14.0")]
[assembly: AssemblyInformationalVersion("1.0.14")]

namespace MediaPro
{
    internal static class AppInfo
    {
        public const string Name = "MediaPro Player";
        public const string Version = "1.0.14";
        public const string Credit = "Credit to Danny Lisandy";

        public const string Changelog =
            "MediaPro Player - Riwayat Versi\r\n" +
            "================================\r\n\r\n" +
            "v1.0.14 (27 Des 26)\r\n" +
            "- Perbaikan: suara kini langsung berubah SAAT slider volume digeser, tidak\r\n" +
            "  menunggu slider dilepas. Penyebab: pengiriman volume memakai timer yang\r\n" +
            "  tertahan oleh Windows selama mouse bergerak. Sekarang volume dikirim\r\n" +
            "  langsung saat digeser (paling sering tiap 40 ms).\r\n\r\n" +
            "v1.0.13 (29 Nov 26)\r\n" +
            "- Perbaikan suara film 5.1 (WEB/Netflix, dll.) sangat kecil walau 200%:\r\n" +
            "  banyak laptop/driver melaporkan speaker 5.1/7.1 walau hanya ada 2 speaker\r\n" +
            "  atau headset, sehingga dialog di kanal tengah hilang. Kini suara 5.1/7.1\r\n" +
            "  digabung ke stereo oleh MediaPro (seperti GOM): dialog masuk kiri+kanan.\r\n" +
            "- Menu baru Audio > Paksa stereo (aktif bawaan). Matikan hanya bila memakai\r\n" +
            "  speaker 5.1 sungguhan.\r\n\r\n" +
            "v1.0.12 (29 Nov 26)\r\n" +
            "- Suara terlalu kecil walau 200% (terutama film/siaran WEB seperti Netflix):\r\n" +
            "  * Penguat di atas 100% kini sampai +12 dB (4x) di 200%, naik rata\r\n" +
            "    (150% = +6 dB). Di v1.0.11 hanya 2x sehingga terasa kecil.\r\n" +
            "  * Normalisasi volume lebih kuat: dialog pelan diangkat +12 dB, bagian keras\r\n" +
            "    ditekan supaya tidak pecah. Dialog dan sorak/musik jadi lebih rata.\r\n\r\n" +
            "v1.0.11 (29 Nov 26)\r\n" +
            "- Perbaikan volume digeser naik malah mengecil, digeser turun kadang hilang:\r\n" +
            "  * Output audio diganti ke DirectSound (Windows 7 s.d. 11). Output bawaan VLC\r\n" +
            "    mengubah volume sesi aplikasi di mixer Windows secara tidak langsung; nilai\r\n" +
            "    itu diingat Windows dan bisa diubah driver/aplikasi lain.\r\n" +
            "  * Kurva slider dibuat rata: dulu 30% sudah hampir tak terdengar (kurva\r\n" +
            "    pangkat tiga VLC). Sekarang 50% = setengah keras, 20% masih terdengar,\r\n" +
            "    dan menaikkan slider selalu membuat suara lebih keras.\r\n\r\n" +
            "v1.0.10 (29 Nov 26)\r\n" +
            "- Perbaikan suara ngaco saat volume dinaik-turunkan:\r\n" +
            "  * Pengecekan volume terus-menerus dari v1.0.9 dihapus (bisa bentrok dengan\r\n" +
            "    slider). Volume kini dikirim ke VLC lewat satu jalur saja, paling sering\r\n" +
            "    tiap 80 ms saat slider digeser, ditambah sekali 1,5 dtk setelah file mulai.\r\n" +
            "  * Penguat di atas 100% dibuat linear: 150% = 1,5x, 200% = 2x. Sebelumnya\r\n" +
            "    200% = 8x lebih keras sehingga suara pecah/kresek dan melonjak tajam.\r\n" +
            "  * Normalisasi volume diperhalus: hanya compressor lembut, normvol yang\r\n" +
            "    membuat volume memompa naik turun dibuang.\r\n\r\n" +
            "v1.0.9 (29 Nov 26)\r\n" +
            "- Perbaikan volume kadang kecil kadang besar: volume VLC kini dijaga selalu\r\n" +
            "  sama dengan slider. Sebelumnya VLC kadang memasang ulang volume sendiri saat\r\n" +
            "  file baru mulai, ganti trek audio, colok/cabut headset, dll.\r\n" +
            "- Status bisu juga dijaga tetap sama saat pindah file.\r\n" +
            "- Baru: Audio > Normalisasi volume (suara rata), aktif bawaan. Dialog yang\r\n" +
            "  pelan diangkat, ledakan/musik/iklan yang keras diredam, dan level antar\r\n" +
            "  file disamakan. Bisa dimatikan; video yang diputar lanjut dari posisi sama.\r\n\r\n" +
            "v1.0.8 (29 Nov 26)\r\n" +
            "- Tidak hang lagi saat disk sibuk (mis. sedang download): mesin VLC disiapkan\r\n" +
            "  di latar belakang dan perintah buka/stop file berjalan di thread terpisah,\r\n" +
            "  jendela tetap responsif.\r\n" +
            "- Pembukaan aplikasi jauh lebih cepat: daftar plugin VLC (plugins.dat) dibuat\r\n" +
            "  saat build, jadi tidak memeriksa ~400 file plugin setiap kali dibuka.\r\n\r\n" +
            "v1.0.7 (29 Nov 26)\r\n" +
            "- Lanjut otomatis kini hanya memasukkan file dari judul yang SAMA\r\n" +
            "  (Episode 1, 2, 3 / S01E01, S01E02 / Part 1, 2), bukan semua video di folder.\r\n" +
            "  Tag seperti [Grup], (1080p), x264, WEB-DL diabaikan saat mencocokkan.\r\n" +
            "  Film tunggal tanpa nomor episode tidak menarik file lain.\r\n\r\n" +
            "v1.0.6 (26 Nov 26)\r\n" +
            "- Perbaikan BUAT-INSTALLER: VLC hasil unduhan resmi sempat ditolak\r\n" +
            "  (\"Isi ZIP VLC tidak sesuai\") dan folder versi lama tidak terdeteksi.\r\n" +
            "  Pengecekan diperbaiki dan alasan penolakan kini ditampilkan.\r\n\r\n" +
            "v1.0.5 (26 Nov 26)\r\n" +
            "- Build jadi sekali klik: cukup BUAT-INSTALLER.bat (komponen, compile, Setup).\r\n" +
            "- Komponen VLC & .NET disimpan di cache %LOCALAPPDATA%\\MediaPro-Build dan\r\n" +
            "  otomatis diambil dari folder versi lama: update berikutnya tanpa unduh ulang.\r\n\r\n" +
            "v1.0.4 (26 Nov 26)\r\n" +
            "- Lanjut otomatis berdasarkan nama file: buka 1 file (dobel-klik, Ctrl+O,\r\n" +
            "  seret-lepas) -> file sejenis lain di folder yang sama ikut masuk playlist,\r\n" +
            "  urut nama alami (Episode 2 sebelum Episode 10), lalu diputar berurutan.\r\n" +
            "- Bisa dimatikan di menu Playlist > Buka 1 file: lanjut otomatis...\r\n\r\n" +
            "v1.0.3 (21 Nov 26)\r\n" +
            "- Ikon file per jenis seperti GOM: MP4, MKV, AVI, MP3, FLAC, M3U8, dll.\r\n" +
            "  Video oranye, audio hijau, playlist ungu, label format tercetak di ikon.\r\n" +
            "- Tiap jenis file punya nama sendiri di Explorer (mis. \"Video MP4 (MediaPro)\").\r\n" +
            "- Installer: hilangkan peringatan \"x64 is deprecated\" di Inno Setup baru.\r\n\r\n" +
            "v1.0.2 (21 Nov 26)\r\n" +
            "- Asosiasi file langsung jadi: opsi Setup \"Jadikan MediaPro pemutar default\".\r\n" +
            "  Windows 7 otomatis; Windows 8/10/11 MediaPro terdaftar resmi di Default Apps\r\n" +
            "  dan halamannya dibuka (Windows melarang aplikasi mengubah default sendiri).\r\n" +
            "- Menu Bantuan > Jadikan pemutar default (juga untuk versi portable).\r\n" +
            "- Uninstall mengembalikan pemutar default sebelumnya (Windows 7).\r\n\r\n" +
            "v1.0.1 (21 Nov 26)\r\n" +
            "- Installer kini membawa .NET Framework 4.8 offline: dipasang otomatis bila\r\n" +
            "  komputer (mis. Windows 7) belum punya .NET 4.x. Klien cukup 1 file Setup.\r\n" +
            "- Skrip 1-AMBIL-KOMPONEN.bat (VLC + .NET), verifikasi tanda tangan Microsoft.\r\n\r\n" +
            "v1.0.0 (21 Nov 26)\r\n" +
            "- Rilis pertama, mendukung Windows 7 SP1 sampai Windows 11 (32 & 64-bit).\r\n" +
            "- Mesin putar libVLC 3.0: hampir semua format video/audio tanpa install codec\r\n" +
            "  (MKV, MP4, AVI, FLV, WMV, MOV, TS, VOB, WEBM, MP3, FLAC, AAC, WAV, OPUS, dll).\r\n" +
            "- Buka file, folder (termasuk subfolder), URL/stream, dan seret-lepas.\r\n" +
            "- Playlist: tambah, hapus, urut ulang, acak, ulangi, simpan/muat M3U.\r\n" +
            "- Lanjutkan dari posisi terakhir per file, daftar file terakhir.\r\n" +
            "- Subtitle: otomatis (nama file sama), muat file, pilih trek, sinkron +/-.\r\n" +
            "- Audio: pilih trek, sinkron +/-, equalizer preset, kanal kiri/kanan, volume s.d. 200%.\r\n" +
            "- Video: rasio aspek, crop, zoom, deinterlace, warna (kecerahan, kontras,\r\n" +
            "  saturasi, hue, gamma), screenshot, maju per frame.\r\n" +
            "- Kecepatan 0.25x - 4x, ulang A-B, lompat ke waktu.\r\n" +
            "- Layar penuh dengan kontrol muncul otomatis, selalu di atas, OSD di layar.\r\n" +
            "- Pintasan keyboard ala GOM/KMPlayer, roda mouse untuk volume.\r\n" +
            "- Layar tidak mati/sleep saat video diputar.\r\n" +
            "- Installer dengan asosiasi file (Buka dengan MediaPro).\r\n";

        public const string Shortcuts =
            "Pintasan Keyboard & Mouse\r\n" +
            "=========================\r\n\r\n" +
            "Spasi / klik video     Putar / Jeda\r\n" +
            "Enter / dobel-klik     Layar penuh (Esc untuk keluar)\r\n" +
            "Kiri / Kanan           Mundur / Maju 5 detik\r\n" +
            "Ctrl + Kiri / Kanan    Mundur / Maju 30 detik\r\n" +
            "Shift + Kiri / Kanan   Mundur / Maju 1 menit\r\n" +
            "Atas / Bawah / Roda    Volume naik / turun\r\n" +
            "M                      Bisu\r\n" +
            "Page Up / Page Down    File sebelumnya / berikutnya\r\n" +
            "C / X / Z              Lebih cepat / lebih lambat / normal\r\n" +
            "F                      Maju 1 frame\r\n" +
            "A                      Ganti rasio aspek\r\n" +
            "< / >  (koma/titik)    Subtitle lebih awal / lebih lambat 0.5 dtk\r\n" +
            "Ctrl + < / >           Audio lebih awal / lebih lambat 0.1 dtk\r\n" +
            "L                      Ganti trek subtitle\r\n" +
            "Ctrl + L               Tampil / sembunyi playlist\r\n" +
            "Ctrl + E               Screenshot\r\n" +
            "Ctrl + G               Lompat ke waktu\r\n" +
            "[ / ] / \\              Set titik A / titik B / hapus ulang A-B\r\n" +
            "Home                   Putar dari awal\r\n" +
            "Ctrl + O / Ctrl + U    Buka file / buka URL\r\n" +
            "Ctrl + F               Buka folder\r\n" +
            "Delete (di playlist)   Hapus item terpilih\r\n" +
            "F1                     Daftar pintasan ini\r\n" +
            "Ctrl + T               Selalu di atas\r\n" +
            "S                      Stop\r\n";
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                MessageBox.Show("Terjadi kesalahan:\r\n" + e.Exception.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };
            Application.Run(new MainForm(args));
        }
    }
}
