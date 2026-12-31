// =============================================================================
// ModeChecks.cs - the Game Modes that play by themselves on top of a match (Sim/Modes): the first lesson can be finished with
// every fighter, step by step, by doing what it asks. Each returns null on success or a failure message (run with SimChecks).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class ModeChecks
    {
        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("first lesson: every fighter can finish it", LessonFinishes);
            yield return ("first lesson: a skipped step moves on, a fall doesn't end it", LessonSkips);
            yield return ("home-run: the bag stays in till a hard hit, then flies, stops and ends the match", HomeRunFlies);
            yield return ("arcade: every fighter's ladder is dealt right, at every difficulty", LadderDealt);
            yield return ("replay: a four player match with hazards comes back from its file the same to the end", ReplaySame);
            yield return ("replay: a damaged file is refused, not half played", ReplayDamaged);
            yield return ("story: every chapter names real fighters and stages, its words fit, and it can be played to an end", StoryPlays);
            yield return ("arcade: computers can play every stop to an end; the champion's health goes down", LadderPlays);
        }

        static Replay Recorded(out SimWorld w)
        {
            var cfg = new WorldConfig { stageId = "canopy", seed = 41, stocks = 2, hazards = true, surge = true, supers = true, launchRate = 1.1 };
            foreach (var id in new[] { "darwin", "duddud", "briggs", "kroakus" }) cfg.players.Add(new PlayerConfig { charId = id, ko = id == "briggs" ? "own" : "fire" });
            var r = new Replay { cfg = cfg, data = 7, when = 12345 };
            for (int i = 0; i < 4; i++) { r.tags.Add(i == 0 ? "ONE" : ""); r.controls.Add("cpu"); r.skins.Add(i); r.levels.Add(7); }
            w = SimWorld.Create(cfg);
            var cpus = new List<CpuController>();
            for (int i = 0; i < 4; i++) cpus.Add(new CpuController(i, 7, 5u + (uint)i));
            for (int t = 0; t < 60 * 90 && w.phase != "gameover"; t++)
            {
                var inputs = new InputFrame[4];
                for (int i = 0; i < 4; i++) inputs[i] = Replay.Rounded(cpus[i].Think(w));
                r.Add(inputs);
                w.Step(inputs);
                r.After(w);
            }
            r.end = WorldHash.Of(w);
            return r;
        }

        static string ReplaySame()
        {
            var r = Recorded(out _);
            var file = r.Bytes();
            var b = Replay.Read(file);
            if (b == null) return "its own file isn't read";
            if (b.ticks.Count != r.ticks.Count || b.kos.Count != r.kos.Count || b.tags[0] != "ONE" || b.skins[3] != 3 || b.when != r.when || b.cfg.players[2].ko != "own") return "something was lost in the file";
            if (r.kos.Count == 0) return "no knockout in the whole match";
            var w = SimWorld.Create(b.cfg);
            foreach (var i in b.ticks) w.Step(i);
            if (WorldHash.Of(w) != r.end) return "it ended differently";
            var head = Replay.Read(file, true);
            if (head == null || head.Length != r.ticks.Count || head.ticks.Count != 0) return "the list's short reading is wrong";
            return file.Length > 200000 ? "the file is " + file.Length + " bytes" : null;
        }

        static string ReplayDamaged()
        {
            var file = Recorded(out _).Bytes();
            var cut = new byte[file.Length / 2];
            Array.Copy(file, cut, cut.Length);
            if (Replay.Read(cut) != null) return "half a file was read";
            file[0] = (byte)'X';
            return Replay.Read(file) != null || Replay.Read(new byte[2]) != null ? "something that isn't a replay was read" : null;
        }

        static SimWorld Start(ModeRun run, string you, string foe)
        {
            var cfg = new WorldConfig { stageId = "proving", seed = 3, stocks = 3, skipCountdown = true };
            cfg.players.Add(new PlayerConfig { charId = you });
            cfg.players.Add(new PlayerConfig { charId = foe });
            run.Setup(cfg);
            var w = SimWorld.Create(cfg);
            run.Begin(w);
            return w;
        }

        // Someone new doing what each step says: walk up to the dummy, then the step's own buttons now and then.
        static InputFrame Pupil(FirstLesson l, SimWorld w)
        {
            var i = InputFrame.Neutral;
            var you = w.fighters[0];
            var foe = w.fighters[1];
            double gap = foe.x - you.x;
            int beat = w.frame % 40;
            bool near = Math.Abs(gap) < 14 && Math.Abs(foe.y - you.y) < 20, tap = beat < 3;
            void Go()
            {
                // (a platform between them: down through it, or up onto it)
                if (you.grounded && you.y > foe.y + 12 && Math.Abs(gap) < 30) { if (beat < 4) i.ly = -1; return; }
                if (you.y < foe.y - 12 && Math.Abs(gap) < 30) { if (beat < 10 || beat >= 20 && beat < 30) i.buttons |= Btn.Jump; if (!you.grounded) i.lx = Math.Sign(gap) * 0.45; return; }
                if (!near) i.lx = Math.Sign(gap) * 0.45; else if (Math.Sign(gap) != you.facing && beat == 20) i.lx = Math.Sign(gap) * 0.4;
            }
            switch (l.Step)
            {
                case "move": i.lx = w.frame % 80 < 40 ? 1 : -1; break;
                case "jump": if (beat < 3 || beat >= 15 && beat < 18) i.buttons |= Btn.Jump; break;
                case "attack": Go(); if (near && tap) i.buttons |= Btn.Attack; break;
                case "smash": case "ko": Go(); if (near && tap) i.cx = Math.Sign(gap); break;
                case "special": if (tap) i.buttons |= Btn.Special; break;
                case "shield": i.buttons |= Btn.Shield; break;
                case "dodge": i.buttons |= Btn.Shield; if (beat > 10 && beat < 14) i.lx = -1; break;
                case "grab": Go(); if (near && tap) i.buttons |= Btn.Grab; if (you.state == FState.GRAB_HOLD) i.lx = beat > 20 ? you.facing : 0; break;
                case "recover":
                    i.lx = -Math.Sign(you.x);
                    if (!you.grounded && beat < 3) i.buttons |= Btn.Jump;
                    if (!you.grounded && beat >= 25 && beat < 28) { i.ly = 1; i.buttons |= Btn.Special; }
                    break;
                case "super": Go(); if (tap) i.buttons |= Btn.Super; break;
            }
            return i;
        }

        static string LessonFinishes()
        {
            var bad = new List<string>();
            foreach (var id in GameData.CharacterOrder)
            {
                var l = new FirstLesson();
                var w = Start(l, id, id == "darwin" ? "kaiser" : "darwin");
                var inp = new InputFrame[2];
                int at = 0, since = 0;
                while (!l.Over && since < 60 * 60)
                {
                    inp[0] = Pupil(l, w);
                    inp[1] = InputFrame.Neutral;
                    w.Step(inp);
                    l.OnTick(w);
                    if (l.step != at) { at = l.step; since = 0; } else since++;
                }
                if (!l.Over) bad.Add(id + " is stuck on " + l.Step + " (" + l.count + " of " + l.Need + ", " + w.fighters[0].state + ")");
            }
            return bad.Count == 0 ? null : string.Join("; ", bad);
        }

        static SimWorld Play(ModeRun run, IList<RunSeat> seats, string stage, uint seed, int youLevel, int limit, bool drive = true)
        {
            var cfg = new WorldConfig { stageId = stage, seed = seed, stocks = 3, skipCountdown = true };
            foreach (var s in seats) cfg.players.Add(new PlayerConfig { charId = s.charId });
            run.Setup(cfg);
            var w = SimWorld.Create(cfg);
            run.Begin(w);
            var cpus = new List<CpuController>();
            for (int i = 0; i < seats.Count; i++) cpus.Add(new CpuController(i, seats[i].you ? youLevel : seats[i].level, seed + (uint)i * 17));
            var inp = new InputFrame[seats.Count];
            while (w.phase == "playing" && w.frame < limit)
            {
                for (int i = 0; i < inp.Length; i++) inp[i] = cpus[i].Think(w);
                if (!drive) inp[0] = InputFrame.Neutral;
                run.Inputs(w, inp);
                w.Step(inp);
                run.OnTick(w);
            }
            return w;
        }

        static string HomeRunFlies()
        {
            var bad = new List<string>();
            var far = new List<string>();
            foreach (var id in GameData.CharacterOrder)
            {
                var h = new HomeRun();
                var seats = new[] { new RunSeat { charId = id, you = true }, new RunSeat { charId = HomeRun.Bag, level = 0 } };
                var w = Play(h, seats, HomeRun.StageId, 5, 9, 60 * 60);
                far.Add(id + " " + h.Metres);
                if (w.phase == "playing") bad.Add(id + "'s run never ends (" + h.phase + ")");
                if (w.fighters[1].stats.damageTaken < 20) bad.Add(id + " barely hit the bag");
                var idle = new HomeRun();
                w = Play(idle, seats, HomeRun.StageId, 5, 9, 60 * 60, false);
                if (w.phase == "playing") bad.Add(id + ": a run with nobody playing never ends");
                if (idle.Metres > 0) bad.Add(id + ": the bag flew by itself");
            }
            Console.WriteLine("  home-run, level 9: " + string.Join(", ", far));
            // a big hit, by hand: how far it goes, and that a bigger one goes further
            double last = 0;
            foreach (var dmg in new[] { 60, 120, 180 })
            {
                var h = new HomeRun();
                var w = Start(h, "darwin", HomeRun.Bag);
                var inp = new InputFrame[2];
                w.fighters[1].percent = dmg;
                w.fighters[1].x = 40;
                Combat.StartLaunch(w, w.fighters[1], 0, new PendingLaunch { kb = 60 + dmg, angle = 40 }, 6);
                while (w.phase == "playing" && w.frame < 3600) { h.Inputs(w, inp); w.Step(inp); h.OnTick(w); }
                Console.WriteLine("  home-run, kb " + (60 + dmg) + ": " + h.Metres + " m, " + w.frame + " ticks");
                if (h.Metres < last) bad.Add("a harder hit went less far");
                last = h.Metres;
            }
            return bad.Count == 0 ? null : string.Join("; ", bad);
        }

        static readonly string[] Places = { "proving", "arena_v2", "canopy", "nightshift", "redrock", "moonreed", "aurora", "tidebreak" };

        static string LadderDealt()
        {
            foreach (var id in GameData.CharacterOrder)
                for (int d = 0; d < 3; d++)
                {
                    var r = new ArcadeRun(id, 0, d, 7, GameData.CharacterOrder, Places);
                    if (r.stops.Count != 7) return id + ": " + r.stops.Count + " stops";
                    foreach (var s in r.stops)
                    {
                        if (GameData.Stage(s.stage) == null) return "no stage " + s.stage;
                        foreach (var o in s.seats) if (!o.you && o.charId == id) return id + " meets themselves (" + s.kind + ")";
                        foreach (var o in s.seats) if (GameData.Character(o.charId) == null) return "nobody called " + o.charId;
                    }
                }
            return null;
        }

        static string LadderPlays()
        {
            var bad = new List<string>();
            foreach (var (id, d) in new[] { ("darwin", 0), ("echo", 2), ("kaiser", 1) })
            {
                var r = new ArcadeRun(id, 0, d, 3, GameData.CharacterOrder, Places);
                var line = "";
                for (int guard = 0; guard < 30; guard++)
                {
                    var w = Play(r, r.Now.seats, r.Now.stage, (uint)(9 + guard), 9, 60 * 60 * 8);
                    if (w.phase == "playing") { bad.Add(id + ": " + r.Now.kind + " never ends"); break; }
                    r.Ended(w);
                    line += " " + r.Now.kind + (r.won ? "+" : "-") + (w.playedTicks / 60) + "s";
                    if (r.Now.kind == "boss")
                    {
                        var b = w.fighters[1];
                        if (b.hpMax <= 0 || r.won && b.hp > 0) bad.Add(id + ": the champion went out with health left (" + b.hp + ")");
                        if (b.percent != SimWorld.BossPercent) bad.Add(id + ": the champion has a percent");
                    }
                    if (r.Finished) break;
                    if (r.won) r.Climb(); else { r.Again(); if (r.tries > 12) break; }
                }
                Console.WriteLine("  arcade, " + id + " " + ArcadeRun.Levels[d] + ":" + line + ", score " + r.score);
            }
            return bad.Count == 0 ? null : string.Join("; ", bad);
        }

        static string StoryPlays()
        {
            var bad = new List<string>();
            if (Story.Chapters.Count < 10) return "only " + Story.Chapters.Count + " chapters were read";
            for (int i = 0; i < Story.Chapters.Count; i++)
            {
                var c = Story.Chapters[i];
                if (!GameData.StageOrder.Contains(c.stage)) bad.Add(c.id + ": no stage " + c.stage);
                foreach (var s in c.seats) if (!GameData.CharacterOrder.Contains(s.charId)) bad.Add(c.id + ": nobody called " + s.charId);
                foreach (var l in c.before) if (!GameData.CharacterOrder.Contains(l.who) || l.words.Length > 150) bad.Add(c.id + ": " + l.who + ", " + l.words.Length + " letters");
                foreach (var l in c.after) if (!GameData.CharacterOrder.Contains(l.who) || l.words.Length > 150) bad.Add(c.id + ": " + l.who + ", " + l.words.Length + " letters");
                if (c.before.Count == 0 || c.after.Count == 0 || !c.seats.Exists(s => s.team == 1)) bad.Add(c.id + ": something's missing");
                if (bad.Count > 0) continue;
                string line = "";
                for (int d = 0; d < 3; d++)
                {
                    var r = new StoryRun(i, d);
                    var w = Play(r, r.seats, c.stage, (uint)(20 + i), 7, 60 * 60 * 8);
                    if (w.phase == "playing") { bad.Add(c.id + ": never ends"); break; }
                    r.Ended(w);
                    line += " " + ArcadeRun.Levels[d].ToLowerInvariant() + (r.won ? " won " : " lost ") + w.playedTicks / 60 + "s";
                    if (c.Boss && r.won && w.fighters[w.fighters.Count - 1].hp > 0) bad.Add(c.id + ": the boss went out with health left");
                }
                Console.WriteLine("  story " + (i + 1) + " " + c.name + ":" + line);
            }
            return bad.Count == 0 ? null : string.Join("; ", bad);
        }

        static string LessonSkips()
        {
            var l = new FirstLesson();
            var w = Start(l, "darwin", "kaiser");
            var inp = new InputFrame[2];
            void Steps(int n) { for (int k = 0; k < n; k++) { inp[0] = inp[1] = InputFrame.Neutral; w.Step(inp); l.OnTick(w); } }
            Steps(30);
            if (l.step != 0) return "it moved on with nobody doing anything";
            while (l.Step != "recover" && !l.Over) l.Skip(w);
            Steps(600); // (falls every time: put back out there each time)
            if (l.Step != "recover") return "falling finished the recovery step";
            if (w.phase != "playing") return "a fall ended the match";
            while (!l.Over) l.Skip(w);
            Steps(10);
            return null;
        }
    }
}
