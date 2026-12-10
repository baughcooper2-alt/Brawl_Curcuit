// =============================================================================
// RulesChecks.cs - the GAME RULES' mechanics: the Surge Meter and the Circuit Breaker (Sim/Engine/Surge.cs), the time
// limit, time battles and Sudden Death (Sim/Engine/Clock.cs), the launch rate. Each returns null on success or a failure
// message (run with SimChecks: dotnet run -c Release --project unity/SimTests).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class RulesChecks
    {
        static SimWorld World(Action<WorldConfig> rules, int players = 2, string stage = "finalline")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 1, stocks = 3, skipCountdown = true };
            for (int i = 0; i < players; i++) cfg.players.Add(new PlayerConfig { charId = "vanta" });
            rules?.Invoke(cfg);
            return SimWorld.Create(cfg);
        }

        static InputFrame I(double lx = 0, double ly = 0, int b = 0) => InputFrame.Make(lx, ly, 0, 0, b);

        // n ticks; true if an event of that type came up (for that port, -2: anyone's)
        static bool Run(SimWorld w, int n, string type = null, int port = -2, InputFrame? p1 = null)
        {
            bool seen = false;
            var inp = new InputFrame[w.PlayerCount];
            for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
            for (int k = 0; k < n; k++)
            {
                inp[0] = k == 0 && p1.HasValue ? p1.Value : InputFrame.Neutral;
                w.Step(inp);
                if (type != null) foreach (var e in w.events) if (e.type == type && (port == -2 || e.port == port)) seen = true;
            }
            return seen;
        }

        // Knocked out by `by` (put past the side blast zone, their last hit theirs).
        static void KoBy(SimWorld w, int port, int by)
        {
            var f = w.fighters[port];
            f.lastHitBy = by;
            f.grounded = false; // (in the air: on the floor they'd be kept on it)
            f.groundId = -1;
            f.EnterStateDeferred(FState.AIR);
            f.x = f.prevX = w.Stage.blast.right + 20;
            Run(w, 1);
        }

        public static string SurgeFills()
        {
            var w = World(c => c.surge = true);
            var f = w.fighters[0];
            int sec = 60;
            Run(w, sec);
            double passive = 100 / Mech.SURGE_FILL_SECONDS; // a second of play
            if (Math.Abs(f.surge - passive) > 1e-6) return $"a second's passive fill {f.surge:0.000}, expected {passive:0.000}";
            double before = f.surge;
            f.percent += 10; // 10% taken
            Run(w, 1);
            double gain = f.surge - before, want = 10 * Mech.SURGE_PER_DAMAGE + passive / sec;
            if (Math.Abs(gain - want) > 1e-6) return $"10% taken filled {gain:0.000}, expected {want:0.000}";
            // the rate scales both
            var fast = World(c => { c.surge = true; c.surgeRate = 2; });
            Run(fast, sec);
            if (Math.Abs(fast.fighters[0].surge - 2 * passive) > 1e-6) return "SURGE SPEED x2 didn't fill twice as fast";
            // off: nothing
            var off = World(null);
            Run(off, sec);
            if (off.fighters[0].surge != 0) return "the meter filled with the rule off";
            return null;
        }

        // n ticks with both players' inputs by tick (k)
        static void Drive(SimWorld w, int n, Func<int, InputFrame> p0, Func<int, InputFrame> p1 = null)
        {
            var inp = new InputFrame[w.PlayerCount];
            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                inp[0] = p0(k);
                if (p1 != null) inp[1] = p1(k);
                w.Step(inp);
            }
        }

        // Darwin's Neural Lock (nspecialAmp, 1 bar): both bumpers early in his neutral special amplify it; whoever it catches
        // in the air is held still there, then launched.
        public static string DarwinNeuralLock()
        {
            var w = World(c => { c.surge = true; c.players[0].charId = "darwin"; });
            var a = w.fighters[0];
            var rival = w.fighters[1];
            Run(w, 30);
            a.surge = SimWorld.SurgeBar * 1.5;
            rival.x = a.x + a.facing * 15;
            rival.y = a.y + 6;
            rival.grounded = false;
            rival.EnterState(FState.AIR);
            Drive(w, 2, k => k == 0 ? I(0, 0, Btn.Special) : I(0, 0, Btn.Amp | Btn.Grab));
            if (a.move != "nspecialAmp") return "both bumpers didn't amplify the special (move " + a.move + ")";
            if (w.SurgeBars(a) != 0) return "the amplify didn't spend a bar: " + a.surge;
            for (int k = 0; k < 30 && rival.psyHold <= 0; k++) Run(w, 1);
            if (rival.psyHold <= 0) return "the lock never held the rival (state " + rival.state + ")";
            double y0 = rival.y;
            Run(w, 40);
            if (Math.Abs(rival.y - y0) > 0.01 || rival.state != FState.DIZZY) return "the rival wasn't held still: " + rival.state + " dy " + (rival.y - y0);
            Run(w, 60);
            if (rival.psyHold > 0 || rival.state == FState.DIZZY) return "the hold never let go";
            if (rival.y <= y0) return "not launched up when the hold let go";
            return null;
        }

        // Darwin's Total Recall (dspecialAmp) goes off while he's held, breaking the grab.
        public static string DarwinTotalRecallBreaksGrab()
        {
            var w = World(c => { c.surge = true; c.players[0].charId = "darwin"; c.players[1].charId = "duddud"; });
            var a = w.fighters[0];
            var b = w.fighters[1];
            Run(w, 30);
            a.surge = SimWorld.SurgeBar * 1.2;
            b.x = a.x + 6;
            b.facing = -1;
            Drive(w, 30, k => InputFrame.Neutral, k => k == 0 ? I(0, 0, Btn.Grab) : InputFrame.Neutral);
            if (a.state != FState.GRABBED) return "the grab didn't take (Darwin " + a.state + ")";
            Drive(w, 1, k => I(0, 0, Btn.Amp | Btn.Grab));
            if (a.state != FState.SPECIAL || a.move != "dspecialAmp" || a.grabPartner >= 0) return "Total Recall didn't break the grab: " + a.state + " " + a.move;
            return null;
        }

        // Koko's break (2 bars): out of hitstun into his flashbang backflip; a rival close by is left dazed.
        public static string KokoFlashbangBreak()
        {
            var w = World(c => { c.surge = true; c.players[0].charId = "duddud"; });
            var a = w.fighters[0];
            var b = w.fighters[1];
            Run(w, 30);
            b.x = a.x + 5;
            a.surge = SimWorld.SurgeBar * 2.1;
            a.EnterState(FState.HITSTUN);
            a.hitstun = 40;
            Drive(w, 1, k => I(0, 0, Btn.Amp | Btn.Grab));
            if (a.state != FState.SPECIAL || a.move != "burst") return "no break into his own burst move: " + a.state + " " + a.move;
            Run(w, 6);
            if (b.state != FState.DIZZY) return "the flashbang didn't daze the rival: " + b.state;
            return null;
        }

        // Koko's amplified up special rings bullets every way: more shots than the plain one.
        public static string KokoAmplifiedShots()
        {
            int Shots(bool amp)
            {
                var w = World(c => { c.surge = true; c.players[0].charId = "duddud"; });
                var a = w.fighters[0];
                Run(w, 30);
                a.surge = SimWorld.SurgeBar * 1.2;
                int n = 0;
                var inp = new InputFrame[2];
                for (int k = 0; k < 30; k++)
                {
                    inp[0] = k == 0 ? I(0, 1, Btn.Special) : k == 1 && amp ? I(0, 0, Btn.Amp | Btn.Grab) : InputFrame.Neutral;
                    inp[1] = InputFrame.Neutral;
                    w.Step(inp);
                    foreach (var e in w.events) if (e.type == "projectile" && e.port == 0) n++;
                }
                return n;
            }
            int plain = Shots(false), amped = Shots(true);
            if (amped < plain + 8) return "the Gun-Kata Spiral fired " + amped + " to the plain " + plain;
            return null;
        }

        public static string SurgeReadyThenLost()
        {
            var w = World(c => c.surge = true);
            var f = w.fighters[0];
            f.surge = 99.999;
            if (!Run(w, 1, "surgeReady", 0)) return "no surgeReady at full";
            if (!w.SurgeReady(f) || w.SurgeBars(f) != (int)Mech.SURGE_BARS) return "not ready with every bar: " + w.SurgeBars(f);
            f.percent += 30; // (damage taken while it's full doesn't overfill it)
            Run(w, 1500);
            if (!w.SurgeReady(f) || f.surge > 100) return "the full meter didn't keep: " + f.surge;
            // a neutral special no longer sets it off; both bumpers do
            if (Run(w, 1, "breaker", 0, I(0, 0, Btn.Special))) return "a neutral special set the Circuit Breaker off";
            return null;
        }

        // Both bumpers spend the bars: 2 break out of being hit (free at once, untouchable, the attacker pushed off); 1
        // amplifies a special just started that has an amplified move; with too few bars nothing happens (the press grabs).
        public static string SurgeBarsSpent()
        {
            var w = World(c => c.surge = true);
            var a = w.fighters[0];
            var b = w.fighters[1];
            Run(w, 30);
            b.x = a.x + 10;
            a.surge = SimWorld.SurgeBar * 2 + 1;
            a.EnterState(FState.HITSTUN);
            a.hitstun = 40;
            if (!Run(w, 1, "meterBurst", 0, I(0, 0, Btn.Amp | Btn.Grab))) return "no break out of hitstun with 2 bars";
            if (a.state == FState.HITSTUN || a.intangible <= 0) return "not free and untouchable after the break: " + a.state;
            if (w.SurgeBars(a) != 0) return "the break didn't spend 2 bars: " + a.surge;
            var w2 = World(c => c.surge = true);
            var c2 = w2.fighters[0];
            Run(w2, 30);
            c2.surge = SimWorld.SurgeBar * 0.5;
            c2.EnterState(FState.HITSTUN);
            c2.hitstun = 40;
            if (Run(w2, 1, "meterBurst", 0, I(0, 0, Btn.Amp | Btn.Grab))) return "a break with half a bar";
            return null;
        }

        // DudDud's own Circuit Breaker (data/characters/duddud.json "breaker", breakers.json "duddud_jungle"): the claws grab a rival
        // in front, the throw slows the match and cuts to the cutscene, the match holds while its hits land, then the rival's
        // launched upward.
        // Darwin's Gravity Slam: the psychic grip catches someone in front and holds them, and the stick then picks its own
        // slams (gearMoves "grip:nspecial"), not his usual throws. His levitation shoots off along the stick.
        public static string DarwinGravitySlamAndLevitation()
        {
            var w = World(c => { c.players[0].charId = "darwin"; });
            var a = w.fighters[0];
            var rival = w.fighters[1];
            Run(w, 30);
            rival.x = a.x + a.facing * 12;
            var inp = new InputFrame[2];
            bool held = false;
            for (int k = 0; k < 40 && !held; k++)
            {
                inp[0] = k == 0 ? I(0, 0, Btn.Special) : InputFrame.Neutral;
                inp[1] = InputFrame.Neutral;
                w.Step(inp);
                held = a.state == FState.GRAB_HOLD;
            }
            if (!held) return "the grip never caught them (state " + a.state + ", rival " + rival.state + ")";
            for (int k = 0; k < 30 && a.state == FState.GRAB_HOLD; k++)
            {
                inp[0] = I(a.facing, 0, 0);
                w.Step(inp);
            }
            if (a.move != "gsFThrow") return "forward from the grip played " + a.move + ", not gsFThrow";
            Run(w, 120);

            var w2 = World(c => { c.players[0].charId = "darwin"; });
            var b = w2.fighters[0];
            Run(w2, 30);
            int f0 = b.facing;
            double x0 = b.x, y0 = b.y;
            var inp2 = new InputFrame[2];
            for (int k = 0; k < 14; k++)
            {
                inp2[0] = k == 0 ? I(0, 1, Btn.Special) : I(-f0 * 0.7, 0.7, 0);
                inp2[1] = InputFrame.Neutral;
                w2.Step(inp2);
            }
            if (b.move != "uspecial") return "up special didn't start (" + b.move + ")";
            if (b.y <= y0 + 5) return "levitation didn't rise: " + (b.y - y0);
            if ((b.x - x0) * -f0 <= 3) return "levitation didn't follow the stick sideways: " + (b.x - x0);
            return null;
        }

        // Darwin's Checkmate: the pulse freezes a rival across the stage where they stand, he darts to them for his three
        // strikes, comes back to where he cast it and his finish launches them away from him.
        public static string DarwinCheckmate()
        {
            var w = World(c => { c.surge = true; c.players[0].charId = "darwin"; });
            var a = w.fighters[0];
            var rival = w.fighters[1];
            var m = GameData.Character("darwin").breaker?.mate;
            if (m == null) return "Darwin has no Checkmate";
            Run(w, 30);
            rival.x = a.x + a.facing * 40;
            double ox = a.x;
            a.surge = 100;
            a.surge = 100;
            var inp = new InputFrame[2];
            for (int k = 0; k < 120 && !rival.mateLock; k++)
            {
                inp[0] = k == 0 ? I(0, 0, Btn.Amp | Btn.Grab) : InputFrame.Neutral;
                inp[1] = InputFrame.Neutral;
                w.Step(inp);
            }
            if (!rival.mateLock) return "the pulse never froze the rival (move " + a.move + ")";
            double rx = rival.x, ry = rival.y, p0 = rival.percent;
            int strikes = 0;
            bool launched = false, away = false;
            for (int k = 0; k < 400 && !launched; k++)
            {
                w.Step(new[] { InputFrame.Neutral, InputFrame.Neutral });
                foreach (var e in w.events) if (e.type == "mateStrike") strikes++;
                if (rival.mateLock && (rival.x != rx || rival.y != ry)) return "the frozen rival moved";
                if (!rival.mateLock) { launched = true; away = Math.Abs(a.x - ox) < 0.5; }
            }
            if (strikes != m.hits) return strikes + " strikes, expected " + m.hits;
            if (!launched) return "never launched";
            if (!away) return "Darwin wasn't back where he cast it for the finish (" + (a.x - ox) + " off)";
            if (rival.percent <= p0 + m.launchDmg) return "too little damage: " + (rival.percent - p0);
            Run(w, 20);
            if (rival.state != FState.HITSTUN && rival.state != FState.KO) return "not launched: " + rival.state;
            if ((rival.x - rx) * a.facing <= 0) return "not sent away from him";
            return null;
        }

        public static string DudDudBreakerCutscene()
        {
            var w = World(c => { c.surge = true; c.players[0].charId = "duddud"; });
            var a = w.fighters[0];
            var rival = w.fighters[1];
            var spec = GameData.Character("duddud").breaker;
            if (spec == null || spec.scene != "duddud_jungle") return "DudDud has no jungle breaker";
            Run(w, 30);
            rival.x = a.x + a.facing * 9;
            a.surge = 100;
            a.surge = 100;
            bool scene = false;
            var inp = new InputFrame[2];
            for (int k = 0; k < 400 && !scene; k++)
            {
                inp[0] = k == 0 ? I(0, 0, Btn.Amp | Btn.Grab) : InputFrame.Neutral;
                inp[1] = InputFrame.Neutral;
                w.Step(inp);
                foreach (var e in w.events) if (e.type == "breakerScene") scene = true;
            }
            if (!scene) return "the cutscene never started (state " + rival.state + ", move " + a.move + ")";
            if (w.breakerScene != "duddud_jungle" || w.breakerVictim != 1) return "wrong scene or victim: " + w.breakerScene;
            double rx = rival.x, ry = rival.y;
            Run(w, spec.sceneFrames - 1);
            if (rival.x != rx || rival.y != ry) return "the match didn't hold still";
            double want = 0;
            foreach (var h in spec.sceneHits) want += h.dmg * Mech.ONE_V_ONE_DAMAGE_MULT;
            if (Math.Abs(rival.percent - want) > 0.5) return "scene hits dealt " + rival.percent + ", expected about " + want;
            Run(w, 40);
            if (w.breakerBy >= 0) return "still playing after its end";
            if (rival.state != FState.HITSTUN && rival.state != FState.KO) return "rival not launched after it: " + rival.state;
            if (rival.y <= ry) return "rival not sent upward";
            return null;
        }

        // Neutral special with the meter full: the match holds BREAKER_FRAMES, then every rival takes the blast; the one who
        // used it and their teammates don't.
        public static string BreakerHitsRivals()
        {
            var w = World(c => { c.surge = true; c.players[2].team = 0; c.players[0].team = 0; c.players[1].team = 1; }, 3);
            var a = w.fighters[0];
            var rival = w.fighters[1];
            var mate = w.fighters[2];
            a.surge = 100;
            a.surge = 100;
            rival.shieldHP = Mech.SHIELD_MAX;
            double rx = rival.x;
            if (!Run(w, 1, "breaker", 0, I(0, 0, Btn.Amp | Btn.Grab))) return "both bumpers didn't start the Circuit Breaker";
            if (w.breakerBy != 0 || a.surge != 0) return "the meter wasn't spent";
            if (Run(w, (int)Mech.BREAKER_FRAMES - 1, "hit")) return "someone was hit before its cinematic was over";
            if (rival.x != rx || rival.percent != 0) return "the match didn't hold still";
            if (!Run(w, 1, "hit", 1)) return "the rival wasn't hit at its end";
            if (w.breakerBy >= 0) return "still playing after its end";
            if (Math.Abs(rival.percent - Mech.BREAKER_DAMAGE) > 1e-6) return "rival took " + rival.percent;
            if (rival.state != FState.HITSTUN || rival.pendingLaunch == null || rival.lastHitBy != 0) return "rival not launched by it: " + rival.state;
            if (mate.percent != 0 || a.percent != 0) return "the user or their teammate was hit";
            // the meter off: neutral special is the fighter's own
            var off = World(null);
            off.fighters[0].surge = 100; // (even with a full meter left over)
            if (Run(off, 1, "breaker", 0, I(0, 0, Btn.Amp | Btn.Grab))) return "a Circuit Breaker with the rule off";
            if (off.fighters[0].state != FState.GRAB) return "both bumpers didn't just grab with the rule off: " + off.fighters[0].state;
            // a side special isn't it
            var side = World(c => c.surge = true);
            side.fighters[0].surge = 100;
            if (Run(side, 1, "breaker", 0, I(1, 0, Btn.Special))) return "a side special set it off";
            return null;
        }

        // Launched, not KO'd from 0%; KO'd from high percent.
        public static string BreakerLaunch()
        {
            foreach (var (pct, ko) in new[] { (0.0, false), (100.0, true) })
            {
                var w = World(c => c.surge = true);
                w.fighters[1].percent = pct;
                w.fighters[0].surge = 100;
                Run(w, 1, null, -2, I(0, 0, Btn.Amp | Btn.Grab));
                bool out_ = Run(w, (int)Mech.BREAKER_FRAMES + 300, "ko", 1);
                if (out_ != ko) return $"from {pct}% {(ko ? "not KO'd" : "KO'd")}";
            }
            return null;
        }

        public static string LaunchRate()
        {
            double Kb(double rate)
            {
                var w = World(c => { c.surge = true; c.launchRate = rate; });
                w.fighters[0].surge = 100;
                Run(w, 1, null, -2, I(0, 0, Btn.Amp | Btn.Grab));
                Run(w, (int)Mech.BREAKER_FRAMES);
                return w.fighters[1].pendingLaunch?.kb ?? 0;
            }
            double one = Kb(1), two = Kb(2);
            if (one <= 0 || Math.Abs(two - 2 * one) > 1e-6) return $"LAUNCH RATE x2: knockback {two:0.0}, x1 {one:0.0}";
            return null;
        }

        public static string TimeBattle()
        {
            var w = World(c => { c.timeBattle = true; c.timeLimit = 60; });
            if (!w.timeBattle || w.timeLeft != 3600) return "no 60 s clock: " + w.timeLeft;
            KoBy(w, 1, 0);
            var v = w.fighters[1];
            if (v.stocks != 1 || v.stats.falls != 1 || w.fighters[0].stats.kos != 1) return $"a fall cost a stock or wasn't scored: stocks {v.stocks}, KOs {w.fighters[0].stats.kos}";
            if (w.KoWouldEndMatch(1)) return "a KO would end a time battle";
            // a self-destruct isn't a KO for anyone
            KoBy(w, 0, 0);
            if (w.fighters[0].stats.kos != 1) return "a fighter scored their own fall";
            Run(w, 3000);
            if (w.phase == "gameover") return "over before time";
            if (!Run(w, 700, "timeUp")) return "time never ran out";
            if (w.phase != "gameover" || w.winner != 0) return $"P1 has more KOs: phase {w.phase}, winner {w.winner}";
            return null;
        }

        // The clock holds while a Circuit Breaker plays (and in the countdown).
        public static string ClockHolds()
        {
            var w = World(c => { c.timeBattle = true; c.timeLimit = 60; c.surge = true; });
            Run(w, 10);
            w.fighters[0].surge = 100;
            Run(w, 1, null, -2, I(0, 0, Btn.Amp | Btn.Grab));
            int left = w.timeLeft;
            Run(w, 100);
            if (w.timeLeft != left) return $"the clock ran during the Circuit Breaker: {left} -> {w.timeLeft}";
            var cd = World(c => { c.timeLimit = 60; }); // (a countdown first)
            cd.phase = "countdown";
            Run(cd, 50);
            if (cd.timeLeft != 3600) return "the clock ran in the countdown";
            return null;
        }

        public static string SuddenDeath()
        {
            var w = World(c => { c.timeBattle = true; c.timeLimit = 2; }, 3);
            KoBy(w, 2, 0);
            KoBy(w, 2, 1); // P1 and P2 one KO each, P3 none
            if (!Run(w, 200, "suddenDeath")) return "a tie didn't go to Sudden Death";
            if (!w.suddenDeath || w.phase != "countdown" || w.timeLeft != -1) return $"Sudden Death didn't start with a countdown: {w.phase}";
            for (int i = 0; i < 2; i++)
            {
                var f = w.fighters[i];
                if (f.stocks != 1 || f.percent != Mech.SUDDEN_DEATH_PERCENT || f.state != FState.IDLE) return $"P{i + 1} not at {Mech.SUDDEN_DEATH_PERCENT}% with one stock: {f.percent}, {f.stocks}, {f.state}";
            }
            if (w.fighters[2].state != FState.ELIMINATED) return "P3 (behind) wasn't out";
            Run(w, (int)Mech.COUNTDOWN_FRAMES + 2);
            if (w.phase != "playing") return "Sudden Death never started";
            KoBy(w, 1, 0);
            Run(w, (int)Mech.KO_WAIT + 2);
            if (w.phase != "gameover" || w.winner != 0) return $"a Sudden Death KO didn't end it: {w.phase}, winner {w.winner}";
            return null;
        }

        // A stock battle with a time limit: most stocks left wins; level, Sudden Death.
        public static string StockTimeLimit()
        {
            var w = World(c => c.timeLimit = 2);
            if (w.timeBattle) return "a stock battle became a time battle";
            KoBy(w, 1, 0);
            if (w.fighters[1].stocks != 2) return "a fall in a stock battle didn't cost a stock";
            Run(w, 200);
            if (w.phase != "gameover" || w.winner != 0 || !w.timeUp) return $"most stocks didn't win: {w.phase}, winner {w.winner}";
            var tie = World(c => c.timeLimit = 2);
            if (!Run(tie, 200, "suddenDeath")) return "level stocks didn't go to Sudden Death";
            var none = World(null);
            Run(none, 200);
            if (none.timeLeft != -1 || none.phase != "playing") return "a clock with no time limit";
            return null;
        }

        // MOVEMENT (MovementFeel): a preset scales every fighter's movement from its own file's numbers, keeps each jump's
        // height, and CLASSIC puts them all back exactly.
        static int PresetIndex(string name)
        {
            for (int i = 0; i < MovementFeel.Presets.Count; i++) if (MovementFeel.Presets[i].name == name) return i;
            return -1;
        }

        public static string MovementPresets()
        {
            if (MovementFeel.Presets.Count < 3 || MovementFeel.Presets[0].name != "CLASSIC") return "mechanics.json MOVEMENT_PRESETS should start CLASSIC and have HALFWAY / FAST";
            int ult = PresetIndex("FAST");
            if (ult < 0) return "no FAST preset";
            World(null);
            var d = GameData.Character("vanta");
            double run = d.runSpeed, air = d.airSpeed, g = d.gravity, hop = d.fullHop, fall = d.maxFall, accel = d.airAccelAdd;
            var p = MovementFeel.Presets[ult];
            World(c => c.movement = ult);
            if (Math.Abs(d.runSpeed - run * p.ground) > 1e-9) return $"FAST run {d.runSpeed}, expected {run * p.ground}";
            if (Math.Abs(d.airSpeed - air * p.air) > 1e-9) return "FAST air speed not scaled";
            if (Math.Abs(d.airAccelAdd - accel * p.airAccel) > 1e-9) return "FAST air acceleration not scaled";
            if (Math.Abs(d.maxFall - fall * p.fall) > 1e-9) return "FAST fall speed not scaled";
            if (Math.Abs(d.fullHop * d.fullHop / d.gravity - hop * hop / g * p.fullHopHeight) > 1e-6)
                return "FAST's full hop isn't its fullHopHeight times the file's";
            foreach (var c in GameData.Characters.Values) if (c.gravity <= 0 && c.fullHop > 0) return c.id + " lost its gravity";
            World(null);
            if (d.runSpeed != run || d.gravity != g || d.fullHop != hop) return "back on CLASSIC the numbers weren't the file's";
            return null;
        }

        // FAST / HALFWAY's turnDashDelay: a one-tick tap back (a keyboard key) turns round on the spot; held, it dashes
        // after the delay. CLASSIC: the tap dashes, as it always did.
        public static string TapBackTurns()
        {
            int ult = PresetIndex("FAST");
            for (int pass = 0; pass < 2; pass++)
            {
                bool classic = pass == 1;
                var w = World(c => c.movement = classic ? 0 : ult);
                var f = w.fighters[0];
                Run(w, 5);
                int face = f.facing;
                double x0 = f.x;
                var inp = new InputFrame[w.PlayerCount];
                bool dashed = false;
                for (int k = 0; k < 20; k++)
                {
                    for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                    if (k == 0) inp[0] = I(-face);
                    w.Step(inp);
                    if (f.state == FState.DASH) dashed = true;
                }
                if (classic && !dashed) return "CLASSIC: a tap back should still dash";
                if (classic) continue;
                if (dashed) return "FAST: a one-tick tap back dashed";
                if (f.facing != -face) return "FAST: a tap back didn't turn them round";
                if (Math.Abs(f.x - x0) > 2) return $"FAST: a tap back moved them {f.x - x0:0.0}";
                // held: a dash, the delay later, away from where they first faced
                int dashAt = -1;
                for (int k = 0; k < 20 && dashAt < 0; k++)
                {
                    for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                    inp[0] = I(face); // (back toward where they faced at first: away from their new facing)
                    w.Step(inp);
                    if (f.state == FState.DASH) dashAt = k;
                }
                if (dashAt < 0) return "FAST: holding back never dashed";
                if (dashAt > MovementFeel.TurnDashDelay + 2) return $"FAST: held back dashed only on tick {dashAt}";
                if (f.facing != face) return "FAST: the held dash went the wrong way";
            }
            World(null);
            return null;
        }

        // A ground jump on a preset with a short-hop window: let go within it, a short hop (no higher than the short hop's
        // height); held past it, the full hop's height even if let go of on the way up. CLASSIC: letting go late still cuts it.
        public static string ShortHopWindow()
        {
            int ult = PresetIndex("FAST");
            double Height(int preset, int hold)
            {
                var w = World(c => c.movement = preset, 2, "thecircuit");
                var f = w.fighters[0];
                Run(w, 10);
                double y0 = f.y, top = y0;
                var inp = new InputFrame[w.PlayerCount];
                for (int k = 0; k < 150; k++)
                {
                    for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                    if (k < hold) inp[0] = I(0, 0, Btn.Jump);
                    w.Step(inp);
                    top = Math.Max(top, f.y);
                }
                return top - y0;
            }
            var d = GameData.Character("vanta");
            int window = MovementFeel.Presets[ult].shortHopWindow;
            if (window <= 0) return "FAST has no short-hop window";
            double tap = Height(ult, (int)Mech.JUMP_SQUAT + 2), held = Height(ult, (int)Mech.JUMP_SQUAT + window + 4);
            World(c => c.movement = ult);
            double shortTop = d.shortHop * d.shortHop / (2 * d.gravity), fullTop = d.fullHop * d.fullHop / (2 * d.gravity);
            if (tap > shortTop * 1.1 + 1) return $"FAST: let go in the window it rose {tap:0.0}, a short hop is {shortTop:0.0}";
            if (held < fullTop * 0.93) return $"FAST: held past the window it rose {held:0.0}, a full hop is {fullTop:0.0}";
            double classic = Height(0, (int)Mech.JUMP_SQUAT + window + 4);
            World(null);
            double classicFull = d.fullHop * d.fullHop / (2 * d.gravity);
            if (classic > classicFull * 0.93) return $"CLASSIC: let go early it still rose a full hop ({classic:0.0} of {classicFull:0.0})";
            return null;
        }

        // A preset's "mech" values (FAST's heavier hitlag, hitboxes kept out in hitlag) are set by it and put back to
        // mechanics.json's own by CLASSIC.
        public static string PresetMechValues()
        {
            int ult = PresetIndex("FAST");
            World(null);
            double baseLag = Mech.HITLAG_BASE, baseIn = Mech.HITBOXES_IN_HITLAG;
            int classic20 = Combat.HitlagFrames(20, 1);
            World(c => c.movement = ult);
            var m = MovementFeel.Presets[ult].mech;
            if (!m.TryGetValue("HITLAG_BASE", out double want) || Mech.HITLAG_BASE != want) return "FAST didn't set HITLAG_BASE";
            if (Mech.HITBOXES_IN_HITLAG != 1) return "FAST doesn't keep hitboxes out in hitlag";
            int ult20 = Combat.HitlagFrames(20, 1);
            if (ult20 <= classic20) return $"a 20% hit freezes {ult20} frames on FAST, {classic20} on CLASSIC";
            World(null);
            if (Mech.HITLAG_BASE != baseLag || Mech.HITBOXES_IN_HITLAG != baseIn) return "CLASSIC didn't put the mechanics back";
            return null;
        }

        // Every fighter on the roster bursts out of a dash: initial dash faster than their run (Smash's initial dash).
        public static string DashBursts()
        {
            foreach (var id in GameData.CharacterOrder)
            {
                var d = GameData.Character(id);
                if (d.initialDash <= d.runSpeed) return $"{id}: initial dash {d.initialDash} isn't faster than the run {d.runSpeed}";
            }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("rules: Surge Meter fills slowly, faster with damage, x its speed; off: never", SurgeFills);
            yield return ("rules: a full Surge Meter keeps until it's spent; neutral special no longer spends it", SurgeReadyThenLost);
            yield return ("rules: both bumpers spend 2 bars to break out of being hit (not with too few)", SurgeBarsSpent);
            yield return ("meter: Darwin's Neural Lock holds them mid-air, then launches them", DarwinNeuralLock);
            yield return ("meter: Darwin's Total Recall breaks a grab", DarwinTotalRecallBreaksGrab);
            yield return ("meter: Koko's flashbang break dazes whoever's close", KokoFlashbangBreak);
            yield return ("meter: Koko's amplified up special rings out more shots", KokoAmplifiedShots);
            yield return ("rules: Circuit Breaker holds the match, then hits every rival (not the team)", BreakerHitsRivals);
            yield return ("rules: DudDud's Circuit Breaker grabs, plays the jungle cutscene, then launches them", DudDudBreakerCutscene);
            yield return ("rules: Darwin's Gravity Slam throws by the stick; his levitation follows it", DarwinGravitySlamAndLevitation);
            yield return ("rules: Darwin's Checkmate freezes them, strikes, then launches them all", DarwinCheckmate);
            yield return ("rules: Circuit Breaker launches from 0%, KOs from 100%", BreakerLaunch);
            yield return ("rules: launch rate scales knockback", LaunchRate);
            yield return ("rules: time battle scores KOs, costs no stock, most KOs wins", TimeBattle);
            yield return ("rules: the clock holds in the countdown and a Circuit Breaker", ClockHolds);
            yield return ("rules: a tie at time up is Sudden Death (300%, one stock, a countdown)", SuddenDeath);
            yield return ("rules: stock battle with a time limit, most stocks wins", StockTimeLimit);
            yield return ("rules: MOVEMENT presets scale every fighter, jump heights by their factors, CLASSIC restores", MovementPresets);
            yield return ("rules: MOVEMENT FAST: a tap back turns round, held it dashes (CLASSIC: tap dashes)", TapBackTurns);
            yield return ("rules: MOVEMENT short-hop window: let go early a short hop, held past it a full hop", ShortHopWindow);
            yield return ("rules: MOVEMENT presets set their mechanics (hitlag), CLASSIC puts them back", PresetMechValues);
            yield return ("rules: every fighter's initial dash is faster than their run", DashBursts);
        }
    }
}
