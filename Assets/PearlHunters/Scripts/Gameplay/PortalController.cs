using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters
{
    /// <summary>
    /// The floor portal. Dim and slowly swirling while closed; when the puzzle is solved it opens with
    /// a rumble, a whoosh and a burst of particles. Walking into it (or pointing and pulling the trigger
    /// in seated mode) starts the dive.
    /// </summary>
    public class PortalController : MonoBehaviour
    {
        public static PortalController Instance { get; private set; }

        public Transform swirl;
        public Transform ring;
        public GlowVisual glow;
        public ParticleSystem idleParticles;
        public ParticleSystem openBurst;
        public Light portalLight;
        public XRSimpleInteractable seatedInteractable;
        public float enterRadius = 0.55f;
        public float closedSpin = 25f;
        public float openSpin = 140f;

        public bool IsOpen { get; private set; }

        AudioSource hum;
        float spin;
        float openBlend;
        bool entering;

        void Awake()
        {
            Instance = this;
            spin = closedSpin;
            if (seatedInteractable != null) seatedInteractable.activated.AddListener(_ => TryEnter());
            if (seatedInteractable != null) seatedInteractable.selectEntered.AddListener(_ => TryEnter());
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            hum = AudioService.AttachLoop(gameObject, Sfx.PortalHumLoop, 0.35f, 0.6f, 9f);
            if (GameManager.Instance != null) GameManager.Instance.StateChanged += OnState;
            ApplyOpen(0f);
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on && hum != null && !hum.isPlaying) hum.Play();
        }

        public void PlaceAt(Vector3 floorPos, Vector3 lookFrom)
        {
            transform.position = floorPos;
            var to = lookFrom - floorPos; to.y = 0;
            if (to.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(to);
        }

        void OnState(GameState from, GameState to)
        {
            if (to == GameState.PortalOpen) { if (isActiveAndEnabled) StartCoroutine(Open()); else { IsOpen = true; ApplyOpen(1f); } }
            else if (to == GameState.Menu || to == GameState.Scan || to == GameState.Riddle)
            {
                IsOpen = false;
                entering = false;
                ApplyOpen(0f);
            }
        }

        IEnumerator Open()
        {
            IsOpen = true;
            entering = false;
            AudioService.PlayAt(Sfx.PortalOpen, transform.position);
            HapticsService.Play(HapticPattern.PortalOpen);
            if (openBurst != null) openBurst.Play();
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.6f)
            {
                ApplyOpen(Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            ApplyOpen(1f);
            if (GameManager.Instance != null && GameManager.Instance.Settings.seatedMode) Narrator.Say("portal_seated");
        }

        void ApplyOpen(float k)
        {
            openBlend = k;
            spin = Mathf.Lerp(closedSpin, openSpin, k);
            if (swirl != null) swirl.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, k);
            if (glow != null) glow.SetIntensity(Mathf.Lerp(0.15f, 1f, k));
            if (portalLight != null) portalLight.intensity = Mathf.Lerp(0.2f, 2.2f, k);
            if (hum != null)
            {
                AudioService.SetLoopVolume(hum, Mathf.Lerp(0.3f, 0.85f, k));
                hum.pitch = Mathf.Lerp(0.85f, 1.1f, k);
            }
            if (idleParticles != null)
            {
                var em = idleParticles.emission;
                em.rateOverTime = Mathf.Lerp(6f, 40f, k);
            }
            if (seatedInteractable != null) seatedInteractable.enabled = k > 0.99f;
        }

        /// <summary>Short flare that points the player back to the portal (used by the Pearl Map).</summary>
        public void Ping()
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(PingRoutine());
        }

        IEnumerator PingRoutine()
        {
            AudioService.PlayAt(Sfx.Sparkle, transform.position, 0.7f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.8f)
            {
                if (glow != null) glow.SetIntensity(Mathf.Lerp(1f, IsOpen ? 1f : 0.15f, t));
                yield return null;
            }
        }

        void Update()
        {
            if (swirl != null) swirl.Rotate(Vector3.up, spin * Time.deltaTime, Space.Self);
            if (ring != null) ring.Rotate(Vector3.up, -spin * 0.2f * Time.deltaTime, Space.Self);

            if (!IsOpen || entering || openBlend < 0.95f) return;
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            var d = rig.HeadPosition - transform.position; d.y = 0;
            if (d.magnitude < enterRadius) TryEnter();
        }

        public void TryEnter()
        {
            if (!IsOpen || entering) return;
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.PortalOpen) return;
            entering = true;
            SceneFlow.Instance?.EnterUnderwater();
        }
    }
}
