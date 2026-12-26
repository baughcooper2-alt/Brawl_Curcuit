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
            // hits landed fill it more than hits taken, but not just after spending bars (a super's own)
            before = f.surge;
            f.stats.damageDealt += 10;
            Run(w, 1);
            gain = f.surge - before;
            want = 10 * Mech.SURGE_PER_HIT + passive / sec;
            if (Math.Abs(gain - want) > 1e-6) return $"10% dealt filled {gain:0.000}, expected {want:0.000}";
            if (Mech.SURGE_PER_HIT <= Mech.SURGE_PER_DAMAGE) return "being hit fills the meter as fast as hitting";
            var s = World(c => c.surge = true);
            var a = s.fighters[0];
            a.surge = 50;
            s.SpendBars(a, 1);
            before = a.surge;
            a.stats.damageDealt += 10;
            Run(s, 1);
            if (a.surge - before > 1) return "a super's own hits filled the meter";
            // the rate scales it all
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

        // Koko's break (every bar): out of hitstun into his flashbang backflip; a rival close by is left dazed.
        public static string KokoFlashbangBreak()
        {
            var w = World(c => { c.surge = true; c.players[0].charId = "duddud"; });
            var a = w.fighters[0];
            var b = w.fighters[1];
            Run(w, 30);
            b.x = a.x + 5;
            a.surge = 100;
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

        // Both bumpers spend the bars: all three break out of being hit (free at once, untouchable, the attacker pushed off); 1
        // amplifies a special just started that has an amplified move; with too few bars nothing happens (the press grabs).
        public static string SurgeBarsSpent()
        {
            var w = World(c => c.surge = true);
            var a = w.fighters[0];
            var b = w.fighters[1];
            Run(w, 30);
            b.x = a.x + 10;
            a.surge = 100;
            a.EnterState(FState.HITSTUN);
            a.hitstun = 40;
            if (!Run(w, 1, "meterBurst", 0, I(0, 0, Btn.Amp | Btn.Grab))) return "no break out of hitstun with every bar";
            if (a.state == FState.HITSTUN || a.intangible <= 0) return "not free and untouchable after the break: " + a.state;
            if (w.SurgeBars(a) != 0) return "the break didn't spend every bar: " + a.surge;
            var w2 = World(c => c.surge = true);
            var c2 = w2.fighters[0];
            Run(w2, 30);
            c2.surge = SimWorld.SurgeBar * 2.5;
            c2.EnterState(FState.HITSTUN);
            c2.hitstun = 40;
            if (Run(w2, 1, "meterBurst", 0, I(0, 0, Btn.Amp | Btn.Grab))) return "a break with only two bars";
            return null;
        }

        // DudDud's own Circuit Breaker (data/characters/duddud.json "breaker", breakers.json "duddud_jungle"): the claws grab a rival
        // in front, the throw slows the match and cuts to the cutscene, the match holds while its hits land, then the rival's
        // launched upward.
        // Koko's Circuit Breaker, Arsenal Overdrive: no cutscene. He rises, holds in the air through the barrage and the mega-beam
        // (intangible meanwhile), and a rival out in front gets hit by it.
        public static string KokoArsenalOverdrive()
        {
            var w = World(c => { c.surge = true; c.players[0].charId = "duddud"; });
            var a = w.fighters[0];
            var rival = w.fighters[1];
            var spec = GameData.Character("duddud").breaker;
            if (spec == null || spec.scene != null || spec.move != "breaker") return "Koko's breaker isn't Arsenal Overdrive";
            Run(w, 30);
            rival.x = rival.prevX = a.x + a.facing * 24;
            a.surge = 100;
            bool scene = false, started = false;
            double y0 = a.y, top = a.y;
            var inp = new InputFrame[2];
            for (int k = 0; k < 260; k++)
            {
                inp[0] = k == 0 ? I(0, 0, Btn.Amp | Btn.Grab) : InputFrame.Neutral;
                inp[1] = InputFrame.Neutral;
                w.Step(inp);
                foreach (var e in w.events) if (e.type == "breakerScene") scene = true;
                if (a.move == "breaker") started = true;
                top = Math.Max(top, a.y);
            }
            if (!started) return "the breaker move never played (" + a.move + ")";
            if (scene) return "it cut to a cutscene";
            if (top - y0 < 5) return "he didn't rise for it (" + (top - y0) + ")";
            if (rival.percent <= 0) return "the barrage and mega-beam missed a rival in front (" + rival.state + ")";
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

        // Back in soon after a knockout, and not untouchable for long: under 3 seconds from the KO to being hit again.
        public static string QuickReturn()
        {
            var w = World(null);
            KoBy(w, 1, 0);
            var f = w.fighters[1];
            var inp = new InputFrame[2];
            int pad = -1, off = -1, open = -1;
            for (int t = 1; t < 400 && open < 0; t++)
            {
                inp[1] = f.state == FState.RESPAWN ? I(1) : I(); // (held from the start: it lets go of the pad as soon as it can)
                w.Step(inp);
                if (pad < 0 && f.state == FState.RESPAWN) pad = t;
                if (pad >= 0 && off < 0 && f.state != FState.RESPAWN) off = t;
                if (off >= 0 && !Combat.IsIntangible(f)) open = t;
            }
            if (open < 0) return $"never back in play (pad {pad}, off it {off})";
            if (off - pad < 8) return $"off the pad after {off - pad} ticks: before it's been seen";
            if (open - off < 45) return $"only {open - off} ticks untouchable after leaving the pad";
            return open <= 180 ? null : $"{open} ticks from the KO to being hit again";
        }

        // An air hit on a rival, both off the stage, gives a jump and an air dodge back and some meter: once until the ground,
        // and never over the stage.
        public static string ChasePays()
        {
            var bad = new List<string>();
            string Try(bool outThere, bool again)
            {
                var w = World(c => c.surge = true);
                var a = w.fighters[0];
                var v = w.fighters[1];
                double edge = w.Stage.solids[0].x2;
                bool seen = false;
                a.chased = again;
                a.grounded = v.grounded = false;
                a.groundId = v.groundId = -1;
                a.x = a.prevX = outThere ? edge + 20 : 0;
                v.x = v.prevX = a.x + 8;
                a.y = a.prevY = v.y = v.prevY = 40;
                a.facing = 1;
                a.EnterState(FState.AIR);
                v.EnterState(FState.AIR);
                a.jumpsUsed = 2;
                a.airdodges = 2;
                a.airdodgeUsed = true;
                double meter = a.surge;
                bool hit = false;
                a.EnterState(FState.AIR_ATTACK, "nair");
                var inp = new InputFrame[2];
                for (int t = 0; t < 40 && !hit; t++)
                {
                    a.vy = v.vy = 0;
                    w.Step(inp);
                    foreach (var e in w.events) { hit |= e.type == "hit" && e.port == 1; seen |= e.type == "chase" && e.port == 0; }
                }
                if (!hit) return "the air attack never landed";
                bool want = outThere && !again;
                if (seen != want) return want ? "no chase" : "a chase it shouldn't have had";
                if (want != (a.jumpsUsed == 1 && !a.airdodgeUsed && a.airdodges == 1)) return $"jumps used {a.jumpsUsed}, air dodges {a.airdodges}";
                if (want && a.surge < meter + Mech.CHASE_SURGE) return $"the meter went {meter:0.0} to {a.surge:0.0}";
                a.RefreshAirResources();
                return a.chased ? "still spent after touching the ground" : null;
            }
            foreach (var (o, g) in new[] { (true, false), (true, true), (false, false) })
                if (Try(o, g) is string s) bad.Add((o ? "off the stage" : "over the stage") + (g ? ", again: " : ": ") + s);
            return bad.Count == 0 ? null : string.Join("; ", bad);
        }

        // A boss with no health left goes out, even when a small hit lands in the last blow's freeze.
        public static string BossGoesOut()
        {
            var w = World(c => { c.players[1].hp = 50; c.players[1].stocks = 1; });
            var b = w.fighters[1];
            b.lastHitBy = 0;
            b.percent = SimWorld.BossPercent + 60;
            Run(w, 5);
            if (b.hp > 0) return "60 damage left a 50 health boss " + b.hp;
            Combat.StartLaunch(w, b, 0, new PendingLaunch { kb = 10, angle = 45 }, 4);
            Run(w, 600);
            return w.phase == "gameover" && w.winner == 0 ? null : $"still {w.phase}: the boss is {b.state} at {b.x:0},{b.y:0}";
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

        // SNAP's jumps, measured on every fighter on the roster (Smash Ultimate's shape): a full hop is past 45% of its
        // height 4 frames after leaving the floor, tops out where its numbers say and is in the air 42 to 58 frames; a tapped
        // short hop is 40 to 62% as high; the double jump lifts about as high as the full hop (fighters with one only).
        public static string SnapJumps()
        {
            int snap = PresetIndex("SNAP");
            if (snap < 0) return "no SNAP preset";
            var bad = new List<string>();
            foreach (var id in GameData.CharacterOrder)
            {
                (double top, double at4, int air) Hop(int hold, bool twice)
                {
                    var w = World(c => { c.movement = snap; c.players[0].charId = id; }, 2, "finalline");
                    var f = w.fighters[0];
                    Run(w, 10);
                    double y0 = f.y, top = y0, at4 = 0;
                    int air = 0, again = -1;
                    var inp = new InputFrame[w.PlayerCount];
                    for (int k = 0; k < 220; k++)
                    {
                        for (int i = 0; i < inp.Length; i++) inp[i] = InputFrame.Neutral;
                        if (k < hold || (again >= 0 && k < again + 3)) inp[0] = I(0, 0, Btn.Jump);
                        w.Step(inp);
                        if (!f.grounded) air++;
                        else if (air > 0) break;
                        if (air == 4) at4 = f.y - y0;
                        if (twice && again < 0 && air > 6 && f.vy <= 0) { again = k + 1; y0 = f.y; } // (from the top of the first)
                        top = Math.Max(top, f.y);
                    }
                    return (top - y0, at4, air);
                }
                var full = Hop(20, false);
                var tap = Hop(2, false);
                var d = GameData.Character(id);
                double want = d.fullHop * d.fullHop / (2 * d.gravity);
                if (Math.Abs(full.top - want) > want * 0.06) bad.Add($"{id}: a full hop rose {full.top:0.0}, its numbers say {want:0.0}");
                if (full.at4 < full.top * 0.45) bad.Add($"{id}: 4 frames in, a full hop is only {full.at4:0.0} of {full.top:0.0} up");
                if (full.air < 42 || full.air > 58) bad.Add($"{id}: a full hop is {full.air} frames in the air");
                if (tap.top < full.top * 0.4 || tap.top > full.top * 0.62) bad.Add($"{id}: a short hop rose {tap.top:0.0} of a full hop's {full.top:0.0}");
                if (d.doubleJumps != 1) continue;
                var twice = Hop(20, true);
                if (twice.top < full.top * 0.75 || twice.top > full.top * 1.25) bad.Add($"{id}: a double jump rose {twice.top:0.0}, a full hop {full.top:0.0}");
            }
            World(null);
            return bad.Count == 0 ? null : string.Join("; ", bad);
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
            yield return ("rules: Koko's Arsenal Overdrive (no cutscene) rises and hits a rival in front", KokoArsenalOverdrive);
            yield return ("rules: Circuit Breaker launches from 0%, KOs from 100%", BreakerLaunch);
            yield return ("rules: launch rate scales knockback", LaunchRate);
            yield return ("rules: time battle scores KOs, costs no stock, most KOs wins", TimeBattle);
            yield return ("rules: the clock holds in the countdown and a Circuit Breaker", ClockHolds);
            yield return ("rules: a tie at time up is Sudden Death (300%, one stock, a countdown)", SuddenDeath);
            yield return ("rules: stock battle with a time limit, most stocks wins", StockTimeLimit);
            yield return ("rules: back in play soon after a knockout", QuickReturn);
            yield return ("rules: a hit off the stage gives a jump back, once", ChasePays);
            yield return ("rules: a boss with no health left always goes out", BossGoesOut);
            yield return ("rules: MOVEMENT presets scale every fighter, jump heights by their factors, CLASSIC restores", MovementPresets);
            yield return ("rules: MOVEMENT FAST: a tap back turns round, held it dashes (CLASSIC: tap dashes)", TapBackTurns);
            yield return ("rules: MOVEMENT short-hop window: let go early a short hop, held past it a full hop", ShortHopWindow);
            yield return ("rules: MOVEMENT SNAP: a full hop leaps then hangs, short hops half as high, double jumps as high", SnapJumps);
            yield return ("rules: MOVEMENT presets set their mechanics (hitlag), CLASSIC puts them back", PresetMechValues);
            yield return ("rules: every fighter's initial dash is faster than their run", DashBursts);
        }
    }
}
