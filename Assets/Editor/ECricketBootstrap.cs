#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Rendering;

namespace ECricket.EditorTools {
    /// One-time project setup: ensures Universal RP, creates URP assets, configures
    /// Android player settings (landscape, IL2CPP, ARM64), preloads URP shaders.
    /// Works in the Editor UI (menu) and headless in CI (-executeMethod SetupHeadless).
    public static class ECricketBootstrap {
        [MenuItem("ECricket/1. Setup Project (URP + Android)", priority = 1)]
        public static void Setup() {
            SetupHeadless();
            EditorUtility.DisplayDialog("ECricket Manager",
                "Setup complete!\n\nNext step: ECricket > 2. Build All Scenes", "OK");
        }

        /// Batch/CI-safe: no dialogs, no interactive package installs.
        public static void SetupHeadless() {
            bool hasURP = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime") != null;
            if (!hasURP) {
                if (Application.isBatchMode) {
                    Debug.LogWarning("[ECricket] URP not found in batch mode. Packages/manifest.json includes com.unity.render-pipelines.universal; ensure the project imported packages (check CI log).");
                } else {
                    if (EditorUtility.DisplayDialog("ECricket Manager",
                        "Universal Render Pipeline package is required. Install com.unity.render-pipelines.universal now?", "Install", "Skip")) {
                        var req = Client.Add("com.unity.render-pipelines.universal");
                        while (!req.IsCompleted) { }
                        if (req.Status == StatusCode.Success) {
                            AssetDatabase.Refresh();
                        } else {
                            Debug.LogError("URP install failed: " + (req.Error != null ? req.Error.message : "unknown"));
                        }
                    }
                }
            }
            AddSymbol("ECRM_URP");
            ConfigurePlayerSettings();
            CreateUrpAssets();
            CreateShaderKeepers();
            PreloadUrpShaders();
            Debug.Log("[ECricket] SetupHeadless complete (URP assets, Android settings, shader preload).");
        }

        private static void AddSymbol(string symbol) {
            var targets = new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone };
            foreach (var g in targets) {
                string cur = PlayerSettings.GetScriptingDefineSymbolsForGroup(g);
                if (!cur.Split(';').Contains(symbol)) PlayerSettings.SetScriptingDefineSymbolsForGroup(g, string.IsNullOrEmpty(cur) ? symbol : cur + ";" + symbol);
            }
        }

        private static void ConfigurePlayerSettings() {
            PlayerSettings.companyName = "ECricket";
            PlayerSettings.productName = "ECricket Manager";
            PlayerSettings.bundleVersion = GameConfig.Version;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.useCustomKeystore = false;   // debug-signed => directly installable
            // buildAppBundle: API removed in Unity 6; default false => APK, not AAB
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            // Graphics APIs: OpenGLES3 FIRST. Vulkan-first black-screens on many devices (URP + driver combos,
            // especially Android 14+). GLES3 works on every Android 11+ device.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new GraphicsDeviceType[] {
                GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan
            });
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;   // Android 15 (numeric cast = enum-safe)
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Minimal);
            PlayerSettings.runInBackground = false;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets != null && assets.Length > 0) {
                var so = new SerializedObject(assets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null) prop.intValue = 0;
                var il2cppCfg = so.FindProperty("il2CppCompilerConfiguration");
                if (il2cppCfg != null) il2cppCfg.intValue = 1;   // Release — smaller + faster (Debug bloats APK ~10x)
                var dsymLevel = so.FindProperty("debugSymbolLevel");
                if (dsymLevel != null) dsymLevel.intValue = 0;   // None — no embedded symbols
                so.ApplyModifiedProperties();
            }
            Debug.Log("[ECricket] Player settings configured (landscape, IL2CPP, ARM64+ARMv7, min API 24, debug-signed APK).");
        }

        private static void CreateUrpAssets() {
            var urpType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
            if (urpType == null) { Debug.LogWarning("[ECricket] URP not installed; skipping URP asset creation."); return; }
            System.IO.Directory.CreateDirectory("Assets/Data/Resources/ECricket");

            // A URP asset is invalid without a default renderer (ScriptableRendererData).
            // Create one exactly the way URP's own Create menu does: CreateInstance + CreateAsset —
            // the [Reload] attributes then auto-populate the built-in blit/postprocess shaders.
            const string rendererPath = "Assets/Data/Resources/ECricket/ECricket_Renderer.asset";
            var rendererDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
            UnityEngine.Object rendererData = null;
            if (rendererDataType != null) {
                rendererData = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(rendererPath);
                if (rendererData == null) {
                    rendererData = (UnityEngine.Object)ScriptableObject.CreateInstance(rendererDataType);
                    AssetDatabase.CreateAsset(rendererData, rendererPath);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();   // let URP's [Reload] system populate built-in shader refs
                    Debug.Log("[ECricket] Default URP renderer data created at " + rendererPath);
                }
            } else {
                Debug.LogWarning("[ECricket] UniversalRendererData type not found — renderer assignment skipped!");
            }

            string[][] specs = {
                new[] { "ECricketURP_Low.asset", "0.62", "0", "1" },
                new[] { "ECricketURP_Medium.asset", "0.8", "1", "2" },
                new[] { "ECricketURP_High.asset", "1.0", "1", "4" },
                new[] { "ECricketURP_Ultra.asset", "1.15", "2", "4" }
            };
            RenderPipelineAsset first = null;
            foreach (var spec in specs) {
                string path = "Assets/Data/Resources/ECricket/" + spec[0];
                var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(path);
                if (asset == null) {
                    asset = (RenderPipelineAsset)ScriptableObject.CreateInstance(urpType);
                    SetProp(asset, "renderScale", float.Parse(spec[1]));
                    SetProp(asset, "msaaSampleCount", int.Parse(spec[3]));
                    bool shadows = float.Parse(spec[2]) > 0;
                    SetProp(asset, "shadowDistance", shadows ? 120f : 0f);
                    AssetDatabase.CreateAsset(asset, path);
                }
                if (rendererData != null) {
                    var so = new SerializedObject(asset);
                    var list = so.FindProperty("m_RendererDataList");
                    if (list != null && list.arraySize == 0) list.arraySize = 1;
                    if (list != null && list.arraySize > 0) {
                        list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                        var defIdx = so.FindProperty("m_DefaultRendererIndex");
                        if (defIdx != null) defIdx.intValue = 0;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                if (first == null) first = asset;
            }
            AssetDatabase.SaveAssets();
            // Assign at BUILD time so the player build runs URP from the first frame
            if (first != null) {
                var high = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Data/Resources/ECricket/ECricketURP_High.asset");
                if (high == null) high = first;
                try { GraphicsSettings.defaultRenderPipeline = high; }   // Unity 6 preferred API (persists to build)
                catch (Exception e) { Debug.LogWarning("[ECricket] defaultRenderPipeline set failed: " + e.Message); }
                GraphicsSettings.renderPipelineAsset = high;             // legacy path — belt & braces
                QualitySettings.renderPipeline = high;
                Debug.Log("[ECricket] URP default pipeline = " + high.name + " (Resources-based, renderer valid).");
            }
        }

        /// Materials referencing URP shaders — guarantees the shaders ship in the build,
        /// so runtime Shader.Find() succeeds on device (otherwise they get stripped => crashes).
        private static void CreateShaderKeepers() {
            System.IO.Directory.CreateDirectory("Assets/Data/Resources/ECricket");
            var names = new[] {
                "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Particles/Unlit",
                "Sprites/Default", "UI/Default"
            };
            int made = 0;
            foreach (var n in names) {
                var sh = Shader.Find(n);
                if (sh == null) continue;
                string safe = n.Replace(" ", "_").Replace("/", "_");
                string path = "Assets/Data/Resources/ECricket/keep_" + safe + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) continue;
                AssetDatabase.CreateAsset(new Material(sh), path);
                made++;
            }
            if (made > 0) { AssetDatabase.SaveAssets(); Debug.Log("[ECricket] " + made + " shader-keeper materials written to Resources."); }
        }

        /// URP shaders must ship in the build for runtime Shader.Find() to work (procedural materials).
        private static void PreloadUrpShaders() {
            var names = new[] {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Simple Lit",
                "Universal Render Pipeline/Particles/Unlit",
                "Sprites/Default",
                "UI/Default"
            };
            var list = new List<Shader>();
            foreach (var n in names) {
                var s = Shader.Find(n);
                if (s != null) list.Add(s);
                else Debug.LogWarning("[ECricket] Shader not found for preload: " + n);
            }
            if (list.Count > 0) {
                try {
                    var prop = typeof(GraphicsSettings).GetProperty("preloadedShaders");
                    if (prop != null && prop.CanWrite) {
                        var cur = prop.GetValue(null, null) as System.Collections.IEnumerable;
                        var existing = new List<Shader>();
                        if (cur != null) foreach (var o in cur) if (o is Shader sh) existing.Add(sh);
                        foreach (var s in list) if (!existing.Contains(s)) existing.Add(s);
                        prop.SetValue(null, existing.ToArray(), null);
                        Debug.Log("[ECricket] Preloaded " + list.Count + " shaders for runtime Shader.Find().");
                    } else {
                        Debug.LogWarning("[ECricket] preloadedShaders API unavailable on this Unity version — skipped.");
                    }
                } catch (System.Exception e) {
                    Debug.LogWarning("[ECricket] shader preload skipped: " + e.Message);
                }
            }
        }

        private static void SetProp(object obj, string name, object value) {
            var t = obj.GetType();
            var p = t.GetProperty(name);
            if (p != null && p.CanWrite) p.SetValue(obj, value, null);
        }
    }
}
#endif
