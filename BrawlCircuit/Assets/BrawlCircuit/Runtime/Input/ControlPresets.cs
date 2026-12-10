// =============================================================================
// ControlPresets.cs - named control settings, like Smash's name tags.
//
// A preset is a player's own controller setup under a name: which button does
// what, plus tap jump, what the right stick does (move, or a C-stick for smash
// attacks or for tilt attacks, like Smash's right stick setting) and rumble. Presets are made and edited on the Controls screen;
// on the fighter select each player picks one, and it's used for their
// controller that match (instead of the controller's own mapping).
// Stored in PlayerPrefs, so they stay on this machine.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.GameInput
{
    public class ControlPreset
    {
        public string name;
        public PadMap map;
        public bool tapJump = true;
        public int rightStick = Smash; // right stick: Move (like the left stick), or a C-stick doing Smash attacks / Tilt attacks
        public const int Move = 0, Smash = 1, Tilt = 2;
        public bool CStick => rightStick != Move;    // the right stick is a C-stick (aerials in the air either way)
        public bool CStickTilt => rightStick == Tilt; // ...doing tilts on the ground instead of smashes
        public bool rumble = true;
        // Stick sensitivity (Controllers.Sensitivity): how hard a push counts as a flick (a dash, a smash attack, a tap
        // jump). LOW: a lazy push never dashes; HIGH: a lighter one does. Saved after the button map (older saves: NORMAL).
        public int stickSense = SenseNormal;
        public const int SenseLow = 0, SenseNormal = 1, SenseHigh = 2;
        public static readonly string[] SenseNames = { "LOW", "NORMAL", "HIGH" };
    }

    public static class ControlPresets
    {
        public static readonly List<ControlPreset> All = new List<ControlPreset>();
        static bool loaded;

        public static void Load()
        {
            All.Clear();
            loaded = true;
            bool migrate = !PlayerPrefs.HasKey("bc.presets.v2"); // (before the new default layout: see the end)
            int n = PlayerPrefs.GetInt("bc.presets", 0);
            for (int i = 0; i < n; i++)
            {
                var parts = PlayerPrefs.GetString("bc.preset." + i, "").Split('\t');
                if (parts.Length < 5 || parts[0].Length == 0) continue;
                All.Add(new ControlPreset
                {
                    name = parts[0],
                    tapJump = parts[1] == "1",
                    rightStick = parts[2] == "2" ? ControlPreset.Tilt : parts[2] == "1" ? ControlPreset.Smash : ControlPreset.Move,
                    rumble = parts[3] == "1",
                    map = PadMap.Deserialize(parts[4], Controllers.Standard),
                    stickSense = parts.Length > 5 && int.TryParse(parts[5], out int ss) ? Mathf.Clamp(ss, 0, 2) : ControlPreset.SenseNormal,
                });
            }
            // Presets saved with the old default layout (A attack / B special, right stick moving) move to the new default
            // (A special / B attack, right stick smash attacks) once. A preset laid out differently keeps its buttons.
            if (migrate)
            {
                foreach (var p in All)
                    if (Controllers.MigrateOldDefault(p.map) && p.rightStick == ControlPreset.Move) p.rightStick = ControlPreset.Smash;
                PlayerPrefs.SetInt("bc.presets.v2", 1);
                Save();
            }
        }

        public static void Save()
        {
            int old = PlayerPrefs.GetInt("bc.presets", 0);
            for (int i = 0; i < old; i++) PlayerPrefs.DeleteKey("bc.preset." + i);
            for (int i = 0; i < All.Count; i++)
            {
                var p = All[i];
                PlayerPrefs.SetString("bc.preset." + i,
                    string.Join("\t", p.name, p.tapJump ? "1" : "0", p.rightStick.ToString(), p.rumble ? "1" : "0", p.map.Serialize(), p.stickSense.ToString()));
            }
            PlayerPrefs.SetInt("bc.presets", All.Count);
            PlayerPrefs.Save();
        }

        public static ControlPreset Find(string name)
        {
            if (!loaded) Load();
            if (string.IsNullOrEmpty(name)) return null;
            return All.Find(p => p.name == name);
        }

        // Names are shown on the fighter select and saved in the setup string: keep them short and plain.
        public static string Clean(string name)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in name ?? "")
                if (c != '\t' && c != '\n' && c != '\r' && c != ',' && c != '|' && c != ';' && c != '=' && sb.Length < 12) sb.Append(c);
            return sb.ToString().Trim();
        }

        public static string UniqueName(string wanted, ControlPreset except = null)
        {
            string b = Clean(wanted);
            if (b.Length == 0) b = "PLAYER";
            string n = b;
            for (int k = 2; All.Exists(p => p != except && p.name == n); k++) n = b.Substring(0, Mathf.Min(b.Length, 10)) + k;
            return n;
        }

        // A new preset starts from the given mapping (the connected controller's current one).
        public static ControlPreset Create(PadMap template)
        {
            if (!loaded) Load();
            var p = new ControlPreset { name = UniqueName("PLAYER " + (All.Count + 1)), map = (template ?? Controllers.Standard).Clone(), rightStick = ControlPreset.Smash };
            p.map.name = "Preset";
            All.Add(p);
            Save();
            return p;
        }

        public static void Delete(ControlPreset p)
        {
            All.Remove(p);
            Save();
        }
    }
}
