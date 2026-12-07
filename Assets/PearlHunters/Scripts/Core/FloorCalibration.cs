using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PearlHunters
{
    /// <summary>
    /// Puts the virtual floor where the real floor is. Headsets sometimes report the floor a little high or low
    /// (Link without a boundary, a re-centred guardian), so the player's eyes sit in the floor or float above it.
    /// Calibrate: touch the real floor with either controller and pull its trigger. The difference is stored in
    /// the settings (floorOffset) and applied as an extra lift of the rig's camera offset. Nudge buttons allow
    /// fine-tuning in 2 cm steps.
    /// </summary>
    public class FloorCalibration : MonoBehaviour
    {
        public static FloorCalibration Instance { get; private set; }
        public static event Action<float> Calibrated;      // new offset in metres

        /// <summary>The controller's tracked origin sits this far above the floor when its ring touches it.</summary>
        public const float ControllerTouchHeight = 0.03f;
        public const float MaxOffset = 0.6f;

        public bool Waiting { get; private set; }

        XROrigin origin;
        InputAction leftTrigger, rightTrigger;
        float applied = float.NaN;

        void Awake()
        {
            Instance = this;
            origin = GetComponent<XROrigin>();
            leftTrigger = new InputAction("PH Cal L", InputActionType.Button, "<XRController>{LeftHand}/{TriggerButton}");
            rightTrigger = new InputAction("PH Cal R", InputActionType.Button, "<XRController>{RightHand}/{TriggerButton}");
        }

        void OnEnable() { leftTrigger.Enable(); rightTrigger.Enable(); }
        void OnDisable() { leftTrigger.Disable(); rightTrigger.Disable(); }
        void OnDestroy() { if (Instance == this) Instance = null; leftTrigger?.Dispose(); rightTrigger?.Dispose(); }

        static float Offset => GameManager.Instance != null ? GameManager.Instance.Settings.floorOffset : 0f;

        /// <summary>New offset after touching the floor: lift the view by however far the controller read below the floor.</summary>
        public static float Solve(float currentOffset, float virtualFloorY, float controllerY) =>
            Mathf.Clamp(currentOffset + (virtualFloorY + ControllerTouchHeight - controllerY), -MaxOffset, MaxOffset);

        public void Begin() => Waiting = true;
        public void Cancel() => Waiting = false;

        public void Nudge(float metres) => Store(Mathf.Clamp(Offset + metres, -MaxOffset, MaxOffset));

        void Store(float value)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Settings.floorOffset = value;
            gm.NotifySettingsChanged();
            Calibrated?.Invoke(value);
        }

        void Update()
        {
            if (Waiting)
            {
                var rig = PlayerRig.Instance;
                Transform hand = null;
                if (leftTrigger.WasPressedThisFrame()) hand = rig != null ? rig.leftHand : null;
                if (rightTrigger.WasPressedThisFrame()) hand = rig != null ? rig.rightHand : null;
                if (hand != null && origin != null)
                {
                    Waiting = false;
                    Store(Solve(Offset, origin.transform.position.y, hand.position.y));
                    AudioService.Play2D(Sfx.ScanComplete, 0.7f);
                    HapticsService.Play(HapticPattern.Tick);
                }
            }
            Apply();
        }

        /// <summary>Lifts (or lowers) the camera offset by the stored amount on top of what XR Origin set.</summary>
        void Apply()
        {
            if (origin == null || origin.CameraFloorOffsetObject == null) return;
            float baseY = origin.CurrentTrackingOriginMode == UnityEngine.XR.TrackingOriginModeFlags.Floor ? 0f : origin.CameraYOffset;
            float want = baseY + Offset;
            var t = origin.CameraFloorOffsetObject.transform;
            if (!float.IsNaN(applied) && Mathf.Abs(t.localPosition.y - want) < 0.0005f) return;
            t.localPosition = new Vector3(t.localPosition.x, want, t.localPosition.z);
            applied = want;
        }
    }
}
