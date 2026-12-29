using System;
using System.Collections.Generic;

namespace ECricket {
    [Serializable]
    public class AuctionLot {
        public string playerId;
        public float basePriceCr;
        public float currentBidCr;
        public string highBidder;      // team id or ""
        public string status;          // "pending","live","sold","unsold"
        public List<string> bidHistory = new List<string>();
    }

    [Serializable]
    public class AuctionResult {
        public List<string> sold = new List<string>();      // "playerId|teamId|price"
        public List<string> unsold = new List<string>();
        public float topBidCr; public string topBuyerTeam; public string topPlayerId;
    }

    /// Full auction run state (user participates; AI teams bid via BiddingAI).
    public class AuctionState {
        public float purseCapCr = GameConfig.DefaultPurseCrore;
        public List<AuctionLot> lots = new List<AuctionLot>();
        public int currentLot = -1;
        public AuctionResult result = new AuctionResult();
    }
}
