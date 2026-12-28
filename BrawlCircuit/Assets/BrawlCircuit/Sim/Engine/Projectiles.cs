// =============================================================================
// Projectiles.cs - port of src/sim/projectiles.js.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public static class Projectiles
    {
        // A projectile's damage now for its age (ProjectileDef.peakAge: Cuphead's lobber, hardest on its first fall).
        public static double Peak(Projectile p, ProjectileDef d)
        {
            if (d.peakAge <= 0) return 1;
            double off = System.Math.Min(1, System.Math.Abs(p.age - d.peakAge) / System.Math.Max(1, d.peakWidth));
            return 1 - (1 - d.peakMin) * off;
        }

        public static void Spawn(SimWorld w, Fighter f, CharacterDef def, string id, double ox, double oy, bool flip = false)
        {
            if (!def.projectiles.TryGetValue(id, out var p)) return;
            int facing = flip ? -f.facing : f.facing; // flip: thrown behind him
            double x = f.x + ox * facing;
            double y = f.y + oy;
            // thrown from a charged move (held special): faster and harder, like a charged smash
            var fm = Actions.MoveOf(f);
            double charge = (fm != null ? fm.EffCharge(f.chargeFrames) : f.chargeFrames) / 60.0;
            int life = p.life;
            if (p.fuel && (def.enchant != null || def.fuel != null)) // Club Penguin's flame breath: shorter as his fuel runs down (Brotato's flamethrower)
            {
                double use = def.enchant?.flameUse ?? def.fuel.use, min = def.enchant?.flameMin ?? def.fuel.min;
                life = System.Math.Max(2, (int)System.Math.Round(p.life * f.flameFuel));
                f.flameFuel = System.Math.Max(min, f.flameFuel - use);
            }
            if (p.single) // one of his at a time (Luxo's Pixar ball): his old one, flying or lying, goes
            {
                foreach (var o in w.projectiles) if (!o.dead && o.owner == f.port && o.id == id && o.charId == def.id) o.dead = true;
                if (p.item != null) w.items.RemoveAll(it => it.kind == p.item && it.charId == def.id && it.holder < 0 && it.owner == f.port);
            }
            w.projectiles.Add(new Projectile
            {
                uid = w.nextUid++, owner = f.port, charId = def.id, id = id, root = f.CopyId, x = x, y = y, prevX = x, prevY = y, // def: whose projectile it is
                vx = p.speed * System.Math.Max(0.2, 1 + p.speedPerSec * charge) * facing, vy = p.vy, facing = facing, life = life, age = 0, dead = false,
                power = 1 + p.powerPerSec * charge, size = f.size,
            });
            // Bill's eye beam goes after someone he has Bound (ProjectileDef.homeBound): the first of them
            if (p.homeBound > 0)
                foreach (var t in w.fighters)
                    if (t.boundTimer > 0 && t.boundBy == f.port && t.IsActive) { w.projectiles[w.projectiles.Count - 1].target = t.port; break; }
            // Koko overcharged: this shot's bigger and harder (one of OverchargeSpec.shots)
            double ocMult = def.overcharge?.mult ?? 1;
            if (def.overcharge != null && f.overcharge > 0 && p.hitbox != null && p.item == null && def.id == f.charId
                && (def.overcharge.load <= 0 || def.overcharge.only.TryGetValue(id, out ocMult)))
            {
                var np = w.projectiles[w.projectiles.Count - 1];
                np.power *= ocMult;
                np.big = def.overcharge.size;
                f.overcharge--;
                w.events.Add(new SimEvent { type = "overchargeShot", port = f.port, x = x, y = y, level = f.overcharge });
            }
            if (p.chip > 0) w.CutShard(f, def, w.projectiles[w.projectiles.Count - 1], p); // Cairn's: as big as the crystal he paid for it
            if (p.anchor) w.AnchorAway(f, def, w.projectiles[w.projectiles.Count - 1], p); // Scourge's anchor: he's Away now
            if (p.returnAt > 0) f.hatOut = true; // a boomerang hat: off his head until he catches it
            if (p.item != null && p.item == def.hatItem) f.hatOut = true; // Darwin's banana gun thrown: out of his hands until he picks it up
            if (p.untilFrame > 0) { var made = w.projectiles[w.projectiles.Count - 1]; made.ownerInst = f.moveInstance; made.relX = x - f.x; made.relY = y - f.y; }
            f.stats.projectiles++;
            w.events.Add(new SimEvent { type = "projectile", port = f.port, x = x, y = y, id = id, dir = facing }); // (dir: the way it flies)
            // fired from inside a wall or the floor (Aang's fire kick against a wall): it bursts there instead of flying out
            if (p.noSpawnInWall)
                foreach (var s in w.Stage.solids)
                    if (x > s.x1 && x < s.x2 && y > s.y1 && y < s.y2)
                    {
                        var made = w.projectiles[w.projectiles.Count - 1];
                        made.dead = true;
                        w.events.Add(new SimEvent { type = "projectileHitWall", x = x, y = y, port = f.port });
                        Burst(w, made, p, y);
                        break;
                    }
            if (p.sound != null) w.events.Add(new SimEvent { type = "sfxHold", id = p.sound, port = f.port, x = x, y = y }); // until "sfxStop"
        }

        // A projectile spawned at a world position (not from a fighter's move): Frozone's melting ice
        // dripping icicles. Thrown by `owner` for hits and knockback direction; root: the ability it counts as
        // (none for a thrown world item). later: spawned from inside the projectiles' own update (Brotato's turret firing), so
        // it joins them at the end of the frame (FlushBursts).
        public static void SpawnAt(SimWorld w, int owner, string charId, string id, double x, double y, int facing, int itemOwner = -1, string root = null, bool later = false)
        {
            if (!GameData.Character(charId).projectiles.TryGetValue(id, out var p)) return;
            (later ? w.newProjectiles : w.projectiles).Add(new Projectile
            {
                uid = w.nextUid++, owner = owner, charId = charId, id = id, root = root, x = x, y = y, prevX = x, prevY = y,
                vx = p.speed * facing, vy = p.vy, facing = facing, life = p.life, age = 0, dead = false, power = 1, itemOwner = itemOwner,
                size = owner >= 0 && owner < w.fighters.Count && w.fighters[owner].charId == charId ? w.fighters[owner].size : 1,
            });
            w.events.Add(new SimEvent { type = "projectile", port = owner, x = x, y = y, id = id });
        }

        // A projectile with a burst (Donny's rocket) leaves an explosion where it stops: a
        // stationary blast that hits everyone in it once.
        // exclude: someone the projectile itself just hit (the blast doesn't hit them twice).
        // ids: these instead of its burst (its stickBurst, hitting someone).
        public static void Burst(SimWorld w, Projectile p, ProjectileDef def, double? atY = null, int exclude = -1, string ids = null)
        {
            foreach (var id in (ids ?? def.burst)?.Split(',') ?? new string[0])
            {
                if (!GameData.Character(p).projectiles.TryGetValue(id, out var b)) continue;
                double y = (atY ?? p.y) + b.spawnY;
                var blast = new Projectile
                {
                    uid = w.nextUid++, owner = p.owner, charId = p.charId, id = id, root = p.root, x = p.x, y = y, prevX = p.x, prevY = y,
                    vx = 0, vy = b.vy, facing = p.facing, life = b.life, age = 0, dead = false, power = p.power, size = p.size,
                };
                if (exclude >= 0) blast.hitPorts.Add(exclude);
                blast.target = exclude >= 0 ? exclude : p.target; // what it goes after / rides on (Mr. Monopoly's cat, iron, missile)
                if (b.latch != null) Latch(w, blast, b);
                w.newProjectiles.Add(blast);
                if (b.explode > 0) w.events.Add(new SimEvent { type = "explode", port = p.owner, x = p.x, y = y, r = b.explode, id = id });
                else w.events.Add(new SimEvent { type = "burst", port = p.owner, x = p.x, y = y, r = b.r, id = id });
            }
            // now and then something else comes up with it (Jack's jar of dirt: the kraken)
            if (def.rareBurst != null && w.rng.Next() < def.rareChance && GameData.Character(p).projectiles.TryGetValue(def.rareBurst, out var rb))
            {
                double y = (atY ?? p.y) + rb.spawnY;
                w.newProjectiles.Add(new Projectile
                {
                    uid = w.nextUid++, owner = p.owner, charId = p.charId, id = def.rareBurst, root = p.root, x = p.x, y = y, prevX = p.x, prevY = y,
                    vx = 0, vy = rb.vy, facing = p.facing, life = rb.life, age = 0, dead = false, power = p.power, size = p.size,
                });
                w.events.Add(new SimEvent { type = "rareBurst", port = p.owner, x = p.x, y = y, r = rb.r, id = def.rareBurst });
            }
        }

        // Set one off now (Freddy pressing his box's button again): it bursts where it is.
        public static void Detonate(SimWorld w, Projectile p)
        {
            if (p.dead) return;
            var def = GameData.Character(p).projectiles[p.id];
            p.dead = true;
            Burst(w, p, def);
        }

        // Remove the projectiles that stopped; one that's really an item (the Lego arm) lies where it stopped.
        public static void RemoveDead(SimWorld w)
        {
            foreach (var p in w.projectiles)
            {
                if (!p.dead || !GameData.Character(p).projectiles.TryGetValue(p.id, out var d)) continue;
                // a hat thrown by its owner and caught (or one that's only ever a boomerang, Perry's) is back on his head; not caught
                // (Pops'), it lies where it stopped as an item, still off his head
                bool own = p.itemOwner < 0 && d.returnAt > 0 && p.owner >= 0 && p.owner < w.fighters.Count;
                if (d.item != null && !p.caught) w.DropItem(p, d);
                if (own && (p.caught || d.item == null)) w.fighters[p.owner].hatOut = false;
                if (d.sound != null) w.events.Add(new SimEvent { type = "sfxStop", id = d.sound, port = p.owner, x = p.x, y = p.y });
            }
            w.projectiles.RemoveAll(p => p.dead);
        }

        // A bounce pad (Jonesy's): anyone touching it, its builder too, is bounced along its normal (a floor pad: up, a wall
        // pad: away from the wall and a little up, a pad on a ramp: up and back off the slope), each fighter at most every
        // 30 frames ("padBounce"). Stuck to a face (span), it covers the whole face; otherwise it's a pad of radius r.
        static void Bounce(SimWorld w, Projectile p, ProjectileDef def)
        {
            double nx = p.nx, ny = p.ny;
            if (nx == 0 && ny == 0) ny = 1;
            if (p.age % 30 == 0) p.hitPorts.Clear();
            foreach (var f in w.fighters)
            {
                if (!f.IsActive || p.hitPorts.Contains(f.port)) continue;
                switch (f.state)
                {
                    case FState.IDLE: case FState.WALK: case FState.DASH: case FState.RUN: case FState.RUN_TURN: case FState.SKID:
                    case FState.TURN: case FState.CROUCH: case FState.JUMP_SQUAT: case FState.LANDING: case FState.AIR: case FState.FALL_SPECIAL:
                    case FState.HITSTUN: case FState.TUMBLE: case FState.AIR_ATTACK: case FState.SHIELD:
                        break;
                    default: continue;
                }
                var fd = GameData.Character(f);
                bool touch = p.span > 0 ? InBand(p, f, fd, 12)
                    : Math.Abs(f.x - p.x) <= def.r + fd.ecbW * 0.5 && f.y <= p.y + def.r && f.y + fd.height >= p.y - def.r;
                if (!touch) continue;
                if (ny > 0.5 && f.vy > 0.5 && !f.grounded) continue; // already flying up off it
                p.hitPorts.Add(f.port);
                f.vx = nx * def.pad;
                f.vy = Math.Max(ny * def.pad, ny < 0.5 ? 2.5 : 0);
                f.kbx = f.kby = 0;
                f.grounded = false;
                f.groundId = -1;
                f.fastFalling = false;
                if (f.state != FState.AIR_ATTACK && f.state != FState.HITSTUN && f.state != FState.TUMBLE) f.EnterState(FState.AIR);
                w.events.Add(new SimEvent { type = "padBounce", port = f.port, x = p.x, y = p.y });
            }
        }

        // Is any of the fighter's body in the band `depth` deep in front of a face-stuck projectile (along its whole face)?
        public static bool InBand(Projectile p, Fighter f, CharacterDef fd, double depth)
        {
            double tx = p.ny, ty = -p.nx, hw = fd.ecbW * 0.9, h = fd.height;
            double[] qx = { f.x, f.x, f.x, f.x - hw, f.x + hw, f.x - hw, f.x + hw };
            double[] qy = { f.y, f.y + h * 0.5, f.y + h, f.y + h * 0.5, f.y + h * 0.5, f.y + 2, f.y + 2 };
            for (int i = 0; i < qx.Length; i++)
            {
                double dx = qx[i] - p.x, dy = qy[i] - p.y;
                double along = dx * tx + dy * ty, outward = dx * p.nx + dy * p.ny;
                if (Math.Abs(along) <= p.span + 2 && outward >= -3 && outward <= depth) return true;
            }
            return false;
        }

        // An armed mine (Crazy Dave's potato mine): the first opponent whose body touches it sets it off (its burst).
        public static void MineTouch(SimWorld w, Projectile p, ProjectileDef def, Capsule cap)
        {
            var owner = p.owner >= 0 && p.owner < w.fighters.Count ? w.fighters[p.owner] : null;
            foreach (var v in w.fighters)
            {
                if (!v.IsActive || v.port == p.owner || (owner != null && v.team == owner.team) || Combat.IsIntangible(v)) continue;
                bool touch = false;
                foreach (var h in Combat.GetHurtboxes(v, GameData.Character(v)))
                {
                    double d = SimMath.DistSqSegSeg(cap.ax, cap.ay, cap.bx, cap.by, h.ax, h.ay, h.bx, h.by), r = cap.r + h.r;
                    if (d <= r * r) { touch = true; break; }
                }
                if (!touch) continue;
                p.dead = true;
                w.events.Add(new SimEvent { type = "mineBoom", port = p.owner, attacker = v.port, x = p.x, y = p.y, id = p.id });
                Burst(w, p, def);
                return;
            }
        }

        // A springing trap (Jonesy's spikes): out and hitting from `trigger` frames after it was set off, for deployFor frames.
        public static bool Deployed(Projectile p, ProjectileDef def) =>
            def.trigger >= 0 && p.trig >= 0 && p.age - p.trig >= def.trigger && p.age - p.trig < def.trigger + def.deployFor;

        // Waiting, it's set off by an opponent (of its owner) coming close in front of it (on it, next to it, under it);
        // once it has been out, it goes back in and waits again.
        static void Spring(SimWorld w, Projectile p, ProjectileDef def)
        {
            if (p.trig < 0)
            {
                var owner = p.owner >= 0 && p.owner < w.fighters.Count ? w.fighters[p.owner] : null;
                foreach (var v in w.fighters)
                {
                    if (!v.IsActive || v.port == p.owner || (owner != null && v.team == owner.team)) continue;
                    if (!InBand(p, v, GameData.Character(v), def.r * 1.8)) continue;
                    p.trig = p.age;
                    p.hitPorts.Clear(); // each time it springs, it can hit them again
                    w.events.Add(new SimEvent { type = "trapSet", port = p.owner, x = p.x, y = p.y, id = p.id });
                    break;
                }
                return;
            }
            int t = p.age - p.trig;
            if (t == def.trigger)
            {
                w.events.Add(new SimEvent { type = "spikesOut", port = p.owner, x = p.x, y = p.y, dx = p.nx, dy = p.ny });
            }
            if (t >= def.trigger + def.deployFor + def.rearm) p.trig = -1;
        }

        // How big (and hard-hitting) it still is: one that melts (Jonesy's snowball) shrinks to `shrink` by the end of its life.
        public static double Shrink(Projectile p, ProjectileDef def) =>
            def.shrink > 0 && def.life > 0 ? 1 + (def.shrink - 1) * Math.Min(1.0, p.age / (double)def.life) : 1;

        // Blasts spawned during a step join the world at the end of it (never while it's being iterated).
        public static void FlushBursts(SimWorld w)
        {
            if (w.newProjectiles.Count == 0) return;
            w.projectiles.AddRange(w.newProjectiles);
            w.newProjectiles.Clear();
        }

        // Hopping back along the floor to its thrower (Club Penguin's puffle after its bounce): little hops toward him,
        // gone when it reaches him (or he's gone, or it falls off).
        static void RunBack(SimWorld w, StageDef stage, Projectile p, ProjectileDef def)
        {
            var o = p.owner >= 0 && p.owner < w.fighters.Count ? w.fighters[p.owner] : null;
            if (o == null || !o.IsActive) { p.dead = true; return; }
            double dx = o.x - p.x;
            int dir = dx >= 0 ? 1 : -1;
            p.facing = dir;
            p.vx = dir * def.runBack;
            double py = p.y;
            p.vy -= def.gravity;
            p.x += p.vx;
            p.y += p.vy;
            p.age++;
            if (--p.life <= 0 || p.y < stage.blast.bottom) { p.dead = true; return; }
            foreach (var s in stage.surfaces)
                if (p.vy <= 0 && p.x >= s.x1 && p.x <= s.x2 && py >= s.YAt(p.x) && p.y <= s.YAt(p.x))
                {
                    p.y = s.YAt(p.x) + def.r;
                    p.vy = 1.6; // hop, hop
                    break;
                }
            if (System.Math.Abs(o.x - p.x) <= def.runBack + 6 && System.Math.Abs(o.y - p.y) < 40)
            {
                p.dead = true;
                w.events.Add(new SimEvent { type = "catch", port = p.owner, x = p.x, y = p.y, id = p.id });
            }
        }

        // The stick turns a steered projectile toward where it points (by at most def.steer degrees a frame), same speed;
        // neutral, it flies straight on. Its owner out of the move that fired it (MoveDef.waitProj): it comes back.
        static void Steer(SimWorld w, Projectile p, ProjectileDef def)
        {
            var o = w.fighters[p.owner];
            var om = o.IsActive && o.state == FState.SPECIAL ? Actions.MoveOf(o) : null;
            if (om == null || om.waitProj != p.id)
            {
                p.returning = true;
                return;
            }
            double sx = o.input.lx, sy = o.input.ly, speed = SimMath.Hypot(p.vx, p.vy);
            if (def.steer <= 0 || SimMath.Hypot(sx, sy) < 0.5 || speed < 1e-6) return;
            double cur = SimMath.Atan2(p.vy, p.vx), d = SimMath.Atan2(sy, sx) - cur, step = def.steer * Math.PI / 180;
            while (d > Math.PI) d -= 2 * Math.PI;
            while (d < -Math.PI) d += 2 * Math.PI;
            cur += Math.Max(-step, Math.Min(step, d));
            p.vx = SimMath.Cos(cur) * speed;
            p.vy = SimMath.Sin(cur) * speed;
            if (Math.Abs(p.vx) > 0.01) p.facing = p.vx > 0 ? 1 : -1;
        }

        // Riding on someone (Mr. Monopoly's cat, iron and thimble): kept on their head, body or feet; gone with them.
        static bool Latch(SimWorld w, Projectile p, ProjectileDef def)
        {
            var t = p.target >= 0 && p.target < w.fighters.Count ? w.fighters[p.target] : null;
            if (t == null || !t.IsActive || t.state == FState.RESPAWN) { p.dead = true; return false; }
            double h = GameData.Character(t).height;
            double k = def.latch == "head" ? 1.0 : def.latch == "feet" ? 0 : 0.55;
            if (t.pinned) k *= 0.3; // lying flat under the iron
            p.x = t.x;
            p.y = t.y + h * k;
            p.facing = t.facing;
            return true;
        }

        // Homing (the battleship's missile): turns toward its target (else the nearest opponent's middle), same speed.
        static void Home(SimWorld w, Projectile p, ProjectileDef def)
        {
            Fighter t = p.target >= 0 && p.target < w.fighters.Count && w.fighters[p.target].IsActive ? w.fighters[p.target] : null;
            if (t == null)
            {
                var o = p.owner >= 0 && p.owner < w.fighters.Count ? w.fighters[p.owner] : null;
                double best = double.MaxValue;
                foreach (var f in w.fighters)
                {
                    if (!f.IsActive || f.port == p.owner || (o != null && f.team == o.team) || f.state == FState.RESPAWN) continue;
                    double d = SimMath.Hypot(f.x - p.x, f.y - p.y);
                    if (d < best) { best = d; t = f; }
                }
            }
            double speed = SimMath.Hypot(p.vx, p.vy);
            if (t == null || speed < 1e-6) return;
            double ty = t.y + GameData.Character(t).height * 0.5;
            double cur = SimMath.Atan2(p.vy, p.vx), d0 = SimMath.Atan2(ty - p.y, t.x - p.x) - cur, step = def.homing * Math.PI / 180;
            while (d0 > Math.PI) d0 -= 2 * Math.PI;
            while (d0 < -Math.PI) d0 += 2 * Math.PI;
            cur += Math.Max(-step, Math.Min(step, d0));
            p.vx = SimMath.Cos(cur) * speed;
            p.vy = SimMath.Sin(cur) * speed;
            if (Math.Abs(p.vx) > 0.01) p.facing = p.vx > 0 ? 1 : -1;
        }

        // Turns toward its target's middle by at most `deg` degrees a frame, same speed; the target gone: straight on.
        static void HomeOn(SimWorld w, Projectile p, double deg)
        {
            var t = p.target < w.fighters.Count ? w.fighters[p.target] : null;
            double speed = SimMath.Hypot(p.vx, p.vy);
            if (t == null || !t.IsActive || t.state == FState.RESPAWN || speed < 1e-6) return;
            double ty = t.y + GameData.Character(t).height * 0.5;
            double cur = SimMath.Atan2(p.vy, p.vx), d0 = SimMath.Atan2(ty - p.y, t.x - p.x) - cur, step = deg * Math.PI / 180;
            while (d0 > Math.PI) d0 -= 2 * Math.PI;
            while (d0 < -Math.PI) d0 += 2 * Math.PI;
            cur += Math.Max(-step, Math.Min(step, d0));
            p.vx = SimMath.Cos(cur) * speed;
            p.vy = SimMath.Sin(cur) * speed;
            if (Math.Abs(p.vx) > 0.01) p.facing = p.vx > 0 ? 1 : -1;
        }

        // Master Chief's bubble shield (ProjectileDef.dome): up once it has landed and is domeAt frames old.
        public static bool DomeUp(Projectile p, ProjectileDef d) => !p.dead && d.dome > 0 && p.landed && p.age >= d.domeAt;

        static bool InDome(Projectile p, ProjectileDef d, double x, double y) => y >= p.y - 3 && SimMath.Hypot(x - p.x, y - p.y) < d.dome;

        // Is a bubble shield between these two points (one of them inside it, the other out)? Then a hit from one to the
        // other doesn't get through (Combat.Resolve).
        public static bool DomeBetween(SimWorld w, double ax, double ay, double bx, double by, out double hx, out double hy)
        {
            hx = hy = 0;
            foreach (var p in w.projectiles)
            {
                var d = GameData.Character(p).projectiles[p.id];
                if (!DomeUp(p, d) || InDome(p, d, ax, ay) == InDome(p, d, bx, by)) continue;
                // where the line between them crosses the dome (near enough: toward the outside point, on its surface)
                bool aIn = InDome(p, d, ax, ay);
                double ox = aIn ? bx : ax, oy = aIn ? by : ay, dx = ox - p.x, dy = Math.Max(0, oy - p.y), dd = Math.Max(1e-6, SimMath.Hypot(dx, dy));
                hx = p.x + dx / dd * d.dome;
                hy = p.y + dy / dd * d.dome;
                return true;
            }
            return false;
        }

        // ...and someone else's projectile coming into one breaks on it ("domeBlock"). (His own pass out through it; what's
        // already inside, or started there, isn't touched.)
        static void DomeBlock(SimWorld w)
        {
            foreach (var p in w.projectiles)
            {
                var d = GameData.Character(p).projectiles[p.id];
                if (!DomeUp(p, d)) continue;
                foreach (var q in w.projectiles)
                {
                    if (q == p || q.dead || q.owner == p.owner) continue;
                    var qd = GameData.Character(q).projectiles[q.id];
                    if (qd.dome > 0 || !InDome(p, d, q.x, q.y) || InDome(p, d, q.prevX, q.prevY)) continue;
                    q.dead = true;
                    w.events.Add(new SimEvent { type = "domeBlock", port = p.owner, attacker = q.owner, x = q.x, y = q.y, id = q.id, projectile = true });
                    // (a rocket goes off on it, outside: its blast doesn't get in either)
                    if (qd.explode > 0) w.events.Add(new SimEvent { type = "explode", port = q.owner, x = q.x, y = q.y, r = qd.explode, id = q.id });
                    Burst(w, q, qd);
                }
            }
        }

        // Deployed explosives (ProjectileDef.detonates) go off when something flies into them: anyone's projectile (a blast too,
        // so they set each other off) or a loose item falling or thrown onto them. A mine has to be armed first.
        // Brotato's mini turret, down: turned to the nearest opponent, it fires its shots in turn (TurretSpec).
        static void Turret(SimWorld w, Projectile p, ProjectileDef def)
        {
            var tu = def.turret;
            int team = p.owner >= 0 && p.owner < w.fighters.Count ? w.fighters[p.owner].team : -1;
            Fighter near = null;
            double best = double.MaxValue;
            foreach (var v in w.fighters)
            {
                if (!v.IsActive || v.team == team) continue;
                double d = Math.Abs(v.x - p.x) + Math.Abs(v.y - p.y) * 0.5;
                if (d < best) { best = d; near = v; }
            }
            if (near != null && Math.Abs(near.x - p.x) > 1) p.facing = near.x > p.x ? 1 : -1;
            int t = p.age - tu.first;
            if (tu.shots.Count == 0 || t < 0 || t % Math.Max(1, tu.every) != 0) return;
            string shot = tu.shots[p.shot % tu.shots.Count];
            p.shot++;
            SpawnAt(w, p.owner, p.charId, shot, p.x + p.facing * tu.mx, p.y + tu.my, p.facing, -1, p.root, true);
            w.events.Add(new SimEvent { type = "turretShot", port = p.owner, x = p.x + p.facing * tu.mx, y = p.y + tu.my, id = shot, dir = p.facing });
        }

        // Fragile ones (Brotato's turret, his plank): an opponent's attack touching it, or a shot of theirs flying into it, breaks
        // it at once (its burst goes off: the plank blows up). fragileOwn: his own too (the plank, hit in the air).
        static void Fragile(SimWorld w)
        {
            foreach (var p in w.projectiles)
            {
                if (p.dead) continue;
                var d = GameData.Character(p).projectiles[p.id];
                if (!d.fragile) continue;
                int team = p.owner >= 0 && p.owner < w.fighters.Count ? w.fighters[p.owner].team : -1;
                int by = -1;
                // (one standing on the floor: all of it, its foot to 2r up; in the air its middle)
                double cy0 = p.landed ? p.y + d.r * 0.5 : p.y + d.r * 0.5, cy1 = p.landed ? p.y + d.r * 2 : cy0;
                foreach (var v in w.fighters)
                {
                    if (!v.IsActive || v.hitlag > 0) continue;
                    if (v.team == team && !(d.fragileOwn && v.port == p.owner && p.age > 10)) continue;
                    foreach (var h in Combat.GetActiveHitboxes(v))
                    {
                        double r = h.r + d.r;
                        if (SimMath.DistSqSegSeg(h.ax, h.ay, h.bx, h.by, p.x, cy0, p.x, cy1) > r * r) continue;
                        by = v.port;
                        break;
                    }
                    if (by >= 0) break;
                }
                if (by < 0)
                    foreach (var q in w.projectiles)
                    {
                        if (q == p || q.dead) continue;
                        int qteam = q.owner >= 0 && q.owner < w.fighters.Count ? w.fighters[q.owner].team : -2;
                        var qd = GameData.Character(q).projectiles[q.id];
                        if (qteam == team && !(d.fragileOwn && q.owner == p.owner && !qd.sits && !qd.fragile && p.age > 10)) continue;
                        if (qd.inert || qd.dome > 0 || qd.pad > 0) continue;
                        double r = qd.r + d.r;
                        if (SimMath.DistSqSegSeg(q.prevX, q.prevY, q.x, q.y, p.x, cy0, p.x, cy1) > r * r) continue;
                        by = q.owner;
                        if (!qd.pierce) q.dead = true;
                        break;
                    }
                if (by < 0) continue;
                p.dead = true;
                // broken (not just worn out): its owner waits before putting down another (the turret: 8 s)
                if (d.brokenWait > 0 && p.owner >= 0 && p.owner < w.fighters.Count) w.fighters[p.owner].usesWait = d.brokenWait;
                w.events.Add(new SimEvent { type = "fragileBreak", port = p.owner, attacker = by, x = p.x, y = p.y, id = p.id });
                Burst(w, p, d);
            }
        }

        static void ShotOff(SimWorld w)
        {
            foreach (var p in w.projectiles)
            {
                if (p.dead) continue;
                var d = GameData.Character(p).projectiles[p.id];
                if (!d.detonates || (d.mine && p.age < d.armAfter)) continue;
                int by = -1;
                foreach (var q in w.projectiles)
                {
                    if (q == p || q.dead) continue;
                    var qd = GameData.Character(q).projectiles[q.id];
                    if (qd.dome > 0 || qd.latch != null || qd.pad > 0 || q.span > 0) continue; // (stuck in place, not flying)
                    if (!qd.pierce && SimMath.Hypot(q.x - q.prevX, q.y - q.prevY) < 0.3) continue; // lying still beside it
                    double r = qd.r + d.r;
                    if (SimMath.DistSqSegSeg(q.prevX, q.prevY, q.x, q.y, p.x, p.y, p.x, p.y) > r * r) continue;
                    by = q.owner;
                    if (!qd.pierce && !qd.returnOnHit) q.dead = true; // (a thrown item drops there)
                    break;
                }
                if (by < 0)
                    foreach (var it in w.items)
                    {
                        if (it.holder >= 0 || it.grounded || it.gone > 0 || SimMath.Hypot(it.x - p.x, it.y - p.y) > d.r + 6) continue;
                        by = it.owner;
                        break;
                    }
                if (by < 0) continue;
                p.dead = true;
                w.events.Add(new SimEvent { type = "shotOff", port = p.owner, attacker = by, x = p.x, y = p.y, id = p.id });
                if (d.mine) w.events.Add(new SimEvent { type = "mineBoom", port = p.owner, attacker = by, x = p.x, y = p.y, id = p.id });
                Burst(w, p, d);
            }
        }

        // Caught in a water parry (Aang's Water Parry, MoveDef.parry): it circles him in the ring (frozen in its flight: no
        // ageing, no hitting, no walls), then flies back at whoever threw it, or back the way it came if they're gone, his
        // now. If he's knocked out of the move (hit, grabbed, KO'd) before he lets it go it's let go safely: a thrown item
        // drops where it is (RemoveDead: a world item again), anything else fizzles out.
        static void Held(SimWorld w, Projectile p, ProjectileDef def)
        {
            var h = p.heldBy < w.fighters.Count ? w.fighters[p.heldBy] : null;
            var m = h != null ? Actions.MoveOf(h) : null;
            bool holding = h != null && h.IsActive && m != null && m.parry != null && h.parryLive == p.heldKey
                           && h.port * 100000 + h.moveInstance == p.heldKey;
            if (!holding)
            {
                if (h != null) h.parryBlob = false;
                p.heldBy = -1;
                p.vx = p.vy = 0;
                p.dead = true;
                w.events.Add(new SimEvent { type = def.item != null ? "parryDrop" : "parryFizzle", port = p.owner, x = p.x, y = p.y, id = p.id });
                return;
            }
            var hd = GameData.Character(h);
            var pr = m.parry;
            double cx = h.x, cy = h.y + hd.height * 0.5;
            if (pr.blobRk != null && pr.BlobAt(h.stateFrame, out double bx, out double by)) { cx = h.x + bx * h.facing; cy = h.y + by; } // (in the droplet in his hands)
            p.heldAge++;
            p.heldAngle += 0.42 * h.facing;
            double r = pr.blobF != null ? pr.orbit : Math.Min(pr.orbit, pr.orbit * p.heldAge / 4.0 + 6); // drawn into the ring (a blob swirls round at its own reach)
            p.x = cx + SimMath.Cos(p.heldAngle) * r;
            p.y = cy + SimMath.Sin(p.heldAngle) * r * 0.6;
            if (p.heldAge == 1) { p.prevX = p.x; p.prevY = p.y; }
            if (pr.blobF != null) { h.parryBlob = true; h.parryBlobX = p.x; h.parryBlobY = p.y; h.parryBlobR = pr.blobR; } // (it's in the blob)
            if ((pr.release > 0 ? h.stateFrame < pr.release : p.heldAge < pr.hold) && h.stateFrame < m.total - 1) return;
            // let go: at the thrower (if they're still there), else straight back the way it came
            double dx, dy;
            var t = p.thrower >= 0 && p.thrower < w.fighters.Count && p.thrower != h.port ? w.fighters[p.thrower] : null;
            if (t != null && t.IsActive && t.state != FState.KO && t.state != FState.ELIMINATED)
            {
                dx = t.x - p.x;
                dy = t.y + GameData.Character(t).height * 0.5 - p.y;
            }
            else
            {
                dx = -p.inVx;
                dy = -p.inVy;
                if (Math.Abs(dx) + Math.Abs(dy) < 1e-6) { dx = h.facing; dy = 0; }
            }
            double d = Math.Max(1e-6, SimMath.Hypot(dx, dy));
            double speed = Math.Max(pr.minSpeed, SimMath.Hypot(p.inVx, p.inVy) * pr.speed);
            p.vx = dx / d * speed;
            p.vy = dy / d * speed + (def.gravity > 0 ? def.gravity * d / speed * 0.5 : 0); // (a lobbed one aimed a little high)
            p.facing = p.vx >= 0 ? 1 : -1;
            // a thrown item stays whoever's item it was (it lands as theirs: world item rules), only its hits are his now
            if (def.item != null && p.itemOwner < 0) p.itemOwner = p.thrower;
            p.owner = h.port;               // his now: his hits, his credit; it never hits its owner
            p.hitPorts.Clear();
            p.heldBy = -1;
            p.returning = false;
            h.parryBlob = false; // (the blob goes with it)
            w.events.Add(new SimEvent { type = "parryRelease", port = h.port, x = p.x, y = p.y, dx = p.vx, dy = p.vy, id = p.id });
        }

        // A walker on the floor (ProjectileDef.wander: Rick's Mr. Meeseeks): about it at its own pace, turning round now and then
        // and at the floor's ends, hopping; a chaser (ProjectileDef.chase of them) with someone of the other side hanging on a
        // ledge or off the stage runs at them instead and leaps off the edge at them (off it goes: it falls past the blast zone).
        // In the air it carries on as it was. All from the sim's random stream (the same every replay).
        static void Wander(SimWorld w, StageDef stage, Projectile p, ProjectileDef d, Surface on)
        {
            if (on == null) return;
            double pace = d.wander * (0.6 + 0.8 * ((p.uid * 2654435761u) % 1000) / 1000.0);
            bool chaser = (p.uid * 40503u) % 1000 < d.chase * 1000;
            var prey = chaser ? Prey(w, p, stage) : null;
            if (prey != null)
            {
                int dir = prey.x > p.x ? 1 : -1;
                p.vx = dir * pace * 1.8;
                p.facing = dir;
                double edge = dir > 0 ? on.x2 : on.x1;
                // at the edge (or on a whim on the way): the flying leap off after them
                if (Math.Abs(edge - p.x) < 12 || w.rng.Next() < 0.015)
                {
                    p.vx = dir * pace * 2.6;
                    p.vy = d.hopVy * 1.5;
                    w.events.Add(new SimEvent { type = "meeseeksLeap", port = p.owner, x = p.x, y = p.y, id = p.id, dir = dir });
                }
                return;
            }
            if (Math.Abs(p.vx) < 0.05) p.vx = (w.rng.Next() < 0.5 ? -1 : 1) * pace;
            else if (w.rng.Next() < 0.015) p.vx = -p.vx;
            else p.vx = Math.Sign(p.vx) * pace;
            if (p.x + p.vx * 8 < on.x1 || p.x + p.vx * 8 > on.x2) p.vx = -p.vx; // (never off the end: back the other way)
            if (w.rng.Next() < d.wanderHop)
            {
                // a hop: only one that comes down on the floor (else the other way, else none)
                double vy = d.hopVy * (0.6 + 0.7 * w.rng.Next()), air = d.gravity > 0 ? 2 * vy / d.gravity : 0;
                bool lands(double vx) => p.x + vx * air > on.x1 + 4 && p.x + vx * air < on.x2 - 4;
                if (!lands(p.vx) && lands(-p.vx)) p.vx = -p.vx;
                if (lands(p.vx)) p.vy = vy;
            }
            p.facing = p.vx >= 0 ? 1 : -1;
        }

        // Who a chaser goes after: the nearest of the other side hanging on a ledge or off the stage (no floor under them).
        static Fighter Prey(SimWorld w, Projectile p, StageDef stage)
        {
            if (p.owner < 0 || p.owner >= w.fighters.Count) return null;
            var o = w.fighters[p.owner];
            Fighter best = null;
            double bd = double.MaxValue;
            foreach (var f in w.fighters)
            {
                if (f.team == o.team || !f.IsActive || f.state == FState.KO || f.state == FState.RESPAWN) continue;
                bool ledge = f.ledgeId >= 0 || f.state == FState.LEDGE_CATCH || f.state == FState.LEDGE_HANG;
                bool off = !f.grounded && !stage.surfaces.Exists(s => s.solid && f.x >= s.x1 && f.x <= s.x2);
                if (!ledge && !off) continue;
                double dd = Math.Abs(f.x - p.x) + Math.Abs(f.y - p.y);
                if (dd < bd) { bd = dd; best = f; }
            }
            return best;
        }

        public static void Step(SimWorld w, StageDef stage)
        {
            foreach (var p in w.projectiles)
            {
                var def = GameData.Character(p).projectiles[p.id];
                p.prevX = p.x;
                p.prevY = p.y;
                if (def.anchor) { if (!p.dead) w.AnchorStep(p, def, stage); continue; } // Scourge's, on its chain (Scourge.cs)
                if (p.heldBy >= 0) { Held(w, p, def); continue; } // caught in a water parry: round him, then back
                if (def.untilFrame > 0) // beside its owner while he's in the move that made it (Naruto's Rasengan clone)
                {
                    var o = p.owner >= 0 && p.owner < w.fighters.Count ? w.fighters[p.owner] : null;
                    p.age++;
                    if (o == null || !o.IsActive || o.moveInstance != p.ownerInst || o.move == null || o.stateFrame >= def.untilFrame || --p.life <= 0) { p.dead = true; continue; }
                    p.x = o.x + p.relX; p.y = o.y + p.relY;
                    if (p.age == 1) { p.prevX = p.x; p.prevY = p.y; }
                    continue;
                }
                if (def.latch != null)
                {
                    p.age++;
                    if (--p.life <= 0) { p.dead = true; if (def.fuse) Burst(w, p, def); continue; }
                    if (def.rehitEvery > 0 && p.age % def.rehitEvery == 0) p.hitPorts.Clear();
                    if (Latch(w, p, def) && p.age == 1) { p.prevX = p.x; p.prevY = p.y; }
                    continue;
                }
                if (def.homing > 0 && p.age >= 4) Home(w, p, def);
                else if (def.homeBound > 0 && p.target >= 0) HomeOn(w, p, def.homeBound); // (Bill's eye beam: only at the one he's Bound)
                if (p.runningBack) { RunBack(w, stage, p, def); continue; }
                if (def.sticks && p.landed) // stuck where it hit
                {
                    p.age++;
                    if (--p.life <= 0) { p.dead = true; if (def.fuse) Burst(w, p, def); }
                    continue;
                }
                // a trap that keeps hurting (Jonesy's spikes, his zapper): the same fighter again every rehitEvery frames
                if (def.rehitEvery > 0 && p.age > 0 && p.age % def.rehitEvery == 0) p.hitPorts.Clear();
                if (def.pad > 0) Bounce(w, p, def);
                if (def.trigger >= 0) Spring(w, p, def);
                // Baymax's rocket fist: steered by its owner's stick while he holds the move that fired it; once he's out
                // of that move (hit, or it ended) it comes home
                if (def.steer > 0 && !p.returning && p.owner >= 0 && p.owner < w.fighters.Count) Steer(w, p, def); // (one that only comes back when it hits: Iron Man's gauntlet, out and back on its own)
                // A boomerang (Perry's hat): from returnAt it turns and flies back to its thrower, who catches it.
                int turnAt = p.turnAt > 0 ? p.turnAt : def.returnAt; // (one that hit someone may turn back sooner: Echo's disc)
                if (((def.returnAt > 0 && p.age >= turnAt && p.itemOwner < 0) || p.returning) && p.owner >= 0 && p.owner < w.fighters.Count) // (thrown by someone else as an item: straight on)
                {
                    var o = w.fighters[p.owner];
                    double tx = o.x, ty = o.y + GameData.Character(o).height * 0.55;
                    double dx = tx - p.x, dy = ty - p.y, dd = SimMath.Hypot(dx, dy);
                    if (p.age == turnAt && !def.returnOnHit) p.hitPorts.Clear(); // it can hit them again on the way back (the hat; not the fist)
                    // a hat that can be left lying (Pops', like K. Rool's crown) turns back once, toward where he was, and flies on in a
                    // straight line: caught only if he's still in its way (within his body's width), else it flies past and drops
                    bool crown = def.item != null && !p.returning;
                    double reach = def.returnSpeed + def.r + (crown ? GameData.Character(o).ecbW * 0.5 : 0);
                    if (o.IsActive && dd <= reach)
                    {
                        p.dead = true;
                        p.caught = true;
                        if (def.healOwner > 0) // the turret's heal shot reaching him
                        {
                            o.percent = Math.Max(0, o.percent - def.healOwner);
                            w.events.Add(new SimEvent { type = "heal", port = o.port, x = tx, y = ty, dmg = def.healOwner });
                        }
                        w.events.Add(new SimEvent { type = "catch", port = p.owner, x = tx, y = ty, id = p.id });
                        continue;
                    }
                    if (!o.IsActive && !crown) { p.dead = true; continue; }
                    if (crown && p.age > def.returnAt) { if (System.Math.Abs(p.vx) > 0.01) p.facing = p.vx > 0 ? 1 : -1; }
                    else
                    {
                        p.vx = dx / dd * def.returnSpeed;
                        p.vy = dy / dd * def.returnSpeed;
                    }
                    if (System.Math.Abs(p.vx) > 0.01) p.facing = p.vx > 0 ? 1 : -1;
                }
                // Freddy's box: drops onto the floor and stays put (off the stage: gone); fused, it goes off
                // when its time is up.
                if (def.sits)
                {
                    double py = p.y;
                    p.vy -= def.gravity;
                    p.x += p.vx;
                    p.y += p.vy;
                    p.age++;
                    p.life--;
                    if (def.mine && def.armAfter > 0 && p.age == def.armAfter) // ready: it pops its head up out of the dirt
                        w.events.Add(new SimEvent { type = "mineArmed", port = p.owner, x = p.x, y = p.y, id = p.id });
                    bool floor = false;
                    Surface onFloor = null;
                    foreach (var s in stage.surfaces)
                        if (p.vy <= 0 && p.x >= s.x1 && p.x <= s.x2 && py >= s.YAt(p.x) && p.y <= s.YAt(p.x)) // (a ramp: its height here)
                        {
                            p.y = s.YAt(p.x);
                            p.vy = 0;
                            onFloor = s;
                            if (!p.landed && def.dome > 0) w.events.Add(new SimEvent { type = "domeLand", port = p.owner, x = p.x, y = p.y, r = def.dome, id = p.id });
                            p.landed = true;
                            floor = true;
                            // Mr. Monopoly's tokens hop on along the floor, space by space, then they're gone
                            if (def.hops > 0)
                            {
                                if (p.bounced < def.hops)
                                {
                                    p.bounced++;
                                    p.vy = def.hopVy;
                                    w.events.Add(new SimEvent { type = "tokenHop", port = p.owner, x = p.x, y = p.y, id = p.id });
                                }
                                else
                                {
                                    p.dead = true;
                                    w.events.Add(new SimEvent { type = "tokenDone", port = p.owner, x = p.x, y = p.y, id = p.id });
                                }
                                break;
                            }
                            if (!def.rolls) p.vx = 0; // the four-wheeler drives on along the floor (off the end: it falls)
                            // Crazy Dave's squash: comes crashing down and bursts where it lands
                            if (def.landBurst)
                            {
                                p.dead = true;
                                w.events.Add(new SimEvent { type = "landBurst", port = p.owner, x = p.x, y = p.y, id = p.id });
                                Burst(w, p, def, p.y);
                                break;
                            }
                            // WALL-E's trash cube: where it lands it stays as a solid block for a while
                            if (def.block != null)
                            {
                                p.dead = true;
                                w.SpawnBlockAt(p.owner, p.x, s.y, def.block.w, def.block.h, def.block.life, def.visual);
                            }
                            break;
                        }
                    if (def.round && !p.dead) // into a wall: it breaks there
                    {
                        double r = def.r * p.big;
                        if (p.vx != 0 && SimWorld.SolidAt(stage, p.x + SimMath.Sign(p.vx) * r, p.y + r)) { p.dead = true; Burst(w, p, def, p.y); continue; }
                    }
                    if (def.wander > 0 && !p.dead) Wander(w, stage, p, def, onFloor); // (Rick's Mr. Meeseeks)
                    if (def.turret != null && p.landed && !p.dead) Turret(w, p, def);
                    // rolling to a stop on the floor (Ralph's kart): stopped, it lies there as its item (RemoveDead)
                    if (def.friction > 0 && floor && !p.dead)
                    {
                        p.vx = SimMath.Approach(p.vx, 0, def.friction);
                        if (Math.Abs(p.vx) < 0.05 && def.item != null) p.dead = true;
                    }
                    if (p.y < stage.blast.bottom) p.dead = true;
                    else if (p.life <= 0)
                    {
                        p.dead = true;
                        if (def.fuse) Burst(w, p, def);
                    }
                    continue;
                }
                double vyWas = p.vy;
                p.vy -= def.gravity;
                p.vx += def.accelX * p.facing; // the roundabout: slowing, then back the other way
                if (def.nudge != 0 && p.owner >= 0 && p.owner < w.fighters.Count) p.vx += w.fighters[p.owner].input.lx * def.nudge;
                if (def.wave != 0) p.vy = def.vy + def.wave * SimMath.Cos(p.age * def.waveRate); // a flutter, the same path every time
                p.x += p.vx;
                p.y += p.vy;
                p.age++;
                p.life--;
                // the lobber: done bouncing, it's gone at the top of its next arc
                if (def.vanishAtPeak && p.bounced >= def.bounces && vyWas > 0 && p.vy <= 0)
                {
                    p.dead = true;
                    w.events.Add(new SimEvent { type = "burst", port = p.owner, x = p.x, y = p.y, r = def.r, id = p.id });
                    continue;
                }
                if (p.life <= 0)
                {
                    p.dead = true;
                    if (def.fuse) Burst(w, p, def);
                }
                if (def.rope && p.owner >= 0 && p.owner < w.fighters.Count)
                {
                    var o = w.fighters[p.owner];
                    o.ropeOn = true;
                    o.tetherX = p.x;
                    o.tetherY = p.y;
                }
                // Spills (Peter's beer mug): breaks on the first floor it falls onto, leaving a puddle.
                if (def.puddle != null && p.vy < 0)
                {
                    foreach (var s in stage.surfaces)
                    {
                        if (p.x < s.x1 || p.x > s.x2 || p.prevY < s.y || p.y > s.y) continue;
                        p.dead = true;
                        w.events.Add(new SimEvent { type = "spill", port = p.owner, x = p.x, y = s.y, id = def.puddle.kind });
                        w.SpawnPuddle(p.owner, p.x, s.y, def.puddle);
                        Burst(w, p, def, s.y); // (Jack's jar of dirt: the dust cloud too)
                        break;
                    }
                    if (p.dead) continue;
                }
                if (def.sticks)
                {
                    foreach (var s in stage.surfaces)
                        if (p.vy <= 0 && p.x >= s.x1 && p.x <= s.x2 && p.prevY >= s.YAt(p.x) && p.y <= s.YAt(p.x)) { p.y = s.YAt(p.x); p.landed = true; break; }
                    if (!p.landed)
                        foreach (var s in stage.solids)
                            if (p.x > s.x1 && p.x < s.x2 && p.y > s.y1 && p.y < s.y2)
                            {
                                // (nx, ny: the way out of what it's on)
                                if (p.prevX <= s.x1) { p.x = s.x1; p.nx = -1; } else if (p.prevX >= s.x2) { p.x = s.x2; p.nx = 1; } else if (p.prevY <= s.y1) { p.y = s.y1; p.ny = -1; } else { p.y = s.y2; p.ny = 1; }
                                p.landed = true;
                                break;
                            }
                    if (p.landed)
                    {
                        p.vx = p.vy = 0;
                        w.events.Add(new SimEvent { type = "chargeStuck", port = p.owner, x = p.x, y = p.y, id = p.id });
                    }
                    continue;
                }
                if (def.pierce) continue; // a blast sits where it is
                if (def.returnOnHit) // the rocket fist turns back off the stage (and flies home through it)
                {
                    if (!p.returning)
                        foreach (var s in stage.solids)
                            if (p.x > s.x1 && p.x < s.x2 && p.y > s.y1 && p.y < s.y2)
                            {
                                p.returning = true;
                                p.x = p.prevX;
                                p.y = p.prevY;
                                w.events.Add(new SimEvent { type = "projectileHitWall", x = p.x, y = p.y, port = p.owner });
                                break;
                            }
                    continue;
                }
                foreach (var s in stage.solids)
                {
                    if (p.x > s.x1 && p.x < s.x2 && p.y > s.y1 && p.y < s.y2)
                    {
                        // a bouncy one (WALL-E's cube) comes down on the floor and bounces up again, a few times
                        if (p.bounced < def.bounces && p.prevY >= s.y2 && p.vy < 0 && p.big >= def.chipLeast)
                        {
                            p.bounced++;
                            if (def.chip > 0) { p.big *= def.chip; p.power *= def.chip; }
                            p.y = s.y2 + 0.1;
                            p.vy = -p.vy * def.bounceK;
                            p.vx *= 0.8;
                            // (a projectile's bounce: id set and dx its way along, so the view tells it from a fighter bouncing)
                            w.events.Add(new SimEvent { type = "bounce", port = p.owner, x = p.x, y = s.y2, id = p.id, dx = p.vx });
                            // the puffle: done bouncing, it hops back home, weaker now
                            if (def.runBack > 0 && p.bounced >= def.bounces)
                            {
                                p.runningBack = true;
                                p.power *= def.afterBounce;
                                p.vy = 1.6;
                                p.hitPorts.Clear();
                            }
                            break;
                        }
                        p.dead = true;
                        w.events.Add(new SimEvent { type = "projectileHitWall", x = p.x, y = p.y, port = p.owner });
                        if (def.explode > 0) w.events.Add(new SimEvent { type = "explode", port = p.owner, x = p.x, y = p.y, r = def.explode, id = p.id });
                        // hit the floor from above: the blast goes off on top of it
                        Burst(w, p, def, p.prevY >= s.y2 ? s.y2 + 0.5 : p.y);
                        break;
                    }
                }
            }
            DomeBlock(w);
            Fragile(w);
            ShotOff(w);
            RemoveDead(w);
            FlushBursts(w);
        }
    }
}
