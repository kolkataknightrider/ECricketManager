using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    /// Synthesises every sound effect at startup (no audio files shipped):
    /// crowd bed, roars, applause, bat strikes, stumps, gavel, UI clicks.
    public static class ProceduralAudioBank {
        private static Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private const int SR = 22050;

        public static AudioClip Get(string name) {
            if (_clips.Count == 0) BuildAll();
            AudioClip c;
            return _clips.TryGetValue(name, out c) ? c : null;
        }
        private static void BuildAll() {
            _clips["crowd"] = CrowdBed(4.0f);
            _clips["roar"] = Roar(2.2f);
            _clips["applause"] = Applause(2.0f);
            _clips["bat1"] = BatHit(0.35f);
            _clips["bat2"] = BatHit(0.7f);
            _clips["bat3"] = BatHit(1.0f);
            _clips["stumps"] = Stumps(0.8f);
            _clips["gavel"] = Gavel(0.5f);
            _clips["click"] = Click(0.08f);
        }

        private static AudioClip CrowdBed(float sec) {
            int n = (int)(sec * SR);
            float[] d = new float[n];
            float lp = 0f, lp2 = 0f;
            float chop = 0f;
            for (int i = 0; i < n; i++) {
                float t = (float)i / SR;
                float white = Random01(i) * 2f - 1f;
                lp += 0.04f * (white - lp);            // murmur band
                lp2 += 0.18f * (white - lp2);
                float sway = 0.5f + 0.5f * Mathf.Sin(t * 0.9f) * Mathf.Sin(t * 0.23f + 1.3f);
                chop = Mathf.Lerp(chop, 1f, 0.02f);
                d[i] = (lp * 2.2f + lp2 * 0.35f) * sway * 0.5f;
            }
            return Make("crowd", d, true);
        }
        private static AudioClip Roar(float sec) {
            int n = (int)(sec * SR);
            float[] d = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++) {
                float t = (float)i / n;
                float env = Mathf.SmoothStep(0f, 1f, t * 6f) * (1f - Mathf.SmoothStep(0.55f, 1f, t));
                float white = Random01(i) * 2f - 1f;
                lp += 0.06f * (white - lp);
                lp2 += 0.3f * (white - lp2);
                d[i] = (lp * 2.6f + lp2 * 0.5f) * env;
            }
            return Make("roar", d, false);
        }
        private static AudioClip Applause(float sec) {
            int n = (int)(sec * SR);
            float[] d = new float[n];
            System.Random r = new System.Random(7);
            for (int c = 0; c < 1400; c++) {
                int start = r.Next(0, n - 800);
                float amp = 0.14f + 0.2f * (float)r.NextDouble();
                for (int i = 0; i < 500 && start + i < n; i++) {
                    float t = i / 500f;
                    d[start + i] += amp * (Random01(start + i) * 2f - 1f) * Mathf.Exp(-t * 26f);
                }
            }
            return Make("applause", d, false);
        }
        private static AudioClip BatHit(float power) {
            int n = (int)(0.35f * SR);
            float[] d = new float[n];
            float lp = 0f;
            float f0 = 170f + power * 260f;
            for (int i = 0; i < n; i++) {
                float t = (float)i / n;
                float env = Mathf.Exp(-t * 34f) * (t < 0.004f ? t / 0.004f : 1f);
                float white = Random01(i) * 2f - 1f;
                lp += 0.5f * (white - lp);
                float body = Mathf.Sin(2 * Mathf.PI * f0 * t / 1f) * 0.6f + Mathf.Sin(2 * Mathf.PI * f0 * 2.4f * ((float)i / SR)) * 0.25f;
                d[i] = (lp * 0.8f + body * env) * power;
            }
            return Make("bat" + (power > 0.8f ? 3 : power > 0.5f ? 2 : 1), d, false);
        }
        private static AudioClip Stumps(float sec) {
            int n = (int)(sec * SR);
            float[] d = new float[n];
            int[] hits = { 0, 1300, 2700 };
            foreach (var h in hits) {
                for (int i = 0; i < 2400 && h + i < n; i++) {
                    float t = (float)i / 2400f;
                    d[h + i] += Mathf.Sin(2 * Mathf.PI * 620f * ((float)i / SR)) * Mathf.Exp(-t * 18f) * 0.5f
                              + (Random01(h + i) * 2f - 1f) * Mathf.Exp(-t * 40f) * 0.4f;
                }
            }
            return Make("stumps", d, false);
        }
        private static AudioClip Gavel(float sec) {
            int n = (int)(sec * SR);
            float[] d = new float[n];
            for (int i = 0; i < n; i++) {
                float t = (float)i / n;
                d[i] = Mathf.Sin(2 * Mathf.PI * 300f * ((float)i / SR)) * Mathf.Exp(-t * 30f) * 0.7f
                     + Mathf.Sin(2 * Mathf.PI * 900f * ((float)i / SR)) * Mathf.Exp(-t * 60f) * 0.3f;
            }
            return Make("gavel", d, false);
        }
        private static AudioClip Click(float sec) {
            int n = (int)(sec * SR);
            float[] d = new float[n];
            for (int i = 0; i < n; i++) {
                float t = (float)i / n;
                d[i] = (Random01(i) * 2f - 1f) * Mathf.Exp(-t * 60f) * 0.5f;
            }
            return Make("click", d, false);
        }

        private static float[] _noise;
        private static float Random01(int i) {
            if (_noise == null || _noise.Length <= i) {
                var arr = new float[System.Math.Max(i + 1, 65536)];
                var r = new System.Random(42);
                for (int j = 0; j < arr.Length; j++) arr[j] = (float)r.NextDouble();
                _noise = arr;
            }
            return _noise[i % _noise.Length];
        }
        private static AudioClip Make(string name, float[] data, bool loop) {
            var clip = AudioClip.Create(name, data.Length, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
