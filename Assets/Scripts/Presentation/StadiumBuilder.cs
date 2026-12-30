using UnityEngine;
using UnityEngine.UI;

namespace ECricket {
    /// Procedural 3D stadium: striped real-grass outfield, textured pitch, boundary rope,
    /// sponsor ad boards with real text, sightscreens, LED scoreboard, roofed two-tier stands,
    /// 6 floodlight towers. Performance-aware (fewer stand steps / ads in perf mode).
    public class StadiumBuilder : MonoBehaviour {
        public Transform CrowdAnchor;
        public Transform PitchCentre;
        public Vector3 BatEndPos { get { return PitchCentre != null ? PitchCentre.position + new Vector3(0, 0, 9.5f) : Vector3.zero; } }
        public Vector3 BowlEndPos { get { return PitchCentre != null ? PitchCentre.position + new Vector3(0, 0, -9.5f) : Vector3.zero; } }

        private static readonly string[] Sponsors = {
            "ECRICKET MANAGER™", "IPL 2026", "ECRICKET TV", "MANAGER PRO", "CRICKET CAPTAIN", "IPL 2026"
        };

        public static StadiumBuilder Build(Transform parent, string venue, bool performanceMode) {
            var root = new GameObject("Stadium_" + (venue ?? "Venue"));
            root.transform.SetParent(parent, false);
            var sb = root.AddComponent<StadiumBuilder>();

            // ---- outfield: striped mowed grass (procedural texture)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "Outfield";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(130, 0.05f, 130);
            ground.transform.position = new Vector3(0, -0.03f, 0);
            SetTextured(ground, GrassTexture(), Color.white);

            // ---- pitch strip: textured tan
            var pitch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pitch.name = "Pitch";
            pitch.transform.SetParent(root.transform, false);
            pitch.transform.localScale = new Vector3(3.05f, 0.02f, 20.12f);
            pitch.transform.position = new Vector3(0, 0.01f, 0);
            SetTextured(pitch, PitchTexture(), Color.white);
            sb.PitchCentre = pitch.transform;

            // ---- creases + stumps + bails
            for (int i = -1; i <= 1; i += 2) {
                var crease = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crease.name = "Crease" + i;
                crease.transform.SetParent(root.transform, false);
                crease.transform.localScale = new Vector3(2.64f, 0.005f, 0.06f);
                crease.transform.position = new Vector3(0, 0.025f, 9.7f * i);
                SetColor(crease, Color.white);
            }
            for (int end = 0; end < 2; end++) {
                float z = end == 0 ? 10.0f : -10.0f;
                for (int s = -1; s <= 1; s++) {
                    var stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stump.name = "Stump";
                    stump.transform.SetParent(root.transform, false);
                    stump.transform.localScale = new Vector3(0.035f, 0.36f, 0.035f);
                    stump.transform.position = new Vector3(0.11f * s, 0.18f, z);
                    SetColor(stump, new Color(0.9f, 0.85f, 0.6f));
                }
                var bail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bail.name = "Bail";
                bail.transform.SetParent(root.transform, false);
                bail.transform.localScale = new Vector3(0.24f, 0.02f, 0.03f);
                bail.transform.position = new Vector3(0, 0.375f, z);
                SetColor(bail, new Color(0.95f, 0.9f, 0.7f));
            }

            // ---- boundary rope
            var rope = new GameObject("Rope");
            rope.transform.SetParent(root.transform, false);
            var lr = rope.AddComponent<LineRenderer>();
            lr.positionCount = 73;
            lr.startWidth = 0.14f; lr.endWidth = 0.14f;
            lr.material = new Material(ECricket.SafeShader.Get("Universal Render Pipeline/Unlit", "Unlit/Color", "UI/Default"));
            lr.material.color = Color.white;
            for (int i = 0; i < 73; i++) {
                float a = i / 72f * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Sin(a) * 58f, 0.1f, Mathf.Cos(a) * 58f));
            }

            // ---- sightscreens
            for (int i = -1; i <= 1; i += 2) {
                var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
                screen.name = "Sightscreen";
                screen.transform.SetParent(root.transform, false);
                screen.transform.localScale = new Vector3(11, 3.4f, 0.4f);
                screen.transform.position = new Vector3(0, 1.9f, i * 62f);
                SetColor(screen, new Color(0.96f, 0.96f, 0.96f));
                var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
                frame.name = "ScreenFrame";
                frame.transform.SetParent(root.transform, false);
                frame.transform.localScale = new Vector3(11.6f, 4.0f, 0.3f);
                frame.transform.position = new Vector3(0, 1.9f, i * 62.3f);
                SetColor(frame, new Color(0.16f, 0.18f, 0.24f));
            }

            // ---- stands: SEGMENTED RING TIERS. A solid scaled cylinder is a FULL disk
            //      (radius = half its width) whose top cap hides the entire field from any
            //      elevated camera — the v1.0 "grey plane over the ground" bug. Tiers are
            //      built from arc boxes arranged in a ring so the bowl stays hollow.
            int tiers = performanceMode ? 6 : 9;
            int segs = performanceMode ? 24 : 36;
            float tierDepth = 2.6f, tierRise = 1.5f, firstR = 64f;
            for (int tier = 0; tier < tiers; tier++) {
                float r0 = firstR + tier * tierDepth;
                float baseY = -0.5f + tier * tierRise;
                bool dark = (tier % 2) == 0;
                for (int sIdx = 0; sIdx < segs; sIdx++) {
                    float a = (sIdx + 0.5f) / segs * Mathf.PI * 2f;
                    float midR = r0 + tierDepth * 0.5f;
                    float chord = 2f * midR * Mathf.Tan(Mathf.PI / segs) * 1.06f;
                    var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    seg.name = "StandT" + tier;
                    seg.transform.SetParent(root.transform, false);
                    seg.transform.localScale = new Vector3(chord, tierRise, tierDepth);
                    seg.transform.position = new Vector3(Mathf.Sin(a) * midR, baseY + tierRise * 0.5f, Mathf.Cos(a) * midR);
                    seg.transform.rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 180f, 0f);
                    SetColor(seg, dark ? new Color(0.20f, 0.22f, 0.29f) : new Color(0.25f, 0.27f, 0.35f));
                }
            }
            // roof: ring of slabs floating over the top tier, sloping toward the field
            float topR = firstR + tiers * tierDepth;
            float roofY = -0.5f + tiers * tierRise + 3.2f;
            for (int sIdx = 0; sIdx < segs; sIdx++) {
                float a = (sIdx + 0.5f) / segs * Mathf.PI * 2f;
                float midR = topR + 1.2f;
                float chord = 2f * midR * Mathf.Tan(Mathf.PI / segs) * 1.08f;
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "RoofSeg";
                slab.transform.SetParent(root.transform, false);
                slab.transform.localScale = new Vector3(chord, 0.3f, tierDepth + 3.2f);
                slab.transform.position = new Vector3(Mathf.Sin(a) * midR, roofY, Mathf.Cos(a) * midR);
                slab.transform.rotation = Quaternion.Euler(10f, a * Mathf.Rad2Deg + 180f, 0f);
                SetColor(slab, new Color(0.10f, 0.12f, 0.17f));
            }

            // ---- 6 floodlight towers with glow panels
            for (int i = 0; i < 6; i++) {
                float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                var tower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tower.name = "Floodlight";
                tower.transform.SetParent(root.transform, false);
                tower.transform.localScale = new Vector3(0.8f, 17f, 0.8f);
                tower.transform.position = new Vector3(Mathf.Sin(a) * 78f, 8.5f, Mathf.Cos(a) * 78f);
                SetColor(tower, new Color(0.5f, 0.52f, 0.55f));
                var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = "LightPanel";
                panel.transform.SetParent(root.transform, false);
                panel.transform.localScale = new Vector3(3.6f, 2.4f, 0.3f);
                panel.transform.position = new Vector3(Mathf.Sin(a) * 78f, 17.5f, Mathf.Cos(a) * 78f);
                panel.transform.LookAt(new Vector3(0, 0, 0));
                SetUnlit(panel, new Color(1f, 1f, 0.94f));
            }

            // ---- sponsor ad boards with real text
            int ads = performanceMode ? 16 : 32;
            for (int i = 0; i < ads; i++) {
                float a = i / (float)ads * Mathf.PI * 2f;
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.name = "AdBoard";
                board.transform.SetParent(root.transform, false);
                board.transform.localScale = new Vector3(9f, 0.9f, 0.2f);
                board.transform.position = new Vector3(Mathf.Sin(a) * 60.5f, 0.55f, Mathf.Cos(a) * 60.5f);
                board.transform.LookAt(new Vector3(0, 0.55f, 0));
                SetColor(board, new Color(0.07f, 0.09f, 0.15f));
                var txtGo = new GameObject("AdText");
                txtGo.transform.SetParent(board.transform, false);
                txtGo.transform.localPosition = new Vector3(0, 0, 0.12f);
                var tm = txtGo.AddComponent<TextMesh>();
                tm.text = Sponsors[i % Sponsors.Length];
                tm.font = UIFactory.DefaultFont();
                tm.fontSize = 42;
                tm.characterSize = 0.09f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = i % 2 == 0 ? new Color(1f, 0.62f, 0.2f) : Color.white;
                var mr = txtGo.GetComponent<MeshRenderer>();
                if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;
            }

            // ---- LED scoreboard tower (behind the north sightscreen)
            var sbTower = new GameObject("Scoreboard");
            sbTower.transform.SetParent(root.transform, false);
            sbTower.transform.position = new Vector3(0, 0, 66f);
            for (int s = -1; s <= 1; s += 2) {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = "SBLeg";
                leg.transform.SetParent(sbTower.transform, false);
                leg.transform.localScale = new Vector3(0.5f, 10f, 0.5f);
                leg.transform.localPosition = new Vector3(s * 4.5f, 5f, 0);
                SetColor(leg, new Color(0.35f, 0.37f, 0.42f));
            }
            var sbPanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sbPanel.name = "SBPanel";
            sbPanel.transform.SetParent(sbTower.transform, false);
            sbPanel.transform.localScale = new Vector3(13f, 5.5f, 0.4f);
            sbPanel.transform.localPosition = new Vector3(0, 8.2f, 0);
            SetColor(sbPanel, new Color(0.04f, 0.05f, 0.09f));
            var sbCvGo = new GameObject("SBCanvas", typeof(Canvas), typeof(CanvasScaler));
            sbCvGo.transform.SetParent(sbTower.transform, false);
            var sbCv = sbCvGo.GetComponent<Canvas>();
            sbCv.renderMode = RenderMode.WorldSpace;
            sbCv.worldCamera = Camera.main;
            var sbScaler = sbCvGo.GetComponent<CanvasScaler>();
            sbScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sbScaler.referenceResolution = new Vector2(1000, 400);
            var sbRt = sbCvGo.GetComponent<RectTransform>();
            sbRt.sizeDelta = new Vector2(1000, 400);
            sbRt.localScale = Vector3.one * 0.0118f;
            sbRt.localPosition = new Vector3(0, 8.2f, 0.3f);
            sbRt.localRotation = Quaternion.Euler(0, 180f, 0);   // face the field centre
            var sbT1 = UIFactory.Label(sbCvGo.transform, "t1", "IPL 2026", 90, TextAnchor.MiddleCenter, UIFactory.Accent);
            UIFactory.Place(sbT1, new Vector2(0, 0.52f), Vector2.one, Vector2.zero, Vector2.zero);
            var sbT2 = UIFactory.Label(sbCvGo.transform, "t2", (venue ?? "") + "  ·  ECRICKET MANAGER™", 46, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Place(sbT2, new Vector2(0, 0.06f), new Vector2(1, 0.5f), Vector2.zero, Vector2.zero);

            // ---- lighting (performance-aware)
            if (!performanceMode) {
                var sun = new GameObject("SunLight");
                sun.transform.SetParent(root.transform, false);
                var dl = sun.AddComponent<Light>();
                dl.type = LightType.Directional;
                dl.color = new Color(1f, 0.96f, 0.9f);
                dl.intensity = 1.1f;
                sun.transform.rotation = Quaternion.Euler(55f, 40f, 0);
                dl.shadows = LightShadows.Soft;
            } else {
                var sun = new GameObject("SunLight");
                sun.transform.SetParent(root.transform, false);
                var dl = sun.AddComponent<Light>();
                dl.type = LightType.Directional; dl.intensity = 1.0f; dl.shadows = LightShadows.None;
                sun.transform.rotation = Quaternion.Euler(60f, 40f, 0);
            }
            var crowdAnchor = new GameObject("CrowdAnchor");
            crowdAnchor.transform.SetParent(root.transform, false);
            sb.CrowdAnchor = crowdAnchor.transform;
            return sb;
        }

        /// Mowed-stripe grass: alternating green bands + blade noise.
        private static Texture2D GrassTexture() {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var rng = new System.Random(2026);
            for (int y = 0; y < S; y++) {
                bool band = ((y / 16) % 2) == 0;
                for (int x = 0; x < S; x++) {
                    float n = (float)(rng.NextDouble() * 0.10 - 0.05);
                    float g = band ? 0.46f : 0.38f;
                    var c = new Color(0.16f + n, g + n, 0.15f + n * 0.5f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        /// Worn tan pitch with subtle variance.
        private static Texture2D PitchTexture() {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var rng = new System.Random(7);
            for (int y = 0; y < S; y++) {
                for (int x = 0; x < S; x++) {
                    float n = (float)(rng.NextDouble() * 0.10 - 0.05);
                    tex.SetPixel(x, y, new Color(0.76f + n, 0.70f + n, 0.50f + n));
                }
            }
            tex.Apply();
            return tex;
        }

        private static void SetTextured(GameObject go, Texture2D tex, Color tint) {
            var mr = go.GetComponent<MeshRenderer>();
            var shader = ECricket.SafeShader.Get("Universal Render Pipeline/Lit", "Standard", "UI/Default");
            var m = new Material(shader);
            m.color = tint;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); else m.mainTexture = tex;
            mr.sharedMaterial = m;
        }

        private static void SetUnlit(GameObject go, Color c) {
            var mr = go.GetComponent<MeshRenderer>();
            var shader = ECricket.SafeShader.Get("Universal Render Pipeline/Unlit", "Unlit/Color", "UI/Default");
            var m = new Material(shader); m.color = c; mr.sharedMaterial = m;
        }

        private static void SetColor(GameObject go, Color c) {
            var mr = go.GetComponent<MeshRenderer>();
            var shader = ECricket.SafeShader.Get("Universal Render Pipeline/Lit", "Standard", "UI/Default");
            var m = new Material(shader);
            m.color = c;
            mr.sharedMaterial = m;
        }
    }
}
