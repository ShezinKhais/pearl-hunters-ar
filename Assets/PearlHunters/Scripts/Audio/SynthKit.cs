using System;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Tiny offline synthesiser. Builds every sound effect at load time, so the game ships
    /// with a complete, licence-free sound library. Any clip can be replaced with a recorded
    /// one through <see cref="SfxOverrides"/>.
    /// </summary>
    public static class SynthKit
    {
        public const int SampleRate = 44100;
        const float TwoPi = Mathf.PI * 2f;

        public static AudioClip ToClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float[] Buffer(float seconds) => new float[Mathf.Max(1, Mathf.CeilToInt(seconds * SampleRate))];

        static void Normalize(float[] d, float peak = 0.9f)
        {
            float m = 0f;
            for (int i = 0; i < d.Length; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
            if (m < 1e-5f) return;
            float k = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        static void FadeEdges(float[] d, float fadeIn = 0.004f, float fadeOut = 0.02f)
        {
            int a = Mathf.Min(d.Length, (int)(fadeIn * SampleRate));
            int b = Mathf.Min(d.Length, (int)(fadeOut * SampleRate));
            for (int i = 0; i < a; i++) d[i] *= i / (float)a;
            for (int i = 0; i < b; i++) d[d.Length - 1 - i] *= i / (float)b;
        }

        /// <summary>Makes a buffer loop seamlessly by cross-fading its tail into its head.</summary>
        public static float[] MakeLoop(float[] d, float crossfadeSeconds)
        {
            int x = Mathf.Min(d.Length / 2, (int)(crossfadeSeconds * SampleRate));
            int n = d.Length - x;
            var o = new float[n];
            Array.Copy(d, o, n);
            for (int i = 0; i < x; i++)
            {
                float t = i / (float)x;
                o[i] = d[i] * t + d[n + i] * (1f - t);
            }
            return o;
        }

        // ------------------------------------------------------------------ building blocks

        /// <summary>Bell / chime: inharmonic partials with exponential decay.</summary>
        public static float[] Bell(float freq, float seconds, float decay = 4f, float brightness = 1f)
        {
            var d = Buffer(seconds);
            float[] ratios = { 1f, 2.0f, 2.76f, 4.07f, 5.4f };
            float[] amps = { 1f, 0.45f, 0.35f * brightness, 0.18f * brightness, 0.1f * brightness };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float s = 0f;
                for (int p = 0; p < ratios.Length; p++)
                    s += amps[p] * Mathf.Sin(TwoPi * freq * ratios[p] * t) * Mathf.Exp(-t * decay * (1f + p * 0.6f));
                d[i] = s;
            }
            FadeEdges(d);
            Normalize(d, 0.8f);
            return d;
        }

        public static float[] Arpeggio(float[] freqs, float step, float tail, float decay = 5f)
        {
            float total = step * (freqs.Length - 1) + tail;
            var d = Buffer(total);
            for (int n = 0; n < freqs.Length; n++)
            {
                var b = Bell(freqs[n], tail, decay);
                int off = (int)(n * step * SampleRate);
                for (int i = 0; i < b.Length && off + i < d.Length; i++) d[off + i] += b[i];
            }
            Normalize(d, 0.85f);
            return d;
        }

        public static float[] Tick(float freq = 2200f, float seconds = 0.05f)
        {
            var d = Buffer(seconds);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                d[i] = Mathf.Sin(TwoPi * freq * t) * Mathf.Exp(-t * 90f);
            }
            Normalize(d, 0.6f);
            return d;
        }

        /// <summary>Low drum thud with a pitch drop (wrong answer).</summary>
        public static float[] Thud(float freq = 90f, float seconds = 0.45f, int seed = 1)
        {
            var d = Buffer(seconds);
            var rng = new System.Random(seed);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float f = freq * (1f + 1.5f * Mathf.Exp(-t * 30f));
                phase += TwoPi * f / SampleRate;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 60f) * 0.3f;
                d[i] = (Mathf.Sin(phase) + noise) * Mathf.Exp(-t * 9f);
            }
            FadeEdges(d, 0.001f, 0.05f);
            Normalize(d, 0.9f);
            return d;
        }

        /// <summary>Filtered noise sweep (portal whoosh, teleport).</summary>
        public static float[] Whoosh(float seconds, float fromCut, float toCut, int seed = 2, float attack = 0.35f)
        {
            var d = Buffer(seconds);
            var rng = new System.Random(seed);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float u = i / (float)d.Length;
                float cut = Mathf.Lerp(fromCut, toCut, u);
                float a = 1f - Mathf.Exp(-TwoPi * cut / SampleRate);
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp1 += a * (n - lp1);
                lp2 += a * (lp1 - lp2);
                float env = u < attack ? u / attack : Mathf.Pow(1f - (u - attack) / (1f - attack), 1.6f);
                d[i] = lp2 * env;
            }
            Normalize(d, 0.8f);
            return d;
        }

        /// <summary>Brown-ish noise through a low-pass (rumble, water bed).</summary>
        public static float[] Rumble(float seconds, float cutoff, int seed = 3, float lfoHz = 0.15f)
        {
            var d = Buffer(seconds);
            var rng = new System.Random(seed);
            float brown = 0f, lp = 0f;
            float a = 1f - Mathf.Exp(-TwoPi * cutoff / SampleRate);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                brown = Mathf.Clamp(brown + ((float)rng.NextDouble() * 2f - 1f) * 0.02f, -1f, 1f) * 0.999f;
                lp += a * (brown - lp);
                d[i] = lp * (0.75f + 0.25f * Mathf.Sin(TwoPi * lfoHz * t));
            }
            Normalize(d, 0.8f);
            return d;
        }

        /// <summary>Layered drone (portal hum). Frequencies are tuned so the loop stays in phase.</summary>
        public static float[] Hum(float seconds, float baseFreq)
        {
            var d = Buffer(seconds);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float wobble = 0.5f + 0.5f * Mathf.Sin(TwoPi * 0.5f * t);
                d[i] = Mathf.Sin(TwoPi * baseFreq * t) * 0.6f
                     + Mathf.Sin(TwoPi * baseFreq * 2f * t) * 0.25f * wobble
                     + Mathf.Sin(TwoPi * baseFreq * 3.01f * t) * 0.12f
                     + Mathf.Sin(TwoPi * baseFreq * 0.5f * t) * 0.3f;
            }
            Normalize(d, 0.7f);
            return d;
        }

        /// <summary>Random rising blips (bubbles).</summary>
        public static float[] Bubbles(float seconds, int count, int seed = 4)
        {
            var d = Buffer(seconds);
            var rng = new System.Random(seed);
            for (int b = 0; b < count; b++)
            {
                int start = rng.Next(0, Mathf.Max(1, d.Length - SampleRate / 8));
                float f0 = 300f + (float)rng.NextDouble() * 900f;
                float len = 0.03f + (float)rng.NextDouble() * 0.06f;
                float amp = 0.3f + (float)rng.NextDouble() * 0.7f;
                int n = (int)(len * SampleRate);
                float phase = 0f;
                for (int i = 0; i < n && start + i < d.Length; i++)
                {
                    float t = i / (float)SampleRate;
                    phase += TwoPi * f0 * (1f + t * 25f) / SampleRate;
                    d[start + i] += Mathf.Sin(phase) * Mathf.Exp(-t * 60f) * amp;
                }
            }
            Normalize(d, 0.6f);
            return d;
        }

        /// <summary>Wood creak: slow, jittery sawtooth through a resonant filter.</summary>
        public static float[] Creak(float seconds, int seed = 5)
        {
            var d = Buffer(seconds);
            var rng = new System.Random(seed);
            float phase = 0f, bp = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float u = i / (float)d.Length;
                float f = 38f + 22f * Mathf.Sin(u * Mathf.PI) + (float)rng.NextDouble() * 6f;
                phase = (phase + f / SampleRate) % 1f;
                float saw = phase * 2f - 1f;
                lp += 0.08f * (saw - lp);
                bp += 0.3f * (saw - lp - bp);
                float env = Mathf.Sin(u * Mathf.PI);
                d[i] = bp * env * env;
            }
            Normalize(d, 0.5f);
            return d;
        }

        /// <summary>Slow evolving pad on a Hijaz-flavoured drone (menu and underwater music).</summary>
        public static float[] Pad(float seconds, float root, int seed = 6)
        {
            var d = Buffer(seconds);
            // Root, fifth, octave drone + a slow melody over a Hijaz scale (1, b2, 3, 4, 5, b6, b7).
            float[] scale = { 1f, 1.0667f, 1.25f, 1.3333f, 1.5f, 1.6f, 1.7778f, 2f };
            var rng = new System.Random(seed);
            int notes = Mathf.Max(4, Mathf.RoundToInt(seconds / 2.2f));
            var melody = new float[notes];
            for (int n = 0; n < notes; n++) melody[n] = root * 2f * scale[rng.Next(scale.Length)];
            float noteLen = seconds / notes;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float drone = Mathf.Sin(TwoPi * root * t) * 0.5f
                            + Mathf.Sin(TwoPi * root * 1.5f * t) * 0.25f
                            + Mathf.Sin(TwoPi * root * 2f * t) * 0.18f * (0.6f + 0.4f * Mathf.Sin(TwoPi * 0.07f * t));
                int ni = Mathf.Min(notes - 1, (int)(t / noteLen));
                float nt = t - ni * noteLen;
                float env = Mathf.Clamp01(nt / 0.6f) * Mathf.Exp(-nt * 0.9f);
                float mel = Mathf.Sin(TwoPi * melody[ni] * t + 0.3f * Mathf.Sin(TwoPi * 5f * t)) * env * 0.3f;
                d[i] = drone + mel;
            }
            Normalize(d, 0.6f);
            return d;
        }

        /// <summary>Soft vowel-like murmur used when no recorded voice line exists.</summary>
        public static float[] Murmur(float seconds, int seed = 7)
        {
            var d = Buffer(seconds);
            var rng = new System.Random(seed);
            float phase = 0f, lp = 0f;
            float syll = 0.18f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                int s = (int)(t / syll);
                float st = t - s * syll;
                float f = 120f + ((s * 7919 + seed) % 5) * 9f;
                phase += TwoPi * f / SampleRate;
                float src = Mathf.Sin(phase) + 0.5f * Mathf.Sin(phase * 2f) + 0.25f * Mathf.Sin(phase * 3f);
                lp += 0.12f * (src - lp);
                float env = Mathf.Sin(Mathf.Clamp01(st / syll) * Mathf.PI);
                d[i] = lp * env * (0.6f + 0.4f * (float)rng.NextDouble() * 0.1f);
            }
            FadeEdges(d, 0.02f, 0.05f);
            Normalize(d, 0.35f);
            return d;
        }

        /// <summary>Frame drum (tabl / mirwas style): a pitched membrane thump plus a dry slap.</summary>
        public static float[] FrameDrum(float seconds, int seed, float pitch = 1f)
        {
            var d = Buffer(seconds);
            var rng = new System.Random(seed);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float f = 105f * pitch * (1f + 0.6f * Mathf.Exp(-t * 40f));
                phase += TwoPi * f / SampleRate;
                float body = Mathf.Sin(phase) * Mathf.Exp(-t * 11f) + 0.3f * Mathf.Sin(phase * 2.3f) * Mathf.Exp(-t * 18f);
                lp += 0.35f * (((float)rng.NextDouble() * 2f - 1f) - lp);
                float slap = lp * Mathf.Exp(-t * 70f) * 0.7f;
                d[i] = body + slap;
            }
            FadeEdges(d, 0.001f, 0.05f);
            Normalize(d, 0.9f);
            return d;
        }

        /// <summary>A short clap: a burst of band-limited noise.</summary>
        public static float[] Clap(int seed)
        {
            var d = Buffer(0.18f);
            var rng = new System.Random(seed);
            float lp = 0f, hp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SampleRate;
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp += 0.5f * (n - lp);
                hp = lp - hp * 0.2f;
                float env = Mathf.Exp(-t * 35f) * (1f + 0.6f * Mathf.Exp(-((t - 0.012f) * (t - 0.012f)) * 40000f));
                d[i] = hp * env;
            }
            Normalize(d, 0.8f);
            return d;
        }

        /// <summary>
        /// Loop in the spirit of a pearling work song (nahma / fann al-bahr): a low drone, frame drum
        /// on the main beats and crew hand-claps on the off-beats.
        /// </summary>
        public static float[] Nahma(float seconds, float bpm, int seed)
        {
            var d = Pad(seconds, 98f, seed);
            for (int i = 0; i < d.Length; i++) d[i] *= 0.45f;
            float beat = 60f / bpm;
            var drumLow = FrameDrum(0.6f, seed + 1, 0.85f);
            var drumHigh = FrameDrum(0.4f, seed + 2, 1.5f);
            var clap = Clap(seed + 3);
            int beats = Mathf.FloorToInt(seconds / beat);
            for (int b = 0; b < beats; b++)
            {
                int at = (int)(b * beat * SampleRate);
                var hit = b % 4 == 0 ? drumLow : b % 2 == 0 ? drumHigh : null;
                if (hit != null) for (int i = 0; i < hit.Length && at + i < d.Length; i++) d[at + i] += hit[i] * 0.8f;
                if (b % 2 == 1)
                {
                    int c = at + (int)(beat * 0.5f * SampleRate);
                    for (int i = 0; i < clap.Length && c + i < d.Length; i++) d[c + i] += clap[i] * 0.55f;
                    for (int i = 0; i < clap.Length && at + i < d.Length; i++) d[at + i] += clap[i] * 0.4f;
                }
            }
            Normalize(d, 0.85f);
            return d;
        }

        public static float[] Mix(params float[][] layers)
        {
            int n = 0;
            foreach (var l in layers) n = Mathf.Max(n, l.Length);
            var d = new float[n];
            foreach (var l in layers)
                for (int i = 0; i < l.Length; i++) d[i] += l[i];
            Normalize(d, 0.85f);
            return d;
        }
    }
}
