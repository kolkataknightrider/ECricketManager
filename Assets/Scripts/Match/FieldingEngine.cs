using System.Collections.Generic;

namespace ECricket {
    /// Field positions + who fields a dismissal. Used by 3D presentation and outcome flavour.
    public static class FieldingEngine {
        public static readonly string[] Positions = new string[] {
            "Keeper","Slip","Point","Cover","Mid-off","Mid-on","Mid-wicket","Square Leg",
            "Third Man","Fine Leg","Deep Mid-wicket","Long-off","Long-on","Deep Square","Gully"
        };
        /// Standard field presets by phase & bowling type.
        public static List<string> Preset(string phase, bool spin) {
            var list = new List<string> { "Keeper" };
            if (phase == "powerplay") {
                list.AddRange(new[] { "Slip", "Point", "Cover", "Mid-off", "Mid-on", "Mid-wicket", "Square Leg", "Third Man", "Fine Leg", "Deep Mid-wicket" });
            } else if (phase == "death") {
                list.AddRange(new[] { "Point", "Cover", "Mid-off", "Long-off", "Mid-on", "Long-on", "Deep Mid-wicket", "Deep Square", "Third Man", "Fine Leg" });
            } else if (spin) {
                list.AddRange(new[] { "Slip", "Point", "Cover", "Mid-off", "Mid-on", "Mid-wicket", "Square Leg", "Deep Mid-wicket", "Deep Square", "Long-on" });
            } else {
                list.AddRange(new[] { "Slip", "Gully", "Point", "Cover", "Mid-off", "Mid-on", "Mid-wicket", "Square Leg", "Deep Mid-wicket", "Third Man" });
            }
            while (list.Count > 10) list.RemoveAt(list.Count - 1);
            while (list.Count < 10) list.Add("Deep Mid-wicket");
            return list;
        }
        public static string PickFielder(string teamId, WicketType wt, string batterId, Rng rng) {
            var db = GameDatabase.I;
            var roster = db.Roster(teamId);
            if (roster.Count == 0) return "";
            if (wt == WicketType.Stumped || wt == WicketType.CaughtBehind) {
                foreach (var p in roster) if (p.keeper) return p.id;
            }
            if (wt == WicketType.RunOut) {
                // best fielder
                PlayerData best = null;
                foreach (var p in roster) if (best == null || p.FieldRating > best.FieldRating) best = p;
                return best != null ? best.id : roster[0].id;
            }
            if (wt == WicketType.Caught) {
                // deep fielders take skied shots; ring takes drives
                var cands = new List<PlayerData>();
                foreach (var p in roster) if (!p.keeper && p.Role != Role.Bowler) cands.Add(p);
                if (cands.Count == 0) cands = new List<PlayerData>(roster);
                var pick = cands[rng.Int(0, cands.Count)];
                return pick.id;
            }
            var bowlers = new List<PlayerData>();
            foreach (var p in roster) if (p.Bowl != BowlType.None) bowlers.Add(p);
            return bowlers.Count > 0 ? bowlers[rng.Int(0, bowlers.Count)].id : roster[0].id;
        }
        /// Catch probability for a hit at given distance & hang time (used by 3D mode & sim flavour).
        public static float CatchProbability(float distanceM, float hangTimeS, float fielderRating) {
            float difficulty = distanceM / 55f;
            float p = (hangTimeS / 4.5f) * (fielderRating / 100f) * (1f - difficulty * 0.7f);
            return Clamp(p, 0.03f, 0.93f);
        }
        private static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
    }
}
