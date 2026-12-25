// =============================================================================
// Rollback.cs - an online match on one machine: it never waits for the others to press something. A tick is played at
// once with what this player pressed and, for the others, what they were last holding. When what they really pressed
// arrives and it was something else, the match goes back to that tick (a copy of the world is kept for each) and plays
// forward again to now, all within the same frame. Only when the others are more than MaxAhead ticks behind does it wait.
//
// Everyone's inputs come from the server (GameServer), which has the last word on them: also on a player who has gone,
// whose fighter is out of the match from the same tick everywhere (SimWorld.Forfeit). Every second each machine works out
// a fingerprint of a tick nothing can change any more (Digest); if they ever differ, the matches have come apart.
//
// `events` is what to show and sound for the tick just played: its own, and those of the ticks played over again that
// weren't there the first time. A knockout is only shown once it's certain.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public sealed class Rollback
    {
        public const int MaxAhead = 10;       // ticks played on a guess at most
        public const int DigestEvery = 60;
        const int Kept = 1024;                // ticks of inputs kept
        const int Ring = MaxAhead + 6;

        public readonly int players, me, delay;
        public SimWorld world;
        public int tick;                      // the next tick to play
        public readonly int[] goneAt;         // the first tick a player who left isn't in (int.MaxValue: here)
        public readonly List<SimEvent> events = new List<SimEvent>();
        public int digestTick = -1;
        public ulong digest;
        public int rewinds, rewound, deepest; // how often it went back, how many ticks it played again, the most at once

        readonly InputFrame[,] real, used;    // by player and tick: what they pressed, what was played
        readonly int[] known;                 // every tick before this is in, per player
        readonly SimWorld[] kept = new SimWorld[Ring];
        readonly int[] keptAt = new int[Ring];
        int wrong = int.MaxValue;             // the first tick played on a wrong guess
        readonly List<(int tick, SimEvent e, bool seen)> shown = new List<(int, SimEvent, bool)>();
        readonly List<(int tick, SimEvent e)> held = new List<(int, SimEvent)>();

        public Rollback(SimWorld world, int players, int me, int delay)
        {
            this.world = world;
            this.players = players;
            this.me = me;
            this.delay = Math.Max(0, Math.Min(8, delay));
            real = new InputFrame[players, Kept];
            used = new InputFrame[players, Kept];
            known = new int[players];
            goneAt = new int[players];
            for (int p = 0; p < players; p++) { known[p] = this.delay; goneAt[p] = int.MaxValue; } // (the first ticks: nobody has pressed anything yet)
            for (int i = 0; i < Ring; i++) keptAt[i] = -1;
        }

        public int Known(int p) => known[p];

        // Every tick before this one has everybody's real inputs.
        public int Certain => Math.Min(Sure, tick);

        int Sure
        {
            get
            {
                int c = int.MaxValue;
                for (int p = 0; p < players; p++) c = Math.Min(c, goneAt[p] <= known[p] ? int.MaxValue : known[p]);
                return c;
            }
        }

        public bool CanPlay => tick - Certain < MaxAhead;

        // The match is over, and nothing that can still arrive changes that.
        public bool Over => world.phase == "gameover" && overSince >= 0 && Certain > overSince;
        int overSince = -1;

        // What this player presses, for the tick `delay` from now. Once a tick, before Play.
        public bool NeedsMine => known[me] <= tick + delay;
        public void Mine(InputFrame f) => Add(me, known[me], NetInput.RoundTrip(f));
        public InputFrame Input(int p, int t) => real[p, t % Kept];

        // An input of `p`'s for tick `t` (anything but the next one of theirs is left: it's in already, or comes again).
        public void Add(int p, int t, InputFrame f)
        {
            if (t != known[p] || t - tick >= Kept / 2) return;
            real[p, t % Kept] = f;
            known[p] = t + 1;
            if (t < tick && !used[p, t % Kept].Equals(f) && t < goneAt[p]) wrong = Math.Min(wrong, t);
        }

        public void Gone(int p, int at)
        {
            if (goneAt[p] <= at) return;
            goneAt[p] = at;
            if (at < tick) wrong = Math.Min(wrong, at);
        }

        // What everybody was played as pressing in tick `t` (for good, once it's certain).
        public InputFrame[] Played(int t)
        {
            var a = new InputFrame[players];
            for (int p = 0; p < players; p++) a[p] = used[p, t % Kept];
            return a;
        }

        InputFrame At(int p, int t)
        {
            if (t >= goneAt[p]) return InputFrame.Neutral;
            if (t < known[p]) return real[p, t % Kept];
            return known[p] > 0 ? real[p, (known[p] - 1) % Kept] : InputFrame.Neutral; // (a guess: still holding the same)
        }

        // One tick on (first the ones played on a wrong guess, over again). `world` may be another copy afterwards.
        public void Play()
        {
            events.Clear();
            Correct();
            Step(tick, false, false);
            tick++;
            Settle();
        }

        // Played over again without a tick more (while waiting for the others).
        public void Correct()
        {
            if (wrong >= tick) { wrong = int.MaxValue; return; }
            int from = wrong;
            wrong = int.MaxValue;
            var w = keptAt[from % Ring] == from ? kept[from % Ring] : null;
            if (w == null) return; // (can't happen: nothing is played further than it's kept)
            world = w.Clone();
            overSince = -1;
            for (int i = 0; i < shown.Count; i++) if (shown[i].tick >= from) shown[i] = (shown[i].tick, shown[i].e, false);
            held.RemoveAll(h => h.tick >= from);
            rewinds++;
            rewound += tick - from;
            deepest = Math.Max(deepest, tick - from);
            for (int t = from; t < tick; t++) Step(t, true, t == from);
        }

        void Step(int t, bool again, bool have)
        {
            // (kept as it was before the tick: not one that is certain already, which is never gone back to, but for its fingerprint)
            if (!have && (t >= Sure || t % DigestEvery == 0)) { kept[t % Ring] = world.Clone(); keptAt[t % Ring] = t; }
            for (int p = 0; p < players; p++) if (goneAt[p] == t) world.Forfeit(p);
            var a = new InputFrame[players];
            for (int p = 0; p < players; p++) a[p] = used[p, t % Kept] = At(p, t);
            world.Step(a);
            if (world.phase == "gameover") { if (overSince < 0) overSince = t; }
            else overSince = -1;
            foreach (var e in world.events) Show(t, e, again);
        }

        static bool Weighty(SimEvent e) => e.type == "ko" || e.type == "game";

        void Show(int t, SimEvent e, bool again)
        {
            if (Weighty(e)) { held.Add((t, e)); return; }
            if (again)
                for (int i = 0; i < shown.Count; i++)
                {
                    var s = shown[i];
                    if (s.seen || Math.Abs(s.tick - t) > 3 || s.e.type != e.type || s.e.port != e.port || s.e.id != e.id || s.e.attacker != e.attacker) continue;
                    shown[i] = (s.tick, s.e, true); // (the same as before, or a tick or two off: it has been seen)
                    return;
                }
            events.Add(e);
            shown.Add((t, e, true));
        }

        void Settle()
        {
            int c = Certain;
            for (int i = 0; i < held.Count; i++)
                if (held[i].tick < c) { events.Add(held[i].e); held.RemoveAt(i--); }
            shown.RemoveAll(s => s.tick < tick - Ring - 4);
            int d = c / DigestEvery * DigestEvery;
            if (d > digestTick && keptAt[d % Ring] == d && wrong > d) { digestTick = d; digest = Digest(kept[d % Ring]); }
        }

        // How much slower to play for a moment so the others catch up: 1 when level, down to 0.9. `ahead`: ticks this
        // machine is in front of the furthest behind.
        public static double Pace(double ahead) => ahead <= 0.75 ? 1 : Math.Max(0.9, 1 - (ahead - 0.75) * 0.03);

        // A quick fingerprint of the match: where everybody is, how fast, how hurt, doing what (WorldHash reads every field,
        // too slow for every second of a match).
        public static ulong Digest(SimWorld w)
        {
            ulong h = 14695981039346656037UL;
            void Mix(ulong v) { h = (h ^ v) * 1099511628211UL; h ^= h >> 29; }
            void D(double v) => Mix((ulong)BitConverter.DoubleToInt64Bits(v));
            Mix((ulong)w.frame);
            Mix(w.rng.state);
            foreach (var f in w.fighters)
            {
                D(f.x); D(f.y); D(f.vx); D(f.vy); D(f.kbx); D(f.kby); D(f.percent); D(f.surge); D(f.shieldHP);
                Mix((ulong)(long)f.stocks); Mix((ulong)f.state); Mix((ulong)(long)f.stateFrame); Mix((ulong)(long)(f.facing + 2));
            }
            Mix((ulong)w.projectiles.Count);
            foreach (var p in w.projectiles) { D(p.x); D(p.y); }
            Mix((ulong)w.stageItems.Count);
            return h;
        }
    }
}
