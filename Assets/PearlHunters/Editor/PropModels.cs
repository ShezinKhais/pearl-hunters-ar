using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// The sculpted coffee set and incense burner (built in Blender by Tools/blender/coffee_set.py):
    /// dallah, finjan, seeniya tray and mabkhara. Each FBX child is named after its material slot; this
    /// class makes those materials (hand-engraved brass with a real relief normal map, decorated porcelain,
    /// an engraved tray face) and places the models.
    /// </summary>
    public static class PropModels
    {
        public const string Dir = "Assets/PearlHunters/Models/";
        public const string Dallah = Dir + "Dallah.fbx", Finjan = Dir + "Finjan.fbx", Tray = Dir + "Tray.fbx", Mabkhara = Dir + "Mabkhara.fbx", Lantern = Dir + "Lantern.fbx", Sambuk = Dir + "Sambuk.fbx";

        /// <summary>Spout tip in the dallah's local space (also exported as the "SpoutTip" node).</summary>
        public static readonly Vector3 DallahSpoutTip = new Vector3(0f, 0.302f, 0.236f);

        static Dictionary<string, Material> mats;

        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        /// <summary>Material for a part name; created (with procedural textures) on first use per build.</summary>
        public static Material For(string model, string part)
        {
            if (mats == null) BuildMaterials();
            return mats.TryGetValue(model + "/" + part, out var m) ? m : mats.TryGetValue(part, out m) ? m : null;
        }

        public static void Reset() => mats = null;

        static void BuildMaterials()
        {
            mats = new Dictionary<string, Material>();
            var engraveH = Blur(EngravingHeight(512, 128), 2);
            var engraveAlb = AssetForge.SaveTexture(Shade(engraveH, H("#D6AC55"), H("#6B4A18")), "BrassEngravingAlbedo");
            var engraveN = AssetForge.SaveTexture(NormalFromHeight(engraveH, 0.55f), "BrassEngravingNormal", linear: true, normalMap: true);
            var trayH = Blur(TrayHeight(1024), 2);
            var trayAlb = AssetForge.SaveTexture(Shade(trayH, H("#D3A94F"), H("#634515")), "TrayFaceAlbedo", wrap: TextureWrapMode.Clamp);
            var trayN = AssetForge.SaveTexture(NormalFromHeight(trayH, 0.8f), "TrayFaceNormal", linear: true, normalMap: true, wrap: TextureWrapMode.Clamp);
            var decor = AssetForge.SaveTexture(FinjanDecor(512, 256), "FinjanDecor", maxSize: 512);

            // hand-beaten brass: warm, very metallic, a little soft in its highlights
            mats["Brass"] = AssetForge.Lit("PropBrass", H("#C99D45"), null, 0.68f, 0.95f);
            mats["Copper"] = AssetForge.Lit("PropCopper", H("#B66A3A"), null, 0.62f, 0.92f);
            mats["Engraved"] = AssetForge.Lit("PropBrassEngraved", Color.white, engraveAlb, 0.6f, 0.95f, normal: engraveN, normalScale: 1f, tiling: new Vector2(8f, 1f));
            mats["Dark"] = AssetForge.Lit("PropSpoutMouth", H("#140D07"), null, 0.2f, 0.3f);
            mats["Tray/Engraved"] = AssetForge.Lit("TrayFace", Color.white, trayAlb, 0.62f, 0.95f, normal: trayN, normalScale: 1f);
            mats["Porcelain"] = AssetForge.Lit("FinjanPorcelain", H("#F5F2EA"), null, 0.88f, 0f);
            mats["Decor"] = AssetForge.Lit("FinjanDecor", Color.white, decor, 0.86f, 0f);
            mats["Wood"] = AssetForge.Lit("MabkharaWood", H("#7A4A28"), AssetDatabase.LoadAssetAtPath<Texture2D>(AssetForge.Gen + "/Textures/WoodPlanks.png"), 0.42f, tiling: new Vector2(0.5f, 0.5f));
            mats["Mirror"] = AssetForge.Lit("MabkharaMirror", H("#A9CFE0"), null, 0.97f, 0.7f);
            mats["Bowl"] = AssetForge.Lit("MabkharaBowl", H("#3F3A35"), null, 0.35f, 0.75f);
            mats["Coal"] = AssetForge.Lit("MabkharaCoal", H("#1E120C"), null, 0.2f, 0f, emission: H("#E0461A") * 0.75f);

            // lantern: amber glass lit from within, a pierced brass band that lets candlelight through, wax and flame
            mats["Lantern/Brass"] = AssetForge.Lit("LanternBrass", H("#B98A3C"), null, 0.55f, 0.9f);
            mats["Glass"] = AssetForge.Lit("LanternGlass", H("#F2B866"), null, 0.95f, 0f, emission: H("#FF9A3C") * 0.55f, doubleSided: true, alpha: 0.42f);
            var pierced = AssetForge.SaveTexture(PiercedBand(256, 64), "LanternPierced", alpha: true, maxSize: 256);
            var pm = AssetForge.Lit("LanternPierced", H("#C99A48"), pierced, 0.6f, 0.9f, emission: H("#FF9A3C") * 0.25f, doubleSided: true);
            pm.SetFloat("_AlphaClip", 1f); pm.SetFloat("_Cutoff", 0.5f);
            pm.EnableKeyword("_ALPHATEST_ON"); pm.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(pm);
            mats["Pierced"] = pm;
            mats["Wax"] = AssetForge.Lit("LanternWax", H("#F1E6CC"), null, 0.35f, 0f, emission: H("#FFB060") * 0.15f);
            mats["Flame"] = AssetForge.Lit("LanternFlame", H("#FFE6A0"), null, 0f, 0f, emission: H("#FFB040") * 3.2f);

            // sambuk: oiled teak planking, the lime-white bottom (noura), a carved transom, canvas and rope
            var planks = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetForge.Gen + "/Textures/WoodPlanks.png");
            var oldWood = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetForge.Gen + "/Textures/WoodWeathered.png") ?? planks;
            var hull = AssetForge.Lit("SambukHull", H("#B07A4C"), planks, 0.45f, tiling: new Vector2(0.35f, 0.5f));
            mats["Sambuk/Hull"] = hull;
            mats["Sambuk/Bulwark"] = AssetForge.Lit("SambukBulwark", H("#8A5A32"), planks, 0.35f, doubleSided: true, tiling: new Vector2(0.35f, 0.5f));
            mats["Sambuk/Lime"] = AssetForge.Lit("SambukLime", H("#ECE6D6"), AssetDatabase.LoadAssetAtPath<Texture2D>(AssetForge.Gen + "/Textures/Plaster.png"), 0.12f, tiling: new Vector2(0.3f, 0.3f));
            mats["Sambuk/Deck"] = AssetForge.Lit("SambukDeck", H("#C8AE8C"), oldWood, 0.25f, tiling: new Vector2(1.2f, 1.2f));   // sun-bleached teak
            mats["Sambuk/Trim"] = AssetForge.Lit("SambukTrim", H("#5A3820"), oldWood, 0.4f);
            mats["Sambuk/Stripe"] = AssetForge.Lit("SambukStripe", H("#2F6A86"), null, 0.5f);
            mats["Sambuk/Transom"] = AssetForge.Lit("SambukTransom", H("#9C6A3E"), oldWood, 0.45f, normal: engraveN, normalScale: 1.4f, tiling: new Vector2(3f, 2f));
            mats["Sambuk/Wood"] = AssetForge.Lit("SambukWood", H("#7A4E2C"), oldWood, 0.35f);
            mats["Sambuk/Spar"] = AssetForge.Lit("SambukSpar", H("#A07A50"), oldWood, 0.35f, tiling: new Vector2(1f, 6f));
            var cloth = AssetForge.SaveTexture(SailCloth(256), "SailCloth", maxSize: 256);
            mats["Sambuk/Sail"] = AssetForge.Lit("SambukSail", H("#F1E8D2"), cloth, 0.08f, doubleSided: true);
            mats["Sambuk/SailFurled"] = AssetForge.Lit("SambukSailFurled", H("#E4D8BC"), cloth, 0.08f, tiling: new Vector2(6f, 1f));
            mats["Sambuk/Rope"] = AssetForge.Lit("SambukRope", H("#B99A68"), null, 0.2f);
        }

        /// <summary>Places a model under <paramref name="parent"/>, assigns its part materials and returns the root.</summary>
        public static GameObject Place(string fbx, string model, Transform parent, Vector3 pos, Vector3? euler = null, bool isStatic = false, bool castShadows = true)
        {
            Configure(fbx, isStatic);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (src == null) { Debug.LogWarning("[PearlHunters] Missing model " + fbx); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.name = model;
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = For(model, r.gameObject.name);
                if (m != null) r.sharedMaterial = m;
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                if (isStatic) SceneKit.MakeStatic(r.gameObject);
            }
            return go;
        }

        static void Configure(string fbx, bool lightmapped)
        {
            if (!(AssetImporter.GetAtPath(fbx) is ModelImporter imp)) return;
            bool dirty = imp.materialImportMode != ModelImporterMaterialImportMode.None || imp.importAnimation
                         || imp.importCameras || imp.importLights || (lightmapped && !imp.generateSecondaryUV);
            if (!dirty) return;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            if (lightmapped) imp.generateSecondaryUV = true;
            imp.SaveAndReimport();
        }

        // ------------------------------------------------------------------ procedural engraving and decoration

        /// <summary>Tileable (in U) band of chased decoration: border lines, a tooth frieze, and a chain of diamonds
        /// with a punched dot in each, like the engraved belt of a Gulf dallah. 1 = raised metal, 0 = cut groove.</summary>
        static float[,] EngravingHeight(int w, int h)
        {
            var hgt = new float[w, h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float v = y / (float)(h - 1);
                float cell = (x % 64) / 64f;           // 8 diamonds across the texture
                float g = 0f;
                g = Mathf.Max(g, Line(Mathf.Abs(v - 0.10f), 0.018f));
                g = Mathf.Max(g, Line(Mathf.Abs(v - 0.90f), 0.018f));
                // tooth frieze just inside each border
                float tooth = Mathf.Abs(((x % 16) / 16f) - 0.5f) * 2f;
                g = Mathf.Max(g, Line(Mathf.Abs(v - (0.14f + 0.08f * (1 - tooth))), 0.012f) * (v < 0.25f ? 1 : 0));
                g = Mathf.Max(g, Line(Mathf.Abs(v - (0.86f - 0.08f * (1 - tooth))), 0.012f) * (v > 0.75f ? 1 : 0));
                // diamond chain and its inner diamond
                float d = Mathf.Abs(cell - 0.5f) / 0.5f + Mathf.Abs(v - 0.5f) / 0.30f;
                g = Mathf.Max(g, Line(Mathf.Abs(d - 1f), 0.07f));
                g = Mathf.Max(g, Line(Mathf.Abs(d - 0.55f), 0.06f));
                // punched dot at the centre and small dots between diamonds
                float dc = new Vector2((cell - 0.5f) * 64f, (v - 0.5f) * h).magnitude;
                g = Mathf.Max(g, Step(4.5f, 2.5f, dc));
                float db = new Vector2(((x % 64) - (x % 64 < 32 ? 0 : 64)), (v - 0.5f) * h).magnitude;
                g = Mathf.Max(g, Step(3.5f, 1.8f, db));
                hgt[x, y] = 1f - g;
            }
            return hgt;
        }

        /// <summary>Planar tray face: concentric bands, an eight-petal rosette, a lobed arcade band and a dotted
        /// outer ring, all chased into the brass.</summary>
        static float[,] TrayHeight(int size)
        {
            var hgt = new float[size, size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1) * 2f - 1f, v = y / (float)(size - 1) * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v), th = Mathf.Atan2(v, u);
                float g = 0f;
                foreach (float ring in new[] { 0.20f, 0.225f, 0.55f, 0.575f, 0.86f, 0.885f, 0.975f })
                    g = Mathf.Max(g, Line(Mathf.Abs(r - ring), 0.0075f));
                // rosette: eight petals inside the inner ring, with a centre boss
                float petal = 0.19f * Mathf.Pow(Mathf.Abs(Mathf.Cos(th * 4f)), 0.6f);
                if (r < 0.2f) g = Mathf.Max(g, Line(Mathf.Abs(r - petal), 0.011f));
                if (r < 0.2f) g = Mathf.Max(g, Line(Mathf.Abs(r - petal * 0.55f), 0.009f));
                g = Mathf.Max(g, Line(Mathf.Abs(r - 0.035f), 0.004f));
                // lobed arcade between the inner and middle bands
                if (r > 0.23f && r < 0.55f)
                {
                    float lobe = 0.40f + 0.11f * Mathf.Cos(th * 12f);
                    g = Mathf.Max(g, Line(Mathf.Abs(r - lobe), 0.010f));
                    float lobe2 = 0.40f - 0.11f * Mathf.Cos(th * 12f);
                    g = Mathf.Max(g, Line(Mathf.Abs(r - lobe2), 0.008f));
                }
                // leafy scroll band between the middle and outer bands
                if (r > 0.58f && r < 0.86f)
                {
                    float wave = 0.72f + 0.10f * Mathf.Sin(th * 20f);
                    g = Mathf.Max(g, Line(Mathf.Abs(r - wave), 0.010f));
                    float leaf = Mathf.Abs(Mathf.Sin(th * 40f)) * 0.06f;
                    g = Mathf.Max(g, Line(Mathf.Abs(r - (0.72f + leaf * Mathf.Sign(Mathf.Sin(th * 20f)))), 0.006f));
                }
                // punched dots round the rim band
                if (r > 0.89f && r < 0.97f)
                {
                    float a = Mathf.Repeat(th / (Mathf.PI * 2f) * 96f, 1f) - 0.5f;
                    float dd = new Vector2(a * (Mathf.PI * 2f * 0.93f / 96f), r - 0.93f).magnitude;
                    g = Mathf.Max(g, Step(0.016f, 0.009f, dd));
                }
                hgt[x, y] = 1f - g;
            }
            return hgt;
        }

        /// <summary>Porcelain finjan glaze (U round the cup, V from foot to rim): a cobalt foot line, a dotted
        /// row, a deep blue band of white five-petal flowers framed in gold, a fine gold line and a gilded rim.</summary>
        static Texture2D FinjanDecor(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat };
            Color white = H("#F6F3EB"), cobalt = H("#1F3F8C"), gold = H("#C9A24A"), pale = H("#9FB3DD");
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)(h - 1);
                Color c = white;
                if (v < 0.07f) c = cobalt;                                                     // foot line
                float rowDot = new Vector2((Mathf.Repeat(u * 32f, 1f) - 0.5f) * 3f, (v - 0.30f) * 18f).magnitude;
                if (rowDot < 0.45f) c = cobalt;                                                // dotted row
                if (v > 0.50f && v < 0.80f)
                {
                    c = cobalt;
                    float cu = (Mathf.Repeat(u * 9f, 1f) - 0.5f) * 2f, cv = (v - 0.65f) / 0.15f;
                    float rr = Mathf.Sqrt(cu * cu + cv * cv), aa = Mathf.Atan2(cv, cu);
                    float petal = 0.62f * (0.55f + 0.45f * Mathf.Cos(aa * 5f));
                    if (rr < petal) c = white;
                    if (rr < 0.16f) c = gold;                                                  // flower heart
                    float leaf = new Vector2(Mathf.Repeat(u * 9f + 0.5f, 1f) - 0.5f, (v - 0.65f) * 1.2f).magnitude;
                    if (leaf < 0.05f) c = pale;                                                // small buds between
                }
                if (Mathf.Abs(v - 0.49f) < 0.012f || Mathf.Abs(v - 0.81f) < 0.012f) c = gold; // band frame
                if (Mathf.Abs(v - 0.90f) < 0.008f) c = gold;                                   // fine line
                if (v > 0.965f) c = gold;                                                      // gilded rim
                px[y * w + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Handwoven sailcloth: a faint weave and the seams where the cloth strips were sewn together.</summary>
        static Texture2D SailCloth(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float weave = 0.96f + 0.04f * Mathf.PerlinNoise(x * 0.9f, y * 0.9f);
                float seam = (x % 64) < 2 ? 0.82f : 1f;
                float stain = 0.94f + 0.06f * Mathf.PerlinNoise(x * 0.02f + 3f, y * 0.02f);
                float v = weave * seam * stain;
                px[y * size + x] = new Color(v, v, v);
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        /// <summary>One face of the lantern's pierced band (alpha: 1 metal, 0 hole): a row of pointed arches
        /// with a little eight-point star punched above each.</summary>
        static Texture2D PiercedBand(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1), v = y / (float)(h - 1);
                float cu = (Mathf.Repeat(u * 4f, 1f) - 0.5f) * 2f;      // four arches per face, -1..1 across each
                bool hole = false;
                // pointed arch: a slot whose top closes to a point
                if (v > 0.18f && v < 0.62f)
                {
                    float half = v < 0.45f ? 0.42f : 0.42f * (0.62f - v) / 0.17f;
                    hole = Mathf.Abs(cu) < half;
                }
                // star: two overlaid squares
                float sx = cu, sy = (v - 0.80f) / 0.25f * 2f;
                float sq = Mathf.Max(Mathf.Abs(sx), Mathf.Abs(sy));
                float dm = (Mathf.Abs(sx) + Mathf.Abs(sy)) * 0.7071f;
                if (Mathf.Min(sq, dm) < 0.22f) hole = true;
                if (v < 0.08f || v > 0.95f) hole = false;                  // solid rims
                px[y * w + x] = new Color(1, 1, 1, hole ? 0f : 1f);
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        /// <summary>Box blur (wraps in X): softens the cut edges so the relief catches light like real chasing.</summary>
        static float[,] Blur(float[,] src, int passes)
        {
            int w = src.GetLength(0), h = src.GetLength(1);
            var a = src;
            for (int p = 0; p < passes; p++)
            {
                var b = new float[w, h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float sum = 0f; int n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int yy = y + dy; if (yy < 0 || yy >= h) continue;
                        for (int dx = -1; dx <= 1; dx++) { sum += a[(x + dx + w) % w, yy]; n++; }
                    }
                    b[x, y] = sum / n;
                }
                a = b;
            }
            return a;
        }

        /// <summary>GLSL-style smoothstep: 0 at <paramref name="e0"/>, 1 at <paramref name="e1"/> (either order).
        /// Unity's Mathf.SmoothStep(from, to, t) interpolates between from and to, which is not this.</summary>
        static float Step(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static float Line(float dist, float halfWidth) => Step(halfWidth, halfWidth * 0.35f, dist);

        static Texture2D Shade(float[,] hgt, Color raised, Color groove)
        {
            int w = hgt.GetLength(0), h = hgt.GetLength(1);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, true);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = Color.Lerp(groove, raised, Mathf.Pow(hgt[x, y], 1.6f));
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        static Texture2D NormalFromHeight(float[,] hgt, float strength)
        {
            int w = hgt.GetLength(0), h = hgt.GetLength(1);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, true, true);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = hgt[(x + 1) % w, y] - hgt[(x - 1 + w) % w, y];
                float dy = hgt[x, Mathf.Min(h - 1, y + 1)] - hgt[x, Mathf.Max(0, y - 1)];
                var n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                px[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }
    }
}
