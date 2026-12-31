// =============================================================================
// SimChecks.cs - frame-level mechanics checks for the C# sim (the game's master
// simulation), plus the character move checks in MoveChecks.cs. Each returns null
// on success or a failure message.
// Shared by the Unity EditMode tests and the standalone .NET runner.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class SimChecks
    {
        static SimWorld World(string stage = "finalline", string p1 = "vanta", string p2 = "vanta")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true };
            cfg.players.Add(new PlayerConfig { charId = p1 });
            cfg.players.Add(new PlayerConfig { charId = p2 });
            return SimWorld.Create(cfg);
        }

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        static void Run(SimWorld w, InputFrame p1, int n = 1)
        {
            var arr = new[] { p1, InputFrame.Neutral };
            for (int i = 0; i < n; i++) w.Step(arr);
        }

        public static string JumpSquat()
        {
            var w = World();
            var f = w.fighters[0];
            Run(w, I(0, 0, Btn.Jump));
            if (f.state != FState.JUMP_SQUAT || f.stateFrame != 1) return "frame 1 " + f.state;
            Run(w, I(0, 0, Btn.Jump), 2);
            if (f.state != FState.JUMP_SQUAT || !f.grounded) return "should still squat on frame 3";
            Run(w, I(0, 0, Btn.Jump));
            if (f.state != FState.AIR || f.grounded) return "airborne on frame 4, got " + f.state;
            return null;
        }

        // Jump held for `held` frames (from the press), then let go.
        static double Peak(SimWorld w, Fighter f, int held)
        {
            for (int i = 0; i < 4; i++) Run(w, i < held ? I(0, 0, Btn.Jump) : I());
            double peak = f.y;
            for (int i = 4; i < 124 && !f.grounded; i++)
            {
                Run(w, i < held ? I(0, 0, Btn.Jump) : I());
                peak = Math.Max(peak, f.y);
            }
            return peak;
        }

        public static string HopHeights()
        {
            var w = World();
            double sh = Peak(w, w.fighters[0], 1);
            w = World();
            double fh = Peak(w, w.fighters[0], 60);
            if (Math.Abs(sh - 16.2) > 1.5) return "short hop " + sh;
            if (Math.Abs(fh - 33.6) > 1.5) return "full hop " + fh;
            // jump height by how long it's held: let go just after takeoff = a short hop, partway = between
            w = World();
            double tap = Peak(w, w.fighters[0], 5);
            if (Math.Abs(tap - sh) > 1.5) return "a quick tap jumped " + tap.ToString("0.0") + " (short hop " + sh.ToString("0.0") + ")";
            w = World();
            double mid = Peak(w, w.fighters[0], 12);
            if (mid < sh + 3 || mid > fh - 3) return $"half-held jump {mid:0.0} isn't between {sh:0.0} and {fh:0.0}";
            return null;
        }

        public static string DashDance()
        {
            var w = World();
            var f = w.fighters[0];
            Run(w, I(1));
            if (f.state != FState.DASH || f.facing != 1) return "dash right";
            Run(w, I(1), 2);
            Run(w, I(-1));
            if (f.state != FState.DASH || f.facing != -1 || f.stateFrame != 1) return "dash dance left";
            var def = GameData.Character("vanta");
            Run(w, I(-1), def.dashFrames + 2);
            if (f.state != FState.RUN) return "run, got " + f.state;
            Run(w, I());
            if (f.state != FState.SKID) return "skid, got " + f.state;
            return null;
        }

        public static string KnockbackFormula()
        {
            double kb = Combat.ComputeKnockback(0, 30, 100, 50, 10, 100);
            double expected = ((50.0 / 10 + (50.0 * 10) / 20) * 1 * 1.4 + 18) * 1 + 30;
            return Math.Abs(kb - expected) < 1e-9 ? null : $"kb {kb} != {expected}";
        }

        public static string RollbackSnapshot()
        {
            var w = World("circuit", "zeph", "brik");
            var cpus = new[] { new CpuController(0, 8, 5), new CpuController(1, 8, 6) };
            var inp = new InputFrame[2];
            var log = new List<InputFrame[]>();
            for (int t = 0; t < 900; t++)
            {
                inp[0] = cpus[0].Think(w);
                inp[1] = cpus[1].Think(w);
                w.Step(inp);
            }
            var snap = w.Clone();
            for (int t = 0; t < 900; t++)
            {
                inp[0] = cpus[0].Think(w);
                inp[1] = cpus[1].Think(w);
                log.Add((InputFrame[])inp.Clone());
                w.Step(inp);
            }
            foreach (var frame in log) snap.Step(frame);
            for (int i = 0; i < 2; i++)
                if (snap.fighters[i].x != w.fighters[i].x || snap.fighters[i].percent != w.fighters[i].percent || snap.fighters[i].state != w.fighters[i].state)
                    return "rollback diverged for P" + (i + 1);
            return null;
        }

        // Hit events carry what landed them (the view's hit reactions, sparks and impact sounds read them):
        // a jab, an aerial, a projectile and a charged smash each say so; a launch into a wall bounces with an event.
        public static string HitEventsDescribeTheAttack()
        {
            SimEvent Hit(SimWorld w, Func<int, InputFrame> p1, int frames)
            {
                for (int i = 0; i < frames; i++)
                {
                    Run(w, p1(i));
                    foreach (var e in w.events) if (e.type == "hit" && e.port == 1) return e;
                }
                return null;
            }
            SimWorld Close(double gap)
            {
                var w = World();
                w.fighters[0].x = w.fighters[0].prevX = 0;
                w.fighters[1].x = w.fighters[1].prevX = gap;
                return w;
            }

            var jab = Hit(Close(9), i => i == 0 ? I(0, 0, Btn.Attack) : I(), 20);
            if (jab == null || jab.move != "jab1" || jab.moveChar != "vanta" || jab.projectile || jab.aerial || !jab.grounded || jab.dir != 1 || jab.hitbox < 0)
                return "jab hit event: " + (jab == null ? "no hit" : $"{jab.move} {jab.moveChar} proj={jab.projectile} air={jab.aerial} grounded={jab.grounded} dir={jab.dir} hb={jab.hitbox}");

            var wa = Close(6);
            var a = wa.fighters[0];
            a.y = a.prevY = 6;
            a.grounded = false;
            a.EnterState(FState.AIR);
            var nair = Hit(wa, i => i == 0 ? I(0, 0, Btn.Attack) : I(), 30);
            if (nair == null || nair.move != "nair" || !nair.aerial) return "nair hit event: " + (nair == null ? "no hit" : nair.move + " aerial=" + nair.aerial);

            var shot = Hit(Close(60), i => i == 0 ? I(0, 0, Btn.Special) : I(), 90);
            if (shot == null || shot.move != "proj:bolt" || !shot.projectile || shot.moveChar != "vanta") return "projectile hit event: " + (shot == null ? "no hit" : shot.move + " proj=" + shot.projectile);

            // forward smash held 70 frames (charging from frame 12, 120 to a full charge: smashes hold twice as long), then let go
            var smash = Hit(Close(10), i => i < 70 ? I(1, 0, Btn.Attack) : I(), 140);
            if (smash == null || smash.move != "fsmash" || smash.charge < 0.25 || smash.charge > 1) return "charged smash hit event: " + (smash == null ? "no hit" : smash.move + " charge=" + smash.charge);

            // launched sideways into the side of the stage (below the lip): bounced off, with a wallBounce event
            var ww = World();
            var v = ww.fighters[0];
            v.x = v.prevX = -95;
            v.y = v.prevY = -18;
            v.grounded = false;
            v.groundId = -1;
            v.EnterState(FState.HITSTUN);
            v.hitstun = 30;
            v.tumble = true;
            v.kbx = 3;
            bool bounced = false;
            for (int i = 0; i < 6 && !bounced; i++)
            {
                Run(ww, I());
                foreach (var e in ww.events) if (e.type == "wallBounce" && e.port == 0) bounced = true;
            }
            if (!bounced || v.kbx >= 0) return $"no wall bounce (kbx {v.kbx:0.00}, x {v.x:0.0})";
            return null;
        }

        // Hitlag: 4 + 0.43 x damage (two thirds of Smash's), with a little extra for each point of a heavy hit's damage over 14.
        public static string HeavyHitlag()
        {
            if (Combat.HitlagFrames(5, 1) != 6) return "5% hit: " + Combat.HitlagFrames(5, 1) + " frames (want 6)";
            if (Combat.HitlagFrames(14, 1) != 10) return "14% hit: " + Combat.HitlagFrames(14, 1) + " frames (want 10)";
            if (Combat.HitlagFrames(20, 1) != 14) return "20% hit: " + Combat.HitlagFrames(20, 1) + " frames (want 14)";
            if (Combat.HitlagFrames(60, 1) != (int)Mech.HITLAG_MAX) return "60% hit not capped: " + Combat.HitlagFrames(60, 1);
            return null;
        }

        // A level 9 CPU standing back from a forward smash swung at empty air punishes it before it's over far more
        // often than a level 1 CPU does. (The CPU only starts thinking once the smash's hitbox is gone.)
        static int Punished(int level)
        {
            int n = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var w = World();
                var me = w.fighters[0];
                var cpuF = w.fighters[1];
                me.x = me.prevX = 0;
                me.facing = 1;
                cpuF.x = cpuF.prevX = -28;
                cpuF.facing = 1;
                var cpu = new CpuController(1, level, seed);
                Run(w, I(1, 0, Btn.Attack));
                while (me.state == FState.ATTACK && me.stateFrame < 18) Run(w, I());
                bool hit = false;
                while (me.state == FState.ATTACK && !hit)
                {
                    w.Step(new[] { I(), cpu.Think(w) });
                    foreach (var e in w.events) if (e.type == "hit" && e.port == 0 && e.attacker == 1) hit = true;
                }
                if (hit) n++;
            }
            return n;
        }

        public static string CpuPunishesWhiffs()
        {
            int hi = Punished(9), lo = Punished(1);
            if (hi < 12 || hi < lo + 5) return $"level 9 punished {hi}/20 whiffed smashes, level 1 {lo}/20";
            return null;
        }

        // Walk speed by stick tilt: a slow creep just past the deadzone, finer slow walks on slight tilts, the keyboard's
        // walk key (0.6) and anything above it exactly as fast as before, and never slower for more tilt.
        public static string WalkCurve()
        {
            double creep = Actions.WalkFraction(Mech.STICK_WALK_MIN);
            if (Math.Abs(creep - Mech.WALK_CREEP) > 1e-9) return $"just past the deadzone: {creep:0.000} (want {Mech.WALK_CREEP})";
            foreach (var t in new[] { 0.6, 0.7, 0.79, 1.0 })
                if (Math.Abs(Actions.WalkFraction(t) - t) > 1e-9) return $"tilt {t}: {Actions.WalkFraction(t):0.000} (want {t})";
            if (Actions.WalkFraction(0.35) >= 0.35 * 0.85) return $"slight tilt 0.35 walks at {Actions.WalkFraction(0.35):0.000}: not slower than before";
            double prev = -1;
            for (double t = Mech.STICK_WALK_MIN; t <= 1.0001; t += 0.01)
            {
                double v = Actions.WalkFraction(t);
                if (v < prev - 1e-9) return $"walk speed drops at tilt {t:0.00}";
                prev = v;
            }
            return null;
        }

        // --- Launches ------------------------------------------------------------------------------------------------
        // One launch of `kb` at `angle` (degrees, no DI) given to P1 in the air at (x, y): where they are each frame
        // (index 0 = the launch frame) until they land, are KO'd or `frames` pass. stick: held from the frame after the
        // launch (aerial DI).
        public class Flight
        {
            public List<(double x, double y)> path = new List<(double, double)>();
            public int hitstun, peakFrame, landFrame = -1, koFrame = -1;
            public double speed, scale, peakY, gravity, fallCap;
            public List<(double kbx, double kby, double vx)> kb = new List<(double, double, double)>();
            public List<double> vy = new List<double>();
        }

        public static Flight Fly(string stage, string ch, double kb, double angle, double x = 0, double y = 60, int frames = 400,
                                 double stickX = 0, double stickY = 0)
        {
            var w = World(stage, ch, ch);
            var f = w.fighters[0];
            var o = w.fighters[1];
            int main = 0; // the main floor (the widest solid one)
            for (int i = 0; i < w.Stage.surfaces.Count; i++)
                if (w.Stage.surfaces[i].solid && w.Stage.surfaces[i].x2 - w.Stage.surfaces[i].x1 > w.Stage.surfaces[main].x2 - w.Stage.surfaces[main].x1) main = i;
            o.x = o.prevX = w.Stage.surfaces[main].x1 + 6; // (out of the way, at the far left)
            f.x = f.prevX = x;
            f.y = f.prevY = y;
            f.grounded = y == 0; // (y 0: standing on the floor, so a weak hit slides them along it)
            f.groundId = f.grounded ? main : -1;
            f.vx = f.vy = 0;
            f.EnterState(FState.HITSTUN);
            f.pendingLaunch = new PendingLaunch { kb = kb, angle = angle, sdi = 0 };
            Combat.ApplyLaunch(w, f);
            var def = GameData.Character(ch);
            var fl = new Flight { hitstun = f.hitstun, speed = SimMath.Hypot(f.kbx, f.kby), scale = f.launchScale, peakY = f.y,
                                  gravity = def.gravity, fallCap = def.maxFall };
            fl.path.Add((f.x, f.y));
            fl.kb.Add((f.kbx, f.kby, f.vx));
            fl.vy.Add(f.vy);
            int stocks = f.stocks;
            for (int i = 1; i <= frames; i++)
            {
                Run(w, I(stickX, stickY));
                if (f.stocks != stocks || f.state == FState.KO) { fl.koFrame = i; break; }
                fl.path.Add((f.x, f.y));
                fl.kb.Add((f.kbx, f.kby, f.vx));
                fl.vy.Add(f.vy);
                if (f.y > fl.peakY) { fl.peakY = f.y; fl.peakFrame = i; }
                if (f.grounded) { fl.landFrame = i; break; }
            }
            return fl;
        }

        // The same launch with the speed-up turned off (plain Smash knockback, as it was before).
        static Flight FlyPlain(string stage, string ch, double kb, double angle, double x = 0, double y = 60)
        {
            double was = Mech.LAUNCH_BURST_MAX;
            Mech.LAUNCH_BURST_MAX = 1;
            try { return Fly(stage, ch, kb, angle, x, y); }
            finally { Mech.LAUNCH_BURST_MAX = was; }
        }

        // A launch's knockback alone covers the same distance however fast it plays out (KO percents don't move), and a
        // sped-up one stops that many times sooner.
        public static string LaunchKeepsDistance()
        {
            foreach (double kb in new[] { 120.0, 200, 300 })
            {
                double s = Combat.LaunchScale(kb);
                (double dist, int frames) Run1(double scale)
                {
                    var f = World().fighters[0];
                    f.kbx = kb * Mech.LAUNCH_SPEED_MULT * scale;
                    f.kby = 0;
                    f.launchScale = scale;
                    double d = 0;
                    int n = 0;
                    while ((f.kbx != 0 || f.kby != 0) && n < 1000) { d += f.kbx; Physics.DecayLaunch(f); n++; }
                    return (d, n);
                }
                var plain = Run1(1);
                var fast = Run1(s);
                if (Math.Abs(fast.dist - plain.dist) > plain.dist * 0.02) return $"kb {kb}: {fast.dist:0.0} units sped up vs {plain.dist:0.0} plain";
                if (Math.Abs(plain.frames / (double)fast.frames - s) > 0.08) return $"kb {kb}: {fast.frames} frames vs {plain.frames} plain (speed-up {s:0.00})";
            }
            if (Combat.LaunchScale(Mech.TUMBLE_THRESHOLD - 1) != 1) return "a launch below tumble is sped up";
            if (Combat.LaunchScale(Mech.LAUNCH_BURST_FULL + 100) != Mech.LAUNCH_BURST_MAX) return "the speed-up isn't capped";
            return null;
        }

        // A hard launch flies the arc a plain one would, sooner: the same point of it on the same share of the flight, its
        // hitstun shorter by the speed-up; a weak (combo) hit isn't touched.
        public static string LaunchSameArcSooner()
        {
            foreach (var (st, ch, y0) in new[] { ("testfloor", "vanta", 60.0), ("finalline", "vanta", 30.0) })
            {
                var weak = Fly(st, ch, 60, 45, 0, y0);
                if (weak.scale != 1 || weak.hitstun != (int)Math.Floor(60 * Mech.HITSTUN_MULT)) return $"{ch}: a weak hit changed (x{weak.scale:0.00}, {weak.hitstun} hitstun)";
                var plain = FlyPlain(st, ch, 210, 60, 0, y0);
                var fast = Fly(st, ch, 210, 60, 0, y0);
                double s = fast.scale;
                if (s < 1.3) return $"{ch}: a 210 launch only sped up x{s:0.00}";
                if (fast.hitstun != (int)Math.Floor(210 * Mech.HITSTUN_MULT / s)) return $"{ch}: hitstun {fast.hitstun}, want {Math.Floor(210 * Mech.HITSTUN_MULT / s)}";
                if (Math.Abs(fast.speed - 210 * Mech.LAUNCH_SPEED_MULT * s) > 1e-6) return $"{ch}: left at {fast.speed:0.00}";
                int end = Math.Min(plain.hitstun, plain.path.Count - 1);
                double reach = Math.Max(1, SimMath.Hypot(plain.path[end].x - plain.path[0].x, plain.path[end].y - plain.path[0].y));
                for (int k = 1; k < fast.hitstun && k < fast.path.Count; k++)
                {
                    int j = (int)Math.Round(k * s);
                    if (j >= plain.path.Count) break;
                    double off = SimMath.Hypot(fast.path[k].x - plain.path[j].x, fast.path[k].y - plain.path[j].y);
                    if (off > reach * 0.05) return $"{ch}: frame {k} is {off:0.0} off the plain arc's frame {j} (of {reach:0} flown)";
                }
                if (fast.peakFrame > plain.peakFrame / 1.3) return $"{ch}: peaked on frame {fast.peakFrame} (plain {plain.peakFrame})";
            }
            return null;
        }

        // Aerial DI: the stick held across a launch bends it, up to LAUNCH_BEND_MAX, without speeding it up, and doesn't
        // steer them (no drift of their own while the launch carries them).
        public static string LaunchBends()
        {
            var straight = Fly("testfloor", "vanta", 200, 45, -100, 60, 40);
            var bent = Fly("testfloor", "vanta", 200, 45, -100, 60, 40, 0, -1); // stick down: flattens it (clockwise)
            var steep = Fly("testfloor", "vanta", 200, 45, -100, 60, 40, -1, 0); // stick back: steepens it
            for (int i = 1; i < 40; i++)
            {
                var (bx, by, bvx) = bent.kb[i];
                var (sx, sy, _) = straight.kb[i];
                if (Math.Abs(SimMath.Hypot(bx, by) - SimMath.Hypot(sx, sy)) > 1e-6) return $"frame {i}: bending changed the launch speed";
                if (bvx != 0 || steep.kb[i].vx != 0) return $"frame {i}: drifting {bvx:0.00} / {steep.kb[i].vx:0.00} while launched";
            }
            double a0 = Math.Atan2(straight.kb[39].kby, straight.kb[39].kbx) * 180 / Math.PI;
            double a1 = Math.Atan2(bent.kb[39].kby, bent.kb[39].kbx) * 180 / Math.PI;
            double a2 = Math.Atan2(steep.kb[39].kby, steep.kb[39].kbx) * 180 / Math.PI;
            if (Math.Abs(a1 - (a0 - Mech.LAUNCH_BEND_MAX)) > 0.01) return $"held down: {a1:0.0}°, want {a0 - Mech.LAUNCH_BEND_MAX:0.0}° (capped)";
            if (Math.Abs(a2 - (a0 + Mech.LAUNCH_BEND_MAX)) > 0.01) return $"held back: {a2:0.0}°, want {a0 + Mech.LAUNCH_BEND_MAX:0.0}°";
            double a5 = Math.Atan2(bent.kb[5].kby, bent.kb[5].kbx) * 180 / Math.PI;
            if (a0 - a5 > 5 * Mech.LAUNCH_BEND_RATE * 0.75 + 0.01) return $"bent {a0 - a5:0.0}° in 5 frames: too fast to be a bend";
            return null;
        }

        // A broken shield stuns them for 5 seconds from the moment it shatters: popped up into the air (twice as high as the
        // old 3.4 pop sent them), then dizzy on the floor.
        public static string ShieldBreakStun()
        {
            foreach (var (st, ch) in new[] { ("finalline", "vanta"), ("testfloor", "vanta") })
            {
                double Peak(double vy)
                {
                    var pw = World(st, ch, ch);
                    var pf = pw.fighters[0];
                    double keep = Mech.SHIELD_BREAK_VY, y0 = pf.y, top = pf.y;
                    Mech.SHIELD_BREAK_VY = vy;
                    Actions.ShieldBreak(pw, pf);
                    Mech.SHIELD_BREAK_VY = keep;
                    for (int k = 0; k < 200; k++) { Run(pw, I()); top = Math.Max(top, pf.y); }
                    return top - y0;
                }
                double rise = Peak(Mech.SHIELD_BREAK_VY), old = Peak(3.4);
                if (Math.Abs(rise / old - 2) > 0.2) return $"{ch}: popped up {rise:0.0}, {rise / old:0.00}x the old {old:0.0} (want 2x)";
                var w = World(st, ch, ch);
                var f = w.fighters[0];
                Actions.ShieldBreak(w, f);
                int frames = 0, dizzy = 0;
                for (; frames < 700 && f.state != FState.IDLE; frames++)
                {
                    Run(w, I());
                    if (f.state == FState.DIZZY) dizzy++;
                }
                if (Math.Abs(frames - 300) > 2) return $"{ch}: stunned {frames} frames, want 300";
                if (dizzy < 120) return $"{ch}: only {dizzy} of them dizzy";
            }
            return null;
        }

        // --- Perfect shield (parry), as in Smash Ultimate -------------------------------------------------------------
        // Both players' inputs for a tick; the tick's first event of `type` for `port` (or null).
        static SimEvent Step2(SimWorld w, InputFrame p1, InputFrame p2, string type = null, int port = -1)
        {
            w.Step(new[] { p1, p2 });
            if (type != null) foreach (var e in w.events) if (e.type == type && e.port == port) return e;
            return null;
        }

        // Two vantas face to face, close enough to jab.
        static SimWorld Duel()
        {
            var w = World();
            var a = w.fighters[0];
            var v = w.fighters[1];
            a.x = a.prevX = v.x - 14;
            a.facing = 1;
            v.facing = -1;
            return w;
        }

        // A tapped shield is up 3 frames, then letting go takes 11, the first 6 of them a parry. Held, it drops the frame
        // it's let go. A jump cancels the drop at any point.
        public static string PerfectShieldFrames()
        {
            var w = World();
            var f = w.fighters[0];
            for (int k = 1; k <= 15; k++)
            {
                Run(w, k == 1 ? I(0, 0, Btn.Shield) : I());
                var want = k <= 3 ? FState.SHIELD : k <= 14 ? FState.SHIELD_DROP : FState.IDLE;
                if (f.state != want) return $"tapped shield: frame {k} {f.state} {f.stateFrame}, want {want}";
                if (k >= 4 && k <= 14 && f.stateFrame != k - 3) return $"tapped shield: frame {k} is drop frame {f.stateFrame}, want {k - 3}";
            }
            w = World();
            f = w.fighters[0];
            Run(w, I(0, 0, Btn.Shield), 20);
            Run(w, I());
            if (f.state != FState.SHIELD_DROP || f.stateFrame != 1) return $"held shield let go: {f.state} {f.stateFrame}, want the drop's first frame";
            Run(w, I(), 6);
            Run(w, I(0, 0, Btn.Jump));
            if (f.state != FState.JUMP_SQUAT) return "a jump didn't cancel the shield drop: " + f.state;
            return null;
        }

        // The jab on a held shield, then the same jab parried (the shield let go 2 frames before it lands): the attacker
        // freezes 16 frames longer, the parrier 8 longer, the shield is mended and the Surge Meter fed; a jump pressed early in the freeze
        // comes out the frame it ends, 8 frames before the attacker can move.
        public static string ParryFreeze()
        {
            var w = Duel();
            var a = w.fighters[0];
            var v = w.fighters[1];
            var jab = I(0, 0, Btn.Attack);
            int hitAt = -1;
            for (int k = 0; k < 60 && hitAt < 0; k++)
                if (Step2(w, k == 10 ? jab : I(), I(0, 0, Btn.Shield), "shieldHit", 1) != null) hitAt = k;
            if (hitAt < 0) return "the jab never met the shield";
            int aShield = a.hitlag, vShield = v.hitlag;

            w = Duel();
            a = w.fighters[0];
            v = w.fighters[1];
            double hp = 0;
            SimEvent parry = null;
            for (int k = 0; k <= hitAt; k++)
            {
                if (k == hitAt) hp = v.shieldHP;
                parry = Step2(w, k == 10 ? jab : I(), k < hitAt - 2 ? I(0, 0, Btn.Shield) : I(), "parry", 1);
            }
            if (parry == null) return $"letting go 2 frames before the jab didn't parry it: {v.state} {v.stateFrame}";
            if (a.hitlag - aShield != 16) return $"attacker frozen {a.hitlag} (on a shield {aShield}): want 16 more";
            if (v.hitlag - vShield != 8) return $"parrier frozen {v.hitlag} (on a shield {vShield}): want 8 more";
            if (v.shieldHP < Math.Min(Mech.SHIELD_MAX, hp + Mech.PARRY_SHIELD) - 1e-6) return $"the parry left the shield at {v.shieldHP:0.00} (from {hp:0.00})";
            int freeV = -1, freeA = -1;
            for (int k = 1; k < 80 && (freeV < 0 || freeA < 0); k++)
            {
                int aBefore = a.hitlag;
                Step2(w, I(), k == 3 ? I(0, 0, Btn.Jump) : I());
                if (freeV < 0 && v.state != FState.PARRY)
                {
                    freeV = k;
                    if (v.state != FState.JUMP_SQUAT) return $"the jump pressed in the parry's freeze didn't come out (out of it: {v.state})";
                }
                if (freeA < 0 && aBefore == 0) freeA = k;
            }
            if (freeA - freeV != 8) return $"the parrier moved {freeA - freeV} frames before the attacker, want 8";
            return null;
        }

        // Out of shieldstun the shield is held 4 frames more before a shield grab or a let-go starts; a jump out of it
        // comes out at once.
        public static string ShieldstunLock()
        {
            var jab = I(0, 0, Btn.Attack);
            var hold = I(0, 0, Btn.Shield);
            // when the stun ends (the shield back up out of it)
            var w = Duel();
            var v = w.fighters[1];
            int end = -1;
            bool stunned = false;
            for (int k = 0; k < 90 && end < 0; k++)
            {
                Step2(w, k == 10 ? jab : I(), hold);
                if (v.state == FState.SHIELD_STUN) stunned = true;
                else if (stunned && v.state == FState.SHIELD) end = k;
            }
            if (end < 0) return "never stunned on the shield";
            foreach (var (label, p2, want, at) in new[] { ("grab", I(0, 0, Btn.Shield | Btn.Grab), FState.GRAB, end + 4), ("let go", I(), FState.SHIELD_DROP, end + 4),
                                                         ("jump", I(0, 0, Btn.Shield | Btn.Jump), FState.JUMP_SQUAT, end) })
            {
                w = Duel();
                v = w.fighters[1];
                int got = -1;
                for (int k = 0; k < 90 && got < 0; k++)
                {
                    var input = k < end - 1 ? hold : k == end - 1 ? p2 : label == "let go" ? I() : hold;
                    Step2(w, k == 10 ? jab : I(), input);
                    if (v.state == want) got = k;
                }
                if (got != at) return $"{label} out of shieldstun on frame {got - end} after it, want {at - end}";
            }
            return null;
        }

        // A counter move flashes the moment it's pressed (counterReady on its first frame).
        public static string CounterFlashOnPress()
        {
            var w = World("finalline", "vanta", "brik");
            if (Step2(w, I(0, -1, Btn.Special), I(), "counterReady", 0) == null)
                return "no counterReady on the first frame of Vanta's down special (counter): " + w.fighters[0].state + " " + w.fighters[0].move;
            return null;
        }

        // Falling flat on the floor sends a floorSlam (the view's floor slam burst): a broken shield's landing, a tumble landing
        // with no tech, a down throw on the ground.
        public static string FloorSlams()
        {
            // a broken shield: flipped up, then flat on the floor
            var w = World();
            var f = w.fighters[0];
            Actions.ShieldBreak(w, f);
            bool slam = false;
            for (int k = 0; k < 200 && f.state != FState.DIZZY; k++) slam |= Step2(w, I(), I(), "floorSlam", 0) != null;
            if (f.state != FState.DIZZY) return "the broken shield never landed";
            if (!slam) return "no slam as the broken shield landed";
            // tumbling into the floor, no tech
            w = World();
            f = w.fighters[0];
            f.y += 25;
            f.grounded = false;
            f.groundId = -1;
            f.EnterState(FState.TUMBLE);
            f.vy = -2;
            slam = false;
            for (int k = 0; k < 120 && !f.grounded; k++) slam |= Step2(w, I(), I(), "floorSlam", 0) != null;
            if (f.state != FState.KNOCKDOWN) return "a tumble into the floor didn't knock them down: " + f.state;
            if (!slam) return "no slam on a knockdown";
            // a down throw
            w = Duel();
            var a = w.fighters[0];
            SimEvent thrown = null;
            Step2(w, I(0, 0, Btn.Grab), I());
            for (int k = 0; k < 40 && a.state != FState.GRAB_HOLD; k++) Step2(w, I(), I());
            if (a.state != FState.GRAB_HOLD) return "the grab for the down throw missed: " + a.state;
            for (int k = 0; k < 90 && thrown == null; k++) thrown = Step2(w, k < 10 ? I(0, -1) : I(), I(), "floorSlam", 1); // (held down until the grab can throw)
            if (thrown == null || thrown.attacker != 0) return "no slam on a down throw: " + a.state + " " + a.move;
            return null;
        }

        // The finishing-blow cinematic only plays for the KO that ends the match: a fighter's last stock with one side left.
        public static string KoEndsMatch()
        {
            var w = World();
            if (w.KoWouldEndMatch(1)) return "a KO with stocks left would end it";
            w.fighters[1].stocks = 1;
            if (!w.KoWouldEndMatch(1)) return "a last-stock KO in a 1v1 wouldn't end it";
            var cfg = new WorldConfig { stageId = "finalline", seed = 1, stocks = 1, skipCountdown = true };
            for (int i = 0; i < 3; i++) cfg.players.Add(new PlayerConfig { charId = "vanta" });
            var w3 = SimWorld.Create(cfg);
            if (w3.KoWouldEndMatch(2)) return "a KO with two others still standing would end it";
            w3.fighters[1].stocks = 0;
            if (!w3.KoWouldEndMatch(2)) return "the last KO of three wouldn't end it";
            return null;
        }

        // Whoever's hit launches exactly their hitlag (as it stands on the hit's tick) later: the finishing blow's cinematic
        // counts on it to have them launch FinishTime after the hit (GameLoop.StartFinish freezes for all but that).
        public static string LaunchAfterHitlag()
        {
            var w = Duel();
            var v = w.fighters[1];
            v.percent = 120;
            int hitAt = -1, lag = 0;
            for (int k = 0; k < 40 && hitAt < 0; k++)
                if (Step2(w, k == 0 ? I(0, 0, Btn.Attack) : I(), I(), "hit", 1) != null) { hitAt = k; lag = v.hitlag; }
            if (hitAt < 0) return "the jab missed";
            if (lag <= 0) return "no hitlag on the hit";
            for (int k = hitAt + 1; k < hitAt + 60; k++)
                if (Step2(w, I(), I(), "launch", 1) != null)
                    return k - hitAt == lag ? null : "launched " + (k - hitAt) + " ticks after the hit, its hitlag was " + lag;
            return "never launched";
        }

        // The test matrix (SimTests --launch-matrix): low / mid / high knockback at shallow, diagonal and steep angles, before
        // (plain knockback) and after (sped up), for a big fighter on a big stage and a small one on a small stage.
        public static string LaunchMatrix()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var (st, ch, y0) in new[] { ("testfloor", "vanta", 0.0), ("finalline", "vanta", 0.0) })
            {
                var def = GameData.Character(ch);
                sb.AppendLine($"{def.name} on {st} (gravity {def.gravity}, max fall {def.maxFall}; from the middle of the stage, standing)");
                sb.AppendLine("  kb   angle | speed  (before)  x    | hitstun (before) | peak@frame (before)     | lands / KO (before)");
                foreach (var (label, kb) in new[] { ("low", 60.0), ("mid", 130.0), ("high", 230.0) })
                    foreach (double ang in new[] { 20.0, 45.0, 80.0 })
                    {
                        var p = FlyPlain(st, ch, kb, ang, 0, y0);
                        var n = Fly(st, ch, kb, ang, 0, y0);
                        string End(Flight f) => f.koFrame >= 0 ? "KO@" + f.koFrame : f.landFrame >= 0 ? "f" + f.landFrame : "-";
                        sb.AppendLine($"  {kb,3} {ang,3}°{(ang == 20 ? " shallow " : ang == 45 ? " diagonal" : " steep   ")}| {n.speed,5:0.00} ({p.speed,5:0.00}) x{n.scale:0.00} | {n.hitstun,4}   ({p.hitstun,4})   " +
                                      $"| {n.peakY - y0,5:0}@{n.peakFrame,-4}({p.peakY - y0,5:0}@{p.peakFrame,-4}) | {End(n),-7}({End(p)})");
                    }
                sb.AppendLine();
            }
            return sb.ToString();
        }


        // --- Jostling (SimWorld.PushFighters) ---------------------------------------------------------------------------
        static SimWorld Pile(params (string id, double x, int facing)[] who)
        {
            var cfg = new WorldConfig { stageId = "thefinalline", seed = 1, stocks = 3, skipCountdown = true };
            foreach (var p in who) cfg.players.Add(new PlayerConfig { charId = p.id });
            var w = SimWorld.Create(cfg);
            for (int i = 0; i < who.Length; i++)
            {
                w.fighters[i].x = w.fighters[i].prevX = who[i].x;
                w.fighters[i].facing = who[i].facing;
            }
            return w;
        }

        static void Drive(SimWorld w, int n, params double[] sticks)
        {
            var inp = new InputFrame[w.fighters.Count];
            for (int t = 0; t < n; t++)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = i < sticks.Length ? I(sticks[i]) : InputFrame.Neutral;
                w.Step(inp);
            }
        }

        // How far the standing fighter is shoved in `frames` ticks of the other pushing (once they've met), and the pusher's
        // own lead: a check that nobody ended up through anybody along the way.
        static string Shove(string pusher, string stander, double stick, int frames, out double pushed)
        {
            pushed = 0;
            var w = Pile((pusher, -70, 1), (stander, 0, -1));
            var a = w.fighters[0];
            var b = w.fighters[1];
            int met = -1;
            double bx = 0, lastStep = 0;
            for (int t = 0; t < 240; t++)
            {
                double was = b.x;
                Drive(w, 1, stick);
                if (a.x >= b.x) return $"{pusher} went through {stander} (frame {t})";
                if (!a.grounded || !b.grounded) return "someone left the ground";
                if (met < 0 && b.x > 0.01) { met = t; bx = b.x; }
                if (met >= 0)
                {
                    double step = b.x - was;
                    if (step < -0.01) return $"{stander} was shoved backward ({step:0.00}) on frame {t}: jitter";
                    if (t > met + 10 && System.Math.Abs(step - lastStep) > 0.6) return $"the push juddered ({lastStep:0.00} then {step:0.00})";
                    lastStep = step;
                    if (t - met >= frames) { pushed = b.x - bx; return null; }
                }
            }
            return $"{pusher} never reached {stander}";
        }

        // A: running into someone standing still shoves them along at a fraction of the run (Smash: about half), never through.
        // B: walking into them shoves them slower than running.
        public static string JostleRunAndWalk()
        {
            var run = GameData.Character("vanta").runSpeed;
            string err = Shove("vanta", "vanta", 1, 40, out double ran);
            if (err != null) return "run: " + err;
            double rate = ran / 40;
            if (rate < run * 0.3 || rate > run * 0.7) return $"running pushed at {rate:0.00}/frame (run {run:0.00}): wanted 30-70% of it";
            err = Shove("vanta", "vanta", 0.5, 40, out double walked);
            if (err != null) return "walk: " + err;
            if (walked <= 1 || walked >= ran * 0.8) return $"walking pushed {walked:0.0} vs running {ran:0.0}: should be gentler but still push";
            return null;
        }

        // C: two of the same running at each other stop head to head (running in place); neither goes through.
        public static string JostleHeadOn()
        {
            var w = Pile(("vanta", -40, 1), ("vanta", 40, -1));
            var a = w.fighters[0];
            var b = w.fighters[1];
            double mid = 0;
            for (int t = 0; t < 120; t++)
            {
                Drive(w, 1, 1, -1);
                if (a.x >= b.x) return $"they ran through each other on frame {t}";
                if (t == 60) mid = (a.x + b.x) / 2;
            }
            double drift = (a.x + b.x) / 2 - mid;
            if (System.Math.Abs(drift) > 2) return $"an even shoving match drifted {drift:0.0} in a second";
            if (b.x - a.x > 20) return $"they stopped {b.x - a.x:0.0} apart: not touching";
            return null;
        }

        // D: a heavy, strong body (Brik) shoves a light one (Pip) faster than Pip shoves him, and wins a
        // head-on shoving match; the push box and the strength are set apart from the model's size.
        public static string JostleStrength()
        {
            var bm = GameData.Character("brik");
            var hk = GameData.Character("pip");
            if (bm.jostle <= hk.jostle) return $"Brik's jostle {bm.jostle:0.0} isn't above Pip's {hk.jostle:0.0}";
            string err = Shove("brik", "pip", 1, 30, out double big);
            if (err != null) return err;
            err = Shove("pip", "brik", 1, 30, out double small);
            if (err != null) return err;
            if (big <= small * 1.3) return $"Brik shoved Pip {big:0.0}, Pip shoved him {small:0.0}";
            var w = Pile(("brik", -40, 1), ("pip", 40, -1));
            Drive(w, 90, 1, -1);
            double x0 = w.fighters[1].x;
            Drive(w, 30, 1, -1);
            if (w.fighters[1].x <= x0 + 1) return "Brik didn't win the head-on shove";
            if (w.fighters[0].x >= w.fighters[1].x) return "they passed through each other";
            return null;
        }

        // E: in the air nobody's body blocks: a fighter jumping at someone standing goes over and lands on the far side.
        // F: rolling goes through them too.
        public static string JostleAirAndRoll()
        {
            var w = Pile(("vanta", -30, 1), ("rivet", 0, -1));
            var a = w.fighters[0];
            Drive(w, 1, 1);
            var inp = new[] { I(1, 0, Btn.Jump), InputFrame.Neutral };
            w.Step(inp);
            for (int t = 0; t < 80 && !(a.grounded && a.stateFrame > 2 && a.x > 0); t++) Drive(w, 1, 1);
            if (a.x <= w.fighters[1].x) return $"the jump didn't carry over Po (x {a.x:0.0})";
            w = Pile(("vanta", -12, 1), ("rivet", 0, -1));
            a = w.fighters[0];
            w.Step(new[] { InputFrame.Make(0, 0, 0, 0, Btn.Shield), InputFrame.Neutral });
            w.Step(new[] { InputFrame.Make(1, 0, 0, 0, Btn.Shield), InputFrame.Neutral });
            Drive(w, 50);
            if (a.x <= w.fighters[1].x) return $"the roll didn't go through Po (x {a.x:0.0}, state {a.state})";
            return null;
        }

        // Shoved against the ledge: the one standing there stays on the stage, and the pusher still can't get through.
        public static string JostleAtLedge()
        {
            var w = Pile(("zeph", 166, 1), ("vanta", 230, -1));
            var a = w.fighters[0];
            var b = w.fighters[1];
            for (int t = 0; t < 120; t++)
            {
                Drive(w, 1, 1);
                if (!b.grounded) return "the one at the ledge was pushed off it";
                if (a.x >= b.x) return "the runner went through at the ledge";
            }
            var da = GameData.Character("zeph");
            var db = GameData.Character("vanta");
            if (b.x - a.x < (da.jostleW + db.jostleW) * (1 - Mech.JOSTLE_MAX_OVERLAP) - 0.5) return $"they overlap too deep at the ledge ({b.x - a.x:0.0} apart)";
            return null;
        }

        // Four in a row, one running into the line from each end: nobody passes anybody, and nobody gets stuck inside another.
        public static string JostlePile()
        {
            var w = Pile(("zeph", -60, 1), ("rivet", -10, 1), ("vanta", 10, -1), ("pip", 60, -1));
            var f = w.fighters;
            for (int t = 0; t < 150; t++)
            {
                Drive(w, 1, 1, 0, 0, -1);
                for (int i = 0; i + 1 < f.Count; i++)
                    if (f[i].x >= f[i + 1].x) return $"P{i + 1} went through P{i + 2} on frame {t}";
            }
            Drive(w, 60); // let go: they ease apart and settle
            for (int i = 0; i + 1 < f.Count; i++)
            {
                double full = GameData.Character(f[i].charId).jostleW + GameData.Character(f[i + 1].charId).jostleW;
                if (f[i + 1].x - f[i].x < full - 0.5) return $"P{i + 1} and P{i + 2} still overlap after letting go ({f[i + 1].x - f[i].x:0.0} < {full:0.0})";
            }
            return null;
        }

        // The sim runs on a fixed 60 Hz tick whatever the frame rate, and the same inputs give exactly the same pushes.
        public static string JostleDeterministic()
        {
            double Run()
            {
                var w = Pile(("brik", -40, 1), ("zeph", 0, -1), ("rivet", 30, -1));
                Drive(w, 90, 1, 0.5, -1);
                return w.fighters[0].x * 1e6 + w.fighters[1].x * 1e3 + w.fighters[2].x;
            }
            double a = Run(), b = Run();
            return a == b ? null : "two identical runs pushed differently";
        }

        static SimWorld Pair(string p1, string p2, double gap, double percent = 0)
        {
            var cfg = new WorldConfig { stageId = "proving", seed = 1, stocks = 3, skipCountdown = true, movement = 4 }; // (SNAP, the game's own)
            cfg.players.Add(new PlayerConfig { charId = p1 });
            cfg.players.Add(new PlayerConfig { charId = p2 });
            var w = SimWorld.Create(cfg);
            Run(w, I(), 5);
            var a = w.fighters[0];
            var v = w.fighters[1];
            a.x = a.prevX = 0;
            v.x = v.prevX = gap;
            a.y = a.prevY = v.y = v.prevY = 0;
            a.facing = 1;
            v.facing = -1;
            a.grounded = v.grounded = true;
            a.groundId = v.groundId = w.Stage.surfaces.FindIndex(q => q.solid);
            v.percent = percent;
            return w;
        }

        // A down tilt that trips can't keep someone on the floor: one who's already down is popped up by the next, not tripped
        // again. (Darwin, Koko and Kaiser could each repeat it for good, whatever the one on the floor pressed.)
        public static string NoTripLoop()
        {
            int trippers = 0;
            foreach (var c in GameData.Characters)
            {
                var m = c.Value.Move("dtilt");
                if (m == null || !(m.hitboxes.Exists(h => h.trip) || m.events.Exists(e => e.t == "proj" && c.Value.projectiles.TryGetValue(e.id, out var shot) && shot.hitbox.trip))) continue; // (Darwin's peel does it for him)
                trippers++;
                bool popped = false;
                foreach (double gap in new[] { 7.0, 9, 11 })
                    for (int every = 1; every <= 4; every++)
                    {
                        var w = Pair(c.Key, "kaiser", gap);
                        var v = w.fighters[1];
                        for (int t = 0; t < 600; t++)
                        {
                            bool down = Combat.LyingDown(v);
                            Run(w, I(0, -0.5, t % (every + 1) == 0 ? Btn.Attack : 0));
                            foreach (var e in w.events)
                            {
                                if (e.port != v.port || !down) continue;
                                if (e.type == "trip") return c.Key + "'s down tilt tripped someone already down (" + v.percent + "%)";
                                if (e.type == "hit") popped = true;
                            }
                        }
                    }
                if (!popped) return c.Key + "'s down tilt never reached anyone lying down (the check needs new spacing)";
            }
            return trippers >= 3 ? null : "only " + trippers + " down tilts trip";
        }

        // Up throws finish worn-down fighters, not fresh ones: from the middle of the stage, with no steering, nobody is knocked
        // out by one at 60%, and everyone but the heaviest is by 200%.
        public static string UpThrowFinishes()
        {
            foreach (var id in new[] { "darwin", "duddud", "kaiser", "grudge", "echo", "kroakus" })
            {
                foreach (var (who, percent, dies) in new[] { ("echo", 60.0, false), ("kaiser", 60.0, false), ("darwin", 60.0, false), ("echo", 200.0, true), ("kaiser", 200.0, true) })
                {
                    bool thrown = false, ko = false;
                    foreach (double gap in new[] { 11.0, 9, 14 })
                    {
                        if (thrown) break;
                        var w = Pair(id, who, gap, percent);
                        var a = w.fighters[0];
                        for (int t = 0; t < 420 && !ko; t++)
                        {
                            Run(w, t == 0 ? I(0, 0, Btn.Grab) : a.state == FState.GRAB_HOLD && a.stateFrame > 3 ? I(0, 1) : I());
                            if (a.state == FState.THROW) thrown = true;
                            foreach (var e in w.events) if (e.type == "ko" && e.port == 1) ko = true;
                        }
                    }
                    if (!thrown) return id + " never threw " + who;
                    if (ko != dies) return id + "'s up throw " + (ko ? "knocks out " : "doesn't knock out ") + who + " at " + percent + "%";
                }
            }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("jostle: running / walking into someone standing shoves them along", JostleRunAndWalk);
            yield return ("jostle: two running head on stop head to head", JostleHeadOn);
            yield return ("jostle: the stronger body wins (Brik vs Pip)", JostleStrength);
            yield return ("jostle: jumps and rolls pass through", JostleAirAndRoll);
            yield return ("jostle: nobody shoved off a ledge or through at it", JostleAtLedge);
            yield return ("jostle: four in a pile, nobody through, they settle apart", JostlePile);
            yield return ("jostle: deterministic", JostleDeterministic);
            yield return ("combat: a swing is swept between its boxes (hitbox interpolation)", CombatAudit.SwingSwept);
            yield return ("combat: no holes in anyone's grounded attacks", CombatAudit.Holes);
            yield return ("launch: same distance however fast", LaunchKeepsDistance);
            yield return ("launch: same arc, sooner; weak hits untouched", LaunchSameArcSooner);
            yield return ("launch: aerial DI bends, capped, no drift", LaunchBends);
            yield return ("shield break: twice as high, 5 s stunned", ShieldBreakStun);
            yield return ("perfect shield: 3 frames up, 11 to let go (6 parry), a jump cancels it", PerfectShieldFrames);
            yield return ("perfect shield: attacker +11, parrier +8 frozen, no shield damage, buffered out of it", ParryFreeze);
            yield return ("shieldstun: 4 more frames held before a grab or a let-go, not a jump", ShieldstunLock);
            yield return ("counters flash the moment they're pressed", CounterFlashOnPress);
            yield return ("floor slams: a broken shield's landing, a knockdown, a down throw", FloorSlams);
            yield return ("a KO ends the match only on the last stock of the last rival", KoEndsMatch);
            yield return ("a hit launches them exactly its hitlag later (the finishing blow's timing)", LaunchAfterHitlag);
            yield return ("hit events describe the attack; wall bounce event", HitEventsDescribeTheAttack);
            yield return ("jump squat is 3 frames", JumpSquat);
            yield return ("short hop vs full hop heights", HopHeights);
            yield return ("dash, dash dance, run, skid", DashDance);
            yield return ("knockback formula", KnockbackFormula);
            yield return ("hitlag: longer on heavy hits", HeavyHitlag);
            yield return ("CPU: a high level punishes a whiffed smash", CpuPunishesWhiffs);
            yield return ("down tilts: nobody already down is tripped again", NoTripLoop);
            yield return ("up throws: no knockout at 60%, one by 200%", UpThrowFinishes);
            yield return ("walk speed curve by stick tilt", WalkCurve);
            yield return ("snapshot/restore replays identically", RollbackSnapshot);
            foreach (var c in RulesChecks.All()) yield return c;
            foreach (var c in TrainingChecks.All()) yield return c;
            foreach (var c in ModeChecks.All()) yield return c;
            foreach (var c in OnlineChecks.All()) yield return c;
            foreach (var c in RosterChecks.All()) yield return c;
            foreach (var c in DarwinKitChecks.All()) yield return c;
            foreach (var c in KokoKitChecks.All()) yield return c;
            foreach (var c in KaiserKitChecks.All()) yield return c;
            foreach (var c in GrudgeKitChecks.All()) yield return c;
            foreach (var c in KroakusKitChecks.All()) yield return c;
            foreach (var c in BriggsKitChecks.All()) yield return c;
            foreach (var c in FinnKitChecks.All()) yield return c;
            foreach (var c in LayoutChecks.All()) yield return c;
            foreach (var c in EchoKitChecks.All()) yield return c;
            foreach (var c in ScourgeKitChecks.All()) yield return c;
            foreach (var c in CairnKitChecks.All()) yield return c;
            foreach (var c in MaverickKitChecks.All()) yield return c;
            foreach (var c in KurenaiKitChecks.All()) yield return c;
            foreach (var c in MoranaKitChecks.All()) yield return c;
            foreach (var c in JackpotKitChecks.All()) yield return c;
            foreach (var c in MenuNavChecks.All()) yield return c;
            foreach (var c in ItemChecks.All()) yield return c;
            yield return ("Move Lab quick start: every recipe and choice makes a sound move", RecipeChecks.EveryMixWorks);
        }
    }
}
