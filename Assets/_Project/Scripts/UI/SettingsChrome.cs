using TapTheFrog.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    /// <summary>Shared settings gear + music mute icon used on hub, carousel, and in-game HUD.</summary>
    public static class SettingsChrome
    {
        const float DefaultButtonSize = 118f;
        const float CompactButtonSize = 72f;
        const float Gap = 14f;
        public const string PrivacyPolicyUrl = "https://natalia-gordon.github.io/tap-the-frog/privacy.html";

        /// <summary>
        /// Bottom-right cluster: mute (left) then settings (right).
        /// </summary>
        public static void PlaceBottomRight(Transform parent,
            float buttonSize = DefaultButtonSize, float marginX = 36f, float marginY = 36f,
            Color? settingsFace = null, Color? muteFace = null)
        {
            var host = EnsureHost(parent);
            var size = new Vector2(buttonSize, buttonSize);
            var settingsPos = new Vector2(-marginX, marginY);
            var mutePos = new Vector2(-(marginX + buttonSize + Gap), marginY);

            var mute = UiFactory.GlossyIconButton(parent, "MusicMute", new Vector2(1, 0), mutePos, size,
                CurrentMuteIcon(), Color.white, muteFace ?? UiFactory.KidsButton);
            WireMuteButton(mute);

            var settings = UiFactory.GlossyIconButton(parent, "Settings", new Vector2(1, 0), settingsPos, size,
                UiFactory.GearIconSprite, Color.white, settingsFace ?? UiFactory.KidsButtonAlt);
            settings.onClick.AddListener(() =>
            {
                GameServices.Instance.Audio.PlayClick();
                host.Toggle();
            });
            UiKeyboard.WireSubmit(settings);
        }

        /// <summary>
        /// Compact mute control (e.g. jump HUD). Optionally place settings beside it.
        /// </summary>
        public static void PlaceCompactCluster(Transform parent, Vector2 anchor,
            Vector2 settingsAnchoredPos, float buttonSize = CompactButtonSize,
            Color? settingsFace = null, Color? muteFace = null,
            Color? muteHover = null, Color? settingsHover = null)
        {
            var host = EnsureHost(parent);
            var size = new Vector2(buttonSize, buttonSize);
            var mutePos = settingsAnchoredPos + new Vector2(-(buttonSize + Gap), 0f);

            var mute = UiFactory.GlossyIconButton(parent, "MusicMute", anchor, mutePos, size,
                CurrentMuteIcon(), Color.white, muteFace ?? UiFactory.KidsButton, muteHover);
            WireMuteButton(mute);

            var settings = UiFactory.GlossyIconButton(parent, "Settings", anchor, settingsAnchoredPos, size,
                UiFactory.GearIconSprite, Color.white, settingsFace ?? UiFactory.KidsButtonAlt, settingsHover);
            settings.onClick.AddListener(() =>
            {
                GameServices.Instance.Audio.PlayClick();
                host.Toggle();
            });
            UiKeyboard.WireSubmit(settings);
        }

        public static Button PlaceCompactMuteOnly(Transform parent, Vector2 anchor, Vector2 anchoredPos,
            float buttonSize = CompactButtonSize, Color? face = null)
        {
            var mute = UiFactory.GlossyIconButton(parent, "MusicMute", anchor, anchoredPos,
                new Vector2(buttonSize, buttonSize), CurrentMuteIcon(), Color.white,
                face ?? UiFactory.KidsButton);
            WireMuteButton(mute);
            return mute;
        }

        static SettingsOverlayHost EnsureHost(Transform parent)
        {
            var host = parent.GetComponent<SettingsOverlayHost>();
            if (host == null)
                host = parent.gameObject.AddComponent<SettingsOverlayHost>();
            host.Bind(parent);
            return host;
        }

        internal static void ShowOrHide(Transform parent, ref GameObject settingsRoot)
        {
            if (settingsRoot != null)
            {
                Object.Destroy(settingsRoot);
                settingsRoot = null;
                return;
            }

            settingsRoot = new GameObject("Settings");
            settingsRoot.transform.SetParent(parent, false);
            var overlay = UiFactory.Panel(settingsRoot.transform, "Dim", new Color(0, 0, 0, 0.5f));
            var modal = UiFactory.Box(overlay, "Modal", Vector2.zero, new Vector2(620, 600),
                UiFactory.ChipBrown, true);
            UiFactory.Text(UiFactory.Box(modal, "Title", new Vector2(0, 240), new Vector2(500, 56), Color.clear),
                "TitleText", "Settings", 44, Color.white);

            var audio = GameServices.Instance.Audio;

            BuildVolumeSlider(modal, "MusicVolume", "Music", new Vector2(0, 148), audio.MusicVolume,
                v => audio.MusicVolume = v);
            BuildVolumeSlider(modal, "SplashVolume", "Splash", new Vector2(0, 58), audio.SplashVolume,
                v => audio.SplashVolume = v);

            var muteLabel = audio.MusicMuted ? "Unmute Music" : "Mute Music";
            var mute = UiFactory.Button(modal, "MuteMusic", new Vector2(0, -40), new Vector2(300, 66),
                UiFactory.SkyBlue, muteLabel, 28);
            var root = settingsRoot;
            mute.onClick.AddListener(() =>
            {
                audio.PlayClick();
                audio.ToggleMusicMute();
                mute.GetComponentInChildren<Text>().text =
                    audio.MusicMuted ? "Unmute Music" : "Mute Music";
            });

            var privacy = UiFactory.Button(modal, "PrivacyPolicy", new Vector2(0, -124), new Vector2(300, 62),
                UiFactory.ChipBrownDark, "Privacy Policy", 26);
            privacy.onClick.AddListener(() =>
            {
                audio.PlayClick();
                Application.OpenURL(PrivacyPolicyUrl);
            });

            var close = UiFactory.Button(modal, "Close", new Vector2(0, -216), new Vector2(220, 68),
                UiFactory.CloseBlue, "Close", 32);
            close.onClick.AddListener(() =>
            {
                Object.Destroy(root);
                var host = parent.GetComponent<SettingsOverlayHost>();
                if (host != null)
                    host.NotifyClosed();
            });
            UiKeyboard.WireSubmit(mute);
            UiKeyboard.WireSubmit(privacy);
            UiKeyboard.WireSubmit(close, activateWhenUnfocused: true);
            UiKeyboard.FocusSelectable(close);
        }

        static void BuildVolumeSlider(Transform modal, string name, string label, Vector2 pos,
            float value, System.Action<float> onChanged)
        {
            var row = UiFactory.Box(modal, name, pos, new Vector2(520, 72), Color.clear);
            UiFactory.Text(UiFactory.Box(row, "Label", new Vector2(-160, 18), new Vector2(180, 36), Color.clear),
                "LabelText", label, 28, Color.white, TextAnchor.MiddleLeft);

            var valueText = UiFactory.Text(
                UiFactory.Box(row, "Value", new Vector2(200, 18), new Vector2(80, 36), Color.clear),
                "ValueText", Percent(value), 26, UiFactory.Cream, TextAnchor.MiddleRight);

            var slider = CreateSlider(row, "Slider", new Vector2(0, -16), new Vector2(460, 28), value);
            slider.onValueChanged.AddListener(v =>
            {
                onChanged?.Invoke(v);
                if (valueText != null)
                    UiFactory.SetText(valueText, Percent(v));
            });
        }

        static string Percent(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%";

        static Slider CreateSlider(Transform parent, string name, Vector2 anchoredPos, Vector2 size, float value)
        {
            var root = UiFactory.Box(parent, name, anchoredPos, size, Color.clear);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;

            var bg = UiFactory.Box(root, "Background", Vector2.zero, size, UiFactory.ChipBrownDark, true);
            StretchFull(bg);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root, false);
            var fillAreaRt = fillArea.GetComponent<RectTransform>();
            StretchFull(fillAreaRt, 8f, 6f);

            var fill = UiFactory.Box(fillAreaRt, "Fill", Vector2.zero, Vector2.zero, UiFactory.SkyBlue, true);
            StretchFull(fill);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(root, false);
            var handleAreaRt = handleArea.GetComponent<RectTransform>();
            StretchFull(handleAreaRt, 0f, 0f);

            var handle = UiFactory.Box(handleAreaRt, "Handle", Vector2.zero, new Vector2(28, 36),
                UiFactory.Cream, true);
            var handleRt = handle;
            handleRt.sizeDelta = new Vector2(28, 36);

            slider.fillRect = fill;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.handleRect = handleRt;
            slider.value = Mathf.Clamp01(value);
            return slider;
        }

        static void StretchFull(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        static void WireMuteButton(Button mute)
        {
            var iconImg = FindIconImage(mute);
            void RefreshIcon()
            {
                if (iconImg != null)
                    iconImg.sprite = CurrentMuteIcon();
            }

            mute.onClick.AddListener(() =>
            {
                var audio = GameServices.Instance.Audio;
                audio.PlayClick();
                audio.ToggleMusicMute();
                RefreshIcon();
            });

            var audioSvc = GameServices.Instance.Audio;
            audioSvc.OnMusicMuteChanged += RefreshIcon;

            var hook = mute.gameObject.AddComponent<MuteIconLifetime>();
            hook.Bind(() => audioSvc.OnMusicMuteChanged -= RefreshIcon);
            UiKeyboard.WireSubmit(mute);
        }

        static Image FindIconImage(Button mute)
        {
            var icon = mute.transform.Find("Icon");
            return icon != null ? icon.GetComponent<Image>() : null;
        }

        static Sprite CurrentMuteIcon()
        {
            return GameServices.Instance.Audio.MusicMuted
                ? UiFactory.SpeakerMutedIconSprite
                : UiFactory.SpeakerIconSprite;
        }
    }

    /// <summary>Owns the settings modal so screens don't need local settings state.</summary>
    public sealed class SettingsOverlayHost : MonoBehaviour
    {
        Transform _parent;
        GameObject _settingsRoot;

        public bool IsOpen => _settingsRoot != null;
        public System.Action OnOpened;
        public System.Action OnClosed;

        public void Bind(Transform parent) => _parent = parent;

        public void Toggle()
        {
            if (_parent == null)
                _parent = transform;
            var wasOpen = _settingsRoot != null;
            SettingsChrome.ShowOrHide(_parent, ref _settingsRoot);
            if (!wasOpen && _settingsRoot != null)
                OnOpened?.Invoke();
            else if (wasOpen && _settingsRoot == null)
                OnClosed?.Invoke();
        }

        public void NotifyClosed()
        {
            _settingsRoot = null;
            OnClosed?.Invoke();
        }

        void OnDestroy()
        {
            if (_settingsRoot != null)
                Destroy(_settingsRoot);
        }
    }

    /// <summary>Unsubscribes mute-icon listeners when the button is destroyed.</summary>
    sealed class MuteIconLifetime : MonoBehaviour
    {
        System.Action _onDestroy;

        public void Bind(System.Action onDestroy) => _onDestroy = onDestroy;

        void OnDestroy() => _onDestroy?.Invoke();
    }
}
