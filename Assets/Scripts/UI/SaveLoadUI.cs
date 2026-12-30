using System;
using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// Save & Load centre: autosave slot + 2 manual slots. Save/Load are fully functional.
    public class SaveLoadUI : MonoBehaviour {
        public static void Show() {
            var go = new GameObject("SaveLoadUI");
            go.AddComponent<SaveLoadUI>();
        }

        private Canvas _canvas;
        private Text _s0, _s1, _s2;

        private void Start() {
            _canvas = UIFactory.RootCanvas("SaveLoadCanvas");
            var shade = UIFactory.PanelBox(_canvas.transform, "shade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.05f, 0.78f));
            var panel = UIFactory.PanelBox(_canvas.transform, "p", new Vector2(0.22f, 0.12f), new Vector2(0.78f, 0.9f), Vector2.zero, Vector2.zero, UIFactory.Panel);
            var title = UIFactory.Label(panel, "t", "SAVE & LOAD", 40, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(title, new Vector2(0, 0.9f), Vector2.one, Vector2.zero, Vector2.zero);
            var sub = UIFactory.Label(panel, "s", GameManager.I.Season != null
                ? ("Career active: " + GameDatabase.I.Team(GameManager.I.UserTeamId).name + " — Season " + GameManager.I.Season.year)
                : "No career loaded — start or continue a career first", 22, TextAnchor.MiddleCenter, UIFactory.Dim);
            UIFactory.Place(sub, new Vector2(0, 0.83f), Vector2.one, Vector2.zero, Vector2.zero);

            // slot 0 = autosave
            var row0 = UIFactory.PanelBox(panel.transform, "slot0", new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.8f), Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0.05f));
            _s0 = UIFactory.Label(row0.transform, "info", SlotText(0, true), 24, TextAnchor.MiddleLeft);
            UIFactory.Place(_s0, new Vector2(0.03f, 0), new Vector2(0.62f, 1), new Vector2(8, 0), Vector2.zero);
            UIFactory.TextButton(row0.transform, "load0", "LOAD", new Vector2(0.72f, 0.2f), new Vector2(0.87f, 0.8f), Vector2.zero, Vector2.zero,
                () => LoadSlot(0), UIFactory.Accent, 24);
            UIFactory.TextButton(row0.transform, "save0", "SAVE", new Vector2(0.88f, 0.2f), new Vector2(0.98f, 0.8f), Vector2.zero, Vector2.zero,
                () => SaveSlot(0), UIFactory.PanelLight, 24);

            for (int i = 1; i < SaveSystem.Slots; i++) {
                int slot = i;
                float yTop = 0.62f - slot * 0.21f;
                var row = UIFactory.PanelBox(panel.transform, "slot" + slot, new Vector2(0.04f, yTop - 0.17f), new Vector2(0.96f, yTop), Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0.05f));
                var info = UIFactory.Label(row.transform, "info", SlotText(slot, false), 24, TextAnchor.MiddleLeft);
                UIFactory.Place(info, new Vector2(0.03f, 0), new Vector2(0.62f, 1), new Vector2(8, 0), Vector2.zero);
                if (slot == 1) _s1 = info; else _s2 = info;
                UIFactory.TextButton(row.transform, "load" + slot, "LOAD", new Vector2(0.72f, 0.2f), new Vector2(0.87f, 0.8f), Vector2.zero, Vector2.zero,
                    () => LoadSlot(slot), UIFactory.PanelLight, 24);
                UIFactory.TextButton(row.transform, "save" + slot, "SAVE", new Vector2(0.88f, 0.2f), new Vector2(0.98f, 0.8f), Vector2.zero, Vector2.zero,
                    () => SaveSlot(slot), UIFactory.Accent, 24);
            }

            var msg = UIFactory.Label(panel, "msg", "", 24, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(msg, new Vector2(0, 0.08f), Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.TextButton(panel, "back", Localizer.I.T("back"), new Vector2(0.86f, 0.005f), new Vector2(0.99f, 0.07f), Vector2.zero, Vector2.zero,
                () => { Destroy(_canvas.gameObject); Destroy(gameObject); }, UIFactory.Accent, 26);
        }

        private static string SlotText(int slot, bool auto) {
            string head = auto ? "AUTOSAVE" : "SLOT " + slot;
            return SaveSystem.Exists(slot) ? head + "  ·  " + SaveSystem.SlotInfo(slot) : head + "  ·  empty";
        }

        private void SaveSlot(int slot) {
            var data = GameManager.I.BuildSaveData();
            if (data == null) { Flash("Nothing to save — no career loaded"); return; }
            SaveSystem.Save(slot, data);
            Flash("Saved to " + (slot == 0 ? "autosave" : "slot " + slot));
            RefreshInfo();
        }

        private void LoadSlot(int slot) {
            if (!SaveSystem.Exists(slot)) { Flash("Slot " + slot + " is empty"); return; }
            var d = SaveSystem.Load(slot);
            if (d == null) { Flash("Slot " + slot + " is corrupted"); return; }
            Destroy(_canvas.gameObject);
            Destroy(gameObject);
            GameManager.I.ContinueCareer(d);
        }

        private void RefreshInfo() {
            if (_s0 != null) _s0.text = SlotText(0, true);
            if (_s1 != null) _s1.text = SlotText(1, false);
            if (_s2 != null) _s2.text = SlotText(2, false);
        }

        private void Flash(string m) {
            var t = _canvas.transform.Find("p/msg")?.GetComponent<Text>();
            if (t == null) return;
            t.text = m;
            StopAllCoroutines();
            StartCoroutine(ClearMsg(t));
        }

        private System.Collections.IEnumerator ClearMsg(Text t) {
            yield return new WaitForSeconds(2.2f);
            if (t != null) t.text = "";
        }
    }
}
