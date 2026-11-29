@echo off
title Build PDF Studio
cd /d "%~dp0"
echo ==============================================
echo   Build PDF Studio  (Credit to Danny Lisandy)
echo ==============================================
echo.

set "DOTNET="
rem Pilih dotnet.exe yang benar-benar punya SDK (bukan hanya runtime)
for %%D in ("%ProgramFiles%\dotnet\dotnet.exe" "%ProgramW6432%\dotnet\dotnet.exe" "%ProgramFiles(x86)%\dotnet\dotnet.exe" "%LocalAppData%\Microsoft\dotnet\dotnet.exe") do (
  if not defined DOTNET if exist "%%~D" (
    "%%~D" --list-sdks 2>nul | findstr /r "[0-9]" >nul && set "DOTNET=%%~D"
  )
)
if not defined DOTNET for /f "delims=" %%i in ('where dotnet 2^>nul') do (
  if not defined DOTNET (
    "%%i" --list-sdks 2>nul | findstr /r "[0-9]" >nul && set "DOTNET=%%i"
  )
)
if not defined DOTNET (
  echo [X] .NET SDK tidak ditemukan ^(yang ada hanya runtime / belum terpasang^).
  echo     Pasang ".NET 8 SDK x64" dari https://dotnet.microsoft.com/download
  echo     ^(pilih yang tulisannya SDK, bukan Runtime^), lalu jalankan build.bat lagi.
  echo.
  pause
  exit /b 1
)
echo Memakai: %DOTNET%
echo.

echo [1/3] Mengunduh komponen dan membangun aplikasi...
if exist "bin\Release\net48\PDFStudio.exe" del /q "bin\Release\net48\PDFStudio.exe"
"%DOTNET%" build PDFStudio.csproj -c Release
if not exist "bin\Release\net48\PDFStudio.exe" (
  echo.
  echo [X] Build gagal. Foto/salin pesan error di atas lalu kirimkan.
  pause
  exit /b 1
)

echo [2/3] Menyiapkan folder hasil...
if exist "hasil\PDF Studio" rmdir /s /q "hasil\PDF Studio"
xcopy /E /I /Y /Q "bin\Release\net48" "hasil\PDF Studio" >nul
if not exist "hasil\PDF Studio\tessdata" mkdir "hasil\PDF Studio\tessdata"
copy /Y "README.txt" "hasil\PDF Studio\README.txt" >nul
copy /Y "CHANGELOG.txt" "hasil\PDF Studio\CHANGELOG.txt" >nul

del /q "hasil\PDF Studio\*.pdb" >nul 2>nul
if exist "komponen\tessdata\*.traineddata" copy /Y "komponen\tessdata\*.traineddata" "hasil\PDF Studio\tessdata\" >nul

echo [3/3] Membuat installer...
set "ISCC="
if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
if defined ISCC (
  set "LENGKAP=ya"
  if not exist "redist\ndp48-x86-x64-allos-enu.exe" set "LENGKAP=tidak"
  if not exist "redist\vc_redist.x86.exe" set "LENGKAP=tidak"
  if not exist "redist\vc_redist.x64.exe" set "LENGKAP=tidak"
  del /q "hasil\PDFStudio-Setup-v*.exe" "hasil\PDFStudio-Update-v*.exe" >nul 2>nul
  "%ISCC%" /Q setup.iss
  if errorlevel 1 echo [!] Installer lengkap gagal dibuat.
  echo     - hasil\PDFStudio-Setup-v*.exe  : installer LENGKAP
)
if defined ISCC if "%LENGKAP%"=="tidak" (
  echo.
  echo [!] PERHATIAN: .NET 4.8 / Visual C++ belum ada di folder redist,
  echo     jadi installer BELUM membawa komponen tersebut.
  echo     Jalankan 1-AMBIL-KOMPONEN.bat lalu build.bat lagi.
)
if not defined ISCC (
  echo [!] Inno Setup 6 belum terpasang - installer dilewati.
  echo     Pasang gratis dari https://jrsoftware.org/isdl.php  ^(pilih versi 6^)
  echo     lalu jalankan build.bat lagi.
)
echo.
echo Selesai!
echo.
echo - Bagikan ke pengguna      : hasil\PDFStudio-Setup-v*.exe
echo   (versi baru: cukup install Setup baru, otomatis menimpa yang lama)
echo - Versi portable           : hasil\PDF Studio  (tanpa .NET, lihat README)
echo.
explorer "hasil"
pause
