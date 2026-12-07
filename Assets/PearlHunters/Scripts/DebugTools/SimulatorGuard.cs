using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Management;

namespace PearlHunters.DebugTools
{
    /// <summary>
    /// Keeps the XR Interaction Simulator only when no real headset is in use, and never in player builds.
    /// The simulator feeds a fake headset pose at floor height; if it runs alongside a real headset
    /// (e.g. Quest Link), the two poses fight and the player's view drops into the floor.
    /// OpenXR can start its session well after the scene loads (Link connecting, headset put on late),
    /// so this checks twice a second for the whole session rather than only at start.
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    public class SimulatorGuard : MonoBehaviour
    {
        const float CheckInterval = 0.5f;
        float nextCheck;

        void Awake()
        {
#if !UNITY_EDITOR
            Destroy(gameObject);
#else
            if (RealHeadsetPresent(out var why)) RemoveSimulator(why);
#endif
        }

        void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckInterval;
            if (RealHeadsetPresent(out var why)) RemoveSimulator(why);
        }

        /// <summary>True when an XR loader is running or a non-simulated headset device is tracking.</summary>
        public static bool RealHeadsetPresent(out string reason)
        {
            reason = null;
            var mgr = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (mgr != null && mgr.activeLoader != null)
            {
                reason = "XR loader active: " + mgr.activeLoader.name;
                return true;
            }
            foreach (var d in InputSystem.devices)
            {
                if (!(d is XRHMD hmd) || !d.added || IsSimulated(d)) continue;
                if (hmd.isTracked != null && hmd.isTracked.isPressed)
                {
                    reason = "tracked headset: " + d.name;
                    return true;
                }
            }
            return false;
        }

        static bool IsSimulated(InputDevice d) =>
            d.name.Contains("Simulated") || d.description.product?.Contains("Simulated") == true;

        void RemoveSimulator(string why)
        {
            Debug.Log("[PearlHunters] Real headset detected (" + why + "); removing the XR Interaction Simulator.");
            gameObject.SetActive(false);   // stops the simulator feeding poses this frame
            Destroy(gameObject);

            // Simulated head/controller devices can outlive the simulator object, and the camera's
            // tracked pose driver may keep reading the fake head at floor height. Remove them.
            var fakes = new List<InputDevice>();
            foreach (var d in InputSystem.devices) if (IsSimulated(d)) fakes.Add(d);
            foreach (var d in fakes) InputSystem.RemoveDevice(d);

            // Re-apply floor tracking so the rig drops the simulator's camera height offset.
            var origin = FindAnyObjectByType<XROrigin>();
            if (origin != null)
            {
                var mode = origin.RequestedTrackingOriginMode;
                origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.NotSpecified;
                origin.RequestedTrackingOriginMode = mode;
            }
        }
    }
}
