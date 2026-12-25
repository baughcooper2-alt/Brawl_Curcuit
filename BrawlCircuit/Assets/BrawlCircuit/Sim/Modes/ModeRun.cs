// =============================================================================
// ModeRun.cs - a game mode of its own on top of the match (Game Modes: the first lesson, Arcade, Home-Run, Story): it sets a
// match's rules, watches every tick, and says how it's going. GameLoop.run holds the one being played (null: a plain match);
// what's on screen for it is in Runtime/UI (GameUI.Lesson.cs and the others). No Unity here.
// =============================================================================
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    // Someone in a mode's fight.
    public sealed class RunSeat
    {
        public string charId;
        public bool you, champion;     // champion: in their gold look
        public int team, level = 1, stocks = 1, skin;
        public double size = 1, hp, poise, damage;

        // Their numbers into the match's (PlayerConfig).
        public void Into(PlayerConfig p, bool teams)
        {
            p.team = teams ? team : -1;
            p.stocks = stocks;
            p.size = size;
            p.hp = hp;
            p.poise = poise;
            p.startDamage = hp > 0 ? SimWorld.BossPercent : damage;
        }
    }

    public abstract class ModeRun
    {
        // The rules of the match about to start (after the player's own were put in).
        public virtual void Setup(WorldConfig cfg) { }
        // The match is up, before its first tick.
        public virtual void Begin(SimWorld w) { }
        // Straight into it: no entrances.
        public virtual bool Quick => false;
        // What the players press, on its way into the match (a clock that has run out holds them still).
        public virtual void Inputs(SimWorld w, IList<InputFrame> inputs) { }
        // After each tick.
        public virtual void OnTick(SimWorld w) { }
        // The match is over and this mode takes it from there: no results screen (Ended is called instead, after GAME!).
        public virtual bool OwnEnd => false;
        public virtual void Ended(SimWorld w) { }
    }
}
