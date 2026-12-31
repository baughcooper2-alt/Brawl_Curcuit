// ITEMS (Sim/Engine/StageItems.cs): off means none; each does what it says; thrown ones hit, break and go off; computers use them.
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class ItemChecks
    {
        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("items: with the rule off nothing ever drops", Off);
            yield return ("items: a match with many of them plays the same twice, and computers eat, wear and throw them", Played);
            yield return ("items: snack heals, cell fills a bar, bolt the whole meter, boots make you faster for a while", Touched);
            yield return ("items: a chair is picked up, thrown, hits, and comes to bits on its third throw", Chair);
            yield return ("items: a boom box goes off on whom it meets, and on its thrower if they're near", Boom);
            yield return ("team ultimate: a teammate with a full meter can answer one, in time, and both hit harder; nobody can in a free-for-all", TeamSuper);
            yield return ("items: whoever is hit lets go of what they carry; grab puts it down; one left lying is gone in time", Dropped);
        }

        // Two on a side, everyone's meter full.
        static SimWorld Sides(bool teams)
        {
            var cfg = new WorldConfig { stageId = "proving", seed = 4, stocks = 3, skipCountdown = true, surge = true, supers = true };
            int n = 0;
            foreach (var id in new[] { "kaiser", "echo", "briggs", "kroakus" }) cfg.players.Add(new PlayerConfig { charId = id, team = teams ? n++ / 2 : n++ });
            var w = SimWorld.Create(cfg);
            for (int i = 0; i < 90; i++) w.Step(new InputFrame[4]);
            foreach (var f in w.fighters) f.surge = 100;
            return w;
        }

        static string TeamSuper()
        {
            foreach (bool teams in new[] { true, false })
            {
                var w = Sides(teams);
                w.TryBreaker(w.fighters[0]);
                bool called = w.events.Exists(e => e.type == "teamCall" && e.port == 1);
                if (called != teams || w.events.Exists(e => e.type == "teamCall" && e.port > 1)) return $"teams {teams}: called {called}";
                for (int i = 0; i < 400 && w.breakerBy >= 0; i++) w.Step(new InputFrame[4]);
                for (int i = 0; i < 30; i++) w.Step(new InputFrame[4]);
                w.breakerBy = -1;
                bool went = w.TryBreaker(w.fighters[1]);
                if (!went || (w.breakerMate == 0) != teams || (w.fighters[0].teamBoost > 0 && w.fighters[1].teamBoost > 0) != teams) return $"teams {teams}: went {went}, with {w.breakerMate}";
            }
            var late = Sides(true);
            late.TryBreaker(late.fighters[0]);
            for (int i = 0; i < 1500 && (i < 600 || late.breakerBy >= 0 || late.fighters[0].ultAge > 0); i++) late.Step(new InputFrame[4]);
            late.fighters[1].surge = 100;
            return late.TeamOpen(late.fighters[1]) != null ? $"still open long after (scene {late.breakerScene}, age {late.fighters[0].ultAge}, phase {late.phase})" : null;
        }

        static SimWorld World(int items, int players = 2, string stage = "proving")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 11, stocks = 3, skipCountdown = true, surge = true, supers = true, items = items };
            foreach (var id in new[] { "darwin", "duddud", "briggs", "kroakus" }) if (cfg.players.Count < players) cfg.players.Add(new PlayerConfig { charId = id });
            var w = SimWorld.Create(cfg);
            for (int i = 0; i < 90; i++) w.Step(new InputFrame[players]);
            return w;
        }

        static string Off()
        {
            var w = World(0);
            for (int i = 0; i < 60 * 60; i++) { w.Step(new InputFrame[2]); if (w.stageItems.Count > 0) return "one dropped"; }
            return null;
        }

        static string Played()
        {
            (uint, int, int, int, int) Once(int match)
            {
                var w = World(2, 4, "canopy");
                var cpus = new List<CpuController>();
                for (int i = 0; i < 4; i++) cpus.Add(new CpuController(i, 7, 5u + (uint)(i + 4 * match)));
                int fall = 0, got = 0, thrown = 0, hit = 0;
                for (int t = 0; t < 60 * 70 && w.phase != "gameover"; t++)
                {
                    var inputs = new InputFrame[4];
                    for (int i = 0; i < 4; i++) inputs[i] = cpus[i].Think(w);
                    w.Step(inputs);
                    foreach (var e in w.events)
                        if (e.type == "itemFall") fall++; else if (e.type == "itemGet") got++; else if (e.type == "itemThrown") thrown++; else if (e.type == "itemHit") hit++;
                }
                return ((uint)WorldHash.Of(w), fall, got, thrown, hit);
            }
            var a = Once(0);
            if (Once(0) != a) return "it ended differently the second time";
            // over three matches (any one of them can go by without, say, an item eaten)
            for (int m = 1; m < 3; m++)
            {
                var b = Once(m);
                a = (a.Item1, a.Item2 + b.Item2, a.Item3 + b.Item3, a.Item4 + b.Item4, a.Item5 + b.Item5);
            }
            if (a.Item2 < 12 || a.Item3 < 3 || a.Item4 < 3 || a.Item5 < 3) return $"dropped {a.Item2}, used {a.Item3}, thrown {a.Item4}, hits {a.Item5}";
            Console.WriteLine($"  (items in three matches: dropped {a.Item2}, used {a.Item3}, thrown {a.Item4}, hits {a.Item5})");
            return null;
        }

        static int Kind(string id) => Array.FindIndex(StageItems.All, d => d.id == id);

        // One of these already lying at someone's feet.
        static StageItem Lay(SimWorld w, string id, double x)
        {
            var it = w.DropStageItem(Kind(id), x);
            it.y = w.fighters[0].y;
            it.chute = false;
            it.grounded = true;
            return it;
        }

        static string Touched()
        {
            var w = World(0);
            var f = w.fighters[0];
            f.percent = 50;
            f.surge = 0;
            Lay(w, "snack", f.x);
            w.Step(new InputFrame[2]);
            if (Math.Abs(f.percent - (50 - StageItems.Heal)) > 0.01 || w.stageItems.Count > 0) return "the snack left " + f.percent + "%";
            Lay(w, "cell", f.x);
            w.Step(new InputFrame[2]);
            if (w.SurgeBars(f) != 1) return "a cell gave " + w.SurgeBars(f) + " bars";
            Lay(w, "bolt", f.x);
            w.Step(new InputFrame[2]);
            if (!w.SurgeReady(f)) return "a bolt didn't fill the meter";
            double Run(SimWorld v)
            {
                var g = v.fighters[0];
                double from = g.x;
                int dir = g.x < 0 ? 1 : -1;
                for (int i = 0; i < 30; i++) v.Step(new[] { InputFrame.Make(dir), new InputFrame() });
                return Math.Abs(g.x - from);
            }
            var plain = World(0);
            double slow = Run(plain);
            Lay(w, "boots", f.x);
            w.Step(new InputFrame[2]);
            if (f.rush <= 0) return "no boots on";
            double fast = Run(w);
            if (fast < slow * 1.15) return $"with the boots {fast:0} units, without {slow:0}";
            for (int i = 0; i < StageItems.RushTicks; i++) w.Step(new InputFrame[2]);
            return f.rush > 0 ? "the boots never wear off" : null;
        }

        static void Stand(SimWorld w, double gap)
        {
            var (a, b) = (w.fighters[0], w.fighters[1]);
            a.x = -gap / 2; b.x = gap / 2;
            a.facing = 1; b.facing = -1;
            a.vx = b.vx = 0;
            a.y = b.y = w.Stage.solids[0].y2;
            for (int i = 0; i < 20; i++) w.Step(new InputFrame[2]);
        }

        // A press of a button, then `then` ticks of nothing.
        static List<SimEvent> Press(SimWorld w, int button, int then)
        {
            var all = new List<SimEvent>();
            for (int i = 0; i <= then; i++)
            {
                w.Step(new[] { InputFrame.Make(buttons: i < 2 ? button : 0), new InputFrame() });
                foreach (var e in w.events) all.Add(e);
            }
            return all;
        }

        static string Chair()
        {
            var w = World(0);
            Stand(w, 40);
            var (a, b) = (w.fighters[0], w.fighters[1]);
            var it = Lay(w, "chair", a.x + 4);
            var e = Press(w, Btn.Attack, 12);
            if (it.holder != 0 || a.carry != it.uid) return $"not picked up: holder {it.holder}, {a.state} {a.move} at {a.x:0.0} {a.y:0.0} grounded {a.grounded}, it at {it.x:0.0} {it.y:0.0} {it.grounded}; " + string.Join(" ", e.ConvertAll(q => q.type));
            if (a.state == FState.ATTACK) return "the pick-up press also attacked";
            e = Press(w, Btn.Attack, 40);
            if (!e.Exists(x => x.type == "itemHit" && x.port == 1) || b.percent < 5) return "thrown at someone 40 away: " + b.percent + "%";
            for (int n = 2; n <= StageItems.ChairThrows; n++)
            {
                if (w.stageItems.Count == 0) return "gone after " + (n - 1) + " throws";
                for (int i = 0; i < 150; i++) w.Step(new InputFrame[2]);
                it.x = a.x + 4; it.y = a.y; it.grounded = true; it.vx = it.vy = 0; it.life = 600;
                Press(w, Btn.Attack, 12);
                if (it.holder != 0) return "not picked up again";
                Press(w, Btn.Attack, 60);
            }
            return w.stageItems.Count > 0 ? "still whole after its last throw" : null;
        }

        static string Boom()
        {
            foreach (var (gap, both) in new[] { (58.0, false), (24.0, true) })
            {
                var w = World(0);
                Stand(w, gap);
                var it = Lay(w, "boom", w.fighters[0].x + 2);
                Press(w, Btn.Attack, 12);
                if (it.holder != 0) return "not picked up";
                var e = Press(w, Btn.Attack, 40);
                if (!e.Exists(x => x.type == "itemBoom")) return "it never went off";
                if (w.stageItems.Count > 0) return "still there afterwards";
                bool foe = e.Exists(x => x.type == "itemHit" && x.port == 1), self = e.Exists(x => x.type == "itemHit" && x.port == 0);
                if (!foe || self != both) return $"thrown at {gap}: hit them {foe}, the thrower {self}";
            }
            return null;
        }

        static string Dropped()
        {
            var w = World(0);
            Stand(w, 60);
            var a = w.fighters[0];
            var it = Lay(w, "chair", a.x);
            Press(w, Btn.Attack, 12);
            Press(w, Btn.Grab, 30);
            if (it.holder >= 0 || a.carry >= 0) return "grab didn't put it down";
            it.x = a.x; it.y = a.y; it.grounded = true; it.vx = it.vy = 0;
            Press(w, Btn.Attack, 12);
            if (it.holder != 0) return "not picked up";
            Combat.ItemHit(w, w.fighters[1], a, "chair", 10, 40, 60, 45, -1);
            for (int i = 0; i < 20; i++) w.Step(new InputFrame[2]);
            if (it.holder >= 0 || a.carry >= 0) return "kept hold of it through a hit";
            for (int i = 0; i < StageItems.LifeTicks + 60; i++) w.Step(new InputFrame[2]);
            return w.stageItems.Count > 0 ? "it lies there for ever" : null;
        }
    }
}
