#define AppName "Ngo Khong - Con tro huyen thoai"
#define AppVersion "1.0.1"
#define AppExe "SunWukongCursor.exe"

[Setup]
AppId={{6BC0C66B-73D2-495D-A7F6-35E873198C7A}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Sun Wukong Cursor
DefaultDirName={localappdata}\Programs\NgoKhong
DefaultGroupName={#AppName}
OutputDir=installer
OutputBaseFilename=NgoKhongCursor-Setup-x64
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2
SolidCompression=yes

[Files]
Source: "publish\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\Ngo Khong"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Tao bieu tuong tren Desktop"; GroupDescription: "Tuy chon:"

[Run]
Filename: "{app}\{#AppExe}"; Description: "Mo Ngo Khong"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{localappdata}\SunWukongCursor\wukong-point.cur"
Type: files; Name: "{localappdata}\SunWukongCursor\wukong-fly.cur"

