using PearlHunters.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using static PearlHunters.EditorTools.SceneKit;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// Builds PH_Underwater (spec section 4): seabed, the dhow wreck, coral, kelp, rocks, oysters, fish,
    /// bubbles, light shafts, caustics, fog, three glowing teleport anchors and the pearl chest.
    /// The scene has no XR Origin; the player's rig is moved to UnderwaterSpawn.
    /// </summary>
    public static class UnderwaterSceneBuilder
    {
        public const string ScenePath = AssetForge.Root + "/Scenes/PH_Underwater.unity";
        const string Samples = "Assets/Samples/XR Interaction Toolkit/3.7.0/";
        public const float SeabedSize = 44f;
        public const int SeabedRes = 72;   // ~10k tris; plenty for gentle dunes (Quest budget)

        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static Vector3 A1 = new Vector3(0, 0, 0);          // arrival
        static Vector3 A2 = new Vector3(-1.5f, 0, 5f);     // wreck
        static Vector3 A3 = new Vector3(2.5f, 0, 8.5f);    // treasure
        static Vector3 ChestPos = new Vector3(3f, 0, 9.8f);
        static Vector3 WreckPos = new Vector3(-4.6f, 0, 6.8f);

        public static void Build(AssetForge.Library L)
        {
            AssetForge.EnsureDir(AssetForge.Root + "/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rng = new System.Random(1234);
            float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float Ground(float x, float z) => ProcMesh.SampleHeight(L.seabed, SeabedSize, SeabedRes, x, z);

            // ---------------------------------------------------------------- look
            var envGo = Go("Underwater Environment");
            var env = envGo.AddComponent<UnderwaterEnvironment>();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = env.fogColor;
            RenderSettings.fogDensity = env.fogDensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = env.ambientColor;
            RenderSettings.skybox = null;

            var sunGo = Go("Sun Through Water", envGo.transform, new Vector3(0, 12, 0), new Vector3(72, 20, 0));
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = H("#A9E4F2");
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            sun.cookie = L.caustics;
            var sunData = sunGo.AddComponent<UniversalAdditionalLightData>();
            sunData.lightCookieSize = new Vector2(3.5f, 3.5f);
            env.sun = sun;

            var spawn = Go("UnderwaterSpawn", null, new Vector3(A1.x, Ground(A1.x, A1.z), A1.z));
            spawn.transform.rotation = Quaternion.LookRotation(new Vector3(A2.x, 0, A2.z) - new Vector3(A1.x, 0, A1.z));

            // ---------------------------------------------------------------- seabed
            var world = Go("World (static)");
            var seabed = Mesh("Seabed", world.transform, L.seabed, L.sandMat, null, null, null, false, true);
            seabed.receiveShadows = true;
            seabed.gameObject.AddComponent<MeshCollider>().sharedMesh = L.seabed;
            seabed.gameObject.layer = 0;

            // ---------------------------------------------------------------- wreck
            var wreck = Go("Dhow Wreck", world.transform, new Vector3(WreckPos.x, Ground(WreckPos.x, WreckPos.z) - 0.35f, WreckPos.z), new Vector3(-5f, 28f, 24f));
            var hull = Mesh("Hull", wreck.transform, L.hull, L.woodOldMat, null, null, null, true, true);
            hull.gameObject.AddComponent<MeshCollider>().sharedMesh = L.hull;
            Mesh("Ribs", wreck.transform, L.ribs, L.woodOldMat, null, null, null, true, true);
            Mesh("Timbers", wreck.transform, L.timbers, L.woodOldMat, null, null, null, true, true);
            Mesh("Decking", wreck.transform, L.decking, L.woodOldMat, null, null, null, false, true);
            Mesh("Barnacles", wreck.transform, L.barnacles, L.barnacleMat, null, null, null, false, true);
            Mesh("Stern Castle", wreck.transform, L.sternCastle, L.woodOldMat, null, null, null, true, true);
            Mesh("Rigging", wreck.transform, L.rigging, L.ropeMat, null, null, null, false, true);
            Mesh("Splinters", wreck.transform, L.splinters, L.woodOldMat, null, null, null, true, true);
            Mesh("Mast Stump", wreck.transform, L.mast, L.woodOldMat, new Vector3(0, -0.1f, 1.2f), new Vector3(-8, 0, 0), new Vector3(1f, 0.32f, 1f), true, true);
            for (int i = 0; i < 6; i++) // weed streaming from the gunwale
            {
                var tp = PearlHunters.Environment.ProcModels.HullPoint(Rnd(0.1f, 0.9f), 1f);
                var weed = Mesh("Hull Weed", wreck.transform, L.kelp, L.kelpMat, tp, new Vector3(0, Rnd(0, 360), 0), new Vector3(0.6f, Rnd(0.2f, 0.4f), 0.6f));
                var sw = weed.gameObject.AddComponent<AmbientMotion>();
                sw.mode = AmbientMotion.Mode.Sway; sw.amount = 10f; sw.speed = 0.3f; sw.axis = Vector3.forward;
            }
            {
                float sx = WreckPos.x + 2.6f, sz = WreckPos.z - 2.3f;
                Mesh("Torn Sail", world.transform, L.sail, L.sailMat, new Vector3(sx, Ground(sx, sz) + 0.02f, sz), new Vector3(0, 63, 0), null, false, true);
            }
            Mesh("Fallen Mast", world.transform, L.mast, L.woodOldMat, new Vector3(WreckPos.x + 2.2f, Ground(WreckPos.x + 2.2f, WreckPos.z - 1.5f) + 0.1f, WreckPos.z - 1.5f), new Vector3(84, 0, 63), null, true, true);
            Mesh("Yard", world.transform, L.mast, L.woodOldMat, new Vector3(WreckPos.x + 1f, Ground(WreckPos.x + 1f, WreckPos.z + 3f) + 0.08f, WreckPos.z + 3f), new Vector3(88, 0, -20), new Vector3(0.7f, 0.9f, 0.7f), false, true);
            for (int i = 0; i < 10; i++)
            {
                float x = WreckPos.x + Rnd(-1.5f, 3.5f), z = WreckPos.z + Rnd(-3.5f, 3.5f);
                Mesh("Plank", world.transform, L.plank, L.woodOldMat, new Vector3(x, Ground(x, z) + 0.03f, z), new Vector3(Rnd(-8, 8), Rnd(0, 360), Rnd(-8, 8)), new Vector3(1, 1, Rnd(0.5f, 1.2f)), false, true);
            }
            var wreckAmbience = Go("Wreck Creak", wreck.transform, new Vector3(0, 1.5f, 0));
            var creak = wreckAmbience.AddComponent<AmbientEmitter>();
            creak.loop = Sfx.CreakLoop; creak.volume = 0.5f; creak.minDistance = 1.5f; creak.maxDistance = 14f;

            // ---------------------------------------------------------------- diver's tools (fact props)
            Vector3 OnGround(float x, float z, float lift = 0f) => new Vector3(x, Ground(x, z) + lift, z);
            var basket = FactProp(L, world.transform, "Diver's Basket (dayeen)", "dayeen", L.basket, L.basketMat, OnGround(A2.x - 1.1f, A2.z + 0.9f), new Vector3(8, 20, 0), 1f);
            var stone = FactProp(L, world.transform, "Stone Weight (hajar)", "hajar", L.stone, L.rockMat, OnGround(A2.x + 1.0f, A2.z + 1.1f, 0.05f), Vector3.zero, 1.6f);
            Mesh("Rope", stone.transform, L.mast, L.ropeMat, new Vector3(0, 0.05f, 0), new Vector3(0, 0, 70), new Vector3(0.05f, 0.06f, 0.05f));
            var seib = FactProp(L, world.transform, "Diver's Rope (seib)", "ghais", L.ropeCoil, L.ropeMat, OnGround(A2.x + 0.4f, A2.z + 2.2f, 0.01f), new Vector3(0, 30, 0), 1f);

            // ---------------------------------------------------------------- oyster beds
            for (int bed = 0; bed < 3; bed++)
            {
                var c = bed == 0 ? new Vector3(A2.x + 0.6f, 0, A2.z + 1.8f) : bed == 1 ? new Vector3(ChestPos.x - 1.3f, 0, ChestPos.z + 0.4f) : new Vector3(ChestPos.x + 1.1f, 0, ChestPos.z - 0.6f);
                for (int i = 0; i < 9; i++)
                {
                    float x = c.x + Rnd(-0.6f, 0.6f), z = c.z + Rnd(-0.6f, 0.6f);
                    Mesh("Oyster", world.transform, L.valve, L.shellMat, new Vector3(x, Ground(x, z) + 0.02f, z), new Vector3(Rnd(-15, 15), Rnd(0, 360), Rnd(-15, 15)), Vector3.one * Rnd(0.8f, 1.4f), false, true);
                }
            }

            // ---------------------------------------------------------------- rocks, coral, kelp
            bool Clear(float x, float z, float r)
            {
                foreach (var p in new[] { A1, A2, A3, ChestPos })
                    if (new Vector2(x - p.x, z - p.z).magnitude < r) return false;
                if (new Vector2(x - WreckPos.x, z - WreckPos.z).magnitude < 3.2f) return false;
                return true;
            }

            var rocks = Go("Rocks", world.transform);
            for (int i = 0; i < 34; i++)
            {
                float x = Rnd(-16, 16), z = Rnd(-10, 20);
                if (!Clear(x, z, 1.6f)) continue;
                float s = Rnd(0.4f, 2.2f);
                Mesh("Rock", rocks.transform, L.rocks[i % L.rocks.Length], L.rockMat, new Vector3(x, Ground(x, z) - s * 0.15f, z), new Vector3(Rnd(-10, 10), Rnd(0, 360), Rnd(-10, 10)), Vector3.one * s, true, true);
            }

            var reef = Go("Coral", world.transform);
            var coralMats = new[] { L.coralOrange, L.coralPink, L.coralPurple, L.coralYellow };
            for (int cluster = 0; cluster < 30; cluster++)
            {
                float cx = Rnd(-10, 11), cz = Rnd(-5, 16);
                if (!Clear(cx, cz, 2f)) continue;
                int n = 3 + rng.Next(5);
                for (int i = 0; i < n; i++)
                {
                    float x = cx + Rnd(-1.2f, 1.2f), z = cz + Rnd(-1.2f, 1.2f);
                    if (!Clear(x, z, 1.4f)) continue;
                    int kind = rng.Next(3);
                    var pos = new Vector3(x, Ground(x, z) - 0.03f, z);
                    var rot = new Vector3(0, Rnd(0, 360), 0);
                    switch (kind)
                    {
                        case 0:
                            Mesh("Branch Coral", reef.transform, L.branchCorals[rng.Next(L.branchCorals.Length)], coralMats[rng.Next(4)], pos, rot, Vector3.one * Rnd(1.2f, 2.4f), false, true);
                            break;
                        case 1:
                            var fan = Mesh("Sea Fan", reef.transform, L.fanCorals[rng.Next(L.fanCorals.Length)], rng.Next(2) == 0 ? L.fanPurple : L.fanPink, pos, rot, Vector3.one * Rnd(1.1f, 2f));
                            var sway = fan.gameObject.AddComponent<AmbientMotion>();
                            sway.mode = AmbientMotion.Mode.Sway; sway.amount = 5f; sway.speed = 0.25f; sway.axis = Vector3.right;
                            break;
                        default:
                            Mesh("Brain Coral", reef.transform, L.brainCorals[rng.Next(L.brainCorals.Length)], rng.Next(2) == 0 ? L.brainGold : L.brainOrange, pos, rot, Vector3.one * Rnd(1.1f, 2.2f), false, true);
                            break;
                    }
                }
            }

            var kelp = Go("Kelp Forest", world.transform);
            for (int i = 0; i < 46; i++)
            {
                float ang = Rnd(0, Mathf.PI * 2f), rad = Rnd(9f, 15f);
                float x = Mathf.Cos(ang) * rad * 1.1f, z = 5f + Mathf.Sin(ang) * rad;
                if (!Clear(x, z, 2f)) continue;
                var k = Mesh("Kelp", kelp.transform, L.kelp, L.kelpMat, new Vector3(x, Ground(x, z) - 0.05f, z), new Vector3(0, Rnd(0, 360), 0), new Vector3(1, Rnd(0.8f, 1.9f), 1));
                var sway = k.gameObject.AddComponent<AmbientMotion>();
                sway.mode = AmbientMotion.Mode.Sway; sway.amount = Rnd(4f, 9f); sway.speed = Rnd(0.15f, 0.3f); sway.axis = Vector3.forward;
            }

            // ---------------------------------------------------------------- light shafts
            var shafts = Go("Light Shafts", envGo.transform);
            for (int i = 0; i < 5; i++)
            {
                float x = Rnd(-8, 8), z = Rnd(-2, 14);
                var s = Mesh("Shaft", shafts.transform, L.shaftMesh, L.shaftMat, new Vector3(x, 13f, z), new Vector3(Rnd(-12, 12), 0, Rnd(-12, 12)), Vector3.one * Rnd(0.7f, 1.3f));
                var pulse = s.gameObject.AddComponent<AmbientMotion>();
                pulse.mode = AmbientMotion.Mode.Pulse; pulse.amount = 0.08f; pulse.speed = Rnd(0.05f, 0.12f);
            }

            // ---------------------------------------------------------------- particles
            var fx = Go("Particles", envGo.transform);
            for (int i = 0; i < 3; i++)
            {
                var p = i == 0 ? WreckPos + new Vector3(1, 0, 0) : i == 1 ? new Vector3(ChestPos.x - 1.3f, 0, ChestPos.z + 0.4f) : new Vector3(-6, 0, 14);
                var bubbles = Particles("Bubbles", fx.transform, L.bubbleMat, ps =>
                {
                    var m = ps.main; m.startLifetime = 7f; m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.06f);
                    m.maxParticles = 120; m.simulationSpace = ParticleSystemSimulationSpace.World; m.loop = true; m.playOnAwake = true; m.prewarm = true;
                    var e = ps.emission; e.rateOverTime = 7f;
                    var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.35f; s.rotation = new Vector3(-90, 0, 0);
                    var n = ps.noise; n.enabled = true; n.strength = 0.25f; n.frequency = 0.6f;
                    var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.7f, 1, 1.4f));
                }, new Vector3(p.x, Ground(p.x, p.z), p.z));
                var em = bubbles.gameObject.AddComponent<AmbientEmitter>();
                em.loop = Sfx.BubblesLoop; em.volume = 0.35f; em.minDistance = 0.8f; em.maxDistance = 8f;
            }
            var snow = Particles("Marine Snow", fx.transform, L.moteMat, ps =>
            {
                var m = ps.main; m.startLifetime = 10f; m.startSpeed = 0.02f; m.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.018f);
                m.maxParticles = 400; m.simulationSpace = ParticleSystemSimulationSpace.World; m.loop = true; m.playOnAwake = true; m.prewarm = true;
                m.gravityModifier = 0.002f;
                var e = ps.emission; e.rateOverTime = 40f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(8, 5, 8);
                var n = ps.noise; n.enabled = true; n.strength = 0.05f; n.frequency = 0.3f;
            });
            env.marineSnow = snow.transform;

            // ---------------------------------------------------------------- fish
            var fish = Go("Fish", envGo.transform);
            var snapper = WildlifeModels.FishOf("Snapper"); var surgeon = WildlifeModels.FishOf("Surgeon"); var trevally = WildlifeModels.FishOf("Trevally");
            School(fish.transform, "Yellow Snappers", snapper.mesh, snapper.mat, WreckPos + new Vector3(1.5f, 2.2f, 0), 24, 0.22f, new Vector3(3.5f, 0.5f, 2.5f), 0.45f, 1);
            School(fish.transform, "Surgeonfish", surgeon.mesh, surgeon.mat, new Vector3(1, 3f, 6), 14, 0.3f, new Vector3(7f, 0.8f, 5f), 0.55f, 2);
            School(fish.transform, "Silver Trevally", trevally.mesh, trevally.mat, new Vector3(-2, 5f, 9), 11, 0.6f, new Vector3(9f, 1.2f, 7f), 0.8f, 3);

            // ---------------------------------------------------------------- anchors
            var anchors = Go("Teleport Anchors");
            var t1 = Anchor(L, anchors.transform, "Anchor 1 - Arrival", A1, A2, Ground);
            var t2 = Anchor(L, anchors.transform, "Anchor 2 - Wreck", A2, WreckPos, Ground);
            var t3 = Anchor(L, anchors.transform, "Anchor 3 - Treasure", A3, ChestPos, Ground);

            // ---------------------------------------------------------------- chest
            BuildChest(L, new Vector3(ChestPos.x, Ground(ChestPos.x, ChestPos.z), ChestPos.z), A3);

            // ---------------------------------------------------------------- audio, probes, director
            var amb = Go("Water Ambience", envGo.transform, new Vector3(0, 3, 5)).AddComponent<AmbientEmitter>();
            amb.loop = Sfx.UnderwaterAmbienceLoop; amb.volume = 0.6f; amb.minDistance = 8f; amb.maxDistance = 40f;

            var probes = Go("Light Probes", world.transform).AddComponent<LightProbeGroup>();
            var pts = new System.Collections.Generic.List<Vector3>();
            for (float x = -6; x <= 8; x += 2f)
            for (float z = -2; z <= 13; z += 2f)
            {
                float g = Ground(x, z);
                pts.Add(new Vector3(x, g + 0.4f, z));
                pts.Add(new Vector3(x, g + 1.8f, z));
            }
            probes.probePositions = pts.ToArray();

            var dir = Go("Underwater Director").AddComponent<UnderwaterDirector>();
            dir.wreckAnchor = t2;
            dir.chestAnchor = t3;
            var guideSpot = Go("Guide Spot", dir.transform, new Vector3(A1.x + 1.1f, Ground(A1.x + 1.1f, A1.z + 1.4f), A1.z + 1.4f));
            dir.guideSpot = guideSpot.transform;

            MomentsBuilder.Build(L, null, Ground, A1, A2, A3, WreckPos, ChestPos);
            WorldDressing.Underwater(L, world.transform, envGo.transform, Ground, (x, z, r) => Clear(x, z, r), A1, A2, A3, WreckPos, ChestPos, 77);

            // Only the seabed, ridges and rocks take lightmaps. Everything else (wreck, coral, props)
            // reads indirect light from the probes: the hull's shaded side and the planks went near-black
            // in a lightmap (small atlas share + AO), while probes keep the soft water ambient.
            // The hull's bounds centre sits among probes it occludes; sample light above the deck instead.
            var wreckProbe = Go("Probe Anchor", wreck.transform, new Vector3(0f, 2.2f, 0f)).transform;
            foreach (var r in world.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.transform.IsChildOf(wreck.transform)) r.probeAnchor = wreckProbe;
                var n = r.gameObject.name;
                if (n == "Seabed" || n.StartsWith("Ridge") || n.StartsWith("Rock")) continue;
                r.receiveGI = ReceiveGI.LightProbes;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[PearlHunters] Built " + ScenePath);
        }

        static GameObject FactProp(AssetForge.Library L, Transform parent, string name, string fact, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, float scale)
        {
            var go = Go(name, parent, pos, euler, Vector3.one * scale);
            var r = go.AddComponent<MeshFilter>(); r.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            var col = go.AddComponent<SphereCollider>();
            col.radius = Mathf.Max(0.12f, mesh.bounds.extents.magnitude) / 1f;
            col.center = mesh.bounds.center;
            go.AddComponent<XRSimpleInteractable>();
            var halo = Mesh("Halo", go.transform, L.quad, L.halo, mesh.bounds.center, null, Vector3.one);
            var glow = go.AddComponent<GlowVisual>();
            glow.glowColor = H("#F2D18B");
            glow.emissiveRenderers = new Renderer[0];
            glow.halo = halo;
            glow.haloMinScale = 0.2f;
            glow.haloMaxScale = 0.7f;
            glow.intensity = 0.1f;
            go.AddComponent<FactProp>().factId = fact;
            return go;
        }

        static void School(Transform parent, string name, Mesh mesh, Material mat, Vector3 center, int count, float length, Vector3 loop, float speed, int seed)
        {
            var s = Go(name, parent, center).AddComponent<FishSchool>();
            s.fishMesh = mesh;
            s.material = mat;
            s.count = count;
            s.fishLength = length;
            s.loopRadius = loop;
            s.speed = speed;
            s.seed = seed;
        }

        static Transform Anchor(AssetForge.Library L, Transform parent, string name, Vector3 pos, Vector3 lookAt, System.Func<float, float, float> ground)
        {
            var prefab = Prefab<GameObject>(Samples + "Starter Assets/DemoAssets/Prefabs/Teleport/Teleport Anchor.prefab");
            GameObject go;
            if (prefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.name = name;
                // Unpack so the sample's unused UI button (and its canvas scripts) can be removed outright.
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var ui = MainSceneBuilder.FindDeep(go.transform, "Teleport UI Button");
                if (ui != null) Object.DestroyImmediate(ui.gameObject);
                var vis = MainSceneBuilder.FindDeep(go.transform, "Visuals");
                if (vis != null && vis.TryGetComponent<MeshRenderer>(out var vr)) vr.enabled = false; // keep its collider for teleport aiming
            }
            else
            {
                go = Go(name, parent);
                go.AddComponent<TeleportationAnchor>();
            }
            var p = new Vector3(pos.x, ground(pos.x, pos.z), pos.z);
            go.transform.position = p;
            var fwd = lookAt - pos; fwd.y = 0;
            go.transform.rotation = Quaternion.LookRotation(fwd.sqrMagnitude > 0.01f ? fwd : Vector3.forward);
            var anchor = go.GetComponent<TeleportationAnchor>();
            anchor.matchOrientation = MatchOrientation.TargetUpAndForward;

            var ring = Mesh("Glow Ring", go.transform, L.torusAnchor, L.ringGlow, new Vector3(0, 0.03f, 0));
            var halo = Mesh("Ring Halo", go.transform, L.quad, L.ringGlow, new Vector3(0, 0.02f, 0), new Vector3(90, 0, 0), Vector3.one);
            var glow = go.AddComponent<GlowVisual>();
            glow.glowColor = H("#5FD3E6");
            glow.emissiveRenderers = new Renderer[0];
            glow.halo = halo;
            glow.faceCamera = false;
            glow.haloMinScale = 1.1f;
            glow.haloMaxScale = 1.3f;
            glow.intensity = 0.6f;
            glow.pulseSpeed = 0.8f;
            var spin = ring.gameObject.AddComponent<AmbientMotion>();
            spin.mode = AmbientMotion.Mode.Spin; spin.amount = 0.3f; spin.speed = 1f; spin.axis = Vector3.up;
            return go.transform;
        }

        static void BuildChest(AssetForge.Library L, Vector3 pos, Vector3 facing)
        {
            var root = Go("PearlChest", null, pos);
            var fwd = facing - pos; fwd.y = 0;
            root.transform.rotation = Quaternion.LookRotation(-fwd.normalized) ;
            // The chest front (local -Z) faces the treasure anchor.
            var body = Mesh("Body", root.transform, L.chestBody, L.chestWoodMat, Vector3.zero, null, null, true);
            var unitBox = AssetDatabase.LoadAssetAtPath<Mesh>(AssetForge.Gen + "/Meshes/UnitBox.asset");
            var bands = new System.Collections.Generic.List<Renderer>();
            bands.Add(Mesh("Trim", root.transform, L.chestTrim, L.goldMat, Vector3.zero, null, null));
            Mesh("Velvet", root.transform, unitBox, L.cushionMat, new Vector3(0, 0.05f, 0), null, new Vector3(0.62f, 0.04f, 0.38f));
            Mesh("Coins", root.transform, L.hoardCoins, L.goldMat, Vector3.zero);
            Mesh("Hoard Pearls", root.transform, L.hoardPearls, L.pearlMat, Vector3.zero);
            Mesh("Chest Barnacles", root.transform, L.barnacles, L.barnacleMat, new Vector3(0.25f, -0.05f, 0.1f), new Vector3(0, 90, 0), Vector3.one * 0.12f);
            var lockPoint = Go("Lock Point", root.transform, new Vector3(0, 0.33f, -0.3f), new Vector3(0, 0, 0));

            var lidPivot = Go("Lid Pivot", root.transform, new Vector3(0, 0.38f, 0.23f));
            var lid = Mesh("Lid", lidPivot.transform, L.chestLid, L.chestWoodMat, Vector3.zero, null, null, true);
            bands.Add(Mesh("Lid Trim", lidPivot.transform, L.chestLidTrim, L.goldMat, Vector3.zero));

            var pearl = Mesh("Pearl", root.transform, L.pearl, L.pearlMat, new Vector3(0, 0.2f, 0), null, Vector3.one * 1.4f);
            var pearlHalo = Mesh("Pearl Halo", pearl.transform, L.quad, L.halo);
            var pearlGlow = pearl.gameObject.AddComponent<GlowVisual>();
            pearlGlow.glowColor = H("#FFF2D6");
            pearlGlow.emissiveRenderers = new Renderer[] { pearl };
            pearlGlow.halo = pearlHalo;
            pearlGlow.haloMinScale = 0.2f;
            pearlGlow.haloMaxScale = 0.8f;
            pearl.gameObject.AddComponent<AmbientMotion>().mode = AmbientMotion.Mode.Bob;
            pearl.GetComponent<AmbientMotion>().amount = 0.02f;

            var chestHalo = Mesh("Chest Halo", root.transform, L.quad, L.halo, new Vector3(0, 0.35f, 0));
            var chestGlow = root.AddComponent<GlowVisual>();
            chestGlow.glowColor = H("#F2C14E");
            chestGlow.emissiveRenderers = bands.ToArray();
            chestGlow.halo = chestHalo;
            chestGlow.haloMinScale = 0.9f;
            chestGlow.haloMaxScale = 1.6f;
            chestGlow.intensity = 0.3f;

            var light = PointLight("Burst Light", root.transform, new Vector3(0, 0.6f, 0), H("#FFE7B0"), 0f, 5f, LightmapBakeType.Realtime);
            PointLight("Beacon", root.transform, new Vector3(0, 1.2f, 0), H("#F2C14E"), 0.6f, 3.5f, LightmapBakeType.Realtime);
            var burst = Particles("Burst", root.transform, L.sparkleMat, ps =>
            {
                var m = ps.main; m.startLifetime = 2f; m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f); m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.07f);
                m.startColor = new Color(1f, 0.92f, 0.65f, 1f); m.maxParticles = 400; m.loop = false; m.playOnAwake = false;
                m.gravityModifier = -0.05f;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 220) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 35; s.radius = 0.25f; s.rotation = new Vector3(-90, 0, 0);
            }, new Vector3(0, 0.35f, 0));

            var chest = root.AddComponent<PearlChest>();
            chest.lid = lidPivot.transform;
            chest.lidOpenAngle = 105f;
            chest.lockPoint = lockPoint.transform;
            chest.pearl = pearl.transform;
            chest.burstLight = light;
            chest.burstParticles = burst;
            chest.chestGlow = chestGlow;
            chest.pearlGlow = pearlGlow;
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.25f, 0);
            col.size = new Vector3(0.72f, 0.5f, 0.48f);
        }
    }
}
