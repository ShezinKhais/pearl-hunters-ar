using PearlHunters.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static PearlHunters.EditorTools.SceneKit;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// The real view through the majlis window: an opening in the north wall looking out over a sand
    /// beach to the Gulf at golden hour. Everything is actual 3D at true distance (sky dome, sea, beach,
    /// dhows at anchor), so the view shifts with the player's head like a window, not a picture.
    /// Outside objects live on the "Outside" layer, lit by their own low sun that never enters the room.
    /// </summary>
    public static class WindowView
    {
        public const float Width = 1.3f, Height = 0.75f, CenterY = 1.62f;
        public const float SeaLevel = -1.6f;           // the house stands on a low rise above the shore
        public const float SunElevation = 13f;         // degrees above the horizon
        public const float SunAzimuth = 32f;           // degrees to the right of straight out, so the beach gets side light
        public const string Layer = "Outside";

        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static readonly Color Horizon = new Color(0.98f, 0.84f, 0.64f);

        /// <summary>Builds the outside world beyond a north wall whose outer face is at z = <paramref name="wallOuterZ"/>.</summary>
        public static void Build(AssetForge.Library L, Transform room, float wallOuterZ)
        {
            int layer = EnsureLayer(Layer);
            var outside = Go("Outside View", room, Vector3.zero);

            // ---- sky dome: golden-hour gradient, sun glow and thin cloud streaks, unlit and seen from inside
            var skyTex = AssetForge.SaveTexture(SkyTexture(1024, 512), "WindowSky", wrap: TextureWrapMode.Clamp);
            var skyMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "WindowSky" };
            skyMat.SetTexture("_BaseMap", skyTex);
            skyMat.SetFloat("_Cull", (float)CullMode.Front);
            // depth-write off / background queue are applied at runtime by SkyFollow (URP import resets them)
            skyMat = AssetForge.Save(skyMat, AssetForge.Gen + "/Materials/WindowSky.mat");
            var domeMesh = AssetForge.SaveMesh(ProcMesh.Sphere(1f, 64, 32), "SkyDome");
            // Small dome that follows the head: inside the fog-free range and free of parallax, like a real sky.
            var dome = Mesh("Sky Dome", outside.transform, domeMesh, skyMat, new Vector3(0, 1.6f, 0), null, Vector3.one * 12f);
            dome.gameObject.AddComponent<SkyFollow>();
            dome.allowOcclusionWhenDynamic = false;

            // ---- sea: rolling Gerstner swells with drifting ripples, sky reflection, sun glitter and whitecaps
            //      (PearlHunters/GulfWater), fading into the horizon haze through fog
            var ripple = AssetForge.SaveTexture(RippleNormal(512), "SeaRipples", linear: true, normalMap: true);
            var seaMat = new Material(Shader.Find("PearlHunters/GulfWater")) { name = "GulfSea", enableInstancing = true };
            seaMat.SetTexture("_RippleMap", ripple);
            seaMat.SetColor("_DeepColor", H("#0E4A57"));
            seaMat.SetColor("_ShallowColor", H("#2E8A8C"));
            seaMat.SetColor("_SkyColor", H("#F2D3A6"));
            seaMat.SetColor("_SkyZenith", H("#86AECB"));
            seaMat.SetVector("_SunDir", SunDirection());
            seaMat.SetColor("_SunColor", H("#FFD9A0"));
            seaMat = AssetForge.Save(seaMat, AssetForge.Gen + "/Materials/GulfSea.mat");
            var seaGrid = AssetForge.SaveMesh(ProcMesh.SeaGrid(220f, 200f, 128, 116), "GulfSeaGrid");
            var sea = Mesh("Gulf", outside.transform, seaGrid, seaMat, new Vector3(0, SeaLevel, wallOuterZ + 100f));
            // where the sloping beach meets the water (object space of the sea grid): waves calm down towards it
            seaMat.SetFloat("_ShoreZ", BeachWaterlineZ(wallOuterZ) - (wallOuterZ + 100f));
            sea.shadowCastingMode = ShadowCastingMode.Off;

            // ---- beach: sloping sand from the foot of the house down into the shallows, plus a wet edge
            var sandMat = AssetForge.Lit("BeachSand", H("#F3DDB4"), L.sand, 0.12f, tiling: new Vector2(18f, 6f));
            float beachLen = 9f, drop = 0.75f;
            float slope = Mathf.Atan2(drop, beachLen) * Mathf.Rad2Deg;
            Mesh("Beach", outside.transform, L.quad, sandMat, new Vector3(0, SeaLevel + 0.55f - drop / 2f, wallOuterZ + beachLen / 2f - 0.2f),
                new Vector3(90 + slope, 0, 0), new Vector3(60f, beachLen + 0.6f, 1f));   // falls away from the house to the sea
            // a darker band of wet sand ON the slope just above the waterline (it used to lie flat at sea level,
            // beyond the beach, where every wave poked through it)
            var wetMat = AssetForge.Lit("WetSand", H("#B79F78"), L.sand, 0.55f, tiling: new Vector2(18f, 1f));
            float wetZ = BeachWaterlineZ(wallOuterZ) - 0.9f;
            float wetY = SeaLevel + 0.55f - drop / 2f - (wetZ - (wallOuterZ + beachLen / 2f - 0.2f)) * Mathf.Tan(slope * Mathf.Deg2Rad) + 0.006f;
            Mesh("Wet Sand", outside.transform, L.quad, wetMat, new Vector3(0, wetY, wetZ), new Vector3(90 + slope, 0, 0), new Vector3(60f, 1.8f, 1f));
            // the house's own wall seen when leaning out: a plaster plinth along the shore side
            Mesh("House Plinth", outside.transform, L.quad, L.plasterMat, new Vector3(0, SeaLevel + 0.7f, wallOuterZ + 0.001f), new Vector3(0, 180, 0), new Vector3(12f, 1.8f, 1f));

            // ---- dhows riding at anchor, near to far, so depth reads clearly
            var dhows = new[]
            {
                (new Vector3(-7f, SeaLevel, wallOuterZ + 22f), 70f, 9f),
                (new Vector3(-15f, SeaLevel, wallOuterZ + 44f), -40f, 11f),      // kept clear of the sailing route
                (new Vector3(-24f, SeaLevel, wallOuterZ + 64f), 15f, 12f),
                (new Vector3(30f, SeaLevel, wallOuterZ + 86f), 100f, 12f),
            };
            int n = 0;
            foreach (var (pos, yaw, scale) in dhows)
            {
                var d = Go("Dhow " + (++n), outside.transform, pos, new Vector3(0, yaw, 0), Vector3.one * scale);
                Mesh("Hull", d.transform, L.modelDhow, L.chestWoodMat);
                Mesh("Sail", d.transform, L.lateenSail, L.sailMat);
                var bob = d.AddComponent<AmbientMotion>();
                bob.mode = AmbientMotion.Mode.Sway; bob.amount = 1.6f; bob.speed = 0.25f + n * 0.04f;
            }

            Dress(L, outside.transform, wallOuterZ, beachLen, drop);

            // ---- its own low golden sun (outside layer only) and horizon haze
            var sun = Go("Window Sun", outside.transform, Vector3.zero).AddComponent<Light>();
            sun.transform.rotation = Quaternion.LookRotation(-SunDirection());
            sun.type = LightType.Directional;
            sun.color = H("#FFD39A");
            sun.intensity = 1.8f;
            sun.shadows = LightShadows.None;
            sun.lightmapBakeType = LightmapBakeType.Realtime;
            sun.cullingMask = 1 << layer;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Horizon;
            RenderSettings.fogStartDistance = 20f;   // the room is only 5 m across: no haze indoors
            RenderSettings.fogEndDistance = 104f;

            ToOutside(outside);
        }

        /// <summary>Moves a hierarchy onto the Outside layer: lit by the window sun only, out of the room's lightmaps.</summary>
        public static void ToOutside(GameObject root)
        {
            int layer = EnsureLayer(Layer);
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = layer;
                // out of the room's lightmaps, but batched if nothing moves it (palms sway, boats sail, gulls fly)
                bool moves = t.GetComponentInParent<MonoBehaviour>(true) != null;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, moves ? 0 : StaticEditorFlags.BatchingStatic);
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
            }
        }

        /// <summary>Room lights should not light the outside view, and the window sun should not light the room.</summary>
        public static void ExcludeOutside(Light roomLight)
        {
            int layer = EnsureLayer(Layer);
            roomLight.cullingMask &= ~(1 << layer);
        }

        /// <summary>World z where the beach slope (see Build) goes under the sea surface.</summary>
        public static float BeachWaterlineZ(float wallOuterZ)
        {
            const float beachLen = 9f, drop = 0.75f;
            float centreZ = wallOuterZ + beachLen / 2f - 0.2f, centreAbove = 0.55f - drop / 2f;
            return centreZ + centreAbove * beachLen / drop;
        }

        /// <summary>Unit vector from the viewer toward the sun.</summary>
        public static Vector3 SunDirection()
        {
            float e = SunElevation * Mathf.Deg2Rad, a = SunAzimuth * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
        }

        static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0) return existing;
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                var p = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(p.stringValue)) continue;
                p.stringValue = name;
                tm.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
            return 0;
        }

        // ------------------------------------------------------------------ shore life

        /// <summary>Palms, a jetty, a boat pulled up on the sand, a village with wind towers across the bay,
        /// gulls and a foam line, so the view out of the window is a living Gulf shore rather than empty sea.</summary>
        static void Dress(AssetForge.Library L, Transform outside, float wallZ, float beachLen, float drop)
        {
            float beachCz = wallZ + beachLen / 2f - 0.2f, beachCy = SeaLevel + 0.55f - drop / 2f;
            float BeachY(float z) => beachCy - (z - beachCz) * (drop / beachLen);
            float shoreZ = wallZ + beachLen + 0.2f;

            var trunkMat = AssetForge.Lit("PalmTrunk", H("#C9A57A"), L.woodOld, 0.1f, tiling: new Vector2(1f, 4f));
            var frondMat = AssetForge.Lit("PalmFrond", H("#5E7F36"), null, 0.25f, doubleSided: true);
            var houseMat = AssetForge.Lit("CoastPlaster", H("#E3CFAE"), L.plaster, 0.08f, tiling: new Vector2(2f, 2f));
            var gullMat = AssetForge.Lit("Gull", H("#F2F0EA"), null, 0.3f, doubleSided: true);
            var gullTipMat = AssetForge.Lit("GullTip", H("#3A3A3C"), null, 0.3f, doubleSided: true);
            var foamMat = AssetForge.Lit("ShoreFoam", H("#FFFFFF"), null, 0.6f, alpha: 0.55f);
            var landMat = AssetForge.Lit("Headland", H("#D9C29A"), L.sand, 0.1f, tiling: new Vector2(8f, 8f));

            // palms: two on this beach framing the view, a grove on the headland across the bay
            var palms = new[]
            {
                (new Vector3(-4.6f, BeachY(wallZ + 4.5f), wallZ + 4.5f), 6.5f, 11),
                (new Vector3(5.2f, BeachY(wallZ + 3.2f), wallZ + 3.2f), 7.2f, 23),
                (new Vector3(-26f, SeaLevel + 0.9f, wallZ + 36f), 8f, 5),
                (new Vector3(-31f, SeaLevel + 0.9f, wallZ + 41f), 9f, 17),
                (new Vector3(-21f, SeaLevel + 0.7f, wallZ + 44f), 7f, 29),
                (new Vector3(-36f, SeaLevel + 0.9f, wallZ + 34f), 8.5f, 41),
            };
            int pi = 0;
            foreach (var (pos, height, seed) in palms)
            {
                var (trunk, fronds) = PalmMeshes(height, seed);
                var palm = Go("Palm " + (++pi), outside, pos, new Vector3(0, seed * 37f % 360f, 0));
                Mesh("Trunk", palm.transform, trunk, trunkMat);
                Mesh("Fronds", palm.transform, fronds, frondMat);
                var sway = palm.AddComponent<AmbientMotion>();   // the whole palm bends a little in the breeze
                sway.mode = AmbientMotion.Mode.Sway; sway.amount = 1.2f; sway.speed = 0.3f + pi * 0.05f;
            }

            // a timber jetty running out into the water, with the posts standing in the sea
            var jetty = Go("Jetty", outside, new Vector3(3.8f, 0, 0));
            var post = AssetForge.SaveMesh(ProcMesh.Tube(0.09f, 0.08f, 1f, 10, 1), "JettyPost");
            float deckY = SeaLevel + 0.62f, j0 = wallZ + 6.5f, j1 = wallZ + 24f;
            for (float z = j0; z <= j1; z += 2f)
                foreach (float sx in new[] { -0.75f, 0.75f })
                {
                    float baseY = Mathf.Min(BeachY(z), SeaLevel - 0.4f);
                    Mesh("Post", jetty.transform, post, L.woodOldMat, new Vector3(sx, baseY, z), null, new Vector3(1f, deckY + 0.25f - baseY, 1f));
                }
            for (float z = j0; z <= j1; z += 0.27f)
                Mesh("Plank", jetty.transform, L.plank, L.woodOldMat, new Vector3(0, deckY, z), new Vector3(0, 90, 0), new Vector3(1f, 1f, 1.05f));

            // a small boat pulled up on the sand, heeled over
            var boat = Go("Beached Boat", outside, new Vector3(-2.6f, BeachY(wallZ + 6.2f) + 0.05f, wallZ + 6.2f), new Vector3(0, 115, 9), Vector3.one * 3.6f);
            Mesh("Hull", boat.transform, L.modelDhow, L.chestWoodMat);

            // the headland across the bay with a few houses, two barjeel wind towers and a mosque minaret
            var land = AssetForge.SaveMesh(ProcMesh.Sphere(1f, 48, 24), "HeadlandMesh");
            Mesh("Headland", outside, land, landMat, new Vector3(-30f, SeaLevel - 0.35f, wallZ + 40f), null, new Vector3(22f, 1.6f, 13f));
            Mesh("Headland Spit", outside, land, landMat, new Vector3(-12f, SeaLevel - 0.4f, wallZ + 50f), null, new Vector3(12f, 1f, 4f));
            var unit = AssetDatabase.LoadAssetAtPath<Mesh>(AssetForge.Gen + "/Meshes/UnitBox.asset") ?? AssetForge.SaveMesh(ProcMesh.Box(Vector3.one), "UnitBox");
            var village = Go("Village", outside, new Vector3(-30f, SeaLevel + 0.9f, wallZ + 40f));
            var houses = new[] { (-3f, 0f, 4f, 2.6f, 3.4f), (1.5f, -2f, 3f, 2.4f, 3f), (5f, 1f, 4.5f, 3f, 3.5f), (-6.5f, 3f, 3.5f, 2.2f, 3f), (2f, 4.5f, 3f, 2.6f, 4f) };
            foreach (var (x, z, w, h, d) in houses)
            {
                Mesh("House", village.transform, unit, houseMat, new Vector3(x, h / 2f, z), null, new Vector3(w, h, d));
                Mesh("Parapet", village.transform, unit, houseMat, new Vector3(x, h + 0.15f, z), null, new Vector3(w + 0.15f, 0.3f, d + 0.15f));
            }
            foreach (var (x, z) in new[] { (-3f, 0f), (5f, 1f) })
            {
                Mesh("Barjeel", village.transform, unit, houseMat, new Vector3(x, 4.6f, z), null, new Vector3(1.5f, 4f, 1.5f));
                for (int f = 0; f < 4; f++)   // the dark wind slots on each face
                {
                    var face = Quaternion.Euler(0, f * 90f, 0);
                    Mesh("Wind Slot", village.transform, unit, L.ironMat, new Vector3(x, 5.6f, z) + face * new Vector3(0, 0, 0.76f), new Vector3(0, f * 90f, 0), new Vector3(0.9f, 1.4f, 0.04f));
                }
            }
            var minaret = AssetForge.SaveMesh(ProcMesh.Lathe(new[]
            {
                new Vector2(0.001f, 0f), new Vector2(0.9f, 0f), new Vector2(0.75f, 0.5f), new Vector2(0.62f, 6.5f), new Vector2(0.95f, 6.7f),
                new Vector2(0.95f, 7.0f), new Vector2(0.55f, 7.1f), new Vector2(0.5f, 8.6f), new Vector2(0.62f, 8.8f), new Vector2(0.001f, 10f)
            }, 24, "Minaret"), "Minaret");
            Mesh("Minaret", village.transform, minaret, houseMat, new Vector3(-8.5f, 0f, -1f));

            // gulls wheeling over the shore
            var (gullBody, gullWing, gullTips) = GullMeshes();
            // the gull built in Blender (Tools/blender/reef.py): grey mantle, black wingtips with white mirrors, yellow bill
            var gb = WildlifeModels.MeshOf("Assets/PearlHunters/Models/Reef/Gull.fbx", "GullBody");
            var gw = WildlifeModels.MeshOf("Assets/PearlHunters/Models/Reef/Gull.fbx", "GullWing");
            bool newGull = gb != null && gw != null && gb != gw;
            if (newGull)
            {
                gullBody = gb; gullWing = gw;
                gullMat = AssetForge.Lit("GullBodyTex", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PearlHunters/Models/Reef/Gull_Body.png"), 0.3f, doubleSided: true);
                gullTipMat = AssetForge.Lit("GullWingTex", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PearlHunters/Models/Reef/Gull_Wing.png"), 0.3f, doubleSided: true);
            }
            for (int g = 0; g < 6; g++)
            {
                var bird = Go("Gull " + (g + 1), outside, Vector3.zero, null, Vector3.one * (0.85f + 0.08f * (g % 3)));
                Mesh("Body", bird.transform, gullBody, gullMat);
                // each wing pivots at its shoulder; the left one is the right one mirrored
                var right = Go("Right Wing", bird.transform, new Vector3(0.03f, 0.02f, 0.02f));
                Mesh("Wing", right.transform, gullWing, newGull ? gullTipMat : gullMat);
                if (!newGull) Mesh("Tip", right.transform, gullTips, gullTipMat);
                var left = Go("Left Wing", bird.transform, new Vector3(-0.03f, 0.02f, 0.02f), null, new Vector3(-1f, 1f, 1f));
                Mesh("Wing", left.transform, gullWing, newGull ? gullTipMat : gullMat);
                if (!newGull) Mesh("Tip", left.transform, gullTips, gullTipMat);
                var fl = bird.AddComponent<SeagullFlight>();
                fl.rightWing = right.transform;
                fl.leftWing = left.transform;
                fl.center = new Vector3(g < 3 ? -3f : 6f, SeaLevel + 3.4f + g * 0.45f, wallZ + 14f + g * 3.5f);
                fl.radius = 5f + g * 1.3f;
                fl.speed = (g % 2 == 0 ? 1f : -1f) * (0.16f + g * 0.02f);
                fl.phase = g * 1.9f;
                bird.transform.position = fl.center + new Vector3(Mathf.Cos(fl.phase), 0f, Mathf.Sin(fl.phase)) * fl.radius;
            }

            // foam where the small waves break on the sand
            // the shore foam is drawn by the sea shader itself (a lapping line at the waterline), not flat strips
        }

        /// <summary>A date palm: a gently curved, ringed trunk and a crown of drooping, feathery fronds.</summary>
        static (Mesh trunk, Mesh fronds) PalmMeshes(float height, int seed)
        {
            var rng = new System.Random(seed);
            float lean = 0.06f + (float)rng.NextDouble() * 0.08f;
            var tb = new ProcMesh.Builder();
            var spine = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i <= 24; i++)
            {
                float t = i / 24f;
                spine.Add(new Vector3(Mathf.Sin(t * 1.3f) * lean * height, t * height, 0f));
            }
            ProcModels.TubeAlong(tb, spine, 0.2f, 0.14f, 8);
            // leaf-base rings that give the trunk its scaly look
            for (int i = 2; i < 24; i += 3)
            {
                var c = spine[i];
                float r = Mathf.Lerp(0.2f, 0.14f, i / 24f) + 0.02f;
                tb.Append(ProcMesh.Torus(r, 0.03f, 10, 4), Matrix4x4.Translate(c));
            }
            var top = spine[spine.Count - 1];

            var fb = new ProcMesh.Builder();
            int count = 13;
            for (int k = 0; k < count; k++)
            {
                float yaw = k * (360f / count) + (float)rng.NextDouble() * 14f;
                float len = 2.1f + (float)rng.NextDouble() * 0.7f;
                float rise = 0.25f + (float)rng.NextDouble() * 0.25f;
                var dirH = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                int steps = 16;
                var pts = new Vector3[steps + 1];
                for (int s = 0; s <= steps; s++)
                {
                    float u = s / (float)steps;
                    pts[s] = top + dirH * (u * len) + Vector3.up * (len * (rise * u - 0.7f * u * u));
                }
                for (int s = 0; s < steps; s++)
                {
                    float u = (s + 0.5f) / steps;
                    var q0 = pts[s]; var q1 = pts[s + 1];
                    var tan = (q1 - q0).normalized;
                    var side = Vector3.Cross(tan, Vector3.up).normalized;
                    float ll = 0.5f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.15f)) + 0.05f;
                    foreach (float sd in new[] { -1f, 1f })
                    {
                        var tip = q0 + side * (sd * ll) + tan * (ll * 0.45f) + Vector3.down * (ll * 0.32f);
                        int a = fb.Add(q0, new Vector2(0, u)), b = fb.Add(q1, new Vector2(0, u)), c = fb.Add(tip, new Vector2(1, u));
                        if (sd > 0) fb.Tri(a, b, c); else fb.Tri(a, c, b);
                    }
                }
                ProcModels.TubeAlong(fb, pts, 0.03f, 0.008f, 5, false);   // the frond's midrib
            }
            return (AssetForge.SaveMesh(tb.Build("PalmTrunk"), "PalmTrunk_" + seed), AssetForge.SaveMesh(fb.Build("PalmFronds"), "PalmFronds_" + seed));
        }

        /// <summary>A gull about 1.1 m across: a slim body and swept V wings with dark tips.</summary>
        /// <summary>
        /// A herring gull about 1.2 m across: a tapered body with head and fanned tail; one wing (right side, pivot
        /// at the shoulder) with a broad inner arm, a swept-back hand and a dark wingtip. The left wing mirrors it.
        /// </summary>
        static (Mesh body, Mesh wing, Mesh tips) GullMeshes()
        {
            var bb = new ProcMesh.Builder();
            bb.Append(ProcMesh.Sphere(1f, 12, 8, null, new Vector3(0.055f, 0.055f, 0.2f)), Matrix4x4.identity);                 // body
            bb.Append(ProcMesh.Sphere(1f, 10, 6, null, new Vector3(0.036f, 0.034f, 0.042f)), Matrix4x4.Translate(new Vector3(0, 0.03f, 0.19f)));   // head
            int t0 = bb.Add(new Vector3(-0.012f, 0.008f, -0.16f), Vector2.zero), t1 = bb.Add(new Vector3(0.012f, 0.008f, -0.16f), Vector2.zero);
            int t2 = bb.Add(new Vector3(0.05f, 0.006f, -0.29f), Vector2.zero), t3 = bb.Add(new Vector3(-0.05f, 0.006f, -0.29f), Vector2.zero);
            bb.Quad(t0, t1, t2, t3);                                                                                                // fanned tail
            var body = AssetForge.SaveMesh(bb.Build("GullBody"), "GullBody");

            // wing outline from shoulder (x = 0) to tip; leading edge forward (+Z), trailing edge behind
            var wb = new ProcMesh.Builder(); var tb = new ProcMesh.Builder();
            Vector3[] lead = { new Vector3(0f, 0f, 0.07f), new Vector3(0.22f, 0.02f, 0.08f), new Vector3(0.36f, 0.025f, 0.05f), new Vector3(0.48f, 0.015f, -0.01f) };
            Vector3[] trail = { new Vector3(0f, 0f, -0.08f), new Vector3(0.22f, 0.015f, -0.09f), new Vector3(0.36f, 0.02f, -0.08f), new Vector3(0.48f, 0.01f, -0.07f) };
            for (int i = 0; i < lead.Length - 1; i++)
            {
                int a = wb.Add(lead[i], Vector2.zero), b = wb.Add(lead[i + 1], Vector2.zero), c = wb.Add(trail[i + 1], Vector2.zero), d = wb.Add(trail[i], Vector2.zero);
                wb.Quad(a, b, c, d);
            }
            // black primaries: the swept wingtip beyond the wrist
            var tip = new Vector3(0.62f, 0.0f, -0.12f);
            int w0 = tb.Add(lead[3], Vector2.zero), w1 = tb.Add(tip, Vector2.zero), w2 = tb.Add(trail[3], Vector2.zero);
            tb.Tri(w0, w1, w2);
            return (body, AssetForge.SaveMesh(wb.Build("GullWing"), "GullWing"), AssetForge.SaveMesh(tb.Build("GullTips"), "GullTips"));
        }

        // ------------------------------------------------------------------ procedural textures

        /// <summary>Equirectangular sky matching ProcMesh.Sphere's UVs (u = azimuth from +X, v = 1 at the zenith).</summary>
        static Texture2D SkyTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            var sunDir = SunDirection();
            Color zenith = new Color(0.34f, 0.53f, 0.74f), mid = new Color(0.66f, 0.76f, 0.85f);
            Color glow = new Color(1f, 0.78f, 0.5f), disc = new Color(1f, 0.97f, 0.88f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1), v = y / (float)(h - 1);
                float phi = (1f - v) * Mathf.PI, th = u * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                float el = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
                Color c = el < 0f ? Horizon * 0.92f
                        : el < 18f ? Color.Lerp(Horizon, mid, Mathf.SmoothStep(0, 1, el / 18f))
                        : Color.Lerp(mid, zenith, Mathf.SmoothStep(0, 1, (el - 18f) / 60f));
                float a = Vector3.Angle(dir, sunDir);
                c += glow * (0.55f * Mathf.Exp(-a / 9f) + 0.25f * Mathf.Exp(-a / 30f));
                if (a < 1.6f) c = Color.Lerp(c, disc, Step(1.6f, 1.1f, a));
                // thin, wind-stretched clouds low in the sky, lit warm on the sun side
                if (el > 1f && el < 34f)
                {
                    // high, wind-stretched streaks
                    float n = Mathf.PerlinNoise(u * 14f, el * 0.35f) * 0.6f + Mathf.PerlinNoise(u * 41f, el * 1.1f) * 0.4f;
                    float k = Step(0.5f, 0.72f, n) * Step(4f, 9f, el) * Step(34f, 20f, el);
                    // low puffy banks sitting on the horizon, lit warm underneath and bright on top
                    float puff = Mathf.PerlinNoise(u * 22f + 3.1f, el * 0.22f) * 0.55f + Mathf.PerlinNoise(u * 60f, el * 0.7f + 5f) * 0.45f;
                    float bank = Step(0.46f, 0.62f, puff) * Step(1f, 3f, el) * Step(11f, 5f, el);
                    var lit = Color.Lerp(new Color(0.98f, 0.85f, 0.72f), new Color(1f, 0.95f, 0.84f), Mathf.Exp(-a / 25f));
                    var shade = new Color(0.86f, 0.72f, 0.66f);
                    c = Color.Lerp(c, lit, k * 0.75f);
                    c = Color.Lerp(c, Color.Lerp(shade, lit, Mathf.InverseLerp(1f, 9f, el)), bank * 0.85f);
                }
                c.r = Mathf.Min(c.r, 1f); c.g = Mathf.Min(c.g, 1f); c.b = Mathf.Min(c.b, 1f);
                px[y * w + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>GLSL-style smoothstep: 0 at <paramref name="e0"/>, 1 at <paramref name="e1"/> (either order).
        /// Unity's Mathf.SmoothStep(from, to, t) interpolates between from and to, which is not this.</summary>
        static float Step(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Tileable small-wave normal map: many short ripples in random directions with a falling
        /// spectrum (integer wave numbers so it tiles), which reads as natural chop with no visible grid.</summary>
        static Texture2D RippleNormal(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGB24, true, true) { wrapMode = TextureWrapMode.Repeat };
            var hgt = new float[size, size];
            var rng = new System.Random(23);
            var waves = new System.Collections.Generic.List<(int kx, int ky, float amp, float ph)>();
            for (int i = 0; i < 40; i++)
            {
                int kx, ky;
                do { kx = rng.Next(-14, 15); ky = rng.Next(-14, 15); } while (kx * kx + ky * ky < 4);
                float k = Mathf.Sqrt(kx * kx + ky * ky);
                waves.Add((kx, ky, 1f / Mathf.Pow(k, 1.1f), (float)rng.NextDouble() * Mathf.PI * 2f));
            }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float s = 0f;
                foreach (var (kx, ky, amp, ph) in waves)
                    s += amp * Mathf.Sin(2f * Mathf.PI * (kx * x + ky * y) / size + ph);
                hgt[x, y] = s;
            }
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = hgt[(x + 1) % size, y] - hgt[(x - 1 + size) % size, y];
                float dy = hgt[x, (y + 1) % size] - hgt[x, (y - 1 + size) % size];
                var n = new Vector3(-dx * 1.6f, -dy * 1.6f, 1f).normalized;
                px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
