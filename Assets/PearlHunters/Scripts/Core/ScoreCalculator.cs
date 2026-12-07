using UnityEngine;

namespace PearlHunters
{
    public struct RunResult
    {
        public float seconds;
        public int hints;
        public int cluesFound;
        public int timePenalty;
        public int score;
        public int stars;
        public bool newBest;
        public string factId;
    }

    /// <summary>Score = 1000 - time penalty - 100 per hint (spec 2.2). Stars 1..3.</summary>
    public static class ScoreCalculator
    {
        public const int BaseScore = 1000;
        public const int HintPenalty = 100;
        public const float ParSeconds = 300f;      // 5 minutes free
        public const float PenaltyPerSecond = 1f;  // then 1 point per second
        public const int MaxTimePenalty = 500;
        public const int ThreeStars = 800;
        public const int TwoStars = 500;

        public static int TimePenalty(float seconds) =>
            Mathf.Clamp(Mathf.FloorToInt((seconds - ParSeconds) * PenaltyPerSecond), 0, MaxTimePenalty);

        public static int Score(float seconds, int hints) =>
            Mathf.Max(0, BaseScore - TimePenalty(seconds) - Mathf.Max(0, hints) * HintPenalty);

        public static int Stars(int score) => score >= ThreeStars ? 3 : score >= TwoStars ? 2 : 1;

        public static RunResult Compute(float seconds, int hints, int clues)
        {
            int s = Score(seconds, hints);
            return new RunResult
            {
                seconds = seconds,
                hints = hints,
                cluesFound = clues,
                timePenalty = TimePenalty(seconds),
                score = s,
                stars = Stars(s)
            };
        }

        public static string FormatTime(float seconds)
        {
            int t = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{t / 60}:{t % 60:00}";
        }
    }
}
