using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("GaleriPro")]
[assembly: AssemblyProduct("GaleriPro")]
[assembly: AssemblyDescription("Penampil & pengelola foto - Credit to Danny Lisandy")]
[assembly: AssemblyCompany("Danny Lisandy")]
[assembly: AssemblyCopyright("Credit to Danny Lisandy")]
// Diperlakukan sebagai aplikasi .NET 4.8: TLS 1.2/1.3 & enkripsi kuat aktif otomatis
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
[assembly: AssemblyVersion("1.2.4.0")]
[assembly: AssemblyFileVersion("1.2.4.0")]

namespace GaleriPro
{
    static class AppInfo
    {
        public const string Name = "GaleriPro";
        public const string Version = "1.2.4";
        public const string Credit = "Credit to Danny Lisandy";
        public static string Title { get { return Name + " v" + Version; } }
        public static string ExeDir { get { return Path.GetDirectoryName(Application.ExecutablePath); } }

        public const string Changelog =
            "v1.2.4 (17-12-2026)\r\n" +
            "- PERBAIKAN: GaleriPro tidak lagi macet (hang) saat membuka foto di folder yang berisi banyak gambar.\r\n" +
            "  Dulu seluruh gambar di folder dibaca sekaligus; sekarang hanya foto yang dibuka + thumbnail yang tampil di layar.\r\n" +
            "  Thumbnail lain dibaca saat digulir. Di viewer, foto yang dibuka tampil dulu baru filmstrip dimuat.\r\n\r\n" +
            "v1.2.3 (30-11-2026)\r\n" +
            "- PERBAIKAN: foto dari Windows Explorer tidak lagi membuka 2 jendela (satu hitam kosong); foto langsung tampil di satu jendela viewer.\r\n" +
            "  Klik foto lain saat GaleriPro terbuka = tampil di jendela yang sama.\r\n" +
            "- BARU: viewer File > Buka Folder Ini di Galeri (Ctrl+G).\r\n\r\n" +
            "v1.2.2 (27-11-2026)\r\n" +
            "- Editor screenshot tertutup otomatis setelah Simpan (Ctrl+S); notifikasi Tersimpan + Buka folder tetap muncul di pojok layar.\r\n" +
            "  Bisa dimatikan di Pengaturan Screenshot (Tutup jendela editor otomatis setelah disimpan).\r\n" +
            "\r\n" +
            "v1.2.1 (27-11-2026)\r\n" +
            "- Paket lebih rapi: cukup satu file BUAT-GALERIPRO.bat (unduh .NET + build + Setup sekali klik); bahan build dipindah ke folder bahan\\.\r\n" +
            "- Build selalu membuat GaleriPro.exe baru (dulu Setup bisa memakai exe lama).\r\n" +
            "\r\n" +
            "v1.2.0 (27-11-2026)\r\n" +
            "- BARU: Studio Kreatif ala CapCut (tombol K): 18 filter sekali klik, 7 efek (vinyet, grain, glow, light leak, tilt-shift, tajam, kabut),\r\n" +
            "  10 gaya teks, 20 stiker & label, logo/PNG dari file, kanvas rasio 1:1 / 4:5 / 9:16 / 16:9 dengan latar blur, bingkai (polaroid, film, sudut bulat, bayangan),\r\n" +
            "  hapus latar tanpa AI (transparan / warna / blur). Layer bisa digeser, diputar, diubah ukuran & transparansinya.\r\n" +
            "- BARU: Kolase Foto 2-9 foto: banyak tata letak, rasio, jarak, sudut bulat, warna latar, tukar & geser foto.\r\n" +
            "- Panel Edit Mode: grup baru \"Kreatif (ala CapCut)\".\r\n" +
            "\r\n" +
            "v1.1.6 (24-11-2026)\r\n" +
            "- Notifikasi \"Tersimpan\" setelah Simpan / Simpan Sebagai di viewer: nama file, folder, tombol Buka folder.\r\n" +
            "- Screenshot yang dibuka di editor langsung menampilkan notifikasi lokasi penyimpanannya.\r\n" +
            "\r\n" +
            "v1.1.5 (24-11-2026)\r\n" +
            "- Bunyi klik diganti suara rana kamera (dua klik singkat, cekrek), tertanam di GaleriPro.exe; tidak lagi memakai bunyi sistem Windows.\r\n" +
            "\r\n" +
            "v1.1.4 (24-11-2026)\r\n" +
            "- Bunyi \"klik\" kamera saat Print Screen / tangkap layar (bisa dimatikan di Pengaturan Screenshot).\r\n" +
            "\r\n" +
            "v1.1.3 (24-11-2026)\r\n" +
            "- Pengaturan Screenshot: pilihan nama file (4 pola siap pakai + kustom) dengan kode\r\n" +
            "  {tahun} {bulan} {tanggal} {jam} {menit} {detik} dan contoh nama langsung terlihat.\r\n" +
            "\r\n" +
            "v1.1.2 (24-11-2026)\r\n" +
            "- Nama file screenshot tanpa kata 'Screenshot': tahun-bulan-tanggal_jam-menit\r\n" +
            "  (contoh 2026-11-24_12-05.png). Bila dalam menit yang sama: 2026-11-24_12-05 (1).png.\r\n" +
            "\r\n" +
            "v1.1.1 (24-11-2026)\r\n" +
            "- GaleriPro sekarang selalu dibuka di folder Desktop (bukan folder terakhir).\r\n" +
            "  Bisa diubah: Lihat > 'Saat dibuka, mulai dari folder terakhir'.\r\n" +
            "\r\n" +
            "v1.1.0 (24-11-2026)\r\n" +
            "- Viewer kini punya menu bar ala ACDSee: File, Edit, Lihat, Alat, Bantuan.\r\n" +
            "- Panel Edit Mode (Ctrl+E) dengan grup Seleksi, Perbaikan, Tambah, Geometri,\r\n" +
            "  Eksposur/Pencahayaan, Warna, Detail. Alat baru (semua dengan preview sebelum/sesudah):\r\n" +
            "  Mata Merah (kuas), Watermark, Bingkai, Vignette, Efek Khusus (10 efek), Alat Gambar\r\n" +
            "  (pena, garis, panah, kotak, elips, stabilo, kotak isi), Putar bebas, Balik, Koreksi\r\n" +
            "  Perspektif, Koreksi Distorsi Lensa, Eksposur, Levels, Auto Levels, Kurva Nada,\r\n" +
            "  Pencahayaan (bayangan/sorotan), Dodge & Burn (kuas), White Balance, Warna Lanjutan,\r\n" +
            "  Keseimbangan Warna, Hitam Putih (mixer), Split Tone, Pertajam, Blur, Noise, Kejernihan.\r\n" +
            "- Alat bisa diterapkan hanya pada area terpilih (tepi halus).\r\n" +
            "- Lihat: Histogram, Kaca Pembesar, Navigator, Peringatan Eksposur.\r\n" +
            "- Edit: salin/potong file, salin gambar, tempel, ganti nama, salin/pindah ke folder, tag, label.\r\n" +
            "- Alat: editor eksternal (Paint / Open with), wallpaper, tangkap layar, asosiasi file.\r\n" +
            "- Zoom tidak lagi kembali ke 'pas layar' setelah setiap edit.\r\n" +
            "\r\n" +
            "v1.0.14 (24-11-2026)\r\n" +
            "- Fitur Cek Indikasi AI dihapus sesuai permintaan (label AI di thumbnail, panel info,\r\n" +
            "  menu Alat, tombol D di viewer).\r\n" +
            "\r\n" +
            "v1.0.13 (23-11-2026)\r\n" +
            "- Cek Indikasi AI (offline): membaca jejak di file - label C2PA/IPTC 'trainedAlgorithmicMedia',\r\n" +
            "  nama generator (Midjourney, DALL-E/ChatGPT, Firefly, Stable Diffusion, ComfyUI, dll),\r\n" +
            "  prompt yang tersimpan, ukuran khas AI tanpa data kamera.\r\n" +
            "  Viewer: tombol/tombol D + label di status bar. Browser: panel info, label 'AI'/'AI?' di\r\n" +
            "  thumbnail, Alat > Cek Indikasi AI di folder ini (Ctrl+I), filter hanya foto AI.\r\n" +
            "\r\n" +
            "v1.0.12 (22-11-2026)\r\n" +
            "- Hapus Efek Kaca / Silau (G): untuk foto yang dipotret dari balik kaca bingkai, etalase\r\n" +
            "  atau layar. Menghapus lapisan kabut putih, menurunkan pantulan terang, mengembalikan\r\n" +
            "  warna & kontras. Bisa seluruh foto atau hanya area terpilih; preview sebelum/sesudah.\r\n" +
            "\r\n" +
            "v1.0.11 (22-11-2026)\r\n" +
            "- Crop baru: seret di foto dulu untuk memilih area, lalu klik ikon Crop / Enter.\r\n" +
            "  Area bisa digeser & diubah lewat 8 pegangan; garis bantu 1/3; pilihan rasio\r\n" +
            "  (bebas, 1:1, 3:4 pas foto, 4:3, 2:3, 3:2, 9:16, 16:9). Geser foto: klik kanan + seret.\r\n" +
            "- Perbaiki Foto Lama (O): debu & goresan, bintik/noise, warna pudar/kuning,\r\n" +
            "  kontras otomatis, warna, ketajaman, hasil berwarna/hitam putih/sepia;\r\n" +
            "  preview sebelum/sesudah, tombol Otomatis, proses di latar (jendela tidak macet).\r\n" +
            "\r\n" +
            "v1.0.10 (22-11-2026)\r\n" +
            "- Print (Ctrl+P) dengan preview: pilih printer, kertas, potret/lanskap, salinan.\r\n" +
            "  * Print biasa: 1 foto per halaman, pas halaman atau isi penuh, margin, nama file.\r\n" +
            "  * Ukuran foto: pas foto 2x3 / 3x4 / 4x6, 2R-10R atau kustom; disusun otomatis\r\n" +
            "    sebanyak mungkin per kertas, jumlah per foto / penuhi halaman, garis potong.\r\n" +
            "  * Putar otomatis, hitam putih (hemat tinta). Print banyak foto sekaligus dari browser.\r\n" +
            "\r\n" +
            "v1.0.9 (22-11-2026)\r\n" +
            "- Fitur Hapus Objek berbasis AI (Stability AI) dihapus sesuai permintaan: tidak ada lagi\r\n" +
            "  koneksi internet, API key, maupun biaya kredit. API key lama dihapus otomatis dari komputer.\r\n" +
            "- Hapus Objek (E) tetap ada dalam mode offline untuk noda/objek kecil.\r\n" +
            "\r\n" +
            "v1.0.8 (22-11-2026)\r\n" +
            "- Perbaikan: Hapus Objek AI gagal 'Could not create SSL/TLS secure channel'.\r\n" +
            "  Sekarang memakai TLS 1.2/1.3 dengan enkripsi kuat (Windows 7 - 11).\r\n" +
            "- Pengaturan Screenshot: pilih folder simpan, format PNG/JPG, salin ke clipboard (ya/tidak),\r\n" +
            "  langsung buka editor (ya/tidak). Ada di menu Alat dan menu ikon tray.\r\n" +
            "\r\n" +
            "v1.0.7 (22-11-2026)\r\n" +
            "- Hapus Objek: tampil sisa kredit Stability AI + perkiraan sisa kali hapus (dicek otomatis,\r\n" +
            "  tidak memotong kredit), peringatan bila hampir habis.\r\n" +
            "- Catatan pemakaian AI bulan ini & total (jumlah hapus, kredit, perkiraan biaya $).\r\n" +
            "\r\n" +
            "v1.0.6 (22-11-2026)\r\n" +
            "- Hapus Objek AI (E): coret objek dengan kuas, AI Stability menghapus & mengisi latar secara natural.\r\n" +
            "  Resolusi asli dipertahankan: hanya area coretan yang diganti. Bisa di-undo.\r\n" +
            "- Hapus Cepat (offline, tanpa internet) untuk noda/objek kecil.\r\n" +
            "- Pengaturan AI: API key Stability terenkripsi (DPAPI) dengan tombol lihat/sembunyi, cek saldo kredit.\r\n" +
            "\r\n" +
            "v1.0.5 (22-11-2026)\r\n" +
            "- Print Screen langsung ke GaleriPro: PrtScn = layar penuh, Alt+PrtScn = jendela aktif,\r\n" +
            "  Ctrl+PrtScn = pilih area. Hasil disimpan ke Gambar\\GaleriPro Screenshot, disalin ke clipboard\r\n" +
            "  dan langsung terbuka di editor. Berjalan di tray, ikut start bersama Windows (bisa dimatikan).\r\n" +
            "- Alat Teks di editor (T): klik di foto, atur font, ukuran, warna, tebal/miring, garis tepi,\r\n" +
            "  kotak latar; teks bisa digeser sebelum diterapkan; bisa di-undo.\r\n" +
            "- Tempel gambar dari clipboard (Ctrl+V) langsung jadi file & dibuka di editor.\r\n" +
            "- Filmstrip sekarang tombol B (T dipakai untuk Teks).\r\n" +
            "\r\n" +
            "v1.0.4 (22-11-2026)\r\n" +
            "- Ikon file JPG/PNG/BMP/GIF/TIF didesain ulang: tulisan jenis file jauh lebih besar,\r\n" +
            "  latar halaman berwarna lembut sesuai jenis file (bukan putih).\r\n" +
            "- Label jenis file di thumbnail sedikit lebih besar.\r\n" +
            "\r\n" +
            "v1.0.3 (21-11-2026)\r\n" +
            "- Ikon file per jenis seperti ACDSee: JPG (biru), PNG (hijau), BMP (ungu), GIF (oranye), TIF (merah)\r\n" +
            "  tampil di Explorer, Desktop dan dialog file.\r\n" +
            "- Label jenis file di pojok thumbnail browser dan filmstrip.\r\n" +
            "- Satu ProgID per jenis file dengan nama tipe (Gambar JPEG/PNG/...) di kolom Type Explorer.\r\n" +
            "- Installer menyegarkan cache ikon Windows otomatis.\r\n" +
            "\r\n" +
            "v1.0.2 (21-11-2026)\r\n" +
            "- Tampilan viewer dirombak: toolbar ikon, filmstrip thumbnail di bawah (T),\r\n" +
            "  status bar (nama, dimensi, ukuran, tanggal, rating, posisi, zoom),\r\n" +
            "  tombol panah bulat di tepi kiri/kanan, bayangan foto, latar kotak-kotak untuk PNG transparan.\r\n" +
            "- Tombol Info (I) menampilkan detail EXIF; slideshow & jeda digabung di satu tombol.\r\n" +
            "- Toolbar jendela utama memakai ikon; title bar gelap di Windows 10/11.\r\n" +
            "\r\n" +
            "v1.0.1 (21-11-2026)\r\n" +
            "- Asosiasi file: GaleriPro bisa langsung jadi aplikasi foto default.\r\n" +
            "  Windows 7: otomatis. Windows 8/10/11: halaman Default Apps dibuka langsung ke GaleriPro.\r\n" +
            "- Menu Alat > 'Jadikan aplikasi foto default' + opsi di installer.\r\n" +
            "- Terdaftar resmi di Default Programs Windows (Capabilities/RegisteredApplications).\r\n" +
            "- Installer satu file (Inno Setup) sudah membawa .NET Framework 4.8 (dipasang hanya bila belum ada).\r\n" +
            "- Build 32-bit (x86): jalan di Windows 32-bit dan 64-bit.\r\n" +
            "- Uninstall mengembalikan asosiasi file seperti semula.\r\n" +
            "\r\n" +
            "v1.0.0 (21-11-2026)\r\n" +
            "- Rilis pertama GaleriPro (mirip ACDSee), jalan di Windows 7 SP1 s/d 11.\r\n" +
            "- Browser folder + thumbnail (ukuran 96-256), tampilan Detail, urut nama/tanggal/ukuran/tipe.\r\n" +
            "- Panel pratinjau + info EXIF (kamera, tanggal ambil, ISO, aperture, shutter, focal).\r\n" +
            "- Viewer: zoom, geser, layar penuh, slideshow, putar/balik, crop, ubah ukuran,\r\n" +
            "  kecerahan/kontras/saturasi, grayscale, sepia, negatif, undo, simpan/simpan sebagai.\r\n" +
            "- Rating bintang 0-5, label warna, tag, filter & cari berdasarkan nama/tag/rating.\r\n" +
            "- Batch: ganti nama berpola, ubah ukuran, konversi format, putar.\r\n" +
            "- Salin/pindah/ganti nama/hapus ke Recycle Bin, drag & drop, jadikan wallpaper.\r\n" +
            "- Folder favorit, riwayat Kembali/Naik, daftar ke menu 'Open with' Windows.\r\n" +
            "- Folder Demo Foto berisi contoh foto, rating dan tag.\r\n" +
            "- Keamanan: offline total (tanpa internet), file tidak dikunci saat dilihat,\r\n" +
            "  simpan aman via file sementara, konfirmasi sebelum hapus/timpa, gambar rusak tidak bikin crash.\r\n";
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                MessageBox.Show("Terjadi kesalahan:\r\n" + e.Exception.Message, AppInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                MessageBox.Show("Kesalahan fatal:\r\n" + (ex != null ? ex.Message : "tidak diketahui"), AppInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            Db.Init();
            // v1.0.9: fitur AI dihapus - bersihkan API key & catatan lama
            try
            {
                if (Db.GetSettingFresh("StabilityKey", "").Length > 0 || Db.GetSettingFresh("AiUseTotal", "").Length > 0)
                {
                    Db.SetSetting("StabilityKey", ""); Db.SetSetting("AiUseMonth", ""); Db.SetSetting("AiUseCount", ""); Db.SetSetting("AiUseTotal", "");
                    Db.SaveSettings();
                }
            }
            catch { }

            if (args.Length > 0 && args[0] == "/tray")
            {
                // mode latar: ikon tray + tombol Print Screen
                TrayManager.RunTray();
                return;
            }
            if (args.Length > 0 && (args[0] == "/register" || args[0] == "/unregister" || args[0] == "/setdefault" ||
                                    args[0] == "/tray-enable" || args[0] == "/tray-disable" || args[0] == "/tray-stop"))
            {
                try
                {
                    if (args[0] == "/register") ShellUtil.RegisterOpenWith();
                    else if (args[0] == "/unregister") { TrayManager.Disable(true); ShellUtil.UnregisterOpenWith(); Thread.Sleep(800); }
                    else if (args[0] == "/tray-enable") TrayManager.Enable();
                    else if (args[0] == "/tray-disable") TrayManager.Disable(true);
                    else if (args[0] == "/tray-stop") TrayManager.StopTray();
                    else ShellUtil.SetDefault(null, true);
                }
                catch { }
                return;
            }
            // pastikan mode Print Screen hidup bila diaktifkan (mis. setelah update)
            try { if (TrayManager.Enabled && !TrayManager.IsRunning) System.Diagnostics.Process.Start(Application.ExecutablePath, "/tray"); } catch { }

            string startPath = args.Length > 0 ? args[0] : null;

            // v1.2.3: gambar dari Explorer -> satu jendela viewer saja.
            // Bila GaleriPro sudah terbuka, gambar dikirim ke jendela itu (tidak membuka jendela baru).
            string openFile = null;
            if (startPath != null)
            {
                try
                {
                    string full = Path.GetFullPath(startPath.Trim('"'));
                    if (File.Exists(full)) openFile = full;
                }
                catch { }
            }
            bool first = SingleInstance.TryClaim();
            if (openFile != null && !first && SingleInstance.Send(openFile)) return;
            if (first) SingleInstance.StartServer();
            if (openFile != null) { SingleInstance.RunViewer(openFile); return; }

            Application.Run(new MainForm(startPath));
        }
    }
}
