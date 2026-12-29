using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ECricket.Presentation;

namespace ECricket {
    /// Touch UI for manual batting: choose zone + shot variant before the ball, tap for timing.
    public class ManualBatting : MonoBehaviour {
        private Canvas _canvas;
        private RectTransform _panel;
        private System.Action<BallInput> _onDone;
        private int _zone = 0;                 // index into 8 zones
        private int _variant = 1;              // placed/normal/max
        private ShotDTO _baseShot;
        private float _meterValue, _meterDir = 1f;
        private bool _timingPhase, _locked;
        private Text _status;
        private Image _meterFill;
        private Dictionary<int, ShotDTO> _zoneShots;

        private static readonly string[] ZoneNames = { "Straight", "Cover (Off)", "Extra Cover", "Mid-wicket", "Deep Mid-wicket", "Square Leg", "Fine Leg", "Point" };

        public static ManualBatting Show(System.Action<BallInput> onDone, float aggressionHint) {
            var go = new GameObject("ManualBatting");
            var mb = go.AddComponent<ManualBatting>();
            mb.Build(onDone);
            return mb;
        }
        private void Build(System.Action<BallInput> onDone) {
            _onDone = onDone;
            _canvas = UIFactory.RootCanvas("ManualBatCanvas");
            _panel = UIFactory.Panel(_canvas.transform, "batPanel", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.42f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            _status = UIFactory.Label(_panel, "st", Localizer.I.T("shot") + " — " + Localizer.I.T("timing"), 26, TextAnchor.UpperLeft, UIFactory.Accent);
            UIFactory.Place(_status, new Vector2(0, 0.85f), Vector2.one, new Vector2(14, 6), new Vector2(-8, 0));
            // 8 zone buttons
            for (int i = 0; i < ZoneNames.Length; i++) {
                int zi = i;
                var b = UIFactory.TextButton(_panel, "z" + i, ZoneNames[i],
                    new Vector2(0.03f + (i % 4) * 0.235f, 0.62f + (i / 4) * 0.115f),
                    new Vector2(0.03f + (i % 4) * 0.235f + 0.225f, 0.62f + (i / 4) * 0.115f + 0.105f),
                    Vector2.zero, Vector2.zero,
                    () => { _zone = zi; UpdateZoneTint(); }, i == _zone ? UIFactory.Accent : UIFactory.PanelLight, 20);
            }
            // variant buttons
            string[] variants = { "Placed", "Normal", "Max" };
            for (int v = 0; v < 3; v++) {
                int vi = v;
                UIFactory.TextButton(_panel, "v" + v, variants[v],
                    new Vector2(0.03f + v * 0.16f, 0.48f), new Vector2(0.03f + v * 0.16f + 0.15f, 0.6f),
                    Vector2.zero, Vector2.zero, () => { _variant = vi; }, v == _variant ? UIFactory.Accent : UIFactory.PanelLight, 22);
            }
            var loftLabel = UIFactory.Label(_panel, "zonehint", "Tap a zone + variant. The timing bar starts when the ball is released — tap anywhere to play the shot!", 22, TextAnchor.MiddleLeft, UIFactory.Dim);
            UIFactory.Place(loftLabel, new Vector2(0.5f, 0.5f), Vector2.one, new Vector2(6, 0), new Vector2(-8, 0));
            // timing meter
            var meterBg = UIFactory.Panel(_panel, "meterBg", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.13f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.55f));
            _meterFill = UIFactory.Panel(meterBg, "fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Color.green);
            _meterFill.anchorMin = Vector2.zero;
        }
        private void UpdateZoneTint() { /* tint handled on rebuild of buttons; minimal */ }

        /// Called by Match3D when the ball is released — starts the timing meter.
        public void BeginTiming() { _timingPhase = true; _meterValue = 0f; _meterDir = 1f; _locked = false; }
        private void Update() {
            if (_timingPhase && !_locked) {
                _meterValue += _meterDir * Time.deltaTime * 2.2f;
                if (_meterValue >= 1f) { _meterValue = 1f; _meterDir = -1f; }
                if (_meterValue <= 0f) { _meterValue = 0f; _meterDir = 1f; }
                if (_meterFill != null) {
                    _meterFill.anchorMax = new Vector2(_meterValue, 1f);
                    _meterFill.GetComponent<Image>().color = _meterValue > 0.72f ? Color.green : (_meterValue > 0.45f ? Color.yellow : Color.red);
                }
                bool tap = (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began) || Input.GetMouseButtonDown(0);
                if (tap) {
                    _locked = true; _timingPhase = false;
                    // map meter to timing quality: peak near the sweet spot (0.78)
                    float q = 1f - Mathf.Abs(_meterValue - 0.78f) * 2.6f;
                    Submit(Mathf.Clamp(q, 0.05f, 1f));
                }
            }
        }
        private void Submit(float timing) {
            var input = new BallInput {
                manualBat = true, manualBowl = false,
                shotId = ZoneToShotId(_zone),
                shotVariant = _variant,
                batTiming = timing
            };
            Destroy(_canvas.gameObject);
            Destroy(gameObject);
            if (_onDone != null) _onDone(input);
        }
        private static int ZoneToShotId(int zone) {
            // sensible default shot per zone (ids from shots.json ordering)
            switch (zone) {
                case 0: return 7;    // Straight Drive
                case 1: return 8;    // Cover Drive
                case 2: return 9;    // Extra Cover Drive
                case 3: return 44;   // Flick (Mid-wicket)
                case 4: return 27;   // Pull to Deep Mid-wicket
                case 5: return 34;   // Sweep (Square Leg)
                case 6: return 48;   // Fine Glance
                case 7: return 18;   // Square Cut
                default: return 7;
            }
        }
    }
}
