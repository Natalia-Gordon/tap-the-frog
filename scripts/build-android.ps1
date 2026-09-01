param(
    [switch]$Aab,
    [switch]$Apk
)

$ErrorActionPreference = "Stop"
$projectPath = Resolve-Path (Join-Path $PSScriptRoot "..")
$envFile = Join-Path $projectPath "tools\android-sdk.env"
if (Test-Path $envFile) {
    Write-Host "Loading $envFile"
    . $envFile
}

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

function Find-AndroidJdk {
    $candidates = @(
        $env:TAPTHEFROG_ANDROID_JDK,
        $env:JAVA_HOME,
        (Join-Path $projectPath "tools\openjdk-17"),
        (Join-Path (Split-Path $unity -Parent) "Data\PlaybackEngines\AndroidPlayer\OpenJDK")
    )
    foreach ($jdk in $candidates) {
        if ($jdk -and (Test-Path (Join-Path $jdk "bin\java.exe"))) { return $jdk }
    }
    $pattern = "$env:ProgramFiles\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK"
    $dirs = Get-Item $pattern -ErrorAction SilentlyContinue
    foreach ($d in @($dirs)) {
        $java = Join-Path $d.FullName "bin\java.exe"
        if (Test-Path $java) { return $d.FullName }
    }
    return $null
}

$jdk = Find-AndroidJdk
if ($jdk) {
    $env:JAVA_HOME = $jdk
    $env:Path = "$jdk\bin;$env:Path"
    Write-Host "JAVA_HOME: $jdk"
} else {
    Write-Warning "OpenJDK not found. Run: .\scripts\install-android-sdk.ps1"
}

$sdk = $env:TAPTHEFROG_ANDROID_SDK
if (-not $sdk) { $sdk = $env:ANDROID_SDK_ROOT }
if (-not $sdk) { $sdk = Join-Path $env:LOCALAPPDATA "Android\Sdk" }
if (Test-Path $sdk) {
    $env:ANDROID_HOME = $sdk
    $env:ANDROID_SDK_ROOT = $sdk
    $env:TAPTHEFROG_ANDROID_SDK = $sdk
    Write-Host "ANDROID_SDK: $sdk"
} else {
    Write-Warning "Android SDK not found. Run: .\scripts\install-android-sdk.ps1"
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
