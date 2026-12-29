using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ECricket.Presentation;

namespace ECricket {
    /// Team HQ: Squad | Playing XI | Trade Market tabs with full management actions.
    public class ManageUI : MonoBehaviour {
        private Canvas _canvas;
        private string _tab = "squad";
        private List<string> _xiPick = new List<string>();
        private List<string> _impactPick = new List<string>();
        private PlayerData _tradeTarget;

        private void Start() {
            var gm = GameManager.I;
            if (gm.Season == null) { GameManager.GoScene("MainMenu"); return; }
            _xiPick = XIManager.GetOrAutoPick(gm.UserTeamId);
            _impactPick = XIManager.GetImpact(gm.UserTeamId);
            Build();
        }
        private void Build() {
            if (_canvas != null) Destroy(_canvas.gameObject);
            _canvas = UIFactory.RootCanvas("ManageCanvas");
            var bg = UIFactory.Panel(_canvas.transform, "bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.09f));
            var team = GameDatabase.I.Team(GameManager.I.UserTeamId);
            var title = UIFactory.Label(bg, "title", team.name + " — " + Localizer.I.T("team_hq") + "   " + Localizer.I.T("purse") + ": " + ContractManager.Cr(team.purseCr), 36, TextAnchor.MiddleLeft, PlayerAvatar.Hex(team.color));
            UIFactory.Place(title, new Vector2(0.02f, 0.9f), new Vector2(0.6f, 0.99f), new Vector2(16, 0), Vector2.zero);
            string[] tabs = { "squad", "xi", "trade" };
            string[] names = { Localizer.I.T("squad"), Localizer.I.T("playing_xi"), Localizer.I.T("trade") };
            for (int i = 0; i < tabs.Length; i++) {
                int ti = i;
                UIFactory.TextButton(bg, "tab" + i, names[i] + (_tab == tabs[i] ? " ✓" : ""),
                    new Vector2(0.35f + i * 0.2f, 0.9f), new Vector2(0.35f + i * 0.2f + 0.19f, 0.985f), Vector2.zero, Vector2.zero,
                    () => { _tab = tabs[ti]; Build(); }, _tab == tabs[i] ? UIFactory.Accent : UIFactory.PanelLight, 24);
            }
            var body = UIFactory.Panel(bg, "body", new Vector2(0.02f, 0.1f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.15f));
            RectTransform content;
            UIFactory.ScrollList(body, "list", Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8), out content);
            float y = 0f;
            switch (_tab) {
                case "xi": y = BuildXI(content); break;
                case "trade": y = BuildTrade(content); break;
                default: y = BuildSquad(content); break;
            }
            content.sizeDelta = new Vector2(0, y);
            UIFactory.TextButton(bg, "back", Localizer.I.T("back"), new Vector2(0.02f, 0.9f), new Vector2(0.12f, 0.985f), Vector2.zero, Vector2.zero,
                () => GameManager.GoScene("MainMenu"), UIFactory.PanelLight, 26);
        }

        private float BuildSquad(RectTransform content) {
            var db = GameDatabase.I;
            var team = db.Team(GameManager.I.UserTeamId);
            var roster = db.AllPlayersOf(GameManager.I.UserTeamId);
            roster.Sort((a, b) => b.scout.CompareTo(a.scout) != 0 ? b.scout.CompareTo(a.scout) : b.BatRating.CompareTo(a.BatRating));
            float y = 0f;
            var err = SquadManager.ValidateSquad(team.id);
            if (err != null) {
                var warn = UIFactory.Label(content, "warn", err, 26, TextAnchor.MiddleLeft, Color.yellow);
                UIFactory.Place(warn, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 34));
                y += 38f;
            }
            foreach (var p in roster) {
                var pid = p.id;
                var row = UIFactory.Panel(content, "p" + pid, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 42), new Vector2(0, -y), new Color(1, 1, 1, 0.04f));
                var info = UIFactory.Label(row, "l",
                    p.name + "  ·  " + p.roleStr + (p.keeper ? "/WK" : "") + "  ·  " + p.country + (p.overseas ? " ★" : "") +
                    "  ·  " + p.StatsLine + "   F" + p.form.ToString("0") + "/Fi" + p.fitness.ToString("0") + (p.injuredForMatches > 0 ? "  [INJ]" : ""), 22);
                UIFactory.Place(info, new Vector2(0.005f, 0), new Vector2(0.59f, 1), new Vector2(8, 0), Vector2.zero);
                UIFactory.TextButton(row, "card", Localizer.I.T("player_card"), new Vector2(0.60f, 0.12f), new Vector2(0.71f, 0.88f), Vector2.zero, Vector2.zero,
                    () => PlayerCardUI.Show(p, null), UIFactory.PanelLight, 20);
                UIFactory.TextButton(row, "ret", (team.retainedIds.Contains(pid) ? "★ " : "") + Localizer.I.T("retained"), new Vector2(0.72f, 0.12f), new Vector2(0.82f, 0.88f), Vector2.zero, Vector2.zero,
                    () => {
                        string err3;
                        if (!team.retainedIds.Contains(pid)) {
                            if (SquadManager.CanRetain(team.id, pid, out err3)) SquadManager.SetRetained(team.id, pid, true);
                            else EventBus.RaiseToast("Retention", err3);
                        } else SquadManager.SetRetained(team.id, pid, false);
                        Build();
                    }, team.retainedIds.Contains(pid) ? UIFactory.Accent : UIFactory.PanelLight, 18);
                UIFactory.TextButton(row, "rel", Localizer.I.T("release"), new Vector2(0.83f, 0.12f), new Vector2(0.93f, 0.88f), Vector2.zero, Vector2.zero,
                    () => {
                        string err2;
                        if (SquadManager.CanRelease(team.id, pid, out err2)) {
                            SquadManager.Release(pid);
                            EventBus.RaiseToast("Squad", p.name + " released.");
                        } else EventBus.RaiseToast("Squad", err2);
                        Build();
                    }, UIFactory.PanelLight, 20);
                y += 46f;
            }
            return y + 16f;
        }

        private float BuildXI(RectTransform content) {
            var db = GameDatabase.I;
            var team = db.Team(GameManager.I.UserTeamId);
            float y = 0f;
            var err = XIManager.Validate(_xiPick, _impactPick);
            var status = UIFactory.Label(content, "st", err == null ? "XI valid (" + _xiPick.Count + ", " + team.OverseasCount(db, _xiPick) + " overseas)" : err, 26, TextAnchor.MiddleLeft, err == null ? Color.green : Color.yellow);
            UIFactory.Place(status, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 32));
            y += 36f;
            // XI list
            for (int i = 0; i < _xiPick.Count; i++) {
                var p = db.Player(_xiPick[i]);
                if (p == null) continue;
                var pid = p.id;
                var row = UIFactory.Panel(content, "xi" + i, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 38), new Vector2(0, -y), new Color(1, 1, 1, 0.05f));
                var lbl = UIFactory.Label(row, "l", (i + 1) + ". " + p.name + (p.overseas ? " ★" : "") + "  ·  " + p.roleStr, 22);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-150, 0));
                UIFactory.TextButton(row, "rm", "—", new Vector2(0.92f, 0.12f), new Vector2(0.99f, 0.88f), Vector2.zero, Vector2.zero,
                    () => { _xiPick.Remove(pid); Build(); }, UIFactory.PanelLight, 24);
                y += 40f;
            }
            // bench to add
            var bench = db.AllPlayersOf(GameManager.I.UserTeamId);
            bench.RemoveAll(pl => _xiPick.Contains(pl.id));
            var bhead = UIFactory.Label(content, "bh", Localizer.I.T("squad") + " — tap to add to XI", 24, TextAnchor.MiddleLeft, UIFactory.Dim);
            UIFactory.Place(bhead, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 30));
            y += 34f;
            foreach (var p in bench) {
                var pid = p.id;
                var row = UIFactory.Panel(content, "b" + pid, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 36), new Vector2(0, -y), new Color(1, 1, 1, 0.03f));
                var lbl = UIFactory.Label(row, "l", p.name + (p.overseas ? " ★" : "") + "  ·  " + p.roleStr + "  ·  Bat " + p.BatRating.ToString("0") + " / Bowl " + p.BowlRating.ToString("0") + (p.injuredForMatches > 0 ? "  [INJ]" : ""), 22);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-150, 0));
                UIFactory.TextButton(row, "add", "+", new Vector2(0.92f, 0.12f), new Vector2(0.99f, 0.88f), Vector2.zero, Vector2.zero,
                    () => { if (_xiPick.Count < 11) { _xiPick.Add(pid); Build(); } }, UIFactory.Accent, 24);
                y += 38f;
            }
            // impact + captain buttons
            UIFactory.TextButton(content, "auto", Localizer.I.T("auto_pick"), new Vector2(0.02f, 1), new Vector2(0.25f, 1), new Vector2(0, -y - 50), new Vector2(0, -y - 6),
                () => { _xiPick = XIManager.AutoPick(GameManager.I.UserTeamId); _impactPick = XIManager.AutoImpact(GameManager.I.UserTeamId, _xiPick); Build(); }, UIFactory.Accent, 24);
            UIFactory.TextButton(content, "lock", Localizer.I.T("lock_xi"), new Vector2(0.27f, 1), new Vector2(0.5f, 1), new Vector2(0, -y - 50), new Vector2(0, -y - 6),
                () => {
                    string e = XIManager.Validate(_xiPick, _impactPick);
                    if (e == null) { XIManager.SetXI(GameManager.I.UserTeamId, _xiPick); XIManager.SetImpact(GameManager.I.UserTeamId, _impactPick); EventBus.RaiseToast("XI", "Playing XI locked."); }
                    else EventBus.RaiseToast("XI", e);
                }, UIFactory.PanelLight, 24);
            UIFactory.TextButton(content, "capt", Localizer.I.T("captain") + ": " + (XIManager.Captain(GameManager.I.UserTeamId) != null ? XIManager.Captain(GameManager.I.UserTeamId).name : "—"),
                new Vector2(0.52f, 1), new Vector2(0.77f, 1), new Vector2(0, -y - 50), new Vector2(0, -y - 6),
                () => { if (_xiPick.Count > 0) { var t = db.Team(GameManager.I.UserTeamId); t.captainId = _xiPick[0]; Build(); } }, UIFactory.PanelLight, 22);
            UIFactory.TextButton(content, "vc", Localizer.I.T("vice_captain") + ": " + (XIManager.ViceCaptain(GameManager.I.UserTeamId) != null ? XIManager.ViceCaptain(GameManager.I.UserTeamId).name : "—"),
                new Vector2(0.79f, 1), new Vector2(0.99f, 1), new Vector2(0, -y - 50), new Vector2(0, -y - 6),
                () => { if (_xiPick.Count > 1) { var t = db.Team(GameManager.I.UserTeamId); t.viceCaptainId = _xiPick[1]; Build(); } }, UIFactory.PanelLight, 22);
            y += 60f;
            var ihead = UIFactory.Label(content, "ih", Localizer.I.T("impact_player") + " (bench): " + string.Join(", ", _impactPick.ToArray()), 24, TextAnchor.MiddleLeft, UIFactory.Accent);
            UIFactory.Place(ihead, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 30));
            y += 34f;
            return y + 16f;
        }

        private float BuildTrade(RectTransform content) {
            var db = GameDatabase.I;
            var myTeam = db.Team(GameManager.I.UserTeamId);
            float y = 0f;
            if (!TransferManager.WindowOpen(GameManager.I.Season.nextMatchIndex)) {
                var w = UIFactory.Label(content, "w", "Trade window closed (league phase only).", 26, TextAnchor.MiddleLeft, Color.yellow);
                UIFactory.Place(w, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 32));
                y += 36f;
            }
            var th = UIFactory.Label(content, "th", Localizer.I.T("trade_market") + " — pick a player from another franchise:", 26, TextAnchor.MiddleLeft, UIFactory.Accent);
            UIFactory.Place(th, new Vector2(0, 1), Vector2.one, new Vector2(12, -y), new Vector2(0, -y - 30));
            y += 34f;
            foreach (var tid in db.TeamIds) {
                if (tid == myTeam.id) continue;
                var t = db.Team(tid);
                var row = UIFactory.Panel(content, "t" + tid, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 40), new Vector2(0, -y), new Color(1, 1, 1, 0.04f));
                var lbl = UIFactory.Label(row, "l", t.name + " (" + db.AllPlayersOf(tid).Count + " players)", 24);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-160, 0));
                var tid2 = tid;
                UIFactory.TextButton(row, "open", "→", new Vector2(0.93f, 0.12f), new Vector2(0.99f, 0.88f), Vector2.zero, Vector2.zero,
                    () => ShowTeamTradePanel(tid2), UIFactory.PanelLight, 26);
                y += 44f;
            }
            return y + 16f;
        }

        private void ShowTeamTradePanel(string otherTeamId) {
            var db = GameDatabase.I;
            var canvas = UIFactory.RootCanvas("TradePanel");
            var panel = UIFactory.Panel(canvas.transform, "p", new Vector2(0.1f, 0.08f), new Vector2(0.9f, 0.94f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var team = db.Team(otherTeamId);
            var title = UIFactory.Label(panel, "t", Localizer.I.T("trade") + ": " + team.name, 34, TextAnchor.MiddleLeft, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.93f), Vector2.one, new Vector2(12, 0), Vector2.zero);
            RectTransform content;
            UIFactory.ScrollList(panel, "list", new Vector2(0, 0.55f), new Vector2(1, 0.9f), new Vector2(8, 8), new Vector2(-8, -8), out content);
            float y = 0f;
            foreach (var p in db.AllPlayersOf(otherTeamId)) {
                var pid = p.id;
                var row = UIFactory.Panel(content, "p" + pid, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 38), new Vector2(0, -y), new Color(1, 1, 1, 0.04f));
                var lbl = UIFactory.Label(row, "l", p.name + "  ·  " + p.roleStr + "  ·  value ~" + ContractManager.Cr(TransferManager.MarketValueCr(p)), 22);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-160, 0));
                UIFactory.TextButton(row, "sel", Localizer.I.T("propose"), new Vector2(0.93f, 0.12f), new Vector2(0.99f, 0.88f), Vector2.zero, Vector2.zero,
                    () => { Destroy(canvas.gameObject); ProposeTrade(p); }, UIFactory.Accent, 20);
                y += 40f;
            }
            content.sizeDelta = new Vector2(0, y);
            UIFactory.TextButton(panel, "x", "X", new Vector2(0.94f, 0.93f), new Vector2(0.99f, 0.99f), Vector2.zero, Vector2.zero,
                () => Destroy(canvas.gameObject), UIFactory.PanelLight, 26);
        }
        private void ProposeTrade(PlayerData target) {
            var db = GameDatabase.I;
            var myRoster = db.AllPlayersOf(GameManager.I.UserTeamId);
            myRoster.Sort((a, b) => (TransferManager.MarketValueCr(b)).CompareTo(TransferManager.MarketValueCr(a)));
            // offer best 1-2 players of similar total value
            var offer = new List<PlayerData>();
            float want = TransferManager.MarketValueCr(target);
            float got = 0f;
            foreach (var p in myRoster) {
                if (got >= want * 1.05f) break;
                if (p.scout >= 5 && offer.Count > 0) break;
                offer.Add(p); got += TransferManager.MarketValueCr(p);
            }
            string verdict = TransferManager.EvaluateAIResponse(target, offer, target.team, 0f);
            if (verdict == "ACCEPT") {
                string err = TransferManager.ExecuteTrade(target, offer, GameManager.I.UserTeamId, 0f, 0f);
                EventBus.RaiseToast("Trade", err ?? (target.name + " traded in for " + string.Join(", ", offer.ConvertAll(x => x.name).ToArray())));
            } else {
                EventBus.RaiseToast("Trade", db.Team(target.team).shortName + " rejected the offer for " + target.name + ".");
            }
            Build();
        }
    }
}
