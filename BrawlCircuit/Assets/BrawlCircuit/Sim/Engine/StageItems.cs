// The items of GAME RULES: ITEMS (WorldConfig.items: 0 none, 1 a few, 2 many). Every so often one comes down onto the stage under a
// little parachute, the same for everyone, and lies there a while.
//   Touched, these do their thing at once:
//     snack   heals          cell    fills a bar of the Surge Meter
//     boots   faster for a while      bolt    fills the whole meter (rare)
//   Attack beside one of these picks it up; Attack throws it the way the stick points, Grab puts it down:
//     chair   a folding chair: hits hard, comes to bits on its third throw
//     boom    a boom box: goes off on whatever it meets, and doesn't care who is near
// A throw plays the fighter's own forward throw (ground) or forward air (air) with nothing in it but the letting go: MoveDefs of
// this file's own, the same for everybody (Throwing).
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public class StageItemDef
    {
        public string id, name;
        public int often;          // how often it's the one, against the others
        public bool carried, meter; // carried: picked up and thrown; meter: only in matches with the Surge Meter
        public double r = 5;       // its size
    }

    // One of them in the match.
    public class StageItem
    {
        public int uid, kind;      // kind: its place in StageItems.All
        public int holder = -1;    // who carries it
        public int thrower = -1;   // who threw it (while it flies, and whose hit it is)
        public int life, throws, hit; // life: ticks until it's gone; hit: a bit for everyone this throw has hit
        public double x, y, vx, vy;   // y: its foot
        public bool chute, flying, grounded;
        public StageItem Clone() => (StageItem)MemberwiseClone();
    }

    public static class StageItems
    {
        public static readonly StageItemDef[] All =
        {
            new StageItemDef { id = "snack", name = "SNACK", often = 24 },
            new StageItemDef { id = "cell", name = "SURGE CELL", often = 22, meter = true },
            new StageItemDef { id = "boots", name = "TURBO BOOTS", often = 16 },
            new StageItemDef { id = "chair", name = "FOLDING CHAIR", often = 22, carried = true, r = 6 },
            new StageItemDef { id = "boom", name = "BOOM BOX", often = 18, carried = true, r = 6 },
            new StageItemDef { id = "bolt", name = "GOLDEN BOLT", often = 4, meter = true },
        };

        public const int LifeTicks = 60 * 14, ChairThrows = 3, RushTicks = 60 * 8;
        public const double Heal = 30, RushSpeed = 1.35, Fall = 0.75, From = 120, Blast = 30, Reach = 9;

        public static double Speed(Fighter f) => (f.rush > 0 ? RushSpeed : 1) * SimWorld.Swift(f); // (and Finn in his own puddles)

        // The throw itself: "itemThrow" standing, "itemThrowAir" off the ground (CharacterDef.Move answers with these for everyone).
        public static readonly MoveDef Throwing = MoveDef.From("itemThrow", Json.Parse(
            "{\"kind\":\"ground\",\"total\":24,\"anim\":\"fthrow\",\"animAt\":7,\"events\":[{\"f\":7,\"t\":\"itemAway\"}],\"hitboxes\":[]}"));
        public static readonly MoveDef ThrowingAir = MoveDef.From("itemThrowAir", Json.Parse(
            "{\"kind\":\"air\",\"total\":26,\"anim\":\"fair\",\"animAt\":7,\"landingLag\":6,\"autoCancel\":[1,14],\"events\":[{\"f\":7,\"t\":\"itemAway\"}],\"hitboxes\":[]}"));

        public static MoveDef Move(string id) => id == "itemThrow" ? Throwing : id == "itemThrowAir" ? ThrowingAir : null;
    }

    public partial class SimWorld
    {
        public int itemRate;                                    // WorldConfig.items
        public int itemClock;                                   // ticks to the next one
        public List<StageItem> stageItems = new List<StageItem>();
        const int MostItems = 3;

        public StageItem Carried(Fighter f) => f.carry < 0 ? null : stageItems.Find(i => i.uid == f.carry);

        void NextItem(bool first) =>
            itemClock = itemRate >= 2 ? (first ? 240 : 300) + (int)(rng.Next() * 240) : (first ? 480 : 720) + (int)(rng.Next() * 480);

        // One comes down over the stage: `kind` that one (the lessons, the checks, the pictures), else any.
        public StageItem DropStageItem(int kind = -1, double? at = null)
        {
            var all = StageItems.All;
            if (kind < 0)
            {
                int sum = 0;
                foreach (var d in all) if (surge || !d.meter) sum += d.often;
                double pick = rng.Next() * sum;
                for (kind = 0; kind < all.Length - 1; kind++)
                {
                    if (all[kind].meter && !surge) continue;
                    if ((pick -= all[kind].often) < 0) break;
                }
                if (all[kind].meter && !surge) kind = 0;
            }
            var (x1, x2, top) = SolidFloor();
            double room = (x2 - x1) * 0.42;
            var it = new StageItem
            {
                uid = nextUid++, kind = kind, chute = true, life = StageItems.LifeTicks,
                x = at ?? (x1 + x2) / 2 + (rng.Next() * 2 - 1) * room, y = Math.Min(top + StageItems.From, Stage.camera.top),
            };
            stageItems.Add(it);
            events.Add(new SimEvent { type = "itemFall", x = it.x, y = it.y, id = all[kind].id });
            return it;
        }

        void TickStageItems()
        {
            foreach (var f in fighters) if (f.rush > 0) f.rush--;
            if (itemRate > 0)
            {
                if (itemClock == 0) NextItem(true);
                else if (--itemClock == 0)
                {
                    NextItem(false);
                    if (stageItems.FindAll(i => i.holder < 0).Count < MostItems) DropStageItem();
                }
            }
            var stage = Stage;
            for (int n = stageItems.Count - 1; n >= 0; n--)
            {
                if (n >= stageItems.Count) continue; // (one went off and took others with it)
                var it = stageItems[n];
                var def = StageItems.All[it.kind];
                if (it.holder >= 0)
                {
                    var h = fighters[it.holder];
                    var hd = GameData.Character(h);
                    it.x = h.x + h.facing * hd.ecbW * 0.6;
                    it.y = h.y + hd.height * 0.4;
                    if (h.IsActive && h.carry == it.uid && !Shaken(h)) continue;
                    h.carry = -1;
                    it.holder = -1;
                    it.vx = h.vx * 0.3;
                    it.vy = 1.4;
                    it.grounded = false;
                }
                if (!it.flying && --it.life <= 0)
                {
                    stageItems.RemoveAt(n);
                    events.Add(new SimEvent { type = "itemFade", x = it.x, y = it.y + def.r, id = def.id });
                    continue;
                }
                if (it.grounded && !OnSurface(stage, it.x, it.y)) it.grounded = false; // (what it lay on went)
                if (!it.grounded)
                {
                    double px = it.x, py = it.y;
                    if (it.chute) it.vy = -StageItems.Fall;
                    else
                    {
                        it.vy = Math.Max(it.vy - (it.flying ? 0.075 : 0.14), -4.5);
                        if (!it.flying) it.vx *= 0.97;
                    }
                    it.x += it.vx;
                    it.y += it.vy;
                    if (it.flying && Strike(it, def)) continue;
                    bool met = false;
                    foreach (var s in stage.surfaces)
                    {
                        if (it.x < s.x1 || it.x > s.x2 || py < s.y || it.y > s.y || it.vy > 0) continue;
                        it.y = s.y;
                        met = true;
                        break;
                    }
                    if (!met && it.flying) // into the side of the stage
                        foreach (var s in stage.solids)
                            if (it.x > s.x1 && it.x < s.x2 && it.y + def.r < s.y2 && it.y + def.r > s.y1) { it.x = px; it.vx *= -0.3; met = true; break; }
                    if (met)
                    {
                        if (it.flying && def.id == "boom") { GoOff(it); continue; }
                        if (it.flying && it.y < py) events.Add(new SimEvent { type = "itemLand", x = it.x, y = it.y, id = def.id });
                        else if (it.chute) events.Add(new SimEvent { type = "itemDown", x = it.x, y = it.y, id = def.id });
                        if (it.flying && Worn(it)) continue;
                        it.grounded = OnSurface(stage, it.x, it.y);
                        it.flying = it.chute = false;
                        it.thrower = -1;
                        if (it.grounded) it.vx = it.vy = 0;
                    }
                    var b = stage.blast;
                    if (it.x < b.left || it.x > b.right || it.y < b.bottom) { stageItems.Remove(it); continue; }
                }
                if (def.carried || it.flying) continue;
                foreach (var f in fighters)
                    if (Beside(f, it, 0) && f.state != FState.HITSTUN && f.state != FState.RESPAWN) { Use(f, it, def); break; }
            }
        }

        // Knocked out of what they were doing: they let go of what they carry.
        static bool Shaken(Fighter f) => f.state == FState.HITSTUN || f.state == FState.TUMBLE || f.state == FState.THROWN || f.state == FState.GRABBED || f.state == FState.FROZEN
            || f.state == FState.KO || f.state == FState.RESPAWN || f.state == FState.DIZZY;

        static bool Beside(Fighter f, StageItem it, double reach)
        {
            if (!f.IsActive || f.state == FState.KO) return false;
            var d = GameData.Character(f);
            double r = StageItems.All[it.kind].r;
            return Math.Abs(f.x - it.x) <= d.ecbW / 2 + r + reach && it.y <= f.y + d.ecbH + reach * 0.5 && it.y + 2 * r >= f.y - reach * 0.5;
        }

        void Use(Fighter f, StageItem it, StageItemDef def)
        {
            switch (def.id)
            {
                case "snack":
                    if (f.hpMax > 0) return; // (a boss leaves it be)
                    f.percent = f.statPercent = Math.Max(0, f.percent - StageItems.Heal);
                    break;
                case "boots": f.rush = StageItems.RushTicks; break;
                default:
                {
                    var o = SurgeOwner(f);
                    if (o.surge >= 100 - 1e-6) return; // (full: left for someone who can use it)
                    int before = SurgeBars(f);
                    o.surge = def.id == "bolt" ? 100 : Math.Min(100, o.surge + SurgeBar);
                    double y = f.y + GameData.Character(f).height * 0.5;
                    if (o.surge >= 100 - 1e-6)
                    {
                        o.surge = 100;
                        o.surgeFull = 0;
                        events.Add(new SimEvent { type = "surgeReady", port = o.port, x = f.x, y = y });
                    }
                    else if (SurgeBars(f) > before) events.Add(new SimEvent { type = "surgeBar", port = o.port, x = f.x, y = y, dx = SurgeBars(f) });
                    break;
                }
            }
            stageItems.Remove(it);
            events.Add(new SimEvent { type = "itemGet", port = f.port, x = it.x, y = it.y + def.r, id = def.id });
        }

        // Attack beside something to carry: it's theirs. False: nothing here (the attack is an attack).
        public bool TakeStageItem(Fighter f)
        {
            if (stageItems.Count == 0 || f.carry >= 0 || f.heldItem >= 0 || !f.Buffered(BI.Attack)) return false;
            StageItem best = null;
            foreach (var it in stageItems)
                if (StageItems.All[it.kind].carried && it.holder < 0 && !it.flying && Beside(f, it, StageItems.Reach)
                    && (best == null || Math.Abs(it.x - f.x) < Math.Abs(best.x - f.x))) best = it;
            if (best == null) return false;
            f.Consume(BI.Attack);
            best.holder = f.port;
            best.chute = best.grounded = false;
            best.life = Math.Max(best.life, 60 * 8);
            f.carry = best.uid;
            events.Add(new SimEvent { type = "itemTake", port = f.port, x = best.x, y = best.y, id = StageItems.All[best.kind].id });
            return true;
        }

        // Carrying one: Attack throws it, Grab puts it down. True: that's what the press was for.
        public bool CarryActions(Fighter f)
        {
            if (f.carry < 0) return false;
            var it = Carried(f);
            if (it == null) { f.carry = -1; return false; }
            if (f.Consume(BI.Grab))
            {
                f.carry = -1;
                it.holder = -1;
                it.vx = f.facing * 0.6;
                it.vy = 0.8;
                return true;
            }
            if (!f.Consume(BI.Attack)) return false;
            if (f.grounded && Math.Abs(f.input.lx) >= Mech.STICK_TILT) f.facing = SimMath.Sign(f.input.lx);
            f.EnterState(f.grounded ? FState.ATTACK : FState.AIR_ATTACK, f.grounded ? "itemThrow" : "itemThrowAir");
            return true;
        }

        // The throw lets go ("itemAway"): the way the stick points, else forward.
        public void ThrowStageItem(Fighter f)
        {
            var it = Carried(f);
            f.carry = -1;
            if (it == null) return;
            var d = GameData.Character(f);
            double lx = f.input.lx, ly = f.input.ly;
            bool up = ly > 0.55 && ly > Math.Abs(lx), down = !f.grounded && ly < -0.55 && -ly > Math.Abs(lx);
            it.holder = -1;
            it.thrower = f.port;
            it.flying = true;
            it.grounded = it.chute = false;
            it.hit = 1 << f.port;
            it.throws++;
            it.x = f.x + (up || down ? 0 : f.facing * d.ecbW * 0.5);
            it.y = f.y + d.height * (up ? 0.9 : down ? 0 : 0.3);
            it.vx = up || down ? f.vx * 0.3 : (!f.grounded && lx * f.facing < -0.4 ? -f.facing : f.facing) * 4.4;
            it.vy = up ? 4.6 : down ? -4 : 0.55;
            events.Add(new SimEvent { type = "itemThrown", port = f.port, x = it.x, y = it.y, id = StageItems.All[it.kind].id, dir = it.vx < 0 ? -1 : 1 });
        }

        // A thrown one meeting someone. True: it's gone.
        bool Strike(StageItem it, StageItemDef def)
        {
            var by = fighters[it.thrower];
            foreach (var v in fighters)
            {
                if ((it.hit & (1 << v.port)) != 0 || !v.IsActive || v.team == by.team || v.player == by.player) continue;
                var vd = GameData.Character(v);
                if (Math.Abs(v.x - it.x) > vd.ecbW / 2 + def.r || it.y > v.y + vd.height || it.y + 2 * def.r < v.y) continue;
                it.hit |= 1 << v.port;
                if (def.id == "boom") { GoOff(it); return true; }
                int dir = it.vx > 0 ? 1 : it.vx < 0 ? -1 : by.facing;
                if (!Combat.ItemHit(this, by, v, def.id, 11, 46, 74, 42, dir)) continue;
                it.vx *= -0.22; // (off them, and down)
                it.vy = 1.6;
                it.flying = false;
                it.thrower = -1;
                return Worn(it);
            }
            return false;
        }

        // Thrown once too often: to bits.
        bool Worn(StageItem it)
        {
            if (it.throws < StageItems.ChairThrows) return false;
            stageItems.Remove(it);
            events.Add(new SimEvent { type = "itemBits", x = it.x, y = it.y + StageItems.All[it.kind].r, id = StageItems.All[it.kind].id });
            return true;
        }

        // The boom box goes off: everyone near it is hit, whoever threw it too.
        void GoOff(StageItem it)
        {
            stageItems.Remove(it);
            double cy = it.y + StageItems.All[it.kind].r;
            var by = it.thrower >= 0 ? fighters[it.thrower] : null;
            events.Add(new SimEvent { type = "itemBoom", port = it.thrower, x = it.x, y = cy, r = StageItems.Blast, id = "boom" });
            foreach (var v in fighters)
            {
                if (!v.IsActive || v.state == FState.KO || (by != null && v != by && v.team == by.team)) continue;
                var vd = GameData.Character(v);
                double dx = Math.Max(0, Math.Abs(v.x - it.x) - vd.ecbW / 2), dy = Math.Max(0, Math.Abs(v.y + vd.height / 2 - cy) - vd.height / 2);
                if (dx * dx + dy * dy > StageItems.Blast * StageItems.Blast) continue;
                Combat.ItemHit(this, by, v, "boom", v == by ? 9 : 17, 52, 84, 58, v.x >= it.x ? 1 : -1);
            }
        }
    }

    public static partial class Combat
    {
        // An item hitting v: false if it passes them by (dodging, just back, held in something). A shield stops it.
        public static bool ItemHit(SimWorld w, Fighter by, Fighter v, string id, double dmg, double bkb, double kbg, double angle, int dir)
        {
            if (IsIntangible(v) || v.state == FState.RESPAWN || v.state == FState.THROWN || v.state == FState.GRABBED || v.state == FState.FROZEN) return false;
            var vdef = GameData.Character(v);
            double cy = v.y + vdef.height * 0.5;
            if (IsShielding(v) || IsParrying(v))
            {
                if (!IsParrying(v)) v.shieldHP = Math.Max(1, v.shieldHP - dmg);
                w.events.Add(new SimEvent { type = "hazardBlock", port = v.port, x = v.x, y = cy, id = id });
                return true;
            }
            bool wasGrounded = v.grounded;
            v.percent = Math.Min(999, v.percent + dmg);
            v.stats.damageTaken += dmg;
            if (by != null && by != v) by.stats.damageDealt += dmg;
            v.hypnoTimer = 0;
            v.pinned = false;
            v.passedOut = false;
            int hl = HitlagFrames(dmg, 1);
            if (v.armorFrames > 0) { v.hitlag = hl; return true; }
            double ang = dir > 0 ? angle : 180 - angle, kb = ComputeKnockback(0, bkb, kbg, v.percent, dmg, vdef.weight) * w.launchRate;
            StartLaunch(w, v, by != null && by != v ? by.port : v.lastHitBy, new PendingLaunch { kb = kb, angle = ang }, hl);
            w.events.Add(new SimEvent { type = "itemHit", port = v.port, attacker = by?.port ?? -1, x = v.x, y = cy, dmg = dmg, kb = kb, angle = ang, hitlag = hl, id = id, dir = dir, grounded = wasGrounded });
            return true;
        }
    }
}
