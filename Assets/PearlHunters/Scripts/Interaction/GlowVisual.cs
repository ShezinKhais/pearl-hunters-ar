using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Drives emissive glow and an additive halo billboard. Used by clues, the chest, the pearl and anchors.
    /// Uses property blocks, so shared materials stay batched.
    /// </summary>
    public class GlowVisual : MonoBehaviour
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public Color glowColor = new Color(1f, 0.75f, 0.3f);
        public Renderer[] emissiveRenderers;
        public Renderer halo;
        [Range(0, 1)] public float intensity = 0.3f;
        public float minEmission = 0.4f;
        public float maxEmission = 4f;
        public float haloMinScale = 0.15f;
        public float haloMaxScale = 0.6f;
        public float pulseSpeed = 2f;
        public float pulseAmount = 0.15f;
        public bool faceCamera = true;
        [Tooltip("False = completely dark: no emission and no halo (hidden findables before pickup).")]
        public bool lit = true;

        float hoverBoost;
        MaterialPropertyBlock mpb;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (emissiveRenderers == null || emissiveRenderers.Length == 0)
                emissiveRenderers = GetComponentsInChildren<MeshRenderer>();
        }

        public void SetIntensity(float v) => intensity = Mathf.Clamp01(v);
        public void SetHover(bool on) => hoverBoost = on ? 0.35f : 0f;

        void LateUpdate()
        {
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed * Mathf.PI) * pulseAmount;
            float i = Mathf.Clamp01(intensity + hoverBoost);
            float e = Mathf.Lerp(minEmission, maxEmission, i) * pulse;
            var col = lit ? glowColor * e : Color.black;
            if (halo != null && halo.enabled != lit) halo.enabled = lit;
            if (!lit)
            {
                foreach (var r in emissiveRenderers)
                {
                    if (r == null || r == halo) continue;
                    r.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
                    mpb.SetColor(EmissionId, Color.black);
                    r.SetPropertyBlock(mpb);
                }
                return;
            }

            foreach (var r in emissiveRenderers)
            {
                if (r == null || r == halo) continue;
                r.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
                mpb.SetColor(EmissionId, col);
                r.SetPropertyBlock(mpb);
            }

            if (halo != null)
            {
                float s = Mathf.Lerp(haloMinScale, haloMaxScale, i) * pulse;
                halo.transform.localScale = Vector3.one * s / Mathf.Max(0.0001f, transform.lossyScale.x);
                halo.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
                var hc = glowColor;
                hc.a = Mathf.Lerp(0.25f, 0.9f, i);
                mpb.SetColor(BaseColorId, hc);
                halo.SetPropertyBlock(mpb);
                if (faceCamera && Camera.main != null)
                    halo.transform.rotation = Quaternion.LookRotation(halo.transform.position - Camera.main.transform.position);
            }
        }
    }
}
