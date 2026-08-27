using System.Collections.Generic;
using TapTheFrog.Core;
using TapTheFrog.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    public class CarouselScreen : MonoBehaviour
    {
        const float CardSpacing = 620f;
        const float FocusScale = 1f;
        const float SideScale = 0.82f;

        IReadOnlyList<MiniGameDef> _games;
        int _index = 1;
        RectTransform _track;
        Text _titleText;
        Text _starsHud;
        Text _clocksHud;
        readonly List<Image> _dots = new List<Image>();
        readonly List<RectTransform> _cards = new List<RectTransform>();
        readonly List<CanvasGroup> _cardGroups = new List<CanvasGroup>();
        bool _dragging;
        float _dragStartX;
        float _trackStartX;
        float _snapX;

        void Start()
        {
            _games = MiniGameCatalog.CreateDefaultCatalog();
            for (var i = 0; i < _games.Count; i++)
            {
                if (_games[i].id == "jump_the_frog")
                {
                    _index = i;
                    break;
                }
            }

            var canvas = UiFactory.CreateCanvas("CarouselCanvas");
            canvas.transform.SetParent(transform, false);

            UiFactory.GradientBackground(canvas.transform, "Bg", UiFactory.WarmBgTop, UiFactory.WarmBgBottom);
            BuildSilhouettes(canvas.transform);
            BuildHud(canvas.transform);
            BuildTrack(canvas.transform);
            BuildDots(canvas.transform);
            BuildBack(canvas.transform);
            Refresh(true);
        }

        void BuildSilhouettes(Transform parent)
        {
            // Soft frog ghosts in the warm background, matching reference atmosphere.
            for (var i = 0; i < 4; i++)
            {
                var x = -700 + i * 460;
                var y = (i % 2 == 0) ? 80 : -60;
                var sil = UiFactory.Box(parent, "Sil" + i, new Vector2(x, y), new Vector2(220, 220), Color.clear);
                var img = sil.GetComponent<Image>();
                img.sprite = UiFactory.FrogSideSprite();
                img.color = new Color(1f, 0.75f, 0.35f, 0.14f);
                img.preserveAspect = true;
                sil.localEulerAngles = new Vector3(0, 0, i % 2 == 0 ? -8 : 10);
            }
        }

        void BuildHud(Transform parent)
        {
            // Clocks chip
            var clocks = UiFactory.GlossyChip(parent, "Clocks", new Vector2(0, 1), new Vector2(28, -22),
                new Vector2(200, 72));
            var clockIcon = UiFactory.Box(clocks, "Icon", new Vector2(-62, 0), new Vector2(48, 48), Color.clear);
            var cImg = clockIcon.GetComponent<Image>();
            cImg.sprite = UiFactory.ClockIconSprite;
            cImg.color = Color.white;
            cImg.preserveAspect = true;
            _clocksHud = UiFactory.Text(UiFactory.Box(clocks, "Label", new Vector2(28, 0), new Vector2(110, 50), Color.clear),
                "T", "x " + GameServices.Instance.Clocks.Clocks, 34, Color.white);

            // Title
            var titleBox = UiFactory.Box(parent, "Title", new Vector2(0, 430), new Vector2(900, 90), Color.clear);
            _titleText = UiFactory.Text(titleBox, "TitleText", "Jump the Frog", 56, Color.white,
                TextAnchor.MiddleCenter, true);

            // Stars chip
            var stars = UiFactory.GlossyChip(parent, "Stars", new Vector2(1, 1), new Vector2(-100, -22),
                new Vector2(170, 72));
            _starsHud = UiFactory.Text(UiFactory.Box(stars, "Label", new Vector2(-16, 0), new Vector2(100, 50), Color.clear),
                "S",
                GameServices.Instance.Progress.TotalStars + "/" + GameServices.Instance.Progress.MaxStars,
                30, Color.white);
            var starIcon = UiFactory.Box(stars, "StarIcon", new Vector2(52, 0), new Vector2(44, 44), Color.clear);
            var sImg = starIcon.GetComponent<Image>();
            sImg.sprite = UiFactory.StarFilledSprite;
            sImg.color = Color.white;
            sImg.preserveAspect = true;

            // Close
            var close = UiFactory.Button(parent, "Close", Vector2.zero, new Vector2(64, 64), UiFactory.CloseBlue, "X",
                32, true);
            UiFactory.AnchorCorner(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-22, -24),
                new Vector2(64, 64));
            close.onClick.AddListener(() => GameFlow.Instance.ShowHub());
        }

        void BuildTrack(Transform parent)
        {
            var viewport = UiFactory.Box(parent, "Viewport", new Vector2(0, 20), new Vector2(1600, 680), Color.clear);
            viewport.gameObject.AddComponent<RectMask2D>();

            _track = new GameObject("Track", typeof(RectTransform)).GetComponent<RectTransform>();
            _track.SetParent(viewport, false);
            UiFactory.Stretch(_track);

            var drag = viewport.gameObject.AddComponent<CarouselDrag>();
            drag.Owner = this;

            for (var i = 0; i < _games.Count; i++)
                _cards.Add(CreateCard(_track, _games[i]));
        }

        RectTransform CreateCard(Transform parent, MiniGameDef def)
        {
            // Drop shadow under card
            var root = UiFactory.Box(parent, "Card_" + def.id, Vector2.zero, new Vector2(560, 600), Color.clear);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            _cardGroups.Add(group);

            var shadow = UiFactory.Box(root, "Shadow", new Vector2(0, -14), new Vector2(540, 560),
                new Color(0f, 0f, 0f, 0.28f), true);

            // Thick lime frame (glossy plastic look)
            var frame = UiFactory.Box(root, "Frame", Vector2.zero, new Vector2(540, 580), UiFactory.LimeBorder, true);
            var frameDark = UiFactory.Box(frame, "FrameInset", new Vector2(0, -4), new Vector2(500, 540),
                UiFactory.LimeBorderDark, true);
            var frameFace = UiFactory.Box(frame, "FrameFace", new Vector2(0, 4), new Vector2(500, 530),
                UiFactory.LimeBorder, true);

            // Top gloss highlight on border
            UiFactory.Box(frameFace, "Gloss", new Vector2(0, 220), new Vector2(420, 50),
                new Color(1f, 1f, 1f, 0.28f), true);

            // Preview window
            var previewFrame = UiFactory.Box(frameFace, "PreviewFrame", new Vector2(0, 55), new Vector2(430, 360),
                new Color(0.2f, 0.5f, 0.12f), true);
            var preview = UiFactory.Box(previewFrame, "Preview", Vector2.zero, new Vector2(400, 330), Color.white,
                true);
            var pImg = preview.GetComponent<Image>();
            pImg.sprite = UiFactory.PondPreviewSprite();
            pImg.color = Color.white;
            pImg.preserveAspect = true;

            // Tint preview slightly by game accent
            var accentWash = UiFactory.Box(preview, "Wash", new Vector2(0, -110), new Vector2(400, 90),
                new Color(def.accentColor.r, def.accentColor.g, def.accentColor.b, 0.15f), true);

            // Star row (recessed slots)
            var starsRow = UiFactory.Box(frameFace, "Stars", new Vector2(0, -215), new Vector2(420, 70), Color.clear);
            var earned = GameServices.Instance.Progress.GetStars(def.id);
            for (var s = 0; s < 5; s++)
            {
                var slot = UiFactory.Box(starsRow, "Slot" + s, new Vector2((s - 2) * 72f, 0), new Vector2(62, 62),
                    new Color(0.22f, 0.48f, 0.12f, 0.9f), true);
                var star = UiFactory.Box(slot, "Star", Vector2.zero, new Vector2(52, 52), Color.clear);
                var img = star.GetComponent<Image>();
                img.sprite = s < earned ? UiFactory.StarFilledSprite : UiFactory.StarEmptySprite;
                img.color = Color.white;
                img.preserveAspect = true;
            }

            if (!def.isAvailable)
            {
                var lockOverlay = UiFactory.Box(frameFace, "Lock", Vector2.zero, new Vector2(500, 530),
                    new Color(0, 0, 0, 0.4f), true);
                UiFactory.Text(lockOverlay, "Soon", "Coming soon", 36, Color.white, TextAnchor.MiddleCenter, true);
            }
            else
            {
                // Whole card is tappable (matches reference — no separate PLAY chip)
                var hit = frameFace.gameObject.AddComponent<Button>();
                var colors = hit.colors;
                colors.highlightedColor = new Color(1f, 1f, 1f, 0.15f);
                colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 0.2f);
                colors.colorMultiplier = 1f;
                hit.colors = colors;
                hit.targetGraphic = frameFace.GetComponent<Image>();
                var captured = def;
                hit.onClick.AddListener(() =>
                {
                    if (_dragging)
                        return;
                    GameServices.Instance.Audio.PlayClick();
                    GameFlow.Instance.PlaySelected(captured);
                });
            }

            return root;
        }

        void BuildDots(Transform parent)
        {
            var row = UiFactory.Box(parent, "Dots", new Vector2(40, -430), new Vector2(700, 36), Color.clear);
            var count = Mathf.Max(_games.Count, 8);
            for (var i = 0; i < count; i++)
            {
                var x = (i - (count - 1) * 0.5f) * 34f;
                var dot = UiFactory.Box(row, "D" + i, new Vector2(x, 0), new Vector2(18, 18),
                    new Color(0.45f, 0.28f, 0.14f), true);
                _dots.Add(dot.GetComponent<Image>());
            }
        }

        void BuildBack(Transform parent)
        {
            var back = UiFactory.GlossyChip(parent, "Back", new Vector2(0, 0), new Vector2(28, 28),
                new Vector2(110, 100));
            var arrow = UiFactory.Box(back, "Arrow", Vector2.zero, new Vector2(70, 70), Color.clear);
            var img = arrow.GetComponent<Image>();
            img.sprite = UiFactory.ArrowLeftSprite;
            img.color = Color.white;
            img.preserveAspect = true;

            var btn = back.gameObject.AddComponent<Button>();
            btn.targetGraphic = back.GetComponent<Image>();
            btn.onClick.AddListener(() => GameFlow.Instance.ShowHub());
        }

        public void BeginDrag(float screenX)
        {
            _dragging = true;
            _dragStartX = screenX;
            _trackStartX = _track.anchoredPosition.x;
        }

        public void Drag(float screenX)
        {
            if (!_dragging)
                return;
            var dx = (screenX - _dragStartX) * 1.15f;
            _track.anchoredPosition = new Vector2(_trackStartX + dx, 0);
            UpdateCardMotionVisuals();
        }

        public void EndDrag()
        {
            if (!_dragging)
                return;
            _dragging = false;
            var offset = _track.anchoredPosition.x - (-_index * CardSpacing);
            if (offset < -100)
                _index = Mathf.Min(_games.Count - 1, _index + 1);
            else if (offset > 100)
                _index = Mathf.Max(0, _index - 1);
            Refresh(false);
        }

        void Refresh(bool instant)
        {
            _index = Mathf.Clamp(_index, 0, _games.Count - 1);
            var def = _games[_index];
            if (_titleText != null)
                _titleText.text = def.title;

            _snapX = -_index * CardSpacing;
            if (instant && _track != null)
                _track.anchoredPosition = new Vector2(_snapX, 0);

            for (var i = 0; i < _cards.Count; i++)
            {
                _cards[i].anchoredPosition = new Vector2(i * CardSpacing, 0);
                var dist = Mathf.Abs(i - _index);
                var scale = dist == 0 ? FocusScale : SideScale;
                _cards[i].localScale = Vector3.one * scale;
                if (i < _cardGroups.Count)
                    _cardGroups[i].alpha = dist == 0 ? 1f : 0.92f;
            }

            for (var i = 0; i < _dots.Count; i++)
            {
                var active = i == _index;
                _dots[i].color = active
                    ? new Color(1f, 0.75f, 0.15f)
                    : new Color(0.45f, 0.28f, 0.14f);
                _dots[i].rectTransform.sizeDelta = active ? new Vector2(26, 26) : new Vector2(16, 16);
            }

            if (_clocksHud != null)
                _clocksHud.text = "x " + GameServices.Instance.Clocks.Clocks;
            if (_starsHud != null)
                _starsHud.text = GameServices.Instance.Progress.TotalStars + "/" +
                                 GameServices.Instance.Progress.MaxStars;
        }

        void UpdateCardMotionVisuals()
        {
            if (_track == null)
                return;
            var center = -_track.anchoredPosition.x / CardSpacing;
            for (var i = 0; i < _cards.Count; i++)
            {
                var dist = Mathf.Abs(i - center);
                var scale = Mathf.Lerp(FocusScale, SideScale, Mathf.Clamp01(dist));
                _cards[i].localScale = Vector3.one * scale;
            }
        }

        void Update()
        {
            if (_track == null)
                return;

            if (!_dragging)
            {
                var pos = _track.anchoredPosition;
                pos.x = Mathf.Lerp(pos.x, _snapX, Time.deltaTime * 12f);
                _track.anchoredPosition = pos;
                UpdateCardMotionVisuals();
            }
        }
    }

    public class CarouselDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public CarouselScreen Owner;

        public void OnBeginDrag(PointerEventData eventData) => Owner?.BeginDrag(eventData.position.x);
        public void OnDrag(PointerEventData eventData) => Owner?.Drag(eventData.position.x);
        public void OnEndDrag(PointerEventData eventData) => Owner?.EndDrag();
    }
}
