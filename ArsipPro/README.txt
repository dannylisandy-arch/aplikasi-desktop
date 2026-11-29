==========================================================================
 ArsipPro v1.2.0  -  Aplikasi kompres & ekstrak ZIP, RAR, 7Z (Windows)
 Credit to Danny Lisandy
==========================================================================

Mirip WinRAR / 7-Zip. Jalan di Windows 7 SP1, 8, 8.1, 10, 11 (32 & 64-bit).


1. ISI PAKET
------------
  1-AMBIL-KOMPONEN.bat   Unduh 7-Zip 26.06 (32-bit) + .NET Framework 4.8 offline
  2-BUILD.bat            Kompilasi ArsipPro.exe (tanpa Visual Studio)
  3-BUAT-INSTALLER.bat   Buat file Setup lengkap (Inno Setup 6)
  installer.iss          Skrip installer
  src\                   Kode program (C#, .NET Framework 4)
  tools\                 Skrip PowerShell pengunduh komponen
  demo\                  Data demo (contoh file & arsip)
  app.ico, app.manifest, ArsipPro.exe.config
  README.txt, CHANGELOG.txt


2. KEBUTUHAN (untuk MEMBUAT Setup, cukup sekali di komputer Anda)
-----------------------------------------------------------------
  - Windows 7 SP1 atau lebih baru.
  - .NET Framework 4.8 (Windows 10/11 sudah ada; Win7: pasang
    redist\ndp48-x86-x64-allos-enu.exe setelah langkah 1).
  - Inno Setup 6 (gratis): https://jrsoftware.org/isdl.php
    Di Windows 7 pakai Inno Setup 6.2.2 bila versi terbaru tidak mau jalan.
  - Internet untuk langkah 1.

  Komputer KLIEN tidak perlu apa-apa: cukup 1 file Setup
  (7-Zip dan .NET 4.8 sudah ikut di dalamnya).


3. LANGKAH BUILD & BUAT SETUP (step by step)
--------------------------------------------
  1) Ekstrak ZIP ini, misalnya ke D:\ArsipPro
  2) Klik dua kali 1-AMBIL-KOMPONEN.bat
       - mengunduh 7-Zip dari GitHub resmi (ip7z/7zip) dan mencocokkan SHA-256
       - mengunduh .NET 4.8 offline dari Microsoft dan cek tanda tangan digital
       - tunggu sampai muncul [OK]
  3) Klik dua kali 2-BUILD.bat
       - hasil versi portable: dist\ArsipPro\ArsipPro.exe
       - bila error, foto/salin tampilan error dan kirim ke Claude
  4) Klik dua kali 3-BUAT-INSTALLER.bat
       - hasil: installer-output\ArsipPro-Setup-v1.2.0.exe
  5) Bagikan file Setup itu ke klien.


4. INSTALASI DI KOMPUTER KLIEN
------------------------------
  1) Jalankan ArsipPro-Setup-v1.2.0.exe (klik Yes bila diminta izin admin).
  2) Pilih opsi (default sudah dicentang):
       [x] Pasang menu klik kanan Explorer
       [x] Jadikan ArsipPro default untuk ZIP, RAR, 7Z ...
       [ ] Ikon Desktop
  3) Bila .NET 4.8 belum ada, Setup memasangnya otomatis (beberapa menit).
     Bila diminta restart, restart lalu selesai.
  4) Aplikasi terpasang di C:\Program Files\ArsipPro


5. CARA UPDATE KE VERSI BARU
----------------------------
  - Klien: jalankan Setup versi baru, langsung terpasang menimpa versi lama
    (pengaturan tetap tersimpan).
  - Kode: ekstrak ZIP versi baru dan timpa folder ArsipPro lama
    (folder 7zip\ dan redist\ yang sudah diunduh tetap terpakai), lalu
    jalankan 2-BUILD.bat dan 3-BUAT-INSTALLER.bat.


6. JADIKAN DEFAULT (buka .zip/.rar dengan klik dua kali)
-------------------------------------------------------
  Windows 7  : otomatis oleh Setup (opsi "Jadikan default"), atau dari
               aplikasi: menu Alat > Jadikan ArsipPro aplikasi default.
  Windows 8/10/11 : Windows tidak mengizinkan aplikasi mengubah default
               sendiri. Setup/aplikasi membuka Pengaturan > Default apps,
               lalu pilih ArsipPro untuk .zip, .rar, .7z.
               Cara cepat: klik kanan file .zip > Open with > Choose another
               app > ArsipPro > centang "Always use this app".
  Saat uninstall, default lama dikembalikan (Windows 7).


7. FITUR
--------
  Buka & ekstrak : ZIP, RAR/RAR5, 7Z, TAR, GZ/TGZ, BZ2, XZ, ISO, CAB, ARJ,
                   LZH, WIM, Z, DMG, JAR/APK, arsip pecahan (.001, .part1.rar)
  Buat arsip     : ZIP, 7Z, TAR, TAR.GZ, TAR.XZ, TAR.BZ2
                   RAR -> hanya bila WinRAR resmi terpasang (format RAR milik
                   RARLAB; pembuatannya memakai Rar.exe bawaan WinRAR).
                   Membuka/ekstrak RAR tidak perlu WinRAR.
  Password       : ZIP AES-256, 7Z AES-256 + enkripsi nama file, RAR
  File sudah ada saat ekstrak:
                   muncul pilihan Timpa / Lewati (simpan file lama) / Ganti nama
                   (simpan keduanya), per file atau "semua", plus "Timpa hanya
                   yang lebih baru". Bawaan untuk Ekstrak di sini & klik kanan
                   diatur di Alat > Pengaturan.
  Password tersimpan:
                   simpan password yang sering dipakai (menu Alat >
                   Password tersimpan, Ctrl+P). Saat membuka arsip berpassword
                   ArsipPro mencoba password tersimpan otomatis (maks. 50,
                   yang terakhir dipakai lebih dulu); bila belum cocok, pilih
                   dari daftar atau ketik baru + centang "Simpan password ini".
                   Tombol "Tersimpan..." juga ada di dialog Ekstrak & Buat arsip.
  Pecah volume   : 10 MB, 100 MB, 700 MB (CD), 4 GB (FAT32), DVD, atau ketik
  Kompresi       : Simpan, Tercepat, Cepat, Normal, Maksimum, Ultra
  Kelola isi     : tambah file (juga ke subfolder aktif), hapus, ganti nama
                   (ZIP, 7Z, TAR, WIM). RAR/ISO/GZ hanya-baca -> pakai Konversi.
  Lainnya        : tes arsip, info arsip, checksum CRC32 + SHA-256, konversi
                   format (mis. RAR ke ZIP), self-extract .exe (7Z),
                   lihat file langsung, buka arsip di dalam arsip, cari file,
                   drag & drop masuk dan keluar, file terakhir,
                   tema gelap/terang, menu klik kanan Explorer.
  Klik kanan Explorer:
                   File arsip : Ekstrak di sini / Ekstrak ke folder sendiri /
                                Ekstrak ke...
                   File/folder: Tambah ke arsip... (banyak file sekaligus
                                digabung jadi 1 arsip), Kompres jadi ZIP


8. PINTASAN KEYBOARD (lengkap di F1)
-----------------------------------
  Ctrl+N baru | Ctrl+O buka | Ctrl+W tutup | Alt+A tambah | Alt+E ekstrak ke
  Alt+W ekstrak di sini | Alt+T tes | Del hapus | F2 ganti nama | Enter buka
  Backspace naik folder | Ctrl+A pilih semua | Ctrl+F cari | Ctrl+I info
  F5 muat ulang | Ctrl+T tema | Ctrl+P password tersimpan | F1 bantuan


9. DATA DEMO
------------
  - Folder demo\ (ikut terpasang di C:\Program Files\ArsipPro\demo):
      Contoh-Arsip.zip, Contoh-Password.zip (password: demo123), Contoh.tar.gz
  - Demo lengkap dari aplikasi: menu Alat > Buat data demo
      -> Documents\ArsipPro-Demo berisi ZIP, 7Z, 7Z berpassword (demo123,
         nama file terenkripsi), ZIP AES-256 (demo123), arsip pecahan 1 MB,
         TAR.GZ, dan RAR (bila WinRAR terpasang).
  - Hapus demo: hapus folder Documents\ArsipPro-Demo.


10. CARA MANUAL BILA UNDUH KOMPONEN GAGAL
----------------------------------------
  7-Zip:
    a) Unduh 7z2606.exe (32-bit) dari https://www.7-zip.org
    b) Pasang di komputer Anda, lalu salin dari C:\Program Files (x86)\7-Zip
       (atau C:\Program Files\7-Zip) file: 7z.exe, 7z.dll, 7z.sfx,
       7zCon.sfx, License.txt ke folder 7zip\ di paket ini.
       (1-AMBIL-KOMPONEN.bat juga otomatis memakai 7-Zip yang sudah terpasang.)
    Catatan: 7-Zip 64-bit tidak jalan di Windows 32-bit; pakai yang 32-bit
    supaya Setup jalan di semua Windows.
  .NET 4.8:
    Unduh https://go.microsoft.com/fwlink/?linkid=2088631 dan simpan sebagai
    redist\ndp48-x86-x64-allos-enu.exe


11. LOKASI PENGATURAN
--------------------
  %AppData%\ArsipPro\settings.ini   (tema, folder ekstrak terakhir, riwayat)
  %AppData%\ArsipPro\passwords.dat  (password tersimpan, terenkripsi)
  File sementara: %TEMP%\ArsipPro_<angka>  (dihapus otomatis saat keluar)


12. KEAMANAN
------------
  - Komponen diunduh dari sumber resmi dan diverifikasi: 7-Zip dengan SHA-256
    yang ditetapkan di skrip; .NET 4.8 dengan tanda tangan digital
    Microsoft Corporation. Gagal verifikasi = file dihapus & dibatalkan.
  - Aplikasi berjalan sebagai pengguna biasa (asInvoker), tidak perlu admin,
    tidak mengirim data apa pun ke internet.
  - Ekstrak aman: 7-Zip menolak path berbahaya (../, path absolut) dan
    tidak mengikuti symlink ke luar folder tujuan; tanda "file dari internet"
    (Mark of the Web) ikut ditempel ke file hasil ekstrak (-snz).
  - Membuka file .exe/.bat/.js/.vbs/.ps1/.lnk dll dari arsip selalu meminta
    konfirmasi lebih dulu.
  - Nama file dikirim ke 7-Zip lewat file daftar UTF-8 (bukan disusun di
    command line) supaya nama aneh tidak bisa menyisipkan perintah.
  - Validasi input: nama file saat ganti nama, ukuran pecahan (1-1.000.000
    MB), arsip tidak boleh dimasukkan ke dirinya sendiri, batas 5000 item
    per kiriman dari Explorer.
  - Password tersimpan ada di %AppData%\ArsipPro\passwords.dat, dienkripsi
    Windows DPAPI (akun pengguna): file itu tidak bisa dibuka di komputer
    lain atau akun Windows lain. Password baru disimpan hanya bila terbukti
    benar. Daftar tampil tersamar (mis. d*****3) kecuali dicentang
    "Tampilkan password". Coba-otomatis bisa dimatikan.
  - Selama proses berjalan password diteruskan ke 7z.exe sebagai argumen
    (sama seperti 7-Zip/WinRAR).
  - Hapus file asli / arsip setelah proses selalu ke Recycle Bin.
  - Data pada pipe antar-proses (menu klik kanan banyak file) hanya diterima
    bila berupa path file/folder yang benar-benar ada.


13. LISENSI KOMPONEN PIHAK KETIGA
--------------------------------
  7-Zip (c) Igor Pavlov - GNU LGPL + batasan unRAR (kode unRAR hanya boleh
  untuk membuka RAR, bukan membuat). Lisensi lengkap: 7zip\License.txt
  .NET Framework 4.8 - Microsoft, boleh didistribusikan ulang.
  WinRAR/Rar.exe TIDAK ikut dibundel (berbayar); dipakai hanya bila sudah
  terpasang & berlisensi di komputer pengguna.


14. CATATAN KHUSUS WINDOWS 7
---------------------------
  - Wajib Service Pack 1. Cek: klik kanan Computer > Properties.
  - Bila pemasangan .NET 4.8 gagal: jalankan Windows Update (terutama update
    sertifikat root & KB4474419/KB4490628), lalu ulangi Setup.
  - Versi portable (dist\ArsipPro) TIDAK membawa .NET: di Win7 tanpa .NET 4.x
    pakai versi Setup.


15. VERSI PORTABLE
-----------------
  Folder dist\ArsipPro bisa disalin ke flashdisk dan dijalankan langsung
  (butuh .NET 4.x sudah ada di komputer). Menu klik kanan & default bisa
  dipasang dari menu Alat (untuk pengguna itu saja, tanpa admin).

--------------------------------------------------------------------------
 ArsipPro v1.2.0 - Credit to Danny Lisandy
--------------------------------------------------------------------------
