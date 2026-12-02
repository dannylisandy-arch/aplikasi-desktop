# Changelog ShieldAll

## v1.5.4 - 2026-12-02
- Baru: cadangan pengaturan. Di ⚙ Pengaturan ada tombol "Ekspor ke file" dan "Impor dari file" untuk menyimpan dan memulihkan pengaturan, situs yang dikecualikan, elemen yang disembunyikan dan situs yang dipercaya.
- File cadangan disimpan ke folder Downloads. Saat impor, hanya isi yang valid yang dipakai.

## v1.5.2 - 2026-10-30
- Tampilan: keterangan "Situs palsu bank & e-wallet" kini tanpa daftar nama merek (aturan Chrome Web Store tentang kata kunci berlebihan). Perlindungannya tidak berubah.
- Deskripsi toko, screenshot dan gambar promo diperbarui tanpa deretan nama merek.

## v1.5.1 - 2026-10-29
- Perbaikan untuk addons.mozilla.org: daftar di popup (changelog, elemen yang disembunyikan, situs dikecualikan, situs dipercaya) kini dibuat tanpa innerHTML, sehingga peringatan "Unsafe assignment to innerHTML" hilang.
- Keamanan: nama situs & elemen tampil sebagai teks biasa, tidak pernah ditafsirkan sebagai kode HTML.

## v1.5.0 - 2026-10-29
- Ganti nama: TanpaIklan kini bernama ShieldAll, karena perlindungannya kini lebih dari iklan (pelacak, phishing, situs palsu, virus & unduhan berbahaya). Pengaturan dan folder pasang tetap sama.
- Baru: pilihan bahasa tampilan Indonesia / Inggris. Klik ID atau EN di bagian atas popup; halaman peringatan situs berbahaya dan pemilih elemen ikut berganti.
- Bahasa awal mengikuti bahasa browser (Indonesia untuk browser berbahasa Indonesia, selain itu Inggris). Nama add-on di halaman ekstensi & toko juga mengikuti bahasa browser.
- Keamanan: penerjemah hanya mengganti teks di bagian ShieldAll sendiri, tidak pernah mengubah halaman web yang Anda buka, dan tidak menyentuh tulisan credit.

## v1.4.2 - 2026-10-28
- Paket khusus Chrome Web Store: ShieldAll-chromestore-v1.4.2.zip (manifest.json langsung di dalam ZIP, kode terbaca sesuai aturan toko). ZIP utama tidak bisa diupload ke toko karena berisi versi Chrome dan Firefox sekaligus.
- Folder store/: 4 screenshot 1280x800, kebijakan privasi (privacy.html), dan CHROME-WEB-STORE.txt berisi semua isian formulir toko (deskripsi, kategori, alasan tiap izin, jawaban privasi).

## v1.4.1 - 2026-10-28
- Baru: PASANG.bat, pemasang sekali klik untuk Chrome, Opera, Opera GX, Edge, Brave dan Vivaldi. Menyalin add-on ke folder tetap (%LOCALAPPDATA%\Ekstensi\TanpaIklan), mencari browser yang terpasang, membuka halaman ekstensinya, dan menyalin lokasi folder ke clipboard; tinggal "Load unpacked" lalu Ctrl+V sekali.
- Versi baru cukup jalankan PASANG.bat lagi lalu klik reload. HAPUS.bat untuk menghapus folder add-on.
- Keamanan: pemasang tidak butuh hak admin, tidak mengunduh apa pun, hanya menulis ke folder Ekstensi miliknya sendiri; HAPUS.bat hanya menghapus folder yang berisi add-on ini.

## v1.4.0 - 2026-10-28
- Baru: Keamanan. Blokir situs penipuan (phishing) dan situs penyebar virus memakai daftar publik (OpenPhish, PhishTank, URLhaus) berisi lebih dari 27 ribu situs, diperbarui otomatis tiap 12 jam.
- Baru: Deteksi situs palsu yang meniru bank & e-wallet (BCA, BRI, Mandiri, BNI, BSI, DANA, OVO, GoPay, Shopee, Tokopedia, dll.) dan layanan populer: salah ketik (kIikbca.com), huruf asing yang mirip, alamat resmi dipakai sebagai awalan (klikbca.com.login-aman.top), atau nama merek + kata pancingan (bca-hadiah.xyz).
- Baru: Periksa unduhan program (exe, msi, apk, dll.): file bernama dobel (faktur.pdf.exe) atau dari situs berbahaya dibatalkan; program yang diunduh tanpa enkripsi (http) dijeda dan ditanyakan dulu.
- Halaman peringatan berbahasa Indonesia dengan tombol "Kembali ke tempat aman"; ada pilihan "tetap buka" (sekali) dan "selalu percaya situs ini" untuk situs resmi yang terdeteksi keliru. Daftar situs yang dipercaya bisa dihapus di Pengaturan.
- Popup: kartu "Keamanan" (sakelar tiap fitur, jumlah situs dalam daftar, jumlah pemblokiran, tombol "Perbarui sekarang") dan status keamanan situs yang sedang dibuka.
- Privasi: pemeriksaan dilakukan di komputer/HP Anda; alamat situs yang dibuka tidak dikirim ke mana pun.
- Izin baru: "alarms" (pembaruan daftar tiap 12 jam) dan "downloads" (memeriksa unduhan). Di Firefox Android pemeriksaan unduhan tidak tersedia; perlindungan situs tetap jalan.
- Keamanan: perintah keamanan hanya diterima dari halaman ShieldAll sendiri; alamat & nama situs divalidasi; "tetap buka" hanya untuk alamat http/https.

## v1.3.0 - 2026-10-28
- Bisa dipakai di HP Android lewat Firefox untuk Android (versi 120 ke atas). Paket Firefox kini ditandai cocok untuk Firefox Android; saat upload ke AMO centang juga "Firefox for Android".
- Tampilan popup menyesuaikan lebar layar HP, dengan tombol dan sakelar yang lebih besar untuk jari.
- Pemilih elemen bisa dipakai dengan ketuk di layar sentuh: ketuk bagian yang mengganggu (ketuk lagi untuk ganti), lalu "Sembunyikan". Bilahnya melebar dan pindah baris di layar kecil.
- Iklan YouTube versi HP (m.youtube.com) ikut dibuang/dilewati.
- Keamanan: tidak ada izin atau perintah baru; semua validasi sebelumnya tetap berlaku.

## v1.2.0 - 2026-10-28
- Perlindungan credit: bila tulisan "Credit to Danny Lisandy" diubah, dihapus, atau disembunyikan (termasuk lewat CSS), ShieldAll menampilkan peringatan dan pemblokiran iklan dimatikan sampai dipasang ulang dari paket asli.
- Versi Chrome/Opera (folder "extension"): kode dikecilkan dan diacak, dan nama pembuat di pemeriksa credit disandikan, sehingga cari-ganti nama di semua file tidak lolos. Versi Firefox tetap kode terbaca (aturan Mozilla) dan dilindungi tanda tangan Mozilla.
- Credit ditambahkan di lebih banyak tempat: keterangan hak cipta di setiap file kode, file LICENSE.txt, toolbar pemilih elemen.
- Daftar filter kini dinyalakan oleh background setelah pemeriksaan credit (tidak lagi otomatis dari manifest).

## v1.1.3 - 2026-10-28
- Perbaikan susunan ZIP: ZIP langsung berisi folder "ShieldAll" (tanpa folder berversi tambahan). Hasil ekstrak: ShieldAll-v1.1.3 > ShieldAll > isi paket.

## v1.1.2 - 2026-10-28
- Susunan ZIP baru: folder "ShieldAll" berisi seluruh paket. Folder "ShieldAll" tinggal disalin dan DITIMPA ke tempat yang sama setiap ada versi baru.
- README.txt ada di dalam folder aplikasi dan di luar (langsung terlihat saat ZIP dibuka); cara memperbarui di README sudah disesuaikan.

## v1.1.1 - 2026-10-28
- Perbaikan: paket Firefox ditolak AMO ("File is too large to parse"). Daftar filter kini dipecah menjadi beberapa file kecil (maks 3 MB; batas AMO 5 MB). Jumlah aturan tetap sama.
- Perbaikan: file sisa pengujian (_metadata) tidak lagi ikut terkemas, sehingga ukuran ZIP jauh lebih kecil.

## v1.1.0 - 2026-10-28
- Bisa dipasang di Windows 7: Chrome 109 / Opera lama (Chromium 109) dan Firefox ESR 115 (sebelumnya minimal Chrome 111 / Firefox 128).
- Firefox 115-126: halaman "Beri izin akses situs" muncul otomatis setelah dipasang (versi Firefox itu tidak memberi izin secara otomatis), plus pengingat di popup bila izin belum diberikan.
- Iklan YouTube di Firefox lama: bila browser belum mendukung "MAIN world", skrip pembuang iklan menyisipkan dirinya sendiri; iklan yang lolos tetap dilewati otomatis.
- Chrome 109: bila browser menolak jumlah aturan yang besar, perlindungan iklan tetap aktif dan popup memberi tahu.
- Keamanan: tidak ada izin baru; skrip yang dibuka untuk halaman hanya bisa diakses youtube.com dan tidak membawa data apa pun.

## v1.0.1 - 2026-10-28
- Keamanan: perintah ke background hanya diterima dari popup & pemilih elemen milik ShieldAll sendiri.
- Keamanan: elemen pilihan pengguna divalidasi sebelum dijadikan CSS; situsnya diambil dari tab, bukan dari isi pesan.
- Keamanan: hanya pengaturan yang dikenal yang bisa diubah; nama situs yang dikecualikan divalidasi.
- Izin dikurangi (activeTab tidak dipakai, dihapus).

## v1.0.0 - 2026-10-28
- Rilis pertama: Chrome, Edge, Brave, Opera/Opera GX, Vivaldi (folder `extension`) dan Firefox 128+ (folder `extension-firefox`).
- Blokir iklan (EasyList + ABPindo untuk iklan situs Indonesia) dan pelacak (EasyPrivacy) di level jaringan.
- Sembunyikan kotak iklan yang tersisa (aturan umum + khusus ribuan situs).
- Iklan YouTube: data iklan dibuang dari pemutar; bila tetap muncul, iklan dilewati otomatis.
- Pengecualian per situs, hitungan iklan yang diblokir per halaman, dan "Pilih elemen untuk disembunyikan".
