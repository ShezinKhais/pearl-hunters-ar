using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// Bu Saeed from the Microsoft Rocketbox avatar library (MIT licence, ThirdParty/Rocketbox/LICENSE.txt):
    /// Male_Adult_19, a Gulf man in thobe, ghutra and agal, rigged (3ds Max Biped, mapped to Humanoid) with ARKit-style
    /// facial blendshapes for lip-sync, plus Rocketbox motion-capture talking and idle gestures.
    /// </summary>
    public static class RocketboxGuide
    {
        const string Dir = "Assets/PearlHunters/ThirdParty/Rocketbox/";
        public const string Model = Dir + "Male_Adult_19/Male_Adult_19_facial.fbx";
        const string Tex = Dir + "Male_Adult_19/Textures/";
        const string ControllerPath = Dir + "BuSaeedGuide.controller";

        /// <summary>Gesture clips and the mood each one expresses (GuideGestures picks by the mood of each sentence).</summary>
        public static readonly (string clip, string mood)[] Clips =
        {
            ("m_idle_breathe_01", GuideGestures.Idle), ("m_idle_breathe_02", GuideGestures.Idle), ("m_gestic_listen_neutral_01", GuideGestures.Idle),
            ("m_gestic_talk_neutral_01", GuideGestures.Neutral), ("m_gestic_talk_neutral_02", GuideGestures.Neutral), ("m_gestic_talk_neutral_03", GuideGestures.Neutral),
            ("m_gestic_talk_relaxed_01", GuideGestures.Neutral), ("m_gestic_talk_relaxed_02", GuideGestures.Neutral),
            ("m_gestic_talk_sad_01", GuideGestures.Sad), ("m_gestic_thoughtful_01", GuideGestures.Sad),
            ("m_gestic_talk_excited_01", GuideGestures.Excited),
            ("m_gestic_presentation_left_01", GuideGestures.Point), ("m_gestic_presentation_right_01", GuideGestures.Point),
            ("m_gestic_talk_right_01", GuideGestures.Point), ("m_gestic_talk_left_01", GuideGestures.Point),
            ("m_gestic_shrug_01", GuideGestures.Question), ("m_gestic_talk_nervous_01", GuideGestures.Question),
            ("m_gestic_listen_accept_01", GuideGestures.Nod),
            ("m_gestic_laugh_low", GuideGestures.Laugh),
        };

        public static bool Available => System.IO.File.Exists(Model);

        /// <summary>Spawns the avatar under <paramref name="parent"/>, facing +Z, animated. Null if the files are missing.</summary>
        public static GameObject Instantiate(Transform parent, out Renderer[] renderers)
        {
            renderers = new Renderer[0];
            if (!Available) return null;
            ConfigureModel();
            ConfigureTextures();
            var controller = BuildController(out var lengths);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.name = "Bu Saeed";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var mats = new Dictionary<string, Material>
            {
                ["m250_body"] = AssetForge.Lit("Guide_RB_Body", Color.white, T("m250_body_color.tga"), 0.25f, normal: T("m250_body_normal.tga")),
                // beard, moustache and brows greyed (salt and pepper) so he reads as the elder he is
                ["m250_head"] = AssetForge.Lit("Guide_RB_Head", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "m250_head_grey.png"), 0.35f, normal: T("m250_head_normal.tga")),
                ["m250_keffiyeh"] = AssetForge.Lit("Guide_RB_Ghutra", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "m250_keffiyeh_white.png"), 0.15f,
                    doubleSided: true, normal: T("m250_keffiyeh_normal.tga")),
            };
            renderers = go.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    string n = shared[i] != null ? shared[i].name : "";
                    var key = mats.Keys.FirstOrDefault(k => n.StartsWith(k));
                    shared[i] = key != null ? mats[key] : mats["m250_body"];
                }
                r.sharedMaterials = shared;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                if (r is SkinnedMeshRenderer smr) { smr.updateWhenOffscreen = false; smr.quality = SkinQuality.Bone4; }
            }

            var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var gest = go.AddComponent<GuideGestures>();
            gest.states = System.Array.ConvertAll(Clips, c => c.clip);
            gest.moods = System.Array.ConvertAll(Clips, c => c.mood);
            gest.lengths = lengths;
            return go;
        }

        static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n);

        static void ConfigureModel()
        {
            var imp = AssetImporter.GetAtPath(Model) as ModelImporter;
            if (imp == null) return;
            if (imp.animationType == ModelImporterAnimationType.Human && imp.importBlendShapes && !imp.importAnimation
                && imp.materialImportMode == ModelImporterMaterialImportMode.ImportViaMaterialDescription) return;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importBlendShapes = true;
            imp.importAnimation = false;
            imp.importCameras = false; imp.importLights = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            imp.SaveAndReimport();
        }

        static void ConfigureTextures()
        {
            foreach (var path in System.IO.Directory.GetFiles(Tex).Where(p => !p.EndsWith(".meta")))
            {
                var p = path.Replace('\\', '/');
                if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                bool normal = p.Contains("_normal");
                int size = normal ? 1024 : 2048;
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (ti.textureType == type && ti.maxTextureSize == size) continue;
                ti.textureType = type; ti.maxTextureSize = size; ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
        }

        static AnimationClip Clip(string name)
        {
            var path = Dir + "Animations/" + name + ".fbx";
            if (AssetImporter.GetAtPath(path) is ModelImporter imp && (imp.animationType != ModelImporterAnimationType.Human || !imp.clipAnimations.Any()))
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importBlendShapes = false; imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.importAnimation = true;
                var clips = imp.defaultClipAnimations;
                foreach (var c in clips)
                {
                    // in place: no drift, no bounce; the talking motion stays in the arms, head and torso
                    c.loopTime = true;
                    c.lockRootRotation = true; c.keepOriginalOrientation = true;
                    c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                    c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
                }
                imp.clipAnimations = clips;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        static AnimatorController BuildController(out float[] lengths)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ac.layers[0].stateMachine;
            lengths = new float[Clips.Length];
            for (int i = 0; i < Clips.Length; i++)
            {
                var clip = Clip(Clips[i].clip);
                var st = sm.AddState(Clips[i].clip);
                st.motion = clip;
                lengths[i] = clip != null ? clip.length : 4f;
                if (i == 0) sm.defaultState = st;
            }
            AssetDatabase.SaveAssets();
            return ac;
        }
    }
}
