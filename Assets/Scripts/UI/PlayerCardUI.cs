using UnityEngine;
using UnityEngine.UI;
using ECricket.Presentation;

namespace ECricket {
    /// Full player profile overlay: photo slot (licensed art drop-in), bio, styles, real career stats, form/fitness.
    public class PlayerCardUI : MonoBehaviour {
        public static void Show(PlayerData p, System.Action onClosed, System.Action<PlayerData> onAction = null, string actionLabel = null) {
            var go = new GameObject("PlayerCard");
            var ui = go.AddComponent<PlayerCardUI>();
            ui.Build(p, onClosed, onAction, actionLabel);
        }
        private void Build(PlayerData p, System.Action onClosed, System.Action<PlayerData> onAction, string actionLabel) {
            var canvas = UIFactory.RootCanvas("PlayerCardCanvas");
            var panel = UIFactory.Panel(canvas.transform, "p", new Vector2(0.16f, 0.1f), new Vector2(0.84f, 0.92f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            // Photo slot: optional licensed image (Assets/Art/Players/{id}.png) else initial monogram
            Sprite photo = null;
            try {
                var tex = Resources.Load<Texture2D>("PlayerPhotos/" + p.id);
                if (tex != null) photo = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f);
            } catch { }
            var photoPanel = UIFactory.Panel(panel, "photo", new Vector2(0.02f, 0.55f), new Vector2(0.24f, 0.92f), Vector2.zero, Vector2.zero, UIFactory.PanelLight);
            if (photo != null) {
                var imgGo = new GameObject("img", typeof(Image));
                var img = imgGo.GetComponent<Image>();
                img.sprite = photo;
                img.preserveAspect = true;
                img.rectTransform.SetParent(photoPanel, false);
                img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = Vector2.one;
                img.rectTransform.offsetMin = new Vector2(4, 4); img.rectTransform.offsetMax = new Vector2(-4, -4);
            } else {
                var mono = UIFactory.Label(photoPanel, "mono", p.name.Length > 0 ? p.name.Substring(0, 1) : "?", 72, TextAnchor.MiddleCenter, UIFactory.Dim);
                UIFactory.Place(mono, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var hint = UIFactory.Label(photoPanel, "hint", "licensed\nphoto slot", 16, TextAnchor.LowerCenter, new Color(0.4f, 0.42f, 0.48f));
                UIFactory.Place(hint, Vector2.zero, new Vector2(1, 0.3f), Vector2.zero, Vector2.zero);
            }
            var nameL = UIFactory.Label(panel, "n", p.name, 44, TextAnchor.MiddleLeft, UIFactory.Accent);
            UIFactory.Place(nameL, new Vector2(0.27f, 0.82f), new Vector2(0.9f, 0.94f), Vector2.zero, Vector2.zero);
            var team = GameDatabase.I.Team(p.team);
            var bio = UIFactory.Label(panel, "b",
                (team != null ? team.name : "Free Agent") + "  ·  " + Localizer.I.T("age") + " " + p.age + "  ·  " + p.country + (p.overseas ? "  (" + Localizer.I.T("overseas") + ")" : "") +
                "\n" + Localizer.I.T("bat") + ": " + p.BatStyleDisplay + "   " + Localizer.I.T("bowl") + ": " + p.BowlStyleDisplay +
                "\n" + Localizer.I.T("role") + ": " + p.roleStr + (p.keeper ? " (WK)" : ""), 26, TextAnchor.UpperLeft);
            UIFactory.Place(bio, new Vector2(0.27f, 0.55f), new Vector2(0.99f, 0.82f), Vector2.zero, Vector2.zero);

            var stats = UIFactory.Label(panel, "st",
                Localizer.I.T("career_stats") + ":  " + p.StatsLine +
                (p.stats != null && p.stats.wkts > 0 && p.stats.runs > 0
                    ? "\n" + Localizer.I.T("runs") + " " + p.stats.runs + " · " + Localizer.I.T("avg") + " " + p.stats.avg.ToString("0.0") + " · " + Localizer.I.T("sr") + " " + p.stats.sr.ToString("0.0") +
                      "\n" + Localizer.I.T("wickets") + " " + p.stats.wkts + " · " + Localizer.I.T("econ") + " " + p.stats.econ.ToString("0.00")
                    : ""),
                26, TextAnchor.UpperLeft);
            UIFactory.Place(stats, new Vector2(0.03f, 0.28f), new Vector2(0.55f, 0.5f), Vector2.zero, Vector2.zero);

            var live = UIFactory.Label(panel, "lv",
                Localizer.I.T("form") + " " + p.form.ToString("0") + "   " + Localizer.I.T("fitness") + " " + p.fitness.ToString("0") +
                (p.injuredForMatches > 0 ? "\n" + Localizer.I.T("injured") + " (" + p.injuredForMatches + ")" : "   " + Localizer.I.T("available")) +
                "\n" + Localizer.I.T("scouts_note") + ": " + p.scout + "/5    " + Localizer.I.T("price") + ": " + (p.priceCr > 0f ? ContractManager.Cr(p.priceCr) : "—") +
                (p.seasonRuns + p.seasonWickets > 0 ? "\n" + Localizer.I.T("season_year") + " " + GameManager.I.Season.year + ": " + p.seasonRuns + " runs, " + p.seasonWickets + " wkts" : ""),
                26, TextAnchor.UpperLeft);
            UIFactory.Place(live, new Vector2(0.03f, 0.08f), new Vector2(0.7f, 0.28f), Vector2.zero, Vector2.zero);
            var close = UIFactory.TextButton(panel, "x", "X", new Vector2(0.94f, 0.92f), new Vector2(0.995f, 0.995f), Vector2.zero, Vector2.zero,
                () => { Destroy(canvas.gameObject); if (onClosed != null) onClosed(); }, UIFactory.Accent, 26);
            if (onAction != null && actionLabel != null) {
                UIFactory.TextButton(panel, "act", actionLabel, new Vector2(0.72f, 0.1f), new Vector2(0.97f, 0.24f), Vector2.zero, Vector2.zero,
                    () => { onAction(p); Destroy(canvas.gameObject); }, UIFactory.Accent, 26);
            }
        }
    }
}
