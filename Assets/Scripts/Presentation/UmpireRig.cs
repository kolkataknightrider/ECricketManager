using UnityEngine;

namespace ECricket {
    /// On-field umpire + signals (out, four, six).
    public class UmpireRig : MonoBehaviour {
        private PlayerAvatar _rig;
        private AvatarAnimator _anim;

        public static UmpireRig Build(Transform parent, Vector3 pos) {
            var go = new GameObject("Umpire");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var u = go.AddComponent<UmpireRig>();
            var dummy = new PlayerData { id = "ump", name = "Umpire", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 1, country = "India" };
            u._rig = PlayerAvatar.Build(go.transform, dummy, "");
            var mr = u._rig.Torso.GetComponent<MeshRenderer>();
            var m = new Material(mr.sharedMaterial.shader); m.color = new Color(0.08f, 0.09f, 0.12f);
            mr.sharedMaterial = m;
            u._anim = go.AddComponent<AvatarAnimator>();
            u._anim.Bind(u._rig);
            return u;
        }
        public void SignalOut() { _anim.PlayClip("umpire_out", 1.6f); }
        public void SignalFour() { _anim.PlayClip("umpire_four", 1.6f); }
        public void SignalSix() { _anim.PlayClip("umpire_six", 1.8f); }
    }
}
