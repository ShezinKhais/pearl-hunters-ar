using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Body language that follows what Bu Saeed is saying. Each line is split into sentences; each sentence gets a
    /// mood from its words (sad memory, excitement, instruction/pointing, question, short agreement, plain telling),
    /// and he moves into a matching motion-captured gesture. He changes gesture at the pauses in his voice, where a
    /// speaker naturally does, and his motion quickens a little on loud, stressed words. Quiet, he breathes and listens.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class GuideGestures : MonoBehaviour
    {
        public const string Idle = "idle", Neutral = "neutral", Sad = "sad", Excited = "excited", Point = "point",
            Question = "question", Nod = "nod", Laugh = "laugh";

        [Tooltip("Animator state names, one per clip.")] public string[] states;
        [Tooltip("Clip length in seconds for each state.")] public float[] lengths;
        [Tooltip("Mood each state expresses.")] public string[] moods;
        public float fade = 0.45f;
        [Tooltip("Silence this long inside a line counts as a sentence break.")] public float pauseSeconds = 0.22f;
        [Tooltip("A gap between lines shorter than this keeps him in talking mode.")] public float talkHold = 0.9f;

        Animator anim;
        float lastSpoke = -10f;
        string lineId;
        string[] sentences = new string[0];
        int sentence;
        float quietFor;
        bool inPause;
        int current = -1;
        string currentMood;
        float stateUntil;
        float loud;

        void Awake() { anim = GetComponent<Animator>(); }
        void OnEnable() { current = -1; currentMood = null; lineId = null; }

        public void SetSpeaking(bool on) { if (on) lastSpoke = Time.time; }

        void Update()
        {
            if (anim == null || anim.runtimeAnimatorController == null || states == null || states.Length == 0) return;
            bool talking = Time.time - lastSpoke < talkHold;
            string id = Narrator.CurrentLineId;

            if (id != null && id != lineId)
            {
                // a new line: read its sentences and gesture for the first one
                lineId = id;
                sentences = SplitSentences(StoryLines.Get(id));
                sentence = 0;
                inPause = false; quietFor = 0f;
                Play(MoodOf(sentences.Length > 0 ? sentences[0] : ""), force: true);
            }
            else if (id != null)
            {
                // pauses in the voice mark sentence breaks: the next sentence brings its own gesture
                if (Narrator.MouthOpen < 0.06f) quietFor += Time.deltaTime; else { if (inPause) OnPhrase(); quietFor = 0f; inPause = false; }
                if (quietFor > pauseSeconds) inPause = true;
                if (Time.time > stateUntil) Play(currentMood ?? Neutral, force: true);   // long sentence: refresh within the mood
            }
            else if (!talking)
            {
                lineId = null;
                if (currentMood != Idle || Time.time > stateUntil) Play(Idle, force: currentMood == Idle);
            }

            // stressed, loud words carry a little more energy
            loud = Mathf.Lerp(loud, talking ? Narrator.MouthOpen : 0f, 1f - Mathf.Exp(-Time.deltaTime * 6f));
            anim.speed = talking ? Mathf.Lerp(0.9f, 1.18f, loud) : 1f;
        }

        void OnPhrase()
        {
            if (sentence + 1 >= sentences.Length) return;
            sentence++;
            var mood = MoodOf(sentences[sentence]);
            // same mood, still mid-gesture: keep going rather than twitching to a new take
            if (mood == currentMood && Time.time < stateUntil - 1.5f) return;
            Play(mood, force: true);
        }

        void Play(string mood, bool force)
        {
            var pool = new List<int>();
            for (int i = 0; i < states.Length; i++) if (moods != null && i < moods.Length && moods[i] == mood) pool.Add(i);
            if (pool.Count == 0 && mood != Idle) for (int i = 0; i < states.Length; i++) if (moods[i] == Neutral) pool.Add(i);
            if (pool.Count == 0) return;
            if (!force && mood == currentMood) return;
            if (pool.Count > 1) pool.Remove(current);   // never the same take twice in a row
            int pick = pool[Random.Range(0, pool.Count)];
            float len = lengths != null && pick < lengths.Length ? lengths[pick] : 4f;
            float start = len > 12f ? Random.Range(0f, len - 10f) : 0f;   // long mocap takes: start somewhere fresh
            anim.CrossFadeInFixedTime(states[pick], fade, 0, start);
            current = pick; currentMood = mood;
            stateUntil = Time.time + Mathf.Min(len - start - fade, mood == Idle ? Random.Range(6f, 12f) : Random.Range(5f, 8f));
        }

        // ------------------------------------------------------------ reading the words (pure, tested)

        public static string[] SplitSentences(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new string[0];
            var parts = Regex.Split(text.Trim(), @"(?<=[\.\!\?])\s+");
            var list = new List<string>();
            foreach (var p in parts) if (!string.IsNullOrWhiteSpace(p)) list.Add(p.Trim());
            return list.ToArray();
        }

        static readonly Regex SadWords = new Regex(@"\b(storm|sank|sink|lost|lose|never|drown\w*|died|death|dead|waited|gone|grief|sorrow|alone|miss\w*|tears?|wept|mourn\w*|years|old|hard|pain|cold|dark|danger\w*|afraid|fear)\b", RegexOptions.IgnoreCase);
        static readonly Regex HappyWords = new Regex(@"\b(found|shines?|safe|well done|wonderful|beautiful|yes|mashallah|alhamdulillah|home|finest|treasure|together|proud|perfect|good|excellent|bravo|shabash)\b", RegexOptions.IgnoreCase);
        static readonly Regex PointWords = new Regex(@"^(look|see|step|pour|find|come|take|raise|pick|place|put|hold|open|go|tilt|bring|grab|turn|follow|lift|touch|press|use|walk|climb|pull|give|listen|watch|try|drink|sit|wear|dive|swim)\b|\b(there|here|this one|that one|over there|in front|behind you|at your feet|on the)\b", RegexOptions.IgnoreCase);
        static readonly Regex Agree = new Regex(@"^(yes|good|right|aywa|na'am|tayyib|zain|ah|aah|hmm|well|so)\b[\s\S]{0,18}$", RegexOptions.IgnoreCase);

        /// <summary>The mood a sentence is said with, from its words and punctuation.</summary>
        public static string MoodOf(string sentence)
        {
            if (string.IsNullOrWhiteSpace(sentence)) return Neutral;
            var s = sentence.Trim();
            if (Regex.IsMatch(s, @"\b(ha ?ha|heh|laugh\w*)\b", RegexOptions.IgnoreCase)) return Laugh;
            if (s.EndsWith("?") || s.StartsWith("Not quite", System.StringComparison.OrdinalIgnoreCase)) return Question;
            if (Agree.IsMatch(s)) return Nod;
            int sad = SadWords.Matches(s).Count, happy = HappyWords.Matches(s).Count;
            if (s.EndsWith("!")) return sad > happy ? Sad : Excited;
            if (sad > 0 && sad >= happy) return Sad;          // a memory of loss outweighs the odd bright word
            if (PointWords.IsMatch(s)) return Point;
            if (happy > 0) return Excited;
            return Neutral;
        }
    }
}
