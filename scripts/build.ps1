#Requires -Version 5.1
<#
.SYNOPSIS
    构建 PyramidsTeamShare，并把生成的 DLL 复制进游戏的 BepInEx/plugins 目录。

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
        if (-not (Test-Path $Explicit)) { throw "在 '$Explicit' 找不到 dotnet。" }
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

    throw '找不到 dotnet。请安装 .NET SDK 8，或用 -DotnetPath 指定路径。'
}

function Resolve-GameDir {
    param([string]$Explicit)

    if ($Explicit) {
        if (-not (Test-Path (Join-Path $Explicit 'Pyramid.exe'))) {
            throw "在 '$Explicit' 里找不到 Pyramid.exe。"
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

    throw '找不到游戏目录。请用 -GameDir "X:\...\How They Built the Pyramids" 指定。'
}

$dotnet = Resolve-DotnetPath -Explicit $DotnetPath
$game = Resolve-GameDir -Explicit $GameDir
$project = Join-Path $root 'src\PyramidsTeamShare\PyramidsTeamShare.csproj'

if (-not (Test-Path (Join-Path $game 'BepInEx\core\BepInEx.dll'))) {
    Write-Warning "在 '$game' 里没有找到 BepInEx。构建仍然会成功，但在装好 BepInEx 之前插件不会被加载。"
}

Write-Host "dotnet  : $dotnet"
Write-Host "游戏目录 : $game"

& $dotnet build $project -c $Configuration "-p:GameDir=$game"
if ($LASTEXITCODE -ne 0) { throw "构建失败（退出码 $LASTEXITCODE）。" }

Write-Host '构建成功。'
