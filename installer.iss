#define MyAppName "Epson L3210 Print Monitor"
#define MyAppVersion "1.1.0"
#define MyAppExeName "EpsonPrintMonitor.exe"

[Setup]
AppId={{B83C9E44-5A16-4B55-9F35-7B3210E0A321}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=AMDADUL COMPUTER
DefaultDirName={autopf}\Epson L3210 Print Monitor
DefaultGroupName={#MyAppName}
OutputDir=installer-output
OutputBaseFilename=Epson-L3210-Print-Monitor-Setup-x64
ArchitecturesInstallIn64BitMode=x64
ArchitecturesAllowed=x64
PrivilegesRequired=admin
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "bin\Release\net48\EpsonPrintMonitor.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "EpsonL3210PrintMonitor"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch Epson L3210 Print Monitor"; Flags: postinstall nowait skipifsilent

[Code]
function IsDotNet48Installed: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
  if not Result and IsWin64 then
    Result := RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
end;

function InitializeSetup(): Boolean;
begin
  Result := IsDotNet48Installed;
  if not Result then
    MsgBox('.NET Framework 4.8 is required. Install it, then run this setup again.', mbError, MB_OK);
end;
