namespace ECricket {
    /// Global, user-tunable game rules. All values are editable from Settings UI or save files.
    public static class GameConfig {
        public const string GameName = "ECricket Manager";
        public const string Version = "0.9.0";
        public const int SquadMin = 18;          // min roster for validation
        public const int SquadMax = 25;          // real IPL squad size
        public const int MaxOverseasInXI = 4;    // IPL rule
        public const int MaxRetentions = 6;      // pre-auction retentions
        public const int LeagueMatchesPerTeam = 14;
        public const int OversPerInnings = 20;
        public const int PowerplayOvers = 6;
        public const float DefaultPurseCrore = 120f;   // product spec default
        public const float RealIPL2026PurseCrore = 125f; // actual 2026 cap
        public const float FreeHitRunsBonus = 0f;      // free hit handled via wicket-nullification
        // Bid increment ladder (crore)
        public static float BidIncrement(float currentBid) {
            if (currentBid < 1f) return 0.2f;
            if (currentBid < 2f) return 0.4f;
            if (currentBid < 3f) return 0.6f;
            if (currentBid < 5f) return 0.8f;
            return 1.0f;
        }
        public static float BasePriceForScout(int scoutTier) {
            switch (scoutTier) {
                case 5: return 2.0f;
                case 4: return 1.5f;
                case 3: return 1.0f;
                case 2: return 0.5f;
                default: return 0.3f;
            }
        }
    }
}
