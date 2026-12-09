// =============================================================================
// JsonText.cs - edits a JSON file's text in place: a value found by its path (object keys and array indices) is replaced,
// a key or array item added or removed, and nothing else in the file changes (its layout, its other numbers as they were
// written: "2.0" stays "2.0"). New values are written the way the data files are (Python's json.dump with indent=2:
// one item a line, non-ASCII as \u escapes). The Move Lab (GameUI.MoveLab.cs, MoveLabDoc) edits the character and
// model files through it, so a saved change is a small, readable diff. No Unity in here (SimTests checks it).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BrawlCircuit.Sim
{
    public class JsonText
    {
        public string Text { get; private set; }

        public JsonText(string text) { Text = text; }

        // --- reading ----------------------------------------------------------------------------------------------------
        static int Ws(string s, int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            return i;
        }

        static int StringEnd(string s, int i) // i at the opening quote; returns the index after the closing one
        {
            for (i++; i < s.Length; i++)
            {
                if (s[i] == '\\') { i++; continue; }
                if (s[i] == '"') return i + 1;
            }
            throw new FormatException("unterminated string");
        }

        static int ValueEnd(string s, int i) // i at a value's first character; returns the index after it
        {
            char c = s[i];
            if (c == '"') return StringEnd(s, i);
            if (c == '{' || c == '[')
            {
                int depth = 0;
                for (; i < s.Length; i++)
                {
                    char d = s[i];
                    if (d == '"') { i = StringEnd(s, i) - 1; continue; }
                    if (d == '{' || d == '[') depth++;
                    else if (d == '}' || d == ']') { if (--depth == 0) return i + 1; }
                }
                throw new FormatException("unterminated container");
            }
            while (i < s.Length && ",}] \t\r\n".IndexOf(s[i]) < 0) i++;
            return i;
        }

        static string Key(string s, int i, out int after)
        {
            int e = StringEnd(s, i);
            after = e;
            return (string)Json.Parse(s.Substring(i, e - i));
        }

        // The members of the object (or items of the array) starting at i: each one's key (null in an array), where its
        // value starts and ends, and where the member itself starts (its key, or the value in an array).
        struct Member { public string key; public int start, vs, ve; }

        static List<Member> Members(string s, int i)
        {
            var list = new List<Member>();
            bool obj = s[i] == '{';
            int p = Ws(s, i + 1);
            if (s[p] == (obj ? '}' : ']')) return list;
            while (true)
            {
                var m = new Member { start = p };
                if (obj)
                {
                    m.key = Key(s, p, out int after);
                    p = Ws(s, after);
                    if (s[p] != ':') throw new FormatException("':' expected at " + p);
                    p = Ws(s, p + 1);
                }
                m.vs = p;
                m.ve = ValueEnd(s, p);
                list.Add(m);
                p = Ws(s, m.ve);
                if (s[p] == ',') { p = Ws(s, p + 1); continue; }
                if (s[p] == (obj ? '}' : ']')) return list;
                throw new FormatException("',' expected at " + p);
            }
        }

        // Where the value at `path` is: [start, end). False if some step of the path isn't there.
        public bool Find(IList<object> path, out int start, out int end)
        {
            int p = Ws(Text, 0);
            foreach (var step in path)
            {
                char c = Text[p];
                int found = -1;
                if (step is string k && c == '{')
                {
                    foreach (var m in Members(Text, p)) if (m.key == k) found = m.vs;
                }
                else if (step is int n && c == '[')
                {
                    var items = Members(Text, p);
                    if (n >= 0 && n < items.Count) found = items[n].vs;
                }
                if (found < 0) { start = end = -1; return false; }
                p = found;
            }
            start = p;
            end = ValueEnd(Text, p);
            return true;
        }

        public bool Has(IList<object> path) => Find(path, out _, out _);

        public object Get(IList<object> path) => Find(path, out int s, out int e) ? Json.Parse(Text.Substring(s, e - s)) : null;

        string Raw(IList<object> path) => Find(path, out int s, out int e) ? Text.Substring(s, e - s) : null;

        // --- writing ----------------------------------------------------------------------------------------------------
        // The indentation of the line a position is on.
        string LineIndent(int pos)
        {
            int ls = Text.LastIndexOf('\n', Math.Max(0, pos - 1)) + 1;
            int e = ls;
            while (e < Text.Length && (Text[e] == ' ' || Text[e] == '\t')) e++;
            return Text.Substring(ls, e - ls);
        }

        // Set the value at path: replaced where it is, else added (its key at the end of its object; missing objects on the
        // way made too). A number keeps "2.0"-style if the one it replaces was written that way.
        public void Set(IList<object> path, object value)
        {
            if (path.Count == 0) throw new ArgumentException("empty path");
            if (Find(path, out int s, out int e))
            {
                string old = Text.Substring(s, e - s);
                string ind = LineIndent(s);
                Text = Text.Substring(0, s) + Write(value, ind, old) + Text.Substring(e);
                return;
            }
            var parentPath = Sub(path, path.Count - 1);
            var last = path[path.Count - 1];
            if (!Find(parentPath, out int ps, out _))
            {
                if (parentPath.Count == 0) throw new ArgumentException("no root");
                Set(parentPath, last is int ? (object)new List<object>() : new Dictionary<string, object>());
                Find(parentPath, out ps, out _);
            }
            if (last is string key)
            {
                if (Text[ps] != '{') throw new ArgumentException("not an object: " + string.Join("/", parentPath));
                InsertMember(ps, "\"" + Escape(key) + "\": ", value);
            }
            else
            {
                if (Text[ps] != '[') throw new ArgumentException("not an array: " + string.Join("/", parentPath));
                int n = (int)last, count = Members(Text, ps).Count;
                if (n != count) throw new ArgumentException("array index " + n + " past the end (" + count + ")");
                InsertMember(ps, "", value);
            }
        }

        // Add an item to the end of the array at path (made if it isn't there).
        public void Append(IList<object> arrayPath, object value)
        {
            if (!Find(arrayPath, out int s, out _))
            {
                Set(arrayPath, new List<object> { value });
                return;
            }
            if (Text[s] != '[') throw new ArgumentException("not an array");
            InsertMember(s, "", value);
        }

        // Insert an item before index `at` of the array (at its end if at >= its length).
        public void InsertAt(IList<object> arrayPath, int at, object value)
        {
            if (!Find(arrayPath, out int s, out _)) { Append(arrayPath, value); return; }
            var items = Members(Text, s);
            if (at >= items.Count) { InsertMember(s, "", value); return; }
            var m = items[Math.Max(0, at)];
            string ind = LineIndent(m.start);
            bool multi = Text.IndexOf('\n', s, m.start - s) >= 0;
            string text = Write(value, ind, null) + "," + (multi ? "\n" + ind : " ");
            Text = Text.Substring(0, m.start) + text + Text.Substring(m.start);
        }

        // Remove the key (or array item) at path, with its comma.
        public bool Remove(IList<object> path)
        {
            if (path.Count == 0) return false;
            var parentPath = Sub(path, path.Count - 1);
            if (!Find(parentPath, out int ps, out int pe)) return false;
            var members = Members(Text, ps);
            int idx = -1;
            var last = path[path.Count - 1];
            for (int i = 0; i < members.Count; i++)
                if (last is string k ? members[i].key == k : i == (int)last) { idx = i; break; }
            if (idx < 0) return false;
            int from, to;
            if (members.Count == 1)
            {
                // the only one: the container closes up ({} / [])
                from = ps + 1;
                to = pe - 1;
            }
            else if (idx < members.Count - 1)
            {
                from = members[idx].start;
                to = members[idx + 1].start;
            }
            else
            {
                // the last one: from the end of the one before it (its comma goes)
                from = members[idx - 1].ve;
                to = members[idx].ve;
            }
            Text = Text.Substring(0, from) + Text.Substring(to);
            return true;
        }

        void InsertMember(int containerStart, string keyPart, object value)
        {
            var members = Members(Text, containerStart);
            int close = ValueEnd(Text, containerStart) - 1; // the closing brace / bracket
            string outer = LineIndent(containerStart);
            if (members.Count == 0)
            {
                string ind = outer + "  ";
                string body = "\n" + ind + keyPart + Write(value, ind, null) + "\n" + outer;
                Text = Text.Substring(0, containerStart + 1) + body + Text.Substring(close);
                return;
            }
            var lastM = members[members.Count - 1];
            bool multi = Text.IndexOf('\n', containerStart, lastM.start - containerStart) >= 0;
            string mind = multi ? LineIndent(lastM.start) : outer;
            string add = "," + (multi ? "\n" + mind : " ") + keyPart + Write(value, mind, null);
            Text = Text.Substring(0, lastM.ve) + add + Text.Substring(lastM.ve);
        }

        static List<object> Sub(IList<object> path, int n)
        {
            var l = new List<object>();
            for (int i = 0; i < n; i++) l.Add(path[i]);
            return l;
        }

        // --- serialising (Python's json.dumps(indent=2) layout) ------------------------------------------------------------
        public static string Escape(string s)
        {
            var b = new StringBuilder();
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    case '\b': b.Append("\\b"); break;
                    case '\f': b.Append("\\f"); break;
                    default:
                        if (c < 0x20 || c > 0x7e) b.Append("\\u").Append(((int)c).ToString("x4"));
                        else b.Append(c);
                        break;
                }
            }
            return b.ToString();
        }

        // A number as the data files write it: whole numbers plain ("12"), unless the number it replaces was written
        // with a point ("2.0" stays that way); others the shortest that reads back the same, Python-style exponents.
        public static string Number(double v, string old = null)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) v = 0;
            if (Math.Abs(v) < 1e15 && v == Math.Floor(v))
            {
                bool point = old != null && (old.Contains(".") || old.Contains("e") || old.Contains("E"));
                return ((long)v).ToString(CultureInfo.InvariantCulture) + (point ? ".0" : "");
            }
            string r = v.ToString("R", CultureInfo.InvariantCulture).Replace("E", "e");
            int ei = r.IndexOf('e');
            if (ei >= 0)
            {
                // Python: 1e-05, 1.5e+20
                string mant = r.Substring(0, ei), exp = r.Substring(ei + 1);
                string sign = exp.StartsWith("-") ? "-" : "+";
                exp = exp.TrimStart('+', '-').TrimStart('0');
                if (exp.Length < 2) exp = exp.PadLeft(2, '0');
                r = mant + "e" + sign + exp;
            }
            return r;
        }

        // value written at an indentation (the indentation of the line it starts on); old: the text it replaces, if any.
        public static string Write(object value, string indent, string old)
        {
            switch (value)
            {
                case null: return "null";
                case bool bo: return bo ? "true" : "false";
                case string st: return "\"" + Escape(st) + "\"";
                case double d: return Number(d, old);
                case float f: return Number(f, old);
                case int n: return n.ToString(CultureInfo.InvariantCulture);
                case long l: return l.ToString(CultureInfo.InvariantCulture);
                case Dictionary<string, object> obj:
                {
                    if (obj.Count == 0) return "{}";
                    var b = new StringBuilder("{");
                    string inner = indent + "  ";
                    bool first = true;
                    foreach (var kv in obj)
                    {
                        b.Append(first ? "\n" : ",\n").Append(inner).Append('"').Append(Escape(kv.Key)).Append("\": ").Append(Write(kv.Value, inner, null));
                        first = false;
                    }
                    return b.Append('\n').Append(indent).Append('}').ToString();
                }
                case System.Collections.IList list:
                {
                    if (list.Count == 0) return "[]";
                    var b = new StringBuilder("[");
                    string inner = indent + "  ";
                    for (int i = 0; i < list.Count; i++)
                        b.Append(i == 0 ? "\n" : ",\n").Append(inner).Append(Write(list[i], inner, null));
                    return b.Append('\n').Append(indent).Append(']').ToString();
                }
            }
            throw new ArgumentException("can't write " + value.GetType().Name);
        }
    }
}
