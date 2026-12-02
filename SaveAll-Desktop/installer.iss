; SaveAll Desktop - installer (Inno Setup 6). Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy.
; Dibuat oleh 3-BUAT-INSTALLER.bat:  ISCC /DVARIANT=win10 installer.iss   atau   /DVARIANT=win7

#ifndef VARIANT
  #define VARIANT "win10"
#endif
#define AppVer "1.2.18"
#define Src "dist\" + VARIANT + "\SaveAll Desktop"

[Setup]
AppId={{6B2F3D51-8C4E-4E8A-9A7B-5A11DE5C0A11}
AppName=SaveAll Desktop
AppVersion={#AppVer}
AppVerName=SaveAll Desktop {#AppVer}
AppPublisher=Danny Lisandy
AppCopyright=Copyright (c) 2026 Danny Lisandy. Credit to Danny Lisandy.
VersionInfoVersion={#AppVer}.0
VersionInfoDescription=SaveAll Desktop Setup - Credit to Danny Lisandy
DefaultDirName={autopf}\SaveAll Desktop
DefaultGroupName=SaveAll Desktop
UninstallDisplayIcon={app}\SaveAll.exe
SetupIconFile=app.ico
OutputDir=installer-output
OutputBaseFilename=SaveAll-Desktop-Setup-v{#AppVer}-{#VARIANT}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
CloseApplications=yes
AppMutex=Local\SaveAllDesktop-DannyLisandy
LicenseFile=LICENSE.txt
#if VARIANT == "win7"
MinVersion=6.1sp1
#else
MinVersion=10.0
ArchitecturesAllowed=x64
#endif

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
#if FileExists(AddBackslash(CompilerPath) + "Languages\Indonesian.isl")
Name: "id"; MessagesFile: "compiler:Languages\Indonesian.isl"
#endif

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "magnet"; Description: "Buka link magnet: dengan SaveAll Desktop / Open magnet: links with SaveAll Desktop"; Flags: unchecked

[InstallDelete]
; Sisa versi lama di folder aplikasi: GrabAll (nama lama SaveAll) dan lokasi add-on lama.
; PENTING: folder add-on {app}\SaveAll, \ShieldAll, \ReachAll TIDAK dihapus saat update. Isinya ditimpa
; di tempat (lokasi & ID tetap), supaya browser tetap memakai add-on yang sama dan pengaturannya tidak hilang.
Type: filesandordirs; Name: "{app}\GrabAll"
Type: filesandordirs; Name: "{app}\TanpaIklan"
Type: filesandordirs; Name: "{app}\LintasVPN"
Type: filesandordirs; Name: "{app}\extension"
Type: filesandordirs; Name: "{app}\addons"
; Hanya indeks aturan lama di dalam folder ShieldAll (dibuat ulang otomatis oleh browser); foldernya sendiri tetap.
Type: filesandordirs; Name: "{app}\ShieldAll\_metadata"

[Dirs]
; Browser menulis data kecil ke folder add-on (ShieldAll: indeks aturan blokir), jadi pengguna boleh menulis di sini.
Name: "{app}\SaveAll"; Permissions: users-modify
Name: "{app}\ShieldAll"; Permissions: users-modify
Name: "{app}\ReachAll"; Permissions: users-modify

[Files]
Source: "{#Src}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
#if VARIANT == "win7"
  #if FileExists("redist\ndp48-x86-x64-allos-enu.exe")
Source: "redist\ndp48-x86-x64-allos-enu.exe"; DestDir: "{tmp}"; Flags: dontcopy
  #endif
  #if FileExists("redist\vc_redist.x86.exe")
Source: "redist\vc_redist.x86.exe"; DestDir: "{tmp}"; Flags: dontcopy
  #endif
#endif

[Icons]
Name: "{group}\SaveAll Desktop"; Filename: "{app}\SaveAll.exe"
Name: "{group}\README"; Filename: "{app}\README.txt"
Name: "{group}\{cm:UninstallProgram,SaveAll Desktop}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\SaveAll Desktop"; Filename: "{app}\SaveAll.exe"; Tasks: desktopicon

[Registry]
; Pembuka link magnet: (pilihan, tidak tercentang). Dihapus lagi saat uninstall.
Root: HKA; Subkey: "Software\Classes\magnet"; ValueType: string; ValueName: ""; ValueData: "URL:Magnet Link"; Flags: uninsdeletekey; Tasks: magnet
Root: HKA; Subkey: "Software\Classes\magnet"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""; Tasks: magnet
Root: HKA; Subkey: "Software\Classes\magnet\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\SaveAll.exe"",0"; Tasks: magnet
Root: HKA; Subkey: "Software\Classes\magnet\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\SaveAll.exe"" ""%1"""; Tasks: magnet

[CustomMessages]
en.GuideRun=Open SaveAll Desktop and add the SaveAll + ShieldAll + ReachAll add-ons to your browser
#if FileExists(AddBackslash(CompilerPath) + "Languages\Indonesian.isl")
id.GuideRun=Buka SaveAll Desktop dan pasang add-on SaveAll + ShieldAll + ReachAll ke browser
#endif

[Messages]
en.FinishedLabel=SaveAll Desktop is installed.%n%nLast step: add the SaveAll, ShieldAll (ad blocker) and ReachAll (proxy) add-ons to your browser (Chrome, Edge, Opera, Brave, Firefox) in one go. Leave the box below checked and click Finish: the step-by-step guide opens.%n%nYou can open it again later from the "Browser extension" button in SaveAll Desktop.
#if FileExists(AddBackslash(CompilerPath) + "Languages\Indonesian.isl")
id.FinishedLabel=SaveAll Desktop sudah terpasang.%n%nLangkah terakhir: pasang add-on SaveAll, ShieldAll (blokir iklan) dan ReachAll (proxy) di browser (Chrome, Edge, Opera, Brave, Firefox) sekali jalan. Biarkan kotak di bawah tercentang lalu klik Selesai: panduan langkah demi langkah langsung terbuka.%n%nPanduan bisa dibuka lagi kapan saja lewat tombol "Extension browser" di SaveAll Desktop.
#endif

[Run]
; Daftarkan helper untuk extension SaveAll di browser (untuk pengguna yang memasang, tanpa hak admin)
Filename: "{app}\SaveAll.exe"; Parameters: "--register"; Flags: runasoriginaluser runhidden waituntilterminated
; Setelah selesai: buka SaveAll Desktop + panduan pasang add-on ke browser (bawaan tercentang)
Filename: "{app}\SaveAll.exe"; Parameters: "--guide"; Description: "{cm:GuideRun}"; Flags: runasoriginaluser nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\SaveAll.exe"; Parameters: "--unregister"; Flags: runhidden waituntilterminated; RunOnceId: "SaveAllUnregister"

[Code]
var
  RestartNeeded: Boolean;

function DotNet48Missing(): Boolean;
var
  rel: Cardinal;
begin
  Result := True;
  if RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Install', rel) then
    if rel = 1 then
      if RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', rel) then
        Result := rel < 528040;   // 4.8
end;

function DotNet4Present(): Boolean;
var
  v: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Install', v) and (v = 1);
end;

function UcrtMissing(): Boolean;
begin
  Result := not FileExists(ExpandConstant('{sys}\ucrtbase.dll'));
end;

function RunRedist(f, params, name: String): String;
var
  code: Integer;
begin
  Result := '';
  ExtractTemporaryFile(f);
  if not Exec(ExpandConstant('{tmp}\') + f, params, '', SW_SHOW, ewWaitUntilTerminated, code) then
    Result := name + ' gagal dijalankan.'
  else if (code = 3010) or (code = 1641) then
    RestartNeeded := True
  else if (code <> 0) and (code <> 1638) and (code <> 5100) then
    Result := name + ' gagal dipasang (kode ' + IntToStr(code) + ').';
end;

// Mesin unduh SaveAll yang sedang dipakai browser (python/aria2/ffmpeg/deno dari folder {app}\engine)
// dihentikan dulu supaya file-nya bisa diganti tanpa pertanyaan "applications are using files".
// Hanya proses dari folder SaveAll Desktop sendiri; extension browser otomatis menyambung lagi.
procedure StopEngine();
var
  Loc, Svc, Procs, Obj: Variant;
  i: Integer;
  dir, p: String;
begin
  dir := Lowercase(AddBackslash(ExpandConstant('{app}')) + 'engine\');
  try
    Loc := CreateOleObject('WbemScripting.SWbemLocator');
    Svc := Loc.ConnectServer('.', 'root\CIMV2');
    Procs := Svc.ExecQuery('SELECT ProcessId, ExecutablePath, Name FROM Win32_Process WHERE Name = ''python.exe'' OR Name = ''aria2c.exe'' OR Name = ''ffmpeg.exe'' OR Name = ''deno.exe''');
    for i := 0 to Procs.Count - 1 do
    begin
      Obj := Procs.ItemIndex(i);
      if not VarIsNull(Obj.ExecutablePath) then
      begin
        p := Obj.ExecutablePath;          // Variant -> String dulu
        p := Lowercase(p);
        if Pos(dir, p) = 1 then
          Obj.Terminate();
      end;
    end;
    Sleep(800);
  except
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  RestartNeeded := False;
  StopEngine();
#if VARIANT == "win7"
  #if FileExists("redist\ndp48-x86-x64-allos-enu.exe")
  if DotNet48Missing() then
  begin
    WizardForm.PreparingLabel.Caption := 'Memasang .NET Framework 4.8 (beberapa menit)...';
    Result := RunRedist('ndp48-x86-x64-allos-enu.exe', '/q /norestart', '.NET Framework 4.8');
    if Result <> '' then Exit;
  end;
  #endif
  #if FileExists("redist\vc_redist.x86.exe")
  if UcrtMissing() then
  begin
    WizardForm.PreparingLabel.Caption := 'Memasang Visual C++ Runtime...';
    Result := RunRedist('vc_redist.x86.exe', '/install /quiet /norestart', 'Visual C++ Runtime');
    if Result <> '' then Exit;
  end;
  #endif
#endif
  if not DotNet4Present() and not RestartNeeded then
    Result := 'SaveAll Desktop butuh .NET Framework 4 (disarankan 4.8). Pasang dari situs Microsoft lalu jalankan setup ini lagi.';
  NeedsRestart := RestartNeeded;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    StopEngine();
end;
