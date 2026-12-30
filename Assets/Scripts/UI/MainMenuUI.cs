using System;
using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// Boot + main menu. Ensures managers exist, offers Continue / New Career / Settings.
    public class MainMenuUI : MonoBehaviour {
        private Canvas _canvas;
        private Text _status;

        private void Awake() {
            try { if (GameDatabase.I == null) GameDatabase.I = new GameDatabase(); GameDatabase.I.Load(); }
            catch (Exception e) { Debug.LogError("[Boot] GameDatabase load failed: " + e.Message); }
            try {
                if (SettingsManager.I == null) {
                    var go = new GameObject("Managers");
                    go.AddComponent<SettingsManager>();
                    go.AddComponent<AudioDirector>();
                }
            } catch (Exception e) { Debug.LogError("[Boot] Managers init failed: " + e.Message); }
            try { Localizer.I.Load(); }
            catch (Exception e) { Debug.LogError("[Boot] Localizer load failed: " + e.Message); }
            try {
                if (GameManager.I == null) { var g = new GameObject("GameManager"); g.AddComponent<GameManager>(); }
            } catch (Exception e) { Debug.LogError("[Boot] GameManager init failed: " + e.Message); }
        }
        private void Start() {
            try { Build(); }
            catch (Exception e) { Debug.LogError("[Boot] Menu build failed: " + e); }
            if (AutoDemo.ShouldStart()) {
                var runner = new GameObject("AutoDemoRunner");   // persistent — must survive scene changes
                DontDestroyOnLoad(runner);
                runner.AddComponent<AutoDemo>();
            }   // CI emulator playthrough
            // flows: auction-first (new season), playoff start, etc.
            var gm = GameManager.I;
            if (gm != null && gm.Season != null) {
                try { SeasonEngine.BeginPlayoffsIfReady(gm.Season, GameDatabase.I); }
                catch (Exception e) { Debug.LogError("[Boot] Playoffs init failed: " + e.Message); }
                if (gm.PendingAuctionFirst) {
                    gm.PendingAuctionFirst = false;
                    Debug.Log("[MainMenuUI] PendingAuctionFirst -> bouncing to Auction");
                    GameManager.GoScene("Auction");
                } else if (gm.PendingSeasonScreenTab != "") {
                    Debug.Log("[MainMenuUI] PendingSeasonScreenTab='" + gm.PendingSeasonScreenTab + "' -> jumping to Season");
                    GameManager.GoScene("Season");
                }
            }
        }
        private void Build() {
            _canvas = UIFactory.RootCanvas("MainMenuCanvas");
            var bg = UIFactory.PanelBox(_canvas.transform, "bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.09f));
            var title = UIFactory.Label(bg, "title", "ECRICKET MANAGER™", 92, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0.15f, 0.72f), new Vector2(0.85f, 0.9f), Vector2.zero, Vector2.zero);
            var sub = UIFactory.Label(bg, "sub", "IPL Edition · Season 2026 · " + GameConfig.Version, 30, TextAnchor.MiddleCenter, UIFactory.Dim);
            UIFactory.Place(sub, new Vector2(0.15f, 0.66f), new Vector2(0.85f, 0.74f), Vector2.zero, Vector2.zero);
            var userT = GameManager.I.Season != null ? GameDatabase.I.Team(GameManager.I.UserTeamId) : null;
            _status = UIFactory.Label(bg, "status",
                userT != null ? ("Managing: " + userT.name + " · Season " + GameManager.I.Season.year) : "No career loaded", 28, TextAnchor.MiddleCenter);
            UIFactory.Place(_status, new Vector2(0.15f, 0.58f), new Vector2(0.85f, 0.65f), Vector2.zero, Vector2.zero);
            float y = 0.46f;
            if (SaveSystem.Exists(0) || SaveSystem.Exists(1)) {
                MenuButton("cont", Localizer.I.T("continue_game") + "  ·  " + SaveSystem.SlotInfo(SaveSystem.Exists(0) ? 0 : 1), y); y -= 0.09f;
            }
            MenuButton("new", Localizer.I.T("new_career"), y); y -= 0.09f;
            if (GameManager.I.Season != null) {
                MenuButton("season", Localizer.I.T("season"), y); y -= 0.09f;
                MenuButton("hq", Localizer.I.T("team_hq"), y); y -= 0.09f;
                MenuButton("auction", Localizer.I.T("auction"), y); y -= 0.09f;
            }
            MenuButton("settings", Localizer.I.T("settings"), y); y -= 0.09f;
            MenuButton("quit", Localizer.I.T("quit"), y);
        }
        private void MenuButton(string id, string label, float anchorY) {
            UIFactory.TextButton(_canvas.transform, id, label, new Vector2(0.32f, anchorY), new Vector2(0.68f, anchorY + 0.08f), Vector2.zero, Vector2.zero,
                () => OnMenu(id), UIFactory.PanelLight, 34);
        }
        private void OnMenu(string id) {
            switch (id) {
                case "cont": {
                    int slot = SaveSystem.Exists(0) ? 0 : 1;
                    var d = SaveSystem.Load(slot);
                    if (d != null) GameManager.I.ContinueCareer(d);
                    break;
                }
                case "new": ShowTeamSelect(); break;
                case "season": GameManager.I.SeasonScene(""); break;
                case "hq": GameManager.I.ManageScene(); break;
                case "auction": GameManager.GoScene("Auction"); break;
                case "settings": SettingsUI.Show(); break;
                case "quit": Application.Quit(); break;
            }
        }
        private void ShowTeamSelect() {
            var canvas = UIFactory.RootCanvas("TeamSelect");
            var panel = UIFactory.PanelBox(canvas.transform, "p", new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var title = UIFactory.Label(panel, "t", Localizer.I.T("select_team") + " — " + Localizer.I.T("team_select_hint"), 36, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.92f), Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform content;
            UIFactory.ScrollList(panel, "teams", new Vector2(0, 0), new Vector2(1, 0.9f), new Vector2(8, 8), new Vector2(-8, -8), out content);
            float y = 0f;
            foreach (var t in GameDatabase.I.teams) {
                var tid = t.id;
                var row = UIFactory.TextButton(content, t.id, t.name + "  (" + t.city + ")",
                    new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 60), new Vector2(0, -y),
                    () => {
                        Destroy(canvas.gameObject);
                        GameManager.I.NewCareer(tid);
                    }, UIFactory.PanelLight, 30);
                var lbl = row.GetComponentInChildren<Text>();
                if (lbl != null) lbl.color = PlayerAvatar.Hex(t.color);
                y += 64f;
            }
            content.sizeDelta = new Vector2(0, y);
            UIFactory.TextButton(panel, "back", Localizer.I.T("back"), new Vector2(0.9f, 0.93f), new Vector2(0.99f, 0.99f), Vector2.zero, Vector2.zero,
                () => Destroy(canvas.gameObject), UIFactory.PanelLight, 24);
        }
    }
}
