# Google Play — Tap the Frog

Package: `com.nataliagordon.tapthefrog`  
Version: **1.0.1+** (versionCode starts at **2**; CI bumps per run)  
Target API: **36** (Google Play requirement as of Aug 31, 2026)

**Environment setup (SDK, JDK, keystore, CI):** [android-environment.md](android-environment.md)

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

Optional version override:

```powershell
$env:TAPTHEFROG_VERSION_NAME = "1.0.2"
$env:TAPTHEFROG_VERSION_CODE = "3"
```

### Build release AAB

```powershell
.\scripts\publish-google-play.ps1
```

Output: `Builds/Android/TapTheFrog_<version>.aab`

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

### Upload build (manual)

1. **Release** → **Testing** → **Internal testing** (recommended first).
2. **Create new release** → upload `TapTheFrog_<version>.aab`.
3. Fill **Release details** (פרטי גרסה):
   - **Release name** — e.g. `TapTheFrog_1.0.1` (CI sets this automatically).
   - **Release notes** — from `store/whatsnew/` (EN + HE).
4. **App signing**: enable **Google Play App Signing** (recommended). Upload key = your `tapthefrog-release.keystore`.
5. Add testers (email list) → **Review release** → **Start rollout**.

**Error: "signed in debug mode"?** The AAB was not release-signed. Rebuild with:
- **CI:** ensure `TAPTHEFROG_KEYSTORE_BASE64` + `TAPTHEFROG_KEYSTORE_PASS` secrets are set, push latest code, re-run **Build Android AAB**.
- **Local:** set `$env:TAPTHEFROG_KEYSTORE_PASS` and run `.\scripts\publish-google-play.ps1`.

**Note: "R8 metadata not included"?** Release minify (R8) is enabled in Player Settings / `AndroidBuildMenu`. Rebuild and upload a new AAB to clear the Play Console notice.

**Note: App optimization "Low" / ~17%?** Play measures R8 on **Java/Kotlin DEX**. Unity IL2CPP games keep most logic in native `.so` files, so the percentage often stays modest even when R8 is correct. This project enables Google’s recommended pair for AGP 9:
- `minifyEnabled` (Player Settings → Minify Release)
- `shrinkResources` (custom `Assets/Plugins/Android/launcherTemplate.gradle`)
- R8 full mode left on (do not set `android.enableR8.fullMode=false`)
- Upload `mapping.txt` with the AAB (CI already does)

Rebuild/upload a **new** version (the Console screenshot for 1.0.1 / code 2 does not reflect later templates).

**Error: Failed to read key tapthefrog from store ... keystore: null?**  
CI could not unlock the upload keystore. Usually:
1. `TAPTHEFROG_KEY_PASS` secret is empty or wrong — leave it unset (or set equal to store password). Workflow now falls back to `TAPTHEFROG_KEYSTORE_PASS`.
2. `TAPTHEFROG_KEYSTORE_BASE64` is truncated/corrupt — re-copy from local file:
   ```powershell
   [Convert]::ToBase64String([IO.File]::ReadAllBytes("tools\tapthefrog-release.keystore")) | Set-Clipboard
   ```
3. `TAPTHEFROG_KEYSTORE_PASS` does not match the password used when creating the keystore.

The workflow decodes + verifies the keystore with `keytool` before Unity builds.

### Privacy

- No account / no ads in current build → declare accordingly.
- Data safety: local save only (`PlayerPrefs`/JSON on device) if asked.

---

## 3. CI auto-upload to Google Play

Workflow: **Build Android AAB** (`.github/workflows/android-aab.yml`)

On push to `main`/`master` (and on manual **Run workflow**), CI:

1. Builds a **release-signed** AAB.
2. Sets **versionName** = `1.0.<run_number>` and **versionCode** = `run_number` (min 2).
3. Uploads to **Internal testing** with release name `TapTheFrog_<version>` and notes from `store/whatsnew/`.

### One-time: Google Play API access

1. Play Console → **Setup** → **API access** (or Users and permissions → Invite new users / link Cloud project).
2. Create / link a Google Cloud project.
3. Create a **service account** → download JSON key.
4. In Play Console, grant that service account permission: **Release to testing tracks** (or Admin).
5. GitHub → **Settings** → **Secrets** → add:

| Secret | Value |
|--------|--------|
| `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` | Full JSON key file contents |

Existing secrets still required: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, `TAPTHEFROG_KEYSTORE_BASE64`, `TAPTHEFROG_KEYSTORE_PASS`.

### Manual run options

Actions → **Build Android AAB** → **Run workflow**:

- **Upload AAB to Google Play Internal testing** — on/off
- **Play release status** — `completed` (testers get it) or `draft` (review in Console first)

### Release notes

Edit before a push (CI also regenerates with the version number):

- `store/whatsnew/whatsnew-en-US`
- `store/whatsnew/whatsnew-he`

---

## 4. After first publish

For each local update (if not using CI versioning):

1. Bump `bundleVersion` / `AndroidBundleVersionCode` in `ProjectSettings`, **or** set `TAPTHEFROG_VERSION_*` env vars.
2. Rebuild AAB / push to `main`.
3. Promote Internal → Closed → Production in Play Console when ready.

---

## CI secrets helper

```powershell
.\scripts\setup-github-ci-secrets.ps1
```

If CI fails with **HTTP 401**, fix Unity login (Google sign-in → set Unity password; use alphanumeric password only). See §6 in [android-environment.md](android-environment.md).
