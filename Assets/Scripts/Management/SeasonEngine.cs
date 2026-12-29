using System.Collections.Generic;

namespace ECricket {
    /// Bridges match results into the SeasonState: table, player season stats,
    /// form/fitness, fixture progression, other fixtures of the round, playoffs.
    public static class SeasonEngine {
        public static void CommitUserMatch(MatchEngine eng) {
            var gm = GameManager.I;
            var db = GameDatabase.I;
            var season = gm.Season;
            if (season == null || eng == null) return;
            var fixture = season.CurrentFixture;
            if (fixture == null) return;
            fixture.result = eng.Result;
            // find actual fixture this match was for
            var userFix = FindFixtureForUser(season, gm.UserTeamId);
            var applied = userFix != null ? userFix : fixture;
            if (applied.result == null) applied.result = eng.Result;
            if (!applied.playoff) season.ApplyResult(eng.Result, applied);
            // player season stats
            RecordInnings(season, eng.Innings[0], eng.Config);
            RecordInnings(season, eng.Innings[1], eng.Config);
            // form/fitness both sides
            FormFitnessSystem.UpdateAfterMatch(eng.Config.home, eng.Config.homeXI, null);
            FormFitnessSystem.UpdateAfterMatch(eng.Config.away, eng.Config.awayXI, null);
            // advance
            if (applied.playoff) {
                var next = season.AfterPlayoffResult(eng.Result, db);
                season.nextMatchIndex = IndexOf(season, next) >= 0 ? IndexOf(season, next) : season.nextMatchIndex;
            } else {
                season.nextMatchIndex++;
                SimRound(season, db, gm.UserTeamId);
            }
            gm.AutoSave();
        }

        private static Fixture FindFixtureForUser(SeasonState season, string userTeam) {
            for (int i = season.nextMatchIndex; i >= 0 && i < season.fixtures.Count; i++) {
                var f = season.fixtures[i];
                if (f.result == null && (f.home == userTeam || f.away == userTeam)) return f;
            }
            return season.CurrentFixture;
        }
        private static int IndexOf(SeasonState season, Fixture f) {
            if (f == null) return -1;
            for (int i = 0; i < season.fixtures.Count; i++) if (season.fixtures[i] == f) return i;
            return -1;
        }

        private static void RecordInnings(SeasonState season, InningsState inn, MatchConfig cfg) {
            foreach (var kv in inn.batterRuns) {
                var line = season.Line(kv.Key);
                int balls; inn.batterBalls.TryGetValue(kv.Key, out balls);
                line.runs += kv.Value; line.balls += balls; line.innings++;
                bool outFlag; inn.batterOut.TryGetValue(kv.Key, out outFlag);
                if (outFlag) { line.outs++; } else line.notOuts++;
                var p = GameDatabase.I.Player(kv.Key);
                if (p != null) { p.seasonRuns += kv.Value; p.seasonInnings++; if (outFlag) p.seasonOuts++; }
            }
            foreach (var kv in inn.bowlerWkts) {
                var line = season.Line(kv.Key);
                int balls; inn.bowlerBalls.TryGetValue(kv.Key, out balls);
                int runs; inn.bowlerRuns.TryGetValue(kv.Key, out runs);
                line.wickets += kv.Value; line.ballsBowled += balls; line.runsConceded += runs;
                var p = GameDatabase.I.Player(kv.Key);
                if (p != null) { p.seasonWickets += kv.Value; p.seasonBallsBowled += balls; p.seasonRunsConceded += runs; }
            }
        }

        /// Simulate the AI-vs-AI fixtures of the current round (same matchday window).
        public static void SimRound(SeasonState season, GameDatabase db, string userTeam) {
            var round = season.CurrentFixture != null ? season.CurrentFixture.round : -1;
            if (round < 0) return;
            foreach (var f in season.fixtures) {
                if (f.result != null || f.playoff || f.round != round) continue;
                if (f.home == userTeam || f.away == userTeam) continue;
                var cfg = new MatchConfig { home = f.home, away = f.away, venue = f.venue, battingPitch = MatchSetup.VenueBattingFactor(f.venue) > 1f };
                cfg.homeXI = XIManager.GetOrAutoPick(f.home);
                cfg.awayXI = XIManager.GetOrAutoPick(f.away);
                var rng = new Rng(f.matchNo * 31 + season.year);
                cfg.battingFirst = rng.Chance(0.55f) ? f.home : f.away;
                f.result = MatchSim.Simulate(cfg, f.matchNo * 977 + season.year);
                season.ApplyResult(f.result, f);
                FormFitnessSystem.UpdateAfterMatch(f.home, cfg.homeXI, null);
                FormFitnessSystem.UpdateAfterMatch(f.away, cfg.awayXI, null);
            }
        }

        /// True when all 70 league games are done and playoffs can begin.
        public static bool LeagueDone(SeasonState season) {
            foreach (var f in season.fixtures) if (!f.playoff && f.result == null) return false;
            return true;
        }

        public static void BeginPlayoffsIfReady(SeasonState season, GameDatabase db) {
            if (!LeagueDone(season) || season.playoffsDone) return;
            season.StartPlayoffs(db);
            season.playoffsDone = true;
        }

        public static void StartNewSeason(GameManager gm) {
            var db = GameDatabase.I;
            ContractManager.EndOfSeasonRoll(db);
            FormFitnessSystem.ResetForNewSeason(db);
            var nextYear = gm.Season.year + 1;
            gm.Season = SeasonState.Create(db, gm.UserTeamId, nextYear);
            gm.PendingAuctionFirst = true;
            gm.AutoSave();
        }
    }
}
