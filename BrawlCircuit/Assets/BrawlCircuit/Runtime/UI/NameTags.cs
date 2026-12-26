// =============================================================================
// NameTags.cs - the players' names on the fighter select's NAME plate (GameUI.HubTags): the control profiles made on
// the Controls screen (ControlPresets: a name with its own buttons, tap jump, right stick, rumble). Wearing one shows
// its name on the HUD and the results in place of "P1" / "P2", and uses its controls that match. A name made on the
// plate is a new profile (the standard controls) that the Controls screen can then set up.
// The name each seat last wore is kept in PlayerPrefs "bc.seatTags" (seat 0 | seat 1 | seat 2 | seat 3).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using UnityEngine;

namespace BrawlCircuit
{
    public static class NameTags
    {
        public const int MaxLen = 12; // (ControlPresets.Clean's limit)
        // the letters the on-screen keyboard has, in its order
        public const string Keys = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 .-!";

        static readonly List<string> names = new List<string>();

        // Every profile's name, in the Controls screen's order (read fresh each call: that screen may have changed them).
        public static List<string> All
        {
            get
            {
                if (ControlPresets.All.Count == 0) ControlPresets.Load();
                names.Clear();
                foreach (var p in ControlPresets.All) names.Add(p.name);
                return names;
            }
        }

        public static string Clean(string s) => ControlPresets.Clean(s);

        // A new profile under this name (one that's there already is just picked). Null: no name.
        public static string Add(string s)
        {
            s = Clean(s);
            if (s.Length == 0) return null;
            if (All.Contains(s)) return s;
            var p = ControlPresets.Create(null);
            p.name = ControlPresets.UniqueName(s, p);
            ControlPresets.Save();
            return p.name;
        }

        public static void Remove(string s)
        {
            var p = ControlPresets.Find(s);
            if (p != null) ControlPresets.Delete(p);
        }

        // The name each seat of the fighter select last wore ("" none, or a profile deleted since).
        public static string Seat(int seat)
        {
            var parts = PlayerPrefs.GetString("bc.seatTags", "").Split('|');
            string t = seat < parts.Length ? parts[seat] : "";
            return All.Contains(t) ? t : "";
        }

        public static void SetSeat(int seat, string tag)
        {
            var parts = new List<string>(PlayerPrefs.GetString("bc.seatTags", "").Split('|'));
            while (parts.Count <= seat) parts.Add("");
            parts[seat] = tag ?? "";
            PlayerPrefs.SetString("bc.seatTags", string.Join("|", parts));
            PlayerPrefs.Save();
        }
    }
}
