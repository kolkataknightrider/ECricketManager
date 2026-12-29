using UnityEngine;

namespace ECricket {
    /// Routes all playback with volume groups. One persistent object with 2D + 3D sources.
    public class AudioDirector : MonoBehaviour {
        public static AudioDirector I;
        private AudioSource _crowd, _ui, _sfx, _sfx3d;

        private void Awake() {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            _crowd = gameObject.AddComponent<AudioSource>();
            _ui = gameObject.AddComponent<AudioSource>();
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx3d = gameObject.AddComponent<AudioSource>();
            _sfx3d.spatialBlend = 1f;
            _crowd.loop = true;
            _crowd.clip = ProceduralAudioBank.Get("crowd");
            _crowd.volume = 0.5f;
            _crowd.Play();
        }
        private void Update() {
            var s = SettingsManager.I != null ? SettingsManager.I.Data : new SettingsData();
            _crowd.volume = s.crowdVolume * 0.5f * _crowdExcitement;
            _ui.volume = s.masterVolume * s.sfxVolume;
            _sfx.volume = s.masterVolume * s.sfxVolume;
            _sfx3d.volume = s.masterVolume * s.sfxVolume;
        }
        private float _crowdExcitement = 0.6f;
        public void SetCrowdExcitement(float e) { _crowdExcitement = Mathf.Clamp(e, 0.35f, 1.5f); }

        public void Roar(float intensity = 1f) {
            var s = SettingsManager.I != null ? SettingsManager.I.Data : new SettingsData();
            _crowdExcitement = Mathf.Min(1.5f, 0.8f + intensity * 0.5f);
            PlayOneShot("roar", s.masterVolume * s.crowdVolume * Mathf.Clamp01(intensity));
            StartCoroutine(SettleExcitement());
        }
        private System.Collections.IEnumerator SettleExcitement() {
            yield return new WaitForSeconds(3f);
            _crowdExcitement = 0.6f;
        }
        public void Applause() { PlayOneShot("applause", SettingsManager.I.Data.masterVolume * SettingsManager.I.Data.crowdVolume); }
        public void BatHit(float power) {
            string key = power > 0.8f ? "bat3" : power > 0.5f ? "bat2" : "bat1";
            PlayOneShot(key, Mathf.Clamp01(0.5f + power * 0.6f));
        }
        public void Stumps() { PlayOneShot("stumps", 1f); }
        public void Gavel() { PlayOneShot("gavel", 1f); }
        public void Click() { PlayOneShot("click", 0.6f); }

        private void PlayOneShot(string key, float vol) {
            var c = ProceduralAudioBank.Get(key);
            if (c == null) return;
            _sfx.PlayOneShot(c, vol);
        }
        public void PlayUiClick() { Click(); }
        public void PlayAt(string key, Vector3 pos, float vol = 1f) {
            var c = ProceduralAudioBank.Get(key);
            if (c == null) return;
            _sfx3d.transform.position = pos;
            _sfx3d.PlayOneShot(c, vol);
        }
    }
}
