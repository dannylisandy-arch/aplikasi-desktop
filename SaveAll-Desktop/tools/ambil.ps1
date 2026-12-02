# SaveAll Desktop - ambil komponen (Python, yt-dlp, ffmpeg, aria2, Deno, .NET, VC++)
# Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy.
# Kompatibel PowerShell 2.0 (Windows 7). Setiap unduhan diperiksa: SHA-256 dari server resmi atau tanda tangan digital.
param([string]$Varian = "semua")

$ErrorActionPreference = "Stop"
trap {
    Write-Host ""
    Write-Host ("  GAGAL: " + $_.Exception.Message) -ForegroundColor Red
    Write-Host ("  (baris " + $_.InvocationInfo.ScriptLineNumber + ")")
    Write-Host "  Kirim tampilan ini ke Claude."
    exit 1
}
$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
# Komponen disimpan di satu tempat untuk semua versi (%LOCALAPPDATA%\SaveAll Desktop Build), lalu disalin ke
# folder komponen\ dan redist\ versi ini. ZIP versi baru di folder baru tidak perlu mengunduh ulang.
$Store = Join-Path $env:LOCALAPPDATA "SaveAll Desktop Build"
$Komp = Join-Path $Store "komponen"
$Redist = Join-Path $Store "redist"
$Cache = Join-Path $Komp "_unduhan"
$LocalKomp = Join-Path $Root "komponen"
$LocalRedist = Join-Path $Root "redist"
$seed = -not (Test-Path $Komp)
foreach ($d in @($Store, $Komp, $Redist, $Cache)) { if (-not (Test-Path $d)) { New-Item -ItemType Directory -Path $d | Out-Null } }
if ($seed) {
    # Pertama kali: pakai komponen yang sudah ada di folder ini (hemat unduhan)
    foreach ($pair in @(@($LocalKomp, $Komp), @($LocalRedist, $Redist))) {
        if (Test-Path $pair[0]) {
            foreach ($it in @(Get-ChildItem $pair[0])) {
                if ($it -ne $null -and $it.Name -ne "_unduhan") { Copy-Item $it.FullName (Join-Path $pair[1] $it.Name) -Recurse -Force }
            }
        }
    }
}

function Mirror-Local() {
    foreach ($pair in @(@($Komp, $LocalKomp), @($Redist, $LocalRedist))) {
        if (-not (Test-Path $pair[1])) { New-Item -ItemType Directory -Path $pair[1] | Out-Null }
        foreach ($it in @(Get-ChildItem $pair[0])) {
            if ($it -eq $null -or $it.Name -eq "_unduhan") { continue }
            $dst = Join-Path $pair[1] $it.Name
            if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
            Copy-Item $it.FullName $dst -Recurse -Force
        }
    }
    Say "  Komponen disalin ke folder komponen\ dan redist\ (simpanan: $Store)"
}

# TLS 1.2 (Windows 7 bawaan hanya TLS 1.0)
try { [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor 3072 } catch { }

function Say($t) { Write-Host $t }
function Fail($t) { Write-Host ""; Write-Host "  GAGAL: $t" -ForegroundColor Red; Write-Host "  Kirim tampilan ini ke Claude."; exit 1 }

function Web() {
    $w = New-Object System.Net.WebClient
    $w.Headers.Add("User-Agent", "SaveAll-Desktop-Builder")
    return $w
}

function Get-Text($url) {
    # Dicoba sampai 3x (server GitHub kadang menolak sesaat / batas permintaan).
    # Di build otomatis GitHub Actions, permintaan ke api.github.com memakai token bawaan (GH_TOKEN)
    # supaya tidak kena batas 60 permintaan/jam per alamat IP.
    $last = $null
    for ($n = 1; $n -le 3; $n++) {
        try {
            $w = Web
            $w.Encoding = [System.Text.Encoding]::UTF8
            if ($env:GH_TOKEN -and $url.StartsWith("https://api.github.com/")) {
                $w.Headers.Add("Authorization", "Bearer " + $env:GH_TOKEN)
            }
            return $w.DownloadString($url)
        } catch {
            $last = $_
            if ($n -lt 3) { Start-Sleep -Seconds (5 * $n) }
        }
    }
    throw $last
}

function Get-File($url, $out) {
    if (Test-Path $out) { Remove-Item $out -Force }
    Say "      unduh: $url"
    (Web).DownloadFile($url, $out)
}

function Sha256($file) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $fs = [System.IO.File]::OpenRead($file)
    try { $h = $sha.ComputeHash($fs) } finally { $fs.Close() }
    return ([BitConverter]::ToString($h) -replace "-", "").ToLower()
}

function Check-Hash($file, $want, $label) {
    $want = ("" + $want).ToLower().Trim()
    if ($want -notmatch "^[0-9a-f]{64}$") { Fail "$label : SHA-256 dari server resmi tidak ditemukan" }
    $got = Sha256 $file
    if ($got -ne $want) { Remove-Item $file -Force; Fail "$label : SHA-256 tidak cocok (file dihapus)" }
    Say "      SHA-256 cocok: $label"
}

function Check-Signed($file, $who, $label) {
    $s = Get-AuthenticodeSignature $file
    if ($s.Status -ne "Valid" -or $s.SignerCertificate -eq $null -or $s.SignerCertificate.Subject -notmatch $who) {
        Remove-Item $file -Force -ErrorAction SilentlyContinue
        Fail "$label : tanda tangan digital tidak valid (bukan $who)"
    }
    Say "      Tanda tangan valid ($who): $label"
}

function Unzip($zip, $dest) {
    if (-not (Test-Path $dest)) { New-Item -ItemType Directory -Path $dest | Out-Null }
    if (Get-Command Expand-Archive -ErrorAction SilentlyContinue) {
        Expand-Archive -Path $zip -DestinationPath $dest -Force
    } else {
        $sh = New-Object -ComObject Shell.Application
        $sh.NameSpace($dest).CopyHere($sh.NameSpace($zip).Items(), 0x14)
    }
}

# SHA-256 aset rilis GitHub dari API resmi GitHub (kolom "digest")
function GitHub-Digest($repo, $tag, $asset) {
    $api = "https://api.github.com/repos/$repo/releases/tags/$tag"
    if ($tag -eq "latest") { $api = "https://api.github.com/repos/$repo/releases/latest" }
    try { $j = Get-Text $api } catch { Say ("      (API GitHub tidak bisa dibuka: " + $_.Exception.Message + ")"); return "" }
    $i = $j.IndexOf('"name":"' + $asset + '"')
    if ($i -lt 0) { $i = $j.IndexOf('"name": "' + $asset + '"') }
    if ($i -lt 0) { return "" }
    $end = $j.IndexOf('browser_download_url', $i)
    if ($end -lt 0) { $end = $j.Length }
    $part = $j.Substring($i, $end - $i)
    $m = [regex]::Match($part, '"digest"\s*:\s*"sha256:([0-9a-f]{64})"')
    if ($m.Success) { return $m.Groups[1].Value }
    return ""
}

# SHA-256 dari manifest resmi winget (github.com/microsoft/winget-pkgs) bila GitHub tidak memberi digest
function Winget-Sha($path, $url) {
    try { $y = Get-Text ("https://raw.githubusercontent.com/microsoft/winget-pkgs/master/manifests/" + $path) } catch { return "" }
    $i = $y.IndexOf($url)
    if ($i -lt 0) { return "" }
    $m = [regex]::Match($y.Substring($i), 'InstallerSha256:\s*([0-9A-Fa-f]{64})')
    if ($m.Success) { return $m.Groups[1].Value }
    return ""
}

function Extract-Names($zip, $dest, $names) {
    $tmp = Join-Path $Cache ("x_" + [IO.Path]::GetFileNameWithoutExtension($zip))
    if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
    Unzip $zip $tmp
    if (-not (Test-Path $dest)) { New-Item -ItemType Directory -Path $dest | Out-Null }
    $n = 0
    foreach ($f in (Get-ChildItem $tmp -Recurse | Where-Object { -not $_.PSIsContainer })) {
        if ($names -contains $f.Name.ToLower()) { Copy-Item $f.FullName (Join-Path $dest $f.Name.ToLower()) -Force; $n++ }
    }
    Remove-Item $tmp -Recurse -Force
    if ($n -eq 0) { Fail "file $names tidak ditemukan di $zip" }
}

# ---------- Paket Python dari PyPI tanpa menjalankan Python (wheel murni, SHA-256 dari PyPI) ----------
$Wheels = @("yt-dlp", "gallery-dl", "requests", "urllib3", "idna", "charset-normalizer", "certifi", "mutagen", "websockets")
$WheelsRequired = @("yt-dlp", "gallery-dl")
# Wheel biner (Windows 10/11 64-bit saja): curl_cffi membuat yt-dlp menyamar sebagai Chrome sungguhan
# (sidik TLS sama), untuk server video yang menolak (403) program selain browser. Tidak wajib.
$BinWheels = @("pycparser", "cffi", "curl_cffi")
# Batas atas versi (harus di bawah ini) agar cocok dengan yt-dlp: yt-dlp menerima curl-cffi < 0.18
$MaxBelow = @{ "curl_cffi" = "0.18" }

function Ver-Parts($v) {
    if ($v -match "(a|b|rc|dev|alpha|beta|pre)[0-9]*") { return $null }
    $m = [regex]::Matches(($v -split "\+")[0], "[0-9]+")
    if ($m.Count -eq 0) { return $null }
    $r = @()
    foreach ($x in $m) { $r += [int64]$x.Value }
    return ,$r
}

function Ver-Cmp($a, $b) {
    $n = [Math]::Max($a.Count, $b.Count)
    for ($i = 0; $i -lt $n; $i++) {
        $x = 0; $y = 0
        if ($i -lt $a.Count) { $x = $a[$i] }
        if ($i -lt $b.Count) { $y = $b[$i] }
        if ($x -lt $y) { return -1 }
        if ($x -gt $y) { return 1 }
    }
    return 0
}

function Py-Ok($spec, $have) {
    if (-not $spec) { return $true }
    foreach ($c in ($spec -split ",")) {
        $c = $c.Trim()
        if ($c -notmatch "^(~=|==|!=|>=|<=|>|<)\s*([0-9][0-9.]*)(\.\*)?$") { continue }
        $op = $matches[1]; $star = $matches[3]
        $want = @(); foreach ($x in ($matches[2].TrimEnd(".") -split "\.")) { $want += [int64]$x }
        $cut = @(); for ($i = 0; $i -lt $want.Count -and $i -lt $have.Count; $i++) { $cut += $have[$i] }
        if ($star -or $op -eq "==" -or $op -eq "!=") {
            $eq = (Ver-Cmp $cut $want) -eq 0
            if ($op -eq "!=") { if ($eq) { return $false } } elseif (-not $eq) { return $false }
            continue
        }
        $cmp = Ver-Cmp $have $want
        if ($op -eq ">=" -and $cmp -lt 0) { return $false }
        if ($op -eq ">" -and $cmp -le 0) { return $false }
        if ($op -eq "<=" -and $cmp -gt 0) { return $false }
        if ($op -eq "<" -and $cmp -ge 0) { return $false }
        if ($op -eq "~=") {
            if ($cmp -lt 0) { return $false }
            $pre = @(); for ($i = 0; $i -lt $want.Count - 1; $i++) { $pre += $want[$i] }
            $hp = @(); for ($i = 0; $i -lt $want.Count - 1 -and $i -lt $have.Count; $i++) { $hp += $have[$i] }
            if ((Ver-Cmp $hp $pre) -ne 0) { return $false }
        }
    }
    return $true
}

function Json-Read($text) {
    Add-Type -AssemblyName System.Web.Extensions
    $js = New-Object System.Web.Script.Serialization.JavaScriptSerializer
    $js.MaxJsonLength = [int]::MaxValue
    return $js.DeserializeObject($text)
}

# Wheel cocok? Murni (py3-none-any), atau biner Windows: cp3XY-cp3XY-<plat> / cp3X-abi3-<plat> (X <= versi Python)
function Wheel-Ok($fn, $have, $plat) {
    if ($fn -match "-(py3|py2\.py3)-none-any\.whl$") { return $true }
    if ($plat -eq "") { return $false }
    $minor = $have[1]
    if ($fn -match ("-cp3(\d+)-cp3(\d+)-" + [regex]::Escape($plat) + "\.whl$")) { return ([int64]$matches[1] -eq $minor -and [int64]$matches[2] -eq $minor) }
    if ($fn -match ("-cp3(\d+)-abi3-" + [regex]::Escape($plat) + "\.whl$")) { return ([int64]$matches[1] -le $minor) }
    return $false
}

function Install-Wheels($site, $pyVer, $plat) {
    $have = @(); foreach ($x in ($pyVer -split "\.")) { $have += [int64]$x }
    Say "      Python $pyVer -> $site"
    $errors = 0
    $list = @($Wheels)
    if ($plat -ne "") { $list += $BinWheels }
    foreach ($name in $list) {
        $req = $WheelsRequired -contains $name
        try {
            $d = Json-Read (Get-Text "https://pypi.org/pypi/$name/json")
            $best = $null; $bestVer = ""; $bestFile = $null
            foreach ($ver in $d["releases"].Keys) {
                $vt = Ver-Parts $ver
                if ($null -eq $vt) { continue }
                if ($MaxBelow.ContainsKey($name) -and (Ver-Cmp $vt (Ver-Parts $MaxBelow[$name])) -ge 0) { continue }
                foreach ($f in $d["releases"][$ver]) {
                    $fn = "" + $f["filename"]
                    if ($f["packagetype"] -ne "bdist_wheel" -or $f["yanked"] -eq $true) { continue }
                    if (-not (Wheel-Ok $fn $have $plat)) { continue }
                    if (-not (Py-Ok ("" + $f["requires_python"]) $have)) { continue }
                    if ($null -eq $best -or (Ver-Cmp $vt $best) -gt 0) { $best = $vt; $bestVer = $ver; $bestFile = $f }
                }
            }
            if ($null -eq $bestFile) {
                if ($req) { throw "tidak ada versi yang cocok untuk Python $pyVer" }
                Say "      - $name : dilewati (tidak ada wheel murni)"
                continue
            }
            $norm = ($name -replace "[-_.]+", "_").ToLower()
            $old = @(Get-ChildItem $site -ErrorAction SilentlyContinue | Where-Object {
                $_.PSIsContainer -and $_.Name -match "^(.+?)-([^-]+)\.dist-info$" -and (($matches[1] -replace "[-_.]+", "_").ToLower() -eq $norm) })
            if ($old.Count -gt 0 -and $old[0].Name -match "-([^-]+)\.dist-info$" -and $matches[1] -eq $bestVer) {
                Say "      = $name $bestVer sudah terpasang"
                continue
            }
            $url = "" + $bestFile["url"]
            if ($url -notmatch "^https://files\.pythonhosted\.org/") { throw "alamat unduhan tidak resmi: $url" }
            $zip = Join-Path $Cache ($norm + ".zip")
            (Web).DownloadFile($url, $zip)
            Check-Hash $zip ("" + $bestFile["digests"]["sha256"]) "$name $bestVer"
            $tmp = Join-Path $Cache ("whl_" + $norm)
            if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
            Unzip $zip $tmp
            foreach ($o in $old) { Remove-Item $o.FullName -Recurse -Force }
            foreach ($it in (Get-ChildItem $tmp)) {
                $dst = Join-Path $site $it.Name
                if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
                Move-Item $it.FullName $dst
            }
            Remove-Item $tmp -Recurse -Force
            Remove-Item $zip -Force
            Say "      + $name $bestVer terpasang"
        } catch {
            Say ("      ! $name : " + $_.Exception.Message)
            if ($req) { $errors++ }
        }
    }
    if ($errors -gt 0) { Fail "paket Python (yt-dlp/gallery-dl) gagal dipasang" }
}

function Build-Variant($v) {
    Say ""
    Say "=== Komponen untuk versi $v ==="
    $dir = Join-Path $Komp $v
    $py = Join-Path $dir "python"
    $bin = Join-Path $dir "bin"
    if (-not (Test-Path $bin)) { New-Item -ItemType Directory -Path $bin | Out-Null }

    if ($v -eq "win7") {
        $pyVer = "3.8.10"; $pyZip = "python-3.8.10-embed-win32.zip"; $pyTag = "38"
        $ffAsset = "ffmpeg-master-latest-win32-gpl.zip"
        $ariaAsset = "aria2-1.37.0-win-32bit-build1.zip"; $ariaArch = "x86"
    } else {
        $pyVer = "3.12.10"; $pyZip = "python-3.12.10-embed-amd64.zip"; $pyTag = "312"
        $ffAsset = "ffmpeg-master-latest-win64-gpl.zip"
        $ariaAsset = "aria2-1.37.0-win-64bit-build1.zip"; $ariaArch = "x64"
    }

    # 1. Python embeddable (python.org) - diperiksa tanda tangan Python Software Foundation
    Say "  [1/5] Python $pyVer"
    # Python yang sudah ada diperiksa dulu: file bisa hilang (mis. dihapus antivirus). Rusak = diunduh ulang.
    if (Test-Path (Join-Path $py "python.exe")) {
        $need = @("python$pyTag.dll", "python$pyTag.zip", "_socket.pyd", "_ssl.pyd", "select.pyd", "unicodedata.pyd")
        $miss = @($need | Where-Object { -not (Test-Path (Join-Path $py $_)) })
        if ($miss.Count -gt 0) {
            Say ("      tidak lengkap (" + ($miss -join ", ") + "), diunduh ulang")
            Remove-Item $py -Recurse -Force
        }
    }
    if (-not (Test-Path (Join-Path $py "python.exe"))) {
        $z = Join-Path $Cache $pyZip
        Get-File "https://www.python.org/ftp/python/$pyVer/$pyZip" $z
        Unzip $z $py
        Check-Signed (Join-Path $py "python.exe") "Python Software Foundation" "python.exe $pyVer"
        Remove-Item $z -Force
    } else { Say "      sudah ada" }
    # sys.path: pustaka bawaan + Lib\site-packages
    $pth = Join-Path $py ("python" + $pyTag + "._pth")
    Set-Content -Path $pth -Value @("python$pyTag.zip", ".", "Lib\site-packages", "import site") -Encoding ASCII
    $site = Join-Path $py "Lib\site-packages"
    if (-not (Test-Path $site)) { New-Item -ItemType Directory -Path $site | Out-Null }

    # 2. yt-dlp, gallery-dl & pendukung (PyPI, SHA-256 dari PyPI) - versi terbaru yang cocok dengan Python ini
    Say "  [2/5] yt-dlp, gallery-dl (PyPI)"
    if ($v -eq "win7") { Install-Wheels $site $pyVer "" } else { Install-Wheels $site $pyVer "win_amd64" }

    # 3. ffmpeg (yt-dlp/FFmpeg-Builds) - SHA-256 dari GitHub
    Say "  [3/5] ffmpeg"
    if (-not (Test-Path (Join-Path $bin "ffmpeg.exe"))) {
        $z = Join-Path $Cache $ffAsset
        Get-File "https://github.com/yt-dlp/FFmpeg-Builds/releases/download/latest/$ffAsset" $z
        Check-Hash $z (GitHub-Digest "yt-dlp/FFmpeg-Builds" "latest" $ffAsset) "ffmpeg"
        Extract-Names $z $bin @("ffmpeg.exe", "ffprobe.exe")
        Remove-Item $z -Force
    } else { Say "      sudah ada" }

    # 4. aria2 (torrent) - SHA-256 dari GitHub atau manifest resmi winget
    Say "  [4/5] aria2"
    if (-not (Test-Path (Join-Path $bin "aria2c.exe"))) {
        $url = "https://github.com/aria2/aria2/releases/download/release-1.37.0/$ariaAsset"
        $z = Join-Path $Cache $ariaAsset
        Get-File $url $z
        $h = GitHub-Digest "aria2/aria2" "release-1.37.0" $ariaAsset
        if ($h -eq "") { $h = Winget-Sha "a/aria2/aria2/1.37.0/aria2.aria2.installer.yaml" $url }
        Check-Hash $z $h "aria2"
        Extract-Names $z $bin @("aria2c.exe")
        Remove-Item $z -Force
    } else { Say "      sudah ada" }

    # 5. Deno (hanya Windows 10/11 64-bit; dibutuhkan yt-dlp untuk YouTube)
    Say "  [5/5] Deno"
    if ($v -eq "win7") { Say "      dilewati: Deno tidak mendukung Windows 7/8 (YouTube terbatas di versi ini)" }
    elseif (-not (Test-Path (Join-Path $bin "deno.exe"))) {
        $asset = "deno-x86_64-pc-windows-msvc.zip"
        $z = Join-Path $Cache $asset
        Get-File "https://github.com/denoland/deno/releases/latest/download/$asset" $z
        $h = GitHub-Digest "denoland/deno" "latest" $asset
        if ($h -eq "") {
            $t = Get-Text "https://github.com/denoland/deno/releases/latest/download/$asset.sha256sum"
            $m = [regex]::Match($t, "[0-9a-fA-F]{64}")
            if ($m.Success) { $h = $m.Value }
        }
        Check-Hash $z $h "Deno"
        Extract-Names $z $bin @("deno.exe")
        Remove-Item $z -Force
    } else { Say "      sudah ada" }
}

function Get-Redist() {
    Say ""
    Say "=== Paket pendukung Windows 7 (.NET 4.8, VC++) ==="
    $ndp = Join-Path $Redist "ndp48-x86-x64-allos-enu.exe"
    if (-not (Test-Path $ndp)) {
        Get-File "https://go.microsoft.com/fwlink/?linkid=2088631" $ndp
        Check-Signed $ndp "Microsoft Corporation" ".NET Framework 4.8"
    } else { Say "      .NET 4.8 sudah ada" }
    $vc = Join-Path $Redist "vc_redist.x86.exe"
    if (-not (Test-Path $vc)) {
        Get-File "https://aka.ms/vs/17/release/vc_redist.x86.exe" $vc
        Check-Signed $vc "Microsoft Corporation" "Visual C++ Redistributable x86"
    } else { Say "      VC++ x86 sudah ada" }
}

Say "SaveAll Desktop - ambil komponen ($Varian). Credit to Danny Lisandy."
if ($Varian -eq "win10" -or $Varian -eq "semua") { Build-Variant "win10" }
if ($Varian -eq "win7" -or $Varian -eq "semua") { Build-Variant "win7"; Get-Redist }
Mirror-Local
Say ""
Say "Selesai. Lanjutkan dengan 2-BUILD.bat"
exit 0
