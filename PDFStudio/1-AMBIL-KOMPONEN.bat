@echo off
title PDF Studio - Ambil Komponen
cd /d "%~dp0"
echo ==============================================
echo   Ambil komponen untuk installer lengkap
echo   (.NET 4.8, Visual C++ Runtime, data OCR)
echo   Credit to Danny Lisandy
echo ==============================================
echo Cukup sekali saja (sekitar 160 MB). File yang sudah ada dan valid tidak diunduh ulang.
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\ambil-komponen.ps1"
echo.
if errorlevel 1 (
  echo [!] Ada komponen yang gagal. Foto pesan di atas lalu kirim ke Claude.
) else (
  echo Selesai. Sekarang jalankan build.bat
)
pause
