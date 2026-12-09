// Brawl Circuit > Movement A/B Report: measures every fighter on each GAME RULES MOVEMENT preset (mechanics.json
// MOVEMENT_PRESETS, Sim/Core/MovementFeel.cs) in the sim, plays level 9 CPU matches on each, and writes the numbers
// with Smash Ultimate's cast averages beside them to docs/MOVEMENT_AB.md. Nothing in the game changes: every fighter is
// put back on CLASSIC afterwards.
//   Ground, on Cartman's House (a long walk-off): distance covered in the first 20 / 45 frames of holding the stick
//   from standing, and the frames / distance a run takes to stop once let go.
//   Air: a full hop (Jump held) and a short hop (Jump tapped): frames from the press to landing, and peak height; the
//   frames a full drift one way takes to turn round once the stick is pushed the other way.
//   Matches: CPU vs CPU on The Circuit (Battlefield-sized), 3 stocks: length, hits per minute, damage at KO, share of
//   time in the air.
// Ultimate's numbers are the cast averages from SmashWiki (run 1.797, initial dash 1.932, traction 0.107, gravity
// 0.103, fall 1.592, full hop 32.56, short hop 15.76, air speed 1.043, max air acceleration 0.079, jump squat 3), put
// through the same point-mass physics and scaled by 2.6 (Brawl Circuit's units against Smash's: Battlefield's floor).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BrawlCircuit.Sim;
using UnityEditor;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    static class MovementReport
    {
        const double Scale = 2.6;
        const string RunStage = "cartmanhouse", MatchStage = "thecircuit";
        const int MatchesPerPreset = 10, MatchCap = 60 * 300;

        sealed class Feel
        {
            public double d20, d45, stopF, stopD, fullF, fullH, shortF, shortH, quickH, airTurn;
        }

        sealed class Matches
        {
            public double seconds, hitsPerMin, koPercent, airShare, speed;
            public int kos, finished;
        }

        [MenuItem("Brawl Circuit/Movement A∕B Report")]
        static void Run()
        {
            string data = Path.Combine(Application.streamingAssetsPath, "data");
            GameData.LoadFromDirectory(data);
            var ids = GameData.CharacterOrder.ToList();
            var sb = new StringBuilder();
            var feel = new Dictionary<string, Dictionary<string, Feel>>();
            var games = new List<(string name, Matches m)>();
            try
            {
                for (int p = 0; p < MovementFeel.Presets.Count; p++)
                {
                    string pn = MovementFeel.Presets[p].name;
                    EditorUtility.DisplayProgressBar("Movement A/B", pn + ": measuring fighters", (float)p / MovementFeel.Presets.Count);
                    var per = new Dictionary<string, Feel>();
                    foreach (var id in ids) per[id] = Measure(id, p);
                    feel[pn] = per;
                    EditorUtility.DisplayProgressBar("Movement A/B", pn + ": CPU matches", (p + 0.5f) / MovementFeel.Presets.Count);
                    games.Add((pn, PlayMatches(ids, p)));
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                MovementFeel.Use(0);
            }

            var ult = UltimateReference();
            var names = feel.Keys.ToList();
            sb.AppendLine("# Movement A/B: CLASSIC vs HALFWAY vs ULTIMATE");
            sb.AppendLine();
            sb.AppendLine($"Written by `Brawl Circuit > Movement A/B Report` (`Assets/BrawlCircuit/Editor/MovementReport.cs`) on {DateTime.Now:d MMM yyyy}.");
            sb.AppendLine("Every fighter on the roster measured in the sim on each GAME RULES MOVEMENT preset, then level 9 CPU matches on each.");
            sb.AppendLine("Ultimate's column: SmashWiki's cast averages through the same point-mass physics, distances x2.6 (our units).");
            sb.AppendLine("Frames are 60ths of a second.");
            sb.AppendLine();
            sb.AppendLine("## Cast averages");
            sb.AppendLine();
            sb.Append("| | "); foreach (var n in names) sb.Append(n).Append(" | "); sb.AppendLine("Ultimate (est.) |");
            sb.Append("|---|"); foreach (var _ in names) sb.Append("---|"); sb.AppendLine("---|");
            void Row(string label, Func<Feel, double> get, string fmt)
            {
                sb.Append("| ").Append(label).Append(" | ");
                foreach (var n in names) sb.Append(feel[n].Values.Average(get).ToString(fmt)).Append(" | ");
                sb.Append(get(ult).ToString(fmt)).AppendLine(" |");
            }
            Row("Distance in first 20 frames of a dash", f => f.d20, "0");
            Row("Distance in first 45 frames (dash into run)", f => f.d45, "0");
            Row("Frames for a run to stop", f => f.stopF, "0.0");
            Row("Distance a run slides to stop", f => f.stopD, "0");
            Row("Full hop: frames press to landing", f => f.fullF, "0.0");
            Row("Full hop: height", f => f.fullH, "0");
            Row("Jump pressed for 12 frames: height", f => f.quickH, "0");
            Row("Short hop: frames press to landing", f => f.shortF, "0.0");
            Row("Short hop: height", f => f.shortH, "0");
            Row("Air drift: frames to turn round", f => f.airTurn, "0.0");
            sb.AppendLine();
            sb.AppendLine("## CPU vs CPU (level 9, The Circuit, 3 stocks, same pairings on each preset)");
            sb.AppendLine();
            sb.AppendLine("| | Match length (s) | Hits per minute | Damage at KO (%) | Time in the air | Average speed (units/frame) | Finished |");
            sb.AppendLine("|---|---|---|---|---|---|---|");
            foreach (var (n, m) in games)
                sb.AppendLine($"| {n} | {m.seconds:0} | {m.hitsPerMin:0.0} | {m.koPercent:0} | {m.airShare:P0} | {m.speed:0.00} | {m.finished}/{MatchesPerPreset} |");
            sb.AppendLine();
            sb.AppendLine("## Per fighter (full hop frames / distance in 45 frames / air turn frames)");
            sb.AppendLine();
            sb.Append("| Fighter | "); foreach (var n in names) sb.Append(n).Append(" | "); sb.AppendLine();
            sb.Append("|---|"); foreach (var _ in names) sb.Append("---|"); sb.AppendLine();
            foreach (var id in ids)
            {
                sb.Append("| ").Append(GameData.Characters[id].name).Append(" | ");
                foreach (var n in names)
                {
                    var f = feel[n][id];
                    sb.Append($"{f.fullF:0} / {f.d45:0} / {f.airTurn:0}").Append(" | ");
                }
                sb.AppendLine();
            }

            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            string outPath = Path.Combine(root, "docs", "MOVEMENT_AB.md");
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log("Movement A/B report written to " + outPath);
        }

        static SimWorld Solo(string id, int preset)
        {
            var cfg = new WorldConfig { stageId = RunStage, seed = 1, stocks = 3, skipCountdown = true, movement = preset };
            cfg.players.Add(new PlayerConfig { charId = id });
            cfg.players.Add(new PlayerConfig { charId = id }); // (one fighter alone would end the match at once: a second stands far off)
            var w = SimWorld.Create(cfg);
            var o = w.fighters[1];
            o.x = o.prevX = 480;
            return w;
        }

        static void Step(SimWorld w, InputFrame i) => w.Step(new[] { i, InputFrame.Neutral });

        static Feel Measure(string id, int preset)
        {
            var r = new Feel();
            var stick = InputFrame.Make(1, 0);
            var back = InputFrame.Make(-1, 0);

            // ground: dash into run, then let go
            var w = Solo(id, preset);
            var f = w.fighters[0];
            f.x = f.prevX = -400; f.facing = 1;
            for (int k = 0; k < 20; k++) Step(w, InputFrame.Neutral);
            double x0 = f.x;
            for (int k = 0; k < 45; k++) { Step(w, stick); if (k == 19) r.d20 = f.x - x0; }
            r.d45 = f.x - x0;
            double xs = f.x;
            int stop = 0;
            for (; stop < 90; stop++) { Step(w, InputFrame.Neutral); if (Math.Abs(f.x - f.prevX) < 0.05) break; }
            r.stopF = stop; r.stopD = f.x - xs;

            // full hop / short hop
            (double frames, double height) Hop(int hold)
            {
                var hw = Solo(id, preset);
                var h = hw.fighters[0];
                h.x = h.prevX = 0;
                for (int k = 0; k < 20; k++) Step(hw, InputFrame.Neutral);
                double y0 = h.y, top = y0;
                bool left = false;
                int t = 0;
                for (; t < 240; t++)
                {
                    Step(hw, t < hold ? InputFrame.Make(0, 0, 0, 0, Btn.Jump) : InputFrame.Neutral);
                    top = Math.Max(top, h.y);
                    if (!h.grounded) left = true;
                    else if (left) break;
                }
                return (t + 1, top - y0);
            }
            (r.fullF, r.fullH) = Hop(240); // (Jump held to the top: a full hop)
            (r.shortF, r.shortH) = Hop(1);
            r.quickH = Hop(12).height; // (a 0.2 s press: CLASSIC cuts it short on release)

            // air drift turn-round: a full hop, drifting right, then the stick pushed left
            var aw = Solo(id, preset);
            var a = aw.fighters[0];
            a.x = a.prevX = 0;
            for (int k = 0; k < 20; k++) Step(aw, InputFrame.Neutral);
            for (int k = 0; k < 18; k++) Step(aw, InputFrame.Make(1, 0, 0, 0, Btn.Jump));
            int turn = 0;
            for (; turn < 60 && !a.grounded; turn++) { Step(aw, back); if (a.x - a.prevX < 0) break; }
            r.airTurn = turn + 1;
            return r;
        }

        static Matches PlayMatches(List<string> ids, int preset)
        {
            var m = new Matches();
            var rng = new System.Random(7);
            double frames = 0, hits = 0, koPct = 0, air = 0, samples = 0, speed = 0;
            for (int g = 0; g < MatchesPerPreset; g++)
            {
                string a = ids[rng.Next(ids.Count)], b = ids[rng.Next(ids.Count)];
                var cfg = new WorldConfig { stageId = MatchStage, seed = (uint)(100 + g), stocks = 3, skipCountdown = true, movement = preset };
                cfg.players.Add(new PlayerConfig { charId = a });
                cfg.players.Add(new PlayerConfig { charId = b });
                var w = SimWorld.Create(cfg);
                var cpus = new[] { new CpuController(0, 9, (uint)(11 + g)), new CpuController(1, 9, (uint)(31 + g)) };
                var inp = new InputFrame[2];
                int t = 0;
                for (; t < MatchCap && w.phase != "gameover"; t++)
                {
                    inp[0] = cpus[0].Think(w);
                    inp[1] = cpus[1].Think(w);
                    w.Step(inp);
                    foreach (var e in w.events)
                    {
                        if (e.type == "hit") hits++;
                        if (e.type == "ko" && e.port >= 0 && e.port < 2) { koPct += w.fighters[e.port].percent; m.kos++; }
                    }
                    foreach (var f in w.fighters)
                    {
                        if (f.stocks <= 0) continue;
                        samples++;
                        if (!f.grounded) air++;
                        speed += Math.Abs(f.x - f.prevX);
                    }
                }
                if (w.phase == "gameover") m.finished++;
                frames += t;
            }
            m.seconds = frames / 60 / MatchesPerPreset;
            m.hitsPerMin = hits / (frames / 3600);
            m.koPercent = m.kos > 0 ? koPct / m.kos : 0;
            m.airShare = samples > 0 ? air / samples : 0;
            m.speed = samples > 0 ? speed / samples : 0;
            return m;
        }

        // Ultimate's cast averages through simple point-mass physics, distances x2.6.
        static Feel UltimateReference()
        {
            const double dash = 1.932, run = 1.797, traction = 0.107, g = 0.103, fall = 1.592, full = 32.56, shortH = 15.76,
                air = 1.043, airAcc = 0.079;
            const int squat = 3, dashFrames = 15;
            var r = new Feel();
            double x = 0;
            for (int k = 0; k < 45; k++) { x += k < dashFrames ? dash : run; if (k == 19) r.d20 = x * Scale; }
            r.d45 = x * Scale;
            double v = run, d = 0; int s = 0;
            while (v > 0) { v = Math.Max(0, v - traction); d += v; s++; }
            r.stopF = s; r.stopD = d * Scale;
            double Air(double h)
            {
                double vy = Math.Sqrt(2 * g * h), y = 0; int t = 0;
                do { y += vy; vy = Math.Max(-fall, vy - g); t++; } while (y > 0);
                return t + squat;
            }
            r.fullF = Air(full); r.fullH = r.quickH = full * Scale;
            r.shortF = Air(shortH); r.shortH = shortH * Scale;
            r.airTurn = Math.Ceiling(air / airAcc) + 1;
            return r;
        }
    }
}
