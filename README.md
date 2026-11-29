# aplikasi-desktop

Installer aplikasi desktop Windows buatan Danny Lisandy. Credit to Danny Lisandy.

Unduh installer di **Releases → installer**:
https://github.com/dannylisandy-arch/aplikasi-desktop/releases/tag/installer

| Aplikasi | File |
|---|---|
| SaveAll Desktop (Windows 10/11) | SaveAll-Desktop-Setup-win10.exe |
| SaveAll Desktop (Windows 7/8) | SaveAll-Desktop-Setup-win7.exe |
| ArsipPro | ArsipPro-Setup.exe |
| GaleriPro | GaleriPro-Setup.exe |
| MailPro | MailPro-Setup.exe |
| MediaPro | MediaPro-Setup.exe |
| PDF Studio | PDFStudio-Setup.exe |

## Label versi otomatis
Workflow `.github/workflows/label-versi-installer.yml` membaca versi asli di dalam setiap installer
(.exe) di rilis **installer** dan menulisnya sebagai label aset, mis. `MailPro-Setup.exe (v1.10.0)`.
Nama file dan link download tetap sama. Katalog katalog-danny.pages.dev menampilkan versi dari label ini,
jadi cukup ganti file installer di rilis; label dan katalog ikut berubah sendiri (paling lambat 3 jam,
atau langsung lewat **Actions → Label versi installer → Run workflow**).

## SaveAll Desktop: build otomatis
Folder `SaveAll-Desktop/` berisi kode sumbernya. Setiap ada perubahan di folder itu,
GitHub Actions (`.github/workflows/saveall-desktop.yml`) otomatis mem-build installer di Windows
dan mengunggahnya ke rilis **installer** (menimpa versi lama). Bisa juga dijalankan manual:
tab **Actions → SaveAll Desktop - build installer → Run workflow**.

## MediaPro: build otomatis
Folder `MediaPro/` berisi kode sumbernya. Setiap ada perubahan di folder itu,
GitHub Actions (`.github/workflows/mediapro.yml`) otomatis mem-build installer di Windows
dan mengunggahnya ke rilis **installer** sebagai `MediaPro-Setup.exe` (menimpa versi lama).
Bisa juga dijalankan manual: tab **Actions → MediaPro - build installer → Run workflow**.

## PDF Studio: build otomatis
Folder `PDFStudio/` berisi kode sumbernya. Setiap ada perubahan di folder itu,
GitHub Actions (`.github/workflows/pdfstudio.yml`) mem-build installer lengkap (.NET 4.8, Visual C++, OCR)
di Windows dan mengunggahnya ke rilis **installer** sebagai `PDFStudio-Setup.exe`.
Manual: **Actions → PDF Studio - build installer → Run workflow**.

## MailPro: salin otomatis
MailPro sudah di-build oleh repo `mailpro` dan diterbitkan di `mailpro-update`.
Workflow `.github/workflows/mailpro-sync.yml` mengecek tiap 3 jam dan menyalin installer Windows 10/11
terbaru dari sana ke rilis **installer** sebagai `MailPro-Setup.exe` (hanya bila versinya lebih baru).
Manual: **Actions → MailPro - salin installer terbaru → Run workflow**.

## ArsipPro dan GaleriPro: build otomatis
Folder `ArsipPro/` dan `GaleriPro/` berisi kode sumbernya. Setiap ada perubahan di folder itu,
GitHub Actions (`arsippro.yml`, `galeripro.yml`) mem-build installer (dengan .NET 4.8 offline; ArsipPro juga 7-Zip)
di Windows dan mengunggahnya ke rilis **installer** sebagai `ArsipPro-Setup.exe` / `GaleriPro-Setup.exe`.
Manual: **Actions → ArsipPro/GaleriPro - build installer → Run workflow**.
