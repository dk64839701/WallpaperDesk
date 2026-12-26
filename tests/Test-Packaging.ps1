[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $PreviousSetup,
    [string] $Version = '1.1.2',
    [string] $QaSetup,
    [switch] $AllUsers
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$previous = (Resolve-Path -LiteralPath $PreviousSetup).Path
$setup = if ($QaSetup) { (Resolve-Path -LiteralPath $QaSetup).Path } else {
    (Resolve-Path -LiteralPath (Join-Path $root "dist\WallpaperDesk-Setup-v$Version-x64.exe")).Path
}
$bundle = (Resolve-Path -LiteralPath (Join-Path $root "dist\WallpaperDesk-Portable-v$Version-x64.exe")).Path
$checks = (Resolve-Path -LiteralPath (Join-Path $root 'artifacts\release\test\bin\WallpaperDesk.Checks\release\WallpaperDesk.Checks.exe')).Path
$env:DOTNET_ROOT = (Resolve-Path -LiteralPath (Join-Path $root '.tools\dotnet')).Path
$labRoot = (New-Item -ItemType Directory -Force -Path (Join-Path $root 'artifacts\release\qa')).FullName
$lab = (New-Item -ItemType Directory -Path (Join-Path $labRoot ([guid]::NewGuid().ToString('N')))).FullName
$install = Join-Path $lab 'Custom Install Path'
$portable = Join-Path $lab 'Single EXE'
$scope = if ($AllUsers) { 'HKLM:' } else { 'HKCU:' }
$mode = if ($AllUsers) { '/ALLUSERS' } else { '/CURRENTUSER' }
$installationId = if ($QaSetup) { '{AC084012-859B-4624-9604-21F9F5DA1D44}' } else { '{39BDA0D6-C7EC-45A9-AD5E-853FD4430EC8}' }
$linkName = if ($QaSetup) { 'WallpaperDesk QA.lnk' } else { 'WallpaperDesk.lnk' }
$uninstallSubkey = "Software\Microsoft\Windows\CurrentVersion\Uninstall\${installationId}_is1"
$uninstallKey = Join-Path $scope $uninstallSubkey
$runPath = 'Software\Microsoft\Windows\CurrentVersion\Run'
$runName = if ($QaSetup) { 'WallpaperDesk.QA' } else { 'WallpaperDesk' }
$desktopShortcut = Join-Path ([Environment]::GetFolderPath($(if($AllUsers){'CommonDesktopDirectory'}else{'DesktopDirectory'}))) $linkName
$startShortcut = Join-Path ([Environment]::GetFolderPath($(if($AllUsers){'CommonPrograms'}else{'Programs'}))) $linkName
$settingsPath = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'WallpaperDesk\settings.json'
$logDir = Join-Path $lab 'Logs'
[void](New-Item -ItemType Directory -Path $logDir)

function Invoke-Setup([string] $Path, [string] $Log, [string[]] $Arguments) {
    $options = @('/VERYSILENT','/NORESTART','/SUPPRESSMSGBOXES',('/LOG="' + (Join-Path $logDir "$Log.log") + '"'))
    if ($Arguments) { $options += $Arguments }
    # Inno Setup's uninstaller can continue in a child process after its bootstrap exits.
    $start = Start-Process -FilePath $Path -ArgumentList $options -WindowStyle Hidden -Wait -PassThru
    if ($start.ExitCode -ne 0) { throw "$Log failed with exit code $($start.ExitCode)." }
}

function Get-UserPreferences {
    if (Test-Path -LiteralPath $settingsPath) {
        $data = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json -AsHashtable
        # An existing live app can update this runtime history field while the installer runs.
        [void]$data.Remove('LastPhoto')
        return ConvertTo-Json $data -Depth 30 -Compress
    }
    return $null
}

function Assert-Installed([string] $ExpectedVersion, [switch] $AllowDecoratedName, [switch] $NoDesktop) {
    $exe = Join-Path $install 'WallpaperDesk.exe'
    if (!(Test-Path -LiteralPath $exe)) { throw "No executable in the chosen install directory: $install" }
    $app = Get-ItemProperty -LiteralPath $uninstallKey
    if ($app.DisplayVersion -ne $ExpectedVersion -or
        (!$AllowDecoratedName -and $app.Publisher -ne 'D. Kim') -or
        ($app.DisplayName -ne 'WallpaperDesk' -and !($AllowDecoratedName -and $app.DisplayName -like 'WallpaperDesk*'))) {
        throw "Windows uninstall registration has the wrong application/version: $($app.DisplayName) $($app.DisplayVersion), expected $ExpectedVersion."
    }
    $metadata = (Get-Item -LiteralPath $exe).VersionInfo
    if ($metadata.FileVersion -ne "$ExpectedVersion.0" -or
        (!$AllowDecoratedName -and $metadata.CompanyName.Trim() -ne 'D. Kim') -or
        (!$AllowDecoratedName -and $metadata.ProductVersion -ne $ExpectedVersion)) {
        throw "The installed executable has the wrong file version."
    }
    if ($NoDesktop -and (Test-Path -LiteralPath $desktopShortcut)) { throw 'A desktop shortcut was created with its task off.' }
    $links = if ($NoDesktop) { @($startShortcut) } else { @($desktopShortcut, $startShortcut) }
    foreach ($link in $links) {
        if (!(Test-Path -LiteralPath $link)) { throw "Missing shortcut: $link" }
        $target = (New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath
        if ($target -ne $exe) { throw "Wrong shortcut target: $link" }
    }
    if ($runKey.GetValue($runName) -ne ('"' + $exe + '" --startup')) {
        throw "The Windows sign-in command does not target the installed EXE."
    }
    return $exe
}

$principal = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if ($AllUsers -and !$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run all-users QA in an elevated PowerShell 7 test session.'
}
if ((Test-Path -LiteralPath (Join-Path 'HKCU:' $uninstallSubkey)) -or
    (Test-Path -LiteralPath (Join-Path 'HKLM:' $uninstallSubkey)) -or
    (Test-Path -LiteralPath $desktopShortcut) -or (Test-Path -LiteralPath $startShortcut)) {
    throw 'An existing WallpaperDesk installation or shortcut is present. Use a clean test profile for installer QA.'
}
$runKey = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($runPath, $true)
$hadRun = $runKey.GetValueNames() -contains $runName
$oldRun = $runKey.GetValue($runName, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
$oldKind = if ($hadRun) { $runKey.GetValueKind($runName) }
$baseline = Get-UserPreferences
try {
    $baselineOptions = @('/SP-',('/DIR="' + $install + '"'),'/TASKS=desktopicon,startup')
    if ($AllUsers) { $baselineOptions += $mode }
    Invoke-Setup $previous 'install-baseline' $baselineOptions
    $baselineVersion = ((Get-Item -LiteralPath $previous).VersionInfo.FileVersion -split '\.')[0..2] -join '.'
    [void](Assert-Installed $baselineVersion -AllowDecoratedName)
    if ((Get-UserPreferences) -cne $baseline) { throw 'Baseline installation changed the existing preferences.' }
    Invoke-Setup $setup 'upgrade'
    $installedExe = Assert-Installed $Version
    if ((Get-UserPreferences) -cne $baseline) { throw 'The upgrade changed the existing preferences.' }
    if (Get-ChildItem -LiteralPath $install -Recurse -File -Filter '*.pdf') {
        throw 'PDF manuals must be served from the repository.'
    }
    Invoke-Setup $setup 'disable-login' @($mode,'/TASKS=desktopicon')
    if ($runKey.GetValueNames() -contains $runName) { throw 'Deselecting the startup task kept its login registration.' }
    Invoke-Setup $setup 'enable-login' @($mode,'/TASKS=desktopicon,startup')
    $installedExe = Assert-Installed $Version
    Write-Output "PASS: custom path, Start menu and desktop shortcuts, version upgrade, and startup opt-in/opt-out."

    [void](New-Item -ItemType Directory -Path $portable)
    $portableExe = Join-Path $portable (Split-Path -Leaf $bundle)
    Copy-Item -LiteralPath $bundle -Destination $portableExe
    $metadata = (Get-Item -LiteralPath $portableExe).VersionInfo
    if ($metadata.ProductVersion -ne $Version -or $metadata.CompanyName.Trim() -ne 'D. Kim') {
        throw 'The portable EXE has the wrong version or author.'
    }
    $installedBytes = (Get-ChildItem -LiteralPath $install -Recurse -File | Measure-Object Length -Sum).Sum
    Write-Output "Installed files: $installedBytes bytes."
    foreach ($exe in @($installedExe,$portableExe)) {
        & $checks --package-host $exe
        if ($LASTEXITCODE -ne 0) { throw "Packaged application launch check failed: $exe" }
    }

    $uninstall = Get-ChildItem -LiteralPath $install -Filter 'unins*.exe' -File | Select-Object -First 1
    if (!$uninstall) { throw 'Uninstaller missing from the test installation.' }
    Invoke-Setup $uninstall.FullName 'uninstall'
    $leftover = @(
        if (Test-Path -LiteralPath $uninstallKey) { 'uninstall entry' }
        if (Test-Path -LiteralPath $installedExe) { 'program executable' }
        if (Test-Path -LiteralPath $startShortcut) { 'Start menu shortcut' }
        if (Test-Path -LiteralPath $desktopShortcut) { 'desktop shortcut' }
        if ($runKey.GetValueNames() -contains $runName) { 'login startup entry' }
    )
    if ($leftover.Count -gt 0) { throw "Uninstallation left: $($leftover -join ', ')." }
    for ($attempt = 0; $attempt -lt 25; $attempt++) {
        $guard = $null
        if (![Threading.Mutex]::TryOpenExisting('Local\WallpaperDesk.Setup.Install', [ref] $guard)) { break }
        $guard.Dispose()
        Start-Sleep -Milliseconds 200
    }
    Invoke-Setup $setup 'install-no-desktop' @($mode,('/DIR="' + $install + '"'),'/TASKS=startup')
    [void](Assert-Installed $Version -NoDesktop)
    Invoke-Setup (Join-Path $install 'unins000.exe') 'uninstall-no-desktop'
    if ((Get-UserPreferences) -cne $baseline) { throw 'Installation or removal changed the existing preferences.' }
    Write-Output "PASS: Windows uninstallation removed its files, shortcuts and startup entry. Existing preferences were preserved."
}
finally {
    try {
        if (Test-Path -LiteralPath $uninstallKey) {
            $leftover = @(Get-ChildItem -LiteralPath $install -Filter 'unins*.exe' -File -ErrorAction SilentlyContinue)
            if ($leftover.Count -eq 1) { Invoke-Setup $leftover[0].FullName 'cleanup' }
        }
    }
    finally {
        if ($hadRun) { $runKey.SetValue($runName, $oldRun, $oldKind) }
        else { $runKey.DeleteValue($runName, $false) }
        $runKey.Dispose()
        foreach ($folder in @($install,$portable)) {
            if ($folder -eq $install -and (Test-Path -LiteralPath $uninstallKey)) { continue }
            if (Test-Path -LiteralPath $folder) {
                $resolvedFolder = (Resolve-Path -LiteralPath $folder).Path
                if ($resolvedFolder.StartsWith($lab + '\', [StringComparison]::OrdinalIgnoreCase)) {
                    Remove-Item -LiteralPath $resolvedFolder -Recurse -Force
                }
            }
        }
        Write-Output "Setup and uninstall logs: $logDir"
    }
}
