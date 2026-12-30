// =============================================================================
// Finn.cs - Finn's kit (opt-in by data: CharacterDef.finn, FinnSpec).
//
//   * Puddles: his water moves leave some on the floor. Standing in one of his own (and for a moment after) he walks, runs and turns
//     faster. They do nothing to anyone else. Five at most: the oldest dries up. One spilled into another makes it wider.
//   * Inhale (neutral special): while it's held, an opponent's shot that comes near his mouth goes down. He keeps it for as long as he
//     likes; the next neutral special spits it back, harder than it came. With nothing swallowed, letting go is a weak squirt.
//   * The wave (side special): it lifts him and carries him off. Jump, special, a wall or the end of the ride, and he hops off it while
//     it goes on by itself.
//   * The tide (his ultimate): he yells, and a wave as high as a platform comes in from behind him, picks him up and crosses the stage.
//     Whoever it meets goes under with him (the cutscene). If it meets nobody it runs off the end of the stage, and he hops off before.
//   * The whirlpool (his second Power): it drags in everyone near it, and leaves a big puddle.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        public const string Pool = "finn";

        void TickFinn(Fighter f, CharacterDef def)
        {
            var s = def.finn;
            if (s == null) return;
            if (f.tide > 0) TickTide(f);
            if (InPool(f))
            {
                if (f.swift == 0) events.Add(new SimEvent { type = "finWet", port = f.port, x = f.x, y = f.y, dir = f.facing });
                f.swift = s.puddle.grace + 1;
                f.swiftBy = s.puddle.speed;
                f.swiftAccel = s.puddle.accel;
            }
            else if (f.swift > 0) f.swift--;
            f.surfing = f.state == FState.SPECIAL && f.move == s.wave.move;
        }

        // Standing in a puddle of his own?
        public bool InPool(Fighter f)
        {
            if (!f.grounded) return false;
            foreach (var p in puddles) if (p.owner == f.port && p.kind == Pool && Math.Abs(f.x - p.x) <= p.w + 1.5 && Math.Abs(f.y - p.y) < 2) return true;
            return false;
        }

        // Puddle speed, for the walk, the dash, the run and the air (StageItems.Speed), and how fast he gets up to it.
        public static double Swift(Fighter f) => f.swift > 0 ? f.swiftBy : 1;
        public static double SwiftAccel(Fighter f) => f.swift > 0 ? f.swiftAccel : 1;

        // A move's "puddle" event: on the floor under (x ahead of him), if there's floor there.
        public void FinnPuddle(Fighter f, CharacterDef def, double ahead, double w, int life)
        {
            double x = f.x + f.facing * ahead, best = double.NegativeInfinity;
            Surface on = null;
            foreach (var s in Stage.surfaces)
            {
                double y = x >= s.x1 && x <= s.x2 ? s.YAt(x) : double.NegativeInfinity;
                if (y <= f.y + 2 && y > f.y - 8 && y > best) { best = y; on = s; }
            }
            if (on != null) SpawnPool(f.port, x, best, w, life);
        }

        void SpawnPool(int owner, double x, double y, double w, int life)
        {
            var spec = GameData.Character(fighters[owner])?.finn?.puddle;
            int max = spec?.max ?? 5;
            double a = x - w, b = x + w;
            foreach (var p in puddles) // into one that's there already: one wider puddle
            {
                if (p.owner != owner || p.kind != Pool || Math.Abs(p.y - y) > 1 || Math.Abs(p.x - x) > (p.w + w) * 0.7) continue;
                a = Math.Min(a, p.x - p.w);
                b = Math.Max(b, p.x + p.w);
                life = Math.Max(life, p.life);
                p.life = 0;
            }
            puddles.RemoveAll(p => p.life <= 0);
            double mid = (a + b) / 2, half = Math.Min((b - a) / 2, Math.Max(w, MaxPool));
            foreach (var s in Stage.surfaces) // (never out over an edge)
            {
                if (x < s.x1 || x > s.x2 || Math.Abs(s.YAt(x) - y) > 1) continue;
                double l = Math.Max(s.x1, mid - half), r = Math.Min(s.x2, mid + half);
                mid = (l + r) / 2;
                half = (r - l) / 2;
                break;
            }
            while (puddles.FindAll(p => p.owner == owner && p.kind == Pool).Count >= max) puddles.Remove(puddles.Find(p => p.owner == owner && p.kind == Pool));
            puddles.Add(new Puddle { uid = nextUid++, owner = owner, x = mid, y = y, w = half, life = life, kind = Pool });
            events.Add(new SimEvent { type = "puddle", port = owner, x = mid, y = y, id = Pool, level = half });
        }
        const double MaxPool = 20;

        // A tick of one of his specials before its events run. True: it's dealt with.
        public bool FinnSpecial(Fighter f, CharacterDef def, MoveDef m)
        {
            var s = def.finn;
            if (s == null) return false;
            if (f.move == s.inhale.move) return Inhale(f, def, s.inhale);
            if (f.move == s.inhale.spit) return SpitOut(f, def, s.inhale);
            if (f.move == "sspecial")
            {
                f.vx *= 0.88;
                if (f.stateFrame < s.wave.ready) return false;
                f.EnterState(FState.SPECIAL, s.wave.move, true);
                f.loopFrames = 0;
                f.vx = f.facing * s.wave.speed * 0.5;
                f.surfing = true;
                return true;
            }
            if (f.move == s.wave.move) return WaveRide(f, def, s.wave);
            if (f.move == s.whirl.move) Whirlpool(f, s.whirl);
            if (f.move == TideCall && f.stateFrame == TideAt) CallTide(f);
            if (f.move == TideCall && f.tide > 0 && (f.tideX - f.x) * f.tideDir > -3)
            {
                f.EnterState(FState.SPECIAL, TideRide, true);
                f.grounded = false;
                f.groundId = -1;
                return true;
            }
            if (f.move == TideRide) return RideTide(f, s);
            return false;
        }

        // --- Inhale -----------------------------------------------------------------------------------------------------------------
        bool Inhale(Fighter f, CharacterDef def, InhaleSpec s)
        {
            if (f.grounded) f.vx *= 0.8;
            if (f.belly > 0) { f.EnterState(FState.SPECIAL, s.spit, true); return true; } // (there's something down there already)
            if (f.stateFrame < s.from) return false;
            double mx = f.x + f.facing * s.x, my = f.y + s.y;
            foreach (var p in projectiles)
            {
                if (p.dead || p.heldBy >= 0 || p.owner == f.port || p.owner < 0 || p.owner >= fighters.Count || fighters[p.owner].team == f.team) continue;
                var pd = GameData.Character(p).projectiles[p.id];
                if (!pd.Reflectable) continue;
                double reach = s.r + pd.r * p.big;
                if (SimMath.Hypot(p.x - mx, p.y - my) > reach && SimMath.Hypot(p.x - f.x, p.y - my) > reach) continue;
                p.dead = true;
                f.belly = SimMath.Clamp((pd.hitbox?.dmg ?? 0) * p.power * s.mult, s.@base, s.cap);
                f.EnterState(FState.SPECIAL, s.gulp, true);
                events.Add(new SimEvent { type = "finGulp", port = f.port, x = p.x, y = p.y, dir = f.facing, level = f.belly / s.cap });
                return true;
            }
            if (f.stateFrame >= s.to || (f.stateFrame >= s.min && !f.Held(Btn.Special))) { f.EnterState(FState.SPECIAL, s.squirt, true); return true; }
            return false;
        }

        bool SpitOut(Fighter f, CharacterDef def, InhaleSpec s)
        {
            if (f.grounded) f.vx *= 0.85;
            if (f.stateFrame != s.at || f.belly <= 0) return false;
            var pd = def.projectiles[s.shot];
            Projectiles.Spawn(this, f, def, s.shot, 12, s.y);
            var p = projectiles[projectiles.Count - 1];
            p.power = f.belly / Math.Max(1, pd.hitbox.dmg);
            p.big = 1 + 0.45 * SimMath.Clamp((f.belly - s.@base) / Math.Max(1, s.cap - s.@base), 0, 1);
            f.belly = 0;
            return false;
        }

        // --- The wave ---------------------------------------------------------------------------------------------------------------
        bool WaveRide(Fighter f, CharacterDef def, WaveSpec s)
        {
            f.driftMult = 0;
            f.noFriction = true;
            if (f.stateFrame >= 40) { f.stateFrame = 1; f.hitVictims.Clear(); }
            // Off the edge of the arena with nothing under him, it soon drops away.
            if (!f.grounded && !FloorUnder(f)) f.loopFrames = Math.Max(f.loopFrames, s.frames - s.air);
            bool jump = f.Consume(BI.Jump), done = ++f.loopFrames >= s.frames;
            if (jump || done || (f.loopFrames > s.min && f.Consume(BI.Special))) { WaveAlone(f, def, s); return true; }
            double x = Math.Abs(f.input.lx) > Mech.STICK_DEADZONE ? f.input.lx : 0;
            bool back = x * f.facing < -0.35; // (he can hold it back, never turn it)
            f.vx = SimMath.Approach(f.vx, f.facing * s.speed * (back ? 0.55 : 1), back ? s.accel * 1.6 : s.accel);
            if (!f.grounded && f.vy < -1.1) f.vy = -1.1;
            if (f.grounded && f.loopFrames % 16 == 8) FinnPuddle(f, def, -4, s.puddle, 200);
            return false;
        }

        // Off it he hops, and it goes on.
        void WaveAlone(Fighter f, CharacterDef def, WaveSpec s, bool hit = false)
        {
            double v = f.vx;
            if (!hit)
            {
                Projectiles.Spawn(this, f, def, s.shot, 4, 0.2);
                var p = projectiles[projectiles.Count - 1];
                p.facing = f.facing;
                p.vx = f.facing * Math.Max(s.speed, Math.Abs(v));
                foreach (int port in f.hitVictims) p.hitPorts.Add(port);
            }
            f.EnterState(FState.SPECIAL, s.outMove, true);
            f.grounded = false;
            f.groundId = -1;
            f.vx = hit ? -f.facing * 0.7 : v * 0.35;
            f.vy = s.jump;
            events.Add(new SimEvent { type = "finHop", port = f.port, x = f.x, y = f.y, dir = f.facing });
        }

        // After he's moved: the wave into a wall. It breaks there, and he's washed back off it.
        void FinnMoved(Fighter f, CharacterDef def, PhysicsResult res)
        {
            var s = def.finn.wave;
            if (f.state != FState.SPECIAL || f.move != s.move || res.wall != -f.facing) return;
            events.Add(new SimEvent { type = "finBreak", port = f.port, x = f.x + f.facing * 6, y = f.y + 5, dir = f.facing });
            WaveAlone(f, def, s, true);
        }

        // --- The tide ---------------------------------------------------------------------------------------------------------------
        const string TideCall = "breaker", TideRide = "breakerRide", TideTook = "breakerThrow";
        const int TideAt = 20;                       // the frame of his yell it starts on
        const double TideSpeed = 2.6, TideFrom = 36; // how fast; how far behind him it starts
        public const int TideGone = 66;              // ticks to go down in

        void CallTide(Fighter f)
        {
            f.tide = 1;
            f.tideOut = 0;
            f.tideWith = 0;
            f.tideDir = f.facing;
            f.tideX = f.x - f.facing * TideFrom;
            double wide = 0;
            f.tideY = f.y - 9;
            f.tideEdge = f.x + f.facing * 80; // (over nothing: this far)
            foreach (var g in Stage.surfaces) // the widest floor under him: the stage's own, not the platform he may be on
            {
                if (f.x < g.x1 || f.x > g.x2 || g.x2 - g.x1 <= wide) continue;
                double y = g.YAt(f.x);
                if (y > f.y + 1 || y < f.y - 70) continue;
                wide = g.x2 - g.x1;
                f.tideY = y;
                f.tideEdge = f.facing > 0 ? g.x2 : g.x1;
            }
            events.Add(new SimEvent { type = "finTide", port = f.port, x = f.tideX, y = f.tideY, dir = f.facing });
        }

        static bool TideLive(Fighter f) => f.tide > 0 && f.tideOut == 0 && f.state == FState.SPECIAL && (f.move == TideCall || f.move == TideRide);

        void TickTide(Fighter f)
        {
            f.tide++;
            bool his = TideLive(f) || (f.state == FState.THROW && f.move == TideTook);
            f.tideX += f.tideDir * TideSpeed * (f.tideOut > 0 ? 1 - 0.75 * f.tideOut / TideGone : 1);
            if (f.tideOut == 0 && (!his && f.tideOut == 0 && f.move != Finn(f)?.wave.outMove || (f.tideX - f.tideEdge) * f.tideDir > 0)) f.tideOut = 1;
            else if (f.tideOut > 0 && ++f.tideOut > TideGone) { f.tide = 0; return; }
            if (his) foreach (var v in fighters) if (InTide(f, v)) f.tideWith |= 1 << v.port;
        }

        static FinnSpec Finn(Fighter f) => GameData.Character(f).finn;

        bool InTide(Fighter f, Fighter v) =>
            v.team != f.team && v.player != f.player && v.IsActive && !Combat.IsIntangible(v)
            && (v.x - f.tideX) * f.tideDir is > -17 and < 11 && v.y - f.tideY is > -9 and < 36;

        // Whoever it has reached this tick, nearest its front first, for Combat to settle with the other grabs.
        public Fighter TideCatch(Fighter f)
        {
            if (!TideLive(f)) return null;
            Fighter best = null;
            foreach (var v in fighters) if (InTide(f, v) && (best == null || (v.x - best.x) * f.tideDir > 0)) best = v;
            return best;
        }

        // On it, up near its top, as far as the end of the floor; there he hops off, and it goes over without him.
        bool RideTide(Fighter f, FinnSpec s)
        {
            f.driftMult = 0;
            f.noFriction = true;
            if (f.stateFrame >= 40) f.stateFrame = 1;
            if (f.tide == 0 || f.tideOut > 0 || (f.tideEdge - f.x) * f.tideDir < 11)
            {
                f.EnterState(FState.SPECIAL, s.wave.outMove, true);
                f.vx = 0;
                f.vy = s.wave.jump * 0.7;
                events.Add(new SimEvent { type = "finHop", port = f.port, x = f.x, y = f.y, dir = f.facing });
                return true;
            }
            f.grounded = false;
            f.groundId = -1;
            f.vx = SimMath.Approach(f.vx, f.tideDir * TideSpeed, 0.5);
            f.vy = Math.Max(-1.6, Math.Min(1.8, (f.tideY + 13 - f.y) * 0.22));
            return false;
        }

        // The cutscene begins: the wave is over them all. Back from it he is on the floor it ran over.
        void TideOver(Fighter f)
        {
            if (f.tide == 0) return;
            f.tide = 0;
            f.x = f.tideDir > 0 ? Math.Min(f.x, f.tideEdge - 11) : Math.Max(f.x, f.tideEdge + 11);
            f.y = f.prevY = f.tideY;
            f.prevX = f.x;
            f.vx = f.vy = 0;
        }

        // The geyser: everyone else it took goes up with the one he holds.
        public void TideThrow(Fighter f, int held)
        {
            foreach (var v in fighters)
                if ((f.tideWith & (1 << v.port)) != 0 && v.port != held && v.IsActive && v.grabPartner < 0)
                    pendingThrows.Add(new PendingThrow { attacker = f.port, victim = v.port, move = f.move, assisted = false });
            f.tideWith = 0;
        }

        // --- The whirlpool ----------------------------------------------------------------------------------------------------------
        void Whirlpool(Fighter f, WhirlSpec s)
        {
            if (f.stateFrame == s.at) FinnPuddle(f, GameData.Character(f), 0, s.puddle, s.life);
            if (f.stateFrame < s.from || f.stateFrame > s.to || f.hitlag > 0) return;
            foreach (var v in fighters)
            {
                if (v.port == f.port || v.team == f.team || !v.IsActive || Combat.IsIntangible(v)) continue;
                double dx = f.x - v.x, d = Math.Abs(dx), dy = v.y - f.y;
                if (d > s.reach || dy > s.high || dy < -12 || d < 5) continue;
                double k = 1 - 0.55 * d / s.reach; // (harder the nearer they are)
                Physics.Nudge(v, GameData.Character(v), Stage, Math.Sign(dx) * Math.Min(s.pull * k, d - 5));
                if (!v.grounded && dy > 6) v.vy -= s.lift;
            }
        }
    }
}
