using System;
using System.Linq;
using TapTheFrog.Data;
using UnityEngine;

namespace TapTheFrog.Services
{
    public class ProgressService
    {
        public const int MaxJumpLives = 5;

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
        /// <summary>Global lives pool shared by all mini-games (save key kept as jumpLives).</summary>
        public int JumpLives => Mathf.Clamp(_save.Data.jumpLives, 0, MaxJumpLives);

        public ProgressService(SaveService save)
        {
            _save = save;
            MigrateProgressIfNeeded();
            // Older builds stored totalStars as sum(bestStars) and never grew — heal from rankXp.
            if (_save.Data.totalStars < _save.Data.rankXp)
            {
                _save.Data.totalStars = _save.Data.rankXp;
                _save.Save();
            }

            if (_save.Data.jumpLives < 0 || _save.Data.jumpLives > MaxJumpLives)
            {
                _save.Data.jumpLives = MaxJumpLives;
                _save.Save();
            }
        }

        /// <summary>XP needed to climb one rank (5★ clear ⇒ Rank 1).</summary>
        public const int XpPerRank = 5;

        public string RankTitle
        {
            get
            {
                var index = RankIndex;
                return $"Rank {index}: {RankTitles[index]}";
            }
        }

        public int RankIndex => Mathf.Clamp(_save.Data.rankXp / XpPerRank, 0, RankTitles.Length - 1);

        public float RankFill
        {
            get
            {
                var into = _save.Data.rankXp % XpPerRank;
                return into / (float)XpPerRank;
            }
        }

        /// <summary>Stars into the current rank (0 after a rank-up, fills toward the next rank).</summary>
        public int RankStarsIntoCurrent => Mathf.Clamp(_save.Data.rankXp % XpPerRank, 0, XpPerRank);

        /// <summary>Rank title as if <paramref name="bonusXp"/> were already added (mid-run preview).</summary>
        public string PreviewRankTitle(int bonusXp)
        {
            var xp = Mathf.Max(0, _save.Data.rankXp + Mathf.Max(0, bonusXp));
            var index = Mathf.Clamp(xp / XpPerRank, 0, RankTitles.Length - 1);
            return $"Rank {index}: {RankTitles[index]}";
        }

        public int PreviewRankIndex(int bonusXp)
        {
            var xp = Mathf.Max(0, _save.Data.rankXp + Mathf.Max(0, bonusXp));
            return Mathf.Clamp(xp / XpPerRank, 0, RankTitles.Length - 1);
        }

        public int GetStars(string gameId)
        {
            var entry = Find(gameId);
            return entry?.bestStars ?? 0;
        }

        /// <summary>Stars shown on the game card: last run, or best if no last run yet.</summary>
        public int GetCardStars(string gameId)
        {
            var entry = Find(gameId);
            if (entry == null)
                return 0;
            if (entry.lastStars >= 0)
                return Mathf.Clamp(entry.lastStars, 0, 5);
            return Mathf.Clamp(entry.bestStars, 0, 5);
        }

        public float GetBestScore(string gameId)
        {
            var entry = Find(gameId);
            return entry != null && entry.bestTime > 0f ? entry.bestTime : 0f;
        }

        /// <summary>
        /// Records a run. <paramref name="scoreOrTime"/> is score (higher is better).
        /// Rank XP grows from stars earned this run (and best-star improvements),
        /// so a 5★ clear advances from Rank 0 → Rank 1.
        /// </summary>
        public void ReportResult(string gameId, int stars, float scoreOrTime)
        {
            stars = Mathf.Clamp(stars, 0, 5);
            var entry = Find(gameId);
            if (entry == null)
            {
                entry = new GameProgressEntry { gameId = gameId };
                _save.Data.games.Add(entry);
            }

            var changed = false;
            if (entry.lastStars != stars)
            {
                entry.lastStars = stars;
                changed = true;
            }

            if (stars > entry.bestStars)
            {
                entry.bestStars = stars;
                changed = true;
            }

            if (scoreOrTime > 0f && (entry.bestTime < 0f || scoreOrTime > entry.bestTime))
            {
                entry.bestTime = scoreOrTime;
                changed = true;
            }

            // Rank progress + career star total (every earned star counts, not just personal best).
            if (stars > 0)
            {
                var oldRank = _save.Data.rankXp / XpPerRank;
                _save.Data.rankXp += stars;
                _save.Data.totalStars += stars;
                var newRank = _save.Data.rankXp / XpPerRank;
                // If this run ranked up, put the full haul on the new rank meter
                // (so a 2★ rank-up shows 2★ on Rank N, not a 1★ remainder).
                if (newRank > oldRank)
                    _save.Data.rankXp = newRank * XpPerRank + stars;
                changed = true;
            }

            if (!changed)
                return;

            if (stars > 0)
                UnlockAchievement("first_star");
            if (TotalStars >= 5)
                UnlockAchievement("five_stars");
            if (TotalStars >= 8)
                UnlockAchievement("eight_stars");
            _save.Save();
            OnChanged?.Invoke();
        }

        /// <summary>Set the global lives pool and persist (0–<see cref="MaxJumpLives"/>).</summary>
        public void SetJumpLives(int lives)
        {
            lives = Mathf.Clamp(lives, 0, MaxJumpLives);
            if (_save.Data.jumpLives == lives)
                return;
            _save.Data.jumpLives = lives;
            _save.Save();
            OnChanged?.Invoke();
        }

        /// <summary>Refill to full lives when starting a run that currently has none.</summary>
        public int EnsureJumpLivesForNewRun()
        {
            if (_save.Data.jumpLives <= 0)
                SetJumpLives(MaxJumpLives);
            return JumpLives;
        }

        public int UnclaimedAchievementCount()
        {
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

        void MigrateProgressIfNeeded()
        {
            if (_save.Data.progressSchemaVersion >= PlayerSave.CurrentProgressSchema)
                return;

            // Schema 2: Jump the Frog switched from short time-trial stars to 60s score stars.
            // Old records (e.g. bestTime ≈ 2s with 5★) are not valid — clear them.
            var jump = Find("jump_the_frog");
            // Old builds awarded stars from race time (~seconds). Score mode needs ≥30 for 1★.
            if (jump != null && jump.bestStars > 0 && jump.bestTime < 30f)
                _save.Data.games.Remove(jump);

            if (_save.Data.jumpLives <= 0 || _save.Data.jumpLives > MaxJumpLives)
                _save.Data.jumpLives = MaxJumpLives;

            RebuildRankXpFromStars();
            // Seed career total from rank XP (cumulative earned), not best-only.
            _save.Data.totalStars = Mathf.Max(_save.Data.totalStars, _save.Data.rankXp);
            PruneStarAchievements();
            _save.Data.progressSchemaVersion = PlayerSave.CurrentProgressSchema;
            _save.Save();
            Debug.Log("Progress migrated to schema " + PlayerSave.CurrentProgressSchema +
                      " (stars=" + TotalStars + ", rankXp=" + RankXp + ", lives=" + JumpLives + ")");
        }

        void RebuildRankXpFromStars()
        {
            _save.Data.rankXp = _save.Data.games.Sum(g => Mathf.Clamp(g.bestStars, 0, 5));
        }

        void PruneStarAchievements()
        {
            if (TotalStars < 8)
                _save.Data.achievements.Remove("eight_stars");
            if (TotalStars < 5)
                _save.Data.achievements.Remove("five_stars");
            if (TotalStars < 1)
                _save.Data.achievements.Remove("first_star");
        }

        void UnlockAchievement(string id)
        {
            if (!_save.Data.achievements.Contains(id))
                _save.Data.achievements.Add(id);
        }

        GameProgressEntry Find(string gameId)
        {
            return _save.Data.games.FirstOrDefault(g => g.gameId == gameId);
        }
    }
}
