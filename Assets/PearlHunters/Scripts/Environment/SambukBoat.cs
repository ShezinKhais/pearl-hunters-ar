using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>
    /// The pearling sambuk the player sails on. Holds the deck markers from the model, swaps the lateen sail
    /// between set and furled, and drives its spray, wake and sounds from its own speed. JourneyDirector moves it.
    /// </summary>
    public class SambukBoat : MonoBehaviour
    {
        public Transform boardPoint, diveStation, ropeStart, guideSpot, gearMat, helmSpot, deckCenter;
        public GameObject sailSet, sailFurled;
        public ParticleSystem bowSpray, wake;
        public AudioSource creak, water, song;

        public float Speed { get; private set; }
        Vector3 lastPos;
        bool hasLast;

        public void SetSail(bool set)
        {
            if (sailSet != null) sailSet.SetActive(set);
            if (sailFurled != null) sailFurled.SetActive(!set);
        }

        /// <summary>The nahham's song and the crew's answer, heard while the boat is under way.</summary>
        public void SetSinging(bool on)
        {
            if (song == null) return;
            if (on && !song.isPlaying) song.Play();
            AudioService.SetLoopVolume(song, on ? 0.35f : 0f);
        }

        void OnEnable() => hasLast = false;

        void Start()
        {
            if (creak == null) creak = AudioService.AttachLoop(gameObject, Sfx.CreakLoop, 0.12f, 2f, 18f);
            if (water == null) water = AudioService.AttachLoop(gameObject, Sfx.HarbourLoop, 0.15f, 3f, 25f);
            if (song == null) song = AudioService.AttachLoop(gameObject, Sfx.NahmaLoop, 0f, 3f, 25f, false);
        }

        void LateUpdate()
        {
            var p = transform.position;
            if (hasLast && Time.deltaTime > 0f) Speed = Mathf.Lerp(Speed, (p - lastPos).magnitude / Time.deltaTime, Time.deltaTime * 3f);
            lastPos = p; hasLast = true;
            float k = Mathf.Clamp01(Speed / 3f);
            if (bowSpray != null) { var e = bowSpray.emission; e.rateOverTime = 40f * k; }
            if (wake != null) { var e = wake.emission; e.rateOverTime = 25f * k; }
            if (creak != null) AudioService.SetLoopVolume(creak, 0.12f + 0.25f * k);
            if (water != null) AudioService.SetLoopVolume(water, 0.15f + 0.45f * k);
        }
    }
}
