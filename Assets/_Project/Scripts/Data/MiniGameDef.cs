using UnityEngine;

namespace TapTheFrog.Data
{
    [CreateAssetMenu(fileName = "MiniGameDef", menuName = "Tap the Frog/Mini Game Def")]
    public class MiniGameDef : ScriptableObject
    {
        public string id;
        public string title;
        public Sprite preview;
        public string sceneName;
        public bool isAvailable = true;
        public Color accentColor = new Color(0.45f, 0.85f, 0.25f);
        public float[] starTimeThresholds = { 8f, 10f, 12f, 15f, 20f };

        public int StarsForTime(float seconds)
        {
            if (starTimeThresholds == null || starTimeThresholds.Length == 0)
                return 1;

            for (var i = 0; i < starTimeThresholds.Length; i++)
            {
                if (seconds <= starTimeThresholds[i])
                    return starTimeThresholds.Length - i;
            }

            return 1;
        }
    }
}
