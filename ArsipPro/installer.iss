; ArsipPro v1.2.0 - installer Inno Setup 6
; Credit to Danny Lisandy
#define MyAppName "ArsipPro"
#define MyAppVersion "1.2.0"
#define MyAppPublisher "Danny Lisandy"
#define MyAppExe "ArsipPro.exe"

[Setup]
AppId={{6B1E9C52-3F0A-4D7E-9A41-5A7C1E0B2D91}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppCopyright=Credit to Danny Lisandy
VersionInfoVersion={#MyAppVersion}.0
VersionInfoDescription={#MyAppName} Setup - Credit to Danny Lisandy
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=installer-output
OutputBaseFilename=ArsipPro-Setup-v{#MyAppVersion}
SetupIconFile=app.ico
UninstallDisplayIcon={app}\{#MyAppExe}
UninstallDisplayName={#MyAppName} v{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
MinVersion=6.1sp1
PrivilegesRequired=admin
#if Ver >= EncodeVer(6,3,0)
ArchitecturesInstallIn64BitMode=x64compatible
#else
ArchitecturesInstallIn64BitMode=x64
#endif
ChangesAssociations=yes
CloseApplications=yes
WizardStyle=modern

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Buat ikon di Desktop"; GroupDescription: "Tambahan:"
Name: "contextmenu"; Description: "Pasang menu klik kanan Explorer (Ekstrak di sini, Tambah ke arsip, ...)"; GroupDescription: "Tambahan:"
Name: "setdefault"; Description: "Jadikan ArsipPro default untuk ZIP, RAR, 7Z dan arsip lain"; GroupDescription: "Asosiasi file:"

[Files]
Source: "dist\ArsipPro\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
#if FileExists("redist\ndp48-x86-x64-allos-enu.exe")
Source: "redist\ndp48-x86-x64-allos-enu.exe"; DestDir: "{tmp}"; Flags: dontcopy
#endif

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{group}\README {#MyAppName}"; Filename: "{app}\README.txt"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[Registry]
Root: HKLM; Subkey: "Software\Classes\ArsipPro.ZIP"; ValueType: string; ValueName: ""; ValueData: "Arsip ZIP (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.ZIP\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.ZIP\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.zip\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.ZIP"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".zip"; ValueData: "ArsipPro.ZIP"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.zip\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.RAR"; ValueType: string; ValueName: ""; ValueData: "Arsip RAR (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.RAR\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.RAR\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.rar\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.RAR"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".rar"; ValueData: "ArsipPro.RAR"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.rar\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.7Z"; ValueType: string; ValueName: ""; ValueData: "Arsip 7Z (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.7Z\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.7Z\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.7z\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.7Z"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".7z"; ValueData: "ArsipPro.7Z"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.7z\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TAR"; ValueType: string; ValueName: ""; ValueData: "Arsip TAR (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TAR\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TAR\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.tar\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.TAR"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".tar"; ValueData: "ArsipPro.TAR"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tar\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.GZ"; ValueType: string; ValueName: ""; ValueData: "Arsip GZ (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.GZ\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.GZ\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.gz\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.GZ"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".gz"; ValueData: "ArsipPro.GZ"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.gz\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TGZ"; ValueType: string; ValueName: ""; ValueData: "Arsip TGZ (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TGZ\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TGZ\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.tgz\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.TGZ"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".tgz"; ValueData: "ArsipPro.TGZ"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tgz\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.BZ2"; ValueType: string; ValueName: ""; ValueData: "Arsip BZ2 (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.BZ2\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.BZ2\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.bz2\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.BZ2"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".bz2"; ValueData: "ArsipPro.BZ2"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.bz2\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TBZ2"; ValueType: string; ValueName: ""; ValueData: "Arsip TBZ2 (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TBZ2\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TBZ2\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.tbz2\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.TBZ2"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".tbz2"; ValueData: "ArsipPro.TBZ2"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tbz2\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tbz2\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tbz2\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tbz2\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tbz2\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tbz2\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tbz2\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tbz2\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.tbz2\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.XZ"; ValueType: string; ValueName: ""; ValueData: "Arsip XZ (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.XZ\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.XZ\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.xz\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.XZ"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".xz"; ValueData: "ArsipPro.XZ"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.xz\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TXZ"; ValueType: string; ValueName: ""; ValueData: "Arsip TXZ (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TXZ\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.TXZ\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.txz\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.TXZ"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".txz"; ValueData: "ArsipPro.TXZ"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.txz\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.txz\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.txz\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.txz\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.txz\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.txz\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.txz\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.txz\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.txz\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.ISO"; ValueType: string; ValueName: ""; ValueData: "Arsip ISO (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.ISO\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.ISO\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.iso\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.ISO"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".iso"; ValueData: "ArsipPro.ISO"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.iso\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.CAB"; ValueType: string; ValueName: ""; ValueData: "Arsip CAB (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.CAB\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.CAB\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.cab\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.CAB"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".cab"; ValueData: "ArsipPro.CAB"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.cab\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.ARJ"; ValueType: string; ValueName: ""; ValueData: "Arsip ARJ (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.ARJ\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.ARJ\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.arj\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.ARJ"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".arj"; ValueData: "ArsipPro.ARJ"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.arj\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.arj\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.arj\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.arj\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.arj\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.arj\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.arj\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.arj\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.arj\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.LZH"; ValueType: string; ValueName: ""; ValueData: "Arsip LZH (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.LZH\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.LZH\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.lzh\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.LZH"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".lzh"; ValueData: "ArsipPro.LZH"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lzh\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lzh\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lzh\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lzh\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lzh\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lzh\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lzh\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lzh\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lzh\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.LHA"; ValueType: string; ValueName: ""; ValueData: "Arsip LHA (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.LHA\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.LHA\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.lha\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.LHA"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".lha"; ValueData: "ArsipPro.LHA"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lha\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lha\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lha\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lha\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lha\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lha\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lha\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lha\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.lha\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.Z"; ValueType: string; ValueName: ""; ValueData: "Arsip Z (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.Z\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.Z\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.z\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.Z"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".z"; ValueData: "ArsipPro.Z"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.z\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.z\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.z\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.z\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.z\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.z\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.z\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.z\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.z\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.WIM"; ValueType: string; ValueName: ""; ValueData: "Arsip WIM (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.WIM\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.WIM\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.wim\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.WIM"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".wim"; ValueData: "ArsipPro.WIM"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.wim\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.wim\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.wim\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.wim\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.wim\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.wim\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.wim\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.wim\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.wim\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\ArsipPro.001"; ValueType: string; ValueName: ""; ValueData: "Arsip 001 (ArsipPro)"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Classes\ArsipPro.001\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"",0"
Root: HKLM; Subkey: "Software\Classes\ArsipPro.001\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""
Root: HKLM; Subkey: "Software\Classes\.001\OpenWithProgids"; ValueType: none; ValueName: "ArsipPro.001"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities\FileAssociations"; ValueType: string; ValueName: ".001"; ValueData: "ArsipPro.001"
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\ArsipPro.XHere"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak di sini"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\ArsipPro.XHere"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\ArsipPro.XHere\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xhere ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke folder sendiri"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\ArsipPro.XFolder"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\ArsipPro.XFolder\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xfolder ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Ekstrak ke..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\ArsipPro.XAsk"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\.001\shell\ArsipPro.XAsk\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /xask ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\*\shell\ArsipPro.Add"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Tambah ke arsip..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\*\shell\ArsipPro.Add"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\*\shell\ArsipPro.Add\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /add ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\Directory\shell\ArsipPro.Add"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Tambah ke arsip..."; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\Directory\shell\ArsipPro.Add"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\Directory\shell\ArsipPro.Add\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /add ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\Directory\shell\ArsipPro.Zip"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ArsipPro: Kompres jadi ZIP"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\Directory\shell\ArsipPro.Zip"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\ArsipPro.exe"",0"; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\Directory\shell\ArsipPro.Zip\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" /zip ""%1"""; Tasks: contextmenu
Root: HKLM; Subkey: "Software\Classes\Applications\ArsipPro.exe\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ArsipPro.exe"" ""%1"""; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\ArsipPro"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "ArsipPro"
Root: HKLM; Subkey: "Software\ArsipPro\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "ArsipPro - kompres & ekstrak ZIP, RAR, 7Z"
Root: HKLM; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "ArsipPro"; ValueData: "Software\ArsipPro\Capabilities"; Flags: uninsdeletevalue

[Run]
Filename: "ms-settings:defaultapps?registeredAppMachine=ArsipPro"; Flags: shellexec nowait postinstall skipifsilent; Description: "Buka Pengaturan Windows untuk memilih ArsipPro sebagai default"; Tasks: setdefault; Check: IsWin10OrLater
Filename: "control.exe"; Parameters: "/name Microsoft.DefaultPrograms /page pageDefaultProgram"; Flags: nowait postinstall skipifsilent; Description: "Buka Default Programs untuk memilih ArsipPro"; Tasks: setdefault; Check: IsWin8Only
Filename: "{app}\{#MyAppExe}"; Description: "Jalankan {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\7zip"

[Code]
var
  NeedsRestartFlag: Boolean;

function IsWin7: Boolean;
var V: TWindowsVersion;
begin
  GetWindowsVersionEx(V);
  Result := (V.Major = 6) and (V.Minor = 1);
end;

function IsWin10OrLater: Boolean;
var V: TWindowsVersion;
begin
  GetWindowsVersionEx(V);
  Result := V.Major >= 10;
end;

function IsWin8Only: Boolean;
var V: TWindowsVersion;
begin
  GetWindowsVersionEx(V);
  Result := (V.Major = 6) and (V.Minor >= 2);
end;

function DotNetInstalled: Boolean;
var Inst: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Install', Inst) and (Inst = 1);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var ResultCode: Integer;
begin
  Result := '';
  if DotNetInstalled then exit;
#if FileExists("redist\ndp48-x86-x64-allos-enu.exe")
  WizardForm.PreparingLabel.Caption := 'Memasang .NET Framework 4.8 (bisa beberapa menit)...';
  ExtractTemporaryFile('ndp48-x86-x64-allos-enu.exe');
  if not Exec(ExpandConstant('{tmp}\ndp48-x86-x64-allos-enu.exe'), '/q /norestart', '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
    Result := 'Gagal menjalankan installer .NET Framework 4.8.'
  else if (ResultCode = 3010) or (ResultCode = 1641) then
  begin
    NeedsRestart := True;
    NeedsRestartFlag := True;
  end
  else if ResultCode <> 0 then
    Result := 'Pemasangan .NET Framework 4.8 gagal (kode ' + IntToStr(ResultCode) + '). Pastikan Windows 7 SP1 dan update sertifikat sudah terpasang.';
#else
  Result := 'ArsipPro butuh .NET Framework 4.8. Unduh dari https://go.microsoft.com/fwlink/?linkid=2088631 lalu jalankan Setup ini lagi.';
#endif
end;

function GetExts: TArrayOfString;
begin
  SetArrayLength(Result, 18);
  Result[0] := '.zip';
  Result[1] := '.rar';
  Result[2] := '.7z';
  Result[3] := '.tar';
  Result[4] := '.gz';
  Result[5] := '.tgz';
  Result[6] := '.bz2';
  Result[7] := '.tbz2';
  Result[8] := '.xz';
  Result[9] := '.txz';
  Result[10] := '.iso';
  Result[11] := '.cab';
  Result[12] := '.arj';
  Result[13] := '.lzh';
  Result[14] := '.lha';
  Result[15] := '.z';
  Result[16] := '.wim';
  Result[17] := '.001';
end;

procedure SetDefaultsWin7;
var
  Exts: TArrayOfString;
  I: Integer;
  Old, Pid: String;
begin
  Exts := GetExts;
  for I := 0 to GetArrayLength(Exts) - 1 do
  begin
    Pid := 'ArsipPro.' + Uppercase(Copy(Exts[I], 2, 10));
    if RegQueryStringValue(HKLM, 'Software\Classes\' + Exts[I], '', Old) then
      if (Old <> '') and (Pos('ArsipPro.', Old) <> 1) then
        RegWriteStringValue(HKLM, 'Software\ArsipPro\PreviousDefaults', Exts[I], Old);
    RegWriteStringValue(HKLM, 'Software\Classes\' + Exts[I], '', Pid);
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\' + Exts[I] + '\UserChoice');
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and WizardIsTaskSelected('setdefault') and IsWin7 then
    SetDefaultsWin7;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Exts: TArrayOfString;
  I: Integer;
  Old, Cur: String;
begin
  if CurUninstallStep <> usUninstall then exit;
  Exts := GetExts;
  for I := 0 to GetArrayLength(Exts) - 1 do
  begin
    if RegQueryStringValue(HKLM, 'Software\Classes\' + Exts[I], '', Cur) and (Pos('ArsipPro.', Cur) = 1) then
    begin
      if RegQueryStringValue(HKLM, 'Software\ArsipPro\PreviousDefaults', Exts[I], Old) then
        RegWriteStringValue(HKLM, 'Software\Classes\' + Exts[I], '', Old)
      else
        RegDeleteValue(HKLM, 'Software\Classes\' + Exts[I], '');
    end;
    { bersihkan pengaturan per-pengguna yang dibuat dari dalam aplikasi }
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\ArsipPro.' + Uppercase(Copy(Exts[I], 2, 10)));
    RegDeleteValue(HKCU, 'Software\Classes\' + Exts[I] + '\OpenWithProgids', 'ArsipPro.' + Uppercase(Copy(Exts[I], 2, 10)));
    if RegQueryStringValue(HKCU, 'Software\Classes\' + Exts[I], '', Cur) and (Pos('ArsipPro.', Cur) = 1) then
    begin
      if RegQueryStringValue(HKCU, 'Software\ArsipPro\PreviousDefaults', Exts[I], Old) then
        RegWriteStringValue(HKCU, 'Software\Classes\' + Exts[I], '', Old)
      else
        RegDeleteValue(HKCU, 'Software\Classes\' + Exts[I], '');
    end;
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\SystemFileAssociations\' + Exts[I] + '\shell\ArsipPro.XHere');
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\SystemFileAssociations\' + Exts[I] + '\shell\ArsipPro.XFolder');
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\SystemFileAssociations\' + Exts[I] + '\shell\ArsipPro.XAsk');
  end;
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\*\shell\ArsipPro.Add');
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\Directory\shell\ArsipPro.Add');
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\Directory\shell\ArsipPro.Zip');
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\Applications\ArsipPro.exe');
  RegDeleteValue(HKCU, 'Software\RegisteredApplications', 'ArsipPro');
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\ArsipPro');
end;
