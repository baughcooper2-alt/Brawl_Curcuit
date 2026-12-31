// =============================================================================
// Darwin.cs - Darwin's banana shield and his anti-gravity boots (opt-in by data: CharacterDef.ward / boots; the gauntlets: Gadgets.cs).
//
//   * The banana shield (WardSpec, side special): he fiddles with a projector, then tosses it on the ground (the "ward" event). Down, it
//     puts up a tall wall of light. Other people's shots bounce back off it, his now; what can't bounce ends there. It has `hp`: their
//     blows and their shots wear it down. Gone, there's no other for `cool` frames. Asked for one while it's out or on its way back
//     he hasn't got it: `none`, hands up at the camera.
//   * The boots (BootsSpec, down special): with both gauntlets on he builds the right one, then the left, on the ground. They stay on until
//     he's KO'd. With all four on, down special in the air turns him over and he falls UP. The underside of a stage or a platform,
//     or a wall, holds him: he walks on it. `frames` of it in all since he last stood on the ground. Down special again, an attack or
//     a jump turns them off (from a wall, a jump kicks off it).
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        void TickDarwin(Fighter f, CharacterDef def)
        {
            if (def.boots != null)
            {
                if (f.grounded || f.ledgeId >= 0) f.bootsLeft = def.boots.frames;
                if (f.bootsOn && !(f.state == FState.SPECIAL && def.boots.Is(f.move))) BootsOff(f, def);
            }
            if (def.ward != null) TickWard(f, def, def.ward);
        }

        // --- The banana shield -----------------------------------------------------------------------------------------------
        public static string WardMove(Fighter f, CharacterDef def, string id) =>
            def.ward == null || id != "sspecial" || (f.wardOn == 0 && f.wardCool <= 0) ? id : def.ward.none;

        // "ward": out of his hand.
        public void TossWard(Fighter f, CharacterDef def, MoveEvent e)
        {
            var s = def.ward;
            if (s == null || f.wardOn != 0) return;
            f.wardOn = 1;
            f.wardHp = s.hp;
            f.wardAge = 0;
            f.wardFace = f.facing;
            f.wardX = f.x + (e.x ?? 8) * f.facing;
            f.wardY = f.y + (e.y ?? 12);
            f.wardVX = s.toss * f.facing;
            f.wardVY = 0.9;
            f.wardHit.Clear();
            events.Add(new SimEvent { type = "wardToss", port = f.port, x = f.wardX, y = f.wardY, dir = f.facing });
        }

        void WardGone(Fighter f, WardSpec s, bool broken, int by)
        {
            events.Add(new SimEvent { type = broken ? "wardBreak" : "wardLost", port = f.port, attacker = by, x = f.wardX, y = f.wardY + (broken ? s.h * 0.5 : 0), dir = f.wardFace });
            f.wardOn = 0;
            f.wardCool = s.cool;
        }

        // The floor or platform between two heights at x (NaN: none).
        double FloorBetween(double x, double lo, double hi)
        {
            double best = double.NaN;
            foreach (var g in Stage.surfaces)
            {
                if (x < g.x1 || x > g.x2) continue;
                double y = g.YAt(x);
                if (y >= lo && y <= hi && (double.IsNaN(best) || y > best)) best = y;
            }
            return best;
        }

        void TickWard(Fighter f, CharacterDef def, WardSpec s)
        {
            if (f.wardOn == 0)
            {
                if (f.wardCool > 0 && --f.wardCool == 0 && f.IsActive) events.Add(new SimEvent { type = "wardReady", port = f.port, x = f.x, y = f.y + def.height * 0.6 });
                return;
            }
            if (!f.IsActive) { WardGone(f, s, false, -1); return; }
            f.wardAge++;
            if (f.wardOn == 1) // tumbling to the ground
            {
                double was = f.wardY;
                f.wardVY = Math.Max(-3, f.wardVY - 0.14);
                f.wardX += f.wardVX;
                f.wardY += f.wardVY;
                double y = f.wardVY <= 0 ? FloorBetween(f.wardX, f.wardY - 0.01, was + 0.5) : double.NaN;
                if (!double.IsNaN(y))
                {
                    f.wardY = y;
                    f.wardOn = 2;
                    f.wardAge = 0;
                    events.Add(new SimEvent { type = "wardUp", port = f.port, x = f.wardX, y = y, dir = f.wardFace });
                }
                else if (f.wardY < Stage.blast.bottom) WardGone(f, s, false, -1);
                return;
            }
            double floor = FloorBetween(f.wardX, f.wardY - 3, f.wardY + 3); // (a platform that moves carries it)
            if (double.IsNaN(floor)) { f.wardOn = 1; f.wardVX = 0; f.wardVY = 0; return; }
            f.wardY = floor;
            if (f.wardAge < s.rise) return;
            double y0 = f.wardY, y1 = f.wardY + s.h;
            // shots
            foreach (var p in projectiles)
            {
                if (p.dead || p.heldBy >= 0 || p.owner == f.port || p.owner < 0) continue;
                if (p.owner < fighters.Count && fighters[p.owner].team == f.team) continue;
                var pd = GameData.Character(p).projectiles[p.id];
                if (pd.sits || pd.inert || pd.mine || pd.rope || pd.dome > 0 || pd.pad > 0) continue;
                double r = pd.r + s.w;
                if (SimMath.DistSqSegSeg(p.prevX, p.prevY, p.x, p.y, f.wardX, y0, f.wardX, y1) > r * r) continue;
                double dmg = pd.hitbox != null ? pd.hitbox.dmg * p.power : 3;
                if (pd.Reflectable)
                {
                    if ((f.wardX - p.prevX) * p.vx < 0) continue; // (already on its way off)
                    p.vx = -p.vx * s.speed;
                    p.vy = -p.vy * 0.5;
                    p.facing = -p.facing;
                    p.x = f.wardX + (p.vx < 0 ? -r : r);
                    p.owner = f.port;
                    p.hitPorts.Clear();
                    events.Add(new SimEvent { type = "reflect", port = f.port, x = p.x, y = p.y, id = p.id });
                }
                else p.dead = true;
                if (WardHurt(f, s, dmg, -1, p.x, p.y)) return;
            }
            // blows: each attack of theirs once
            foreach (var v in fighters)
            {
                if (!v.IsActive || v.team == f.team || v.hitlag > 0) continue;
                int key = v.moveInstance * 8 + v.port;
                if (f.wardHit.Contains(key)) continue;
                foreach (var h in Combat.GetActiveHitboxes(v))
                {
                    double r = h.r + s.w;
                    if (h.hb.dmg <= 0 || SimMath.DistSqSegSeg(h.ax, h.ay, h.bx, h.by, f.wardX, y0, f.wardX, y1) > r * r) continue;
                    f.wardHit.Add(key);
                    if (f.wardHit.Count > 16) f.wardHit.RemoveAt(0);
                    if (WardHurt(f, s, h.hb.dmg, v.port, f.wardX, SimMath.Clamp((h.ay + h.by) / 2, y0, y1))) return;
                    break;
                }
            }
        }

        bool WardHurt(Fighter f, WardSpec s, double dmg, int by, double x, double y)
        {
            f.wardHp -= dmg;
            if (f.wardHp <= 0) { WardGone(f, s, true, by); return true; }
            events.Add(new SimEvent { type = "wardHit", port = f.port, attacker = by, x = x, y = y, dmg = dmg });
            return false;
        }

        // --- The anti-gravity boots ------------------------------------------------------------------------------------------
        public static bool AllFour(Fighter f) => f.gauntletR > 0 && f.gauntletL > 0 && f.bootR && f.bootL;

        // Down special once both gauntlets are on: the boot he hasn't got, or (all four on, in the air) the boots themselves.
        static string BootsMove(Fighter f, CharacterDef def)
        {
            var b = def.boots;
            if (b == null) return null;
            if (!f.bootR) return f.grounded ? b.buildR : null;
            if (!f.bootL) return f.grounded ? b.buildL : null;
            return !f.grounded && f.bootsLeft > 0 ? b.fly : null;
        }

        void BootsOff(Fighter f, CharacterDef def)
        {
            f.bootsOn = false;
            events.Add(new SimEvent { type = "bootsOff", port = f.port, x = f.x, y = f.y + def.ecbH * 0.5, level = f.bootsLeft > 0 ? 1 : 0 });
        }

        // What he can stand on upside down between two heights: the underside of a solid, or of a platform (NaN: nothing).
        double RoofBetween(double x, double lo, double hi)
        {
            double best = double.NaN;
            foreach (var s in Stage.solids)
                if (x > s.x1 && x < s.x2 && s.y1 >= lo && s.y1 <= hi && !(s.y1 >= best)) best = s.y1;
            foreach (var g in Stage.surfaces)
            {
                if (g.solid || x < g.x1 || x > g.x2) continue;
                double y = g.YAt(x);
                if (y >= lo && y <= hi && !(y >= best)) best = y;
            }
            return best;
        }

        // The three boot moves, every tick. True: that's all his move does.
        public bool BootsSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var b = def.boots;
            if (b == null || !b.Is(f.move)) return false;
            if (!f.bootsOn)
            {
                f.bootsOn = true;
                f.vy *= 0.4;
                f.vx *= 0.7;
                events.Add(new SimEvent { type = "bootsOn", port = f.port, x = f.x, y = f.y + def.ecbH * 0.5, dir = f.facing });
            }
            bool fly = f.move == b.fly, roof = f.move == b.roof;
            f.gravityMult = 0;
            f.fastFalling = false;
            bool off = --f.bootsLeft <= 0 || (f.stateFrame > 6 && f.Consume(BI.Special)) || f.Buffered(BI.Attack);
            bool jump = f.Buffered(BI.Jump);
            if (off || jump || f.grounded)
            {
                if (jump && !fly) // kicks off what he's standing on
                {
                    f.Consume(BI.Jump);
                    if (roof) { f.vy = -0.6; f.vx = f.input.lx * b.jumpX; }
                    else { f.facing = -f.facing; f.vx = f.facing * b.jumpX; f.vy = b.jumpY; }
                }
                BootsOff(f, def);
                f.gravityMult = 1;
                Actions.ToIdleOrAir(f);
                return true;
            }
            if (fly)
            {
                f.driftMult = 1;
                f.vy = SimMath.Approach(f.vy, b.rise, b.pull);
                if (f.stateFrame >= m.total - 1) f.stateFrame = 13; // (goes round for as long as he's up)
                return true;
            }
            f.driftMult = 0;
            f.vx = f.vy = 0;
            double go;
            if (roof)
            {
                double head = f.y + def.ecbH, y = RoofBetween(f.x, head - 3, head + 3);
                if (double.IsNaN(y)) { f.EnterStateDeferred(FState.SPECIAL, b.fly, true); return true; }
                f.y = y - def.ecbH - 0.01;
                go = Math.Abs(f.input.lx) > Mech.STICK_DEADZONE ? f.input.lx * b.speed : 0;
                if (go != 0) f.facing = SimMath.Sign(go);
                double next = RoofBetween(f.x + go * 2, y - 1, y + 1);
                if (!double.IsNaN(next)) f.vx = go; else go = 0;
                go = Math.Abs(go);
            }
            else
            {
                go = Math.Abs(f.input.ly) > Mech.STICK_DEADZONE ? f.input.ly * b.speed : 0;
                double x = f.x + f.facing * (def.ecbW + 1), y = f.y + def.ecbH * 0.5;
                if (!SolidAt(Stage, x, y)) { f.EnterStateDeferred(FState.SPECIAL, b.fly, true); return true; }
                if (SolidAt(Stage, x, y + go * 2)) f.vy = go;
                else if (go > 0) // over the top of it, the right way up again
                {
                    f.vx = f.facing * 0.8;
                    f.vy = b.jumpY * 0.85;
                    BootsOff(f, def);
                    f.gravityMult = 1;
                    f.EnterState(FState.AIR);
                    return true;
                }
                else go = 0;
            }
            // (the clip's frame is how far he's walked)
            double was = f.bootsWalk;
            f.bootsWalk += go;
            if (Math.Floor(was / b.loop * 2) != Math.Floor(f.bootsWalk / b.loop * 2))
                events.Add(new SimEvent { type = "bootsStep", port = f.port, x = roof ? f.x : f.x + f.facing * def.ecbW, y = f.y + def.ecbH * (roof ? 1 : 0.5) });
            double u = f.bootsWalk / b.loop;
            f.stateFrame = 8 + Math.Min(m.total - 10, (int)((u - Math.Floor(u)) * (m.total - 9)));
            return true;
        }

        // After he's moved: up against a wall or something's underside.
        void BootsMoved(Fighter f, CharacterDef def, PhysicsResult res)
        {
            var b = def.boots;
            if (f.state != FState.SPECIAL || f.move != b.fly || f.stateFrame < b.from || f.grounded) return;
            double head = f.y + def.ecbH, y = f.vy >= 0 || res.ceiling ? RoofBetween(f.x, Math.Min(head, f.prevY + def.ecbH) - 0.5, head + 0.6) : double.NaN;
            bool roof = !double.IsNaN(y);
            if (!roof && res.wall == 0) return;
            if (roof) f.y = y - def.ecbH - 0.01; else f.facing = -res.wall;
            f.bootsWalk = 0;
            f.vx = f.vy = f.kbx = f.kby = 0;
            f.EnterStateDeferred(FState.SPECIAL, roof ? b.roof : b.wall, true);
            events.Add(new SimEvent { type = "bootsGrip", port = f.port, x = roof ? f.x : f.x + f.facing * def.ecbW, y = roof ? y : f.y + def.ecbH * 0.5, id = roof ? "roof" : "wall", dir = f.facing });
        }
    }
}
