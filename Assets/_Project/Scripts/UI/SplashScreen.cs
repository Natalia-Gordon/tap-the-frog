using TapTheFrog.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    public class SplashScreen : MonoBehaviour
    {
        void Start()
        {
            var canvas = UiFactory.CreateCanvas("SplashCanvas");
            canvas.transform.SetParent(transform, false);

            UiFactory.Panel(canvas.transform, "Bg", new Color(0.2f, 0.65f, 0.7f));

            var icon = UiFactory.Box(canvas.transform, "Icon", new Vector2(0, 120), new Vector2(260, 260),
                Color.clear);
            var img = icon.GetComponent<Image>();
            img.sprite = UiFactory.FrogSprite();
            img.color = Color.white;
            img.preserveAspect = true;

            UiFactory.Text(UiFactory.Box(canvas.transform, "TitleBox", new Vector2(0, -40), new Vector2(700, 80), Color.clear),
                "Title", "Tap the Frog", 64, Color.white);

            var play = UiFactory.Button(canvas.transform, "Play", new Vector2(0, -180), new Vector2(420, 100),
                new Color(0.35f, 0.85f, 0.3f), "OK, PLAY NOW!", 40);
            var label = play.GetComponentInChildren<Text>();
            if (label != null)
                label.color = Color.black;

            play.onClick.AddListener(() =>
            {
                GameServices.Instance.Audio.PlayClick();
                GameFlow.Instance.ShowHub();
            });
        }
    }
}
