// =============================================================================
// GrudgeKitChecks.cs - Grudge's kit (data/characters/grudge.json; Sim/Engine/Grudge.cs): every listed move there with a clip key
// of its own, her tiers (damage up as her percent climbs, smash armour from 150%), the honey jar (heals 5, runs dry, refills
// quicker swirling, bursts on whoever hits her), the side special's stun and its lunge, Claw Climb, Shrug It Off, both supers and
// Dash Barrage. Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class GrudgeKitChecks
    {
        static readonly string[] Moves =
        {
            "jab1", "jab2", "jabRapid", "dashAttack", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "nair", "fair", "bair", "uair", "dair", "dairDig",
            "nspecial", "nspecialDry", "sspecial", "sspecialRun", "uspecial", "clawWall", "clawRoof", "dspecial", "shrugTired", "grab", "dashGrab", "pivotGrab", "pummel",
            "fthrow", "bthrow", "uthrow", "dthrow", "getupAttack", "getupAttackDown", "getupAttackTrip", "ledgeAttack", "super1", "super2",
            "breaker", "barrageLeap", "barrageAim", "barrageDash", "barrageDig", "tauntUp", "tauntDown", "tauntSide", "tauntLeft",
        };

        static SimWorld World(double gap = 30, bool supers = false, int players = 2, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true, surge = supers, supers = supers };
            cfg.players.Add(new PlayerConfig { charId = "grudge" });
            for (int i = 1; i < players; i++) cfg.players.Add(new PlayerConfig { charId = "darwin" });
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
            var inp = new InputFrame[w.PlayerCount];
            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                inp[0] = p0(k);
                if (p1 != null) inp[1] = p1(k);
                w.Step(inp);
                each?.Invoke();
            }
        }

        static void Run(SimWorld w, int n, Action each = null) => Drive(w, n, k => InputFrame.Neutral, each);
        static void Press(SimWorld w, double lx, double ly, int b) => Drive(w, 1, k => I(lx, ly, b));

        public static string EveryMove()
        {
            var c = GameData.Character("grudge");
            var anims = new HashSet<string>();
            foreach (var id in Moves)
            {
                var m = c.Move(id);
                if (m == null) return "no " + id;
                if (!anims.Add(m.anim ?? id)) return id + " shares its clip with another move";
            }
            if (c.Move("jab3") != null) return "she has a jab 3 (it should go straight into the rapid jab)";
            var w = World(10);
            bool rapid = false, finish = false;
            Drive(w, 160, k => I(0, 0, k < 90 && k % 4 < 2 ? Btn.Attack : 0), () =>
            {
                rapid |= w.fighters[0].move == "jabRapid";
                foreach (var e in w.events) if (e.type == "hit" && e.port == 1 && e.move == "jabRapid" && e.dmg > 3) finish = true;
            });
            return !rapid ? "mashing jab never reaches the rapid jab" : !finish ? "the rapid jab's finisher never lands" : null;
        }

        static double Tilt(double pct)
        {
            var w = World(13);
            w.fighters[0].percent = pct;
            Press(w, 0.6, 0, Btn.Attack);
            Run(w, 30);
            return w.fighters[1].percent;
        }

        public static string Tiers()
        {
            double d0 = Tilt(0), d1 = Tilt(60), d2 = Tilt(120);
            if (d0 <= 0) return "the forward tilt missed";
            if (Math.Abs(d1 / d0 - 1.15) > 0.03 || Math.Abs(d2 / d0 - 1.30) > 0.03) return $"tier damage {d0} / {d1} / {d2}, not x1.15 and x1.30";
            var w = World(80);
            var said = new List<double>();
            foreach (var p in new[] { 0.0, 49.9, 50, 99.9, 100 }) { w.SetPercent(0, p); Run(w, 2, () => { foreach (var e in w.events) if (e.type == "tierUp") said.Add(e.level); }); }
            return said.SequenceEqual(new double[] { 1, 2 }) ? null : "tier announcements: " + string.Join(",", said);
        }

        // Does a jab stop her forward smash?
        static bool Holds(double pct)
        {
            var w = World(9);
            var a = w.fighters[0];
            a.percent = pct;
            Drive(w, 1, k => I(1, 0, Btn.Attack | Btn.Special));
            if (a.move != "fsmash") return false;
            Drive(w, 14, k => I(0, 0, Btn.Attack), null, k => I(0, 0, k == 0 ? Btn.Attack : 0));
            return a.percent > pct && a.move == "fsmash";
        }

        public static string SmashArmor() => Holds(120) ? "she has smash armour at 120%" : !Holds(155) ? "a jab stopped her smash at 155%" : null;

        public static string Honey()
        {
            var w = World(80);
            var a = w.fighters[0];
            a.percent = 30;
            for (int i = 0; i < 2; i++)
            {
                Press(w, 0, 0, Btn.Special);
                Run(w, 60);
            }
            if (Math.Abs(a.percent - 20) > 0.01) return $"two licks took 30% to {a.percent}, not 20";
            a.honey = 5;
            Press(w, 0, 0, Btn.Special);
            bool dry = false;
            Run(w, 45, () => dry |= a.move == "nspecialDry");
            if (!dry || Math.Abs(a.percent - 20) > 0.01) return "an empty jar still healed her";
            a.honey = 0;
            Run(w, 60);
            double idle = a.honey;
            a.honey = 0;
            Drive(w, 60, k => I(0, 0, Btn.Special));
            return a.honey > idle * 3 && idle > 0 ? null : $"swirling fills it {a.honey:0.0} a second against {idle:0.0} left alone";
        }

        public static string HoneyBursts()
        {
            var w = World(10);
            var a = w.fighters[0];
            var b = w.fighters[1];
            Press(w, 0, 0, Btn.Special);
            Run(w, 14);
            Drive(w, 14, k => InputFrame.Neutral, null, k => I(0, 0, k == 0 ? Btn.Attack : 0));
            if (a.percent <= 0) return "the test jab missed her";
            if (b.honeySlow <= 0) return "the honey didn't go over him";
            int left = b.honeySlow;
            if (left < 340) return "it slows him for less than 6 seconds (" + left + ")";
            Run(w, 40);
            b.honeySlow = 200;
            b.x = -80; b.vx = 0; b.facing = 1; b.EnterState(FState.IDLE);
            double from = b.x;
            Drive(w, 100, k => InputFrame.Neutral, null, k => I(0.6));
            double slow = b.x - from;
            b.honeySlow = 0; b.x = -80; b.vx = 0; b.EnterState(FState.IDLE); from = b.x;
            Drive(w, 100, k => InputFrame.Neutral, null, k => I(0.6));
            double r = slow / (b.x - from);
            return Math.Abs(r - 0.75) < 0.03 ? null : $"covered in honey he moves at {r:0.00} speed, not 0.75";
        }

        public static string SideSpecial()
        {
            var w = World(10);
            var a = w.fighters[0];
            var b = w.fighters[1];
            Press(w, 1, 0, Btn.Special);
            bool lunged = false, knelt = false;
            int held = 0;
            Run(w, 170, () => { lunged |= a.move == "sspecialRun"; knelt |= b.kneel; if (b.kneel) held++; });
            if (!knelt) return "right next to him, he isn't stunned onto his knees";
            if (lunged) return "she lunged on after landing it";
            if (held < 80 || b.state == FState.DIZZY) return "the stun lasted " + held + " frames";
            // (already down, the next one sends him flying)
            w = World(10);
            a = w.fighters[0]; b = w.fighters[1];
            Press(w, 1, 0, Btn.Special);
            Run(w, 90);
            if (!b.kneel) return "he's up before she can act";
            Press(w, 1, 0, Btn.Special);
            bool flew = false;
            Run(w, 60, () => flew |= b.state == FState.HITSTUN || b.state == FState.TUMBLE);
            if (!flew) return "she can stun him again while he's down";
            // out of reach: the lunge, and it hits hard
            w = World(48);
            a = w.fighters[0]; b = w.fighters[1];
            Press(w, 1, 0, Btn.Special);
            double top = 0;
            Run(w, 60, () => { lunged |= a.move == "sspecialRun"; top = Math.Max(top, a.vx); });
            if (!lunged) return "nobody in range and she doesn't lunge";
            return top < 2.5 ? "the lunge is slow (" + top.ToString("0.0") + ")" : b.percent < 12 ? "the lunge did " + b.percent + "%" : null;
        }

        public static string ClawClimb()
        {
            var w = World(-60);
            var a = w.fighters[0];
            w.DevPlaceAir(0, 97, -36, -1);
            Drive(w, 1, k => I(-0.3, 1, Btn.Special));
            bool wall = false;
            double y0 = 0, y1 = 0;
            Drive(w, 40, k => a.move == "clawWall" ? I(0, -1) : I(-0.6, 0), () => { if (a.move == "clawWall") { if (!wall) y0 = a.y; wall = true; y1 = a.y; } });
            if (!wall) return "up special into the stage's side doesn't dig in (" + a.state + " " + a.move + $" at {a.x:0},{a.y:0})";
            if (y1 >= y0 - 1) return $"she can't climb down it ({y0:0.0} to {y1:0.0})";
            // it doesn't last for ever
            w = World(-60);
            a = w.fighters[0];
            w.DevPlaceAir(0, 97, -36, -1);
            Drive(w, 1, k => I(-0.3, 1, Btn.Special));
            int on = 0;
            Drive(w, 260, k => a.move == "clawWall" ? InputFrame.Neutral : I(-0.6, 0), () => { if (a.move == "clawWall") on++; });
            if (on < 100 || on > 160) return "she clings for " + on + " frames";
            // under the stage: hand over hand along its underside
            w = World(-60);
            a = w.fighters[0];
            w.DevPlaceAir(0, 40, -78, -1);
            Drive(w, 1, k => I(-0.3, 1, Btn.Special));
            bool roof = false;
            double x0 = 0, x1 = 0;
            Drive(w, 60, k => I(-1, 0), () => { if (a.move == "clawRoof") { if (!roof) x0 = a.x; roof = true; x1 = a.x; } });
            return !roof ? "up special into the underside doesn't dig in" : x1 > x0 - 5 ? "she can't walk along the ceiling" : null;
        }

        public static string Shrug()
        {
            double Jabbed(bool braced, out FState s, out bool stuck)
            {
                var w = World(9);
                var a = w.fighters[0];
                if (braced) { Press(w, 0, -1, Btn.Special); Run(w, 30); }
                bool h = false;
                Drive(w, 20, k => InputFrame.Neutral, () => h |= a.state == FState.HITSTUN, k => I(0, 0, k == 0 ? Btn.Attack : 0));
                s = a.state;
                stuck = h;
                return a.percent;
            }
            double plain = Jabbed(false, out _, out bool flinch0), braced1 = Jabbed(true, out _, out bool flinch1);
            if (plain <= 0 || !flinch0) return "the test jab missed her";
            if (flinch1) return "braced, a jab still makes her flinch";
            if (braced1 <= 0 || braced1 > plain * 0.6) return $"braced she takes {braced1} of {plain}";
            var v = World(80);
            var f = v.fighters[0];
            Press(v, 0, -1, Btn.Special);
            int tired = 0;
            Run(v, 360, () => { if (f.move == "shrugTired") tired++; });
            return tired < 6 || tired > 9 ? "worn off, she's winded for " + tired + " frames, not 8" : f.armorHits > 0 ? "the armour never wears off" : null;
        }

        public static string Supers()
        {
            var w = World(40, true);
            var a = w.fighters[0];
            a.surge = SimWorld.SurgeBar + 1;
            Drive(w, 1, k => I(0, 0, Btn.Amp));
            if (a.move != "super1") return "one bar isn't Bad Attitude (" + a.move + ")";
            int n = 0;
            Run(w, 560, () => { if (a.attitude > 0) { n++; if (SimWorld.Tier(a, GameData.Character("grudge")) != 2) n = -9999; } });
            if (n < 470 || n > 490) return "Bad Attitude lasts " + n + " frames, not 480";
            w = World(40, true);
            a = w.fighters[0];
            var b = w.fighters[1];
            a.surge = 2 * SimWorld.SurgeBar + 1;
            Drive(w, 1, k => I(0, 0, Btn.Amp));
            if (a.move != "super2") return "two bars isn't Bee Swarm (" + a.move + ")";
            int stings = 0;
            Run(w, 440, () => { foreach (var e in w.events) if (e.type == "hit" && e.port == 1 && e.move == "proj:beeSwarm") stings++; if (a.percent > 0) stings = -99; });
            return stings < 5 ? "the swarm stung him " + stings + " times" : w.projectiles.Exists(p => p.id == "beeSwarm" && !p.dead) ? "the swarm never leaves" : null;
        }

        public static string DashBarrage()
        {
            var w = World(20, true);
            var a = w.fighters[0];
            var b = w.fighters[1];
            a.surge = 100;
            Drive(w, 1, k => I(0, 0, Btn.Amp));
            if (a.move != "breaker") return "the full meter isn't Dash Barrage (" + a.move + ")";
            var perch = new List<double>();
            var landed = new List<double>();
            string was = null;
            double lo = 999, hi = 0;
            Drive(w, 700, k =>
            {
                if (a.move != "barrageAim") return InputFrame.Neutral;
                // the ends of the arc first, then onto him
                int t = GameData.Character("grudge").barrage.aim - a.barLeft, s = a.barShot == 0 ? 1 : -1;
                if (t < 60) return I(0, 1);
                if (t < 130) return I(-0.766 * s, -0.643);
                double dx = b.x - a.x, dy = b.y - a.y, l = Math.Sqrt(dx * dx + dy * dy);
                return I(dx / l, dy / l, t > 200 ? (t % 2 == 0 ? Btn.Attack : 0) : 0);
            }, () =>
            {
                if (a.move == "barrageAim") { if (was != "barrageAim") perch.Add(a.x); lo = Math.Min(lo, a.barAngle); hi = Math.Max(hi, a.barAngle); }
                was = a.move;
                if (a.barShot == 0) { b.vx = b.vy = 0; }
                foreach (var e in w.events) if (e.type == "hit" && e.port == 1) landed.Add(e.dmg);
                if (a.move == "barrageLeap" && a.barShot == 1 && b.state != FState.IDLE) w.DevPlace(1, 0, -1);
            });
            if (perch.Count != 2) return "she aims " + perch.Count + " times, not twice";
            if (!(perch[0] < -20 && perch[1] > 20)) return $"her perches are at {perch[0]:0} and {perch[1]:0}";
            if (Math.Abs(lo - 30) > 0.1 || Math.Abs(hi - 230) > 0.1) return $"the bar goes from {lo} to {hi}, not 30 to 230";
            if (landed.Count(d => d >= 20) < 1) return "neither lunge hit hard (" + string.Join(",", landed) + ")";
            return a.state == FState.SPECIAL ? "it never ends" : null;
        }

        // Every perch and every angle on every stage: it always ends, with her still in the match.
        public static string BarrageEverywhere()
        {
            foreach (var st in GameData.StageOrder)
                for (int k = 0; k < 6; k++)
                {
                    var w = World(20, true, 2, st);
                    var a = w.fighters[0];
                    a.surge = 100;
                    double ang = 30 + 40 * k;
                    bool was = false;
                    Drive(w, 1, i => I(0, 0, Btn.Amp));
                    bool nan = false, lost = false;
                    Drive(w, 330, i => a.move == "barrageAim" ? I(Math.Sin(ang * Math.PI / 180) * (a.barShot == 0 ? 1 : -1), Math.Cos(ang * Math.PI / 180), i % 60 == 59 ? Btn.Attack : 0) : InputFrame.Neutral, () => { nan |= double.IsNaN(a.x + a.y); lost |= a.stocks < 3 && was; was = a.move != null && a.move.StartsWith("barrage"); });
                    if (nan) return st + ": lost at " + ang;
                    if (a.move != null && a.move.StartsWith("barrage")) return $"{st}: still in {a.move} aimed at {ang}";
                    if (lost) return $"{st}: it carried her into the blast zone aimed at {ang}";
                }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("grudge: every listed move, each with a clip of its own; jab, jab, flurry, uppercut", EveryMove);
            yield return ("grudge: Riled x1.15 at 50%, Unhinged x1.30 at 100%, each called once", Tiers);
            yield return ("grudge: super armour on her smashes from 150%, not before", SmashArmor);
            yield return ("grudge: the honey heals 5, runs out, fills quicker swirled", Honey);
            yield return ("grudge: hit with the honey out, it covers them: 25% slower for 6 s", HoneyBursts);
            yield return ("grudge: side special stuns up close, lunges from afar", SideSpecial);
            yield return ("grudge: Claw Climb on walls and undersides, for a while", ClawClimb);
            yield return ("grudge: Shrug It Off takes a hit, or winds her for 8 frames", Shrug);
            yield return ("grudge: Bad Attitude for 8 s; the swarm stings and leaves", Supers);
            yield return ("grudge: Dash Barrage: left then right, 30 to 230 degrees, hits hard", DashBarrage);
            yield return ("grudge: Dash Barrage ends safely on every stage", BarrageEverywhere);
        }
    }
}
