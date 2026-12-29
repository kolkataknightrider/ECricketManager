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
            QualitySettings.shadows = Data.performanceMode ? ShadowQuality.Disable : ShadowQuality.All;
            AudioListener.volume = Data.masterVolume;
#if ECRM_URP
            ApplyURP();
#endif
            EventBus.RaiseSettingsChanged();
        }

#if ECRM_URP
        private UniversalRenderPipelineAsset _low, _med, _high, _ultra;
        private void ApplyURP() {
            if (_low == null) {
                _low = MakeAsset(0.62f, false, 0, 1);
                _med = MakeAsset(0.8f, true, 0, 2);
                _high = MakeAsset(1.0f, true, 1, 4);
                _ultra = MakeAsset(1.15f, true, 2, 4);
            }
            UniversalRenderPipelineAsset pick;
            switch (Data.graphics) {
                case 0: pick = _low; break;
                case 1: pick = _med; break;
                case 3: pick = _ultra; break;
                default: pick = _high; break;
            }
            if (Data.performanceMode) pick = _low;
            GraphicsSettings.renderPipelineAsset = pick;
            QualitySettings.renderPipeline = pick;
        }
        private UniversalRenderPipelineAsset MakeAsset(float scale, bool shadows, int shadowDist, int msaa) {
            var a = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            a.renderScale = scale;
            a.msaaSampleCount = msaa;
            a.supportsHDR = !Data.performanceMode;
            a.shadowDistance = shadows ? (shadowDist == 2 ? 220f : 120f) : 0f;
            a.mainLightShadowsSupported = shadows;
            a.additionalLightsShadowsSupported = false;
            return a;
        }
#endif

        public void SetLanguage(string lang) { Data.language = lang; Save(); Localizer.I.Load(); }
    }
}
