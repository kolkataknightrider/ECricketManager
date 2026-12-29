using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    /// Code-driven keyframe animation on the procedural rig. Tracks animate local rotations.
    public class AvatarAnimator : MonoBehaviour {
        private PlayerAvatar _rig;
        private List<Track> _tracks = new List<Track>();
        private float _t = 0f, _dur = 1f;
        private bool _playing;
        private System.Action _onDone;

        private class Track {
            public Transform Target; public Vector3 From; public Vector3 To;
            public float Delay; public float Weight = 1f;
        }

        public void Bind(PlayerAvatar rig) { _rig = rig; }

        public void PlayClip(string name, float seconds, System.Action onDone = null) {
            _tracks.Clear();
            _t = 0f; _dur = Mathf.Max(0.05f, seconds); _playing = true; _onDone = onDone;
            if (_rig == null) return;
            switch (name) {
                case "bowl_pace": BowlAction(1f, -0.4f); break;
                case "bowl_spin": BowlAction(0.6f, 0.5f); break;
                case "bat_stance": Stance(); break;
                case "bat_drive": Swing(-40f, 70f, 0.15f); break;
                case "bat_cut": Swing(-20f, -70f, 0.1f); break;
                case "bat_pull": Swing(30f, -90f, 0.1f); break;
                case "bat_loft": Swing(-50f, 110f, 0.2f); break;
                case "bat_sweep": Sweep(); break;
                case "bat_defence": Swing(-15f, 20f, 0.08f); break;
                case "field_catch": Catch(); break;
                case "field_throw": Throw(); break;
                case "field_dive": Dive(); break;
                case "keeper_crouch": KeeperCrouch(); break;
                case "celebrate": Celebrate(); break;
                case "umpire_out": Umpire(150f); break;
                case "umpire_four": Umpire(90f); break;
                case "umpire_six": UmpireSix(); break;
                case "gavel": Gavel(); break;
                case "cheer": Cheer(); break;
                default: Stance(); break;
            }
        }
        public void Stop() { _playing = false; ResetPose(); }

        private void Add(Transform target, Vector3 from, Vector3 to, float delay = 0f, float weight = 1f) {
            if (target == null) return;
            _tracks.Add(new Track { Target = target, From = from, To = to, Delay = delay, Weight = weight });
        }

        private void Stance() {
            Add(_rig.ArmR, new Vector3(0, 0, -30f), new Vector3(0, 0, -30f));
            Add(_rig.ArmL, new Vector3(0, 0, 30f), new Vector3(0, 0, 30f));
            Add(_rig.ThighL, new Vector3(0, 0, 6f), new Vector3(0, 0, 6f));
            Add(_rig.ThighR, new Vector3(0, 0, -6f), new Vector3(0, 0, -6f));
        }
        private void BowlAction(float windup, float twist) {
            Add(_rig.ArmR, new Vector3(0, 0, 170f * windup), new Vector3(0, 0, -60f), 0.35f);
            Add(_rig.ForeArmR, new Vector3(0, 0, 30f), new Vector3(0, 0, 5f), 0.45f);
            Add(_rig.ArmL, new Vector3(0, 0, -60f), new Vector3(0, 0, 40f), 0.3f);
            Add(_rig.Torso, new Vector3(0, 0, -12f * twist), new Vector3(0, 0, 14f * twist), 0.35f);
            Add(_rig.ThighR, new Vector3(0, 0, -20f), new Vector3(0, 0, 8f), 0.4f);
            Add(_rig.ThighL, new Vector3(0, 0, 25f), new Vector3(0, 0, -5f), 0.4f);
        }
        private void Swing(float back, float through, float bodyTwist) {
            Add(_rig.ArmR, new Vector3(0, 0, back), new Vector3(0, 0, through), 0.4f);
            Add(_rig.ForeArmR, new Vector3(0, 0, 40f), new Vector3(0, 0, 10f), 0.42f);
            Add(_rig.Torso, new Vector3(0, 0, -bodyTwist * 40f), new Vector3(0, 0, bodyTwist * 60f), 0.4f);
            Add(_rig.ThighR, new Vector3(0, 0, -10f), new Vector3(0, 0, 6f), 0.4f);
        }
        private void Sweep() {
            Add(_rig.ThighL, new Vector3(0, 0, 70f), new Vector3(0, 0, 30f), 0.35f);
            Add(_rig.ArmR, new Vector3(0, 0, -60f), new Vector3(0, 0, -110f), 0.35f);
            Add(_rig.Torso, new Vector3(0, 0, -30f), new Vector3(0, 0, 10f), 0.35f);
        }
        private void Catch() {
            Add(_rig.ArmR, new Vector3(0, 0, -80f), new Vector3(0, 0, -140f), 0.5f);
            Add(_rig.ArmL, new Vector3(0, 0, 80f), new Vector3(0, 0, 140f), 0.5f);
        }
        private void Throw() {
            Add(_rig.ArmR, new Vector3(0, 0, 160f), new Vector3(0, 0, -70f), 0.45f);
            Add(_rig.Torso, new Vector3(0, 0, 20f), new Vector3(0, 0, -25f), 0.45f);
        }
        private void Dive() {
            Add(_rig.Torso, new Vector3(0, 0, 0), new Vector3(0, 0, 85f), 0.2f);
            Add(_rig.ArmR, new Vector3(0, 0, -20f), new Vector3(0, 0, -170f), 0.2f);
        }
        private void KeeperCrouch() {
            Add(_rig.ThighL, new Vector3(0, 0, 60f), new Vector3(0, 0, 60f));
            Add(_rig.ThighR, new Vector3(0, 0, -60f), new Vector3(0, 0, -60f));
            Add(_rig.ArmR, new Vector3(0, 0, -40f), new Vector3(0, 0, -50f));
            Add(_rig.ArmL, new Vector3(0, 0, 40f), new Vector3(0, 0, 50f));
        }
        private void Celebrate() {
            Add(_rig.ArmR, new Vector3(0, 0, -20f), new Vector3(0, 0, -160f), 0.1f);
            Add(_rig.ArmL, new Vector3(0, 0, 20f), new Vector3(0, 0, 160f), 0.1f);
            _dur *= 2f;
        }
        private void Umpire(float z) {
            Add(_rig.ArmR, new Vector3(0, 0, 0), new Vector3(0, 0, z), 0.2f);
            _dur = 1.6f;
        }
        private void UmpireSix() {
            Add(_rig.ArmR, new Vector3(0, 0, 0), new Vector3(0, 0, 160f), 0.2f);
            Add(_rig.ArmL, new Vector3(0, 0, 0), new Vector3(0, 0, -160f), 0.2f);
            _dur = 1.8f;
        }
        private void Gavel() {
            Add(_rig.ArmR, new Vector3(0, 0, 40f), new Vector3(0, 0, -20f), 0.4f);
            _dur = 0.7f;
        }
        private void Cheer() {
            Add(_rig.ArmR, new Vector3(0, 0, -60f), new Vector3(0, 0, -170f), 0.0f);
            Add(_rig.ArmL, new Vector3(0, 0, 60f), new Vector3(0, 0, 170f), 0.0f);
            _dur = 0.6f;
        }

        private void ResetPose() {
            if (_rig == null) return;
            Transform[] all = { _rig.ArmL, _rig.ArmR, _rig.ForeArmL, _rig.ForeArmR, _rig.Torso, _rig.ThighL, _rig.ThighR };
            foreach (var t in all) if (t != null) t.localRotation = Quaternion.identity;
        }

        private void Update() {
            if (!_playing || _rig == null) return;
            _t += Time.deltaTime;
            float p = Mathf.Clamp01(_t / _dur);
            foreach (var tr in _tracks) {
                float local = Mathf.Clamp01((p - tr.Delay) / Mathf.Max(0.05f, 1f - tr.Delay));
                float e = Mathf.SmoothStep(0f, 1f, local);
                tr.Target.localRotation = Quaternion.Euler(Vector3.Lerp(tr.From, tr.To, e * tr.Weight));
            }
            if (p >= 1f) {
                _playing = false;
                var cb = _onDone; _onDone = null;
                if (cb != null) cb();
            }
        }
        public bool IsPlaying { get { return _playing; } }
    }
}
