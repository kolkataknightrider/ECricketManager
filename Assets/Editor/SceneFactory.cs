#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ECricket.EditorTools {
    /// Generates all five game scenes in code (camera + scene bootstrapper) and wires build settings.
    public static class SceneFactory {
        private static readonly string[] SceneNames = { "MainMenu", "Auction", "Manage", "Season", "Match" };

        [MenuItem("ECricket/2. Build All Scenes", priority = 2)]
        public static void BuildAll() {
            var list = new List<EditorBuildSettingsScene>();
            foreach (var name in SceneNames) {
                string path = "Assets/Scenes/" + name + ".unity";
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("MainCamera");
                var cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
                cam.backgroundColor = new Color(0.03f, 0.05f, 0.09f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                var lightGo = new GameObject("SceneLight");
                var dl = lightGo.AddComponent<Light>();
                dl.type = LightType.Directional; dl.intensity = 1f; dl.shadows = LightShadows.Soft;
                lightGo.transform.rotation = Quaternion.Euler(55f, 35f, 0);
                var bgGo = new GameObject("BootGuard");
                bgGo.AddComponent<ECricket.BootGuard>();   // own GO — duplicates self-destruct safely
                var boot = new GameObject("SceneBoot");
                switch (name) {
                    case "MainMenu": boot.AddComponent<ECricket.MainMenuUI>(); break;
                    case "Auction": boot.AddComponent<ECricket.AuctionUI>(); break;
                    case "Manage": boot.AddComponent<ECricket.ManageUI>(); break;
                    case "Season": boot.AddComponent<ECricket.SeasonUI>(); break;
                    case "Match": boot.AddComponent<ECricket.Match3D>(); break;
                }
                EditorSceneManager.SaveScene(scene, path);
                list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[ECricket] Scenes built & added to build settings: " + string.Join(", ", SceneNames));
        }

        [MenuItem("ECricket/3. Verify Project", priority = 3)]
        public static void Verify() {
            ECricket.EditorTools.DataValidator.RunAll();
        }
    }
}
#endif
