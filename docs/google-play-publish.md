# Google Play — Tap the Frog

Package: `com.nataliagordon.tapthefrog`  
Version: **1.0.10+** (versionCode floor **10**; CI uses `1.0.<run_number>` / run_number, floored at 10)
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
$env:TAPTHEFROG_VERSION_NAME = "1.0.11"
$env:TAPTHEFROG_VERSION_CODE = "11"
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

**Note: "R8 metadata not included"?** Release minify (R8) is enabled in Player Settings / `AndroidBuildMenu`. Rebuild and upload a new AAB to clear the Play Console notice. CI also uploads `mapping.txt` + native symbols when present.

### Play Console “App optimization” (Low / ~17%)

For **Unity IL2CPP**, this score is often misleading:

| What Play measures | What Tap the Frog actually ships |
|--------------------|----------------------------------|
| Obfuscation / shrinking % of **Java DEX** | Mostly thin Unity Java glue (~175KB DEX) |
| Native / IL2CPP C++ size | **Not** counted in those % metrics |

Already enabled: R8 full mode, resource shrinking, managed strip **High**, IL2CPP OptimizeSize, strip engine code.

**Class repackaging** (Play report grey “−”) needs AGP 9.1+ defaults or launcher-module ProGuard rules. Unity only ships `proguard-user.txt` into Gradle as **consumer** rules, where AGP 9 rejects globals like `-repackageclasses` — so we keep CI on `proguard-android-optimize.txt` only. The obfuscation % may stay modest because Unity’s `proguard-unity.txt` must `-keep` engine JNI classes and most game code is IL2CPP native (not counted in DEX %).

---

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
2. Sets **versionName** = `1.0.<run_number>` and **versionCode** = `run_number` (min **10**), via GameCI `versioning: Custom` + build env.
3. Uploads to **Internal testing** with release name `TapTheFrog_<version>` and notes from `store/whatsnew/`.

### One-time: Google Play API access

1. Play Console → **Setup** → **API access** → link a Google Cloud project.
2. Enable **Google Play Android Developer API** in that Cloud project.
3. Create a **service account** (no Cloud IAM roles required) → create a JSON key.
4. Paste the **full JSON** into GitHub secret `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`.
5. **Critical:** Play Console → **Users and permissions** → **Invite new users**  
   Invite the service account email (ends with `@....iam.gserviceaccount.com`).  
   Grant **App permissions** for **Tap the Frog** (`com.nataliagordon.tapthefrog`):
   - **View app information**
   - **Manage testing tracks and edit tester lists** (or “Release to testing tracks”)
   - Optionally **Manage production releases** later
6. Accept / save the invite. Permissions can take a few minutes (sometimes up to ~24h) to apply.
7. Confirm the app already exists in Play Console and has had at least one manual AAB upload (creates the Internal track).

| Secret | Value |
|--------|--------|
| `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` | Full JSON key file contents |

Existing secrets still required: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, `TAPTHEFROG_KEYSTORE_BASE64`, `TAPTHEFROG_KEYSTORE_PASS`.

### Troubleshooting: `Error: The caller does not have permission`

This is almost always Play Console access, not the AAB build.

1. Open the JSON secret and note `client_email` (e.g. `google-play-console-api@….iam.gserviceaccount.com`).
2. Play Console → **Users and permissions** — that exact email must be listed and **Active**.
3. Click the user → **App permissions** → app **Tap the Frog** must be included (not account-only with zero apps).
4. Confirm package name is `com.nataliagordon.tapthefrog` (typos also show as permission errors).
5. Confirm **Google Play Android Developer API** is enabled on the linked Cloud project.
6. Re-run **Build Android AAB** (or download the AAB artifact and upload Internal testing manually meanwhile).

### Manual run options

Actions → **Build Android AAB** → **Run workflow**:

- **Upload AAB to Google Play Internal testing** — on/off
- **Play release status** — `completed` (testers get it) or `draft` (review in Console first)

### Release notes

Edit before a push (CI uploads these as-is; fallback notes are written only if a file is missing):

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
