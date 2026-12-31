// =============================================================================
// CpuBrain.cs - how a CPU fights (the other half of CpuController.cs, which keeps its recovery, ledge and training parts).
//
// It plays by what a move really does, not by a list of habits: it looks at where the rival is (as it saw them a moment
// ago: SkillOf's `delay`), works out where they'll be over the next frames (Path), and tests every attack it could start now
// - tilts, smashes, a grab, an aerial out of a jump, a special (CharacterDef.cpu: data/cpu.json, where each one reaches) -
// against that. The best one that would touch them is what it does; with none that would, it moves (Steer). So every fighter
// on the roster, and any added later, is played with their own reach and speed.
//
// The levels differ in what a person's skill differs in (SkillOf): how late they see things, how often they decide, how
// often they pick the wrong move or swing at nothing, and how often they shield, guard the edge, follow up a hit and use
// their supers well. Nothing here is out of a player's reach: it only ever presses buttons.
//
// Deterministic: its own random numbers, and it never writes the world.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    // Where a special or a super is worth using (data/cpu.json; made by tools/ai, measured in the game's own rules).
    public class CpuUse
    {
        public string use = "hit";     // "hit": it hits someone standing min..max ahead; "setup": it hits nobody by itself (a trade,
                                       // a stance, a heal, a rage): used with room to; "trap": left on the floor near them
        public double min, max;        // how far ahead (units, middle to middle)
        public double at, per;         // the frame it lands on at `min`, and how many more frames for each unit further
        public double dmg, kb;         // what it does to someone at 60%
        public bool air;               // reaches someone off the ground, above
        public static CpuUse From(object o) => new CpuUse
        {
            use = Json.Str(o, "use") ?? "hit", min = Json.Num(o, "min"), max = Json.Num(o, "max"), at = Json.Num(o, "at"),
            per = Json.Num(o, "per"), dmg = Json.Num(o, "dmg"), kb = Json.Num(o, "kb"), air = Json.Num(o, "air") > 0,
        };
    }

    public partial class CpuController
    {
        // ---- Skill ---------------------------------------------------------------------------------------------------------
        struct Skill
        {
            public int delay;       // sees a rival as they were this many frames ago (a person's own is about 12 to 15; the top levels guess well)
            public int think;       // frames between two decisions
            public double noise;    // how wrong its opinion of a move can be
            public double wild;     // chance a decision is just any attack
            public double guard;    // chance it answers an attack it sees coming
            public double parry;    // chance it lets go of its shield just as a blow lands: a perfect shield
            public double edge;     // chance it goes after someone knocked off the stage
            public double super;    // how well it picks the moment for a super (else: whenever)
            public double press;    // how much it pushes forward instead of waiting
        }

        static readonly Skill[] Skills =
        {
            new Skill(),
            new Skill { delay = 30, think = 42, noise = 24, wild = 0.60, guard = 0.03, parry = 0, edge = 0.00, super = 0.0, press = 0.35 },
            new Skill { delay = 26, think = 34, noise = 21, wild = 0.48, guard = 0.07, parry = 0, edge = 0.00, super = 0.1, press = 0.42 },
            new Skill { delay = 23, think = 27, noise = 18, wild = 0.36, guard = 0.13, parry = 0.04, edge = 0.05, super = 0.2, press = 0.50 },
            new Skill { delay = 20, think = 21, noise = 15, wild = 0.26, guard = 0.20, parry = 0.08, edge = 0.22, super = 0.35, press = 0.56 },
            new Skill { delay = 17, think = 16, noise = 12, wild = 0.17, guard = 0.29, parry = 0.14, edge = 0.40, super = 0.5, press = 0.62 },
            new Skill { delay = 14, think = 12, noise = 9, wild = 0.10, guard = 0.40, parry = 0.22, edge = 0.56, super = 0.65, press = 0.68 },
            new Skill { delay = 11, think = 8, noise = 6, wild = 0.05, guard = 0.52, parry = 0.32, edge = 0.70, super = 0.8, press = 0.74 },
            new Skill { delay = 8, think = 5, noise = 4, wild = 0.02, guard = 0.64, parry = 0.44, edge = 0.84, super = 0.9, press = 0.80 },
            new Skill { delay = 6, think = 2, noise = 2, wild = 0.00, guard = 0.76, parry = 0.56, edge = 0.95, super = 1.0, press = 0.86 },
        };
        Skill SkillOf => Skills[Math.Max(1, Math.Min(9, level))];

        // ---- What it sees --------------------------------------------------------------------------------------------------
        // Everyone as they were on each of the last frames.
        struct Seen
        {
            public bool on, grounded;
            public double x, y, vx, vy, kbx, kby, percent, shield;
            public FState state;
            public int frame, inst, stun, intangible, facing;
            public string move;
            public bool charging;
        }
        const int Memory = 32;
        Seen[][] memory;
        int now;

        void Watch(SimWorld w)
        {
            if (memory == null || memory.Length != w.fighters.Count)
            {
                memory = new Seen[w.fighters.Count][];
                for (int i = 0; i < memory.Length; i++) memory[i] = new Seen[Memory];
            }
            now = (now + 1) % Memory;
            for (int i = 0; i < memory.Length; i++) memory[i][now] = Look(w.fighters[i]);
        }

        static Seen Look(Fighter f) => new Seen
        {
            on = f.IsActive && f.state != FState.KO && f.state != FState.ELIMINATED, grounded = f.grounded, x = f.x, y = f.y, vx = f.vx, vy = f.vy,
            kbx = f.kbx, kby = f.kby, percent = f.percent, shield = f.shieldHP, state = f.state, frame = f.stateFrame, inst = f.moveInstance,
            stun = f.hitstun + f.hitlag, intangible = Math.Max(f.intangible, f.invincible), facing = f.facing, move = f.move, charging = f.charging,
        };

        // As it saw them (before it has watched that long: as they are).
        Seen See(Fighter f)
        {
            var s = memory[f.port][(now - SkillOf.delay + Memory * 2) % Memory];
            return s.on ? s : Look(f);
        }

        // ---- Where they'll be ----------------------------------------------------------------------------------------------
        const int Ahead = 48;
        readonly double[] foeX = new double[Ahead + 1], foeY = new double[Ahead + 1];
        readonly double[] myX = new double[Ahead + 1], myY = new double[Ahead + 1];

        static double FloorUnder(SimWorld w, double x, double y)
        {
            double best = double.NegativeInfinity;
            foreach (var s in w.Stage.surfaces)
                if (x >= s.x1 && x <= s.x2 && s.y <= y + 1 && s.y > best) best = s.y;
            return best;
        }

        // Their next frames from how they were seen, carried on as they were going (`late`: how old the sight is).
        void Path(SimWorld w, Fighter f, Seen s, int late, double[] px, double[] py)
        {
            var def = GameData.Character(f);
            double x = s.x, y = s.y, vx = s.vx, vy = s.vy, kx = s.kbx, ky = s.kby;
            bool up = !s.grounded;
            bool held = s.state == FState.LEDGE_HANG || s.state == FState.LEDGE_CATCH || s.state == FState.GRABBED || s.state == FState.RESPAWN || s.state == FState.BURIED;
            for (int t = -late; t <= Ahead; t++)
            {
                if (t >= 0) { px[t] = x; py[t] = y; }
                if (held) continue;
                if (up)
                {
                    double floor = FloorUnder(w, x, y);
                    double k = SimMath.Hypot(kx, ky);
                    if (k > 0) { double n = Math.Max(0, k - Mech.LAUNCH_DECAY); kx *= n / k; ky *= n / k; }
                    vy = Math.Max(-def.maxFall, vy - def.gravity);
                    x += vx + kx;
                    y += vy + ky;
                    if (y <= floor && vy + ky <= 0) { y = floor; up = false; vx *= 0.5; }
                }
                else
                {
                    vx *= t < 6 ? 0.985 : 0.9; // (they may stop, or turn)
                    x += vx;
                }
            }
        }

        // Its own next frames in the air from here, drifting `drift` (-1..1).
        void MyPath(SimWorld w, Fighter me, CharacterDef def, double y0, double vy0, double drift, int from)
        {
            double x = me.x, y = y0, vx = me.vx, vy = vy0;
            for (int t = 0; t <= Ahead; t++)
            {
                myX[t] = x;
                myY[t] = y;
                if (t < from) { x += vx * 0.9; continue; } // (the jump squat)
                double want = drift * def.airSpeed;
                vx = SimMath.Approach(vx, want, def.airAccelBase + def.airAccelAdd);
                vy = Math.Max(-def.maxFall, vy - def.gravity);
                x += vx;
                y += vy;
                double floor = FloorUnder(w, x, Math.Max(y, y0));
                if (y < floor && vy < 0) y = floor;
            }
        }

        // ---- What each attack would do ---------------------------------------------------------------------------------------
        struct Option
        {
            public double score;
            public string name;
            public int wait;         // frames before the button (an aerial further into a jump)
            public bool lands;
            public double drift;
            public bool full;        // out of a full hop
        }
        readonly List<Option> options = new List<Option>();
        readonly List<string> lately = new List<string>(); // the last few it used: a mix, never the same one over and over

        static double Width(CharacterDef d) => Math.Max(3, d.ecbW * 0.5);

        // The frame of `m`, started in `start` frames facing `face`, that first touches them (-1: none), and the box.
        int Touches(MoveDef m, int start, int face, double[] ax, double[] ay, double slide, CharacterDef foe, out HitboxDef with)
        {
            with = null;
            double hw = Width(foe), h = foe.height;
            foreach (var hb in m.hitboxes)
            {
                if (hb.full) continue;
                int first = hb.start, last = Math.Min(hb.end, hb.start + 12);
                for (int fr = first; fr <= last; fr += 2)
                {
                    int t = start + fr;
                    if (t > Ahead) break;
                    if (with != null && t >= start + with.start) break;
                    double bx = ax[t] + (hb.x + slide * Math.Min(fr, 16)) * face, by = ay[t] + hb.y;
                    double dx = Math.Max(0, Math.Abs(bx - foeX[t]) - hw);
                    double dy = by < foeY[t] ? foeY[t] - by : by > foeY[t] + h ? by - foeY[t] - h : 0;
                    if (dx * dx + dy * dy > hb.r * hb.r)
                    {
                        if (!hb.x2.HasValue && !hb.y2.HasValue) continue;
                        double ex = ax[t] + (hb.x2 ?? hb.x) * face, ey = ay[t] + (hb.y2 ?? hb.y);
                        dx = Math.Max(0, Math.Abs(ex - foeX[t]) - hw);
                        dy = ey < foeY[t] ? foeY[t] - ey : ey > foeY[t] + h ? ey - foeY[t] - h : 0;
                        if (dx * dx + dy * dy > hb.r * hb.r) continue;
                    }
                    with = hb;
                    break;
                }
            }
            return with == null ? -1 : start + with.start;
        }

        // Would that launch take them out? (How far it carries them its way, against how far the blast zone is.)
        static bool Kills(SimWorld w, double x, double y, double kb, double angle, int away, CharacterDef foe)
        {
            double v = kb * Mech.LAUNCH_SPEED_MULT, a = angle * Math.PI / 180;
            double far = v * v / (2 * Mech.LAUNCH_DECAY) * 0.8;
            var b = w.Stage.blast;
            double dx = SimMath.Cos(a) * far * away, dy = SimMath.Sin(a) * far * 0.8;
            return x + dx > b.right || x + dx < b.left || y + dy > b.top || y + dy < b.bottom;
        }

        static readonly string[] Throws = { "bthrow", "fthrow", "uthrow", "dthrow" };

        // The throw that would knock out whoever it has hold of (null: none would).
        string Finisher(SimWorld w, Fighter me)
        {
            var v = me.grabPartner >= 0 && me.grabPartner < w.fighters.Count ? w.fighters[me.grabPartner] : null;
            return v == null ? null : Finisher(w, me, me.x, me.y, v.percent, GameData.Character(v));
        }

        static string Finisher(SimWorld w, Fighter me, double x, double y, double percent, CharacterDef foe)
        {
            var def = GameData.Character(me);
            foreach (var n in Throws)
            {
                var th = def.Move(Actions.Gear(me, n))?.throwData;
                if (th == null || th.kbg <= 0) continue;
                double kb = Combat.ComputeKnockback(0, th.bkb, th.kbg, percent + th.dmg, th.dmg, foe.weight);
                if (n == "uthrow") kb = Combat.UpThrowLift(kb, new HitboxDef { angle = th.angle, kbg = th.kbg, bkb = th.bkb }, n, percent);
                if (Kills(w, x, y, kb, th.angle, me.facing, foe)) return n;
            }
            return null;
        }

        // Briggs with someone in his crate: a throw that would finish them at once, else off to the nearer edge with them (as long as
        // they'd stay in it), and out there with them. Up or into the ground when it's all the same.
        int cargoFor = -1;
        F CargoOption(SimWorld w, Fighter me, CharacterDef def)
        {
            var c = def.Move(me.move)?.carry;
            var v = Actions.Partner(w, me);
            if (c == null || v == null || me.stateFrame < c.from) { cargoFor = -1; return new F(); }
            var foe = GameData.Character(v);
            F Go(string way) => way == "up" ? new F(0, 0, 0, 0, 1) : way == "down" ? new F(0, 0, 0, 0, -1) : new F(0, 0, 0, way == "back" ? -me.facing : me.facing, 0);
            bool Out(string id, int side)
            {
                var th = def.Move(id)?.throwData;
                return th != null && Kills(w, me.x, me.y, Combat.ComputeKnockback(0, th.bkb, th.kbg, v.percent + th.dmg, th.dmg, foe.weight), th.angle, side, foe);
            }
            if (level >= 4)
            {
                if (Out(c.forward, me.facing)) return Go("forward");
                if (Out(c.back, me.facing)) return Go("back");
                if (Out(c.up, me.facing)) return Go("up");
            }
            if (cargoFor < 0) cargoFor = rng.Int(20, 50 + level * 8);
            Bounds(w, out double l, out double r, out double _);
            int side = me.x > (l + r) / 2 ? 1 : -1;
            double edge = side > 0 ? r - me.x : me.x - l;
            if (cargoFor-- > 0 && edge > 16 && me.grabTimer > 24) return new F(side * 0.9, 0);
            cargoFor = -1;
            if (edge < 40) return Go(me.facing == side ? "forward" : "back");
            return Go(!me.grounded || rng.Chance(0.5) ? "up" : c.down != null && rng.Chance(0.6) ? "down" : "forward");
        }

        // A special of his that catches a blow and answers it (Kroakus' smoke, Scourge's riposte): its button, if he has one now.
        static CounterSpec Catcher(Fighter me, CharacterDef def, out string slot)
        {
            foreach (var n in SpecialMoves)
            {
                var c = def.Move(Actions.Gear(me, n))?.counter;
                if (c != null) { slot = n; return c; }
            }
            if (me.grounded && def.Move("dtilt")?.counter is CounterSpec low) { slot = "dtilt"; return low; } // (Kurenai's parry)
            slot = null;
            return null;
        }
        static F SpecialWay(Fighter me, string slot) =>
            slot == "dtilt" ? new F(0, -0.6, Btn.Attack) : slot == "dspecial" ? new F(0, -1, Btn.Special) : slot == "uspecial" ? new F(0, 1, Btn.Special) : slot == "sspecial" ? new F(me.facing, 0, Btn.Special) : new F(0, 0, Btn.Special);

        // The whole string a jab starts: each one after it is worth a little less (they may get away).
        static double JabString(CharacterDef def, MoveDef m)
        {
            double sum = 0, k = 1;
            for (int i = 0; m != null && i < 5; i++)
            {
                sum += Damage(m) * k;
                k *= 0.8;
                m = m.next != null ? def.Move(m.next) : null;
            }
            return Math.Min(sum, 14);
        }

        double Worth(SimWorld w, Fighter me, Fighter opp, Seen s, CharacterDef foe, string name, double dmg, double kb, double angle, int t, double total, int away, bool grab, int stuck, bool through = false)
        {
            if (s.intangible > t + SkillOf.delay) return -50;
            bool shielding = !through && (s.state == FState.SHIELD || s.state == FState.SHIELD_STUN); // (through: a blow no shield stops)
            double v = grab ? (shielding ? 26 : 14) : Math.Min(dmg, 22) * 0.9 * (shielding ? 0.25 : 1);
            if (!grab && !shielding && Kills(w, foeX[Math.Min(t, Ahead)], foeY[Math.Min(t, Ahead)], kb, angle, away, foe)) v += name == "fsmash" && level < 8 ? 38 - (8 - level) * 6 : 38; // (the middle levels don't live off it)
            else if (name.EndsWith("smash") && stuck < t) v -= 8;   // (a smash that wouldn't finish them is a risk for little)
            else if (name.EndsWith("tilt")) v += 3;                 // (quick, safe, and sets up the next)
            if (name == "dair" && foeY[Math.Min(t, Ahead)] > me.y + 2 && me.grounded) v -= 5;
            if (grab && s.percent > 80 && Finisher(w, me, me.x, me.y, s.percent, foe) != null) v += 20; // (a throw to finish them with)
            v -= stuck >= t ? -9 : t * 0.45;              // sure to land, or slow enough to be seen coming
            v -= Math.Max(0, total - t) * 0.09;           // what a miss would cost
            Bounds(w, out double l, out double r, out double _);
            double edge = away > 0 ? r - s.x : s.x - l;
            if (!grab && edge < 40 && SimMath.Cos(angle * Math.PI / 180) > 0.3) v += 4; // (off the stage with them)
            if (name == "dair" && me.charId == "kroakus") v -= 2.5; // (the slam leaves him open if it's seen coming)
            foreach (var n in lately) if (n == name) v -= 4;
            if (name == "fsmash" && level < 8 && w.frame - smashedAt < (8 - level) * 90) v -= 16;
            return v + (rng.Next() - 0.5) * 2 * SkillOf.noise;
        }

        static bool Buries(MoveDef m) // (stuck in the ground: a free blow after it)
        {
            foreach (var hb in m.hitboxes) if (hb.bury > 0) return true;
            return false;
        }

        static bool Unblockable(MoveDef m)
        {
            foreach (var hb in m.hitboxes) if (hb.unblockable) return true;
            return false;
        }

        static double Damage(MoveDef m)
        {
            double sum = 0;
            int seen = int.MinValue;
            double most = 0;
            foreach (var hb in m.hitboxes)
            {
                if (hb.group != seen) { sum += most; most = 0; seen = hb.group; }
                most = Math.Max(most, hb.dmg);
            }
            return sum + most;
        }

        void Try(SimWorld w, Fighter me, Fighter opp, Seen s, CharacterDef def, CharacterDef foe, string name, int start, int face, double[] ax, double[] ay,
            double slide, int stuck, int wait, double drift, bool full)
        {
            var m = def.Move(Actions.Gear(me, name));
            if (m != null && m.hitboxes.Count == 0) m = Thrown(def, m);
            if (m == null || m.hitboxes.Count == 0) return;
            int t = Touches(m, start + wait, face, ax, ay, slide, foe, out var hb);
            if (t < 0) return;
            double dmg = name == "jab1" ? JabString(def, m) : Damage(m), kb = Combat.ComputeKnockback(hb.fkb, hb.bkb, hb.kbg, s.percent, dmg, foe.weight);
            options.Add(new Option
            {
                score = Worth(w, me, opp, s, foe, name, dmg, kb, hb.angle, t, start + wait + m.total, face, hb.isGrab, stuck),
                name = name, wait = wait, lands = true, drift = drift, full = full,
            });
        }

        // An attack that hits only with what it throws (Scourge's anchor up and down airs, Kaiser's flashbang, Briggs' dynamite),
        // as boxes along the way that thing flies: judged like any other blow.
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MoveDef, MoveDef> thrown = new System.Runtime.CompilerServices.ConditionalWeakTable<MoveDef, MoveDef>();
        static MoveDef Thrown(CharacterDef def, MoveDef m)
        {
            if (thrown.TryGetValue(m, out var made)) return made;
            made = new MoveDef { total = m.total };
            if (def.kroakus != null && m == def.Move("dair") && def.Move(def.kroakus.dropSlam) is MoveDef slam && slam.hitboxes.Count > 0)
            {
                // his chain straight down: whoever's under him, further down the later it is, by the slam that follows it
                for (int at = 0; at < 12; at += 2)
                {
                    var b = slam.hitboxes[0].Scaled(1);
                    b.start = def.kroakus.dropAt + at; b.end = b.start + 1; b.group = 0;
                    b.x = 0; b.y = -4 * at - 4; b.r = 5;
                    made.hitboxes.Add(b);
                }
            }
            foreach (var e in m.events)
            {
                if (e.t != "proj" || e.id == null || !def.projectiles.TryGetValue(e.id, out var p)) continue;
                int side = e.flip ? -1 : 1, life = Math.Min(p.life, 24);
                void Box(HitboxDef hit, int at)
                {
                    if (hit == null || hit.dmg <= 0) return;
                    var b = hit.Scaled(1);
                    b.start = e.f + at; b.end = b.start + 1; b.group = 0;
                    b.x = (e.x ?? 0) + side * p.speed * at;
                    b.y = (e.y ?? 0) + p.vy * at - 0.5 * p.gravity * at * at;
                    b.r = Math.Max(hit.r, p.r);
                    made.hitboxes.Add(b);
                }
                for (int at = 0; at < life; at += 2) Box(p.hitbox, at);
                if (p.fuse && p.burst != null && def.projectiles.TryGetValue(p.burst, out var blast)) Box(blast.hitbox, life);
            }
            thrown.Add(m, made);
            return made;
        }

        readonly double[] standX = new double[Ahead + 1], standY = new double[Ahead + 1];

        // Everything it could start this moment that would touch them.
        void Consider(SimWorld w, Fighter me, Fighter opp, Seen s, CharacterDef def, int stuck)
        {
            options.Clear();
            var foe = GameData.Character(opp);
            int dir = foeX[4] >= me.x ? 1 : -1;
            bool shield = me.state == FState.SHIELD;
            if (me.grounded)
            {
                bool moving = me.state == FState.DASH || me.state == FState.RUN;
                for (int t = 0; t <= Ahead; t++) { standX[t] = me.x + (moving ? Math.Min(t, 14) * me.vx * 0.45 : Math.Min(t, 5) * me.vx * 0.5); standY[t] = me.y; }
                if (shield)
                    Try(w, me, opp, s, def, foe, "grab", 2, me.facing, standX, standY, 0, stuck, 0, 0, false);
                else if (moving)
                {
                    if (dir == me.facing)
                    {
                        Try(w, me, opp, s, def, foe, "dashAttack", 1, dir, standX, standY, 0.5, stuck, 0, 0, false);
                        Try(w, me, opp, s, def, foe, "grab", 1, dir, standX, standY, 0, stuck, 0, 0, false);
                    }
                }
                else
                {
                    if (dir == me.facing)
                    {
                        Try(w, me, opp, s, def, foe, "jab1", 1, dir, standX, standY, 0, stuck, 0, 0, false);
                        Try(w, me, opp, s, def, foe, "grab", 1, dir, standX, standY, 0, stuck, 0, 0, false);
                    }
                    Try(w, me, opp, s, def, foe, "ftilt", 1, dir, standX, standY, 0, stuck, 0, 0, false);
                    Try(w, me, opp, s, def, foe, "utilt", 1, me.facing, standX, standY, 0, stuck, 0, 0, false);
                    Try(w, me, opp, s, def, foe, "dtilt", 1, me.facing, standX, standY, 0, stuck, 0, 0, false);
                    Try(w, me, opp, s, def, foe, "fsmash", 1, dir, standX, standY, 0, stuck, 0, 0, false);
                    Try(w, me, opp, s, def, foe, "usmash", 1, me.facing, standX, standY, 0, stuck, 0, 0, false);
                    Try(w, me, opp, s, def, foe, "dsmash", 1, me.facing, standX, standY, 0, stuck, 0, 0, false);
                }
                // an aerial out of a jump
                int squat = (int)Mech.JUMP_SQUAT + 1;
                double gap = foeX[14] - me.x, reach = def.airSpeed * 16 + 22;
                if (Math.Abs(gap) < reach && foeY[14] - me.y > -30)
                {
                    double drift = Math.Abs(gap) < 7 ? 0 : Math.Sign(gap) * Math.Min(1, Math.Abs(gap) / 16);
                    bool high = foeY[14] - me.y > 16;
                    MyPath(w, me, def, me.y, high ? def.fullHop : def.shortHop, drift, squat);
                    foreach (int wait in high ? HighWaits : LowWaits) Aerials(w, me, opp, s, def, foe, squat, stuck, wait, drift, high);
                }
                if (!shield) Specials(w, me, opp, s, def, foe, stuck);
            }
            else if (me.state == FState.AIR || (me.state == FState.TUMBLE && me.hitstun <= 0))
            {
                double gap = foeX[8] - me.x, drift = Math.Abs(gap) < 5 ? 0 : Math.Sign(gap);
                MyPath(w, me, def, me.y, me.vy + me.kby, drift, 0);
                foreach (int wait in AirWaits) Aerials(w, me, opp, s, def, foe, 0, stuck, wait, drift, false);
            }
        }
        static readonly int[] LowWaits = { 1, 7, 13 }, HighWaits = { 1, 7, 13, 19 }, AirWaits = { 0, 3, 7 };
        static readonly string[] AirMoves = { "nair", "fair", "bair", "uair", "dair" };

        void Aerials(SimWorld w, Fighter me, Fighter opp, Seen s, CharacterDef def, CharacterDef foe, int start, int stuck, int wait, double drift, bool full)
        {
            foreach (var n in AirMoves) Try(w, me, opp, s, def, foe, n, start, me.facing, myX, myY, 0, stuck, wait, drift, full);
        }

        static readonly string[] SpecialMoves = { "nspecial", "sspecial", "uspecial", "dspecial" };
        void Specials(SimWorld w, Fighter me, Fighter opp, Seen s, CharacterDef def, CharacterDef foe, int stuck)
        {
            if (def.cpu == null) return;
            bool moving = me.state == FState.DASH || me.state == FState.RUN;
            foreach (var n in SpecialMoves)
            {
                if (!def.cpu.TryGetValue(n, out var u) || u.use != "hit" || (moving && n == "nspecial") || !Wants(me, def, n)) continue;
                var m = def.Move(Actions.Gear(me, n));
                if (m == null) continue;
                bool full = def.finn != null && n == "nspecial" && me.belly > 0; // (Finn with a shot in his belly: it comes back harder)
                if (full) u = new CpuUse { min = 12, max = 150, at = 15, per = 0.3, dmg = me.belly, kb = 60 + me.belly * 3 };
                else if (def.finn != null && n == "nspecial" && level >= 6) { if (rng.Chance(0.5)) continue; } // (the squirt is only a nudge)
                int t = Reaches(me, u, n == "sspecial" ? 0 : me.facing);
                if (t < 0) continue;
                options.Add(new Option { score = (full ? 8 : Buries(m) ? 4 : 0) + Worth(w, me, opp, s, foe, n, u.dmg, u.kb * (0.55 + s.percent / 133), 40, t, Math.Max(t + 12, m.total), me.facing, false, stuck, Unblockable(m)) - (m.faceAway ? 9 : 0) - (n == "uspecial" ? 5 : 0), name = n, lands = true });
            }
        }

        // The frame a special (its CpuUse) would reach them on: -1 out of its range, or to the wrong side (`face`; 0: either).
        int Reaches(Fighter me, CpuUse u, int face)
        {
            int t = (int)u.at;
            for (int i = 0; i < 2; i++)
            {
                int k = Math.Min(t, Ahead);
                double dx = foeX[k] - me.x, adx = Math.Abs(dx), dy = foeY[k] - me.y;
                if (face != 0 && dx * face < 0 && adx > 4) return -1;
                if (adx > u.max || adx < u.min - 4) return -1;
                if (dy < -8 || dy > (u.air ? 26 : 9)) return -1;
                t = (int)(u.at + u.per * Math.Max(0, adx - u.min));
            }
            return t;
        }

        // How it presses the one it chose.
        F Press(Fighter me, Option o)
        {
            int dir = foeX[4] >= me.x ? 1 : -1;
            lately.Add(o.name);
            if (lately.Count > 5) lately.RemoveAt(0);
            queue = new List<F>();
            if (o.name == "fsmash") smashedAt = clock;
            switch (o.name)
            {
                case "jab1":
                    jabOn = rng.Chance(0.35 + level * 0.07); // (the rest of the string, if it lands: During)
                    return new F(0, 0, Btn.Attack);
                case "dashAttack": return new F(dir, 0, Btn.Attack);
                case "ftilt": return new F(dir * 0.6, 0, Btn.Attack);
                case "utilt": return new F(0, 0.6, Btn.Attack);
                case "dtilt": return new F(0, -0.6, Btn.Attack);
                case "fsmash": return new F(dir, 0, Btn.Attack | Btn.Special);
                case "usmash": return new F(0, 1, Btn.Attack | Btn.Special);
                case "dsmash": return new F(0, -1, Btn.Attack | Btn.Special);
                case "grab": return me.state == FState.SHIELD ? new F(0, 0, Btn.Shield | Btn.Grab) : new F(0, 0, Btn.Grab);
                case "nspecial":
                    if (Holds(me, "nspecial")) queue = Repeat(new F(0, 0, Btn.Special), 14 + rng.Int(0, 10));
                    return new F(0, 0, Btn.Special);
                case "sspecial":
                    if (GameData.Character(me).cairn != null) queue = Repeat(new F(dir, 0, Btn.Special), rng.Int(0, 40)); // (the longer, the bigger the shard)
                    return new F(dir, 0, Btn.Special);
                case "uspecial":
                    queue = Repeat(new F(dir * 0.3, 1), 10);
                    return new F(0, 1, Btn.Special);
                case "dspecial": return new F(0, -1, Btn.Special);
            }
            F hit;
            switch (o.name)
            {
                case "fair": hit = new F(o.drift, 0, 0, me.facing, 0); break;
                case "bair": hit = new F(o.drift, 0, 0, -me.facing, 0); break;
                case "uair": hit = new F(o.drift, 0, 0, 0, 1); break;
                case "dair": hit = new F(o.drift, 0, 0, 0, -1); break;
                default: hit = new F(0, 0, Btn.Attack); break;
            }
            if (me.grounded)
            {
                // the jump (held for a full one), then the button as far into it as it was worked out to land
                int squat = (int)Mech.JUMP_SQUAT + 1, n = squat + o.wait;
                for (int i = 1; i < n; i++) queue.Add(new F(o.drift, 0, o.full || i < 2 ? Btn.Jump : 0));
                queue.Add(hit);
                queue.AddRange(Repeat(new F(o.drift, 0), 8));
                return new F(o.drift * 0.6, 0, Btn.Jump);
            }
            if (o.wait > 0)
            {
                queue = Repeat(new F(o.drift, 0), o.wait - 1);
                queue.Add(hit);
                return new F(o.drift, 0);
            }
            queue = Repeat(new F(o.drift, 0), 4);
            return hit;
        }

        static bool Holds(Fighter me, string move)
        {
            var m = GameData.Character(me).Move(Actions.Gear(me, move));
            return m != null && m.HasCharge;
        }

        // ---- What's coming at it ----------------------------------------------------------------------------------------------
        int answered = -1;          // the last attack it has made up its mind about
        readonly List<int> shotsSeen = new List<int>();

        // Will the attack it sees `f` in the middle of reach it? In how many frames from now, until when, and is it a grab.
        bool Incoming(SimWorld w, Fighter me, CharacterDef def, Fighter f, Seen seen, out int at, out int end, out bool grab)
        {
            at = -1; end = 0; grab = false;
            var m = GameData.Character(f).Move(seen.move);
            if (m == null || m.hitboxes.Count == 0 || seen.charging) return false;
            int late = SkillOf.delay;
            Path(w, f, seen, late, thX, thY);
            double hw = Width(def);
            foreach (var hb in m.hitboxes)
                for (int fr = hb.start; fr <= hb.end; fr++)
                {
                    int t = fr - seen.frame - late;
                    if (t < 1 || t > 16) continue;
                    double bx = thX[t] + hb.x * seen.facing, by = thY[t] + hb.y;
                    double ex = Math.Max(0, Math.Abs(bx - me.x) - hw), ey = by < me.y ? me.y - by : by > me.y + def.height ? by - me.y - def.height : 0;
                    if (ex * ex + ey * ey > (hb.r + 1.5) * (hb.r + 1.5)) continue;
                    if (at < 0 || t < at) { at = t; grab = hb.isGrab; }
                    end = Math.Max(end, Math.Min(t + hb.end - fr, 24));
                }
            return at >= 0;
        }

        // ---- The shield, put up before the blow ---------------------------------------------------------------------------------
        // Most attacks land sooner than anyone can see them coming, so a player shields when one is likely: someone dropping in on
        // them, or right beside them while they aren't busy themselves. Then they watch from behind it, and the better ones let go
        // as the blow lands (a perfect shield, Combat.ApplyParry).
        int wary;               // frames left of holding it up
        int waryOf = -1;        // the approach it has made up its mind about (their port and when they left the ground, or came near)
        int read = -1;          // the attack it has decided whether to parry
        bool parryIt, wasNear, wasUp;
        int approaches, nearFor;

        bool Guard(SimWorld w, Fighter me, Fighter opp, Seen seen, CharacterDef def, out F o)
        {
            o = new F();
            double dx = seen.x - me.x, adx = Math.Abs(dx), dy = seen.y - me.y;
            bool near = adx < 44 && Math.Abs(dy) < 42 && seen.stun <= 0, up = near && !seen.grounded;
            if (near && !wasNear || up && !wasUp || near && --nearFor <= 0) { approaches++; nearFor = 40; }
            wasNear = near; wasUp = up;
            if (me.state == FState.PARRY) { wary = 0; thinkIn = 0; return false; } // (theirs to punish at once)
            if (me.state == FState.SHIELD || me.state == FState.SHIELD_STUN)
            {
                if (wary <= 0) return false;
                wary--;
                bool swinging = seen.move != null && (seen.state == FState.ATTACK || seen.state == FState.AIR_ATTACK || seen.state == FState.SPECIAL || seen.state == FState.GRAB);
                if (swinging && opp.moveInstance == seen.inst && Incoming(w, me, def, opp, seen, out int at, out _, out bool grab))
                {
                    if (grab && at > 2) { wary = 0; o = new F(0, 0, Btn.Shield | Btn.Jump); return true; }
                    int id = opp.port * 100000 + seen.inst % 100000;
                    if (id != read) { read = id; parryIt = rng.Chance(SkillOf.parry); }
                    if (parryIt && at <= (int)Mech.PARRY_WINDOW - 1 && me.state == FState.SHIELD) { wary = 0; queue = Repeat(new F(), at + 1); return true; }
                    wary = Math.Max(wary, at + 3);
                }
                else if (!near || me.shieldHP < 14 || Punishable(opp)) wary = 0;
                if (wary <= 0) return false;
                o = new F(0, 0, Btn.Shield);
                return true;
            }
            if (!CanAct(me) || !near || waryOf == approaches || me.shieldHP < 20) return false;
            if (seen.state == FState.SHIELD || seen.state == FState.LANDING || Punishable(opp)) return false;
            bool dropping = up && seen.vy < 0.2 && dx * seen.vx <= 0.1;
            if (up && !dropping) return false; // (not yet: on their way up)
            waryOf = approaches;
            if (!rng.Chance(SkillOf.guard * (dropping ? 0.75 : 0.26))) return false;
            if (Catcher(me, def, out string slot) != null && rng.Chance(0.05 + level * 0.03)) // (a guess that they'll swing: the smoke, not the shield)
            {
                queue = Repeat(new F(), 4);
                o = SpecialWay(me, slot);
                return true;
            }
            wary = rng.Int(9, 18);
            o = new F(0, 0, Btn.Shield);
            return true;
        }

        // An attack or a shot about to reach it that it chose to answer: true, with the answer.
        bool Defend(SimWorld w, Fighter me, CharacterDef def, out F o)
        {
            o = new F();
            var s = me.state;
            bool ground = CanAct(me), air = s == FState.AIR || (s == FState.TUMBLE && me.hitstun <= 0);
            if (!ground && !air) return false;
            var sk = SkillOf;
            if (w.hazardRuns.Count > 0 && StepClear(w, me, def, ground, out o)) return true;
            foreach (var f in w.fighters)
            {
                if (f.team == me.team || !f.IsActive) continue;
                var seen = See(f);
                if (seen.move == null || (seen.state != FState.ATTACK && seen.state != FState.AIR_ATTACK && seen.state != FState.SPECIAL && seen.state != FState.GRAB)) continue;
                int id = f.port * 100000 + seen.inst % 100000;
                if (id == answered || f.moveInstance != seen.inst) continue;
                double dx = f.x - me.x;
                if (Eats(me, def, f, seen, dx, ground || air))
                {
                    answered = id;
                    if (!rng.Chance(0.1 + level * 0.09)) continue;
                    queue = Repeat(new F(0, 0, Btn.Special), def.finn.inhale.to);
                    o = new F(0, 0, Btn.Special);
                    return true;
                }
                if (Math.Abs(dx) > 60 || Math.Abs(f.y - me.y) > 45) continue;
                if (!Incoming(w, me, def, f, seen, out int at, out int end, out bool grab)) continue;
                answered = id;
                if (!rng.Chance(sk.guard)) continue;
                if (!grab && Catcher(me, def, out string slot) is CounterSpec c && at > c.from && at < c.to && !me.usedAir.Contains(slot) && rng.Chance(0.12 + level * 0.05))
                {
                    queue = Repeat(new F(), 4);
                    o = SpecialWay(me, slot);
                    return true;
                }
                o = Answer(me, Math.Sign(dx), at, end, grab, ground);
                return true;
            }
            foreach (var p in w.projectiles)
            {
                if (p.dead || p.owner == me.port || p.age < sk.delay / 2 || shotsSeen.Contains(p.uid)) continue;
                if (p.owner >= 0 && p.owner < w.fighters.Count && w.fighters[p.owner].team == me.team) continue;
                double vx = p.vx - me.vx, vy = p.vy;
                if (vx * vx + vy * vy < 0.2) continue;
                int at = -1;
                var swallow = me.belly <= 0 ? def.finn?.inhale : null; // (Finn: down it goes)
                for (int t = 1; t <= (swallow != null ? 34 : 14); t++)
                {
                    double bx = p.x + vx * t, by = p.y + vy * t;
                    if (Math.Abs(bx - me.x) < Width(def) + 3 && by > me.y - 2 && by < me.y + def.height + 2) { at = t; break; }
                }
                if (at < 0) continue;
                if (swallow != null && at > swallow.from && GameData.Character(p).projectiles.TryGetValue(p.id, out var pd) && pd.Reflectable)
                {
                    shotsSeen.Add(p.uid);
                    if (shotsSeen.Count > 12) shotsSeen.RemoveAt(0);
                    if (rng.Chance(0.1 + level * 0.09))
                    {
                        queue = Repeat(new F(0, 0, Btn.Special), Math.Min(swallow.to, at + 6));
                        o = new F(0, 0, Btn.Special);
                        return true;
                    }
                    continue;
                }
                if (at > 10) continue;
                shotsSeen.Add(p.uid);
                if (shotsSeen.Count > 12) shotsSeen.RemoveAt(0);
                if (!rng.Chance(sk.guard)) continue;
                if (ground && at > 6 && rng.Chance(0.35))
                {
                    int dir = p.x > me.x ? 1 : -1;
                    queue = Repeat(new F(dir * 0.7, 0, Btn.Jump), 9); // over it, and in
                    o = new F(dir * 0.7, 0, Btn.Jump);
                    return true;
                }
                o = Answer(me, p.x > me.x ? 1 : -1, at, at + 2, false, ground);
                return true;
            }
            return false;
        }

        // Finn, seeing someone take aim with a shot he can swallow: mouth open before it's on its way.
        static bool Eats(Fighter me, CharacterDef def, Fighter f, Seen seen, double dx, bool free)
        {
            if (def.finn == null || me.belly > 0 || !free || Math.Abs(dx) < 16 || Math.Abs(dx) > 110 || Math.Abs(f.y - me.y) > 20 || dx * seen.facing > 0) return false;
            var foe = GameData.Character(f);
            var m = foe.Move(seen.move);
            if (m == null) return false;
            foreach (var e in m.events)
                if (e.t == "proj" && e.id != null && e.f >= seen.frame && foe.projectiles.TryGetValue(e.id, out var pd) && pd.Reflectable && pd.hitbox != null) return true;
            return false;
        }

        readonly Dictionary<int, bool> dangers = new Dictionary<int, bool>(); // the stage's hazards it has noticed, or missed

        // The stage's own danger (Hazards.cs), announced to everyone: out from under it, or over it. The lower levels often miss it.
        bool StepClear(SimWorld w, Fighter me, CharacterDef def, bool ground, out F o)
        {
            o = new F();
            var d = w.Stage.hazard;
            if (d == null) return false;
            var deck = w.Stage.solids[0];
            foreach (var r in w.hazardRuns)
            {
                if ((r.hit & (1 << me.port)) != 0) continue;
                if (!dangers.TryGetValue(r.uid, out bool sees)) dangers[r.uid] = sees = rng.Chance(0.25 + 0.75 * SkillOf.guard);
                if (!sees) continue;
                double dx = me.x - r.x, half = d.w / 2 + Width(def);
                if (d.kind == "cross" || d.kind == "wave")
                {
                    if (r.age < d.warn || !ground || dx * r.dir <= 0 || me.y > r.y + d.h) continue;
                    double ticks = (Math.Abs(dx) - half) / d.speed;
                    if (ticks > 13) continue;
                    if (ticks < 5 || def.fullHop < 1) { queue = Repeat(new F(0, 0, Btn.Shield), 10); o = new F(0, 0, Btn.Shield); return true; }
                    queue = Repeat(new F(-r.dir * 0.8, 0, Btn.Jump), 14); // over it
                    o = new F(-r.dir * 0.8, 0, Btn.Jump);
                    return true;
                }
                double until = d.warn - r.age + (d.kind == "drop" ? (r.y - deck.y2) / d.speed : 0);
                if (until > 40 || (d.kind == "column" ? r.age > d.warn + d.live : r.burstAge > 8)) continue;
                double reach = (d.kind == "drop" ? d.burst : d.w / 2) + Width(def) + 3;
                if (Math.Abs(dx) > reach || me.y > r.y + d.h && d.kind == "column") continue;
                int dir = dx >= 0 ? 1 : -1;
                if (dir > 0 ? r.x + reach > deck.x2 - 3 : r.x - reach < deck.x1 + 3) dir = -dir; // (never off the edge)
                o = new F(dir, 0);
                return true;
            }
            return false;
        }

        readonly double[] thX = new double[Ahead + 1], thY = new double[Ahead + 1];

        F Answer(Fighter me, int from, int at, int end, bool grab, bool ground)
        {
            if (from == 0) from = me.facing;
            if (!ground)
            {
                if (at > 6 || me.airdodgeUsed || rng.Chance(0.35)) { queue = Repeat(new F(-from, 0), 5); return new F(-from, 0); }
                queue = Repeat(new F(-from * 0.5, 0), 6);
                return new F(rng.Chance(0.5) ? -from : 0, 0, Btn.Shield);
            }
            double c = rng.Next();
            if (grab) // a shield won't stop a grab: up, or away
            {
                queue = c < 0.6 ? Repeat(new F(-from * 0.5, 0, Btn.Jump), 7) : new List<F> { new F(-from, 0, Btn.Shield) };
                return c < 0.6 ? new F(-from * 0.5, 0, Btn.Jump) : new F(0, 0, Btn.Shield);
            }
            bool low = me.shieldHP < 18;
            if (at >= 3 && !low && c < SkillOf.parry * 0.6)
            {
                queue = Repeat(new F(0, 0, Btn.Shield), at - 1); // let go of it just as it lands: a perfect shield
                queue.AddRange(Repeat(new F(), 4));
                return new F(0, 0, Btn.Shield);
            }
            if (!low && c < 0.72)
            {
                queue = Repeat(new F(0, 0, Btn.Shield), Math.Min(26, end + 2));
                return new F(0, 0, Btn.Shield);
            }
            if (c < 0.86)
            {
                queue = Repeat(new F(0, 0, 0), Math.Max(0, at - 5));
                queue.Add(new F(0, 0, Btn.Shield));
                queue.Add(new F(0, -1, Btn.Shield)); // a spot dodge
                return new F();
            }
            queue = new List<F> { new F(rng.Chance(0.35) ? from : -from, 0, Btn.Shield), new F() }; // a roll, now and then through them
            return new F(0, 0, Btn.Shield);
        }

        // ---- Supers -------------------------------------------------------------------------------------------------------------
        int superHeld, superPatience;   // how long it has had one, and how long it saves up for a bigger one
        int superPlan;      // which one it's saving for (1, 2 or 3 = the ultimate); 0: not decided

        // SUPERS mode: the best the bars buy, when it would land (the lower levels: about whenever they have one).
        bool SuperTime(SimWorld w, Fighter me, Fighter opp, Seen s, CharacterDef def, int stuck)
        {
            if (!w.surge || !w.supers || def.supers == null || def.cpu == null || me.possessing >= 0) return false;
            int bars = w.SurgeReady(me) ? 3 : w.SurgeBars(me);
            if (bars < 1) superHeld = 0; else superHeld++;
            if (superPlan > bars && bars >= 1 && superHeld > superPatience) superPlan = bars; // (held long enough: what there is, now)
            if (superPlan == 0) { double c = rng.Next(); superPlan = level <= 3 ? 1 : c < 0.38 ? 1 : c < 0.68 ? 2 : 3; superPatience = rng.Int(400, 900); }
            if (bars < 1) return false;
            bool last = me.stocks <= 1 && me.percent > 80; // (about to go out with it unspent)
            if (bars < superPlan && !last) return false;
            if (!me.grounded || !CanAct(me)) return false;
            if (bars == 3 && w.TeamOpen(me) != null) { superPlan = 0; return true; } // (a teammate's going: with them)
            string id = bars == 3 ? "breaker" : bars == 2 ? "super2" : "super1";
            if (!def.cpu.TryGetValue(id, out var u)) return false;
            double dx = foeX[6] - me.x, adx = Math.Abs(dx);
            bool ok;
            if (u.use == "setup") ok = adx > 45 || IsOffstage(w, opp) || s.state == FState.RESPAWN;
            else
            {
                if (s.intangible > SkillOf.delay + u.at || s.state == FState.RESPAWN) return false;
                int t = Reaches(me, u, me.facing);
                ok = t >= 0;
                if (ok && rng.Chance(SkillOf.super))
                {
                    // a good player's moment: they can't get out of its way, or are in the middle of something, or it's quick
                    bool busy = stuck >= t - 4 || Punishable(opp) || s.state == FState.ATTACK || s.state == FState.SPECIAL || s.state == FState.LANDING;
                    ok = busy || t <= 18 || rng.Chance(0.05 + Math.Min(0.15, superHeld / 4000.0)) || last;
                    if (s.state == FState.SHIELD && u.use == "hit" && bars < 3) ok = false;
                }
                else if (!ok) ok = rng.Chance(0.004 * (4 - Math.Min(4, level))); // (a beginner lets one go at nothing now and then)
            }
            if (ok) { superPlan = 0; superHeld = 0; }
            return ok;
        }

        // ---- The fight ------------------------------------------------------------------------------------------------------------
        int thinkIn, goalFor;
        string goal = "hold";
        double goalX;
        bool guarding;       // it has gone after someone knocked off the stage
        int guardRoll = -1;  // ...made up its mind about this fall of theirs
        bool foeWasOff;

        F Fight(SimWorld w, Fighter me, Fighter opp, CharacterDef def)
        {
            var sk = SkillOf;
            var seen = See(opp);
            clock = w.frame;
            Path(w, opp, seen, sk.delay, foeX, foeY);
            int stuck = Math.Max(0, seen.stun - sk.delay);
            if (Punishable(opp) && seen.state == opp.state) stuck = Math.Max(stuck, 10);
            if (seen.state == FState.DIZZY || seen.state == FState.SHIELD_BREAK || seen.state == FState.BURIED || seen.state == FState.FROZEN) stuck = 40;

            bool foeOff = IsOffstage(w, opp) && !opp.grounded && opp.state != FState.RESPAWN;
            if (foeOff && !foeWasOff) guarding = rng.Chance(sk.edge);
            if (!foeOff) guarding = false;
            foeWasOff = foeOff;

            if (Defend(w, me, def, out var answer)) { thinkIn = sk.think / 2; return answer; }
            if (Guard(w, me, opp, seen, def, out var up)) return up;
            if (w.stageItems.Count > 0 && ItemPlay(w, me, opp, def, foeOff, out var fetch)) return fetch;
            if (SuperTime(w, me, opp, seen, def, stuck)) { queue = Repeat(new F(), 6); return new F(0, 0, Btn.Super); }

            if (def.kurenai != null && Trade(w, me, opp, def, out var trade)) return trade;
            if (def.kurenai != null && Moonlight(w, me, opp, def, stuck, foeOff, out var moon)) return moon;
            if (def.maverick != null && Raid(w, me, opp, def, stuck, foeOff, out var bombs)) return bombs;
            if (def.morana != null && Exterminate(w, me, opp, def, stuck, foeOff, out var fog)) return fog;

            var s = me.state;
            if (s == FState.SHIELD || CanAct(me) || s == FState.AIR || (s == FState.TUMBLE && me.hitstun <= 0) || s == FState.LANDING)
            {
                if (--thinkIn <= 0 || (stuck > 4 && level >= 6))
                {
                    thinkIn = Math.Max(1, sk.think + rng.Int(-sk.think / 3, sk.think / 3));
                    if (Decision(w, me, opp, seen, def, stuck, foeOff, out var f)) return f;
                }
            }
            if (s == FState.AIR_ATTACK || s == FState.ATTACK || s == FState.SPECIAL) return During(w, me, opp);
            if (s == FState.SHIELD) return new F(); // (nothing to hold it up for)
            return Steer(w, me, opp, def);
        }

        // One decision: an attack (true), or where to be (Steer carries it out).
        bool Decision(SimWorld w, Fighter me, Fighter opp, Seen seen, CharacterDef def, int stuck, bool foeOff, out F f)
        {
            var sk = SkillOf;
            f = new F();
            double dx = foeX[6] - me.x, adx = Math.Abs(dx), dy = foeY[6] - me.y;
            int dir = dx >= 0 ? 1 : -1;
            bool away = seen.state == FState.RESPAWN || seen.intangible > 30;

            // a beginner's swing: whatever comes to hand, near enough or not
            if (me.grounded && CanAct(me) && adx < 40 && rng.Chance(sk.wild))
            {
                f = Press(me, new Option { name = WildMoves[rng.Int(0, WildMoves.Length - 1)] });
                return true;
            }

            if (!away)
            {
                Consider(w, me, opp, seen, def, stuck);
                var best = new Option { score = 0.5 };
                foreach (var o in options) if (o.score > best.score) best = o;
                if (best.lands) { f = Press(me, best); return true; }
            }

            if (me.grounded && CanAct(me) && Setup(w, me, def, adx, foeOff && !guarding, away, out f)) return true;

            // no attack would land: be somewhere better
            Bounds(w, out double l, out double r, out double top);
            goalFor = 40;
            if (foeOff)
            {
                goal = guarding ? "guard" : "edge";
                return false;
            }
            if (away) { goal = adx < 45 ? "back" : "hold"; return false; }
            if (!me.grounded) { goal = "in"; return false; }
            if (dy > 16 && adx < 60 && opp.grounded) // up on a platform: up there after them
            {
                if (adx > 22) { goal = "in"; return false; }
                queue = Repeat(new F(dir * Math.Min(1, adx / 14), 0, Btn.Jump), 10);
                queue.AddRange(Repeat(new F(dir * Math.Min(1, adx / 14), 0), 8));
                f = new F(0, 0, Btn.Jump);
                return true;
            }
            if (dy > 16) { goal = "under"; return false; }                             // in the air above: be where they come down
            if (dy < -14 && OnThin(w, me)) { f = new F(0, -1); queue = Repeat(new F(), 6); return true; } // down off the platform
            double c = rng.Next();
            if (def.maverick != null && me.bombs == 0 && stuck == 0 && adx < 60 && c < 0.6) goal = "back"; // (room to load)
            else if (me.fume > 35 && stuck == 0 && level >= 4) goal = "back"; // (out of Morana's gas)
            else if (stuck > 0 || c < sk.press) goal = "in";
            else if (adx < 34 && c < sk.press + 0.1) goal = "back";
            else goal = "hold";
            goalFor = goal == "in" ? 40 : rng.Int(6, 22);
            // close to but not quite there: now and then a hop in, or a wait with the shield up
            if (goal == "in" && adx > 24 && adx < 60 && rng.Chance(0.10))
            {
                queue = new List<F> { new F(dir, 0, Btn.Jump) };
                queue.AddRange(Repeat(new F(dir, 0), 8));
                f = new F(dir, 0, Btn.Jump);
                return true;
            }
            return false;
        }
        static readonly string[] WildMoves = { "jab1", "ftilt", "utilt", "dtilt", "fsmash", "usmash", "dsmash", "grab", "nspecial", "sspecial", "dspecial" };

        // A stance, a heal, a gauntlet: with room to, and nothing better to do.
        bool Setup(SimWorld w, Fighter me, CharacterDef def, double adx, bool foeGone, bool away, out F f)
        {
            f = new F();
            if (def.cpu == null || (adx < 70 && !foeGone && !away)) return false;
            foreach (var n in SpecialMoves)
            {
                if (!def.cpu.TryGetValue(n, out var u) || u.use != "setup" || !Wants(me, def, n)) continue;
                if (!rng.Chance(0.05 + level * 0.03)) continue;
                f = n == "nspecial" ? new F(0, 0, Btn.Special) : n == "sspecial" ? new F(me.facing, 0, Btn.Special) : new F(0, -1, Btn.Special);
                queue = Holds(me, n) || n == "nspecial" ? Repeat(new F(0, 0, Btn.Special), 40) : new List<F>();
                return true;
            }
            return false;
        }

        // Maverick: up over them with his wings out, letting bombs go while they're under him; with none left, off to where he can load.
        bool raid;
        bool Raid(SimWorld w, Fighter me, Fighter opp, CharacterDef def, int stuck, bool foeOff, out F f)
        {
            f = new F();
            double dx = foeX[12] - me.x;
            int dir = dx >= 0 ? 1 : -1;
            if (me.grounded)
            {
                raid = false;
                if (foeOff || !CanAct(me) || stuck > 6 || me.bombs < 2 || Math.Abs(dx) > 100 || Math.Abs(dx) < 16 || !rng.Chance(0.02 + level * 0.004)) return false;
                raid = true;
                f = new F(dir, 0, Btn.Jump);
                queue = Repeat(f, 14);
                queue.Add(new F(dir, 0));
                queue.AddRange(Repeat(f, 8)); // (the second jump)
                return true;
            }
            Bounds(w, out double l, out double r, out double _);
            bool dropping = me.state == FState.SPECIAL && me.move == def.maverick.dropMove;
            if ((me.state != FState.AIR && !dropping) || me.x < l || me.x > r) return false;
            bool over = w.NextBomb(me, def, out double bx, out double by) && by <= foeY[Ahead] + 14 && me.y > foeY[10] + 16
                && Math.Abs(bx - foeX[Math.Min(Ahead, (int)Math.Sqrt(Math.Max(0, me.y - by) * 12))]) < 9;
            if (dropping) { f = new F(Math.Abs(dx) < 4 ? 0 : dir * 0.8, 0, Btn.Jump | (over ? Btn.Special : 0)); return true; }
            if (over && rng.Chance(raid ? 0.5 : 0.1 + level * 0.03)) { f = new F(0, 0, Btn.Special); return true; } // (the stick let go of: to the side it's the swoop)
            double high = me.y - foeY[10];
            if (!foeOff && dir == me.facing && high > 22 && high < 70 && Math.Abs(dx) > 6 && Math.Abs(dx) < 10 + high * 0.7 && rng.Chance(me.bombs == 0 ? 0.12 : 0.03)) // the dive
            {
                raid = false;
                f = new F(0, -1, Btn.Special);
                return true;
            }
            if (!raid || me.bombs == 0 || me.hoverUsed >= def.maverick.glideFrames) { raid = false; return false; }
            f = new F(Math.Abs(dx) < 5 ? 0 : dir, 0, Btn.Jump);
            return true;
        }

        // Morana: gas laid between her and them, backing out of it, and a glob now and then. What she has is for the whole life, so she only
        // spends what the damage she has taken says that life is worth so far.
        int spray;
        bool Exterminate(SimWorld w, Fighter me, Fighter opp, CharacterDef def, int stuck, bool foeOff, out F f)
        {
            f = new F();
            var s = def.morana;
            double dx = foeX[6] - me.x, adx = Math.Abs(dx);
            int dir = dx >= 0 ? 1 : -1;
            if (me.state == FState.SPECIAL && me.move == s.fume)
            {
                Bounds(w, out double l, out double r, out double _);
                if (--spray <= 0 || adx < 16) return true; // (let go of)
                f = new F(adx < 44 && me.x - dir * 12 > l && me.x - dir * 12 < r ? -dir * 0.8 : 0, 0, Btn.Special);
                return true;
            }
            if (!CanAct(me) || !opp.IsActive || opp.state == FState.RESPAWN || adx < 24 || adx > 80 || Math.Abs(foeY[6] - me.y) > 24) return false;
            double worth = 0.2 + me.percent / 150;
            bool gas = me.gas > 12 && s.tank - me.gas < s.tank * worth && w.gas.Count < 24 && rng.Chance(0.01 + level * 0.003);
            bool glob = !gas && adx < 56 && me.resin > 0 && s.resin - me.resin < 1 + s.resin * (worth - 0.2) && rng.Chance(0.006 + level * 0.002);
            if (!gas && !glob) return false;
            if (dir != me.facing) { f = new F(dir * 0.35, 0); return true; }
            if (glob) { f = new F(0, -1, Btn.Special); return true; }
            spray = rng.Int(40, 90);
            queue = Repeat(new F(0, 0, Btn.Special), 14);
            f = new F(0, 0, Btn.Special);
            return true;
        }

        // ...with them under her: claws, or the needle while there's time for the poison to be worth it.
        F PinOption(SimWorld w, Fighter me, CharacterDef def)
        {
            if (me.pinLeft <= 0 || w.frame % 6 >= 2) return new F();
            bool sting = me.pinLeft < 40 && Actions.Partner(w, me) is Fighter v && v.poisonTimer <= 0 && rng.Chance(level * 0.03);
            return new F(0, 0, sting ? Btn.Special : Btn.Attack);
        }

        // Kurenai: with room to, power into the sword; with some in it and them near enough to fight, her ghost.
        bool Moonlight(SimWorld w, Fighter me, Fighter opp, CharacterDef def, int stuck, bool foeOff, out F f)
        {
            f = new F();
            var s = def.kurenai.moon;
            if (!me.grounded || !CanAct(me)) return false;
            double adx = Math.Abs(foeX[4] - me.x);
            bool gone = foeOff || !opp.IsActive || opp.state == FState.RESPAWN || opp.state == FState.TUMBLE;
            if (!me.ghostOn && me.moon >= s.full * 0.35 && !gone && adx < 100 && (adx > 28 || stuck > 20) && rng.Chance(0.02 + level * 0.008)) { f = new F(0, -1, Btn.Special); return true; }
            if (me.moon >= s.full || (adx < 50 && !gone && stuck < 30) || !rng.Chance(0.02 + level * 0.014)) return false;
            queue = Repeat(new F(0, 0, Btn.Special), rng.Int(20, 70));
            f = new F(0, 0, Btn.Special);
            return true;
        }

        // Changing places with it: home when she's off the stage, out of a blow, or in behind somebody.
        bool Trade(SimWorld w, Fighter me, Fighter opp, CharacterDef def, out F f)
        {
            f = new F(0, -1, Btn.Special);
            var g = def.kurenai?.ghost;
            if (g == null || !me.ghostOn || me.ghostSwapped || me.moon < g.cost + 20 || !(CanAct(me) || (me.state == FState.AIR && !me.grounded))) return false;
            var (x1, x2, top) = w.SolidFloor();
            bool safe = me.ghostX > x1 + 3 && me.ghostX < x2 - 3 && me.ghostY > top - 1;
            if (!safe) return false;
            bool go;
            if (IsOffstage(w, me)) go = Math.Abs(me.ghostX - me.x) > 14 && rng.Chance(0.05 + level * 0.05);
            else
            {
                double dx = foeX[4] - me.x, gx = foeX[4] - me.ghostX;
                bool swinging = opp.IsActive && (opp.state == FState.ATTACK || opp.state == FState.AIR_ATTACK || opp.state == FState.SPECIAL) && Math.Abs(dx) < 26 && Math.Abs(gx) > 20;
                bool behind = opp.IsActive && dx * gx < 0 && Math.Abs(gx) > 8 && Math.Abs(gx) < 24 && Math.Abs(foeY[4] - me.ghostY) < 16;
                go = (swinging && rng.Chance(level * 0.02)) || (behind && rng.Chance(level * 0.01));
            }
            if (!go) return false;
            queue = Repeat(new F(0, -1, Btn.Special), 2);
            return true;
        }

        // Her ghost's buttons, on top of whatever she's doing: when somebody is where it would strike.
        int GhostPress(SimWorld w, Fighter me)
        {
            if (!me.ghostOn || me.ghostMove != null || !rng.Chance(0.02 + level * 0.014)) return 0;
            var opp = PickOpponent(w, me);
            if (opp == null || !opp.IsActive || opp.intangible > 0) return 0;
            double dx = (opp.x - me.x) * me.facing, dy = opp.y - me.y;
            if (dx < -2 || dx > 33 || Math.Abs(dy) > 15) return 0;
            return dx > 25 || rng.Chance(0.35) ? Btn.GhostStrong : Btn.GhostQuick;
        }

        bool KurenaiDash(SimWorld w, Fighter me, Fighter opp, out F press)
        {
            press = new F();
            var s = GameData.Character(me).kurenai?.step;
            if (s == null || me.state != FState.SPECIAL || (me.move != s.first && me.move != s.cut) || me.stepsUsed >= s.uses + (me.spiritLeft > 0 ? 1 : 0)) return false;
            if (me.stateFrame < (me.move == s.cut ? s.again : s.from) + 2) return false;
            double dx = foeX[4] - me.x, dy = opp.y - me.y, len = Math.Sqrt(dx * dx + dy * dy);
            if (!me.grounded && IsOffstage(w, me)) { dx = -me.x; dy = Math.Abs(dx) * 0.8 + 20; len = Math.Sqrt(dx * dx + dy * dy); }
            else if (len > 78 || (me.grounded && IsOffstage(w, opp)) || !opp.IsActive || (opp.state == FState.SHIELD && level > 5) || (me.grounded && dy > 24)) return false;
            press = new F(dx / Math.Max(1, len), dy / Math.Max(1, len), Btn.Special);
            return true;
        }

        // Is there any point in it now?
        static bool Wants(Fighter me, CharacterDef def, string n)
        {
            if (def.gauntlets != null && n == "dspecial") return me.grounded && (me.gauntletR <= 0 || me.gauntletL <= 0 || (def.boots != null && !(me.bootR && me.bootL)));
            if (def.ward != null && n == "sspecial") return me.grounded && me.wardOn == 0 && me.wardCool <= 0;
            if (def.honey != null && n == "nspecial") return me.percent > 30 && me.honey > def.honey.max * 0.5;
            if (def.recon != null && n == "dspecial") return !me.recon || me.overcharge > 0; // (Koko's cannon loaded: back to the arms to fire it)
            if (def.jackpot != null && n == "dspecial") return me.junk == 0; // (something in his hands already: use that)
            if (def.cairn != null && n == "nspecial") return me.crystal < def.cairn.bar.full * 0.7;
            if (def.maverick != null && n == "nspecial") return me.bombs > 0;
            if (def.morana != null && n == "nspecial") return false; // (Exterminate)
            if (def.kurenai != null && n == "dspecial") return !me.ghostOn && me.moon > 0; // (with it out: Trade)
            if (def.kurenai != null && n == "nspecial") return me.moon >= def.kurenai.moon.full * (me.ghostOn ? 0.95 : 0.3); // (there has to be a crescent in the sword)
            return true;
        }

        static bool OnThin(SimWorld w, Fighter me)
        {
            double floor = w.Stage.solids[0].y2;
            return me.grounded && me.y > floor + 4;
        }

        // While its own move plays: an aerial drifts after them (never off the edge with it, unless that's the idea).
        bool jabOn;
        int smashedAt = -9999, clock;
        F During(SimWorld w, Fighter me, Fighter opp)
        {
            if (me.state == FState.ATTACK && me.move != null && me.move.StartsWith("jab") && jabOn)
            {
                // the next of the string while this one has touched them (their shield too, for the weaker ones), then the flurry held
                var j = GameData.Character(me).Move(me.move);
                if (j != null && (j.next != null || j.nextHold != null) && me.hitVictims.Count > 0 && (opp.state != FState.SHIELD || level < 5))
                    return new F(0, 0, w.frame % 2 == 0 ? Btn.Attack : 0);
                if (j != null && j.holdMax > 0 && Math.Abs(foeX[4] - me.x) < 26) return new F(0, 0, Btn.Attack);
                return new F();
            }
            if (me.state == FState.ATTACK && me.move != null && me.move.StartsWith("rapid")) return new F(0, 0, Math.Abs(foeX[4] - me.x) < 26 ? Btn.Attack : 0);
            // Kurenai, gone from where she was: the second dash, blade first, if they're anywhere it can reach (back to the stage, if she's off it)
            if (KurenaiDash(w, me, opp, out var slash)) return slash;
            // Koko, a hit just landed: the Swap Blast, out of his hands far more often than into them
            var def = GameData.Character(me);
            if (def.recon?.swapMove != null && me.landedAt == w.frame - 1 && w.SwapReady(me, def) && rng.Chance(level * (me.recon ? 0.06 : 0.02)))
            {
                queue = Repeat(new F(0, -1, Btn.Special), 3);
                return new F(0, -1, Btn.Special);
            }
            var gun = def.cairn?.turret;
            if (gun != null && me.move == gun.aim) // Cairn's Circuit Breaker: his back turned on them
            {
                double ax = foeX[4] - me.x, ay = Math.Max(0, foeY[4] + 8 - me.y - gun.up), far = Math.Max(1, SimMath.Hypot(ax, ay));
                return new F(ax / far, ay / far);
            }
            if (me.grounded) return new F();
            Bounds(w, out double l, out double r, out double _);
            if (!guarding && (me.x < l + 8 || me.x > r - 8)) return new F(me.x < (l + r) / 2 ? 1 : -1, 0);
            double dx = foeX[4] - me.x;
            return new F(Math.Abs(dx) < 4 ? 0 : Math.Sign(dx), 0);
        }

        // ---- What dropped in to pick up (StageItems.cs) -------------------------------------------------------------------------
        readonly Dictionary<int, bool> wanted = new Dictionary<int, bool>(); // the items it has noticed, or paid no mind to
        int carried;    // how long it has carried this one

        // Going to fetch one, picking it up, throwing it. False: nothing worth it now, so the fight goes on.
        bool ItemPlay(SimWorld w, Fighter me, Fighter opp, CharacterDef def, bool foeOff, out F f)
        {
            f = new F();
            double dx = foeX[6] - me.x, adx = Math.Abs(dx), dy = foeY[6] - me.y;
            int dir = dx >= 0 ? 1 : -1;
            if (me.carry >= 0)
            {
                carried++;
                var mine = w.Carried(me);
                if (mine == null) return false;
                bool boom = StageItems.All[mine.kind].id == "boom", free = me.state == FState.AIR;
                if (!CanAct(me) && !free) return false;
                if (foeOff && carried < 240) { f = Steer(w, me, opp, def); return true; }
                // far enough off for the blast, near enough to hit, about level (or straight above)
                double near = boom ? 36 : 10, far = 62 + level * 4;
                bool level0 = Math.Abs(dy) < 15 && adx > near && adx < far, above = adx < 9 && dy > 18 && dy < 70;
                if ((level0 || above || carried > 420) && rng.Chance(0.04 + level * 0.05))
                {
                    carried = 0;
                    queue = Repeat(new F(above ? 0 : dir, above ? 1 : 0), 8);
                    f = new F(above ? 0 : dir * 0.6, above ? 0.6 : 0, Btn.Attack);
                    return true;
                }
                goal = boom && adx < near + 6 ? "back" : "in";
                goalFor = 20;
                f = Steer(w, me, opp, def);
                return true;
            }
            carried = 0;
            if (!CanAct(me) || opp != null && adx < 22 && Math.Abs(dy) < 20) return false; // (someone's on them: that first)
            Bounds(w, out double l, out double r, out double _);
            StageItem best = null;
            double least = 40 + level * 12;
            foreach (var it in w.stageItems)
            {
                if (it.holder >= 0 || it.flying || it.x < l || it.x > r) continue;
                if (!wanted.TryGetValue(it.uid, out bool wants)) wanted[it.uid] = wants = rng.Chance(0.35 + level * 0.06);
                if (!wants || Math.Abs(it.y - me.y) > (it.chute ? 60 : 12)) continue;
                string id = StageItems.All[it.kind].id;
                if (id == "snack" && me.percent < 20 || (id == "cell" || id == "bolt") && w.SurgeReady(me)) continue;
                double d = Math.Abs(it.x - me.x) - (id == "bolt" ? 80 : 0);
                if (Math.Abs(it.x - opp.x) + 18 < Math.Abs(it.x - me.x) && !foeOff) continue; // (they'll have it first)
                if (d < least) { least = d; best = it; }
            }
            if (best == null) return false;
            double to = best.x - me.x;
            if (StageItems.All[best.kind].carried && Math.Abs(to) < def.ecbW / 2 + 9 && best.y < me.y + 10)
            {
                queue = Repeat(new F(), 5);
                f = new F(0, 0, Btn.Attack);
                return true;
            }
            f = Math.Abs(to) < 3 ? new F() : new F(Math.Sign(to) * (Math.Abs(to) > 20 ? 1 : 0.6), 0);
            return true;
        }

        // Carrying out where it decided to be.
        F Steer(SimWorld w, Fighter me, Fighter opp, CharacterDef def)
        {
            Bounds(w, out double l, out double r, out double top);
            double dx = foeX[6] - me.x, adx = Math.Abs(dx);
            int dir = dx >= 0 ? 1 : -1;
            if (goalFor-- <= 0) goal = "hold";
            if (!me.grounded)
            {
                if (me.x < l + 6) return new F(1, 0);
                if (me.x > r - 6) return new F(-1, 0);
                return new F(adx < 5 ? 0 : dir * 0.8, 0);
            }
            switch (goal)
            {
                case "guard": case "edge":
                {
                    int side = opp.x > (l + r) / 2 ? 1 : -1;
                    double edge = side > 0 ? r : l, want = edge - side * (goal == "guard" ? 9 : 26);
                    if (goal == "guard" && Math.Abs(edge - me.x) < 34 && GoOut(w, me, def, side, edge, top, out var jump)) return jump;
                    if (Math.Abs(want - me.x) > 5) return new F(Math.Sign(want - me.x) * (Math.Abs(want - me.x) > 16 ? 1 : 0.5), 0);
                    return me.facing != side ? new F(side * 0.3, 0) : new F();
                }
                case "under":
                {
                    int t = 6;
                    while (t < Ahead && foeY[t] > me.y + 14) t++;
                    double want = Math.Max(l + 8, Math.Min(r - 8, foeX[t])) - me.x;
                    return Math.Abs(want) < 5 ? new F() : new F(Math.Sign(want) * (Math.Abs(want) > 14 ? 1 : 0.5), 0);
                }
                case "in":
                    if (adx < 11) return dir != me.facing ? new F(dir * 0.3, 0) : new F();
                    if ((dir < 0 && me.x < l + 6) || (dir > 0 && me.x > r - 6)) return new F();
                    return new F(adx > 26 || me.state == FState.RUN || me.state == FState.DASH ? dir : dir * 0.6, 0);
                case "back":
                    if ((dir > 0 && me.x < l + 24) || (dir < 0 && me.x > r - 24)) return new F();
                    return new F(-dir, 0);
            }
            return dir != me.facing && adx > 6 ? new F(dir * 0.3, 0) : new F();
        }

        // Out after someone who's been knocked off: only where it can meet them, above the deep, and still get back.
        bool GoOut(SimWorld w, Fighter me, CharacterDef def, int side, double edge, double top, out F f)
        {
            f = new F();
            if (opponentHangs) return false;
            int squat = (int)Mech.JUMP_SQUAT + 1;
            double deep = top - (level >= 8 ? 42 : 22), wide = edge + side * (level >= 8 ? 62 : 40);
            for (int t = 14; t <= 34; t += 4)
            {
                double fx = foeX[t], fy = foeY[t];
                if ((fx - edge) * side < 2 || (fx - wide) * side > 0 || fy < deep || fy > top + 60) continue;
                double run = def.airSpeed * (t - squat) * 0.9 + 12;
                if (Math.Abs(fx - me.x) > run) continue;
                // a full hop's height by then, or a short one's
                double n = t - squat, high = def.fullHop * n - def.gravity * n * n / 2, low = def.shortHop * n - def.gravity * n * n / 2;
                bool full = Math.Abs(top + high - fy) < Math.Abs(top + low - fy);
                double at = top + (full ? high : low);
                if (Math.Abs(at - fy) > 24) continue;
                queue = Repeat(new F(side, 0, full ? Btn.Jump : 0), full ? 8 : 4);
                f = new F(side, 0, Btn.Jump);
                return true;
            }
            return false;
        }
        bool opponentHangs;

        // Out there with them: swing when it would land, and home while there's still a jump to do it with.
        bool StayOut(SimWorld w, Fighter me, Fighter opp, CharacterDef def)
        {
            if (!guarding || opp == null || me.hitstun > 0 || me.state == FState.FALL_SPECIAL) return false;
            var L = NearestLedge(w, me);
            if (L == null) return false;
            bool jumps = me.jumpsUsed < 1 + def.doubleJumps;
            double deep = L.y - (level >= 8 ? 30 : 14), far = (me.x - L.x) * L.side;
            if (!jumps || me.y < deep || far > (level >= 8 ? 58 : 36)) return false;
            return SimMath.Hypot(opp.x - me.x, opp.y - me.y) < 48;
        }
    }
}
