using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PearlHunters
{
    public enum EnvironmentMode { Auto, Passthrough, VirtualRoom }

    [Serializable]
    public class SettingsData
    {
        public float masterVolume = 0.9f;
        public float sfxVolume = 0.8f;
        public float musicVolume = 0.5f;
        public float voiceVolume = 1f;
        public float hapticStrength = 1f;
        public bool subtitles = true;
        public bool voiceGuide = true;
        public float subtitleScale = 1f;
        public bool highContrast;
        public bool seatedMode;
        public bool showTutorial = true;
        public EnvironmentMode environment = EnvironmentMode.Auto;
        public float floorOffset;   // metres the view is lifted to match the real floor (FloorCalibration)
    }

    [Serializable]
    public class CheckpointData
    {
        public bool valid;
        public GameState state;
        public float elapsed;
        public int hints;
        public List<ClueType> found = new List<ClueType>();
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public SettingsData settings = new SettingsData();
        public List<string> unlockedFacts = new List<string>();
        public int bestScore;
        public int bestStars;
        public int runsCompleted;
        public int quizBest;
        public CheckpointData checkpoint = new CheckpointData();

        public bool Unlock(string factId)
        {
            if (string.IsNullOrEmpty(factId) || unlockedFacts.Contains(factId)) return false;
            unlockedFacts.Add(factId);
            return true;
        }
    }

    /// <summary>JSON save in persistentDataPath. Never throws: a broken file falls back to defaults.</summary>
    public static class SaveSystem
    {
        const string FileName = "pearlhunters_save.json";
        public static string PathOnDisk => Path.Combine(Application.persistentDataPath, FileName);

        public static string ToJson(SaveData d) => JsonUtility.ToJson(d, true);

        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new SaveData();
            try
            {
                var d = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
                d.settings ??= new SettingsData();
                d.unlockedFacts ??= new List<string>();
                d.checkpoint ??= new CheckpointData();
                d.checkpoint.found ??= new List<ClueType>();
                return d;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PearlHunters] Save file unreadable, using defaults: {e.Message}");
                return new SaveData();
            }
        }

        public static SaveData Load()
        {
            try
            {
                return File.Exists(PathOnDisk) ? FromJson(File.ReadAllText(PathOnDisk)) : new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PearlHunters] Could not read save: {e.Message}");
                return new SaveData();
            }
        }

        public static void Save(SaveData d)
        {
            try
            {
                File.WriteAllText(PathOnDisk, ToJson(d));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PearlHunters] Could not write save: {e.Message}");
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(PathOnDisk)) File.Delete(PathOnDisk); }
            catch (Exception e) { Debug.LogWarning(e.Message); }
        }
    }
}
