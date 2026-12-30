# Helper script to launch OpenRGB headless SDK server (port 6742) and AniketTools v2.2
param(
    [int]$Port = 6742,
    [switch]$LaunchAniketTools
)

$candidates = @(
    "C:\Program Files\OpenRGB\OpenRGB.exe",
    "C:\Program Files\OpenRGB\OpenRGB Windows 64-bit\OpenRGB.exe",
    "$env:LOCALAPPDATA\Programs\OpenRGB\OpenRGB.exe"
)

$exe = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $exe) {
    $winget = Join-Path $env:LOCALAPPDATA "Microsoft\WinGet\Packages"
    if (Test-Path $winget) {
        $exe = Get-ChildItem $winget -Recurse -Filter "OpenRGB.exe" -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
    }
}

if (-not $exe) {
    Write-Host "OpenRGB.exe not found! Install it via: winget install --id OpenRGB.OpenRGB -e" -ForegroundColor Yellow
    exit 1
}

Write-Host "Starting OpenRGB SDK server on 127.0.0.1:$Port ($exe)..." -ForegroundColor Cyan
Start-Process -FilePath $exe -ArgumentList "--server --server-port $Port --startminimized" -WorkingDirectory (Split-Path $exe)

if ($LaunchAniketTools) {
    $appExe = Join-Path $PSScriptRoot "..\bin\Release\net8.0-windows10.0.19041.0\AniketTools.exe"
    if (Test-Path $appExe) {
        Start-Sleep -Seconds 2
        Start-Process -FilePath $appExe
    }
}
