// =============================================================================
// TrainingLab.cs - TRAINING's practice lab (docs/GAME_WIKI.md, "Training"): what each training dummy does (its
// DummySettings, put on its CpuController), locked damage (a dummy's, or your own), where RESET puts everyone, and the combo counter.
// It reads the world after each tick and writes it only between ticks (a locked percent put back, a reset). One lab
// lives for the whole session, so the dummies' settings carry over a restart and a trip back to the fighter select.
// No Unity: checked by TrainingChecks.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    // One training dummy's settings (by port).
    public class DummySettings
    {
        public string behavior = "stand"; // one of CpuController.Behaviors ("fight": a real CPU at `level`)
        public int level = 3;             // 1..9, only for "fight"
        public string di = "in";          // one of CpuController.DIs
        public string afterHit = "none";  // one of CpuController.AfterHits
        public double lockPct = -1;       // >= 0: its damage goes back to this after every combo
    }

    // A run of hits on one fighter, each landing before they could act again.
    public class Combo
    {
        public int attacker = -1, hits;
        public double dmg;
        public Combo Copy() => new Combo { attacker = attacker, hits = hits, dmg = dmg };
    }

    public class TrainingLab
    {
        // RESET's spots: everyone on their spawn points; the dummies standing at the right ledge with you just inside it; or
        // the dummies in the air off the right side (to practise edge-guarding) with you at the ledge. (The lessons also use
        // "recover": you in the air off the right side, the dummies inside the ledge: Lessons.cs.)
        public static readonly string[] Spots = { "centre", "ledge", "offstage" };
        public string spot = "centre";
        public bool showCombo = true;
        public double yourLockPct = -1; // >= 0: the players' own damage (not the dummies') goes back to this after every combo

        readonly Dictionary<int, DummySettings> dummies = new Dictionary<int, DummySettings>();
        bool[] isDummy = new bool[0];        // by player: a CPU (every CPU in training is a dummy)
        Combo[] live = new Combo[0];         // by fighter: the combo they're taking now
        public Combo last, best;             // the latest finished combo (any length) and the biggest this match
        public int lastEndFrame = -9999;     // the world frame `last` finished on
        public double lastHitDmg = -1, lastHitKb; // the latest hit's damage and launch strength

        public DummySettings Dummy(int port)
        {
            if (!dummies.TryGetValue(port, out var d)) dummies[port] = d = new DummySettings();
            return d;
        }

        // The damage a fighter is locked at (a dummy's own, or the players'), or below 0.
        double LockOf(Fighter f) => IsDummy(f.player) ? Dummy(f.player).lockPct : yourLockPct;

        public bool IsDummy(int player) => player >= 0 && player < isDummy.Length && isDummy[player];

        // A new match: which players are dummies (CPUs); the combos start over.
        public void Begin(SimWorld w, bool[] cpu)
        {
            isDummy = (bool[])cpu.Clone();
            live = new Combo[w.fighters.Count];
            last = best = null;
            lastEndFrame = -9999;
            lastHitDmg = -1;
            lastHitKb = 0;
            foreach (var f in w.fighters)
                if (!f.duoSecond && LockOf(f) >= 0) w.SetPercent(f.port, LockOf(f));
        }

        // A dummy's settings on its CPU. Anything but "fight" plays at level 0 (the training dummy, CpuController.Think).
        public void Apply(CpuController c)
        {
            if (c == null) return;
            var d = Dummy(c.port);
            c.behavior = d.behavior;
            c.level = d.behavior == "fight" ? Math.Max(1, Math.Min(9, d.level)) : 0;
            c.di = d.di;
            c.afterHit = d.afterHit;
        }

        // The biggest combo being taken right now (2 hits or more), or null.
        public Combo Live()
        {
            Combo top = null;
            foreach (var c in live) if (c != null && c.hits >= 2 && (top == null || c.hits > top.hits)) top = c;
            return top;
        }

        // The combo `port` is taking now (any length), or null.
        public Combo LiveOn(int port) => port >= 0 && port < live.Length ? live[port] : null;

        // Still unable to act from the last hit: in hitstun or hitlag, or held / being thrown.
        static bool Stuck(Fighter f) => f.hitstun > 0 || f.hitlag > 0 || f.state == FState.HITSTUN || f.state == FState.GRABBED || f.state == FState.THROWN;

        // After each tick: this tick's hits counted into combos, the combos that ended filed, locked damage put back.
        public void OnTick(SimWorld w)
        {
            if (live.Length != w.fighters.Count) Array.Resize(ref live, w.fighters.Count);
            foreach (var e in w.events)
            {
                if (e.type != "hit" || e.port < 0 || e.port >= live.Length) continue;
                var c = live[e.port] ??= new Combo { attacker = e.attacker };
                c.hits++;
                c.dmg += e.dmg;
                lastHitDmg = e.dmg;
                lastHitKb = e.kb;
            }
            foreach (var f in w.fighters)
            {
                if (Stuck(f) && f.IsActive) continue;
                var c = live[f.port];
                if (c != null)
                {
                    last = c;
                    lastEndFrame = w.frame;
                    if (best == null || c.hits > best.hits || (c.hits == best.hits && c.dmg > best.dmg)) best = c.Copy();
                    live[f.port] = null;
                }
                if (!f.duoSecond && f.IsActive)
                {
                    double lockPct = LockOf(f);
                    if (lockPct >= 0 && Math.Abs(f.percent - lockPct) > 1e-9) w.SetPercent(f.port, lockPct);
                }
            }
        }

        // RESET (the 0 key, the menu's button): everyone at 0% (or their locked damage) on `spot`. False when the
        // stage has no right ledge for a ledge / offstage spot (a walk-off, a closed stage): everyone goes on their spawns.
        public bool Reset(SimWorld w)
        {
            w.ResetTraining();
            for (int i = 0; i < live.Length; i++) live[i] = null;
            bool placed = spot == "centre" || Place(w);
            foreach (var f in w.fighters)
                if (!f.duoSecond && LockOf(f) >= 0) w.SetPercent(f.port, LockOf(f));
            return placed;
        }

        bool Place(SimWorld w)
        {
            Ledge edge = null;
            foreach (var L in w.Stage.ledges)
                if (L.side > 0 && (edge == null || L.solidIndex == 0 && edge.solidIndex != 0 || L.solidIndex == edge.solidIndex && L.x > edge.x)) edge = L;
            if (edge == null) return false;
            bool offstage = spot == "offstage", recover = spot == "recover";
            int k = 0, you = 0;
            foreach (var f in w.fighters)
            {
                if (f.duoSecond) continue; // (a duo's partner stays by its spawn)
                if (recover)
                {
                    if (IsDummy(f.player)) w.DevPlace(f.port, edge.x - 90 - k++ * 22, 1);
                    else w.DevPlaceAir(f.port, edge.x + 64 + you++ * 24, edge.y + 24, -1);
                }
                else if (IsDummy(f.player))
                {
                    if (offstage) w.DevPlaceAir(f.port, edge.x + 70 + k * 24, edge.y + 40, -1);
                    else w.DevPlace(f.port, edge.x - 14 - k * 22, -1);
                    k++;
                }
                else
                {
                    w.DevPlace(f.port, edge.x - (offstage ? 26 : 80) - you * 22, 1);
                    you++;
                }
            }
            return true;
        }
    }
}
