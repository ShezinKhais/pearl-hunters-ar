using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// The fattam (nose clip). Pick it up and bring it to your nose: sound goes muffled, bubbles stream
    /// and a breath counter runs, as the guide explains how long a ghais stayed down.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class NoseClipMoment : HeritageMoment
    {
        public float wearDistance = 0.2f;
        public float breathSeconds = 10f;
        public ParticleSystem breathBubbles;

        XRGrabInteractable grab;
        bool wearing;
        Coroutine routine;

        protected override void Awake()
        {
            base.Awake();
            grab = GetComponent<XRGrabInteractable>();
            grab.trackScale = false;
        }

        protected override void Update()
        {
            base.Update();
            var rig = PlayerRig.Instance;
            if (rig == null || !IsActive) return;
            bool near = grab.isSelected && (transform.position - rig.HeadPosition).magnitude < wearDistance;
            if (near && !wearing) Wear();
            if (wearing && !grab.isSelected) StopWearing();
        }

        public void Wear()
        {
            if (wearing) return;
            wearing = true;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(HoldBreath());
        }

        void StopWearing()
        {
            if (!wearing) return;
            wearing = false;
            if (routine != null) StopCoroutine(routine);
            Finish();
        }

        IEnumerator HoldBreath()
        {
            AudioService.Play2D(Sfx.WoodKnock, 0.6f);
            AudioService.Play2D(Sfx.BreathIn, 0.7f);
            HapticsService.Play(HapticPattern.Tick);
            UnderwaterAudio.SetMuffled(true);
            if (breathBubbles != null) breathBubbles.Stop();
            Narrator.Say("fattam_on", interrupt: true);
            for (float t = 0; t < breathSeconds; t += Time.deltaTime)
            {
                UI.UIManager.Instance?.ShowStatus($"<b>Holding breath</b>\n{t:0.0} s   (a ghais: 60 to 90 s)", 0.3f);
                if (Mathf.FloorToInt(t) != Mathf.FloorToInt(t - Time.deltaTime)) HapticsService.Pulse(Hand.Both, 0.12f + t / breathSeconds * 0.3f, 0.06f); // heartbeat
                yield return null;
            }
            wearing = false;
            Finish();
        }

        void Finish()
        {
            UnderwaterAudio.SetMuffled(false);
            var rig = PlayerRig.Instance;
            if (breathBubbles != null && rig != null)
            {
                breathBubbles.transform.position = rig.HeadPosition + rig.HeadForwardFlat * 0.15f;
                breathBubbles.Play();
            }
            AudioService.Play2D(Sfx.Gasp, 0.8f);
            AudioService.Play2D(Sfx.WaterBurst, 0.5f, 1.3f);
            if (!MomentTracker.IsDone(momentId)) CompleteMoment("fattam_off");
        }

        void OnDisable() => UnderwaterAudio.SetMuffled(false);
    }
}
