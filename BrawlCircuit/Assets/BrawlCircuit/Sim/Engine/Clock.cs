// =============================================================================
// Clock.cs - the GAME RULES' time limit (WorldConfig.timeLimit / timeBattle).
//
//   * A TIME battle: falls cost no stock (everyone comes back, over and over); when time's up the most KOs wins (fewer
//     falls breaks a tie). A team's score is its members' together.
//   * A STOCK battle with a time limit: when time's up the most stocks left wins.
//   * A tie either way: Sudden Death. The tied (fighters, or teams) are put back on their spots with one stock each at
//     Mech.SUDDEN_DEATH_PERCENT, everyone else is out, and a new 3-2-1 starts it (the "suddenDeath" event: the crowd's
//     roar). From then on it's a stock battle with no clock: the last one standing wins.
// The clock only runs while the match is being played: not in the countdown, nor while a Circuit Breaker plays (Surge.cs).
// =============================================================================
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        // A time battle before Sudden Death: a fall scores the KO and costs no stock.
        public bool TimeScoring => timeBattle && !suddenDeath;

        // One tick of the clock (SimWorld.Step, while playing).
        void TickClock()
        {
            if (timeLeft > 0 && --timeLeft == 0) TimeUp();
        }

        // How a fighter stands when time's up: a time battle's KOs (fewer falls ahead on the same), a stock battle's stocks.
        public double Score(Fighter f) => timeBattle ? f.stats.kos * 1000.0 - f.stats.falls : f.stocks;

        void TimeUp()
        {
            timeUp = true;
            timeLeft = 0;
            events.Add(new SimEvent { type = "timeUp" });
            if (survive && fighters.Count > 0)
            {
                // a story survive fight: lasting is the win (a KO on this very tick already took the stock)
                var me = fighters[0];
                EndMatch(me.stocks > 0 ? 0 : fighters.FindIndex(f => f.team != me.team && f.stocks > 0 && !f.duoSecond));
                return;
            }
            // counted in teams (solo, everyone's their own): a team's score is its members' together
            var score = new Dictionary<int, double>();
            foreach (var f in fighters) score[f.team] = (score.TryGetValue(f.team, out var s) ? s : 0) + Score(f);
            double best = double.MinValue;
            foreach (var s in score.Values) if (s > best) best = s;
            var leaders = new HashSet<int>();
            foreach (var kv in score) if (kv.Value == best) leaders.Add(kv.Key);
            if (leaders.Count > 1)
            {
                StartSuddenDeath(leaders);
                return;
            }
            // the winner: the leading team's best player
            int win = -1;
            foreach (var f in fighters)
                if (leaders.Contains(f.team) && !f.duoSecond && (win < 0 || Score(f) > Score(fighters[win]))) win = f.port;
            EndMatch(win);
        }

        void StartSuddenDeath(HashSet<int> tied)
        {
            suddenDeath = true;
            timeLeft = -1;
            ClearForReset();
            foreach (var f in fighters)
            {
                f.surge = 0; // (a fresh start: no Circuit Breaker waiting)
                f.surgeLeft = 0;
                if (tied.Contains(f.team))
                {
                    ResetToSpawn(f);
                    f.stocks = 1;
                    f.percent = f.statPercent = Mech.SUDDEN_DEATH_PERCENT;
                    f.lastHitBy = -1;
                    f.invincible = 0;
                }
                else
                {
                    f.stocks = 0;
                    if (f.outAt < 0) f.outAt = frame;
                    f.grabPartner = -1;
                    f.ledgeId = -1;
                    f.EnterStateDeferred(FState.ELIMINATED);
                }
            }
            phase = "countdown";
            phaseFrame = 0;
            events.Add(new SimEvent { type = "suddenDeath" });
        }
    }
}
