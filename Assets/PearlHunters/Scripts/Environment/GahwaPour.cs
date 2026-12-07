using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Majlis hospitality: pick up the dallah and tilt its spout over any finjan to pour gahwa (on the tray, on
    /// the low table, or one held in the other hand). A stream pours from the spout and the cup beneath fills.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class GahwaPour : MonoBehaviour
    {
        public Transform spout;
        public ParticleSystem stream;
        public float pourTilt = 55f;
        public float reach = 0.09f;          // horizontal distance from spout to cup rim that still lands in the cup
        public float fillSeconds = 1.6f;

        XRGrabInteractable grab;
        bool offered, poured;
        AudioSource pourLoop;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            grab.trackScale = false;
            // it waits on the tray until first picked up; after that, let go and it falls, lands and can tip over
            grab.selectExited.AddListener(_ =>
            {
                var rb = GetComponent<Rigidbody>();
                if (rb != null) { rb.isKinematic = false; rb.useGravity = true; }
            });
            grab.selectEntered.AddListener(_ =>
            {
                if (offered) return;
                offered = true;
                Narrator.Aside("gahwa_offer");
            });
        }

        void Start()
        {
            pourLoop = AudioService.AttachLoop(gameObject, Sfx.BubblesLoop, 0f, 0.3f, 4f);
            pourLoop.pitch = 1.6f;
        }

        /// <summary>The cup the stream lands in: the nearest one under the spout, below it, still able to take more.</summary>
        public static FinjanCup CupUnder(Vector3 spoutPos, float reach)
        {
            FinjanCup best = null;
            float bestD = reach;
            foreach (var c in FinjanCup.All)
            {
                if (c == null || !c.CanTakePour) continue;
                var rim = c.Rim;
                if (rim.y > spoutPos.y) continue;
                var d = spoutPos - rim; d.y = 0;
                if (d.magnitude < bestD) { bestD = d.magnitude; best = c; }
            }
            return best;
        }

        void Update()
        {
            bool tilted = grab.isSelected && Vector3.Angle(transform.up, Vector3.up) > pourTilt;
            if (stream != null)
            {
                if (tilted && !stream.isPlaying) stream.Play();
                if (!tilted && stream.isPlaying) stream.Stop();
            }
            AudioService.SetLoopVolume(pourLoop, tilted ? 0.5f : 0f);
            if (!tilted || spout == null) return;
            var cup = CupUnder(spout.position, reach);
            if (cup == null) return;
            cup.AddFill(Time.deltaTime / fillSeconds);
            if (cup.Fill >= 1f && !poured)
            {
                poured = true;
                GameManager.Instance?.UnlockFact("gahwa");
                HapticsService.Play(HapticPattern.Combine);
                AudioService.PlayAt(Sfx.Sparkle, cup.Rim, 0.6f);
                Narrator.Aside("gahwa_poured");
            }
        }

        /// <summary>Debug / tests: fill the first cup immediately.</summary>
        /// <summary>A new run: pouring and offering count again.</summary>
        public void ResetRun() { offered = false; poured = false; }

        public void DebugPour()
        {
            if (FinjanCup.All.Count == 0) return;
            FinjanCup.All[0].AddFill(1f);
            if (poured) return;
            poured = true;
            GameManager.Instance?.UnlockFact("gahwa");
            Narrator.Aside("gahwa_poured");
        }
    }
}
