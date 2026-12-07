using UnityEngine;
using UnityEngine.Rendering;

namespace PearlHunters.Environment
{
    /// <summary>
    /// A school of fish swimming slow loops around a centre (spec 4.2), drawn with GPU instancing in one draw call.
    /// Each fish keeps its own place in the school but drifts within it, surges and eases, and banks into turns,
    /// so the school breathes like a living one instead of moving as a rigid block. Fish give the diver room
    /// (they part around the head and close again behind) and never turn sharply near the player (comfort).
    /// </summary>
    public class FishSchool : MonoBehaviour
    {
        public Mesh fishMesh;
        public Material material;
        public int count = 14;
        public float fishLength = 0.25f;
        public Vector3 loopRadius = new Vector3(4f, 0.6f, 3f);
        public float speed = 0.35f;
        public float spread = 0.9f;
        public float tailWag = 6f;
        public float playerAvoidRadius = 1.2f;
        public int seed = 1;
        [Tooltip("How far each fish drifts around its place in the school (fraction of spread).")]
        public float wander = 0.35f;
        [Tooltip("How quickly a fish's heading follows its path (higher = snappier).")]
        public float turnRate = 3f;

        Matrix4x4[] matrices;
        Vector3[] offsets, pos, vel;
        Quaternion[] heading;
        float[] phases, speeds, sizes, roll, wobSeed, wagPhase;
        RenderParams rp;
        bool primed;

        void Start()
        {
            var rng = new System.Random(seed);
            matrices = new Matrix4x4[count];
            offsets = new Vector3[count]; pos = new Vector3[count]; vel = new Vector3[count];
            heading = new Quaternion[count];
            phases = new float[count]; speeds = new float[count]; sizes = new float[count]; roll = new float[count]; wobSeed = new float[count]; wagPhase = new float[count];
            for (int i = 0; i < count; i++)
            {
                offsets[i] = new Vector3((float)rng.NextDouble() - 0.5f, ((float)rng.NextDouble() - 0.5f) * 0.6f, (float)rng.NextDouble() - 0.5f) * spread;
                phases[i] = (float)rng.NextDouble() * 0.6f;
                speeds[i] = speed * (0.9f + (float)rng.NextDouble() * 0.2f);
                sizes[i] = fishLength * (0.8f + (float)rng.NextDouble() * 0.4f);
                wobSeed[i] = (float)rng.NextDouble() * 100f;
            }
            if (material != null) material.enableInstancing = true;
            rp = new RenderParams(material) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, lightProbeUsage = LightProbeUsage.BlendProbes };
        }

        Vector3 PathPoint(float t)
        {
            float a = t * Mathf.PI * 2f;
            return transform.position + new Vector3(Mathf.Cos(a) * loopRadius.x, Mathf.Sin(a * 2f) * loopRadius.y, Mathf.Sin(a) * loopRadius.z);
        }

        /// <summary>Where fish i wants to be at time <paramref name="time"/>: its place in the school, drifting.</summary>
        Vector3 Target(int i, float time, float circumference)
        {
            // each fish surges and eases a little, so the school stretches and bunches along its path
            float surge = Mathf.Sin(time * 0.37f + wobSeed[i]) * 0.04f;
            float t = (time * speeds[i] / circumference + phases[i] + surge) % 1f;
            if (t < 0f) t += 1f;
            float w = wander * spread, s = wobSeed[i];
            var drift = new Vector3(Mathf.Sin(time * 0.31f + s) * w, Mathf.Sin(time * 0.23f + s * 1.7f) * w * 0.4f, Mathf.Cos(time * 0.27f + s * 2.3f) * w);
            return PathPoint(t) + Quaternion.Euler(0, t * 360f, 0) * (offsets[i] + drift);
        }

        void Update()
        {
            if (fishMesh == null || material == null) return;
            var rig = PlayerRig.Instance;
            Vector3 head = rig != null ? rig.HeadPosition : new Vector3(9999, 0, 0);
            float circumference = Mathf.PI * (loopRadius.x + loopRadius.z);
            float dt = Mathf.Min(Time.deltaTime, 0.1f), time = Time.time;

            for (int i = 0; i < count; i++)
            {
                var target = Target(i, time, circumference);
                // part around the diver's head, close again once past
                var away = target - head;
                float d = away.magnitude;
                if (d < playerAvoidRadius && d > 1e-3f) target += away / d * (playerAvoidRadius - d) * 0.9f;

                if (!primed)
                {
                    pos[i] = target;
                    var ahead = Target(i, time + 0.2f, circumference) - target;
                    heading[i] = Quaternion.LookRotation(ahead.sqrMagnitude > 1e-6f ? ahead : Vector3.forward);
                    matrices[i] = Matrix4x4.TRS(pos[i], heading[i], Vector3.one * sizes[i]);
                    continue;
                }
                // glide toward the target with critically damped smoothing: no overshoot, no frame-time noise
                pos[i] = Vector3.SmoothDamp(pos[i], target, ref vel[i], 0.45f, Mathf.Infinity, dt);
                var dir = vel[i].sqrMagnitude > 1e-5f ? vel[i].normalized : heading[i] * Vector3.forward;
                var prevFwd = heading[i] * Vector3.forward;
                heading[i] = Quaternion.Slerp(heading[i], Quaternion.LookRotation(dir), 1f - Mathf.Exp(-dt * turnRate));
                // bank gently into turns, from how fast the (already smoothed) heading is turning
                float yawRate = Vector3.SignedAngle(prevFwd, heading[i] * Vector3.forward, Vector3.up) / Mathf.Max(dt, 1e-3f);
                roll[i] = Mathf.Lerp(roll[i], Mathf.Clamp(-yawRate * 0.2f, -20f, 20f), 1f - Mathf.Exp(-dt * 2f));
                // body wiggle: its phase is accumulated, so speeding up or slowing down never makes it jump
                float effort = Mathf.Clamp01(vel[i].magnitude / Mathf.Max(speed, 0.05f));
                wagPhase[i] += dt * tailWag * (0.9f + 0.3f * effort);
                float wag = Mathf.Sin(wagPhase[i] + wobSeed[i]) * 2.5f;
                matrices[i] = Matrix4x4.TRS(pos[i], heading[i] * Quaternion.Euler(0, wag, roll[i]), Vector3.one * sizes[i]);
            }
            primed = true;
            Graphics.RenderMeshInstanced(rp, fishMesh, 0, matrices);
        }
    }
}
