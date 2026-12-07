using UnityEngine;
using UnityEngine.InputSystem;

namespace PearlHunters
{
    /// <summary>
    /// Left hand = ray (far) + direct, right hand = direct only (GDD section 6).
    /// B on the right controller toggles a ray on the right hand. Seated mode and pause keep the
    /// right ray on so every clue and button stays reachable without walking.
    /// </summary>
    public class HandModeController : MonoBehaviour
    {
        public bool RightRayOn { get; private set; }
        InputAction toggle;
        bool userToggle;

        void Awake()
        {
            toggle = new InputAction("PH Toggle Right Ray", InputActionType.Button);
            toggle.AddBinding("<XRController>{RightHand}/secondaryButton");
            toggle.AddBinding("<XRController>{RightHand}/{SecondaryButton}");
            toggle.AddBinding("<Keyboard>/b");
            toggle.performed += _ =>
            {
                userToggle = !userToggle;
                AudioService.Play2D(Sfx.UiClick, 0.5f);
                Apply();
            };
            toggle.Enable();
        }

        void OnDestroy() => toggle?.Disable();

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.SettingsChanged += Apply;
                gm.PauseChanged += _ => Apply();
                gm.StateChanged += (_, __) => Apply();
            }
            Apply();
        }

        public static bool RightRayWanted(bool userToggle, bool seated, bool paused, GameState state) =>
            userToggle || seated || paused || state == GameState.Menu || state == GameState.Tutorial || state == GameState.Results;

        void Apply()
        {
            var rig = PlayerRig.Instance;
            var gm = GameManager.Instance;
            if (rig == null) return;
            bool seated = gm != null && gm.Settings.seatedMode;
            bool paused = gm != null && gm.IsPaused;
            var state = gm != null ? gm.State : GameState.Menu;
            RightRayOn = RightRayWanted(userToggle, seated, paused, state);
            if (rig.rightInteractor != null) rig.rightInteractor.enableFarCasting = RightRayOn;
            if (rig.leftInteractor != null) rig.leftInteractor.enableFarCasting = true;
        }
    }
}
