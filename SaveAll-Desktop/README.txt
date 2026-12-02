SaveAll Desktop v1.2.17
Credit to Danny Lisandy
======================================================================

Aplikasi desktop Windows untuk mengunduh video, audio, file, torrent dan
link file hosting (Rapidgator, 1fichier, dll. lewat AllDebrid), mirip IDM.
Satu installer sudah membawa semua komponen: Python, yt-dlp, gallery-dl,
ffmpeg, aria2 (torrent) dan Deno. Tidak perlu memasang apa pun terpisah,
dan helper\install.bat dari extension SaveAll TIDAK perlu lagi.

Ada 2 versi installer:
  SaveAll-Desktop-Setup-v1.2.17-win10.exe  Windows 10 / 11 (64-bit), LENGKAP
  SaveAll-Desktop-Setup-v1.2.17-win7.exe   Windows 7 SP1 / 8 / 8.1, TERBATAS
                                          (32 & 64-bit)

Perbedaan versi Windows 7 (terbatas):
  - Python 3.8 (versi terakhir untuk Windows 7) dan yt-dlp versi terakhir
    yang masih mendukung Python 3.8. yt-dlp lama tidak diperbarui lagi.
  - Tanpa Deno (Deno tidak mendukung Windows 7/8).
  - Akibatnya unduh YouTube terbatas atau TIDAK berfungsi. File langsung,
    torrent, AllDebrid, gambar dan banyak situs video lain tetap bisa.


ISI PAKET (ZIP sumber)
----------------------
  BUILD-SEMUA.bat        sekali klik: langkah 1 + 2 + 3 sekaligus
  1-AMBIL-KOMPONEN.bat   unduh semua komponen (diperiksa SHA-256 / tanda tangan)
  2-BUILD.bat            compile SaveAll.exe + susun folder dist
  3-BUAT-INSTALLER.bat   buat installer (Inno Setup 6)
  installer.iss          skrip installer
  src\                   kode program (C#, .NET Framework 4)
  engine\                mesin unduh SaveAll (graball_host.py, paket.py)
  tools\ambil.ps1        pengambil komponen (PowerShell 2.0 ke atas)
  demo\contoh-link.txt   data demo (contoh link legal)
  app.ico, app.manifest, SaveAll.exe.config
  README.txt, CHANGELOG.txt, LICENSE.txt


KEBUTUHAN UNTUK MEMBUAT INSTALLER (di komputer Anda)
----------------------------------------------------
  - Windows 10/11 (disarankan) atau Windows 7 SP1 dengan .NET Framework 4.8.
  - Internet (sekali, untuk mengambil komponen, sekitar 150-250 MB).
  - Inno Setup 6: https://jrsoftware.org/isdl.php (pilih "innosetup-6.x.x.exe").
    Bila installer bermasalah di Windows 7, buat ulang dengan Inno Setup 6.2.2.
  - Tidak perlu Visual Studio: compiler C# bawaan Windows yang dipakai.


LANGKAH MEMBUAT INSTALLER
-------------------------
  1. Ekstrak ZIP ini, misalnya ke C:\SaveAll-Desktop
     (hindari folder di dalam OneDrive).
  2. Klik dua kali 1-AMBIL-KOMPONEN.bat
       - Mengambil komponen untuk kedua versi (win10 dan win7).
       - Hanya satu versi:  buka Command Prompt di folder ini, ketik
             1-AMBIL-KOMPONEN.bat win10      atau      1-AMBIL-KOMPONEN.bat win7
       - Tunggu sampai tertulis "Selesai".
  3. Klik dua kali 2-BUILD.bat
       - Hasilnya: dist\win10\SaveAll Desktop dan dist\win7\SaveAll Desktop
         (keduanya juga bisa dipakai sebagai versi portable, lihat di bawah).
  4. Klik dua kali 3-BUAT-INSTALLER.bat
       - Hasilnya di folder installer-output:
             SaveAll-Desktop-Setup-v1.2.17-win10.exe
             SaveAll-Desktop-Setup-v1.2.17-win7.exe
  Memperbarui ke versi baru: ekstrak ZIP di atas folder lama dan pilih
  "Replace the files in the destination" (JANGAN "Keep both"/"simpan
  keduanya"), atau ekstrak ke folder baru.
  Cara paling mudah: klik dua kali BUILD-SEMUA.bat (langkah 2-4 sekaligus).
  Komponen disimpan sekali di %LOCALAPPDATA%\SaveAll Desktop Build dan
  dipakai lagi oleh semua versi. ZIP versi baru di folder baru tidak perlu
  mengunduh ulang, dan 2-BUILD.bat mengambilnya otomatis bila belum ada.
  Bila ada langkah yang GAGAL, kirim tampilan errornya ke Claude.


CARA PASANG (di komputer pengguna)
----------------------------------
  1. Windows 10/11: jalankan SaveAll-Desktop-Setup-v1.2.17-win10.exe
     Windows 7/8:   jalankan SaveAll-Desktop-Setup-v1.2.17-win7.exe
     (bila muncul "Windows protected your PC": More info -> Run anyway)
  2. Ikuti langkahnya (Next -> Install). Versi Windows 7 otomatis memasang
     .NET Framework 4.8 dan Visual C++ Runtime bila belum ada; bisa jadi
     diminta restart.
  3. Pilihan "Buka link magnet: dengan SaveAll Desktop" (tidak tercentang):
     centang bila ingin klik link magnet di browser langsung membuka SaveAll.
  4. Selesai. SaveAll Desktop terbuka. Extension SaveAll di browser otomatis
     terhubung ke mesin unduh SaveAll Desktop. Tutup lalu buka lagi
     browsernya sekali.

Versi portable (tanpa installer): salin folder dist\win10\SaveAll Desktop
(atau win7) ke mana saja, lalu jalankan SaveAll.exe. Versi portable TIDAK
membawa .NET Framework: Windows 7 harus sudah punya .NET 4 (disarankan 4.8).


CARA PAKAI
----------
  - Tambah link (Ctrl+N): tempel satu atau banyak link sekaligus, pilih
    jenis (Otomatis / Video / Audio MP3 / File / Torrent), kualitas dan
    folder, lalu klik Unduh.
  - Pantau clipboard: salin link video/file/magnet/Rapidgator, lalu klik
    pemberitahuan di pojok kanan bawah untuk mengunduhnya.
  - Seret link dari browser ke jendela SaveAll.
  - Jendela progres (seperti IDM, mulai v1.2.9): setiap unduhan yang
    dikirim dari browser atau ditambah satu per satu langsung membuka
    jendela progres: ukuran, terunduh, kecepatan, sisa waktu, folder,
    tombol Jeda/Lanjut, Batal, lalu Buka file / Buka folder saat selesai.
    "Tutup otomatis bila selesai" bisa dicentang/dihilangkan di jendela itu.
    Membuka lagi: klik dua kali unduhan di daftar (atau klik kanan ->
    Jendela progres). Mematikan: Pengaturan -> hilangkan centang
    "Tampilkan jendela progres untuk setiap unduhan".
    Video YouTube dkk. tidak bisa dijeda (batasan yt-dlp), hanya Batal.
  - Klik kanan unduhan: buka file/folder, jeda, lanjut, coba lagi,
    Kirim ke AllDebrid (torrent yang macet 0 peer), salin link, hapus.
  - Cari torrent (Ctrl+F): Internet Archive (legal) dan sampai 5 sumber
    Torznab (Jackett / Prowlarr). Atur lewat tombol "Sumber..." di jendela
    Cari torrent atau Pengaturan -> Atur sumber (lihat SUMBER CARI TORRENT).
  - Pengaturan: folder simpan, jumlah unduhan bersamaan, koneksi per file,
    bahasa Indonesia/English, tema terang/gelap, jalan saat Windows mulai,
    DNS aman, torrent (pilih file, seeding), AllDebrid (API key dengan
    tombol Lihat/Sembunyi dan tombol Cek), perbarui yt-dlp.
  - Tombol X menyembunyikan SaveAll ke ikon di pojok kanan bawah (bisa
    diubah di Pengaturan). Keluar: klik kanan ikon -> Keluar.


SUMBER CARI TORRENT (baru di v1.2.8)
-----------------------------------
  Bawaan hanya Internet Archive (konten legal/domain publik; isinya
  kebanyakan arsip lama, jadi program terbaru jarang ada). Untuk sumber
  lain dipakai Torznab, standar yang disediakan Jackett atau Prowlarr:
  1. Pasang Jackett (gratis): https://github.com/Jackett/Jackett/releases/latest
     (Windows: Jackett.Installer.Windows.exe). Setelah jalan, halaman
     http://127.0.0.1:9117 terbuka di browser.
  2. Di Jackett klik "+ Add indexer", pilih situs yang Anda inginkan.
  3. Salin "API Key" di pojok kanan atas halaman Jackett.
  4. SaveAll Desktop -> Cari torrent -> tombol "Sumber..." :
       Nama   : Jackett
       Alamat : http://127.0.0.1:9117/api/v2.0/indexers/all/results/torznab
       API key: tempel (tombol Lihat untuk menampilkan)
     Klik Tes (harus "Berhasil"), klik Tambah, lalu Simpan.
  5. Prowlarr: alamat http://127.0.0.1:9696/<nomor indexer>/api, API key
     di Settings -> General.
  Centang/hilangkan centang untuk menyalakan/mematikan sumber; maksimal 5
  sumber Torznab + Internet Archive. API key disimpan terenkripsi (DPAPI
  Windows), hanya bisa dibaca akun Windows Anda.
  Unduh hanya konten yang legal.


ADD-ON BROWSER: SAVEALL + SHIELDALL + REACHALL (mulai v1.2.13)
--------------------------------------------------------------
  SaveAll Desktop membawa tiga add-on sekaligus:
    SaveAll   : tombol Download di atas video & gambar
    ShieldAll : blokir iklan, pelacak, iklan YouTube, phishing & virus
    ReachAll  : proxy gratis per negara
  Cara pasang (Chrome / Edge / Opera / Brave / Vivaldi):
  1. SaveAll Desktop -> tombol "Extension browser" (juga muncul sendiri
     setelah install).
  2. Centang add-on yang diinginkan (bawaan: ketiganya), klik Pasang di
     baris browser Anda.
  3. Halaman extension browser terbuka. Nyalakan "Developer mode".
  4. Panduan menunjukkan "Add-on 1 dari 3". Klik "Load unpacked", di
     jendela pilih folder klik kolom alamat, Ctrl+V, Enter, "Select
     Folder". Klik "Berikutnya" di SaveAll Desktop, ulangi untuk add-on 2
     dan 3 (alamat folder disalin otomatis setiap langkah).
  5. Tutup browser sampai benar-benar keluar, lalu buka lagi.
  Browser tidak mengizinkan program memasang add-on sendiri, jadi "Load
  unpacked" tetap dilakukan sekali untuk tiap add-on; SaveAll Desktop
  memandu dan menyalin alamatnya.
  Lokasi folder (mulai v1.2.16, langsung di folder instalasi, pilih
  folder ini di "Load unpacked"):
    SaveAll   : C:\Program Files (x86)\SaveAll Desktop\SaveAll
    ShieldAll : C:\Program Files (x86)\SaveAll Desktop\ShieldAll
    ReachAll  : C:\Program Files (x86)\SaveAll Desktop\ReachAll
  Masuk ke folder add-on-nya (isinya manifest.json, icons, dll.), lalu
  klik "Select Folder". Add-on lama bernama GrabAll di-Remove dulu.
  Salinan lama di %LOCALAPPDATA%\Ekstensi tetap diperbarui bila masih
  dipakai.
  Update: setiap SaveAll Desktop versi baru dibuka, add-on yang sudah
  terpasang ikut diperbarui. Tutup & buka lagi browsernya.
  Cadangan: SaveAll mencadangkan pengaturannya otomatis ke komputer.
  ShieldAll & ReachAll: Pengaturan -> "Ekspor ke file" menyimpan pengaturan
  (dan favorit ReachAll) ke folder Downloads; "Impor dari file" memulihkan.
  Firefox: halaman "Danny Lisandy Add-ons" di Firefox Add-ons terbuka,
  klik Add to Firefox pada ketiganya.


PINTASAN KEYBOARD (juga ada di Tentang -> Pintasan & bantuan, F1)
-----------------------------------------------------------------
  Ctrl+N tambah link   Ctrl+V tempel link   Spasi jeda/lanjut   F5 coba lagi
  Del hapus            Ctrl+O buka folder   Ctrl+F cari torrent
  Ctrl+, pengaturan    Ctrl+A pilih semua   F1 bantuan


DATA DEMO
---------
  demo\contoh-link.txt berisi contoh link legal: video Big Buck Bunny
  (file langsung), video YouTube resmi Blender, torrent Internet Archive dan
  magnet Sintel. Di jendela Tambah link klik "Isi contoh link (demo)".
  Menghapus data demo: hapus saja unduhan contoh dari daftar (Del) dan
  file hasilnya dari folder unduhan. File contoh-link.txt boleh dihapus.


EXTENSION SAVEALL DI BROWSER
----------------------------
  Browser tidak mengizinkan program memasang extension sendiri, jadi
  extension dipasang sekali di tiap browser. Folder extension sudah ikut
  terpasang (C:\Program Files (x86)\SaveAll Desktop\SaveAll).
  Saat SaveAll Desktop pertama kali dibuka muncul jendela "Pasang extension
  browser" (bisa dibuka lagi lewat tombol Extension browser di atas):
    - Firefox  : klik Pasang -> halaman SaveAll di Firefox Add-ons terbuka
                 -> klik "Add to Firefox".
                 https://addons.mozilla.org/firefox/addon/saveall/
                 Semua add-on Danny Lisandy (SaveAll, ReachAll, ShieldAll):
                 https://addons.mozilla.org/firefox/collections/20281384/Danny-Lisandy-Add-ons/
    - Chrome / Edge / Opera / Opera GX / Brave / Vivaldi: klik Pasang ->
                 halaman extension browser dan folder extension terbuka
                 (alamat folder sudah disalin).
                 1. Nyalakan "Developer mode".
                 2. Klik "Load unpacked", tempel alamat folder (Ctrl+V),
                    pilih folder itu.
                 3. Tutup lalu buka lagi browsernya.
  Windows 7: pakai Chrome 109 atau Firefox ESR 115 (versi terakhir untuk
  Windows 7); keduanya didukung extension SaveAll.
  Saat SaveAll Desktop diperbarui, extension Chrome/Opera/Edge ikut
  diperbarui (cukup tutup & buka lagi browsernya). Firefox diperbarui
  otomatis dari Firefox Add-ons.

  SaveAll Desktop mendaftarkan mesin unduhnya untuk extension SaveAll
  (Chrome, Edge, Opera, Brave, Vivaldi, Firefox). Tombol Download di atas
  video, klik kanan, tangkap stream, torrent dan AllDebrid di extension
  memakai mesin unduh yang sama. Bila extension menulis "Helper belum
  terpasang": Pengaturan SaveAll Desktop -> Hubungkan ulang, lalu tutup &
  buka lagi browsernya.
  PENTING: jangan jalankan PASANG-HELPER.bat / install.bat helper terpisah
  bila SaveAll Desktop sudah terpasang. Helper terpisah merebut sambungan
  extension, akibatnya tombol Download lari ke jendela extension, bukan ke
  SaveAll Desktop. Bila terlanjur: buka SaveAll Desktop (otomatis
  menyambung ulang) atau Pengaturan -> Hubungkan ulang, lalu tutup browser
  sampai benar-benar keluar dan buka lagi. Helper v2.10.3 ke atas menolak
  dipasang bila SaveAll Desktop ada.
  Extension SaveAll harus versi 2.22.0 ke atas (versi 2.21.x belum bisa
  mengirim unduhan ke SaveAll Desktop). Pakai extension dari folder
  C:\Program Files (x86)\SaveAll Desktop\SaveAll (tombol Extension browser).

  KIRIM UNDUHAN KE SAVEALL DESKTOP (seperti IDM) - baru di v1.1.0
  Dengan extension SaveAll 2.22.0 ke atas, setiap klik Download di
  browser (tombol di atas video, klik kanan, link file, torrent) langsung
  masuk ke daftar SaveAll Desktop, bukan ke jendela progres extension.
  Kalau SaveAll Desktop belum dibuka, aplikasinya otomatis terbuka di
  ikon pojok kanan bawah. Login situs (cookie) ikut dikirim tapi hanya
  disimpan di memori, tidak ditulis ke disk.
  Mematikan: popup extension SaveAll -> Pengaturan -> hilangkan centang
  "Kirim unduhan ke SaveAll Desktop". Unduhan gambar/galeri dan stream
  yang tertangkap tetap diurus extension.


KATEGORI & FOLDER (seperti IDM) - mulai v1.2.0
  Kategori: Video, Audio, Program, Arsip, Dokumen, Gambar, Torrent.
  1. Pengaturan -> Kategori & folder (atau di jendela Tambah link:
     "Atur kategori & folder...").
  2. Isi folder untuk tiap kategori (Pilih...), atau klik "Isi otomatis
     (subfolder)" untuk Downloads\Video, Downloads\Audio, dst.
     Folder kosong = folder simpan bawaan.
  3. Jenis file per kategori bisa diubah (dipisah koma).
  Saat Tambah link: Kategori "Otomatis" memilih sesuai jenis file; bisa
  juga dipilih sendiri. Unduhan dari browser ikut kategori ini, kecuali
  extension sudah memakai folder otomatis/folder yang Anda pilih sendiri.
  Saring daftar per kategori lewat kotak saring di kanan atas.

PERINGATAN ANTIVIRUS SAAT BUILD (Kaspersky, dll.)
-------------------------------------------------
  tools\ambil.ps1 mengunduh Python, yt-dlp, ffmpeg, aria2 dll. dari situs
  resminya (sejak v1.1.2 tanpa menjalankan program apa pun). Pola unduhan
  seperti ini kadang dianggap
  "PDM:Trojan.Win32.Generic" oleh antivirus (salah tangkap). Semua unduhan
  diperiksa SHA-256 / tanda tangan resmi.
  Bila muncul peringatan:
    1. Jangan pilih "Disinfect and restart".
    2. Kaspersky: Settings -> Threats and Exclusions -> Manage exclusions
       -> Add -> pilih folder SaveAll-Desktop.
    3. Bila skrip sudah dihapus antivirus: ekstrak ulang ZIP (timpa).
    4. Jalankan lagi 1-AMBIL-KOMPONEN.bat. File Python yang hilang
       (error "No module named '_socket'") otomatis diunduh ulang.
  Klien hanya menerima file Setup .exe (tanpa ambil.ps1).


MEMPERBARUI
-----------
  - Aplikasi: pasang Setup versi baru di atas versi lama (pengaturan dan
    daftar unduhan tidak hilang).
  - yt-dlp: Pengaturan -> Perbarui yt-dlp (versi Windows 10/11).


LOKASI DATA
-----------
  Pengaturan & daftar unduhan : %APPDATA%\SaveAll Desktop
  Data mesin unduh (torrent, log, yt-dlp terbaru) : %LOCALAPPDATA%\GrabAll
  Aplikasi : C:\Program Files (x86)\SaveAll Desktop


BILA PENGAMBILAN KOMPONEN GAGAL (cara manual)
---------------------------------------------
  Unduh sendiri lalu taruh di folder komponen\<versi>\ :
    Python embeddable  : https://www.python.org/downloads/windows/
        win10: python-3.12.10-embed-amd64.zip  -> ekstrak ke komponen\win10\python
        win7 : python-3.8.10-embed-win32.zip   -> ekstrak ke komponen\win7\python
    ffmpeg   : https://github.com/yt-dlp/FFmpeg-Builds/releases (win64 / win32 gpl)
               ffmpeg.exe & ffprobe.exe -> komponen\<versi>\bin
    aria2    : https://github.com/aria2/aria2/releases/tag/release-1.37.0
               aria2c.exe -> komponen\<versi>\bin
    Deno     : https://github.com/denoland/deno/releases (hanya win10)
               deno.exe -> komponen\win10\bin
    .NET 4.8 : ndp48-x86-x64-allos-enu.exe -> redist\ (hanya win7)
    VC++ x86 : vc_redist.x86.exe -> redist\ (hanya win7)
  Lalu jalankan 1-AMBIL-KOMPONEN.bat lagi (yang sudah ada dilewati; paket
  yt-dlp diambil dari PyPI), kemudian 2-BUILD.bat dan 3-BUAT-INSTALLER.bat.


CATATAN WINDOWS 7
-----------------
  - Wajib Windows 7 SP1. Disarankan semua update Windows sudah terpasang,
    terutama KB2533623 dan KB2999226 (Universal C Runtime, dipasang otomatis
    lewat Visual C++ Runtime di installer) serta update sertifikat root.
  - ffmpeg terbaru kadang tidak jalan di Windows 7. Tanpa ffmpeg video tetap
    bisa diunduh, tetapi kualitas dibatasi ke file tunggal (biasanya 720p)
    dan konversi MP3 tidak tersedia.
  - YouTube terbatas / bisa gagal (lihat di atas).


KEAMANAN
--------
  - Setiap komponen yang diunduh saat build diperiksa: SHA-256 dari server
    resmi (PyPI, GitHub, manifest winget) atau tanda tangan digital
    (Python Software Foundation, Microsoft Corporation). Gagal = dibatalkan.
  - Aplikasi berjalan tanpa hak Administrator (asInvoker). Installer saja
    yang butuh Administrator.
  - API key AllDebrid & Torznab disimpan terenkripsi untuk akun Windows Anda
    (DPAPI), hanya dikirim ke api.alldebrid.com / alamat Torznab Anda.
  - Hanya link http/https/magnet yang diterima (maks. 500 link sekali tambah).
    Lokasi jaringan (\\server\...) ditolak.
  - File unduhan tidak dijalankan otomatis; file program (.exe, .bat, ...)
    hanya ditunjukkan di folder.
  - Mesin unduh hanya bisa dipakai oleh SaveAll Desktop dan extension SaveAll
    resmi (ID extension terdaftar). Tidak ada port jaringan yang dibuka,
    tidak ada iklan, pelacakan atau pengiriman data ke pengembang.
  - Video X/Twitter: bila yt-dlp tidak menemukan videonya, SaveAll mencoba
    API syndication X, lalu API publik fxtwitter / vxtwitter. Yang dikirim
    hanya nomor postingan (tanpa cookie/login), dan hanya alamat video dari
    video.twimg.com (server video X) yang diterima.


LISENSI
-------
  Lihat LICENSE.txt. Komponen pihak ketiga (Python, yt-dlp, gallery-dl,
  ffmpeg, aria2, Deno, .NET, VC++) tunduk pada lisensinya masing-masing.
