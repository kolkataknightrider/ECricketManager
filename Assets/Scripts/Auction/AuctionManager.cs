using System;
using System.Collections.Generic;

namespace ECricket {
    /// Auction state machine. Lots run one at a time; user bids from UI, AI teams decide via BiddingAI.
    /// The user's own team can also be run by AI ("AI Auction" mode).
    public class AuctionManager {
        public AuctionState State = new AuctionState();
        public GameDatabase db;
        public Rng rng = new Rng();
        public bool userSkipsBidding = false;
        public bool userIsTosserTeam => !userSkipsBidding;

        public event Action<AuctionLot, string> OnLotChanged;      // (lot, commentaryEvent)
        public event Action<AuctionLot, string, float> OnBid;      // (lot, teamId, newBid)
        public event Action<AuctionLot, string, float> OnSold;     // (lot, teamId, price) teamId=="" unsold
        public event Action OnAuctionComplete;

        public AuctionManager(float purseCr) {
            db = GameDatabase.I;
            State.purseCapCr = purseCr;
            foreach (var t in db.teams) t.purseCr = purseCr;
        }

        /// Build the lot list: any player with no franchise (post-retention pool).
        public void BuildLots() {
            State.lots.Clear();
            State.result = new AuctionResult();
            var pool = new List<PlayerData>();
            foreach (var p in db.players) if (string.IsNullOrEmpty(p.team)) pool.Add(p);
            // order: marquee first (scout desc), then by role buckets
            pool.Sort((a, b) => b.scout.CompareTo(a.scout));
            foreach (var p in pool) {
                var lot = new AuctionLot {
                    playerId = p.id,
                    basePriceCr = p.priceCr > 0f ? p.priceCr : GameConfig.BasePriceForScout(p.scout),
                    status = "pending"
                };
                lot.currentBidCr = lot.basePriceCr;
                State.lots.Add(lot);
            }
        }

        public AuctionLot NextLot() {
            for (int i = State.currentLot + 1; i < State.lots.Count; i++) {
                if (State.lots[i].status == "pending") { State.currentLot = i; var lot = State.lots[i]; lot.status = "live";
                    if (OnLotChanged != null) OnLotChanged(lot, "auctionLot"); return lot; }
            }
            if (OnAuctionComplete != null) OnAuctionComplete();
            return null;
        }

        public AuctionLot Current { get { return (State.currentLot >= 0 && State.currentLot < State.lots.Count) ? State.lots[State.currentLot] : null; } }

        public bool CanBid(string teamId, float bidCr) {
            var t = db.Team(teamId);
            var lot = Current;
            if (lot == null || t == null) return false;
            int roster = db.AllPlayersOf(teamId).Count;
            if (roster >= GameConfig.SquadMax) return false;
            if (bidCr > t.purseCr) return false;
            // reserve: must keep base price x remaining slots
            int remaining = GameConfig.SquadMax - roster;
            float reserve = lot.basePriceCr * Math.Max(0, remaining - 1);
            if (t.purseCr - bidCr < reserve) return false;
            // overseas cap 8 in squad
            int overseas = 0; foreach (var p in db.AllPlayersOf(teamId)) if (p.overseas) overseas++;
            var pl = db.Player(lot.playerId);
            if (pl != null && pl.overseas && overseas >= 8) return false;
            return true;
        }

        /// User (or AI-on-user) bid. Returns error or null.
        public string UserBid(string teamId, float bidCr) {
            var lot = Current;
            if (lot == null || lot.status != "live") return "No live lot.";
            if (bidCr < lot.currentBidCr + GameConfig.BidIncrement(lot.currentBidCr) - 0.001f && lot.currentBidCr > lot.basePriceCr) return "Raise by " + GameConfig.BidIncrement(lot.currentBidCr).ToString("0.##") + " Cr";
            if (!CanBid(teamId, bidCr)) return "Purse/roster limits.";
            lot.currentBidCr = bidCr;
            lot.highBidder = teamId;
            lot.bidHistory.Add(teamId + "|" + bidCr);
            if (OnBid != null) OnBid(lot, teamId, bidCr);
            return null;
        }

        /// Advance the current lot: AI teams react to the standing bid. Call repeatedly
        /// from the coroutine driver; returns true while the lot is still live.
        public bool AuctionStep() {
            var lot = Current;
            if (lot == null || lot.status != "live") return false;
            bool anyRaise = false;
            float nextBid = lot.currentBidCr + GameConfig.BidIncrement(lot.currentBidCr);
            foreach (var t in db.teams) {
                if (t.id == lot.highBidder) continue;
                if (t.id == GameManager.I.UserTeamId && !userSkipsBidding) continue; // user decides manually
                var ai = AIFor(t.id);
                if (ai.WillRaise(db.Player(lot.playerId), nextBid, db, State)) {
                    if (CanBid(t.id, nextBid)) {
                        lot.currentBidCr = nextBid; lot.highBidder = t.id;
                        lot.bidHistory.Add(t.id + "|" + nextBid);
                        if (OnBid != null) OnBid(lot, t.id, nextBid);
                        anyRaise = true;
                        break; // one raise per step for drama
                    }
                }
            }
            if (!anyRaise) {
                // if user team had been outbid and user is manual, wait for user decision via UI
                if (!userSkipsBidding && lot.highBidder != GameManager.I.UserTeamId && UserCanStillBid(lot)) {
                    if (OnLotChanged != null) OnLotChanged(lot, "goingOnce");
                    return true;
                }
                Hammer();
                return false;
            }
            return true;
        }

        private bool UserCanStillBid(AuctionLot lot) {
            return CanBid(GameManager.I.UserTeamId, lot.currentBidCr + GameConfig.BidIncrement(lot.currentBidCr));
        }

        public void Hammer() {
            var lot = Current;
            if (lot == null) return;
            var p = db.Player(lot.playerId);
            if (!string.IsNullOrEmpty(lot.highBidder) && lot.currentBidCr >= lot.basePriceCr) {
                lot.status = "sold";
                p.team = lot.highBidder;
                p.priceCr = lot.currentBidCr;
                SquadManager.Charge(lot.highBidder, lot.currentBidCr);
                State.result.sold.Add(p.id + "|" + lot.highBidder + "|" + lot.currentBidCr);
                AIFor(lot.highBidder).OnBuy(p, lot.currentBidCr);
                if (lot.currentBidCr > State.result.topBidCr) {
                    State.result.topBidCr = lot.currentBidCr; State.result.topBuyerTeam = lot.highBidder; State.result.topPlayerId = p.id;
                }
                if (OnSold != null) OnSold(lot, lot.highBidder, lot.currentBidCr);
            } else {
                lot.status = "unsold";
                State.result.unsold.Add(p.id);
                if (OnSold != null) OnSold(lot, "", lot.basePriceCr);
            }
            db.SyncRosters();
        }

        public void Finish() {
            foreach (var t in db.teams) {
                // top up squads from unsold pool automatically for AI teams short of players
                var roster = db.AllPlayersOf(t.id);
                if (roster.Count >= GameConfig.SquadMin) continue;
            }
            db.SyncRosters();
        }

        private Dictionary<string, BiddingAI> _ais = new Dictionary<string, BiddingAI>();
        public BiddingAI AIFor(string teamId) {
            BiddingAI ai;
            if (!_ais.TryGetValue(teamId, out ai)) { ai = new BiddingAI(teamId); _ais[teamId] = ai; }
            return ai;
        }
    }
}
