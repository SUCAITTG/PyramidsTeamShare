#Requires -Version 5.1
<#
.SYNOPSIS
    Builds PyramidsTeamShare and copies it into the game's BepInEx/plugins folder.

.EXAMPLE
    .\scripts\build.ps1

.EXAMPLE
    .\scripts\build.ps1 -GameDir 'D:\Steam\steamapps\common\How They Built the Pyramids'
#>
[CmdletBinding()]
param(
    [string]$GameDir = '',
    [string]$Configuration = 'Release',
    [string]$DotnetPath = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

function Resolve-DotnetPath {
    param([string]$Explicit)

    if ($Explicit) {
        if (-not (Test-Path $Explicit)) { throw "dotnet not found at '$Explicit'." }
        return $Explicit
    }

    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    $candidates = @(
        (Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'dotnet\dotnet.exe'),
        (Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe')
    )
    foreach ($c in $candidates) {
        if ($c -and (Test-Path $c)) { return $c }
    }

    throw 'dotnet not found. Install the .NET SDK 8, or pass -DotnetPath.'
}

function Resolve-GameDir {
    param([string]$Explicit)

    if ($Explicit) {
        if (-not (Test-Path (Join-Path $Explicit 'Pyramid.exe'))) {
            throw "Pyramid.exe not found in '$Explicit'."
        }
        return (Resolve-Path $Explicit).Path
    }

    $libraries = @(
        (Join-Path ${env:ProgramFiles(x86)} 'Steam\steamapps\common'),
        (Join-Path $env:ProgramFiles 'Steam\steamapps\common'),
        'C:\Steam\steamapps\common',
        'D:\Steam\steamapps\common',
        'E:\Steam\steamapps\common',
        'F:\Steam\steamapps\common'
    )
    foreach ($lib in $libraries) {
        $candidate = Join-Path $lib 'How They Built the Pyramids'
        if (Test-Path (Join-Path $candidate 'Pyramid.exe')) { return $candidate }
    }

    throw 'Game folder not found. Pass -GameDir "X:\...\How They Built the Pyramids".'
}

$dotnet = Resolve-DotnetPath -Explicit $DotnetPath
$game = Resolve-GameDir -Explicit $GameDir
$project = Join-Path $root 'src\PyramidsTeamShare\PyramidsTeamShare.csproj'

if (-not (Test-Path (Join-Path $game 'BepInEx\core\BepInEx.dll'))) {
    Write-Warning "BepInEx was not found in '$game'. The build will succeed but the plugin won't load until BepInEx is installed."
}

Write-Host "dotnet : $dotnet"
Write-Host "game   : $game"

& $dotnet build $project -c $Configuration "-p:GameDir=$game"
if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)." }

Write-Host 'Build OK.'
