# Compiles native/DruToTaskbarTap/DruToTaskbarTap.cpp -> native/DruToTaskbarTap/bin/x64/DruToTaskbarTap.dll
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$srcDir = Join-Path $root "native\DruToTaskbarTap"
$outDir = Join-Path $srcDir "bin\x64"
New-Item -ItemType Directory -Force $outDir | Out-Null

# Locate vcvars64.bat via vswhere or standard VS 2022 paths
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vcvars = $null
if (Test-Path $vswhere) {
    $vsPath = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
    if ($vsPath) {
        $cand = Join-Path $vsPath "VC\Auxiliary\Build\vcvars64.bat"
        if (Test-Path $cand) { $vcvars = $cand }
    }
}
if (-not $vcvars) {
    $fallbacks = @(
        "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat",
        "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\VC\Auxiliary\Build\vcvars64.bat",
        "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat"
    )
    $vcvars = $fallbacks | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $vcvars) { throw "Visual Studio C++ x64 build tools (vcvars64.bat) not found." }

$cpp = Join-Path $srcDir "DruToTaskbarTap.cpp"
$def = Join-Path $srcDir "DruToTaskbarTap.def"
$dll = Join-Path $outDir "DruToTaskbarTap.dll"
$obj = Join-Path $outDir "DruToTaskbarTap.obj"

if ((Test-Path $dll) -and ((Get-Item $dll).LastWriteTimeUtc -ge (Get-Item $cpp).LastWriteTimeUtc) -and ((Get-Item $dll).LastWriteTimeUtc -ge (Get-Item $def).LastWriteTimeUtc)) {
    Write-Host "DruToTaskbarTap.dll is already up to date." -ForegroundColor Green
    Get-Item $dll | Select-Object FullName, Length
    exit 0
}

Write-Host "Building DruToTaskbarTap.dll with $vcvars ..." -ForegroundColor Cyan
$cmd = "`"$vcvars`" >nul && cl.exe /nologo /std:c++20 /O2 /MT /EHsc /W3 /LD `"$cpp`" /Fo:`"$obj`" /Fe:`"$dll`" /link /DEF:`"$def`" ole32.lib oleaut32.lib user32.lib runtimeobject.lib"
cmd.exe /c $cmd
if ($LASTEXITCODE -ne 0) { throw "DruToTaskbarTap.dll compilation failed with exit code $LASTEXITCODE" }

# Clean intermediate obj/exp/lib
Remove-Item (Join-Path $outDir "*.obj"), (Join-Path $outDir "*.exp"), (Join-Path $outDir "*.lib") -ErrorAction SilentlyContinue
Get-Item $dll | Select-Object FullName, Length
