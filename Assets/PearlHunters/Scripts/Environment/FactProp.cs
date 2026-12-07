using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// A diver's tool on the seabed (basket, nose clip, stone weight). Point the ray at it to learn
    /// what it is: it glows, the guide names it and the fact is added to the heritage gallery.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class FactProp : MonoBehaviour
    {
        public string factId = "dayeen";
        GlowVisual glow;
        bool told;

        void Awake()
        {
            glow = GetComponent<GlowVisual>();
            var si = GetComponent<XRSimpleInteractable>();
            si.hoverEntered.AddListener(OnHover);
            si.hoverExited.AddListener(_ => glow?.SetHover(false));
            si.selectEntered.AddListener(_ => Tell(true));
        }

        void OnHover(HoverEnterEventArgs args)
        {
            glow?.SetHover(true);
            Tell(false);
        }

        void Tell(bool force)
        {
            if (told && !force) return;
            told = true;
            GameManager.Instance?.UnlockFact(factId);
            AudioService.PlayAt(Sfx.Sparkle, transform.position, 0.6f);
            HapticsService.Play(HapticPattern.Tick);
        }
    }
}
