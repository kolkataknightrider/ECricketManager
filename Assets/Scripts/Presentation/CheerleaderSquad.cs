using UnityEngine;
using System.Collections;

namespace ECricket {
    /// Cheer squad (procedural figures) with a choreographed routine on sixes and the match win.
    public class CheerleaderSquad : MonoBehaviour {
        private PlayerAvatar[] _squad;
        private AvatarAnimator[] _anim;
        private Color _kit = new Color(1f, 0.5f, 0.6f);

        public static CheerleaderSquad Build(Transform parent, Vector3 standPos, string teamId) {
            var go = new GameObject("CheerSquad");
            go.transform.SetParent(parent, false);
            go.transform.position = standPos;
            var cs = go.AddComponent<CheerleaderSquad>();
            int n = 8;
            cs._squad = new PlayerAvatar[n];
            cs._anim = new AvatarAnimator[n];
            var dummy = new PlayerData { id = "cheer", name = "cheer", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 1, country = "India" };
            for (int i = 0; i < n; i++) {
                float a = (i / (float)n) * Mathf.PI - Mathf.PI / 2f;
                var pos = new Vector3(Mathf.Sin(a) * 3.2f, 0, Mathf.Cos(a) * 1.2f);
                var av = PlayerAvatar.Build(go.transform, dummy, teamId);
                av.transform.position = pos;
                cs._squad[i] = av;
                cs._anim[i] = av.gameObject.AddComponent<AvatarAnimator>();
                cs._anim[i].Bind(av);
            }
            return cs;
        }
        public void Routine() { StartCoroutine(RunRoutine(6f)); }
        public IEnumerator WinRoutine() { yield return RunRoutine(8f); }
        private IEnumerator RunRoutine(float duration) {
            float t = 0f;
            while (t < duration) {
                for (int i = 0; i < _anim.Length; i++) {
                    if (!_anim[i].IsPlaying) _anim[i].PlayClip(i % 2 == 0 ? "cheer" : "celebrate", 0.6f);
                }
                t += 0.6f;
                yield return new WaitForSeconds(0.6f);
            }
        }
    }
}
