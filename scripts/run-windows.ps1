# Build (optional) and launch the Windows standalone player from Cursor / terminal.
# Usage:
#   .\scripts\run-windows.ps1              # rebuild then run
#   .\scripts\run-windows.ps1 -NoBuild     # run existing exe only
#   .\scripts\run-windows.ps1 -BuildOnly

param(
    [switch]$NoBuild,
    [switch]$BuildOnly
)

$ErrorActionPreference = "Stop"
$proj = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $proj "Builds\Windows\TapTheFrog.exe"
$log = Join-Path $proj "Builds\Windows\unity-build.log"
$unity = "C:\Program Files\Unity\Hub\Editor\6000.5.9f1\Editor\Unity.exe"

if (-not (Test-Path $unity)) {
    throw "Unity 6000.5.9f1 not found at: $unity"
}

function Assert-NoEditorLock {
    $lock = Join-Path $proj "Temp\UnityLockfile"
    if (Test-Path $lock) {
        throw @"
Unity Editor has this project open (Temp\UnityLockfile).
Close Unity Editor, then run again — batch builds cannot share the project.
"@
    }
}

if (-not $NoBuild) {
    Assert-NoEditorLock
    New-Item -ItemType Directory -Force -Path (Split-Path $exe) | Out-Null
    Write-Host "Building Windows player..." -ForegroundColor Cyan
    $p = Start-Process -FilePath $unity -ArgumentList @(
        "-batchmode", "-quit", "-nographics",
        "-projectPath", $proj,
        "-executeMethod", "TapTheFrog.Editor.DevPlayBuild.BuildWindowsDevBatch",
        "-logFile", $log
    ) -PassThru -Wait
    if ($p.ExitCode -ne 0) {
        if (Test-Path $log) { Get-Content $log -Tail 40 }
        throw "Unity build failed (exit $($p.ExitCode)). See $log"
    }
    if (-not (Test-Path $exe)) {
        throw "Build finished but exe missing: $exe"
    }
    Write-Host "Build OK: $exe" -ForegroundColor Green
}

if ($BuildOnly) { return }

if (-not (Test-Path $exe)) {
    throw "Missing $exe — run without -NoBuild first."
}

Get-Process TapTheFrog -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Process $exe -WorkingDirectory (Split-Path $exe)
Write-Host "Launched TapTheFrog.exe" -ForegroundColor Green
