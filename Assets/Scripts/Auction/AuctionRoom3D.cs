using System.Collections.Generic;
using UnityEngine;
using ECricket.Presentation;

namespace ECricket {
    /// 3D auction room: stage, auctioneer with gavel animation, 10 team tables with reps,
    /// giant player screen showing the live lot, sold/unsold hammer moments.
    public class AuctionRoom3D : MonoBehaviour {
        public Transform ScreenSlot;          // where the 3D player card figure stands
        public PlayerAvatar Auctioneer;
        public AvatarAnimator AuctioneerAnim;
        private List<PlayerAvatar> _reps = new List<PlayerAvatar>();

        public static AuctionRoom3D Build(Transform parent, bool performanceMode) {
            var root = new GameObject("AuctionRoom");
            root.transform.SetParent(parent, false);
            var room = root.AddComponent<AuctionRoom3D>();
            var db = GameDatabase.I;
            // floor & back wall
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localScale = new Vector3(60, 0.2f, 40);
            floor.transform.position = new Vector3(0, -0.1f, 0);
            SetColor(floor, new Color(0.08f, 0.1f, 0.16f));
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "BackWall";
            back.transform.SetParent(root.transform, false);
            back.transform.localScale = new Vector3(60, 14, 0.5f);
            back.transform.position = new Vector3(0, 7, -18f);
            SetColor(back, new Color(0.12f, 0.09f, 0.2f));
            // stage
            var stage = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stage.name = "Stage";
            stage.transform.SetParent(root.transform, false);
            stage.transform.localScale = new Vector3(18, 0.8f, 8);
            stage.transform.position = new Vector3(0, 0.4f, -10f);
            SetColor(stage, new Color(0.16f, 0.13f, 0.3f));
            // big auction screen
            var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "BigScreen";
            screen.transform.SetParent(root.transform, false);
            screen.transform.localScale = new Vector3(22, 9, 0.3f);
            screen.transform.position = new Vector3(0, 7.5f, -17f);
            SetColor(screen, new Color(0.05f, 0.06f, 0.1f));
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "ScreenFrame";
            frame.transform.SetParent(root.transform, false);
            frame.transform.localScale = new Vector3(23, 10, 0.2f);
            frame.transform.position = new Vector3(0, 7.5f, -17.2f);
            SetColor(frame, new Color(1f, 0.45f, 0.08f));
            // auctioneer
            var dummy = new PlayerData { id = "auctioneer", name = "Auctioneer", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 1, country = "India" };
            room.Auctioneer = PlayerAvatar.Build(root.transform, dummy, "");
            room.Auctioneer.transform.position = new Vector3(0, 0.8f, -8f);
            room.AuctioneerAnim = room.Auctioneer.gameObject.AddComponent<AvatarAnimator>();
            room.AuctioneerAnim.Bind(room.Auctioneer);
            // 10 team tables in two arcs
            for (int i = 0; i < db.TeamIds.Count; i++) {
                var t = db.Team(db.TeamIds[i]);
                float row = i / 5;
                float col = i % 5;
                float x = (col - 2) * 7.5f;
                float z = 2f + row * 6.5f;
                var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
                table.name = "Table_" + t.id;
                table.transform.SetParent(root.transform, false);
                table.transform.localScale = new Vector3(5, 1.1f, 2.4f);
                table.transform.position = new Vector3(x, 0.55f, z);
                SetColor(table, PlayerAvatar.Hex(t.color) * 0.7f);
                var rep = new PlayerData { id = "rep" + t.id, name = t.shortName + " Rep", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 1, country = "India" };
                var av = PlayerAvatar.Build(root.transform, rep, t.id);
                av.transform.position = new Vector3(x, 0f, z + 2f);
                room._reps.Add(av);
            }
            // stage lights
            if (!performanceMode) {
                for (int i = -1; i <= 1; i += 2) {
                    var spot = new GameObject("Spot");
                    spot.transform.SetParent(root.transform, false);
                    var l = spot.AddComponent<Light>();
                    l.type = LightType.Spot;
                    l.intensity = 6f; l.range = 40f; l.spotAngle = 55f;
                    l.color = new Color(1f, 0.9f, 0.75f);
                    spot.transform.position = new Vector3(i * 8f, 12f, -2f);
                    spot.transform.rotation = Quaternion.Euler(40f, i * -25f, 0);
                }
                var key = new GameObject("KeyLight");
                key.transform.SetParent(root.transform, false);
                var dl = key.AddComponent<Light>();
                dl.type = LightType.Directional; dl.intensity = 0.7f; dl.shadows = LightShadows.Soft;
                key.transform.rotation = Quaternion.Euler(60f, 30f, 0);
            } else {
                var key = new GameObject("KeyLight");
                key.transform.SetParent(root.transform, false);
                var dl = key.AddComponent<Light>();
                dl.type = LightType.Directional; dl.intensity = 1.0f; dl.shadows = LightShadows.None;
                key.transform.rotation = Quaternion.Euler(60f, 30f, 0);
            }
            // featured lot figure spot
            var slot = new GameObject("LotSlot");
            slot.transform.SetParent(root.transform, false);
            slot.transform.position = new Vector3(0, 0.8f, -5.5f);
            room.ScreenSlot = slot.transform;
            return room;
        }
        public PlayerAvatar ShowLot(PlayerData p) {
            foreach (Transform child in ScreenSlot) if (child.name.StartsWith("Avatar_")) Destroy(child.gameObject);
            var av = PlayerAvatar.Build(ScreenSlot, p, p.team != null && p.team != "" ? p.team : "");
            av.transform.localScale = Vector3.one * 1.6f;
            return av;
        }
        public void Gavel() { if (AuctioneerAnim != null) AuctioneerAnim.PlayClip("gavel", 0.7f); }
        public void CelebrateRep(string teamId) {
            int i = GameDatabase.I.TeamIds.IndexOf(teamId);
            if (i >= 0 && i < _reps.Count) {
                var anim = _reps[i].gameObject.GetComponent<AvatarAnimator>();
                if (anim == null) { anim = _reps[i].gameObject.AddComponent<AvatarAnimator>(); anim.Bind(_reps[i]); }
                anim.PlayClip("celebrate", 1.6f);
            }
        }
        private static void SetColor(GameObject go, Color c) {
            var mr = go.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader); m.color = c; mr.sharedMaterial = m;
        }
    }
}
