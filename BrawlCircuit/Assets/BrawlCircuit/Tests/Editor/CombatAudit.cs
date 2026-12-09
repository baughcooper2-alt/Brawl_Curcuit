// =============================================================================
// CombatAudit.cs - every fighter's moves played for real against a dummy, to find
// where attacks miss that shouldn't. Each move is done (MoveInputs, the buttons a
// player presses) at a run of distances from a dummy standing still, then at its
// middle distance against a dummy walking in, walking away, crouching and jumping.
//
//   * A "hole": a distance the move misses at with a hit both nearer and further
//     away - something passing through the body between two ticks (tunnelling), or
//     a gap between a swing's boxes. CombatAudit.Holes() fails on any.
//   * "Swept": distances it only lands at thanks to the hitbox interpolation that
//     carries a swing from one box to the next (HITBOX_ARC_MAX; with it off they'd
//     miss).
//   * Notes for a visual review: a box reaching unusually far for the body, a stretched
//     box, a move whose boxes never reach the dummy at all.
// A spatial check, not proof the hit looks right: weapons, beams, counters and odd
// bodies still want a look in the game (dev mode's 2 key draws the boxes).
//
// The standalone runner writes the report: dotnet run -c Release --project
// unity/SimTests -- --combat-report=docs/COMBAT_AUDIT.md
// =============================================================================
using System;
using System.Collections.Generic;
using System.Text;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class CombatAudit
    {
        public const string Dummy = "vanta"; // a mid-sized, mid-weight body (98) to hit
        const double Step = 2;

        // The moves tried: the attacks and specials (grabs and throws are checked by MoveChecks).
        static readonly string[] Tried =
        {
            "jab1", "jab", "ftilt", "utilt", "dtilt", "dashAttack", "fsmash", "usmash", "dsmash",
            "nair", "fair", "bair", "uair", "dair", "nspecial", "sspecial", "uspecial", "dspecial",
        };

        public class Row
        {
            public string charId, move, boxes = "", holes = "", swept = "", moving = "", notes = "";
            public double hitFrom = -1, hitTo = -1;
            public bool melee, review, hole;
        }

        // What dummy does while the move comes out.
        enum Dummyness { Stand, WalkIn, WalkAway, Crouch, Jump }

        static SimWorld World(string attacker)
        {
            var cfg = new WorldConfig { stageId = "thefinalline", seed = 1, stocks = 3, skipCountdown = true };
            cfg.players.Add(new PlayerConfig { charId = attacker });
            cfg.players.Add(new PlayerConfig { charId = Dummy });
            return SimWorld.Create(cfg);
        }

        // Does `move` hit the dummy standing `dist` in front? (the first 110 ticks after its buttons)
        // An aerial counts if it lands thrown at any point of a short hop: on the way up (the recipe), at the top or on the way
        // down (as Smash players short-hop them).
        static bool Lands(string attacker, string move, double dist, Dummyness how = Dummyness.Stand)
        {
            if (LandsAt(attacker, move, dist, how, 0)) return true;
            if (!move.EndsWith("air")) return false;
            foreach (int late in Lates) if (LandsAt(attacker, move, dist, how, late)) return true;
            return false;
        }

        static readonly int[] Lates = { 12, 20, 28 }; // (thrown later in the hop: at the top, falling, nearly down)

        static bool LandsAt(string attacker, string move, double dist, Dummyness how, int late)
        {
            var w = World(attacker);
            int side = move == "bair" ? -1 : 1; // (a back air: the dummy behind them)
            if (!w.DevPlace(0, -40, 1) || !w.DevPlace(1, -40 + side * dist, -side)) return false;
            var you = new List<InputFrame>();
            if (!MoveInputs.For(move, 1, you, out _)) return false;
            if (late > 0) you.InsertRange(you.Count - 1, new InputFrame[late]); // (InputFrame's default: nothing pressed)
            InputFrame Them(int t) => how switch
            {
                Dummyness.WalkIn => InputFrame.Make(-0.5 * side, 0, 0, 0, 0),
                Dummyness.WalkAway => InputFrame.Make(0.5 * side, 0, 0, 0, 0),
                Dummyness.Crouch => InputFrame.Make(0, -1, 0, 0, 0),
                Dummyness.Jump => t == 0 ? InputFrame.Make(0, 0, 0, 0, Btn.Jump) : InputFrame.Neutral,
                _ => InputFrame.Neutral,
            };
            // (walking away, they start a little closer so the move still has something to reach; a jump is a full hop
            // taken as the move starts)
            var inp = new InputFrame[2];
            for (int t = 0; t < 110; t++)
            {
                inp[0] = t < you.Count ? you[t] : InputFrame.Neutral;
                inp[1] = Them(t);
                w.Step(inp);
                foreach (var e in w.events)
                    if (e.type == "hit" && e.port == 1 && e.attacker == 0) return true;
                if (w.fighters[1].percent > 0) return true; // (a hit with no flinch of its own: Frozone's mist)
            }
            return false;
        }

        static string Ranges(List<double> ds)
        {
            if (ds.Count == 0) return "";
            var sb = new StringBuilder();
            double a = ds[0], b = ds[0];
            void Flush() { if (sb.Length > 0) sb.Append(", "); sb.Append(a == b ? $"{a:0}" : $"{a:0}-{b:0}"); }
            for (int i = 1; i < ds.Count; i++)
            {
                if (ds[i] - b <= Step + 0.01) { b = ds[i]; continue; }
                Flush();
                a = b = ds[i];
            }
            Flush();
            return sb.ToString();
        }

        public static Row Audit(string charId, string move, bool moving = true)
        {
            var def = GameData.Character(charId);
            var m = def.Move(move);
            var row = new Row { charId = charId, move = move };
            if (m == null) return null;
            row.melee = m.hitboxes.Count > 0;
            double far = 0;
            var parts = new List<string>();
            foreach (var hb in m.hitboxes)
            {
                double reach = Math.Max(hb.x, hb.x2 ?? hb.x) + hb.r;
                far = Math.Max(far, reach);
                parts.Add($"{hb.id}:f{hb.start}-{hb.end} ({hb.x:0},{hb.y:0}) r{hb.r:0}" + (hb.x2.HasValue || hb.y2.HasValue ? " stretched" : "") + (hb.isGrab ? " grab" : ""));
                // far out on its own: worth a look, unless it's a beam (stretched) or a wave along the floor (Club Penguin's ice)
                if (reach > def.height * 1.6 && !hb.isGrab)
                {
                    bool beamOrWave = hb.x2.HasValue || hb.y2.HasValue || hb.y < def.height * 0.2;
                    row.notes += $"box {hb.id} reaches {reach:0} (body {def.height:0} tall{(beamOrWave ? ": a beam / floor wave" : "")}); ";
                    row.review |= !beamOrWave;
                }
            }
            row.boxes = string.Join("; ", parts);
            if (MoveInputs.NeedsSomethingFirst(def, move)) { row.notes += "needs something first (not tried); "; return row; }
            double limit = Math.Max(far, 30) + GameData.Character(Dummy).ecbW + 20;
            var hit = new List<double>();
            var all = new List<(double d, bool on)>();
            for (double d = 4; d <= limit; d += Step)
            {
                bool on = Lands(charId, move, d);
                all.Add((d, on));
                if (on) hit.Add(d);
            }
            if (hit.Count == 0)
            {
                string why = Condition(m);
                if (!row.melee) row.notes += "no hitboxes of its own (a shot / a special state); ";
                else if (move.StartsWith("u")) row.notes += "never hit the standing dummy (an anti-air: up and over them); ";
                else if (why != null) row.notes += "never hit the standing dummy: " + why + "; ";
                else { row.notes += "never hit the standing dummy; "; row.review = true; }
                return row;
            }
            row.hitFrom = hit[0];
            row.hitTo = hit[hit.Count - 1];
            var holes = new List<double>();
            foreach (var (d, on) in all) if (!on && d > row.hitFrom && d < row.hitTo) holes.Add(d);
            row.holes = Ranges(holes);
            row.hole = holes.Count > 0;
            // the same distances with the swing interpolation off: what only lands thanks to it
            double was = Mech.HITBOX_ARC_MAX;
            Mech.HITBOX_ARC_MAX = 0;
            var swept = new List<double>();
            try { foreach (var d in hit) if (!Lands(charId, move, d)) swept.Add(d); }
            finally { Mech.HITBOX_ARC_MAX = was; }
            row.swept = Ranges(swept);
            if (moving)
            {
                double mid = (row.hitFrom + row.hitTo) / 2;
                var ms = new List<string>();
                foreach (Dummyness how in new[] { Dummyness.WalkIn, Dummyness.WalkAway, Dummyness.Crouch, Dummyness.Jump })
                    ms.Add(how + (Lands(charId, move, how == Dummyness.WalkAway ? Math.Max(4, mid - 6) : mid, how) ? " hit" : " miss"));
                row.moving = string.Join(", ", ms);
            }
            // (an aerial's hole is height: a short hop carrying the swing or its shots just over the dummy's head at those
            // distances; reported, not flagged)
            if (row.hole && !Array.Exists(Grounded, g => g == move)) row.notes += "the hole is height: a short hop carries it over the dummy there; ";
            if (m.events.Exists(e => e.t == "proj") || m.hitboxes.Exists(h => h.x2.HasValue || h.y2.HasValue))
                row.notes += "shots / stretched boxes checked on the clip (tools/fighters/review_moves.py: docs/COMBAT_REVIEW.md); ";
            return row;
        }

        // The swing interpolation at work. Vanta's up smash is swapped for a test swing: two boxes of one strike on
        // consecutive frames, far enough apart that a dummy between them is missed with the interpolation off and hit
        // with it on.
        public static string SwingSwept()
        {
            double was = Mech.HITBOX_ARC_MAX;
            var m = GameData.Character("vanta").Move("usmash");
            var saved = m.hitboxes;
            var first = saved[0];
            HitboxDef Box(int id, int fr, double x) => new HitboxDef
            {
                id = id, start = fr, end = fr, group = first.group, x = x, y = 8, r = 3,
                dmg = first.dmg, angle = first.angle, bkb = first.bkb, kbg = first.kbg,
            };
            try
            {
                m.hitboxes = new List<HitboxDef> { Box(0, first.start, 2), Box(1, first.start + 1, 19) };
                for (int d = 4; d <= 30; d++)
                {
                    Mech.HITBOX_ARC_MAX = 0;
                    bool off = LandsAt("vanta", "usmash", d, Dummyness.Stand, 0);
                    Mech.HITBOX_ARC_MAX = was;
                    if (off) continue;
                    if (LandsAt("vanta", "usmash", d, Dummyness.Stand, 0)) return null;
                    return "the test swing passed through the dummy " + d + " away (between its boxes) even with the interpolation";
                }
                return "the test swing hit everywhere up close even without the interpolation: nothing to show";
            }
            finally
            {
                Mech.HITBOX_ARC_MAX = was;
                m.hitboxes = saved;
            }
        }

        // Why a move can't land on a dummy just standing there by pressing its buttons once (null: no reason, it should).
        static string Condition(MoveDef m)
        {
            if (m.counter != null) return "a counter (it hits back when struck)";
            if (m.thrust != null) return "held: it only hits while the button's held";
            if (m.hitboxes.Exists(h => h.airOnly)) return "only hits someone in the air";
            if (m.hitboxes.TrueForAll(h => h.full)) return "only a full charge hits";
            if (m.soulCost > 0) return "needs its meter full (else it's another move)";
            return null;
        }

        // Everyone on the roster, and the forms they turn into (Ben 10's aliens: fighters of their own on the extras)
        static IEnumerable<string> Fighters()
        {
            foreach (var id in GameData.CharacterOrder)
            {
                yield return id;
                var forms = GameData.Character(id).forms;
                if (forms != null) foreach (var f in forms.cycle) if (GameData.Characters.ContainsKey(f)) yield return f;
            }
        }

        public static IEnumerable<Row> All(bool moving = true)
        {
            foreach (var id in Fighters())
                foreach (var mv in Tried)
                {
                    if (GameData.Character(id).Move(mv) == null) continue;
                    var r = Audit(id, mv, moving);
                    if (r != null) yield return r;
                }
        }

        // The check: no grounded attack of anyone's has a hole in its reach against a dummy standing still. (An aerial's
        // can be a matter of height - a short hop carrying the swing just over a head - so those are only reported.)
        static readonly string[] Grounded = { "jab1", "jab", "ftilt", "utilt", "dtilt", "dashAttack", "fsmash", "usmash", "dsmash" };

        public static string Holes()
        {
            var bad = new List<string>();
            foreach (var id in Fighters())
                foreach (var mv in Grounded)
                {
                    if (GameData.Character(id).Move(mv) == null) continue;
                    var r = Audit(id, mv, false);
                    if (r != null && r.hole) bad.Add($"{r.charId} {r.move} misses at {r.holes} (hits {r.hitFrom:0}-{r.hitTo:0})");
                }
            return bad.Count == 0 ? null : bad.Count + " moves with holes: " + string.Join("; ", bad);
        }

        public static string Report()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Combat audit");
            sb.AppendLine();
            sb.AppendLine("Generated by `dotnet run -c Release --project unity/SimTests -- --combat-report=docs/COMBAT_AUDIT.md`");
            sb.AppendLine("(`Tests/Editor/CombatAudit.cs`). Every fighter's attacks and specials done for real (the buttons a player");
            sb.AppendLine($"presses) against a dummy ({GameData.Character(Dummy).name}) standing still at every {Step:0} units of distance,");
            sb.AppendLine("then at the middle of the move's reach against the dummy walking in, walking away, crouching and jumping.");
            sb.AppendLine();
            sb.AppendLine("* **Hits at**: the distances (feet to feet) the move lands at against the standing dummy.");
            sb.AppendLine("* **Holes**: distances it misses at with a hit both nearer and further: tunnelling, or a gap between a");
            sb.AppendLine("  swing's boxes. Grounded attacks must have none (`combat: no holes in anyone's grounded attacks` fails");
            sb.AppendLine("  otherwise); an aerial's can be height (a short hop carrying the swing just over the head).");
            sb.AppendLine("* **Swept**: distances it lands at only because of hitbox interpolation (a swing carried from one box to");
            sb.AppendLine("  the next): before it, these whiffed through the body.");
            sb.AppendLine("* **Review**: what's left for a look in the game (dev mode's 2 key draws the boxes): an aerial with a hole in");
            sb.AppendLine("  its reach, a normal that never lands on the dummy with no reason it shouldn't, a box far out that isn't a");
            sb.AppendLine("  beam or a wave along the floor. Shots and stretched boxes are checked against the clip on the model by");
            sb.AppendLine("  `tools/fighters/review_moves.py` ([COMBAT_REVIEW.md](COMBAT_REVIEW.md)).");
            sb.AppendLine();
            int moves = 0, holes = 0, swept = 0, review = 0;
            var rows = new List<Row>(All());
            foreach (var r in rows)
            {
                moves++;
                if (r.hole) holes++;
                if (r.swept != "") swept++;
                if (r.review) review++;
            }
            sb.AppendLine($"**{moves} moves of {new List<string>(Fighters()).Count} fighters: {holes} with holes, {swept} landing further thanks to interpolation, {review} to review by eye.**");
            string cur = null;
            foreach (var r in rows)
            {
                if (r.charId != cur)
                {
                    cur = r.charId;
                    sb.AppendLine();
                    sb.AppendLine($"## {GameData.Character(cur).name} (`{cur}`)");
                    sb.AppendLine();
                    sb.AppendLine("| Move | Hitboxes (id: frames (x,y) radius) | Hits at | Holes | Swept | Moving dummy | Review | Notes |");
                    sb.AppendLine("|---|---|---|---|---|---|---|---|");
                }
                string at = r.hitFrom < 0 ? "-" : $"{r.hitFrom:0}-{r.hitTo:0}";
                sb.AppendLine($"| {r.move} | {(r.boxes == "" ? "-" : r.boxes)} | {at} | {r.holes} | {r.swept} | {r.moving} | {(r.review ? "yes" : "")} | {r.notes.TrimEnd(' ', ';')} |");
            }
            return sb.ToString();
        }
    }
}
