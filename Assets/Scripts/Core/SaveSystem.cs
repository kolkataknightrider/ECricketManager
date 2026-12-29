using System;
using System.IO;
using UnityEngine;

namespace ECricket {
    [Serializable]
    public class SaveData {
        public int version = 1;
        public string userTeamId;
        public long savedAtUnix;
        public SeasonState season;
        public SettingsData settings;         // auction purse override etc.
    }

    /// JSON save/load to persistentDataPath with 3 slots + autosave.
    public static class SaveSystem {
        public const int Slots = 3;
        public static string PathFor(int slot) { return Path.Combine(Application.persistentDataPath, slot == 0 ? "autosave.ecrm" : "slot" + slot + ".ecrm"); }

        public static bool Exists(int slot) { return File.Exists(PathFor(slot)); }
        public static string SlotInfo(int slot) {
            if (!Exists(slot)) return "—";
            try {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFor(slot)));
                var dt = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(d.savedAtUnix).ToLocalTime();
                return d.userTeamId + " · Season " + d.season.year + " · " + dt.ToString("dd MMM HH:mm");
            } catch (Exception) { return "corrupt"; }
        }

        public static void Save(int slot, SaveData data) {
            data.savedAtUnix = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
            data.settings = SettingsManager.I != null ? SettingsManager.I.Data : new SettingsData();
            File.WriteAllText(PathFor(slot), JsonUtility.ToJson(data, true));
            EventBus.RaiseSaveCompleted();
        }

        public static SaveData Load(int slot) {
            if (!Exists(slot)) return null;
            try {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFor(slot)));
                if (SettingsManager.I != null && d.settings != null) {
                    SettingsManager.I.Data = d.settings;
                    SettingsManager.I.ApplyAll();
                }
                return d;
            } catch (Exception e) { Debug.LogError("Save load failed: " + e.Message); return null; }
        }

        public static void Delete(int slot) { var p = PathFor(slot); if (File.Exists(p)) File.Delete(p); }
    }
}
