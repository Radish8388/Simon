[Setup]
AppName=Simon
AppVersion=1.1.0
DefaultDirName={autopf}\Radish\Simon
DefaultGroupName=Radish
SetupIconFile=Simon.ico
UninstallDisplayIcon={app}\Simon.exe
LicenseFile=LICENSE.txt
OutputBaseFilename=SimonSetup
ArchitecturesInstallIn64BitMode=x64compatible
ArchitecturesAllowed=x64compatible
AppPublisher=Radish
AppPublisherURL=https://radish-vert.vercel.app
AppId={{fd42bbf4-1dbb-4e96-836c-340188b3f8ee}

[Files]
Source: "bin\Release\net10.0-windows\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\Simon"; Filename: "{app}\Simon.exe"
Name: "{commondesktop}\Simon"; Filename: "{app}\Simon.exe"; Tasks: desktopicon

[Tasks]
Name: desktopicon; Description: "Create a &desktop shortcut"; GroupDescription: "Additional icons:"

[Run]
Filename: "{app}\Simon.exe"; Description: "Launch Simon"; Flags: nowait postinstall skipifsilent
