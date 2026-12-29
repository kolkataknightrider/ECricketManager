using UnityEngine;
using System.Collections;

namespace ECricket {
    /// Wicket/boundary celebrations, match-win scenes and the trophy lift.
    public class CelebrationSystem : MonoBehaviour {
        private CrowdSystem _crowd;
        private CameraDirector _cam;
        public static CelebrationSystem Build(Transform parent, CrowdSystem crowd, CameraDirector cam) {
            var go = new GameObject("Celebrations");
            go.transform.SetParent(parent, false);
            var cs = go.AddComponent<CelebrationSystem>();
            cs._crowd = crowd; cs._cam = cam;
            return cs;
        }
        public void OnWicket(Vector3 pos) {
            if (_crowd != null) _crowd.WicketBurst();
            if (AudioDirector.I != null) AudioDirector.I.Stumps();
            if (AudioDirector.I != null) AudioDirector.I.Roar(0.9f);
            if (_cam != null) _cam.Shake(0.6f);
        }
        public void OnBoundary(bool six, Vector3 pos) {
            if (_crowd != null) { if (six) _crowd.SixBurst(); else _crowd.FourBurst(); }
            if (AudioDirector.I != null) AudioDirector.I.Roar(six ? 1.4f : 1.0f);
            if (_cam != null) _cam.Shake(six ? 0.8f : 0.4f);
        }
        public IEnumerator MatchWinTrophy(System.Action onComplete) {
            if (_crowd != null) _crowd.TrophyConfetti();
            if (AudioDirector.I != null) AudioDirector.I.Roar(1.5f);
            if (_cam != null) _cam.SetPresentationCam();
            yield return new WaitForSeconds(1.2f);
            // team runs in and lifts the procedural trophy
            var trophy = new GameObject("Trophy");
            trophy.transform.SetParent(transform, false);
            trophy.transform.position = new Vector3(0, 1.6f, 0);
            var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cup.transform.SetParent(trophy.transform, false);
            cup.transform.localScale = new Vector3(0.4f, 0.5f, 0.4f);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var gold = new Material(shader); gold.color = new Color(1f, 0.84f, 0.2f); gold.SetFloat("_Metallic", 0.9f); gold.SetFloat("_Smoothness", 0.8f);
            cup.GetComponent<MeshRenderer>().sharedMaterial = gold;
            var baseplate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseplate.transform.SetParent(trophy.transform, false);
            baseplate.transform.localScale = new Vector3(0.5f, 0.12f, 0.5f);
            baseplate.GetComponent<MeshRenderer>().sharedMaterial = gold;
            float t = 0f;
            while (t < 1f) { t += Time.deltaTime; trophy.transform.position = Vector3.Lerp(new Vector3(0, 1.2f, 0), new Vector3(0, 2.6f, 0), Mathf.SmoothStep(0, 1, t)); yield return null; }
            yield return new WaitForSeconds(2.5f);
            Destroy(trophy);
            if (onComplete != null) onComplete();
        }
    }
}
