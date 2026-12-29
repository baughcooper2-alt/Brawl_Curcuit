// =============================================================================
// Kurenai.cs - Kurenai's kit (opt-in by data: CharacterDef.kurenai, KurenaiSpec; the owner's list is docs/kurenai-moveset.md).
//
//   * Phantom Step (side special): she's gone and a copy of her stands where she was. Special again in the window: a second dash, blade
//     first, the way the stick points (StepSpec.uses of them; one more while the spirit fire burns). In the air the dash is her last act.
//   * Fox's Patience (down special): an ordinary counter (MoveDef.counter) whose answer starts behind whoever struck, if they're
//     near enough to reach (FoxSpec.reach); a shot from further off is only dodged. "foxStep" move event.
//   * Three Foxes (first Power): three of her, one after another from high, middle and low behind where she stood, while she fights on.
//   * Spirit Fire (second Power): for `frames`, everything she does is quicker (SimWorld.Haste), her blade reaches further, and each
//     cut that lands is followed by a second, `echo` frames later, worth `share` of it: damage only, so it never breaks a combo up.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        void TickKurenai(Fighter f, CharacterDef def)
        {
            if (f.echoLeft > 0 && --f.echoLeft == 0) Echo(f, def); // (on whoever she cut)
            var s = def.kurenai;
            if (s == null) return;
            if (f.state != FState.SPECIAL || (f.move != s.step.first && f.move != s.step.cut)) f.stepsUsed = 0;
            if (f.spiritLeft > 0 && phase == "playing" && --f.spiritLeft == 0)
                events.Add(new SimEvent { type = "kurSpiritOut", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
            if (f.clonesLeft > 0 && --f.cloneWait <= 0)
            {
                int i = s.clones.shots.Count - f.clonesLeft;
                f.clonesLeft--;
                f.cloneWait = s.clones.every;
                Projectiles.SpawnAt(this, f.port, def.id, s.clones.shots[i], f.cloneX - s.clones.back * f.cloneDir, f.cloneY + s.clones.heights[i], f.cloneDir, root: f.CopyId);
                events.Add(new SimEvent { type = "kurClone", port = f.port, x = f.cloneX - s.clones.back * f.cloneDir, y = f.cloneY + s.clones.heights[i], dir = f.cloneDir, shot = i });
            }
        }

        // The second cut of a blow that landed a moment ago.
        void Echo(Fighter v, CharacterDef vdef)
        {
            if (!v.IsActive || v.state == FState.RESPAWN || v.echoBy < 0 || v.echoBy >= fighters.Count) return;
            v.percent = Math.Min(999, v.percent + v.echoDmg);
            v.stats.damageTaken += v.echoDmg;
            fighters[v.echoBy].stats.damageDealt += v.echoDmg;
            events.Add(new SimEvent { type = "kurEcho", port = v.port, attacker = v.echoBy, x = v.x, y = v.y + vdef.height * 0.5, dmg = v.echoDmg, dir = fighters[v.echoBy].facing });
        }

        // A blow of hers has landed (Combat.ApplyDamage).
        public static void SpiritCut(Fighter a, CharacterDef adef, Fighter v, HitboxDef hb, bool blade, double dmg)
        {
            if (adef.kurenai == null || a.spiritLeft <= 0 || !blade || !hb.slash || dmg <= 0) return;
            v.echoLeft = adef.kurenai.spirit.echo;
            v.echoBy = a.port;
            v.echoDmg = Math.Max(0.1, SimMath.JsRound(dmg * adef.kurenai.spirit.share * 10) / 10);
        }

        // How much further this box reaches while the fire burns: her blade's do, her tails' don't.
        public static double SpiritReach(Fighter f, HitboxDef hb) => f.spiritLeft > 0 && hb.slash ? GameData.Character(f).kurenai?.spirit.reach ?? 1 : 1;

        // A tick of one of her specials before its events run. True: she's on to the next dash.
        public bool KurenaiSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var s = def.kurenai?.step;
            if (s == null || (f.move != s.first && f.move != s.cut)) return false;
            int from = f.move == s.cut ? s.again : s.from;
            if (f.stateFrame < from || f.stateFrame > s.to || f.stepsUsed >= s.uses + (f.spiritLeft > 0 ? 1 : 0) || !f.Consume(BI.Special)) return false;
            f.stepsUsed++;
            f.EnterState(FState.SPECIAL, Actions.Rel(f.move, s.cut), true);
            return true;
        }

        // "phantom": a copy of her stays where she is (view only). v 1: she comes apart into it.
        public void Phantom(Fighter f, MoveEvent e) =>
            events.Add(new SimEvent { type = e.v > 0 ? "kurPetals" : "kurPhantom", port = f.port, x = f.x, y = f.y, dir = f.facing, id = f.move, level = f.stateFrame });

        // "phantomDash": off the way the stick points, straight ahead if it's let go. On the floor there's no going down.
        public void PhantomDash(Fighter f, CharacterDef def)
        {
            double sx = f.input.lx, sy = f.input.ly, len = SimMath.Hypot(sx, sy);
            if (len < Mech.STICK_TILT) { sx = f.facing; sy = 0; len = 1; }
            sx /= len;
            sy /= len;
            if (f.grounded && sy < 0.25) { sx = Math.Abs(sx) < 0.2 ? f.facing : SimMath.Sign(sx); sy = 0; }
            if (Math.Abs(sx) > 0.2) f.facing = SimMath.Sign(sx);
            f.vx = sx * def.kurenai.step.speed;
            f.vy = sy * def.kurenai.step.speed;
            f.gravityMult = 0;
            f.fastFalling = false;
            events.Add(new SimEvent { type = "kurDashCut", port = f.port, x = f.x, y = f.y + def.height * 0.45, dx = sx, dy = sy, dir = f.facing });
        }

        // "foxStep": behind whoever struck her, x past them, facing their back.
        public void FoxStep(Fighter f, CharacterDef def, double gap)
        {
            var o = f.counteredBy >= 0 && f.counteredBy < fighters.Count ? fighters[f.counteredBy] : null;
            if (o == null || !o.IsActive || o.state == FState.RESPAWN) return;
            double ox = f.x;
            int side = o.x >= f.x ? 1 : -1;
            if (SimMath.Hypot(o.x - f.x, o.y - f.y) <= def.kurenai.fox.reach)
            {
                double nx = o.x + side * gap, ny = o.y;
                if (o.grounded && o.groundId >= 0 && o.groundId < Stage.surfaces.Count)
                {
                    var g = Stage.surfaces[o.groundId];
                    nx = SimMath.Clamp(nx, g.x1 + 2, g.x2 - 2);
                    ny = g.YAt(nx);
                }
                bool wall = false;
                foreach (var b in Stage.solids) wall |= nx > b.x1 && nx < b.x2 && ny + 1 > b.y1 && ny + 1 < b.y2;
                if (!wall)
                {
                    f.x = f.prevX = nx;
                    f.y = f.prevY = ny;
                    f.grounded = o.grounded;
                    f.groundId = o.grounded ? o.groundId : -1;
                }
            }
            f.vx = f.vy = 0;
            f.facing = o.x > f.x ? 1 : o.x < f.x ? -1 : -side;
            events.Add(new SimEvent { type = "kurFox", port = f.port, x = f.x, y = f.y, dx = ox - f.x, dir = f.facing });
        }

        public void SendClones(Fighter f, CharacterDef def)
        {
            f.clonesLeft = def.kurenai.clones.shots.Count;
            f.cloneWait = 1;
            f.cloneX = f.x;
            f.cloneY = f.y;
            f.cloneDir = f.facing;
        }

        public void LightSpirit(Fighter f, CharacterDef def)
        {
            f.spiritLeft = def.kurenai.spirit.frames;
            events.Add(new SimEvent { type = "kurSpirit", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
        }
    }
}
