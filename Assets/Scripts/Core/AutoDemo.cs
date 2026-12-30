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

        private void Start() { StartCoroutine(Run()); }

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

        private void Stage(string name) {
            Debug.Log("[AutoDemo] STAGE " + name + " OK (scene=" + SceneManager.GetActiveScene().name + ")");
        }
        private void Fail(string why) {
            Debug.LogError("[AutoDemo] AUTODEMO_FAIL: " + why);
            _dead = true;
        }

        private IEnumerator Run() {
            Debug.Log("[AutoDemo] ===== AUTO-DEMO START =====");
            // 1. main menu
            yield return ClickWhenVisible("new", 90f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.2f);
            Stage("menu");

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
            yield return ClickWhenVisible("auction", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(3f);
            Stage("auction_bidding");
            yield return ClickWhenVisible("bid", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2.5f);
            yield return ClickWhenVisible("bid", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2.5f);
            yield return ClickWhenVisible("pass", 60f);
            if (_dead) yield break;
            yield return new WaitForSeconds(3f);
            yield return ClickWhenVisible("exit", 90f);
            if (_dead) yield break;
            yield return WaitScene("MainMenu", 90f);
            if (_dead) yield break;
            yield return new WaitForSeconds(1.5f);
            Stage("auction_exit");

            // 4. season screen: sim two weeks (proves no sync-sim freeze)
            yield return ClickWhenVisible("season", 60f);
            if (_dead) yield break;
            yield return WaitScene("Season", 90f);
            if (_dead) yield break;
            yield return new WaitForSeconds(2.5f);
            Stage("season_screen");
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
            yield return new WaitForSeconds(25f);
            Stage("match_3d");
            yield return new WaitForSeconds(20f);
            yield return ClickWhenVisible("cam", 120f);
            if (_dead) yield break;
            yield return new WaitForSeconds(5f);
            Stage("match_boundary_cam");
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

            Debug.Log("[AutoDemo] AUTODEMO_COMPLETE — all stages passed");
        }
    }
}
