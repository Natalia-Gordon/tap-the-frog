# Display QA report — Jump the Frog (Play install)

Date: 2026-09-12  
Source: device screenshot after Google Play install

## Defects found

| # | Severity | Symptom | Root cause | Fix applied |
|---|----------|---------|------------|-------------|
| 1 | **Critical** | Jump / double-jump buttons show as white rectangles | Invalid Unity `.meta` GUIDs on `button_jump_*.png` → assets ignored. On Android, `File.Exists(StreamingAssets)` also fails inside the APK, so sprites stayed `null`. | Regenerated valid GUIDs; load **Resources first**; Android StreamingAssets via `UnityWebRequest`; fallback colored button if art missing |
| 2 | **High** | Landscape background stretched / wrong proportions | Background forced to fixed 1920×1080 with `preserveAspect = false` | Cover-fit with `AspectRatioFitter.EnvelopeParent` (crop, keep aspect) |
| 3 | **High** | Blue strip on left edge | Gaps around non-covering BG showed Unity clear color | Full-viewport sky underlay + cover-fit image + `RectMask2D` |
| 4 | **Medium** | HUD/buttons can sit under system bars | No safe-area insets | `Screen.safeArea` padding on timer, stars, help/pause, jump buttons |
| 5 | **Low** | Canvas scale uneven on wide phones | `matchWidthOrHeight = 0.5` | Prefer height match (`1`) for landscape HUD stability |

## Other checks (no code change needed now)

| Area | Status | Notes |
|------|--------|--------|
| Lily pads / frog | OK on screenshot | Resources metas were valid |
| Timer + stars HUD | Visible | Now also safe-area aware |
| Help / pause | Visible | Safe-area aware |
| Hub / Carousel | Not in this screenshot | Same Resources-first loader helps other art with bad metas (`frog.png`, stars) |
| Notch / gesture nav | Improved | Safe-area padding |

## Options considered

1. **Resources-only art (chosen)** — reliable on all platforms; fix metas  
2. Addressables / AssetBundles — heavier; not needed for this game size  
3. Stretch background to fill (rejected) — keeps distortion  
4. Letterbox bars (rejected) — looks unfinished on phones  

## Verify after rebuild

1. Rebuild release AAB and install on device (or Internal testing)  
2. Confirm yellow jump buttons with arrow art (not white boxes)  
3. Confirm background fills the screen with no blue side strip  
4. Confirm HUD clear of notch / nav bar  
5. Smoke-test Hub + Carousel art  

```powershell
$env:TAPTHEFROG_KEYSTORE_PASS = "..."
$env:TAPTHEFROG_VERSION_NAME = "1.0.2"
$env:TAPTHEFROG_VERSION_CODE = "3"   # must be higher than last Play upload
.\scripts\publish-google-play.ps1
```

---

## Audio / Settings QA (2026-11-16)

| # | Check | Expected |
|---|--------|----------|
| 1 | Hub / Carousel / Jump show speaker icon beside Settings | Icons present; tap toggles mute icon state |
| 2 | Mute music via icon | BGM silent; click / splash SFX still play |
| 3 | Unmute via icon | BGM resumes at saved Music volume |
| 4 | Settings → Music slider | Live volume change; value persists after app restart |
| 5 | Settings → Splash slider | Affects water splash loudness; persists after restart |
| 6 | Mute then quit / relaunch | Music plays again (mute is session-only); volumes unchanged |
| 7 | Jump pause → Mute Music | Same session mute as the speaker icon |
