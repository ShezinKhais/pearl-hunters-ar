using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using PearlHunters.Environment;

namespace PearlHunters
{
    /// <summary>
    /// The way to the pearl beds in the virtual room (the passthrough route keeps the portal):
    /// the majlis door opens, the player walks down to the jetty and boards Bu Saeed's sambuk, which sails out to
    /// the oyster bank while he tells of al-dasha and the crew. At anchor the player puts on the fattam, khabat
    /// and dayeen, takes the stone and goes over the side. After the chest, two tugs on the rope haul them up
    /// beside the boat, which sails home for the Qafal.
    /// </summary>
    public class JourneyDirector : MonoBehaviour
    {
        public static JourneyDirector Instance { get; private set; }

        public enum Phase { Ashore, Sailing, Gearing, Ready, Diving, Homeward, Home }

        [Header("House")]
        public Transform doorHinge;
        public float doorOpenAngle = -105f;
        public Transform terraceGuideSpot;
        public float outsideZ = 2.75f;               // the head is outside once past the north wall's outer face

        [Header("Jetty and boat")]
        public SambukBoat boat;
        public Transform gangplankTop;               // jetty end of the plank: reach it to step aboard
        public Transform jettyGuideSpot;
        public float boardRadius = 1.0f;
        public Transform[] route;                    // mooring .. oyster bank (world space)
        public float voyageSeconds = 44f;
        public float homewardSeconds = 46f;

        [Header("Diving")]
        public DiveGear[] gear;
        public XRSimpleInteractable diveStone;
        public GlowVisual diveStoneGlow;
        public Transform diveStoneRope;              // hangs over the rollers; slides down when the diver goes

        public Phase Current { get; private set; } = Phase.Ashore;
        public bool UseJourney
        {
            get
            {
                var env = EnvironmentModeController.Instance;
                return boat != null && doorHinge != null && (env == null || !env.PassthroughActive);
            }
        }

        public static string VoyageObjective
        {
            get
            {
                var j = Instance;
                if (j == null) return "Sailing to the oyster bank";
                return j.Current switch
                {
                    Phase.Gearing => $"Put on your diving gear {j.WornCount}/{j.GearCount}",
                    Phase.Ready => "Take hold of the stone",
                    _ => "Sailing to the oyster bank"
                };
            }
        }

        int GearCount => gear != null ? gear.Length : 0;
        int WornCount { get { int n = 0; if (gear != null) foreach (var g in gear) if (g != null && g.Worn) n++; return n; } }

        Vector3 roomFeet, roomForward;
        bool havePose, saidJetty, saidOutside, saidHint;
        float departureTime;
        Pose boatHome;
        Transform guideHome;
        Coroutine sailing;
        Vector3[] path;

        void Awake()
        {
            Instance = this;
            if (boat != null) boatHome = new Pose(boat.transform.position, boat.transform.rotation);
            if (route != null && route.Length >= 2)
            {
                path = new Vector3[route.Length];
                for (int i = 0; i < route.Length; i++) path[i] = route[i].position;
            }
            if (diveStone != null)
            {
                diveStone.selectEntered.AddListener(_ => TryDescend());
                diveStone.activated.AddListener(_ => TryDescend());
            }
            DiveGear.Put += OnGearPut;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            DiveGear.Put -= OnGearPut;
        }

        void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.StateChanged += OnState;
            ResetJourney();
        }

        // ------------------------------------------------------------------ entry points

        /// <summary>Called when the season puzzle is solved: open the door (virtual room) or the portal (passthrough).</summary>
        public static void AfterPuzzle()
        {
            var gm = GameManager.Instance;
            if (Instance != null && Instance.UseJourney)
            {
                Narrator.Say("puzzle_right_door", interrupt: true);
                gm?.SetState(GameState.Departure);
            }
            else
            {
                Narrator.Say("puzzle_right", interrupt: true);
                gm?.SetState(GameState.PortalOpen);
            }
        }

        /// <summary>Portal route: tell the homecoming in the room, then show the results.</summary>
        public static void TellEpilogueThenFinish(MonoBehaviour host)
        {
            Narrator.Chapter(StoryLines.EpilogueNumber);
            Narrator.Say("epilogue_1");
            Narrator.Say("epilogue_2");
            host.StartCoroutine(FinishAfter(9f));
        }

        static IEnumerator FinishAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Homecoming) gm.FinishRun();
        }

        void OnState(GameState from, GameState to)
        {
            switch (to)
            {
                case GameState.Departure:
                    BeginDeparture();
                    break;
                case GameState.Menu:
                case GameState.Scan:
                case GameState.Riddle:
                    ResetJourney();
                    break;
            }
        }

        // ------------------------------------------------------------------ ashore

        void BeginDeparture()
        {
            var rig = PlayerRig.Instance;
            if (rig != null && rig.origin != null)
            {
                // remember where the player stood (head-based, so it survives any drift inside the rig)
                var h = rig.HeadPosition;
                roomFeet = new Vector3(h.x, rig.FloorY, h.z);
                roomForward = rig.HeadForwardFlat;
                havePose = true;
            }
            Current = Phase.Ashore;
            saidJetty = saidOutside = saidHint = false;
            departureTime = Time.time;
            StartCoroutine(SwingDoor(doorOpenAngle, 2.2f));
            Narrator.Chapter(5);
            var guide = GuideSpirit.Instance;
            if (guide != null && terraceGuideSpot != null) { guide.Show(true); guide.PlaceAt(terraceGuideSpot.position); }
        }

        IEnumerator SwingDoor(float angle, float seconds)
        {
            if (doorHinge == null) yield break;
            AudioService.PlayAt(Sfx.ChestCreak, doorHinge.position, 0.9f, 0.75f);
            HapticsService.Play(HapticPattern.Tick);
            var from = doorHinge.localRotation;
            var to = Quaternion.Euler(0f, angle, 0f);
            for (float t = 0; t < 1f; t += Time.deltaTime / seconds)
            {
                float e = 1f - Mathf.Pow(1f - t, 3f);
                doorHinge.localRotation = Quaternion.Slerp(from, to, e);
                yield return null;
            }
            doorHinge.localRotation = to;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            // the portal belongs to the passthrough route only
            if (UseJourney && gm.State < GameState.Underwater && PortalController.Instance != null && PortalController.Instance.gameObject.activeSelf)
                PortalController.Instance.Show(false);

            if (gm.State != GameState.Departure || Current != Phase.Ashore) return;
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            var head = rig.HeadPosition;
            var guide = GuideSpirit.Instance;

            if (!saidOutside && head.z > outsideZ)
            {
                saidOutside = true;
                if (guide != null && jettyGuideSpot != null)
                {
                    guide.PlaceAt(jettyGuideSpot.position);
                    AudioService.PlayAt(Sfx.Sparkle, jettyGuideSpot.position + Vector3.up, 0.5f);
                }
            }
            if (!saidHint && !saidOutside && Time.time - departureTime > 40f) { saidHint = true; Narrator.Say("door_hint"); }
            if (gangplankTop == null) return;
            var d = head - gangplankTop.position; d.y = 0;
            if (!saidJetty && d.magnitude < 7f) { saidJetty = true; Narrator.Say("at_jetty", interrupt: true); }
            if (d.magnitude < boardRadius) Board();
        }

        // ------------------------------------------------------------------ aboard

        void Board()
        {
            if (Current != Phase.Ashore) return;
            Current = Phase.Sailing;
            StartCoroutine(BoardRoutine());
        }

        IEnumerator BoardRoutine()
        {
            var fader = ScreenFader.Instance;
            AudioService.Play2D(Sfx.WoodKnock, 0.8f, 0.9f);
            if (fader != null) yield return fader.FadeTo(1f, 0.25f);
            PlayerRig.Instance?.PlaceAt(boat.boardPoint);
            Physics.SyncTransforms();
            GuideAboard();
            GameManager.Instance?.SetState(GameState.Voyage);
            AudioService.Play2D(Sfx.WoodKnock, 0.8f, 1.1f);
            if (fader != null) yield return fader.FadeTo(0f, 0.35f);
            Narrator.Say("cast_off", interrupt: true);
            Narrator.Say("sail_1");
            Narrator.Say("sail_2");
            Narrator.Say("sail_3");
            yield return new WaitForSeconds(2.5f);
            AudioService.PlayAt(Sfx.RopeTug, boat.transform.position, 0.8f);
            boat.SetSail(true);
            boat.SetSinging(true);
            yield return Sail(path, voyageSeconds);
            boat.SetSinging(false);
            boat.SetSail(false);
            AudioService.PlayAt(Sfx.WaterBurst, boat.transform.position + boat.transform.forward * 7f, 0.9f, 0.7f);   // anchor over the bow
            // let Bu Saeed finish his story before the next instruction
            for (float t = 0; t < 14f && !Narrator.Idle; t += Time.deltaTime) yield return null;
            Current = Phase.Gearing;
            foreach (var g in gear) if (g != null) g.ResetGear();
            Narrator.Say("arrive_bank");
        }

        void GuideAboard()
        {
            var guide = GuideSpirit.Instance;
            if (guide == null || boat == null) return;
            if (guideHome == null) guideHome = guide.transform.parent;
            guide.Show(true);
            guide.transform.SetParent(boat.transform, true);
            guide.PlaceAt(boat.guideSpot.position);
        }

        void GuideAshore()
        {
            var guide = GuideSpirit.Instance;
            if (guide == null || guideHome == null) return;
            guide.transform.SetParent(guideHome, true);
            guide.transform.rotation = Quaternion.Euler(0f, guide.transform.eulerAngles.y, 0f);
        }

        void OnGearPut(DiveGear g)
        {
            if (Current != Phase.Gearing) return;
            if (WornCount < GearCount) return;
            Current = Phase.Ready;
            Narrator.Say("gear_ready");
        }

        void TryDescend()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Voyage) return;
            if (Current == Phase.Gearing) { Narrator.Say("gear_wait", interrupt: true); return; }
            if (Current != Phase.Ready) return;
            Current = Phase.Diving;
            var mgr = diveStone.interactionManager;
            if (diveStone.isSelected && mgr != null) mgr.CancelInteractableSelection((IXRSelectInteractable)diveStone);
            Narrator.Say("descend", interrupt: true);
            GuideAshore();
            SceneFlow.Instance?.EnterUnderwater(fromBoat: true);
        }

        /// <summary>Called by SceneFlow under the fade once the underwater scene is gone.</summary>
        public void OnSurfaced()
        {
            var env = EnvironmentModeController.Instance;
            env?.ApplyRoomMode(false);
            PlayerRig.Instance?.PlaceAt(boat.diveStation);
            Physics.SyncTransforms();
            GuideAboard();
            GameManager.Instance?.SetState(GameState.Homecoming);
            Current = Phase.Homeward;
            if (sailing != null) StopCoroutine(sailing);
            sailing = StartCoroutine(HomewardRoutine());
        }

        IEnumerator HomewardRoutine()
        {
            Narrator.Say("surfaced", interrupt: true);
            Narrator.Chapter(StoryLines.EpilogueNumber);
            Narrator.Say("epilogue_1");
            Narrator.Say("home_shore");
            Narrator.Say("epilogue_2");
            yield return new WaitForSeconds(4f);
            boat.SetSail(true);
            boat.SetSinging(true);
            var back = (Vector3[])path.Clone();
            System.Array.Reverse(back);
            yield return Sail(back, homewardSeconds);
            boat.SetSinging(false);
            boat.SetSail(false);
            AudioService.PlayAt(Sfx.DrumHit, boat.transform.position, 0.9f);   // the town's drums for the Qafal
            for (float t = 0; t < 14f && !Narrator.Idle; t += Time.deltaTime) yield return null;
            Current = Phase.Home;
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Homecoming) gm.FinishRun();
        }

        // ------------------------------------------------------------------ sailing

        /// <summary>Catmull-Rom point on a polyline, u from 0 (first point) to 1 (last point).</summary>
        public static Vector3 PathPoint(Vector3[] pts, float u)
        {
            int n = pts.Length - 1;
            float f = Mathf.Clamp01(u) * n;
            int i = Mathf.Min(Mathf.FloorToInt(f), n - 1);
            float t = f - i;
            Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, n)];
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>Gentle start and stop: the boat gathers way and glides to a halt.</summary>
        public static float SailEase(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (6f * t - 15f) + 10f); }

        IEnumerator Sail(Vector3[] pts, float seconds)
        {
            if (pts == null || pts.Length < 2 || boat == null) yield break;
            var bt = boat.transform;
            float y = bt.position.y;
            for (float t = 0; t <= 1f; t += Time.deltaTime / seconds)
            {
                float u = SailEase(t);
                var p = PathPoint(pts, u); p.y = y;
                var ahead = PathPoint(pts, Mathf.Min(1f, u + 0.01f)) - PathPoint(pts, Mathf.Max(0f, u - 0.01f)); ahead.y = 0;
                var rot = ahead.sqrMagnitude > 1e-6f ? Quaternion.Slerp(bt.rotation, Quaternion.LookRotation(ahead), Time.deltaTime * 0.8f) : bt.rotation;
                MoveBoat(p, rot);
                yield return null;
            }
        }

        /// <summary>Moves the boat and carries everyone aboard with it (the player walks freely on the deck).</summary>
        void MoveBoat(Vector3 pos, Quaternion rot)
        {
            var bt = boat.transform;
            var before = Matrix4x4.TRS(bt.position, bt.rotation, Vector3.one);
            bt.SetPositionAndRotation(pos, rot);
            var delta = Matrix4x4.TRS(pos, rot, Vector3.one) * before.inverse;
            var rig = PlayerRig.Instance;
            if (rig != null && rig.origin != null)
            {
                var o = rig.origin.transform;
                var dRot = rot * Quaternion.Inverse(before.rotation);
                o.SetPositionAndRotation(delta.MultiplyPoint3x4(o.position), dRot * o.rotation);
                PlayerRig.NotifyCarried(delta);   // subtitles and panels ride along with the player
            }
            Physics.SyncTransforms();
        }

        // ------------------------------------------------------------------ reset and debug

        public void ResetJourney()
        {
            StopAllCoroutines();
            sailing = null;
            Current = Phase.Ashore;
            if (doorHinge != null) doorHinge.localRotation = Quaternion.identity;
            if (boat != null)
            {
                boat.transform.SetPositionAndRotation(boatHome.position, boatHome.rotation);
                boat.SetSail(false);
                boat.SetSinging(false);
            }
            GuideAshore();
            if (gear != null) foreach (var g in gear) if (g != null) g.ResetGear();
            // bring the player back into the majlis if the journey took them outside
            var rig = PlayerRig.Instance;
            if (havePose && rig != null && rig.origin != null)
            {
                var head = rig.HeadPosition;
                if (Mathf.Abs(head.x) > 2.6f || head.z > 2.6f || head.z < -2.6f)
                    rig.PlaceAt(roomFeet, roomForward);
                Physics.SyncTransforms();
            }
        }

        /// <summary>Debug console: jump to the next beat of the journey.</summary>
        public void DebugAdvance()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            switch (gm.State)
            {
                case GameState.Departure: Board(); break;
                case GameState.Voyage:
                    if (Current == Phase.Sailing) { StopAllCoroutines(); MoveBoat(EndPose().position, EndPose().rotation); boat.SetSail(false); boat.SetSinging(false); Current = Phase.Gearing; Narrator.Say("arrive_bank", true); }
                    else if (Current == Phase.Gearing) foreach (var g in gear) { if (g != null && !g.Worn) { g.gameObject.SetActive(true); g.PutOn(); } }
                    else if (Current == Phase.Ready) TryDescend();
                    break;
                case GameState.Ascent: SceneFlow.Instance?.Surface(); break;
                case GameState.Homecoming:
                    if (Current == Phase.Homeward) { StopAllCoroutines(); MoveBoat(boatHome.position, boatHome.rotation); boat.SetSail(false); Current = Phase.Home; gm.FinishRun(); }
                    break;
            }
        }

        Pose EndPose()
        {
            var a = PathPoint(path, 1f); var b = PathPoint(path, 0.97f); a.y = b.y = boat.transform.position.y;
            return new Pose(a, Quaternion.LookRotation(a - b));
        }
    }
}
