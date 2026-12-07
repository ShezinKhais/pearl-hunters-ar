using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Fades in a soft amber vignette and a spoken reminder when the player walks near the edge
    /// of the scanned play area (GDD 5.1, physical safety). Only active in the room phases.
    /// </summary>
    public class BoundaryWarning : MonoBehaviour
    {
        static Vector3 center;
        static float radius = 2.5f;
        static bool hasArea;

        public Renderer vignette;
        public float warnBand = 0.5f;
        public Color color = new Color(1f, 0.55f, 0.1f, 1f);

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock mpb;
        float alpha;
        float lastSpoken = -100f;

        public static void SetArea(Vector3 c, float r)
        {
            center = c;
            radius = r;
            hasArea = true;
        }

        /// <summary>0 well inside, 1 at or beyond the edge.</summary>
        public static float EdgeFactor(float distanceFromCenter, float r, float band) =>
            Mathf.Clamp01((distanceFromCenter - (r - band)) / Mathf.Max(0.01f, band));

        void Awake() => mpb = new MaterialPropertyBlock();

        void Update()
        {
            var gm = GameManager.Instance;
            var rig = PlayerRig.Instance;
            bool active = hasArea && gm != null && rig != null && gm.State >= GameState.Riddle && gm.State <= GameState.PortalOpen;
            float target = 0f;
            if (active)
            {
                var d = rig.HeadPosition - center; d.y = 0;
                target = EdgeFactor(d.magnitude, radius, warnBand);
                if (target >= 0.95f && Time.time - lastSpoken > 15f)
                {
                    lastSpoken = Time.time;
                    Narrator.Say("boundary");
                }
            }
            alpha = Mathf.MoveTowards(alpha, target * 0.55f, Time.deltaTime * 2f);
            if (vignette == null) return;
            vignette.enabled = alpha > 0.01f;
            vignette.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
            var c = color; c.a = alpha;
            mpb.SetColor(BaseColorId, c);
            vignette.SetPropertyBlock(mpb);
        }
    }
}
