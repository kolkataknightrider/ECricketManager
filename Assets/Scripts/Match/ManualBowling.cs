using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ECricket.Presentation;

namespace ECricket {
    /// Touch UI for manual bowling: delivery type, line/length pad, power/accuracy meter.
    public class ManualBowling : MonoBehaviour {
        private Canvas _canvas;
        private RectTransform _panel;
        private System.Action<BallInput> _onDone;
        private int _deliveryId = 1;
        private int _line = 1, _length = 2;
        private float _meterValue = 0f;
        private bool _meterRunning;
        private float _meterDir = 1f;
        private Slider _sliderCache;
        private Text _meterLabel;
        private Image _meterFill;

        public static ManualBowling Show(System.Action<BallInput> onDone, List<DeliveryDTO> options) {
            var go = new GameObject("ManualBowling");
            var mb = go.AddComponent<ManualBowling>();
            mb.Build(onDone, options);
            return mb;
        }
        private void Build(System.Action<BallInput> onDone, List<DeliveryDTO> options) {
            _onDone = onDone;
            _canvas = UIFactory.RootCanvas("ManualBowlCanvas");
            _panel = UIFactory.Panel(_canvas.transform, "bowlPanel", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.5f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var title = UIFactory.Label(_panel, "t", "YOUR BOWLING — pick delivery, line & length, then tap when the meter hits green", 26, TextAnchor.UpperLeft, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.86f), Vector2.one, new Vector2(14, 6), new Vector2(-8, 0));
            // delivery chips
            var scroll = UIFactory.ScrollList(_panel, "dels", new Vector2(0, 0.52f), Vector2.one, new Vector2(8, 4), new Vector2(-8, -44), out RectTransform content);
            float y = 0f;
            foreach (var d in options) {
                var did = d.id;
                var b = UIFactory.TextButton(content, "d" + d.id, d.name + "  (" + d.speedKphMin + "-" + d.speedKphMax + " kph)",
                    new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 44), new Vector2(0, -y),
                    () => { _deliveryId = did; }, d.id == _deliveryId ? UIFactory.Accent : UIFactory.PanelLight, 24);
                y += 48f;
            }
            content.sizeDelta = new Vector2(0, y);
            // line/length pad
            string[] lines = { "Wide Off", "Off/Stump Line", "Leg Side" };
            string[] lengths = { "Yorker", "Full", "Good", "Short" };
            for (int l = 0; l < lengths.Length; l++) {
                for (int li = 0; li < lines.Length; li++) {
                    var idx = l * 3 + li;
                    var b = UIFactory.TextButton(_panel, "pad" + idx, lengths[l] + " / " + lines[li],
                        new Vector2(0.34f + li * 0.22f, 0.24f + (3 - l) * 0.075f), new Vector2(0.34f + (li + 1) * 0.22f, 0.24f + (3 - l) * 0.075f + 0.07f),
                        Vector2.zero, Vector2.zero,
                        () => { _line = li; _length = l; }, (_line == li && _length == l) ? UIFactory.Accent : UIFactory.PanelLight, 20);
                }
            }
            // power meter
            _meterLabel = UIFactory.Label(_panel, "mlabel", "TAP TO SET POWER", 26, TextAnchor.MiddleCenter, UIFactory.TextC);
            UIFactory.Place(_meterLabel, new Vector2(0.02f, 0.1f), new Vector2(0.32f, 0.2f), Vector2.zero, Vector2.zero);
            var meterBg = UIFactory.Panel(_panel, "meterBg", new Vector2(0.02f, 0.02f), new Vector2(0.32f, 0.1f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.5f));
            _meterFill = UIFactory.Panel(meterBg, "meterFill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Color.green);
            _meterFill.anchorMin = Vector2.zero;
            var goBtn = UIFactory.TextButton(_panel, "go", "BOWL", new Vector2(0.8f, 0.02f), new Vector2(0.98f, 0.2f), Vector2.zero, Vector2.zero, () => Confirm(), Color.green, 34);
            _meterRunning = true;
        }
        private void Update() {
            if (!_meterRunning) return;
            _meterValue += _meterDir * Time.deltaTime * 1.6f;
            if (_meterValue >= 1f) { _meterValue = 1f; _meterDir = -1f; }
            if (_meterValue <= 0f) { _meterValue = 0f; _meterDir = 1f; }
            if (_meterFill != null) {
                _meterFill.anchorMax = new Vector2(_meterValue, 1f);
                _meterFill.GetComponent<Image>().color = Color.Lerp(Color.red, Color.green, _meterValue);
            }
            // tap anywhere on the panel to lock meter
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began) LockMeter();
            else if (Input.GetMouseButtonDown(0)) LockMeter();
        }
        private bool _locked;
        private void LockMeter() {
            if (_locked) return;
            _locked = true; _meterRunning = false;
            if (_meterLabel != null) _meterLabel.text = "POWER " + Mathf.RoundToInt(_meterValue * 100) + "%";
        }
        private void Confirm() {
            if (!_locked) LockMeter();
            var input = new BallInput {
                manualBowl = true, manualBat = false,
                deliveryId = _deliveryId,
                bowlQuality = Mathf.Clamp(0.35f + _meterValue * 0.65f, 0f, 1f),
                lineIndex = _line, lengthIndex = _length
            };
            Destroy(_canvas.gameObject);
            Destroy(gameObject);
            if (_onDone != null) _onDone(input);
        }
    }
}
