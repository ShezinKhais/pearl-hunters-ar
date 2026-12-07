using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// Builds the showcase mp4 (H.264 + AAC) from the recorder's frames and the mixed soundtrack, with Unity's own
    /// MediaEncoder, so no external encoder is needed. Steps: Play mode at the menu -> Record (ShowcaseDirector),
    /// then python Tools/mix_showcase.py (narration over the game audio), then Encode.
    /// </summary>
    public static class ShowcaseVideo
    {
        public static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Docs", "Showcase", "video");
        public static string Status { get; private set; } = "idle";

        [MenuItem("Pearl Hunters/Showcase Video/Record (in Play mode)", priority = 80)]
        public static void Record()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Showcase] Enter Play mode at the main menu first."); return; }
            DebugTools.ShowcaseDirector.Begin(Folder);
        }

        static MediaEncoder encoder;
        static FileStream audio;
        static int frame, frames, samplesPerFrame, channels;
        static Texture2D jpg, rgba;
        static NativeArray<float> buf;
        static string outPath;

        [MenuItem("Pearl Hunters/Showcase Video/Encode mp4", priority = 81)]
        public static void Encode()
        {
            var frameDir = Path.Combine(Folder, "frames");
            frames = Directory.GetFiles(frameDir, "*.jpg").Length;
            var mix = Path.Combine(Folder, "mix.raw");
            var tl = File.ReadAllText(Path.Combine(Folder, "timeline.json"));
            int rate = int.Parse(System.Text.RegularExpressions.Regex.Match(tl, "\"sampleRate\":(\\d+)").Groups[1].Value);
            channels = int.Parse(System.Text.RegularExpressions.Regex.Match(tl, "\"channels\":(\\d+)").Groups[1].Value);
            samplesPerFrame = rate / DebugTools.ShowcaseDirector.Fps;
            outPath = Path.Combine(Folder, "PearlHunters_Showcase.mp4");
            if (File.Exists(outPath)) File.Delete(outPath);
            var v = new VideoTrackAttributes
            {
                frameRate = new MediaRational(DebugTools.ShowcaseDirector.Fps),
                width = DebugTools.ShowcaseDirector.Width,
                height = DebugTools.ShowcaseDirector.Height,
                includeAlpha = false,
                bitRateMode = VideoBitrateMode.High,
            };
            var a = new AudioTrackAttributes { sampleRate = new MediaRational(rate), channelCount = (ushort)channels, language = "en" };
            encoder = new MediaEncoder(outPath, v, a);
            audio = File.OpenRead(mix);
            jpg = new Texture2D(2, 2, TextureFormat.RGB24, false);
            rgba = new Texture2D((int)v.width, (int)v.height, TextureFormat.RGBA32, false);
            buf = new NativeArray<float>(samplesPerFrame * channels, Allocator.Persistent);
            frame = 0;
            EditorApplication.update -= Step;
            EditorApplication.update += Step;
            Status = $"encoding 0/{frames}";
        }

        static void Step()
        {
            var frameDir = Path.Combine(Folder, "frames");
            var bytes = new byte[samplesPerFrame * channels * 4];
            for (int n = 0; n < 40 && frame < frames; n++, frame++)
            {
                jpg.LoadImage(File.ReadAllBytes(Path.Combine(frameDir, $"{frame:D5}.jpg")));
                rgba.SetPixels32(jpg.GetPixels32());
                rgba.Apply(false);
                encoder.AddFrame(rgba);
                int got = audio.Read(bytes, 0, bytes.Length);
                for (int i = 0; i < buf.Length; i++) buf[i] = i * 4 + 3 < got ? System.BitConverter.ToSingle(bytes, i * 4) : 0f;
                encoder.AddSamples(buf);
            }
            Status = $"encoding {frame}/{frames}";
            if (frame < frames) return;
            EditorApplication.update -= Step;
            encoder.Dispose();
            audio.Dispose();
            buf.Dispose();
            Object.DestroyImmediate(jpg);
            Object.DestroyImmediate(rgba);
            Status = "done: " + outPath;
            Debug.Log("[Showcase] video written to " + outPath);
        }
    }
}
