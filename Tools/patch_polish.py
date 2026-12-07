"""One-off patch: chart orientation and labels, window cleanup, sea surface tiling, lattice sea fans, turtle shell."""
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


patch("Editor/WorldDressing.cs", [
    ("public static void ChartLabels(Transform chart, Vector2 size, float capHeight, bool complete)",
     "public static void ChartLabels(Transform chart, Vector2 size, float capHeight, bool complete, float lift = 0.004f)"),
    ("var local = new Vector3((uv.x - 0.5f) * size.x, (uv.y - 0.5f) * size.y, -0.003f);",
     "var local = new Vector3((uv.x - 0.5f) * size.x, (uv.y - 0.5f) * size.y, -lift);"),
    ('var win = Go("Window", room, new Vector3(0, 1.62f, half - 0.03f));',
     'var win = Go("Window", room, new Vector3(0, 1.62f, half - 0.07f));'),
    ('Mesh("Gulf View", win.transform, L.quad, L.windowViewMat, new Vector3(0, 0, 0.01f), null,',
     'Mesh("Gulf View", win.transform, L.quad, L.windowViewMat, new Vector3(0, 0, 0.015f), null,'),
    ('surface.layerA = Mesh("Surface A", surface.transform, L.quad, L.surfaceMat, Vector3.zero, new Vector3(-90, 0, 0), new Vector3(70, 70, 1));',
     'surface.layerA = Mesh("Surface A", surface.transform, L.quad, L.surfaceMat, Vector3.zero, new Vector3(-90, 0, 0), new Vector3(160, 160, 1));'),
    ('surface.layerB = Mesh("Surface B", surface.transform, L.quad, L.surfaceMat, new Vector3(0, 0.15f, 0), new Vector3(-90, 0, 0), new Vector3(70, 70, 1));',
     '''surface.layerB = Mesh("Surface B", surface.transform, L.quad, L.surfaceMat, new Vector3(0, 0.15f, 0), new Vector3(-90, 0, 0), new Vector3(160, 160, 1));
            surface.tiling = 22f;'''),
])

patch("Editor/MainSceneBuilder.cs", [
    # The wall chart: no extra 180 turn, so it faces the room unmirrored and the labels are readable.
    ('var chart = Mesh("Chart", frame.transform, L.quad, L.mapFullMat, new Vector3(0, 0, -0.02f), new Vector3(0, 180, 0), new Vector3(0.8f, 0.52f, 1f), false, true);',
     'var chart = Mesh("Chart", frame.transform, L.quad, L.mapFullMat, new Vector3(0, 0, -0.02f), null, new Vector3(0.8f, 0.52f, 1f), false, true);'),
    ('WorldDressing.ChartLabels(chart.transform, Vector2.one, 0.016f, true);',
     'WorldDressing.ChartLabels(chart.transform, Vector2.one, 0.016f, true, 0.004f);'),
    # The old glowing window panel is replaced by the Gulf view.
    ('            Mesh("Window", room.transform, wallMesh, L.glassGlowMat, new Vector3(0, 1.7f, half - 0.04f), null, new Vector3(1.2f, 0.7f, 0.02f), false, true);\n', ''),
    # Clue papers turn their printed side (-Z) towards the player (+Z of the clue).
    ('var paper = Mesh("Paper", root.transform, L.parchmentFullMesh, L.mapFullMat);',
     'var paper = Mesh("Paper", root.transform, L.parchmentFullMesh, L.mapFullMat, Vector3.zero, new Vector3(0, 180, 0));'),
    ('WorldDressing.ChartLabels(paper.transform, new Vector2(0.3f, 0.22f), 0.0055f, true);',
     'WorldDressing.ChartLabels(paper.transform, new Vector2(0.3f, 0.22f), 0.0055f, true, 0.012f);'),
    ('var paper = Mesh("Paper", root.transform, L.parchmentMesh, L.mapMat);',
     'var paper = Mesh("Paper", root.transform, L.parchmentMesh, L.mapMat, Vector3.zero, new Vector3(0, 180, 0));'),
])

patch("Editor/AssetForge.cs", [
    ('L.surfaceMat = Fx("SeaSurface", L.caustics, new Color(0.55f, 0.85f, 0.95f, 0.35f), 2, -20);',
     '''L.surfaceMat = Fx("SeaSurface", L.caustics, new Color(0.55f, 0.85f, 0.95f, 0.22f), 2, -20);
            L.surfaceMat.SetTextureScale("_BaseMap", new Vector2(22f, 22f));
            var lattice = SaveTexture(ProcTexturesExtra.FanLattice(512), "FanLattice", alpha: true);
            foreach (var fanMat in new[] { L.coralPurple, L.coralPink })
            {
                fanMat.SetTexture("_BaseMap", lattice);
                fanMat.SetFloat("_AlphaClip", 1f);
                fanMat.SetFloat("_Cutoff", 0.5f);
                fanMat.EnableKeyword("_ALPHATEST_ON");
                fanMat.renderQueue = (int)RenderQueue.AlphaTest;
                EditorUtility.SetDirty(fanMat);
            }'''),
    ('L.turtleShellMat = Lit("TurtleShell", Color.white, turtleTex, 0.6f);',
     'L.turtleShellMat = Lit("TurtleShell", Color.white, turtleTex, 0.35f, tiling: new Vector2(2f, 2f));'),
])

patch("Scripts/Environment/ProcTexturesExtra.cs", [
    ('        /// <summary>Turtle carapace: hexagonal scutes in brown and amber.</summary>',
     '''        /// <summary>Gorgonian sea-fan lattice: a branching net with holes (alpha cut-out).</summary>
        public static Texture2D FanLattice(int size = 512)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                // Distorted cell grid: thin bright branches on the cell edges, holes inside
                float wu = u * 14f + 0.6f * Fbm(u * 3f, v * 3f), wv = v * 14f + 0.6f * Fbm(u * 3f + 5f, v * 3f);
                float fu = Mathf.Abs(Mathf.Repeat(wu, 1f) - 0.5f), fv = Mathf.Abs(Mathf.Repeat(wv, 1f) - 0.5f);
                float edge = Mathf.Max(fu, fv);
                bool branch = edge > 0.36f || Mathf.Abs(u - 0.5f) < 0.006f;
                float shade = 0.8f + 0.2f * N(u * 30f, v * 30f);
                px[y * size + x] = new Color(shade, shade, shade, branch ? 1f : 0f);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>Turtle carapace: hexagonal scutes in brown and amber.</summary>'''),
])
print("polish patched")
