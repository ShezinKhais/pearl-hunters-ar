using System;
using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>Optional recorded/AI-generated clips that replace the synthesised defaults.</summary>
    [CreateAssetMenu(menuName = "Pearl Hunters/Sfx Overrides", fileName = "SfxOverrides")]
    public class SfxOverrides : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public Sfx sfx;
            public AudioClip clip;
        }

        public List<Entry> entries = new List<Entry>();
    }
}
