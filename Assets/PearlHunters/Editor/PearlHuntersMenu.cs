using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace PearlHunters.EditorTools
{
    /// <summary>Menu entry points. "Build Everything" regenerates every asset and both scenes from code.</summary>
    public static class PearlHuntersMenu
    {
        [MenuItem("Pearl Hunters/Build Everything", priority = 0)]
        public static void BuildEverything()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConfigureProject();
            PropModels.Reset();
            var lib = AssetForge.BuildAll();
            MomentsBuilder.BuildSfxOverrides();
            UnderwaterSceneBuilder.Build(lib);
            MainSceneBuilder.Build(lib);
            RegisterScenes();
            EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath);
            Debug.Log("[PearlHunters] Build Everything complete. Press Play (F1 for debug keys).");
        }

        [MenuItem("Pearl Hunters/Rebuild Scenes Only", priority = 1)]
        public static void RebuildScenes()
        {
            PropModels.Reset();
            var lib = AssetForge.BuildAll();
            MomentsBuilder.BuildSfxOverrides();
            UnderwaterSceneBuilder.Build(lib);
            MainSceneBuilder.Build(lib);
            RegisterScenes();
            EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath);
        }

        [MenuItem("Pearl Hunters/Configure Project for Quest", priority = 20)]
        public static void ConfigureProject()
        {
            // TextMesh Pro essentials
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.companyName = "CSCI388 Team";
            PlayerSettings.productName = "Pearl Hunters AR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.csci388.pearlhunters");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.stereoRenderingPath = StereoRenderingPath.Instancing;

            // Quest uses the mobile URP asset (no HDR, no heavy post), PC keeps the PC asset.
            var mobile = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobile is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp)
            {
                urp.supportsHDR = false;
                urp.msaaSampleCount = 4;
                urp.renderScale = 1f;
                urp.supportsCameraDepthTexture = false;
                urp.supportsCameraOpaqueTexture = false;
                DisableGpuResidentDrawer(urp);
                EditorUtility.SetDirty(urp);
            }

            // PC asset drives Quest Link. Keep it XR-safe: SSAO, HDR, Forward+ and the copied
            // depth/opaque textures break single-pass stereo (UI drawn in one eye, flicker) and
            // cost far too much at Quest resolution, so Link drops frames and judders.
            var pc = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pc is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset pcUrp)
            {
                pcUrp.supportsHDR = false;
                pcUrp.msaaSampleCount = 4;
                pcUrp.renderScale = 1f;
                pcUrp.upscalingFilter = UnityEngine.Rendering.Universal.UpscalingFilterSelection.Linear;
                pcUrp.supportsCameraDepthTexture = false;
                pcUrp.supportsCameraOpaqueTexture = false;
                DisableGpuResidentDrawer(pcUrp);   // needs Forward+; unreliable in stereo
                EditorUtility.SetDirty(pcUrp);
            }
            var pcRenderer = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (pcRenderer != null)
            {
                pcRenderer.renderingMode = UnityEngine.Rendering.Universal.RenderingMode.Forward;
                foreach (var f in pcRenderer.rendererFeatures)
                    if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion") f.SetActive(false);
                EditorUtility.SetDirty(pcRenderer);
            }

            ConfigureXR(BuildTargetGroup.Standalone, new[] { "OculusTouchControllerProfile", "MetaQuestTouchPlusControllerProfile" }, androidAR: false);
            ConfigureXR(BuildTargetGroup.Android, new[] { "OculusTouchControllerProfile", "MetaQuestTouchPlusControllerProfile", "MetaQuestFeature",
                "ARSessionFeature", "ARCameraFeature", "ARPlaneFeature" }, androidAR: true);
            AssetDatabase.SaveAssets();
            Debug.Log("[PearlHunters] Project configured (Linear, IL2CPP ARM64, single-pass instanced, OpenXR + Meta passthrough features).");
        }

        static void DisableGpuResidentDrawer(Object rpAsset)
        {
            var so = new SerializedObject(rpAsset);
            var p = so.FindProperty("m_GPUResidentDrawerMode");
            if (p == null) return;
            p.intValue = 0;   // Disabled
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigureXR(BuildTargetGroup group, string[] features, bool androidAR)
        {
            try
            {
                var perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                if (perTarget == null) { Debug.LogWarning("[PearlHunters] XR settings asset missing; open Project Settings > XR Plug-in Management once."); return; }
                if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
                if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
                var general = perTarget.SettingsForBuildTarget(group);
                var mgr = general.Manager;
                // Remove the XR Simulation loader: it would replace the real room / simulator in Play mode.
                XRPackageMetadataStore.RemoveLoader(mgr, "UnityEngine.XR.Simulation.SimulationLoader", group);
                XRPackageMetadataStore.AssignLoader(mgr, "UnityEngine.XR.OpenXR.OpenXRLoader", group);
                general.InitManagerOnStart = true;
                EditorUtility.SetDirty(general);

                var oxr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (oxr == null) return;
                foreach (var f in oxr.GetFeatures())
                {
                    bool wanted = features.Contains(f.GetType().Name);
                    if (wanted && !f.enabled) { f.enabled = true; EditorUtility.SetDirty(f); }
                    // PC / Quest Link: only the controller profiles. Meta's AR features (passthrough camera,
                    // planes, meshing, colocation...) are Android-only; over Link the runtime ends the
                    // session, which stops Play mode a few seconds in.
                    else if (!androidAR && !wanted && f.enabled) { f.enabled = false; EditorUtility.SetDirty(f); }
                }
                // PC / Quest Link renders each eye in its own pass. Single-pass instanced drew the world-space
                // UI into the left eye only (also visible in the Game view's Right Eye mode), and a desktop
                // GPU has headroom for multi-pass. Quest builds keep single-pass instanced for performance.
                oxr.renderMode = androidAR ? OpenXRSettings.RenderMode.SinglePassInstanced : OpenXRSettings.RenderMode.MultiPass;
                EditorUtility.SetDirty(oxr);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[PearlHunters] XR configuration for {group} needs a manual check: {e.Message}");
            }
        }

        static void RegisterScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainSceneBuilder.ScenePath, true),
                new EditorBuildSettingsScene(UnderwaterSceneBuilder.ScenePath, true),
            };
        }

        [MenuItem("Pearl Hunters/Bake Lighting (both scenes)", priority = 40)]
        public static void BakeLighting()
        {
            bakeQueue = new Queue<string>(new[] { UnderwaterSceneBuilder.ScenePath, MainSceneBuilder.ScenePath });
            BakeStatus = "baking";
            BakeNext();
        }

        /// <summary>"idle", "baking", "done" or "failed: ..." (read by tools that wait for the bake).</summary>
        public static string BakeStatus = "idle";
        static Queue<string> bakeQueue;
        static UnityEngine.SceneManagement.Scene bakingScene;

        static void BakeNext()
        {
            if (bakeQueue == null || bakeQueue.Count == 0)
            {
                EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath);
                BakeStatus = "done";
                Debug.Log("[PearlHunters] Lighting baked for both scenes.");
                return;
            }
            var path = bakeQueue.Dequeue();
            bakingScene = EditorSceneManager.OpenScene(path);
            var settings = new LightingSettings
            {
                name = System.IO.Path.GetFileNameWithoutExtension(path) + " Lighting",
                bakedGI = true,
                realtimeGI = false,
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                lightmapResolution = 8,
                lightmapPadding = 4,
                lightmapMaxSize = 1024,
                lightmapCompression = LightmapCompression.NormalQuality,
                directSampleCount = 16,
                indirectSampleCount = 96,
                environmentSampleCount = 64,
                maxBounces = 2,
                ao = true,
                aoMaxDistance = 0.6f,
                mixedBakeMode = MixedLightingMode.Shadowmask
            };
            settings = AssetForge.Save(settings, AssetForge.Gen + "/" + settings.name + ".lighting");
            Lightmapping.lightingSettings = settings;
            // Blocking bake: the async completion callback does not reliably chain scenes in the editor.
            if (!Lightmapping.Bake())
            {
                BakeStatus = "failed: bake did not complete for " + path;
                return;
            }
            EditorSceneManager.SaveScene(bakingScene);
            Debug.Log("[PearlHunters] Baked " + bakingScene.path);
            BakeNext();
        }



        [MenuItem("Pearl Hunters/Play From Main Scene", priority = 60)]
        public static void PlayFromMain()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Pearl Hunters/Delete Save File", priority = 80)]
        public static void DeleteSave()
        {
            SaveSystem.Delete();
            Debug.Log("[PearlHunters] Save deleted: " + SaveSystem.PathOnDisk);
        }
    }
}
