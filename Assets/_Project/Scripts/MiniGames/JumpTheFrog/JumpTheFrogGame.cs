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
    /// Jump the Frog: reach the last lily pad with 1/2 grid jumps before time runs out.
    /// Jump N moves N grid units; land on a pad = success, empty water = splash.
    /// Pad gaps are generated from rank difficulty (more doubles / less time at higher ranks).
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
        // Vertical offset handled in jump-the-frog-background-basic.jfif art.
        const float BgVerticalOffset = 0f;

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
        readonly List<int> _padGrid = new List<int>(); // grid indices that have pads
        readonly List<int> _requiredJumps = new List<int>(); // 1 or 2 between consecutive pads
        Text _timerText;
        Image[] _starSlots;
        GameObject _pauseRoot;
        GameObject _resultRoot;

        int _padCursor; // index into _padGrid (frog sits on this pad)
        float _timeLeft;
        float _elapsed;
        float _startTimeBudget;
        float _correctBonus;
        float _wrongPenalty;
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
            BuildPath();
            BuildUi();
            StartGame();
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
            PlaceFrogInstant();
            SyncWorldFollow(true);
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
            var stars = _def != null ? _def.StarsForTime(timeOrScore) : 1;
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
                FailGame();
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
            var rank = Mathf.Clamp(rankXp / 10, 0, 9);

            // Longer paths and more double-jumps as rank rises.
            // Timer is tuned for a few minutes of casual play (not a 20s sprint).
            var pathUnits = 20 + rank * 2;
            var doubleChance = Mathf.Clamp01(0.12f + rank * 0.075f);
            _startTimeBudget = Mathf.Max(90f, 180f - rank * 8f);   // ~3:00 → ~1:30
            _correctBonus = Mathf.Max(3.5f, 6.5f - rank * 0.3f);   // keep the clock topped up
            _wrongPenalty = 1.2f + rank * 0.25f;                   // recoverable mistakes

            _requiredJumps.Clear();
            _padGrid.Clear();
            _padGrid.Add(0);

            var covered = 0;
            var safety = 0;
            while (covered < pathUnits && safety++ < 64)
            {
                var remaining = pathUnits - covered;
                int jump;
                if (remaining == 1)
                    jump = 1;
                else if (Random.value < doubleChance)
                    jump = 2;
                else
                    jump = 1;

                if (jump > remaining)
                    jump = remaining;

                // Avoid three doubles in a row at low ranks (readability).
                if (rank < 3 && jump == 2 && _requiredJumps.Count >= 2
                    && _requiredJumps[_requiredJumps.Count - 1] == 2
                    && _requiredJumps[_requiredJumps.Count - 2] == 2)
                    jump = 1;

                _requiredJumps.Add(jump);
                covered += jump;
                _padGrid.Add(covered);
            }

            // Guarantee at least one of each jump type for teaching (rank 0–1).
            if (rank <= 1 && _requiredJumps.Count >= 3)
            {
                if (!_requiredJumps.Contains(2))
                    _requiredJumps[1] = 2;
                if (!_requiredJumps.Contains(1))
                    _requiredJumps[0] = 1;
                // Rebuild pad grid from jumps
                _padGrid.Clear();
                _padGrid.Add(0);
                var g = 0;
                foreach (var j in _requiredJumps)
                {
                    g += j;
                    _padGrid.Add(g);
                }
            }
        }

        void BuildPath()
        {
            // Pads are created in BuildUi from _padGrid.
        }

        void BuildUi()
        {
            _canvas = UiFactory.CreateCanvas("JumpCanvas");
            _canvas.transform.SetParent(transform, false);

            BuildPondBackground(_canvas.transform);

            _world = UiFactory.Empty(_canvas.transform, "World", new Vector2(0, -30), new Vector2(3600, 500));
            _padRects.Clear();

            var padSprite = UiFactory.LilyPadSprite;
            for (var i = 0; i < _padGrid.Count; i++)
            {
                var grid = _padGrid[i];
                var pos = new Vector2(LeftPadX + grid * UnitSpacing, PadY);
                var pad = UiFactory.Empty(_world, $"Pad{i}", pos, new Vector2(PadWidth, PadHeight));
                var img = pad.gameObject.AddComponent<Image>();
                img.sprite = padSprite;
                img.color = Color.white;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _padRects.Add(pad);

                if (i % 2 == 0)
                    AddSparkles(pad, new Vector2(-70, -36));
                else
                    AddSparkles(pad, new Vector2(75, -40));
            }

            _frog = UiFactory.Empty(_world, "Frog", PadWorldPos(0), new Vector2(FrogSize, FrogSize));
            _frogImg = _frog.gameObject.AddComponent<Image>();
            _frogImg.sprite = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            _frogImg.color = Color.white;
            _frogImg.preserveAspect = true;
            _frogImg.raycastTarget = false;

            BuildHud(_canvas.transform);

            UiFactory.JumpOneButton(_canvas.transform, "Jump1", new Vector2(0, 0), new Vector2(40, 40),
                () => TryJump(1));
            UiFactory.JumpDoubleButton(_canvas.transform, "Jump2", new Vector2(1, 0), new Vector2(-40, 40),
                () => TryJump(2));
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

                var plate = UiFactory.Empty(viewport, "PondBg", new Vector2(0f, BgVerticalOffset),
                    new Vector2(RefScreenW, RefScreenH));
                var img = plate.gameObject.AddComponent<Image>();
                img.sprite = bg;
                img.color = Color.white;
                img.preserveAspect = false;
                img.type = Image.Type.Simple;
                img.raycastTarget = false;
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
            var timerBox = UiFactory.Box(parent, "Timer", Vector2.zero, new Vector2(200, 64),
                new Color(0.12f, 0.12f, 0.12f, 0.92f), true);
            UiFactory.AnchorCorner(timerBox, new Vector2(0, 1), new Vector2(28, -22), new Vector2(200, 64));
            _timerText = UiFactory.Text(timerBox, "TimerText", "0.00", 36, Color.white);

            var starsRow = UiFactory.Empty(parent, "StarsHud", Vector2.zero, new Vector2(260, 48));
            UiFactory.AnchorCorner(starsRow, new Vector2(0, 1), new Vector2(28, -98), new Vector2(260, 48));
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

            var help = UiFactory.Button(parent, "Help", Vector2.zero, new Vector2(64, 64),
                UiFactory.Charcoal, "?", 34);
            UiFactory.AnchorCorner(help.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-100, -20),
                new Vector2(64, 64));
            help.onClick.AddListener(ShowHelp);
            UiKeyboard.WireSubmit(help);

            var pause = UiFactory.Button(parent, "Pause", Vector2.zero, new Vector2(64, 64),
                UiFactory.Charcoal, "||", 28);
            UiFactory.AnchorCorner(pause.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-28, -20),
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
            _timeLeft += _correctBonus;
            _score += steps == 2 ? 20 : 10;
            RefreshTimerText();

            var target = PadWorldPos(_padCursor);
            // Longer jumps run a bit faster so double-jump doesn't feel sluggish.
            var arcSpeed = steps >= 2 ? 7.2f : 6.2f;
            yield return AnimateArc(_frog.anchoredPosition, target, 90f, arcSpeed, followCamera: true);
            _frog.anchoredPosition = target;
            SyncWorldFollow(true);

            var finished = _padCursor >= _padGrid.Count - 1;
            _busy = false;

            if (finished)
                CompleteGame(_elapsed);
        }

        IEnumerator WrongJumpRoutine(int attemptedSteps)
        {
            _busy = true;
            GameServices.Instance.Audio.PlayClick();

            // Leap toward the empty grid slot (water), splash, then return.
            var from = _frog.anchoredPosition;
            var missX = from.x + attemptedSteps * UnitSpacing;
            var miss = new Vector2(missX, PadY - 40f);

            var arcSpeed = attemptedSteps >= 2 ? 8f : 7f;
            yield return AnimateArc(from, miss, 70f, arcSpeed, followCamera: true);

            if (_frogImg != null)
                _frogImg.sprite = UiFactory.FrogSprite();

            // Brief sink
            var sinkEnd = miss + new Vector2(0f, -50f);
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 6f;
                _frog.anchoredPosition = Vector2.Lerp(miss, sinkEnd, Mathf.SmoothStep(0f, 1f, t));
                var c = _frogImg != null ? _frogImg.color : Color.white;
                c.a = Mathf.Lerp(1f, 0.35f, t);
                if (_frogImg != null)
                    _frogImg.color = c;
                yield return null;
            }

            _timeLeft = Mathf.Max(0f, _timeLeft - _wrongPenalty);
            RefreshTimerText();

            // Respawn on current pad
            var home = PadWorldPos(_padCursor);
            _frog.anchoredPosition = home;
            SyncWorldFollow(true);
            if (_frogImg != null)
            {
                _frogImg.color = Color.white;
                _frogImg.sprite = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            }

            _busy = false;

            if (_timeLeft <= 0f)
                FailGame();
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
            _timerText.text = Mathf.Max(0f, _timeLeft).ToString("0.00");
            _timerText.color = _timeLeft <= 5f ? new Color(1f, 0.45f, 0.35f) : Color.white;
        }

        void RefreshStarsHud()
        {
            var stars = 0;
            if (_def != null)
                stars = _running || _finished ? _def.StarsForTime(_elapsed) : 0;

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
            PauseGame(true);
            if (_pauseRoot != null)
                Destroy(_pauseRoot);

            _pauseRoot = new GameObject("Help");
            _pauseRoot.transform.SetParent(_canvas.transform, false);
            var dim = UiFactory.Panel(_pauseRoot.transform, "Dim", new Color(0, 0, 0, 0.55f));
            var modal = UiFactory.Box(dim, "Modal", Vector2.zero, new Vector2(760, 420),
                UiFactory.Charcoal);
            UiFactory.Text(UiFactory.Box(modal, "T", new Vector2(0, 90), new Vector2(680, 220), Color.clear),
                "HelpText",
                "Reach the last lily pad before time runs out!\n" +
                "Left button / Left Shift = jump 1 step.\n" +
                "Right button / Right Shift = jump 2 steps (skip one).\n" +
                "Land on a lily pad to stay safe — empty water = splash!\n" +
                "Correct jumps add time. Wrong jumps lose time.",
                28, UiFactory.Cream);
            var ok = UiFactory.Button(modal, "OK", new Vector2(0, -150), new Vector2(200, 70),
                UiFactory.SkyBlue, "OK", 32);
            ok.onClick.AddListener(() =>
            {
                Destroy(_pauseRoot);
                _pauseRoot = null;
                PauseGame(false);
            });
            UiKeyboard.WireSubmit(ok, activateWhenUnfocused: true);
            UiKeyboard.FocusSelectable(ok);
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
            var modal = UiFactory.Box(dim, "Modal", Vector2.zero, new Vector2(520, 340),
                UiFactory.Charcoal);
            UiFactory.Text(UiFactory.Box(modal, "T", new Vector2(0, 100), new Vector2(400, 60), Color.clear),
                "Paused", "Paused", 48, UiFactory.Cream);

            var resume = UiFactory.Button(modal, "Resume", new Vector2(0, 10), new Vector2(240, 70),
                UiFactory.SkyBlue, "Resume", 32);
            resume.onClick.AddListener(() => ShowPauseMenu(false));

            var quit = UiFactory.Button(modal, "Quit", new Vector2(0, -100), new Vector2(240, 70),
                UiFactory.Salmon, "Quit", 32);
            quit.onClick.AddListener(() => GameFlow.Instance.ShowCarousel());
            UiKeyboard.WireSubmit(resume, activateWhenUnfocused: true);
            UiKeyboard.WireSubmit(quit);
            UiKeyboard.FocusSelectable(resume);
        }

        void ShowResult(int stars, float time)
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
            UiFactory.Text(UiFactory.Box(modal, "Time", new Vector2(0, 70), new Vector2(420, 40), Color.clear),
                "TimeText", $"Time: {time:0.00}s   Score: {_score}", 28, UiFactory.Charcoal);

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
