using System.Collections;
using UnityEngine;

namespace PearlHunters.UI
{
    /// <summary>
    /// A floating world-space panel. Appears in front of the player at a comfortable height and fades in/out.
    /// Follow panels (subtitles, scan prompt) lazily track the head. Static panels (menus, puzzle, results)
    /// stay put but glide back into view if the player turns well away, stands up, sits down or walks off.
    /// Placement waits until the headset reports a real pose, so nothing is placed at floor level on startup.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class WorldPanel : MonoBehaviour
    {
        public float distance = 1.2f;
        public float heightOffset = -0.1f;   // relative to eye height
        public bool follow;
        public float followSpeed = 2.5f;
        public float followAngle = 25f;      // follow panels: re-centre once the head turns this far away
        public float recenterAngle = 65f;    // static panels: re-centre when this far out of view
        public float recenterHeight = 0.35f; // ...or when eye height changes by this much (sit / stand)
        public float minHeightAboveFloor = 0.8f;

        public bool Visible { get; private set; }

        /// <summary>Panels currently shown (UIManager keeps subtitles clear of any big panel, the puzzle included).</summary>
        public static readonly System.Collections.Generic.HashSet<WorldPanel> Shown = new System.Collections.Generic.HashSet<WorldPanel>();

        CanvasGroup group;
        Coroutine fade;
        Vector3 targetPos;
        Quaternion targetRot;
        bool pendingPlace;
        bool gliding;
        float placedEyeHeight;

        // Follow panels live in the player's own space (the XR origin): whatever carries the player - the sambuk,
        // walking with the stick, snap turns - carries the panel too, so subtitles never stream away and stay
        // readable. Only a head turn makes them ease round to the new view.
        Vector3 localPos, targetLocal;
        Quaternion localRot = Quaternion.identity;
        bool haveLocal;

        static Transform Anchor()
        {
            var rig = PlayerRig.Instance;
            return rig != null && rig.origin != null ? rig.origin.transform : null;
        }

        void StoreLocal()
        {
            var a = Anchor();
            if (a == null) { haveLocal = false; return; }
            localPos = a.InverseTransformPoint(transform.position);
            localRot = Quaternion.Inverse(a.rotation) * transform.rotation;
            targetLocal = a.InverseTransformPoint(targetPos);
            haveLocal = true;
        }

        void OnEnable() => PlayerRig.Carried += OnCarried;
        void OnDisable() => PlayerRig.Carried -= OnCarried;
        void OnDestroy() => Shown.Remove(this);

        /// <summary>The boat carried the player: carry the panel (and where it was heading) by the same move, so
        /// subtitles and cards stay put in front of the player instead of drifting off astern.</summary>
        void OnCarried(Matrix4x4 delta)
        {
            if (follow && haveLocal) return;   // follow panels ride in the rig's own space already
            var rot = delta.rotation;
            transform.SetPositionAndRotation(delta.MultiplyPoint3x4(transform.position), rot * transform.rotation);
            targetPos = delta.MultiplyPoint3x4(targetPos);
            targetRot = rot * targetRot;
        }

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// True once the head has a believable pose. Before the first tracked frame a headset reports
        /// the origin (floor height), which would put panels in the ground.
        /// </summary>
        public static bool HeadReady(out Vector3 head, out Vector3 fwd, out float floorY)
        {
            var rig = PlayerRig.Instance;
            var cam = Camera.main;
            head = rig != null ? rig.HeadPosition : cam != null ? cam.transform.position : Vector3.up * 1.6f;
            fwd = rig != null ? rig.HeadForwardFlat : Vector3.forward;
            floorY = rig != null ? rig.FloorY : 0f;
            return head.y - floorY > 0.5f;
        }

        public void Show(bool on, bool reposition = true)
        {
            if (on && reposition)
            {
                if (HeadReady(out _, out _, out _)) PlaceInFront(true);
                else pendingPlace = true;
            }
            if (on == Visible && gameObject.activeSelf == on) return;
            Visible = on;
            if (on) Shown.Add(this); else Shown.Remove(this);
            if (on) gameObject.SetActive(true);
            if (!isActiveAndEnabled) return;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Fade(on ? 1f : 0f));
        }

        public void PlaceInFront(bool snap)
        {
            HeadReady(out var head, out var fwd, out var floorY);
            var pos = head + fwd * distance + Vector3.up * heightOffset;
            pos.y = Mathf.Max(pos.y, floorY + minHeightAboveFloor);
            targetPos = pos;
            targetRot = Quaternion.LookRotation(targetPos - head);
            placedEyeHeight = head.y;
            if (snap)
            {
                transform.SetPositionAndRotation(targetPos, targetRot);
                gliding = false;
            }
            else gliding = true;
            if (follow) StoreLocal();
        }

        void LateUpdate()
        {
            if (!Visible) return;
            bool ready = HeadReady(out var head, out var _, out var _);
            if (pendingPlace)
            {
                if (!ready) return;
                pendingPlace = false;
                PlaceInFront(true);
            }

            var rig = PlayerRig.Instance;
            if (rig == null || rig.head == null || !ready) return;
            var toPanel = transform.position - head;
            var flatTo = toPanel; flatTo.y = 0;
            var flatFwd = rig.head.forward; flatFwd.y = 0;
            float angle = Vector3.Angle(flatFwd, flatTo);

            if (follow)
            {
                var a = Anchor();
                if (a != null && haveLocal)
                {
                    // ride along with the player first: their movement is never "lag"
                    transform.SetPositionAndRotation(a.TransformPoint(localPos), a.rotation * localRot);
                    targetPos = a.TransformPoint(targetLocal);
                    toPanel = transform.position - head;
                }
                if (Vector3.Angle(rig.head.forward, toPanel) > followAngle || Mathf.Abs(toPanel.magnitude - distance) > 0.4f) PlaceInFront(false);
                float dt = Time.unscaledDeltaTime;
                transform.position = Vector3.Lerp(transform.position, targetPos, dt * followSpeed);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(transform.position - head), dt * followSpeed * 2f);
                StoreLocal();
                return;
            }

            // Static panel: glide back only when it has clearly left a comfortable view.
            if (!gliding && (angle > recenterAngle || Mathf.Abs(head.y - placedEyeHeight) > recenterHeight || toPanel.magnitude > distance + 1.2f))
                PlaceInFront(false);
            if (gliding)
            {
                transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 3f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 3f);
                if ((transform.position - targetPos).sqrMagnitude < 0.0004f) gliding = false;
            }
        }

        IEnumerator Fade(float target)
        {
            group.interactable = target > 0.5f;
            group.blocksRaycasts = target > 0.5f;
            float start = group.alpha;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
            {
                group.alpha = Mathf.Lerp(start, target, t);
                yield return null;
            }
            group.alpha = target;
            if (target <= 0f) gameObject.SetActive(false);
            fade = null;
        }
    }
}
