"""One-off patch: higher mesh tessellation, rounded furniture, panel tweaks (kept for the record)."""
import os

ROOT = os.path.join(os.path.dirname(__file__), "..", "Assets", "PearlHunters")


def patch(rel, pairs):
    p = os.path.join(ROOT, rel)
    s = open(p, encoding="utf-8").read()
    for a, b in pairs:
        if a not in s:
            raise SystemExit(f"missing in {rel}: {a[:80]}")
        s = s.replace(a, b)
    open(p, "w", encoding="utf-8").write(s)


patch("Scripts/Gameplay/SequencePuzzle.cs", [("panel.heightOffset = -0.3f;", "panel.heightOffset = -0.2f;")])

ROUNDED = '''        /// <summary>
        /// Box with rounded edges and corners (cushions, furniture). Normals are analytic, so the
        /// rounded edges shade smoothly instead of showing facets.
        /// </summary>
        public static Mesh RoundedBox(Vector3 size, float radius, int div = 10, string name = "RoundedBox")
        {
            var b = new Builder();
            var h = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) - 0.0005f);
            var inner = h - Vector3.one * radius;
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var d in dirs)
            {
                var up = Mathf.Abs(d.y) > 0.5f ? Vector3.forward : Vector3.up;
                var right = Vector3.Cross(up, d);
                int start = b.v.Count;
                for (int j = 0; j <= div; j++)
                for (int i = 0; i <= div; i++)
                {
                    float u = i / (float)div * 2f - 1f, w = j / (float)div * 2f - 1f;
                    var p = Vector3.Scale(d + right * u + up * w, h);
                    var core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                    var n = (p - core).normalized;
                    b.v.Add(core + n * radius);
                    b.n.Add(n);
                    b.uv.Add(new Vector2(i / (float)div, j / (float)div));
                    b.c.Add(Color.white);
                }
                for (int j = 0; j < div; j++)
                for (int i = 0; i < div; i++)
                {
                    int a = start + j * (div + 1) + i;
                    b.Quad(a, a + div + 1, a + div + 2, a + 1);
                }
            }
            return b.Build(name, recalcNormals: false);
        }

        /// <summary>Unit quad in XY (billboards, fade quad, vignette).</summary>'''

patch("Scripts/Environment/ProcMesh.cs", [
    ("public static Mesh Tube(float r0, float r1, float length, int seg = 10, int rings = 4,", "public static Mesh Tube(float r0, float r1, float length, int seg = 16, int rings = 4,"),
    ("public static Mesh Sphere(float r, int seg = 16, int rings = 10,", "public static Mesh Sphere(float r, int seg = 32, int rings = 20,"),
    ("public static Mesh Torus(float R, float r, int seg = 32, int side = 10)", "public static Mesh Torus(float R, float r, int seg = 48, int side = 16)"),
    ("public static Mesh Disc(float r, int seg = 40)", "public static Mesh Disc(float r, int seg = 72)"),
    ('public static Mesh Lathe(Vector2[] profile, int seg = 24, string name = "Lathe")', 'public static Mesh Lathe(Vector2[] profile, int seg = 48, string name = "Lathe")'),
    ("return Sphere(r, 14, 9, d =>", "return Sphere(r, 24, 16, d =>"),
    ("var tube = Tube(r, r * 0.65f, len, 7, 3, 0f, depth == 0);", "var tube = Tube(r, r * 0.65f, len, 10, 3, 0f, depth == 0);"),
    ("int rings = 8, seg = 8;", "int rings = 14, seg = 12;"),
    ("int rings = 10, seg = 28;", "int rings = 16, seg = 56;"),
    ("b.Append(Torus(0.025f, 0.007f, 24, 8),", "b.Append(Torus(0.025f, 0.007f, 40, 12),"),
    ("b.Append(Tube(0.006f, 0.006f, 0.13f, 8, 2),", "b.Append(Tube(0.006f, 0.006f, 0.13f, 16, 2),"),
    ("b.Append(Sphere(0.01f, 10, 6),", "b.Append(Sphere(0.01f, 20, 12),"),
    ("int res = 10;\n            var rng = new System.Random(seed);", "int res = 20;\n            var rng = new System.Random(seed);"),
    ("int seg = 12;\n            for (int i = 0; i <= seg; i++)\n            {\n                float a = i / (float)seg * Mathf.PI;",
     "int seg = 28;\n            for (int i = 0; i <= seg; i++)\n            {\n                float a = i / (float)seg * Mathf.PI;"),
    ("        /// <summary>Unit quad in XY (billboards, fade quad, vignette).</summary>", ROUNDED),
])

SMOOTH = '''        /// <summary>Catmull-Rom subdivision of a polyline so swept tubes bend smoothly.</summary>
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

        static void BoxAt(ProcMesh.Builder b, Vector3 size, Vector3 pos, Quaternion rot) =>'''

patch("Scripts/Environment/ProcModels.cs", [
    ("b.Append(ProcMesh.Lathe(kandura, 28), Matrix4x4.identity);", "b.Append(ProcMesh.Lathe(kandura, 56), Matrix4x4.identity);"),
    ('b.Append(LathePartial(bisht, 35f, 325f, 30, "Bisht"), Matrix4x4.identity);', 'b.Append(LathePartial(bisht, 35f, 325f, 60, "Bisht"), Matrix4x4.identity);'),
    ("TubeAlong(b, arm, 0.062f, 0.05f, 10);", "TubeAlong(b, Smooth(arm, 4), 0.062f, 0.05f, 18);"),
    ("ProcMesh.Sphere(0.042f, 10, 7, null,", "ProcMesh.Sphere(0.042f, 20, 14, null,"),
    ("ProcMesh.Tube(0.05f, 0.05f, 0.08f, 10, 1)", "ProcMesh.Tube(0.05f, 0.05f, 0.08f, 20, 1)"),
    ("ProcMesh.Sphere(0.1f, 18, 12, null,", "ProcMesh.Sphere(0.1f, 40, 26, null,"),
    ("ProcMesh.Sphere(0.018f, 8, 6, null,", "ProcMesh.Sphere(0.018f, 16, 10, null,"),
    ('LathePartial(beard, -75f, 75f, 14, "Beard")', 'LathePartial(beard, -75f, 75f, 28, "Beard")'),
    ("b.Append(ProcMesh.Lathe(cap, 22),", "b.Append(ProcMesh.Lathe(cap, 44),"),
    ('LathePartial(drape, 70f, 290f, 22, "Drape")', 'LathePartial(drape, 70f, 290f, 44, "Drape")'),
    ("ProcMesh.Torus(0.118f, 0.011f, 22, 6)", "ProcMesh.Torus(0.118f, 0.011f, 44, 10)"),
    ("ProcMesh.Torus(0.116f, 0.011f, 22, 6)", "ProcMesh.Torus(0.116f, 0.011f, 44, 10)"),
    ("var stud = ProcMesh.Sphere(0.011f, 8, 5);", "var stud = ProcMesh.Sphere(0.011f, 12, 8);"),
    ("ProcMesh.Torus(0.045f, 0.008f, 16, 6)", "ProcMesh.Torus(0.045f, 0.008f, 32, 10)"),
    ("ProcMesh.Torus(0.028f, 0.006f, 16, 6)", "ProcMesh.Torus(0.028f, 0.006f, 32, 10)"),
    ("TubeAlong(b, arc, 0.014f, 0.014f, 6, false);", "TubeAlong(b, arc, 0.014f, 0.014f, 10, false);"),
    ("        static void BoxAt(ProcMesh.Builder b, Vector3 size, Vector3 pos, Quaternion rot) =>", SMOOTH),
])

patch("Editor/AssetForge.cs", [
    ('ProcMesh.Torus(0.62f, 0.035f, 48, 12), "PortalRing"', 'ProcMesh.Torus(0.62f, 0.035f, 96, 16), "PortalRing"'),
    ('ProcMesh.Torus(0.03f, 0.004f, 24, 6), "SocketRing"', 'ProcMesh.Torus(0.03f, 0.004f, 40, 10), "SocketRing"'),
    ('ProcMesh.Torus(0.5f, 0.02f, 40, 8), "AnchorRing"', 'ProcMesh.Torus(0.5f, 0.02f, 72, 12), "AnchorRing"'),
    ('ProcMesh.Tube(0.12f, 0.08f, 7f, 10, 4), "Mast"', 'ProcMesh.Tube(0.12f, 0.08f, 7f, 16, 8), "Mast"'),
    ('ProcMesh.Sphere(0.5f, 20, 12), "Sphere"', 'ProcMesh.Sphere(0.5f, 40, 24), "Sphere"'),
    ('ProcMesh.Sphere(0.045f, 24, 16), "PearlMesh"', 'ProcMesh.Sphere(0.045f, 48, 32), "PearlMesh"'),
    ('}, 24, "Dallah"), "Dallah");', '}, 48, "Dallah"), "Dallah");'),
    ('}, 16, "Lantern"), "Lantern");', '}, 40, "Lantern"), "Lantern");'),
    ('}, 18, "Basket"), "Dayeen");', '}, 40, "Basket"), "Dayeen");'),
    ('L.cushion = SaveMesh(ProcMesh.Box(new Vector3(1.6f, 0.18f, 0.55f)), "Cushion");',
     'L.cushion = SaveMesh(ProcMesh.RoundedBox(new Vector3(1.6f, 0.18f, 0.55f), 0.07f, 12, "Cushion"), "Cushion");'),
])
print("patched")
