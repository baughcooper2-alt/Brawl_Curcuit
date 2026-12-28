// =============================================================================
// Maverick.cs - Maverick's kit (opt-in by data: CharacterDef.maverick, MaverickSpec; the owner's list is docs/maverick-moveset.md).
//
//   * The rack (Fighter.bombs, 0..RackSpec.bombs): every bomb he lets go of comes out of it ("bomb" move event). It fills again only
//     while he stands on solid ground (not a platform he could drop through), one every `reload` frames: walking and attacking don't
//     stop that, a special or a throw waits it out, and being hit starts the one he's on over. Empty, his neutral special is a dry one (gear tag "dry").
//   * Altitude: a hitbox with `alt` does more the further he has dropped (Fighter.dropFrom), up to AltSpec.most.
//   * Glide: jump held while he falls spreads his wings, so many frames of it each time he leaves the ground. He can let bombs go from it.
//   * Backblast (side special): he turns his back on where he's going (MoveDef.faceAway).
//   * Downdraft (up special): the gust under him (MoveDef.gust) drives anybody in the air down.
//   * Carpet Rollout (two bars): off the top of the screen, once over the stage with a bomb for every ring, and down where he was.
//   * His Circuit Breaker: whoever his wings catch is left standing there while he goes up; the scene is data (breakers.json).
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        void TickMaverick(Fighter f, CharacterDef def)
        {
            var s = def.maverick;
            f.gliding = false;
            if (s == null || !f.IsActive) return;
            f.dropFrom = f.grounded || f.vy > 0 ? f.y : Math.Max(f.dropFrom, f.y);
            if (phase != "playing") return;
            bool falling = !f.grounded && f.vy < 0 && !f.fastFalling;
            if (falling && f.JumpHeld() && f.hoverUsed < s.glideFrames && (f.state == FState.AIR || (f.state == FState.SPECIAL && f.move == s.dropMove)))
            {
                f.gliding = true;
                f.fallCapMult = s.glideFall / def.maxFall;
                if (f.hoverUsed++ == 0) events.Add(new SimEvent { type = "mavGlide", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
            }
            else if (f.state == FState.AIR) f.fallCapMult = 1;
            if (!Reloading(f, s)) return;
            if (--f.bombWait > 0) return;
            f.bombWait = s.reload;
            f.bombs++;
            events.Add(new SimEvent { type = "mavReload", port = f.port, x = f.x, y = f.y + def.height * 0.6, level = f.bombs });
        }

        // A bomb is on its way: he has room for one, both feet on real ground, and his hands free.
        public bool Reloading(Fighter f, MaverickSpec s) => f.bombs < s.bombs && OnSolid(f) && f.state != FState.SPECIAL && f.state != FState.THROW;

        bool OnSolid(Fighter f) => f.grounded && f.groundId >= 0 && f.groundId < Stage.surfaces.Count && Stage.surfaces[f.groundId].solid;

        // Hit: whatever he was halfway through loading, he starts over (Combat.ApplyDamage).
        public static void KnockBomb(Fighter v, CharacterDef vdef) { if (vdef.maverick != null) v.bombWait = vdef.maverick.reload; }

        // "bomb" move event: one out of the rack (e.v > 0: he has one for this whatever the rack says, and only spends one if it's there) as projectile e.id.
        // With none: nothing, and a loop he was holding to drop them ends.
        public void DropBomb(Fighter f, CharacterDef def, MoveEvent e)
        {
            var s = def.maverick;
            if (s == null) return;
            bool had = f.bombs > 0;
            if (had)
            {
                if (f.bombs == s.bombs) f.bombWait = s.reload;
                f.bombs--;
                events.Add(new SimEvent { type = "mavSpent", port = f.port, x = f.x, y = f.y + def.height * 0.6, level = f.bombs });
            }
            else if (e.v <= 0)
            {
                if (e.to != null) events.Add(new SimEvent { type = e.to, port = f.port, x = f.x, y = f.y, dx = (e.x ?? 0) * f.facing, dy = e.y ?? 0, r = 1 }); // (what's seen instead)
                return;
            }
            if (e.id != null && def.projectiles.TryGetValue(e.id, out var d))
            {
                Projectiles.Spawn(this, f, def, e.id, e.x ?? 0, e.y ?? 0);
                var p = projectiles[projectiles.Count - 1];
                if (d.drift > 0) p.vx = f.vx * d.drift; // (it goes on the way he was going)
                if (d.explode > 0) events.Add(new SimEvent { type = "explode", port = f.port, x = p.x, y = p.y, r = d.explode, id = e.id });
            }
            if (f.bombs <= 0) f.loopFrames = 9999;
        }

        // What the drop adds to a blow of his (a hitbox's `alt`).
        public static double DropBonus(Fighter a, CharacterDef adef, HitboxDef hb) =>
            adef.maverick == null || hb.alt <= 0 ? 0 : hb.alt * Math.Min(adef.maverick.altMost, Math.Max(0, a.dropFrom - a.y) / adef.maverick.altPer);

        // Where a bomb let go of now, or one already falling, comes down (the ring on the floor). False: off the stage.
        public bool BombLands(double x, double y, double vx, double vy, double gravity, out double lx, out double ly)
        {
            var stage = Stage;
            for (int i = 0; i < 400 && y > stage.blast.bottom; i++)
            {
                double py = y;
                vy -= gravity;
                x += vx;
                y += vy;
                if (vy > 0) continue;
                foreach (var s in stage.surfaces)
                    if (x >= s.x1 && x <= s.x2 && py >= s.YAt(x) && y <= s.YAt(x)) { lx = x; ly = s.YAt(x); return true; }
            }
            lx = ly = 0;
            return false;
        }

        // The next one out of his rack, dropped this frame.
        public bool NextBomb(Fighter f, CharacterDef def, out double x, out double y)
        {
            x = y = 0;
            var s = def.maverick;
            if (s == null || f.bombs <= 0 || f.grounded || !f.IsActive || !def.projectiles.TryGetValue(s.bomb, out var d)) return false;
            return BombLands(f.x, f.y + def.height * 0.4, f.vx * d.drift, d.vy, d.gravity, out x, out y);
        }

        // Ring i of Carpet Rollout: across the stage's floor the way he faces, on whatever is highest there. They go down in pairs, so that
        // between one pair and the next there's room for anybody.
        public void CarpetRing(Fighter f, CharacterDef def, int i, out double x, out double y)
        {
            var c = def.maverick.carpet;
            var (x1, x2, top) = SolidFloor();
            double step = (x2 - x1) / c.count;
            double along = (c.count - c.After(c.count - 1) / (double)c.every) * 0.5 + c.After(i) / (double)c.every; // (steps from the edge)
            x = f.facing > 0 ? x1 + step * along : x2 - step * along;
            y = top;
            foreach (var s in Stage.surfaces) if (x >= s.x1 && x <= s.x2 && s.YAt(x) > y) y = s.YAt(x);
        }

        // A tick of one of his specials before its events run. True: it's dealt with.
        public bool MaverickSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var s = def.maverick;
            if (s == null) return false;
            if (m.faceAway && f.stateFrame == 1) { f.facing = -f.facing; f.reversible = false; }
            if (m.gust != null && f.stateFrame >= m.gust.from && f.stateFrame <= m.gust.to) Downwind(f, m.gust);
            if (f.move == s.swoopMove && f.stateFrame >= s.swoopFrom && f.stateFrame <= s.swoopTo && f.bombs > 0 && f.Consume(BI.Special)) DropBomb(f, def, s.swoopBomb);
            if (f.move == s.carpet.move) CarpetRun(f, def, s.carpet);
            return false;
        }

        // Straight down on anybody in the air under him (weaker toward the far end); nobody on a floor is moved.
        void Downwind(Fighter f, GustSpec g)
        {
            foreach (var v in fighters)
            {
                if (v == f || v.team == f.team || v.grounded || !v.IsActive || v.state == FState.RESPAWN || Combat.IsIntangible(v) || Physics.IsKinematic(v.state) || v.ledgeId >= 0) continue;
                double down = f.y + 2 - (v.y + GameData.Character(v).height * 0.5);
                if (down < 0 || down > g.h || Math.Abs(v.x - f.x) > g.w) continue;
                v.vy = Math.Min(v.vy, -g.push * (1 - 0.5 * down / g.h));
                if (v.kby > 0) v.kby *= 0.6;
            }
        }

        // Carpet Rollout: up and away; over the stage at its height with ring 0 under him as the first bomb goes; away again; down where he left.
        void CarpetRun(Fighter f, CharacterDef def, CarpetSpec c)
        {
            int t = f.stateFrame;
            var (x1, x2, top) = SolidFloor();
            if (t < c.up) { f.carpetX = SimMath.Clamp(f.x, x1 + def.ecbW, x2 - def.ecbW); return; }
            f.gravityMult = 0;
            f.fastFalling = false;
            f.driftMult = 0;
            f.noFriction = true;
            if (t < c.from) { f.vx = 0; f.vy = c.rise; return; }
            double step = (x2 - x1) / c.count / c.every * f.facing, high = top + (Stage.camera.top - top) * c.high;
            if (t == c.from)
            {
                CarpetRing(f, def, 0, out double rx, out _);
                Put(f, rx - step * (c.drop - t), high);
            }
            if (t < c.to) { f.vx = step; f.vy = 0; return; }
            if (t < c.down) { f.vx = step; f.vy = 2.4; return; }
            if (t == c.down) Put(f, f.carpetX, Stage.camera.top);
            f.vx = 0;
            f.vy = f.grounded ? 0 : -(Stage.camera.top - top) / Math.Max(1, c.landed - c.down);
        }

        static void Put(Fighter f, double x, double y)
        {
            f.x = f.prevX = x;
            f.y = f.prevY = y;
            f.grounded = false;
            f.groundId = -1;
        }

        // "nuke" move event: whoever else is standing near the one he caught is in it too.
        public void Nuke(Fighter f, CharacterDef def, string id)
        {
            var v = Actions.Partner(this, f);
            if (v == null || !def.projectiles.ContainsKey(id)) return;
            Projectiles.SpawnAt(this, f.port, def.id, id, v.x, v.y + GameData.Character(v).height * 0.4, f.facing, root: f.CopyId);
            projectiles[projectiles.Count - 1].hitPorts.Add(v.port);
        }
    }
}
