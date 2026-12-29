using System;
using System.Collections.Generic;

namespace ECricket {
    public enum WicketType { None, Bowled, Caught, CaughtBehind, LBW, RunOut, Stumped }

    [Serializable]
    public class BallEvent {
        public int innings, over, ballInOver;
        public string battingTeam, bowlingTeam;
        public string batterId, bowlerId, fielderId, nonStrikerId;
        public int runsTotal;
        public string extra = "";          // "", wide, noball, bye, legbye
        public bool wicket; public WicketType wicketType;
        public bool legal = true;          // counts as one of the 6 balls
        public bool freeHitActive, freeHitNext;
        public int shotId, shotVariant, deliveryId;
        public float timing;               // manual timing quality 0..1 (AI fills 0.75)
        public int batterRuns;             // credited to striker
        public string commentaryEvent;
    }

    [Serializable]
    public class InningsState {
        public int index;                          // 1 or 2
        public string battingTeam, bowlingTeam;
        public int runs, wickets, balls;
        public int target = -1;
        public string strikerId, nonStrikerId;
        public string currentBowlerId, lastBowlerId;
        public List<string> battingOrder = new List<string>();
        public List<string> bowlerPool = new List<string>();
        public int nextBatterIdx = 2;
        public bool freeHit = false;
        public Dictionary<string, int> batterRuns = new Dictionary<string, int>();
        public Dictionary<string, int> batterBalls = new Dictionary<string, int>();
        public Dictionary<string, int> batterFours = new Dictionary<string, int>();
        public Dictionary<string, int> batterSixes = new Dictionary<string, int>();
        public Dictionary<string, bool> batterOut = new Dictionary<string, bool>();
        public Dictionary<string, int> bowlerBalls = new Dictionary<string, int>();
        public Dictionary<string, int> bowlerRuns = new Dictionary<string, int>();
        public Dictionary<string, int> bowlerWkts = new Dictionary<string, int>();
        public List<string> fallOfWickets = new List<string>();
        public int maidensThisOver = 0; // internal

        public float OversLeft { get { return (GameConfig.OversPerInnings * 6 - balls) / 6f; } }
        public int RunsNeeded { get { return target < 0 ? 0 : (target - runs > 0 ? target - runs : 0); } }
        public float CurrentRR { get { return balls > 0 ? (float)runs / balls * 6f : 0f; } }
        public float RequiredRR { get { if (target < 0 || balls >= GameConfig.OversPerInnings * 6) return 0f; return (float)RunsNeeded / (GameConfig.OversPerInnings * 6 - balls) * 6f; } }
        public string ScoreLine { get { return runs + "/" + wickets + " (" + (balls / 6) + "." + (balls % 6) + ")"; } }
    }

    public struct BallInput {
        public bool manualBat, manualBowl;
        public int shotId, shotVariant;
        public float batTiming;          // 0..1
        public int deliveryId;
        public float bowlQuality;        // 0..1 (meter accuracy)
        public int lineIndex, lengthIndex;
        public static BallInput AI() { var b = new BallInput(); b.batTiming = 0.75f; b.bowlQuality = 0.7f; return b; }
    }

    /// Deterministic T20 ball-by-ball engine. Pure C#; presentation reads events.
    public class MatchEngine {
        public MatchConfig Config;
        public InningsState[] Innings = new InningsState[2];
        public int CurrentInnings = 1;
        public Rng rng;
        public MatchResult Result;
        public bool Finished;
        private GameDatabase db;
        private int _potmScore = int.MinValue; private string _potmId;

        public InningsState Inn { get { return Innings[CurrentInnings - 1]; } }

        public MatchEngine(MatchConfig cfg, int seed) {
            Config = cfg; rng = new Rng(seed); db = GameDatabase.I;
            Innings[0] = BuildInnings(1, cfg.battingFirst, cfg.battingFirst == cfg.home ? cfg.away : cfg.home,
                                      cfg.battingFirst == cfg.home ? cfg.homeXI : cfg.awayXI,
                                      cfg.battingFirst == cfg.home ? cfg.awayBowlerPool : cfg.homeBowlerPool);
            Innings[1] = BuildInnings(2, cfg.battingFirst == cfg.home ? cfg.away : cfg.home,
                                      cfg.battingFirst,
                                      cfg.battingFirst == cfg.home ? cfg.awayXI : cfg.homeXI,
                                      cfg.battingFirst == cfg.home ? cfg.homeBowlerPool : cfg.awayBowlerPool);
        }

        private InningsState BuildInnings(int idx, string batTeam, string bowlTeam, List<string> order, List<string> bowlers) {
            var inn = new InningsState();
            inn.index = idx; inn.battingTeam = batTeam; inn.bowlingTeam = bowlTeam;
            inn.battingOrder = new List<string>(order);
            inn.bowlerPool = new List<string>(bowlers);
            if (inn.battingOrder.Count >= 2) { inn.strikerId = inn.battingOrder[0]; inn.nonStrikerId = inn.battingOrder[1]; }
            return inn;
        }

        public void SetBowler(string bowlerId) {
            Inn.lastBowlerId = Inn.currentBowlerId;
            Inn.currentBowlerId = bowlerId;
        }

        public string AutoPickBowler() {
            var rngLocal = rng;
            string best = null; float bestScore = -1f;
            var phase = Phase();
            foreach (var id in Inn.bowlerPool) {
                if (id == Inn.lastBowlerId) continue;
                var p = db.Player(id);
                if (p == null || !AvailableForBowling(p)) continue;
                int balls = Inn.bowlerBalls.ContainsKey(id) ? Inn.bowlerBalls[id] : 0;
                if (balls >= 24) continue; // max 4 overs
                float score = p.BowlRating;
                if (phase == "death") score += p.Bowl == BowlType.Fast || p.Bowl == BowlType.FastMed ? 12f : -6f;
                if (phase == "powerplay") score += p.Bowl == BowlType.Fast || p.Bowl == BowlType.FastMed ? 6f : 0f;
                score -= balls * 0.8f;
                score += rngLocal.Range(0f, 8f);
                if (score > bestScore) { bestScore = score; best = id; }
            }
            if (best == null) { // any legal bowler
                foreach (var id in Inn.bowlerPool) if (id != Inn.lastBowlerId && (Inn.bowlerBalls.ContainsKey(id) ? Inn.bowlerBalls[id] : 0) < 24) { best = id; break; }
            }
            if (best == null) best = Inn.bowlerPool[0];
            SetBowler(best);
            return best;
        }
        private bool AvailableForBowling(PlayerData p) {
            if (p.injuredForMatches > 0) return false;
            if (p.Bowl == BowlType.None) return false;
            if (p.BowlRating < 34f && p.Role == Role.Batter) return false;
            return true;
        }

        public string Phase() {
            int over = Inn.balls / 6;
            if (over < GameConfig.PowerplayOvers) return "powerplay";
            if (over >= 15) return "death";
            return "middle";
        }

        /// Resolve one ball. Call after SetBowler/AutoPickBowler. Input decides manual vs AI behaviour per side.
        public BallEvent NextBall(BallInput input, MatchAI ai) {
            var inn = Inn;
            var e = new BallEvent();
            e.innings = inn.index;
            e.over = inn.balls / 6; e.ballInOver = inn.balls % 6 + 1;
            e.battingTeam = inn.battingTeam; e.bowlingTeam = inn.bowlingTeam;
            e.batterId = inn.strikerId; e.nonStrikerId = inn.nonStrikerId;
            e.bowlerId = inn.currentBowlerId;
            e.freeHitActive = inn.freeHit;

            var batter = db.Player(e.batterId) ?? FallbackPlayer(e.batterId);
            var bowler = db.Player(e.bowlerId) ?? FallbackPlayer(e.bowlerId);

            // --- choose shot & delivery
            float aggression = ai.BattingAggression(this);
            int shotId = 0, variant = 1; float timing = 0.75f;
            if (input.manualBat) {
                shotId = input.shotId; variant = input.shotVariant; timing = input.batTiming;
            } else {
                var pickedShot = ShotLibrary.PickForAI(aggression, IsSpin(bowler), rng);
                shotId = pickedShot.id; variant = ai.PickVariant(pickedShot, aggression);
                timing = ai.TimingQuality(batter, bowler, this);
            }
            var shotBase = ShotLibrary.ById(shotId) ?? ShotLibrary.Named[0];
            var shot = ShotLibrary.Variant(shotBase, variant);
            e.shotId = shotId; e.shotVariant = variant; e.timing = timing;

            int delId; float bowlQ;
            if (input.manualBowl) { delId = input.deliveryId; bowlQ = input.bowlQuality; }
            else {
                var pickedDel = DeliveryLibrary.PickForAI(ai.BowlAggression(this), Phase(), rng);
                delId = pickedDel.id; bowlQ = ai.BowlExecution(bowler, this);
            }
            var del = DeliveryLibrary.ById(delId) ?? DeliveryLibrary.All[0];
            e.deliveryId = delId;

            // --- extras first (wide / no-ball) unless free hit (no-ball impossible, wide still possible)
            float wideP = del.ballRisk * 0.45f * (1f - bowlQ);
            float noBallP = inn.freeHit ? 0f : del.ballRisk * 0.12f * (1f - bowlQ);
            float r = (float)rng.NextDouble();
            if (r < wideP) {
                e.extra = "wide"; e.runsTotal = 1; e.legal = false;
                inn.runs += 1; AddBowlerRuns(inn, e.bowlerId, 1);
                e.commentaryEvent = "wide";
                FinalizeEvent(inn, e);
                return e;
            }
            if (r < wideP + noBallP) {
                e.extra = "noball"; e.runsTotal = 1; e.legal = false;
                inn.runs += 1; AddBowlerRuns(inn, e.bowlerId, 1);
                inn.freeHit = true;
                e.commentaryEvent = "noBall";
                e.freeHitNext = true;
                FinalizeEvent(inn, e);
                return e;
            }

            // --- outcome distribution
            var w = shot.weights;
            float[] o = new float[7];
            o[0] = w.dot; o[1] = w.one; o[2] = w.two; o[3] = w.three; o[4] = w.four; o[5] = w.six; o[6] = w.outw;

            float batAdv = (batter.BatRating - bowler.BowlRating) / 100f;      // -0.6..0.6
            float delQuality = 0.8f + bowlQ * 0.4f;
            float timingMul = 0.45f + timing * 0.75f;                          // 0.45..1.2
            float matchup = IsSpin(bowler) ? shot.vsSpin : shot.vsPace;
            float aggressionMul = 0.75f + aggression * 0.5f;
            float pitchMul = Config.battingPitch ? 1.12f : 0.92f;
            float pressureMul = 1f;

            for (int i = 0; i < 4; i++) o[i] *= delQuality * pitchMul * (1f + batAdv * 0.4f);
            o[4] *= timingMul * aggressionMul * pitchMul * (1f + batAdv * 0.7f) * matchup * del.econW;
            o[5] *= timingMul * aggressionMul * pitchMul * (1f + batAdv) * matchup * del.econW * (batter.BatRating / 70f);
            o[6] *= delQuality * del.wicketW * (1f - batAdv * 0.8f) * (2f - timing) * matchup;
            if (e.freeHitActive) o[6] = 0f;                                    // free hit: no dismissal
            if (shot.family == "Defence") { o[4] *= 0.1f; o[5] = 0f; }
            if (inn.target > 0) {
                // chase pressure: protect wickets when needed RR is high but wickets few
                if (inn.wickets >= 7 && inn.RequiredRR > 11f) pressureMul = 1.15f;
            }
            o[6] *= pressureMul;

            int idx = rng.WeightedIndex(o);
            if (idx == 6 && e.freeHitActive) idx = 4; // safety

            // --- apply outcome
            switch (idx) {
                case 0: e.runsTotal = 0; break;
                case 1: e.runsTotal = 1; break;
                case 2: e.runsTotal = 2; break;
                case 3: e.runsTotal = 3; break;
                case 4: e.runsTotal = 4; break;
                case 5: e.runsTotal = 6; break;
                case 6: e.runsTotal = ResolveWicket(inn, e, shot, del, batter, bowler, ai); break;
            }
            e.commentaryEvent = idx == 6 ? CommentaryForWicket(e.wicketType, del) : CommentaryForRuns(e.runsTotal, del);

            // batter credit & strike rotation
            if (e.runsTotal > 0 && !e.wicket) {
                int credited = e.runsTotal;
                if (e.runsTotal == 4) { IncDict(inn.batterFours, e.batterId); credited = 4; }
                else if (e.runsTotal == 6) { IncDict(inn.batterSixes, e.batterId); credited = 6; }
                inn.runs += e.runsTotal;
                AddBowlerRuns(inn, e.bowlerId, e.runsTotal);
                IncDict(inn.batterRuns, e.batterId, credited);
                IncDict(inn.batterBalls, e.batterId);
                if (e.runsTotal % 2 == 1) SwapStrike(inn);
            } else if (!e.wicket) {
                IncDict(inn.batterBalls, e.batterId);
            }

            if (e.legal) {
                inn.balls++;
                IncDict(inn.bowlerBalls, e.bowlerId);
                // over complete
                if (inn.balls % 6 == 0) {
                    inn.freeHit = false;
                    SwapStrike(inn);
                }
            }
            if (e.freeHitNext) inn.freeHit = true;

            // milestones
            int truns; inn.batterRuns.TryGetValue(e.batterId, out truns);
            if (truns >= 100 && idx != 6 && !e.commentaryEvent.StartsWith("wicket") && (truns - e.runsTotal) < 100) e.commentaryEvent = "hundred";
            else if (truns >= 50 && idx != 6 && (truns - e.runsTotal) < 50 && truns >= 50) e.commentaryEvent = "fifty";

            FinalizeEvent(inn, e);
            CheckInningsEnd();
            TrackPOTM(e, batter, bowler);
            return e;
        }

        private void FinalizeEvent(InningsState inn, BallEvent e) {
            // record FOW happens in ResolveWicket; here: nothing extra
        }

        private int ResolveWicket(InningsState inn, BallEvent e, ShotDTO shot, DeliveryDTO del, PlayerData batter, PlayerData bowler, MatchAI ai) {
            // choose wicket type by context
            WicketType wt;
            float roll = (float)rng.NextDouble();
            bool aerial = shot.aerial || shot.family == "Maximum" || shot.family == "Slog";
            if (aerial) wt = roll < 0.72f ? WicketType.Caught : (roll < 0.85f ? WicketType.Bowled : WicketType.LBW);
            else if (del.length == "york") wt = roll < 0.6f ? WicketType.Bowled : WicketType.LBW;
            else if (del.type == "spin") {
                if (roll < 0.3f) wt = WicketType.Bowled;
                else if (roll < 0.55f) wt = WicketType.Caught;
                else if (roll < 0.72f) wt = WicketType.LBW;
                else if (roll < 0.85f) wt = WicketType.Stumped;
                else wt = WicketType.CaughtBehind;
            } else {
                if (roll < 0.25f) wt = WicketType.Bowled;
                else if (roll < 0.6f) wt = WicketType.Caught;
                else if (roll < 0.75f) wt = WicketType.CaughtBehind;
                else if (roll < 0.9f) wt = WicketType.LBW;
                else wt = WicketType.RunOut;
            }
            // run-outs also happen on running balls
            if (e.runsTotal == 0 && wt == WicketType.None && rng.Chance(0.02f)) wt = WicketType.RunOut;
            e.wicket = true; e.wicketType = wt;
            e.runsTotal = wt == WicketType.RunOut ? rng.Int(0, 2) : 0;
            e.fielderId = FieldingEngine.PickFielder(inn.bowlingTeam, wt, e.batterId, rng);
            inn.runs += e.runsTotal;
            if (e.runsTotal > 0) AddBowlerRuns(inn, e.bowlerId, 0); // run-out runs not to bowler
            if (wt != WicketType.RunOut) IncDict(inn.bowlerWkts, e.bowlerId);
            IncDict(inn.batterBalls, e.batterId);
            inn.batterOut[e.batterId] = true;
            inn.fallOfWickets.Add(string.Format("{0}-{1} ({2}, {3}.{4})", inn.runs, inn.wickets + 1, NameOf(e.batterId), inn.balls / 6, inn.balls % 6));
            inn.wickets++;
            if (inn.wickets >= 10) { e.legal = true; }
            // next batter in
            if (inn.wickets < 10 && inn.nextBatterIdx < inn.battingOrder.Count) {
                inn.strikerId = inn.battingOrder[inn.nextBatterIdx]; inn.nextBatterIdx++;
            }
            return e.runsTotal;
        }

        private void CheckInningsEnd() {
            var inn = Inn;
            bool oversDone = inn.balls >= GameConfig.OversPerInnings * 6;
            bool allOut = inn.wickets >= 10;
            bool chased = inn.index == 2 && inn.target > 0 && inn.runs >= inn.target;
            if (oversDone || allOut || chased) {
                if (inn.index == 1) {
                    Innings[1].target = inn.runs + 1;
                    CurrentInnings = 2;
                } else {
                    BuildResult();
                }
            }
        }

        public bool InningsBreakPending { get { return Innings[1].target > 0 && CurrentInnings == 2 && Innings[1].runs == 0 && Innings[1].balls == 0 && !BreakShown; } }
        public bool BreakShown;

        private void BuildResult() {
            Finished = true;
            var r = new MatchResult();
            var i1 = Innings[0]; var i2 = Innings[1];
            r.homeRuns = Config.battingFirst == Config.home ? i1.runs : i2.runs;
            r.awayRuns = Config.battingFirst == Config.home ? i2.runs : i1.runs;
            r.homeWkts = Config.battingFirst == Config.home ? i1.wickets : i2.wickets;
            r.awayWkts = Config.battingFirst == Config.home ? i2.wickets : i1.wickets;
            r.homeOvers = Config.battingFirst == Config.home ? i1.balls / 6f : i2.balls / 6f;
            r.awayOvers = Config.battingFirst == Config.home ? i2.balls / 6f : i1.balls / 6f;
            if (i2.runs >= i2.target) {
                r.winner = i2.battingTeam;
                int wktsLeft = 10 - i2.wickets;
                int ballsLeft = GameConfig.OversPerInnings * 6 - i2.balls;
                r.summary = i2.battingTeam + " won by " + wktsLeft + " wickets (" + ballsLeft + " balls left)";
            } else if (i2.runs == i2.target - 1) {
                r.winner = ""; r.superOver = true;
                r.summary = "Match tied — Super Over!";
            } else {
                r.winner = i1.battingTeam;
                r.summary = i1.battingTeam + " won by " + (i1.runs - i2.runs) + " runs";
            }
            r.potmPlayerId = _potmId != null ? _potmId : (i1.battingOrder.Count > 0 ? i1.battingOrder[0] : "");
            Result = r;
        }

        private void TrackPOTM(BallEvent e, PlayerData batter, PlayerData bowler) {
            int runs; Inn.batterRuns.TryGetValue(e.batterId, out runs);
            int scoreB = runs * 2;
            int bw; Inn.bowlerWkts.TryGetValue(e.bowlerId, out bw);
            int br; Inn.bowlerRuns.TryGetValue(e.bowlerId, out br);
            int scoreBwl = bw * 25 - br;
            if (scoreB > _potmScore) { _potmScore = scoreB; _potmId = e.batterId; }
            if (scoreBwl > _potmScore) { _potmScore = scoreBwl; _potmId = e.bowlerId; }
        }

        private string CommentaryForRuns(int runs, DeliveryDTO del) {
            switch (runs) {
                case 0: return "dot";
                case 1: return "single";
                case 2: return "two";
                case 3: return "three";
                case 4: return "four";
                case 6: return "six";
                default: return "single";
            }
        }
        private string CommentaryForWicket(WicketType wt, DeliveryDTO del) {
            switch (wt) {
                case WicketType.Bowled: return del.length == "york" ? "wicketBowledYorker" : "wicketBowled";
                case WicketType.Caught: return "wicketCaught";
                case WicketType.CaughtBehind: return "wicketCaughtBehind";
                case WicketType.LBW: return "wicketLBW";
                case WicketType.RunOut: return "wicketRunOut";
                case WicketType.Stumped: return "wicketStumped";
                default: return "wicketBowled";
            }
        }

        private void SwapStrike(InningsState inn) { var t = inn.strikerId; inn.strikerId = inn.nonStrikerId; inn.nonStrikerId = t; }
        private void AddBowlerRuns(InningsState inn, string bowlerId, int runs) { IncDict(inn.bowlerRuns, bowlerId, runs); }
        private static void IncDict(Dictionary<string, int> d, string k, int by = 1) { int v; d.TryGetValue(k, out v); d[k] = v + by; }
        private string NameOf(string id) { var p = db.Player(id); return p != null ? p.name : id; }
        private bool IsSpin(PlayerData p) { var b = p.Bowl; return b == BowlType.OffSpin || b == BowlType.LegSpin || b == BowlType.LeftOrth || b == BowlType.LeftWrist; }

        private static class Mathf2 { public static int Max(int a, int b) { return a > b ? a : b; } }
        private PlayerData FallbackPlayer(string id) {
            var p = new PlayerData { id = id, name = id, team = "", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 2, country = "India" };
            return p;
        }
    }

    [Serializable]
    public class MatchConfig {
        public string home, away, venue;
        public string battingFirst;                     // team id
        public bool battingPitch = true;
        public List<string> homeXI = new List<string>();
        public List<string> awayXI = new List<string>();
        public List<string> homeImpact = new List<string>();
        public List<string> awayImpact = new List<string>();
        public List<string> homeBowlerPool = new List<string>();
        public List<string> awayBowlerPool = new List<string>();
        public string tossWinner, tossDecision;
    }
}
