using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    public static class UiFactory
    {
        static Sprite _whiteSprite;
        static Sprite _roundedSprite;
        static Sprite _starFilled;
        static Sprite _starEmpty;
        static Sprite _clockIcon;
        static Sprite _arrowLeft;
        static Sprite _hintArrow;
        static Sprite _trophyIcon;
        static Sprite _gearIcon;
        static Sprite _frogSprite;
        static Sprite _frogSideSprite;
        static Sprite _frogHappySprite;
        static Sprite _pondPreviewSprite;

        public static readonly Color WarmBgTop = new Color(0.92f, 0.58f, 0.22f);
        public static readonly Color WarmBgBottom = new Color(0.72f, 0.38f, 0.14f);
        public static readonly Color WarmBgCenter = new Color(1f, 0.72f, 0.28f);
        public static readonly Color WarmBgEdge = new Color(0.55f, 0.28f, 0.1f);
        public static readonly Color ChipBrown = new Color(0.42f, 0.24f, 0.12f);
        public static readonly Color ChipBrownDark = new Color(0.32f, 0.17f, 0.08f);
        public static readonly Color LimeBorder = new Color(0.55f, 0.92f, 0.22f);
        public static readonly Color LimeBorderDark = new Color(0.28f, 0.62f, 0.12f);
        public static readonly Color TitleOrange = new Color(1f, 0.62f, 0.12f);
        public static readonly Color TitleGreen = new Color(0.45f, 0.86f, 0.22f);
        public static readonly Color RankGold = new Color(1f, 0.78f, 0.18f);
        public static readonly Color GoldStar = new Color(1f, 0.82f, 0.12f);
        public static readonly Color CloseBlue = new Color(0.22f, 0.58f, 0.98f);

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

        public static Sprite StarFilledSprite => _starFilled ??= MakeStar(true);
        public static Sprite StarEmptySprite => _starEmpty ??= MakeStar(false);
        public static Sprite ClockIconSprite => _clockIcon ??= MakeClockIcon();
        public static Sprite ArrowLeftSprite => _arrowLeft ??= MakeArrowLeft();
        public static Sprite HintArrowSprite => _hintArrow ??= MakeHintArrow();
        public static Sprite TrophyIconSprite => _trophyIcon ??= MakeTrophyIcon();
        public static Sprite GearIconSprite => _gearIcon ??= MakeGearIcon();

        public static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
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

        public static Button GlossyIconButton(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size, Sprite icon, Color iconColor)
        {
            var shadow = Box(parent, name + "Shadow", Vector2.zero, size + new Vector2(8, 8),
                new Color(0, 0, 0, 0.28f), true);
            AnchorCorner(shadow, anchor, anchoredPos + new Vector2(0, -5), size + new Vector2(8, 8));

            var btn = Button(parent, name, Vector2.zero, size, ChipBrown, "", 1, true);
            AnchorCorner(btn.GetComponent<RectTransform>(), anchor, anchoredPos, size);
            Box(btn.transform, "Gloss", new Vector2(0, size.y * 0.22f),
                new Vector2(size.x - 16, size.y * 0.36f), new Color(1f, 1f, 1f, 0.14f), true);

            var iconBox = Box(btn.transform, "Icon", Vector2.zero, size * 0.58f, Color.clear);
            var img = iconBox.GetComponent<Image>();
            img.sprite = icon;
            img.color = iconColor;
            img.preserveAspect = true;
            return btn;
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
            Text(rt, "Label", label, fontSize, Color.white);
            return btn;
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

        public static RectTransform GlossyChip(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
            Vector2 size)
        {
            var shadow = Box(parent, name + "Shadow", Vector2.zero, size + new Vector2(6, 6),
                new Color(0, 0, 0, 0.25f), true);
            AnchorCorner(shadow, anchor, anchoredPos + new Vector2(0, -4), size + new Vector2(6, 6));

            var chip = Box(parent, name, Vector2.zero, size, ChipBrown, true);
            AnchorCorner(chip, anchor, anchoredPos, size);

            Box(chip, "Gloss", new Vector2(0, size.y * 0.22f), new Vector2(size.x - 18, size.y * 0.38f),
                new Color(1f, 1f, 1f, 0.12f), true);
            return chip;
        }

        public static Text Text(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool shadowed = false)
        {
            if (shadowed)
            {
                var shadow = Text(parent, name + "Shadow", content, fontSize, new Color(0, 0, 0, 0.55f), align);
                shadow.rectTransform.anchoredPosition = new Vector2(3, -3);
            }

            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            var text = go.AddComponent<Text>();
            text.font = ResolveFont();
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

        public static void SetText(Text text, string content)
        {
            if (text == null)
                return;
            text.text = content;
            // Keep drop-shadow sibling in sync (created by Text(..., shadowed: true))
            var shadowTf = text.transform.parent != null
                ? text.transform.parent.Find(text.gameObject.name + "Shadow")
                : null;
            if (shadowTf != null)
            {
                var shadow = shadowTf.GetComponent<Text>();
                if (shadow != null)
                    shadow.text = content;
            }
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
            Text(rt, "Label", label, fontSize, Color.white);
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

        static Sprite LoadSpriteFromPngFile(string fileName)
        {
            var candidates = new[]
            {
                Path.Combine(Application.dataPath, "_Project", "Resources", "Art", fileName),
                Path.Combine(Application.streamingAssetsPath, fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "_Project", "Resources", "Art", fileName)
            };

            foreach (var path in candidates)
            {
                if (!File.Exists(path))
                    continue;
                try
                {
                    var bytes = File.ReadAllBytes(path);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!tex.LoadImage(bytes))
                        continue;
                    tex.filterMode = FilterMode.Bilinear;
                    return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                        100f);
                }
                catch
                {
                    // try next path
                }
            }

            return null;
        }

        public static Sprite PondPreviewSprite()
        {
            if (_pondPreviewSprite != null)
                return _pondPreviewSprite;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);

            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var t = y / (float)(size - 1);
                var water = Color.Lerp(new Color(0.12f, 0.42f, 0.82f), new Color(0.45f, 0.78f, 0.98f), t);
                if (y > 170)
                {
                    var bank = Mathf.InverseLerp(170, 255, y);
                    water = Color.Lerp(water, new Color(0.55f, 0.75f, 0.35f), bank * 0.55f);
                }

                tex.SetPixel(x, y, water);
            }

            FillEllipse(tex, 128, 78, 78, 30, new Color(0.05f, 0.08f, 0.05f));
            FillEllipse(tex, 128, 84, 74, 28, new Color(0.12f, 0.42f, 0.16f));
            FillEllipse(tex, 128, 88, 62, 20, new Color(0.2f, 0.58f, 0.22f));

            var frog = FrogSprite();
            if (frog != null && frog.texture != null)
                BlitSprite(tex, frog, 128, 150, 170, 170);

            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            _pondPreviewSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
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
                    tex.SetPixel(x, y, Color.Lerp(new Color(1f, 0.55f, 0.05f), GoldStar, t));
                }
                else
                {
                    tex.SetPixel(x, y, new Color(0.2f, 0.45f, 0.12f, 0.85f));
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
                        tex.SetPixel(x, y, new Color(0.15f, 0.35f, 0.08f, 1f));
                    else if (inn)
                        tex.SetPixel(x, y, new Color(0.25f, 0.55f, 0.15f, 0.55f));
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
            FillEllipse(tex, 32, 32, 26, 26, new Color(1f, 0.7f, 0.15f));
            FillEllipse(tex, 32, 32, 20, 20, new Color(1f, 0.85f, 0.35f));
            FillEllipse(tex, 32, 32, 16, 16, new Color(0.95f, 0.55f, 0.1f));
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
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);
            var col = new Color(1f, 0.55f, 0.12f);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var cy = Mathf.Abs(y - 32);
                var tip = 18 + cy * 0.9f;
                if (x > tip && x < tip + 14 && cy < 22)
                    tex.SetPixel(x, y, col);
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
            var col = new Color(0.25f, 0.12f, 0.05f, 1f);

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
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Clear(tex);
            var gold = new Color(1f, 0.82f, 0.18f);
            var dark = new Color(0.75f, 0.45f, 0.05f);
            FillEllipse(tex, 32, 38, 16, 14, gold);
            FillEllipse(tex, 32, 40, 12, 10, new Color(1f, 0.9f, 0.35f));
            for (var y = 18; y < 30; y++)
            for (var x = 28; x < 36; x++)
                tex.SetPixel(x, y, gold);
            for (var y = 12; y < 18; y++)
            for (var x = 22; x < 42; x++)
                tex.SetPixel(x, y, dark);
            for (var y = 8; y < 14; y++)
            for (var x = 18; x < 46; x++)
                tex.SetPixel(x, y, gold);
            // handles
            for (var a = 0; a < 20; a++)
            {
                var ang = Mathf.PI * 0.15f + a / 20f * Mathf.PI * 0.7f;
                var lx = Mathf.RoundToInt(16 + Mathf.Cos(ang) * 8);
                var ly = Mathf.RoundToInt(38 + Mathf.Sin(ang) * 10);
                var rx = Mathf.RoundToInt(48 - Mathf.Cos(ang) * 8);
                if (lx >= 0 && lx < size && ly >= 0 && ly < size)
                    tex.SetPixel(lx, ly, gold);
                if (rx >= 0 && rx < size && ly >= 0 && ly < size)
                    tex.SetPixel(rx, ly, gold);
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

            FillEllipse(tex, 32, 32, 7, 7, new Color(0.42f, 0.24f, 0.12f));
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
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
