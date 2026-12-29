using UnityEngine;
using UnityEngine.UI;
using ECricket.Presentation;

namespace ECricket {
    /// In-match HUD: IPL-style score bug, ball-by-ball ticker, mode switch, scorecard popup.
    public class MatchHUD : MonoBehaviour {
        private Canvas _canvas;
        private Text _scoreBug, _target, _ticker, _batters, _bowler;
        private MatchEngine _eng;
        private System.Action<bool> _onSwitchBat;
        private System.Action<bool> _onSwitchBowl;
        public bool UserBatsManually = true;
        public bool UserBowlsManually = true;

        public static MatchHUD Show(MatchEngine eng, System.Action<bool> onSwitchBat, System.Action<bool> onSwitchBowl) {
            var go = new GameObject("MatchHUD");
            var hud = go.AddComponent<MatchHUD>();
            hud.Build(eng, onSwitchBat, onSwitchBowl);
            return hud;
        }
        private void Build(MatchEngine eng, System.Action<bool> osb, System.Action<bool> osbw) {
            _eng = eng; _onSwitchBat = osb; _onSwitchBowl = osbw;
            _canvas = UIFactory.RootCanvas("MatchHUDCanvas");
            var top = UIFactory.Panel(_canvas.transform, "bug", new Vector2(0.2f, 0.88f), new Vector2(0.8f, 0.985f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            _scoreBug = UIFactory.Label(top, "score", "", 34, TextAnchor.MiddleLeft, Color.white);
            UIFactory.Place(_scoreBug, new Vector2(0.01f, 0), new Vector2(0.35f, 1), new Vector2(10, 0), Vector2.zero);
            _batters = UIFactory.Label(top, "batters", "", 22, TextAnchor.MiddleLeft);
            UIFactory.Place(_batters, new Vector2(0.36f, 0), new Vector2(0.62f, 1), new Vector2(6, 0), Vector2.zero);
            _bowler = UIFactory.Label(top, "bowler", "", 22, TextAnchor.MiddleLeft);
            UIFactory.Place(_bowler, new Vector2(0.62f, 0), new Vector2(0.86f, 1), new Vector2(6, 0), Vector2.zero);
            _target = UIFactory.Label(top, "tgt", "", 24, TextAnchor.MiddleRight, UIFactory.Accent);
            UIFactory.Place(_target, new Vector2(0.86f, 0), new Vector2(0.99f, 1), new Vector2(0, 0), new Vector2(-8, 0));

            var tickerPanel = UIFactory.Panel(_canvas.transform, "ticker", new Vector2(0.2f, 0.815f), new Vector2(0.8f, 0.875f), Vector2.zero, Vector2.zero, UIFactory.PanelLight);
            _ticker = UIFactory.Label(tickerPanel, "t", "", 24, TextAnchor.MiddleCenter);
            UIFactory.Place(_ticker, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));

            // bottom control bar
            var bar = UIFactory.Panel(_canvas.transform, "ctrl", new Vector2(0.2f, 0.005f), new Vector2(0.8f, 0.08f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.35f));
            UIFactory.TextButton(bar, "modeBat", "", new Vector2(0.01f, 0.15f), new Vector2(0.24f, 0.85f), Vector2.zero, Vector2.zero,
                () => { UserBatsManually = !UserBatsManually; if (_onSwitchBat != null) _onSwitchBat(UserBatsManually); RefreshModeLabels(); }, UIFactory.PanelLight, 24);
            UIFactory.TextButton(bar, "modeBowl", "", new Vector2(0.25f, 0.15f), new Vector2(0.48f, 0.85f), Vector2.zero, Vector2.zero,
                () => { UserBowlsManually = !UserBowlsManually; if (_onSwitchBowl != null) _onSwitchBowl(UserBowlsManually); RefreshModeLabels(); }, UIFactory.PanelLight, 24);
            UIFactory.TextButton(bar, "card", Localizer.I.T("scorecard"), new Vector2(0.49f, 0.15f), new Vector2(0.68f, 0.85f), Vector2.zero, Vector2.zero,
                ShowScorecard, UIFactory.PanelLight, 24);
            UIFactory.TextButton(bar, "cam", Localizer.I.T("camera"), new Vector2(0.69f, 0.15f), new Vector2(0.84f, 0.85f), Vector2.zero, Vector2.zero,
                () => { var cd = Camera.main != null ? Camera.main.GetComponent<CameraDirector>() : null; if (cd != null) cd.SetBoundaryCam(); }, UIFactory.PanelLight, 24);
            UIFactory.TextButton(bar, "quit", Localizer.I.T("quit_match"), new Vector2(0.85f, 0.15f), new Vector2(0.99f, 0.85f), Vector2.zero, Vector2.zero,
                () => { GameManager.I.AutoSave(); GameManager.I.GoScene("Season"); }, UIFactory.PanelLight, 24);
            RefreshModeLabels();
        }
        private void RefreshModeLabels() {
            var b = _canvas.transform.Find("ctrl/modeBat")?.GetComponentInChildren<Text>();
            if (b != null) b.text = Localizer.I.T("bat") + ": " + (UserBatsManually ? Localizer.I.T("manual") : Localizer.I.T("ai_mode"));
            var bw = _canvas.transform.Find("ctrl/modeBowl")?.GetComponentInChildren<Text>();
            if (bw != null) bw.text = Localizer.I.T("bowl") + ": " + (UserBowlsManually ? Localizer.I.T("manual") : Localizer.I.T("ai_mode"));
        }
        public void PushTicker(string line) { if (_ticker != null) _ticker.text = line; }
        public void Refresh() {
            if (_eng == null || _scoreBug == null) return;
            var inn = _eng.Inn;
            var db = GameDatabase.I;
            string batShort = db.Team(inn.battingTeam) != null ? db.Team(inn.battingTeam).shortName : inn.battingTeam;
            _scoreBug.text = batShort + "  " + inn.ScoreLine;
            int runs; inn.batterRuns.TryGetValue(inn.strikerId, out runs);
            int balls; inn.batterBalls.TryGetValue(inn.strikerId, out balls);
            int runs2; inn.batterRuns.TryGetValue(inn.nonStrikerId, out runs2);
            int balls2; inn.batterBalls.TryGetValue(inn.nonStrikerId, out balls2);
            var s1 = db.Player(inn.strikerId); var s2 = db.Player(inn.nonStrikerId);
            _batters.text = (s1 != null ? s1.name : "?") + " " + runs + "(" + balls + ")  *  |  " + (s2 != null ? s2.name : "?") + " " + runs2 + "(" + balls2 + ")";
            var bw = db.Player(inn.currentBowlerId);
            int bwBalls; inn.bowlerBalls.TryGetValue(inn.currentBowlerId, out bwBalls);
            int bwRuns; inn.bowlerRuns.TryGetValue(inn.currentBowlerId, out bwRuns);
            int bwW; inn.bowlerWkts.TryGetValue(inn.currentBowlerId, out bwW);
            _bowler.text = (bw != null ? bw.name : "?") + "  " + bwW + "/" + bwRuns + " (" + (bwBalls / 6) + "." + (bwBalls % 6) + ")";
            _target.text = inn.index == 1
                ? Localizer.I.T("innings1")
                : Localizer.I.T("target") + " " + inn.target + " · " + Localizer.I.T("need") + " " + inn.RunsNeeded + " (" + Mathf.CeilToInt(inn.RequiredRR) + ")";
        }
        private void ShowScorecard() {
            var popup = UIFactory.Panel(_canvas.transform, "card", new Vector2(0.18f, 0.1f), new Vector2(0.82f, 0.78f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var close = UIFactory.TextButton(popup, "x", "X", new Vector2(0.93f, 0.9f), new Vector2(0.99f, 0.99f), Vector2.zero, Vector2.zero, () => { Destroy(popup.gameObject); }, UIFactory.Accent, 24);
            RectTransform content;
            UIFactory.ScrollList(popup, "list", new Vector2(0, 0), Vector2.one, new Vector2(10, 10), new Vector2(-10, -50), out content);
            var inn = _eng.Inn;
            float y = 0f;
            foreach (var kv in inn.batterRuns) {
                var p = GameDatabase.I.Player(kv.Key);
                int balls; inn.batterBalls.TryGetValue(kv.Key, out balls);
                bool outFlag; inn.batterOut.TryGetValue(kv.Key, out outFlag);
                var row = UIFactory.Panel(content, "b" + kv.Key, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 34), new Vector2(0, -y), new Color(1, 1, 1, 0.05f));
                var lbl = UIFactory.Label(row, "l", (p != null ? p.name : kv.Key) + "  " + kv.Value + " (" + balls + ")" + (outFlag ? "  out" : "  not out"), 24);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
                y += 36f;
            }
            y += 12f;
            foreach (var kv in inn.bowlerWkts) {
                var p = GameDatabase.I.Player(kv.Key);
                int balls; inn.bowlerBalls.TryGetValue(kv.Key, out balls);
                int runs; inn.bowlerRuns.TryGetValue(kv.Key, out runs);
                var row = UIFactory.Panel(content, "w" + kv.Key, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 34), new Vector2(0, -y), new Color(1, 1, 1, 0.05f));
                var lbl = UIFactory.Label(row, "l", (p != null ? p.name : kv.Key) + "  " + kv.Value + "/" + runs + " (" + (balls / 6) + "." + (balls % 6) + " ov)", 24, TextAnchor.MiddleLeft, UIFactory.Dim);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
                y += 36f;
            }
            content.sizeDelta = new Vector2(0, y);
        }
    }
}
