using System;
using System.Collections.Generic;
using TapTheFrog.Core;
using TapTheFrog.Data;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    /// <summary>
    /// Rules popup overlaid on the Jump the Frog game screen.
    /// Frame art: docs/jump-the-frog-popup.jfif → jump_rules_popup.png
    /// </summary>
    public static class GameRulesOverlay
    {
        const float ArtAspect = 1010f / 574f;
        const float PopupWidth = 920f;
        static float PopupHeight => PopupWidth / ArtAspect;

        const float TitleCenterXNorm = 0f;
        const float TitleCenterYNorm = 0.392f;
        const float TitleWidthNorm = 0.6485f;
        const float TitleHeightNorm = 0.1307f;
        const float TitleFontSize = 34f;
        const float TitleVerticalNudge = 9f;

        const float ContentTopYNorm = 0.248f;
        const float ContentBottomYNorm = -0.162f;
        const float GapHeight = 12f;
        const float LineWidthNorm = 0.74f;
        const float LineFontSize = 26f;
        const float IntroFontSize = 24f;
        const float BodyOutlinePx = 1f;
        const float TitleOutlinePx = 0f;

        const float BtnCenterXNorm = 0.0005f;
        const float BtnCenterYNorm = -0.3998f;
        const float BtnWidthNorm = 0.3129f;
        const float BtnHeightNorm = 0.1185f;

        // docs/frog_with_clock.jfif — exact source pixels (keep aspect).
        const float FrogClockNativeW = 1062f;
        const float FrogClockNativeH = 992f;
        static float FrogClockAspect => FrogClockNativeW / FrogClockNativeH;
        // Small mascot sitting on the bottom-right frame lily pad.
        const float FrogClockHeight = 58f;
        static float FrogClockWidth => FrogClockHeight * FrogClockAspect;
        const float FrogClockXNorm = 0.402f;
        const float FrogClockYNorm = -0.348f;

        struct RuleLine
        {
            public string Text;
            public string LtrPart;
            public string HebrewSuffix;
            public CartoonTextPalette Palette;
            public float FontSize;
            public bool IsGap;
            public bool HardShadow;

            public bool IsSplit => LtrPart != null;
            public bool IsTriple => HebrewSuffix != null;
        }

        public static GameObject Show(Transform canvasRoot, MiniGameDef def, Action onContinue, Action onBack = null)
        {
            if (canvasRoot == null)
                return null;

            var root = new GameObject("GameRules");
            root.transform.SetParent(canvasRoot, false);
            root.transform.SetAsLastSibling();
            var rootRt = root.AddComponent<RectTransform>();
            UiFactory.Stretch(rootRt);

            UiFactory.Panel(root.transform, "Dim", new Color(0.04f, 0.08f, 0.03f, 0.55f));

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

            // Decorative mascot under the rule text / beside the start band (drawn before text).
            PlaceFrogWithClock(modal, modalW, modalH);

            var titleSize = new Vector2(modalW * TitleWidthNorm, modalH * TitleHeightNorm);
            var titlePos = new Vector2(modalW * TitleCenterXNorm, modalH * TitleCenterYNorm + TitleVerticalNudge);
            var titleRoot = UiFactory.Empty(modal, "TitleRoot", titlePos, titleSize);
            var title = UiFactory.CartoonText(titleRoot, "Title", VisualRtl("כללי המשחק"), (int)TitleFontSize,
                UiFactory.CartoonGold, TextAnchor.MiddleCenter, TitleOutlinePx, hardShadow: false);
            title.rectTransform.anchoredPosition = new Vector2(0f, 6f);

            BuildRuleLines(modal, modalW, modalH);

            var startBtn = BuildStartButton(modal, modalW, modalH, () =>
            {
                if (root != null)
                    UnityEngine.Object.Destroy(root);
                onContinue?.Invoke();
            });

            if (onBack != null)
            {
                var close = UiFactory.RoundBadgeButton(modal, "Close", new Vector2(0.5f, 0.5f),
                    new Vector2(modalW * 0.5f - 12f, modalH * 0.5f - 8f),
                    new Vector2(64, 64), UiFactory.CarouselCloseBlue, "X", 30);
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

        static void PlaceFrogWithClock(Transform modal, float modalW, float modalH)
        {
            var sprite = UiFactory.FrogWithClockSprite;
            if (sprite == null)
                return;

            var size = new Vector2(FrogClockWidth, FrogClockHeight);
            var pos = new Vector2(modalW * FrogClockXNorm, modalH * FrogClockYNorm);

            var img = UiFactory.SpriteGraphic(modal, "FrogWithClock", pos, size, sprite, false);
            img.preserveAspect = true;
            img.raycastTarget = false;
            // Above the frame art (on the right lily pad), below title/rules/button.
            img.transform.SetSiblingIndex(1);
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
                else if (entry.IsSplit)
                    BuildSplitRuleLine(row, entry);
                else
                    UiFactory.CartoonText(row, "Text", entry.Text, (int)entry.FontSize, entry.Palette,
                        TextAnchor.MiddleCenter, BodyOutlinePx, entry.HardShadow);
                y -= rowHeight;
            }
        }

        static void BuildSplitRuleLine(RectTransform row, RuleLine entry)
        {
            // Visual order (left → right) matches the previous split: LTR, then Hebrew.
            BuildPackedCenteredLine(row, entry.Palette, entry.FontSize,
                (entry.LtrPart, false),
                (entry.Text, true));
        }

        static void BuildTripleRuleLine(RectTransform row, RuleLine entry)
        {
            // Visual order: Hebrew suffix, LTR value, Hebrew label (e.g. שניות  -5  :נפילה למיים).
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
            yield return Gap();
            yield return Line(VisualRtl("קפיצה אחת = נקודה אחת"), UiFactory.CartoonGreen, LineFontSize);
            yield return Line(VisualRtl("קפיצה כפולה = שתי נקודות"), UiFactory.CartoonGreen, LineFontSize);
            yield return SplitLine("כוכבים:", "150 / 120 / 90 / 60 / 30", UiFactory.CartoonGold, LineFontSize);
            yield return PenaltyLine("נפילה למיים:", "-5", "שניות", UiFactory.CartoonPink, LineFontSize);
            yield return Gap();

            if (Application.isMobilePlatform)
            {
                yield return Line(VisualRtl("כפתור שמאלי = קפיצה אחת"), UiFactory.CartoonGold, LineFontSize);
                yield return Line(VisualRtl("כפתור ימני = קפיצה כפולה"), UiFactory.CartoonGold, LineFontSize);
            }
            else
            {
                yield return SplitLine("קפיצה אחת", "Left Shift =", UiFactory.CartoonGold, LineFontSize);
                yield return SplitLine("קפיצה כפולה", "Right Shift =", UiFactory.CartoonGold, LineFontSize);
            }
        }

        static RuleLine Line(string text, CartoonTextPalette palette, float fontSize, bool hardShadow = false) =>
            new RuleLine { Text = text, Palette = palette, FontSize = fontSize, HardShadow = hardShadow };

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

        public static string VisualRtl(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            var chars = text.ToCharArray();
            Array.Reverse(chars);
            return new string(chars);
        }

        static Button BuildStartButton(Transform modal, float modalW, float modalH, Action onContinue)
        {
            var size = new Vector2(modalW * BtnWidthNorm, modalH * BtnHeightNorm);
            var pos = new Vector2(modalW * BtnCenterXNorm, modalH * BtnCenterYNorm);

            var hit = UiFactory.Empty(modal, "StartHit", pos, size);
            var hitImg = hit.gameObject.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0.01f);
            hitImg.raycastTarget = true;

            var btn = hit.gameObject.AddComponent<Button>();
            btn.targetGraphic = hitImg;
            btn.transition = Selectable.Transition.None;
            btn.interactable = false;

            UiFactory.CartoonText(hit, "Label", VisualRtl("התחל משחק"), 27, UiFactory.CartoonWhite,
                TextAnchor.MiddleCenter, 1f, hardShadow: false);

            btn.onClick.AddListener(() =>
            {
                GameServices.Instance.Audio.PlayClick();
                onContinue?.Invoke();
            });
            UiKeyboard.WireSubmit(btn);
            return btn;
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
