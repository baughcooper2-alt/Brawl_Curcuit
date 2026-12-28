// =============================================================================
// CairnKitChecks.cs - Cairn's kit (data/characters/cairn.json; Sim/Engine/Cairn.cs; the owner's list is docs/cairn-moveset.md): every
// listed move there with a clip key of its own, and each of his own rules doing what the list says.
// Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class CairnKitChecks
    {
        static readonly string[] Moves =
        {
            "jab1", "jab2", "jab3", "jab4", "jab5", "dashAttack", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair", "dairLand",
            "grab", "dashGrab", "pivotGrab", "pummel", "fthrow", "bthrow", "uthrow", "dthrow", "getupAttack", "getupAttackDown", "getupAttackTrip", "ledgeAttack",
            "nspecial", "geode", "geodeOut", "sspecial", "uspecial", "dspecial", "dspecialAir", "dspecialLand",
            "super2", "breaker", "breakerAim", "breakerEnd", "tauntUp", "tauntDown", "tauntSide",
        };

        static SimWorld World(double gap = 30, double crystal = 100, string foe = "darwin", bool supers = false)
        {
            var cfg = new WorldConfig { stageId = "finalline", seed = 1, stocks = 3, skipCountdown = true, surge = supers, supers = supers };
            cfg.players.Add(new PlayerConfig { charId = "cairn" });
            cfg.players.Add(new PlayerConfig { charId = foe });
            var w = SimWorld.Create(cfg);
            Run(w, 90);
            var a = w.fighters[0];
            var b = w.fighters[1];
            a.x = a.prevX = 0; a.facing = 1;
            b.x = b.prevX = gap; b.facing = -1;
            a.invincible = b.invincible = 0;
            a.crystal = crystal;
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

        static void Lift(Fighter f, double y)
        {
            f.y = f.prevY = y; f.vx = f.vy = 0;
            f.grounded = false; f.groundId = -1; f.jumpsUsed = 1;
            f.EnterState(FState.AIR);
        }

        // A move of his on somebody `gap` away: what it did, and what it took off the bar.
        static (double dmg, double cost) Blow(string move, double gap, double crystal, int held = 0, double up = 0, int frames = 90)
        {
            var w = World(gap, crystal, "kaiser");
            var a = w.fighters[0];
            var b = w.fighters[1];
            a.crystalWait = 9999; // (no more of it grows meanwhile)
            if (up > 0) { Lift(a, up); Lift(b, up); }
            a.EnterState(GameData.Character("cairn").Move(move).kind == "air" ? FState.AIR_ATTACK : move.Contains("special") ? FState.SPECIAL : FState.ATTACK, move);
            double low = crystal;
            Drive(w, frames, k => I(0, 0, k < held + 20 && held > 0 ? Btn.Attack : 0), () => low = Math.Min(low, a.crystal));
            return (b.percent, crystal - low);
        }

        public static string EveryMove()
        {
            var c = GameData.Character("cairn");
            var anims = new HashSet<string>();
            foreach (var id in Moves)
            {
                var m = c.Move(id);
                if (m == null) return "no " + id;
                if (!anims.Add(m.anim ?? id)) return id + " shares its clip with another move";
            }
            if (c.moves.Count != Moves.Length) return "he has moves that aren't on the list";
            // hook, backhand, hook, backhand, and the head
            var w = World(13);
            var seen = new List<string>();
            var landed = new HashSet<string>();
            Drive(w, 170, k => I(0, 0, k % 6 == 0 ? Btn.Attack : 0), () =>
            {
                var f = w.fighters[0];
                if (f.move != null && f.state == FState.ATTACK && (seen.Count == 0 || seen[seen.Count - 1] != f.move)) seen.Add(f.move);
                foreach (var e in w.events) if (e.type == "hit" && e.port == 1) landed.Add(e.move);
            });
            string got = string.Join(",", seen.Take(5));
            if (got != "jab1,jab2,jab3,jab4,jab5") return "the jab goes " + got;
            return landed.Count(m => m.StartsWith("jab")) < 5 ? "only these of the jab land: " + string.Join(",", landed) : null;
        }

        // Nobody on the roster is slower, on the ground or in the air.
        public static string Slowest()
        {
            var c = GameData.Character("cairn");
            foreach (var id in GameData.CharacterOrder)
            {
                if (id == "cairn") continue;
                var o = GameData.Character(id);
                if (o.walkSpeed <= c.walkSpeed || o.initialDash <= c.initialDash || o.runSpeed <= c.runSpeed || o.airSpeed <= c.airSpeed) return id + " is as slow as he is";
            }
            return null;
        }

        public static string Bar()
        {
            var w = World(60, 20);
            var a = w.fighters[0];
            Run(w, 60);
            if (Math.Abs(a.crystal - 26) > 0.3) return "a second grows him " + (a.crystal - 20);
            Run(w, 60 * 14);
            if (a.crystal != 100) return "never full: " + a.crystal;
            foreach (var (move, gap) in new[] { ("jab1", 14.0), ("fsmash", 16.0) })
            {
                var t = World(gap, 60);
                var f = t.fighters[0];
                t.fighters[1].EnterState(FState.ATTACK, move);
                double least = 60;
                int since = -1;
                double grewAt = -1;
                Run(t, 260, () =>
                {
                    if (since < 0 && f.percent > 0) since = 0; else if (since >= 0) since++;
                    if (grewAt < 0 && since > 0 && f.crystal > least) grewAt = since;
                    least = Math.Min(least, f.crystal);
                });
                double want = Math.Max(4, Math.Min(20, f.percent)), lost = 60 - least;
                if (f.percent <= 0) return "Darwin's " + move + " misses";
                if (least >= 60 || lost > 20 || lost < 3) return $"a {f.percent:0.0}% {move} knocks off {lost:0.0}, about {want:0.0} wanted";
                if (grewAt < 170 || grewAt > 215) return "it grows again " + grewAt + " frames after a hit, not 180";
            }
            w = World(60, 90);
            w.fighters[0].pendingKO = true;
            double back = -1;
            Run(w, 260, () => { if (back < 0 && w.fighters[0].state == FState.RESPAWN) back = w.fighters[0].crystal; });
            return Math.Abs(back - 50) > 1 ? "a new stock comes with " + back : null;
        }

        // Crystal makes a blow hurt more and is only spent on one that lands; short of the price he gets that share of it.
        public static string Spending()
        {
            foreach (var (move, gap, up, cost, add) in new[] { ("jab5", 13.0, 0.0, 4.0, 3.0), ("fair", 13.0, 60.0, 6.0, 4.0), ("uair", 5.0, 60.0, 6.0, 4.0) })
            {
                var none = Blow(move, gap, 0, 0, up);
                var full = Blow(move, gap, 100, 0, up);
                var half = Blow(move, gap, cost / 2, 0, up);
                if (none.dmg <= 0) return move + " misses";
                if (Math.Abs(full.dmg - none.dmg - add * 1.2) > 0.6) return $"{move}: {none.dmg:0.0} bare, {full.dmg:0.0} with crystal";
                if (Math.Abs(full.cost - cost) > 0.3) return $"{move} costs {full.cost:0.0}";
                if (half.dmg <= none.dmg + 0.4 || half.dmg >= full.dmg - 0.4) return $"{move} half paid does {half.dmg:0.0} ({none.dmg:0.0} to {full.dmg:0.0})";
                if (Blow(move, 70, 100, 0, up).cost > 0) return move + " spends on a miss";
            }
            foreach (var move in new[] { "ftilt", "utilt", "dtilt", "bair", "nair", "usmash" }) if (Blow(move, 8, 100).cost > 0) return move + " spends crystal";
            // the forward smash: the longer it's held, the more goes into it
            var tap = Blow("fsmash", 16, 100);
            var held = Blow("fsmash", 16, 100, 62, 0, 160);
            var bare = Blow("fsmash", 16, 0, 62, 0, 160);
            if (tap.cost >= held.cost - 10 || held.cost < 24) return $"the forward smash costs {tap.cost:0.0} tapped, {held.cost:0.0} charged";
            if (held.dmg < bare.dmg + 9 || tap.dmg >= held.dmg - 8) return $"the forward smash: {tap.dmg:0.0} tapped, {held.dmg:0.0} charged, {bare.dmg:0.0} charged with nothing";
            // the down smash: the shards reach further than he does, and go whoever's there
            if (Blow("dsmash", 21, 100, 0, 0, 120).dmg <= 0) return "the down smash's shards don't reach";
            if (Blow("dsmash", 21, 0, 0, 0, 120).dmg > 0) return "the down smash reaches as far with no crystal";
            var miss = Blow("dsmash", 70, 100, 0, 0, 120);
            return Math.Abs(miss.cost - 15) > 0.3 ? "a down smash costs " + miss.cost : null;
        }

        public static string Geode()
        {
            var w = World(60, 10);
            var a = w.fighters[0];
            Drive(w, 14 + 120, k => I(0, 0, Btn.Special));
            if (a.move != "geode") return "holding it he's in " + a.move;
            if (a.crystal < 10 + 30 || a.crystal > 10 + 42) return "two seconds in there grow him " + (a.crystal - 10);
            Run(w, 30);
            if (a.state == FState.SPECIAL) return "he doesn't come out (" + a.move + ")";
            // small blows: nothing; a big one: out
            foreach (var (dmg, stays) in new[] { (4.0, true), (9.0, false) })
            {
                w = World(60, 50);
                a = w.fighters[0];
                Drive(w, 30, k => I(0, 0, Btn.Special));
                double before = a.crystal;
                Hit(w, dmg);
                bool shook = false;
                Drive(w, 20, k => I(0, 0, Btn.Special), () => shook |= a.state == FState.HITSTUN || a.state == FState.TUMBLE);
                if (a.percent <= 0) return "it doesn't hurt him in there";
                if (shook == stays) return $"a {dmg}% blow {(stays ? "knocks him out of it" : "doesn't move him")}";
                if (stays && a.crystal < before) return "it knocks crystal off";
            }
            // a grab gets him out
            w = World(16, 50);
            a = w.fighters[0];
            bool caught = false;
            Drive(w, 70, k => I(0, 0, Btn.Special), () => caught |= a.state == FState.GRABBED, k => I(0, 0, k == 30 ? Btn.Grab : 0));
            return caught ? null : "a grab doesn't drag him out";
        }

        // A blow of just this much on him, out of nowhere (his foe's projectile hitbox, made to measure).
        static void Hit(SimWorld w, double dmg)
        {
            var b = w.fighters[1];
            var m = GameData.Character(b).Move("jab1");
            var keep = m.hitboxes.Select(h => (h, h.dmg, h.r, h.x)).ToList();
            foreach (var h in m.hitboxes) { h.dmg = dmg / Mech.ONE_V_ONE_DAMAGE_MULT; h.r = 12; }
            b.x = b.prevX = w.fighters[0].x + 14;
            b.facing = -1;
            b.EnterState(FState.ATTACK, "jab1");
            int first = m.hitboxes.Min(h => h.start);
            var held = w.fighters[0].Held(Btn.Special);
            Drive(w, first + 2, k => I(0, 0, held ? Btn.Special : 0));
            foreach (var (h, d, r, x) in keep) { h.dmg = d; h.r = r; h.x = x; }
        }

        public static string Shard()
        {
            (double paid, double dmg, double far, bool bounced, double after) Throw(int held, double crystal, double gap)
            {
                var w = World(gap, crystal);
                var a = w.fighters[0];
                if (gap > 60) w.fighters[1].intangible = 9999;
                double low = crystal, far = 0, after = 0, whole = 0;
                bool bounced = false;
                Drive(w, 260, k => I(k == 0 ? 1 : 0, 0, k <= 13 + held ? Btn.Special : 0), () =>
                {
                    low = Math.Min(low, a.crystal);
                    foreach (var p in w.projectiles) if (p.id == "shard" && !p.dead) { far = p.x; if (p.bounced > 0) { bounced = true; after = p.power / whole; } else whole = p.power; }
                });
                return (crystal - low, w.fighters[1].percent, far, bounced, after);
            }
            var tap = Throw(0, 100, 90);
            var full = Throw(60, 100, 90);
            if (Math.Abs(tap.paid - 8) > 1 || Math.Abs(full.paid - 33) > 1) return $"tapped it costs {tap.paid:0.0}, held {full.paid:0.0}";
            if (tap.bounced) return "a small one bounces";
            if (!full.bounced || Math.Abs(full.after - 0.6) > 0.01) return $"a big one: bounced {full.bounced}, {full.after:0.00} of it left";
            if (full.far < tap.far + 15) return $"it gets {full.far:0} (small: {tap.far:0})";
            var small = Throw(0, 100, 32);
            var big = Throw(60, 100, 32);
            if (Math.Abs(small.dmg - 7.2) > 1 || Math.Abs(big.dmg - 26.4) > 1.5) return $"it does {small.dmg:0.0} small, {big.dmg:0.0} big";
            return Throw(60, 0, 32).dmg > 8 ? "with nothing in the bar it's as big" : null;
        }

        public static string Booster()
        {
            double Up(double crystal)
            {
                var w = World(70, crystal);
                var a = w.fighters[0];
                double top = 0;
                Drive(w, 150, k => I(0, k < 4 ? 1 : 0, k > 0 && k < 4 ? Btn.Special : 0), () => top = Math.Max(top, a.y));
                return top;
            }
            double none = Up(0), some = Up(15), full = Up(100);
            if (none < 6 || none > 25) return "with nothing he gets " + none + " up";
            if (some < none + 8 || full < some + 15 || full < 60) return $"{none:0}, {some:0}, {full:0} up";
            return null;
        }

        // Through a shield (a perfect one too), into the ground; the quake throws them up, twice as far off for his crystal.
        public static string Bedrock()
        {
            foreach (bool perfect in new[] { false, true })
            {
                var w = World(14);
                var a = w.fighters[0];
                var b = w.fighters[1];
                a.EnterState(FState.SPECIAL, "dspecial");
                bool buried = false;
                Drive(w, 60, k => I(), () => buried |= b.state == FState.BURIED, k => I(0, 0, k >= (perfect ? 25 : 5) && k < 27 + (perfect ? 0 : 20) ? Btn.Shield : 0));
                if (b.percent < 18) return $"a shield (perfect: {perfect}) leaves it doing {b.percent:0.0}";
                if (!buried) return $"the fists don't bury them (perfect shield: {perfect})";
            }
            double Reach(double crystal)
            {
                double best = 0;
                for (double gap = 18; gap < 60; gap += 2)
                {
                    var w = World(gap, crystal);
                    w.fighters[0].EnterState(FState.SPECIAL, "dspecial");
                    double top = 0;
                    Run(w, 80, () => top = Math.Max(top, w.fighters[1].y));
                    if (w.fighters[1].percent > 0 && top > 15) best = gap;
                }
                return best;
            }
            double bare = Reach(0), rich = Reach(100);
            if (rich < bare + 12) return $"the quake throws them up to {bare} away, {rich} with crystal";
            // in the air: fists first, down to the floor
            var air = World(6);
            Lift(air.fighters[0], 40);
            var seen = new HashSet<string>();
            Drive(air, 90, k => I(0, k < 4 ? -1 : 0, k > 0 && k < 4 ? Btn.Special : 0), () => { if (air.fighters[0].move != null) seen.Add(air.fighters[0].move); });
            return seen.Contains("dspecialAir") && seen.Contains("dspecialLand") ? null : "in the air it goes " + string.Join(",", seen);
        }

        public static string GroundAndGrabs()
        {
            var w = World(14);
            w.fighters[0].EnterState(FState.ATTACK, "dtilt");
            bool down = false;
            Run(w, 40, () => down |= w.fighters[1].state == FState.KNOCKDOWN);
            if (!down) return "the down tilt doesn't trip them";
            foreach (var (x, y, t, dmg) in new[] { (1.0, 0.0, "fthrow", 12.0), (-1.0, 0.0, "bthrow", 14.0), (0.0, 1.0, "uthrow", 10.0), (0.0, -1.0, "dthrow", 13.0) })
            {
                w = World(12);
                var a = w.fighters[0];
                var b = w.fighters[1];
                Drive(w, 18, k => I(0, 0, k == 0 ? Btn.Grab : 0));
                if (a.grabPartner != 1) return "his grab misses";
                Drive(w, 26, k => I(0, 0, k == 0 ? Btn.Attack : 0));
                if (b.percent <= 0) return "his pummel doesn't hurt";
                double before = b.percent, high = 0;
                bool did = false;
                Drive(w, 130, k => k < 3 ? I(x, y) : I(), () => { did |= a.move == t; high = Math.Max(high, b.y); });
                if (!did) return "no " + t;
                if (b.percent - before < dmg) return $"{t} does {b.percent - before:0.0}";
                if (t == "fthrow" && b.x < a.x + 10 || t == "bthrow" && b.x > a.x - 10) return t + " goes the wrong way";
                if (t == "uthrow" && (high < 35 || Math.Abs(b.x - a.x) > 20)) return $"uthrow: {high:0} up, {b.x - a.x:0} along";
            }
            return null;
        }

        // Two bars. Six seconds of small blows not moving him, and nothing coming off him.
        public static string Plating()
        {
            foreach (var (dmg, stays) in new[] { (13.0, true), (17.0, false) })
            {
                var w = World(60, 60, "darwin", true);
                var a = w.fighters[0];
                w.DevSetBars(a, 1);
                Drive(w, 4, k => I(0, 0, k == 1 ? Btn.Super : 0));
                if (a.state == FState.SPECIAL) return "one bar plays " + a.move;
                w.DevSetBars(a, 2);
                Run(w, 20);
                Drive(w, 60, k => I(0, 0, k == 1 ? Btn.Super : 0));
                if (a.plating <= 0) return "two bars don't plate him (" + a.state + " " + a.move + ")";
                if (w.SurgeBars(a) != 0) return "it leaves him " + w.SurgeBars(a) + " bars";
                Run(w, 30);
                double before = a.crystal;
                Hit(w, dmg);
                bool shook = false;
                Run(w, 12, () => shook |= a.state == FState.HITSTUN || a.state == FState.TUMBLE);
                if (a.percent <= 0) return "plated, it doesn't hurt him";
                if (shook == stays) return $"plated, a {dmg}% blow {(stays ? "moves him" : "doesn't move him")}";
                if (a.crystal < before) return "plated, it knocks crystal off";
                Run(w, 360);
                if (a.plating != 0) return "it never wears off";
            }
            return null;
        }

        // The full meter: down he goes; his back turns with the stick, slowly, half way round at most; crystals all the way; then nothing left.
        public static string Turret()
        {
            var w = World(60, 30, "darwin", true);
            var a = w.fighters[0];
            var b = w.fighters[1];
            w.DevSetBars(a, 3);
            Drive(w, 4, k => I(0, 0, k == 1 ? Btn.Super : 0));
            if (a.move != "breaker") return "the full meter plays " + a.move;
            for (int k = 0; k < 400 && a.move == "breaker"; k++) Run(w, 1); // (the call-out, then the roar)
            if (a.move != "breakerAim") return "after the roar he's in " + a.move;
            int hits = 0, volleys = 0;
            double most = 0, turned = 0, was = a.backAngle;
            Drive(w, 270, k => I(1, k > 120 ? -1 : 0), () =>
            {
                hits += w.events.Count(e => e.type == "hit" && e.port == 1);
                volleys += w.events.Count(e => e.type == "barrage");
                most = Math.Max(most, a.backAngle);
                turned = Math.Max(turned, Math.Abs(a.backAngle - was));
                was = a.backAngle;
            });
            if (turned > 0.95) return "his back turns " + turned + " degrees a frame";
            if (most < 89 || most > 90.01) return "it leans as far as " + most;
            if (volleys < 13) return "only " + volleys + " volleys";
            if (hits < 3 || b.stats.damageTaken < 25) return $"it lands {hits} times for {b.stats.damageTaken:0.0}";
            Run(w, 40);
            if (a.move != "breakerEnd" || a.crystal > 0.01) return $"at the end he's in {a.move} with {a.crystal:0} crystal";
            Run(w, 80);
            return a.state == FState.SPECIAL ? "it never ends" : null;
        }

        // Computer players with him: nothing breaks, he hurts them, and he uses his own moves.
        public static string CpusPlay()
        {
            var used = new HashSet<string>();
            foreach (var (foe, seed) in new[] { ("darwin", 3u), ("echo", 4u) })
            {
                var cfg = new WorldConfig { stageId = "thecircuit", seed = seed, stocks = 3, skipCountdown = true, surge = true, supers = true };
                cfg.players.Add(new PlayerConfig { charId = "cairn" });
                cfg.players.Add(new PlayerConfig { charId = foe });
                var w = SimWorld.Create(cfg);
                var cpus = new[] { new CpuController(0, 9, 11), new CpuController(1, 9, 12) };
                var inp = new InputFrame[2];
                for (int t = 0; t < 5400 && w.phase == "playing"; t++)
                {
                    try { inp[0] = cpus[0].Think(w); inp[1] = cpus[1].Think(w); w.Step(inp); }
                    catch (Exception e) { return $"vs {foe}, frame {t}: {e.GetType().Name}: {e.Message}"; }
                    foreach (var f in w.fighters) if (double.IsNaN(f.x) || double.IsNaN(f.y)) return $"vs {foe}, frame {t}: {f.charId} left the numbers in {f.move}";
                    var c = w.fighters[0];
                    if (c.crystal < 0 || c.crystal > 100) return $"vs {foe}, frame {t}: the bar's at {c.crystal}";
                    if (c.move != null) used.Add(c.move);
                }
                if (w.fighters[1].stats.damageTaken < 20) return "a computer Cairn hardly hurts " + foe;
            }
            foreach (var id in new[] { "sspecial", "uspecial", "dspecial" }) if (!used.Contains(id)) return "a computer Cairn never uses " + id + ": " + string.Join(",", used);
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("cairn: every listed move, each with a clip of its own; the five-hit jab", EveryMove);
            yield return ("cairn: the slowest on the roster", Slowest);
            yield return ("cairn: the bar grows, is knocked down, and waits", Bar);
            yield return ("cairn: what each blow spends, and gets for it", Spending);
            yield return ("cairn: Geode: grows faster, shrugs off small blows, a grab gets him out", Geode);
            yield return ("cairn: Shard Shot: as big as he pays for, one bounce", Shard);
            yield return ("cairn: Booster: as high as he pays for", Booster);
            yield return ("cairn: Bedrock Slam: through shields, into the ground, and the quake", Bedrock);
            yield return ("cairn: trips them, grabs, pummels and throws four ways", GroundAndGrabs);
            yield return ("cairn: Full Plating for two bars", Plating);
            yield return ("cairn: his Circuit Breaker turns with the stick and empties him", Turret);
            yield return ("cairn: CPUs play him", CpusPlay);
        }
    }
}
