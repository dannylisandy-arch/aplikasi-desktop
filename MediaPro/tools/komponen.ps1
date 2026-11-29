# MediaPro Player - menyiapkan semua komponen secara otomatis:
#   - libVLC 3.0 (32-bit)  -> folder "vlc"
#   - .NET Framework 4.8 offline -> folder "redist" (dibundel ke installer)
# Urutan pencarian (paling hemat dulu):
#   1. sudah ada di folder ini
#   2. cache tetap: %LOCALAPPDATA%\MediaPro-Build  (sekali unduh, dipakai semua versi berikutnya)
#   3. folder MediaPro versi lama di sekitar folder ini (mis. Downloads\MediaPro-v1.0.2\MediaPro)
#   4. VLC 32-bit yang terpasang di komputer
#   5. unduh resmi (VideoLAN + cek SHA-256, Microsoft + cek tanda tangan digital)
# Kompatibel PowerShell 2.0 (Windows 7) s.d. 5.x. Credit to Danny Lisandy
param([string]$VlcVersion = "3.0.21")

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$cache = Join-Path $env:LOCALAPPDATA "MediaPro-Build"
$vlcDest = Join-Path $root "vlc"
$vlcCache = Join-Path $cache "vlc"
$netName = "ndp48-x86-x64-allos-enu.exe"
$netDest = Join-Path (Join-Path $root "redist") $netName
$netCache = Join-Path $cache $netName
try { [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor 3072 } catch { }

# ---------------- utilitas ----------------
# Arsitektur DLL: "x86", "x64", atau "" bila tidak terbaca
function Get-Arch([string]$dll) {
    try {
        $fs = [System.IO.File]::OpenRead($dll)
        try {
            $br = New-Object System.IO.BinaryReader($fs)
            $fs.Position = 0x3C
            $pe = $br.ReadInt32()
            $fs.Position = $pe + 4
            $m = $br.ReadUInt16()
        } finally { $fs.Close() }
        if ($m -eq 0x14C) { return "x86" }
        if ($m -eq 0x8664) { return "x64" }
        return "lain"
    } catch { return "" }
}

# Mengembalikan "" bila folder VLC layak dipakai, atau alasan penolakan.
function Get-VlcProblem([string]$dir) {
    if (-not $dir) { return "folder kosong" }
    $dll = Join-Path $dir "libvlc.dll"
    if (-not (Test-Path $dll)) { return "libvlc.dll tidak ada" }
    if (-not (Test-Path (Join-Path $dir "libvlccore.dll"))) { return "libvlccore.dll tidak ada" }
    if (-not (Test-Path (Join-Path $dir "plugins"))) { return "folder plugins tidak ada" }
    $arch = Get-Arch $dll
    if ($arch -eq "x64") { return "VLC 64-bit (yang dipakai harus 32-bit)" }
    $vi = (Get-Item $dll).VersionInfo
    $major = 0
    if ($vi) { $major = $vi.FileMajorPart; if (-not $major) { $major = $vi.ProductMajorPart } }
    if ($major -and $major -ne 3) { return "versi VLC $major.x (harus 3.0.x)" }
    return ""
}

function Test-Vlc([string]$dir) { return ((Get-VlcProblem $dir) -eq "") }

function Copy-Vlc([string]$src, [string]$dst) {
    if ((Resolve-Path $src).Path -eq $dst) { return }
    if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
    New-Item -ItemType Directory -Path $dst | Out-Null
    Copy-Item (Join-Path $src "libvlc.dll") $dst
    Copy-Item (Join-Path $src "libvlccore.dll") $dst
    Copy-Item (Join-Path $src "plugins") $dst -Recurse
    foreach ($extra in @("COPYING.txt", "AUTHORS.txt", "vlc-cache-gen.exe")) {
        $p = Join-Path $src $extra
        if (Test-Path $p) { Copy-Item $p $dst }
    }
}

function Test-MsSigned([string]$p) {
    if (-not (Test-Path $p)) { return $false }
    $sig = Get-AuthenticodeSignature $p
    return ($sig.Status -eq "Valid") -and ($sig.SignerCertificate.Subject -like "*O=Microsoft Corporation*")
}

function Get-Sha256([string]$file) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $fs = [System.IO.File]::OpenRead($file)
    try { $hash = $sha.ComputeHash($fs) } finally { $fs.Close() }
    return ([System.BitConverter]::ToString($hash) -replace "-", "").ToLower()
}

# Folder MediaPro versi lama: <induk>\*\MediaPro\... dan <induk>\*\... (2 tingkat di atas folder ini)
function Find-Old([string]$relative) {
    $found = @()
    $up1 = Split-Path -Parent $root
    $up2 = Split-Path -Parent $up1
    foreach ($base in @($up1, $up2)) {
        if (-not $base) { continue }
        foreach ($pat in @("*\$relative", "*\MediaPro\$relative", "*\MediaPro\dist\MediaPro\$relative")) {
            $r = Resolve-Path -Path (Join-Path $base $pat) -ErrorAction SilentlyContinue
            if ($r) { foreach ($x in $r) { if ($x.Path -notlike "$root*") { $found += $x.Path } } }
        }
    }
    return $found
}

if (-not (Test-Path $cache)) { New-Item -ItemType Directory -Path $cache | Out-Null }

# ---------------- VLC ----------------
Write-Host "[1/2] Mesin pemutar VLC..." -ForegroundColor Cyan
$vlcSrc = $null
if (Test-Vlc $vlcDest) { Write-Host "  sudah ada." }
else {
    if (Test-Vlc $vlcCache) { $vlcSrc = $vlcCache; Write-Host "  diambil dari cache." }
    if (Test-Path (Join-Path $vlcDest "libvlc.dll")) { Write-Host ("  (folder vlc yang ada ditolak: " + (Get-VlcProblem $vlcDest) + ")") -ForegroundColor DarkYellow }
    if (-not $vlcSrc) {
        foreach ($d in (Find-Old "vlc\libvlc.dll")) {
            $dir = Split-Path -Parent $d
            $why = Get-VlcProblem $dir
            if ($why -eq "") { $vlcSrc = $dir; Write-Host "  diambil dari versi lama: $dir"; break }
            Write-Host "  (dilewati $dir : $why)" -ForegroundColor DarkYellow
        }
    }
    if (-not $vlcSrc) {
        $inst = @()
        if (${env:ProgramFiles(x86)}) { $inst += (Join-Path ${env:ProgramFiles(x86)} "VideoLAN\VLC") }
        if ($env:ProgramFiles) { $inst += (Join-Path $env:ProgramFiles "VideoLAN\VLC") }
        foreach ($c in $inst) { if (Test-Vlc $c) { $vlcSrc = $c; Write-Host "  diambil dari VLC terpasang: $c"; break } }
    }
    $tmp = $null
    if (-not $vlcSrc) {
        $name = "vlc-$VlcVersion-win32.zip"
        $url = "https://get.videolan.org/vlc/$VlcVersion/win32/$name"
        $tmp = Join-Path $env:TEMP "mediapro-vlc"
        if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
        New-Item -ItemType Directory -Path $tmp | Out-Null
        $zip = Join-Path $cache $name
        $wc = New-Object System.Net.WebClient
        $expected = $null
        foreach ($h in @("https://download.videolan.org/pub/videolan/vlc/$VlcVersion/win32/$name.sha256", "$url.sha256")) {
            try { $m = [regex]::Match($wc.DownloadString($h), "[0-9a-fA-F]{64}"); if ($m.Success) { $expected = $m.Value.ToLower(); break } } catch { }
        }
        if (-not $expected) { throw "Checksum resmi VLC tidak bisa diambil. Coba lagi nanti (cek internet)." }
        if ((Test-Path $zip) -and ((Get-Sha256 $zip) -eq $expected)) { Write-Host "  ZIP VLC sudah ada di cache (tidak unduh ulang)." }
        else {
            Write-Host "  mengunduh VLC $VlcVersion 32-bit resmi (~40 MB, sekali saja)..."
            $wc.DownloadFile($url, $zip)
            if ((Get-Sha256 $zip) -ne $expected) { Remove-Item $zip -Force; throw "SHA-256 VLC TIDAK COCOK - file unduhan rusak / tidak asli. Dibatalkan." }
        }
        Write-Host "  SHA-256 cocok."
        $ext = Join-Path $tmp "x"
        New-Item -ItemType Directory -Path $ext | Out-Null
        if (Get-Command Expand-Archive -ErrorAction SilentlyContinue) { Expand-Archive -Path $zip -DestinationPath $ext -Force }
        else { $sh = New-Object -ComObject Shell.Application; $sh.NameSpace($ext).CopyHere($sh.NameSpace($zip).Items(), 0x14) }
        $cand = Join-Path $ext "vlc-$VlcVersion"
        if (-not (Test-Path (Join-Path $cand "libvlc.dll"))) {
            $f = Get-ChildItem $ext -Recurse | Where-Object { $_.Name -eq "libvlc.dll" } | Select-Object -First 1
            if ($f) { $cand = $f.DirectoryName }
        }
        $why = Get-VlcProblem $cand
        if ($why -ne "") { throw "Isi ZIP VLC tidak sesuai: $why ($cand)" }
        $vlcSrc = $cand
    }
    Copy-Vlc $vlcSrc $vlcDest
    if ($tmp -and (Test-Path $tmp)) { Remove-Item $tmp -Recurse -Force }
}

# Daftar plugin (plugins\plugins.dat): tanpa file ini VLC memeriksa ~400 DLL setiap kali
# MediaPro dibuka -> sangat lambat / terlihat hang saat disk sibuk (download, antivirus).
$dat = Join-Path $vlcDest "plugins\plugins.dat"
if (-not (Test-Path $dat)) {
    $gen = $null
    $cands = @((Join-Path $vlcDest "vlc-cache-gen.exe"), (Join-Path $vlcCache "vlc-cache-gen.exe"))
    if ($vlcSrc) { $cands += (Join-Path $vlcSrc "vlc-cache-gen.exe") }
    if (${env:ProgramFiles(x86)}) { $cands += (Join-Path ${env:ProgramFiles(x86)} "VideoLAN\VLC\vlc-cache-gen.exe") }
    foreach ($c in $cands) { if ((Test-Path $c) -and ((Get-Arch $c) -eq "x86")) { $gen = $c; break } }
    $zipC = Join-Path $cache "vlc-$VlcVersion-win32.zip"
    if (-not $gen -and (Test-Path $zipC)) {
        $t = Join-Path $env:TEMP "mediapro-vlcgen"
        if (Test-Path $t) { Remove-Item $t -Recurse -Force }
        New-Item -ItemType Directory -Path $t | Out-Null
        if (Get-Command Expand-Archive -ErrorAction SilentlyContinue) { Expand-Archive -Path $zipC -DestinationPath $t -Force }
        else { $sh = New-Object -ComObject Shell.Application; $sh.NameSpace($t).CopyHere($sh.NameSpace($zipC).Items(), 0x14) }
        $g = Get-ChildItem $t -Recurse | Where-Object { $_.Name -eq "vlc-cache-gen.exe" } | Select-Object -First 1
        if ($g) { Copy-Item $g.FullName $vlcCache -ErrorAction SilentlyContinue; $gen = Join-Path $vlcCache "vlc-cache-gen.exe"; if (-not (Test-Path $gen)) { $gen = $g.FullName } }
    }
    if ($gen) {
        Write-Host "  membuat daftar plugin (supaya MediaPro cepat dibuka)..."
        $local = Join-Path $vlcDest "vlc-cache-gen.exe"
        if ($gen -ne $local) { Copy-Item $gen $local -Force }
        $proc = Start-Process -FilePath $local -ArgumentList ('"' + (Join-Path $vlcDest "plugins") + '"') -WorkingDirectory $vlcDest -WindowStyle Hidden -PassThru
        if (-not $proc.WaitForExit(120000)) { try { $proc.Kill() } catch { } }
        if (Test-Path $dat) { Write-Host "  daftar plugin siap." }
        else { Write-Host "  (daftar plugin gagal dibuat - MediaPro tetap jalan, hanya pembukaan lebih lambat)" -ForegroundColor DarkYellow }
    } else {
        Write-Host "  (vlc-cache-gen.exe tidak ditemukan - MediaPro tetap jalan, hanya pembukaan lebih lambat)" -ForegroundColor DarkYellow
    }
}
if ((-not (Test-Vlc $vlcCache)) -or ((Test-Path $dat) -and -not (Test-Path (Join-Path $vlcCache "plugins\plugins.dat")))) {
    $keepGen = Join-Path $vlcCache "vlc-cache-gen.exe"
    $tmpGen = $null
    if (Test-Path $keepGen) { $tmpGen = Join-Path $env:TEMP "mediapro-vlc-cache-gen.exe"; Copy-Item $keepGen $tmpGen -Force }
    Copy-Vlc $vlcDest $vlcCache
    if ($tmpGen -and -not (Test-Path $keepGen)) { Copy-Item $tmpGen $keepGen }
}
# vlc-cache-gen.exe hanya alat build, tidak ikut ke aplikasi
$genInApp = Join-Path $vlcDest "vlc-cache-gen.exe"
if (Test-Path $genInApp) { Remove-Item $genInApp -Force }
Write-Host "  OK" -ForegroundColor Green

# ---------------- .NET 4.8 ----------------
Write-Host "[2/2] .NET Framework 4.8 offline (untuk Windows 7)..." -ForegroundColor Cyan
$netDir = Split-Path -Parent $netDest
if (-not (Test-Path $netDir)) { New-Item -ItemType Directory -Path $netDir | Out-Null }
if (Test-MsSigned $netDest) { Write-Host "  sudah ada." }
else {
    $src = $null
    if (Test-MsSigned $netCache) { $src = $netCache; Write-Host "  diambil dari cache." }
    if (-not $src) {
        foreach ($p in (Find-Old "redist\$netName")) { if (Test-MsSigned $p) { $src = $p; Write-Host "  diambil dari versi lama: $p"; break } }
    }
    if ($src) { Copy-Item $src $netDest -Force }
    else {
        Write-Host "  mengunduh dari Microsoft (~112 MB, sekali saja)..."
        (New-Object System.Net.WebClient).DownloadFile("https://go.microsoft.com/fwlink/?linkid=2088631", $netDest)
        if (-not (Test-MsSigned $netDest)) { Remove-Item $netDest -Force; throw "Tanda tangan digital .NET tidak valid. Dibatalkan." }
    }
}
if (-not (Test-MsSigned $netCache)) { Copy-Item $netDest $netCache -Force }
Write-Host "  OK" -ForegroundColor Green
