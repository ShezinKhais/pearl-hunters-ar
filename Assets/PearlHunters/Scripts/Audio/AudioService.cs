using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Pooled one-shot playback plus managed 3D loops. Applies the player's volume settings per bus.
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        public static AudioService Instance { get; private set; }

        [SerializeField] int poolSize = 16;

        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly List<(AudioSource src, AudioBus bus, float baseVolume)> managed = new List<(AudioSource, AudioBus, float)>();
        int next;
        AudioSource music;
        float duck = 1f;   // effect/ambient loops dip while Bu Saeed is speaking

        /// <summary>Level that effect and ambient loops drop to while the guide speaks.</summary>
        public const float SpeechDuck = 0.35f;
        static float Duck => Instance != null ? Instance.duck : 1f;
        static float DuckFor(AudioBus bus) => bus == AudioBus.Sfx ? Duck : 1f;
        Sfx? currentMusic;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("OneShot_" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                Configure3D(s, 0.5f, 12f);
                pool.Add(s);
            }
            var m = new GameObject("Music");
            m.transform.SetParent(transform, false);
            music = m.AddComponent<AudioSource>();
            music.loop = true;
            music.spatialBlend = 0f;
            music.playOnAwake = false;
        }

        void Start()
        {
            SfxLibrary.Warmup();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SettingsChanged += ApplyVolumes;
                GameManager.Instance.PauseChanged += OnPause;
            }
            ApplyVolumes();
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SettingsChanged -= ApplyVolumes;
                GameManager.Instance.PauseChanged -= OnPause;
            }
            if (Instance == this) Instance = null;
        }

        static void Configure3D(AudioSource s, float minDist, float maxDist)
        {
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = minDist;
            s.maxDistance = maxDist;
            s.dopplerLevel = 0f;
            s.spread = 30f;
        }

        public static float BusVolume(AudioBus bus)
        {
            var st = GameManager.Instance != null ? GameManager.Instance.Settings : new SettingsData();
            return bus switch
            {
                AudioBus.Music => st.musicVolume,
                AudioBus.Voice => st.voiceVolume,
                _ => st.sfxVolume
            };
        }

        void ApplyVolumes()
        {
            var st = GameManager.Instance != null ? GameManager.Instance.Settings : new SettingsData();
            AudioListener.volume = st.masterVolume;
            for (int i = managed.Count - 1; i >= 0; i--)
            {
                var m = managed[i];
                if (m.src == null) { managed.RemoveAt(i); continue; }
                m.src.volume = m.baseVolume * BusVolume(m.bus) * DuckFor(m.bus);
            }
            if (music != null) music.volume = 0.6f * BusVolume(AudioBus.Music) * Mathf.Lerp(1f, 0.6f, (1f - duck) / (1f - SpeechDuck));
        }

        void Update()
        {
            bool speaking = Narrator.Instance != null && Narrator.Instance.IsSpeaking;
            float target = speaking ? SpeechDuck : 1f;
            if (Mathf.Approximately(duck, target)) return;
            duck = Mathf.MoveTowards(duck, target, Time.unscaledDeltaTime * (speaking ? 3f : 1.2f));   // dip fast, recover gently
            ApplyVolumes();
        }

        void OnPause(bool paused)
        {
            for (int i = managed.Count - 1; i >= 0; i--)
            {
                var m = managed[i];
                if (m.src == null) continue;
                if (paused) m.src.Pause(); else m.src.UnPause();
            }
        }

        // ------------------------------------------------------------------ one-shots

        public static void Play2D(Sfx s, float volume = 1f, float pitch = 1f) =>
            Instance?.PlayInternal(s, Vector3.zero, volume, pitch, false);

        public static void PlayAt(Sfx s, Vector3 position, float volume = 1f, float pitch = 1f) =>
            Instance?.PlayInternal(s, position, volume, pitch, true);

        public static void PlayClipAt(AudioClip clip, Vector3 position, AudioBus bus, float volume = 1f)
        {
            if (Instance == null || clip == null) return;
            var src = Instance.NextSource();
            src.transform.position = position;
            src.spatialBlend = 1f;
            src.pitch = 1f;
            src.PlayOneShot(clip, volume * BusVolume(bus));
        }

        AudioSource NextSource()
        {
            var s = pool[next];
            next = (next + 1) % pool.Count;
            return s;
        }

        void PlayInternal(Sfx s, Vector3 pos, float volume, float pitch, bool spatial)
        {
            var src = NextSource();
            src.transform.position = spatial ? pos : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            src.spatialBlend = spatial ? 1f : 0f;
            src.pitch = pitch;
            var bus = SfxLibrary.BusOf(s);
            src.PlayOneShot(SfxLibrary.Get(s), volume * BusVolume(bus) * (spatial ? DuckFor(bus) : 1f));
        }

        // ------------------------------------------------------------------ loops

        /// <summary>Attaches a managed looping 3D source to <paramref name="host"/>.</summary>
        public static AudioSource AttachLoop(GameObject host, Sfx s, float volume, float minDist = 0.5f, float maxDist = 10f, bool play = true)
        {
            var src = host.AddComponent<AudioSource>();
            src.clip = SfxLibrary.Get(s);
            src.loop = true;
            src.playOnAwake = false;
            Configure3D(src, minDist, maxDist);
            var bus = SfxLibrary.BusOf(s);
            src.volume = volume * BusVolume(bus);
            if (Instance != null) Instance.managed.Add((src, bus, volume));
            if (play) src.Play();
            return src;
        }

        /// <summary>Changes a managed loop's base volume (keeps the bus multiplier).</summary>
        public static void SetLoopVolume(AudioSource src, float baseVolume)
        {
            if (src == null) return;
            if (Instance != null)
            {
                for (int i = 0; i < Instance.managed.Count; i++)
                {
                    if (Instance.managed[i].src != src) continue;
                    var m = Instance.managed[i];
                    Instance.managed[i] = (m.src, m.bus, baseVolume);
                    src.volume = baseVolume * BusVolume(m.bus) * DuckFor(m.bus);
                    return;
                }
            }
            src.volume = baseVolume;
        }

        public static void PlayMusic(Sfx loop)
        {
            if (Instance == null || Instance.currentMusic == loop) return;
            Instance.currentMusic = loop;
            Instance.music.clip = SfxLibrary.Get(loop);
            Instance.music.volume = 0.6f * BusVolume(AudioBus.Music);
            Instance.music.Play();
        }

        public static void StopMusic()
        {
            if (Instance == null) return;
            Instance.currentMusic = null;
            Instance.music.Stop();
        }
    }
}
