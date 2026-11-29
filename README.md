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

## SaveAll Desktop: build otomatis
Folder `SaveAll-Desktop/` berisi kode sumbernya. Setiap ada perubahan di folder itu,
GitHub Actions (`.github/workflows/saveall-desktop.yml`) otomatis mem-build installer di Windows
dan mengunggahnya ke rilis **installer** (menimpa versi lama). Bisa juga dijalankan manual:
tab **Actions → SaveAll Desktop - build installer → Run workflow**.
