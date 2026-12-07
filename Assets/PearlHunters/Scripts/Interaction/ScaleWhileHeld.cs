using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PearlHunters
{
    /// <summary>
    /// While a clue is held, pushing the holding hand's thumbstick up/down scales it between
    /// 0.5x and 3x (spec 2.1). Teleport on that hand is suppressed while scaling.
    /// Keyboard fallback for the simulator: Page Up / Page Down.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class ScaleWhileHeld : MonoBehaviour
    {
        public const float MinScale = 0.5f;
        public const float MaxScale = 3f;

        public float speed = 1.4f;
        public float deadZone = 0.25f;

        public float Factor { get; private set; } = 1f;

        static InputAction leftStick, rightStick;
        XRGrabInteractable grab;
        ClueItem clue;
        Vector3 baseScale;
        Hand holdingHand;
        bool held;

        public static float Clamp(float f) => Mathf.Clamp(f, MinScale, MaxScale);

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            clue = GetComponent<ClueItem>();
            baseScale = clue != null ? clue.BaseScale : transform.localScale;
            grab.selectEntered.AddListener(OnSelect);
            grab.selectExited.AddListener(OnDeselect);
            EnsureActions();
        }

        static void EnsureActions()
        {
            if (leftStick != null) return;
            leftStick = new InputAction("PH Left Stick", InputActionType.Value, "<XRController>{LeftHand}/{Primary2DAxis}");
            leftStick.AddBinding("<XRController>{LeftHand}/thumbstick");
            rightStick = new InputAction("PH Right Stick", InputActionType.Value, "<XRController>{RightHand}/{Primary2DAxis}");
            rightStick.AddBinding("<XRController>{RightHand}/thumbstick");
            rightStick.AddBinding("<Mouse>/scroll").WithProcessor("scaleVector2(x=0,y=0.03)");   // keyboard-and-mouse play
            leftStick.Enable();
            rightStick.Enable();
        }

        void OnSelect(SelectEnterEventArgs args)
        {
            if (args.interactorObject is XRSocketInteractor) { held = false; return; }
            held = true;
            baseScale = clue != null ? clue.BaseScale : baseScale;
            var rig = PlayerRig.Instance;
            holdingHand = Hand.Right;
            if (rig != null && rig.leftHand != null && args.interactorObject.transform.IsChildOf(rig.leftHand)) holdingHand = Hand.Left;
            transform.localScale = baseScale * Factor;
        }

        void OnDeselect(SelectExitEventArgs args)
        {
            if (args.interactorObject is XRSocketInteractor) return;
            held = false;
            LocomotionGate.Release(this);
        }

        void OnDisable() => LocomotionGate.Release(this);

        void Update()
        {
            if (!held) return;
            float y = ReadStickY();
            if (Keyboard.current != null)
            {
                if (Keyboard.current.pageUpKey.isPressed) y = 1f;
                if (Keyboard.current.pageDownKey.isPressed) y = -1f;
            }

            if (Mathf.Abs(y) > deadZone)
            {
                LocomotionGate.Suppress(this);
                Factor = Clamp(Factor * Mathf.Exp(y * speed * Time.deltaTime));
                transform.localScale = baseScale * Factor;
            }
            else
            {
                LocomotionGate.Release(this);
            }
        }

        float ReadStickY()
        {
            var a = holdingHand == Hand.Left ? leftStick : rightStick;
            if (a == null) return 0f;
            var v = a.ReadValue<Vector2>();
            return Mathf.Clamp(Mathf.Abs(v.y) > Mathf.Abs(v.x) ? v.y : 0f, -1f, 1f);   // a scroll notch reads as a full push
        }

        public void ResetScale()
        {
            Factor = 1f;
            transform.localScale = baseScale;
        }
    }
}
