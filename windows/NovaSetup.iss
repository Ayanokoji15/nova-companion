#ifndef AppVersion
#define AppVersion "1.0.0-rc.2"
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
[Types]
Name: "completa"; Description: "Completa (com pacote de voz offline)"
Name: "compacta"; Description: "Somente a Nova (sem voz offline)"
Name: "custom"; Description: "Personalizada"; Flags: iscustom
[Components]
Name: "nucleo"; Description: "Nova Companion (editor Nova Code, avatar 3D, visão e automações)"; Types: completa compacta custom; Flags: fixed
#ifdef WITH_VOICE
Name: "voz"; Description: "Pacote de voz offline em português (Piper + Vosk, funciona sem internet)"; Types: completa custom
#endif
#ifdef WITH_OFFLINE
Name: "offline"; Description: "Pacote Offline (Ollama portátil + modelo local, vários GB)"; Types: completa custom
#endif
[Tasks]
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"; Flags: unchecked
[Files]
Source: "..\out\windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "voice-pack,voice-pack\*,offline,offline\*"
#ifdef WITH_VOICE
Source: "..\out\windows\voice-pack\*"; DestDir: "{app}\voice-pack"; Components: voz; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
#ifdef WITH_OFFLINE
Source: "..\out\windows\offline\*"; DestDir: "{app}\offline"; Components: offline; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
[Icons]
Name: "{autoprograms}\Nova Companion"; Filename: "{app}\NovaCompanion.exe"
Name: "{autodesktop}\Nova Companion"; Filename: "{app}\NovaCompanion.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\NovaCompanion.exe"; Description: "Abrir Nova Companion"; Flags: nowait postinstall skipifsilent
