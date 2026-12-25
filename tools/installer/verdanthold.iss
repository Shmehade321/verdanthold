; Installer for one Windows account, without administrator rights. tools\release.ps1 compiles it twice:
; the full one, and with /DSMALL one without the art file, for players who already have the same art.
#ifndef Version
  #error Pass /DVersion=1.2.3
#endif
#ifndef Art
  #error Pass /DArt=SHA-256 of Art.pck
#endif
#define Root "..\.."
[Setup]
AppId={{6F1C7B52-2C0E-4B0B-9C57-5B0A3E7D41A8}
AppName=Verdanthold
AppVersion={#Version}
AppVerName=Verdanthold {#Version}
AppPublisher=Shmehade321
AppPublisherURL=https://github.com/Shmehade321/verdanthold
AppSupportURL=https://github.com/Shmehade321/verdanthold/issues
AppUpdatesURL=https://github.com/Shmehade321/verdanthold/releases
VersionInfoVersion={#Version}
VersionInfoCompany=Shmehade321
VersionInfoDescription=Verdanthold installer
VersionInfoCopyright=Copyright (C) 2026 Shmehade321
DefaultDirName={localappdata}\Programs\Verdanthold
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
DisableProgramGroupPage=yes
DisableDirPage=auto
LicenseFile={#Root}\LICENSE
SetupIconFile=verdanthold.ico
UninstallDisplayIcon={app}\verdanthold.ico
UninstallDisplayName=Verdanthold
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
LZMAUseSeparateProcess=yes
LZMANumBlockThreads=4
CloseApplications=no
OutputDir={#Root}\build\release
#ifdef SMALL
OutputBaseFilename=Verdanthold-Update-{#Version}
#else
OutputBaseFilename=Verdanthold-Setup-{#Version}
#endif

[Messages]
WelcomeLabel2=This installs [name/ver] for your Windows account. It does not need administrator rights.%n%nWorlds you have already made are kept.

[Tasks]
Name: desktopicon; Description: "Put a shortcut on the desktop"

[InstallDelete]
; old program files that a newer version no longer has
Type: filesandordirs; Name: "{app}\data_Verdanthold_windows_x86_64"

[Files]
#ifdef SMALL
Source: "{#Root}\build\game\*"; Excludes: "Art.pck"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
#else
Source: "{#Root}\build\game\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
#endif
Source: "verdanthold.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Verdanthold"; Filename: "{app}\Verdanthold.exe"; IconFilename: "{app}\verdanthold.ico"; WorkingDir: "{app}"
Name: "{userdesktop}\Verdanthold"; Filename: "{app}\Verdanthold.exe"; IconFilename: "{app}\verdanthold.ico"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\Verdanthold.exe"; Description: "Play Verdanthold"; Flags: nowait postinstall skipifsilent
Filename: "{app}\Verdanthold.exe"; Flags: nowait; Check: FromGame

[Code]
function FromGame: Boolean;
begin
  Result := ExpandConstant('{param:FROMGAME|0}') = '1';
end;

{ The game holds this mutex while it runs. An update started by the game waits for it to close. }
function GameClosed(Quiet: Boolean): Boolean;
var I: Integer;
begin
  Result := True;
  for I := 1 to 120 do begin
    if not CheckForMutexes('VerdantholdRunning') then Exit;
    if not Quiet then
      if MsgBox('Verdanthold is running. Save your world, close the game, and choose OK.', mbInformation, MB_OKCANCEL) = IDCANCEL then break;
    Sleep(500);
  end;
  Result := False;
end;

function InitializeSetup: Boolean;
begin
  Result := GameClosed(WizardSilent);
end;

#ifdef SMALL
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if not FileExists(ExpandConstant('{app}\Art.pck')) or (CompareText(GetSHA256OfFile(ExpandConstant('{app}\Art.pck')), '{#Art}') <> 0) then
    Result := 'This is the small update for an installed copy, and no matching copy was found here. Please download Verdanthold-Setup instead.';
end;
#endif

function InitializeUninstall: Boolean;
begin
  Result := GameClosed(UninstallSilent);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if (Step = usPostUninstall) and not UninstallSilent then
    MsgBox('Verdanthold was removed. Your worlds and settings are still here, in case you come back:' + #13#10 + ExpandConstant('{userappdata}\Verdanthold'), mbInformation, MB_OK);
end;
