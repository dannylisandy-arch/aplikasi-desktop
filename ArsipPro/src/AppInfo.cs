using System;
using System.Reflection;

[assembly: AssemblyTitle("ArsipPro")]
[assembly: AssemblyDescription("ArsipPro - aplikasi kompres & ekstrak ZIP, RAR, 7Z. Credit to Danny Lisandy")]
[assembly: AssemblyCompany("Danny Lisandy")]
[assembly: AssemblyProduct("ArsipPro")]
[assembly: AssemblyCopyright("Credit to Danny Lisandy")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace ArsipPro
{
    public static class AppInfo
    {
        public const string Name = "ArsipPro";
        public const string Version = "1.2.0";
        public const string Credit = "Credit to Danny Lisandy";

        public static string TitleWithVersion
        {
            get { return Name + " v" + Version; }
        }

        public const string Changelog =
            "v1.2.0 (24-11-2026)\r\n" +
            "- BARU: bila file tujuan sudah ada saat ekstrak, muncul pilihan: Timpa, Lewati (simpan file lama), Ganti nama\r\n" +
            "  (simpan keduanya) - untuk satu file atau semua sekaligus, plus Timpa hanya yang lebih baru.\r\n" +
            "- Dialog konflik menampilkan ukuran & tanggal file lama vs file dari arsip.\r\n" +
            "- Ekstrak di sini / Ekstrak ke folder / menu klik kanan kini ikut bertanya (sebelumnya langsung ganti nama).\r\n" +
            "- Pengaturan: pilih perilaku bawaan ekstrak cepat (Tanyakan dulu / Timpa / Lewati / Ganti nama / Lebih baru).\r\n" +
            "\r\n" +
            "v1.1.1 (24-11-2026)\r\n" +
            "- Perbaikan error kompilasi (tanda kutip di teks changelog).\r\n\r\n" +
            "v1.1.0 (24-11-2026)\r\n" +
            "- BARU: daftar password tersimpan (terenkripsi Windows DPAPI, hanya bisa dibuka akun Windows yang sama).\r\n" +
            "- Saat membuka arsip berpassword: password tersimpan dicoba otomatis; bila belum cocok, pilih dari daftar.\r\n" +
            "- Centang \"Simpan password ini\" saat mengetik password (hanya disimpan bila password terbukti benar).\r\n" +
            "- Tombol \"Tersimpan...\" di dialog Ekstrak dan Buat arsip; opsi simpan password saat membuat arsip.\r\n" +
            "- Menu Alat > Password tersimpan (Ctrl+P): tambah, ubah, hapus, salin, tampilkan/sembunyikan, atur coba otomatis.\r\n" +
            "\r\n" +
            "v1.0.2 (24-11-2026)\r\n" +
            "- PERBAIKAN PENTING: buat arsip, tambah, hapus, ekstrak file terpilih dan data demo\r\n" +
            "  sempat gagal membaca daftar file (peringatan 'filename syntax is incorrect').\r\n" +
            "- Pesan peringatan/error kini menampilkan nama file yang bermasalah.\r\n\r\n" +
            "v1.0.1 (24-11-2026)\r\n" +
            "- Installer: hilangkan peringatan arsitektur x64 (tetap kompatibel Inno Setup 6.2.2 untuk Win7).\r\n\r\n" +
            "v1.0.0 (24-11-2026)\r\n" +
            "- Rilis pertama ArsipPro.\r\n" +
            "- Buka & ekstrak: ZIP, RAR (termasuk RAR5), 7Z, TAR, GZ, TGZ, BZ2, XZ, ISO, CAB, ARJ, LZH, WIM, Z, DMG, dll.\r\n" +
            "- Buat arsip: ZIP, 7Z, TAR, TAR.GZ, TAR.XZ, GZ; RAR bila WinRAR terpasang.\r\n" +
            "- Password (ZIP AES-256, 7Z AES-256 + enkripsi nama file), pecah volume, level kompresi.\r\n" +
            "- Tambah, hapus, ganti nama file di dalam arsip; tambah ke folder aktif.\r\n" +
            "- Tes integritas, info arsip, checksum CRC32/SHA-256, konversi format arsip.\r\n" +
            "- Arsip self-extract (SFX .exe) untuk 7Z.\r\n" +
            "- Drag & drop masuk/keluar, lihat file langsung, buka arsip di dalam arsip.\r\n" +
            "- Menu klik kanan Explorer: Ekstrak di sini, Ekstrak ke folder, Tambah ke arsip.\r\n" +
            "- Jadikan aplikasi default (Win7 langsung; Win8/10/11 lewat Pengaturan Windows).\r\n" +
            "- Tema gelap/terang, file terakhir, cari file, data demo, pintasan keyboard (F1).\r\n";

        public static string Shortcuts =
            "PINTASAN KEYBOARD ArsipPro\r\n\r\n" +
            "Ctrl+N        Buat arsip baru\r\n" +
            "Ctrl+O        Buka arsip\r\n" +
            "Ctrl+W        Tutup arsip\r\n" +
            "Alt+A         Tambah file ke arsip\r\n" +
            "Alt+E         Ekstrak (pilih folder)\r\n" +
            "Alt+W         Ekstrak di sini (di samping file arsip)\r\n" +
            "Alt+T         Tes arsip\r\n" +
            "Del           Hapus file terpilih dari arsip\r\n" +
            "F2            Ganti nama file di arsip\r\n" +
            "Enter         Buka folder / lihat file\r\n" +
            "Backspace     Naik satu folder\r\n" +
            "Ctrl+A        Pilih semua\r\n" +
            "Ctrl+F        Cari file\r\n" +
            "Ctrl+I        Info arsip\r\n" +
            "F5            Muat ulang isi arsip\r\n" +
            "Ctrl+T        Ganti tema gelap/terang\r\n" +
            "Ctrl+P        Password tersimpan\r\n" +
            "F1            Bantuan & pintasan\r\n\r\n" +
            "Tips: seret file arsip ke jendela untuk membuka; seret file biasa untuk\r\n" +
            "menambah ke arsip yang terbuka; seret file dari daftar ke Explorer untuk\r\n" +
            "mengekstrak file itu saja.";
    }
}
