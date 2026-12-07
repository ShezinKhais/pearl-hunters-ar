using System;
using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Moves a creature along a slow, wandering loop and flaps its limbs (turtle flippers, ray wings,
    /// dugong fluke). Keeps a respectful distance from the player for comfort.
    /// </summary>
    public class CreatureSwim : MonoBehaviour
    {
        [Serializable]
        public struct Flap
        {
            public Transform part;
            public Vector3 axis;
            public float amplitude;
            public float phase;
        }

        public Vector3 center;
        public Vector3 radius = new Vector3(5f, 0.5f, 4f);
        public float speed = 0.4f;          // metres per second along the loop
        public float flapSpeed = 0.6f;      // cycles per second
        public Flap[] flaps = new Flap[0];
        public float bank = 12f;
        public float avoidRadius = 1.6f;
        public float phaseOffset;

        Quaternion[] rest;
        float t;

        void Start()
        {
            rest = new Quaternion[flaps.Length];
            for (int i = 0; i < flaps.Length; i++) if (flaps[i].part != null) rest[i] = flaps[i].part.localRotation;
            t = phaseOffset;
        }

        Vector3 Path(float s)
        {
            float a = s * Mathf.PI * 2f;
            return center + new Vector3(Mathf.Cos(a) * radius.x + Mathf.Sin(a * 3f) * 0.6f, Mathf.Sin(a * 2f) * radius.y, Mathf.Sin(a) * radius.z);
        }

        Vector3 avoid, avoidVel;
        float roll;

        void Update() => Step(Time.deltaTime, Time.time);

        /// <summary>Advances the swim by <paramref name="deltaTime"/> (public so tests can step it frame by frame).</summary>
        public void Step(float deltaTime, float time)
        {
            if (rest == null) Start();
            float dt = Mathf.Min(deltaTime, 0.1f);
            float circumference = Mathf.PI * (radius.x + radius.z);
            float step = 0.01f;
            t = (t + dt * speed / Mathf.Max(0.1f, circumference)) % 1f;
            var p = Path(t);
            // heading and banking come from the path itself (never from the creature's lagging pose, which fed back
            // into the bank every frame and made rays shudder): the tangent, and how fast the tangent swings round
            var fwd = Path((t + step) % 1f) - Path((t - step + 1f) % 1f);
            var fwdNext = Path((t + 2f * step) % 1f) - p;
            float curve = fwd.sqrMagnitude > 1e-8f && fwdNext.sqrMagnitude > 1e-8f ? Vector3.SignedAngle(fwd, fwdNext, Vector3.up) : 0f;
            roll = Mathf.Lerp(roll, Mathf.Clamp(-curve * 1.5f, -bank, bank), 1f - Mathf.Exp(-dt * 1.5f));

            // ease out of the diver's way and back again, instead of snapping to the edge of a bubble round the head
            var want = Vector3.zero;
            var rig = PlayerRig.Instance;
            if (rig != null)
            {
                var away = p - rig.HeadPosition;
                float d = away.magnitude;
                if (d < avoidRadius && d > 1e-3f) want = away / d * (avoidRadius - d);
            }
            avoid = Vector3.SmoothDamp(avoid, want, ref avoidVel, 0.6f, Mathf.Infinity, dt);

            if (fwd.sqrMagnitude > 1e-8f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fwd) * Quaternion.Euler(0, 0, roll), 1f - Mathf.Exp(-dt * 3f));
            transform.position = p + avoid;

            for (int i = 0; i < flaps.Length; i++)
            {
                var f = flaps[i];
                if (f.part == null) continue;
                float s = Mathf.Sin((time * flapSpeed + f.phase) * Mathf.PI * 2f);
                f.part.localRotation = rest[i] * Quaternion.AngleAxis(s * f.amplitude, f.axis);
            }
        }
    }
}
