using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ECricket {
    /// App-wide state: session, scene flow, current season, user franchise.
    public class GameManager : MonoBehaviour {
        public static GameManager I;
        public string UserTeamId = "RCB";
        public SeasonState Season;
        public bool PendingAuctionFirst = false;
        public string PendingSeasonScreenTab = "";
        public MatchConfig PendingMatch;          // set by SeasonUI before Match scene
        public bool PendingPlayoffFinal = false;  // trophy celebration flag

        private void Awake() {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
        }

        public static void GoScene(string name) { SceneManager.LoadScene(name); }

        public void NewCareer(string teamId) {
            UserTeamId = teamId;
            var db = GameDatabase.I;
            db.SyncRosters();
            Season = SeasonState.Create(db, teamId, 2026);
            PendingAuctionFirst = true;
            AutoSave();
            GoScene("Auction");
        }

        public void ContinueCareer(SaveData d) {
            UserTeamId = d.userTeamId;
            Season = d.season;
            GoScene("MainMenu");
        }

        public void AutoSave() {
            var data = BuildSaveData();
            if (data == null) return;
            SaveSystem.Save(0, data);
        }

        /// Current career as a save blob (null when no career is loaded).
        public SaveData BuildSaveData() {
            if (Season == null) return null;
            return new SaveData { userTeamId = UserTeamId, season = Season };
        }

        public void SeasonScene(string tab) { PendingSeasonScreenTab = tab; GoScene("Season"); }
        public void MatchScene() { GoScene("Match"); }
        public void ManageScene() { GoScene("Manage"); }

        public Fixture UserNextFixture() {
            if (Season == null) return null;
            for (int i = Season.nextMatchIndex; i < Season.fixtures.Count; i++) {
                var f = Season.fixtures[i];
                if (f.result == null && (f.home == UserTeamId || f.away == UserTeamId) && (!f.playoff || f.playoffRound != null)) return f;
            }
            return null;
        }
    }
}
