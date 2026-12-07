using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// A pearl oyster from the bed. Hold it and press the trigger to prise it open. Most are empty,
    /// exactly as on a real pearling boat; one in the set holds a pearl.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class OysterMoment : HeritageMoment
    {
        public Transform topValve;
        public GameObject pearl;
        public bool holdsPearl;

        static int opened;
        bool isOpen;

        protected override void Awake()
        {
            base.Awake();
            var grab = GetComponent<XRGrabInteractable>();
            grab.trackScale = false;
            grab.activated.AddListener(_ => Open());
            if (pearl != null) pearl.SetActive(false);
        }

        public static void ResetCount() => opened = 0;

        protected override void Update()
        {
            if (!isOpen) base.Update();
        }

        public void Open()
        {
            if (isOpen || !IsActive) return;
            isOpen = true;
            opened++;
            AudioService.PlayAt(Sfx.ShellOpen, transform.position);
            HapticsService.Play(HapticPattern.Tick);
            if (glow != null) glow.SetIntensity(0.1f);
            StartCoroutine(Hinge());
            // Guarantee the lesson: the third oyster opened always holds the pearl if none has yet.
            bool pearlHere = holdsPearl || (opened >= 3 && !MomentTracker.IsDone(momentId));
            if (pearlHere)
            {
                if (pearl != null) pearl.SetActive(true);
                CompleteMoment("oyster_pearl");
            }
            else if (opened == 1)
            {
                Narrator.Aside("oyster_empty");
            }
        }

        IEnumerator Hinge()
        {
            if (topValve == null) yield break;
            var from = topValve.localRotation;
            var to = from * Quaternion.Euler(0, 0, 55f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
            {
                topValve.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
        }
    }
}
