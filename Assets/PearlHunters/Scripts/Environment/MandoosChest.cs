using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// The mandoos's lid. Grab it (or point and pull the trigger) to lift it on its brass hinge and see what an
    /// Emirati family kept inside: gold, attar, a good cloth, letters from a husband at sea. The first time,
    /// Bu Saeed tells whose chest it is. Grab it again to close it. A treasure is sometimes hidden inside.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class MandoosChest : MonoBehaviour
    {
        public Transform lid;
        public float openAngle = 78f;       // short of the wall behind it
        public float seconds = 0.9f;

        public bool Open { get; private set; }
        bool told, moving;

        void Awake()
        {
            if (lid == null) lid = transform;
            var si = GetComponent<XRSimpleInteractable>();
            si.selectEntered.AddListener(_ => Toggle());
            si.activated.AddListener(_ => Toggle());
        }

        public void Toggle()
        {
            if (moving) return;
            StartCoroutine(Swing(!Open));
        }

        IEnumerator Swing(bool open)
        {
            moving = true;
            Open = open;
            AudioService.PlayAt(open ? Sfx.ChestCreak : Sfx.WoodKnock, lid.position, 0.7f, open ? 1.1f : 0.9f);
            HapticsService.Play(HapticPattern.Tick);
            var from = lid.localRotation;
            var to = Quaternion.Euler(open ? openAngle : 0f, 0f, 0f);
            for (float t = 0; t < 1f; t += Time.deltaTime / seconds)
            {
                float e = open ? 1f - Mathf.Pow(1f - t, 3f) : t * t;
                lid.localRotation = Quaternion.Slerp(from, to, e);
                yield return null;
            }
            lid.localRotation = to;
            if (!open) AudioService.PlayAt(Sfx.WoodKnock, lid.position, 0.6f, 0.8f);
            if (open && !told)
            {
                told = true;
                GameManager.Instance?.UnlockFact("mandoos");
                Narrator.Aside("mandoos_open");
            }
            moving = false;
        }
    }
}
