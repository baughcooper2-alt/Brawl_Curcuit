// =============================================================================
// FinnKitChecks.cs - Finn's kit (data/characters/finn.json; Sim/Engine/Finn.cs; the owner's list is docs/finn-moveset.md): every listed
// move there with a clip key of its own, and each of his own rules doing what the list says.
// Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class FinnKitChecks
    {
        static readonly string[] Moves =
        {
            "jab1", "rapidJab", "dashAttack", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair",
            "grab", "dashGrab", "pivotGrab", "pummel", "fthrow", "bthrow", "uthrow", "dthrow", "getupAttack", "getupAttackDown", "getupAttackTrip", "ledgeAttack",
            "nspecial", "gulp", "squirt", "spit", "sspecial", "waveRide", "waveOut", "uspecial", "dspecial", "bellySlam",
            "super1", "super2", "breaker", "breakerThrow", "tauntUp", "tauntDown", "tauntSide", "tauntLeft",
        };

        static SimWorld World(double gap = 30, string foe = "darwin", bool supers = false, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true, surge = supers, supers = supers };
            cfg.players.Add(new PlayerConfig { charId = "finn" });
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

        static void Lift(Fighter f, double x, double y)
        {
            f.x = f.prevX = x; f.y = f.prevY = y; f.vx = f.vy = 0;
            f.grounded = false; f.groundId = -1; f.jumpsUsed = 1;
            f.EnterState(FState.AIR);
        }

        static List<Puddle> Pools(SimWorld w) => w.puddles.FindAll(p => p.kind == SimWorld.Pool && p.owner == 0);

        public static string EveryMove()
        {
            var c = GameData.Character("finn");
            var anims = new HashSet<string>();
            foreach (var id in Moves)
            {
                var m = c.Move(id);
                if (m == null) return "no " + id;
                if (!anims.Add(m.anim ?? id)) return id + " shares its clip with another move";
            }
            // tapped: a headbutt; held: headbutt after headbutt, then the bite
            var w = World(17);
            var seen = new HashSet<string>();
            int hits = 0;
            Drive(w, 100, k => I(0, 0, k < 50 ? Btn.Attack : 0), () =>
            {
                if (w.fighters[0].move != null) seen.Add(w.fighters[0].move);
                hits += w.events.Count(e => e.type == "hit" && e.port == 1);
            });
            if (!seen.Contains("rapidJab")) return "holding attack never gets to the quick headbutts: " + string.Join(",", seen);
            return hits < 5 ? "the quick headbutts land " + hits : null;
        }

        // Water moves leave puddles; in his own he's faster, in it nobody else is; never more than five; none hangs over an edge; they dry.
        public static string Puddles()
        {
            double Far(bool wet, int who)
            {
                var w = World(who == 0 ? 200 : 0);
                var f = w.fighters[who];
                w.fighters[1 - who].x = w.fighters[1 - who].prevX = -70;
                f.x = f.prevX = -40; f.facing = 1;
                if (wet) for (int i = 0; i < 5; i++) w.FinnPuddle(w.fighters[0], GameData.Character("finn"), (-36 + i * 36) - w.fighters[0].x, 18, 600);
                double x0 = f.x;
                Drive(w, 34, k => who == 0 ? I(1, 0) : I(), null, k => who == 1 ? I(1, 0) : I());
                return f.x - x0;
            }
            double dry = Far(false, 0), wetFar = Far(true, 0), foeDry = Far(false, 1), foeWet = Far(true, 1);
            if (wetFar < dry * 1.15) return $"through his own puddles he gets {wetFar:0.0}, dry {dry:0.0}";
            if (Math.Abs(foeDry - foeWet) > 0.01) return $"they change someone else's running: {foeDry:0.0}, {foeWet:0.0}";
            foreach (var (move, ground) in new[] { ("dashAttack", true), ("dtilt", true), ("fsmash", true), ("uspecial", true) })
            {
                var w = World(200);
                w.fighters[0].EnterState(ground && !move.EndsWith("special") ? FState.ATTACK : FState.SPECIAL, move);
                bool any = false;
                Run(w, 60, () => any |= Pools(w).Count > 0);
                if (!any) return move + " leaves no puddle";
            }
            var many = World(200);
            var c = GameData.Character("finn");
            for (int i = 0; i < 9; i++) many.FinnPuddle(many.fighters[0], c, -76 + i * 19, 5, 300);
            if (Pools(many).Count != 5) return Pools(many).Count + " puddles at once";
            var edge = World(200);
            var s = edge.Stage.surfaces[0];
            edge.FinnPuddle(edge.fighters[0], c, s.x2 - 1 - edge.fighters[0].x, 12, 60);
            if (Pools(edge).Count != 1 || Pools(edge)[0].x + Pools(edge)[0].w > s.x2 + 0.01) return "one hangs out over the edge";
            Run(edge, 70);
            return Pools(edge).Count == 0 ? null : "it never dries";
        }

        // A shot goes down, stays down for as long as he likes, and comes back harder; nothing swallowed: a weak squirt.
        public static string Inhale()
        {
            var w = World(60, "duddud");
            var a = w.fighters[0];
            var foe = GameData.Character("duddud");
            string id = foe.projectiles.Where(kv => kv.Value.Reflectable && (kv.Value.hitbox?.dmg ?? 0) > 2 && kv.Value.speed > 1).Select(kv => kv.Key).FirstOrDefault();
            if (id == null) return "Koko has nothing to swallow";
            double theirs = foe.projectiles[id].hitbox.dmg;
            Drive(w, 40, k => I(0, 0, Btn.Special), () => { if (a.stateFrame == 8 && a.move == "nspecial" && w.projectiles.Count == 0) Projectiles.Spawn(w, w.fighters[1], foe, id, 6, 8); });
            if (a.belly <= 0) return "a shot into his mouth isn't swallowed (" + id + ")";
            if (a.percent > 0) return "swallowing it hurts";
            Run(w, 200);
            if (a.belly <= 0) return "he doesn't keep it";
            double hit = 0;
            Drive(w, 90, k => I(0, 0, k < 3 ? Btn.Special : 0), () => { foreach (var e in w.events) if (e.type == "hit" && e.port == 1) hit = Math.Max(hit, e.dmg); });
            if (hit < theirs * 1.2) return $"theirs did {theirs:0.0}, spat back {hit:0.0}";
            if (a.belly != 0) return "it's still in there";
            var e2 = World(22);
            double weak = 0;
            Drive(e2, 80, k => I(0, 0, k < 3 ? Btn.Special : 0), () => { foreach (var e in e2.events) if (e.type == "hit" && e.port == 1) weak = Math.Max(weak, e.dmg); });
            return weak <= 0 || weak > 6 ? "the empty squirt does " + weak : null;
        }

        // It carries him; a jump and he's off it, and it goes on into them; the end of the ride puts him off too.
        public static string Wave()
        {
            var w = World(300);
            var a = w.fighters[0];
            var b = w.fighters[1];
            a.x = a.prevX = -80;
            b.x = b.prevX = 40;
            Drive(w, 44, k => I(k < 2 ? 1 : 0, 0, k == 0 ? Btn.Special : 0));
            if (a.move != "waveRide" || !a.surfing) return "he isn't on it: " + a.move;
            if (a.x < -45) return "it hardly carries him: " + (a.x + 80);
            double top = 0;
            bool alone = false, hit = false;
            Drive(w, 80, k => I(0, 0, k < 3 ? Btn.Jump : 0), () =>
            {
                top = Math.Max(top, a.y);
                alone |= w.projectiles.Any(p => p.id == "wave" && !p.dead);
                hit |= w.events.Any(e => e.type == "hit" && e.port == 1);
            });
            if (top < 14) return "off it he only hops " + top;
            if (!alone || !hit) return alone ? "it goes on without him and hits nobody" : "it doesn't go on without him";
            var end = World(300);
            a = end.fighters[0];
            a.x = a.prevX = -80;
            bool off = false;
            Drive(end, 130, k => I(k < 2 ? 1 : 0, 0, k == 0 ? Btn.Special : 0), () => off |= a.move == "waveOut");
            return off ? null : "the ride never ends";
        }

        // Up on his jet, higher than two jumps' worth of nothing; down like a stone: under him they're driven down, on the floor a big puddle.
        public static string UpAndDown()
        {
            var w = World(200);
            var a = w.fighters[0];
            Lift(a, 0, 10);
            double top = 0;
            Drive(w, 70, k => k == 0 ? I(0, 1, Btn.Special) : I(), () => top = Math.Max(top, a.y));
            if (top < 45) return "his jet only lifts him " + (top - 10);
            w = World(2);
            a = w.fighters[0];
            Lift(a, 0, 40);
            bool slam = false;
            Drive(w, 90, k => k == 0 ? I(0, -1, Btn.Special) : I(), () => slam |= a.move == "bellySlam");
            if (!slam) return "the flop never lands";
            if (w.fighters[1].percent < 10) return "it does " + w.fighters[1].percent;
            return Pools(w).Any(p => p.w >= 12) ? null : "it leaves no big puddle";
        }

        public static string Throws()
        {
            foreach (var (t, x, y) in new[] { ("fthrow", 1, 0), ("bthrow", -1, 0), ("uthrow", 0, 1), ("dthrow", 0, -1) })
            {
                var w = World(12);
                var a = w.fighters[0];
                var b = w.fighters[1];
                Drive(w, 15, k => I(0, 0, k == 0 ? Btn.Grab : 0));
                if (a.grabPartner != 1) return "his bite misses";
                double high = 0;
                bool did = false;
                Drive(w, 100, k => k < 3 ? I(x, y) : I(), () => { did |= a.move == t; high = Math.Max(high, b.y); });
                if (!did) return "no " + t;
                if (b.percent < 7) return t + " does " + b.percent;
                if (x != 0 && (b.x > a.x) != (x > 0)) return t + " goes the wrong way";
                if (x == 0 && high < 14) return t + " only gets them " + high + " up";
            }
            return null;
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

        // His ultimate's wave: over nobody it runs off the end, he stays on the stage and it is gone; and it takes everyone it meets.
        static string Tide()
        {
            var w = World(50, "kaiser", true);
            var a = w.fighters[0];
            a.EnterState(FState.SPECIAL, "breaker");
            int seen = 0;
            for (int i = 0; i < 260; i++)
            {
                var v = w.fighters[1];
                v.y = v.prevY = 95; v.vy = 0; v.grounded = false; // (well over it)
                Run(w, 1);
                if (a.tide > 0) seen++;
                if (w.breakerBy >= 0) return "the tide takes someone far above it";
                if (a.state == FState.KO || a.state == FState.RESPAWN) return "the tide takes him off the stage";
            }
            if (seen < 60) return "the tide runs only " + seen;
            if (a.tide > 0) return "the tide never goes";
            if (!a.grounded || a.state == FState.SPECIAL) return "he is not back on the stage after the tide: " + a.state;
            var cfg = new WorldConfig { stageId = "thecircuit", seed = 5, stocks = 3, skipCountdown = true, surge = true, supers = true };
            foreach (var id in new[] { "finn", "kaiser", "darwin" }) cfg.players.Add(new PlayerConfig { charId = id });
            w = SimWorld.Create(cfg);
            Run(w, 60);
            a = w.fighters[0];
            a.x = a.prevX = -30; a.facing = 1;
            for (int i = 1; i < 3; i++) { w.fighters[i].x = w.fighters[i].prevX = -12 + i * 3; w.fighters[i].y = w.fighters[i].prevY = a.y; }
            a.EnterState(FState.SPECIAL, "breaker");
            Run(w, 900);
            for (int i = 1; i < 3; i++) if (w.fighters[i].stats.damageTaken < 32) return $"the tide does {w.fighters[i].stats.damageTaken:0.0} to number {i}";
            return null;
        }

        public static string Powers()
        {
            string bad = Power("super1", 13, 40, 260) ?? Power("super2", 24, 40, 220) ?? Power("breaker", 32, 22, 900) ?? Power("breaker", 32, 60, 900) ?? Tide();
            if (bad != null) return bad;
            var w = World(50, "kaiser", true); // the whirlpool draws them in
            w.fighters[0].EnterState(FState.SPECIAL, "super2");
            Run(w, 90);
            return w.fighters[1].x > 25 ? "the whirlpool leaves them out at " + w.fighters[1].x : null;
        }

        // Computer players with him: nothing breaks, he hurts them, and he uses his own moves.
        public static string CpusPlay()
        {
            var used = new HashSet<string>();
            foreach (var (foe, seed) in new[] { ("darwin", 3u), ("echo", 4u) })
            {
                var cfg = new WorldConfig { stageId = "thecircuit", seed = seed, stocks = 3, skipCountdown = true, surge = true, supers = true };
                cfg.players.Add(new PlayerConfig { charId = "finn" });
                cfg.players.Add(new PlayerConfig { charId = foe });
                var w = SimWorld.Create(cfg);
                var cpus = new[] { new CpuController(0, 9, 11), new CpuController(1, 9, 12) };
                var inp = new InputFrame[2];
                for (int t = 0; t < 5400 && w.phase == "playing"; t++)
                {
                    try { inp[0] = cpus[0].Think(w); inp[1] = cpus[1].Think(w); w.Step(inp); }
                    catch (Exception e) { return $"vs {foe}, frame {t}: {e.GetType().Name}: {e.Message}"; }
                    foreach (var f in w.fighters) if (double.IsNaN(f.x) || double.IsNaN(f.y)) return $"vs {foe}, frame {t}: {f.charId} left the numbers in {f.move}";
                    if (w.fighters[0].move != null) used.Add(w.fighters[0].move);
                }
                if (w.fighters[1].stats.damageTaken < 20) return "a computer Finn hardly hurts " + foe;
            }
            foreach (var id in new[] { "waveRide", "uspecial", "fair" }) if (!used.Contains(id)) return "a computer Finn never uses " + id + ": " + string.Join(",", used);
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("finn: every listed move, each with a clip of its own; the headbutts", EveryMove);
            yield return ("finn: his puddles: faster in them, five at most, nobody else's business", Puddles);
            yield return ("finn: a shot swallowed, kept, and spat back harder", Inhale);
            yield return ("finn: the wave carries him, and goes on without him", Wave);
            yield return ("finn: up on his jet, down on his belly", UpAndDown);
            yield return ("finn: bitten, and thrown four ways", Throws);
            yield return ("finn: Bubble Blitz, Whirlpool, The Big Deep", Powers);
            yield return ("finn: CPUs play him", CpusPlay);
        }
    }
}
