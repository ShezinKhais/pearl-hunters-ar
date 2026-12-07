using System.Collections;
using UnityEngine;
using PearlHunters.Environment;
using UnityEngine.SceneManagement;

namespace PearlHunters
{
    /// <summary>
    /// Portal transition: fade, load the underwater scene additively, move the same rig to
    /// UnderwaterSpawn, fade back in. Also brings the player home for a replay or the menu.
    /// </summary>
    public class SceneFlow : MonoBehaviour
    {
        public static SceneFlow Instance { get; private set; }

        public string underwaterScene = "PH_Underwater";
        public string spawnName = "UnderwaterSpawn";
        public float fadeOut = 0.9f;
        public float fadeIn = 1.2f;

        public bool Underwater { get; private set; }
        bool busy;
        Vector3 roomRigPos;
        Quaternion roomRigRot;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void EnterUnderwater(bool fromBoat = false)
        {
            if (busy || Underwater) return;
            StartCoroutine(EnterRoutine(fromBoat));
        }

        /// <summary>Hauled up by the seib: leave the sea bed. On the journey route the player comes up beside the
        /// boat and sails home; on the portal route they come back to their room.</summary>
        public void Surface()
        {
            if (busy || !Underwater) return;
            StartCoroutine(SurfaceRoutine());
        }

        public void ReturnHome(GameState then)
        {
            if (busy) return;
            StartCoroutine(ReturnRoutine(then));
        }

        IEnumerator EnterRoutine(bool fromBoat)
        {
            busy = true;
            var rig = PlayerRig.Instance;
            if (fromBoat)
            {
                // over the side with the stone: a splash, then the rush of the descent in the dark
                AudioService.Play2D(Sfx.WaterBurst, 1f, 0.8f);
                HapticsService.Play(HapticPattern.Teleport);
                if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeTo(1f, 0.35f);
                AudioService.Play2D(Sfx.BubblesLoop, 0.8f, 0.7f);
                yield return new WaitForSeconds(1.4f);
            }
            else
            {
                AudioService.Play2D(Sfx.PortalEnter, 0.9f);
                HapticsService.Play(HapticPattern.Teleport);
                if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeTo(1f, fadeOut);
            }

            if (rig != null && rig.origin != null)
            {
                roomRigPos = rig.origin.transform.position;
                roomRigRot = rig.origin.transform.rotation;
            }

            var scene = SceneManager.GetSceneByName(underwaterScene);
            if (!scene.isLoaded)
            {
                var op = SceneManager.LoadSceneAsync(underwaterScene, LoadSceneMode.Additive);
                while (op != null && !op.isDone) yield return null;
                scene = SceneManager.GetSceneByName(underwaterScene);
            }
            if (scene.IsValid()) SceneManager.SetActiveScene(scene);

            var env = UnderwaterEnvironment.Instance;
            EnvironmentModeController.Instance?.ApplyUnderwaterMode(env != null ? env.backgroundColor : new Color(0.02f, 0.18f, 0.25f));
            env?.Activate(true);

            var spawn = GameObject.Find(spawnName);
            if (rig != null && spawn != null) rig.PlaceAt(spawn.transform);

            Underwater = true;
            GameManager.Instance?.SetState(GameState.Underwater);
            AudioService.PlayMusic(Sfx.UnderwaterMusicLoop);

            yield return new WaitForSeconds(0.2f);
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeTo(0f, fadeIn);
            busy = false;
        }

        IEnumerator SurfaceRoutine()
        {
            busy = true;
            AudioService.Play2D(Sfx.BubblesLoop, 0.9f, 1.2f);
            HapticsService.Play(HapticPattern.PortalOpen);
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeTo(1f, 0.8f);
            yield return LeaveUnderwater();
            AudioService.Play2D(Sfx.WaterBurst, 1f, 1.1f);
            AudioService.Play2D(Sfx.Gasp, 0.8f);
            var journey = JourneyDirector.Instance;
            if (journey != null && journey.UseJourney)
                journey.OnSurfaced();
            else
            {
                var rig = PlayerRig.Instance;
                if (rig != null && rig.origin != null) rig.origin.transform.SetPositionAndRotation(roomRigPos, roomRigRot);
                var env = EnvironmentModeController.Instance;
                env?.ApplyRoomMode(env.ShouldUsePassthrough());
                GameManager.Instance?.SetState(GameState.Homecoming);
                JourneyDirector.TellEpilogueThenFinish(this);
            }
            yield return new WaitForSeconds(0.3f);
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeTo(0f, 1.2f);
            busy = false;
        }

        IEnumerator LeaveUnderwater()
        {
            UnderwaterEnvironment.Instance?.Activate(false);
            var scene = SceneManager.GetSceneByName(underwaterScene);
            if (scene.isLoaded)
            {
                SceneManager.SetActiveScene(gameObject.scene);
                var op = SceneManager.UnloadSceneAsync(scene);
                while (op != null && !op.isDone) yield return null;
            }
            Underwater = false;
            AudioService.PlayMusic(Sfx.MenuMusicLoop);
        }

        IEnumerator ReturnRoutine(GameState then)
        {
            busy = true;
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeTo(1f, 0.6f);

            if (Underwater)
            {
                UnderwaterEnvironment.Instance?.Activate(false);
                var scene = SceneManager.GetSceneByName(underwaterScene);
                if (scene.isLoaded)
                {
                    SceneManager.SetActiveScene(gameObject.scene);
                    var op = SceneManager.UnloadSceneAsync(scene);
                    while (op != null && !op.isDone) yield return null;
                }
                var rig = PlayerRig.Instance;
                if (rig != null && rig.origin != null)
                    rig.origin.transform.SetPositionAndRotation(roomRigPos, roomRigRot);
                Underwater = false;
            }

            var env = EnvironmentModeController.Instance;
            env?.ApplyRoomMode(env.ShouldUsePassthrough());
            AudioService.PlayMusic(Sfx.MenuMusicLoop);

            var gm = GameManager.Instance;
            if (gm != null)
            {
                if (then == GameState.Menu) gm.SetState(GameState.Menu);
                else gm.StartNewRun();
            }

            yield return new WaitForSeconds(0.15f);
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeTo(0f, 0.8f);
            busy = false;
        }
    }
}
