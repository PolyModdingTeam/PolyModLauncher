#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

#ifndef ReleaseZipUrl
  #define ReleaseZipUrl "https://github.com/PolyModdingTeam/PolyModLauncher/releases/latest/download/PolyModLauncher-win-x64.zip"
#endif

#define AppName "PolyMod Launcher"
#define AppExeName "PolyModLauncher.Desktop.exe"
#define ReleaseZipName "PolyModLauncher-win-x64.zip"

[Setup]
AppId={{31316408-5B3D-4069-9DB4-1071843BC5AB}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=PolyModding Team
AppPublisherURL=https://polymod.dev
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExeName}
SetupIconFile=..\Shared\Assets\icon.ico
OutputDir=..\Releases
OutputBaseFilename=PolyModLauncher-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Classes\.polymod"; Flags: dontcreatekey uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\PolyModLauncher.polymod"; Flags: dontcreatekey uninsdeletekey

[Run]
Filename: "{win}\explorer.exe"; Parameters: """{app}\{#AppExeName}"""; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
var
  DownloadPage: TDownloadWizardPage;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage(SetupMessage(msgWizardPreparing), SetupMessage(msgPreparingDesc), nil);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID <> wpReady then
    Exit;

  DownloadPage.Clear;
  DownloadPage.Add('{#ReleaseZipUrl}', '{#ReleaseZipName}', '');
  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
    except
      if not DownloadPage.AbortedByUser then
        SuppressibleMsgBox(AddPeriod(GetExceptionMessage), mbCriticalError, MB_OK, IDOK);
      Result := False;
    end;
  finally
    DownloadPage.Hide;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ZipPath: String;
  AppFolder: String;
  ExitCode: Integer;
begin
  if CurStep <> ssInstall then
    Exit;

  ZipPath := ExpandConstant('{tmp}\{#ReleaseZipName}');
  AppFolder := ExpandConstant('{app}');
  ForceDirectories(AppFolder);

  if not Exec(ExpandConstant('{sys}\tar.exe'), '-xf "' + ZipPath + '" -C "' + AppFolder + '"', '', SW_HIDE, ewWaitUntilTerminated, ExitCode) or (ExitCode <> 0) then
    RaiseException('Could not unpack ' + ZipPath + ' (tar exit code ' + IntToStr(ExitCode) + ').');
end;
