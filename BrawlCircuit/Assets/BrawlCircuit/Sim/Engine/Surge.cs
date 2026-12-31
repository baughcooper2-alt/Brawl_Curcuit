// =============================================================================
// Surge.cs - the Surge Meter and the Circuit Breaker (the GAME RULES' SURGE METER: WorldConfig.surge).
//
//   * The meter (Fighter.surge, 0-100) fills mostly by being hit (Mech.SURGE_PER_DAMAGE for every percent taken), a little by landing hits (SURGE_PER_HIT, none for
//     SURGE_SPENT_HOLD frames after spending bars) and slowly by itself (SURGE_FILL_SECONDS), x the rules' surgeRate. An M&M's pair share their
//     leader's.
//   * It fills in Mech.SURGE_BARS bars ("surgeBar" as each fills, "surgeReady" when they all have: the fighter glows,
//     FighterView.Surge.cs) that stay until they're spent: both bumpers spend them (Meter.cs) on an amplified special
//     (1 bar), a break out of a combo (Mech.BURST_BARS) or, all full, the Circuit Breaker.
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

        public bool SurgeReady(Fighter f) => surge && SurgeOwner(f).surge >= 100 - 1e-6;

        // One bar's worth of the meter, and how many whole bars a fighter has to spend.
        public static double SurgeBar => 100 / Mech.SURGE_BARS;
        public int SurgeBars(Fighter f) => surge ? (int)System.Math.Floor((SurgeOwner(f).surge + 1e-6) / BarOf(f)) : 0;
        // How many bars a fighter's own meter is in (SupersSpec.bars: Morana's is in two halves), and one of them.
        public int BarsOf(Fighter f) => GameData.Character(SurgeOwner(f)).supers is SupersSpec s && s.bars > 0 ? s.bars : (int)Mech.SURGE_BARS;
        public double BarOf(Fighter f) => 100.0 / BarsOf(f);

        // Spends n bars of f's meter (their owner's).
        public void SpendBars(Fighter f, int n)
        {
            var o = SurgeOwner(f);
            o.surge = System.Math.Max(0, o.surge - n * BarOf(f));
            if (o.surge < 1e-6) o.surge = 0;
            o.surgeFull = 0;
            o.surgeHold = (int)Mech.SURGE_SPENT_HOLD;
        }

        // The meter, a tick (before TrackStats, which moves statPercent and statDealt on to this tick's).
        void TickSurge(Fighter f)
        {
            if (!surge || phase != "playing" || breakerBy >= 0 || f.duoSecond || !f.IsActive) return; // (nor on the tick one starts)
            if (f.surgeHold > 0) f.surgeHold--;
            if (f.surge >= 100 - 1e-6) { f.surgeFull++; return; }
            int before = SurgeBars(f);
            double taken = System.Math.Max(0, f.percent - f.statPercent);
            double dealt = f.surgeHold > 0 ? 0 : System.Math.Max(0, f.stats.damageDealt - f.statDealt);
            f.surge += surgeRate * (100 / (Mech.SURGE_FILL_SECONDS * Mech.TickRate) + dealt * Mech.SURGE_PER_HIT + taken * Mech.SURGE_PER_DAMAGE);
            if (f.surge < 100 - 1e-6)
            {
                int now = SurgeBars(f);
                if (now > before) events.Add(new SimEvent { type = "surgeBar", port = f.port, x = f.x, y = f.y + GameData.Character(f).height * 0.5, dx = now }); // (dx: how many bars are full)
                return;
            }
            f.surge = 100;
            f.surgeFull = 0;
            events.Add(new SimEvent { type = "surgeReady", port = f.port, x = f.x, y = f.y + GameData.Character(f).height * 0.5 });
        }

        // A chase's share of the meter (Combat.Chase): none while the bars just spent hold it.
        public void ChaseSurge(Fighter f) => EarnSurge(f, Mech.CHASE_SURGE);

        // `amount` of the meter for something done well (a chase, a parry): none while the bars just spent hold it.
        public void EarnSurge(Fighter f, double amount)
        {
            var o = SurgeOwner(f);
            if (!surge || o.surgeHold > 0 || o.surge >= 100 - 1e-6) return;
            int before = SurgeBars(f);
            o.surge = System.Math.Min(100, o.surge + amount * surgeRate);
            double y = f.y + GameData.Character(f).height * 0.5;
            if (o.surge >= 100 - 1e-6)
            {
                o.surge = 100;
                o.surgeFull = 0;
                events.Add(new SimEvent { type = "surgeReady", port = o.port, x = f.x, y = y });
            }
            else if (SurgeBars(f) > before) events.Add(new SimEvent { type = "surgeBar", port = o.port, x = f.x, y = y, dx = SurgeBars(f) });
        }

        // Dev mode: everyone's meter full at once (between ticks).
        public void DevFillSurge()
        {
            if (!surge) return;
            foreach (var f in fighters) if (!f.duoSecond && f.IsActive) DevSetBars(f, BarsOf(f));
        }

        // Training and dev mode: f's meter at exactly this many bars (0: empty, all of them: full), between ticks. It fills on
        // from there as ever, with the same signs as bars filled in play.
        public void DevSetBars(Fighter f, int bars)
        {
            if (!surge) return;
            var o = SurgeOwner(f);
            int before = SurgeBars(o), all = BarsOf(o);
            bars = System.Math.Max(0, System.Math.Min(all, bars));
            o.surge = bars == all ? 100 : bars * BarOf(o);
            o.surgeFull = 0;
            o.surgeHold = 0;
            if (!o.IsActive || bars < all && bars <= before) return;
            devEvents.Add(new SimEvent { type = bars == all ? "surgeReady" : "surgeBar", port = o.port, x = o.x, y = o.y + GameData.Character(o).height * 0.5, dx = bars == all ? 0 : bars });
        }

        // Both bumpers with the meter full (Meter.cs): the Circuit Breaker starts (true). Not from an M&M's partner playing itself,
        // nor through a body Bill's driving (it isn't his meter), nor from Bill while he's inside one. A fighter with their own
        // (CharacterDef.breaker) goes into its move (the match held still for Mech.BREAKER_CALL_FRAMES first: 0, straight in;
        // Breaker.cs); anyone else gets
        // the placeholder blast. Everyone's percent is noted as it begins (Fighter.breakerPct: a breaker throw's killAt).
        public bool TryBreaker(Fighter f)
        {
            if (!SurgeReady(f) || breakerBy >= 0 || phase != "playing") return false;
            if (f.possessedBy >= 0 || f.possessing >= 0 || (f.duoMate >= 0 && !f.duoLead)) return false;
            var def = GameData.Character(f);
            var spec = def.breaker;
            bool own = spec != null && def.Move(spec.move) != null;
            var with = TeamOpen(f);
            var owner = SurgeOwner(f);
            owner.surge = 0;
            owner.surgeFull = 0;
            owner.surgeHold = (int)Mech.SURGE_SPENT_HOLD;
            foreach (var v in fighters) v.breakerPct = v.percent;
            // (a call-out hold of 0 frames: a fighter's own breaker goes straight into its move, the match never held)
            bool hold = !own || Mech.BREAKER_CALL_FRAMES >= 1;
            breakerBy = hold ? f.port : -1;
            breakerFrame = 0;
            breakerVictim = -1;
            breakerScene = own ? (hold ? "call" : null) : null;
            breakerFrames = (int)(own ? Mech.BREAKER_CALL_FRAMES : Mech.BREAKER_FRAMES);
            if (own) f.EnterState(FState.SPECIAL, spec.move);
            TeamUltimate(f, with);
            events.Add(new SimEvent { type = "breaker", port = f.port, id = own ? spec.name : null, x = f.x, y = f.y + def.height * 0.5 });
            return true;
        }
    }
}
