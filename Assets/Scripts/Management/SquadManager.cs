using System.Collections.Generic;

namespace ECricket {
    /// Retention, release, purse accounting and squad validation.
    public static class SquadManager {
        public static List<PlayerData> Roster(string teamId) { return GameDatabase.I.AllPlayersOf(teamId); }

        public static bool CanRelease(string teamId, string playerId, out string error) {
            error = null;
            var db = GameDatabase.I;
            var p = db.Player(playerId);
            var team = db.Team(teamId);
            if (p == null || team == null || p.team != teamId) { error = "Not in this squad."; return false; }
            if (db.AllPlayersOf(teamId).Count <= GameConfig.SquadMin) { error = "Squad cannot go below " + GameConfig.SquadMin + "."; return false; }
            return true;
        }
        public static void Release(string playerId) {
            var db = GameDatabase.I;
            var p = db.Player(playerId);
            if (p != null) { p.team = ""; p.contractYearsLeft = 0; p.priceCr = 0f; }
            db.SyncRosters();
        }

        public static bool CanRetain(string teamId, string playerId, out string error) {
            error = null;
            var team = GameDatabase.I.Team(teamId);
            if (team.retainedIds.Count >= GameConfig.MaxRetentions) { error = "Max " + GameConfig.MaxRetentions + " retentions."; return false; }
            return true;
        }
        public static void SetRetained(string teamId, string playerId, bool on) {
            var team = GameDatabase.I.Team(teamId);
            if (team == null) return;
            if (on && !team.retainedIds.Contains(playerId)) team.retainedIds.Add(playerId);
            if (!on) team.retainedIds.Remove(playerId);
        }

        public static bool PurseOk(string teamId, float costCr) {
            var t = GameDatabase.I.Team(teamId);
            return t != null && t.purseCr >= costCr;
        }
        public static void Charge(string teamId, float costCr) {
            var t = GameDatabase.I.Team(teamId);
            if (t != null) t.purseCr = System.MathF.Max(0f, t.purseCr - costCr);
        }
        public static string ValidateSquad(string teamId) {
            var db = GameDatabase.I;
            var roster = db.AllPlayersOf(teamId);
            if (roster.Count < GameConfig.SquadMin) return "Squad short: " + roster.Count + "/" + GameConfig.SquadMin;
            int overseas = 0;
            foreach (var p in roster) if (p.overseas) overseas++;
            if (overseas > 8) return "Too many overseas players: " + overseas;
            return null;
        }
    }
}
