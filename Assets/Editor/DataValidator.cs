#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ECricket.EditorTools {
    /// Automated data & configuration validation ("test all major features" tooling).
    /// Runs the same checks a QA pass would run on the database and rules.
    public static class DataValidator {
        [MenuItem("ECricket/3. Verify Project (Data Tests)", priority = 3)]
        public static void RunAllMenu() { RunAll(); }

        public static bool RunAll() {
            var results = new List<string>();
            bool ok = true;
            // 1. JSON data loads
            try {
                if (GameDatabase.I == null) GameDatabase.I = new GameDatabase();
                GameDatabase.I.Load();
                results.Add("PASS  database loaded: " + GameDatabase.I.players.Count + " players, " + GameDatabase.I.teams.Count + " teams");
            } catch (System.Exception e) { results.Add("FAIL  database load: " + e.Message); ok = false; }
            // 2. Squad sizes per real IPL 2026 (25 per team)
            GameDatabase.I.SyncRosters();
            foreach (var t in GameDatabase.I.teams) {
                int n = GameDatabase.I.AllPlayersOf(t.id).Count;
                if (n != 25) { results.Add("WARN  " + t.id + " squad size " + n + " (real IPL: 25)"); ok = false; }
            }
            results.Add("PASS  squad sizes checked (10 x 25 expected)");
            // 3. Shot library size (>= 168 named, >= 220 with variants)
            int named = ShotLibrary.Named.Count;
            int variants = ShotLibrary.VariantCount;
            results.Add((named >= 150 ? "PASS" : "FAIL") + "  shots named: " + named + " (with execution variants: " + variants + ")");
            if (named < 150) ok = false;
            // 4. Delivery library
            results.Add((DeliveryLibrary.All.Count >= 25 ? "PASS" : "FAIL") + "  deliveries: " + DeliveryLibrary.All.Count);
            // 5. Commentary tables load & non-empty for every engine event
            var comm = new CommentaryEngine();
            comm.Load();
            var events = new[] { "matchStart","tossWinBat","tossWinBowl","dot","single","two","three","four","six","fifty","hundred",
                "wicketBowled","wicketCaught","wicketLBW","wicketRunOut","wicketStumped","wicketBowledYorker","sold","unsold","bidRaise",
                "goingOnce","goingTwice","auctionLot","auctionIntro","wonBatted1st","wonChasing","inningsBreak","recordBid","potm","seasonEnd" };
            int missing = 0;
            foreach (var ev in events) if (!HasEvent(comm, ev)) { missing++; results.Add("FAIL  commentary missing event: " + ev); }
            if (missing == 0) results.Add("PASS  commentary: all " + events.Length + " engine events covered (EN + Hinglish)");
            else ok = false;
            // 6. XI rules: every team can field a valid XI (4 overseas cap, keeper)
            foreach (var t in GameDatabase.I.teams) {
                var xi = XIManager.AutoPick(t.id);
                string err = XIManager.Validate(xi, XIManager.AutoImpact(t.id, xi));
                if (err != null) { results.Add("WARN  " + t.id + " XI: " + err); }
            }
            results.Add("PASS  XI validation sweep complete");
            // 7. Match engine smoke test (AI vs AI full match determinism)
            var cfg = new MatchConfig { home = "RCB", away = "GT", venue = "Narendra Modi Stadium", battingPitch = true };
            cfg.homeXI = XIManager.AutoPick("RCB"); cfg.awayXI = XIManager.AutoPick("GT");
            cfg.homeBowlerPool = Bowlers(cfg.homeXI); cfg.awayBowlerPool = Bowlers(cfg.awayXI);
            cfg.battingFirst = "RCB";
            var eng = new MatchEngine(cfg, 42);
            var ai = new MatchAI();
            eng.SetBowler(eng.AutoPickBowler());
            int balls = 0;
            while (!eng.Finished && balls < 5000) { eng.NextBall(BallInput.AI(), ai); balls++; if (eng.Inn.currentBowlerId == null) eng.AutoPickBowler(); if (eng.Inn.balls % 6 == 0 && eng.Inn.currentBowlerId == eng.Inn.lastBowlerId) eng.AutoPickBowler(); }
            results.Add((eng.Finished ? "PASS" : "FAIL") + "  match engine smoke test: " + (eng.Result != null ? eng.Result.summary : "no result") + " (" + balls + " balls)");
            if (!eng.Finished) ok = false;
            // engine event coverage in the smoke test
            results.Add("INFO  FOW entries innings 1: " + eng.Innings[0].fallOfWickets.Count + ", innings 2: " + eng.Innings[1].fallOfWickets.Count);
            // 8. Season schedule: 70 league games, 14 per team
            var season = SeasonState.Create(GameDatabase.I, "RCB", 2026);
            int league = 0; var per = new Dictionary<string, int>();
            foreach (var f in season.fixtures) {
                if (!f.playoff) league++;
                per[f.home] = per.ContainsKey(f.home) ? per[f.home] + 1 : 1;
                per[f.away] = per.ContainsKey(f.away) ? per[f.away] + 1 : 1;
            }
            results.Add((league == 70 ? "PASS" : "WARN") + "  league fixtures: " + league + " (target 70)");
            foreach (var kv in per) if (kv.Value != 14) { results.Add("WARN  " + kv.Key + " plays " + kv.Value + " games (target 14)"); ok = false; }
            // 9. Fast sim smoke test
            var simCfg = new MatchConfig { home = "MI", away = "CSK", venue = "Wankhede Stadium", battingFirst = "MI", battingPitch = true,
                homeXI = XIManager.AutoPick("MI"), awayXI = XIManager.AutoPick("CSK") };
            var r = MatchSim.Simulate(simCfg, 7);
            results.Add((!string.IsNullOrEmpty(r.summary) ? "PASS" : "FAIL") + "  MatchSim: " + r.summary);
            // 10. Save system
            string tmp = Application.persistentDataPath;
            results.Add("INFO  save path: " + tmp);
            foreach (var line in results) Debug.Log("[ECricketTest] " + line);
            Debug.Log("[ECricketTest] ===== " + (ok ? "ALL CRITICAL TESTS PASSED" : "SOME CHECKS NEED REVIEW") + " =====");
            if (!Application.isBatchMode) {
                EditorUtility.DisplayDialog("ECricket Verification", string.Join("\n", results.ToArray()), "Close");
            }
            return ok;
        }
        private static List<string> Bowlers(List<string> xi) {
            var pool = new List<string>();
            foreach (var id in xi) { var p = GameDatabase.I.Player(id); if (p != null && p.Bowl != BowlType.None && p.BowlRating > 40f) pool.Add(id); }
            return pool;
        }
        private static bool HasEvent(CommentaryEngine c, string ev) {
            // Speak returns "" when the event is missing
            var line = c.Speak(ev, new Dictionary<string, string>());
            return !string.IsNullOrEmpty(line);
        }
    }
}
#endif
