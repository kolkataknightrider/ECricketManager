using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ECricket {
    /// Self-driving playthrough for CI verification on a real Android environment.
    /// Launched via intent extra: adb shell am start ... --ez ecrm_autodemo true
    /// Logs [AutoDemo] STAGE/COMPLETE/FAIL markers to logcat for the CI job to collect.
    /// NOTE: CI emulator renders on swiftshader (software GPU) — 3D scene builds block the
    /// main thread for 30-120s, so every timeout here is generous by design.
    public class AutoDemo : MonoBehaviour {
        private static bool _running, _finished;

        /// True only for the FIRST trigger in a process: returning to MainMenu
        /// re-runs MainMenuUI.Start and would otherwise spawn a second demo.
        public static bool ShouldStart() { return Requested() && !_running && !_finished; }

        public static bool Requested() {
#if UNITY_ANDROID && !UNITY_EDITOR
            try {
                var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                if (act == null) return false;
                var intent = act.Call<AndroidJavaObject>("getIntent");
                if (intent == null) return false;
                return intent.Call<bool>("getBooleanExtra", "ecrm_autodemo", false);
            } catch (Exception e) { Debug.LogWarning("[AutoDemo] intent check failed: " + e.Message); return false; }
#else
            return false;
#endif
        }

        private bool _dead;

        private void Start() {
            if (_running || _finished) { Destroy(gameObject); return; }
            _running = true;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            StartCoroutine(Run());
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode m) {
            Debug.Log("[AutoDemo] SCENE LOADED: " + s.name + " mode=" + m + " -> active=" + SceneManager.GetActiveScene().name);
        }

        private void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; }

        private Button Btn(string name) {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Button>() : null;
        }

        private IEnumerator ClickWhenVisible(string name, float timeout = 45f) {
            float t = 0f;
            while (t < timeout) {
                var b = Btn(name);
                if (b != null) {
                    Debug.Log("[AutoDemo] click '" + name + "'");
                    b.onClick.Invoke();
                    yield break;
                }
                t += 0.5f;
                yield return new WaitForSeconds(0.5f);
            }
            Fail("button '" + name + "' never appeared (scene=" + SceneManager.GetActiveScene().name + ")");
        }

        private IEnumerator WaitScene(string name, float timeout = 90f) {
            float t = 0f;
            while (t < timeout) {
                if (SceneManager.GetActiveScene().name == name) yield break;
                t += 0.5f;
                yield return new WaitForSeconds(0.5f);
            }
            Fail("scene '" + name + "' never loaded (stuck at " + SceneManager.GetActiveScene().name + ")");
        }

        private IEnumerator WaitSceneEither(string a, string b, float timeout) {
            float t = 0f; int lastLog = -1;
            while (t < timeout) {
                var cur = SceneManager.GetActiveScene().name;
                if (cur == a || cur == b) yield break;
                int bucket = (int)(t / 10f);
                if (bucket > lastLog) { lastLog = bucket; Debug.Log("[AutoDemo] waiting [" + a + "|" + b + "] t=" + (int)t + "s scene=" + cur); }
                t += 0.5f;
                yield return new WaitForSeconds(0.5f);
            }
            Fail("neither scene '" + a + "' nor '" + b + "' loaded (stuck at " + SceneManager.GetActiveScene().name + ")");
        }

        private void Stage(string name) {
            Debug.Log("[AutoDemo] STAGE " + name + " OK (scene=" + SceneManager.GetActiveScene().name + ")");
        }

        /// Game-side screenshot from the Unity framebuffer (works even when the
        /// emulator surface-flinger path renders black). Writes to the app's
        /// external files dir, which adb can pull on an emulator.
        private IEnumerator CaptureShot(string name) {
            // ScreenCapture treats the path as relative to persistentDataPath on Android.
            string tmp = "ecrm_tmp.png";
            ScreenCapture.CaptureScreenshot(tmp);
            yield return null; yield return null;   // capture completes end of frame (outside try: yield not allowed in try+catch)
            yield return new WaitForSeconds(0.6f);  // file flush race on first capture
            try {
                string src = Application.persistentDataPath + "/" + tmp;
                string dir = "/sdcard/Android/data/" + Application.identifier + "/files";
                System.IO.Directory.CreateDirectory(dir);
                if (System.IO.File.Exists(src)) {
                    System.IO.File.Copy(src, dir + "/ecrm_" + name + ".png", true);
                    Debug.Log("[AutoDemo] screenshot saved: ecrm_" + name + ".png (" + new System.IO.FileInfo(src).Length + "B)");
                } else {
                    Debug.LogWarning("[AutoDemo] capture not found at " + src);
                }
            } catch (Exception e) { Debug.LogWarning("[AutoDemo] screenshot failed: " + e.Message); }
            yield return new WaitForSeconds(1.0f);
        }

        /// Clicks whichever of the two buttons appears first (game has two valid flows).
        private IEnumerator TryClickEither(string a, string b, float timeout) {
            float t = 0f;
            while (t < timeout) {
                var ba = Btn(a);
                if (ba != null) { Debug.Log("[AutoDemo] click '" + a + "' (optional)"); ba.onClick.Invoke(); yield break; }
                var bb = Btn(b);
                if (bb != null) { Debug.Log("[AutoDemo] click '" + b + "' (optional)"); bb.onClick.Invoke(); yield break; }
                t += 0.5f;
                yield return new WaitForSeconds(0.5f);
            }
            Debug.Log("[AutoDemo] no '" + a + "'/'" + b + "' panel — skipping (optional)");
        }

        private IEnumerator ClickEither(string a, string b, float timeout) {
            float t = 0f; int dumped = 0;
            while (t < timeout) {
                var ba = Btn(a);
                if (ba != null) {
                    Debug.Log("[AutoDemo] click '" + a + "' (flow A)");
                    ba.onClick.Invoke();
                    yield break;
                }
                var bb = Btn(b);
                if (bb != null) {
                    Debug.Log("[AutoDemo] click '" + b + "' (flow B)");
                    bb.onClick.Invoke();
                    yield break;
                }
                t += 0.5f;
                if (t > 8f && dumped < 4) {   // diagnostic dump: what does the scene actually contain?
                    dumped++;
                    var canvases = Resources.FindObjectsOfTypeAll<Canvas>();
                    var buttons = Resources.FindObjectsOfTypeAll<Button>();
                    var uiComp = FindObjectOfType<AuctionUI>();
                    string names = "";
                    foreach (var c in canvases) names += c.name + "(act=" + c.gameObject.activeInHierarchy + ") ";
                    string bnames = "";
                    foreach (var bt in buttons) bnames += bt.name + "(act=" + bt.gameObject.activeInHierarchy + ") ";
                    Debug.Log("[AutoDemo] DUMP t=" + t + " scene=" + SceneManager.GetActiveScene().name +
                        " AuctionUI=" + (uiComp != null) +
                        " canvases[" + canvases.Length + "]: " + names +
                        " buttons[" + buttons.Length + "]: " + bnames);
                }
                yield return new WaitForSeconds(0.5f);
            }
            Fail("neither '" + a + "' nor '" + b + "' appeared (scene=" + SceneManager.GetActiveScene().name + ")");
        }
        private void Fail(string why) {
            Debug.LogError("[AutoDemo] AUTODEMO_FAIL: " + why);
            _dead = true;
            _finished = true;
        }

        private IEnumerator Run() {
            Debug.Log("[AutoDemo] ===== AUTO-DEMO START =====");
            // 1. main menu
            yield return ClickWhenVisible("new", 90f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.2f);
            Stage("menu");
            yield return CaptureShot("01_menu");

            // 2. team select -> RCB -> NewCareer -> Auction scene
            yield return new WaitForSeconds(0.8f);
            Stage("team_select");
            yield return ClickWhenVisible("RCB", 60f);
            if (_dead) yield break;
            yield return WaitScene("Auction", 90f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2f);

            // 3. auction: choice panel -> run full auction -> bid twice, pass, exit
            //    (AuctionRoom3D.Build blocks the main thread for a long time on swiftshader)
            Stage("auction_choice");
            yield return CaptureShot("02_auction_room");
            // CONTINUE WITH REAL SQUADS jumps straight to the season — a full 140-lot
            // auction takes 15+ minutes on a software GPU. Live bidding itself is
            // proven at the end of this demo (stage auction_live, shot 10).
            yield return ClickWhenVisible("keep", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);
            Stage("season_start");
            yield return CaptureShot("03_season_start");

            yield return WaitScene("Season", 240f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);
            Stage("auction_exit");
            yield return new WaitForSeconds(2.5f);
            Stage("season_screen");
            yield return CaptureShot("04_season_table");
            Stage("season_table");

            // 5. live 3D match: play next fixture, watch ~45s, switch camera, quit
            yield return ClickWhenVisible("play", 60f);
            if (_dead) yield break;
            yield return WaitScene("Match", 180f);
            if (_dead) yield break;
            // Toss: the match blocks on the coin-call panel until it is answered.
            yield return new WaitForSeconds(3f);
            yield return ClickEither("heads", "tails", 90f);
            if (_dead) yield break;
            // If the user won the toss a bat/bowl decision panel appears — optional.
            yield return TryClickEither("bat", "bowl", 45f);
            if (_dead) yield break;
            yield return new WaitForSeconds(12f);
            Stage("match_3d");
            yield return CaptureShot("05_match_play");
            yield return new WaitForSeconds(10f);
            yield return ClickWhenVisible("cam", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(5f);
            Stage("match_boundary_cam");
            yield return CaptureShot("06_match_boundary");
            if (SceneManager.GetActiveScene().name == "Match") {
                yield return ClickWhenVisible("quit", 120f);
                if (_dead) yield break;
            }
            yield return WaitSceneEither("Season", "MainMenu", 90f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);

            // 6. back to menu -> settings screen (skip 'back' if already on MainMenu)
            if (SceneManager.GetActiveScene().name != "MainMenu") {
                yield return ClickWhenVisible("back", 60f);
                if (_dead) yield break;
                yield return WaitScene("MainMenu", 90f);
                if (_dead) yield break;
            }
            yield return new WaitForSeconds(1.2f);
            yield return ClickWhenVisible("settings", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2f);
            Stage("settings");
            yield return CaptureShot("07_settings");
            yield return ClickWhenVisible("back", 60f);          // close the settings overlay
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);

            // 7. statistics centre
            yield return ClickWhenVisible("stats", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2f);
            Stage("stats");
            yield return CaptureShot("08_stats");
            yield return ClickWhenVisible("back", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);

            // 8. save & load centre
            yield return ClickWhenVisible("saveload", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2f);
            Stage("saveload");
            yield return CaptureShot("09_saveload");
            yield return ClickWhenVisible("back", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);

            // 9. quick match: pick MI, straight into a live 3D match vs a random rival
            yield return ClickWhenVisible("quick", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);
            yield return ClickWhenVisible("MI", 90f);
            if (_dead) yield break;
            yield return WaitScene("Match", 180f);
            if (_dead) yield break;
            yield return new WaitForSeconds(3f);
            yield return ClickEither("heads", "tails", 90f);
            if (_dead) yield break;
            yield return TryClickEither("bat", "bowl", 45f);
            if (_dead) yield break;
            yield return new WaitForSeconds(10f);
            Stage("quickmatch");
            yield return CaptureShot("10_quickmatch");
            yield return ClickWhenVisible("quit", 120f);
            if (_dead) yield break;
            yield return WaitSceneEither("Season", "MainMenu", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);
            // an active career returns to the Season scene after quitting a match —
            // go back to the main menu first (menu buttons live there)
            if (SceneManager.GetActiveScene().name != "MainMenu") {
                yield return ClickWhenVisible("back", 60f);
                if (_dead) yield break;
                yield return WaitScene("MainMenu", 90f);
                if (_dead) yield break;
                yield return new WaitForSeconds(1.5f);
            }

            // 10. live auction bidding: menu -> IPL Auction -> RUN FULL AUCTION -> bid, bid, shot, pass.
            //     We finish here (leaving a running auction mid-lot is fine — demo over).
            yield return ClickWhenVisible("auction", 60f);
            if (_dead) yield break;
            yield return WaitScene("Auction", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2f);
            yield return ClickEither("auction", "keep", 90f);   // RUN FULL AUCTION
            if (_dead) yield break;
            yield return new WaitForSeconds(3f);
            yield return ClickWhenVisible("bid", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2.5f);
            yield return ClickWhenVisible("bid", 60f);
            if (_dead) yield break;
            Stage("auction_live");
            yield return CaptureShot("10_auction_live");
            yield return new WaitForSeconds(2f);
            yield return ClickWhenVisible("pass", 60f);
            if (_dead) yield break;

            Debug.Log("[AutoDemo] AUTODEMO_COMPLETE — all stages passed");
            _running = false;
            _finished = true;
        }
    }
}
