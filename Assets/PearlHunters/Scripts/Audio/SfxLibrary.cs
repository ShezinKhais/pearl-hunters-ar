using System;
using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters
{
    public enum Sfx
    {
        UiClick,
        UiHover,
        UiBack,
        Pickup,
        Release,
        SocketSnap,
        Combine,
        FactUnlock,
        MapUnfold,
        CorrectTile,
        WrongTile,
        PuzzleSolved,
        PortalOpen,
        PortalEnter,
        Teleport,
        ChestUnlock,
        ChestOpen,
        Sparkle,
        StarPop,
        ScanComplete,
        ClueChimeLoop,
        PortalHumLoop,
        UnderwaterAmbienceLoop,
        BubblesLoop,
        CreakLoop,
        MenuMusicLoop,
        UnderwaterMusicLoop,
        GuideMurmur,
        CoinsSpill,
        ShellOpen,
        DrumHit,
        RopeTug,
        WaterBurst,
        WoodKnock,
        HarbourLoop,
        NahmaLoop,
        BreathIn,
        Gasp,
        ChestCreak,
        PageTurn,
    }

    public enum AudioBus { Sfx, Music, Voice }

    /// <summary>The game's sound effect library. Lazily synthesises each clip once and caches it.</summary>
    public static class SfxLibrary
    {
        static readonly Dictionary<Sfx, AudioClip> Cache = new Dictionary<Sfx, AudioClip>();
        static SfxOverrides overrides;
        static bool overridesLoaded;

        // D Hijaz-ish pitch set used for every melodic cue so the game sounds coherent.
        const float D4 = 293.66f, F5s = 739.99f, A4 = 440f, D5 = 587.33f, Eb5 = 622.25f, A5 = 880f, D6 = 1174.66f;

        public static AudioBus BusOf(Sfx s) => s switch
        {
            Sfx.MenuMusicLoop or Sfx.UnderwaterMusicLoop or Sfx.NahmaLoop => AudioBus.Music,
            Sfx.GuideMurmur => AudioBus.Voice,
            _ => AudioBus.Sfx
        };

        public static bool IsLoop(Sfx s) => s.ToString().EndsWith("Loop", StringComparison.Ordinal);

        public static AudioClip Get(Sfx s)
        {
            if (Cache.TryGetValue(s, out var c) && c != null) return c;
            c = LoadOverride(s) ?? Build(s);
            Cache[s] = c;
            return c;
        }

        /// <summary>Pre-builds every clip (call from a loading moment to avoid hitches mid-game).</summary>
        public static void Warmup()
        {
            foreach (Sfx s in Enum.GetValues(typeof(Sfx))) Get(s);
        }

        static AudioClip LoadOverride(Sfx s)
        {
            if (!overridesLoaded)
            {
                overrides = Resources.Load<SfxOverrides>("PearlHunters/SfxOverrides");
                overridesLoaded = true;
            }
            if (overrides == null) return null;
            foreach (var e in overrides.entries)
                if (e.sfx == s && e.clip != null) return e.clip;
            return null;
        }

        /// <summary>The synthesised version of a cue, ignoring any recorded override (sound board export).</summary>
        public static AudioClip BuildSynth(Sfx s) => Build(s);

        /// <summary>The recorded override clip for a cue, or null if the cue is synthesised.</summary>
        public static AudioClip OverrideFor(Sfx s) => LoadOverride(s);

        static AudioClip Build(Sfx s)
        {
            float[] d = s switch
            {
                Sfx.UiClick => SynthKit.Tick(1800f, 0.06f),
                Sfx.UiHover => SynthKit.Tick(2600f, 0.03f),
                Sfx.UiBack => SynthKit.Tick(1100f, 0.07f),
                Sfx.Pickup => SynthKit.Bell(A5, 0.5f, 7f, 0.6f),
                Sfx.Release => SynthKit.Bell(A4, 0.35f, 9f, 0.4f),
                Sfx.SocketSnap => SynthKit.Mix(SynthKit.Tick(900f, 0.04f), SynthKit.Bell(D6, 0.9f, 4f)),
                Sfx.Combine => SynthKit.Mix(SynthKit.Arpeggio(new[] { D5, F5s, A5, D6 }, 0.07f, 1.4f, 3f), SynthKit.Whoosh(0.6f, 800f, 5000f, 11)),
                Sfx.FactUnlock => SynthKit.Arpeggio(new[] { A5, D6 }, 0.11f, 1.1f, 3.5f),
                Sfx.MapUnfold => SynthKit.Mix(SynthKit.Whoosh(0.5f, 1500f, 6000f, 12, 0.2f), SynthKit.Bell(D5, 0.8f, 5f, 0.5f)),
                Sfx.CorrectTile => SynthKit.Bell(D6, 0.7f, 5f),
                Sfx.WrongTile => SynthKit.Thud(80f, 0.5f),
                Sfx.PuzzleSolved => SynthKit.Arpeggio(new[] { D5, Eb5, F5s, A5, D6 }, 0.1f, 1.8f, 2.5f),
                Sfx.PortalOpen => SynthKit.Mix(SynthKit.Rumble(2.5f, 90f, 21, 0.4f), SynthKit.Whoosh(2.5f, 200f, 2500f, 22, 0.6f)),
                Sfx.PortalEnter => SynthKit.Whoosh(1.4f, 3000f, 150f, 23, 0.25f),
                Sfx.Teleport => SynthKit.Mix(SynthKit.Whoosh(0.45f, 600f, 3500f, 24, 0.3f), SynthKit.Bubbles(0.45f, 6, 25)),
                Sfx.ChestUnlock => SynthKit.Mix(SynthKit.Thud(160f, 0.3f, 31), SynthKit.Tick(700f, 0.08f)),
                Sfx.ChestOpen => SynthKit.Mix(SynthKit.Rumble(2f, 120f, 32, 0.5f), SynthKit.Arpeggio(new[] { A4, D5, F5s, A5, D6 }, 0.14f, 2.2f, 2f)),
                Sfx.Sparkle => SynthKit.Arpeggio(new[] { D6, A5 * 2f, D6 * 1.5f }, 0.05f, 0.7f, 6f),
                Sfx.StarPop => SynthKit.Bell(D6, 0.6f, 6f, 1.2f),
                Sfx.ScanComplete => SynthKit.Arpeggio(new[] { D4, A4, D5 }, 0.12f, 1.2f, 3f),
                Sfx.ClueChimeLoop => SynthKit.MakeLoop(SynthKit.Mix(SynthKit.Bell(D6, 2.2f, 2.2f, 0.5f)), 0.15f),
                Sfx.PortalHumLoop => SynthKit.MakeLoop(SynthKit.Hum(4.2f, 55f), 0.4f),
                Sfx.UnderwaterAmbienceLoop => SynthKit.MakeLoop(SynthKit.Rumble(12f, 140f, 41, 0.08f), 1.5f),
                Sfx.BubblesLoop => SynthKit.MakeLoop(SynthKit.Bubbles(6f, 28, 42), 0.3f),
                Sfx.CreakLoop => SynthKit.MakeLoop(PaddedCreak(), 0.5f),
                Sfx.MenuMusicLoop => SynthKit.MakeLoop(SynthKit.Pad(22f, 146.83f, 51), 2f),
                Sfx.UnderwaterMusicLoop => SynthKit.MakeLoop(SynthKit.Pad(26f, 110f, 52), 2.5f),
                Sfx.GuideMurmur => SynthKit.Murmur(1.2f, 61),
                Sfx.CoinsSpill => SynthKit.Arpeggio(new[] { D6, A5 * 2f, D6 * 1.2f, A5 * 1.5f }, 0.04f, 0.6f, 9f),
                Sfx.ShellOpen => SynthKit.Mix(SynthKit.Tick(600f, 0.06f), SynthKit.Thud(300f, 0.15f, 71)),
                Sfx.DrumHit => SynthKit.FrameDrum(0.6f, 72),
                Sfx.RopeTug => SynthKit.Whoosh(0.4f, 400f, 1500f, 73, 0.2f),
                Sfx.WaterBurst => SynthKit.Mix(SynthKit.Whoosh(1.2f, 300f, 3000f, 74, 0.15f), SynthKit.Bubbles(1.2f, 18, 75)),
                Sfx.WoodKnock => SynthKit.Thud(220f, 0.2f, 76),
                Sfx.HarbourLoop => SynthKit.MakeLoop(SynthKit.Rumble(12f, 500f, 77, 0.2f), 1.5f),
                Sfx.NahmaLoop => SynthKit.Nahma(9.6f, 100f, 78),
                Sfx.BreathIn => SynthKit.Whoosh(1.6f, 300f, 1400f, 79, 0.7f),
                Sfx.Gasp => SynthKit.Whoosh(0.5f, 2000f, 600f, 80, 0.15f),
                Sfx.ChestCreak => SynthKit.Creak(1.4f, 81),
                Sfx.PageTurn => SynthKit.Whoosh(0.5f, 1500f, 6000f, 82, 0.2f),
                _ => SynthKit.Tick()
            };
            return SynthKit.ToClip("ph_" + s, d);
        }

        static float[] PaddedCreak()
        {
            var creak = SynthKit.Creak(1.6f, 43);
            var d = new float[SynthKit.SampleRate * 7];
            Array.Copy(creak, 0, d, SynthKit.SampleRate, creak.Length);
            return d;
        }
    }
}
