@echo off
setlocal
title ArsipPro v1.2.0 - Buat installer
cd /d "%~dp0"
echo ==========================================================
echo  ArsipPro v1.2.0 - Langkah 3: buat Setup (Inno Setup 6)
echo ==========================================================
set ISCC=
if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not defined ISCC (
  echo [GAGAL] Inno Setup 6 belum terpasang. Unduh dari https://jrsoftware.org/isdl.php
  echo Untuk Windows 7 pakai Inno Setup 6.2.2 bila versi terbaru tidak mau jalan.
  pause & exit /b 1
)
if not exist "dist\ArsipPro\ArsipPro.exe" (
  echo [GAGAL] Jalankan 2-BUILD.bat dulu.
  pause & exit /b 1
)
echo Komponen yang ikut dibundel:
echo   - 7-Zip (folder 7zip): ADA
if exist "redist\ndp48-x86-x64-allos-enu.exe" (echo   - .NET Framework 4.8 offline: ADA) else (echo   - .NET Framework 4.8 offline: TIDAK ADA - Setup tidak membawa .NET)
echo.
"%ISCC%" installer.iss
if errorlevel 1 (
  echo [GAGAL] Pembuatan installer error. Kirim tampilan error ke Claude.
  pause & exit /b 1
)
echo.
echo [OK] Setup jadi: installer-output\ArsipPro-Setup-v1.2.0.exe
explorer installer-output
pause
