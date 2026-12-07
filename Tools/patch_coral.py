"""One-off patch: brain-coral groove texture and an organic sea-fan lattice."""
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


p = os.path.join(BASE, "Scripts/Environment/ProcTexturesExtra.cs")
s = open(p, encoding="utf-8").read()
start = s.index("        /// <summary>Gorgonian sea-fan lattice")
end = s.index("        /// <summary>Turtle carapace")
s = s[:start] + '''        /// <summary>Gorgonian sea-fan lattice: an irregular branching net (Voronoi cell edges) with holes.</summary>
        public static Texture2D FanLattice(int size = 512)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var rng = new System.Random(5);
            int cells = 11;
            var pts = new Vector2[cells * cells];
            for (int j = 0; j < cells; j++)
            for (int i = 0; i < cells; i++)
                pts[j * cells + i] = new Vector2((i + 0.15f + 0.7f * (float)rng.NextDouble()) / cells, (j + 0.15f + 0.7f * (float)rng.NextDouble()) / cells);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x / (float)size, y / (float)size);
                float f1 = 9, f2 = 9;
                foreach (var q in pts)
                    for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        float d = (p - (q + new Vector2(ox, oy))).magnitude;
                        if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
                    }
                float edge = (f2 - f1) * cells;                       // 0 on a branch
                float thick = 0.09f + 0.05f * Fbm(p.x * 6f, p.y * 6f);
                bool branch = edge < thick;
                float shade = Mathf.Lerp(1f, 0.72f, Mathf.Clamp01(edge / thick)) * (0.85f + 0.15f * N(p.x * 40f, p.y * 40f));
                px[y * size + x] = new Color(shade, shade, shade, branch ? 1f : 0f);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>Brain coral: meandering ridges and valleys (also used to derive its normal map).</summary>
        public static Texture2D BrainCoral(int size = 512)
        {
            var t = new Texture2D(size, size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float warp = Fbm(u * 3f, v * 3f) * 6f;
                float ridge = Mathf.Abs(Mathf.Sin((u * 22f + Mathf.Sin(v * 9f + warp) * 2.2f + warp) * Mathf.PI * 0.5f));
                float c = Mathf.Lerp(0.45f, 1f, Mathf.Pow(ridge, 0.6f)) * (0.9f + 0.1f * N(u * 80f, v * 80f));
                px[y * size + x] = new Color(c, c, c);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

''' + s[end:]
open(p, "w", encoding="utf-8").write(s)

patch("Editor/AssetForge.cs", [
    ("palmMat, windowViewMat, fanPurple, fanPink,", "palmMat, windowViewMat, fanPurple, fanPink, brainGold, brainOrange,"),
    ('            L.fanPurple = Lit("SeaFanPurple", H("#8E5CD0"), lattice, 0.3f, doubleSided: true);',
     '''            var brainTex = SaveTexture(ProcTexturesExtra.BrainCoral(512), "BrainCoral");
            var brainN = Nrm(brainTex, "BrainCoral", 9f);
            L.brainGold = Lit("BrainCoralGold", H("#D8B23C"), brainTex, 0.3f, tiling: new Vector2(2f, 2f), normal: brainN, normalScale: 1.3f);
            L.brainOrange = Lit("BrainCoralOrange", H("#E8743B"), brainTex, 0.3f, tiling: new Vector2(2f, 2f), normal: brainN, normalScale: 1.3f);
            L.fanPurple = Lit("SeaFanPurple", H("#8E5CD0"), lattice, 0.3f, doubleSided: true);'''),
])

patch("Editor/UnderwaterSceneBuilder.cs", [
    ("rng.Next(2) == 0 ? L.coralYellow : L.coralOrange, pos, rot", "rng.Next(2) == 0 ? L.brainGold : L.brainOrange, pos, rot"),
])
print("coral patched")
