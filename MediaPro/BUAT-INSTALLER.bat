@echo off
setlocal
title MediaPro Player - Buat Installer (sekali klik)
cd /d "%~dp0"
echo ============================================================
echo   MediaPro Player - Buat Installer
echo   Semua langkah otomatis. Credit to Danny Lisandy
echo ============================================================
echo.

rem ---- 1. Komponen (VLC + .NET 4.8): cache / versi lama / unduh ----
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\komponen.ps1"
if errorlevel 1 goto gagal_komponen

rem ---- 2. Compile ----
echo.
echo [Build] Mengompilasi MediaPro.exe ...
set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo .NET Framework 4.x tidak ditemukan di komputer ini.
  echo Jalankan redist\ndp48-x86-x64-allos-enu.exe dulu, lalu ulangi.
  goto selesai_gagal
)
set "OUT=%~dp0dist\MediaPro"
if exist "%OUT%" rmdir /s /q "%OUT%"
mkdir "%OUT%"
"%CSC%" /nologo /target:winexe /platform:x86 /optimize+ /codepage:65001 /out:"%OUT%\MediaPro.exe" /win32icon:app.ico /win32manifest:app.manifest /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\*.cs
if errorlevel 1 (
  echo.
  echo BUILD GAGAL - screenshot tampilan error di atas dan kirim ke Claude.
  goto selesai_gagal
)
copy /y MediaPro.exe.config "%OUT%\" >nul
copy /y README.txt "%OUT%\" >nul
copy /y CHANGELOG.txt "%OUT%\" >nul
copy /y app.ico "%OUT%\" >nul
xcopy /e /i /y /q demo "%OUT%\demo" >nul
xcopy /e /i /y /q icons "%OUT%\icons" >nul
xcopy /e /i /y /q vlc "%OUT%\vlc" >nul
echo   OK - versi portable siap: dist\MediaPro\MediaPro.exe

rem ---- 3. Installer ----
echo.
echo [Installer] Membuat Setup ...
set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" (
  echo Inno Setup 6 belum terpasang - halaman download dibuka.
  echo Install Inno Setup 6, lalu dobel-klik BUAT-INSTALLER.bat lagi.
  start "" "https://jrsoftware.org/isdl.php"
  goto selesai_gagal
)
"%ISCC%" /Q installer.iss
if errorlevel 1 (
  echo GAGAL membuat installer - screenshot dan kirim ke Claude.
  goto selesai_gagal
)
echo.
echo ============================================================
echo   SELESAI!  installer-output\MediaPro-Setup-v*.exe
echo   (folder dibuka otomatis)
echo ============================================================
start "" explorer "%~dp0installer-output"
pause
exit /b 0

:gagal_komponen
echo.
echo GAGAL menyiapkan komponen. Pastikan internet tersambung lalu ulangi.
echo Bila tetap gagal, screenshot tampilan ini dan kirim ke Claude.
:selesai_gagal
pause
exit /b 1
