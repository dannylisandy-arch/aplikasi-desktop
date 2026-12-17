# Changelog SaveAll (dulu GrabAll / VidGrab)

## v2.23.2 - 2026-12-17
- Perbaikan FileMoon (lanjutan): yang terunduh sebelumnya masih iklan. FileMoon versi baru menyimpan alamat videonya di atribut pemutar (data-hls-url), bukan di JW Player. SaveAll kini membaca atribut itu, mengutamakannya di atas video lain di halaman (iklan), lalu mengunduh video aslinya sebagai MP4.
- Tombol Download di atas video juga memakai alamat dari atribut tersebut.
- Helper tidak berubah (tetap v2.10.2 ke atas).

## v2.23.1 - 2026-12-17
- Perbaikan: video FileMoon (dan situs serupa) kini yang terunduh adalah video aslinya. Sebelumnya yt-dlp hanya menemukan video pratinjau di halaman (terlihat sebagai "HTML5MediaEmbed"), padahal video aslinya diputar JW Player di dalam iframe. Kini SaveAll membaca alamat video dari pemutar itu dan mengunduhnya sebagai MP4.
- Bila pemutarnya baru siap setelah popup dibuka, SaveAll membacanya lagi saat tombol Unduh diklik.
- Helper tidak berubah (tetap v2.10.2 ke atas).

## v2.23.0 - 2026-12-02
- Perbaikan: video di Lulustream (dan situs serupa yang memakai JW Player / Video.js, mis. Filemoon, Streamwish, Vidhide) kini terbaca. Bila yt-dlp tidak mengenali halamannya, SaveAll membaca alamat video langsung dari pemutar di halaman, lalu pilihan kualitas dan tombol Unduh tampil seperti biasa (hasil MP4).
- Tombol Download di atas video juga bekerja di situs seperti itu, tanpa harus menyalakan "Tangkap stream" lebih dulu.
- Helper tidak berubah (tetap v2.10.2 ke atas).

## v2.12.3 - 2026-10-30
- Perbaikan: error "Cannot create item with duplicate id vg-file" di halaman ekstensi tidak muncul lagi. Menu klik kanan kini dibuat ulang secara berurutan saat add-on diperbarui dan saat bahasa dimuat.
- Helper tidak berubah (tetap v2.4.3).

## v2.12.2 - 2026-10-30
- Perbaikan: gambar yang alamatnya tanpa akhiran file (mis. gambar X/Twitter ...?format=jpg) kini dikenali sebagai JPG/PNG. Menu "Simpan ke" menampilkan jenisnya dan pilihan "Ingat: file JPG berikutnya langsung ke folder ini", jadi gambar bisa punya folder sendiri.
- Catatan: folder di menu "Simpan ke" yang bertanda "Terakhir dipakai" hanya saran, bukan tujuan otomatis.
- Helper tidak berubah (tetap v2.4.3).

## v2.12.1 - 2026-10-29
- Perbaikan untuk addons.mozilla.org: semua tampilan di popup, Manajer Unduhan dan tombol di atas video kini dipasang lewat pembersih HTML (tanpa innerHTML), sehingga peringatan "Unsafe assignment to innerHTML" hilang.
- Keamanan: pembersih HTML membuang skrip, atribut on* dan alamat javascript: sebelum ditampilkan, sebagai lapisan tambahan di atas escape yang sudah ada.
- Helper tidak berubah (tetap v2.4.3).

## v2.12.0 - 2026-10-29
- Ganti nama: GrabAll kini bernama SaveAll. Riwayat, pengaturan, helper dan folder pasang tetap sama, tidak ada yang hilang.
- Baru: pilihan bahasa tampilan Indonesia / Inggris. Klik ID atau EN di bagian atas popup atau Manajer Unduhan; menu klik kanan, tombol di atas video, notifikasi dan pesan error ikut berganti.
- Bahasa awal mengikuti bahasa browser (Indonesia untuk browser berbahasa Indonesia, selain itu Inggris). Nama add-on di halaman ekstensi juga mengikuti bahasa browser.
- Keamanan: penerjemah hanya mengganti teks yang tampil di bagian SaveAll sendiri, tidak pernah mengubah halaman web yang Anda buka, dan tidak menyentuh tulisan credit.
- Helper tidak berubah (tetap v2.4.3).

## v2.11.0 - 2026-10-29
- Baru: riwayat unduhan dan pengaturan (lokasi tersimpan, kategori folder, folder yang diingat, pengaturan torrent, dll) kini dicadangkan otomatis oleh helper di komputer (%LOCALAPPDATA%\GrabAll\state.json).
- Bila SaveAll dipasang ulang atau dimuat dari folder lain (yang membuat data di browser terhapus), riwayat dan pengaturan dipulihkan otomatis saat browser dibuka.
- Privasi: cadangan hanya disimpan di komputer Anda sendiri, tidak dikirim ke mana pun; cookie/login tidak ikut dicadangkan.
- Helper berubah (v2.4.3): jalankan `helper\install.bat` sekali lagi.

## v2.10.4 - 2026-10-29
- Perbaikan: link torrent yang alamatnya tidak berakhiran .torrent (mis. download.php/...) kini dikenali. Saat klik kanan → Unduh link ini, SaveAll memeriksa link itu dengan koneksi browser (memakai login Anda); bila isinya torrent, langsung diunduh sebagai torrent.
- Perbaikan: bila situs mengirim halaman web (halaman login, verifikasi Cloudflare, atau link kedaluwarsa) dan bukan file, SaveAll tidak lagi menyimpannya sebagai file .htm. Unduhan ditandai gagal dengan penjelasan, dan file .htm-nya dihapus.
- Tidak ada perubahan helper (tetap v2.4.2).

## v2.10.3 - 2026-10-29
- Perbaikan: setelah menjalankan `helper\install.bat`, SaveAll kini otomatis memakai helper baru tanpa perlu menutup browser (sebelumnya muncul "Helper versi lama" sampai browser ditutup).
- Perbaikan tampilan: panel "Buka file .torrent" tidak lagi memunculkan scrollbar ke samping.
- Tidak ada perubahan helper (tetap v2.4.2).

## v2.10.2 - 2026-10-29
- Baru: buka file .torrent yang sudah ada di komputer. Klik tombol 🧲 di popup SaveAll atau "Buka .torrent" di Manajer Unduhan, pilih file-nya (bisa beberapa sekaligus, maks 20), lalu klik folder tujuan.
- Seret & lepas: tarik file .torrent dari Windows Explorer ke jendela Manajer Unduhan.
- Aturan folder sama seperti torrent dari link: folder TORRENT yang diingat langsung dipakai; torrent berisi banyak file tetap bisa dipilih isinya.
- Keamanan: hanya file berformat .torrent asli (maks 20 MB) yang diterima; perintah ini hanya bisa dari halaman SaveAll sendiri, tidak dari situs web.
- Helper berubah sedikit (v2.4.2): jalankan `helper\install.bat` sekali lagi.

## v2.10.1 - 2026-10-29
- Perbaikan: file .torrent dari situs yang diblokir provider (mis. nyaa.si, error "CERTIFICATE_VERIFY_FAILED / Hostname mismatch") kini tetap bisa diunduh. File .torrent diambil lewat koneksi browser Anda (yang bisa membuka situsnya), lalu diteruskan ke helper. File sementara di folder unduhan browser dihapus otomatis.
- Unduhan .torrent yang diambil alih dari browser kini dikenali walau alamatnya tidak berakhiran .torrent.
- Mesin torrent memakai DNS publik (1.1.1.1 / 8.8.8.8) untuk menghubungi tracker, agar tidak ikut diblokir DNS provider.
- Keamanan: lokasi file lokal untuk helper hanya bisa diisi SaveAll sendiri, bukan dari halaman web; isi .torrent diperiksa formatnya dan dibatasi 20 MB.
- Helper berubah sedikit (v2.4.1): jalankan `helper\install.bat` sekali lagi.

## v2.10.0 - 2026-10-29
- **Baru: unduh torrent & link magnet.** Klik link magnet / file .torrent (atau klik kanan → Unduh link ini) → menu "Simpan ke" SaveAll; aturan folder sama seperti file lain (bisa diingat untuk jenis TORRENT).
- Torrent berisi banyak file: pilih file yang mau diunduh di Manajer Unduhan (dengan ukuran tiap file).
- Progres: kecepatan, sisa waktu, jumlah peer & seed. Bisa dijeda, dilanjutkan (juga setelah browser ditutup), dan dibatalkan (file setengah jadi dihapus).
- Berbagi balik (seeding) bisa diatur: berhenti saat selesai (default), sampai rasio 1.0 atau 2.0 (maks 4 jam).
- Menu link magnet: "Buka di aplikasi torrent lain"; untuk link .torrent ada "Simpan file .torrent saja". Penangkapan klik magnet bisa dimatikan di Pengaturan.
- Keamanan: mesin torrent (aria2) hanya bisa dikendalikan dari komputer sendiri (127.0.0.1) dengan kata sandi acak per sesi; hanya link magnet/.torrent yang diterima; batal hanya menghapus file torrent itu sendiri di dalam folder tujuannya; jenis unduhan yang dikirim ke helper kini dibatasi daftar tetap.
- **Helper berubah (v2.4.0, menambah aria2): jalankan `helper\install.bat` sekali lagi.**

## v2.9.2 - 2026-10-28
- Perbaikan: klik kanan link di tab yang sudah terbuka sebelum SaveAll dipasang/diperbarui kini tetap memunculkan menu "Simpan ke" SaveAll (menunya disisipkan otomatis), tidak lagi jatuh ke jendela pilih folder Windows. Tidak perlu F5.
- Tombol SaveAll versi lama yang tertinggal di tab terbuka tidak tampil lagi setelah SaveAll diperbarui.
- Izin baru "scripting" (tanpa peringatan tambahan): hanya dipakai untuk menyisipkan menu SaveAll ke tab yang Anda klik kanan.

## v2.9.1 - 2026-10-28
- Baru: PASANG.bat, pemasang sekali klik untuk Chrome, Opera, Opera GX, Edge, Brave dan Vivaldi. Menyalin add-on ke folder tetap (%LOCALAPPDATA%\Ekstensi\GrabAll), memasang helper, mencari browser yang terpasang, membuka halaman ekstensinya, dan menyalin lokasi folder ke clipboard; tinggal "Load unpacked" lalu Ctrl+V sekali.
- Versi baru cukup jalankan PASANG.bat lagi lalu klik reload. HAPUS.bat untuk menghapus folder add-on.
- Keamanan: pemasang tidak butuh hak admin, tidak mengunduh apa pun, hanya menulis ke folder Ekstensi miliknya sendiri; HAPUS.bat hanya menghapus folder yang berisi add-on ini.

## v2.9.0 - 2026-10-28
- Baru: klik kanan link -> "⬇ Unduh link ini (SaveAll)" memunculkan menu "Simpan ke" SaveAll langsung di posisi kursor (bukan lagi jendela pilih folder Windows). Aturannya sama dengan tombol di atas video: daftar lokasi, ingat per jenis file, dan kategori.
- Jenis file yang sudah diingat (mis. MP4 -> Extra) langsung terunduh tanpa menu; progresnya tampil sebentar di dekat kursor, lalu lanjut di Manajer Unduhan.
- Menu klik kanan baru: "📂 Unduh link ini ke folder lain..." (sekali ini saja), dan "🎬 Unduh video dari link ini" / "Unduh audio MP3" kini juga memakai menu yang sama (pilihan kualitas lewat ▾).
- Berlaku juga untuk link di dalam iframe. Halaman yang dibuka sebelum SaveAll dipasang/diperbarui memakai cara lama sampai dimuat ulang (F5).
- Keamanan: hanya link http/https yang diproses; folder tetap divalidasi dan lokasi jaringan ditolak.

## v2.8.0 - 2026-10-28
- Baru: "Simpan ke folder lain..." selalu tersedia, walaupun jenis file sudah otomatis. Di tombol atas video/gambar: menu ▾ -> Simpan ke folder lain..., atau Shift+klik tombol Unduh. Di popup: tautan di bawah tombol Unduh.
- Pilihan ini hanya untuk unduhan itu saja ("Sekali ini saja. Biasanya otomatis ke Extra."); folder otomatis tidak berubah. Centang "Jadikan folder otomatis MP4 yang baru" bila ingin menggantinya.
- Setelah unduhan otomatis, popup mengingatkan cara memilih folder lain.
- Keamanan: tidak ada perintah atau izin baru; aturan pengirim, validasi folder, dan penolakan lokasi jaringan tetap berlaku.

## v2.7.0 - 2026-10-28
- Baru: SaveAll mengingat folder per jenis file. Pertama kali mengunduh suatu jenis (mis. MP4), pilih folder di menu "Simpan ke"; berikutnya file MP4 langsung masuk ke folder itu tanpa ditanya. Jenis file yang belum pernah diunduh tetap ditanya sekali.
- Menu "Simpan ke" menampilkan jenis filenya (mis. MP4) dan centang "Ingat: file MP4 berikutnya langsung ke folder ini" (menyala sejak awal; matikan untuk pilihan sekali saja).
- Berlaku juga untuk klik kanan dan unduhan browser yang diambil alih (folder yang dipilih di jendela pilih folder ikut diingat).
- Pengaturan -> "Jenis file yang diingat": lihat daftar jenis & foldernya, hapus satu (tanya lagi lain kali), "Lupakan semua", atau matikan fitur ini. Kategori yang diatur sendiri tetap didahulukan.
- Keamanan: daftar hanya bisa diubah dari popup SaveAll; jenis file & folder divalidasi; lokasi jaringan tidak pernah diingat.

## v2.6.0 - 2026-10-28
- Perlindungan credit: bila tulisan "Credit to Danny Lisandy" diubah, dihapus, atau disembunyikan (termasuk lewat CSS), SaveAll menampilkan peringatan dan mengunduh berhenti sampai dipasang ulang dari paket asli.
- Versi Chrome/Opera (folder "extension"): kode dikecilkan dan diacak, dan nama pembuat di pemeriksa credit disandikan, sehingga cari-ganti nama di semua file tidak lolos. Versi Firefox tetap kode terbaca (aturan Mozilla) dan dilindungi tanda tangan Mozilla.
- Credit ditambahkan di lebih banyak tempat: keterangan hak cipta di setiap file kode, file LICENSE.txt, panel "Simpan ke" di atas video/gambar.

## v2.5.0 - 2026-10-28
- Baru: Folder otomatis per jenis file (seperti kategori IDM). Contoh: mp4/mkv/avi ke folder Film, exe/msi ke folder Installer, zip/rar ke folder Arsip. Jenis yang punya folder langsung disimpan ke sana tanpa ditanya.
- 6 kategori bawaan (Video, Audio, Program, Arsip, Dokumen, Gambar), bisa ditambah hingga 10. Nama, daftar jenis file, dan folder tiap kategori bisa diubah. Folder dipilih dari Daftar lokasi simpan, lewat "Pilih folder lain...", atau diketik.
- Berlaku untuk tombol di atas video/gambar, popup, klik kanan, dan unduhan browser yang diambil alih. Video yt-dlp mengikuti kategori Video, Audio MP3/M4A mengikuti kategori Audio.
- Bila Anda memilih folder sendiri di menu "Simpan ke", pilihan Anda yang dipakai. Jenis yang dobel di dua kategori diberi peringatan; yang dipakai kategori paling atas.
- Keamanan: aturan kategori hanya bisa diubah dari popup SaveAll; nama, jenis file, dan folder divalidasi; lokasi jaringan ditolak.

## v2.4.2 - 2026-10-28
- Perbaikan susunan ZIP: ZIP langsung berisi folder "SaveAll" (tanpa folder berversi tambahan). Hasil ekstrak: SaveAll-v2.4.2 > SaveAll > isi paket.

## v2.4.1 - 2026-10-28
- Susunan ZIP baru: folder "SaveAll" berisi seluruh paket. Folder "SaveAll" tinggal disalin dan DITIMPA ke tempat yang sama setiap ada versi baru.
- README.txt ada di dalam folder aplikasi dan di luar (langsung terlihat saat ZIP dibuka); cara memperbarui di README sudah disesuaikan.

## v2.4.0 - 2026-10-28
- Baru: Daftar lokasi simpan, hingga 8 folder tetap dengan nama sendiri (mis. Film, Musik, Kerja). Muncul di menu "Simpan ke" setiap kali mengunduh, baik di tombol atas video/gambar maupun di popup.
- Atur di Pengaturan -> "Daftar lokasi simpan": tambah dengan mengetik lokasi atau "Pilih folder...", ubah nama, ubah urutan, dan hapus.
- Di menu "Simpan ke" popup, folder yang baru dipakai bisa langsung dimasukkan ke daftar dengan tombol bintang.
- Keamanan: daftar lokasi hanya bisa diubah dari popup SaveAll (bukan dari halaman web), lokasi divalidasi, dan lokasi jaringan ditolak; unduhan juga tidak bisa diarahkan ke lokasi jaringan.

## v2.3.0 - 2026-10-28
- Bisa dipasang di Windows 7: Chrome 109 / Opera lama (Chromium 109) dan Firefox ESR 115 (sebelumnya minimal Chrome 111 / Firefox 128).
- Firefox 115-126: halaman "Beri izin akses situs" muncul otomatis setelah dipasang (versi Firefox itu tidak memberi izin secara otomatis), plus pengingat di popup bila izin belum diberikan.
- Telegram Web tetap berfungsi di browser lama: skrip pengambil video menyisipkan dirinya sendiri ke halaman bila browser belum mendukung "MAIN world".
- Installer helper: mendukung Python 3.8 (versi terakhir untuk Windows 7), mengenali Windows 7/8, memberi petunjuk memasang Python 3.8.10, memakai ffmpeg 32-bit di Windows 32-bit, dan melewati Deno (tidak tersedia untuk Windows 7).
- Catatan Windows 7: unduh YouTube kemungkinan besar tidak berfungsi (yt-dlp terbaru & Deno butuh Windows 10). Unduhan file, gambar, Telegram dan banyak situs lain tetap bisa.
- Keamanan: tidak ada izin baru; skrip yang dibuka untuk halaman hanya bisa diakses web.telegram.org dan tidak membawa data apa pun.

## v2.2.0 - 2026-10-28
- Manajer Unduhan: unduhan yang sudah selesai kini hanya menampilkan riwayat & lokasi file (path lengkap), ukuran, dan waktu selesai. Progres, kecepatan, dan koneksi hanya tampil saat masih berjalan.
- Riwayat unduhan disimpan permanen (sampai 300 entri), tetap ada setelah browser ditutup. Tab "Riwayat", tombol "Salin" lokasi, "Hapus dari riwayat", dan "Bersihkan riwayat" (file tidak ikut terhapus).
- Perbaikan: unduhan yang diteruskan ke browser (butuh login, mis. AllDebrid) tidak lagi langsung ditandai selesai. Progres dipantau sampai benar-benar selesai, dan lokasi file yang tampil adalah lokasi asli dari browser (sebelumnya menampilkan folder SaveAll yang salah).
- Keamanan: perintah ke background hanya diterima dari bagian SaveAll sendiri; tombol di halaman web hanya boleh membuka/membatalkan unduhannya sendiri.
- Keamanan: lokasi jaringan (`\\\\server\\...`) tidak pernah dibuka, mencegah kebocoran login Windows.
- Helper diperbarui ke v2.2.0 (jalankan install.bat lagi untuk perlindungan lokasi jaringan; tanpa itu fitur lain tetap jalan).

## v2.1.2 - 2026-10-28
- Privasi: cookie login tidak lagi disimpan (bahkan sementara) di data daftar unduhan. Saat "Lanjutkan", cookie diambil ulang langsung dari browser.
- Penegasan: SaveAll tidak pernah membaca atau menyimpan username/password situs mana pun.
- Tidak ada perubahan helper (tidak perlu menjalankan install.bat lagi).

## v2.1.1 - 2026-10-28
- Perbaikan: link yang butuh login (mis. AllDebrid, layanan debrid, hosting file) kini otomatis diteruskan ke browser yang memakai login Anda, lalu link file aslinya ditangkap lagi untuk unduhan cepat 8 koneksi.
- Berlaku juga untuk klik kanan "Unduh file dari link ini", bukan hanya unduhan yang diambil alih otomatis.
- Pesan error lebih jelas untuk halaman yang bukan video dan link yang butuh login.
- Tidak ada perubahan helper (tidak perlu menjalankan install.bat lagi).

## v2.1.0 - 2026-10-28
- **Baru: Manajer Unduhan ala IDM** - jendela proses yang terbuka otomatis saat unduhan dimulai.
- Menampilkan nama file, progres besar, ukuran & terunduh, kecepatan, sisa waktu, jumlah koneksi, dan folder tujuan.
- Bilah per koneksi: lihat 8 bagian file terunduh bersamaan.
- Tombol Jeda/Lanjutkan, Batal, Buka file, Buka folder; daftar semua unduhan dengan filter Berjalan/Selesai/Gagal.
- File program (exe, msi, skrip) tidak dijalankan otomatis dari "Buka file" demi keamanan; foldernya yang dibuka.
- Bisa dibuka kapan saja lewat tombol ⬇ di popup; jendela otomatis bisa dimatikan di Pengaturan atau di jendela manajer.
- **Helper berubah: jalankan `helper\install.bat` sekali lagi.**

## v2.0.4 - 2026-10-28
- Panel "Simpan ke" lebih jelas: ada petunjuk "Klik folder untuk mulai mengunduh" dan tombol "Unduh di sini" di setiap folder.
- Tidak ada perubahan helper (tidak perlu menjalankan install.bat lagi).

## v2.0.3 - 2026-10-28
- Perbaikan posisi: menu kualitas dan panel "Simpan ke" di atas video kini selalu tampil utuh di layar (bergeser bila dekat tepi, membuka ke atas bila dekat bawah layar).
- Perbaikan tampilan alamat folder (garis miring kini di posisi yang benar).
- Tidak ada perubahan helper (tidak perlu menjalankan install.bat lagi).

## v2.0.2 - 2026-10-28
- Perbaikan tampilan: tanda panah di Pengaturan (Unduhan file) sebelumnya tampil sebagai kode.
- Paket Firefox kini juga dikirim sebagai file terpisah (`GrabAll-firefox-v2.0.2.zip`) agar tidak tertukar saat upload ke addons.mozilla.org.
- Tidak ada perubahan helper (tidak perlu menjalankan install.bat lagi).

## v2.0.1 - 2026-10-27
- **Keamanan:** cookie login tidak lagi ikut terkirim ke domain lain (saat file dialihkan ke server lain, atau saat mengunduh banyak gambar sekaligus).
- **Keamanan:** helper hanya menerima alamat http/https dan memisahkan alamat dari opsi program.
- Log helper dibatasi sekitar 1 MB.
- **Helper berubah: jalankan `helper\install.bat` sekali lagi.**

## v2.0.0 - 2026-10-27
- **Ganti nama: VidGrab → SaveAll**, karena kini mengunduh video, audio, gambar, galeri dan file.
- Pengaturan lama tetap terbawa (ID ekstensi Chrome tidak berubah).
- Helper ikut berganti nama (`com.graball.host`, folder `%LOCALAPPDATA%\GrabAll`). Installer otomatis memindahkan ffmpeg/Deno
  yang sudah ada (tidak perlu unduh ulang), menghapus pendaftaran helper VidGrab lama, dan membersihkan foldernya.
- Folder default kini `Downloads\SaveAll`.
- **Jalankan `helper\install.bat` sekali lagi.**
- Catatan: versi di bawah ini dirilis dengan nama VidGrab.

## v1.4.0 - 2026-10-27
- **Unduhan file biasa ala IDM**: 8 koneksi sekaligus (bisa 4/16), bisa dijeda & dilanjutkan, aman bila koneksi putus.
- **Ambil alih unduhan browser** otomatis untuk jenis file pilihan (zip, rar, exe, pdf, mp4, dll). Bila server menolak, kembali ke unduhan browser.
- Klik kanan: unduh file dari link, unduh gambar, unduh semua gambar di halaman.
- **Gambar**: tombol unduh di atas gambar; "Semua gambar di halaman"; "Semua foto di postingan" (Instagram, X, Pinterest, Reddit, dll lewat gallery-dl); grid pilih gambar di popup.
- **Playlist & channel YouTube**: unduh seluruhnya ke folder playlist dengan nomor urut.
- **Audio**: MP3 terbaik, MP3 128 kbps, M4A asli (dengan cover & info lagu). **Subtitle** .srt (default Indonesia & Inggris) dan **thumbnail**, bisa disertakan atau diunduh saja.
- **Telegram Web**: kini juga foto dan pesan suara/audio.
- Perbaikan: kotak "Tampilkan tombol unduh di atas video" di Pengaturan kini berfungsi.
- **Helper berubah (v1.4.0, tambah gallery-dl): jalankan `helper\install.bat` sekali lagi.**

## v1.3.1 - 2026-10-27
- Menambahkan tulisan "Credit to Danny Lisandy" di popup, data ekstensi (author), README dan installer.
- Tidak ada perubahan helper (tidak perlu menjalankan install.bat lagi).

## v1.3.0 - 2026-10-27
- Pilih lokasi simpan saat mengunduh: menu "Simpan ke" berisi folder terakhir (sekali klik) dan "Pilih folder lain" (jendela pilih folder Windows/Mac/Linux).
- Opsi "Selalu simpan di sini, jangan tanya lagi"; lokasi terakhir selalu diingat.
- Pengaturan: "Tanya setiap kali" atau "Selalu simpan ke folder ini", plus tombol Ubah...
- Telegram: jendela "Simpan sebagai" browser yang mengingat folder terakhir; file ditulis langsung ke disk.
- **Helper berubah (v1.3.0): jalankan `helper\install.bat` sekali lagi.**

## v1.2.1 - 2026-10-27
- Paket kini berisi README.txt: panduan instalasi langkah demi langkah (Windows, Mac/Linux, semua browser).
- Tidak ada perubahan helper (tidak perlu menjalankan install.bat lagi).

## v1.2.0 - 2026-10-27
- Tombol unduh melayang di atas video (muncul saat kursor di atas video) di semua situs, termasuk video yang disematkan.
- Menu kualitas langsung di tombol: terbaik, 1080p, 720p, 480p, 360p, Audio MP3 (pilihan terakhir diingat).
- Progres unduhan tampil di tombol; klik saat berjalan untuk batal, klik setelah selesai untuk buka folder.
- Tombol bisa disembunyikan per situs atau dimatikan total di Pengaturan.
- Di X/Twitter, video di timeline otomatis diarahkan ke postingan aslinya.

## v1.1.0 - 2026-10-27
- Dukungan Opera (termasuk Opera GX) dan Vivaldi: ekstensi yang sama, helper otomatis didaftarkan.
- Versi Firefox (folder `extension-firefox`, Firefox 128+); helper didaftarkan juga untuk Firefox.
- Teks petunjuk tidak lagi khusus Chrome.

## v1.0.3 - 2026-10-27
- Video sensitif/18+ di X, video YouTube dengan batasan umur, dan konten yang butuh login kini bisa diunduh memakai login Anda sendiri.
- Izin login diminta per situs (tombol "Pakai login saya"); cookie hanya dikirim ke helper lokal dan file sementaranya langsung dihapus.
- Pengaturan: daftar situs yang memakai login, bisa dicabut kapan saja.

## v1.0.2 - 2026-10-27
- Popup: bila halaman tidak berisi video, pilihan kualitas dan tombol Unduh disembunyikan.
- Pesan error lebih jelas (tidak ada video, video privat/member, video tidak tersedia).

## v1.0.1 - 2026-10-27
- Installer Windows: ffmpeg dan Deno diunduh langsung dari GitHub ke `%LOCALAPPDATA%\GrabAll\bin`, tidak lagi gagal karena error sertifikat sumber msstore di winget.
- winget hanya sebagai cadangan, dikunci ke `--source winget`.
- Helper mencari ffmpeg/Deno juga di folder bin miliknya sendiri.

## v1.0.0 - 2026-10-27
- Rilis pertama.
- YouTube (video, Shorts, YouTube Music) via helper yt-dlp: pilihan kualitas sampai 4K dan audio MP3.
- Ribuan situs lain yang didukung yt-dlp, termasuk link publik t.me.
- Telegram Web (/k/ dan /a/): tombol "Unduh video" di pojok kanan bawah saat video terbuka.
- Daftar unduhan dengan progres, kecepatan, sisa waktu, batal, dan buka folder.
- Menu klik kanan: unduh dari link / halaman, atau ambil MP3.
- Pengaturan folder simpan dan tombol perbarui yt-dlp.
- Installer helper otomatis untuk Windows (Python, yt-dlp, ffmpeg, Deno) serta Mac/Linux.
