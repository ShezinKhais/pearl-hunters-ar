using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Guides the short underwater sequence: welcome line on arrival, a line at the wreck and at the
    /// chest, teleport sound and haptics, and the guide following the player between anchors.
    /// </summary>
    public class UnderwaterDirector : MonoBehaviour
    {
        public Transform wreckAnchor;
        public Transform chestAnchor;
        public Transform guideSpot;
        public float anchorRadius = 1.2f;

        bool saidWreck, saidChest;
        Vector3 lastHead;
        bool hasLast;

        Transform guideParent;
        Vector3 guidePos;
        Quaternion guideRot;
        bool guideMoved;

        void OnDestroy()
        {
            var guide = GuideSpirit.Instance;
            if (!guideMoved || guide == null) return;
            guide.transform.SetParent(guideParent, true);
            guide.transform.SetPositionAndRotation(guidePos, guideRot);
        }

        void Start()
        {
            Narrator.Chapter(6);
            Narrator.Say("underwater", interrupt: true);
            Narrator.Say("moments_intro");
            var guide = GuideSpirit.Instance;
            if (guide != null && guideSpot != null)
            {
                guideParent = guide.transform.parent;
                guidePos = guide.transform.position;
                guideRot = guide.transform.rotation;
                guideMoved = true;
                guide.transform.SetParent(null, true);   // stays in the main scene, but no longer under the hidden room
                guide.gameObject.SetActive(true);
                guide.PlaceAt(guideSpot.position);
            }
        }

        void Update()
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            var head = rig.HeadPosition;
            if (hasLast && (head - lastHead).magnitude > 1.0f) OnTeleported(head);
            lastHead = head;
            hasLast = true;

            if (!saidWreck && Near(head, wreckAnchor)) { saidWreck = true; Narrator.Say("wreck", true); Narrator.Say("wreck_memory"); }
            if (!saidChest && Near(head, chestAnchor)) { saidChest = true; Narrator.Say("chest", true); }
        }

        bool Near(Vector3 head, Transform t)
        {
            if (t == null) return false;
            var d = head - t.position; d.y = 0;
            return d.magnitude < anchorRadius;
        }

        void OnTeleported(Vector3 head)
        {
            AudioService.Play2D(Sfx.Teleport, 0.7f);
            HapticsService.Play(HapticPattern.Teleport);
            var guide = GuideSpirit.Instance;
            if (guide != null)
            {
                var fwd = PlayerRig.Instance.HeadForwardFlat;
                var right = Vector3.Cross(Vector3.up, fwd);
                var floor = new Vector3(head.x, PlayerRig.Instance.FloorY, head.z);
                guide.PlaceAt(floor + fwd * 1.4f + right * 0.9f);
            }
        }
    }
}
