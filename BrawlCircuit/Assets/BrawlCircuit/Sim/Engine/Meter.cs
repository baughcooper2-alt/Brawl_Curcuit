// =============================================================================
// Meter.cs - spending the Surge Meter's bars with both bumpers (Btn.Amp: both grab buttons held together), Mortal Kombat
// style (WorldConfig.surge on; the bars fill in Surge.cs):
//   * 1 bar, an amplified special: both bumpers within Mech.AMP_WINDOW frames of a special starting turn it into its
//     amplified move (the special's id + "Amp", when the fighter has one: "nspecialAmp"...), carrying on from the same frame.
//   * Mech.BURST_BARS bars (all of them), a break: both bumpers while being hit (hitstun or tumbling) end it on the spot: the fighter's own "burst" move
//     if they have one, else they're simply free; untouchable for Mech.BURST_INTANGIBLE frames, every rival close by pushed
//     off (Combat.MeterBurst).
//   * All the bars, the Circuit Breaker (Surge.cs TryBreaker), from anything a fighter's free to act out of (or the first
//     frames of a grab: the first bumper down a frame early starts one).
// SUPERS mode (WorldConfig.supers, the GAME RULES' METER MODE) for a fighter with supers (CharacterDef.supers): from anything
// they're free to act out of, 1 bar plays their SUPER 1, 2 bars their SUPER 2 and the full meter their Circuit Breaker (the
// ULTIMATE): always the best one that's filled, whichever way the stick is held, and only the bars it costs.
// The break out of a combo still works; there are no amplified specials.
// The right trigger + A (Btn.Super) plays the same supers, in either METER MODE, and only them. The trigger is also the
// shield and A also an attack, so it works from a shield and out of the first frames of the dodge or attack that whichever
// was pressed first began.
// Both bumpers also press grab (the first of them down a frame early starts one): a press that spends the meter eats it.
// =============================================================================
namespace BrawlCircuit.Sim
{
    public static class Meter
    {
        static readonly string[] Specials = { "nspecial", "sspecial", "uspecial", "dspecial" };

        public static void Use(SimWorld w, Fighter f, CharacterDef def)
        {
            if (!w.surge || w.phase != "playing" || w.breakerBy >= 0 || !f.IsActive) return;
            bool both = f.Buffered(BI.Amp), one = f.Buffered(BI.Super);
            if (!both && !one) return;
            if (f.duoSecond || f.possessedBy >= 0) return;
            int bars = w.SurgeBars(f), burst = System.Math.Min((int)Mech.BURST_BARS, w.BarsOf(f));

            // BURST_BARS bars: break out of a combo
            if (both && (f.state == FState.HITSTUN || f.state == FState.TUMBLE) && bars >= burst)
            {
                Spent(f);
                w.SpendBars(f, burst);
                f.hitstun = 0;
                f.hitlag = 0;
                f.kbx = f.kby = 0;
                f.vx = 0;
                f.vy = System.Math.Max(0, f.vy);
                f.tumble = false;
                f.intangible = System.Math.Max(f.intangible, (int)Mech.BURST_INTANGIBLE);
                // their own break move does its own pushing (Darwin's dome, Koko's flashbang); else the plain push off
                if (def.Move("burst") != null) f.EnterState(FState.SPECIAL, "burst");
                else { Actions.ToIdleOrAir(f); Combat.MeterBurst(w, f); }
                w.events.Add(new SimEvent { type = "meterBurst", port = f.port, x = f.x, y = f.y + def.height * 0.5 });
                return;
            }

            // CLASSIC, 1 bar, held: an amplified special that breaks the grab (Darwin's Total Recall)
            if (!w.supers && both && f.state == FState.GRABBED && f.grabPartner >= 0 && bars >= 1 && def.Move("dspecialAmp") is MoveDef br && br.breaksGrab)
            {
                Spent(f);
                w.SpendBars(f, 1);
                Actions.ReleaseGrab(w, w.fighters[f.grabPartner], f, false);
                f.EnterState(FState.SPECIAL, "dspecialAmp");
                w.events.Add(new SimEvent { type = "amplify", port = f.port, x = f.x, y = f.y + def.height * 0.5, id = "dspecialAmp" });
                return;
            }

            // CLASSIC, 1 bar: amplify the special just started
            if (!w.supers && both && f.state == FState.SPECIAL && f.move != null && f.stateFrame <= Mech.AMP_WINDOW && bars >= 1)
            {
                string amp = AmpOf(def, f.move);
                if (amp != null && def.Move(amp) != null)
                {
                    Spent(f);
                    w.SpendBars(f, 1);
                    // carries on from the same frame, but never past the amplified move's first shot or hitbox (pressed late,
                    // it winds back to just before them, so none of its own are skipped)
                    int at = System.Math.Min(f.stateFrame, FirstActive(def.Move(amp)) - 1);
                    f.EnterState(FState.SPECIAL, amp, true);
                    f.stateFrame = System.Math.Max(1, at);
                    w.events.Add(new SimEvent { type = "amplify", port = f.port, x = f.x, y = f.y + def.height * 0.5, id = amp });
                    return;
                }
            }

            // the best super the bars buy (the trigger + A, in CLASSIC too)
            var sup = w.supers || one ? def.supers : null;
            if (sup != null)
            {
                if (Ready(f, one, sup)) Super(w, f, def, sup, bars);
                return;
            }

            // all of them: the Circuit Breaker
            if (w.SurgeReady(f) && Ready(f, one, null))
            {
                Leave(f);
                if (w.TryBreaker(f)) Spent(f);
            }
        }

        // SUPERS mode: the best the bars buy, and into it.
        static void Super(SimWorld w, Fighter f, CharacterDef def, SupersSpec sup, int bars)
        {
            int level = w.SurgeReady(f) ? 3 : bars;
            if (level == 3)
            {
                Leave(f);
                if (w.TryBreaker(f)) Spent(f);
                return;
            }
            if (level < 1) return;
            string id = level == 1 ? sup.super1 : sup.super2;
            if (id == null || def.Move(id) == null) return;
            Spent(f);
            w.SpendBars(f, level);
            Leave(f);
            f.EnterState(FState.SPECIAL, id);
            w.events.Add(new SimEvent { type = "super", port = f.port, x = f.x, y = f.y + def.height * 0.5, id = id, level = level });
        }

        // Whether the press can act now. `one`: the right trigger + A, from what those two begin on their own as well.
        const int EarlyDodge = 6, EarlyAttack = 4;
        static bool Ready(Fighter f, bool one, SupersSpec sup)
        {
            if (Free(f) || (f.state == FState.GRAB && f.stateFrame <= 3)) return true;
            if (!one) return false;
            switch (f.state)
            {
                case FState.SHIELD: case FState.SHIELD_DROP: return true;
                case FState.SPOT_DODGE: case FState.ROLL: case FState.AIR_DODGE: return f.stateFrame <= EarlyDodge;
                case FState.ATTACK: case FState.AIR_ATTACK: return f.stateFrame <= EarlyAttack;
                case FState.SPECIAL: return f.stateFrame <= EarlyAttack && (sup == null || (f.move != sup.super1 && f.move != sup.super2));
            }
            return false;
        }

        // Out of whatever they'd begun (Ready), as if it hadn't been: an air dodge isn't used up, nor its burst of speed kept.
        static void Leave(Fighter f)
        {
            if (Free(f)) return;
            if (f.state == FState.AIR_DODGE)
            {
                f.airdodges = System.Math.Max(0, f.airdodges - 1);
                f.airdodgeUsed = false;
                f.smokeLeft = 0; // (Master Kroakus's: he never went)
                if (f.subState == 1) { f.vx *= 0.35; f.vy *= 0.35; }
            }
            Actions.ToIdleOrAir(f);
        }

        // The press is used: nothing else (a grab, or the trigger's shield and A's attack) comes of it.
        static void Spent(Fighter f)
        {
            if (f.Consume(BI.Super))
            {
                f.Consume(BI.Shield);
                f.Consume(BI.Attack);
                f.Consume(BI.Special);
            }
            f.Consume(BI.Amp);
            f.Consume(BI.Grab);
        }

        // A special's amplified move: "nspecial" -> "nspecialAmp" (a gear or air version keeps its own name: "airNspecialAmp").
        // A stance's own special with no amplified move of its own (Koko's "nspecialH") turns into the plain one's.
        public static string AmpOf(CharacterDef def, string move)
        {
            if (move.EndsWith("Amp")) return null; // (already amplified)
            if (def.recon != null && def.Move(move + "Amp") == null)
                foreach (var kv in def.gearMoves)
                    foreach (var (gear, own) in kv.Value)
                        if (System.Array.IndexOf(gear, "recon") >= 0 && own == move) { move = kv.Key; break; }
            foreach (var s in Specials)
                if (move.IndexOf(s, System.StringComparison.OrdinalIgnoreCase) >= 0) return move + "Amp";
            return null;
        }

        static int FirstActive(MoveDef m)
        {
            int first = int.MaxValue;
            foreach (var h in m.hitboxes) first = System.Math.Min(first, h.start);
            foreach (var e in m.events) if (e.t == "proj") first = System.Math.Min(first, e.f);
            return first == int.MaxValue ? (int)Mech.AMP_WINDOW + 1 : first;
        }

        static bool Free(Fighter f)
        {
            switch (f.state)
            {
                case FState.IDLE: case FState.WALK: case FState.DASH: case FState.RUN: case FState.RUN_TURN: case FState.SKID:
                case FState.TURN: case FState.CROUCH: case FState.JUMP_SQUAT: case FState.LANDING: case FState.AIR:
                    return true;
            }
            return false;
        }
    }
}
