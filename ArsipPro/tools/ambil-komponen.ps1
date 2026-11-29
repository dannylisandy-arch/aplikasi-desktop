# ArsipPro v1.2.0 - unduh komponen (kompatibel PowerShell 2.0 / Windows 7)
# Credit to Danny Lisandy
param([string]$Root = (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)))

$ErrorActionPreference = 'Stop'
try { [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor 3072 } catch { }

$SevenVer   = '26.06'
$SevenUrl   = 'https://github.com/ip7z/7zip/releases/download/26.06/7z2606.exe'
$SevenSha   = '5e38f80c3752de43887e7a99ad10668c14bf64dcc929a636510b54616ea7dec7'
$SevenRUrl  = 'https://github.com/ip7z/7zip/releases/download/26.06/7zr.exe'
$SevenRSha  = 'e80db2dad715a6c5adabe292d31ed54e11f4e9b99ca349827b50573b175891bc'
$NetUrl     = 'https://go.microsoft.com/fwlink/?linkid=2088631'
$NetFile    = 'ndp48-x86-x64-allos-enu.exe'

$redist = Join-Path $Root 'redist'
$seven  = Join-Path $Root '7zip'
$tmp    = Join-Path $Root 'redist\tmp'
foreach ($d in @($redist, $seven, $tmp)) { if (-not (Test-Path $d)) { New-Item -ItemType Directory -Path $d | Out-Null } }

function Sha256([string]$path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $fs = [System.IO.File]::OpenRead($path)
    try { $h = $sha.ComputeHash($fs) } finally { $fs.Close() }
    return ([BitConverter]::ToString($h) -replace '-', '').ToLower()
}

function Download([string]$url, [string]$dest) {
    Write-Host "  Mengunduh $url"
    $wc = New-Object System.Net.WebClient
    $wc.Headers.Add('User-Agent', 'ArsipPro-Setup')
    $wc.DownloadFile($url, $dest)
}

function CheckSha([string]$path, [string]$expected) {
    $got = Sha256 $path
    if ($got -ne $expected) {
        Remove-Item $path -Force -ErrorAction SilentlyContinue
        throw "SHA-256 TIDAK COCOK untuk $path`r`n  diharapkan: $expected`r`n  didapat   : $got`r`nFile dihapus demi keamanan."
    }
    Write-Host "  SHA-256 OK"
}

# ---------------- 7-Zip ----------------
Write-Host ""
Write-Host "[1/2] Mesin arsip 7-Zip $SevenVer (ZIP, RAR, 7Z, TAR, ISO, ...)"
$have7 = (Test-Path (Join-Path $seven '7z.exe')) -and (Test-Path (Join-Path $seven '7z.dll'))
if ($have7) {
    Write-Host "  Sudah ada di folder 7zip\ - dilewati."
} else {
    $ok = $false
    try {
        $inst = Join-Path $redist '7z2606.exe'
        $r    = Join-Path $redist '7zr.exe'
        if (-not (Test-Path $inst)) { Download $SevenUrl $inst }
        CheckSha $inst $SevenSha
        if (-not (Test-Path $r)) { Download $SevenRUrl $r }
        CheckSha $r $SevenRSha
        $out = Join-Path $tmp '7z'
        if (Test-Path $out) { Remove-Item $out -Recurse -Force }
        & $r x $inst ("-o" + $out) -y | Out-Null
        foreach ($f in @('7z.exe', '7z.dll', '7z.sfx', '7zCon.sfx', 'License.txt', 'readme.txt')) {
            $src = Join-Path $out $f
            if (Test-Path $src) { Copy-Item $src (Join-Path $seven $f) -Force }
        }
        $ok = (Test-Path (Join-Path $seven '7z.exe')) -and (Test-Path (Join-Path $seven '7z.dll'))
        if ($ok) { Write-Host "  7-Zip 32-bit siap di folder 7zip\" }
    } catch {
        Write-Host "  GAGAL unduh/verifikasi: $($_.Exception.Message)" -ForegroundColor Yellow
    }
    if (-not $ok) {
        # cadangan: pakai 7-Zip yang sudah terpasang di komputer ini
        $cands = @()
        if (${env:ProgramFiles(x86)}) { $cands += (Join-Path ${env:ProgramFiles(x86)} '7-Zip') }
        $cands += (Join-Path $env:ProgramFiles '7-Zip')
        if ($env:ProgramW6432) { $cands += (Join-Path $env:ProgramW6432 '7-Zip') }
        foreach ($c in $cands) {
            if ((Test-Path (Join-Path $c '7z.exe')) -and (Test-Path (Join-Path $c '7z.dll'))) {
                $sig = Get-AuthenticodeSignature (Join-Path $c '7z.exe')
                foreach ($f in @('7z.exe', '7z.dll', '7z.sfx', '7zCon.sfx', 'License.txt', 'readme.txt')) {
                    if (Test-Path (Join-Path $c $f)) { Copy-Item (Join-Path $c $f) (Join-Path $seven $f) -Force }
                }
                Write-Host "  Memakai 7-Zip yang sudah terpasang: $c" -ForegroundColor Yellow
                Write-Host "  CATATAN: bila itu 7-Zip 64-bit, installer hasilnya tidak jalan di Windows 32-bit." -ForegroundColor Yellow
                $ok = $true
                break
            }
        }
    }
    if (-not $ok) {
        Write-Host "  7-Zip TIDAK tersedia. Lihat README bagian 'Cara manual'." -ForegroundColor Red
        exit 2
    }
}

# ---------------- .NET Framework 4.8 offline ----------------
Write-Host ""
Write-Host "[2/2] .NET Framework 4.8 offline installer (dibundel ke Setup)"
$net = Join-Path $redist $NetFile
function CheckMs([string]$path) {
    $sig = Get-AuthenticodeSignature $path
    if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') {
        Remove-Item $path -Force -ErrorAction SilentlyContinue
        throw "Tanda tangan digital .NET tidak valid (status: $($sig.Status)). File dihapus."
    }
    Write-Host "  Tanda tangan Microsoft Corporation: VALID"
}
try {
    if (-not (Test-Path $net)) { Download $NetUrl $net }
    CheckMs $net
} catch {
    Write-Host "  GAGAL: $($_.Exception.Message)" -ForegroundColor Yellow
    Write-Host "  Setup tetap bisa dibuat, tapi TANPA .NET 4.8 di dalamnya." -ForegroundColor Yellow
}

if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }
Write-Host ""
Write-Host "Selesai. Lanjutkan dengan 2-BUILD.bat"
exit 0
