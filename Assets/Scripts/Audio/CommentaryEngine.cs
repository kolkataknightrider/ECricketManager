using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    /// Natural commentary line selection (EN + Hinglish) with anti-repetition memory.
    /// Optional pre-generated voice clips can be dropped into Resources/Commentary/{en|hi}.
    public class CommentaryEngine {
        private Dictionary<string, List<string>> _en = new Dictionary<string, List<string>>();
        private Dictionary<string, List<string>> _hi = new Dictionary<string, List<string>>();
        private Dictionary<string, Queue<int>> _recent = new Dictionary<string, Queue<int>>();
        private Rng _rng = new Rng();

        public void Load() {
            _en = LoadDict("ECricket/commentary_en");
            _hi = LoadDict("ECricket/commentary_hinglish");
        }
        private Dictionary<string, List<string>> LoadDict(string path) {
            var d = new Dictionary<string, List<string>>();
            var ta = Resources.Load<TextAsset>(path);
            if (ta == null) return d;
            var obj = MiniJson.ParseObject(ta.text);
            if (obj == null) return d;
            foreach (var kv in obj) {
                var list = new List<string>();
                var arr = MiniJson.AsList(kv.Value);
                if (arr != null) foreach (var item in arr) { var s = item as string; if (s != null) list.Add(s); }
                d[kv.Key] = list;
            }
            return d;
        }

        /// Returns the formatted line; also raises Comment via UI hook.
        public string Speak(string ev, Dictionary<string, string> vars) {
            string lang = SettingsManager.I != null ? SettingsManager.I.Data.language : "en";
            var table = lang == "hi" && _hi.ContainsKey(ev) ? _hi[ev] : (_en.ContainsKey(ev) ? _en[ev] : null);
            if ((table == null || table.Count == 0) && _en.ContainsKey(ev)) table = _en[ev];
            if (table == null || table.Count == 0) return "";
            Queue<int> recent;
            if (!_recent.TryGetValue(ev, out recent)) { recent = new Queue<int>(); _recent[ev] = recent; }
            int idx = _rng.Int(0, table.Count);
            int guard = 0;
            while (recent.Contains(idx) && guard++ < table.Count) idx = _rng.Int(0, table.Count);
            recent.Enqueue(idx);
            while (recent.Count > System.Math.Min(3, table.Count - 1)) recent.Dequeue();
            string line = table[idx];
            if (vars != null) foreach (var kv in vars) line = line.Replace("{" + kv.Key + "}", kv.Value);
            if (Comment != null) Comment(line);
            TryPlayClip(ev, lang, idx);
            return line;
        }
        public event System.Action<string> Comment;

        private void TryPlayClip(string ev, string lang, int idx) {
            var clip = Resources.Load<AudioClip>("Commentary/" + lang + "/" + ev + "_" + idx);
            if (clip == null) return;
            if (AudioDirector.I != null) AudioDirector.I.GetComponent<AudioSource>().PlayOneShot(clip,
                SettingsManager.I.Data.masterVolume * SettingsManager.I.Data.commentaryVolume);
        }
    }
}
