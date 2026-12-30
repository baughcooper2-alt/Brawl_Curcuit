// =============================================================================
// KroakusKitChecks.cs - Master Kroakus's kit (data/characters/kroakus.json; Sim/Engine/Kroakus.cs; the owner's list is
// docs/kroakus-moveset.md): every listed move there with a clip key of its own, and each of his own rules doing what the list says.
// Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class KroakusKitChecks
    {
        static readonly string[] Moves =
        {
            "jab1", "jab2", "jab3", "dashAttack", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair", "dairFloat", "dairSlam", "dairCrash",
            "nspecial", "bladeDash", "bladeFlurry", "bladeEnd", "sspecial", "recall", "uspecial", "chainThrow", "chainKick", "chainZip", "chainReel", "dspecial", "smokeCounter", "wallCling",
            "grab", "dashGrab", "pivotGrab", "pummel", "fthrow", "bthrow", "uthrow", "dthrow", "getupAttack", "getupAttackDown", "getupAttackTrip", "ledgeAttack",
            "super1", "serpentCombo", "super2", "breaker", "thousandCuts", "tauntUp", "tauntDown", "tauntSide", "tauntLeft",
        };

        static SimWorld World(double gap = 30, string foe = "darwin", bool supers = false, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true, surge = supers, supers = supers };
            cfg.players.Add(new PlayerConfig { charId = "kroakus" });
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
        static void Press(SimWorld w, double lx, double ly, int b) => Drive(w, 1, k => I(lx, ly, b));

        // Up in the air at a height, standing still there.
        static void Lift(Fighter f, double x, double y)
        {
            f.x = f.prevX = x; f.y = f.prevY = y; f.vx = f.vy = 0;
            f.grounded = false; f.groundId = -1; f.jumpsUsed = 1;
            f.EnterState(FState.AIR);
        }

        public static string EveryMove()
        {
            var c = GameData.Character("kroakus");
            var anims = new HashSet<string>();
            foreach (var id in Moves)
            {
                var m = c.Move(id);
                if (m == null) return "no " + id;
                if (!anims.Add(m.anim ?? id)) return id + " shares its clip with another move";
            }
            var seen = new HashSet<string>();
            var w = World(9);
            bool back = false;
            Drive(w, 90, k => I(0, 0, k < 50 && k % 4 < 2 ? Btn.Attack : 0), () => { if (w.fighters[0].move != null) seen.Add(w.fighters[0].move); back |= w.fighters[0].x < -8; });
            if (!seen.Contains("jab1") || !seen.Contains("jab2") || !seen.Contains("jab3")) return "jab, jab, bomb doesn't come out: " + string.Join(",", seen);
            return !back ? "he doesn't hop back out of the smoke" : w.fighters[1].x < 20 ? "the bomb doesn't blow them back" : null;
        }

        // A tap: straight ahead; held: farther, the way the stick points, without moving meanwhile; six cuts into someone.
        static double Launch(int held, double lx, double ly, out double up)
        {
            var w = World(300);
            var a = w.fighters[0];
            a.x = a.prevX = -60;
            double x0 = a.x, stood = 0, y0 = a.y, far = 0;
            up = 0;
            double top = 0;
            Drive(w, held + 60, k => I(k > 4 ? lx : 0, k > 4 ? ly : 0, k < held ? Btn.Special : 0), () =>
            {
                if (a.move == "nspecial") stood = Math.Max(stood, SimMath.Hypot(a.x - x0, a.y - y0));
                far = Math.Max(far, Math.Abs(a.x - x0));
                top = Math.Max(top, a.y - y0);
            });
            up = top;
            return stood > 0.5 ? -1 : far;
        }

        public static string AimedLaunch()
        {
            double tap = Launch(3, 0, 0, out _), some = Launch(90, 0, 0, out _), full = Launch(280, 0, 0, out _), high = Launch(60, 0, 1, out double up);
            if (tap < 0 || some < 0 || full < 0 || high < 0) return "he moves in the stance";
            if (tap < 25 || some < tap + 10 || full < some + 25) return $"held longer isn't farther: {tap:0} / {some:0} / {full:0}";
            if (up < 30 || high > 15) return $"aimed up he went {high:0} across and {up:0} up";
            var w = World(300);
            int left = 0;
            Drive(w, 420, k => I(0, 0, Btn.Special), () => { if (w.fighters[0].move == "nspecial") left++; });
            if (left < 280 || left > 330) return $"he can hold it {left} frames, not 5 seconds";
            w = World(24);
            int hits = 0;
            Press(w, 0, 0, Btn.Special);
            Run(w, 90, () => { foreach (var e in w.events) if (e.type == "hit" && e.port == 1 && e.move == "bladeFlurry") hits++; });
            return hits == 6 ? null : $"{hits} cuts landed, not 6";
        }

        // Half a stage out and back, hitting on both ways; the special again brings it home early; a move that needs it has it.
        public static string Crescent()
        {
            int Trip(bool recall, out double far, out int hits)
            {
                var w = World(40);
                var a = w.fighters[0];
                a.x = a.prevX = -30;
                w.fighters[1].x = w.fighters[1].prevX = 10;
                double f = 0;
                int n = 0, h = 0;
                Drive(w, 160, k => I(k < 2 || (recall && k >= 45 && k < 47) ? 1 : 0, 0, k == 0 || (recall && k == 45) ? Btn.Special : 0), () =>
                {
                    if (a.hatOut) n++;
                    foreach (var p in w.projectiles) if (p.id == "crescent") f = Math.Max(f, p.x - a.x);
                    foreach (var e in w.events) if (e.type == "hit" && e.port == 1) h++;
                });
                far = f;
                hits = h;
                return a.hatOut ? 9999 : n;
            }
            int whole = Trip(false, out double far, out int hits);
            if (whole > 150 || whole < 30) return "it never comes home: " + whole;
            if (far < 60 || far > 115) return $"it goes {far:0} out, not about half a stage";
            if (hits < 2) return "it hits " + hits + " time(s), not out and back";
            var w2 = World(200);
            Press(w2, 1, 0, Btn.Special);
            Run(w2, 34);
            var k2 = w2.fighters[0];
            if (!k2.hatOut) return "it isn't out";
            if (w2.BladeState(k2, GameData.Character("kroakus")) != 1) return "the HUD doesn't say it's out";
            k2.EnterState(FState.IDLE);
            Press(w2, 1, 0, Btn.Special);
            if (k2.move != "recall" || w2.BladeState(k2, GameData.Character("kroakus")) != 2) return "the special again doesn't call it home (" + k2.move + ")";
            var w3 = World(200);
            Press(w3, 1, 0, Btn.Special);
            Run(w3, 34);
            w3.fighters[0].EnterState(FState.IDLE);
            Press(w3, 0.6, 0, Btn.Attack);
            Run(w3, 2);
            return w3.fighters[0].move != "ftilt" ? "no forward tilt" : w3.fighters[0].hatOut ? "he swings a crescent that isn't there" : null;
        }

        // His size or bigger: to them and kicks; smaller: they come to him and go straight down; near a ledge: onto it.
        public static string Chain()
        {
            string Catch(string foe, string want)
            {
                var w = World(38, foe);
                var a = w.fighters[0];
                bool came = false, spiked = false;
                Lift(a, 0, 20);
                Lift(w.fighters[1], 38, want == "chainReel" ? 30 : 20);
                double hit = 0, ang = 0;
                Drive(w, 110, k => k == 0 ? I(0, 1, Btn.Special) : I(k < 14 ? 1 : 0, 0, k < 12 ? Btn.Special : 0), () =>
                {
                    came |= a.move == want;
                    foreach (var e in w.events) if (e.type == "hit" && e.port == 1 && e.move == want) { hit = e.dmg; spiked = w.fighters[1].y < a.y; }
                }, null);
                return !came ? $"on {foe} he never got to {want}" : hit < 6 ? $"{want} never lands on {foe}" : want == "chainReel" && !spiked ? foe + " isn't under him for the spike" : null;
            }
            string bad = Catch("darwin", "chainKick") ?? Catch("kaiser", "chainKick") ?? Catch("duddud", "chainReel") ?? Catch("echo", "chainReel");
            if (bad != null) return bad;
            var v = World(-60);
            var f = v.fighters[0];
            var L = v.Stage.ledges.First(l => l.side > 0);
            Lift(f, L.x + 34, L.y - 26);
            f.facing = -1;
            bool hung = false;
            Drive(v, 60, k => k == 0 ? I(0, 1, Btn.Special) : I(-0.85, 0.52, 0), () => hung |= f.ledgeId >= 0);
            return hung ? null : "the chain doesn't take him to the ledge";
        }

        public static string DownAir()
        {
            var w = World(16);
            var a = w.fighters[0];
            Lift(a, 0, 40);
            bool slam = false, crash = false;
            Drive(w, 70, k => k == 0 ? I(0, -1, Btn.Attack) : I(), () => { slam |= a.move == "dairSlam"; crash |= a.move == "dairCrash"; });
            if (!slam || !crash) return "over the floor he doesn't slam down (" + slam + ", " + crash + ")";
            if (w.fighters[1].percent <= 0) return "the shockwave misses someone beside him";
            w = World(-40);
            a = w.fighters[0];
            Lift(a, 170, 60);
            bool floats = false, acted = false;
            double fall = 0;
            Drive(w, 60, k => k == 0 ? I(0, -1, Btn.Attack) : I(0, 0, k > 30 && k % 6 == 0 ? Btn.Jump | Btn.Attack : 0), () =>
            {
                if (a.move == "dairFloat") { floats = true; fall = Math.Min(fall, a.vy); }
                else if (floats) acted = true;
            });
            return !floats ? "over nothing he doesn't float" : acted ? "he can act out of the float" : fall < -1.0 ? "he falls fast instead of floating: " + fall : null;
        }

        public static string Smoke()
        {
            var w = World(60);
            var a = w.fighters[0];
            Lift(a, 0, 40);
            int gone = 0;
            double y0 = a.y;
            Drive(w, 75, k => k == 0 ? I(0, 0, Btn.Shield) : I(1, 0.4), () => { if (SimWorld.Vanished(a)) gone++; });
            if (gone < 48 || gone > 62) return $"he's gone {gone} frames, not about a second";
            if (a.x < 40 || a.y < y0) return $"he didn't come out where the stick took it: ({a.x:0}, {a.y:0})";
            // the counter: hit in the smoke, he's behind them
            w = World(10);
            a = w.fighters[0];
            bool struck = false;
            Drive(w, 60, k => k == 0 ? I(0, -1, Btn.Special) : I(), () => { foreach (var e in w.events) struck |= e.type == "hit" && e.port == 1 && e.move == "smokeCounter"; }, k => I(0, 0, k == 0 ? Btn.Attack : 0));
            if (!struck) return "hit in the smoke, he doesn't strike back";
            if (a.percent > 0) return "the counter let the hit through";
            w = World(120);
            a = w.fighters[0];
            Press(w, 0, -1, Btn.Special);
            Run(w, 40);
            return a.x < -15 ? null : "the backflip doesn't go back: " + a.x;
        }

        public static string Walls()
        {
            var w = World(-40);
            var a = w.fighters[0];
            var L = w.Stage.ledges.First(l => l.side > 0);
            Lift(a, L.x + 4, L.y - 24);
            a.ledgeRegrabLock = 200;
            bool held = false;
            double low = a.y;
            Drive(w, 40, k => I(-1, 0), () => { if (a.move == "wallCling") { if (!held) low = a.y; held = true; } });
            if (!held) return "he doesn't take hold of the wall";
            if (a.y < low - 8) return "he slides down it: " + (low - a.y);
            Drive(w, 14, k => I(0, 0, k == 0 ? Btn.Jump : 0));
            if (a.x < L.x + 12 || a.vy <= 0) return "he doesn't leap off it";
            Lift(a, L.x + 4, L.y - 24);
            int n = 0;
            Drive(w, 200, k => I(-1, 0), () => { if (a.move == "wallCling") n++; });
            return n > 90 ? "he can hang there for good: " + n : null;
        }

        static string Power(string first, string then, double least, double gap, int frames)
        {
            var w = World(gap, "kaiser", true);
            var a = w.fighters[0];
            a.EnterState(FState.SPECIAL, first);
            bool on = then == null;
            Run(w, frames, () => on |= a.move == then);
            if (!on) return first + " never catches them";
            if (w.fighters[1].stats.damageTaken < least) return $"{first} does {w.fighters[1].stats.damageTaken:0.0}, not {least}";
            return a.state == FState.SPECIAL ? first + " never ends" : null;
        }

        public static string Powers() => Power("super1", "serpentCombo", 25, 70, 200) ?? Power("super2", null, 24, 14, 200) ?? Power("breaker", "thousandCuts", 38, 80, 480);

        // Thousand Cuts' end: over their head for the signs, the kunai takes them down to the floor (or, over nothing, down through the air),
        // bursts, and sends them flying; nobody is left hanging, and he is let go of too.
        public static string JadeFall()
        {
            foreach (var (x, y) in new[] { (0.0, 0.0), (0.0, 70.0), (4000.0, 40.0) })
            {
                var w = World(14, "kaiser", true);
                Fighter a = w.fighters[0], v = w.fighters[1];
                var k = GameData.Character(a).kroakus;
                bool off = x > 1000;
                if (off) { double right = 0; foreach (var s in w.Stage.surfaces) if (s.x2 < w.Stage.blast.right) right = System.Math.Max(right, s.x2); v.x = v.prevX = right + 30; Lift(a, right + 14, y); Lift(v, v.x, y); }
                if (y > 0) { v.y = v.prevY = y; v.grounded = false; }
                v.EnterState(FState.HITSTUN); v.hitstun = 20;
                a.EnterState(FState.SPECIAL, k.cutsMove); a.pullTarget = 1;
                double floor = double.NaN, struck = double.NaN; bool over = false, burst = false, flew = false; int signs = 0;
                for (int i = 0; i < 460; i++)
                {
                    Run(w, 1);
                    if (a.state == FState.SPECIAL && a.stateFrame == k.fallSummon) { over = a.y > v.y + 8; floor = a.aimY; }
                    foreach (var e in w.events)
                    {
                        if (e.type == "kroSign") signs++;
                        if (e.type == "kroStrike") struck = v.y;
                        if (e.type == "kroBurst") burst = true;
                    }
                    if (burst && System.Math.Abs(v.kbx) + System.Math.Abs(v.kby) > 1.5) flew = true;
                }
                string at = off ? "over nothing: " : $"from {y}: ";
                if (!over) return at + $"he is not over them ({a.state} {a.move} {a.stateFrame}, {a.x:0}, {a.y:0}; they are {v.state}, {v.x:0}, {v.y:0})";
                if (signs != k.fallSigns.Length) return at + $"{signs} hand signs";
                if (double.IsNaN(struck) || System.Math.Abs(struck - floor) > 2) return at + $"struck at {struck:0.0}, the floor is {floor:0.0}";
                if (!burst || !flew) return at + (burst ? "the burst sends them nowhere" : "no burst");
                if (v.IsActive && v.gravityMult == 0) return at + "they are left hanging";
                if (a.IsActive && (a.state == FState.SPECIAL || a.gravityMult == 0)) return at + "he is left hanging";
            }
            return null;
        }

        public static string Throws()
        {
            foreach (var t in new[] { "fthrow", "bthrow", "uthrow", "dthrow" })
            {
                var w = World(9);
                var a = w.fighters[0];
                Press(w, 0, 0, Btn.Grab);
                Run(w, 14);
                if (a.grabPartner != 1) return "the grab misses";
                double lx = t == "fthrow" ? 1 : t == "bthrow" ? -1 : 0, ly = t == "uthrow" ? 1 : t == "dthrow" ? -1 : 0;
                Drive(w, 90, k => k < 3 ? I(lx, ly) : I());
                if (w.fighters[1].percent < 5) return t + " does " + w.fighters[1].percent;
            }
            var d = World(17);
            d.fighters[0].EnterState(FState.GRAB, "dashGrab");
            Run(d, 16);
            return d.fighters[0].grabPartner == 1 ? null : "the tongue misses someone in reach";
        }

        // Computer players with him on every stage of the roster: nothing breaks, and he gets back sometimes.
        public static string CpusPlay()
        {
            foreach (var (foe, seed) in new[] { ("darwin", 3u), ("echo", 4u) })
            {
                var cfg = new WorldConfig { stageId = "thecircuit", seed = seed, stocks = 3, skipCountdown = true, surge = true, supers = true };
                cfg.players.Add(new PlayerConfig { charId = "kroakus" });
                cfg.players.Add(new PlayerConfig { charId = foe });
                var w = SimWorld.Create(cfg);
                var cpus = new[] { new CpuController(0, 9, 11), new CpuController(1, 9, 12) };
                var inp = new InputFrame[2];
                for (int t = 0; t < 5400 && w.phase == "playing"; t++)
                {
                    try { inp[0] = cpus[0].Think(w); inp[1] = cpus[1].Think(w); w.Step(inp); }
                    catch (Exception e) { return $"vs {foe}, frame {t}: {e.GetType().Name}: {e.Message}"; }
                    foreach (var f in w.fighters) if (double.IsNaN(f.x) || double.IsNaN(f.y)) return $"vs {foe}, frame {t}: {f.charId} left the numbers in {f.move}";
                }
                if (w.fighters[1].stats.damageTaken < 20) return "a computer Kroakus hardly hurts " + foe;
            }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("kroakus: every listed move, each with a clip of its own; slash, slash, bomb and away", EveryMove);
            yield return ("kroakus: the aimed launch: a tap ahead, held farther, 5 s at most, six cuts", AimedLaunch);
            yield return ("kroakus: the crescent goes half a stage and home, and comes when called", Crescent);
            yield return ("kroakus: the chain: to the big ones, the small ones to him, and to ledges", Chain);
            yield return ("kroakus: down air slams with a shockwave, or floats helpless", DownAir);
            yield return ("kroakus: the smoke dodge comes out where it's steered; the counter strikes back", Smoke);
            yield return ("kroakus: clings to walls for a while and leaps off", Walls);
            yield return ("kroakus: Serpent Chain, Jade Execution, Thousand Cuts", Powers);
            yield return ("kroakus: the Jade Fall that ends Thousand Cuts, on the floor, in the air and over nothing", JadeFall);
            yield return ("kroakus: the four throws and the tongue", Throws);
            yield return ("kroakus: CPUs play him", CpusPlay);
        }
    }
}
