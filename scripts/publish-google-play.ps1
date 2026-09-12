param(
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$projectRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$keystore = Join-Path $projectRoot "tools\tapthefrog-release.keystore"
$androidOut = Join-Path $projectRoot "Builds\Android"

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

$aab = Get-ChildItem $androidOut -Filter "TapTheFrog_*.aab" -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $aab) {
    Write-Error "AAB not found under: $androidOut"
}

$sizeMb = [math]::Round($aab.Length / 1MB, 2)
Write-Host ""
Write-Host "Ready for Google Play:" -ForegroundColor Green
Write-Host "  $($aab.FullName) ($sizeMb MB)"

$mapping = Join-Path $androidOut "mapping.txt"
$symbols = Get-ChildItem $androidOut -Filter "*.symbols.zip" -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1
if (Test-Path $mapping) {
    Write-Host "  R8 mapping: $mapping"
} else {
    Write-Warning "Missing Builds/Android/mapping.txt (Play deobfuscation warning)."
}
if ($symbols) {
    Write-Host "  Native symbols: $($symbols.FullName)"
} else {
    Write-Warning "Missing Builds/Android/*.symbols.zip (Play native symbols warning)."
}

Write-Host ""
Write-Host "Next steps:" -ForegroundColor Cyan
Write-Host "  1. play.google.com/console → Tap the Frog → Internal testing"
Write-Host "  2. Create release → Upload the .aab above"
Write-Host "  3. App bundle explorer → upload mapping.txt + symbols.zip if not using CI"
Write-Host "  4. Fill release name + notes (or rely on CI auto-upload)"
Write-Host "  5. Roll out to testers"
Write-Host ""
Write-Host "Environment: docs\android-environment.md"
Write-Host "Play Store:  docs\google-play-publish.md"
