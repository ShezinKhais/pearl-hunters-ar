using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// The pearl-diver guide. Slowly turns to face the player, stands still on the ground (gestures come from
    /// GuideGestures), lip-syncs and blinks through the face blendshapes, and glows brighter while speaking. Follows the player into the underwater scene.
    /// </summary>
    public class GuideSpirit : MonoBehaviour
    {
        public static GuideSpirit Instance { get; private set; }

        public Transform body;
        public Transform mouth;
        public GlowVisual glow;
        public ParticleSystem motes;
        public float turnSpeed = 1.5f;
        public float bobHeight = 0f;     // he used to float; now he stands and talks with his hands
        public float bobSpeed = 0.6f;
        public float floatHeight = 0f;

        public Vector3 MouthPosition => mouth != null ? mouth.position : transform.position + Vector3.up * 1.6f;

        bool speaking;
        SkinnedMeshRenderer[] mouths;
        Transform mouthShape;
        Vector3 mouthRest;
        int[] mouthIndex;
        float speakBlend;
        Vector3 bodyBase;
        GuideGestures gestures;
        SkinnedMeshRenderer face;
        int jawIdx = -1, ahIdx = -1, blinkL = -1, blinkR = -1, smileL = -1, smileR = -1;
        float nextBlink, blinkT = -1f, jawSmoothed;

        void Awake()
        {
            Instance = this;
            if (body == null) body = transform;
            bodyBase = body.localPosition;
            // the face and beard carry a "MouthOpen" blendshape (busaeed.py): lip-sync drives it
            var all = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var list = new System.Collections.Generic.List<SkinnedMeshRenderer>();
            var idx = new System.Collections.Generic.List<int>();
            foreach (var r in all)
            {
                int i = r.sharedMesh != null ? r.sharedMesh.GetBlendShapeIndex("MouthOpen") : -1;
                if (i >= 0) { list.Add(r); idx.Add(i); }
            }
            mouths = list.ToArray(); mouthIndex = idx.ToArray();
            gestures = GetComponentInChildren<GuideGestures>(true);
            foreach (var r in all)
            {
                var m = r.sharedMesh;
                if (m == null || Shape(m, "AK_25_JawOpen") < 0) continue;
                face = r;
                jawIdx = Shape(m, "AK_25_JawOpen"); ahIdx = Shape(m, "AA_VI_10_aa");
                blinkL = Shape(m, "AK_09_EyeBlinkLeft"); blinkR = Shape(m, "AK_10_EyeBlinkRight");
                smileL = Shape(m, "AK_44_MouthSmileLeft"); smileR = Shape(m, "AK_45_MouthSmileRight");
                break;
            }
            nextBlink = Random.Range(1.5f, 4f);
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Mouth" && t.GetComponent<Renderer>() != null) { mouthShape = t; mouthRest = t.localScale; break; }
        }

        /// <summary>Blendshape index by name; FBX import prefixes names with the channel ("blendShape1.AK_25_JawOpen").</summary>
        public static int Shape(Mesh m, string name)
        {
            int i = m.GetBlendShapeIndex(name);
            if (i >= 0) return i;
            for (int k = 0; k < m.blendShapeCount; k++)
                if (m.GetBlendShapeName(k).EndsWith("." + name)) return k;
            return -1;
        }

        void DriveFace()
        {
            // jaw follows the voice loudness, smoothed so it doesn't chatter; a little "ah" shape rounds the lips
            float target = speaking ? Narrator.MouthOpen : 0f;
            jawSmoothed = Mathf.Lerp(jawSmoothed, target, 1f - Mathf.Exp(-Time.deltaTime * 18f));
            if (jawIdx >= 0) face.SetBlendShapeWeight(jawIdx, jawSmoothed * 70f);
            if (ahIdx >= 0) face.SetBlendShapeWeight(ahIdx, jawSmoothed * 45f);
            float warm = 12f + 8f * speakBlend;   // a faint, kind smile
            if (smileL >= 0) face.SetBlendShapeWeight(smileL, warm);
            if (smileR >= 0) face.SetBlendShapeWeight(smileR, warm);
            // natural blinking every few seconds
            if (blinkT < 0f && Time.time >= nextBlink) blinkT = 0f;
            float b = 0f;
            if (blinkT >= 0f)
            {
                blinkT += Time.deltaTime;
                b = Mathf.Clamp01(1f - Mathf.Abs(blinkT / 0.08f - 1f));
                if (blinkT > 0.16f) { blinkT = -1f; nextBlink = Time.time + Random.Range(2f, 5.5f); }
            }
            if (blinkL >= 0) face.SetBlendShapeWeight(blinkL, b * 100f);
            if (blinkR >= 0) face.SetBlendShapeWeight(blinkR, b * 100f);
        }

        /// <summary>Jaw weight 0..100 from the voice loudness (pure, for tests).</summary>
        public static float JawWeight(float mouthOpen) => Mathf.Clamp01(mouthOpen) * 100f;

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void SetSpeaking(bool on) => speaking = on;

        public void Show(bool on)
        {
            gameObject.SetActive(on);
        }

        /// <summary>Stands the guide on the floor at a position, facing the player.</summary>
        public void PlaceAt(Vector3 floorPos)
        {
            transform.position = floorPos;
            var rig = PlayerRig.Instance;
            if (rig != null)
            {
                var to = rig.HeadPosition - floorPos; to.y = 0;
                if (to.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(to);
            }
        }

        void Update()
        {
            var rig = PlayerRig.Instance;
            if (rig != null)
            {
                var to = rig.HeadPosition - transform.position; to.y = 0;
                if (to.sqrMagnitude > 1e-4f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * turnSpeed);
            }

            speakBlend = Mathf.MoveTowards(speakBlend, speaking ? 1f : 0f, Time.deltaTime * 3f);
            float bob = bobHeight > 0f ? Mathf.Sin(Time.time * bobSpeed * Mathf.PI * 2f) * bobHeight : 0f;
            body.localPosition = bodyBase + Vector3.up * (floatHeight + bob);
            if (gestures != null) gestures.SetSpeaking(speaking);
            if (face != null) DriveFace();
            if (glow != null) glow.SetIntensity(Mathf.Lerp(0.35f, 0.9f, speakBlend));
            if (mouthShape != null)
            {
                // a stylized mouth: a thin closed line at rest, opening with each syllable
                float open = speaking ? Narrator.MouthOpen : 0f;
                mouthShape.localScale = new Vector3(mouthRest.x * Mathf.Lerp(0.85f, 1f, open), mouthRest.y * Mathf.Lerp(0.12f, 1f, open), mouthRest.z);
            }
            if (mouths != null)
            {
                float w = JawWeight(speaking ? Narrator.MouthOpen : 0f);
                for (int i = 0; i < mouths.Length; i++) mouths[i].SetBlendShapeWeight(mouthIndex[i], w);
            }
        }
    }
}
