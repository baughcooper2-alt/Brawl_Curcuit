// =============================================================================
// HitFxFile.cs - gives a move (or all of a character's attacks) an effect preset
// in hitfx.json's text, or takes it away, or renames a preset everywhere it's
// named, touching nothing else: the rest of the file keeps its layout, its order
// and its notes. Used by the VFX arena's ASSIGN TO A MOVE and RENAME (the Unity
// editor writes the file), checked by MoveChecks.
// A small reader of the JSON's structure (strings, objects, arrays): it finds an
// object's members and edits the text around them.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public static class HitFxFile
    {
        // `text` with every "preset": "<from>" (any character, any move, "attack") made "<to>". count: how many.
        public static string RenamePreset(string text, string from, string to, out int count)
        {
            var spots = new List<int>(); // (where each of those values starts)
            Walk(text, SkipWs(text, 0), from, spots);
            count = spots.Count;
            for (int i = spots.Count - 1; i >= 0; i--)
                text = text.Substring(0, spots[i]) + Quote(to) + text.Substring(StringEnd(text, spots[i]));
            return text;
        }

        // Every "preset" member whose value is the string `name`, in the value at i and everything inside it.
        static void Walk(string t, int i, string name, List<int> spots)
        {
            if (t[i] == '[')
            {
                int j = SkipWs(t, i + 1);
                while (j < t.Length && t[j] != ']')
                {
                    Walk(t, j, name, spots);
                    j = SkipWs(t, ValueEnd(t, j));
                    if (j < t.Length && t[j] == ',') j = SkipWs(t, j + 1);
                }
                return;
            }
            if (t[i] != '{') return;
            int k = SkipWs(t, i + 1);
            while (k < t.Length && t[k] != '}')
            {
                int ke = StringEnd(t, k);
                string key = t.Substring(k + 1, ke - k - 2);
                int v = SkipWs(t, SkipWs(t, ke) + 1);
                if (key == "preset" && t[v] == '"' && ReadString(t, v) == name) spots.Add(v);
                else Walk(t, v, name, spots);
                k = SkipWs(t, ValueEnd(t, v));
                if (k < t.Length && t[k] == ',') k = SkipWs(t, k + 1);
            }
        }

        // `text` with characters.<charId>.moves.<move>.preset (move null: .attack.preset) set to `preset`, or removed (preset
        // null; an entry left empty goes too). previous: the preset it had (null: none). Missing objects are made.
        public static string SetPreset(string text, string charId, string move, string preset, out string previous)
        {
            previous = null;
            int root = SkipWs(text, 0);
            if (root >= text.Length || text[root] != '{') throw new FormatException("hitfx.json isn't an object");
            int chars = Member(text, root, "characters", out _);
            if (chars < 0)
            {
                if (preset == null) return text;
                return Insert(text, root, "\"characters\": { " + Entry(charId, move, preset) + " }");
            }
            int ch = Member(text, chars, charId, out _);
            if (ch < 0) return preset == null ? text : Insert(text, chars, Entry(charId, move, preset));
            int holder = ch; // (the object the move's entry is in: the character's "moves", or the character for "attack")
            string key = "attack";
            if (move != null)
            {
                holder = Member(text, ch, "moves", out _);
                if (holder < 0) return preset == null ? text : Insert(text, ch, "\"moves\": { " + Quote(move) + ": { \"preset\": " + Quote(preset) + " } }");
                key = move;
            }
            int entry = Member(text, holder, key, out int entryKey);
            if (entry < 0) return preset == null ? text : Insert(text, holder, Quote(key) + ": { \"preset\": " + Quote(preset) + " }");
            int value = Member(text, entry, "preset", out int presetKey);
            if (value >= 0) previous = ReadString(text, value);
            if (preset != null)
            {
                if (value >= 0) return text.Substring(0, value) + Quote(preset) + text.Substring(ValueEnd(text, value));
                return Insert(text, entry, "\"preset\": " + Quote(preset));
            }
            if (value < 0) return text;
            text = Remove(text, entry, presetKey);
            // what's left with nothing in it goes too: the entry, then the character's "moves", then the character
            entry = Member(text, holder, key, out entryKey);
            if (entry < 0 || !Empty(text, entry)) return text;
            text = Remove(text, holder, entryKey);
            if (holder != ch && Empty(text, holder))
            {
                Member(text, ch, "moves", out int movesKey);
                text = Remove(text, ch, movesKey);
            }
            if (Empty(text, ch))
            {
                Member(text, chars, charId, out int charKey);
                text = Remove(text, chars, charKey);
            }
            return text;
        }

        static bool Empty(string t, int obj)
        {
            int i = SkipWs(t, obj + 1);
            return i < t.Length && t[i] == '}';
        }

        static string Entry(string charId, string move, string preset) =>
            Quote(charId) + ": { " + (move == null ? "\"attack\": { \"preset\": " + Quote(preset) + " }"
                                                   : "\"moves\": { " + Quote(move) + ": { \"preset\": " + Quote(preset) + " } }") + " }";

        static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        static int SkipWs(string t, int i)
        {
            while (i < t.Length && char.IsWhiteSpace(t[i])) i++;
            return i;
        }

        // Past the string starting at i (its opening quote).
        static int StringEnd(string t, int i)
        {
            for (i++; i < t.Length; i++)
            {
                if (t[i] == '\\') { i++; continue; }
                if (t[i] == '"') return i + 1;
            }
            throw new FormatException("hitfx.json: a string doesn't end");
        }

        static string ReadString(string t, int i) => t[i] == '"' ? t.Substring(i + 1, StringEnd(t, i) - i - 2) : null;

        // Past the value starting at i (a string, an object, an array, a number / true / false / null).
        static int ValueEnd(string t, int i)
        {
            if (t[i] == '"') return StringEnd(t, i);
            if (t[i] == '{' || t[i] == '[')
            {
                int depth = 0;
                for (; i < t.Length; i++)
                {
                    char c = t[i];
                    if (c == '"') { i = StringEnd(t, i) - 1; continue; }
                    if (c == '{' || c == '[') depth++;
                    else if (c == '}' || c == ']') { if (--depth == 0) return i + 1; }
                }
                throw new FormatException("hitfx.json: an object doesn't end");
            }
            while (i < t.Length && t[i] != ',' && t[i] != '}' && t[i] != ']' && !char.IsWhiteSpace(t[i])) i++;
            return i;
        }

        // The object at `obj` (its '{'): where the value of its member `key` starts, -1 if it has none (keyAt: where that
        // member's key starts).
        static int Member(string t, int obj, string key, out int keyAt)
        {
            keyAt = -1;
            int i = SkipWs(t, obj + 1);
            while (i < t.Length && t[i] != '}')
            {
                if (t[i] != '"') throw new FormatException("hitfx.json: expected a key at " + i);
                int ks = i, ke = StringEnd(t, i);
                string k = t.Substring(ks + 1, ke - ks - 2);
                int colon = SkipWs(t, ke);
                if (colon >= t.Length || t[colon] != ':') throw new FormatException("hitfx.json: expected ':' at " + colon);
                int v = SkipWs(t, colon + 1);
                if (k == key) { keyAt = ks; return v; }
                i = SkipWs(t, ValueEnd(t, v));
                if (i < t.Length && t[i] == ',') i = SkipWs(t, i + 1);
            }
            return -1;
        }

        // A member put first in the object at `obj`, laid out like the one already there (on its own line, or on the same).
        static string Insert(string t, int obj, string member)
        {
            int first = SkipWs(t, obj + 1);
            if (t[first] == '}') return t.Substring(0, obj + 1) + " " + member + " " + t.Substring(first);
            string gap = t.Substring(obj + 1, first - obj - 1); // ("\n      " or " ")
            return t.Substring(0, obj + 1) + gap + member + "," + gap + t.Substring(first);
        }

        // The member whose key starts at keyAt taken out of the object at `obj`, with the comma that went with it.
        static string Remove(string t, int obj, int keyAt)
        {
            int colon = SkipWs(t, StringEnd(t, keyAt));
            int end = ValueEnd(t, SkipWs(t, colon + 1));
            int after = SkipWs(t, end);
            if (after < t.Length && t[after] == ',') return t.Substring(0, keyAt) + t.Substring(SkipWs(t, after + 1));
            // the last one: the comma before it goes (and the space between)
            int before = keyAt - 1;
            while (before > obj && char.IsWhiteSpace(t[before])) before--;
            if (t[before] == ',') return t.Substring(0, before) + t.Substring(end);
            return t.Substring(0, obj + 1) + " " + t.Substring(after); // (it was the only one)
        }
    }
}
