using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PearlHunters.UI
{
    /// <summary>Soft tick on hover so ray users feel and hear what they are pointing at.</summary>
    public class UIHoverFeedback : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            var sel = GetComponent<Selectable>();
            if (sel != null && !sel.interactable) return;
            AudioService.Play2D(Sfx.UiHover, 0.35f);
            HapticsService.Pulse(Hand.Both, 0.12f, 0.02f);
        }
    }
}
