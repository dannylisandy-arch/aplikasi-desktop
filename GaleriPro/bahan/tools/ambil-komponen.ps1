# GaleriPro v1.0.1 - unduh komponen untuk installer (kompatibel PowerShell 2.0 / Windows 7)
# Credit to Danny Lisandy
$ErrorActionPreference = 'Stop'
# skrip ada di GaleriPro\bahan\tools -> redist di GaleriPro\redist
$root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path))
$redist = Join-Path $root 'redist'
if (-not (Test-Path $redist)) { New-Item -ItemType Directory -Path $redist | Out-Null }
try { [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor 3072 } catch { }

function Test-MicrosoftSignature([string]$path) {
    try {
        $s = Get-AuthenticodeSignature -FilePath $path
        return ($s.Status -eq 'Valid' -and $s.SignerCertificate -ne $null -and $s.SignerCertificate.Subject -match 'O=Microsoft Corporation')
    } catch { return $false }
}

$name = 'ndp48-x86-x64-allos-enu.exe'
$file = Join-Path $redist $name
$url  = 'https://go.microsoft.com/fwlink/?linkid=2088631'

if ((Test-Path $file) -and (Test-MicrosoftSignature $file)) {
    Write-Host "[OK] $name sudah ada dan tanda tangan Microsoft valid."
    exit 0
}

Write-Host "Mengunduh .NET Framework 4.8 offline (+/- 112 MB), mohon tunggu..."
$tmp = $file + '.part'
if (Test-Path $tmp) { Remove-Item $tmp -Force }
$ok = $false
try {
    $wc = New-Object System.Net.WebClient
    $wc.DownloadFile($url, $tmp)
    $ok = $true
} catch {
    Write-Host "WebClient gagal: $($_.Exception.Message). Mencoba BITS..."
    try {
        Import-Module BitsTransfer
        Start-BitsTransfer -Source $url -Destination $tmp
        $ok = $true
    } catch { Write-Host "BITS gagal: $($_.Exception.Message)" }
}
if (-not $ok -or -not (Test-Path $tmp)) {
    Write-Host ""
    Write-Host "GAGAL mengunduh. Unduh manual (lihat README bagian 'Download manual'),"
    Write-Host "lalu simpan sebagai: $file"
    exit 1
}
if (-not (Test-MicrosoftSignature $tmp)) {
    Remove-Item $tmp -Force
    Write-Host "GAGAL: tanda tangan digital bukan Microsoft / tidak valid. File dihapus demi keamanan."
    exit 2
}
if (Test-Path $file) { Remove-Item $file -Force }
Move-Item $tmp $file
Write-Host "[OK] $name tersimpan dan terverifikasi (Authenticode Microsoft Corporation)."
exit 0
