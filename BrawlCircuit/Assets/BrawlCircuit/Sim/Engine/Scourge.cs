// =============================================================================
// Scourge.cs - Scourge's kit (opt-in by data: CharacterDef.anchor / regen; ProjectileDef.anchor).
//
//   * The anchor (AnchorSpec) is one of his projectiles from the moment it leaves his hand until it's back in it, always on its
//     chain: flying (Out), stuck where it came down (Lodged), or on its way home (Reel, ReelFast, Yank, Heave). While there is
//     one he's Away (Fighter.anchorOut): lighter and quicker (AnchorSpec.away), and his gearMoves tagged "away" are swapped in.
//   * It carries straight for its `reach` (further charged: reach2), then drops. A `rebound` one comes home off whoever it hits.
//     Past the end of the chain, off the stage, or left behind when he walks off, it comes home by itself.
//   * His neutral special Away ("anchorReel") starts it home; held, it comes quicker. His side special Away hauls him to it. His
//     down special Away is a parry: caught, "anchorYank" brings it back through whoever hit him. "anchorHeave": his first super.
//   * His down air lets it fall: on the floor it's lodged; the chain snapping tight first (`taut`) takes him down with it.
//   * Nobody hitting him for RegenSpec.after frames, he heals perSecond a second until somebody does.
//   * Ink ("ink" move event, his down throw): whoever he threw moves INK_SLOW as fast for v frames.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        public const double INK_SLOW = 0.85;
        // Projectile.anchorMode
        public const int Out = 0, Lodged = 1, Reel = 2, ReelFast = 3, Yank = 4, Heave = 5, Taut = 6;

        // What he's like without the weight of it (null: Home, or anyone else).
        public static AwaySpec Light(Fighter f, CharacterDef def) => f.anchorOut ? def.anchor?.away : null;

        // His pace now against his own Home one (`of`: which of them), and anyone's covered in ink.
        public static double Pace(Fighter f, CharacterDef def, Func<AwaySpec, double> of) => (Light(f, def) is AwaySpec a ? of(a) : 1) * InkMult(f);

        public static double Weight(Fighter f, CharacterDef def) => Light(f, def)?.weight ?? def.weight;

        // How fast somebody covered in ink gets about.
        public static double InkMult(Fighter f) => f.inkSlow > 0 ? INK_SLOW : 1;

        public Projectile AnchorOf(Fighter f)
        {
            foreach (var p in projectiles)
                if (!p.dead && p.owner == f.port && p.charId == f.charId && GameData.Character(p.charId).projectiles[p.id].anchor) return p;
            return null;
        }

        static (double x, double y) Hand(Fighter f, CharacterDef def) => (f.x + f.facing * def.height * 0.2, f.y + def.height * 0.55);

        void TickScourge(Fighter f, CharacterDef def)
        {
            if (f.inkSlow > 0 && --f.inkSlow == 0) events.Add(new SimEvent { type = "inkOff", port = f.port, x = f.x, y = f.y });
            if (def.anchor != null) f.anchorOut = AnchorOf(f) != null; // (whatever became of it)
            if (def.regen == null || !f.IsActive) return;
            if (f.percent <= 0) { f.unhit = Math.Min(f.unhit + 1, def.regen.after); return; }
            if (++f.unhit < def.regen.after) return;
            int gone = f.unhit - def.regen.after, every = Math.Max(1, (int)Math.Round(60 / def.regen.perSecond));
            if (gone == 0) events.Add(new SimEvent { type = "regenOn", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
            if (gone % every != every - 1) return;
            f.percent = Math.Max(0, f.percent - 1);
            events.Add(new SimEvent { type = "regen", port = f.port, x = f.x, y = f.y + def.height * 0.5, dmg = 1 });
        }

        // It has just left his hand (Projectiles.Spawn).
        public void AnchorAway(Fighter f, CharacterDef def, Projectile p, ProjectileDef d)
        {
            foreach (var o in projectiles) if (o != p && !o.dead && o.owner == f.port && GameData.Character(o.charId).projectiles[o.id].anchor) o.dead = true; // (he has the one)
            double k = Math.Max(0, Math.Min(1, (p.power - 1) / Math.Max(0.01, d.powerPerSec * 50 / 60)));
            p.anchorLeft = d.reach2 > 0 ? d.reach + (d.reach2 - d.reach) * k : d.reach;
            p.anchorMode = Out;
            f.anchorOut = true;
        }

        void AnchorHome(Fighter f, Projectile p, double x, double y)
        {
            p.dead = p.caught = true;
            f.anchorOut = false;
            events.Add(new SimEvent { type = "anchorHome", port = f.port, x = x, y = y, level = p.anchorMode });
            var def = GameData.Character(f.charId);
            if (f.state == FState.SPECIAL && f.move == "nspecialAway") Actions.ToIdleOrAir(f);
        }

        void ComeHome(Fighter f, Projectile p, int mode)
        {
            if (p.anchorMode == Lodged) events.Add(new SimEvent { type = "anchorLoose", port = f.port, x = p.x, y = p.y, level = mode });
            p.anchorMode = mode;
            p.landed = false;
            p.hitPorts.Clear();
        }

        // A tick of the anchor out on its chain (in place of the rest of Projectiles.Step).
        public void AnchorStep(Projectile p, ProjectileDef d, StageDef stage)
        {
            var f = fighters[p.owner];
            var def = GameData.Character(f.charId);
            if (!f.IsActive || def.anchor == null || p.charId != f.charId) { p.dead = true; f.anchorOut = false; return; }
            var s = def.anchor;
            p.age++;
            f.anchorOut = true;
            var (hx, hy) = Hand(f, def);
            double dx = hx - p.x, dy = hy - p.y, far = SimMath.Hypot(dx, dy);
            f.ropeOn = true;
            switch (p.anchorMode)
            {
                case Lodged:
                    p.vx = p.vy = 0;
                    if (far > s.chain + 10) ComeHome(f, p, Reel); // (he's gone further than the chain does: out it comes)
                    break;
                case Reel: case ReelFast: case Heave:
                {
                    double v = p.anchorMode == Reel ? s.reel : p.anchorMode == ReelFast ? s.reelFast : s.heave;
                    if (far <= v + 3) { AnchorHome(f, p, hx, hy); return; }
                    p.vx = dx / far * v;
                    p.vy = dy / far * v;
                    p.x += p.vx;
                    p.y += p.vy;
                    break;
                }
                case Yank: // through whoever hit him first, then home
                {
                    var t = p.target >= 0 ? fighters[p.target] : null;
                    if (t == null || !t.IsActive || p.hitPorts.Contains(p.target)) { p.anchorMode = Heave; break; }
                    double ty = t.y + GameData.Character(t.charId).height * 0.5, ex = t.x - p.x, ey = ty - p.y, e = Math.Max(0.01, SimMath.Hypot(ex, ey)), v = Math.Min(s.yank, e);
                    p.vx = ex / e * v;
                    p.vy = ey / e * v;
                    p.x += p.vx;
                    p.y += p.vy;
                    if (e <= s.yank && ++p.bounced > 3) p.anchorMode = Heave; // (it went through them: dodged)
                    break;
                }
                case Taut: // it has him by the sleeve: down they go together
                    if (f.grounded || f.state != FState.AIR_ATTACK) { if (f.grounded) AnchorHome(f, p, hx, hy); else ComeHome(f, p, Reel); return; }
                    f.vy = Math.Min(f.vy, -d.tautPull);
                    f.vx *= 0.9;
                    p.x = f.x + f.facing * 2;
                    p.y = f.y - 1.5;
                    p.vx = 0;
                    p.vy = f.vy;
                    break;
                default:
                    AnchorFly(f, p, d, s, stage, hx, hy);
                    break;
            }
            f.tetherX = p.x;
            f.tetherY = p.y;
            if (Math.Abs(p.vx) > 0.01) p.facing = p.vx > 0 ? 1 : -1;
        }

        void AnchorFly(Fighter f, Projectile p, ProjectileDef d, AnchorSpec s, StageDef stage, double hx, double hy)
        {
            if (p.anchorLeft > 0) p.anchorLeft -= Math.Abs(p.vx);
            else { p.vy -= d.gravity; if (d.reach > 0) p.vx *= 0.85; }
            p.x += p.vx;
            p.y += p.vy;
            double dx = p.x - hx, dy = p.y - hy, far = SimMath.Hypot(dx, dy);
            if (d.taut > 0 && f.y - p.y > d.taut)
            {
                p.anchorMode = Taut;
                events.Add(new SimEvent { type = "chainTaut", port = f.port, x = p.x, y = p.y });
                return;
            }
            if (far > s.chain) // the end of the chain
            {
                p.x = hx + dx / far * s.chain;
                p.y = hy + dy / far * s.chain;
                double along = (p.vx * dx + p.vy * dy) / far;
                if (along > 0) { p.vx -= dx / far * along; p.vy -= dy / far * along; }
                if (p.anchorLeft > 0) { p.anchorLeft = 0; events.Add(new SimEvent { type = "chainTaut", port = f.port, x = p.x, y = p.y }); }
            }
            // stuck in the first thing it meets: a floor or platform coming down on it, else the face of a wall or the underside of a floor
            foreach (var sf in stage.surfaces)
                if (p.vy <= 0 && p.x >= sf.x1 && p.x <= sf.x2 && p.prevY >= sf.YAt(p.x) - 0.01 && p.y <= sf.YAt(p.x)) { Lodge(p, p.x, sf.YAt(p.x), 0, 1); return; }
            foreach (var o in stage.solids)
                if (p.x > o.x1 && p.x < o.x2 && p.y > o.y1 && p.y < o.y2)
                {
                    if (p.prevY >= o.y2) Lodge(p, p.x, o.y2, 0, 1);
                    else if (p.prevX <= o.x1) Lodge(p, o.x1, p.y, -1, 0);
                    else if (p.prevX >= o.x2) Lodge(p, o.x2, p.y, 1, 0);
                    else Lodge(p, p.x, o.y1, 0, -1);
                    return;
                }
            var z = stage.blast;
            if ((d.homeAt > 0 && p.age >= d.homeAt) || p.y < z.bottom + 20 || p.x < z.left + 20 || p.x > z.right - 20 || (p.y < f.y - 10 && far >= s.chain - 0.5)) ComeHome(f, p, d.homeAt > 0 ? ReelFast : Reel);
        }

        void Lodge(Projectile p, double x, double y, double nx, double ny)
        {
            p.x = x;
            p.y = y;
            p.nx = nx;
            p.ny = ny;
            p.vx = p.vy = 0;
            p.landed = true;
            p.anchorMode = Lodged;
            events.Add(new SimEvent { type = "anchorLodge", port = p.owner, x = x, y = y, dx = nx, dy = ny, id = p.id });
        }

        // The box it hits with now (null: lying still, it hits nobody).
        public static HitboxDef AnchorBox(Projectile p, ProjectileDef d, CharacterDef def, out double dmg)
        {
            var s = def.anchor;
            dmg = p.anchorMode == Yank ? s.yankDmg : p.anchorMode == Heave ? s.heaveDmg : s.back?.dmg ?? 0;
            if (p.anchorMode == Lodged || s == null) return null;
            if (p.anchorMode == Out || p.anchorMode == Taut) { dmg = d.hitbox.dmg * p.power; return d.hitbox; }
            return p.target >= 0 && (p.anchorMode == Yank || p.anchorMode == Heave) ? s.riposte : s.back;
        }

        // It hit v (or their shield).
        public void AnchorHit(Projectile p, ProjectileDef d, Fighter v)
        {
            p.hitPorts.Add(v.port);
            var f = fighters[p.owner];
            if (p.anchorMode == Out && (d.rebound || d.pullMove != null))
            {
                ComeHome(f, p, ReelFast);
                p.hitPorts.Add(v.port); // (it's done with them)
            }
        }

        // --- his specials' own rules, a tick of a SPECIAL before its events run (true: this tick is dealt with) -------------------------
        public bool ScourgeSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var s = def.anchor;
            if (s == null) return false;
            if (f.move == "nspecialAway")
            {
                var p = AnchorOf(f);
                if (p != null && (p.anchorMode == Reel || p.anchorMode == ReelFast)) p.anchorMode = f.Held(Btn.Special) ? ReelFast : Reel;
                return false;
            }
            if (f.move == "sspecialAway") return Haul(f, def, m);
            return false;
        }

        // Down the chain to where it's stuck, and home with it.
        bool Haul(Fighter f, CharacterDef def, MoveDef m)
        {
            var s = def.anchor;
            var p = AnchorOf(f);
            if (p == null) { Actions.ToIdleOrAir(f); return true; }
            if (f.stateFrame == 1 && p.anchorMode != Lodged) { f.EnterState(FState.SPECIAL, "nspecialAway", true); return true; } // (nothing to pull on: he reels it in)
            if (f.stateFrame == 1 && p.x != f.x) f.facing = p.x > f.x ? 1 : -1;
            if (f.stateFrame < s.haulFrom) return false;
            double dx = p.x + p.nx * def.ecbW - f.x, dy = p.y + (p.ny < 0 ? -def.ecbH : p.ny > 0 ? 0 : -def.height * 0.45) - f.y, far = SimMath.Hypot(dx, dy);
            f.gravityMult = 0;
            f.driftMult = 0;
            bool there = far <= s.haul + 0.5, stopped = f.stateFrame > s.haulFrom + 1 && SimMath.Hypot(f.vx, f.vy) < 0.3; // (a wall in the way)
            if (there || stopped || f.stateFrame >= m.total - 1)
            {
                f.gravityMult = 1;
                f.vx = there ? f.facing * 0.9 : 0;
                f.vy = f.grounded ? 0 : 0.9;
                events.Add(new SimEvent { type = "haulEnd", port = f.port, x = p.x, y = p.y, dx = p.nx, dy = p.ny });
                AnchorHome(f, p, p.x, p.y);
                f.RefreshAirResources();
                Actions.ToIdleOrAir(f);
                return true;
            }
            if (f.stateFrame == s.haulFrom) events.Add(new SimEvent { type = "haulGo", port = f.port, x = f.x, y = f.y + def.height * 0.4, dir = f.facing });
            f.vx = dx / far * s.haul;
            f.vy = dy / far * s.haul;
            if (f.vy > 0.2 || !f.grounded) { f.grounded = false; f.groundId = -1; }
            f.ignorePlatforms = dy < 0;
            return false;
        }

        // The "anchorReel" / "anchorYank" / "anchorHeave" move events.
        public void CallAnchor(Fighter f, int mode)
        {
            var p = AnchorOf(f);
            if (p == null) return;
            ComeHome(f, p, mode);
            p.bounced = 0;
            p.target = mode == Yank ? f.counteredBy : -1;
            events.Add(new SimEvent { type = "anchorCall", port = f.port, x = p.x, y = p.y, level = mode });
        }

        // "ink": the one he's holding goes away covered in it.
        public void Ink(Fighter f, int frames)
        {
            if (f.grabPartner < 0) return;
            var v = fighters[f.grabPartner];
            v.inkSlow = Math.Max(v.inkSlow, frames);
            events.Add(new SimEvent { type = "inked", port = v.port, attacker = f.port, x = v.x, y = v.y + 4, level = frames });
        }
    }
}
