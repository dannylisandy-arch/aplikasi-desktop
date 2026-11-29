# ==============================================================
#  Unduh semua komponen yang dibundel ke installer PDF Studio
#  - .NET Framework 4.8 offline
#  - Visual C++ Runtime x86 & x64 (versi VS2022 = masih mendukung Windows 7 SP1)
#  - Data OCR Tesseract: Indonesia & Inggris
#  Setiap file DIVERIFIKASI: tanda tangan Microsoft (Authenticode) / hash dari server GitHub resmi.
#  Kompatibel PowerShell 2.0.  Credit to Danny Lisandy
# ==============================================================
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor 3072  # TLS 1.2

$root   = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$redist = Join-Path $root 'redist'
$tess   = Join-Path $root 'komponen\tessdata'
New-Item -ItemType Directory -Force -Path $redist | Out-Null
New-Item -ItemType Directory -Force -Path $tess   | Out-Null

function Download([string]$url, [string]$dest) {
    $tmp = $dest + '.part'
    if (Test-Path $tmp) { Remove-Item $tmp -Force }
    $wc = New-Object System.Net.WebClient
    $wc.Headers.Add('User-Agent', 'PDFStudio-build')
    Write-Host ('   mengunduh ' + [IO.Path]::GetFileName($dest) + ' ...')
    $wc.DownloadFile($url, $tmp)
    if (Test-Path $dest) { Remove-Item $dest -Force }
    Rename-Item $tmp ([IO.Path]::GetFileName($dest))
}

function IsMicrosoftSigned([string]$file) {
    $s = Get-AuthenticodeSignature -FilePath $file
    return ($s.Status -eq 'Valid') -and ($s.SignerCertificate.Subject -match 'O=Microsoft Corporation')
}

# ---------- 1. Komponen Microsoft ----------
$items = @(
    @{ Name = 'ndp48-x86-x64-allos-enu.exe'; Title = '.NET Framework 4.8 offline (~115 MB)'; Url = 'https://go.microsoft.com/fwlink/?linkid=2088631' },
    @{ Name = 'vc_redist.x86.exe';           Title = 'Visual C++ Runtime x86';                Url = 'https://aka.ms/vs/17/release/vc_redist.x86.exe' },
    @{ Name = 'vc_redist.x64.exe';           Title = 'Visual C++ Runtime x64';                Url = 'https://aka.ms/vs/17/release/vc_redist.x64.exe' }
)

$failed = 0
foreach ($it in $items) {
    $f = Join-Path $redist $it.Name
    Write-Host ''
    Write-Host ('[*] ' + $it.Title)
    try {
        if ((Test-Path $f) -and (IsMicrosoftSigned $f)) {
            Write-Host '   sudah ada & tanda tangan Microsoft valid - dilewati.'
        } else {
            Download $it.Url $f
            if (-not (IsMicrosoftSigned $f)) {
                Remove-Item $f -Force
                throw 'tanda tangan digital BUKAN dari Microsoft / tidak valid - file dihapus.'
            }
            Write-Host '   OK, tanda tangan Microsoft valid.'
        }
        if ($it.Name -like 'vc_redist*') {
            $ver = [Version](((Get-Item $f).VersionInfo.ProductVersion -split ' ')[0])
            Write-Host ('   versi ' + $ver)
            if ($ver -ge [Version]'14.50') {
                Remove-Item $f -Force
                throw ('versi ' + $ver + ' (VS2026) tidak mendukung Windows 7. Unduh manual versi 14.44 (VS2022), ' +
                       'simpan sebagai redist\' + $it.Name + ', lalu jalankan lagi.')
            }
        }
    } catch {
        $failed++
        Write-Host ('   [X] GAGAL: ' + $_.Exception.Message) -ForegroundColor Red
    }
}

# ---------- 2. Data OCR (GitHub tesseract-ocr/tessdata_fast) ----------
function GitBlobSha1([string]$file) {
    # Hash git blob = SHA1("blob <ukuran>\0" + isi) -> sama dengan "sha" dari API GitHub
    $bytes = [IO.File]::ReadAllBytes($file)
    $hdr = [Text.Encoding]::ASCII.GetBytes('blob ' + $bytes.Length + [char]0)
    $all = New-Object byte[] ($hdr.Length + $bytes.Length)
    [Array]::Copy($hdr, 0, $all, 0, $hdr.Length)
    [Array]::Copy($bytes, 0, $all, $hdr.Length, $bytes.Length)
    $sha = New-Object System.Security.Cryptography.SHA1Managed
    return ([BitConverter]::ToString($sha.ComputeHash($all)) -replace '-', '').ToLower()
}

foreach ($lang in @('ind', 'eng')) {
    $f = Join-Path $tess ($lang + '.traineddata')
    Write-Host ''
    Write-Host ('[*] Data OCR ' + $lang)
    try {
        $wc = New-Object System.Net.WebClient
        $wc.Headers.Add('User-Agent', 'PDFStudio-build')
        $json = $wc.DownloadString('https://api.github.com/repos/tesseract-ocr/tessdata_fast/contents/' + $lang + '.traineddata')
        $m = [regex]::Match($json, '"sha"\s*:\s*"([0-9a-f]{40})"')
        if (-not $m.Success) { throw 'hash resmi dari GitHub tidak ditemukan.' }
        $expected = $m.Groups[1].Value
        if ((Test-Path $f) -and ((GitBlobSha1 $f) -eq $expected)) {
            Write-Host '   sudah ada & hash cocok - dilewati.'
        } else {
            Download ('https://raw.githubusercontent.com/tesseract-ocr/tessdata_fast/main/' + $lang + '.traineddata') $f
            if ((GitBlobSha1 $f) -ne $expected) {
                Remove-Item $f -Force
                throw 'hash tidak cocok dengan GitHub - file dihapus.'
            }
            Write-Host '   OK, hash cocok dengan GitHub.'
        }
    } catch {
        $failed++
        Write-Host ('   [X] GAGAL: ' + $_.Exception.Message) -ForegroundColor Red
    }
}

Write-Host ''
if ($failed -gt 0) {
    Write-Host ($failed.ToString() + ' komponen gagal. Lihat README bagian "Bila unduh komponen gagal".') -ForegroundColor Yellow
    exit 1
}
Write-Host 'Semua komponen siap. Lanjut jalankan build.bat' -ForegroundColor Green
exit 0
