using System;
using System.Collections.Generic;

namespace ECricket {
    [Serializable]
    public class Fixture {
        public int matchNo;            // 0..69 league, then playoff codes
        public int round;              // scheduling round for UI grouping
        public string home, away;      // team ids
        public string venue;
        public bool playoff; public string playoffRound; // "Q1","EL","Q2","F"
        public MatchResult result;
    }

    [Serializable]
    public class MatchResult {
        public string winner;          // team id or "" for no result
        public int homeRuns, homeWkts; public float homeOvers;
        public int awayRuns, awayWkts; public float awayOvers;
        public string potmPlayerId;
        public bool superOver;
        public string summary;
    }

    [Serializable]
    public class SeasonRow {          // points-table row
        public string team; public int played, won, lost, nr, points;
        public float runsFor, ballsFor, runsAgainst, ballsAgainst;
        public float Nrr {
            get {
                float fOvers = ballsFor / 6f, aOvers = ballsAgainst / 6f;
                if (fOvers <= 0f || aOvers <= 0f) return 0f;
                return (runsFor / fOvers) - (runsAgainst / aOvers);
            }
        }
    }

    [Serializable]
    public class PlayerSeasonLine {
        public string playerId; public int runs, balls, outs, innings, notOuts;
        public int wickets, ballsBowled, runsConceded;
        public float BatAvg { get { return outs > 0 ? (float)runs / outs : (runs > 0 ? runs : 0f); } }
        public float BatSR { get { return balls > 0 ? (float)runs / balls * 100f : 0f; } }
        public float BowlEcon { get { return ballsBowled > 0 ? (float)runsConceded / ballsBowled * 6f : 0f; } }
        public float BowlAvg { get { return wickets > 0 ? (float)runsConceded / wickets : 0f; } }
    }
}
