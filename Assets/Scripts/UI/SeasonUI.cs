using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// Season hub: fixtures + play/sim, points table, leaderboards, league history, playoffs.
    public class SeasonUI : MonoBehaviour {
        private Canvas _canvas;
        private string _tab = "fix";

        private void Start() {
            var gm = GameManager.I;
            if (gm.Season == null) { GameManager.GoScene("MainMenu"); return; }
            var tab = gm.PendingSeasonScreenTab; gm.PendingSeasonScreenTab = "";
            if (!string.IsNullOrEmpty(tab)) _tab = tab;
            Build();
        }
        private void Build() {
            if (_canvas != null) Destroy(_canvas.gameObject);
            _canvas = UIFactory.RootCanvas("SeasonCanvas");
            var bg = UIFactory.PanelBox(_canvas.transform, "bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.09f));
            var title = UIFactory.Label(bg, "title", Localizer.I.T("season") + " " + GameManager.I.Season.year, 44, TextAnchor.MiddleLeft, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0.02f, 0.9f), new Vector2(0.5f, 0.99f), new Vector2(16, 0), Vector2.zero);
            // tabs
            string[] tabs = { "fix", "table", "leaders", "history" };
            string[] tabNames = { Localizer.I.T("fixtures"), Localizer.I.T("points_table"), Localizer.I.T("stats_leaderboard"), Localizer.I.T("history") };
            for (int i = 0; i < tabs.Length; i++) {
                int ti = i;
                UIFactory.TextButton(bg, "tab" + i, tabNames[i] + (_tab == tabs[i] ? " ✓" : ""),
                    new Vector2(0.3f + i * 0.175f, 0.9f), new Vector2(0.3f + i * 0.175f + 0.17f, 0.985f), Vector2.zero, Vector2.zero,
                    () => { _tab = tabs[ti]; Build(); }, _tab == tabs[i] ? UIFactory.Accent : UIFactory.PanelLight, 22);
            }
            var body = UIFactory.PanelBox(bg, "body", new Vector2(0.02f, 0.12f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.15f));
            RectTransform content;
            UIFactory.ScrollList(body, "list", Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8), out content);
            float y = 0f;
            switch (_tab) {
                case "table": y = BuildTable(content); break;
                case "leaders": y = BuildLeaders(content); break;
                case "history": y = BuildHistory(content); break;
                default: y = BuildFixtures(content); break;
            }
            content.sizeDelta = new Vector2(0, y);
            // bottom actions
            var next = GameManager.I.Season.CurrentFixture;
            bool leagueDone = SeasonEngine.LeagueDone(GameManager.I.Season);
            if (next != null) {
                bool userIn = next.home == GameManager.I.UserTeamId || next.away == GameManager.I.UserTeamId;
                UIFactory.TextButton(bg, "play",
                    (next.playoff ? next.playoffRound + ": " : "") + Short(next.home) + " " + Localizer.I.T("vs") + " " + Short(next.away) + "  —  " + (userIn ? Localizer.I.T("start_match") : Localizer.I.T("sim")),
                    new Vector2(0.02f, 0.02f), new Vector2(0.4f, 0.1f), Vector2.zero, Vector2.zero,
                    () => OnPlayNext(next), UIFactory.Accent, 24);
                UIFactory.TextButton(bg, "simwk", Localizer.I.T("sim_week"), new Vector2(0.41f, 0.02f), new Vector2(0.62f, 0.1f), Vector2.zero, Vector2.zero,
                    OnSimWeek, UIFactory.PanelLight, 24);
            }
            if (leagueDone && !GameManager.I.Season.playoffsDone) {
                UIFactory.TextButton(bg, "po", Localizer.I.T("playoffs") + " — " + Localizer.I.T("start_match"), new Vector2(0.63f, 0.02f), new Vector2(0.86f, 0.1f), Vector2.zero, Vector2.zero,
                    () => { SeasonEngine.BeginPlayoffsIfReady(GameManager.I.Season, GameDatabase.I); GameManager.I.SeasonScene("fix"); }, UIFactory.Accent, 24);
            }
            if (GameManager.I.Season.championDecided) {
                var champ = UIFactory.Label(bg, "champ", Localizer.I.T("champion") + ": " + NameOf(GameManager.I.Season.championTeam) + "!  🏆", 34, TextAnchor.MiddleCenter, Color.yellow);
                UIFactory.Place(champ, new Vector2(0.02f, 0.11f), new Vector2(0.98f, 0.2f), Vector2.zero, Vector2.zero);
                UIFactory.TextButton(bg, "ns", Localizer.I.T("next_season"), new Vector2(0.87f, 0.02f), new Vector2(0.98f, 0.1f), Vector2.zero, Vector2.zero,
                    () => { SeasonEngine.StartNewSeason(GameManager.I); GameManager.GoScene("Auction"); }, UIFactory.Accent, 24);
            }
            UIFactory.TextButton(bg, "back", Localizer.I.T("back"), new Vector2(0.02f, 0.9f), new Vector2(0.12f, 0.985f), Vector2.zero, Vector2.zero,
                () => GameManager.GoScene("MainMenu"), UIFactory.PanelLight, 26);
            UIFactory.TextButton(bg, "hq", Localizer.I.T("team_hq"), new Vector2(0.13f, 0.9f), new Vector2(0.24f, 0.985f), Vector2.zero, Vector2.zero,
                () => GameManager.I.ManageScene(), UIFactory.PanelLight, 26);
            UIFactory.TextButton(bg, "sav", Localizer.I.T("save"), new Vector2(0.87f, 0.9f), new Vector2(0.98f, 0.985f), Vector2.zero, Vector2.zero,
                () => { GameManager.I.AutoSave(); SaveSystem.Save(1, new SaveData { userTeamId = GameManager.I.UserTeamId, season = GameManager.I.Season }); }, UIFactory.PanelLight, 26);
        }

        private float BuildFixtures(RectTransform content) {
            var season = GameManager.I.Season;
            float y = 0f; int shown = 0;
            for (int i = season.nextMatchIndex; i < season.fixtures.Count && shown < 30; i++) {
                var f = season.fixtures[i];
                if (f.result != null) continue;
                bool userIn = f.home == GameManager.I.UserTeamId || f.away == GameManager.I.UserTeamId;
                var row = UIFactory.PanelBox(content, "f" + i, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 44), new Vector2(0, -y), userIn ? new Color(1f, 0.45f, 0.08f, 0.15f) : new Color(1, 1, 1, 0.04f));
                var lbl = UIFactory.Label(row, "l", "MD " + f.round + (f.playoff ? "  " + f.playoffRound : "") + "   " + Short(f.home) + " " + Localizer.I.T("vs") + " " + Short(f.away) + "   @ " + f.venue, 26);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0));
                y += 46f; shown++;
            }
            return y + 20f;
        }
        private float BuildTable(RectTransform content) {
            var season = GameManager.I.Season;
            var st = season.Standings();
            float y = 0f;
            var head = UIFactory.PanelBox(content, "h", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 36), new Vector2(0, -y), new Color(1, 1, 1, 0.08f));
            var hl = UIFactory.Label(head, "l", "#  Team                          P   W   L  NR  Pts    NRR", 24, TextAnchor.MiddleLeft, UIFactory.Dim);
            UIFactory.Place(hl, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0));
            y += 40f;
            int rank = 1;
            foreach (var id in st) {
                var r = season.Row(id);
                var team = GameDatabase.I.Team(id);
                var row = UIFactory.PanelBox(content, "r" + id, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 36), new Vector2(0, -y),
                    rank <= 4 ? new Color(0.2f, 0.9f, 0.4f, 0.08f) : new Color(1, 1, 1, 0.04f));
                var lbl = UIFactory.Label(row, "l", string.Format("{0,2}  {1,-28} {2,3} {3,3} {4,3} {5,3} {6,4}  {7,7}", rank, team != null ? team.name : id, r.played, r.won, r.lost, r.nr, r.points, r.Nrr.ToString("+0.000;-0.000")), 24);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0));
                y += 38f; rank++;
            }
            return y + 20f;
        }
        private float BuildLeaders(RectTransform content) {
            var season = GameManager.I.Season;
            float y = 0f;
            var runs = new System.Collections.Generic.List<PlayerSeasonLine>(season.playerStats);
            runs.Sort((a, b) => b.runs.CompareTo(a.runs));
            var wkts = new System.Collections.Generic.List<PlayerSeasonLine>(season.playerStats);
            wkts.Sort((a, b) => b.wickets.CompareTo(a.wickets));
            var h1 = UIFactory.Label(content, "oc", Localizer.I.T("orange_cap") + " — " + season.year, 32, TextAnchor.MiddleLeft, UIFactory.Accent);
            UIFactory.Place(h1, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 34));
            y += 40f;
            for (int i = 0; i < System.Math.Min(10, runs.Count); i++) {
                var l = runs[i];
                var row = UIFactory.PanelBox(content, "o" + i, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 34), new Vector2(0, -y), new Color(1, 1, 1, 0.04f));
                var lbl = UIFactory.Label(row, "l", (i + 1) + ".  " + NameOf(l.playerId) + " — " + l.runs + " " + Localizer.I.T("runs") + " (SR " + l.BatSR.ToString("0") + ")", 24);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0));
                y += 36f;
            }
            var h2 = UIFactory.Label(content, "pc", Localizer.I.T("purple_cap") + " — " + season.year, 32, TextAnchor.MiddleLeft, UIFactory.Accent);
            UIFactory.Place(h2, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 34));
            y += 40f;
            for (int i = 0; i < System.Math.Min(10, wkts.Count); i++) {
                var l = wkts[i];
                var row = UIFactory.PanelBox(content, "p" + i, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 34), new Vector2(0, -y), new Color(1, 1, 1, 0.04f));
                var lbl = UIFactory.Label(row, "l", (i + 1) + ".  " + NameOf(l.playerId) + " — " + l.wickets + " " + Localizer.I.T("wickets") + " (econ " + l.BowlEcon.ToString("0.00") + ")", 24);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0));
                y += 36f;
            }
            return y + 20f;
        }
        private float BuildHistory(RectTransform content) {
            var ta = Resources.Load<TextAsset>("ECricket/history_2026");
            float y = 0f;
            if (ta == null) return y;
            var obj = MiniJson.ParseObject(ta.text);
            if (obj == null) return y;
            string champion = MiniJson.AsString(GetPath(obj, "champion"));
            var line = UIFactory.Label(content, "c", "IPL 2026 — " + Localizer.I.T("champion") + ": " + NameOf(champion), 34, TextAnchor.MiddleLeft, Color.yellow);
            UIFactory.Place(line, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 36));
            y += 40f;
            var final = GetPath(obj, "final");
            if (final is System.Collections.Generic.Dictionary<string, object>) {
                var fd = final as System.Collections.Generic.Dictionary<string, object>;
                string res = MiniJson.AsString(GetPath(fd, "result"));
                string venue = MiniJson.AsString(GetPath(fd, "venue"));
                var l2 = UIFactory.Label(content, "f2", Localizer.I.T("final") + ": " + res + "  @ " + venue, 26);
                UIFactory.Place(l2, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 30));
                y += 34f;
            }
            string orange = MiniJson.AsString(GetPath(GetPath(obj, "orangeCap"), "player"));
            string orangeV = MiniJson.AsString(GetPath(GetPath(obj, "orangeCap"), "value"));
            string purple = MiniJson.AsString(GetPath(GetPath(obj, "purpleCap"), "player"));
            string purpleV = MiniJson.AsString(GetPath(GetPath(obj, "purpleCap"), "value"));
            var l3 = UIFactory.Label(content, "aw", Localizer.I.T("orange_cap") + ": " + NameOfPlayerName(orange) + " (" + orangeV + ")   ·   " + Localizer.I.T("purple_cap") + ": " + NameOfPlayerName(purple) + " (" + purpleV + ")", 26);
            UIFactory.Place(l3, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 30));
            y += 40f;
            var pts = MiniJson.AsList(GetPath(obj, "pointsTable"));
            if (pts != null) {
                foreach (var rowObj in pts) {
                    var rd = rowObj as System.Collections.Generic.Dictionary<string, object>;
                    if (rd == null) continue;
                    string tm = MiniJson.AsString(GetPath(rd, "team"));
                    object m, w, l, nr, p;
                    rd.TryGetValue("m", out m); rd.TryGetValue("w", out w); rd.TryGetValue("l", out l); rd.TryGetValue("nr", out nr); rd.TryGetValue("pts", out p);
                    string nrr = MiniJson.AsString(GetPath(rd, "nrr"));
                    var row = UIFactory.PanelBox(content, "hp" + tm, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 32), new Vector2(0, -y), new Color(1, 1, 1, 0.04f));
                    var lbl = UIFactory.Label(row, "l", Short(tm) + "   M" + MiniJson.AsFloat(m) + "  W" + MiniJson.AsFloat(w) + "  L" + MiniJson.AsFloat(l) + "  NR" + MiniJson.AsFloat(nr) + "  Pts " + MiniJson.AsFloat(p) + "  " + nrr, 24);
                    UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0));
                    y += 34f;
                }
            }
            var note = MiniJson.AsString(GetPath(obj, "notes"));
            if (note != null) {
                var l4 = UIFactory.Label(content, "nt", note, 20, TextAnchor.UpperLeft, UIFactory.Dim);
                UIFactory.Place(l4, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 40));
                y += 44f;
            }
            return y + 20f;
        }

        private static object GetPath(System.Collections.Generic.Dictionary<string, object> d, string key) {
            object v; return d != null && d.TryGetValue(key, out v) ? v : null;
        }
        private static object GetPath(object o, string key) {
            var d = o as System.Collections.Generic.Dictionary<string, object>;
            object v; return d != null && d.TryGetValue(key, out v) ? v : null;
        }
        private string NameOf(string id) { var p = GameDatabase.I.Player(id); if (p != null) return p.name; var t = GameDatabase.I.Team(id); return t != null ? t.name : id; }
        private string NameOfPlayerName(string name) { return name ?? "—"; }
        private string Short(string id) { var t = GameDatabase.I.Team(id); return t != null ? t.shortName : id; }

        private void OnPlayNext(Fixture f) {
            var cfg = MatchSetup.FromFixture(f, GameDatabase.I);
            GameManager.I.PendingMatch = cfg;
            GameManager.I.PendingPlayoffFinal = f.playoff && f.playoffRound == "F";
            GameManager.GoScene("Match");
        }
        private void OnSimWeek() {
            var season = GameManager.I.Season;
            var f = season.CurrentFixture;
            if (f == null) return;
            if (!f.playoff && (f.home == GameManager.I.UserTeamId || f.away == GameManager.I.UserTeamId)) {
                // sim user's fixture too
                var cfg = MatchSetup.FromFixture(f, GameDatabase.I);
                var rng = new Rng(f.matchNo * 13 + season.year);
                cfg.battingFirst = rng.Chance(0.5f) ? f.home : f.away;
                f.result = MatchSim.Simulate(cfg, f.matchNo * 7919 + season.year);
                season.ApplyResult(f.result, f);
                FormFitnessSystem.UpdateAfterMatch(f.home, cfg.homeXI, null);
                FormFitnessSystem.UpdateAfterMatch(f.away, cfg.awayXI, null);
                season.nextMatchIndex++;
                SeasonEngine.SimRound(season, GameDatabase.I, "__none__");
            } else if (f.playoff) {
                var cfg = MatchSetup.FromFixture(f, GameDatabase.I);
                var rng = new Rng(f.matchNo * 23 + season.year);
                cfg.battingFirst = rng.Chance(0.5f) ? f.home : f.away;
                f.result = MatchSim.Simulate(cfg, f.matchNo * 104729 + season.year);
                var next = season.AfterPlayoffResult(f.result, GameDatabase.I);
                season.nextMatchIndex = next != null ? System.Array.IndexOf(new System.Collections.Generic.List<Fixture>(season.fixtures).ToArray(), next) : season.nextMatchIndex;
                // find index safely
                for (int i = 0; i < season.fixtures.Count; i++) if (season.fixtures[i] == next) { season.nextMatchIndex = i; break; }
            } else {
                SeasonEngine.SimRound(season, GameDatabase.I, "__none__");
                season.nextMatchIndex++;
            }
            GameManager.I.AutoSave();
            Build();
        }
    }
}
