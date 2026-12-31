// =============================================================================
// Combat.cs - hitboxes vs hurtboxes, clanks, shields, parries, counters,
// armor, grabs, throws, staling and the Ultimate knockback / hitstun / hitlag /
// DI / SDI formulas (port of src/sim/combat.js). All hits in a tick are
// gathered first, then applied together, so trades happen naturally.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public struct Capsule
    {
        public double ax, ay, bx, by, r;
        public HitboxDef hb;
    }

    // Dev only (SimWorld.devContacts): an attack box that reached a body this tick, and what came of it.
    public struct DevContact
    {
        public int attacker, victim, hitbox, frame;
        public string move, result; // "hit", "shield", "parry", "counter", "grab", or why not: "already hit", "intangible"...
        public bool accepted;
        public double x, y;
    }

    public static partial class Combat
    {
        class HitSrc
        {
            public Fighter attacker, victim;
            public HitboxDef hb;
            public int key, dirSign, instance;
            public string staleKey;
            public bool aerial, projectile, throwing, noRecharge;
            public double hx, hy;
            public double? dmgOverride;
            public string pullMove; // a hooking projectile: the thrower is then pulled to the victim
            public string copy;     // the ability it counts as, "@<character>:<move>" (the crewmate copies it); null: nothing to copy
            public string charId;   // a projectile's character (whose data has it); null: the attacker's
            public double charge;   // view only: how charged it was (0..1)
        }

        // What landed a hit, written onto its event for the view (reactions, sparks, impact sounds). Changes nothing in the sim.
        static SimEvent Describe(SimEvent e, HitSrc src, bool grounded)
        {
            var a = src.attacker;
            string mv = src.staleKey;
            e.move = mv;
            e.moveChar = src.charId ?? (mv != null && mv.StartsWith("@") && mv.IndexOf(':') > 1 ? mv.Substring(1, mv.IndexOf(':') - 1) : a.charId);
            e.hitbox = src.hb != null && !src.throwing ? src.hb.id : -1;
            e.aerial = src.aerial;
            e.projectile = src.projectile;
            e.throwing = src.throwing;
            e.full = src.hb != null && src.hb.full;
            e.grounded = grounded;
            e.charge = src.charge;
            e.dir = src.dirSign;
            return e;
        }

        static double ChargeOf(Fighter a)
        {
            var m = a.move != null ? Actions.MoveOf(a) : null;
            if (m == null || !m.HasCharge || m.chargeMax <= 0) return 0;
            return m.ChargeFraction(a.chargeFrames);
        }

        // --- Geometry ------------------------------------------------------------------
        public static List<Capsule> GetHurtboxes(Fighter f, CharacterDef def)
        {
            var output = new List<Capsule>();
            if (f.state == FState.KNOCKDOWN || f.state == FState.DOWN_WAIT)
            {
                double h = def.ecbH;
                output.Add(new Capsule { ax = f.x - h * 0.45, ay = f.y + 2.5, bx = f.x + h * 0.45, by = f.y + 2.5, r = def.ecbW * 0.65 });
                return output;
            }
            bool crouch = f.state == FState.CROUCH || (f.state == FState.ATTACK && f.move == "dtilt");
            double ys = crouch ? 0.62 : 1, rs = 1;
            if (def.crawlSpeed > 0 && f.state == FState.CROUCH && Math.Abs(f.vx) > 0.05) ys = def.crawlLow;
            // shrunk down small (Beast Boy's mouse): everything above the floor misses him; or a body of the move's own
            // (his gorilla, bigger than he is; his elephant, long and low)
            var sm = f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.THROW ? Actions.MoveOf(f) : null;
            var boxes = def.hurtboxes;
            if (sm != null && sm.body != null && f.stateFrame >= sm.bodyFrom && f.stateFrame <= sm.bodyTo) { boxes = sm.body; ys = 1; }
            else if (sm != null && f.state == FState.SPECIAL && sm.hurtScale < 1 && f.stateFrame >= sm.hurtFrom && f.stateFrame <= sm.hurtTo) { ys = sm.hurtScale; rs = sm.hurtScale; }
            foreach (var hb in boxes)
            {
                double ax = hb.x1 * f.facing * rs, ay = hb.y1 * ys, bx = hb.x2 * f.facing * rs, by = hb.y2 * ys;
                Lean(f, def, ref ax, ref ay);
                Lean(f, def, ref bx, ref by);
                output.Add(new Capsule { ax = f.x + ax, ay = f.y + ay, bx = f.x + bx, by = f.y + by, r = hb.r * rs });
            }
            return output;
        }

        // A swimming fighter's boxes tilt with the body (Sassy's swim): offsets (from the feet)
        // turned about the body's middle, clockwise for a positive lean (head toward +x).
        static void Lean(Fighter f, CharacterDef def, ref double dx, ref double dy)
        {
            if (f.swimLean == 0) return;
            double c = SimMath.Cos(f.swimLean), s = SimMath.Sin(f.swimLean), mid = def.height * 0.5;
            double x = dx, y = dy - mid;
            dx = x * c + y * s;
            dy = -x * s + y * c + mid;
        }

        // A move's active hitboxes this tick, as capsules in the world. Like Smash 4 / Ultimate's, each one covers where it is
        // now, where it was the tick before, and everything between (hitbox interpolation), so nothing fast slips past a body
        // between two ticks:
        //   * the fighter's own movement since last tick (a dash attack, an aerial falling past someone): from the box's
        //     second tick on, it's stretched back to where it was a tick ago (prevX / prevY);
        //   * a swing drawn as a run of boxes one after another (the fist's path through a punch, a blade through its arc):
        //     on a box's first tick, it's stretched back to where the box before it in the same group was a tick ago, so the
        //     space between the two is covered too (SweepFrom).
        // A stretched box (x2 / y2) is a shape of its own and isn't stretched again; nor is anything across a teleport
        // (moved further than HITBOX_SWEEP_MAX in a tick).
        public static List<Capsule> GetActiveHitboxes(Fighter f)
        {
            var output = new List<Capsule>();
            if (f.move == null || f.charging) return output;
            if (f.state == FState.THROW || f.state == FState.PUMMEL || f.state == FState.GRAB_HOLD) return output;
            var m = Actions.MoveOf(f);
            if (m == null || m.hitboxes.Count == 0) return output;
            if (m.thrust != null && !f.thrusting) return output; // the mist only hits while he's blasting it
            int fr = f.stateFrame;
            var def = f.swimLean != 0 ? GameData.Character(f) : null;
            bool full = m.HasCharge && f.chargeFrames >= m.ChargeLimit;
            // the Knight's charms: Mark of Pride lengthens his Nail (the boxes reach further out from his shoulder, a little
            // bigger), Shaman Stone makes his spells bigger
            var cdef = f.charm != null ? GameData.Character(f) : null;
            var charm = cdef?.Charm(f.charm);
            double reach = charm != null && m.nail ? charm.reach : 1, shoulder = cdef != null ? cdef.height * 0.33 : 0;
            bool moved = SimMath.Hypot(f.x - f.prevX, f.y - f.prevY) <= Mech.HITBOX_SWEEP_MAX;
            foreach (var hb in m.hitboxes)
            {
                if (fr < hb.start || fr > hb.end) continue;
                if ((hb.full && !full) || (hb.notFull && full)) continue; // a finisher for a full charge only, or the ordinary one
                if (hb.crystal > 0 && !SimWorld.PaidFor(f, hb)) continue; // (Cairn hadn't the crystal for it)
                if (f.spiritLeft > 0) { reach = SimWorld.SpiritReach(f, hb); shoulder = GameData.Character(f).height * 0.45; } // (Kurenai's fire)
                Offset(f, def, hb, reach, shoulder, charm, out double ox, out double oy, out double r);
                if (hb.spell && charm != null) r *= charm.spellSize;
                double x = f.x + ox;
                double y = f.y + oy;
                double px = x, py = y;
                if (fr > hb.start && moved)
                {
                    px = f.prevX + ox;
                    py = f.prevY + oy;
                }
                else if (fr == hb.start && moved && !hb.x2.HasValue && !hb.y2.HasValue && SweepFrom(m, hb, fr, full) is HitboxDef was)
                {
                    Offset(f, def, was, reach, shoulder, charm, out double wx, out double wy, out _);
                    px = f.prevX + wx;
                    py = f.prevY + wy;
                }
                double x2 = hb.x2.HasValue ? f.x + hb.x2.Value * f.facing : px;
                double y2 = hb.y2.HasValue ? f.y + hb.y2.Value : py;
                output.Add(new Capsule { hb = hb, ax = x, ay = y, bx = x2, by = y2, r = r });
            }
            output.Sort((a, b) => a.hb.id.CompareTo(b.hb.id));
            return output;
        }

        // Where a hitbox sits from the fighter's feet (facing, a swimmer's lean, the Knight's longer Nail), and how big.
        static void Offset(Fighter f, CharacterDef leanDef, HitboxDef hb, double reach, double shoulder, CharmDef charm,
            out double ox, out double oy, out double r)
        {
            ox = hb.x * f.facing;
            oy = hb.y;
            r = hb.r;
            if (reach != 1)
            {
                ox *= reach;
                oy = shoulder + (oy - shoulder) * reach;
                r *= 1 + (reach - 1) * 0.6;
            }
            if (leanDef != null) Lean(f, leanDef, ref ox, ref oy);
        }

        // The box a swing's next box carries on from: one of the same group (the same strike) that was out last tick and
        // isn't now, not a stretched one, and near enough to be the same swing (within HITBOX_ARC_MAX of their sizes; the
        // nearest if there are several, a sweetspot and a sourspot). Null: none (the strike's first box, or a new one).
        public static HitboxDef SweepFrom(MoveDef m, HitboxDef hb, int fr, bool full)
        {
            HitboxDef best = null;
            double bestD = double.MaxValue;
            foreach (var p in m.hitboxes)
            {
                if (p == hb || p.group != hb.group || p.end != fr - 1 || p.start > fr - 1 || p.isGrab != hb.isGrab) continue;
                if (p.x2.HasValue || p.y2.HasValue || (p.full && !full) || (p.notFull && full)) continue;
                double d = SimMath.Hypot(p.x - hb.x, p.y - hb.y);
                if (d > Mech.HITBOX_ARC_MAX * (p.r + hb.r) || d >= bestD) continue;
                best = p;
                bestD = d;
            }
            return best;
        }

        // Do two capsules touch? (Bill's contract: an attack reaching it, a body touching it)
        public static bool Touch(Capsule a, Capsule b) => Overlap(a, b);

        static bool Overlap(Capsule a, Capsule b)
        {
            double d = SimMath.DistSqSegSeg(a.ax, a.ay, a.bx, a.by, b.ax, b.ay, b.bx, b.by);
            double r = a.r + b.r;
            return d <= r * r;
        }

        static bool AnyOverlap(Capsule a, List<Capsule> list)
        {
            foreach (var c in list) if (Overlap(a, c)) return true;
            return false;
        }

        // --- State queries ---------------------------------------------------------------
        public static bool IsIntangible(Fighter f) =>
            f.intangible > 0 || f.invincible > 0 || f.iframe || f.state == FState.KO || f.state == FState.ELIMINATED ||
            f.state == FState.RESPAWN || f.state == FState.THROWN || f.blackout > 0;

        static bool IsShielding(Fighter f) => f.state == FState.SHIELD || f.state == FState.SHIELD_STUN;
        // The first PARRY_WINDOW frames of letting go of the shield, and a parry's own freeze (no shieldstun after a parry: the
        // next hit of a multi-hit that comes in meanwhile is parried too).
        static bool IsParrying(Fighter f) => (f.state == FState.SHIELD_DROP && f.stateFrame <= Mech.PARRY_WINDOW) || f.state == FState.PARRY;

        // A move's guard frames (MoveDef.guard: Darwin's neutral air forcefield): melee blows bounce off him, harmless.
        static bool Guarding(Fighter f)
        {
            if (f.state != FState.ATTACK && f.state != FState.AIR_ATTACK && f.state != FState.SPECIAL) return false;
            var m = Actions.MoveOf(f);
            return m != null && m.guard != null && Actions.InWindow(f.stateFrame, m.guard);
        }

        static void GuardHit(SimWorld w, Fighter v, HitSrc src)
        {
            var a = src.attacker;
            int hl = HitlagFrames(src.hb.dmg, src.hb.hitlag);
            a.hitlag = hl + 4;
            v.hitlag = Math.Max(v.hitlag, hl);
            int s = SimMath.Sign(a.x - v.x);
            if (a.grounded) a.vx += (s != 0 ? s : -v.facing) * 1.2;
            w.events.Add(new SimEvent { type = "guard", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = src.hb.dmg, hitlag = hl });
        }

        static CounterSpec CounterActive(Fighter f)
        {
            if (f.state != FState.SPECIAL) return null;
            var m = Actions.MoveOf(f);
            if (m == null || m.counter == null) return null;
            if (f.stateFrame < m.counter.from || f.stateFrame > m.counter.to) return null;
            return m.counter;
        }

        // --- Formulas ----------------------------------------------------------------------
        public static double ComputeKnockback(double fkb, double bkb, double kbg, double p, double d, double weight)
        {
            double w = 200 / (weight + 100);
            double kb;
            if (fkb > 0) kb = ((1 + fkb / 2) * w * Mech.KB_MULT + Mech.KB_ADD) * (kbg / 100) + bkb;
            else kb = ((p / 10 + (p * d) / 20) * w * Mech.KB_MULT + Mech.KB_ADD) * (kbg / 100) + bkb;
            return Math.Min(kb, 2500);
        }

        // Heavy hits (HITLAG_HEAVY_FROM damage and up) freeze a little longer for every point over it, so a big smash lands
        // with weight. Both fighters freeze the same, so what's left after the freeze (combos, punishes) doesn't change.
        public static int HitlagFrames(double d, double mult) =>
            (int)Math.Min(Mech.HITLAG_MAX, Math.Floor((d * Mech.HITLAG_PER_DMG + Mech.HITLAG_BASE
                + Math.Max(0, d - Mech.HITLAG_HEAVY_FROM) * Mech.HITLAG_HEAVY_PER_DMG) * mult));

        public static bool LyingDown(Fighter f) => f.state == FState.KNOCKDOWN || f.state == FState.DOWN_WAIT;

        // In the air out past the floor's ends, or under it.
        public static bool OffStage(SimWorld w, Fighter f)
        {
            if (f.grounded) return false;
            var s = w.Stage.solids[0];
            return f.x < s.x1 - 2 || f.x > s.x2 + 2 || f.y < s.y2 - 4;
        }

        // Going out after someone pays: an air hit with both of them off the stage gives the hitter a jump and an air dodge
        // back to get home with, and a little meter, once until they next touch the ground ("chase").
        static void Chase(SimWorld w, Fighter a, Fighter v)
        {
            if (a.port == v.port || a.team == v.team || a.chased || !OffStage(w, a) || !OffStage(w, v)) return;
            a.chased = true;
            a.jumpsUsed = Math.Max(1, a.jumpsUsed - 1);
            a.airdodges = Math.Max(0, a.airdodges - 1);
            a.airdodgeUsed = false;
            w.ChaseSurge(a);
            w.Emit("chase", a);
        }

        // An up throw (its move "uthrow...", sending them up) sends them higher: UPTHROW_LIFT more knockback on top of a throw
        // with none, less and less as its own grows (none from UPTHROW_LIFT_FADE), and all of it UPTHROW_PER_PERCENT more for
        // each percent they have (up to UPTHROW_PERCENT_CAP): the higher their percent, the higher they soar. Only a throw that
        // launches them itself (knockback growth 40+): one that just tosses them up for something else to hit (Rick's gauntlet
        // blast, the Lego man's studs) is left be.
        public static double UpThrowLift(double kb, HitboxDef hb, string move, double percent = 0)
        {
            if (kb <= 0 || Mech.UPTHROW_LIFT_FADE <= 0 || hb.kbg < 40 || hb.angle < 45 || hb.angle > 135 || move == null) return kb;
            int colon = move.LastIndexOf(':');
            if (!move.Substring(colon + 1).StartsWith("uthrow", StringComparison.Ordinal)) return kb;
            double lifted = kb + Mech.UPTHROW_LIFT * Math.Max(0, 1 - kb / Mech.UPTHROW_LIFT_FADE);
            return lifted * (1 + Mech.UPTHROW_PER_PERCENT * SimMath.Clamp(percent, 0, Mech.UPTHROW_PERCENT_CAP));
        }

        static double RageMult(double percent)
        {
            double t = SimMath.Clamp((percent - Mech.RAGE_MIN_PERCENT) / (Mech.RAGE_MAX_PERCENT - Mech.RAGE_MIN_PERCENT), 0, 1);
            return 1 + t * (Mech.RAGE_MAX_MULT - 1);
        }

        static double StaleMult(Fighter f, string key)
        {
            double m = 1;
            bool found = false;
            for (int i = 0; i < f.staleQueue.Count; i++)
            {
                if (f.staleQueue[i] == key)
                {
                    m -= Mech.STALE_TABLE[i];
                    found = true;
                }
            }
            return found ? m : Mech.FRESH_BONUS;
        }

        static void PushStale(Fighter f, string key, int instance)
        {
            if (f.lastStaledInstance == instance) return;
            f.lastStaledInstance = instance;
            f.staleQueue.Insert(0, key);
            if (f.staleQueue.Count > Mech.STALE_TABLE.Length) f.staleQueue.RemoveAt(f.staleQueue.Count - 1);
        }

        static double SakuraiAngle(double kb, bool grounded)
        {
            if (!grounded) return 38;
            if (kb < 60) return 0;
            if (kb >= 88) return 40;
            return ((kb - 60) / 28) * 40;
        }

        // A swing's key for a hit on Cuphead's giant (Giant.cs): kept apart from every fighter's (negative).
        public static int GiantKey(HitboxDef hb, int frame) => -VictimKey(hb, frame, 0) - 5;

        static int VictimKey(HitboxDef hb, int frame, int port)
        {
            int slot = hb.rehit > 0 ? (int)Math.Floor((double)(frame - hb.start) / hb.rehit) : 0;
            return hb.group * 1000 + slot * 10 + port;
        }

        static bool MoveCharges(Fighter a) => a.move != null && Actions.MoveOf(a)?.HasCharge == true;
        // A charged move's damage bonus at full charge (Big Lez's shoulder check charges harder).
        static double ChargeMult(Fighter a)
        {
            var m = Actions.MoveOf(a);
            return 1 + m.chargeDmg * (m.EffCharge(a.chargeFrames) / 60.0);
        }

        // Donny's high meter: his attacks hit harder the higher he is (more still at peak high).
        static double HighMult(Fighter a, CharacterDef adef)
        {
            if (adef.high == null) return 1;
            if (a.peakTimer > 0 || a.crashPending) return 1 + adef.high.peakBonus;
            return 1 + adef.high.maxBonus * a.high / 100;
        }

        // Donny's joint smoked to the end: his next boxing-glove attack (a move with "buff") hits harder; every
        // hit of that one attack gets it, then it's used up.
        static double BuffMult(Fighter a)
        {
            var m = a.move != null ? Actions.MoveOf(a) : null;
            if (m == null || m.buff <= 0 || (!a.gloveBuff && a.buffInstance != a.moveInstance)) return 1;
            a.gloveBuff = false;
            a.buffInstance = a.moveInstance;
            return m.buff;
        }

        // Darwin's gauntlets: a punch (MoveDef.punch) with one on hits mult x harder, and wears that hand's down by one (the right
        // first); the last punch it has breaks it ("gauntletBreak").
        static double GauntletMult(SimWorld w, Fighter a, CharacterDef adef, HitSrc src)
        {
            var g = adef.gauntlets;
            if (g == null || src.projectile || src.throwing || src.victim == null || src.victim.port == a.port || (a.gauntletR <= 0 && a.gauntletL <= 0 && a.gauntletInst != a.moveInstance)) return 1;
            var m = a.move == src.staleKey ? Actions.MoveOf(a) : null;
            if (m == null || !m.punch) return 1;
            if (a.gauntletInst == a.moveInstance) return a.gauntletNow; // (an attack that hits twice wears it once)
            a.gauntletInst = a.moveInstance;
            bool right = a.gauntletL <= 0; // the left hand's first: with one on, it's always the right's (his one-gauntlet moves)
            int left = right ? --a.gauntletR : --a.gauntletL;
            if (left <= 0) w.events.Add(new SimEvent { type = "gauntletBreak", port = a.port, x = a.x, y = a.y + adef.height * 0.5, id = right ? "right" : "left" });
            return a.gauntletNow = left <= 0 ? g.breakMult : g.mult;
        }

        // Darwin's Galvanized Mind: a gadget or psychic hit he lands (a projectile's, or a special's) is a Eureka stack (at most
        // max); his next physical strike spends them (SimWorld.TickEureka: faster; EurekaLive: harder knockback).
        static void GainEureka(SimWorld w, Fighter a, CharacterDef adef, HitSrc src, Fighter v)
        {
            if (adef.eureka == null || a.port == v.port || src.throwing) return;
            bool gadget = src.projectile || (a.move == src.staleKey && Actions.MoveOf(a)?.kind == "special");
            if (!gadget || a.eureka >= adef.eureka.max) return;
            a.eureka++;
            w.events.Add(new SimEvent { type = "eureka", port = a.port, x = a.x, y = a.y + adef.height, level = a.eureka });
        }

        static bool EurekaLive(Fighter a, CharacterDef adef, HitSrc src) =>
            adef.eureka != null && !src.projectile && !src.throwing && a.eurekaLive > 0 && a.eurekaInst == a.moveInstance && a.move == src.staleKey;

        // Po's energy: tired, he hits softer; each dumpling eaten this stock adds a little power.
        public static double StaminaMult(Fighter a, CharacterDef adef)
        {
            var st = adef.stamina;
            if (st == null) return 1;
            double m = SimWorld.Tired(a, adef) ? st.tiredDmg : 1;
            return m * (1 + Math.Min(st.eatMax, a.eaten * st.eatBonus));
        }

        // Rick's gun: landing attacks recharges every shot type (by its own rate).
        static void RechargeShots(Fighter a, CharacterDef adef, double dmg)
        {
            for (int i = 0; i < adef.shots.Count; i++) a.ammo[i] = Math.Min(100, a.ammo[i] + dmg * adef.shots[i].gain);
        }

        // --- Hit application ------------------------------------------------------------------
        static void ApplyDamage(SimWorld w, Fighter v, HitSrc src)
        {
            var a = src.attacker;
            var hb = src.hb;
            var vdef = GameData.Character(v);
            var adef = GameData.Character(a);
            if (hb.mark > 0 && a.port != v.port)
            {
                w.Mark(a.port, v, hb.mark);
                if (hb.dmg <= 0) return; // only a Mark (Kaiser's laser): no damage, no flinch
            }
            if (hb.mist && v.state == FState.FROZEN) return; // mist doesn't touch someone already frozen
            v.psyHold = 0; // (a new hit ends a hold)
            v.psyLiftLeft = 0;
            double dmg = src.dmgOverride ?? hb.dmg;
            dmg *= StaleMult(a, src.staleKey);
            if (MoveCharges(a) && !src.projectile) dmg *= ChargeMult(a);
            if (!src.projectile && !src.throwing && a.port != v.port) dmg += w.CrystalBlow(a, adef, src.staleKey, src.hx, src.hy); // Cairn's crystals breaking on them
            if (!src.projectile && a.port != v.port) dmg += SimWorld.DropBonus(a, adef, hb); // Maverick, from high up
            double gasKb = w.GasBlow(a, adef, v, hb, ref dmg); // Morana, on someone full of her gas
            if (src.aerial && a.shortHopAerial) dmg *= Mech.SHORT_HOP_AERIAL_DAMAGE;
            if (w.PlayerCount == 2) dmg *= Mech.ONE_V_ONE_DAMAGE_MULT;
            if (a.teamBoost > 0) dmg *= SimWorld.TeamPower;
            dmg *= HighMult(a, adef);
            dmg *= SimWorld.TierMult(a, adef); // Grudge: the more she's taken
            dmg *= BuffMult(a);
            dmg *= GauntletMult(w, a, adef, src);
            // Darwin's Exposed Cortex: a blow that lands on the brain on top of his head hurts more and jolts him still a moment
            int cortexStun = 0;
            if (vdef.cortex != null && a.port != v.port && src.hy >= v.y + vdef.height * vdef.cortex.top)
            {
                dmg *= vdef.cortex.mult;
                cortexStun = vdef.cortex.stun;
                w.events.Add(new SimEvent { type = "cortexHit", port = v.port, attacker = a.port, x = src.hx, y = src.hy });
            }
            GainEureka(w, a, adef, src, v);
            if (adef.endo != null) dmg *= adef.endo.Mult(a.endoStage); // Freddy hits harder the more endoskeleton shows
            dmg *= StaminaMult(a, adef); // Po: weaker when tired, stronger for every dumpling he's eaten
            if (SimWorld.Flat(a, adef)) dmg *= adef.battery.emptyDmg; // Baymax on a flat battery
            if (hb.spell && a.port != v.port) dmg *= adef.Charm(a.charm)?.spellDmg ?? 1; // the Knight's Shaman Stone
            if (adef.gates != null && a.port != v.port) dmg *= 1 + a.gates * adef.gates.dmg; // Rock Lee's open Inner Gates
            if (vdef.studs != null && v.gearTier >= 2) dmg *= vdef.studs.helmet; // the Lego man's construction helmet
            // Mr. Monopoly's Bank Error card: his next hit pays out more (and that uses it up)
            if (a.cashBuff > 0 && a.port != v.port && !src.throwing)
            {
                dmg *= a.cashBuff;
                a.cashBuff = 0;
                // (or Bill's Power deal paying out)
                w.events.Add(new SimEvent { type = a.dealBuff ? "dealHit" : "cashHit", port = v.port, attacker = a.port, x = src.hx, y = src.hy });
                a.dealBuff = false;
            }
            if (v.curseTimer > 0 && a.port != v.port) dmg *= v.curseMult; // cursed by Jack's Aztec gold: hurt more
            var mark = a.port != v.port && !hb.exact ? w.MarkOn(v) : null; // Marked by Kaiser: every hit on them lands harder
            if (mark != null) dmg *= mark.markDmg;
            if (hb.exact) dmg = hb.dmg;
            bool shrugged = v.shrug > 0 && v.armorHits > 0 && v.armorFrames == 0 && !src.throwing && a.port != v.port; // Grudge shrugs it off
            if (shrugged) dmg *= vdef.shrug.take;
            dmg = SimMath.JsRound(dmg * 10) / 10;
            // Club Penguin's Card-Jitsu mallet: a hammer-head hit uses up the element on it (fire: more damage)
            string ench = null;
            if (hb.head && !src.projectile && adef.enchant != null && a.element > 0 && a.element <= adef.enchant.cycle.Count && a.port != v.port)
            {
                ench = adef.enchant.cycle[a.element - 1];
                if (!adef.enchant.keep) a.element = 0;
                if (ench == "fire") dmg += adef.enchant.fireDmg;
                w.events.Add(new SimEvent { type = "cjHit", port = v.port, attacker = a.port, x = src.hx, y = src.hy, id = ench });
                // a belt for every enchanted hit (a kept element: for each card's first); the last is his black belt: ninja time
                var nj = adef.ninja;
                if (nj != null && nj.beltNames.Count > 0 && a.ninjaTimer == 0 && !(adef.enchant.keep && a.cardBelt))
                {
                    a.cardBelt = true;
                    a.belts++;
                    double hy = a.y + adef.height + 8;
                    w.events.Add(new SimEvent { type = "belt", port = a.port, x = a.x, y = hy, level = a.belts, id = nj.beltNames[Math.Min(a.belts, nj.beltNames.Count) - 1] });
                    if (a.belts >= nj.beltNames.Count)
                    {
                        a.belts = 0;
                        a.ninjaTimer = nj.frames;
                        w.events.Add(new SimEvent { type = "ninja", port = a.port, x = a.x, y = a.y + adef.height * 0.5 });
                    }
                }
            }

            double percentBefore = v.percent;
            bool wasGrounded = v.grounded;
            w.HoneyBurst(v, vdef, a);
            if (a.port != v.port) v.unhit = 0; // (Scourge's healing starts its wait over)
            if (a.port != v.port) w.KnockCrystal(v, vdef, dmg); // (Cairn's bar)
            if (a.port != v.port) SimWorld.KnockBomb(v, vdef); // (Maverick's reload)
            if (v.armorFrames > 0 && Actions.MoveOf(v) is MoveDef held && held.armorMax > 0 && dmg > held.armorMax) v.armorFrames = 0; // too much for this armour
            v.hypnoTimer = 0; // a hit snaps them out of Crazy Dave's hypnosis
            v.pinned = false; // (and out from under Mr. Monopoly's iron)
            if (!src.projectile) StopAt(a, v);
            if (a.port != v.port) a.chanceReady = true; // Mr. Monopoly can draw another Chance card once he's hit someone
            if (v.passedOut) // Po, asleep, is woken by the hit (with his wake-up energy, or he'd drop off again)
            {
                v.passedOut = false;
                if (vdef.stamina != null) v.stamina = Math.Max(v.stamina, vdef.stamina.wake);
                w.events.Add(new SimEvent { type = "wake", port = v.port, x = v.x, y = v.y });
            }
            if (v.state == FState.FROZEN) w.events.Add(new SimEvent { type = "iceBreak", port = v.port, x = v.x, y = v.y + vdef.height * 0.5 });
            v.percent = Math.Min(999, v.percent + dmg);
            v.stats.damageTaken += dmg;
            a.stats.damageDealt += dmg;
            if (a.port != v.port && a.lastLandedInstance != src.instance) // each attack (or projectile) counts once as landed
            {
                a.lastLandedInstance = src.instance;
                a.stats.attacksLanded++;
            }
            if (a.port != v.port) a.landedAt = w.frame;
            if (a.port != v.port && !src.throwing) w.JunkBlow(a, adef, src.staleKey, src.instance); // (Jackpot's umbrella, lid or bag)
            if (a.port != v.port) SimWorld.SpiritCut(a, adef, v, hb, !src.projectile && !src.throwing, dmg); // (Kurenai's second cut)
            if (src.projectile && a.port != v.port) w.LoadCannon(a, adef, src.staleKey.StartsWith("proj:") ? src.staleKey.Substring(5) : null); // ("proj:id"; her ghost's go by the move)
            w.CheckEndo(v);
            // the crewmate keeps the last ability that hit him (attack, projectile, throw, counter...) to replay with his side special
            if (vdef.copiesHits && src.copy != null && a.port != v.port)
            {
                // a new ability to replay ("copied": view only; the same one again isn't news)
                if (v.copied != src.copy) w.events.Add(new SimEvent { type = "copied", port = v.port, id = src.copy, x = v.x, y = v.y + vdef.height });
                v.copied = src.copy;
            }
            if (adef.studs != null && a.port != v.port) // the Lego man earns studs (the "studs" event: their chime)
            {
                a.studs += dmg * adef.studs.perDamage;
                w.events.Add(new SimEvent { type = "studs", port = a.port, dmg = dmg * adef.studs.perDamage, x = a.x, y = a.y });
            }
            if (adef.soul != null && a.port != v.port && !src.throwing) GainSoul(w, a, adef, hb, src, dmg); // the Knight's Nail fills his SOUL (Cuphead's hits, his cards)
            // Master Chief's shield gauge fills with the damage he deals and takes (worked out before the gain: the hit that
            // fills it isn't the first one his Overshield shrugs off)
            bool shieldArmor = vdef.overshield != null && v.overshieldTimer > 0 && !src.throwing && a.port != v.port && dmg <= vdef.overshield.armorDmg;
            shieldArmor |= SimWorld.Carrying(v, vdef) && !src.throwing && a.port != v.port && dmg <= vdef.briggs.cargo.armor; // (not enough to make Briggs let go)
            bool plated = SimWorld.Plated(v, vdef, dmg) && !src.throwing && a.port != v.port; // Cairn's Full Plating
            shieldArmor |= plated;
            if (a.port != v.port)
            {
                if (adef.overshield != null) Actions.AddOvershield(w, a, adef, dmg * adef.overshield.perDealt);
                if (vdef.overshield != null) Actions.AddOvershield(w, v, vdef, dmg * vdef.overshield.perTaken);
            }
            PushStale(a, src.staleKey, src.instance);
            if (adef.shots.Count > 0 && !src.noRecharge) RechargeShots(a, adef, dmg);

            // Poison (Rick's vial): it keeps eating their percent for a while (the latest dose).
            if (hb.poisonFrames > 0 && a.port != v.port)
            {
                v.poisonTimer = hb.poisonFrames;
                v.poisonDps = hb.poisonDps;
                v.poisonBy = a.port;
                w.events.Add(new SimEvent { type = "poisoned", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.6 });
            }

            // Jack's cursed coin: for a while every hit hurts them more (the latest one)
            if (hb.curse > 0 && a.port != v.port)
            {
                v.curseTimer = hb.curse;
                v.curseMult = hb.curseMult;
                w.events.Add(new SimEvent { type = "cursed", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height });
            }

            // Mr. Monopoly's thimble: on their head, left and right swapped for a while
            if (hb.reverse > 0 && a.port != v.port)
            {
                v.reverseTimer = hb.reverse;
                w.events.Add(new SimEvent { type = "reversed", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height });
            }

            // Frosty mist: chills (slower with each hit, then frozen) without a flinch or hitlag.
            if (hb.mist)
            {
                if (hb.freeze != null) ApplyFreeze(w, v, vdef, hb.freeze);
                return;
            }

            // A fully charged song (Freddy's neutral special): someone on the ground is stunned, not launched. A
            // stunning hit (Naruto's Sexy Jutsu: stunned in love) does it every time, in the air too.
            bool fullStun = hb.stunFull > 0 && !src.projectile && MoveCharges(a) && a.chargeFrames >= Actions.MoveOf(a).ChargeLimit && v.grounded;
            // Baymax's armour up (his down special): the next hit (not a throw) is taken without a flinch, and that uses it
            bool armorHit = v.armorFrames == 0 && v.armorHits > 0 && !src.throwing && a.port != v.port;
            bool baymaxArmor = armorHit;
            armorHit |= shieldArmor; // Master Chief's Overshield: a light hit doesn't flinch him
            if ((fullStun || (hb.stun > 0 && !(hb.kneel && v.kneel)) || hb.hold > 0) && v.armorFrames == 0 && !armorHit && v.grabPartner < 0 && v.state != FState.FROZEN)
            {
                if (v.ledgeId >= 0) Actions.ReleaseLedge(w, v);
                v.pendingLaunch = null;
                v.hitstun = 0;
                v.tumble = false;
                v.kbx = v.kby = v.vx = 0;
                v.charging = false;
                v.lastHitBy = a.port;
                v.hitlag = HitlagFrames(dmg, hb.hitlag);
                if (!src.projectile) a.hitlag = v.hitlag; // (a trap or a shot doesn't freeze whoever left it)
                v.EnterStateDeferred(FState.DIZZY);
                v.subState = hb.hold > 0 ? hb.hold + 10 : hb.stun > 0 ? hb.stun : hb.stunFull;
                v.loveStun = hb.love;
                v.kneel = hb.kneel;
                if (!v.grounded) v.vy = Math.Min(v.vy, 0); // in the air: they drop, still dazed
                if (hb.hold > 0)
                {
                    // held still where they are, then launched (PsyRelease) along the box's angle, away from the attacker
                    v.vy = 0;
                    v.psyHold = hb.hold;
                    v.psyHoldBy = a.port;
                    int hd = v.x > a.x ? 1 : v.x < a.x ? -1 : a.facing;
                    v.psyHoldAngle = hb.angle == 361 ? (hd > 0 ? 45 : 135) : hd > 0 ? hb.angle : 180 - hb.angle;
                    v.psyHoldKb = ComputeKnockback(hb.fkb, hb.bkb, hb.kbg, v.percent, dmg, SimWorld.Weight(v, vdef)) * w.launchRate;
                    v.psyLiftLeft = hb.lift > 0 ? 40 : 0;
                    v.psyLift = hb.lift / 40;
                    w.events.Add(Describe(new SimEvent { type = "hit", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = dmg, kb = 0, angle = 0, hitlag = v.hitlag }, src, wasGrounded));
                    w.events.Add(new SimEvent { type = adef.jackpot != null ? "jokerGrab" : "psyLock", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.5, stun = hb.hold });
                    return;
                }
                w.events.Add(Describe(new SimEvent { type = "hit", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = dmg, kb = 0, angle = 0, hitlag = v.hitlag }, src, wasGrounded));
                w.events.Add(new SimEvent { type = hb.love ? "love" : hb.kneel ? "kneel" : "stun", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height });
                return;
            }

            // Mr. Monopoly's iron: someone on the ground is pressed flat under it for a while instead of launched (it keeps
            // burning them: the hitbox's poison), mashing to wriggle out
            // Big Lez's stomp: someone on the ground is driven into the floor (BURIED) instead of launched, mashing to get out
            if (hb.bury > 0 && v.grounded && v.armorFrames == 0 && !armorHit && v.grabPartner < 0 && v.state != FState.FROZEN)
            {
                v.pendingLaunch = null;
                v.hitstun = 0;
                v.tumble = false;
                v.kbx = v.kby = v.vx = v.vy = 0;
                v.charging = false;
                v.lastHitBy = a.port;
                v.hitlag = HitlagFrames(dmg, hb.hitlag);
                if (!src.projectile) a.hitlag = v.hitlag;
                v.EnterStateDeferred(FState.BURIED);
                v.subState = Math.Min(360, hb.bury + (int)(v.percent * 0.5));
                v.chuteMash = 3 + (int)(v.percent / 8);
                v.pinned = false;
                w.events.Add(Describe(new SimEvent { type = "hit", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = dmg, kb = 0, angle = 0, hitlag = v.hitlag }, src, wasGrounded));
                w.events.Add(new SimEvent { type = "bury", port = v.port, attacker = a.port, x = v.x, y = v.y });
                return;
            }
            if (hb.pin > 0 && v.grounded && v.armorFrames == 0 && !armorHit && v.grabPartner < 0 && v.state != FState.FROZEN)
            {
                v.pendingLaunch = null;
                v.hitstun = 0;
                v.tumble = false;
                v.kbx = v.kby = v.vx = v.vy = 0;
                v.charging = false;
                v.lastHitBy = a.port;
                v.hitlag = HitlagFrames(dmg, hb.hitlag);
                if (!src.projectile) a.hitlag = v.hitlag;
                v.EnterStateDeferred(FState.BURIED);
                v.subState = hb.pin;
                v.chuteMash = 8 + (int)(v.percent / 12);
                v.pinned = true;
                w.events.Add(Describe(new SimEvent { type = "hit", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = dmg, kb = 0, angle = 0, hitlag = v.hitlag }, src, wasGrounded));
                w.events.Add(new SimEvent { type = "pinned", port = v.port, attacker = a.port, x = v.x, y = v.y });
                return;
            }

            // A trip (Jack's scabbard, the banana he drops): someone on the ground goes down flat instead of being launched.
            // Someone already down isn't tripped again: the hit's own launch pops them up off the floor, free to act. (Down tilts
            // used to pin a fallen fighter there for good: they came round as fast as he lay there.)
            if (hb.trip && v.grounded && !LyingDown(v) && v.armorFrames == 0 && !armorHit && v.grabPartner < 0 && v.state != FState.FROZEN)
            {
                v.pendingLaunch = null;
                v.hitstun = 0;
                v.tumble = false;
                v.kbx = v.kby = v.vy = 0;
                v.vx = SimMath.Sign(v.x - a.x) * 0.6;
                v.charging = false;
                v.lastHitBy = a.port;
                v.hitlag = HitlagFrames(dmg, hb.hitlag);
                if (!src.projectile) a.hitlag = v.hitlag;
                v.EnterStateDeferred(FState.KNOCKDOWN);
                v.tripped = true;
                w.events.Add(Describe(new SimEvent { type = "hit", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = dmg, kb = 0, angle = 0, hitlag = v.hitlag }, src, wasGrounded));
                w.events.Add(new SimEvent { type = "trip", port = v.port, attacker = a.port, x = v.x, y = v.y });
                return;
            }

            // Disintegrator: above the threshold percent the hit is an instant KO.
            if (hb.disintegrate > 0 && percentBefore >= hb.disintegrate)
            {
                v.pendingKO = true;
                v.lastHitBy = a.port;
                v.pendingLaunch = null;
                v.hitlag = 0;
                w.events.Add(new SimEvent { type = "disintegrate", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.5 });
                return;
            }

            double kb = ComputeKnockback(hb.fkb, hb.bkb, hb.kbg, v.percent, dmg, SimWorld.Weight(v, vdef)) * RageMult(a.percent) * w.launchRate; // (the rules' LAUNCH RATE)
            if (mark != null) kb *= mark.markKb;
            kb *= gasKb;
            if (ench == "water") kb *= adef.enchant.waterKb; // water: sent further...
            if (vdef.weights != null && v.weightsOff > 0) kb *= vdef.weights.kbMult; // Rock Lee without his weights flies further
            if (hb.sneaker && adef.sneakers != null && a.sneakers > 0) kb *= adef.sneakers.kbMult; // a kick in Jake's Super Sneakers
            if (EurekaLive(a, adef, src)) kb *= 1 + a.eurekaLive * adef.eureka.per; // Darwin's Eureka stacks behind a physical strike
            if (src.throwing) kb = UpThrowLift(kb, hb, src.staleKey, v.percent);
            int hl = HitlagFrames(dmg, hb.hitlag);
            v.loveStun = false;
            if (hb.spin > 0) v.spinHit = hb.spin; // sent spinning head over heels (Naruto's full Rasengan)
            bool crouching = v.state == FState.CROUCH && v.grounded;
            if (crouching)
            {
                kb *= Mech.CROUCH_CANCEL_KB;
                hl = (int)Math.Floor(hl * Mech.CROUCH_CANCEL_HITLAG);
            }

            armorHit |= Shrugs(v, kb) && !src.throwing; // a boss: only the big ones move them (Boss.cs)
            if (v.armorFrames > 0 || armorHit)
            {
                v.hitlag = hl;
                if (!src.projectile) a.hitlag = hl;
                // (Master Chief's Overshield taking it: id "overshield", its shimmer instead of Baymax's armour spark)
                w.events.Add(Describe(new SimEvent { type = "armor", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.5, dmg = dmg, kb = kb, hitlag = hl,
                                                     id = shrugged ? "shrug" : plated ? "plating" : shieldArmor && v.armorFrames == 0 && !baymaxArmor ? "overshield" : null }, src, wasGrounded));
                if (baymaxArmor && --v.armorHits == 0 && !shrugged) w.events.Add(new SimEvent { type = "armorOff", port = v.port, x = v.x, y = v.y + vdef.height * 0.5 });
                return;
            }

            double ang = hb.angle == 361 ? SakuraiAngle(kb, v.grounded) : hb.angle;
            if (ench == "water") ang = hb.angle == 361 ? 25 : hb.angle > 0 && hb.angle <= 90 ? hb.angle * adef.enchant.waterFlat : ang; // ...and flatter (off the side)
            ang = src.dirSign > 0 ? ang : 180 - ang;
            if (v.grounded && SimMath.SinDeg(ang) < -0.01)
            {
                if (kb >= Mech.TUMBLE_THRESHOLD)
                {
                    ang = -ang;
                    kb *= 0.8;
                }
                else ang = SimMath.CosDeg(ang) >= 0 ? 0 : 180;
            }

            StartLaunch(w, v, a.port, new PendingLaunch { kb = kb, angle = ang, sdi = hb.sdi, noPush = hb.noPush }, src.throwing ? 3 : hl + cortexStun);
            if (!src.projectile && !src.throwing) a.hitlag = hl;
            w.events.Add(Describe(new SimEvent { type = "hit", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = dmg, kb = kb, angle = ang, hitlag = hl }, src, wasGrounded));
            if (!src.projectile && !src.throwing && !wasGrounded) Chase(w, a, v);
            if (hb.freeze != null) ApplyFreeze(w, v, vdef, hb.freeze);
            if (ench == "snow") v.slowTimer = Math.Max(v.slowTimer, adef.enchant.snowSlow); // snow: slowed for a while (never frozen)
            if (ench == "fire" && adef.enchant.burnFrames > 0) Burn(w, a, v, vdef, adef.enchant.burnFrames, adef.enchant.burnDps);
            if (ench == "water" && adef.enchant.wetFrames > 0) // water: soaked; their next landing splashes and they slide
            {
                v.wetTimer = adef.enchant.wetFrames;
                v.wetSlide = adef.enchant.slideFrames;
                v.slick = adef.enchant.slick;
                v.wetAir = !v.grounded;
                w.events.Add(new SimEvent { type = "soaked", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.6 });
            }
            if (hb.burnFrames > 0 && a.port != v.port) Burn(w, a, v, vdef, hb.burnFrames, hb.burnDps);
            if (hb.slipNext > 0 && a.port != v.port) // his water balloon: the next step they take, they slip
            {
                v.slipTimer = hb.slipNext;
                w.events.Add(new SimEvent { type = "soaked", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.6, id = "slip" });
            }
            if (hb.slow > 0) v.slowTimer = Math.Max(v.slowTimer, hb.slow); // Jake's spray paint: wading through it
        }

        // A hit sends v flying: off any ledge, out of any grab, frozen `hitlag` frames, then launched (SimWorld.Step applies
        // the launch as the hitlag runs out).
        public static void StartLaunch(SimWorld w, Fighter v, int attacker, PendingLaunch launch, int hitlag)
        {
            if (v.ledgeId >= 0)
            {
                Actions.ReleaseLedge(w, v);
                v.grounded = false;
            }
            if (v.grabPartner >= 0)
            {
                var p = w.fighters[v.grabPartner];
                if (p.state == FState.GRABBED || p.state == FState.THROWN)
                {
                    p.grabPartner = -1;
                    v.grabPartner = -1;
                    p.EnterStateDeferred(FState.GRAB_RELEASE);
                }
                else if (v.state != FState.THROWN) Actions.ReleaseGrab(w, p, v, false);
            }

            v.pendingLaunch = launch;
            v.hitlag = hitlag;
            v.lastHitBy = attacker;
            v.ledgeFresh = true;
            v.airdodgeUsed = false;
            v.airdodges = 0;
            v.usedAir.Clear();
            v.hoverUsed = 0;
            v.fastFalling = false;
            v.charging = false;
            v.hitstun = 0;
            v.EnterStateDeferred(FState.HITSTUN);
            v.tumble = launch.kb >= Mech.TUMBLE_THRESHOLD;
        }

        // A gust (ProjectileDef.push: Aang's Avatar State) blowing v along the way it flies: no damage, no flinch. Standing (or
        // walking, shielding...) on a floor, it carries them along it and off its edge; anyone in the middle of something else
        // stops at the edge. Nothing moves someone held, on a ledge, frozen or stuck in the floor.
        static readonly HashSet<FState> Blowable = new HashSet<FState>
        {
            FState.IDLE, FState.WALK, FState.DASH, FState.RUN, FState.RUN_TURN, FState.SKID, FState.TURN, FState.CROUCH, FState.LANDING,
            FState.SHIELD, FState.SHIELD_STUN, FState.SHIELD_DROP, FState.DIZZY,
        };
        static void Wind(SimWorld w, Projectile p, Fighter v, ProjectileDef pd)
        {
            if (v.grabPartner >= 0 || v.ledgeId >= 0 || v.blackout > 0 || v.state == FState.FROZEN || v.state == FState.BURIED) return;
            int dir = SimMath.Sign(p.vx);
            if (dir == 0) dir = p.facing;
            double dx = pd.push * dir;
            var vdef = GameData.Character(v);
            var stage = w.Stage;
            if (v.grounded && v.groundId >= 0 && v.groundId < stage.surfaces.Count)
            {
                var s = stage.surfaces[v.groundId];
                double nx = v.x + dx;
                if ((nx < s.x1 || nx > s.x2) && Blowable.Contains(v.state))
                {
                    v.x = nx;
                    v.grounded = false;
                    v.groundId = -1;
                    v.jumpsUsed = Math.Max(v.jumpsUsed, 1);
                    v.vy = 0;
                    v.EnterStateDeferred(FState.AIR);
                    return;
                }
            }
            Physics.Nudge(v, vdef, stage, dx);
        }

        // The Circuit Breaker's blast landing on v (SimWorld.TickBreaker): Mech.BREAKER_DAMAGE whatever they're doing (no
        // shield, armour, counter or dodge stops it), then a launch up and away from whoever unleashed it.
        public static void Blast(SimWorld w, Fighter a, Fighter v)
        {
            var vdef = GameData.Character(v);
            double dmg = Mech.BREAKER_DAMAGE;
            bool wasGrounded = v.grounded;
            v.percent = Math.Min(999, v.percent + dmg);
            v.stats.damageTaken += dmg;
            a.stats.damageDealt += dmg;
            v.hypnoTimer = 0;
            v.pinned = false;
            v.passedOut = false;
            int dir = v.x > a.x ? 1 : v.x < a.x ? -1 : a.facing;
            double ang = dir > 0 ? Mech.BREAKER_ANGLE : 180 - Mech.BREAKER_ANGLE;
            double kb = ComputeKnockback(0, Mech.BREAKER_BKB, Mech.BREAKER_KBG, v.percent, dmg, SimWorld.Weight(v, vdef)) * w.launchRate;
            int hl = HitlagFrames(dmg, 1);
            StartLaunch(w, v, a.port, new PendingLaunch { kb = kb, angle = ang }, hl);
            w.events.Add(new SimEvent
            {
                type = "hit", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.5, dmg = dmg, kb = kb, angle = ang, hitlag = hl,
                move = "breaker", moveChar = a.charId, grounded = wasGrounded, full = true, dir = dir,
            });
        }

        // Morana's tank going up (Morana.cs Overpressure): like a Circuit Breaker's blast, nothing stops it, out from the middle of it.
        public static void TankBlast(SimWorld w, Fighter a, Fighter v, CloudSpec c)
        {
            var vdef = GameData.Character(v);
            bool wasGrounded = v.grounded;
            v.percent = Math.Min(999, v.percent + c.dmg);
            v.stats.damageTaken += c.dmg;
            a.stats.damageDealt += c.dmg;
            int dir = v.x > a.x ? 1 : v.x < a.x ? -1 : a.facing, hl = HitlagFrames(c.dmg, 1);
            double ang = dir > 0 ? c.angle : 180 - c.angle, kb = ComputeKnockback(0, c.bkb, c.kbg, v.percent, c.dmg, SimWorld.Weight(v, vdef)) * w.launchRate;
            StartLaunch(w, v, a.port, new PendingLaunch { kb = kb, angle = ang }, hl);
            w.events.Add(new SimEvent
            {
                type = "hit", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.5, dmg = c.dmg, kb = kb, angle = ang, hitlag = hl,
                move = a.move, moveChar = a.charId, grounded = wasGrounded, full = true, dir = dir,
            });
        }

        // A psychic hold (HitboxDef.hold) running out: launched the way the hit set.
        public static void PsyRelease(SimWorld w, Fighter v)
        {
            var vdef = GameData.Character(v);
            StartLaunch(w, v, v.psyHoldBy, new PendingLaunch { kb = v.psyHoldKb, angle = v.psyHoldAngle }, 2);
            w.events.Add(new SimEvent { type = v.psyHoldBy >= 0 && GameData.Character(w.fighters[v.psyHoldBy]).jackpot != null ? "jokerLetGo" : v.psyHoldBy >= 0 && GameData.Character(w.fighters[v.psyHoldBy]).kurenai != null ? "kurPhaseOut" : "psyRelease", port = v.port, attacker = v.psyHoldBy, x = v.x, y = v.y + vdef.height * 0.5, kb = v.psyHoldKb, angle = v.psyHoldAngle });
        }

        // The Surge Meter's break out of a combo (Meter.cs): every rival within Mech.BURST_RADIUS of f is pushed straight off (no
        // damage, a fixed Mech.BURST_KB launch up and away), whatever they're doing.
        public static void MeterBurst(SimWorld w, Fighter f)
        {
            var fdef = GameData.Character(f);
            double cy = f.y + fdef.height * 0.5;
            foreach (var v in w.fighters)
            {
                if (v == f || !v.IsActive || v.team == f.team || v.state == FState.RESPAWN || IsIntangible(v)) continue;
                var vdef = GameData.Character(v);
                double dx = v.x - f.x, dy = v.y + vdef.height * 0.5 - cy;
                if (dx * dx + dy * dy > Mech.BURST_RADIUS * Mech.BURST_RADIUS) continue;
                int dir = dx > 0 ? 1 : dx < 0 ? -1 : -f.facing;
                double ang = dir > 0 ? 40 : 140;
                StartLaunch(w, v, f.port, new PendingLaunch { kb = Mech.BURST_KB, angle = ang }, 4);
                w.events.Add(new SimEvent { type = "burstHit", port = v.port, attacker = f.port, x = v.x, y = v.y + vdef.height * 0.5, kb = Mech.BURST_KB, angle = ang, dir = dir });
            }
        }

        // Darwin's Checkmate finish on one it froze: dmg, then launched along its plotted line (angle), for a KO if kill.
        public static void MateLaunch(SimWorld w, Fighter a, Fighter v, double dmg, double bkb, double kbg, double ang, bool kill)
        {
            var vdef = GameData.Character(v);
            bool wasGrounded = v.grounded;
            v.percent = Math.Min(999, v.percent + dmg);
            v.stats.damageTaken += dmg;
            a.stats.damageDealt += dmg;
            double kb = kill ? Mech.BREAKER_KILL_KB : ComputeKnockback(0, bkb, kbg, v.percent, dmg, SimWorld.Weight(v, vdef)) * w.launchRate;
            int hl = HitlagFrames(dmg, 1);
            StartLaunch(w, v, a.port, new PendingLaunch { kb = kb, angle = ang }, hl);
            w.events.Add(new SimEvent
            {
                type = "hit", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.5, dmg = dmg, kb = kb, angle = ang, hitlag = hl,
                move = "breaker", moveChar = a.charId, grounded = wasGrounded, full = true, dir = SimMath.CosDeg(ang) >= 0 ? 1 : -1,
            });
        }

        // On fire (Club Penguin's fire mallet, his flame breath): a little damage every third of a second while it burns
        // (the longer of what's left and this); SimWorld.TickTimers.
        static void Burn(SimWorld w, Fighter a, Fighter v, CharacterDef vdef, int frames, double dps)
        {
            if (v.burnTimer <= 0) w.events.Add(new SimEvent { type = "burning", port = v.port, attacker = a.port, x = v.x, y = v.y + vdef.height * 0.6 });
            v.burnTimer = Math.Max(v.burnTimer, frames);
            v.burnDps = dps;
            v.burnBy = a.port;
        }

        // Freeze ray: each hit slows the victim a while; enough hits close together
        // freeze them solid in a block of ice instead of the usual flinch.
        static void ApplyFreeze(SimWorld w, Fighter v, CharacterDef vdef, FreezeSpec fz)
        {
            v.slowTimer = Math.Max(v.slowTimer, fz.slow);
            v.freezeHits = v.freezeTimer > 0 ? v.freezeHits + 1 : 1;
            v.freezeTimer = fz.window;
            w.events.Add(new SimEvent { type = "chill", port = v.port, x = v.x, y = v.y + vdef.height * 0.5, hits = v.freezeHits });
            if (v.freezeHits < fz.hits) return;
            v.freezeHits = 0;
            v.freezeTimer = 0;
            v.slowTimer = 0;
            v.pendingLaunch = null;
            v.tumble = false;
            v.kbx = v.kby = 0;
            v.EnterStateDeferred(FState.FROZEN);
            v.subState = fz.frames;
            w.events.Add(new SimEvent { type = "freeze", port = v.port, x = v.x, y = v.y + vdef.height * 0.5 });
        }

        public static void ApplyLaunch(SimWorld w, Fighter f)
        {
            var L = f.pendingLaunch;
            f.pendingLaunch = null;
            if (L == null) return;
            double ang = L.angle, kb = L.kb;
            double sx = f.input.lx, sy = f.input.ly;
            if (SimMath.Hypot(sx, sy) > Mech.STICK_DEADZONE && kb > 0)
            {
                ang = DiAngle(ang, sx, sy);
                double a360 = ((ang % 360) + 360) % 360;
                bool vertical = (a360 > 65 && a360 < 115) || (a360 > 245 && a360 < 295);
                if (!vertical) kb *= sy > 0 ? 1 + Mech.LSI_UP * sy : 1 + Mech.LSI_DOWN * sy;
            }
            // A tumble launch plays out `s` times faster than plain knockback would: it leaves s times as fast, its speed bleeds
            // off s² times as fast (Physics.DecayLaunch) and, while the hitstun lasts, gravity and the fall cap run on the same
            // faster clock (Physics.ApplyGravity). So it flies the same arc and covers the same distance (KO percents don't
            // move), in 1/s of the time: a sharp burst off the hit, a decisive rise, an early fall instead of a long hang.
            // The hitstun shrinks with it, so it still ends at the same point of the arc.
            double s = kb >= Mech.TUMBLE_THRESHOLD && !L.noPush ? LaunchScale(kb) : 1;
            double speed = kb * Mech.LAUNCH_SPEED_MULT * s;
            f.kbx = SimMath.CosDeg(ang) * speed;
            f.kby = SimMath.SinDeg(ang) * speed;
            f.vx = 0;
            f.vy = 0;
            f.launchScale = s;
            f.launchBend = 0;
            f.hitstun = (int)Math.Max(1, Math.Floor(kb * Mech.HITSTUN_MULT / s));
            f.tumble = kb >= Mech.TUMBLE_THRESHOLD;
            if (f.tumble) { f.launching = true; f.launchX = f.x; f.launchY = f.y; } // (results: how far it carries them)
            if (L.noPush)
            {
                // flinch where they stand: the hitstun stays, the push doesn't
                f.kbx = f.kby = 0;
                f.tumble = false;
            }
            if (f.grounded)
            {
                if (!f.tumble && f.kby <= 0.8) f.kby = 0;
                else
                {
                    f.grounded = false;
                    f.groundId = -1;
                }
            }
            // (dx, dy: the launch velocity it leaves with; r: its speed-up; stun: its hitstun. The launch debug reads them.)
            w.events.Add(new SimEvent { type = "launch", port = f.port, x = f.x, y = f.y, kb = kb, angle = ang, tumble = f.tumble,
                                        dx = f.kbx, dy = f.kby, r = f.launchScale, stun = f.hitstun });
        }

        // DI: the launch angle (degrees) turned by the stick held across it, up to DI_MAX_DEG (the view's DI indicator uses
        // it too, so what it shows is what they'll get).
        public static double DiAngle(double angle, double sx, double sy)
        {
            if (SimMath.Hypot(sx, sy) <= Mech.STICK_DEADZONE) return angle;
            double ux = SimMath.CosDeg(angle), uy = SimMath.SinDeg(angle);
            return angle + (ux * sy - uy * sx) * Mech.DI_MAX_DEG;
        }

        // How many times faster than plain knockback a launch of this knockback plays out: 1 at the tumble threshold, up to
        // LAUNCH_BURST_MAX at LAUNCH_BURST_FULL and beyond. Weak hits and combo strings (below tumble) are untouched.
        public static double LaunchScale(double kb)
        {
            double span = Mech.LAUNCH_BURST_FULL - Mech.TUMBLE_THRESHOLD;
            if (span <= 0 || Mech.LAUNCH_BURST_MAX <= 1) return 1;
            return 1 + (Mech.LAUNCH_BURST_MAX - 1) * SimMath.Clamp((kb - Mech.TUMBLE_THRESHOLD) / span, 0, 1);
        }

        public static void ApplySDI(Fighter f)
        {
            if (f.pendingLaunch == null) return;
            double x = f.input.lx, y = f.input.ly;
            double m = SimMath.Hypot(x, y);
            double pm = SimMath.Hypot(f.prevInput.lx, f.prevInput.ly);
            bool fresh = m >= Mech.SDI_THRESHOLD &&
                         (pm < Mech.SDI_THRESHOLD || SimMath.Sign(x) != SimMath.Sign(f.prevInput.lx) || SimMath.Sign(y) != SimMath.Sign(f.prevInput.ly));
            if (!fresh) return;
            double d = Mech.SDI_DISTANCE * f.pendingLaunch.sdi;
            f.x += (x / m) * d;
            if (!f.grounded) f.y += (y / m) * d;
        }

        // The Knight: a Nail hit (a move marked "nail", not a projectile) gives him perHit SOUL (Soul Catcher: the charm's), a
        // hitbox with its own `soul` that much (the Dream Nail, the Cyclone Slash's spins), up to max.
        static void GainSoul(SimWorld w, Fighter a, CharacterDef adef, HitboxDef hb, HitSrc src, double dmg)
        {
            double gain = hb.soul;
            if (gain < 0) return; // (a hit that gives none: Cuphead's EX and Super)
            // Cuphead: any hit of his, by its damage
            if (gain <= 0 && adef.soul.perDamage > 0) gain = dmg * adef.soul.perDamage;
            else if (gain <= 0 && !src.projectile && adef.Move(src.staleKey)?.nail == true)
            {
                var ch = adef.Charm(a.charm);
                gain = ch != null && ch.perHit > 0 ? ch.perHit : adef.soul.perHit;
            }
            if (gain <= 0 || a.soul >= adef.soul.max) return;
            a.soul = Math.Min(adef.soul.max, a.soul + gain);
            w.events.Add(new SimEvent { type = adef.soul.hud == "cards" ? "cardGain" : "soulGain", port = a.port, x = src.hx, y = src.hy, level = a.soul, dmg = gain, heavy = hb.dream });
        }

        // A lunge that stops at whoever it reaches (MoveDef.stopOnHit, Naruto's Rasengan dash): hit or shielding, it doesn't carry
        // him on through them; he stays in front of them, still, for the rest of it.
        static void StopAt(Fighter a, Fighter v)
        {
            if (a.port == v.port) return;
            var m = Actions.MoveOf(a);
            if (m == null || !m.stopOnHit) return;
            a.vx = 0;
            double gap = (GameData.Character(a).ecbW + GameData.Character(v).ecbW) * 0.5;
            if ((v.x - a.x) * a.facing < gap) a.x = v.x - a.facing * gap;
        }

        static void ApplyShieldHit(SimWorld w, Fighter v, HitSrc src)
        {
            var a = src.attacker;
            if (!src.projectile) StopAt(a, v);
            var hb = src.hb;
            double dmg = src.dmgOverride ?? hb.dmg;
            if (MoveCharges(a) && !src.projectile) dmg *= ChargeMult(a);
            double shieldDmg = (dmg + hb.shieldDmg) * Mech.SHIELD_DAMAGE_MULT;
            v.shieldHP -= shieldDmg;
            int hl = HitlagFrames(dmg, hb.hitlag);
            if (!src.projectile) a.hitlag = hl;
            if (v.shieldHP <= 0)
            {
                Actions.ShieldBreak(w, v);
                v.hitlag = hl;
                return;
            }
            double mult = src.projectile ? Mech.SHIELDSTUN_PROJECTILE_MULT : src.aerial ? Mech.SHIELDSTUN_AERIAL_MULT : 1;
            int stun = (int)Math.Floor(dmg * Mech.SHIELDSTUN_MULT * mult + 2);
            double push = Math.Min(Mech.SHIELD_PUSH_MAX, dmg * Mech.SHIELD_PUSH_MULT + Mech.SHIELD_PUSH_BASE);
            v.hitlag = hl;
            v.EnterStateDeferred(FState.SHIELD_STUN);
            v.subState = stun;
            v.vx = src.dirSign * push;
            if (!src.projectile && a.grounded && !src.aerial) a.vx = -src.dirSign * push * 0.5;
            w.events.Add(Describe(new SimEvent { type = "shieldHit", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = dmg, stun = stun, hitlag = hl }, src, v.grounded));
        }

        // A perfect shield: no shield damage, no shieldstun. The attacker freezes PARRY_ATTACKER_EXTRA_HITLAG frames longer than
        // the blow on a shield would have frozen them (a projectile's thrower: not at all), the parrier PARRY_DEFENDER_EXTRA_HITLAG
        // longer, so the parrier moves first. It earns them some of the Surge Meter and mends their shield.
        static void ApplyParry(SimWorld w, Fighter v, HitSrc src)
        {
            var a = src.attacker;
            double dmg = src.dmgOverride ?? src.hb.dmg;
            if (MoveCharges(a) && !src.projectile) dmg *= ChargeMult(a);
            int hl = HitlagFrames(dmg, src.hb.hitlag);
            v.hitlag = hl + (int)Mech.PARRY_DEFENDER_EXTRA_HITLAG;
            v.vx = 0;
            if (!src.projectile) a.hitlag = hl + (int)Mech.PARRY_ATTACKER_EXTRA_HITLAG;
            v.shieldHP = Math.Min(Mech.SHIELD_MAX, v.shieldHP + Mech.PARRY_SHIELD);
            w.EarnSurge(v, Mech.PARRY_SURGE);
            v.EnterStateDeferred(FState.PARRY);
            w.events.Add(new SimEvent { type = "parry", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = dmg, hitlag = v.hitlag });
        }

        static void TriggerCounter(SimWorld w, Fighter v, HitSrc src, CounterSpec counter)
        {
            var a = src.attacker;
            double dmg = src.dmgOverride ?? src.hb.dmg;
            v.counterDmg = Math.Max(counter.min, dmg * counter.mult);
            if (!src.projectile)
            {
                int s = SimMath.Sign(a.x - v.x);
                v.facing = s != 0 ? s : v.facing;
                a.hitlag = 12;
            }
            v.hitlag = 12;
            // the mouse dodge: untouchable from here, through the freeze (his own move takes over after it)
            if (counter.protect) v.intangible = Math.Max(v.intangible, v.hitlag + 2);
            // (dx, dy: from there to where the blow landed; dmg: the blow's)
            w.events.Add(new SimEvent { type = "counter", port = v.port, attacker = a.port, x = v.x, y = v.y + 8, dx = src.hx - v.x, dy = src.hy - (v.y + 8), dmg = dmg });
            // Counter grab (Big Lez's choke slam): up close, the attacker is grabbed instead.
            if (counter.grab != null && !src.projectile && a.grabPartner < 0 && a.state != FState.GRABBED && a.state != FState.THROWN)
            {
                if (a.ledgeId >= 0) Actions.ReleaseLedge(w, a);
                v.grabPartner = a.port;
                a.grabPartner = v.port;
                a.charging = false;
                Actions.EnterThrowMove(v, a, GameData.Character(v), Actions.Rel(v.move, counter.grab), true, true);
                a.EnterStateDeferred(FState.THROWN);
                return;
            }
            // Hypno (Crazy Dave's hypno-shroom): up close, the attacker is turned round and walks off the other way
            if (counter.hypno > 0 && !src.projectile)
            {
                int away = SimMath.Sign(a.x - v.x);
                if (away == 0) away = -v.facing;
                if (a.ledgeId >= 0) Actions.ReleaseLedge(w, a);
                a.charging = false;
                a.pendingLaunch = null;
                a.hitstun = 0;
                a.facing = away;
                a.hypnoTimer = counter.hypno;
                a.hypnoDir = away;
                a.EnterStateDeferred(a.grounded ? FState.IDLE : FState.AIR);
                w.events.Add(new SimEvent { type = "hypno", port = a.port, attacker = v.port, x = a.x, y = a.y + GameData.Character(a).height });
            }
            v.counteredBy = a.port;
            v.EnterStateDeferred(FState.SPECIAL, Actions.Rel(v.move, counter.move), true);
        }

        // Buzz's gadget shield: takes the hit instead of him (no damage, no flinch) until it has soaked
        // up its share, then it breaks.
        static void BarrierHit(SimWorld w, Fighter v, HitSrc src)
        {
            var a = src.attacker;
            double dmg = src.dmgOverride ?? src.hb.dmg;
            int hl = HitlagFrames(dmg, src.hb.hitlag);
            if (!src.projectile) a.hitlag = hl;
            v.hitlag = Math.Max(v.hitlag, hl / 2);
            v.barrierHP -= dmg;
            var vd = GameData.Character(v);
            if (v.barrierHP <= 0)
            {
                v.barrier = 0;
                v.barrierHP = 0;
                w.events.Add(new SimEvent { type = "barrierBreak", port = v.port, attacker = a.port, x = v.x, y = v.y + vd.height * 0.5 });
            }
            else w.events.Add(Describe(new SimEvent { type = "barrierHit", port = v.port, attacker = a.port, x = src.hx, y = src.hy, dmg = dmg }, src, v.grounded));
        }

        // Freddy's balloons (his up special): where they float, while he has any.
        static bool Balloons(Fighter f, out Capsule c)
        {
            c = default;
            if (f.balloons <= 0 || f.state != FState.SPECIAL) return false;
            var m = Actions.MoveOf(f);
            if (m == null || m.balloonCount <= 0) return false;
            c = new Capsule { ax = f.x, ay = f.y + m.balloonY, bx = f.x, by = f.y + m.balloonY, r = m.balloonR };
            return true;
        }

        static void PopBalloon(SimWorld w, Fighter f, Capsule at)
        {
            f.balloons--;
            w.events.Add(new SimEvent { type = "pop", port = f.port, x = at.ax, y = at.ay, hits = f.balloons });
        }

        static void ApplyGrab(SimWorld w, Fighter a, Fighter v)
        {
            var adef = GameData.Character(a);
            a.stats.grabs++;
            a.grabMove = a.move;
            a.grabPartner = v.port;
            v.grabPartner = a.port;
            a.grabTimer = (int)Math.Floor(Mech.GRAB_HOLD_BASE + v.percent * Mech.GRAB_HOLD_PER_PERCENT);
            if (v.ledgeId >= 0) Actions.ReleaseLedge(w, v);
            // the Grappleshot: caught where the claw found them, then reeled in (Actions.HoldVictim; Sassy's grab pulls them in too)
            var gm = Actions.MoveOf(a);
            a.reelLeft = a.reelTotal = gm != null ? gm.reel : 0;
            a.reelDx = a.reelLeft > 0 ? (v.x - a.x) * a.facing - Actions.HoldDistance(adef, GameData.Character(v)) : 0;
            if (a.reelDx <= 0) a.reelLeft = 0;
            if (a.reelLeft > 0) w.events.Add(new SimEvent { type = "reel", port = a.port, attacker = v.port, x = v.x, y = v.y, level = a.reelLeft });
            a.EnterStateDeferred(FState.GRAB_HOLD);
            v.EnterStateDeferred(FState.GRABBED);
            v.charging = false;
            if (gm?.cmdGrab?.leave != true) // (else they're held where they were caught: Maverick's Warhead)
            {
                v.grounded = a.grounded;
                v.groundId = a.groundId;
                Actions.HoldVictim(w, a, v);
            }
            a.vx = 0;
            w.events.Add(new SimEvent { type = "grab", port = v.port, attacker = a.port, x = v.x, y = v.y + adef.height * 0.5 });
        }

        public static Capsule ShieldCapsule(Fighter f)
        {
            var def = GameData.Character(f);
            double r = def.shieldR * (0.35 + 0.65 * (f.shieldHP / Mech.SHIELD_MAX));
            double y = f.y + def.shieldY;
            return new Capsule { ax = f.x, ay = y, bx = f.x, by = y, r = r };
        }

        // --- Main entry point --------------------------------------------------------------------
        // A hit with a bubble shield between its source (the attacker's body, or the projectile) and the victim doesn't land: it
        // ripples on the dome ("domeBlock") instead.
        static bool DomeStops(SimWorld w, HitSrc h)
        {
            var a = h.attacker;
            var v = h.victim;
            var vd = GameData.Character(v);
            double sx = h.projectile ? h.hx : a.x, sy = h.projectile ? h.hy : a.y + GameData.Character(a).height * 0.5;
            if (!Projectiles.DomeBetween(w, sx, sy, v.x, v.y + vd.height * 0.5, out double bx, out double by)) return false;
            w.events.Add(new SimEvent { type = "domeBlock", port = v.port, attacker = a.port, x = bx, y = by, projectile = h.projectile, move = h.staleKey });
            return true;
        }

        // Where a fighter is in their move, for the debug readout: "startup 4/12", "active 13", "recovery 20/38" (frame / when
        // that part ends), or null when they're not in a move with boxes.
        public static string Phase(Fighter f)
        {
            var m = f.move != null ? Actions.MoveOf(f) : null;
            if (m == null || m.hitboxes.Count == 0) return null;
            int first = int.MaxValue, last = 0, fr = f.stateFrame;
            bool on = false;
            foreach (var hb in m.hitboxes)
            {
                first = Math.Min(first, hb.start);
                last = Math.Max(last, hb.end);
                on |= fr >= hb.start && fr <= hb.end;
            }
            if (f.charging) return $"charging {f.chargeFrames}";
            if (on) return $"active {fr} ({first}-{last})";
            return fr < first ? $"startup {fr}/{first - 1}" : fr <= last ? $"between hits {fr}" : $"recovery {fr}/{m.total}";
        }

        // --- Dev contacts (the combat debug overlay; nothing is recorded unless SimWorld.devContacts is set) ---------------
        static void DevNote(SimWorld w, Fighter a, Fighter v, Capsule h, string result, bool ok)
        {
            if (w.devContacts == null) return;
            w.devContacts.Add(new DevContact { attacker = a.port, victim = v.port, hitbox = h.hb != null ? h.hb.id : -1, frame = a.stateFrame,
                move = a.move, result = result, accepted = ok, x = h.ax, y = h.ay });
        }

        static void DevNote(SimWorld w, HitSrc h, string result, bool ok)
        {
            if (w.devContacts == null) return;
            w.devContacts.Add(new DevContact { attacker = h.attacker.port, victim = h.victim.port, hitbox = h.hb != null && !h.throwing ? h.hb.id : -1,
                frame = h.projectile ? -1 : h.attacker.stateFrame, move = h.staleKey, result = h.projectile ? result + " (shot)" : result, accepted = ok, x = h.hx, y = h.hy });
        }

        // A box that touched them but couldn't land (they're intangible, or the blow clanked): noted against the first box that reaches.
        static void DevReject(SimWorld w, Fighter a, Fighter v, List<Capsule> boxes, string why)
        {
            var hurt = GetHurtboxes(v, GameData.Character(v));
            foreach (var h in boxes) if (AnyOverlap(h, hurt)) { DevNote(w, a, v, h, why, false); return; }
        }

        public static void Resolve(SimWorld w)
        {
            var fighters = w.fighters;
            var hits = new List<HitSrc>();
            var grabs = new List<HitSrc>();
            var blocked = new HashSet<int>(); // a*16+v pairs cancelled by clank

            var active = new List<Capsule>[fighters.Count];
            // In hitlag a fighter's boxes are out of play, unless HITBOXES_IN_HITLAG (Smash Ultimate's rule, the MOVEMENT
            // presets): then an attacker frozen on a hit keeps them out, so a second fighter walking into them is hit too
            // (whoever was hit already isn't again: hitVictims). A fighter frozen because they were hit never does.
            for (int i = 0; i < fighters.Count; i++)
            {
                var f = fighters[i];
                bool frozen = f.hitlag > 0 && (Mech.HITBOXES_IN_HITLAG == 0 || f.pendingLaunch != null || f.state == FState.HITSTUN);
                active[i] = frozen ? new List<Capsule>() : GetActiveHitboxes(f);
            }

            // Clanks between grounded attacks.
            for (int i = 0; i < fighters.Count; i++)
            {
                for (int j = i + 1; j < fighters.Count; j++)
                {
                    var a = fighters[i];
                    var b = fighters[j];
                    if (a.state != FState.ATTACK || b.state != FState.ATTACK) continue;
                    bool found = false;
                    Capsule hitA = default, hitB = default;
                    foreach (var ha in active[i])
                    {
                        if (ha.hb.isGrab) continue;
                        foreach (var hbb in active[j])
                        {
                            if (hbb.hb.isGrab) continue;
                            if (Overlap(ha, hbb))
                            {
                                hitA = ha;
                                hitB = hbb;
                                found = true;
                                break;
                            }
                        }
                        if (found) break;
                    }
                    if (!found) continue;
                    double diff = hitA.hb.dmg - hitB.hb.dmg;
                    void Rebound(Fighter f, double d)
                    {
                        f.EnterStateDeferred(FState.REBOUND);
                        f.subState = 15 + (int)Math.Floor(d);
                        f.move = null;
                    }
                    if (Math.Abs(diff) < Mech.CLANK_RANGE)
                    {
                        Rebound(a, hitA.hb.dmg);
                        Rebound(b, hitB.hb.dmg);
                        blocked.Add(i * 16 + j);
                        blocked.Add(j * 16 + i);
                    }
                    else if (diff > 0)
                    {
                        Rebound(b, hitB.hb.dmg);
                        blocked.Add(j * 16 + i);
                    }
                    else
                    {
                        Rebound(a, hitA.hb.dmg);
                        blocked.Add(i * 16 + j);
                    }
                    w.events.Add(new SimEvent { type = "clank", x = (hitA.ax + hitB.ax) / 2, y = (hitA.ay + hitB.ay) / 2 });
                    active[i] = new List<Capsule>();
                    active[j] = new List<Capsule>();
                }
            }

            // Melee hits.
            for (int ai = 0; ai < fighters.Count; ai++)
            {
                var a = fighters[ai];
                if (active[ai].Count == 0) continue;
                var m = Actions.MoveOf(a);
                for (int vi = 0; vi < fighters.Count; vi++)
                {
                    if (vi == ai) continue;
                    var v = fighters[vi];
                    if (v.team == a.team) continue;
                    if (w.devContacts != null && (blocked.Contains(ai * 16 + vi) || IsIntangible(v))) DevReject(w, a, v, active[ai], blocked.Contains(ai * 16 + vi) ? "clanked" : "intangible");
                    if (blocked.Contains(ai * 16 + vi)) continue;
                    if (IsIntangible(v)) continue;
                    if (v.state == FState.GRABBED && v.grabPartner == a.port) continue;
                    if (m.cmdGrab != null && v.maskTimer > 0 && v.maskBy == a.port) continue; // already wearing his mask: his lunge passes them by
                    var hurt = GetHurtboxes(v, GameData.Character(v));
                    bool hasBalloons = Balloons(v, out var balloon);
                    bool shielding = IsShielding(v);
                    var shieldBubble = shielding ? ShieldCapsule(v) : default;
                    foreach (var h in active[ai])
                    {
                        if (h.hb.isGrab && v.hpMax > 0) continue; // (nobody lifts a boss)
                        int key = VictimKey(h.hb, a.stateFrame, v.port);
                        if (a.hitVictims.Contains(key) || (h.hb.airOnly && v.grounded))
                        {
                            if (w.devContacts != null && AnyOverlap(h, hurt))
                                DevNote(w, a, v, h, a.hitVictims.Contains(key) ? (h.hb.rehit > 0 ? "already hit (rehit not due)" : "already hit (once per group)") : "air only: they're grounded", false);
                            continue;
                        }
                        bool touch = false;
                        if (shielding && !h.hb.isGrab && !h.hb.unblockable) touch = Overlap(h, shieldBubble);
                        if (!touch) touch = AnyOverlap(h, hurt);
                        if (!touch && hasBalloons && !h.hb.isGrab && Overlap(h, balloon))
                        {
                            a.hitVictims.Add(key); // a hit that only reaches Freddy's balloons pops one
                            PopBalloon(w, v, balloon);
                            break;
                        }
                        if (!touch) continue;
                        int dirSign = a.facing;
                        if (h.hb.dirPos)
                        {
                            int s = SimMath.Sign(v.x - a.x);
                            dirSign = s != 0 ? s : a.facing;
                        }
                        var src = new HitSrc
                        {
                            attacker = a, victim = v, hb = h.hb, key = key, dirSign = dirSign, staleKey = a.move, instance = a.moveInstance,
                            aerial = m.kind == "air", projectile = false, hx = h.ax, hy = h.ay, copy = a.CopyId, charge = ChargeOf(a),
                            dmgOverride = m.useCounterDamage && a.counterDmg > 0 ? a.counterDmg : (double?)null,
                        };
                        if (h.hb.isGrab)
                        {
                            if (v.grounded || v.y - a.y < 8 || m.cmdGrab?.air == true) grabs.Add(src);
                        }
                        else hits.Add(src);
                        break;
                    }
                }
            }

            // Projectile hits.
            foreach (var p in w.projectiles)
            {
                if (p.dead || p.heldBy >= 0) continue; // (one caught in a water parry hits nobody while it's held)
                var owner = fighters[p.owner];
                var pdef = GameData.Character(p).projectiles[p.id];
                if (pdef.hitFrames > 0 && p.age > pdef.hitFrames) continue; // done hitting (the SLOW sign just stands there)
                double shrink = Projectiles.Shrink(p, pdef); // a melting snowball: smaller and weaker the older it is
                var cap = new Capsule { ax = p.x, ay = p.y, bx = p.prevX, by = p.prevY, r = (pdef.grow ? pdef.r * p.power : pdef.r) * shrink * p.big }; // a packed snowball is bigger (an overcharged shot too)
                if (pdef.round) { cap.ay += cap.r; cap.by += cap.r; }
                if (pdef.trigger >= 0 && !Projectiles.Deployed(p, pdef)) continue; // a trap that hasn't sprung
                if (p.span > 0) // stuck flat on a face (Jonesy's traps): it hits all along it, a band r * 1.2 deep in front
                {
                    double tx = p.ny, ty = -p.nx, cx = p.x + p.nx * pdef.r * 0.6, cy = p.y + p.ny * pdef.r * 0.6;
                    cap = new Capsule { ax = cx - tx * p.span, ay = cy - ty * p.span, bx = cx + tx * p.span, by = cy + ty * p.span, r = pdef.r * 0.6 };
                }
                if (pdef.mine) // Crazy Dave's potato mine: once it's armed, an opponent who touches it sets it off
                {
                    if (p.age >= pdef.armAfter) Projectiles.MineTouch(w, p, pdef, cap);
                    continue;
                }
                double anchorDmg = 0;
                var box = pdef.anchor ? SimWorld.AnchorBox(p, pdef, GameData.Character(p.charId), out anchorDmg) : pdef.hitbox;
                if (pdef.anchor && box == null) continue; // Scourge's anchor lying where it's stuck
                if (pdef.inert) continue; // Freddy's box: just sits there until it opens
                if (pdef.landedInert && p.landed) continue; // (the plasma grenade, down on the floor: only its blast hits now)
                if (pdef.kickable && !p.armed) continue; // Mr. Monopoly's house: harmless until he kicks it
                if (p.age < pdef.hitFrom) continue;      // (the cat, still leaping)
                foreach (var v in fighters)
                {
                    // a mine hits anyone once it's armed, the one who laid it too
                    if ((v.port == p.owner || v.team == owner.team) && !(pdef.hitsAll && p.age >= pdef.armAt)) continue;
                    if (IsIntangible(v) || Actions.ShotProof(v)) continue; // (Bill edge-on: a shot passes him by)
                    if ((pdef.pierce || pdef.returnOnHit || pdef.anchor) && p.hitPorts.Contains(v.port)) continue;
                    if (pdef.hitbox.airOnly && v.grounded) continue; // (the Grappleshot only latches onto someone in the air)
                    var hurt = GetHurtboxes(v, GameData.Character(v));
                    bool touch = (IsShielding(v) && Overlap(cap, ShieldCapsule(v))) || AnyOverlap(cap, hurt);
                    if (!touch && Balloons(v, out var balloon) && Overlap(cap, balloon))
                    {
                        PopBalloon(w, v, balloon);
                        if (pdef.pierce) p.hitPorts.Add(v.port);
                        else { p.dead = true; break; }
                        continue;
                    }
                    if (!touch) continue;
                    if (pdef.push != 0) { Wind(w, p, v, pdef); continue; } // a gust: blown along, not hit
                    int s = SimMath.Sign(p.vx);
                    hits.Add(new HitSrc
                    {
                        attacker = owner, victim = v, hb = box, dirSign = s != 0 ? s : p.facing, staleKey = "proj:" + p.id,
                        instance = -1000 - p.uid, aerial = false, projectile = true, hx = p.x, hy = p.y, noRecharge = pdef.noRecharge,
                        dmgOverride = pdef.anchor ? anchorDmg : p.power != 1 || shrink != 1 || pdef.peakAge > 0 ? pdef.hitbox.dmg * p.power * shrink * Projectiles.Peak(p, pdef) : (double?)null,
                        // the pull is the hook owner's move (Perry's kick, even when the crewmate threw his hook)
                        pullMove = pdef.pullMove == null || p.charId == owner.charId ? pdef.pullMove : "@" + p.charId + ":" + pdef.pullMove,
                        copy = p.root, charId = p.charId, charge = Math.Max(0, Math.Min(1, p.power - 1)),
                    });
                    if (pdef.anchor) { w.AnchorHit(p, pdef, v); continue; } // (it's on a chain: it goes on, or home, never away)
                    if (pdef.explode > 0) w.events.Add(new SimEvent { type = "explode", port = p.owner, x = p.x, y = p.y, r = pdef.explode, id = p.id });
                    if (pdef.pierce)
                    {
                        p.hitPorts.Add(v.port); // an explosion's blast: keeps hitting everyone else it touches
                        if (pdef.returnAfterHit > 0 && p.turnAt == 0) p.turnAt = Math.Min(pdef.returnAt, p.age + pdef.returnAfterHit); // (Echo's disc: on past them, then home)
                        if (p.group != 0) // (one of a set: Aang's earth spikes: none of the others hits them now)
                            foreach (var q in w.projectiles) if (q.group == p.group && !q.hitPorts.Contains(v.port)) q.hitPorts.Add(v.port);
                        continue;
                    }
                    if (pdef.returnOnHit) // Baymax's rocket fist: back it comes (still able to hit someone else on the way)
                    {
                        p.hitPorts.Add(v.port);
                        p.returning = true;
                        break;
                    }
                    p.dead = true;
                    if (pdef.hatBreaks) p.hitPorts.Add(v.port); // (Darwin's banana gun: it hit someone, so it breaks: SimWorld.DropItem)
                    Projectiles.Burst(w, p, pdef, null, v.port, pdef.stickBurst);
                    break;
                }
            }

            // Kurenai's ghost: her own attacks again, from where it stands, worth a share of them. Nothing of it can be hit, and a blow
            // of its freezes only whoever takes it.
            foreach (var a in fighters)
            {
                if (!a.ghostOn || a.ghostMove == null || !a.IsActive) continue;
                var gm = GameData.Character(a).Move(a.ghostMove);
                if (gm == null) continue;
                foreach (var v in fighters)
                {
                    if (v.port == a.port || v.team == a.team || !v.IsActive || v.state == FState.RESPAWN || IsIntangible(v)) continue;
                    var hurt = GetHurtboxes(v, GameData.Character(v));
                    foreach (var hb in gm.hitboxes)
                    {
                        if (hb.isGrab || hb.full || a.ghostFrame < hb.start || a.ghostFrame > hb.end || (hb.airOnly && v.grounded)) continue;
                        int key = VictimKey(hb, a.ghostFrame, v.port);
                        if (a.ghostHit.Contains(key)) continue;
                        double ox = hb.x * a.ghostFace;
                        var cap = new Capsule { hb = hb, ax = a.ghostX + ox, ay = a.ghostY + hb.y, bx = (a.ghostFrame > hb.start ? a.ghostPX : a.ghostX) + ox, by = (a.ghostFrame > hb.start ? a.ghostPY : a.ghostY) + hb.y, r = hb.r };
                        if (!(IsShielding(v) && Overlap(cap, ShieldCapsule(v))) && !AnyOverlap(cap, hurt)) continue;
                        a.ghostHit.Add(key);
                        hits.Add(new HitSrc
                        {
                            attacker = a, victim = v, hb = hb, key = key, dirSign = a.ghostFace, staleKey = a.ghostMove, instance = -3000000 - a.ghostInst, projectile = true,
                            hx = cap.ax, hy = cap.ay, dmgOverride = hb.dmg * GameData.Character(a).kurenai.ghost.share, copy = a.Qualified(a.ghostMove),
                        });
                        break;
                    }
                }
            }

            // The Lego man's bricks, once he's upgraded them: touching one hurts (each enemy at most every
            // brickCooldown frames), knocking them away from the brick.
            foreach (var b in w.blocks)
            {
                if (b.owner < 0 || b.owner >= w.fighters.Count) continue;
                var own = w.fighters[b.owner];
                var spec = GameData.Character(own).studs;
                if (spec == null || spec.brickHit == null || own.gearTier < spec.brickTier || !own.IsActive) continue;
                foreach (var v in w.fighters)
                {
                    if (v.port == own.port || v.team == own.team || !v.IsActive || v.state == FState.RESPAWN || v.brickCD > 0 || v.intangible > 0 || v.invincible > 0) continue;
                    if (hits.Exists(h => h.victim == v)) continue;
                    var vd = GameData.Character(v);
                    // touching: bricks are solid walls (they stop a fighter ecbW from its centre, as in
                    // Physics.BlockWalls), so someone pressed against one counts, and so does standing on it
                    const double touch = 2;
                    if (v.x + vd.ecbW + touch < b.x1 || v.x - vd.ecbW - touch > b.x2 || v.y + vd.ecbH < b.y1 - touch || v.y > b.y2 + touch) continue;
                    v.brickCD = spec.brickCooldown;
                    double cx = (b.x1 + b.x2) / 2;
                    hits.Add(new HitSrc
                    {
                        attacker = own, victim = v, hb = spec.brickHit, dirSign = v.x >= cx ? 1 : -1, staleKey = "brick", instance = -2000000 - b.uid,
                        aerial = false, projectile = true, hx = SimMath.Clamp(v.x, b.x1, b.x2), hy = SimMath.Clamp(v.y + vd.ecbH / 2, b.y1, b.y2),
                    });
                }
            }

            // Loose items that break (Ralph's kart lying about): an attack or a shot that reaches one wears it down (each attack
            // once) and knocks it a little way; worn out (ProjectileDef.itemHp), it breaks.
            foreach (var it in new List<WorldItem>(w.items))
            {
                if (it.holder >= 0 || it.gone > 0) continue;
                if (it.proj == null || !GameData.Character(it.charId).projectiles.TryGetValue(it.proj, out var idef) || idef.itemHp <= 0) continue;
                var body = new Capsule { ax = it.x, ay = it.y + idef.r, bx = it.x, by = it.y + idef.r, r = idef.r };
                double dmg = 0;
                int from = 0;
                for (int ai = 0; ai < fighters.Count && dmg == 0; ai++)
                {
                    var a = fighters[ai];
                    int key = ai * 1000000 + a.moveInstance % 1000000;
                    if (it.hitKey == key) continue;
                    foreach (var h in active[ai])
                        if (!h.hb.isGrab && Overlap(h, body))
                        {
                            dmg = h.hb.dmg;
                            from = SimMath.Sign(it.x - a.x);
                            it.hitKey = key;
                            break;
                        }
                }
                if (dmg == 0)
                    foreach (var p in w.projectiles)
                    {
                        if (p.dead || it.hitKey == -1 - p.uid) continue;
                        var pdef = GameData.Character(p).projectiles[p.id];
                        if (pdef.inert || pdef.hitbox == null || pdef.hitbox.dmg <= 0 || pdef.pad > 0 || p.span > 0) continue;
                        if (!Overlap(new Capsule { ax = p.x, ay = p.y, bx = p.prevX, by = p.prevY, r = pdef.r }, body)) continue;
                        dmg = pdef.hitbox.dmg * p.power;
                        from = SimMath.Sign(p.vx);
                        it.hitKey = -1 - p.uid;
                        if (!pdef.pierce)
                        {
                            p.dead = true;
                            Projectiles.Burst(w, p, pdef);
                        }
                        break;
                    }
                if (dmg <= 0) continue;
                it.wear += dmg;
                it.vx = (from != 0 ? from : 1) * 1.5;
                it.vy = 2.2;
                it.grounded = false;
                w.events.Add(new SimEvent { type = "itemHit", port = it.owner, x = it.x, y = it.y + idef.r, id = it.kind, dmg = dmg });
                if (it.wear >= idef.itemHp) w.BreakItem(it);
            }

            // Apply hits.
            var wasHit = new HashSet<int>();
            // (one that yields: beaten by any blow landing on whoever's doing it the same moment)
            if (hits.Exists(h => h.hb != null && h.hb.yields)) hits.RemoveAll(h => h.hb != null && h.hb.yields && hits.Exists(o => o.victim == h.attacker));
            foreach (var h in hits)
            {
                var a = h.attacker;
                var v = h.victim;
                if (!h.projectile) a.hitVictims.Add(h.key);
                if (DomeStops(w, h)) { DevNote(w, h, "stopped by a bubble shield", false); continue; } // Master Chief's bubble shield is between them
                var counter = CounterActive(v);
                if (counter != null && !(counter.meleeOnly && h.projectile)) { DevNote(w, h, "countered", true); TriggerCounter(w, v, h, counter); continue; }
                bool through = h.hb != null && h.hb.unblockable; // (Cairn's Bedrock Slam: no shield stops it)
                if (IsParrying(v) && !through) { DevNote(w, h, "parried", true); ApplyParry(w, v, h); continue; }
                if (!h.projectile && Guarding(v)) { DevNote(w, h, "guarded", true); GuardHit(w, v, h); continue; }
                DevNote(w, h, IsShielding(v) && !through ? "shielded" : v.barrier > 0 ? "barrier" : "hit", true);
                if (IsShielding(v) && !through)
                {
                    ApplyShieldHit(w, v, h);
                    // a move whose follow-up comes off a shield too (the Knight's pogo bounces off anything)
                    var sm = !h.projectile && a.IsActive && a.move == h.staleKey ? Actions.MoveOf(a) : null;
                    if (sm != null && sm.onShield && sm.onHit != null && GameData.Character(a).Move(Actions.Rel(a.move, sm.onHit)) != null)
                        a.EnterStateDeferred(FState.SPECIAL, Actions.Rel(a.move, sm.onHit), true);
                    continue;
                }
                if (v.barrier > 0) { BarrierHit(w, v, h); continue; }
                ApplyDamage(w, v, h);
                wasHit.Add(v.port);
                // a move that leads on from a hit (the cheetah's pounce into its claw combo, the hawk's dive bouncing off them)
                var am = !h.projectile && a.IsActive && a.move == h.staleKey ? Actions.MoveOf(a) : null;
                if (am != null && am.onHit != null && GameData.Character(a).Move(Actions.Rel(a.move, am.onHit)) != null)
                {
                    a.EnterStateDeferred(FState.SPECIAL, Actions.Rel(a.move, am.onHit), true);
                    if (GameData.Character(a).kroakus != null) a.pullTarget = v.port; // (who his cuts are for: Kroakus.cs)
                }
                // Po's firework chair: hitting someone with it sets it off
                if (!h.projectile && a.IsActive && Actions.BoomLive(a, Actions.MoveOf(a)))
                    Actions.Boom(w, a, GameData.Character(a), Actions.MoveOf(a));
                // Perry's grappling hook hit: he's pulled to them (flying kick), still the hook (what it copies)
                if (h.pullMove != null && a.IsActive && GameData.Character(a).Move(h.pullMove) != null)
                {
                    a.EnterStateDeferred(FState.SPECIAL, h.pullMove);
                    if (h.copy != null) a.rootMove = h.copy;
                    a.pullTarget = v.port;
                }
            }

            foreach (var a in fighters) // Finn's tide takes whoever it reaches (Finn.cs)
                if (a.tide > 0 && w.TideCatch(a) is Fighter met) grabs.Add(new HitSrc { attacker = a, victim = met, key = met.port });
            // Grabs (a fighter hit this tick can neither grab nor be grabbed).
            foreach (var g in grabs)
            {
                var a = g.attacker;
                var v = g.victim;
                if (wasHit.Contains(a.port) || wasHit.Contains(v.port)) continue;
                var cg = a.state == FState.SPECIAL || a.state == FState.ATTACK ? Actions.MoveOf(a)?.cmdGrab : null; // a command grab (Freddy's lunge, the crewmate's clap)
                if ((a.state != FState.GRAB && cg == null) || v.grabPartner >= 0 || a.grabPartner >= 0) continue;
                if (v.state == FState.GRABBED || v.state == FState.THROWN) continue;
                a.hitVictims.Add(g.key);
                if (DomeStops(w, g)) continue; // (no grabbing through a bubble shield either)
                bool scare = cg != null && cg.scare != null && v.percent >= (a.percent >= cg.boostAt ? cg.pctBoosted : cg.pct);
                // a command grab on someone below its percent: just a hit (Freddy's lunge)
                if (cg != null && !scare && cg.hit != null)
                {
                    var hit = new HitSrc { attacker = a, victim = v, hb = cg.hit, key = g.key, dirSign = a.facing, staleKey = a.move, instance = a.moveInstance, hx = v.x, hy = v.y + 10, copy = a.CopyId, charge = ChargeOf(a) };
                    if (IsShielding(v)) ApplyShieldHit(w, v, hit);
                    else ApplyDamage(w, v, hit);
                    continue;
                }
                DevNote(w, g, "grabbed", true);
                v.caughtFacing = v.facing;
                ApplyGrab(w, a, v);
                // high enough percent (lower once Freddy's own is up): straight into the jumpscare. The crewmate's
                // copy grab goes into the throw he kept, and that throw is what they'll copy back.
                if (scare)
                {
                    var adef = GameData.Character(a);
                    bool copiedThrow = cg.scare == "copied";
                    string into = copiedThrow ? a.copied : Actions.Rel(a.move, cg.scare);
                    if (into != null && adef.Move(into) != null)
                    {
                        Actions.EnterThrowMove(a, v, adef, into, true, !copiedThrow);
                        v.EnterStateDeferred(FState.THROWN);
                    }
                }
            }

            Projectiles.RemoveDead(w);
            Projectiles.FlushBursts(w);

            // Pummels & throws queued by the state machine this tick.
            foreach (var pm in w.pendingPummels)
            {
                var a = fighters[pm.attacker];
                var v = fighters[pm.victim];
                double dmg = pm.dmg * (w.PlayerCount == 2 ? Mech.ONE_V_ONE_DAMAGE_MULT : 1) * (w.MarkOn(v)?.markDmg ?? 1) * SimWorld.TierMult(a, GameData.Character(a));
                dmg = SimMath.JsRound(dmg * 10) / 10;
                v.percent = Math.Min(999, v.percent + dmg);
                v.stats.damageTaken += dmg;
                a.stats.damageDealt += dmg;
                a.hitlag = v.hitlag = HitlagFrames(dmg, 1);
                w.events.Add(new SimEvent { type = "hit", port = v.port, attacker = a.port, x = v.x, y = v.y + 8, dmg = dmg, hitlag = a.hitlag, pummel = true,
                    move = a.move, moveChar = a.charId, grounded = v.grounded, dir = a.facing });
            }
            w.pendingPummels.Clear();
            foreach (var t in w.pendingThrows)
            {
                var a = fighters[t.attacker];
                var v = fighters[t.victim];
                var tm = GameData.Character(a).Move(t.move);
                var th = tm.throwData;
                double kbx = t.assisted ? tm.duo.kb : 1, dmgx = t.assisted ? tm.duo.dmg : 0;
                a.stats.throws++;
                a.grabPartner = -1;
                v.grabPartner = -1;
                if (!th.releaseStay)
                {
                    v.x = a.x + a.facing * (th.releaseX ?? 9);
                    v.y = a.y + (th.releaseY ?? 6) + th.releaseVh * GameData.Character(v).height;
                }
                v.grounded = false;
                v.groundId = -1;
                var hb = new HitboxDef { dmg = th.dmg + th.dmgPerPercent * v.percent + dmgx, angle = th.angle, bkb = th.bkb * kbx, kbg = th.kbg * kbx, fkb = 0, hitlag = 1, sdi = 0, shieldDmg = 0 };
                // a Circuit Breaker's last throw on someone who was over its killAt percent when it began: sent off for a KO
                // (whatever the LAUNCH RATE rule)
                if (th.killAt > 0 && v.breakerPct >= th.killAt)
                {
                    hb.bkb = Mech.BREAKER_KILL_KB / Math.Max(0.1, w.launchRate);
                    hb.kbg = 0;
                }
                ApplyDamage(w, v, new HitSrc
                {
                    attacker = a, victim = v, hb = hb, dirSign = a.facing, staleKey = t.move, instance = a.moveInstance, throwing = true,
                    hx = v.x, hy = v.y + 6, copy = a.Qualified(a.rootMove ?? t.move),
                });
                // a down throw slams them into the floor (on the ground): its burst at their feet
                if (a.grounded && (a.rootMove ?? t.move).EndsWith("dthrow"))
                    w.events.Add(new SimEvent { type = "floorSlam", port = v.port, attacker = a.port, x = v.x, y = a.y, kb = 3, dir = a.facing });
                if (th.cage > 0) v.cageTimer = th.cage; // Mr. Monopoly's jail cell, flying off with them in it
                // Freddy's jumpscare: they come away wearing an animatronic mask that keeps hurting.
                if (th.maskFrames > 0)
                {
                    v.maskTimer = th.maskFrames;
                    v.maskBy = a.port;
                    v.maskDps = th.maskDps;
                    w.events.Add(new SimEvent { type = "masked", port = v.port, attacker = a.port, x = v.x, y = v.y + GameData.Character(v).height });
                }
                // The Lego man's down throw: no launch, they're stuck in the floor where they stand, longer the more
                // damage they have, mashing out (more presses at a higher percent).
                if (th.bury > 0 && a.grounded)
                {
                    v.pendingLaunch = null;
                    v.hitstun = 0;
                    v.tumble = false;
                    v.kbx = v.kby = v.vx = v.vy = 0;
                    v.y = a.y;
                    v.grounded = true;
                    v.groundId = a.groundId;
                    v.EnterStateDeferred(FState.BURIED);
                    v.subState = Math.Min(360, th.bury + (int)(v.percent * th.buryPerPercent));
                    v.chuteMash = 3 + (int)(v.percent / 8);
                    w.events.Add(new SimEvent { type = "bury", port = v.port, attacker = a.port, x = v.x, y = v.y });
                }
                // Perry's up throw: no launch, a parachute instead. It lifts them th.chute x their height,
                // then they drift down; the higher their percent, the more presses to get free.
                if (th.chute > 0)
                {
                    v.pendingLaunch = null;
                    v.hitstun = 0;
                    v.tumble = false;
                    v.kbx = v.kby = v.vx = v.vy = 0;
                    v.chuteRise = th.chute * GameData.Character(v).height;
                    v.chuteMash = 3 + (int)(v.percent / 10);
                    v.EnterStateDeferred(FState.CHUTE);
                    w.events.Add(new SimEvent { type = "chute", port = v.port, attacker = a.port, x = v.x, y = v.y + GameData.Character(v).height });
                }
            }
            w.pendingThrows.Clear();
        }
    }
}
