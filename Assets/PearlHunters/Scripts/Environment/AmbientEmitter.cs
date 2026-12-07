using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>A positioned 3D ambient loop (water rumble, bubbles, creaking wreck, portal hum).</summary>
    public class AmbientEmitter : MonoBehaviour
    {
        public Sfx loop = Sfx.UnderwaterAmbienceLoop;
        [Range(0, 1)] public float volume = 0.5f;
        public float minDistance = 1f;
        public float maxDistance = 15f;
        [Range(0.5f, 2f)] public float pitch = 1f;

        void Start()
        {
            var src = AudioService.AttachLoop(gameObject, loop, volume, minDistance, maxDistance, false);
            src.pitch = pitch;
            src.time = Random.Range(0f, Mathf.Max(0f, src.clip.length - 0.1f));
            src.Play();
        }
    }
}
