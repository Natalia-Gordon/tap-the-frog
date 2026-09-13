using System.Collections;
using TapTheFrog.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    public class SplashScreen : MonoBehaviour
    {
        Button _playButton;
        RectTransform _playRt;
        Vector3 _playBaseScale = Vector3.one;

        void Start()
        {
            var canvas = UiFactory.CreateCanvas("SplashCanvas");
            canvas.transform.SetParent(transform, false);

            UiFactory.RadialWarmBackground(canvas.transform, "Bg");

            var icon = UiFactory.Box(canvas.transform, "Icon", new Vector2(0, 120), new Vector2(260, 260),
                Color.clear);
            var img = icon.GetComponent<Image>();
            img.sprite = UiFactory.FrogSprite();
            img.color = Color.white;
            img.preserveAspect = true;
            var frogBob = icon.gameObject.AddComponent<UiBobPulse>();
            frogBob.bobPixels = 8f;
            frogBob.bobSpeed = 2.2f;
            frogBob.pulseAmount = 0.04f;
            frogBob.wobbleDegrees = 2.5f;

            UiFactory.Text(UiFactory.Box(canvas.transform, "TitleBox", new Vector2(0, -40), new Vector2(700, 80), Color.clear),
                "Title", "Tap the Frog", 64, UiFactory.Salmon, TextAnchor.MiddleCenter, true);

            var play = UiFactory.Button(canvas.transform, "Play", new Vector2(0, -180), new Vector2(420, 100),
                UiFactory.SkyBlue, "PLAY NOW!", 40);

            _playButton = play;
            _playRt = play.GetComponent<RectTransform>();
            _playBaseScale = _playRt != null ? _playRt.localScale : Vector3.one;

            // Stay put: color + scale only (no bob / slide).
            play.transition = Selectable.Transition.ColorTint;
            var colors = play.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.75f, 0.95f, 1f, 1f);
            colors.pressedColor = new Color(0.55f, 0.82f, 1f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.55f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            play.colors = colors;

            var scaleFx = play.gameObject.AddComponent<SplashPlayScaleFx>();
            scaleFx.Bind(_playRt, _playBaseScale);

            play.onClick.AddListener(OnPlay);
            UiKeyboard.WireSubmit(play, activateWhenUnfocused: true);

            if (_playRt != null)
            {
                _playRt.localScale = Vector3.zero;
                StartCoroutine(PopInPlayButton(scaleFx));
            }

            Invoke(nameof(FocusPlay), 0.15f);
        }

        IEnumerator PopInPlayButton(SplashPlayScaleFx scaleFx)
        {
            if (scaleFx != null)
                scaleFx.enabled = false;

            const float duration = 0.42f;
            var t = 0f;
            while (t < duration && _playRt != null)
            {
                t += Time.unscaledDeltaTime;
                var u = Mathf.Clamp01(t / duration);
                var s = 1f + 1.70158f;
                var ease = 1f + s * Mathf.Pow(u - 1f, 3f) + s * Mathf.Pow(u - 1f, 2f);
                _playRt.localScale = _playBaseScale * Mathf.Max(0f, ease);
                yield return null;
            }

            if (_playRt != null)
                _playRt.localScale = _playBaseScale;
            if (scaleFx != null)
                scaleFx.enabled = true;
        }

        void FocusPlay()
        {
            UiKeyboard.FocusSelectable(_playButton);
        }

        void OnPlay()
        {
            GameServices.Instance.Audio.PlayClick();
            GameFlow.Instance.ShowHub();
        }
    }

    /// <summary>Fixed position — only scale on hover / press.</summary>
    sealed class SplashPlayScaleFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        RectTransform _rt;
        Vector3 _base = Vector3.one;
        float _current = 1f;
        float _target = 1f;

        public void Bind(RectTransform rt, Vector3 baseScale)
        {
            _rt = rt;
            _base = baseScale.sqrMagnitude > 0.0001f ? baseScale : Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData) => _target = 1.08f;
        public void OnPointerExit(PointerEventData eventData) => _target = 1f;
        public void OnPointerDown(PointerEventData eventData) => _target = 0.94f;
        public void OnPointerUp(PointerEventData eventData) => _target = _target < 1f ? 1.08f : 1f;

        void Update()
        {
            if (_rt == null || !enabled)
                return;

            _current = Mathf.Lerp(_current, _target, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            _rt.localScale = _base * _current;
            // Keep anchored position stable (no bob).
        }
    }
}
