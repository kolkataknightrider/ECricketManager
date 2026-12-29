using System;
using System.Collections.Generic;

namespace ECricket {
    /// Player trades between franchises (swap + optional purse adjustment) during the window.
    public static class TransferManager {
        public static bool WindowOpen(int matchIndex) { return matchIndex < 70; } // league phase only

        public static float MarketValueCr(PlayerData p) {
            float v = 0.8f + p.scout * 1.2f;
            if (p.stats != null) {
                if (p.stats.wkts > 0) v += Math.Min(p.stats.wkts / 40f, 5f);
                if (p.stats.runs > 0) v += Math.Min(p.stats.runs / 1500f, 5f);
            }
            v *= (0.8f + p.form / 250f);
            v *= p.age < 25 ? 1.25f : (p.age > 35 ? 0.7f : 1f);
            return Math.Min(v, 26f);
        }

        public static string EvaluateAIResponse(PlayerData theirPlayer, List<PlayerData> offered, string theirTeam, float cashCr) {
            float want = MarketValueCr(theirPlayer) + (theirPlayer.overseas ? 0.8f : 0f);
            float get = cashCr;
            foreach (var p in offered) get += MarketValueCr(p);
            // AI refuses dumping stars mid-season, values form
            if (theirPlayer.scout >= 5 && theirPlayer.form > 75f) want += 3f;
            if (get >= want) return "ACCEPT";
            if (get >= want * 0.85f) return rngpick() ? "ACCEPT" : "DECLINE";
            return "DECLINE";
        }
        private static bool rngpick() { return (float)UnityEngine.Random.value < 0.4f; }

        public static string ExecuteTrade(PlayerData theirs, List<PlayerData> mine, string userTeam, float cashMineToThem, float cashThemToMe) {
            var db = GameDatabase.I;
            var theirTeam = theirs.team;
            if (!WindowOpen(GameManager.I.Season != null ? GameManager.I.Season.nextMatchIndex : 0)) return "Trade window closed.";
            // move players
            theirs.team = userTeam; theirs.contractYearsLeft = Math.Max(theirs.contractYearsLeft, 1);
            foreach (var p in mine) p.team = theirTeam;
            var tU = db.Team(userTeam); var tT = db.Team(theirTeam);
            tU.purseCr += cashThemToMe - cashMineToThem;
            tT.purseCr += cashMineToThem - cashThemToMe;
            db.SyncRosters();
            EventBus.RaiseToast("Trade Complete", theirs.name + " joins " + tU.shortName + "!");
            return null;
        }
    }
}
