// =============================================================================
// DarwinKitChecks.cs - Darwin's v3 kit (data/characters/darwin.json; Sim/Engine/Gadgets.cs, Meter.cs SUPERS mode): his supers
// (disc trap, twin discs), the portal ultimate, the banana gun (laser, thrown, picked back up, respawned), the rock volley,
// the gauntlets, the neutral air forcefield's lockout, Eureka, Exposed Cortex, the crawl and the left taunt. Each returns
// null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class DarwinKitChecks
    {
        static SimWorld World(Action<WorldConfig> rules = null)
        {
            var cfg = new WorldConfig { stageId = "finalline", seed = 1, stocks = 3, skipCountdown = true };
            cfg.players.Add(new PlayerConfig { charId = "darwin" });
            cfg.players.Add(new PlayerConfig { charId = "duddud" });
            rules?.Invoke(cfg);
            return SimWorld.Create(cfg);
        }

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        static void Drive(SimWorld w, int n, Func<int, InputFrame> p0, Func<int, InputFrame> p1 = null)
        {
            var inp = new InputFrame[w.PlayerCount];
            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                inp[0] = p0(k);
                if (p1 != null) inp[1] = p1(k);
                w.Step(inp);
            }
        }

        static void Run(SimWorld w, int n) => Drive(w, n, k => InputFrame.Neutral);

        // n ticks of neutral; true if an event of that type came up (for that port, -2: anyone's)
        static bool Saw(SimWorld w, int n, string type, int port = -2)
        {
            bool seen = false;
            for (int k = 0; k < n; k++)
            {
                Run(w, 1);
                foreach (var e in w.events) if (e.type == type && (port == -2 || e.port == port)) seen = true;
            }
            return seen;
        }

        static void Place(Fighter f, double x)
        {
            f.x = f.prevX = x;
            f.vx = 0;
        }

        // His bare-hand gadget moves: each one lands on somebody at its own distance; the wrench swings twice; every throw lets go of
        // whoever it has; the weight he rides down cracks the floor.
        public static string GadgetMoves()
        {
            foreach (var (move, gap, y) in new[] { ("jab3", 13.0, 0.0), ("dashAttack", 14, 0), ("ftilt", 18, 0), ("ftilt2", 16, 0), ("utilt", 1, 20), ("dtilt", 10, 0), ("fsmash", 18, 0), ("usmash", 1, 24), ("dsmash", 13, 0), ("dsmash", -13, 0) })
            {
                var w = World();
                Run(w, 30);
                var d = w.fighters[0]; var v = w.fighters[1];
                Place(d, 0); Place(v, gap); d.facing = 1;
                if (y > 0) { v.y = v.prevY = d.y + y; v.vy = 0; v.grounded = false; v.state = FState.AIR; }
                d.EnterState(FState.ATTACK, move);
                Run(w, 60);
                if (v.percent <= 0) return move + " never touched someone " + gap + " away, " + y + " up";
            }
            foreach (var move in new[] { "fthrow", "bthrow", "uthrow", "dthrow" })
            {
                var w = World();
                Run(w, 30);
                var d = w.fighters[0]; var v = w.fighters[1];
                Place(d, 0); Place(v, 14); d.facing = 1; v.facing = -1;
                Drive(w, 1, k => I(0, 0, Btn.Grab));
                for (int k = 0; k < 40 && d.state != FState.GRAB_HOLD; k++) Run(w, 1);
                if (d.state != FState.GRAB_HOLD) return "his reaching grab missed someone 14 away";
                Run(w, 6);
                double lx = move == "fthrow" ? 1 : move == "bthrow" ? -1 : 0, ly = move == "uthrow" ? 1 : move == "dthrow" ? -1 : 0;
                Drive(w, 3, k => I(lx, ly));
                if (d.state != FState.THROW || d.move != move) return move + " didn't start (" + d.state + " " + d.move + ")";
                double top = 0;
                for (int k = 0; k < 90; k++) { Run(w, 1); top = Math.Max(top, v.y - d.y); }
                if (v.state == FState.GRABBED || v.percent <= 0) return move + " never let go of them";
                if (move == "bthrow" && v.x > d.x) return "the portal throw sent them forward";
                if (move == "uthrow" && top < 40) return "the rocket only took them " + top.ToString("0") + " up";
            }
            {
                var w = World();
                Run(w, 30);
                var d = w.fighters[0]; var v = w.fighters[1];
                Place(d, 0); Place(v, 11);
                d.y = d.prevY = d.y + 30; d.vy = 0; d.grounded = false; d.state = FState.AIR;
                d.EnterState(FState.AIR_ATTACK, "dair");
                bool landed = false;
                for (int k = 0; k < 80; k++) { Run(w, 1); landed |= d.move == "weightLand"; }
                if (!landed) return "the weight never cracked the floor";
                if (v.percent <= 0) return "the cracked floor missed someone 11 away";
            }
            return null;
        }

        // Neutral special: the banana gun's laser flies straight ahead. In the air his up special still vaults him up off a rock.
        public static string LaserAndLevitation()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            bool shot = false;
            for (int k = 0; k < 80 && !shot; k++)
            {
                Drive(w, 1, j => k == 0 ? I(0, 0, Btn.Special) : InputFrame.Neutral);
                shot = w.projectiles.Exists(p => p.owner == a.port && p.id == "bananaLaser" && !p.dead);
            }
            if (!shot) return "the laser never fired (move " + a.move + ")";
            var las = w.projectiles.Find(p => p.owner == a.port && p.id == "bananaLaser");
            double lx = las.x;
            Run(w, 3);
            if ((las.x - lx) * a.facing <= 0) return "the laser didn't fly forward";

            var w2 = World();
            var b = w2.fighters[0];
            Run(w2, 30);
            b.y = b.prevY = b.y + 40;
            b.grounded = false;
            b.groundId = -1;
            b.EnterState(FState.AIR);
            double y0 = b.y;
            bool rock = false;
            double top = y0;
            for (int k = 0; k < 44; k++)
            {
                Drive(w2, 1, j => k == 0 ? I(0, 1, Btn.Special) : I(0, 0.8, 0));
                if (k == 10 && b.move != "uspecialAir") return "up special in the air isn't his vault (" + b.move + ")";
                rock |= w2.projectiles.Exists(p => p.owner == b.port && p.id == "rock");
                top = Math.Max(top, b.y);
            }
            if (!rock) return "no rock came out of the vault in the air";
            if (top <= y0 + 12) return "the vault didn't lift him: " + (top - y0);
            return null;
        }

        // Up special on the ground: a ground punch, the rock popped up about two of his heights, breaking where it lands.
        public static string RockVolley()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            double floor = a.y;
            Drive(w, 1, k => I(0, 1, Btn.Special));
            if (a.move != "uspecial") return "up special on the ground isn't the rock volley (" + a.move + ")";
            double top = double.MinValue;
            bool seen = false, gone = false;
            for (int k = 0; k < 220 && !gone; k++)
            {
                Run(w, 1);
                var r = w.projectiles.Find(p => p.owner == a.port && p.id == "rock" && !p.dead);
                if (r != null) { seen = true; top = Math.Max(top, r.y); }
                else if (seen) gone = true;
            }
            if (!seen) return "no rock came up";
            double h = GameData.Character("darwin").height;
            if (top - floor < 1.5 * h || top - floor > 2.6 * h) return $"the rock rose {(top - floor) / h:0.00} heights, expected about 2";
            if (!gone) return "the rock never broke";

            // ...and it lifts him too
            var w2 = World();
            var b = w2.fighters[0];
            Run(w2, 30);
            double y0 = b.y, up = y0;
            Drive(w2, 1, k => I(0, 1, Btn.Special));
            for (int k = 0; k < 40; k++) { Run(w2, 1); up = Math.Max(up, b.y); }
            if (up < y0 + 12) return "the ground vault didn't lift him: " + (up - y0);
            return null;
        }

        // Side special puts a banana shield on the ground: shots bounce back off it his, blows wear it down, 4 seconds without one, and
        // a shrug if he asks for it too soon.
        public static string BananaShield()
        {
            var w = World();
            var a = w.fighters[0];
            var r = w.fighters[1];
            var s = GameData.Character(a).ward;
            Run(w, 30);
            Place(r, a.x + a.facing * 70);
            r.facing = -a.facing;
            Drive(w, 1, k => I(a.facing, 0, Btn.Special));
            if (a.move != "sspecial") return "side special didn't start (" + a.move + ")";
            Run(w, 90);
            if (a.wardOn != 2) return "the shield isn't up (" + a.wardOn + ")";
            Projectiles.SpawnAt(w, r.port, "darwin", "teslaBanana", a.wardX + a.facing * 20, a.wardY + 10, -a.facing);
            var p = w.projectiles[w.projectiles.Count - 1];
            p.vx = -a.facing * 3;
            p.vy = 0;
            double hp = a.wardHp;
            Run(w, 12);
            if (p.owner != a.port || p.vx * a.facing <= 0) return $"a shot isn't sent back (owner {p.owner}, vx {p.vx:0.0})";
            if (a.wardHp >= hp) return "the shot didn't hurt it";
            Drive(w, 1, k => I(a.facing, 0, Btn.Special));
            if (a.move != "sspecialNo") return "asked for another with one out: " + a.move;
            Run(w, 60);
            for (int n = 0; n < 5 && a.wardOn != 0; n++)
            {
                Place(r, a.wardX + a.facing * 12);
                r.facing = -a.facing;
                r.EnterState(FState.ATTACK, "fsmash");
                Run(w, 90);
            }
            if (a.wardOn != 0) return $"five smashes don't break it ({a.wardHp:0.0} left)";
            a.wardCool = s.cool;
            a.EnterState(FState.IDLE);
            Place(r, a.x + a.facing * 90);
            Run(w, 200);
            Drive(w, 1, k => I(a.facing, 0, Btn.Special));
            if (a.move != "sspecialNo") return "thrown again after 200 frames (" + a.move + ")";
            Run(w, 60);
            Drive(w, 1, k => I(a.facing, 0, Btn.Special));
            return a.move == "sspecial" ? null : "no new one after 4 seconds (" + a.move + ")";
        }

        // The boots: built after both gauntlets, his till he's KO'd; down special in the air falls him up, onto the underside of things.
        public static string Boots()
        {
            var w = World(c => c.stageId = "arena");
            var a = w.fighters[0];
            var def = GameData.Character(a);
            Place(w.fighters[1], a.x - a.facing * 60);
            Run(w, 30);
            foreach (var want in new[] { "dspecial", "dspecialLeft", "bootRight", "bootLeft" })
            {
                Drive(w, 1, k => I(0, -1, Btn.Special));
                if (a.move != want) return $"down special is {a.move}, not {want}";
                Run(w, 75);
            }
            if (!SimWorld.AllFour(a)) return "four builds don't leave all four on";
            var under = w.Stage.platforms[2]; // (the high one: his head's nearly at the low ones as he stands)
            Place(a, (under.x1 + under.x2) / 2);
            a.grounded = false;
            a.y = a.prevY = under.y - def.ecbH - 5;
            a.vy = 0;
            a.EnterState(FState.AIR);
            Drive(w, 1, k => I(0, -1, Btn.Special));
            if (a.move != "bootsFly" || !a.bootsOn) return "down special in the air isn't the boots (" + a.state + " " + a.move + ")";
            for (int i = 0; i < 80 && a.move != "bootsRoof"; i++) Run(w, 1);
            if (a.move != "bootsRoof") return $"he doesn't take hold under a platform (y {a.y:0.0}, {a.state} {a.move})";
            double x0 = a.x;
            Drive(w, 20, k => I(1, 0, 0));
            if (a.x < x0 + 6 || a.move != "bootsRoof") return "he doesn't walk along under it";
            int on = 0;
            while (a.bootsOn && on < 500) { Run(w, 1); on++; }
            if (on < 200 || on > 360) return "they stay on " + on + " more frames";
            Run(w, 100);
            return a.bootsLeft == def.boots.frames && a.bootR ? null : "back on the ground they aren't ready again";
        }

        // Down special: 1 second's build, then the right gauntlet's on (the next one the left); a punch with one hits harder
        // and wears it, the fifth breaking it; shield calls a build off, and the next try goes on from where it got to.
        public static string Gauntlets()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            Drive(w, 1, k => I(0, -1, Btn.Special));
            if (a.move != "dspecial") return "down special isn't the right gauntlet's build (" + a.move + ")";
            Run(w, 44);
            if (a.gauntletR != 0) return "the gauntlet came too soon";
            Run(w, 6);
            if (a.gauntletR != 5) return "no right gauntlet after 1 second: " + a.gauntletR;
            Run(w, 30);
            Drive(w, 1, k => I(0, -1, Btn.Special));
            if (a.move != "dspecialLeft") return "the second build isn't the left's (" + a.move + ")";
            Drive(w, 36, k => k == 30 ? I(0, 0, Btn.Shield) : InputFrame.Neutral);
            if (a.state == FState.SPECIAL) return "shield didn't call the build off";
            if (a.gauntletL != 0) return "a cancelled build still gave a gauntlet";
            Run(w, 20);
            Drive(w, 1, k => I(0, -1, Btn.Special));
            Run(w, 26);
            if (a.gauntletL != 5) return "the build didn't go on from where it was called off (frame " + a.stateFrame + ")";

            double Jab(int gauntlet)
            {
                var v = World();
                var d = v.fighters[0];
                var t = v.fighters[1];
                Run(v, 30);
                d.gauntletR = gauntlet;
                Place(t, d.x + d.facing * 8);
                t.facing = -d.facing;
                double before = t.percent;
                Drive(v, 12, k => k == 0 ? I(0, 0, Btn.Attack) : InputFrame.Neutral);
                if (gauntlet == 1 && d.gauntletR != 0) return -1;
                return t.percent - before;
            }
            double bare = Jab(0), armed = Jab(5);
            if (bare <= 0) return "the jab didn't land";
            if (armed <= bare) return $"gauntlet jab {armed} no harder than bare {bare}";
            if (Jab(1) < 0) return "the last punch didn't break the gauntlet";
            return null;
        }

        // One gauntlet on: one set of moves; both: another. A blow wears them once, however many times it hits; the left's worn first.
        public static string GauntletSets()
        {
            var def = GameData.Character("darwin");
            foreach (int on in new[] { 1, 2 })
                foreach (var name in new[] { "jab1", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "dashAttack", "nair", "fair", "bair", "uair", "dair" })
                {
                    var f = World().fighters[0];
                    f.gauntletR = 5;
                    if (on == 2) f.gauntletL = 5;
                    string want = name + "G" + on, got = Actions.Gear(f, name);
                    if (got != want) return $"with {on} on, {name} is {got}";
                    if (def.Move(want) == null || def.Move(want).hitboxes.Count == 0) return "no move " + want;
                }
            var w = World();
            var a = w.fighters[0];
            var r = w.fighters[1];
            Run(w, 30);
            a.gauntletR = a.gauntletL = 5;
            Place(r, a.x + a.facing * 9);
            double p0 = r.percent;
            Drive(w, 45, k => k == 0 ? I(0.6 * a.facing, 0, Btn.Attack) : InputFrame.Neutral);
            if (r.percent <= p0) return "the two-gauntlet forward tilt missed";
            if (a.gauntletL != 4 || a.gauntletR != 5) return $"one blow wore them to {a.gauntletR} and {a.gauntletL}";
            return null;
        }

        // SUPERS mode: 1 bar is Brainstorm (a cloud over the rival: three strikes), 2 bars Mind Slam (a mark that shuts where they stood,
        // then the floor), the full meter his portal; CLASSIC keeps the amplified specials.
        public static string Supers()
        {
            double Storm(bool walkOff, out int strikes)
            {
                strikes = 0;
                var w = World(c => { c.surge = true; c.supers = true; });
                var a = w.fighters[0];
                var r = w.fighters[1];
                Run(w, 30);
                Place(r, a.x + a.facing * 50);
                a.surge = SimWorld.SurgeBar * 1.2;
                Drive(w, 1, k => I(0, 0, Btn.Amp | Btn.Grab));
                if (a.move != "super1" || w.SurgeBars(a) != 0) return -1;
                double p0 = r.percent;
                for (int i = 0; i < 190; i++)
                {
                    bool struck = false;
                    foreach (var p in w.projectiles) if (p.id == "stormCloud" && walkOff && SimWorld.StormFirst - p.age is > 0 and < SimWorld.StormWarn || p.id == "stormCloud" && walkOff && p.age > SimWorld.StormFirst && (p.age - SimWorld.StormFirst) % SimWorld.StormEvery > SimWorld.StormEvery - SimWorld.StormWarn) r.x += 2;
                    Run(w, 1);
                    foreach (var e in w.events) struck |= e.type == "stormStrike";
                    if (struck) strikes++;
                }
                return r.percent - p0;
            }
            double stood = Storm(false, out int n);
            if (stood < 0) return "1 bar didn't play SUPER 1, or didn't spend its bar";
            if (n != SimWorld.StormStrikes) return "the storm struck " + n + " times";
            if (stood < 12) return "standing under the storm did only " + stood;
            if (Storm(true, out _) > 0.01) return "walking out from under the cloud after its warning didn't save them";

            double Slam(bool leave, out bool carried)
            {
                carried = false;
                var w = World(c => { c.surge = true; c.supers = true; });
                var b = w.fighters[0];
                var t = w.fighters[1];
                Run(w, 30);
                Place(t, b.x + b.facing * 50);
                b.surge = SimWorld.SurgeBar * 2.1;
                Drive(w, 1, k => I(0, 0, Btn.Amp | Btn.Grab));
                if (b.move != "super2") return -1;
                double p0 = t.percent;
                Run(w, 16);
                if (leave) t.x += 30 * b.facing;
                for (int i = 0; i < 90; i++)
                {
                    Run(w, 1);
                    carried |= t.psyHold > 0 && Math.Abs(t.x - b.x) < 24 && t.y > b.y + 8;
                }
                return t.percent - p0;
            }
            double hit = Slam(false, out bool held);
            if (hit < 0) return "2 bars didn't play SUPER 2";
            if (!held) return "Mind Slam didn't bring them over to him";
            if (hit < 18) return "Mind Slam did only " + hit;
            if (Slam(true, out _) > 0.01) return "stepping out of the mark didn't save them";
            return null;
        }

        // Every fighter, in either METER MODE: the trigger + A, and the keyboard's meter key, play what the bars buy.
        public static string SuperEveryone()
        {
            foreach (var id in GameData.CharacterOrder)
            {
                var def = GameData.Character(id);
                if (def.supers == null) return id + " has no supers";
                foreach (bool supers in new[] { true, false })
                    foreach (int press in new[] { Btn.Shield | Btn.Attack | Btn.Super, Btn.Amp | Btn.Super | Btn.Grab })
                        foreach (var (bars, want) in new[] { (1.2, def.supers.super1), (2.2, def.supers.super2), (3.0, def.breaker.move) })
                        {
                            if (string.IsNullOrEmpty(want)) continue; // (Cairn: no first super, by design)
                            var cfg = new WorldConfig { stageId = "finalline", seed = 7, stocks = 3, skipCountdown = true, surge = true, supers = supers };
                            cfg.players.Add(new PlayerConfig { charId = id });
                            cfg.players.Add(new PlayerConfig { charId = id == "darwin" ? "kaiser" : "darwin" });
                            var w = SimWorld.Create(cfg);
                            var a = w.fighters[0];
                            Run(w, 30);
                            a.surge = Math.Min(100, w.BarOf(a) * bars);
                            bool did = false;
                            for (int i = 0; i < 14 && !did; i++)
                            {
                                w.Step(new[] { i > 0 && i < 7 ? InputFrame.Make(0, 0, 0, 0, press) : InputFrame.Neutral, InputFrame.Neutral });
                                did = a.move == want && a.state == FState.SPECIAL;
                            }
                            if (!did) return id + (supers ? ", SUPERS" : ", CLASSIC") + ", " + bars + " bars, buttons " + press + ": " + a.move + " (" + a.state + ") instead of " + want;
                        }
            }
            return null;
        }

        // The right trigger + A (Btn.Super, with the shield and attack those two also are): the best super filled, whichever way
        // the stick is and whichever button came first, and only its bars; no bars: nothing spent; never out of a hit.
        public static string SuperButton()
        {
            const int Trigger = Btn.Shield, Both = Btn.Shield | Btn.Attack | Btn.Super;
            var breaker = GameData.Character("darwin").breaker.move;
            foreach (var (bars, want, left) in new[] { (1.5, "super1", 0.5), (2.5, "super2", 0.5), (3.0, breaker, 0.0) })
                foreach (var (lx, ly) in new[] { (0.0, 0.0), (1.0, 0.0), (0.0, -1.0) })
                    foreach (int first in new[] { 0, Trigger, Btn.Attack })
                        foreach (bool air in new[] { false, true })
                        {
                            var w = World(c => { c.surge = true; c.supers = true; });
                            var a = w.fighters[0];
                            Run(w, 30);
                            if (air) { Drive(w, 14, k => I(0, 0, k < 8 ? Btn.Jump : 0)); if (a.grounded) return "never left the floor"; }
                            a.surge = SimWorld.SurgeBar * bars;
                            string how = $"{bars} bars, stick ({lx}, {ly}), {(first == 0 ? "together" : first == Trigger ? "trigger first" : "A first")}{(air ? ", in the air" : "")}";
                            if (first != 0) Drive(w, 2, k => I(lx, ly, first));
                            Drive(w, 1, k => I(lx, ly, Both));
                            if (a.move != want) return how + ": " + a.state + " " + a.move + ", not " + want;
                            if (Math.Abs(a.surge - SimWorld.SurgeBar * left) > 0.5) return how + $": {a.surge:0.0} left";
                        }
            var w1 = World(c => { c.surge = true; c.supers = true; });
            var b = w1.fighters[0];
            Run(w1, 30);
            b.surge = SimWorld.SurgeBar * 0.8;
            Drive(w1, 1, k => I(0, 0, Both));
            if (b.state == FState.SPECIAL || b.surge < SimWorld.SurgeBar * 0.8) return "it did something with no bar filled";
            var w2 = World(c => { c.surge = true; c.supers = true; });
            var h = w2.fighters[0];
            Run(w2, 30);
            h.surge = SimWorld.SurgeBar * 2.5;
            h.EnterState(FState.HITSTUN);
            h.hitstun = 30;
            Drive(w2, 1, k => I(0, 0, Both));
            if (w2.SurgeBars(h) != 2) return "mashing it out of a hit spent the bars";
            return null;
        }

        // The portal ultimate: five of his heights ahead, it catches whoever's there, cuts to the lair, then launches them.
        public static string Portal()
        {
            var w = World(c => { c.surge = true; c.supers = true; });
            var a = w.fighters[0];
            var r = w.fighters[1];
            Run(w, 30);
            Place(a, -80);
            a.facing = 1;
            Place(r, -80 + 5 * GameData.Character("darwin").height);
            r.facing = -1;
            a.surge = 100;
            double p0 = r.percent;
            bool scene = false, ended = false;
            for (int k = 0; k < 600 && !ended; k++)
            {
                Drive(w, 1, j => k == 0 ? I(0, 0, Btn.Amp | Btn.Grab) : InputFrame.Neutral);
                if (w.breakerScene == "darwin_lair") scene = true;
                foreach (var e in w.events) if (e.type == "breakerEnd") ended = scene;
            }
            if (!scene) return "the portal never caught them into the lair (move " + a.move + ", rival " + r.state + ")";
            Run(w, 30);
            if (r.percent - p0 < 25) return "too little damage: " + (r.percent - p0);
            if (r.state != FState.HITSTUN && r.state != FState.TUMBLE && r.state != FState.KO && r.grounded) return "not launched: " + r.state;
            return null;
        }

        // Neutral air's forcefield: a second neutral air within a second is the plain one.
        public static string NairLockout()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            a.y = a.prevY = a.y + 60;
            a.grounded = false;
            a.groundId = -1;
            a.EnterState(FState.AIR);
            Drive(w, 1, k => I(0, 0, Btn.Attack));
            if (a.move != "nair") return "no neutral air (" + a.move + ")";
            Run(w, 40);
            a.y = a.prevY = a.y + 40;
            a.vy = 0;
            a.EnterState(FState.AIR);
            Drive(w, 1, k => I(0, 0, Btn.Attack));
            if (a.move != "nairPlain") return "the forcefield came out again inside a second (" + a.move + ")";
            return null;
        }

        // Exposed Cortex: a shot to the brain on top of his head does 1.3x; Eureka: his laser hitting someone is a stack, spent
        // on his next physical strike.
        public static string CortexAndEureka()
        {
            double Shot(double above)
            {
                var w = World();
                var d = w.fighters[0];
                var t = w.fighters[1];
                Run(w, 30);
                double p = d.percent;
                Projectiles.SpawnAt(w, t.port, "darwin", "bananaLaser", d.x - 12, d.y + above, 1);
                Run(w, 10);
                return d.percent - p;
            }
            double body = Shot(10), head = Shot(GameData.Character("darwin").height * 0.92);
            if (body <= 0 || head <= 0) return $"the test shots missed (body {body}, head {head})";
            if (Math.Abs(head / body - 1.3) > 0.1) return $"head shot {head} vs body {body}: expected 1.3x";

            var v = World();
            var a = v.fighters[0];
            var r = v.fighters[1];
            Run(v, 30);
            Place(r, a.x + a.facing * 30);
            r.facing = -a.facing;
            Drive(v, 60, k => k == 0 ? I(0, 0, Btn.Special) : InputFrame.Neutral);
            if (a.eureka != 1) return "the laser hit didn't give a Eureka stack: " + a.eureka;
            Run(v, 60);
            Place(r, a.x + a.facing * 8);
            r.EnterState(FState.IDLE);
            Drive(v, 3, k => k == 0 ? I(0, 0, Btn.Attack) : InputFrame.Neutral);
            if (a.eureka != 0 || a.eurekaLive != 1) return $"the jab didn't spend the stack (eureka {a.eureka}, live {a.eurekaLive})";
            return null;
        }

        // Crouched, the stick to the side crawls him along; d-pad left is his left taunt (the book), DudDud's side one.
        public static string CrawlAndLeftTaunt()
        {
            var w = World();
            var a = w.fighters[0];
            Run(w, 30);
            Drive(w, 10, k => I(0, -1, 0));
            if (a.state != FState.CROUCH) return "didn't crouch (" + a.state + ")";
            double x0 = a.x;
            Drive(w, 30, k => I(0.8, -0.8, 0));
            if (a.state != FState.CROUCH) return "crawling left the crouch (" + a.state + ")";
            if (a.x - x0 < 3) return "didn't crawl: " + (a.x - x0);
            Run(w, 20);
            Drive(w, 1, k => I(0, 0, Btn.TauntLeft), k => I(0, 0, Btn.TauntLeft));
            if (a.move != "tauntLeft") return "d-pad left isn't his left taunt (" + a.move + ")";
            var r = w.fighters[1];
            string want = GameData.Character("duddud").Move("tauntLeft") != null ? "tauntLeft" : "tauntSide"; // (his own left emote, or his side one)
            if (r.move != want) return "Koko didn't play his " + want + " (" + r.move + ")";
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("darwin: every bare-hand gadget move lands, every throw lets go, the weight cracks the floor", GadgetMoves);
            yield return ("darwin: the laser flies ahead; in the air up special vaults him up", LaserAndLevitation);
            yield return ("darwin: the rock volley pops a rock about two heights up, breaking where it lands", RockVolley);
            yield return ("darwin: the banana shield sends shots back, breaks, is 4 s away and shrugged for", BananaShield);
            yield return ("darwin: anti-gravity boots, built third and fourth, fall him up and hold him under a platform", Boots);
            yield return ("darwin: gauntlets build in 1 s (kept if stopped), hit harder, break on the fifth blow, shield cancels", Gauntlets);
            yield return ("darwin: his own moves with one gauntlet on, others with two, one hit worn a blow", GauntletSets);
            yield return ("darwin: Brainstorm's cloud strikes three times and can be walked out of; Mind Slam", Supers);
            yield return ("every fighter: right trigger + A, or the keyboard's meter key, plays the super the bars buy, in either meter mode", SuperEveryone);
            yield return ("darwin: right trigger + A plays the best super filled, from any press order, for its bars only", SuperButton);
            yield return ("darwin: the portal catches them 5 heights ahead, the lair, then a launch", Portal);
            yield return ("darwin: the neutral air forcefield has a 1 s lockout", NairLockout);
            yield return ("darwin: Exposed Cortex 1.3x on the head; Eureka stacks spent on a strike", CortexAndEureka);
            yield return ("darwin: crouch crawl; d-pad left taunt (side taunt for others)", CrawlAndLeftTaunt);
        }
    }
}
