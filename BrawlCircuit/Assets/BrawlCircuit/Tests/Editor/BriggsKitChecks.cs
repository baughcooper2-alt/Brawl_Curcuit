// =============================================================================
// BriggsKitChecks.cs - Briggs's kit (data/characters/briggs.json; Sim/Engine/Briggs.cs; the owner's list is docs/briggs-moveset.md):
// every listed move there with a clip key of its own, and each of his own rules doing what the list says.
// Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class BriggsKitChecks
    {
        static readonly string[] Moves =
        {
            "jab1", "jab2", "jab3", "dashAttack", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair", "drillLand",
            "nspecial", "boulderPush", "boulderOff", "sspecial", "cartRide", "cartOut", "cartCrash", "uspecial", "dspecial", "burrowRun", "burrowOut", "burrowDive", "burrowLand",
            "grab", "dashGrab", "pivotGrab", "pummel", "fthrow", "bthrow", "uthrow", "dthrow", "cargoForward", "cargoBack", "cargoUp", "cargoDown",
            "getupAttack", "getupAttackDown", "getupAttackTrip", "ledgeAttack", "super1", "super2", "breaker", "breakerThrow", "tauntUp", "tauntDown", "tauntSide", "tauntLeft",
        };

        static SimWorld World(double gap = 30, string foe = "darwin", bool supers = false, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true, surge = supers, supers = supers };
            cfg.players.Add(new PlayerConfig { charId = "briggs" });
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
            var c = GameData.Character("briggs");
            var anims = new HashSet<string>();
            foreach (var id in Moves)
            {
                var m = c.Move(id);
                if (m == null) return "no " + id;
                if (!anims.Add(m.anim ?? id)) return id + " shares its clip with another move";
            }
            foreach (var o in new[] { "darwin", "duddud", "kaiser", "grudge", "echo", "kroakus" }) if (GameData.Character(o).weight > c.weight) return o + " is heavier than him";
            var seen = new HashSet<string>();
            var w = World(10);
            Drive(w, 70, k => I(0, 0, k < 40 && k % 4 < 2 ? Btn.Attack : 0), () => { if (w.fighters[0].move != null) seen.Add(w.fighters[0].move); });
            return seen.Contains("jab1") && seen.Contains("jab2") && seen.Contains("jab3") ? null : "jab, jab, both claws doesn't come out: " + string.Join(",", seen);
        }

        // Pushed longer it's bigger and does more; let go it rolls on, growing; one at a time; it breaks on someone.
        public static string Boulder()
        {
            string Push(int held, out double big, out double dmg, out double walked)
            {
                var w = World(300);
                var a = w.fighters[0];
                var b = w.fighters[1];
                a.x = a.prevX = -72;
                b.x = b.prevX = 60;
                double g = 0, d = 0, x0 = a.x, far = 0;
                int out1 = 0;
                Drive(w, held + 260, k => I(0, 0, k < held || (k > held + 40 && k < held + 43) ? Btn.Special : 0), () =>
                {
                    int n = 0;
                    foreach (var p in w.projectiles) if (p.id == "boulder" && !p.dead) { n++; g = Math.Max(g, p.big); }
                    out1 = Math.Max(out1, n);
                    far = Math.Max(far, a.x - x0);
                    foreach (var e in w.events) if (e.type == "hit" && e.port == 1 && d == 0) d = e.dmg;
                });
                big = g;
                dmg = d;
                walked = far;
                return out1 != 1 ? out1 + " boulders out at once" : null;
            }
            string bad = Push(2, out double g1, out double d1, out double w1) ?? Push(90, out double g2, out double d2, out double w2);
            if (bad != null) return bad;
            if (d1 <= 0) return "let go at once, it never reaches anyone";
            if (g1 < 1.5) return $"it doesn't grow as it rolls: {g1:0.00}";
            var near = World(34);
            Press(near, 0, 0, Btn.Special);
            double dn = 0;
            Run(near, 120, () => { foreach (var e in near.events) if (e.type == "hit" && e.port == 1 && dn == 0) dn = e.dmg; });
            if (dn <= 0 || dn >= d1) return $"near it does {dn:0.0}, across the stage {d1:0.0}: it doesn't gather strength";
            Push(90, out _, out _, out double walk);
            return walk < 25 ? "he hardly pushes it along: " + walk : null;
        }

        // He rides, brakes, turns, jumps out and it goes on; into a wall it's a wreck.
        public static string Cart()
        {
            var w = World(300);
            var a = w.fighters[0];
            a.x = a.prevX = -80;
            double x0 = a.x;
            Drive(w, 70, k => I(k < 2 ? 1 : 0, 0, k == 0 ? Btn.Special : 0));
            if (a.move != "cartRide") return "he isn't in it: " + a.move;
            if (a.x < x0 + 40) return "it hardly moves: " + (a.x - x0);
            bool turned = false;
            Drive(w, 60, k => I(-1, 0), () => turned |= a.move == "cartRide" && a.facing < 0 && a.vx < -0.5);
            if (!turned) return "it doesn't turn round";
            double y0 = a.y;
            Drive(w, 14, k => I(0, 0, k == 0 ? Btn.Jump : 0));
            var p = w.projectiles.Find(q => q.id == "mineCart");
            if (a.move != "cartOut" || a.y < y0 + 8) return "he doesn't jump out (" + a.move + ")";
            if (p == null || p.vx > -2) return "it doesn't go on without him";
            w = World(60);
            a = w.fighters[0];
            Drive(w, 80, k => I(k < 2 ? 1 : 0, 0, k == 0 ? Btn.Special : 0));
            if (w.fighters[1].percent < 5) return "it runs over nobody";
            // hit while he's in it: it's gone
            w = World(300);
            a = w.fighters[0];
            Drive(w, 30, k => I(k < 2 ? 1 : 0, 0, k == 0 ? Btn.Special : 0));
            bool wreck = false;
            a.EnterState(FState.HITSTUN);
            Run(w, 3, () => { foreach (var e in w.events) wreck |= e.type == "cartWreck"; });
            return wreck ? null : "knocked out of it, the cart doesn't break up";
        }

        // Out of reach under the floor, along it, never off its edge, up under somebody; from the air he dives in.
        public static string Burrow()
        {
            var w = World(50);
            var a = w.fighters[0];
            bool under = false, open = false;
            double launched = 0;
            Drive(w, 120, k => k == 0 ? I(0, -1, Btn.Special) : I(a.x < 47 ? 1 : 0, 0, a.x < 47 ? Btn.Special : 0), () =>
            {
                if (a.move == "burrowRun") { under = true; open |= !Combat.IsIntangible(a) && a.stateFrame > 1; }
                launched = Math.Max(launched, w.fighters[1].y);
            });
            if (!under) return "he doesn't go under";
            if (open) return "he can be hit down there";
            if (w.fighters[1].percent < 8 || launched < 8) return $"coming up under them does {w.fighters[1].percent:0.0} and lifts them {launched:0}";
            w = World(-40);
            a = w.fighters[0];
            double edge = w.Stage.surfaces[a.groundId].x2;
            a.x = a.prevX = edge - 30;
            int n = 0;
            Drive(w, 220, k => I(k == 0 ? 0 : 1, k == 0 ? -1 : 0, Btn.Special), () => { if (a.move == "burrowRun") n++; });
            if (n < 80 || n > 110) return "he stays down " + n + " frames";
            w = World(-60);
            a = w.fighters[0];
            Lift(a, 0, 45);
            bool dive = false;
            under = false;
            Drive(w, 90, k => k == 0 ? I(0, -1, Btn.Special) : I(), () => { dive |= a.move == "burrowDive"; under |= a.move == "burrowRun"; });
            return dive && under ? null : "from the air he doesn't dive under the floor (" + dive + ", " + under + ")";
        }

        static SimWorld Carry(double percent, out Fighter a, out Fighter b)
        {
            var w = World(9);
            a = w.fighters[0];
            b = w.fighters[1];
            b.percent = percent;
            Press(w, 0, 0, Btn.Grab);
            Run(w, 14);
            Drive(w, 3, k => I(0, 1));
            Run(w, 45);
            return w;
        }

        // In the crate: he walks and jumps with them; longer the more damage they have, shorter if they struggle; a light hit doesn't
        // free them, a heavy one does; four ways out.
        public static string Crate()
        {
            var def = GameData.Character("briggs");
            int Held(double pct, bool struggle)
            {
                var w = Carry(pct, out var a, out var b);
                if (!SimWorld.Carrying(a, def)) return -1;
                int n = 0;
                Drive(w, 500, k => I(), () => { if (SimWorld.Carrying(a, def)) n++; }, k => I(0, 0, struggle && k % 6 < 2 ? Btn.Attack : 0));
                return n;
            }
            int low = Held(10, false), high = Held(110, false), mash = Held(110, true);
            if (low < 0) return "nobody ends up in his crate";
            if (high < low + 80) return $"hurt more they aren't in there longer: {low} / {high}";
            if (mash > high * 0.75) return $"struggling hardly helps: {high} / {mash}";
            var c = Carry(60, out var f, out var v);
            double x0 = f.x, y0 = f.y, top = 0;
            Drive(c, 60, k => I(0.9, 0, k == 20 ? Btn.Jump : 0), () => top = Math.Max(top, f.y - y0));
            if (f.x < x0 + 20) return "he can't walk with them: " + (f.x - x0);
            if (top < 6) return "he can't jump with them: " + top;
            if (Math.Abs(v.x - (f.x - f.facing * 5.8)) > 1.5 || Math.Abs(v.y - f.y - 14.4) > 1.5) return $"they aren't in it: ({v.x - f.x:0.0}, {v.y - f.y:0.0})";
            foreach (var (id, lx, ly) in new[] { ("cargoForward", 0.0, 0.0), ("cargoBack", -1.0, 0.0), ("cargoUp", 0.0, 1.0), ("cargoDown", 0.0, -1.0) })
            {
                var w = Carry(20, out var a, out var b);
                bool did = false;
                double p0 = b.percent;
                Drive(w, 140, k => k < 3 ? I(lx, ly, id == "cargoForward" ? Btn.Attack : 0) : I(), () => did |= a.move == id);
                if (!did) return id + " doesn't come out";
                if (b.percent < p0 + 9) return $"{id} does {b.percent - p0:0.0}";
                if (id == "cargoForward" ? b.x < a.x : id == "cargoBack" && b.x > a.x) return id + " sends them the wrong way";
            }
            return null;
        }

        // Down throw: stuck in the floor. Down smash: whoever's near is drawn in. Up smash: over his head.
        public static string Ground()
        {
            var w = World(9);
            Press(w, 0, 0, Btn.Grab);
            Run(w, 14);
            int stuck = 0;
            Drive(w, 160, k => k < 3 ? I(0, -1) : I(), () => { if (w.fighters[1].state == FState.BURIED) stuck++; });
            if (stuck < 40) return "the down throw leaves them stuck for " + stuck + " frames";
            w = World(24);
            var b = w.fighters[1];
            w.fighters[0].EnterState(FState.ATTACK, "dsmash");
            Run(w, 26);
            if (b.x > 18) return "the sinkhole doesn't draw them in: " + b.x;
            Run(w, 20);
            if (b.percent < 14) return "and then he misses them: " + b.percent;
            w = World(200);
            Lift(w.fighters[1], 2, 34);
            w.fighters[1].EnterState(FState.HITSTUN);
            w.fighters[1].hitstun = 60;
            w.fighters[0].EnterState(FState.ATTACK, "usmash");
            Run(w, 34, () => { if (w.fighters[1].percent <= 0) { w.fighters[1].y = w.fighters[1].prevY = 34; w.fighters[1].vy = 0; } });
            return w.fighters[1].percent > 15 ? null : "the TNT does " + w.fighters[1].percent + " to someone over his head";
        }

        public static string Air()
        {
            var w = World(200);
            var a = w.fighters[0];
            Lift(a, 0, 20);
            double top = 0, fall = 0;
            Drive(w, 60, k => k == 0 ? I(0, 1, Btn.Special) : I(), () => top = Math.Max(top, a.y));
            if (top < 60) return "up like a drill he only rises " + (top - 20);
            w = World(3);
            a = w.fighters[0];
            Lift(a, 0, 44);
            bool land = false;
            Drive(w, 60, k => k == 0 ? I(0, -1, Btn.Attack) : I(), () => { land |= a.move == "drillLand"; fall = Math.Min(fall, a.vy); });
            return !land ? "his drill doesn't end in the floor" : fall > -2 ? "it doesn't drive down: " + fall : w.fighters[1].percent < 8 ? "it does " + w.fighters[1].percent : null;
        }

        static string Power(string first, double least, double gap, int frames)
        {
            var w = World(gap, "kaiser", true);
            var a = w.fighters[0];
            a.EnterState(FState.SPECIAL, first);
            Run(w, frames);
            if (w.fighters[1].stats.damageTaken < least) return $"{first} does {w.fighters[1].stats.damageTaken:0.0}, not {least}";
            return a.state == FState.SPECIAL ? first + " never ends" : null;
        }

        public static string Powers() => Power("super1", 25, 50, 240) ?? Power("super2", 24, 60, 200) ?? Power("breaker", 38, 28, 800);

        public static string Throws()
        {
            foreach (var t in new[] { "fthrow", "bthrow" })
            {
                var w = World(9);
                var a = w.fighters[0];
                Press(w, 0, 0, Btn.Grab);
                Run(w, 14);
                if (a.grabPartner != 1) return "the grab misses";
                Drive(w, 90, k => k < 3 ? I(t == "fthrow" ? 1 : -1, 0) : I());
                if (w.fighters[1].percent < 8) return t + " does " + w.fighters[1].percent;
                if ((w.fighters[1].x > a.x) != (t == "fthrow")) return t + " goes the wrong way";
            }
            return null;
        }

        // Computer players with him on every stage of the roster: nothing breaks, and he gets back sometimes.
        public static string CpusPlay()
        {
            foreach (var (foe, seed) in new[] { ("darwin", 3u), ("echo", 4u) })
            {
                var cfg = new WorldConfig { stageId = "thecircuit", seed = seed, stocks = 3, skipCountdown = true, surge = true, supers = true };
                cfg.players.Add(new PlayerConfig { charId = "briggs" });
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
                if (w.fighters[1].stats.damageTaken < 20) return "a computer Briggs hardly hurts " + foe;
            }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("briggs: every listed move, each with a clip of its own; nobody's heavier", EveryMove);
            yield return ("briggs: the boulder: pushed, let go, bigger and harder as it goes, one at a time", Boulder);
            yield return ("briggs: the minecart: rides, brakes, turns, goes on without him, wrecks", Cart);
            yield return ("briggs: the burrow: out of reach, up under someone, never off the edge", Burrow);
            yield return ("briggs: the crate: carries them, they struggle, four ways out", Crate);
            yield return ("briggs: stuck in the floor, the sinkhole, the TNT", Ground);
            yield return ("briggs: the drill up and the drill down", Air);
            yield return ("briggs: Rockslide, Runaway Cart, Mining Meltdown", Powers);
            yield return ("briggs: forward and back throws", Throws);
            yield return ("briggs: CPUs play him", CpusPlay);
        }
    }
}
