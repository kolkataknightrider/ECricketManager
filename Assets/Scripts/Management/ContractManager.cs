using System.Collections.Generic;

namespace ECricket {
    /// Contracts: wage = auction price amortised over contract years; renewal charges purse.
    public static class ContractManager {
        public static float RenewalCostCr(PlayerData p) {
            float wage = p.priceCr > 0f ? p.priceCr / System.Math.Max(1, p.contractYearsLeft) : GameConfig.BasePriceForScout(p.scout);
            return wage * 0.8f;
        }
        public static bool CanRenew(string teamId, PlayerData p) {
            return p.team == teamId && SquadManager.PurseOk(teamId, RenewalCostCr(p));
        }
        public static void Renew(string teamId, PlayerData p) {
            float cost = RenewalCostCr(p);
            SquadManager.Charge(teamId, cost);
            p.contractYearsLeft = System.Math.Max(p.contractYearsLeft, 1) + 1;
            EventBus.RaiseToast("Contract", p.name + " renewed for " + Cr(cost));
        }
        public static void EndOfSeasonRoll(GameDatabase db) {
            foreach (var p in db.players) {
                if (!string.IsNullOrEmpty(p.team)) {
                    p.contractYearsLeft--;
                    if (p.contractYearsLeft <= 0) { p.team = ""; p.priceCr = 0f; }
                }
            }
            db.SyncRosters();
        }
        public static string Cr(float cr) { return "₹" + cr.ToString("0.##") + " Cr"; }
    }
}
