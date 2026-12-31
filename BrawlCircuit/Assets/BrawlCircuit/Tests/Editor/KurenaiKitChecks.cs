// =============================================================================
// KurenaiKitChecks.cs - Kurenai's kit (data/characters/kurenai.json; Sim/Engine/Kurenai.cs; the owner's list is docs/kurenai-moveset.md):
// every listed move there with a clip key of its own, and each of her own rules doing what the list says.
// Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class KurenaiKitChecks
    {
        static readonly string[] Moves =
        {
            "jab1", "jab2", "jab3", "dashAttack", "ftilt", "utilt", "dtilt", "lowCut", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair",
            "grab", "dashGrab", "pivotGrab", "pummel", "fthrow", "bthrow", "uthrow", "dthrow", "getupAttack", "getupAttackDown", "getupAttackTrip", "ledgeAttack",
            "nspecial", "moonCut", "sspecial", "phantomCut", "uspecial", "dspecial", "foxBehind", "super1", "super2", "breaker", "breakerThrow", "tauntUp", "tauntDown", "tauntSide", "tauntLeft",
        };

        static SimWorld World(double gap = 30, string foe = "darwin", bool supers = false, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true, surge = supers, supers = supers };
            cfg.players.Add(new PlayerConfig { charId = "kurenai" });
            cfg.players.Add(new PlayerConfig { charId = foe });
            var w = SimWorld.Create(cfg);
            Run(w, 90);
            var a = w.fighters[0];
            var b = w.fighters[1];
            a.x = a.prevX = 0; a.facing = 1;
            b.x = b.prevX = gap; b.facing = -1;
            a.invincible = b.invincible = 0;
            return w;
        }

        const double Fresh = 1.2 * 1.05; // (1v1, and a move she hasn't just used)

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        static void Drive(SimWorld w, int n, Func<int, InputFrame> p0, Action each = null, Func<int, InputFrame> p1 = null)
        {
            var inp = new InputFrame[2];
            for (int k = 0; k < n; k++)
            {
                inp[0] = p0(k);
                inp[1] = p1 != null ? p1(k) : InputFrame.Neutral;
                w.Step(inp);
                each?.Invoke();
            }
        }

        static void Run(SimWorld w, int n, Action each = null) => Drive(w, n, k => InputFrame.Neutral, each);

        static void Lift(Fighter f, double y)
        {
            f.y = f.prevY = y; f.vx = f.vy = 0;
            f.grounded = false; f.groundId = -1; f.jumpsUsed = 1;
            f.EnterState(FState.AIR);
        }

        static bool Hurt(Fighter f) => f.state == FState.HITSTUN || f.state == FState.TUMBLE;

        static SimWorld Doing(string move, double gap, double up = 0, double foeUp = 0)
        {
            var w = World(gap);
            var a = w.fighters[0];
            if (up > 0) Lift(a, up);
            if (up + foeUp > 0) Lift(w.fighters[1], up + foeUp);
            string kind = GameData.Character("kurenai").Move(move).kind;
            a.EnterState(kind == "air" ? FState.AIR_ATTACK : kind == "special" ? FState.SPECIAL : FState.ATTACK, move);
            return w;
        }

        public static string EveryMove()
        {
            var c = GameData.Character("kurenai");
            var anims = new HashSet<string>();
            foreach (var id in Moves)
            {
                var m = c.Move(id);
                if (m == null) return "no " + id;
                if (!anims.Add(m.anim ?? id)) return id + " shares its clip with another move";
            }
            if (c.moves.Count != Moves.Length) return "she has moves that aren't on the list";
            var w = World(13);
            var seen = new List<string>();
            int hits = 0;
            Drive(w, 100, k => I(0, 0, k < 40 && k % 6 == 0 ? Btn.Attack : 0), () =>
            {
                var f = w.fighters[0];
                if (f.move != null && f.state == FState.ATTACK && (seen.Count == 0 || seen[seen.Count - 1] != f.move)) seen.Add(f.move);
                foreach (var e in w.events) if (e.type == "hit" && e.port == 1) hits++;
            });
            if (string.Join(",", seen.Take(3)) != "jab1,jab2,jab3") return "the jab goes " + string.Join(",", seen);
            if (hits < 4) return "the whole string hits " + hits + " times";
            foreach (var (move, gap, up, off) in new[] { ("dashAttack", 26.0, 0.0, 0.0), ("ftilt", 21.0, 0, 0), ("utilt", 8.0, 0, 0), ("lowCut", 18.0, 0, 0), ("fsmash", 24.0, 0, 0), ("usmash", 3.0, 0, 0), ("dsmash", 17.0, 0, 0), ("dsmash", -17.0, 0, 0),
                ("nair", 12.0, 60, 0), ("nair", -12.0, 60, 0), ("fair", 16.0, 60, 0), ("bair", -15.0, 60, 0), ("uair", 2.0, 60, 20), ("dair", 0.0, 60, -18), ("ledgeAttack", 17.0, 0, 0), ("getupAttack", 11.0, 0, 0), ("getupAttack", -11.0, 0, 0),
                ("getupAttackDown", -13.0, 0, 0), ("getupAttackTrip", 12.0, 0, 0), ("sspecial", 20.0, 0, 0), ("sspecial", 40.0, 0, 0), ("phantomCut", 30.0, 0, 0), ("uspecial", 5.0, 0, 0) })
            {
                w = Doing(move, gap, up, off);
                Run(w, 90);
                if (w.fighters[1].percent <= 0) return $"{move} misses somebody {gap} away";
            }
            return null;
        }

        // Special held for `held` frames, let go, and tapped again: what it does to somebody `gap` away, and the power there was in the sword.
        static (double dmg, int stored) Crescent(int held, double gap = 60)
        {
            var w = World(gap - 75);
            w.fighters[1].x = w.fighters[1].prevX = gap - 75;
            w.fighters[0].x = w.fighters[0].prevX = -75;
            int stored = 0;
            Drive(w, held + 160, k => I(0, 0, k < held || (k > held + 40 && k < held + 43) ? Btn.Special : 0), () => stored = Math.Max(stored, w.fighters[0].moon));
            return (w.fighters[1].percent, w.fighters[0].moon > 0 ? -1 : stored);
        }

        public static string Charge()
        {
            int all = GameData.Character("kurenai").kurenai.moon.full;
            var (tap, little) = Crescent(12);
            var (half, some) = Crescent(50);
            var (full, most) = Crescent(110);
            if (little <= 0 || little > all / 4) return "a short hold leaves " + little + " in the sword";
            if (some <= little || some >= all || most != all) return $"held on it's {some}, then {most} of {all}";
            if (tap <= 0) return "a small crescent misses";
            if (half < tap * 1.15 || full < half * 1.4) return $"small {tap:0.0}, half {half:0.0}, full {full:0.0}";
            if (Crescent(50, 155).dmg > 0 || Crescent(110, 155).dmg > 0) return "a crescent goes further than three quarters of the stage";
            if (Crescent(110, 120).dmg <= 0) return "a full one doesn't go most of the way across";
            // held, nothing leaves the sword; and with something in it, holding on gathers more instead of swinging
            var w = World(60);
            bool shot = false;
            Drive(w, 140, k => I(0, 0, k < 30 || (k > 70 && k < 100) ? Btn.Special : 0), () => shot |= w.projectiles.Count > 0);
            return shot ? "holding it lets a crescent go" : w.fighters[0].moon < 250 ? "a second hold adds nothing: " + w.fighters[0].moon : null;
        }

        public static string Ghost()
        {
            var none = World(100);
            Drive(none, 40, k => I(0, k < 3 ? -1 : 0, k == 1 ? Btn.Special : 0));
            if (none.fighters[0].ghostOn) return "a ghost comes out with nothing in the sword";
            var w = World(100);
            var a = w.fighters[0];
            a.moon = 300;
            int life = 0, jumps = 0;
            Drive(w, 420, k => I(0, k < 3 ? -1 : 0, k == 1 ? Btn.Special : 0), () => { if (a.ghostOn) life++; });
            if (life < 280 || life > 310 || a.ghostOn || a.moon != 0) return $"300 of power keeps it out {life} frames, {a.moon} left";
            foreach (var (what, lx, ly, bit, up, gap, foeUp) in new[] { ("jab", 0.0, 0.0, Btn.GhostQuick, 0.0, 20.0, 0.0), ("forward", 0.6, 0, Btn.GhostQuick, 0, 26, 0), ("up", 0, 0.6, Btn.GhostQuick, 0, 3, 14), ("low", 0, -0.6, Btn.GhostQuick, 0, 14, 0), ("behind", -0.6, 0, Btn.GhostQuick, 0, -26, 0),
                ("smash", 0, 0, Btn.GhostStrong, 0, 28, 0), ("up smash", 0, 1, Btn.GhostStrong, 0, 2, 18), ("down smash", 0, -0.6, Btn.GhostStrong, 0, -16, 0), ("in the air", 0, 0, Btn.GhostQuick, 60, 18, 0), ("back air", -0.6, 0, Btn.GhostQuick, 60, -22, 0) })
            {
                w = World(gap);
                a = w.fighters[0];
                a.moon = 600; a.ghostOn = true; a.ghostX = a.x - 13; a.ghostY = a.y;
                if (up > 0) Lift(a, up);
                if (up + foeUp > 0) Lift(w.fighters[1], up + foeUp);
                double plain = 0;
                Drive(w, 70, k => I(k < 6 ? lx : 0, k < 6 ? ly : 0, k == 1 ? bit : 0), () => { if (a.hitlag > 0) plain++; if (a.state == FState.JUMP_SQUAT || (up == 0 && !a.grounded)) jumps++; });
                if (w.fighters[1].percent <= 0) return $"the ghost's {what} misses somebody {gap} away";
                if (plain > 0) return $"the ghost's {what} stops her too";
                if (jumps > 3) return $"she jumps as the ghost does its {what}";
            }
            // both at once: she swings, and so does it
            w = World(20);
            a = w.fighters[0];
            a.moon = 600; a.ghostOn = true;
            var by = new HashSet<bool>();
            Drive(w, 60, k => I(0.6, 0, k == 1 ? Btn.Attack | Btn.GhostStrong : 0), () => { foreach (var e in w.events) if (e.type == "hit" && e.port == 1) by.Add(e.projectile); });
            if (by.Count != 2) return "she and the ghost can't strike together";
            // held, down special calls it back; and firing the sword ends it
            w = World(100);
            a = w.fighters[0];
            a.moon = 500; a.ghostOn = true;
            Drive(w, 60, k => I(0, k < 3 ? -1 : 0, k > 0 && k < 24 ? Btn.Special : 0));
            if (a.ghostOn || a.moon < 400) return "called back, it takes the power with it: " + a.moon;
            a.ghostOn = true;
            Drive(w, 60, k => I(0, 0, k == 1 ? Btn.Special : 0));
            return a.ghostOn || a.moon > 0 ? "the ghost outlives the crescent" : null;
        }

        // Down special tapped with it out: they change places.
        public static string Trade()
        {
            int cost = GameData.Character("kurenai").kurenai.ghost.cost;
            SimWorld Out(double gap, double ghost, double up = 0, double ghostUp = 0)
            {
                var q = World(gap);
                var f = q.fighters[0];
                if (up > 0) Lift(f, up);
                f.moon = 600; f.ghostOn = true; f.ghostX = f.ghostPX = f.ghostToX = ghost; f.ghostY = f.ghostPY = f.ghostToY = ghostUp; f.ghostStay = 60;
                return q;
            }
            InputFrame Tap(int k) => I(0, k < 3 ? -1 : 0, k == 1 || k == 2 ? Btn.Special : 0);
            var w = Out(20, 45);
            var a = w.fighters[0];
            int swaps = 0, free = -1, t = 0;
            double off = 9;
            Drive(w, 40, Tap, () => { t++; foreach (var e in w.events) if (e.type == "kurSwap") { swaps++; off = Math.Abs(a.x - 45) + Math.Abs(a.ghostX) + (a.grounded ? 0 : 50) + (a.facing == -1 ? 0 : 50); } if (swaps > 0 && free < 0 && a.state == FState.IDLE) free = t; });
            if (swaps != 1 || off > 1.5) return $"{swaps} swaps, {off:0.0} out of place";
            if (!a.ghostOn || a.moon > 600 - cost || a.moon < 600 - cost - 45) return "it's left with " + a.moon;
            if (free < 0 || free > 22) return "she's free after " + free;
            // it goes on with its blow from where she was
            w = Out(12, 60);
            a = w.fighters[0];
            double at = 0;
            string blow = null;
            Drive(w, 60, k => { var i = Tap(k); if (k == 1) i.buttons |= Btn.GhostQuick; return i; }, () => { foreach (var e in w.events) if (e.type == "kurSwap") { at = a.ghostX; blow = a.ghostMove; } });
            if (blow == null || Math.Abs(at) > 1.5) return $"its blow doesn't carry on from her place ({blow}, {at:0.0})";
            // off the stage and back to where it stands; and only once in the air
            w = Out(-60, 0);
            a = w.fighters[0];
            var (_, x2, top) = Floor(w);
            a.x = a.prevX = x2 + 30; a.y = a.prevY = top - 10; a.vx = a.vy = 0; a.grounded = false; a.groundId = -1; a.EnterState(FState.AIR);
            a.ghostX = a.ghostToX = a.ghostPX = x2 - 20; a.ghostY = a.ghostToY = a.ghostPY = top;
            Drive(w, 30, Tap);
            if (!a.grounded || a.x > x2) return "from off the stage it doesn't bring her home";
            w = Out(-60, 40, 90, 90);
            a = w.fighters[0];
            swaps = 0;
            Drive(w, 60, k => I(0, k % 26 < 3 ? -1 : 0, k % 26 == 1 ? Btn.Special : 0), () => { foreach (var e in w.events) if (e.type == "kurSwap") swaps++; });
            return swaps != 1 ? $"in the air they change places {swaps} times" : null;
        }

        // From any distance to it, neither dash carries her over the edge along the ground.
        public static string Edge()
        {
            foreach (int side in new[] { 1, -1 })
                for (double from = 0; from < 90; from += 1.7)
                {
                    var w = World(0);
                    var (x1, x2, _) = Floor(w);
                    var a = w.fighters[0];
                    a.x = a.prevX = side > 0 ? x2 - 1 - from : x1 + 1 + from;
                    a.facing = side;
                    Drive(w, 90, k => I(k < 2 || (k > 14 && k < 19) ? 0.9 * side : 0, 0, k == 0 || k == 16 ? Btn.Special : 0));
                    if (a.stocks < 3 || a.move != null && a.state == FState.FALL_SPECIAL || a.x > x2 + 1 || a.x < x1 - 1) return $"{from:0.0} from the edge her dashes take her off it";
                }
            return null;
        }

        // Down and attack catches a blow (dtilt), pressed as a player would.
        public static string Parry()
        {
            var w = World(14);
            var a = w.fighters[0];
            var b = w.fighters[1];
            b.EnterState(FState.ATTACK, "ftilt");
            bool caught = false;
            Drive(w, 80, k => I(0, k < 4 ? -0.6 : 0, k == 1 ? Btn.Attack : 0), () => { foreach (var e in w.events) caught |= e.type == "kurFox"; });
            return !caught ? "down and attack doesn't catch a blow (" + a.move + ")" : a.percent > 0 ? "it lands on her as well" : null;
        }

        // How far she has gone with special pressed `presses` times in all, stick (lx, ly); and how she ends up.
        static (double x, double y, int cuts, bool fell) Steps(int presses, double lx, double ly, double up, bool fire = false)
        {
            var w = World(-110);
            var a = w.fighters[0];
            if (up > 0) Lift(a, up);
            if (fire) a.spiritLeft = 600;
            double x = a.x, y = a.y, top = 0, far = 0;
            int cuts = 0, inst = -1;
            bool fell = false;
            Drive(w, 100, k => I(k == 0 ? 0.9 : k > 4 ? lx : 0, k > 4 ? ly : 0, k == 0 || (k % 20 == 0 && k / 20 < presses) ? Btn.Special : 0), () =>
            {
                if (a.move == "phantomCut" && a.state == FState.SPECIAL && a.moveInstance != inst) { inst = a.moveInstance; cuts++; }
                fell |= a.state == FState.FALL_SPECIAL;
                if (a.state == FState.SPECIAL) { far = a.x - x; top = Math.Max(top, a.y - y); }
            });
            return (far, top, cuts, fell);
        }

        public static string PhantomStep()
        {
            var one = Steps(1, 0, 0, 0);
            if (one.cuts != 0 || one.x < 35 || one.x > 75) return $"one press: {one}";
            var two = Steps(4, 0, 0, 0);
            if (two.cuts != 1) return $"pressed on and on she dashes again {two.cuts} times";
            if (two.x < one.x + 30) return $"the second dash adds {two.x - one.x:0}";
            var air = Steps(2, 0, 1, 70);
            if (air.cuts != 1 || air.y < 25) return $"in the air, stick up: {air}";
            if (!air.fell) return "she can still act after the second dash in the air";
            if (Steps(1, 0, 0, 90).fell) return "one dash in the air already leaves her helpless";
            var lit = Steps(4, 0, 0, 0, true);
            if (lit.cuts != 2) return $"with the fire lit she dashes again {lit.cuts} times";
            var w = World(40);
            Drive(w, 60, k => I(k == 0 ? 0.9 : 0, 0, k == 0 || k == 16 ? Btn.Special : 0));
            return w.fighters[1].percent > 0 ? null : "the second dash cuts nobody";
        }

        public static string Fox()
        {
            foreach (int side in new[] { 1, -1 })
            {
                var w = World(12 * side);
                var a = w.fighters[0];
                var b = w.fighters[1];
                a.EnterState(FState.SPECIAL, "dtilt");
                Run(w, 3);
                b.facing = -side;
                b.EnterState(FState.ATTACK, "ftilt");
                bool behind = false, struck = false;
                Run(w, 90, () =>
                {
                    foreach (var e in w.events)
                    {
                        if (e.type == "kurFox") behind = (a.x - b.x) * side > 0 && a.facing == -side;
                        if (e.type == "hit" && e.port == 1) struck = true;
                    }
                });
                if (a.percent > 0) return "the blow lands on her: " + a.percent;
                if (!behind) return "she isn't behind them, facing them, from side " + side;
                if (!struck || b.percent < 10) return "her answer does " + b.percent;
            }
            // by the edge she stays on the stage
            var g = World(12);
            var (x1, x2, _) = Floor(g);
            g.fighters[1].x = g.fighters[1].prevX = x2 - 2;
            g.fighters[0].x = g.fighters[0].prevX = x2 - 14;
            g.fighters[0].EnterState(FState.SPECIAL, "dtilt");
            Run(g, 3);
            g.fighters[1].EnterState(FState.ATTACK, "ftilt");
            Run(g, 80);
            if (g.fighters[0].stocks < 3 || g.fighters[0].x > x2 + 1) return "answering at the edge drops her off it";
            // missed: she pays for it
            var m = World(100);
            m.fighters[0].EnterState(FState.SPECIAL, "dtilt");
            int busy = 0;
            Run(m, 80, () => { if (m.fighters[0].state == FState.SPECIAL) busy++; });
            return busy < 38 ? "nobody hits her and she's free after " + busy : null;
        }

        static (double x1, double x2, double top) Floor(SimWorld w)
        {
            var s = w.Stage.surfaces.OrderByDescending(q => q.x2 - q.x1).First();
            return (s.x1, s.x2, s.YAt(0));
        }

        public static string Foxes()
        {
            var w = World(45);
            var a = w.fighters[0];
            a.EnterState(FState.SPECIAL, "super1");
            int sent = 0, hits = 0, free = -1, t = 0;
            var heights = new List<double>();
            Run(w, 90, () =>
            {
                t++;
                foreach (var e in w.events)
                {
                    if (e.type == "kurClone") { sent++; heights.Add(e.y - a.y); }
                    if (e.type == "hit" && e.port == 1) hits++;
                }
                if (free < 0 && a.state == FState.IDLE) free = t;
            });
            if (sent != 3) return sent + " clones";
            if (heights.Distinct().Count() != 3) return "they come from the same height";
            if (hits != 3) return hits + " of them hit";
            return free < 0 || free > 34 ? "she's free after " + free : null;
        }

        public static string Fire()
        {
            var w = World(120);
            var a = w.fighters[0];
            a.EnterState(FState.SPECIAL, "super2");
            Run(w, 60);
            int left = a.spiritLeft;
            if (left < 650) return "lit for " + left;
            Run(w, left + 5);
            if (a.spiritLeft != 0) return "it doesn't go out";
            // further, faster, and twice
            double Far(bool lit)
            {
                double far = 0;
                for (double gap = 18; gap < 34; gap += 0.5)
                {
                    var q = Doing("ftilt", gap);
                    if (lit) q.fighters[0].spiritLeft = 600;
                    Run(q, 40);
                    if (q.fighters[1].percent > 0) far = gap;
                }
                return far;
            }
            double cold = Far(false), hot = Far(true);
            if (hot < cold + 2) return $"her blade reaches {hot} lit, {cold} not";
            double Runs(bool lit)
            {
                var q = World(-120);
                q.fighters[0].x = q.fighters[0].prevX = -80;
                if (lit) q.fighters[0].spiritLeft = 600;
                Drive(q, 50, k => I(1));
                return q.fighters[0].x + 80;
            }
            double slow = Runs(false), fast = Runs(true);
            if (fast < slow * 1.1 || fast > slow * 1.2) return $"she runs {fast:0} lit, {slow:0} not";
            double Hit(string move, bool lit, out int echoes)
            {
                var q = Doing(move, 12);
                if (lit) q.fighters[0].spiritLeft = 600;
                int n = 0;
                Run(q, 60, () => { foreach (var e in q.events) if (e.type == "kurEcho") n++; });
                echoes = n;
                return q.fighters[1].percent;
            }
            double plain = Hit("ftilt", false, out int none), twice = Hit("ftilt", true, out int one);
            if (none != 0 || one != 1) return $"{none} second cuts without the fire, {one} with it";
            return Math.Abs(twice - plain * 1.25) > 0.3 ? $"a cut does {plain:0.0}, with the fire {twice:0.0}" : null;
        }

        public static string Moons()
        {
            foreach (var gap in new[] { 12.0, 50.0 })
            {
                var w = World(gap, supers: true);
                var a = w.fighters[0];
                a.EnterState(FState.SPECIAL, "breaker");
                bool caught = false;
                Run(w, 900, () => caught |= a.move == "breakerThrow");
                if (!caught) return $"the ultimate misses somebody {gap} away";
                if (w.fighters[1].percent < 25 && w.fighters[1].stocks == 3) return "it does " + w.fighters[1].percent;
                if (a.state == FState.THROW || a.state == FState.SPECIAL) return "she never comes out of it: " + a.state;
            }
            return null;
        }

        public static string Throws()
        {
            foreach (var (move, dir) in new[] { ("fthrow", 1), ("bthrow", -1), ("uthrow", 0), ("dthrow", 0) })
            {
                var w = World(9);
                var a = w.fighters[0];
                var b = w.fighters[1];
                double lx = move == "fthrow" ? 1 : move == "bthrow" ? -1 : 0, ly = move == "uthrow" ? 1 : move == "dthrow" ? -1 : 0;
                bool did = false;
                double at = 0;
                Drive(w, 140, k => I(k > 28 && k < 34 ? lx : 0, k > 28 && k < 34 ? ly : 0, k == 0 ? Btn.Grab : 0), () => { did |= a.move == move; if (did && b.percent > 0 && at == 0 && Hurt(b)) at = b.vx + b.kbx; });
                if (!did) return "no " + move;
                if (b.percent <= 0) return move + " does nothing";
                if (dir != 0 && Math.Sign(at) != dir) return $"{move} sends them {at:0.0}";
            }
            return null;
        }

        public static string CpusPlay()
        {
            var used = new HashSet<string>();
            int answers = 0, clones = 0, ghostHits = 0;
            foreach (var (foe, seed) in new[] { ("darwin", 3u), ("echo", 4u) })
            {
                var cfg = new WorldConfig { stageId = "circuit", seed = seed, stocks = 3, skipCountdown = true, surge = true, supers = true };
                cfg.players.Add(new PlayerConfig { charId = "kurenai" });
                cfg.players.Add(new PlayerConfig { charId = foe });
                var w = SimWorld.Create(cfg);
                var cpus = new[] { new CpuController(0, 9, 11), new CpuController(1, 9, 12) };
                var inp = new InputFrame[2];
                for (int t = 0; t < 5400 && w.phase == "playing"; t++)
                {
                    try { inp[0] = cpus[0].Think(w); inp[1] = cpus[1].Think(w); w.Step(inp); }
                    catch (Exception e) { return $"vs {foe}, frame {t}: {e.GetType().Name}: {e.Message}"; }
                    foreach (var f in w.fighters) if (double.IsNaN(f.x) || double.IsNaN(f.y)) return $"vs {foe}, frame {t}: {f.charId} left the numbers in {f.move}";
                    var m = w.fighters[0];
                    if (m.move != null) used.Add(m.move);
                    foreach (var e in w.events) { if (e.type == "kurFox") answers++; if (e.type == "kurClone") clones++; if (e.type == "hit" && e.attacker == 0 && e.projectile && !e.move.StartsWith("proj:")) ghostHits++; }
                }
                if (w.fighters[1].stats.damageTaken < 60) return $"a computer Kurenai hardly hurts {foe}: {w.fighters[1].stats.damageTaken:0}";
            }
            foreach (var id in new[] { "nspecial", "moonCut", "sspecial", "phantomCut", "uspecial", "dspecial" }) if (!used.Contains(id)) return "a computer Kurenai never uses " + id + ": " + string.Join(",", used);
            return ghostHits == 0 ? "a computer Kurenai's ghost never hits anybody" : null;
        }

        public static string CpuReturns()
        {
            foreach (int side in new[] { -1, 1 })
            {
                var w = World(0, stage: "circuit");
                var a = w.fighters[0];
                var (x1, x2, top) = w.SolidFloor();
                w.fighters[1].x = w.fighters[1].prevX = (x1 + x2) / 2;
                Lift(a, 0);
                a.x = a.prevX = side < 0 ? x1 - 26 : x2 + 26;
                a.y = a.prevY = top - 16;
                a.jumpsUsed = 9;
                var cpu = new CpuController(0, 9, 11);
                var inp = new InputFrame[2];
                bool flapped = false, back = false;
                for (int t = 0; t < 240 && !back; t++)
                {
                    inp[0] = cpu.Think(w);
                    w.Step(inp);
                    flapped |= a.move == "uspecial";
                    back = a.grounded || a.ledgeId >= 0;
                }
                if (!back || a.stocks < 3) return $"off side {side} she doesn't get back (at {a.x - (side < 0 ? x1 : x2):0}, {a.y - top:0}, up special {flapped})";
            }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("kurenai: every move on the list, and it lands", EveryMove);
            yield return ("kurenai: the charged sword and its crescents", Charge);
            yield return ("kurenai: her ghost", Ghost);
            yield return ("kurenai: she and her ghost change places", Trade);
            yield return ("kurenai: her dashes stop at the edge", Edge);
            yield return ("kurenai: down and attack is a parry", Parry);
            yield return ("kurenai: Phantom Step", PhantomStep);
            yield return ("kurenai: Fox's Patience", Fox);
            yield return ("kurenai: throws", Throws);
            yield return ("kurenai: Three Foxes", Foxes);
            yield return ("kurenai: Spirit Fire", Fire);
            yield return ("kurenai: Nine Crimson Moons", Moons);
            yield return ("kurenai: CPUs play her", CpusPlay);
            yield return ("kurenai: a CPU gets back to the stage with her", CpuReturns);
        }
    }
}
