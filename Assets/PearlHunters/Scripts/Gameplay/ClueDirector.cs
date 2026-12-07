using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PearlHunters
{
    /// <summary>
    /// Runs the riddle and hunt phases: places the clues, tells the riddles, gives hints,
    /// combines the shell and map into the Pearl Map, and keeps the key with the player.
    /// </summary>
    public class ClueDirector : MonoBehaviour
    {
        public static ClueDirector Instance { get; private set; }

        public ClueItem mapPiece;
        public ClueItem shell;
        public ClueItem key;
        public ClueItem pearlMap;
        public InventorySocket mapSocket;
        public InventorySocket shellSocket;
        public InventorySocket keySocket;
        public LineRenderer hintBeam;
        public float idleTipSeconds = 50f;

        public Vector3 PlayCenter { get; private set; }
        public float PlayRadius { get; private set; } = 2f;

        float lastProgressTime;
        bool tipGiven;
        float riddleSilence;   // how long the guide has been silent during the Riddle state

        void Awake()
        {
            Instance = this;
            if (hintBeam != null) hintBeam.enabled = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            HideAll(); // in Start so every ClueItem has finished Awake
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.StateChanged += OnState;
            gm.ClueFound += OnClueFound;
            Narrator.LineFinished += OnLineFinished;
        }

        void OnDisable() => Narrator.LineFinished -= OnLineFinished;

        public void SetPlayArea(Vector3 center, float radius)
        {
            PlayCenter = center;
            PlayRadius = radius;
        }

        ClueItem[] Hunted => new[] { mapPiece, shell, key };

        void OnState(GameState from, GameState to)
        {
            switch (to)
            {
                case GameState.Menu:
                case GameState.Scan:
                    if (from != GameState.Scan) HideAll();
                    break;
                case GameState.Riddle:
                    PlaceClues(resume: false);
                    ResetStory();
                    lastProgressTime = Time.time;
                    // Clear first, then queue the opening card ahead of the greeting: card, chime, then Bu Saeed.
                    Narrator.Clear();
                    ShowChapter(0);
                    Narrator.Say("prologue_1");
                    Narrator.Say("prologue_2");
                    Narrator.Say("prologue_3");
                    Narrator.Say("prologue_4");
                    break;
                case GameState.Hunt:
                    if (from == GameState.Scan) { PlaceClues(resume: true); ResetStory(); TellNextRiddle(true); }
                    lastProgressTime = Time.time;
                    tipGiven = false;
                    break;
                case GameState.Puzzle:
                    if (from == GameState.Scan) PlaceClues(resume: true);
                    if (hintBeam != null) hintBeam.enabled = false;
                    break;
                case GameState.Underwater:
                    KeepKeyWithPlayer();
                    break;
            }
        }

        void OnLineFinished(string id)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (id == "prologue_4" && gm.State == GameState.Riddle) TellRiddle(ClueType.MapPiece);
            if (id == "riddle_map" && gm.State == GameState.Riddle)
            {
                gm.SetState(GameState.Hunt);
                Narrator.Say("hunt_tip");
            }
            // After each discovery is explained, the next riddle (and chapter) follows.
            if ((id == "found_map" || id == "found_shell" || id == "found_key" || id == "store_tip") && gm.State == GameState.Hunt)
                TellNextRiddle(false);
        }

        // ---------------------------------------------------------------- story beats

        readonly System.Collections.Generic.HashSet<int> chaptersShown = new System.Collections.Generic.HashSet<int>();
        readonly System.Collections.Generic.HashSet<ClueType> riddlesTold = new System.Collections.Generic.HashSet<ClueType>();

        void ResetStory()
        {
            chaptersShown.Clear();
            riddlesTold.Clear();
        }

        void ShowChapter(int n)
        {
            if (chaptersShown.Add(n)) Narrator.Chapter(n);
        }

        static string RiddleId(ClueType t) => t switch
        {
            ClueType.MapPiece => "riddle_map",
            ClueType.Shell => "riddle_shell",
            _ => "riddle_key"
        };

        /// <summary>Opens the clue's chapter and reads its riddle (once per run unless forced).</summary>
        public void TellRiddle(ClueType t, bool force = false)
        {
            if (!riddlesTold.Add(t) && !force) return;
            ShowChapter(StoryLines.ChapterFor(t));
            Narrator.Say(RiddleId(t));
        }

        /// <summary>Reads the riddle for the first clue, in story order, that has not been found yet.</summary>
        public void TellNextRiddle(bool force)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            foreach (var t in new[] { ClueType.MapPiece, ClueType.Shell, ClueType.Key })
            {
                if (gm.HasFound(t)) continue;
                TellRiddle(t, force);
                return;
            }
            if (!gm.PearlMapMade) Narrator.Say("need_combine");
        }

        void OnClueFound(ClueType t)
        {
            lastProgressTime = Time.time;
            if (hintBeam != null) hintBeam.enabled = false;
            var gm = GameManager.Instance;
            if (gm.CluesFound == 3 && !gm.PearlMapMade && t != ClueType.PearlMap)
                Narrator.Say("need_combine");
            if (t == ClueType.Key && !(key != null && key.IsSocketed)) Narrator.Say("store_tip");
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.IsPaused) return;
            // the Riddle state normally ends when the riddle line finishes; a hint or an early pickup interrupts the
            // prologue and clears the queue, so if the guide has gone quiet, start the hunt anyway
            if (gm.State == GameState.Riddle)
            {
                riddleSilence = Narrator.Idle ? riddleSilence + Time.deltaTime : 0f;
                if (riddleSilence > 2f) { riddleSilence = 0f; gm.SetState(GameState.Hunt); Narrator.Say("hunt_tip"); }
                return;
            }
            riddleSilence = 0f;
            if (gm.State != GameState.Hunt) return;
            if (!tipGiven && Time.time - lastProgressTime > idleTipSeconds)
            {
                tipGiven = true;
                Narrator.Say("hint_generic");
            }
            if (hintBeam != null && hintBeam.enabled)
            {
                var c = hintBeam.startColor; c.a = 0.35f + 0.25f * Mathf.Sin(Time.time * 4f);
                hintBeam.startColor = c;
                hintBeam.endColor = new Color(c.r, c.g, c.b, 0f);
            }
        }

        // ---------------------------------------------------------------- placement

        void HideAll()
        {
            foreach (var c in new[] { mapPiece, shell, key, pearlMap })
            {
                if (c == null) continue;
                if (c.Grab.isSelected && c.Grab.interactionManager != null)
                    c.Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)c.Grab);
                c.ResetClue();
                c.gameObject.SetActive(false);
            }
        }

        void PlaceClues(bool resume)
        {
            var gm = GameManager.Instance;
            var rig = PlayerRig.Instance;
            var player = rig != null ? rig.HeadPosition : PlayCenter;
            var portal = PortalController.Instance != null ? PortalController.Instance.transform.position : PlayCenter + Vector3.forward * 2f;
            float floor = rig != null ? rig.FloorY : 0f;
            var rules = gm != null && gm.Settings.seatedMode ? CluePlacement.Rules.Seated : CluePlacement.Rules.Standing;
            bool seated = gm != null && gm.Settings.seatedMode;
            int seed = System.Environment.TickCount;
            var clues = Hunted;

            // Virtual majlis: use the authored hiding places (under the table, behind the chest, against a bolster...).
            List<Vector3> spots = null;
            bool[] lyingFlat = new bool[clues.Length];
            var hideSpots = new List<ClueHideSpot>();
            foreach (var h in ClueHideSpot.Active) if (!seated || h.seatedReach) hideSpots.Add(h);
            var picked = CluePlacement.PickSpots(hideSpots.ConvertAll(h => h.transform.position), clues.Length, player, portal, rules, seed);
            if (picked != null)
            {
                spots = new List<Vector3>();
                for (int i = 0; i < clues.Length; i++)
                {
                    spots.Add(hideSpots[picked[i]].transform.position + Vector3.up * RestHeight(clues[i] != null ? clues[i].type : ClueType.Key));
                    lyingFlat[i] = true;
                }
            }
            // Mixed reality (or not enough spots): procedural placement that rests clues on real surfaces in nooks.
            spots ??= CluePlacement.Place(3, PlayCenter, floor, player, portal, PlayRadius, rules, seed, OverlapsScenery,
                p => Settle(p, floor, seated), p => Concealment(p, player));

            for (int i = 0; i < clues.Length; i++)
            {
                var c = clues[i];
                if (c == null) continue;
                bool alreadyFound = resume && gm != null && gm.HasFound(c.type);
                if (alreadyFound && gm.PearlMapMade && c.type != ClueType.Key) continue;
                c.gameObject.SetActive(true);
                c.ResetClue();
                var facing = Quaternion.LookRotation(Flat(player - spots[i])) * Quaternion.Euler(0, Random.Range(-30f, 30f), 0);
                c.MoveTo(spots[i], lyingFlat[i] || c.type != ClueType.Shell ? LieFlat(c.type, facing) : facing);
                if (alreadyFound)
                {
                    c.MarkDiscovered();
                    StoreInSocket(c);
                }
            }

            if (resume && gm != null && gm.PearlMapMade && pearlMap != null)
            {
                pearlMap.gameObject.SetActive(true);
                pearlMap.ResetClue();
                pearlMap.MarkDiscovered();
                StoreInSocket(pearlMap);
            }
        }

        /// <summary>True if a clue at <paramref name="p"/> would sit inside a wall or piece of furniture
        /// (ignores the player's rig, the clues themselves and trigger volumes).</summary>
        static bool OverlapsScenery(Vector3 p)
        {
            // Clues now rest on surfaces, so test the space the clue itself occupies just above its resting
            // point; touching the floor or a cushion top underneath is expected, not an overlap.
            var hits = Physics.OverlapSphere(p + Vector3.up * 0.07f, 0.06f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
                if (IsScenery(h)) return true;
            return false;
        }

        const float RestLift = 0.035f;   // clue pivot above the surface it rests on

        /// <summary>Height of a clue's pivot above the surface when it lies flat.</summary>
        static float RestHeight(ClueType t) => t switch
        {
            ClueType.MapPiece => 0.012f,
            ClueType.Key => 0.014f,
            _ => 0.022f
        };

        /// <summary>The map and key are modelled upright; lying flat they read as dropped and half-noticed.</summary>
        static Quaternion LieFlat(ClueType t, Quaternion facing) =>
            t == ClueType.Shell ? facing : facing * Quaternion.Euler(90f, 0f, 0f);

        static bool IsScenery(Collider c)
        {
            if (c == null || c.isTrigger) return false;
            var rig = PlayerRig.Instance;
            if (rig != null && c.transform.IsChildOf(rig.transform)) return false;
            return c.GetComponentInParent<ClueItem>() == null;
        }

        static bool SceneryRay(Vector3 from, Vector3 dir, float dist, out RaycastHit hit)
        {
            foreach (var h in Physics.RaycastAll(from, dir, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!IsScenery(h.collider)) continue;
                hit = h;
                return true;
            }
            hit = default;
            return false;
        }

        /// <summary>Drops a candidate onto whatever is below it (floor, cushion, table, shelf), so clues rest
        /// on things instead of floating. Seated players keep clues within reach (no drops to the floor).</summary>
        static Vector3 Settle(Vector3 p, float floorY, bool seated)
        {
            float landY = floorY;
            var hits = Physics.RaycastAll(p, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            foreach (var h in hits)
                if (IsScenery(h.collider) && h.distance < best) { best = h.distance; landY = Mathf.Max(floorY, h.point.y); }
            if (seated && landY < floorY + 0.45f) return p;
            return new Vector3(p.x, landY + RestLift, p.z);
        }

        /// <summary>0..1: how tucked away a resting spot is: furniture close around it, something overhead
        /// (under a table or shelf), and hidden from where the player stands when the hunt starts.</summary>
        static float Concealment(Vector3 p, Vector3 playerHead)
        {
            int around = 0;
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0, i * 45f, 0) * Vector3.forward;
                if (SceneryRay(p + Vector3.up * 0.03f, d, 0.35f, out _)) around++;
            }
            float c = Mathf.Min(around, 4) / 4f * 0.5f;                               // beside cushions, chest, walls
            if (SceneryRay(p + Vector3.up * 0.05f, Vector3.up, 1.0f, out _)) c += 0.25f;   // under a table or shelf
            var toClue = p - playerHead;
            if (SceneryRay(playerHead, toClue.normalized, toClue.magnitude - 0.05f, out _)) c += 0.35f;   // out of sight at the start
            return Mathf.Clamp01(c);
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0;
            return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized;
        }

        void StoreInSocket(ClueItem c)
        {
            var socket = c.type switch
            {
                ClueType.MapPiece or ClueType.PearlMap => mapSocket,
                ClueType.Shell => shellSocket,
                ClueType.Key => keySocket,
                _ => null
            };
            if (socket != null) StartCoroutine(StoreNextFrame(socket, c));
        }

        IEnumerator StoreNextFrame(InventorySocket socket, ClueItem c)
        {
            yield return null;
            socket.ForceStore(c);
        }

        // ---------------------------------------------------------------- combine

        public bool Combine(ClueItem map, ClueItem shellItem)
        {
            if (pearlMap == null || map == null || shellItem == null) return false;
            if (!map.gameObject.activeSelf || !shellItem.gameObject.activeSelf) return false;

            // Remember a hand that held either piece so the new map lands in it.
            IXRSelectInteractor hand = null;
            if (map.IsHeld) hand = map.Holder;
            else if (shellItem.IsHeld) hand = shellItem.Holder;

            var mid = (map.transform.position + shellItem.transform.position) * 0.5f;
            var rot = map.transform.rotation;
            var mgr = map.Grab.interactionManager;
            foreach (var c in new[] { map, shellItem })
            {
                if (c.Grab.isSelected && mgr != null) mgr.CancelInteractableSelection((IXRSelectInteractable)c.Grab);
                c.gameObject.SetActive(false);
            }

            pearlMap.gameObject.SetActive(true);
            pearlMap.ResetClue();
            pearlMap.MoveTo(mid, rot);
            if (pearlMap.sparkle != null) pearlMap.sparkle.Play();

            AudioService.PlayAt(Sfx.Combine, mid);
            HapticsService.Play(HapticPattern.Combine);

            if (hand != null && mgr != null && !(hand is XRSocketInteractor))
                mgr.SelectEnter(hand, (IXRSelectInteractable)pearlMap.Grab);
            else
                GameManager.Instance?.RegisterClueFound(ClueType.PearlMap);

            if (GameManager.Instance != null && !GameManager.Instance.HasFound(ClueType.PearlMap))
                GameManager.Instance.RegisterClueFound(ClueType.PearlMap);
            PortalController.Instance?.Ping();
            return true;
        }

        // ---------------------------------------------------------------- hints

        /// <summary>Paid hint (-100 points): the guide names the next clue and a light beam marks it.</summary>
        public void RequestHint()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.State == GameState.Puzzle) { SequencePuzzle.Instance?.GiveHint(); return; }
            if (gm.State != GameState.Hunt && gm.State != GameState.Riddle) { Narrator.Say("hint_generic"); return; }

            ClueItem target = null;
            foreach (var c in Hunted) if (c != null && c.gameObject.activeSelf && !c.Discovered) { target = c; break; }
            if (target == null)
            {
                if (!gm.PearlMapMade) Narrator.Say("need_combine", true);
                return;
            }

            gm.UseHint();
            Narrator.Say(StoryLines.HintFor(target.type), true);
            if (hintBeam != null)
            {
                var g = target.GetComponent<GlowVisual>();
                var col = g != null ? g.glowColor : Color.white;
                hintBeam.enabled = true;
                hintBeam.positionCount = 2;
                hintBeam.SetPosition(0, target.transform.position);
                hintBeam.SetPosition(1, target.transform.position + Vector3.up * 2.5f);
                hintBeam.startColor = col;
                hintBeam.endColor = new Color(col.r, col.g, col.b, 0f);
            }
        }

        /// <summary>Makes sure the key comes through the portal even if it was left on the floor.</summary>
        void KeepKeyWithPlayer()
        {
            if (key == null || !key.gameObject.activeSelf) return;
            if (key.IsHeld || key.IsSocketed) return;
            if (keySocket != null) keySocket.ForceStore(key);
        }

        /// <summary>Debug / accessibility: instantly finds every clue and joins the map.</summary>
        public void DebugFindAll()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.State == GameState.Riddle) gm.SetState(GameState.Hunt);
            foreach (var c in Hunted)
            {
                if (c == null || !c.gameObject.activeSelf) continue;
                c.MarkDiscovered();
                gm.RegisterClueFound(c.type);
            }
            if (!gm.PearlMapMade && mapPiece != null && shell != null) Combine(mapPiece, shell);
            if (key != null && key.gameObject.activeSelf && !key.IsSocketed) keySocket?.ForceStore(key);
        }
    }
}
