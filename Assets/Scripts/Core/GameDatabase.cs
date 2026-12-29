using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    [Serializable] internal class PlayersFile { public DataMeta meta; public List<PlayerData> players; }
    [Serializable] internal class TeamsFile { public DataMeta meta; public List<TeamData> teams; }
    [Serializable] internal class DataMeta { public string statsAsOf, squadsAsOf, salaryCapNote, captainNote, note; }

    /// Loads all JSON data from Resources and indexes it. Singleton.
    public class GameDatabase {
        public static GameDatabase I;
        public List<PlayerData> players = new List<PlayerData>();
        public List<TeamData> teams = new List<TeamData>();
        public Dictionary<string, PlayerData> _playersById = new Dictionary<string, PlayerData>();
        public Dictionary<string, TeamData> _teamsById = new Dictionary<string, TeamData>();
        public List<string> TeamIds = new List<string>();

        public void Load() {
            if (players.Count > 0) return;
            var pf = JsonUtility.FromJson<PlayersFile>(LoadText("ECricket/players"));
            players = pf.players;
            var tf = JsonUtility.FromJson<TeamsFile>(LoadText("ECricket/teams"));
            teams = tf.teams;
            foreach (var p in players) { p.Parse(); _playersById[p.id] = p; }
            foreach (var t in teams) { _teamsById[t.id] = t; TeamIds.Add(t.id); }
            ShotLibrary.LoadFromResources();
            DeliveryLibrary.LoadFromResources();
            EventBus.RaiseDatabaseReady();
        }
        private static string LoadText(string path) {
            var ta = Resources.Load<TextAsset>(path);
            if (ta == null) throw new Exception("Missing data resource: " + path);
            return ta.text;
        }

        public PlayerData Player(string id) { return id != null && _playersById.ContainsKey(id) ? _playersById[id] : null; }
        public TeamData Team(string id) { return id != null && _teamsById.ContainsKey(id) ? _teamsById[id] : null; }
        public List<PlayerData> Roster(string teamId) {
            var list = new List<PlayerData>();
            var t = Team(teamId);
            if (t != null) foreach (var pid in t.roster) { var p = Player(pid); if (p != null) list.Add(p); }
            return list;
        }
        public List<PlayerData> AllPlayersOf(string teamId) {
            var list = new List<PlayerData>();
            foreach (var p in players) if (p.team == teamId) list.Add(p);
            return list;
        }
        public void SyncRosters() {
            foreach (var t in teams) { t.roster.Clear(); }
            foreach (var p in players) {
                if (!string.IsNullOrEmpty(p.team) && _teamsById.ContainsKey(p.team)) _teamsById[p.team].roster.Add(p.id);
            }
        }
    }
}
