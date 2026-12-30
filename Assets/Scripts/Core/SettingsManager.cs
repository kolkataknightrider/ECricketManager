using System;
using UnityEngine;
#if ECRM_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

namespace ECricket {
    [Serializable]
    public class SettingsData {
        public int graphics = 2;            // 0 low 1 med 2 high 3 ultra
        public int fpsCap = 60;             // 30/60/90/120
        public bool cameraShake = true;
        public float masterVolume = 0.9f, sfxVolume = 0.9f, crowdVolume = 0.8f, commentaryVolume = 1.0f;
        public string language = "en";      // "en" | "hi"
        public bool maleVoice = true, femaleVoice = true;
        public bool ballTrail = true;
        public bool performanceMode = false;
        public float auctionPurseCrore = GameConfig.DefaultPurseCrore;
        public int simSpeed = 1;            // 0 slow 1 normal 2 fast
        public int crowdQuality = 2;        // 0 low 1 medium 2 high
    }

    /// Applies and persists user settings. URP quality switching uses runtime URP assets (no asset dependency).
    public class SettingsManager : MonoBehaviour {
        public static SettingsManager I;
        public SettingsData Data = new SettingsData();

        private void Awake() {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            LoadFromDisk();
            ApplyAll();
        }

        public void LoadFromDisk() {
            string json = PlayerPrefs.GetString("ecrm_settings", "");
            if (!string.IsNullOrEmpty(json)) {
                try { Data = JsonUtility.FromJson<SettingsData>(json); }
                catch (Exception) { Data = new SettingsData(); }
            }
        }
        public void Save() {
            PlayerPrefs.SetString("ecrm_settings", JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            EventBus.RaiseSettingsChanged();
        }

        public void ApplyAll() {
            Application.targetFrameRate = Data.fpsCap;
            QualitySettings.shadows = Data.performanceMode ? UnityEngine.ShadowQuality.Disable : UnityEngine.ShadowQuality.All;
            AudioListener.volume = Data.masterVolume;
#if ECRM_URP
            ApplyURP();
#endif
            EventBus.RaiseSettingsChanged();
        }

#if ECRM_URP
        private void ApplyURP() {
            // Pre-built URP assets (with valid renderer data) ship inside Resources.
            // NEVER CreateInstance a URP asset at runtime — a renderer-less asset
            // makes URP render nothing => BLACK SCREEN on device (the v1.0 bug).
            string n = Data.performanceMode || Data.graphics == 0 ? "ECricketURP_Low"
                     : Data.graphics == 1 ? "ECricketURP_Medium"
                     : Data.graphics == 3 ? "ECricketURP_Ultra"
                     : "ECricketURP_High";
            var pick = Resources.Load<UniversalRenderPipelineAsset>("ECricket/" + n);
            if (pick == null) {
                Debug.LogWarning("[ECricket] URP asset 'ECricket/" + n + "' not in build — keeping current pipeline.");
                return;
            }
            GraphicsSettings.renderPipelineAsset = pick;   // runtime override (legacy path, still functional)
            QualitySettings.renderPipeline = pick;         // active-quality override — either path renders
        }
#endif

        public void SetLanguage(string lang) { Data.language = lang; Save(); Localizer.I.Load(); }
    }
}
