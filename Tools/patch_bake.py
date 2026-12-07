"""One-off patch: lightmap UVs on generated meshes and an asynchronous two-scene bake."""
import os

ED = os.path.join(os.path.dirname(__file__), "..", "Assets", "PearlHunters", "Editor")


def patch(name, pairs):
    p = os.path.join(ED, name)
    s = open(p, encoding="utf-8").read()
    for a, b in pairs:
        if a not in s:
            raise SystemExit(f"missing in {name}: {a[:90]}")
        s = s.replace(a, b, 1)
    open(p, "w", encoding="utf-8").write(s)


patch("AssetForge.cs", [(
    '''        public static Mesh SaveMesh(Mesh m, string name)
        {
            m.name = name;
            return Save(m, $"{Gen}/Meshes/{name}.asset");
        }''',
    '''        public static Mesh SaveMesh(Mesh m, string name)
        {
            m.name = name;
            // Baked lighting needs a second, non-overlapping UV set; procedural meshes only have tiling UVs.
            try
            {
                var p = UnwrapParam.SetDefaults(out var up) ? up : default;
                Unwrapping.GenerateSecondaryUVSet(m);
            }
            catch (Exception e) { Debug.LogWarning($"[PearlHunters] Lightmap UVs failed for {name}: {e.Message}"); }
            return Save(m, $"{Gen}/Meshes/{name}.asset");
        }''')])

patch("PearlHuntersMenu.cs", [(
    '''        public static void BakeLighting()
        {
            foreach (var path in new[] { UnderwaterSceneBuilder.ScenePath, MainSceneBuilder.ScenePath })
            {
                var scene = EditorSceneManager.OpenScene(path);
                var settings = new LightingSettings
                {
                    name = System.IO.Path.GetFileNameWithoutExtension(path) + " Lighting",
                    bakedGI = true,
                    realtimeGI = false,
                    lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                    lightmapResolution = 8,
                    lightmapMaxSize = 1024,
                    directSampleCount = 16,
                    indirectSampleCount = 64,
                    mixedBakeMode = MixedLightingMode.Shadowmask
                };
                var lsPath = AssetForge.Gen + "/" + settings.name + ".lighting";
                settings = AssetForge.Save(settings, lsPath);
                Lightmapping.lightingSettings = settings;
                Lightmapping.Bake();
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath);
        }''',
    '''        public static void BakeLighting()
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
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            Lightmapping.bakeCompleted += OnBakeCompleted;
            if (!Lightmapping.BakeAsync())
            {
                BakeStatus = "failed: could not start bake for " + path;
                Lightmapping.bakeCompleted -= OnBakeCompleted;
            }
        }

        static void OnBakeCompleted()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            EditorSceneManager.SaveScene(bakingScene);
            Debug.Log("[PearlHunters] Baked " + bakingScene.path);
            EditorApplication.delayCall += BakeNext;
        }''')])
print("bake patched")
