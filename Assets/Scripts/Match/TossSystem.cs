using System;

namespace ECricket {
    /// Toss result + decision (bat/bowl), with AI logic and stadium conditions.
    public static class TossSystem {
        public static void DoToss(MatchConfig cfg, string userTeam, bool userCallsHeads, Rng rng) {
            bool heads = rng.Chance(0.5f);
            bool userWins = (userTeam == cfg.home || userTeam == cfg.away);
            string userCall = userCallsHeads ? "heads" : "tails";
            bool userCalledWin = userWins && ((heads && userCall == "heads") || (!heads && userCall == "tails"));
            cfg.tossWinner = userCalledWin ? userTeam : (userTeam == cfg.home ? cfg.away : cfg.home);
            cfg.tossDecision = Decide(cfg, rng);
            cfg.battingFirst = cfg.tossDecision == "bat" ? cfg.tossWinner : (cfg.tossWinner == cfg.home ? cfg.away : cfg.home);
        }
        private static string Decide(MatchConfig cfg, Rng rng) {
            bool userIsTosser = cfg.tossWinner == GameManager.I.UserTeamId;
            if (userIsTosser) return "user"; // UI asks
            bool chase = cfg.battingPitch ? rng.Chance(0.45f) : rng.Chance(0.65f);
            return chase ? "bowl" : "bat";
        }
        public static void ApplyUserDecision(MatchConfig cfg, string decision) {
            cfg.tossDecision = decision;
            cfg.battingFirst = decision == "bat" ? cfg.tossWinner : (cfg.tossWinner == cfg.home ? cfg.away : cfg.home);
        }
    }
}
