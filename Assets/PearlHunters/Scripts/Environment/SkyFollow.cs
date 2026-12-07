using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Keeps the window sky dome centred on the viewer's head, so the sky behaves as if infinitely far
    /// away (no parallax) and stays inside the fog-free range. The dome draws first and writes no depth,
    /// so the sea, beach and boats beyond its radius still draw over it.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class SkyFollow : MonoBehaviour
    {
        void Awake()
        {
            // URP's import validation resets opaque materials to depth-writing in the geometry queue,
            // so the sky settings are applied to a runtime copy of the material.
            var r = GetComponent<Renderer>();
            var m = new Material(r.sharedMaterial) { name = r.sharedMaterial.name + " (runtime)" };
            m.SetFloat("_ZWrite", 0f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Background;
            r.sharedMaterial = m;
        }

        void OnEnable() => Application.onBeforeRender += Follow;
        void OnDisable() => Application.onBeforeRender -= Follow;
        void LateUpdate() => Follow();

        void Follow()
        {
            var cam = Camera.main;
            if (cam != null) transform.position = cam.transform.position;
        }
    }
}
