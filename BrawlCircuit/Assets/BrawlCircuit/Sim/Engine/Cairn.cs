// =============================================================================
// Cairn.cs - Cairn's kit (opt-in by data: CharacterDef.cairn, CairnSpec; MoveDef.crystal; HitboxDef.crystal / unblockable).
//
//   * The crystal bar (Fighter.crystal, 0..BarSpec.full): it grows while nobody hits him. A blow knocks some off and stops it growing
//     for a while.
//   * A move with a `crystal` cost takes it as it lands on somebody and hits harder for it. One with a "crystal" event spends it on that
//     frame, hit or miss. Short of the cost he pays what's left, for that share of the bonus (Fighter.crystalShare); with nothing, it's
//     the plain move. A hitbox with a `crystal` share is only out if he paid that much.
//   * Geode (neutral special): in his shell for as long as it's held. The bar grows faster, nothing comes off him, and small hits don't
//     move him (the move's own armour). A grab drags him out.
//   * Shard Shot (side special): the piece is as big, and hits as hard, as the crystal he paid for it. It bounces once, shedding some of
//     both (ProjectileDef.chip); a small one breaks there.
//   * Booster (up special): the more he pays, the higher it throws him.
//   * Full Plating (two bars): for a while small blows don't flinch him, and nothing comes off him.
//   * His Circuit Breaker: down on all fours, his back is a gun he turns, slowly, with the stick. When it's over the bar is empty.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        void TickCairn(Fighter f, CharacterDef def)
        {
            var s = def.cairn;
            if (s == null || !f.IsActive || phase != "playing") return;
            if (f.plating > 0 && --f.plating == 0) events.Add(new SimEvent { type = "platingOff", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
            if (f.state == FState.SPECIAL && (f.move == s.turret.aim || f.move == s.turret.end)) return; // (spent)
            int k = InGeode(f, s) ? s.bar.geode : 1;
            if (f.crystalWait > 0) { f.crystalWait -= k; return; }
            if (f.crystal >= s.bar.full) return;
            f.crystal = Math.Min(s.bar.full, f.crystal + k * s.bar.perSecond / Mech.TickRate);
            if (f.crystal >= s.bar.full) events.Add(new SimEvent { type = "crystalFull", port = f.port, x = f.x, y = f.y + def.height * 0.7 });
        }

        static bool InGeode(Fighter f, CairnSpec s) => f.state == FState.SPECIAL && f.move == s.geode.hold;

        // What a blow of dmg knocks off him (Combat.ApplyDamage): nothing in his shell, plated, or in his Circuit Breaker.
        public void KnockCrystal(Fighter v, CharacterDef vdef, double dmg)
        {
            var s = vdef.cairn;
            if (s == null || dmg <= 0 || v.plating > 0 || InGeode(v, s) || (v.state == FState.SPECIAL && v.move == s.turret.aim)) return;
            v.crystalWait = s.bar.pause;
            double lost = Math.Min(v.crystal, SimMath.Clamp(dmg * s.bar.perDamage, s.bar.least, s.bar.most));
            if (lost <= 0) return;
            v.crystal -= lost;
            events.Add(new SimEvent { type = "crystalLost", port = v.port, x = v.x, y = v.y + vdef.height * 0.6, dmg = lost, level = v.crystal / s.bar.full });
        }

        // Pays for the move he's in, once: the share of its cost (0..1) that he had.
        public double SpendCrystal(Fighter f, CharacterDef def, MoveDef m)
        {
            if (def.cairn == null || m?.crystal == null) return 0;
            if (f.crystalInst == f.moveInstance) return f.crystalShare;
            var c = m.crystal;
            double held = m.HasCharge ? Math.Min(1, f.chargeFrames / (double)m.chargeMax) : 0; // (a smash can be held longer: that adds no more)
            double want = c.most > 0 ? c.cost + (c.most - c.cost) * held : c.charge ? c.cost * (0.25 + 0.75 * held) : c.cost;
            double paid = Math.Min(f.crystal, want);
            f.crystal -= paid;
            f.crystalInst = f.moveInstance;
            f.crystalShare = paid / Math.Max(c.cost, c.most);
            if (paid > 0) events.Add(new SimEvent { type = "crystalSpent", port = f.port, x = f.x, y = f.y + def.height * 0.5, id = f.move, dmg = paid, level = f.crystalShare });
            return f.crystalShare;
        }

        // What crystal adds to a blow of his landing at x, y.
        public double CrystalBlow(Fighter a, CharacterDef adef, string move, double x, double y)
        {
            var m = adef.cairn != null && move == a.move ? Actions.MoveOf(a) : null;
            if (m?.crystal == null || m.crystal.add <= 0) return 0;
            double share = SpendCrystal(a, adef, m);
            if (share <= 0) return 0;
            events.Add(new SimEvent { type = "crystalHit", port = a.port, x = x, y = y, id = a.move, level = share, dir = a.facing });
            return m.crystal.add * share;
        }

        public static bool PaidFor(Fighter f, HitboxDef hb) => f.crystalInst == f.moveInstance && f.crystalShare >= hb.crystal - 1e-9;

        // Booster ("boost" move event): x, y at a full payment, `least` of the height at none.
        public void Boost(Fighter f, MoveDef m, MoveEvent e)
        {
            f.vx = (e.x ?? 0) * f.facing;
            f.vy = (e.y ?? 0) * (m.crystal.least + (1 - m.crystal.least) * (f.crystalInst == f.moveInstance ? f.crystalShare : 0));
            f.fastFalling = false;
        }

        // The shard has just left his hand (Projectiles.Spawn): cut to what he paid for it.
        public void CutShard(Fighter f, CharacterDef def, Projectile p, ProjectileDef d)
        {
            var s = def.cairn.shard;
            var c = Actions.MoveOf(f)?.crystal;
            double paid = c != null && f.crystalInst == f.moveInstance ? f.crystalShare * c.most : 0;
            double k = c != null ? SimMath.Clamp((paid - c.cost) / Math.Max(1, c.most - c.cost), 0, 1) : 0;
            p.big = s.least + (1 - s.least) * k;
            p.power = (s.weak + (d.hitbox.dmg - s.weak) * k) / d.hitbox.dmg;
        }

        // A tick of one of his specials before its events run. True: it's dealt with.
        public bool CairnSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var s = def.cairn;
            if (s == null) return false;
            var g = s.geode;
            if (f.move == g.into || f.move == g.hold)
            {
                if (f.grounded) f.vx *= 0.8;
                if (f.move == g.into)
                {
                    if (f.stateFrame < g.ready) return false;
                    f.EnterState(FState.SPECIAL, g.hold, true);
                    return true;
                }
                if (!f.Held(Btn.Special)) { f.EnterState(FState.SPECIAL, g.outMove, true); return true; }
                if (f.stateFrame >= m.total) f.stateFrame = 1;
                return false;
            }
            var t = s.turret;
            if (def.breaker != null && f.move == def.breaker.move)
            {
                if (f.stateFrame < m.total) return false;
                f.EnterState(FState.SPECIAL, t.aim, true);
                f.loopFrames = 0;
                f.backAngle = 0;
                return true;
            }
            return f.move == t.aim && Turret(f, def, m, t);
        }

        // His Circuit Breaker, once he's down. backAngle: degrees his back leans over from straight up (+: to the right).
        bool Turret(Fighter f, CharacterDef def, MoveDef m, CairnTurret t)
        {
            f.vx = 0;
            if (!f.grounded) { f.gravityMult = 0; f.vy = 0; } // (out in the air he hangs there)
            double lx = f.input.lx, ly = f.input.ly;
            if (SimMath.Hypot(lx, ly) >= 0.5 && (ly > 0 || Math.Abs(lx) > 0.2)) // (straight down says nothing about which side)
                f.backAngle = SimMath.Approach(f.backAngle, SimMath.Clamp(SimMath.Atan2(lx, ly) * 180 / Math.PI, -t.arc / 2, t.arc / 2), t.turn);
            f.crystal = def.cairn.bar.full * Math.Max(0, 1 - f.loopFrames / (double)t.frames);
            if (f.loopFrames % t.every == 0) Volley(f, def, t);
            if (++f.loopFrames >= t.frames)
            {
                f.crystal = 0;
                f.EnterState(FState.SPECIAL, t.end, true);
                return true;
            }
            if (f.stateFrame >= m.total) f.stateFrame = 1;
            return false;
        }

        // (one volley hits anybody once: they share a group)
        void Volley(Fighter f, CharacterDef def, CairnTurret t)
        {
            int group = nextUid++;
            double speed = def.projectiles[t.shot].speed;
            for (int i = 0; i < t.count; i++)
            {
                double a = f.backAngle + (i - (t.count - 1) * 0.5) * t.spread, ux = SimMath.SinDeg(a), uy = SimMath.CosDeg(a);
                Projectiles.Spawn(this, f, def, t.shot, t.outBy * ux * f.facing, t.up + t.outBy * uy);
                var p = projectiles[projectiles.Count - 1];
                p.group = group;
                p.vx = speed * ux;
                p.vy = speed * uy;
                p.facing = ux < 0 ? -1 : 1;
            }
            events.Add(new SimEvent { type = "barrage", port = f.port, x = f.x, y = f.y + t.up, dx = SimMath.SinDeg(f.backAngle), dy = SimMath.CosDeg(f.backAngle) });
        }

        // His move event "plating".
        public void PlateUp(Fighter f, CharacterDef def)
        {
            f.plating = def.cairn.plating.frames;
            events.Add(new SimEvent { type = "platingOn", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
        }

        // Too light to move him in it? (dmg: as dealt)
        public static bool Plated(Fighter v, CharacterDef vdef, double dmg) => v.plating > 0 && vdef.cairn != null && dmg < vdef.cairn.plating.armor;
    }
}
