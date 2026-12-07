using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PearlHunters
{
    /// <summary>
    /// Comfortable joystick locomotion for the whole game (replaces XRI's move and snap-turn providers):
    ///  - left stick walks where you look, easing in and out instead of jerking to full speed;
    ///  - the rig follows the ground under your head, so stairs, the beach, the jetty and the boat deck just work;
    ///  - walls and furniture block you (CharacterController, sliding along them);
    ///  - right stick snap-turns 45 degrees round your head with a short blink;
    ///  - a soft vignette closes in while moving, the most effective comfort aid for joystick motion.
    /// LocomotionGate turns it off while paused or while a held clue is being scaled with the stick.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class SmoothLocomotion : MonoBehaviour
    {
        public static SmoothLocomotion Instance { get; private set; }

        public float maxSpeed = 1.6f;
        public float acceleration = 5f;
        public float deceleration = 9f;
        public float deadzone = 0.18f;
        public float snapAngle = 45f;
        public float maxStepUp = 0.45f;            // tallest ledge the ground-follow will climb (stair, deck edge)
        public float groundFollowSpeed = 2.2f;     // m/s the feet settle onto a new ground height
        public Renderer vignette;
        public float vignetteMax = 0.55f;

        public bool MoveEnabled { get; set; } = true;
        /// <summary>Set while something else drives the rig (sailing, rope descent): stick input and ground-follow pause.</summary>
        public bool Frozen { get; set; }

        XROrigin origin;
        CharacterController body;
        InputAction leftStick, rightStick;
        Vector3 velocity;
        bool turnArmed = true;
        float vignetteAlpha;
        MaterialPropertyBlock mpb;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            Instance = this;
            origin = GetComponent<XROrigin>();
            body = GetComponent<CharacterController>();
            if (body != null) { body.stepOffset = 0.25f; body.slopeLimit = 50f; body.skinWidth = 0.02f; body.radius = 0.18f; }
            leftStick = new InputAction("PH Move", InputActionType.Value, "<XRController>{LeftHand}/{Primary2DAxis}");
            leftStick.AddBinding("<XRController>{LeftHand}/thumbstick");
            // keyboard-and-mouse play (DesktopControls): WASD and the arrow keys walk
            leftStick.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            leftStick.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            rightStick = new InputAction("PH Turn", InputActionType.Value, "<XRController>{RightHand}/{Primary2DAxis}");
            rightStick.AddBinding("<XRController>{RightHand}/thumbstick");
        }

        void OnEnable() { leftStick.Enable(); rightStick.Enable(); }
        void OnDisable() { leftStick.Disable(); rightStick.Disable(); SetVignette(0f); }
        void OnDestroy() { if (Instance == this) Instance = null; leftStick?.Dispose(); rightStick?.Dispose(); }

        /// <summary>Stick deflection after the deadzone, rescaled so motion starts gently at the edge of the deadzone.</summary>
        public static Vector2 ApplyDeadzone(Vector2 stick, float deadzone)
        {
            float m = stick.magnitude;
            if (m <= deadzone) return Vector2.zero;
            return stick / m * Mathf.Clamp01((m - deadzone) / (1f - deadzone));
        }

        /// <summary>Velocity eased toward the target: accelerate gently, stop a little faster.</summary>
        public static Vector3 Ease(Vector3 current, Vector3 target, float accel, float decel, float dt)
        {
            float rate = target.sqrMagnitude >= current.sqrMagnitude ? accel : decel;
            return Vector3.MoveTowards(current, target, rate * dt);
        }

        void Update()
        {
            if (origin == null || origin.Camera == null) return;
            var cam = origin.Camera.transform;
            if (Frozen) { velocity = Vector3.zero; SetVignette(Mathf.MoveTowards(vignetteAlpha, 0f, Time.deltaTime * 2f)); return; }

            // ---- move
            Vector3 target = Vector3.zero;
            if (MoveEnabled)
            {
                var s = ApplyDeadzone(leftStick.ReadValue<Vector2>(), deadzone);
                var fwd = cam.forward; fwd.y = 0; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : transform.forward;
                var right = Vector3.Cross(Vector3.up, fwd);
                target = (fwd * s.y + right * s.x) * maxSpeed;
            }
            velocity = Ease(velocity, target, acceleration, deceleration, Time.deltaTime);
            if (velocity.sqrMagnitude > 1e-6f) MoveHorizontal(velocity * Time.deltaTime, cam);

            // ---- ground follow (stairs, slopes, jetty, deck)
            FollowGround(cam);

            // ---- snap turn
            if (MoveEnabled)
            {
                float x = rightStick.ReadValue<Vector2>().x;
                if (turnArmed && Mathf.Abs(x) > 0.7f) { turnArmed = false; StartCoroutine(SnapTurn(Mathf.Sign(x) * snapAngle)); }
                else if (!turnArmed && Mathf.Abs(x) < 0.3f) turnArmed = true;
            }

            // ---- comfort vignette follows speed
            float k = Mathf.Clamp01(velocity.magnitude / maxSpeed);
            SetVignette(Mathf.MoveTowards(vignetteAlpha, k * vignetteMax, Time.deltaTime * 3f));
        }

        void MoveHorizontal(Vector3 delta, Transform cam)
        {
            if (body == null || !body.enabled) { transform.position += delta; return; }
            // keep the capsule under the head, from the feet to just below the eyes
            var local = transform.InverseTransformPoint(cam.position);
            float h = Mathf.Clamp(local.y - 0.1f, 0.6f, 2.1f);
            body.height = h;
            body.center = new Vector3(local.x, h * 0.5f + body.skinWidth, local.z);
            body.Move(delta);
        }

        void FollowGround(Transform cam)
        {
            var head = cam.position;
            float feet = transform.position.y;
            if (!GroundBelow(head, feet + maxStepUp, out float groundY)) return;
            float dy = groundY - feet;
            if (Mathf.Abs(dy) < 0.003f) return;
            float step = Mathf.Sign(dy) * Mathf.Min(Mathf.Abs(dy), groundFollowSpeed * Time.deltaTime);
            transform.position += new Vector3(0f, step, 0f);
        }

        /// <summary>Highest walkable surface under the head that is no higher than <paramref name="maxY"/>
        /// (a shelf or table top above knee height is not somewhere to stand). Ignores the player, loose
        /// props, clues and triggers.</summary>
        public bool GroundBelow(Vector3 head, float maxY, out float y)
        {
            y = 0f;
            float best = float.NegativeInfinity;
            var hits = Physics.RaycastAll(head, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.normal.y < 0.6f) continue;
                if (h.rigidbody != null && !h.rigidbody.isKinematic) continue;   // loose props are not floors
                if (h.collider.GetComponentInParent<ClueItem>() != null) continue;
                if (h.distance < 0.35f) continue;                                // something at head height is not the floor
                if (h.point.y > maxY) continue;
                if (h.point.y > best) best = h.point.y;
            }
            if (float.IsNegativeInfinity(best)) return false;
            y = best;
            return true;
        }

        IEnumerator SnapTurn(float angle)
        {
            var fader = ScreenFader.Instance;
            if (fader != null) yield return fader.FadeTo(Mathf.Max(fader.Alpha, 0.85f), 0.06f);
            origin.RotateAroundCameraPosition(Vector3.up, angle);
            HapticsService.Play(HapticPattern.Tick);
            if (fader != null) yield return fader.FadeTo(0f, 0.1f);
        }

        void SetVignette(float a)
        {
            vignetteAlpha = a;
            if (vignette == null) return;
            vignette.enabled = a > 0.01f;
            mpb ??= new MaterialPropertyBlock();
            vignette.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, new Color(0f, 0f, 0f, a));
            vignette.SetPropertyBlock(mpb);
        }
    }
}
