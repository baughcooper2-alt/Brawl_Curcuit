// LayoutChecks.cs - the stages' layouts (Sim/Data/StageLayouts.cs): every stage in every layout stands up, its ledges are its deck's
// ends, everyone starts on the ground, the platforms that move carry who stands on them, and two machines stay the same.
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class LayoutChecks
    {
        static SimWorld World(string stage, string layout, int fighters = 2)
        {
            var cfg = new WorldConfig { stageId = stage, layout = layout, seed = 5, stocks = 3, skipCountdown = true };
            for (int i = 0; i < fighters; i++) cfg.players.Add(new PlayerConfig { charId = i % 2 == 0 ? "darwin" : "echo" });
            return SimWorld.Create(cfg);
        }

        static void Run(SimWorld w, int n)
        {
            var inp = new InputFrame[w.PlayerCount];
            for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
            for (int k = 0; k < n; k++) w.Step(inp);
        }

        public static string EveryLayoutStands()
        {
            foreach (var id in GameData.StageOrder)
                foreach (var layout in StageLayouts.Ids)
                {
                    var w = World(id, layout, 4);
                    var st = w.Stage;
                    string at = id + " / " + (layout == "" ? "own" : layout) + ": ";
                    var deck = st.solids[0];
                    if (w.ledgeOwner.Length != 2 || st.ledges[0].x != deck.x1 || st.ledges[1].x != deck.x2) return at + "the ledges aren't the deck's ends";
                    foreach (var p in st.platforms)
                        if (p.y < 13 || p.x1 < st.camera.left || p.x2 > st.camera.right) return at + "a platform out of place (" + p.x1 + ".." + p.x2 + ", " + p.y + ")";
                    Run(w, 30);
                    foreach (var f in w.fighters) if (!f.grounded || Math.Abs(f.y) > 0.01) return at + "fighter " + f.port + " doesn't start on the deck (" + f.x + ", " + f.y + ")";
                }
            return null;
        }

        // Everyone gets onto the low platforms with one full jump, and onto the highest with two.
        public static string EveryoneReachesThem()
        {
            double low = 0, high = 0;
            foreach (var id in GameData.StageOrder)
                foreach (var layout in StageLayouts.Ids)
                {
                    var ps = StageLayouts.Apply(GameData.Stage(id), layout).platforms.ConvertAll(p => p.y);
                    if (ps.Count == 0) continue;
                    ps.Sort();
                    low = Math.Max(low, ps[0]); high = Math.Max(high, ps[ps.Count - 1]);
                }
            foreach (var c in GameData.CharacterOrder)
            {
                var cfg = new WorldConfig { stageId = "arena_v2", layout = "flat", seed = 1, stocks = 3, skipCountdown = true, movement = 4 };
                cfg.players.Add(new PlayerConfig { charId = c }); cfg.players.Add(new PlayerConfig { charId = "echo" });
                var w = SimWorld.Create(cfg);
                w.fighters[1].x = 70;
                var f = w.fighters[0];
                double one = 0, two = 0;
                bool second = false;
                for (int k = 0; k < 120; k++)
                {
                    bool hold = k >= 10 && k < 40 || second;
                    w.Step(new[] { InputFrame.Make(0, 0, 0, 0, hold ? Btn.Jump : 0), InputFrame.Neutral });
                    if (k > 14 && !second && f.vy < 0.05 && !f.grounded && one == 0) { one = f.y; w.Step(new[] { InputFrame.Neutral, InputFrame.Neutral }); second = true; }
                    two = Math.Max(two, f.y);
                }
                if (one < low + 1 || (two < high + 1 && GameData.Character(c).doubleJumps < 2)) return c + " jumps " + one.ToString("0.0") + ", then " + two.ToString("0.0") + "; the platforms are at " + low + " and " + high;
            }
            return null;
        }

        // On the glider all the way out and back; on a lift all the way up and down.
        public static string RidersAreCarried()
        {
            foreach (var layout in new[] { "glide", "lifts" })
            {
                var w = World("arena_v2", layout);
                var f = w.fighters[0];
                int surf = w.BaseStage.solids.Count; // (the first platform's: after the solids' own)
                var s = w.Stage.surfaces[surf];
                f.x = (s.x1 + s.x2) / 2 + 3; f.y = s.y; f.grounded = true; f.groundId = surf; f.vx = f.vy = 0;
                w.fighters[1].x = 60;
                double lowX = f.x, highX = f.x, lowY = f.y, highY = f.y;
                for (int k = 0; k < 760; k++)
                {
                    Run(w, 1);
                    s = w.Stage.surfaces[surf];
                    if (!f.grounded || f.groundId != surf) return layout + ": he came off it at tick " + k + " (" + f.state + ")";
                    if (Math.Abs(f.y - s.y) > 1e-6 || Math.Abs(f.x - (s.x1 + s.x2) / 2 - 3) > 1e-6) return layout + ": he isn't carried with it at tick " + k;
                    lowX = Math.Min(lowX, f.x); highX = Math.Max(highX, f.x); lowY = Math.Min(lowY, f.y); highY = Math.Max(highY, f.y);
                }
                if (layout == "glide" && highX - lowX < 95) return "the glider only went " + (highX - lowX);
                if (layout == "lifts" && highY - lowY < 40) return "the lift only went " + (highY - lowY);
            }
            return null;
        }

        // A lift coming up under someone falling slowly catches them: it doesn't pass through.
        public static string ALiftCatches()
        {
            var w = World("arena_v2", "lifts");
            var f = w.fighters[0];
            w.fighters[1].x = 60;
            Run(w, 100);
            int surf = w.BaseStage.solids.Count;
            var s = w.Stage.surfaces[surf];
            f.x = (s.x1 + s.x2) / 2; f.y = s.y + 0.4; f.vx = 0; f.vy = 0; f.grounded = false; f.groundId = -1; f.EnterState(FState.AIR);
            Run(w, 20);
            return f.grounded && f.groundId == surf ? null : "it went past him (" + f.state + ", y " + f.y + ", the lift " + w.Stage.surfaces[surf].y + ")";
        }

        // The lifts are level with each other as the match opens, over everyone's heads.
        public static string LiftsStartLevel()
        {
            double tallest = 0;
            foreach (var c in GameData.CharacterOrder) tallest = Math.Max(tallest, GameData.Character(c).ecbH);
            foreach (var id in GameData.StageOrder)
            {
                var ps = World(id, "lifts").Stage.platforms;
                if (Math.Abs(ps[0].y - ps[1].y) > 1e-9 || Math.Abs(ps[0].y - 36) > 1e-9) return id + ": they start at " + ps[0].y + " and " + ps[1].y;
                if (ps[0].y < tallest + 5) return id + ": they start in someone's head";
            }
            return null;
        }

        // Flown at what holds the deck up, from either side and as fast as a launch, nobody gets into it or out the other side.
        public static string NobodyPassesUnder()
        {
            foreach (var id in GameData.StageOrder)
                foreach (var layout in new[] { "", "wide", "small" })
                {
                    if (!World(id, layout).Stage.solids.Exists(s => s.stand)) return id + ": nothing holds its deck up";
                    foreach (var c in GameData.CharacterOrder)
                        foreach (int side in new[] { -1, 1 })
                            foreach (double speed in new[] { 1.0, 4.0, 9.0 })
                            {
                                var w = World(id, layout);
                                var def = GameData.Character(c);
                                var st = w.Stage;
                                var stand = st.solids.Find(s => s.stand);
                                var f = w.fighters[0];
                                f.x = side * (stand.x2 + 30); f.y = stand.y2 - def.ecbH - 4; f.grounded = false; f.groundId = -1; f.EnterState(FState.AIR);
                                for (int k = 0; k < 60; k++)
                                {
                                    f.vx = -side * speed; f.vy = 0;
                                    Physics.MoveAndCollide(f, def, st);
                                    double mid = f.y + def.ecbH / 2;
                                    if (f.x * side <= 0) return id + " / " + layout + ": " + c + " went through at " + speed;
                                    foreach (var s in st.solids) if (s.stand && mid > s.y1 && mid < s.y2 && f.x * side < s.x2 + def.ecbW - 1e-6) return id + " / " + layout + ": " + c + " is inside it at " + f.x;
                                }
                            }
                }
            return null;
        }

        // An up special that bumps the underside within the grace distance of a ledge slides round to it; one further in doesn't,
        // nor does one with the stick held down. A hit on the way knocks them out of it.
        public static string BumpedUpSpecialsReachTheLedge()
        {
            foreach (var id in GameData.StageOrder)
                foreach (var c in GameData.CharacterOrder)
                    foreach (int side in new[] { -1, 1 })
                        foreach (var (off, how) in new[] { (-0.5, "in"), (0.5, "out"), (-0.5, "down"), (-0.5, "hit") })
                        {
                            var def = GameData.Character(c);
                            if (def.kroakus != null) continue; // (his is a chain thrown at the ledge: it never rises into the deck)
                            var cfg = new WorldConfig { stageId = id, seed = 5, stocks = 3, skipCountdown = true };
                            cfg.players.Add(new PlayerConfig { charId = c }); cfg.players.Add(new PlayerConfig { charId = "echo" });
                            var w = SimWorld.Create(cfg);
                            var st = w.Stage;
                            var deck = st.solids[0];
                            double grace = GameData.Stage(id).slantedUnder ? 14 : 5, under = grace + off;
                            double room = deck.x2 - st.solids[1].x2 - def.ecbW; // (what's solid under the deck may leave less than that)
                            if (how == "out" && under >= room) continue;
                            under = Math.Min(under, room - 0.1);
                            if (under < 0) continue;
                            var f = w.fighters[0];
                            string at = id + ": " + c + " " + under.ToString("0.0") + " under the " + (side < 0 ? "left" : "right") + " edge (" + how + ") ";
                            f.grounded = false; f.groundId = -1;
                            f.EnterState(FState.SPECIAL, "uspecial", true);
                            f.stateFrame = 28; // (its rise begun, nothing left in it that sets their speed)
                            f.x = side * (deck.x2 - under); f.y = deck.y1 - def.ecbH - 1; f.vx = 0; f.vy = 3;
                            bool slid = false, hung = false;
                            for (int k = 0; k < 40 && !hung; k++)
                            {
                                if (how == "hit" && slid) f.EnterState(FState.HITSTUN);
                                w.Step(new[] { InputFrame.Make(0, how == "down" ? -1 : 0, 0, 0, 0), InputFrame.Neutral });
                                if (how == "hit" && slid) { if (f.slideLedge >= 0) return at + "slides on through a hit"; break; }
                                slid |= f.slideLedge >= 0;
                                hung = f.state == FState.LEDGE_CATCH || f.state == FState.LEDGE_HANG;
                                if (slid && !hung && f.x * side < deck.x2 && f.y + def.ecbH > deck.y1 + 0.01) return at + "cuts through the deck";
                            }
                            if (how == "in" && (!slid || !hung || f.facing != -side)) return at + "doesn't reach the ledge (" + f.state + ")";
                            if ((how == "out" || how == "down") && slid) return at + "is slid to it";
                        }
            return null;
        }

        // Two worlds fed the same, one of them rolled back and played again, end the same (online play).
        public static string RollsBackTheSame()
        {
            foreach (var layout in new[] { "glide", "lifts", "wide" })
            {
                var a = World("arena_v2", layout);
                var rng = new Random(3);
                InputFrame[] In() => new[] { InputFrame.Make(rng.Next(-1, 2), rng.Next(-1, 2), 0, 0, rng.Next(6) == 0 ? Btn.Attack : 0), InputFrame.Make(rng.Next(-1, 2), 0, 0, 0, rng.Next(9) == 0 ? Btn.Jump : 0) };
                var log = new List<InputFrame[]>();
                for (int k = 0; k < 300; k++) { log.Add(In()); a.Step(log[k]); }
                var b = a.Clone();
                for (int k = 0; k < 200; k++) { log.Add(In()); a.Step(log[300 + k]); }
                for (int k = 0; k < 200; k++) b.Step(log[300 + k]);
                if (WorldHash.Of(a) != WorldHash.Of(b)) return layout + ": they part at " + WorldHash.FirstDifference(a, b);
            }
            return null;
        }

        public static string TheSwitchGoesRound()
        {
            foreach (var id in GameData.StageOrder)
            {
                string at = "";
                var seen = new HashSet<string>();
                for (int i = 0; i < StageLayouts.Ids.Length - 1; i++) { seen.Add(StageLayouts.Played(id, at)); at = StageLayouts.Next(id, at, 1); }
                if (at != "" || seen.Count != StageLayouts.Ids.Length - 1) return id + ": it shows " + seen.Count + " layouts and ends on '" + at + "'";
            }
            return null;
        }

        // Every stage's hazard: warned of first, then someone standing in its way is hit once, and it's gone by the next one.
        public static string HazardsWarnThenHit()
        {
            foreach (var id in GameData.StageOrder)
            {
                var d = GameData.Stage(id).hazard;
                if (d == null) return id + " has no hazard";
                if (d.every < d.count * d.gap + d.warn + d.live + 60) return id + ": the next one starts before the last is over";
                var cfg = new WorldConfig { stageId = id, seed = 11, stocks = 3, skipCountdown = true, hazards = true };
                for (int i = 0; i < 2; i++) cfg.players.Add(new PlayerConfig { charId = "darwin" });
                var w = SimWorld.Create(cfg);
                w.fighters[1].x = w.Stage.solids[0].x1 + 5;
                var f = w.fighters[0];
                int warned = -1, hits = 0, on = -1;
                for (int k = 0; k < d.first + d.every - 30; k++)
                {
                    // stood right where each one will be
                    if (w.hazardRuns.Count > 0 && hits == 0 && f.state != FState.HITSTUN && f.hitlag == 0)
                    { f.x = d.kind == "column" || d.kind == "drop" ? w.hazardRuns[0].x : 0; f.y = 0; f.vx = f.vy = 0; f.grounded = true; f.groundId = 0; }
                    int one = w.hazardRuns.Count > 0 ? w.hazardRuns[0].uid : -1;
                    Run(w, 1);
                    foreach (var e in w.events)
                    {
                        if (e.type == "hazardWarn" && warned < 0) warned = k;
                        if (e.type == "hazardHit" && e.port == 0) { if (on == one) return id + ": one of them hit him twice"; on = one; hits++; if (k - warned < d.warn - 1) return id + ": it hit " + (k - warned) + " ticks after its warning"; }
                    }
                }
                if (warned < 0) return id + ": nothing was announced";
                if (hits == 0) return id + ": it never hit someone standing in it";
                if (w.hazardRuns.Count > 0) return id + ": still going when the next is due";
                if (f.stats.damageTaken < d.dmg) return id + ": no damage";
            }
            return null;
        }

        // Off (the rules' default), a stage does nothing.
        public static string HazardsStayOff()
        {
            var w = World("redrock", "");
            for (int k = 0; k < 2500; k++) { Run(w, 1); if (w.hazardRuns.Count > 0) return "one came with hazards off"; }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("Layouts: every stage stands in every layout", EveryLayoutStands);
            yield return ("Layouts: everyone can jump up", EveryoneReachesThem);
            yield return ("Layouts: a moving platform carries its riders", RidersAreCarried);
            yield return ("Layouts: a rising lift catches a faller", ALiftCatches);
            yield return ("Layouts: the lifts start level", LiftsStartLevel);
            yield return ("Layouts: what holds the deck up is solid", NobodyPassesUnder);
            yield return ("Ledge: an up special that bumps the underside slides round to it", BumpedUpSpecialsReachTheLedge);
            yield return ("Layouts: the same after a rollback", RollsBackTheSame);
            yield return ("Hazards: announced, then one hit each", HazardsWarnThenHit);
            yield return ("Hazards: none with the rule off", HazardsStayOff);
            yield return ("Layouts: the select's switch goes all the way round", TheSwitchGoesRound);
        }
    }
}
