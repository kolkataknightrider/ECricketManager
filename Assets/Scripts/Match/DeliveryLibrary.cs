using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    [Serializable]
    public class DeliveryDTO {
        public int id;
        public string name, type, length;
        public float swing, seam, wicketW, econW, ballRisk;
        public float speedKphMin, speedKphMax;
    }

    public static class DeliveryLibrary {
        public static List<DeliveryDTO> All = new List<DeliveryDTO>();
        public static void LoadFromResources() {
            if (All.Count > 0) return;
            var ta = Resources.Load<TextAsset>("ECricket/deliveries");
            var file = JsonUtility.FromJson<DeliveriesFile>(ta.text);
            All = file.deliveries;
        }
        public static DeliveryDTO ById(int id) { return (id >= 1 && id <= All.Count) ? All[id - 1] : null; }
        public static List<DeliveryDTO> ForBowler(BowlType bowl) {
            var list = new List<DeliveryDTO>();
            bool spin = bowl == BowlType.OffSpin || bowl == BowlType.LegSpin || bowl == BowlType.LeftOrth || bowl == BowlType.LeftWrist;
            foreach (var d in All) {
                if (spin && d.type == "spin") list.Add(d);
                if (!spin && d.type == "pace") list.Add(d);
            }
            // mystery off-spinners get pace cutters too
            if (!spin || bowl == BowlType.OffSpin) {
                foreach (var d in All) if (d.name.Contains("cutter") || d.name.Contains("Knuckle") || d.name.Contains("Slower")) if (!list.Contains(d)) list.Add(d);
            }
            return list;
        }
        public static DeliveryDTO PickForAI(float aggression, string phase, Rng rng) {
            var list = All;
            DeliveryDTO pick = null; float best = -1f;
            for (int t = 0; t < 5; t++) {
                var d = list[rng.Int(0, list.Count)];
                float score = d.wicketW * 0.6f + (1.4f - d.econW) * (1f - aggression);
                if (phase == "death") score += (d.length == "york" || d.length == "short") ? 0.35f : 0f;
                if (phase == "powerplay") score += d.length == "full" ? 0.2f : 0f;
                if (score > best) { best = score; pick = d; }
            }
            return pick ?? list[0];
        }
    }
    [Serializable] internal class DeliveriesFile { public DataMetaDel meta; public List<DeliveryDTO> deliveries; }
    [Serializable] internal class DataMetaDel { public int count; }
}
