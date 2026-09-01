param(
    [string]$KeystorePath = (Join-Path $PSScriptRoot "..\tools\tapthefrog-release.keystore"),
    [string]$Alias = "tapthefrog",
    [string]$ValidityDays = "10000"
)

$ErrorActionPreference = "Stop"

function Find-Keytool {
    $candidates = @(
        "$env:JAVA_HOME\bin\keytool.exe",
        (Get-Command keytool -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source)
    )
    $unityHub = "$env:ProgramFiles\Unity\Hub\Editor"
    if (Test-Path $unityHub) {
        $found = Get-ChildItem $unityHub -Recurse -Filter "keytool.exe" -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
        if ($found) { $candidates += $found }
    }

    foreach ($c in $candidates) {
        if ($c -and (Test-Path $c)) { return $c }
    }
    return $null
}

if (Test-Path $KeystorePath) {
    Write-Host "Keystore already exists: $KeystorePath"
    exit 0
}

$keytool = Find-Keytool
if (-not $keytool) {
    Write-Error @"
keytool not found. Install JDK or Unity Android Build Support (OpenJDK), then re-run.
Or create manually:
  keytool -genkeypair -v -keystore tools/tapthefrog-release.keystore -alias tapthefrog -keyalg RSA -keysize 2048 -validity 10000
"@
}

$dir = Split-Path $KeystorePath -Parent
New-Item -ItemType Directory -Force -Path $dir | Out-Null

Write-Host "Creating release keystore: $KeystorePath"
Write-Host "You will be prompted for store password and certificate details."
Write-Host "BACK UP this file — required for all future Play Store updates."
Write-Host ""

& $keytool -genkeypair -v `
    -keystore $KeystorePath `
    -alias $Alias `
    -keyalg RSA `
    -keysize 2048 `
    -validity $ValidityDays

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host ""
Write-Host "Done. Set before building:"
Write-Host '  $env:TAPTHEFROG_KEYSTORE_PASS = "your-password"'
Write-Host '  $env:TAPTHEFROG_KEY_PASS = "your-password"'
