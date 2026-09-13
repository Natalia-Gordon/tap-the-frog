# Android build environment — Tap the Frog

Setup for **local Windows builds** and **GitHub Actions CI**.  
Play Store upload steps: [google-play-publish.md](google-play-publish.md)

| Item | Value |
|------|--------|
| Unity Editor | **6000.5.9f1** |
| Package id | `com.nataliagordon.tapthefrog` |
| Target SDK | Android API **35** |
| Min SDK | API **24** |
| Output (release) | `Builds/Android/TapTheFrog_1.0.0.aab` |

---

## 1. Unity Editor

1. Install [Unity Hub](https://unity.com/download).
2. **Installs → Install Editor → 6000.5.9f1**.
3. Enable modules (either path below):
   - **Unity Hub:** add **Android Build Support**, **OpenJDK**, **Android SDK & NDK Tools**
   - **Or** use the repo script in [§2](#2-android-sdk--jdk-windows) (downloads JDK + SDK into standard paths)

### Personal license (required for builds)

1. Unity Hub → **Settings → Licenses → Add → Get a free personal license**  
   (click **Add** even if a license already appears — this creates the CI `.ulf` file).
2. License files on Windows:
   - **CI / GameCI:** `C:\ProgramData\Unity\Unity_lic.ulf` ← use this for `UNITY_LICENSE`
   - Hub entitlement (do **not** paste into CI): `%LOCALAPPDATA%\Unity\licenses\UnityEntitlementLicense.xml`

Open the `.ulf` file: **Win+R** → `C:\ProgramData\Unity\Unity_lic.ulf` → copy **all** contents.

---

## 2. Android SDK + JDK (Windows)

One-time install from the repo root:

```powershell
.\scripts\install-android-sdk.ps1
```

This script:

| Step | Result |
|------|--------|
| Downloads OpenJDK 17 | `tools/openjdk-17/` |
| Downloads Android cmdline-tools | `%LOCALAPPDATA%\Android\Sdk` |
| Accepts SDK licenses | automatic |
| Installs packages | platform-tools, `platforms;android-36`, `build-tools;36.0.0`, `ndk;27.2.12479018`, `cmake;3.22.1` |
| Writes env file | `tools/android-sdk.env` (gitignored) |

`build-android.ps1` loads `tools/android-sdk.env` automatically.

### Verify install

```powershell
Test-Path "$env:LOCALAPPDATA\Android\Sdk\platforms\android-36"
Test-Path "$env:LOCALAPPDATA\Android\Sdk\build-tools\36.0.0"
Test-Path "tools\openjdk-17\bin\java.exe"
```

All should return `True`.

### If install fails

- Re-run `.\scripts\install-android-sdk.ps1` (skips already-installed packages).
- Transient download errors: wait and re-run.
- Unity Editor can also point to the SDK via **Edit → Preferences → External Tools** (or let `AndroidSdkSetup` set paths at build time).

---

## 3. Release keystore (first time only)

```powershell
.\scripts\create-android-keystore.ps1
```

Creates `tools/tapthefrog-release.keystore` (gitignored). **Back it up** — losing it blocks all future Play Store updates for this app.

Set passwords for the current PowerShell session (or Windows user env vars):

```powershell
$env:TAPTHEFROG_KEYSTORE_PASS = "your-store-password"
$env:TAPTHEFROG_KEY_PASS      = "your-key-password"   # can match store pass
```

---

## 4. Local release build

```powershell
.\scripts\publish-google-play.ps1
```

Or Unity menu: **Tap the Frog → Build Android AAB (Release)**

Debug APK only:

```powershell
.\scripts\build-android.ps1 -Apk
```

**Notes**

- Close Unity Editor before batch builds (otherwise the script may abort).
- Without keystore/passwords, Unity uses a **debug** keystore (OK for local APK, not for Play Store upload).

---

## 5. GitHub Actions CI

Workflows:

| Workflow | Purpose |
|----------|---------|
| `Verify Unity License` | Tests `UNITY_EMAIL` / `UNITY_PASSWORD` against Unity login API |
| `Build Android AAB` | Full signed AAB via `game-ci/unity-builder@v4` (activation built-in) |
| `Generate Unity ALF (manual license)` | Fallback `.alf` → [license.unity3d.com/manual](https://license.unity3d.com/manual) |

> **Note:** There is no `game-ci/unity-activate@v4`. Activation is handled inside `unity-builder@v4`.

### 5.1 GitHub Secrets

**Repo → Settings → Secrets and variables → Actions**

Helper (local, prints what to paste — does not upload secrets):

```powershell
.\scripts\setup-github-ci-secrets.ps1
```

#### Unity (required)

| Secret | Value |
|--------|--------|
| `UNITY_LICENSE` | Full contents of `Unity_lic.ulf` (XML starting with `<?xml`) |
| `UNITY_EMAIL` | Unity ID email (exact address from [id.unity.com](https://id.unity.com)) |
| `UNITY_PASSWORD` | Unity ID password (prefer letters+numbers only) |

**Unity Pro / Plus:** set `UNITY_SERIAL` + `UNITY_EMAIL` + `UNITY_PASSWORD` (omit `UNITY_LICENSE`).

**Personal:** do **not** create `UNITY_SERIAL`. Serial activation returns **Code 20110 (serial invalid)** for Personal licenses.

#### Android signing (required for Play Store AAB)

| Secret | Value |
|--------|--------|
| `TAPTHEFROG_KEYSTORE_BASE64` | Base64 of `tools/tapthefrog-release.keystore` |
| `TAPTHEFROG_KEYSTORE_PASS` | Store password |
| `TAPTHEFROG_KEY_PASS` | Key password (can match store) |

#### Google Play auto-upload (optional)

| Secret | Value |
|--------|--------|
| `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` | Full service-account JSON from Play Console → API access |

Without this secret, CI still builds the AAB artifact but skips Play upload. Setup steps: [google-play-publish.md](google-play-publish.md) §3.

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes("tools\tapthefrog-release.keystore")) | Set-Clipboard
```

### 5.2 CI run order

1. Push workflow changes to `main` / `master`.
2. Add/update secrets (Unity + keystore + optional Play JSON).
3. **Actions → Verify Unity License → Run workflow**
4. If green → **Actions → Build Android AAB** (uploads to Internal testing when Play secret is set)
5. Or download AAB from **Artifacts** for a manual Console upload.

---

## 6. Troubleshooting notes

### HTTP 401 — `Failed to login`

An older workflow preflight used the wrong Unity login API (`email` instead of `username`) and could fail even when secrets were correct. **Push the latest workflow** before debugging credentials.

If **Build Android AAB** still fails on activation:

1. Sign in at [id.unity.com](https://id.unity.com) with the **same** email + password.
2. **Google sign-in only?** Hub login ≠ CI password.  
   Go to **id.unity.com → Security → set a Unity password**, then use that in `UNITY_PASSWORD`.
3. **Special characters:** GameCI often fails on `!@#$%` in passwords. Use **letters + numbers only** for CI.
4. Re-create secrets with **no** leading/trailing spaces.
5. `UNITY_EMAIL` must be the Unity ID **email**, not a display name.

### `Failed to activate ULF license` / entitlement errors

Usually caused by failed login (no access token), or wrong license file.

- `UNITY_LICENSE` must be **`Unity_lic.ulf`**, not `UnityEntitlementLicense.xml`.
- Re-activate in Hub: **Licenses → Add → Get a free personal license**, then re-copy `.ulf`.
- Personal CI uses **`UNITY_LICENSE` + email/password** (GameCI docs). Never `UNITY_SERIAL`.

### `Code 20110` / `serial invalid`

Unity rejected serial-based activation. For **Personal**, this means a `UNITY_SERIAL` secret (or derived serial) was passed — **delete `UNITY_SERIAL`** and use only `UNITY_LICENSE`.

### `Failed to return the Personal license seat` / `Ulf license file not found (1404)`

This is almost always a **cleanup warning after activation already failed**. Search the log **above** for `Failed to login`, `Failed to activate`, `serial invalid`, or `no available seats` — not only the 1404 line at the end.

The docker line `Unable to find image 'unityci/editor:...' locally` is normal before pull; ignore it if the image then downloads successfully.

1. Open [id.unity.com](https://id.unity.com) → release held seats (or sign out / deactivate other machines).
2. Locally: Hub → **Licenses → Add → Get a free personal license** (even if one is listed).
3. Refresh the GitHub secret:
   ```powershell
   .\scripts\setup-github-ci-secrets.ps1
   ```
   Paste clipboard into `UNITY_LICENSE` (must start with `<?xml`). Delete any `UNITY_SERIAL` secret.
4. Confirm `UNITY_EMAIL` / `UNITY_PASSWORD` work at id.unity.com (letters+numbers password if GameCI rejects special chars).
5. If Hub `.ulf` still fails: **Actions → Generate Unity ALF (manual license)** → upload at [license.unity3d.com/manual](https://license.unity3d.com/manual) → paste downloaded `.ulf` into `UNITY_LICENSE`.
6. Push latest workflow, then re-run **Verify Unity License** → **Build Android AAB** (only one run at a time).

### Manual license fallback (Personal)

1. **Actions → Generate Unity ALF (manual license)**
2. Download artifact → upload `.alf` at [license.unity3d.com/manual](https://license.unity3d.com/manual)
3. Paste downloaded `.ulf` into `UNITY_LICENSE` secret
4. Re-run **Verify Unity License**

### Google Play: "signed in debug mode"

The AAB was built with Unity's **debug** keystore. Google Play requires **release** signing with your upload keystore.

**Fix:** push the latest code (reads GameCI keystore args), re-run **Build Android AAB**, or build locally:

```powershell
$env:TAPTHEFROG_KEYSTORE_PASS = "your-password"
$env:TAPTHEFROG_KEY_PASS      = "your-password"
.\scripts\publish-google-play.ps1
```

Upload the new `.aab` — do not reuse the old debug-signed file.

---

Use `androidExportType: androidAppBundle` in `game-ci/unity-builder@v4` (not `androidAppBundle: true`).

### Node 20 deprecation warning

Informational only from GitHub Actions; not a build failure.

### Local: `JDK not found`

Run `.\scripts\install-android-sdk.ps1` or install **OpenJDK** via Unity Hub Android module.

### Local: Unity Editor open

Close the Editor before `.\scripts\build-android.ps1` or `publish-google-play.ps1`.

---

## 7. Paths reference

| Path | Purpose |
|------|---------|
| `tools/openjdk-17/` | OpenJDK 17 (gitignored) |
| `tools/android-sdk.env` | `JAVA_HOME`, `ANDROID_SDK_ROOT` for scripts (gitignored) |
| `%LOCALAPPDATA%\Android\Sdk` | Android SDK |
| `tools/tapthefrog-release.keystore` | Upload key (gitignored) |
| `C:\ProgramData\Unity\Unity_lic.ulf` | Unity license for CI |
| `Builds/Android/` | APK / AAB output |
| `.github/workflows/android-aab.yml` | CI build workflow |

### Gitignored (do not commit)

- `tools/openjdk-17/`
- `tools/android-sdk.env`
- `tools/*.keystore`
- `Builds/`

---

## External links

- [GameCI activation](https://game.ci/docs/github/activation/)
- [GameCI common issues](https://game.ci/docs/troubleshooting/common-issues/)
- [Google Play Console](https://play.google.com/console)
