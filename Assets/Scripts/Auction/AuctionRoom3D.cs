using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    /// Premium 3D auction hall: glossy two-tone floor, stage with podium + auctioneer,
    /// 10 franchise tables (nameplates + bid paddles + seated reps), giant LED main screen
    /// (live lot info) and side LED walls (standings), vertical light strips,
    /// cinematic intro/lot camera. Same public API as the original room + extras.
    public class AuctionRoom3D : MonoBehaviour {
        public Transform ScreenSlot;
        public PlayerAvatar Auctioneer;
        public AvatarAnimator AuctioneerAnim;
        private List<PlayerAvatar> _reps = new List<PlayerAvatar>();
        private Dictionary<string, Transform> _paddles = new Dictionary<string, Transform>();
        private TextMesh _mainName, _mainBid, _mainLeader;
        private TextMesh _sideRecord;

        public static AuctionRoom3D Build(Transform parent, bool performanceMode) {
            var root = new GameObject("AuctionRoom");
            root.transform.SetParent(parent, false);
            var room = root.AddComponent<AuctionRoom3D>();
            var db = GameDatabase.I;

            // ---- floor: dark glossy slab + center carpet + edge strips
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localScale = new Vector3(64, 0.2f, 44);
            floor.transform.position = new Vector3(0, -0.1f, 0);
            SetColor(floor, new Color(0.07f, 0.085f, 0.14f));
            var carpet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            carpet.name = "Carpet";
            carpet.transform.SetParent(root.transform, false);
            carpet.transform.localScale = new Vector3(30, 0.06f, 30);
            carpet.transform.position = new Vector3(0, 0.015f, -1f);
            SetColor(carpet, new Color(0.13f, 0.10f, 0.24f));
            for (int s = -1; s <= 1; s += 2) {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "FloorStrip";
                strip.transform.SetParent(root.transform, false);
                strip.transform.localScale = new Vector3(0.5f, 0.03f, 40f);
                strip.transform.position = new Vector3(s * 12f, 0.012f, 0);
                SetUnlit(strip, new Color(1f, 0.45f, 0.08f));
            }

            // ---- back wall + vertical light strips
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "BackWall";
            back.transform.SetParent(root.transform, false);
            back.transform.localScale = new Vector3(84, 26, 0.5f);
            back.transform.position = new Vector3(0, 13, -18.8f);
            SetColor(back, new Color(0.10f, 0.08f, 0.18f));
            for (int sSide = -1; sSide <= 1; sSide += 2) {
                var swall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                swall.name = "RoomWall";
                swall.transform.SetParent(root.transform, false);
                swall.transform.localScale = new Vector3(0.5f, 26, 44f);
                swall.transform.position = new Vector3(sSide * 33f, 13, -2f);
                SetColor(swall, new Color(0.08f, 0.07f, 0.15f));
            }
            var ceil = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceil.name = "Ceiling";
            ceil.transform.SetParent(root.transform, false);
            ceil.transform.localScale = new Vector3(68, 0.4f, 46f);
            ceil.transform.position = new Vector3(0, 16.5f, -1f);
            SetColor(ceil, new Color(0.05f, 0.05f, 0.10f));
            for (int i = -4; i <= 4; i++) {
                if (Mathf.Abs(i) == 1) continue;   // clear of the main screen
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "WallStrip";
                strip.transform.SetParent(root.transform, false);
                strip.transform.localScale = new Vector3(0.35f, 13f, 0.15f);
                strip.transform.position = new Vector3(i * 5.6f, 8f, -18.1f);
                SetUnlit(strip, Mathf.Abs(i) % 2 == 0 ? new Color(1f, 0.45f, 0.08f) : new Color(0.25f, 0.7f, 1f));
            }

            // ---- stage + podium
            var stage = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stage.name = "Stage";
            stage.transform.SetParent(root.transform, false);
            stage.transform.localScale = new Vector3(18, 0.8f, 8);
            stage.transform.position = new Vector3(0, 0.4f, -10f);
            SetColor(stage, new Color(0.15f, 0.12f, 0.28f));
            var stageEdge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stageEdge.name = "StageEdge";
            stageEdge.transform.SetParent(root.transform, false);
            stageEdge.transform.localScale = new Vector3(18.4f, 0.12f, 8.4f);
            stageEdge.transform.position = new Vector3(0, 0.83f, -10f);
            SetUnlit(stageEdge, new Color(1f, 0.45f, 0.08f));
            var podium = GameObject.CreatePrimitive(PrimitiveType.Cube);
            podium.name = "Podium";
            podium.transform.SetParent(root.transform, false);
            podium.transform.localScale = new Vector3(2.4f, 1.15f, 1.5f);
            podium.transform.position = new Vector3(0, 1.38f, -8.4f);
            SetColor(podium, new Color(0.09f, 0.10f, 0.18f));
            var podiumPlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            podiumPlate.name = "PodiumPlate";
            podiumPlate.transform.SetParent(root.transform, false);
            podiumPlate.transform.localScale = new Vector3(1.8f, 0.5f, 0.1f);
            podiumPlate.transform.position = new Vector3(0, 1.55f, -7.6f);
            SetUnlit(podiumPlate, new Color(1f, 0.45f, 0.08f));

            // ---- giant main LED screen (world-space text: live lot)
            var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "BigScreen";
            screen.transform.SetParent(root.transform, false);
            screen.transform.localScale = new Vector3(23, 10, 0.3f);
            screen.transform.position = new Vector3(0, 8.2f, -17.2f);
            SetColor(screen, new Color(0.03f, 0.04f, 0.08f));
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "ScreenFrame";
            frame.transform.SetParent(root.transform, false);
            frame.transform.localScale = new Vector3(24, 11, 0.2f);
            frame.transform.position = new Vector3(0, 8.2f, -17.4f);
            SetColor(frame, new Color(1f, 0.45f, 0.08f));
            room.BuildScreenTexts();

            // ---- side LED walls
            for (int s = -1; s <= 1; s += 2) {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "SideScreen";
                wall.transform.SetParent(root.transform, false);
                wall.transform.localScale = new Vector3(9f, 6f, 0.3f);
                wall.transform.position = new Vector3(s * 17f, 5.5f, -17.2f);
                wall.transform.rotation = Quaternion.Euler(0f, -s * 28f, 0f);   // front face toward the room centre (mirrored text otherwise)
                SetColor(wall, new Color(0.04f, 0.05f, 0.10f));
                // Texts float just in front of each wall with the SAME orientation as the
                // main LED texts (parented to the room root, unrotated) — that orientation
                // is proven readable; inheriting the wall tilt mirrored them.
                var t1 = TextOn(root.transform, "side" + s, s < 0 ? "IPL AUCTION" : "RECORD BID", 60, new Color(1f, 0.62f, 0.2f));
                t1.transform.position = new Vector3(s * 15.6f, 7.4f, -16.6f);
                t1.transform.localScale = Vector3.one * 0.065f;
                var t2 = TextOn(root.transform, "side2" + s, s < 0 ? "SEASON 2026" : "—", 46, Color.white);
                t2.transform.position = new Vector3(s * 15.6f, 4.7f, -16.6f);
                t2.transform.localScale = Vector3.one * 0.05f;
                if (s > 0) room._sideRecord = t2;
            }

            // ---- auctioneer behind the podium
            var dummy = new PlayerData { id = "auctioneer", name = "Auctioneer", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 1, country = "India" };
            room.Auctioneer = PlayerAvatar.Build(root.transform, dummy, "");
            room.Auctioneer.transform.position = new Vector3(0, 0.8f, -9.2f);
            room.AuctioneerAnim = room.Auctioneer.gameObject.AddComponent<AvatarAnimator>();
            room.AuctioneerAnim.Bind(room.Auctioneer);

            // ---- 10 franchise tables (two arcs facing the stage) + reps + paddles
            for (int i = 0; i < db.TeamIds.Count; i++) {
                var t = db.Team(db.TeamIds[i]);
                float row = i / 5;
                float col = i % 5;
                float x = (col - 2) * 7.5f;
                float z = 2.5f + row * 6.5f;
                var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
                table.name = "Table_" + t.id;
                table.transform.SetParent(root.transform, false);
                table.transform.localScale = new Vector3(5, 0.25f, 2.4f);
                table.transform.position = new Vector3(x, 1.0f, z);
                SetColor(table, PlayerAvatar.Hex(t.color) * 0.85f);
                for (int leg = 0; leg < 2; leg++) {
                    var l = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    l.name = "Leg";
                    l.transform.SetParent(root.transform, false);
                    l.transform.localScale = new Vector3(0.4f, 1.0f, 2.2f);
                    l.transform.position = new Vector3(x + (leg == 0 ? -2.1f : 2.1f), 0.5f, z);
                    SetColor(l, new Color(0.08f, 0.09f, 0.15f));
                }
                // nameplate (faces the stage)
                var plate = TextOn(table.transform, "plate", t.shortName, 60, Color.white);
                plate.transform.localPosition = new Vector3(0, 0.35f, -1.25f);
                plate.transform.localScale = Vector3.one * 0.045f;
                // representative (seated behind the table)
                var rep = new PlayerData { id = "rep" + t.id, name = t.shortName + " Rep", roleStr = "Batter", batHand = "R", bowlTypeStr = "none", scout = 1, country = "India" };
                var av = PlayerAvatar.Build(root.transform, rep, t.id);
                av.transform.position = new Vector3(x, 0f, z + 2.2f);
                room._reps.Add(av);
                // bidding paddle
                var stick = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stick.name = "PaddleStick_" + t.id;
                stick.transform.SetParent(root.transform, false);
                stick.transform.localScale = new Vector3(0.08f, 1.1f, 0.08f);
                stick.transform.position = new Vector3(x + 1.6f, 0.55f, z + 1.9f);
                SetColor(stick, new Color(0.85f, 0.72f, 0.4f));
                var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade.name = "Paddle_" + t.id;
                blade.transform.SetParent(root.transform, false);
                blade.transform.localScale = new Vector3(0.7f, 0.9f, 0.1f);
                blade.transform.position = new Vector3(x + 1.6f, 1.5f, z + 1.9f);
                SetUnlit(blade, PlayerAvatar.Hex(t.color));
                room._paddles[t.id] = blade.transform;
            }

            // ---- stage lights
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

            // ---- featured lot figure spot + cinematic camera
            var slot = new GameObject("LotSlot");
            slot.transform.SetParent(root.transform, false);
            slot.transform.position = new Vector3(0, 0.8f, -4.6f);
            room.ScreenSlot = slot.transform;
            if (Camera.main != null && Camera.main.GetComponent<AuctionCinematic>() == null) {
                Camera.main.gameObject.AddComponent<AuctionCinematic>();
            }
            return room;
        }

        // ---------- LED screen text ----------
        private void BuildScreenTexts() {
            var nameT = TextOn(null, "LEDName", "IPL AUCTION 2026", 64, new Color(1f, 0.62f, 0.2f));
            nameT.transform.SetParent(transform, false);
            nameT.transform.position = new Vector3(0, 3.3f, -16.9f);
            nameT.transform.localScale = Vector3.one * 0.13f;
            _mainName = nameT;
            var bidT = TextOn(null, "LEDBid", "BASE —", 80, Color.white);
            bidT.transform.SetParent(transform, false);
            bidT.transform.position = new Vector3(0, 1.1f, -16.9f);
            bidT.transform.localScale = Vector3.one * 0.16f;
            _mainBid = bidT;
            var leadT = TextOn(null, "LEDLeader", "First lot coming up", 52, new Color(0.55f, 0.85f, 1f));
            leadT.transform.SetParent(transform, false);
            leadT.transform.position = new Vector3(0, -1.6f, -16.9f);
            leadT.transform.localScale = Vector3.one * 0.10f;
            _mainLeader = leadT;
        }

        private static TextMesh TextOn(Transform parent, string name, string text, int fontSize, Color c) {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.font = UIFactory.DefaultFont(); tm.fontSize = fontSize;
            tm.characterSize = 1f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = c;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;
            return tm;
        }

        public void SetLotScreen(string playerName, string bidLine, string leaderLine, string profileLine) {
            if (_mainName != null) _mainName.text = playerName != null && playerName != "" ? playerName : "IPL AUCTION 2026";
            if (_mainBid != null) _mainBid.text = bidLine != null && bidLine != "" ? bidLine : "BASE —";
            if (_mainLeader != null) _mainLeader.text = leaderLine != null && leaderLine != "" ? leaderLine : (profileLine ?? "");
        }
        public void SetStandings(string recordLine) { if (_sideRecord != null) _sideRecord.text = recordLine ?? "—"; }

        public PlayerAvatar ShowLot(PlayerData p) {
            foreach (Transform child in ScreenSlot) if (child.name.StartsWith("Avatar_")) Destroy(child.gameObject);
            var av = PlayerAvatar.Build(ScreenSlot, p, p.team != null && p.team != "" ? p.team : "");
            av.transform.localScale = Vector3.one * 1.6f;
            var cine = Camera.main != null ? Camera.main.GetComponent<AuctionCinematic>() : null;
            if (cine != null) cine.Punch();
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

        /// Franchise rep raises the bid paddle for a moment.
        public void RaisePaddle(string teamId) {
            Transform blade;
            if (!_paddles.TryGetValue(teamId, out blade) || blade == null) return;
            StartCoroutine(PaddleWave(blade));
        }
        private IEnumerator PaddleWave(Transform blade) {
            Vector3 baseP = blade.localPosition;
            float t = 0f;
            while (t < 0.25f) { t += Time.deltaTime; blade.localPosition = baseP + Vector3.up * Mathf.Clamp01(t / 0.25f) * 1.3f; yield return null; }
            yield return new WaitForSeconds(1.1f);
            t = 0f;
            while (t < 0.25f) { t += Time.deltaTime; blade.localPosition = baseP + Vector3.up * (1f - Mathf.Clamp01(t / 0.25f)) * 1.3f; yield return null; }
            blade.localPosition = baseP;
        }

        private static void SetColor(GameObject go, Color c) {
            var mr = go.GetComponent<MeshRenderer>();
            var shader = ECricket.SafeShader.Get("Universal Render Pipeline/Lit", "Standard", "UI/Default");
            var m = new Material(shader); m.color = c; mr.sharedMaterial = m;
        }
        private static void SetUnlit(GameObject go, Color c) {
            var mr = go.GetComponent<MeshRenderer>();
            var shader = ECricket.SafeShader.Get("Universal Render Pipeline/Unlit", "Unlit/Color", "UI/Default");
            var m = new Material(shader); m.color = c; mr.sharedMaterial = m;
        }
    }

    /// Cinematic auction camera: sweeping intro, gentle float, punch-in on each lot.
    public class AuctionCinematic : MonoBehaviour {
        private float _t;
        private float _punch;
        public void Punch() { _punch = 1.6f; }
        private void Update() {
            if (Camera.main == null) return;
            _t += Time.deltaTime;
            _punch = Mathf.Max(0f, _punch - Time.deltaTime);
            var cam = Camera.main.transform;
            Vector3 want;
            if (_t < 6f) {
                // cinematic intro sweep: low side shot glides to the TV position
                float p = Mathf.Clamp01(_t / 6f);
                want = Vector3.Lerp(new Vector3(17f, 2.4f, 8f), new Vector3(0f, 5.4f, 12.6f), p * p);
            } else {
                float a = Mathf.Sin((_t - 6f) * 0.16f) * 1.5f;
                float b = Mathf.Sin((_t - 6f) * 0.11f) * 0.45f;
                want = new Vector3(a, 5.4f + b, 12.6f - (_punch > 0f ? 2.0f * Mathf.Clamp01(_punch / 1.6f) : 0f));
            }
            cam.position = Vector3.Lerp(cam.position, want, Time.deltaTime * 1.6f);
            cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(new Vector3(0, 3.0f, -7f) - cam.position), Time.deltaTime * 1.8f);
        }
    }
}
