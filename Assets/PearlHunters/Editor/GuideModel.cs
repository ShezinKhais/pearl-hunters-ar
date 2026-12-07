using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// Places the sculpted Bu Saeed model (Models/BuSaeed.fbx, built in Blender by Tools/blender/busaeed.py)
    /// and gives each part (Kandura, Bisht, Zari, Skin, Beard, Ghutra, Agal, Sandals) its project material.
    /// </summary>
    public static class GuideModel
    {
        public const string Path = "Assets/PearlHunters/Models/BuSaeed.fbx";

        /// <summary>Spawns the model under <paramref name="parent"/>, facing +Z. Returns its renderers (empty if the FBX is missing).</summary>
        public static Renderer[] Instantiate(Transform parent, Material[] partMaterials)
        {
            // preferred: the Rocketbox Gulf avatar (rigged, gesturing, lip-synced); the Blender build is the fallback
            if (RocketboxGuide.Instantiate(parent, out var rb) != null) return rb;
            ConfigureImporter();
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (src == null) return new Renderer[0];
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.name = "Bu Saeed";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var renderers = go.GetComponentsInChildren<Renderer>(true);   // face and beard are skinned (MouthOpen blendshape)
            foreach (var r in renderers)
            {
                int i = System.Array.IndexOf(Environment.ProcModels.GuidePartNames, r.gameObject.name);
                if (i >= 0) r.sharedMaterial = partMaterials[i];
                else if (r.gameObject.name == "EyeWhite") r.sharedMaterial = EyeWhite;
                else if (r.gameObject.name == "Iris") r.sharedMaterial = Iris;
                else if (r.gameObject.name == "Mouth") { r.sharedMaterial = MouthMat; r.shadowCastingMode = ShadowCastingMode.Off; }
                else if (r.gameObject.name == "Brows") { r.sharedMaterial = BrowMat; r.shadowCastingMode = ShadowCastingMode.Off; }
                else if (r.gameObject.name == "Lashes") { r.sharedMaterial = LashMat; r.shadowCastingMode = ShadowCastingMode.Off; }
                if (r.gameObject.name == "Beard") r.shadowCastingMode = ShadowCastingMode.Off;   // layered hair: no self-shadow stripes
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = r.gameObject.name != "Ghutra";   // thin cloth self-shadows into stripes
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
            }
            return renderers;
        }

        static Color H(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PearlHunters/Models/" + n);
        static Material EyeWhite => AssetForge.Lit("Guide_EyeWhite", Color.white, Tex("BuSaeed_Eye.png"), 0.85f);   // real brown iris
        static Material BrowMat => AssetForge.HairCutout(AssetForge.Lit("Guide_Brows", Color.white, Tex("BuSaeed_Brows.png"), 0.1f, doubleSided: true), 0.4f);
        static Material LashMat => AssetForge.HairCutout(AssetForge.Lit("Guide_Lashes", H("#2A2420"), Tex("BuSaeed_Lashes.png"), 0.1f, doubleSided: true), 0.4f);
        static Material Iris => AssetForge.Lit("Guide_Iris", H("#4A2E1A"), null, 0.85f);
        static Material MouthMat => AssetForge.Lit("Guide_Mouth", H("#3A1712"), null, 0.35f);

        static void ConfigureImporter()
        {
            var imp = AssetImporter.GetAtPath(Path) as ModelImporter;
            if (imp == null) return;
            bool dirty = imp.materialImportMode != ModelImporterMaterialImportMode.None || imp.importAnimation || imp.importCameras || imp.importLights || !imp.importBlendShapes;
            if (!dirty) return;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importBlendShapes = true;
            imp.SaveAndReimport();
        }
    }
}
