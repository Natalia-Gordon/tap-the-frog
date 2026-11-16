using System;
using System.Collections.Generic;

namespace TapTheFrog.Data
{
    [Serializable]
    public class GameProgressEntry
    {
        public string gameId;
        public int bestStars;
        public float bestTime = -1f;
    }

    [Serializable]
    public class PlayerSave
    {
        public int clocks = 15;
        public string lastDailyClaimDate = "";
        public int totalStars;
        public int rankXp;
        public List<GameProgressEntry> games = new List<GameProgressEntry>();
        public List<string> achievements = new List<string>();
        /// <summary>1+ means musicVolume/splashVolume were written intentionally.</summary>
        public int audioPrefsVersion;
        public float musicVolume = 0.45f;
        public float splashVolume = 0.85f;
        public int maxStarsAvailable = 70;
    }
}
