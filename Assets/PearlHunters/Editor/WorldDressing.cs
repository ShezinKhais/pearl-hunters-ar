using System;
using PearlHunters.Environment;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using static PearlHunters.EditorTools.SceneKit;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// World building on top of the base scenes: Gulf sea life, seagrass meadows, more reef, ridges,
    /// pottery, the anchor, the lost pearls and the sea surface underwater; and in the majlis the palm
    /// ceiling, bolsters, mandoos, mabkhara, model dhow, Gulf window view, barjeel vent, gahwa tray and chart labels.
    /// </summary>
    public static class WorldDressing
    {
        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        // ================================================================== underwater

        public static void Underwater(AssetForge.Library L, Transform world, Transform env, Func<float, float, float> ground,
            Func<float, float, float, bool> clear, Vector3 a1, Vector3 a2, Vector3 a3, Vector3 wreckPos, Vector3 chestPos, int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Vector3 G(float x, float z, float lift = 0f) => new Vector3(x, ground(x, z) + lift, z);

            // ---- the sunlit surface overhead
            var surface = Go("Sea Surface", env, new Vector3(0, 12.5f, 4f)).AddComponent<WaterSurface>();
            surface.layerA = Mesh("Surface A", surface.transform, L.quad, L.surfaceMat, Vector3.zero, new Vector3(-90, 0, 0), new Vector3(160, 160, 1));
            surface.layerB = Mesh("Surface B", surface.transform, L.quad, L.surfaceMat, new Vector3(0, 0.15f, 0), new Vector3(-90, 0, 0), new Vector3(160, 160, 1));
            surface.tiling = 22f;

            // ---- reef ridges framing the basin
            var ridges = Go("Reef Ridges", world);
            for (int i = 0; i < 9; i++)
            {
                float ang = i / 9f * Mathf.PI * 2f + R(-0.15f, 0.15f);
                float rad = R(15f, 18f);
                float x = Mathf.Cos(ang) * rad, z = 5f + Mathf.Sin(ang) * rad * 0.9f;
                var r = Mesh("Ridge", ridges.transform, L.ridges[i % L.ridges.Length], L.rockMat, G(x, z, -0.4f),
                    new Vector3(R(-5, 5), -ang * Mathf.Rad2Deg + 90f, R(-4, 4)), Vector3.one, true, true);
                r.receiveShadows = true;
            }

            // ---- seagrass meadow where the dugong grazes
            var meadowCenter = new Vector3(7.5f, 0, 1.5f);
            var meadow = Go("Seagrass Meadow", world);
            for (int i = 0; i < 26; i++)
            {
                float x = meadowCenter.x + R(-4.5f, 4.5f), z = meadowCenter.z + R(-3.5f, 4f);
                if (!clear(x, z, 1.3f)) continue;
                var g = Mesh("Seagrass", meadow.transform, L.seagrass[i % L.seagrass.Length], L.seagrassMat, G(x, z, -0.02f),
                    new Vector3(0, R(0, 360), 0), Vector3.one * R(0.9f, 1.6f));
                var sway = g.gameObject.AddComponent<AmbientMotion>();
                sway.mode = AmbientMotion.Mode.Sway; sway.amount = 4f; sway.speed = R(0.2f, 0.35f); sway.axis = Vector3.right;
            }

            // ---- more reef: table corals, tube sponges, anemones
            var reef = Go("Reef Detail", world);
            for (int i = 0; i < 34; i++)
            {
                float x = R(-11, 11), z = R(-4, 16);
                if (!clear(x, z, 1.6f)) continue;
                var pos = G(x, z, -0.03f);
                switch (i % 3)
                {
                    case 0:
                        Mesh("Table Coral", reef.transform, L.tableCoral, L.tableCoralMat, pos, new Vector3(0, R(0, 360), 0), Vector3.one * R(0.8f, 1.6f), true, true);
                        break;
                    case 1:
                        Mesh("Tube Sponges", reef.transform, L.sponges[i % L.sponges.Length], L.spongeMat, pos, new Vector3(0, R(0, 360), 0), Vector3.one * R(0.9f, 1.5f), false, true);
                        break;
                    default:
                        var an = Mesh("Anemone", reef.transform, L.anemone, L.anemoneMat, pos, new Vector3(0, R(0, 360), 0), Vector3.one * R(1f, 1.6f));
                        var pulse = an.gameObject.AddComponent<AmbientMotion>();
                        pulse.mode = AmbientMotion.Mode.Pulse; pulse.amount = 0.05f; pulse.speed = R(0.2f, 0.4f);
                        break;
                }
            }

            // ---- pottery and the anchor near the wreck
            var cargo = Go("Spilled Cargo", world);
            for (int i = 0; i < 6; i++)
            {
                float x = wreckPos.x + R(-0.5f, 3.2f), z = wreckPos.z + R(-3f, 3f);
                if (!clear(x, z, 1.2f)) continue;
                bool tipped = i % 2 == 0;
                Mesh("Jahla", cargo.transform, L.jar, L.clayMat, G(x, z, tipped ? 0.12f : -0.05f),
                    new Vector3(tipped ? R(70, 100) : R(-8, 8), R(0, 360), 0), Vector3.one * R(0.9f, 1.2f), true, true);
            }
            Mesh("Dhow Anchor", cargo.transform, L.anchor, L.ironMat, G(wreckPos.x + 3.6f, wreckPos.z + 1.2f, 0.05f), new Vector3(74, 30, 0), Vector3.one, true, true);

            // ---- sea life
            var life = Go("Sea Life", env);
            WildlifeModels.Turtle(life.transform, "Green Turtle", new Vector3(1f, 3.2f, 6f), new Vector3(6f, 0.8f, 5f), 0.35f, 0f, 1.0f, Color.white);
            WildlifeModels.Turtle(life.transform, "Hawksbill Turtle", new Vector3(-3f, 2.2f, 10f), new Vector3(4f, 0.5f, 3.5f), 0.28f, 0.5f, 0.8f, H("#F2CC92"));
            WildlifeModels.Ray(life.transform, "Stingray A", new Vector3(2f, 0.6f, 3f), new Vector3(5f, 0.1f, 4f), 0.45f, 0f);
            WildlifeModels.Ray(life.transform, "Stingray B", new Vector3(-4f, 0.5f, 12f), new Vector3(3.5f, 0.1f, 3f), 0.4f, 0.4f);
            var dugong = Go("Dugong", life.transform);
            WildlifeModels.Dugong(dugong.transform);
            var swim = dugong.AddComponent<CreatureSwim>();
            swim.center = new Vector3(meadowCenter.x, ground(meadowCenter.x, meadowCenter.z) + 0.9f, meadowCenter.z);
            swim.radius = new Vector3(3.5f, 0.25f, 2.5f);
            swim.speed = 0.3f;
            swim.bank = 6f;
            swim.avoidRadius = 2.5f;
            var sight = dugong.AddComponent<SightingMoment>();
            sight.factId = "dugong";
            sight.line = "dugong_seen";

            var fish = Go("Fish (more)", env);
            var hammour = WildlifeModels.FishOf("Hammour"); var sardine = WildlifeModels.FishOf("Sardine");
            School(fish.transform, "Hammour", hammour.mesh, hammour.mat, wreckPos + new Vector3(0.5f, 1.2f, 0), 3, 0.65f, new Vector3(2.5f, 0.3f, 2f), 0.25f, 11);
            School(fish.transform, "Sardine Shoal", sardine.mesh, sardine.mat, new Vector3(-1f, 4.5f, 4f), 60, 0.12f, new Vector3(6f, 1f, 5f), 0.9f, 12, 2.2f);

            // ---- the crew's five lost pearls, each within reach of an anchor ring
            var pearls = Go("Lost Pearls", world);
            var spots = new[]
            {
                a1 + new Vector3(-0.8f, 0, 0.5f), a1 + new Vector3(0.6f, 0, -0.7f),
                a2 + new Vector3(0.9f, 0, -0.4f),
                a3 + new Vector3(0.9f, 0, 0.2f), a3 + new Vector3(-0.4f, 0, -0.8f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var p = spots[i];
                var shell = Mesh("Open Shell", pearls.transform, L.valve, L.nacreMat, G(p.x, p.z, 0.02f), new Vector3(180, R(0, 360), 0), Vector3.one * 1.2f, false, true);
                var go = Go("Lost Pearl " + (i + 1), pearls.transform, G(p.x, p.z, 0.07f));
                var r = Mesh("Pearl", go.transform, L.pearl, L.pearlMat, Vector3.zero, null, Vector3.one * 0.5f);
                var halo = Mesh("Glint", go.transform, L.quad, L.halo);
                var glow = go.AddComponent<GlowVisual>();
                glow.glowColor = H("#FFF4DA");
                glow.emissiveRenderers = new Renderer[] { r };
                glow.halo = halo;
                glow.haloMinScale = 0.06f;
                glow.haloMaxScale = 0.4f;
                var col = go.AddComponent<SphereCollider>();
                col.radius = 0.09f;
                go.AddComponent<XRSimpleInteractable>();
                var lp = go.AddComponent<LoosePearl>();
                lp.glow = glow;
            }
        }

        static void School(Transform parent, string name, Mesh mesh, Material mat, Vector3 center, int count, float length, Vector3 loop, float speed, int seed, float spread = 0.9f)
        {
            var s = Go(name, parent, center).AddComponent<FishSchool>();
            s.fishMesh = mesh; s.material = mat; s.count = count; s.fishLength = length; s.loopRadius = loop; s.speed = speed; s.seed = seed; s.spread = spread;
        }

        static void Turtle(AssetForge.Library L, Transform parent, string name, Vector3 center, Vector3 radius, float speed, float phase)
        {
            var root = Go(name, parent, center);
            Mesh("Shell", root.transform, L.turtleBody, L.turtleShellMat);
            var flaps = new CreatureSwim.Flap[4];
            int k = 0;
            foreach (var s in new[] { -1f, 1f })
            {
                var front = Go("Front Flipper", root.transform, new Vector3(s * 0.24f, -0.02f, 0.18f), new Vector3(0, s < 0 ? 180 : 0, -10f * s));
                Mesh("Flipper", front.transform, L.flipperFront, L.turtleSkinMat);
                flaps[k++] = new CreatureSwim.Flap { part = front.transform, axis = Vector3.forward, amplitude = 32f, phase = 0f };
                var back = Go("Back Flipper", root.transform, new Vector3(s * 0.18f, -0.03f, -0.32f), new Vector3(0, s < 0 ? 215 : -35, 0));
                Mesh("Flipper", back.transform, L.flipperBack, L.turtleSkinMat);
                flaps[k++] = new CreatureSwim.Flap { part = back.transform, axis = Vector3.forward, amplitude = 14f, phase = 0.25f };
            }
            var swim = root.AddComponent<CreatureSwim>();
            swim.center = center; swim.radius = radius; swim.speed = speed; swim.flapSpeed = 0.35f; swim.flaps = flaps; swim.phaseOffset = phase;
        }

        static void Ray(AssetForge.Library L, Transform parent, string name, Vector3 center, Vector3 radius, float speed, float phase)
        {
            var root = Go(name, parent, center);
            Mesh("Body", root.transform, L.rayBody, L.rayMat);
            var flaps = new CreatureSwim.Flap[2];
            int k = 0;
            foreach (var s in new[] { -1f, 1f })
            {
                var wing = Go("Wing", root.transform, new Vector3(s * 0.15f, 0, 0), Vector3.zero, new Vector3(s, 1, 1));
                Mesh("Wing", wing.transform, L.rayWing, L.rayMat);
                flaps[k++] = new CreatureSwim.Flap { part = wing.transform, axis = Vector3.forward, amplitude = 18f * s, phase = 0f };
            }
            var swim = root.AddComponent<CreatureSwim>();
            swim.center = center; swim.radius = radius; swim.speed = speed; swim.flapSpeed = 0.5f; swim.flaps = flaps; swim.bank = 18f; swim.phaseOffset = phase;
        }

        // ================================================================== majlis

        public static void Majlis(AssetForge.Library L, Transform room, float half, float h)
        {
            // Palm-frond matting (arish) on the ceiling, between the existing beams
            Mesh("Arish Ceiling", room, L.quad, L.palmMat, new Vector3(0, h - 0.051f, 0), new Vector3(-90, 0, 0), new Vector3(half * 2, half * 2, 1), false, true);

            // Masnad bolsters in front of the backrests
            for (int i = -1; i <= 1; i++)
            {
                Mesh("Masnad W", room, L.bolster, L.cushionMat, new Vector3(-half + 0.32f, 0.29f, i * 1.6f), new Vector3(0, 90, 0), null, false, true);
                Mesh("Masnad E", room, L.bolster, L.cushionMat, new Vector3(half - 0.32f, 0.29f, i * 1.6f), new Vector3(0, 90, 0), null, false, true);
            }
            foreach (var x in new[] { -1.4f, 1.4f })
                Mesh("Masnad S", room, L.bolster, L.cushionMat, new Vector3(x, 0.29f, -half + 0.32f), null, null, false, true);

            // Mandoos chest against the south wall between the two sofas, clear of everything. Lift the lid: the family's keepsakes
            // are inside (and sometimes one of the treasures).
            var mandoos = Go("Mandoos", room, new Vector3(0f, 0, -half + 0.33f), new Vector3(0, 180f, 0));   // south wall, between the sofas, facing the room
            var bodyMesh = AssetForge.SaveMesh(ProcProps.MandoosHollowBody(), "MandoosBodyOpen");
            Mesh("Chest", mandoos.transform, bodyMesh, L.mandoosWoodMat, null, null, null, false, true);
            var velvet = AssetForge.Lit("MandoosVelvet", H("#6E1622"), null, 0.15f);
            Mesh("Lining", mandoos.transform, AssetForge.SaveMesh(ProcProps.MandoosLining(), "MandoosLining"), velvet, null, null, null, false, true);
            // the chest's walls and floor are solid, so keepsakes rest inside it and can be dropped back in
            var walls = Go("Chest Walls", mandoos.transform);
            void Wall(Vector3 c, Vector3 sz) { var bc = walls.AddComponent<BoxCollider>(); bc.center = c; bc.size = sz; }
            Wall(new Vector3(0, 0.08f, 0), new Vector3(0.9f, 0.04f, 0.5f));
            Wall(new Vector3(0, 0.285f, 0.2325f), new Vector3(0.9f, 0.45f, 0.035f));
            Wall(new Vector3(-0.4325f, 0.285f, 0), new Vector3(0.035f, 0.45f, 0.5f));
            Wall(new Vector3(0.4325f, 0.285f, 0), new Vector3(0.035f, 0.45f, 0.5f));
            var brass = Mesh("Brass", mandoos.transform, L.mandoosBrass, L.brassMat, null, null, null, false, true);
            var hinge = Go("Lid Hinge", mandoos.transform, new Vector3(0, 0.51f, 0.265f));
            var lidMesh = AssetForge.SaveMesh(ProcProps.MandoosLid(), "MandoosLid");
            Mesh("Lid", hinge.transform, lidMesh, L.mandoosWoodMat, null, null, null, true);
            var lidCol = hinge.AddComponent<BoxCollider>(); lidCol.center = new Vector3(0, 0.05f, -0.265f); lidCol.size = new Vector3(0.93f, 0.1f, 0.53f);
            // keepsakes on the bottom of the chest: folded cloth, a gold necklace, an attar bottle, letters from the sea
            // keepsakes on the velvet floor, deep inside: each can be picked up, turned over and read about
            var inside = Go("Keepsakes", mandoos.transform, new Vector3(0, 0.104f, 0));
            MakeKeepsake(Mesh("Folded Sadu Cloth", inside.transform, AssetForge.SaveMesh(ProcMesh.RoundedBox(new Vector3(0.26f, 0.05f, 0.2f), 0.012f, 3), "FoldedCloth"), L.saduMat, new Vector3(-0.22f, 0.026f, 0.04f)),
                "Sadu cloth", "Woven by Bedouin women from goat and camel hair, in red, black and white bands. Kept for guests and for weddings.", 0.4f);
            MakeKeepsake(Mesh("Gold Necklace", inside.transform, AssetForge.SaveMesh(ProcProps.Necklace(), "Necklace"), L.goldMat, new Vector3(0.04f, 0.006f, -0.05f), new Vector3(0, 15f, 0)),
                "Murtaesha (gold necklace)", "Gold for a bride. Pearling families turned a good season into gold, which kept its worth when the pearl trade fell.", 0.1f);
            MakeKeepsake(Mesh("Attar Bottle", inside.transform, L.jar, L.goldMat, new Vector3(0.17f, 0f, 0.1f), null, Vector3.one * 0.18f),
                "Attar", "Perfume oil of rose and oud, dabbed on for Eid and to welcome guests. One small bottle could cost a diver a month's share.", 0.15f);
            MakeKeepsake(Mesh("Letters from the Sea", inside.transform, AssetForge.SaveMesh(ProcMesh.RoundedBox(new Vector3(0.16f, 0.018f, 0.11f), 0.004f, 2), "LetterBundle"), L.mapMat, new Vector3(0.28f, 0.009f, -0.06f), new Vector3(0, -12f, 0)),
                "Letters from the sea", "Bu Saeed's letters to Mariam from the pearl banks, carried home by passing boats and read again all summer.", 0.1f);
            var chest = hinge.AddComponent<MandoosChest>();
            chest.lid = hinge.transform;
            hinge.AddComponent<XRSimpleInteractable>();
            FactSpot(L, mandoos, "mandoos", new Vector3(0, 0.285f, -0.2325f), new Vector3(0.92f, 0.45f, 0.04f), brass);   // the front panel; the lid has its own
            // the fact spot owns only its front panel: the walls and the keepsakes inside are not part of it
            var factSi = mandoos.GetComponent<XRSimpleInteractable>();
            factSi.colliders.Clear();
            factSi.colliders.Add(mandoos.GetComponent<BoxCollider>());

            // Mabkhara with drifting incense smoke
            var mab = Go("Mabkhara", room, new Vector3(-1.05f, 0, -1.55f), new Vector3(0, 20f, 0));
            PropModels.Place(PropModels.Mabkhara, "Burner", mab.transform, Vector3.zero, null, true);
            // Oud (bakhoor) smoke: thin threads that rise slowly from the coals, curl, and only widen and fade high
            // up, instead of big round puffs. A wispy noise texture plus short trails give the streaky look.
            var oud = OudSmokeMaterial();
            var smoke = Particles("Oud Smoke", mab.transform, oud, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7.5f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.03f);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                m.startColor = new Color(0.88f, 0.86f, 0.83f, 1f);
                m.maxParticles = 90; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.loop = true; m.playOnAwake = true; m.prewarm = true;
                var e = ps.emission; e.rateOverTime = 13f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 3f; s.radius = 0.012f; s.rotation = new Vector3(-90, 0, 0);
                // gentle buoyancy that keeps the column climbing, and a slow sideways draught
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(-0.004f, 0.012f); v.y = new ParticleSystem.MinMaxCurve(0.02f, 0.035f); v.z = new ParticleSystem.MinMaxCurve(-0.006f, 0.006f);
                // curling: low-frequency turbulence that grows with height
                var n = ps.noise; n.enabled = true; n.separateAxes = false;
                n.strength = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.004f, 1f, 0.05f));
                n.frequency = 0.9f; n.scrollSpeed = 0.22f; n.octaveCount = 2; n.damping = true; n.quality = ParticleSystemNoiseQuality.Medium;
                var sz = ps.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.35f, 1.6f), new Keyframe(1f, 5.5f)));
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                var c = ps.colorOverLifetime; c.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.97f, 0.92f), 0f), new GradientColorKey(new Color(0.82f, 0.82f, 0.84f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.08f), new GradientAlphaKey(0.32f, 0.45f), new GradientAlphaKey(0f, 1f) });
                c.color = g;
                // short trails draw the thin streaks that make incense smoke read as threads
                var tr = ps.trails; tr.enabled = true; tr.mode = ParticleSystemTrailMode.PerParticle; tr.ratio = 0.6f;
                tr.lifetime = new ParticleSystem.MinMaxCurve(0.45f); tr.minVertexDistance = 0.012f; tr.dieWithParticles = true;
                tr.inheritParticleColor = true; tr.sizeAffectsWidth = true;
                tr.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.55f, 1f, 0f));
            }, new Vector3(0, 0.232f, 0));
            var sr = smoke.GetComponent<ParticleSystemRenderer>();
            sr.trailMaterial = oud;
            sr.sortingFudge = -2f;
            PointLight("Ember Glow", mab.transform, new Vector3(0, 0.27f, 0), H("#FF8A3D"), 0.3f, 0.8f, LightmapBakeType.Realtime);

            // Finjan cups on the low table beside the dallah
            var table = room.Find("Low Table");
            if (table != null)
                for (int i = 0; i < 3; i++)
                    MakeFinjan(L, table, new Vector3(0.12f + i * 0.08f, 0.305f, -0.08f + (i % 2) * 0.1f), new Vector3(0, i * 47f, 0));

            // Wall shelf with a model sambuk (east wall)
            var shelf = Go("Wall Shelf", room, new Vector3(half - 0.14f, 1.25f, 0.9f), new Vector3(0, -90, 0));
            Mesh("Board", shelf.transform, AssetForge.SaveMesh(ProcMesh.RoundedBox(new Vector3(0.9f, 0.04f, 0.22f), 0.01f, 4), "ShelfBoard"), L.woodMat, null, null, null, false, true);
            var model = Go("Model Dhow", shelf.transform, new Vector3(0, 0.08f, 0), new Vector3(0, 90, 0), Vector3.one * 1.1f);
            Mesh("Hull", model.transform, L.modelDhow, L.chestWoodMat, null, null, null, false, true);
            Mesh("Sail", model.transform, L.lateenSail, L.sailMat, null, null, null, false, true);

            // Window: the Gulf at golden hour behind a carved wooden frame with lattice bars
            var win = Go("Window", room, new Vector3(0, 1.62f, half - 0.07f));
            // The opening is real: the sea, beach and sky beyond are 3D (see WindowView). A deep wooden sill
            // sits in the opening so the wall's thickness reads when you lean in.
            Mesh("Sill", win.transform, AssetForge.SaveMesh(ProcMesh.RoundedBox(new Vector3(1.42f, 0.045f, 0.26f), 0.01f, 4), "WindowSill"),
                L.woodMat, new Vector3(0, -WindowView.Height / 2f - 0.012f, 0.08f), null, null, false, true);
            var bar = AssetForge.SaveMesh(ProcMesh.RoundedBox(new Vector3(0.04f, 0.04f, 0.04f), 0.008f, 3), "LatticeBar");
            foreach (var x in new[] { -0.68f, 0.68f })
                Mesh("Frame Side", win.transform, bar, L.woodMat, new Vector3(x, 0, -0.01f), null, new Vector3(1.2f, 21f, 1.2f), false, true);
            foreach (var y in new[] { -0.4f, 0.4f })
                Mesh("Frame Rail", win.transform, bar, L.woodMat, new Vector3(0, y, -0.01f), null, new Vector3(35f, 1.2f, 1.2f), false, true);
            for (int i = -3; i <= 3; i++)
                Mesh("Lattice", win.transform, bar, L.woodMat, new Vector3(i * 0.19f, 0, -0.015f), null, new Vector3(0.35f, 19f, 0.35f), false, true);

            // Barjeel vent high on the north wall (point at it to learn about wind towers)
            var vent = Go("Barjeel Vent", room, new Vector3(1.55f, h - 0.45f, half - 0.06f));
            for (int i = 0; i < 6; i++)
                Mesh("Slat", vent.transform, bar, L.woodMat, new Vector3(0, -0.2f + i * 0.08f, 0), new Vector3(25, 0, 0), new Vector3(14f, 0.6f, 1.5f), false, true);
            Mesh("Vent Shadow", vent.transform, L.quad, L.ironMat, new Vector3(0, 0, 0.02f), null, new Vector3(0.58f, 0.5f, 1), false, true);
            FactSpot(L, vent, "barjeel", Vector3.zero, new Vector3(0.6f, 0.52f, 0.12f), null);

            // Hiding places for the three treasures: tucked away, half-noticed, never floating in the open.
            // Each marks the surface a clue lies on; the hunt picks three that are well apart.
            var spots = Go("Clue Hiding Spots", room, Vector3.zero);
            void Spot(string name, Vector3 surface, bool seated) =>
                Go(name, spots.transform, surface).AddComponent<ClueHideSpot>().seatedReach = seated;
            Spot("Under the low table", new Vector3(-1.72f, 0f, -1.1f), false);
            Spot("Inside the mandoos", new Vector3(0.15f, 0.515f, -half + 0.36f), false);
            Spot("Cushion by the lantern", new Vector3(1.99f, 0.18f, 2.2f), true);
            Spot("Shelf beside the model dhow", new Vector3(half - 0.12f, 1.27f, 1.2f), false);
            Spot("Against the east bolster", new Vector3(2.0f, 0.18f, -0.4f), true);
            Spot("Against the west bolster", new Vector3(-2.0f, 0.18f, 0.45f), true);
            Spot("Beside the west lantern", new Vector3(-1.62f, 0f, 1.62f), false);
        }

        /// <summary>Wispy smoke sprite: a soft, irregular, stretched puff (fbm noise in a falloff), alpha-blended.</summary>
        static Material OudSmokeMaterial()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1) * 2f - 1f, v = y / (float)(size - 1) * 2f - 1f;
                float r = Mathf.Sqrt(u * u * 1.6f + v * v * 0.7f);          // taller than wide
                float n = Mathf.PerlinNoise(x * 0.06f + 3.1f, y * 0.045f) * 0.6f + Mathf.PerlinNoise(x * 0.16f, y * 0.12f + 7f) * 0.4f;
                float a = Mathf.Clamp01(1f - r) * Mathf.Clamp01(n * 1.7f - 0.35f);
                a = a * a * (3f - 2f * a);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(px); tex.Apply();
            var saved = AssetForge.SaveTexture(tex, "OudSmokeWisp", alpha: true, maxSize: 128, wrap: TextureWrapMode.Clamp);
            return AssetForge.Fx("OudSmoke", saved, new Color(0.95f, 0.93f, 0.9f, 0.5f), 0);
        }

        /// <summary>Turns a placed mesh into a keepsake you can pick up: fitted collider, physics (still until first
        /// touched) and a grab handle that pulls it to the hand.</summary>
        static void MakeKeepsake(MeshRenderer r, string title, string note, float mass)
        {
            var go = r.gameObject;
            go.AddComponent<BoxCollider>();   // fits the mesh
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass; rb.isKinematic = true; rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = true;
            grab.useDynamicAttach = true;
            grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
            var k = go.AddComponent<Keepsake>();
            k.title = title; k.note = note;
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        static void FactSpot(AssetForge.Library L, GameObject go, string fact, Vector3 center, Vector3 size, Renderer emissive)
        {
            var col = go.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
            go.AddComponent<XRSimpleInteractable>();
            var halo = Mesh("Halo", go.transform, L.quad, L.halo, center);
            var glow = go.AddComponent<GlowVisual>();
            glow.glowColor = H("#F2D18B");
            glow.emissiveRenderers = emissive != null ? new[] { emissive } : new Renderer[0];
            glow.halo = halo;
            glow.haloMinScale = 0.2f;
            glow.haloMaxScale = 0.8f;
            glow.intensity = 0.1f;
            go.AddComponent<FactProp>().factId = fact;
        }

        /// <summary>A real finjan: the sculpted cup with a gahwa disc inside, a collider, physics and a grab handle.</summary>
        public static FinjanCup MakeFinjan(AssetForge.Library L, Transform parent, Vector3 pos, Vector3 euler)
        {
            var cup = PropModels.Place(PropModels.Finjan, "Finjan", parent, pos, euler);
            var coffee = Mesh("Gahwa", cup.transform, L.disc, L.coffeeMat, new Vector3(0, 0.009f, 0), null, Vector3.one * 0.05f);
            coffee.shadowCastingMode = ShadowCastingMode.Off;
            var col = cup.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.026f, 0); col.radius = 0.031f; col.height = 0.052f;
            var rb = cup.AddComponent<Rigidbody>();
            rb.mass = 0.08f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.isKinematic = true;
            var grab = cup.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = true;
            grab.useDynamicAttach = true;
            grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
            var f = cup.AddComponent<FinjanCup>();
            f.coffee = coffee.transform;
            return f;
        }

        // ================================================================== gahwa tray (room content, both room modes)

        public static void GahwaTray(AssetForge.Library L, Transform parent)
        {
            var root = Go("Gahwa Tray", parent, new Vector3(-0.5f, 0, 1.4f));
            var tray = PropModels.Place(PropModels.Tray, "Tray", root.transform, Vector3.zero);
            var trayCol = tray.AddComponent<BoxCollider>();      // cups set down on the tray rest on it
            trayCol.center = new Vector3(0, 0.004f, 0); trayCol.size = new Vector3(0.5f, 0.008f, 0.5f);
            for (int i = 0; i < 3; i++)
                MakeFinjan(L, root.transform, new Vector3(0.08f + i * 0.075f, 0.0068f, -0.07f + (i % 2) * 0.07f), new Vector3(0, i * 70f, 0));

            // the pourable dallah: sculpted model, spout marker taken from the model's own SpoutTip node
            var dallah = Go("Dallah", root.transform, new Vector3(-0.12f, 0.0068f, 0.02f), new Vector3(0, 25f, 0));
            var model = PropModels.Place(PropModels.Dallah, "Dallah", dallah.transform, Vector3.zero);
            var tipNode = model != null ? model.transform.Find("SpoutTip") : null;
            var spout = Go("Spout", dallah.transform, tipNode != null ? dallah.transform.InverseTransformPoint(tipNode.position) : PropModels.DallahSpoutTip);
            var rb = dallah.AddComponent<Rigidbody>();
            rb.isKinematic = true;          // still on the tray until first picked up; gravity once let go (GahwaPour)
            rb.useGravity = false;
            rb.mass = 0.7f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            // a flat-bottomed body (so it stands when set down, instead of rolling like a capsule) and the domed lid
            var col = dallah.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.14f, 0.0f);
            col.size = new Vector3(0.16f, 0.28f, 0.16f);
            var lidCol = dallah.AddComponent<SphereCollider>();
            lidCol.center = new Vector3(0, 0.33f, 0f);
            lidCol.radius = 0.055f;
            var grab = dallah.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
            var stream = Particles("Pour", spout.transform, L.smokeMat, ps =>
            {
                var m = ps.main; m.startLifetime = 0.45f; m.startSpeed = 0.35f; m.startSize = 0.012f; m.gravityModifier = 1f;
                m.startColor = H("#8A6430"); m.maxParticles = 120; m.simulationSpace = ParticleSystemSimulationSpace.World; m.loop = true; m.playOnAwake = false;
                var e = ps.emission; e.rateOverTime = 90f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 3; s.radius = 0.003f;
            });
            stream.GetComponent<ParticleSystemRenderer>().sharedMaterial = L.coffeeMat;
            var glow = dallah.AddComponent<GlowVisual>();
            glow.glowColor = H("#F2D18B");
            glow.emissiveRenderers = new Renderer[0];
            glow.halo = Mesh("Halo", dallah.transform, L.quad, L.halo, new Vector3(0, 0.22f, 0));
            glow.haloMinScale = 0.15f;
            glow.haloMaxScale = 0.45f;
            glow.intensity = 0.2f;
            var pour = dallah.AddComponent<GahwaPour>();
            pour.spout = spout.transform;
            pour.stream = stream;
            root.AddComponent<GahwaSet>().dallah = dallah.transform;
        }

        // ================================================================== chart labels

        /// <summary>
        /// Writes place names onto a chart. <paramref name="chart"/> is the textured surface; its local XY maps
        /// to chart UV over a <paramref name="size"/> rectangle centred on its origin, front face towards -Z.
        /// Labels are sized in metres (cap height) and parented without inheriting non-uniform scale.
        /// </summary>
        public static void ChartLabels(Transform chart, Vector2 size, float capHeight, bool complete, float lift = 0.004f)
        {
            var font = TMP_Settings.defaultFontAsset;
            void Label(string text, Vector2 uv, Color color, float scale = 1f, FontStyles style = FontStyles.Normal)
            {
                var go = new GameObject("Label " + text);
                var tmp = go.AddComponent<TextMeshPro>();
                tmp.text = text;
                if (font != null) tmp.font = font;
                tmp.fontSize = 10f;
                tmp.fontStyle = style;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = color;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.rectTransform.sizeDelta = new Vector2(20f, 3f);
                tmp.ForceMeshUpdate();
                float measured = Mathf.Max(0.0001f, tmp.textBounds.size.y);
                float k = capHeight * scale / measured;
                var local = new Vector3((uv.x - 0.5f) * size.x, (uv.y - 0.5f) * size.y, -lift);
                go.transform.SetPositionAndRotation(chart.TransformPoint(local), chart.rotation);
                go.transform.SetParent(chart.parent, true);
                go.transform.localScale = Vector3.one * k;
                tmp.renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            var ink = H("#3B2412");
            foreach (var p in ProcTexturesExtra.Places)
                Label(p.name, p.uv + new Vector2(0, p.island ? -0.045f : -0.04f), ink, p.island ? 0.8f : 1f, p.island ? FontStyles.Italic : FontStyles.Bold);
            Label("ARABIAN GULF", new Vector2(0.42f, 0.86f), H("#4A5E5A"), 1.4f, FontStyles.Italic);
            Label("Pearl beds", ProcTexturesExtra.PearlBeds[1] + new Vector2(0, 0.05f), ink, 0.8f, FontStyles.Italic);
            Label("N", new Vector2(0.12f, 0.93f), ink, 1f, FontStyles.Bold);
            if (complete) Label("Bu Saeed's dhow", ProcTexturesExtra.WreckMark + new Vector2(0, 0.045f), H("#8E2B1E"), 0.9f, FontStyles.Bold);
        }
    }
}
