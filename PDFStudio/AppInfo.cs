namespace PDFStudio
{
    /// <summary>Informasi versi aplikasi. Naikkan Version setiap ada perubahan + tambah Changelog.</summary>
    internal static class AppInfo
    {
        public const string Name = "PDF Studio";
        public const string Version = "1.0.25";
        public const string Credit = "Credit to Danny Lisandy";


        public static string Title { get { return Name + " v" + Version; } }

        public const string Changelog =
@"v1.0.25 (26-12-2026)
- Gulir ke halaman berikutnya kini jalan dari semua cara: roda mouse walaupun baru saja mengklik daftar halaman di kiri (sering terjadi di Windows 7), panah dan jalur scrollbar, serta tombol panah bawah / atas dan Spasi setelah halaman diklik.

v1.0.24 (27-11-2026)
- Gulir dengan roda mouse kini berlanjut ke halaman berikutnya saat sampai di bawah halaman, dan kembali ke halaman sebelumnya saat di atas (sebelumnya berhenti di halaman 1).

v1.0.23 (23-11-2026)
- Ganti Teks banyak sekaligus: tarik kotak besar (mis. satu kolom atau beberapa baris tabel), muncul tabel Teks lama / Teks baru; ubah yang perlu saja, setiap tulisan diganti di posisinya masing-masing (angka rata kanan, ukuran, huruf, tebal & warna tetap sama).

v1.0.22 (23-11-2026)
- Ganti Teks: perkiraan ukuran huruf diperbaiki untuk tulisan yang banyak huruf kecilnya (mis. Pendapatan Lainnya sebelumnya jadi terlalu kecil). Garis dasar juga lebih tepat.

v1.0.21 (23-11-2026)
- Ganti Teks lebih pintar: teks lama otomatis terbaca dan terisi, ukuran huruf, jenis huruf (Arial/Times/Courier), tebal dan warna disamakan dengan aslinya, posisi garis dasar sejajar.
- Pilihan rata kiri/tengah/kanan (angka otomatis rata kanan supaya kolom tetap sejajar) dan pemisah ribuan otomatis (3000000 jadi 3,000,000).

v1.0.20 (23-11-2026)
- Gabung PDF: pratinjau halaman file yang dipilih langsung di jendela gabung (bisa geser halaman), jumlah file dan total halaman, tombol Urut Nama.
- Tombol Pratinjau Hasil: hasil gabungan dibuka sebagai tab baru untuk diperiksa dulu sebelum disimpan.

v1.0.19 (23-11-2026)
- Gabung PDF lewat klik kanan: di Explorer pilih beberapa file PDF > klik kanan > Gabungkan dengan PDF Studio (file langsung masuk daftar gabung, urut nama). Di dalam aplikasi: klik kanan halaman > Gabung dengan PDF Lain.

v1.0.18 (23-11-2026)
- Menu File > File Terakhir Dibuka: 10 file PDF terakhir yang dibuka atau disimpan, tekan angka 1-0 untuk membuka cepat. File yang sudah tidak ada ditandai abu-abu dan bisa dihapus dari riwayat. Ada pilihan Hapus Riwayat.

v1.0.17 (23-11-2026)
- Status bar menampilkan ukuran file sebelum dan sesudah diedit, misalnya Ukuran: 2,70 MB -> 2,61 MB (-3%). Setiap edit (hapus halaman, tambah teks, dll.) juga menampilkan perubahan ukurannya.

v1.0.16 (23-11-2026)
- Klik kanan di halaman: Tambah Teks di Sini, Ganti/Hapus Teks, Tambah Teks, Tanda Tangan (selain Hapus, Putar, Ekstrak, Properti).
- Klik kanan file PDF di Explorer > Edit dengan PDF Studio (tanpa harus menjadikan PDF Studio aplikasi default).

v1.0.15 (23-11-2026)
- Metadata: Aplikasi pembuat kini tertulis PDF Studio (sebelumnya PDFsharp), pembuat asli seperti Word / CamScanner tetap dipertahankan; tanggal Diubah terisi otomatis saat disimpan.

v1.0.14 (23-11-2026)
- Kompres mode baru Otomatis: halaman dokumen jadi hitam putih, halaman berisi foto otomatis jadi abu-abu bersih (foto tetap jelas, ukuran tetap kecil).
- Kolom Ukuran maksimal (MB): aplikasi otomatis mencari resolusi tertinggi yang masih muat di bawah batas, misalnya 2 MB.
- Pilihan kompres terakhir diingat selama aplikasi terbuka.

v1.0.13 (23-11-2026)
- Menu File > Properti Dokumen (Metadata), Ctrl+I, juga di menu klik kanan: lihat nama file, lokasi, ukuran, jumlah halaman, ukuran kertas, versi PDF, tanggal dibuat/diubah, aplikasi pembuat.
- Metadata judul, penulis, subjek dan kata kunci bisa diubah, atau dihapus semua untuk privasi.

v1.0.12 (22-11-2026)
- Klik kanan di thumbnail atau di halaman: Hapus Halaman Ini, Putar ke Kanan/Kiri, Ekstrak ke PDF Baru.
- Pilih beberapa halaman sekaligus di thumbnail (Ctrl+klik / Shift+klik) lalu klik kanan > Hapus, atau tekan tombol Delete.

v1.0.11 (22-11-2026)
- Ikon baru: kotak merah tanpa latar putih dengan tulisan PDF besar, jelas terbaca di Explorer, taskbar dan desktop.

v1.0.10 (21-11-2026)
- Ikon aplikasi PDF Studio (dokumen dengan pita biru bertuliskan PDF dan pena). File PDF di Explorer kini tampil dengan ikon ini, begitu juga jendela aplikasi, taskbar, shortcut dan installer.
- Tidak ada lagi kotak putih kecil di area tampilan saat belum ada PDF yang dibuka.
- Lebih sederhana: tanpa GitHub dan tanpa update otomatis. Versi baru cukup install Setup baru, otomatis menimpa versi lama (pengaturan tetap).

v1.0.9 (21-11-2026)
- Build & rilis OTOMATIS di GitHub (seperti MailPro): cukup unggah file ke repo pdfstudio, GitHub yang mem-build, membuat installer, dan menerbitkan update. Tidak perlu .NET SDK / Inno Setup / GitHub CLI di PC.

v1.0.8 (21-11-2026)
- build.bat: otomatis memilih dotnet.exe yang punya SDK (bukan hanya runtime), dan berhenti dengan jelas bila build gagal.

v1.0.7 (21-11-2026)
- Installer lengkap: .NET Framework 4.8, Visual C++ Runtime (x86/x64) dan data OCR Indonesia+Inggris ikut dibundel - klien cukup 1 file Setup, tidak perlu install apa pun terpisah.
- Installer Update ringan terpisah untuk update otomatis (tidak mengunduh ulang .NET).
- 1-AMBIL-KOMPONEN.bat: unduh komponen dengan verifikasi tanda tangan Microsoft dan hash GitHub.
- Windows 7: aplikasi PDF lama disimpan dan dikembalikan saat PDF Studio dihapus.

v1.0.6 (21-11-2026)
- Update otomatis seperti MailPro: saat dibuka, PDF Studio mengecek versi baru di GitHub Releases, menawarkan update, mengunduh, memeriksa SHA256, memasang, lalu membuka ulang.
- Menu Bantuan > Cek Update. Tulisan hijau di status bar bila ada versi baru.
- release.bat untuk menerbitkan versi baru ke GitHub dengan sekali klik.

v1.0.5 (21-11-2026)
- Installer PDFStudio-Setup.exe: pasang otomatis ke C:\Program Files\PDF Studio, shortcut Start Menu & Desktop, uninstall dari Control Panel.
- Installer bisa langsung menjadikan PDF Studio aplikasi PDF default, dan mengecek .NET Framework 4.8.

v1.0.4 (21-11-2026)
- PDF yang diklik dua kali kini masuk sebagai tab di jendela PDF Studio yang sudah terbuka (satu jendela saja).
- Menu Bantuan > Jadikan Aplikasi PDF Default (Win7 langsung; Win10/11 lewat jendela pilihan Windows).
- Menu Bantuan > Hapus PDF Studio dari Daftar Aplikasi PDF.

v1.0.3 (21-11-2026)
- Buka banyak PDF sekaligus dalam tab (seperti browser). Undo, zoom & halaman tersimpan per tab.
- Buka beberapa file sekaligus (Ctrl+O pilih banyak / seret banyak file).
- Tutup tab: Ctrl+W, klik tengah, atau klik kanan tab. Pindah tab: Ctrl+Tab.
- Gabung PDF otomatis mengisi file dari tab yang terbuka.

v1.0.2 (21-11-2026)
- build.bat: mencari .NET SDK langsung di folder instalasi (tidak hanya lewat PATH).

v1.0.1 (21-11-2026)
- Perbaikan build: penyisipan gambar (tanda tangan & hitam putih) memakai format PNG.

v1.0.0 (21-11-2026)
- Rilis pertama PDF Studio untuk Windows 7 SP1 sampai Windows 11.
- Baca PDF: thumbnail halaman, zoom, pas lebar, navigasi halaman, drag & drop file.
- Edit: tambah teks, tutup & ganti teks, tanda tangan (gambar tangan / dari file PNG/JPG), batalkan (undo).
- Halaman: putar, hapus, ekstrak.
- Alat: gabung PDF, pisah PDF, watermark teks.
- Kompres ringan (tanpa ubah kualitas) dan kompres kuat.
- Ubah ke abu-abu / hitam putih untuk mengecilkan ukuran file.
- Konversi: PDF ke Word (.docx), PDF ke gambar (PNG/JPG), gambar ke PDF.
- OCR bahasa Indonesia & Inggris: hasil PDF yang teksnya bisa dicari + file .txt.
- Keamanan: kunci PDF dengan password, hapus password (dengan tombol lihat/sembunyikan password).
- Cetak PDF.
- Data demo: menu File > Buka PDF Contoh.";
    }
}
