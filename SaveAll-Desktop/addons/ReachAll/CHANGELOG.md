# Changelog ReachAll

## v1.5.2 - 2026-12-13
- Baru: pengecualian situs langsung dari popup. Di bawah pilihan negara tampil situs yang sedang dibuka dan tombol "Tanpa VPN": ketuk, maka situs itu selalu memakai koneksi asli walau ReachAll menyala. Ketuk "Pakai VPN" untuk membatalkan.
- alldebrid.com (juga alldebrid.fr dan debrid.it) kini otomatis tanpa VPN, supaya AllDebrid tidak terus meminta konfirmasi lokasi/IP baru. Pengaturan lama tetap; situs ini hanya ditambahkan sekali (bila dihapus, tidak ditambahkan lagi).
- Daftar pengecualian bisa diubah di ⚙ Pengaturan dan ikut tersimpan di Ekspor/Impor cadangan. Cadangan dari versi lama yang diimpor tetap mendapat alldebrid.com.
- Izin baru: activeTab (hanya untuk membaca alamat tab yang sedang dibuka saat popup diklik; tidak ada peringatan izin).

## v1.5.1 - 2026-12-02
- Baru: cadangan pengaturan & favorit. Di ⚙ Pengaturan ada tombol "Ekspor ke file" dan "Impor dari file". Favorit dari file digabung dengan favorit yang sudah ada.
- File cadangan disimpan ke folder Downloads. Saat impor, hanya isi yang valid yang dipakai.

## v1.5.0 - 2026-11-30
- Baru: tab "★ Favorit". Server yang jalan lancar bisa disimpan: saat tersambung, ketuk bintang (☆) di kartu server (maks 20 server).
- Saat menyambung, sambung ulang, atau saat server mati, server favorit diuji dulu (sekaligus, ±7 detik). Bila ada yang hidup langsung tersambung tanpa mencari dari awal; bila semuanya mati, ReachAll mencari server baru seperti biasa.
- Di mode Semua negara dan 8 Terbaik, hanya favorit dari negara yang dipilih yang dicoba dulu.
- Di tab Favorit: klik server untuk menyambung, X untuk menghapus. Server yang 3 kali berturut-turut gagal ditandai "sering gagal" dan ditaruh di bawah.
- Keamanan: tidak ada izin baru dan tidak ada koneksi baru. Favorit hanya disimpan di browser ini; data favorit diperiksa ulang setiap dibaca.

## v1.4.8 - 2026-11-28
- Tampilan popup dirombak: semua muat dalam satu layar (360 x 600), tidak ada lagi bagian yang tertutup atau terpotong. Judul, tombol sambung, kartu server dan credit selalu kelihatan; popup tidak bisa tergulir sendiri lagi.
- Tombol sambung dan status kini sejajar dan lebih ringkas. Daftar Semua negara & 8 Terbaik mengisi sisa tinggi dan bergulir di dalam kotaknya sendiri.
- Mode Otomatis menampilkan kartu penjelasan singkat (tidak ada ruang kosong).
- Pengaturan dan Changelog terbuka sebagai lembar penuh di atas isi, dengan tombol tutup (X) dan tombol Esc.
- Keamanan: hanya perubahan tampilan; tidak ada izin baru, tidak ada koneksi baru. File baru popup-ui.js (kode terbaca, tanpa innerHTML).

## v1.4.1 - 2026-10-29
- Perbaikan untuk addons.mozilla.org: daftar negara, 8 Terbaik dan changelog di popup kini dibuat tanpa innerHTML, sehingga peringatan "Unsafe assignment to innerHTML" hilang.
- Keamanan: nama negara dan pesan server tampil sebagai teks biasa, tidak pernah ditafsirkan sebagai kode HTML.

## v1.4.0 - 2026-10-29
- Ganti nama: LintasVPN kini bernama ReachAll. Pengaturan dan folder pasang tetap sama.
- Baru: pilihan bahasa tampilan Indonesia / Inggris. Klik ID atau EN di bagian atas popup; nama negara, status sambungan dan notifikasi ikut berganti. Pencarian negara bisa memakai nama Indonesia maupun Inggris.
- Bahasa awal mengikuti bahasa browser (Indonesia untuk browser berbahasa Indonesia, selain itu Inggris). Nama add-on di halaman ekstensi juga mengikuti bahasa browser.
- Keamanan: penerjemah hanya mengganti teks di bagian ReachAll sendiri dan tidak menyentuh tulisan credit; tidak ada izin baru.

## v1.3.2 - 2026-10-28
- Paket khusus Chrome Web Store: ReachAll-chromestore-v1.3.2.zip (manifest.json langsung di dalam ZIP, kode terbaca sesuai aturan toko). ZIP utama tidak bisa diupload ke toko karena berisi versi Chrome dan Firefox sekaligus.

## v1.3.1 - 2026-10-28
- Baru: PASANG.bat, pemasang sekali klik untuk Chrome, Opera, Opera GX, Edge, Brave dan Vivaldi. Menyalin add-on ke folder tetap (%LOCALAPPDATA%\Ekstensi\LintasVPN), mencari browser yang terpasang, membuka halaman ekstensinya, dan menyalin lokasi folder ke clipboard; tinggal "Load unpacked" lalu Ctrl+V sekali.
- Versi baru cukup jalankan PASANG.bat lagi lalu klik reload. HAPUS.bat untuk menghapus folder add-on.
- Keamanan: pemasang tidak butuh hak admin, tidak mengunduh apa pun, hanya menulis ke folder Ekstensi miliknya sendiri; HAPUS.bat hanya menghapus folder yang berisi add-on ini.

## v1.3.0 - 2026-10-28
- Perlindungan credit: bila tulisan "Credit to Danny Lisandy" diubah, dihapus, atau disembunyikan (termasuk lewat CSS), ReachAll menampilkan peringatan dan VPN tidak bisa disambung sampai dipasang ulang dari paket asli.
- Versi Chrome/Opera (folder "extension"): kode dikecilkan dan diacak, dan nama pembuat di pemeriksa credit disandikan, sehingga cari-ganti nama di semua file tidak lolos. Versi Firefox tetap kode terbaca (aturan Mozilla) dan dilindungi tanda tangan Mozilla.
- Credit ditambahkan di lebih banyak tempat: keterangan hak cipta di setiap file kode, file LICENSE.txt, judul ikon di toolbar.

## v1.2.0 - 2026-10-28
- Baru: tab "8 Terbaik", berisi 8 negara dengan koneksi terbaik saat ini. Server di ±30 negara diuji langsung, lalu negara diurutkan dari yang tercepat; tiap negara menampilkan kecepatan (ms), jumlah server hidup, dan kualitas sinyal.
- Klik negara di daftar untuk langsung menyambung (memakai server yang baru diukur, jadi lebih cepat). Hasil ukur berlaku 15 menit; tombol "Ukur ulang" untuk mengukur lagi.
- Mode Otomatis kini memakai hasil ukur terbaru bila ada, sehingga langsung tersambung ke server tercepat. Tab "Semua negara" tetap tersedia.
- Server yang mengaku dari negara tertentu tapi ternyata keluar dari negara lain, atau yang membocorkan IP asli, otomatis tidak dipakai.
- Keamanan: menutup celah yang memungkinkan situs web membuat permintaannya keluar tanpa lewat VPN (sehingga IP asli terlihat) dengan menambahkan parameter khusus di alamatnya.
- Keamanan: perintah hanya diterima dari popup ReachAll sendiri; pengaturan (mode, negara, daftar situs langsung) divalidasi.

## v1.1.2 - 2026-10-28
- Perbaikan susunan ZIP: ZIP langsung berisi folder "ReachAll" (tanpa folder berversi tambahan). Hasil ekstrak: ReachAll-v1.1.2 > ReachAll > isi paket.

## v1.1.1 - 2026-10-28
- Susunan ZIP baru: folder "ReachAll" berisi seluruh paket. Folder "ReachAll" tinggal disalin dan DITIMPA ke tempat yang sama setiap ada versi baru.
- README.txt ada di dalam folder aplikasi dan di luar (langsung terlihat saat ZIP dibuka); cara memperbarui di README sudah disesuaikan.

## v1.1.0 - 2026-10-28
- Bisa dipasang di Windows 7: Chrome 109 / Opera lama (Chromium 109) dan Firefox ESR 115 (sebelumnya minimal Chrome 111 / Firefox 128).
- Firefox 115-126: halaman "Beri izin akses situs" muncul otomatis setelah dipasang (versi Firefox itu tidak memberi izin secara otomatis), plus pengingat di popup bila izin belum diberikan.
- Keamanan: tidak ada izin baru; halaman izin hanya meminta akses yang memang sudah tercantum di add-on.

## v1.0.3 - 2026-10-28
- Perbaikan: error "Content Security Policy" di daftar negara (bendera yang gagal dimuat kini disembunyikan dengan benar).
- Paket Firefox kini juga dikirim sebagai file terpisah (`ReachAll-firefox-v1.0.3.zip`).

## v1.0.2 - 2026-10-27
- Menambahkan tulisan "Credit to Danny Lisandy" di popup, data ekstensi (author), README dan installer.

## v1.0.1 - 2026-10-27
- Paket kini berisi README.txt: panduan instalasi langkah demi langkah untuk semua browser.

## v1.0.0 - 2026-10-27
- Rilis pertama: Chrome, Edge, Brave, Opera/Opera GX, Vivaldi (folder `extension`) dan Firefox 128+ (folder `extension-firefox`).
- Mode Otomatis: menguji ratusan server proxy gratis dan memilih yang tercepat.
- Mode Pilih negara: 45 negara; server diverifikasi benar-benar keluar dari negara yang dipilih.
- Pemeriksaan tiap menit dan pindah server otomatis bila server mati.
- Situs bank & e-wallet Indonesia tidak lewat VPN (daftar bisa diubah).
- Cegah kebocoran IP lewat WebRTC dan opsi kill switch.
