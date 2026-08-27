param(
    [switch]$Aab,
    [switch]$Apk
)

$ErrorActionPreference = "Stop"
$projectPath = Resolve-Path (Join-Path $PSScriptRoot "..")

function Find-UnityEditor {
    $roots = @(
        "$env:ProgramFiles\Unity\Hub\Editor",
        "${env:ProgramFiles(x86)}\Unity\Hub\Editor",
        "$env:LOCALAPPDATA\Programs\Unity\Hub\Editor"
    )

    foreach ($root in $roots) {
        if (-not (Test-Path $root)) { continue }
        $editors = Get-ChildItem $root -Directory | Sort-Object Name -Descending
        foreach ($dir in $editors) {
            $exe = Join-Path $dir.FullName "Editor\Unity.exe"
            if (Test-Path $exe) { return $exe }
        }
    }

    $cmd = Get-Command Unity.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    return $null
}

if (-not $Aab -and -not $Apk) { $Aab = $true }

$unity = Find-UnityEditor
if (-not $unity) {
    Write-Error "Unity Editor not found. Install Unity 6/2022.3 with Android Build Support via Unity Hub, then re-run."
}

$method = if ($Aab) { "TapTheFrog.Editor.CommandLineBuild.BuildAndroidAab" } else { "TapTheFrog.Editor.CommandLineBuild.BuildAndroidApk" }
$log = Join-Path $projectPath "Builds\android-build.log"
New-Item -ItemType Directory -Force -Path (Join-Path $projectPath "Builds") | Out-Null

Write-Host "Unity: $unity"
Write-Host "Project: $projectPath"
Write-Host "Method: $method"

& $unity `
    -quit -batchmode -nographics `
    -projectPath $projectPath `
    -executeMethod $method `
    -logFile $log

if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed. See log: $log"
}

Write-Host "Build finished. Check Builds/Android/ and $log"
