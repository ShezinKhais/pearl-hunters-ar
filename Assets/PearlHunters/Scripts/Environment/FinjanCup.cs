using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// A finjan you can really use. Any cup under the dallah's spout fills; raise a filled cup to your mouth and
    /// tilt it to sip; shake an empty cup (the Emirati "enough, thank you"); or hold a filled cup out to Bu Saeed
    /// and he takes it, thanks you, drinks and sets it back. Released cups fall under physics onto whatever is
    /// below (tray, table, floor).
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class FinjanCup : MonoBehaviour
    {
        public static readonly List<FinjanCup> All = new List<FinjanCup>();
        static bool saidDrink, saidEnough, saidGiven;

        public Transform coffee;                 // the gahwa disc inside the cup
        public float sipSeconds = 2.2f;          // a full cup lasts this long at the lips
        public float mouthRange = 0.14f;
        public float giveRange = 0.45f;

        public float Fill { get; private set; }
        public bool IsHeld => grab != null && grab.isSelected;

        XRGrabInteractable grab;
        Rigidbody rb;
        Vector3 coffeeFull;
        Vector3 homePos; Quaternion homeRot; Transform homeParent;
        Quaternion lastRot;
        float shakeTime, nextSipSound;
        bool withGuide;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
            if (coffee != null) { coffeeFull = coffee.localScale; coffee.localScale = Vector3.zero; }
            homeParent = transform.parent; homePos = transform.localPosition; homeRot = transform.localRotation;
            rb.isKinematic = true;   // rests still until first picked up
            grab.selectEntered.AddListener(_ => rb.isKinematic = false);
            grab.selectExited.AddListener(_ => { rb.isKinematic = false; rb.useGravity = true; });
            lastRot = transform.rotation;
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        /// <summary>The cup's rim in world space (where the gahwa lands and where your lips meet it).</summary>
        public Vector3 Rim => transform.TransformPoint(new Vector3(0f, 0.05f, 0f));

        public bool CanTakePour => !withGuide && Fill < 1f && Vector3.Angle(transform.up, Vector3.up) < 40f;

        public void AddFill(float amount) { Fill = Mathf.Clamp01(Fill + amount); UpdateCoffee(); }

        void UpdateCoffee()
        {
            if (coffee == null) return;
            coffee.localScale = Fill <= 0.01f ? Vector3.zero : coffeeFull * Mathf.Lerp(0.6f, 1f, Fill);
            coffee.localPosition = new Vector3(coffee.localPosition.x, Mathf.Lerp(0.009f, 0.04f, Fill), coffee.localPosition.z);
        }

        /// <summary>Sip test: the cup's rim at the mouth and tipped toward the face.</summary>
        public static bool AtLips(Vector3 rim, Vector3 cupUp, Vector3 mouth, float range) =>
            (rim - mouth).magnitude < range && Vector3.Angle(cupUp, Vector3.up) > 30f;

        void Update()
        {
            if (withGuide) return;
            var rig = PlayerRig.Instance;
            if (rig == null || !IsHeld) { lastRot = transform.rotation; shakeTime = 0f; return; }

            var head = rig.head != null ? rig.head : null;
            var mouth = head != null ? head.position - head.up * 0.09f + head.forward * 0.06f : rig.HeadPosition;

            // drinking
            if (Fill > 0f && AtLips(Rim, transform.up, mouth, mouthRange))
            {
                Fill = Mathf.Max(0f, Fill - Time.deltaTime / sipSeconds);
                UpdateCoffee();
                if (Time.time >= nextSipSound)
                {
                    nextSipSound = Time.time + 0.7f;
                    AudioService.PlayAt(Sfx.WaterBurst, Rim, 0.12f, 1.9f);
                    HapticsService.Play(HapticPattern.Tick, rig.NearestHand(transform.position));
                }
                if (!saidDrink) { saidDrink = true; Narrator.Aside("gahwa_drink"); }
            }

            // a gentle shake of the empty cup says "enough, thank you"
            float spin = Quaternion.Angle(lastRot, transform.rotation) / Mathf.Max(Time.deltaTime, 1e-4f);
            lastRot = transform.rotation;
            shakeTime = spin > 420f ? shakeTime + Time.deltaTime : Mathf.Max(0f, shakeTime - Time.deltaTime * 0.5f);
            if (Fill < 0.05f && shakeTime > 0.25f && !saidEnough)
            {
                saidEnough = true;
                Narrator.Aside("gahwa_enough");
                HapticsService.Play(HapticPattern.Correct);
            }

            // offer a filled cup to Bu Saeed
            var guide = GuideSpirit.Instance;
            if (guide != null && guide.isActiveAndEnabled && Fill > 0.25f &&
                (transform.position - guide.MouthPosition).magnitude < giveRange + 0.25f &&
                (transform.position - (guide.transform.position + Vector3.up * 1.05f + guide.transform.forward * 0.25f)).magnitude < giveRange)
                StartCoroutine(GiveToGuide(guide));
        }

        IEnumerator GiveToGuide(GuideSpirit guide)
        {
            withGuide = true;
            if (grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            grab.enabled = false;
            rb.isKinematic = true;
            HapticsService.Play(HapticPattern.Correct);
            Narrator.Aside(saidGiven ? "gahwa_given_again" : "gahwa_given");
            saidGiven = true;

            // into his hands at chest height, then up to his lips, a slow sip, and back down
            Vector3 Hold() => guide.transform.position + guide.transform.forward * 0.28f + Vector3.up * 1.0f;
            Vector3 from = transform.position; var fromRot = transform.rotation;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)
            {
                transform.SetPositionAndRotation(Vector3.Lerp(from, Hold(), t), Quaternion.Slerp(fromRot, guide.transform.rotation, t));
                yield return null;
            }
            yield return new WaitForSeconds(1.6f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.8f)
            {
                transform.position = Vector3.Lerp(Hold(), guide.MouthPosition + guide.transform.forward * 0.06f, t);
                transform.rotation = guide.transform.rotation * Quaternion.Euler(-55f * t, 0f, 0f);
                yield return null;
            }
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.5f) { Fill = Mathf.Lerp(Fill, 0f, t); UpdateCoffee(); yield return null; }
            Fill = 0f; UpdateCoffee();
            AudioService.PlayAt(Sfx.WaterBurst, transform.position, 0.12f, 1.8f);
            yield return new WaitForSeconds(0.6f);
            ReturnHome();
            grab.enabled = true;
            withGuide = false;
        }

        /// <summary>Back to the tray or table, upright and empty (also used when a run restarts).</summary>
        public void ReturnHome()
        {
            if (grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            transform.SetParent(homeParent, false);
            transform.localPosition = homePos;
            transform.localRotation = homeRot;
            rb.isKinematic = true;
            rb.position = transform.position; rb.rotation = transform.rotation;
            Fill = 0f; UpdateCoffee();
        }

        public static void ResetRun()
        {
            saidDrink = saidEnough = saidGiven = false;
            foreach (var c in All) c.ReturnHome();
        }
    }
}
