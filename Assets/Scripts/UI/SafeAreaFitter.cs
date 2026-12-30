using UnityEngine;

namespace ECricket {
    /// Keeps a root canvas inside the device safe area (notches/cutouts; Android 15+ edge-to-edge).
    public class SafeAreaFitter : MonoBehaviour {
        private Rect _applied = new Rect(-1, -1, -1, -1);

        private void OnEnable() { Apply(); }
        private void Update() { if (_applied != Screen.safeArea) Apply(); }

        private void Apply() {
            var rt = transform as RectTransform;
            if (rt == null) return;
            Rect sa = Screen.safeArea;
            _applied = sa;
            Vector2 min = sa.position, max = sa.position + sa.size;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }
}
