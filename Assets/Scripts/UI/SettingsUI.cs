using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// Settings centre: three fixed columns (Graphics / Audio / Gameplay), no overlap,
    /// every option functional and persisted via SettingsManager. Save button confirms.
    public class SettingsUI : MonoBehaviour {
        public static void Show() {
            var go = new GameObject("SettingsUI");
            go.AddComponent<SettingsUI>();
        }
        private Canvas _canvas;
        private Text _saved;
        private float _gY, _aY, _pY;

        private void Start() {
            var s = SettingsManager.I.Data;
            _canvas = UIFactory.RootCanvas("SettingsCanvas");
            var shade = UIFactory.PanelBox(_canvas.transform, "shade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.05f, 0.8f));
            var panel = UIFactory.PanelBox(_canvas.transform, "p", new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.96f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var title = UIFactory.Label(panel, "t", "SETTINGS", 40, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.905f), Vector2.one, Vector2.zero, Vector2.zero);
            var hint = UIFactory.Label(panel, "h", "Every option applies instantly and is saved", 20, TextAnchor.MiddleCenter, UIFactory.Dim);
            UIFactory.Place(hint, new Vector2(0, 0.855f), Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform gc, au, gp;
            BuildColumn(panel, "graphics", new Vector2(0.012f, 0.10f), new Vector2(0.332f, 0.845f), "GRAPHICS", out gc);
            BuildColumn(panel, "audio", new Vector2(0.342f, 0.10f), new Vector2(0.662f, 0.845f), "AUDIO", out au);
            BuildColumn(panel, "gameplay", new Vector2(0.672f, 0.10f), new Vector2(0.988f, 0.845f), "GAMEPLAY", out gp);

            // ---------------- GRAPHICS ----------------
            _gY = 0f;
            string[] qNames = { "Low", "Medium", "High", "Ultra" };
            for (int q = 0; q < 4; q++) {
                int qi = q;
                _gY = OptRow(gc, "q" + q, "Graphics Quality", qNames[q], s.graphics == qi, _gY, () => { s.graphics = qi; SettingsManager.I.ApplyAll(); SettingsManager.I.Save(); Rebuild(); });
            }
            int[] fps = { 30, 60, 90, 120 };
            for (int i = 0; i < fps.Length; i++) {
                int fi = i;
                _gY = OptRow(gc, "fps" + i, "Frame Rate", fps[fi] + " fps", s.fpsCap == fps[fi], _gY, () => { s.fpsCap = fps[fi]; SettingsManager.I.ApplyAll(); SettingsManager.I.Save(); Rebuild(); });
            }
            string[] cq = { "Low", "Medium", "High" };
            for (int i = 0; i < 3; i++) {
                int ci = i;
                _gY = OptRow(gc, "cq" + i, "Crowd Quality", cq[ci], s.crowdQuality == ci, _gY, () => { s.crowdQuality = ci; SettingsManager.I.Save(); Rebuild(); });
            }
            _gY = ToggleRow(gc, "perf", "Performance Mode", s.performanceMode, _gY, v => { s.performanceMode = v; SettingsManager.I.ApplyAll(); SettingsManager.I.Save(); });

            // ---------------- AUDIO ----------------
            _aY = 0f;
            _aY = SliderRow(au, "master", "Master Volume", s.masterVolume, _aY, v => { s.masterVolume = v; SettingsManager.I.ApplyAll(); });
            _aY = SliderRow(au, "sfx", "SFX Volume", s.sfxVolume, _aY, v => { s.sfxVolume = v; SettingsManager.I.Save(); });
            _aY = SliderRow(au, "crowd", "Crowd Volume", s.crowdVolume, _aY, v => { s.crowdVolume = v; SettingsManager.I.Save(); });
            _aY = SliderRow(au, "comm", "Commentary Volume", s.commentaryVolume, _aY, v => { s.commentaryVolume = v; SettingsManager.I.Save(); });
            _aY = ToggleRow(au, "male", "Commentator — Male (EN)", s.maleVoice, _aY, v => { s.maleVoice = v; SettingsManager.I.Save(); });
            _aY = ToggleRow(au, "female", "Commentator — Female (EN)", s.femaleVoice, _aY, v => { s.femaleVoice = v; SettingsManager.I.Save(); });

            // ---------------- GAMEPLAY ----------------
            _pY = 0f;
            _pY = OptRow(gp, "lang", "Language", s.language == "en" ? "English" : "Hinglish", true, _pY,
                () => { s.language = s.language == "en" ? "hi" : "en"; SettingsManager.I.Save(); Localizer.I.Load(); Rebuild(); });
            _pY = ToggleRow(gp, "trail", "White Ball Trail", s.ballTrail, _pY, v => { s.ballTrail = v; SettingsManager.I.Save(); });
            _pY = ToggleRow(gp, "shake", "Camera Shake", s.cameraShake, _pY, v => { s.cameraShake = v; SettingsManager.I.Save(); });
            string[] speeds = { "Slow", "Normal", "Fast" };
            for (int i = 0; i < 3; i++) {
                int si = i;
                _pY = OptRow(gp, "spd" + i, "Sim Speed", speeds[si], s.simSpeed == si, _pY, () => { s.simSpeed = si; SettingsManager.I.Save(); Rebuild(); });
            }
            _pY = SliderRow(gp, "purse", "Auction Budget Cr", s.auctionPurseCrore, _pY, v => { s.auctionPurseCrore = v; SettingsManager.I.Save(); });

            gc.sizeDelta = new Vector2(0, Mathf.Max(_gY, 10f));
            au.sizeDelta = new Vector2(0, Mathf.Max(_aY, 10f));
            gp.sizeDelta = new Vector2(0, Mathf.Max(_pY, 10f));

            // save button + confirmation label
            UIFactory.TextButton(panel, "save", "SAVE SETTINGS", new Vector2(0.35f, 0.012f), new Vector2(0.65f, 0.085f), Vector2.zero, Vector2.zero,
                () => { SettingsManager.I.Save(); if (_saved != null) _saved.text = "Saved!"; }, UIFactory.Accent, 30);
            _saved = UIFactory.Label(panel, "saved", "", 26, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(_saved, new Vector2(0.33f, 0.0f), new Vector2(0.67f, 0.01f), Vector2.zero, Vector2.zero);
            UIFactory.TextButton(panel, "back", Localizer.I.T("back"), new Vector2(0.89f, 0.875f), new Vector2(0.99f, 0.95f), Vector2.zero, Vector2.zero,
                () => { SettingsManager.I.Save(); Destroy(_canvas.gameObject); Destroy(gameObject); }, UIFactory.PanelLight, 26);
        }

        private static void BuildColumn(Transform parent, string name, Vector2 aMin, Vector2 aMax, string header, out RectTransform content) {
            var col = UIFactory.PanelBox(parent, name, aMin, aMax, Vector2.zero, Vector2.zero, new Color(0.05f, 0.07f, 0.12f, 0.92f));
            var h = UIFactory.Label(col.transform, "h", header, 26, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(h, new Vector2(0, 0.94f), Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.PanelBox(col.transform, "hl", new Vector2(0.02f, 0.935f), new Vector2(0.98f, 0.94f), Vector2.zero, Vector2.zero, UIFactory.Accent);
            UIFactory.ScrollList(col, "list", new Vector2(0, 0), new Vector2(1, 0.93f), new Vector2(6, 6), new Vector2(-6, -6), out content);
        }

        /// Option row: label left, current value right (✓ marks the active one). Returns new y.
        private static float OptRow(RectTransform content, string name, string label, string value, bool highlight, float y, System.Action onClick) {
            var row = UIFactory.TextButton(content, name, "",
                new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 50), new Vector2(0, -y), onClick,
                highlight ? new Color(0.17f, 0.21f, 0.32f, 0.95f) : new Color(0.10f, 0.13f, 0.20f, 0.95f), 24);
            var lt = UIFactory.Label(row.transform, "lbl", label, 23, TextAnchor.MiddleLeft, Color.white);
            var lrt = lt.rectTransform; lrt.anchorMin = new Vector2(0.03f, 0); lrt.anchorMax = new Vector2(0.60f, 1); lrt.offsetMin = Vector2.zero; lrt.offsetMax = new Vector2(-4, 0);
            lt.raycastTarget = false;
            var vt = UIFactory.Label(row.transform, "val", (highlight ? "* " : "") + value, 23, TextAnchor.MiddleRight, highlight ? UIFactory.Accent : UIFactory.Dim);
            var vrt = vt.rectTransform; vrt.anchorMin = new Vector2(0.60f, 0); vrt.anchorMax = new Vector2(0.97f, 1); vrt.offsetMin = Vector2.zero; vrt.offsetMax = new Vector2(-4, 0);
            vt.raycastTarget = false;
            return y + 54f;
        }

        private static float ToggleRow(RectTransform content, string name, string label, bool value, float y, System.Action<bool> on) {
            var row = UIFactory.PanelBox(content, name, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 50), new Vector2(0, -y), new Color(0.10f, 0.13f, 0.20f, 0.95f));
            var lt = UIFactory.Label(row.transform, "lbl", label, 22, TextAnchor.MiddleLeft, Color.white);
            var lrt = lt.rectTransform; lrt.anchorMin = new Vector2(0.03f, 0); lrt.anchorMax = new Vector2(0.74f, 1); lrt.offsetMin = Vector2.zero; lrt.offsetMax = new Vector2(-4, 0);
            UIFactory.BoolToggle(row.transform, "tg", new Vector2(0.77f, 0.14f), new Vector2(0.99f, 0.86f), Vector2.zero, Vector2.zero, "", value, on);
            return y + 54f;
        }

        private static float SliderRow(RectTransform content, string name, string label, float value, float y, System.Action<float> on) {
            var row = UIFactory.PanelBox(content, name, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 50), new Vector2(0, -y), new Color(0.10f, 0.13f, 0.20f, 0.95f));
            UIFactory.FloatSlider(row.transform, "sl", new Vector2(0.01f, 0.04f), new Vector2(0.99f, 0.96f), Vector2.zero, Vector2.zero, label, value, 0f, 1f, on);
            return y + 54f;
        }

        private void Rebuild() {
            Destroy(_canvas.gameObject);
            Start();
        }
    }
}
