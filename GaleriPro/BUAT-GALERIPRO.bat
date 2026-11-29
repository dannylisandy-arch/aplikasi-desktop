@echo off
setlocal
title GaleriPro v1.2.2 - Buat Aplikasi + Installer
cd /d "%~dp0"
echo ==========================================================
echo   GaleriPro v1.2.2 - SEKALI KLIK: unduh .NET, build, Setup
echo   Credit to Danny Lisandy
echo ==========================================================
echo.

rem ---------- 1/3  .NET Framework 4.8 offline (dibundel ke Setup) ----------
echo [1/3] Memeriksa .NET Framework 4.8 offline...
set "NETOK=1"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0bahan\tools\ambil-komponen.ps1"
if errorlevel 1 set "NETOK=0"
if "%NETOK%"=="0" (
  echo.
  echo [PERINGATAN] .NET 4.8 belum ada. Setup tetap dibuat, tapi TANPA .NET
  echo              ^(klien Windows 7 harus pasang .NET 4.8 sendiri^).
  echo              Cara unduh manual: README bagian H.
)
echo.

rem ---------- 2/3  Compile GaleriPro.exe ----------
echo [2/3] Membuat GaleriPro.exe...
set "CSC="
if exist "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not defined CSC if exist "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not defined CSC goto nonet
set "B=bahan"
set "OUT=dist\GaleriPro"
if not exist "%OUT%" mkdir "%OUT%"
if exist "%OUT%\GaleriPro.exe" del /f /q "%OUT%\GaleriPro.exe" >nul 2>&1
if exist "%OUT%\GaleriPro.exe" goto locked
"%CSC%" /nologo /target:winexe /platform:x86 /optimize+ /codepage:65001 /warn:0 /out:"%OUT%\GaleriPro.exe" /win32icon:%B%\app.ico /win32manifest:%B%\app.manifest /resource:%B%\sound\shutter.wav,GaleriPro.shutter.wav /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.VisualBasic.dll %B%\src\*.cs
if errorlevel 1 goto fail
copy /y "%B%\GaleriPro.exe.config" "%OUT%\" >nul
copy /y "%B%\app.ico" "%OUT%\" >nul
copy /y "README.txt" "%OUT%\" >nul
copy /y "CHANGELOG.txt" "%OUT%\" >nul
if not exist "%OUT%\Demo Foto" mkdir "%OUT%\Demo Foto"
copy /y "%B%\demo\*.*" "%OUT%\Demo Foto\" >nul
if not exist "%OUT%\icons" mkdir "%OUT%\icons"
copy /y "%B%\icons\*.ico" "%OUT%\icons\" >nul
if not exist "%OUT%\sound" mkdir "%OUT%\sound"
copy /y "%B%\sound\*.wav" "%OUT%\sound\" >nul
echo       OK: %OUT%\GaleriPro.exe  (versi portable)
echo.

rem ---------- 3/3  Setup (Inno Setup 6) ----------
echo [3/3] Membuat file Setup...
set "ISCC="
if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not defined ISCC goto noinno
"%ISCC%" /Q "%B%\installer.iss"
if errorlevel 1 goto failsetup
echo.
echo ==========================================================
echo   SELESAI!  installer-output\GaleriPro-Setup-v1.2.2.exe
echo   File Setup inilah yang dikirim / dipasang di komputer klien.
echo ==========================================================
start "" explorer.exe "%~dp0installer-output"
pause
exit /b 0

:noinno
echo.
echo Inno Setup 6 belum terpasang, jadi file Setup belum dibuat.
echo GaleriPro.exe versi portable SUDAH jadi di folder dist\GaleriPro.
echo Untuk membuat Setup: pasang Inno Setup 6 (gratis) dari
echo   https://jrsoftware.org/isdl.php   lalu klik dua kali file ini lagi.
start "" explorer.exe "%~dp0dist\GaleriPro"
pause
exit /b 1

:nonet
echo.
echo .NET Framework 4.x tidak ditemukan di komputer ini, GaleriPro.exe tidak bisa dibuat.
echo Pasang .NET Framework 4.8 dulu (file redist\ndp48-x86-x64-allos-enu.exe), lalu jalankan lagi.
pause
exit /b 1

:locked
echo.
echo GaleriPro.exe lama masih terbuka. Tutup GaleriPro (juga ikon Print Screen di dekat jam:
echo klik kanan ^> Keluar), lalu jalankan file ini lagi.
pause
exit /b 1

:fail
echo.
echo GAGAL membuat GaleriPro.exe. Kirim tampilan error jendela ini ke Claude.
pause
exit /b 1

:failsetup
echo.
echo GAGAL membuat Setup. Kirim tampilan error jendela ini ke Claude.
pause
exit /b 1
