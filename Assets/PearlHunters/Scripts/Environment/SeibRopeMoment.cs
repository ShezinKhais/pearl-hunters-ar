using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// The seib's rope hanging from the surface. Grab the handle and tug it down twice, the diver's
    /// signal to be hauled up: the rope jerks, bubbles rush and the guide explains the seib.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class SeibRopeMoment : HeritageMoment
    {
        public Transform rope;            // visual that jerks upward
        public ParticleSystem bubbles;
        public float tugDistance = 0.15f;
        public int tugsNeeded = 2;

        XRSimpleInteractable interactable;
        Transform hand;
        float anchorY;
        bool armed = true;
        int tugs;
        Vector3 ropeRest;

        protected override void Awake()
        {
            base.Awake();
            interactable = GetComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(a => { hand = a.interactorObject.transform; anchorY = hand.position.y; armed = true; AudioService.PlayAt(Sfx.RopeTug, transform.position, 0.5f); });
            interactable.selectExited.AddListener(_ => hand = null);
            if (rope != null) ropeRest = rope.localPosition;
        }

        protected override void Update()
        {
            base.Update();
            bool ascent = GameManager.Instance != null && GameManager.Instance.State == GameState.Ascent;
            if (ascent && glow != null) glow.SetIntensity(0.6f + 0.35f * Mathf.Sin(Time.time * 4f));   // calls the diver home
            if (hand == null || !IsActive || (MomentTracker.IsDone(momentId) && !ascent)) return;
            float drop = anchorY - hand.position.y;
            if (armed && drop > tugDistance) { armed = false; Tug(); }
            else if (!armed && drop < tugDistance * 0.4f) armed = true;
        }

        public override bool Usable => IsActive && (!MomentTracker.IsDone(momentId) || (GameManager.Instance != null && GameManager.Instance.State == GameState.Ascent));

        /// <summary>One tug on the rope (also callable from the debug console and tests).</summary>
        public void Tug()
        {
            tugs++;
            AudioService.PlayAt(Sfx.RopeTug, transform.position, 0.9f, 0.9f + tugs * 0.1f);
            HapticsService.Play(HapticPattern.Tick);
            if (rope != null) StartCoroutine(Jerk(0.05f));
            if (tugs < tugsNeeded) return;
            tugs = 0;
            StartCoroutine(HaulUp());
        }

        IEnumerator Jerk(float amount)
        {
            if (rope == null) yield break;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.25f)
            {
                rope.localPosition = ropeRest + Vector3.down * Mathf.Sin(t * Mathf.PI) * amount;
                yield return null;
            }
            rope.localPosition = ropeRest;
        }

        IEnumerator HaulUp()
        {
            AudioService.PlayAt(Sfx.WaterBurst, transform.position, 0.9f);
            HapticsService.Play(HapticPattern.PortalOpen);
            if (bubbles != null) bubbles.Play();
            if (rope != null)
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.8f)
                {
                    rope.localPosition = ropeRest + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.6f;
                    yield return null;
                }
            if (rope != null) rope.localPosition = ropeRest;
            if (!MomentTracker.IsDone(momentId)) CompleteMoment("rope_tug");
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Ascent)
            {
                yield return new WaitForSeconds(0.6f);
                SceneFlow.Instance?.Surface();
            }
        }
    }
}
