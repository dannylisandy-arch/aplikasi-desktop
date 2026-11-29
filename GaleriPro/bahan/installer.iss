; GaleriPro v1.2.2 - Inno Setup 6 script
; Credit to Danny Lisandy
#define AppName "GaleriPro"
#define AppVersion "1.2.2"
#define AppExe "GaleriPro.exe"
#define ProgId "GaleriPro.Gambar"
#define NetFile "ndp48-x86-x64-allos-enu.exe"
#if FileExists(AddBackslash(SourcePath) + "..\redist\" + NetFile)
  #define HasNet
#endif

[Setup]
; semua path relatif ke folder utama GaleriPro (satu tingkat di atas folder bahan)
SourceDir=..
AppId={{8F1C2A3B-6D4E-4B7A-9C21-5E7F3A9D0B12}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} v{#AppVersion}
AppPublisher=Danny Lisandy
AppComments=Penampil & pengelola foto - Credit to Danny Lisandy
AppCopyright=Credit to Danny Lisandy
VersionInfoVersion={#AppVersion}.0
VersionInfoDescription={#AppName} v{#AppVersion} Setup
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=installer-output
OutputBaseFilename={#AppName}-Setup-v{#AppVersion}
SetupIconFile=bahan\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName} v{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
MinVersion=6.1sp1
PrivilegesRequired=admin
ChangesAssociations=yes
CloseApplications=yes

[Tasks]
Name: "setdefault"; Description: "Jadikan GaleriPro aplikasi foto default (JPG, PNG, BMP, GIF, TIFF)"; GroupDescription: "Asosiasi file:"
Name: "printscreen"; Description: "Tombol Print Screen langsung ke GaleriPro (PrtScn / Alt+PrtScn / Ctrl+PrtScn)"; GroupDescription: "Screenshot:"
Name: "desktopicon"; Description: "Buat ikon di Desktop"; GroupDescription: "Ikon:"

[Files]
Source: "dist\GaleriPro\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
#ifdef HasNet
Source: "redist\{#NetFile}"; Flags: dontcopy noencryption
#endif

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "{#AppName} v{#AppVersion} - Credit to Danny Lisandy"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon; Comment: "{#AppName} v{#AppVersion}"

[Registry]
; Satu ProgID per jenis file, masing-masing ikon berlabel (icons\*.ico)
Root: HKA; Subkey: "Software\Classes\GaleriPro.jpg"; ValueType: string; ValueData: "Gambar JPEG (GaleriPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\GaleriPro.jpg"; ValueType: string; ValueName: "FriendlyTypeName"; ValueData: "Gambar JPEG"
Root: HKA; Subkey: "Software\Classes\GaleriPro.jpg\DefaultIcon"; ValueType: string; ValueData: """{app}\icons\jpg.ico"""
Root: HKA; Subkey: "Software\Classes\GaleriPro.jpg\shell\open\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
Root: HKA; Subkey: "Software\Classes\GaleriPro.png"; ValueType: string; ValueData: "Gambar PNG (GaleriPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\GaleriPro.png"; ValueType: string; ValueName: "FriendlyTypeName"; ValueData: "Gambar PNG"
Root: HKA; Subkey: "Software\Classes\GaleriPro.png\DefaultIcon"; ValueType: string; ValueData: """{app}\icons\png.ico"""
Root: HKA; Subkey: "Software\Classes\GaleriPro.png\shell\open\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
Root: HKA; Subkey: "Software\Classes\GaleriPro.bmp"; ValueType: string; ValueData: "Gambar BMP (GaleriPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\GaleriPro.bmp"; ValueType: string; ValueName: "FriendlyTypeName"; ValueData: "Gambar BMP"
Root: HKA; Subkey: "Software\Classes\GaleriPro.bmp\DefaultIcon"; ValueType: string; ValueData: """{app}\icons\bmp.ico"""
Root: HKA; Subkey: "Software\Classes\GaleriPro.bmp\shell\open\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
Root: HKA; Subkey: "Software\Classes\GaleriPro.gif"; ValueType: string; ValueData: "Gambar GIF (GaleriPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\GaleriPro.gif"; ValueType: string; ValueName: "FriendlyTypeName"; ValueData: "Gambar GIF"
Root: HKA; Subkey: "Software\Classes\GaleriPro.gif\DefaultIcon"; ValueType: string; ValueData: """{app}\icons\gif.ico"""
Root: HKA; Subkey: "Software\Classes\GaleriPro.gif\shell\open\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
Root: HKA; Subkey: "Software\Classes\GaleriPro.tif"; ValueType: string; ValueData: "Gambar TIFF (GaleriPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\GaleriPro.tif"; ValueType: string; ValueName: "FriendlyTypeName"; ValueData: "Gambar TIFF"
Root: HKA; Subkey: "Software\Classes\GaleriPro.tif\DefaultIcon"; ValueType: string; ValueData: """{app}\icons\tif.ico"""
Root: HKA; Subkey: "Software\Classes\GaleriPro.tif\shell\open\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
; ProgID lama v1.0.1 tetap ada (ikon JPG) agar default lama tidak rusak
Root: HKA; Subkey: "Software\Classes\{#ProgId}"; ValueType: string; ValueData: "Gambar (GaleriPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\{#ProgId}\DefaultIcon"; ValueType: string; ValueData: """{app}\icons\jpg.ico"""
Root: HKA; Subkey: "Software\Classes\{#ProgId}\shell\open\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "{#AppName}"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\shell\open\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
; Open with
Root: HKA; Subkey: "Software\Classes\.jpg\OpenWithProgids"; ValueType: none; ValueName: "GaleriPro.jpg"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.jpg\OpenWithProgids"; ValueType: none; ValueName: "{#ProgId}"; Flags: deletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".jpg"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\.jpeg\OpenWithProgids"; ValueType: none; ValueName: "GaleriPro.jpg"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.jpeg\OpenWithProgids"; ValueType: none; ValueName: "{#ProgId}"; Flags: deletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".jpeg"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\.jpe\OpenWithProgids"; ValueType: none; ValueName: "GaleriPro.jpg"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.jpe\OpenWithProgids"; ValueType: none; ValueName: "{#ProgId}"; Flags: deletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".jpe"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\.jfif\OpenWithProgids"; ValueType: none; ValueName: "GaleriPro.jpg"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.jfif\OpenWithProgids"; ValueType: none; ValueName: "{#ProgId}"; Flags: deletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".jfif"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\.png\OpenWithProgids"; ValueType: none; ValueName: "GaleriPro.png"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.png\OpenWithProgids"; ValueType: none; ValueName: "{#ProgId}"; Flags: deletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".png"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\.bmp\OpenWithProgids"; ValueType: none; ValueName: "GaleriPro.bmp"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.bmp\OpenWithProgids"; ValueType: none; ValueName: "{#ProgId}"; Flags: deletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".bmp"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\.gif\OpenWithProgids"; ValueType: none; ValueName: "GaleriPro.gif"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.gif\OpenWithProgids"; ValueType: none; ValueName: "{#ProgId}"; Flags: deletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".gif"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\.tif\OpenWithProgids"; ValueType: none; ValueName: "GaleriPro.tif"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.tif\OpenWithProgids"; ValueType: none; ValueName: "{#ProgId}"; Flags: deletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".tif"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\.tiff\OpenWithProgids"; ValueType: none; ValueName: "GaleriPro.tif"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.tiff\OpenWithProgids"; ValueType: none; ValueName: "{#ProgId}"; Flags: deletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".tiff"; ValueData: ""
; Default Programs / Default Apps - view 64-bit dan 32-bit
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "{#AppName}"; Flags: uninsdeletekey; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Penampil & pengelola foto - Credit to Danny Lisandy"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities"; ValueType: string; ValueName: "ApplicationIcon"; ValueData: """{app}\{#AppExe}"",0"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".jpg"; ValueData: "GaleriPro.jpg"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".jpeg"; ValueData: "GaleriPro.jpg"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".jpe"; ValueData: "GaleriPro.jpg"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".jfif"; ValueData: "GaleriPro.jpg"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".png"; ValueData: "GaleriPro.png"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".bmp"; ValueData: "GaleriPro.bmp"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".gif"; ValueData: "GaleriPro.gif"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".tif"; ValueData: "GaleriPro.tif"; Check: IsWin64
Root: HKA64; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".tiff"; ValueData: "GaleriPro.tif"; Check: IsWin64
Root: HKA64; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "{#AppName}"; ValueData: "Software\{#AppName}\Capabilities"; Flags: uninsdeletevalue; Check: IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "{#AppName}"; Flags: uninsdeletekey; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Penampil & pengelola foto - Credit to Danny Lisandy"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities"; ValueType: string; ValueName: "ApplicationIcon"; ValueData: """{app}\{#AppExe}"",0"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".jpg"; ValueData: "GaleriPro.jpg"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".jpeg"; ValueData: "GaleriPro.jpg"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".jpe"; ValueData: "GaleriPro.jpg"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".jfif"; ValueData: "GaleriPro.jpg"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".png"; ValueData: "GaleriPro.png"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".bmp"; ValueData: "GaleriPro.bmp"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".gif"; ValueData: "GaleriPro.gif"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".tif"; ValueData: "GaleriPro.tif"; Check: not IsWin64
Root: HKA; Subkey: "Software\{#AppName}\Capabilities\FileAssociations"; ValueType: string; ValueName: ".tiff"; ValueData: "GaleriPro.tif"; Check: not IsWin64
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "{#AppName}"; ValueData: "Software\{#AppName}\Capabilities"; Flags: uninsdeletevalue; Check: not IsWin64

[Run]
; Win7: langsung jadi default. Win8/10/11: membuka halaman Default Apps ke GaleriPro.
Filename: "{app}\{#AppExe}"; Parameters: "/setdefault"; Tasks: setdefault; Flags: runasoriginaluser nowait; StatusMsg: "Mengatur asosiasi file..."
Filename: "{app}\{#AppExe}"; Parameters: "/tray-enable"; Tasks: printscreen; Flags: runasoriginaluser nowait; StatusMsg: "Mengaktifkan Print Screen..."
; segarkan cache ikon Windows
Filename: "{sys}\ie4uinit.exe"; Parameters: "-show"; Flags: runhidden runasoriginaluser skipifdoesntexist; Check: IsWin10OrNewer
Filename: "{sys}\ie4uinit.exe"; Parameters: "-ClearIconCache"; Flags: runhidden runasoriginaluser skipifdoesntexist; Check: not IsWin10OrNewer
Filename: "{app}\{#AppExe}"; Description: "Jalankan {#AppName} v{#AppVersion}"; Flags: postinstall nowait skipifsilent runasoriginaluser

[UninstallRun]
Filename: "{app}\{#AppExe}"; Parameters: "/unregister"; Flags: runhidden waituntilterminated; RunOnceId: "GaleriProUnregister"

[Code]
function IsWin10OrNewer: Boolean;
begin
  Result := GetWindowsVersion >= $0A000000;
end;

function NetInstalled: Boolean;
var
  v: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Install', v) and (v = 1);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  rc: Integer;
begin
  Result := '';
  // update: hentikan mode tray GaleriPro lama agar file bisa diganti
  if CheckForMutexes('GaleriPro.Tray.v1') and FileExists(ExpandConstant('{app}\{#AppExe}')) then
  begin
    Exec(ExpandConstant('{app}\{#AppExe}'), '/tray-stop', '', SW_HIDE, ewWaitUntilTerminated, rc);
    Sleep(800);
  end;
  if NetInstalled then Exit;
#ifdef HasNet
  WizardForm.PreparingLabel.Caption := 'Memasang .NET Framework 4.8 (beberapa menit, jangan matikan komputer)...';
  WizardForm.PreparingLabel.Visible := True;
  WizardForm.Refresh;
  ExtractTemporaryFile('{#NetFile}');
  if not Exec(ExpandConstant('{tmp}\{#NetFile}'), '/q /norestart', '', SW_SHOW, ewWaitUntilTerminated, rc) then
  begin
    Result := 'Gagal menjalankan installer .NET Framework 4.8.';
    Exit;
  end;
  if (rc = 3010) or (rc = 1641) then
    NeedsRestart := True
  else if rc <> 0 then
    Result := 'Pemasangan .NET Framework 4.8 gagal (kode ' + IntToStr(rc) + '). ' +
              'Pastikan Windows 7 sudah SP1 dan update sertifikat terpasang, lalu ulangi.';
#else
  Result := '.NET Framework 4.x belum terpasang dan installer ini dibuat tanpa .NET. ' +
            'Pasang .NET Framework 4.8 dulu, lalu jalankan Setup lagi.';
#endif
end;
