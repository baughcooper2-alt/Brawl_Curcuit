// =============================================================================
// Surge.cs - the Surge Meter and the Circuit Breaker (the GAME RULES' SURGE METER: WorldConfig.surge).
//
//   * The meter (Fighter.surge, 0-100) fills slowly by itself while the match is played and faster with every percent of
//     damage taken (Mech.SURGE_FILL_SECONDS / SURGE_PER_DAMAGE, x the rules' surgeRate). An M&M's pair share their
//     leader's.
//   * Full ("surgeReady"), it's held for Mech.SURGE_READY_FRAMES (the fighter glows, FighterView.Surge.cs); a neutral
//     special meanwhile unleashes the Circuit Breaker (Actions.DoSpecial). Not used in time, it's lost ("surgeLost") and the
//     meter starts again from empty.
//   * The Circuit Breaker ("breaker"): a fighter's own (CharacterDef.breaker: Breaker.cs) plays its move at once (after a call-out only if
//     Mech.BREAKER_CALL_FRAMES holds one).
//     Anyone without one gets the placeholder: the match holds still for Mech.BREAKER_FRAMES while the screen cuts to a nuclear
//     blast (GameUI.Breaker.cs), then every rival still in play is hit by it (Combat.Blast: Mech.BREAKER_DAMAGE, launched) and
//     play goes on ("breakerEnd").
// =============================================================================
namespace BrawlCircuit.Sim
{
    public partial class SimWorld
    {
        // Whose meter a fighter uses: their player's (an M&M's partner: its leader's).
        public Fighter SurgeOwner(Fighter f) => f.player >= 0 && f.player < fighters.Count ? fighters[f.player] : f;

        public bool SurgeReady(Fighter f) => surge && SurgeOwner(f).surgeLeft > 0;

        // The meter, a tick (before TrackStats, which moves statPercent on to this tick's percent).
        void TickSurge(Fighter f)
        {
            if (!surge || phase != "playing" || breakerBy >= 0 || f.duoSecond || !f.IsActive) return; // (nor on the tick one starts)
            if (f.surgeLeft > 0)
            {
                if (--f.surgeLeft == 0)
                {
                    f.surge = 0;
                    events.Add(new SimEvent { type = "surgeLost", port = f.port, x = f.x, y = f.y });
                }
                return;
            }
            double taken = System.Math.Max(0, f.percent - f.statPercent);
            f.surge += surgeRate * (100 / (Mech.SURGE_FILL_SECONDS * Mech.TickRate) + taken * Mech.SURGE_PER_DAMAGE);
            if (f.surge < 100) return;
            f.surge = 100;
            f.surgeLeft = (int)Mech.SURGE_READY_FRAMES;
            events.Add(new SimEvent { type = "surgeReady", port = f.port, x = f.x, y = f.y + GameData.Character(f.charId).height * 0.5 });
        }

        // Dev mode: everyone's meter full at once (between ticks).
        public void DevFillSurge()
        {
            if (!surge) return;
            foreach (var f in fighters)
            {
                if (f.duoSecond || !f.IsActive) continue;
                f.surge = 100;
                f.surgeLeft = (int)Mech.SURGE_READY_FRAMES;
                devEvents.Add(new SimEvent { type = "surgeReady", port = f.port, x = f.x, y = f.y + GameData.Character(f.charId).height * 0.5 });
            }
        }

        // A neutral special with the meter full: the Circuit Breaker starts (true). Not from an M&M's partner playing itself,
        // nor through a body Bill's driving (it isn't his meter), nor from Bill while he's inside one. A fighter with their own
        // (CharacterDef.breaker) goes into its move (the match held still for Mech.BREAKER_CALL_FRAMES first: 0, straight in;
        // Breaker.cs); anyone else gets
        // the placeholder blast. Everyone's percent is noted as it begins (Fighter.breakerPct: a breaker throw's killAt).
        public bool TryBreaker(Fighter f)
        {
            if (!SurgeReady(f) || breakerBy >= 0 || phase != "playing") return false;
            if (f.possessedBy >= 0 || f.possessing >= 0 || (f.duoMate >= 0 && !f.duoLead)) return false;
            var def = GameData.Character(f.charId);
            var spec = def.breaker;
            bool own = spec != null && def.Move(spec.move) != null;
            var owner = SurgeOwner(f);
            owner.surge = 0;
            owner.surgeLeft = 0;
            foreach (var v in fighters) v.breakerPct = v.percent;
            // (a call-out hold of 0 frames: a fighter's own breaker goes straight into its move, the match never held)
            bool hold = !own || Mech.BREAKER_CALL_FRAMES >= 1;
            breakerBy = hold ? f.port : -1;
            breakerFrame = 0;
            breakerVictim = -1;
            breakerScene = own ? (hold ? "call" : null) : null;
            breakerFrames = (int)(own ? Mech.BREAKER_CALL_FRAMES : Mech.BREAKER_FRAMES);
            if (own) f.EnterState(FState.SPECIAL, spec.move);
            events.Add(new SimEvent { type = "breaker", port = f.port, id = own ? spec.name : null, x = f.x, y = f.y + def.height * 0.5 });
            return true;
        }
    }
}
