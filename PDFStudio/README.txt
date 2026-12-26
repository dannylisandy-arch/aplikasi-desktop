==============================================================
  PDF Studio v1.0.25  -  Aplikasi PDF untuk Windows 7 / 10 / 11
  Credit to Danny Lisandy
==============================================================

Isi paket ini adalah KODE SUMBER. Aplikasi di-build SEKALI di PC
Windows 10/11, hasilnya berupa 1 file installer lengkap yang bisa
dipasang di PC mana saja (Windows 7 SP1 / 8.1 / 10 / 11, 32 & 64-bit)
TANPA perlu memasang apa pun terpisah.

Isi paket:
  1-AMBIL-KOMPONEN.bat  unduh .NET 4.8, Visual C++ Runtime, data OCR
  build.bat             build aplikasi + buat installer
  setup.iss             skrip installer (Inno Setup 6)
  tools\                skrip pendukung
  *.cs, PDFStudio.csproj  kode sumber
  README.txt, CHANGELOG.txt


--------------------------------------------------------------
A. BUILD (di PC Windows 10 / 11 yang ada internet)
--------------------------------------------------------------
Persiapan sekali saja:
  1. Pasang ".NET 8 SDK" (gratis): https://dotnet.microsoft.com/download
  2. Pasang "Inno Setup 6" (gratis): https://jrsoftware.org/isdl.php
     -> pilih versi 6.x (bukan 7)

Langkah build:
  1. Ekstrak ZIP ini (boleh menimpa folder versi lama).
  2. Klik dua kali  1-AMBIL-KOMPONEN.bat   (sekali saja, ~160 MB)
     Mengunduh ke folder redist\ dan komponen\:
       - .NET Framework 4.8 offline
       - Visual C++ Runtime x86 & x64 (versi VS2022, masih mendukung Win7)
       - data OCR ind.traineddata & eng.traineddata
     Setiap file dicek keasliannya (tanda tangan Microsoft / hash GitHub).
     Versi berikutnya tidak perlu unduh ulang (file lama dipakai lagi).
  3. Klik dua kali  build.bat
  4. Hasil di folder "hasil":
     - PDFStudio-Setup-vX.Y.Z.exe   INSTALLER LENGKAP (~150 MB) - bagikan
                                    file ini ke pengguna
     - PDF Studio\                  versi portable (TIDAK membawa .NET;
                                    hanya untuk PC yang sudah punya .NET 4.8)

Bila 1-AMBIL-KOMPONEN gagal (internet/proxy), unduh manual lalu simpan
dengan nama persis seperti ini:
  redist\ndp48-x86-x64-allos-enu.exe
      https://go.microsoft.com/fwlink/?linkid=2088631
  redist\vc_redist.x86.exe  dan  redist\vc_redist.x64.exe
      https://aka.ms/vs/17/release/vc_redist.x86.exe  (dan .x64.exe)
      PENTING: versi 14.44 (VS2022). Versi 14.50 ke atas (VS2026)
      sudah tidak mendukung Windows 7.
  komponen\tessdata\ind.traineddata  dan  eng.traineddata
      https://github.com/tesseract-ocr/tessdata_fast


--------------------------------------------------------------
B. PASANG DI PC PENGGUNA (Windows 7 SP1 / 8.1 / 10 / 11)
--------------------------------------------------------------
  1. Klik dua kali  PDFStudio-Setup-vX.Y.Z.exe  -> Yes (izin admin).
  2. Centang pilihan:
     - Buat shortcut di Desktop
     - Jadikan PDF Studio aplikasi default untuk membuka file PDF
  3. Next > Install. Bila belum ada, installer otomatis memasang
     .NET Framework 4.8 (bisa 5-15 menit di PC lama) dan Visual C++.
  4. Finish. Terpasang di  C:\Program Files\PDF Studio
     Windows 10/11: saat diminta, pilih PDF Studio + "Always use this app".
     Bila Windows minta restart (setelah pasang .NET), restart dulu.

Khusus Windows 7 yang lama tidak di-update:
  - Harus sudah Service Pack 1 (klik kanan Computer > Properties).
  - Pasang dulu update sertifikat dari catalog.update.microsoft.com
    (pilih x64/x86 sesuai Windows): KB4490628, lalu KB4474419, restart.
    Tanpa ini .NET 4.8 / Visual C++ gagal dipasang (error 0x800b0109).
  - PC ASUS/UEFI: bila setelah restart muncul layar "unauthorized
    changes ... Secure Boot", masuk BIOS (Del), Boot > Secure Boot >
    OS Type = "Other OS", lalu F10.

Update ke versi baru: kirim Setup versi baru ke pengguna, lalu jalankan
(Next sampai selesai). Versi lama otomatis tertimpa, tidak perlu
uninstall dulu; pengaturan & data tetap aman.
Uninstall: Control Panel > Programs > PDF Studio. Di Windows 7,
aplikasi PDF yang lama otomatis dikembalikan sebagai default.

Menjadikan default belakangan: di PDF Studio, menu Bantuan >
Jadikan Aplikasi PDF Default. Membatalkan: Bantuan > Hapus PDF Studio
dari Daftar Aplikasi PDF.


--------------------------------------------------------------
C. DATA OCR
--------------------------------------------------------------
Sudah ikut di installer lengkap (bahasa Indonesia & Inggris).
Versi portable: salin ind.traineddata & eng.traineddata ke folder
"PDF Studio\tessdata\" (menu Bantuan > Cara Memasang Data OCR).


--------------------------------------------------------------
D. CARA PAKAI SINGKAT
--------------------------------------------------------------
Coba dulu: File > Buka PDF Contoh  (data demo 3 halaman berwarna)

Buka PDF ........ Ctrl+O (bisa pilih beberapa file), atau seret file ke jendela
Banyak PDF ...... tiap PDF terbuka di tab sendiri. Ctrl+Tab = pindah tab,
                  Ctrl+W / klik tengah = tutup tab, klik kanan tab = menu
Simpan .......... Ctrl+S  (Simpan Sebagai: Ctrl+Shift+S)
File terakhir ... File > File Terakhir Dibuka (10 file terakhir, lalu tekan 1-0)
Batalkan ........ Ctrl+Z  (sampai 30 langkah)
Pindah halaman .. roda mouse (lanjut otomatis ke halaman berikut/sebelumnya),
                  scrollbar, panah bawah/atas atau Spasi (klik halaman dulu),
                  PageUp / PageDown, klik thumbnail, atau ketik nomor
Zoom ............ Ctrl + roda mouse, Ctrl+ +/-, Ctrl+0 = pas lebar

Edit
- Tambah Teks (Ctrl+T): klik di halaman, ketik teks, pilih ukuran/warna.
- Ganti Teks (Ctrl+G): tarik kotak di atas teks lama -> teks lama otomatis
  terisi beserta ukuran, jenis huruf, tebal & warnanya; ubah teksnya lalu
  OK. Angka otomatis rata kanan & diberi pemisah ribuan seperti aslinya.
  Banyak sekaligus: tarik kotak besar (mis. satu kolom angka) -> muncul
  tabel Teks lama / Teks baru, ubah yang perlu saja, klik Ganti.
  Kosongkan teks untuk sekadar menghapus. (Pada PDF hasil scan teks lama
  tidak bisa dibaca, jadi ukuran diatur manual.)
- Tanda Tangan (Ctrl+K): gambar dengan mouse / muat PNG-JPG (latar
  putih otomatis dibuat transparan), lalu klik di tempat tanda tangan.
- Tekan Esc untuk keluar dari mode edit.

Halaman: putar kanan/kiri, putar semua, hapus, ekstrak ke PDF baru.
Klik kanan halaman: Tambah Teks di Sini, Ganti/Hapus Teks, Tanda Tangan,
Hapus, Putar, Ekstrak, Properti. Di Explorer: klik kanan file PDF >
Edit dengan PDF Studio.
Gabung cepat: pilih beberapa file PDF di Explorer > klik kanan >
Gabungkan dengan PDF Studio > atur urutan > Gabungkan.
Klik kanan thumbnail: Hapus, Putar, Ekstrak. Pilih beberapa
halaman dengan Ctrl+klik atau Shift+klik, lalu klik kanan atau tekan Delete.

Alat
- Gabung PDF: pilih beberapa file, atur urutan (Naik/Turun/Urut Nama).
  Klik file untuk melihat isinya. Pratinjau Hasil = buka hasil gabungan
  sebagai tab dulu, periksa, lalu Ctrl+S untuk menyimpan.
- Pisah PDF: tiap halaman 1 file, atau per rentang (1-3,4-6,7-).
- Kompres Ringan: kualitas tetap, cocok untuk PDF dari Word/Excel.
- Kompres & Ubah ke Abu-abu / Hitam Putih: paling efektif mengecilkan
  PDF hasil scan / foto.
    Otomatis ........... (disarankan) halaman dokumen hitam putih,
                         halaman foto otomatis abu-abu
    Hitam putih ........ paling kecil, untuk dokumen teks
    Abu-abu ............ semua halaman abu-abu
    Ukuran maksimal .... mis. 2 MB: resolusi diturunkan otomatis sampai
                         file muat di bawah batas (isi 0 = tidak dibatasi)
    Ambang hitam putih . naikkan bila tulisan terlalu tipis/hilang
- Watermark: teks miring transparan di semua halaman.
- Kunci dengan Password / Hapus Password.

Konversi
- PDF ke Word (.docx): teks bisa diedit di Word. Halaman hasil scan
  dimasukkan sebagai gambar (jalankan OCR dulu bila ingin teksnya).
- PDF ke Gambar: PNG atau JPG per halaman.
- Gambar ke PDF: pilih beberapa foto/scan -> 1 PDF ukuran A4.
- OCR: PDF hasil scan menjadi PDF yang teksnya bisa dicari (Ctrl+F)
  dan disalin, plus file .txt berisi teksnya.

Cetak: Ctrl+P.
Properti Dokumen (Metadata): Ctrl+I atau menu File / klik kanan halaman.
  Lihat info file & PDF, ubah judul/penulis/subjek/kata kunci, atau
  centang "Hapus SEMUA metadata" sebelum mengirim file ke orang lain.


--------------------------------------------------------------
E. CATATAN & BATASAN
--------------------------------------------------------------
- "Ganti teks" bekerja dengan menutup teks lama lalu menulis teks baru
  (cara yang sama dipakai banyak editor PDF). Huruf aslinya tidak
  diubah langsung.
- Abu-abu / hitam putih / kompres kuat mengubah halaman menjadi
  gambar, sehingga teks tidak bisa diseleksi lagi. Jalankan OCR
  sesudahnya bila teks perlu bisa dicari.
- Pada halaman yang sudah diputar, posisi teks/tanda tangan bisa
  bergeser. Tambahkan teks/tanda tangan dulu, baru putar halaman.
- PDF yang dikunci dengan password pemilik berbeda (owner password)
  hanya bisa dibaca; untuk diedit, buka kuncinya dulu.
- File asli tidak pernah diubah kecuali Anda menekan Simpan.
  Hasil kompres/konversi selalu disimpan sebagai file baru.


--------------------------------------------------------------
F. KEAMANAN
--------------------------------------------------------------
- Aplikasi bekerja 100% offline: tidak ada data/file yang dikirim
  ke internet.
- Riwayat file hanya berisi lokasi file (bukan isinya), disimpan di
  %AppData%\PDF Studio\recent.txt dan bisa dihapus lewat File >
  File Terakhir Dibuka > Hapus Riwayat.
- Password PDF hanya disimpan di memori selama aplikasi terbuka,
  tidak pernah ditulis ke disk atau log.
- Semua proses dilakukan di memori (tanpa file sementara berisi isi
  dokumen). Penyimpanan memakai file sementara lalu diganti, agar file
  lama tidak rusak bila listrik mati saat menyimpan.
- Input nomor halaman divalidasi; ukuran render dibatasi agar PDF
  rusak/raksasa tidak membuat aplikasi kehabisan memori.
- "Jadikan default" hanya menulis pengaturan di akun pengguna ini
  (HKEY_CURRENT_USER), tidak butuh hak admin. Komunikasi antar jendela
  memakai pipe lokal yang hanya bisa diakses akun Windows yang sama,
  dan hanya menerima path file .pdf yang benar-benar ada.
- 1-AMBIL-KOMPONEN hanya menerima file .NET/Visual C++ yang bertanda
  tangan digital Microsoft Corporation (valid), dan data OCR yang hash-nya
  cocok dengan server GitHub resmi. Gagal verifikasi = file dihapus.
- Komponen open source berlisensi bebas dipakai komersial:
  PDFium/PdfiumViewer (Apache 2.0), PDFsharp (MIT),
  Tesseract (Apache 2.0), Open XML SDK (MIT).


--------------------------------------------------------------
Versi & riwayat perubahan: lihat CHANGELOG.txt atau menu
Bantuan > Tentang & Changelog (F1).

PDF Studio v1.0.25 - Credit to Danny Lisandy
