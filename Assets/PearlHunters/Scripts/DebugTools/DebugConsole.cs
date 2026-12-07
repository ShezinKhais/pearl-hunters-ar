using UnityEngine;
using UnityEngine.InputSystem;

namespace PearlHunters.DebugTools
{
    /// <summary>
    /// Editor and development-build shortcuts so the whole flow can be tested without a headset
    /// (use alongside the XR Interaction Simulator).
    ///   F1 help    F2 advance one step    F3 bring nearest clue to the right hand
    ///   F4 hint    F5 wipe save    F6 FPS overlay    F7 cycle room mode
    /// </summary>
    public class DebugConsole : MonoBehaviour
    {
        bool showHelp;
        bool showFps = true;
        float fps;
        GUIStyle style;

        void Awake()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) enabled = false;
        }

        void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame) showHelp = !showHelp;
            if (kb.f2Key.wasPressedThisFrame) Advance();
            if (kb.f3Key.wasPressedThisFrame) BringClue();
            if (kb.f4Key.wasPressedThisFrame) ClueDirector.Instance?.RequestHint();
            if (kb.f5Key.wasPressedThisFrame) { SaveSystem.Delete(); Debug.Log("[Debug] Save wiped"); }
            if (kb.f6Key.wasPressedThisFrame) showFps = !showFps;
            if (kb.f7Key.wasPressedThisFrame && GameManager.Instance != null)
            {
                var st = GameManager.Instance.Settings;
                st.environment = (EnvironmentMode)(((int)st.environment + 1) % 3);
                GameManager.Instance.NotifySettingsChanged();
                Debug.Log("[Debug] Room mode " + st.environment);
            }
        }

        /// <summary>Moves the game forward one meaningful step from any state.</summary>
        public static void Advance()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            switch (gm.State)
            {
                case GameState.Menu: gm.StartNewRun(); break;
                case GameState.Tutorial: gm.FinishTutorial(); break;
                case GameState.Scan: break; // completes on its own in a couple of seconds
                case GameState.Riddle: Narrator.Clear(); gm.SetState(GameState.Hunt); break;
                case GameState.Hunt: ClueDirector.Instance?.DebugFindAll(); break;
                case GameState.Puzzle: SequencePuzzle.Instance?.DebugSolve(); break;
                case GameState.PortalOpen: PortalController.Instance?.TryEnter(); break;
                case GameState.Departure:
                case GameState.Voyage:
                case GameState.Ascent:
                case GameState.Homecoming: JourneyDirector.Instance?.DebugAdvance(); break;
                case GameState.Underwater:
                    var key = ClueItem.Find(ClueType.Key);
                    if (PearlChest.Instance != null && key != null)
                    {
                        key.MoveTo(PearlChest.Instance.lockPoint != null ? PearlChest.Instance.lockPoint.position : PearlChest.Instance.transform.position, key.transform.rotation);
                        PearlChest.Instance.TryUnlockWith(key);
                    }
                    break;
                case GameState.Results: SceneFlow.Instance?.ReturnHome(GameState.Menu); break;
            }
        }

        static void BringClue()
        {
            var rig = PlayerRig.Instance;
            if (rig == null || rig.rightHand == null) return;
            ClueItem best = null;
            float bestD = float.MaxValue;
            foreach (var c in ClueItem.Active)
            {
                if (c.Discovered) continue;
                float d = (c.transform.position - rig.rightHand.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            if (best != null) best.MoveTo(rig.rightHand.position + rig.rightHand.forward * 0.15f, best.transform.rotation);
        }

        void OnGUI()
        {
            if (style == null) style = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.UpperLeft, richText = true };
            var gm = GameManager.Instance;
            if (showFps && gm != null)
            {
                GUI.Box(new Rect(10, 10, 330, 70),
                    $"<b>{fps:0} FPS</b>   state <b>{gm.State}</b>{(gm.IsPaused ? " (paused)" : "")}\n" +
                    $"time {ScoreCalculator.FormatTime(gm.ElapsedSeconds)}  clues {gm.CluesFound}/3  hints {gm.HintsUsed}\nF1 debug help", style);
            }
            if (showHelp)
            {
                GUI.Box(new Rect(10, 90, 330, 150),
                    "F2  advance one step\nF3  bring nearest clue to right hand\nF4  hint\nF5  wipe save\nF6  toggle this overlay\nF7  cycle room mode\nM   wrist pause menu\nB   toggle right-hand ray\nPgUp/PgDn  scale held clue", style);
            }
        }
    }
}
