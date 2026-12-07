using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>The sunlit sea surface seen from below: two layers of caustic light drifting across each other.</summary>
    public class WaterSurface : MonoBehaviour
    {
        static readonly int StId = Shader.PropertyToID("_BaseMap_ST");
        public Renderer layerA;
        public Renderer layerB;
        public float tiling = 6f;
        public Vector2 driftA = new Vector2(0.012f, 0.007f);
        public Vector2 driftB = new Vector2(-0.008f, 0.011f);
        MaterialPropertyBlock mpb;

        void Awake() => mpb = new MaterialPropertyBlock();

        void Update()
        {
            Set(layerA, tiling, driftA * Time.time);
            Set(layerB, tiling * 1.37f, driftB * Time.time + new Vector2(0.3f, 0.7f));
            var rig = PlayerRig.Instance;
            if (rig != null) transform.position = new Vector3(rig.HeadPosition.x, transform.position.y, rig.HeadPosition.z);
        }

        void Set(Renderer r, float tile, Vector2 offset)
        {
            if (r == null) return;
            r.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
            mpb.SetVector(StId, new Vector4(tile, tile, offset.x, offset.y));
            r.SetPropertyBlock(mpb);
        }
    }
}
