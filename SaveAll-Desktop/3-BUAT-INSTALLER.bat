@echo off
rem SaveAll Desktop - langkah 3: buat installer (Inno Setup 6). Credit to Danny Lisandy.
rem Pemakaian: 3-BUAT-INSTALLER.bat [win10 ^| win7 ^| semua]   (bawaan: semua)
setlocal
cd /d "%~dp0"
set "V=%~1"
if "%V%"=="" set "V=semua"
set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" (
  echo  GAGAL: Inno Setup 6 belum terpasang. Unduh dari https://jrsoftware.org/isdl.php lalu ulangi.
  (if not defined NOPAUSE pause) & exit /b 1
)
if not exist installer-output mkdir installer-output
if /i "%V%"=="win10" goto w10
if /i "%V%"=="win7" goto w7
:w10
if exist "dist\win10\SaveAll Desktop\SaveAll.exe" (
  echo  Membuat installer Windows 10/11 ...
  "%ISCC%" /Qp /DVARIANT=win10 installer.iss
  if errorlevel 1 goto fail
) else echo  Lewati win10: jalankan 1-AMBIL-KOMPONEN.bat win10 dan 2-BUILD.bat dulu.
if /i "%V%"=="win10" goto done
:w7
if exist "dist\win7\SaveAll Desktop\SaveAll.exe" (
  echo  Membuat installer Windows 7/8 ...
  if exist redist\ndp48-x86-x64-allos-enu.exe (echo    + .NET Framework 4.8 ikut dibundel) else echo    - .NET 4.8 TIDAK ikut ^(jalankan 1-AMBIL-KOMPONEN.bat win7^)
  if exist redist\vc_redist.x86.exe (echo    + Visual C++ x86 ikut dibundel) else echo    - VC++ TIDAK ikut
  "%ISCC%" /Qp /DVARIANT=win7 installer.iss
  if errorlevel 1 goto fail
) else echo  Lewati win7: jalankan 1-AMBIL-KOMPONEN.bat win7 dan 2-BUILD.bat dulu.
:done
echo.
echo  Selesai. Installer ada di folder installer-output
if not defined NOPAUSE pause
exit /b 0
:fail
echo.
echo  GAGAL membuat installer. Kirim tampilan error di atas ke Claude.
if not defined NOPAUSE pause
exit /b 1
