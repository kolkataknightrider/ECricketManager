using System.Collections.Generic;

namespace ECricket {
    /// Runs the 9 AI franchises: XI rotation, rotation of form, trades, auction behaviour hooks.
    public static class AITeamManager {
        public static void PrepareRound(GameDatabase db, SeasonState season) {
            foreach (var teamId in db.TeamIds) {
                if (teamId == season.userTeam) continue;
                XIManager.GetOrAutoPick(teamId);
            }
        }
        /// AI occasionally proposes trades to the user between matchdays.
        public static void MaybeProposeAITrade(GameDatabase db, SeasonState season) {
            var rng = new Rng(season.nextMatchIndex * 17 + season.year);
            if (!rng.Chance(0.22f)) return;
            var user = season.userTeam;
            var otherTeams = new List<string>(db.TeamIds); otherTeams.Remove(user);
            var other = otherTeams[rng.Int(0, otherTeams.Count)];
            var mine = db.AllPlayersOf(user);
            var theirs = db.AllPlayersOf(other);
            if (mine.Count < 20 || theirs.Count < 20) return;
            mine.Sort((a, b) => a.scout.CompareTo(b.scout));
            theirs.Sort((a, b) => b.scout.CompareTo(a.scout));
            var target = theirs[rng.Int(0, System.Math.Min(5, theirs.Count))];
            var give = mine[rng.Int(0, System.Math.Min(6, mine.Count))];
            EventBus.RaiseToast("Trade Offer (" + db.Team(other).shortName + ")",
                "They want " + give.name + " for " + target.name + ". Open Trade Market to respond.");
        }
    }
}
