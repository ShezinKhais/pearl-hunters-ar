using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using PearlHunters.Environment;

namespace PearlHunters
{
    /// <summary>
    /// Keyboard and mouse play when no headset is connected (switches itself on and off as a headset comes and goes).
    /// WASD walks (through the normal locomotion, so walls, stairs and the boat still work), holding the right mouse
    /// button looks around, the mouse aims the right hand's ray, left click grabs and presses buttons, R plus a sideways mouse tilts what
    /// you hold (to pour), F uses it, I stores it on the wrist, scroll scales it, H shows the controls.
    /// </summary>
    [DefaultExecutionOrder(-40)]   // after SmoothLocomotion has read its input, before interactors process
    public class DesktopControls : MonoBehaviour
    {
        public static DesktopControls Instance { get; private set; }
        /// <summary>True while the game is being played with keyboard and mouse.</summary>
        public static bool Active => Instance != null && Instance.active;
        /// <summary>Raised when keyboard-and-mouse play switches on or off (UI swaps its control hints).</summary>
        public static event System.Action<bool> ModeChanged;

        public float eyeHeight = 1.6f;
        public float lookSensitivity = 0.15f;
        public float handReach = 0.4f;
        public float pourRoll = 115f;

        XROrigin origin;
        PlayerRig rig;
        bool active;
        float nextCheck;
        float pitch;
        float roll;
        float rollTarget;
        Vector2 pourScreen = new Vector2(float.NaN, float.NaN);
        public float pourSensitivity = 0.6f;   // degrees of tilt per pixel of sideways mouse movement while R is held
        float storeUntil = -1f;
        Transform storeTarget;
        bool showHelp = true;
        float helpHideAt;
        GUIStyle box, hintStyle;
        string hint;

        XRInputButtonReader.InputSourceMode selectMode, activateMode, uiMode;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.5f;
                bool want = !DebugTools.SimulatorGuard.RealHeadsetPresent(out _) && Keyboard.current != null && Mouse.current != null;
                if (want != active) SetActive(want);
            }
            if (!active) return;
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb == null || mouse == null || rig == null || rig.head == null) return;

            // --- look (hold right mouse button)
            var cam = rig.head;
            if (mouse.rightButton.isPressed)
            {
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
                var d = mouse.delta.ReadValue() * lookSensitivity;
                if (origin != null) origin.RotateAroundCameraUsingOriginUp(d.x);
                pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
            }
            else if (Cursor.lockState != CursorLockMode.None) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            var lp = cam.localPosition; lp.x = 0f; lp.z = 0f; lp.y = eyeHeight; cam.localPosition = lp;

            // --- the right hand follows the mouse: its ray goes where the cursor points
            var camera = cam.GetComponent<Camera>();
            // R pours: the hand stays where it was when R went down, and moving the mouse left or right
            // tilts what you hold to that side (release R and it comes back upright).
            bool pouring = kb.rKey.isPressed && !mouse.rightButton.isPressed;
            if (pouring)
            {
                if (kb.rKey.wasPressedThisFrame || float.IsNaN(pourScreen.x)) pourScreen = mouse.position.ReadValue();
                rollTarget = Mathf.Clamp(rollTarget + mouse.delta.ReadValue().x * pourSensitivity, -pourRoll, pourRoll);
            }
            else { pourScreen = new Vector2(float.NaN, float.NaN); rollTarget = 0f; }
            Ray ray = camera != null && !mouse.rightButton.isPressed
                ? camera.ScreenPointToRay(pouring ? pourScreen : mouse.position.ReadValue())
                : new Ray(cam.position, cam.forward);
            roll = Mathf.MoveTowards(roll, rollTarget, 260f * Time.deltaTime);
            if (rig.rightHand != null)
            {
                if (storeTarget != null && Time.time < storeUntil)
                    rig.rightHand.SetPositionAndRotation(storeTarget.position, storeTarget.rotation);
                else
                {
                    storeTarget = null;
                    rig.rightHand.SetPositionAndRotation(ray.origin + ray.direction * handReach - cam.up * 0.06f,
                        Quaternion.LookRotation(ray.direction, cam.up) * Quaternion.Euler(0f, 0f, -roll));
                }
            }
            // the left hand rests low in view, wrist turned up so its inventory slots are visible
            if (rig.leftHand != null)
                rig.leftHand.SetPositionAndRotation(cam.position + cam.forward * 0.38f - cam.up * 0.22f - cam.right * 0.2f,
                    cam.rotation * Quaternion.Euler(-35f, 20f, 70f));

            // --- buttons
            var ri = rig.rightInteractor;
            if (ri != null)
            {
                ri.enableFarCasting = true;
                bool grab = mouse.leftButton.isPressed && !(storeTarget != null && Time.time >= storeUntil - 0.15f);
                ri.selectInput.QueueManualState(grab, grab ? 1f : 0f);
                ri.uiPressInput.QueueManualState(mouse.leftButton.isPressed, mouse.leftButton.isPressed ? 1f : 0f);
                ri.activateInput.QueueManualState(kb.fKey.isPressed, kb.fKey.isPressed ? 1f : 0f);

                // I: carry what you hold to the nearest free wrist slot and let go there
                if (kb.iKey.wasPressedThisFrame && ri.hasSelection)
                {
                    float best = float.MaxValue;
                    foreach (var s in FindObjectsByType<InventorySocket>(FindObjectsInactive.Exclude))
                    {
                        if (s.hasSelection || !s.Accepts(ri.interactablesSelected[0].transform)) continue;
                        float dd = (s.transform.position - cam.position).sqrMagnitude;
                        if (dd < best) { best = dd; storeTarget = s.transform; }
                    }
                    if (storeTarget != null) storeUntil = Time.time + 0.5f;
                }

                var held = ri.hasSelection ? ri.interactablesSelected[0].transform : null;
                hint = HintFor(held);
                // F: the held item's own action, for the ones a headset player does with body movement
                if (kb.fKey.wasPressedThisFrame && held != null) UseHeld(held);
                // Left click on a glowing anchor teleports there (underwater), like the controller's teleport ray
                if (mouse.leftButton.wasPressedThisFrame && held == null && camera != null && !mouse.rightButton.isPressed)
                    TryTeleport(ray);
            }
            if (kb.hKey.wasPressedThisFrame) { showHelp = !showHelp; helpHideAt = float.MaxValue; }
            if (Time.unscaledTime > helpHideAt) showHelp = false;
        }

        /// <summary>F does what a headset player does by moving: wear the gear, hold the fattam to the nose, pull the rope.</summary>
        static void UseHeld(Transform held)
        {
            var gear = held.GetComponentInParent<DiveGear>();
            if (gear != null) { gear.PutOn(); return; }
            var clip = held.GetComponentInParent<NoseClipMoment>();
            if (clip != null && clip.Usable) { clip.Wear(); return; }
            var rope = held.GetComponentInParent<SeibRopeMoment>();
            if (rope != null && rope.Usable) rope.Tug();
            // clue items, the dive stone, oysters and the drum already answer F through their activate event
        }

        /// <summary>The on-screen line telling a keyboard player what F (or I) does with what they hold.</summary>
        static string HintFor(Transform held)
        {
            if (held == null) return null;
            if (held.GetComponentInParent<DiveGear>() != null) return "F  put it on";
            var clip = held.GetComponentInParent<NoseClipMoment>();
            if (clip != null && clip.Usable) return "F  put the fattam on (hold your breath)";
            var rope = held.GetComponentInParent<SeibRopeMoment>();
            if (rope != null && rope.Usable) return "F  tug the rope (twice)";
            if (held.GetComponentInParent<OysterMoment>() != null) return "F  prise it open";
            if (held.GetComponentInParent<DrumMoment>() != null) return "F  strike the drum";
            var clue = held.GetComponentInParent<ClueItem>();
            if (clue != null)
            {
                var gm = GameManager.Instance;
                switch (clue.type)
                {
                    case ClueType.MapPiece: return gm != null && gm.HasFound(ClueType.Shell) ? "F  join the map and the shell" : "F  unfold the map      I  store it";
                    case ClueType.Shell: return gm != null && gm.HasFound(ClueType.MapPiece) ? "F  join the shell and the map" : "I  store it on your wrist";
                    case ClueType.Key: return "F  use the key (at the chest)      I  store it";
                    case ClueType.PearlMap: return "Scroll  enlarge / shrink      I  store it";
                }
            }
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Voyage) return "F  dive";
            return null;
        }

        void TryTeleport(Ray ray)
        {
            if (!rig.TeleportEnabled) return;
            var hits = Physics.RaycastAll(ray, 40f, ~0, QueryTriggerInteraction.Collide);
            float solid = float.MaxValue;
            foreach (var h in hits)
                if (!h.collider.isTrigger && h.collider.GetComponentInParent<TeleportationAnchor>() == null) solid = Mathf.Min(solid, h.distance);
            TeleportationAnchor best = null;
            float bestD = float.MaxValue;
            foreach (var h in hits)
            {
                var a = h.collider.GetComponentInParent<TeleportationAnchor>();
                if (a == null || !a.isActiveAndEnabled || h.distance > solid + 0.5f || h.distance >= bestD) continue;
                best = a; bestD = h.distance;
            }
            if (best == null) return;
            // a jump of more than a metre: the underwater director plays the teleport sound and haptics for it
            rig.PlaceAt(best.teleportAnchorTransform != null ? best.teleportAnchorTransform : best.transform);
        }

        void SetActive(bool on)
        {
            active = on;
            rig = PlayerRig.Instance;
            origin = GetComponent<XROrigin>();
            if (rig == null) return;
            // the device simulator would fight us for the camera and hands
            if (on)
                foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
                    if (b != null && b.GetType().Name.Contains("Simulator") && !(b is DebugTools.SimulatorGuard)) b.gameObject.SetActive(false);
            foreach (var tpd in GetComponentsInChildren<TrackedPoseDriver>(true)) tpd.enabled = !on;
            // With nothing tracked, XRI's modality manager switches the controller objects (and their interactors)
            // off, so nothing could be grabbed. The mouse is the controller now: keep them on while it drives.
            foreach (var mm in FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>(FindObjectsInactive.Include))
            {
                mm.enabled = !on;
                if (on)
                {
                    if (mm.leftController != null) mm.leftController.SetActive(true);
                    if (mm.rightController != null) mm.rightController.SetActive(true);
                    if (mm.leftHand != null) mm.leftHand.SetActive(false);
                    if (mm.rightHand != null) mm.rightHand.SetActive(false);
                }
            }
            if (on && rig.rightInteractor != null && !rig.rightInteractor.gameObject.activeInHierarchy)
                for (var t = rig.rightInteractor.transform; t != null && t != transform; t = t.parent) t.gameObject.SetActive(true);
            if (on && rig.leftHand != null) rig.leftHand.gameObject.SetActive(true);
            var ri = rig.rightInteractor;
            if (ri != null)
            {
                if (on)
                {
                    selectMode = ri.selectInput.inputSourceMode; activateMode = ri.activateInput.inputSourceMode; uiMode = ri.uiPressInput.inputSourceMode;
                    ri.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
                    ri.activateInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
                    ri.uiPressInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
                }
                else
                {
                    ri.selectInput.inputSourceMode = selectMode; ri.activateInput.inputSourceMode = activateMode; ri.uiPressInput.inputSourceMode = uiMode;
                }
            }
            showHelp = on; helpHideAt = Time.unscaledTime + 45f;
            if (!on) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            ModeChanged?.Invoke(on);
            Debug.Log(on ? "[PearlHunters] No headset: keyboard and mouse controls on (H for help)." : "[PearlHunters] Headset found: keyboard and mouse controls off.");
        }

        void OnGUI()
        {
            if (!active) return;
            if (!string.IsNullOrEmpty(hint))
            {
                hintStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 20, padding = new RectOffset(16, 16, 8, 8) };
                var size = hintStyle.CalcSize(new GUIContent(hint));
                GUI.Box(new Rect((Screen.width - size.x) * 0.5f, Screen.height - size.y - 28, size.x, size.y), hint, hintStyle);
            }
            if (!showHelp) return;
            box ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 15, wordWrap = true, padding = new RectOffset(12, 12, 10, 10) };
            GUI.Box(new Rect(Screen.width - 402, 12, 390, 236),   // top-right: the debug panel owns top-left
                "<b>Keyboard and mouse</b>\n" +
                "WASD  walk\n" +
                "Right mouse (hold)  look around\n" +
                "Left click  grab / press buttons / teleport\n" +
                "R (hold) + mouse left/right  pour\n" +
                "F  use what you hold (put on, tug, join)\n" +
                "Scroll  enlarge / shrink what you hold\n" +
                "I  store it on your wrist\n" +
                "M  menu      H  hide this", box);
        }
    }
}
