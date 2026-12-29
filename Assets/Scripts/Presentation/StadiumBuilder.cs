using UnityEngine;

namespace ECricket {
    /// Procedural 3D stadium: ground, pitch, boundary, stands, floodlights, sightscreens, ad boards.
    public class StadiumBuilder : MonoBehaviour {
        public Transform CrowdAnchor;
        public Transform PitchCentre;
        public Vector3 BatEndPos { get { return PitchCentre != null ? PitchCentre.position + new Vector3(0, 0, 9.5f) : Vector3.zero; } }
        public Vector3 BowlEndPos { get { return PitchCentre != null ? PitchCentre.position + new Vector3(0, 0, -9.5f) : Vector3.zero; } }

        public static StadiumBuilder Build(Transform parent, string venue, bool performanceMode) {
            var root = new GameObject("Stadium_" + (venue ?? "Venue"));
            root.transform.SetParent(parent, false);
            var sb = root.AddComponent<StadiumBuilder>();

            // Ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "Outfield";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(70, 0.05f, 70);
            ground.transform.position = new Vector3(0, -0.03f, 0);
            SetColor(ground, new Color(0.16f, 0.42f, 0.16f));

            // Pitch strip
            var pitch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pitch.name = "Pitch";
            pitch.transform.SetParent(root.transform, false);
            pitch.transform.localScale = new Vector3(3.05f, 0.02f, 20.12f);
            pitch.transform.position = new Vector3(0, 0.01f, 0);
            SetColor(pitch, new Color(0.78f, 0.72f, 0.52f));
            sb.PitchCentre = pitch.transform;

            // Crease lines
            for (int i = -1; i <= 1; i += 2) {
                var crease = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crease.name = "Crease" + i;
                crease.transform.SetParent(root.transform, false);
                crease.transform.localScale = new Vector3(2.64f, 0.005f, 0.06f);
                crease.transform.position = new Vector3(0, 0.025f, 9.7f * i);
                SetColor(crease, Color.white);
            }
            // Stumps both ends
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
            }
            // Boundary rope
            var rope = new GameObject("Rope");
            rope.transform.SetParent(root.transform, false);
            var lr = rope.AddComponent<LineRenderer>();
            lr.positionCount = 73;
            lr.startWidth = 0.12f; lr.endWidth = 0.12f;
            lr.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            if (lr.material == null || lr.material.shader == null) lr.material = new Material(Shader.Find("Unlit/Color"));
            lr.material.color = Color.white;
            for (int i = 0; i < 73; i++) {
                float a = i / 72f * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Sin(a) * 58f, 0.1f, Mathf.Cos(a) * 58f));
            }
            // Sightscreens
            for (int i = -1; i <= 1; i += 2) {
                var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
                screen.name = "Sightscreen";
                screen.transform.SetParent(root.transform, false);
                screen.transform.localScale = new Vector3(10, 3.2f, 0.4f);
                screen.transform.position = new Vector3(0, 1.7f, i * 62f);
                SetColor(screen, new Color(0.95f, 0.95f, 0.95f));
            }
            // Stands (stepped rings)
            int steps = performanceMode ? 6 : 10;
            for (int step = 0; step < steps; step++) {
                float radius = 64f + step * 2.4f;
                float height = 1.5f + step * 1.35f;
                var stand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stand.name = "Stand" + step;
                stand.transform.SetParent(root.transform, false);
                stand.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
                stand.transform.position = new Vector3(0, height * 0.5f - 1.2f, 0);
                SetColor(stand, new Color(0.22f, 0.24f, 0.3f));
            }
            // Floodlight towers x4
            for (int i = 0; i < 4; i++) {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                var tower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tower.name = "Floodlight";
                tower.transform.SetParent(root.transform, false);
                tower.transform.localScale = new Vector3(0.8f, 17f, 0.8f);
                tower.transform.position = new Vector3(Mathf.Sin(a) * 78f, 8.5f, Mathf.Cos(a) * 78f);
                SetColor(tower, new Color(0.5f, 0.52f, 0.55f));
                var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = "LightPanel";
                panel.transform.SetParent(root.transform, false);
                panel.transform.localScale = new Vector3(3.4f, 2.2f, 0.3f);
                panel.transform.position = new Vector3(Mathf.Sin(a) * 78f, 17.5f, Mathf.Cos(a) * 78f);
                panel.transform.LookAt(new Vector3(0, 0, 0));
                SetColor(panel, new Color(1f, 1f, 0.92f));
            }
            // Ad boards around boundary
            int ads = performanceMode ? 16 : 32;
            for (int i = 0; i < ads; i++) {
                float a = i / (float)ads * Mathf.PI * 2f;
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.name = "AdBoard";
                board.transform.SetParent(root.transform, false);
                board.transform.localScale = new Vector3(9f, 0.9f, 0.2f);
                board.transform.position = new Vector3(Mathf.Sin(a) * 60.5f, 0.55f, Mathf.Cos(a) * 60.5f);
                board.transform.LookAt(new Vector3(0, 0.55f, 0));
                SetColor(board, new Color(0.1f, 0.12f, 0.2f));
            }
            // Lighting (performance-aware)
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

        private static void SetColor(GameObject go, Color c) {
            var mr = go.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader);
            m.color = c;
            mr.sharedMaterial = m;
        }
    }
}
