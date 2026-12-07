using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Detailed procedural hero models: the sunken sambuk (hull parts, ribs, rails, keel, stem and
    /// stern posts, deck beams, barnacles, torn sail), the pearl chest trim and treasure, and the
    /// guide spirit (kandura, bisht cloak, arms, beard, ghutra and agal).
    /// </summary>
    public static class ProcModels
    {
        // ================================================================== shared helpers

        /// <summary>Sweeps a circle along a polyline (parallel-transport frames, no twisting).</summary>
        public static void TubeAlong(ProcMesh.Builder b, IList<Vector3> pts, float r0, float r1, int seg = 8, bool caps = true)
        {
            if (pts.Count < 2) return;
            int start = b.v.Count;
            Vector3 prevT = (pts[1] - pts[0]).normalized;
            Vector3 normal = Vector3.Cross(prevT, Mathf.Abs(prevT.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            float len = 0f;
            for (int j = 0; j < pts.Count; j++)
            {
                Vector3 t = j == pts.Count - 1 ? (pts[j] - pts[j - 1]).normalized
                          : j == 0 ? (pts[1] - pts[0]).normalized
                          : (pts[j + 1] - pts[j - 1]).normalized;
                if (j > 0)
                {
                    var q = Quaternion.FromToRotation(prevT, t);
                    normal = (q * normal).normalized;
                    len += (pts[j] - pts[j - 1]).magnitude;
                }
                prevT = t;
                var binormal = Vector3.Cross(t, normal);
                float r = Mathf.Lerp(r0, r1, j / (float)(pts.Count - 1));
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    b.Add(pts[j] + (normal * Mathf.Cos(a) + binormal * Mathf.Sin(a)) * r, new Vector2(i / (float)seg, len * 2f));
                }
            }
            for (int j = 0; j < pts.Count - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = start + j * (seg + 1) + i;
                b.Quad(a, a + seg + 1, a + seg + 2, a + 1);
            }
            if (!caps) return;
            int c0 = b.Add(pts[0], new Vector2(0.5f, 0.5f));
            int c1 = b.Add(pts[pts.Count - 1], new Vector2(0.5f, 0.5f));
            int last = start + (pts.Count - 1) * (seg + 1);
            for (int i = 0; i < seg; i++)
            {
                b.Tri(c0, start + i + 1, start + i);
                b.Tri(c1, last + i, last + i + 1);
            }
        }

        /// <summary>Catmull-Rom subdivision of a polyline so swept tubes bend smoothly.</summary>
        public static List<Vector3> Smooth(IList<Vector3> pts, int steps)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                var p0 = pts[Mathf.Max(0, i - 1)]; var p1 = pts[i]; var p2 = pts[i + 1]; var p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(pts[pts.Count - 1]);
            return o;
        }

        static void BoxAt(ProcMesh.Builder b, Vector3 size, Vector3 pos, Quaternion rot) =>
            b.Append(ProcMesh.Box(size), Matrix4x4.TRS(pos, rot, Vector3.one));

        // ================================================================== dhow wreck

        public const float HullLength = 9f, HullBeam = 2.8f, HullDepth = 1.5f;
        public const float BreakFrom = 0.35f, BreakTo = 0.6f;

        /// <summary>Point on the hull surface. t: 0 stern .. 1 bow. a: 0 port gunwale .. 0.5 keel .. 1 starboard gunwale.
        /// Matches <see cref="ProcMesh.DhowHull"/> exactly so fittings sit on the planking.</summary>
        public static Vector3 HullPoint(float t, float a, float inset = 0f)
        {
            float L = HullLength, B = HullBeam, D = HullDepth;
            float halfBeam = B * 0.5f * Mathf.Pow(Mathf.Max(0.04f, Mathf.Sin(Mathf.Lerp(0.25f, 0.97f, t) * Mathf.PI)), 0.7f);
            float sheer = D + Mathf.Pow(t, 3f) * D * 0.9f + (1 - t) * D * 0.25f;
            float keel = -Mathf.Lerp(0.2f, 0f, Mathf.Pow(t, 4f)) * D;
            float z = (t - 0.5f) * L + Mathf.Pow(t, 4f) * L * 0.12f;
            float ang = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, a);
            float x = Mathf.Sin(ang) * Mathf.Max(0f, halfBeam - inset);
            float yN = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang)), 0.6f);
            float y = Mathf.Lerp(sheer, keel, yN) + inset * yN;
            return new Vector3(x, y, z);
        }

        static bool InHole(float t, float a) => t > BreakFrom && t < BreakTo && a > 0.07f && a < 0.43f;

        /// <summary>Frames: curved ribs inside the hull. Ribs in the breach stick out where planks are missing, some snapped short.</summary>
        public static Mesh Ribs(int seed)
        {
            var rng = new System.Random(seed);
            var b = new ProcMesh.Builder();
            for (float t = 0.08f; t < 0.93f; t += 0.065f)
            {
                bool breach = t > BreakFrom - 0.02f && t < BreakTo + 0.02f;
                float aStart = breach && rng.NextDouble() < 0.6 ? Mathf.Lerp(0.08f, 0.3f, (float)rng.NextDouble()) : 0.02f;
                float aEnd = 0.98f;
                var pts = new List<Vector3>();
                for (int i = 0; i <= 16; i++)
                {
                    float a = Mathf.Lerp(aStart, aEnd, i / 16f);
                    pts.Add(HullPoint(t, a, 0.06f));
                }
                TubeAlong(b, pts, 0.045f, 0.045f, 6);
            }
            return b.Build("DhowRibs");
        }

        /// <summary>Gunwale rails, keel, raked stem post with its tall head, and the stern post.</summary>
        public static Mesh Timbers()
        {
            var b = new ProcMesh.Builder();
            // Gunwales (port rail broken across the breach)
            foreach (float a in new[] { 0f, 1f })
            {
                var seg = new List<Vector3>();
                for (int i = 0; i <= 40; i++)
                {
                    float t = i / 40f;
                    bool broken = a == 0f && t > BreakFrom + 0.03f && t < BreakTo - 0.03f;
                    if (broken)
                    {
                        if (seg.Count > 1) TubeAlong(b, seg, 0.06f, 0.05f, 6);
                        seg = new List<Vector3>();
                        continue;
                    }
                    seg.Add(HullPoint(t, a) + Vector3.up * 0.03f);
                }
                if (seg.Count > 1) TubeAlong(b, seg, 0.06f, 0.05f, 6);
            }
            // Keel
            var keel = new List<Vector3>();
            for (int i = 0; i <= 30; i++) keel.Add(HullPoint(i / 30f, 0.5f) + Vector3.down * 0.05f);
            TubeAlong(b, keel, 0.09f, 0.07f, 8);
            // Stem post: from the forefoot sweeping forward and up past the sheer (the sambuk's tall prow)
            var bow = HullPoint(1f, 0.5f);
            var stem = new List<Vector3>();
            for (int i = 0; i <= 14; i++)
            {
                float u = i / 14f;
                stem.Add(new Vector3(0, bow.y + u * 3.4f, bow.z + Mathf.Sin(u * Mathf.PI * 0.5f) * 0.9f));
            }
            TubeAlong(b, stem, 0.1f, 0.06f, 8);
            // Stern post, slightly raked aft, above a squared transom
            var stern = HullPoint(0f, 0.5f);
            var post = new List<Vector3> { stern + Vector3.down * 0.05f, stern + new Vector3(0, 1.2f, -0.12f), stern + new Vector3(0, 2.45f, -0.3f) };
            TubeAlong(b, post, 0.09f, 0.07f, 8);
            // Transom rail
            var tr = new List<Vector3>();
            for (int i = 0; i <= 10; i++) tr.Add(HullPoint(0.005f, i / 10f) + Vector3.up * 0.03f);
            TubeAlong(b, tr, 0.05f, 0.05f, 6, false);
            return b.Build("DhowTimbers");
        }

        /// <summary>Deck beams, a raised stern (poop) deck and loose deck planks; beams in the breach are snapped.</summary>
        public static Mesh Decking(int seed)
        {
            var rng = new System.Random(seed);
            var b = new ProcMesh.Builder();
            foreach (float t in new[] { 0.18f, 0.3f, 0.42f, 0.52f, 0.66f, 0.78f, 0.88f })
            {
                var p = HullPoint(t, 0f, 0.08f);
                var s = HullPoint(t, 1f, 0.08f);
                float y = Mathf.Min(p.y, s.y) - 0.12f;
                float width = Mathf.Abs(s.x - p.x);
                bool snapped = t > BreakFrom && t < BreakTo;
                float w = snapped ? width * Mathf.Lerp(0.35f, 0.6f, (float)rng.NextDouble()) : width;
                float cx = snapped ? s.x - w * 0.5f : 0f;
                var rot = Quaternion.Euler(0, 0, snapped ? (float)rng.NextDouble() * 14f - 7f : 0f);
                BoxAt(b, new Vector3(w, 0.1f, 0.14f), new Vector3(cx, y, p.z), rot);
            }
            // Poop deck at the stern
            for (int i = 0; i < 7; i++)
            {
                float t = 0.03f + i * 0.018f;
                var p = HullPoint(t, 0f, 0.1f);
                var s = HullPoint(t, 1f, 0.1f);
                BoxAt(b, new Vector3(Mathf.Abs(s.x - p.x), 0.05f, 0.15f), new Vector3(0, Mathf.Min(p.y, s.y) - 0.35f, p.z), Quaternion.identity);
            }
            // Fore deck planks, a few missing
            for (int i = 0; i < 9; i++)
            {
                if (rng.NextDouble() < 0.3) continue;
                float t = 0.72f + i * 0.022f;
                var p = HullPoint(t, 0f, 0.1f);
                var s = HullPoint(t, 1f, 0.1f);
                BoxAt(b, new Vector3(Mathf.Abs(s.x - p.x), 0.04f, 0.18f), new Vector3(0, Mathf.Min(p.y, s.y) - 0.2f, p.z),
                    Quaternion.Euler((float)rng.NextDouble() * 6f, 0, (float)rng.NextDouble() * 6f - 3f));
            }
            return b.Build("DhowDecking");
        }

        /// <summary>Barnacle and oyster crust on the lower hull: clusters of small low-poly bumps.</summary>
        public static Mesh Barnacles(int seed, int clusters = 50)
        {
            var rng = new System.Random(seed);
            var b = new ProcMesh.Builder();
            var bump = ProcMesh.Sphere(1f, 4, 2, null, new Vector3(1f, 0.55f, 1f));   // tiny on screen: keep them cheap
            for (int c = 0; c < clusters; c++)
            {
                float t = Mathf.Lerp(0.05f, 0.95f, (float)rng.NextDouble());
                float a = rng.NextDouble() < 0.7 ? Mathf.Lerp(0.5f, 0.92f, (float)rng.NextDouble()) : Mathf.Lerp(0.3f, 0.5f, (float)rng.NextDouble());
                if (InHole(t, a)) continue;
                var p = HullPoint(t, a, -0.02f);
                var center = new Vector3(0, p.y, p.z);
                var outward = (p - new Vector3(0, HullPoint(t, 0.5f).y + 0.6f, p.z)).normalized;
                int n = 3 + rng.Next(5);
                for (int i = 0; i < n; i++)
                {
                    var jitter = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 0.14f;
                    float s = Mathf.Lerp(0.018f, 0.045f, (float)rng.NextDouble());
                    var rot = Quaternion.FromToRotation(Vector3.up, outward);
                    b.Append(bump, Matrix4x4.TRS(p + jitter, rot, Vector3.one * s));
                }
            }
            return b.Build("Barnacles");
        }

        /// <summary>Torn lateen sail draped over the seabed: sagging cloth with ragged holes. XZ plane, Y up.</summary>
        public static Mesh TornSail(int seed, float w = 3.4f, float h = 2.4f)
        {
            var rng = new System.Random(seed);
            var b = new ProcMesh.Builder();
            int res = 18;
            for (int j = 0; j <= res; j++)
            for (int i = 0; i <= res; i++)
            {
                float u = i / (float)res, v = j / (float)res;
                // Triangular lateen outline: narrow at one end.
                float x = (u - 0.5f) * w * Mathf.Lerp(1f, 0.25f, v);
                float z = (v - 0.5f) * h;
                float y = Mathf.Sin(u * Mathf.PI) * 0.18f + Mathf.PerlinNoise(u * 3 + seed, v * 3) * 0.25f + Mathf.Sin(v * 9f + u * 4f) * 0.04f;
                b.Add(new Vector3(x, y, z), new Vector2(u, v));
            }
            int row = res + 1;
            for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                float hole = Mathf.PerlinNoise(i * 0.35f + seed * 3.1f, j * 0.35f);
                bool edge = (i == 0 || j == 0 || i == res - 1 || j == res - 1) && rng.NextDouble() < 0.35;
                if (hole > 0.68f || edge) continue;
                int a = j * row + i;
                b.Quad(a, a + row, a + row + 1, a + 1);
            }
            return b.Build("TornSail", true, true);
        }

        /// <summary>Raised stern deck (the sambuk's poop) with a rail on posts, broken at one corner.</summary>
        public static Mesh SternCastle(int seed)
        {
            var rng = new System.Random(seed);
            var b = new ProcMesh.Builder();
            float t0 = 0.02f, t1 = 0.2f;
            var p0 = HullPoint(t0, 0f, 0.12f); var s0 = HullPoint(t0, 1f, 0.12f);
            var p1 = HullPoint(t1, 0f, 0.12f);
            float deckY = Mathf.Max(p0.y, s0.y) + 0.05f;
            float width = Mathf.Abs(s0.x - p0.x);
            float len = Mathf.Abs(p1.z - p0.z);
            BoxAt(b, new Vector3(width, 0.06f, len), new Vector3(0, deckY, (p0.z + p1.z) * 0.5f), Quaternion.identity);
            // Rail posts and rails along both sides
            foreach (var side in new[] { -1f, 1f })
            {
                var rail = new List<Vector3>();
                for (int i = 0; i <= 6; i++)
                {
                    float t = Mathf.Lerp(t0, t1, i / 6f);
                    var hp = HullPoint(t, side < 0 ? 0f : 1f, 0.06f);
                    var post = new Vector3(hp.x, deckY + 0.03f, hp.z);
                    if (side < 0 && i >= 5 && rng.NextDouble() < 0.9) continue;   // broken corner
                    BoxAt(b, new Vector3(0.05f, 0.45f, 0.05f), post + Vector3.up * 0.22f, Quaternion.Euler((float)rng.NextDouble() * 6f, 0, side * 4f));
                    rail.Add(post + Vector3.up * 0.46f);
                }
                if (rail.Count > 1) TubeAlong(b, rail, 0.025f, 0.025f, 6);
            }
            // Stern windows box (the transom gallery), half collapsed
            var tr = HullPoint(0.01f, 0.5f);
            BoxAt(b, new Vector3(width * 0.6f, 0.35f, 0.06f), new Vector3(0, deckY - 0.25f, tr.z - 0.02f), Quaternion.Euler(-12f, 0, 4f));
            return b.Build("SternCastle");
        }

        /// <summary>Loose rigging: sagging ropes from the mast stump down to the gunwales.</summary>
        public static Mesh Rigging(Vector3 mastTop)
        {
            var b = new ProcMesh.Builder();
            foreach (var target in new[] { HullPoint(0.32f, 0f), HullPoint(0.72f, 0f), HullPoint(0.35f, 1f), HullPoint(0.78f, 1f), HullPoint(0.95f, 0.5f) })
            {
                var pts = new List<Vector3>();
                for (int i = 0; i <= 14; i++)
                {
                    float u = i / 14f;
                    pts.Add(Vector3.Lerp(mastTop, target, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 0.35f);
                }
                TubeAlong(b, pts, 0.012f, 0.012f, 5, false);
            }
            return b.Build("Rigging");
        }

        /// <summary>Splintered plank ends sticking out of the breach in the port side.</summary>
        public static Mesh Splinters(int seed)
        {
            var rng = new System.Random(seed);
            var b = new ProcMesh.Builder();
            for (int i = 0; i < 16; i++)
            {
                bool forward = i % 2 == 0;
                float t = forward ? BreakTo - 0.005f : BreakFrom + 0.005f;
                float a = Mathf.Lerp(0.09f, 0.41f, (float)rng.NextDouble());
                var p = HullPoint(t, a, -0.01f);
                float len = 0.25f + (float)rng.NextDouble() * 0.5f;
                var dir = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 30f, forward ? 180f : 0f, ((float)rng.NextDouble() - 0.5f) * 20f);
                var size = new Vector3(0.025f, 0.12f + (float)rng.NextDouble() * 0.05f, len);
                // tapering splinter: a thin box pushed half into the gap, angled outward
                BoxAt(b, size, p + dir * new Vector3(0, 0, len * 0.4f) + new Vector3(-0.03f, 0, 0), dir * Quaternion.Euler(0, -12f, 0));
            }
            return b.Build("Splinters");
        }

        // ================================================================== chest

        /// <summary>Gold/brass fittings: corner brackets, rows of studs, side handles, keyhole escutcheon.</summary>
        public static Mesh ChestTrim(float w, float h, float d)
        {
            var b = new ProcMesh.Builder();
            float hw = w / 2, hd = d / 2;
            // Corner brackets (L-shaped plates on all 4 vertical edges, top and bottom)
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            foreach (float y in new[] { 0.04f, h - 0.04f })
            {
                BoxAt(b, new Vector3(0.09f, 0.08f, 0.012f), new Vector3(sx * (hw - 0.045f), y, sz * (hd + 0.006f)), Quaternion.identity);
                BoxAt(b, new Vector3(0.012f, 0.08f, 0.09f), new Vector3(sx * (hw + 0.006f), y, sz * (hd - 0.045f)), Quaternion.identity);
            }
            // Vertical bands with studs on front and back
            var stud = ProcMesh.Sphere(0.011f, 12, 8);
            foreach (float x in new[] { -0.25f, 0.25f })
            foreach (float sz in new[] { -1f, 1f })
            {
                BoxAt(b, new Vector3(0.055f, h, 0.01f), new Vector3(x, h / 2, sz * (hd + 0.005f)), Quaternion.identity);
                for (int k = 0; k < 4; k++)
                    b.Append(stud, Matrix4x4.Translate(new Vector3(x, 0.06f + k * (h - 0.12f) / 3f, sz * (hd + 0.012f))));
            }
            // Horizontal band around the rim
            BoxAt(b, new Vector3(w + 0.02f, 0.04f, 0.012f), new Vector3(0, h - 0.02f, -(hd + 0.006f)), Quaternion.identity);
            BoxAt(b, new Vector3(w + 0.02f, 0.04f, 0.012f), new Vector3(0, h - 0.02f, hd + 0.006f), Quaternion.identity);
            // Side handles
            foreach (float sx in new[] { -1f, 1f })
            {
                b.Append(ProcMesh.Torus(0.045f, 0.008f, 32, 10), Matrix4x4.TRS(new Vector3(sx * (hw + 0.03f), h * 0.6f, 0), Quaternion.Euler(0, 0, 90), Vector3.one));
                BoxAt(b, new Vector3(0.01f, 0.06f, 0.12f), new Vector3(sx * (hw + 0.008f), h * 0.6f, 0), Quaternion.identity);
            }
            // Escutcheon (lock plate) with a raised rim
            BoxAt(b, new Vector3(0.11f, 0.13f, 0.014f), new Vector3(0, h - 0.06f, -(hd + 0.01f)), Quaternion.identity);
            b.Append(ProcMesh.Torus(0.028f, 0.006f, 32, 10), Matrix4x4.TRS(new Vector3(0, h - 0.06f, -(hd + 0.018f)), Quaternion.Euler(90, 0, 0), Vector3.one));
            return b.Build("ChestTrim");
        }

        /// <summary>Studs and edge bands that follow the barrel lid (lid space: hinge at z=0, front at z=-d).</summary>
        public static Mesh ChestLidTrim(float w, float d, float rise)
        {
            var b = new ProcMesh.Builder();
            foreach (float x in new[] { -0.25f, 0f, 0.25f })
            {
                var arc = new List<Vector3>();
                for (int i = 0; i <= 12; i++)
                {
                    float a = i / 12f * Mathf.PI;
                    arc.Add(new Vector3(x, Mathf.Sin(a) * rise + 0.006f, -d * 0.5f + Mathf.Cos(a) * d * 0.5f));
                }
                if (Mathf.Abs(x) > 0.01f) TubeAlong(b, arc, 0.014f, 0.014f, 10, false);
            }
            // Front lip and hasp
            BoxAt(b, new Vector3(w + 0.02f, 0.035f, 0.014f), new Vector3(0, 0.0175f, -d - 0.006f), Quaternion.identity);
            BoxAt(b, new Vector3(0.06f, 0.09f, 0.012f), new Vector3(0, -0.02f, -d - 0.012f), Quaternion.identity);
            return b.Build("ChestLidTrim");
        }

        /// <summary>Hoard inside the chest: a mound of coins and a scatter of small pearls.</summary>
        public static Mesh Hoard(int seed, out Mesh pearls)
        {
            var rng = new System.Random(seed);
            var coins = new ProcMesh.Builder();
            var pb = new ProcMesh.Builder();
            var coin = ProcMesh.Tube(0.018f, 0.018f, 0.004f, 10, 1);
            var pearl = ProcMesh.Sphere(0.012f, 10, 6);
            for (int i = 0; i < 90; i++)
            {
                float x = ((float)rng.NextDouble() - 0.5f) * 0.58f, z = ((float)rng.NextDouble() - 0.5f) * 0.36f;
                float mound = 0.12f * (1f - Mathf.Clamp01(new Vector2(x / 0.3f, z / 0.2f).magnitude));
                var rot = Quaternion.Euler((float)rng.NextDouble() * 40f - 20f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 40f - 20f);
                coins.Append(coin, Matrix4x4.TRS(new Vector3(x, 0.06f + mound * (float)rng.NextDouble(), z), rot, Vector3.one));
            }
            for (int i = 0; i < 26; i++)
            {
                float x = ((float)rng.NextDouble() - 0.5f) * 0.5f, z = ((float)rng.NextDouble() - 0.5f) * 0.3f;
                pb.Append(pearl, Matrix4x4.TRS(new Vector3(x, 0.1f + (float)rng.NextDouble() * 0.06f, z), Quaternion.identity, Vector3.one * Mathf.Lerp(0.7f, 1.3f, (float)rng.NextDouble())));
            }
            pearls = pb.Build("HoardPearls");
            return coins.Build("HoardCoins");
        }

        // ================================================================== guide spirit

        static Mesh LathePartial(Vector2[] profile, float fromDeg, float toDeg, int seg, string name)
        {
            var b = new ProcMesh.Builder();
            for (int j = 0; j < profile.Length; j++)
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(fromDeg, toDeg, i / (float)seg);
                var p = profile[j];
                // 0 deg = front (+Z), 180 deg = back: cloak and head-cloth ranges skip the front.
                b.Add(new Vector3(Mathf.Sin(a) * p.x, p.y, Mathf.Cos(a) * p.x), new Vector2(i / (float)seg, j / (float)(profile.Length - 1)));
            }
            for (int j = 0; j < profile.Length - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * (seg + 1) + i;
                b.Quad(a, a + 1, a + seg + 2, a + seg + 1);
            }
            return b.Build(name, true, true);
        }

        /// <summary>
        /// An elder pearl diver in a kandura with an open bisht cloak, arms resting forward, a short beard,
        /// ghutra draped to the shoulders and a double agal. About 1.78 m tall, facing +Z.
        /// </summary>
        /// <summary>Material slots of <see cref="GuideDetailed"/>, in submesh order.</summary>
        public static readonly string[] GuidePartNames = { "Kandura", "Bisht", "Zari", "Skin", "Beard", "Ghutra", "Agal", "Sandals" };

        /// <summary>
        /// The guide as separate solid parts (one submesh per <see cref="GuidePartNames"/> entry) so each
        /// gets its own opaque material. A single translucent mesh shows every inner layer through the
        /// outer one (robe through cloak, cap through drape), which reads as a smudgy, half-clear shape.
        /// Facing +Z, feet at y = 0, about 1.8 m tall.
        /// </summary>
        public static Mesh GuideDetailed()
        {
            var parts = new ProcMesh.Builder[GuidePartNames.Length];
            for (int i = 0; i < parts.Length; i++) parts[i] = new ProcMesh.Builder();
            var kan = parts[0]; var bisht = parts[1]; var zari = parts[2]; var skin = parts[3];
            var beard = parts[4]; var ghutra = parts[5]; var agal = parts[6]; var sandal = parts[7];

            // ---- kandura: long white robe, fuller chest and shoulders, slight hem flare
            var kandura = new[]
            {
                new Vector2(0.001f, 0.03f), new Vector2(0.255f, 0.03f), new Vector2(0.27f, 0.06f), new Vector2(0.255f, 0.2f),
                new Vector2(0.235f, 0.45f), new Vector2(0.215f, 0.75f), new Vector2(0.2f, 0.95f), new Vector2(0.205f, 1.1f),
                new Vector2(0.222f, 1.24f), new Vector2(0.235f, 1.34f), new Vector2(0.225f, 1.4f), new Vector2(0.17f, 1.455f),
                new Vector2(0.075f, 1.49f), new Vector2(0.056f, 1.5f), new Vector2(0.001f, 1.502f)
            };
            float KR(float y)
            {
                for (int i = 1; i < kandura.Length; i++)
                    if (y <= kandura[i].y)
                        return Mathf.Lerp(kandura[i - 1].x, kandura[i].x, Mathf.InverseLerp(kandura[i - 1].y, kandura[i].y, y));
                return 0.05f;
            }
            kan.Append(ProcMesh.Lathe(kandura, 64), Matrix4x4.identity);
            // standing collar band
            kan.Append(ProcMesh.Tube(0.058f, 0.056f, 0.035f, 28, 1), Matrix4x4.Translate(new Vector3(0, 1.49f, 0.005f)));
            // front placket seam, collar to mid-chest, following the robe surface
            var placket = new List<Vector3>();
            for (float y = 1.48f; y >= 1.12f; y -= 0.03f) placket.Add(new Vector3(0, y, KR(y) + 0.004f));
            TubeAlong(kan, placket, 0.007f, 0.007f, 6);
            // tarboosh: the Emirati collar tassel, a cord hanging from the collar with a tufted end
            var cord = new List<Vector3> { new Vector3(0.012f, 1.49f, 0.06f) };
            for (float y = 1.45f; y >= 1.17f; y -= 0.04f) cord.Add(new Vector3(0.016f, y, KR(y) + 0.012f));
            TubeAlong(kan, cord, 0.005f, 0.005f, 6);
            kan.Append(ProcMesh.Tube(0.006f, 0.016f, 0.07f, 12, 2), Matrix4x4.TRS(new Vector3(0.016f, 1.08f, KR(1.12f) + 0.014f), Quaternion.identity, Vector3.one));
            // hem seam a little above the floor
            kan.Append(ProcMesh.Torus(0.262f, 0.005f, 64, 6), Matrix4x4.Translate(new Vector3(0, 0.09f, 0)));

            // ---- arms in kandura sleeves, forearms forward, cuffs and hands
            foreach (float s in new[] { -1f, 1f })
            {
                var arm = Smooth(new List<Vector3>
                {
                    new Vector3(s * 0.215f, 1.39f, 0.0f), new Vector3(s * 0.26f, 1.24f, 0.015f), new Vector3(s * 0.255f, 1.08f, 0.05f),
                    new Vector3(s * 0.2f, 0.99f, 0.15f), new Vector3(s * 0.11f, 0.975f, 0.235f)
                }, 5);
                TubeAlong(kan, arm, 0.066f, 0.052f, 20);
                var wrist = arm[arm.Count - 1];
                var dir = (wrist - arm[arm.Count - 3]).normalized;
                TubeAlong(kan, new[] { wrist - dir * 0.03f, wrist + dir * 0.004f }, 0.056f, 0.056f, 20);   // cuff band
                // hand: palm, four curled fingers, thumb on top
                var palm = wrist + dir * 0.05f;
                var handRot = Quaternion.LookRotation(dir, Vector3.up);
                skin.Append(ProcMesh.Sphere(0.04f, 18, 12, null, new Vector3(0.95f, 0.55f, 1.15f)), Matrix4x4.TRS(palm, handRot, Vector3.one));
                for (int f = 0; f < 4; f++)
                {
                    float side = (f - 1.5f) * 0.017f;
                    var root = palm + handRot * new Vector3(side, -0.004f, 0.035f);
                    var finger = new List<Vector3> { root, root + handRot * new Vector3(0, -0.012f, 0.022f), root + handRot * new Vector3(0, -0.035f, 0.024f) };
                    TubeAlong(skin, finger, 0.0085f, 0.0075f, 8);
                }
                var thumbRoot = palm + handRot * new Vector3(-s * 0.03f, 0.012f, 0.005f);
                TubeAlong(skin, new List<Vector3> { thumbRoot, thumbRoot + handRot * new Vector3(s * 0.012f, 0.008f, 0.03f) }, 0.01f, 0.009f, 8);
            }

            // ---- bisht: open-fronted cloak over the shoulders to mid-calf, with gold zari edging
            var bishtProfile = new[]
            {
                new Vector2(0.1f, 1.49f), new Vector2(0.2f, 1.46f), new Vector2(0.255f, 1.41f), new Vector2(0.285f, 1.33f),
                new Vector2(0.29f, 1.15f), new Vector2(0.295f, 0.9f), new Vector2(0.315f, 0.6f), new Vector2(0.34f, 0.36f)
            };
            const float bishtFrom = 38f, bishtTo = 322f;
            bisht.Append(LathePartial(bishtProfile, bishtFrom, bishtTo, 72, "Bisht"), Matrix4x4.identity);
            Vector3 OnLathe(Vector2 p, float deg, float grow)
            {
                float a = deg * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * (p.x + grow), p.y, Mathf.Cos(a) * (p.x + grow));
            }
            foreach (float edge in new[] { bishtFrom, bishtTo })
            {
                var trim = new List<Vector3>();
                foreach (var p in bishtProfile) trim.Add(OnLathe(p, edge, 0.004f));
                TubeAlong(zari, Smooth(trim, 4), 0.012f, 0.012f, 8);
            }
            var hem = new List<Vector3>();
            for (float d = bishtFrom; d <= bishtTo + 0.01f; d += 6f) hem.Add(OnLathe(bishtProfile[bishtProfile.Length - 1], d, 0.002f));
            TubeAlong(zari, hem, 0.01f, 0.01f, 8);
            var neckTrim = new List<Vector3>();
            for (float d = bishtFrom; d <= bishtTo + 0.01f; d += 8f) neckTrim.Add(OnLathe(bishtProfile[1], d, 0.006f));
            TubeAlong(zari, neckTrim, 0.009f, 0.009f, 8);

            // ---- neck, head, face
            skin.Append(ProcMesh.Tube(0.048f, 0.046f, 0.09f, 20, 1), Matrix4x4.Translate(new Vector3(0, 1.5f, 0.012f)));
            skin.Append(ProcMesh.Sphere(0.1f, 44, 28, null, new Vector3(0.9f, 1.13f, 1f)), Matrix4x4.Translate(new Vector3(0, 1.665f, 0.02f)));
            skin.Append(ProcMesh.Sphere(0.019f, 16, 10, null, new Vector3(0.75f, 1.05f, 1.45f)), Matrix4x4.Translate(new Vector3(0, 1.67f, 0.118f)));   // nose
            foreach (float s in new[] { -1f, 1f })
            {
                skin.Append(ProcMesh.Sphere(0.022f, 12, 8, null, new Vector3(0.45f, 1.2f, 0.9f)), Matrix4x4.Translate(new Vector3(s * 0.09f, 1.665f, 0.015f)));   // ear
                beard.Append(ProcMesh.Sphere(0.015f, 12, 6, null, new Vector3(1.9f, 0.45f, 0.6f)), Matrix4x4.Translate(new Vector3(s * 0.035f, 1.708f, 0.107f)));  // brow
                agal.Append(ProcMesh.Sphere(0.009f, 10, 8), Matrix4x4.Translate(new Vector3(s * 0.034f, 1.69f, 0.104f)));                                       // eye
            }
            // beard and moustache
            var beardProfile = new[] { new Vector2(0.074f, 1.632f), new Vector2(0.08f, 1.6f), new Vector2(0.07f, 1.562f), new Vector2(0.043f, 1.527f), new Vector2(0.001f, 1.51f) };
            beard.Append(LathePartial(beardProfile, -72f, 72f, 32, "Beard"), Matrix4x4.Translate(new Vector3(0, 0, 0.026f)));
            TubeAlong(beard, Smooth(new List<Vector3> { new Vector3(-0.045f, 1.625f, 0.098f), new Vector3(0, 1.638f, 0.118f), new Vector3(0.045f, 1.625f, 0.098f) }, 4), 0.009f, 0.009f, 8);

            // ---- ghutra: white cloth cap, drape over the back and shoulders, two front tails
            // listed bottom-up: Lathe winds outward only when the profile climbs
            var cap = new[] { new Vector2(0.126f, 1.722f), new Vector2(0.12f, 1.765f), new Vector2(0.085f, 1.805f), new Vector2(0.001f, 1.82f) };   // stops at the forehead
            ghutra.Append(ProcMesh.Lathe(cap, 48), Matrix4x4.Translate(new Vector3(0, 0, 0.02f)));
            var drape = new[] { new Vector2(0.126f, 1.725f), new Vector2(0.133f, 1.6f), new Vector2(0.165f, 1.5f), new Vector2(0.235f, 1.42f), new Vector2(0.27f, 1.33f) };
            ghutra.Append(LathePartial(drape, 62f, 298f, 56, "Drape"), Matrix4x4.Translate(new Vector3(0, 0, 0.02f)));
            foreach (float s in new[] { -1f, 1f })
            {
                var tail = Smooth(new List<Vector3>
                {
                    new Vector3(s * 0.122f, 1.72f, 0.06f), new Vector3(s * 0.135f, 1.58f, 0.095f),
                    new Vector3(s * 0.19f, 1.42f, 0.15f), new Vector3(s * 0.2f, 1.26f, 0.16f)
                }, 4);
                Ribbon(ghutra, tail, new Vector3(1, 0, -s * 0.6f).normalized, 0.075f, 0.11f);
            }

            // ---- agal: double black cord ring plus the two tassel cords down the back
            agal.Append(ProcMesh.Torus(0.12f, 0.012f, 48, 10), Matrix4x4.Translate(new Vector3(0, 1.775f, 0.02f)));
            agal.Append(ProcMesh.Torus(0.124f, 0.012f, 48, 10), Matrix4x4.Translate(new Vector3(0, 1.75f, 0.02f)));
            foreach (float s in new[] { -1f, 1f })
                TubeAlong(agal, Smooth(new List<Vector3> { new Vector3(s * 0.02f, 1.745f, -0.105f), new Vector3(s * 0.03f, 1.6f, -0.15f), new Vector3(s * 0.035f, 1.45f, -0.2f) }, 4), 0.006f, 0.005f, 6);

            // ---- na'al sandals peeking out under the hem
            foreach (float s in new[] { -1f, 1f })
            {
                sandal.Append(ProcMesh.RoundedBox(new Vector3(0.095f, 0.022f, 0.27f), 0.01f, 4, "Sole"), Matrix4x4.Translate(new Vector3(s * 0.085f, 0.011f, 0.13f)));
                sandal.Append(ProcMesh.RoundedBox(new Vector3(0.1f, 0.018f, 0.035f), 0.008f, 3, "Strap"), Matrix4x4.Translate(new Vector3(s * 0.085f, 0.035f, 0.2f)));
                skin.Append(ProcMesh.Sphere(0.04f, 14, 8, null, new Vector3(1.05f, 0.45f, 1.6f)), Matrix4x4.Translate(new Vector3(s * 0.085f, 0.035f, 0.2f)));   // toes
            }

            var meshes = new Mesh[parts.Length];
            for (int i = 0; i < parts.Length; i++) meshes[i] = parts[i].Build(GuidePartNames[i]);
            var combine = new CombineInstance[parts.Length];
            for (int i = 0; i < parts.Length; i++) combine[i] = new CombineInstance { mesh = meshes[i], transform = Matrix4x4.identity };
            var m = new Mesh { name = "GuideDetailed", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.CombineMeshes(combine, false, true);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Flat double-sided strip along a path (cloth tails), widening from w0 to w1.</summary>
        static void Ribbon(ProcMesh.Builder b, IList<Vector3> pts, Vector3 across, float w0, float w1)
        {
            // Front and back use separate vertices so each side gets its own smooth normal.
            for (int side = 0; side < 2; side++)
            {
                int start = b.v.Count;
                for (int j = 0; j < pts.Count; j++)
                {
                    float w = Mathf.Lerp(w0, w1, j / (float)(pts.Count - 1)) * 0.5f;
                    b.Add(pts[j] - across * w, new Vector2(0, j / (float)(pts.Count - 1)));
                    b.Add(pts[j] + across * w, new Vector2(1, j / (float)(pts.Count - 1)));
                }
                for (int j = 0; j < pts.Count - 1; j++)
                {
                    int a = start + j * 2;
                    if (side == 0) b.Quad(a, a + 2, a + 3, a + 1);
                    else b.Quad(a + 1, a + 3, a + 2, a);
                }
            }
        }

        /// <summary>Old single-mesh guide, kept for reference; the scene uses <see cref="GuideDetailed"/>.</summary>
        public static Mesh Guide()
        {
            var b = new ProcMesh.Builder();
            // Kandura (full robe) with a gentle hem flare and shoulders
            var kandura = new[]
            {
                new Vector2(0.001f, 0.0f), new Vector2(0.27f, 0.0f), new Vector2(0.285f, 0.04f), new Vector2(0.25f, 0.35f),
                new Vector2(0.22f, 0.75f), new Vector2(0.2f, 1.0f), new Vector2(0.21f, 1.2f), new Vector2(0.235f, 1.36f),
                new Vector2(0.2f, 1.44f), new Vector2(0.08f, 1.5f), new Vector2(0.06f, 1.53f), new Vector2(0.001f, 1.535f)
            };
            b.Append(ProcMesh.Lathe(kandura, 56), Matrix4x4.identity);
            // Bisht: open-fronted cloak from shoulders to mid-calf
            var bisht = new[]
            {
                new Vector2(0.11f, 1.5f), new Vector2(0.255f, 1.43f), new Vector2(0.275f, 1.33f), new Vector2(0.27f, 1.0f),
                new Vector2(0.3f, 0.6f), new Vector2(0.34f, 0.3f)
            };
            b.Append(LathePartial(bisht, 35f, 325f, 60, "Bisht"), Matrix4x4.identity);
            // Arms in sleeves, forearms resting forward, hands loosely together
            foreach (float s in new[] { -1f, 1f })
            {
                var arm = new List<Vector3>
                {
                    new Vector3(s * 0.23f, 1.38f, 0.0f), new Vector3(s * 0.27f, 1.22f, 0.02f), new Vector3(s * 0.26f, 1.06f, 0.05f),
                    new Vector3(s * 0.2f, 0.98f, 0.16f), new Vector3(s * 0.09f, 0.97f, 0.24f)
                };
                TubeAlong(b, Smooth(arm, 4), 0.062f, 0.05f, 18);
                b.Append(ProcMesh.Sphere(0.042f, 20, 14, null, new Vector3(0.9f, 0.7f, 1.2f)), Matrix4x4.Translate(new Vector3(s * 0.06f, 0.97f, 0.27f)));
            }
            // Neck, head, nose, beard
            b.Append(ProcMesh.Tube(0.05f, 0.05f, 0.08f, 20, 1), Matrix4x4.Translate(new Vector3(0, 1.5f, 0.01f)));
            b.Append(ProcMesh.Sphere(0.1f, 40, 26, null, new Vector3(0.92f, 1.12f, 1f)), Matrix4x4.Translate(new Vector3(0, 1.66f, 0.02f)));
            b.Append(ProcMesh.Sphere(0.018f, 16, 10, null, new Vector3(0.7f, 1f, 1.4f)), Matrix4x4.Translate(new Vector3(0, 1.66f, 0.115f)));
            var beard = new[] { new Vector2(0.075f, 1.64f), new Vector2(0.08f, 1.6f), new Vector2(0.06f, 1.55f), new Vector2(0.02f, 1.51f), new Vector2(0.001f, 1.5f) };
            b.Append(LathePartial(beard, -75f, 75f, 28, "Beard"), Matrix4x4.Translate(new Vector3(0, 0, 0.03f)));
            // Ghutra: cap over the head plus a long drape down the back and shoulders
            var cap = new[] { new Vector2(0.001f, 1.8f), new Vector2(0.08f, 1.785f), new Vector2(0.118f, 1.74f), new Vector2(0.125f, 1.68f) };
            b.Append(ProcMesh.Lathe(cap, 44), Matrix4x4.Translate(new Vector3(0, 0, 0.02f)));
            var drape = new[] { new Vector2(0.125f, 1.7f), new Vector2(0.13f, 1.6f), new Vector2(0.16f, 1.5f), new Vector2(0.22f, 1.4f), new Vector2(0.25f, 1.32f) };
            b.Append(LathePartial(drape, 70f, 290f, 44, "Drape"), Matrix4x4.Translate(new Vector3(0, 0, 0.02f)));
            // Double agal
            b.Append(ProcMesh.Torus(0.118f, 0.011f, 44, 10), Matrix4x4.Translate(new Vector3(0, 1.745f, 0.02f)));
            b.Append(ProcMesh.Torus(0.116f, 0.011f, 44, 10), Matrix4x4.Translate(new Vector3(0, 1.72f, 0.02f)));
            return b.Build("GuideDetailed");
        }
    }
}
