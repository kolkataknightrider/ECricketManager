using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// On-device error overlay: any logged Error/Exception becomes visible red text.
    /// Guarantees the game is never a silent black screen — failures are readable on the phone.
    [DefaultExecutionOrder(-1100)]
    public class BootGuard : MonoBehaviour {
        public static BootGuard I;
        private Text _text;
        private int _count;

        private void Awake() {
            // CRITICAL: this component sits on its OWN GameObject (see SceneFactory).
            // A duplicate instance destroys ONLY itself — never a shared boot object
            // carrying the scene's UI bootstrap (that bug wiped every scene after MainMenu).
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            var go = new GameObject("BootGuardCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var holder = new GameObject("errText", typeof(RectTransform), typeof(Text));
            holder.transform.SetParent(go.transform, false);
            var rt = holder.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(10, -150); rt.offsetMax = new Vector2(-10, -6);
            _text = holder.GetComponent<Text>();
            _text.font = UIFactory.DefaultFont();
            _text.fontSize = 22;
            _text.color = new Color(1f, 0.3f, 0.22f, 0.95f);
            _text.alignment = TextAnchor.UpperLeft;
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.verticalOverflow = VerticalWrapMode.Overflow;
            _text.supportRichText = false;
            _text.raycastTarget = false;
            Application.logMessageReceived += OnLog;
        }

        private void OnDestroy() { Application.logMessageReceived -= OnLog; }

        private void OnLog(string condition, string stackTrace, LogType type) {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (++_count > 8 || _text == null) return;
            string msg = condition != null && condition.Length > 320 ? condition.Substring(0, 320) : condition;
            _text.text = (_text.text.Length > 0 ? _text.text + "\n" : "") + msg;
        }
    }
}
