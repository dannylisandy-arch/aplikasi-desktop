MediaPro Player v1.0.13
======================
Media player mirip GOM / KMPlayer untuk Windows 7 SP1, 8, 8.1, 10 dan 11.
Credit to Danny Lisandy


CARA PALING CEPAT (CUKUP 1 KLIK)
--------------------------------
1. Ekstrak MediaPro-v1.0.13.zip (di mana saja, mis. Downloads).
2. Buka folder MediaPro, dobel-klik  BUAT-INSTALLER.bat
3. Tunggu sampai muncul "SELESAI!". Folder installer-output terbuka otomatis
   berisi  MediaPro-Setup-v1.0.13.exe  -> itu yang dibagikan ke klien.

Semua langkah dikerjakan otomatis oleh BUAT-INSTALLER.bat:
- Komponen VLC (mesin pemutar) dan .NET Framework 4.8 dicari sendiri, berurutan:
  cache di komputer ini -> folder MediaPro versi lama di sekitarnya (mis.
  Downloads\MediaPro-v1.0.2\MediaPro) -> VLC yang terpasang -> unduh resmi.
  Unduhan hanya terjadi SEKALI; setelah itu disimpan di
  %LOCALAPPDATA%\MediaPro-Build sehingga versi-versi berikutnya langsung jadi
  tanpa unduh dan tanpa salin folder vlc/redist manual.
- Compile MediaPro.exe (pakai .NET bawaan Windows, tanpa Visual Studio).
- Membuat installer (butuh Inno Setup 6; bila belum ada, halaman download
  dibuka otomatis - install, lalu dobel-klik BUAT-INSTALLER.bat lagi).


ISI PAKET
---------
MediaPro\
  BUAT-INSTALLER.bat     SATU-SATUNYA file yang perlu dijalankan
  installer.iss          Skrip installer (Inno Setup 6)
  src\                   Source code C#
  demo\                  Contoh video, musik, subtitle dan playlist (data demo)
  icons\                 Ikon per jenis file (MP4, MKV, MP3, ...) seperti GOM
  tools\komponen.ps1     Penyiapan komponen otomatis + verifikasi keamanan
  app.ico, app.manifest, MediaPro.exe.config, README.txt, CHANGELOG.txt
Folder yang dibuat otomatis: vlc\, redist\, dist\MediaPro\ (portable),
installer-output\ (Setup).


YANG DIBUTUHKAN (KOMPUTER BUILD)
--------------------------------
- Windows 7 SP1 s.d. 11 dengan .NET Framework 4.x (Windows 8/10/11 sudah ada).
- Internet hanya untuk build pertama kali (unduh komponen sekali saja).
- Inno Setup 6 (gratis): https://jrsoftware.org/isdl.php
Komputer KLIEN tidak perlu install apa-apa: cukup jalankan Setup.


YANG TERJADI DI KOMPUTER KLIEN SAAT SETUP
-----------------------------------------
   - bila belum punya .NET 4.x (umumnya Windows 7), .NET Framework 4.8
     otomatis dipasang dulu (beberapa menit, kadang diminta restart);
     Windows 8/10/11 sudah punya .NET sehingga langkah ini dilewati,
   - terpasang ke C:\Program Files\MediaPro, ikon Desktop + Start Menu,
   - opsi "Jadikan MediaPro pemutar default" (tercentang):
       Windows 7      : langsung jadi default, file video & musik dobel-klik
                        otomatis terbuka di MediaPro.
       Windows 8/10/11: Windows MELARANG aplikasi apa pun mengubah default
                        sendiri (aturan Microsoft, juga berlaku untuk VLC/KMP).
                        MediaPro didaftarkan resmi dan halaman Default Apps
                        langsung dibuka; klien tinggal pilih MediaPro Player.
   - setiap jenis file tampil dengan ikon MediaPro berlabel formatnya
     (MP4, MKV, AVI, MP3, FLAC, M3U8, dst.) begitu MediaPro jadi default,
   - MediaPro muncul di "Open with" untuk file video & musik,
   - klik kanan folder > "Putar dengan MediaPro".

Tanpa installer (portable): salin seluruh folder dist\MediaPro ke komputer
tujuan lalu jalankan MediaPro.exe. Versi portable TIDAK membawa .NET; di Windows 7
tanpa .NET 4.x jalankan dulu redist\ndp48-x86-x64-allos-enu.exe.

Catatan Windows 7: .NET 4.8 butuh Windows 7 SP1. Bila pemasangan .NET gagal
karena sertifikat, jalankan Windows Update (update sertifikat root Microsoft)
lalu ulangi Setup.

Ikon jenis file belum berubah? Windows menyimpan cache ikon. Restart Explorer
(Task Manager > Windows Explorer > Restart) atau logout/login sekali.
Di Windows 10/11 ikon MediaPro baru tampil setelah MediaPro dipilih sebagai default.

Menjadikan MediaPro pemutar default (kapan saja, juga versi portable):
- Di MediaPro: menu Bantuan > Jadikan pemutar default...
  Windows 7 langsung diterapkan; Windows 8/10/11 membuka halaman Default Apps.
- Windows 10: Settings > Apps > Default apps > Video player / Music player >
  MediaPro Player.
- Windows 11: Settings > Apps > Default apps > MediaPro Player > Set default.
- Uninstall mengembalikan pemutar default sebelumnya (Windows 7).


UPDATE KE VERSI BARU
--------------------
- Membuat Setup versi baru: ekstrak ZIP baru di mana saja, dobel-klik
  BUAT-INSTALLER.bat. Komponen otomatis diambil dari cache, tidak perlu
  menyalin folder vlc / redist dan tidak unduh ulang.
- Klien: jalankan Setup versi baru, otomatis menimpa versi lama (pengaturan,
  playlist terakhir dan posisi lanjut tetap tersimpan).
- Portable: salin folder dist\MediaPro baru menimpa folder lama.


DATA DEMO
---------
Folder demo (ikut terpasang, juga ada di Start Menu "Contoh video demo"):
- Demo 1 - Pola Warna.mp4 + .srt   subtitle termuat otomatis (nama file sama)
- Demo 2 - Dua Bahasa.mkv          2 trek audio + 2 subtitle (coba menu Audio /
                                   Subtitle, atau tombol L)
- Demo 3 - Musik.mp3               mode musik + visualisasi spektrum
- Demo Playlist.m3u8               ketiganya sekaligus sebagai playlist
Menghapus data demo: cukup hapus folder demo (tidak memengaruhi aplikasi).
Aplikasi pemutar ini tidak memakai login/akun, jadi tidak ada akun bawaan.


FITUR UTAMA
-----------
- Memutar hampir semua format tanpa install codec (MKV, MP4, AVI, FLV, WMV, MOV,
  TS, VOB, WEBM, 3GP, RMVB, MP3, FLAC, AAC, WAV, OGG, OPUS, WMA, APE, dll).
- Buka file, folder (subfolder ikut), URL / stream, seret-lepas file & subtitle.
- Playlist (acak, ulangi satu/semua, naik/turun, simpan/muat M3U8, dipulihkan
  saat aplikasi dibuka lagi).
- Lanjut otomatis ke episode berikutnya: buka 1 file (mis. "Naruto Episode 01")
  -> hanya file dengan JUDUL YANG SAMA di folder itu yang masuk playlist
  (Naruto Episode 02, 03 ... ; S01E01, S01E02 ; Part 1, Part 2), urut nama alami
  (Episode 2 sebelum Episode 10). Video lain di folder tidak ikut. Tag seperti
  [Grup], (1080p), x264, WEB-DL diabaikan. Film tunggal tanpa nomor episode
  diputar sendiri. Atur di menu Playlist > "Buka 1 file: lanjut otomatis...".
- Lanjutkan dari posisi terakhir (per file), file terakhir.
- Subtitle otomatis, muat file, pilih trek, sinkron +/-.
- Trek audio, audio eksternal, sinkron audio, equalizer, kanal kiri/kanan,
  volume sampai 200%. Volume selalu sesuai slider (tidak naik turun sendiri),
  kurva slider rata (50% = setengah keras). Output audio memakai DirectSound,
  jadi volume MediaPro tidak mengubah slider aplikasi di mixer volume Windows.
- Paksa stereo (menu Audio > Paksa stereo, aktif bawaan): suara film 5.1/7.1
  digabung ke 2 speaker/headset sehingga dialog (kanal tengah) tetap terdengar
  jelas, walau driver melaporkan speaker 5.1/7.1. Matikan hanya bila memakai
  speaker 5.1 sungguhan.
- Normalisasi volume (menu Audio > Normalisasi volume, aktif bawaan): dialog
  pelan diangkat +12 dB, suara keras (ledakan, musik, iklan) diredam, beda
  keras antar file jadi lebih kecil. Matikan bila ingin suara asli tanpa
  pengolahan (mis. musik HiFi).
  Saat diubah, mesin pemutar dimuat ulang sebentar lalu video lanjut dari
  posisi yang sama.
  Catatan: volume di atas 100% adalah penguat (150% = +6 dB, 200% = +12 dB/4x).
  Bila suara sumber sudah keras, penguat tinggi tetap bisa membuat suara pecah;
  untuk pemakaian biasa cukup 100% dengan normalisasi aktif.
- Rasio aspek, crop, zoom, deinterlace, penyesuaian warna, screenshot (disimpan
  di Pictures\MediaPro), maju per frame, kecepatan 0.25x-4x, ulang A-B.
- Layar penuh (kontrol muncul saat mouse ke bawah), selalu di atas, OSD.
- Layar tidak mati / sleep selama video diputar.
- Tetap responsif walau disk sibuk (sedang download / antivirus memindai):
  mesin VLC disiapkan di latar belakang, buka/stop file di thread terpisah.
  Catatan: file yang MASIH diunduh bisa tersendat; putar setelah download selesai.


PINTASAN KEYBOARD
-----------------
Spasi / klik video     Putar / Jeda
Enter / dobel-klik     Layar penuh (Esc untuk keluar)
Kiri / Kanan           Mundur / Maju 5 detik
Ctrl + Kiri / Kanan    Mundur / Maju 30 detik
Shift + Kiri / Kanan   Mundur / Maju 1 menit
Atas / Bawah / Roda    Volume naik / turun
M                      Bisu
Page Up / Page Down    File sebelumnya / berikutnya
C / X / Z              Lebih cepat / lebih lambat / normal
F                      Maju 1 frame
A                      Ganti rasio aspek
< / >  (koma/titik)    Subtitle lebih awal / lebih lambat 0.5 dtk
Ctrl + < / >           Audio lebih awal / lebih lambat 0.1 dtk
L                      Ganti trek subtitle
Ctrl + L               Tampil / sembunyi playlist
Ctrl + E               Screenshot
Ctrl + G               Lompat ke waktu
[ / ] / \              Set titik A / titik B / hapus ulang A-B
Home                   Putar dari awal
Ctrl + O / Ctrl + U    Buka file / buka URL
Ctrl + F               Buka folder
Delete (di playlist)   Hapus item terpilih
F1                     Daftar pintasan ini
Ctrl + T               Selalu di atas
S                      Stop


BILA PENYIAPAN KOMPONEN GAGAL (MIS. TANPA INTERNET)
-------------------------------------------------
Cara manual VLC:
1. Download "VLC 3.0.x untuk Windows 32-bit, versi ZIP/7z" dari
   https://www.videolan.org/vlc/download-windows.html (pilih Win32),
   atau install VLC 32-bit biasa (otomatis terdeteksi).
2. Buat folder "vlc" di dalam folder MediaPro (sejajar BUAT-INSTALLER.bat).
3. Salin dari folder VLC: libvlc.dll, libvlccore.dll, dan folder plugins.
4. Dobel-klik BUAT-INSTALLER.bat lagi.
Catatan: WAJIB versi 32-bit (win32) dan versi 3.0.x. VLC 64-bit ditolak otomatis.
Cara manual .NET: taruh ndp48-x86-x64-allos-enu.exe (dari situs Microsoft)
di folder redist, lalu jalankan BUAT-INSTALLER.bat lagi.
Reset cache: hapus folder %LOCALAPPDATA%\MediaPro-Build


PENGATURAN & DATA
-----------------
Pengaturan, file terakhir, posisi lanjut dan playlist terakhir disimpan di
%AppData%\MediaPro (per pengguna Windows). Hapus folder itu untuk reset.


KEAMANAN
--------
- Aplikasi tidak mengirim data ke internet; koneksi hanya terjadi bila Anda
  membuka URL/stream sendiri.
- URL hanya menerima http, https, rtsp, rtmp, mms, udp, rtp, ftp.
- Playlist M3U/PLS hanya memuat file media yang benar-benar ada atau URL
  dengan skema di atas (maks 10.000 item, file playlist maks 20 MB).
- Berjalan sebagai pengguna biasa (asInvoker), tidak butuh hak admin.
- Installer hanya menambah "Open with", tidak merebut asosiasi file milik
  aplikasi lain.
- Download VLC diverifikasi SHA-256 dari server resmi VideoLAN; VLC dari cache/
  versi lama/terpasang dicek dulu: harus versi 3.x dan 32-bit.
- Installer .NET 4.8 hanya dipakai bila tanda tangan digital Microsoft valid,
  dan hanya dipasang bila komputer belum punya .NET 4.x.


LISENSI KOMPONEN
----------------
libVLC (c) VideoLAN, lisensi LGPL 2.1 - file lisensinya ikut di folder vlc.


Credit to Danny Lisandy
