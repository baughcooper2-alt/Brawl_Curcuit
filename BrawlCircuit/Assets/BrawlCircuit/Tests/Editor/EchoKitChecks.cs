// =============================================================================
// EchoKitChecks.cs - Echo's kit (data/characters/echo.json, docs/echo-moveset.md): five jumps, the neutral air's field, the
// sonar disc's way out and home, the resonance beam both ways and its charge, every attack reaching someone, and the
// supers' and the Final Smash's catch and launch. Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class EchoKitChecks
    {
        static SimWorld World(Action<WorldConfig> set = null)
        {
            var cfg = new WorldConfig { stageId = "finalline", seed = 1, stocks = 3, skipCountdown = true };
            set?.Invoke(cfg);
            cfg.players.Add(new PlayerConfig { charId = "echo" });
            cfg.players.Add(new PlayerConfig { charId = "darwin" });
            var w = SimWorld.Create(cfg);
            Run(w, 30);
            w.DevPlace(0, -10, 1);
            w.DevPlace(1, 60, -1);
            Run(w, 2);
            return w;
        }

        static InputFrame I(double lx = 0, double ly = 0, int b = 0, double cx = 0, double cy = 0) => InputFrame.Make(lx, ly, cx, cy, b);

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
        static void Tap(SimWorld w, InputFrame i) => Drive(w, 1, k => i);

        // One jump off the floor and four wing flaps, the last one leaving him with none.
        public static string FiveJumps()
        {
            var w = World();
            var a = w.fighters[0];
            int jumps = 0;
            for (int n = 0; n < 7; n++)
            {
                int was = a.jumpsUsed;
                Tap(w, I(0, 0, Btn.Jump));
                Run(w, 16);
                if (a.jumpsUsed > was) jumps++;
            }
            return jumps == 5 ? null : "he jumped " + jumps + " times, not 5";
        }

        // Neutral air: a strike bounces off and a shot is turned round; again inside its cooldown it's the plain one.
        public static string Field()
        {
            var w = World();
            var a = w.fighters[0];
            w.DevPlaceAir(0, 0, 60, 1);
            Tap(w, I(0, 0, Btn.Attack));
            if (a.move != "nair") return "no neutral air (" + a.move + ")";
            Run(w, 7);
            Projectiles.Spawn(w, w.fighters[1], GameData.Character("duddud"), "bullet", 0, 0);
            var shot = w.projectiles[w.projectiles.Count - 1];
            shot.charId = "duddud";
            shot.x = shot.prevX = a.x + 8;
            shot.y = shot.prevY = a.y + 7;
            shot.vx = -2;
            Run(w, 3);
            if (a.percent > 0) return "the shot got through the field";
            if (shot.owner != a.port) return "the shot wasn't turned round (dead " + shot.dead + ", owner " + shot.owner + ")";
            Run(w, 30);
            w.DevPlaceAir(0, 0, 60, 1);
            Tap(w, I(0, 0, Btn.Attack));
            return a.move == "nairPlain" ? null : "the field came out again inside its cooldown (" + a.move + ")";
        }

        // The disc: out to its reach and home to him; or on past whoever it hits, then back through them, pulling them in.
        public static string DiscComesHome()
        {
            var w = World();
            var a = w.fighters[0];
            w.DevPlace(1, 90, -1);
            Tap(w, I(a.facing, 0, Btn.Special));
            if (a.move != "sspecial") return "side special isn't the disc (" + a.move + ")";
            double far = 0;
            bool thrown = false, home = false;
            for (int k = 0; k < 150 && !home; k++)
            {
                Run(w, 1);
                var p = w.projectiles.Find(q => q.id == "sonarDisc");
                if (p != null) { thrown = true; far = Math.Max(far, p.x - a.x); }
                home = w.events.Exists(e => e.type == "catch" && e.id == "sonarDisc");
            }
            if (!thrown || !home) return "the disc didn't come back to him (thrown " + thrown + ")";
            if (far < 45) return "the disc only went " + far;

            var w2 = World();
            var b = w2.fighters[0];
            var v = w2.fighters[1];
            w2.DevPlace(1, b.x + 30, -1);
            Tap(w2, I(b.facing, 0, Btn.Special));
            int hits = 0;
            double out1 = 0, back = 0, x0 = v.x;
            for (int k = 0; k < 150; k++)
            {
                double p0 = v.percent, vx0 = v.x;
                Run(w2, 1);
                if (v.percent > p0) { hits++; if (hits == 1) out1 = vx0; else back = vx0; }
            }
            if (hits != 2) return "the disc hit " + hits + " times (once out, once back)";
            if (v.x >= back) return "coming home it didn't pull them in (" + back + " -> " + v.x + ")";
            return null;
        }

        // Neutral special: a beam each way; held, it's stronger, and he holds it up to five seconds.
        public static string Resonance()
        {
            double Beam(int hold, out bool both)
            {
                var w = World();
                var a = w.fighters[0];
                var v = w.fighters[1];
                w.DevPlace(1, a.x + 25, -1);
                bool l = false, r = false;
                Drive(w, hold, k => I(0, 0, Btn.Special));
                for (int k = 0; k < 50; k++)
                {
                    Run(w, 1);
                    foreach (var p in w.projectiles) if (p.id == "sonicBeam") { if (p.vx > 0) r = true; else l = true; }
                }
                both = l && r;
                return v.percent;
            }
            double tap = Beam(2, out bool two), full = Beam(310, out bool two2);
            if (!two || !two2) return "the beams didn't go both ways";
            if (tap <= 0) return "the beam missed someone in front";
            return full > tap * 2 ? null : $"fully held it did {full}, tapped {tap}";
        }

        // Every attack, thrown out with someone where it's aimed: it reaches them.
        public static string EveryAttackReaches()
        {
            // what, the press, in the air?, where they stand (ahead of him, above him)
            var tries = new (string move, InputFrame press, bool air, double dx, double dy, int run)[]
            {
                ("jab1", I(0, 0, Btn.Attack), false, 9, 0, 0), ("ftilt", I(0.55, 0, Btn.Attack), false, 9, 0, 0), ("utilt", I(0, 0.55, Btn.Attack), false, 3, 0, 0),
                ("dtilt", I(0, -0.55, Btn.Attack), false, 9, 0, 0), ("fsmash", I(0, 0, 0, 1, 0), false, 12, 0, 0), ("usmash", I(0, 0, 0, 0, 1), false, 2, 16, 0),
                ("dsmash", I(0, 0, 0, 0, -1), false, -11, 0, 0), ("dashAttack", I(1, 0, Btn.Attack), false, 40, 0, 20),
                ("fair", I(1, 0, Btn.Attack), true, 8, 0, 0), ("bair", I(-1, 0, Btn.Attack), true, -9, 0, 0), ("uair", I(0, 1, Btn.Attack), true, 1, 16, 0),
                ("dair", I(0, -1, Btn.Attack), true, 1, -14, 0), ("nair", I(0, 0, Btn.Attack), true, 6, 0, 0),
                ("uspecial", I(0, 1, Btn.Special), false, 3, 0, 0), ("dspecial", I(0, -1, Btn.Special), false, 12, 0, 0),
            };
            foreach (var t in tries)
            {
                var w = World();
                var a = w.fighters[0];
                var v = w.fighters[1];
                if (t.air) w.DevPlaceAir(0, 0, 50, 1);
                double tx = a.x + t.dx, ty = a.y + t.dy;
                void Put() { if (t.air || t.dy > 0) w.DevPlaceAir(1, tx, ty, -1); else w.DevPlace(1, tx, -1); }
                Put();
                if (t.run > 0) { w.DevPlace(1, a.x + 70, -1); Drive(w, t.run, k => I(1, 0)); w.DevPlace(1, a.x + 14, -1); }
                Tap(w, t.press);
                string got = a.move;
                if (got != t.move && !(t.move == "dashAttack" && got == "dashBump")) return t.move + " came out as " + got + " (" + a.state + ")";
                for (int k = 0; k < 110 && v.percent <= 0; k++)
                {
                    if (t.air) { v.x = v.prevX = a.x + t.dx; v.y = v.prevY = a.y + t.dy; v.vy = 0; }
                    else if (t.dy > 0) { v.x = v.prevX = tx; v.y = v.prevY = ty; v.vy = 0; }
                    Run(w, 1);
                }
                if (v.percent <= 0) return t.move + " never touched them";
                Run(w, 200);
                if (a.state != FState.IDLE && a.state != FState.LEDGE_HANG) return "after " + t.move + " he's stuck in " + a.state + " (" + a.move + ")";
            }
            return null;
        }

        // The dash attack: a hit bounces him off, a miss puts him on his belly.
        public static string BumpOrBellyFlop()
        {
            var w = World();
            var a = w.fighters[0];
            w.DevPlace(1, 80, -1);
            Drive(w, 20, k => I(1, 0));
            Tap(w, I(1, 0, Btn.Attack));
            Run(w, 30);
            if (a.move != "dashAttack") return "missed, he should still be sliding on his belly (" + a.move + ")";
            var w2 = World();
            var b = w2.fighters[0];
            Drive(w2, 20, k => I(1, 0));
            w2.DevPlace(1, b.x + 14, -1);
            Tap(w2, I(1, 0, Btn.Attack));
            bool bump = false;
            for (int k = 0; k < 40 && !bump; k++) { Run(w2, 1); bump = b.move == "dashBump"; }
            return bump ? null : "landing it, he didn't bounce off (" + b.move + ")";
        }

        // Each grab catches and each throw does its damage and lets go.
        public static string GrabsAndThrows()
        {
            foreach (var (name, x, y) in new[] { ("fthrow", 1.0, 0.0), ("bthrow", -1.0, 0.0), ("uthrow", 0.0, 1.0), ("dthrow", 0.0, -1.0) })
            {
                var w = World();
                var a = w.fighters[0];
                var v = w.fighters[1];
                w.DevPlace(1, a.x + 9, -1);
                Tap(w, I(0, 0, Btn.Grab));
                Run(w, 20);
                if (a.grabPartner < 0) return "the grab missed (" + a.state + ")";
                Tap(w, I(0, 0, Btn.Attack));
                Run(w, 22);
                if (v.percent <= 0) return "the pummel did nothing";
                double p = v.percent;
                Tap(w, I(x * a.facing, y));
                if (a.move != name) return name + " came out as " + a.move;
                Run(w, 70);
                if (v.percent <= p) return name + " did no damage";
                if (a.grabPartner >= 0) return name + " never let go";
            }
            return null;
        }

        // Super 1's barrage, super 2's walls (held, then launched by the slam), and the Final Smash's dome and last clap.
        public static string SupersAndFinal()
        {
            foreach (var bars in new[] { 1, 2 })
            {
                var w = World(c => { c.surge = true; c.supers = true; });
                var a = w.fighters[0];
                var v = w.fighters[1];
                w.DevPlace(1, a.x + 28, -1);
                a.surge = SimWorld.SurgeBar * (bars + 0.1);
                Tap(w, I(0, 0, Btn.Amp | Btn.Grab));
                if (a.move != "super" + bars) return bars + " bars played " + a.move;
                bool held = false;
                double most = 0;
                for (int k = 0; k < 190; k++) { Run(w, 1); held |= v.psyHold > 0; most = Math.Max(most, Math.Abs(v.x - a.x) + Math.Abs(v.y - a.y)); }
                if (bars == 2 && !held) return "the sound walls didn't lock them";
                if (v.percent < 20) return "super " + bars + " did only " + v.percent;
                if (most < 40) return "super " + bars + " never sent them off (" + most + ")";
            }
            // the full meter: the dome holds whoever's in it, and the last clap sends them off
            var w3 = World(c => { c.surge = true; c.supers = true; });
            var me = w3.fighters[0];
            var foe = w3.fighters[1];
            w3.DevPlace(1, me.x + 40, -1);
            me.surge = 100;
            Tap(w3, I(0, 0, Btn.Amp | Btn.Grab));
            double far = 0;
            bool played = false;
            for (int k = 0; k < 330; k++) { Run(w3, 1); played |= me.move == "breaker"; if (foe.state != FState.KO) far = Math.Max(far, Math.Abs(foe.x - me.x) + Math.Abs(foe.y - me.y)); }
            if (!played) return "the full meter didn't play the Final Smash (" + me.move + ")";
            if (foe.stocks == 3 && foe.percent < 30) return "the Final Smash did only " + foe.percent;
            if (foe.stocks == 3 && far < 70) return "its last clap didn't send them off (" + far + ")";
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            if (!GameData.Characters.ContainsKey("echo")) yield break;
            yield return ("echo: five jumps", FiveJumps);
            yield return ("echo: neutral air's field turns shots round, then recharges", Field);
            yield return ("echo: the sonar disc comes home, pulling them in", DiscComesHome);
            yield return ("echo: resonance beams both ways, stronger held", Resonance);
            yield return ("echo: every attack reaches someone", EveryAttackReaches);
            yield return ("echo: dash attack bumps, or flops on a miss", BumpOrBellyFlop);
            yield return ("echo: grabs, pummel and four throws", GrabsAndThrows);
            yield return ("echo: supers catch and launch, and so does the Final Smash", SupersAndFinal);
        }
    }
}
