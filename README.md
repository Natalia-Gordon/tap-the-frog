# Tap the Frog (Unity / Android)

Original casual mini-game collection for Google Play, inspired by the HTML5 *Tap the Frog* hub style.

## Tech

| Piece | Choice |
|-------|--------|
| Engine | Unity 6 (also opens in 2022.3 LTS) |
| Language | C# |
| UI | uGUI built at runtime |
| Save | JSON in `Application.persistentDataPath` |
| Package id | `com.nataliagordon.tapthefrog` |
| Orientation | Landscape |
| Min API | 24 |
| Target API | 35 |

## Project layout

```
Assets/_Project/
  Scripts/Core        Bootstrap, GameFlow, GameServices
  Scripts/Data        PlayerSave, MiniGameDef, catalog
  Scripts/Services    Save, Clocks, Progress, Audio
  Scripts/UI          Splash, Hub, Carousel
  Scripts/MiniGames   Jump the Frog + IMiniGame
  Editor              Android APK/AAB build menus
  Scenes/Boot.unity   Entry scene (auto-boots game)
```

## Play in Editor

1. Install [Unity Hub](https://unity.com/download) and Unity 6 (or 2022.3) with **Android Build Support** + OpenJDK + Android SDK.
2. Hub → Open → this folder (`tap-the-frog`).
3. Open `Assets/_Project/Scenes/Boot.unity` and press Play.

Flow: Splash → Hub (daily clocks) → Carousel → Jump the Frog → stars saved.

## Build Android

### Install Unity (required once)

Unity Hub was installed via winget. Install **Unity 6000.5.9f1** (or any Unity 6 / 2022.3 LTS) with:

- Android Build Support  
- OpenJDK  
- Android SDK & NDK Tools  

Or run (downloads ~4GB, needs admin for install):

```powershell
.\scripts\install-unity-android.ps1 -BuildAfterInstall
```

### From Editor menu

1. Open this folder in Unity Hub
2. `Tap the Frog → Configure Android Player Settings`
3. `Tap the Frog → Build Android AAB (Release)`
4. Output: `Builds/Android/TapTheFrog_1.0.0.aab`

### From command line

```powershell
.\scripts\build-android.ps1 -Aab
# or
.\scripts\build-android.ps1 -Apk
```

Upload the `.aab` to Google Play Console (Internal testing track first).

### Via GitHub Actions

1. Add repo secrets: `UNITY_LICENSE` (or `UNITY_EMAIL` + `UNITY_PASSWORD`)
2. Run workflow **Build Android AAB** (workflow_dispatch or push to main)
3. Download the `TapTheFrog-Android-AAB` artifact

## Phase 1 features included

- Splash CTA
- Hub with clocks, stars, rank bar, settings mute, trophy badge
- Daily bonus modal (UTC date)
- Swipeable mini-game carousel (Jump live + Coming soon cards)
- Jump the Frog: timer, 1/2 pad jumps, pause/help, star results, JSON save
- Android player settings + AAB/APK build tooling
