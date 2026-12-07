using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// Underwater mix: a reverb zone with the Underwater preset, a gentle low-pass on the listener,
    /// a deeper muffle while wearing the fattam, and the distant "ya mal" of a crew echoing now and then.
    /// </summary>
    public class UnderwaterAudio : MonoBehaviour
    {
        public float normalCutoff = 5200f;
        public float muffledCutoff = 650f;
        public Vector2 distantCallInterval = new Vector2(28f, 45f);

        static UnderwaterAudio instance;
        AudioLowPassFilter filter;
        float target;
        float nextCall;

        void OnEnable()
        {
            instance = this;
            var listener = FindAnyObjectByType<AudioListener>();
            if (listener != null)
            {
                filter = listener.GetComponent<AudioLowPassFilter>();
                if (filter == null) filter = listener.gameObject.AddComponent<AudioLowPassFilter>();
                filter.enabled = true;
                filter.cutoffFrequency = 22000f;
            }
            target = normalCutoff;
            nextCall = Time.time + 12f;
        }

        void OnDisable()
        {
            if (filter != null) { filter.cutoffFrequency = 22000f; filter.enabled = false; }
            if (instance == this) instance = null;
        }

        public static void SetMuffled(bool on)
        {
            if (instance != null) instance.target = on ? instance.muffledCutoff : instance.normalCutoff;
        }

        void Update()
        {
            if (filter != null)
                filter.cutoffFrequency = Mathf.Lerp(filter.cutoffFrequency, target, Time.deltaTime * 4f);

            if (Time.time >= nextCall)
            {
                nextCall = Time.time + UnityEngine.Random.Range(distantCallInterval.x, distantCallInterval.y);
                var clip = Resources.Load<AudioClip>("PearlHunters/Voice/ar_yamal");
                var rig = PlayerRig.Instance;
                if (clip != null && rig != null && (Narrator.Instance == null || !Narrator.Instance.IsSpeaking))
                {
                    var dir = Quaternion.Euler(0, UnityEngine.Random.Range(0f, 360f), 0) * Vector3.forward;
                    AudioService.PlayClipAt(clip, rig.HeadPosition + dir * 12f + Vector3.up * 4f, AudioBus.Voice, 0.22f);
                }
            }
        }
    }
}
