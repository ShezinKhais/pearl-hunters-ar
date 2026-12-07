"""One-off patch: planked dhow hull (lengthwise planks + stepped strakes) and new wreck parts."""
import os

BASE = os.path.join(os.path.dirname(__file__), "..", "Assets", "PearlHunters")


def patch(rel, pairs):
    p = os.path.join(BASE, rel)
    s = open(p, encoding="utf-8").read()
    for a, b in pairs:
        if a not in s:
            raise SystemExit(f"missing in {rel}: {a[:90]}")
        s = s.replace(a, b, 1)
    open(p, "w", encoding="utf-8").write(s)


patch("Scripts/Environment/ProcMesh.cs", [
    ("int sections = 28, around = 14;", "int sections = 48, around = 96;\n            const int strakes = 16;"),
    ('''                    float y = Mathf.Lerp(sheer, keel, yN);
                    b.Add(new Vector3(x, y, z), new Vector2(a * 2f, t * length * 0.5f));''',
     '''                    float y = Mathf.Lerp(sheer, keel, yN);
                    // Stepped strakes: each plank stands slightly proud of the one above it.
                    float plank = Mathf.Repeat(a * strakes, 1f);
                    var outward = new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang) * 0.6f).normalized;
                    float step = 0.016f * plank * Mathf.Clamp01(halfBeam * 3f);
                    x += outward.x * step;
                    y += outward.y * step;
                    // Planks run along the hull: texture rows (6 per tile) map one-to-one onto strakes.
                    b.Add(new Vector3(x, y, z), new Vector2(t * length * 0.35f, a * strakes / 6f));'''),
])

patch("Scripts/Environment/ProcModels.cs", [
    ("        // ================================================================== chest",
     '''        /// <summary>Raised stern deck (the sambuk's poop) with a rail on posts, broken at one corner.</summary>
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

        // ================================================================== chest'''),
])

patch("Editor/AssetForge.cs", [
    ("ribs, timbers, decking, barnacles, sail,", "ribs, timbers, decking, barnacles, sail, sternCastle, rigging, splinters,"),
    ('            L.sail = SaveMesh(ProcModels.TornSail(8), "TornSail");',
     '''            L.sail = SaveMesh(ProcModels.TornSail(8), "TornSail");
            L.sternCastle = SaveMesh(ProcModels.SternCastle(9), "SternCastle");
            L.rigging = SaveMesh(ProcModels.Rigging(new Vector3(0f, 2.75f, 1.6f)), "Rigging");
            L.splinters = SaveMesh(ProcModels.Splinters(10), "Splinters");'''),
])

patch("Editor/UnderwaterSceneBuilder.cs", [
    ('            Mesh("Barnacles", wreck.transform, L.barnacles, L.barnacleMat, null, null, null, false, true);',
     '''            Mesh("Barnacles", wreck.transform, L.barnacles, L.barnacleMat, null, null, null, false, true);
            Mesh("Stern Castle", wreck.transform, L.sternCastle, L.woodOldMat, null, null, null, true, true);
            Mesh("Rigging", wreck.transform, L.rigging, L.ropeMat, null, null, null, false, true);
            Mesh("Splinters", wreck.transform, L.splinters, L.woodOldMat, null, null, null, true, true);'''),
])
print("wreck patched")
