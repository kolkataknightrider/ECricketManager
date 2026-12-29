using System;
using System.Collections.Generic;

namespace ECricket {
    /// Fast statistical simulation for AI-vs-AI fixtures and "Sim to next match".
    /// Shares the same rating model as MatchEngine so results stay coherent.
    public static class MatchSim {
        public static MatchResult Simulate(MatchConfig cfg, int seed) {
            var rng = new Rng(seed);
            var db = GameDatabase.I;
            string bat1 = cfg.battingFirst, bat2 = cfg.battingFirst == cfg.home ? cfg.away : cfg.home;
            int s1 = InningsScore(bat1, cfg, rng, db, out float o1, out int w1);
            int s2 = InningsScore(bat2, cfg, rng, db, out float o2, out int w2, s1 + 1);
            var r = new MatchResult();
            r.homeRuns = bat1 == cfg.home ? s1 : s2; r.awayRuns = bat1 == cfg.home ? s2 : s1;
            r.homeWkts = bat1 == cfg.home ? w1 : w2; r.awayWkts = bat1 == cfg.home ? w2 : w1;
            r.homeOvers = bat1 == cfg.home ? o1 : o2; r.awayOvers = bat1 == cfg.home ? o2 : o1;
            if (s2 > s1) { r.winner = bat2; r.summary = bat2 + " won by " + (10 - w2) + " wickets"; }
            else if (s2 == s1) { r.winner = ""; r.superOver = true; r.summary = "Match tied"; }
            else { r.winner = bat1; r.summary = bat1 + " won by " + (s1 - s2) + " runs"; }
            r.potmPlayerId = PickPOTM(r, cfg, db);
            return r;
        }

        private static int InningsScore(string team, MatchConfig cfg, Rng rng, GameDatabase db, out float overs, out int wkts, int target = -1) {
            var xi = team == cfg.home ? cfg.homeXI : cfg.awayXI;
            int runs = 0, w = 0, balls = 0;
            float rrBase = cfg.battingPitch ? 7.2f : 6.6f;   // calibrated to IPL-average totals
            float teamStr = TeamStrength(team, cfg, db);
            for (int over = 0; over < GameConfig.OversPerInnings; over++) {
                for (int b = 0; b < 6; b++) {
                    if (w >= 10) break;
                    if (target > 0 && runs >= target) break;
                    float phase = over < 6 ? 1.14f : (over >= 15 ? 1.24f : 0.92f);
                    float pOut = 0.048f * (1.15f - teamStr * 0.4f) * (over < 6 ? 1.15f : (over >= 15 ? 1.25f : 1f));
                    float roll = (float)rng.NextDouble();
                    if (roll < pOut) { w++; balls++; continue; }
                    float chaseBoost = (target > 0 && (target - runs) / (float)MathfMax(1, (GameConfig.OversPerInnings * 6 - balls) / 6) > 9f) ? 1.25f : 1f;
                    float expRuns = rrBase * phase * teamStr * chaseBoost;
                    runs += (int)System.Math.Round(expRuns / 6f + rng.Range(-0.75f, 0.75f));
                    if (rng.Chance(0.05f)) runs += rng.Int(2, 5); // boundary burst
                    balls++;
                }
                if (w >= 10 || (target > 0 && runs >= target)) break;
            }
            overs = balls / 6f; wkts = w;
            return MathfMax(runs, 0);
        }

        private static float TeamStrength(string team, MatchConfig cfg, GameDatabase db) {
            var xi = team == cfg.home ? cfg.homeXI : cfg.awayXI;
            if (xi == null || xi.Count == 0) { xi = db.Roster(team).ConvertAll(p => p.id); }
            float sum = 0f; int n = 0;
            foreach (var id in xi) {
                var p = db.Player(id); if (p == null) continue;
                sum += (p.BatRating + p.BowlRating * 0.4f) / 100f; n++;
            }
            return n > 0 ? Clamp(sum / n / 1.1f, 0.6f, 1.25f) : 0.9f;
        }

        private static string PickPOTM(MatchResult r, MatchConfig cfg, GameDatabase db) {
            var xi = r.winner == cfg.home ? cfg.homeXI : (r.winner == cfg.away ? cfg.awayXI : cfg.homeXI);
            if (xi == null || xi.Count == 0) return "";
            var rng = new Rng(r.homeRuns + r.awayRuns);
            return xi[rng.Int(0, xi.Count)];
        }
        private static int MathfMax(int a, int b) { return a > b ? a : b; }
        private static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
    }
}
