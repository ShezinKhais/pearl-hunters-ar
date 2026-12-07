using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PearlHunters
{
    /// <summary>
    /// Wrist inventory slot that accepts only its own clue type(s). Snapping in plays a chime,
    /// a short pulse, and unlocks a heritage fact the first time.
    /// </summary>
    public class InventorySocket : XRSocketInteractor
    {
        [Header("Pearl Hunters")]
        public ClueType[] accepts = { ClueType.MapPiece };
        public Renderer slotRing;
        public Color emptyColor = new Color(1f, 1f, 1f, 0.25f);
        public Color validHoverColor = new Color(0.3f, 1f, 0.6f, 0.9f);
        public Color filledColor = new Color(1f, 0.85f, 0.4f, 0.9f);

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock mpb;
        bool[] factGiven = new bool[4];

        protected override void Awake()
        {
            base.Awake();
            showInteractableHoverMeshes = false;
            recycleDelayTime = 0.4f;
            mpb = new MaterialPropertyBlock();
            Tint(emptyColor);
        }

        public bool Accepts(Transform t)
        {
            if (t == null) return false;
            var c = t.GetComponent<ClueItem>();
            if (c == null) return false;
            foreach (var a in accepts) if (a == c.type) return true;
            return false;
        }

        public bool AcceptsType(ClueType type)
        {
            foreach (var a in accepts) if (a == type) return true;
            return false;
        }

        public override bool CanHover(IXRHoverInteractable interactable) =>
            base.CanHover(interactable) && Accepts(interactable.transform);

        public override bool CanSelect(IXRSelectInteractable interactable) =>
            base.CanSelect(interactable) && Accepts(interactable.transform);

        protected override void OnHoverEntered(HoverEnterEventArgs args)
        {
            base.OnHoverEntered(args);
            if (!hasSelection) Tint(validHoverColor);
        }

        protected override void OnHoverExited(HoverExitEventArgs args)
        {
            base.OnHoverExited(args);
            if (!hasSelection) Tint(emptyColor);
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            Tint(filledColor);
            AudioService.PlayAt(Sfx.SocketSnap, transform.position, 0.8f);
            HapticsService.Play(HapticPattern.Tick, Hand.Left);
            var clue = args.interactableObject.transform.GetComponent<ClueItem>();
            if (clue == null) return;
            int i = (int)clue.type;
            if (!factGiven[i])
            {
                factGiven[i] = true;
                GameManager.Instance?.UnlockFact(HeritageDatabase.FactForSocket(clue.type));
            }
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            Tint(emptyColor);
        }

        /// <summary>Puts an item straight into this socket (resume, or rescuing the key before the portal).</summary>
        public bool ForceStore(ClueItem item)
        {
            if (item == null || hasSelection || !AcceptsType(item.type) || interactionManager == null) return false;
            if (item.Grab.isSelected) interactionManager.CancelInteractableSelection((IXRSelectInteractable)item.Grab);
            item.MoveTo(attachTransform.position, attachTransform.rotation);
            interactionManager.SelectEnter(this, (IXRSelectInteractable)item.Grab);
            return true;
        }

        void Tint(Color c)
        {
            if (slotRing == null) return;
            slotRing.GetPropertyBlock(mpb ??= new MaterialPropertyBlock());
            mpb.SetColor(BaseColorId, c);
            slotRing.SetPropertyBlock(mpb);
        }
    }
}
