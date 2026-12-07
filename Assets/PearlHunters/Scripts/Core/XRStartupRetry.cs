#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

namespace PearlHunters
{
    /// <summary>
    /// PC / Quest Link only. XR Management tries to start OpenXR once, at the instant Play (or the .exe)
    /// starts. If Link is not ready at that moment (headset asleep, Dash still launching), OpenXR fails
    /// silently and the headset sits on the Link loading screen for the whole session.
    /// This keeps retrying in the background until the headset answers, then starts XR.
    /// </summary>
    public class XRStartupRetry : MonoBehaviour
    {
        public const float RetrySeconds = 2f;
        public const int MaxAttempts = 90;   // about 3 minutes

        bool startedHere;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            var settings = XRGeneralSettings.Instance;
            if (settings == null || !settings.InitManagerOnStart || settings.Manager == null) return;
            if (settings.Manager.activeLoaders == null || settings.Manager.activeLoaders.Count == 0) return;
            var go = new GameObject("XR Startup Retry");
            DontDestroyOnLoad(go);
            go.AddComponent<XRStartupRetry>();
        }

        IEnumerator Start()
        {
            var mgr = XRGeneralSettings.Instance.Manager;
            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                if (mgr.activeLoader != null) yield break;   // XR is running (started normally or by us)
                yield return new WaitForSecondsRealtime(RetrySeconds);
                if (mgr.activeLoader != null) yield break;

                if (attempt == 1)
                    Debug.Log("[PearlHunters] XR did not start with Play. Waiting for the headset: put it on and make sure Quest Link is active.");
                yield return mgr.InitializeLoader();
                if (mgr.activeLoader != null)
                {
                    mgr.StartSubsystems();
                    startedHere = true;
                    Debug.Log($"[PearlHunters] XR started on retry {attempt} ({mgr.activeLoader.name}).");
                    yield break;
                }
            }
            Debug.LogWarning("[PearlHunters] Gave up starting XR. Check that the headset is on, Link is connected, and Meta Horizon Link is the active OpenXR runtime.");
        }

        void OnDestroy()
        {
            // Only shut down what this component started; XR Management cleans up its own start.
            if (!startedHere) return;
            var mgr = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (mgr == null || mgr.activeLoader == null) return;
            mgr.StopSubsystems();
            mgr.DeinitializeLoader();
        }
    }
}
#endif
