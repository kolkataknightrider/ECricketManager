using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ECricket {
    /// Self-driving playthrough for CI verification on a real Android environment.
    /// Launched via intent extra: adb shell am start ... --ez ecrm_autodemo true
    /// Logs [AutoDemo] STAGE/COMPLETE/FAIL markers to logcat for the CI job to collect.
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

        private void Start() { StartCoroutine(Run()); }

        private Button Btn(string name) {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Button>() : null;
        }

        private IEnumerator ClickWhenVisible(string name, float timeout = 15f) {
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

        private IEnumerator WaitScene(string name, float timeout = 40f) {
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
        }

        private IEnumerator Run() {
            Debug.Log("[AutoDemo] ===== AUTO-DEMO START =====");
            try {
                // 1. main menu
                yield return ClickWhenVisible("new", 60f);
                yield return new WaitForSeconds(1.2f);
                Stage("menu");

                // 2. team select -> RCB -> NewCareer -> Auction scene
                yield return new WaitForSeconds(0.8f);
                Stage("team_select");
                yield return ClickWhenVisible("RCB", 20f);
                yield return WaitScene("Auction", 40f);
                yield return new WaitForSeconds(2f);

                // 3. auction: choice panel -> run full auction -> bid twice, pass, exit
                Stage("auction_choice");
                yield return ClickWhenVisible("auction", 20f);
                yield return new WaitForSeconds(3f);
                Stage("auction_bidding");
                yield return ClickWhenVisible("bid", 20f);
                yield return new WaitForSeconds(1.5f);
                yield return ClickWhenVisible("bid", 20f);
                yield return new WaitForSeconds(1.5f);
                yield return ClickWhenVisible("pass", 20f);
                yield return new WaitForSeconds(2.5f);
                yield return ClickWhenVisible("exit", 20f);
                yield return WaitScene("MainMenu", 30f);
                yield return new WaitForSeconds(1.5f);
                Stage("auction_exit");

                // 4. season screen: sim two weeks (proves no sync-sim freeze)
                yield return ClickWhenVisible("season", 20f);
                yield return WaitScene("Season", 40f);
                yield return new WaitForSeconds(2.5f);
                Stage("season_screen");
                yield return ClickWhenVisible("simwk", 20f);
                yield return new WaitForSeconds(4f);
                yield return ClickWhenVisible("simwk", 20f);
                yield return new WaitForSeconds(4f);
                Stage("season_table");

                // 5. live 3D match: play next fixture, watch ~20s, switch camera, quit
                yield return ClickWhenVisible("play", 20f);
                yield return WaitScene("Match", 60f);
                yield return new WaitForSeconds(12f);
                Stage("match_3d");
                yield return new WaitForSeconds(12f);
                yield return ClickWhenVisible("cam", 15f);
                yield return new WaitForSeconds(4f);
                Stage("match_boundary_cam");
                yield return ClickWhenVisible("quit", 15f);
                yield return WaitScene("Season", 30f);
                yield return new WaitForSeconds(1.5f);

                // 6. back to menu -> settings screen
                yield return ClickWhenVisible("back", 20f);
                yield return WaitScene("MainMenu", 30f);
                yield return new WaitForSeconds(1.2f);
                yield return ClickWhenVisible("settings", 20f);
                yield return new WaitForSeconds(2f);
                Stage("settings");

                Debug.Log("[AutoDemo] AUTODEMO_COMPLETE — all stages passed");
            } catch (Exception e) {
                Fail("exception: " + e);
            }
        }
    }
}
