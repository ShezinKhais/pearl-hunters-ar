using PearlHunters.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using static PearlHunters.EditorTools.SceneKit;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// The walk from the majlis to the sea: a carved Gulf door in the north wall, a terrace (dakka) with a
    /// parapet and lanterns, steps down to the beach, a jetty with a rope rail, and Bu Saeed's sambuk moored
    /// alongside with a gangplank, the sailing route to the oyster bank, and the diver's gear laid out on deck.
    /// Everything outdoors goes on the Outside layer so the low golden sun of the window view lights it.
    /// </summary>
    public static class JourneyBuilder
    {
        public const float DoorX = 1.2f, DoorW = 0.8f, DoorH = 2.05f;
        const float TerraceEnd = 3.75f, StepRise = 0.193f, StepRun = 0.32f;
        const int StepCount = 7;

        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        /// <summary>Where the sambuk lies at its mooring (x): its hull clears the jetty edge by about 0.9 m.</summary>
        const float BoatX = 7.75f;

        /// <summary>Beach height along z (matches WindowView's sloping sand).</summary>
        public static float BeachY(float z, float wallZ)
        {
            float beachLen = 9f, drop = 0.75f;
            float cz = wallZ + beachLen / 2f - 0.2f, cy = WindowView.SeaLevel + 0.55f - drop / 2f;
            return cy - (z - cz) * (drop / beachLen);
        }

        public static void Build(AssetForge.Library L, Transform room, float half, JourneyDirector director)
        {
            float wallZ = half + 0.05f;
            var unitBox = AssetForge.SaveMesh(ProcMesh.Box(Vector3.one), "UnitBox");
            var unitTube = AssetForge.SaveMesh(ProcMesh.Tube(1f, 1f, 1f, 8, 1), "UnitTube");
            var plaster = AssetForge.Lit("TerracePlaster", H("#CDBB9E"), L.plaster, 0.1f, tiling: new Vector2(2f, 2f));
            var outdoor = Go("Journey (outdoors)", room);

            // ---------------------------------------------------------------- door (room layer, lit like the room)
            var stud = AssetForge.SaveMesh(ProcMesh.Sphere(0.5f, 8, 5), "StudLow");   // 48 studs: keep each one tiny
            var hinge = Go("Door Hinge", room, new Vector3(DoorX + DoorW / 2f, 0f, half - 0.03f));
            var leaf = Go("Door Leaf", hinge.transform, new Vector3(-DoorW / 2f, DoorH / 2f, 0f));
            Mesh("Boards", leaf.transform, unitBox, L.woodOldMat, Vector3.zero, null, new Vector3(DoorW - 0.02f, DoorH - 0.02f, 0.06f), true);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int r = 0; r < 3; r++)
                for (int c = 0; c < 2; c++)
                {
                    var pp = new Vector3((c - 0.5f) * 0.36f, (r - 1) * 0.62f + 0.05f, side * 0.035f);
                    Mesh("Panel", leaf.transform, unitBox, L.woodMat, pp, null, new Vector3(0.3f, 0.5f, 0.02f), true);
                    for (int s = 0; s < 4; s++)                       // brass studs at the panel corners
                    {
                        var sp = pp + new Vector3((s % 2 - 0.5f) * 0.25f, (s / 2 - 0.5f) * 0.44f, side * 0.012f);
                        Mesh("Stud", leaf.transform, stud, L.brassMat, sp, null, Vector3.one * 0.022f);
                    }
                }
                Mesh("Rail", leaf.transform, unitBox, L.woodOldMat, new Vector3(0, 0.33f, side * 0.04f), null, new Vector3(DoorW - 0.06f, 0.06f, 0.02f), true);
            }
            Mesh("Knocker", leaf.transform, L.torusSmall, L.brassMat, new Vector3(-0.3f, 0.02f, -0.06f), new Vector3(90, 0, 0), Vector3.one * 2.2f);
            var leafCol = leaf.AddComponent<BoxCollider>(); leafCol.size = new Vector3(DoorW, DoorH, 0.08f);
            // frame: jambs and a carved lintel
            foreach (float x in new[] { DoorX - DoorW / 2f - 0.04f, DoorX + DoorW / 2f + 0.04f })
                Mesh("Jamb", room, unitBox, L.woodOldMat, new Vector3(x, DoorH / 2f, half - 0.05f), null, new Vector3(0.09f, DoorH + 0.05f, 0.16f), true, true);
            Mesh("Lintel", room, unitBox, L.woodOldMat, new Vector3(DoorX, DoorH + 0.06f, half - 0.05f), null, new Vector3(DoorW + 0.2f, 0.12f, 0.16f), true, true);
            Mesh("Threshold", room, unitBox, L.woodOldMat, new Vector3(DoorX, 0.012f, half + 0.02f), null, new Vector3(DoorW + 0.1f, 0.024f, 0.22f), false, true);
            director.doorHinge = hinge.transform;

            // ---------------------------------------------------------------- terrace (dakka), parapet, steps
            float tz0 = wallZ, tz1 = TerraceEnd;
            Box("Terrace", outdoor.transform, unitBox, plaster, new Vector3(0, -0.65f, (tz0 + tz1) / 2f), new Vector3(5.3f, 1.3f, tz1 - tz0), true);
            float gap0 = DoorX - 0.45f, gap1 = DoorX + 0.45f;
            Box("Parapet N", outdoor.transform, unitBox, plaster, new Vector3((-2.65f + gap0) / 2f, 0.28f, tz1 - 0.07f), new Vector3(gap0 + 2.65f, 0.56f, 0.14f), true);
            Box("Parapet N", outdoor.transform, unitBox, plaster, new Vector3((2.65f + gap1) / 2f, 0.28f, tz1 - 0.07f), new Vector3(2.65f - gap1, 0.56f, 0.14f), true);
            foreach (float x in new[] { -2.58f, 2.58f })
                Box("Parapet Side", outdoor.transform, unitBox, plaster, new Vector3(x, 0.28f, (tz0 + tz1) / 2f), new Vector3(0.14f, 0.56f, tz1 - tz0), true);
            for (int k = 0; k < StepCount; k++)
            {
                float top = -(k + 1) * StepRise, z0 = tz1 + k * StepRun, z1 = z0 + StepRun;
                float bottom = BeachY(z1, wallZ) - 0.4f;
                Box("Step", outdoor.transform, unitBox, plaster, new Vector3(DoorX, (top + bottom) / 2f, (z0 + z1) / 2f), new Vector3(gap1 - gap0, top - bottom, StepRun), true);
                foreach (float x in new[] { gap0 - 0.07f, gap1 + 0.07f })   // cheek walls
                    Box("Step Cheek", outdoor.transform, unitBox, plaster, new Vector3(x, (top + 0.45f + bottom) / 2f, (z0 + z1) / 2f), new Vector3(0.14f, top + 0.45f - bottom, StepRun), true);
            }
            // lanterns on the parapet: the lamps Mariam lit for the boats
            foreach (float x in new[] { gap0 - 0.2f, gap1 + 0.2f })
            {
                var lan = PropModels.Place(PropModels.Lantern, "Terrace Lantern", outdoor.transform, new Vector3(x, 0.56f, tz1 - 0.07f), new Vector3(0, x * 40f, 0), false, false);
                if (lan != null) { var fl = lan.AddComponent<FlameFlicker>(); fl.flame = lan.transform.Find("Flame"); }
            }
            // roof parapet with merlons, seen from the shore
            for (float x = -2.5f; x <= 2.51f; x += 0.5f)
                Box("Merlon", outdoor.transform, unitBox, plaster, new Vector3(x, 3.0f, wallZ - 0.06f), new Vector3(0.28f, 0.4f, 0.14f), false);
            Box("Roof Edge", outdoor.transform, unitBox, plaster, new Vector3(0, 2.84f, wallZ - 0.06f), new Vector3(5.2f, 0.1f, 0.16f), false);
            // the house seen from outside: plaster skins just off the walls, around the window and the door
            float wy0 = WindowView.CenterY - WindowView.Height / 2f, wy1 = WindowView.CenterY + WindowView.Height / 2f, wx = WindowView.Width / 2f;
            float fz = wallZ + 0.015f, roofY = 2.85f, footY = -1.9f;
            void Skin(float x0, float x1, float y0, float y1) => Box("House Wall (outside)", outdoor.transform, unitBox, plaster, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, fz), new Vector3(x1 - x0, y1 - y0, 0.03f), false);
            Skin(-half - 0.05f, -wx, footY, roofY);
            Skin(-wx, wx, footY, wy0); Skin(-wx, wx, wy1, roofY);
            Skin(wx, DoorX - DoorW / 2f, footY, roofY);
            Skin(DoorX - DoorW / 2f, DoorX + DoorW / 2f, DoorH + 0.12f, roofY);
            Skin(DoorX + DoorW / 2f, half + 0.05f, footY, roofY);
            foreach (float sx in new[] { -1f, 1f })
                Box("House Side (outside)", outdoor.transform, unitBox, plaster, new Vector3(sx * (half + 0.065f), (footY + roofY) / 2f, 0f), new Vector3(0.03f, roofY - footY, half * 2f + 0.16f), false);
            Box("House Back (outside)", outdoor.transform, unitBox, plaster, new Vector3(0f, (footY + roofY) / 2f, -half - 0.065f), new Vector3(half * 2f + 0.16f, roofY - footY, 0.03f), false);
            var tGuide = Go("Terrace Guide Spot", outdoor.transform, new Vector3(DoorX - 1.0f, 0f, 3.2f));
            director.terraceGuideSpot = tGuide.transform;

            // ---------------------------------------------------------------- walkable beach, jetty, limits
            var outsideView = room.Find("Outside View");
            var beach = outsideView != null ? outsideView.Find("Beach") : null;
            if (beach != null) { var bc = beach.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(1f, 1f, 0.05f); }

            const float jx = 3.8f;
            float deckY = WindowView.SeaLevel + 0.62f, j0 = wallZ + 6.5f, j1 = wallZ + 24f;
            var jettyCol = Go("Jetty Deck Collider", outdoor.transform, new Vector3(jx, deckY - 0.04f, (j0 + j1) / 2f)).AddComponent<BoxCollider>();
            jettyCol.size = new Vector3(1.6f, 0.1f, j1 - j0 + 0.3f);
            float sb = BeachY(j0 - 1.15f, wallZ), rise = (deckY - sb) / 3f;
            for (int k = 0; k < 3; k++)
            {
                float top = sb + (k + 1) * rise, z0 = j0 - 1.15f + k * 0.38f;
                Box("Jetty Step", outdoor.transform, L.woodOldMat, unitBox, new Vector3(jx, (top - 2f) / 2f, z0 + 0.19f), new Vector3(1.2f, top + 2f, 0.38f), true);
            }
            // rope rail on posts along both sides; the boat side opens where the gangplank comes aboard
            float gapZ = wallZ + 16.5f - 1.05f, gapHalf = 0.5f;   // between two jetty piles, so no pile head pokes through the plank
            foreach (float sx in new[] { -0.78f, 0.78f })
            {
                bool boatSide = sx > 0f;
                for (float z = j0; z <= j1 + 0.01f; z += 2f)
                    if (!boatSide || Mathf.Abs(z - gapZ) > gapHalf + 0.1f)
                        Mesh("Rail Post", outdoor.transform, unitTube, L.woodOldMat, new Vector3(jx + sx, deckY, z), null, new Vector3(0.05f, 0.95f, 0.05f));
                var spans = boatSide ? new[] { (j0, gapZ - gapHalf), (gapZ + gapHalf, j1) } : new[] { (j0, j1) };
                foreach (var (za, zb) in spans)
                {
                    foreach (float h in new[] { 0.5f, 0.9f })
                        Mesh("Rail Rope", outdoor.transform, unitTube, L.ropeMat, new Vector3(jx + sx, deckY + h, za), new Vector3(90, 0, 0), new Vector3(0.018f, zb - za, 0.018f));
                    Wall(outdoor.transform, new Vector3(jx + sx, deckY + 0.6f, (za + zb) / 2f), new Vector3(0.1f, 1.2f, zb - za));
                }
                if (boatSide)   // a stout post each side of the opening
                    foreach (float z in new[] { gapZ - gapHalf, gapZ + gapHalf })
                        Mesh("Rail Post", outdoor.transform, unitTube, L.woodOldMat, new Vector3(jx + sx, deckY, z), null, new Vector3(0.06f, 0.95f, 0.06f));
            }
            Wall(outdoor.transform, new Vector3(jx, deckY + 0.6f, j1 + 0.2f), new Vector3(1.7f, 1.2f, 0.1f));
            // invisible shore limits: the sea, the sides of the beach, and behind the house
            float limZ = wallZ + 7.85f;
            Wall(outdoor.transform, new Vector3((-12f + jx - 0.8f) / 2f, -0.5f, limZ), new Vector3(12f + jx - 0.8f, 4f, 0.2f));
            Wall(outdoor.transform, new Vector3((12f + jx + 0.8f) / 2f, -0.5f, limZ), new Vector3(12f - jx - 0.8f, 4f, 0.2f));
            Wall(outdoor.transform, new Vector3(jx, (-2.5f + deckY - 0.25f) / 2f, limZ), new Vector3(1.6f, deckY - 0.25f + 2.5f, 0.2f));
            foreach (float x in new[] { -12f, 12f })
                Wall(outdoor.transform, new Vector3(x, -0.5f, (wallZ + limZ) / 2f), new Vector3(0.2f, 4f, limZ - wallZ));
            Wall(outdoor.transform, new Vector3(-7.3f, -0.5f, wallZ - 0.15f), new Vector3(9.4f, 4f, 0.2f));
            Wall(outdoor.transform, new Vector3(7.3f, -0.5f, wallZ - 0.15f), new Vector3(9.4f, 4f, 0.2f));

            // ---------------------------------------------------------------- the sambuk, moored alongside
            // moored with a clear gap of water (about 0.9 m) between the hull and the jetty edge, crossed by the gangplank
            var boatRoot = Go("Sambuk (Bu Saeed's boat)", outdoor.transform, new Vector3(BoatX, WindowView.SeaLevel, wallZ + 16.5f));
            var model = PropModels.Place(PropModels.Sambuk, "Sambuk", boatRoot.transform, Vector3.zero, null, false, false);
            var boat = boatRoot.AddComponent<SambukBoat>();
            var rb = boatRoot.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            if (model != null)
            {
                Transform F(string n) => model.transform.Find(n);
                foreach (var n in new[] { "Deck", "Bulwark" })
                {
                    var t = F(n);
                    if (t == null) continue;
                    var mc = t.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
                }
                boat.boardPoint = F("BoardPoint"); boat.diveStation = F("DiveStation"); boat.ropeStart = F("RopeStart");
                boat.guideSpot = F("GuideSpot"); boat.gearMat = F("GearMat"); boat.helmSpot = F("HelmSpot"); boat.deckCenter = F("DeckCenter");
                boat.sailSet = F("Sail")?.gameObject; boat.sailFurled = F("SailFurled")?.gameObject;
                if (boat.diveStation != null) boat.diveStation.localRotation = Quaternion.Euler(0, -90f, 0);   // surface facing inboard
                if (boat.boardPoint != null) boat.boardPoint.localRotation = Quaternion.Euler(0, 60f, 0);     // step aboard looking forward and in
            }
            boat.bowSpray = Spray(L, boatRoot.transform, "Bow Spray", new Vector3(0, 0.15f, 7.2f), 0.5f);
            boat.wake = Spray(L, boatRoot.transform, "Wake", new Vector3(0, 0.05f, -7.4f), 1.2f);
            DressDeck(L, boat, unitBox, unitTube, director);
            // gangplank from the jetty up over the rail, and mooring lines to the jetty posts
            float plankZ = boatRoot.transform.localPosition.z - 1.05f;   // same spot as the opening in the jetty rail
            // foot on the jetty planks, head resting just inboard of the rail cap (rail top is 1.25 m above the water amidships)
            var foot = new Vector3(jx + 0.5f, deckY + 0.03f, plankZ);
            var head = new Vector3(BoatX - 6.85f + 4.95f, WindowView.SeaLevel + 1.27f, plankZ);
            var run = head - foot;
            float pitch = Mathf.Atan2(run.y, run.x) * Mathf.Rad2Deg, len = run.magnitude + 0.2f;
            var along = run.normalized; var up = new Vector3(-along.y, along.x, 0f);
            Mesh("Gangplank", outdoor.transform, unitBox, L.woodOldMat, (foot + head) / 2f + up * 0.025f, new Vector3(0, 0, pitch), new Vector3(len, 0.05f, 0.5f), true);
            for (int c = 0; c < 5; c++)   // cross battens for footing
                Mesh("Gangplank Cleat", outdoor.transform, unitBox, L.woodOldMat, foot + along * (0.2f + c * (len - 0.4f) / 4f) + up * 0.065f, new Vector3(0, 0, pitch), new Vector3(0.04f, 0.035f, 0.46f));
            var plankTop = Go("Gangplank Top", outdoor.transform, new Vector3(jx + 0.3f, deckY, plankZ));
            director.gangplankTop = plankTop.transform;
            director.jettyGuideSpot = Go("Jetty Guide Spot", outdoor.transform, new Vector3(jx - 0.1f, deckY, plankZ + 1.6f)).transform;
            foreach (float dz in new[] { -6.0f, 5.5f })
            {
                var a = new Vector3(jx + 0.75f, deckY + 0.25f, plankZ + dz);
                var b = boatRoot.transform.localPosition + new Vector3(-1.4f, 1.05f, dz * 0.9f);
                var d = b - a;
                Mesh("Mooring Line", outdoor.transform, unitTube, L.ropeMat, a, Quaternion.FromToRotation(Vector3.up, d).eulerAngles, new Vector3(0.02f, d.magnitude, 0.02f));
            }

            // ---------------------------------------------------------------- the sailing route (mooring .. oyster bank)
            var routeRoot = Go("Voyage Route", outdoor.transform);
            var pts = new[] { boatRoot.transform.localPosition, new Vector3(8.6f, 0, 32f), new Vector3(14f, 0, 48f), new Vector3(19f, 0, 62f), new Vector3(21f, 0, 74f) };
            director.route = new Transform[pts.Length];
            for (int i = 0; i < pts.Length; i++)
                director.route[i] = Go("Waypoint " + i, routeRoot.transform, new Vector3(pts[i].x, WindowView.SeaLevel, pts[i].z)).transform;
            director.boat = boat;

            WindowView.ToOutside(outdoor);
            // the boat keeps its colliders on the Outside layer too; the guide aboard keeps his own layer
        }

        // ------------------------------------------------------------------ deck dressing and the diver's gear

        static void DressDeck(AssetForge.Library L, SambukBoat boat, Mesh unitBox, Mesh unitTube, JourneyDirector director)
        {
            var bt = boat.transform;
            Vector3 Deck(Transform marker, Vector3 off) => marker != null ? bt.InverseTransformPoint(marker.position) + off : off;
            float deck = 0.75f;

            // crew's things: water jar, baskets and stones, rope coils, the cook's hearth and firewood, a chest
            Mesh("Water Jar (jahla)", bt, L.jar, L.clayMat, new Vector3(-1.2f, deck, -3.2f), null, Vector3.one * 0.9f);
            Mesh("Rope Coil", bt, L.ropeCoil, L.ropeMat, new Vector3(-1.3f, deck + 0.02f, 1.6f), null, Vector3.one * 1.2f);
            Mesh("Rope Coil", bt, L.ropeCoil, L.ropeMat, new Vector3(1.1f, deck + 0.02f, 2.4f), new Vector3(0, 70, 0), Vector3.one);
            for (int i = 0; i < 3; i++)
            {
                Mesh("Spare Basket", bt, L.basket, L.basketMat, new Vector3(-1.45f, deck, -0.6f + i * 0.55f), new Vector3(0, i * 50f, 0), Vector3.one * 0.75f);
                Mesh("Spare Stone", bt, L.stone, L.rockMat, new Vector3(1.55f, deck + 0.06f, -2.0f - i * 0.45f), new Vector3(0, i * 80f, 0), Vector3.one * 1.1f);
            }
            var hearth = Deck(null, new Vector3(-0.6f, deck, 3.0f));        // the cook's hearth, forward of the mast
            Mesh("Hearth Box", bt, unitBox, L.sandMat, hearth + new Vector3(0, 0.12f, 0), null, new Vector3(0.6f, 0.24f, 0.6f));
            Mesh("Cooking Pot", bt, L.jar, L.ironMat, hearth + new Vector3(0, 0.24f, 0), null, Vector3.one * 0.55f);
            for (int i = 0; i < 4; i++)
                Mesh("Firewood", bt, unitTube, L.woodOldMat, hearth + new Vector3(-0.5f, 0.05f + (i % 2) * 0.08f, -0.2f + i * 0.1f), new Vector3(0, 0, 90), new Vector3(0.035f, 0.5f, 0.035f));
            var capChest = Mesh("Captain's Chest", bt, L.mandoos, L.mandoosWoodMat, new Vector3(0, 1.45f, -5.2f), new Vector3(0, 180f, 0), Vector3.one * 0.9f);   // on the poop deck by the helm
            Mesh("Brass", capChest.transform, L.mandoosBrass, L.brassMat);   // studs, bands, rosettes and lock plate, like the mandoos at home
            Mesh("Anchor", bt, L.anchor, L.ironMat, new Vector3(-0.4f, deck + 0.05f, 5.2f), new Vector3(0, 30, 90), Vector3.one * 0.8f);

            // ---- the diver's gear on a small sadu mat by the rollers
            var mat = boat.gearMat != null ? bt.InverseTransformPoint(boat.gearMat.position) : new Vector3(0.9f, deck, 0f);
            mat.x = 0.95f; mat.z -= 0.3f;
            Mesh("Gear Mat", bt, unitBox, L.saduMat, mat + new Vector3(0, 0.005f, 0), null, new Vector3(0.75f, 0.01f, 0.5f));

            var clip = new ProcMesh.Builder();
            clip.Append(ProcMesh.Torus(0.022f, 0.006f, 20, 6), Matrix4x4.TRS(new Vector3(-0.012f, 0, 0), Quaternion.Euler(0, 0, 90), new Vector3(1f, 1f, 0.6f)));
            clip.Append(ProcMesh.Torus(0.022f, 0.006f, 20, 6), Matrix4x4.TRS(new Vector3(0.012f, 0, 0), Quaternion.Euler(0, 0, 90), new Vector3(1f, 1f, 0.6f)));
            clip.Append(ProcMesh.Box(new Vector3(0.03f, 0.008f, 0.012f)), Matrix4x4.Translate(new Vector3(0, 0.02f, 0)));
            var clipMesh = AssetForge.SaveMesh(clip.Build("DeckFattam"), "DeckFattam");
            var shellMat = AssetForge.Lit("FattamShell", H("#7A4E2A"), null, 0.7f);
            var leather = AssetForge.Lit("KhabatLeather", H("#6E4A2E"), null, 0.35f);
            var sleeve = AssetForge.SaveMesh(ProcMesh.Tube(0.011f, 0.0095f, 0.045f, 10, 1), "KhabatSleeve");

            var gear = new DiveGear[3];
            gear[0] = Gear(L, bt, "Fattam (nose clip)", mat + new Vector3(-0.22f, 0.03f, 0.05f), DiveGear.Wear.Nose, "gear_fattam", 0.06f,
                g => Mesh("Clip", g, clipMesh, shellMat, Vector3.zero, new Vector3(0, 0, 90), Vector3.one * 1.6f));
            gear[1] = Gear(L, bt, "Khabat (finger guards)", mat + new Vector3(0.02f, 0.02f, -0.05f), DiveGear.Wear.OtherHand, "gear_khabat", 0.07f, g =>
            {
                for (int i = 0; i < 4; i++)
                    Mesh("Sleeve", g, sleeve, leather, new Vector3(-0.03f + i * 0.02f, 0f, 0f), new Vector3(90, 0, 0), Vector3.one);
            });
            gear[2] = Gear(L, bt, "Dayeen (basket)", mat + new Vector3(0.24f, 0.01f, 0.05f), DiveGear.Wear.Chest, "gear_dayeen", 0.14f,
                g => Mesh("Basket", g, L.basket, L.basketMat, Vector3.zero, null, Vector3.one * 0.8f));
            director.gear = gear;

            // ---- the hajar on its rope, at the rollers: take hold of it to go down
            var rs = boat.diveStation != null ? bt.InverseTransformPoint(boat.diveStation.position) : new Vector3(1.25f, deck, -0.9f);
            var stonePos = new Vector3(1.72f, deck + 0.1f, rs.z);
            var stone = Go("Hajar on the Zubail (dive stone)", bt, stonePos);
            Mesh("Stone", stone.transform, L.stone, L.rockMat, Vector3.zero, null, Vector3.one * 1.5f);
            var roller = boat.ropeStart != null ? bt.InverseTransformPoint(boat.ropeStart.position) : new Vector3(2.5f, 1.5f, rs.z);
            var rd = roller - (stonePos + Vector3.up * 0.08f);
            Mesh("Zubail Rope", bt, unitTube, L.ropeMat, stonePos + Vector3.up * 0.08f, Quaternion.FromToRotation(Vector3.up, rd).eulerAngles, new Vector3(0.016f, rd.magnitude, 0.016f));
            Mesh("Zubail Over the Side", bt, unitTube, L.ropeMat, roller + new Vector3(0.08f, -0.02f, 0), new Vector3(180, 0, 0), new Vector3(0.016f, roller.y + 0.6f, 0.016f));
            var sc = stone.AddComponent<SphereCollider>(); sc.radius = 0.2f;
            var simple = stone.AddComponent<XRSimpleInteractable>();
            director.diveStone = simple;
            director.diveStoneGlow = Halo(L, stone.transform, 0.35f);
        }

        static DiveGear Gear(AssetForge.Library L, Transform parent, string name, Vector3 pos, DiveGear.Wear wear, string line, float radius, System.Action<Transform> visual)
        {
            var go = Go(name, parent, pos);
            visual(go.transform);
            var col = go.AddComponent<SphereCollider>(); col.radius = radius;
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            var g = go.AddComponent<DiveGear>();
            g.wear = wear; g.line = line;
            g.range = wear == DiveGear.Wear.Chest ? 0.22f : 0.16f;
            g.glow = Halo(L, go.transform, radius * 3.5f);
            return g;
        }

        static GlowVisual Halo(AssetForge.Library L, Transform parent, float size)
        {
            var halo = Mesh("Halo", parent, L.quad, L.halo, new Vector3(0, 0.02f, 0), new Vector3(90, 0, 0), Vector3.one * size);
            var glow = parent.gameObject.AddComponent<GlowVisual>();
            glow.glowColor = H("#F2D18B");
            glow.emissiveRenderers = new Renderer[0];
            glow.halo = halo;
            glow.haloMinScale = size * 0.6f; glow.haloMaxScale = size * 1.4f;
            return glow;
        }

        static ParticleSystem Spray(AssetForge.Library L, Transform parent, string name, Vector3 pos, float width)
        {
            return Particles(name, parent, L.halo, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f); m.startColor = new Color(1f, 1f, 1f, 0.35f);
                m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 200; m.loop = true; m.playOnAwake = true;
                m.gravityModifier = 0.15f;
                var e = ps.emission; e.rateOverTime = 0f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(width, 0.05f, 0.3f);
                var c = ps.colorOverLifetime; c.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.5f, 0.15f), new GradientAlphaKey(0, 1) });
                c.color = g;
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
            }, pos, new Vector3(-90, 0, 0));
        }

        static void Box(string name, Transform parent, Mesh unitBox, Material mat, Vector3 pos, Vector3 size, bool solid)
        {
            var r = Mesh(name, parent, unitBox, mat, pos, null, size);
            if (solid) r.gameObject.AddComponent<BoxCollider>();
        }

        static void Box(string name, Transform parent, Material mat, Mesh unitBox, Vector3 pos, Vector3 size, bool solid) => Box(name, parent, unitBox, mat, pos, size, solid);

        static void Wall(Transform parent, Vector3 pos, Vector3 size)
        {
            var go = Go("Limit", parent, pos);
            go.AddComponent<BoxCollider>().size = size;
        }
    }
}
