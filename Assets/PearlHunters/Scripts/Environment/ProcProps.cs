using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Emirati heritage props: masnad bolster, mandoos chest, mabkhara incense burner, finjan cup,
    /// serving tray, wall shelf with a model dhow, jahla water jar and a traditional dhow anchor.
    /// </summary>
    public static class ProcProps
    {
        /// <summary>Masnad: a long cylindrical bolster cushion with rounded ends, lying along X.</summary>
        public static Mesh Bolster(float length = 1.4f, float radius = 0.11f)
        {
            var profile = new List<Vector2> { new Vector2(0.001f, -length / 2f) };
            for (int i = 0; i <= 6; i++)
            {
                float a = i / 6f * Mathf.PI * 0.5f;
                profile.Add(new Vector2(radius * Mathf.Sin(a), -length / 2f + radius * (1f - Mathf.Cos(a))));
            }
            for (int i = 6; i >= 0; i--)
            {
                float a = i / 6f * Mathf.PI * 0.5f;
                profile.Add(new Vector2(radius * Mathf.Sin(a), length / 2f - radius * (1f - Mathf.Cos(a))));
            }
            profile.Add(new Vector2(0.001f, length / 2f));
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.Lathe(profile.ToArray(), 20, "Bolster"), Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90)));
            return b.Build("Bolster");
        }

        /// <summary>Mandoos chest body (rounded box), domed lid, feet. Pivot at the bottom centre.</summary>
        public static Mesh MandoosBody(float w = 0.9f, float h = 0.45f, float d = 0.5f, bool lid = true)
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.RoundedBox(new Vector3(w, h, d), 0.02f, 8), Matrix4x4.Translate(new Vector3(0, h / 2f + 0.06f, 0)));
            if (lid) b.Append(ProcMesh.RoundedBox(new Vector3(w + 0.03f, 0.08f, d + 0.03f), 0.02f, 6), Matrix4x4.Translate(new Vector3(0, h + 0.1f, 0)));
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                b.Append(ProcMesh.Lathe(new[] { new Vector2(0.001f, 0), new Vector2(0.035f, 0), new Vector2(0.025f, 0.03f), new Vector2(0.04f, 0.06f), new Vector2(0.001f, 0.06f) }, 16),
                    Matrix4x4.Translate(new Vector3(sx * (w / 2f - 0.05f), 0, sz * (d / 2f - 0.05f))));
            return b.Build("Mandoos");
        }

        /// <summary>The mandoos body as a real open box: floor, four walls and the four turned feet, so there is depth
        /// inside for the keepsakes (the old body was solid and they lay on its top). Inner floor at y = 0.10.</summary>
        public static Mesh MandoosHollowBody(float w = 0.9f, float h = 0.45f, float d = 0.5f, float wall = 0.035f)
        {
            var b = new ProcMesh.Builder();
            float y0 = 0.06f, mid = y0 + h / 2f;
            b.Append(ProcMesh.RoundedBox(new Vector3(w, 0.04f, d), 0.012f, 3), Matrix4x4.Translate(new Vector3(0, y0 + 0.02f, 0)));
            foreach (var sz in new[] { -1f, 1f })
                b.Append(ProcMesh.RoundedBox(new Vector3(w, h, wall), 0.012f, 4), Matrix4x4.Translate(new Vector3(0, mid, sz * (d - wall) / 2f)));
            foreach (var sx in new[] { -1f, 1f })
                b.Append(ProcMesh.RoundedBox(new Vector3(wall, h, d - 2f * wall + 0.004f), 0.012f, 4), Matrix4x4.Translate(new Vector3(sx * (w - wall) / 2f, mid, 0)));
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                b.Append(ProcMesh.Lathe(new[] { new Vector2(0.001f, 0), new Vector2(0.035f, 0), new Vector2(0.025f, 0.03f), new Vector2(0.04f, 0.06f), new Vector2(0.001f, 0.06f) }, 16),
                    Matrix4x4.Translate(new Vector3(sx * (w / 2f - 0.05f), 0, sz * (d / 2f - 0.05f))));
            return b.Build("MandoosHollow");
        }

        /// <summary>Red velvet lining for the inside of the hollow mandoos: the floor and the four inner walls.</summary>
        public static Mesh MandoosLining(float w = 0.9f, float h = 0.45f, float d = 0.5f, float wall = 0.035f)
        {
            var b = new ProcMesh.Builder();
            float iw = w - 2f * wall - 0.004f, id = d - 2f * wall - 0.004f, ih = h - 0.08f, t = 0.004f;
            float floorY = 0.10f;
            b.Append(ProcMesh.Box(new Vector3(iw, t, id)), Matrix4x4.Translate(new Vector3(0, floorY + t / 2f, 0)));
            foreach (var sz in new[] { -1f, 1f })
                b.Append(ProcMesh.Box(new Vector3(iw, ih, t)), Matrix4x4.Translate(new Vector3(0, floorY + ih / 2f, sz * (id - t) / 2f)));
            foreach (var sx in new[] { -1f, 1f })
                b.Append(ProcMesh.Box(new Vector3(t, ih, id)), Matrix4x4.Translate(new Vector3(sx * (iw - t) / 2f, floorY + ih / 2f, 0)));
            return b.Build("MandoosLining");
        }

        /// <summary>A gold necklace laid flat: a chain loop with a hanging disc pendant and a few beads.</summary>
        public static Mesh Necklace()
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.Torus(0.065f, 0.0035f, 48, 8), Matrix4x4.Scale(new Vector3(1f, 1f, 0.8f)));
            b.Append(ProcMesh.Lathe(new[] { new Vector2(0.001f, -0.002f), new Vector2(0.018f, -0.002f), new Vector2(0.018f, 0.002f), new Vector2(0.001f, 0.002f) }, 24),
                Matrix4x4.Translate(new Vector3(0, 0, -0.072f)));
            for (int i = -3; i <= 3; i++)
            {
                float a = Mathf.PI * 1.5f + i * 0.28f;
                b.Append(ProcMesh.Sphere(0.007f, 10, 6), Matrix4x4.Translate(new Vector3(Mathf.Cos(a) * 0.065f, 0, Mathf.Sin(a) * 0.052f)));
            }
            return b.Build("Necklace");
        }

        /// <summary>The mandoos lid on its own, pivoting on the back hinge (origin at the hinge line, lid toward -Z).</summary>
        public static Mesh MandoosLid(float w = 0.9f, float d = 0.5f)
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.RoundedBox(new Vector3(w + 0.03f, 0.1f, d + 0.03f), 0.02f, 6), Matrix4x4.Translate(new Vector3(0, 0.05f, -(d + 0.03f) / 2f)));
            var stud = ProcMesh.Sphere(0.008f, 6, 4);
            for (int ix = 0; ix < 9; ix++)                                   // a studded band along the lid front
                b.Append(stud, Matrix4x4.Translate(new Vector3(-w / 2f + 0.08f + ix * (w - 0.16f) / 8f, 0.05f, -(d + 0.03f) - 0.003f)));
            return b.Build("MandoosLid");
        }

        /// <summary>Brass fittings for the mandoos: studded bands, corner plates, front lock plate and rosettes.</summary>
        public static Mesh MandoosBrass(float w = 0.9f, float h = 0.45f, float d = 0.5f)
        {
            var b = new ProcMesh.Builder();
            var stud = ProcMesh.Sphere(0.008f, 6, 4);
            float front = -d / 2f - 0.004f;
            // Studded grid pattern on the front
            for (int ix = 0; ix < 13; ix++)
            for (int iy = 0; iy < 5; iy++)
            {
                if ((ix + iy) % 2 == 1) continue;
                b.Append(stud, Matrix4x4.Translate(new Vector3(-w / 2f + 0.06f + ix * (w - 0.12f) / 12f, 0.12f + iy * (h - 0.12f) / 4f, front)));
            }
            // Bands
            foreach (var y in new[] { 0.1f, h + 0.03f })
                b.Append(ProcMesh.Box(new Vector3(w + 0.01f, 0.025f, 0.006f)), Matrix4x4.Translate(new Vector3(0, y, front)));
            // Rosettes (rings) and central lock plate
            foreach (var x in new[] { -w * 0.3f, w * 0.3f })
                b.Append(ProcMesh.Torus(0.05f, 0.006f, 20, 5), Matrix4x4.TRS(new Vector3(x, h * 0.55f + 0.06f, front), Quaternion.Euler(90, 0, 0), Vector3.one));
            b.Append(ProcMesh.RoundedBox(new Vector3(0.12f, 0.16f, 0.01f), 0.004f, 4), Matrix4x4.Translate(new Vector3(0, h * 0.55f + 0.06f, front)));
            // Corner plates
            foreach (var sx in new[] { -1f, 1f })
            foreach (var y in new[] { 0.1f, h })
                b.Append(ProcMesh.Box(new Vector3(0.07f, 0.07f, 0.006f)), Matrix4x4.Translate(new Vector3(sx * (w / 2f - 0.035f), y, front)));
            return b.Build("MandoosBrass");
        }

        /// <summary>Mabkhara (incense burner): stepped square base and a flared bowl. ~0.3 m tall.</summary>
        public static Mesh Mabkhara()
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.RoundedBox(new Vector3(0.16f, 0.05f, 0.16f), 0.008f, 4), Matrix4x4.Translate(new Vector3(0, 0.025f, 0)));
            b.Append(ProcMesh.RoundedBox(new Vector3(0.12f, 0.12f, 0.12f), 0.008f, 4), Matrix4x4.Translate(new Vector3(0, 0.11f, 0)));
            b.Append(ProcMesh.RoundedBox(new Vector3(0.15f, 0.03f, 0.15f), 0.006f, 4), Matrix4x4.Translate(new Vector3(0, 0.185f, 0)));
            b.Append(ProcMesh.Lathe(new[] { new Vector2(0.001f, 0.2f), new Vector2(0.05f, 0.2f), new Vector2(0.075f, 0.26f), new Vector2(0.085f, 0.29f),
                new Vector2(0.075f, 0.29f), new Vector2(0.06f, 0.27f), new Vector2(0.001f, 0.27f) }, 40), Matrix4x4.identity);
            return b.Build("Mabkhara");
        }

        /// <summary>Finjan: a small handleless coffee cup. ~5 cm tall.</summary>
        public static Mesh Finjan()
        {
            return ProcMesh.Lathe(new[] { new Vector2(0.001f, 0f), new Vector2(0.018f, 0f), new Vector2(0.02f, 0.004f), new Vector2(0.03f, 0.045f),
                new Vector2(0.032f, 0.05f), new Vector2(0.028f, 0.05f), new Vector2(0.026f, 0.044f), new Vector2(0.016f, 0.006f), new Vector2(0.001f, 0.006f) }, 40, "Finjan");
        }

        /// <summary>Round serving tray (seeni) with a raised rim.</summary>
        public static Mesh Tray(float r = 0.28f)
        {
            return ProcMesh.Lathe(new[] { new Vector2(0.001f, 0f), new Vector2(r - 0.02f, 0f), new Vector2(r, 0.02f), new Vector2(r + 0.01f, 0.03f),
                new Vector2(r - 0.005f, 0.03f), new Vector2(r - 0.02f, 0.008f), new Vector2(0.001f, 0.008f) }, 64, "Tray");
        }

        /// <summary>Model sambuk on a stand: scaled hull, mast and a lateen sail (separate sail mesh).</summary>
        public static Mesh ModelDhow()
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.DhowHull(ProcModels.HullLength, ProcModels.HullBeam, ProcModels.HullDepth, -1f, -1f, 18, 32), Matrix4x4.Scale(Vector3.one * 0.06f));
            b.Append(ProcMesh.Tube(0.006f, 0.004f, 0.42f, 10, 2), Matrix4x4.TRS(new Vector3(0, 0.08f, 0.04f), Quaternion.Euler(-6, 0, 0), Vector3.one));
            b.Append(ProcMesh.Tube(0.004f, 0.003f, 0.5f, 8, 2), Matrix4x4.TRS(new Vector3(0, 0.44f, -0.18f), Quaternion.Euler(62, 0, 0), Vector3.one));
            b.Append(ProcMesh.RoundedBox(new Vector3(0.12f, 0.03f, 0.3f), 0.008f, 4), Matrix4x4.Translate(new Vector3(0, -0.06f, 0)));
            return b.Build("ModelDhow");
        }

        public static Mesh LateenSail()
        {
            var b = new ProcMesh.Builder();
            var top = new Vector3(0, 0.66f, 0.22f); var back = new Vector3(0, 0.22f, -0.38f); var foot = new Vector3(0, 0.12f, 0.12f);
            int res = 8;
            for (int j = 0; j <= res; j++)
            for (int i = 0; i <= res - j; i++)
            {
                float u = i / (float)res, v = j / (float)res;
                var p = foot + (back - foot) * u + (top - foot) * v;
                p.x = 0.04f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin((1 - v) * Mathf.PI * 0.5f); // billow
                b.Add(p, new Vector2(u, v));
            }
            int idx(int i, int j) { int k = 0; for (int jj = 0; jj < j; jj++) k += res - jj + 1; return k + i; }
            for (int j = 0; j < res; j++)
            for (int i = 0; i < res - j; i++)
            {
                b.Tri(idx(i, j), idx(i + 1, j), idx(i, j + 1));
                if (i < res - j - 1) b.Tri(idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1));
            }
            return b.Build("LateenSail", true, true);
        }

        /// <summary>Jahla: a clay water jar with a narrow neck and small handles.</summary>
        public static Mesh Jar()
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.Lathe(new[] { new Vector2(0.001f, 0f), new Vector2(0.08f, 0f), new Vector2(0.15f, 0.08f), new Vector2(0.19f, 0.2f),
                new Vector2(0.17f, 0.33f), new Vector2(0.09f, 0.42f), new Vector2(0.065f, 0.47f), new Vector2(0.08f, 0.5f), new Vector2(0.06f, 0.5f),
                new Vector2(0.05f, 0.46f), new Vector2(0.001f, 0.45f) }, 48, "Jar"), Matrix4x4.identity);
            foreach (var s in new[] { -1f, 1f })
                b.Append(ProcMesh.Torus(0.035f, 0.009f, 20, 6), Matrix4x4.TRS(new Vector3(s * 0.14f, 0.36f, 0), Quaternion.Euler(90, 0, 90), new Vector3(1f, 1f, 0.7f)));
            return b.Build("Jar");
        }

        /// <summary>Four-armed grapnel anchor of the kind carried on pearling dhows, with its ring. ~0.9 m.</summary>
        public static Mesh Anchor()
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.Tube(0.03f, 0.026f, 0.85f, 12, 4), Matrix4x4.identity);
            b.Append(ProcMesh.Torus(0.08f, 0.018f, 28, 8), Matrix4x4.TRS(new Vector3(0, 0.92f, 0), Quaternion.Euler(90, 0, 0), Vector3.one));
            for (int k = 0; k < 4; k++)
            {
                var rot = Quaternion.Euler(0, k * 90f, 0);
                var arm = new List<Vector3>();
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f;
                    arm.Add(rot * new Vector3(0.32f * Mathf.Sin(t * Mathf.PI * 0.55f), 0.32f * (1f - Mathf.Cos(t * Mathf.PI * 0.55f)) + 0.02f, 0));
                }
                ProcModels.TubeAlong(b, arm, 0.026f, 0.012f, 10);
            }
            return b.Build("Anchor");
        }
    }
}
