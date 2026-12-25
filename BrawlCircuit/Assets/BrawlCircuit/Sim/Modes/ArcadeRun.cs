// =============================================================================
// ArcadeRun.cs - ARCADE: seven stops from the first bell to the champion, then the fighter's own ending.
//
//   1, 2  one on one               5  a swarm: three small ones at once
//   3     the two you beat, back   6  your rival
//         as a team (you get a     7  the champion: a giant in gold, with health instead of a percent (Boss.cs), who gets
//         partner)                    angry at half of it
//   4     a bonus: Home-Run
//
// Three difficulties. Every stop pays points (KOs, stocks left, little damage taken, speed); a loss can be tried again for half
// the score. What it looks like: Runtime/UI/GameUI.Arcade.cs. The same seed always deals the same ladder.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public sealed class ArcadeStop
    {
        public string kind, stage, layout = "";  // kind: duel, team, bonus, swarm, rival, boss
        public readonly List<RunSeat> seats = new List<RunSeat>(); // the player first
        public bool Teams => kind == "team" || kind == "swarm";
        public RunSeat Foe => seats.Find(s => s.team == 1);
    }

    public sealed class ArcadeRun : ModeRun
    {
        public static readonly string[] Levels = { "EASY", "NORMAL", "HARD" };
        public const string Champion = "kaiser", SecondChampion = "grudge"; // (who waits at the top; the second for the first)

        public readonly string you;
        public readonly int skin, difficulty;
        public readonly List<ArcadeStop> stops = new List<ArcadeStop>();
        public int at, score, tries;            // the stop you're on; tries: how often a loss was tried again
        public bool played, won;                // the stop has been played, and how it went
        public bool Finished => played && won && at == stops.Count - 1;
        public readonly List<(string what, int points)> tally = new List<(string, int)>(); // what the last stop paid
        public HomeRun bonus;                   // the bonus stop's own rules
        public bool raging;                     // the champion's past half
        public event Action<SimWorld> Rage;     // (GameLoop: their level goes up)

        public ArcadeStop Now => stops[at];
        public override bool OwnEnd => !Finished; // (the last one ends on the podium, as any match does)
        public override bool Quick => Now.kind == "bonus";

        public static string RivalOf(string id) => id switch
        {
            "darwin" => "duddud", "duddud" => "darwin", "echo" => "kroakus", "kroakus" => "echo",
            "grudge" => "briggs", "briggs" => "darwin", _ => "briggs",
        };

        public ArcadeRun(string you, int skin, int difficulty, uint seed, IList<string> roster, IList<string> stages)
        {
            this.you = you;
            this.skin = skin;
            this.difficulty = Math.Max(0, Math.Min(Levels.Length - 1, difficulty));
            var rng = new SeededRng(seed);
            string boss = you == Champion ? SecondChampion : Champion, rival = RivalOf(you);
            var others = new List<string>();
            foreach (var id in roster) if (id != you && id != boss && id != rival) others.Add(id);
            Shuffle(others, rng);
            string Other(int i) => others.Count > 0 ? others[i % others.Count] : rival;
            // the champion waits in the arena; the rest is dealt from the other stages, none twice while they last
            string home = stages.Contains("arena_v2") ? "arena_v2" : stages[0];
            var where = new List<string>();
            foreach (var s in stages) if (s != home) where.Add(s);
            if (where.Count == 0) where.Add(home);
            Shuffle(where, rng);
            int dealt = 0;

            // how good they are: up as you climb
            int Level(int step) => Math.Min(9, new[] { 1, 3, 5 }[this.difficulty] + step * (this.difficulty == 0 ? 1 : 2) / 2);
            RunSeat Foe(string id, int step, int stocks = 1) => new RunSeat { charId = id, team = 1, level = Level(step), stocks = stocks };
            ArcadeStop Stop(string kind, params RunSeat[] them)
            {
                var s = new ArcadeStop { kind = kind, stage = kind == "boss" ? home : kind == "bonus" ? HomeRun.StageId : where[dealt++ % where.Count] };
                s.seats.Add(new RunSeat { charId = you, you = true, skin = skin, stocks = 2 });
                s.seats.AddRange(them);
                stops.Add(s);
                return s;
            }
            Stop("duel", Foe(Other(0), 0));
            Stop("duel", Foe(Other(1), 1));
            Stop("team", new RunSeat { charId = Other(2), team = 0, level = Level(3), stocks = 2 }, Foe(Other(0), 2, 2), Foe(Other(1), 2, 2));
            Stop("bonus", new RunSeat { charId = HomeRun.Bag, team = 1, level = 0 });
            var small = new RunSeat[3];
            for (int i = 0; i < 3; i++) { small[i] = Foe(Other(3), 1, this.difficulty == 2 ? 2 : 1); small[i].size = 0.62; small[i].skin = i; small[i].damage = 35; }
            Stop("swarm", small);
            Stop("rival", Foe(rival, 5, 2));
            Stop("boss", new RunSeat
            {
                charId = boss, team = 1, champion = true, level = Math.Min(9, Level(5)), size = 1.6,
                hp = new[] { 200, 280, 360 }[this.difficulty], poise = new[] { 42, 52, 62 }[this.difficulty],
            });
        }

        static void Shuffle(List<string> l, SeededRng rng)
        {
            for (int i = l.Count - 1; i > 0; i--)
            {
                int j = (int)(rng.Next() * (i + 1));
                (l[i], l[j]) = (l[j], l[i]);
            }
        }

        public override void Setup(WorldConfig cfg)
        {
            played = won = raging = false;
            tally.Clear();
            cfg.surge = cfg.supers = true;
            cfg.hazards = false;
            for (int i = 0; i < cfg.players.Count && i < Now.seats.Count; i++) Now.seats[i].Into(cfg.players[i], Now.Teams);
            bonus = Now.kind == "bonus" ? new HomeRun() : null;
            bonus?.Setup(cfg);
        }

        public override void Begin(SimWorld w) => bonus?.Begin(w);
        public override void Inputs(SimWorld w, IList<InputFrame> inputs) => bonus?.Inputs(w, inputs);

        public override void OnTick(SimWorld w)
        {
            bonus?.OnTick(w);
            if (raging || Now.kind != "boss" || w.phase != "playing") return;
            var b = w.fighters[w.fighters.Count - 1];
            if (b.hpMax <= 0 || b.hp > b.hpMax * 0.5 || b.hp <= 0) return;
            raging = true;
            b.surge = Math.Min(100, b.surge + 200 / 3.0); // (two bars at once)
            w.Note(new SimEvent { type = "bossRage", port = b.port, x = b.x, y = b.y + GameData.Character(b).height * 0.5 });
            Rage?.Invoke(w);
        }

        public override void Ended(SimWorld w)
        {
            if (played) return;
            played = true;
            var me = w.fighters[0];
            int pay = difficulty + 2; // x2, x3, x4 (halved at the end: 1, 1.5, 2)
            void Pay(string what, double points) { int p = (int)Math.Round(points * pay / 2 / 10) * 10; if (p > 0) tally.Add((what, p)); }
            if (bonus != null)
            {
                won = true; // (a bonus can't be lost)
                Pay(bonus.Metres.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " M", bonus.Metres * 25);
            }
            else
            {
                won = w.winnerTeam >= 0 ? w.winnerTeam == me.team : w.winner == 0;
                if (won)
                {
                    Pay(Now.kind == "boss" ? "CHAMPION BEATEN" : "WIN", Now.kind == "boss" ? 6000 : Now.kind == "rival" ? 3000 : 1500);
                    Pay("KO x" + me.stats.kos, me.stats.kos * 500);
                    if (me.stocks > 1) Pay("NO STOCK LOST", 1000);
                    Pay("LITTLE DAMAGE", Math.Max(0, 1500 - me.stats.damageTaken * 10));
                    Pay("SPEED", Math.Max(0, 100 - w.playedTicks / Mech.TickRate) * 15);
                }
            }
            foreach (var t in tally) score += t.points;
        }

        // Up to the next stop.
        public void Climb() { if (played && won && at < stops.Count - 1) { at++; played = false; } }
        // The same one again, for half the score.
        public void Again() { score = score / 20 * 10; tries++; played = false; }
    }
}
