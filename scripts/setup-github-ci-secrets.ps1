# Prints local Unity license + keystore values to paste into GitHub Actions secrets.
# Does NOT upload secrets — run locally, then add them in GitHub → Settings → Secrets.

$ErrorActionPreference = "Stop"

Write-Host "=== GitHub Actions secrets setup (Tap the Frog) ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "Add these at: GitHub repo → Settings → Secrets and variables → Actions → New repository secret"
Write-Host ""

# Unity license (.ulf) — CI derives UNITY_SERIAL from DeveloperData inside this file.
$ulfCandidates = @(
    "$env:ProgramData\Unity\Unity_lic.ulf",
    "$env:USERPROFILE\.local\share\unity3d\Unity\Unity_lic.ulf"
)
$ulf = $ulfCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($ulf) {
    $text = [IO.File]::ReadAllText($ulf)
    Write-Host "UNITY_LICENSE" -ForegroundColor Green
    Write-Host "  Source file: $ulf"
    Write-Host "  Length: $($text.Length) chars — paste ENTIRE file into the GitHub secret."
    if ($text -notmatch '^\s*<\?xml') {
        Write-Host "  WARNING: file does not start with <?xml — wrong file?" -ForegroundColor Yellow
    }
    $serialMatch = [regex]::Match($text, 'DeveloperData[^>]*Value="([^"]+)"')
    if ($serialMatch.Success) {
        $serial = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($serialMatch.Groups[1].Value)).Trim()
        Write-Host "  DeveloperData serial length: $($serial.Length) (CI extracts this automatically; no UNITY_SERIAL secret needed for Personal)." -ForegroundColor DarkGray
    } else {
        Write-Host "  WARNING: no DeveloperData in .ulf — Hub → Licenses → Add → Get a free personal license, then re-run." -ForegroundColor Yellow
    }
    Set-Clipboard -Value $text
    Write-Host "  Copied UNITY_LICENSE (full .ulf) to clipboard." -ForegroundColor DarkGray
    Write-Host "  If CI says 'Failed to return Personal license seat' / 1404:" -ForegroundColor DarkGray
    Write-Host "    1) https://id.unity.com → release held seats / sign out other machines" -ForegroundColor DarkGray
    Write-Host "    2) Hub → Licenses → Add → Get a free personal license (refresh .ulf)" -ForegroundColor DarkGray
    Write-Host "    3) Re-run this script and update the UNITY_LICENSE secret" -ForegroundColor DarkGray
    Write-Host "    4) Do NOT set a Pro UNITY_SERIAL secret when using Personal UNITY_LICENSE" -ForegroundColor DarkGray
    Write-Host ""
} else {
    Write-Host "UNITY_LICENSE" -ForegroundColor Yellow
    Write-Host "  Not found. In Unity Hub → Preferences → Licenses → Add → Get a free personal license."
    Write-Host "  Then re-run this script. Expected path: C:\ProgramData\Unity\Unity_lic.ulf"
    Write-Host "  Do not paste UnityEntitlementLicense.xml — GameCI needs Unity_lic.ulf."
    Write-Host ""
}

Write-Host "UNITY_EMAIL / UNITY_PASSWORD" -ForegroundColor Green
Write-Host "  Must be your Unity ID email + password (test at https://id.unity.com)."
Write-Host "  If you sign in with Google: id.unity.com -> Security -> set a Unity password."
Write-Host "  CI password should be letters+numbers only (no !@# etc.) — GameCI breaks on special chars."
Write-Host ""

$keystore = Join-Path $PSScriptRoot "..\tools\tapthefrog-release.keystore" | Resolve-Path -ErrorAction SilentlyContinue
if ($keystore) {
    $b64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes($keystore))
    Write-Host "TAPTHEFROG_KEYSTORE_BASE64" -ForegroundColor Green
    Write-Host "  Keystore: $keystore"
    Write-Host "  Base64 length: $($b64.Length) chars (paste full string into secret)."
    Set-Clipboard -Value $b64
    Write-Host "  Copied base64 to clipboard." -ForegroundColor DarkGray
    Write-Host ""
    Write-Host "TAPTHEFROG_KEYSTORE_PASS / TAPTHEFROG_KEY_PASS" -ForegroundColor Green
    Write-Host "  Passwords you chose when running create-android-keystore.ps1"
} else {
    Write-Host "TAPTHEFROG_KEYSTORE_*" -ForegroundColor Yellow
    Write-Host "  Keystore not found. Run: .\scripts\create-android-keystore.ps1"
}

Write-Host ""
Write-Host "GOOGLE_PLAY_SERVICE_ACCOUNT_JSON" -ForegroundColor Green
Write-Host "  Play Console → Setup → API access → create service account + JSON key."
Write-Host "  Grant the account permission to release to testing tracks."
Write-Host "  Paste the FULL JSON file contents into this secret (enables CI auto-upload)."
Write-Host ""
Write-Host "Full guide: docs\google-play-publish.md" -ForegroundColor Cyan
Write-Host "After adding secrets, run: Actions -> Verify Unity License, then Build Android AAB" -ForegroundColor Cyan
