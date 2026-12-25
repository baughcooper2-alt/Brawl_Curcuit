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
        public bool copy;              // a copy made of static (Story): in that look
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
        // Two sides; and everyone in the fight on now, the player first (null: just a match's line-up).
        public virtual bool Teams => false;
        public virtual List<RunSeat> Line => null;
        // Out of the fight before its end: a loss, where there's one to take.
        public virtual void GiveUp() { }

        public bool raging;                            // the boss is past half their health
        public event System.Action<SimWorld> Rage;     // (GameUI: their level goes up)

        // A boss at half their health gets angry: two bars at once.
        protected void WatchBoss(SimWorld w)
        {
            if (raging || w.phase != "playing") return;
            var b = w.fighters[w.fighters.Count - 1];
            if (b.hpMax <= 0 || b.hp > b.hpMax * 0.5 || b.hp <= 0) return;
            raging = true;
            b.surge = System.Math.Min(100, b.surge + 200 / 3.0);
            w.Note(new SimEvent { type = "bossRage", port = b.port, x = b.x, y = b.y + GameData.Character(b).height * 0.5 });
            Rage?.Invoke(w);
        }
    }
}
