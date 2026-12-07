using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PearlHunters.Environment
{
    /// <summary>
    /// The nahham's frame drum on the wreck. Strike it three times (grip, trigger or ray) to start the
    /// crew's work song: the rhythm plays, the crew's refrain "ya mal" answers, and the song fact unlocks.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class DrumMoment : HeritageMoment
    {
        public Transform skin;
        public int hitsToStart = 3;
        public float songSeconds = 16f;

        readonly List<float> hits = new List<float>();
        AudioSource song;
        bool playing;

        protected override void Awake()
        {
            base.Awake();
            var si = GetComponent<XRSimpleInteractable>();
            si.selectEntered.AddListener(_ => Hit());
            si.activated.AddListener(_ => Hit());
        }

        public void Hit()
        {
            if (!IsActive) return;
            AudioService.PlayAt(Sfx.DrumHit, transform.position, 1f, UnityEngine.Random.Range(0.95f, 1.05f));
            HapticsService.Play(HapticPattern.Correct);
            if (skin != null) StartCoroutine(Bounce());
            if (playing) return;
            hits.Add(Time.time);
            hits.RemoveAll(t => Time.time - t > 4f);
            if (hits.Count >= hitsToStart) StartCoroutine(Song());
        }

        IEnumerator Bounce()
        {
            var s = skin.localScale;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.15f)
            {
                skin.localScale = new Vector3(s.x, s.y * (1f - 0.35f * Mathf.Sin(t * Mathf.PI)), s.z);
                yield return null;
            }
            skin.localScale = s;
        }

        IEnumerator Song()
        {
            playing = true;
            hits.Clear();
            if (song == null) song = AudioService.AttachLoop(gameObject, Sfx.NahmaLoop, 0.9f, 1.5f, 18f, false);
            song.Play();
            CompleteMoment("drum_song");
            // The crew's refrain answers twice during the song.
            var refrain = Resources.Load<AudioClip>("PearlHunters/Voice/ar_yamal");
            for (int i = 0; i < 2 && refrain != null; i++)
            {
                yield return new WaitForSeconds(5.5f);
                AudioService.PlayClipAt(refrain, transform.position + Vector3.up * 0.5f, AudioBus.Voice, 0.7f);
            }
            yield return new WaitForSeconds(Mathf.Max(0f, songSeconds - 11f));
            for (float t = 0; t < 1f && song != null; t += Time.deltaTime / 2f)
            {
                AudioService.SetLoopVolume(song, 0.9f * (1f - t));
                yield return null;
            }
            if (song != null) { song.Stop(); AudioService.SetLoopVolume(song, 0.9f); }
            playing = false;
        }
    }
}
