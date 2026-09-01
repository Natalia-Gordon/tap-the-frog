# Google Play — Tap the Frog

Package: `com.nataliagordon.tapthefrog`  
Version: **1.0.0** (versionCode **1**)

## 1. Build signed AAB (Windows)

### First time — create upload keystore

```powershell
.\scripts\create-android-keystore.ps1
```

This creates `tools/tapthefrog-release.keystore` (gitignored). **Back it up** — losing it blocks future updates on Play Store.

Set passwords for the build (same session or User env vars):

```powershell
$env:TAPTHEFROG_KEYSTORE_PASS = "your-store-password"
$env:TAPTHEFROG_KEY_PASS      = "your-key-password"   # can match store pass
```

### Build release AAB

```powershell
.\scripts\publish-google-play.ps1
```

Output: `Builds/Android/TapTheFrog_1.0.0.aab`

Or from Unity Editor: **Tap the Frog → Build Android AAB (Release)**

---

## 2. Google Play Console

1. Open [Google Play Console](https://play.google.com/console) (one-time $25 developer account).
2. **Create app** → name: *Tap the Frog* → game → free.
3. Complete **Dashboard** checklist (store listing, content rating, target audience, privacy, etc.).

### Store listing (minimum)

| Field | Suggestion |
|--------|------------|
| Short description | Jump lily pads, beat the timer, collect stars! |
| Full description | Kids casual game — Jump the Frog mini-game, clocks, stars, ranks. |
| App icon | 512×512 PNG |
| Feature graphic | 1024×500 |
| Screenshots | Landscape phone (gameplay + hub) |

### Upload build

1. **Release** → **Testing** → **Internal testing** (recommended first).
2. **Create new release** → upload `TapTheFrog_1.0.0.aab`.
3. **App signing**: enable **Google Play App Signing** (recommended). Upload key = your `tapthefrog-release.keystore`.
4. Add testers (email list) → **Review release** → **Start rollout**.

### Privacy

- No account / no ads in current build → declare accordingly.
- Data safety: local save only (`PlayerPrefs`/JSON on device) if asked.

---

## 3. After first publish

For each update:

1. Bump `PlayerSettings.bundleVersion` and `Android.bundleVersionCode` in `AndroidBuildMenu.ConfigureAndroid()`.
2. Rebuild AAB.
3. New release in Play Console (Internal → Closed → Production).

---

## CI (optional)

GitHub Actions workflow `.github/workflows/android-aab.yml` builds AAB when `UNITY_LICENSE` (+ email/password) secrets are set. Add signing secrets for release builds:

- `TAPTHEFROG_KEYSTORE_BASE64` (keystore file base64)
- `TAPTHEFROG_KEYSTORE_PASS`
- `TAPTHEFROG_KEY_PASS`
