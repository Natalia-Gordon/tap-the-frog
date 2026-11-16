using System.Collections.Generic;
using UnityEngine;

namespace TapTheFrog.MiniGames.JumpTheFrog
{
    /// <summary>
    /// Cluster Jump Conductor — pads come in islands of 1–5 touching leaves,
    /// then a double-jump gap to the next island. No endless 1-2-1-2 autopilot.
    /// </summary>
    public sealed class PadSequenceGenerator
    {
        const int MinCluster = 1;
        const int MaxCluster = 5;
        const int LookaheadBeats = 10;
        const int KeepStableBeats = 2;
        const int RhythmMemory = 24;
        const int ClusterMemory = 8;

        static int _runCounter;

        readonly int _rank;
        readonly Queue<int> _ahead = new Queue<int>(24);
        readonly List<int> _emitted = new List<int>(RhythmMemory + 4);
        readonly List<int> _recentClusters = new List<int>(ClusterMemory + 2);

        int _runSeed;
        int _successStreak;
        int _failStreak;
        float _comfortSingle;
        float _comfortDouble;
        float _vu;
        int _onesLeftInCluster; // remaining gap=1 steps inside current island
        int _lastClusterSize = -1;
        int _sameClusterStreak;

        public float Vu => _vu;
        public int Rank => _rank;
        public float LeafDensity => ComputeLeafDensity();

        public PadSequenceGenerator(int rank)
        {
            _rank = Mathf.Clamp(rank, 0, 9);
            _runCounter++;
            _runSeed = unchecked(
                System.Environment.TickCount ^
                (_rank * 9973) ^
                (_runCounter * 104729) ^
                System.Guid.NewGuid().GetHashCode());

            _vu = Mathf.Clamp01(0.16f + _rank * 0.04f);
            _comfortSingle = 0.35f;
            _comfortDouble = 0.35f;

            // Opening pad already exists as leaf #1 of the first island.
            BeginCluster(PickTeachCluster(), consumeOpeningPad: true);
            FillLookahead();
        }

        public void SetScorePressure(int score)
        {
            var tier = 0;
            if (score >= 20) tier++;
            if (score >= 45) tier++;
            if (score >= 70) tier++;
            if (score >= 100) tier++;
            if (score >= 130) tier++;
            var floor = Mathf.Clamp01(0.14f + _rank * 0.04f + tier * 0.06f);
            if (_vu < floor)
                _vu = Mathf.Lerp(_vu, floor, 0.45f);
        }

        public void ReportSuccess(int steps)
        {
            _successStreak++;
            _failStreak = 0;
            if (steps == 1)
                _comfortSingle = Mathf.Clamp01(Mathf.Lerp(_comfortSingle, 1f, 0.22f));
            else
                _comfortDouble = Mathf.Clamp01(Mathf.Lerp(_comfortDouble, 1f, 0.22f));

            var bump = 0.03f + _successStreak * 0.008f + (steps >= 2 ? 0.014f : 0f);
            bump += (steps == 1 ? _comfortSingle : _comfortDouble) * 0.025f;
            _vu = Mathf.Clamp01(_vu + bump);
            SoftRewriteLookahead();
        }

        public void ReportFail(int attemptedSteps)
        {
            _failStreak++;
            _successStreak = 0;
            if (attemptedSteps == 1)
                _comfortSingle = Mathf.Clamp01(Mathf.Lerp(_comfortSingle, 0f, 0.3f));
            else
                _comfortDouble = Mathf.Clamp01(Mathf.Lerp(_comfortDouble, 0f, 0.3f));

            _vu = Mathf.Clamp01(_vu - (0.1f + _failStreak * 0.04f));
            _ahead.Clear();
            // After a fail, start a forgiving mid-size island.
            BeginCluster(attemptedSteps == 2 ? 3 : 2, consumeOpeningPad: true);
            FillLookahead();
        }

        public int NextGap()
        {
            FillLookahead();
            var gap = _ahead.Count > 0 ? _ahead.Dequeue() : ComposeNextGap();
            RememberEmitted(gap);
            FillLookahead();
            return gap;
        }

        void SoftRewriteLookahead()
        {
            if (_ahead.Count <= KeepStableBeats)
            {
                FillLookahead();
                return;
            }

            var keep = new List<int>(KeepStableBeats);
            var i = 0;
            foreach (var g in _ahead)
            {
                if (i++ < KeepStableBeats)
                    keep.Add(g);
            }

            _ahead.Clear();
            for (var k = 0; k < keep.Count; k++)
                _ahead.Enqueue(keep[k]);

            // Resync island state — never schedule more 1s than MaxCluster allows.
            var trail = TrailingOnesInEmittedAndAhead();
            var maxOnes = MaxCluster - 1; // 5 leaves ⇒ at most 4 touching steps
            if (trail > 0 && trail < maxOnes)
            {
                // Finish this island only; do not grow past 5 leaves.
                _onesLeftInCluster = FloorRand(maxOnes - trail + 1); // 0 .. remaining
            }
            else if (trail >= maxOnes)
            {
                _onesLeftInCluster = 0; // next beat must be the water gap
            }
            else
            {
                BeginCluster(PickClusterSize(), consumeOpeningPad: true);
            }

            FillLookahead();
        }

        void FillLookahead()
        {
            while (_ahead.Count < LookaheadBeats)
                _ahead.Enqueue(ComposeNextGap());
        }

        int ComposeNextGap()
        {
            var maxOnes = MaxCluster - 1;
            var trail = TrailingOnesInEmittedAndAhead();

            // Hard cap: never more than 4 consecutive gap=1 (⇒ max 5 touching leaves).
            if (_onesLeftInCluster > 0 && trail < maxOnes)
            {
                _onesLeftInCluster--;
                return 1;
            }

            _onesLeftInCluster = 0;

            // Island complete (or capped) → double-jump water gap, then next island.
            // The gap=2 pad becomes leaf #1 of the new cluster.
            var nextSize = PickClusterSize();
            BeginCluster(nextSize, consumeOpeningPad: true, afterWaterGap: true);
            return 2;
        }

        void BeginCluster(int size, bool consumeOpeningPad, bool afterWaterGap = false)
        {
            size = Mathf.Clamp(size, MinCluster, MaxCluster);
            RememberCluster(size);
            // Opening pad (or the pad created by the previous gap=2) counts as leaf 1.
            var ones = consumeOpeningPad ? size - 1 : size;
            if (afterWaterGap)
            {
                // Water gap resets the trail; full island size is safe.
                _onesLeftInCluster = ones;
                return;
            }

            // Soft-rewrite / fail path may still have trailing 1s in the pipeline.
            var room = Mathf.Max(0, (MaxCluster - 1) - TrailingOnesInEmittedAndAhead());
            _onesLeftInCluster = Mathf.Min(ones, room);
        }

        /// <summary>How many gap=1 values trail at the end of emitted + ahead.</summary>
        int TrailingOnesInEmittedAndAhead()
        {
            var n = 0;
            if (_ahead.Count > 0)
            {
                var arr = _ahead.ToArray();
                for (var i = arr.Length - 1; i >= 0; i--)
                {
                    if (arr[i] != 1)
                        return n;
                    n++;
                }
            }

            for (var i = _emitted.Count - 1; i >= 0; i--)
            {
                if (_emitted[i] != 1)
                    break;
                n++;
            }

            return n;
        }

        int PickTeachCluster()
        {
            // Friendly openings: 2–4 touching leaves (not a lonely 1, not a max 5 wall).
            var teach = new[] { 2, 3, 3, 4, 2, 4 };
            return teach[FloorRand(teach.Length)];
        }

        int PickClusterSize()
        {
            // Weights for sizes 1..5 — lean mid early, open up extremes as VU/rank rise.
            var w = new float[MaxCluster + 1]; // index by size
            w[1] = Mathf.Lerp(0.10f, 0.22f, _vu);
            w[2] = Mathf.Lerp(0.28f, 0.18f, _vu);
            w[3] = Mathf.Lerp(0.30f, 0.22f, _vu);
            w[4] = Mathf.Lerp(0.20f, 0.22f, _vu);
            w[5] = Mathf.Lerp(0.12f, 0.16f, _vu);

            // Hunt comfort: if doubles are easy, serve longer islands (more singles inside).
            if (_comfortDouble > _comfortSingle + 0.12f)
            {
                w[1] *= 0.55f;
                w[4] += 0.12f;
                w[5] += 0.10f;
            }

            // If singles are easy / doubles hard, more lonely pads + short islands.
            if (_comfortSingle > _comfortDouble + 0.12f)
            {
                w[1] += 0.14f;
                w[2] += 0.08f;
                w[5] *= 0.6f;
            }

            // Higher rank: fewer boring mid repeats, more 1 and 5.
            if (_rank >= 3)
            {
                w[1] += 0.06f;
                w[5] += 0.06f;
                w[3] *= 0.85f;
            }

            // Never repeat the same island size three times — hard ban on last size after a streak.
            if (_sameClusterStreak >= 1)
                w[_lastClusterSize] *= 0.08f;
            if (_sameClusterStreak >= 2)
                w[_lastClusterSize] = 0f;

            // Soft-ban any size that already appears twice in the recent window.
            for (var s = MinCluster; s <= MaxCluster; s++)
            {
                var hits = 0;
                for (var i = 0; i < _recentClusters.Count; i++)
                {
                    if (_recentClusters[i] == s)
                        hits++;
                }

                if (hits >= 2)
                    w[s] *= 0.25f;
                if (hits >= 3)
                    w[s] = 0f;
            }

            // Avoid exact A-B-A-B oscillation of cluster sizes.
            if (_recentClusters.Count >= 3)
            {
                var a = _recentClusters[_recentClusters.Count - 3];
                var b = _recentClusters[_recentClusters.Count - 2];
                var c = _recentClusters[_recentClusters.Count - 1];
                if (a == c && a != b)
                    w[b] *= 0.15f; // would recreate a,b,a,b
            }

            var size = WeightedPickSize(w);
            if (size == _lastClusterSize && _sameClusterStreak >= 1)
            {
                // Force a different size if weights still landed on a repeat.
                for (var attempt = 0; attempt < 6; attempt++)
                {
                    var alt = MinCluster + FloorRand(MaxCluster - MinCluster + 1);
                    if (alt != _lastClusterSize)
                    {
                        size = alt;
                        break;
                    }
                }
            }

            return size;
        }

        void RememberCluster(int size)
        {
            if (size == _lastClusterSize)
                _sameClusterStreak++;
            else
            {
                _lastClusterSize = size;
                _sameClusterStreak = 0;
            }

            _recentClusters.Add(size);
            if (_recentClusters.Count > ClusterMemory)
                _recentClusters.RemoveAt(0);
        }

        int WeightedPickSize(float[] weightsBySize)
        {
            var sum = 0f;
            for (var s = MinCluster; s <= MaxCluster; s++)
                sum += Mathf.Max(0f, weightsBySize[s]);
            if (sum <= 0.0001f)
                return 2 + FloorRand(2); // 2 or 3 fallback

            var r = Rand() * sum;
            var acc = 0f;
            for (var s = MinCluster; s <= MaxCluster; s++)
            {
                acc += Mathf.Max(0f, weightsBySize[s]);
                if (r <= acc)
                    return s;
            }

            return 3;
        }

        float ComputeLeafDensity()
        {
            if (_emitted.Count == 0 && _ahead.Count == 0)
                return 0.6f;
            var take = 0;
            var sum = 0;
            foreach (var g in _ahead)
            {
                sum += g;
                take++;
                if (take >= 8)
                    break;
            }

            for (var i = _emitted.Count - 1; i >= 0 && take < 8; i--)
            {
                sum += _emitted[i];
                take++;
            }

            return take <= 0 || sum <= 0 ? 0.6f : take / (float)sum;
        }

        void RememberEmitted(int gap)
        {
            _emitted.Add(gap);
            if (_emitted.Count > RhythmMemory)
                _emitted.RemoveAt(0);
        }

        int FloorRand(int exclusiveMax)
        {
            if (exclusiveMax <= 1)
                return 0;
            return Mathf.FloorToInt(Rand() * exclusiveMax);
        }

        float Rand()
        {
            _runSeed = unchecked(_runSeed * 1103515245 + 12345);
            var salted = ((_runSeed >> 16) & 0x7fff) / 32768f;
            return (Random.value * 0.5f) + (salted * 0.5f);
        }
    }
}
