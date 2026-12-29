using System;
using System.Collections.Generic;

namespace ECricket {
    /// A full IPL season: 70 league games (14 per team) + Q1, Eliminator, Q2, Final.
    [Serializable]
    public class SeasonState {
        public int year = 2026;
        public string userTeam;
        public int nextMatchIndex = 0;
        public bool playoffsDone;
        public bool championDecided;
        public string championTeam;
        public string runnerUpTeam;
        public List<Fixture> fixtures = new List<Fixture>();
        public List<SeasonRow> table = new List<SeasonRow>();
        public List<PlayerSeasonLine> playerStats = new List<PlayerSeasonLine>();

        public Fixture CurrentFixture {
            get { return (nextMatchIndex >= 0 && nextMatchIndex < fixtures.Count) ? fixtures[nextMatchIndex] : null; }
        }

        public static SeasonState Create(GameDatabase db, string userTeam, int year) {
            var s = new SeasonState();
            s.year = year; s.userTeam = userTeam;
            s.BuildSchedule(db);
            s.ResetTable(db);
            return s;
        }

        // Each pair meets once (45 games) + 25 extra meetings = 70 games.
        // Single meetings form a circulant (distance 1 & 3) so every team gets
        // exactly 4 singles + 5 doubles = 14 games. Rounds are greedy-grouped.
        private void BuildSchedule(GameDatabase db) {
            var ids = new List<string>(db.TeamIds);
            int n = ids.Count; // 10
            var pairs = new List<int[]>();
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    pairs.Add(new[] { i, j });
            var rng = new Rng(year * 131 + 7);
            for (int i = pairs.Count - 1; i > 0; i--) { int j = rng.Int(0, i + 1); var t = pairs[i]; pairs[i] = pairs[j]; pairs[j] = t; }

            var games = new List<int[]>(pairs); // 45 single meetings
            var doubles = new List<int[]>();
            foreach (var g in pairs) {
                int d = g[1] - g[0];
                int dist = d < n - d ? d : n - d;
                if (dist != 1 && dist != 3) doubles.Add(g);
            }
            games.AddRange(doubles); // +25 -> 70 games, 14 per team

            for (int i = games.Count - 1; i > 0; i--) { int j = rng.Int(0, i + 1); var t = games[i]; games[i] = games[j]; games[j] = t; }

            int matchNo = 1, round = 1, gamesInRound = 0;
            var roundUsed = new bool[n];
            int homeTally = 0;
            foreach (var g in games) {
                int a = g[0], b = g[1];
                // home/away balance across the season
                bool homeA = (a + b + homeTally) % 2 == 0;
                homeTally++;
                string homeId = homeA ? ids[a] : ids[b];
                string awayId = homeA ? ids[b] : ids[a];
                var f = new Fixture {
                    matchNo = matchNo++,
                    round = round,
                    home = homeId,
                    away = awayId,
                    venue = db.Team(homeId).venue
                };
                fixtures.Add(f);
                gamesInRound++;
                if (gamesInRound >= 5) { gamesInRound = 0; round++; System.Array.Clear(roundUsed, 0, n); }
            }
        }

        public void ResetTable(GameDatabase db) {
            table.Clear();
            foreach (var id in db.TeamIds) table.Add(new SeasonRow { team = id });
        }

        public SeasonRow Row(string teamId) {
            for (int i = 0; i < table.Count; i++) if (table[i].team == teamId) return table[i];
            return null;
        }

        public void ApplyResult(MatchResult r, Fixture f) {
            var homeRow = Row(f.home); var awayRow = Row(f.away);
            if (homeRow == null || awayRow == null) return;
            homeRow.played++; awayRow.played++;
            homeRow.runsFor += r.homeRuns; homeRow.ballsFor += (int)(r.homeOvers * 6f);
            homeRow.runsAgainst += r.awayRuns; homeRow.ballsAgainst += (int)(r.awayOvers * 6f);
            awayRow.runsFor += r.awayRuns; awayRow.ballsFor += (int)(r.awayOvers * 6f);
            awayRow.runsAgainst += r.homeRuns; awayRow.ballsAgainst += (int)(r.homeOvers * 6f);
            if (string.IsNullOrEmpty(r.winner)) { homeRow.nr++; awayRow.nr++; homeRow.points++; awayRow.points++; }
            else if (r.winner == f.home) { homeRow.won++; awayRow.lost++; homeRow.points += 2; }
            else { awayRow.won++; homeRow.lost++; awayRow.points += 2; }
        }

        public List<string> Standings() {
            var ids = new List<string>();
            var sorted = new List<SeasonRow>(table);
            sorted.Sort((a, b) => {
                int c = b.points.CompareTo(a.points);
                if (c != 0) return c;
                return b.Nrr.CompareTo(a.Nrr);
            });
            foreach (var r in sorted) ids.Add(r.team);
            return ids;
        }

        public PlayerSeasonLine Line(string playerId) {
            for (int i = 0; i < playerStats.Count; i++) if (playerStats[i].playerId == playerId) return playerStats[i];
            var l = new PlayerSeasonLine { playerId = playerId };
            playerStats.Add(l);
            return l;
        }

        public void StartPlayoffs(GameDatabase db) {
            var st = Standings();
            AddPlayoff("Q1", st[0], st[1], db);
            AddPlayoff("EL", st[2], st[3], db);
            nextMatchIndex = fixtures.Count - 2; // Q1 is next to play
        }
        private void AddPlayoff(string code, string a, string b, GameDatabase db) {
            var f = new Fixture { matchNo = fixtures.Count + 1, playoff = true, playoffRound = code,
                                  home = a, away = b, venue = db.Team(a).venue, round = 999 };
            fixtures.Add(f);
        }

        /// Returns next playoff fixture to create after current one resolves, or null when season complete.
        public Fixture AfterPlayoffResult(MatchResult r, GameDatabase db) {
            var current = fixtures[nextMatchIndex];
            string w = r.winner, l = r.winner == current.home ? current.away : current.home;
            var st = Standings();
            switch (current.playoffRound) {
                case "Q1":
                    // winner -> Final slot; loser waits for Q2. Next to play: the Eliminator.
                    AddPlayoff("F", w, "TBD", db);
                    AddPlayoff("Q2", "TBD", l, db);
                    foreach (var f in fixtures) if (f.playoffRound == "EL") return f;
                    return null;
                case "EL": {
                    // Eliminator winner joins loser of Q1 in Qualifier 2
                    foreach (var f in fixtures) if (f.playoffRound == "Q2" && f.home == "TBD") { f.home = w; return f; }
                    return null;
                }
                case "Q2": {
                    // fill final slot
                    for (int i = fixtures.Count - 1; i >= 0; i--) {
                        if (fixtures[i].playoffRound == "F" && fixtures[i].away == "TBD") { fixtures[i].away = w; fixtures[i].venue = db.Team(fixtures[i].home).venue; break; }
                    }
                    for (int i = fixtures.Count - 1; i >= 0; i--)
                        if (fixtures[i].playoffRound == "F") return fixtures[i];
                    return null;
                }
                case "F":
                    championTeam = w; runnerUpTeam = l; championDecided = true;
                    var t = db.Team(w); if (t != null) t.titlesWon++;
                    return null;
            }
            return null;
        }

        public Fixture NextPlayoffToPlay() {
            for (int i = nextMatchIndex; i < fixtures.Count; i++) if (fixtures[i].playoff && fixtures[i].result == null) return fixtures[i];
            return null;
        }
    }
}
