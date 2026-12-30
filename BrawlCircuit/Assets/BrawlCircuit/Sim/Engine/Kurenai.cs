// =============================================================================
// Kurenai.cs - Kurenai's kit (opt-in by data: CharacterDef.kurenai, KurenaiSpec; the owner's list is docs/kurenai-moveset.md).
//
//   * Phantom Step (side special): she's gone and a copy of her stands where she was; whoever she goes through is cut. Special again in
//     the window: a second dash, the way the stick points (StepSpec.uses of them; one more while the spirit fire burns). In the air the dash is her last act.
//     Along the ground neither dash takes her over an edge.
//   * The charged sword (neutral special): held, power gathers in the blade, and it stays there when she lets go. A tap then swings it, and
//     what's in it leaves as a crescent; a full one crosses the whole stage (MoonSpec).
//   * Her ghost (down special): it's out for as long as there's power in the sword, which it uses up. Btn.GhostQuick and GhostStrong are its
//     attacks: her own tilts, smashes and aerials, the way the stick points, while she does whatever she's doing (GhostSpec). It can't be hit. After a blow it
//     stands where it struck a while. Down special tapped while it's out: she and it change places (once in the air). Held: it goes back.
//   * Fox's Patience (down and attack): an ordinary counter (MoveDef.counter) whose answer starts behind whoever struck, if they're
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
            if (f.grounded || f.ledgeId >= 0) f.ghostSwapped = false;
            TickGhost(f, def);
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
            if (s != null && f.move == def.kurenai.moon.hold) return GatherMoon(f, def, def.kurenai.moon);
            if (s != null && f.move == def.kurenai.ghost.call) return GhostAgain(f, def, def.kurenai.ghost);
            if (s == null || (f.move != s.first && f.move != s.cut)) return false;
            int from = f.move == s.cut ? s.again : s.from;
            if (f.stateFrame < from || f.stateFrame > s.to || f.stepsUsed >= s.uses + (f.spiritLeft > 0 ? 1 : 0) || !f.Consume(BI.Special)) return false;
            f.stepsUsed++;
            f.EnterState(FState.SPECIAL, Actions.Rel(f.move, s.cut), true);
            return true;
        }

        // Along the ground, a dash of hers ends at the edge (once its events have run).
        public void StopAtEdge(Fighter f, CharacterDef def)
        {
            var s = def.kurenai?.step;
            if (s == null || (f.move != s.first && f.move != s.cut) || !f.grounded || f.groundId < 0 || f.groundId >= Stage.surfaces.Count) return;
            var g = Stage.surfaces[f.groundId];
            if (f.vx > 0) f.vx = Math.Min(f.vx, Math.Max(0, g.x2 - 2 - f.x));
            else if (f.vx < 0) f.vx = Math.Max(f.vx, Math.Min(0, g.x1 + 2 - f.x));
        }

        // Down special with her ghost already out (subState 1), before its events run. True: nothing else this tick.
        bool GhostAgain(Fighter f, CharacterDef def, GhostSpec s)
        {
            if (f.stateFrame == 1) f.subState = f.ghostOn ? 1 : 0;
            if (f.subState != 1 || !f.ghostOn || f.stateFrame < s.tap || f.stateFrame > s.hold) return false;
            if (!f.Held(Btn.Special)) { f.subState = 2; return TradePlaces(f, def, s); }
            if (f.stateFrame == s.hold) { f.subState = 2; GhostGoes(f, def, 1); }
            return false;
        }

        // She's where her ghost was, and it's where she was, still at whatever it was doing.
        bool TradePlaces(Fighter f, CharacterDef def, GhostSpec s)
        {
            double nx = f.ghostX, ny = f.ghostY, ox = f.x, oy = f.y;
            bool wall = f.ghostSwapped;
            foreach (var b in Stage.solids) wall |= nx > b.x1 && nx < b.x2 && ny + 1 > b.y1 && ny + 1 < b.y2 - 3;
            if (wall) { events.Add(new SimEvent { type = "kurNoGhost", port = f.port, x = f.x, y = f.y + def.height }); return false; }
            int ground = -1;
            for (int i = 0; i < Stage.surfaces.Count && ground < 0; i++)
            {
                var g = Stage.surfaces[i];
                if (nx >= g.x1 && nx <= g.x2 && Math.Abs(g.YAt(nx) - ny) <= 3.2) { ground = i; ny = g.YAt(nx); }
            }
            if (ground < 0 && f.grounded) f.jumpsUsed = Math.Max(f.jumpsUsed, 1);
            f.x = f.prevX = nx;
            f.y = f.prevY = ny;
            f.vx = f.vy = 0;
            f.fastFalling = false;
            f.grounded = ground >= 0;
            f.groundId = ground;
            f.ghostSwapped = ground < 0;
            f.intangible = Math.Max(f.intangible, 7);
            f.stateFrame = Math.Max(f.stateFrame, s.after);
            Fighter near = null;
            foreach (var o in fighters)
                if (o.port != f.port && o.team != f.team && o.IsActive && o.state != FState.RESPAWN && (near == null || Math.Abs(o.x - nx) < Math.Abs(near.x - nx))) near = o;
            if (near != null && near.x != nx) f.facing = near.x > nx ? 1 : -1;
            f.ghostX = f.ghostPX = f.ghostToX = ox;
            f.ghostY = f.ghostPY = f.ghostToY = oy;
            f.ghostStay = s.stay;
            f.moon = Math.Max(1, f.moon - s.cost);
            events.Add(new SimEvent { type = "kurSwap", port = f.port, x = nx, y = ny, dx = ox - nx, dy = oy - ny, dir = f.facing });
            return true;
        }

        // A tick of the hold, before its events run. subState 1: there was power in the sword when she took it up. True: nothing else this tick.
        bool GatherMoon(Fighter f, CharacterDef def, MoonSpec s)
        {
            if (f.charging) f.stateFrame = s.at;
            if (f.stateFrame == 1) f.subState = f.moon > 0 ? 1 : 0;
            bool held = f.Held(Btn.Special);
            if (f.subState == 1 && ((f.moon >= s.full && f.stateFrame <= s.at) || (f.stateFrame == s.at && !held && !f.charging)))
            {
                f.EnterState(FState.SPECIAL, Actions.Rel(f.move, s.cut), true);
                return true;
            }
            if (f.stateFrame < (f.subState == 1 ? s.at : s.from) || f.stateFrame > s.at) return false;
            if (f.moon < s.full)
            {
                f.moon = Math.Min(s.full, f.moon + s.gain);
                if (f.moon == s.full) events.Add(new SimEvent { type = "kurMoonFull", port = f.port, x = f.x, y = f.y + def.height });
            }
            f.charging = f.stateFrame == s.at && held && f.moon < s.full;
            if (!f.charging) return false;
            if ((f.input.buttons & ~f.prevInput.buttons & Btn.Shield) != 0) { f.charging = false; Actions.ToIdleOrAir(f); return true; }
            f.chargeFrames++;
            return true;
        }

        // "moon": what's in the sword leaves it, all of it (and her ghost with it).
        public void MoonShot(Fighter f, CharacterDef def, MoveEvent e)
        {
            var s = def.kurenai.moon;
            if (f.moon <= 0) return;
            double k = Math.Min(1, f.moon / (double)s.full);
            bool whole = f.moon >= s.full;
            double x = f.x + (e.x ?? 0) * f.facing, y = f.y + (e.y ?? 0);
            Projectiles.SpawnAt(this, f.port, def.id, whole ? s.whole : s.shot, x, y, f.facing, root: f.CopyId);
            var p = projectiles[projectiles.Count - 1];
            if (!whole) { p.power = s.least + (1 - s.least) * k; p.vx *= s.slow + (1 - s.slow) * k; }
            f.moon = 0;
            events.Add(new SimEvent { type = "kurMoon", port = f.port, x = x, y = y, dir = f.facing, r = k, level = whole ? 1 : 0 });
        }

        // "ghost": out it comes, if there's power for it to live on.
        public void CallGhost(Fighter f, CharacterDef def)
        {
            if (f.ghostOn || f.subState != 0) return; // (out already: GhostAgain)
            if (f.moon <= 0) { events.Add(new SimEvent { type = "kurNoGhost", port = f.port, x = f.x, y = f.y + def.height }); return; }
            f.ghostOn = true;
            f.ghostMove = null;
            f.ghostStay = 0;
            f.ghostHit.Clear();
            f.ghostX = f.ghostPX = f.x;
            f.ghostY = f.ghostPY = f.y;
            f.ghostFace = f.facing;
            events.Add(new SimEvent { type = "kurGhost", port = f.port, x = f.x, y = f.y, dir = f.facing });
        }

        void GhostGoes(Fighter f, CharacterDef def, int called)
        {
            f.ghostOn = false;
            f.ghostMove = null;
            events.Add(new SimEvent { type = "kurGhostOut", port = f.port, x = f.ghostX, y = f.ghostY, dir = f.ghostFace, level = called });
        }

        void TickGhost(Fighter f, CharacterDef def)
        {
            if (!f.ghostOn) return;
            var s = def.kurenai.ghost;
            f.ghostPX = f.ghostX;
            f.ghostPY = f.ghostY;
            if (phase == "playing") f.moon = Math.Max(0, f.moon - 1);
            if (f.moon <= 0 || !f.IsActive || f.state == FState.RESPAWN) { GhostGoes(f, def, 0); return; }
            var m = f.ghostMove != null ? def.Move(f.ghostMove) : null;
            if (m != null && ++f.ghostFrame > m.total) { f.ghostMove = null; m = null; }
            bool struck = f.state == FState.HITSTUN || f.state == FState.TUMBLE || f.state == FState.GRABBED || f.state == FState.THROWN || f.state == FState.DIZZY || f.state == FState.FROZEN || f.state == FState.SHIELD_BREAK || f.state == FState.BURIED;
            if (!struck && phase == "playing")
            {
                bool chain = m != null && m.next != null && m.window != null && f.ghostFrame >= m.window[0] && f.ghostFrame <= m.window[1];
                bool free = m == null || f.ghostFrame > m.total * s.rest;
                if (chain && f.Buffered(BI.GhostQuick)) { f.Consume(BI.GhostQuick); GhostStrikes(f, def, m.next, f.ghostFace, false); m = def.Move(f.ghostMove); }
                else if (free && (f.Buffered(BI.GhostStrong) || f.Buffered(BI.GhostQuick)))
                {
                    bool strong = f.Consume(BI.GhostStrong);
                    if (!strong) f.Consume(BI.GhostQuick);
                    string way = f.StickDir(f.input.lx, f.input.ly);
                    // (the stick flicked up with the button: the ghost's, not a jump of hers)
                    if (way == "up" && f.state == FState.JUMP_SQUAT && !f.Held(Btn.Jump)) Actions.ToIdleOrAir(f);
                    int face = way == "back" ? -f.facing : f.facing;
                    string id = strong ? way == "up" ? "usmash" : way == "down" ? "dsmash" : "fsmash"
                        : f.grounded ? way == "up" ? "utilt" : way == "down" ? "lowCut" : way == "forward" || way == "back" ? "ftilt" : "jab1"
                        : way == "up" ? "uair" : way == "down" ? "dair" : way == "forward" ? "fair" : way == "back" ? "bair" : "nair";
                    if (id == "bair") face = f.facing;
                    GhostStrikes(f, def, id, face, way != "up" && way != "down");
                    m = def.Move(f.ghostMove);
                }
            }
            double tx = f.x - s.back * f.facing, ty = f.y + s.up, k = 0.16;
            if (m != null) { tx = f.ghostToX; ty = f.ghostToY; k = 0.5; f.ghostStay = Math.Max(f.ghostStay, s.stay); } // (there before its blow lands, and it stays there)
            else if (f.ghostStay > 0) { f.ghostStay--; tx = f.ghostToX; ty = f.ghostToY; k = 0.5; }
            else f.ghostFace = f.facing;
            f.ghostX += (tx - f.ghostX) * k;
            f.ghostY += (ty - f.ghostY) * k;
        }

        void GhostStrikes(Fighter f, CharacterDef def, string id, int face, bool out1)
        {
            if (def.Move(id) == null) return;
            bool more = f.ghostMove != null && def.Move(f.ghostMove).next == id; // (the next of its string: from where it stands)
            f.ghostMove = id;
            f.ghostFrame = 1;
            f.ghostInst = (f.ghostInst + 1) % 900000;
            f.ghostHit.Clear();
            f.ghostFace = face;
            if (!more)
            {
                f.ghostToX = f.x + (out1 ? def.kurenai.ghost.reach * (id == "bair" ? -face : face) : 0);
                f.ghostToY = f.y;
            }
            events.Add(new SimEvent { type = "kurGhostCut", port = f.port, x = f.ghostX, y = f.ghostY, dir = face, id = id });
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
