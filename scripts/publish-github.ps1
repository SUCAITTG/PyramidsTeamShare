#Requires -Version 5.1
<#
.SYNOPSIS
    Signs in to GitHub (if needed), creates the repository, pushes the code, and
    publishes the release with the packaged zip.

.DESCRIPTION
    Double-click 发布到GitHub.cmd in the repository folder, or run:

        powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-github.ps1

    Only the GitHub sign-in is interactive. Everything else is automatic.
    Credentials are stored by the GitHub CLI in the Windows credential store;
    this script never writes a token to a file.
#>
[CmdletBinding()]
param(
    [string]$RepoName = 'PyramidsTeamShare',
    [string]$Tag = 'v1.0.0',
    [string]$GhPath = ''
)

# Native tools deliberately report errors through exit codes here, so we check
# $LASTEXITCODE instead of letting stderr abort the run.
$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'

$root = Split-Path -Parent $PSScriptRoot

# gh is a Go program: it ignores the Windows proxy settings, so on networks where
# github.com is only reachable through a proxy we have to point it there ourselves.
try {
    $ie = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings' -ErrorAction SilentlyContinue
    if ($ie -and $ie.ProxyEnable -eq 1 -and $ie.ProxyServer) {
        $proxy = "$($ie.ProxyServer)".Trim()
        if ($proxy -notmatch '^[a-z]+://') { $proxy = "http://$proxy" }
        if (-not $env:HTTPS_PROXY) { $env:HTTPS_PROXY = $proxy }
        if (-not $env:HTTP_PROXY) { $env:HTTP_PROXY = $proxy }
        Write-Host "using the system proxy: $proxy" -ForegroundColor DarkGray
    }
}
catch { }

function Resolve-Gh {
    param([string]$Explicit)

    if ($Explicit) {
        if (Test-Path $Explicit) { return $Explicit }
        throw "gh not found at '$Explicit'."
    }

    $cmd = Get-Command gh -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    foreach ($c in @('F:\MOD\toolchain\gh\bin\gh.exe', 'C:\Program Files\GitHub CLI\gh.exe')) {
        if (Test-Path $c) { return $c }
    }

    throw 'GitHub CLI (gh) not found. Install it from https://cli.github.com/ or pass -GhPath.'
}

function Resolve-Git {
    $cmd = Get-Command git -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    foreach ($c in @('F:\MOD\toolchain\git\bin\git.exe', 'C:\Program Files\Git\cmd\git.exe')) {
        if (Test-Path $c) { return $c }
    }
    throw 'git not found. Install Git for Windows.'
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
Write-Host "repository folder : $root"
Write-Host "release package   : $zip"
Write-Host ''

# --------------------------------------------------------------- sign in ---
if (-not (Test-GhAuthed)) {
    Write-Host 'Step 1/3  Signing in to GitHub...' -ForegroundColor Cyan
    Write-Host '          Choose: GitHub.com -> HTTPS -> Login with a web browser' -ForegroundColor DarkGray
    & $gh auth login --hostname github.com --git-protocol https --web
    if (-not (Test-GhAuthed)) {
        throw 'GitHub sign-in did not complete.'
    }
}

$login = (& $gh api user --jq '.login' 2>&1 | Out-String).Trim()
if (-not $login -or $login -match '\s') {
    throw "Could not read the GitHub account name (got: '$login')."
}
Write-Host "Step 1/3  Signed in as $login" -ForegroundColor Green

& $gh auth setup-git 2>&1 | Out-Null

# ------------------------------------------------------------- repository ---
Write-Host "Step 2/3  Publishing code to $login/$RepoName" -ForegroundColor Cyan

if (-not (Test-Path $zip)) {
    Write-Host '          release package missing, building it first...'
    & (Join-Path $PSScriptRoot 'package.ps1')
}

Push-Location $root
try {
    & $gh repo view "$login/$RepoName" 2>&1 | Out-Null
    if ($LASTEXITCODE -eq 0) {
        Write-Host '          repository already exists, pushing the latest commit'
        & $git remote remove origin 2>&1 | Out-Null
        & $git remote add origin "https://github.com/$login/$RepoName.git" 2>&1 | Out-Null
        & $git push -u origin main
        if ($LASTEXITCODE -ne 0) { throw "git push failed (exit $LASTEXITCODE)." }
    }
    else {
        & $gh repo create $RepoName --public --source . --remote origin --push `
            --description "BepInEx mod for How They Built the Pyramids: the Bazaar's personal upgrades apply to the whole crew."
        if ($LASTEXITCODE -ne 0) { throw "gh repo create failed (exit $LASTEXITCODE)." }
    }
}
finally { Pop-Location }

# ---------------------------------------------------------------- release ---
Write-Host "Step 3/3  Publishing release $Tag" -ForegroundColor Cyan

$repoUrl = "https://github.com/$login/$RepoName"
$notesFile = Join-Path $env:TEMP 'pyramids-release-notes.md'
@'
Makes the Brick Bazaar's five personal upgrades (Hand Fan, Clay Bucket, Long Arms, Gym Gear, Extra Hands) apply to the whole crew.

**Only the host needs this mod.** Clients need nothing - the levels reach them through the game's own SyncVar replication.

Download the zip below, extract it into the game folder (next to `Pyramid.exe`) and start the game. BepInEx is included.

See the README for configuration and details.
'@ | Set-Content $notesFile -Encoding UTF8

& $gh release view $Tag --repo "$login/$RepoName" 2>&1 | Out-Null
if ($LASTEXITCODE -eq 0) {
    & $gh release upload $Tag $zip --repo "$login/$RepoName" --clobber
}
else {
    & $gh release create $Tag $zip --repo "$login/$RepoName" --title "Pyramids Team Share $Tag" --notes-file $notesFile
}

Write-Host ''
Write-Host 'Done.' -ForegroundColor Green
Write-Host "  repository : $repoUrl"
Write-Host "  release    : $repoUrl/releases/tag/$Tag"
Write-Host ''
