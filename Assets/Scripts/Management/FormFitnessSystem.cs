using System.Collections.Generic;

namespace ECricket {
    /// Per-match form/fitness updates, injuries and workload management.
    public static class FormFitnessSystem {
        public static void UpdateAfterMatch(string teamId, List<string> playedXI, Dictionary<string, BallEvent> contributions) {
            var db = GameDatabase.I;
            foreach (var p in db.AllPlayersOf(teamId)) {
                bool played = playedXI != null && playedXI.Contains(p.id);
                if (played) {
                    // form drifts with performance expectation (engine feeds season lines separately)
                    p.form = Clamp(p.form + UnityEngine.Random.Range(-6f, 10f), 15f, 99f);
                    float load = p.Bowl != BowlType.None ? UnityEngine.Random.Range(6f, 14f) : UnityEngine.Random.Range(2f, 6f);
                    p.fitness = Clamp(p.fitness - load + (p.age < 26 ? 3f : 0f), 20f, 100f);
                    // injury risk
                    if (p.fitness < 40f && UnityEngine.Random.value < 0.18f) {
                        p.injuredForMatches = UnityEngine.Random.Range(1, 4);
                        EventBus.RaiseToast("Injury", p.name + " is injured for " + p.injuredForMatches + " match(es).");
                    }
                    p.morale = Clamp(p.morale + UnityEngine.Random.Range(-4f, 6f), 20f, 100f);
                } else {
                    p.fitness = Clamp(p.fitness + UnityEngine.Random.Range(4f, 9f), 20f, 100f);
                    p.form = Clamp(p.form - UnityEngine.Random.Range(0f, 3f), 15f, 99f);
                }
                if (p.injuredForMatches > 0) p.injuredForMatches--;
            }
        }
        public static void ResetForNewSeason(GameDatabase db) {
            foreach (var p in db.players) {
                p.form = UnityEngine.Random.Range(60f, 85f);
                p.fitness = UnityEngine.Random.Range(75f, 95f);
                p.morale = UnityEngine.Random.Range(55f, 85f);
                p.injuredForMatches = 0;
                p.seasonRuns = p.seasonWickets = p.seasonInnings = p.seasonNotOuts = p.seasonBallsBowled = p.seasonRunsConceded = p.seasonOuts = 0;
            }
        }
        private static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
    }
}
