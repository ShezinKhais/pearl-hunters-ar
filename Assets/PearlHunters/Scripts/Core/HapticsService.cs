using System.Collections;
using UnityEngine;

namespace PearlHunters
{
    public enum HapticPattern
    {
        Tick,          // pick up / store / UI press
        Correct,       // correct puzzle tile: one clean pulse
        Wrong,         // wrong tile: double buzz
        Combine,       // items combined: rising triple
        PortalOpen,    // long rising rumble
        ChestOpen,     // three heavy knocks then a long swell
        Teleport,      // short soft whoosh
        FactUnlock     // two light taps
    }

    /// <summary>
    /// Plays distinct vibration patterns on the controllers, scaled by the player's haptic strength.
    /// </summary>
    public class HapticsService : MonoBehaviour
    {
        public static HapticsService Instance { get; private set; }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        static float Strength
        {
            get
            {
                var gm = GameManager.Instance;
                if (gm == null) return 1f;
                return gm.IsPaused ? 0f : gm.Settings.hapticStrength;
            }
        }

        public static void Pulse(Hand hand, float amplitude, float duration)
        {
            var rig = PlayerRig.Instance;
            float a = Mathf.Clamp01(amplitude * Strength);
            if (rig == null || a <= 0.001f) return;
            if (hand != Hand.Right && rig.leftHaptics != null) rig.leftHaptics.SendHapticImpulse(a, duration);
            if (hand != Hand.Left && rig.rightHaptics != null) rig.rightHaptics.SendHapticImpulse(a, duration);
        }

        public static void Play(HapticPattern p, Hand hand = Hand.Both)
        {
            if (Instance == null) { Pulse(hand, 0.5f, 0.1f); return; }
            Instance.StartCoroutine(Instance.Run(p, hand));
        }

        IEnumerator Run(HapticPattern p, Hand hand)
        {
            switch (p)
            {
                case HapticPattern.Tick:
                    Pulse(hand, 0.35f, 0.04f);
                    break;
                case HapticPattern.Correct:
                    Pulse(hand, 0.6f, 0.12f);
                    break;
                case HapticPattern.Wrong:
                    Pulse(hand, 0.85f, 0.08f);
                    yield return new WaitForSeconds(0.14f);
                    Pulse(hand, 0.85f, 0.08f);
                    break;
                case HapticPattern.Combine:
                    for (int i = 0; i < 3; i++)
                    {
                        Pulse(hand, 0.3f + i * 0.25f, 0.06f);
                        yield return new WaitForSeconds(0.09f);
                    }
                    break;
                case HapticPattern.PortalOpen:
                    for (int i = 0; i < 14; i++)
                    {
                        Pulse(Hand.Both, Mathf.Lerp(0.15f, 1f, i / 13f), 0.1f);
                        yield return new WaitForSeconds(0.09f);
                    }
                    break;
                case HapticPattern.ChestOpen:
                    for (int i = 0; i < 3; i++)
                    {
                        Pulse(Hand.Both, 1f, 0.07f);
                        yield return new WaitForSeconds(0.22f);
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        Pulse(Hand.Both, Mathf.Lerp(0.8f, 0.1f, i / 9f), 0.1f);
                        yield return new WaitForSeconds(0.09f);
                    }
                    break;
                case HapticPattern.Teleport:
                    Pulse(hand, 0.25f, 0.15f);
                    break;
                case HapticPattern.FactUnlock:
                    Pulse(hand, 0.3f, 0.04f);
                    yield return new WaitForSeconds(0.1f);
                    Pulse(hand, 0.45f, 0.04f);
                    break;
            }
        }
    }
}
