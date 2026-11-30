==========================================================
  GaleriPro v1.2.3  -  Penampil & Pengelola Foto (mirip ACDSee)
  Windows 7 SP1 / 8 / 8.1 / 10 / 11  (32-bit & 64-bit)
  Credit to Danny Lisandy
==========================================================

ISI PAKET (cukup 3 item)
  BUAT-GALERIPRO.bat     KLIK INI SAJA: unduh .NET 4.8, buat GaleriPro.exe,
                         lalu buat 1 file Setup untuk klien (sekali klik)
  README.txt, CHANGELOG.txt
  bahan\                 semua bahan build (kode, ikon, suara, demo,
                         skrip installer). Tidak perlu dibuka.

Setelah BUAT-GALERIPRO.bat dijalankan, muncul folder hasil:
  installer-output\      GaleriPro-Setup-v1.2.3.exe  (dikirim ke klien)
  dist\GaleriPro\        versi portable (tanpa instal)
  redist\                .NET Framework 4.8 offline (dipakai ulang tiap build)


A. MEMBUAT INSTALLER (di komputer Anda)
----------------------------------------------------------
Kebutuhan: komputer Windows 10/11 (atau Win7 SP1) dengan internet.
1. Ekstrak ZIP. Hasilnya satu folder "GaleriPro".
2. Pasang Inno Setup 6 (gratis, cukup sekali): https://jrsoftware.org/isdl.php
   (Bila Setup bermasalah di klien Windows 7, pakai Inno Setup 6.2.2.)
3. Klik dua kali BUAT-GALERIPRO.bat. Otomatis:
   [1/3] unduh .NET Framework 4.8 offline (+/- 112 MB, hanya pertama kali)
         dan memeriksa tanda tangan digital Microsoft,
   [2/3] membuat GaleriPro.exe,
   [3/3] membuat installer-output\GaleriPro-Setup-v1.2.3.exe,
   lalu folder hasilnya terbuka sendiri.
   File Setup inilah yang dikirim ke klien. Isinya sudah lengkap
   (GaleriPro + .NET Framework 4.8 + Demo Foto).
Bila Inno Setup belum terpasang, versi portable tetap jadi di dist\GaleriPro.


B. INSTALASI DI KOMPUTER KLIEN
----------------------------------------------------------
1. Klik dua kali GaleriPro-Setup-v1.2.3.exe  >  Yes (izin admin).
2. Biarkan centang "Jadikan GaleriPro aplikasi foto default" > Next > Install.
3. Bila .NET Framework belum ada, Setup memasangnya otomatis
   (beberapa menit). Bila diminta restart, pilih restart.
4. Klik Finish. GaleriPro terbuka; shortcut ada di Desktop & Start Menu.


C. MENJADIKAN DEFAULT (asosiasi file)
----------------------------------------------------------
- Windows 7  : LANGSUNG JADI. Setelah instal, klik dua kali file foto
               (.jpg .png .bmp .gif .tif) otomatis terbuka di GaleriPro.
- Windows 8/8.1 : jendela "Set Program Associations" terbuka -> centang
               semua format -> Save.
- Windows 10/11 : Microsoft melarang aplikasi apa pun mengubah default
               sendiri. Setup membuka Settings > Default apps langsung ke
               halaman GaleriPro:
                 Windows 11 : klik "Set default" (atau klik tiap format,
                              pilih GaleriPro).
                 Windows 10 : bagian "Photo viewer" -> pilih GaleriPro.
- Kapan saja bisa diulang dari menu Alat > "Jadikan aplikasi foto default".
- Foto yang diklik dari Explorer terbuka di SATU jendela viewer (tanpa jendela
  galeri di belakangnya). Klik foto lain saat GaleriPro masih terbuka: foto
  tampil di jendela yang sama. Ctrl+G = buka folder foto itu di Galeri.
- Ikon file: tiap format punya ikon berlabel warna seperti ACDSee
  (JPG biru, PNG hijau, BMP ungu, GIF oranye, TIF merah). Ikon tampil di
  tampilan List/Details/Small icons Explorer; di tampilan Large icons Windows
  menampilkan thumbnail foto. Bila ikon belum berubah: log off lalu login lagi.
- Update dari v1.0.1/v1.0.2 di Windows 10/11: ulangi pilih default sekali
  (menu Alat > Jadikan aplikasi foto default) agar ikon per jenis dipakai.
- Uninstall mengembalikan asosiasi seperti semula.


D. UPDATE KE VERSI BARU
----------------------------------------------------------
Jalankan Setup versi baru di atas versi lama (tidak perlu uninstall).
Rating, tag, favorit dan pengaturan tetap aman di %APPDATA%\GaleriPro.
Untuk kode: salin folder GaleriPro baru menimpa yang lama, lalu klik dua kali
BUAT-GALERIPRO.bat lagi (folder redist\ lama dipakai ulang, tidak download lagi).
Dari versi lama (sebelum v1.2.1) boleh hapus file lama di folder utama:
1-AMBIL-KOMPONEN.bat, 2-BUILD.bat, 3-BUAT-INSTALLER.bat, installer.iss,
app.ico, app.manifest, GaleriPro.exe.config dan folder src, tools, demo,
icons, sound (semuanya sekarang ada di folder bahan\).


E. VERSI PORTABLE (tanpa instal)
----------------------------------------------------------
Salin folder dist\GaleriPro ke flashdisk/komputer lain, jalankan GaleriPro.exe.
Catatan: versi portable TIDAK membawa .NET; komputer tujuan harus sudah
punya .NET Framework 4.x (Windows 8 ke atas sudah ada bawaan).


F. DATA DEMO
----------------------------------------------------------
Menu File > "Buka Folder Demo Foto". Contoh foto disalin ke
Dokumen\GaleriPro Demo, lengkap dengan rating bintang, label warna, tag,
info EXIF, dan satu foto miring (Potret_EXIF.jpg) yang otomatis ditegakkan.
Coba ketik "malam" di kotak Cari, atau filter ">= 4 bintang".
Menghapus demo: hapus folder Dokumen\GaleriPro Demo.


G. FITUR & PINTASAN
----------------------------------------------------------
- Browser folder + thumbnail, tampilan Detail, urut, cari, filter rating.
- Viewer: toolbar ikon, filmstrip thumbnail di bawah (B), status bar info, panah
  bulat di tepi kiri/kanan, zoom, geser, layar penuh (F11), slideshow (Spasi), info EXIF (I).
- Crop: seret di foto untuk memilih area (bisa digeser / diubah lewat pegangan),
  lalu klik ikon Crop atau Enter. Panah di ikon Crop = pilih rasio (1:1, 3:4
  pas foto, 4:3, 2:3, 3:2, 9:16, 16:9). Geser foto saat di-zoom: klik kanan+seret.
- Edit: putar, balik, ubah ukuran, kecerahan/kontras/
  saturasi, hitam-putih, sepia, negatif, Undo (Ctrl+Z), Simpan (Ctrl+S).
- Rating Ctrl+0..5, label warna & tag (klik kanan), batch Ctrl+B.
- Salin/pindah/ganti nama (F2)/hapus ke Recycle Bin (Del), wallpaper, favorit.
- Daftar lengkap: menu Bantuan > Pintasan Keyboard.
Format baca: JPG PNG BMP GIF TIFF ICO. Format simpan: JPG PNG BMP GIF TIFF.
Belum didukung: WEBP, HEIC, RAW. GIF animasi tampil frame pertama.


G1. EDIT MODE (mirip ACDSee)
----------------------------------------------------------
Viewer punya menu bar File / Edit / Lihat / Alat / Bantuan dan panel
"Edit Mode" di kanan (Ctrl+E untuk tampil/sembunyi). Klik nama alat, atur
pengaturannya sambil melihat preview Sebelum / Sesudah, lalu Terapkan.
  Seleksi   : pilih area (seret di foto), pilih semua, hapus seleksi
  Perbaikan : Mata Merah (kuas), Alat Perbaikan / hapus objek (kuas),
              Perbaiki Foto Lama, Hapus Efek Kaca
  Tambah    : Teks, Watermark, Bingkai, Vignette, Efek Khusus, Alat Gambar
  Geometri  : Putar (bebas / 90 derajat), Balik, Crop, Koreksi Perspektif,
              Koreksi Distorsi Lensa, Ubah Ukuran
  Eksposur  : Eksposur, Levels, Auto Levels, Kurva Nada, Pencahayaan
              (bayangan/sorotan), Dodge & Burn (kuas)
  Warna     : White Balance, Warna Lanjutan, Keseimbangan Warna,
              Hitam Putih, Split Tone
  Detail    : Pertajam, Blur, Noise, Kejernihan (Clarity)
Pilih area dulu (seret) lalu buka alat -> centang "Hanya area terpilih" untuk
mengedit sebagian foto saja. Semua edit bisa di-Undo (Ctrl+Z); simpan Ctrl+S.
Menu Lihat: Histogram, Kaca Pembesar, Navigator (kotak kecil saat zoom, klik
untuk pindah), Peringatan Eksposur (merah = terlalu terang, biru = terlalu gelap).
Daftar pintasan lengkap: F1 di viewer.


G2. PRINT SCREEN LANGSUNG KE GALERIPRO
----------------------------------------------------------
Aktifkan saat instal (centang "Tombol Print Screen langsung ke GaleriPro")
atau dari menu Alat > "Print Screen langsung ke GaleriPro".
GaleriPro lalu berjalan kecil di tray (dekat jam) dan ikut start bersama Windows.
  PrtScn        = tangkap layar penuh (semua monitor)
  Alt+PrtScn    = tangkap jendela yang aktif
  Ctrl+PrtScn   = pilih area (seret kotak, Esc = batal)
  Win+PrtScn    = tetap fitur bawaan Windows
Hasil otomatis (nama file bawaan: tahun-bulan-tanggal_jam-menit, mis. 2026-11-24_12-05.png;
bisa diganti di Pengaturan Screenshot > Nama file): disimpan PNG di Gambar\GaleriPro Screenshot, disalin ke
clipboard (bisa langsung Ctrl+V di WhatsApp/Word), dan terbuka di editor
GaleriPro untuk diberi teks, di-crop, dll. lalu Ctrl+S.
Bunyi "klik" kamera terdengar saat menangkap layar (matikan di Pengaturan Screenshot).
Setelah di-edit (mis. crop) lalu Ctrl+S, jendela editor screenshot tertutup
sendiri dan notifikasi "Tersimpan" muncul di pojok kanan bawah layar
(tombol "Buka folder"). Bila ingin editor tetap terbuka: Pengaturan Screenshot
> hilangkan centang "Tutup jendela editor otomatis setelah disimpan".
Setelah Simpan (Ctrl+S) muncul notifikasi "Tersimpan" berisi nama file & folder,
klik "Buka folder" untuk langsung melihat filenya di Explorer.
Mau suara lain? Ganti file sound\shutter.wav (format WAV) di folder instalasi.
Lokasi & format: menu Alat (atau klik kanan ikon tray) > "Pengaturan Screenshot"
untuk memilih folder simpan, PNG/JPG, salin ke clipboard, dan buka editor otomatis.
Mematikan: menu Alat > Print Screen langsung ke GaleriPro (hilangkan centang),
atau klik kanan ikon tray > "Matikan Print Screen ke GaleriPro".
Windows 11: bila yang muncul masih Snipping Tool, buka Settings >
Accessibility > Keyboard > matikan "Use the Print screen key to open screen
capture" (menu ikon tray > "Pengaturan Print Screen Windows...").
Tempel dari clipboard: di jendela utama tekan Ctrl+V (atau File > Tempel
Gambar dari Clipboard) untuk menyimpan & mengedit gambar yang ada di clipboard.


G3. ALAT TEKS
----------------------------------------------------------
Di viewer klik tombol T (atau tekan T) > klik di foto > ketik teks.
Atur font, ukuran, warna (klik kotak warna cepat atau pilih sendiri), Tebal,
Miring, Garis tepi, Kotak latar. Seret teks di foto untuk memindahkan.
Terapkan (Enter / Ctrl+Enter) atau Batal (Esc). Bisa di-Undo (Ctrl+Z).
Simpan dengan Ctrl+S atau Simpan Sebagai.


G4. HAPUS OBJEK (offline)
----------------------------------------------------------
1. Buka foto di viewer, klik tombol penghapus (atau tekan E).
2. Coret objek yang mau dihapus. Roda mouse / [ ] = ukuran kuas,
   klik kanan atau Shift+seret = hapus coretan, Ctrl+seret = geser foto.
3. Klik "Hapus" (atau Enter). Ctrl+Z = undo, Ctrl+S = simpan.
Berjalan offline tanpa internet/biaya. Cocok untuk noda, debu, jerawat, tulisan
kecil di latar polos; untuk objek besar di latar ramai hasilnya bisa kurang rapi.


G5. PRINT
----------------------------------------------------------
Viewer: tombol printer / Ctrl+P.  Browser: pilih foto (bisa banyak) > Ctrl+P
atau File > Print / klik kanan > Print.
- Pilih printer, kertas (A4, Letter, 4R, dll.), potret/lanskap, jumlah salinan.
- Print biasa: 1 foto per halaman. "Pas halaman" = foto utuh, "Isi penuh" =
  memenuhi kertas (tepi sedikit terpotong). Bisa tulis nama file.
- Ukuran foto: pas foto 2x3, 3x4, 4x6 cm, 2R s.d. 10R, atau kustom (mm).
  Isi "Jumlah per foto" (mis. 6 lembar pas foto 3x4) atau centang
  "Penuhi halaman". Foto disusun otomatis sebanyak mungkin per kertas,
  dengan garis potong putus-putus. "Isi penuh kotak" memotong rapi
  seperti cetak di studio.
- Putar otomatis (agar foto lebih besar), Hitam putih (hemat tinta).
- Preview langsung berubah; tombol < > untuk melihat halaman lain.
Tips: untuk ukuran pas, matikan opsi "Fit to page / Sesuaikan" di pengaturan
driver printer, dan pakai margin minimal 5 mm.


G6. PERBAIKI FOTO LAMA
----------------------------------------------------------
Viewer > tombol tongkat ajaib / Edit > Perbaiki Foto Lama (tombol O).
Geser pengaturan sambil melihat preview Sebelum / Sesudah:
  Debu & goresan, Kurangi bintik/noise, Perbaiki warna pudar/kuning,
  Kontras otomatis, Warna, Ketajaman, Hasil: berwarna / hitam putih / sepia.
"Otomatis" = pengaturan yang disarankan, "Reset" = tanpa perubahan.
Klik Terapkan (proses di latar, foto besar bisa beberapa detik), lalu Ctrl+S.
Bagian robek / bolong: lanjutkan dengan Hapus Objek (E). Semua offline.


G7. HAPUS EFEK KACA / SILAU
----------------------------------------------------------
Untuk foto yang dipotret dari balik kaca (bingkai foto, etalase, layar) yang
tampak berkabut putih, pudar, atau ada pantulan terang.
1. (Opsional) seret di foto untuk memilih area yang silau saja.
2. Viewer > ikon kaca / Edit > Hapus Efek Kaca (tombol G).
3. Atur: Hapus kabut/silau, Turunkan pantulan terang, Kembalikan warna,
   Kontras. Tombol "Otomatis" atau "Silau berat". Centang "Hanya area
   terpilih" bila tadi memilih area.
4. Terapkan, lalu Ctrl+S. Bisa di-undo (Ctrl+Z).
Catatan: pantulan yang menutupi total (putih polos) tidak bisa dikembalikan;
tips memotret: miringkan kamera sedikit & matikan flash.

G8. STUDIO KREATIF (ala CapCut)
----------------------------------------------------------
Buka foto di viewer > tombol tongkat ajaib / tekan K (atau menu Alat >
Studio Kreatif; di jendela utama: klik kanan foto > Studio Kreatif).
Tab di bagian bawah:
- Filter      : 18 filter sekali klik (Cerah, Hangat, Vintage, Film,
                Sinematik, Hitam Putih, Noir, Sepia, Pastel, Senja, Moody,
                Lomo, Emas, dll) + slider intensitas.
- Efek        : Vinyet, Grain Film, Glow Lembut, Light Leak, Tilt-shift,
                Tajamkan, Kabut. Bisa digabung, atur kekuatan masing-masing.
- Teks        : 10 gaya (Klasik, Kuning Tebal, Neon, Kotak Gelap, Pita Warna,
                Bayangan, Gradasi, Komik, Polos, Garis). Ketik isinya di panel
                kanan; pilih font, warna, ukuran, putar, transparansi.
- Stiker      : hati, bintang, kilau, mahkota, senyum, api, petir, matahari,
                bunga, not musik, lokasi, centang, silang, panah, lingkaran,
                balon kata & label (SALE / BARU / PROMO / DISKON, teksnya bisa
                diganti). "Dari file" = tempel logo / PNG transparan.
- Kanvas & Bingkai: rasio 1:1, 4:5, 3:4, 9:16 (Story/Reels/TikTok), 16:9,
                4:3 dengan latar blur foto / putih / hitam / warna; ukuran foto
                di dalam kanvas; bingkai Garis Putih, Polaroid, Sudut Bulat,
                Film, Bayangan.
- Hapus Latar : tanpa AI, berdasarkan warna (bagus untuk latar polos: tembok,
                kain, langit, layar hijau). Klik warna latar di foto atau pakai
                "Otomatis", atur toleransi & halus tepi, lalu ganti latar dengan
                transparan / putih / hitam / warna / blur. Transparan = simpan
                sebagai PNG (Ctrl+Shift+S).
Cara pakai layer: seret = pindah, bulatan biru = ubah ukuran & putar,
bulatan merah = hapus, roda mouse = ukuran, panah = geser halus,
Del = hapus, Ctrl+D = duplikat. Garis bantu muncul saat pas di tengah.
Tahan tombol "lihat asli" untuk membandingkan. Klik "Terapkan" lalu Ctrl+S.
Semua bisa di-undo (Ctrl+Z).

G9. KOLASE FOTO
----------------------------------------------------------
Jendela utama: pilih 2-9 foto (Ctrl+klik) > klik kanan > Buat Kolase
(atau menu Alat). Di viewer: menu Alat > Kolase Foto lalu pilih foto lain.
Pilih tata letak, rasio, jarak, sudut bulat, warna latar & ukuran hasil
(1080 / 2048 / 3000 px). Klik satu foto lalu foto lain = tukar posisi,
seret di dalam kotak = geser, roda mouse = zoom. "Simpan & Buka" menyimpan
kolase sebagai JPG/PNG baru (foto asli tidak diubah).


H. DOWNLOAD MANUAL (bila unduhan .NET di langkah 1/3 gagal)
----------------------------------------------------------
1. Buka https://go.microsoft.com/fwlink/?linkid=2088631 di browser
   (".NET Framework 4.8 Offline Installer" dari Microsoft).
2. Simpan sebagai: GaleriPro\redist\ndp48-x86-x64-allos-enu.exe
   (buat folder redist bila belum ada).
3. Klik dua kali BUAT-GALERIPRO.bat lagi (tanda tangan diverifikasi otomatis).


I. CATATAN WINDOWS 7
----------------------------------------------------------
- Wajib Service Pack 1.
- Bila .NET gagal dipasang / tanda tangan dianggap tidak valid: jalankan
  Windows Update (terutama update sertifikat root & SHA-2, KB4474419 dan
  KB4490628), restart, lalu ulangi Setup.
- Download dari Windows 7 butuh TLS 1.2; lebih mudah lakukan langkah A
  di komputer Windows 10/11, lalu kirim file Setup ke klien Win7.


J. LOKASI DATA
----------------------------------------------------------
Rating/tag/pengaturan : %APPDATA%\GaleriPro (katalog.tsv, pengaturan.ini)
Aplikasi              : C:\Program Files (x86)\GaleriPro (Windows 64-bit)
                        C:\Program Files\GaleriPro (Windows 32-bit)


K. KEAMANAN (sudah dicek sebelum rilis)
----------------------------------------------------------
- Aplikasi 100% offline: tidak ada koneksi internet, tidak ada pelacakan.
- Berjalan sebagai user biasa (asInvoker); hanya Setup yang butuh admin.
- .NET Framework yang diunduh diverifikasi tanda tangan digital Microsoft
  (Authenticode); gagal verifikasi = file dihapus dan dibatalkan.
- Asosiasi file hanya untuk format foto, uninstall menghapus semua entri
  registry GaleriPro dan mengembalikan default yang dipegang GaleriPro.
- File foto tidak dikunci saat dilihat; simpan memakai file sementara lalu
  diganti, jadi foto asli tidak rusak bila gagal di tengah jalan.
- Hapus selalu ke Recycle Bin dengan konfirmasi; nama file divalidasi;
  gambar rusak tidak membuat aplikasi crash.
- Print Screen: hook keyboard HANYA bereaksi pada tombol PrtScn; tombol lain
  tidak dibaca, tidak dicatat dan tidak dikirim ke mana pun. Screenshot hanya
  disimpan di komputer sendiri. Bisa dimatikan kapan saja.
- Hapus Objek berjalan offline; aplikasi tidak terhubung ke internet.
- Studio Kreatif & Kolase berjalan offline; logo/stiker dari file hanya
  dibaca dari komputer sendiri, ukurannya dibatasi agar tidak kehabisan
  memori. Hasil kolase selalu disimpan sebagai file baru.


L. LISENSI KOMPONEN
----------------------------------------------------------
- Microsoft .NET Framework 4.8: redistributable gratis dari Microsoft,
  tunduk pada lisensi Microsoft .NET Framework.
- Inno Setup: gratis (lisensi Inno Setup, jrsoftware.org).

GaleriPro v1.2.3  -  Credit to Danny Lisandy
