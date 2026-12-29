using System.Collections.Generic;
using System;

namespace ECricket {
    /// Playing XI + impact player + captain/vice-captain, with IPL overseas rules.
    public static class XIManager {
        private static Dictionary<string, List<string>> _xi = new Dictionary<string, List<string>>();
        private static Dictionary<string, List<string>> _impact = new Dictionary<string, List<string>>();

        public static List<string> GetOrAutoPick(string teamId) {
            List<string> xi;
            if (_xi.TryGetValue(teamId, out xi) && xi != null && xi.Count == 11) {
                if (ImpactIsValid(teamId, xi)) return xi;
            }
            xi = AutoPick(teamId);
            _xi[teamId] = xi;
            return xi;
        }
        public static void SetXI(string teamId, List<string> xi) { _xi[teamId] = new List<string>(xi); }
        public static List<string> GetImpact(string teamId) {
            List<string> imp;
            if (_impact.TryGetValue(teamId, out imp) && imp != null && imp.Count > 0) return imp;
            List<string> xi;
            if (!_xi.TryGetValue(teamId, out xi) || xi == null || xi.Count != 11) xi = AutoPick(teamId);
            imp = AutoImpact(teamId, xi);
            _impact[teamId] = imp;
            return imp;
        }
        public static void SetImpact(string teamId, List<string> imp) { _impact[teamId] = new List<string>(imp); }

        public static string Validate(List<string> xi, List<string> impact) {
            var db = GameDatabase.I;
            if (xi == null || xi.Count != 11) return "XI must have exactly 11 players.";
            int overseas = 0;
            foreach (var id in xi) { var p = db.Player(id); if (p == null) return "Unknown player in XI."; if (p.overseas) overseas++; }
            if (overseas > GameConfig.MaxOverseasInXI) return "Max " + GameConfig.MaxOverseasInXI + " overseas players in XI (found " + overseas + ").";
            bool hasKeeper = false;
            foreach (var id in xi) if (db.Player(id).keeper) hasKeeper = true;
            if (!hasKeeper) return "XI needs a wicketkeeper.";
            if (impact != null) {
                foreach (var id in impact) {
                    var p = db.Player(id);
                    if (p == null) continue;
                    if (p.overseas && xi.Contains(id) == false && overseas >= GameConfig.MaxOverseasInXI) return "Impact player cannot be overseas (4 overseas rule).";
                }
            }
            return null;
        }

        private static bool ImpactIsValid(string teamId, List<string> xi) {
            string err = Validate(xi, GetImpact(teamId));
            return err == null;
        }

        public static List<string> AutoPick(string teamId) {
            var db = GameDatabase.I;
            var roster = db.AllPlayersOf(teamId);
            // rating-first greedy with keeper + overseas + role balance constraints
            var pool = new List<PlayerData>(roster);
            pool.RemoveAll(p => !p.Available);
            pool.Sort((a, b) => Overall(b).CompareTo(Overall(a)));
            var xi = new List<string>();
            int overseas = 0;
            bool keeper = false;
            int bowlers = 0;
            foreach (var p in pool) {
                if (xi.Count >= 11) break;
                bool isOverseas = p.overseas;
                if (isOverseas && overseas >= GameConfig.MaxOverseasInXI) continue;
                if (!keeper && xi.Count == 10 && !AnyKeeper(pool, xi) && !p.keeper) continue;
                if (xi.Count >= 9 && bowlers < 4 && p.Bowl == BowlType.None) continue;
                xi.Add(p.id);
                if (isOverseas) overseas++;
                if (p.keeper) keeper = true;
                if (p.Bowl != BowlType.None) bowlers++;
            }
            // fill with any available
            foreach (var p in pool) {
                if (xi.Count >= 11) break;
                if (xi.Contains(p.id)) continue;
                if (p.overseas && overseas >= GameConfig.MaxOverseasInXI) continue;
                xi.Add(p.id);
                if (p.overseas) overseas++;
            }
            return xi;
        }
        private static bool AnyKeeper(List<PlayerData> pool, List<string> chosen) {
            foreach (var p in pool) if (p.keeper && !chosen.Contains(p.id)) return true;
            return false;
        }
        private static float Overall(PlayerData p) {
            return p.BatRating * 0.55f + p.BowlRating * 0.45f + (p.keeper ? 4f : 0f);
        }
        public static List<string> AutoImpact(string teamId, List<string> xi) {
            var db = GameDatabase.I;
            var list = new List<string>();
            // impact = best Indian all-rounder/bowler not in XI (substitute rules)
            var roster = db.AllPlayersOf(teamId);
            roster.RemoveAll(p => xi.Contains(p.id) || !p.Available || p.overseas);
            roster.Sort((a, b) => Overall(b).CompareTo(Overall(a)));
            for (int i = 0; i < roster.Count && list.Count < 2; i++) list.Add(roster[i].id);
            return list;
        }
        public static PlayerData Captain(string teamId) {
            var t = GameDatabase.I.Team(teamId);
            return GameDatabase.I.Player(t.captainId);
        }
        public static PlayerData ViceCaptain(string teamId) {
            var t = GameDatabase.I.Team(teamId);
            return GameDatabase.I.Player(t.viceCaptainId);
        }
    }
}
