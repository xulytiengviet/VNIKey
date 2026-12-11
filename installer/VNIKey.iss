#define AppVersion "3.1.0-preview.1"
[Setup]
AppId={{64BBF701-EE0B-4B86-B78A-6A5C54B05F9D}
AppName=VNIKey
AppVersion={#AppVersion}
AppPublisher=Long Ngo
AppPublisherURL=https://github.com/xulytiengviet/VNIKey
DefaultDirName={localappdata}\Programs\VNIKey
DefaultGroupName=VNIKey
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
OutputDir=..\dist\setup
OutputBaseFilename=VNIKey-3.1.0-preview.1-Setup-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\VNIKey.exe
SetupIconFile=..\app\Generated\VNIKey.ico
AppMutex=Local\VNIKey.SingleInstance
CloseApplications=yes
RestartApplications=no
[Files]
Source: "..\dist\VNIKey-x64.exe"; DestDir: "{app}"; DestName: "VNIKey.exe"; Flags: ignoreversion
Source: "..\assistant\local_worker.py"; DestDir: "{app}\assistant"; Flags: ignoreversion
Source: "..\assistant\README.md"; DestDir: "{app}\assistant"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\\browser\\visub\\*"; DestDir: "{app}\\browser\\visub"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "tests\\*"
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
[Icons]
Name: "{group}\VNIKey"; Filename: "{app}\VNIKey.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\VNIKey"; Filename: "{app}\VNIKey.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\VNIKey.exe"; Description: "Start VNIKey"; Flags: nowait postinstall skipifsilent
