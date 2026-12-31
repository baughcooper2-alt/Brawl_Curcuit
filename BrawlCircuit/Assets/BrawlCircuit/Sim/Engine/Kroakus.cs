// =============================================================================
// Kroakus.cs - Master Kroakus's kit (opt-in by data: CharacterDef.kroakus, KroakusSpec).
//
//   * The aimed launch (neutral special): he stands (or hangs) still while it's held, the stick turning where he'll go and every frame
//     held taking him farther; let go and he flies there blades first, and into someone it's six cuts. A tap: straight ahead.
//   * The chain (up special): held, the stick aims it; let go and the kunai flies. Into someone his size or bigger he's pulled to them
//     and kicks; someone smaller is pulled to him, and he goes up over them and spikes them down. Near a ledge, it takes him there.
//   * The chain straight down (down aerial): it bites someone or a floor and he slams down it; nothing there, and he floats, helpless.
//   * The crescent (side special) comes back by itself; the special again calls it home early. A move that needs it in his hands
//     (crescentMoves) has it back there in a puff of smoke.
//   * The smoke dodge (his air dodge): gone for smoke.frames while the stick moves the place he'll come out at.
//   * Wall cling: falling along a wall with the stick into it, he holds on, and jumps off it.
//   * Serpent Chain and Thousand Cuts: whoever the chain caught is held where they are for the cuts (HoldVictim).
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        static bool Smaller(Fighter f, CharacterDef def, Fighter v) => GameData.Character(v).height < def.height * def.kroakus.size;

        Projectile OwnShot(Fighter f, string id) => projectiles.Find(p => p.owner == f.port && !p.dead && p.id == id);

        // His own timers, every tick.
        void TickKroakus(Fighter f, CharacterDef def)
        {
            var k = def.kroakus;
            if (k == null) return;
            if (f.grounded || f.ledgeId >= 0) f.wallUsed = 0;
            if (f.state != FState.AIR_DODGE) f.smokeLeft = 0;
            if (f.kunaiBack > 0) f.kunaiBack--;
            // the crescent's wanted in his hands: back it comes
            if (f.hatOut && f.move != null && (f.state == FState.ATTACK || f.state == FState.SPECIAL || f.state == FState.THROW) && k.crescentMoves.Contains(f.move))
            {
                var p = OwnShot(f, "crescent");
                if (p != null)
                {
                    p.dead = true;
                    events.Add(new SimEvent { type = "bladeSnap", port = f.port, x = p.x, y = p.y });
                }
                f.hatOut = false;
            }
        }

        // The side special with the crescent already out: it turns for home now.
        public bool RecallBlade(Fighter f, CharacterDef def)
        {
            var p = OwnShot(f, "crescent");
            if (p == null || p.turnAt > 0 || p.age >= def.projectiles["crescent"].returnAt) return false;
            p.turnAt = Math.Max(1, p.age);
            events.Add(new SimEvent { type = "bladeRecall", port = f.port, x = p.x, y = p.y });
            f.EnterState(FState.SPECIAL, def.kroakus.recall);
            return true;
        }

        // 0 on his back, 1 out, 2 on its way back (the HUD).
        public int BladeState(Fighter f, CharacterDef def)
        {
            if (!f.hatOut) return 0;
            var p = OwnShot(f, "crescent");
            return p != null && (p.turnAt > 0 || p.age >= def.projectiles["crescent"].returnAt) ? 2 : 1;
        }

        // 0 on his hip, 1 out on its chain, 2 being hauled back in (the HUD).
        public static int KunaiState(Fighter f) => f.kunaiBack > 0 ? 2 : f.ropeOn ? 1 : 0;

        Fighter Caught(Fighter f) => f.pullTarget >= 0 && f.pullTarget < fighters.Count ? fighters[f.pullTarget] : null;

        // Whoever his chain or blades caught, held (or drawn, `step` a frame) at a place while he works on them. False: they got away.
        bool HoldVictim(Fighter v, double x, double y, double step)
        {
            if (v == null || !v.IsActive || (v.state != FState.HITSTUN && v.state != FState.TUMBLE)) return false;
            double dx = x - v.x, dy = y - v.y, d = SimMath.Hypot(dx, dy);
            if (d > step) { dx *= step / d; dy *= step / d; }
            if (SolidAt(Stage, v.x + dx, v.y + dy + 1)) dy = Math.Max(0, dy);
            if (!SolidAt(Stage, v.x + dx, v.y + dy + 1)) { v.x += dx; v.y += dy; }
            v.vx = v.vy = v.kbx = v.kby = 0;
            v.hitstun = Math.Max(v.hitstun, 6);
            v.gravityMult = 0;
            if (dy > 0) { v.grounded = false; v.groundId = -1; }
            return true;
        }

        static void Aim(Fighter f)
        {
            double ax = f.input.lx, ay = f.input.ly, mag = SimMath.Hypot(ax, ay);
            if (mag < 0.4) return; // (let go: it stays where it was)
            ax /= mag;
            ay /= mag;
            if (f.grounded && ay < 0) { ay = 0; ax = ax < 0 ? -1 : 1; } // (not into the floor he's on)
            f.aimX = ax;
            f.aimY = ay;
            if (Math.Abs(ax) > 0.15) f.facing = SimMath.Sign(ax);
        }

        static void Hang(Fighter f)
        {
            f.vx = f.vy = 0;
            f.gravityMult = 0;
            f.driftMult = 0;
            f.fastFalling = false;
        }

        // How far the launch goes after `held` frames.
        public static double BladeReach(KroakusSpec k, int held) => k.bladeNear + (k.bladeFar - k.bladeNear) * Math.Min(1, held / (double)Math.Max(1, k.bladeHold));

        // A tick of one of his specials before its events run. True: it's dealt with.
        public bool KroakusSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var k = def.kroakus;
            if (k == null) return false;
            if (f.move == "nspecial") return BladeStance(f, def, k);
            if (f.move == "uspecial") return ChainStance(f, def, k);
            if (f.move == k.dash) return BladeDash(f, k);
            if (f.move == k.flurry)
            {
                f.driftMult = 0;
                if (f.stateFrame < 28) f.vx = f.vy = 0;
                if (f.stateFrame < 25) HoldVictim(Caught(f), f.x + f.facing * k.gap, f.y, 7);
                return false;
            }
            if (f.move == k.throwMove) return ChainThrow(f, def, k, m);
            if (f.move == k.kick) return ChainKick(f, def, k);
            if (f.move == k.reel) return ChainReel(f, k);
            if (f.move == k.zip) return ChainZip(f, def, k);
            if (f.move == k.dropSlam)
            {
                if (f.hitVictims.Count > 0) { f.vy = 1.5; f.EnterState(FState.AIR); return true; } // (up off whoever he landed on)
                if (f.stateFrame > 16 && !FloorUnder(f, 90)) { f.EnterState(FState.SPECIAL, k.dropFloat, true); return true; }
                f.vx = 0;
                return false;
            }
            if (f.move == k.dropFloat) { if (f.stateFrame >= 34) f.stateFrame = 9; return false; } // (all the way down)
            if (f.move == k.wallMove) { Cling(f, def, k); return true; }
            if (f.move == k.serpent)
            {
                Hang(f);
                if (f.stateFrame >= 60) return false;
                var v = Caught(f);
                if (HoldVictim(v, f.x + f.facing * k.gap, f.y, f.stateFrame < 15 ? 12 : 8) && f.stateFrame < 14) Rope(f, v.x, v.y + GameData.Character(v).height * 0.5);
                return false;
            }
            if (f.move == k.cutsMove) return ThousandCuts(f, k);
            return false;
        }

        static void Rope(Fighter f, double x, double y)
        {
            f.ropeOn = true;
            f.tetherX = x;
            f.tetherY = y;
        }

        bool FloorUnder(Fighter f, double within)
        {
            foreach (var s in Stage.surfaces) if (f.x >= s.x1 && f.x <= s.x2 && s.YAt(f.x) <= f.y + 1 && s.YAt(f.x) > f.y - within) return true;
            return false;
        }

        // --- The aimed launch ------------------------------------------------------------------------------------------------------
        bool BladeStance(Fighter f, CharacterDef def, KroakusSpec k)
        {
            Hang(f);
            if (f.stateFrame == 1) { f.loopFrames = 0; f.aimX = f.facing; f.aimY = 0; }
            if ((f.input.buttons & ~f.prevInput.buttons & Btn.Shield) != 0) { f.gravityMult = 1; Actions.ToIdleOrAir(f); return true; } // (thinks better of it)
            if (f.stateFrame < k.bladeReady) return false;
            bool held = f.Held(Btn.Special);
            if (held && f.loopFrames < k.bladeHold)
            {
                f.loopFrames++;
                if (f.loopFrames > k.bladeTap - k.bladeReady) Aim(f);
                f.stateFrame = k.bladeReady - 1; // (he breathes in the stance: the frame doesn't move)
                return true;
            }
            f.aimLeft = BladeReach(k, f.loopFrames);
            double ax = f.aimX, ay = f.aimY;
            if (Math.Abs(ax) > 0.05) f.facing = SimMath.Sign(ax);
            f.EnterState(FState.SPECIAL, k.dash, true);
            events.Add(new SimEvent { type = "bladeLaunch", port = f.port, x = f.x, y = f.y + def.height * 0.45, dx = ax, dy = ay, level = f.aimLeft });
            return true;
        }

        bool BladeDash(Fighter f, KroakusSpec k)
        {
            f.driftMult = 0;
            f.gravityMult = 0;
            double v = Math.Min(k.bladeSpeed, f.aimLeft);
            if (f.aimLeft <= 0.2 || f.hitVictims.Count > 0) // (into a shield: he stops there)
            {
                double ax = f.aimX, ay = f.aimY;
                f.EnterState(FState.SPECIAL, k.dashEnd, true);
                f.vx = ax * 1.6;
                f.vy = Math.Max(-0.6, ay * 1.4);
                return true;
            }
            f.aimLeft -= v;
            f.vx = f.aimX * v;
            f.vy = f.aimY * v;
            if (f.vy > 0.05) { f.grounded = false; f.groundId = -1; }
            f.swimLean = SimMath.Atan2(f.aimX, f.aimY) - f.facing * Math.PI / 2; // (the view: his blades first)
            if (f.stateFrame >= 38) f.stateFrame = 36;
            return false;
        }

        // --- The chain ---------------------------------------------------------------------------------------------------------------
        bool ChainStance(Fighter f, CharacterDef def, KroakusSpec k)
        {
            if (f.stateFrame == 1)
            {
                f.loopFrames = 0;
                f.aimX = f.facing * 0.7071;
                f.aimY = 0.7071;
            }
            if (Math.Abs(f.input.lx) > 0.3 || f.loopFrames > 10) Aim(f); // (a quick press with the stick only up: up and forward)
            if (f.stateFrame < k.chainReady) return false;
            if (f.Held(Btn.Special) && f.loopFrames < k.chainHold)
            {
                f.loopFrames++;
                f.stateFrame = k.chainReady - 1;
                return true;
            }
            f.EnterState(FState.SPECIAL, k.throwMove, true);
            return true;
        }

        bool ChainThrow(Fighter f, CharacterDef def, KroakusSpec k, MoveDef m)
        {
            f.driftMult = 0.2;
            if (f.stateFrame == 3)
            {
                var pd = def.projectiles["kunai"];
                Projectiles.Spawn(this, f, def, "kunai", 0, def.height * 0.55);
                var p = projectiles[projectiles.Count - 1];
                p.x = p.prevX = f.x + f.aimX * 6;
                p.y = p.prevY = f.y + def.height * 0.55 + f.aimY * 6;
                p.vx = f.aimX * pd.speed;
                p.vy = f.aimY * pd.speed;
                p.facing = f.aimX < 0 ? -1 : 1;
                f.tetherX = p.x;
                f.tetherY = p.y;
            }
            if (f.stateFrame <= 3) return false;
            var shot = OwnShot(f, "kunai");
            if (shot == null)
            {
                if (f.kunaiBack == 0 && f.stateFrame < 20) f.kunaiBack = 10; // nothing: he hauls it back in
                if (f.kunaiBack > 0) Rope(f, f.tetherX + (f.x - f.tetherX) * 0.28, f.tetherY + (f.y + def.height * 0.55 - f.tetherY) * 0.28);
                return false;
            }
            if (f.grounded) return false;
            for (int i = 0; i < Stage.ledges.Count; i++)
            {
                var L = Stage.ledges[i];
                if (L.side * (f.x - L.x) < -1 || f.ledgeRegrabLock > 0) continue; // (from the outside only)
                if (Near(shot.prevX, shot.prevY, shot.x, shot.y, L.x, L.y) > k.ledge) continue;
                shot.dead = true;
                f.EnterState(FState.SPECIAL, k.zip, true);
                f.tetherLedge = i;
                Rope(f, L.x, L.y);
                events.Add(new SimEvent { type = "hook", port = f.port, x = L.x, y = L.y });
                return true;
            }
            return false;
        }

        // How near the line from (x0, y0) to (x1, y1) passes to a point.
        static double Near(double x0, double y0, double x1, double y1, double px, double py)
        {
            double dx = x1 - x0, dy = y1 - y0, len = dx * dx + dy * dy;
            double t = len < 1e-9 ? 0 : Math.Max(0, Math.Min(1, ((px - x0) * dx + (py - y0) * dy) / len));
            return SimMath.Hypot(px - x0 - dx * t, py - y0 - dy * t);
        }

        bool ChainZip(Fighter f, CharacterDef def, KroakusSpec k)
        {
            Hang(f);
            f.ignorePlatforms = true;
            if (f.tetherLedge < 0 || f.stateFrame > 40) { f.EnterState(FState.AIR); return true; }
            var L = Stage.ledges[f.tetherLedge];
            double dx = L.x + L.side * def.ledgeHangX - f.x, dy = L.y - def.ledgeHangY - f.y, d = SimMath.Hypot(dx, dy);
            f.facing = -L.side;
            if (d <= k.zipSpeed) { Actions.GrabLedge(this, f, def, f.tetherLedge); return true; }
            f.vx = dx / d * k.zipSpeed;
            f.vy = dy / d * k.zipSpeed;
            Rope(f, L.x, L.y);
            return false;
        }

        // Caught someone: smaller than him, they come to him instead.
        bool ChainKick(Fighter f, CharacterDef def, KroakusSpec k)
        {
            var v = Caught(f);
            f.driftMult = 0;
            if (f.stateFrame == 1 && v != null && Smaller(f, def, v))
            {
                int port = v.port;
                f.EnterState(FState.SPECIAL, k.reel, true);
                f.pullTarget = port;
                return true;
            }
            if (f.hitVictims.Count > 0 && f.stateFrame < 32) // the kick's landed: he springs off it
            {
                f.pullTarget = -1;
                f.stateFrame = 32;
                f.gravityMult = 1;
                f.vx = -f.facing * 0.7;
                f.vy = 1.7;
                f.grounded = false;
                f.groundId = -1;
                return false;
            }
            if (f.stateFrame < 30) HoldVictim(v, v != null ? v.x : 0, v != null ? v.y : 0, 1);
            else { f.pullTarget = -1; f.gravityMult = 1; }
            return false;
        }

        bool ChainReel(Fighter f, KroakusSpec k)
        {
            var v = Caught(f);
            f.driftMult = 0;
            if (f.stateFrame < 11) // in they come
            {
                Hang(f);
                if (HoldVictim(v, f.x + f.facing * 6, f.y + 1, 9)) Rope(f, v.x, v.y + GameData.Character(v).height * 0.5);
            }
            else if (f.stateFrame < 20) // ...and he's up on top of them
            {
                f.gravityMult = 0;
                f.vx = f.facing * 0.5;
                f.vy = 2.3;
                f.grounded = false;
                f.groundId = -1;
                HoldVictim(v, f.x + f.facing * 1.5, f.y - GameData.Character(v == null ? f.charId : v.charId).height * 0.55, 6);
            }
            else if (f.stateFrame < 23) f.vx = f.vy = 0;
            return false;
        }

        // --- The chain straight down -----------------------------------------------------------------------------------------------------
        // A tick of an aerial (Actions.AIR_ATTACK). True: he's in another move now.
        public bool KroakusAir(Fighter f, CharacterDef def)
        {
            var k = def.kroakus;
            if (k == null || f.move != "dair" || f.stateFrame < k.dropAt) return false;
            var pd = def.projectiles[k.dropShot];
            if (f.stateFrame == k.dropAt)
            {
                Projectiles.Spawn(this, f, def, k.dropShot, 0, 2);
                var p = projectiles[projectiles.Count - 1];
                p.vx = 0;
                return false;
            }
            double reach = Math.Min(f.stateFrame - k.dropAt, pd.life) * -pd.vy + 2;
            var shot = OwnShot(f, k.dropShot);
            double best = double.MinValue;
            foreach (var s in Stage.surfaces) if (f.x >= s.x1 && f.x <= s.x2 && s.YAt(f.x) <= f.y && s.YAt(f.x) >= f.y - reach) best = Math.Max(best, s.YAt(f.x));
            if (best > double.MinValue)
            {
                if (shot != null) shot.dead = true;
                events.Add(new SimEvent { type = "hook", port = f.port, x = f.x, y = best });
                f.EnterState(FState.SPECIAL, k.dropSlam, true);
                Rope(f, f.x, best);
                return true;
            }
            if (f.stateFrame > k.dropAt + pd.life + 1)
            {
                f.kunaiBack = 10;
                f.EnterState(FState.SPECIAL, k.dropFloat, true);
                return true;
            }
            return false;
        }

        // --- The smoke dodge ------------------------------------------------------------------------------------------------------------
        public static bool Vanished(Fighter f) => f.smokeLeft > 0 && f.stateFrame > 5;

        public bool SmokeDodge(Fighter f, CharacterDef def)
        {
            var k = def.kroakus;
            if (k == null) return false;
            if (f.stateFrame == 1)
            {
                f.airdodges++;
                f.airdodgeUsed = f.airdodges >= Math.Max(1, (int)Mech.AIR_DODGES);
                f.smokeLeft = k.smokeFrames;
                f.smokeX = f.x;
                f.smokeY = f.y;
                f.aimX = f.x;
                f.aimY = f.y;
                f.kbx = f.kby = 0;
                Emit("airdodge", f);
            }
            if (f.smokeLeft <= 0) // out he comes: falling, and open
            {
                f.driftMult = 0.6;
                if (++f.subState >= k.smokeOut) f.EnterState(FState.AIR);
                return true;
            }
            Hang(f);
            f.iframe = true;
            if (f.stateFrame == 5) events.Add(new SimEvent { type = "smokeIn", port = f.port, x = f.x, y = f.y + def.height * 0.45 });
            double lx = Math.Abs(f.input.lx) > Mech.STICK_DEADZONE ? f.input.lx : 0, ly = Math.Abs(f.input.ly) > Mech.STICK_DEADZONE ? f.input.ly : 0;
            double x = f.smokeX + lx * k.smokeSpeed, y = f.smokeY + ly * k.smokeSpeed, dx = x - f.aimX, dy = y - f.aimY, d = SimMath.Hypot(dx, dy);
            if (d > k.smokeReach) { x = f.aimX + dx / d * k.smokeReach; y = f.aimY + dy / d * k.smokeReach; }
            var cam = Stage.camera;
            x = Math.Max(cam.left + 6, Math.Min(cam.right - 6, x));
            y = Math.Max(cam.bottom + 4, Math.Min(cam.top - def.height - 4, y));
            if (RoomAt(def, x, f.smokeY)) f.smokeX = x;
            if (RoomAt(def, f.smokeX, y)) f.smokeY = y;
            bool early = f.stateFrame > 14 && (f.input.buttons & ~f.prevInput.buttons) != 0;
            if (early) { f.Consume(BI.Attack); f.Consume(BI.Special); f.Consume(BI.Shield); f.Consume(BI.Jump); f.Consume(BI.Grab); }
            if (--f.smokeLeft > 0 && !early) return true;
            f.smokeLeft = 0;
            f.subState = 0;
            f.x = f.prevX = f.smokeX;
            f.y = f.prevY = f.smokeY;
            f.gravityMult = 1;
            events.Add(new SimEvent { type = "smokeOut", port = f.port, x = f.x, y = f.y + def.height * 0.45 });
            return true;
        }

        bool RoomAt(CharacterDef def, double x, double y)
        {
            double w = def.ecbW / 2;
            return !SolidAt(Stage, x, y + 0.5) && !SolidAt(Stage, x, y + def.ecbH) && !SolidAt(Stage, x - w, y + def.ecbH / 2) && !SolidAt(Stage, x + w, y + def.ecbH / 2);
        }

        // --- Walls ------------------------------------------------------------------------------------------------------------------------
        // After he's moved: falling along a wall with the stick into it (wall: as PhysicsResult), he takes hold.
        void KroakusMoved(Fighter f, CharacterDef def, PhysicsResult res)
        {
            var k = def.kroakus;
            if (res.wall == 0 || f.grounded || f.state != FState.AIR || f.vy > 0.4 || f.wallUsed >= k.wallFrames || f.input.lx * -res.wall < 0.35) return;
            f.facing = -res.wall;
            f.vx = f.vy = 0;
            f.EnterStateDeferred(FState.SPECIAL, k.wallMove);
            events.Add(new SimEvent { type = "wallCling", port = f.port, x = f.x + f.facing * def.ecbW * 0.5, y = f.y + def.ecbH * 0.6, dir = f.facing });
        }

        void Cling(Fighter f, CharacterDef def, KroakusSpec k)
        {
            Hang(f);
            if (f.stateFrame > 34) f.stateFrame = 20;
            if (f.Consume(BI.Jump))
            {
                f.facing = -f.facing;
                f.EnterState(FState.AIR);
                f.vx = f.facing * k.wallJumpX;
                f.vy = k.wallJumpY;
                events.Add(new SimEvent { type = "wallLeap", port = f.port, x = f.x - f.facing * def.ecbW * 0.5, y = f.y + def.ecbH * 0.4, dir = f.facing });
                return;
            }
            bool wall = SolidAt(Stage, f.x + f.facing * (def.ecbW * 0.5 + 1.5), f.y + def.ecbH * 0.5) || SolidAt(Stage, f.x + f.facing * (def.ecbW + 1), f.y + def.ecbH * 0.5);
            if (!wall || ++f.wallUsed >= k.wallFrames || f.input.ly < -0.6 || f.input.lx * f.facing < -0.5) { f.EnterState(FState.AIR); return; }
            f.vy = -k.wallSlide;
        }

        // --- Thousand Cuts ----------------------------------------------------------------------------------------------------------------
        // The cuts, then the Jade Fall: he is above them, six hand signs, a giant kunai of jade comes at the last one, drives them down
        // to whatever floor is under them, stands in it, and bursts. (f.aimX, f.aimY: where it comes down.)
        bool ThousandCuts(Fighter f, KroakusSpec k)
        {
            if (f.stateFrame > k.fallBurst + 10) return false; // (he drops from up there by himself)
            Hang(f);
            if (f.stateFrame == k.fallBurst + 10) { f.gravityMult = 1; f.driftMult = 1; return false; }
            if (f.stateFrame > k.fallBurst) return false;
            var v = Caught(f);
            bool falling = f.stateFrame > k.fallDrop && f.stateFrame <= k.fallStrike && v != null;
            double down = falling ? Math.Max(0, v.y - f.aimY) / (k.fallStrike - f.stateFrame + 1) : 0;
            if (!HoldVictim(v, v != null ? v.x : 0, v != null ? v.y - down : 0, Math.Max(1, down)))
            {
                if (f.stateFrame >= k.cutsFirst) f.stateFrame = k.fallBurst + 9; // (they got away: nothing to call it down on)
                return false;
            }
            var vd = GameData.Character(v);
            int n = f.stateFrame - k.cutsFirst;
            if (n >= 0 && f.stateFrame <= k.cutsLast && n % k.cutsEvery == 0)
            {
                SceneHit(f, v, k.cutsDmg);
                events.Add(new SimEvent { type = "kroCut", port = v.port, attacker = f.port, x = v.x, y = v.y + vd.height * 0.5, level = n / k.cutsEvery });
            }
            if (f.stateFrame == k.fallAbove) // out of the smoke over their head
            {
                var def = GameData.Character(f);
                double x = v.x - f.facing * k.fallBack, up = k.fallUp;
                while (up > 8 && (!RoomAt(def, x, v.y + up) || v.y + up + def.ecbH > Stage.blast.top - 6)) up -= 4;
                if (!RoomAt(def, x, v.y + up)) { x = v.x + f.facing * k.fallBack; f.facing = -f.facing; }
                f.grounded = false;
                f.groundId = -1;
                f.x = f.prevX = x;
                f.y = f.prevY = v.y + up;
                f.aimX = v.x;
                double floor = double.NegativeInfinity;
                foreach (var s in Stage.surfaces) if (v.x >= s.x1 && v.x <= s.x2 && s.YAt(v.x) <= v.y + 1) floor = Math.Max(floor, s.YAt(v.x));
                if (floor < v.y - 120) floor = Math.Max(v.y - 34, Stage.blast.bottom + 30); // (nothing under them: it takes them down through the air and bursts there)
                f.aimY = Math.Min(v.y, floor);
                events.Add(new SimEvent { type = "smokeOut", port = f.port, x = f.x, y = f.y + 9 });
                events.Add(new SimEvent { type = "kroAbove", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
            }
            int sign = Array.IndexOf(k.fallSigns, f.stateFrame);
            if (sign >= 0) events.Add(new SimEvent { type = "kroSign", port = f.port, x = f.x, y = f.y + 11, level = sign });
            if (f.stateFrame == k.fallSummon) events.Add(new SimEvent { type = "kroSummon", port = f.port, x = v.x, y = v.y });
            if (f.stateFrame == k.fallDrop) events.Add(new SimEvent { type = "kroDrop", port = f.port, x = v.x, y = v.y });
            if (f.stateFrame == k.fallStrike)
            {
                SceneHit(f, v, k.fallDmg);
                events.Add(new SimEvent { type = "kroStrike", port = v.port, attacker = f.port, x = v.x, y = v.y });
            }
            if (f.stateFrame == k.fallBurst)
            {
                v.gravityMult = 1;
                events.Add(new SimEvent { type = "kroBurst", port = v.port, attacker = f.port, x = v.x, y = v.y });
                Projectiles.Spawn(this, f, GameData.Character(f), k.fallShot, (v.x - f.x) * f.facing, v.y - f.y + 9);
            }
            return false;
        }
    }
}
