using System;
using System.Collections.Generic;

namespace TapTheFrog.Data
{
    [Serializable]
    public class GameProgressEntry
    {
        public string gameId;
        public int bestStars;
        /// <summary>Stars from the most recent finished run (−1 = never recorded).</summary>
        public int lastStars = -1;
        /// <summary>Best score for score-based games (higher is better). Legacy name kept for JSON compat.</summary>
        public float bestTime = -1f;
    }

    [Serializable]
    public class PlayerSave
    {
        public const int CurrentProgressSchema = 2;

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
        /// <summary>Bumps when progress rules change (clears incompatible records).</summary>
        public int progressSchemaVersion;
        /// <summary>Remaining Jump the Frog lives (0–5). Refills when starting a run at 0.</summary>
        public int jumpLives = 5;
    }
}
