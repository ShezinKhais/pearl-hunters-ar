using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PearlHunters.EditorTools
{
    /// <summary>Renders still shots of the generated scenes (for the report, video storyboard and quick visual checks).</summary>
    public static class PreviewShots
    {
        public static string Shot(string file, Vector3 pos, Vector3 lookAt, Color background, float fov = 75f, int w = 1280, int h = 720)
        {
            var go = new GameObject("__PreviewCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(lookAt - pos);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 150f;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
            var dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Docs", "Screenshots");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, file);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }

        [MenuItem("Pearl Hunters/Capture Preview Shots", priority = 70)]
        public static void CaptureAll()
        {
            EditorSceneManager.OpenScene(UnderwaterSceneBuilder.ScenePath);
            var env = Object.FindAnyObjectByType<Environment.UnderwaterEnvironment>();
            env?.Activate(true);
            var bg = env != null ? env.backgroundColor : Color.black;
            var spawn = GameObject.Find("UnderwaterSpawn").transform;
            var chest = GameObject.Find("PearlChest").transform;
            var wreck = GameObject.Find("Dhow Wreck").transform;
            Shot("underwater_arrival.png", spawn.position + Vector3.up * 1.6f, spawn.position + spawn.forward * 6f + Vector3.up * 0.6f, bg);
            Shot("underwater_wreck.png", wreck.position + new Vector3(4.5f, 2.2f, -3.5f), wreck.position + Vector3.up * 0.8f, bg);
            Shot("underwater_chest.png", chest.position + chest.forward * -1.4f + Vector3.up * 1.3f, chest.position + Vector3.up * 0.3f, bg);
            Shot("underwater_overview.png", new Vector3(8f, 7f, -6f), new Vector3(-1f, 0f, 6f), bg, 70f);

            EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath);
            RenderSettings.fog = false;
            var portal = GameObject.Find("Portal").transform;
            var content = GameObject.Find("Room Content").transform;
            foreach (Transform c in content) c.gameObject.SetActive(true);
            var map = GameObject.Find("Clue - Map Piece");
            if (map != null) map.transform.position = new Vector3(0.9f, 1.0f, 1.2f);
            var shell = GameObject.Find("Clue - Shell");
            if (shell != null) shell.transform.position = new Vector3(-0.6f, 0.8f, 1.0f);
            var key = GameObject.Find("Clue - Key");
            if (key != null) key.transform.position = new Vector3(0.3f, 1.3f, 0.9f);
            var pearlMap = GameObject.Find("Clue - Pearl Map");
            if (pearlMap != null) pearlMap.SetActive(false);
            Shot("room_virtual_majlis.png", new Vector3(0, 1.6f, -1.6f), portal.position + Vector3.up * 0.7f, new Color(0.08f, 0.07f, 0.06f));
            Shot("room_overview.png", new Vector3(2.2f, 2.5f, -2.2f), new Vector3(0, 0.6f, 0.8f), new Color(0.08f, 0.07f, 0.06f), 80f);
            EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath); // discard preview changes
            Debug.Log("[PearlHunters] Preview shots saved to Docs/Screenshots");
        }
    }
}
