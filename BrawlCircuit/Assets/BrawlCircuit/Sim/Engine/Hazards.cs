// The stages' hazards (GAME RULES: HAZARDS): every so often a stage does something of its own to whoever is in the way. Each is in
// its stage's JSON ("hazard"), always announced first (warn ticks), and always hits everyone alike. Four kinds:
//   cross   something runs across the stage from one side to the other (a drone, a buggy)
//   wave    the same, but it carries along whoever it touches more than it hurts
//   column  a tall column stands up at a place on the deck for a moment (steam, a firework, a test laser)
//   drop    something falls on a place on the deck and bursts there (a crate)
// A hit from one belongs to nobody: whoever hit the fighter last still gets the knockout.
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public class HazardDef
    {
        public string kind = "column", art, name;
        public double w = 14, h = 20, y;         // its size, and how high its foot is over the deck
        public double speed = 3;                 // cross / wave / drop: units a tick
        public double dmg = 8, bkb = 40, kbg = 70, angle = 70;
        public int every = 1200, first = 600;    // ticks between two, and before the first
        public int warn = 75, live = 40;         // ticks announced, ticks a column stands
        public int count = 1, gap = 24;          // how many each time, ticks apart
        public double burst;                     // drop: how far its burst reaches

        public static HazardDef Parse(object o)
        {
            if (o == null) return null;
            var d = new HazardDef { kind = Json.Str(o, "kind") ?? "column", art = Json.Str(o, "art"), name = Json.Str(o, "name") };
            d.w = Json.Num(o, "w", d.w); d.h = Json.Num(o, "h", d.h); d.y = Json.Num(o, "y", 0);
            d.speed = Json.Num(o, "speed", d.speed);
            d.dmg = Json.Num(o, "dmg", d.dmg); d.bkb = Json.Num(o, "bkb", d.bkb); d.kbg = Json.Num(o, "kbg", d.kbg); d.angle = Json.Num(o, "angle", d.angle);
            d.every = (int)Json.Num(o, "every", d.every); d.first = (int)Json.Num(o, "first", d.first);
            d.warn = (int)Json.Num(o, "warn", d.warn); d.live = (int)Json.Num(o, "live", d.live);
            d.count = (int)Json.Num(o, "count", d.count); d.gap = (int)Json.Num(o, "gap", d.gap);
            d.burst = Json.Num(o, "burst", 0);
            return d;
        }
    }

    // One of them under way.
    public class HazardRun
    {
        public int uid, age, dir = 1, hit; // hit: a bit for every fighter it has already hit
        public double x, y;                // the middle of its foot
        public int burstAge = -1;          // drop: ticks since it landed
        public HazardRun Clone() => (HazardRun)MemberwiseClone();
    }

    public partial class SimWorld
    {
        public bool hazards;                                        // WorldConfig.hazards
        public int hazardClock;
        public List<HazardRun> hazardRuns = new List<HazardRun>();
        const int BurstTicks = 10;
        const double DropFrom = 150;

        // Where a hazard's box is and whether it hurts now.
        public static bool HazardBox(HazardDef d, HazardRun r, out double x1, out double y1, out double x2, out double y2)
        {
            double half = d.w / 2;
            (x1, y1, x2, y2) = (r.x - half, r.y, r.x + half, r.y + d.h);
            if (r.age < d.warn) return false;
            if (d.kind == "column") return r.age < d.warn + d.live;
            if (d.kind == "drop" && r.burstAge >= 0) { x1 = r.x - d.burst; x2 = r.x + d.burst; y2 = r.y + d.burst; return r.burstAge < BurstTicks; }
            return true;
        }

        void TickHazards()
        {
            var g = Stage;
            var d = hazards ? g.hazard : null;
            if (d == null) return;
            var deck = g.solids[0];
            double mid = (deck.x1 + deck.x2) / 2, reach = (deck.x2 - deck.x1) / 2;
            hazardClock++;
            int into = (hazardClock - d.first) % d.every;
            if (hazardClock >= d.first && into % d.gap == 0 && into / d.gap < d.count)
            {
                int k = into / d.gap;
                var r = new HazardRun { uid = nextUid++, y = deck.y2 + d.y, dir = rng.Next() < 0.5 ? -1 : 1 };
                if (d.kind == "cross" || d.kind == "wave") r.x = r.dir > 0 ? g.camera.left - d.w : g.camera.right + d.w;
                else
                {
                    // spread over the deck: each of the group in a stretch of its own
                    double room = Math.Max(0, reach - d.w / 2 - 4), part = 2 * room / d.count;
                    r.x = mid - room + part * (k + rng.Next());
                    if (d.kind == "drop") r.y = deck.y2 + DropFrom;
                }
                hazardRuns.Add(r);
                events.Add(new SimEvent { type = "hazardWarn", x = r.x, y = deck.y2 + d.y, id = d.art, dir = r.dir, port = -1 });
            }

            for (int i = hazardRuns.Count - 1; i >= 0; i--)
            {
                var r = hazardRuns[i];
                r.age++;
                if (r.age == d.warn) events.Add(new SimEvent { type = "hazardGo", x = r.x, y = r.y, id = d.art, dir = r.dir, port = -1 });
                bool gone = false;
                if (r.age >= d.warn)
                {
                    if (d.kind == "cross" || d.kind == "wave")
                    {
                        r.x += r.dir * d.speed;
                        gone = r.dir > 0 ? r.x > g.camera.right + d.w * 2 : r.x < g.camera.left - d.w * 2;
                    }
                    else if (d.kind == "column") gone = r.age > d.warn + d.live + 30; // (its last wisps: the view's)
                    else if (r.burstAge >= 0) gone = ++r.burstAge > 30;
                    else if ((r.y -= d.speed) <= deck.y2)
                    {
                        r.y = deck.y2;
                        r.burstAge = 0;
                        events.Add(new SimEvent { type = "hazardLand", x = r.x, y = r.y, id = d.art, port = -1 });
                    }
                }
                if (gone) { hazardRuns.RemoveAt(i); continue; }
                if (!HazardBox(d, r, out double x1, out double y1, out double x2, out double y2)) continue;
                foreach (var f in fighters)
                {
                    if ((r.hit & (1 << f.port)) != 0 || !f.IsActive) continue;
                    var def = GameData.Character(f.charId);
                    if (f.x + def.ecbW / 2 < x1 || f.x - def.ecbW / 2 > x2 || f.y + def.ecbH < y1 || f.y > y2) continue;
                    if (Combat.HazardHit(this, f, d, r)) r.hit |= 1 << f.port;
                }
            }
        }
    }

    public static partial class Combat
    {
        // A stage hazard catching v: false if it passes them by (dodging, just back, held in something). A shield stops it.
        public static bool HazardHit(SimWorld w, Fighter v, HazardDef d, HazardRun r)
        {
            if (IsIntangible(v) || v.state == FState.RESPAWN || v.state == FState.THROWN || v.state == FState.GRABBED || v.state == FState.FROZEN) return false;
            var vdef = GameData.Character(v.charId);
            double cy = v.y + vdef.height * 0.5;
            if (IsShielding(v) || IsParrying(v))
            {
                if (!IsParrying(v)) v.shieldHP = Math.Max(1, v.shieldHP - d.dmg); // (a hazard never breaks one by itself)
                w.events.Add(new SimEvent { type = "hazardBlock", port = v.port, x = v.x, y = cy, id = d.art });
                return true;
            }
            bool wasGrounded = v.grounded;
            v.percent = Math.Min(999, v.percent + d.dmg);
            v.stats.damageTaken += d.dmg;
            v.hypnoTimer = 0;
            v.pinned = false;
            v.passedOut = false;
            // away from it: the way it is going, or out from the middle of it
            int dir = d.kind == "cross" || d.kind == "wave" ? r.dir : v.x > r.x ? 1 : v.x < r.x ? -1 : -v.facing;
            double ang = dir > 0 ? d.angle : 180 - d.angle;
            double kb = ComputeKnockback(0, d.bkb, d.kbg, v.percent, d.dmg, vdef.weight) * w.launchRate;
            if (v.armorFrames > 0) { v.hitlag = HitlagFrames(d.dmg, 1); return true; }
            int by = v.lastHitBy, hl = HitlagFrames(d.dmg, 1);
            StartLaunch(w, v, by, new PendingLaunch { kb = kb, angle = ang }, hl);
            w.events.Add(new SimEvent { type = "hazardHit", port = v.port, x = v.x, y = cy, dmg = d.dmg, kb = kb, angle = ang, hitlag = hl, id = d.art, dir = dir, grounded = wasGrounded });
            return true;
        }
    }
}
