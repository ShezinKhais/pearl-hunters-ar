using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Underwater look (spec 4.3): teal exponential fog, deep blue-green background, a soft blue
    /// directional light with a moving caustics cookie, and marine snow that follows the player.
    /// </summary>
    public class UnderwaterEnvironment : MonoBehaviour
    {
        public static UnderwaterEnvironment Instance { get; private set; }

        public Color fogColor = new Color(0.06f, 0.32f, 0.4f);
        [Range(0.01f, 0.1f)] public float fogDensity = 0.05f;
        public Color backgroundColor = new Color(0.06f, 0.32f, 0.4f);
        public Color ambientColor = new Color(0.18f, 0.38f, 0.45f);
        public Light sun;
        public Vector2 causticsScroll = new Vector2(0.035f, 0.02f);
        public float causticsWobble = 0.15f;
        public Transform marineSnow;

        UniversalAdditionalLightData sunData;
        bool active;

        void Awake()
        {
            Instance = this;
            if (sun != null) sunData = sun.GetComponent<UniversalAdditionalLightData>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (active) RenderSettings.fog = false;
        }

        void Start() => Activate(true);

        public void Activate(bool on)
        {
            active = on;
            RenderSettings.fog = on;
            if (!on) return;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambientColor;
        }

        void Update()
        {
            if (sunData != null)
            {
                var t = Time.time;
                sunData.lightCookieOffset = new Vector2(t * causticsScroll.x + Mathf.Sin(t * 0.6f) * causticsWobble,
                                                        t * causticsScroll.y + Mathf.Cos(t * 0.45f) * causticsWobble);
            }
            var rig = PlayerRig.Instance;
            if (marineSnow != null && rig != null) marineSnow.position = rig.HeadPosition;
        }
    }
}
