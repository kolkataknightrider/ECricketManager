using UnityEngine;

namespace ECricket {
    /// Broadcast-style camera system: main coverage, boundary cams for 4/6, wicket replay, cinematic intro, presentation.
    public class CameraDirector : MonoBehaviour {
        private Camera _cam;
        private Transform _target;
        private Mode _mode = Mode.Broadcast;
        private Vector3 _offset = new Vector3(-9f, 7f, -14f);
        private float _lerpSpeed = 2.2f;
        private float _shake = 0f;
        private Vector3 _fixedPos; private Quaternion _fixedRot;
        private float _fixedT;

        private enum Mode { Broadcast, FollowBall, Boundary, Replay, Intro, Presentation, Fixed }

        public static CameraDirector Attach(Camera cam) {
            var cd = cam.gameObject.GetComponent<CameraDirector>();
            if (cd == null) cd = cam.gameObject.AddComponent<CameraDirector>();
            cd._cam = cam;
            return cd;
        }
        public void Follow(Transform t) { _target = t; }
        public void Shake(float amount) { _shake = amount; if (SettingsManager.I != null && !SettingsManager.I.Data.cameraShake) _shake = 0f; }

        public void SetBroadcast() { _mode = Mode.Broadcast; _offset = new Vector3(-11f, 8.5f, -16f); _lerpSpeed = 2.2f; }
        public void SetBowlersEnd() { _mode = Mode.Broadcast; _offset = new Vector3(0.4f, 2.4f, -13.5f); _lerpSpeed = 4f; }
        public void SetBoundaryCam() { _mode = Mode.Boundary; }
        public void SetReplayCam() { _mode = Mode.Replay; _fixedT = 0f; }
        public void SetIntro(Vector3 focus) { _mode = Mode.Intro; _fixedT = 0f; _introFocus = focus; }
        public void SetPresentationCam() { _mode = Mode.Presentation; }
        private Vector3 _introFocus;

        private void Update() {
            if (_cam == null) return;
            Vector3 want; Quaternion wantRot;
            switch (_mode) {
                case Mode.Broadcast: {
                    var anchor = _target != null ? _target.position : Vector3.zero;
                    want = new Vector3(anchor.x * 0.4f - 9f, 7.5f, anchor.z * 0.3f - 14f);
                    wantRot = Quaternion.LookRotation((new Vector3(0, 1.2f, 2f) - want).normalized);
                    break;
                }
                case Mode.Boundary: {
                    float t = Time.time * 0.6f;
                    want = new Vector3(Mathf.Sin(t) * 52f, 9f, Mathf.Cos(t) * 52f);
                    wantRot = Quaternion.LookRotation((Vector3.zero + Vector3.up * 2f - want).normalized);
                    break;
                }
                case Mode.Replay: {
                    _fixedT += Time.deltaTime;
                    float a = _fixedT * 1.2f;
                    want = new Vector3(Mathf.Sin(a) * 11f, 3.4f, Mathf.Cos(a) * 11f);
                    wantRot = Quaternion.LookRotation((Vector3.zero + Vector3.up - want).normalized);
                    break;
                }
                case Mode.Intro: {
                    _fixedT += Time.deltaTime;
                    float p = Mathf.Clamp01(_fixedT / 10f);
                    float a = p * 360f;
                    float r = Mathf.Lerp(50f, 26f, p);
                    want = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * r, Mathf.Lerp(26f, 5f, p), Mathf.Cos(a * Mathf.Deg2Rad) * r);
                    var f = _introFocus;
                    wantRot = Quaternion.LookRotation((f - want).normalized);
                    break;
                }
                case Mode.Presentation: {
                    want = new Vector3(-6f, 3.5f, -12f);
                    wantRot = Quaternion.LookRotation((new Vector3(0, 1.5f, 0) - want).normalized);
                    break;
                }
                default:
                    want = _cam.transform.position; wantRot = _cam.transform.rotation; break;
            }
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, want, Time.deltaTime * _lerpSpeed);
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation, wantRot, Time.deltaTime * _lerpSpeed);
            if (_shake > 0f) {
                _shake = Mathf.Max(0f, _shake - Time.deltaTime * 2.5f);
                _cam.transform.position += Random.insideUnitSphere * _shake * 0.25f;
            }
        }
    }
}
