param(
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$projectRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$keystore = Join-Path $projectRoot "tools\tapthefrog-release.keystore"
$aab = Join-Path $projectRoot "Builds\Android\TapTheFrog_1.0.0.aab"

Write-Host "=== Tap the Frog — Google Play release build ===" -ForegroundColor Cyan

if (-not (Test-Path $keystore)) {
    Write-Host "No release keystore found. Run: .\scripts\create-android-keystore.ps1" -ForegroundColor Yellow
    Write-Host "Continuing with Unity debug keystore (internal testing only)." -ForegroundColor Yellow
} elseif (-not $env:TAPTHEFROG_KEYSTORE_PASS) {
    Write-Host "Set TAPTHEFROG_KEYSTORE_PASS (and optionally TAPTHEFROG_KEY_PASS) before release build." -ForegroundColor Yellow
    Write-Host '  $env:TAPTHEFROG_KEYSTORE_PASS = "your-password"' -ForegroundColor Gray
}

if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot "build-android.ps1") -Aab
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if (-not (Test-Path $aab)) {
    Write-Error "AAB not found: $aab"
}

$sizeMb = [math]::Round((Get-Item $aab).Length / 1MB, 2)
Write-Host ""
Write-Host "Ready for Google Play:" -ForegroundColor Green
Write-Host "  $aab ($sizeMb MB)"
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Cyan
Write-Host "  1. play.google.com/console → Create app (or open Tap the Frog)"
Write-Host "  2. Release → Internal testing → Create release"
Write-Host "  3. Upload the .aab above"
Write-Host "  4. Complete store listing + content rating, then roll out"
Write-Host ""
Write-Host "Environment: docs\android-environment.md"
Write-Host "Play Store:  docs\google-play-publish.md"
