using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// A piece of a ghais's gear laid out on deck: the fattam (bring it to your nose), the khabat (bring them to
    /// your other hand) or the dayeen (hang it at your chest). Let go anywhere else and it goes back to the mat.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class DiveGear : MonoBehaviour
    {
        public enum Wear { Nose, OtherHand, Chest }

        public Wear wear;
        public string line;            // what Bu Saeed says when it is put on
        public float range = 0.2f;
        public GlowVisual glow;

        public bool Worn { get; private set; }
        public static event Action<DiveGear> Put;

        XRGrabInteractable grab;
        Transform home;
        Vector3 homePos;
        Quaternion homeRot;
        Transform holder;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            grab.trackScale = false;
            homePos = transform.localPosition;
            homeRot = transform.localRotation;
            home = transform.parent;
            grab.selectEntered.AddListener(a => holder = a.interactorObject.transform);
            grab.selectExited.AddListener(_ => { holder = null; if (!Worn && gameObject.activeInHierarchy) StartCoroutine(GoHome()); });
        }

        /// <summary>Where a piece must be held to be put on. Pure, for tests.</summary>
        public static bool AtTarget(Wear w, Vector3 item, Vector3 head, Vector3 headUp, Vector3 headFwd, Vector3 otherHand, float range) => w switch
        {
            Wear.Nose => (item - (head - headUp * 0.03f + headFwd * 0.08f)).magnitude < range,
            Wear.OtherHand => (item - otherHand).magnitude < range,
            _ => (item - (head - Vector3.up * 0.45f + headFwd * 0.12f)).magnitude < range * 1.6f
        };

        void Update()
        {
            if (glow != null && !Worn) glow.SetIntensity(0.4f + 0.25f * Mathf.Sin(Time.time * 2.6f + transform.GetSiblingIndex()));
            var rig = PlayerRig.Instance;
            if (Worn || holder == null || rig == null || rig.head == null) return;
            var other = rig.leftHand != null && rig.rightHand != null
                ? ((holder.position - rig.leftHand.position).sqrMagnitude < (holder.position - rig.rightHand.position).sqrMagnitude ? rig.rightHand : rig.leftHand)
                : rig.head;
            if (AtTarget(wear, transform.position, rig.head.position, rig.head.up, rig.head.forward, other.position, range)) PutOn();
        }

        /// <summary>Puts the piece on (also used by the debug console).</summary>
        public void PutOn()
        {
            if (Worn) return;
            Worn = true;
            var mgr = grab.interactionManager;
            if (grab.isSelected && mgr != null) mgr.CancelInteractableSelection((IXRSelectInteractable)grab);
            AudioService.Play2D(wear == Wear.Nose ? Sfx.WoodKnock : Sfx.Release, 0.7f);
            HapticsService.Play(HapticPattern.Combine);
            if (!string.IsNullOrEmpty(line)) Narrator.Say(line, interrupt: true);
            gameObject.SetActive(false);
            Put?.Invoke(this);
        }

        public void ResetGear()
        {
            Worn = false;
            holder = null;
            gameObject.SetActive(true);
            transform.SetParent(home, false);
            transform.localPosition = homePos;
            transform.localRotation = homeRot;
        }

        IEnumerator GoHome()
        {
            yield return new WaitForSeconds(0.4f);
            if (grab.isSelected || Worn) yield break;
            transform.SetParent(home, true);
            var from = transform.localPosition; var fromRot = transform.localRotation;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f)
            {
                if (grab.isSelected) yield break;
                transform.localPosition = Vector3.Lerp(from, homePos, t * t * (3 - 2 * t));
                transform.localRotation = Quaternion.Slerp(fromRot, homeRot, t);
                yield return null;
            }
            transform.localPosition = homePos; transform.localRotation = homeRot;
        }
    }
}
