using System.Collections.Generic;

namespace ECricket {
    /// AI decisions for both batting and bowling (used for AI teams, AI mode and quick-sim).
    public class MatchAI {
        public Rng rng = new Rng();
        public float Difficulty = 1.0f; // 0.8 easy .. 1.2 hard

        public float BattingAggression(MatchEngine eng) {
            var inn = eng.Inn;
            float baseAgg;
            switch (eng.Phase()) {
                case "powerplay": baseAgg = 0.62f; break;
                case "death": baseAgg = 0.95f; break;
                default: baseAgg = 0.5f; break;
            }
            if (inn.index == 2 && inn.target > 0) {
                float rrr = inn.RequiredRR;
                if (rrr > 14f) baseAgg = 1.0f;
                else if (rrr > 11f) baseAgg = 0.85f;
                else if (rrr < 6f) baseAgg = 0.45f;
                // wickets in hand modulation
                if (inn.wickets >= 8) baseAgg = MathfMin(baseAgg + 0.15f, 1.05f);
                if (inn.wickets >= 9) baseAgg = 1.05f;
            } else {
                var striker = GameDatabase.I.Player(inn.strikerId);
                if (striker != null && striker.BatRating > 78f) baseAgg += 0.1f;
                if (inn.balls / 6 == GameConfig.OversPerInnings - 1) baseAgg = 1.0f;
            }
            return Clamp(baseAgg * Difficulty, 0.25f, 1.1f);
        }
        public float BowlAggression(MatchEngine eng) {
            var inn = eng.Inn;
            float agg = 0.55f;
            if (inn.index == 2 && inn.target > 0 && inn.RequiredRR > 10f) agg = 0.9f;
            if (eng.Phase() == "death") agg = 0.85f;
            return Clamp(agg * Difficulty, 0.3f, 1.0f);
        }
        public int PickVariant(ShotDTO shot, float aggression) {
            if (aggression > 0.85f) return rng.Chance(0.55f) ? 2 : 1;
            if (aggression < 0.45f) return rng.Chance(0.4f) ? 0 : 1;
            return rng.Chance(0.7f) ? 1 : (rng.Chance(0.5f) ? 2 : 0);
        }
        public float TimingQuality(PlayerData batter, PlayerData bowler, MatchEngine eng) {
            float t = 0.72f + (batter.BatRating - 70f) / 220f - (bowler.BowlRating - 70f) / 260f;
            t *= Difficulty;
            return Clamp(t + rng.Range(-0.08f, 0.08f), 0.42f, 0.96f);
        }
        public float BowlExecution(PlayerData bowler, MatchEngine eng) {
            float q = 0.7f + (bowler.BowlRating - 70f) / 200f;
            return Clamp(q + rng.Range(-0.06f, 0.06f), 0.45f, 0.97f);
        }
        private static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
        private static float MathfMin(float a, float b) { return a < b ? a : b; }
    }
}
