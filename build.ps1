<#
.SYNOPSIS
    Builds the DesktopBadge release files into .\dist.

.DESCRIPTION
    Publishes DesktopBadge.exe as a single, self-contained file (.NET is inside, so nothing else
    has to be installed) and writes:

        dist\DesktopBadge-Setup-<version>.exe      the same exe; under this name it opens the installer
        dist\DesktopBadge-<version>-portable.zip   DesktopBadge.exe alone, runs from anywhere

    The version comes from DesktopBadge\DesktopBadge.csproj. The SHA-256 of both files is printed
    at the end. The only prerequisite is the .NET 11 SDK. Nothing is installed or changed on the PC.

.PARAMETER Configuration
    Build configuration. Default: Release.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\build.ps1
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$stage = Join-Path $root 'artifacts'
$dist = Join-Path $root 'dist'

[xml]$project = Get-Content (Join-Path $root 'DesktopBadge\DesktopBadge.csproj')
$version = ($project.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if (-not $version) { throw 'No <Version> found in DesktopBadge.csproj.' }

function Invoke-Publish {
    param([string]$Project, [string]$Output)

    $arguments = @(
        'publish', $Project, '-c', $Configuration, '-r', 'win-x64', '--self-contained', 'true',
        '-p:PublishSingleFile=true', '-p:EnableCompressionInSingleFile=true', '-p:DebugType=none',
        # Unpack to %TEMP%\.net\DesktopBadge on first start instead of into memory on every start.
        # Loading a compressed bundle in memory cost about 40 MB of private memory for as long as
        # the tray app ran (54 MB against 12 MB); the unpacked files are shared and paged like any DLL.
        '-p:IncludeAllContentForSelfExtract=true', '-p:NoWarn=NETSDK1244',
        '-o', $Output, '-nologo', '-v', 'q'
    )
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $Project (exit $LASTEXITCODE)." }
}

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $dist | Out-Null

# One exe is both the app and its installer, so one publish makes both downloads.
$appDir = Join-Path $stage 'app'
Invoke-Publish (Join-Path $root 'DesktopBadge\DesktopBadge.csproj') $appDir
$appExe = Join-Path $appDir 'DesktopBadge.exe'

# The setup download is the same exe under a setup name: named like that, it opens the installer window.
$setupOut = Join-Path $dist "DesktopBadge-Setup-$version.exe"
$zipOut = Join-Path $dist "DesktopBadge-$version-portable.zip"
Copy-Item $appExe $setupOut -Force
if (Test-Path $zipOut) { Remove-Item $zipOut -Force }
Compress-Archive -Path $appExe -DestinationPath $zipOut

# Verify: both files exist, and print what to put in the release notes.
foreach ($file in $setupOut, $zipOut) {
    if (-not (Test-Path $file)) { throw "Missing output: $file" }
    $hash = (Get-FileHash $file -Algorithm SHA256).Hash
    $megabytes = [math]::Round((Get-Item $file).Length / 1MB, 1)
    Write-Host ("{0}  {1} MB  SHA-256 {2}" -f (Split-Path $file -Leaf), $megabytes, $hash)
}
