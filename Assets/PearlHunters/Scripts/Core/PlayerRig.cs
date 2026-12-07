using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PearlHunters
{
    public enum Hand { Left, Right, Both }

    /// <summary>
    /// One place to find the player's head, hands and rig. Lives on the XR Origin and survives
    /// the move into the underwater scene (the underwater scene has no rig of its own).
    /// </summary>
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig Instance { get; private set; }

        public XROrigin origin;
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;
        public HapticImpulsePlayer leftHaptics;
        public HapticImpulsePlayer rightHaptics;
        public NearFarInteractor leftInteractor;
        public NearFarInteractor rightInteractor;
        public GameObject[] teleportInteractors;

        /// <summary>The player was carried by a moving platform (the sambuk): the rig moved by this rigid transform.
        /// World-space UI uses it to travel with the player instead of being left behind.</summary>
        public static event System.Action<Matrix4x4> Carried;
        public static void NotifyCarried(Matrix4x4 delta) => Carried?.Invoke(delta);

        void Awake()
        {
            Instance = this;
            AutoWire();
            ReachOutsideLayer();
            if (GetComponent<DesktopControls>() == null) gameObject.AddComponent<DesktopControls>();   // keyboard and mouse when no headset
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// The walk to the jetty, the sambuk and its deck gear live on the "Outside" layer (so the room's lights never
        /// light them). The hands' near-grab sphere and pointer ray must see that layer too, or nothing out there
        /// (the dive gear on the mat, the hajar) can be touched or pointed at.
        /// </summary>
        void ReachOutsideLayer()
        {
            int outside = LayerMask.NameToLayer("Outside");
            if (outside < 0) return;
            foreach (var c in GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.SphereInteractionCaster>(true))
                c.physicsLayerMask |= 1 << outside;
            foreach (var c in GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.CurveInteractionCaster>(true))
                c.raycastMask |= 1 << outside;
        }

        /// <summary>Finds controllers by naming convention used by the XRI starter rig.</summary>
        public void AutoWire()
        {
            if (origin == null) origin = GetComponent<XROrigin>();
            if (head == null && origin != null && origin.Camera != null) head = origin.Camera.transform;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (leftHand == null && t.name == "Left Controller") leftHand = t;
                if (rightHand == null && t.name == "Right Controller") rightHand = t;
            }
            if (leftHand != null)
            {
                if (leftHaptics == null) leftHaptics = leftHand.GetComponentInChildren<HapticImpulsePlayer>(true);
                if (leftInteractor == null) leftInteractor = leftHand.GetComponentInChildren<NearFarInteractor>(true);
            }
            if (rightHand != null)
            {
                if (rightHaptics == null) rightHaptics = rightHand.GetComponentInChildren<HapticImpulsePlayer>(true);
                if (rightInteractor == null) rightInteractor = rightHand.GetComponentInChildren<NearFarInteractor>(true);
            }
            if (teleportInteractors == null || teleportInteractors.Length == 0)
            {
                var list = new System.Collections.Generic.List<GameObject>();
                foreach (var t in GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Teleport Interactor")) list.Add(t.gameObject);
                teleportInteractors = list.ToArray();
            }
        }

        public Vector3 HeadPosition => head != null ? head.position : transform.position + Vector3.up * 1.6f;

        public Vector3 HeadForwardFlat
        {
            get
            {
                var f = head != null ? head.forward : transform.forward;
                f.y = 0;
                return f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized;
            }
        }

        /// <summary>World-space floor height under the rig.</summary>
        public float FloorY => origin != null ? origin.transform.position.y : 0f;

        /// <summary>Moves the rig so the player's feet land on <paramref name="target"/>, facing its forward.</summary>
        public void PlaceAt(Transform target)
        {
            if (origin == null || target == null) return;
            var fwd = target.forward; fwd.y = 0;
            if (fwd.sqrMagnitude > 1e-4f) origin.MatchOriginUpCameraForward(Vector3.up, fwd.normalized);
            var cam = HeadPosition;
            var feet = new Vector3(cam.x, origin.transform.position.y, cam.z);
            origin.transform.position += target.position - feet;
        }

        /// <summary>Same as PlaceAt, for a floor point and a facing (no marker transform needed).</summary>
        public void PlaceAt(Vector3 floorPos, Vector3 forward)
        {
            if (origin == null) return;
            forward.y = 0;
            if (forward.sqrMagnitude > 1e-4f) origin.MatchOriginUpCameraForward(Vector3.up, forward.normalized);
            var cam = HeadPosition;
            var feet = new Vector3(cam.x, origin.transform.position.y, cam.z);
            origin.transform.position += floorPos - feet;
        }

        public HapticImpulsePlayer HapticsFor(Hand h) => h == Hand.Left ? leftHaptics : rightHaptics;

        public Hand NearestHand(Vector3 p)
        {
            if (leftHand == null) return Hand.Right;
            if (rightHand == null) return Hand.Left;
            return (leftHand.position - p).sqrMagnitude < (rightHand.position - p).sqrMagnitude ? Hand.Left : Hand.Right;
        }

        /// <summary>Distance from the closest of head/hands to a point (drives the hot/cold hint).</summary>
        public float ClosestDistance(Vector3 p)
        {
            float d = (HeadPosition - p).magnitude;
            if (leftHand != null) d = Mathf.Min(d, (leftHand.position - p).magnitude);
            if (rightHand != null) d = Mathf.Min(d, (rightHand.position - p).magnitude);
            return d;
        }

        /// <summary>
        /// Joystick locomotion: left stick moves (head-relative), right stick snap-turns. Teleport (right stick
        /// forward) is only for the underwater scene. <paramref name="move"/> off freezes both sticks, e.g.
        /// while paused or while a held clue is being scaled with the thumbstick.
        /// </summary>
        /// <summary>Whether teleporting is allowed right now (keyboard-and-mouse click-to-teleport checks it).</summary>
        public bool TeleportEnabled { get; private set; }

        public void SetLocomotion(bool teleport, bool move)
        {
            TeleportEnabled = teleport;
            foreach (var mb in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                var n = mb.GetType().Name;
                if (n == "ControllerInputActionManager" || n == "TeleportationProvider")
                    mb.enabled = teleport;
                else if (n == "SnapTurnProvider" || n == "DynamicMoveProvider" || n == "ContinuousTurnProvider")
                    mb.enabled = false;   // replaced by SmoothLocomotion (eased movement, ground follow, blink turn)
            }
            if (SmoothLocomotion.Instance != null) SmoothLocomotion.Instance.MoveEnabled = move;
            if (!teleport && teleportInteractors != null)
                foreach (var t in teleportInteractors) if (t != null) t.SetActive(false);
            if (!teleport)
            {
                if (leftInteractor != null) leftInteractor.gameObject.SetActive(true);
                if (rightInteractor != null) rightInteractor.gameObject.SetActive(true);
            }
        }
    }
}
