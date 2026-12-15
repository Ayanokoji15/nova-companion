#ifndef AppVersion
#define AppVersion "1.0.0-rc.3"
#endif
#ifdef VoiceEdition
#define Product "NOVA Voice"
#define Program "NovaVoice.exe"
#define Folder "Nova Voice"
#define FilesDir "voice"
#else
#define Product "NOVA Completo"
#define Program "NovaCompanion.exe"
#define Folder "Nova Companion"
#define FilesDir "windows"
#endif
[Setup]
#ifdef VoiceEdition
AppId={{79D0B8C3-FA66-4FCA-A291-57DBCA60DF62}
#else
AppId={{43D302A3-845F-4BE5-8E38-1EA43D09055A}
#endif
AppName={#Product}
AppVersion={#AppVersion}
AppPublisher=Nova Labs
DefaultDirName={localappdata}\Programs\{#Folder}
DefaultGroupName={#Product}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\out\installer\{#FilesDir}
OutputBaseFilename={#Product}-Setup-{#AppVersion}-x64
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#Program}
SetupIconFile=Assets\Nova.ico
CloseApplications=yes
RestartApplications=no
[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
[Tasks]
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"; Flags: unchecked
[Files]
Source: "..\out\{#FilesDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\{#Product}"; Filename: "{app}\{#Program}"
Name: "{autodesktop}\{#Product}"; Filename: "{app}\{#Program}"; Tasks: desktopicon
[Run]
Filename: "{app}\{#Program}"; Description: "Abrir {#Product}"; Flags: nowait postinstall skipifsilent
