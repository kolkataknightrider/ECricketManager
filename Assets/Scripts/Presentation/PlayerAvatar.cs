using UnityEngine;

namespace ECricket {
    /// Procedurally-built stylized player figure (no external art assets needed).
    /// Height/body variation per player; kit colours from the franchise.
    /// Upgrade path for photoreal rigs: drop FBX models into Assets/Art/Models —
    /// see docs/ASSETS_AND_LICENSING.md (AvatarFactory hook below).
    public class PlayerAvatar : MonoBehaviour {
        public Transform Pelvis, Torso, Head, ArmL, ArmR, ForeArmL, ForeArmR, ThighL, ThighR, ShinL, ShinR, HandR;
        public string PlayerId;

        public static PlayerAvatar Build(Transform parent, PlayerData p, string teamId, bool isBatsman = false) {
            var db = GameDatabase.I;
            var team = db.Team(teamId);
            var root = new GameObject("Avatar_" + (p != null ? p.name : "player"));
            root.transform.SetParent(parent, false);
            var av = root.AddComponent<PlayerAvatar>();
            if (p != null) av.PlayerId = p.id;
            Color shirt = team != null ? Hex(team.color) : new Color(0.8f, 0.8f, 0.85f);
            Color pants = team != null ? Hex(team.color2) : Color.white;
            float height = 1f;
            if (p != null) height = 0.9f + (Deterministic(p.id) % 100) / 100f * 0.22f;   // 0.90–1.12 scale
            float build = 0.85f;
            if (p != null) build = p.Bowl == BowlType.Fast ? 1.0f : (p.Role == Role.Batter ? 0.9f : 0.95f);

            var skin = new Color(0.72f, 0.5f, 0.38f);
            if (p != null) {
                int tone = Deterministic(p.id + "skin") % 4;
                skin = new Color[] { new Color(0.85f, 0.65f, 0.52f), new Color(0.72f, 0.5f, 0.38f),
                                     new Color(0.55f, 0.37f, 0.27f), new Color(0.42f, 0.27f, 0.19f) }[tone];
            }
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (mat == null || mat.shader == null) mat = new Material(Shader.Find("Standard"));
            mat.enableInstancing = true;

            av.Pelvis = Limb(root.transform, "pelvis", new Vector3(0, 0.95f * height, 0), new Vector3(0.3f, 0.18f, 0.22f) * build, pants, mat);
            av.Torso = Limb(av.Pelvis, "torso", new Vector3(0, 0.32f, 0), new Vector3(0.42f, 0.55f, 0.26f) * build, shirt, mat);
            av.Head = Limb(av.Torso, "head", new Vector3(0, 0.44f, 0), new Vector3(0.22f, 0.26f, 0.22f), skin, mat);
            if (isBatsman || team != null) { // helmet tint for batters
                var helmet = Limb(av.Head, "helmet", new Vector3(0, 0.1f, 0), new Vector3(0.26f, 0.16f, 0.26f), shirt, mat);
            }
            av.ArmL = Limb(av.Torso, "armL", new Vector3(-0.3f * build, 0.16f, 0), new Vector3(0.12f, 0.4f, 0.12f), shirt, mat);
            av.ArmR = Limb(av.Torso, "armR", new Vector3(0.3f * build, 0.16f, 0), new Vector3(0.12f, 0.4f, 0.12f), shirt, mat);
            av.ForeArmL = Limb(av.ArmL, "foreL", new Vector3(0, -0.36f, 0), new Vector3(0.1f, 0.34f, 0.1f), skin, mat);
            av.ForeArmR = Limb(av.ArmR, "foreR", new Vector3(0, -0.36f, 0), new Vector3(0.1f, 0.34f, 0.1f), skin, mat);
            av.HandR = Limb(av.ForeArmR, "handR", new Vector3(0, -0.3f, 0), new Vector3(0.09f, 0.12f, 0.09f), skin, mat);
            av.ThighL = Limb(av.Pelvis, "thighL", new Vector3(-0.12f, -0.14f, 0), new Vector3(0.15f, 0.42f, 0.15f), pants, mat);
            av.ThighR = Limb(av.Pelvis, "thighR", new Vector3(0.12f, -0.14f, 0), new Vector3(0.15f, 0.42f, 0.15f), pants, mat);
            av.ShinL = Limb(av.ThighL, "shinL", new Vector3(0, -0.4f, 0), new Vector3(0.12f, 0.4f, 0.12f), pants, mat);
            av.ShinR = Limb(av.ThighR, "shinR", new Vector3(0, -0.4f, 0), new Vector3(0.12f, 0.4f, 0.12f), pants, mat);
            root.transform.localScale = Vector3.one * height;
            return av;
        }

        private static Transform Limb(Transform parent, string name, Vector3 pos, Vector3 size, Color c, Material sharedMat) {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = sharedMat;
            var mr = go.GetComponent<MeshRenderer>();
            var m = new Material(col.shader);
            m.CopyPropertiesFromMaterial(col);
            m.color = c;
            mr.sharedMaterial = m;
            var t = go.GetComponent<Transform>();
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localScale = size;
            return t;
        }
        private static int Deterministic(string s) {
            int h = 0; foreach (char c in s) h = h * 31 + c;
            return System.Math.Abs(h);
        }
        public static Color Hex(string hex) {
            hex = hex.TrimStart('#');
            if (hex.Length != 6) return Color.white;
            float r = int.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber) / 255f;
            float g = int.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber) / 255f;
            float b = int.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber) / 255f;
            return new Color(r, g, b);
        }
        public Vector3 BatHandPos() { return HandR != null ? HandR.position : transform.position + Vector3.up; }
    }
}
