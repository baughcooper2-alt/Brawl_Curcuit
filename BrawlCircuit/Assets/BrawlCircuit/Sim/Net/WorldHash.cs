// =============================================================================
// WorldHash.cs - a fingerprint of the whole match state, to tell whether two machines' matches are still the same
// (NetPeer compares them every second). Every number, flag and string in the world, its fighters, shots, blocks,
// items and the rest: every field of SimWorld and of the state objects it holds (the ones that copy themselves for
// rollback, a Clone() of their own), read by reflection, in name order. Not the data (CharacterDef...): that's the same
// files on both machines (OnlineSession.DataHash). Not the tick's events.
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace BrawlCircuit.Sim
{
    public static class WorldHash
    {
        const ulong Offset = 14695981039346656037UL, Prime = 1099511628211UL;
        static readonly Dictionary<Type, FieldInfo[]> fieldsOf = new Dictionary<Type, FieldInfo[]>();
        static readonly Dictionary<Type, bool> stateType = new Dictionary<Type, bool>();
        // (the tick's events and spawns, the dev readout's contacts; `geo`: the stage's geometry, a cache rebuilt from the
        // world's own blocks and broken glass whenever it's needed, so a copy has none until then)
        static readonly HashSet<string> Skip = new HashSet<string> { "events", "newProjectiles", "devContacts", "geo", "played" };

        public static ulong Of(SimWorld w)
        {
            ulong h = Offset;
            Obj(ref h, w, 0);
            return h;
        }

        // The first field (world.field, or world.list[i].field) whose value differs between two worlds, or null: what a
        // check names when two matches part.
        public static string FirstDifference(SimWorld a, SimWorld b) => Differ(a, b, "world", 0);

        static string Differ(object a, object b, string path, int depth)
        {
            if (a == null || b == null) return a == b ? null : path;
            foreach (var f in Fields(a.GetType()))
            {
                object va = f.GetValue(a), vb = f.GetValue(b);
                ulong ha = Offset, hb = Offset;
                Value(ref ha, va, f.FieldType, depth);
                Value(ref hb, vb, f.FieldType, depth);
                if (ha == hb) continue;
                string here = path + "." + f.Name;
                if (va is System.Collections.IList la && vb is System.Collections.IList lb && la.Count == lb.Count)
                    for (int i = 0; i < la.Count; i++)
                        if (la[i] != null && lb[i] != null && !la[i].GetType().IsPrimitive && la[i].GetType() != typeof(string))
                        {
                            var d = Differ(la[i], lb[i], here + "[" + i + "]", depth + 1);
                            if (d != null) return d;
                        }
                if (va != null && vb != null && IsState(va.GetType()) && !(va is SimWorld)) return Differ(va, vb, here, depth + 1) ?? here;
                return here;
            }
            return null;
        }

        static void Mix(ref ulong h, ulong v)
        {
            for (int i = 0; i < 8; i++)
            {
                h ^= (v >> (8 * i)) & 0xff;
                h *= Prime;
            }
        }

        static FieldInfo[] Fields(Type t)
        {
            if (fieldsOf.TryGetValue(t, out var f)) return f;
            var l = new List<FieldInfo>();
            for (var k = t; k != null && k != typeof(object); k = k.BaseType)
                foreach (var fi in k.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!Skip.Contains(fi.Name)) l.Add(fi);
            l.Sort((a, b) => string.CompareOrdinal(a.DeclaringType.Name + "." + a.Name, b.DeclaringType.Name + "." + b.Name));
            return fieldsOf[t] = l.ToArray();
        }

        // A state object: one of the sim's own classes that copies itself (Clone() returning its own type).
        static bool IsState(Type t)
        {
            if (stateType.TryGetValue(t, out bool s)) return s;
            var m = t.GetMethod("Clone", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            s = t.IsClass && t.Namespace == typeof(SimWorld).Namespace && m != null && m.ReturnType == t;
            return stateType[t] = s;
        }

        static void Obj(ref ulong h, object o, int depth)
        {
            if (o == null) { Mix(ref h, 0x9e3779b97f4a7c15UL); return; }
            foreach (var f in Fields(o.GetType())) Value(ref h, f.GetValue(o), f.FieldType, depth);
        }

        static void Value(ref ulong h, object v, Type t, int depth)
        {
            if (v == null) { Mix(ref h, 1); return; }
            switch (v)
            {
                case double d: Mix(ref h, (ulong)BitConverter.DoubleToInt64Bits(d)); return;
                case float fl: Mix(ref h, (ulong)BitConverter.DoubleToInt64Bits(fl)); return;
                case int i: Mix(ref h, (ulong)(long)i); return;
                case uint u: Mix(ref h, u); return;
                case long l: Mix(ref h, (ulong)l); return;
                case ulong ul: Mix(ref h, ul); return;
                case short sh: Mix(ref h, (ulong)(long)sh); return;
                case byte by: Mix(ref h, by); return;
                case bool b: Mix(ref h, b ? 3UL : 2UL); return;
                case char c: Mix(ref h, c); return;
                case string s:
                    Mix(ref h, (ulong)s.Length);
                    foreach (char c in s) Mix(ref h, c);
                    return;
            }
            var vt = v.GetType();
            if (vt.IsEnum) { Mix(ref h, Convert.ToUInt64(Convert.ToInt64(v))); return; }
            if (depth >= 3) return;
            if (v is Array arr)
            {
                Mix(ref h, (ulong)arr.Length);
                foreach (var e in arr) Value(ref h, e, vt.GetElementType(), depth + 1);
                return;
            }
            if (v is IList list && vt.IsGenericType)
            {
                Mix(ref h, (ulong)list.Count);
                foreach (var e in list) Value(ref h, e, vt.GetGenericArguments()[0], depth + 1);
                return;
            }
            if (vt.IsValueType && !vt.IsPrimitive && vt.Namespace == typeof(SimWorld).Namespace) { Obj(ref h, v, depth + 1); return; } // (a struct of the sim's)
            if (vt != typeof(SimWorld) && IsState(vt)) Obj(ref h, v, depth + 1);
        }
    }
}
