// =============================================================================
// OnlineChecks.cs - online play's logic (Sim/Net; no Unity, no sockets: runs in SimTests too). The sim's own Sin / Cos /
// Atan2 / Exp against System.Math; the session codes; the packets read back as written; and two NetPeers wired
// together over a pretend network that loses, delays and shuffles packets, each playing its own copy of a match: both
// copies must stay exactly the same as each other and as the match played on one machine with the same inputs, and a
// copy pushed out of step must be caught.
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
            yield return ("online.lockstep: two machines over a bad network play the very same match", SameMatch);
            yield return ("online.lockstep: a machine that stops sending stops the other within the delay", Stalls);
            yield return ("online.desync: a match pushed out of step is caught within two fingerprints", CatchesDesync);
            yield return ("online.lobby: after a match nobody counts as READY until they say so again", ReadyAfterMatch);
            yield return ("online.hash: a fingerprint takes under 15 ms", HashIsQuick);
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
            var s = new NetSetup { match = 513, delay = 5, seed = 0xdeadbeef, stageId = "thefinalline", battlefield = true, platforms = true, stocks = 4,
                                   timeBattle = true, timeLimit = 180, surge = true, surgeRate = 1.5, launchRate = 0.8 };
            s.players.Add(new NetSetup.Player { charId = "vanta", tapJump = true, skin = 3, skin2 = 0 });
            s.players.Add(new NetSetup.Player { charId = "sable", cStickTilt = true, skin = 0, skin2 = 2 });
            var w = new NetWriter();
            s.Write(w);
            var r = new NetReader(w.ToArray(), w.Length, 0);
            var b = NetSetup.Read(ref r);
            if (!r.ok || b.match != 513 || b.delay != 5 || b.seed != 0xdeadbeef || b.stageId != "thefinalline" || !b.battlefield || !b.platforms || b.stocks != 4
                || !b.timeBattle || b.timeLimit != 180 || !b.surge || b.surgeRate != 1.5 || b.launchRate != 0.8 || b.players.Count != 2
                || b.players[0].charId != "vanta" || !b.players[0].tapJump || b.players[0].skin != 3 || b.players[1].charId != "sable"
                || !b.players[1].cStickTilt || b.players[1].skin2 != 2)
                return "NetSetup didn't come back the same";
            var p = new NetPick { charId = "random", skin = 2, skin2 = 1, tapJump = true, ready = true, dataHash = 0x0123456789abcdefUL, stage = "summit@bf", platforms = true, rules = "3 STOCKS" };
            w = new NetWriter();
            p.Write(w);
            r = new NetReader(w.ToArray(), w.Length, 0);
            var q = NetPick.Read(ref r);
            if (!r.ok || q.charId != "random" || q.skin != 2 || q.skin2 != 1 || !q.tapJump || q.cStickTilt || !q.ready || q.dataHash != p.dataHash
                || q.stage != "summit@bf" || !q.platforms || q.rules != "3 STOCKS")
                return "NetPick didn't come back the same";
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

        // --- two machines -----------------------------------------------------------------------------------------------
        // A pretend network: each packet arrives after `lagMin..lagMax` seconds, or not at all (`loss`), in any order.
        sealed class Net
        {
            readonly Random rng;
            readonly double loss, lagMin, lagMax;
            readonly List<(double at, int to, byte[] data)> flying = new List<(double, int, byte[])>();
            public bool cut0; // machine 0's packets stop getting through

            public Net(int seed, double loss, double lagMin, double lagMax)
            {
                rng = new Random(seed);
                this.loss = loss;
                this.lagMin = lagMin;
                this.lagMax = lagMax;
            }

            public void Send(int from, List<byte[]> outbox, double now)
            {
                foreach (var d in outbox)
                    if (!(from == 0 && cut0) && rng.NextDouble() >= loss) flying.Add((now + lagMin + rng.NextDouble() * (lagMax - lagMin), 1 - from, d));
                outbox.Clear();
            }

            public void Deliver(NetPeer[] peers, double now)
            {
                for (int i = flying.Count - 1; i >= 0; i--)
                    if (flying[i].at <= now)
                    {
                        var (_, to, data) = flying[i];
                        flying.RemoveAt(i);
                        peers[to].Receive(data, data.Length, now);
                    }
            }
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

        static NetSetup TestSetup(int delay)
        {
            var s = new NetSetup { delay = delay, seed = 12345, stageId = GameData.Stages.ContainsKey("thefinalline") ? "thefinalline" : GameData.StageOrder[0], stocks = 3 };
            s.players.Add(new NetSetup.Player { charId = GameData.Characters.ContainsKey("vanta") ? "vanta" : GameData.CharacterOrder[0] });
            s.players.Add(new NetSetup.Player { charId = GameData.Characters.ContainsKey("brik") ? "brik" : GameData.CharacterOrder[1] });
            return s;
        }

        // Both machines from connected to `ticks` played (or the time runs out). desyncAt: machine 1's copy is nudged
        // at that tick. Returns the two worlds and peers.
        static (SimWorld[] worlds, NetPeer[] peers, string err) Play(int ticks, int delay, Net net, int desyncAt = -1, double maxSeconds = 120)
        {
            double now = 0, dt = 1 / 60.0;
            var peers = new[] { new NetPeer(true, now), new NetPeer(false, now) };
            var worlds = new SimWorld[2];
            var made = new int[2];
            peers[0].HostStart(TestSetup(delay));
            for (int frame = 0; now < maxSeconds; frame++)
            {
                now = frame * dt + (frame % 3) * 0.002; // (a little frame jitter)
                for (int m = 0; m < 2; m++)
                {
                    var peer = peers[m];
                    if (peer.TakeStarted(out var s)) worlds[m] = SimWorld.Create(s.ToConfig());
                    if (worlds[m] != null && peer.inMatch && peer.lockstep.next < ticks)
                    {
                        // one tick a frame, two when behind (the game's catch-up)
                        int run = peer.lockstep.RemoteLead > peer.lockstep.delay + 3 ? 2 : 1;
                        for (int k = 0; k < run; k++)
                        {
                            if (peer.lockstep.NeedLocal) peer.AddLocalInput(Gen(peer.LocalPort, made[m]++), now);
                            if (!peer.lockstep.Ready) break;
                            int t = peer.lockstep.next;
                            worlds[m].Step(peer.lockstep.Take());
                            if (m == 1 && t == desyncAt) worlds[m].fighters[0].percent += 1;
                            peer.AfterTick(t, worlds[m]);
                        }
                    }
                    peer.Tick(now);
                    net.Send(m, peer.outbox, now);
                }
                net.Deliver(peers, now);
                if (worlds[0] != null && worlds[1] != null && peers[0].lockstep.next >= ticks && peers[1].lockstep.next >= ticks) break;
            }
            for (int m = 0; m < 2; m++)
                if (worlds[m] == null || peers[m].lockstep.next < ticks)
                    return (worlds, peers, "machine " + m + " only got to tick " + (peers[m].lockstep?.next ?? -1) + " of " + ticks);
            return (worlds, peers, null);
        }

        // The same match on one machine: tick t plays each port's (t - delay)th input (nothing before `delay`).
        static SimWorld Offline(int ticks, int delay)
        {
            var w = SimWorld.Create(TestSetup(delay).ToConfig());
            for (int t = 0; t < ticks; t++)
            {
                var a = new InputFrame[2];
                for (int p = 0; p < 2; p++) a[p] = t < delay ? InputFrame.Neutral : NetInput.RoundTrip(Gen(p, t - delay));
                w.Step(a);
            }
            return w;
        }

        static string SameMatch()
        {
            const int ticks = 1500, delay = 4;
            var (worlds, peers, err) = Play(ticks, delay, new Net(11, 0.2, 0.01, 0.09));
            if (err != null) return err;
            ulong a = WorldHash.Of(worlds[0]), b = WorldHash.Of(worlds[1]), c = WorldHash.Of(Offline(ticks, delay));
            if (a != b) return "the two machines' matches differ after " + ticks + " ticks";
            if (a != c) return "the online match differs from the same inputs played on one machine";
            if (peers[0].desyncTick >= 0 || peers[1].desyncTick >= 0) return "a desync was reported where there was none";
            bool moved = false, hurt = false;
            foreach (var f in worlds[0].fighters)
            {
                moved |= Math.Abs(f.x) > 1;
                hurt |= f.percent > 0;
            }
            if (!moved) return "nobody moved: the inputs never reached the fighters";
            if (peers[0].rtt <= 0 || peers[1].rtt <= 0) return "no round trip measured";
            // and the fingerprint tells different worlds apart
            var w2 = worlds[0].Clone();
            if (WorldHash.Of(w2) != a) return "a world's copy should fingerprint the same (" + WorldHash.FirstDifference(worlds[0], w2) + " differs)";
            w2.fighters[1].x += 1e-9;
            if (WorldHash.Of(w2) == a) return "a moved fighter should change the fingerprint";
            return null;
        }

        static string Stalls()
        {
            var net = new Net(5, 0, 0.01, 0.02);
            const int delay = 3;
            double now = 0;
            var peers = new[] { new NetPeer(true, now), new NetPeer(false, now) };
            var worlds = new SimWorld[2];
            peers[0].HostStart(TestSetup(delay));
            int cutAt = -1;
            for (int frame = 0; frame < 300 + (int)((NetPeer.TimeOut + 2) * 60); frame++)
            {
                now = frame / 60.0;
                if (frame == 300) { net.cut0 = true; cutAt = peers[0].lockstep.Have(0); }
                for (int m = 0; m < 2; m++)
                {
                    var peer = peers[m];
                    if (peer.TakeStarted(out var s)) worlds[m] = SimWorld.Create(s.ToConfig());
                    if (worlds[m] != null && peer.inMatch)
                    {
                        if (peer.lockstep.NeedLocal) peer.AddLocalInput(InputFrame.Neutral, now);
                        if (peer.lockstep.Ready) worlds[m].Step(peer.lockstep.Take());
                    }
                    peer.Tick(now);
                    net.Send(m, peer.outbox, now);
                }
                net.Deliver(peers, now);
            }
            int guest = peers[1].lockstep.next;
            if (guest > cutAt + 1) return "the guest played tick " + (guest - 1) + " though the host's inputs stopped at " + cutAt;
            if (peers[0].lockstep.next > guest + delay + 1) return "the host ran " + (peers[0].lockstep.next - guest) + " ticks ahead of the stalled guest";
            if (!peers[1].TimedOut(now)) return "the guest should time out after " + NetPeer.TimeOut + " s of nothing";
            if (peers[0].TimedOut(now)) return "the host still hears the guest";
            return null;
        }

        static string ReadyAfterMatch()
        {
            var net = new Net(9, 0, 0.01, 0.02);
            double now = 0;
            var peers = new[] { new NetPeer(true, now), new NetPeer(false, now) };
            void Run(double seconds)
            {
                for (double end = now + seconds; now < end; now += 1 / 60.0)
                {
                    for (int m = 0; m < 2; m++)
                    {
                        peers[m].Tick(now);
                        net.Send(m, peers[m].outbox, now);
                    }
                    net.Deliver(peers, now);
                }
            }
            peers[0].mine.ready = peers[1].mine.ready = true;
            Run(0.5);
            if (peers[0].theirs == null || !peers[0].theirs.ready) return "the host never saw the guest READY";
            peers[0].HostStart(TestSetup(3));
            Run(0.5);
            if (!peers[1].TakeStarted(out _) || !peers[1].inMatch) return "the guest never got the START";
            peers[0].EndMatch(false); // (the host's results are done first; the guest's are still up)
            peers[0].mine.ready = true;
            Run(1);
            if (peers[0].theirs.ready) return "the host still sees the guest READY from before the match";
            peers[1].EndMatch(false);
            peers[1].mine.ready = true;
            Run(0.5);
            if (!peers[0].theirs.ready) return "the guest's READY after the match never reached the host";
            return null;
        }

        static string HashIsQuick()
        {
            var w = SimWorld.Create(TestSetup(3).ToConfig());
            for (int t = 0; t < 400; t++) w.Step(new[] { Gen(0, t), Gen(1, t) });
            WorldHash.Of(w);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 20; i++) WorldHash.Of(w);
            double ms = sw.Elapsed.TotalMilliseconds / 20;
            return ms < 15 ? null : "a fingerprint took " + ms.ToString("0.0") + " ms (once a second in a match)";
        }

        static string CatchesDesync()
        {
            const int at = 400;
            var (_, peers, err) = Play(900, 3, new Net(21, 0.1, 0.01, 0.05), at);
            if (err != null) return err;
            foreach (var p in peers)
            {
                if (p.desyncTick < 0) return "machine " + p.LocalPort + " never saw the matches part";
                if (p.desyncTick < at || p.desyncTick > at + 2 * NetPeer.HashEvery) return "seen at tick " + p.desyncTick + ", nudged at " + at;
            }
            return null;
        }
    }
}
