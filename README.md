# Hop the Frog (קפוץ צפרדע)

אוסף מיני-משחקים קז'ואל לילדים (מזהה חבילה: `com.nataliagordon.tapthefrog`). כרגע זמין המיני־משחק **Jump the Frog** (קפיצת הצפרדע).

---

## איך משחקים

### זרימה כללית

1. **Splash** — מסך פתיחה  
2. **Hub** — שעונים יומיים, כוכבים, דרגה והגדרות  
3. **Carousel** — בחירת משחק (כרטיסים)  
4. **Jump the Frog** — המשחק עצמו  

כל כניסה למשחק צורכת **שעון** (Clock). בבילד פיתוח השעונים מתמלאים אוטומטית.

### שמע והגדרות

| פעולה | איפה | נשמר? |
|--------|------|--------|
| השתקת / החזרת מוזיקת רקע | אייקון רמקול ליד ההגדרות (Hub / Carousel / Jump) וגם בכפתור בהגדרות / השהיה | **לא** — רק לסשן הנוכחי |
| עוצמת מוזיקה | מחוון בהגדרות | **כן** |
| עוצמת צליל התזה (Splash) | מחוון בהגדרות | **כן** |
| מדיניות פרטיות | כפתור `Privacy Policy` בהגדרות | פותח דף אינטרנט |

העדפות העוצמה נשמרות ב־JSON (`player_save.json`). Mute לא נשמר — בפתיחה הבאה המוזיקה חוזרת לפי העוצמה השמורה.

### ניווט ב-Carousel

| פעולה | מקלדת | מסך |
|--------|--------|------|
| מעבר בין כרטיסים | חצים ← → | חיצים / החלקה |
| כניסה למשחק | Enter | לחיצה על הכרטיס |

---

## Jump the Frog — חוקי המשחק

### מטרה

להביא את הצפרדע מקצה המסלול לקצה השני **בדיוק**, ולהגיע לסיום לפני שנגמר הזמן.

הצפרדע עומדת על **עלי נופר (Lily pads)** הפזורים לאורך המסלול. בין עלים יכולים להיות רווחים — שם המים.

המשחק מכוון לחוויה של **כמה דקות** (לא ספרינט של 20 שניות): מסלול ארוך, טיימר התחלתי נדיב, ובונוס זמן על כל קפיצה נכונה.

### שני סוגי קפיצות

המסלול בנוי על **רשת**: כל קפיצה מזיזה את הצפרדע מספר משבצות קדימה.

| קפיצה | מה קורה | מתי זה מצליח |
|--------|---------|----------------|
| **צעד אחד (1)** | זזה משבצת אחת קדימה | יש עלה במשבצת הבאה |
| **שני צעדים (2)** | זזה שתי משבצות (מדלגת על אחת) | יש עלה שתי משבצות קדימה — גם כשיש עלים רצופים |

- יש עלה ביעד → נחיתה מוצלחת  
- המשבצת ריקה (מים) → נפילה  

**דוגמאות:**

- עלים רצופים → אפשר לקפוץ 1 לעלה הבא, או 2 לעלה השני  
- פער של משבצת ריקה → קפיצה 1 נופלת למים; קפיצה 2 נוחתת על העלה שמעבר לפער  

### שליטה

| פעולה | כפתור על המסך | מקלדת (Windows) |
|--------|----------------|------------------|
| קפיצה בודדת | כפתור צהוב עם חץ צעד אחד | **Left Shift** |
| קפיצה כפולה | כפתור צהוב עם חץ דילוג | **Right Shift** |
| עזרה / השהיה | כפתורי `?` ו־`\|\|` | — |

### זמן, חיים ונקודות

- כל סיבוב הוא **60 שניות** קבועות.
- יש **5 חיי צפרדע** (אייקונים ב־HUD). נפילה למים = חיים אחד פחות.
- אם כל החיים נגמרים לפני סוף הטיימר → **GAME OVER**.
- **קפיצה נכונה** → נקודות (1 או 2 לפי אורך הקפיצה). כוכבים לפי ניקוד מצטבר.
- אחרי נפילה (אם נשארו חיים) הצפרדע חוזרת לאותו עלה וממשיכים משם.
- רצף העלים נבנה מ**פרזות** (לא הטלת מטבע בלבד) ונהיה קשה יותר לפי דרגה + התקדמות בסיבוב.

### כוכבים, שלבים ונוף מתפתח

- במהלך הריצה צוברים כוכבים לפי ניקוד/קפיצות (בשלב ראשון כוכב כל 30 קפיצות, וסף הכוכבים עולה בהדרגה משלב לשלב).
- כל **5 כוכבים** משלימים שלב (`RankSegment` מלא). השלב נשאר נעול במהלך הריצה, ובסיום מוצגת הודעת **"כל הכבוד!"** עם השלב החדש בחלונית התוצאה.
- **סה״כ כוכבים** בראש המסך מציג את כל הכוכבים שנצברו; כרטיסיית המשחק מציגה את ההתקדמות בשלב הנוכחי; החיים גלובליים לכל המשחקים.
- **נוף חי:** גבעות רקע נעות באפקט פרלקסה איטי עם התקדמות הצפרדע, ובכל שלב חדש נפתח **סוג עץ חדש** על פסגות הגבעות (`jump_tree_00`–`jump_tree_24`).

### קושי לפי שלב (Rank) + אלגוריתם עלים

רצף הפערים (קפיצה 1 או 2) נבנה ב־**PadSequenceGenerator** כמוליך אשכולות (Cluster Conductor): איים של **1 עד 5 עלים רצופים** שביניהם פערי מים, עם מנגנון למניעת חזרות והתאמת קושי לפי שלב וניקוד.

| גורם | השפעה |
|------|--------|
| **שלב (Rank)** (`RankXp / 5`, 0–9) | קובע את רצפת הקושי, ספי הכוכבים, ומספר סוגי העצים על הגבעות |
| **אשכולות (1–5 עלים)** | מונע חזרה מונוטונית של 1/2/1/2 או רצפים אינסופיים |
| **לחץ ניקוד** | ככל שהניקוד עולה בסיבוב, האתגר גדל |
| **Seed חדש** | כל Retry מייצר מסלול חדש |

---

## הרצה

### Editor

1. פתח את התיקייה ב־[Unity Hub](https://unity.com/download) (Unity **6000.5.9f1** מומלץ).  
2. פתח את הסצנה `Assets/_Project/Scenes/Boot.unity` ולחץ Play.

### Windows (בילד מוכן)

הרץ: `Builds/Windows/TapTheFrog.exe`

תפריט Editor: **Tap the Frog → Build Windows Standalone (Dev)**

---

## Tech (למפתחים)

| Piece | Choice |
|-------|--------|
| Engine | Unity 6 |
| Language | C# |
| UI | uGUI (runtime) |
| Save | JSON ב־`Application.persistentDataPath` |
| Package id | `com.nataliagordon.tapthefrog` |
| Orientation | Landscape |

```
Assets/_Project/
  Scripts/Core        Bootstrap, GameFlow, GameServices
  Scripts/Data        PlayerSave, MiniGameDef, catalog
  Scripts/Services    Save, Clocks, Progress, Audio
  Scripts/UI          Splash, Hub, Carousel
  Scripts/MiniGames   Jump the Frog + IMiniGame
  Editor              Build menus (Windows / Android)
  Scenes/Boot.unity   Entry scene
```

### Android / Google Play

| Piece | Value |
|-------|--------|
| Package id | `com.nataliagordon.tapthefrog` |
| Version | `1.0.x` (CI sets `versionName` + `versionCode` per run) |
| Target SDK | Android 36 |
| Min SDK | 26 |
| Signing | Release keystore (`tools/tapthefrog-release.keystore`) |
| Minify | R8 + `shrinkResources` for **Release** (`mapping.txt` for Play) |
| Symbols | Public IL2CPP symbols zip for Android Vitals |
| CI | Builds AAB and can upload to **Internal testing** (AAB + mapping + symbols) |

Guides:

- Environment (SDK, JDK, keystore, CI secrets): **[docs/android-environment.md](docs/android-environment.md)**
- Play Console + auto-upload: **[docs/google-play-publish.md](docs/google-play-publish.md)**
- Privacy Policy page: **[docs/privacy.html](docs/privacy.html)**
- Store assets: `store/google-play-icon-512.png`, `store/google-play-feature-1024x500.png`, `store/whatsnew/`

Quick start (local):

```powershell
# 1. Android SDK + OpenJDK (once)
.\scripts\install-android-sdk.ps1

# 2. Upload keystore (once — back it up!)
.\scripts\create-android-keystore.ps1
$env:TAPTHEFROG_KEYSTORE_PASS = "your-password"
$env:TAPTHEFROG_KEY_PASS      = "your-password"

# 3. Signed release AAB (R8 minify + native symbols)
.\scripts\publish-google-play.ps1

# 4. GitHub CI secrets helper (optional)
.\scripts\setup-github-ci-secrets.ps1
```

Output (all under `Builds/Android/`):

| File | Use |
|------|-----|
| `TapTheFrog_<version>.aab` | Play upload |
| `mapping.txt` | R8 deobfuscation file |
| `*-IL2CPP.symbols.zip` | Native debug symbols |

Unity menu: **Tap the Frog → Build Android AAB (Release)**

**CI auto-upload:** on push to `main`/`master`, workflow **Build Android AAB** builds a signed AAB and uploads it (plus mapping + symbols) to Google Play Internal testing when secret `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` is set. Release name + notes come from versioning + `store/whatsnew/`.

Display / device QA notes: **[docs/display-qa-report.md](docs/display-qa-report.md)**

---

## מיני-משחקים בקטלוג

| משחק | סטטוס |
|------|--------|
| Jump the Frog | זמין |
| Stack Frogs | בקרוב |
| Frog Tower | בקרוב |
| Pond Race | בקרוב |
| Lily Dash | בקרוב |
