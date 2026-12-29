using System;

namespace ECricket {
    public enum Role { Batter, Bowler, AllRounder, WKBatter }
    public enum BowlType { None, Fast, FastMed, Medium, OffSpin, LegSpin, LeftOrth, LeftWrist }

    [Serializable]
    public class PlayerStatsDTO {
        public int m, runs;
        public float avg, sr, econ;
        public int wkts;
    }

    /// One player. Career stats are REAL public data (see docs/DATA_SOURCES.md).
    /// form/fitness/morale/contract are live game-state that persists in saves.
    [Serializable]
    public class PlayerData {
        public string id, name, team, country, roleStr, batHand, bowlTypeStr;
        public bool keeper, overseas;
        public int age, scout;
        public float priceCr;                 // auction fee (0 = retained / no fee recorded)
        public PlayerStatsDTO stats;          // real career IPL stats; null => listed as "—"
        // Live state
        public float form = 70f, fitness = 85f, morale = 70f;
        public int contractYearsLeft = 1;
        public int injuredForMatches = 0;
        public int seasonRuns, seasonWickets; // this season's aggregates
        public int seasonInnings, seasonNotOuts, seasonBallsBowled, seasonRunsConceded, seasonOuts;

        [NonSerialized] private Role _role;
        [NonSerialized] private BowlType _bowlType;
        [NonSerialized] private bool _parsed;

        public void Parse() {
            if (_parsed) return;
            Enum.TryParse(roleStr.Replace("WKBatter","WKBatter"), out _role);
            if (roleStr == "WK-Batter") _role = Role.WKBatter;
            _parsed = true;
            _bowlType = ParseBowl(bowlTypeStr);
        }
        private static BowlType ParseBowl(string s) {
            switch (s) {
                case "fast": return BowlType.Fast;
                case "fastMed": return BowlType.FastMed;
                case "med": return BowlType.Medium;
                case "off": return BowlType.OffSpin;
                case "leg": return BowlType.LegSpin;
                case "leftOrth": return BowlType.LeftOrth;
                case "leftWrist": return BowlType.LeftWrist;
                default: return BowlType.None;
            }
        }
        public Role Role { get { Parse(); return _role; } }
        public BowlType Bowl { get { Parse(); return _bowlType; } }
        public bool IsBowler { get { return Bowl != BowlType.None && (Role != Role.Batter); } }
        public bool IsOverseas { get { return overseas; } }
        public bool Available { get { return injuredForMatches <= 0 && fitness > 35f; } }

        public string BowlStyleDisplay {
            get {
                switch (Bowl) {
                    case BowlType.Fast: return batHand == "L" ? "Left-arm Fast" : "Right-arm Fast";
                    case BowlType.FastMed: return batHand == "L" ? "Left-arm Fast-Medium" : "Right-arm Fast-Medium";
                    case BowlType.Medium: return batHand == "L" ? "Left-arm Medium" : "Right-arm Medium";
                    case BowlType.OffSpin: return "Off-Spin (Mystery)";
                    case BowlType.LegSpin: return "Leg-Spin";
                    case BowlType.LeftOrth: return "Left-arm Orthodox";
                    case BowlType.LeftWrist: return "Left-arm Wrist-Spin";
                    default: return "—";
                }
            }
        }
        public string BatStyleDisplay { get { return batHand == "L" ? "Left-hand Bat" : "Right-hand Bat"; } }

        // ---- Ratings (0-100) used by AI/sim. Scout tier = editorial game rating, NOT a fake stat.
        public float BatRating {
            get {
                float baseR = 32f + scout * 10f;
                if (stats != null) {
                    baseR += Mathf01(stats.runs / 2500f) * 12f;
                    baseR += Mathf01((stats.sr - 100f) / 80f) * 8f;
                    baseR += Mathf01(stats.avg / 45f) * 8f;
                }
                float f = 0.9f + form / 500f;
                if (fitness < 40f) f *= 0.85f; else if (fitness < 60f) f *= 0.94f;
                return Clamp(baseR * f, 25f, 97f);
            }
        }
        public float BowlRating {
            get {
                if (Bowl == BowlType.None) return 15f;
                float baseR = 30f + scout * 10f;
                if (stats != null && stats.wkts > 0) {
                    baseR += Mathf01(stats.wkts / 120f) * 12f;
                    baseR += Clamp((8.6f - stats.econ) * 2.2f, -5f, 10f);
                }
                float f = 0.9f + form / 500f;
                if (fitness < 40f) f *= 0.85f; else if (fitness < 60f) f *= 0.94f;
                return Clamp(baseR * f, 25f, 97f);
            }
        }
        public float FieldRating { get { return Clamp(45f + scout * 8f + (keeper ? 6f : 0f), 40f, 95f); } }

        private static float Mathf01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        private static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }

        public string StatsLine {
            get {
                if (stats == null) return "—";
                if (stats.wkts > 0 && stats.runs > 0)
                    return string.Format("{0}m · {1} runs · {2} wkts", stats.m, stats.runs, stats.wkts);
                if (stats.wkts > 0) return string.Format("{0}m · {1} wkts · econ {2:0.00}", stats.m, stats.wkts, stats.econ);
                return string.Format("{0}m · {1} runs · avg {2:0.0} · SR {3:0.0}", stats.m, stats.runs, stats.avg, stats.sr);
            }
        }
    }
}
