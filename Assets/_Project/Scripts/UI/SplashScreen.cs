using TapTheFrog.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    public class SplashScreen : MonoBehaviour
    {
        Button _playButton;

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

            UiFactory.Text(UiFactory.Box(canvas.transform, "TitleBox", new Vector2(0, -40), new Vector2(700, 80), Color.clear),
                "Title", "Tap the Frog", 64, UiFactory.Salmon, TextAnchor.MiddleCenter, true);

            var play = UiFactory.Button(canvas.transform, "Play", new Vector2(0, -180), new Vector2(420, 100),
                UiFactory.SkyBlue, "OK, PLAY NOW!", 40);
            var label = play.GetComponentInChildren<Text>();
            if (label != null)
                label.color = Color.white;

            _playButton = play;
            play.onClick.AddListener(OnPlay);
            var kb = play.gameObject.AddComponent<KeyboardSubmitListener>();
            kb.Init(play);
            Invoke(nameof(FocusPlay), 0.1f);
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
}
