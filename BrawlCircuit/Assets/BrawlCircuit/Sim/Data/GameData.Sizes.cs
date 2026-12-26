// =============================================================================
// GameData.Sizes.cs - a fighter at another size (Fighter.size: Arcade's boss, a swarm's small ones): their own file read again
// with every length in it (body, hitboxes, throws, shots) x the size. Timing, damage and knockback stay; they're as much
// heavier as they're bigger and jump as many of their own heights. The view fits the model to the height, as ever.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;

namespace BrawlCircuit.Sim
{
    public static partial class GameData
    {
        static string dataDir;
        static readonly Dictionary<(string, double), CharacterDef> sized = new Dictionary<(string, double), CharacterDef>();
        static readonly HashSet<string> Lengths = new HashSet<string>
        {
            "height", "shieldY", "shieldR", "x", "y", "x1", "y1", "x2", "y2", "w", "h", "r", "releaseX", "releaseY", "range", "reach",
            "spawnY", "lift", "near", "far", "crawlHeight", "chain", "haulFrom", "reach2", "taut",
        };
        static readonly HashSet<string> Jumps = new HashSet<string> { "fullHop", "shortHop", "doubleJump" };

        // Every fighter's numbers in use, the sized ones too.
        public static IEnumerable<CharacterDef> AllDefs
        {
            get
            {
                foreach (var c in Characters.Values) yield return c;
                foreach (var c in sized.Values) yield return c;
            }
        }

        public static CharacterDef Sized(string id, double size)
        {
            if (sized.TryGetValue((id, size), out var c)) return c;
            var o = Json.Parse(File.ReadAllText(Path.Combine(dataDir, "characters", id + ".json")));
            Scale(o, size);
            c = CharacterDef.From(o);
            sized[(id, size)] = c;
            MovementFeel.Use(MovementFeel.Current); // (the match's movement, on them too)
            return c;
        }

        static void Scale(object o, double s)
        {
            if (o is Dictionary<string, object> d)
                foreach (var k in new List<string>(d.Keys))
                {
                    if (d[k] is double v)
                    {
                        if (Lengths.Contains(k) || k == "weight") d[k] = v * s;
                        else if (Jumps.Contains(k)) d[k] = v * Math.Sqrt(s);
                    }
                    else Scale(d[k], s);
                }
            else if (o is List<object> l)
                foreach (var v in l) Scale(v, s);
        }
    }
}
