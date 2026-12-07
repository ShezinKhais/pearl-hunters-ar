using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters
{
    /// <summary>
    /// The pearl chest on the seabed. Touch the key to the lock (or point the key at the chest and pull
    /// the trigger) to open it: the lock turns, the lid swings open, light bursts out and the pearl rises.
    /// </summary>
    public class PearlChest : MonoBehaviour
    {
        public static PearlChest Instance { get; private set; }

        public Transform lid;
        public Transform lockPoint;
        public Transform pearl;
        public Light burstLight;
        public ParticleSystem burstParticles;
        public GlowVisual chestGlow;
        public GlowVisual pearlGlow;
        public float lidOpenAngle = 105f;
        public float unlockRange = 1.6f;
        public float touchRange = 0.28f;

        public bool Opened { get; private set; }

        void Awake()
        {
            Instance = this;
            if (pearl != null) pearl.gameObject.SetActive(false);
            if (burstLight != null) burstLight.intensity = 0f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (Opened) return;
            var key = ClueItem.Find(ClueType.Key);
            if (key == null || !key.IsHeld || lockPoint == null) return;
            if ((key.transform.position - lockPoint.position).magnitude < touchRange) TryUnlockWith(key);
            if (chestGlow != null)
                chestGlow.SetIntensity(Mathf.Clamp01(1f - (key.transform.position - lockPoint.position).magnitude / 3f));
        }

        public bool TryUnlockWith(ClueItem key)
        {
            if (Opened || key == null || key.type != ClueType.Key) return false;
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Underwater) return false;
            var target = lockPoint != null ? lockPoint.position : transform.position;
            if ((key.transform.position - target).magnitude > unlockRange)
            {
                Narrator.Say("chest");
                return false;
            }
            StartCoroutine(Open(key));
            return true;
        }

        IEnumerator Open(ClueItem key)
        {
            Opened = true;
            var gm = GameManager.Instance;
            gm.SetState(GameState.Chest);

            // Consume the key into the lock.
            var mgr = key.Grab.interactionManager;
            if (key.Grab.isSelected && mgr != null) mgr.CancelInteractableSelection((IXRSelectInteractable)key.Grab);
            key.Grab.enabled = false;
            var rb = key.GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; }
            if (lockPoint != null)
            {
                var from = key.transform.position;
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
                {
                    key.transform.position = Vector3.Lerp(from, lockPoint.position, t);
                    key.transform.rotation = Quaternion.Slerp(key.transform.rotation, lockPoint.rotation, t);
                    yield return null;
                }
                // The key stays in the main scene (never parented here) so unloading this scene cannot destroy it.
                var baseRot = lockPoint.rotation;
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.4f)
                {
                    key.transform.rotation = baseRot * Quaternion.Euler(0, 0, 90f * t);
                    yield return null;
                }
            }
            AudioService.PlayAt(Sfx.ChestUnlock, transform.position);
            HapticsService.Play(HapticPattern.ChestOpen);
            yield return new WaitForSeconds(0.35f);

            AudioService.PlayAt(Sfx.ChestCreak, transform.position, 0.8f);
            AudioService.PlayAt(Sfx.ChestOpen, transform.position);
            AudioService.PlayAt(Sfx.CoinsSpill, transform.position + Vector3.up * 0.2f, 0.8f);
            if (burstParticles != null) burstParticles.Play();
            if (pearl != null) pearl.gameObject.SetActive(true);
            var pearlStart = pearl != null ? pearl.localPosition : Vector3.zero;

            for (float t = 0; t < 1f; t += Time.deltaTime / 1.6f)
            {
                float e = 1f - Mathf.Pow(1f - t, 3f);
                if (lid != null) lid.localRotation = Quaternion.Euler(lidOpenAngle * e, 0, 0);
                if (burstLight != null) burstLight.intensity = Mathf.Sin(t * Mathf.PI) * 6f + t * 0.5f;   // settles to a soft glow, not one that bleaches the gold
                if (pearl != null) pearl.localPosition = pearlStart + Vector3.up * 0.35f * e;
                if (pearlGlow != null) pearlGlow.SetIntensity(t);
                if (chestGlow != null) chestGlow.SetIntensity(0.35f);   // a warm glow; full strength bleached the gold trim white
                yield return null;
            }

            GameManager.Instance?.UnlockFact("marawah");
            Narrator.Say("chest_open", interrupt: true);
            // The run's score is settled here; the way home is story. Back to the seib's rope.
            yield return new WaitForSeconds(3.5f);
            Narrator.Say("ascent_tip");
            gm.SetState(GameState.Ascent);
        }
    }
}
