#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ECricket.EditorTools {
    /// Headless CI entry point. Used by:
    ///  - GitHub Actions (game-ci/unity-builder buildMethod)
    ///  - Unity Build Automation ("Custom Build Method" field)
    /// Runs: validation suite -> headless bootstrap -> scene generation -> APK build.
    /// GameCI: "exit explicitly with a non-zero code so CI reports the failure reliably".
    public static class CiPipeline {
        public static void BuildApk() {
            Debug.Log("[CiPipeline] ===== ECricket Manager CI build started =====");
            PlayerSettings.applicationIdentifier = "com.ecricket.manager";

            // 1) Automated data & engine tests (logged; never blocks the build)
            try {
                Debug.Log("[CiPipeline] Running data validation suite...");
                DataValidator.RunAll();
            } catch (System.Exception e) {
                Debug.LogWarning("[CiPipeline] Validation threw (continuing): " + e.Message);
            }

            // 2) Headless setup: URP assets, Android settings, shader preload
            try {
                ECricketBootstrap.SetupHeadless();
            } catch (System.Exception e) {
                Debug.LogError("[CiPipeline] Setup failed: " + e);
                EditorApplication.Exit(1);
                return;
            }

            // 3) Generate scenes + build settings
            try {
                SceneFactory.BuildAll();
            } catch (System.Exception e) {
                Debug.LogError("[CiPipeline] Scene generation failed: " + e);
                EditorApplication.Exit(1);
                return;
            }

            // 4) Build APKs (debug-signed => directly installable)
            //    ARMv7+ARM64  -> phones (release asset)
            //    X86_64       -> CI emulator playtest (GitHub Actions Android emulator is x86_64)
            string outPath = Application.isBatchMode ? "build/Android/ECricketManager.apk" : "Builds/ECricketManager.apk";
            Debug.Log("[CiPipeline] Building phone APK (ARMv7+ARM64) -> " + outPath);
            BuildAndroid.DoBuild(outPath);
            if (!System.IO.File.Exists(outPath)) {
                Debug.LogError("[CiPipeline] ===== BUILD FAILED: phone APK not found =====");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("[CiPipeline] ===== SUCCESS: " + outPath + " =====");

            if (Application.isBatchMode) {
                string x86Path = "build/Android/ECricketManager-x86.apk";
                Debug.Log("[CiPipeline] Building emulator APK (X86_64, development) -> " + x86Path);
                BuildAndroid.DoBuild(x86Path, AndroidArchitecture.X86_64, true);
                if (!System.IO.File.Exists(x86Path)) {
                    Debug.LogError("[CiPipeline] ===== BUILD FAILED: emulator APK not found =====");
                    EditorApplication.Exit(1);
                    return;
                }
                Debug.Log("[CiPipeline] ===== SUCCESS: " + x86Path + " =====");
            }
        }
    }
}
#endif
