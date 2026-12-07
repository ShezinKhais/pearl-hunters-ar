using PearlHunters.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using static PearlHunters.EditorTools.SceneKit;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// Places the four hands-on heritage moments within arm's reach of the teleport anchors:
    /// the seib's rope at arrival, the nahham's drum and the fattam at the wreck, and the oyster
    /// set at the treasure spot. Also wires the underwater audio mix and the Sonniss sound overrides.
    /// </summary>
    public static class MomentsBuilder
    {
        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        public static void Build(AssetForge.Library L, Transform parent, System.Func<float, float, float> ground,
            Vector3 a1, Vector3 a2, Vector3 a3, Vector3 wreckPos, Vector3 chestPos)
        {
            var root = Go("Heritage Moments", parent);
            Vector3 Fwd(Vector3 from, Vector3 to) { var d = to - from; d.y = 0; return d.normalized; }
            Vector3 Right(Vector3 f) => Vector3.Cross(Vector3.up, f);
            Vector3 G(Vector3 p, float lift = 0f) => new Vector3(p.x, ground(p.x, p.z) + lift, p.z);

            // ------------------------------------------------ 1. Seib's rope (arrival)
            {
                var f = Fwd(a1, a2);
                var pos = G(a1 + f * 0.7f + Right(f) * 0.35f);
                var go = Go("Moment - Seib's Rope", root.transform, pos);
                var handle = Go("Handle", go.transform, new Vector3(0, 1.3f, 0));
                Mesh("Grip", handle.transform, L.torusSmall, L.ropeMat, Vector3.zero, new Vector3(90, 0, 0), Vector3.one * 3.5f);
                var rope = Mesh("Rope", handle.transform, L.mast, L.ropeMat, new Vector3(0, 0.09f, 0), null, new Vector3(0.14f, 1.9f, 0.14f));
                var col = handle.AddComponent<SphereCollider>();
                col.radius = 0.14f;
                handle.AddComponent<XRSimpleInteractable>();
                var m = handle.AddComponent<SeibRopeMoment>();
                Moment(L, m, handle.transform, "seib_rope", "seib", H("#F2D18B"), 0.2f, 0.5f);
                m.rope = handle.transform;
                m.bubbles = Bubbles(L, handle.transform, 60);
            }

            // ------------------------------------------------ 2. Nahham's drum (wreck)
            {
                var f = Fwd(a2, wreckPos);
                var pos = G(a2 + f * 0.8f - Right(f) * 0.25f);
                Pedestal(L, root.transform, pos, 0.72f);
                var go = Go("Moment - Nahham's Drum", root.transform, pos + Vector3.up * 0.8f);
                go.transform.rotation = Quaternion.LookRotation(-f) * Quaternion.Euler(-60f, 0, 0);
                var drumMesh = AssetForge.SaveMesh(ProcMesh.Lathe(new[] {
                    new Vector2(0.17f, 0f), new Vector2(0.2f, 0.005f), new Vector2(0.2f, 0.07f), new Vector2(0.185f, 0.075f), new Vector2(0.17f, 0.07f) }, 32, "FrameDrum"), "FrameDrum");
                Mesh("Frame", go.transform, drumMesh, L.chestWoodMat, new Vector3(0, -0.035f, 0), new Vector3(90, 0, 0));
                var skinMat = AssetForge.Lit("DrumSkin", H("#E8D5AE"), null, 0.2f, emissive: true, doubleSided: true);
                var skin = Mesh("Skin", go.transform, L.disc, skinMat, new Vector3(0, 0, -0.04f), new Vector3(-90, 0, 0), Vector3.one * 0.31f);
                var col = go.AddComponent<SphereCollider>();
                col.radius = 0.22f;
                go.AddComponent<XRSimpleInteractable>();
                var m = go.AddComponent<DrumMoment>();
                m.skin = skin.transform;
                Moment(L, m, go.transform, "nahma", "yamal", H("#F2D18B"), 0.4f, 0.9f, skin);
            }

            // ------------------------------------------------ 3. Fattam nose clip (wreck)
            {
                var f = Fwd(a2, wreckPos);
                var pos = G(a2 + f * 0.55f + Right(f) * 0.6f);
                Pedestal(L, root.transform, pos, 0.85f);
                var go = Go("Moment - Fattam", root.transform, pos + Vector3.up * 0.9f);
                var clipMesh = new ProcMesh.Builder();
                clipMesh.Append(ProcMesh.Torus(0.022f, 0.006f, 20, 6), Matrix4x4.TRS(new Vector3(-0.012f, 0, 0), Quaternion.Euler(0, 0, 90), new Vector3(1f, 1f, 0.6f)));
                clipMesh.Append(ProcMesh.Torus(0.022f, 0.006f, 20, 6), Matrix4x4.TRS(new Vector3(0.012f, 0, 0), Quaternion.Euler(0, 0, 90), new Vector3(1f, 1f, 0.6f)));
                clipMesh.Append(ProcMesh.Box(new Vector3(0.03f, 0.008f, 0.012f)), Matrix4x4.Translate(new Vector3(0, 0.02f, 0)));
                var mesh = AssetForge.SaveMesh(clipMesh.Build("Fattam"), "Fattam");
                var shellMat = AssetForge.Lit("TurtleShell", H("#7A4E2A"), null, 0.7f, emissive: true);
                var r = Mesh("Clip", go.transform, mesh, shellMat, Vector3.zero, null, Vector3.one * 1.6f);
                Grabbable(go, 0.07f);
                var m = go.AddComponent<NoseClipMoment>();
                m.breathBubbles = Bubbles(L, root.transform, 40);
                Moment(L, m, go.transform, "fattam", "fattam", H("#F2D18B"), 0.25f, 0.6f, r);
            }

            // ------------------------------------------------ 4. Oyster set (treasure spot)
            {
                var f = Fwd(a3, chestPos);
                var basePos = G(a3 + f * 0.55f - Right(f) * 0.75f);
                Pedestal(L, root.transform, basePos, 0.82f, 1.3f);
                for (int i = 0; i < 3; i++)
                {
                    var pos = basePos + Vector3.up * 0.88f + f * ((i - 1) * 0.17f);
                    var go = Go("Moment - Oyster " + (i + 1), root.transform, pos, new Vector3(0, Random.Range(0f, 360f), 0));
                    var bottom = Mesh("Lower Valve", go.transform, L.valve, L.shellMat, Vector3.zero, new Vector3(180, 0, 0));
                    var hinge = Go("Hinge", go.transform, new Vector3(-0.07f, 0.004f, 0));
                    var top = Mesh("Upper Valve", hinge.transform, L.valve, L.shellMat, new Vector3(0.07f, 0, 0));
                    Mesh("Nacre", go.transform, L.valve, L.nacreMat, new Vector3(0, -0.001f, 0), new Vector3(180, 0, 0), Vector3.one * 0.9f);
                    var pearl = Mesh("Pearl", go.transform, L.pearl, L.pearlMat, new Vector3(0, 0.012f, 0), null, Vector3.one * 0.35f);
                    Grabbable(go, 0.08f);
                    var m = go.AddComponent<OysterMoment>();
                    m.topValve = hinge.transform;
                    m.pearl = pearl.gameObject;
                    m.holdsPearl = false;
                    Moment(L, m, go.transform, "oysters", "oyster", H("#F2D18B"), 0.2f, 0.45f, bottom, top);
                }
            }

            // ------------------------------------------------ underwater mix
            var mix = Go("Underwater Audio Mix", parent, a2 + Vector3.up * 2f);
            var zone = mix.AddComponent<AudioReverbZone>();
            zone.reverbPreset = AudioReverbPreset.Underwater;
            zone.minDistance = 25f;
            zone.maxDistance = 60f;
            mix.AddComponent<UnderwaterAudio>();
        }

        static void Moment(AssetForge.Library L, HeritageMoment m, Transform at, string id, string fact, Color glowColor,
            float haloMin, float haloMax, params Renderer[] emissive)
        {
            m.momentId = id;
            m.factId = fact;
            var halo = Mesh("Halo", at, L.quad, L.halo);
            var glow = m.gameObject.GetComponent<GlowVisual>();
            if (glow == null) glow = m.gameObject.AddComponent<GlowVisual>();
            glow.glowColor = glowColor;
            glow.emissiveRenderers = emissive ?? new Renderer[0];
            glow.halo = halo;
            glow.haloMinScale = haloMin;
            glow.haloMaxScale = haloMax;
            m.glow = glow;
            m.sparkle = Particles("Sparkle", at, L.sparkleMat, ps =>
            {
                var main = ps.main; main.startLifetime = 1f; main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.03f); main.startColor = glowColor; main.loop = false; main.playOnAwake = false;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 50) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.08f;
            });
        }

        static void Grabbable(GameObject go, float radius)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var col = go.AddComponent<SphereCollider>();
            col.radius = radius;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
        }

        static void Pedestal(AssetForge.Library L, Transform parent, Vector3 groundPos, float top, float width = 1f)
        {
            // Rock mesh: radius 0.5 squashed to 0.6 in Y, so half-height is 0.3 per unit of scale.
            var r = Mesh("Rock Ledge", parent, L.rocks[1], L.rockMat, groundPos, new Vector3(0, Random.Range(0f, 360f), 0),
                new Vector3(0.75f * width, top / 0.3f, 0.65f * width), true, true);
            r.gameObject.AddComponent<MeshCollider>().sharedMesh = L.rocks[1];
        }

        static ParticleSystem Bubbles(AssetForge.Library L, Transform parent, int count)
        {
            return Particles("Bubble Burst", parent, L.bubbleMat, ps =>
            {
                var m = ps.main; m.startLifetime = 3f; m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.05f); m.loop = false; m.playOnAwake = false;
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = ps.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 15; s.radius = 0.06f; s.rotation = new Vector3(-90, 0, 0);
                var n = ps.noise; n.enabled = true; n.strength = 0.3f;
            });
        }

        /// <summary>Maps real recordings (curated from the Sonniss GDC bundles) onto the game's sound cues.</summary>
        public static void BuildSfxOverrides()
        {
            const string dir = AssetForge.Root + "/Audio/Sonniss/";
            var map = new (Sfx sfx, string file)[]
            {
                (Sfx.UnderwaterAmbienceLoop, "underwater_bed_loop"),
                (Sfx.BubblesLoop, "bubbles_loop"),
                (Sfx.CreakLoop, "wreck_creak_loop"),
                (Sfx.HarbourLoop, "shore_loop"),
                (Sfx.PortalEnter, "plunge"),
                (Sfx.PortalOpen, "water_rise"),
                (Sfx.Teleport, "water_swish"),
                (Sfx.WaterBurst, "water_burst"),
                (Sfx.ChestUnlock, "latch"),
                (Sfx.CoinsSpill, "coins"),
                (Sfx.ShellOpen, "shell_snap"),
                (Sfx.RopeTug, "rope_run"),
                (Sfx.BreathIn, "breath_in"),
                (Sfx.Gasp, "gasp"),
                (Sfx.ChestCreak, "chest_creak"),
                (Sfx.MapUnfold, "page_turn"),
                (Sfx.PageTurn, "page_turn"),
                (Sfx.UiClick, "ui_click"),
                (Sfx.WoodKnock, "wood_knock"),
            };
            var asset = ScriptableObject.CreateInstance<SfxOverrides>();
            asset.name = "SfxOverrides";
            foreach (var (sfx, file) in map)
            {
                var path = dir + file + ".wav";
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) { Debug.LogWarning("[PearlHunters] Missing curated clip " + path); continue; }
                var s = imp.defaultSampleSettings;
                bool loop = file.EndsWith("_loop");
                s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                imp.defaultSampleSettings = s;
                imp.forceToMono = true;
                imp.SaveAndReimport();
                asset.entries.Add(new SfxOverrides.Entry { sfx = sfx, clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path) });
            }
            AssetForge.EnsureDir(AssetForge.Root + "/Resources/PearlHunters");
            AssetForge.Save(asset, AssetForge.Root + "/Resources/PearlHunters/SfxOverrides.asset");
        }
    }
}
