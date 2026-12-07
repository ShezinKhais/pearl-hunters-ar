using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PearlHunters.EditorTools
{
    /// <summary>
    /// Exports every game sound cue (not the voice lines) to Docs/SoundBoard/audio as WAV, with a
    /// manifest describing where each is used and whether it is a Sonniss recording or synthesised.
    /// Tools/build_soundboard.py then turns it into a browsable, playable page.
    /// </summary>
    public static class SoundBoardExport
    {
        static readonly Dictionary<Sfx, string> Usage = new Dictionary<Sfx, string>
        {
            [Sfx.UiClick] = "Pressing any menu button",
            [Sfx.UiHover] = "Pointing at a button",
            [Sfx.UiBack] = "Closing a panel",
            [Sfx.Pickup] = "Grabbing a treasure",
            [Sfx.Release] = "Letting go of a treasure",
            [Sfx.SocketSnap] = "Storing a treasure on the wrist",
            [Sfx.Combine] = "Joining the shell and map into the Pearl Map",
            [Sfx.FactUnlock] = "A heritage fact is added to the gallery",
            [Sfx.MapUnfold] = "Unfolding the captain's map",
            [Sfx.CorrectTile] = "Correct puzzle tile / correct quiz answer",
            [Sfx.WrongTile] = "Wrong puzzle tile / wrong quiz answer",
            [Sfx.PuzzleSolved] = "Pearling season put in order",
            [Sfx.PortalOpen] = "The portal opens",
            [Sfx.PortalEnter] = "Stepping into the portal (the plunge)",
            [Sfx.Teleport] = "Teleporting between underwater rings",
            [Sfx.ChestUnlock] = "The key turns in the chest lock",
            [Sfx.ChestOpen] = "The chest bursts open (musical swell)",
            [Sfx.Sparkle] = "Pearl Map pings the portal, a moment completes",
            [Sfx.StarPop] = "Each pearl rating appearing on the results",
            [Sfx.ScanComplete] = "The floor scan finishes",
            [Sfx.ClueChimeLoop] = "Hot/cold chime from each hidden treasure",
            [Sfx.PortalHumLoop] = "The portal's hum",
            [Sfx.UnderwaterAmbienceLoop] = "Underwater bed of moving water",
            [Sfx.BubblesLoop] = "Bubbles rising from the seabed",
            [Sfx.CreakLoop] = "The wreck creaking",
            [Sfx.MenuMusicLoop] = "Menu music (Hijaz drone and melody)",
            [Sfx.UnderwaterMusicLoop] = "Underwater music",
            [Sfx.GuideMurmur] = "Guide murmur when a line has no voice clip",
            [Sfx.CoinsSpill] = "Coins shifting as the chest opens",
            [Sfx.ShellOpen] = "Prising an oyster open",
            [Sfx.DrumHit] = "Striking the nahham's frame drum",
            [Sfx.RopeTug] = "Tugging the seib's rope",
            [Sfx.WaterBurst] = "Rush of bubbles: the rope haul, breath release",
            [Sfx.WoodKnock] = "Fitting the fattam nose clip",
            [Sfx.HarbourLoop] = "Sea lapping outside the majlis window",
            [Sfx.NahmaLoop] = "The crew's work-song rhythm (drum, claps, drone)",
            [Sfx.BreathIn] = "Deep breath before holding it with the fattam",
            [Sfx.Gasp] = "Gasp for air after the breath-hold",
            [Sfx.ChestCreak] = "The chest lid creaking open",
            [Sfx.PageTurn] = "Tutorial pages",
        };

        [MenuItem("Pearl Hunters/Export Sound Board", priority = 75)]
        public static string Export()
        {
            var root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Docs", "SoundBoard");
            var audioDir = Path.Combine(root, "audio");
            Directory.CreateDirectory(audioDir);
            var json = new StringBuilder("[\n");
            bool first = true;
            foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
            {
                var ov = SfxLibrary.OverrideFor(s);
                string kind, file, source;
                if (ov != null)
                {
                    var assetPath = AssetDatabase.GetAssetPath(ov);
                    var full = Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
                    file = s + ".wav";
                    File.Copy(full, Path.Combine(audioDir, file), true);
                    kind = "sonniss";
                    source = Path.GetFileNameWithoutExtension(assetPath);
                }
                else
                {
                    var clip = SfxLibrary.BuildSynth(s);
                    file = s + ".wav";
                    WriteWav(clip, Path.Combine(audioDir, file));
                    kind = "synth";
                    source = "SynthKit";
                }
                Usage.TryGetValue(s, out var use);
                if (!first) json.Append(",\n");
                first = false;
                json.Append($"  {{\"cue\": \"{s}\", \"file\": \"audio/{file}\", \"kind\": \"{kind}\", \"source\": \"{source}\", " +
                            $"\"loop\": {(SfxLibrary.IsLoop(s) ? "true" : "false")}, \"bus\": \"{SfxLibrary.BusOf(s)}\", \"use\": \"{use}\"}}");
            }
            json.Append("\n]\n");
            File.WriteAllText(Path.Combine(root, "manifest.json"), json.ToString());
            Debug.Log("[PearlHunters] Sound board exported to " + root);
            return root;
        }

        static void WriteWav(AudioClip clip, string path)
        {
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            using var fs = new FileStream(path, FileMode.Create);
            using var w = new BinaryWriter(fs);
            int bytes = data.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)clip.channels);
            w.Write(clip.frequency); w.Write(clip.frequency * clip.channels * 2); w.Write((short)(clip.channels * 2)); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            foreach (var f in data) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(f * 32767f), -32768, 32767));
        }
    }
}
