#ifndef AppVersion
#define AppVersion "1.0.0-rc.1"
#endif
[Setup]
AppId={{43D302A3-845F-4BE5-8E38-1EA43D09055A}
AppName=Nova Companion
AppVersion={#AppVersion}
AppPublisher=Nova Labs
DefaultDirName={localappdata}\Programs\Nova Companion
DefaultGroupName=Nova Companion
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\out\installer
OutputBaseFilename=Nova-Companion-Setup-{#AppVersion}-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\NovaCompanion.exe
SetupIconFile=Assets\Nova.ico
CloseApplications=yes
RestartApplications=no
[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
[Tasks]
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"; Flags: unchecked
[Files]
Source: "..\out\windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\Nova Companion"; Filename: "{app}\NovaCompanion.exe"
Name: "{autodesktop}\Nova Companion"; Filename: "{app}\NovaCompanion.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\NovaCompanion.exe"; Description: "Abrir Nova Companion"; Flags: nowait postinstall skipifsilent
