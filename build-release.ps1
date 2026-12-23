#Requires -Version 7.0
[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')][string] $Version,
    [string] $OutputDirectory = 'dist',
    [string] $DotNetPath,
    [string] $InnoCompiler,
    [string] $NuGetConfig,
    [switch] $QaInstall,
    [string] $SignToolPath,
    [ValidatePattern('^[0-9a-fA-F]{40}$')][string] $CertificateThumbprint,
    [string] $TimestampUrl
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $PSScriptRoot).Path
$project = Join-Path $root 'src\WallpaperDesk\WallpaperDesk.csproj'
$installer = Join-Path $root 'installer\WallpaperDesk.iss'

if (!$Version) {
    $projectXml = [xml](Get-Content -LiteralPath $project -Raw)
    $Version = [string]($projectXml.Project.PropertyGroup.Version | Select-Object -First 1)
    if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Set a three-part Version in the project.' }
}
if (!$DotNetPath) {
    $localDotNet = Join-Path $root '.tools\dotnet\dotnet.exe'
    $DotNetPath = if (Test-Path -LiteralPath $localDotNet) { $localDotNet } else { (Get-Command dotnet.exe).Source }
}
if (!$InnoCompiler) {
    $compilers = @(
        (Join-Path $root '.tools\InnoSetup\ISCC.exe'),
        (Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source),
        (Join-Path $env:ProgramFiles 'Inno Setup 7\ISCC.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 7\ISCC.exe')
    )
    $InnoCompiler = $compilers | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } | Select-Object -First 1
    if (!$InnoCompiler) { throw 'Install Inno Setup 7 or pass -InnoCompiler with the path to ISCC.exe.' }
}
$DotNetPath = (Resolve-Path -LiteralPath $DotNetPath).Path
$InnoCompiler = (Resolve-Path -LiteralPath $InnoCompiler).Path
if ($NuGetConfig) { $NuGetConfig = (Resolve-Path -LiteralPath $NuGetConfig).Path }
$sign = $SignToolPath -or $CertificateThumbprint -or $TimestampUrl
if ($sign) {
    if (!$SignToolPath -or !$CertificateThumbprint -or $TimestampUrl -notmatch '^https://[^\s"]+$') {
        throw 'Signing requires -SignToolPath, -CertificateThumbprint, and an HTTPS -TimestampUrl.'
    }
    $SignToolPath = (Resolve-Path -LiteralPath $SignToolPath).Path
}

$output = [IO.Path]::GetFullPath($OutputDirectory, $root)
if (!$output.StartsWith($root + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'OutputDirectory must be inside the WallpaperDesk workspace.'
}
$buildKind = if ($QaInstall) { 'qa' } else { 'release' }
$distribution = Join-Path $root 'dist'
if ($QaInstall -and ($output -eq $distribution -or $output.StartsWith($distribution + '\', [StringComparison]::OrdinalIgnoreCase))) {
    throw 'Specify an OutputDirectory outside dist for the installer QA build.'
}
$build = Join-Path $root "artifacts\release\build\$buildKind\$Version"
$stageRoot = (New-Item -ItemType Directory -Force -Path (Join-Path $root 'artifacts\release\staging')).FullName
$stage = (New-Item -ItemType Directory -Path (Join-Path $stageRoot ([guid]::NewGuid().ToString('N')))).FullName
$payload = (New-Item -ItemType Directory -Path (Join-Path $stage 'payload')).FullName
$single = (New-Item -ItemType Directory -Path (Join-Path $stage 'single')).FullName
$setupName = "WallpaperDesk-Setup-v$Version-x64.exe"
$portableName = "WallpaperDesk-Portable-v$Version-x64.exe"

try {
    $sdkRoot = Split-Path -Parent $DotNetPath
    $dotNetLicense = Join-Path $sdkRoot 'LICENSE.txt'
    $dotNetNotices = Join-Path $sdkRoot 'ThirdPartyNotices.txt'
    $publish = @('publish', $project, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
        "-p:Version=$Version", '-p:DebugType=None', '-p:DebugSymbols=false', '-p:SatelliteResourceLanguages=ko',
        '-p:PublishTrimmed=false', "-p:DotNetLicenseFile=$dotNetLicense", "-p:DotNetNoticesFile=$dotNetNotices")
    if ($NuGetConfig) { $publish += "-p:RestoreConfigFile=$NuGetConfig" }
    if ($QaInstall) { $publish += '-p:DefineConstants=WALLPAPERDESK_INSTALLER_QA' }
    & $DotNetPath @publish --artifacts-path (Join-Path $build 'installed') -o $payload
    if ($LASTEXITCODE -ne 0) { throw "The .NET publish failed ($LASTEXITCODE)." }
    if (!$QaInstall) {
        & $DotNetPath @publish --artifacts-path (Join-Path $build 'portable') -o $single '-p:PublishSingleFile=true' '-p:IncludeNativeLibrariesForSelfExtract=true'
        if ($LASTEXITCODE -ne 0) { throw "The .NET single-file publish failed ($LASTEXITCODE)." }

        $portableFiles = @(Get-ChildItem -LiteralPath $single -Force)
        if ($portableFiles.Count -ne 1 -or $portableFiles[0].Name -ne 'WallpaperDesk.exe') {
            throw 'Portable publish must produce exactly one WallpaperDesk.exe.'
        }
        Move-Item -LiteralPath $portableFiles[0].FullName -Destination (Join-Path $stage $portableName)
    }

    Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $payload 'LICENSE-WallpaperDesk.txt')
    $manuals = @('README.md', 'README.en-US.md', 'README.az-Latn-AZ.md', 'README.tr-TR.md')
    foreach ($manual in $manuals) {
        Copy-Item -LiteralPath (Join-Path $root $manual) -Destination (Join-Path $payload $manual)
    }
    Copy-Item -LiteralPath $dotNetLicense -Destination (Join-Path $payload 'LICENSE-dotnet.txt')
    Copy-Item -LiteralPath $dotNetNotices -Destination (Join-Path $payload 'ThirdPartyNotices-dotnet.txt')

    $innoArgs = @('/Q', "/DAppVersion=$Version", "/DPublishDir=$payload", "/DOutputDir=$stage")
    if ($QaInstall) { $innoArgs += '/DQaInstall=1' }
    if ($sign) {
        $signArgs = @('sign', '/sha1', $CertificateThumbprint, '/fd', 'SHA256', '/tr', $TimestampUrl, '/td', 'SHA256')
        & $SignToolPath @signArgs (Join-Path $payload 'WallpaperDesk.exe')
        if ($LASTEXITCODE -ne 0) { throw "Signing WallpaperDesk.exe failed ($LASTEXITCODE)." }
        if (!$QaInstall) {
            & $SignToolPath @signArgs (Join-Path $stage $portableName)
            if ($LASTEXITCODE -ne 0) { throw "Signing the portable EXE failed ($LASTEXITCODE)." }
        }
        $innoArgs += '/DSignedBuild=1'
        $innoArgs += ('/SWallpaperDeskSign="' + $SignToolPath + '" ' + ($signArgs -join ' ') + ' $f')
    }
    & $InnoCompiler @innoArgs $installer
    if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed ($LASTEXITCODE)." }

    [void](New-Item -ItemType Directory -Force -Path $output)
    $artifacts = if ($QaInstall) { @($setupName) } else { @($setupName, $portableName) }
    foreach ($file in $artifacts) {
        Move-Item -LiteralPath (Join-Path $stage $file) -Destination (Join-Path $output $file) -Force
        Get-Item -LiteralPath (Join-Path $output $file) | Select-Object FullName, Length
    }
}
finally {
    $resolved = (Resolve-Path -LiteralPath $stage).Path
    if ($resolved.StartsWith($stageRoot + '\', [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
