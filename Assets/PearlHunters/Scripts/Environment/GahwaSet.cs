using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// The gahwa tray beside the guide (dallah and finjan cups). It is placed next to Bu Saeed once the
    /// floor is found, so it works in the real room as well as the virtual majlis, and resets every run.
    /// </summary>
    public class GahwaSet : MonoBehaviour
    {
        public static GahwaSet Instance { get; private set; }

        public Transform dallah;
        Vector3 dallahLocalPos;
        Quaternion dallahLocalRot;

        void Awake()
        {
            Instance = this;
            if (dallah != null)
            {
                dallahLocalPos = dallah.localPosition;
                dallahLocalRot = dallah.localRotation;
            }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Stands the tray on the floor at <paramref name="floorPos"/>, turned towards <paramref name="lookFrom"/>.</summary>
        public void Place(Vector3 floorPos, Vector3 lookFrom)
        {
            gameObject.SetActive(true);
            transform.position = floorPos;
            var to = lookFrom - floorPos; to.y = 0;
            if (to.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(to);
            ResetDallah();
            if (dallah != null) { var pour = dallah.GetComponent<GahwaPour>(); if (pour != null) pour.ResetRun(); }
            FinjanCup.ResetRun();
            Keepsake.ResetRun();   // the keepsakes back in the mandoos
        }

        public void ResetDallah()
        {
            if (dallah == null) return;
            var grab = dallah.GetComponent<XRGrabInteractable>();
            if (grab != null && grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            dallah.SetParent(transform, false);
            dallah.localPosition = dallahLocalPos;
            dallah.localRotation = dallahLocalRot;
            var rb = dallah.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                rb.isKinematic = true; rb.useGravity = false;   // back on the tray, still until picked up again
                rb.position = dallah.position; rb.rotation = dallah.rotation;
            }
        }

        void Update()
        {
            // dropped somewhere it can't be reached (through a gap, off the terrace): back to the tray
            if (dallah != null && dallah.position.y < transform.position.y - 1.5f) ResetDallah();
        }
    }
}
