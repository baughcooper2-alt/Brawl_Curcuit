// =============================================================================
// Morana.cs - Morana's kit (opt-in by data: CharacterDef.morana, MoranaSpec; the owner's list is docs/morana-moveset.md).
//
//   * The tank (Fighter.gas, frames of spraying) and her resin (Fighter.resin, globs) are a set amount for each life: nothing fills them again.
//   * The cloud (SimWorld.gas): her neutral special leaves a puff every so often where the nozzle is, and it hangs there. Whoever stands in it
//     takes a little damage, with no flinch; however much of it overlaps, it's the same. A rival's smash, explosion or gust clears what it touches.
//   * Exposure (Fighter.fume, 0-100, on the rival): up in the cloud, down out of it. A blow of hers marked `gas` on someone at MoranaSpec.mark
//     hits harder and uses it up; at 100 they choke for a moment and then can't be exposed again for a while.
//   * The mask: above MoranaSpec.maskAt percent it flies off for the rest of the life, and her own gas hurts her too, a part of what it does to them.
//   * Hover: jump held as she falls holds her where she is (CharacterDef.hover), so many frames each time she leaves the ground.
//   * The pin (side special): they're on their back under her until its time runs out, sooner the more they press; Attack claws, Special is the needle.
//   * The needle (super 1): "poison" and "sink" move events: they go to their knees, then lie there a while and can't get up until it's over.
//   * The Final Smash: a cloud that grows round her to somewhat over a quarter as wide as the stage's floor (its radius), holds, and goes up with the tank.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    // A puff of her gas, hanging where it was sprayed.
    public class GasPuff
    {
        public int uid, owner, life, age;
        public double x, y, vx, vy, r;
        public GasPuff Clone() => (GasPuff)MemberwiseClone();
    }

    public partial class SimWorld
    {
        public List<GasPuff> gas = new List<GasPuff>();
        const int GasTickEvery = 20; // frames in it between one bit of damage and the next

        void TickMorana(Fighter f, CharacterDef def)
        {
            if (f.fumeImmune > 0) f.fumeImmune--;
            if (f.state != FState.DIZZY) { f.choking = false; f.sunk = 0; }
            var s = def.morana;
            if (s == null || !f.IsActive) return;
            if (f.state != FState.THROW) f.pinLeft = 0;
            f.ownGas = f.state != FState.RESPAWN && InOwnGas(f, def, 12);
            if (f.unmasked && f.percent <= 0) f.unmasked = false; // (training put her back to 0)
            if (phase != "playing" || f.state == FState.RESPAWN) return;
            if (!f.unmasked && f.percent > s.maskAt)
            {
                f.unmasked = true;
                events.Add(new SimEvent { type = "morMask", port = f.port, x = f.x, y = f.y + def.height * 0.85, dir = -f.facing });
            }
            if (def.hover != null && f.state == FState.AIR && !f.grounded && f.vy <= 0 && !f.fastFalling && f.JumpHeld() && f.hoverUsed < def.hover.frames)
            {
                f.hovering = true;
                f.vy = 0;
                if (f.hoverUsed++ == 0) events.Add(new SimEvent { type = "morHover", port = f.port, x = f.x, y = f.y + def.height * 0.6 });
            }
        }

        // A tick of one of her specials before its events run. True: it's dealt with.
        public bool MoranaSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var s = def.morana;
            if (s == null) return false;
            if (f.move == s.fume) return Fume(f, def, s);
            if (def.breaker != null && f.move == def.breaker.move) Overpressure(f, def, s);
            return false;
        }

        // The gun held low and spraying: for as long as Special is down and there's gas. The stick walks her either way without turning her, Jump
        // hops; in the air she sinks slowly.
        bool Fume(Fighter f, CharacterDef def, MoranaSpec s)
        {
            if (f.gas > 0)
            {
                f.gas--;
                if (f.gas % s.every == 0)
                {
                    double x = f.x + f.facing * (f.grounded ? s.x : s.airX), y = f.y + (f.grounded ? s.y : s.airY);
                    gas.Add(new GasPuff { uid = nextUid++, owner = f.port, x = x, y = y, r = s.r, life = s.life, vx = f.facing * s.push + f.vx * 0.3, vy = 0.12 });
                }
                if (f.gas == 0) events.Add(new SimEvent { type = "morDry", port = f.port, x = f.x, y = f.y + def.height * 0.6 });
            }
            if (f.gas <= 0 || (!f.Held(Btn.Special) && f.stateFrame >= s.least)) { f.EnterState(FState.SPECIAL, s.fumeEnd, true); return true; }
            if (f.grounded)
            {
                double lx = Math.Abs(f.input.lx) >= Mech.STICK_WALK_MIN ? f.input.lx : 0;
                f.vx = SimMath.Approach(f.vx, lx * s.walk, s.accel);
                f.noFriction = true;
                if (f.Consume(BI.Jump))
                {
                    f.grounded = false;
                    f.groundId = -1;
                    f.vy = s.hop;
                    Emit("jump", f);
                }
            }
            else f.fallCapMult = s.fall;
            return false;
        }

        // "resin" move event: one of her globs, if she has one left.
        public void ThrowResin(Fighter f, CharacterDef def, MoveEvent e)
        {
            if (def.morana == null) return;
            bool had = f.resin > 0;
            if (had) { f.resin--; Projectiles.Spawn(this, f, def, e.id, e.x ?? 0, e.y ?? 0); }
            events.Add(new SimEvent { type = had ? "morResin" : "morDry", port = f.port, x = f.x + f.facing * (e.x ?? 0), y = f.y + (e.y ?? 0), level = f.resin, id = e.id });
        }

        // --- The cloud ------------------------------------------------------------------------------------------------------------------------------
        static double BodyGap(Fighter v, CharacterDef vd, double x, double y)
        {
            double w = vd.ecbW * 0.5, up = SimMath.Clamp(y, v.y + w, v.y + Math.Max(w, vd.height - w));
            return SimMath.Hypot(x - v.x, y - up) - w;
        }

        // Is she in gas of her own, or about to be (`soon` frames on at this speed)? What her mask comes down for (Fighter.ownGas).
        bool InOwnGas(Fighter f, CharacterDef def, double soon)
        {
            if (def.breaker != null && f.state == FState.SPECIAL && f.move == def.breaker.move) return true; // (her Final Smash: it's all round her)
            double x = f.x + f.vx * soon, y = f.y + (f.grounded ? 0 : f.vy * soon);
            foreach (var g in gas)
                if (g.owner == f.port && (BodyGap(f, def, g.x, g.y) <= g.r || SimMath.Hypot(g.x - x, g.y - SimMath.Clamp(g.y, y, y + def.height)) <= g.r + def.ecbW * 0.5)) return true;
            return false;
        }

        // Every puff drifting to a stop, gone when its time is up or something clears it; then what the rest of it does to whoever is in it.
        void TickGas()
        {
            foreach (var g in gas)
            {
                g.age++;
                g.life--;
                g.x += g.vx;
                g.y += g.vy;
                g.vx *= 0.94;
                g.vy *= 0.97;
            }
            if (gas.Count > 0) ClearGas();
            foreach (var v in fighters)
            {
                if (!v.IsActive || v.state == FState.RESPAWN) continue;
                var vd = GameData.Character(v);
                int by = -1;
                foreach (var g in gas)
                {
                    if (!Breathes(v, fighters[g.owner]) || BodyGap(v, vd, g.x, g.y) > g.r) continue;
                    by = g.owner;
                    if (by != v.port) break; // (a rival's before her own)
                }
                var s = by >= 0 ? GameData.Character(fighters[by]).morana : null;
                if (s == null)
                {
                    if (v.fume > 0) v.fume = Math.Max(0, v.fume - (GameData.Character(fighters[Math.Max(0, v.fumeBy)]).morana?.down ?? 1));
                    continue;
                }
                GasDamage(v, vd, by, s, s.dps);
                if (by == v.port || v.fumeImmune > 0) continue;
                v.fumeBy = by;
                v.fume = Math.Min(100, v.fume + s.up);
                if (v.fume >= 100 && Chokes(v)) Choke(v, vd, by, s);
            }
        }

        // Her gas is for rivals, and for her once the mask is gone.
        static bool Breathes(Fighter v, Fighter owner) => v == owner ? owner.unmasked : v.team != owner.team;

        void GasDamage(Fighter v, CharacterDef vd, int by, MoranaSpec s, double dps)
        {
            if (Combat.IsIntangible(v) || ++v.gasIn < GasTickEvery) return;
            v.gasIn = 0;
            double d = dps * GasTickEvery / Mech.TickRate * (by == v.port ? s.maskShare : 1);
            v.percent = Math.Min(999, v.percent + d);
            v.stats.damageTaken += d;
            if (by != v.port) fighters[by].stats.damageDealt += d;
            events.Add(new SimEvent { type = "gasTick", port = v.port, attacker = by, x = v.x, y = v.y + vd.height * 0.6, dmg = d });
            CheckEndo(v);
        }

        static bool Chokes(Fighter v)
        {
            switch (v.state)
            {
                case FState.IDLE: case FState.WALK: case FState.DASH: case FState.RUN: case FState.RUN_TURN: case FState.SKID: case FState.TURN: case FState.CROUCH:
                case FState.JUMP_SQUAT: case FState.LANDING: case FState.AIR: case FState.SHIELD: case FState.SHIELD_DROP: case FState.ATTACK: case FState.AIR_ATTACK:
                    return v.grabPartner < 0 && v.ledgeId < 0 && v.hitlag <= 0 && v.armorFrames == 0 && !Combat.IsIntangible(v);
            }
            return false;
        }

        void Choke(Fighter v, CharacterDef vd, int by, MoranaSpec s)
        {
            v.fume = 0;
            v.fumeImmune = s.immune;
            v.charging = false;
            v.vx *= 0.3;
            v.EnterStateDeferred(FState.DIZZY);
            v.subState = s.choke;
            v.choking = true;
            v.lastHitBy = by;
            events.Add(new SimEvent { type = "choke", port = v.port, attacker = by, x = v.x, y = v.y + vd.height * 0.8 });
        }

        // One of her blows marked `gas` landing on someone who has breathed enough of it: what it adds, and how much further it sends them (Combat.ApplyDamage).
        public double GasBlow(Fighter a, CharacterDef adef, Fighter v, HitboxDef hb, ref double dmg)
        {
            var s = adef.morana;
            if (s == null || !hb.gas || a.port == v.port || v.fumeBy != a.port || v.fume < s.mark) return 1;
            v.fume = 0;
            dmg += s.markDmg;
            events.Add(new SimEvent { type = "gasBlow", port = v.port, attacker = a.port, x = v.x, y = v.y + GameData.Character(v).height * 0.5 });
            return s.markKb;
        }

        // A rival's smash, explosion or wind through it: that much of it is gone.
        void ClearGas()
        {
            var by = new List<(int team, double x, double y, double x2, double y2, double r)>();
            foreach (var f in fighters)
            {
                if (!f.IsActive) continue;
                if (f.state == FState.ATTACK && (f.move == "fsmash" || f.move == "usmash" || f.move == "dsmash") && f.hitlag <= 0)
                    foreach (var h in Combat.GetActiveHitboxes(f)) by.Add((f.team, h.ax, h.ay, h.bx, h.by, h.r + 3));
                if (f.state == FState.SPECIAL && Actions.MoveOf(f)?.gust is GustSpec g && f.stateFrame >= g.from && f.stateFrame <= g.to)
                    by.Add((f.team, f.x, f.y, f.x, f.y - g.h, g.w));
            }
            foreach (var e in events)
                if (e.type == "explode" && e.port >= 0 && e.port < fighters.Count) by.Add((fighters[e.port].team, e.x, e.y, e.x, e.y, e.r));
            foreach (var p in projectiles)
                if (!p.dead && p.owner >= 0 && GameData.Character(p.charId).projectiles.TryGetValue(p.id, out var pd) && pd.push > 0) by.Add((fighters[p.owner].team, p.prevX, p.prevY, p.x, p.y, pd.r));
            gas.RemoveAll(g =>
            {
                if (g.life <= 0) return true;
                foreach (var (team, x, y, x2, y2, r) in by)
                    if (team != fighters[g.owner].team && SegGap(g.x, g.y, x, y, x2, y2) < r + g.r * 0.6)
                    {
                        events.Add(new SimEvent { type = "gasClear", port = g.owner, x = g.x, y = g.y, r = g.r });
                        return true;
                    }
                return false;
            });
        }

        static double SegGap(double px, double py, double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay, l = dx * dx + dy * dy, t = l > 0 ? SimMath.Clamp(((px - ax) * dx + (py - ay) * dy) / l, 0, 1) : 0;
            return SimMath.Hypot(px - ax - dx * t, py - ay - dy * t);
        }

        // --- The pin and the needle ----------------------------------------------------------------------------------------------------------------
        // A tick of her on top of them, before the throw state's own. True: it has gone on to another part of it.
        public bool Pinned(Fighter f, CharacterDef def, Fighter v)
        {
            var s = def.morana;
            if (s == null || v == null || f.move != s.pin && f.move != s.clawR && f.move != s.clawL && f.move != s.needle) return false;
            if (f.pinLeft <= 0) f.pinLeft = s.pinFrames;
            if (Array.IndexOf(v.buf, 0) >= 0 || v.smashXAge == 0 || v.smashYAge == 0) f.pinLeft -= s.pinMash;
            f.pinLeft = Math.Max(1, f.pinLeft - 1);
            if (f.move == s.needle) return false; // (it's on its way out already)
            bool under = !f.grounded && f.y < SolidFloor().top - s.pinDrop;
            string to = under || f.pinLeft <= 1 && f.move == s.pin ? s.off : null;
            if (to == null && f.move == s.pin)
            {
                if (f.Consume(BI.Special)) to = s.needle;
                else if (f.Consume(BI.Attack)) to = f.arm++ % 2 == 0 ? s.clawR : s.clawL;
            }
            if (to == null) return false;
            Actions.EnterThrowMove(f, v, def, to, false, true);
            return true;
        }

        // "poison" move event, on whoever she's holding: e.v percent a second for e.dur frames.
        public void Inject(Fighter f, MoveEvent e)
        {
            var v = Actions.Partner(this, f);
            if (v == null) return;
            v.poisonTimer = e.dur;
            v.poisonDps = e.v;
            v.poisonBy = f.port;
            events.Add(new SimEvent { type = "poisoned", port = v.port, attacker = f.port, x = v.x, y = v.y + GameData.Character(v).height * 0.6 });
        }

        // "sink" move event: she lets go; they go down over e.dur frames, then lie there for e.v and get up.
        public void Sink(Fighter f, MoveEvent e)
        {
            var v = Actions.Partner(this, f);
            if (v == null) return;
            Actions.ReleaseGrab(this, f, v, false);
            v.EnterState(FState.DIZZY);
            v.subState = e.dur + (int)e.v;
            v.sunk = e.dur;
            v.lastHitBy = f.port;
            events.Add(new SimEvent { type = "sink", port = v.port, attacker = f.port, x = v.x, y = v.y });
        }

        // --- The Final Smash ------------------------------------------------------------------------------------------------------------------------
        // How far the cloud round her reaches at that frame of it (0: there isn't one), and where its middle is.
        public double CloudR(Fighter f, CharacterDef def, double at)
        {
            var c = def.morana?.final;
            if (c == null || def.breaker == null || f.state != FState.SPECIAL || f.move != def.breaker.move || at < c.from || at > c.burst) return 0;
            double t = SimMath.Clamp((at - c.from) / (c.grown - c.from), 0, 1);
            return c.least + (Math.Max(c.least, FloorWidth() * c.share) - c.least) * t * t * (3 - 2 * t);
        }
        public static double CloudY(Fighter f, CharacterDef def) => f.y + def.morana.final.up;

        void Overpressure(Fighter f, CharacterDef def, MoranaSpec s)
        {
            var c = s.final;
            double r = CloudR(f, def, f.stateFrame), y = CloudY(f, def);
            if (r <= 0) return;
            bool burst = f.stateFrame == c.burst;
            var caught = new List<int>();
            foreach (var v in fighters)
            {
                if (!v.IsActive || v.state == FState.RESPAWN || !Breathes(v, f)) continue;
                var vd = GameData.Character(v);
                if (BodyGap(v, vd, f.x, y) > r) continue;
                if (!burst || v == f)
                {
                    GasDamage(v, vd, f.port, s, c.dps);
                    if (v != f && v.slowTimer < 8) v.slowTimer = 40; // (a quarter slower while they're in it)
                    continue;
                }
                if (v.invincible > 0) continue;
                caught.Add(v.port);
                Combat.TankBlast(this, f, v, c);
            }
            if (!burst) return;
            events.Add(new SimEvent { type = "morBurst", port = f.port, x = f.x, y = y, r = r });
            for (int i = 0; i < c.shards; i++) // the glass, out past the edge of it: for whoever the blast didn't reach
            {
                double a = 2 * Math.PI * (i + 0.5) / c.shards, v = r * 1.5 / 40;
                Projectiles.SpawnAt(this, f.port, def.id, c.shard, f.x, y, f.facing, root: f.CopyId);
                var p = projectiles[projectiles.Count - 1];
                p.vx = SimMath.Cos(a) * v;
                p.vy = SimMath.Sin(a) * v;
                p.hitPorts.AddRange(caught);
            }
        }
    }
}
