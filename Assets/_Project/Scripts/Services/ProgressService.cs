using System;
using System.Linq;
using TapTheFrog.Data;
using UnityEngine;

namespace TapTheFrog.Services
{
    public class ProgressService
    {
        static readonly string[] RankTitles =
        {
            "Tadpole", "Scout", "Cadet", "Sergeant", "Lieutenant",
            "Captain", "Major", "Colonel", "Field Marshal", "Frog King"
        };

        readonly SaveService _save;
        public event Action OnChanged;

        public int TotalStars => _save.Data.totalStars;
        public int MaxStars => _save.Data.maxStarsAvailable;
        public int RankXp => _save.Data.rankXp;

        public ProgressService(SaveService save)
        {
            _save = save;
            RecalculateTotalStars();
        }

        public string RankTitle
        {
            get
            {
                var index = Mathf.Clamp(_save.Data.rankXp / 10, 0, RankTitles.Length - 1);
                return $"Rank {index}: {RankTitles[index]}";
            }
        }

        public float RankFill
        {
            get
            {
                var into = _save.Data.rankXp % 10;
                return into / 10f;
            }
        }

        public int GetStars(string gameId)
        {
            var entry = Find(gameId);
            return entry?.bestStars ?? 0;
        }

        public void ReportResult(string gameId, int stars, float time)
        {
            stars = Mathf.Clamp(stars, 0, 5);
            var entry = Find(gameId);
            if (entry == null)
            {
                entry = new GameProgressEntry { gameId = gameId };
                _save.Data.games.Add(entry);
            }

            var improved = false;
            if (stars > entry.bestStars)
            {
                entry.bestStars = stars;
                improved = true;
            }

            if (time > 0 && (entry.bestTime < 0 || time < entry.bestTime))
            {
                entry.bestTime = time;
                improved = true;
            }

            if (improved)
            {
                RecalculateTotalStars();
                _save.Data.rankXp += stars;
                UnlockAchievement("first_star");
                if (TotalStars >= 5)
                    UnlockAchievement("five_stars");
                if (TotalStars >= 8)
                    UnlockAchievement("eight_stars");
                _save.Save();
                OnChanged?.Invoke();
            }
        }

        public int UnclaimedAchievementCount()
        {
            // Badge shows pending / unlocked count for hub trophy button.
            return _save.Data.achievements.Count;
        }

        public System.Collections.Generic.List<string> ListAchievements()
        {
            var titles = new System.Collections.Generic.Dictionary<string, string>
            {
                { "first_star", "First Star" },
                { "five_stars", "Five Stars Club" },
                { "eight_stars", "Star Collector" }
            };
            var list = new System.Collections.Generic.List<string>();
            foreach (var id in _save.Data.achievements)
                list.Add(titles.TryGetValue(id, out var title) ? title : id);
            return list;
        }

        void UnlockAchievement(string id)
        {
            if (!_save.Data.achievements.Contains(id))
                _save.Data.achievements.Add(id);
        }

        void RecalculateTotalStars()
        {
            _save.Data.totalStars = _save.Data.games.Sum(g => g.bestStars);
        }

        GameProgressEntry Find(string gameId)
        {
            return _save.Data.games.FirstOrDefault(g => g.gameId == gameId);
        }
    }
}
