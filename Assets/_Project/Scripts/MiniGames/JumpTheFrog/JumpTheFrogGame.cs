using System.Collections;
using System.Collections.Generic;
using TapTheFrog.Core;
using TapTheFrog.Data;
using TapTheFrog.Services;
using TapTheFrog.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.MiniGames.JumpTheFrog
{
    /// <summary>
    /// Jump the Frog: survive 60 seconds on lily pads with 5 frog lives.
    /// Jump 1/2 grid units; land on a pad = points; fall in water = lose a life.
    /// Adaptive pad gaps escalate by rank + mid-run score (anti-repetition). Zero lives = GAME OVER.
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
        const float RoundSeconds = 60f;
        const int MaxLives = 5;
        const int InitialPadSegments = 10;
        const int FirstStarScore = 30;
        const int StarScoreStep = 30;
        /// <summary>Distant hills — very slow vs frog (large / far mid-ground).</summary>
        const float HillsParallaxFactor = 0.04f;
        const float CloudParallaxFactor = 0.02f;

        sealed class FloatingCloud
        {
            public RectTransform Root;
            public float BaseY;
            public float BaseX;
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
        Text _rankText;
        Image[] _starSlots;
        Image[] _lifeSlots;
        Image _vuFill;
        GameObject _pauseRoot;
        GameObject _resultRoot;
        GameObject _rulesRoot;
        Sprite _padSprite;
        PadSequenceGenerator _padSequence;
        RectTransform _hillsTrack;
        RectTransform _treesTrack;
        float _hillsTileWidth;
        float _parallaxFrogX;

        int _padCursor;
        int _rank;
        int _runStartRank;
        int _runStartStarsInto;
        int _lives;
        float _timeLeft;
        float _elapsed;
        int _score;
        bool _running;
        bool _paused;
        bool _finished;
        bool _busy;
        bool _diedFromLives;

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
            ResetRoundState(paused: true);
            if (_frogImg != null)
                _frogImg.sprite = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            PlaceFrogInstant();
            SyncWorldFollow(true);
            EnsurePadsAhead();
            RefreshStarsHud();
            RefreshLivesHud();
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
            ResetRoundState(paused: false);
            _running = true;
            if (_frogImg != null)
                _frogImg.sprite = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            GameServices.Instance.Audio.PrefetchWaterSplash();
            PlaceFrogInstant();
            SyncWorldFollow(true);
            EnsurePadsAhead();
            RefreshStarsHud();
            RefreshLivesHud();
            RefreshTimerText();
        }

        void ResetRoundState(bool paused)
        {
            _padCursor = 0;
            _elapsed = 0f;
            _timeLeft = RoundSeconds;
            _score = 0;
            _lives = ResolveStartingLives();
            _running = false;
            _paused = paused;
            _finished = false;
            _busy = false;
            _diedFromLives = false;
            _padSequence?.SetScorePressure(0);
            PersistLives();
        }

        static int ResolveStartingLives()
        {
            var progress = GameServices.Instance != null ? GameServices.Instance.Progress : null;
            if (progress == null)
                return MaxLives;
            // New paid entry with 0 lives (after game-over) refills to full.
            return progress.EnsureJumpLivesForNewRun();
        }

        void PersistLives()
        {
            GameServices.Instance?.Progress.SetJumpLives(_lives);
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
            _diedFromLives = true;
            _lives = 0;
            PersistLives();
            ShowResult(0, _score, gameOver: true);
        }

        public void CompleteGame(float timeOrScore)
        {
            _running = false;
            _finished = true;
            _diedFromLives = false;
            var stars = StarsForScore(Mathf.RoundToInt(timeOrScore));
            _lives = MaxLives;
            PersistLives();
            var startRank = _runStartRank;
            GameServices.Instance.Progress.ReportResult(GameId, stars, timeOrScore);
            RefreshRankHud();
            GameServices.Instance.Audio.PlaySuccess();
            var didRankUp = GameServices.Instance.Progress.RankIndex > startRank ||
                            _runStartStarsInto + stars >= ProgressService.XpPerRank;
            ShowResult(stars, timeOrScore, gameOver: false, didRankUp);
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
            var progress = GameServices.Instance != null ? GameServices.Instance.Progress : null;
            _rank = progress != null ? progress.RankIndex : 0;
            _runStartRank = _rank;
            _runStartStarsInto = progress != null ? progress.RankStarsIntoCurrent : 0;
            _lives = ResolveStartingLives();
            // Fresh generator every BuildDifficulty / Retry (new scene) so runs never clone.
            _padSequence = new PadSequenceGenerator(_rank);

            _padGrid.Clear();
            _padGrid.Add(0);
            for (var i = 0; i < InitialPadSegments; i++)
                AppendNextPad();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Gap list between pads (1=single, 2=double) — should be single-led islands, not 2.2.2…
            var gaps = new System.Text.StringBuilder(64);
            for (var i = 1; i < _padGrid.Count; i++)
            {
                if (i > 1) gaps.Append('.');
                gaps.Append(_padGrid[i] - _padGrid[i - 1]);
            }

            Debug.Log($"[JumpPads] rank={_rank} openingGaps={gaps}");
#endif
        }

        /// <summary>
        /// Fewer pads visible at higher ranks so players read the next jump, not a long memorized rate.
        /// </summary>
        int PadsAheadTarget()
        {
            // Fewer committed pads when VU is high so the live conductor can adapt sooner.
            var vu = _padSequence != null ? _padSequence.Vu : 0.3f;
            var baseAhead = _rank <= 3 ? 8 : _rank <= 6 ? 7 : 6;
            if (vu > 0.7f)
                return Mathf.Max(5, baseAhead - 2);
            if (vu > 0.45f)
                return Mathf.Max(5, baseAhead - 1);
            return baseAhead;
        }

        void AppendNextPad()
        {
            if (_padSequence == null)
                _padSequence = new PadSequenceGenerator(_rank);
            _padSequence.SetScorePressure(_score);
            var jump = _padSequence.NextGap();
            _padGrid.Add(_padGrid[_padGrid.Count - 1] + jump);
        }

        void EnsurePadsAhead()
        {
            var ahead = PadsAheadTarget();
            while (_padGrid.Count - 1 - _padCursor < ahead)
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
            AppendNextPad();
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
            _diedFromLives = false;
            var stars = StarsForScore(_score);
            // Survived the minute — refill lives for the next visit.
            _lives = MaxLives;
            PersistLives();
            var startRank = _runStartRank;
            GameServices.Instance.Progress.ReportResult(GameId, stars, _score);
            RefreshRankHud();
            GameServices.Instance.Audio.PlaySuccess();
            var didRankUp = GameServices.Instance.Progress.RankIndex > startRank ||
                            _runStartStarsInto + stars >= ProgressService.XpPerRank;
            ShowResult(stars, _score, gameOver: false, didRankUp);
        }

        void FinishByLives()
        {
            _running = false;
            _finished = true;
            _diedFromLives = true;
            _lives = 0;
            PersistLives();
            GameServices.Instance.Progress.ReportResult(GameId, 0, _score);
            RefreshRankHud();
            ShowResult(0, _score, gameOver: true, didRankUp: false);
        }

        void RefreshRankHud()
        {
            if (_rankText == null || GameServices.Instance == null)
                return;
            var progress = GameServices.Instance.Progress;
            if (!_finished)
            {
                // Keep rank title stable for the whole run — mid-run XP preview caused
                // Rank 3↔4 flicker and star-threshold thrash.
                UiFactory.SetText(_rankText, progress.RankTitleAt(_runStartRank));
            }
            else
            {
                _rank = progress.RankIndex;
                UiFactory.SetText(_rankText, progress.RankTitle);
            }

            RefreshRankSegment();
        }

        int StarsForScore(int score)
        {
            // Thresholds locked to the rank this run started on (never mid-run preview rank).
            var first = FirstStarScore + _runStartRank * 14;
            var step = StarScoreStep + _runStartRank * 8;
            for (var i = 4; i >= 0; i--)
            {
                if (score >= first + step * i)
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
            _hillsTrack = null;
            _treesTrack = null;
            _hillsTileWidth = 0f;

            var viewport = UiFactory.Empty(parent, "BgViewport", Vector2.zero, Vector2.zero);
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            // Solid underlay so letterbox/pillarbox never shows camera clear-color.
            var fill = UiFactory.Panel(viewport, "BgFill", new Color(0.55f, 0.82f, 0.96f, 1f));
            fill.GetComponent<Image>().raycastTarget = false;

            // Static sky + water (no dunes) — docs/jump-the-frog/background-no-hills.jfif
            var bg = UiFactory.JumpGameBgSprite;
            if (bg != null)
            {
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
                UiFactory.Box(viewport, "Water", new Vector2(0, -260), new Vector2(2400, 520),
                    new Color(0.22f, 0.55f, 0.92f));
            }

            // Scrolling hills sit on the water horizon of the no-hills plate.
            const float HillsBandMinY = 0.48f;
            const float HillsBandMaxY = 0.68f;

            var hills = UiFactory.JumpBgHillsSprite;
            if (hills != null)
            {
                var hillsBand = UiFactory.Empty(viewport, "HillsBand", Vector2.zero, Vector2.zero);
                hillsBand.anchorMin = new Vector2(0f, HillsBandMinY);
                hillsBand.anchorMax = new Vector2(1f, HillsBandMaxY);
                hillsBand.offsetMin = Vector2.zero;
                hillsBand.offsetMax = Vector2.zero;
                hillsBand.gameObject.AddComponent<RectMask2D>();

                // Solid earth under the dunes (brown ground above the waterline).
                var earth = UiFactory.Panel(hillsBand, "Earth", new Color(0.52f, 0.30f, 0.12f, 1f));
                earth.anchorMin = new Vector2(0f, 0f);
                earth.anchorMax = new Vector2(1f, 0.20f);
                earth.offsetMin = Vector2.zero;
                earth.offsetMax = Vector2.zero;
                earth.GetComponent<Image>().raycastTarget = false;

                var bandH = RefScreenH * (HillsBandMaxY - HillsBandMinY);
                var hillAspect = hills.rect.height > 0.01f
                    ? hills.rect.width / hills.rect.height
                    : 5.4f;
                var tileH = bandH;
                var tileW = Mathf.Max(RefScreenW * 1.05f, tileH * hillAspect);

                _hillsTrack = UiFactory.Empty(hillsBand, "HillsTrack", Vector2.zero,
                    new Vector2(tileW * 2f, tileH));
                _hillsTrack.anchorMin = _hillsTrack.anchorMax = new Vector2(0.5f, 0f);
                _hillsTrack.pivot = new Vector2(0f, 0f);
                _hillsTrack.anchoredPosition = new Vector2(-tileW * 0.5f, 0f);
                _hillsTrack.SetAsLastSibling();

                for (var i = 0; i < 2; i++)
                {
                    var tile = UiFactory.Empty(_hillsTrack, "Hills" + i,
                        new Vector2(i * tileW, 0f), new Vector2(tileW, tileH));
                    tile.anchorMin = tile.anchorMax = new Vector2(0f, 0f);
                    tile.pivot = new Vector2(0f, 0f);
                    var himg = tile.gameObject.AddComponent<Image>();
                    himg.sprite = hills;
                    himg.color = Color.white;
                    himg.preserveAspect = false;
                    himg.type = Image.Type.Simple;
                    himg.raycastTarget = false;
                }

                _hillsTileWidth = tileW;

                // Trees live outside the masked band (crests reach its top edge) but scroll with the hills.
                var treeBand = UiFactory.Empty(viewport, "TreesBand", Vector2.zero, Vector2.zero);
                treeBand.anchorMin = new Vector2(0f, HillsBandMinY);
                treeBand.anchorMax = new Vector2(1f, HillsBandMaxY);
                treeBand.offsetMin = Vector2.zero;
                treeBand.offsetMax = Vector2.zero;
                _treesTrack = UiFactory.Empty(treeBand, "TreesTrack", Vector2.zero,
                    new Vector2(tileW * 2f, tileH));
                _treesTrack.anchorMin = _treesTrack.anchorMax = new Vector2(0.5f, 0f);
                _treesTrack.pivot = new Vector2(0f, 0f);
                _treesTrack.anchoredPosition = new Vector2(-tileW * 0.5f, 0f);
                BuildHillTrees(_treesTrack, tileW, tileH);
            }

            BuildFloatingClouds(parent);
            SyncParallaxLayers(0f);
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
                    BaseX = pos.x,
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
            var frogLinked = -_parallaxFrogX * CloudParallaxFactor;
            for (var i = 0; i < _floatingClouds.Count; i++)
            {
                var c = _floatingClouds[i];
                if (c.Root == null)
                    continue;

                c.BaseX += c.DriftSpeed * Time.deltaTime;
                var margin = c.HalfWidth + 40f;
                if (c.BaseX < -wrapHalf - margin)
                    c.BaseX += RefScreenW + margin * 2f;
                else if (c.BaseX > wrapHalf + margin)
                    c.BaseX -= RefScreenW + margin * 2f;

                var pos = c.Root.anchoredPosition;
                pos.x = c.BaseX + frogLinked;
                pos.y = c.BaseY + Mathf.Sin(t * c.BobSpeed + c.BobPhase) * c.BobAmplitude;
                c.Root.anchoredPosition = pos;
            }
        }

        void SyncParallaxLayers(float frogX)
        {
            _parallaxFrogX = frogX;
            if (_hillsTrack == null || _hillsTileWidth <= 1f)
                return;

            var baseX = -_hillsTileWidth * 0.5f;
            var x = baseX + WrapParallaxOffset(-frogX * HillsParallaxFactor, _hillsTileWidth);
            _hillsTrack.anchoredPosition = new Vector2(x, _hillsTrack.anchoredPosition.y);
            if (_treesTrack != null)
                _treesTrack.anchoredPosition = new Vector2(x, _treesTrack.anchoredPosition.y);
        }

        // Crest height (0 = bottom, 1 = top of the strip) sampled across one hills tile.
        static readonly float[] HillRidge =
        {
            0.996f, 0.996f, 0.966f, 0.899f, 0.784f, 0.683f, 0.657f, 0.69f, 0.735f, 0.757f, 0.761f, 0.754f,
            0.72f, 0.657f, 0.612f, 0.604f, 0.631f, 0.672f, 0.713f, 0.746f, 0.757f, 0.754f, 0.735f, 0.705f,
            0.683f, 0.69f, 0.72f, 0.765f, 0.81f, 0.847f, 0.877f, 0.892f, 0.899f, 0.892f, 0.866f, 0.825f,
            0.761f, 0.69f, 0.616f, 0.541f, 0.545f, 0.53f, 0.5f, 0.56f, 0.683f, 0.806f, 0.914f, 0.97f,
            0.97f, 0.91f, 0.802f, 0.679f, 0.556f, 0.5f, 0.53f, 0.545f, 0.541f, 0.616f, 0.69f, 0.765f,
            0.825f, 0.866f, 0.892f, 0.899f, 0.892f, 0.873f, 0.847f, 0.81f, 0.765f, 0.72f, 0.69f, 0.687f,
            0.705f, 0.735f, 0.754f, 0.757f, 0.743f, 0.713f, 0.668f, 0.627f, 0.604f, 0.612f, 0.66f, 0.72f,
            0.754f, 0.761f, 0.757f, 0.731f, 0.69f, 0.657f, 0.683f, 0.787f, 0.903f, 0.97f, 0.996f, 0.996f
        };

        // Tree families (indices into jump_tree_XX). Rank N shows families 0..N, so every
        // new stage adds one more tree type on the hills.
        static readonly int[][] TreeFamilies =
        {
            new[] { 13 },                 // rank 0: golden round canopy
            new[] { 8 },                  // rank 1: orange mushroom canopy
            new[] { 19 },                 // rank 2: orange ball tree
            new[] { 15, 14 },             // rank 3: trunked broadleaf
            new[] { 0, 1 },               // rank 4: lumpy golden boulders
            new[] { 2, 5, 6, 12 },        // rank 5: swirl / slender trees
            new[] { 16, 17, 18 },         // rank 6
            new[] { 9, 10, 11 },          // rank 7
            new[] { 20, 21, 22 },         // rank 8
            new[] { 4, 3, 7, 23, 24 }     // rank 9: little ones, everything
        };

        void BuildHillTrees(RectTransform track, float tileW, float tileH)
        {
            var progress = GameServices.Instance != null ? GameServices.Instance.Progress : null;
            var rank = Mathf.Clamp(progress != null ? _runStartRank : 0, 0, TreeFamilies.Length - 1);

            // Layout is identical on both tiles so the wrap seam stays invisible.
            const int slots = 14;
            for (var tile = 0; tile < 2; tile++)
            {
                var rng = new System.Random(7919);
                for (var s = 0; s < slots; s++)
                {
                    // Newest family anchors every few slots so a fresh unlock is always visible.
                    var familyIdx = (s % 3 == 0) ? rank : rng.Next(0, rank + 1);
                    var fam = TreeFamilies[familyIdx];
                    var spriteIdx = fam[rng.Next(0, fam.Length)];
                    var jitter = (float)rng.NextDouble();
                    var sizeT = (float)rng.NextDouble();
                    if (rng.NextDouble() < 0.18 && s % 3 != 0)
                        continue;

                    var sprite = UiFactory.JumpTreeSprite(spriteIdx);
                    if (sprite == null)
                        continue;

                    var u = Mathf.Clamp((s + 0.25f + jitter * 0.5f) / slots, 0.03f, 0.97f);
                    var f = u * HillRidge.Length - 0.5f;
                    var i0 = Mathf.Clamp(Mathf.FloorToInt(f), 0, HillRidge.Length - 1);
                    var i1 = Mathf.Min(i0 + 1, HillRidge.Length - 1);
                    var ridge = Mathf.Lerp(HillRidge[i0], HillRidge[i1], Mathf.Clamp01(f - i0));

                    var h = tileH * Mathf.Lerp(0.30f, 0.46f, sizeT);
                    var aspect = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
                    var w = Mathf.Min(h * aspect, tileH * 0.55f);
                    h = w / Mathf.Max(0.1f, aspect);

                    var node = UiFactory.Empty(track, "Tree" + tile + "_" + s,
                        new Vector2(tile * tileW + u * tileW, ridge * tileH - h * 0.14f),
                        new Vector2(w, h));
                    node.anchorMin = node.anchorMax = new Vector2(0f, 0f);
                    node.pivot = new Vector2(0.5f, 0f);
                    var img = node.gameObject.AddComponent<Image>();
                    img.sprite = sprite;
                    img.color = Color.white;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
            }
        }

        static float WrapParallaxOffset(float x, float tileWidth)
        {
            if (tileWidth <= 1f)
                return x;
            while (x <= -tileWidth)
                x += tileWidth;
            while (x > 0f)
                x -= tileWidth;
            return x;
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
            UiFactory.HudClocksChip(parent, "TimerHud", UiFactory.ChipBrown, out _timerText, "60",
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

            // Rank + rank name — top center.
            var rankTitle = GameServices.Instance != null
                ? GameServices.Instance.Progress.RankTitle
                : "Rank 0: Tadpole";
            var rankLabel = UiFactory.Empty(parent, "RankHud", Vector2.zero, new Vector2(520, 44));
            UiFactory.AnchorCorner(rankLabel, new Vector2(0.5f, 1f),
                new Vector2(0f, -(18 + safe.w)), new Vector2(520, 44));
            _rankText = UiFactory.Text(rankLabel, "RankText", rankTitle, 28, UiFactory.RankGold,
                TextAnchor.MiddleCenter, true);

            // Rank segment under title — fills with this rank's stars (5★ = full).
            var vuTrack = UiFactory.Box(parent, "RankSegment", Vector2.zero, new Vector2(280, 14),
                UiFactory.ChipBrownDark, true);
            UiFactory.AnchorCorner(vuTrack, new Vector2(0.5f, 1f),
                new Vector2(0f, -(66 + safe.w)), new Vector2(280, 14));
            var vuFillGo = new GameObject("RankSegmentFill", typeof(RectTransform));
            vuFillGo.transform.SetParent(vuTrack, false);
            var vuRt = vuFillGo.GetComponent<RectTransform>();
            vuRt.anchorMin = new Vector2(0f, 0f);
            vuRt.anchorMax = new Vector2(0.2f, 1f);
            vuRt.offsetMin = new Vector2(2f, 2f);
            vuRt.offsetMax = new Vector2(-2f, -2f);
            _vuFill = vuFillGo.AddComponent<Image>();
            _vuFill.sprite = UiFactory.RoundedSprite;
            _vuFill.type = Image.Type.Sliced;
            _vuFill.color = UiFactory.RankFill;
            RefreshRankSegment();

            // Frog lives under stars (top-left cluster).
            var livesRow = UiFactory.Empty(parent, "LivesHud", Vector2.zero, new Vector2(280, 48));
            UiFactory.AnchorCorner(livesRow, new Vector2(0, 1),
                new Vector2(28 + sides.x, -(152 + safe.w)), new Vector2(280, 48));
            _lifeSlots = new Image[MaxLives];
            var frogLife = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            for (var i = 0; i < MaxLives; i++)
            {
                var life = UiFactory.Empty(livesRow, $"Life{i}", new Vector2(i * 52 - 104, 0),
                    new Vector2(46, 46));
                var img = life.gameObject.AddComponent<Image>();
                img.sprite = frogLife;
                img.color = Color.white;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _lifeSlots[i] = img;
            }

            // Top-right HUD row: mute, settings, help, pause — one size, one spacing, one top line, one style.
            const float hudBtn = 64f;
            const float hudStep = hudBtn + 14f;
            const int hudGlyphSize = 36;
            var hudTopY = -(20 + safe.w);
            var pauseX = -(28 + sides.y);
            var helpX = pauseX - hudStep;
            var settingsX = helpX - hudStep;
            // Mute sits one step left of Settings (PlaceCompactCluster spaces them the same way).
            // Distinct kid-friendly hover colors: sky blue, yellow, green, orange.
            var hoverSky = new Color(0.24f, 0.72f, 1.00f);
            var hoverYellow = new Color(1.00f, 0.82f, 0.16f);
            var hoverGreen = new Color(0.30f, 0.82f, 0.36f);
            var hoverOrange = new Color(1.00f, 0.56f, 0.16f);
            SettingsChrome.PlaceCompactCluster(parent, new Vector2(1, 1),
                new Vector2(settingsX, hudTopY), hudBtn,
                settingsFace: UiFactory.Charcoal, muteFace: UiFactory.Charcoal,
                muteHover: hoverSky, settingsHover: hoverYellow);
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

            var help = UiFactory.GlossyTextButton(parent, "Help", new Vector2(1, 1),
                new Vector2(helpX, hudTopY), new Vector2(hudBtn, hudBtn), "?", hudGlyphSize,
                UiFactory.Charcoal, hoverGreen);
            help.onClick.AddListener(ShowHelp);
            UiKeyboard.WireSubmit(help);

            var pause = UiFactory.GlossyTextButton(parent, "Pause", new Vector2(1, 1),
                new Vector2(pauseX, hudTopY), new Vector2(hudBtn, hudBtn), "||", hudGlyphSize,
                UiFactory.Charcoal, hoverOrange);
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
            _padSequence?.SetScorePressure(_score);
            _padSequence?.ReportSuccess(steps);
            RefreshTimerText();
            RefreshStarsHud();
            RefreshVuMeter();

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
            _padSequence?.ReportFail(attemptedSteps);
            RefreshVuMeter();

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

            _lives = Mathf.Max(0, _lives - 1);
            PersistLives();
            RefreshLivesHud();

            if (_lives <= 0)
            {
                _busy = false;
                FinishByLives();
                yield break;
            }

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
            var frogX = _frog.anchoredPosition.x;
            var targetX = WorldFollowX - frogX;
            if (instant)
            {
                _world.anchoredPosition = new Vector2(targetX, _world.anchoredPosition.y);
                SyncParallaxLayers(frogX);
                return;
            }

            StartCoroutine(SlideWorld(targetX, frogX));
        }

        IEnumerator SlideWorld(float targetX, float frogX)
        {
            var start = _world.anchoredPosition;
            var end = new Vector2(targetX, start.y);
            var startFrogX = _parallaxFrogX;
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 4f;
                var u = Mathf.SmoothStep(0f, 1f, t);
                _world.anchoredPosition = Vector2.Lerp(start, end, u);
                SyncParallaxLayers(Mathf.Lerp(startFrogX, frogX, u));
                yield return null;
            }

            _world.anchoredPosition = end;
            SyncParallaxLayers(frogX);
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
            RefreshRankHud();

            for (var i = 0; i < 5; i++)
            {
                if (_starSlots[i] == null)
                    continue;
                _starSlots[i].sprite = i < stars ? UiFactory.StarFilledSprite : UiFactory.StarEmptySprite;
                _starSlots[i].color = Color.white;
            }
        }

        void RefreshRankSegment()
        {
            if (_vuFill == null)
                return;
            // 5 stars into the current rank = full segment (includes stars already banked + this run).
            var runStars = StarsForScore(_score);
            var into = Mathf.Min(ProgressService.XpPerRank, _runStartStarsInto + runStars);
            var fill = into / (float)ProgressService.XpPerRank;
            var rt = _vuFill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp(fill, 0.04f, 1f), 1f);
            _vuFill.color = UiFactory.RankFill;
        }

        void RefreshVuMeter() => RefreshRankSegment();

        void RefreshLivesHud()
        {
            if (_lifeSlots == null)
                return;

            for (var i = 0; i < _lifeSlots.Length; i++)
            {
                if (_lifeSlots[i] == null)
                    continue;
                // Left-to-right: filled for remaining lives, faded for lost lives.
                var alive = i < _lives;
                _lifeSlots[i].color = alive
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.22f);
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

        void ShowResult(int stars, float scoreOrTime, bool gameOver, bool didRankUp = false)
        {
            if (_resultRoot != null)
                Destroy(_resultRoot);

            var progress = GameServices.Instance != null ? GameServices.Instance.Progress : null;
            var showRankCongrats = didRankUp && !gameOver && !_diedFromLives && progress != null;

            _resultRoot = new GameObject("Result");
            _resultRoot.transform.SetParent(_canvas.transform, false);
            var dim = UiFactory.Panel(_resultRoot.transform, "Dim", new Color(0, 0, 0, 0.55f));

            string title;
            if (gameOver || _diedFromLives)
                title = "GAME OVER";
            else if (showRankCongrats)
                title = GameRulesOverlay.VisualRtl("כל הכבוד!");
            else if (stars > 0)
                title = "Great jump!";
            else
                title = "Time's up!";

            var popupSprite = UiFactory.JumpResultPopupSprite;
            if (popupSprite != null)
            {
                const float popupW = 920f;
                var aspect = popupSprite.rect.height / Mathf.Max(1f, popupSprite.rect.width);
                var popupH = popupW * aspect;
                var modal = UiFactory.Empty(dim, "Modal", Vector2.zero, new Vector2(popupW, popupH));
                var bgImg = modal.gameObject.AddComponent<Image>();
                bgImg.sprite = popupSprite;
                bgImg.color = Color.white;
                bgImg.preserveAspect = true;
                bgImg.raycastTarget = false;

                // Top golden ribbon title — centered horizontally & vertically inside the banner.
                UiFactory.CartoonText(
                    UiFactory.Box(modal, "Title", new Vector2(-12f, popupH * 0.428f), new Vector2(440, 74), Color.clear),
                    "TitleText", title, 42, UiFactory.CartoonGreen, TextAnchor.MiddleCenter, outlinePx: 2f);

                // Rank name + whether the player advanced to the next rank.
                string rankLine;
                if (showRankCongrats)
                {
                    var reachedTitle = progress.RankIndex > _runStartRank
                        ? progress.RankTitle
                        : progress.RankTitleAt(Mathf.Min(_runStartRank + 1, 9));
                    rankLine = GameRulesOverlay.VisualRtl($"עלית לשלב הבא! {reachedTitle}");
                }
                else
                {
                    var curTitle = progress != null ? progress.RankTitleAt(_runStartRank) : "Rank 1";
                    var starsLeft = progress != null
                        ? Mathf.Max(1, ProgressService.XpPerRank - progress.RankStarsIntoCurrent)
                        : ProgressService.XpPerRank;
                    rankLine = GameRulesOverlay.VisualRtl($"{curTitle} • עוד {starsLeft} כוכבים לשלב הבא");
                }

                UiFactory.CartoonText(
                    UiFactory.Box(modal, "RankInfo", new Vector2(0, popupH * 0.235f), new Vector2(680, 48), Color.clear),
                    "RankInfoText", rankLine, 26, UiFactory.CartoonGreen, TextAnchor.MiddleCenter, outlinePx: 2f);

                // Score + remaining lives.
                var statsLine = GameRulesOverlay.VisualRtl(
                    $"ניקוד: {(int)scoreOrTime}   •   חיים שנותרו: {_lives}/{MaxLives}");
                UiFactory.CartoonText(
                    UiFactory.Box(modal, "Stats", new Vector2(0, popupH * 0.145f), new Vector2(640, 46), Color.clear),
                    "StatsText", statsLine, 28, UiFactory.CartoonGreen, TextAnchor.MiddleCenter, outlinePx: 2f);

                // Frog progress feedback.
                string feedback;
                if (showRankCongrats)
                    feedback = "הצפרדע שלך התקדמה לשלב חדש!";
                else if (gameOver || _diedFromLives)
                    feedback = "נגמרו החיים — נסו שוב ותגיעו רחוק יותר!";
                else if (stars >= 3)
                    feedback = "קפיצות אלופות! הצפרדע טסה קדימה!";
                else if (stars >= 1)
                    feedback = "התקדמות יפה! עוד קצת ותעלו שלב!";
                else
                    feedback = "כל הכבוד על הניסיון — נסו שוב!";

                UiFactory.CartoonText(
                    UiFactory.Box(modal, "Feedback", new Vector2(0, popupH * 0.060f), new Vector2(660, 44), Color.clear),
                    "FeedbackText", GameRulesOverlay.VisualRtl(feedback), 24, UiFactory.CartoonGreen,
                    TextAnchor.MiddleCenter, outlinePx: 2f);

                // Five stars row (active golden + inactive stars, cleanly rendered on parchment).
                var starRow = UiFactory.Box(modal, "Stars", new Vector2(0, -popupH * 0.080f),
                    new Vector2(460, 82), Color.clear);
                for (var i = 0; i < 5; i++)
                {
                    var s = UiFactory.Empty(starRow, $"S{i}", new Vector2((i - 2) * 80f, 0), new Vector2(68, 68));
                    var img = s.gameObject.AddComponent<Image>();
                    img.sprite = i < stars ? UiFactory.StarFilledSprite : UiFactory.StarEmptySprite;
                    img.color = Color.white;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }

                // Transparent hit areas over the baked blue (Retry) and gold (Back) buttons.
                var btnY = -popupH * 0.260f;
                var btnX = popupW * 0.146f;
                var again = CreatePopupSlotButton(modal, "Again", new Vector2(-btnX, btnY),
                    new Vector2(236f, 82f), "Retry", 32);
                again.onClick.AddListener(() => GameFlow.Instance.RetryJumpTheFrog());

                var back = CreatePopupSlotButton(modal, "Back", new Vector2(btnX, btnY),
                    new Vector2(236f, 82f), "Back", 32);
                back.onClick.AddListener(() => GameFlow.Instance.ShowCarousel());

                UiKeyboard.WireSubmit(again, activateWhenUnfocused: true);
                UiKeyboard.WireSubmit(back);
                UiKeyboard.FocusSelectable(again);
                return;
            }

            // Fallback modal if jump_result_popup.png is missing.
            var modalH = showRankCongrats ? 520f : 420f;
            var fallback = UiFactory.Box(dim, "Modal", Vector2.zero, new Vector2(640, modalH),
                UiFactory.Cream);

            var titleY = showRankCongrats ? 180f : 140f;
            UiFactory.CartoonText(
                UiFactory.Box(fallback, "Title", new Vector2(0, titleY), new Vector2(560, 60), Color.clear),
                "TitleText", title, 44, UiFactory.CartoonGreen, TextAnchor.MiddleCenter, outlinePx: 2f);

            if (showRankCongrats)
            {
                var reachedTitle = progress.RankIndex > _runStartRank
                    ? progress.RankTitle
                    : progress.RankTitleAt(Mathf.Min(_runStartRank + 1, 9));
                UiFactory.CartoonText(
                    UiFactory.Box(fallback, "RankUp", new Vector2(0, 118), new Vector2(580, 50), Color.clear),
                    "RankUpText",
                    GameRulesOverlay.VisualRtl($"הגעת לשלב {reachedTitle}"),
                    30, UiFactory.CartoonGreen, TextAnchor.MiddleCenter, outlinePx: 2f);
            }

            var scoreY = showRankCongrats ? 58f : 70f;
            UiFactory.CartoonText(
                UiFactory.Box(fallback, "Score", new Vector2(0, scoreY), new Vector2(420, 40), Color.clear),
                "ScoreText", GameRulesOverlay.VisualRtl($"ניקוד: {(int)scoreOrTime}"), 32, UiFactory.CartoonGreen,
                TextAnchor.MiddleCenter, outlinePx: 2f);

            var starsY = showRankCongrats ? -10f : 0f;
            var starRowFb = UiFactory.Box(fallback, "Stars", new Vector2(0, starsY), new Vector2(360, 50), Color.clear);
            for (var i = 0; i < 5; i++)
            {
                var s = UiFactory.Empty(starRowFb, $"S{i}", new Vector2((i - 2) * 55, 0), new Vector2(48, 48));
                var img = s.gameObject.AddComponent<Image>();
                img.sprite = i < stars ? UiFactory.StarFilledSprite : UiFactory.StarEmptySprite;
                img.color = Color.white;
                img.preserveAspect = true;
            }

            var fbBtnY = showRankCongrats ? -160f : -140f;
            var againFb = UiFactory.Button(fallback, "Again", new Vector2(-140, fbBtnY), new Vector2(220, 70),
                UiFactory.SkyBlue, "Retry", 30);
            againFb.onClick.AddListener(() => GameFlow.Instance.RetryJumpTheFrog());

            var backFb = UiFactory.Button(fallback, "Back", new Vector2(140, fbBtnY), new Vector2(220, 70),
                UiFactory.Charcoal, "Back", 30);
            backFb.onClick.AddListener(() => GameFlow.Instance.ShowCarousel());
            UiKeyboard.WireSubmit(againFb, activateWhenUnfocused: true);
            UiKeyboard.WireSubmit(backFb);
            UiKeyboard.FocusSelectable(againFb);
        }

        static Button CreatePopupSlotButton(Transform parent, string name, Vector2 pos, Vector2 size,
            string label, int fontSize)
        {
            var rt = UiFactory.Box(parent, name, pos, size, Color.white, true);
            var img = rt.GetComponent<Image>();
            img.color = Color.white;
            var btn = rt.gameObject.AddComponent<Button>();
            var c = btn.colors;
            c.normalColor = new Color(1f, 1f, 1f, 0f);
            c.highlightedColor = new Color(1f, 1f, 1f, 0.22f);
            c.selectedColor = new Color(1f, 1f, 1f, 0.22f);
            c.pressedColor = new Color(0f, 0f, 0f, 0.18f);
            btn.colors = c;
            UiFactory.CartoonText(rt, "Label", label, fontSize, UiFactory.CartoonGreen,
                TextAnchor.MiddleCenter, outlinePx: 2f, hardShadow: false);
            return btn;
        }
    }
}
