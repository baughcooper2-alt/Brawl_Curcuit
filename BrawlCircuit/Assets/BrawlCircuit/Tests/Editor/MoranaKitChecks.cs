// =============================================================================
// MoranaKitChecks.cs - Morana's kit (data/characters/morana.json; Sim/Engine/Morana.cs; the owner's list is docs/morana-moveset.md):
// every listed move there and reaching what it should, and each of her own rules doing what the list says.
// Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class MoranaKitChecks
    {
        static SimWorld World(double gap = 30, string foe = "darwin", bool supers = false, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true, surge = supers, supers = supers };
            cfg.players.Add(new PlayerConfig { charId = "morana" });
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

        static void Lift(Fighter f, double y)
        {
            f.y = f.prevY = y; f.vx = f.vy = 0;
            f.grounded = false; f.groundId = -1; f.jumpsUsed = 1;
            f.EnterState(FState.AIR);
        }

        static CharacterDef C => GameData.Character("morana");

        // A move of hers on somebody `gap` away (up: both that high, foeUp: them that much higher): the hits it lands.
        static List<double> Blow(string move, double gap, double up = 0, double foeUp = 0)
        {
            var w = World(gap);
            var a = w.fighters[0];
            var b = w.fighters[1];
            if (up > 0) Lift(a, up);
            if (up + foeUp > 0) Lift(b, up + foeUp);
            string kind = C.Move(move).kind;
            a.EnterState(kind == "air" ? FState.AIR_ATTACK : kind == "special" ? FState.SPECIAL : FState.ATTACK, move);
            var hits = new List<double>();
            Run(w, 90, () => { foreach (var e in w.events) if (e.type == "hit" && e.port == 1) hits.Add(e.dmg); });
            return hits;
        }

        public static string EveryMove()
        {
            foreach (var (move, gap, up, off, n) in new[]
            {
                ("jab1", 12.0, 0.0, 0.0, 1), ("jab2", 12.0, 0, 0, 1), ("jab3", 12.0, 0, 0, 1), ("dashAttack", 24.0, 0, 0, 1), ("ftilt", 20.0, 0, 0, 1), ("utilt", 2.0, 0, 0, 1), ("dtilt", 15.0, 0, 0, 1),
                ("fsmash", 26.0, 0, 0, 1), ("usmash", 4.0, 0, 0, 1), ("dsmash", 15.0, 0, 0, 1), ("dsmash", -15.0, 0, 0, 1), ("nair", 9.0, 60, 0, 1), ("fair", 13.0, 60, 0, 1), ("bair", -13.0, 60, 0, 1),
                ("uair", 1.0, 60, 18, 6), ("dair", 0.0, 60, -20, 1), ("getupAttack", 11.0, 0, 0, 1), ("getupAttack", -11.0, 0, 0, 1), ("getupAttackDown", 12.0, 0, 0, 1), ("getupAttackTrip", 18.0, 0, 0, 1), ("ledgeAttack", 13.0, 0, 0, 1),
            })
            {
                var hits = Blow(move, gap, up, off);
                if (hits.Count != n) return $"{move} on somebody {gap} away lands {hits.Count} times";
            }
            // the jab string, then a grab with a different arm for every pummel
            var w = World(11);
            var seen = new List<string>();
            Drive(w, 70, k => I(0, 0, k % 8 < 2 ? Btn.Attack : 0), () => { var m = w.fighters[0].move; if (m != null && !seen.Contains(m)) seen.Add(m); });
            if (string.Join(",", seen.Take(3)) != "jab1,jab2,jab3") return "the jab goes " + string.Join(",", seen);
            w = World(12);
            w.fighters[1].percent = 100;
            seen.Clear();
            w.fighters[0].EnterState(FState.GRAB, "grab");
            Drive(w, 90, k => I(0, 0, k > 20 && k % 6 < 2 ? Btn.Attack : 0), () => { var f = w.fighters[0]; if (f.state == FState.PUMMEL && !seen.Contains(f.move)) seen.Add(f.move); });
            if (seen.Count != 3) return "pummels: " + string.Join(",", seen);
            foreach (var t in new[] { "fthrow", "bthrow", "uthrow", "dthrow" })
            {
                w = World(12);
                w.fighters[0].EnterState(FState.GRAB, "grab");
                bool thrown = false;
                double fast = 0;
                Drive(w, 110, k => k < 24 ? I() : I(t == "fthrow" ? 1 : t == "bthrow" ? -1 : 0, t == "uthrow" ? 1 : t == "dthrow" ? -1 : 0), () =>
                {
                    thrown |= w.fighters[0].move == t;
                    if (w.fighters[1].state == FState.HITSTUN) fast = Math.Max(fast, SimMath.Hypot(w.fighters[1].kbx, w.fighters[1].kby));
                });
                if (!thrown || fast < 1) return $"{t}: {(thrown ? "sends them at " + fast.ToString("0.0") : "never comes out")}";
            }
            return null;
        }

        // The owner: a set amount for each life, nothing refills it; it hangs for 6 seconds and hurts a little; she walks and hops with it.
        public static string Tank()
        {
            var w = World(80);
            var a = w.fighters[0];
            int full = a.gas;
            if (full != C.morana.tank || full < 420) return "she starts with " + full;
            double x0 = a.x, high = 0;
            Drive(w, 200, k => I(k > 40 ? -0.8 : 0, 0, Btn.Special | (k == 120 ? Btn.Jump : 0)), () => high = Math.Max(high, a.y));
            if (a.facing != 1 || x0 - a.x < 15) return $"she walks back {x0 - a.x:0.0} facing {a.facing}";
            if (high < 6) return "she hops " + high;
            Run(w, 30);
            if (a.state != FState.IDLE || w.gas.Count < 20) return $"let go of she's in {a.state} with {w.gas.Count} puffs up";
            int left = a.gas;
            Run(w, 600);
            if (a.gas != left) return "the tank changes by itself";
            if (w.gas.Count != 0) return "gas still up after 10 seconds";
            Drive(w, 700, k => I(0, 0, Btn.Special));
            if (a.gas != 0) return "held for good there's still " + a.gas;
            Run(w, 60);
            Drive(w, 4, k => I(0, 0, k == 0 ? Btn.Special : 0));
            if (a.move != "fumeDry") return "empty she does " + a.move;
            // a new life
            a.y = a.prevY = w.Stage.blast.bottom - 5; a.grounded = false; a.groundId = -1; a.EnterState(FState.AIR);
            Run(w, 240);
            return a.gas == full && a.resin == 3 ? null : $"the next life starts with {a.gas} and {a.resin}";
        }

        static void Fog(SimWorld w, double x, int n = 6)
        {
            for (int i = 0; i < n; i++) w.gas.Add(new GasPuff { uid = 9000 + i, owner = 0, x = x, y = 5, r = C.morana.r, life = C.morana.life });
        }

        public static string Cloud()
        {
            var w = World(60);
            var b = w.fighters[1];
            Fog(w, 60);
            int choke = -1, t = 0, dizzy = 0;
            bool flinch = false;
            Run(w, 360, () =>
            {
                t++;
                flinch |= b.state == FState.HITSTUN;
                if (choke < 0 && b.state == FState.DIZZY) choke = t;
                if (b.state == FState.DIZZY) dizzy++;
            });
            if (flinch) return "it makes them flinch";
            if (b.percent < 21 || b.percent > 24) return $"6 seconds of it do {b.percent:0.0}";
            if (choke < 190 || choke > 210 || dizzy > 36) return $"they choke at {choke} for {dizzy}";
            if (w.fighters[0].percent > 0) return "it hurts her with her mask on";
            // exposed enough, a blow marked with a cloud does more, once
            double plain = Blow("ftilt", 18)[0];
            w = World(18);
            b = w.fighters[1];
            b.fume = 60; b.fumeBy = 0;
            w.fighters[0].EnterState(FState.ATTACK, "ftilt");
            Run(w, 20);
            if (Math.Abs(b.percent - plain - 5 * 1.2) > 0.2 || b.fume > 0) return $"on someone exposed the tilt does {b.percent:0.0}, plain {plain:0.0}, exposure left {b.fume:0}";
            // a rival's smash clears it
            w = World(60);
            Fog(w, 52);
            w.fighters[1].EnterState(FState.ATTACK, "fsmash");
            Run(w, 60);
            return w.gas.Count == 0 ? null : w.gas.Count + " puffs left after a smash through it";
        }

        public static string Mask()
        {
            var w = World(120);
            var a = w.fighters[0];
            Fog(w, 0);
            a.percent = 110;
            Run(w, 60);
            if (a.unmasked || a.percent != 110) return $"at 110: unmasked {a.unmasked}, {a.percent:0.0}";
            a.percent = 111;
            int off = 0;
            Run(w, 240, () => { foreach (var e in w.events) if (e.type == "morMask") off++; });
            if (!a.unmasked || off != 1) return "the mask comes off " + off + " times";
            double took = a.percent - 111;
            if (took < 4.2 || took > 5.6) return $"4 seconds of her own gas do {took:0.0}";
            a.y = a.prevY = w.Stage.blast.bottom - 5; a.grounded = false; a.groundId = -1; a.EnterState(FState.AIR);
            Run(w, 240);
            return a.unmasked ? "the next life starts without it" : null;
        }

        // Her mask comes down for gas of her own just before she's in it, not for a rival's, and for all of her Final Smash.
        public static string OwnGas()
        {
            var w = World(120, "morana");
            var a = w.fighters[0];
            Run(w, 2);
            if (a.ownGas) return "she's in gas with none about";
            Fog(w, 40);
            Run(w, 2);
            if (a.ownGas) return "40 away from it she's in it";
            int soon = -1, inside = -1, t = 0;
            Drive(w, 90, k => I(1), () =>
            {
                t++;
                if (soon < 0 && a.ownGas) soon = t;
                if (inside < 0 && Math.Abs(a.x - 40) < C.morana.r) inside = t;
            });
            if (soon < 0 || inside - soon < 5) return $"running into it she knows at {soon}, and is in it at {inside}";
            w = World(120, "morana");
            Fog(w, 120);
            Run(w, 2);
            if (w.fighters[1].ownGas) return "a rival's gas brings hers down";
            w = World(120, "darwin", true);
            a = w.fighters[0];
            a.surge = 100;
            int without = 0;
            Drive(w, 300, k => I(0, 0, k == 0 ? Btn.Super : 0), () => { if (a.move == "breaker" && a.stateFrame > 1 && !a.ownGas) without++; });
            return without > 0 ? without + " frames of her Final Smash without it" : null;
        }

        public static string Resin()
        {
            var w = World(60);
            var a = w.fighters[0];
            var b = w.fighters[1];
            double y = 0;
            int stuck = 0, burst = 0, t = 0;
            b.x = b.prevX = 26;
            a.EnterState(FState.SPECIAL, "dspecial");
            Run(w, 260, () =>
            {
                t++;
                foreach (var p in w.projectiles) if (p.id == "resinOn") stuck++;
                foreach (var e in w.events) if (e.type == "explode") burst = t;
                y = Math.Max(y, b.y);
            });
            if (stuck < 100) return "it doesn't stay on them (" + stuck + " frames)";
            if (burst < 180 || burst > 225) return "it goes off at " + burst;
            if (y < 8 || b.percent < 11) return $"it lifts them {y:0.0} for {b.percent:0.0}";
            // on the floor, on its own; and three of them a life
            w = World(90);
            a = w.fighters[0];
            burst = 0;
            for (int i = 0; i < 4; i++)
            {
                a.EnterState(FState.SPECIAL, "dspecial");
                Run(w, 50, () => { foreach (var e in w.events) if (e.type == "explode") burst++; });
            }
            Run(w, 240, () => { foreach (var e in w.events) if (e.type == "explode") burst++; });
            return a.resin == 0 && burst == 3 ? null : $"{burst} go off, {a.resin} left";
        }

        public static string Hover()
        {
            var w = World(80);
            var a = w.fighters[0];
            Lift(a, 70);
            int held = 0;
            double low = 70;
            Drive(w, 200, k => I(0, 0, Btn.Jump), () => { if (a.hovering) { held++; low = Math.Min(low, a.y); } });
            return held != 150 ? "she hangs there for " + held : low < 60 ? "she sinks to " + low : null;
        }

        public static string Pin()
        {
            double Held(int mash, int button, out double dmg, out string moves, double gap = 24, double up = 0)
            {
                var w = World(gap);
                var a = w.fighters[0];
                var b = w.fighters[1];
                if (up > 0) { Lift(a, up); Lift(b, up); }
                a.EnterState(FState.SPECIAL, "sspecial");
                int on = 0;
                var seen = new List<string>();
                Drive(w, 480, k => I(0, 0, button != 0 && k % 10 < 2 ? button : 0), () =>
                {
                    if (b.state == FState.THROWN) on++;
                    if (a.state == FState.THROW && !seen.Contains(a.move)) seen.Add(a.move);
                }, k => I(0, 0, mash > 0 && k % mash < 2 ? Btn.Jump : 0));
                dmg = b.percent;
                moves = string.Join(",", seen);
                return on;
            }
            double plain = Held(0, 0, out double d0, out string m0);
            if (plain < 85 || plain > 125 || m0 != "pin,pinOff") return $"left alone she has them {plain} frames: {m0}";
            double less = Held(6, 0, out _, out _);
            if (less > plain - 25) return $"mashing gets them out after {less}, not mashing {plain}";
            Held(0, Btn.Attack, out double claws, out string m1);
            if (!m1.Contains("pinClawR") || !m1.Contains("pinClawL") || claws < d0 + 6) return $"clawing: {m1}, {claws:0.0}";
            Held(0, Btn.Special, out double sting, out string m2);
            if (!m2.Contains("pinNeedle") || sting < 14 || sting > 19) return $"the needle: {m2}, {sting:0.0}";
            return Held(0, 0, out _, out string m3, 16, 60) > 0 && m3.Contains("pinOff") ? null : "in the air: " + m3;
        }

        public static string FreeFlight()
        {
            // up, then wherever the stick says, then helpless
            var w = World(120);
            var a = w.fighters[0];
            double far = 0, high = 0;
            bool helpless = false;
            Lift(a, 40);
            Drive(w, 120, k => k == 0 ? I(0, 1, Btn.Special) : I(k > 20 ? -1 : 0, 0), () => { far = Math.Min(far, a.x); high = Math.Max(high, a.y); helpless |= a.state == FState.FALL_SPECIAL; });
            return high < 58 || far > -45 || !helpless ? $"up to {high:0}, over to {far:0}, helpless {helpless}" : null;
        }

        // The owner: one half of the bar for the needle, both for the Final Smash, whose cloud's radius is 0.2875 of the stage's width.
        public static string Meter()
        {
            var w = World(14, supers: true);
            var a = w.fighters[0];
            var b = w.fighters[1];
            if (w.BarsOf(a) != 2 || w.BarsOf(b) != 3) return $"bars: hers {w.BarsOf(a)}, his {w.BarsOf(b)}";
            a.surge = 49;
            Drive(w, 10, k => I(0, 0, k == 0 ? Btn.Super : 0));
            if (a.move == "super1") return "she has it before the first half is full";
            Run(w, 40);
            a.x = a.prevX = 0; b.x = b.prevX = 14; a.facing = 1;
            a.surge = 60;
            int held = 0, low = 0, free = 0;
            bool went = false;
            Drive(w, 330, k => I(0, 0, k == 0 ? Btn.Super : 0), () =>
            {
                went |= a.move == "super1";
                if (b.state == FState.THROWN) held++;
                if (b.sunk > 0 && b.state == FState.DIZZY) { low++; if (a.state != FState.THROW && a.state != FState.SPECIAL) free++; }
            });
            if (!went || a.surge > 25) return $"one half: she does {(went ? "it" : "nothing")}, {a.surge:0} left";
            if (held < 85 || held > 102 || low < 100 || free < 50) return $"held {held}, down {low}, of it with her free {free}";
            if (b.percent < 24) return $"the needle does {b.percent:0.0}";
            return null;
        }

        public static string FinalSmash()
        {
            foreach (var stage in new[] { "finalline", "circuit" })
            {
                var w = World(0, "duddud", true, stage);
                var a = w.fighters[0];
                var b = w.fighters[1];
                var (x1, x2, _) = w.SolidFloor();
                a.x = a.prevX = (x1 + x2) / 2;
                b.x = b.prevX = a.x + (x2 - x1) * 0.12;
                a.surge = 100;
                double most = 0, before = 0, r = 0;
                bool slow = false;
                int frames = 0;
                Drive(w, 480, k => I(0, 0, k == 0 ? Btn.Super : 0), () =>
                {
                    if (a.move == "breaker") frames++;
                    most = Math.Max(most, w.CloudR(a, C, a.stateFrame));
                    slow |= b.slowTimer > 0;
                    foreach (var e in w.events) if (e.type == "morBurst") { before = b.percent; r = e.r; }
                });
                if (frames < 400) return stage + ": she's in it for " + frames;
                if (Math.Abs(most - (x2 - x1) * 0.2875) > 1 || Math.Abs(r - most) > 1) return $"{stage}: the cloud reaches {most:0} of {x2 - x1:0}, and bursts at {r:0}";
                if (!slow) return stage + ": they're not slowed in it";
                if (before < 50 || b.stats.damageTaken > 85) return $"{stage}: {before:0.0} in all, {b.stats.damageTaken:0.0} with the rest";
                if (a.percent > 0) return stage + ": it hurts her";
            }
            return null;
        }

        // Computer players with her: nothing breaks, she hurts them, and she uses what she has without throwing it all away at once.
        public static string CpusPlay()
        {
            var used = new HashSet<string>();
            int stung = 0, gassed = 0;
            foreach (var (foe, seed) in new[] { ("darwin", 3u), ("kurenai", 4u), ("morana", 5u), ("darwin", 6u) })
            {
                var cfg = new WorldConfig { stageId = "circuit", seed = seed, stocks = 3, skipCountdown = true, surge = true, supers = true };
                cfg.players.Add(new PlayerConfig { charId = "morana" });
                cfg.players.Add(new PlayerConfig { charId = foe });
                var w = SimWorld.Create(cfg);
                var cpus = new[] { new CpuController(0, 9, 11), new CpuController(1, 9, 12) };
                var inp = new InputFrame[2];
                for (int t = 0; t < 5400 && w.phase == "playing"; t++)
                {
                    try { inp[0] = cpus[0].Think(w); inp[1] = cpus[1].Think(w); w.Step(inp); }
                    catch (Exception e) { return $"vs {foe}, frame {t}: {e.GetType().Name}: {e.Message} {e.StackTrace}"; }
                    foreach (var f in w.fighters) if (double.IsNaN(f.x) || double.IsNaN(f.y)) return $"vs {foe}, frame {t}: {f.charId} left the numbers in {f.move}";
                    var m = w.fighters[0];
                    if (m.gas < 0 || m.resin < 0) return $"vs {foe}, frame {t}: {m.gas} gas, {m.resin} resin";
                    if (m.move != null) used.Add(m.move);
                    foreach (var e in w.events) if (e.type == "gasTick") gassed++; else if (e.type == "poisoned") stung++;
                }
                if (w.fighters[1].stats.damageTaken < 60) return $"a computer Morana hardly hurts {foe}: {w.fighters[1].stats.damageTaken:0}";
            }
            foreach (var id in new[] { "fume", "sspecial", "dspecial", "uspecial" }) if (!used.Contains(id)) return "a computer Morana never uses " + id + ": " + string.Join(",", used);
            return gassed < 20 || stung < 1 ? $"her gas hurts them {gassed} times and she stings {stung}" : null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("morana: every move on the list, and it lands", EveryMove);
            yield return ("morana: the tank", Tank);
            yield return ("morana: the cloud", Cloud);
            yield return ("morana: the mask", Mask);
            yield return ("morana: gas of her own brings her mask down", OwnGas);
            yield return ("morana: resin", Resin);
            yield return ("morana: hover", Hover);
            yield return ("morana: the pin", Pin);
            yield return ("morana: free flight", FreeFlight);
            yield return ("morana: a meter in two halves, and the needle", Meter);
            yield return ("morana: the Final Smash", FinalSmash);
            yield return ("morana: CPUs play her", CpusPlay);
        }
    }
}
