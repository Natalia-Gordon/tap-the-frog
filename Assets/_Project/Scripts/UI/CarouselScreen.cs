using System.Collections.Generic;
using TapTheFrog.Core;
using TapTheFrog.Data;
using TapTheFrog.Services;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    public class CarouselScreen : MonoBehaviour
    {
        const float CardWidth = 580f;
        const float CardHeight = 640f;
        const float CardGap = 32f;
        static float CardSpacing => CardWidth * 0.5f * (FocusScale + SideScale) + CardGap;
        const float FocusScale = 1.08f;
        const float SideScale = 0.80f;
        const float SnapDragThreshold = 100f;
        const float AnimSmoothTime = 0.22f;
        const float ScreenPad = 16f;

        // Layout from UiFactory.GameCardPreviewLayout (1024×986 baked frame).
        const float TitleBandTop = 0.179f;
        const float StarsBandTop = 0.768f;
        const float StarSpacing = 52f;
        const float StarSize = 52f;

        sealed class CardProgressUi
        {
            public string GameId;
            public Image[] StarImages;
            public Text LevelText;
        }

        IReadOnlyList<MiniGameDef> _games;
        int _index = 1;
        RectTransform _track;
        Text _titleText;
        Text _starsHud;
        Text _livesHud;
        Text _clocksHud;
        Image _prevArrow;
        Image _nextArrow;
        readonly List<Image> _dots = new List<Image>();
        readonly List<RectTransform> _cards = new List<RectTransform>();
        readonly List<CanvasGroup> _cardGroups = new List<CanvasGroup>();
        readonly List<CardProgressUi> _cardProgress = new List<CardProgressUi>();
        bool _dragging;
        float _dragStartX;
        float _scrollStartOffset;
        float _scrollOffset;
        float _scrollVelocity;
        RectTransform _viewport;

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

            UiFactory.CarouselPageBackground(canvas.transform, "Bg");
            BuildSilhouettes(canvas.transform);
            BuildHud(canvas.transform);
            BuildTrack(canvas.transform);
            BuildDots(canvas.transform);
            BuildNavBar(canvas.transform);
            Refresh(true);

            var progress = GameServices.Instance.Progress;
            progress.OnChanged += OnProgressChanged;

            if (GameFlow.Instance.PendingNoClocksFlash)
            {
                GameFlow.Instance.PendingNoClocksFlash = false;
                FlashNoClocks();
            }
        }

        void OnDestroy()
        {
            var services = GameServices.Instance;
            if (services != null)
                services.Progress.OnChanged -= OnProgressChanged;
        }

        void OnProgressChanged() => Refresh(false);

        void BuildSilhouettes(Transform parent)
        {
            PlaceSilhouette(parent, "SilL1", new Vector2(-620, 40), new Vector2(260, 260), 0.11f, -12f);
            PlaceSilhouette(parent, "SilL2", new Vector2(-480, -160), new Vector2(180, 180), 0.08f, 8f);
            PlaceSilhouette(parent, "SilR1", new Vector2(640, 20), new Vector2(280, 280), 0.12f, 10f);
            PlaceSilhouette(parent, "SilR2", new Vector2(470, -180), new Vector2(170, 170), 0.08f, -6f);
        }

        static void PlaceSilhouette(Transform parent, string name, Vector2 pos, Vector2 size, float alpha,
            float zRot)
        {
            var sil = UiFactory.Box(parent, name, pos, size, Color.clear);
            var img = sil.GetComponent<Image>();
            img.sprite = UiFactory.FrogSideSprite();
            img.color = new Color(UiFactory.Salmon.r, UiFactory.Salmon.g, UiFactory.Salmon.b, alpha * 0.85f);
            img.preserveAspect = true;
            img.raycastTarget = false;
            sil.localEulerAngles = new Vector3(0, 0, zRot);
        }

        void BuildHud(Transform parent)
        {
            UiFactory.HudClocksChip(parent, "Clocks", UiFactory.CarouselBrown, out _clocksHud,
                "× " + GameServices.Instance.Clocks.Clocks);

            var titleRoot = UiFactory.Box(parent, "Title", new Vector2(0, 390), new Vector2(820, 72), Color.clear);
            titleRoot.gameObject.SetActive(false);
            _titleText = null;

            // Career total stars (same counter as Hub).
            var starsInit = GameServices.Instance.Progress.TotalStars + "/" +
                            GameServices.Instance.Progress.MaxStars;
            UiFactory.HudStarsChip(parent, "Stars", UiFactory.CarouselBrown, out _starsHud, starsInit);

            var close = UiFactory.HudCloseBadge(parent, "Close", UiFactory.CarouselCloseBlue);
            close.onClick.AddListener(() => GameFlow.Instance.ShowHub());
            UiKeyboard.WireSubmit(close);

            // Remaining Jump lives for the focused game (frog icons + count).
            var livesChip = UiFactory.GlossyChip(parent, "LivesChip", new Vector2(0.5f, 1f),
                new Vector2(0f, -18f), new Vector2(280f, 64f), UiFactory.CarouselBrown);
            var lifeIcon = UiFactory.Box(livesChip, "LifeIcon", new Vector2(-88f, 0f), new Vector2(44f, 44f),
                Color.clear);
            var lifeImg = lifeIcon.GetComponent<Image>();
            lifeImg.sprite = UiFactory.FrogHappySprite() ?? UiFactory.FrogSprite();
            lifeImg.color = Color.white;
            lifeImg.preserveAspect = true;
            lifeImg.raycastTarget = false;
            _livesHud = UiFactory.Text(
                UiFactory.Box(livesChip, "LivesLabel", new Vector2(24f, 0f), new Vector2(160f, 48f), Color.clear),
                "LivesText", "Lives × 5", 26, Color.white, TextAnchor.MiddleLeft, true);

            // Music mute + Settings — bottom right (same chrome as hub)
            SettingsChrome.PlaceBottomRight(parent, settingsFace: UiFactory.KidsButtonAlt,
                muteFace: UiFactory.KidsButton);
        }

        void BuildTrack(Transform parent)
        {
            var go = new GameObject("Viewport", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var viewport = go.GetComponent<RectTransform>();
            viewport.anchorMin = new Vector2(0f, 0.5f);
            viewport.anchorMax = new Vector2(1f, 0.5f);
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.anchoredPosition = new Vector2(0f, -20f);
            viewport.sizeDelta = new Vector2(0f, 760f);
            _viewport = viewport;

            _track = new GameObject("Track", typeof(RectTransform)).GetComponent<RectTransform>();
            _track.SetParent(viewport, false);
            UiFactory.Stretch(_track);

            var drag = go.AddComponent<CarouselDrag>();
            drag.Owner = this;

            for (var i = 0; i < _games.Count; i++)
                _cards.Add(CreateCard(_track, _games[i]));
        }

        static Color CartoonFrameTint(Color accent)
        {
            Color.RGBToHSV(accent, out var h, out var s, out var v);
            s = Mathf.Clamp01(s * 1.08f + 0.12f);
            v = Mathf.Clamp01(v * 1.05f + 0.08f);
            var rgb = Color.HSVToRGB(h, s, v);
            rgb.a = 1f;
            return rgb;
        }

        RectTransform CreateCard(Transform parent, MiniGameDef def)
        {
            return CreateGenericCard(parent, def);
        }

        RectTransform CreateGenericCard(Transform parent, MiniGameDef def)
        {
            var root = UiFactory.Empty(parent, "Card_" + def.id, Vector2.zero, new Vector2(CardWidth, CardHeight));
            root.gameObject.AddComponent<RectMask2D>();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            _cardGroups.Add(group);

            var layout = UiFactory.CardPreviewLayout;
            var frameSprite = UiFactory.GameCardFrameSprite();
            var frameAspect = frameSprite != null && frameSprite.rect.height > 0
                ? frameSprite.rect.width / frameSprite.rect.height
                : layout.FrameAspect;

            var frameW = CardWidth;
            var frameH = CardWidth / frameAspect;

            var frameRoot = UiFactory.Empty(root, "Frame", Vector2.zero, new Vector2(frameW, frameH));

            var previewW = frameW * layout.Width;
            var previewH = frameH * layout.Height;
            var previewX = (layout.Left + layout.Width * 0.5f - 0.5f) * frameW;
            var previewY = frameH * 0.5f - (layout.Top + layout.Height * 0.5f) * frameH;
            var preview = UiFactory.Empty(frameRoot, "Preview", new Vector2(previewX, previewY),
                new Vector2(previewW, previewH));
            preview.gameObject.AddComponent<RectMask2D>();

            if (def.id == "jump_the_frog")
                BuildJumpFrogPreview(preview, def);
            else
                BuildGenericPreview(preview, def);

            var frameOverlay = UiFactory.Empty(frameRoot, "FrameOverlay", Vector2.zero, new Vector2(frameW, frameH));
            var frameImg = frameOverlay.gameObject.AddComponent<Image>();
            frameImg.sprite = frameSprite;
            frameImg.color = CartoonFrameTint(def.accentColor);
            frameImg.preserveAspect = false;
            frameImg.type = Image.Type.Simple;
            frameImg.raycastTarget = false;
            frameImg.canvasRenderer.cullTransparentMesh = true;

            var titleY = frameH * 0.5f - TitleBandTop * frameH;
            var titleBand = UiFactory.Empty(frameRoot, "TitleBand", new Vector2(0, titleY),
                new Vector2(frameW * 0.72f, 44));
            UiFactory.CardTitle(titleBand, "Title", def.title, 24);

            var starsY = frameH * 0.5f - StarsBandTop * frameH;
            var starsRow = UiFactory.Empty(frameRoot, "Stars", new Vector2(0, starsY),
                new Vector2(StarSpacing * 4f, StarSize + 4));
            starsRow.SetAsLastSibling();

            var starImages = new Image[5];
            for (var s = 0; s < 5; s++)
            {
                var img = UiFactory.SpriteGraphic(starsRow, "Star" + s, new Vector2((s - 2) * StarSpacing, 0),
                    new Vector2(StarSize, StarSize), UiFactory.StarEmptySprite, true);
                starImages[s] = img;
            }

            Text levelText = null;
            if (def.isAvailable)
            {
                var levelBand = UiFactory.Empty(frameRoot, "LevelBand",
                    new Vector2(0f, starsY + StarSize * 0.95f), new Vector2(frameW * 0.86f, 40f));
                levelBand.SetAsLastSibling();
                levelText = UiFactory.Text(levelBand, "LevelText", "", 18, UiFactory.RankGold,
                    TextAnchor.MiddleCenter, true);
            }

            _cardProgress.Add(new CardProgressUi
            {
                GameId = def.id,
                StarImages = starImages,
                LevelText = levelText
            });
            ApplyCardProgressUi(_cardProgress[_cardProgress.Count - 1]);

            if (!def.isAvailable)
            {
                var lockOverlay = UiFactory.Empty(preview, "Lock", Vector2.zero, preview.sizeDelta);
                var lockImg = lockOverlay.gameObject.AddComponent<Image>();
                lockImg.color = new Color(0, 0, 0, 0.5f);
                lockImg.raycastTarget = false;
                UiFactory.Text(lockOverlay, "Soon", "Coming soon", 28, Color.white, TextAnchor.MiddleCenter, true);
            }
            else
            {
                // Full-card invisible hit target on top — reliable clicks through the frame hole.
                var hitRt = UiFactory.Empty(root, "Hit", Vector2.zero, new Vector2(CardWidth, CardHeight));
                hitRt.SetAsLastSibling();
                var hitImg = hitRt.gameObject.AddComponent<Image>();
                hitImg.color = new Color(1f, 1f, 1f, 0.01f);
                hitImg.raycastTarget = true;

                var hit = hitRt.gameObject.AddComponent<Button>();
                hit.transition = Selectable.Transition.None;
                hit.targetGraphic = hitImg;
                var captured = def;
                var capturedIndex = _games != null ? IndexOfGame(def) : -1;
                hit.onClick.AddListener(() =>
                {
                    if (_dragging && Mathf.Abs(_scrollOffset) > SnapDragThreshold)
                        return;
                    if (capturedIndex >= 0)
                        _index = capturedIndex;
                    PlayGame(captured);
                });
            }

            return root;
        }

        void ApplyCardProgressUi(CardProgressUi ui)
        {
            if (ui == null)
                return;

            var progress = GameServices.Instance.Progress;
            // Jump card stars = progress inside the current rank (empty right after a rank-up).
            var earned = ui.GameId == "jump_the_frog"
                ? progress.RankStarsIntoCurrent
                : progress.GetCardStars(ui.GameId);
            if (ui.StarImages != null)
            {
                for (var s = 0; s < ui.StarImages.Length; s++)
                {
                    if (ui.StarImages[s] == null)
                        continue;
                    ui.StarImages[s].sprite = s < earned
                        ? UiFactory.StarFilledSprite
                        : UiFactory.StarEmptySprite;
                    ui.StarImages[s].color = Color.white;
                    ui.StarImages[s].enabled = true;
                }
            }

            if (ui.LevelText != null)
            {
                // Rank name only — star icons carry the progress (no "5/5" text).
                UiFactory.SetText(ui.LevelText, progress.RankTitle);
            }
        }

        void RefreshAllCardProgress()
        {
            for (var i = 0; i < _cardProgress.Count; i++)
                ApplyCardProgressUi(_cardProgress[i]);
        }

        static void BuildJumpFrogPreview(RectTransform preview, MiniGameDef def)
        {
            var pw = preview.sizeDelta.x;
            var ph = preview.sizeDelta.y;
            const float refPw = 315f;
            const float refPh = 211f;
            const float refFrogSize = 120f;
            var scale = ph / refPh;

            var sprite = UiFactory.JumpFrogLandscapeSprite();
            var landscape = UiFactory.SpriteGraphic(preview, "Landscape", Vector2.zero, Vector2.zero, sprite, false);
            StretchPreviewFill(landscape.rectTransform);

            const float lilyNormX = 0.498f;
            const float lilySitNormY = 0.740f;
            var frogSize = refFrogSize * scale;

            var frogX = (lilyNormX - 0.5f) * pw + 20f * (pw / refPw);
            var padSurfaceY = (0.5f - lilySitNormY) * ph;
            var frogY = padSurfaceY + frogSize * 0.5f - 20f * scale;

            UiFactory.SpriteGraphic(preview, "Frog", new Vector2(frogX, frogY), new Vector2(frogSize, frogSize),
                UiFactory.FrogSprite());
        }

        static void StretchToParent(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
        }

        static void StretchPreviewFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-3f, -3f);
            rt.offsetMax = new Vector2(3f, 3f);
            rt.anchoredPosition = Vector2.zero;
            var img = rt.GetComponent<Image>();
            if (img != null)
            {
                img.preserveAspect = false;
                img.type = Image.Type.Simple;
            }
        }

        static void BuildGenericPreview(RectTransform preview, MiniGameDef def)
        {
            var backdrop = UiFactory.Empty(preview, "Backdrop", Vector2.zero, preview.sizeDelta);
            var backdropImg = backdrop.gameObject.AddComponent<Image>();
            backdropImg.color = new Color(0.22f, 0.20f, 0.18f, 1f);
            backdropImg.raycastTarget = false;
            StretchToParent(backdrop);

            if (def.preview != null)
            {
                var art = UiFactory.SpriteGraphic(preview, "Art", Vector2.zero, Vector2.zero, def.preview, false);
                StretchPreviewFill(art.rectTransform);
            }
            else
            {
                UiFactory.SpriteGraphic(preview, "Frog", Vector2.zero,
                    preview.sizeDelta * 0.58f, UiFactory.FrogSprite());
            }
        }

        void BuildDots(Transform parent)
        {
            var row = UiFactory.Box(parent, "Dots", new Vector2(0, -410), new Vector2(1200, 40), Color.clear);
            for (var i = 0; i < _games.Count; i++)
            {
                var x = (i - (_games.Count - 1) * 0.5f) * 36f;
                var dotGo = UiFactory.Box(row, "D" + i, new Vector2(x, 0), new Vector2(32, 32), Color.clear);
                var img = dotGo.GetComponent<Image>();
                img.sprite = UiFactory.CarouselDotInactiveSprite();
                img.color = Color.white;
                img.preserveAspect = true;
                _dots.Add(img);
            }
        }

        void BuildNavBar(Transform parent)
        {
            _prevArrow = BuildNavButton(parent, "Prev", new Vector2(0, 0), new Vector2(36, 36),
                UiFactory.ArrowLeftSprite, () => Navigate(-1));
            _nextArrow = BuildNavButton(parent, "Next", new Vector2(1, 0), new Vector2(-36, 36),
                UiFactory.ArrowRightSprite, () => Navigate(1));
        }

        Image BuildNavButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos, Sprite arrow,
            UnityEngine.Events.UnityAction onClick)
        {
            var chip = UiFactory.GlossyChip(parent, name, anchor, anchoredPos, new Vector2(108, 96),
                UiFactory.CarouselBrown);
            var arrowBox = UiFactory.Box(chip, "Arrow", Vector2.zero, new Vector2(68, 68), Color.clear);
            var img = arrowBox.GetComponent<Image>();
            img.sprite = arrow;
            img.color = Color.white;
            img.preserveAspect = true;

            var btn = chip.gameObject.AddComponent<Button>();
            btn.targetGraphic = chip.GetComponent<Image>();
            btn.onClick.AddListener(() =>
            {
                GameServices.Instance.Audio.PlayClick();
                onClick();
            });
            UiKeyboard.WireSubmit(btn);
            return img;
        }

        // FocusCenterCard removed — Enter always routes through PlayCurrentSelection.

        void Navigate(int delta)
        {
            if (_games == null || _games.Count == 0 || delta == 0)
                return;
            _index = WrapIndex(_index + delta, _games.Count);
            _scrollOffset -= delta * CardSpacing;
            _scrollVelocity = 0f;
            Refresh(false);
        }

        static int WrapIndex(int index, int count)
        {
            if (count <= 0)
                return 0;
            var wrapped = index % count;
            return wrapped < 0 ? wrapped + count : wrapped;
        }

        static float ShortestDelta(int cardIndex, int centerIndex, int count)
        {
            var delta = (float)(cardIndex - centerIndex);
            var half = count * 0.5f;
            while (delta > half)
                delta -= count;
            while (delta < -half)
                delta += count;
            return delta;
        }

        float VisibleHalfWidth()
        {
            var width = _viewport != null ? _viewport.rect.width : 1920f;
            return Mathf.Max(200f, width * 0.5f - ScreenPad);
        }

        void ApplyCardLayout()
        {
            if (_games == null || _games.Count == 0)
                return;

            var count = _games.Count;
            var fracCenter = -_scrollOffset / CardSpacing;
            var halfScreen = VisibleHalfWidth();
            var order = new List<(int index, float distance)>(count);

            for (var i = 0; i < _cards.Count; i++)
            {
                var delta = ShortestDelta(i, _index, count) + fracCenter;
                var absDelta = Mathf.Abs(delta);
                var falloff = Mathf.Clamp01(absDelta);
                var scale = Mathf.Lerp(FocusScale, SideScale, falloff);
                var x = delta * CardSpacing;
                var halfCard = CardWidth * scale * 0.5f;
                var fullyOnScreen = Mathf.Abs(x) + halfCard <= halfScreen;

                if (!fullyOnScreen)
                {
                    _cards[i].gameObject.SetActive(false);
                    continue;
                }

                _cards[i].gameObject.SetActive(true);
                _cards[i].anchoredPosition = new Vector2(x, 0f);
                _cards[i].localEulerAngles = Vector3.zero;
                _cards[i].localScale = Vector3.one * scale;

                if (i < _cardGroups.Count)
                {
                    _cardGroups[i].alpha = Mathf.Lerp(1f, 0.88f, falloff);
                    _cardGroups[i].blocksRaycasts = absDelta < 0.45f;
                }

                order.Add((i, absDelta));
            }

            order.Sort((a, b) => b.distance.CompareTo(a.distance));
            for (var rank = 0; rank < order.Count; rank++)
                _cards[order[rank].index].SetSiblingIndex(rank);
        }

        void PlayGame(MiniGameDef def)
        {
            if (def == null || !def.isAvailable)
                return;

            GameServices.Instance.Audio.PlayClick();
            var before = GameFlow.Instance.Current;
            GameFlow.Instance.RequestPlay(def);
            if (GameFlow.Instance.Current == before)
                FlashNoClocks();
        }

        void FlashNoClocks()
        {
            if (_clocksHud == null)
                return;
            StopCoroutine(nameof(FlashNoClocksRoutine));
            StartCoroutine(FlashNoClocksRoutine());
        }

        System.Collections.IEnumerator FlashNoClocksRoutine()
        {
            var original = _clocksHud.color;
            for (var i = 0; i < 3; i++)
            {
                _clocksHud.color = new Color(1f, 0.35f, 0.25f, 1f);
                yield return new WaitForSecondsRealtime(0.12f);
                _clocksHud.color = original;
                yield return new WaitForSecondsRealtime(0.12f);
            }

            _clocksHud.color = original;
        }

        void PlayCurrentSelection()
        {
            if (_games == null || _games.Count == 0)
                return;
            if (_dragging && Mathf.Abs(_scrollOffset) > SnapDragThreshold)
                return;

            var def = _games[_index];
            if (def != null && def.isAvailable)
            {
                PlayGame(def);
                return;
            }

            // If the centered card is locked, fall back to the first playable game.
            for (var i = 0; i < _games.Count; i++)
            {
                if (!_games[i].isAvailable)
                    continue;
                _index = i;
                _scrollOffset = 0f;
                Refresh(true);
                PlayGame(_games[i]);
                return;
            }
        }

        int IndexOfGame(MiniGameDef def)
        {
            if (_games == null || def == null)
                return -1;
            for (var i = 0; i < _games.Count; i++)
            {
                if (_games[i] == def || _games[i].id == def.id)
                    return i;
            }

            return -1;
        }

        public void BeginDrag(float screenX)
        {
            _dragging = true;
            _dragStartX = screenX;
            _scrollStartOffset = _scrollOffset;
        }

        public void Drag(float screenX)
        {
            if (!_dragging)
                return;
            _scrollOffset = _scrollStartOffset + (screenX - _dragStartX) * 1.15f;
            ApplyCardLayout();
        }

        public void EndDrag()
        {
            if (!_dragging)
                return;
            _dragging = false;
            _scrollVelocity = 0f;

            if (_scrollOffset < -SnapDragThreshold)
            {
                _index = WrapIndex(_index + 1, _games.Count);
                _scrollOffset += CardSpacing;
            }
            else if (_scrollOffset > SnapDragThreshold)
            {
                _index = WrapIndex(_index - 1, _games.Count);
                _scrollOffset -= CardSpacing;
            }

            Refresh(false);
        }

        void OnDisable()
        {
            _dragging = false;
            _scrollVelocity = 0f;
        }

        void Refresh(bool instant)
        {
            _index = WrapIndex(_index, _games.Count);
            var def = _games[_index];
            if (_titleText != null)
                UiFactory.SetText(_titleText, def.title);

            if (instant)
            {
                _scrollOffset = 0f;
                _scrollVelocity = 0f;
            }

            ApplyCardLayout();

            for (var i = 0; i < _dots.Count; i++)
            {
                var active = i == _index;
                _dots[i].sprite = active
                    ? UiFactory.CarouselDotActiveSprite()
                    : UiFactory.CarouselDotInactiveSprite();
                _dots[i].rectTransform.sizeDelta = active ? new Vector2(34, 34) : new Vector2(22, 22);
            }

            if (_prevArrow != null)
                _prevArrow.color = Color.white;
            if (_nextArrow != null)
                _nextArrow.color = Color.white;

            if (_clocksHud != null)
                _clocksHud.text = "× " + GameServices.Instance.Clocks.Clocks;

            RefreshAllCardProgress();
            RefreshFocusedProgressHud();
        }

        void RefreshFocusedProgressHud()
        {
            var progress = GameServices.Instance.Progress;
            var def = _games != null && _games.Count > 0 ? _games[WrapIndex(_index, _games.Count)] : null;
            var showLives = def != null && def.isAvailable && def.id == "jump_the_frog";

            // Top chip = career total stars across the whole game (same idea as Hub).
            if (_starsHud != null)
                UiFactory.SetText(_starsHud, progress.TotalStars + "/" + progress.MaxStars);

            if (_livesHud != null)
            {
                _livesHud.text = showLives
                    ? "Lives × " + progress.JumpLives
                    : "Lives —";
            }
        }

        void Update()
        {
            if (_cards.Count == 0)
                return;

            if (!_dragging)
            {
#if UNITY_STANDALONE || UNITY_EDITOR
                HandleKeyboardNavigation();
#endif
                _scrollOffset = Mathf.SmoothDamp(_scrollOffset, 0f, ref _scrollVelocity, AnimSmoothTime);
                if (Mathf.Abs(_scrollOffset) < 0.4f)
                {
                    _scrollOffset = 0f;
                    _scrollVelocity = 0f;
                }

                ApplyCardLayout();
            }
        }

#if UNITY_STANDALONE || UNITY_EDITOR
        void HandleKeyboardNavigation()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow))
            {
                GameServices.Instance.Audio.PlayClick();
                Navigate(1);
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow))
            {
                GameServices.Instance.Audio.PlayClick();
                Navigate(-1);
            }
            if (UiKeyboard.SubmitPressedThisFrame())
            {
                // HUD buttons (Close / arrows) keep their own Enter handling when focused.
                var es = EventSystem.current;
                var selected = es != null ? es.currentSelectedGameObject : null;
                if (selected != null)
                {
                    var n = selected.name;
                    if (n == "Close" || n == "Prev" || n == "Next" || n == "Settings" || n == "MusicMute")
                        return;
                }

                PlayCurrentSelection();
            }
        }
#endif
    }

    public class CarouselDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public CarouselScreen Owner;

        public void OnBeginDrag(PointerEventData eventData) => Owner?.BeginDrag(eventData.position.x);
        public void OnDrag(PointerEventData eventData) => Owner?.Drag(eventData.position.x);
        public void OnEndDrag(PointerEventData eventData) => Owner?.EndDrag();
    }
}
