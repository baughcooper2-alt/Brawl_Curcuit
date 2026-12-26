// =============================================================================
// Json.cs - tiny dependency-free JSON reader for the exported game data.
// Produces Dictionary<string, object>, List<object>, double, string, bool, null.
// (Unity's JsonUtility can't read dictionaries / optional fields, and the sim
// assembly must not depend on UnityEngine.)
// =============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BrawlCircuit.Sim
{
    public static class Json
    {
        public static object Parse(string text)
        {
            int i = 0;
            object v = ParseValue(text, ref i);
            SkipWs(text, ref i);
            if (i != text.Length) throw new FormatException("Trailing characters in JSON at " + i);
            return v;
        }

        static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end of JSON");
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't' && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (c == 'f' && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (c == 'n' && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            return ParseNumber(s, ref i);
        }

        static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; // {
            SkipWs(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true)
            {
                SkipWs(s, ref i);
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (s[i] != ':') throw new FormatException("Expected ':' at " + i);
                i++;
                d[key] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i] == '}') { i++; return d; }
                throw new FormatException("Expected ',' or '}' at " + i);
            }
        }

        static List<object> ParseArray(string s, ref int i)
        {
            var list = new List<object>();
            i++; // [
            SkipWs(s, ref i);
            if (s[i] == ']') { i++; return list; }
            while (true)
            {
                list.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i] == ']') { i++; return list; }
                throw new FormatException("Expected ',' or ']' at " + i);
            }
        }

        static string ParseString(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("Expected string at " + i);
            i++;
            // (nearly every one is plain: taken as it stands)
            int end = i;
            while (s[end] != '"' && s[end] != '\\') end++;
            if (s[end] == '"')
            {
                string plain = s.Substring(i, end - i);
                i = end + 1;
                return plain;
            }
            var sb = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c == '\\')
                {
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            i++;
            return sb.ToString();
        }

        static double ParseNumber(string s, ref int i)
        {
            int start = i;
            // (whole numbers, most of a model's file, without double.Parse)
            int whole = 0;
            while (i < s.Length && i - start < 9 && s[i] >= '0' && s[i] <= '9') whole = whole * 10 + (s[i++] - '0');
            if (i > start && (i >= s.Length || "+-0123456789.eE".IndexOf(s[i]) < 0)) return whole;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        // --- Typed accessors ------------------------------------------------------------
        public static Dictionary<string, object> Obj(object o, string key)
        {
            var d = (Dictionary<string, object>)o;
            return d.TryGetValue(key, out var v) ? v as Dictionary<string, object> : null;
        }

        public static List<object> Arr(object o, string key)
        {
            var d = (Dictionary<string, object>)o;
            return d.TryGetValue(key, out var v) ? v as List<object> : null;
        }

        public static double[] Nums(object o, string key) => Arr(o, key)?.ConvertAll(v => (double)v).ToArray();

        public static bool Has(object o, string key)
        {
            return ((Dictionary<string, object>)o).TryGetValue(key, out var v) && v != null;
        }

        public static double Num(object o, string key, double fallback = 0)
        {
            var d = (Dictionary<string, object>)o;
            return d.TryGetValue(key, out var v) && v is double n ? n : fallback;
        }

        public static double? NumOpt(object o, string key)
        {
            var d = (Dictionary<string, object>)o;
            return d.TryGetValue(key, out var v) && v is double n ? n : (double?)null;
        }

        public static int Int(object o, string key, int fallback = 0)
        {
            return (int)Num(o, key, fallback);
        }

        public static string Str(object o, string key, string fallback = null)
        {
            var d = (Dictionary<string, object>)o;
            return d.TryGetValue(key, out var v) && v is string str ? str : fallback;
        }

        public static bool Bool(object o, string key)
        {
            var d = (Dictionary<string, object>)o;
            return d.TryGetValue(key, out var v) && v is bool b && b;
        }
    }
}
