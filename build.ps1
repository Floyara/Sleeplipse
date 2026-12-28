<#
.SYNOPSIS
Builds Sleeplipse. Everything ends up in the folder "artifacts".

.DESCRIPTION
Needs Windows and the .NET SDK 8 or later (https://dotnet.microsoft.com/download).
Without options it builds one portable exe that runs on every Windows 10 (1809 or later) and 11.

.EXAMPLE
./build.ps1
Builds artifacts/Sleeplipse.exe.

.EXAMPLE
./build.ps1 -Msix
Also builds artifacts/Sleeplipse.msix for the Microsoft Store. The names must be the ones that Partner Center
shows under "Product identity": pass them as parameters or set STORE_IDENTITY_NAME, STORE_PUBLISHER and
STORE_PUBLISHER_NAME. Without them the package is only good for a local test.

.EXAMPLE
./build.ps1 -Register
Installs the package on this PC straight from the folder, without a certificate. Needs the developer mode of
Windows. Remove it later like any other app.
#>
[CmdletBinding()]
param(
    [switch]$Msix,
    [switch]$Register,
    [string]$IdentityName = $env:STORE_IDENTITY_NAME,
    [string]$Publisher = $env:STORE_PUBLISHER,
    [string]$PublisherName = $env:STORE_PUBLISHER_NAME
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$app = Join-Path $PSScriptRoot 'src/Sleeplipse'
$packaging = Join-Path $PSScriptRoot 'packaging'
$artifacts = Join-Path $PSScriptRoot 'artifacts'
$package = Join-Path $artifacts 'package'

function Invoke-Tool([string]$Tool, [string[]]$Arguments) {
    & $Tool @Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "$(Split-Path $Tool -Leaf) failed with code $LASTEXITCODE" }
}

function Build-Exe {
    Invoke-Tool dotnet 'build', $app, '-c', 'Release', '--nologo', '-v', 'quiet'
    New-Item $artifacts -ItemType Directory -Force | Out-Null
    Copy-Item (Join-Path $app 'bin/Release/net472/Sleeplipse.exe') $artifacts
}

function Get-ToolsPath {
    $project = Join-Path $packaging 'BuildTools.csproj'
    Invoke-Tool dotnet 'restore', $project, '-v', 'quiet'
    $output = & dotnet msbuild $project -t:PrintToolsPath --nologo
    $folder = ($output | Where-Object { $_.Trim() } | Select-Object -Last 1).Trim()
    if (-not (Test-Path "$folder/makeappx.exe")) { throw "makeappx.exe was not found in $folder" }
    return $folder
}

function Write-Manifest {
    $version = (Get-Item (Join-Path $artifacts 'Sleeplipse.exe')).VersionInfo.FileVersion
    # English comes first, because the first language is the default one. The Store wants to know which Chinese.
    $languages = @('en') + @(Get-ChildItem (Join-Path $app 'Localization/Languages') -Filter *.json |
        ForEach-Object BaseName | Where-Object { $_ -ne 'en' } | Sort-Object)
    $resources = $languages -replace '^zh$', 'zh-Hans' | ForEach-Object { "    <Resource Language=`"$_`" />" }
    $values = @{
        '{IdentityName}'  = if ($IdentityName) { $IdentityName } else { 'Sleeplipse.Dev' }
        '{Publisher}'     = if ($Publisher) { $Publisher } else { 'CN=Sleeplipse.Dev' }
        '{PublisherName}' = if ($PublisherName) { $PublisherName } else { 'Sleeplipse.Dev' }
        '{Version}'       = $version
    }
    $manifest = [IO.File]::ReadAllText((Join-Path $packaging 'AppxManifest.xml'))
    foreach ($name in $values.Keys) { $manifest = $manifest.Replace($name, [Security.SecurityElement]::Escape($values[$name])) }
    $manifest = $manifest.Replace('{Languages}', $resources -join "`n")
    [IO.File]::WriteAllText((Join-Path $package 'AppxManifest.xml'), $manifest)
}

# The folder that is packed: the exe, the manifest, the images and resources.pri, which is the index of the images.
function Build-PackageFolder([string]$Tools) {
    if (Test-Path $package) { Remove-Item $package -Recurse -Force }
    New-Item $package -ItemType Directory | Out-Null
    Copy-Item (Join-Path $packaging 'Images') $package -Recurse

    $config = Join-Path $artifacts 'priconfig.xml'
    Invoke-Tool "$Tools/makepri.exe" 'createconfig', '/cf', $config, '/dq', 'en', '/o'
    # Without this makepri would put every scale and language into a file of its own.
    $xml = [xml][IO.File]::ReadAllText($config)
    $xml.SelectNodes('//packaging') | ForEach-Object { [void]$_.ParentNode.RemoveChild($_) }
    $xml.Save($config)
    Invoke-Tool "$Tools/makepri.exe" 'new', '/pr', $package, '/cf', $config, '/in', 'Sleeplipse', '/of', (Join-Path $package 'resources.pri'), '/o'
    Remove-Item $config

    Copy-Item (Join-Path $artifacts 'Sleeplipse.exe') $package
    Write-Manifest
}

Build-Exe
if ($Msix -or $Register) {
    $tools = Get-ToolsPath
    Build-PackageFolder $tools
    if ($Msix) { Invoke-Tool "$tools/makeappx.exe" 'pack', '/d', $package, '/p', (Join-Path $artifacts 'Sleeplipse.msix'), '/o' }
    if ($Register) {
        # The Appx commands do not work in every version of PowerShell 7, but they do in the one built into Windows.
        Invoke-Tool powershell.exe '-NoProfile', '-Command', "Add-AppxPackage -Register '$(Join-Path $package 'AppxManifest.xml')' -ErrorAction Stop"
    }
}
Get-ChildItem $artifacts -File | Select-Object Name, Length
