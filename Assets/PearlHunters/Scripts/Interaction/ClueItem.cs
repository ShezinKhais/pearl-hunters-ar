using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PearlHunters
{
    /// <summary>
    /// A hidden clue (map piece, shell, key) or the combined Pearl Map.
    /// Handles discovery, trigger actions (unfold, combine, unlock) and socket scaling.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class ClueItem : MonoBehaviour
    {
        public static readonly List<ClueItem> Active = new List<ClueItem>();

        public ClueType type;
        [Tooltip("Scale while stored in a wrist socket, relative to the authored scale.")]
        public float socketScale = 0.35f;
        public float combineDistance = 0.3f;
        [Tooltip("For the map piece: the child shown once unfolded.")]
        public Transform unfoldVisual;
        public ParticleSystem sparkle;

        public bool Discovered { get; private set; }
        public bool IsHeld => grab != null && grab.isSelected && !(Holder is XRSocketInteractor);
        public bool IsSocketed => grab != null && grab.isSelected && Holder is XRSocketInteractor;
        public IXRSelectInteractor Holder => grab != null && grab.isSelected ? grab.firstInteractorSelecting : null;
        public XRGrabInteractable Grab => grab;
        public Vector3 BaseScale { get; private set; }

        XRGrabInteractable grab;
        GlowVisual glow;
        bool unfolded;
        bool spokeFound;
        Vector3 unfoldTarget;
        bool rbWasKinematic;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            glow = GetComponent<GlowVisual>();
            BaseScale = transform.localScale;
            var body = GetComponent<Rigidbody>();
            rbWasKinematic = body != null && body.isKinematic;
            if (unfoldVisual != null)
            {
                unfoldTarget = unfoldVisual.localScale;
                unfoldVisual.localScale = Folded;
            }
            grab.trackScale = false;
            grab.selectEntered.AddListener(OnSelectEntered);
            grab.selectExited.AddListener(OnSelectExited);
            grab.activated.AddListener(OnActivated);
            grab.hoverEntered.AddListener(_ => glow?.SetHover(true));
            grab.hoverExited.AddListener(_ => glow?.SetHover(false));
        }

        void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        void OnDisable() => Active.Remove(this);

        public static ClueItem Find(ClueType t)
        {
            foreach (var c in Active) if (c.type == t) return c;
            return null;
        }

        /// <summary>Moves the clue (transform and rigidbody, so interpolation cannot snap it back).</summary>
        public void MoveTo(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = position;
                rb.rotation = rotation;
            }
        }

        /// <summary>Returns the clue to its undiscovered state for a new run.</summary>
        public void ResetClue()
        {
            Discovered = false;
            spokeFound = false;
            unfolded = false;
            var scaler = GetComponent<ScaleWhileHeld>();
            if (scaler != null) scaler.ResetScale();
            transform.localScale = BaseScale;
            if (unfoldVisual != null) unfoldVisual.localScale = Folded;
            grab.enabled = true;
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = rbWasKinematic;
                if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            }
        }

        /// <summary>Marks a clue as already found (used when resuming a saved run).</summary>
        public void MarkDiscovered()
        {
            Discovered = true;
            spokeFound = true;
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (args.interactorObject is XRSocketInteractor)
            {
                transform.localScale = BaseScale * socketScale;
                return;
            }

            var scaler = GetComponent<ScaleWhileHeld>();
            transform.localScale = BaseScale * (scaler != null ? scaler.Factor : 1f);
            var hand =PlayerRig.Instance != null ? PlayerRig.Instance.NearestHand(transform.position) : Hand.Both;
            HapticsService.Play(HapticPattern.Tick, hand);
            AudioService.PlayAt(Sfx.Pickup, transform.position, 0.8f);

            if (!Discovered)
            {
                Discovered = true;
                if (sparkle != null) sparkle.Play();
                GameManager.Instance?.RegisterClueFound(type);
            }
            if (!spokeFound)
            {
                spokeFound = true;
                var line = StoryLines.FoundLine(type);
                if (line != null) Narrator.Say(line, interrupt: true);
            }
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (args.interactorObject is XRSocketInteractor) transform.localScale = BaseScale;
            else if (!args.isCanceled) AudioService.PlayAt(Sfx.Release, transform.position, 0.4f);
        }

        void OnActivated(ActivateEventArgs args)
        {
            switch (type)
            {
                case ClueType.MapPiece:
                    if (TryCombine()) return;
                    Unfold();
                    break;
                case ClueType.Shell:
                    if (!TryCombine()) Narrator.Say("need_combine");
                    break;
                case ClueType.Key:
                    if (PearlChest.Instance != null) PearlChest.Instance.TryUnlockWith(this);
                    break;
                case ClueType.PearlMap:
                    var portal = PortalController.Instance;
                    if (portal != null) portal.Ping();
                    break;
            }
        }

        void Update()
        {
            // Holding both pieces together joins them automatically, the trigger is optional.
            if (type == ClueType.Shell && IsHeld)
            {
                var map = Find(ClueType.MapPiece);
                if (map != null && map.IsHeld && (map.transform.position - transform.position).magnitude < combineDistance * 0.5f)
                    TryCombine();
            }
        }

        void Unfold()
        {
            if (unfolded) return;
            unfolded = true;
            AudioService.PlayAt(Sfx.MapUnfold, transform.position);
            HapticsService.Play(HapticPattern.Tick, PlayerRig.Instance != null ? PlayerRig.Instance.NearestHand(transform.position) : Hand.Both);
            if (sparkle != null) sparkle.Play();
            StartCoroutine(UnfoldRoutine());
            // Unfolding the map reveals the next riddle in the story.
            if (GameManager.Instance != null && GameManager.Instance.HasFound(ClueType.Shell))
                Narrator.Say("need_combine", interrupt: true);
            else
                ClueDirector.Instance?.TellRiddle(ClueType.Shell);
        }

        Vector3 Folded => new Vector3(unfoldTarget.x * 0.35f, unfoldTarget.y, unfoldTarget.z);

        IEnumerator UnfoldRoutine()
        {
            if (unfoldVisual == null) yield break;
            var target = unfoldTarget;
            var from = Folded;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)
            {
                unfoldVisual.localScale = Vector3.Lerp(from, target, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            unfoldVisual.localScale = target;
        }

        bool TryCombine()
        {
            if (type != ClueType.MapPiece && type != ClueType.Shell) return false;
            var other = Find(type == ClueType.MapPiece ? ClueType.Shell : ClueType.MapPiece);
            if (other == null) return false;
            // With keyboard and mouse there is only one hand: once the other piece has been found, F joins them.
            bool desktop = DesktopControls.Active && GameManager.Instance != null && GameManager.Instance.HasFound(other.type);
            if (!desktop && (other.transform.position - transform.position).magnitude > combineDistance) return false;
            var map = type == ClueType.MapPiece ? this : other;
            var shell = type == ClueType.Shell ? this : other;
            return ClueDirector.Instance != null && ClueDirector.Instance.Combine(map, shell);
        }
    }
}
