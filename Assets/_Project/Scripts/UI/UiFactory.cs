using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    public readonly struct CartoonTextPalette
    {
        public readonly Color Top;
        public readonly Color Bottom;

        public CartoonTextPalette(Color top, Color bottom)
        {
            Top = top;
            Bottom = bottom;
        }
    }

    public static class UiFactory
    {
        static Sprite _whiteSprite;
        static Sprite _roundedSprite;
        static readonly Dictionary<int, Sprite> _roundedMaskSprites = new Dictionary<int, Sprite>();
        static Sprite _starFilled;
        static Sprite _starEmpty;
        static Sprite _clockIcon;
        static Sprite _arrowLeft;
        static Sprite _arrowRight;
        static Sprite _hintArrow;
        static Sprite _trophyIcon;
        static Sprite _gearIcon;
        static Sprite _speakerIcon;
        static Sprite _speakerMutedIcon;
        static Sprite _frogSprite;
        static Sprite _frogSideSprite;
        static Sprite _frogHappySprite;
        static Sprite _frogSurprisedSprite;
        static Sprite _pondPreviewSprite;
        static Sprite _jumpFrogCardSprite;
        static Sprite _jumpFrogLandscapeSprite;
        static Sprite _jumpOneButtonSprite;
        static Sprite _jumpDoubleButtonSprite;
        static Sprite _lilyPadSprite;
        static Sprite _jumpRulesPopupSprite;
        static Sprite _jumpResultPopupSprite;
        static Sprite _jumpRulesCtaSprite;
        static Sprite _jumpTimerSprite;
        static Sprite _frogWithClockSprite;
        static Sprite _jumpGameBgSprite;
        static Sprite _jumpBgSkySprite;
        static Sprite _jumpBgHillsSprite;
        static Sprite _jumpBgWaterSprite;
        static readonly List<Sprite> _jumpCloudSprites = new List<Sprite>();
        static Sprite _carouselDotActive;
        static Sprite _carouselDotInactive;
        static Sprite _gameCardFrameSprite;

        // Color palette from docs/frog.png swatches
        public static readonly Color Lime = new Color(0.580f, 0.761f, 0.125f);       // #94c220
        public static readonly Color MidGreen = new Color(0.475f, 0.667f, 0.094f);    // #79aa18
        public static readonly Color DarkGreen = new Color(0.298f, 0.486f, 0.082f);   // #4c7c15
        public static readonly Color Highlight = new Color(0.784f, 0.859f, 0.180f);   // #c8db2e
        public static readonly Color PaleYellow = new Color(0.929f, 0.937f, 0.502f);  // #edef80
        public static readonly Color Cream = new Color(0.976f, 0.937f, 0.651f);       // #f9efa6
        public static readonly Color Charcoal = new Color(0.204f, 0.204f, 0.200f);    // #343433
        public static readonly Color Silver = new Color(0.902f, 0.898f, 0.894f);      // #e6e5e4
        public static readonly Color Salmon = new Color(0.922f, 0.376f, 0.404f);      // #eb6067
        public static readonly Color SkyBlue = new Color(0.22f, 0.58f, 0.95f);
        public static readonly Color SoftPeach = new Color(1f, 0.72f, 0.48f);
        public static readonly Color SoftCoral = new Color(1f, 0.55f, 0.42f);

        // UI roles — cream / coral / blue / gold for contrast; green reserved for frog brand
        public static readonly Color WarmBgTop = Cream;
        public static readonly Color WarmBgBottom = SoftPeach;
        public static readonly Color WarmBgCenter = new Color(1f, 0.96f, 0.82f);
        public static readonly Color WarmBgEdge = SoftCoral;
        public static readonly Color ChipBrown = Charcoal;
        public static readonly Color ChipBrownDark = new Color(0.16f, 0.14f, 0.14f);
        public static readonly Color LimeBorder = SoftPeach;
        public static readonly Color LimeBorderDark = Salmon;
        public static readonly Color TitleOrange = Salmon;
        public static readonly Color TitleGreen = Lime;
        public static readonly Color RankGold = Lime; // bright green — readable, not too dark
        public static readonly Color GoldStar = new Color(1f, 0.82f, 0.18f);
        public static readonly Color CloseBlue = Salmon;
        public static readonly Color BadgeAccent = Salmon;
        public static readonly Color BadgeBlue = SkyBlue;
        public static readonly Color WarmChip = SkyBlue;
        public static readonly Color WarmChipLight = SoftPeach;
        public static readonly Color KidsButton = SkyBlue;
        public static readonly Color KidsButtonAlt = Salmon;
        public static readonly Color TrophyGold = new Color(1f, 0.82f, 0.18f);
        public static readonly Color Ink = Charcoal;
        public static readonly Color RankFill = new Color(1f, 0.72f, 0.18f);

        // Rounded bubble promo copy (hub daily bonus, rules popup).
        public static readonly Color KidsBubbleFill = new Color(1f, 0.93f, 0.38f);
        public static readonly Color KidsBubbleOutline = new Color(0.36f, 0.20f, 0.09f, 0.95f);

        // Cartoon gradient rules copy (reference: green / pink / gold + black stroke).
        public static readonly Color CartoonStroke = new Color(0.03f, 0.02f, 0.02f, 1f);
        public static readonly Color CartoonDropShadow = new Color(0.12f, 0.08f, 0.04f, 0.85f);
        public static readonly CartoonTextPalette CartoonGreen = new CartoonTextPalette(
            new Color(0.48f, 0.88f, 0.10f), new Color(0.30f, 0.62f, 0.06f));
        public static readonly CartoonTextPalette CartoonPink = new CartoonTextPalette(
            new Color(0.96f, 0.26f, 0.28f), new Color(0.78f, 0.12f, 0.14f));
        public static readonly CartoonTextPalette CartoonGold = new CartoonTextPalette(
            new Color(1f, 0.76f, 0.06f), new Color(0.86f, 0.50f, 0.02f));
        public static readonly CartoonTextPalette CartoonBrown = new CartoonTextPalette(
            new Color(0.62f, 0.38f, 0.20f), new Color(0.42f, 0.24f, 0.11f));
        public static readonly CartoonTextPalette CartoonWhite = new CartoonTextPalette(
            new Color(1f, 1f, 1f), new Color(0.92f, 0.92f, 0.90f));

        // Carousel reference (docs/24644.jpg) — warm brown UI + lime cards
        public static readonly Color CarouselBrown = new Color(0.58f, 0.34f, 0.20f);
        public static readonly Color CarouselBrownDark = new Color(0.40f, 0.23f, 0.13f);
        public static readonly Color CarouselDotBrown = new Color(0.48f, 0.30f, 0.17f);
        public static readonly Color CarouselLimeFrame = new Color(0.58f, 0.76f, 0.13f);
        public static readonly Color CarouselLimeDark = new Color(0.42f, 0.58f, 0.10f);
        public static readonly Color CarouselLimeFace = new Color(0.70f, 0.84f, 0.20f);
        public static readonly Color CarouselStarSlot = new Color(0.32f, 0.46f, 0.10f);
        public static readonly Color CarouselCloseBlue = new Color(0.18f, 0.48f, 0.92f);

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite != null)
                    return _whiteSprite;

                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var pixels = new Color[16];
                for (var i = 0; i < pixels.Length; i++)
                    pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                tex.filterMode = FilterMode.Bilinear;
                _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, Vector4.one);
                return _whiteSprite;
            }
        }

        public static Sprite RoundedSprite
        {
            get
            {
                if (_roundedSprite != null)
                    return _roundedSprite;
                _roundedSprite = MakeRoundedRect(64, 18);
                return _roundedSprite;
            }
        }

        public static Sprite StarFilledSprite
        {
            get
            {
                if (_starFilled != null)
                    return _starFilled;
                _starFilled = LoadTrimmedStarSprite("star_active", "star_active.png");
                if (_starFilled != null)
                    return _starFilled;
                _starFilled = LoadSpriteFromPngFile("star.png");
                if (_starFilled != null)
                    return _starFilled;
                var fromResources = Resources.Load<Sprite>("Art/star");
                if (fromResources != null)
                    return _starFilled = fromResources;
                _starFilled = MakeStar(true);
                return _starFilled;
            }
        }

        public static Sprite StarEmptySprite
        {
            get
            {
                if (_starEmpty != null)
                    return _starEmpty;
                _starEmpty = LoadTrimmedStarSprite("star_inactive", "star_inactive.png");
                if (_starEmpty != null)
                    return _starEmpty;
                _starEmpty = LoadSpriteFromPngFile("star_empty.png");
                if (_starEmpty != null)
                    return _starEmpty;
                var fromResources = Resources.Load<Sprite>("Art/star_empty");
                if (fromResources != null)
                    return _starEmpty = fromResources;
                _starEmpty = MakeStar(false);
                return _starEmpty;
            }
        }
        public static Sprite ClockIconSprite => JumpTimerSprite ?? (_clockIcon ??= MakeClockIcon());
        public static Sprite ArrowLeftSprite => _arrowLeft ??= MakeArrowLeft();
        public static Sprite ArrowRightSprite => _arrowRight ??= MakeArrowRight();
        public static Sprite HintArrowSprite => _hintArrow ??= MakeHintArrow();
        public static Sprite TrophyIconSprite => _trophyIcon ??= MakeTrophyIcon();
        public static Sprite GearIconSprite => _gearIcon ??= MakeGearIcon();
        public static Sprite SpeakerIconSprite => _speakerIcon ??= MakeSpeakerIcon(muted: false);
        public static Sprite SpeakerMutedIconSprite => _speakerMutedIcon ??= MakeSpeakerIcon(muted: true);
        public static Sprite JumpOneButtonSprite =>
            _jumpOneButtonSprite ??= LoadArtSprite("button_jump_one", "button_jump_one.png");
        public static Sprite JumpDoubleButtonSprite =>
            _jumpDoubleButtonSprite ??= LoadArtSprite("button_jump_double", "button_jump_double.png");
        public static Sprite LilyPadSprite =>
            _lilyPadSprite ??= LoadArtSprite("lily_pad", "lily_pad.png");
        /// <summary>Sky + water plate without dunes (docs/.../background-no-hills.jfif). Falls back to legacy full BG.</summary>
        public static Sprite JumpGameBgSprite =>
            _jumpGameBgSprite ??= LoadArtSprite("jump_game_bg_no_hills", "jump_game_bg_no_hills.png")
                                  ?? LoadArtSprite("jump_game_bg", "jump_game_bg.png");
        public static Sprite JumpRulesPopupSprite =>
            _jumpRulesPopupSprite ??= LoadArtSprite("jump_rules_popup", "jump_rules_popup.png");
        public static Sprite JumpResultPopupSprite =>
            _jumpResultPopupSprite ??= LoadArtSprite("jump_result_popup", "jump_result_popup.png");
        /// <summary>Green leaf CTA cropped from the rules parchment (for ColorTint / scale animation).</summary>
        public static Sprite JumpRulesCtaSprite =>
            _jumpRulesCtaSprite ??= LoadArtSprite("jump_rules_cta", "jump_rules_cta.png");
        public static Sprite JumpTimerSprite =>
            _jumpTimerSprite ??= LoadArtSpriteSharp("jump_timer", "jump_timer.png");
        public static Sprite FrogWithClockSprite =>
            _frogWithClockSprite ??= LoadArtSprite("frog_with_clock", "frog_with_clock.png");
        public static Sprite JumpBgSkySprite =>
            _jumpBgSkySprite ??= LoadArtSprite("jump_bg_clouds", "jump_bg_clouds.png", "jump_bg_sky.png");
        /// <summary>Hills-only strip for parallax (docs/backgrount-hills-only.jfif → jump_bg_hills_only.png).</summary>
        public static Sprite JumpBgHillsSprite =>
            _jumpBgHillsSprite ??= LoadArtSprite("jump_bg_hills_only", "jump_bg_hills_only.png")
                                   ?? LoadArtSprite("jump_bg_hills", "jump_bg_hills.png");
        public static Sprite JumpBgWaterSprite =>
            _jumpBgWaterSprite ??= LoadArtSprite("jump_bg_water", "jump_bg_water.png");

        static readonly Dictionary<int, Sprite> _jumpTreeSprites = new Dictionary<int, Sprite>();

        /// <summary>Tree sprites sliced from docs/jump-the-frog/background-trees.jfif (jump_tree_00..24).</summary>
        public static Sprite JumpTreeSprite(int index)
        {
            if (_jumpTreeSprites.TryGetValue(index, out var cached) && cached != null)
                return cached;
            var name = $"jump_tree_{index:00}";
            var sprite = LoadArtSprite(name, name + ".png");
            _jumpTreeSprites[index] = sprite;
            return sprite;
        }

        /// <summary>Individual cloud sprites baked from docs/jump-the-frog-background-ananim.jfif.</summary>
        public static IReadOnlyList<Sprite> JumpCloudSprites
        {
            get
            {
                if (_jumpCloudSprites.Count > 0)
                    return _jumpCloudSprites;
                for (var i = 0; i < 16; i++)
                {
                    var name = $"jump_cloud_{i:00}.png";
                    var sprite = LoadArtSprite($"jump_cloud_{i:00}", name);
                    if (sprite == null)
                        break;
                    _jumpCloudSprites.Add(sprite);
                }

                return _jumpCloudSprites;
            }
        }

        public static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            // Expand keeps the full 1920x1080 reference visible in any window shape (portrait,
            // square foldable, split-screen). On wide landscape screens it matches height as before;
            // the background plate still uses cover-fit.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>
        /// Safe-area padding in canvas units (left, right, bottom, top) for notch / nav / cutouts.
        /// </summary>
        public static Vector4 GetSafeAreaPadding(Canvas canvas)
        {
            if (canvas == null)
                return Vector4.zero;

            var safe = Screen.safeArea;
            var scale = Mathf.Max(0.0001f, canvas.scaleFactor);
            var left = safe.xMin / scale;
            var right = (Screen.width - safe.xMax) / scale;
            var bottom = safe.yMin / scale;
            var top = (Screen.height - safe.yMax) / scale;
            return new Vector4(
                Mathf.Max(0f, left),
                Mathf.Max(0f, right),
                Mathf.Max(0f, bottom),
                Mathf.Max(0f, top));
        }

        /// <summary>
        /// Horizontal safe insets for landscape HUD/controls.
        /// Player's right edge often hosts Android system nav that Screen.safeArea under-reports —
        /// ensure right clearance is at least the left inset (and a minimum on device).
        /// Returns (left, right) in canvas units.
        /// </summary>
        public static Vector2 GetMirroredHorizontalSafe(Canvas canvas)
        {
            var pad = GetSafeAreaPadding(canvas);
            var left = pad.x;
            var right = Mathf.Max(pad.y, pad.x);
#if UNITY_ANDROID && !UNITY_EDITOR
            // ~48–72dp nav strip in landscape; 64 canvas units ≈ that at 1080 reference height.
            right = Mathf.Max(right, 64f);
#endif
            return new Vector2(left, right);
        }

        /// <summary>Sizes a child Image to cover its parent while preserving aspect (center-cropped).</summary>
        public static void FitSpriteCover(RectTransform plate, float aspectRatio)
        {
            if (plate == null)
                return;

            Stretch(plate);
            var fitter = plate.GetComponent<AspectRatioFitter>();
            if (fitter == null)
                fitter = plate.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = Mathf.Max(0.01f, aspectRatio);
        }

        public static RectTransform Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            var img = go.AddComponent<Image>();
            img.sprite = WhiteSprite;
            img.color = color;
            img.type = Image.Type.Sliced;
            return rt;
        }

        public static RectTransform GradientBackground(Transform parent, string name, Color top, Color bottom)
        {
            var rt = Panel(parent, name, Color.white);
            var raw = new Texture2D(2, 64, TextureFormat.RGBA32, false);
            raw.wrapMode = TextureWrapMode.Clamp;
            raw.filterMode = FilterMode.Bilinear;
            for (var y = 0; y < 64; y++)
            {
                var t = y / 63f;
                var c = Color.Lerp(bottom, top, t);
                raw.SetPixel(0, y, c);
                raw.SetPixel(1, y, c);
            }

            raw.Apply();
            var sprite = Sprite.Create(raw, new Rect(0, 0, 2, 64), new Vector2(0.5f, 0.5f), 100f);
            var img = rt.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.color = Color.white;
            return rt;
        }

        /// <summary>Carousel page backdrop — warm brown/orange radial (not the in-card lake art).</summary>
        public static RectTransform CarouselPageBackground(Transform parent, string name)
        {
            var center = new Color(0.92f, 0.62f, 0.38f);
            var mid = new Color(0.78f, 0.48f, 0.28f);
            var edge = new Color(0.42f, 0.24f, 0.13f);

            var rt = Panel(parent, name, Color.white);
            const int size = 128;
            var raw = new Texture2D(size, size, TextureFormat.RGBA32, false);
            raw.wrapMode = TextureWrapMode.Clamp;
            raw.filterMode = FilterMode.Bilinear;
            var cx = (size - 1) * 0.5f;
            var cy = (size - 1) * 0.52f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = (x - cx) / cx;
                var dy = (y - cy) / cy;
                var d = Mathf.Sqrt(dx * dx + dy * dy);
                var t = Mathf.Clamp01(d * 0.95f);
                var c = t < 0.55f ? Color.Lerp(center, mid, t / 0.55f) : Color.Lerp(mid, edge, (t - 0.55f) / 0.45f);
                raw.SetPixel(x, y, c);
            }

            raw.Apply();
            var sprite = Sprite.Create(raw, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            var img = rt.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = false;
            return rt;
        }

        public static RectTransform RadialWarmBackground(Transform parent, string name)
        {
            var rt = Panel(parent, name, Color.white);
            const int size = 128;
            var raw = new Texture2D(size, size, TextureFormat.RGBA32, false);
            raw.wrapMode = TextureWrapMode.Clamp;
            raw.filterMode = FilterMode.Bilinear;
            var cx = (size - 1) * 0.5f;
            var cy = (size - 1) * 0.52f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = (x - cx) / cx;
                var dy = (y - cy) / cy;
                var d = Mathf.Sqrt(dx * dx + dy * dy);
                var t = Mathf.Clamp01(d * 0.92f);
                var lift = Mathf.Clamp01(1f - Mathf.Abs(y / (float)(size - 1) - 0.55f) * 1.4f) * 0.12f;
                var c = Color.Lerp(WarmBgCenter, WarmBgEdge, t);
                c = Color.Lerp(c, WarmBgTop, lift);
                raw.SetPixel(x, y, c);
            }

            raw.Apply();
            var sprite = Sprite.Create(raw, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            var img = rt.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>
        /// Shared kids-style button body: soft drop shadow, rounded face, top gloss.
        /// Every glossy control (icon or text) is built here so they all look identical.
        /// </summary>
        static Button GlossyFace(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size, Color face, string label, int fontSize, Color? hoverColor = null)
        {
            var gloss = Color.Lerp(face, Color.white, 0.45f);

            var shadow = Box(parent, name + "Shadow", Vector2.zero, size + new Vector2(10, 10),
                new Color(0, 0, 0, 0.22f), true);
            AnchorCorner(shadow, anchor, anchoredPos + new Vector2(0, -5), size + new Vector2(10, 10));

            var btn = Button(parent, name, Vector2.zero, size, face, label, fontSize, true);
            if (hoverColor.HasValue)
            {
                // ColorBlock multiplies with Image.color; set Image.color to white and drive states via ColorBlock
                // so any vivid hover color (sky blue, yellow, green, orange) renders cleanly even over dark charcoal.
                var img = btn.GetComponent<Image>();
                if (img != null)
                    img.color = Color.white;
                var c = btn.colors;
                c.normalColor = face;
                c.highlightedColor = hoverColor.Value;
                c.selectedColor = hoverColor.Value;
                c.pressedColor = Color.Lerp(hoverColor.Value, Color.black, 0.2f);
                btn.colors = c;
            }
            AnchorCorner(btn.GetComponent<RectTransform>(), anchor, anchoredPos, size);
            // Bright kids-style top gloss
            Box(btn.transform, "EdgeLight", new Vector2(0, size.y * 0.28f),
                new Vector2(size.x - 14, size.y * 0.42f), new Color(1f, 1f, 1f, 0.28f), true);
            Box(btn.transform, "Gloss", new Vector2(0, size.y * 0.16f),
                new Vector2(size.x - 22, size.y * 0.24f),
                new Color(gloss.r, gloss.g, gloss.b, 0.65f), true);
            return btn;
        }

        /// <summary>Glossy button with a text glyph (e.g. "?" or "||") — same body as the icon buttons.</summary>
        public static Button GlossyTextButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size, string text, int fontSize, Color? faceColor = null, Color? hoverColor = null)
        {
            var btn = GlossyFace(parent, name, anchor, anchoredPos, size, faceColor ?? KidsButton, text, fontSize,
                hoverColor);
            // Lift the label (and its outline/shadow siblings) above the gloss layers and center by glyph geometry.
            var children = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in btn.transform)
                children.Add(child);
            foreach (var child in children)
            {
                if (!child.name.StartsWith("Label"))
                    continue;
                child.SetAsLastSibling();
                var t = child.GetComponent<Text>();
                if (t != null)
                {
                    t.alignment = TextAnchor.MiddleCenter;
                    t.alignByGeometry = true;
                    t.raycastTarget = false;
                }
            }
            return btn;
        }

        public static Button GlossyIconButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size, Sprite icon, Color iconColor, Color? faceColor = null, Color? hoverColor = null)
        {
            var btn = GlossyFace(parent, name, anchor, anchoredPos, size, faceColor ?? KidsButton, "", 1, hoverColor);

            var iconBox = Box(btn.transform, "Icon", Vector2.zero, size * 0.62f, Color.clear);
            var img = iconBox.GetComponent<Image>();
            img.sprite = icon;
            img.color = iconColor;
            img.preserveAspect = true;
            img.raycastTarget = false;

            var label = btn.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = "";
                label.raycastTarget = false;
            }

            return btn;
        }

        public static RectTransform NotificationBadge(Transform parent, string name, Vector2 anchoredPos, Vector2 size,
            string value)
        {
            // White ring
            var ring = Box(parent, name + "Ring", anchoredPos, size + new Vector2(8, 8), Color.clear);
            var ringImg = ring.GetComponent<Image>();
            ringImg.sprite = CircleSprite(Color.white, 64);
            ringImg.color = Color.white;
            ringImg.preserveAspect = true;
            ringImg.raycastTarget = false;

            var badge = Box(parent, name, anchoredPos, size, Color.clear);
            var img = badge.GetComponent<Image>();
            img.sprite = CircleSprite(BadgeBlue, 64);
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;
            Text(badge, "BadgeText", value, Mathf.Max(18, Mathf.RoundToInt(size.x * 0.48f)), Color.white);
            return badge;
        }

        public static Button RoundBadgeButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size, Color color, string label, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            AnchorCorner(rt, anchor, anchoredPos, size);
            var img = go.AddComponent<Image>();
            img.sprite = CircleSprite(Color.white, 64);
            img.color = color;
            img.preserveAspect = true;
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.12f);
            btn.colors = colors;
            GameText(rt, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter, hardShadow: false);
            UiKeyboard.WireSubmit(btn);
            return btn;
        }

        public static RectTransform Empty(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image SpriteGraphic(Transform parent, string name, Vector2 anchoredPos, Vector2 size,
            Sprite sprite, bool preserveAspect = true)
        {
            var rt = Empty(parent, name, anchoredPos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.preserveAspect = preserveAspect;
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            img.maskable = true;
            img.canvasRenderer.cullTransparentMesh = true;
            return img;
        }

        /// <summary>Clip children to a rounded rect matching the card preview well.</summary>
        public static void ApplyRoundedMask(RectTransform rt, float cornerRadius)
        {
            var radius = Mathf.Clamp(Mathf.RoundToInt(cornerRadius), 8, 56);
            var img = rt.gameObject.GetComponent<Image>();
            if (img == null)
                img = rt.gameObject.AddComponent<Image>();
            img.sprite = RoundedMaskSprite(radius);
            img.type = Image.Type.Sliced;
            var size = Mathf.Max(rt.rect.width, rt.rect.height, 1f);
            img.pixelsPerUnitMultiplier = 128f / size;
            img.color = Color.white;
            img.raycastTarget = false;

            var mask = rt.gameObject.GetComponent<Mask>();
            if (mask == null)
                mask = rt.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
        }

        static Sprite RoundedMaskSprite(int radius)
        {
            if (_roundedMaskSprites.TryGetValue(radius, out var cached))
                return cached;
            cached = MakeRoundedRect(128, radius);
            _roundedMaskSprites[radius] = cached;
            return cached;
        }

        public static RectTransform Box(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color color,
            bool rounded = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = rounded ? RoundedSprite : WhiteSprite;
            img.color = color;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = rounded ? 1.2f : 1f;
            return rt;
        }

        public static Sprite CarouselDotActiveSprite() => _carouselDotActive ??= MakeCarouselDot(true);
        public static Sprite CarouselDotInactiveSprite() => _carouselDotInactive ??= MakeCarouselDot(false);

        public static Sprite JumpFrogCardSprite()
        {
            if (_jumpFrogCardSprite != null)
                return _jumpFrogCardSprite;
            _jumpFrogCardSprite = LoadSpriteFromPngFile("jump_frog_card_frame.png");
            return _jumpFrogCardSprite;
        }

    public readonly struct GameCardPreviewLayout
    {
        public readonly float Left;
        public readonly float Top;
        public readonly float Width;
        public readonly float Height;
        public readonly float FrameAspect;

        public GameCardPreviewLayout(float left, float top, float width, float height, float frameW, float frameH)
        {
            Left = left;
            Top = top;
            Width = width;
            Height = height;
            FrameAspect = frameW / frameH;
        }

        // Measured from docs/game-card.jfif → game_card_frame_baked.png (1024×986).
        public static GameCardPreviewLayout Default =>
            new GameCardPreviewLayout(243f / 1024f, 257f / 986f, 556f / 1024f, 373f / 986f, 1024f, 986f);
    }

    public static GameCardPreviewLayout CardPreviewLayout => GameCardPreviewLayout.Default;

        public static Sprite GameCardFrameSprite()
        {
            if (_gameCardFrameSprite != null)
                return _gameCardFrameSprite;
            _gameCardFrameSprite = LoadProcessedBakedFrameSprite()
                                   ?? LoadGameCardFrameSprite("game_card_frame.jpg", "game_card_frame");
            return _gameCardFrameSprite;
        }

        public static Sprite CarouselStarActiveSprite() => StarFilledSprite;

        public static Sprite CarouselStarInactiveSprite() => StarEmptySprite;

        public static Sprite JumpFrogLandscapeSprite()
        {
            if (_jumpFrogLandscapeSprite != null)
                return _jumpFrogLandscapeSprite;
            _jumpFrogLandscapeSprite = LoadArtSprite("jump_frog_card_background", "jump_frog_card_background.jpg")
                                       ?? LoadSpriteFromPngFile("jump_frog_landscape.png");
            return _jumpFrogLandscapeSprite;
        }

        /// <summary>In-card mini-game scene art (landscape only; frog layered separately for Jump the Frog).</summary>
        public static Sprite CardPreviewSprite(string gameId)
        {
            if (gameId == "jump_the_frog")
                return null;

            return PondPreviewSprite();
        }

        static Sprite MakeCarouselDot(bool active)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);
            var mid = (size - 1) * 0.5f;

            if (active)
            {
                // Orange outer ring
                var ringR = 28f;
                var ringInner = 20f;
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var dx = x - mid;
                    var dy = y - mid;
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= ringR && d >= ringInner)
                        tex.SetPixel(x, y, new Color(1f, 0.62f, 0.12f, 1f));
                    else if (d < ringInner)
                    {
                        var t = d / ringInner;
                        var c = Color.Lerp(new Color(1f, 0.95f, 0.55f), TrophyGold, t * 0.6f);
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            else
            {
                var r = 10f;
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var dx = x - mid;
                    var dy = y - mid;
                    if (dx * dx + dy * dy <= r * r)
                        tex.SetPixel(x, y, CarouselDotBrown);
                }
            }

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>White title — hub-style cartoon text.</summary>
        public static Text CarouselTitle(Transform parent, string name, string content, int fontSize) =>
            GameText(parent, name, content, fontSize, Color.white);

        /// <summary>Game name on the green card header band.</summary>
        public static Text CardTitle(Transform parent, string name, string content, int fontSize = 28) =>
            GameText(parent, name, content, fontSize, Color.white);

        public static RectTransform GlossyChip(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size)
        {
            return GlossyChip(parent, name, anchor, anchoredPos, size, ChipBrown);
        }

        public static RectTransform GlossyChip(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size, Color faceColor)
        {
            var shadow = Box(parent, name + "Shadow", Vector2.zero, size + new Vector2(6, 6),
                new Color(0, 0, 0, 0.25f), true);
            AnchorCorner(shadow, anchor, anchoredPos + new Vector2(0, -4), size + new Vector2(6, 6));

            var chip = Box(parent, name, Vector2.zero, size, faceColor, true);
            AnchorCorner(chip, anchor, anchoredPos, size);

            Box(chip, "Gloss", new Vector2(0, size.y * 0.22f), new Vector2(size.x - 18, size.y * 0.38f),
                new Color(1f, 1f, 1f, 0.12f), true);
            return chip;
        }

        /// <summary>
        /// Shared top HUD chips (clocks + stars) — same size, top inset, and side margins on every screen.
        /// </summary>
        public static readonly Vector2 HudChipSize = new Vector2(200f, 78f);
        public static readonly float HudChipSideMargin = 28f;
        public static readonly float HudChipTopMargin = 28f;
        public static readonly float HudCloseSize = 60f;
        public static readonly float HudCloseGap = 10f;
        public const int HudClocksFontSize = 34;
        public const float HudClocksIconMax = 48f;
        public const int HudStarsFontSize = 32;

        // Back-compat aliases
        public static readonly Vector2 HudClocksSize = HudChipSize;
        public static readonly Vector2 HudClocksPos =
            new Vector2(HudChipSideMargin, -HudChipTopMargin);

        /// <summary>Glossy chip + baked stopwatch (docs/taimer.jfif) on the left + value text on the right.</summary>
        public static RectTransform ClocksChip(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size, Color faceColor, out Text valueText, string initialValue, int fontSize = 34,
            float iconMaxHeight = 52f)
        {
            var chip = GlossyChip(parent, name, anchor, anchoredPos, size, faceColor);
            PlaceClockChipContents(chip, size, initialValue, fontSize, iconMaxHeight, out valueText);
            return chip;
        }

        /// <summary>
        /// Top-left clocks chip — matches stars chip size; left margin = right margin of the stars/close group.
        /// </summary>
        public static RectTransform HudClocksChip(
            Transform parent,
            string name,
            Color faceColor,
            out Text valueText,
            string initialValue,
            float leftSafe = 0f,
            float topSafe = 0f)
        {
            var pos = new Vector2(HudChipSideMargin + leftSafe, -(HudChipTopMargin + topSafe));
            return ClocksChip(parent, name, new Vector2(0, 1), pos, HudChipSize, faceColor,
                out valueText, initialValue, HudClocksFontSize, HudClocksIconMax);
        }

        /// <summary>
        /// Top-right stars chip — same size/top as clocks. Leaves room for the close badge on the outer edge.
        /// </summary>
        public static RectTransform HudStarsChip(
            Transform parent,
            string name,
            Color faceColor,
            out Text valueText,
            string initialValue,
            float rightSafe = 0f,
            float topSafe = 0f,
            bool withCloseBadge = true)
        {
            var outer = HudChipSideMargin + rightSafe;
            var x = withCloseBadge
                ? -(outer + HudCloseSize + HudCloseGap)
                : -outer;
            var y = -(HudChipTopMargin + topSafe);
            var chip = GlossyChip(parent, name, new Vector2(1, 1), new Vector2(x, y), HudChipSize, faceColor);

            var labelW = HudChipSize.x * 0.55f;
            var icon = HudChipSize.y - 26f;
            // White digits on the brown chip — no black shadow/outline stack (reads as a dirty double).
            valueText = GameText(
                Box(chip, "Label", new Vector2(-18f, 0f), new Vector2(labelW, HudChipSize.y - 16f), Color.clear),
                "StarsText", initialValue, HudStarsFontSize, Color.white,
                TextAnchor.MiddleCenter, strokePx: 0, hardShadow: false);
            var starIcon = Box(chip, "StarIcon", new Vector2(HudChipSize.x * 0.28f, 0f),
                new Vector2(icon, icon), Color.clear);
            var sImg = starIcon.GetComponent<Image>();
            sImg.sprite = StarFilledSprite;
            sImg.color = Color.white;
            sImg.preserveAspect = true;
            sImg.raycastTarget = false;
            return chip;
        }

        /// <summary>Top-right close badge aligned with HudStarsChip side/top margins.</summary>
        public static Button HudCloseBadge(
            Transform parent,
            string name,
            Color faceColor,
            float rightSafe = 0f,
            float topSafe = 0f)
        {
            var pos = new Vector2(-(HudChipSideMargin + rightSafe), -(HudChipTopMargin + topSafe));
            var size = new Vector2(HudCloseSize, HudCloseSize);
            return RoundBadgeButton(parent, name, new Vector2(1, 1), pos, size, faceColor, "X", 28);
        }

        static void PlaceClockChipContents(RectTransform chip, Vector2 size, string initialValue, int fontSize,
            float iconMaxHeight, out Text valueText)
        {
            var sprite = JumpTimerSprite ?? ClockIconSprite;

            // Digits first — icon height matches their rendered height (preferredHeight).
            var provisionalIcon = Mathf.Min(size.y - 6f, Mathf.Max(iconMaxHeight, fontSize * 1.35f));
            var gap = Mathf.Max(6f, fontSize * 0.18f);
            var labelW = Mathf.Max(48f, size.x - provisionalIcon - gap - 16f);
            var labelBox = Box(chip, "Label", new Vector2(size.x * 0.18f, 2f), new Vector2(labelW, size.y - 4f),
                Color.clear);
            valueText = GameText(labelBox, "Value", initialValue, fontSize, Color.white, TextAnchor.MiddleLeft,
                strokePx: 0, hardShadow: false);

            var digitH = Mathf.Max(fontSize * 1.05f, valueText.preferredHeight);
            var iconH = Mathf.Min(size.y - 6f, Mathf.Max(digitH, iconMaxHeight));
            var iconW = iconH;
            var iconX = -size.x * 0.5f + iconW * 0.5f + 8f;

            var clockIcon = Box(chip, "Icon", new Vector2(iconX, 0f), new Vector2(iconW, iconH), Color.clear);
            var cImg = clockIcon.GetComponent<Image>();
            cImg.sprite = sprite;
            cImg.color = Color.white;
            // Fill the square slot — cropped timer art is nearly square; avoid tiny letterboxed face.
            cImg.preserveAspect = false;
            cImg.type = Image.Type.Simple;
            cImg.raycastTarget = false;
            if (cImg.sprite != null && cImg.sprite.texture != null)
            {
                cImg.sprite.texture.filterMode = FilterMode.Trilinear;
                cImg.sprite.texture.anisoLevel = 4;
            }

            // Place digits tightly to the right of the icon, vertically centered with it.
            var iconRight = iconX + iconW * 0.5f;
            labelW = Mathf.Max(48f, size.x - iconW - gap - 14f);
            var labelX = iconRight + gap + labelW * 0.5f;
            labelBox.anchoredPosition = new Vector2(labelX, 0f);
            labelBox.sizeDelta = new Vector2(labelW, size.y - 4f);
        }

        static readonly Vector2[] CartoonCardinalStroke =
        {
            new(1f, 0f), new(-1f, 0f), new(0f, 1f), new(0f, -1f)
        };

        static void GameStyleMetrics(int fontSize, out int strokePx, out Vector2 shadowOff)
        {
            if (fontSize >= 80)
            {
                strokePx = 2;
                shadowOff = new Vector2(5f, -5f);
                return;
            }

            if (fontSize >= 34)
            {
                strokePx = 2;
                shadowOff = new Vector2(4f, -4f);
                return;
            }

            if (fontSize >= 18)
            {
                strokePx = 1;
                shadowOff = new Vector2(3f, -3f);
                return;
            }

            strokePx = 1;
            shadowOff = new Vector2(2f, -2f);
        }

        static Text CreateTextLayer(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            var text = go.AddComponent<Text>();
            text.font = ResolveCartoonFont();
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Hub logo style — rounded bold font, black stroke, optional hard bottom-right shadow.</summary>
        public static Text GameText(Transform parent, string name, string content, int fontSize, Color fill,
            TextAnchor align = TextAnchor.MiddleCenter, int? strokePx = null, Vector2? shadowOffset = null,
            bool hardShadow = true)
        {
            GameStyleMetrics(fontSize, out var defaultStroke, out var defaultShadow);
            var stroke = strokePx ?? defaultStroke;
            var shadow = shadowOffset ?? defaultShadow;

            if (hardShadow)
            {
                var shadowLayer = CreateTextLayer(parent, name + "_Sh", content, fontSize, Color.black, align);
                shadowLayer.rectTransform.anchoredPosition = shadow;
            }

            for (var ring = 1; ring <= stroke; ring++)
            {
                for (var i = 0; i < CartoonCardinalStroke.Length; i++)
                {
                    var o = CartoonCardinalStroke[i] * ring;
                    var strokeLayer = CreateTextLayer(parent, name + "_O" + ring + "_" + i, content, fontSize,
                        CartoonStroke, align);
                    strokeLayer.rectTransform.anchoredPosition = o;
                }
            }

            var text = CreateTextLayer(parent, name, content, fontSize, fill, align);
            text.transform.SetAsLastSibling();
            return text;
        }

        /// <summary>All UI labels use the hub cartoon style (shadowed / cartoon flags kept for compatibility).</summary>
        public static Text Text(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool shadowed = false, bool cartoon = false,
            Color? outlineColor = null) =>
            GameText(parent, name, content, fontSize, color, align);

        /// <summary>Yellow rounded promo copy — hub / rules popup.</summary>
        public static Text BubbleText(Transform parent, string name, string content, int fontSize, Color fill,
            TextAnchor align = TextAnchor.MiddleCenter, float outlinePx = 2f) =>
            GameText(parent, name, content, fontSize, fill, align, Mathf.Max(1, Mathf.RoundToInt(outlinePx)));

        /// <summary>Thicker promo title.</summary>
        public static Text BubbleTitleText(Transform parent, string name, string content, int fontSize, Color fill,
            TextAnchor align = TextAnchor.MiddleCenter) =>
            GameText(parent, name, content, fontSize, fill, align, 2);

        /// <summary>Colored cartoon label — green / gold / pink palettes.</summary>
        public static Text CartoonText(Transform parent, string name, string content, int fontSize,
            CartoonTextPalette palette, TextAnchor align = TextAnchor.MiddleCenter, float outlinePx = 1f,
            bool hardShadow = true) =>
            GameText(parent, name, content, fontSize, palette.Top, align,
                Mathf.Max(0, Mathf.RoundToInt(outlinePx)), null, hardShadow);

        public static void OffsetTextStack(Text fill, Vector2 anchoredPos)
        {
            if (fill == null || fill.transform.parent == null)
                return;

            var parent = fill.transform.parent;
            var baseName = fill.gameObject.name;
            for (var i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                var childName = child.name;
                if (childName != baseName && childName != baseName + "_Sh"
                    && !childName.StartsWith(baseName + "_O"))
                    continue;

                var rt = child as RectTransform;
                if (rt == null)
                    continue;

                if (childName == baseName)
                    rt.anchoredPosition = anchoredPos;
                else if (childName == baseName + "_Sh")
                {
                    GameStyleMetrics(fill.fontSize, out _, out var shadow);
                    rt.anchoredPosition = anchoredPos + shadow;
                }
                else
                {
                    var suffix = childName.Substring((baseName + "_O").Length);
                    var parts = suffix.Split('_');
                    if (parts.Length >= 2
                        && int.TryParse(parts[0], out var ring)
                        && int.TryParse(parts[1], out var idx)
                        && idx >= 0 && idx < CartoonCardinalStroke.Length)
                        rt.anchoredPosition = anchoredPos + CartoonCardinalStroke[idx] * ring;
                }
            }

            fill.transform.SetAsLastSibling();
        }

        public static void SetText(Text text, string content)
        {
            if (text == null)
                return;
            text.text = content;
            if (text.transform.parent == null)
                return;

            var baseName = text.gameObject.name;
            for (var i = 0; i < text.transform.parent.childCount; i++)
            {
                var child = text.transform.parent.GetChild(i);
                if (child == text.transform)
                    continue;
                var childName = child.name;
                if (!childName.StartsWith(baseName))
                    continue;
                if (childName != baseName + "_Sh" && !childName.StartsWith(baseName + "_O")
                    && !childName.StartsWith(baseName + "Outline") && !childName.StartsWith(baseName + "Edge"))
                    continue;
                var sibling = child.GetComponent<Text>();
                if (sibling != null)
                    sibling.text = content;
            }
        }

        static Font _cartoonFont;

        public static Font ResolveCartoonFont()
        {
            if (_cartoonFont != null)
                return _cartoonFont;

            _cartoonFont = Font.CreateDynamicFontFromOSFont(new[]
            {
                "Arial Rounded MT Bold",
                "Comic Sans MS",
                "Segoe Print",
                "MV Boli",
                "Comic Sans",
                "Trebuchet MS",
                "Arial"
            }, 96);
            if (_cartoonFont != null)
                return _cartoonFont;

            _cartoonFont = ResolveFont();
            return _cartoonFont;
        }

        static Font ResolveFont()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
                return font;
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font != null)
                return font;
            return Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Helvetica", "sans-serif" }, 32);
        }

        public static Button Button(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color color,
            string label, int fontSize = 36, bool rounded = true)
        {
            var rt = Box(parent, name, anchoredPos, size, color, rounded);
            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.15f);
            btn.colors = colors;
            // White fill + hard black shadow reads as a pale/white halo on bright buttons.
            GameText(rt, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter, hardShadow: false);
            UiKeyboard.WireSubmit(btn);
            return btn;
        }

        /// <summary>Bottom-left Jump +1 control from docs/jump-buttons.jfif.</summary>
        public static Button JumpOneButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            UnityEngine.Events.UnityAction onClick) =>
            JumpArtButton(parent, name, anchor, anchoredPos, JumpOneButtonSprite, onClick);

        /// <summary>Bottom-right Jump +2 control from docs/jump-buttons.jfif.</summary>
        public static Button JumpDoubleButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            UnityEngine.Events.UnityAction onClick) =>
            JumpArtButton(parent, name, anchor, anchoredPos, JumpDoubleButtonSprite, onClick);

        static Button JumpArtButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Sprite sprite, UnityEngine.Events.UnityAction onClick)
        {
            // Both sprites are exported from the same paired art at identical canvas size.
            const float height = 132f;
            var sizeRef = sprite ?? JumpOneButtonSprite ?? JumpDoubleButtonSprite;
            var aspect = sizeRef != null && sizeRef.rect.height > 0f
                ? sizeRef.rect.width / sizeRef.rect.height
                : 1.79f;
            var size = new Vector2(height * aspect, height);

            var rt = Empty(parent, name, Vector2.zero, size);
            AnchorCorner(rt, anchor, anchoredPos, size);

            var img = rt.gameObject.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.preserveAspect = true;
                img.type = Image.Type.Simple;
                img.color = Color.white;
            }
            else
            {
                // Fallback so a missing art asset never shows as a blank white box on device.
                img.sprite = RoundedSprite;
                img.type = Image.Type.Sliced;
                img.color = KidsButton;
                var label = name != null && name.IndexOf("2", StringComparison.Ordinal) >= 0 ? ">>" : ">";
                GameText(rt, "Label", label, 42, Color.white, TextAnchor.MiddleCenter, hardShadow: false);
                Debug.LogWarning("Jump button art missing for " + name + " — using fallback.");
            }

            img.raycastTarget = true;
            // Full rect is clickable (transparent padding on the art still counts).
            img.alphaHitTestMinimumThreshold = 0f;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            // Fire as soon as the finger/mouse goes down — onClick waits for release and feels laggy.
            colors.fadeDuration = 0.05f;
            btn.colors = colors;
            // Keep onClick for keyboard Enter (UiKeyboard) and as PointerUp fallback.
            // PointerDown below makes mouse/touch feel instant (no wait-for-release).
            btn.onClick.AddListener(onClick);

            var trigger = rt.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var entry = new UnityEngine.EventSystems.EventTrigger.Entry
            {
                eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown
            };
            entry.callback.AddListener(_ =>
            {
                if (!btn.IsActive() || !btn.interactable)
                    return;
                onClick.Invoke();
            });
            trigger.triggers.Add(entry);

            UiKeyboard.WireSubmit(btn);
            return btn;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void AnchorCorner(RectTransform rt, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        public static Sprite CircleSprite(Color color, int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var mid = (size - 1) * 0.5f;
            var r2 = mid * mid;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = x - mid;
                var dy = y - mid;
                tex.SetPixel(x, y, dx * dx + dy * dy <= r2 ? color : Color.clear);
            }

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite FrogSprite()
        {
            if (_frogSprite != null)
                return _frogSprite;

            // Prefer transparent avatar PNG (from docs/frog.png sheet)
            _frogSprite = LoadSpriteFromPngFile("frog.png");
            if (_frogSprite != null)
                return _frogSprite;

            var fromResources = Resources.Load<Sprite>("Art/frog");
            if (fromResources != null)
            {
                _frogSprite = fromResources;
                return _frogSprite;
            }

            var tex = Resources.Load<Texture2D>("Art/frog");
            if (tex != null)
            {
                _frogSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                    100f);
                return _frogSprite;
            }

            _frogSprite = MakeCartoonFrogSprite();
            return _frogSprite;
        }

        public static Sprite FrogSideSprite()
        {
            if (_frogSideSprite != null)
                return _frogSideSprite;

            _frogSideSprite = LoadSpriteFromPngFile("frog_side.png");
            if (_frogSideSprite != null)
                return _frogSideSprite;

            var fromResources = Resources.Load<Sprite>("Art/frog_side");
            if (fromResources != null)
            {
                _frogSideSprite = fromResources;
                return _frogSideSprite;
            }

            _frogSideSprite = FrogSprite();
            return _frogSideSprite;
        }

        public static Sprite FrogHappySprite()
        {
            if (_frogHappySprite != null)
                return _frogHappySprite;

            _frogHappySprite = LoadSpriteFromPngFile("frog_happy.png");
            if (_frogHappySprite != null)
                return _frogHappySprite;

            var fromResources = Resources.Load<Sprite>("Art/frog_happy");
            if (fromResources != null)
            {
                _frogHappySprite = fromResources;
                return _frogHappySprite;
            }

            _frogHappySprite = FrogSprite();
            return _frogHappySprite;
        }

        public static Sprite FrogSurprisedSprite()
        {
            if (_frogSurprisedSprite != null)
                return _frogSurprisedSprite;

            _frogSurprisedSprite = LoadSpriteFromPngFile("frog_surprised.png");
            if (_frogSurprisedSprite != null)
                return _frogSurprisedSprite;

            var fromResources = Resources.Load<Sprite>("Art/frog_surprised");
            if (fromResources != null)
            {
                _frogSurprisedSprite = fromResources;
                return _frogSurprisedSprite;
            }

            _frogSurprisedSprite = FrogSprite();
            return _frogSurprisedSprite;
        }

        /// <summary>
        /// Keep frog art visible (no ColorTint washout) and swap to happy face on hover.
        /// </summary>
        public static void BindFrogHover(Button button, Image image)
        {
            if (button == null || image == null)
                return;

            var idle = FrogSprite();
            var happy = FrogHappySprite();
            image.sprite = idle;
            image.color = Color.white;
            image.preserveAspect = true;

            button.transition = Selectable.Transition.None;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            button.colors = colors;

            var trigger = button.gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>()
                          ?? button.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            trigger.triggers.Clear();

            void Add(UnityEngine.EventSystems.EventTriggerType type, UnityEngine.Events.UnityAction<UnityEngine.EventSystems.BaseEventData> cb)
            {
                var entry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(cb);
                trigger.triggers.Add(entry);
            }

            Add(UnityEngine.EventSystems.EventTriggerType.PointerEnter, _ =>
            {
                image.sprite = happy;
                image.color = Color.white;
            });
            Add(UnityEngine.EventSystems.EventTriggerType.PointerExit, _ =>
            {
                image.sprite = idle;
                image.color = Color.white;
            });
        }

        static Sprite LoadProcessedBakedFrameSprite()
        {
            var fromFile = LoadSpriteFromPngFile("game_card_frame_baked.png");
            if (fromFile != null)
                return fromFile;

            var tex = Resources.Load<Texture2D>("Art/game_card_frame_baked");
            if (tex != null)
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);

            return Resources.Load<Sprite>("Art/game_card_frame_baked");
        }

        static void SolidifyFrameInk(Texture2D tex)
        {
            var pixels = tex.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (!IsCardInkPixel(p) && !IsFrameBezelPixel(p))
                    continue;
                p.a = 255;
                pixels[i] = p;
            }

            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static bool IsFrameBezelPixel(Color32 p)
        {
            return p.a > 200 && p.r < 90 && p.g < 110 && p.b < 70;
        }

        static Sprite LoadBakedResourceSprite(string resourceName, params string[] fileNames)
        {
            var sprite = LoadPngArtSprite(resourceName, fileNames);
            return sprite;
        }

        static Sprite LoadPngArtSprite(string resourceName, params string[] fileNames)
        {
            foreach (var fileName in fileNames)
            {
                var fromFile = LoadSpriteFromPngFile(fileName);
                if (fromFile != null)
                    return fromFile;
            }

            var tex = Resources.Load<Texture2D>("Art/" + resourceName);
            if (tex != null)
            {
                var readable = DuplicateReadable(tex);
                return Sprite.Create(readable, new Rect(0, 0, readable.width, readable.height),
                    new Vector2(0.5f, 0.5f), 100f);
            }

            return Resources.Load<Sprite>("Art/" + resourceName);
        }

        static Sprite LoadTrimmedStarSprite(string resourceName, string fileName)
        {
            Texture2D readable = null;
            var fromFile = LoadSpriteFromPngFile(fileName);
            if (fromFile != null)
                readable = DuplicateReadable(fromFile.texture);

            if (readable == null)
            {
                var imported = Resources.Load<Sprite>("Art/" + resourceName);
                if (imported != null)
                    readable = DuplicateReadable(imported.texture);
            }

            if (readable == null)
            {
                var tex = Resources.Load<Texture2D>("Art/" + resourceName);
                if (tex != null)
                    readable = DuplicateReadable(tex);
            }

            if (readable == null)
                return null;

            FloodFillStarBackdrop(readable);
            DefringeTransparentPixels(readable);
            return CreateTightSprite(readable);
        }

        static Sprite CreateTightSprite(Texture2D tex)
        {
            var temp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            var cropped = CropSpriteToOpaque(temp);
            return Sprite.Create(cropped.texture, cropped.rect, new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.Tight);
        }

        static void FloodFillStarBackdrop(Texture2D tex)
        {
            var w = tex.width;
            var h = tex.height;
            var pixels = tex.GetPixels32();
            var visited = new bool[pixels.Length];
            var queue = new Queue<int>();

            void TryEnqueue(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h)
                    return;
                var i = y * w + x;
                if (visited[i] || !IsStarBackdropPixel(pixels[i]))
                    return;
                visited[i] = true;
                queue.Enqueue(i);
            }

            for (var x = 0; x < w; x++)
            {
                TryEnqueue(x, 0);
                TryEnqueue(x, h - 1);
            }

            for (var y = 0; y < h; y++)
            {
                TryEnqueue(0, y);
                TryEnqueue(w - 1, y);
            }

            while (queue.Count > 0)
            {
                var i = queue.Dequeue();
                pixels[i].a = 0;
                pixels[i].r = 0;
                pixels[i].g = 0;
                pixels[i].b = 0;
                var x = i % w;
                var y = i / w;
                TryEnqueue(x + 1, y);
                TryEnqueue(x - 1, y);
                TryEnqueue(x, y + 1);
                TryEnqueue(x, y - 1);
            }

            FillStarHighlightHoles(pixels, w, h);
            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static bool IsStarBackdropPixel(Color32 p)
        {
            if (p.a < 20)
                return true;
            // Neutral gray checkerboard / page only — keep yellow body + white gloss.
            var max = Mathf.Max(p.r, Mathf.Max(p.g, p.b));
            var min = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
            if (max - min < 18 && max > 55 && max < 245)
                return true;
            return p.r > 248 && p.g > 248 && p.b > 248;
        }

        static void FillStarHighlightHoles(Color32[] pixels, int w, int h)
        {
            var visited = new bool[pixels.Length];
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var start = y * w + x;
                if (visited[start] || pixels[start].a >= 20)
                    continue;

                var queue = new Queue<int>();
                var cells = new List<int>();
                visited[start] = true;
                queue.Enqueue(start);
                var touchesBorder = false;

                while (queue.Count > 0)
                {
                    var i = queue.Dequeue();
                    cells.Add(i);
                    var cx = i % w;
                    var cy = i / w;
                    if (cx == 0 || cy == 0 || cx == w - 1 || cy == h - 1)
                        touchesBorder = true;

                    void Step(int nx, int ny)
                    {
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                            return;
                        var ni = ny * w + nx;
                        if (visited[ni] || pixels[ni].a >= 20)
                            return;
                        visited[ni] = true;
                        queue.Enqueue(ni);
                    }

                    Step(cx + 1, cy);
                    Step(cx - 1, cy);
                    Step(cx, cy + 1);
                    Step(cx, cy - 1);
                }

                if (touchesBorder || cells.Count < 2)
                    continue;

                long sr = 0, sg = 0, sb = 0;
                var samples = 0;
                foreach (var i in cells)
                {
                    var cx = i % w;
                    var cy = i / w;
                    for (var dy = -2; dy <= 2; dy++)
                    for (var dx = -2; dx <= 2; dx++)
                    {
                        var nx = cx + dx;
                        var ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                            continue;
                        var p = pixels[ny * w + nx];
                        if (p.a < 200)
                            continue;
                        sr += p.r;
                        sg += p.g;
                        sb += p.b;
                        samples++;
                    }
                }

                Color32 fill;
                if (samples == 0)
                    fill = new Color32(255, 252, 240, 255);
                else
                    fill = new Color32((byte)(sr / samples), (byte)(sg / samples), (byte)(sb / samples), 255);

                // Bias toward bright white shading for highlight pockets.
                fill.r = (byte)Mathf.Max(fill.r, (byte)245);
                fill.g = (byte)Mathf.Max(fill.g, (byte)245);
                fill.b = (byte)Mathf.Max(fill.b, (byte)235);

                foreach (var i in cells)
                    pixels[i] = fill;
            }
        }

        static void PremultiplyAlpha(Texture2D tex)
        {
            var pixels = tex.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                var a = p.a / 255f;
                p.r = (byte)Mathf.Clamp(Mathf.RoundToInt(p.r * a), 0, 255);
                p.g = (byte)Mathf.Clamp(Mathf.RoundToInt(p.g * a), 0, 255);
                p.b = (byte)Mathf.Clamp(Mathf.RoundToInt(p.b * a), 0, 255);
                pixels[i] = p;
            }

            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static void DefringeTransparentPixels(Texture2D tex)
        {
            var pixels = tex.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.a > 127)
                    continue;
                p.a = 0;
                p.r = 0;
                p.g = 0;
                p.b = 0;
                pixels[i] = p;
            }

            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static Sprite LoadKeyedSprite(params string[] fileNames)
        {
            foreach (var fileName in fileNames)
            {
                var sprite = LoadSpriteFromPngFile(fileName, true);
                if (sprite != null)
                    return CropSpriteToOpaque(sprite);
            }

            return null;
        }

        static Sprite LoadGameCardFrameSprite(string fileName, string resourceName)
        {
            Texture2D readable = null;
            var fromFile = LoadSpriteFromPngFile(fileName);
            if (fromFile != null)
                readable = DuplicateReadable(fromFile.texture);

            if (readable == null)
            {
                var tex = Resources.Load<Texture2D>("Art/" + resourceName);
                if (tex != null)
                    readable = DuplicateReadable(tex);
            }

            if (readable == null)
                return null;

            KeyExteriorFloodFill(readable, IsFrameExteriorPixel);
            KeyInteriorPreviewWindow(readable);
            SolidifyFrameInk(readable);
            TrimFrameBottomLip(readable);
            return Sprite.Create(readable, new Rect(0, 0, readable.width, readable.height),
                new Vector2(0.5f, 0.5f), 100f);
        }

        static void KeyInteriorPreviewWindow(Texture2D tex)
        {
            const float left = 89f / 731f;
            const float top = 163f / 795f;
            const float width = 554f / 731f;
            const float height = 382f / 795f;
            var w = tex.width;
            var h = tex.height;
            var x0 = Mathf.Clamp(Mathf.RoundToInt(left * w), 0, w - 1);
            var y0 = Mathf.Clamp(Mathf.RoundToInt(top * h), 0, h - 1);
            var x1 = Mathf.Clamp(Mathf.RoundToInt((left + width) * w), 0, w - 1);
            var y1 = Mathf.Clamp(Mathf.RoundToInt((top + height) * h), 0, h - 1);
            var pixels = tex.GetPixels32();
            for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
            {
                var i = y * w + x;
                if (IsFrameExteriorPixel(pixels[i]))
                    continue;
                if (IsFrameBezelPixel(pixels[i]))
                    continue;
                pixels[i].a = 0;
            }

            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static void TrimFrameBottomLip(Texture2D tex)
        {
            var w = tex.width;
            var h = tex.height;
            var pixels = tex.GetPixels32();
            var maxInkY = 0;
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                if (!IsCardInkPixel(pixels[y * w + x]))
                    continue;
                if (y > maxInkY)
                    maxInkY = y;
            }

            for (var y = maxInkY + 1; y < h; y++)
            for (var x = 0; x < w; x++)
                pixels[y * w + x].a = 0;

            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static void KeyExteriorFloodFill(Texture2D tex, System.Func<Color32, bool> isBackground)
        {
            var w = tex.width;
            var h = tex.height;
            var pixels = tex.GetPixels32();
            var exterior = new bool[pixels.Length];
            var queue = new System.Collections.Generic.Queue<int>();

            void TryEnqueue(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h)
                    return;
                var i = y * w + x;
                if (exterior[i] || !isBackground(pixels[i]))
                    return;
                exterior[i] = true;
                queue.Enqueue(i);
            }

            for (var x = 0; x < w; x++)
            {
                TryEnqueue(x, 0);
                TryEnqueue(x, h - 1);
            }

            for (var y = 0; y < h; y++)
            {
                TryEnqueue(0, y);
                TryEnqueue(w - 1, y);
            }

            while (queue.Count > 0)
            {
                var i = queue.Dequeue();
                pixels[i].a = 0;
                var x = i % w;
                var y = i / w;
                TryEnqueue(x + 1, y);
                TryEnqueue(x - 1, y);
                TryEnqueue(x, y + 1);
                TryEnqueue(x, y - 1);
            }

            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static void KeyExteriorWhiteFloodFill(Texture2D tex)
        {
            KeyExteriorFloodFill(tex, IsFrameExteriorPixel);
        }

        static bool IsFrameExteriorPixel(Color32 p)
        {
            var max = Mathf.Max(p.r, Mathf.Max(p.g, p.b));
            var min = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
            var avg = (p.r + p.g + p.b) / 3;
            if (max > 180 && max - min < 55)
                return true;
            return avg > 175 && max - min < 45;
        }

        static void KeyWhiteOutsideGreenBounds(Texture2D tex)
        {
            var w = tex.width;
            var h = tex.height;
            var pixels = tex.GetPixels32();
            var minX = w;
            var minY = h;
            var maxX = 0;
            var maxY = 0;

            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var p = pixels[y * w + x];
                if (!IsCardInkPixel(p))
                    continue;
                if (x < minX) minX = x;
                if (y < minY) minY = y;
                if (x > maxX) maxX = x;
                if (y > maxY) maxY = y;
            }

            if (maxX <= minX)
                return;

            const int margin = 1;
            minX = Mathf.Max(0, minX - margin);
            minY = Mathf.Max(0, minY - margin);
            maxX = Mathf.Min(w - 1, maxX + margin);
            maxY = Mathf.Min(h - 1, maxY + margin);

            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                if (x >= minX && x <= maxX && y >= minY && y <= maxY)
                    continue;
                var i = y * w + x;
                if (!IsNearWhitePixel(pixels[i]))
                    continue;
                pixels[i].a = 0;
            }

            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static bool IsCardInkPixel(Color32 p)
        {
            if (p.a < 16)
                return false;
            if (p.g > p.r + 12 && p.g > 50)
                return true;
            return p.r < 130 && p.g < 160 && p.b < 90;
        }

        static bool IsNearWhitePixel(Color32 p)
        {
            var max = Mathf.Max(p.r, Mathf.Max(p.g, p.b));
            var min = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
            return max > 200 && max - min < 45;
        }

        static Sprite LoadArtSprite(string resourceName, params string[] fileNames)
        {
            // Prefer Resources on device — StreamingAssets File.Exists fails inside Android APK.
            var fromResources = LoadSpriteFromResources("Art/" + resourceName);
            if (fromResources != null)
                return fromResources;

            foreach (var fileName in fileNames)
            {
                var sprite = LoadSpriteFromPngFile(fileName);
                if (sprite != null)
                    return sprite;
            }

            return null;
        }

        /// <summary>HUD icons — mipmaps + trilinear so small on-screen clocks stay sharp.</summary>
        static Sprite LoadArtSpriteSharp(string resourceName, params string[] fileNames)
        {
            var fromResources = LoadSpriteFromResources("Art/" + resourceName);
            if (fromResources != null)
                return fromResources;

            foreach (var fileName in fileNames)
            {
                var sprite = LoadSpriteFromPngFile(fileName, keyWhite: false, generateMips: true);
                if (sprite != null)
                    return sprite;
            }

            return LoadArtSprite(resourceName, fileNames);
        }

        static Sprite CropLoadedArtSprite(Sprite sprite) =>
            sprite != null ? CropSpriteToOpaque(sprite) : null;

        static Sprite LoadKeyedArtSprite(string resourceName, params string[] fileNames)
        {
            var keyed = LoadKeyedSprite(fileNames);
            if (keyed != null)
                return keyed;

            var tex = Resources.Load<Texture2D>("Art/" + resourceName);
            if (tex == null)
                return null;

            var readable = DuplicateReadable(tex);
            KeyWhiteTransparent(readable);
            return CropSpriteToOpaque(Sprite.Create(readable,
                new Rect(0, 0, readable.width, readable.height), new Vector2(0.5f, 0.5f), 100f));
        }

        static Texture2D DuplicateReadable(Texture2D src)
        {
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        static Sprite CropSpriteToOpaque(Sprite source)
        {
            var tex = source.texture;
            if (!tex.isReadable)
                return source;

            var pixels = tex.GetPixels32();
            var w = tex.width;
            var h = tex.height;
            var minX = w;
            var minY = h;
            var maxX = 0;
            var maxY = 0;
            const byte alphaMin = 24;

            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                if (pixels[y * w + x].a < alphaMin)
                    continue;
                if (x < minX) minX = x;
                if (y < minY) minY = y;
                if (x > maxX) maxX = x;
                if (y > maxY) maxY = y;
            }

            if (maxX <= minX || maxY <= minY)
                return source;

            var cropW = maxX - minX + 1;
            var cropH = maxY - minY + 1;
            if (cropW == w && cropH == h)
                return source;

            var cropped = new Texture2D(cropW, cropH, TextureFormat.RGBA32, false);
            cropped.SetPixels(tex.GetPixels(minX, minY, cropW, cropH));
            cropped.Apply();
            cropped.filterMode = FilterMode.Bilinear;
            return Sprite.Create(cropped, new Rect(0, 0, cropW, cropH), new Vector2(0.5f, 0.5f), 100f);
        }

        static void KeyWhiteTransparent(Texture2D tex)
        {
            var pixels = tex.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                var max = Mathf.Max(p.r, Mathf.Max(p.g, p.b));
                var min = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
                var isNearWhite = max > 200 && max - min < 40;
                var isPaper = p.r > 190 && p.g > 190 && p.b > 175;
                if (!isNearWhite && !isPaper)
                    continue;
                p.a = 0;
                pixels[i] = p;
            }

            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static Sprite LoadSpriteFromPngFile(string fileName, bool keyWhite = false, bool generateMips = false)
        {
            var candidates = new[]
            {
                Path.Combine(Application.dataPath, "_Project", "Resources", "Art", fileName),
                Path.Combine(Application.streamingAssetsPath, fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "_Project", "Resources", "Art", fileName)
            };

            foreach (var path in candidates)
            {
                byte[] bytes = null;
                try
                {
                    if (path.Contains("://") || path.StartsWith("jar:", StringComparison.OrdinalIgnoreCase))
                    {
                        // Android StreamingAssets live inside the APK — File.Exists always fails.
                        using (var req = UnityEngine.Networking.UnityWebRequest.Get(path))
                        {
                            var op = req.SendWebRequest();
                            while (!op.isDone)
                            {
                            }

                            if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
                                continue;
                            bytes = req.downloadHandler.data;
                        }
                    }
                    else
                    {
                        if (!File.Exists(path))
                            continue;
                        bytes = File.ReadAllBytes(path);
                    }

                    if (bytes == null || bytes.Length == 0)
                        continue;

                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, generateMips);
                    if (!tex.LoadImage(bytes))
                        continue;
                    tex.filterMode = generateMips ? FilterMode.Trilinear : FilterMode.Bilinear;
                    tex.anisoLevel = generateMips ? 4 : 1;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    if (keyWhite)
                        KeyWhiteTransparent(tex);
                    var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                        100f);
                    return keyWhite ? CropSpriteToOpaque(sprite) : sprite;
                }
                catch
                {
                    // try next path
                }
            }

            return null;
        }

        static Sprite LoadSpriteFromResources(string resourcePath)
        {
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
                return sprite;

            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
                return null;

            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite PondPreviewSprite()
        {
            if (_pondPreviewSprite != null)
                return _pondPreviewSprite;

            const int w = 450;
            const int h = 382;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Clear(tex);

            var sky = new Color(0.62f, 0.84f, 0.98f);
            var hillFar = new Color(0.98f, 0.88f, 0.45f);
            var hillNear = new Color(0.95f, 0.78f, 0.32f);
            var water = new Color(0.28f, 0.62f, 0.95f);
            var waterDeep = new Color(0.18f, 0.48f, 0.82f);

            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var t = y / (float)(h - 1);
                Color c;
                if (t < 0.42f)
                    c = sky;
                else if (t < 0.58f)
                    c = Color.Lerp(hillFar, hillNear, (t - 0.42f) / 0.16f);
                else
                    c = Color.Lerp(water, waterDeep, (t - 0.58f) / 0.42f);
                tex.SetPixel(x, y, c);
            }

            // Rolling hills
            for (var i = 0; i < w; i++)
            {
                var hillY = (int)(h * 0.52f + Mathf.Sin(i * 0.018f) * 14f + Mathf.Sin(i * 0.041f) * 8f);
                for (var y = 0; y < hillY && y < h; y++)
                {
                    if (y / (float)(h - 1) >= 0.42f)
                        continue;
                    var t = y / (float)Mathf.Max(1, hillY);
                    tex.SetPixel(i, y, Color.Lerp(hillNear, hillFar, t * 0.6f));
                }
            }

            // Lily pads
            FillEllipse(tex, 110, 300, 52, 18, new Color(0.35f, 0.68f, 0.18f));
            FillEllipse(tex, 340, 310, 46, 16, new Color(0.32f, 0.64f, 0.16f));
            FillEllipse(tex, 225, 318, 78, 24, new Color(0.38f, 0.72f, 0.20f));

            var frog = FrogSprite();
            if (frog != null && frog.texture != null)
                BlitSprite(tex, frog, 225, 285, 200, 200);

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            _pondPreviewSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return _pondPreviewSprite;
        }

        static Sprite MakeCartoonFrogSprite()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);

            var outline = new Color(0.12f, 0.28f, 0.08f);
            var body = new Color(0.55f, 0.86f, 0.18f);
            var bodyDark = new Color(0.35f, 0.68f, 0.12f);
            var belly = new Color(0.93f, 0.95f, 0.55f);
            var spot = new Color(0.22f, 0.48f, 0.12f);

            FillEllipse(tex, 88, 210, 34, 22, outline);
            FillEllipse(tex, 88, 210, 28, 17, bodyDark);
            FillEllipse(tex, 168, 210, 34, 22, outline);
            FillEllipse(tex, 168, 210, 28, 17, bodyDark);

            FillEllipse(tex, 128, 150, 88, 78, outline);
            FillEllipse(tex, 128, 150, 80, 70, bodyDark);
            FillEllipse(tex, 128, 148, 74, 64, body);

            FillEllipse(tex, 128, 155, 42, 40, outline);
            FillEllipse(tex, 128, 155, 36, 34, belly);

            FillEllipse(tex, 78, 120, 14, 14, spot);
            FillEllipse(tex, 175, 125, 12, 12, spot);
            FillEllipse(tex, 95, 95, 10, 10, spot);

            FillEllipse(tex, 95, 78, 36, 36, outline);
            FillEllipse(tex, 95, 78, 31, 31, Color.white);
            FillEllipse(tex, 98, 80, 14, 14, outline);
            FillEllipse(tex, 104, 72, 5, 5, Color.white);

            FillEllipse(tex, 161, 78, 36, 36, outline);
            FillEllipse(tex, 161, 78, 31, 31, Color.white);
            FillEllipse(tex, 164, 80, 14, 14, outline);
            FillEllipse(tex, 170, 72, 5, 5, Color.white);

            DrawSmile(tex, 128, 118, 28, outline);
            FillEllipse(tex, 118, 105, 3, 3, outline);
            FillEllipse(tex, 138, 105, 3, 3, outline);

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static void DrawSmile(Texture2D tex, float cx, float cy, float radius, Color color)
        {
            for (var a = -50; a <= 50; a++)
            {
                var rad = a * Mathf.Deg2Rad;
                var x = Mathf.RoundToInt(cx + Mathf.Cos(rad) * radius);
                var y = Mathf.RoundToInt(cy - Mathf.Sin(rad) * radius * 0.55f);
                if (x < 0 || x >= tex.width || y < 0 || y >= tex.height)
                    continue;
                tex.SetPixel(x, y, color);
                if (y + 1 < tex.height)
                    tex.SetPixel(x, y + 1, color);
            }
        }

        static void BlitSprite(Texture2D dest, Sprite sprite, int centerX, int centerY, int drawW, int drawH)
        {
            var src = sprite.texture;
            if (src == null)
                return;

            Texture2D readable = src;
            try
            {
                if (!src.isReadable)
                {
                    var tmp = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
                    Graphics.Blit(src, tmp);
                    var prev = RenderTexture.active;
                    RenderTexture.active = tmp;
                    readable = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                    readable.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                    readable.Apply();
                    RenderTexture.active = prev;
                    RenderTexture.ReleaseTemporary(tmp);
                }
            }
            catch
            {
                return;
            }

            var rect = sprite.rect;
            for (var y = 0; y < drawH; y++)
            for (var x = 0; x < drawW; x++)
            {
                var u = x / (float)(drawW - 1);
                var v = y / (float)(drawH - 1);
                var sx = Mathf.FloorToInt(rect.x + u * (rect.width - 1));
                var sy = Mathf.FloorToInt(rect.y + v * (rect.height - 1));
                var c = readable.GetPixel(sx, sy);
                if (c.a < 0.08f)
                    continue;
                var dx = centerX - drawW / 2 + x;
                var dy = centerY - drawH / 2 + y;
                if (dx < 0 || dy < 0 || dx >= dest.width || dy >= dest.height)
                    continue;
                var under = dest.GetPixel(dx, dy);
                dest.SetPixel(dx, dy, Color.Lerp(under, c, c.a));
            }
        }

        static Sprite MakeRoundedRect(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var inside = InsideRoundedRect(x, y, size, size, radius);
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        static bool InsideRoundedRect(int x, int y, int w, int h, int r)
        {
            var cx = Mathf.Clamp(x, r, w - 1 - r);
            var cy = Mathf.Clamp(y, r, h - 1 - r);
            var dx = x - cx;
            var dy = y - cy;
            return dx * dx + dy * dy <= r * r;
        }

        static Sprite MakeStar(bool filled)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);
            var cx = 31.5f;
            var cy = 31.5f;
            var outer = filled ? 28f : 26f;
            var inner = filled ? 12f : 11f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                if (!PointInStar(x, y, cx, cy, outer, inner))
                    continue;
                if (filled)
                {
                    var t = y / (float)size;
                    tex.SetPixel(x, y, Color.Lerp(MidGreen, GoldStar, t));
                }
                else
                {
                    tex.SetPixel(x, y, new Color(DarkGreen.r, DarkGreen.g, DarkGreen.b, 0.85f));
                }
            }

            if (!filled)
            {
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var on = PointInStar(x, y, cx, cy, outer, inner);
                    var inn = PointInStar(x, y, cx, cy, outer - 5f, inner - 2f);
                    if (on && !inn)
                        tex.SetPixel(x, y, DarkGreen);
                    else if (inn)
                        tex.SetPixel(x, y, new Color(MidGreen.r, MidGreen.g, MidGreen.b, 0.55f));
                }
            }

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static bool PointInStar(float x, float y, float cx, float cy, float outer, float inner)
        {
            var dx = x - cx;
            var dy = y - cy;
            var angle = Mathf.Atan2(dy, dx);
            var r = Mathf.Sqrt(dx * dx + dy * dy);
            var a = (angle + Mathf.PI / 2f + Mathf.PI * 2f) % (Mathf.PI * 2f);
            var seg = Mathf.PI * 2f / 5f;
            var local = a % seg;
            var t = Mathf.Abs(local - seg * 0.5f) / (seg * 0.5f);
            var edge = Mathf.Lerp(outer, inner, t);
            return r <= edge;
        }

        static Sprite MakeClockIcon()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);
            FillEllipse(tex, 32, 32, 26, 26, Highlight);
            FillEllipse(tex, 32, 32, 20, 20, PaleYellow);
            FillEllipse(tex, 32, 32, 16, 16, MidGreen);
            for (var i = 0; i < 14; i++)
                tex.SetPixel(32, 32 + i, Color.white);
            for (var i = 0; i < 10; i++)
                tex.SetPixel(32 + i, 32, Color.white);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeArrowLeft()
        {
            return MakeChevronArrow(true);
        }

        static Sprite MakeArrowRight()
        {
            return MakeChevronArrow(false);
        }

        static Sprite MakeChevronArrow(bool pointLeft)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);
            var col = RankFill;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var cy = Mathf.Abs(y - 32);
                var tip = pointLeft ? 18 + cy * 0.9f : size - 18 - cy * 0.9f;
                if (pointLeft)
                {
                    if (x > tip && x < tip + 14 && cy < 22)
                        tex.SetPixel(x, y, col);
                }
                else if (x < tip && x > tip - 14 && cy < 22)
                {
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeHintArrow()
        {
            // Thin hand-drawn curve: left → down-right, like the hub reference.
            const int w = 220;
            const int h = 120;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Clear(tex);
            var col = Ink;

            Vector2 Pos(float t)
            {
                // Quadratic-ish curve from upper-left to lower-right
                var x = Mathf.Lerp(18f, 175f, t);
                var y = Mathf.Lerp(78f, 38f, t) - Mathf.Sin(t * Mathf.PI) * 28f;
                return new Vector2(x, y);
            }

            Vector2 prev = Pos(0f);
            for (var i = 1; i <= 64; i++)
            {
                var p = Pos(i / 64f);
                var steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(prev, p)));
                for (var s = 0; s <= steps; s++)
                {
                    var pt = Vector2.Lerp(prev, p, s / (float)steps);
                    var x = Mathf.RoundToInt(pt.x);
                    var y = Mathf.RoundToInt(pt.y);
                    for (var oy = -2; oy <= 2; oy++)
                    for (var ox = -2; ox <= 2; ox++)
                    {
                        if (ox * ox + oy * oy > 5)
                            continue;
                        var px = x + ox;
                        var py = y + oy;
                        if (px >= 0 && px < w && py >= 0 && py < h)
                            tex.SetPixel(px, py, col);
                    }
                }

                prev = p;
            }

            // Arrow head aimed toward the frog (right / slightly down)
            var tip = Pos(1f);
            var dir = (Pos(1f) - Pos(0.85f)).normalized;
            var perp = new Vector2(-dir.y, dir.x);
            for (var i = 0; i < 22; i++)
            {
                var along = tip + dir * i;
                var spread = (1f - i / 22f) * 11f;
                for (var s = -Mathf.CeilToInt(spread); s <= Mathf.CeilToInt(spread); s++)
                {
                    var pt = along + perp * s * 0.55f;
                    var x = Mathf.RoundToInt(pt.x);
                    var y = Mathf.RoundToInt(pt.y);
                    if (x >= 0 && x < w && y >= 0 && y < h)
                        tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeTrophyIcon()
        {
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);
            var gold = TrophyGold;
            var goldHi = new Color(1f, 0.92f, 0.45f);
            var goldLo = new Color(0.85f, 0.55f, 0.08f);

            // Cup body
            FillEllipse(tex, 48, 58, 24, 20, gold);
            FillEllipse(tex, 48, 60, 18, 14, goldHi);
            // Star in cup
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                if (PointInStar(x, y, 48f, 58f, 10f, 4.2f))
                    tex.SetPixel(x, y, goldLo);
            }

            // Stem
            for (var y = 28; y < 46; y++)
            for (var x = 42; x < 54; x++)
                tex.SetPixel(x, y, gold);
            // Base
            for (var y = 18; y < 28; y++)
            for (var x = 34; x < 62; x++)
                tex.SetPixel(x, y, goldLo);
            for (var y = 12; y < 20; y++)
            for (var x = 26; x < 70; x++)
                tex.SetPixel(x, y, gold);

            // Handles
            for (var a = 0; a < 36; a++)
            {
                var ang = -0.2f + a / 36f * Mathf.PI * 1.1f;
                for (var t = -2; t <= 2; t++)
                {
                    var lx = Mathf.RoundToInt(24 + Mathf.Cos(ang) * (14 + t * 0.3f));
                    var ly = Mathf.RoundToInt(56 + Mathf.Sin(ang) * (16 + t * 0.3f));
                    var rx = Mathf.RoundToInt(72 - Mathf.Cos(ang) * (14 + t * 0.3f));
                    if (lx >= 0 && lx < size && ly >= 0 && ly < size)
                        tex.SetPixel(lx, ly, gold);
                    if (rx >= 0 && rx < size && ly >= 0 && ly < size)
                        tex.SetPixel(rx, ly, gold);
                }
            }

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeGearIcon()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);
            var col = Color.white;
            var cx = 31.5f;
            var cy = 31.5f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = x - cx;
                var dy = y - cy;
                var r = Mathf.Sqrt(dx * dx + dy * dy);
                var ang = Mathf.Atan2(dy, dx);
                var teeth = 0.5f + 0.5f * Mathf.Cos(ang * 8f);
                var outer = 22f + teeth * 6f;
                if (r <= outer && r >= 10f)
                    tex.SetPixel(x, y, col);
                else if (r < 8f)
                    tex.SetPixel(x, y, Color.clear);
            }

            FillEllipse(tex, 32, 32, 7, 7, Charcoal);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeSpeakerIcon(bool muted)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);
            var col = Color.white;

            // Body (rounded square)
            for (var y = 22; y <= 42; y++)
            for (var x = 10; x <= 24; x++)
                tex.SetPixel(x, y, col);

            // Cone
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                if (x < 22 || x > 40)
                    continue;
                var t = (x - 22) / 18f;
                var half = 8f + t * 16f;
                if (Mathf.Abs(y - 32) <= half)
                    tex.SetPixel(x, y, col);
            }

            if (muted)
            {
                // Slash
                for (var i = -2; i <= 2; i++)
                for (var t = 0; t < 52; t++)
                {
                    var x = 10 + t;
                    var y = 12 + t + i;
                    if (x >= 0 && x < size && y >= 0 && y < size)
                        tex.SetPixel(x, y, col);
                }
            }
            else
            {
                // Sound waves
                DrawSpeakerArc(tex, 42, 32, 10, 14, col);
                DrawSpeakerArc(tex, 42, 32, 16, 20, col);
            }

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static void DrawSpeakerArc(Texture2D tex, float cx, float cy, float rMin, float rMax, Color col)
        {
            for (var y = 0; y < tex.height; y++)
            for (var x = 0; x < tex.width; x++)
            {
                var dx = x - cx;
                var dy = y - cy;
                if (dx < 0f)
                    continue;
                var r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r < rMin || r > rMax)
                    continue;
                var ang = Mathf.Atan2(dy, dx);
                if (ang > -0.9f && ang < 0.9f)
                    tex.SetPixel(x, y, col);
            }
        }

        static void Clear(Texture2D tex)
        {
            var clear = Color.clear;
            for (var y = 0; y < tex.height; y++)
            for (var x = 0; x < tex.width; x++)
                tex.SetPixel(x, y, clear);
        }

        static void FillEllipse(Texture2D tex, float cx, float cy, float rx, float ry, Color color)
        {
            var minX = Mathf.Max(0, Mathf.FloorToInt(cx - rx));
            var maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + rx));
            var minY = Mathf.Max(0, Mathf.FloorToInt(cy - ry));
            var maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + ry));
            for (var y = minY; y <= maxY; y++)
            for (var x = minX; x <= maxX; x++)
            {
                var nx = (x - cx) / rx;
                var ny = (y - cy) / ry;
                if (nx * nx + ny * ny <= 1f)
                    tex.SetPixel(x, y, color);
            }
        }
    }
}
