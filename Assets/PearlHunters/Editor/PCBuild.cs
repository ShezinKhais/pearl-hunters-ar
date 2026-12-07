using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEditor.XR.Management;

namespace PearlHunters.EditorTools
{
    /// <summary>Builds the Windows PC VR player (OpenXR, runs over Quest Link / Air Link) to Builds/PC.
    /// Also callable headless: Unity -batchmode -quit -projectPath ... -executeMethod PearlHunters.EditorTools.PCBuild.Build</summary>
    public static class PCBuild
    {
        [MenuItem("Pearl Hunters/Build PC VR (exe)")]
        public static void Build()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Builds/PC/PearlHuntersAR.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[PCBuild] {report.summary.result}: {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors, {report.summary.totalTime}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Keyboard-and-mouse showcase build to Builds/PC_Desktop: borderless full screen, and XR is not started at all,
        /// so a PC with no headset never waits on (or retries) OpenXR. The VR build's settings are restored afterwards.</summary>
        [MenuItem("Pearl Hunters/Build PC Desktop (no VR, keyboard and mouse)")]
        public static void BuildDesktop()
        {
            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            bool initBefore = xr != null && xr.InitManagerOnStart;
            var mode = PlayerSettings.fullScreenMode;
            int w = PlayerSettings.defaultScreenWidth, h = PlayerSettings.defaultScreenHeight;
            bool resizable = PlayerSettings.resizableWindow;
            BuildReport report = null;
            try
            {
                if (xr != null) { xr.InitManagerOnStart = false; EditorUtility.SetDirty(xr); AssetDatabase.SaveAssets(); }
                PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
                PlayerSettings.defaultScreenWidth = 1920;
                PlayerSettings.defaultScreenHeight = 1080;
                PlayerSettings.resizableWindow = true;
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = "Builds/PC_Desktop/PearlHuntersAR.exe",
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
                Debug.Log($"[PCBuild] Desktop {report.summary.result}: {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors, {report.summary.totalTime}");
            }
            finally
            {
                if (xr != null) { xr.InitManagerOnStart = initBefore; EditorUtility.SetDirty(xr); AssetDatabase.SaveAssets(); }
                PlayerSettings.fullScreenMode = mode;
                PlayerSettings.defaultScreenWidth = w;
                PlayerSettings.defaultScreenHeight = h;
                PlayerSettings.resizableWindow = resizable;
            }
            if (Application.isBatchMode) EditorApplication.Exit(report != null && report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
