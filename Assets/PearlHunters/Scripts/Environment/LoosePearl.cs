using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// One of five pearls the crew lost on the seabed. It sits dark among the shells (no glow, so it takes
    /// a real search); reach out and touch it
    /// (or point and press grip) to collect it. Finding all five unlocks the fact about dana pearls.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class LoosePearl : MonoBehaviour
    {
        public const int Total = 5;
        public static int Collected { get; private set; }
        public static event Action<int> CollectedChanged;

        public GlowVisual glow;
        public ParticleSystem glint;
        public float touchRadius = 0.14f;

        bool taken;

        public static void ResetCount()
        {
            Collected = 0;
            CollectedChanged?.Invoke(0);
        }

        void Awake()
        {
            var si = GetComponent<XRSimpleInteractable>();
            si.selectEntered.AddListener(_ => Collect());
            si.hoverEntered.AddListener(_ => glow?.SetHover(true));
            si.hoverExited.AddListener(_ => glow?.SetHover(false));
        }

        void Start()
        {
            // Hidden findables stay dark until collected.
            if (glow != null) glow.lit = false;
            if (glint != null) { glint.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        }

        void Update()
        {
            if (taken) return;
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            foreach (var hand in new[] { rig.leftHand, rig.rightHand })
                if (hand != null && (hand.position - transform.position).magnitude < touchRadius) { Collect(); return; }
        }

        public void Collect()
        {
            if (taken) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Underwater && gm.State != GameState.Chest) return;
            taken = true;
            if (glow != null) { glow.lit = true; glow.SetIntensity(1f); }
            Collected++;
            CollectedChanged?.Invoke(Collected);
            AudioService.PlayAt(Sfx.StarPop, transform.position, 0.9f, 1f + Collected * 0.08f);
            HapticsService.Play(HapticPattern.FactUnlock);
            if (Collected == 1) Narrator.Aside("pearl_loose");
            if (Collected == Total)
            {
                gm?.UnlockFact("dana");
                Narrator.Aside("pearls_all");
            }
            StartCoroutine(FlyToWrist());
        }

        IEnumerator FlyToWrist()
        {
            var rig = PlayerRig.Instance;
            var from = transform.position;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f)
            {
                var to = rig != null && rig.leftHand != null ? rig.leftHand.position : from + Vector3.up;
                transform.position = Vector3.Lerp(from, to, t * t);
                transform.localScale = Vector3.one * (1f - t * 0.8f);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
