using UnityEngine;

namespace ECricket {
    /// Cinematic main-menu backdrop: real 3D stadium, animated crowd, a star batter
    /// at the crease and a slow orbiting broadcast camera. Built at menu load; dies with the scene.
    public class MenuScene3D : MonoBehaviour {
        private float _t;

        public static MenuScene3D Build(Transform parent, bool performanceMode) {
            var root = new GameObject("MenuScene3D");
            root.transform.SetParent(parent, false);
            var m = root.AddComponent<MenuScene3D>();

            var sb = StadiumBuilder.Build(root.transform, "Chinnaswamy", performanceMode);
            CrowdSystem.Build(sb.CrowdAnchor, performanceMode);

            // star batter at the crease (user team captain, or first player as fallback)
            PlayerData star = null;
            var db = GameDatabase.I;
            if (db != null && db.TeamIds.Count > 0) {
                var tid = GameManager.I != null && !string.IsNullOrEmpty(GameManager.I.UserTeamId)
                    ? GameManager.I.UserTeamId : db.TeamIds[0];
                var team = db.Team(tid);
                if (team != null) {
                    if (!string.IsNullOrEmpty(team.captainId)) star = db.Player(team.captainId);
                    if (star == null && team.roster != null && team.roster.Count > 0) star = db.Player(team.roster[0]);
                }
            }
            if (star == null) star = new PlayerData { id = "menuStar", name = "Superstar", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 85, country = "India" };
            var avatar = PlayerAvatar.Build(root.transform, star, star.team != null && star.team != "" ? star.team : (db != null && db.TeamIds.Count > 0 ? db.TeamIds[0] : ""));
            avatar.transform.position = new Vector3(0f, 0f, 9.5f);
            avatar.transform.rotation = Quaternion.Euler(0f, 205f, 0f);
            var anim = avatar.gameObject.AddComponent<AvatarAnimator>();
            anim.Bind(avatar);
            anim.PlayClip("cheer", 0.8f);

            if (Camera.main != null) {
                Camera.main.transform.position = new Vector3(24f, 7.5f, -22f);
                Camera.main.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.8f, 0f) - Camera.main.transform.position);
            }
            return m;
        }

        /// Slow cinematic swing around the ground — the menu never blocks the view.
        private void Update() {
            if (Camera.main == null) return;
            _t += Time.deltaTime * 0.55f;
            float a = Mathf.PI * 0.63f + Mathf.Sin(_t * 0.11f) * 0.26f;
            float r = 34f;
            var want = new Vector3(Mathf.Sin(a) * r, 7.2f + Mathf.Sin(_t * 0.23f) * 1.1f, -Mathf.Cos(a) * r);
            var cam = Camera.main.transform;
            cam.position = Vector3.Lerp(cam.position, want, Time.deltaTime * 1.1f);
            cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(new Vector3(0f, 1.7f, 4f) - cam.position), Time.deltaTime * 1.1f);
        }
    }
}
