[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $PreviousSetup,
    [string] $Version = '1.0.0'
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$previous = (Resolve-Path -LiteralPath $PreviousSetup).Path
$setup = (Resolve-Path -LiteralPath (Join-Path $root "dist\WallpaperDesk-Setup-v$Version-x64.exe")).Path
$zip = (Resolve-Path -LiteralPath (Join-Path $root "dist\WallpaperDesk-Portable-v$Version-x64.zip")).Path
$checks = (Resolve-Path -LiteralPath (Join-Path $root 'artifacts\release\test\bin\WallpaperDesk.Checks\release\WallpaperDesk.Checks.exe')).Path
$env:DOTNET_ROOT = (Resolve-Path -LiteralPath (Join-Path $root '.tools\dotnet')).Path
$labRoot = (New-Item -ItemType Directory -Force -Path (Join-Path $root 'artifacts\release\qa')).FullName
$lab = (New-Item -ItemType Directory -Path (Join-Path $labRoot ([guid]::NewGuid().ToString('N')))).FullName
$install = Join-Path $lab 'Custom Install Path'
$portable = Join-Path $lab 'Extracted Portable'
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{39BDA0D6-C7EC-45A9-AD5E-853FD4430EC8}_is1'
$runPath = 'Software\Microsoft\Windows\CurrentVersion\Run'
$runName = 'WallpaperDesk'
$desktopShortcut = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'WallpaperDesk.lnk'
$startShortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'WallpaperDesk.lnk'
$settingsPath = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'WallpaperDesk\settings.json'
$logDir = Join-Path $lab 'Logs'
[void](New-Item -ItemType Directory -Path $logDir)

function Invoke-Setup([string] $Path, [string] $Log, [string[]] $Arguments) {
    $options = @('/VERYSILENT','/NORESTART','/SUPPRESSMSGBOXES',('/LOG="' + (Join-Path $logDir "$Log.log") + '"'))
    if ($Arguments) { $options += $Arguments }
    $start = Start-Process -FilePath $Path -ArgumentList $options -WindowStyle Hidden -PassThru
    if (!$start.WaitForExit(120000)) { throw "Timed out: $Log" }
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

function Assert-Installed([string] $ExpectedVersion, [switch] $AllowDecoratedName) {
    $exe = Join-Path $install 'WallpaperDesk.exe'
    if (!(Test-Path -LiteralPath $exe)) { throw "No executable in the chosen install directory: $install" }
    $app = Get-ItemProperty -LiteralPath $uninstallKey
    if ($app.DisplayVersion -ne $ExpectedVersion -or
        ($app.DisplayName -ne 'WallpaperDesk' -and !($AllowDecoratedName -and $app.DisplayName -like 'WallpaperDesk*'))) {
        throw "Windows uninstall registration has the wrong application/version: $($app.DisplayName) $($app.DisplayVersion), expected $ExpectedVersion."
    }
    $metadata = (Get-Item -LiteralPath $exe).VersionInfo
    if ($metadata.FileVersion -ne "$ExpectedVersion.0" -or
        (!$AllowDecoratedName -and $metadata.ProductVersion -ne $ExpectedVersion)) {
        throw "The installed executable has the wrong file version."
    }
    foreach ($link in @($desktopShortcut, $startShortcut)) {
        if (!(Test-Path -LiteralPath $link)) { throw "Missing shortcut: $link" }
        $target = (New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath
        if ($target -ne $exe) { throw "Wrong shortcut target: $link" }
    }
    if ($runKey.GetValue($runName) -ne ('"' + $exe + '" --startup')) {
        throw "The Windows sign-in command does not target the installed EXE."
    }
    return $exe
}

if ((Test-Path -LiteralPath $uninstallKey) -or (Test-Path -LiteralPath $desktopShortcut) -or (Test-Path -LiteralPath $startShortcut)) {
    throw 'An existing WallpaperDesk installation or shortcut is present. Use a clean test profile for installer QA.'
}
$runKey = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($runPath, $true)
$hadRun = $runKey.GetValueNames() -contains $runName
$oldRun = $runKey.GetValue($runName, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
$oldKind = if ($hadRun) { $runKey.GetValueKind($runName) }
$baseline = Get-UserPreferences
try {
    Invoke-Setup $previous 'install-baseline' @('/SP-',('/DIR="' + $install + '"'),'/TASKS=desktopicon,startup')
    $baselineVersion = ((Get-Item -LiteralPath $previous).VersionInfo.FileVersion -split '\.')[0..2] -join '.'
    [void](Assert-Installed $baselineVersion -AllowDecoratedName)
    Invoke-Setup $setup 'upgrade'
    $installedExe = Assert-Installed $Version
    Invoke-Setup $setup 'disable-login' @('/TASKS=desktopicon')
    if ($runKey.GetValueNames() -contains $runName) { throw 'Deselecting the startup task kept its login registration.' }
    Invoke-Setup $setup 'enable-login' @('/TASKS=desktopicon,startup')
    $installedExe = Assert-Installed $Version
    Write-Output "PASS: custom path, Start menu and desktop shortcuts, version upgrade, and startup opt-in/opt-out."

    [IO.Compression.ZipFile]::ExtractToDirectory($zip, $portable)
    $portableExe = Join-Path $portable 'WallpaperDesk.exe'
    foreach ($file in @('WallpaperDesk.exe','WallpaperDesk.dll','coreclr.dll')) {
        if ((Get-FileHash -LiteralPath (Join-Path $install $file)).Hash -ne
            (Get-FileHash -LiteralPath (Join-Path $portable $file)).Hash) {
            throw "Installed and portable content differs: $file"
        }
    }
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
