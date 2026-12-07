using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Rewards noticing a creature: look at it for a moment and the guide names it and the fact unlocks
    /// (used for the dugong grazing the seagrass).
    /// </summary>
    public class SightingMoment : MonoBehaviour
    {
        public string factId = "dugong";
        public string line = "dugong_seen";
        public float maxAngle = 14f;
        public float maxDistance = 22f;
        public float lookSeconds = 1.2f;

        float looked;
        bool done;

        public bool Seen => done;

        void Update()
        {
            if (done) return;
            var rig = PlayerRig.Instance;
            if (rig == null || rig.head == null) return;
            var to = transform.position - rig.HeadPosition;
            bool looking = to.magnitude < maxDistance && Vector3.Angle(rig.head.forward, to) < maxAngle;
            looked = looking ? looked + Time.deltaTime : Mathf.Max(0f, looked - Time.deltaTime);
            if (looked >= lookSeconds) Spot();
        }

        public void Spot()
        {
            if (done) return;
            done = true;
            GameManager.Instance?.UnlockFact(factId);
            AudioService.Play2D(Sfx.Sparkle, 0.6f);
            HapticsService.Play(HapticPattern.FactUnlock);
            if (!string.IsNullOrEmpty(line)) Narrator.Aside(line);
        }
    }
}
