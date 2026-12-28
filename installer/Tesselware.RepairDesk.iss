#define AppName "Tesselware Repair Desk"
#define AppPublisher "Tesselware Labs"
#define AppExeName "Tesselware.RepairDesk.exe"
#ifndef AppVersion
  #define AppVersion "0.3.0"
#endif

[Setup]
AppId={{B1E5BB37-4E10-4F91-9E9A-87E1DAE6D7CF}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\Tesselware\Repair Desk
DefaultGroupName={#AppName}
OutputDir=..\release\installer
OutputBaseFilename=Tesselware-RepairDesk-{#AppVersion}-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExeName}

[Files]
Source: "..\release\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent


