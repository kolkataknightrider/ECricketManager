using System.Collections.Generic;
using UnityEngine;

namespace ECricket {
    /// Visual ball trajectory generator: pre-delivery flight, bounce deviation (swing/seam/spin),
    /// post-contact flight consistent with the resolved outcome. Presentation-only (outcome engine decides).
    public static class BallPhysics {
        /// Full path points for one delivery+shot, ready for animation.
        public static List<Vector3> BuildPath(DeliveryDTO del, ShotDTO shot, BallEvent ev, float bowlQ, Vector3 bowlEnd, Vector3 batEnd, Rng rng) {
            var pts = new List<Vector3>();
            float speed = Mathf.Lerp(del.speedKphMin, del.speedKphMax, bowlQ) * 1000f / 3600f; // m/s
            float lengthFactor; // distance from bowler end where ball pitches (0 = at batter)
            switch (del.length) {
                case "york": lengthFactor = 0.94f; break;
                case "full": lengthFactor = 0.86f; break;
                case "back": lengthFactor = 0.78f; break;
                case "hard": lengthFactor = 0.74f; break;
                case "short": lengthFactor = 0.66f; break;
                default: lengthFactor = 0.8f; break;
            }
            Vector3 start = bowlEnd + Vector3.up * 2.1f;
            float pitchDist = 20.12f * lengthFactor;
            Vector3 pitchPoint = new Vector3(bowlEnd.x, 0.02f, bowlEnd.z + pitchDist);
            // lateral drift in air (swing)
            float swingSign = Mathf.Sign(del.swing);
            float swingMag = Mathf.Abs(del.swing) * 0.9f * (1f - bowlQ * 0.5f);
            Vector3 airDrift = new Vector3(swingSign * swingMag, 0, 0);
            // pre-bounce arc
            int n1 = 26;
            float flightT = pitchDist / speed;
            for (int i = 0; i <= n1; i++) {
                float t = i / (float)n1;
                float y = Mathf.Lerp(start.y, 0.03f, t * t * 0.4f + t * 0.6f) - Mathf.Sin(t * Mathf.PI) * 0.0f;
                y = Mathf.Max(0.03f, Mathf.Lerp(start.y, 0.03f, t) - 0.6f * Mathf.Sin(t * Mathf.PI) * 0.0f);
                Vector3 p = Vector3.Lerp(start, pitchPoint, t);
                p.x += airDrift.x * Mathf.Sin(t * Mathf.PI);
                p.y = Mathf.Lerp(start.y, 0.03f, t);
                pts.Add(p);
            }
            // deviation off pitch: seam/spin
            float devSign = del.name.Contains("Off") || del.name.Contains("Carrom") ? 1f : del.name.Contains("Left") ? -1f : (del.swing >= 0 ? 1f : -1f);
            float dev = (Mathf.Abs(del.swing) * 0.6f + del.seam * 0.4f) * (0.6f + bowlQ * 0.6f);
            Vector3 postDev = new Vector3(devSign * dev, 0, 0);
            // contact point
            Vector3 contact = new Vector3(pitchPoint.x + postDev.x, 0.55f, batEnd.z - 0.3f);
            if (ev != null && ev.wicket && ev.wicketType == WicketType.Bowled) {
                contact = new Vector3(pitchPoint.x + postDev.x * 0.3f, 0.45f, batEnd.z + 0.4f);
            }
            int n2 = 12;
            for (int i = 1; i <= n2; i++) {
                float t = i / (float)n2;
                var p = Vector3.Lerp(pitchPoint + Vector3.up * 0.02f, contact, t);
                p.x += postDev.x * t;
                pts.Add(p);
            }
            // post-contact flight by outcome
            if (ev != null) {
                Vector3 dir = ContactDirection(ev, shot, rng);
                float power = ContactPower(ev, shot);
                float elevation = ev.runsTotal == 6 ? 0.55f : (ev.runsTotal == 4 ? 0.22f : (ev.wicket ? 0.3f : 0.12f));
                if (ev.wicket) elevation = 0.18f;
                Vector3 v = dir.normalized * (6f + power * 26f) + Vector3.up * (3f + elevation * 16f);
                Vector3 pos = contact;
                Vector3 vel = v;
                float dt = 1f / 30f;
                for (int i = 0; i < 90; i++) {
                    vel += Physics.gravity * dt;
                    vel *= 0.995f; // drag
                    pos += vel * dt;
                    if (pos.y < 0.03f) { pos.y = 0.03f; vel.y = -vel.y * 0.45f; vel.x *= 0.7f; vel.z *= 0.7f; }
                    pts.Add(pos);
                    if (pos.magnitude > 75f) break;
                }
            }
            return pts;
        }

        private static Vector3 ContactDirection(BallEvent ev, ShotDTO shot, Rng rng) {
            float zoneDeg = shot != null ? shot.zoneDeg : 0f;
            if (ev.wicket) zoneDeg += rng.Range(-40f, 40f);
            // field coords: 0 deg = straight down the ground (toward bowler), +/- = off/leg
            float rad = zoneDeg * Mathf.Deg2Rad;
            Vector3 towardBowler = new Vector3(0, 0, -1f);
            Vector3 dir = new Vector3(Mathf.Sin(rad), 0, -Mathf.Cos(rad));
            return dir;
        }
        private static float ContactPower(BallEvent ev, ShotDTO shot) {
            if (ev.wicket) return 0.35f;
            switch (ev.runsTotal) {
                case 6: return 1.0f;
                case 4: return 0.82f;
                case 3: return 0.6f;
                case 2: return 0.5f;
                case 1: return 0.3f;
                default: return 0.08f;
            }
        }
        /// Ball speed in m/s at release (for animation pacing).
        public static float ReleaseSpeed(DeliveryDTO del, float bowlQ) {
            return Mathf.Lerp(del.speedKphMin, del.speedKphMax, bowlQ) * 1000f / 3600f;
        }
    }
}
