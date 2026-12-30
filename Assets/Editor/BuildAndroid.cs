#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace ECricket.EditorTools {
    /// Builds the Android APK. CLI:
    /// Unity -batchmode -quit -projectPath <path> -executeMethod ECricket.EditorTools.BuildAndroid.BuildApk
    public static class BuildAndroid {
        [MenuItem("ECricket/4. Build Android APK", priority = 4)]
        public static void BuildApkMenu() {
            string path = EditorUtility.SaveFilePanel("Build APK", ".", "ECricketManager", "apk");
            if (!string.IsNullOrEmpty(path)) DoBuild(path);
        }

        public static void BuildApk() { // CLI entry
            string path = "Builds/ECricketManager.apk";
            System.IO.Directory.CreateDirectory("Builds");
            DoBuild(path);
        }

        public static void DoBuild(string path) { DoBuild(path, AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64); }

        public static void DoBuild(string path, AndroidArchitecture arch) { DoBuild(path, arch, false); }

        public static void DoBuild(string path, AndroidArchitecture arch, bool development) {
            try {
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = arch;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.applicationIdentifier = "com.ecricket.manager";
            } catch (Exception e) { Debug.LogWarning("PlayerSettings tweak failed: " + e.Message); }

            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0) {
                Debug.LogError("No scenes in build settings. Run 'ECricket > 2. Build All Scenes' first.");
                return;
            }
            var options = new BuildPlayerOptions {
                scenes = System.Array.ConvertAll(scenes, s => s.path),
                locationPathName = path,
                target = BuildTarget.Android,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) {
                Debug.Log("[ECricket] APK built: " + path + "  size=" + report.summary.totalSize + " bytes");
            } else {
                Debug.LogError("[ECricket] Build failed: " + report.summary.result);
            }
        }
    }
}
#endif
