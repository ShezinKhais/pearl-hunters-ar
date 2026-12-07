using System.Collections;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Head-locked fade quad with a soft vignette edge, used for the portal transition.
    /// The camera never moves during the fade, so head tracking stays 1:1 (comfort, GDD 5.1).
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        public Renderer quad;
        public Color color = new Color(0.02f, 0.12f, 0.2f, 1f);

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock mpb;
        float alpha;

        public float Alpha => alpha;

        void Awake()
        {
            Instance = this;
            mpb = new MaterialPropertyBlock();
            Apply(0f);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public IEnumerator FadeTo(float target, float seconds)
        {
            float start = alpha;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                Apply(Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, t)));
                yield return null;
            }
            Apply(target);
        }

        void Apply(float a)
        {
            alpha = a;
            if (quad == null) return;
            quad.enabled = a > 0.001f;
            quad.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
            var c = color; c.a = a;
            mpb.SetColor(BaseColorId, c);
            quad.SetPropertyBlock(mpb);
        }
    }
}
