using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using PearlHunters.Environment;
using PearlHunters.UI;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PearlHunters.DebugTools
{
    /// <summary>
    /// Editor-only showcase recorder. Plays the whole game through a scripted camera route, one shot per line of the
    /// video's voice-over, and records every frame (1920x1080 JPG) and the game's own audio (Bu Saeed, music, sound
    /// effects) at a fixed 30 fps. Shot lengths come from Docs/Showcase/video/vo/durations.json, so each shot is as
    /// long as its narration. Writes frames/, game.raw (interleaved float stereo) and timeline.json to the output folder.
    /// Start it from the editor in Play mode at the main menu: ShowcaseDirector.Begin(folder).
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public class ShowcaseDirector : MonoBehaviour
    {
        public const int Fps = 30, Width = 1920, Height = 1080;
        public static ShowcaseDirector Instance { get; private set; }
        public static bool Done { get; private set; }
        public static string Status { get; private set; } = "";

        string outDir;
        Dictionary<string, float> vo = new Dictionary<string, float>();
        readonly List<string> timeline = new List<string>();
        Func<float, (Vector3 pos, Vector3 look)> path;
        float shotStart, shotLength, fov = 60f;
        int frame;
        RenderTexture rt;
        Texture2D tex;
        BinaryWriter audioOut;
        NativeArray<float> audioBuf;
        Camera cam;
        bool hands = true;

        public static void Begin(string folder)
        {
            if (Instance != null) return;
            Done = false;
            var go = new GameObject("ShowcaseDirector");
            DontDestroyOnLoad(go);
            var d = go.AddComponent<ShowcaseDirector>();
            d.outDir = folder;
        }

        void Start()
        {
            Instance = this;
            Directory.CreateDirectory(Path.Combine(outDir, "frames"));
            foreach (var f in Directory.GetFiles(Path.Combine(outDir, "frames"), "*.jpg")) File.Delete(f);
            var durPath = Path.Combine(outDir, "vo", "durations.json");
            if (File.Exists(durPath))
                foreach (var m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(durPath), "\"([a-z_]+)\":\\s*([0-9.]+)").Cast<System.Text.RegularExpressions.Match>())
                    vo[m.Groups[1].Value] = float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            rt = new RenderTexture(Width, Height, 24) { antiAliasing = 8 };
            tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            Time.captureFramerate = Fps;
            AudioRenderer.Start();
            audioOut = new BinaryWriter(File.Create(Path.Combine(outDir, "game.raw")));
            Application.onBeforeRender += ApplyCamera;
            foreach (var b in FindObjectsByType<BoundaryWarning>(FindObjectsInactive.Include)) { b.enabled = false; if (b.vignette) b.vignette.enabled = false; }
            foreach (var h in FindObjectsByType<HeadHeightGuard>(FindObjectsInactive.Include)) h.enabled = false;
            StartCoroutine(Run());
            StartCoroutine(CaptureLoop());
        }

        void OnDestroy()
        {
            Application.onBeforeRender -= ApplyCamera;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ capture

        void LateUpdate()
        {
            ApplyCamera();
            int n = AudioRenderer.GetSampleCountForCaptureFrame();
            int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            if (n > 0)
            {
                if (!audioBuf.IsCreated || audioBuf.Length != n * ch) { if (audioBuf.IsCreated) audioBuf.Dispose(); audioBuf = new NativeArray<float>(n * ch, Allocator.Persistent); }
                AudioRenderer.Render(audioBuf);
                foreach (var s in audioBuf) audioOut.Write(s);
            }
        }

        void ApplyCamera()
        {
            cam = Camera.main;
            if (cam == null || path == null) return;
            float t = shotLength > 0 ? Mathf.Clamp01((Time.time - shotStart) / shotLength) : 1f;
            var (p, l) = path(Mathf.SmoothStep(0f, 1f, t));
            cam.transform.position = p;
            if ((l - p).sqrMagnitude > 1e-6f) cam.transform.rotation = Quaternion.LookRotation(l - p, Vector3.up);
            cam.fieldOfView = fov;
        }

        IEnumerator CaptureLoop()
        {
            var eof = new WaitForEndOfFrame();
            while (true)
            {
                yield return eof;
                if (cam == null) continue;
                ApplyCamera();
                var prev = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = prev;
                var active = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply(false);
                RenderTexture.active = active;
                File.WriteAllBytes(Path.Combine(outDir, "frames", $"{frame:D5}.jpg"), tex.EncodeToJPG(92));
                frame++;
            }
        }

        // ------------------------------------------------------------------ shot helpers

        /// <summary>Starts a shot: its length is the narration plus lead-in and tail (or a fixed time for unnarrated shots).</summary>
        float Shot(string id, float fixedSeconds = 0f, float fieldOfView = 60f, bool showHands = false)
        {
            float len = vo.TryGetValue(id, out var v) ? v + 1.3f : fixedSeconds;
            shotStart = Time.time;
            shotLength = len;
            fov = fieldOfView;
            SetHands(showHands);
            bool narrated = vo.ContainsKey(id);
            SetVoice(!narrated);
            timeline.Add($"{{\"id\":\"{id}\",\"frame\":{frame},\"seconds\":{len.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"narrated\":{(narrated ? "true" : "false")}}}");
            Status = $"{id} at frame {frame}";
            Debug.Log("[Showcase] shot " + Status);
            return len;
        }

        void Move(Vector3 fromPos, Vector3 fromLook, Vector3 toPos, Vector3 toLook) =>
            path = t => (Vector3.Lerp(fromPos, toPos, t), Vector3.Lerp(fromLook, toLook, t));

        void Hold(Vector3 pos, Vector3 look) => path = _ => (pos, look);

        static void SetVoice(bool on)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Settings.voiceVolume = on ? 1f : 0f;
            gm.NotifySettingsChanged();
        }

        void SetHands(bool on)
        {
            hands = on;
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            foreach (var h in new[] { rig.leftHand, rig.rightHand })
            {
                if (h == null) continue;
                foreach (var r in h.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !on;
                foreach (var c in h.GetComponentsInChildren<Canvas>(true)) c.enabled = on;
            }
        }

        static WorldPanel Panel(string name) =>
            FindObjectsByType<Canvas>(FindObjectsInactive.Include).FirstOrDefault(c => c.name == name)?.GetComponent<WorldPanel>();

        static Button PanelButton(string panel, string label) =>
            FindObjectsByType<Canvas>(FindObjectsInactive.Include).FirstOrDefault(c => c.name == panel)?
                .GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Button_" + label || b.GetComponentInChildren<TMPro.TMP_Text>(true).text.Contains(label));

        static Vector3 Up(float y) => Vector3.up * y;

        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        IEnumerator Rest(float len, float used) { if (len - used > 0f) yield return new WaitForSeconds(len - used); }

        // ------------------------------------------------------------------ the route

        IEnumerator Run()
        {
            var gm = GameManager.Instance;
            var main = Camera.main.transform;
            Vector3 menuPos = main.position, menuLook = main.position + main.forward * 2f;
            var guide = GuideSpirit.Instance != null ? GuideSpirit.Instance.transform : null;
            yield return null;

            // 1 title: the main menu
            float len = Shot("title", fieldOfView: 60f);
            Move(menuPos - main.forward * 0.25f, menuLook, menuPos + main.forward * 0.1f, menuLook);
            yield return Wait(len);

            // 2 the majlis: a slow move across the room
            len = Shot("majlis", fieldOfView: 70f);
            Panel("MainMenu")?.Show(false);
            Move(new Vector3(2.0f, 1.9f, -2.1f), new Vector3(-0.2f, 1.0f, 1.2f), new Vector3(-1.6f, 1.7f, -2.0f), new Vector3(0.6f, 1.0f, 1.3f));
            yield return Wait(len);

            // 3 Bu Saeed greets the player (his own voice)
            var gp = guide != null ? guide.position : new Vector3(-1f, 0f, 1f);
            var gf = guide != null ? Vector3.ProjectOnPlane(guide.forward, Vector3.up).normalized : Vector3.back;
            Hold(gp + gf * 2.2f + Up(1.55f), gp + Up(1.45f));
            len = Shot("bu_intro", 15f, 45f);
            gm.StartNewRun();
            yield return null;
            if (gm.State == GameState.Tutorial) gm.FinishTutorial();
            Move(gp + gf * 2.4f + Up(1.55f), gp + Up(1.45f), gp + gf * 1.6f + Up(1.6f), gp + Up(1.5f));
            yield return Wait(len);

            // 4 who he is (narrated; his lines carry on as subtitles)
            len = Shot("guide", fieldOfView: 50f);
            var side = Vector3.Cross(Vector3.up, gf);
            Move(gp + gf * 1.5f + side * 0.9f + Up(1.5f), gp + Up(1.35f), gp + gf * 1.2f - side * 0.6f + Up(1.55f), gp + Up(1.45f));
            yield return Wait(len);

            // 5 pour the gahwa
            len = Shot("gahwa", fieldOfView: 45f);
            yield return PourGahwa(len);

            // 6 the mandoos
            len = Shot("mandoos", fieldOfView: 50f);
            var mandoos = FindAnyObjectByType<MandoosChest>();
            if (mandoos != null)
            {
                var m = mandoos.transform;
                var mf = Vector3.ProjectOnPlane(m.forward, Vector3.up).normalized;
                if (Vector3.Dot(mf, -m.position) < 0) mf = -mf;   // look from the room side
                Move(m.position + mf * 1.6f + Up(1.4f), m.position + Up(0.4f), m.position + mf * 1.1f + Up(1.2f), m.position + Up(0.4f));
                yield return Wait(1.2f);
                if (!mandoos.Open) mandoos.Toggle();
                yield return Rest(len, 1.2f);
            }
            else yield return Wait(len);

            // 7 the hunt: the riddle, then the glowing map piece
            len = Shot("hunt", fieldOfView: 55f);
            Narrator.Clear();
            if (gm.State == GameState.Scan || gm.State == GameState.Riddle) gm.SetState(GameState.Hunt, true);
            ClueDirector.Instance?.TellRiddle(ClueType.MapPiece, true);
            yield return null;
            var map = ClueItem.Find(ClueType.MapPiece);
            var mp = map != null ? map.transform.position : Vector3.zero;
            var toMap = Vector3.ProjectOnPlane(mp - new Vector3(0, mp.y, 0), Vector3.up);
            var away = toMap.sqrMagnitude > 0.01f ? -toMap.normalized : Vector3.back;
            Move(mp + away * 3.0f + Up(1.6f - mp.y), mp, mp + away * 0.9f + Up(1.45f - mp.y), mp);
            yield return Wait(len);

            // 8 grab and scale it (first person, hands visible)
            len = Shot("grab", fieldOfView: 60f, showHands: true);
            var eye = mp + away * 0.9f + Up(1.45f - mp.y);
            Hold(eye, mp);
            if (map != null)
            {
                var start = map.transform.position;
                var hold = eye - away * 0.45f + Up(-0.12f);
                var rb = map.GetComponent<Rigidbody>();
                if (rb) rb.isKinematic = true;
                var baseScale = map.transform.localScale;
                for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f)
                {
                    map.transform.position = Vector3.Lerp(start, hold, Mathf.SmoothStep(0, 1, t));
                    map.transform.rotation = Quaternion.Slerp(map.transform.rotation, Quaternion.LookRotation(hold - eye) * Quaternion.Euler(-60, 0, 0), t);
                    path = _ => (eye, Vector3.Lerp(mp, hold, Mathf.SmoothStep(0, 1, t)));
                    yield return null;
                }
                Hold(eye, hold);
                map.MarkDiscovered();
                gm.RegisterClueFound(ClueType.MapPiece);
                for (float t = 0; t < 1f; t += Time.deltaTime / 1.4f) { map.transform.localScale = baseScale * Mathf.Lerp(1f, 2.2f, Mathf.SmoothStep(0, 1, t)); yield return null; }
                yield return Wait(0.8f);
                for (float t = 0; t < 1f; t += Time.deltaTime / 1.0f) { map.transform.localScale = baseScale * Mathf.Lerp(2.2f, 1f, Mathf.SmoothStep(0, 1, t)); yield return null; }
                yield return Rest(len, 4.4f);
            }
            else yield return Wait(len);

            // 9 find the rest and join the Pearl Map
            len = Shot("combine", fieldOfView: 50f);
            ClueDirector.Instance?.DebugFindAll();
            yield return null;
            var pearlMap = ClueItem.Find(ClueType.PearlMap);
            var pm = pearlMap != null ? pearlMap.transform.position : mp;
            Move(pm + away * 1.2f + Up(0.6f), pm, pm + away * 0.7f + Up(0.4f), pm);
            yield return Wait(len);

            // 10 the season puzzle
            Narrator.Clear();
            if (gm.State == GameState.Hunt) gm.SetState(GameState.Puzzle, true);
            yield return null;
            len = Shot("puzzle", fieldOfView: 55f);
            var puzzle = SequencePuzzle.Instance;
            if (puzzle != null)
            {
                var canvas = puzzle.GetComponentInChildren<Canvas>(true);
                var pt = canvas != null ? canvas.transform : puzzle.transform;
                Hold(pt.position - pt.forward * 1.5f, pt.position);
                yield return Wait(1.6f);
                for (int s = 0; s < SequenceLogic.Steps.Length; s++)
                {
                    var b = pt.GetComponentsInChildren<Button>(true).FirstOrDefault(x => x.GetComponentInChildren<TMPro.TMP_Text>(true).text.Contains(SequenceLogic.Steps[s]));
                    b?.onClick.Invoke();
                    yield return Wait(1.4f);
                }
                yield return Rest(len, 1.6f + 1.4f * SequenceLogic.Steps.Length);
            }
            else yield return Wait(len);

            // 11 through the door to the jetty and the sambuk
            if (gm.State == GameState.Puzzle) gm.SetState(GameState.Departure, true);
            len = Shot("departure", fieldOfView: 60f);
            var journey = JourneyDirector.Instance;
            var boat = journey != null && journey.boat != null ? journey.boat.transform : null;
            var bp = boat != null ? boat.position : new Vector3(0, 0, 20);
            var jettyGo = GameObject.Find("Jetty Guide Spot");
            var jetty = jettyGo != null ? jettyGo.transform.position : bp + new Vector3(0, 0, -6);
            Move(new Vector3(0.6f, 1.8f, 1.6f), bp + Up(2f), jetty + new Vector3(-2.5f, 2.2f, -3.5f), bp + Up(2.5f));
            yield return Wait(len);

            // 12 cast off and sail
            journey?.DebugAdvance();   // board
            yield return null;
            len = Shot("voyage", fieldOfView: 50f);
            if (boat != null) path = t => (boat.position + new Vector3(14f - 6f * t, 6f, -10f + 2f * t), boat.position + Up(2f));
            yield return Wait(len);

            // 13 arrive and put on the dive gear
            journey?.DebugAdvance();   // arrive at the bank
            yield return null;
            len = Shot("gear", fieldOfView: 60f, showHands: true);
            var rig = PlayerRig.Instance;
            Func<Vector3> head = () => rig != null && rig.origin != null ? rig.origin.transform.position + Up(1.6f) : bp + Up(3f);
            var gear = journey != null && journey.gear != null ? journey.gear.Where(g => g != null).ToArray() : new DiveGear[0];
            var gearPoint = gear.Length > 0 ? gear[0].transform.position : bp + Up(1.5f);
            path = _ => (head(), gearPoint);
            yield return Wait(1.5f);
            foreach (var g in gear)
            {
                gearPoint = g.transform.position;
                yield return Wait(1.2f);
                g.gameObject.SetActive(true);
                g.PutOn();
                yield return Wait(1.6f);
            }
            var deckFwd = boat != null ? boat.forward : Vector3.forward;
            path = _ => (head(), head() + deckFwd * 3f + Up(-0.6f));
            yield return Rest(len, 1.5f + 2.8f * gear.Length);

            // 14 over the side with the stone (unnarrated: splash and descent)
            len = Shot("dive", 6f, 60f);
            journey?.DebugAdvance();   // ready -> descend
            yield return Wait(len);

            // 15 the reef
            len = Shot("reef", fieldOfView: 70f);
            var spawn = GameObject.Find("UnderwaterSpawn");
            var sp = spawn != null ? spawn.transform.position : Vector3.zero;
            Move(sp + Up(1.7f), sp + new Vector3(3f, 0.6f, 8f), sp + new Vector3(1.5f, 2.6f, 2.5f), sp + new Vector3(-3f, 0.4f, 9f));
            yield return Wait(len);

            // 16 teleport anchors: look at the next glowing anchor, then jump to it
            len = Shot("teleport", fieldOfView: 65f);
            var anchors = FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationAnchor>(FindObjectsInactive.Exclude)
                .Select(a => a.transform.position).OrderBy(p => (p - sp).sqrMagnitude).ToArray();
            if (anchors.Length >= 2)
            {
                var a0 = anchors[0]; var a1 = anchors[1];
                Hold(a0 + Up(1.6f) + (a0 - a1).normalized * 0.5f, a1 + Up(0.3f));
                yield return Wait(len * 0.5f);
                Hold(a1 + Up(1.6f), a1 + (a1 - a0).normalized * 4f + Up(0.6f));
                yield return Wait(len * 0.5f);
            }
            else yield return Wait(len);

            // 17 the four heritage moments
            len = Shot("moments", fieldOfView: 50f);
            float each = len / 4f;
            var rope = FindAnyObjectByType<SeibRopeMoment>();
            if (rope != null) { var p = rope.transform.position; Hold(p + new Vector3(1.0f, 0.3f, -1.0f), p + Up(-0.3f)); yield return Wait(0.8f); rope.Tug(); yield return Wait(0.6f); rope.Tug(); yield return Wait(each - 1.4f); } else yield return Wait(each);
            var clip = FindAnyObjectByType<NoseClipMoment>();
            if (clip != null) { var p = clip.transform.position; Hold(p + new Vector3(0.6f, 0.45f, -0.6f), p); yield return Wait(0.8f); clip.Wear(); yield return Wait(each - 0.8f); } else yield return Wait(each);
            var oysters = FindObjectsByType<OysterMoment>(FindObjectsInactive.Exclude);
            if (oysters.Length > 0) { var p = oysters[0].transform.position; Hold(p + new Vector3(0.5f, 0.6f, -0.7f), p); yield return Wait(0.6f); foreach (var o in oysters.Take(3)) { o.Open(); yield return Wait(0.7f); } yield return Wait(Mathf.Max(0f, each - 0.6f - 0.7f * Mathf.Min(3, oysters.Length))); } else yield return Wait(each);
            var drum = FindAnyObjectByType<DrumMoment>();
            if (drum != null) { var p = drum.transform.position; Hold(p + new Vector3(0.7f, 0.6f, -0.8f), p); yield return Wait(0.5f); for (int i = 0; i < 3; i++) { drum.Hit(); yield return Wait(0.45f); } yield return Wait(Mathf.Max(0f, each - 1.85f)); } else yield return Wait(each);

            // 18 the wreck, then the key opens the chest
            len = Shot("wreck", fieldOfView: 55f);
            var wreck = GameObject.Find("Dhow Wreck");
            var chest = PearlChest.Instance;
            var cp = chest != null ? chest.transform.position : sp;
            var wp = wreck != null ? wreck.transform.position : cp;
            Move(wp + new Vector3(4.5f, 2.4f, -3.5f), wp + Up(0.8f), cp + new Vector3(-0.9f, 1.2f, -1.4f), cp + Up(0.3f));
            yield return Wait(len);
            Narrator.Clear();
            len = Shot("bu_chest", 7f, 45f);
            Hold(cp + new Vector3(-0.8f, 1.1f, -1.2f), cp + Up(0.3f));
            var key = ClueItem.Find(ClueType.Key);
            if (chest != null && key != null)
            {
                key.MoveTo(chest.lockPoint != null ? chest.lockPoint.position : cp, key.transform.rotation);
                chest.TryUnlockWith(key);
            }
            yield return Wait(len);

            // 19 surface and sail home
            len = Shot("surface", 4f, 60f);
            if (gm.State == GameState.Chest) gm.SetState(GameState.Ascent, true);
            journey?.DebugAdvance();   // Ascent -> surface
            yield return Wait(len);
            len = Shot("homecoming", fieldOfView: 50f);
            if (boat != null) path = t => (boat.position + new Vector3(-12f + 4f * t, 5f, -9f), boat.position + Up(2f));
            yield return Wait(len);

            // 20 results and the quiz
            Narrator.Clear();
            var restPos = jetty + new Vector3(0f, 1.65f, -1.5f);
            var restLook = restPos + (bp - jetty).normalized * 2f;
            Hold(restPos, restLook);
            yield return null;
            yield return null;
            journey?.DebugAdvance();   // home -> results
            if (gm.State != GameState.Results) gm.FinishRun();
            yield return null;
            len = Shot("results", fieldOfView: 60f);
            var res = Panel("Results");
            if (res != null) { var t = res.transform; Hold(t.position - t.forward * 1.9f, t.position); }
            yield return Wait(3.5f);
            PanelButton("Results", "Pearl Quiz")?.onClick.Invoke();
            var ui = UIManager.Instance;
            for (int q = 0; q < 3 && ui != null; q++)
            {
                yield return Wait(1.6f);
                ui.AnswerQuiz(ui.QuizCorrectIndex);
                yield return Wait(1.0f);
                ui.NextQuiz();
            }
            yield return Rest(len, 3.5f + 3 * 2.6f);

            // 21 credits
            len = Shot("credits", fieldOfView: 60f);
            ui?.NextQuiz();   // after the last answer the quiz button opens the credits
            var cr = Panel("Credits");
            if (cr != null) { var t = cr.transform; Hold(t.position - t.forward * 1.9f, t.position); }
            yield return Wait(len + 2.5f);

            Finish();
        }

        IEnumerator PourGahwa(float len)
        {
            var pour = FindAnyObjectByType<GahwaPour>();
            var cup = FinjanCup.All.FirstOrDefault(c => c != null);
            if (pour == null || cup == null || pour.spout == null) { yield return Wait(len); yield break; }
            var d = pour.transform;
            var rim = cup.Rim;
            var fromDir = Vector3.ProjectOnPlane(d.position - rim, Vector3.up).normalized;
            if (fromDir.sqrMagnitude < 0.01f) fromDir = Vector3.right;
            var camSide = Vector3.Cross(Vector3.up, fromDir);
            Move(rim + camSide * 0.75f + fromDir * 0.15f + Up(0.35f), rim + fromDir * 0.12f + Up(0.08f), rim + camSide * 0.6f + fromDir * 0.1f + Up(0.28f), rim + fromDir * 0.08f + Up(0.05f));
            pour.enabled = false;
            var rb = pour.GetComponent<Rigidbody>();
            if (rb) rb.isKinematic = true;
            Vector3 p0 = d.position; Quaternion r0 = d.rotation;
            // face the spout towards the cup, then tip it until the stream lands in the finjan
            var spoutFlat = Vector3.ProjectOnPlane(pour.spout.position - d.position, Vector3.up);
            var yaw = Quaternion.FromToRotation(spoutFlat.normalized, -fromDir);
            var faced = yaw * r0;
            var axis = Vector3.Cross(Vector3.up, -fromDir);
            Vector3 target = rim + Up(0.1f);
            yield return Wait(0.6f);
            float used = 0.6f;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.4f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                d.rotation = Quaternion.AngleAxis(68f * k, axis) * Quaternion.Slerp(r0, faced, k);
                var lift = Vector3.Lerp(p0, p0 + Up(0.15f), k);
                d.position = lift;
                var spoutNow = pour.spout.position;
                d.position += Vector3.Lerp(Vector3.zero, target - spoutNow, k);
                yield return null;
            }
            used += 1.4f;
            if (pour.stream != null) pour.stream.Play();
            for (float t = 0; t < 1f; t += Time.deltaTime / pour.fillSeconds) { cup.AddFill(Time.deltaTime / pour.fillSeconds); yield return null; }
            used += pour.fillSeconds;
            if (pour.stream != null) pour.stream.Stop();
            pour.DebugPour();
            var tipped = d.rotation; var tippedPos = d.position;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                d.SetPositionAndRotation(Vector3.Lerp(tippedPos, p0, k), Quaternion.Slerp(tipped, r0, k));
                yield return null;
            }
            used += 1.2f;
            pour.enabled = true;
            yield return Rest(len, used);
        }

        void Finish()
        {
            StopAllCoroutines();
            AudioRenderer.Stop();
            audioOut?.Flush();
            audioOut?.Close();
            if (audioBuf.IsCreated) audioBuf.Dispose();
            Time.captureFramerate = 0;
            SetHands(true);
            SetVoice(true);
            var sb = new StringBuilder();
            sb.Append("{\"fps\":").Append(Fps).Append(",\"frames\":").Append(frame)
              .Append(",\"sampleRate\":").Append(AudioSettings.outputSampleRate)
              .Append(",\"channels\":").Append(AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2)
              .Append(",\"shots\":[").Append(string.Join(",", timeline)).Append("]}");
            File.WriteAllText(Path.Combine(outDir, "timeline.json"), sb.ToString());
            Status = $"done: {frame} frames";
            Debug.Log("[Showcase] " + Status);
            Done = true;
            Destroy(gameObject);
        }
    }
}
