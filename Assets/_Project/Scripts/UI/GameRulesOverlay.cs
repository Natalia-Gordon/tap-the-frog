using System;
using System.Collections.Generic;
using TapTheFrog.Core;
using TapTheFrog.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    /// <summary>
    /// Rules popup overlaid on the Jump the Frog game screen.
    /// Frame art: jump_rules_popup.png + CTA crop jump_rules_cta.png
    /// </summary>
    public static class GameRulesOverlay
    {
        const float ArtAspect = 941f / 556f;
        const float PopupWidth = 1360f;
        static float PopupHeight => PopupWidth / ArtAspect;

        const float TitleCenterXNorm = 0f;
        // Measured wood-plank center on jump_rules_popup.png (941×556).
        const float TitleCenterYNorm = 0.409f;
        const float TitleWidthNorm = 0.68f;
        // Match plank height so MiddleCenter lands inside the wood, not a tall empty root.
        const float TitleHeightNorm = 0.118f;
        const float TitleFontSize = 48f;
        const float TitleVerticalNudge = 0f;
        const float TitleOutlinePx = 1f;
        // Hebrew bold metrics sit slightly low — nudge up for optical center.
        const float TitleOpticalY = 6f;

        const float ContentTopYNorm = 0.248f;
        // Leave room above the green CTA; slightly taller content band for the extra tip line.
        const float ContentBottomYNorm = -0.198f;
        const float GapHeight = 10f;
        const float LineWidthNorm = 0.80f;
        const float LineFontSize = 36f;
        const float IntroFontSize = 34f;
        const float BodyOutlinePx = 1f;
        // Jump control thumbnails in the rules list — identical box for one + double.
        const float JumpIconHeight = 48f;
        const float JumpIconAspect = 400f / 225f;
        const float ButtonFontSize = 40f;
        const float ButtonOutlinePx = 1f;
        // Optical center inside the glossy CTA capsule (Hebrew metrics sit slightly low).
        const float ButtonLabelYOffset = 5f;

        // Procedural glossy leaf CTA (tools/_make_rules_cta.py).
        const float BtnCenterXNorm = 0f;
        const float BtnCenterYNorm = -0.408f;
        const float BtnWidthNorm = 0.28f;
        const float BtnHeightNorm = 0.155f;

        public const string StartButtonLabel = "התחל";
        public const string ResumeButtonLabel = "חזור למשחק";

        static readonly CartoonTextPalette TitlePalette = new CartoonTextPalette(
            new Color(1f, 0.88f, 0.32f),
            new Color(0.95f, 0.62f, 0.12f));

        struct RuleLine
        {
            public string Text;
            public string LtrPart;
            public string HebrewSuffix;
            public Sprite Icon;
            public CartoonTextPalette Palette;
            public float FontSize;
            public bool IsGap;
            public bool HardShadow;

            public bool IsIcon => Icon != null;
            public bool IsSplit => LtrPart != null && Icon == null;
            public bool IsTriple => HebrewSuffix != null;
        }

        public static GameObject Show(
            Transform canvasRoot,
            MiniGameDef def,
            Action onContinue,
            Action onBack = null,
            string continueButtonLabel = null)
        {
            if (canvasRoot == null)
                return null;

            var buttonLabel = string.IsNullOrEmpty(continueButtonLabel)
                ? StartButtonLabel
                : continueButtonLabel;

            var root = new GameObject("GameRules");
            root.transform.SetParent(canvasRoot, false);
            root.transform.SetAsLastSibling();
            var rootRt = root.AddComponent<RectTransform>();
            UiFactory.Stretch(rootRt);

            UiFactory.Panel(root.transform, "Dim", new Color(0.04f, 0.08f, 0.03f, 0.58f));

            var modalW = PopupWidth;
            var modalH = PopupHeight;
            var modal = UiFactory.Empty(root.transform, "Modal", Vector2.zero, new Vector2(modalW, modalH));

            var sprite = UiFactory.JumpRulesPopupSprite;
            if (sprite != null)
            {
                var frame = UiFactory.SpriteGraphic(modal, "Frame", Vector2.zero,
                    new Vector2(modalW, modalH), sprite, false);
                frame.preserveAspect = false;
                frame.type = Image.Type.Simple;
                frame.raycastTarget = false;
            }
            else
            {
                UiFactory.Box(modal, "Fallback", Vector2.zero, new Vector2(modalW, modalH),
                    new Color(0.97f, 0.91f, 0.75f), true);
            }

            var titleSize = new Vector2(modalW * TitleWidthNorm, modalH * TitleHeightNorm);
            var titlePos = new Vector2(modalW * TitleCenterXNorm, modalH * TitleCenterYNorm + TitleVerticalNudge);
            var titleRoot = UiFactory.Empty(modal, "TitleRoot", titlePos, titleSize);
            var title = UiFactory.CartoonText(titleRoot, "Title", VisualRtl("כללי המשחק"), (int)TitleFontSize,
                TitlePalette, TextAnchor.MiddleCenter, TitleOutlinePx, hardShadow: false);
            UiFactory.OffsetTextStack(title, new Vector2(0f, TitleOpticalY));
            title.transform.SetAsLastSibling();

            BuildRuleLines(modal, modalW, modalH);

            var startBtn = BuildContinueButton(modal, modalW, modalH, buttonLabel, () =>
            {
                if (root != null)
                    UnityEngine.Object.Destroy(root);
                onContinue?.Invoke();
            });

            if (onBack != null)
            {
                var close = UiFactory.RoundBadgeButton(modal, "Close", new Vector2(0.5f, 0.5f),
                    new Vector2(modalW * 0.5f - 18f, modalH * 0.5f - 12f),
                    new Vector2(78, 78), UiFactory.CarouselCloseBlue, "X", 36);
                close.onClick.AddListener(() =>
                {
                    GameServices.Instance.Audio.PlayClick();
                    if (root != null)
                        UnityEngine.Object.Destroy(root);
                    onBack.Invoke();
                });
                UiKeyboard.WireSubmit(close);
            }

            var gate = root.AddComponent<GameRulesGate>();
            gate.Arm(startBtn);
            return root;
        }

        static void BuildRuleLines(Transform modal, float modalW, float modalH)
        {
            var entries = new List<RuleLine>(BuildRuleLineEntries());
            var lineW = modalW * LineWidthNorm;
            var topY = modalH * ContentTopYNorm;
            var bottomY = modalH * ContentBottomYNorm;
            var span = topY - bottomY;

            var gapCount = 0;
            var lineCount = 0;
            foreach (var entry in entries)
            {
                if (entry.IsGap)
                    gapCount++;
                else
                    lineCount++;
            }

            var gapTotal = gapCount * GapHeight;
            var rowHeight = lineCount > 0 ? (span - gapTotal) / lineCount : 30f;
            var y = topY;

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.IsGap)
                {
                    y -= GapHeight;
                    continue;
                }

                var rowCenterY = y - rowHeight * 0.5f;
                var row = UiFactory.Empty(modal, "RuleLine" + i, new Vector2(0, rowCenterY),
                    new Vector2(lineW, rowHeight));
                if (entry.IsTriple)
                    BuildTripleRuleLine(row, entry);
                else if (entry.IsIcon)
                    BuildIconRuleLine(row, entry);
                else if (entry.IsSplit)
                    BuildSplitRuleLine(row, entry);
                else
                    UiFactory.CartoonText(row, "Text", entry.Text, (int)entry.FontSize, entry.Palette,
                        TextAnchor.MiddleCenter, BodyOutlinePx, entry.HardShadow);
                y -= rowHeight;
            }
        }

        static void BuildIconRuleLine(RectTransform row, RuleLine entry)
        {
            var h = row.sizeDelta.y;
            var gap = Mathf.Max(10f, entry.FontSize * 0.38f);
            // Shared size for both jump thumbnails (never stretch one differently).
            var iconH = Mathf.Min(JumpIconHeight, Mathf.Max(28f, h * 0.92f));
            var iconSize = new Vector2(iconH * JumpIconAspect, iconH);

            var iconBox = UiFactory.Empty(row, "Icon", Vector2.zero, iconSize);
            var img = iconBox.gameObject.AddComponent<Image>();
            img.sprite = entry.Icon;
            img.preserveAspect = true;
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            img.color = Color.white;

            var eqBox = UiFactory.Empty(row, "Eq", Vector2.zero, new Vector2(40f, h));
            var eq = UiFactory.CartoonText(eqBox, "Text", "=", (int)entry.FontSize, entry.Palette,
                TextAnchor.MiddleCenter, BodyOutlinePx, hardShadow: false);

            var heBox = UiFactory.Empty(row, "Hebrew", Vector2.zero, new Vector2(40f, h));
            var he = UiFactory.CartoonText(heBox, "Text", VisualRtl(entry.Text), (int)entry.FontSize,
                entry.Palette, TextAnchor.MiddleCenter, BodyOutlinePx, hardShadow: false);

            var eqW = Mathf.Max(8f, eq.preferredWidth + 6f);
            var heW = Mathf.Max(8f, he.preferredWidth + 6f);
            var total = iconSize.x + gap + eqW + gap + heW;

            var x = -total * 0.5f;
            iconBox.sizeDelta = iconSize;
            iconBox.anchoredPosition = new Vector2(x + iconSize.x * 0.5f, 0f);
            x += iconSize.x + gap;

            eqBox.sizeDelta = new Vector2(eqW, h);
            eqBox.anchoredPosition = new Vector2(x + eqW * 0.5f, 0f);
            x += eqW + gap;

            heBox.sizeDelta = new Vector2(heW, h);
            heBox.anchoredPosition = new Vector2(x + heW * 0.5f, 0f);
        }

        static void BuildSplitRuleLine(RectTransform row, RuleLine entry)
        {
            BuildPackedCenteredLine(row, entry.Palette, entry.FontSize,
                (entry.LtrPart, false),
                (entry.Text, true));
        }

        static void BuildTripleRuleLine(RectTransform row, RuleLine entry)
        {
            BuildPackedCenteredLine(row, entry.Palette, entry.FontSize,
                (entry.HebrewSuffix, true),
                (entry.LtrPart, false),
                (entry.Text, true));
        }

        static void BuildPackedCenteredLine(RectTransform row, CartoonTextPalette palette, float fontSize,
            params (string Text, bool Rtl)[] parts)
        {
            var h = row.sizeDelta.y;
            var gap = Mathf.Max(10f, fontSize * 0.38f);
            var boxes = new RectTransform[parts.Length];
            var texts = new Text[parts.Length];

            for (var i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                var box = UiFactory.Empty(row, "Part" + i, Vector2.zero, new Vector2(40f, h));
                var content = part.Rtl ? VisualRtl(part.Text) : part.Text;
                texts[i] = UiFactory.CartoonText(box, "Text", content, (int)fontSize, palette,
                    TextAnchor.MiddleCenter, BodyOutlinePx, hardShadow: false);
                boxes[i] = box;
            }

            var widths = new float[parts.Length];
            var total = gap * Mathf.Max(0, parts.Length - 1);
            for (var i = 0; i < parts.Length; i++)
            {
                widths[i] = Mathf.Max(8f, texts[i].preferredWidth + 6f);
                total += widths[i];
            }

            var x = -total * 0.5f;
            for (var i = 0; i < parts.Length; i++)
            {
                boxes[i].sizeDelta = new Vector2(widths[i], h);
                boxes[i].anchoredPosition = new Vector2(x + widths[i] * 0.5f, 0f);
                x += widths[i] + gap;
            }
        }

        static IEnumerable<RuleLine> BuildRuleLineEntries()
        {
            yield return Line(VisualRtl("עזרו לצפרדע לקפוץ על עלי הנופר!"), UiFactory.CartoonGreen, IntroFontSize);
            yield return Line(VisualRtl("יש לכם 60 שניות ו־5 חיים — אספו כמה שיותר כוכבים!"),
                UiFactory.CartoonGreen, IntroFontSize);
            yield return Line(VisualRtl("והרוויחו כוכב כל 30 קפיצות"), UiFactory.CartoonGreen, LineFontSize);
            yield return Gap();
            yield return Line(VisualRtl("קפיצה אחת = נקודה אחת"), UiFactory.CartoonGreen, LineFontSize);
            yield return Line(VisualRtl("קפיצה כפולה = שתי נקודות"), UiFactory.CartoonGreen, LineFontSize);
            yield return Line(VisualRtl("נפילה למים = חיים אחד פחות"), UiFactory.CartoonPink, LineFontSize);
            yield return Line(VisualRtl("בלי חיים לפני סוף הזמן = GAME OVER"), UiFactory.CartoonPink, LineFontSize);
            yield return Gap();

            // Same jump-button thumbnails on desktop and mobile (replaces Shift / side-button text).
            yield return IconLine("קפיצה אחת", UiFactory.JumpOneButtonSprite, UiFactory.CartoonGreen, LineFontSize);
            yield return IconLine("קפיצה כפולה", UiFactory.JumpDoubleButtonSprite, UiFactory.CartoonGreen, LineFontSize);
        }

        static RuleLine Line(string text, CartoonTextPalette palette, float fontSize, bool hardShadow = false) =>
            new RuleLine { Text = text, Palette = palette, FontSize = fontSize, HardShadow = hardShadow };

        static RuleLine IconLine(string hebrew, Sprite icon, CartoonTextPalette palette, float fontSize) =>
            new RuleLine { Text = hebrew, Icon = icon, Palette = palette, FontSize = fontSize, HardShadow = false };

        static RuleLine SplitLine(string hebrew, string ltrPart, CartoonTextPalette palette, float fontSize) =>
            new RuleLine { Text = hebrew, LtrPart = ltrPart, Palette = palette, FontSize = fontSize, HardShadow = false };

        static RuleLine PenaltyLine(string hebrewLabel, string ltrValue, string hebrewSuffix,
            CartoonTextPalette palette, float fontSize) =>
            new RuleLine
            {
                Text = hebrewLabel,
                LtrPart = ltrValue,
                HebrewSuffix = hebrewSuffix,
                Palette = palette,
                FontSize = fontSize,
                HardShadow = false
            };

        static RuleLine Gap() => new RuleLine { IsGap = true };

        /// <summary>
        /// Visual RTL for Unity UI Text (LTR mesh): reverse Hebrew runs, but keep
        /// numbers / Latin phrases intact so "60" and "GAME OVER" are not mirrored.
        /// </summary>
        public static string VisualRtl(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            var runs = new List<(bool ltr, string value)>();
            var i = 0;
            while (i < text.Length)
            {
                if (IsStrongLtr(text[i]))
                {
                    var start = i++;
                    while (i < text.Length)
                    {
                        if (IsStrongLtr(text[i]))
                        {
                            i++;
                            continue;
                        }

                        // Keep "GAME OVER", "150 / 60", etc. as one LTR run.
                        if (IsWeakLtr(text[i]) && HasStrongLtrAhead(text, i + 1))
                        {
                            i++;
                            continue;
                        }

                        break;
                    }

                    runs.Add((true, text.Substring(start, i - start)));
                }
                else
                {
                    var start = i++;
                    while (i < text.Length && !IsStrongLtr(text[i]))
                        i++;
                    runs.Add((false, text.Substring(start, i - start)));
                }
            }

            var chars = new char[text.Length];
            var w = 0;
            for (var r = runs.Count - 1; r >= 0; r--)
            {
                var run = runs[r].value;
                if (runs[r].ltr)
                {
                    for (var c = 0; c < run.Length; c++)
                        chars[w++] = run[c];
                }
                else
                {
                    for (var c = run.Length - 1; c >= 0; c--)
                        chars[w++] = run[c];
                }
            }

            return new string(chars);
        }

        static bool IsStrongLtr(char c) =>
            (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');

        static bool IsWeakLtr(char c) =>
            c == ' ' || c == '/' || c == ':' || c == '.' || c == ',' || c == '-' ||
            c == '+' || c == '%' || c == '\'';

        static bool HasStrongLtrAhead(string text, int index)
        {
            for (var i = index; i < text.Length; i++)
            {
                if (IsStrongLtr(text[i]))
                    return true;
                if (!IsWeakLtr(text[i]))
                    return false;
            }

            return false;
        }

        static Button BuildContinueButton(
            Transform modal, float modalW, float modalH, string labelHebrew, Action onContinue)
        {
            var size = new Vector2(modalW * BtnWidthNorm, modalH * BtnHeightNorm);
            var pos = new Vector2(modalW * BtnCenterXNorm, modalH * BtnCenterYNorm);

            var hit = UiFactory.Empty(modal, "StartHit", pos, size);

            // Animate the real leaf CTA art (not a rounded green rectangle overlay).
            var art = UiFactory.Empty(hit, "CtaArt", Vector2.zero, size);
            var artImg = art.gameObject.AddComponent<Image>();
            var ctaSprite = UiFactory.JumpRulesCtaSprite;
            if (ctaSprite != null)
            {
                artImg.sprite = ctaSprite;
                // Keep leaf-capsule proportions (do not stretch into a noisy rectangle).
                artImg.preserveAspect = true;
                artImg.type = Image.Type.Simple;
            }
            else
            {
                artImg.sprite = UiFactory.RoundedSprite;
                artImg.type = Image.Type.Sliced;
                artImg.color = new Color(0.45f, 0.82f, 0.28f, 1f);
            }

            artImg.raycastTarget = true;
            artImg.color = Color.white;

            var btn = hit.gameObject.AddComponent<Button>();
            btn.targetGraphic = artImg;
            // Unity built-in ColorTint: multiply on the CTA sprite (darker press, lively hover).
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.88f, 1f, 0.82f, 1f);
            colors.pressedColor = new Color(0.70f, 0.95f, 0.55f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.6f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.07f;
            btn.colors = colors;
            btn.interactable = false;

            var label = UiFactory.CartoonText(hit, "Label", VisualRtl(labelHebrew), (int)ButtonFontSize,
                UiFactory.CartoonWhite, TextAnchor.MiddleCenter, ButtonOutlinePx, hardShadow: false);
            UiFactory.OffsetTextStack(label, new Vector2(0f, ButtonLabelYOffset));
            label.raycastTarget = false;
            label.transform.SetAsLastSibling();

            var pulse = art.gameObject.AddComponent<RulesCtaPulse>();
            pulse.Bind(art, btn);

            btn.onClick.AddListener(() =>
            {
                GameServices.Instance.Audio.PlayClick();
                onContinue?.Invoke();
            });
            UiKeyboard.WireSubmit(btn);
            return btn;
        }
    }

    /// <summary>
    /// Scale-pulses the leaf CTA art only (label stays static). Brighten/press via Button ColorTint.
    /// </summary>
    sealed class RulesCtaPulse : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        RectTransform _art;
        Button _button;
        Vector3 _baseScale;
        bool _hover;
        bool _pressed;

        public void Bind(RectTransform art, Button button)
        {
            _art = art;
            _button = button;
            _baseScale = art != null ? art.localScale : Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData) => _hover = true;
        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            _pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData) => _pressed = true;
        public void OnPointerUp(PointerEventData eventData) => _pressed = false;

        void Update()
        {
            if (_art == null)
                return;

            var idle = 1f + Mathf.Sin(Time.unscaledTime * 3.1f) * 0.035f;
            float target;
            if (_button != null && _button.interactable && _pressed)
                target = 0.90f;
            else if (_button != null && _button.interactable && _hover)
                target = 0.94f; // Hover shrinks slightly (not grow).
            else
                target = idle;

            var s = Mathf.Lerp(_art.localScale.x / Mathf.Max(0.001f, _baseScale.x), target,
                1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            _art.localScale = _baseScale * s;
        }
    }

    sealed class GameRulesGate : MonoBehaviour
    {
        Button _start;
        float _readyAt;

        public void Arm(Button start)
        {
            _start = start;
            _readyAt = Time.unscaledTime + 0.35f;
        }

        void Update()
        {
            if (_start == null)
                return;
            if (Time.unscaledTime < _readyAt)
                return;

            _start.interactable = true;
            UiKeyboard.FocusSelectable(_start);
            enabled = false;
        }
    }
}
