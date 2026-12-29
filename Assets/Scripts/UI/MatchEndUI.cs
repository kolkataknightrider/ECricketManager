using UnityEngine;
using UnityEngine.UI;
using ECricket.Presentation;

namespace ECricket {
    /// Result screen: score, margin, POTM; routes back to Season.
    public class MatchEndUI : MonoBehaviour {
        public static void Show(MatchEngine eng, System.Action onContinue) {
            var go = new GameObject("MatchEndUI");
            var ui = go.AddComponent<MatchEndUI>();
            ui.Build(eng, onContinue);
        }
        private void Build(MatchEngine eng, System.Action onContinue) {
            var canvas = UIFactory.RootCanvas("EndCanvas");
            var panel = UIFactory.Panel(canvas.transform, "p", new Vector2(0.22f, 0.18f), new Vector2(0.78f, 0.85f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var db = GameDatabase.I;
            var t = db.Team(eng.Config.home); var t2 = db.Team(eng.Config.away);
            var title = UIFactory.Label(panel, "t", Localizer.I.T("match_result"), 40, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.85f), Vector2.one, Vector2.zero, Vector2.zero);
            var score = UIFactory.Label(panel, "s",
                (t != null ? t.name : eng.Config.home) + "  " + eng.Innings[0].runs + "/" + eng.Innings[0].wickets + " (" + (eng.Innings[0].balls / 6) + " ov)\n" +
                (t2 != null ? t2.name : eng.Config.away) + "  " + eng.Innings[1].runs + "/" + eng.Innings[1].wickets + " (" + (eng.Innings[1].balls / 6) + " ov)", 34, TextAnchor.MiddleCenter);
            UIFactory.Place(score, new Vector2(0, 0.55f), Vector2.one, new Vector2(10, -40), new Vector2(-10, 0));
            var result = eng.Result;
            string winLine;
            if (!string.IsNullOrEmpty(result.summary)) winLine = result.summary;
            else winLine = "—";
            var line = UIFactory.Label(panel, "r", winLine, 34, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(line, new Vector2(0, 0.38f), new Vector2(1, 0.55f), Vector2.zero, Vector2.zero);
            var potmP = db.Player(result.potmPlayerId);
            var potm = UIFactory.Label(panel, "potm", Localizer.I.T("potm") + ": " + (potmP != null ? potmP.name : "—"), 28, TextAnchor.MiddleCenter, UIFactory.Dim);
            UIFactory.Place(potm, new Vector2(0, 0.28f), new Vector2(1, 0.38f), Vector2.zero, Vector2.zero);
            UIFactory.TextButton(panel, "cont", Localizer.I.T("continue_game"), new Vector2(0.3f, 0.06f), new Vector2(0.7f, 0.2f), Vector2.zero, Vector2.zero, () => {
                if (onContinue != null) onContinue();
            }, UIFactory.Accent, 32);
        }
    }
}
