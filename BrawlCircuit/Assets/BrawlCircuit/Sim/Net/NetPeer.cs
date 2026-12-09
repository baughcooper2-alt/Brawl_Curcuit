// =============================================================================
// NetPeer.cs - one side of an online game once the two machines have found each other (Runtime/Net/OnlineSession.cs
// finds them): the lobby (each player's NetPick, sent over and over), the round trip, the host starting a match
// (NetSetup, resent until the guest has it), the match's inputs (Lockstep) and whether both matches are still the same
// (WorldHash every second). No sockets: packets come in through Receive and go out through `outbox`, so two of them
// can be wired together in a check (OnlineChecks). The host is port 0, the guest port 1.
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public sealed class NetPeer
    {
        public const double LobbyEvery = 0.15, PingEvery = 0.5, StartEvery = 0.1, InputEvery = 0.05;
        public const double TimeOut = 15; // seconds of nothing heard before the other machine counts as gone (a match's first frame, loading its stage and fighters, can take a few)
        public const int HashEvery = 60; // ticks between state fingerprints

        public readonly bool host;
        public int LocalPort => host ? 0 : 1;
        public readonly NetPick mine = new NetPick();
        public NetPick theirs;                 // null until their first LOBBY
        public NetSetup setup;                 // the match being played (or the last one)
        public Lockstep lockstep;              // ...its inputs
        public bool inMatch;
        public double rtt = -1;                // seconds, smoothed (-1: not measured yet)
        public double lastHeard;
        public bool theyLeftMatch;             // they quit the match we're in (LEAVE_MATCH)
        public bool theyLeft;                  // they quit the game (BYE)
        public int desyncTick = -1;            // the first tick whose fingerprints differed (-1: none)
        public readonly List<byte[]> outbox = new List<byte[]>();

        bool startAcked, started;
        int matchCount;
        double nextLobby, nextPing, nextStart, nextInput;
        readonly Dictionary<int, ulong> myHashes = new Dictionary<int, ulong>(), theirHashes = new Dictionary<int, ulong>();
        int lastHashTick = -1;
        ulong lastHash;

        public NetPeer(bool host, double now)
        {
            this.host = host;
            lastHeard = now;
        }

        public bool TimedOut(double now) => now - lastHeard > TimeOut;

        // Every frame: whatever's due goes out (the lobby picks, pings, a START not yet acked, the inputs again).
        public void Tick(double now)
        {
            if (!inMatch && now >= nextLobby)
            {
                nextLobby = now + LobbyEvery;
                var w = NetMsg.Begin(NetMsg.Lobby);
                mine.Write(w);
                outbox.Add(w.ToArray());
            }
            if (now >= nextPing)
            {
                nextPing = now + PingEvery;
                var w = NetMsg.Begin(NetMsg.Ping);
                w.F64(now);
                outbox.Add(w.ToArray());
            }
            if (host && inMatch && !startAcked && now >= nextStart)
            {
                nextStart = now + StartEvery;
                outbox.Add(StartPacket());
            }
            if (inMatch && now >= nextInput) SendInputs(now);
        }

        public void Receive(byte[] data, int length, double now)
        {
            if (!NetMsg.Open(data, length, out byte type, out var r)) return;
            lastHeard = now;
            switch (type)
            {
                case NetMsg.Lobby:
                {
                    var p = NetPick.Read(ref r);
                    if (r.ok) theirs = p;
                    break;
                }
                case NetMsg.Ping:
                {
                    double t = r.F64();
                    var w = NetMsg.Begin(NetMsg.Pong);
                    w.F64(t);
                    outbox.Add(w.ToArray());
                    break;
                }
                case NetMsg.Pong:
                {
                    double t = r.F64();
                    if (!r.ok || t > now) break;
                    double sample = now - t;
                    rtt = rtt < 0 ? sample : rtt * 0.8 + sample * 0.2;
                    break;
                }
                case NetMsg.Start:
                {
                    if (host) break;
                    var s = NetSetup.Read(ref r);
                    if (!r.ok) break;
                    var ack = NetMsg.Begin(NetMsg.StartAck);
                    ack.U16(s.match);
                    outbox.Add(ack.ToArray());
                    if (setup != null && s.match <= setup.match) break; // (that one's started already, or long over)
                    BeginMatch(s);
                    break;
                }
                case NetMsg.StartAck:
                    if (host && setup != null && r.U16() == setup.match) startAcked = true;
                    break;
                case NetMsg.Input:
                {
                    int match = r.U16();
                    if (!inMatch || setup == null || match != setup.match) break;
                    if (host) startAcked = true; // (they're playing it: they have the START)
                    if (!lockstep.ReadInputs(ref r)) break;
                    int ht = r.I32();
                    ulong hv = r.U64();
                    if (r.ok && ht >= 0) { theirHashes[ht] = hv; Compare(ht); }
                    break;
                }
                case NetMsg.LeaveMatch:
                    if (inMatch && setup != null && r.U16() == setup.match) theyLeftMatch = true;
                    break;
                case NetMsg.Bye:
                    theyLeft = true;
                    break;
            }
        }

        // --- The match ------------------------------------------------------------------------------------------------
        // The host starts one (its match number filled in); the guest's comes in a START. Either way TakeStarted gives it
        // to the game once.
        public void HostStart(NetSetup s)
        {
            if (!host) return;
            s.match = ++matchCount;
            BeginMatch(s);
            startAcked = false;
            nextStart = 0;
        }

        void BeginMatch(NetSetup s)
        {
            setup = s;
            matchCount = Math.Max(matchCount, s.match);
            lockstep = new Lockstep(Math.Max(2, s.players.Count), LocalPort, s.delay);
            inMatch = true;
            started = true;
            theyLeftMatch = false;
            desyncTick = -1;
            myHashes.Clear();
            theirHashes.Clear();
            lastHashTick = -1;
            mine.ready = false;
            if (theirs != null) theirs.ready = false; // (their last LOBBY was before this match: they're READY again only once they say so after it)
        }

        public bool TakeStarted(out NetSetup s)
        {
            s = started ? setup : null;
            bool was = started;
            started = false;
            return was;
        }

        // This player's input for the next tick that needs one (Lockstep.NeedLocal), sent at once.
        public void AddLocalInput(InputFrame f, double now)
        {
            lockstep.AddLocal(f);
            SendInputs(now);
        }

        // After playing a tick: every HashEvery ticks the world's fingerprint, kept to compare with theirs.
        public void AfterTick(int tick, SimWorld w)
        {
            if ((tick + 1) % HashEvery != 0) return;
            lastHashTick = tick;
            lastHash = WorldHash.Of(w);
            myHashes[tick] = lastHash;
            Compare(tick);
            if (myHashes.Count > 32) Trim(myHashes, tick);
            if (theirHashes.Count > 32) Trim(theirHashes, tick);
        }

        void Compare(int tick)
        {
            if (desyncTick >= 0) return;
            if (myHashes.TryGetValue(tick, out var a) && theirHashes.TryGetValue(tick, out var b) && a != b) desyncTick = tick;
        }

        static void Trim(Dictionary<int, ulong> d, int now)
        {
            var old = new List<int>();
            foreach (var k in d.Keys) if (k < now - HashEvery * 16) old.Add(k);
            foreach (var k in old) d.Remove(k);
        }

        void SendInputs(double now)
        {
            nextInput = now + InputEvery;
            var w = NetMsg.Begin(NetMsg.Input);
            w.U16(setup.match);
            lockstep.WriteInputs(w);
            w.I32(lastHashTick);
            w.U64(lastHash);
            outbox.Add(w.ToArray());
        }

        // Out of the match (the results done, or quit): `early` tells them (they leave too).
        public void EndMatch(bool early)
        {
            if (inMatch && early && setup != null)
                for (int i = 0; i < 3; i++)
                {
                    var w = NetMsg.Begin(NetMsg.LeaveMatch);
                    w.U16(setup.match);
                    outbox.Add(w.ToArray());
                }
            inMatch = false;
            theyLeftMatch = false;
            mine.ready = false;
            nextLobby = 0;
        }

        public void Bye()
        {
            for (int i = 0; i < 3; i++) outbox.Add(NetMsg.Begin(NetMsg.Bye).ToArray());
        }

        byte[] StartPacket()
        {
            var w = NetMsg.Begin(NetMsg.Start);
            setup.Write(w);
            return w.ToArray();
        }

        // The input delay for a round trip: the press has to get there (half the trip, a frame's wait each end and some
        // jitter) before the other machine plays its tick.
        public static int DelayFor(double rttSeconds)
        {
            if (rttSeconds < 0) return 4;
            int d = (int)Math.Ceiling((rttSeconds / 2 + 0.03) * 60);
            return Math.Max(2, Math.Min(10, d));
        }
    }
}
