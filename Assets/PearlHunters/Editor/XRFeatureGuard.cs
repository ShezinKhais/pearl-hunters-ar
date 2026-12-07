using UnityEditor;
using UnityEngine;
using UnityEngine.XR.OpenXR;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// The Meta OpenXR package pulls in com.unity.xr.compositionlayers, which quietly re-enables the OpenXR
    /// Composition Layers feature for PC. Over Quest Link that feature breaks stereo submission: world-space
    /// UI shows in the left eye only. This turns it off for Standalone whenever the editor loads and right
    /// before Play starts, so a package refresh can never bring the one-eye UI back.
    /// </summary>
    [InitializeOnLoad]
    public static class XRFeatureGuard
    {
        static readonly string[] BlockedOnPc = { "OpenXRCompositionLayersFeature" };

        static XRFeatureGuard()
        {
            EditorApplication.delayCall += () => Enforce(false);
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingEditMode) Enforce(true); };
        }

        /// <summary>Disables the blocked features for Standalone. Returns how many were switched off.</summary>
        public static int Enforce(bool log)
        {
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
            if (settings == null) return 0;
            int n = 0;
            foreach (var f in settings.GetFeatures())
            {
                if (!f.enabled || System.Array.IndexOf(BlockedOnPc, f.GetType().Name) < 0) continue;
                f.enabled = false;
                EditorUtility.SetDirty(f);
                n++;
            }
            if (n > 0)
            {
                AssetDatabase.SaveAssets();
                if (log) Debug.Log("[PearlHunters] Turned off OpenXR Composition Layers for PC/Link (it breaks the right-eye UI).");
            }
            return n;
        }
    }
}
