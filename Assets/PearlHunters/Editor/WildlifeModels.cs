using System.Linq;
using PearlHunters.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static PearlHunters.EditorTools.SceneKit;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// The Gulf sea life built in Blender by Tools/blender/wildlife.py (Models/Wildlife): five reef fish, a green turtle,
    /// a blue-spotted stingray and a dugong, each with its painted texture, drawn with the SwimLit shader so their
    /// bodies flex as they swim (fish tails sweep, ray wings ripple, the dugong's fluke beats).
    /// </summary>
    public static class WildlifeModels
    {
        public const string Dir = "Assets/PearlHunters/Models/Wildlife/";
        static Shader Swim => Shader.Find("PearlHunters/SwimLit");

        static void Configure(string fbx)
        {
            if (!(AssetImporter.GetAtPath(fbx) is ModelImporter imp)) return;
            if (imp.materialImportMode == ModelImporterMaterialImportMode.None && !imp.importAnimation) return;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = false; imp.importCameras = false; imp.importLights = false;
            imp.SaveAndReimport();
        }

        public static Mesh MeshOf(string fbx, string name = null)
        {
            Configure(fbx);
            var meshes = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().ToArray();
            return name == null ? meshes.FirstOrDefault() : meshes.FirstOrDefault(m => m.name == name) ?? meshes.FirstOrDefault();
        }

        static Texture2D Tex(string name)
        {
            var path = Dir + name + ".png";
            int max = name.StartsWith("Turtle") || name == "Dugong" ? 1024 : 512;   // the big animals swim close: their skin needs the detail
            if (AssetImporter.GetAtPath(path) is TextureImporter ti && (ti.maxTextureSize != max || ti.mipmapEnabled == false))
            {
                ti.maxTextureSize = max; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>SwimLit material: mode 0 none, 1 fish, 2 ray wings, 3 fluke, 4 plant.</summary>
        public static Material SwimMat(string name, Texture2D tex, Color tint, float smooth, float sheen, int mode, float amp, float freq, float wave, float pivot, float length)
        {
            var m = new Material(Swim) { name = name, enableInstancing = true };
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Sheen", sheen);
            m.SetFloat("_SwayMode", mode); m.SetFloat("_SwayAmp", amp); m.SetFloat("_SwayFreq", freq);
            m.SetFloat("_SwayWave", wave); m.SetFloat("_SwayPivot", pivot); m.SetFloat("_SwayLength", length);
            m.SetFloat("_Cull", (float)CullMode.Off);
            return AssetForge.Save(m, $"{AssetForge.Gen}/Materials/{name}.mat");
        }

        public struct Fish { public Mesh mesh; public Material mat; }

        /// <summary>A reef fish species: Hammour, Snapper, Surgeon, Trevally or Sardine.</summary>
        public static Fish FishOf(string species)
        {
            var mesh = MeshOf(Dir + "Fish_" + species + ".fbx");
            float freq = species == "Sardine" ? 9f : species == "Hammour" ? 4f : 6.5f;
            float amp = species == "Hammour" ? 0.05f : 0.07f;
            float sheen = species == "Trevally" || species == "Sardine" || species == "Snapper" ? 0.7f : 0.15f;
            var mat = SwimMat("Swim_Fish_" + species, Tex("Fish_" + species), Color.white, species == "Hammour" ? 0.3f : 0.55f, sheen, 1, amp, freq, 5f, 0.2f, 0.7f);
            return new Fish { mesh = mesh, mat = mat };
        }

        public static GameObject Turtle(Transform parent, string name, Vector3 center, Vector3 radius, float speed, float phase, float scale, Color shellTint)
        {
            var fbx = Dir + "Turtle.fbx"; Configure(fbx);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var root = Go(name, parent, center, null, Vector3.one * scale);
            if (src == null) return root;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
            model.name = "Model";
            var shell = SwimMat("Swim_TurtleShell", Tex("Turtle_Shell"), shellTint, 0.3f, 0f, 0, 0, 0, 0, 0, 1);
            var skin = SwimMat("Swim_TurtleSkin", Tex("Turtle_Skin"), Color.white, 0.3f, 0f, 0, 0, 0, 0, 0, 1);
            var flaps = new System.Collections.Generic.List<CreatureSwim.Flap>();
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = r.name == "Shell" ? shell : skin;
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (!r.name.StartsWith("Flipper")) continue;
                bool front = r.name.StartsWith("FlipperF");
                float side = r.name.EndsWith("R") ? 1f : -1f;
                // front flippers fly like wings, back flippers steer
                flaps.Add(new CreatureSwim.Flap { part = r.transform, axis = Vector3.forward, amplitude = (front ? 30f : 12f) * side, phase = front ? 0f : 0.25f });
            }
            var swim = root.AddComponent<CreatureSwim>();
            swim.center = center; swim.radius = radius; swim.speed = speed; swim.flapSpeed = 0.35f; swim.flaps = flaps.ToArray(); swim.phaseOffset = phase;
            return root;
        }

        public static GameObject Ray(Transform parent, string name, Vector3 center, Vector3 radius, float speed, float phase)
        {
            var root = Go(name, parent, center);
            var mat = SwimMat("Swim_Ray", Tex("Ray"), Color.white, 0.35f, 0f, 2, 0.035f, 3.2f, 9f, 0f, 0.32f);
            var r = Mesh("Ray", root.transform, MeshOf(Dir + "Ray.fbx"), mat);
            r.shadowCastingMode = ShadowCastingMode.Off;
            var swim = root.AddComponent<CreatureSwim>();
            swim.center = center; swim.radius = radius; swim.speed = speed; swim.flaps = new CreatureSwim.Flap[0]; swim.bank = 16f; swim.phaseOffset = phase;
            return root;
        }

        public static MeshRenderer Dugong(Transform parent)
        {
            var mat = SwimMat("Swim_Dugong", Tex("Dugong"), Color.white, 0.3f, 0f, 3, 0.09f, 1.6f, 1.2f, -0.45f, 0.7f);
            var r = Mesh("Body", parent, MeshOf(Dir + "Dugong.fbx"), mat);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }
    }
}
