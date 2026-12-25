// =============================================================================
// Grudge.cs - Grudge's kit (opt-in by data: CharacterDef.grudge / honey / shrug / climb / lunge / barrage).
//
//   * Her tiers (GrudgeSpec): her own percent is her power meter. Scrappy, Riled at at[0], Unhinged at at[1]: everything she
//     deals is dmg[tier] times as much (TierMult, off Combat.ApplyDamage and the pummels). "tierUp" / "tierDown" as she
//     crosses; Bad Attitude ("attitude" move event, v frames) holds her at Unhinged whatever her percent. From armorAt percent
//     nothing flinches her out of a smash.
//   * The honey jar (HoneySpec): her neutral special eats cost of it for heal percent. It fills slowly by itself and quicker
//     while the special's held with the wand going round in it (move frames swirlFrom..swirlTo). Hit with the honey out, it
//     goes all over whoever hit her: honeySlow frames of moving a quarter slower.
//   * Shrug It Off (ShrugSpec): the next hit is taken without a flinch for `take` of its damage; frames without one and it wears
//     off, and catches up with her (the `tired` move, the next moment she's free).
//   * The side special (LungeSpec): nobody caught by frame `at`, and it goes on into the lunge.
//   * Claw Climb (ClimbSpec): the up special into a wall or a ceiling and she digs in and walks along it, for `frames` in all
//     until she next lands.
//   * Dash Barrage (BarrageSpec): her Final Smash. Up to a perch over the left of the stage, a bar she turns with the stick,
//     attack to go down it at once; then again from the right.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        // 0 Scrappy, 1 Riled, 2 Unhinged.
        public static int Tier(Fighter f, CharacterDef def)
        {
            if (def.grudge == null) return 0;
            if (f.attitude > 0) return 2;
            return f.percent >= def.grudge.at[1] ? 2 : f.percent >= def.grudge.at[0] ? 1 : 0;
        }

        // What her tier multiplies her damage by (anyone else: 1).
        public static double TierMult(Fighter f, CharacterDef def) => def.grudge == null ? 1 : def.grudge.dmg[Tier(f, def)];

        // Her own timers and meters, every tick (also in hitlag).
        void TickGrudge(Fighter f, CharacterDef def)
        {
            if (def.grudge != null)
            {
                if (f.attitude > 0 && --f.attitude == 0) events.Add(new SimEvent { type = "attitudeOff", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
                int t = Tier(f, def);
                if (t != f.tier) events.Add(new SimEvent { type = t > f.tier ? "tierUp" : "tierDown", port = f.port, x = f.x, y = f.y + def.height * 0.6, level = t });
                f.tier = t;
                if (f.state == FState.ATTACK && f.percent >= def.grudge.armorAt && (f.move == "fsmash" || f.move == "usmash" || f.move == "dsmash")) f.armorFrames = 1;
            }
            if (def.honey != null) f.honey = Math.Min(def.honey.max, f.honey + def.honey.regen);
            if (def.climb != null && (f.grounded || f.ledgeId >= 0)) f.climbUsed = 0;
            if (def.shrug != null && f.shrug > 0)
            {
                if (f.armorHits <= 0) f.shrug = 0; // (used up on a hit)
                else if (--f.shrug == 0)
                {
                    f.armorHits = 0;
                    f.shrugOver = true;
                    events.Add(new SimEvent { type = "shrugOff", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
                }
            }
        }

        // The armour has worn off untouched: she sags for a moment, as soon as she's not in the middle of something.
        void ShrugCatchUp(Fighter f, CharacterDef def)
        {
            if (!f.shrugOver) return;
            if (f.state == FState.HITSTUN || f.state == FState.KNOCKDOWN || f.state == FState.GRABBED || f.state == FState.THROWN || f.ledgeId >= 0) { f.shrugOver = false; return; }
            if (!CrashStates.Contains(f.state) && f.state != FState.AIR && f.state != FState.JUMP_SQUAT) return;
            f.shrugOver = false;
            if (def.Move(def.shrug.tired) != null) f.EnterStateDeferred(FState.SPECIAL, def.shrug.tired);
        }

        // Hit in the middle of her neutral special with honey in the jar: it bursts all over whoever hit her.
        public void HoneyBurst(Fighter v, CharacterDef vdef, Fighter a)
        {
            var h = vdef.honey;
            if (h == null || a.port == v.port || v.state != FState.SPECIAL || v.move != "nspecial" || v.honeyEaten == v.moveInstance || v.honey < h.cost) return;
            v.honey -= h.cost;
            bool near = SimMath.Hypot(a.x - v.x, a.y - v.y) <= h.reach;
            if (near) a.honeySlow = h.slow;
            events.Add(new SimEvent { type = "honeyBurst", port = v.port, attacker = near ? a.port : -1, x = v.x, y = v.y + vdef.height * 0.6 });
        }

        // The lick ("honey" move event).
        public void EatHoney(Fighter f, CharacterDef def)
        {
            var h = def.honey;
            if (h == null) return;
            f.honey = Math.Max(0, f.honey - h.cost);
            f.honeyEaten = f.moveInstance;
            f.percent = Math.Max(0, f.percent - h.heal);
            events.Add(new SimEvent { type = "honeyEat", port = f.port, x = f.x, y = f.y + def.height * 0.7, dmg = h.heal });
        }

        public void ShrugUp(Fighter f, CharacterDef def)
        {
            if (def.shrug == null) return;
            f.armorHits = 1;
            f.shrug = def.shrug.frames;
            f.shrugOver = false;
            events.Add(new SimEvent { type = "shrugUp", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
        }

        // Her specials' own rules, a tick of a SPECIAL before its events run. True: this tick is dealt with (she's changed move,
        // or it moves her itself).
        public bool GrudgeSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            if (def.honey != null && f.move == "nspecial") return Swirl(f, def);
            var L = def.lunge;
            if (L != null)
            {
                if (f.move == L.move && f.stateFrame == L.at && f.hitVictims.Count == 0)
                {
                    f.EnterState(FState.SPECIAL, L.into, true);
                    return true;
                }
                if (f.move == L.into && f.hitVictims.Count > 0 && f.stateFrame < L.stop) // into someone: she pulls up
                {
                    f.stateFrame = L.stop;
                    f.vx *= 0.15;
                    f.gravityMult = 1;
                }
            }
            if (def.climb != null && (f.move == def.climb.wall || f.move == def.climb.roof)) { Climb(f, def); return true; }
            return def.barrage != null && Barrage(f, def, m);
        }

        // The wand round and round in the jar for as long as the special's held and there's room; then out with it if there's
        // enough honey on it, else up it comes clean. Shield puts it away with the honey kept.
        bool Swirl(Fighter f, CharacterDef def)
        {
            var h = def.honey;
            if (f.stateFrame < h.swirlFrom || f.stateFrame > h.swirlTo) return false;
            if ((f.input.buttons & ~f.prevInput.buttons & Btn.Shield) != 0) { Actions.ToIdleOrAir(f); return true; }
            if (f.Held(Btn.Special) && f.honey < h.max)
            {
                f.honey = Math.Min(h.max, f.honey + h.swirl);
                if (f.stateFrame == h.swirlFrom) events.Add(new SimEvent { type = "honeySwirl", port = f.port, x = f.x, y = f.y + def.height * 0.4, level = f.honey / h.max });
                if (f.honey >= h.max) events.Add(new SimEvent { type = "honeyFull", port = f.port, x = f.x, y = f.y + def.height * 0.4 });
                if (f.stateFrame == h.swirlTo) f.stateFrame = h.swirlFrom - 1;
                return false;
            }
            if (f.honey < h.cost) { f.EnterState(FState.SPECIAL, h.dry, true); return true; }
            f.stateFrame = h.swirlTo + 1;
            return false;
        }

        // --- Claw Climb ------------------------------------------------------------------------------------------------------
        public static bool SolidAt(StageDef stage, double x, double y)
        {
            foreach (var s in stage.solids) if (x > s.x1 && x < s.x2 && y > s.y1 && y < s.y2) return true;
            return false;
        }

        // The up special has run into a wall (wall: as PhysicsResult) or a ceiling: in go her claws.
        void TryClimb(Fighter f, CharacterDef def, StageDef stage, PhysicsResult res)
        {
            var c = def.climb;
            if (c == null || f.grounded || f.state != FState.SPECIAL || f.move != "uspecial" || f.stateFrame < c.from || f.climbUsed >= c.frames) return;
            bool roof = res.wall == 0 && res.ceiling;
            if (!roof && res.wall == 0) return;
            if (!roof) f.facing = -res.wall;
            f.climbDist = 0;
            f.vx = f.vy = f.kbx = f.kby = 0;
            f.EnterStateDeferred(FState.SPECIAL, roof ? c.roof : c.wall, true);
            events.Add(new SimEvent { type = "clawGrip", port = f.port, x = roof ? f.x : f.x + f.facing * def.ecbW, y = roof ? f.y + def.ecbH : f.y + def.ecbH * 0.6, id = roof ? "roof" : "wall", dir = f.facing });
        }

        void Climb(Fighter f, CharacterDef def)
        {
            var c = def.climb;
            bool roof = f.move == c.roof;
            f.gravityMult = 0;
            f.driftMult = 0;
            f.vx = f.vy = 0;
            if (f.Consume(BI.Jump)) // kicks off
            {
                if (!roof) f.facing = -f.facing;
                f.vx = roof ? f.input.lx * c.jumpX : f.facing * c.jumpX;
                f.vy = roof ? 0 : c.jumpY;
                events.Add(new SimEvent { type = "clawOff", port = f.port, x = f.x, y = f.y + def.ecbH * 0.5, dir = f.facing });
                f.EnterState(FState.AIR);
                return;
            }
            if (++f.climbUsed >= c.frames) // her claws tire: she drops, spent
            {
                f.helplessLanding = def.Move("uspecial").landingLag ?? 20;
                f.EnterState(FState.FALL_SPECIAL);
                return;
            }
            var stage = Stage;
            double go, was = f.climbDist;
            if (roof)
            {
                go = Math.Abs(f.input.lx) > Mech.STICK_DEADZONE ? f.input.lx * c.speed : 0;
                if (go != 0) f.facing = SimMath.Sign(go);
                double y = f.y + def.ecbH + 1;
                if (!SolidAt(stage, f.x, y)) { f.EnterState(FState.AIR); return; } // (whatever it was has gone)
                if (SolidAt(stage, f.x + go, y)) f.vx = go; else go = 0;
            }
            else
            {
                go = Math.Abs(f.input.ly) > Mech.STICK_DEADZONE ? f.input.ly * c.speed : 0;
                double x = f.x + f.facing * (def.ecbW + 1), y = f.y + def.ecbH * 0.5;
                if (!SolidAt(stage, x, y)) { f.EnterState(FState.AIR); return; }
                if (SolidAt(stage, x, y + go)) f.vy = go;
                else if (go > 0) // over the top of it
                {
                    f.vx = f.facing * 0.7;
                    f.vy = c.jumpY * 0.8;
                    f.EnterState(FState.AIR);
                    return;
                }
                else go = 0;
            }
            // (the clip's frame is how far she's gone: her claws stay where they went in)
            f.climbDist += roof ? Math.Abs(go) : go;
            if (Math.Floor(was / c.loop * 2) != Math.Floor(f.climbDist / c.loop * 2)) events.Add(new SimEvent { type = "clawStep", port = f.port, x = roof ? f.x : f.x + f.facing * def.ecbW, y = f.y + def.ecbH * (roof ? 1 : 0.8) });
            double u = f.climbDist / c.loop;
            f.stateFrame = 1 + Math.Min(38, (int)((u - Math.Floor(u)) * 39));
        }

        // --- Dash Barrage ----------------------------------------------------------------------------------------------------
        // Where she hangs for shot n (0: over the left of the stage, aiming right; 1: its mirror).
        (double x, double y) Perch(CharacterDef def, int n)
        {
            var b = def.barrage;
            var (x1, x2, top) = SolidFloor();
            double side = n % 2 == 0 ? -1 : 1;
            return ((x1 + x2) / 2 + side * (x2 - x1) / 2 * b.side, Math.Min(top + b.up, Stage.camera.top - def.height - 4));
        }

        // The way the bar points: barAngle is clockwise from straight up on the first perch, its mirror image on the second.
        public static (double x, double y) BarDir(Fighter f) => (SimMath.SinDeg(f.barAngle) * (f.barShot % 2 == 0 ? 1 : -1), SimMath.CosDeg(f.barAngle));

        // How far the bar goes from (x, y): its length, or short of the solid ground or wall in the way, or of the blast zone (she's
        // never carried out of the match by it).
        public double BarReach(Fighter f, CharacterDef def, double x, double y)
        {
            var (dx, dy) = BarDir(f);
            var z = Stage.blast;
            double len = def.barrage.length;
            for (double d = 2; d < len; d += 2)
            {
                double px = x + dx * d, py = y + dy * d;
                if (SolidAt(Stage, px, py) || px < z.left + 30 || px > z.right - 30 || py < z.bottom + 30 || py > z.top - 30) return d;
            }
            return len;
        }

        bool Barrage(Fighter f, CharacterDef def, MoveDef m)
        {
            var b = def.barrage;
            bool roar = def.breaker != null && f.move == def.breaker.move;
            if (!roar && f.move != b.leap && f.move != b.hold && f.move != b.dash && f.move != b.dig) return false;
            f.driftMult = 0;
            f.fastFalling = false;
            if (roar || f.move == b.dig)
            {
                f.gravityMult = 0;
                if (f.stateFrame < m.total) return false;
                if (roar) f.barShot = 0;
                else if (++f.barShot >= b.shots) { BarrageOver(f); return true; }
                ToPerch(f, b);
                return true;
            }
            f.gravityMult = 0;
            f.grounded = false;
            f.groundId = -1;
            f.ignorePlatforms = true;
            if (f.move == b.leap)
            {
                double k = Math.Min(1, f.stateFrame / (double)m.total);
                k = k * k * (3 - 2 * k);
                var (px, py) = Perch(def, f.barShot);
                f.x = f.barX + (px - f.barX) * k;
                f.y = f.barY + (py - f.barY) * k + 14 * k * (1 - k);
                f.vx = f.vy = 0;
                f.facing = f.barShot % 2 == 0 ? 1 : -1;
                if (f.stateFrame < m.total) return false;
                f.barAngle = 128;
                f.barLeft = b.aim;
                f.EnterState(FState.SPECIAL, b.hold, true);
                return true;
            }
            if (f.move == b.hold)
            {
                f.vx = f.vy = 0;
                int side = f.barShot % 2 == 0 ? 1 : -1;
                double lx = f.input.lx * side, ly = f.input.ly;
                if (SimMath.Hypot(lx, ly) >= 0.5)
                {
                    double want = SimMath.Atan2(lx, ly) * 180 / Math.PI;
                    if (want < 0) want += 360;
                    // (past the ends of the arc: whichever end is nearer)
                    if (want < b.arc[0] || want > b.arc[1])
                    {
                        double lo = Math.Min(Math.Abs(want - b.arc[0]), 360 - Math.Abs(want - b.arc[0])), hi = Math.Min(Math.Abs(want - b.arc[1]), 360 - Math.Abs(want - b.arc[1]));
                        want = lo <= hi ? b.arc[0] : b.arc[1];
                    }
                    f.barAngle = SimMath.Approach(f.barAngle, want, b.turn);
                }
                if (--f.barLeft <= 0 || (f.barLeft < b.aim - 6 && (f.Consume(BI.Attack) || f.Consume(BI.Special))))
                {
                    f.barX = f.x;
                    f.barY = f.y;
                    f.barLen = BarReach(f, def, f.x, f.y) + 4; // (4: on into the ground it stops at)
                    f.EnterState(FState.SPECIAL, b.dash, true);
                    events.Add(new SimEvent { type = "barrageGo", port = f.port, x = f.x, y = f.y + def.height * 0.4, dx = BarDir(f).x, dy = BarDir(f).y });
                    return true;
                }
                if (f.stateFrame >= m.total) f.stateFrame = 1;
                return false;
            }
            // down the bar
            var (ux, uy) = BarDir(f);
            double gone = SimMath.Hypot(f.x - f.barX, f.y - f.barY), left = f.barLen - gone;
            if (left <= 0.5) { BarEnd(f, def, false); return true; }
            double v = Math.Min(b.speed, left);
            f.vx = ux * v;
            f.vy = uy * v;
            f.swimLean = SimMath.Atan2(ux, uy) - f.facing * Math.PI / 2; // (the view: her claws first, down the bar)
            return false;
        }

        void ToPerch(Fighter f, BarrageSpec b)
        {
            f.barX = f.x;
            f.barY = f.y;
            f.EnterState(FState.SPECIAL, b.leap, true);
        }

        // The end of a lunge: into the ground, or out in the open air (straight back up for the next, or it's over).
        void BarEnd(Fighter f, CharacterDef def, bool ground)
        {
            var b = def.barrage;
            f.vx = f.vy = 0;
            if (ground) { f.EnterStateDeferred(FState.SPECIAL, b.dig, true); return; }
            if (++f.barShot >= b.shots) BarrageOver(f);
            else ToPerch(f, b);
        }

        // (with her jumps and her up special back: it can end out past the edge)
        static void BarrageOver(Fighter f)
        {
            f.RefreshAirResources();
            f.climbUsed = 0;
            Actions.ToIdleOrAir(f);
        }

        // After she's moved: a lunge stopped by the stage, or an up special at a wall.
        void GrudgeMoved(Fighter f, CharacterDef def, StageDef stage, PhysicsResult res)
        {
            if (def.barrage != null && f.state == FState.SPECIAL && f.move == def.barrage.dash && (res.landed >= 0 || res.wall != 0 || res.ceiling)) BarEnd(f, def, res.landed >= 0);
            else TryClimb(f, def, stage, res);
        }
    }
}
