# Build & Package DruTo Smart Assistant (ReadyToRun Binary + Setup.exe + Portable ZIP)
param(
    [string]$Version = "3.1.2"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "=== 0. Compiling Native Windows 11 XAML Taskbar TAP (DruToTaskbarTap.dll) ===" -ForegroundColor Cyan
powershell -ExecutionPolicy Bypass -File .\scripts\build_tap.ps1

Write-Host "=== 1. Publishing DruTo Smart Assistant v$Version (win-x64 ReadyToRun) ===" -ForegroundColor Cyan
Remove-Item -Recurse -Force ".\publish\win-x64" -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force ".\release" | Out-Null

dotnet publish DruToSmartAssistant.csproj -c Release -r win-x64 --self-contained false -p:PublishReadyToRun=true -o .\publish\win-x64

Write-Host "=== 2. Creating Portable ZIP ===" -ForegroundColor Cyan
$zipPath = ".\release\DruToSmartAssistant_Portable_v$Version.zip"
Remove-Item -Force $zipPath -ErrorAction SilentlyContinue
Compress-Archive -Path ".\publish\win-x64\*" -DestinationPath $zipPath -CompressionLevel Optimal
Write-Host "Created: $zipPath" -ForegroundColor Green

Write-Host "=== 3. Compiling Inno Setup Installer (Setup.exe) ===" -ForegroundColor Cyan
$isccCandidates = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($iscc) {
    & $iscc "/DMyAppVersion=$Version" ".\installer\DruToSmartAssistant.iss"
    Write-Host "Setup.exe created in .\release\" -ForegroundColor Green
} else {
    Write-Host "Inno Setup (ISCC.exe) not found! Install via: winget install --id JRSoftware.InnoSetup -e --scope user" -ForegroundColor Yellow
}

Get-ChildItem ".\release" | Select-Object Name, @{N='SizeMB';E={[math]::Round($_.Length / 1MB, 2)}}
