using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Hot/cold proximity hint (spec 2.1), kept subtle so the hunt is a real search:
    /// controller vibration as the hand closes in, plus a quiet chime heard only from very close.
    /// The clue itself stays dark (no glow, no halo) until the player picks it up.
    /// </summary>
    [RequireComponent(typeof(ClueItem))]
    public class HotColdHint : MonoBehaviour
    {
        public float radius = 1.5f;              // haptics start here
        public float chimeRadius = 0.8f;         // the chime is silent beyond this
        public float nearChimeVolume = 0.6f;
        public float duckWhileSpeaking = 0.15f;  // chime level while Bu Saeed talks
        public Vector2 pitchRange = new Vector2(0.8f, 1.7f);
        public Vector2 pulseInterval = new Vector2(1.0f, 0.12f);
        public Vector2 pulseAmplitude = new Vector2(0.08f, 0.85f);

        /// <summary>0 = cold (outside radius), 1 = touching.</summary>
        public float Heat { get; private set; }

        ClueItem clue;
        GlowVisual glow;
        AudioSource chime;
        float nextPulse;

        void Awake()
        {
            clue = GetComponent<ClueItem>();
            glow = GetComponent<GlowVisual>();
        }

        void Start()
        {
            chime = AudioService.AttachLoop(gameObject, Sfx.ClueChimeLoop, 0f, 0.15f, 1.2f);
            chime.rolloffMode = AudioRolloffMode.Linear;   // truly silent past maxDistance
            chime.time = Random.Range(0f, chime.clip.length * 0.9f);
        }

        bool Searching
        {
            get
            {
                var gm = GameManager.Instance;
                if (gm == null || gm.IsPaused) return false;
                bool huntPhase = gm.State == GameState.Hunt || gm.State == GameState.Riddle;
                return huntPhase && !clue.Discovered;
            }
        }

        public static float HeatFor(float distance, float radius) =>
            radius <= 0f ? 0f : Mathf.Clamp01(1f - distance / radius);

        /// <summary>Chime level: silent outside <paramref name="chimeRadius"/>, ducked while the guide speaks.</summary>
        public static float ChimeVolume(float distance, float chimeRadius, float nearVolume, bool guideSpeaking, float duck)
        {
            float h = HeatFor(distance, chimeRadius);
            float v = nearVolume * h * h;
            return guideSpeaking ? v * duck : v;
        }

        void Update()
        {
            // Findables stay dark until they are in the player's hand.
            if (glow != null)
            {
                glow.lit = clue.Discovered;
                if (clue.Discovered) glow.SetIntensity(0.35f);
            }

            var rig = PlayerRig.Instance;
            if (!Searching || rig == null)
            {
                AudioService.SetLoopVolume(chime, 0f);
                Heat = 0f;
                return;
            }

            float d = rig.ClosestDistance(transform.position);
            Heat = HeatFor(d, radius);
            float eased = Heat * Heat * (3f - 2f * Heat);

            bool speaking = Narrator.Instance != null && Narrator.Instance.IsSpeaking;
            AudioService.SetLoopVolume(chime, ChimeVolume(d, chimeRadius, nearChimeVolume, speaking, duckWhileSpeaking));
            if (chime != null) chime.pitch = Mathf.Lerp(pitchRange.x, pitchRange.y, eased);

            // Haptics: faster and stronger pulses as heat rises, on the nearer hand.
            if (Heat > 0f && Time.time >= nextPulse)
            {
                HapticsService.Pulse(rig.NearestHand(transform.position), Mathf.Lerp(pulseAmplitude.x, pulseAmplitude.y, eased), 0.05f);
                nextPulse = Time.time + Mathf.Lerp(pulseInterval.x, pulseInterval.y, eased);
            }
        }
    }
}
