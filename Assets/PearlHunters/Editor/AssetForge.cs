using System;
using System.IO;
using PearlHunters.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PearlHunters.EditorTools
{
    /// <summary>Creates and saves the generated textures, materials and meshes under Assets/PearlHunters/Generated.</summary>
    public static class AssetForge
    {
        public const string Root = "Assets/PearlHunters";
        public const string Gen = Root + "/Generated";

        public static void EnsureDir(string p)
        {
            p = p.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(p)) return;
            var parent = Path.GetDirectoryName(p)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureDir(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(p));
        }

        public static T Save<T>(T obj, string path) where T : UnityEngine.Object
        {
            EnsureDir(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(obj, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(obj, path);
            return obj;
        }

        public static Mesh SaveMesh(Mesh m, string name)
        {
            m.name = name;
            // Baked lighting needs a second, non-overlapping UV set; procedural meshes only have tiling UVs.
            try
            {
                Unwrapping.GenerateSecondaryUVSet(m);
            }
            catch (Exception e) { Debug.LogWarning($"[PearlHunters] Lightmap UVs failed for {name}: {e.Message}"); }
            return Save(m, $"{Gen}/Meshes/{name}.asset");
        }

        /// <summary>A woven basket (dayeen): a bellied, open body with real wall thickness (outside and inside), a
        /// rolled rim and a rope lashing round the neck, so it reads as a basket from every angle.</summary>
        static Mesh Basket()
        {
            var b = new ProcMesh.Builder();
            b.Append(ProcMesh.Lathe(new[] {
                new Vector2(0.001f, 0f), new Vector2(0.13f, 0.005f), new Vector2(0.17f, 0.04f), new Vector2(0.2f, 0.13f),
                new Vector2(0.2f, 0.2f), new Vector2(0.18f, 0.28f), new Vector2(0.17f, 0.32f),
                // back down the inside, a little thinner, so the open top shows a woven interior
                new Vector2(0.158f, 0.318f), new Vector2(0.168f, 0.28f), new Vector2(0.188f, 0.2f), new Vector2(0.188f, 0.13f),
                new Vector2(0.158f, 0.045f), new Vector2(0.12f, 0.018f), new Vector2(0.001f, 0.014f) }, 24, "Basket"), Matrix4x4.identity);
            b.Append(ProcMesh.Torus(0.166f, 0.012f, 24, 5), Matrix4x4.Translate(new Vector3(0, 0.322f, 0)));   // rolled rim
            b.Append(ProcMesh.Torus(0.182f, 0.006f, 24, 4), Matrix4x4.Translate(new Vector3(0, 0.27f, 0)));    // lashing
            return b.Build("Dayeen");
        }

        public static Texture2D SaveTexture(Texture2D tex, string name, bool alpha = false, bool linear = false,
            int maxSize = 1024, TextureWrapMode wrap = TextureWrapMode.Repeat, bool normalMap = false)
        {
            var dir = $"{Gen}/Textures";
            EnsureDir(dir);
            var path = $"{dir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !linear;
            imp.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = alpha;
            imp.wrapMode = wrap;
            imp.maxTextureSize = maxSize;
            imp.mipmapEnabled = true;
            imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = Mathf.Min(maxSize, 1024),
                format = TextureImporterFormat.ASTC_6x6
            });
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ materials

        static Shader LitShader => Shader.Find("Universal Render Pipeline/Lit");
        static Shader ParticleShader => Shader.Find("Universal Render Pipeline/Particles/Unlit");

        static void Keywords(Material m)
        {
            try { UnityEditor.BaseShaderGUI.SetMaterialKeywords(m); }
            catch (Exception e) { Debug.LogWarning($"[PearlHunters] Keyword setup failed on {m.name}: {e.Message}"); }
        }

        public static Material Lit(string name, Color color, Texture2D tex = null, float smooth = 0.3f, float metal = 0f,
            Color? emission = null, bool emissive = false, bool doubleSided = false, float alpha = 1f, Vector2? tiling = null,
            Texture2D normal = null, float normalScale = 1f)
        {
            var m = new Material(LitShader) { name = name };
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", normalScale);
                if (tiling.HasValue) m.SetTextureScale("_BumpMap", tiling.Value);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetColor("_BaseColor", new Color(color.r, color.g, color.b, alpha));
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
            }
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emissive || emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission ?? Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (doubleSided) m.SetFloat("_Cull", (float)CullMode.Off);
            if (alpha < 0.999f)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
            }
            m.enableInstancing = true;
            Keywords(m);
            if (emissive || emission.HasValue) m.EnableKeyword("_EMISSION");
            if (normal != null) m.EnableKeyword("_NORMALMAP");
            return Save(m, $"{Gen}/Materials/{name}.mat");
        }

        /// <summary>Alpha-cutout hair (beard shells, brows, lashes): no sorting, cheap on the Quest.</summary>
        public static Material HairCutout(Material m, float cutoff)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", cutoff);
            m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest;
            m.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Unlit particle-style material. blend: 0 alpha, 2 additive.</summary>
        public static Material Fx(string name, Texture2D tex, Color color, int blend = 2, int queueOffset = 0, bool doubleSided = true)
        {
            var m = new Material(ParticleShader) { name = name };
            m.SetColor("_BaseColor", color);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", blend);
            if (doubleSided) m.SetFloat("_Cull", (float)CullMode.Off);
            Keywords(m);
            m.renderQueue = (int)RenderQueue.Transparent + queueOffset;
            m.enableInstancing = true;
            return Save(m, $"{Gen}/Materials/{name}.mat");
        }

        // ------------------------------------------------------------------ catalogue

        public class Library
        {
            public Texture2D sand, wood, woodOld, sadu, plaster, parchment, parchmentFull, caustics, glow, swirl, shaft, vignette, rock;
            public Material sandMat, woodMat, woodOldMat, saduMat, plasterMat, ceilingMat, rockMat, mapMat, mapFullMat,
                shellMat, nacreMat, keyMat, goldMat, pearlMat, chestWoodMat, guideMat, cushionMat, brassMat, glassGlowMat,
                coralOrange, coralPink, coralPurple, coralYellow, kelpMat, barnacleMat, sailMat,
                palmMat, windowViewMat, fanPurple, fanPink, brainGold, brainOrange, turtleShellMat, turtleSkinMat, rayMat, dugongMat, seagrassMat, spongeMat, anemoneMat,
                tableCoralMat, clayMat, ironMat, mandoosWoodMat, coffeeMat, porcelainMat, smokeMat, surfaceMat, fishHammour, fishSardine, fishYellow, fishBlue, fishSilver, ropeMat,
                halo, portalSwirl, ringGlow, shaftMat, bubbleMat, sparkleMat, fadeMat, vignetteMat, beamMat, moteMat;
            public Material basketMat;
            public Mesh quad, disc, torusPortal, torusSmall, torusAnchor, keyMesh, valve, parchmentMesh, parchmentFullMesh,
                guideBody, chestBody, chestLid, hull, fish, kelp, shaftMesh, mast, plank, seabed, sphere, pearl, dallah, lantern,
                basket, cushion, stone, ropeCoil,
                turtleBody, flipperFront, flipperBack, rayBody, rayWing, dugong, tableCoral, anemone, jar, anchor, bolster,
                mandoos, mandoosBrass, mabkhara, finjan, tray, modelDhow, lateenSail,
                ribs, timbers, decking, barnacles, sail, sternCastle, rigging, splinters, chestTrim, chestLidTrim, hoardCoins, hoardPearls;
            public Material[] guideParts;   // one per ProcModels.GuidePartNames entry
            public Mesh[] rocks, branchCorals, fanCorals, brainCorals, sponges, seagrass, ridges;
            public Texture2D gulfView, palmWeave;
        }

        static Mesh RopeCoil()
        {
            var b = new ProcMesh.Builder();
            for (int i = 0; i < 4; i++)
                b.Append(ProcMesh.Torus(0.16f - i * 0.012f, 0.018f, 28, 6), Matrix4x4.Translate(new Vector3(0, i * 0.03f, 0)));
            return b.Build("RopeCoil");
        }

        public static Library BuildAll()
        {
            var L = new Library();
            try
            {
                AssetDatabase.StartAssetEditing();
                EditorUtility.DisplayProgressBar("Pearl Hunters", "Generating textures", 0.1f);
            }
            finally { AssetDatabase.StopAssetEditing(); }

            L.sand = SaveTexture(ProcTextures.Sand(1024), "Sand");
            L.wood = SaveTexture(ProcTextures.WoodPlanks(1024), "WoodPlanks");
            L.woodOld = SaveTexture(ProcTextures.WoodPlanks(1024, true), "WoodWeathered");
            L.sadu = SaveTexture(ProcTextures.Sadu(512), "SaduWeave");
            L.plaster = SaveTexture(ProcTextures.Plaster(512), "Plaster");
            L.parchment = SaveTexture(ProcTexturesExtra.UaeChart(768, 560, false), "MapPiece");
            L.parchmentFull = SaveTexture(ProcTexturesExtra.UaeChart(1024, 750, true), "PearlMap");
            L.caustics = SaveTexture(ProcTextures.Caustics(256), "Caustics", alpha: true, linear: true, maxSize: 256);
            L.glow = SaveTexture(ProcTextures.RadialGlow(128), "RadialGlow", alpha: true, maxSize: 128, wrap: TextureWrapMode.Clamp);
            L.swirl = SaveTexture(ProcTextures.Swirl(256), "PortalSwirl", alpha: true, maxSize: 256, wrap: TextureWrapMode.Clamp);
            L.shaft = SaveTexture(ProcTextures.ShaftGradient(64), "ShaftGradient", alpha: true, maxSize: 64, wrap: TextureWrapMode.Clamp);
            L.vignette = SaveTexture(ProcTextures.Vignette(256), "Vignette", alpha: true, maxSize: 256, wrap: TextureWrapMode.Clamp);
            L.rock = SaveTexture(ProcTextures.Rock(512), "Rock");
            Texture2D Nrm(Texture2D src, string n, float k)
            {
                // Imported textures are not CPU-readable; read the PNG we just wrote instead.
                var raw = new Texture2D(2, 2);
                raw.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(src)));
                return SaveTexture(ProcTexturesExtra.NormalFromAlbedo(raw, k), n + "_N", linear: true, normalMap: true);
            }
            var sandN = Nrm(L.sand, "Sand", 6f);
            var woodN = Nrm(L.wood, "WoodPlanks", 5f);
            var woodOldN = Nrm(L.woodOld, "WoodWeathered", 6f);
            var plasterN = Nrm(L.plaster, "Plaster", 4f);
            var rockN = Nrm(L.rock, "Rock", 7f);
            var saduN = Nrm(L.sadu, "SaduWeave", 2.5f);
            L.palmWeave = SaveTexture(ProcTexturesExtra.PalmWeave(512), "PalmWeave");
            var palmN = Nrm(L.palmWeave, "PalmWeave", 6f);
            L.gulfView = SaveTexture(ProcTexturesExtra.GulfView(1024, 512), "GulfView", wrap: TextureWrapMode.Clamp);
            var turtleTex = SaveTexture(ProcTexturesExtra.TurtleShell(256), "TurtleShell");
            var skinHammour = SaveTexture(ProcTexturesExtra.FishSkin("hammour"), "Fish_Hammour", wrap: TextureWrapMode.Clamp);
            var skinSnapper = SaveTexture(ProcTexturesExtra.FishSkin("snapper"), "Fish_Snapper", wrap: TextureWrapMode.Clamp);
            var skinTrevally = SaveTexture(ProcTexturesExtra.FishSkin("trevally"), "Fish_Trevally", wrap: TextureWrapMode.Clamp);
            var skinSardine = SaveTexture(ProcTexturesExtra.FishSkin("sardine"), "Fish_Sardine", wrap: TextureWrapMode.Clamp);

            EditorUtility.DisplayProgressBar("Pearl Hunters", "Creating materials", 0.4f);
            Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
            L.sandMat = Lit("Sand", Color.white, L.sand, 0.12f, tiling: new Vector2(1, 1), normal: sandN, normalScale: 0.8f);
            L.woodMat = Lit("WoodFloor", Color.white, L.wood, 0.4f, tiling: new Vector2(3, 3), normal: woodN, normalScale: 0.7f);
            L.woodOldMat = Lit("WreckWood", Color.white, L.woodOld, 0.15f, doubleSided: true, tiling: new Vector2(1, 1), normal: woodOldN, normalScale: 1.2f);
            L.saduMat = Lit("SaduRug", Color.white, L.sadu, 0.1f);
            L.plasterMat = Lit("Plaster", Color.white, L.plaster, 0.1f, tiling: new Vector2(2, 2), normal: plasterN, normalScale: 0.6f);
            L.ceilingMat = Lit("Ceiling", H("#B9A888"), L.plaster, 0.05f, normal: plasterN);
            L.rockMat = Lit("Rock", Color.white, L.rock, 0.25f, normal: rockN, normalScale: 1.2f);
            // These meshes are built two-sided (separate back faces); a Cull Off material on top
            // draws each face twice at the same depth and z-fights into stripes.
            L.mapMat = Lit("MapPiece", Color.white, L.parchment, 0.2f, emissive: true);
            L.mapFullMat = Lit("PearlMap", Color.white, L.parchmentFull, 0.2f, emissive: true);
            L.shellMat = Lit("OysterShell", H("#8C7B6B"), null, 0.35f, emissive: true);
            L.nacreMat = Lit("Nacre", H("#E9E4EE"), null, 0.9f, emissive: true);
            L.keyMat = Lit("BrassKey", H("#C9A04A"), null, 0.75f, 0.9f, emissive: true);
            L.goldMat = Lit("Gold", H("#D9A441"), null, 0.8f, 1f, emissive: true);
            L.pearlMat = Lit("Pearl", H("#F7F3EC"), null, 0.95f, 0f, emission: H("#FFF6E0") * 0.6f);
            L.chestWoodMat = Lit("ChestWood", H("#6B4426"), L.wood, 0.3f, emissive: true, tiling: new Vector2(1, 1), normal: woodN);
            L.guideMat = Lit("GuideSpirit", H("#4FA9BC"), null, 0.7f, 0f, emission: H("#164E58"), alpha: 0.38f);
            // Guide: solid, readable cloth colours; GlowVisual adds a soft spirit tint through emission.
            L.guideParts = new[]
            {
                Lit("Guide_Kandura", H("#EFE9DC"), null, 0.25f, emissive: true),
                Lit("Guide_Bisht", H("#3A2618"), null, 0.3f, emissive: true),   // mesh is already two-sided
                Lit("Guide_Zari", H("#C99A3E"), null, 0.7f, 0.85f, emissive: true),
                Lit("Guide_Skin", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PearlHunters/Models/BuSaeed_Skin.png"), 0.38f),   // painted in busaeed.py
                HairCutout(Lit("Guide_Beard", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PearlHunters/Models/BuSaeed_Beard.png"), 0.1f, doubleSided: true), 0.45f),   // hair shells
                Lit("Guide_Ghutra", H("#F6F3EC"), null, 0.2f, emissive: true),
                Lit("Guide_Agal", H("#161311"), null, 0.35f, emissive: true),
                Lit("Guide_Sandals", H("#5B3A22"), null, 0.3f, emissive: true),
            };
            L.cushionMat = Lit("MajlisCushion", Color.white, L.sadu, 0.15f, normal: saduN, normalScale: 0.6f, tiling: new Vector2(1.5f, 1.5f));
            L.brassMat = Lit("Brass", H("#B8913F"), null, 0.7f, 0.9f);
            L.glassGlowMat = Lit("LanternGlow", H("#FFD08A"), null, 0.5f, 0f, emission: H("#FFB347") * 0.7f);
            var branchTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PearlHunters/Models/Reef/BranchCoral.png");   // darker base, pale polyp-dotted tips
            L.coralOrange = Lit("CoralOrange", H("#E8743B"), branchTex, 0.3f);
            L.coralPink = Lit("CoralPink", H("#E36D9B"), branchTex, 0.3f, doubleSided: true);
            L.coralPurple = Lit("CoralPurple", H("#8E66D6"), branchTex, 0.3f, doubleSided: true);
            L.coralYellow = Lit("CoralYellow", H("#D8B23C"), branchTex, 0.35f);
            L.kelpMat = WildlifeModels.SwimMat("Swim_Kelp", null, H("#5FA34E"), 0.35f, 0f, 4, 0.16f, 0.9f, 0f, 0.15f, 2.0f);   // sways in the current
            L.fishYellow = Lit("FishYellow", Color.white, skinSnapper, 0.65f, 0.1f);
            L.fishBlue = Lit("FishBlue", Color.white, skinTrevally, 0.75f, 0.3f);
            L.fishSilver = Lit("FishSilver", Color.white, skinTrevally, 0.85f, 0.5f);
            L.fishHammour = Lit("FishHammour", Color.white, skinHammour, 0.5f);
            L.fishSardine = Lit("FishSardine", Color.white, skinSardine, 0.9f, 0.6f);
            L.ropeMat = Lit("Rope", H("#A88B5A"), null, 0.1f);
            L.basketMat = Lit("BasketWeave", Color.white, SaveTexture(ProcTextures.Weave(512), "BasketWeave"), 0.12f, doubleSided: true, tiling: new Vector2(3f, 1f));
            L.barnacleMat = Lit("Barnacle", H("#CFC8B6"), L.rock, 0.15f);
            L.sailMat = Lit("TornSail", H("#C9BC9A"), L.plaster, 0.05f, normal: plasterN);
            L.palmMat = Lit("PalmMatting", Color.white, L.palmWeave, 0.1f, tiling: new Vector2(3, 3), normal: palmN);
            var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "GulfWindowView" };
            unlit.SetTexture("_BaseMap", L.gulfView);
            unlit.SetColor("_BaseColor", Color.white);
            L.windowViewMat = Save(unlit, Gen + "/Materials/GulfWindowView.mat");
            L.turtleShellMat = Lit("TurtleShell", Color.white, turtleTex, 0.35f, tiling: new Vector2(2f, 2f));
            L.turtleSkinMat = Lit("TurtleSkin", H("#7C8A6A"), null, 0.35f);
            L.rayMat = Lit("Stingray", H("#5E6B6E"), L.sand, 0.4f);
            L.dugongMat = Lit("Dugong", H("#8E8B86"), L.plaster, 0.35f, normal: plasterN);
            L.seagrassMat = WildlifeModels.SwimMat("Swim_Seagrass", null, H("#6FA14A"), 0.3f, 0f, 4, 0.045f, 1.4f, 0f, 0.0f, 0.35f);
            L.spongeMat = Lit("Sponge", H("#E39A3B"), L.rock, 0.15f, doubleSided: true, normal: rockN);
            L.anemoneMat = WildlifeModels.SwimMat("Swim_Anemone", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PearlHunters/Models/Reef/Anemone.png"), Color.white, 0.5f, 0.3f, 4, 0.012f, 1.6f, 0f, 0.085f, 0.12f);   // tentacles sway
            L.tableCoralMat = Lit("TableCoral", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PearlHunters/Models/Reef/TableCoral.png"), 0.25f, doubleSided: true);
            L.clayMat = Lit("Clay", H("#B8724A"), L.plaster, 0.15f, normal: plasterN);
            L.ironMat = Lit("RustyIron", H("#5B3A2A"), L.rock, 0.35f, 0.4f, normal: rockN);
            L.mandoosWoodMat = Lit("MandoosWood", H("#5A341C"), L.wood, 0.45f, normal: woodN);
            L.coffeeMat = Lit("Gahwa", H("#7A5A2A"), null, 0.85f);
            L.porcelainMat = Lit("Porcelain", H("#F4F1EA"), null, 0.85f);
            L.smokeMat = Fx("IncenseSmoke", L.glow, new Color(0.9f, 0.9f, 0.88f, 0.18f), 0);
            L.surfaceMat = Fx("SeaSurface", L.caustics, new Color(0.55f, 0.85f, 0.95f, 0.22f), 2, -20);
            L.surfaceMat.SetTextureScale("_BaseMap", new Vector2(22f, 22f));
            var lattice = SaveTexture(ProcTexturesExtra.FanLattice(512), "FanLattice", alpha: true);
            var brainTex = SaveTexture(ProcTexturesExtra.BrainCoral(512), "BrainCoral");
            var brainN = Nrm(brainTex, "BrainCoral", 9f);
            L.brainGold = Lit("BrainCoralGold", H("#D8B23C"), brainTex, 0.3f, tiling: new Vector2(2f, 2f), normal: brainN, normalScale: 1.3f);
            L.brainOrange = Lit("BrainCoralOrange", H("#E8743B"), brainTex, 0.3f, tiling: new Vector2(2f, 2f), normal: brainN, normalScale: 1.3f);
            L.fanPurple = Lit("SeaFanPurple", H("#8E5CD0"), lattice, 0.3f, doubleSided: true);
            L.fanPink = Lit("SeaFanPink", H("#E77AA6"), lattice, 0.3f, doubleSided: true);
            foreach (var fanMat in new[] { L.fanPurple, L.fanPink })
            {
                fanMat.SetTexture("_BaseMap", lattice);
                fanMat.SetFloat("_AlphaClip", 1f);
                fanMat.SetFloat("_Cutoff", 0.5f);
                fanMat.EnableKeyword("_ALPHATEST_ON");
                fanMat.renderQueue = (int)RenderQueue.AlphaTest;
                EditorUtility.SetDirty(fanMat);
            }

            L.halo = Fx("Halo", L.glow, Color.white, 2);
            L.portalSwirl = Fx("PortalSwirl", L.swirl, new Color(0.6f, 0.95f, 1f, 1f), 2);
            L.ringGlow = Fx("RingGlow", L.glow, new Color(0.4f, 0.9f, 1f, 0.8f), 2);
            L.shaftMat = Fx("LightShaft", L.shaft, new Color(0.55f, 0.85f, 0.95f, 0.05f), 2, -10);
            L.bubbleMat = Fx("Bubble", L.glow, new Color(0.85f, 0.97f, 1f, 0.7f), 2);
            L.sparkleMat = Fx("Sparkle", L.glow, new Color(1f, 0.9f, 0.6f, 1f), 2);
            L.moteMat = Fx("MarineSnow", L.glow, new Color(0.8f, 0.95f, 1f, 0.35f), 2);
            L.beamMat = Fx("HintBeam", L.glow, Color.white, 2);
            L.fadeMat = Fx("ScreenFade", null, new Color(0, 0, 0, 0), 0, 1000);
            L.vignetteMat = Fx("Vignette", L.vignette, new Color(1, 0.5f, 0.1f, 0), 0, 999);

            EditorUtility.DisplayProgressBar("Pearl Hunters", "Generating meshes", 0.7f);
            L.quad = SaveMesh(ProcMesh.Quad(), "Quad");
            L.disc = SaveMesh(ProcMesh.Disc(0.6f), "PortalDisc");
            L.torusPortal = SaveMesh(ProcMesh.Torus(0.62f, 0.035f, 96, 16), "PortalRing");
            L.torusSmall = SaveMesh(ProcMesh.Torus(0.03f, 0.004f, 40, 10), "SocketRing");
            L.torusAnchor = SaveMesh(ProcMesh.Torus(0.5f, 0.02f, 72, 12), "AnchorRing");
            L.keyMesh = SaveMesh(ProcMesh.Key(), "Key");
            L.valve = SaveMesh(ProcMesh.OysterValve(3), "OysterValve");
            L.parchmentMesh = SaveMesh(ProcMesh.TornParchment(0.22f, 0.16f, 4), "MapPieceMesh");
            L.parchmentFullMesh = SaveMesh(ProcMesh.TornParchment(0.3f, 0.22f, 9), "PearlMapMesh");
            L.guideBody = SaveMesh(ProcModels.GuideDetailed(), "GuideBody");
            L.chestBody = SaveMesh(ProcMesh.ChestBody(0.7f, 0.38f, 0.46f), "ChestBody");
            L.chestLid = SaveMesh(ProcMesh.ChestLid(0.7f, 0.46f, 0.14f), "ChestLid");
            L.hull = SaveMesh(ProcMesh.DhowHull(ProcModels.HullLength, ProcModels.HullBeam, ProcModels.HullDepth, ProcModels.BreakFrom, ProcModels.BreakTo, 32, 64), "DhowHull");   // the wreck: smooth enough at half the triangles
            L.fish = SaveMesh(ProcMesh.Fish(), "Fish");
            L.kelp = SaveMesh(ProcMesh.Kelp(1, 2.4f), "Kelp");
            L.shaftMesh = SaveMesh(ProcMesh.LightShaft(0.6f, 2.2f, 14f), "LightShaftMesh");
            L.mast = SaveMesh(ProcMesh.Tube(0.12f, 0.08f, 7f, 16, 8), "Mast");
            L.plank = SaveMesh(ProcMesh.Box(new Vector3(0.22f, 0.04f, 1.6f)), "Plank");
            L.sphere = SaveMesh(ProcMesh.Sphere(0.5f, 24, 14), "Sphere");
            L.pearl = SaveMesh(ProcMesh.Sphere(0.045f, 14, 9), "PearlMesh");
            L.dallah = SaveMesh(ProcMesh.Lathe(new[] {
                new Vector2(0.001f, 0f), new Vector2(0.09f, 0f), new Vector2(0.1f, 0.05f), new Vector2(0.075f, 0.14f),
                new Vector2(0.04f, 0.2f), new Vector2(0.045f, 0.26f), new Vector2(0.06f, 0.3f), new Vector2(0.02f, 0.36f), new Vector2(0.001f, 0.37f) }, 48, "Dallah"), "Dallah");
            L.lantern = SaveMesh(ProcMesh.Lathe(new[] {
                new Vector2(0.001f, 0f), new Vector2(0.09f, 0f), new Vector2(0.1f, 0.04f), new Vector2(0.08f, 0.22f),
                new Vector2(0.11f, 0.26f), new Vector2(0.04f, 0.34f), new Vector2(0.015f, 0.4f), new Vector2(0.001f, 0.41f) }, 40, "Lantern"), "Lantern");
            L.basket = SaveMesh(Basket(), "Dayeen");
            L.ropeCoil = SaveMesh(RopeCoil(), "RopeCoil");
            L.turtleBody = SaveMesh(ProcCreatures.TurtleBody(), "TurtleBody");
            L.flipperFront = SaveMesh(ProcCreatures.Flipper(0.42f, 0.16f), "FlipperFront");
            L.flipperBack = SaveMesh(ProcCreatures.Flipper(0.2f, 0.12f), "FlipperBack");
            L.rayBody = SaveMesh(ProcCreatures.RayBody(), "RayBody");
            L.rayWing = SaveMesh(ProcCreatures.RayWing(), "RayWing");
            L.dugong = SaveMesh(ProcCreatures.DugongBody(), "Dugong");
            // reef models built in Blender (Tools/blender/reef.py); the procedural versions remain as a fallback
            const string Reef = "Assets/PearlHunters/Models/Reef/";
            L.tableCoral = WildlifeModels.MeshOf(Reef + "TableCoral.fbx") ?? SaveMesh(ProcCreatures.TableCoral(3), "TableCoral");
            L.anemone = WildlifeModels.MeshOf(Reef + "Anemone.fbx") ?? SaveMesh(ProcCreatures.Anemone(4), "Anemone");
            L.jar = SaveMesh(ProcProps.Jar(), "Jahla");
            L.anchor = SaveMesh(ProcProps.Anchor(), "DhowAnchor");
            L.bolster = SaveMesh(ProcProps.Bolster(), "Masnad");
            L.mandoos = SaveMesh(ProcProps.MandoosBody(), "Mandoos");
            L.mandoosBrass = SaveMesh(ProcProps.MandoosBrass(), "MandoosBrass");
            L.mabkhara = SaveMesh(ProcProps.Mabkhara(), "Mabkhara");
            L.finjan = SaveMesh(ProcProps.Finjan(), "Finjan");
            L.tray = SaveMesh(ProcProps.Tray(), "Tray");
            L.modelDhow = SaveMesh(ProcProps.ModelDhow(), "ModelDhow");
            L.lateenSail = SaveMesh(ProcProps.LateenSail(), "LateenSail");
            L.sponges = new Mesh[3];
            for (int i = 0; i < 3; i++) L.sponges[i] = SaveMesh(ProcCreatures.TubeSponges(60 + i), "TubeSponges" + i);
            L.seagrass = new Mesh[3];
            for (int i = 0; i < 3; i++) L.seagrass[i] = SaveMesh(ProcCreatures.SeagrassPatch(70 + i), "Seagrass" + i);
            L.ridges = new Mesh[3];
            for (int i = 0; i < 3; i++) L.ridges[i] = SaveMesh(ProcCreatures.Ridge(80 + i, 6f + i * 1.5f, 1.4f + i * 0.4f), "ReefRidge" + i);
            L.ribs = SaveMesh(ProcModels.Ribs(5), "DhowRibs");
            L.timbers = SaveMesh(ProcModels.Timbers(), "DhowTimbers");
            L.decking = SaveMesh(ProcModels.Decking(6), "DhowDecking");
            L.barnacles = SaveMesh(ProcModels.Barnacles(7), "Barnacles");
            L.sail = SaveMesh(ProcModels.TornSail(8), "TornSail");
            L.sternCastle = SaveMesh(ProcModels.SternCastle(9), "SternCastle");
            L.rigging = SaveMesh(ProcModels.Rigging(new Vector3(0f, 2.75f, 1.6f)), "Rigging");
            L.splinters = SaveMesh(ProcModels.Splinters(10), "Splinters");
            L.chestTrim = SaveMesh(ProcModels.ChestTrim(0.7f, 0.38f, 0.46f), "ChestTrim");
            L.chestLidTrim = SaveMesh(ProcModels.ChestLidTrim(0.7f, 0.46f, 0.14f), "ChestLidTrim");
            L.hoardCoins = SaveMesh(ProcModels.Hoard(9, out var hp), "HoardCoins");
            L.hoardPearls = SaveMesh(hp, "HoardPearls");
            L.cushion = SaveMesh(ProcMesh.RoundedBox(new Vector3(1.6f, 0.18f, 0.55f), 0.07f, 5, "Cushion"), "Cushion");
            L.stone = SaveMesh(ProcMesh.Rock(0.09f, 77), "HajarStone");
            var seabedFlat = new[] { new Vector3(0, 0, 0), new Vector3(-1.5f, 0, 5f), new Vector3(2.5f, 0, 8.5f), new Vector3(3f, 0, 9.8f) };
            L.seabed = SaveMesh(ProcMesh.Seabed(UnderwaterSceneBuilder.SeabedSize, UnderwaterSceneBuilder.SeabedRes, 0.9f, 7, seabedFlat, 2.2f), "Seabed");

            L.rocks = new Mesh[4];
            for (int i = 0; i < 4; i++) L.rocks[i] = SaveMesh(ProcMesh.Rock(0.5f, 10 + i), "Rock" + i);
            L.branchCorals = new Mesh[3];
            for (int i = 0; i < 3; i++) L.branchCorals[i] = WildlifeModels.MeshOf(Reef + "BranchCoral" + i + ".fbx") ?? SaveMesh(ProcMesh.BranchCoral(20 + i, 1f + i * 0.2f), "BranchCoral" + i);
            L.fanCorals = new Mesh[2];
            for (int i = 0; i < 2; i++) L.fanCorals[i] = SaveMesh(ProcMesh.FanCoral(30 + i, 0.8f + i * 0.2f, 0.7f + i * 0.15f), "FanCoral" + i);
            L.brainCorals = new Mesh[2];
            for (int i = 0; i < 2; i++) L.brainCorals[i] = SaveMesh(ProcMesh.BrainCoral(40 + i, 0.3f + i * 0.1f), "BrainCoral" + i);

            AssetDatabase.SaveAssets();
            EditorUtility.ClearProgressBar();
            return L;
        }
    }
}
