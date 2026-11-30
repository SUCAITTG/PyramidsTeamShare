#Requires -Version 5.1
<#
.SYNOPSIS
    构建 mod 并组装发布压缩包（BepInEx + 插件 + 安装说明）。

.OUTPUTS
    dist\PyramidsTeamShare-<版本>.zip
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

# ------------------------------------------------------------------ 版本号 ---
$csproj = Join-Path $root 'src\PyramidsTeamShare\PyramidsTeamShare.csproj'
$version = ([xml](Get-Content $csproj -Raw)).Project.PropertyGroup.Version
if (-not $version) { throw "无法从 $csproj 读取 <Version>。" }
Write-Host "版本号: $version"

# -------------------------------------------------------------------- 构建 ---
& (Join-Path $PSScriptRoot 'build.ps1') -GameDir $GameDir -DotnetPath $DotnetPath
if (-not $?) { throw '构建失败。' }

$dll = Join-Path $root 'src\PyramidsTeamShare\bin\Release\PyramidsTeamShare.dll'
if (-not (Test-Path $dll)) { throw "找不到构建产物：$dll" }

# ------------------------------------------------------------------ BepInEx ---
New-Item -ItemType Directory -Force -Path $cache | Out-Null
$bepInExZip = Join-Path $cache "BepInEx_win_x64_$BepInExVersion.zip"
if (-not (Test-Path $bepInExZip)) {
    $url = "https://github.com/BepInEx/BepInEx/releases/download/v$BepInExVersion/BepInEx_win_x64_$BepInExVersion.zip"
    Write-Host "正在下载 $url"
    Invoke-WebRequest $url -OutFile $bepInExZip -UseBasicParsing
}

# -------------------------------------------------------------------- 装配 ---
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::ExtractToDirectory($bepInExZip, $stage)

New-Item -ItemType Directory -Force -Path (Join-Path $stage 'BepInEx\plugins') | Out-Null
Copy-Item $dll (Join-Path $stage 'BepInEx\plugins') -Force

Get-ChildItem (Join-Path $root 'packaging') -File | ForEach-Object {
    Copy-Item $_.FullName $stage -Force
}

# 转成带 BOM 的 UTF-8，记事本打开中文说明才不会乱码
foreach ($txt in Get-ChildItem $stage -Filter '*.txt' -File) {
    $body = Get-Content $txt.FullName -Encoding UTF8 -Raw
    [System.IO.File]::WriteAllText($txt.FullName, $body, (New-Object System.Text.UTF8Encoding($true)))
}

# ------------------------------------------------------------------ 打包 ---
$zipPath = Join-Path $root "dist\PyramidsTeamShare-$version.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path (Get-ChildItem $stage -Force).FullName -DestinationPath $zipPath -CompressionLevel Optimal

$hash = (Get-FileHash $zipPath -Algorithm SHA256).Hash
$size = [math]::Round((Get-Item $zipPath).Length / 1KB, 1)

Write-Host ''
Write-Host "发布包  : $zipPath"
Write-Host "大小    : $size KB"
Write-Host "sha256  : $hash"
