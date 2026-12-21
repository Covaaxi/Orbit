; Orbit - Inno Setup script (for a real .exe installer, like RoALT ships).
; Build it with Inno Setup 6+ :   ISCC.exe installer\Orbit.iss
; It expects a prebuilt Orbit.exe in the project root (run Build.bat first).
; Output: installer\Output\Orbit-Setup.exe  (per-user, no admin needed).

#define AppName "Orbit"
#define AppVersion "1.4.7"
#define AppExe "Orbit.exe"

[Setup]
AppId={{8EF58639-1BCE-4FF9-AABA-9F786A125D53}}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Orbit
DefaultDirName={localappdata}\Programs\Orbit
DefaultGroupName=Orbit
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=Output
OutputBaseFilename=Orbit-Setup
SetupIconFile=..\app.ico
UninstallDisplayIcon={app}\app.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
Source: "..\Orbit.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\app.ico";           DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md";         DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
Source: "..\LICENSE";           DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{group}\Orbit"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\app.ico"
Name: "{userdesktop}\Orbit"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\app.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Start Orbit"; Flags: nowait postinstall skipifsilent
