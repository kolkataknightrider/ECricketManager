using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// TV-broadcast match HUD: compact score bug (top-left) with team chip, score/overs,
    /// CRR/RRR, both batters, bowler figures, situation line; ticker + centered control bar.
    /// Field stays clean — nothing floats over the middle.
    public class MatchHUD : MonoBehaviour {
        private Canvas _canvas;
        private Image _chipBat, _chipBowl;
        private Text _bug, _rate, _batters, _bowler, _target, _ticker, _teams;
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

            // ---- score bug (top-left cluster)
            var bug = UIFactory.PanelBox(_canvas.transform, "bug", new Vector2(0.008f, 0.84f), new Vector2(0.40f, 0.99f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.09f, 0.88f));
            var bugEdge = UIFactory.PanelBox(bug.transform, "edge", new Vector2(0, 0), new Vector2(0.006f, 1), Vector2.zero, Vector2.zero, UIFactory.Accent);
            // batting team chip + short name + score
            _chipBat = Chip(bug.transform, "chipBat", new Vector2(0.012f, 0.72f), new Vector2(0.052f, 0.97f));
            _teams = UIFactory.Label(bug.transform, "teams", "", 26, TextAnchor.MiddleLeft, Color.white);
            UIFactory.Place(_teams, new Vector2(0.06f, 0.72f), new Vector2(0.42f, 0.97f), new Vector2(6, 0), Vector2.zero);
            _bug = UIFactory.Label(bug.transform, "score", "", 40, TextAnchor.MiddleLeft, Color.white);
            UIFactory.Place(_bug, new Vector2(0.43f, 0.70f), new Vector2(0.80f, 0.99f), new Vector2(6, 0), Vector2.zero);
            _rate = UIFactory.Label(bug.transform, "rate", "", 22, TextAnchor.MiddleRight, UIFactory.Accent);
            UIFactory.Place(_rate, new Vector2(0.80f, 0.72f), new Vector2(0.99f, 0.99f), new Vector2(0, 0), new Vector2(-8, 0));
            // batters
            var battersBar = UIFactory.PanelBox(bug.transform, "batbar", new Vector2(0, 0.38f), new Vector2(1, 0.68f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.06f));
            _batters = UIFactory.Label(battersBar.transform, "b", "", 24, TextAnchor.MiddleLeft);
            UIFactory.Place(_batters, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-8, 0));
            // bowler
            var bowlBar = UIFactory.PanelBox(bug.transform, "bowlbar", new Vector2(0, 0.04f), new Vector2(1, 0.36f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.25f));
            _bowler = UIFactory.Label(bowlBar.transform, "bw", "", 22, TextAnchor.MiddleLeft, UIFactory.Dim);
            UIFactory.Place(_bowler, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-8, 0));

            // ---- situation / target (top-right)
            var tgt = UIFactory.PanelBox(_canvas.transform, "tgt", new Vector2(0.635f, 0.90f), new Vector2(0.992f, 0.99f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.09f, 0.88f));
            var tgtEdge = UIFactory.PanelBox(tgt.transform, "edge", new Vector2(0, 0), new Vector2(0.008f, 1), Vector2.zero, Vector2.zero, UIFactory.Accent);
            _target = UIFactory.Label(tgt.transform, "t", "", 26, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(_target, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));

            // ---- ball-by-ball ticker
            var tickerPanel = UIFactory.PanelBox(_canvas.transform, "ticker", new Vector2(0.008f, 0.775f), new Vector2(0.40f, 0.835f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.09f, 0.72f));
            _ticker = UIFactory.Label(tickerPanel, "t", "", 22, TextAnchor.MiddleCenter);
            UIFactory.Place(_ticker, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));

            // ---- centered bottom control bar
            var bar = UIFactory.PanelBox(_canvas.transform, "ctrl", new Vector2(0.235f, 0.008f), new Vector2(0.765f, 0.085f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.45f));
            UIFactory.TextButton(bar, "modeBat", "", new Vector2(0.01f, 0.15f), new Vector2(0.24f, 0.85f), Vector2.zero, Vector2.zero,
                () => { UserBatsManually = !UserBatsManually; if (_onSwitchBat != null) _onSwitchBat(UserBatsManually); RefreshModeLabels(); }, UIFactory.PanelLight, 24);
            UIFactory.TextButton(bar, "modeBowl", "", new Vector2(0.25f, 0.15f), new Vector2(0.48f, 0.85f), Vector2.zero, Vector2.zero,
                () => { UserBowlsManually = !UserBowlsManually; if (_onSwitchBowl != null) _onSwitchBowl(UserBowlsManually); RefreshModeLabels(); }, UIFactory.PanelLight, 24);
            UIFactory.TextButton(bar, "card", Localizer.I.T("scorecard"), new Vector2(0.49f, 0.15f), new Vector2(0.68f, 0.85f), Vector2.zero, Vector2.zero,
                ShowScorecard, UIFactory.PanelLight, 24);
            UIFactory.TextButton(bar, "cam", Localizer.I.T("camera"), new Vector2(0.69f, 0.15f), new Vector2(0.84f, 0.85f), Vector2.zero, Vector2.zero,
                () => { var cd = Camera.main != null ? Camera.main.GetComponent<CameraDirector>() : null; if (cd != null) cd.SetBoundaryCam(); }, UIFactory.PanelLight, 24);
            UIFactory.TextButton(bar, "quit", Localizer.I.T("quit_match"), new Vector2(0.85f, 0.15f), new Vector2(0.99f, 0.85f), Vector2.zero, Vector2.zero,
                () => { GameManager.I.AutoSave(); GameManager.GoScene("Season"); }, UIFactory.PanelLight, 24);
            RefreshModeLabels();
            Refresh();
        }
        private static Image Chip(Transform parent, string name, Vector2 aMin, Vector2 aMax) {
            var rt = UIFactory.PanelBox(parent, name, aMin, aMax, Vector2.zero, Vector2.zero, Color.white);
            return rt.GetComponent<Image>();
        }
        private void RefreshModeLabels() {
            var b = _canvas.transform.Find("ctrl/modeBat")?.GetComponentInChildren<Text>();
            if (b != null) b.text = Localizer.I.T("bat") + ": " + (UserBatsManually ? Localizer.I.T("manual") : Localizer.I.T("ai_mode"));
            var bw = _canvas.transform.Find("ctrl/modeBowl")?.GetComponentInChildren<Text>();
            if (bw != null) bw.text = Localizer.I.T("bowl") + ": " + (UserBowlsManually ? Localizer.I.T("manual") : Localizer.I.T("ai_mode"));
        }
        public void PushTicker(string line) { if (_ticker != null) _ticker.text = line; }
        public void Refresh() {
            if (_eng == null || _bug == null) return;
            var inn = _eng.Inn;
            var db = GameDatabase.I;
            var batTeam = db.Team(inn.battingTeam);
            string batShort = batTeam != null ? batTeam.shortName : inn.battingTeam;
            string bowlShort = inn.bowlingTeam != null && db.Team(inn.bowlingTeam) != null ? db.Team(inn.bowlingTeam).shortName : inn.bowlingTeam;
            if (_chipBat != null && batTeam != null) _chipBat.color = PlayerAvatar.Hex(batTeam.color);
            if (_teams != null) _teams.text = batShort + " v " + (bowlShort ?? "");
            _bug.text = inn.ScoreLine;
            string rate = "CRR " + inn.CurrentRR.ToString("0.0");
            if (inn.index == 2 && inn.target > 0) rate += "  ·  RRR " + inn.RequiredRR.ToString("0.0");
            _rate.text = rate;

            int runs; inn.batterRuns.TryGetValue(inn.strikerId, out runs);
            int balls; inn.batterBalls.TryGetValue(inn.strikerId, out balls);
            int runs2; inn.batterRuns.TryGetValue(inn.nonStrikerId, out runs2);
            int balls2; inn.batterBalls.TryGetValue(inn.nonStrikerId, out balls2);
            var s1 = db.Player(inn.strikerId); var s2 = db.Player(inn.nonStrikerId);
            _batters.text = (s1 != null ? s1.name : "?") + "  " + runs + " (" + balls + ") *      " + (s2 != null ? s2.name : "?") + "  " + runs2 + " (" + balls2 + ")";

            var bw = db.Player(inn.currentBowlerId);
            int bwBalls; inn.bowlerBalls.TryGetValue(inn.currentBowlerId, out bwBalls);
            int bwRuns; inn.bowlerRuns.TryGetValue(inn.currentBowlerId, out bwRuns);
            int bwW; inn.bowlerWkts.TryGetValue(inn.currentBowlerId, out bwW);
            _bowler.text = Localizer.I.T("bowling") + "  " + (bw != null ? bw.name : "?") + "   " + bwW + "-" + bwRuns + "  (" + (bwBalls / 6) + "." + (bwBalls % 6) + " ov)";

            if (inn.index == 1) {
                _target.text = Localizer.I.T("innings1");
            } else {
                _target.text = Localizer.I.T("target") + " " + inn.target + "  ·  " + Localizer.I.T("need") + " " + inn.RunsNeeded + " off " + Mathf.Max(0, GameConfig.OversPerInnings * 6 - inn.balls) + "  (" + Mathf.CeilToInt(inn.RequiredRR) + ")";
            }
        }
        private void ShowScorecard() {
            var popup = UIFactory.PanelBox(_canvas.transform, "card", new Vector2(0.22f, 0.12f), new Vector2(0.78f, 0.8f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var close = UIFactory.TextButton(popup, "x", "X", new Vector2(0.93f, 0.9f), new Vector2(0.99f, 0.99f), Vector2.zero, Vector2.zero, () => { Destroy(popup.gameObject); }, UIFactory.Accent, 24);
            var head = UIFactory.Label(popup, "h", Localizer.I.T("scorecard"), 32, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(head, new Vector2(0, 0.9f), Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform content;
            UIFactory.ScrollList(popup, "list", new Vector2(0, 0), new Vector2(1, 0.88f), new Vector2(10, 10), new Vector2(-10, -50), out content);
            var inn = _eng.Inn;
            float y = 0f;
            foreach (var kv in inn.batterRuns) {
                var p = GameDatabase.I.Player(kv.Key);
                int balls; inn.batterBalls.TryGetValue(kv.Key, out balls);
                bool outFlag; inn.batterOut.TryGetValue(kv.Key, out outFlag);
                var row = UIFactory.PanelBox(content, "b" + kv.Key, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 34), new Vector2(0, -y), new Color(1, 1, 1, 0.05f));
                var lbl = UIFactory.Label(row, "l", (p != null ? p.name : kv.Key) + "  " + kv.Value + " (" + balls + ")" + (outFlag ? "  out" : "  not out"), 24);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
                y += 36f;
            }
            y += 12f;
            foreach (var kv in inn.bowlerWkts) {
                var p = GameDatabase.I.Player(kv.Key);
                int balls; inn.bowlerBalls.TryGetValue(kv.Key, out balls);
                int runs; inn.bowlerRuns.TryGetValue(kv.Key, out runs);
                var row = UIFactory.PanelBox(content, "w" + kv.Key, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 34), new Vector2(0, -y), new Color(1, 1, 1, 0.05f));
                var lbl = UIFactory.Label(row, "l", (p != null ? p.name : kv.Key) + "  " + kv.Value + "/" + runs + " (" + (balls / 6) + "." + (balls % 6) + " ov)", 24, TextAnchor.MiddleLeft, UIFactory.Dim);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
                y += 36f;
            }
            content.sizeDelta = new Vector2(0, y);
        }
    }
}
