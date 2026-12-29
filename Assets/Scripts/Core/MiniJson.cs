using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ECricket {
    /// Minimal JSON reader for dictionary-style data files (strings, commentary).
    public static class MiniJson {
        public static Dictionary<string, object> ParseObject(string json) {
            int i = 0;
            var v = ParseValue(json, ref i);
            return v as Dictionary<string, object>;
        }
        private static object ParseValue(string s, ref int i) {
            Skip(s, ref i);
            char c = s[i];
            if (c == '{') return ParseDict(s, ref i);
            if (c == '[') return ParseList(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't') { i += 4; return (object)true; }
            if (c == 'f') { i += 5; return (object)false; }
            if (c == 'n') { i += 4; return null; }
            return ParseNumber(s, ref i);
        }
        private static Dictionary<string, object> ParseDict(string s, ref int i) {
            var d = new Dictionary<string, object>();
            i++; Skip(s, ref i);
            while (s[i] != '}') {
                string key = ParseString(s, ref i);
                Skip(s, ref i); i++; // ':'
                d[key] = ParseValue(s, ref i);
                Skip(s, ref i);
                if (s[i] == ',') { i++; Skip(s, ref i); }
            }
            i++;
            return d;
        }
        private static List<object> ParseList(string s, ref int i) {
            var l = new List<object>();
            i++; Skip(s, ref i);
            while (s[i] != ']') {
                l.Add(ParseValue(s, ref i));
                Skip(s, ref i);
                if (s[i] == ',') { i++; Skip(s, ref i); }
            }
            i++;
            return l;
        }
        private static string ParseString(string s, ref int i) {
            var sb = new StringBuilder();
            i++; // opening quote
            while (s[i] != '"') {
                if (s[i] == '\\') {
                    i++;
                    char e = s[i];
                    switch (e) {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'u': {
                            string hex = s.Substring(i + 1, 4);
                            sb.Append((char)Convert.ToInt32(hex, 16));
                            i += 4; break;
                        }
                        default: sb.Append(e); break;
                    }
                } else sb.Append(s[i]);
                i++;
            }
            i++;
            return sb.ToString();
        }
        private static object ParseNumber(string s, ref int i) {
            int start = i;
            while (i < s.Length && "0123456789+-.eE".IndexOf(s[i]) >= 0) i++;
            string num = s.Substring(start, i - start);
            if (num.IndexOf('.') >= 0 || num.IndexOf('e') >= 0 || num.IndexOf('E') >= 0)
                return double.Parse(num, CultureInfo.InvariantCulture);
            return int.Parse(num, CultureInfo.InvariantCulture);
        }
        private static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        public static string AsString(object o) { return o as string; }
        public static List<object> AsList(object o) { return o as List<object>; }
        public static float AsFloat(object o) {
            if (o is int) return (int)o;
            if (o is double) return (float)(double)o;
            if (o is float) return (float)o;
            return 0f;
        }
    }
}
