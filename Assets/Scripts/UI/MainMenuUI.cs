using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// Premium main menu: live 3D stadium backdrop, cinematic camera, animated logo,
    /// and a professional sports-game button column. Preserves the proven career flows
    /// (New/Continue/Auction/Season/HQ/Settings) and adds Quick Match, Statistics, Save & Load.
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
            bool perf = SettingsManager.I != null && SettingsManager.I.Data.performanceMode;
            try { MenuScene3D.Build(transform, perf); }
            catch (Exception e) { Debug.LogWarning("[Boot] menu 3D backdrop failed: " + e.Message); }

            _canvas = UIFactory.RootCanvas("MainMenuCanvas");

            // ---- left column: dark glass panel so buttons stay readable over the stadium
            var col = UIFactory.PanelBox(_canvas.transform, "col", new Vector2(0.015f, 0.06f), new Vector2(0.315f, 0.975f), Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.04f, 0.09f, 0.82f));
            var colEdge = UIFactory.PanelBox(col.transform, "edge", new Vector2(0.985f, 0), Vector2.one, Vector2.zero, new Vector2(4, 0), UIFactory.Accent);

            // ---- logo block
            var logo = UIFactory.Label(col.transform, "logo", "ECRICKET", 64, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(logo, new Vector2(0.05f, 0.845f), new Vector2(0.95f, 0.945f), Vector2.zero, Vector2.zero);
            var logo2 = UIFactory.Label(col.transform, "logo2", "MANAGER™", 46, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(logo2, new Vector2(0.05f, 0.775f), new Vector2(0.95f, 0.85f), Vector2.zero, Vector2.zero);
            var bar = UIFactory.PanelBox(col.transform, "bar", new Vector2(0.12f, 0.762f), new Vector2(0.88f, 0.771f), Vector2.zero, Vector2.zero, UIFactory.Accent);
            var sub = UIFactory.Label(col.transform, "sub", "IPL EDITION · SEASON 2026 · v" + GameConfig.Version, 22, TextAnchor.MiddleCenter, UIFactory.Dim);
            UIFactory.Place(sub, new Vector2(0.05f, 0.715f), new Vector2(0.95f, 0.762f), Vector2.zero, Vector2.zero);

            // ---- career status
            var userT = GameManager.I.Season != null ? GameDatabase.I.Team(GameManager.I.UserTeamId) : null;
            _status = UIFactory.Label(col.transform, "status",
                userT != null ? ("MANAGING  " + userT.name.ToUpper() + "  ·  " + GameManager.I.Season.year) : "NO CAREER LOADED", 22, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(_status, new Vector2(0.05f, 0.655f), new Vector2(0.95f, 0.712f), Vector2.zero, Vector2.zero);
            var statusBar = UIFactory.PanelBox(col.transform, "sbar", new Vector2(0.05f, 0.652f), new Vector2(0.95f, 0.6555f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.25f));

            // ---- menu buttons (10, professional order)
            float top = 0.635f, row = 0.0635f, gap = 0.006f;
            float y = top;
            bool hasSave = SaveSystem.Exists(0) || SaveSystem.Exists(1);
            y = MenuButton("new", "GO", "Start Career", y, row, gap, true);
            if (hasSave) y = MenuButton("cont", "»", "Continue  ·  " + SaveSystem.SlotInfo(SaveSystem.Exists(0) ? 0 : 1), y, row, gap, false);
            y = MenuButton("auction", "CR", "IPL Auction", y, row, gap, false);
            y = MenuButton("quick", "VS", "Quick Match", y, row, gap, false);
            y = MenuButton("hq", "TM", "Team Management", y, row, gap, false);
            y = MenuButton("season", "S", "Tournament", y, row, gap, false);
            y = MenuButton("stats", "ST", "Statistics", y, row, gap, false);
            y = MenuButton("settings", "SE", "Settings", y, row, gap, false);
            y = MenuButton("saveload", "SL", "Save & Load", y, row, gap, false);
            y = MenuButton("quit", "X", "Exit", y, row, gap, false);

            // ---- footer: version + hint
            var foot = UIFactory.Label(col.transform, "foot", "Android · Unity 6 · URP", 18, TextAnchor.MiddleCenter, UIFactory.Dim);
            UIFactory.Place(foot, new Vector2(0.05f, 0.012f), new Vector2(0.95f, 0.05f), Vector2.zero, Vector2.zero);

            // ---- right side broadcast badge (over the stadium, top-right)
            var badge = UIFactory.PanelBox(_canvas.transform, "badge", new Vector2(0.78f, 0.925f), new Vector2(0.985f, 0.982f), Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.04f, 0.09f, 0.7f));
            var badgeT = UIFactory.Label(badge.transform, "t", "LIVE  ·  M. CHINNASWAMY STADIUM", 20, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(badgeT, Vector2.zero, Vector2.one, new Vector2(6, 0), new Vector2(-6, 0));

            StartCoroutine(FadeIn(col));
        }

        /// Buttons slide up + panel fades in — smooth premium feel.
        private IEnumerator FadeIn(RectTransform col) {
            var group = col.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            float t = 0f;
            while (t < 0.55f) {
                t += Time.deltaTime;
                group.alpha = Mathf.Clamp01(t / 0.55f);
                yield return null;
            }
            group.alpha = 1f;
        }

        /// One styled menu row: accent icon chip + label. Returns the y of the next row.
        private float MenuButton(string id, string icon, string label, float top, float row, float gap, bool primary) {
            float bottom = top - row;
            var btn = UIFactory.TextButton(_canvas.transform, id, label,
                new Vector2(0.035f, bottom + gap), new Vector2(0.30f, top), Vector2.zero, Vector2.zero,
                () => OnMenu(id),
                primary ? new Color(0.95f, 0.42f, 0.10f, 0.94f) : new Color(0.10f, 0.13f, 0.20f, 0.92f), 27);
            // icon chip (child of the button — raycast off so the button still gets clicks)
            var chip = UIFactory.PanelBox(btn.transform, "chip", new Vector2(0.02f, 0.14f), new Vector2(0.115f, 0.86f), Vector2.zero, Vector2.zero,
                primary ? new Color(1f, 1f, 1f, 0.28f) : UIFactory.Accent);
            var ic = UIFactory.Label(chip.transform, "ic", icon, 22, TextAnchor.MiddleCenter, Color.white);
            var irt = ic.rectTransform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
            ic.raycastTarget = false;
            // shift label right so it clears the chip
            var lt = btn.GetComponentInChildren<Text>();
            if (lt != null) {
                lt.alignment = TextAnchor.MiddleLeft;
                var lrt = lt.rectTransform;
                lrt.anchorMin = new Vector2(0.14f, 0); lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(6, 4); lrt.offsetMax = new Vector2(-8, -4);
                lt.raycastTarget = false;
                if (primary) lt.color = Color.white;
            }
            return bottom - gap;
        }

        private void OnMenu(string id) {
            switch (id) {
                case "cont": {
                    int slot = SaveSystem.Exists(0) ? 0 : 1;
                    var d = SaveSystem.Load(slot);
                    if (d != null) GameManager.I.ContinueCareer(d);
                    break;
                }
                case "new": ShowTeamSelect(false); break;
                case "quick": ShowTeamSelect(true); break;
                case "season": GameManager.I.SeasonScene(""); break;
                case "hq": GameManager.I.ManageScene(); break;
                case "auction": GameManager.GoScene("Auction"); break;
                case "stats": StatsUI.Show(); break;
                case "saveload": SaveLoadUI.Show(); break;
                case "settings": SettingsUI.Show(); break;
                case "quit": Application.Quit(); break;
            }
        }

        private bool _quickMode;
        private void ShowTeamSelect(bool quick) {
            _quickMode = quick;
            var canvas = UIFactory.RootCanvas("TeamSelect");
            var shade = UIFactory.PanelBox(canvas.transform, "shade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.05f, 0.72f));
            var panel = UIFactory.PanelBox(canvas.transform, "p", new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.94f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var title = UIFactory.Label(panel, "t", quick ? "QUICK MATCH — PICK YOUR TEAM" : "START CAREER — PICK YOUR FRANCHISE", 34, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.9f), Vector2.one, Vector2.zero, Vector2.zero);
            var hint = UIFactory.Label(panel, "h", quick ? "You will play a live 3D match against a random rival" : "Bid at the auction, manage the squad, win the IPL", 22, TextAnchor.MiddleCenter, UIFactory.Dim);
            UIFactory.Place(hint, new Vector2(0, 0.845f), Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform content;
            UIFactory.ScrollList(panel, "teams", new Vector2(0, 0), new Vector2(1, 0.82f), new Vector2(8, 8), new Vector2(-8, -8), out content);
            float y = 0f;
            var teams = GameDatabase.I.teams;
            int perRow = 2;
            float rowH = 64f;
            for (int i = 0; i < teams.Count; i++) {
                var t = teams[i];
                var tid = t.id;
                int colX = i % perRow;
                var row = UIFactory.TextButton(content, tid, "",
                    new Vector2(colX * 0.5f, 1), new Vector2((colX + 1) * 0.5f - 0.01f, 1),
                    new Vector2(0, -y - rowH), new Vector2(colX == 0 ? 4 : 2, -y), () => PickTeam(tid),
                    new Color(0.10f, 0.13f, 0.20f, 0.96f), 28);
                // colour chip
                var chip = UIFactory.PanelBox(row.transform, "chip", new Vector2(0.02f, 0.16f), new Vector2(0.105f, 0.84f), Vector2.zero, Vector2.zero, PlayerAvatar.Hex(t.color));
                var ct = UIFactory.Label(chip.transform, "ct", t.shortName, 20, TextAnchor.MiddleCenter, Color.white);
                var crt = ct.rectTransform;
                crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
                ct.raycastTarget = false;
                var nm = UIFactory.Label(row.transform, "nm", t.name, 26, TextAnchor.MiddleLeft, Color.white);
                var nrt = nm.rectTransform;
                nrt.anchorMin = new Vector2(0.13f, 0.42f); nrt.anchorMax = Vector2.one; nrt.offsetMin = new Vector2(4, 0); nrt.offsetMax = new Vector2(-6, 0);
                nm.raycastTarget = false;
                var city = UIFactory.Label(row.transform, "cy", t.city + "  ·  " + t.venue, 18, TextAnchor.MiddleLeft, UIFactory.Dim);
                var cyrt = city.rectTransform;
                cyrt.anchorMin = new Vector2(0.13f, 0); cyrt.anchorMax = new Vector2(1, 0.42f); cyrt.offsetMin = new Vector2(4, 0); cyrt.offsetMax = new Vector2(-6, 0);
                city.raycastTarget = false;
                if (i % perRow == perRow - 1) y += rowH + 4f;
            }
            if (teams.Count % perRow != 0) y += rowH + 4f;
            content.sizeDelta = new Vector2(0, y);
            UIFactory.TextButton(panel, "back", Localizer.I.T("back"), new Vector2(0.9f, 0.925f), new Vector2(0.99f, 0.985f), Vector2.zero, Vector2.zero,
                () => Destroy(canvas.gameObject), UIFactory.PanelLight, 24);
        }

        private void PickTeam(string tid) {
            if (_quickMode) StartQuickMatch(tid);
            else { GameManager.I.NewCareer(tid); }
        }

        /// Quick Match: user XI vs a random rival, straight into the live 3D match.
        private void StartQuickMatch(string tid) {
            var db = GameDatabase.I;
            GameManager.I.UserTeamId = tid;
            string opp = tid;
            int guard = 0;
            while ((opp == tid || opp == null) && guard++ < 40) {
                var t = db.Team(db.TeamIds[UnityEngine.Random.Range(0, db.TeamIds.Count)]);
                if (t != null && t.id != tid) opp = t.id;
            }
            var home = db.Team(tid);
            var away = db.Team(opp);
            var f = new Fixture { home = tid, away = opp, venue = home != null && !string.IsNullOrEmpty(home.venue) ? home.venue : (away != null ? away.venue : "M. Chinnaswamy Stadium"), playoff = false };
            var cfg = MatchSetup.FromFixture(f, db);
            GameManager.I.PendingMatch = cfg;
            GameManager.I.PendingPlayoffFinal = false;
            GameManager.GoScene("Match");
        }
    }
}
