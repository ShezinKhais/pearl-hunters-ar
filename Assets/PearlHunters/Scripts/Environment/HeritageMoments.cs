using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>Tracks the hands-on heritage moments completed underwater this run.</summary>
    public static class MomentTracker
    {
        public static readonly string[] All = { "seib_rope", "fattam", "oysters", "nahma" };
        static readonly HashSet<string> Done = new HashSet<string>();
        public static event Action<string> Completed;

        public static int Count => Done.Count;
        public static int Total => All.Length;
        public static bool IsDone(string id) => Done.Contains(id);

        public static void Reset() => Done.Clear();

        /// <summary>Returns true the first time a moment is completed.</summary>
        public static bool Complete(string id)
        {
            if (!Done.Add(id)) return false;
            Completed?.Invoke(id);
            if (Done.Count == All.Length) Narrator.Say("moments_all");
            return true;
        }

        public static string Label(string id) => id switch
        {
            "seib_rope" => "Signal the seib",
            "fattam" => "Wear the fattam",
            "oysters" => "Open the oysters",
            "nahma" => "Play the nahma",
            _ => id
        };
    }
}
