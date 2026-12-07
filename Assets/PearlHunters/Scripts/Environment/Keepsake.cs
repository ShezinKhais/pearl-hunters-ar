using System.Collections.Generic;
using PearlHunters.UI;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// One of Mariam's keepsakes in the mandoos (sadu cloth, gold necklace, attar bottle, letters from the sea). Pick it
    /// up to hold it and read what it is; let go and it falls like a real object. It waits still in the chest until
    /// first touched, and every keepsake goes back in the chest at the start of each run (or if it falls out of reach).
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Keepsake : MonoBehaviour
    {
        public static readonly List<Keepsake> All = new List<Keepsake>();

        public string title = "Keepsake";
        [TextArea] public string note = "";

        Transform home;
        Vector3 homePos;
        Quaternion homeRot;
        Rigidbody rb;
        XRGrabInteractable grab;
        bool told;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            grab = GetComponent<XRGrabInteractable>();
            home = transform.parent;
            homePos = transform.localPosition;
            homeRot = transform.localRotation;
            grab.selectEntered.AddListener(_ => OnPicked());
            grab.selectExited.AddListener(_ => { if (rb != null) { rb.isKinematic = false; rb.useGravity = true; } });
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void OnPicked()
        {
            HapticsService.Play(HapticPattern.Tick);
            if (told) return;
            told = true;
            AudioService.PlayAt(Sfx.Sparkle, transform.position, 0.5f);
            UIManager.Instance?.ShowStatus($"<color=#F2D18B><b>{title}</b></color>\n{note}", 6f);
        }

        void Update()
        {
            if (home != null && transform.position.y < home.position.y - 1.5f) ReturnHome();
        }

        /// <summary>Back in its place in the chest, still.</summary>
        public void ReturnHome()
        {
            if (grab != null && grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            if (home != null && transform.parent != home) transform.SetParent(home, true);
            transform.localPosition = homePos;
            transform.localRotation = homeRot;
            if (rb != null)
            {
                if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                rb.isKinematic = true; rb.useGravity = false;
            }
        }

        public static void ResetRun()
        {
            foreach (var k in All.ToArray()) { k.told = false; k.ReturnHome(); }
        }
    }
}
