@echo off
rem SaveAll Desktop - langkah 1: ambil semua komponen. Credit to Danny Lisandy.
rem Pemakaian: 1-AMBIL-KOMPONEN.bat [win10 ^| win7 ^| semua]   (bawaan: semua)
setlocal
cd /d "%~dp0"
set "V=%~1"
if "%V%"=="" set "V=semua"
echo.
echo  SaveAll Desktop - mengambil komponen untuk: %V%
echo  (Python, yt-dlp, gallery-dl, ffmpeg, aria2, Deno, .NET 4.8, VC++)
echo  Butuh internet. Ukuran unduhan sekitar 150-250 MB.
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\ambil.ps1" -Varian %V%
if errorlevel 1 (
  echo.
  echo  Ada yang GAGAL. Kirim tampilan ini ke Claude.
  if not defined NOPAUSE pause
  exit /b 1
)
echo.
echo  Selesai. Lanjutkan dengan 2-BUILD.bat
if not defined NOPAUSE pause
exit /b 0
