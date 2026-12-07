using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Queues the guide's lines, shows them as subtitles and plays them as spatial voice from the guide.
    /// Recorded lines are loaded from Resources/PearlHunters/Voice/&lt;lineId&gt;; if none exists, a soft
    /// murmur plays and the subtitle is always shown so nothing is lost.
    /// </summary>
    public class Narrator : MonoBehaviour
    {
        public static Narrator Instance { get; private set; }

        public static event Action<string, string> LineStarted;   // speaker, text
        public static event Action LineEnded;
        public static event Action<string> LineFinished;          // line id
        public static event Action<StoryChapter> ChapterStarted;

        /// <summary>Seconds a chapter card holds before the next line starts, so card and voice never overlap.</summary>
        public const float ChapterHold = 3.0f;
        const string ChapterPrefix = "#chapter:";
        const string ResumePrefix = "#resume:";

        /// <summary>
        /// Shows a chapter title card (story structure, GDD "deliver a complete story"). The card is queued like a
        /// line: it appears with its chime once Bu Saeed has finished speaking, and his next line waits for it.
        /// </summary>
        public static void Chapter(int number)
        {
            if (Instance == null) { ShowChapterNow(number); return; }
            Instance.Enqueue(ChapterPrefix + number, false);
        }

        static void ShowChapterNow(int number)
        {
            var c = StoryLines.Chapter(number);
            AudioService.Play2D(Sfx.FactUnlock, 0.5f, 0.8f);
            ChapterStarted?.Invoke(c);
        }

        /// <summary>True for queue entries that are chapter cards rather than spoken lines.</summary>
        public static bool IsChapterCard(string id) => id != null && id.StartsWith(ChapterPrefix);

        public string LastRiddleId { get; private set; } = "riddle_map";
        public bool IsSpeaking { get; private set; }

        /// <summary>The line being spoken right now (null between lines); the guide's gestures follow its words.</summary>
        public static string CurrentLineId { get; private set; }

        /// <summary>How far Bu Saeed's mouth should be open right now (0..1), from the loudness of his voice.</summary>
        public static float MouthOpen { get; private set; }
        float mouthEnv;
        readonly Dictionary<AudioClip, float[]> envelopes = new Dictionary<AudioClip, float[]>();
        const int EnvRate = 60;   // envelope frames per second

        /// <summary>Loudness envelope of a clip (0..1 per 1/60 s), normalised so each line's loud syllables open the
        /// jaw fully whatever the recording level. Built once per clip from its samples.</summary>
        public static float[] BuildEnvelope(float[] mono, int frequency)
        {
            int win = Mathf.Max(1, frequency / EnvRate);
            int n = Mathf.Max(1, mono.Length / win);
            var env = new float[n];
            for (int i = 0; i < n; i++)
            {
                double sum = 0;
                for (int j = i * win; j < (i + 1) * win && j < mono.Length; j++) sum += mono[j] * mono[j];
                env[i] = (float)System.Math.Sqrt(sum / win);
            }
            var sorted = (float[])env.Clone(); System.Array.Sort(sorted);
            float loud = Mathf.Max(1e-4f, sorted[(int)(sorted.Length * 0.9f)]);
            for (int i = 0; i < n; i++) env[i] = Mathf.Clamp01((env[i] / loud - 0.12f) / 0.88f);
            return env;
        }

        float[] EnvelopeFor(AudioClip clip)
        {
            if (envelopes.TryGetValue(clip, out var env)) return env;
            env = null;
            if (clip.loadState == AudioDataLoadState.Loaded && clip.samples > 0)
            {
                var data = new float[clip.samples * clip.channels];
                if (clip.GetData(data, 0))
                {
                    var mono = new float[clip.samples];
                    for (int i = 0; i < clip.samples; i++) mono[i] = data[i * clip.channels];
                    env = BuildEnvelope(mono, clip.frequency);
                }
            }
            envelopes[clip] = env;
            return env;
        }

        void LateUpdate()
        {
            float target = 0f;
            if (voice != null && voice.isPlaying && voice.clip != null)
            {
                var env = EnvelopeFor(voice.clip);
                if (env != null)
                {
                    int i = Mathf.Clamp((int)(voice.time * EnvRate), 0, env.Length - 1);
                    target = env[i] * 0.85f;
                }
                else target = 0.35f + 0.3f * Mathf.Sin(Time.time * 17f);   // no sample access: a plain talking rhythm
            }
            // open quickly on each syllable, close a little slower, like a real jaw
            float rate = target > mouthEnv ? 20f : 11f;
            mouthEnv = Mathf.MoveTowards(mouthEnv, target, rate * Time.deltaTime);
            MouthOpen = mouthEnv;
        }

        /// <summary>Nothing playing and nothing queued.</summary>
        public static bool Idle => Instance == null || (Instance.running == null && Instance.queue.Count == 0);

        readonly Queue<string> queue = new Queue<string>();
        Coroutine running;
        AudioSource voice;

        void Awake()
        {
            Instance = this;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.minDistance = 1f;
            voice.maxDistance = 15f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public static void Say(string id, bool interrupt = false)
        {
            if (Instance == null) { Debug.Log($"[Guide] {StoryLines.Get(id)}"); return; }
            Instance.Enqueue(id, interrupt);
        }

        /// <summary>
        /// A reaction to something the player just did (poured gahwa, opened the mandoos, saw a dugong). It cuts in at
        /// once, and then Bu Saeed goes back to what he was saying: "As I was saying..." and the interrupted line
        /// again from the start of the phrase he was in, followed by everything that was still queued. A reaction
        /// that cuts into another reaction simply replaces it.
        /// </summary>
        public static void Aside(string id)
        {
            if (Instance == null) { Debug.Log($"[Guide] {StoryLines.Get(id)}"); return; }
            Instance.Interject(id);
        }

        public static void Clear()
        {
            if (Instance == null) return;
            Instance.queue.Clear();
            Instance.StopCurrent();
        }

        public void ReplayRiddle() => Enqueue(LastRiddleId, true);

        void Enqueue(string id, bool interrupt)
        {
            if (id.StartsWith("riddle_")) LastRiddleId = id;
            if (interrupt)
            {
                queue.Clear();
                StopCurrent();
            }
            var prelude = IsChapterCard(id) ? null : StoryLines.ArabicPrelude(id);
            if (prelude != null) queue.Enqueue(prelude);
            queue.Enqueue(id);
            if (running == null) running = StartCoroutine(Run());
        }

        readonly HashSet<string> asides = new HashSet<string>();
        bool currentIsAside;
        int resumeCount;

        void Interject(string id)
        {
            var rest = new List<string>(queue);
            queue.Clear();
            string resume = null;
            string cur = CurrentLineId;
            if (IsSpeaking && cur != null && !currentIsAside && !StoryLines.IsArabic(cur))
            {
                float from = voice != null && voice.isPlaying && voice.clip != null ? PhraseStart(voice.clip, voice.time) : 0f;
                resume = ResumePrefix + from.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ":" + cur;
            }
            // a reaction cut into: drop it, but keep what it had queued (including the story line waiting to resume)
            StopCurrent();
            asides.Add(id);
            var prelude = StoryLines.ArabicPrelude(id);
            if (prelude != null) { asides.Add(prelude); queue.Enqueue(prelude); }
            queue.Enqueue(id);
            if (resume != null)
            {
                // "As I was saying..." first, unless he was cut off right at the start of the line
                if (!resume.StartsWith(ResumePrefix + "0.00:")) { string lead = (resumeCount++ % 2 == 0) ? "resume_1" : "resume_2"; asides.Add(lead); queue.Enqueue(lead); }
                queue.Enqueue(resume);
            }
            foreach (var r in rest) queue.Enqueue(r);
            running = StartCoroutine(Run());
        }

        /// <summary>Where the phrase being spoken at <paramref name="t"/> began: the end of the last pause (a fifth of a
        /// second of quiet) before it, from the clip's loudness envelope. Pure, so it can be tested.</summary>
        public static float PhraseStart(float[] env, float t, int rate = EnvRate)
        {
            if (env == null || env.Length == 0) return 0f;
            int i = Mathf.Clamp((int)(t * rate), 0, env.Length - 1);
            int quiet = 0, minI = Mathf.Max(0, i - rate * 8);
            for (int k = i; k >= minI; k--)
            {
                if (env[k] < 0.06f) { if (++quiet >= rate / 5) return (k + quiet) / (float)rate; }
                else quiet = 0;
            }
            return minI == 0 ? 0f : Mathf.Max(0f, t - 2f);
        }

        float PhraseStart(AudioClip clip, float t) => PhraseStart(EnvelopeFor(clip), t);

        void StopCurrent()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            if (voice != null) voice.Stop();
            if (IsSpeaking) { IsSpeaking = false; LineEnded?.Invoke(); }
        }

        /// <summary>Reading-time estimate used when no voice clip exists.</summary>
        public static float EstimateSeconds(string text)
        {
            if (string.IsNullOrEmpty(text)) return 1f;
            int words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
            return Mathf.Clamp(words * 0.36f + 0.8f, 2f, 12f);
        }

        IEnumerator Run()
        {
            while (queue.Count > 0)
            {
                while (GameManager.Instance != null && GameManager.Instance.IsPaused) yield return null;
                string id = queue.Dequeue();
                if (IsChapterCard(id))
                {
                    if (int.TryParse(id.Substring(ChapterPrefix.Length), out int n)) ShowChapterNow(n);
                    for (float h = 0f; h < ChapterHold; )
                    {
                        if (GameManager.Instance == null || !GameManager.Instance.IsPaused) h += Time.deltaTime;
                        yield return null;
                    }
                    continue;
                }
                float startAt = 0f;
                if (id.StartsWith(ResumePrefix))
                {
                    // "#resume:<seconds>:<line>" - pick the interrupted line back up where its phrase began
                    var parts = id.Substring(ResumePrefix.Length).Split(new[] { ':' }, 2);
                    float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out startAt);
                    id = parts[1];
                    currentIsAside = false;
                }
                else currentIsAside = asides.Contains(id);
                string text = StoryLines.Get(id);
                var st = GameManager.Instance != null ? GameManager.Instance.Settings : new SettingsData();

                var clip = Resources.Load<AudioClip>("PearlHunters/Voice/" + id);
                var guide = GuideSpirit.Instance;
                if (guide != null) { transform.position = guide.MouthPosition; guide.SetSpeaking(true); }

                bool arabic = StoryLines.IsArabic(id);
                if (arabic && clip == null) { if (guide != null) guide.SetSpeaking(false); continue; } // phrase not voiced yet
                float duration = arabic ? Mathf.Max(1.6f, clip.length + 0.35f) : EstimateSeconds(text);
                if (st.voiceGuide)
                {
                    voice.volume = AudioService.BusVolume(AudioBus.Voice);
                    if (clip != null)
                    {
                        voice.clip = clip;
                        startAt = Mathf.Clamp(startAt, 0f, Mathf.Max(0f, clip.length - 0.5f));
                        voice.time = startAt;
                        voice.Play();
                        if (!arabic) duration = Mathf.Max(duration * 0.6f, clip.length + 0.3f) - startAt;
                    }
                    else
                    {
                        voice.PlayOneShot(SfxLibrary.Get(Sfx.GuideMurmur), 0.5f * voice.volume);
                    }
                }

                // Subtitles are forced on if there is no audible voice for this line.
                // Arabic phrases always show their transliteration and meaning, so they teach as well as sound right.
                bool showSubs = st.subtitles || !st.voiceGuide || clip == null || arabic;
                IsSpeaking = true;
                CurrentLineId = id;
                LineStarted?.Invoke(StoryLines.Speaker, showSubs ? text : null);

                float t = 0f;
                while (t < duration)
                {
                    if (GameManager.Instance == null || !GameManager.Instance.IsPaused) t += Time.deltaTime;
                    if (guide != null) transform.position = guide.MouthPosition;
                    yield return null;
                }

                IsSpeaking = false;
                CurrentLineId = null;
                if (guide != null) guide.SetSpeaking(false);
                LineEnded?.Invoke();
                GameManager.Instance?.UnlockFact(StoryLines.FactForLine(id));
                LineFinished?.Invoke(id);
                yield return new WaitForSeconds(0.25f);
            }
            running = null;
        }
    }
}
