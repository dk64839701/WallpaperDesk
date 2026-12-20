#ifndef AppVersion
  #error AppVersion must be supplied by build-release.ps1
#endif
#ifndef PublishDir
  #error PublishDir must point at the self-contained win-x64 publish folder
#endif
#ifndef OutputDir
  #error OutputDir must be supplied by build-release.ps1
#endif

[Setup]
AppId={{39BDA0D6-C7EC-45A9-AD5E-853FD4430EC8}
AppName=WallpaperDesk
AppVersion={#AppVersion}
AppPublisher=WallpaperDesk contributors
VersionInfoVersion={#AppVersion}.0
VersionInfoDescription=WallpaperDesk Setup
VersionInfoProductName=WallpaperDesk
VersionInfoCopyright=Copyright (c) 2026 WallpaperDesk contributors
DefaultDirName={localappdata}\Programs\WallpaperDesk
DefaultGroupName=WallpaperDesk
DisableDirPage=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.22000
SetupArchitecture=x64
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
AppMutex=Local\WallpaperDesk.Setup.Use
SetupMutex=Local\WallpaperDesk.Setup.Install
CloseApplications=no
UninstallDisplayIcon={app}\WallpaperDesk.exe
UninstallDisplayName=WallpaperDesk
SetupIconFile=..\src\WallpaperDesk\Assets\WallpaperDesk.ico
OutputDir={#OutputDir}
OutputBaseFilename=WallpaperDesk-Setup-v{#AppVersion}-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern dynamic
#ifdef SignedBuild
SignTool=WallpaperDeskSign
SignedUninstaller=yes
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[CustomMessages]
english.StartupTask=Run WallpaperDesk when I sign in to Windows
korean.StartupTask=Windows 로그인 시 WallpaperDesk 실행
english.StartupPathTooLong=This install path is too long for Windows sign-in startup. Choose a shorter install path or clear the startup option.
korean.StartupPathTooLong=설치 경로가 Windows 로그인 자동 실행에 사용하기에는 너무 깁니다. 경로를 줄이거나 자동 실행 선택을 해제하세요.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startup"; Description: "{cm:StartupTask}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\WallpaperDesk"; Filename: "{app}\WallpaperDesk.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\WallpaperDesk"; Filename: "{app}\WallpaperDesk.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "WallpaperDesk"; ValueData: """{app}\WallpaperDesk.exe"" --startup"; Tasks: startup
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "WallpaperDesk"; Flags: deletevalue; Tasks: not startup

[Run]
Filename: "{app}\WallpaperDesk.exe"; Description: "{cm:LaunchProgram,WallpaperDesk}"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  RunValue = 'WallpaperDesk';

var
  TasksInitialized: Boolean;

function StartupCommand: String;
var
  ExecutablePath: String;
begin
  ExecutablePath := ExpandConstant('{app}\WallpaperDesk.exe');
  { Inno Setup can expose an extended-length path in the uninstaller. The Run value uses a normal path. }
  if Copy(ExecutablePath, 1, 8) = '\\?\UNC\' then
    ExecutablePath := '\\' + Copy(ExecutablePath, 9, Length(ExecutablePath))
  else if Copy(ExecutablePath, 1, 4) = '\\?\' then
    Delete(ExecutablePath, 1, 4);
  Result := '"' + ExecutablePath + '" --startup';
end;

procedure SetStartupTaskDefault;
var
  Index: Integer;
  Parameter, CurrentCommand: String;
begin
  if TasksInitialized then
    Exit;
  TasksInitialized := True;
  for Index := 1 to ParamCount do begin
    Parameter := Lowercase(ParamStr(Index));
    if (Pos('/tasks=', Parameter) = 1) or (Pos('/mergetasks=', Parameter) = 1) then
      Exit;
  end;
  // The live registration takes precedence over the selection remembered by an earlier install.
  if RegQueryStringValue(HKCU, RunKey, RunValue, CurrentCommand) and (CurrentCommand <> '') then
    WizardSelectTasks('startup')
  else
    WizardSelectTasks('!startup');
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpSelectTasks then
    SetStartupTaskDefault;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  SetStartupTaskDefault;
  Result := '';
  if WizardIsTaskSelected('startup') and (Length(StartupCommand) > 260) then
    Result := CustomMessage('StartupPathTooLong');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  CurrentCommand: String;
begin
  if (CurUninstallStep = usUninstall) and
     RegQueryStringValue(HKCU, RunKey, RunValue, CurrentCommand) then begin
    if CompareText(CurrentCommand, StartupCommand) = 0 then begin
      if RegDeleteValue(HKCU, RunKey, RunValue) then
        Log('Removed the WallpaperDesk login entry for this installation.')
      else
        Log('Could not remove the WallpaperDesk login entry.');
    end else
      Log('Kept a WallpaperDesk login entry that points to another installation.');
  end;
end;
