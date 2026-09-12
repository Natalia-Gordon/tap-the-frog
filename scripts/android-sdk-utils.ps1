# Shared Android SDK helpers for Unity builds on Windows.

function Test-SdkmanagerHealthy {
    param(
        [Parameter(Mandatory = $true)][string]$Sdkmanager,
        [Parameter(Mandatory = $true)][string]$SdkRoot
    )
    if (-not (Test-Path $Sdkmanager)) { return $false }
    & $Sdkmanager --sdk_root=$SdkRoot --list_installed 2>$null | Out-Null
    return $LASTEXITCODE -eq 0
}

function Ensure-UnityCmdlineTools {
    param(
        [Parameter(Mandatory = $true)][string]$SdkRoot,
        [Parameter(Mandatory = $true)][string]$JdkHome
    )

    $env:JAVA_HOME = $JdkHome
    $env:Path = "$JdkHome\bin;$env:Path"

    $cmdlineDir = Join-Path $SdkRoot "cmdline-tools"
    $stableDir = Join-Path $cmdlineDir "16.0"
    $latestDir = Join-Path $cmdlineDir "latest"
    $stableSdk = Join-Path $stableDir "bin\sdkmanager.bat"
    $latestSdk = Join-Path $latestDir "bin\sdkmanager.bat"

    $bootstrap = $latestSdk
    if (-not (Test-Path $bootstrap)) {
        $alt = Get-ChildItem $cmdlineDir -Directory -ErrorAction SilentlyContinue |
            Where-Object { Test-Path (Join-Path $_.FullName "bin\sdkmanager.bat") } |
            Sort-Object Name -Descending |
            Select-Object -First 1
        if ($alt) { $bootstrap = Join-Path $alt.FullName "bin\sdkmanager.bat" }
    }
    if (-not (Test-Path $bootstrap)) {
        throw "sdkmanager not found under $cmdlineDir. Run: .\scripts\install-android-sdk.ps1"
    }

    if (-not (Test-Path $stableSdk)) {
        Write-Host "Installing cmdline-tools;16.0 (Unity-compatible)..."
        $yes = ("y`n" * 20)
        $yes | & $bootstrap --sdk_root=$SdkRoot "cmdline-tools;16.0" 2>&1 | Out-Null
    }
    if (-not (Test-Path $stableSdk)) {
        throw "cmdline-tools;16.0 install failed. Run: .\scripts\install-android-sdk.ps1"
    }

    if (Test-SdkmanagerHealthy -Sdkmanager $latestSdk -SdkRoot $SdkRoot) {
        return
    }

    Write-Host "Syncing cmdline-tools/latest from 16.0 (newer sdkmanager crashes on Windows)..." -ForegroundColor Yellow
    if (Test-Path $latestDir) { Remove-Item $latestDir -Recurse -Force }
    Copy-Item $stableDir $latestDir -Recurse

    if (-not (Test-SdkmanagerHealthy -Sdkmanager $latestSdk -SdkRoot $SdkRoot)) {
        throw "cmdline-tools/latest still unhealthy after sync. Run: .\scripts\install-android-sdk.ps1"
    }
    Write-Host "cmdline-tools/latest OK (16.0)" -ForegroundColor Green
}
