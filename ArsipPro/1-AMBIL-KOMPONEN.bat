@echo off
setlocal
title ArsipPro v1.2.0 - Ambil komponen
cd /d "%~dp0"
echo ==========================================================
echo  ArsipPro v1.2.0 - Langkah 1: ambil komponen
echo  (7-Zip 26.06 32-bit + .NET Framework 4.8 offline)
echo  Credit to Danny Lisandy
echo ==========================================================
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\ambil-komponen.ps1" -Root "%~dp0."
if errorlevel 1 (
  echo.
  echo [GAGAL] Komponen belum lengkap. Baca pesan di atas / README bagian "Cara manual".
  echo Kirim tampilan error ini ke Claude bila bingung.
  pause
  exit /b 1
)
echo.
echo [OK] Komponen siap. Lanjut jalankan 2-BUILD.bat
pause
