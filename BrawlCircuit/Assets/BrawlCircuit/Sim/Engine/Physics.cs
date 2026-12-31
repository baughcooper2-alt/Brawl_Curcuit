// =============================================================================
// Physics.cs - custom kinematic fighter physics + ECB vs stage + ledge
// detection (port of src/sim/physics.js). No rigid bodies.
// ECB diamond: bottom (x,y), top (x,y+h), sides (x±w, y+h/2).
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public struct PhysicsResult
    {
        public bool ran, walkedOff, ceiling;
        public int landed, wall;
    }

    public static class Physics
    {
        public static bool IsKinematic(FState s) =>
            s == FState.LEDGE_CATCH || s == FState.LEDGE_HANG || s == FState.LEDGE_GETUP || s == FState.LEDGE_ROLL ||
            s == FState.LEDGE_JUMP || s == FState.GRABBED || s == FState.THROWN || s == FState.RESPAWN || s == FState.KO ||
            s == FState.ELIMINATED;

        public static bool CanWalkOff(Fighter f) => f.possessedBy < 0 && (
            f.state == FState.WALK || f.state == FState.DASH || f.state == FState.RUN || f.state == FState.RUN_TURN ||
            f.state == FState.HITSTUN || f.state == FState.TUMBLE ||
            (f.state == FState.SPECIAL && Actions.MoveOf(f)?.edgeStop != true)); // (Lee's Superman punch stops at the edge; Bill
                                                                                 // never walks a body he's possessing off it)

        static bool IsDriftState(FState s) =>
            s == FState.AIR || s == FState.AIR_ATTACK || s == FState.SPECIAL || s == FState.FALL_SPECIAL || s == FState.HITSTUN ||
            s == FState.TUMBLE || s == FState.LEDGE_TRUMPED || s == FState.SHIELD_BREAK;

        static void ApplyAirDrift(Fighter f, CharacterDef def)
        {
            double mult = f.driftMult;
            if (f.hovering && def.hover != null) mult *= def.hover.drift; // Bill hanging in the air drifts slowly
            if (mult <= 0) return;
            double lx = f.input.lx;
            // flying from a tumble launch, the stick bends the launch (BendLaunch) instead of steering them; once it's spent,
            // or after a weaker hit, they drift at half strength until the hitstun ends
            if (f.state == FState.HITSTUN) lx *= f.tumble && (f.kbx != 0 || f.kby != 0) ? 0 : 0.5;
            if (f.state == FState.FALL_SPECIAL) lx *= 0.8;
            double maxSpeed = def.airSpeed * StageItems.Speed(f) * mult * SimWorld.Pace(f, def, m => m.air);
            if (Math.Abs(lx) > Mech.STICK_DEADZONE)
            {
                double accel = (def.airAccelBase + def.airAccelAdd * Math.Abs(lx)) * mult;
                double target = lx * maxSpeed;
                if (lx > 0 && f.vx < target) f.vx = Math.Min(f.vx + accel, target);
                else if (lx < 0 && f.vx > target) f.vx = Math.Max(f.vx - accel, target);
                else if (Math.Abs(f.vx) > maxSpeed) f.vx = SimMath.Approach(f.vx, SimMath.Sign(f.vx) * maxSpeed, def.airFriction);
            }
            else f.vx = SimMath.Approach(f.vx, 0, def.airFriction);
        }

        static void ApplyGravity(Fighter f, CharacterDef def)
        {
            if (f.hovering) return; // Bill hanging in the air (SimWorld.Hover)
            if (f.psyHold > 0 && f.state == FState.DIZZY) // held still by a psychic hold (Combat.ApplyDamage), lifted first if it lifts
            {
                f.vx = f.vy = 0;
                if (f.psyLiftLeft > 0) { f.psyLiftLeft--; f.y += f.psyLift; f.grounded = false; f.groundId = -1; }
                return;
            }
            if (f.gravityMult <= 0 && !f.fastFalling) return;
            if (f.fastFalling)
            {
                f.vy = -def.fastFall;
                return;
            }
            if (f.jumpBurst > 0)
            {
                if (f.vy != f.burstVy || (f.state != FState.AIR && f.state != FState.AIR_ATTACK)) f.jumpBurst = 0;
                else
                {
                    // the first frame at its full speed, then slowing; the last hands over to plain gravity
                    f.jumpBurst--;
                    if (f.burstStarted) f.vy -= f.burstStep;
                    f.burstStarted = true;
                    f.burstVy = f.vy;
                    if (f.jumpBurst > 0) return;
                }
            }
            bool unpaced = Unpaced(f);
            double cap = (unpaced ? def.hitMaxFall : def.maxFall) * f.fallCapMult, g = (unpaced ? def.hitGravity : def.gravity) * f.gravityMult;
            // a sped-up launch (Combat.LaunchScale) falls on its faster clock while the hitstun lasts: gravity s² times, and
            // s times the speed they'd fall at on the plain one (which see-saws just under the cap, about cap - g on average),
            // so the arc keeps its shape and just plays out sooner
            if (f.state == FState.HITSTUN && f.launchScale > 1)
            {
                double s = f.launchScale;
                f.vy = Math.Max(f.vy - g * s * s, -s * (cap - g));
                return;
            }
            f.vy -= g;
            if (f.vy < -cap) f.vy = Math.Max(-cap, f.vy + g * 2);
        }

        // The launch slows by LAUNCH_DECAY a frame, s² times that for a sped-up launch (s times as fast, so it stops in 1/s
        // the time having gone just as far).
        public static void DecayLaunch(Fighter f)
        {
            if (f.kbx == 0 && f.kby == 0)
            {
                f.launchScale = 1;
                return;
            }
            double decay = Mech.LAUNCH_DECAY * f.launchScale * f.launchScale;
            double len = SimMath.Hypot(f.kbx, f.kby);
            if (len <= decay)
            {
                f.kbx = 0;
                f.kby = 0;
                f.launchScale = 1;
            }
            else
            {
                double k = (len - decay) / len;
                f.kbx *= k;
                f.kby *= k;
            }
        }

        // Aerial DI after the launch: while a tumble launch carries them, the stick held across its path turns it a little
        // each frame (LAUNCH_BEND_RATE degrees at full tilt), up to LAUNCH_BEND_MAX in all. It turns the launch without
        // speeding it up or slowing it down: they bend the arc, they don't fly it.
        public static void BendLaunch(Fighter f)
        {
            if (f.state != FState.HITSTUN || !f.tumble || (f.kbx == 0 && f.kby == 0) || Mech.LAUNCH_BEND_MAX <= 0) return;
            double sx = f.input.lx, sy = f.input.ly;
            if (SimMath.Hypot(sx, sy) <= Mech.STICK_DEADZONE) return;
            double len = SimMath.Hypot(f.kbx, f.kby), ux = f.kbx / len, uy = f.kby / len;
            double perp = ux * sy - uy * sx; // + turns it anticlockwise (as DI does)
            double turn = SimMath.Clamp(f.launchBend + perp * Mech.LAUNCH_BEND_RATE, -Mech.LAUNCH_BEND_MAX, Mech.LAUNCH_BEND_MAX) - f.launchBend;
            if (turn == 0) return;
            f.launchBend += turn;
            double c = SimMath.CosDeg(turn), sn = SimMath.SinDeg(turn);
            f.kbx = len * (ux * c - uy * sn);
            f.kby = len * (ux * sn + uy * c);
        }

        public static void ApplyTraction(Fighter f, CharacterDef def, double mult = 1)
        {
            f.vx = SimMath.Approach(f.vx, 0, def.traction * mult);
        }

        static bool PointInSolid(Solid s, double px, double py) => px > s.x1 && px < s.x2 && py > s.y1 && py < s.y2;

        static int PushOutOfWalls(Fighter f, CharacterDef def, StageDef stage)
        {
            double hw = def.ecbW;
            double midY = f.y + def.ecbH / 2;
            int hit = 0;
            foreach (var s in stage.solids)
            {
                bool leftIn = PointInSolid(s, f.x - hw, midY);
                bool rightIn = PointInSolid(s, f.x + hw, midY);
                bool centerIn = PointInSolid(s, f.x, midY);
                if (!leftIn && !rightIn && !centerIn) continue;
                double cx = (s.x1 + s.x2) / 2;
                if (f.x < cx)
                {
                    f.x = s.x1 - hw - 0.01;
                    hit = -1;
                }
                else
                {
                    f.x = s.x2 + hw + 0.01;
                    hit = 1;
                }
            }
            return hit;
        }

        // Blocks (SimWorld) are walls for fighters walking on the ground too (only blocks:
        // stage solids keep their air-only walls, so stages play as before).
        static double BlockWalls(Fighter f, CharacterDef def, StageDef stage, double nx, ref PhysicsResult result)
        {
            double hw = def.ecbW, top = f.y + def.ecbH;
            for (int i = stage.blockSolid0; i < stage.solids.Count; i++)
            {
                var s = stage.solids[i];
                if (f.y >= s.y2 - 0.01 || top <= s.y1) continue;
                if (nx + hw <= s.x1 || nx - hw >= s.x2) continue;
                if (f.x <= (s.x1 + s.x2) / 2) { nx = s.x1 - hw - 0.01; result.wall = -1; }
                else { nx = s.x2 + hw + 0.01; result.wall = 1; }
                f.vx = 0;
                f.kbx = 0;
            }
            return nx;
        }

        // Shifts a fighter sideways (body pushing, SimWorld.PushFighters) without leaving its
        // footing: grounded fighters stay on their surface (nobody gets pushed off an edge) and
        // stop at blocks; airborne ones stop at walls. The push isn't their own movement, so
        // their velocity is left alone.
        public static void Nudge(Fighter f, CharacterDef def, StageDef stage, double dx)
        {
            if (f.grounded && f.groundId >= 0)
            {
                var surf = stage.surfaces[f.groundId];
                double vx = f.vx, kbx = f.kbx;
                double nx = f.x + dx;
                if (stage.blockSolid0 >= 0)
                {
                    var r = new PhysicsResult();
                    nx = BlockWalls(f, def, stage, nx, ref r);
                }
                f.vx = vx;
                f.kbx = kbx;
                f.x = SimMath.Clamp(nx, surf.x1, surf.x2);
                f.y = surf.YAt(f.x);
            }
            else
            {
                f.x += dx;
                PushOutOfWalls(f, def, stage);
            }
        }

        // Walking along the ground, the surface he should carry on onto at nx: a ramp (Jonesy's) that starts at his height
        // and climbs the way he's going, or (leaving the end of the one he's on) another at the height he's at. -1: none.
        static int Continuation(Fighter f, StageDef stage, Surface cur, double nx)
        {
            bool leaving = nx < cur.x1 || nx > cur.x2;
            double edgeY = cur.YAt(nx);
            int dir = SimMath.Sign(nx - f.x);
            for (int i = 0; i < stage.surfaces.Count; i++)
            {
                var s = stage.surfaces[i];
                if (i == f.groundId || nx < s.x1 || nx > s.x2) continue;
                if (!s.solid && f.dropTimer > 0 && f.dropSurface == i) continue;
                double sy = s.YAt(nx);
                if (System.Math.Abs(sy - edgeY) > 1.5) continue;
                if (leaving) return i;
                // still on his own surface: only a ramp climbing away from it takes him
                if (s.Sloped && !cur.Sloped && dir != 0 && SimMath.Sign(s.y2 - s.y) == dir && sy >= edgeY - 0.01) return i;
            }
            return -1;
        }

        public static PhysicsResult MoveAndCollide(Fighter f, CharacterDef def, StageDef stage)
        {
            var result = new PhysicsResult { ran = true, landed = -1 };
            if (f.grounded)
            {
                var surf = stage.surfaces[f.groundId];
                double nx = f.x + f.vx + f.kbx;
                if (stage.blockSolid0 >= 0) nx = BlockWalls(f, def, stage, nx, ref result);
                // onto a ramp that starts where he's walking (or off one onto the floor at its foot): carry on along it
                int onto = Continuation(f, stage, surf, nx);
                if (onto >= 0)
                {
                    f.groundId = onto;
                    surf = stage.surfaces[onto];
                }
                if (nx < surf.x1 || nx > surf.x2)
                {
                    if (CanWalkOff(f))
                    {
                        f.x = nx;
                        f.grounded = false;
                        f.groundId = -1;
                        result.walkedOff = true;
                        return result;
                    }
                    nx = SimMath.Clamp(nx, surf.x1, surf.x2);
                    f.vx = 0;
                    f.kbx = 0;
                }
                f.x = nx;
                f.y = surf.YAt(nx);
                return result;
            }

            double dx = f.vx + f.kbx;
            double dy = f.vy + f.kby;
            f.x += dx;
            int wall1 = PushOutOfWalls(f, def, stage);

            double prevBottom = f.y;
            double prevTop = f.y + def.ecbH;
            f.y += dy;

            if (dy <= 0)
            {
                int best = -1;
                double bestY = double.NegativeInfinity;
                for (int i = 0; i < stage.surfaces.Count; i++)
                {
                    var s = stage.surfaces[i];
                    if (!s.solid && f.dropTimer > 0 && f.dropSurface == i) continue;
                    if (!s.solid && f.ignorePlatforms) continue;
                    if (f.x < s.x1 || f.x > s.x2) continue;
                    double sy = s.YAt(f.x), sPrev = s.Sloped ? s.YAt(f.x - dx) : sy; // (a ramp: its height where he was, and is)
                    if (prevBottom >= sPrev - System.Math.Max(0, s.rise) - 0.001 && f.y <= sy && sy > bestY)
                    {
                        best = i;
                        bestY = sy;
                    }
                }
                if (best >= 0)
                {
                    f.y = bestY;
                    result.landed = best;
                }
            }
            else
            {
                foreach (var s in stage.solids)
                {
                    if (f.x <= s.x1 || f.x >= s.x2) continue;
                    if (prevTop <= s.y1 + 0.001 && f.y + def.ecbH > s.y1)
                    {
                        f.y = s.y1 - def.ecbH - 0.01;
                        if (f.vy > 0) f.vy = 0;
                        if (f.kby > 0) f.kby = -f.kby * 0.5;
                        result.ceiling = true;
                    }
                }
            }
            int wall2 = result.landed >= 0 ? 0 : PushOutOfWalls(f, def, stage);
            result.wall = wall1 != 0 ? wall1 : wall2;
            if (result.wall != 0)
            {
                if (f.kbx != 0 && SimMath.Sign(f.kbx) == -result.wall) f.kbx = -f.kbx * 0.8;
                if (SimMath.Sign(f.vx) == -result.wall) f.vx = 0;
            }
            return result;
        }

        public static PhysicsResult Step(SimWorld w, Fighter f, CharacterDef def, StageDef stage)
        {
            if (IsKinematic(f.state)) return new PhysicsResult { ran = false, landed = -1 };
            // held in a tractor beam: it lifts them (no gravity, no drifting), drawn toward its middle
            bool beam = f.beamed > 0;
            if (beam)
            {
                f.beamed--;
                f.vy = f.beamVy;
                f.kbx = f.kby = 0;
                f.fastFalling = false;
                f.vx = SimMath.Approach(f.vx, SimMath.Clamp((f.beamX - f.x) * 0.15, -1.2, 1.2), 0.25);
            }
            if (f.grounded)
            {
                if (f.vy > 0 || f.kby > 0.0001)
                {
                    f.grounded = false;
                    f.groundId = -1;
                }
                else
                {
                    f.vy = 0;
                    if (!f.noFriction) ApplyTraction(f, def, f.tractionMult * (f.slideTimer > 0 ? f.slick : 1)); // (sliding on a splash)
                }
            }
            // a lifting hold (Darwin's twin discs: HitboxDef.lift) raises them off the floor first
            if (f.grounded && f.psyHold > 0 && f.psyLiftLeft > 0 && f.state == FState.DIZZY) ApplyGravity(f, def);
            if (!f.grounded && !beam)
            {
                if (IsDriftState(f.state)) ApplyAirDrift(f, def);
                ApplyGravity(f, def);
                BendLaunch(f);
            }
            double kbx0 = f.kbx, kby0 = f.kby, vx0 = f.vx, y0 = f.y;
            var res = MoveAndCollide(f, def, stage);
            // knocked into a door in the wall: out of the one across the room instead
            if (stage.portals.Count > 0 && f.portalLock == 0 && TryPortal(w, f, def, stage, kbx0, vx0))
            {
                DecayLaunch(f);
                return res;
            }
            // slammed into breakable glass (Titans Tower: Inside's windows): a crack, or on the last hit straight through it
            if (stage.glass != null && res.wall != 0 && TryGlass(w, f, def, stage, res.wall, kbx0, vx0))
            {
                DecayLaunch(f);
                return res;
            }
            // a closed box's roof (the living Security Office's): a bounce off it, or smashed through by a launch that would KO
            if (stage.roof != null && TryRoof(w, f, def, stage, y0, kbx0, kby0))
            {
                DecayLaunch(f);
                return res;
            }
            // launched into a wall or a ceiling: it bounces them off (MoveAndCollide); the view gets an event for it
            if ((res.wall != 0 && kbx0 != 0 && Math.Sign(f.kbx) != Math.Sign(kbx0) && Math.Abs(kbx0) > 0.8)
                || (res.ceiling && kby0 > 0.8 && f.kby < 0))
                w.events.Add(new SimEvent { type = res.wall != 0 ? "wallBounce" : "ceilingBounce", port = f.port, x = f.x + (res.wall != 0 ? -res.wall * def.ecbW : 0),
                    y = res.wall != 0 ? f.y + def.ecbH * 0.5 : f.y + def.ecbH, kb = SimMath.Hypot(kbx0, kby0), dir = res.wall });
            DecayLaunch(f);
            if (f.grounded) f.kby = 0;
            return res;
        }

        // The Security Office's doors and vents (stage "portals"): someone knocked into one (moving into the wall with launch
        // speed, their middle inside its opening) comes out of its pair across the room the same instant: the same damage,
        // stocks, state and launch, still flying the same way, so back into the room; a short lockout so they can't be taken
        // straight back. Traversal only, never a KO. A sim step like any other (rolled back and replayed with the rest).
        public const int PORTAL_LOCK = 45;
        public static bool TryPortal(SimWorld w, Fighter f, CharacterDef def, StageDef stage, double kbx0, double vx0)
        {
            if (Math.Abs(kbx0) < 0.8) return false;
            double mid = f.y + def.ecbH * 0.5;
            for (int i = 0; i < stage.portals.Count; i++)
            {
                var p = stage.portals[i];
                if (Math.Sign(kbx0) != p.side) continue;                                  // (flying into this wall)
                if ((f.x + p.side * def.ecbW - p.x) * p.side < -2) continue;              // (touching its face)
                if (mid < p.y1 || mid > p.y2) continue;                                   // (their middle in the opening)
                if (p.pair < 0 || p.pair >= stage.portals.Count) continue;
                var q = stage.portals[p.pair];
                double ex = f.x, ey = f.y;
                f.x = q.x - q.side * (def.ecbW + 4);
                double outMid = SimMath.Clamp(q.y1 + (mid - p.y1), q.y1 + Math.Min(def.ecbH * 0.5, (q.y2 - q.y1) * 0.5), q.y2 - Math.Min(def.ecbH * 0.5, (q.y2 - q.y1) * 0.5));
                f.y = outMid - def.ecbH * 0.5;
                if (f.grounded && Math.Abs(f.y - ey) > 0.5) { f.grounded = false; f.groundId = -1; }
                f.kbx = kbx0;
                f.vx = vx0;
                f.prevX = f.x; f.prevY = f.y;   // (drawn there at once, not slid across the room)
                f.portalLock = PORTAL_LOCK;
                w.events.Add(new SimEvent { type = "doorway", port = f.port, x = ex, y = ey + def.ecbH * 0.5, dx = f.x, dy = f.y + def.ecbH * 0.5, dir = p.side, hits = i });
                return true;
            }
            return false;
        }

        // Whether a launch (kbx / kby as it was this tick, f.vy after this tick's gravity) carries someone at
        // `fromY` (their feet) up to `toY`: their flight played forward, the launch dying away at its decay (s² faster for a sped-up
        // launch) and gravity pulling, as the sim moves them (and the crowd's danger reading, CrowdBrain.DangerOf, plays it).
        // Launched or in a special: falls by the unpaced gravity (CharacterDef.hitGravity: MOVEMENT_PACE slows movement only).
        static bool Unpaced(Fighter f) => f.state == FState.HITSTUN || f.state == FState.TUMBLE || f.state == FState.SPECIAL;

        public static bool WouldReach(Fighter f, CharacterDef def, double kbx, double kby, double fromY, double toY)
        {
            double s = Math.Max(1, f.launchScale), y = fromY, vy = f.vy;
            bool unpaced = Unpaced(f);
            double decay = Math.Max(1e-3, Mech.LAUNCH_DECAY) * s * s, g = (unpaced ? def.hitGravity : def.gravity) * f.gravityMult,
                cap = (unpaced ? def.hitMaxFall : def.maxFall) * f.fallCapMult;
            bool hit = f.state == FState.HITSTUN || f.state == FState.TUMBLE;
            for (int i = 0; i < 600; i++)
            {
                double kl = SimMath.Hypot(kbx, kby);
                if (kl <= decay) { kbx = kby = 0; s = 1; decay = Math.Max(1e-3, Mech.LAUNCH_DECAY); }
                else { kbx *= (kl - decay) / kl; kby *= (kl - decay) / kl; }
                vy = hit && s > 1 ? Math.Max(vy - g * s * s, -s * (cap - g)) : Math.Max(vy - g, -cap);
                if (vy + kby <= 0) return false;   // (at the top of the arc)
                y += vy + kby;
                if (y >= toY) return true;
            }
            return false;
        }

        // A closed box's roof (stage "roof", the living Security Office's ceiling, wall to wall at roof.y). A fighter whose top
        // crosses its underside this tick (from below, inside the room) is stopped under it like a ceiling (half their upward
        // launch turned back down; "ceilingBounce" for a launched one) unless their launch would have carried them out the
        // top: their flight played on from the roof (WouldReach: the launch's decay and gravity) reaches the top blast zone.
        // Then they smash through it ("roofBreak": where, how hard) and fly on out, the KO the open-roofed room would have
        // given. Anyone already above it (on the way out) or below its edges isn't touched.
        // Static: nothing about it is kept per match, so rollback has nothing to restore. True: stopped.
        public static bool TryRoof(SimWorld w, Fighter f, CharacterDef def, StageDef stage, double y0, double kbx0, double kby0)
        {
            var rf = stage.roof;
            double top = f.y + def.ecbH, top0 = y0 + def.ecbH;
            if (top <= rf.y || top0 > rf.y + 0.01 || IsKinematic(f.state)) return false;
            var main = stage.solids[0];
            if (f.x < main.x1 || f.x > main.x2) return false;
            if (kby0 > 0 && stage.blast != null)
            {
                if (WouldReach(f, def, kbx0, kby0, rf.y - def.ecbH, stage.blast.top)) // (KO: their feet past the top line)
                {
                    w.events.Add(new SimEvent { type = "roofBreak", port = f.port, x = f.x, y = rf.y, kb = SimMath.Hypot(kbx0, kby0) });
                    return false;
                }
            }
            f.y = rf.y - def.ecbH - 0.01;
            if (f.vy > 0) f.vy = 0;
            if (f.kby > 0) f.kby = -f.kby * 0.5;
            if (kby0 > 0.8)
                w.events.Add(new SimEvent { type = "ceilingBounce", port = f.port, x = f.x, y = rf.y, kb = SimMath.Hypot(kbx0, kby0), dir = 0 });
            return true;
        }

        // Breakable glass (stage "glass"): a fighter launched into an intact glass wall at minSpeed or more toward it (their
        // launch, kbx, not their own movement: walking into it, jumping beside it or leaning on it never counts) is a slam:
        // the wall's hits go up by one and they're locked out GLASS_LOCK ticks, so one slam is one hit however long they stay
        // against it (the bounce off it, MoveAndCollide, already sends them away). Below the wall's hits it stops them like
        // any wall ("glassCrack": where, how hard, how many hits now); the hit that reaches them shatters it ("glassShatter"):
        // its solid leaves the world's geometry and they carry on through with their launch. True: through (no bounce).
        public const int GLASS_LOCK = 12;
        public static bool TryGlass(SimWorld w, Fighter f, CharacterDef def, StageDef stage, int wall, double kbx0, double vx0)
        {
            var gd = stage.glass;
            double toward = -wall * kbx0;   // (wall -1: the wall on their right, so moving +x is toward it)
            if (f.glassLock > 0 || toward < gd.minSpeed) return false;
            if (w.glassHits == null) return false;
            double mid = f.y + def.ecbH * 0.5;
            var b = w.BaseStage;
            for (int i = 0; i < gd.solids.Count; i++)
            {
                if (w.glassBroken[i]) continue;
                int si = gd.solids[i];
                if (si < 0 || si >= b.solids.Count) continue;
                var s = b.solids[si];
                double face = wall < 0 ? s.x1 : s.x2;
                if (Math.Abs(f.x - wall * def.ecbW - face) > 2) continue;   // (against this wall's face)
                if (mid < s.y1 || mid > s.y2) continue;
                w.glassHits[i]++;
                f.glassLock = GLASS_LOCK;
                double ey = mid;
                if (w.glassHits[i] >= gd.hits)
                {
                    w.BreakGlass(i);
                    f.kbx = kbx0;           // (straight on through, with their launch)
                    f.vx = vx0;
                    f.x += kbx0 + vx0;
                    w.events.Add(new SimEvent { type = "glassShatter", port = f.port, x = face, y = ey, dir = wall, hits = i, kb = toward });
                    return true;
                }
                w.events.Add(new SimEvent { type = "glassCrack", port = f.port, x = face, y = ey, dir = wall, hits = i, kb = toward, level = w.glassHits[i] });
                return false;
            }
            return false;
        }

        // An up special (or the helpless fall it ends in, or Grudge climbing on from it) that has just bumped the underside of the
        // deck close in under a ledge: from here SlideToLedge takes them round the corner to it instead of dropping them. Holding
        // down, or having only just let go of a ledge, turns it down as it does a grab.
        public static bool StartLedgeSlide(SimWorld w, Fighter f, CharacterDef def, StageDef stage)
        {
            bool climbing = def.climb != null && f.move == def.climb.wall;
            bool up = f.state == FState.FALL_SPECIAL
                || (f.state == FState.SPECIAL && f.move != null && (climbing || f.move.StartsWith("uspecial", StringComparison.Ordinal)));
            if (!up || f.ledgeRegrabLock > 0 || f.input.ly <= -0.5) return false;
            for (int i = 0; i < stage.ledges.Count; i++)
            {
                var L = stage.ledges[i];
                if (f.duoMate >= 0 && w.ledgeOwner[i] == f.duoMate) continue;
                double under = (L.x - f.x) * L.side;
                if (under < 0 || under > stage.LedgeGrace) continue;
                if (Math.Abs(f.y + def.ecbH - stage.solids[L.solidIndex].y1) > 0.05) continue; // (it was that deck, not a brick below it)
                f.slideLedge = i;
                if (climbing) f.EnterState(FState.FALL_SPECIAL); // (her claws come out of the wall)
                f.vx = f.vy = f.kbx = f.kby = 0;
                return true;
            }
            return false;
        }

        // A tick of that slide: out along the underside until they're clear of it, then up to the ledge. Anything else happening to
        // them (a hit, most of all) ends it. True: it moved them this tick.
        public static bool SlideToLedge(SimWorld w, Fighter f, CharacterDef def, StageDef stage)
        {
            if (f.slideLedge < 0) return false;
            if (f.state != FState.SPECIAL && f.state != FState.FALL_SPECIAL) { f.slideLedge = -1; return false; }
            var L = stage.ledges[f.slideLedge];
            f.vx = f.vy = f.kbx = f.kby = 0;
            double step = Mech.LEDGE_GRACE_SPEED, clear = L.x + L.side * (def.ecbW + 0.01);
            if ((clear - f.x) * L.side > 0) { f.x = SimMath.Approach(f.x, clear, step); return true; }
            double dx = L.x + L.side * def.ledgeHangX - f.x, dy = L.y - def.ledgeHangY - f.y, d = SimMath.Hypot(dx, dy);
            if (d <= step)
            {
                int ledge = f.slideLedge;
                f.slideLedge = -1;
                Actions.GrabLedge(w, f, def, ledge);
                return true;
            }
            f.x += dx / d * step;
            f.y += dy / d * step;
            return true;
        }

        public static int FindGrabbableLedge(SimWorld w, Fighter f, CharacterDef def, StageDef stage)
        {
            if (f.ledgeRegrabLock > 0) return -1;
            if (f.input.ly <= -0.5) return -1;
            double h = def.ecbH;
            for (int i = 0; i < stage.ledges.Count; i++)
            {
                var L = stage.ledges[i];
                if (w.ledgeOwner[i] == f.port) continue;
                if (f.duoMate >= 0 && w.ledgeOwner[i] == f.duoMate) continue; // (the M&M's never trump each other off a ledge)
                double outward = (f.x - L.x) * L.side;
                // Reach is measured from the near side of the body, so big fighters get the same
                // grab distance as small ones (and can grab while pressed against the wall).
                if (outward < -Mech.LEDGE_INWARD_TOLERANCE || outward > def.ecbW + Mech.LEDGE_BOX_X) continue;
                double dy = L.y - f.y;
                if (dy < h * 0.3 || dy > h * 1.12 + 9) continue; // from hip height up to a reach above the head
                return i;
            }
            return -1;
        }
    }
}
