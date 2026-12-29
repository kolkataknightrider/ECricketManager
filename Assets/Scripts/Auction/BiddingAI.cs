using System.Collections.Generic;

namespace ECricket {
    /// AI auction valuation & bidding: role needs, purse pacing, star-chasing aggression.
    public class BiddingAI {
        private string _teamId;
        private Rng _rng = new Rng();
        private int _playersBought;

        public BiddingAI(string teamId) { _teamId = teamId; }

        public float Valuation(PlayerData p, GameDatabase db, AuctionState state) {
            var team = db.Team(_teamId);
            float purse = team.purseCr;
            int roster = db.AllPlayersOf(_teamId).Count;
            int need = GameConfig.SquadMax - roster;
            if (need <= 0) return 0f;
            // role need
            float roleNeed = 1f;
            int bowlers = 0, batters = 0, keepers = 0;
            foreach (var pl in db.AllPlayersOf(_teamId)) {
                if (pl.keeper) keepers++;
                if (pl.Bowl != BowlType.None && pl.BowlRating > 45f) bowlers++;
                if (pl.BatRating > 55f) batters++;
            }
            if (p.Bowl != BowlType.None && p.BowlRating > 45f && bowlers < 8) roleNeed = 1.25f;
            if (p.keeper && keepers == 0) roleNeed = 1.35f;
            if (p.BatRating > 60f && batters < 9) roleNeed = 1.15f;
            // budget pacing: keep reserve for remaining slots
            float perSlot = purse / System.Math.Max(1, need);
            float maxBid = System.Math.Min(perSlot * 1.6f, purse * 0.35f);
            float value = MarketValue(p);
            float bid = value * roleNeed;
            // aggression / star chase
            if (p.scout >= 5 && _rng.Chance(0.35f)) bid *= 1.4f;
            bid = System.Math.Min(bid, maxBid);
            bid *= _rng.Range(0.85f, 1.1f);
            return (float)System.Math.Round(bid * 20f) / 20f; // to 0.05 cr
        }
        private static float MarketValue(PlayerData p) {
            float v = GameConfig.BasePriceForScout(p.scout) * 2.2f;
            if (p.stats != null) {
                if (p.stats.wkts > 0) v += System.Math.Min(p.stats.wkts / 30f, 6f);
                if (p.stats.runs > 0) v += System.Math.Min(p.stats.runs / 1200f, 6f);
            }
            if (p.age < 24) v *= 1.3f;
            return v;
        }
        /// Decide whether AI raises to 'newBid'. Called by AuctionManager each raise.
        public bool WillRaise(PlayerData p, float newBidCr, GameDatabase db, AuctionState state) {
            if (_playersBought >= 3 && p.scout < 4 && _rng.Chance(0.6f)) return false;
            var team = db.Team(_teamId);
            if (newBidCr > team.purseCr) return false;
            float v = Valuation(p, db, state);
            if (v <= 0f) return false;
            float tolerance = _rng.Range(0.9f, 1.15f);
            return newBidCr <= v * tolerance;
        }
        public void OnBuy(PlayerData p, float price) { _playersBought++; }
    }
}
