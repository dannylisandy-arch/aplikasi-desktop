@echo off
rem SaveAll Desktop - sekali klik: langkah 1 + 2 + 3. Credit to Danny Lisandy.
setlocal
cd /d "%~dp0"
set "NOPAUSE=1"
call "%~dp01-AMBIL-KOMPONEN.bat" %1
if errorlevel 1 goto fail
call "%~dp02-BUILD.bat"
if errorlevel 1 goto fail
call "%~dp03-BUAT-INSTALLER.bat" %1
if errorlevel 1 goto fail
echo.
echo  SEMUA SELESAI. Installer ada di folder installer-output
pause
exit /b 0
:fail
echo.
echo  Ada yang GAGAL. Kirim tampilan ini ke Claude.
pause
exit /b 1
