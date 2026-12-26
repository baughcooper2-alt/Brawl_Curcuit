// =============================================================================
// NetClient.cs - the game's side of online play: it says hello, keeps the server told of this player's picks and asks it for
// things (a search, a room, a start), knows what the server last said (the room, the ladder), and runs the match (Rollback)
// with the inputs that come back. No sockets and no Unity in here: packets go out through `outbox` and come in through
// Receive (Runtime/GameLoop.Online.cs carries them with a UdpLink; the checks with a pretend network).
// =============================================================================
using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    public sealed class NetClient
    {
        public const double AskEvery = 0.12, HelloEvery = 0.5, LostAfter = 6;

        public enum Where { Greeting, Idle, Searching, Room, Lost }

        public sealed class Seat
        {
            public string name = "";
            public int team = -1, ping, rating;
            public bool here, loaded;
            public NetPick pick = new NetPick();
        }

        public sealed class OpenRoom { public string code, host; public NetMode mode; public int players; }
        public sealed class TopLine { public string name; public int rating, wins; public bool me; }

        // this player
        public readonly string secret;
        public string name = "PLAYER";
        public ulong data;
        public readonly NetPick mine = new NetPick();

        // what the server says
        public Where where = Where.Greeting;
        public string refused = "";            // why it won't have us: "version", "full"
        public string serverName = "";
        public bool ladder;
        public int season;
        public readonly int[] rating = { 1000, 1000, 1000, 1000 }, wins = new int[4], losses = new int[4], last = { -1, -1, -1, -1 };
        public int change;                     // what the last ranked match did
        public readonly List<TopLine> top = new List<TopLine>();
        public int topMode = -1;
        public readonly List<OpenRoom> open = new List<OpenRoom>();
        public NetMode searchMode;
        public bool searchRanked;
        public int searchSeconds, searchCount;
        public string code = "";
        public NetMode mode;
        public bool isOpen, ranked, quick;
        public int host, me, startIn = -1;
        public readonly List<Seat> seats = new List<Seat>();
        public double rtt = -1;                // seconds, smoothed
        public string error = "";              // the last thing asked for that it wouldn't do; cleared by the next

        // the match
        public NetSetup setup;                 // being loaded or played
        public Rollback play;                  // once the world is made (Begin)
        public bool go, apart;
        public double ahead;                   // ticks this machine is in front of the one furthest behind
        public readonly List<byte[]> outbox = new List<byte[]>();
        public bool Hosting => where == Where.Room && host == me;

        ulong session;
        double nextAsk, nextHello, heard = -1;
        int doneMatch;                         // the last match this machine is through with
        readonly List<(int id, string kind, byte[] rest)> asks = new List<(int, string, byte[])>();
        int askId;
        int serverHas;                         // of this player's inputs

        public NetClient(string secret)
        {
            this.secret = secret;
        }

        // ---------------------------------------------------------------- asking

        void Request(string kind, Action<NetWriter> rest = null)
        {
            var w = new NetWriter();
            rest?.Invoke(w);
            asks.Add((++askId, kind, w.ToArray()));
            nextAsk = 0;
        }

        public void Search(NetMode m, bool ranked) { mine.ready = false; change = 0; Request("search", w => { w.U8((int)m); w.Bool(ranked); }); }
        public void Create(NetMode m, bool open) { mine.ready = false; Request("create", w => { w.U8((int)m); w.Bool(open); }); }
        public void Join(string code) { mine.ready = false; Request("join", w => w.Str(code)); }
        public void Leave() { mine.ready = false; EndMatch(); Request("leave"); }
        public void SetMode(NetMode m) => Request("mode", w => w.U8((int)m));
        public void SwapTeam() => Request("team");
        public void AskTop(NetMode m) => Request("top", w => w.U8((int)m));
        public void Start(NetSetup s) => Request("start", s.Write);
        public bool Asking(string kind) => asks.Exists(a => a.kind == kind);

        // The world is made and this machine is ready to play.
        public void Begin(SimWorld world)
        {
            play = new Rollback(world, setup.players.Count, me, setup.delay);
            serverHas = setup.delay;
            int match = setup.match;
            Request("loaded", w => w.U16(match));
        }

        // It has ended here for certain: `winner` the seat that won (the team, in a team match), -1 nobody.
        public void Result(int winner)
        {
            if (setup == null) return;
            int match = setup.match;
            mine.ready = false;
            Request("result", w => { w.U16(match); w.U8(winner + 1); });
            EndMatch();
        }

        public void EndMatch()
        {
            if (setup != null) doneMatch = setup.match;
            setup = null;
            play = null;
            go = apart = false;
        }

        public void Bye()
        {
            if (session == 0) return;
            var w = NetMsg.Begin(NetMsg.Bye);
            w.U64(session);
            outbox.Add(w.ToArray());
        }

        // ---------------------------------------------------------------- out, every frame

        public void Tick(double now)
        {
            if (heard >= 0 && now - heard > LostAfter && where != Where.Lost) { where = Where.Lost; EndMatch(); session = 0; seats.Clear(); asks.Clear(); }
            if (where == Where.Lost) return;
            if (session == 0)
            {
                if (now < nextHello) return;
                nextHello = now + HelloEvery;
                var h = NetMsg.Begin(NetMsg.Hello);
                h.Str(secret);
                h.Str(name);
                h.U64(data);
                outbox.Add(h.ToArray());
                return;
            }
            if (now >= nextAsk)
            {
                nextAsk = now + AskEvery;
                var w = NetMsg.Begin(NetMsg.Ask);
                w.U64(session);
                w.F64(now);
                w.U16((int)Math.Min(60000, Math.Max(0, rtt) * 1000));
                mine.Write(w);
                w.I32(asks.Count > 0 ? asks[0].id : 0);
                w.Str(asks.Count > 0 ? asks[0].kind : "");
                if (asks.Count > 0) foreach (byte b in asks[0].rest) w.U8(b);
                outbox.Add(w.ToArray());
            }
        }

        // One tick of the match played (call when play.CanPlay): `input` is this player's, `delay` ticks on.
        public void PlayTick(InputFrame input, double now)
        {
            if (play.NeedsMine) play.Mine(input);
            play.Play();
            SendInputs(now);
        }

        // Also sent while waiting for the others: what they're waiting for may be ours, lost on the way.
        public void SendInputs(double now)
        {
            if (play == null || setup == null) return;
            var w = NetMsg.Begin(NetMsg.Input);
            w.U64(session);
            w.U16(setup.match);
            w.F64(now);
            w.U16((int)Math.Min(60000, Math.Max(0, rtt) * 1000));
            w.I32(play.tick);
            int n = Math.Min(40, play.Known(me) - serverHas);
            w.I32(serverHas);
            w.U8(Math.Max(0, n));
            for (int i = 0; i < n; i++) NetInput.Write(w, play.Input(me, serverHas + i));
            for (int p = 0; p < play.players; p++) w.I32(play.Known(p));
            w.I32(play.digestTick);
            w.U64(play.digest);
            outbox.Add(w.ToArray());
        }

        // ---------------------------------------------------------------- in

        public void Receive(byte[] packet, int length, double now)
        {
            if (!NetMsg.Open(packet, length, out byte type, out var r))
            {
                if (session == 0 && NetMsg.IsOurs(packet, length)) refused = "version";
                return;
            }
            switch (type)
            {
                case NetMsg.Welcome:
                {
                    ulong s = r.U64();
                    string why = r.Str();
                    if (!r.ok) return;
                    if (s == 0) { refused = why; return; }
                    serverName = r.Str();
                    ladder = r.Bool();
                    refused = "";
                    session = s;
                    heard = now;
                    if (where == Where.Greeting) where = Where.Idle;
                    break;
                }
                case NetMsg.State: heard = now; State(ref r, now); break;
                case NetMsg.Frame: heard = now; Frame(ref r, now); break;
            }
        }

        void Echoed(ref NetReader r, double now)
        {
            double stamp = r.F64(), lay = r.F64();
            if (!r.ok || stamp <= 0 || stamp > now) return;
            double sample = Math.Max(0.001, now - stamp - Math.Max(0, lay));
            if (sample > 5) return;
            double w = sample < rtt ? 0.35 : 0.1; // (a slow answer may only have waited for a frame: a quick one says more)
            rtt = rtt < 0 ? sample : rtt * (1 - w) + sample * w;
        }

        void State(ref NetReader r, double now)
        {
            Echoed(ref r, now);
            int done = r.I32();
            string answer = r.Str();
            if (!r.ok) return;
            if (asks.Count > 0 && done >= asks[0].id)
            {
                bool quiet = asks[0].kind == "loaded" || asks[0].kind == "result" || asks[0].kind == "leave";
                asks.RemoveAt(0);
                nextAsk = 0;
                if (!quiet) error = answer;
            }
            season = r.U16() - 100;
            if (r.Bool()) for (int m = 0; m < 4; m++) { rating[m] = r.U16(); wins[m] = r.U16(); losses[m] = r.U16(); last[m] = r.U16() - 1; }
            change = r.U8() - 128;
            int n = r.U8();
            if (n > 0)
            {
                topMode = r.U8();
                top.Clear();
                for (int i = 0; i < n && r.ok; i++) top.Add(new TopLine { name = Net.Name(r.Str()), rating = r.U16(), wins = r.U16(), me = r.Bool() });
            }
            int at = r.U8();
            if (!r.ok) return;
            if (at != 2) { seats.Clear(); if (setup != null && !Asking("search") && !Asking("create") && !Asking("join")) EndMatch(); }
            if (at == 1)
            {
                where = Where.Searching;
                searchMode = (NetMode)r.U8();
                searchRanked = r.Bool();
                searchSeconds = r.U16();
                searchCount = r.U8();
                return;
            }
            if (at == 0)
            {
                where = Where.Idle;
                open.Clear();
                for (int i = r.U8(); i > 0 && r.ok; i--) open.Add(new OpenRoom { code = SessionCode.Normalize(r.Str()), mode = (NetMode)Math.Min(3, r.U8()), players = r.U8(), host = Net.Name(r.Str()) });
                return;
            }
            where = Where.Room;
            string c = SessionCode.Normalize(r.Str());
            if (c != code) { code = c; doneMatch = 0; }
            mode = (NetMode)Math.Min(3, r.U8());
            isOpen = r.Bool();
            ranked = r.Bool();
            quick = r.Bool();
            host = r.U8();
            startIn = r.U8();
            if (startIn == 255) startIn = -1;
            me = r.U8();
            int players = Math.Min(4, r.U8());
            while (seats.Count > players) seats.RemoveAt(seats.Count - 1);
            for (int i = 0; i < players; i++)
            {
                if (i >= seats.Count) seats.Add(new Seat());
                var s = seats[i];
                s.name = Net.Name(r.Str());
                s.team = r.U8() - 1;
                s.here = r.Bool();
                s.loaded = r.Bool();
                s.ping = r.U16();
                s.rating = r.U16();
                s.pick = NetPick.Read(ref r);
            }
            int match = r.U16(), stage = r.U8();
            if (!r.ok || stage == 0 || match <= doneMatch) return;
            var su = NetSetup.Read(ref r);
            if (!r.ok) return;
            if (setup == null) { setup = su; go = false; }
            if (stage == 2 && setup.match == match) go = true;
        }

        void Frame(ref NetReader r, double now)
        {
            int match = r.U16();
            Echoed(ref r, now);
            bool notSame = r.Bool();
            int n = r.U8();
            if (!r.ok || play == null || setup == null || match != setup.match || n != play.players) return;
            go = true;
            apart |= notSame;
            double least = double.MaxValue;
            for (int p = 0; p < n; p++)
            {
                int gone = r.I32();
                double at = r.F64();
                int first = r.I32(), count = r.U8();
                if (!r.ok) return;
                if (p == me) serverHas = Math.Max(serverHas, first);
                for (int i = 0; i < count; i++)
                {
                    var f = NetInput.Read(ref r);
                    if (!r.ok) return;
                    if (p != me) play.Add(p, first + i, f);
                }
                if (gone >= 0) play.Gone(p, gone);
                else if (p != me && at >= 0) least = Math.Min(least, at + Math.Max(0, rtt) / 2 * 60);
            }
            if (least < double.MaxValue) ahead = ahead * 0.9 + (play.tick - least) * 0.1;
            else ahead = 0;
        }
    }
}
