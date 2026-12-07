using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Pure placement rules for the hidden clues (spec section 3): at least 1 m from the player, the portal
    /// and each other, inside the scanned play area. Candidates start between knee and head height and,
    /// when a settle function is given, rest on the surface below (floor, cushion, table, shelf), with
    /// tucked-away spots preferred so the clues are partly hidden rather than floating in plain view.
    /// </summary>
    public static class CluePlacement
    {
        public struct Rules
        {
            public float minHeight, maxHeight;   // above floor
            public float minRadius, maxRadius;   // from play-area centre
            public float minSeparation;          // clue to clue, clue to player
            public float portalClearance;

            public static Rules Standing => new Rules
            {
                minHeight = 0.4f, maxHeight = 1.5f, minRadius = 1.1f, maxRadius = 2f,
                minSeparation = 1f, portalClearance = 1f
            };

            /// <summary>Seated / reduced-mobility mode: closer and at comfortable reach.</summary>
            public static Rules Seated => new Rules
            {
                minHeight = 0.7f, maxHeight = 1.2f, minRadius = 1f, maxRadius = 1.4f,
                minSeparation = 1f, portalClearance = 0.8f
            };
        }

        /// <summary>How much a concealed spot is worth against the spacing rules (which still come first).</summary>
        public const float ConcealmentWeight = 0.9f;

        /// <param name="settle">Optional: drops a candidate onto the surface below it (floor, cushion, table, shelf).</param>
        /// <param name="concealment">Optional: 0..1, how tucked away a resting spot is (cover around it, overhead,
        /// out of the player's starting line of sight). Higher is preferred, so clues end up partly hidden.</param>
        public static List<Vector3> Place(int count, Vector3 center, float floorY, Vector3 player, Vector3 portal,
            float playRadius, Rules r, int seed, System.Func<Vector3, bool> blocked = null,
            System.Func<Vector3, Vector3> settle = null, System.Func<Vector3, float> concealment = null)
        {
            var rng = new System.Random(seed);
            var result = new List<Vector3>();
            float maxR = Mathf.Max(r.minRadius + 0.2f, Mathf.Min(r.maxRadius, playRadius));
            float startAngle = (float)rng.NextDouble() * 360f;

            for (int i = 0; i < count; i++)
            {
                Vector3 best = Vector3.zero;
                float bestScore = float.MinValue;
                for (int attempt = 0; attempt < 150; attempt++)
                {
                    // Spread clues around the player roughly evenly, then jitter; widen the search if that keeps failing.
                    float spread = attempt < 50 ? 70f : 360f;
                    float ang = startAngle + i * (360f / count) + ((float)rng.NextDouble() - 0.5f) * spread;
                    float rad = Mathf.Lerp(attempt < 100 ? r.minRadius : r.minRadius * 0.8f, maxR, (float)rng.NextDouble());
                    float h = Mathf.Lerp(r.minHeight, r.maxHeight, (float)rng.NextDouble());
                    var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                    var p = new Vector3(center.x, floorY + h, center.z) + dir * rad;
                    if (settle != null) p = settle(p);

                    float score = Score(p, result, player, portal, r);
                    // Inside a wall or a piece of furniture is the worst possible spot.
                    if (blocked != null && blocked(p)) score -= 100f;
                    if (concealment != null && score > -1f) score += ConcealmentWeight * Mathf.Clamp01(concealment(p));
                    if (score > bestScore) { bestScore = score; best = p; }
                    // Without a concealment measure any valid spot will do; with one, keep looking for a nook.
                    if (concealment == null ? score >= 0f : score >= ConcealmentWeight * 0.75f) break;
                }
                result.Add(best);
            }
            return result;
        }

        /// <summary>
        /// Picks <paramref name="count"/> authored hiding spots at random that keep the spacing rules
        /// (apart from each other, the portal and the player's start). Returns indices into
        /// <paramref name="spots"/>, or null if the spots cannot satisfy the rules (use procedural placement).
        /// </summary>
        public static List<int> PickSpots(IList<Vector3> spots, int count, Vector3 player, Vector3 portal, Rules r, int seed)
        {
            if (spots == null || spots.Count < count) return null;
            var rng = new System.Random(seed);
            for (int attempt = 0; attempt < 60; attempt++)
            {
                var order = new List<int>();
                for (int i = 0; i < spots.Count; i++) order.Insert(rng.Next(order.Count + 1), i);
                var chosen = new List<int>();
                var placed = new List<Vector3>();
                foreach (int i in order)
                {
                    if (Score(spots[i], placed, player, portal, r) < 0f) continue;
                    chosen.Add(i);
                    placed.Add(spots[i]);
                    if (chosen.Count == count) return chosen;
                }
            }
            return null;
        }

        /// <summary>Non-negative when every rule is met; negative by how badly it is violated.</summary>
        public static float Score(Vector3 p, List<Vector3> placed, Vector3 player, Vector3 portal, Rules r)
        {
            float s = 0f;
            float dp = Flat(p - player);
            if (dp < r.minSeparation) s -= (r.minSeparation - dp) * 10f;
            float dportal = Flat(p - portal);
            if (dportal < r.portalClearance) s -= (r.portalClearance - dportal) * 10f;
            foreach (var q in placed)
            {
                float d = (p - q).magnitude;
                if (d < r.minSeparation) s -= (r.minSeparation - d) * 10f;
            }
            return s;
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
    }
}
