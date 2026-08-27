param(
    [string]$InstallRoot = "C:\Program Files\Unity\Hub\Editor\6000.5.9f1",
    [switch]$BuildAfterInstall,
    [switch]$SkipDownload
)

$ErrorActionPreference = "Stop"
$tools = Join-Path $PSScriptRoot "..\tools" | Resolve-Path -ErrorAction SilentlyContinue
if (-not $tools) {
    $tools = Join-Path (Split-Path $PSScriptRoot -Parent) "tools"
}
New-Item -ItemType Directory -Force -Path $tools | Out-Null

$editorInstaller = Join-Path $tools "UnitySetup64-6000.5.9f1.exe"
$androidInstaller = Join-Path $tools "UnitySetup-Android-Support-for-Editor-6000.5.9f1.exe"
$editorUrl = "https://download.unity3d.com/download_unity/b57deb96f08d/Windows64EditorInstaller/UnitySetup64-6000.5.9f1.exe"
$androidUrl = "https://download.unity3d.com/download_unity/b57deb96f08d/TargetSupportInstaller/UnitySetup-Android-Support-for-Editor-6000.5.9f1.exe"

# Official Content-Length for this changeset (fail early on partial downloads)
$ExpectedEditorBytes = 4062966208L
$ExpectedAndroidBytes = 1274147264L

function Get-RemoteLength([string]$url) {
    try {
        $headers = curl.exe -sI $url
        $line = $headers | Where-Object { $_ -match '^Content-Length:\s*(\d+)' } | Select-Object -First 1
        if ($line -match '(\d+)') { return [int64]$Matches[1] }
    } catch {}
    return 0L
}

function Ensure-Download([string]$url, [string]$dest, [int64]$expectedBytes, [string]$label) {
    if ($expectedBytes -le 0) {
        $remote = Get-RemoteLength $url
        if ($remote -gt 0) { $expectedBytes = $remote }
    }

    if ((Test-Path $dest) -and $expectedBytes -gt 0) {
        $have = (Get-Item $dest).Length
        if ($have -eq $expectedBytes) {
            Write-Host ("OK: {0} already complete ({1} MB)" -f $label, [math]::Round($expectedBytes/1MB))
            return
        }
        # Oversized = corrupt resume append; undersized = safe to resume
        if ($have -gt $expectedBytes) {
            Write-Host ("Corrupt {0} ({1} MB > {2} MB). Deleting and re-downloading..." -f $label, [math]::Round($have/1MB), [math]::Round($expectedBytes/1MB))
            Remove-Item $dest -Force
        } else {
            Write-Host ("Partial {0}: {1} MB / {2} MB - resuming..." -f $label, [math]::Round($have/1MB), [math]::Round($expectedBytes/1MB))
        }
    } else {
        Write-Host ("Downloading {0} ({1} MB)..." -f $label, [math]::Round($expectedBytes/1MB))
    }

    # Resume with -C - ; retry on network blips
    $attempt = 0
    while ($true) {
        $attempt++
        & curl.exe -L --retry 8 --retry-all-errors --retry-delay 3 -C - --progress-bar -o $dest $url
        $code = $LASTEXITCODE
        $size = if (Test-Path $dest) { (Get-Item $dest).Length } else { 0L }

        if ($expectedBytes -gt 0 -and $size -eq $expectedBytes) {
            Write-Host ("Downloaded {0} OK." -f $label)
            return
        }

        if ($expectedBytes -gt 0 -and $size -gt $expectedBytes) {
            Write-Host ("Download overshot expected size (corrupt resume). Deleting...")
            Remove-Item $dest -Force -ErrorAction SilentlyContinue
        }

        if ($attempt -ge 6) {
            throw @"
Failed to download complete $label after $attempt attempts (curl exit $code).
Have: $size bytes. Expected: $expectedBytes bytes.
File: $dest
Check network / VPN / DNS, then re-run this script (it resumes).
"@
        }

        Write-Host ("Incomplete (have {0} / {1}). Retry {2}..." -f $size, $expectedBytes, $attempt)
        Start-Sleep -Seconds ([Math]::Min(30, 5 * $attempt))
    }
}

function Install-UnityComponent([string]$installer, [string]$destRoot, [string]$label) {
    if (-not (Test-Path $installer)) {
        throw "Installer missing: $installer"
    }

    Write-Host "Installing $label -> $destRoot (UAC prompt may appear)..."
    # Unity Windows installers are NSIS-based: /S silent, /D= install dir (must be last, no quotes)
    $args = "/S /D=$destRoot"
    $p = Start-Process -FilePath $installer -ArgumentList $args -Wait -PassThru -Verb RunAs
    if ($p.ExitCode -ne 0 -and $null -ne $p.ExitCode) {
        Write-Warning "$label installer exit code: $($p.ExitCode)"
    }
}

function Find-UnityExe([string]$preferredRoot) {
    $candidates = @(
        (Join-Path $preferredRoot "Editor\Unity.exe"),
        (Join-Path $preferredRoot "Unity.exe")
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { return $c }
    }

    $hubEditors = "C:\Program Files\Unity\Hub\Editor"
    if (Test-Path $hubEditors) {
        $found = Get-ChildItem $hubEditors -Recurse -Filter "Unity.exe" -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
        if ($found) { return $found }
    }
    return $null
}

if (-not $SkipDownload) {
    Ensure-Download $editorUrl $editorInstaller $ExpectedEditorBytes "Unity Editor"
    Ensure-Download $androidUrl $androidInstaller $ExpectedAndroidBytes "Android Build Support"
}

# Clean empty failed install dir so NSIS can recreate it
if ((Test-Path $InstallRoot) -and -not (Test-Path (Join-Path $InstallRoot "Editor\Unity.exe"))) {
    $anyFiles = Get-ChildItem $InstallRoot -Recurse -File -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $anyFiles) {
        Write-Host "Removing empty install folder: $InstallRoot"
        Remove-Item $InstallRoot -Force -Recurse -ErrorAction SilentlyContinue
    }
}

Install-UnityComponent $editorInstaller $InstallRoot "Unity Editor"
Install-UnityComponent $androidInstaller $InstallRoot "Android Build Support"

$unity = Find-UnityExe $InstallRoot
if (-not $unity) {
    throw @"
Unity.exe not found after install.
Expected: $InstallRoot\Editor\Unity.exe

Common causes:
- Editor installer was incomplete (must be ~3875 MB; check tools\UnitySetup64-6000.5.9f1.exe)
- UAC install was cancelled
- Antivirus blocked the installer

Re-run: .\scripts\install-unity-android.ps1
Or install via Unity Hub UI: Installs -> Install Editor -> 6000.5.9f1 + Android Build Support
"@
}

Write-Host "Unity installed: $unity"
if ($BuildAfterInstall) {
    & (Join-Path $PSScriptRoot "build-android.ps1") -Aab
}
