// =============================================================================
// RulePresets.cs - the GAME RULES (SETTINGS > GAME RULES, GameUI.Rules.cs): named rule sets, like Smash's rulesets. One is
// in use; every match is played by it (GameLoop.StartMatch hands it to the sim: WorldConfig). Made, picked, renamed,
// edited and deleted on the Game Rules screen; the fighter select's footer changes its stocks / time and shows it.
// Stored in PlayerPrefs ("bc.rules", "bc.rule.<n>", "bc.rulesOn"), so they stay on this machine. The first run makes
// four: STANDARD, SURGE BRAWL, TIME BATTLE and PARTY (the stages' hazards and items on).
// Also the rules a player would like ONLINE ("bc.rulesOnline"): one set of its own, never played by a local match.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using UnityEngine;

namespace BrawlCircuit
{
    public class MatchRules
    {
        public string name = "STANDARD";
        public bool timed;          // a TIME battle (most KOs when time's up wins), else a STOCK battle
        public int stocks = 3;      // a stock battle's stocks
        public int minutes;         // the time limit (a time battle: 1 and up; a stock battle: 0 = none)
        public bool surge = true;   // the Surge Meter and its Circuit Breaker
        public int surgeSpeed = 1;  // ...how fast it fills: SurgeSpeeds
        public int meterMode = 1;   // ...what its bars buy: MeterModeNames (0 CLASSIC: amplified specials, combo break, breaker; 1 SUPERS)
        public int launchTenths = 10; // every launch x this / 10 (LAUNCH RATE)
        public int movement = DefaultMovement; // MOVEMENT: the movement / jump / hitlag preset (Sim MovementFeel; 0 CLASSIC)

        public bool hazards;        // the stages' own dangers (Sim/Engine/Hazards.cs)
        public int items;           // things to pick up (Sim/Engine/StageItems.cs): ItemNames
        public static readonly string[] ItemNames = { "OFF", "A FEW", "MANY" };

        // SNAP (mechanics.json MOVEMENT_PRESETS' fifth: FLOW's ground game, Smash-style jumps): new rule sets, ones saved
        // before MOVEMENT, and ones saved on the default of their day (FLOW, the fourth; before it the third) play it.
        public const int DefaultMovement = 4;
        const int FlowMovement = 3, FastMovement = 2;
        const string FlowMark = "flow", SnapMark = "snap", SupersMark = "supers"; // (the save's 10th field: which was the default when it was saved)

        public const int MaxStocks = 9, MaxMinutes = 10, MinLaunch = 5, MaxLaunch = 20;
        public static readonly string[] SurgeSpeedNames = { "SLOW", "NORMAL", "FAST" };
        static readonly double[] SurgeSpeeds = { 0.5, 1, 2 };
        public static readonly string[] MeterModeNames = { "CLASSIC", "SUPERS" };
        public bool Supers => meterMode == 1;

        public double SurgeRate => SurgeSpeeds[Mathf.Clamp(surgeSpeed, 0, SurgeSpeeds.Length - 1)];
        public double LaunchRate => launchTenths / 10.0;
        public string MovementName => BrawlCircuit.Sim.MovementFeel.Presets[BrawlCircuit.Sim.MovementFeel.Clamp(movement)].name;
        public int TimeLimitSeconds => timed ? Mathf.Max(1, minutes) * 60 : minutes * 60;

        public MatchRules Copy() => (MatchRules)MemberwiseClone();

        // In range (a hand-edited save, a time battle with no clock).
        public void Clamp()
        {
            stocks = Mathf.Clamp(stocks, 1, MaxStocks);
            minutes = Mathf.Clamp(minutes, timed ? 1 : 0, MaxMinutes);
            surgeSpeed = Mathf.Clamp(surgeSpeed, 0, SurgeSpeeds.Length - 1);
            meterMode = Mathf.Clamp(meterMode, 0, MeterModeNames.Length - 1);
            launchTenths = Mathf.Clamp(launchTenths, MinLaunch, MaxLaunch);
            items = Mathf.Clamp(items, 0, ItemNames.Length - 1);
            movement = Mathf.Clamp(movement, 0, 9); // (the presets themselves may not be loaded yet: MovementName / the sim clamp to them)
        }

        public static string TimeText(int minutes) => minutes <= 0 ? "NONE" : minutes + ":00";

        // One line for the fighter select's footer: "3 STOCK · SURGE ON".
        public string Summary => (timed ? TimeText(minutes) + " TIME" : stocks + " STOCK" + (minutes > 0 ? " · " + TimeText(minutes) : ""))
                                 + (surge ? (Supers ? " · SUPERS" : " · SURGE") : "") + (launchTenths != 10 ? " · " + LaunchRate.ToString("0.0") + "x" : "") + (movement != DefaultMovement ? " · " + MovementName : "") + (hazards ? " · HAZARDS" : "") + (items > 0 ? " · ITEMS" : "");

        public string Serialize() => string.Join("\t", name, timed ? "1" : "0", stocks.ToString(), minutes.ToString(), surge ? "1" : "0",
                                                 surgeSpeed.ToString(), launchTenths.ToString(), movement.ToString(), meterMode.ToString(), SupersMark, hazards ? "1" : "0", items.ToString());

        public static MatchRules Parse(string s)
        {
            var p = s.Split('\t');
            if (p.Length < 7 || p[0].Length == 0) return null;
            var r = new MatchRules { name = p[0], timed = p[1] == "1", surge = p[4] == "1" };
            int.TryParse(p[2], out r.stocks);
            int.TryParse(p[3], out r.minutes);
            int.TryParse(p[5], out r.surgeSpeed);
            if (!int.TryParse(p[6], out r.launchTenths)) r.launchTenths = 10;
            if (p.Length > 7) int.TryParse(p[7], out r.movement); // (saved before MOVEMENT: the default)
            if (p.Length > 8) int.TryParse(p[8], out r.meterMode); // (saved before METER MODE: CLASSIC)
            string mark = p.Length > 9 ? p[9] : "";
            if (mark != SupersMark) { r.surge = true; r.meterMode = 1; } // (saved before the Surge Meter and SUPERS were the standard rules: on, once)
            if (mark != SupersMark && mark != SnapMark && r.movement == (mark == FlowMark ? FlowMovement : FastMovement)) r.movement = DefaultMovement; // (the old default: the new one)
            r.hazards = p.Length > 10 && p[10] == "1"; // (saved before HAZARDS: none)
            if (p.Length > 11) int.TryParse(p[11], out r.items);
            else if (r.name == "PARTY" && r.hazards) r.items = 1; // (saved before ITEMS: only the party has them)
            r.Clamp();
            return r;
        }
    }

    public static class RulePresets
    {
        public static readonly List<MatchRules> All = new List<MatchRules>();
        static int current;

        // ONLINE > PREFERRED RULES (GameUI.RulesPanel.cs): what finding a match should ask for once online play is in.
        public static MatchRules Online { get; private set; } = NewOnline();
        const string OnlineKey = "bc.rulesOnline";
        static MatchRules NewOnline() => new MatchRules { name = "ONLINE" };

        public static void SaveOnline()
        {
            PlayerPrefs.SetString(OnlineKey, Online.Serialize());
            PlayerPrefs.Save();
        }

        public static void ResetOnline()
        {
            Online = NewOnline();
            SaveOnline();
        }

        public static MatchRules Current => All[Mathf.Clamp(current, 0, All.Count - 1)];
        public static int CurrentIndex => Mathf.Clamp(current, 0, All.Count - 1);

        // oldStocks: the stocks an older save had (before there were rule sets): the first STANDARD keeps them.
        public static void Load(int oldStocks)
        {
            All.Clear();
            Online = MatchRules.Parse(PlayerPrefs.GetString(OnlineKey, "")) ?? NewOnline();
            int n = PlayerPrefs.GetInt("bc.rules", 0);
            for (int i = 0; i < n; i++)
            {
                var r = MatchRules.Parse(PlayerPrefs.GetString("bc.rule." + i, ""));
                if (r != null) All.Add(r);
            }
            if (All.Count == 0)
            {
                All.Add(new MatchRules { name = "STANDARD", stocks = Mathf.Clamp(oldStocks, 1, MatchRules.MaxStocks) });
                All.Add(new MatchRules { name = "SURGE BRAWL", stocks = 3, surgeSpeed = 2 });
                All.Add(new MatchRules { name = "TIME BATTLE", timed = true, minutes = 3 });
            }
            if (PlayerPrefs.GetInt("bc.rulesParty", 0) == 0) // (once: it can be deleted like any other)
            {
                PlayerPrefs.SetInt("bc.rulesParty", 1);
                if (!All.Exists(x => x.name == "PARTY")) All.Add(Party());
                Save();
            }
            current = Mathf.Clamp(PlayerPrefs.GetInt("bc.rulesOn", 0), 0, All.Count - 1);
        }

        // Everything on: the stages join in.
        static MatchRules Party() => new MatchRules { name = "PARTY", stocks = 3, surgeSpeed = 2, hazards = true, items = 1 };

        public static void Save()
        {
            int old = PlayerPrefs.GetInt("bc.rules", 0);
            for (int i = 0; i < old; i++) PlayerPrefs.DeleteKey("bc.rule." + i);
            for (int i = 0; i < All.Count; i++) PlayerPrefs.SetString("bc.rule." + i, All[i].Serialize());
            PlayerPrefs.SetInt("bc.rules", All.Count);
            PlayerPrefs.SetInt("bc.rulesOn", CurrentIndex);
            PlayerPrefs.Save();
        }

        public static void Pick(int i)
        {
            current = ((i % All.Count) + All.Count) % All.Count;
            Save();
        }

        // A new rule set, a copy of the one in use under the next free "RULES <n>", now in use.
        public static void AddCopy()
        {
            var r = Current.Copy();
            int k = All.Count + 1;
            while (All.Exists(x => x.name == "RULES " + k)) k++;
            r.name = "RULES " + k;
            All.Add(r);
            Pick(All.Count - 1);
        }

        // The one in use deleted (never the last one): the one before it is in use.
        public static void DeleteCurrent()
        {
            if (All.Count <= 1) return;
            All.RemoveAt(CurrentIndex);
            Pick(current - 1);
        }

        // A name typed for the one in use: cleaned (ControlPresets.Clean: short and plain), and kept apart from the others.
        public static void Rename(string typed)
        {
            string clean = ControlPresets.Clean(typed).ToUpperInvariant();
            if (clean.Length == 0 || clean == Current.name) return;
            string name = clean;
            for (int k = 2; All.Exists(x => x != Current && x.name == name); k++) name = clean + " " + k;
            Current.name = name;
            Save();
        }
    }
}
