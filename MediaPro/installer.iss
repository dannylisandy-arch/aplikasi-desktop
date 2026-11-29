; MediaPro Player - skrip Inno Setup 6
; Credit to Danny Lisandy
#define AppName "MediaPro Player"
#define AppVer "1.0.13"
#define DotNetFile "ndp48-x86-x64-allos-enu.exe"
#if FileExists(SourcePath + "redist\" + DotNetFile)
  #define DotNetBundled
#endif

[Setup]
AppId={{6F2A9C41-3B7E-4D58-9E21-0C4B7A5D1E93}
AppName={#AppName}
AppVersion={#AppVer}
AppVerName={#AppName} v{#AppVer}
AppPublisher=Danny Lisandy
AppCopyright=Credit to Danny Lisandy
DefaultDirName={autopf}\MediaPro
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=installer-output
OutputBaseFilename=MediaPro-Setup-v{#AppVer}
SetupIconFile=app.ico
UninstallDisplayIcon={app}\MediaPro.exe
UninstallDisplayName={#AppName} v{#AppVer}
Compression=lzma2
SolidCompression=yes
MinVersion=6.1sp1
PrivilegesRequired=admin
ChangesAssociations=yes
CloseApplications=yes
; Mode 64-bit di Windows 64-bit supaya registrasi Default Apps tercatat di registry yang benar
#if Ver >= 0x06030000
ArchitecturesInstallIn64BitMode=x64compatible
#else
ArchitecturesInstallIn64BitMode=x64
#endif
VersionInfoVersion=1.0.13.0
VersionInfoDescription={#AppName} Setup

[Tasks]
Name: "desktopicon"; Description: "Buat ikon di Desktop"; GroupDescription: "Tambahan:"
Name: "setdefault"; Description: "Jadikan MediaPro pemutar default video && musik (otomatis di Windows 7; di Windows 8/10/11 dibuka halaman Default Apps)"; GroupDescription: "Asosiasi file:"
Name: "assoc"; Description: "Tambahkan MediaPro ke menu 'Open with' untuk file video && musik"; GroupDescription: "Asosiasi file:"
Name: "foldermenu"; Description: "Menu klik kanan folder: 'Putar dengan MediaPro'"; GroupDescription: "Tambahan:"

[Files]
Source: "dist\MediaPro\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
#ifdef DotNetBundled
; .NET Framework 4.8 offline ikut dibundel, hanya dipasang bila komputer belum punya .NET 4.x
Source: "redist\{#DotNetFile}"; DestDir: "{tmp}"; Flags: dontcopy
#endif

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\MediaPro.exe"
Name: "{group}\Contoh video demo"; Filename: "{app}\demo"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\MediaPro.exe"; Tasks: desktopicon

[Registry]
; Registrasi resmi supaya MediaPro muncul di Default Programs (Win7) / Default Apps (Win10/11)
Root: HKLM; Subkey: "Software\MediaPro"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\MediaPro\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "{#AppName}"
Root: HKLM; Subkey: "Software\MediaPro\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Pemutar video & musik untuk Windows 7 ke atas. Credit to Danny Lisandy"
Root: HKLM; Subkey: "Software\MediaPro\Capabilities"; ValueType: string; ValueName: "ApplicationIcon"; ValueData: "{app}\MediaPro.exe,0"
Root: HKLM; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "{#AppName}"; ValueData: "Software\MediaPro\Capabilities"; Flags: uninsdeletevalue
; ProgID umum (kompatibel versi lama & menu folder)
Root: HKA; Subkey: "Software\Classes\MediaPro.File"; ValueType: string; ValueName: ""; ValueData: "File media (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.File\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\MediaPro.exe,0"
Root: HKA; Subkey: "Software\Classes\MediaPro.File\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "{#AppName}"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
; Satu ProgID per jenis file, masing-masing dengan ikon berlabel format (MP4, MKV, MP3, ...)
Root: HKA; Subkey: "Software\Classes\MediaPro.avi"; ValueType: string; ValueName: ""; ValueData: "Video AVI (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.avi\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\avi.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.avi\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".avi"; ValueData: "MediaPro.avi"
Root: HKA; Subkey: "Software\Classes\.avi\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.avi"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".avi"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.mkv"; ValueType: string; ValueName: ""; ValueData: "Video MKV (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.mkv\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\mkv.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.mkv\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mkv"; ValueData: "MediaPro.mkv"
Root: HKA; Subkey: "Software\Classes\.mkv\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.mkv"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".mkv"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.mp4"; ValueType: string; ValueName: ""; ValueData: "Video MP4 (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.mp4\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\mp4.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.mp4\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mp4"; ValueData: "MediaPro.mp4"
Root: HKA; Subkey: "Software\Classes\.mp4\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.mp4"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".mp4"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.m4v"; ValueType: string; ValueName: ""; ValueData: "Video M4V (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.m4v\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\m4v.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.m4v\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m4v"; ValueData: "MediaPro.m4v"
Root: HKA; Subkey: "Software\Classes\.m4v\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.m4v"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".m4v"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.mov"; ValueType: string; ValueName: ""; ValueData: "Video MOV (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.mov\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\mov.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.mov\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mov"; ValueData: "MediaPro.mov"
Root: HKA; Subkey: "Software\Classes\.mov\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.mov"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".mov"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.wmv"; ValueType: string; ValueName: ""; ValueData: "Video WMV (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.wmv\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\wmv.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.wmv\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".wmv"; ValueData: "MediaPro.wmv"
Root: HKA; Subkey: "Software\Classes\.wmv\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.wmv"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".wmv"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.flv"; ValueType: string; ValueName: ""; ValueData: "Video FLV (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.flv\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\flv.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.flv\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".flv"; ValueData: "MediaPro.flv"
Root: HKA; Subkey: "Software\Classes\.flv\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.flv"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".flv"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.f4v"; ValueType: string; ValueName: ""; ValueData: "Video F4V (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.f4v\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\f4v.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.f4v\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".f4v"; ValueData: "MediaPro.f4v"
Root: HKA; Subkey: "Software\Classes\.f4v\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.f4v"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".f4v"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.webm"; ValueType: string; ValueName: ""; ValueData: "Video WEBM (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.webm\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\webm.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.webm\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".webm"; ValueData: "MediaPro.webm"
Root: HKA; Subkey: "Software\Classes\.webm\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.webm"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".webm"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.mpg"; ValueType: string; ValueName: ""; ValueData: "Video MPG (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.mpg\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\mpg.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.mpg\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mpg"; ValueData: "MediaPro.mpg"
Root: HKA; Subkey: "Software\Classes\.mpg\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.mpg"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".mpg"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.mpeg"; ValueType: string; ValueName: ""; ValueData: "Video MPEG (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.mpeg\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\mpeg.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.mpeg\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mpeg"; ValueData: "MediaPro.mpeg"
Root: HKA; Subkey: "Software\Classes\.mpeg\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.mpeg"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".mpeg"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.ts"; ValueType: string; ValueName: ""; ValueData: "Video TS (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.ts\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\ts.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.ts\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ts"; ValueData: "MediaPro.ts"
Root: HKA; Subkey: "Software\Classes\.ts\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.ts"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".ts"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.m2ts"; ValueType: string; ValueName: ""; ValueData: "Video M2TS (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.m2ts\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\m2ts.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.m2ts\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m2ts"; ValueData: "MediaPro.m2ts"
Root: HKA; Subkey: "Software\Classes\.m2ts\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.m2ts"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".m2ts"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.mts"; ValueType: string; ValueName: ""; ValueData: "Video MTS (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.mts\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\mts.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.mts\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mts"; ValueData: "MediaPro.mts"
Root: HKA; Subkey: "Software\Classes\.mts\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.mts"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".mts"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.vob"; ValueType: string; ValueName: ""; ValueData: "Video VOB (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.vob\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\vob.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.vob\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".vob"; ValueData: "MediaPro.vob"
Root: HKA; Subkey: "Software\Classes\.vob\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.vob"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".vob"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.3gp"; ValueType: string; ValueName: ""; ValueData: "Video 3GP (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.3gp\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\3gp.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.3gp\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".3gp"; ValueData: "MediaPro.3gp"
Root: HKA; Subkey: "Software\Classes\.3gp\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.3gp"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".3gp"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.ogv"; ValueType: string; ValueName: ""; ValueData: "Video OGV (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.ogv\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\ogv.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.ogv\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ogv"; ValueData: "MediaPro.ogv"
Root: HKA; Subkey: "Software\Classes\.ogv\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.ogv"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".ogv"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.rm"; ValueType: string; ValueName: ""; ValueData: "Video RM (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.rm\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\rm.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.rm\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".rm"; ValueData: "MediaPro.rm"
Root: HKA; Subkey: "Software\Classes\.rm\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.rm"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".rm"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.rmvb"; ValueType: string; ValueName: ""; ValueData: "Video RMVB (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.rmvb\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\rmvb.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.rmvb\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".rmvb"; ValueData: "MediaPro.rmvb"
Root: HKA; Subkey: "Software\Classes\.rmvb\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.rmvb"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".rmvb"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.asf"; ValueType: string; ValueName: ""; ValueData: "Video ASF (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.asf\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\asf.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.asf\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".asf"; ValueData: "MediaPro.asf"
Root: HKA; Subkey: "Software\Classes\.asf\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.asf"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".asf"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.divx"; ValueType: string; ValueName: ""; ValueData: "Video DIVX (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.divx\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\divx.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.divx\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".divx"; ValueData: "MediaPro.divx"
Root: HKA; Subkey: "Software\Classes\.divx\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.divx"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".divx"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.mp3"; ValueType: string; ValueName: ""; ValueData: "Audio MP3 (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.mp3\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\mp3.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.mp3\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mp3"; ValueData: "MediaPro.mp3"
Root: HKA; Subkey: "Software\Classes\.mp3\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.mp3"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".mp3"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.wav"; ValueType: string; ValueName: ""; ValueData: "Audio WAV (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.wav\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\wav.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.wav\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".wav"; ValueData: "MediaPro.wav"
Root: HKA; Subkey: "Software\Classes\.wav\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.wav"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".wav"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.flac"; ValueType: string; ValueName: ""; ValueData: "Audio FLAC (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.flac\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\flac.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.flac\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".flac"; ValueData: "MediaPro.flac"
Root: HKA; Subkey: "Software\Classes\.flac\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.flac"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".flac"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.aac"; ValueType: string; ValueName: ""; ValueData: "Audio AAC (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.aac\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\aac.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.aac\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".aac"; ValueData: "MediaPro.aac"
Root: HKA; Subkey: "Software\Classes\.aac\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.aac"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".aac"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.m4a"; ValueType: string; ValueName: ""; ValueData: "Audio M4A (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.m4a\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\m4a.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.m4a\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m4a"; ValueData: "MediaPro.m4a"
Root: HKA; Subkey: "Software\Classes\.m4a\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.m4a"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".m4a"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.ogg"; ValueType: string; ValueName: ""; ValueData: "Audio OGG (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.ogg\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\ogg.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.ogg\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ogg"; ValueData: "MediaPro.ogg"
Root: HKA; Subkey: "Software\Classes\.ogg\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.ogg"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".ogg"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.opus"; ValueType: string; ValueName: ""; ValueData: "Audio OPUS (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.opus\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\opus.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.opus\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".opus"; ValueData: "MediaPro.opus"
Root: HKA; Subkey: "Software\Classes\.opus\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.opus"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".opus"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.wma"; ValueType: string; ValueName: ""; ValueData: "Audio WMA (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.wma\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\wma.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.wma\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".wma"; ValueData: "MediaPro.wma"
Root: HKA; Subkey: "Software\Classes\.wma\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.wma"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".wma"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.ape"; ValueType: string; ValueName: ""; ValueData: "Audio APE (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.ape\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\ape.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.ape\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ape"; ValueData: "MediaPro.ape"
Root: HKA; Subkey: "Software\Classes\.ape\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.ape"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".ape"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.ac3"; ValueType: string; ValueName: ""; ValueData: "Audio AC3 (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.ac3\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\ac3.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.ac3\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ac3"; ValueData: "MediaPro.ac3"
Root: HKA; Subkey: "Software\Classes\.ac3\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.ac3"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".ac3"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.mka"; ValueType: string; ValueName: ""; ValueData: "Audio MKA (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.mka\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\mka.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.mka\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mka"; ValueData: "MediaPro.mka"
Root: HKA; Subkey: "Software\Classes\.mka\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.mka"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".mka"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.m3u"; ValueType: string; ValueName: ""; ValueData: "Playlist M3U (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.m3u\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\m3u.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.m3u\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m3u"; ValueData: "MediaPro.m3u"
Root: HKA; Subkey: "Software\Classes\.m3u\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.m3u"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".m3u"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.m3u8"; ValueType: string; ValueName: ""; ValueData: "Playlist M3U8 (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.m3u8\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\m3u8.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.m3u8\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m3u8"; ValueData: "MediaPro.m3u8"
Root: HKA; Subkey: "Software\Classes\.m3u8\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.m3u8"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".m3u8"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\MediaPro.pls"; ValueType: string; ValueName: ""; ValueData: "Playlist PLS (MediaPro)"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\MediaPro.pls\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\icons\pls.ico"
Root: HKA; Subkey: "Software\Classes\MediaPro.pls\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\MediaPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".pls"; ValueData: "MediaPro.pls"
Root: HKA; Subkey: "Software\Classes\.pls\OpenWithProgids"; ValueType: string; ValueName: "MediaPro.pls"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc setdefault
Root: HKA; Subkey: "Software\Classes\Applications\MediaPro.exe\SupportedTypes"; ValueType: string; ValueName: ".pls"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Directory\shell\MediaPro"; ValueType: string; ValueName: ""; ValueData: "Putar dengan MediaPro"; Flags: uninsdeletekey; Tasks: foldermenu
Root: HKA; Subkey: "Software\Classes\Directory\shell\MediaPro"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\MediaPro.exe,0"; Tasks: foldermenu
Root: HKA; Subkey: "Software\Classes\Directory\shell\MediaPro\command"; ValueType: string; ValueName: ""; ValueData: """{app}\MediaPro.exe"" ""%1"""; Tasks: foldermenu

[Run]
Filename: "{app}\MediaPro.exe"; Description: "Jalankan {#AppName}"; Flags: nowait postinstall skipifsilent

[Code]
var
  DotNetNeedsRestart: Boolean;

const
  ExtList = '.avi .mkv .mp4 .m4v .mov .wmv .flv .f4v .webm .mpg .mpeg .ts .m2ts .mts .vob .3gp .ogv .rm .rmvb .asf .divx .mp3 .wav .flac .aac .m4a .ogg .opus .wma .ape .ac3 .mka .m3u .m3u8 .pls';
  BackupKey = 'Software\MediaPro\BackupAssoc';

function IsWin7(): Boolean;
begin
  Result := GetWindowsVersion < $06020000;
end;

function IsOurs(v: String): Boolean;
begin
  Result := Pos('MediaPro.', v) = 1;
end;

function NextExt(var s: String): String;
var
  p: Integer;
begin
  s := Trim(s);
  p := Pos(' ', s);
  if p = 0 then begin Result := s; s := ''; end
  else begin Result := Copy(s, 1, p - 1); Delete(s, 1, p); end;
end;

{ Windows 7: langsung jadikan MediaPro default (simpan default lama untuk dikembalikan saat uninstall). }
procedure SetDefaultsWin7();
var
  s, e, old: String;
begin
  s := ExtList;
  while s <> '' do
  begin
    e := NextExt(s);
    if e = '' then Continue;
    if RegQueryStringValue(HKLM, 'Software\Classes\' + e, '', old) and not IsOurs(old) then
      RegWriteStringValue(HKLM, BackupKey, e, old);
    RegWriteStringValue(HKLM, 'Software\Classes\' + e, '', 'MediaPro' + e);
    if RegQueryStringValue(HKCU, 'Software\Classes\' + e, '', old) and (old <> 'MediaPro' + e) then
      RegWriteStringValue(HKCU, 'Software\Classes\' + e, '', 'MediaPro' + e);
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\' + e + '\UserChoice');
  end;
end;

procedure RestoreDefaults();
var
  s, e, cur, old: String;
begin
  s := ExtList;
  while s <> '' do
  begin
    e := NextExt(s);
    if e = '' then Continue;
    if RegQueryStringValue(HKLM, 'Software\Classes\' + e, '', cur) and IsOurs(cur) then
    begin
      if RegQueryStringValue(HKLM, BackupKey, e, old) then
        RegWriteStringValue(HKLM, 'Software\Classes\' + e, '', old)
      else
        RegDeleteValue(HKLM, 'Software\Classes\' + e, '');
    end;
    if RegQueryStringValue(HKCU, 'Software\Classes\' + e, '', cur) and IsOurs(cur) then
      RegDeleteValue(HKCU, 'Software\Classes\' + e, '');
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  rc: Integer;
begin
  if (CurStep = ssPostInstall) and WizardIsTaskSelected('setdefault') then
  begin
    if IsWin7() then
      SetDefaultsWin7()
    else if GetWindowsVersion >= $0A000000 then
      ShellExec('open', 'ms-settings:defaultapps?registeredAppMachine=MediaPro%20Player', '', '', SW_SHOW, ewNoWait, rc)
    else
      ShellExec('open', 'control.exe', '/name Microsoft.DefaultPrograms /page pageDefaultProgram', '', SW_SHOW, ewNoWait, rc);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then RestoreDefaults();
end;

function IsDotNet4Installed(): Boolean;
var
  v: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Install', v) and (v = 1);
end;

function InitializeSetup(): Boolean;
begin
  Result := True;
#ifndef DotNetBundled
  if not IsDotNet4Installed() then
  begin
    MsgBox('MediaPro Player butuh Microsoft .NET Framework 4.x (disarankan 4.8).' + #13#10 +
           'Silakan install .NET Framework 4.8 dari situs Microsoft, lalu jalankan setup ini lagi.', mbError, MB_OK);
    Result := False;
  end;
#endif
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  rc: Integer;
begin
  Result := '';
#ifdef DotNetBundled
  if not IsDotNet4Installed() then
  begin
    WizardForm.PreparingLabel.Caption := 'Memasang Microsoft .NET Framework 4.8 (beberapa menit, mohon tunggu)...';
    WizardForm.PreparingLabel.Visible := True;
    WizardForm.Refresh;
    ExtractTemporaryFile('{#DotNetFile}');
    if not Exec(ExpandConstant('{tmp}\{#DotNetFile}'), '/q /norestart', '', SW_SHOW, ewWaitUntilTerminated, rc) then
      Result := 'Installer .NET Framework 4.8 gagal dijalankan.'
    else if (rc = 3010) or (rc = 1641) then
    begin
      DotNetNeedsRestart := True;
    end
    else if rc <> 0 then
      Result := '.NET Framework 4.8 gagal terpasang (kode ' + IntToStr(rc) + ').' + #13#10 +
                'Di Windows 7 pastikan Service Pack 1 sudah terpasang dan sertifikat Windows terbaru (Windows Update), lalu ulangi.';
  end;
#endif
end;

function NeedRestart(): Boolean;
begin
  Result := DotNetNeedsRestart;
end;
