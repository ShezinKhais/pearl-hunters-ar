using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>Shared behaviour: golden glow until done, a sparkle, a haptic flourish and a fact.</summary>
    public abstract class HeritageMoment : MonoBehaviour
    {
        public string momentId;
        public string factId;
        public GlowVisual glow;
        public ParticleSystem sparkle;

        protected bool IsActive => GameManager.Instance == null ||
                                   (!GameManager.Instance.IsPaused && GameManager.Instance.State >= GameState.Underwater);

        /// <summary>Whether the moment can be used now (keyboard-and-mouse F key checks it).</summary>
        public virtual bool Usable => IsActive;

        protected virtual void Awake()
        {
            if (glow == null) glow = GetComponent<GlowVisual>();
        }

        protected virtual void Update()
        {
            if (glow != null && !MomentTracker.IsDone(momentId)) glow.SetIntensity(0.45f + 0.25f * Mathf.Sin(Time.time * 2.5f));
        }

        protected void CompleteMoment(string line)
        {
            if (!MomentTracker.Complete(momentId)) return;
            GameManager.Instance?.UnlockFact(factId);
            if (sparkle != null) sparkle.Play();
            if (glow != null) glow.SetIntensity(0.15f);
            AudioService.PlayAt(Sfx.Sparkle, transform.position, 0.8f);
            HapticsService.Play(HapticPattern.Combine);
            if (!string.IsNullOrEmpty(line)) Narrator.Aside(line);
        }
    }
}
