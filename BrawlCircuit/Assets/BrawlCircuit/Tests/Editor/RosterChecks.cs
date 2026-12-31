// =============================================================================
// RosterChecks.cs - the launch roster (Darwin and DudDud): on the select screen, and playable before they have any moves
// (their moves are built in the Move Lab). A fighter with no moves must still run, jump, shield, dodge, get hit and be
// KO'd, and every button pressed must do nothing worse than nothing.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class RosterChecks
    {
        static readonly string[] Launch = { "darwin", "duddud", "kaiser", "grudge", "echo", "kroakus", "briggs", "finn", "scourge", "cairn", "maverick", "jackpot", "kurenai", "morana" };

        static SimWorld Match(string p1, string p2, string stage = "thecircuit")
        {
            var cfg = new WorldConfig { stageId = stage, seed = 7, stocks = 2, skipCountdown = true };
            cfg.players.Add(new PlayerConfig { charId = p1 });
            cfg.players.Add(new PlayerConfig { charId = p2 });
            return SimWorld.Create(cfg);
        }

        static string Sane(SimWorld w)
        {
            foreach (var f in w.fighters)
                if (double.IsNaN(f.x) || double.IsNaN(f.y) || double.IsInfinity(f.x) || double.IsInfinity(f.y))
                    return $"{f.charId} ended up at ({f.x}, {f.y})";
            return null;
        }

        // The roster's playable fighters are the launch two, in order; the original cast stays loaded as extras.
        public static string LaunchRoster()
        {
            if (GameData.CharacterOrder.Count < 2 || GameData.CharacterOrder[0] != "darwin" || GameData.CharacterOrder[1] != "duddud")
                return "the roster should start Darwin, DudDud: " + string.Join(", ", GameData.CharacterOrder);
            foreach (var id in Launch)
            {
                var c = GameData.Character(id);
                if (c.weight <= 0 || c.height <= 0 || c.hurtboxes.Count == 0) return id + ": no body (weight, height, hurtboxes)";
            }
            if (GameData.Character("darwin").weight <= GameData.Character("duddud").weight) return "Darwin should outweigh DudDud";
            return null;
        }

        // Every button and stick direction, mashed at random for a minute each way round: nothing throws, nobody leaves
        // the numbers, and they really move and leave the ground.
        public static string MashWithoutMoves()
        {
            foreach (var (a, b) in new[] { ("darwin", "duddud"), ("duddud", "darwin") })
            {
                var w = Match(a, b);
                var rng = new SeededRng(99);
                double minX = 1e9, maxX = -1e9, maxY = -1e9;
                var inp = new InputFrame[2];
                for (int t = 0; t < 3600; t++)
                {
                    for (int p = 0; p < 2; p++)
                    {
                        if (t % 6 != 0) continue; // (held a few frames, like a player)
                        int buttons = 0;
                        foreach (var btn in Btn.List) if (rng.Next() < 0.25) buttons |= btn;
                        inp[p] = InputFrame.Make(rng.Next() * 2 - 1, rng.Next() * 2 - 1, rng.Next() < 0.2 ? rng.Next() * 2 - 1 : 0, 0, buttons);
                    }
                    try { w.Step(inp); }
                    catch (Exception e) { return $"{a} vs {b}, frame {t}: {e.GetType().Name}: {e.Message}"; }
                    var f = w.fighters[0];
                    minX = Math.Min(minX, f.x);
                    maxX = Math.Max(maxX, f.x);
                    maxY = Math.Max(maxY, f.y);
                    string bad = Sane(w);
                    if (bad != null) return $"frame {t}: {bad}";
                }
                if (maxX - minX < 20) return $"{a} barely moved ({minX:0} .. {maxX:0})";
                if (maxY < 10) return $"{a} never left the ground";
            }
            return null;
        }

        // CPUs play the launch two against each other for two minutes without anything breaking.
        public static string CpusPlay()
        {
            var w = Match("darwin", "duddud");
            var cpus = new[] { new CpuController(0, 9, 11), new CpuController(1, 9, 12) };
            var inp = new InputFrame[2];
            for (int t = 0; t < 7200 && w.phase == "playing"; t++)
            {
                try
                {
                    inp[0] = cpus[0].Think(w);
                    inp[1] = cpus[1].Think(w);
                    w.Step(inp);
                }
                catch (Exception e) { return $"frame {t}: {e.GetType().Name}: {e.Message}"; }
                string bad = Sane(w);
                if (bad != null) return $"frame {t}: {bad}";
            }
            return null;
        }

        // Hit by someone who has moves: they take damage, fly, and a high enough percent is a KO (a stock lost).
        public static string HitAndKOd()
        {
            foreach (var id in Launch)
            {
                var w = Match("vanta", id, "thefinalline");
                if (!w.DevPlace(0, -12, 1) || !w.DevPlace(1, 0, -1)) return "couldn't place them";
                var v = w.fighters[1];
                v.percent = 250;
                int stocks = v.stocks;
                var smash = new List<InputFrame>();
                if (!MoveInputs.For("fsmash", 1, smash, out _)) return "no input for a forward smash";
                var inp = new InputFrame[2];
                bool hit = false;
                for (int t = 0; t < 400; t++)
                {
                    inp[0] = t < smash.Count ? smash[t] : InputFrame.Neutral;
                    inp[1] = InputFrame.Neutral;
                    w.Step(inp);
                    foreach (var e in w.events) if (e.type == "hit" && e.port == 1) hit = true;
                    if (v.stocks < stocks) break;
                }
                if (!hit) return id + " wasn't hit by Vanta's forward smash from up close";
                if (v.stocks >= stocks) return id + " at 250% survived Vanta's forward smash";
            }
            return null;
        }

        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("roster: Darwin and DudDud are the launch roster, with bodies", LaunchRoster);
            yield return ("roster: with no moves yet, mashing every button and stick breaks nothing; they run and jump", MashWithoutMoves);
            yield return ("roster: CPUs play Darwin vs DudDud for two minutes", CpusPlay);
            yield return ("roster: Darwin and DudDud are hit, launched and KO'd", HitAndKOd);
        }
    }
}
