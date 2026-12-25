// =============================================================================
// Briggs.cs - Briggs's kit (opt-in by data: CharacterDef.briggs, BriggsSpec).
//
//   * The boulder (neutral special): torn out of the floor and pushed along for as long as it's held; let go, it rolls on by itself.
//     It gets bigger, harder and (let go) faster with every step of floor it covers, pushed or not. One of them at a time.
//   * The minecart (side special): up out of the floor and he's in it. The stick speeds it up, brakes it and turns it round; jump,
//     special, or the end of the ride, and he's out of it with the cart going on alone. Off the edge of the arena he hops out by himself.
//     Into a wall, it's a wreck.
//   * The burrow (down special): under the floor he stands on, out of reach, along it with the stick, and up out of it claws first when
//     he lets go (or can't stay down any longer). In the air he dives, and goes under where he lands.
//   * The crate (up throw: Actions.Carry does the walking about): whoever's in it stays in longer the more damage they've taken, and
//     gets out sooner by struggling. A light hit doesn't make him let them go.
//   * The sinkhole (down smash): it draws in the feet of everyone standing near it before he comes up.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        // His boulders grow wherever they are; and a cart he's been knocked out of is gone.
        void TickBriggs(Fighter f, CharacterDef def)
        {
            var b = def.briggs;
            if (b == null) return;
            foreach (var p in projectiles)
            {
                if (p.dead || p.owner != f.port || p.id != b.boulder.shot) continue;
                p.rolled += Math.Abs(p.x - p.prevX);
                Grow(p, b.boulder);
            }
            bool riding = f.state == FState.SPECIAL && f.move == b.cart.move;
            if (f.inCart && !riding && !(f.state == FState.SPECIAL && (f.move == b.cart.outMove || f.move == b.cart.crash)))
                events.Add(new SimEvent { type = "cartWreck", port = f.port, x = f.x, y = f.y + 5, dir = f.facing });
            f.inCart = riding;
        }

        static void Grow(Projectile p, BoulderSpec s)
        {
            double t = Math.Min(1, p.rolled / Math.Max(1, s.grow));
            p.big = 1 + (s.size - 1) * t;
            p.power = 1 + (s.power - 1) * t;
        }

        // A tick of one of his specials before its events run. True: it's dealt with.
        public bool BriggsSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var b = def.briggs;
            if (b == null) return false;
            if (f.move == "nspecial") return BoulderUp(f, def, b.boulder);
            if (f.move == b.boulder.move) return BoulderPush(f, def, b.boulder);
            if (f.move == b.boulder.off) return BoulderOff(f, def, b.boulder);
            if (f.move == "sspecial")
            {
                f.vx *= 0.9;
                if (f.stateFrame < b.cart.ready) return false;
                f.EnterState(FState.SPECIAL, b.cart.move, true);
                f.loopFrames = 0;
                f.vx = f.facing * b.cart.speed * 0.45;
                f.inCart = true;
                return true;
            }
            if (f.move == b.cart.move) return CartRide(f, def, b.cart);
            if (f.move == "dspecial")
            {
                if (!f.grounded) { f.EnterState(FState.SPECIAL, b.burrow.dive, true); return true; }
                f.vx = 0;
                return f.stateFrame >= b.burrow.ready && GoUnder(f, b.burrow);
            }
            if (f.move == b.burrow.landMove) { f.vx = 0; return f.stateFrame >= b.burrow.land && GoUnder(f, b.burrow); }
            if (f.move == b.burrow.move) return Burrow(f, def, b.burrow);
            return false;
        }

        // --- The boulder ------------------------------------------------------------------------------------------------------------
        // Its near side stays `gap` ahead of him, whatever size it is.
        static double BoulderAhead(CharacterDef def, BoulderSpec s, double big) => s.gap + def.projectiles[s.shot].r * big;

        bool BoulderUp(Fighter f, CharacterDef def, BoulderSpec s)
        {
            if (f.grounded) f.vx = 0;
            if (f.stateFrame < s.ready) return false;
            Projectiles.Spawn(this, f, def, s.shot, BoulderAhead(def, s, 1), 0);
            f.EnterState(FState.SPECIAL, s.move, true);
            f.loopFrames = 0;
            return true;
        }

        // Keeps it against his hands. False: it's gone (broken on someone, or over the edge).
        bool Shoulder(Fighter f, CharacterDef def, BoulderSpec s)
        {
            var p = OwnShot(f, s.shot);
            if (p == null || p.y < f.y - 5) return false;
            Grow(p, s);
            p.x = f.x + f.facing * BoulderAhead(def, s, p.big);
            p.facing = f.facing;
            p.vx = 0;
            p.life = def.projectiles[s.shot].life;
            return true;
        }

        bool BoulderPush(Fighter f, CharacterDef def, BoulderSpec s)
        {
            f.driftMult = 0;
            f.noFriction = true;
            bool have = Shoulder(f, def, s);
            if (!have || !f.Held(Btn.Special) || !f.grounded || ++f.loopFrames >= s.hold)
            {
                if (f.grounded) f.vx = have ? f.facing * s.push : 0;
                f.EnterState(FState.SPECIAL, s.off, true);
                return true;
            }
            f.vx = SimMath.Approach(f.vx, FloorAhead(f, 2) ? f.facing * s.push : 0, 0.08);
            if (f.stateFrame >= 48) f.stateFrame = 0;
            return false;
        }

        bool BoulderOff(Fighter f, CharacterDef def, BoulderSpec s)
        {
            if (f.stateFrame > 5) return false;
            if (!Shoulder(f, def, s) || f.stateFrame < 5) return false;
            var p = OwnShot(f, s.shot);
            double t = Math.Min(1, p.rolled / Math.Max(1, s.grow));
            p.vx = f.facing * (s.slow + (s.fast - s.slow) * t);
            events.Add(new SimEvent { type = "boulderOff", port = f.port, x = p.x, y = p.y, dir = f.facing, level = t });
            return false;
        }

        // Is there floor `d` ahead of his feet, on what he's standing on?
        bool FloorAhead(Fighter f, double d)
        {
            if (!f.grounded || f.groundId < 0 || f.groundId >= Stage.surfaces.Count) return true;
            var s = Stage.surfaces[f.groundId];
            double x = f.x + f.facing * d;
            return x > s.x1 && x < s.x2;
        }

        // --- The minecart -----------------------------------------------------------------------------------------------------------
        bool CartRide(Fighter f, CharacterDef def, CartSpec c)
        {
            f.driftMult = 0;
            f.noFriction = true;
            if (f.stateFrame >= 40) f.stateFrame = 1;
            // Off the edge of the arena with nothing under him, the ride's nearly over: he hops out in time to get back.
            if (!f.grounded && !FloorUnder(f)) f.loopFrames = Math.Max(f.loopFrames, c.frames - c.air);
            bool jump = f.Consume(BI.Jump), done = ++f.loopFrames >= c.frames;
            if (jump || done || (f.loopFrames > 6 && f.Consume(BI.Special)))
            {
                CartAlone(f, def, c);
                return true;
            }
            double x = Math.Abs(f.input.lx) > Mech.STICK_DEADZONE ? f.input.lx : 0;
            bool back = x * f.facing < -0.35;
            if (f.grounded)
            {
                // the stick back: the brakes, and round it comes once it's stopped
                f.vx = SimMath.Approach(f.vx, back ? 0 : f.facing * c.speed, back ? c.accel * 2.2 : c.accel);
                if (back && Math.Abs(f.vx) < 0.05)
                {
                    f.facing = -f.facing;
                    f.hitVictims.Clear();
                    events.Add(new SimEvent { type = "cartTurn", port = f.port, x = f.x, y = f.y, dir = f.facing });
                }
            }
            else if (back) f.vx = SimMath.Approach(f.vx, 0, c.accel);
            return false;
        }

        bool FloorUnder(Fighter f)
        {
            foreach (var s in Stage.solids) if (f.x > s.x1 && f.x < s.x2 && f.y >= s.y2 - 1) return true;
            return false;
        }

        // Out of it he goes, and it goes on.
        void CartAlone(Fighter f, CharacterDef def, CartSpec c)
        {
            double v = f.vx;
            Projectiles.Spawn(this, f, def, c.shot, 0, 0.2);
            var p = projectiles[projectiles.Count - 1];
            p.facing = f.facing;
            p.vx = f.facing * Math.Max(c.speed, Math.Abs(v));
            foreach (int port in f.hitVictims) p.hitPorts.Add(port);
            f.EnterState(FState.SPECIAL, c.outMove, true);
            f.grounded = false;
            f.groundId = -1;
            f.vx = v * 0.35;
            f.vy = c.jump;
            events.Add(new SimEvent { type = "cartJump", port = f.port, x = f.x, y = f.y, dir = f.facing });
        }

        // After he's moved: the cart into a wall.
        void BriggsMoved(Fighter f, CharacterDef def, PhysicsResult res)
        {
            var c = def.briggs.cart;
            if (f.state != FState.SPECIAL || f.move != c.move || res.wall != -f.facing) return;
            f.vx = -f.facing * 0.9;
            f.vy = 1.5;
            f.grounded = false;
            f.groundId = -1;
            f.EnterStateDeferred(FState.SPECIAL, c.crash, true);
            events.Add(new SimEvent { type = "cartWreck", port = f.port, x = f.x + f.facing * 6, y = f.y + 5, dir = f.facing });
        }

        // --- The burrow -------------------------------------------------------------------------------------------------------------
        bool GoUnder(Fighter f, BurrowSpec b)
        {
            f.EnterState(FState.SPECIAL, b.move, true);
            f.loopFrames = 0;
            f.vx = 0;
            f.iframe = true;
            return true;
        }

        // Under the floor (the view: nothing of him but the dirt he throws up).
        public static bool Underground(Fighter f, CharacterDef def) => def.briggs != null && f.state == FState.SPECIAL && f.move == def.briggs.burrow.move;

        bool Burrow(Fighter f, CharacterDef def, BurrowSpec b)
        {
            f.iframe = true;
            f.driftMult = 0;
            f.noFriction = true;
            if (!f.grounded) { f.EnterState(FState.SPECIAL, b.outMove, true); return true; } // (the floor's gone from over him)
            int n = ++f.loopFrames;
            bool up = !f.Held(Btn.Special) || f.Consume(BI.Attack) || f.Consume(BI.Jump);
            if (n >= b.frames || (n >= b.min && up))
            {
                f.vx *= 0.25;
                f.EnterState(FState.SPECIAL, b.outMove, true);
                return true;
            }
            double x = Math.Abs(f.input.lx) > Mech.STICK_DEADZONE ? f.input.lx : 0;
            if (Math.Abs(x) > 0.2) f.facing = SimMath.Sign(x);
            f.vx = SimMath.Approach(f.vx, x * b.speed, 0.28);
            if (f.vx * f.facing > 0 && !FloorAhead(f, 4)) f.vx = 0;
            if (n % 7 == 1) events.Add(new SimEvent { type = "briRumble", port = f.port, x = f.x, y = f.y, dir = f.facing, level = Math.Abs(f.vx) / b.speed });
            if (f.stateFrame >= 40) f.stateFrame = 1;
            return false;
        }

        // --- The crate --------------------------------------------------------------------------------------------------------------
        public static bool Carrying(Fighter f, CharacterDef def) =>
            def.briggs != null && f.state == FState.THROW && f.move == def.briggs.cargo.move && f.stateFrame >= (def.Move(f.move)?.carry?.from ?? 0);

        // Is he moving whoever he's got through his crate (Actions.KeepClear leaves them alone)?
        public static bool Crated(CharacterDef def, string move) => def.briggs != null && move != null && (move == def.briggs.cargo.move || move.StartsWith("cargo"));

        public static int CargoTime(CargoSpec c, double percent) => Math.Min(c.max, c.floor + (int)(percent * c.perPercent));

        // How much of their time is left (the HUD), 0..1.
        public double CargoLeft(Fighter f, CharacterDef def)
        {
            if (!Carrying(f, def)) return 0;
            var v = Actions.Partner(this, f);
            return v == null ? 0 : SimMath.Clamp(f.grabTimer / (double)Math.Max(1, CargoTime(def.briggs.cargo, v.percent)), 0, 1);
        }

        // They've got themselves out: up over his shoulder and away.
        public void CargoEscape(Fighter f, Fighter v)
        {
            Actions.ReleaseGrab(this, f, v);
            v.grounded = false;
            v.groundId = -1;
            v.vx = -f.facing * 0.8;
            v.vy = 1.9;
            events.Add(new SimEvent { type = "cargoOut", port = f.port, x = v.x, y = v.y, dir = -f.facing });
        }

        // --- The sinkhole -----------------------------------------------------------------------------------------------------------
        public void BriggsGround(Fighter f, CharacterDef def)
        {
            var s = def.briggs?.sink;
            if (s == null || f.move != s.move || f.stateFrame < s.from || f.stateFrame > s.to || f.hitlag > 0) return;
            foreach (var v in fighters)
            {
                if (v.port == f.port || v.team == f.team || !v.IsActive || !v.grounded || Math.Abs(v.y - f.y) > 3 || Combat.IsIntangible(v)) continue;
                double dx = f.x - v.x, d = Math.Abs(dx);
                if (d > s.reach || d < 7) continue;
                Physics.Nudge(v, GameData.Character(v.charId), Stage, Math.Sign(dx) * Math.Min(s.pull, d - 7));
            }
        }
    }
}
