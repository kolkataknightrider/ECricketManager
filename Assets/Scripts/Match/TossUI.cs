using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ECricket.Presentation;

namespace ECricket {
    /// Toss ceremony UI: call heads/tails, then bat/bowl decision.
    public class TossUI : MonoBehaviour {
        private bool _answered; private bool _callHeads; private string _decision;

        public IEnumerator AskCall(Action<bool> onHeads) {
            var canvas = UIFactory.RootCanvas("TossCanvas");
            var panel = UIFactory.Panel(canvas.transform, "p", new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.72f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var title = UIFactory.Label(panel, "t", Localizer.I.T("toss") + " — " + Localizer.I.T("heads") + " / " + Localizer.I.T("tails") + "?", 36, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.7f), Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.TextButton(panel, "heads", Localizer.I.T("heads"), new Vector2(0.08f, 0.3f), new Vector2(0.5f, 0.62f), Vector2.zero, Vector2.zero,
                () => { _callHeads = true; _answered = true; }, UIFactory.Accent, 34);
            UIFactory.TextButton(panel, "tails", Localizer.I.T("tails"), new Vector2(0.5f, 0.3f), new Vector2(0.92f, 0.62f), Vector2.zero, Vector2.zero,
                () => { _callHeads = false; _answered = true; }, UIFactory.PanelLight, 34);
            yield return new WaitUntil(() => _answered);
            onHeads(_callHeads);
            Destroy(canvas.gameObject);
        }
        public IEnumerator AskDecision(Action<string> onDecision) {
            var canvas = UIFactory.RootCanvas("TossDecision");
            var panel = UIFactory.Panel(canvas.transform, "p", new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.72f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var title = UIFactory.Label(panel, "t", Localizer.I.T("toss") + " — " + Localizer.I.T("bat") + " / " + Localizer.I.T("bowl") + "?", 36, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.7f), Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.TextButton(panel, "bat", Localizer.I.T("bat") + " FIRST", new Vector2(0.08f, 0.3f), new Vector2(0.5f, 0.62f), Vector2.zero, Vector2.zero,
                () => { _decision = "bat"; _answered = true; }, UIFactory.Accent, 34);
            UIFactory.TextButton(panel, "bowl", Localizer.I.T("bowl") + " FIRST", new Vector2(0.5f, 0.3f), new Vector2(0.92f, 0.62f), Vector2.zero, Vector2.zero,
                () => { _decision = "bowl"; _answered = true; }, UIFactory.PanelLight, 34);
            _answered = false;
            yield return new WaitUntil(() => _answered);
            onDecision(_decision);
            Destroy(canvas.gameObject);
        }
    }
}
