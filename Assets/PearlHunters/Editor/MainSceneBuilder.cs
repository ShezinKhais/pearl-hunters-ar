using PearlHunters.DebugTools;
using PearlHunters.Environment;
using PearlHunters.UI;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using static PearlHunters.EditorTools.SceneKit;

namespace PearlHunters.EditorTools
{
    /// <summary>Builds PH_Main: the XR rig, managers, AR room / virtual majlis, portal, guide, clues and wrist inventory.</summary>
    public static class MainSceneBuilder
    {
        public const string ScenePath = AssetForge.Root + "/Scenes/PH_Main.unity";
        const string Samples = "Assets/Samples/XR Interaction Toolkit/3.7.0/";

        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        public static void Build(AssetForge.Library L)
        {
            AssetForge.EnsureDir(AssetForge.Root + "/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------------------------------------------------------- lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = H("#5A6A78");
            RenderSettings.ambientEquatorColor = H("#6B5A45");
            RenderSettings.ambientGroundColor = H("#2A2018");
            RenderSettings.fog = false;
            RenderSettings.skybox = null;

            var sun = Go("Room Key Light", null, new Vector3(0, 3, 0), new Vector3(55, 30, 0)).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = H("#FFE2B8");
            sun.intensity = 0.6f;
            sun.shadows = LightShadows.None;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            WindowView.ExcludeOutside(sun);

            // ---------------------------------------------------------------- XR plumbing
            Go("XR Interaction Manager").AddComponent<XRInteractionManager>();
            var es = Go("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<XRUIInputModule>();

            var arSession = Go("AR Session");
            arSession.AddComponent<ARSession>();

            var rigPrefab = Prefab<GameObject>(Samples + "Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.name = "XR Origin (Pearl Hunters)";
            rig.transform.position = Vector3.zero;
            var origin = rig.GetComponent<XROrigin>();
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;

            // XRI's own move, turn, climb and gravity providers are replaced by SmoothLocomotion (added below).
            foreach (var name in new[] { "Move", "Grab Move", "Climb", "Gravity", "Jump" })
            {
                var t = FindDeep(rig.transform, name);
                if (t != null) t.gameObject.SetActive(false);
            }
            // The pointer line runs straight along the controller's aim. XRI's default line bends toward whatever
            // it snaps to (a grab point, a UI element), which reads as the line not lining up with where you point.
            foreach (var curve in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.CurveVisualController>(true))
            {
                var so = new SerializedObject(curve);
                foreach (var prop in new[] { "m_SnapToSelectedAttachIfAvailable", "m_SnapToSnapVolumeIfAvailable", "m_ComputeMidPointWithComplexCurves" })
                {
                    var p = so.FindProperty(prop);
                    if (p != null) p.boolValue = false;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var cam = origin.Camera;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 120f;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            var camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            var camMgr = cam.gameObject.AddComponent<ARCameraManager>();
            camMgr.enabled = false;

            var planes = rig.AddComponent<ARPlaneManager>();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            planes.planePrefab = Prefab<GameObject>(Samples + "AR Starter Assets/Prefabs/AR Feathered Plane.prefab");
            planes.enabled = false;

            var playerRig = rig.AddComponent<PlayerRig>();
            playerRig.AutoWire();
            rig.AddComponent<LocomotionGate>();
            rig.AddComponent<HandModeController>();

            // Head-locked fade + boundary vignette
            var fade = Mesh("Fade Quad", cam.transform, L.quad, L.fadeMat, new Vector3(0, 0, 0.06f), null, new Vector3(0.3f, 0.3f, 1f));
            var fader = cam.gameObject.AddComponent<ScreenFader>();
            fader.quad = fade;
            var vig = Mesh("Boundary Vignette", cam.transform, L.quad, L.vignetteMat, new Vector3(0, 0, 0.065f), null, new Vector3(0.32f, 0.32f, 1f));
            vig.enabled = false;
            cam.gameObject.AddComponent<BoundaryWarning>().vignette = vig;

            // Joystick locomotion with a comfort vignette, and floor calibration
            var moveVig = Mesh("Move Vignette", cam.transform, L.quad, L.vignetteMat, new Vector3(0, 0, 0.063f), null, new Vector3(0.36f, 0.36f, 1f));
            moveVig.enabled = false;
            var loco = rig.AddComponent<SmoothLocomotion>();
            loco.vignette = moveVig;
            rig.AddComponent<FloorCalibration>();

            // Wrist inventory on the left controller
            var left = FindDeep(rig.transform, "Left Controller");
            var wrist = Go("Wrist Inventory", left, new Vector3(0f, -0.015f, -0.11f), new Vector3(0, 0, 0));
            var mapSocket = MakeSocket(L, wrist.transform, "Map Slot", new Vector3(-0.055f, 0.03f, 0f), new[] { ClueType.MapPiece, ClueType.PearlMap }, "MAP");
            var shellSocket = MakeSocket(L, wrist.transform, "Shell Slot", new Vector3(0f, 0.03f, 0f), new[] { ClueType.Shell }, "SHELL");
            var keySocket = MakeSocket(L, wrist.transform, "Key Slot", new Vector3(0.055f, 0.03f, 0f), new[] { ClueType.Key }, "KEY");
            wrist.AddComponent<WristHud>();

            // Editor simulator
            var simPrefab = Prefab<GameObject>(Samples + "XR Interaction Simulator/XR Interaction Simulator.prefab");
            if (simPrefab != null)
            {
                var sim = (GameObject)PrefabUtility.InstantiatePrefab(simPrefab);
                sim.AddComponent<SimulatorGuard>();
            }

            // ---------------------------------------------------------------- managers
            var managers = Go("Pearl Hunters Managers");
            var gm = managers.AddComponent<GameManager>();
            managers.AddComponent<AudioService>();
            managers.AddComponent<HapticsService>();
            var flow = managers.AddComponent<SceneFlow>();
            flow.underwaterScene = "PH_Underwater";
            managers.AddComponent<DebugConsole>();
            var scanner = managers.AddComponent<FloorScanner>();
            var env = managers.AddComponent<EnvironmentModeController>();
            env.xrCamera = cam;
            env.cameraManager = camMgr;
            env.planeManager = planes;
            env.session = arSession.GetComponent<ARSession>();
            var narratorGo = Go("Guide Voice", managers.transform);
            narratorGo.AddComponent<Narrator>();
            var ui = Go("UI", managers.transform);
            ui.AddComponent<UIManager>();
            var puzzle = Go("Sequence Puzzle", managers.transform);
            puzzle.AddComponent<SequencePuzzle>();

            // ---------------------------------------------------------------- virtual room
            var room = BuildVirtualRoom(L);
            var journey = managers.AddComponent<JourneyDirector>();
            JourneyBuilder.Build(L, room.transform, 2.5f, journey);
            env.virtualRoom = room;

            // ---------------------------------------------------------------- room content
            var content = Go("Room Content");
            env.roomContent = content;
            BuildPortal(L, content.transform);
            BuildGuide(L, content.transform);
            WorldDressing.GahwaTray(L, content.transform);

            var director = Go("Clue Director", content.transform).AddComponent<ClueDirector>();
            director.mapPiece = BuildMapPiece(L, content.transform);
            director.shell = BuildShell(L, content.transform);
            director.key = BuildKey(L, content.transform);
            director.pearlMap = BuildPearlMap(L, content.transform);
            director.mapSocket = mapSocket;
            director.shellSocket = shellSocket;
            director.keySocket = keySocket;
            var beam = Go("Hint Beam", director.transform).AddComponent<LineRenderer>();
            beam.sharedMaterial = L.beamMat;
            beam.widthMultiplier = 0.07f;
            beam.positionCount = 2;
            beam.useWorldSpace = true;
            beam.shadowCastingMode = ShadowCastingMode.Off;
            director.hintBeam = beam;

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[PearlHunters] Built " + ScenePath);
        }

        /// <summary>Adds a box collider so clue placement (and dropped items) can't end up inside furniture.</summary>
        static MeshRenderer Solid(MeshRenderer r)
        {
            if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<BoxCollider>();
            return r;
        }

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        // ================================================================== sockets

        static InventorySocket MakeSocket(AssetForge.Library L, Transform parent, string name, Vector3 pos, ClueType[] accepts, string label)
        {
            var go = Go(name, parent, pos);
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.05f;
            var ring = Mesh("Ring", go.transform, L.torusSmall, L.ringGlow, Vector3.zero, new Vector3(0, 0, 0), Vector3.one * 1.1f);
            var socket = go.AddComponent<InventorySocket>();
            socket.accepts = accepts;
            socket.slotRing = ring;
            var attach = Go("Attach", go.transform, new Vector3(0, 0.02f, 0));
            socket.attachTransform = attach.transform;

            var textGo = Go("Label", go.transform, new Vector3(0, -0.012f, -0.03f), new Vector3(60, 0, 0));
            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.text = label;
            tmp.fontSize = 0.12f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.93f, 0.8f, 0.9f);
            tmp.rectTransform.sizeDelta = new Vector2(0.06f, 0.02f);
            return socket;
        }

        // ================================================================== virtual majlis

        static GameObject BuildVirtualRoom(AssetForge.Library L)
        {
            var room = Go("Virtual Room (fallback)");
            float half = 2.5f, h = 2.8f;
            var floor = Mesh("Floor", room.transform, L.plank, L.woodMat, new Vector3(0, -0.02f, 0), null, new Vector3(half * 2 / 0.22f, 1f, half * 2 / 1.6f), false, true);
            floor.gameObject.AddComponent<BoxCollider>();
            var box = AssetDatabase.LoadAssetAtPath<Mesh>(AssetForge.Gen + "/Meshes/Plank.asset");
            // walls (unit box scaled from plank mesh is awkward; use dedicated boxes)
            var wallMesh = AssetForge.SaveMesh(ProcMesh.Box(Vector3.one), "UnitBox");
            var backrestMesh = AssetForge.SaveMesh(ProcMesh.RoundedBox(new Vector3(0.18f, 0.42f, 1.5f), 0.07f, 5, "Backrest"), "Backrest");
            var tableTopMesh = AssetForge.SaveMesh(ProcMesh.RoundedBox(new Vector3(0.8f, 0.05f, 0.5f), 0.018f, 4, "TableTop"), "TableTop");
            var legMesh = AssetForge.SaveMesh(ProcMesh.Lathe(new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0f), new Vector2(0.022f, 0.08f),
                new Vector2(0.026f, 0.16f), new Vector2(0.02f, 0.24f), new Vector2(0.028f, 0.26f), new Vector2(0.001f, 0.26f) }, 24, "TableLeg"), "TableLeg");
            // Walls and ceiling are real-size meshes (not a scaled unit cube) so their lightmap UVs
            // give the big faces most of the texels; a stretched cube bakes blocky, smeared shadows.
            var wallSlab = AssetForge.SaveMesh(ProcMesh.Box(new Vector3(half * 2, h, 0.1f)), "WallSlab");
            var ceilSlab = AssetForge.SaveMesh(ProcMesh.Box(new Vector3(half * 2, 0.1f, half * 2)), "CeilingSlab");
            var walls = new[]
            {
                Solid(Mesh("Wall S", room.transform, wallSlab, L.plasterMat, new Vector3(0, h / 2, -half), null, null, false, true)),
                Solid(Mesh("Wall E", room.transform, wallSlab, L.plasterMat, new Vector3(half, h / 2, 0), new Vector3(0, 90, 0), null, false, true)),
                Solid(Mesh("Wall W", room.transform, wallSlab, L.plasterMat, new Vector3(-half, h / 2, 0), new Vector3(0, 90, 0), null, false, true)),
                Mesh("Ceiling", room.transform, ceilSlab, L.ceilingMat, new Vector3(0, h, 0), null, null, false, true)
            };
            // North wall is built around a real window opening; the view beyond is 3D (WindowView).
            float ww = WindowView.Width, wh = WindowView.Height, wy = WindowView.CenterY;
            float sideW = half - ww / 2f, below = wy - wh / 2f, above = h - (wy + wh / 2f);
            var nSide = AssetForge.SaveMesh(ProcMesh.Box(new Vector3(sideW, h, 0.1f)), "WallN_Side");
            float dL = JourneyBuilder.DoorX - JourneyBuilder.DoorW / 2f, dR = JourneyBuilder.DoorX + JourneyBuilder.DoorW / 2f;
            var nBelow = AssetForge.SaveMesh(ProcMesh.Box(new Vector3(ww, below, 0.1f)), "WallN_Below");
            var nAbove = AssetForge.SaveMesh(ProcMesh.Box(new Vector3(ww, above, 0.1f)), "WallN_Above");
            var north = new[]
            {
                Solid(Mesh("Wall N Left", room.transform, nSide, L.plasterMat, new Vector3(-(ww / 2f + sideW / 2f), h / 2, half), null, null, false, true)),
                // right of the window: a pier, the doorway out to the terrace (JourneyBuilder), and the wall beyond
                Solid(Mesh("Wall N Pier", room.transform, AssetForge.SaveMesh(ProcMesh.Box(new Vector3(dL - ww / 2f, h, 0.1f)), "WallN_Pier"), L.plasterMat, new Vector3((ww / 2f + dL) / 2f, h / 2, half), null, null, false, true)),
                Solid(Mesh("Wall N Above Door", room.transform, AssetForge.SaveMesh(ProcMesh.Box(new Vector3(dR - dL, h - JourneyBuilder.DoorH, 0.1f)), "WallN_AboveDoor"), L.plasterMat, new Vector3((dL + dR) / 2f, (h + JourneyBuilder.DoorH) / 2f, half), null, null, false, true)),
                Solid(Mesh("Wall N Right", room.transform, AssetForge.SaveMesh(ProcMesh.Box(new Vector3(half - dR, h, 0.1f)), "WallN_Right"), L.plasterMat, new Vector3((dR + half) / 2f, h / 2, half), null, null, false, true)),
                Solid(Mesh("Wall N Below Window", room.transform, nBelow, L.plasterMat, new Vector3(0, below / 2f, half), null, null, false, true)),
                Solid(Mesh("Wall N Above Window", room.transform, nAbove, L.plasterMat, new Vector3(0, h - above / 2f, half), null, null, false, true)),
            };
            foreach (var w in walls) w.scaleInLightmap = 2f;
            foreach (var w in north) w.scaleInLightmap = 2f;
            WindowView.Build(L, room.transform, half + 0.05f);
            // Wooden ceiling beams (dandal)
            for (int i = -2; i <= 2; i++)
                Mesh("Beam", room.transform, wallMesh, L.woodMat, new Vector3(i * 1.0f, h - 0.1f, 0), null, new Vector3(0.12f, 0.12f, half * 2), false, true);
            // Skirting
            Mesh("Skirting", room.transform, wallMesh, L.woodMat, new Vector3((-half + dL) / 2f, 0.06f, half - 0.06f), null, new Vector3(dL + half, 0.12f, 0.03f), false, true);
            Mesh("Skirting", room.transform, wallMesh, L.woodMat, new Vector3((dR + half) / 2f, 0.06f, half - 0.06f), null, new Vector3(half - dR, 0.12f, 0.03f), false, true);

            // Sadu rug
            Mesh("Sadu Rug", room.transform, wallMesh, L.saduMat, new Vector3(0, 0.005f, 0.2f), null, new Vector3(2.6f, 0.01f, 1.7f), false, true);

            // Majlis seating along three walls
            for (int i = -1; i <= 1; i++)
            {
                Solid(Mesh("Cushion W", room.transform, L.cushion, L.cushionMat, new Vector3(-half + 0.3f, 0.09f, i * 1.6f), new Vector3(0, 90, 0), null, false, true));
                Solid(Mesh("Backrest W", room.transform, backrestMesh, L.cushionMat, new Vector3(-half + 0.12f, 0.39f, i * 1.6f), null, null, false, true));
                Solid(Mesh("Cushion E", room.transform, L.cushion, L.cushionMat, new Vector3(half - 0.3f, 0.09f, i * 1.6f), new Vector3(0, 90, 0), null, false, true));
                Solid(Mesh("Backrest E", room.transform, backrestMesh, L.cushionMat, new Vector3(half - 0.12f, 0.39f, i * 1.6f), null, null, false, true));
            }
            for (int i = -1; i <= 1; i += 2)
            {
                Solid(Mesh("Cushion S", room.transform, L.cushion, L.cushionMat, new Vector3(i * 1.4f, 0.09f, -half + 0.3f), null, null, false, true));
                Solid(Mesh("Backrest S", room.transform, backrestMesh, L.cushionMat, new Vector3(i * 1.4f, 0.39f, -half + 0.12f), new Vector3(0, 90, 0), null, false, true));
            }

            // Low table with dallah and cups
            var table = Go("Low Table", room.transform, new Vector3(-1.45f, 0, -1.05f));   // clear of the west cushion and the mabkhara
            Solid(Mesh("Top", table.transform, tableTopMesh, L.woodMat, new Vector3(0, 0.28f, 0), null, null, false, true));
            foreach (var p in new[] { new Vector2(-0.35f, -0.2f), new Vector2(0.35f, -0.2f), new Vector2(-0.35f, 0.2f), new Vector2(0.35f, 0.2f) })
                Mesh("Leg", table.transform, legMesh, L.woodMat, new Vector3(p.x, 0f, p.y), null, null, false, true);
            var tableDallah = PropModels.Place(PropModels.Dallah, "Dallah", table.transform, new Vector3(-0.15f, 0.305f, 0), new Vector3(0, -35f, 0), true);
            if (tableDallah != null)
            {
                var dc = tableDallah.AddComponent<CapsuleCollider>();
                dc.center = new Vector3(0, 0.2f, 0.02f); dc.radius = 0.09f; dc.height = 0.42f;
            }

            // Lanterns with warm baked light
            foreach (var p in new[] { new Vector3(1.76f, 0, 2.0f), new Vector3(-1.76f, 0, 2.0f) })   // beside the cushion ends, clear of the cushions and bolsters
            {
                var lan = Go("Lantern", room.transform, p, new Vector3(0, p.x > 0 ? 20f : -15f, 0));
                var model = PropModels.Place(PropModels.Lantern, "Lantern", lan.transform, Vector3.zero, null, true);
                var lanCol = lan.AddComponent<BoxCollider>(); lanCol.center = new Vector3(0, 0.26f, 0); lanCol.size = new Vector3(0.2f, 0.52f, 0.2f);
                PointLight("Lantern Light", lan.transform, new Vector3(0, 0.16f, 0), H("#FFB45C"), 1.6f, 4.5f, LightmapBakeType.Baked);
                // a small live light and a dancing flame on top of the baked glow
                var live = PointLight("Candle Flicker", lan.transform, new Vector3(0, 0.15f, 0), H("#FFB060"), 0.35f, 1.3f, LightmapBakeType.Realtime);
                var flame = model != null ? model.transform.Find("Flame") : null;
                if (flame != null)
                {
                    GameObjectUtility.SetStaticEditorFlags(flame.gameObject, 0);   // it moves, so no static batching
                    flame.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var glass = model != null ? model.transform.Find("Glass") : null;
                if (glass != null) glass.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var fl = lan.AddComponent<FlameFlicker>();
                fl.flame = flame; fl.light = live;
            }
            // Window glow (wind tower light)
            PointLight("Window Fill", room.transform, new Vector3(0, 1.8f, half - 0.6f), H("#FFE6C2"), 0.8f, 5f, LightmapBakeType.Baked);
            var sea = Go("Sea Beyond the Window", room.transform, new Vector3(0, 1.7f, half + 2f)).AddComponent<AmbientEmitter>();
            sea.loop = Sfx.HarbourLoop; sea.volume = 0.35f; sea.minDistance = 2f; sea.maxDistance = 12f;
            // Wall map frame (decor)
            var frame = Go("Framed Chart", room.transform, new Vector3(-half + 0.06f, 1.5f, 0), new Vector3(0, -90, 0));
            Mesh("Frame", frame.transform, wallMesh, L.woodMat, Vector3.zero, null, new Vector3(0.9f, 0.62f, 0.03f), false, true);
            var chart = Mesh("Chart", frame.transform, L.quad, L.mapFullMat, new Vector3(0, 0, -0.02f), null, new Vector3(0.8f, 0.52f, 1f), false, true);
            WorldDressing.ChartLabels(chart.transform, Vector2.one, 0.016f, true, 0.004f);
            WorldDressing.Majlis(L, room.transform, half, h);

            return room;
        }

        // ================================================================== portal + guide

        static void BuildPortal(AssetForge.Library L, Transform parent)
        {
            var root = Go("Portal", parent, new Vector3(0, 0, 2f));
            var pc = root.AddComponent<PortalController>();
            var ring = Mesh("Ring", root.transform, L.torusPortal, L.goldMat, new Vector3(0, 0.03f, 0));
            var swirl = Mesh("Swirl", root.transform, L.disc, L.portalSwirl, new Vector3(0, 0.02f, 0));
            var glowHalo = Mesh("Halo", root.transform, L.quad, L.halo, new Vector3(0, 0.25f, 0), new Vector3(90, 0, 0));
            var glow = root.AddComponent<GlowVisual>();
            glow.glowColor = H("#5FD3E6");
            glow.emissiveRenderers = new Renderer[] { ring };
            glow.halo = glowHalo;
            glow.haloMinScale = 1.2f;
            glow.haloMaxScale = 2.2f;
            pc.swirl = swirl.transform;
            pc.ring = ring.transform;
            pc.glow = glow;

            pc.idleParticles = Particles("Idle Motes", root.transform, L.sparkleMat, ps =>
            {
                var m = ps.main; m.startLifetime = 2.5f; m.startSpeed = 0.15f; m.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.03f);
                m.startColor = new Color(0.6f, 0.95f, 1f, 0.9f); m.maxParticles = 200; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.gravityModifier = -0.02f; m.loop = true; m.playOnAwake = true;
                var e = ps.emission; e.rateOverTime = 8f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.6f; s.rotation = new Vector3(90, 0, 0);
                var v = ps.velocityOverLifetime; v.enabled = true; v.orbitalY = 1.2f; v.space = ParticleSystemSimulationSpace.Local;
                var c = ps.colorOverLifetime; c.enabled = true; c.color = FadeInOut(Color.white);
            });
            pc.openBurst = Particles("Open Burst", root.transform, L.sparkleMat, ps =>
            {
                var m = ps.main; m.startLifetime = 1.6f; m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.6f); m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
                m.startColor = new Color(0.7f, 1f, 1f, 1f); m.maxParticles = 300; m.loop = false; m.playOnAwake = false;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 160) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 20; s.radius = 0.5f; s.rotation = new Vector3(-90, 0, 0);
                var c = ps.colorOverLifetime; c.enabled = true; c.color = FadeInOut(Color.white);
            });
            pc.portalLight = PointLight("Portal Light", root.transform, new Vector3(0, 0.4f, 0), H("#6FDDF0"), 0.3f, 3f, LightmapBakeType.Realtime);

            var seated = Go("Seated Entry", root.transform, new Vector3(0, 0.6f, 0));
            var bc = seated.AddComponent<BoxCollider>();
            bc.size = new Vector3(1.2f, 1.2f, 0.3f);
            pc.seatedInteractable = seated.AddComponent<XRSimpleInteractable>();
            pc.enterRadius = 0.55f;
        }

        static Gradient FadeInOut(Color c)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            return g;
        }

        static void BuildGuide(AssetForge.Library L, Transform parent)
        {
            var root = Go("Guide Spirit (Bu Saeed)", parent, new Vector3(-0.95f, 0, 2f));
            var body = Go("Body", root.transform);
            var renderers = GuideModel.Instantiate(body.transform, L.guideParts);
            if (renderers.Length == 0)
            {
                // Fallback if the sculpted model is missing: the procedural figure.
                var r = Mesh("Bu Saeed", body.transform, L.guideBody, L.guideParts[0], null, null, null, true);
                r.sharedMaterials = L.guideParts;
                renderers = new Renderer[] { r };
            }
            var mouth = Go("Mouth", body.transform, new Vector3(0, 1.62f, 0.1f));
            // on the rigged avatar the speech anchor rides the lip bone, so it follows his head as he gestures
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
                if (t.name == "Bip01 MUpperLip") { mouth.transform.SetParent(t, false); mouth.transform.localPosition = Vector3.zero; break; }
            // Aura sits behind him so it rims his silhouette instead of washing over the body.
            var halo = Mesh("Aura", body.transform, L.quad, L.halo, new Vector3(0, 1.05f, -0.35f), null, Vector3.one);
            var glow = root.AddComponent<GlowVisual>();
            glow.glowColor = H("#4FC3D9");
            // the spirit tint is on his clothes only: on skin and hair it turns him grey and flat
            glow.emissiveRenderers = System.Array.FindAll(renderers, r => r.name != "Skin" && r.name != "Beard" && r.name != "EyeWhite" && r.name != "Iris"
                && !(r is SkinnedMeshRenderer smr && smr.sharedMesh != null && GuideSpirit.Shape(smr.sharedMesh, "AK_25_JawOpen") >= 0));   // Rocketbox: real textures, no tint
            if (glow.emissiveRenderers.Length == 0) glow.emissiveRenderers = new Renderer[] { halo };
            glow.halo = halo;
            glow.haloMinScale = 1.2f;
            glow.haloMaxScale = 1.7f;
            glow.minEmission = 0.06f;   // a faint spirit tint at rest...
            glow.maxEmission = 0.35f;   // ...brightening a little while he speaks
            var motes = Particles("Spirit Motes", body.transform, L.sparkleMat, ps =>
            {
                var m = ps.main; m.startLifetime = 3f; m.startSpeed = 0.05f; m.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
                m.startColor = new Color(0.6f, 0.95f, 1f, 0.8f); m.maxParticles = 80; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.gravityModifier = -0.01f; m.loop = true; m.playOnAwake = true;
                var e = ps.emission; e.rateOverTime = 10f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Mesh; s.mesh = L.guideBody;
                var c = ps.colorOverLifetime; c.enabled = true; c.color = FadeInOut(Color.white);
            });
            var g = root.AddComponent<GuideSpirit>();
            g.body = body.transform;
            g.mouth = mouth.transform;
            g.glow = glow;
            g.motes = motes;
        }

        // ================================================================== clues

        static ClueItem ClueRoot(AssetForge.Library L, Transform parent, string name, ClueType type, Color glowColor, Collider colliderTemplate,
            out GameObject root, bool hotCold = true)
        {
            root = Go(name, parent, new Vector3(0, 1, 1));
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
            var grab = root.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.farAttachMode = InteractableFarAttachMode.Near;
            grab.retainTransformParent = false;
            var glow = root.AddComponent<GlowVisual>();
            glow.glowColor = glowColor;
            var clue = root.AddComponent<ClueItem>();
            clue.type = type;
            if (hotCold) root.AddComponent<HotColdHint>();
            root.AddComponent<ScaleWhileHeld>();
            var halo = Mesh("Halo", root.transform, L.quad, L.halo);
            glow.halo = halo;
            clue.sparkle = Particles("Sparkle", root.transform, L.sparkleMat, ps =>
            {
                var m = ps.main; m.startLifetime = 0.8f; m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f); m.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.025f);
                m.startColor = glowColor; m.maxParticles = 80; m.loop = false; m.playOnAwake = false;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.05f;
                var c = ps.colorOverLifetime; c.enabled = true; c.color = FadeInOut(Color.white);
            });
            return clue;
        }

        static void FinishGlow(GameObject root, params Renderer[] renderers)
        {
            root.GetComponent<GlowVisual>().emissiveRenderers = renderers;
        }

        // Okabe-Ito colour-blind safe glow colours, plus distinct shapes per clue.
        static ClueItem BuildMapPiece(AssetForge.Library L, Transform parent)
        {
            var clue = ClueRoot(L, parent, "Clue - Map Piece", ClueType.MapPiece, H("#E69F00"), null, out var root);
            var paper = Mesh("Paper", root.transform, L.parchmentMesh, L.mapMat, Vector3.zero, new Vector3(0, 180, 0));
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.22f, 0.16f, 0.04f);
            clue.unfoldVisual = paper.transform;
            FinishGlow(root, paper);
            return clue;
        }

        static ClueItem BuildShell(AssetForge.Library L, Transform parent)
        {
            var clue = ClueRoot(L, parent, "Clue - Shell", ClueType.Shell, H("#56B4E9"), null, out var root);
            var bottom = Mesh("Lower Valve", root.transform, L.valve, L.shellMat, Vector3.zero, new Vector3(180, 0, 0));
            var top = Mesh("Upper Valve", root.transform, L.valve, L.shellMat, new Vector3(0.07f, 0.005f, 0), new Vector3(0, 0, 25), null);
            top.transform.localPosition = new Vector3(-0.02f, 0.006f, 0);
            var inner = Mesh("Nacre", root.transform, L.valve, L.nacreMat, new Vector3(0, -0.002f, 0), new Vector3(180, 0, 0), Vector3.one * 0.92f);
            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.08f;
            FinishGlow(root, bottom, top, inner);
            return clue;
        }

        static ClueItem BuildKey(AssetForge.Library L, Transform parent)
        {
            var clue = ClueRoot(L, parent, "Clue - Key", ClueType.Key, H("#F0E442"), null, out var root);
            var key = Mesh("Key", root.transform, L.keyMesh, L.keyMat, Vector3.zero, null, Vector3.one * 1.3f);
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.06f, 0.06f, 0.22f);
            FinishGlow(root, key);
            return clue;
        }

        static ClueItem BuildPearlMap(AssetForge.Library L, Transform parent)
        {
            var clue = ClueRoot(L, parent, "Clue - Pearl Map", ClueType.PearlMap, H("#CC79A7"), null, out var root, hotCold: false);
            var paper = Mesh("Paper", root.transform, L.parchmentFullMesh, L.mapFullMat, Vector3.zero, new Vector3(0, 180, 0));
            WorldDressing.ChartLabels(paper.transform, new Vector2(0.3f, 0.22f), 0.0055f, true, 0.012f);
            var shell = Mesh("Shell Seal", root.transform, L.valve, L.nacreMat, new Vector3(0.11f, -0.07f, -0.01f), new Vector3(-90, 0, 0), Vector3.one * 0.5f);
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.3f, 0.22f, 0.04f);
            FinishGlow(root, paper, shell);
            return clue;
        }
    }
}
