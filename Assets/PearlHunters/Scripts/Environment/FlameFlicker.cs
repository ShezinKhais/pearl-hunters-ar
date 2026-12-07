using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>A candle flame that dances: the flame stretches and sways on layered noise, and a small light breathes with it.</summary>
    public class FlameFlicker : MonoBehaviour
    {
        public Transform flame;
        public Light light;
        public float lightBase = 0.35f;
        float seed;
        Vector3 flameScale = Vector3.one;

        void Awake()
        {
            seed = Random.value * 100f;
            if (flame != null) flameScale = flame.localScale;
            if (light != null) lightBase = light.intensity;
        }

        /// <summary>0..1 flicker built from two noise octaves plus a rare gutter.</summary>
        public static float Flicker(float t, float seed)
        {
            float n = Mathf.PerlinNoise(seed, t * 3.1f) * 0.65f + Mathf.PerlinNoise(seed + 7.3f, t * 9.7f) * 0.35f;
            float gutter = Mathf.PerlinNoise(seed + 21f, t * 0.6f) > 0.82f ? 0.6f : 1f;
            return Mathf.Clamp01(n * gutter);
        }

        void Update()
        {
            float f = Flicker(Time.time, seed);
            if (light != null) light.intensity = lightBase * Mathf.Lerp(0.6f, 1.25f, f);
            if (flame != null)
            {
                float sway = (Mathf.PerlinNoise(seed + 3f, Time.time * 2.2f) - 0.5f) * 14f;
                flame.localScale = new Vector3(flameScale.x * Mathf.Lerp(0.85f, 1.05f, f), flameScale.y * Mathf.Lerp(0.75f, 1.2f, f), flameScale.z * Mathf.Lerp(0.85f, 1.05f, f));
                flame.localRotation = Quaternion.Euler(sway, 0f, sway * 0.6f);
            }
        }
    }
}
