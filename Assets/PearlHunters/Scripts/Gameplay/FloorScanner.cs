using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace PearlHunters
{
    /// <summary>
    /// Scan step: finds the floor (AR plane detection with passthrough, or the virtual room),
    /// then anchors the portal about 2 m in front of the player with the guide beside it.
    /// </summary>
    public class FloorScanner : MonoBehaviour
    {
        public static FloorScanner Instance { get; private set; }

        public float requiredArea = 1.0f;
        public float passthroughTimeout = 25f;
        public float virtualScanSeconds = 0.3f;   // (unused: the virtual room needs no scan)
        public float portalDistance = 2f;
        public float guideOffset = 0.95f;
        public Vector2 virtualRoomHalfExtents = new Vector2(2.2f, 2.2f);

        /// <summary>0..1 scan progress for the UI.</summary>
        public float Progress { get; private set; }
        public bool Scanning { get; private set; }
        public static event Action<float> ProgressChanged;

        Coroutine routine;
        static bool askedToScan;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.StateChanged += OnState;
        }

        void OnState(GameState from, GameState to)
        {
            if (to == GameState.Scan)
            {
                if (routine != null) StopCoroutine(routine);
                routine = StartCoroutine(Scan());
            }
            else if (to == GameState.Menu)
            {
                if (routine != null) StopCoroutine(routine);
                Scanning = false;
                var env = EnvironmentModeController.Instance;
                if (env != null) env.ApplyRoomMode(env.ShouldUsePassthrough());
                PortalController.Instance?.Show(false);
                GuideSpirit.Instance?.Show(false);
            }
        }

        IEnumerator Scan()
        {
            Scanning = true;
            SetProgress(0f);
            var env = EnvironmentModeController.Instance;
            bool passthrough = env != null && env.ShouldUsePassthrough();
            env?.ApplyRoomMode(passthrough);
            PortalController.Instance?.Show(false);
            GuideSpirit.Instance?.Show(false);
            // Only a real room needs scanning. In the virtual majlis the floor is known, so there is nothing to ask:
            // go straight to Bu Saeed. With passthrough, ask once per session (a re-run reuses the same room).
            if (passthrough && !askedToScan) { askedToScan = true; Narrator.Say("scan", interrupt: true); }

            var rig = PlayerRig.Instance;
            float floorY = rig != null ? rig.FloorY : 0f;
            float playRadius = virtualRoomHalfExtents.x;
            Vector3 center = rig != null ? rig.HeadPosition : Vector3.zero;

            if (passthrough && env.planeManager != null)
            {
                env.SetPlanesVisible(true);
                float t = 0f;
                ARPlane best = null;
                while (t < passthroughTimeout)
                {
                    while (GameManager.Instance != null && GameManager.Instance.IsPaused) yield return null;
                    best = BestFloor(env.planeManager);
                    float area = best != null ? best.size.x * best.size.y : 0f;
                    SetProgress(Mathf.Clamp01(Mathf.Max(area / requiredArea, t / passthroughTimeout * 0.3f)));
                    if (area >= requiredArea) break;
                    t += Time.deltaTime;
                    yield return null;
                }

                if (best != null)
                {
                    floorY = best.center.y;
                    playRadius = Mathf.Clamp(Mathf.Min(best.size.x, best.size.y) * 0.5f, 1.2f, 2.5f);
                }
                else
                {
                    // Spec fallback: if passthrough or floor scan fails, switch to the virtual room.
                    Debug.LogWarning("[PearlHunters] No floor found, using the virtual room.");
                    env.ApplyRoomMode(false);
                    passthrough = false;
                }
                env.SetPlanesVisible(false);
            }
            else
            {
                for (float t = 0; t < 0.3f; t += Time.deltaTime)   // virtual room: nothing to find, just settle
                {
                    SetProgress(t / 0.3f);
                    yield return null;
                }
            }

            SetProgress(1f);
            if (rig != null) center = rig.HeadPosition;

            var fwd = rig != null ? rig.HeadForwardFlat : Vector3.forward;
            var portalPos = new Vector3(center.x, floorY, center.z) + fwd * portalDistance;
            if (!passthrough) portalPos = ClampToRoom(portalPos, floorY);

            var portal = PortalController.Instance;
            if (portal != null)
            {
                portal.Show(true);
                portal.PlaceAt(portalPos, center);
            }
            var guide = GuideSpirit.Instance;
            if (guide != null)
            {
                var right = Vector3.Cross(Vector3.up, (center - portalPos).normalized);
                guide.Show(true);
                guide.PlaceAt(portalPos - right * guideOffset);
                // Bu Saeed's gahwa tray sits on the floor just in front of him, towards the player.
                var guideFloor = guide.transform.position;
                var toPlayer = new Vector3(center.x, floorY, center.z) - guideFloor; toPlayer.y = 0;
                var trayPos = guideFloor + toPlayer.normalized * 0.6f;
                trayPos.y = floorY;
                // Keep the tray clear of the portal ring (ring radius 0.62 m + tray radius 0.3 m).
                var fromPortal = trayPos - portalPos; fromPortal.y = 0;
                if (fromPortal.magnitude < 1.05f)
                    trayPos = new Vector3(portalPos.x, floorY, portalPos.z) + (fromPortal.sqrMagnitude > 1e-4f ? fromPortal.normalized : -right) * 1.05f;
                trayPos.y = SurfaceTop(trayPos, floorY);   // on the rug, not sunk into it
                Environment.GahwaSet.Instance?.Place(trayPos, center);
            }

            ClueDirector.Instance?.SetPlayArea(new Vector3(center.x, floorY, center.z), playRadius);
            BoundaryWarning.SetArea(new Vector3(center.x, floorY, center.z), playRadius + 0.4f);
            AudioService.Play2D(Sfx.ScanComplete, 0.7f);
            Scanning = false;
            routine = null;
            yield return new WaitForSeconds(0.4f);
            GameManager.Instance?.OnScanComplete();
        }

        /// <summary>Top of whatever flat floor covering (rug, mat) lies under a point, else the floor.</summary>
        static float SurfaceTop(Vector3 p, float floorY)
        {
            float top = floorY;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var n = r.name;
                if (n.IndexOf("Rug", System.StringComparison.OrdinalIgnoreCase) < 0 && n.IndexOf("Carpet", System.StringComparison.OrdinalIgnoreCase) < 0
                    && n.IndexOf("Mat", System.StringComparison.Ordinal) != 0) continue;
                var b = r.bounds;
                if (b.size.y > 0.1f || p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
                if (b.max.y > top && b.max.y < floorY + 0.1f) top = b.max.y;
            }
            return top + 0.002f;
        }

        Vector3 ClampToRoom(Vector3 p, float floorY)
        {
            var c = transform.position;
            p.x = Mathf.Clamp(p.x, c.x - virtualRoomHalfExtents.x + 0.8f, c.x + virtualRoomHalfExtents.x - 0.8f);
            p.z = Mathf.Clamp(p.z, c.z - virtualRoomHalfExtents.y + 0.8f, c.z + virtualRoomHalfExtents.y - 0.8f);
            p.y = floorY;
            return p;
        }

        static ARPlane BestFloor(ARPlaneManager mgr)
        {
            ARPlane best = null;
            float bestArea = 0f;
            foreach (var p in mgr.trackables)
            {
                if (p.alignment != PlaneAlignment.HorizontalUp) continue;
                bool isFloor = (p.classifications & PlaneClassifications.Floor) != 0 || p.classifications == PlaneClassifications.None;
                if (!isFloor) continue;
                float a = p.size.x * p.size.y;
                if (best == null || a > bestArea || p.center.y < best.center.y - 0.3f) { best = p; bestArea = a; }
            }
            return best;
        }

        void SetProgress(float p)
        {
            Progress = p;
            ProgressChanged?.Invoke(p);
        }
    }
}
