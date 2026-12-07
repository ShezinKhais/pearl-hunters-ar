using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Decides which locomotion is available. Joystick move and snap turn work everywhere unless the game
    /// is paused or a held clue is being scaled with the thumbstick. Teleport is only for the underwater
    /// scene (and is suppressed the same way).
    /// </summary>
    public class LocomotionGate : MonoBehaviour
    {
        static readonly HashSet<Object> Suppressors = new HashSet<Object>();
        static LocomotionGate instance;

        void Awake() => instance = this;

        void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged += (_, __) => Refresh();
                GameManager.Instance.PauseChanged += _ => Refresh();
            }
            Refresh();
        }

        public static void Suppress(Object who)
        {
            if (Suppressors.Add(who)) instance?.Refresh();
        }

        public static void Release(Object who)
        {
            if (Suppressors.Remove(who)) instance?.Refresh();
        }

        public static bool TeleportAllowed(GameState s, bool paused, int suppressors) =>
            !paused && suppressors == 0 && (s == GameState.Underwater || s == GameState.Chest || s == GameState.Ascent);

        /// <summary>Joystick move and snap turn: everywhere, except while paused or while the stick scales a clue.</summary>
        public static bool MoveAllowed(bool paused, int suppressors) => !paused && suppressors == 0;

        void Refresh()
        {
            Suppressors.RemoveWhere(o => o == null);
            var gm = GameManager.Instance;
            bool paused = gm != null && gm.IsPaused;
            bool teleport = gm != null && TeleportAllowed(gm.State, paused, Suppressors.Count);
            PlayerRig.Instance?.SetLocomotion(teleport, MoveAllowed(paused, Suppressors.Count));
        }
    }
}
