; ==============================================================
;  Installer PDF Studio  -  dibuat otomatis oleh build.bat
;  Butuh Inno Setup 6 (gratis): https://jrsoftware.org/isdl.php
;  Credit to Danny Lisandy
; ==============================================================

#define AppName "PDF Studio"
#define AppExe "PDFStudio.exe"
#define AppDir SourcePath + "hasil\PDF Studio"
#define AppVersion GetStringFileInfo(AppDir + "\" + AppExe, "ProductVersion")
#if AppVersion == ""
  #define AppVersion GetVersionNumbersString(AppDir + "\" + AppExe)
#endif

; Komponen yang dibundel (diunduh oleh 1-AMBIL-KOMPONEN.bat). Versi /DLITE = installer update
; ringan tanpa komponen (dipakai update otomatis; .NET dll. sudah terpasang dari Setup lengkap).
#ifndef LITE
  #if FileExists(SourcePath + "redist\ndp48-x86-x64-allos-enu.exe")
    #define HasNet
  #endif
  #if FileExists(SourcePath + "redist\vc_redist.x86.exe")
    #define HasVc86
  #endif
  #if FileExists(SourcePath + "redist\vc_redist.x64.exe")
    #define HasVc64
  #endif
#endif

[Setup]
AppId={{7C1F3E52-9A4B-4D8E-B6F1-5D2C8A9E0F13}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} v{#AppVersion}
AppPublisher=Danny Lisandy
AppCopyright=Credit to Danny Lisandy
VersionInfoVersion={#AppVersion}
VersionInfoDescription={#AppName} Setup
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=6.1sp1
OutputDir=hasil
#ifdef LITE
OutputBaseFilename=PDFStudio-Update-v{#AppVersion}
#else
OutputBaseFilename=PDFStudio-Setup-v{#AppVersion}
#endif
SetupIconFile=app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName} v{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
ChangesAssociations=yes

[Tasks]
Name: "desktopicon"; Description: "Buat shortcut di Desktop"; GroupDescription: "Shortcut:"
Name: "setdefault"; Description: "Jadikan PDF Studio aplikasi default untuk membuka file PDF"; GroupDescription: "File PDF:"

[Files]
Source: "{#AppDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
#ifdef HasNet
Source: "redist\ndp48-x86-x64-allos-enu.exe"; Flags: dontcopy
#endif
#ifdef HasVc86
Source: "redist\vc_redist.x86.exe"; Flags: dontcopy
#endif
#ifdef HasVc64
Source: "redist\vc_redist.x64.exe"; Flags: dontcopy
#endif

[Dirs]
; folder tessdata bisa diisi data OCR oleh pengguna
Name: "{app}\tessdata"; Permissions: users-modify

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\README PDF Studio"; Filename: "{app}\README.txt"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Daftarkan PDF Studio sebagai pembuka PDF (muncul di menu "Open with" untuk semua pengguna)
Root: HKA; Subkey: "Software\Classes\PDFStudio.Document"; ValueType: string; ValueData: "Dokumen PDF (PDF Studio)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\PDFStudio.Document\DefaultIcon"; ValueType: string; ValueData: """{app}\{#AppExe}"",0"
Root: HKA; Subkey: "Software\Classes\PDFStudio.Document\shell\open\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
Root: HKA; Subkey: "Software\Classes\.pdf\OpenWithProgids"; ValueType: string; ValueName: "PDFStudio.Document"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "{#AppName}"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\shell\open\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
Root: HKA; Subkey: "Software\Classes\Applications\{#AppExe}\SupportedTypes"; ValueType: string; ValueName: ".pdf"; ValueData: ""
; Klik kanan file PDF di Explorer > "Edit dengan PDF Studio" (tanpa mengubah aplikasi default)
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Edit"; ValueType: string; ValueData: "Edit dengan PDF Studio"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Edit"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\{#AppExe}"",0"
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Edit\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" ""%1"""
; Pilih beberapa PDF > klik kanan > "Gabungkan dengan PDF Studio"
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Merge"; ValueType: string; ValueData: "Gabungkan dengan PDF Studio"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Merge"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\{#AppExe}"",0"
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Merge"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\PDFStudio.Merge\command"; ValueType: string; ValueData: """{app}\{#AppExe}"" --merge ""%1"""
Root: HKA; Subkey: "Software\PDFStudio"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\PDFStudio\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "{#AppName}"
Root: HKA; Subkey: "Software\PDFStudio\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Baca, edit, gabung, kompres & konversi PDF. Credit to Danny Lisandy"
Root: HKA; Subkey: "Software\PDFStudio\Capabilities"; ValueType: string; ValueName: "ApplicationIcon"; ValueData: """{app}\{#AppExe}"",0"
Root: HKA; Subkey: "Software\PDFStudio\Capabilities\FileAssociations"; ValueType: string; ValueName: ".pdf"; ValueData: "PDFStudio.Document"
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "{#AppName}"; ValueData: "Software\PDFStudio\Capabilities"; Flags: uninsdeletevalue

[Run]
; Jadikan default (dijalankan sebagai pengguna biasa, bukan admin, agar berlaku di akun pengguna)
Filename: "{app}\{#AppExe}"; Parameters: "--set-default"; Tasks: setdefault; Check: CanRunApp; Flags: runasoriginaluser waituntilterminated; StatusMsg: "Mengatur PDF Studio sebagai aplikasi PDF..."
Filename: "{app}\{#AppExe}"; Description: "Jalankan {#AppName} sekarang"; Check: CanRunApp; Flags: postinstall nowait skipifsilent runasoriginaluser
; Update otomatis (mode diam): buka lagi PDF Studio setelah selesai
Filename: "{app}\{#AppExe}"; Flags: nowait runasoriginaluser; Check: CanRunSilent

[UninstallRun]
Filename: "{app}\{#AppExe}"; Parameters: "--unregister"; Flags: runhidden waituntilterminated; RunOnceId: "UnregisterPDFStudio"

[Code]
var
  NeedReboot: Boolean;

function IsDotNet48Installed: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
            and (Release >= 528040);
end;

function InitializeSetup: Boolean;
#ifndef HasNet
var
  ErrCode: Integer;
#endif
begin
  Result := True;
#ifndef HasNet
  if not IsDotNet48Installed then
  begin
    if MsgBox('PDF Studio membutuhkan .NET Framework 4.8 yang belum terpasang di PC ini.' + #13#10#13#10 +
              'Gunakan PDFStudio-Setup (versi lengkap) yang sudah membawa .NET 4.8,' + #13#10 +
              'atau pasang .NET Framework 4.8 secara manual.' + #13#10#13#10 +
              'Buka halaman unduhan .NET Framework 4.8 sekarang?', mbConfirmation, MB_YESNO) = IDYES then
      ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet-framework/net48', '', '', SW_SHOW, ewNoWait, ErrCode);
    Result := False;
  end;
#endif
end;

{ Jalankan installer komponen. True = berhasil (termasuk "perlu restart" / "versi lebih baru sudah ada"). }
function RunRedist(const FileName, Params, Title: String): Boolean;
var
  rc: Integer;
begin
  Result := False;
  WizardForm.StatusLabel.Caption := 'Memasang ' + Title + ' (mohon tunggu, bisa beberapa menit)...';
  WizardForm.ProgressGauge.Style := npbstMarquee;
  try
    ExtractTemporaryFile(FileName);
    if Exec(ExpandConstant('{tmp}\' + FileName), Params, '', SW_HIDE, ewWaitUntilTerminated, rc) then
    begin
      if (rc = 3010) or (rc = 1641) then begin NeedReboot := True; Result := True; end
      else if (rc = 0) or (rc = 1638) then Result := True
      else
        MsgBox(Title + ' gagal dipasang (kode ' + IntToStr(rc) + ').' + #13#10#13#10 +
               'Windows 7: pastikan Service Pack 1 dan update KB4490628 + KB4474419 sudah terpasang, ' +
               'lalu jalankan Setup ini lagi.', mbError, MB_OK);
    end;
  finally
    WizardForm.ProgressGauge.Style := npbstNormal;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep <> ssInstall then Exit;
#ifdef HasNet
  if not IsDotNet48Installed then
    RunRedist('ndp48-x86-x64-allos-enu.exe', '/q /norestart', '.NET Framework 4.8');
#endif
#ifdef HasVc86
  RunRedist('vc_redist.x86.exe', '/install /quiet /norestart', 'Visual C++ Runtime (x86)');
#endif
#ifdef HasVc64
  if IsWin64 then
    RunRedist('vc_redist.x64.exe', '/install /quiet /norestart', 'Visual C++ Runtime (x64)');
#endif
end;

function NeedRestart: Boolean;
begin
  Result := NeedReboot;
end;

{ Aplikasi baru boleh dijalankan bila .NET siap dan tidak menunggu restart. }
function CanRunApp: Boolean;
begin
  Result := (not NeedReboot) and IsDotNet48Installed;
end;

function CanRunSilent: Boolean;
begin
  Result := WizardSilent and CanRunApp;
end;
