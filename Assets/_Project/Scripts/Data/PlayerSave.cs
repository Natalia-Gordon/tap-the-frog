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
        public bool muted;
        public int maxStarsAvailable = 70;
    }
}
