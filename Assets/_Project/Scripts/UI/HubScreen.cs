using TapTheFrog.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    public class HubScreen : MonoBehaviour
    {
        Text _clocksText;
        Text _starsText;
        Text _rankText;
        Image _rankFill;
        Text _trophyBadge;
        GameObject _settingsRoot;
        GameObject _dailyRoot;

        void Start()
        {
            var services = GameServices.Instance;
            var canvas = UiFactory.CreateCanvas("HubCanvas");
            canvas.transform.SetParent(transform, false);

            UiFactory.RadialWarmBackground(canvas.transform, "Bg");
            BuildSilhouettes(canvas.transform);
            BuildTopBar(canvas.transform);
            BuildBottomBar(canvas.transform);
            // CTA + frog after Rank so they never draw underneath it
            BuildCenter(canvas.transform);

            services.Clocks.OnChanged += RefreshHud;
            services.Progress.OnChanged += RefreshHud;
            RefreshHud();

            if (services.Clocks.IsDailyAvailable())
                ShowDailyBonus(canvas.transform);
        }

        void OnDestroy()
        {
            var services = GameServices.Instance;
            if (services == null)
                return;
            services.Clocks.OnChanged -= RefreshHud;
            services.Progress.OnChanged -= RefreshHud;
        }

        void BuildSilhouettes(Transform parent)
        {
            // Soft frog ghosts like the reference hub atmosphere.
            PlaceSilhouette(parent, "SilL1", new Vector2(-620, 40), new Vector2(260, 260), 0.11f, -12f, true);
            PlaceSilhouette(parent, "SilL2", new Vector2(-480, -160), new Vector2(180, 180), 0.08f, 8f, false);
            PlaceSilhouette(parent, "SilR1", new Vector2(640, 20), new Vector2(280, 280), 0.12f, 10f, true);
            PlaceSilhouette(parent, "SilR2", new Vector2(470, -180), new Vector2(170, 170), 0.08f, -6f, false);
        }

        static void PlaceSilhouette(Transform parent, string name, Vector2 pos, Vector2 size, float alpha,
            float zRot, bool useSide)
        {
            var sil = UiFactory.Box(parent, name, pos, size, Color.clear);
            var img = sil.GetComponent<Image>();
            img.sprite = useSide ? UiFactory.FrogSideSprite() : UiFactory.FrogSprite();
            img.color = new Color(1f, 0.7f, 0.3f, alpha);
            img.preserveAspect = true;
            img.raycastTarget = false;
            sil.localEulerAngles = new Vector3(0, 0, zRot);
        }

        void BuildTopBar(Transform parent)
        {
            // Clocks chip — top left
            var clocks = UiFactory.GlossyChip(parent, "Clocks", new Vector2(0, 1), new Vector2(36, -28),
                new Vector2(210, 78));
            var clockIcon = UiFactory.Box(clocks, "Icon", new Vector2(-62, 0), new Vector2(52, 52), Color.clear);
            var cImg = clockIcon.GetComponent<Image>();
            cImg.sprite = UiFactory.ClockIconSprite;
            cImg.color = Color.white;
            cImg.preserveAspect = true;
            _clocksText = UiFactory.Text(
                UiFactory.Box(clocks, "Label", new Vector2(30, 0), new Vector2(120, 54), Color.clear),
                "ClocksText", "× 15", 36, Color.white);

            // Title — TAP THE (orange) / FROG (green)
            var titleRoot = UiFactory.Box(parent, "Title", new Vector2(0, 390), new Vector2(780, 150), Color.clear);
            UiFactory.Text(UiFactory.Box(titleRoot, "TapThe", new Vector2(0, 42), new Vector2(520, 50), Color.clear),
                "TapTheText", "TAP THE", 42, UiFactory.TitleOrange, TextAnchor.MiddleCenter, true);
            UiFactory.Text(UiFactory.Box(titleRoot, "FrogWord", new Vector2(0, -28), new Vector2(620, 90), Color.clear),
                "FrogText", "FROG", 86, UiFactory.TitleGreen, TextAnchor.MiddleCenter, true);

            // Stars chip — top right
            var stars = UiFactory.GlossyChip(parent, "Stars", new Vector2(1, 1), new Vector2(-110, -28),
                new Vector2(190, 78));
            _starsText = UiFactory.Text(
                UiFactory.Box(stars, "Label", new Vector2(-18, 0), new Vector2(110, 54), Color.clear),
                "StarsText", "0/70", 34, Color.white);
            var starIcon = UiFactory.Box(stars, "StarIcon", new Vector2(58, 0), new Vector2(48, 48), Color.clear);
            var sImg = starIcon.GetComponent<Image>();
            sImg.sprite = UiFactory.StarFilledSprite;
            sImg.color = Color.white;
            sImg.preserveAspect = true;

            // Blue close X overlapping stars chip
            var close = UiFactory.RoundBadgeButton(parent, "Close", new Vector2(1, 1), new Vector2(-28, -22),
                new Vector2(64, 64), UiFactory.CloseBlue, "X", 30);
            close.onClick.AddListener(() => Application.Quit());
        }

        void BuildCenter(Transform parent)
        {
            // CTA left of frog — kept mid-screen so it never sits under Rank
            var hintBox = UiFactory.Box(parent, "Hint", new Vector2(-380, 70), new Vector2(360, 140), Color.clear);
            UiFactory.Text(
                UiFactory.Box(hintBox, "HintTextBox", new Vector2(-10, 36), new Vector2(320, 70), Color.clear),
                "HintText", "Tap the frog to play", 32, Color.white, TextAnchor.MiddleCenter, true);

            var arrow = UiFactory.Box(hintBox, "Arrow", new Vector2(70, -28), new Vector2(200, 90), Color.clear);
            var aImg = arrow.GetComponent<Image>();
            aImg.sprite = UiFactory.HintArrowSprite;
            aImg.color = new Color(0.28f, 0.14f, 0.06f, 1f);
            aImg.preserveAspect = true;
            aImg.raycastTarget = false;

            var frogBtn = UiFactory.Button(parent, "Frog", new Vector2(90, 10), new Vector2(380, 380),
                Color.clear, "", 1, false);
            var img = frogBtn.GetComponent<Image>();
            UiFactory.BindFrogHover(frogBtn, img);

            frogBtn.onClick.AddListener(() =>
            {
                GameServices.Instance.Audio.PlayClick();
                GameFlow.Instance.ShowCarousel();
            });
        }

        void BuildBottomBar(Transform parent)
        {
            // Trophy — bottom left
            var trophy = UiFactory.GlossyIconButton(parent, "Trophy", new Vector2(0, 0), new Vector2(36, 36),
                new Vector2(108, 108), UiFactory.TrophyIconSprite, Color.white);
            var badge = UiFactory.Box(trophy.transform, "Badge", new Vector2(42, 42), new Vector2(40, 40),
                Color.clear);
            var badgeImg = badge.GetComponent<Image>();
            badgeImg.sprite = UiFactory.CircleSprite(UiFactory.CloseBlue, 64);
            badgeImg.color = Color.white;
            badgeImg.preserveAspect = true;
            _trophyBadge = UiFactory.Text(badge, "BadgeText", "3", 22, Color.white);

            // Settings — bottom right
            var settings = UiFactory.GlossyIconButton(parent, "Settings", new Vector2(1, 0), new Vector2(-36, 36),
                new Vector2(108, 108), UiFactory.GearIconSprite, Color.white);
            settings.onClick.AddListener(() => ShowSettings(parent));

            // Rank — bottom center, clear of CTA/arrow
            var rankRoot = UiFactory.Box(parent, "RankRoot", new Vector2(0, -390), new Vector2(820, 120),
                Color.clear);

            var barShadow = UiFactory.Box(rankRoot, "RankShadow", new Vector2(0, -22), new Vector2(760, 52),
                new Color(0, 0, 0, 0.28f), true);
            var barBg = UiFactory.Box(rankRoot, "RankBg", new Vector2(0, -16), new Vector2(740, 46),
                UiFactory.ChipBrownDark, true);
            BoxInsetHighlight(barBg, 740, 46);

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(barBg, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0, 0);
            fillRt.anchorMax = new Vector2(0.3f, 1);
            fillRt.offsetMin = new Vector2(6, 6);
            fillRt.offsetMax = new Vector2(-6, -6);
            _rankFill = fillGo.AddComponent<Image>();
            _rankFill.sprite = UiFactory.RoundedSprite;
            _rankFill.type = Image.Type.Sliced;
            _rankFill.color = new Color(1f, 0.58f, 0.12f);

            // Rank title drawn last so it never sits behind the bar
            _rankText = UiFactory.Text(
                UiFactory.Box(rankRoot, "RankLabel", new Vector2(0, 42), new Vector2(700, 44), Color.clear),
                "RankText", "Rank 0", 32, UiFactory.RankGold, TextAnchor.MiddleCenter, true);
        }

        static void BoxInsetHighlight(RectTransform parent, float w, float h)
        {
            UiFactory.Box(parent, "Gloss", new Vector2(0, h * 0.18f), new Vector2(w - 24, h * 0.34f),
                new Color(1f, 1f, 1f, 0.1f), true);
        }

        void RefreshHud()
        {
            var s = GameServices.Instance;
            if (_clocksText != null)
                _clocksText.text = "× " + s.Clocks.Clocks;
            if (_starsText != null)
                _starsText.text = s.Progress.TotalStars + "/" + s.Progress.MaxStars;
            if (_rankText != null)
                UiFactory.SetText(_rankText, s.Progress.RankTitle);
            if (_rankFill != null)
            {
                var rt = _rankFill.rectTransform;
                rt.anchorMax = new Vector2(Mathf.Clamp01(s.Progress.RankFill), 1f);
            }

            if (_trophyBadge != null)
                _trophyBadge.text = Mathf.Max(1, s.Progress.UnclaimedAchievementCount()).ToString();
        }

        void ShowDailyBonus(Transform parent)
        {
            if (_dailyRoot != null)
                Destroy(_dailyRoot);

            _dailyRoot = new GameObject("DailyBonus");
            _dailyRoot.transform.SetParent(parent, false);
            var overlay = UiFactory.Panel(_dailyRoot.transform, "Dim", new Color(0, 0, 0, 0.45f));

            var modal = UiFactory.Box(overlay, "Modal", Vector2.zero, new Vector2(720, 520),
                new Color(1f, 0.72f, 0.25f), true);
            UiFactory.Text(UiFactory.Box(modal, "Header", new Vector2(0, 180), new Vector2(640, 100), Color.clear),
                "HeaderText",
                "Play the game every day and increase your daily Clocks bonus!",
                28, new Color(1f, 0.95f, 0.35f));

            var frog = UiFactory.Box(modal, "Frog", new Vector2(0, 20), new Vector2(180, 180), Color.clear);
            var existing = frog.GetComponent<Image>();
            existing.sprite = UiFactory.FrogSprite();
            existing.color = Color.white;
            existing.preserveAspect = true;

            UiFactory.Text(UiFactory.Box(modal, "ClocksArt", new Vector2(0, -90), new Vector2(300, 40), Color.clear),
                "ClocksArtText", "× × ×  +5", 30, Color.white);

            var ok = UiFactory.Button(modal, "OK", new Vector2(0, -180), new Vector2(260, 80),
                UiFactory.ChipBrown, "OK", 40);
            ok.onClick.AddListener(() =>
            {
                GameServices.Instance.Clocks.TryClaimDaily(5);
                GameServices.Instance.Audio.PlaySuccess();
                Destroy(_dailyRoot);
                _dailyRoot = null;
                RefreshHud();
            });
        }

        void ShowSettings(Transform parent)
        {
            if (_settingsRoot != null)
            {
                Destroy(_settingsRoot);
                _settingsRoot = null;
                return;
            }

            _settingsRoot = new GameObject("Settings");
            _settingsRoot.transform.SetParent(parent, false);
            var overlay = UiFactory.Panel(_settingsRoot.transform, "Dim", new Color(0, 0, 0, 0.5f));
            var modal = UiFactory.Box(overlay, "Modal", Vector2.zero, new Vector2(560, 360),
                UiFactory.ChipBrown, true);
            UiFactory.Text(UiFactory.Box(modal, "Title", new Vector2(0, 120), new Vector2(400, 60), Color.clear),
                "TitleText", "Settings", 44, Color.white);

            var muteLabel = GameServices.Instance.Audio.Muted ? "Unmute" : "Mute";
            var mute = UiFactory.Button(modal, "Mute", new Vector2(0, 20), new Vector2(280, 80),
                new Color(0.7f, 0.45f, 0.2f), muteLabel, 34);
            mute.onClick.AddListener(() =>
            {
                GameServices.Instance.Audio.Muted = !GameServices.Instance.Audio.Muted;
                mute.GetComponentInChildren<Text>().text =
                    GameServices.Instance.Audio.Muted ? "Unmute" : "Mute";
            });

            var close = UiFactory.Button(modal, "Close", new Vector2(0, -100), new Vector2(220, 70),
                UiFactory.CloseBlue, "Close", 32);
            close.onClick.AddListener(() =>
            {
                Destroy(_settingsRoot);
                _settingsRoot = null;
            });
        }
    }
}
