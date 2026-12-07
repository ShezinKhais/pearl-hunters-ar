using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>Drifts the sea's ripple normal map so the water seen through the window moves and glints.</summary>
    public class SeaRipples : MonoBehaviour
    {
        static readonly int StId = Shader.PropertyToID("_BaseMap_ST");
        public float tiling = 90f;
        public Vector2 drift = new Vector2(0.004f, 0.011f);   // UV per second: a slow onshore swell
        Renderer rend;
        MaterialPropertyBlock mpb;

        void Awake()
        {
            rend = GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
        }

        void Update()
        {
            if (rend == null) return;
            rend.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
            var o = drift * Time.time;
            mpb.SetVector(StId, new Vector4(tiling, tiling, o.x % 1f, o.y % 1f));
            rend.SetPropertyBlock(mpb);
        }
    }
}
