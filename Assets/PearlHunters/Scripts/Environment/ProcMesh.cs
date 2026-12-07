using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Procedural mesh library for the whole game: seabed, dhow hull, coral, rocks, fish,
    /// oyster shells, the key, the chest, the guide's robe, rings and light shafts.
    /// Meshes are generated once by the scene builder and saved as assets.
    /// </summary>
    public static class ProcMesh
    {
        // ------------------------------------------------------------------ helpers

        public class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<int> t = new List<int>();

            public int Add(Vector3 pos, Vector2 tex, Color? col = null)
            {
                v.Add(pos); uv.Add(tex); c.Add(col ?? Color.white);
                return v.Count - 1;
            }

            public void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); }
            public void Quad(int a, int b, int d, int e) { Tri(a, b, d); Tri(a, d, e); }

            public void Append(Mesh m, Matrix4x4 mat, Color? tint = null)
            {
                int off = v.Count;
                var mv = m.vertices; var mn = m.normals; var mu = m.uv; var mc = m.colors;
                var nm = mat.inverse.transpose;
                for (int i = 0; i < mv.Length; i++)
                {
                    v.Add(mat.MultiplyPoint3x4(mv[i]));
                    n.Add(mn.Length == mv.Length ? nm.MultiplyVector(mn[i]).normalized : Vector3.up);
                    uv.Add(mu.Length == mv.Length ? mu[i] : Vector2.zero);
                    var col = mc.Length == mv.Length ? mc[i] : Color.white;
                    c.Add(tint.HasValue ? col * tint.Value : col);
                }
                foreach (var i in m.triangles) t.Add(i + off);
            }

            public Mesh Build(string name, bool recalcNormals = true, bool doubleSided = false)
            {
                if (doubleSided)
                {
                    int count = v.Count, tc = t.Count;
                    for (int i = 0; i < count; i++) { v.Add(v[i]); uv.Add(uv[i]); c.Add(c[i]); }
                    for (int i = 0; i < tc; i += 3) { t.Add(t[i] + count); t.Add(t[i + 2] + count); t.Add(t[i + 1] + count); }
                }
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetUVs(0, uv);
                m.SetColors(c);
                m.SetTriangles(t, 0);
                if (recalcNormals || n.Count != v.Count) m.RecalculateNormals(); else m.SetNormals(n);
                m.RecalculateBounds();
                m.RecalculateTangents();
                return m;
            }
        }

        static float Noise(float x, float y, int seed) => Mathf.PerlinNoise(x + seed * 13.37f, y + seed * 7.91f);

        static float Fbm(float x, float y, int seed, int oct = 4)
        {
            float s = 0, a = 0.5f, f = 1f;
            for (int i = 0; i < oct; i++) { s += a * Noise(x * f, y * f, seed + i); f *= 2f; a *= 0.5f; }
            return s;
        }

        // ------------------------------------------------------------------ seabed

        /// <summary>Gently rolling sand, flattened around the given keep-flat points (anchors, chest).</summary>
        public static Mesh Seabed(float size, int res, float height, int seed, Vector3[] flatSpots, float flatRadius)
        {
            var b = new Builder();
            for (int z = 0; z <= res; z++)
            for (int x = 0; x <= res; x++)
            {
                float u = x / (float)res, w = z / (float)res;
                float px = (u - 0.5f) * size, pz = (w - 0.5f) * size;
                float h = (Fbm(px * 0.06f, pz * 0.06f, seed) - 0.5f) * height * 2f;
                // Ripples
                h += Mathf.Sin(px * 2.2f + Noise(px * 0.2f, pz * 0.2f, seed) * 6f) * 0.03f;
                // Rise towards the edges so the world feels like a basin.
                float edge = Mathf.Clamp01((new Vector2(px, pz).magnitude - size * 0.32f) / (size * 0.18f));
                h += edge * edge * height * 3f;
                if (flatSpots != null)
                    foreach (var f in flatSpots)
                    {
                        float d = new Vector2(px - f.x, pz - f.z).magnitude;
                        float k = Mathf.Clamp01(1f - d / flatRadius);
                        h = Mathf.Lerp(h, f.y, k * k * (3f - 2f * k));
                    }
                float shade = Mathf.Lerp(0.85f, 1.1f, Fbm(px * 0.3f, pz * 0.3f, seed + 5));
                b.Add(new Vector3(px, h, pz), new Vector2(px * 0.25f, pz * 0.25f), new Color(shade, shade, shade, 1));
            }
            int row = res + 1;
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                int i = z * row + x;
                b.Quad(i, i + row, i + row + 1, i + 1);
            }
            return b.Build("Seabed");
        }

        /// <summary>Height of a seabed mesh at a point (raycast-free sampling for scattering props).</summary>
        public static float SampleHeight(Mesh seabed, float size, int res, float x, float z)
        {
            var verts = seabed.vertices;
            float u = Mathf.Clamp01(x / size + 0.5f) * res, w = Mathf.Clamp01(z / size + 0.5f) * res;
            int ix = Mathf.Min(res - 1, (int)u), iz = Mathf.Min(res - 1, (int)w);
            float fx = u - ix, fz = w - iz;
            int row = res + 1;
            float h00 = verts[iz * row + ix].y, h10 = verts[iz * row + ix + 1].y;
            float h01 = verts[(iz + 1) * row + ix].y, h11 = verts[(iz + 1) * row + ix + 1].y;
            return Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fz);
        }

        // ------------------------------------------------------------------ primitives

        public static Mesh Tube(float r0, float r1, float length, int seg = 16, int rings = 4, float bend = 0f, bool caps = true)
        {
            var b = new Builder();
            for (int j = 0; j <= rings; j++)
            {
                float t = j / (float)rings;
                float r = Mathf.Lerp(r0, r1, t);
                var center = new Vector3(bend * t * t, t * length, 0);
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    b.Add(center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), new Vector2(i / (float)seg, t * length * 2f));
                }
            }
            for (int j = 0; j < rings; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * (seg + 1) + i;
                b.Quad(a, a + seg + 1, a + seg + 2, a + 1);
            }
            if (caps)
            {
                int top = b.Add(new Vector3(bend, length, 0), new Vector2(0.5f, 0.5f));
                int start = rings * (seg + 1);
                for (int i = 0; i < seg; i++) b.Tri(top, start + i + 1, start + i);
            }
            return b.Build("Tube");
        }

        public static Mesh Box(Vector3 size, Vector3 offset = default)
        {
            var b = new Builder();
            var h = size * 0.5f;
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var d in dirs)
            {
                var up = Mathf.Abs(d.y) > 0.5f ? Vector3.forward : Vector3.up;
                // d x up (not up x d): Unity front faces wind clockwise seen from outside.
                // The other order turns every face inward, so boxes render see-through and dark.
                var right = Vector3.Cross(d, up);
                var c = offset + Vector3.Scale(d, h);
                var ru = Vector3.Scale(right, h); var uu = Vector3.Scale(up, h);
                int a = b.Add(c - ru - uu, new Vector2(0, 0));
                int b1 = b.Add(c - ru + uu, new Vector2(0, 1));
                int c1 = b.Add(c + ru + uu, new Vector2(1, 1));
                int d1 = b.Add(c + ru - uu, new Vector2(1, 0));
                b.Quad(a, b1, c1, d1);
            }
            return b.Build("Box");
        }

        public static Mesh Sphere(float r, int seg = 32, int rings = 20, System.Func<Vector3, float> displace = null, Vector3? squash = null)
        {
            var b = new Builder();
            var sq = squash ?? Vector3.one;
            for (int j = 0; j <= rings; j++)
            {
                float v = j / (float)rings;
                float phi = v * Mathf.PI;
                for (int i = 0; i <= seg; i++)
                {
                    float u = i / (float)seg;
                    float th = u * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    float rr = r * (displace != null ? displace(dir) : 1f);
                    b.Add(Vector3.Scale(dir * rr, sq), new Vector2(u, 1 - v));
                }
            }
            for (int j = 0; j < rings; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * (seg + 1) + i;
                b.Quad(a, a + 1, a + seg + 2, a + seg + 1);
            }
            return b.Build("Sphere");
        }

        public static Mesh Torus(float R, float r, int seg = 48, int side = 16)
        {
            var b = new Builder();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var c = new Vector3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R);
                var outDir = c.normalized;
                for (int j = 0; j <= side; j++)
                {
                    float bb = j / (float)side * Mathf.PI * 2f;
                    var p = c + outDir * Mathf.Cos(bb) * r + Vector3.up * Mathf.Sin(bb) * r;
                    b.Add(p, new Vector2(i / (float)seg, j / (float)side));
                }
            }
            for (int i = 0; i < seg; i++)
            for (int j = 0; j < side; j++)
            {
                int a = i * (side + 1) + j;
                b.Quad(a, a + 1, a + side + 2, a + side + 1);
            }
            return b.Build("Torus");
        }

        /// <summary>Flat disc in XZ facing up, UV 0..1 across.</summary>
        public static Mesh Disc(float r, int seg = 72)
        {
            var b = new Builder();
            int c = b.Add(Vector3.zero, new Vector2(0.5f, 0.5f));
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                b.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }
            for (int i = 0; i < seg; i++) b.Tri(c, c + i + 2, c + i + 1);
            return b.Build("Disc");
        }

        /// <summary>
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
                var right = Vector3.Cross(d, up);   // outward winding, see Box()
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

        /// <summary>A flat grid in XZ (y = 0, facing up), centred, for the wave-displaced sea. Bounds are padded
        /// upward and downward so the moving surface is never culled.</summary>
        public static Mesh SeaGrid(float width, float depth, int cols, int rows)
        {
            var b = new Builder();
            for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= cols; i++)
                b.Add(new Vector3((i / (float)cols - 0.5f) * width, 0f, (j / (float)rows - 0.5f) * depth), new Vector2(i / (float)cols, j / (float)rows));
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
            {
                int a = j * (cols + 1) + i;
                b.Quad(a, a + cols + 1, a + cols + 2, a + 1);
            }
            var m = b.Build("SeaGrid", recalcNormals: false);
            var n = new Vector3[m.vertexCount];
            for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
            m.normals = n;
            m.bounds = new Bounds(Vector3.zero, new Vector3(width, 4f, depth));
            return m;
        }

        /// <summary>Unit quad in XY (billboards, fade quad, vignette).</summary>
        public static Mesh Quad(float w = 1f, float h = 1f)
        {
            var b = new Builder();
            int a = b.Add(new Vector3(-w / 2, -h / 2, 0), new Vector2(0, 0));
            int b1 = b.Add(new Vector3(-w / 2, h / 2, 0), new Vector2(0, 1));
            int c = b.Add(new Vector3(w / 2, h / 2, 0), new Vector2(1, 1));
            int d = b.Add(new Vector3(w / 2, -h / 2, 0), new Vector2(1, 0));
            b.Quad(a, b1, c, d);
            return b.Build("Quad");
        }

        /// <summary>Revolves a profile (x = radius, y = height) around Y.</summary>
        public static Mesh Lathe(Vector2[] profile, int seg = 48, string name = "Lathe")
        {
            var b = new Builder();
            float len = 0f;
            var acc = new float[profile.Length];
            for (int j = 1; j < profile.Length; j++) { len += (profile[j] - profile[j - 1]).magnitude; acc[j] = len; }
            for (int j = 0; j < profile.Length; j++)
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var p = profile[j];
                b.Add(new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x), new Vector2(i / (float)seg, acc[j] / Mathf.Max(0.001f, len)));
            }
            for (int j = 0; j < profile.Length - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * (seg + 1) + i;
                b.Quad(a, a + seg + 1, a + seg + 2, a + 1);
            }
            return b.Build(name);
        }

        /// <summary>Open cone for a soft light shaft (UV.y = 0 at the top, 1 at the base).</summary>
        public static Mesh LightShaft(float topR, float bottomR, float height, int seg = 20)
        {
            var b = new Builder();
            for (int j = 0; j <= 1; j++)
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                float r = j == 0 ? topR : bottomR;
                b.Add(new Vector3(Mathf.Cos(a) * r, j == 0 ? 0 : -height, Mathf.Sin(a) * r), new Vector2(i / (float)seg, j));
            }
            for (int i = 0; i < seg; i++) b.Quad(i, i + 1, seg + 2 + i, seg + 1 + i);
            return b.Build("LightShaft", true, true);
        }

        // ------------------------------------------------------------------ nature

        public static Mesh Rock(float r, int seed)
        {
            return Sphere(r, 20, 12, d => 0.75f + 0.5f * Fbm(d.x * 1.7f + 3f, d.z * 1.7f + d.y * 1.3f, seed, 3), new Vector3(1f, 0.6f, 0.9f));
        }

        /// <summary>Branching coral (staghorn-like).</summary>
        public static Mesh BranchCoral(int seed, float scale = 1f)
        {
            var rng = new System.Random(seed);
            var b = new Builder();
            void Branch(Vector3 pos, Quaternion rot, float r, float len, int depth)
            {
                var tube = Tube(r, r * 0.65f, len, 6, 2, 0f, depth == 0);
                b.Append(tube, Matrix4x4.TRS(pos, rot, Vector3.one));
                if (depth == 0) return;
                var tip = pos + rot * Vector3.up * len;
                int kids = 2 + rng.Next(2);
                for (int k = 0; k < kids; k++)
                {
                    var q = rot * Quaternion.Euler((float)rng.NextDouble() * 50f - 25f + 15f, k * (360f / kids) + (float)rng.NextDouble() * 40f, 0);
                    Branch(tip, q, r * 0.68f, len * (0.65f + (float)rng.NextDouble() * 0.2f), depth - 1);
                }
            }
            Branch(Vector3.zero, Quaternion.identity, 0.05f * scale, 0.25f * scale, 3);
            return b.Build("BranchCoral");
        }

        /// <summary>Sea fan: a thin wavy lattice-like disc.</summary>
        public static Mesh FanCoral(int seed, float w = 0.7f, float h = 0.6f)
        {
            var b = new Builder();
            int res = 10;
            for (int j = 0; j <= res; j++)
            for (int i = 0; i <= res; i++)
            {
                float u = i / (float)res - 0.5f, v = j / (float)res;
                float edge = Mathf.Sqrt(Mathf.Max(0, 1 - (u * 2) * (u * 2))) * (0.75f + 0.25f * Noise(u * 4, v * 4, seed));
                float y = v * h * edge;
                float z = Mathf.Sin(u * 7f + seed) * 0.04f + Mathf.Sin(v * 5f) * 0.03f;
                b.Add(new Vector3(u * w, y, z), new Vector2(u + 0.5f, v));
            }
            int row = res + 1;
            for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                int a = j * row + i;
                b.Quad(a, a + row, a + row + 1, a + 1);
            }
            return b.Build("FanCoral", true, true);
        }

        public static Mesh BrainCoral(int seed, float r = 0.3f)
        {
            return Sphere(r, 18, 10, d => 1f + 0.06f * Mathf.Sin(d.x * 30f + Mathf.Sin(d.z * 12f + seed) * 3f) * Mathf.Max(0, d.y), new Vector3(1f, 0.6f, 1f));
        }

        /// <summary>Tall kelp ribbon, pivot at the base.</summary>
        public static Mesh Kelp(int seed, float height = 2.2f)
        {
            var b = new Builder();
            var rng = new System.Random(seed);
            int segs = 16;
            float phase = (float)rng.NextDouble() * 6f;
            for (int j = 0; j <= segs; j++)
            {
                float t = j / (float)segs;
                float w = Mathf.Lerp(0.08f, 0.2f, Mathf.Sin(t * Mathf.PI)) * (1f - t * 0.4f);
                float x = Mathf.Sin(t * 4f + phase) * 0.12f * t;
                var center = new Vector3(x, t * height, Mathf.Cos(t * 3f + phase) * 0.05f * t);
                b.Add(center + new Vector3(-w, 0, 0), new Vector2(0, t));
                b.Add(center + new Vector3(w, 0, 0), new Vector2(1, t));
            }
            for (int j = 0; j < segs; j++) b.Quad(j * 2, j * 2 + 2, j * 2 + 3, j * 2 + 1);
            return b.Build("Kelp", true, true);
        }

        /// <summary>Low-poly fish pointing +Z, length 1.</summary>
        public static Mesh Fish(float bodyHeight = 0.28f, float bodyWidth = 0.12f)
        {
            var b = new Builder();
            int rings = 14, seg = 12;
            for (int j = 0; j <= rings; j++)
            {
                float t = j / (float)rings;              // 0 tail .. 1 nose
                float prof = Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI) * (t < 0.15f ? 0.35f + t * 4f : 1f);
                float z = t - 0.5f;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    float y = Mathf.Sin(a) * bodyHeight * 0.5f * prof;
                    float x = Mathf.Cos(a) * bodyWidth * 0.5f * prof;
                    var col = y > 0 ? new Color(0.6f, 0.6f, 0.6f) : Color.white;  // darker back
                    b.Add(new Vector3(x, y, z), new Vector2(t, i / (float)seg), col);
                }
            }
            for (int j = 0; j < rings; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * (seg + 1) + i;
                b.Quad(a, a + 1, a + seg + 2, a + seg + 1);
            }
            // Tail fin
            int t0 = b.Add(new Vector3(0, 0, -0.45f), new Vector2(0, 0.5f));
            int t1 = b.Add(new Vector3(0, 0.16f, -0.65f), new Vector2(0, 1));
            int t2 = b.Add(new Vector3(0, -0.16f, -0.65f), new Vector2(0, 0));
            b.Tri(t0, t1, t2); b.Tri(t0, t2, t1);
            // Dorsal fin
            int d0 = b.Add(new Vector3(0, bodyHeight * 0.45f, 0.1f), new Vector2(0.5f, 1));
            int d1 = b.Add(new Vector3(0, bodyHeight * 0.75f, -0.1f), new Vector2(0.5f, 1));
            int d2 = b.Add(new Vector3(0, bodyHeight * 0.4f, -0.2f), new Vector2(0.5f, 1));
            b.Tri(d0, d1, d2); b.Tri(d0, d2, d1);
            return b.Build("Fish");
        }

        // ------------------------------------------------------------------ props

        /// <summary>Pearl oyster valve: a flattened, ridged disc. Two of these make a shell.</summary>
        public static Mesh OysterValve(int seed, float r = 0.09f, float depth = 0.025f)
        {
            var b = new Builder();
            int rings = 4, seg = 14;
            int center = b.Add(new Vector3(0, depth, 0), new Vector2(0.5f, 0.5f));
            for (int j = 1; j <= rings; j++)
            {
                float t = j / (float)rings;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    float ridge = 1f + 0.05f * Mathf.Sin(a * 14f) * t + 0.08f * (Noise(Mathf.Cos(a) * 2, Mathf.Sin(a) * 2, seed) - 0.5f);
                    float rr = r * t * ridge * (1f + 0.15f * Mathf.Cos(a)); // slightly asymmetric
                    float y = depth * (1f - t * t) + 0.004f * Mathf.Sin(t * 40f);
                    b.Add(new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr), new Vector2(0.5f + Mathf.Cos(a) * t * 0.5f, 0.5f + Mathf.Sin(a) * t * 0.5f));
                }
            }
            for (int i = 0; i < seg; i++) b.Tri(center, center + i + 2, center + i + 1);
            for (int j = 0; j < rings - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + j * (seg + 1) + i;
                b.Quad(a, a + seg + 1, a + seg + 2, a + 1);
            }
            return b.Build("OysterValve", true, true);
        }

        /// <summary>An ornate old key, about 16 cm long, pointing +Z.</summary>
        public static Mesh Key()
        {
            var b = new Builder();
            b.Append(Torus(0.025f, 0.007f, 40, 12), Matrix4x4.TRS(new Vector3(0, 0, -0.06f), Quaternion.Euler(90, 0, 0), Vector3.one));
            b.Append(Tube(0.006f, 0.006f, 0.13f, 16, 2), Matrix4x4.TRS(new Vector3(0, 0, -0.035f), Quaternion.Euler(90, 0, 0), Vector3.one));
            b.Append(Box(new Vector3(0.004f, 0.026f, 0.012f)), Matrix4x4.Translate(new Vector3(0, -0.015f, 0.085f)));
            b.Append(Box(new Vector3(0.004f, 0.02f, 0.01f)), Matrix4x4.Translate(new Vector3(0, -0.012f, 0.068f)));
            b.Append(Sphere(0.01f, 20, 12), Matrix4x4.Translate(new Vector3(0, 0, -0.03f)));
            return b.Build("Key");
        }

        /// <summary>A torn rectangular parchment with jagged edges (XY plane, faces -Z).</summary>
        public static Mesh TornParchment(float w, float h, int seed)
        {
            var b = new Builder();
            int res = 20;
            var rng = new System.Random(seed);
            for (int j = 0; j <= res; j++)
            for (int i = 0; i <= res; i++)
            {
                float u = i / (float)res, v = j / (float)res;
                float jitter = (i == 0 || j == 0 || i == res || j == res) ? ((float)rng.NextDouble() - 0.5f) * 0.12f : 0f;
                float x = (u - 0.5f + (i == 0 || i == res ? jitter : 0)) * w;
                float y = (v - 0.5f + (j == 0 || j == res ? jitter : 0)) * h;
                float z = Mathf.Sin(u * 5f + seed) * 0.004f + Mathf.Sin(v * 4f) * 0.003f;
                b.Add(new Vector3(x, y, z), new Vector2(u, v));
            }
            int row = res + 1;
            for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                int a = j * row + i;
                b.Quad(a, a + row, a + row + 1, a + 1);
            }
            return b.Build("Parchment", true, true);
        }

        /// <summary>Chest body (open top box, walls with thickness). Pivot at the bottom centre.</summary>
        public static Mesh ChestBody(float w, float h, float d)
        {
            var b = new Builder();
            float th = 0.03f;
            b.Append(Box(new Vector3(w, th, d)), Matrix4x4.Translate(new Vector3(0, th / 2, 0)));
            b.Append(Box(new Vector3(w, h, th)), Matrix4x4.Translate(new Vector3(0, h / 2, d / 2 - th / 2)));
            b.Append(Box(new Vector3(w, h, th)), Matrix4x4.Translate(new Vector3(0, h / 2, -d / 2 + th / 2)));
            b.Append(Box(new Vector3(th, h, d)), Matrix4x4.Translate(new Vector3(w / 2 - th / 2, h / 2, 0)));
            b.Append(Box(new Vector3(th, h, d)), Matrix4x4.Translate(new Vector3(-w / 2 + th / 2, h / 2, 0)));
            return b.Build("ChestBody");
        }

        /// <summary>Barrel-top lid, pivot on the back hinge edge (z = 0), extending toward -Z.</summary>
        public static Mesh ChestLid(float w, float d, float rise)
        {
            var b = new Builder();
            int seg = 28;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI;
                float z = -d * 0.5f + Mathf.Cos(a) * d * 0.5f;
                float y = Mathf.Sin(a) * rise;
                b.Add(new Vector3(-w / 2, y, z), new Vector2(0, i / (float)seg));
                b.Add(new Vector3(w / 2, y, z), new Vector2(1, i / (float)seg));
            }
            for (int i = 0; i < seg; i++) b.Quad(i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1);
            // end caps
            foreach (float sx in new[] { -w / 2, w / 2 })
            {
                int c = b.Add(new Vector3(sx, 0, -d / 2), new Vector2(0.5f, 0));
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i / (float)seg * Mathf.PI, a1 = (i + 1) / (float)seg * Mathf.PI;
                    int p0 = b.Add(new Vector3(sx, Mathf.Sin(a0) * rise, -d * 0.5f + Mathf.Cos(a0) * d * 0.5f), new Vector2(0, 0));
                    int p1 = b.Add(new Vector3(sx, Mathf.Sin(a1) * rise, -d * 0.5f + Mathf.Cos(a1) * d * 0.5f), new Vector2(0, 0));
                    if (sx < 0) b.Tri(c, p0, p1); else b.Tri(c, p1, p0);
                }
            }
            return b.Build("ChestLid", true, true);
        }

        /// <summary>
        /// Hull of a sambuk-style pearling dhow: raked bow, transom stern, rising sheer.
        /// <paramref name="breakFrom"/>..<paramref name="breakTo"/> (0..1 along length) leaves a hole on the port side for the wreck.
        /// </summary>
        public static Mesh DhowHull(float length, float beam, float depth, float breakFrom = -1f, float breakTo = -1f, int sections = 48, int around = 96)
        {
            var b = new Builder();
            const int strakes = 16;
            for (int s = 0; s <= sections; s++)
            {
                float t = s / (float)sections;               // 0 stern .. 1 bow
                float halfBeam = beam * 0.5f * Mathf.Pow(Mathf.Max(0.04f, Mathf.Sin(Mathf.Lerp(0.25f, 0.97f, t) * Mathf.PI)), 0.7f);
                float sheer = depth + Mathf.Pow(t, 3f) * depth * 0.9f + (1 - t) * depth * 0.25f;
                float keel = -Mathf.Lerp(0.2f, 0f, Mathf.Pow(t, 4f)) * depth;
                float z = (t - 0.5f) * length + Mathf.Pow(t, 4f) * length * 0.12f; // raked bow
                for (int i = 0; i <= around; i++)
                {
                    float a = i / (float)around;              // 0 port deck edge .. 1 starboard deck edge
                    float ang = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, a);
                    float x = Mathf.Sin(ang) * halfBeam;
                    float yN = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang)), 0.6f);
                    float y = Mathf.Lerp(sheer, keel, yN);
                    // Stepped strakes: each plank stands slightly proud of the one above it.
                    float plank = Mathf.Repeat(a * strakes, 1f);
                    var outward = new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang) * 0.6f).normalized;
                    float step = 0.016f * plank * Mathf.Clamp01(halfBeam * 3f);
                    x += outward.x * step;
                    y += outward.y * step;
                    // Planks run along the hull: texture rows (6 per tile) map one-to-one onto strakes.
                    b.Add(new Vector3(x, y, z), new Vector2(t * length * 0.35f, a * strakes / 6f));
                }
            }
            int row = around + 1;
            for (int s = 0; s < sections; s++)
            for (int i = 0; i < around; i++)
            {
                float t = (s + 0.5f) / sections;
                bool hole = breakFrom >= 0 && t > breakFrom && t < breakTo && i < around / 2 - 1 && i > 1;
                if (hole) continue;
                int a = s * row + i;
                b.Quad(a, a + 1, a + row + 1, a + row);
            }
            // Transom
            int baseIdx = b.v.Count;
            var center = Vector3.zero;
            for (int i = 0; i <= around; i++) center += b.v[i];
            center /= row;
            int ci = b.Add(center, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < around; i++) b.Tri(ci, i, i + 1);
            return b.Build("DhowHull", true, true);
        }

        /// <summary>Robe-and-head silhouette for the guide spirit (about 1.75 m tall).</summary>
        public static Mesh GuideBody()
        {
            var robe = new[]
            {
                new Vector2(0.001f, 0f), new Vector2(0.34f, 0.0f), new Vector2(0.30f, 0.35f), new Vector2(0.25f, 0.8f),
                new Vector2(0.23f, 1.15f), new Vector2(0.25f, 1.35f), new Vector2(0.17f, 1.45f), new Vector2(0.07f, 1.5f),
                new Vector2(0.001f, 1.52f)
            };
            var b = new Builder();
            b.Append(Lathe(robe, 24), Matrix4x4.identity);
            b.Append(Sphere(0.105f, 16, 10, null, new Vector3(0.95f, 1.1f, 1f)), Matrix4x4.Translate(new Vector3(0, 1.62f, 0)));
            // Ghutra (head cloth) draping to the shoulders
            var cloth = new[]
            {
                new Vector2(0.001f, 1.76f), new Vector2(0.11f, 1.73f), new Vector2(0.135f, 1.62f), new Vector2(0.16f, 1.48f), new Vector2(0.2f, 1.36f)
            };
            b.Append(Lathe(cloth, 20), Matrix4x4.identity);
            b.Append(Torus(0.112f, 0.012f, 20, 6), Matrix4x4.Translate(new Vector3(0, 1.7f, 0))); // agal
            return b.Build("GuideBody");
        }
    }
}
