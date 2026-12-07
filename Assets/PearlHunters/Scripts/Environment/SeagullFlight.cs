using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>
    /// A gull wheeling over the shore: a slow, slightly wandering circle, banked into the turn. The two wings
    /// pivot at the shoulders and beat at about 2.6 Hz for a few seconds, then ease into a glide with the
    /// wings held in a shallow V, the way gulls ride the sea breeze.
    /// </summary>
    public class SeagullFlight : MonoBehaviour
    {
        public Vector3 center;
        public float radius = 8f;
        public float speed = 0.18f;        // radians per second (sign = direction)
        public float phase;
        public float bob = 0.6f;
        public Transform leftWing, rightWing;

        public const float FlapHz = 2.6f, FlapAmplitude = 34f, GlideDihedral = 7f;

        /// <summary>0 = gliding, 1 = flapping. A smooth cycle: about 3 s of beats, then a 4 s glide.</summary>
        public static float FlapWeight(float t)
        {
            float c = Mathf.Repeat(t, 7f);
            float up = Mathf.Clamp01(c / 0.6f), down = Mathf.Clamp01((3.4f - c) / 0.6f);
            float w = Mathf.Min(up, down);
            return w * w * (3f - 2f * w);
        }

        /// <summary>Wing elevation in degrees (positive = up) for a time and flap weight.</summary>
        public static float WingAngle(float t, float weight) =>
            Mathf.Lerp(GlideDihedral, 4f + FlapAmplitude * Mathf.Sin(t * FlapHz * Mathf.PI * 2f), weight);

        void Update()
        {
            float t = Time.time + phase * 3f;
            float a = phase + Time.time * speed;
            float r = radius * (1f + 0.12f * Mathf.Sin(a * 2.3f + phase));
            var p = center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a * 1.7f + phase) * bob, Mathf.Sin(a) * r);
            var dir = Mathf.Sign(speed);
            var tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * dir;
            float climb = Mathf.Cos(a * 1.7f + phase) * bob * 1.7f * speed;    // vertical speed, for a little pitch
            float w = FlapWeight(t);
            var heading = Quaternion.LookRotation(tangent);
            float bank = -dir * Mathf.Lerp(20f, 12f, w);                      // lean into the circle, less while flapping
            float pitch = Mathf.Clamp(-climb * 40f, -8f, 8f);
            transform.SetPositionAndRotation(p, heading * Quaternion.Euler(pitch, 0f, bank));

            float wing = WingAngle(t, w);
            if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, 0f, wing);
            if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 0f, -wing);
        }
    }
}
