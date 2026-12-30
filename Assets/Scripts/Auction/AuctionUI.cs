using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// Auction scene controller: 3D room + live bidding UI. User bids for their franchise,
    /// AI teams bid through BiddingAI. Retention phase first, then the full lot loop.
    public class AuctionUI : MonoBehaviour {
        private AuctionRoom3D _room;
        private AuctionManager _auction;
        private Canvas _canvas;
        private Text _lotName, _basePrice, _currentBid, _leader, _purse, _feed, _statusLine;
        private RectTransform _feedContent;
        private Button _bidBtn;
        private bool _running;
        private float _stepDelay = 1.2f;
        private string _lastLotEvent;
        private PlayerAvatar _lotAvatar;
        private Text _profile;
        private Text[] _purseRows;

        private void Start() {
            var gm = GameManager.I;
            if (gm != null) { Debug.Log("[AuctionUI] Start (PendingAuctionFirst was " + gm.PendingAuctionFirst + ")"); gm.PendingAuctionFirst = false; }   // auction screen reached: menu must NOT bounce us back here on next visit
            if (GameDatabase.I == null) { GameDatabase.I = new GameDatabase(); GameDatabase.I.Load(); }
            if (GameDatabase.I.players.Count == 0) GameDatabase.I.Load();
            GameDatabase.I.SyncRosters();
            if (SettingsManager.I == null) { var go = new GameObject("Managers"); go.AddComponent<SettingsManager>(); go.AddComponent<AudioDirector>(); }
            if (GameManager.I == null) { var g = new GameObject("GameManager"); g.AddComponent<GameManager>(); }
            Localizer.I.Load();
            bool perf = SettingsManager.I.Data.performanceMode;
            _room = AuctionRoom3D.Build(transform, perf);
            float purse = SettingsManager.I.Data.auctionPurseCrore;
            _auction = new AuctionManager(purse);
            _auction.BuildLots();
            _auction.OnBid += HandleBid;
            _auction.OnSold += HandleSold;
            _auction.OnLotChanged += HandleLot;
            BuildUI();
            // Fresh career: real IPL 2026 squads are loaded, so the pool is empty.
            // Offer: continue with real squads, or run a full league auction (top-6 per team retained).
            if (_auction.State.lots.Count == 0) {
                StartCoroutine(EmptyPoolChoice());
            } else {
                StartCoroutine(RunAuction());
            }
        }
        private System.Collections.IEnumerator EmptyPoolChoice() {
            var panel = UIFactory.PanelBox(_canvas.transform, "choice", new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.75f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var t = UIFactory.Label(panel, "t", "Squads loaded with real IPL 2026 rosters.", 30, TextAnchor.MiddleCenter);
            UIFactory.Place(t, new Vector2(0, 0.75f), Vector2.one, Vector2.zero, Vector2.zero);
            var t2 = UIFactory.Label(panel, "t2", "Run a full league auction instead?\n(Every franchise keeps its top 6; the rest enter the pool)", 24, TextAnchor.MiddleCenter, UIFactory.Dim);
            UIFactory.Place(t2, new Vector2(0, 0.45f), new Vector2(1, 0.75f), Vector2.zero, Vector2.zero);
            bool done = false; bool runAuction = false;
            UIFactory.TextButton(panel, "keep", "CONTINUE WITH REAL SQUADS", new Vector2(0.06f, 0.18f), new Vector2(0.5f, 0.42f), Vector2.zero, Vector2.zero,
                () => { done = true; }, UIFactory.Accent, 24);
            UIFactory.TextButton(panel, "auction", "RUN FULL AUCTION", new Vector2(0.5f, 0.18f), new Vector2(0.94f, 0.42f), Vector2.zero, Vector2.zero,
                () => { runAuction = true; done = true; }, UIFactory.PanelLight, 24);
            yield return new WaitUntil(() => done);
            Destroy(panel.gameObject);
            if (runAuction) {
                ReleaseAllButTopSix();
                _auction.BuildLots();
                StartCoroutine(RunAuction());
            } else {
                _statusLine.text = "Season starting with real squads...";
                GameDatabase.I.SyncRosters();
                GameManager.I.AutoSave();
                yield return new WaitForSeconds(1.2f);
                GameManager.GoScene("Season");
            }
        }
        private void ReleaseAllButTopSix() {
            var db = GameDatabase.I;
            foreach (var tid in db.TeamIds) {
                var roster = db.AllPlayersOf(tid);
                roster.Sort((a, b) => b.scout.CompareTo(a.scout));
                for (int i = 6; i < roster.Count; i++) { roster[i].team = ""; roster[i].priceCr = 0f; roster[i].contractYearsLeft = 0; }
            }
            db.SyncRosters();
        }

        private void BuildUI() {
            _canvas = UIFactory.RootCanvas("AuctionCanvas");
            var panel = UIFactory.PanelBox(_canvas.transform, "p", new Vector2(0.02f, 0.1f), new Vector2(0.42f, 0.96f), Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.08f, 0.97f));
            var head = UIFactory.Label(panel, "h", Localizer.I.T("auction_house"), 34, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(head, new Vector2(0, 0.92f), Vector2.one, Vector2.zero, Vector2.zero);
            _lotName = UIFactory.Label(panel, "ln", "—", 36, TextAnchor.MiddleLeft);
            UIFactory.Place(_lotName, new Vector2(0.03f, 0.8f), new Vector2(0.7f, 0.9f), Vector2.zero, Vector2.zero);
            _basePrice = UIFactory.Label(panel, "bp", "", 24, TextAnchor.MiddleLeft, UIFactory.Dim);
            UIFactory.Place(_basePrice, new Vector2(0.03f, 0.74f), new Vector2(0.6f, 0.8f), Vector2.zero, Vector2.zero);
            _currentBid = UIFactory.Label(panel, "cb", "", 40, TextAnchor.MiddleLeft, Color.yellow);
            UIFactory.Place(_currentBid, new Vector2(0.03f, 0.62f), new Vector2(0.6f, 0.74f), Vector2.zero, Vector2.zero);
            _leader = UIFactory.Label(panel, "ld", "", 26, TextAnchor.MiddleLeft);
            UIFactory.Place(_leader, new Vector2(0.03f, 0.55f), new Vector2(0.9f, 0.62f), Vector2.zero, Vector2.zero);
            var team = GameDatabase.I.Team(GameManager.I.UserTeamId);
            _purse = UIFactory.Label(panel, "pu", Localizer.I.T("purse") + ": " + ContractManager.Cr(team != null ? team.purseCr : 0f), 28, TextAnchor.MiddleLeft, Color.green);
            UIFactory.Place(_purse, new Vector2(0.03f, 0.47f), new Vector2(0.6f, 0.55f), Vector2.zero, Vector2.zero);
            _profile = UIFactory.Label(panel, "pr", "", 21, TextAnchor.MiddleLeft, UIFactory.Dim);
            UIFactory.Place(_profile, new Vector2(0.03f, 0.345f), new Vector2(0.95f, 0.46f), Vector2.zero, Vector2.zero);
            BuildPurseTable();
            _statusLine = UIFactory.Label(panel, "st", "", 24, TextAnchor.MiddleLeft, UIFactory.Dim);
            UIFactory.Place(_statusLine, new Vector2(0.03f, 0.41f), new Vector2(0.95f, 0.47f), Vector2.zero, Vector2.zero);
            _bidBtn = UIFactory.TextButton(panel, "bid", Localizer.I.T("bid") + " (+)", new Vector2(0.03f, 0.22f), new Vector2(0.3f, 0.38f), Vector2.zero, Vector2.zero,
                OnUserBid, UIFactory.Accent, 30);
            UIFactory.TextButton(panel, "pass", Localizer.I.T("pass"), new Vector2(0.32f, 0.22f), new Vector2(0.55f, 0.38f), Vector2.zero, Vector2.zero,
                OnUserPass, UIFactory.PanelLight, 30);
            UIFactory.TextButton(panel, "exit", Localizer.I.T("back"), new Vector2(0.03f, 0.04f), new Vector2(0.2f, 0.16f), Vector2.zero, Vector2.zero,
                () => { _running = false; GameManager.GoScene("MainMenu"); }, UIFactory.PanelLight, 26);
            // bid feed
            RectTransform content;
            UIFactory.ScrollList(panel, "feed", new Vector2(0, 0), new Vector2(1, 0.2f), new Vector2(8, 6), new Vector2(-8, -6), out _feedContent);
        }

        private void OnUserBid() {
            if (_auction.Current == null || _auction.Current.status != "live") return;
            float next = _auction.Current.currentBidCr + GameConfig.BidIncrement(_auction.Current.currentBidCr);
            string err = _auction.UserBid(GameManager.I.UserTeamId, next);
            if (err != null) _statusLine.text = err;
            else {
                _room.Gavel(); _statusLine.text = "";
                if (_running == false) StartCoroutine(ResumeStepLoop());
            }
        }
        private void OnUserPass() {
            if (_auction.Current != null && _auction.Current.status == "live" && _auction.Current.highBidder != GameManager.I.UserTeamId) {
                StartCoroutine(FinishCurrentLot());
            }
        }

        private void HandleLot(AuctionLot lot, string ev) { _lastLotEvent = ev; }
        private void HandleBid(AuctionLot lot, string teamId, float bid) {
            var t = GameDatabase.I.Team(teamId);
            var p = GameDatabase.I.Player(lot.playerId);
            _lotName.text = p != null ? p.name : "?";
            _basePrice.text = Localizer.I.T("base_price") + ": " + ContractManager.Cr(lot.basePriceCr) + "  ·  " + (p != null ? p.country : "") + "  ·  " + (p != null ? p.roleStr : "");
            _currentBid.text = Localizer.I.T("current_bid") + ": " + ContractManager.Cr(lot.currentBidCr);
            var leader = GameDatabase.I.Team(lot.highBidder);
            _leader.text = Localizer.I.T("live_bid") + ": " + (leader != null ? leader.name : "—");
            if (_room != null) {
                _room.SetLotScreen(p != null ? p.name : "?", Localizer.I.T("current_bid") + ": " + ContractManager.Cr(lot.currentBidCr),
                    leader != null ? "HIGHEST BID  " + leader.shortName : "", null);
                _room.RaisePaddle(teamId);
            }
            ShowProfile(p);
            if (AudioDirector.I != null) AudioDirector.I.Gavel();
            _commentary.Speak("bidRaise", new Dictionary<string, string> { { "team", leader != null ? leader.shortName : teamId }, { "amount", ContractManager.Cr(bid) } });
            if (lot.currentBidCr >= _recordBid && lot.currentBidCr > 5f) {
                _commentary.Speak("recordBid", new Dictionary<string, string> { { "player", p != null ? p.name : "" }, { "amount", ContractManager.Cr(bid) } });
                _recordBid = lot.currentBidCr;
                if (_room != null) _room.SetStandings("RECORD  " + ContractManager.Cr(_recordBid));
            }
            RefreshFeed();
        }
        private float _recordBid = 0f;
        private CommentaryEngine _commentary = new CommentaryEngine();

        private void HandleSold(AuctionLot lot, string teamId, float price) {
            var p = GameDatabase.I.Player(lot.playerId);
            var t = GameDatabase.I.Team(teamId);
            _room.Gavel();
            if (_room != null) _room.SetLotScreen(p != null ? p.name : "", "SOLD", "", null);
            if (!string.IsNullOrEmpty(teamId)) {
                _room.CelebrateRep(teamId);
                ShowBanner("SOLD!", p != null ? p.name + "  →  " + t.shortName + "  " + ContractManager.Cr(price) : "", new Color(0.05f, 0.45f, 0.16f, 0.94f));
                _statusLine.text = Localizer.I.T("sold") + " — " + p.name + " → " + t.shortName + " " + ContractManager.Cr(price);
                _commentary.Speak("sold", new Dictionary<string, string> { { "team", t.shortName }, { "amount", ContractManager.Cr(price) }, { "player", p.name } });
            } else {
                ShowBanner("UNSOLD", p != null ? p.name + "  ·  base " + ContractManager.Cr(lot.basePriceCr) : "", new Color(0.4f, 0.1f, 0.1f, 0.94f));
                _statusLine.text = Localizer.I.T("unsold") + " — " + p.name;
                _commentary.Speak("unsold", new Dictionary<string, string> { { "player", p.name }, { "base", ContractManager.Cr(lot.basePriceCr) } });
            }
            RefreshPurse();
            RefreshFeed();
        }

        private void ShowProfile(PlayerData p) {
            if (_profile == null || p == null) return;
            string career = p.stats != null
                ? "Career: M " + p.stats.m + "  Runs " + p.stats.runs + "  Avg " + p.stats.avg.ToString("0.0") + "  SR " + p.stats.sr.ToString("0.0") + "  Wkts " + p.stats.wkts
                : "Career: —";
            _profile.text = p.roleStr + "  ·  " + p.country + (p.overseas ? " (overseas)" : " (India)") + "  ·  Age " + p.age
                + "  ·  " + (p.batHand == "L" ? "LHB" : "RHB") + (p.keeper ? "  ·  WK" : "") + "\n" + career;
        }

        private void BuildPurseTable() {
            var tbl = UIFactory.PanelBox(_canvas.transform, "purseTable", new Vector2(0.775f, 0.10f), new Vector2(0.99f, 0.96f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.09f, 0.85f));
            var edge = UIFactory.PanelBox(tbl.transform, "edge", new Vector2(0, 0), new Vector2(0.008f, 1), Vector2.zero, Vector2.zero, UIFactory.Accent);
            var head = UIFactory.Label(tbl.transform, "h", "FRANCHISE PURSES", 20, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(head, new Vector2(0, 0.94f), Vector2.one, Vector2.zero, Vector2.zero);
            _purseRows = new Text[GameDatabase.I.TeamIds.Count];
            for (int i = 0; i < GameDatabase.I.TeamIds.Count; i++) {
                var t = GameDatabase.I.Team(GameDatabase.I.TeamIds[i]);
                float yTop = 0.94f - (i + 1) * 0.085f;
                var row = UIFactory.PanelBox(tbl.transform, "pr" + t.id, new Vector2(0.02f, yTop), new Vector2(0.98f, yTop + 0.08f), Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0.04f));
                var chip = UIFactory.PanelBox(row.transform, "chip", new Vector2(0.02f, 0.18f), new Vector2(0.10f, 0.82f), Vector2.zero, Vector2.zero, PlayerAvatar.Hex(t.color));
                var lbl = UIFactory.Label(row.transform, "l", "", 17, TextAnchor.MiddleLeft, Color.white);
                UIFactory.Place(lbl, new Vector2(0.13f, 0), Vector2.one, new Vector2(2, 0), new Vector2(-2, 0));
                _purseRows[i] = lbl;
            }
            RefreshPurseTable();
        }

        private void RefreshPurseTable() {
            if (_purseRows == null) return;
            for (int i = 0; i < _purseRows.Length; i++) {
                if (_purseRows[i] == null) continue;
                var t = GameDatabase.I.Team(GameDatabase.I.TeamIds[i]);
                if (t == null) continue;
                int n = GameDatabase.I.AllPlayersOf(t.id).Count;
                _purseRows[i].text = t.shortName + "  " + ContractManager.Cr(t.purseCr) + " Cr   ·  " + n;
            }
        }

        private void ShowBanner(string big, string small, Color bg) {
            var ban = UIFactory.PanelBox(_canvas.transform, "banner", new Vector2(0.30f, 0.42f), new Vector2(0.70f, 0.58f), Vector2.zero, Vector2.zero, bg);
            var b1 = UIFactory.Label(ban.transform, "b1", big, 54, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(b1, new Vector2(0, 0.45f), Vector2.one, Vector2.zero, Vector2.zero);
            var b2 = UIFactory.Label(ban.transform, "b2", small, 24, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(b2, new Vector2(0, 0), new Vector2(1, 0.45f), Vector2.zero, Vector2.zero);
            StartCoroutine(BannerFade(ban.gameObject));
        }

        private IEnumerator BannerFade(GameObject go) {
            yield return new WaitForSeconds(2.2f);
            if (go != null) Destroy(go);
        }

        private void RefreshFeed() {
            if (_feedContent == null || _auction.Current == null) return;
            foreach (Transform child in _feedContent) Destroy(child.gameObject);
            float y = 0f;
            var hist = _auction.Current.bidHistory;
            for (int i = System.Math.Max(0, hist.Count - 8); i < hist.Count; i++) {
                var parts = hist[i].Split('|');
                var t = GameDatabase.I.Team(parts[0]);
                var row = UIFactory.PanelBox(_feedContent, "h" + i, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 26), new Vector2(0, -y), new Color(1, 1, 1, 0.05f));
                var lbl = UIFactory.Label(row, "l", (t != null ? t.shortName : parts[0]) + " — " + ContractManager.Cr(float.Parse(parts[1])), 20);
                UIFactory.Place(lbl, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
                y += 28f;
            }
            _feedContent.sizeDelta = new Vector2(0, y);
        }
        private void RefreshPurse() {
            var team = GameDatabase.I.Team(GameManager.I.UserTeamId);
            if (_purse != null && team != null) _purse.text = Localizer.I.T("purse") + ": " + ContractManager.Cr(team.purseCr) + "   ·   Squad: " + GameDatabase.I.AllPlayersOf(GameManager.I.UserTeamId).Count + "/" + GameConfig.SquadMax;
            RefreshPurseTable();
        }

        private IEnumerator RunAuction() {
            _commentary.Load();
            _commentary.Speak("auctionIntro", new Dictionary<string, string> { { "year", GameManager.I.Season != null ? GameManager.I.Season.year.ToString() : "2026" } });
            yield return new WaitForSeconds(2f);
            _running = true;
            while (_running) {
                var lot = _auction.NextLot();
                if (lot == null) break;
                var p = GameDatabase.I.Player(lot.playerId);
                _lotAvatar = _room.ShowLot(p);
                _commentary.Speak("auctionLot", new Dictionary<string, string> { { "player", p.name }, { "base", ContractManager.Cr(lot.basePriceCr) } });
                RefreshPurse();
                yield return new WaitForSeconds(1.6f);
                // lot loop
                int guard = 0;
                while (_auction.Current != null && _auction.Current.status == "live" && _running && guard++ < 60) {
                    // if user team is leading and user is manual: wait for user pass or competing bids
                    bool userLeads = _auction.Current.highBidder == GameManager.I.UserTeamId;
                    if (userLeads) {
                        // AI may still counter
                        bool stillLive = _auction.AuctionStep();
                        if (_auction.Current == null || _auction.Current.status != "live") break;
                        if (!stillLive) break;
                        yield return new WaitForSeconds(_stepDelay);
                    } else {
                        bool canUserBid = _auction.CanBid(GameManager.I.UserTeamId, _auction.Current.currentBidCr + GameConfig.BidIncrement(_auction.Current.currentBidCr));
                        bool userSkip = UserWantsAI();
                        if (canUserBid && !userSkip) {
                            _statusLine.text = Localizer.I.T("tap_to_bid") + "  ·  " + ContractManager.Cr(_auction.Current.currentBidCr + GameConfig.BidIncrement(_auction.Current.currentBidCr)) + " — ya " + Localizer.I.T("pass");
                            // wait up to 4s for user bid
                            float t = 0f;
                            float startBid = _auction.Current.currentBidCr;
                            while (t < 4f && _auction.Current.status == "live" && _auction.Current.currentBidCr == startBid) { t += Time.deltaTime; yield return null; }
                            if (_auction.Current.status != "live") break;
                            if (_auction.Current.currentBidCr == startBid) { StartCoroutine(FinishCurrentLot()); yield return new WaitForSeconds(1f); break; }
                            yield return new WaitForSeconds(0.8f);
                        } else {
                            bool stillLive = _auction.AuctionStep();
                            if (_auction.Current == null || _auction.Current.status != "live") break;
                            if (!stillLive) { StartCoroutine(FinishCurrentLot()); yield return new WaitForSeconds(1f); break; }
                            yield return new WaitForSeconds(_stepDelay);
                        }
                    }
                }
                if (_auction.Current != null && _auction.Current.status == "live") _auction.Hammer();
                yield return new WaitForSeconds(1.8f);
            }
            _auction.Finish();
            _statusLine.text = "Auction complete — " + _auction.State.result.sold.Count + " players sold. Starting season...";
            GameDatabase.I.SyncRosters();
            GameManager.I.AutoSave();
            yield return new WaitForSeconds(2.5f);
            GameManager.GoScene("Season");
        }
        private bool _userAIToggle;
        private bool UserWantsAI() { return _userAIToggle; }

        private IEnumerator ResumeStepLoop() {
            // after a user bid while loop was waiting; AuctionStep resumes inside RunAuction
            yield break;
        }
        private IEnumerator FinishCurrentLot() {
            yield return new WaitForSeconds(0.4f);
            if (_auction.Current != null && _auction.Current.status == "live") {
                _commentary.Speak("goingOnce", null);
                yield return new WaitForSeconds(1.0f);
                _commentary.Speak("goingTwice", null);
                yield return new WaitForSeconds(1.0f);
                _auction.Hammer();
            }
        }
    }
}
