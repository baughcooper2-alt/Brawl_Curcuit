// =============================================================================
// AimReflect.cs - shared move mechanics:
//   * Aimed shots: while a move with MoveDef.aim is held, the stick aims it (an "aimGlow" event every few frames shows
//     where); the move's "aimProj" event fires the projectile along the stick (neutral: straight ahead).
//   * Reflectors: MoveDef.reflect turns back shots coming at the fighter's front (with "fling": shots from any side are
//     flung off in a random direction).
//   * Get-up attacks: the variant for how the fighter went down (tripped, face down), if their character has it.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public static partial class Actions
    {
        // the stick's way (neutral: straight ahead), not pointing back down into the floor while standing on it
        static (double x, double y) AimDir(Fighter f)
        {
            double ax = Lx(f), ay = Ly(f), mag = SimMath.Hypot(ax, ay);
            if (mag < Mech.STICK_DEADZONE) return (f.facing, 0);
            ax /= mag;
            ay /= mag;
            if (f.grounded && ay < -0.2) { ay = -0.2; double n = SimMath.Hypot(ax, ay); ax /= n; ay /= n; }
            return (ax, ay);
        }

        static void AimGlow(SimWorld w, Fighter f, CharacterDef def, MoveDef m)
        {
            var (ax, ay) = AimDir(f);
            f.aimX = ax;
            f.aimY = ay;
            w.events.Add(new SimEvent { type = "aimGlow", port = f.port, x = f.x + ax * def.height * 0.9, y = f.y + def.height * 0.75 + ay * def.height * 0.9, dx = ax, dy = ay });
        }

        static void AimProj(SimWorld w, Fighter f, CharacterDef def, MoveEvent e)
        {
            var (ax, ay) = AimDir(f);
            if (Math.Abs(ax) > 0.15) f.facing = SimMath.Sign(ax);
            var owner = def.MoveOwner(f.move);
            if (!owner.projectiles.TryGetValue(e.id, out var pd)) return;
            int before = w.projectiles.Count;
            Projectiles.Spawn(w, f, owner, e.id, 0, e.y ?? 0);
            if (w.projectiles.Count == before) return;
            var p = w.projectiles[w.projectiles.Count - 1];
            double reach = e.x ?? 0; // (out of the muzzle: that far along the aim)
            p.x = p.prevX = f.x + ax * reach;
            p.y = p.prevY = f.y + (e.y ?? 0) + ay * reach;
            double sp = Math.Abs(p.vx) > 0 ? Math.Abs(p.vx) : pd.speed;
            p.vx = ax * sp;
            p.vy = ay * sp + pd.vy;
            p.facing = ax < 0 ? -1 : 1;
            w.events.Add(new SimEvent { type = "aimShot", port = f.port, x = p.x, y = p.y, dx = ax, dy = ay, id = e.id });
        }

        // The get-up attack for how they went down: the trip one after a trip ("getupAttackTrip"), the face-down one on their
        // front ("getupAttackDown"), else the usual (face up); only the ones their character has.
        static string GetupAttack(Fighter f, CharacterDef def)
        {
            bool tripped = f.tripped;
            f.tripped = false;
            if (tripped && def.Move("getupAttackTrip") != null) return "getupAttackTrip";
            if (f.downFaceDown && def.Move("getupAttackDown") != null) return "getupAttackDown";
            return "getupAttack";
        }

        static void Reflect(SimWorld w, Fighter f, CharacterDef def, ReflectSpec rf)
        {
            if (f.stateFrame < rf.from || f.stateFrame > rf.to) return;
            if (f.stateFrame == rf.from && !rf.fling) w.events.Add(new SimEvent { type = "reflectFlash", port = f.port, x = f.x + f.facing * rf.x, y = f.y + rf.y, dir = f.facing });
            double cx = f.x + f.facing * rf.x, cy = f.y + rf.y;
            foreach (var p in w.projectiles)
            {
                if (p.dead || p.heldBy >= 0 || p.owner == f.port || p.owner < 0) continue;
                if (p.owner < w.fighters.Count && w.fighters[p.owner].team == f.team && w.teams) continue;
                var pd = GameData.Character(p.charId).projectiles[p.id];
                if (!pd.Reflectable) continue;
                if (SimMath.Hypot(p.x - cx, p.y - cy) > rf.r + pd.r) continue;
                if (rf.fling)
                {
                    // fling: caught from any side, flung off in a random direction at its own speed (x speed)
                    double sp = Math.Max(1.5, SimMath.Hypot(p.vx, p.vy)) * rf.speed, a = w.rng.Next() * Math.PI * 2;
                    p.vx = SimMath.Cos(a) * sp;
                    p.vy = SimMath.Sin(a) * sp;
                    p.facing = p.vx < 0 ? -1 : 1;
                }
                else
                {
                    if (p.vx * f.facing > 0.05) continue; // (only what's coming at the fighter's front)
                    p.vx = -p.vx * rf.speed;
                    p.vy = -p.vy * rf.speed * 0.5;
                    p.facing = -p.facing;
                }
                p.owner = f.port;
                p.power *= rf.dmg;
                p.hitPorts.Clear();
                w.events.Add(new SimEvent { type = "reflect", port = f.port, x = p.x, y = p.y, id = p.id });
            }
        }
    }
}
