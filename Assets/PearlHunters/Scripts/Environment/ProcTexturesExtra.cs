using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Second set of procedural textures: normal maps (derived from albedo brightness so relief always
    /// matches the pattern), the UAE pearling chart, the Gulf view through the majlis window, the palm-frond
    /// ceiling weave, fish skins, turtle shell and jar clay.
    /// </summary>
    public static class ProcTexturesExtra
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static float N(float x, float y) => Mathf.PerlinNoise(x, y);

        static float Fbm(float x, float y, int oct = 4)
        {
            float s = 0, a = 0.5f, f = 1;
            for (int i = 0; i < oct; i++) { s += a * N(x * f + i * 17.3f, y * f + i * 9.1f); f *= 2; a *= 0.5f; }
            return s;
        }

        /// <summary>Tangent-space normal map from the brightness of a texture (tileable, linear).</summary>
        public static Texture2D NormalFromAlbedo(Texture2D albedo, float strength, bool invert = false)
        {
            int w = albedo.width, h = albedo.height;
            var src = albedo.GetPixels();
            var lum = new float[w * h];
            for (int i = 0; i < src.Length; i++) lum[i] = (invert ? -1f : 1f) * src[i].grayscale;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float l = lum[y * w + (x - 1 + w) % w], r = lum[y * w + (x + 1) % w];
                float d = lum[((y - 1 + h) % h) * w + x], u = lum[((y + 1) % h) * w + x];
                var n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                px[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ UAE pearling chart

        /// <summary>Approximate UAE Gulf coastline, west (Ruwais) to the Musandam tip, in chart UV (u east, v north).</summary>
        public static readonly Vector2[] Coast =
        {
            new Vector2(0.00f, 0.30f), new Vector2(0.06f, 0.33f), new Vector2(0.12f, 0.36f), new Vector2(0.20f, 0.37f),
            new Vector2(0.28f, 0.38f), new Vector2(0.36f, 0.40f), new Vector2(0.42f, 0.43f), new Vector2(0.47f, 0.45f),
            new Vector2(0.53f, 0.50f), new Vector2(0.60f, 0.56f), new Vector2(0.66f, 0.61f), new Vector2(0.70f, 0.64f),
            new Vector2(0.73f, 0.67f), new Vector2(0.76f, 0.71f), new Vector2(0.80f, 0.76f), new Vector2(0.83f, 0.81f),
            new Vector2(0.86f, 0.87f), new Vector2(0.88f, 0.93f), new Vector2(0.90f, 1.00f)
        };

        /// <summary>Labelled places on the chart (name, UV). Islands are drawn as small land blobs.</summary>
        public static readonly (string name, Vector2 uv, bool island)[] Places =
        {
            ("Abu Dhabi", new Vector2(0.42f, 0.43f), false),
            ("Dubai", new Vector2(0.66f, 0.61f), false),
            ("Sharjah", new Vector2(0.70f, 0.64f), false),
            ("Ras Al Khaimah", new Vector2(0.83f, 0.81f), false),
            ("Dalma", new Vector2(0.13f, 0.55f), true),
            ("Marawah", new Vector2(0.27f, 0.47f), true),
            ("Sir Bani Yas", new Vector2(0.18f, 0.43f), true),
        };

        /// <summary>Pearl beds (hayrat) offshore, and the golden mark where the dhow rests.</summary>
        public static readonly Vector2[] PearlBeds = { new Vector2(0.30f, 0.66f), new Vector2(0.45f, 0.72f), new Vector2(0.58f, 0.78f), new Vector2(0.22f, 0.62f) };
        public static readonly Vector2 WreckMark = new Vector2(0.40f, 0.62f);

        static float DistToCoast(Vector2 p, out bool land)
        {
            float best = 9f;
            land = false;
            for (int i = 0; i < Coast.Length - 1; i++)
            {
                var a = Coast[i]; var b = Coast[i + 1];
                var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = (p - (a + ab * t)).magnitude;
                if (d < best) best = d;
                if (p.x >= a.x && p.x <= b.x)
                {
                    float yc = Mathf.Lerp(a.y, b.y, (p.x - a.x) / Mathf.Max(0.0001f, b.x - a.x));
                    land = p.y < yc;
                }
            }
            if (p.x > Coast[Coast.Length - 1].x) land = true;
            return best;
        }

        /// <summary>Aged parchment chart of the UAE coast. <paramref name="complete"/> adds the route and wreck mark.</summary>
        public static Texture2D UaeChart(int w, int h, bool complete)
        {
            var t = new Texture2D(w, h, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp };
            var paper = Hex("#E9D8AC"); var dark = Hex("#A9884E"); var ink = Hex("#4A2E17"); var sea = Hex("#CFDCC8");
            var land = Hex("#DCC28C"); var gold = Hex("#D9A441"); var red = Hex("#8E2B1E");
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x / (float)w, y / (float)h);
                float dc = DistToCoast(p, out bool isLand);
                foreach (var pl in Places)
                    if (pl.island && (p - pl.uv).magnitude < 0.018f + 0.006f * Fbm(p.x * 40, p.y * 40)) { isLand = true; dc = 0.01f; }
                var c = isLand ? land : Color.Lerp(sea, paper, 0.45f);
                // Coastline ink and depth-hatching lines offshore
                if (dc < 0.0025f) c = ink;
                else if (!isLand && Mathf.Abs(Mathf.Repeat(dc * 60f, 1f) - 0.5f) < 0.035f && dc < 0.06f) c = Color.Lerp(c, ink, 0.35f);
                if (isLand && Fbm(p.x * 30, p.y * 30) > 0.62f) c = Color.Lerp(c, dark, 0.35f); // dunes
                // Pearl beds: dotted circles
                foreach (var b in PearlBeds)
                {
                    float d = (p - b).magnitude;
                    float ang = Mathf.Atan2(p.y - b.y, p.x - b.x);
                    if (Mathf.Abs(d - 0.03f) < 0.0025f && Mathf.Sin(ang * 14f) > 0) c = ink;
                }
                // Compass rose
                var cr = new Vector2(0.12f, 0.84f);
                var dv = p - cr;
                if (dv.magnitude < 0.07f && (Mathf.Abs(dv.x) < 0.0025f || Mathf.Abs(dv.y) < 0.0025f)) c = ink;
                if (Mathf.Abs(dv.magnitude - 0.045f) < 0.002f) c = ink;
                // Frame
                if (p.x < 0.02f || p.x > 0.98f || p.y < 0.025f || p.y > 0.975f) c = Color.Lerp(c, dark, 0.6f);
                if (complete)
                {
                    // Dotted route from Abu Dhabi out to the beds and the wreck
                    var a = Places[0].uv; var m = WreckMark;
                    var ab = m - a;
                    float tt = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    float dr = (p - (a + ab * tt)).magnitude;
                    if (dr < 0.003f && Mathf.Repeat(tt * 30f, 1f) < 0.5f) c = red;
                    float dw = (p - m).magnitude;
                    if (dw < 0.016f) c = Color.Lerp(gold, Color.white, 1f - dw / 0.016f);
                }
                // Age: stains and vignette
                float stain = Fbm(p.x * 5, p.y * 5);
                c = Color.Lerp(c, dark, Mathf.Clamp01((stain - 0.58f) * 1.4f));
                float vig = Mathf.Clamp01((new Vector2(p.x - 0.5f, p.y - 0.5f).magnitude - 0.38f) * 2.2f);
                c = Color.Lerp(c, dark, vig);
                px[y * w + x] = c;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ the Gulf through the window

        /// <summary>Late-afternoon Gulf seascape with dhows on the horizon (seen through the majlis window).</summary>
        public static Texture2D GulfView(int w = 1024, int h = 512)
        {
            var t = new Texture2D(w, h, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp };
            var skyTop = Hex("#6FA3C8"); var skyLow = Hex("#F6D7A0"); var sun = Hex("#FFF2C9");
            var seaFar = Hex("#3F8FA6"); var seaNear = Hex("#1F5F78"); var sand = Hex("#E3C98F"); var hull = Hex("#3B2A1E"); var sail = Hex("#EFE6D2");
            float horizon = 0.45f;
            var px = new Color[w * h];
            var dhows = new[] { new Vector3(0.22f, 0.035f, 1f), new Vector3(0.58f, 0.025f, 0.7f), new Vector3(0.8f, 0.045f, 1.2f) };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                Color c;
                if (v > horizon)
                {
                    float k = (v - horizon) / (1f - horizon);
                    c = Color.Lerp(skyLow, skyTop, Mathf.Pow(k, 0.7f));
                    float sd = new Vector2((u - 0.68f) * 2f, v - 0.62f).magnitude;
                    c = Color.Lerp(c, sun, Mathf.Clamp01(1f - sd * 6f));
                    c = Color.Lerp(c, Color.white, Mathf.Clamp01(Fbm(u * 6, v * 14) - 0.62f) * 0.8f); // thin clouds
                }
                else
                {
                    float k = v / horizon;
                    c = Color.Lerp(seaNear, seaFar, k);
                    float glint = Mathf.Clamp01(1f - Mathf.Abs(u - 0.68f) * 5f) * k;
                    if (N(u * 140f, v * 40f) > 0.7f) c = Color.Lerp(c, sun, glint);
                    if (v < 0.12f + 0.02f * Mathf.Sin(u * 9f)) c = Color.Lerp(sand, c, Mathf.Clamp01((v - 0.06f) * 20f));
                }
                foreach (var d in dhows)
                {
                    float s = d.z * 0.05f;
                    float lx = (u - d.x) / s, ly = (v - horizon) / s;
                    bool hullHit = ly > -0.18f && ly < 0.02f && Mathf.Abs(lx) < 1f - (-ly) * 1.5f;
                    bool sailHit = ly > 0f && ly < 1.6f && lx > -0.6f + ly * 0.25f && lx < 0.9f - ly * 0.75f;
                    if (sailHit) c = Color.Lerp(c, sail, 0.9f);
                    if (hullHit) c = hull;
                }
                px[y * w + x] = c;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>Woven palm-frond matting (arish) for the ceiling between the beams.</summary>
        public static Texture2D PalmWeave(int size = 512)
        {
            var t = new Texture2D(size, size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat };
            var a = Hex("#B99A62"); var b = Hex("#8E7244"); var gap = Hex("#4E3B22");
            int cells = 16;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size * cells, v = y / (float)size * cells;
                int cx = (int)u, cy = (int)v;
                float fu = u - cx, fv = v - cy;
                bool horiz = ((cx + cy) & 1) == 0;
                float across = horiz ? fv : fu, along = horiz ? fu : fv;
                var c = Color.Lerp(horiz ? a : b, horiz ? b : a, 0.3f + 0.4f * N(along * 3f + cx, cy * 1.7f));
                c *= 0.75f + 0.25f * Mathf.Sin(across * Mathf.PI);
                if (across < 0.06f || across > 0.94f) c = gap;
                c *= 0.92f + 0.08f * N(x * 0.5f, y * 0.5f);
                px[y * size + x] = c;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>Fish skin mapped along the body (u = tail..nose, v = around). Darker back, pale belly.</summary>
        public static Texture2D FishSkin(string kind, int w = 256, int h = 128)
        {
            var t = new Texture2D(w, h, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                float back = Mathf.Clamp01(Mathf.Sin(v * Mathf.PI * 2f));          // top half of the body
                Color c;
                switch (kind)
                {
                    case "hammour": // orange-brown grouper with dark spots
                        c = Color.Lerp(Hex("#E8C39A"), Hex("#9C5A2E"), back);
                        var cell = new Vector2(u * 18f, v * 9f);
                        var f = new Vector2(Mathf.Repeat(cell.x + Mathf.Floor(cell.y) * 0.5f, 1f) - 0.5f, Mathf.Repeat(cell.y, 1f) - 0.5f);
                        if (f.magnitude < 0.22f && u > 0.1f) c = Color.Lerp(c, Hex("#4A2412"), 0.8f);
                        break;
                    case "snapper": // yellow with a blue lateral stripe
                        c = Color.Lerp(Hex("#FFF2B8"), Hex("#E8B520"), back);
                        if (Mathf.Abs(v - 0.27f) < 0.03f || Mathf.Abs(v - 0.23f) < 0.012f) c = Hex("#3C7FD1");
                        break;
                    case "trevally": // silver with a blue-green back
                        c = Color.Lerp(Hex("#E7EEF2"), Hex("#4C7C8C"), Mathf.Pow(back, 1.5f));
                        c *= 0.9f + 0.15f * N(u * 60f, v * 10f);
                        break;
                    default: // sardine
                        c = Color.Lerp(Hex("#F2F5F7"), Hex("#2E5D7A"), Mathf.Pow(back, 2f));
                        if (Mathf.Abs(v - 0.3f) < 0.01f) c = Hex("#9FC3D6");
                        break;
                }
                if (u > 0.86f && Mathf.Abs(v - 0.22f) < 0.03f && Mathf.Abs(u - 0.92f) < 0.015f) c = Color.black; // eye
                px[y * w + x] = c;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>Gorgonian sea-fan lattice: an irregular branching net (Voronoi cell edges) with holes.</summary>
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

        /// <summary>Turtle carapace: hexagonal scutes in brown and amber.</summary>
        public static Texture2D TurtleShell(int size = 256)
        {
            var t = new Texture2D(size, size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size * 5f, v = y / (float)size * 5f;
                float row = Mathf.Floor(v);
                float uu = u + (row % 2) * 0.5f;
                var f = new Vector2(Mathf.Repeat(uu, 1f) - 0.5f, Mathf.Repeat(v, 1f) - 0.5f);
                float edge = Mathf.Max(Mathf.Abs(f.x), Mathf.Abs(f.y));
                var c = Color.Lerp(Hex("#C88A3A"), Hex("#5A3416"), Mathf.Clamp01(edge * 2.2f) * 0.8f + 0.2f * N(u * 7, v * 7));
                if (edge > 0.46f) c = Hex("#3A2410");
                px[y * size + x] = c;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }
    }
}
