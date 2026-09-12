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

$cmakeDir = Join-Path $sdk "cmake\3.22.1"
if ($sdk -and -not (Test-Path $cmakeDir)) {
    Write-Host "CMake 3.22.1 missing — installing via sdkmanager..." -ForegroundColor Yellow
    $sdkmanager = Join-Path $sdk "cmdline-tools\latest\bin\sdkmanager.bat"
    if (Test-Path $sdkmanager) {
        $yes = ("y`n" * 20)
        $yes | & $sdkmanager --sdk_root=$sdk "cmake;3.22.1" 2>&1 | Out-Null
    }
    if (-not (Test-Path $cmakeDir)) {
        Write-Error "CMake 3.22.1 required. Run: .\scripts\install-android-sdk.ps1"
    }
    Write-Host "CMake installed: $cmakeDir" -ForegroundColor Green
}

if ($sdk -and $jdk) {
    . (Join-Path $PSScriptRoot "android-sdk-utils.ps1")
    Ensure-UnityCmdlineTools -SdkRoot $sdk -JdkHome $jdk
}

# Windows MAX_PATH (260) breaks ninja when GRADLE_USER_HOME is under a long sandbox path.
$gradleHome = "C:\.tapthefrog-gradle"
if (-not (Test-Path $gradleHome)) {
    New-Item -ItemType Directory -Force -Path $gradleHome | Out-Null
}
$env:GRADLE_USER_HOME = $gradleHome
Write-Host "GRADLE_USER_HOME: $gradleHome"

$method = if ($Aab) { "TapTheFrog.Editor.CommandLineBuild.BuildAndroidAab" } else { "TapTheFrog.Editor.CommandLineBuild.BuildAndroidApk" }
$log = Join-Path $projectPath "Builds\android-build.log"
New-Item -ItemType Directory -Force -Path (Join-Path $projectPath "Builds") | Out-Null

$lockFile = Join-Path $projectPath "Temp\UnityLockfile"
if (Get-Process Unity -ErrorAction SilentlyContinue) {
    Write-Error "Unity Editor is already running. Close Unity Hub and the Tap the Frog project window, then re-run."
}
if (Test-Path $lockFile) {
    Write-Error "Project is locked ($lockFile). Close any Unity instance using this project, then re-run."
}

Write-Host "Unity: $unity"
Write-Host "Project: $projectPath"
Write-Host "Method: $method"

$unityArgs = @(
    "-quit", "-batchmode", "-nographics",
    "-projectPath", $projectPath,
    "-executeMethod", $method,
    "-logFile", $log
)
$proc = Start-Process -FilePath $unity -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow
if ($proc.ExitCode -ne 0) {
    Write-Error "Build failed (exit $($proc.ExitCode)). See log: $log"
}

Write-Host "Build finished. Check Builds/Android/ and $log"
