using UnityEngine;
using UnityEngine.UI;
using ECricket.Presentation;

namespace ECricket {
    /// Full settings screen: graphics, FPS, sound, commentary, language, ball trail, performance mode, auction budget.
    public class SettingsUI : MonoBehaviour {
        public static void Show() {
            var go = new GameObject("SettingsUI");
            go.AddComponent<SettingsUI>();
        }
        private Canvas _canvas;
        private void Start() {
            var s = SettingsManager.I.Data;
            _canvas = UIFactory.RootCanvas("SettingsCanvas");
            var panel = UIFactory.Panel(_canvas.transform, "p", new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.94f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var title = UIFactory.Label(panel, "t", Localizer.I.T("settings"), 40, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.93f), Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform content;
            UIFactory.ScrollList(panel, "list", new Vector2(0, 0), new Vector2(1, 0.9f), new Vector2(8, 8), new Vector2(-8, -8), out content);
            float y = 0f;
            // graphics quality
            string[] qNames = { Localizer.I.T("quality_low"), Localizer.I.T("quality_med"), Localizer.I.T("quality_high"), Localizer.I.T("quality_ultra") };
            for (int q = 0; q < 4; q++) {
                int qi = q;
                UIFactory.TextButton(content, "q" + q, Localizer.I.T("graphics") + ": " + qNames[q] + (s.graphics == q ? "  ✓" : ""),
                    new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                    () => { s.graphics = qi; SettingsManager.I.ApplyAll(); SettingsManager.I.Save(); Rebuild(); }, UIFactory.PanelLight, 26);
                y += 50f;
            }
            // fps
            int[] fps = { 30, 60, 90, 120 };
            for (int i = 0; i < fps.Length; i++) {
                int fi = i;
                UIFactory.TextButton(content, "fps" + i, Localizer.I.T("fps") + ": " + fps[i] + (s.fpsCap == fps[i] ? "  ✓" : ""),
                    new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                    () => { s.fpsCap = fps[fi]; SettingsManager.I.ApplyAll(); SettingsManager.I.Save(); Rebuild(); }, UIFactory.PanelLight, 26);
                y += 50f;
            }
            UIFactory.BoolToggle(content, "trail", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("ball_trail"), s.ballTrail, v => { s.ballTrail = v; SettingsManager.I.Save(); });
            y += 50f;
            UIFactory.BoolToggle(content, "perf", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("performance_mode"), s.performanceMode, v => { s.performanceMode = v; SettingsManager.I.ApplyAll(); SettingsManager.I.Save(); });
            y += 50f;
            UIFactory.BoolToggle(content, "shake", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("camera") + " Shake", s.cameraShake, v => { s.cameraShake = v; SettingsManager.I.Save(); });
            y += 50f;
            UIFactory.FloatSlider(content, "master", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("master") + " " + Localizer.I.T("volume"), s.masterVolume, 0f, 1f, v => { s.masterVolume = v; SettingsManager.I.ApplyAll(); });
            y += 50f;
            UIFactory.FloatSlider(content, "sfx", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("sfx"), s.sfxVolume, 0f, 1f, v => { s.sfxVolume = v; SettingsManager.I.Save(); });
            y += 50f;
            UIFactory.FloatSlider(content, "crowd", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("crowd"), s.crowdVolume, 0f, 1f, v => { s.crowdVolume = v; SettingsManager.I.Save(); });
            y += 50f;
            UIFactory.FloatSlider(content, "comm", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("commentary") + " " + Localizer.I.T("volume"), s.commentaryVolume, 0f, 1f, v => { s.commentaryVolume = v; SettingsManager.I.Save(); });
            y += 50f;
            // language
            UIFactory.TextButton(content, "lang", Localizer.I.T("language") + ": " + (s.language == "en" ? "English" : "Hinglish") + "  (tap to switch)",
                new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                () => { s.language = s.language == "en" ? "hi" : "en"; SettingsManager.I.Save(); Localizer.I.Load(); Rebuild(); }, UIFactory.PanelLight, 26);
            y += 50f;
            // voices
            UIFactory.BoolToggle(content, "male", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("commentary") + " — Male (EN)", s.maleVoice, v => { s.maleVoice = v; SettingsManager.I.Save(); });
            y += 50f;
            UIFactory.BoolToggle(content, "female", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("commentary") + " — Female (EN)", s.femaleVoice, v => { s.femaleVoice = v; SettingsManager.I.Save(); });
            y += 50f;
            // auction purse (configurable budget)
            UIFactory.FloatSlider(content, "purse", new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                Localizer.I.T("auction_budget") + " (Cr)", s.auctionPurseCrore, 40f, 150f, v => { s.auctionPurseCrore = v; SettingsManager.I.Save(); });
            y += 54f;
            // sim speed
            string[] speeds = { "Slow", "Normal", "Fast" };
            for (int i = 0; i < 3; i++) {
                int si = i;
                UIFactory.TextButton(content, "spd" + i, Localizer.I.T("speed") + ": " + speeds[i] + (s.simSpeed == i ? "  ✓" : ""),
                    new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 46), new Vector2(0, -y),
                    () => { s.simSpeed = si; SettingsManager.I.Save(); Rebuild(); }, UIFactory.PanelLight, 26);
                y += 50f;
            }
            content.sizeDelta = new Vector2(0, y);
            UIFactory.TextButton(panel, "back", Localizer.I.T("back"), new Vector2(0.88f, 0.92f), new Vector2(0.99f, 0.99f), Vector2.zero, Vector2.zero,
                () => { SettingsManager.I.Save(); Destroy(_canvas.gameObject); Destroy(gameObject); }, UIFactory.Accent, 26);
        }
        private void Rebuild() { Destroy(_canvas.gameObject); Start(); }
    }
}
