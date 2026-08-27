using System.Collections;
using TapTheFrog.Core;
using TapTheFrog.Data;
using TapTheFrog.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.MiniGames.JumpTheFrog
{
    public class JumpTheFrogGame : MonoBehaviour, IMiniGame
    {
        public string GameId => "jump_the_frog";

        const int PadCount = 8;
        const float PadSpacing = 160f;

        MiniGameDef _def;
        Canvas _canvas;
        RectTransform _world;
        RectTransform _frog;
        Image[] _pads;
        Text _timerText;
        Image[] _starSlots;
        GameObject _pauseRoot;
        GameObject _resultRoot;

        int _frogIndex;
        float _elapsed;
        bool _running;
        bool _paused;
        bool _finished;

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

            BuildUi();
            StartGame();
        }

        public void StartGame()
        {
            _frogIndex = 0;
            _elapsed = 0f;
            _running = true;
            _paused = false;
            _finished = false;
            PlaceFrogInstant();
            RefreshStarsHud(0);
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
            if (!_running || _paused || _finished)
                return;

            _elapsed += Time.deltaTime;
            if (_timerText != null)
                _timerText.text = _elapsed.ToString("0.00");
        }

        void BuildUi()
        {
            _canvas = UiFactory.CreateCanvas("JumpCanvas");
            _canvas.transform.SetParent(transform, false);

            // Background layers
            UiFactory.Panel(_canvas.transform, "Sky", new Color(0.55f, 0.82f, 0.95f));
            UiFactory.Box(_canvas.transform, "Hills", new Vector2(0, -80), new Vector2(2200, 500),
                new Color(0.95f, 0.78f, 0.25f));
            UiFactory.Box(_canvas.transform, "Water", new Vector2(0, -280), new Vector2(2200, 420),
                new Color(0.2f, 0.55f, 0.95f));

            _world = UiFactory.Box(_canvas.transform, "World", new Vector2(0, -120), new Vector2(1600, 300),
                Color.clear);

            _pads = new Image[PadCount];
            for (var i = 0; i < PadCount; i++)
            {
                var pad = UiFactory.Box(_world, $"Pad{i}", new Vector2((i - 1) * PadSpacing, -40),
                    new Vector2(110, 50), new Color(0.2f, 0.7f, 0.25f));
                _pads[i] = pad.GetComponent<Image>();
            }

            _frog = UiFactory.Box(_world, "Frog", Vector2.zero, new Vector2(110, 110), Color.clear);
            var frogImg = _frog.GetComponent<Image>();
            frogImg.sprite = UiFactory.FrogSprite();
            frogImg.color = Color.white;
            frogImg.preserveAspect = true;

            // HUD
            var timerBox = UiFactory.Box(_canvas.transform, "Timer", Vector2.zero, new Vector2(180, 60),
                new Color(0.15f, 0.15f, 0.2f, 0.85f));
            UiFactory.AnchorCorner(timerBox, new Vector2(0, 1), new Vector2(24, -20), new Vector2(180, 60));
            _timerText = UiFactory.Text(timerBox, "TimerText", "0.00", 34, Color.white);

            var starsRow = UiFactory.Box(_canvas.transform, "StarsHud", Vector2.zero, new Vector2(220, 40),
                Color.clear);
            UiFactory.AnchorCorner(starsRow, new Vector2(0, 1), new Vector2(24, -90), new Vector2(220, 40));
            _starSlots = new Image[5];
            for (var i = 0; i < 5; i++)
            {
                var s = UiFactory.Box(starsRow, $"S{i}", new Vector2(i * 42 - 84, 0), new Vector2(36, 36),
                    Color.clear);
                var t = UiFactory.Text(s, "T", "*", 28, new Color(0.55f, 0.55f, 0.55f));
                _starSlots[i] = s.GetComponent<Image>();
                _starSlots[i].color = Color.clear;
                // keep text reference via child
                t.name = "StarGlyph";
            }

            var help = UiFactory.Button(_canvas.transform, "Help", Vector2.zero, new Vector2(64, 64),
                new Color(0.15f, 0.15f, 0.2f, 0.9f), "?", 34);
            UiFactory.AnchorCorner(help.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-100, -20),
                new Vector2(64, 64));
            help.onClick.AddListener(ShowHelp);

            var pause = UiFactory.Button(_canvas.transform, "Pause", Vector2.zero, new Vector2(64, 64),
                new Color(0.15f, 0.15f, 0.2f, 0.9f), "||", 28);
            UiFactory.AnchorCorner(pause.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-28, -20),
                new Vector2(64, 64));
            pause.onClick.AddListener(() =>
            {
                if (_finished)
                    return;
                ShowPauseMenu(true);
            });

            var jump1 = UiFactory.Button(_canvas.transform, "Jump1", Vector2.zero, new Vector2(220, 120),
                new Color(1f, 0.85f, 0.2f), "o -> o", 36);
            UiFactory.AnchorCorner(jump1.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(40, 40),
                new Vector2(220, 120));
            var j1Label = jump1.GetComponentInChildren<Text>();
            if (j1Label != null)
                j1Label.color = new Color(0.85f, 0.4f, 0.1f);
            jump1.onClick.AddListener(() => TryJump(1));

            var jump2 = UiFactory.Button(_canvas.transform, "Jump2", Vector2.zero, new Vector2(220, 120),
                new Color(1f, 0.85f, 0.2f), "o => o", 36);
            UiFactory.AnchorCorner(jump2.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(-40, 40),
                new Vector2(220, 120));
            var j2Label = jump2.GetComponentInChildren<Text>();
            if (j2Label != null)
                j2Label.color = new Color(0.85f, 0.4f, 0.1f);
            jump2.onClick.AddListener(() => TryJump(2));
        }

        void TryJump(int steps)
        {
            if (!_running || _paused || _finished)
                return;

            var next = _frogIndex + steps;
            if (next >= PadCount)
            {
                _finished = true;
                FailGame();
                return;
            }

            GameServices.Instance.Audio.PlayClick();
            _frogIndex = next;
            var reachedEnd = _frogIndex == PadCount - 1;
            if (reachedEnd)
            {
                _running = false;
                _finished = true;
            }

            StartCoroutine(AnimateFrog(reachedEnd));
        }

        IEnumerator AnimateFrog(bool completeAfter)
        {
            var start = _frog.anchoredPosition;
            var end = PadPosition(_frogIndex);
            var t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 6f;
                var p = Mathf.SmoothStep(0f, 1f, t);
                var pos = Vector2.Lerp(start, end, p);
                pos.y += Mathf.Sin(p * Mathf.PI) * 70f;
                _frog.anchoredPosition = pos;
                yield return null;
            }

            _frog.anchoredPosition = end;
            if (completeAfter)
                CompleteGame(_elapsed);
        }

        void PlaceFrogInstant()
        {
            _frog.anchoredPosition = PadPosition(0);
        }

        Vector2 PadPosition(int index)
        {
            return new Vector2((index - 1) * PadSpacing, 20f);
        }

        void RefreshStarsHud(int previewStars)
        {
            // Live preview based on current time thresholds while playing
            var stars = previewStars;
            if (_running && _def != null)
                stars = _def.StarsForTime(_elapsed);

            for (var i = 0; i < 5; i++)
            {
                var glyph = _starSlots[i].transform.Find("StarGlyph")?.GetComponent<Text>();
                if (glyph != null)
                    glyph.color = i < stars ? new Color(1f, 0.85f, 0.15f) : new Color(0.55f, 0.55f, 0.55f);
            }
        }

        void LateUpdate()
        {
            if (_running && !_paused)
                RefreshStarsHud(0);
        }

        void ShowHelp()
        {
            PauseGame(true);
            if (_pauseRoot != null)
                Destroy(_pauseRoot);

            _pauseRoot = new GameObject("Help");
            _pauseRoot.transform.SetParent(_canvas.transform, false);
            var dim = UiFactory.Panel(_pauseRoot.transform, "Dim", new Color(0, 0, 0, 0.55f));
            var modal = UiFactory.Box(dim, "Modal", Vector2.zero, new Vector2(700, 360),
                new Color(0.2f, 0.2f, 0.25f));
            UiFactory.Text(UiFactory.Box(modal, "T", new Vector2(0, 80), new Vector2(620, 180), Color.clear),
                "HelpText",
                "Jump across lily pads as fast as you can!\nLeft = jump 1 pad. Right = jump 2 pads.\nFaster times earn more stars.",
                30, Color.white);
            var ok = UiFactory.Button(modal, "OK", new Vector2(0, -120), new Vector2(200, 70),
                new Color(0.35f, 0.8f, 0.3f), "OK", 32);
            ok.onClick.AddListener(() =>
            {
                Destroy(_pauseRoot);
                _pauseRoot = null;
                PauseGame(false);
            });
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
                new Color(0.2f, 0.2f, 0.25f));
            UiFactory.Text(UiFactory.Box(modal, "T", new Vector2(0, 100), new Vector2(400, 60), Color.clear),
                "Paused", "Paused", 48, Color.white);

            var resume = UiFactory.Button(modal, "Resume", new Vector2(0, 10), new Vector2(240, 70),
                new Color(0.35f, 0.8f, 0.3f), "Resume", 32);
            resume.onClick.AddListener(() => ShowPauseMenu(false));

            var quit = UiFactory.Button(modal, "Quit", new Vector2(0, -100), new Vector2(240, 70),
                new Color(0.85f, 0.35f, 0.25f), "Quit", 32);
            quit.onClick.AddListener(() => GameFlow.Instance.ShowCarousel());
        }

        void ShowResult(int stars, float time)
        {
            if (_resultRoot != null)
                Destroy(_resultRoot);

            _resultRoot = new GameObject("Result");
            _resultRoot.transform.SetParent(_canvas.transform, false);
            var dim = UiFactory.Panel(_resultRoot.transform, "Dim", new Color(0, 0, 0, 0.55f));
            var modal = UiFactory.Box(dim, "Modal", Vector2.zero, new Vector2(640, 420),
                new Color(1f, 0.72f, 0.25f));

            var title = stars > 0 ? "Great jump!" : "Missed!";
            UiFactory.Text(UiFactory.Box(modal, "Title", new Vector2(0, 140), new Vector2(500, 60), Color.clear),
                "TitleText", title, 44, Color.white);
            UiFactory.Text(UiFactory.Box(modal, "Time", new Vector2(0, 70), new Vector2(400, 40), Color.clear),
                "TimeText", $"Time: {time:0.00}s", 30, Color.white);

            var starRow = UiFactory.Box(modal, "Stars", new Vector2(0, 0), new Vector2(360, 50), Color.clear);
            for (var i = 0; i < 5; i++)
            {
                var s = UiFactory.Box(starRow, $"S{i}", new Vector2((i - 2) * 55, 0), new Vector2(48, 48),
                    Color.clear);
                UiFactory.Text(s, "T", "*", 40, i < stars ? new Color(1f, 0.85f, 0.15f) : new Color(0.4f, 0.4f, 0.4f));
            }

            var again = UiFactory.Button(modal, "Again", new Vector2(-140, -140), new Vector2(220, 70),
                new Color(0.35f, 0.8f, 0.3f), "Retry", 30);
            again.onClick.AddListener(() => GameFlow.Instance.RetryJumpTheFrog());

            var back = UiFactory.Button(modal, "Back", new Vector2(140, -140), new Vector2(220, 70),
                new Color(0.45f, 0.28f, 0.15f), "Back", 30);
            back.onClick.AddListener(() => GameFlow.Instance.ShowCarousel());
        }
    }
}
