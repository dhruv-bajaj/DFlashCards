[Setup]
AppId={{A23CFD81-C6DB-4B86-B943-FCBDC107C372}
AppName=DFlashCards
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}.0
AppPublisher=dhruv-bajaj
AppPublisherURL=https://github.com/dhruv-bajaj/DFlashCards
AppUpdatesURL=https://github.com/dhruv-bajaj/DFlashCards/releases/latest
AppSupportURL=https://github.com/dhruv-bajaj/DFlashCards/issues
DefaultDirName={localappdata}\Programs\DFlashCards
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
DisableProgramGroupPage=yes
DisableWelcomePage=no
SetupIconFile=DFlashCards.ico
UninstallDisplayIcon={app}\DFlashCards.exe
OutputBaseFilename=DFlashCards-Setup
OutputDir=releases
WizardStyle=modern
Compression=lzma2/fast
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
[Files]
Source: "{#Payload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{userprograms}\DFlashCards"; Filename: "{app}\DFlashCards.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\DFlashCards"; Filename: "{app}\DFlashCards.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\DFlashCards.exe"; Description: "Launch DFlashCards"; Flags: postinstall nowait skipifsilent
