using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PearlHunters.EditorTools
{
    /// <summary>Small helpers for building scene objects in code.</summary>
    public static class SceneKit
    {
        public static GameObject Go(string name, Transform parent = null, Vector3? pos = null, Vector3? euler = null, Vector3? scale = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos ?? Vector3.zero;
            go.transform.localEulerAngles = euler ?? Vector3.zero;
            go.transform.localScale = scale ?? Vector3.one;
            return go;
        }

        public static MeshRenderer Mesh(string name, Transform parent, Mesh mesh, Material mat, Vector3? pos = null, Vector3? euler = null,
            Vector3? scale = null, bool shadows = false, bool isStatic = false)
        {
            var go = Go(name, parent, pos, euler, scale);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            if (isStatic) MakeStatic(go);
            return r;
        }

        public static void MakeStatic(GameObject go)
        {
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        public static ParticleSystem Particles(string name, Transform parent, Material mat, Action<ParticleSystem> configure,
            Vector3? pos = null, Vector3? euler = null)
        {
            var go = Go(name, parent, pos, euler);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            configure(ps);
            return ps;
        }

        public static Light PointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range, LightmapBakeType mode)
        {
            var go = Go(name, parent, pos);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.lightmapBakeType = mode;
            l.shadows = LightShadows.None;
            return l;
        }

        public static T Prefab<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
