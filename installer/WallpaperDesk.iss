#ifndef AppVersion
  #error AppVersion must be supplied by build-release.ps1
#endif
#ifndef PublishDir
  #error PublishDir must point at the self-contained win-x64 publish folder
#endif
#ifndef OutputDir
  #error OutputDir must be supplied by build-release.ps1
#endif
#ifdef QaInstall
  #define ShortcutLabel "WallpaperDesk QA"
  #define InstalledKeyName "{AC084012-859B-4624-9604-21F9F5DA1D44}_is1"
  #define StartupEntry "WallpaperDesk.QA"
#else
  #define ShortcutLabel "WallpaperDesk"
  #define InstalledKeyName "{39BDA0D6-C7EC-45A9-AD5E-853FD4430EC8}_is1"
  #define StartupEntry "WallpaperDesk"
#endif

[Setup]
#ifdef QaInstall
AppId={{AC084012-859B-4624-9604-21F9F5DA1D44}
AppMutex=Local\WallpaperDesk.QA.Setup.Use
#else
AppId={{39BDA0D6-C7EC-45A9-AD5E-853FD4430EC8}
AppMutex=Local\WallpaperDesk.Setup.Use
#endif
AppName=WallpaperDesk
AppVersion={#AppVersion}
AppPublisher=D. Kim
VersionInfoCompany=D. Kim
VersionInfoVersion={#AppVersion}.0
VersionInfoDescription=WallpaperDesk Setup
VersionInfoProductName=WallpaperDesk
VersionInfoCopyright=Copyright © 2026 D. Kim
DefaultDirName={autopf}\{#ShortcutLabel}
DefaultGroupName=WallpaperDesk
DisableDirPage=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
MinVersion=10.0.22000
SetupArchitecture=x64
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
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
Name: "azerbaijani"; MessagesFile: "Azerbaijan.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[CustomMessages]
english.StartupTask=Run WallpaperDesk when I sign in to Windows
korean.StartupTask=Windows 로그인 시 WallpaperDesk 실행
english.StartupPathTooLong=This install path is too long for Windows sign-in startup. Choose a shorter install path or clear the startup option.
korean.StartupPathTooLong=설치 경로가 Windows 로그인 자동 실행에 사용하기에는 너무 깁니다. 경로를 줄이거나 자동 실행 선택을 해제하세요.
english.ScopeConflict=WallpaperDesk is already installed in the other installation mode. Uninstall that copy first to switch modes. Your settings will be kept.
korean.ScopeConflict=WallpaperDesk가 다른 설치 방식으로 설치되어 있습니다. 방식을 바꾸려면 기존 프로그램을 먼저 제거하세요. 사용자 설정은 보존됩니다.
english.UpdatePathConflict=Use the existing installation folder for an update. To move the installation, uninstall the existing copy first. Your settings will be kept.
korean.UpdatePathConflict=업데이트하려면 기존 설치 폴더를 사용하세요. 폴더를 옮기려면 기존 프로그램을 먼저 제거하세요. 사용자 설정은 보존됩니다.
english.StartupError=WallpaperDesk was installed, but the Windows sign-in option could not be saved. You can change it in General settings.
korean.StartupError=WallpaperDesk를 설치했지만 Windows 로그인 자동 실행 옵션을 저장하지 못했습니다. 일반 설정에서 변경할 수 있습니다.
azerbaijani.StartupTask=Windows-a daxil olduqda WallpaperDesk-i işə sal
turkish.StartupTask=Windows’ta oturum açtığımda WallpaperDesk’i çalıştır
azerbaijani.StartupPathTooLong=Quraşdırma yolu Windows-a girişdə avtomatik başlatma üçün çox uzundur. Daha qısa yol seçin və ya avtomatik başlatma seçimini ləğv edin.
turkish.StartupPathTooLong=Kurulum yolu, Windows’ta oturum açıldığında otomatik başlatma için çok uzun. Daha kısa bir yol seçin veya otomatik başlatma seçeneğini kaldırın.
azerbaijani.ScopeConflict=WallpaperDesk artıq başqa quraşdırma rejimində quraşdırılıb. Rejimi dəyişmək üçün əvvəlcə mövcud proqramı silin. Ayarlarınız saxlanılacaq.
turkish.ScopeConflict=WallpaperDesk diğer kurulum modunda zaten kurulu. Modu değiştirmek için önce mevcut kurulumu kaldırın. Ayarlarınız korunacaktır.
azerbaijani.UpdatePathConflict=Yeniləmə üçün mövcud quraşdırma qovluğunu seçin. Quraşdırma yerini dəyişmək üçün əvvəlcə mövcud proqramı silin. Ayarlarınız saxlanılacaq.
turkish.UpdatePathConflict=Güncelleme için mevcut kurulum klasörünü kullanın. Kurulum yerini değiştirmek için önce mevcut kurulumu kaldırın. Ayarlarınız korunacaktır.
azerbaijani.StartupError=WallpaperDesk quraşdırıldı, lakin Windows-a girişdə avtomatik başlatma ayarı saxlanılmadı. Bu seçimi Ümumi ayarlarda dəyişə bilərsiniz.
turkish.StartupError=WallpaperDesk kuruldu ancak Windows’ta oturum açıldığında otomatik başlatma ayarı kaydedilemedi. Bu seçeneği Genel ayarlar bölümünden değiştirebilirsiniz.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startup"; Description: "{cm:StartupTask}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#ShortcutLabel}"; Filename: "{app}\WallpaperDesk.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\{#ShortcutLabel}"; Filename: "{app}\WallpaperDesk.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\WallpaperDesk.exe"; Description: "{cm:LaunchProgram,WallpaperDesk}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  RunValue = '{#StartupEntry}';
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#InstalledKeyName}';

var
  TasksInitialized: Boolean;

function NormalPath(Path: String): String;
begin
  if Copy(Path, 1, 8) = '\\?\UNC\' then
    Path := '\\' + Copy(Path, 9, Length(Path))
  else if Copy(Path, 1, 4) = '\\?\' then
    Delete(Path, 1, 4);
  Result := RemoveBackslashUnlessRoot(Path);
end;

function StartupCommand: String;
begin
  Result := '"' + NormalPath(ExpandConstant('{app}\WallpaperDesk.exe')) + '" --startup';
end;

function OriginalUserHasRegistryEntry(const Key, ValueArgument: String): Boolean;
var
  Status: Integer;
begin
  { In an over-the-shoulder elevation, querying HKCU here would inspect the administrator instead. }
  Result := ExecAsOriginalUser(ExpandConstant('{sys}\reg.exe'),
    'query "HKCU\' + Key + '" ' + ValueArgument + ' /reg:64', '', SW_HIDE, ewWaitUntilTerminated, Status)
    and (Status = 0);
end;

procedure SetStartupTaskDefault;
var
  Index: Integer;
  Parameter: String;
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
  if OriginalUserHasRegistryEntry(RunKey, '/v ' + RunValue) then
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
var
  ExistingPath: String;
begin
  SetStartupTaskDefault;
  Result := '';
  if (IsAdminInstallMode and OriginalUserHasRegistryEntry(UninstallKey, '')) or
     ((not IsAdminInstallMode) and RegKeyExists(HKLM64, UninstallKey)) then begin
    Result := CustomMessage('ScopeConflict');
    Exit;
  end;
  if RegQueryStringValue(HKA, UninstallKey, 'Inno Setup: App Path', ExistingPath) and
     (CompareText(NormalPath(ExistingPath), NormalPath(WizardDirValue)) <> 0) then begin
    Result := CustomMessage('UpdatePathConflict');
    Exit;
  end;
  if WizardIsTaskSelected('startup') and (Length(StartupCommand) > 260) then
    Result := CustomMessage('StartupPathTooLong');
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Parameter: String;
  Status: Integer;
begin
  if CurStep <> ssPostInstall then
    Exit;
  if WizardIsTaskSelected('startup') then
    Parameter := '--setup-login-enable'
  else
    Parameter := '--setup-login-disable';
  if not ExecAsOriginalUser(NormalPath(ExpandConstant('{app}\WallpaperDesk.exe')), Parameter, '', SW_HIDE, ewWaitUntilTerminated, Status)
     or (Status <> 0) then begin
    Log('Could not set the original user login option.');
    SuppressibleMsgBox(CustomMessage('StartupError'), mbError, MB_OK, IDOK);
  end;
end;

procedure RemoveOwnedStartup(RootKey: Integer; const Key: String);
var
  CurrentCommand: String;
begin
  if RegQueryStringValue(RootKey, Key, RunValue, CurrentCommand) and
     (CompareText(CurrentCommand, StartupCommand) = 0) then begin
    if RegDeleteValue(RootKey, Key, RunValue) then
      Log('Removed the WallpaperDesk login entry for this installation.')
    else
      Log('Could not remove the WallpaperDesk login entry.');
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Hives: TArrayOfString;
  Index: Integer;
begin
  if CurUninstallStep <> usUninstall then
    Exit;
  if not IsAdminInstallMode then
    RemoveOwnedStartup(HKCU, RunKey)
  else if RegGetSubkeyNames(HKU, '', Hives) then
    for Index := 0 to GetArrayLength(Hives) - 1 do
      if (Pos('S-1-', Hives[Index]) = 1) and (Pos('_Classes', Hives[Index]) = 0) then
        RemoveOwnedStartup(HKU, Hives[Index] + '\' + RunKey);
end;
