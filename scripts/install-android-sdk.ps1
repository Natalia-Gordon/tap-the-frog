# Installs Android SDK (+ OpenJDK 17) for Unity Android builds.
# Output: %LOCALAPPDATA%\Android\Sdk  and  tools\openjdk-17

param(
    [string]$SdkRoot = (Join-Path $env:LOCALAPPDATA "Android\Sdk"),
    [string]$JdkRoot = (Join-Path $PSScriptRoot "..\tools\openjdk-17")
)

$ErrorActionPreference = "Stop"
$toolsDir = Join-Path $PSScriptRoot "..\tools" | Resolve-Path -ErrorAction SilentlyContinue
if (-not $toolsDir) {
    $toolsDir = Join-Path (Split-Path $PSScriptRoot -Parent) "tools"
    New-Item -ItemType Directory -Force -Path $toolsDir | Out-Null
}

$resolvedJdk = Resolve-Path $JdkRoot -ErrorAction SilentlyContinue
if ($resolvedJdk) { $JdkRoot = $resolvedJdk.Path } else { $JdkRoot = Join-Path $toolsDir "openjdk-17" }

function Ensure-Jdk {
    $java = Join-Path $JdkRoot "bin\java.exe"
    if (Test-Path $java) {
        Write-Host "JDK OK: $JdkRoot"
        return $JdkRoot
    }

    $zip = Join-Path $toolsDir "microsoft-jdk-17.zip"
    $url = "https://aka.ms/download-jdk/microsoft-jdk-17.0.16-windows-x64.zip"
    Write-Host "Downloading OpenJDK 17..."
    curl.exe -L --retry 3 -o $zip $url
    if (-not (Test-Path $zip) -or (Get-Item $zip).Length -lt 1MB) {
        throw "JDK download failed: $zip"
    }

    $extract = Join-Path $toolsDir "_jdk_extract"
    if (Test-Path $extract) { Remove-Item $extract -Recurse -Force }
    Expand-Archive -Path $zip -DestinationPath $extract -Force
    $inner = Get-ChildItem $extract -Directory | Select-Object -First 1
    if (-not $inner) { throw "JDK zip empty" }
    if (Test-Path $JdkRoot) { Remove-Item $JdkRoot -Recurse -Force }
    Move-Item $inner.FullName $JdkRoot
    Remove-Item $extract -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "JDK installed: $JdkRoot"
    return $JdkRoot
}

function Ensure-AndroidSdk([string]$jdk) {
    $env:JAVA_HOME = $jdk
    $env:Path = "$jdk\bin;$env:Path"

    New-Item -ItemType Directory -Force -Path $SdkRoot | Out-Null
    $cmdlineDir = Join-Path $SdkRoot "cmdline-tools"
    $cmdlineLatest = Join-Path $cmdlineDir "latest\bin\sdkmanager.bat"
    if (-not (Test-Path $cmdlineLatest)) {
        $bootstrap = Get-ChildItem $cmdlineDir -Directory -Filter "latest-*" -ErrorAction SilentlyContinue |
            Sort-Object Name -Descending | Select-Object -First 1
        if ($bootstrap) {
            $cmdlineLatest = Join-Path $bootstrap.FullName "bin\sdkmanager.bat"
        }
    }
    if (-not (Test-Path $cmdlineLatest)) {
        $zip = Join-Path $toolsDir "commandlinetools-win.zip"
        $url = "https://dl.google.com/android/repository/commandlinetools-win-11076708_latest.zip"
        Write-Host "Downloading Android command-line tools..."
        curl.exe -L --retry 3 -o $zip $url
        if (-not (Test-Path $zip)) { throw "cmdline-tools download failed" }

        $staging = Join-Path $toolsDir "_sdk_cmdline"
        if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
        Expand-Archive -Path $zip -DestinationPath $staging -Force
        $src = Join-Path $staging "cmdline-tools"
        $dest = Join-Path $cmdlineDir "latest"
        New-Item -ItemType Directory -Force -Path $cmdlineDir | Out-Null
        if (Test-Path $dest) {
            try { Remove-Item $dest -Recurse -Force -ErrorAction Stop }
            catch { throw "Cannot replace $dest (close Android Studio / sdkmanager), then re-run." }
        }
        Move-Item $src $dest
        Remove-Item $staging -Recurse -Force -ErrorAction SilentlyContinue
        $cmdlineLatest = Join-Path $dest "bin\sdkmanager.bat"
    }

    Write-Host "Accepting Android SDK licenses..."
    $yes = ("y`n" * 80)
    $yes | & $cmdlineLatest --sdk_root=$SdkRoot --licenses 2>&1 | Out-Null

    Write-Host "Installing SDK packages (platform-tools, API 36, build-tools, NDK, CMake)..."
    $packages = @(
        "platform-tools",
        "platforms;android-36",
        "build-tools;36.0.0",
        "ndk;27.2.12479018",
        "cmake;3.22.1"
    )
    foreach ($pkg in $packages) {
        if ($pkg -eq "platform-tools" -and (Test-Path (Join-Path $SdkRoot "platform-tools"))) {
            Write-Host "  -> $pkg (already installed)"
            continue
        }
        if ($pkg -eq "platforms;android-36" -and (Test-Path (Join-Path $SdkRoot "platforms\android-36"))) {
            Write-Host "  -> $pkg (already installed)"
            continue
        }
        if ($pkg -eq "build-tools;36.0.0" -and (Test-Path (Join-Path $SdkRoot "build-tools\36.0.0"))) {
            Write-Host "  -> $pkg (already installed)"
            continue
        }
        if ($pkg -match "^ndk;" -and (Test-Path (Join-Path $SdkRoot "ndk"))) {
            Write-Host "  -> $pkg (already installed)"
            continue
        }
        if ($pkg -eq "cmake;3.22.1" -and (Test-Path (Join-Path $SdkRoot "cmake\3.22.1"))) {
            Write-Host "  -> $pkg (already installed)"
            continue
        }
        Write-Host "  -> $pkg"
        $yes | & $cmdlineLatest --sdk_root=$SdkRoot $pkg 2>&1 | ForEach-Object {
            $line = "$_"
            if ($line -notmatch "^(Loading|Warning:|Warning )" -and $line.Trim().Length -gt 0) {
                Write-Host $line
            }
        }
        if ($LASTEXITCODE -ne 0) {
            Write-Warning "sdkmanager exit $LASTEXITCODE for $pkg (may already be installed)"
        }
    }

    $cmdlineDir = Join-Path $SdkRoot "cmdline-tools"
    $latestDir = Join-Path $cmdlineDir "latest"
    $revFile = Join-Path $latestDir "source.properties"
    $needsUpgrade = $true
    if (Test-Path $revFile) {
        foreach ($line in Get-Content $revFile) {
            if ($line -match '^Pkg\.Revision=(.+)$') {
                if ([double]$matches[1] -ge 16) { $needsUpgrade = $false }
                break
            }
        }
    }
    if ($needsUpgrade) {
        Write-Host "Installing cmdline-tools;16.0 (Unity 6 minimum)..."
        $yes | & $cmdlineLatest --sdk_root=$SdkRoot "cmdline-tools;16.0" 2>&1 | Out-Null
    }

    . (Join-Path $PSScriptRoot "android-sdk-utils.ps1")
    Ensure-UnityCmdlineTools -SdkRoot $SdkRoot -JdkHome $jdk

    return $SdkRoot
}

Write-Host "=== Android SDK setup for Tap the Frog ===" -ForegroundColor Cyan
$jdkPath = Ensure-Jdk
$sdkPath = Ensure-AndroidSdk $jdkPath

$envFile = Join-Path $toolsDir "android-sdk.env"
@"
# Sourced by build-android.ps1 — do not commit secrets here
`$env:JAVA_HOME = "$jdkPath"
`$env:ANDROID_HOME = "$sdkPath"
`$env:ANDROID_SDK_ROOT = "$sdkPath"
`$env:TAPTHEFROG_ANDROID_SDK = "$sdkPath"
`$env:TAPTHEFROG_ANDROID_JDK = "$jdkPath"
"@ | Set-Content -Encoding UTF8 $envFile

Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host "  SDK: $sdkPath"
Write-Host "  JDK: $jdkPath"
Write-Host "  Config: $envFile"
Write-Host ""
Write-Host "Next: .\scripts\publish-google-play.ps1"
