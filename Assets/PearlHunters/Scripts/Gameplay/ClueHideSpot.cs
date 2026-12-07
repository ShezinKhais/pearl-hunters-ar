using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// An authored hiding place in the virtual majlis (under the low table, behind the chest, on a cushion
    /// against a bolster, on the shelf beside the model dhow...). Its position is the surface the clue
    /// rests on. Active only while the virtual room is shown; in mixed reality the clues use procedural
    /// placement instead.
    /// </summary>
    public class ClueHideSpot : MonoBehaviour
    {
        public static readonly List<ClueHideSpot> Active = new List<ClueHideSpot>();

        [Tooltip("Reachable from a seated position (not on the floor, not on a far wall).")]
        public bool seatedReach;

        void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        void OnDisable() => Active.Remove(this);

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.02f, new Vector3(0.2f, 0.04f, 0.2f));
        }
    }
}
