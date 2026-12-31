// =============================================================================
// OnlineChecks.cs - online play's logic (Sim/Net; no Unity: runs in SimTests too). The sim's own Sin / Cos / Atan2 / Exp
// against System.Math; the room codes; the packets read back as written; a world's copy playing on exactly as the world does;
// and whole matches between two and four machines and a server, over a pretend network that loses, delays and shuffles packets:
// every machine's match must be the one the same inputs make on one machine. Then the ladder, the rooms, walking out, and
// one short match over real sockets.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.Tests
{
    public static class OnlineChecks
    {
        public static IEnumerable<(string, Func<string>)> All()
        {
            yield return ("online.trig: the sim's Sin / Cos / Atan2 / Exp within an ulp of System.Math", Trig);
            yield return ("online.codes: a fighter's name (5 letters at most) and 2 digits, typed in any case", Codes);
            yield return ("online.wire: setups, picks and inputs read back exactly as written", Wire);
            yield return ("online.copy: a world's copy plays on exactly as the world does, for every fighter", CopyPlaysOn);
            yield return ("online.match: four machines over a bad network play the very same match", SameMatch);
            yield return ("online.squads: three fighters each, one after another", SquadMatch);
            yield return ("online.leave: someone who walks out of a ranked match is out of it everywhere, and it counts", WalksOut);
            yield return ("online.rooms: codes, teams, being ready, a wrong version, a full room", RoomsWork);
            yield return ("online.apart: a match pushed out of step is noticed", CatchesApart);
            yield return ("online.sockets: a match over real sockets on this machine", RealSockets);
            yield return ("online.quick: going back ten ticks with four fighters fits in a frame", RewindIsQuick);
        }

        // --- the maths --------------------------------------------------------------------------------------------------
        static long Ulps(double a, double b)
        {
            if (a == b) return 0;
            if (double.IsNaN(a) || double.IsNaN(b)) return double.IsNaN(a) && double.IsNaN(b) ? 0 : long.MaxValue;
            long ia = BitConverter.DoubleToInt64Bits(a), ib = BitConverter.DoubleToInt64Bits(b);
            if ((ia < 0) != (ib < 0)) return Math.Abs(a - b) < 1e-300 ? 0 : long.MaxValue;
            return Math.Abs(ia - ib);
        }

        static string Trig()
        {
            var rng = new Random(7);
            string Worst(string name, Func<double, double> ours, Func<double, double> theirs, Func<double> arg)
            {
                for (int i = 0; i < 200000; i++)
                {
                    double x = arg();
                    long u = Ulps(ours(x), theirs(x));
                    if (u > 1) return $"{name}({x:R}) = {ours(x):R}, System.Math says {theirs(x):R} ({u} ulps)";
                }
                return null;
            }
            double Wide() => (rng.NextDouble() * 2 - 1) * Math.Pow(10, rng.Next(-8, 4));
            string e = Worst("Sin", SimMath.Sin, Math.Sin, Wide) ?? Worst("Cos", SimMath.Cos, Math.Cos, Wide)
                       ?? Worst("Sin", SimMath.Sin, Math.Sin, () => (rng.NextDouble() * 2 - 1) * 720 * SimMath.Deg2Rad)
                       ?? Worst("Exp", SimMath.Exp, Math.Exp, () => (rng.NextDouble() * 2 - 1) * 40)
                       ?? Worst("Exp", SimMath.Exp, Math.Exp, () => (rng.NextDouble() * 2 - 1) * 1e-6);
            if (e != null) return e;
            for (int i = 0; i < 200000; i++)
            {
                double y = Wide(), x = Wide();
                if (i % 7 == 0) x = 0;
                if (i % 11 == 0) y = 0;
                long u = Ulps(SimMath.Atan2(y, x), Math.Atan2(y, x));
                if (u > 1) return $"Atan2({y:R}, {x:R}) = {SimMath.Atan2(y, x):R}, System.Math says {Math.Atan2(y, x):R}";
            }
            // the edges
            if (SimMath.Sin(0) != 0 || SimMath.Cos(0) != 1 || SimMath.Exp(0) != 1) return "sin 0 / cos 0 / exp 0 wrong";
            if (!double.IsNaN(SimMath.Sin(double.PositiveInfinity)) || !double.IsNaN(SimMath.Cos(double.NaN))) return "sin / cos of inf / NaN should be NaN";
            if (SimMath.Exp(1000) != double.PositiveInfinity || SimMath.Exp(-1000) != 0) return "exp should overflow to inf / underflow to 0";
            if (SimMath.Atan2(0, -1) != Math.PI || SimMath.Atan2(1, 0) != Math.PI / 2 || SimMath.Atan2(-1, 0) != -Math.PI / 2) return "atan2's axes wrong";
            if (Math.Abs(SimMath.SinDeg(90) - 1) > 1e-15 || Math.Abs(SimMath.CosDeg(180) + 1) > 1e-15) return "SinDeg / CosDeg wrong";
            return null;
        }

        // --- session codes ----------------------------------------------------------------------------------------------
        static readonly Dictionary<string, string> NoNames = new Dictionary<string, string>();

        static string Codes()
        {
            var rng = new Random(3);
            foreach (var id in GameData.CharacterOrder)
            {
                string n = SessionCode.NameFor(id, NoNames);
                if (n.Length < 1 || n.Length > SessionCode.MaxName) return id + " gives the name part \"" + n + "\"";
                for (int k = 0; k < 20; k++)
                {
                    string c = SessionCode.Make(new[] { id }, NoNames, rng);
                    if (!SessionCode.IsValid(c) || c.Length > 7) return id + " gives the code " + c;
                }
            }
            if (SessionCode.NameFor("vanta", NoNames) != "VANTA" || SessionCode.NameFor("sable", NoNames) != "SABLE") return "VANTA / SABLE expected";
            if (SessionCode.NameFor("skeletonwarrior", NoNames) != "SKELE") return "a long id should be cut to five letters";
            if (SessionCode.NameFor("skeletonwarrior", new Dictionary<string, string> { ["skeletonwarrior"] = "Bones" }) != "BONES") return "codeNames should win";
            if (SessionCode.NameFor("ben10", NoNames) != "BEN") return "digits in an id stay out of the name part";
            if (SessionCode.Normalize(" peter-34 ") != "PETER34") return "Normalize: " + SessionCode.Normalize(" peter-34 ");
            foreach (var bad in new[] { "", "34", "PETER345", "PETERS34", "34PETER", "PET3R34", "PETER3" })
                if (SessionCode.IsValid(bad)) return "\"" + bad + "\" should not be a code";
            foreach (var good in new[] { "PETER34", "PO07", "MMS99", "A00" })
                if (!SessionCode.IsValid(good)) return "\"" + good + "\" should be a code";
            return null;
        }

        // --- packets ----------------------------------------------------------------------------------------------------
        static string Wire()
        {
            var s = new NetSetup { match = 513, delay = 5, seed = 0xdeadbeef, stageId = "arena_v2", layout = "trio", battlefield = true, platforms = true, stocks = 4,
                                   timeBattle = true, timeLimit = 180, surge = true, surgeRate = 1.5, launchRate = 0.8, items = 2 };
            s.players.Add(new NetSetup.Player { name = "ANN", charId = "darwin", squad = "darwin,echo,briggs", skins = "3,0,1", kos = "own,fire,ice", tapJump = true, team = 1 });
            s.players.Add(new NetSetup.Player { name = "BO", charId = "kaiser", skins = "2", cStickTilt = true });
            var w = new NetWriter();
            s.Write(w);
            var r = new NetReader(w.ToArray(), w.Length, 0);
            var b = NetSetup.Read(ref r);
            var w2 = new NetWriter();
            b.Write(w2);
            if (!r.ok || Convert.ToBase64String(w.ToArray()) != Convert.ToBase64String(w2.ToArray()) || b.players[0].team != 1 || b.players[1].team != -1 || b.surgeRate != 1.5 || b.ToConfig().players[0].ko != "own,fire,ice")
                return "NetSetup didn't come back the same";
            var p = new NetPick { fighters = "darwin,echo,briggs", skins = "0,2,1", kos = "own,fire,ice", tapJump = true, ready = true, stage = "arena_v2:trio", rules = "3 STOCKS" };
            w = new NetWriter();
            p.Write(w);
            r = new NetReader(w.ToArray(), w.Length, 0);
            var q = NetPick.Read(ref r);
            if (!r.ok || q.fighters != p.fighters || q.skins != p.skins || q.kos != p.kos || !q.tapJump || q.cStickTilt || !q.ready || q.stage != p.stage || q.rules != p.rules)
                return "NetPick didn't come back the same";
            if (Net.Name("<b>me</b>").IndexOf('<') >= 0) return "a name should lose its markup";
            // every stick position the game makes (InputFrame.Quantize's hundredths) and every button comes back bit for bit
            for (int k = -100; k <= 100; k++)
            {
                var f = InputFrame.Make(k / 100.0, -k / 100.0, k / 100.0, k / 200.0, (k + 100) & 0xff);
                var g = NetInput.RoundTrip(f);
                if (!g.Equals(f) || BitConverter.DoubleToInt64Bits(g.lx) != BitConverter.DoubleToInt64Bits(f.lx))
                    return "input " + f + " came back as " + g;
            }
            // a cut-off packet is no packet
            var cut = new NetReader(w.ToArray(), 5, 0);
            NetPick.Read(ref cut);
            if (cut.ok) return "a short packet should read as broken";
            return null;
        }

        // --- machines and a server ---------------------------------------------------------------------------------------
        sealed class Ladder : ILadder
        {
            public readonly Dictionary<string, LadderEntry> all = new Dictionary<string, LadderEntry>();
            public LadderEntry Get(string id) => all.TryGetValue(id, out var e) ? e : all[id] = new LadderEntry { id = id };
            public void Put(LadderEntry e) => all[e.id] = e;
            public List<LadderEntry> Top(int mode, int season, int n) => new List<LadderEntry>(all.Values);
        }

        // One player's machine: a client, its match, and what it presses.
        sealed class Machine
        {
            public NetClient net;
            public int pressed, shownKos, hits;
            public bool cut, frozen;          // its packets stop getting through; the whole machine hangs
            public readonly Dictionary<int, ulong> digests = new Dictionary<int, ulong>();
            public int nudgeAt = -1, stopAt = int.MaxValue;
            public SimWorld last;
        }

        // A pretend network: each packet arrives after `lagMin..lagMax` seconds, or not at all (`loss`), in any order.
        sealed class Table
        {
            public readonly GameServer server;
            public readonly Ladder ladder = new Ladder();
            public readonly List<Machine> all = new List<Machine>();
            public double now = 1;
            readonly Random rng;
            readonly double loss, lagMin, lagMax;
            readonly List<(double at, int to, int from, byte[] data)> flying = new List<(double, int, int, byte[])>(); // (to -1: the server)

            public Table(int machines, int seed, double loss, double lagMin, double lagMax)
            {
                rng = new Random(seed);
                (this.loss, this.lagMin, this.lagMax) = (loss, lagMin, lagMax);
                server = new GameServer(ladder, "TEST", seed);
                for (int i = 0; i < machines; i++) all.Add(new Machine { net = new NetClient("a secret of its own, number " + i) { name = "P" + i, data = 77 } });
            }

            void Fly(int from, int to, byte[] data)
            {
                if (rng.NextDouble() >= loss) flying.Add((now + lagMin + rng.NextDouble() * (lagMax - lagMin), to, from, data));
            }

            public void Run(double seconds, Func<bool> until = null)
            {
                for (double end = now + seconds; now < end; now += 1 / 60.0)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        var m = all[i];
                        if (m.frozen) continue;
                        Frame(i, m);
                        foreach (var d in m.net.outbox) if (!m.cut) Fly(i, -1, d);
                        m.net.outbox.Clear();
                    }
                    for (int part = 0; part < 4; part++) // (the server looks more often than a game draws)
                    {
                        double t = now + part / 240.0;
                        for (int i = flying.Count - 1; i >= 0; i--)
                            if (flying[i].at <= t)
                            {
                                var (_, to, from, data) = flying[i];
                                flying.RemoveAt(i);
                                if (to < 0) server.Receive("m" + from, data, data.Length, t);
                                else if (!all[to].cut && !all[to].frozen) all[to].net.Receive(data, data.Length, t);
                            }
                        server.Tick(t);
                        foreach (var (to, data) in server.outbox) Fly(-1, int.Parse(((string)to).Substring(1)), data);
                        server.outbox.Clear();
                    }
                    if (until != null && until()) return;
                }
            }

            void Frame(int i, Machine m)
            {
                var c = m.net;
                c.Tick(now);
                if (c.setup != null && c.play == null) { m.pressed = 0; m.shownKos = m.hits = 0; m.digests.Clear(); c.Begin(SimWorld.Create(c.setup.ToConfig())); }
                if (c.play == null || !c.go) return;
                if (c.play.CanPlay)
                {
                    if (m.nudgeAt == c.play.tick) c.play.world.fighters[0].percent += 1;
                    c.PlayTick(m.pressed < m.stopAt ? Gen(c.me, m.pressed) : InputFrame.Neutral, now);
                    m.pressed++;
                    foreach (var e in c.play.events) if (e.type == "ko") m.shownKos++; else if (e.type == "hit") m.hits++;
                    if (c.play.digestTick >= 0) m.digests[c.play.digestTick] = c.play.digest;
                    m.last = c.play.world;
                }
                else c.SendInputs(now);
            }

            // Everybody in one room, ready, and the match started by whoever is in charge.
            public string Seat(NetMode mode, NetSetup s, Func<int, string> brings = null)
            {
                all[0].net.Create(mode, true);
                Run(8, () => all[0].net.where == NetClient.Where.Room);
                if (all[0].net.where != NetClient.Where.Room) return "no room was made (" + all[0].net.where + " " + all[0].net.error + all[0].net.refused + ")";
                for (int i = 1; i < all.Count; i++) all[i].net.Join(all[0].net.code.ToLowerInvariant());
                Run(8, () => all.TrueForAll(m => m.net.where == NetClient.Where.Room));
                if (!all.TrueForAll(m => m.net.where == NetClient.Where.Room)) return "not everybody got into the room";
                foreach (var m in all) m.net.mine.ready = true;
                Run(3, () => all[0].net.seats.TrueForAll(x => x.pick.ready));
                all[0].net.Start(s);
                Run(6, () => all.TrueForAll(m => m.net.play != null));
                return all.TrueForAll(m => m.net.play != null) ? null : "the match didn't start for everybody (" + all[0].net.error + ")";
            }
        }

        static readonly string[] Cast = { "darwin", "kaiser", "echo", "duddud", "kroakus", "grudge", "briggs", "finn" };

        static NetSetup TestSetup(int players, string[] squads = null)
        {
            var s = new NetSetup { seed = 12345, stageId = "arena_v2", stocks = 3, surge = true, supers = true, items = squads == null ? 2 : 0 };
            for (int i = 0; i < players; i++)
                s.players.Add(new NetSetup.Player { charId = squads == null ? Cast[i] : squads[i].Split(',')[0], squad = squads == null ? "" : squads[i] });
            return s;
        }

        // Port p's k-th input: sticks and buttons that change every few ticks (always the same for the same p, k).
        static InputFrame Gen(int p, int k)
        {
            int slot = k / 7;
            uint h = (uint)(slot * 2654435761u) ^ (uint)(p * 40503 + 17);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            double lx = ((int)(h % 201) - 100) / 100.0, ly = ((int)((h >> 8) % 201) - 100) / 100.0;
            int buttons = (int)((h >> 16) & (Btn.Attack | Btn.Special | Btn.Jump | Btn.Shield | Btn.Grab));
            if ((h >> 24) % 3 != 0) buttons = 0; // (mostly moving, now and then pressing)
            return InputFrame.Make(lx, ly, 0, 0, buttons);
        }

        // The same match on one machine: tick t plays each port's (t - delay)th input (nothing before `delay`).
        static SimWorld Offline(NetSetup s, int ticks, out int kos, out int hits)
        {
            var w = SimWorld.Create(s.ToConfig());
            kos = hits = 0;
            for (int t = 0; t < ticks; t++)
            {
                var a = new InputFrame[s.players.Count];
                for (int p = 0; p < a.Length; p++) a[p] = t < s.delay ? InputFrame.Neutral : NetInput.RoundTrip(Gen(p, t - s.delay));
                w.Step(a);
                foreach (var e in w.events) if (e.type == "ko") kos++; else if (e.type == "hit") hits++;
            }
            return w;
        }

        static string CopyPlaysOn()
        {
            for (int k = 0; k < Cast.Length; k++)
            {
                var cfg = new WorldConfig { stageId = "arena_v2", seed = 5u + (uint)k, stocks = 9, surge = true, supers = true, items = 2, hazards = true, skipCountdown = true };
                for (int i = 0; i < 4; i++) cfg.players.Add(new PlayerConfig { charId = Cast[(k + i) % Cast.Length] });
                var w = SimWorld.Create(cfg);
                var cpu = new CpuController[4];
                for (int i = 0; i < 4; i++) cpu[i] = new CpuController(i, 9, 31u * (uint)i + (uint)k);
                SimWorld copy = null;
                var kept = new List<InputFrame[]>();
                for (int t = 0; t < 2400; t++)
                {
                    if (t % 40 == 0)
                    {
                        if (copy != null)
                        {
                            foreach (var a in kept) copy.Step(a);
                            if (WorldHash.Of(copy) != WorldHash.Of(w)) return Cast[k] + "'s match, tick " + t + ": the copy went another way: " + WorldHash.FirstDifference(w, copy);
                        }
                        copy = w.Clone();
                        kept.Clear();
                    }
                    if (w.phase == "gameover") break;
                    var inp = new InputFrame[4];
                    for (int i = 0; i < 4; i++) inp[i] = NetInput.RoundTrip(cpu[i].Think(w));
                    kept.Add(inp);
                    w.Step(inp);
                }
            }
            return null;
        }

        static string SameMatch()
        {
            const int ticks = 2400;
            var t = new Table(4, 11, 0.12, 0.015, 0.075);
            var err = t.Seat(NetMode.Teams, TestSetup(4));
            if (err != null) return err;
            var s = t.all[0].net.setup;
            t.Run(90, () => t.all.TrueForAll(m => m.digests.ContainsKey(ticks)));
            var off = Offline(s, ticks, out int kos, out int hits);
            ulong right = Rollback.Digest(off);
            for (int i = 0; i < 4; i++)
            {
                var m = t.all[i];
                if (!m.digests.TryGetValue(ticks, out ulong d)) return "machine " + i + " only got to tick " + (m.net.play?.tick ?? -1) + " (" + m.net.where + ")";
                if (d != right) return "machine " + i + "'s match isn't the one the same inputs make on one machine";
                if (m.net.apart) return "told that the match had come apart when it hadn't";
            }
            if (hits < 5) return "hardly a hit landed (" + hits + "): this proves nothing";
            var p = t.all[0].net.play;
            if (p.rewinds < 50) return "it hardly ever went back (" + p.rewinds + "): the network wasn't bad enough to prove anything";
            // what was shown: every knockout once, and the hits, give or take the last moments
            for (int i = 0; i < 4; i++) if (Math.Abs(t.all[i].hits - hits) > hits * 0.15 + 3) return "machine " + i + " showed " + t.all[i].hits + " hits, " + hits + " landed";
            for (int i = 1; i < 4; i++) if (Math.Abs(t.all[i].net.play.tick - p.tick) > 8) return "machines " + p.tick + " and " + t.all[i].net.play.tick + " ticks in: they've drifted apart";
            if (s.players[0].team != 0 || s.players[1].team != 0 && s.players[2].team != 0 && s.players[3].team != 0) return "teams wrong";
            return null;
        }

        static string SquadMatch()
        {
            var t = new Table(2, 5, 0.05, 0.01, 0.03);
            var err = t.Seat(NetMode.Squads, TestSetup(2, new[] { "darwin,echo,briggs", "kaiser,duddud,grudge" }));
            if (err != null) return err;
            var w = SimWorld.Create(t.all[0].net.setup.ToConfig());
            if (w.fighters[0].stocks != 3) return "three fighters should be three stocks, not " + w.fighters[0].stocks;
            var seen = new List<string> { w.fighters[0].charId };
            for (int i = 0; i < 6000 && w.phase != "gameover"; i++)
            {
                if (i % 900 == 899) { w.fighters[0].y = -9999; w.fighters[0].grounded = false; } // (off the bottom)
                w.Step(new InputFrame[2]);
                if (w.fighters[0].IsActive && w.fighters[0].charId != seen[seen.Count - 1]) seen.Add(w.fighters[0].charId);
            }
            if (string.Join(",", seen) != "darwin,echo,briggs") return "they came in as " + string.Join(",", seen);
            if (w.phase != "gameover" || w.winner != 1) return "with all three down the match should be the other's";
            t.Run(20, () => t.all.TrueForAll(m => m.digests.ContainsKey(600)));
            if (!t.all[0].digests.TryGetValue(600, out var a) || !t.all[1].digests.TryGetValue(600, out var b) || a != b) return "the two machines' squads differ";
            return null;
        }

        static string WalksOut()
        {
            var t = new Table(2, 8, 0.05, 0.01, 0.04);
            t.Run(4, () => t.all.TrueForAll(m => m.net.where == NetClient.Where.Idle));
            foreach (var m in t.all) m.net.Search(NetMode.Solo, true);
            t.Run(8, () => t.all.TrueForAll(m => m.net.where == NetClient.Where.Room));
            if (!t.all[0].net.quick || !t.all[0].net.ranked) return "two in the same search should be in a room together (" + t.all[0].net.where + " " + t.all[0].net.error + ")";
            foreach (var m in t.all) m.net.mine.ready = true;
            t.Run(2);
            var boss = t.all.Find(m => m.net.Hosting);
            boss.net.Start(TestSetup(2));
            t.Run(6, () => t.all.TrueForAll(m => m.net.play != null && m.net.play.tick > 300));
            if (t.all[0].net.play == null || t.all[0].net.setup.items != 0) return "a ranked match has no items";
            var quits = t.all[1];
            var stays = t.all[0];
            quits.cut = true; // (the cable is out)
            int seat = stays.net.me;
            t.Run(25, () => stays.net.play != null && stays.net.play.Over);
            if (stays.net.play == null || !stays.net.play.Over) return "the one who stayed should have won by now (" + stays.net.where + ", tick " + stays.net.play?.tick + ", certain " + stays.net.play?.Certain + ", gone " + string.Join("/", stays.net.play?.goneAt ?? new int[0]) + ", " + stays.net.play?.world.phase + ", stocks " + stays.net.play?.world.fighters[1 - seat].stocks + " " + stays.net.play?.world.fighters[1 - seat].state + ")";
            var w = stays.net.play.world;
            if (w.winner != seat) return "the winner is " + w.winner + ", not the one who stayed (" + seat + ")";
            stays.net.Result(w.winner);
            t.Run(6, () => stays.net.change != 0);
            if (stays.net.change <= 0 || stays.net.rating[0] <= 1000 || stays.net.wins[0] != 1) return "the win should count (" + stays.net.change + ", " + stays.net.rating[0] + ")";
            int low = int.MaxValue;
            foreach (var e in t.ladder.all.Values) low = Math.Min(low, e.rating[0]);
            if (low >= 1000) return "walking out should cost something";
            stays.net.AskTop(NetMode.Solo);
            t.Run(3, () => stays.net.top.Count > 0);
            if (stays.net.top.Count != 2 || !stays.net.top.Exists(x => x.me)) return "the ladder's top should have both";
            // a season later everyone is half way back to the middle
            int was = stays.net.rating[0];
            t.server.utc = () => DateTime.UtcNow.AddMonths(4);
            t.Run(2);
            if (stays.net.rating[0] != 1000 + (was - 1000) / 2 || stays.net.last[0] != was) return "a new season: " + was + " became " + stays.net.rating[0];
            return null;
        }

        static string RoomsWork()
        {
            var t = new Table(4, 3, 0.1, 0.01, 0.03);
            t.all[3].net.data = 78; // (other numbers: another version of the game)
            t.all[0].net.Create(NetMode.Solo, true);
            t.Run(4, () => t.all[0].net.where == NetClient.Where.Room);
            t.Run(1);
            string code = t.all[0].net.code;
            if (!SessionCode.IsValid(code)) return "the code " + code;
            if (!t.all[1].net.open.Exists(o => o.code == code && o.host == "P0")) return "an open room should be listed";
            t.all[3].net.Join(code);
            t.Run(2, () => t.all[3].net.error != "");
            if (t.all[3].net.error != "version") return "another version should be turned away, not \"" + t.all[3].net.error + "\"";
            t.all[1].net.Join("NOPE12");
            t.Run(2, () => t.all[1].net.error != "");
            if (t.all[1].net.error != "nocode") return "a wrong code: \"" + t.all[1].net.error + "\"";
            t.all[1].net.Join(code);
            t.Run(2, () => t.all[1].net.where == NetClient.Where.Room);
            t.all[2].net.Join(code);
            t.Run(2, () => t.all[2].net.error != "");
            if (t.all[2].net.error != "full") return "a full room: \"" + t.all[2].net.error + "\"";
            t.all[0].net.Start(TestSetup(2));
            t.Run(2, () => t.all[0].net.error != "");
            if (t.all[0].net.error != "waiting") return "nobody was ready: \"" + t.all[0].net.error + "\"";
            t.all[0].net.SetMode(NetMode.Teams);
            t.Run(1);
            t.all[2].net.Join(code);
            t.Run(2);
            var seats = t.all[2].net.seats;
            if (seats.Count != 3 || seats[0].team != 0 || seats[1].team != 0 || seats[2].team != 1) return "three in a team room, two red and one blue, expected";
            t.all[1].net.SwapTeam();
            t.Run(1);
            if (seats[1].team != 1) return "changing teams did nothing";
            t.all[0].net.Leave();
            t.Run(1);
            if (t.all[1].net.seats.Count != 2 || !t.all[1].net.Hosting) return "with the first one gone, the next is in charge";
            t.all[1].net.Bye();
            t.all[2].cut = true;
            t.Run(GameServer.GoneAfter + 3);
            if (t.server.Rooms != 0) return "an empty room should be gone";
            return null;
        }

        static string CatchesApart()
        {
            var t = new Table(2, 21, 0.05, 0.005, 0.02);
            t.all[1].nudgeAt = 200;
            var err = t.Seat(NetMode.Solo, TestSetup(2));
            if (err != null) return err;
            t.Run(12, () => t.all.TrueForAll(m => m.net.apart));
            return t.all.TrueForAll(m => m.net.apart) ? null : "nobody noticed";
        }

        static string RealSockets()
        {
            using var host = new UdpHost(new GameServer(null, "HERE", 4), 0);
            using var a = new UdpLink();
            using var b = new UdpLink();
            var links = new[] { a, b };
            var nets = new[] { new NetClient("the first one's own secret"), new NetClient("the second one's own secret") };
            var to = new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, host.port);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int stage = 0;
            while (clock.Elapsed.TotalSeconds < 12)
            {
                double now = clock.Elapsed.TotalSeconds;
                for (int i = 0; i < 2; i++)
                {
                    while (links[i].Take(out var d, out int n, out _)) nets[i].Receive(d, n, now);
                    nets[i].Tick(now);
                    if (nets[i].setup != null && nets[i].play == null) nets[i].Begin(SimWorld.Create(nets[i].setup.ToConfig()));
                    if (nets[i].play != null && nets[i].go) { if (nets[i].play.CanPlay) nets[i].PlayTick(Gen(i, nets[i].play.tick), now); else nets[i].SendInputs(now); }
                    foreach (var d in nets[i].outbox) links[i].Send(d, to);
                    nets[i].outbox.Clear();
                }
                if (stage == 0 && nets[0].where == NetClient.Where.Idle) { nets[0].Create(NetMode.Solo, false); stage = 1; }
                if (stage == 1 && nets[0].where == NetClient.Where.Room && nets[1].where == NetClient.Where.Idle) { nets[1].Join(nets[0].code); stage = 2; }
                if (stage == 2 && nets[0].seats.Count == 2) { nets[0].mine.ready = nets[1].mine.ready = true; stage = 3; }
                if (stage == 3 && nets[0].seats.TrueForAll(x => x.pick.ready)) { nets[0].Start(TestSetup(2)); stage = 4; }
                if (nets[0].play != null && nets[1].play != null && nets[0].play.digestTick >= 180 && nets[1].play.digestTick >= 180)
                    return nets[0].apart || nets[1].apart ? "the two matches differ" : null;
                System.Threading.Thread.Sleep(4);
            }
            return "stopped at stage " + stage + " (" + nets[0].where + ", " + nets[1].where + ", tick " + (nets[0].play?.tick ?? -1) + ") " + host.failed;
        }

        static string RewindIsQuick()
        {
            var cfg = TestSetup(4).ToConfig();
            var w = SimWorld.Create(cfg);
            for (int t = 0; t < 1200; t++) { var a = new InputFrame[4]; for (int p = 0; p < 4; p++) a[p] = Gen(p, t); w.Step(a); }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            const int times = 60;
            for (int k = 0; k < times; k++)
            {
                var c = w.Clone();
                for (int t = 0; t < 10; t++) { c.Clone(); var a = new InputFrame[4]; for (int p = 0; p < 4; p++) a[p] = Gen(p, 1200 + k * 10 + t); c.Step(a); }
            }
            double ms = sw.Elapsed.TotalMilliseconds / times;
            Console.WriteLine($"       (back ten ticks: {ms:0.00} ms)");
            return ms > 8 ? $"{ms:0.0} ms" : null;
        }
    }
}
