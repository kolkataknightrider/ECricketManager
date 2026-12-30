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
            StartCoroutine(Run());
        }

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
            float t = 0f;
            while (t < timeout) {
                var cur = SceneManager.GetActiveScene().name;
                if (cur == a || cur == b) yield break;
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
            yield return ClickEither("auction", "bid", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(3f);
            Stage("auction_bidding");
            yield return ClickWhenVisible("bid", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2.5f);
            yield return ClickWhenVisible("bid", 60f);
            if (_dead) yield break;
            yield return CaptureShot("03_bidding");
            yield return new WaitForSeconds(2.5f);
            yield return ClickWhenVisible("pass", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(3f);
            yield return ClickWhenVisible("exit", 90f);
            if (_dead) yield break;
            // The auction loop's tail (Finish -> autosave -> GoScene("Season")) races any
            // navigation we attempt — DO NOT click anything while it settles (v4 bug).
            yield return new WaitForSeconds(8f);
            yield return WaitSceneEither("Season", "MainMenu", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);
            Stage("auction_exit");

            // 4. season screen: if the auction was exited early we are on MainMenu —
            //    go to Season via its menu button; if Season already loaded, skip.
            if (SceneManager.GetActiveScene().name == "MainMenu") {
                yield return ClickWhenVisible("season", 60f);
                if (_dead) yield break;
            }
            yield return WaitScene("Season", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2.5f);
            Stage("season_screen");
            yield return CaptureShot("04_season_table");
            yield return ClickWhenVisible("simwk", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(4f);
            yield return ClickWhenVisible("simwk", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(4f);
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
            yield return new WaitForSeconds(25f);
            Stage("match_3d");
            yield return CaptureShot("05_match_play");
            yield return new WaitForSeconds(20f);
            yield return ClickWhenVisible("cam", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(5f);
            Stage("match_boundary_cam");
            yield return CaptureShot("06_match_boundary");
            yield return ClickWhenVisible("quit", 120f);
            if (_dead) yield break;
            yield return WaitScene("Season", 90f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);

            // 6. back to menu -> settings screen
            yield return ClickWhenVisible("back", 60f);
            if (_dead) yield break;
            yield return WaitScene("MainMenu", 90f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.2f);
            yield return ClickWhenVisible("settings", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2f);
            Stage("settings");
            yield return CaptureShot("07_settings");

            Debug.Log("[AutoDemo] AUTODEMO_COMPLETE — all stages passed");
            _running = false;
            _finished = true;
        }
    }
}
