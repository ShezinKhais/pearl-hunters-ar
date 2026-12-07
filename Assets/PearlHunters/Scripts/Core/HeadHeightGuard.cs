using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Management;

namespace PearlHunters
{
    /// <summary>
    /// Safety net for "my head is in the ground". With floor tracking, the headset should sit about
    /// 1.1 to 1.9 m above the rig. If the runtime gives no usable floor (Link without a boundary,
    /// a lost floor level, or a stale simulator pose), the camera sits near rig height and the player's
    /// view is inside the floor. When that persists, switch to device tracking with a standing eye height.
    /// </summary>
    public class HeadHeightGuard : MonoBehaviour
    {
        public const float MinHeadHeight = 0.35f;   // nobody plays with their eyes this low
        public const float HoldSeconds = 2.5f;
        public const float FallbackEyeHeight = 1.6f;

        XROrigin origin;
        float lowSince = -1f;
        bool applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<HeadHeightGuard>() != null) return;
            var go = new GameObject("Head Height Guard");
            DontDestroyOnLoad(go);
            go.AddComponent<HeadHeightGuard>();
        }

        /// <summary>True when the head has been below the minimum for long enough to act (pure rule, tested).</summary>
        public static bool ShouldFallBack(float headHeight, float lowFor) =>
            headHeight < MinHeadHeight && lowFor >= HoldSeconds;

        void Update()
        {
            if (applied) { enabled = false; return; }
            if (!XRActive()) { lowSince = -1f; return; }
            if (origin == null) { origin = FindAnyObjectByType<XROrigin>(); if (origin == null) return; }
            if (origin.CurrentTrackingOriginMode != UnityEngine.XR.TrackingOriginModeFlags.Floor) { lowSince = -1f; return; }

            float height = origin.CameraInOriginSpaceHeight;
            if (height >= MinHeadHeight || (height == 0f && origin.Camera.transform.localPosition == Vector3.zero))
            {
                // height == 0 with an untouched camera means no pose has arrived yet; wait for tracking.
                lowSince = -1f;
                return;
            }
            if (lowSince < 0f) lowSince = Time.unscaledTime;
            if (!ShouldFallBack(height, Time.unscaledTime - lowSince)) return;

            Debug.LogWarning($"[PearlHunters] Headset reports eye height {height:0.00} m with floor tracking. " +
                             $"Switching to device tracking at {FallbackEyeHeight} m. Set up the Quest boundary/floor to fix this properly.");
            origin.CameraYOffset = FallbackEyeHeight;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
            applied = true;
        }

        static bool XRActive()
        {
            var mgr = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            return mgr != null && mgr.activeLoader != null;
        }
    }
}
