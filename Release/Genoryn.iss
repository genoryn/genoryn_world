#ifndef Version
#define Version "0.4.12"
#endif
[Setup]
AppId={{7D92DB6A-40EF-44E2-8A7F-C6251032C2EB}
AppName=Genoryn World
AppVersion={#Version}
AppPublisher=Genoryn
AppPublisherURL=https://genoryn.io/
AppUpdatesURL=https://github.com/genoryn/genoryn_world/releases
DefaultDirName={localappdata}\Programs\Genoryn World
DefaultGroupName=Genoryn World
OutputDir=..\work\dist
OutputBaseFilename=GenorynWorld-{#Version}-Setup
PrivilegesRequired=lowest
DisableWelcomePage=no
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
UsePreviousAppDir=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\work\wizard\app.ico
WizardStyle=modern dark
WizardImageFile=..\work\wizard\side.bmp
WizardSmallImageFile=..\work\wizard\symbol.bmp
WizardImageStretch=yes
WizardImageBackColor=$050505
UninstallDisplayIcon={app}\{#Version}\Genoryn World.exe
Compression=lzma2/fast
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
[Messages]
WelcomeLabel1=Welcome aboard
WelcomeLabel2=Genoryn World    /    Meridian {#Version}%n%nExplore a living network from a double-deck train. Walk to the front windows or take a seat in the assembly hall.%n%nThe launcher checks for signed updates each time you play. You never need a wallet password.%n%nChoose Next to install for your Windows account.
FinishedHeadingLabel=Ready to board
FinishedLabel=Open Genoryn World and register a game profile. Press Space on the train to view your route and controls.
[Files]
Source: "..\work\bundle\*"; DestDir: "{app}\{#Version}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\work\wizard\app.ico"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{group}\Genoryn World"; Filename: "{app}\{#Version}\Genoryn World.exe"; IconFilename: "{app}\app.ico"
Name: "{autodesktop}\Genoryn World"; Filename: "{app}\{#Version}\Genoryn World.exe"; IconFilename: "{app}\app.ico"
[Run]
Filename: "{app}\{#Version}\Genoryn World.exe"; Description: "Launch Genoryn World"; Flags: nowait postinstall skipifsilent
Filename: "{app}\{#Version}\Genoryn World.exe"; Flags: nowait skipifnotsilent; Check: IsUpdate
[Code]
function IsUpdate: Boolean;
var i: Integer;
begin
  Result := False;
  for i := 1 to ParamCount do
    if CompareText(ParamStr(i), '/UPDATE') = 0 then Result := True;
end;
