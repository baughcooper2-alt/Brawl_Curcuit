// =============================================================================
// CpuController.cs - CPU opponent (port of src/ai/cpu.js). An INPUT DEVICE:
// reads the world, never writes it, and produces an InputFrame. Uses its own
// seeded RNG in the same call order as the JS version, so CPU matches are
// deterministic and match the web prototype frame for frame.
// Level 0 = training dummy (stands still, but recovers when knocked off the stage), 1..9 = skill.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public class CpuController
    {
        struct F
        {
            public double lx, ly;
            public int b;
            public F(double lx = 0, double ly = 0, int b = 0) { this.lx = lx; this.ly = ly; this.b = b; }
        }

        public readonly int port;
        public int level;
        // Dev mode's CPU behaviour: "fight" (by level), or a training dummy that only does one thing (recovering when it's
        // knocked off the stage): "stand" still, "walk" back and forth, "jump" over and over, "shield", "attack" (jabs
        // whoever's close, walking up to them otherwise), "smash" (walks up to them and forward smashes, every second or so:
        // the tutorial's launcher for DI and teching), "shoot" (turns to them and fires its neutral special every second and a
        // half: something to reflect, catch or block), "approach" (walks up to them and stands there: into a trap).
        public static readonly string[] Behaviors = { "fight", "stand", "walk", "jump", "shield", "attack", "smash", "shoot", "approach" };
        public string behavior = "fight";
        // TRAINING's dummy settings (Sim/Engine/TrainingLab.cs): how it DIs a launch ("in": toward the stage, the dummy's
        // own; "out": away from it; "none"; "random": one of the three each launch) and what it does once it can act after
        // a hit ("none", "shield" (held a moment, once it's on the floor), "jump").
        public static readonly string[] DIs = { "in", "out", "none", "random" };
        public static readonly string[] AfterHits = { "none", "shield", "jump" };
        public string di = "in", afterHit = "none";
        PendingLaunch diFor;
        int diPick, afterLeft;
        int behaviorClock;
        readonly SeededRng rng;
        List<F> queue = new List<F>();
        int cooldown;
        int ledgeWait = -1;
        bool techDecided;
        FState? lastState;

        public CpuController(int port, int level, uint seed)
        {
            this.port = port;
            this.level = level;
            rng = new SeededRng(seed);
        }

        static List<F> Repeat(F f, int n)
        {
            var o = new List<F>(n);
            for (int i = 0; i < n; i++) o.Add(f);
            return o;
        }

        static double JsSign(double v) => Math.Sign(v); // 0 for 0

        static Ledge NearestLedge(SimWorld w, Fighter me)
        {
            Ledge best = null;
            double bd = double.PositiveInfinity;
            foreach (var L in w.Stage.ledges)
            {
                double d = Math.Abs(L.x - me.x) + Math.Abs(L.y - me.y) * 0.5;
                if (d < bd) { bd = d; best = L; }
            }
            if (best != null || w.Stage.solids.Count == 0) return best;
            // a stage with no ledges (Titans Tower: Inside, out through a smashed window): head for the floor's nearer end
            var s = w.Stage.solids[0];
            int side = me.x < (s.x1 + s.x2) / 2 ? -1 : 1;
            return new Ledge { x = side < 0 ? s.x1 : s.x2, y = s.y2, side = side, solidIndex = 0 };
        }

        // The ground's usable ends: the main solid's, or on a walk-off stage (its floor running out past the blast zones)
        // a little in from the blast zones, so a CPU pacing about or deciding where to throw treats those as the edges.
        static void Bounds(SimWorld w, out double left, out double right, out double top)
        {
            var st = w.Stage;
            var s = st.solids[0];
            left = s.x1;
            right = s.x2;
            top = s.y2;
            if (st.WalkOff)
            {
                left = Math.Max(left, st.blast.left + 90);
                right = Math.Min(right, st.blast.right - 90);
            }
        }

        static Fighter PickOpponent(SimWorld w, Fighter me)
        {
            Fighter best = null;
            double bd = double.PositiveInfinity;
            foreach (var f in w.fighters)
            {
                if (f.port == me.port || f.team == me.team || f.state == FState.KO || f.state == FState.ELIMINATED) continue; // (never a teammate)
                double d = Math.Abs(f.x - me.x) + Math.Abs(f.y - me.y);
                if (d < bd) { bd = d; best = f; }
            }
            return best;
        }

        static bool IsOffstage(SimWorld w, Fighter f)
        {
            var s = w.Stage.solids[0]; // (the floor itself: on a walk-off stage there's no off, just the blast zones)
            return f.x < s.x1 - 2 || f.x > s.x2 + 2 || f.y < s.y2 - 4;
        }

        public InputFrame Think(SimWorld w)
        {
            var me = w.Controlled(port); // (an M&M's player: Yellow once Red is down)
            if (me == null) return InputFrame.Make();
            if (level <= 0 || behavior != "fight") return BehaviorThink(w, me); // (level 0 fighting: the training dummy, standing still)
            if (w.phase != "playing")
            {
                queue = new List<F>();
                return InputFrame.Make();
            }
            if (me.state != lastState)
            {
                if (me.state == FState.LEDGE_HANG || me.state == FState.LEDGE_CATCH)
                {
                    if (lastState != FState.LEDGE_CATCH) ledgeWait = rng.Int(4, 45 - level * 3);
                }
                if (me.state == FState.HITSTUN)
                {
                    queue = new List<F>();
                    techDecided = false;
                    burstWanted = level >= 4 && rng.Chance(0.07 * (level - 3)); // (break out of this combo with 2 bars?)
                }
                if (me.state == FState.SPECIAL) ampWanted = level >= 3 && rng.Chance(0.1 * (level - 2)); // (amplify this special?)
                lastState = me.state;
            }
            if (MeterTime(w, me)) return InputFrame.Make(0, 0, 0, 0, w.frame % 2 == 0 ? Btn.Amp | Btn.Grab : 0); // (both bumpers)
            if (BreakerTime(w, me)) return InputFrame.Make(0, 0, 0, 0, w.frame % 2 == 0 ? Btn.Amp | Btn.Grab : 0); // (both bumpers, a fresh press every other frame)
            if (me.state == FState.SPECIAL && GameData.Character(me.charId).barrage?.hold == me.move) return AimBar(w, me); // Grudge's Dash Barrage
            if (me.seaHold > 0) return InputFrame.Make(0, 0, 0, 0, rng.Chance(0.05 + level * 0.025) ? Btn.Jump : 0); // in the Kraken's sea: out of it
            if (w.krakenBy == me.port) return Slap(w, me);
            if (w.outageBy == me.port && Seek(w, me, out var seek)) return seek; // Freddy's Power Outage: off to find them
            var o = me.possessing >= 0 ? PossessDrive(w, me) : Decide(w, me);
            return InputFrame.Make(o.lx, o.ly, 0, 0, o.b);
        }

        // The Surge Meter's bars (Meter.cs): 2 to break out of a combo it's caught in (decided as it's hit), 1 to amplify a
        // special it has just started (decided as it starts one), never the last of a full meter (that's for the Circuit Breaker).
        bool burstWanted, ampWanted;
        bool MeterTime(SimWorld w, Fighter me)
        {
            if (!w.surge || w.SurgeReady(me)) return false;
            int bars = w.SurgeBars(me);
            if (burstWanted && (me.state == FState.HITSTUN || me.state == FState.TUMBLE) && me.hitstun > 12 && bars >= 2) return true;
            return ampWanted && me.state == FState.SPECIAL && me.stateFrame <= 6 && bars >= 1 && me.move != null
                   && Meter.AmpOf(GameData.Character(me.charId), me.move) is string amp && GameData.Character(me.charId).Move(amp) != null;
        }

        // The Surge Meter full: unleash the Circuit Breaker (Surge.cs) once it's been full a moment (sooner the stronger the
        // CPU), standing on the floor (never in place of a recovery) with a rival in play to hit. One that has to reach them
        // (BreakerSpec.reach: Mr. Monopoly's cane, Perry's kick) waits for a rival close in front (a little further once it's
        // been full a long while). Both bumpers set it off (Meter.cs).
        bool BreakerTime(SimWorld w, Fighter me)
        {
            if (!w.SurgeReady(me) || !me.grounded || me.possessing >= 0) return false;
            int heldFor = w.SurgeOwner(me).surgeFull;
            if (heldFor < Math.Max(0, 10 - level) * 45) return false;
            double reach = GameData.Character(me.charId).breaker?.reach ?? 0;
            if (heldFor > 900) reach *= 1.6; // (full a long while: less fussy)
            foreach (var f in w.fighters)
            {
                if (f.team == me.team || !f.IsActive || f.state == FState.RESPAWN) continue;
                if (reach <= 0) return true;
                double ahead = (f.x - me.x) * me.facing;
                if (ahead > 0 && ahead <= reach && Math.Abs(f.y - me.y) < 30) return true;
            }
            return false;
        }

        // Scourge's Kraken (SimWorld.TickKraken): a tentacle down wherever a rival is now.
        InputFrame Slap(SimWorld w, Fighter me)
        {
            var (x1, x2, _) = w.SolidFloor();
            foreach (var f in w.fighters)
            {
                if (f.team == me.team || !f.IsActive || f.seaHold > 0 || f.state == FState.KO || f.state == FState.RESPAWN) continue;
                double u = (f.x + f.vx * SimWorld.SLAP_DOWN * 0.5 - x1) / (x2 - x1);
                return u < 0.36 ? InputFrame.Make(-1) : u > 0.64 ? InputFrame.Make(1) : InputFrame.Make(0, 1);
            }
            return InputFrame.Neutral;
        }

        // Freddy's Power Outage (SimWorld.TickOutage): straight for the nearest of them frozen in the dark (he knows where they
        // are), a jump for one above him. Nobody left frozen: false (he fights on as usual).
        bool Seek(SimWorld w, Fighter me, out InputFrame inp)
        {
            inp = default;
            Fighter t = null;
            double bd = double.PositiveInfinity;
            foreach (var f in w.fighters)
            {
                if (f.blackout <= 0) continue;
                double d = Math.Abs(f.x - me.x) + Math.Abs(f.y - me.y);
                if (d < bd) { bd = d; t = f; }
            }
            if (t == null) return false;
            double dx = t.x - me.x;
            bool up = t.y > me.y + 14 && me.vy <= 0 && w.frame % 12 < 2;
            inp = InputFrame.Make(Math.Abs(dx) < 2 ? 0 : Math.Sign(dx), 0, 0, 0, up ? Btn.Jump : 0);
            return true;
        }

        // Grudge on her perch (SimWorld.Barrage): the bar turned onto the nearest rival within its length, and down it once it's on
        // them (the weaker the CPU, the longer it dithers and the looser its aim).
        InputFrame AimBar(SimWorld w, Fighter me)
        {
            var b = GameData.Character(me.charId).barrage;
            var t = Actions.Nearest(w, me);
            if (t == null) return InputFrame.Neutral;
            double dx = t.x - me.x, dy = t.y - me.y;
            var (bx, by) = SimWorld.BarDir(me);
            double off = Math.Abs(SimMath.Atan2(bx * dy - by * dx, bx * dx + by * dy)) * 180 / Math.PI;
            int waited = b.aim - me.barLeft;
            bool go = off < 4 + (9 - Math.Min(9, level)) && SimMath.Hypot(dx, dy) < b.length + 8 && waited > 24 + Math.Max(0, 9 - level) * 6;
            double len = Math.Max(1e-6, SimMath.Hypot(dx, dy));
            return InputFrame.Make(dx / len, dy / len, 0, 0, go && w.frame % 2 == 0 ? Btn.Attack : 0);
        }

        // Bill inside someone's body (SimWorld.Possess): his stick walks it to the nearer edge of the floor it's on, making it
        // punch itself on the way; there (or with its time nearly up) he bursts out, sending it off that way.
        static F PossessDrive(SimWorld w, Fighter me)
        {
            var v = w.fighters[me.possessing];
            var spec = GameData.Character(me.charId).possess;
            bool floor = v.possessX1 > -1e9 && v.possessX2 < 1e9;
            int dir = floor ? (v.x >= (v.possessX1 + v.possessX2) / 2 ? 1 : -1) : me.facing;
            double edge = dir > 0 ? v.possessX2 : v.possessX1;
            if ((floor && Math.Abs(edge - v.x) < 12) || v.possessTimer < 12) return new F(dir, 0, Btn.Special);
            if (spec != null && v.possessHits < spec.hits && v.hitlag == 0 && w.frame % 14 == 0) return new F(dir, 0, Btn.Attack);
            return new F(dir, 0);
        }

        // --- Training dummy ---------------------------------------------------------------------
        // Level 0 (or "stand"): stands still and takes hits on the stage (so combos can be practised
        // on it), but once it's knocked off it tries its hardest to get back: steers big launches
        // toward the stage, drifts back, double jumps when falling, uses its up special aimed at the
        // ledge (holding B for a held rise like Frozone's mist; Frozone also uses his ice slide for
        // distance), and climbs up from the ledge. No randomness (but "random" DI): the same
        // knock-off always gets the same recovery.
        // The other behaviours (dev mode, TRAINING): one thing over and over; it recovers the same way.
        InputFrame BehaviorThink(SimWorld w, Fighter me)
        {
            if (w.phase != "playing") return InputFrame.Make();
            behaviorClock++;
            var o = DummyDecide(w, me);
            if (me.state == FState.HITSTUN) afterLeft = afterHit == "shield" ? 45 : afterHit == "jump" ? 1 : 0; // (once it can act again)
            bool busy = me.state == FState.HITSTUN || me.state == FState.LEDGE_CATCH || me.state == FState.LEDGE_HANG || me.state == FState.CHUTE
                || me.state == FState.BURIED || me.state == FState.DOWN_WAIT || IsOffstage(w, me);
            if (!busy && afterLeft > 0 && (afterHit == "jump" || me.grounded)) // (a shield waits for the floor: in the air it's an air dodge)
            {
                afterLeft--;
                return InputFrame.Make(0, 0, 0, 0, afterHit == "jump" ? Btn.Jump : Btn.Shield);
            }
            if (busy || behavior == "stand" || behavior == "fight") return InputFrame.Make(o.lx, o.ly, 0, 0, o.b);
            var opp = PickOpponent(w, me);
            Bounds(w, out double l, out double r, out double _);
            switch (behavior)
            {
                case "walk":
                {
                    // back and forth across the middle of the stage, turning every two seconds (and at the edges)
                    double dir = (behaviorClock / 120) % 2 == 0 ? 1 : -1;
                    if (me.x > r - 40) dir = -1;
                    else if (me.x < l + 40) dir = 1;
                    return InputFrame.Make(dir * 0.55, 0);
                }
                case "jump":
                {
                    int t = behaviorClock % 70;
                    bool press = (t == 0 && me.grounded) || (t == 30 && !me.grounded);
                    return InputFrame.Make(0, 0, 0, 0, press ? Btn.Jump : 0);
                }
                case "shield":
                    return InputFrame.Make(0, 0, 0, 0, me.grounded ? Btn.Shield : 0);
                case "attack":
                {
                    if (opp == null) return InputFrame.Make();
                    double dx = opp.x - me.x;
                    if (Math.Abs(dx) > 34) return InputFrame.Make(Math.Sign(dx) * 0.6, 0);
                    if (Math.Sign(dx) != me.facing && Math.Abs(dx) > 2) return InputFrame.Make(Math.Sign(dx) * 0.3, 0); // turn to them
                    return InputFrame.Make(0, 0, 0, 0, behaviorClock % 14 == 0 ? Btn.Attack : 0);
                }
                case "shoot":
                {
                    if (opp == null) return InputFrame.Make();
                    double dx = opp.x - me.x;
                    if (Math.Sign(dx) != me.facing && Math.Abs(dx) > 2) return InputFrame.Make(Math.Sign(dx) * 0.3, 0); // turn to them
                    return InputFrame.Make(0, 0, 0, 0, me.grounded && behaviorClock % 90 == 0 ? Btn.Special : 0);
                }
                case "approach":
                {
                    if (opp == null) return InputFrame.Make();
                    double dx = opp.x - me.x;
                    return Math.Abs(dx) > 26 ? InputFrame.Make(Math.Sign(dx) * 0.55, 0) : InputFrame.Make();
                }
                case "smash":
                {
                    if (opp == null) return InputFrame.Make();
                    double dx = opp.x - me.x;
                    if (Math.Abs(dx) > 30) return InputFrame.Make(Math.Sign(dx) * 0.6, 0);
                    // a flick toward them with Attack (from a neutral stick the frame before): a forward smash
                    return behaviorClock % 70 == 0 ? InputFrame.Make(Math.Sign(dx == 0 ? me.facing : dx), 0, 0, 0, Btn.Attack) : InputFrame.Make();
                }
            }
            return InputFrame.Make();
        }

        F DummyDecide(SimWorld w, Fighter me)
        {
            var def = GameData.Character(me.charId);
            switch (me.state)
            {
                case FState.HITSTUN:
                    // DI a launch that could send it flying off, perpendicular to it and toward the stage
                    if (me.pendingLaunch != null && me.pendingLaunch.kb >= Mech.TUMBLE_THRESHOLD)
                    {
                        string mode = di;
                        if (mode == "random")
                        {
                            if (me.pendingLaunch != diFor) { diFor = me.pendingLaunch; diPick = rng.Int(0, 2); } // (one pick a launch)
                            mode = DIs[diPick];
                        }
                        if (mode == "none") return new F();
                        var d = DummyDI(me);
                        return mode == "out" ? new F(-d.lx, -d.ly) : d;
                    }
                    return new F();
                case FState.LEDGE_CATCH:
                    return new F();
                case FState.LEDGE_HANG:
                    return me.stateFrame < 12 ? new F() : new F(0, 1); // a beat, then climb up
                case FState.CHUTE: case FState.BURIED:
                    return ChuteEscape(w, me);
                case FState.DOWN_WAIT:
                    return me.stateFrame <= 1 ? new F(0, 0, Btn.Shield) : new F(); // knocked down: straight back up
            }
            if (!IsOffstage(w, me)) return new F();
            if (me.grounded)
            {
                // standing on something out past the stage (Frozone's own ice path, a brick): head back
                // to the stage before it melts / breaks (walking off its end, it recovers from there)
                Bounds(w, out double l, out double r, out double _);
                return new F(me.x > (l + r) / 2 ? -1 : 1, 0);
            }
            return DummyRecover(w, me, def);
        }

        // On Perry's parachute: drift back over the stage and mash a button to get free.
        static F ChuteEscape(SimWorld w, Fighter me)
        {
            Bounds(w, out double l, out double r, out double _);
            double dir = me.x > (l + r) / 2 ? -1 : 1;
            return new F(dir, 0, me.stateFrame % 2 == 0 ? Btn.Attack : 0);
        }

        static F DummyDI(Fighter me)
        {
            double a = me.pendingLaunch.angle * Math.PI / 180;
            double px = -SimMath.Sin(a), py = SimMath.Cos(a);
            double towardCenter = me.x > 0 ? -1 : 1;
            if (px * towardCenter + py * 0.4 < 0) { px = -px; py = -py; }
            return new F(px, py);
        }

        F DummyRecover(SimWorld w, Fighter me, CharacterDef def)
        {
            var L = NearestLedge(w, me);
            if (L == null) return new F();
            double side = L.side; // the ledge's outward side
            bool belowLedge = me.y < L.y - 4;
            bool inside = (me.x - L.x) * side < def.ecbW + 3; // over / under the stage, not out past its edge
            bool under = belowLedge && inside;
            double tx = L.x + side * (def.ecbW + 2), ty = L.y;  // where it hangs from the ledge
            double toward = under ? side : (Math.Sign(tx - me.x) != 0 ? Math.Sign(tx - me.x) : -side);
            double ax = tx - me.x, ay = ty + 6 - me.y, am = SimMath.Hypot(ax, ay);
            if (am == 0) am = 1;
            double dist = Math.Abs(tx - me.x);
            var upB = def.Move("uspecial");
            var sideB = def.Move("sspecial");
            switch (me.state)
            {
                case FState.SPECIAL:
                    if (me.move == "uspecial")
                    {
                        // steer at the ledge; a held rise (Frozone) keeps blasting until well above it
                        int hold = upB != null && upB.thrust != null && (me.y < L.y + 25 || dist > 40) ? Btn.Special : 0;
                        // balloons (Freddy) rise while the stick is held up: up, drifting toward the ledge
                        if (upB != null && upB.thrust != null && upB.thrust.holdUp && hold != 0) return new F(Math.Max(-0.6, Math.Min(0.6, ax / am)), 0.85, 0);
                        return new F(ax / am, ay / am, hold);
                    }
                    if (me.move == "sspecial" && sideB != null && sideB.icePath != null)
                        return new F(toward, belowLedge ? 1 : 0); // ice slide: climb back up to the stage
                    return new F(toward, 0);
                case FState.AIR:
                case FState.TUMBLE:
                case FState.LEDGE_TRUMPED:
                    break;
                default:
                    return new F(toward, 0); // helpless, dodging or attacking: just drift back
            }
            bool falling = me.vy + me.kby <= 0.2;
            bool jumpsLeft = me.jumpsUsed < 1 + def.doubleJumps;
            // a long way out: Frozone's ice slide covers distance (and climbs)
            if (sideB != null && sideB.icePath != null && !me.usedAir.Contains("sspecial") && dist > 90 && falling && !under)
                return new F(toward, 0, Btn.Special);
            // (a fresh press each time: a jump straight into the stage's underside leaves it falling with Jump still held)
            if (jumpsLeft && falling && (me.y < L.y + 10 || dist > 120)) return new F(toward, 0, (me.input.buttons & Btn.Jump) != 0 ? 0 : Btn.Jump);
            if (!jumpsLeft && falling && upB != null)
            {
                // under the stage: get out from under it first (unless it's that or fall to the blast zone)
                if (under && me.y > L.y - 150) return new F(side, 0);
                if (me.y < L.y + 30) return new F(toward * 0.3, 1, Btn.Special);
            }
            return new F(toward, 0);
        }

        F Shift()
        {
            var f = queue[0];
            queue.RemoveAt(0);
            return f;
        }

        F Decide(SimWorld w, Fighter me)
        {
            var r = rng;
            int lvl = level;
            var def = GameData.Character(me.charId);
            var opp = PickOpponent(w, me);

            // Punishing: the better CPUs catch an opponent stuck in the end of a missed attack, a landing, a broken
            // shield or a rebound (dropping a plain walk or dash they'd queued up for it)
            if (lvl >= 4 && opp != null && CanAct(me) && queue.TrueForAll(q => q.b == 0) && Punishable(opp) && r.Chance(0.08 * (lvl - 3)))
            {
                double pdx = opp.x - me.x, padx = Math.Abs(pdx);
                double pdir = JsSign(pdx) != 0 ? JsSign(pdx) : me.facing;
                if (Math.Abs(opp.y - me.y) < 12 && padx < 45)
                {
                    cooldown = Math.Max(1, 14 - lvl);
                    queue = new List<F>();
                    if (padx < 14 && pdir == me.facing)
                        return opp.percent > 90 - lvl * 3 ? new F(pdir, 0, Btn.Attack | Btn.Special) : new F(0, 0, Btn.Grab);
                    // too far, or facing away: dash in and dash attack
                    queue = Repeat(new F(pdir, 0), Math.Min(8, (int)(padx / 6)));
                    queue.Add(new F(pdir, 0, Btn.Attack));
                    return new F(pdir, 0);
                }
            }

            if (queue.Count > 0 && me.state != FState.HITSTUN && me.state != FState.GRABBED) return Shift();
            queue = new List<F>();

            switch (me.state)
            {
                case FState.KO:
                case FState.ELIMINATED:
                    return new F();
                case FState.RESPAWN:
                    return me.stateFrame > 40 + r.Int(0, 60) ? new F(0, 0, Btn.Jump) : new F();
                case FState.GRABBED:
                    if (r.Chance(0.1 + lvl * 0.08)) return new F(r.Chance(0.5) ? 1 : -1, 0, Btn.Attack);
                    return new F();
                case FState.HITSTUN:
                    return SurvivalDI(me);
                case FState.KNOCKDOWN:
                    return new F();
                case FState.DOWN_WAIT:
                {
                    // the better CPUs read where the opponent is: attack them off if they're on top of us, roll away
                    // from them if they're close, just stand if they're far
                    if (lvl >= 4 && opp != null && r.Chance(0.1 * lvl))
                    {
                        double gx = opp.x - me.x, gd = Math.Abs(gx) + Math.Abs(opp.y - me.y);
                        if (gd < 16) return new F(0, 0, Btn.Attack);
                        if (gd < 45) return new F(-JsSign(gx) != 0 ? -JsSign(gx) : -me.facing, 0);
                        return new F(0, 1);
                    }
                    int c = r.Int(0, 3);
                    if (c == 0) return new F(0, 0, Btn.Attack);
                    if (c == 1) return new F(1, 0);
                    if (c == 2) return new F(-1, 0);
                    return new F(0, 1);
                }
                case FState.LEDGE_CATCH:
                    return new F();
                case FState.LEDGE_HANG:
                    return LedgeOption(me, opp);
                case FState.GRAB_HOLD:
                    return ThrowOption(w, me);
                case FState.CHUTE: case FState.BURIED:
                    return ChuteEscape(w, me);
            }

            if ((me.state == FState.TUMBLE || me.state == FState.HITSTUN) && me.tumble && !techDecided && me.vy + me.kby < 0)
            {
                if (HeightAboveGround(w, me) < 8)
                {
                    techDecided = true;
                    if (r.Chance(0.15 + lvl * 0.09)) return new F(r.Int(-1, 1), 0, Btn.Shield);
                }
            }

            if (IsOffstage(w, me) && !me.grounded) return Recover(w, me, def);
            if (opp == null) return new F();

            if (cooldown > 0)
            {
                cooldown--;
                return IdleDrift(w, me, opp);
            }

            double dx = opp.x - me.x, dy = opp.y - me.y, adx = Math.Abs(dx);
            bool oppAttacking = (opp.state == FState.ATTACK || opp.state == FState.AIR_ATTACK || opp.state == FState.SPECIAL) && opp.stateFrame < 10;
            if (me.grounded && oppAttacking && adx < 30 && Math.Abs(dy) < 25 && r.Chance(0.04 * lvl))
            {
                int hold = r.Int(8, 20);
                if (r.Chance(0.3))
                {
                    queue = new List<F> { new F(0, 0, Btn.Shield), new F(0, -1, Btn.Shield) };
                    queue.AddRange(Repeat(new F(), 20));
                }
                else
                {
                    queue = Repeat(new F(0, 0, Btn.Shield), hold);
                    if (r.Chance(0.5)) queue.AddRange(new[] { new F(0, 0, Btn.Shield | Btn.Grab), new F() });
                    else queue.AddRange(new[] { new F(0, 0, Btn.Jump), new F(0, 0, Btn.Jump), new F(), new F(), new F(0, 0, Btn.Attack) });
                }
                return Shift();
            }

            cooldown = Math.Max(1, r.Int(14 - lvl, 30 - lvl * 2));
            return NeutralGame(w, me, opp, def);
        }

        // Grounded and free to start something (what NeutralGame acts from).
        static bool CanAct(Fighter me)
        {
            var s = me.state;
            return me.grounded && (s == FState.IDLE || s == FState.WALK || s == FState.DASH || s == FState.RUN || s == FState.CROUCH
                || s == FState.SKID || s == FState.TURN);
        }

        // On the ground and stuck for a while: landing lag, the end of an attack after its last hitbox, a broken shield,
        // a rebound.
        static bool Punishable(Fighter opp)
        {
            if (opp == null || !opp.grounded || opp.hitlag > 0) return false;
            if (opp.state == FState.SHIELD_BREAK || opp.state == FState.DIZZY || opp.state == FState.REBOUND) return true;
            if (opp.state == FState.LANDING) return opp.stateFrame < 4;
            if ((opp.state == FState.ATTACK || opp.state == FState.SPECIAL) && opp.move != null && !opp.charging)
            {
                var m = GameData.Character(opp.charId).Move(opp.move);
                if (m == null || m.hitboxes.Count == 0 || m.total <= 0) return false;
                int lastHit = 0;
                foreach (var hb in m.hitboxes) lastHit = Math.Max(lastHit, hb.end);
                return opp.stateFrame > lastHit && opp.stateFrame < m.total - 8;
            }
            return false;
        }

        static double HeightAboveGround(SimWorld w, Fighter f)
        {
            double best = double.PositiveInfinity;
            foreach (var s in w.Stage.surfaces)
            {
                if (f.x < s.x1 || f.x > s.x2) continue;
                double h = f.y - s.y;
                if (h >= -1 && h < best) best = h;
            }
            return best;
        }

        F SurvivalDI(Fighter me)
        {
            if (me.pendingLaunch == null) return new F();
            if (!rng.Chance(0.2 + level * 0.09)) return new F();
            double a = (me.pendingLaunch.angle * Math.PI) / 180;
            double ux = SimMath.Cos(a), uy = SimMath.Sin(a);
            double px = -uy, py = ux;
            double towardCenter = -JsSign(me.x);
            if (towardCenter == 0) towardCenter = 1;
            if (px * towardCenter + py * 0.4 < 0)
            {
                px = -px;
                py = -py;
            }
            return new F(px, py);
        }

        F LedgeOption(Fighter me, Fighter opp)
        {
            if (ledgeWait > 0)
            {
                ledgeWait--;
                return new F();
            }
            int c = rng.Int(0, 4);
            // the better CPUs pick their getup by where the opponent is: far away, just climb up; waiting by the
            // ledge, get past them (jump, roll) or attack them off it; in the middle of an attack there, drop and come back
            if (level >= 4 && opp != null && rng.Chance(0.1 * level))
            {
                double ox = Math.Abs(opp.x - me.x), oy = opp.y - me.y;
                bool near = ox < 35 && oy > -10 && oy < 40;
                bool swinging = opp.state == FState.ATTACK || opp.state == FState.SPECIAL || opp.state == FState.AIR_ATTACK;
                if (!near) c = rng.Chance(0.7) ? 0 : 1;
                else if (swinging) c = 4;
                else c = ox < 14 ? (rng.Chance(0.5) ? 3 : 2) : (rng.Chance(0.5) ? 1 : 2);
            }
            ledgeWait = 60;
            if (c == 0) return new F(me.facing, 0);
            if (c == 1) return new F(0, 0, Btn.Jump);
            if (c == 2) return new F(0, 0, Btn.Shield);
            if (c == 3) return new F(0, 0, Btn.Attack);
            queue = Repeat(new F(), 6);
            queue.Add(new F(me.facing, 0, Btn.Jump));
            queue.AddRange(Repeat(new F(me.facing, 0), 20));
            return new F(-me.facing, 0);
        }

        F ThrowOption(SimWorld w, Fighter me)
        {
            if (me.stateFrame < 6) return new F();
            Bounds(w, out double l, out double rr, out double t);
            double edgeAhead = me.facing > 0 ? rr - me.x : me.x - l;
            double edgeBehind = me.facing > 0 ? me.x - l : rr - me.x;
            if (rng.Chance(0.3)) return new F(0, 0, Btn.Attack);
            if (edgeBehind < edgeAhead && rng.Chance(0.7)) return new F(-me.facing, 0);
            int c = rng.Int(0, 2);
            return c == 0 ? new F(me.facing, 0) : c == 1 ? new F(0, 1) : new F(0, -1);
        }

        F Recover(SimWorld w, Fighter me, CharacterDef def)
        {
            var L = NearestLedge(w, me);
            if (L == null) return new F(me.x > 0 ? -1 : 1, 0);
            bool under = me.y < L.y - 4 && (me.x - L.x) * L.side < def.ecbW + 3;
            double toward = under ? L.side : (JsSign(L.x - me.x) != 0 ? JsSign(L.x - me.x) : 1);
            double tx = L.x + L.side * (def.ecbW + 2);
            double ty = L.y + 4;
            double below = L.y - me.y;
            bool busy = me.state == FState.SPECIAL || me.state == FState.FALL_SPECIAL || me.state == FState.AIR_DODGE || me.state == FState.AIR_ATTACK;
            if (busy)
            {
                if (me.state == FState.SPECIAL && me.move == "uspecial")
                {
                    double ax = tx - me.x, ay = ty - me.y;
                    double m = SimMath.Hypot(ax, ay);
                    if (m == 0) m = 1;
                    // a held rise (Frozone's mist, Perry's jetpack) only lifts while B is held
                    var um = def.Move(me.move);
                    int hold = um != null && um.thrust != null && me.y < L.y + 25 ? Btn.Special : 0;
                    if (um != null && um.thrust != null && um.thrust.holdUp && hold != 0) return new F(Math.Max(-0.6, Math.Min(0.6, ax / m)), 0.85, 0);
                    return new F(ax / m, ay / m, hold);
                }
                return new F(toward, 0);
            }
            bool jumpsLeft = me.jumpsUsed < 1 + def.doubleJumps;
            bool falling = me.vy + me.kby <= 0.2;
            if (me.state == FState.TUMBLE || me.state == FState.AIR || me.state == FState.LEDGE_TRUMPED)
            {
                if (jumpsLeft && falling && below > -12) return new F(toward, 0.3, Btn.Jump);
                double dist = Math.Abs(tx - me.x);
                if (!jumpsLeft && falling && !under && (below > -4 || dist > 30))
                {
                    double ax = tx - me.x, ay = ty + 2 - me.y;
                    double m = SimMath.Hypot(ax, ay);
                    if (m == 0) m = 1;
                    queue = Repeat(new F(ax / m, ay / m), 12);
                    return new F(toward * 0.3, 1, Btn.Special);
                }
                if (!me.usedAir.Contains("sspecial") && below > 10 && dist > 45 && rng.Chance(0.3)) return new F(toward, 0, Btn.Special);
            }
            return new F(toward, 0);
        }

        static F IdleDrift(SimWorld w, Fighter me, Fighter opp)
        {
            if (me.state == FState.RUN || me.state == FState.DASH || me.state == FState.WALK)
            {
                Bounds(w, out double l, out double r, out double t);
                if (me.x < l + 12 || me.x > r - 12) return new F(-JsSign(me.x), 0);
                return new F(me.facing, 0);
            }
            if (!me.grounded && me.state == FState.AIR) return new F(JsSign(opp.x - me.x) * 0.6, 0);
            return new F();
        }

        F NeutralGame(SimWorld w, Fighter me, Fighter opp, CharacterDef def)
        {
            var r = rng;
            int lvl = level;
            double dx = opp.x - me.x, dy = opp.y - me.y, adx = Math.Abs(dx);
            double dir = JsSign(dx) != 0 ? JsSign(dx) : me.facing;
            Bounds(w, out double bl, out double br, out double bt);
            bool oppOff = IsOffstage(w, opp);

            if (!me.grounded)
            {
                if (adx < 20 && Math.Abs(dy) < 18 && me.state == FState.AIR)
                {
                    if (dy > 8) return new F(0, 1, Btn.Attack);
                    if (dy < -8) return new F(0, -1, Btn.Attack);
                    return new F(dir == me.facing ? dir : -me.facing, 0, Btn.Attack);
                }
                return new F(dir * 0.8, 0);
            }

            var s = me.state;
            if (!(s == FState.IDLE || s == FState.WALK || s == FState.DASH || s == FState.RUN || s == FState.CROUCH || s == FState.SKID ||
                  s == FState.TURN || s == FState.LANDING)) return new F();

            // Baymax low on battery, with room to spare: he holds his recharge (it stops once he's full)
            var nsp = def.Move("nspecial");
            bool recharge = nsp != null && nsp.rechargeFrom >= 0;
            if (recharge && def.battery != null && me.battery < def.battery.max * 0.3 && (adx > 90 || oppOff))
            {
                queue = Repeat(new F(0, 0, Btn.Special), 60);
                return new F(0, 0, Btn.Special);
            }

            if (oppOff)
            {
                double edgeX = dx > 0 ? br - 12 : bl + 12;
                if (Math.Abs(edgeX - me.x) > 6) return new F(JsSign(edgeX - me.x), 0);
                if (adx < 32 && opp.y > bt - 20 && r.Chance(0.05 * lvl))
                {
                    queue = new List<F> { new F(0, 0, Btn.Jump | Btn.Attack), new F(dir, 0), new F(dir, 0), new F(dir, 0) };
                    return new F(dir, 0, Btn.Jump | Btn.Attack);
                }
                return new F();
            }

            if ((me.x < bl + 10 && dir < 0) || (me.x > br - 10 && dir > 0))
            {
                if (adx > 20) return new F(-dir, 0);
            }

            if (adx < 14 && dy > 12 && dy < 40)
            {
                if (r.Chance(0.5)) return new F(0, 1, Btn.Attack | Btn.Special);
                // a full jump (jump held on the way up) into an up air
                queue = Repeat(new F(0, 0, Btn.Jump), 9);
                queue.Add(new F(0, 1, Btn.Jump | Btn.Attack));
                return Shift();
            }

            if ((opp.state == FState.KNOCKDOWN || opp.state == FState.DOWN_WAIT) && adx < 20)
            {
                if (adx > 10) return new F(dir, 0);
                return new F(0, -0.6, Btn.Attack);
            }

            if (adx < 13 && Math.Abs(dy) < 10)
            {
                if (dir != me.facing) return new F(dir * 0.5, 0);
                int c = r.Int(0, 9);
                bool killPercent = opp.percent > 90 - lvl * 3;
                if (killPercent && c < 4) return new F(dir, 0, Btn.Attack | Btn.Special);
                if (c < 2) return new F(0, 0, Btn.Grab);
                if (c < 4)
                {
                    queue = new List<F> { new F(), new F(0, 0, Btn.Attack), new F(), new F(0, 0, Btn.Attack), new F(), new F(), new F(0, 0, Btn.Attack) };
                    return new F(0, 0, Btn.Attack);
                }
                if (c < 5) return new F(0, -0.6, Btn.Attack);
                if (c < 6) return new F(0, 0.6, Btn.Attack);
                if (c < 7) return new F(dir * 0.6, 0, Btn.Attack);
                if (c < 8) return new F(0, -1, Btn.Attack | Btn.Special);
                queue = Repeat(new F(0, 0, Btn.Shield), r.Int(6, 16));
                return Shift();
            }

            if (adx < 45)
            {
                int c = r.Int(0, 9);
                if (def.recon != null && def.recon.pose == "hands" && adx > 40 && r.Chance(me.recon ? 0.07 : 0.22)) return new F(0, -1, Btn.Special); // (Koko, with room to: his other stance)
                if (c < 3)
                {
                    queue = new List<F> { new F(dir, 0), new F(dir, 0), new F(dir, 0), new F(dir, 0), new F(dir, 0), new F(dir, 0, Btn.Attack) };
                    queue.AddRange(Repeat(new F(dir, 0), 14));
                    queue.Add(new F(0, -1));
                    return new F(dir, 0, Btn.Jump);
                }
                if (c < 5)
                {
                    var q = Repeat(new F(dir, 0), r.Int(3, 8));
                    q.Add(r.Chance(0.5) ? new F(dir, 0, Btn.Attack) : new F(dir, 0, Btn.Grab));
                    queue = q;
                    return new F(dir, 0);
                }
                if (c < 6)
                {
                    queue = Repeat(new F(-dir, 0), 4);
                    queue.AddRange(Repeat(new F(dir, 0), 4));
                    queue.Add(new F());
                    return new F(dir, 0);
                }
                if (c < 7 && nsp != null && !recharge) return new F(dir == me.facing ? 0 : dir * 0.3, 0, Btn.Special);
                if (c < 8)
                {
                    queue = Repeat(new F(dir, 0, Btn.Jump), 12); // held: a full jump in
                    queue.AddRange(Repeat(new F(dir, 0), 8));
                    queue.Add(new F(dir, 0, Btn.Attack));
                    queue.AddRange(Repeat(new F(dir, 0), 10));
                    return new F(dir, 0, Btn.Jump);
                }
                return new F(dir * 0.5, 0);
            }

            if (def.recon != null && def.recon.pose == "hands" && r.Chance(me.recon ? 0.08 : 0.3)) return new F(0, -1, Btn.Special);
            if (nsp != null && def.projectiles.Count > 0 && r.Chance(0.25))
            {
                if (dir != me.facing) return new F(dir * 0.5, 0);
                return recharge ? new F(dir, 0, Btn.Special) : new F(0, 0, Btn.Special); // (Baymax: his rocket fist, his side special)
            }
            queue = Repeat(new F(dir, 0), r.Int(8, 20));
            return new F(dir, 0);
        }
    }
}
