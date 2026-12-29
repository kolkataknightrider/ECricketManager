using System.Collections.Generic;

namespace ECricket {
    /// Builds a MatchConfig from a season fixture, using locked XIs (XIManager) and venue conditions.
    public static class MatchSetup {
        public static MatchConfig FromFixture(Fixture f, GameDatabase db) {
            var cfg = new MatchConfig();
            cfg.home = f.home; cfg.away = f.away; cfg.venue = f.venue;
            cfg.battingPitch = VenueBattingFactor(f.venue) > 1f;
            cfg.homeXI = XIManager.GetOrAutoPick(f.home);
            cfg.awayXI = XIManager.GetOrAutoPick(f.away);
            cfg.homeImpact = XIManager.GetImpact(f.home);
            cfg.awayImpact = XIManager.GetImpact(f.away);
            cfg.homeBowlerPool = BowlerPool(cfg.homeXI, cfg.homeImpact, db);
            cfg.awayBowlerPool = BowlerPool(cfg.awayXI, cfg.awayImpact, db);
            return cfg;
        }
        public static float VenueBattingFactor(string venue) {
            if (string.IsNullOrEmpty(venue)) return 1f;
            if (venue.Contains("Chinnaswamy") || venue.Contains("Wankhede")) return 1.12f;
            if (venue.Contains("Chepambaram") || venue.Contains("Chidambaram")) return 0.9f;
            if (venue.Contains("Eden")) return 1.0f;
            if (venue.Contains("Uppal") || venue.Contains("Rajiv Gandhi")) return 1.05f;
            if (venue.Contains("Modi")) return 1.08f;
            return 1.0f;
        }
        private static List<string> BowlerPool(List<string> xi, List<string> impact, GameDatabase db) {
            var pool = new List<string>();
            foreach (var id in xi) { var p = db.Player(id); if (p != null && p.Bowl != BowlType.None && p.BowlRating > 40f) pool.Add(id); }
            foreach (var id in impact) {
                var p = db.Player(id);
                if (p != null && p.Bowl != BowlType.None && p.BowlRating > 55f && !pool.Contains(id)) pool.Add(id);
            }
            return pool;
        }
    }
}
