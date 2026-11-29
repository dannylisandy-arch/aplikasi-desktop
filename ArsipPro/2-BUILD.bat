@echo off
setlocal
title ArsipPro v1.2.0 - Build
cd /d "%~dp0"
set APP=ArsipPro
set OUT=dist\%APP%
set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
set FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319
echo ==========================================================
echo  ArsipPro v1.2.0 - Langkah 2: build (tanpa Visual Studio)
echo ==========================================================
if not exist "%CSC%" (
  echo [GAGAL] csc.exe .NET Framework 4 tidak ditemukan:
  echo   %CSC%
  echo Pasang .NET Framework 4.8 dulu: redist\ndp48-x86-x64-allos-enu.exe
  pause & exit /b 1
)
if not exist "7zip\7z.exe" (
  echo [GAGAL] Folder 7zip\ belum berisi 7z.exe. Jalankan 1-AMBIL-KOMPONEN.bat dulu.
  pause & exit /b 1
)
if not exist "%OUT%" mkdir "%OUT%"
echo Mengompilasi...
"%CSC%" /nologo /target:winexe /platform:x86 /optimize+ /codepage:65001 /out:"%OUT%\%APP%.exe" /win32icon:app.ico /win32manifest:app.manifest /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Security.dll /r:"%FW%\Microsoft.VisualBasic.dll" src\*.cs
if errorlevel 1 (
  echo.
  echo [GAGAL] Kompilasi error. Kirim tampilan error di atas ke Claude.
  pause & exit /b 1
)
copy /y "%APP%.exe.config" "%OUT%\" >nul
copy /y README.txt "%OUT%\" >nul
copy /y CHANGELOG.txt "%OUT%\" >nul
copy /y app.ico "%OUT%\" >nul
if not exist "%OUT%\7zip" mkdir "%OUT%\7zip"
xcopy /y /q /e "7zip\*" "%OUT%\7zip\" >nul
if not exist "%OUT%\demo" mkdir "%OUT%\demo"
xcopy /y /q /e "demo\*" "%OUT%\demo\" >nul
echo.
echo [OK] Build selesai: %OUT%\%APP%.exe  (versi portable)
echo Lanjut 3-BUAT-INSTALLER.bat untuk membuat Setup.
pause
