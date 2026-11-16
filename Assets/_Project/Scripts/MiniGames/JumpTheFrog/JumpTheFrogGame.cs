using System.Collections;
using System.Collections.Generic;
using TapTheFrog.Core;
using TapTheFrog.Data;
using TapTheFrog.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.MiniGames.JumpTheFrog
{
    /// <summary>
    /// Jump the Frog: survive until the timer hits zero — random lily pads keep spawning ahead.
    /// Jump 1/2 grid units; land on a pad = 1–2 points, empty water = −5 seconds.
    /// Rush to collect stars before the timer hits zero (stars at 30/60/90/120/150).
    /// </summary>
    public class JumpTheFrogGame : MonoBehaviour, IMiniGame
    {
        public string GameId => "jump_the_frog";

        const float UnitSpacing = 210f;
        const float PadWidth = 200f;
        const float PadHeight = 88f;
        const float FrogSize = 148f;
        const float LeftPadX = -820f;
        const float PadY = -95f;
        const float FrogSitOffsetY = 58f;
        const float WorldFollowX = -520f;
        const float RefScreenW = 1920f;
        const float RefScreenH = 1080f;
        const float FallTimePenalty = 5f;
        const float MaxStartSeconds = 59f;
        const int InitialPadSegments = 10;
        const int MinPadsAhead = 8;
        const int FirstStarScore = 30;
        const int StarScoreStep = 30;

        static readonly int[] StarScoreThresholds =
        {
            FirstStarScore,
            FirstStarScore + StarScoreStep,
            FirstStarScore + StarScoreStep * 2,
            FirstStarScore + StarScoreStep * 3,
            FirstStarScore + StarScoreStep * 4
        };

        sealed class FloatingCloud
        {
            public RectTransform Root;
            public float BaseY;
            public float DriftSpeed;
            public float BobAmplitude;
            public float BobSpeed;
            public float BobPhase;
            public float HalfWidth;
        }

        MiniGameDef _def;
        Canvas _canvas;
        RectTransform _world;
        RectTransform _frog;
        Image _frogImg;
        readonly List<FloatingCloud> _floatingClouds = new List<FloatingCloud>();
        readonly List<RectTransform> _padRects = new List<RectTransform>();
        readonly List<int> _padGrid = new List<int>();
        Text _timerText;
        Image[] _starSlots;
        GameObject _pauseRoot;
        GameObject _resultRoot;
        GameObject _rulesRoot;
        Sprite _padSprite;

        int _padCursor;
        int _rank;
        float _doubleChance;
        float _timeLeft;
        float _elapsed;
        float _startTimeBudget;
        int _score;
        bool _running;
        bool _paused;
        bool _finished;
        bool _busy;

        void Start()
        {
            _def = GameFlow.Instance.SelectedGame;
            if (_def == null)
            {
                var catalog = MiniGameCatalog.CreateDefaultCatalog();
                foreach (var g in catalog)
                {
                    if (g.id == GameId)
                    {
                        _def = g;
                        break;
                    }
                }
            }

            BuildDifficulty();
            BuildUi();
            BeginWithRules();
        }

        void BeginWithRules()
        {
            _padCursor = 0;
            _elapsed = 0f;
            _timeLeft = _startTimeBudget;
            _score = 0;
            _running = false;
            _paused = true;
            _finished = false;
            _busy = false;
            if (_frogImg != null)
                _frogImg.sprite = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            PlaceFrogInstant();
            SyncWorldFollow(true);
            EnsurePadsAhead();
            RefreshStarsHud();
            RefreshTimerText();

            if (_rulesRoot != null)
                Destroy(_rulesRoot);

            // Dedicated overlay canvas so rules always draw above game HUD/buttons.
            var rulesCanvas = UiFactory.CreateCanvas("RulesCanvas", 50);
            rulesCanvas.transform.SetParent(transform, false);
            _rulesRoot = GameRulesOverlay.Show(
                rulesCanvas.transform,
                _def,
                onContinue: () =>
                {
                    if (rulesCanvas != null)
                        Destroy(rulesCanvas.gameObject);
                    _rulesRoot = null;
                    StartGame();
                },
                onBack: () =>
                {
                    if (rulesCanvas != null)
                        Destroy(rulesCanvas.gameObject);
                    _rulesRoot = null;
                    GameFlow.Instance.ShowCarousel();
                },
                continueButtonLabel: GameRulesOverlay.StartButtonLabel);
        }

        public void StartGame()
        {
            _padCursor = 0;
            _elapsed = 0f;
            _timeLeft = _startTimeBudget;
            _score = 0;
            _running = true;
            _paused = false;
            _finished = false;
            _busy = false;
            if (_frogImg != null)
                _frogImg.sprite = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            GameServices.Instance.Audio.PrefetchWaterSplash();
            PlaceFrogInstant();
            SyncWorldFollow(true);
            EnsurePadsAhead();
            RefreshStarsHud();
            RefreshTimerText();
        }

        public void PauseGame(bool paused)
        {
            _paused = paused;
            if (_pauseRoot != null)
                _pauseRoot.SetActive(paused);
        }

        public void FailGame()
        {
            _running = false;
            _finished = true;
            ShowResult(0, _elapsed);
        }

        public void CompleteGame(float timeOrScore)
        {
            _running = false;
            _finished = true;
            var stars = StarsForScore(Mathf.RoundToInt(timeOrScore));
            GameServices.Instance.Progress.ReportResult(GameId, stars, timeOrScore);
            GameServices.Instance.Audio.PlaySuccess();
            ShowResult(stars, timeOrScore);
        }

        void Update()
        {
            // Keep the landscape running even while paused/help is open (timer still gated below).
            TickFloatingClouds();

            if (!_running || _paused || _finished)
                return;

            _elapsed += Time.deltaTime;
            _timeLeft -= Time.deltaTime;
            RefreshTimerText();
            RefreshStarsHud();

            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                FinishByTimer();
                return;
            }

#if UNITY_STANDALONE || UNITY_EDITOR
            if (!_busy)
            {
                if (Input.GetKeyDown(KeyCode.LeftShift))
                    TryJump(1);
                if (Input.GetKeyDown(KeyCode.RightShift))
                    TryJump(2);
            }
#endif
        }

        void BuildDifficulty()
        {
            var rankXp = GameServices.Instance != null ? GameServices.Instance.Progress.RankXp : 0;
            _rank = Mathf.Clamp(rankXp / 10, 0, 9);
            _doubleChance = Mathf.Clamp01(0.12f + _rank * 0.075f);
            _startTimeBudget = Mathf.Clamp(MaxStartSeconds - _rank * 2f, 35f, MaxStartSeconds);

            _padGrid.Clear();
            _padGrid.Add(0);
            for (var i = 0; i < InitialPadSegments; i++)
                AppendRandomPad();
        }

        int PickNextJumpSize()
        {
            var jump = Random.value < _doubleChance ? 2 : 1;

            if (_rank < 3 && jump == 2 && _padGrid.Count >= 3)
            {
                var g1 = _padGrid[_padGrid.Count - 1] - _padGrid[_padGrid.Count - 2];
                var g2 = _padGrid[_padGrid.Count - 2] - _padGrid[_padGrid.Count - 3];
                if (g1 == 2 && g2 == 2)
                    jump = 1;
            }

            return jump;
        }

        void AppendRandomPad()
        {
            var jump = PickNextJumpSize();
            _padGrid.Add(_padGrid[_padGrid.Count - 1] + jump);
        }

        void EnsurePadsAhead()
        {
            while (_padGrid.Count - 1 - _padCursor < MinPadsAhead)
                SpawnPadSegment();
            BringFrogToFront();
        }

        void BringFrogToFront()
        {
            if (_frog != null)
                _frog.SetAsLastSibling();
        }

        void SpawnPadSegment()
        {
            AppendRandomPad();
            CreatePadVisual(_padGrid.Count - 1);
            ExpandWorldIfNeeded();
        }

        void CreatePadVisual(int padIndex)
        {
            if (_world == null || _padSprite == null)
                return;

            var grid = _padGrid[padIndex];
            var pos = new Vector2(LeftPadX + grid * UnitSpacing, PadY);
            var pad = UiFactory.Empty(_world, $"Pad{padIndex}", pos, new Vector2(PadWidth, PadHeight));
            var img = pad.gameObject.AddComponent<Image>();
            img.sprite = _padSprite;
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;
            _padRects.Add(pad);

            if (padIndex % 2 == 0)
                AddSparkles(pad, new Vector2(-70, -36));
            else
                AddSparkles(pad, new Vector2(75, -40));
        }

        void ExpandWorldIfNeeded()
        {
            if (_world == null || _padGrid.Count == 0)
                return;

            var lastGrid = _padGrid[_padGrid.Count - 1];
            var neededWidth = LeftPadX + lastGrid * UnitSpacing + PadWidth * 3f;
            if (_world.sizeDelta.x < neededWidth)
                _world.sizeDelta = new Vector2(neededWidth, _world.sizeDelta.y);
        }

        void FinishByTimer()
        {
            _running = false;
            _finished = true;
            var stars = StarsForScore(_score);
            GameServices.Instance.Progress.ReportResult(GameId, stars, _score);
            GameServices.Instance.Audio.PlaySuccess();
            ShowResult(stars, _score);
        }

        static int StarsForScore(int score)
        {
            for (var i = StarScoreThresholds.Length - 1; i >= 0; i--)
            {
                if (score >= StarScoreThresholds[i])
                    return i + 1;
            }

            return 0;
        }

        void BuildUi()
        {
            _canvas = UiFactory.CreateCanvas("JumpCanvas");
            _canvas.transform.SetParent(transform, false);

            BuildPondBackground(_canvas.transform);

            _world = UiFactory.Empty(_canvas.transform, "World", new Vector2(0, -30), new Vector2(3600, 500));
            _padRects.Clear();
            _padSprite = UiFactory.LilyPadSprite;

            for (var i = 0; i < _padGrid.Count; i++)
                CreatePadVisual(i);
            ExpandWorldIfNeeded();

            _frog = UiFactory.Empty(_world, "Frog", PadWorldPos(0), new Vector2(FrogSize, FrogSize));
            _frogImg = _frog.gameObject.AddComponent<Image>();
            _frogImg.sprite = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            _frogImg.color = Color.white;
            _frogImg.preserveAspect = true;
            _frogImg.raycastTarget = false;
            BringFrogToFront();

            BuildHud(_canvas.transform);

            var safe = UiFactory.GetSafeAreaPadding(_canvas);
            var sides = UiFactory.GetMirroredHorizontalSafe(_canvas);
            var edge = 40f;
            var bottom = 40f + safe.z;
            UiFactory.JumpOneButton(_canvas.transform, "Jump1", new Vector2(0, 0),
                new Vector2(edge + sides.x, bottom), () => TryJump(1));
            UiFactory.JumpDoubleButton(_canvas.transform, "Jump2", new Vector2(1, 0),
                new Vector2(-(edge + sides.y), bottom), () => TryJump(2));
        }

        void BuildPondBackground(Transform parent)
        {
            _floatingClouds.Clear();

            var bg = UiFactory.JumpGameBgSprite;
            if (bg != null)
            {
                var viewport = UiFactory.Empty(parent, "BgViewport", Vector2.zero, Vector2.zero);
                UiFactory.Stretch(viewport);
                viewport.gameObject.AddComponent<RectMask2D>();

                // Solid underlay so letterbox/pillarbox never shows camera clear-color (blue strip).
                var fill = UiFactory.Panel(viewport, "BgFill", new Color(0.55f, 0.82f, 0.96f, 1f));
                fill.GetComponent<Image>().raycastTarget = false;

                var plate = UiFactory.Empty(viewport, "PondBg", Vector2.zero, Vector2.zero);
                var img = plate.gameObject.AddComponent<Image>();
                img.sprite = bg;
                img.color = Color.white;
                img.preserveAspect = true;
                img.type = Image.Type.Simple;
                img.raycastTarget = false;
                var aspect = bg.rect.height > 0f ? bg.rect.width / bg.rect.height : RefScreenW / RefScreenH;
                UiFactory.FitSpriteCover(plate, aspect);
            }
            else
            {
                var skyPanel = UiFactory.Panel(parent, "Sky", new Color(0.72f, 0.90f, 0.98f));
                skyPanel.GetComponent<Image>().raycastTarget = false;
                UiFactory.Box(parent, "Hills", new Vector2(0, 40), new Vector2(2400, 420),
                    new Color(0.98f, 0.82f, 0.22f));
                UiFactory.Box(parent, "Water", new Vector2(0, -260), new Vector2(2400, 520),
                    new Color(0.22f, 0.55f, 0.92f));
            }

            BuildFloatingClouds(parent);
        }

        void BuildFloatingClouds(Transform parent)
        {
            var sprites = UiFactory.JumpCloudSprites;
            if (sprites == null || sprites.Count == 0)
                return;

            var layer = UiFactory.Empty(parent, "CloudLayer", Vector2.zero, Vector2.zero);
            layer.anchorMin = new Vector2(0f, 0.42f);
            layer.anchorMax = Vector2.one;
            layer.pivot = new Vector2(0.5f, 0.5f);
            layer.offsetMin = Vector2.zero;
            layer.offsetMax = Vector2.zero;
            layer.gameObject.AddComponent<RectMask2D>();

            var startX = new[] { -780f, -420f, -80f, 260f, 580f, -620f, 120f, 720f };
            var startY = new[] { 120f, 200f, 80f, 160f, 240f, 40f, 280f, 100f };
            var drift = new[] { -10f, -7f, -14f, -9f, -12f, -8f, -11f, -6f };
            var scale = new[] { 1.15f, 0.95f, 1.25f, 1.05f, 0.88f, 1.1f, 0.92f, 1.18f };

            for (var i = 0; i < sprites.Count; i++)
            {
                var sprite = sprites[i];
                var s = scale[i % scale.Length];
                var w = sprite.rect.width * s;
                var h = sprite.rect.height * s;
                var pos = new Vector2(startX[i % startX.Length], startY[i % startY.Length]);

                var cloud = UiFactory.Empty(layer, "Cloud" + i, pos, new Vector2(w, h));
                var img = cloud.gameObject.AddComponent<Image>();
                img.sprite = sprite;
                img.color = new Color(1f, 1f, 1f, 0.92f);
                img.preserveAspect = true;
                img.type = Image.Type.Simple;
                img.raycastTarget = false;

                _floatingClouds.Add(new FloatingCloud
                {
                    Root = cloud,
                    BaseY = pos.y,
                    DriftSpeed = drift[i % drift.Length],
                    BobAmplitude = 6f + (i % 4) * 2.5f,
                    BobSpeed = 0.35f + (i % 5) * 0.08f,
                    BobPhase = i * 1.7f,
                    HalfWidth = w * 0.5f
                });
            }
        }

        void TickFloatingClouds()
        {
            if (_floatingClouds.Count == 0)
                return;

            var t = Time.time;
            var wrapHalf = RefScreenW * 0.55f;
            for (var i = 0; i < _floatingClouds.Count; i++)
            {
                var c = _floatingClouds[i];
                if (c.Root == null)
                    continue;

                var pos = c.Root.anchoredPosition;
                pos.x += c.DriftSpeed * Time.deltaTime;
                pos.y = c.BaseY + Mathf.Sin(t * c.BobSpeed + c.BobPhase) * c.BobAmplitude;

                var margin = c.HalfWidth + 40f;
                if (pos.x < -wrapHalf - margin)
                    pos.x += RefScreenW + margin * 2f;
                else if (pos.x > wrapHalf + margin)
                    pos.x -= RefScreenW + margin * 2f;

                c.Root.anchoredPosition = pos;
            }
        }

        static void AddSparkles(Transform pad, Vector2 offset)
        {
            var row = UiFactory.Empty(pad, "Sparkles", offset, new Vector2(50, 18));
            for (var i = 0; i < 3; i++)
            {
                var dot = UiFactory.Box(row, "D" + i, new Vector2(i * 14 - 14, (i % 2) * 4),
                    new Vector2(6, 6), new Color(1f, 1f, 1f, 0.85f), true);
                var img = dot.GetComponent<Image>();
                if (img != null)
                    img.raycastTarget = false;
            }
        }

        void BuildHud(Transform parent)
        {
            var safe = UiFactory.GetSafeAreaPadding(_canvas);
            var sides = UiFactory.GetMirroredHorizontalSafe(_canvas);
            UiFactory.HudClocksChip(parent, "TimerHud", UiFactory.ChipBrown, out _timerText, "59",
                sides.x, safe.w);

            var starsRow = UiFactory.Empty(parent, "StarsHud", Vector2.zero, new Vector2(260, 48));
            UiFactory.AnchorCorner(starsRow, new Vector2(0, 1),
                new Vector2(28 + sides.x, -(98 + safe.w)), new Vector2(260, 48));
            _starSlots = new Image[5];
            for (var i = 0; i < 5; i++)
            {
                var s = UiFactory.Empty(starsRow, $"S{i}", new Vector2(i * 48 - 96, 0), new Vector2(44, 44));
                var img = s.gameObject.AddComponent<Image>();
                img.sprite = UiFactory.StarEmptySprite;
                img.color = Color.white;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _starSlots[i] = img;
            }

            // Mute + Settings sit left of Help / Pause (top-right cluster).
            var topY = -(16 + safe.w);
            SettingsChrome.PlaceCompactCluster(parent, new Vector2(1, 1),
                new Vector2(-(172 + sides.y), topY), 64f,
                settingsFace: UiFactory.Charcoal, muteFace: UiFactory.SkyBlue);
            var settingsHost = parent.GetComponent<SettingsOverlayHost>();
            if (settingsHost != null)
            {
                settingsHost.OnOpened = () =>
                {
                    if (!_finished)
                        PauseGame(true);
                };
                settingsHost.OnClosed = () =>
                {
                    if (_pauseRoot == null && _rulesRoot == null && !_finished)
                        PauseGame(false);
                };
            }

            var help = UiFactory.Button(parent, "Help", Vector2.zero, new Vector2(64, 64),
                UiFactory.Charcoal, "?", 34);
            UiFactory.AnchorCorner(help.GetComponent<RectTransform>(), new Vector2(1, 1),
                new Vector2(-(100 + sides.y), -(20 + safe.w)),
                new Vector2(64, 64));
            help.onClick.AddListener(ShowHelp);
            UiKeyboard.WireSubmit(help);

            var pause = UiFactory.Button(parent, "Pause", Vector2.zero, new Vector2(64, 64),
                UiFactory.Charcoal, "||", 28);
            UiFactory.AnchorCorner(pause.GetComponent<RectTransform>(), new Vector2(1, 1),
                new Vector2(-(28 + sides.y), -(20 + safe.w)),
                new Vector2(64, 64));
            pause.onClick.AddListener(() =>
            {
                if (_finished)
                    return;
                ShowPauseMenu(true);
            });
            UiKeyboard.WireSubmit(pause);
        }

        int FindPadIndexAtGrid(int grid)
        {
            for (var i = 0; i < _padGrid.Count; i++)
            {
                if (_padGrid[i] == grid)
                    return i;
            }

            return -1;
        }

        void TryJump(int steps)
        {
            if (!_running || _paused || _finished || _busy)
                return;
            if (_padCursor < 0 || _padCursor >= _padGrid.Count)
                return;

            // Jump N moves N grid units. Success only if a lily pad exists there.
            var targetGrid = _padGrid[_padCursor] + steps;
            var targetPad = FindPadIndexAtGrid(targetGrid);
            if (targetPad >= 0)
                StartCoroutine(CorrectJumpRoutine(steps, targetPad));
            else
                StartCoroutine(WrongJumpRoutine(steps));
        }

        IEnumerator CorrectJumpRoutine(int steps, int targetPad)
        {
            _busy = true;
            GameServices.Instance.Audio.PlayClick();

            _padCursor = targetPad;
            _score += steps;
            RefreshTimerText();
            RefreshStarsHud();

            var target = PadWorldPos(_padCursor);
            // Longer jumps run a bit faster so double-jump doesn't feel sluggish.
            var arcSpeed = steps >= 2 ? 7.2f : 6.2f;
            yield return AnimateArc(_frog.anchoredPosition, target, 90f, arcSpeed, followCamera: true);
            _frog.anchoredPosition = target;
            SyncWorldFollow(true);
            EnsurePadsAhead();

            _busy = false;
        }

        IEnumerator WrongJumpRoutine(int attemptedSteps)
        {
            _busy = true;
            GameServices.Instance.Audio.PlayClick();
            GameServices.Instance.Audio.PrefetchWaterSplash();

            // Dramatic leap toward empty water, then drown timed to the splash SFX.
            var from = _frog.anchoredPosition;
            var missX = from.x + attemptedSteps * UnitSpacing;
            var surface = new Vector2(missX, PadY - 28f);

            if (_frogImg != null)
                _frogImg.sprite = UiFactory.FrogSurprisedSprite() ?? UiFactory.FrogSprite();

            // Higher, slower arc — epic miss into the pond.
            var arcSpeed = attemptedSteps >= 2 ? 5.4f : 4.8f;
            yield return AnimateArc(from, surface, 120f, arcSpeed, followCamera: true);

            _frog.anchoredPosition = surface;
            _frog.localEulerAngles = Vector3.zero;
            _frog.localScale = Vector3.one;

            // Splash hits now — frog drowns for the length of the splash sound.
            var splashSeconds = GameServices.Instance.Audio.PlayWaterSplash();

            // Quick impact squash on the water surface.
            var impactT = 0f;
            const float impactDur = 0.1f;
            while (impactT < impactDur)
            {
                impactT += Time.deltaTime;
                var p = Mathf.Clamp01(impactT / impactDur);
                var squash = Mathf.Sin(p * Mathf.PI);
                _frog.localScale = new Vector3(
                    Mathf.Lerp(1f, 1.22f, squash),
                    Mathf.Lerp(1f, 0.72f, squash),
                    1f);
                yield return null;
            }

            _frog.localScale = Vector3.one;

            // Straight drown — fully underwater by the end of the splash.
            var drownStart = surface;
            var drownEnd = new Vector2(surface.x, surface.y - 175f);
            var drownT = 0f;
            while (drownT < splashSeconds)
            {
                drownT += Time.deltaTime;
                var p = Mathf.Clamp01(drownT / splashSeconds);
                // Ease-in: slow at first, then plunges with the splash body.
                var ease = p * p;
                _frog.anchoredPosition = new Vector2(drownStart.x, Mathf.Lerp(drownStart.y, drownEnd.y, ease));
                _frog.localEulerAngles = Vector3.zero;
                _frog.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, ease);
                if (_frogImg != null)
                {
                    var c = _frogImg.color;
                    c.a = Mathf.Lerp(1f, 0f, ease);
                    _frogImg.color = c;
                }

                yield return null;
            }

            if (_frogImg != null)
            {
                var c = _frogImg.color;
                c.a = 0f;
                _frogImg.color = c;
            }

            yield return new WaitForSeconds(0.12f);

            _timeLeft = Mathf.Max(0f, _timeLeft - FallTimePenalty);
            RefreshTimerText();
            RefreshStarsHud();

            // Respawn on current pad
            var home = PadWorldPos(_padCursor);
            _frog.anchoredPosition = home;
            _frog.localEulerAngles = Vector3.zero;
            _frog.localScale = Vector3.one;
            SyncWorldFollow(true);
            BringFrogToFront();
            if (_frogImg != null)
            {
                _frogImg.color = Color.white;
                _frogImg.sprite = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            }

            _busy = false;

            if (_timeLeft <= 0f)
                FinishByTimer();
        }

        IEnumerator AnimateArc(Vector2 start, Vector2 end, float height, float speed, bool followCamera = false)
        {
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * speed;
                var p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                var pos = Vector2.Lerp(start, end, p);
                pos.y += Mathf.Sin(p * Mathf.PI) * height;
                _frog.anchoredPosition = pos;
                BringFrogToFront();
                if (followCamera)
                    SyncWorldFollow(true);
                yield return null;
            }
        }

        void PlaceFrogInstant()
        {
            _frog.anchoredPosition = PadWorldPos(_padCursor);
        }

        Vector2 PadWorldPos(int padListIndex)
        {
            var grid = _padGrid[Mathf.Clamp(padListIndex, 0, _padGrid.Count - 1)];
            return new Vector2(LeftPadX + grid * UnitSpacing, PadY + FrogSitOffsetY);
        }

        void SyncWorldFollow(bool instant)
        {
            if (_world == null || _frog == null)
                return;
            var targetX = WorldFollowX - _frog.anchoredPosition.x;
            if (instant)
            {
                _world.anchoredPosition = new Vector2(targetX, _world.anchoredPosition.y);
                return;
            }

            StartCoroutine(SlideWorld(targetX));
        }

        IEnumerator SlideWorld(float targetX)
        {
            var start = _world.anchoredPosition;
            var end = new Vector2(targetX, start.y);
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 4f;
                _world.anchoredPosition = Vector2.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            _world.anchoredPosition = end;
        }

        void RefreshTimerText()
        {
            if (_timerText == null)
                return;
            _timerText.text = Mathf.Max(0, Mathf.CeilToInt(_timeLeft)).ToString();
            _timerText.color = _timeLeft <= 5f ? new Color(1f, 0.35f, 0.28f) : Color.white;
        }

        void RefreshStarsHud()
        {
            var stars = StarsForScore(_score);

            for (var i = 0; i < 5; i++)
            {
                if (_starSlots[i] == null)
                    continue;
                _starSlots[i].sprite = i < stars ? UiFactory.StarFilledSprite : UiFactory.StarEmptySprite;
                _starSlots[i].color = Color.white;
            }
        }

        void ShowHelp()
        {
            if (_finished || _busy || _rulesRoot != null)
                return;

            // Close pause overlay if open; reuse the same rules parchment as game start.
            if (_pauseRoot != null)
            {
                Destroy(_pauseRoot);
                _pauseRoot = null;
            }

            _paused = true;

            var rulesCanvas = UiFactory.CreateCanvas("RulesCanvas", 50);
            rulesCanvas.transform.SetParent(transform, false);
            void CloseHelp()
            {
                if (rulesCanvas != null)
                    Destroy(rulesCanvas.gameObject);
                _rulesRoot = null;
                PauseGame(false);
            }

            _rulesRoot = GameRulesOverlay.Show(
                rulesCanvas.transform,
                _def,
                onContinue: CloseHelp,
                onBack: CloseHelp,
                continueButtonLabel: GameRulesOverlay.ResumeButtonLabel);
        }

        void ShowPauseMenu(bool show)
        {
            if (!show)
            {
                if (_pauseRoot != null)
                    Destroy(_pauseRoot);
                PauseGame(false);
                return;
            }

            PauseGame(true);
            if (_pauseRoot != null)
                Destroy(_pauseRoot);
            _pauseRoot = new GameObject("Pause");
            _pauseRoot.transform.SetParent(_canvas.transform, false);
            var dim = UiFactory.Panel(_pauseRoot.transform, "Dim", new Color(0, 0, 0, 0.55f));
            var modal = UiFactory.Box(dim, "Modal", Vector2.zero, new Vector2(520, 400),
                UiFactory.Charcoal);
            UiFactory.Text(UiFactory.Box(modal, "T", new Vector2(0, 120), new Vector2(400, 60), Color.clear),
                "Paused", "Paused", 48, UiFactory.Cream);

            var audio = GameServices.Instance.Audio;
            var muteLabel = audio.MusicMuted ? "Unmute Music" : "Mute Music";
            var mute = UiFactory.Button(modal, "MuteMusic", new Vector2(0, 40), new Vector2(280, 64),
                UiFactory.SkyBlue, muteLabel, 28);
            mute.onClick.AddListener(() =>
            {
                audio.PlayClick();
                audio.ToggleMusicMute();
                mute.GetComponentInChildren<Text>().text =
                    audio.MusicMuted ? "Unmute Music" : "Mute Music";
            });

            var resume = UiFactory.Button(modal, "Resume", new Vector2(0, -40), new Vector2(240, 70),
                UiFactory.SkyBlue, "Resume", 32);
            resume.onClick.AddListener(() => ShowPauseMenu(false));

            var quit = UiFactory.Button(modal, "Quit", new Vector2(0, -130), new Vector2(240, 70),
                UiFactory.Salmon, "Quit", 32);
            quit.onClick.AddListener(() => GameFlow.Instance.ShowCarousel());
            UiKeyboard.WireSubmit(mute);
            UiKeyboard.WireSubmit(resume, activateWhenUnfocused: true);
            UiKeyboard.WireSubmit(quit);
            UiKeyboard.FocusSelectable(resume);
        }

        void ShowResult(int stars, float scoreOrTime)
        {
            if (_resultRoot != null)
                Destroy(_resultRoot);

            _resultRoot = new GameObject("Result");
            _resultRoot.transform.SetParent(_canvas.transform, false);
            var dim = UiFactory.Panel(_resultRoot.transform, "Dim", new Color(0, 0, 0, 0.55f));
            var modal = UiFactory.Box(dim, "Modal", Vector2.zero, new Vector2(640, 420),
                UiFactory.Cream);

            var title = stars > 0 ? "Great jump!" : "Time's up!";
            UiFactory.Text(UiFactory.Box(modal, "Title", new Vector2(0, 140), new Vector2(500, 60), Color.clear),
                "TitleText", title, 44, UiFactory.Salmon);
            UiFactory.Text(UiFactory.Box(modal, "Score", new Vector2(0, 70), new Vector2(420, 40), Color.clear),
                "ScoreText", GameRulesOverlay.VisualRtl($"ניקוד: {(int)scoreOrTime}"), 32, UiFactory.Charcoal);

            var starRow = UiFactory.Box(modal, "Stars", new Vector2(0, 0), new Vector2(360, 50), Color.clear);
            for (var i = 0; i < 5; i++)
            {
                var s = UiFactory.Empty(starRow, $"S{i}", new Vector2((i - 2) * 55, 0), new Vector2(48, 48));
                var img = s.gameObject.AddComponent<Image>();
                img.sprite = i < stars ? UiFactory.StarFilledSprite : UiFactory.StarEmptySprite;
                img.color = Color.white;
                img.preserveAspect = true;
            }

            var again = UiFactory.Button(modal, "Again", new Vector2(-140, -140), new Vector2(220, 70),
                UiFactory.SkyBlue, "Retry", 30);
            again.onClick.AddListener(() => GameFlow.Instance.RetryJumpTheFrog());

            var back = UiFactory.Button(modal, "Back", new Vector2(140, -140), new Vector2(220, 70),
                UiFactory.Charcoal, "Back", 30);
            back.onClick.AddListener(() => GameFlow.Instance.ShowCarousel());
            UiKeyboard.WireSubmit(again, activateWhenUnfocused: true);
            UiKeyboard.WireSubmit(back);
            UiKeyboard.FocusSelectable(again);
        }
    }
}
