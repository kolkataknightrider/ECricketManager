using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    /// English / Hinglish UI strings. Loaded from Resources JSON via MiniJson.
    public class Localizer {
        public static Localizer I = new Localizer();
        private Dictionary<string, string> _strings = new Dictionary<string, string>();

        public string Language { get { return SettingsManager.I != null ? SettingsManager.I.Data.language : "en"; } }

        public void Load() {
            string file = Language == "hi" ? "ECricket/strings_hinglish" : "ECricket/strings_en";
            var ta = Resources.Load<TextAsset>(file);
            _strings = new Dictionary<string, string>();
            if (ta == null) return;
            var obj = MiniJson.ParseObject(ta.text);
            if (obj == null) return;
            foreach (var kv in obj) {
                var s = kv.Value as string;
                if (s != null) _strings[kv.Key] = s;
            }
        }
        public string T(string key) {
            string v;
            if (_strings.TryGetValue(key, out v)) return v;
            return key;
        }
    }
}
