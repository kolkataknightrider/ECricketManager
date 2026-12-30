using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    /// GPU-instanced animated crowd (shader bobbing wave), excitement hooks, confetti bursts.
    public class CrowdSystem : MonoBehaviour {
        private List<Matrix4x4[]> _batches = new List<Matrix4x4[]>();
        private List<Vector4[]> _colors = new List<Vector4[]>();
        private MaterialPropertyBlock _mpb;
        private Mesh _quad;
        private Material _mat;
        private int _count;
        private float _wave = 0f;

        public static CrowdSystem Build(Transform anchor, bool performanceMode, int crowdQuality = 2) {
            var go = new GameObject("Crowd");
            go.transform.SetParent(anchor, false);
            var cs = go.AddComponent<CrowdSystem>();
            int count = performanceMode || crowdQuality <= 0 ? 3000 : crowdQuality == 1 ? 6000 : 9000;
            cs.Init(count);
            return cs;
        }
        private void Init(int count) {
            _count = count;
            _mpb = new MaterialPropertyBlock();
            _quad = new Mesh();
            _quad.vertices = new[] { new Vector3(-0.4f, 0, 0), new Vector3(0.4f, 0, 0), new Vector3(0.4f, 0.9f, 0), new Vector3(-0.4f, 0.9f, 0) };
            _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            _quad.RecalculateNormals();
            var shader = ECricket.SafeShader.Get("ECricket/CrowdInstanced", "Universal Render Pipeline/Unlit", "UI/Default");
            _mat = new Material(shader);
            _mat.enableInstancing = true;   // RenderMeshInstanced requires this or Update() throws every frame
            var rng = new Rng(2026);
            const int batch = 500;
            for (int i = 0; i < _count; i += batch) {
                int n = Mathf.Min(batch, _count - i);
                var mats = new Matrix4x4[n];
                var cols = new Vector4[n];
                for (int j = 0; j < n; j++) {
                    float a = rng.Range(0f, Mathf.PI * 2f);
                    float r = rng.Range(66f, 84f);
                    float y = 2.2f + (r - 66f) * 0.55f + rng.Range(0f, 1.2f);
                    var pos = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                    var rot = Quaternion.LookRotation(new Vector3(-pos.x, 0, -pos.z));
                    var scale = Vector3.one * rng.Range(0.8f, 1.15f);
                    mats[j] = Matrix4x4.TRS(pos, rot, scale);
                    Color team = new Color(0.75f, 0.75f, 0.78f);
                    int k = rng.Int(0, 10);
                    var t = GameDatabase.I != null && GameDatabase.I.TeamIds.Count > k ? GameDatabase.I.Team(GameDatabase.I.TeamIds[k]) : null;
                    if (t != null && rng.Chance(0.55f)) team = PlayerAvatar.Hex(t.color);
                    cols[j] = team * rng.Range(0.7f, 1.05f);
                }
                _batches.Add(mats); _colors.Add(cols);
            }
        }
        private void Update() {
            _wave = Mathf.Lerp(_wave, _targetWave, Time.deltaTime * 2f);
            for (int b = 0; b < _batches.Count; b++) {
                _mpb.SetVectorArray("_ColorArr", _colors[b]);
                Graphics.RenderMeshInstanced(new RenderParams(_mat) { matProps = _mpb }, _quad, 0, _batches[b]);
            }
        }
        private float _targetWave = 0.35f;
        public void SetExcitement(float e) { _targetWave = Mathf.Clamp(e, 0.3f, 1.2f); }
        public void SixBurst() { SetExcitement(1.1f); Confetti(Color.yellow, 260); }
        public void FourBurst() { SetExcitement(0.85f); Confetti(Color.white, 120); }
        public void WicketBurst() { SetExcitement(0.95f); }
        public void TrophyConfetti() { Confetti(Color.yellow, 400); Confetti(new Color(1f, 0.4f, 0.1f), 400); }

        private void Confetti(Color c, int n) {
            for (int i = 0; i < n; i++) {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "confetti";
                var mr = go.GetComponent<MeshRenderer>();
                var shader = ECricket.SafeShader.Get("Universal Render Pipeline/Unlit", "Unlit/Color", "UI/Default");
                var m = new Material(shader); m.color = c; mr.sharedMaterial = m;
                go.transform.localScale = new Vector3(0.18f, 0.02f, 0.12f);
                float a = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(10f, 45f);
                go.transform.position = new Vector3(Mathf.Sin(a) * r, Random.Range(18f, 26f), Mathf.Cos(a) * r);
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.02f; rb.drag = 1.6f;
                rb.velocity = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 0.5f), Random.Range(-1f, 1f));
                rb.angularVelocity = Random.insideUnitSphere * 6f;
                var auto = go.AddComponent<ConfettiCleanup>();
            }
        }
        private class ConfettiCleanup : MonoBehaviour {
            private float _t = 0f;
            private void Update() {
                _t += Time.deltaTime;
                if (_t > 6f || transform.position.y < 0.05f) Destroy(gameObject);
            }
        }
    }
}
