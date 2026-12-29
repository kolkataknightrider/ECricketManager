using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    /// Records ball trajectories per delivery and replays wickets/boundaries with an orbit cam.
    public class ReplaySystem : MonoBehaviour {
        private List<Vector3> _ball = new List<Vector3>();
        private float _recT0;
        private bool _recording;
        private Transform _ballT;
        private LineRenderer _trail;

        public void BindBall(Transform ballT) {
            _ballT = ballT;
            var go = new GameObject("ReplayTrail");
            go.transform.SetParent(transform, false);
            _trail = go.AddComponent<LineRenderer>();
            _trail.positionCount = 0;
            _trail.startWidth = 0.1f; _trail.endWidth = 0.1f;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            _trail.material = new Material(shader);
            _trail.material.color = new Color(1f, 0.5f, 0.1f, 0.6f);
            _trail.gameObject.SetActive(false);
        }
        public void StartRecord() { _ball.Clear(); _recT0 = Time.time; _recording = true; }
        public void StopRecord(bool replay) {
            _recording = false;
            if (!replay || _ball.Count < 4) return;
            StartCoroutine(PlayReplay());
        }
        private System.Collections.IEnumerator PlayReplay() {
            var cd = Camera.main != null ? Camera.main.GetComponent<CameraDirector>() : null;
            if (cd == null && Camera.main != null) cd = Camera.main.gameObject.AddComponent<CameraDirector>();
            if (cd != null) cd.SetReplayCam();
            _trail.gameObject.SetActive(true);
            _trail.positionCount = _ball.Count;
            for (int i = 0; i < _ball.Count; i++) _trail.SetPosition(i, _ball[i]);
            float t = 0f;
            while (t < 2.4f) { t += Time.deltaTime; yield return null; }
            _trail.gameObject.SetActive(false);
            if (cd != null) cd.SetBroadcast();
        }
        private void Update() {
            if (_recording && _ballT != null && Time.frameCount % 2 == 0) {
                _ball.Add(_ballT.position);
                if (_ball.Count > 400) _ball.RemoveAt(0);
            }
        }
    }
}
