using UnityEngine;

namespace ECricket {
    /// Runtime shader lookup with guaranteed non-null result.
    /// URP shaders referenced only via Shader.Find() get STRIPPED from builds
    /// (no material/scene references them) -> Shader.Find returns null ->
    /// new Material(null) throws ArgumentNullException -> scene dies silently.
    /// ECricketBootstrap also writes "keeper" materials into Resources so the
    /// real URP shaders ship; this helper is the safety net on top.
    public static class SafeShader {
        private static Shader _fallback;
        public static Shader Get(params string[] names) {
            foreach (var n in names) {
                if (string.IsNullOrEmpty(n)) continue;
                var s = Shader.Find(n);
                if (s != null) return s;
            }
            if (_fallback == null) {
                _fallback = Shader.Find("UI/Default");            // always in build (uGUI)
                if (_fallback == null) _fallback = Shader.Find("Sprites/Default");
            }
            Debug.LogWarning("[ECricket] requested shaders not found — fallback " + (_fallback != null ? _fallback.name : "NONE"));
            return _fallback;
        }
    }
}
