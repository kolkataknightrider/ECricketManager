using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ECricket.Presentation;

namespace ECricket {
    /// 3D match scene: stadium, avatars, ball loop, toss, manual/AI modes, replays, celebrations.
    public class Match3D : MonoBehaviour {
        private MatchEngine _eng;
        private MatchAI _ai = new MatchAI();
        private StadiumBuilder _stadium;
        private CrowdSystem _crowd;
        private CameraDirector _cam;
        private ReplaySystem _replay;
        private CelebrationSystem _celebrations;
        private UmpireRig _umpire;
        private CheerleaderSquad _cheer;
        private Transform _ball;
        private TrailRenderer _ballTrail;
        private PlayerAvatar _bowler, _striker, _nonStriker, _keeper;
        private AvatarAnimator _bowlerAnim, _strikerAnim;
        private List<PlayerAvatar> _fielders = new List<PlayerAvatar>();
        private MatchHUD _hud;
        private CommentaryEngine _commentary;
        private bool _userBatsManually = true;
        private bool _userBowlsManually = true;
        private bool _coinAnimating;

        private void Start() {
            var cfg = GameManager.I.PendingMatch;
            if (cfg == null) { GameManager.I.GoScene("MainMenu"); return; }
            ShotLibrary.LoadFromResources();
            DeliveryLibrary.LoadFromResources();
            _commentary = new CommentaryEngine();
            _commentary.Load();
            bool perf = SettingsManager.I != null && SettingsManager.I.Data.performanceMode;
            _stadium = StadiumBuilder.Build(transform, cfg.venue, perf);
            _crowd = CrowdSystem.Build(_stadium.CrowdAnchor, perf);
            _cam = CameraDirector.Attach(Camera.main);
            _replay = gameObject.AddComponent<ReplaySystem>();
            var camGo = Camera.main.gameObject;
            var ballGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballGo.name = "Ball";
            ballGo.transform.localScale = Vector3.one * 0.13f;
            var mr = ballGo.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader); m.color = Color.white; mr.sharedMaterial = m;
            _ball = ballGo.transform;
            if (SettingsManager.I == null || SettingsManager.I.Data.ballTrail) {
                _ballTrail = ballGo.AddComponent<TrailRenderer>();
                _ballTrail.time = 0.5f;
                _ballTrail.startWidth = 0.06f; _ballTrail.endWidth = 0.01f;
                var ts = Shader.Find("Universal Render Pipeline/Unlit");
                if (ts == null) ts = Shader.Find("Unlit/Color");
                _ballTrail.material = new Material(ts);
                _ballTrail.material.color = Color.white;
            }
            _replay.BindBall(_ball);
            _celebrations = CelebrationSystem.Build(transform, _crowd, _cam);
            _umpire = UmpireRig.Build(transform, new Vector3(1.6f, 0, 11.5f));
            StartCoroutine(PreMatch());
        }

        private IEnumerator PreMatch() {
            if (_cam != null) _cam.SetIntro(_stadium.PitchCentre != null ? _stadium.PitchCentre.position : Vector3.zero);
            var cfg = _eng != null ? _eng.Config : GameManager.I.PendingMatch;
            string ev = "matchStart";
            _commentary.Speak(ev, new Dictionary<string, string> {
                { "venue", cfg.venue },
                { "teamA", Name(cfg.home) }, { "teamB", Name(cfg.away) }
            });
            yield return new WaitForSeconds(4f);
            // Toss
            var tossPanelGo = new GameObject("TossUI");
            var toss = tossPanelGo.AddComponent<TossUI>();
            bool heads = false;
            yield return toss.AskCall(new System.Action<bool>(h => { heads = h; }));
            var rng = new Rng();
            TossSystem.DoToss(cfg, GameManager.I.UserTeamId, heads, rng);
            bool userWonToss = cfg.tossWinner == GameManager.I.UserTeamId;
            _commentary.Speak(cfg.tossDecision == "bat" ? "tossWinBat" : "tossWinBowl", new Dictionary<string, string> {
                { "captain", CaptainName(cfg.tossWinner) }, { "team", Name(cfg.tossWinner) }
            });
            if (userWonToss) {
                string decision = null;
                yield return toss.AskDecision(d => { decision = d; });
                TossSystem.ApplyUserDecision(cfg, decision);
            }
            Destroy(tossPanelGo);
            // Build engine
            _eng = new MatchEngine(cfg, (int)(Time.time * 1000f) % int.MaxValue);
            _eng.SetBowler(_eng.AutoPickBowler());
            _hud = MatchHUD.Show(_eng,
                manual => { _userBatsManually = manual; },
                manual => { _userBowlsManually = manual; });
            SpawnActors();
            yield return new WaitForSeconds(1.5f);
            if (_cam != null) _cam.SetBroadcast();
            StartCoroutine(BallLoop());
        }

        private string Name(string teamId) { var t = GameDatabase.I.Team(teamId); return t != null ? t.name : teamId; }
        private string CaptainName(string teamId) { var p = XIManager.Captain(teamId); return p != null ? p.name : "The captain"; }

        private void SpawnActors() {
            var inn = _eng.Inn;
            var db = GameDatabase.I;
            var bowlTeam = inn.bowlingTeam;
            var dummyBat = db.Player(inn.strikerId) ?? new PlayerData { id = inn.strikerId, name = "Batter", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 2, country = "India" };
            _striker = PlayerAvatar.Build(transform, dummyBat, inn.battingTeam, true);
            _striker.transform.position = new Vector3(0.35f, 0, 8.6f);
            _strikerAnim = _striker.gameObject.AddComponent<AvatarAnimator>();
            _strikerAnim.Bind(_striker);
            var dummyNs = db.Player(inn.nonStrikerId) ?? new PlayerData { id = inn.nonStrikerId, name = "Batter", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 2, country = "India" };
            _nonStriker = PlayerAvatar.Build(transform, dummyNs, inn.battingTeam, true);
            _nonStriker.transform.position = new Vector3(-0.4f, 0, -8.8f);
            var dummyBowl = db.Player(inn.currentBowlerId) ?? new PlayerData { id = inn.currentBowlerId, name = "Bowler", roleStr = "Bowler", batHand = "R", bowlTypeStr = "fast", scout = 2, country = "India" };
            _bowler = PlayerAvatar.Build(transform, dummyBowl, bowlTeam);
            _bowler.transform.position = new Vector3(0, 0, -10.6f);
            _bowlerAnim = _bowler.gameObject.AddComponent<AvatarAnimator>();
            _bowlerAnim.Bind(_bowler);
            var keeperP = db.Player(KeeperOf(bowlTeam)) ?? dummyBowl;
            _keeper = PlayerAvatar.Build(transform, keeperP, bowlTeam);
            _keeper.transform.position = new Vector3(0, 0, 11.6f);
            var ka = _keeper.gameObject.AddComponent<AvatarAnimator>();
            ka.Bind(_keeper); ka.PlayClip("keeper_crouch", 1f);
            // fielders at preset positions
            var positions = FieldingEngine.Preset(_eng.Phase(), IsSpin(dummyBowl));
            int fi = 0;
            foreach (var posName in positions) {
                if (posName == "Keeper") continue;
                var fp = FieldPos(posName);
                if (fp == Vector3.zero) continue;
                var roster = db.Roster(bowlTeam);
                PlayerData p = null;
                foreach (var cand in roster) if (cand.id != inn.currentBowlerId && !UsedFielder(cand.id)) { p = cand; break; }
                if (p == null) break;
                _usedIds.Add(p.id);
                var av = PlayerAvatar.Build(transform, p, bowlTeam);
                av.transform.position = fp;
                _fielders.Add(av);
                fi++;
            }
            _replay.StartRecord();
        }
        private List<string> _usedIds = new List<string>();
        private bool UsedFielder(string id) { return _usedIds.Contains(id); }
        private string KeeperOf(string teamId) {
            foreach (var p in GameDatabase.I.Roster(teamId)) if (p.keeper) return p.id;
            return "";
        }
        private bool IsSpin(PlayerData p) { var b = p.Bowl; return b == BowlType.OffSpin || b == BowlType.LegSpin || b == BowlType.LeftOrth || b == BowlType.LeftWrist; }

        private static Vector3 FieldPos(string name) {
            switch (name) {
                case "Slip": return new Vector3(-1.2f, 0, 10.8f);
                case "Gully": return new Vector3(-2.8f, 0, 10.2f);
                case "Point": return new Vector3(-14f, 0, 6f);
                case "Cover": return new Vector3(-12f, 0, 10f);
                case "Mid-off": return new Vector3(-8f, 0, 17f);
                case "Mid-on": return new Vector3(8f, 0, 17f);
                case "Mid-wicket": return new Vector3(12f, 0, 10f);
                case "Square Leg": return new Vector3(14f, 0, 6f);
                case "Third Man": return new Vector3(-24f, 0, -22f);
                case "Fine Leg": return new Vector3(24f, 0, -22f);
                case "Deep Mid-wicket": return new Vector3(26f, 0, 26f);
                case "Long-off": return new Vector3(-20f, 0, 38f);
                case "Long-on": return new Vector3(20f, 0, 38f);
                case "Deep Square": return new Vector3(36f, 0, 12f);
                default: return Vector3.zero;
            }
        }

        private IEnumerator BallLoop() {
            while (!_eng.Finished) {
                yield return RunOneBall();
                if (_eng.Finished) break;
            }
            OnMatchEnd();
        }

        private IEnumerator RunOneBall() {
            var inn = _eng.Inn;
            if (_eng.InningsBreakPending && !_eng.BreakShown) {
                _eng.BreakShown = true;
                _commentary.Speak("inningsBreak", new Dictionary<string, string> {
                    { "team", Name(inn.battingTeam) }, { "score", inn.ScoreLine }
                });
                yield return new WaitForSeconds(3.5f);
                SwapInningsVisuals();
                yield return new WaitForSeconds(1.2f);
            }
            _hud.Refresh();
            _crowd.SetExcitement(0.4f);
            BallInput input = BallInput.AI();
            bool userIsBattingSide = inn.battingTeam == GameManager.I.UserTeamId;
            bool userIsBowlingSide = inn.bowlingTeam == GameManager.I.UserTeamId;
            bool manualBat = userIsBattingSide && _userBatsManually;
            bool manualBowl = userIsBowlingSide && _userBowlsManually;

            // pre-ball input panels
            if (manualBowl) {
                ManualBowling mb = null; bool done = false;
                mb = ManualBowling.Show(i => { input = i; done = true; }, DeliveryLibrary.ForBowler(GameDatabase.I.Player(inn.currentBowlerId).Bowl));
                yield return new WaitUntil(() => done);
            }
            // bowler run-up animation
            _bowlerAnim.PlayClip(IsSpin(GameDatabase.I.Player(inn.currentBowlerId)) ? "bowl_spin" : "bowl_pace", 1.1f);
            float releaseDelay = manualBowl ? 0.35f : 1.05f;
            yield return new WaitForSeconds(releaseDelay);

            if (manualBat) {
                ManualBatting mb = null; bool done = false;
                mb = ManualBatting.Show(i => { input = i; done = true; }, 1f);
                mb.BeginTiming();
                yield return new WaitUntil(() => done);
            } else {
                yield return new WaitForSeconds(0.55f);
            }

            // resolve
            var ev = _eng.NextBall(input, _ai);
            var del = DeliveryLibrary.ById(ev.deliveryId);
            var shot = ShotLibrary.ById(ev.shotId);
            float bowlQ = input.manualBowl ? input.bowlQuality : _ai.BowlExecution(GameDatabase.I.Player(ev.bowlerId), _eng);
            // animate ball
            var path = BallPhysics.BuildPath(del, shot, ev, bowlQ, _stadium.BowlEndPos, _stadium.BatEndPos, _eng.rng);
            yield return AnimateBall(path, del);
            _replay.StopRecord(false);
            _replay.StartRecord();

            // events
            var vars = new Dictionary<string, string> {
                { "batter", PlayerName(ev.batterId) }, { "bowler", PlayerName(ev.bowlerId) },
                { "fielder", PlayerName(ev.fielderId) }, { "team", Name(ev.battingTeam) },
                { "runs", inn.RunsNeeded.ToString() }, { "balls", ((GameConfig.OversPerInnings * 6 - inn.balls)).ToString() },
                { "score", inn.ScoreLine }, { "over", (ev.over + 1) + "." + ev.ballInOver }
            };
            _commentary.Speak(ev.commentaryEvent, vars);
            _hud.PushTicker(ev.commentaryEvent == "dot" ? "· dot ball" : (ev.wicket ? "OUT! " + PlayerName(ev.batterId) : ev.runsTotal + " run(s)"));
            _hud.Refresh();
            if (ev.runsTotal == 6) { _celebrations.OnBoundary(true, _ball.position); _strikerAnim.PlayClip("bat_loft", 0.8f); }
            else if (ev.runsTotal == 4) { _celebrations.OnBoundary(false, _ball.position); _strikerAnim.PlayClip("bat_drive", 0.7f); }
            else if (ev.wicket) {
                _celebrations.OnWicket(_ball.position);
                _umpire.SignalOut();
                _replay.StopRecord(true);
                _replay.StartRecord();
                yield return new WaitForSeconds(2.6f);
                RespawnBatter();
            } else {
                _strikerAnim.PlayClip(ev.runsTotal > 0 ? "bat_drive" : "bat_defence", 0.6f);
                if (AudioDirector.I != null) AudioDirector.I.BatHit(ev.runsTotal >= 4 ? 0.9f : 0.4f);
            }
            // over changes: rotate bowler
            if (inn.balls % 6 == 0 && ev.legal) {
                _eng.AutoPickBowler();
                RotateBowlerAvatar();
            }
            yield return new WaitForSeconds(ev.wicket ? 1.4f : 0.9f);
        }

        private IEnumerator AnimateBall(List<Vector3> path, DeliveryDTO del) {
            float speed = BallPhysics.ReleaseSpeed(del, 0.8f);
            float totalLen = 0f;
            for (int i = 1; i < path.Count; i++) totalLen += Vector3.Distance(path[i - 1], path[i]);
            float dur = Mathf.Clamp(totalLen / (speed * 6f), 0.55f, 1.7f);
            float t = 0f;
            int idx = 0;
            float seg = 0f;
            while (t < dur && idx < path.Count - 1) {
                t += Time.deltaTime;
                float p = t / dur;
                int want = Mathf.FloorToInt(p * (path.Count - 1));
                while (idx < want && idx < path.Count - 1) {
                    seg += Vector3.Distance(path[idx], path[idx + 1]);
                    idx++;
                }
                _ball.position = path[Mathf.Min(idx, path.Count - 1)];
                yield return null;
            }
            if (AudioDirector.I != null) AudioDirector.I.BatHit(0.4f);
        }

        private void RotateBowlerAvatar() {
            var p = GameDatabase.I.Player(_eng.Inn.currentBowlerId);
            if (p == null) return;
            Destroy(_bowler.gameObject);
            _bowler = PlayerAvatar.Build(transform, p, _eng.Inn.bowlingTeam);
            _bowler.transform.position = new Vector3(0, 0, -10.6f);
            _bowlerAnim = _bowler.gameObject.AddComponent<AvatarAnimator>();
            _bowlerAnim.Bind(_bowler);
            _usedIds.Clear();
            _fielders.Clear();
            // clear fielder objects
            foreach (Transform child in transform) if (child.name.StartsWith("Avatar_") && child != _striker.transform && child != _nonStriker.transform && child != _keeper.transform && child != _bowler.transform) Destroy(child.gameObject);
            var positions = FieldingEngine.Preset(_eng.Phase(), IsSpin(p));
            foreach (var posName in positions) {
                var fp = FieldPos(posName);
                if (fp == Vector3.zero || posName == "Keeper") continue;
                var roster = GameDatabase.I.Roster(_eng.Inn.bowlingTeam);
                PlayerData fd = null;
                foreach (var cand in roster) if (cand.id != p.id && !UsedFielder(cand.id) && !cand.keeper) { fd = cand; break; }
                if (fd == null) break;
                _usedIds.Add(fd.id);
                var av = PlayerAvatar.Build(transform, fd, _eng.Inn.bowlingTeam);
                av.transform.position = fp;
                _fielders.Add(av);
            }
        }
        private void RespawnBatter() {
            var inn = _eng.Inn;
            var p = GameDatabase.I.Player(inn.strikerId);
            if (p == null) return;
            if (_striker != null) Destroy(_striker.gameObject);
            _striker = PlayerAvatar.Build(transform, p, inn.battingTeam, true);
            _striker.transform.position = new Vector3(0.35f, 0, 8.6f);
            _strikerAnim = _striker.gameObject.AddComponent<AvatarAnimator>();
            _strikerAnim.Bind(_striker);
            _strikerAnim.PlayClip("bat_stance", 0.8f);
        }
        private void SwapInningsVisuals() {
            // simple full re-spawn for the chasing innings
            foreach (Transform child in transform) if (child.name.StartsWith("Avatar_")) Destroy(child.gameObject);
            _fielders.Clear(); _usedIds.Clear();
            var inn = _eng.Inn;
            SpawnActors();
        }

        private void OnMatchEnd() {
            StartCoroutine(EndSequence());
        }
        private IEnumerator EndSequence() {
            var cfg = _eng.Config;
            var r = _eng.Result;
            _commentary.Speak(r.winner == _eng.Innings[1].battingTeam ? "wonChasing" : "wonBatted1st", new Dictionary<string, string> {
                { "winner", Name(r.winner) }, { "margin", MarginText(r) }
            });
            _celebrations.OnBoundary(true, Vector3.zero);
            // cheerleaders for six/win
            if (_cheer == null) _cheer = CheerleaderSquad.Build(transform, new Vector3(-18f, 0.5f, 0f), r.winner != "" ? r.winner : cfg.home);
            yield return _cheer.WinRoutine();
            bool final = GameManager.I.Season != null && GameManager.I.PendingPlayoffFinal;
            if (final && r.winner == GameManager.I.UserTeamId) {
                yield return _celebrations.MatchWinTrophy(null);
            }
            yield return new WaitForSeconds(1.0f);
            // persist results
            SeasonEngine.CommitUserMatch(_eng);
            GameManager.I.PendingMatch = null;
            GameManager.I.PendingPlayoffFinal = false;
            MatchEndUI.Show(_eng, () => {
                GameManager.I.AutoSave();
                GameManager.I.GoScene("Season");
            });
        }
        private string MarginText(MatchResult r) {
            if (string.IsNullOrEmpty(r.summary)) return "";
            if (r.summary.Contains("won by")) {
                int i = r.summary.IndexOf("won by") + 7;
                return r.summary.Substring(i).Trim();
            }
            return "";
        }
        private string PlayerName(string id) { var p = GameDatabase.I.Player(id); return p != null ? p.name : id; }
    }
}
