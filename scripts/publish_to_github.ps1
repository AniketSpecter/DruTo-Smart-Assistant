# One-Click Public GitHub Repo + v3.0.0 Release Publisher (Uploads Setup.exe & Portable ZIP)
param(
    [string]$RepoName = "DruTo-Smart-Assistant",
    [string]$Tag = "v3.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

# 1. Verify GitHub CLI authentication (opens browser login if token expired)
gh auth status 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host "GitHub CLI needs fresh authentication. Opening browser sign-in..." -ForegroundColor Cyan
    gh auth login -h github.com -p https -w -s workflow
}

# 2. Create public repository & push main branch if remote doesn't exist
$hasOrigin = (git remote) -contains "origin"
if (-not $hasOrigin) {
    Write-Host "Creating public GitHub repository '$RepoName' and pushing code..." -ForegroundColor Cyan
    gh repo create $RepoName --public --source=. --remote=origin --description "DruTo Smart Assistant — Windows 11 Fluent Taskbar Weather, Internet Telemetry, Gaming Mode HUD, DDC/CI Display & Dynamic RGB Suite by Aniket" --push
} else {
    Write-Host "Pushing latest commits to origin/main..." -ForegroundColor Cyan
    git push -u origin main
}

# 3. Publish GitHub Release with Setup.exe + Portable ZIP + Patch Notes
$setupExe = ".\release\DruToSmartAssistant_Setup_$Tag.exe"
$portableZip = ".\release\DruToSmartAssistant_Portable_$Tag.zip"

if (-not (Test-Path $setupExe)) {
    powershell -ExecutionPolicy Bypass -File .\scripts\build_release.ps1 -Version ($Tag.TrimStart('v'))
}

Write-Host "Publishing GitHub Release $Tag with Setup.exe & Portable ZIP..." -ForegroundColor Green
gh release create $Tag $setupExe $portableZip --title "DruTo Smart Assistant $Tag" --notes-file ".\CHANGELOG.md" --latest

Write-Host "DONE! Your public repo and release are live on GitHub!" -ForegroundColor Green
gh repo view --web
