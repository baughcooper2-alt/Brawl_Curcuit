// =============================================================================
// ModeRun.cs - a game mode of its own on top of the match (Game Modes: the first lesson, Arcade, Home-Run, Story): it sets a
// match's rules, watches every tick, and says how it's going. GameLoop.run holds the one being played (null: a plain match);
// what's on screen for it is in Runtime/UI (GameUI.Lesson.cs and the others). No Unity here.
// =============================================================================
namespace BrawlCircuit.Sim
{
    public abstract class ModeRun
    {
        // The rules of the match about to start (after the player's own were put in).
        public virtual void Setup(WorldConfig cfg) { }
        // The match is up, before its first tick.
        public virtual void Begin(SimWorld w) { }
        // After each tick.
        public virtual void OnTick(SimWorld w) { }
    }
}
