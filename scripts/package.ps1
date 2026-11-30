#Requires -Version 5.1
<#
.SYNOPSIS
    Builds the mod and assembles the release archive (BepInEx + plugin + install notes).

.OUTPUTS
    dist\PyramidsTeamShare-<version>.zip
#>
[CmdletBinding()]
param(
    [string]$GameDir = '',
    [string]$BepInExVersion = '5.4.23.5',
    [string]$DotnetPath = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$cache = Join-Path $root '.cache'
$stage = Join-Path $root 'dist\stage'

# ---------------------------------------------------------------- version ---
$csproj = Join-Path $root 'src\PyramidsTeamShare\PyramidsTeamShare.csproj'
$version = ([xml](Get-Content $csproj -Raw)).Project.PropertyGroup.Version
if (-not $version) { throw "Could not read <Version> from $csproj." }
Write-Host "version: $version"

# ------------------------------------------------------------------ build ---
& (Join-Path $PSScriptRoot 'build.ps1') -GameDir $GameDir -DotnetPath $DotnetPath
if (-not $?) { throw 'Build failed.' }

$dll = Join-Path $root 'src\PyramidsTeamShare\bin\Release\PyramidsTeamShare.dll'
if (-not (Test-Path $dll)) { throw "Built DLL not found at $dll." }

# ---------------------------------------------------------------- BepInEx ---
New-Item -ItemType Directory -Force -Path $cache | Out-Null
$bepInExZip = Join-Path $cache "BepInEx_win_x64_$BepInExVersion.zip"
if (-not (Test-Path $bepInExZip)) {
    $url = "https://github.com/BepInEx/BepInEx/releases/download/v$BepInExVersion/BepInEx_win_x64_$BepInExVersion.zip"
    Write-Host "downloading $url"
    Invoke-WebRequest $url -OutFile $bepInExZip -UseBasicParsing
}

# ---------------------------------------------------------------- staging ---
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::ExtractToDirectory($bepInExZip, $stage)

New-Item -ItemType Directory -Force -Path (Join-Path $stage 'BepInEx\plugins') | Out-Null
Copy-Item $dll (Join-Path $stage 'BepInEx\plugins') -Force

Get-ChildItem (Join-Path $root 'packaging') -File | ForEach-Object {
    Copy-Item $_.FullName $stage -Force
}

# UTF-8 with BOM so Notepad shows the Chinese install notes correctly
foreach ($txt in Get-ChildItem $stage -Filter '*.txt' -File) {
    $body = Get-Content $txt.FullName -Encoding UTF8 -Raw
    [System.IO.File]::WriteAllText($txt.FullName, $body, (New-Object System.Text.UTF8Encoding($true)))
}

# ------------------------------------------------------------------- zip ----
$zipPath = Join-Path $root "dist\PyramidsTeamShare-$version.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path (Get-ChildItem $stage -Force).FullName -DestinationPath $zipPath -CompressionLevel Optimal

$hash = (Get-FileHash $zipPath -Algorithm SHA256).Hash
$size = [math]::Round((Get-Item $zipPath).Length / 1KB, 1)

Write-Host ''
Write-Host "package: $zipPath"
Write-Host "   size: $size KB"
Write-Host " sha256: $hash"
