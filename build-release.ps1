#Requires -Version 7.0
[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')][string] $Version,
    [string] $OutputDirectory = 'dist',
    [string] $DotNetPath,
    [string] $InnoCompiler,
    [string] $NuGetConfig,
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
$build = Join-Path $root "artifacts\release\build\$Version"
$stageRoot = (New-Item -ItemType Directory -Force -Path (Join-Path $root 'artifacts\release\staging')).FullName
$stage = (New-Item -ItemType Directory -Path (Join-Path $stageRoot ([guid]::NewGuid().ToString('N')))).FullName
$payload = (New-Item -ItemType Directory -Path (Join-Path $stage 'payload')).FullName
$setupName = "WallpaperDesk-Setup-v$Version-x64.exe"
$zipName = "WallpaperDesk-Portable-v$Version-x64.zip"

try {
    $publish = @('publish', $project, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
        '--artifacts-path', $build, '-o', $payload, "-p:Version=$Version", '-p:DebugType=None', '-p:DebugSymbols=false',
        '-p:SatelliteResourceLanguages=ko')
    if ($NuGetConfig) { $publish += "-p:RestoreConfigFile=$NuGetConfig" }
    & $DotNetPath @publish
    if ($LASTEXITCODE -ne 0) { throw "The .NET publish failed ($LASTEXITCODE)." }

    Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $payload 'LICENSE-WallpaperDesk.txt')
    Copy-Item -LiteralPath (Join-Path $root 'README.md') -Destination (Join-Path $payload 'README.md')
    $sdkRoot = Split-Path -Parent $DotNetPath
    Copy-Item -LiteralPath (Join-Path $sdkRoot 'LICENSE.txt') -Destination (Join-Path $payload 'LICENSE-dotnet.txt')
    Copy-Item -LiteralPath (Join-Path $sdkRoot 'ThirdPartyNotices.txt') -Destination (Join-Path $payload 'ThirdPartyNotices-dotnet.txt')

    $innoArgs = @('/Q', "/DAppVersion=$Version", "/DPublishDir=$payload", "/DOutputDir=$stage")
    if ($sign) {
        $signArgs = @('sign', '/sha1', $CertificateThumbprint, '/fd', 'SHA256', '/tr', $TimestampUrl, '/td', 'SHA256')
        & $SignToolPath @signArgs (Join-Path $payload 'WallpaperDesk.exe')
        if ($LASTEXITCODE -ne 0) { throw "Signing WallpaperDesk.exe failed ($LASTEXITCODE)." }
        $innoArgs += '/DSignedBuild=1'
        $innoArgs += ('/SWallpaperDeskSign="' + $SignToolPath + '" ' + ($signArgs -join ' ') + ' $f')
    }
    & $InnoCompiler @innoArgs $installer
    if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed ($LASTEXITCODE)." }

    [IO.Compression.ZipFile]::CreateFromDirectory($payload, (Join-Path $stage $zipName),
        [IO.Compression.CompressionLevel]::Optimal, $false)

    [void](New-Item -ItemType Directory -Force -Path $output)
    foreach ($file in @($setupName, $zipName)) {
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
