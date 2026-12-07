using UnityEngine;

namespace PearlHunters.Environment
{
    /// <summary>Cheap procedural animation: sway (kelp, fans), bob, spin and pulse. No Animator needed.</summary>
    public class AmbientMotion : MonoBehaviour
    {
        public enum Mode { Sway, Bob, Spin, Pulse }

        public Mode mode = Mode.Sway;
        public float amount = 6f;
        public float speed = 0.5f;
        public Vector3 axis = Vector3.forward;
        public bool randomPhase = true;

        Vector3 basePos;
        Quaternion baseRot;
        Vector3 baseScale;
        float phase;

        void Start()
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            baseScale = transform.localScale;
            if (randomPhase) phase = Random.value * 10f;
        }

        void Update()
        {
            float s = Mathf.Sin((Time.time + phase) * speed * Mathf.PI * 2f);
            switch (mode)
            {
                case Mode.Sway:
                    float s2 = Mathf.Sin((Time.time + phase) * speed * 1.7f * Mathf.PI * 2f) * 0.35f;
                    transform.localRotation = baseRot * Quaternion.AngleAxis((s + s2) * amount, axis);
                    break;
                case Mode.Bob:
                    transform.localPosition = basePos + axis.normalized * s * amount;
                    break;
                case Mode.Spin:
                    transform.Rotate(axis, amount * speed * Time.deltaTime * 60f, Space.Self);
                    break;
                case Mode.Pulse:
                    transform.localScale = baseScale * (1f + s * amount);
                    break;
            }
        }
    }
}
