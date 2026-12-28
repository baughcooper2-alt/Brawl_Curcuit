// =============================================================================
// TrainingChecks.cs - TRAINING's practice lab (Sim/Engine/TrainingLab.cs) and its dummies' settings (CpuController's
// behaviours, DI, after-hit): the combo counter, locked damage, the reset spots, a dummy getting back from offstage.
// Each returns null on success or a failure message (run with SimChecks: dotnet run -c Release --project unity/SimTests).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class TrainingChecks
    {
        // You (port 0) and a dummy (port 1, a CPU) on Final Line, the lab begun.
        static SimWorld World(TrainingLab lab, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true, endless = true };
            cfg.players.Add(new PlayerConfig { charId = "vanta" });
            cfg.players.Add(new PlayerConfig { charId = "vanta" });
            var w = SimWorld.Create(cfg);
            lab.Begin(w, new[] { false, true });
            return w;
        }

        static void Step(SimWorld w, CpuController dummy, int n)
        {
            var inp = new InputFrame[w.PlayerCount];
            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                if (dummy != null) inp[dummy.port] = dummy.Think(w);
                w.Step(inp);
            }
        }

        // A hit on port 1 this tick (its hitstun as given), then the lab's look at it.
        static void Hit(TrainingLab lab, SimWorld w, double dmg, int stun)
        {
            w.events.Clear();
            w.events.Add(new SimEvent { type = "hit", port = 1, attacker = 0, dmg = dmg, kb = 40 });
            w.fighters[1].hitstun = stun;
            lab.OnTick(w);
        }

        static void Quiet(TrainingLab lab, SimWorld w)
        {
            w.events.Clear();
            w.fighters[1].hitstun = 0;
            w.fighters[1].hitlag = 0;
            lab.OnTick(w);
        }

        public static string ComboCounts()
        {
            var lab = new TrainingLab();
            var w = World(lab);
            Hit(lab, w, 5, 10);
            if (lab.Live() != null) return "one hit already shows as a combo";
            Hit(lab, w, 7, 10); // (still in hitstun from the first)
            var c = lab.Live();
            if (c == null || c.hits != 2 || Math.Abs(c.dmg - 12) > 1e-9) return $"two hits in hitstun: {c?.hits} hits {c?.dmg}%, expected 2 hits 12%";
            Quiet(lab, w); // free: the combo ends
            if (lab.Live() != null) return "the combo is still on once the dummy can act";
            if (lab.last == null || lab.last.hits != 2) return $"last combo {lab.last?.hits} hits, expected 2";
            Hit(lab, w, 9, 10); // a fresh hit: a new combo
            Quiet(lab, w);
            if (lab.last.hits != 1 || lab.best.hits != 2 || Math.Abs(lab.best.dmg - 12) > 1e-9)
                return $"after a lone hit: last {lab.last.hits} hits, best {lab.best.hits} hits {lab.best.dmg}%";
            return null;
        }

        public static string LockedDamage()
        {
            var lab = new TrainingLab();
            lab.Dummy(1).lockPct = 50;
            var w = World(lab);
            if (Math.Abs(w.fighters[1].percent - 50) > 1e-9) return $"a locked dummy starts at {w.fighters[1].percent}%, expected 50%";
            Hit(lab, w, 20, 10);
            w.fighters[1].percent = 70;
            lab.OnTick(w);
            if (Math.Abs(w.fighters[1].percent - 70) > 1e-9) return "the lock put the damage back mid-combo";
            Quiet(lab, w);
            if (Math.Abs(w.fighters[1].percent - 50) > 1e-9) return $"after the combo: {w.fighters[1].percent}%, expected 50%";
            w.fighters[0].percent = 80;
            lab.OnTick(w);
            if (Math.Abs(w.fighters[0].percent - 80) > 1e-9) return "the lock touched the player's damage";
            return null;
        }

        public static string ResetSpots()
        {
            var lab = new TrainingLab();
            var w = World(lab);
            Ledge edge = null;
            foreach (var L in w.Stage.ledges) if (L.side > 0 && L.solidIndex == 0) edge = L;
            if (edge == null) return "Final Line has no right ledge on its main floor";
            lab.spot = "ledge";
            if (!lab.Reset(w)) return "ledge reset refused on Final Line";
            var you = w.fighters[0];
            var dummy = w.fighters[1];
            if (!dummy.grounded || dummy.x > edge.x || edge.x - dummy.x > 40) return $"ledge: dummy at x {dummy.x:0} (grounded {dummy.grounded}), ledge at {edge.x:0}";
            if (!(you.x < dummy.x)) return "ledge: you're not inside the dummy";
            lab.spot = "offstage";
            lab.Reset(w);
            if (dummy.grounded || dummy.x <= edge.x) return $"offstage: dummy at x {dummy.x:0} y {dummy.y:0}, grounded {dummy.grounded}";
            if (!you.grounded || you.x > edge.x) return "offstage: you're not standing at the ledge";
            // a walk-off has no ledge: everyone on their spawns, and the lab says so
            string walkOff = null;
            foreach (var id in GameData.StageOrder) if (GameData.Stage(id).WalkOff) { walkOff = id; break; }
            if (walkOff != null)
            {
                var w2 = World(lab, walkOff);
                if (lab.Reset(w2)) return $"offstage reset on the walk-off {walkOff} said it placed them";
            }
            return null;
        }

        // A training dummy put offstage gets back onto the stage on its own.
        public static string DummyRecovers()
        {
            var lab = new TrainingLab();
            var w = World(lab);
            var cpu = new CpuController(1, 0, 7);
            lab.Apply(cpu);
            lab.spot = "offstage";
            lab.Reset(w);
            Step(w, cpu, 600);
            var d = w.fighters[1];
            var s = w.Stage.solids[0];
            if (!d.IsActive || d.state == FState.RESPAWN) return "the dummy didn't make it back (KO'd)";
            if (!(d.grounded || d.state == FState.LEDGE_HANG) || d.x < s.x1 - 2 || d.x > s.x2 + 2) return $"after 10 s the dummy is at x {d.x:0} y {d.y:0}, {d.state}";
            return null;
        }

        // The behaviours work on a level-0 training dummy too (they used to need a level): WALK walks.
        public static string DummyBehaviours()
        {
            var lab = new TrainingLab();
            lab.Dummy(1).behavior = "walk";
            var w = World(lab);
            var cpu = new CpuController(1, 0, 7);
            lab.Apply(cpu);
            if (cpu.level != 0 || cpu.behavior != "walk") return $"applied: level {cpu.level} behaviour {cpu.behavior}";
            w.DevPlace(1, 0, 1); // (mid-stage: Final Line's floor is short, its spawns near where a walk turns back)
            double x0 = w.fighters[1].x;
            Step(w, cpu, 90);
            if (Math.Abs(w.fighters[1].x - x0) < 10) return $"a walking dummy didn't move: x {x0:0} -> {w.fighters[1].x:0}, {w.fighters[1].state}, phase {w.phase}, input {cpu.Think(w).lx}";
            lab.Dummy(1).behavior = "fight";
            lab.Dummy(1).level = 12;
            lab.Apply(cpu);
            if (cpu.level != 9) return $"FIGHT at level 12 gave level {cpu.level}, expected 9";
            return null;
        }

        // The menu's SUPER METER: exactly the bars picked, up or down, yours only, and nothing with the meter off in the rules.
        public static string MeterTiers()
        {
            var lab = new TrainingLab();
            var w = World(lab);
            var you = w.fighters[0];
            w.DevSetBars(you, 3);
            if (you.surge != 0) return "the meter filled with the rule off";
            w.surge = true;
            foreach (int bars in new[] { 1, 2, 3, 2, 0, 3, 1 })
            {
                w.DevSetBars(you, bars);
                if (w.SurgeBars(you) != bars || w.SurgeReady(you) != (bars == 3)) return $"{bars} bars picked, {w.SurgeBars(you)} filled ({you.surge:0.0})";
                Step(w, null, 1);
                if (w.SurgeBars(you) != bars) return $"{bars} bars picked, {w.SurgeBars(you)} a tick later";
                bool ready = w.events.Exists(e => e.type == "surgeReady" && e.port == 0);
                if (ready != (bars == 3)) return $"{bars} bars picked: " + (ready ? "called full" : "not called full");
            }
            if (w.SurgeBars(w.fighters[1]) != 0) return "the dummy's meter filled too";
            w.DevSetBars(you, 3);
            lab.Reset(w);
            if (!w.SurgeReady(you)) return "RESET emptied the meter";
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("training: SUPER METER sets exactly the tier picked, yours only; RESET keeps it", MeterTiers);
            yield return ("training: the combo counter counts hits in hitstun, files the last and best", ComboCounts);
            yield return ("training: locked damage goes back after every combo (the dummy's only)", LockedDamage);
            yield return ("training: reset to the ledge / offstage; none on a walk-off", ResetSpots);
            yield return ("training: a dummy put offstage recovers", DummyRecovers);
            yield return ("training: dummy behaviours at level 0; FIGHT's level kept to 1..9", DummyBehaviours);
            yield return ("frame lab: the recorder's six scripted runs get where they mean to, for every fighter", MotionRunsPlay);
        }

        // The Frame Lab recorder's runs (Sim/Ai/MotionRuns.cs), each played in the sim on the training stage for every
        // fighter against every dummy, as Runtime/MotionRecorder.cs plays them: each must reach its states.
        public static string MotionRunsPlay()
        {
            var bad = new List<string>();
            foreach (var ch in GameData.CharacterOrder)
            foreach (var foe in GameData.CharacterOrder)
                foreach (var id in MotionRun.Ids)
                {
                    var cfg = new WorldConfig { stageId = GameData.TrainingStageOrder.Count > 0 ? GameData.TrainingStageOrder[0] : GameData.StageOrder[0], seed = 1, stocks = 3, skipCountdown = true, endless = true };
                    cfg.players.Add(new PlayerConfig { charId = ch });
                    cfg.players.Add(new PlayerConfig { charId = foe });
                    var w = SimWorld.Create(cfg);
                    var inp = new InputFrame[w.PlayerCount];
                    for (int i = 0; i < 30; i++) { for (int k = 0; k < inp.Length; k++) inp[k] = InputFrame.Neutral; w.Step(inp); }
                    var run = new MotionRun(id, 0, 1);
                    if (run.Setup(w))
                        for (int i = 0; i < run.MaxTicks + 40 && !run.Done; i++)
                        {
                            for (int k = 0; k < inp.Length; k++) inp[k] = InputFrame.Neutral;
                            run.Inputs(w, inp);
                            w.Step(inp);
                            run.After(w);
                        }
                    if (run.Verdict() is string v) bad.Add($"{ch} vs {foe} {id}: {v} [{string.Join(", ", run.log)}]");
                }
            return bad.Count == 0 ? null : string.Join(" | ", bad);
        }
    }
}
