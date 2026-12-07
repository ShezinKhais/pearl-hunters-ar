using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

namespace PearlHunters
{
    /// <summary>
    /// Switches between real-room passthrough and the virtual-room fallback (spec section 3),
    /// and between the room look and the underwater look.
    /// </summary>
    public class EnvironmentModeController : MonoBehaviour
    {
        public static EnvironmentModeController Instance { get; private set; }

        public Camera xrCamera;
        public ARCameraManager cameraManager;
        public ARPlaneManager planeManager;
        public ARSession session;
        public GameObject virtualRoom;
        public GameObject roomContent;     // portal, guide stand, etc. (hidden underwater)
        public Color roomBackground = new Color(0.08f, 0.07f, 0.06f, 1f);

        public bool PassthroughActive { get; private set; }

        bool fogSaved;
        FogMode fogMode;
        Color fogColor;
        float fogStart, fogEnd;

        void Awake()
        {
            Instance = this;
            // the shore's golden haze, as built: restored whenever the virtual room comes back
            fogSaved = true;
            fogMode = RenderSettings.fogMode; fogColor = RenderSettings.fogColor;
            fogStart = RenderSettings.fogStartDistance; fogEnd = RenderSettings.fogEndDistance;
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>True when an XR device is running and AR Foundation reports support.</summary>
        public static bool DeviceSupportsPassthrough()
        {
#if UNITY_EDITOR
            return false;
#else
            var mgr = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (mgr == null || mgr.activeLoader == null) return false;
            return ARSession.state != ARSessionState.Unsupported && ARSession.state != ARSessionState.None;
#endif
        }

        public bool ShouldUsePassthrough()
        {
            var mode = GameManager.Instance != null ? GameManager.Instance.Settings.environment : EnvironmentMode.Auto;
            return mode switch
            {
                EnvironmentMode.VirtualRoom => false,
                EnvironmentMode.Passthrough => DeviceSupportsPassthrough(),
                _ => DeviceSupportsPassthrough()
            };
        }

        public void ApplyRoomMode(bool passthrough)
        {
            PassthroughActive = passthrough;
            if (virtualRoom != null) virtualRoom.SetActive(!passthrough);
            if (roomContent != null) roomContent.SetActive(true);
            if (cameraManager != null) cameraManager.enabled = passthrough;
            if (planeManager != null) planeManager.enabled = passthrough;
            if (xrCamera != null)
            {
                xrCamera.clearFlags = passthrough ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
                xrCamera.backgroundColor = passthrough ? new Color(0, 0, 0, 0) : roomBackground;
            }
            // the room is 5 m across and the haze starts at 20 m, so the fog only touches the shore and the sea
            RenderSettings.fog = !passthrough && fogSaved;
            if (fogSaved)
            {
                RenderSettings.fogMode = fogMode; RenderSettings.fogColor = fogColor;
                RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
            }
        }

        public void ApplyUnderwaterMode(Color background)
        {
            PassthroughActive = false;
            if (virtualRoom != null) virtualRoom.SetActive(false);
            if (roomContent != null) roomContent.SetActive(false);
            if (cameraManager != null) cameraManager.enabled = false;
            if (planeManager != null) planeManager.enabled = false;
            SetPlanesVisible(false);
            if (xrCamera != null)
            {
                xrCamera.clearFlags = CameraClearFlags.SolidColor;
                xrCamera.backgroundColor = background;
            }
        }

        public void SetPlanesVisible(bool visible)
        {
            if (planeManager == null) return;
            foreach (var p in planeManager.trackables) p.gameObject.SetActive(visible);
        }
    }
}
