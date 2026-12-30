using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// Builds uGUI elements in code (no prefabs needed) with the game theme.
    public static class UIFactory {
        public static Font DefaultFont() {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            return f;
        }
        public static Color Panel = new Color(0.06f, 0.07f, 0.10f, 0.92f);
        public static Color PanelLight = new Color(0.11f, 0.13f, 0.19f, 0.95f);
        public static Color Accent = new Color(1f, 0.45f, 0.08f);
        public static Color TextC = new Color(0.92f, 0.94f, 0.97f);
        public static Color Dim = new Color(0.65f, 0.68f, 0.74f);

        public static Canvas RootCanvas(string name) {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<SafeAreaFitter>();
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null) {
                var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.EventSystems.StandaloneInputModule));
            }
            return c;
        }

        public static RectTransform PanelBox(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color? color = null) {
            var go = new GameObject(name, typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            go.GetComponent<Image>().color = color ?? Panel;
            return rt;
        }

        public static Text Label(Transform parent, string name, string text, int size, TextAnchor align = TextAnchor.MiddleLeft, Color? color = null) {
            var go = new GameObject(name, typeof(Text));
            var t = go.GetComponent<Text>();
            t.font = DefaultFont(); t.text = text; t.fontSize = size;
            t.color = color ?? TextC; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.SetParent(parent, false);
            return t;
        }
        public static void Place(Text t, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax) {
            var rt = t.rectTransform;
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        public static Button TextButton(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offMin, Vector2 offMax, System.Action onClick, Color? bg = null, int fontSize = 30) {
            var go = new GameObject(name, typeof(Image), typeof(Button));
            var img = go.GetComponent<Image>();
            img.color = bg ?? PanelLight;
            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
            var txt = Label(rt.transform, "lbl", label, fontSize, TextAnchor.MiddleCenter);
            var trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8, 4); trt.offsetMax = new Vector2(-8, -4);
            b.onClick.AddListener(() => { if (AudioDirector.I != null) AudioDirector.I.Click(); if (onClick != null) onClick(); });
            return b;
        }

        public static ScrollRect ScrollList(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax, out RectTransform content) {
            var root = PanelBox(parent, name, anchorMin, anchorMax, offMin, offMax, new Color(0, 0, 0, 0.25f));
            var go = new GameObject("scroll", typeof(ScrollRect), typeof(Image), typeof(RectMask2D));
            var sr = go.GetComponent<ScrollRect>();
            var srt = go.GetComponent<RectTransform>();
            srt.SetParent(root, false);
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(4, 4); srt.offsetMax = new Vector2(-4, -4);
            go.GetComponent<Image>().color = new Color(0, 0, 0, 0.1f);
            var viewport = new GameObject("vp", typeof(RectTransform)).GetComponent<RectTransform>();
            viewport.SetParent(srt, false);
            viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero; viewport.offsetMax = Vector2.zero;
            var contentGo = new GameObject("content", typeof(RectTransform));
            content = contentGo.GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(4, 0); content.offsetMax = new Vector2(-4, 0);
            sr.viewport = viewport; sr.content = content;
            sr.horizontal = false; sr.scrollSensitivity = 30f;
            return sr;
        }

        public static Toggle BoolToggle(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax, string label, bool value, System.Action<bool> on) {
            var root = PanelBox(parent, name, anchorMin, anchorMax, offMin, offMax, PanelLight);
            var txt = Label(root.transform, "lbl", label, 26, TextAnchor.MiddleLeft);
            Place(txt, new Vector2(0, 0), new Vector2(0.75f, 1), new Vector2(16, 0), new Vector2(0, 0));
            var btnGo = new GameObject("toggle", typeof(Image), typeof(Button));
            var img = btnGo.GetComponent<Image>();
            img.color = value ? Accent : Dim;
            var rt = btnGo.GetComponent<RectTransform>();
            rt.SetParent(root, false);
            rt.anchorMin = new Vector2(0.86f, 0.2f); rt.anchorMax = new Vector2(0.94f, 0.8f);
            var b = btnGo.GetComponent<Button>();
            bool cur = value;
            b.onClick.AddListener(() => {
                cur = !cur;
                img.color = cur ? Accent : Dim;
                if (AudioDirector.I != null) AudioDirector.I.Click();
                on(cur);
            });
            var lab = Label(rt.transform, "v", cur ? "ON" : "OFF", 18, TextAnchor.MiddleCenter, Color.black);
            var lrt = lab.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            return null;
        }

        public static Slider FloatSlider(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax, string label, float value, float min, float max, System.Action<float> on) {
            var root = PanelBox(parent, name, anchorMin, anchorMax, offMin, offMax, PanelLight);
            var txt = Label(root.transform, "lbl", label + ":  " + value.ToString("0.00"), 26, TextAnchor.MiddleLeft);
            Place(txt, new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(16, 0), new Vector2(0, 0));
            var go = new GameObject("slider", typeof(Slider));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(root, false);
            rt.anchorMin = new Vector2(0.02f, 0.12f); rt.anchorMax = new Vector2(0.98f, 0.42f);
            var bg = new GameObject("bg", typeof(Image)).GetComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.4f);
            var bgRt = bg.rectTransform; bgRt.SetParent(rt, false);
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            var fillArea = new GameObject("fa", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(rt, false); fillArea.anchorMin = Vector2.zero; fillArea.anchorMax = Vector2.one;
            var fillGo = new GameObject("fill", typeof(Image));
            var fill = fillGo.GetComponent<Image>(); fill.color = Accent;
            var fillRt = fillGo.GetComponent<RectTransform>(); fillRt.SetParent(fillArea, false);
            var handle = new GameObject("h", typeof(Image));
            var hr = handle.GetComponent<RectTransform>(); hr.SetParent(rt, false);
            hr.sizeDelta = new Vector2(18, 0);
            var s = go.GetComponent<Slider>();
            s.fillRect = fillRt; s.handleRect = hr; s.targetGraphic = fill;
            s.minValue = min; s.maxValue = max; s.value = value;
            s.onValueChanged.AddListener(v => {
                txt.text = label + ":  " + v.ToString("0.00");
                on(v);
            });
            return s;
        }

        public static void Row<T>(RectTransform content, System.Action<RectTransform, int> buildRow, System.Collections.Generic.IList<T> items, float rowHeight) {
            float y = 0f;
            for (int i = 0; i < items.Count; i++) {
                var row = PanelBox(content, "row" + i, new Vector2(0, 1), Vector2.one,
                    new Vector2(0, -y - rowHeight), new Vector2(0, -y), new Color(1, 1, 1, 0.04f + (i % 2) * 0.03f));
                buildRow(row, i);
                y += rowHeight;
            }
            content.sizeDelta = new Vector2(0, y);
        }
    }
}
