using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace PearlHunters.UI
{
    /// <summary>
    /// Builds world-space uGUI for XR in code: canvases, rounded panels, buttons, sliders, toggles.
    /// All sizes are in canvas pixels; 1 px = 1 mm by default.
    /// </summary>
    public static class UIFactory
    {
        public const float MetersPerPixel = 0.0008f;
        static Sprite rounded, roundedSmall, circle;

        public static Sprite Rounded => rounded ??= MakeRounded(64, 18);
        public static Sprite RoundedSmall => roundedSmall ??= MakeRounded(32, 8);
        public static Sprite Circle => circle ??= MakeRounded(64, 32, 0);

        static Sprite MakeRounded(int size, int radius, int borderOverride = -1)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radius - d + 0.5f);
                if (radius == 0) a = 1f;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            int b = borderOverride >= 0 ? borderOverride : radius + 1;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        public static Canvas WorldCanvas(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;
            scaler.referencePixelsPerUnit = 100f;
            go.AddComponent<TrackedDeviceGraphicRaycaster>();
            go.AddComponent<CanvasGroup>();
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one * MetersPerPixel;
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        public static Image Panel(Transform parent, Vector2 size, ThemeRole bg = ThemeRole.PanelBackground, bool border = true)
        {
            var rt = Rect("Panel", parent);
            rt.sizeDelta = size;
            if (border)
            {
                var b = rt.gameObject.AddComponent<Image>();
                b.sprite = Rounded; b.type = Image.Type.Sliced;
                Themed.Apply(b, ThemeRole.PanelBorder);
                var inner = Rect("Fill", rt);
                Stretch(inner, 3f);
                var img = inner.gameObject.AddComponent<Image>();
                img.sprite = Rounded; img.type = Image.Type.Sliced;
                Themed.Apply(img, bg);
                return img;
            }
            var p = rt.gameObject.AddComponent<Image>();
            p.sprite = Rounded; p.type = Image.Type.Sliced;
            Themed.Apply(p, bg);
            return p;
        }

        public static VerticalLayoutGroup Column(Transform parent, float spacing = 18f, int pad = 36, TextAnchor align = TextAnchor.UpperCenter)
        {
            var rt = Rect("Column", parent);
            Stretch(rt);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup Row(Transform parent, float height, float spacing = 16f)
        {
            var rt = Rect("Row", parent);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            Layout(rt.gameObject, height);
            return h;
        }

        public static LayoutElement Layout(GameObject go, float height, float width = -1f, float flex = -1f)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            if (width > 0) le.preferredWidth = width;
            if (flex >= 0) le.flexibleWidth = flex;
            return le;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float size, ThemeRole role = ThemeRole.Body,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            var rt = Rect("Label", parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.fontStyle = style;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            Themed.Apply(t, role);
            return t;
        }

        public static Button Button(Transform parent, string text, UnityAction onClick, bool primary = false, float height = 84f, float fontSize = 34f)
        {
            var rt = Rect("Button_" + text, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Rounded; img.type = Image.Type.Sliced;
            Themed.Apply(img, primary ? ThemeRole.PrimaryButton : ThemeRole.SecondaryButton);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            colors.colorMultiplier = 1.2f;
            colors.fadeDuration = 0.08f;
            b.colors = colors;
            var lbl = Label(rt, text, fontSize, primary ? ThemeRole.PrimaryButtonText : ThemeRole.SecondaryButtonText, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(lbl.rectTransform, 8f);
            b.onClick.AddListener(() =>
            {
                AudioService.Play2D(Sfx.UiClick, 0.7f);
                HapticsService.Play(HapticPattern.Tick, Hand.Both);
            });
            if (onClick != null) b.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<UIHoverFeedback>();
            Layout(rt.gameObject, height);
            return b;
        }

        public static void SetButtonText(Button b, string text)
        {
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            if (t != null) t.text = text;
        }

        public static Slider Slider(Transform parent, string label, float min, float max, float value, Action<float> onChange, Func<float, string> format = null)
        {
            var row = Rect("Slider_" + label, parent);
            Layout(row.gameObject, 70f);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 18; h.childControlHeight = true; h.childControlWidth = true; h.childForceExpandHeight = true; h.childForceExpandWidth = false;
            h.childAlignment = TextAnchor.MiddleLeft;

            var lbl = Label(row, label, 30f, ThemeRole.Body, TextAlignmentOptions.MidlineLeft);
            Layout(lbl.gameObject, 70f, 300f, 0f);

            var sRoot = Rect("Slider", row);
            Layout(sRoot.gameObject, 70f, 420f, 1f);
            var bg = Rect("Track", sRoot);
            bg.anchorMin = new Vector2(0, 0.38f); bg.anchorMax = new Vector2(1, 0.62f); bg.offsetMin = bg.offsetMax = Vector2.zero;
            var bgImg = bg.gameObject.AddComponent<Image>(); bgImg.sprite = RoundedSmall; bgImg.type = Image.Type.Sliced;
            Themed.Apply(bgImg, ThemeRole.Track);
            var fillArea = Rect("Fill Area", sRoot);
            fillArea.anchorMin = new Vector2(0, 0.38f); fillArea.anchorMax = new Vector2(1, 0.62f); fillArea.offsetMin = new Vector2(6, 0); fillArea.offsetMax = new Vector2(-6, 0);
            var fill = Rect("Fill", fillArea);
            fill.sizeDelta = Vector2.zero;
            var fillImg = fill.gameObject.AddComponent<Image>(); fillImg.sprite = RoundedSmall; fillImg.type = Image.Type.Sliced;
            Themed.Apply(fillImg, ThemeRole.Fill);
            var handleArea = Rect("Handle Area", sRoot);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(20, 0); handleArea.offsetMax = new Vector2(-20, 0);
            var handle = Rect("Handle", handleArea);
            handle.sizeDelta = new Vector2(44, 0);
            var hImg = handle.gameObject.AddComponent<Image>(); hImg.sprite = Circle;
            Themed.Apply(hImg, ThemeRole.Title);

            var s = sRoot.gameObject.AddComponent<Slider>();
            s.fillRect = fill;
            s.handleRect = handle;
            s.targetGraphic = hImg;
            s.minValue = min; s.maxValue = max;
            s.SetValueWithoutNotify(value);

            var val = Label(row, "", 28f, ThemeRole.Muted, TextAlignmentOptions.MidlineRight);
            Layout(val.gameObject, 70f, 110f, 0f);
            format ??= v => Mathf.RoundToInt(v * 100f) + "%";
            val.text = format(value);
            s.onValueChanged.AddListener(v => { val.text = format(v); onChange?.Invoke(v); });
            return s;
        }

        /// <summary>An on/off switch: the label on the left and a sliding pill on the right that turns teal
        /// when on, so the state reads at a glance (and not only from the words).</summary>
        public static Button Toggle(Transform parent, string label, bool value, Action<bool> onChange)
        {
            bool state = value;
            Button b = null;
            Image pill = null, knob = null;
            TextMeshProUGUI stateText = null;
            void Show()
            {
                Themed.Apply(pill, state ? ThemeRole.Fill : ThemeRole.Muted);      // off: a grey pill with a dark knob
                Themed.Apply(knob, state ? ThemeRole.Body : ThemeRole.PanelBackground);
                var k = knob.rectTransform;
                k.anchorMin = k.anchorMax = new Vector2(state ? 1f : 0f, 0.5f);
                k.pivot = new Vector2(state ? 1f : 0f, 0.5f);
                k.anchoredPosition = new Vector2(state ? -4f : 4f, 0f);
                stateText.text = state ? "On" : "Off";
            }
            b = Button(parent, label, () =>
            {
                state = !state;
                Show();
                onChange?.Invoke(state);
            }, false, 70f, 30f);
            var lbl = b.GetComponentInChildren<TextMeshProUGUI>();
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            lbl.rectTransform.offsetMin = new Vector2(24f, 8f);
            lbl.rectTransform.offsetMax = new Vector2(-150f, -8f);
            var p = Rect("Switch", b.transform);
            p.anchorMin = p.anchorMax = new Vector2(1f, 0.5f);
            p.pivot = new Vector2(1f, 0.5f);
            p.sizeDelta = new Vector2(76f, 38f);
            p.anchoredPosition = new Vector2(-18f, 0f);
            pill = p.gameObject.AddComponent<Image>(); pill.sprite = Rounded; pill.type = Image.Type.Sliced; pill.pixelsPerUnitMultiplier = 0.95f; pill.raycastTarget = false;
            var kr = Rect("Knob", p);
            kr.sizeDelta = new Vector2(30f, 30f);
            knob = kr.gameObject.AddComponent<Image>(); knob.sprite = Circle; knob.raycastTarget = false;
            stateText = Label(b.transform, "", 24f, ThemeRole.Muted, TextAlignmentOptions.MidlineRight);
            var st = stateText.rectTransform;
            st.anchorMin = new Vector2(1f, 0f); st.anchorMax = new Vector2(1f, 1f); st.pivot = new Vector2(1f, 0.5f);
            st.sizeDelta = new Vector2(56f, 0f); st.anchoredPosition = new Vector2(-104f, 0f);
            Show();
            return b;
        }

        /// <summary>Switches a button between the gold primary and the navy secondary look.</summary>
        public static void SetButtonStyle(Button b, bool primary)
        {
            if (b == null) return;
            if (b.targetGraphic is Image img) Themed.Apply(img, primary ? ThemeRole.PrimaryButton : ThemeRole.SecondaryButton);
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            if (t != null) Themed.Apply(t, primary ? ThemeRole.PrimaryButtonText : ThemeRole.SecondaryButtonText);
        }

        /// <summary>A thin gold rule with a pearl at its centre, to separate a panel's heading from its content.</summary>
        public static RectTransform Divider(Transform parent, float width = 360f)
        {
            var holder = Rect("Divider", parent);
            Layout(holder.gameObject, 22f);
            var line = Rect("Line", holder);
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
            line.sizeDelta = new Vector2(width, 3f);
            var li = line.gameObject.AddComponent<Image>(); li.raycastTarget = false;
            Themed.Apply(li, ThemeRole.PanelBorder);
            var pearl = Rect("Pearl", holder);
            pearl.anchorMin = pearl.anchorMax = new Vector2(0.5f, 0.5f);
            pearl.sizeDelta = new Vector2(16f, 16f);
            var pi = pearl.gameObject.AddComponent<Image>(); pi.sprite = Circle; pi.raycastTarget = false;
            Themed.Apply(pi, ThemeRole.Body);
            return holder;
        }

        /// <summary>A small left-aligned heading that groups the controls under it.</summary>
        public static TextMeshProUGUI Section(Transform parent, string text)
        {
            var t = Label(parent, text.ToUpperInvariant(), 24f, ThemeRole.Accent, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            t.characterSpacing = 6f;
            Layout(t.gameObject, 40f);
            return t;
        }

        public static Image ProgressBar(Transform parent, float height, out Image fill)
        {
            var rt = Rect("Progress", parent);
            Layout(rt.gameObject, height);
            var bg = rt.gameObject.AddComponent<Image>(); bg.sprite = RoundedSmall; bg.type = Image.Type.Sliced;
            Themed.Apply(bg, ThemeRole.Track);
            var f = Rect("Fill", rt);
            f.anchorMin = Vector2.zero; f.anchorMax = new Vector2(0, 1); f.offsetMin = f.offsetMax = Vector2.zero;
            fill = f.gameObject.AddComponent<Image>(); fill.sprite = RoundedSmall; fill.type = Image.Type.Sliced;
            Themed.Apply(fill, ThemeRole.Fill);
            return bg;
        }

        public static void SetProgress(Image fill, float p)
        {
            if (fill == null) return;
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(p), 1);
        }
    }
}
