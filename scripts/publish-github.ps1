#Requires -Version 5.1
<#
.SYNOPSIS
    登录 GitHub（如果需要）、创建仓库、推送代码，并把打包好的压缩包发布成 Release。

.DESCRIPTION
    在仓库根目录双击 发布到GitHub.cmd，或者直接运行：

        powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-github.ps1

    只有 GitHub 登录这一步需要交互，其余全自动。
    凭据由 GitHub CLI 保存在 Windows 凭据管理器里，本脚本不会把令牌写进任何文件。
#>
[CmdletBinding()]
param(
    [string]$RepoName = 'PyramidsTeamShare',
    [string]$Tag = 'v1.0.0',
    [string]$GhPath = ''
)

# 这里的原生程序用退出码报告错误，所以统一看 $LASTEXITCODE，
# 不让 stderr 直接把整个脚本打断。
$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'

$root = Split-Path -Parent $PSScriptRoot

# gh 是 Go 程序，不会读取 Windows 的代理设置。在只能通过代理访问 github.com 的
# 网络环境里，必须由我们自己把代理告诉它。
try {
    $ie = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings' -ErrorAction SilentlyContinue
    if ($ie -and $ie.ProxyEnable -eq 1 -and $ie.ProxyServer) {
        $proxy = "$($ie.ProxyServer)".Trim()
        if ($proxy -notmatch '^[a-z]+://') { $proxy = "http://$proxy" }
        if (-not $env:HTTPS_PROXY) { $env:HTTPS_PROXY = $proxy }
        if (-not $env:HTTP_PROXY) { $env:HTTP_PROXY = $proxy }
        Write-Host "使用系统代理: $proxy" -ForegroundColor DarkGray
    }
}
catch { }

function Resolve-Gh {
    param([string]$Explicit)

    if ($Explicit) {
        if (Test-Path $Explicit) { return $Explicit }
        throw "在 '$Explicit' 找不到 gh。"
    }

    $cmd = Get-Command gh -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    foreach ($c in @('F:\MOD\toolchain\gh\bin\gh.exe', 'C:\Program Files\GitHub CLI\gh.exe')) {
        if (Test-Path $c) { return $c }
    }

    throw '找不到 GitHub CLI（gh）。请从 https://cli.github.com/ 安装，或用 -GhPath 指定路径。'
}

function Resolve-Git {
    $cmd = Get-Command git -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    foreach ($c in @('F:\MOD\toolchain\git\bin\git.exe', 'C:\Program Files\Git\cmd\git.exe')) {
        if (Test-Path $c) { return $c }
    }
    throw '找不到 git。请安装 Git for Windows。'
}

function Test-GhAuthed {
    & $script:gh auth status 2>&1 | Out-Null
    return ($LASTEXITCODE -eq 0)
}

$gh = Resolve-Gh -Explicit $GhPath
$script:gh = $gh
$git = Resolve-Git
$zip = Join-Path $root "dist\PyramidsTeamShare-$($Tag.TrimStart('v')).zip"

Write-Host ''
Write-Host "仓库目录   : $root"
Write-Host "发布包     : $zip"
Write-Host ''

# ------------------------------------------------------------------ 登录 ---
if (-not (Test-GhAuthed)) {
    Write-Host '第 1/3 步  正在登录 GitHub...' -ForegroundColor Cyan
    Write-Host '          依次选择：GitHub.com -> HTTPS -> Login with a web browser' -ForegroundColor DarkGray
    & $gh auth login --hostname github.com --git-protocol https --web
    if (-not (Test-GhAuthed)) {
        throw 'GitHub 登录没有完成。'
    }
}

$login = (& $gh api user --jq '.login' 2>&1 | Out-String).Trim()
if (-not $login -or $login -match '\s') {
    throw "读不到 GitHub 账号名（拿到的是：'$login'）。"
}
Write-Host "第 1/3 步  已登录为 $login" -ForegroundColor Green

& $gh auth setup-git 2>&1 | Out-Null

# ------------------------------------------------------------------ 仓库 ---
Write-Host "第 2/3 步  正在把代码发布到 $login/$RepoName" -ForegroundColor Cyan

if (-not (Test-Path $zip)) {
    Write-Host '          发布包不存在，先构建一个...'
    & (Join-Path $PSScriptRoot 'package.ps1')
}

Push-Location $root
try {
    & $gh repo view "$login/$RepoName" 2>&1 | Out-Null
    if ($LASTEXITCODE -eq 0) {
        Write-Host '          仓库已存在，推送最新的提交'
        & $git remote remove origin 2>&1 | Out-Null
        & $git remote add origin "https://github.com/$login/$RepoName.git" 2>&1 | Out-Null
        & $git push -u origin main
        if ($LASTEXITCODE -ne 0) { throw "git push 失败（退出码 $LASTEXITCODE）。" }
    }
    else {
        & $gh repo create $RepoName --public --source . --remote origin --push `
            --description "How They Built the Pyramids 的 BepInEx 插件：砖块集市的个人升级改为全队共享。"
        if ($LASTEXITCODE -ne 0) { throw "gh repo create 失败（退出码 $LASTEXITCODE）。" }
    }
}
finally { Pop-Location }

# ------------------------------------------------------------------ 发布 ---
Write-Host "第 3/3 步  正在发布 Release $Tag" -ForegroundColor Cyan

$repoUrl = "https://github.com/$login/$RepoName"
$notesFile = Join-Path $env:TEMP 'pyramids-release-notes.md'
@'
把砖块集市里的五种个人升级（莎草扇、黏土桶、长臂、健身器材、多手）改为对全队生效。

**只有主机需要装这个 mod。** 客机什么都不用装 —— 等级通过游戏自带的 SyncVar 复制下发。

下载下面的压缩包，解压到游戏根目录（`Pyramid.exe` 所在位置）后启动游戏即可。包内已包含 BepInEx。

配置和详细说明见 README。
'@ | Set-Content $notesFile -Encoding UTF8

& $gh release view $Tag --repo "$login/$RepoName" 2>&1 | Out-Null
if ($LASTEXITCODE -eq 0) {
    & $gh release upload $Tag $zip --repo "$login/$RepoName" --clobber
}
else {
    & $gh release create $Tag $zip --repo "$login/$RepoName" --title "Pyramids Team Share $Tag" --notes-file $notesFile
}

Write-Host ''
Write-Host '完成。' -ForegroundColor Green
Write-Host "  仓库   : $repoUrl"
Write-Host "  发布   : $repoUrl/releases/tag/$Tag"
Write-Host ''
