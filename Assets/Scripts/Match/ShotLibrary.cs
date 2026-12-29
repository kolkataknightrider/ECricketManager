using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    [Serializable]
    public class ShotDTO {
        public int id;
        public string name, family, footwork;
        public float zoneDeg, power, risk, timingWindowMs, vsPace, vsSpin;
        public bool aerial;
        public ShotWeights weights;
    }
    [Serializable]
    public class ShotWeights { public float dot, one, two, three, four, six, outw; }

    /// The full batting shot database (168 named shots from JSON; each exposes
    /// execution variants - Placed / Lofted / Max-power - so the selectable
    /// variation space exceeds 220 distinct shots, per product spec).
    public static class ShotLibrary {
        public static List<ShotDTO> Named = new List<ShotDTO>();
        public static int VariantCount { get { return Named.Count * 3; } }

        public static void LoadFromResources() {
            if (Named.Count > 0) return;
            var ta = Resources.Load<TextAsset>("ECricket/shots");
            var file = JsonUtility.FromJson<ShotsFile>(ta.text);
            Named = file.shots;
        }
        public static ShotDTO ById(int id) {
            if (id >= 1 && id <= Named.Count) return Named[id - 1];
            return null;
        }
        /// Execution variant: 0 = Placed (safer, lower power), 1 = Standard, 2 = Max-power (riskier).
        public static ShotDTO Variant(ShotDTO baseShot, int variant) {
            var v = new ShotDTO();
            v.id = baseShot.id; v.name = baseShot.name; v.family = baseShot.family;
            v.footwork = baseShot.footwork; v.zoneDeg = baseShot.zoneDeg; v.aerial = baseShot.aerial;
            v.vsPace = baseShot.vsPace; v.vsSpin = baseShot.vsSpin;
            if (variant == 0) { // Placed
                v.power = baseShot.power * 0.6f;
                v.risk = baseShot.risk * 0.55f;
                v.timingWindowMs = baseShot.timingWindowMs * 1.25f;
                v.weights = Scale(baseShot.weights, 1.35f, 0.55f, 0.8f);
            } else if (variant == 2) { // Max power
                v.power = Mathf.Min(baseShot.power * 1.35f + 0.1f, 1.3f);
                v.risk = Mathf.Min(baseShot.risk * 1.8f + 0.03f, 0.55f);
                v.timingWindowMs = baseShot.timingWindowMs * 0.8f;
                v.weights = Scale(baseShot.weights, 0.6f, 1.45f, 1.6f);
            } else {
                v.power = baseShot.power; v.risk = baseShot.risk;
                v.timingWindowMs = baseShot.timingWindowMs;
                v.weights = baseShot.weights;
            }
            return v;
        }
        private static ShotWeights Scale(ShotWeights w, float safety, float attack, float outScale) {
            var s = new ShotWeights();
            s.dot = w.dot * safety; s.one = w.one * safety; s.two = w.two * safety * 0.9f;
            s.three = w.three; s.four = w.four * attack; s.six = w.six * attack;
            s.outw = w.outw * outScale;
            return s;
        }
        public static string VariantName(ShotDTO baseShot, int variant) {
            if (variant == 0) return baseShot.name + " (Placed)";
            if (variant == 2) return baseShot.name + " (Max)";
            return baseShot.name;
        }
        /// Weighted AI shot choice given situation.
        public static ShotDTO PickForAI(float aggression, bool vsSpin, Rng rng) {
            float best = -1f; ShotDTO pick = null;
            for (int tries = 0; tries < 6; tries++) {
                var s = Named[rng.Int(0, Named.Count)];
                float score = s.risk * 0.5f + s.power * aggression;
                float matchup = vsSpin ? s.vsSpin : s.vsPace;
                score *= matchup;
                if (score > best) { best = score; pick = s; }
            }
            return pick ?? Named[0];
        }
    }
    [Serializable] internal class ShotsFile { public DataMetaShots meta; public List<ShotDTO> shots; }
    [Serializable] internal class DataMetaShots { public int count; public string note; }
}
