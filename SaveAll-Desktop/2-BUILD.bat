@echo off
rem SaveAll Desktop - langkah 2: compile SaveAll.exe (tanpa Visual Studio) dan susun folder dist.
rem Credit to Danny Lisandy.
setlocal enabledelayedexpansion
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo  GAGAL: .NET Framework 4 tidak ditemukan. Pasang .NET Framework 4.8 lalu ulangi.
  (if not defined NOPAUSE pause) & exit /b 1
)
if not exist build mkdir build
echo  [1/2] Compile SaveAll.exe ...
"%CSC%" /nologo /target:winexe /platform:x86 /optimize+ /codepage:65001 /out:build\SaveAll.exe /win32icon:app.ico /win32manifest:app.manifest ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.Security.dll ^
  src\Program.cs src\Util.cs src\Model.cs src\Engine.cs src\NativeHost.cs src\MainForm.cs src\Dialogs.cs
if errorlevel 1 (
  echo.
  echo  GAGAL compile. Kirim tampilan error di atas ke Claude.
  (if not defined NOPAUSE pause) & exit /b 1
)
rem Komponen belum ada di folder versi ini: ambil otomatis (dari simpanan, tanpa unduh ulang bila sudah pernah)
if not exist "komponen\win10\python\python.exe" if not exist "komponen\win7\python\python.exe" (
  echo  Komponen belum ada di folder ini, mengambil otomatis ...
  powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\ambil.ps1" -Varian semua
  if errorlevel 1 (
    echo  GAGAL mengambil komponen. Kirim tampilan ini ke Claude.
    if not defined NOPAUSE pause
    exit /b 1
  )
)
echo  [2/2] Menyusun folder dist ...
set "ADA=0"
for %%V in (win10 win7) do (
  if exist "komponen\%%V\python\python.exe" (
    set "ADA=1"
    set "D=dist\%%V\SaveAll Desktop"
    if exist "dist\%%V" rmdir /s /q "dist\%%V"
    mkdir "!D!\engine\bin" >nul 2>&1
    copy /y build\SaveAll.exe "!D!\" >nul
    copy /y SaveAll.exe.config "!D!\" >nul
    copy /y app.ico "!D!\" >nul
    copy /y README.txt "!D!\" >nul
    copy /y CHANGELOG.txt "!D!\" >nul
    copy /y LICENSE.txt "!D!\" >nul
    xcopy /e /i /q /y demo "!D!\demo" >nul
    rem Add-on browser: satu folder per add-on langsung di folder aplikasi (pilih di "Load unpacked")
    xcopy /e /i /q /y extension "!D!\SaveAll" >nul
    xcopy /e /i /q /y addons\ShieldAll "!D!\ShieldAll" >nul
    xcopy /e /i /q /y addons\ReachAll "!D!\ReachAll" >nul
    copy /y engine\graball_host.py "!D!\engine\" >nul
    copy /y engine\paket.py "!D!\engine\" >nul
    xcopy /e /i /q /y "komponen\%%V\python" "!D!\engine\python" >nul
    xcopy /e /i /q /y "komponen\%%V\bin" "!D!\engine\bin" >nul
    >"!D!\variant.txt" echo %%V
    echo      dist\%%V\SaveAll Desktop  siap
  )
)
if "%ADA%"=="0" (
  echo  PERINGATAN: komponen belum ada. Jalankan 1-AMBIL-KOMPONEN.bat dulu.
  echo  SaveAll.exe sudah jadi di folder build, tetapi belum bisa mengunduh tanpa komponen.
)
echo.
echo  Selesai. Lanjutkan dengan 3-BUAT-INSTALLER.bat
if not defined NOPAUSE pause
exit /b 0
