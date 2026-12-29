using System;
using System.Collections.Generic;

namespace ECricket {
    /// Franchise: static identity + mutable game state (purse, roster, contracts).
    [Serializable]
    public class TeamData {
        public string id, name, shortName, city, venue, captainId, viceCaptainId;
        public string color, color2;
        public float purseCr = GameConfig.DefaultPurseCrore;
        public List<string> roster = new List<string>();
        public List<string> retainedIds = new List<string>();
        public int titlesWon;

        public bool IsUserTeam { get { return GameManager.I != null && GameManager.I.UserTeamId == id; } }

        public int OverseasCount(GameDatabase db, List<string> list) {
            int n = 0;
            for (int i = 0; i < list.Count; i++) {
                var p = db.Player(list[i]); if (p != null && p.overseas) n++;
            }
            return n;
        }
    }
}
