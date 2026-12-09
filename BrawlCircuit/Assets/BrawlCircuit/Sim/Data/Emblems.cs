using System.Collections.Generic;
using System.IO;

namespace BrawlCircuit.Sim
{
    // The one fighter / series emblem lookup (data/emblems.json): which emblem (ui/emblems/<name>.png, a white silhouette
    // on alpha: tools/ui/fighter_emblems.py) stands for a fighter or a stage's world. Every screen asks here (the
    // fighter select's tiles and panels, the damage HUD, the results, the stage select: Runtime/UI/GameUI.Emblems.cs), so
    // fixing an assignment in the file fixes it everywhere. Presentation only: nothing in the sim reads it.
    public static class Emblems
    {
        public static readonly Dictionary<string, string> Fighters = new Dictionary<string, string>();
        public static readonly Dictionary<string, string> Inherit = new Dictionary<string, string>();
        public static readonly Dictionary<string, string> FighterSeries = new Dictionary<string, string>(); // fighter -> the series logo they share
        public static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>();       // another spelling -> the roster id
        public static readonly Dictionary<string, string> Series = new Dictionary<string, string>();
        public static readonly Dictionary<string, string> StageSeries = new Dictionary<string, string>();
        public static readonly Dictionary<string, string> SeriesNames = new Dictionary<string, string>(); // series -> its title ("Kung Fu Panda")
        public static readonly Dictionary<string, string> Logos = new Dictionary<string, string>(); // fighter -> their series' logo (ui/logos/<name>.png)
        public static string Original; // the game's own emblem for its own stages (null: none yet)
        public const string OriginalSeries = "original";

        public static void Load(string dir)
        {
            Fighters.Clear();
            Inherit.Clear();
            FighterSeries.Clear();
            Aliases.Clear();
            Series.Clear();
            StageSeries.Clear();
            SeriesNames.Clear();
            Logos.Clear();
            Original = null;
            string file = Path.Combine(dir, "emblems.json");
            if (!File.Exists(file)) return;
            var o = Json.Parse(File.ReadAllText(file));
            void Fill(string key, Dictionary<string, string> into)
            {
                var m = Json.Obj(o, key);
                if (m == null) return;
                foreach (var kv in m)
                    if (kv.Value is string s && s.Length > 0) into[kv.Key] = s;
            }
            Fill("fighters", Fighters);
            Fill("inherit", Inherit);
            Fill("fighterSeries", FighterSeries);
            Fill("aliases", Aliases);
            Fill("series", Series);
            Fill("stages", StageSeries);
            Fill("seriesNames", SeriesNames);
            Fill("logos", Logos);
            Original = Json.Str(o, "original");
        }

        // The fighter whose emblem a character wears: a form (Ben's aliens: formOf), or a character listed under
        // "inherit" (Beast Boy's gorilla), takes its base fighter's. Skins are the same character, so they need nothing.
        public static string BaseFighter(string charId)
        {
            charId = Resolve(charId);
            for (int guard = 0; charId != null && guard < 8; guard++)
            {
                if (Fighters.ContainsKey(charId) || FighterSeries.ContainsKey(charId)) return charId;
                string next = null;
                if (GameData.Characters.TryGetValue(charId, out var def) && !string.IsNullOrEmpty(def.formOf)) next = def.formOf;
                else if (Inherit.TryGetValue(charId, out var b)) next = b;
                if (next == null || next == charId) break;
                charId = next;
            }
            return charId;
        }

        // A spelling of a fighter id as the roster has it ("donnie" -> "donny"; ids are lower case).
        public static string Resolve(string charId)
        {
            if (charId == null) return null;
            string id = charId.ToLowerInvariant();
            return Aliases.TryGetValue(id, out var a) ? a : Fighters.ContainsKey(id) || FighterSeries.ContainsKey(id) ? id : charId;
        }

        // A fighter's emblem name (null: none, e.g. the game's own original fighters): the shared logo of their series if
        // they're listed under "fighterSeries" (Baymax and Iron Man: Marvel; Big Lez, Donny, Sassy, Mike Nolan: The Big
        // Lez Show; Naruto and Rock Lee: the Hidden Leaf), else their own. Forms and skins resolve to their base first.
        public static string ForFighter(string charId)
        {
            if (charId == null) return null;
            string b = BaseFighter(charId);
            if (b != null && FighterSeries.TryGetValue(b, out var ser) && Series.TryGetValue(ser, out var se)) return se;
            return b != null && Fighters.TryGetValue(b, out var e) ? e : null;
        }

        // A fighter's series logo (the owner's logo sheet: ui/logos/<name>.png), drawn behind them in their portraits; forms
        // and skins resolve to their base fighter first (null: none).
        public static string LogoFor(string charId)
        {
            if (charId == null) return null;
            string id = Resolve(charId);
            for (int guard = 0; id != null && guard < 8; guard++)
            {
                if (Logos.TryGetValue(id, out var l)) return l;
                string next = null;
                if (GameData.Characters.TryGetValue(id, out var def) && !string.IsNullOrEmpty(def.formOf)) next = def.formOf;
                else if (Inherit.TryGetValue(id, out var b)) next = b;
                if (next == null || next == id) break;
                id = next;
            }
            return null;
        }

        // Where a stage comes from, as the stage select names it: the stage's own "origin" (Microsoft Paint), else its series'
        // title, else the game's own ("Brawl Circuit").
        public static string OriginOf(StageDef st)
        {
            if (st == null) return null;
            if (!string.IsNullOrEmpty(st.origin)) return st.origin;
            var s = SeriesOf(st.id);
            if (s != null && SeriesNames.TryGetValue(s, out var n)) return n;
            return SeriesNames.TryGetValue(OriginalSeries, out var o) ? o : "Brawl Circuit";
        }

        // The world a stage belongs to (null: not tied to one).
        public static string SeriesOf(string stageId) =>
            stageId != null && StageSeries.TryGetValue(stageId, out var s) ? s : null;

        // A stage's emblem: its series', the game's own for an original stage, else none (null: the slot stays hidden).
        // It's the stage's world's, whoever the players picked.
        public static string ForStage(string stageId)
        {
            var s = SeriesOf(stageId);
            if (s == null) return null;
            if (s == OriginalSeries) return Original;
            return Series.TryGetValue(s, out var e) ? e : null;
        }
    }
}
