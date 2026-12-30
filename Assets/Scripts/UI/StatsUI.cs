using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// Statistics centre: season leaderboards, career top-10 and the reigning champion.
    /// Overlay screen — sits on top of the menu, Back returns to it.
    public class StatsUI : MonoBehaviour {
        public static void Show() {
            var go = new GameObject("StatsUI");
            go.AddComponent<StatsUI>();
        }

        private Canvas _canvas;

        private void Start() {
            _canvas = UIFactory.RootCanvas("StatsCanvas");
            var shade = UIFactory.PanelBox(_canvas.transform, "shade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.05f, 0.78f));
            var panel = UIFactory.PanelBox(_canvas.transform, "p", new Vector2(0.05f, 0.07f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero, UIFactory.Panel);

            var title = UIFactory.Label(panel, "t", "STATISTICS CENTRE", 40, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.9f), Vector2.one, Vector2.zero, Vector2.zero);
            var champ = UIFactory.Label(panel, "ch", "REIGNING CHAMPION  ·  RCB  ·  beat GT in the IPL 2026 Final  ·  Kohli 75* (POTM)", 22, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(champ, new Vector2(0, 0.845f), Vector2.one, Vector2.zero, Vector2.zero);

            var players = GameDatabase.I.players;
            if (players == null) players = new List<PlayerData>();

            RectTransform runC, wktC, careerC;
            BuildColumn(panel, "runs", new Vector2(0.015f, 0.02f), new Vector2(0.335f, 0.83f), "MOST SEASON RUNS", out runC);
            BuildColumn(panel, "wkts", new Vector2(0.345f, 0.02f), new Vector2(0.665f, 0.83f), "MOST SEASON WICKETS", out wktC);
            BuildColumn(panel, "career", new Vector2(0.675f, 0.02f), new Vector2(0.985f, 0.83f), "CAREER RUN SCORERS", out careerC);

            FillRuns(runC, players);
            FillWickets(wktC, players);
            FillCareer(careerC, players);

            UIFactory.TextButton(panel, "back", Localizer.I.T("back"), new Vector2(0.88f, 0.915f), new Vector2(0.99f, 0.985f), Vector2.zero, Vector2.zero,
                () => { Destroy(_canvas.gameObject); Destroy(gameObject); }, UIFactory.Accent, 26);
        }

        private static void BuildColumn(Transform parent, string name, Vector2 aMin, Vector2 aMax, string header, out RectTransform content) {
            var col = UIFactory.PanelBox(parent, name, aMin, aMax, Vector2.zero, Vector2.zero, new Color(0.05f, 0.07f, 0.12f, 0.9f));
            var h = UIFactory.Label(col.transform, "h", header, 24, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(h, new Vector2(0, 0.93f), Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.ScrollList(col, "list", new Vector2(0, 0), new Vector2(1, 0.92f), new Vector2(6, 6), new Vector2(-6, -6), out content);
        }

        private static void Row(RectTransform content, string name, int rank, string line1, string line2, float y, Color chip) {
            var row = UIFactory.PanelBox(content, name, new Vector2(0, 1), Vector2.one, new Vector2(0, -y - 58), new Vector2(0, -y), new Color(1, 1, 1, 0.05f));
            var r = UIFactory.Label(row.transform, "rk", "#" + rank, 26, TextAnchor.MiddleCenter, UIFactory.Accent);
            var rrt = r.rectTransform; rrt.anchorMin = new Vector2(0, 0); rrt.anchorMax = new Vector2(0.12f, 1); rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            var chipGo = UIFactory.PanelBox(row.transform, "chip", new Vector2(0.14f, 0.22f), new Vector2(0.215f, 0.78f), Vector2.zero, Vector2.zero, chip);
            var l1 = UIFactory.Label(row.transform, "l1", line1, 22, TextAnchor.MiddleLeft, Color.white);
            var lrt = l1.rectTransform; lrt.anchorMin = new Vector2(0.23f, 0.44f); lrt.anchorMax = Vector2.one; lrt.offsetMin = new Vector2(4, 0); lrt.offsetMax = new Vector2(-6, 0);
            var l2 = UIFactory.Label(row.transform, "l2", line2, 18, TextAnchor.MiddleLeft, UIFactory.Dim);
            var l2rt = l2.rectTransform; l2rt.anchorMin = new Vector2(0.23f, 0); l2rt.anchorMax = Vector2.one; l2rt.offsetMin = new Vector2(4, 0); l2rt.offsetMax = new Vector2(-6, 0);
        }

        private static Color ChipOf(PlayerData p) {
            var t = GameDatabase.I.Team(p.team);
            return t != null ? PlayerAvatar.Hex(t.color) : new Color(0.2f, 0.25f, 0.35f);
        }

        private void FillRuns(RectTransform content, List<PlayerData> players) {
            var sorted = new List<PlayerData>(players);
            sorted.Sort((a, b) => b.seasonRuns.CompareTo(a.seasonRuns));
            float y = 0f; int rank = 0;
            foreach (var p in sorted.GetRange(0, Math.Min(10, sorted.Count))) {
                if (p.seasonRuns <= 0) break;
                rank++;
                Row(content, "r" + p.id, rank, p.name + "  ·  " + p.team, p.seasonRuns + " runs  in  " + p.seasonInnings + " inn", y, ChipOf(p));
                y += 62f;
            }
            content.sizeDelta = new Vector2(0, Math.Max(y, 10f));
        }

        private void FillWickets(RectTransform content, List<PlayerData> players) {
            var sorted = new List<PlayerData>(players);
            sorted.Sort((a, b) => b.seasonWickets.CompareTo(a.seasonWickets));
            float y = 0f; int rank = 0;
            foreach (var p in sorted.GetRange(0, Math.Min(10, sorted.Count))) {
                if (p.seasonWickets <= 0) break;
                rank++;
                Row(content, "w" + p.id, rank, p.name + "  ·  " + p.team, p.seasonWickets + " wkts  ·  econ " + Econ(p), y, ChipOf(p));
                y += 62f;
            }
            content.sizeDelta = new Vector2(0, Math.Max(y, 10f));
        }

        private void FillCareer(RectTransform content, List<PlayerData> players) {
            var sorted = new List<PlayerData>(players);
            sorted.Sort((a, b) => CareerRuns(b).CompareTo(CareerRuns(a)));
            float y = 0f; int rank = 0;
            foreach (var p in sorted.GetRange(0, Math.Min(10, sorted.Count))) {
                if (CareerRuns(p) <= 0) break;
                rank++;
                Row(content, "c" + p.id, rank, p.name + "  ·  " + p.team, CareerRuns(p) + " career runs  ·  SR " + Sr(p), y, ChipOf(p));
                y += 62f;
            }
            content.sizeDelta = new Vector2(0, Math.Max(y, 10f));
        }

        private static int CareerRuns(PlayerData p) { return p.stats != null ? p.stats.runs : 0; }
        private static string Econ(PlayerData p) { return p.stats != null ? p.stats.econ.ToString("0.0") : "—"; }
        private static string Sr(PlayerData p) { return p.stats != null ? p.stats.sr.ToString("0.0") : "—"; }
    }
}
