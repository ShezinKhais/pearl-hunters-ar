using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Gulf marine life and reef detail: green sea turtle, cownose-style stingray, dugong, table coral,
    /// tube sponges, sea anemone and seagrass meadow patches. Animated parts are separate meshes so a
    /// simple script can flap flippers and wings around their pivots.
    /// </summary>
    public static class ProcCreatures
    {
        // ------------------------------------------------------------------ turtle (faces +Z, ~0.9 m long)

        public static Mesh TurtleBody()
        {
            var b = new ProcMesh.Builder();
            // Carapace: a domed, slightly heart-shaped shell
            b.Append(ProcMesh.Sphere(0.5f, 28, 16, d => 1f + 0.06f * Mathf.Cos(d.x * 3f) - 0.05f * Mathf.Max(0, -d.z),
                new Vector3(0.62f, 0.26f, 0.9f)), Matrix4x4.identity);
            // Plastron (belly plate)
            b.Append(ProcMesh.Sphere(0.5f, 32, 12, null, new Vector3(0.55f, 0.08f, 0.8f)), Matrix4x4.Translate(new Vector3(0, -0.04f, 0)));
            // Neck and head
            b.Append(ProcMesh.Sphere(0.09f, 24, 16, null, new Vector3(0.9f, 0.75f, 1.3f)), Matrix4x4.Translate(new Vector3(0, 0.0f, 0.5f)));
            b.Append(ProcMesh.Sphere(0.06f, 16, 10, null, new Vector3(1f, 0.8f, 1.4f)), Matrix4x4.Translate(new Vector3(0, -0.01f, 0.42f)));
            // Small tail
            b.Append(ProcMesh.Sphere(0.04f, 12, 8, null, new Vector3(0.8f, 0.5f, 1.8f)), Matrix4x4.Translate(new Vector3(0, -0.02f, -0.46f)));
            return b.Build("TurtleBody");
        }

        /// <summary>Paddle-shaped flipper, pivot at the shoulder, extending along +X.</summary>
        public static Mesh Flipper(float length, float width)
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.Sphere(0.5f, 24, 12, null, new Vector3(length, 0.035f, width)), Matrix4x4.TRS(new Vector3(length * 0.5f, 0, -width * 0.15f), Quaternion.Euler(0, 18f, 0), Vector3.one));
            return b.Build("Flipper");
        }

        // ------------------------------------------------------------------ stingray (faces +Z, ~1 m span)

        public static Mesh RayBody()
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.Sphere(0.5f, 32, 16, null, new Vector3(0.36f, 0.09f, 0.62f)), Matrix4x4.identity);
            var tail = new List<Vector3>();
            for (int i = 0; i <= 12; i++) tail.Add(new Vector3(0, 0.005f * Mathf.Sin(i * 0.4f), -0.28f - i * 0.07f));
            ProcModels.TubeAlong(b, tail, 0.015f, 0.003f, 8);
            return b.Build("RayBody");
        }

        /// <summary>One pectoral wing: a thin triangle-ish lobe from the body edge (pivot) out along +X.</summary>
        public static Mesh RayWing(float span = 0.48f)
        {
            var b = new ProcMesh.Builder();
            int res = 10;
            for (int j = 0; j <= res; j++)
            for (int i = 0; i <= res; i++)
            {
                float u = i / (float)res, v = j / (float)res;                // u: out from body, v: tail..nose
                float halfChord = Mathf.Lerp(0.3f, 0.02f, Mathf.Pow(u, 0.8f));
                float z = Mathf.Lerp(-halfChord, halfChord, v) + 0.06f * u;
                float y = 0.03f * (1f - u) * Mathf.Sin(v * Mathf.PI) - 0.02f * u * u;
                b.Add(new Vector3(u * span, y, z), new Vector2(u, v));
            }
            int row = res + 1;
            for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                int a = j * row + i;
                b.Quad(a, a + row, a + row + 1, a + 1);
            }
            return b.Build("RayWing", true, true);
        }

        // ------------------------------------------------------------------ dugong (faces +Z, ~2.6 m)

        public static Mesh DugongBody()
        {
            var profile = new[]
            {
                new Vector2(0.001f, -1.15f), new Vector2(0.08f, -1.1f), new Vector2(0.16f, -0.9f), new Vector2(0.27f, -0.5f),
                new Vector2(0.33f, -0.1f), new Vector2(0.32f, 0.3f), new Vector2(0.26f, 0.7f), new Vector2(0.2f, 0.95f),
                new Vector2(0.17f, 1.12f), new Vector2(0.12f, 1.25f), new Vector2(0.001f, 1.3f)
            };
            var b = new ProcMesh.Builder();
            // Lathe around Y, then lay it along Z
            b.Append(ProcMesh.Lathe(profile, 40), Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), new Vector3(1f, 1f, 0.85f)));
            // Downturned snout
            b.Append(ProcMesh.Sphere(0.12f, 20, 14, null, new Vector3(1.1f, 0.9f, 0.8f)), Matrix4x4.Translate(new Vector3(0, -0.08f, 1.28f)));
            // Crescent tail fluke
            var fluke = new ProcMesh.Builder();
            int seg = 16;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg * 2f - 1f;
                float x = t * 0.55f;
                float z = -1.15f - 0.05f - 0.18f * (1f - t * t) + 0.12f * t * t;
                fluke.Add(new Vector3(x, 0.02f, z), new Vector2(i / (float)seg, 1));
                fluke.Add(new Vector3(x * 0.6f, -0.02f, -1.12f), new Vector2(i / (float)seg, 0));
            }
            for (int i = 0; i < seg; i++) fluke.Quad(i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1);
            b.Append(fluke.Build("Fluke", true, true), Matrix4x4.identity);
            return b.Build("DugongBody");
        }

        // ------------------------------------------------------------------ reef

        /// <summary>Acropora table coral: a wavy plate on a short stalk.</summary>
        public static Mesh TableCoral(int seed, float radius = 0.55f)
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.Tube(0.06f, 0.09f, 0.25f, 12, 2), Matrix4x4.identity);
            var plate = new ProcMesh.Builder();
            int rings = 6, seg = 24;
            int c0 = plate.Add(new Vector3(0, 0.25f, 0), new Vector2(0.5f, 0.5f));
            for (int j = 1; j <= rings; j++)
            {
                float t = j / (float)rings;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    float r = radius * t * (0.85f + 0.15f * Mathf.PerlinNoise(Mathf.Cos(a) * 2 + seed, Mathf.Sin(a) * 2));
                    float y = 0.25f + 0.04f * Mathf.Sin(a * 5f + seed) * t + 0.03f * t;
                    plate.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector2(0.5f + Mathf.Cos(a) * t * 0.5f, 0.5f + Mathf.Sin(a) * t * 0.5f));
                }
            }
            for (int i = 0; i < seg; i++) plate.Tri(c0, c0 + i + 2, c0 + i + 1);
            for (int j = 0; j < rings - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + j * (seg + 1) + i;
                plate.Quad(a, a + seg + 1, a + seg + 2, a + 1);
            }
            b.Append(plate.Build("Plate", true, true), Matrix4x4.identity);
            return b.Build("TableCoral");
        }

        /// <summary>A cluster of open-ended tube sponges.</summary>
        public static Mesh TubeSponges(int seed)
        {
            var rng = new System.Random(seed);
            var b = new ProcMesh.Builder();
            int n = 3 + rng.Next(4);
            for (int i = 0; i < n; i++)
            {
                float h = 0.25f + (float)rng.NextDouble() * 0.45f;
                float r = 0.05f + (float)rng.NextDouble() * 0.04f;
                var pos = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.25f, 0, ((float)rng.NextDouble() - 0.5f) * 0.25f);
                var rot = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 25f, 0, ((float)rng.NextDouble() - 0.5f) * 25f);
                var outer = ProcMesh.Tube(r * 0.9f, r * 1.15f, h, 10, 2, 0f, false);
                b.Append(outer, Matrix4x4.TRS(pos, rot, Vector3.one));
                // Rim and dark inner wall so the opening reads as hollow
                b.Append(ProcMesh.Torus(r * 1.08f, r * 0.12f, 12, 4), Matrix4x4.TRS(pos + rot * new Vector3(0, h, 0), rot, Vector3.one));
                b.Append(ProcMesh.Tube(r * 0.95f, r * 0.95f, h * 0.97f, 10, 1, 0f, false), Matrix4x4.TRS(pos, rot, new Vector3(-1f, 1f, 1f)));
            }
            return b.Build("TubeSponges");
        }

        /// <summary>Sea anemone: a squat column crowned with many short tentacles.</summary>
        public static Mesh Anemone(int seed)
        {
            var rng = new System.Random(seed);
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.Tube(0.09f, 0.075f, 0.1f, 20, 2), Matrix4x4.identity);
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.39996f;                  // golden angle spread
                float rr = 0.075f * Mathf.Sqrt((i + 0.5f) / 30f);
                var root = new Vector3(Mathf.Cos(a) * rr, 0.1f, Mathf.Sin(a) * rr);
                var dir = (new Vector3(Mathf.Cos(a) * 0.6f, 1f, Mathf.Sin(a) * 0.6f)).normalized;
                float len = 0.08f + (float)rng.NextDouble() * 0.05f;
                var pts = new List<Vector3>();
                for (int k = 0; k <= 4; k++)
                {
                    float t = k / 4f;
                    pts.Add(root + dir * len * t + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * len * 0.4f * t * t);
                }
                ProcModels.TubeAlong(b, pts, 0.008f, 0.004f, 4);
            }
            return b.Build("Anemone");
        }

        /// <summary>A patch of seagrass (dugong food): many thin, leaning blades. ~1.2 m across.</summary>
        public static Mesh SeagrassPatch(int seed, int blades = 80, float radius = 0.6f)
        {
            var rng = new System.Random(seed);
            var b = new ProcMesh.Builder();
            for (int i = 0; i < blades; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = radius * Mathf.Sqrt((float)rng.NextDouble());
                var root = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                float h = 0.18f + (float)rng.NextDouble() * 0.28f;
                float w = 0.008f + (float)rng.NextDouble() * 0.006f;
                float yaw = (float)rng.NextDouble() * 360f;
                var lean = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 30f, yaw, 0);
                int baseIdx = b.v.Count;
                for (int k = 0; k <= 3; k++)
                {
                    float t = k / 3f;
                    var c = root + lean * new Vector3(0, h * t, 0.04f * t * t);
                    var side = lean * Vector3.right * w * (1f - t * 0.7f);
                    var shade = new Color(0.75f + 0.25f * t, 0.75f + 0.25f * t, 0.75f + 0.25f * t, 1);
                    b.Add(c - side, new Vector2(0, t), shade);
                    b.Add(c + side, new Vector2(1, t), shade);
                }
                for (int k = 0; k < 3; k++) b.Quad(baseIdx + k * 2, baseIdx + k * 2 + 2, baseIdx + k * 2 + 3, baseIdx + k * 2 + 1);
            }
            return b.Build("Seagrass", true, false);   // SwimLit draws both faces (Cull Off): no duplicate back faces
        }

        /// <summary>Long low reef ridge rock (frames the edge of the basin).</summary>
        public static Mesh Ridge(int seed, float length = 6f, float height = 1.6f)
        {
            return ProcMesh.Sphere(0.5f, 32, 14, d =>
                    0.8f + 0.35f * Mathf.PerlinNoise(d.x * 3f + seed, d.z * 3f + d.y * 2f) + 0.12f * Mathf.PerlinNoise(d.x * 9f, d.y * 9f + seed),
                new Vector3(length, height, length * 0.3f));
        }
    }
}
