; R2 for Windows 11. Build with installer\build.ps1.
[Setup]
AppId={{6C1F3E0B-7A6D-4E53-9D2B-52D2A1C0B7E4}
AppName=R2-D2
AppVersion={#Version}
AppPublisher=ToXY0392
AppPublisherURL=https://github.com/ToXY0392/R2-D2
; Per user: no administrator rights.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\R2
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=out
OutputBaseFilename=R2-Setup
Compression=lzma2
SolidCompression=yes
CloseApplications=yes

[Languages]
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"
Name: "startup"; Description: "{cm:AutoStartProgram,R2-D2}"; Flags: unchecked

[Files]
Source: "out\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "..\LICENSE"; DestDir: "{app}"
Source: "THIRD-PARTY.txt"; DestDir: "{app}"

[Icons]
Name: "{autoprograms}\R2-D2"; Filename: "{app}\R2.exe"
Name: "{autodesktop}\R2-D2"; Filename: "{app}\R2.exe"; Tasks: desktopicon
Name: "{userstartup}\R2-D2"; Filename: "{app}\R2.exe"; Tasks: startup

[Run]
Filename: "{app}\R2.exe"; Description: "{cm:LaunchProgram,R2-D2}"; Flags: nowait postinstall skipifsilent
; The models, the settings and the journal stay on uninstall: they are the user's.
