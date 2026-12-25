// =============================================================================
// GameServer.cs - the online server: rooms (by code, or open to anyone who looks), the search for a match, the ladder, and
// every match's inputs passed on to everyone in it. It plays nothing itself. No sockets in here: packets come in through
// Receive and go out through `outbox` (UdpHost carries them), so a check can wire up a pretend network.
//
// Two places run it: tools/server (a program of its own, for the internet) and the game itself (a room on this network:
// `ladder` null, so nothing is ranked).
//
// It believes nothing: names are cleaned, every number is checked, a packet without a known session is dropped, and a match's
// result counts only when the players who are still there agree on it.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace BrawlCircuit.Sim
{
    // What the server remembers of a player: a rating for each kind of match, this season's.
    public sealed class LadderEntry
    {
        public string id = "", name = "";
        public int season;
        public readonly int[] rating = { 1000, 1000, 1000, 1000 }, wins = new int[4], losses = new int[4], last = { -1, -1, -1, -1 }; // (last: last season's final rating)
    }

    public interface ILadder
    {
        LadderEntry Get(string id);             // a new player's: a fresh one
        void Put(LadderEntry e);
        List<LadderEntry> Top(int mode, int season, int n);
    }

    public sealed class GameServer
    {
        public const int MaxClients = 512, MaxRooms = 200;
        public const double StateEvery = 0.2, GoneAfter = 6, LoadWait = 60, LobbyWait = 45, FrameEvery = 0.004;
        const int InputRing = 1024;

        public readonly ILadder ladder;
        public readonly string title;
        public readonly List<(object to, byte[] data)> outbox = new List<(object, byte[])>();
        public Func<DateTime> utc = () => DateTime.UtcNow;
        public int Clients => clients.Count;
        public int Rooms => rooms.Count;

        readonly Random rng;
        readonly Dictionary<ulong, Client> clients = new Dictionary<ulong, Client>();
        readonly Dictionary<object, Client> byAddress = new Dictionary<object, Client>();
        readonly List<Room> rooms = new List<Room>();
        readonly List<Client> queue = new List<Client>();
        double nextFrame;

        sealed class Client
        {
            public ulong session;
            public object at;
            public string id, name = "PLAYER";
            public ulong data;            // the game data's fingerprint: only the same game plays together
            public LadderEntry rank;
            public NetPick pick = new NetPick();
            public double heard, nextState, stamp, stampAt, rtt = 0.05;
            public int lastAsk;
            public string answer = "";    // the last request's: "" done, else why not
            public Room room;
            public NetMode mode;          // searching for
            public bool searching, ranked;
            public double searchSince;
            public List<LadderEntry> top;
            public int topMode, change;   // change: what their last ranked match did to their rating
        }

        sealed class Seat
        {
            public Client c;              // null: left during the match
            public string name;
            public LadderEntry rank;      // (theirs even once they've walked out: that's a loss)
            public int team, change;      // change: what the last ranked match did to their rating
            public bool loaded, resulted;
            public int winner = -9;
            // the match's inputs
            public readonly InputFrame[] inputs = new InputFrame[InputRing];
            public int known, gone = -1, tick;
            public double tickAt;
            public readonly int[] has = new int[4]; // how much of everybody's inputs this one has
            public readonly Dictionary<int, ulong> digests = new Dictionary<int, ulong>();
        }

        sealed class Room
        {
            public string code;
            public NetMode mode;
            public bool open, ranked, quick;
            public ulong data;
            public readonly List<Seat> seats = new List<Seat>();
            public int host;              // the seat in charge
            public int match;
            public NetSetup setup;        // the match being played
            public bool go, fresh;
            public bool apart;            // the machines' matches have come apart
            public double since;          // when it came to where it is now (the lobby, loading)
            public double endBy;          // the match is over for good then, whoever hasn't said how it ended
            public double startBy;        // a found match starts by itself then
            public bool Playing => setup != null;
        }

        public GameServer(ILadder ladder, string title, int seed)
        {
            this.ladder = ladder;
            this.title = Net.Plain(title, 24);
            rng = new Random(seed);
        }

        // ---------------------------------------------------------------- in

        public void Receive(object from, byte[] data, int length, double now)
        {
            if (!NetMsg.Open(data, length, out byte type, out var r))
            {
                // another version of the game: told so (its header is ours, its number isn't)
                if (NetMsg.IsOurs(data, length) && data[3] == NetMsg.Hello) Send(from, Refusal("version"));
                return;
            }
            if (type == NetMsg.Find)
            {
                var f = NetMsg.Begin(NetMsg.Found);
                f.Str(title);
                f.U8(clients.Count);
                Send(from, f);
                return;
            }
            if (type == NetMsg.Hello) { Hello(from, ref r, now); return; }
            ulong session = r.U64();
            if (!r.ok || !clients.TryGetValue(session, out var c)) return;
            if (!c.at.Equals(from)) // (their address changed: a router's doing; the session number says it's them)
            {
                byAddress.Remove(c.at);
                c.at = from;
                byAddress[from] = c;
            }
            c.heard = now;
            switch (type)
            {
                case NetMsg.Ask: Ask(c, ref r, now); break;
                case NetMsg.Input: Input(c, ref r, now); break;
                case NetMsg.Bye: Drop(c, now); break;
            }
        }

        NetWriter Refusal(string why)
        {
            var w = NetMsg.Begin(NetMsg.Welcome);
            w.U64(0);
            w.Str(why);
            return w;
        }

        void Hello(object from, ref NetReader r, double now)
        {
            string secret = r.Str(), name = Net.Name(r.Str());
            ulong data = r.U64();
            if (!r.ok || secret.Length < 16) return;
            if (!byAddress.TryGetValue(from, out var c))
            {
                if (clients.Count >= MaxClients) { Send(from, Refusal("full")); return; }
                string id = IdOf(secret);
                // (the same player again from elsewhere: their game was closed badly, or they changed networks. One at a time.)
                Client old = null;
                foreach (var x in clients.Values) if (x.id == id) old = x;
                if (old != null && ladder != null) Drop(old, now);
                c = new Client { at = from, id = id, session = NewSession() };
                c.rank = ladder?.Get(id);
                Season(c.rank);
                clients[c.session] = c;
                byAddress[from] = c;
            }
            c.heard = now;
            c.name = name;
            c.data = data;
            if (c.rank != null && c.rank.name != name) { c.rank.name = name; ladder.Put(c.rank); }
            var w = NetMsg.Begin(NetMsg.Welcome);
            w.U64(c.session);
            w.Str("");
            w.Str(title);
            w.Bool(ladder != null);
            Send(from, w);
        }

        // A player is known by a number made from their secret, never by the secret itself.
        static string IdOf(string secret)
        {
            using var sha = SHA256.Create();
            var h = sha.ComputeHash(Encoding.UTF8.GetBytes("brawl-circuit:" + secret));
            var sb = new StringBuilder();
            for (int i = 0; i < 12; i++) sb.Append(h[i].ToString("x2"));
            return sb.ToString();
        }

        ulong NewSession()
        {
            var b = new byte[8];
            using (var g = RandomNumberGenerator.Create()) g.GetBytes(b);
            ulong s = BitConverter.ToUInt64(b, 0);
            return s == 0 || clients.ContainsKey(s) ? NewSession() : s;
        }

        // A new season: everybody starts half way back to the middle.
        void Season(LadderEntry e)
        {
            if (e == null) return;
            int now = Net.Season(utc());
            if (e.season == now) return;
            for (int m = 0; m < 4; m++)
            {
                bool played = e.wins[m] + e.losses[m] > 0;
                e.last[m] = played ? e.rating[m] : -1;
                e.rating[m] = 1000 + (e.rating[m] - 1000) / 2;
                e.wins[m] = e.losses[m] = 0;
            }
            e.season = now;
        }

        // ---------------------------------------------------------------- requests

        void Ask(Client c, ref NetReader r, double now)
        {
            c.stamp = r.F64();
            c.stampAt = now;
            double rtt = r.U16() / 1000.0;
            var pick = NetPick.Read(ref r);
            int ask = r.I32();
            string kind = r.Str();
            if (!r.ok) return;
            if (rtt > 0) c.rtt = rtt;
            bool wasReady = c.pick.ready;
            c.pick = pick;
            if (c.room != null && !c.room.Playing && pick.ready && !wasReady) c.room.fresh = true;
            if (ask > c.lastAsk && kind.Length > 0)
            {
                string answer = Do(c, kind, ref r, now);
                if (!r.ok) return;
                c.lastAsk = ask;
                c.answer = answer;
                c.nextState = now; // (told at once)
            }
        }

        string Do(Client c, string kind, ref NetReader r, double now)
        {
            switch (kind)
            {
                case "search":
                {
                    int m = r.U8();
                    bool ranked = r.Bool();
                    if (m > 3) return "bad";
                    if (ranked && ladder == null) return "noladder";
                    Leave(c, now);
                    c.mode = (NetMode)m;
                    c.ranked = ranked;
                    c.searching = true;
                    c.searchSince = now;
                    queue.Add(c);
                    return "";
                }
                case "create":
                {
                    int m = r.U8();
                    bool open = r.Bool();
                    if (m > 3) return "bad";
                    if (rooms.Count >= MaxRooms) return "full";
                    Leave(c, now);
                    var room = NewRoom((NetMode)m, c.data, now);
                    room.open = open;
                    Sit(room, c);
                    return "";
                }
                case "join":
                {
                    string code = SessionCode.Normalize(r.Str());
                    var room = rooms.Find(x => x.code == code);
                    if (room == null || room.quick) return "nocode";
                    if (room.data != c.data) return "version";
                    if (c.room == room) return "";
                    if (room.Playing) return "playing";
                    if (room.seats.Count >= Net.Players(room.mode)) return "full";
                    Leave(c, now);
                    Sit(room, c);
                    return "";
                }
                case "leave": Leave(c, now); return "";
                case "top":
                {
                    int m = r.U8();
                    if (ladder == null || m > 3) return "noladder";
                    c.topMode = m;
                    c.top = ladder.Top(m, Net.Season(utc()), 10);
                    return "";
                }
                case "mode":
                {
                    int m = r.U8();
                    var room = c.room;
                    if (room == null || room.Playing || room.quick || m > 3 || room.seats[room.host].c != c) return "bad";
                    if (room.seats.Count > Net.Players((NetMode)m)) return "toomany";
                    room.mode = (NetMode)m;
                    for (int i = 0; i < room.seats.Count; i++) room.seats[i].team = -1;
                    for (int i = 0; i < room.seats.Count; i++) room.seats[i].team = FreeTeam(room);
                    foreach (var s in room.seats) s.c.pick.ready = false;
                    return "";
                }
                case "team":
                {
                    var seat = SeatOf(c);
                    if (seat == null || c.room.Playing || c.room.quick || !Net.Teams(c.room.mode)) return "bad";
                    seat.team = seat.team == 0 ? 1 : 0;
                    return "";
                }
                case "start": return Start(c, ref r, now);
                case "loaded":
                {
                    int match = r.U16();
                    var seat = SeatOf(c);
                    if (seat != null && c.room.Playing && c.room.match == match) seat.loaded = true;
                    return "";
                }
                case "result":
                {
                    int match = r.U16(), winner = r.U8() - 1;
                    var seat = SeatOf(c);
                    if (seat == null || !c.room.Playing || c.room.match != match || !c.room.go) return "";
                    seat.resulted = true;
                    seat.winner = winner;
                    Finish(c.room, now);
                    return "";
                }
            }
            return "bad";
        }

        static Seat SeatOf(Client c) => c.room?.seats.Find(s => s.c == c);

        Room NewRoom(NetMode mode, ulong data, double now)
        {
            var room = new Room { mode = mode, data = data, since = now };
            for (int tries = 0; room.code == null; tries++)
            {
                string code = SessionCode.Make(Codes, null, rng);
                if (tries > 200) code = "R" + rng.Next(100, 999) + rng.Next(10, 99);
                if (!rooms.Exists(x => x.code == code)) room.code = code;
            }
            rooms.Add(room);
            return room;
        }

        // The words of the codes: short, easy to say out loud.
        static readonly string[] Codes = { "BOLT", "WATT", "FUSE", "SPARK", "ARENA", "CROWD", "PUNCH", "GLOVE", "LIGHT", "CABLE", "VOLT", "BRAWL", "TITLE", "ROUND", "STAGE", "POWER", "MOTOR", "RELAY", "SURGE", "CHAMP" };

        void Sit(Room room, Client c)
        {
            c.room = room;
            c.pick.ready = false;
            room.seats.Add(new Seat { c = c, name = c.name, team = -1 });
            room.seats[room.seats.Count - 1].team = FreeTeam(room);
        }

        static int FreeTeam(Room room)
        {
            if (!Net.Teams(room.mode)) return -1;
            return room.seats.FindAll(s => s.team == 0).Count < Net.Players(room.mode) / 2 ? 0 : 1;
        }

        void Leave(Client c, double now)
        {
            c.searching = false;
            queue.Remove(c);
            var room = c.room;
            c.room = null;
            if (room == null) return;
            int i = room.seats.FindIndex(s => s.c == c);
            if (i < 0) return;
            if (room.Playing)
            {
                var s = room.seats[i];
                s.c = null;
                s.gone = s.known; // (out of the match from the first tick nobody has an input of theirs for)
                if (room.host == i) NextHost(room);
                Finish(room, now);
            }
            else
            {
                room.seats.RemoveAt(i);
                if (room.host > i) room.host--;
                else if (room.host == i) room.host = 0;
                foreach (var s in room.seats) if (s.c != null) s.c.pick.ready = false;
                if (room.quick && room.seats.Count > 0) Break(room);
            }
            if (!room.seats.Exists(s => s.c != null)) rooms.Remove(room);
        }

        static void NextHost(Room room)
        {
            int h = room.seats.FindIndex(s => s.c != null);
            room.host = Math.Max(0, h);
        }

        // A found match someone walked out of before it began: the others are back in the search, first in line.
        void Break(Room room)
        {
            foreach (var s in room.seats.ToArray())
            {
                if (s.c == null) continue;
                s.c.room = null;
                s.c.searching = true;
                queue.Insert(0, s.c);
            }
            room.seats.Clear();
            rooms.Remove(room);
        }

        void Drop(Client c, double now)
        {
            Leave(c, now);
            clients.Remove(c.session);
            byAddress.Remove(c.at);
        }

        // The one in charge has made the match (NetSetup); the server gives it its number and its delay.
        string Start(Client c, ref NetReader r, double now)
        {
            var s = NetSetup.Read(ref r);
            var room = c.room;
            if (room == null || !r.ok || room.Playing || room.seats[room.host].c != c) return "bad";
            if (room.seats.Count != Net.Players(room.mode) || s.players.Count != room.seats.Count) return "waiting";
            foreach (var x in room.seats) if (!x.c.pick.ready && !(room.quick && now >= room.startBy)) return "waiting";
            if (Net.Teams(room.mode) && room.seats.FindAll(x => x.team == 0).Count != room.seats.Count / 2) return "teams";
            // (who plays whom is the server's to say, whatever the packet had)
            double slowest = 0;
            for (int i = 0; i < room.seats.Count; i++)
            {
                s.players[i].name = room.seats[i].name = room.seats[i].c.name;
                s.players[i].team = room.seats[i].team;
                slowest = Math.Max(slowest, room.seats[i].c.rtt);
            }
            // the best rounds of a ladder are all by the same rules
            if (room.ranked) { s.stocks = 3; s.timeBattle = false; s.timeLimit = 420; s.items = 0; s.hazards = false; s.launchRate = 1; s.surgeRate = 1; s.surge = true; s.supers = true; }
            s.match = ++room.match;
            s.delay = slowest < 0.05 ? 2 : slowest < 0.11 ? 3 : 4;
            room.setup = s;
            room.go = room.apart = false;
            room.endBy = 0;
            room.since = now;
            foreach (var x in room.seats)
            {
                x.loaded = x.resulted = false;
                x.winner = -9;
                x.change = 0;
                x.rank = x.c.rank;
                x.known = s.delay;
                x.gone = -1;
                x.tick = 0;
                x.tickAt = now;
                x.digests.Clear();
                for (int i = 0; i < s.delay; i++) x.inputs[i] = InputFrame.Neutral;
                for (int i = 0; i < 4; i++) x.has[i] = s.delay;
            }
            return "";
        }

        // Everyone still there has said how it ended (or nobody is left to): the room is a lobby again.
        void Finish(Room room, double now)
        {
            if (!room.Playing) return;
            var here = room.seats.FindAll(s => s.c != null);
            if (here.Exists(s => s.resulted) && room.endBy <= 0) room.endBy = now + 12; // (one who says nothing isn't waited for forever)
            if (here.Exists(s => !s.resulted) && !(room.endBy > 0 && now >= room.endBy)) return;
            here.RemoveAll(s => !s.resulted);
            if (room.ranked && room.go && !room.apart && here.Count > 0)
            {
                int w = here[0].winner;
                if (w >= 0 && here.TrueForAll(s => s.winner == w)) Rate(room, w);
            }
            room.setup = null;
            room.go = false;
            room.since = now;
            room.seats.RemoveAll(s => s.c == null);
            room.host = 0;
            foreach (var s in room.seats) s.c.pick.ready = false;
            if (room.quick)
            {
                // (a found match is over with: back to the search page, with what it did to their rank)
                foreach (var s in room.seats) { s.c.room = null; s.c.change = s.change; }
                room.seats.Clear();
                rooms.Remove(room);
            }
        }

        // Elo, a team as its players' average. `winner`: the seat that won, or the team in a team match.
        void Rate(Room room, int winner)
        {
            bool teams = Net.Teams(room.mode);
            int m = (int)room.mode;
            double win = 0, lose = 0;
            int nw = 0, nl = 0;
            bool Won(int i) => teams ? room.seats[i].team == winner : i == winner;
            var entries = new LadderEntry[room.seats.Count];
            for (int i = 0; i < room.seats.Count; i++)
            {
                entries[i] = room.seats[i].rank;
                if (entries[i] == null) return;
                if (Won(i)) { win += entries[i].rating[m]; nw++; }
                else { lose += entries[i].rating[m]; nl++; }
            }
            if (nw == 0 || nl == 0) return;
            double expected = 1 / (1 + Math.Pow(10, (lose / nl - win / nw) / 400));
            for (int i = 0; i < room.seats.Count; i++)
            {
                var e = entries[i];
                double k = e.wins[m] + e.losses[m] < 10 ? 56 : 28; // (a newcomer finds their place sooner)
                int d = Math.Max(1, (int)Math.Round(k * (1 - expected)));
                if (Won(i)) { e.rating[m] += d; e.wins[m]++; room.seats[i].change = d; }
                else { d = Math.Min(d, e.rating[m] - 100); e.rating[m] -= d; e.losses[m]++; room.seats[i].change = -d; }
                ladder.Put(e);
            }
        }

        // ---------------------------------------------------------------- the match

        void Input(Client c, ref NetReader r, double now)
        {
            int match = r.U16();
            double stamp = r.F64();
            double rtt = r.U16() / 1000.0;
            int tick = r.I32(), first = r.I32(), count = r.U8();
            var room = c.room;
            if (!r.ok || room == null || !room.Playing || match != room.match || count > 64) return;
            int me = room.seats.FindIndex(s => s.c == c);
            var seat = room.seats[me];
            c.stamp = stamp;
            c.stampAt = now;
            if (rtt > 0) c.rtt = rtt;
            room.fresh = true; // (nothing new in it either: they're waiting for something that was lost)
            for (int i = 0; i < count; i++)
            {
                var f = NetInput.Read(ref r);
                if (!r.ok) return;
                if (first + i != seat.known || !room.go) continue;
                // (never further ahead than the ring can hold for the one furthest behind)
                int behind = seat.known;
                foreach (var s in room.seats) if (s.c != null && s != seat) behind = Math.Min(behind, s.has[me]);
                if (seat.known - behind >= InputRing - 8) break;
                seat.inputs[seat.known % InputRing] = f;
                seat.known++;
            }
            for (int p = 0; p < room.seats.Count; p++)
            {
                int h = r.I32();
                if (r.ok && h > seat.has[p] && h <= room.seats[p].known) seat.has[p] = h;
            }
            int dt = r.I32();
            ulong digest = r.U64();
            if (!r.ok) return;
            if (tick >= seat.tick) { seat.tick = tick; seat.tickAt = now; }
            if (dt > 0 && !room.apart && !seat.digests.ContainsKey(dt))
            {
                seat.digests[dt] = digest;
                foreach (var s in room.seats) if (s != seat && s.digests.TryGetValue(dt, out var d) && d != digest) room.apart = true;
                if (seat.digests.Count > 20) seat.digests.Remove(dt - 20 * Rollback.DigestEvery);
            }
        }

        void SendFrames(Room room, double now)
        {
            room.fresh = false;
            for (int me = 0; me < room.seats.Count; me++)
            {
                var seat = room.seats[me];
                if (seat.c == null) continue;
                var w = NetMsg.Begin(NetMsg.Frame);
                w.U16(room.match);
                Echo(w, seat.c, now);
                w.Bool(room.apart);
                w.U8(room.seats.Count);
                for (int p = 0; p < room.seats.Count; p++)
                {
                    var s = room.seats[p];
                    w.I32(s.gone);
                    // where they are now, as well as can be told: their last word, and how old it is
                    double at = s.tick + (now - s.tickAt + (s.c != null ? s.c.rtt / 2 : 0)) * 60;
                    w.F64(s.c == null ? -1 : at);
                    int first = seat.has[p], n = p == me ? 0 : Math.Min(32, s.known - first);
                    w.I32(p == me ? s.known : first);
                    w.U8(n);
                    for (int i = 0; i < n; i++) NetInput.Write(w, s.inputs[(first + i) % InputRing]);
                }
                Send(seat.c.at, w);
            }
        }

        // The time they sent last, back to them (and how long it lay here): their round trip.
        static void Echo(NetWriter w, Client c, double now)
        {
            w.F64(c.stamp);
            w.F64(now - c.stampAt);
        }

        // ---------------------------------------------------------------- as time passes

        public void Tick(double now)
        {
            List<Client> quiet = null;
            foreach (var c in clients.Values) if (now - c.heard > GoneAfter + (c.room != null && c.room.Playing && !c.room.go ? 20 : 0)) (quiet ??= new List<Client>()).Add(c);
            if (quiet != null) foreach (var c in quiet) Drop(c, now);
            Match(now);
            for (int i = rooms.Count - 1; i >= 0; i--)
            {
                if (i >= rooms.Count) continue;
                var room = rooms[i];
                if (room.Playing && !room.go)
                {
                    bool all = room.seats.TrueForAll(s => s.c == null || s.loaded);
                    if (all || now - room.since > LoadWait)
                    {
                        room.go = true;
                        room.fresh = true;
                        foreach (var s in room.seats) if (s.c != null) { s.c.nextState = now; s.tickAt = now; }
                    }
                }
                if (room.Playing && room.endBy > 0 && now >= room.endBy) Finish(room, now);
                if (room.quick && !room.Playing && now > room.startBy + 6 && now > room.since + LobbyWait) Break(room); // (nobody started it)
            }
            if (now >= nextFrame)
            {
                bool any = false;
                foreach (var room in rooms) if (room.Playing && room.go && room.fresh) { SendFrames(room, now); any = true; }
                if (any) nextFrame = now + FrameEvery;
            }
            foreach (var c in clients.Values)
                if (now >= c.nextState)
                {
                    c.nextState = now + StateEvery;
                    State(c, now);
                }
        }

        // The search: the first in line gets whoever else fits (a ranked one: near their rating, further the longer they wait).
        void Match(double now)
        {
            for (int i = 0; i < queue.Count; i++)
            {
                var a = queue[i];
                int need = Net.Players(a.mode), m = (int)a.mode;
                var found = new List<Client> { a };
                for (int j = 0; j < queue.Count && found.Count < need; j++)
                {
                    var b = queue[j];
                    if (b == a || b.mode != a.mode || b.ranked != a.ranked || b.data != a.data) continue;
                    if (a.ranked && Math.Abs(a.rank.rating[m] - b.rank.rating[m]) > 80 + 12 * (now - Math.Min(a.searchSince, b.searchSince))) continue;
                    found.Add(b);
                }
                if (found.Count < need || rooms.Count >= MaxRooms) continue;
                var room = NewRoom(a.mode, a.data, now);
                room.quick = true;
                room.ranked = a.ranked;
                room.startBy = now + 20;
                if (Net.Teams(a.mode)) found.Sort((x, y) => (y.rank?.rating[m] ?? 0).CompareTo(x.rank?.rating[m] ?? 0)); // (best and last against the middle two)
                if (Net.Teams(a.mode)) found = new List<Client> { found[0], found[3], found[1], found[2] };
                foreach (var c in found)
                {
                    queue.Remove(c);
                    c.searching = false;
                    c.nextState = now;
                    Sit(room, c);
                }
                i = -1;
            }
        }

        void State(Client c, double now)
        {
            var w = NetMsg.Begin(NetMsg.State);
            Echo(w, c, now);
            w.I32(c.lastAsk);
            w.Str(c.answer);
            int season = Net.Season(utc());
            w.U16(season + 100);
            w.Bool(c.rank != null);
            if (c.rank != null)
            {
                Season(c.rank);
                for (int m = 0; m < 4; m++) { w.U16(c.rank.rating[m]); w.U16(c.rank.wins[m]); w.U16(c.rank.losses[m]); w.U16(c.rank.last[m] + 1); }
            }
            w.U8(c.change + 128);
            w.U8(c.top?.Count ?? 0);
            if (c.top != null)
            {
                w.U8(c.topMode);
                foreach (var e in c.top) { w.Str(e.name); w.U16(e.rating[c.topMode]); w.U16(e.wins[c.topMode]); w.Bool(e.id == c.id); }
            }
            var room = c.room;
            w.U8(room != null ? 2 : c.searching ? 1 : 0);
            if (room == null && c.searching)
            {
                w.U8((int)c.mode);
                w.Bool(c.ranked);
                w.U16((int)(now - c.searchSince));
                w.U8(Math.Min(255, queue.FindAll(x => x.mode == c.mode && x.ranked == c.ranked && x.data == c.data).Count));
            }
            else if (room == null)
            {
                var open = rooms.FindAll(x => x.open && !x.quick && !x.Playing && x.data == c.data && x.seats.Count < Net.Players(x.mode));
                w.U8(Math.Min(open.Count, 8));
                for (int i = 0; i < Math.Min(open.Count, 8); i++)
                {
                    w.Str(open[i].code);
                    w.U8((int)open[i].mode);
                    w.U8(open[i].seats.Count);
                    w.Str(open[i].seats[open[i].host].c?.name ?? "");
                }
            }
            else
            {
                w.Str(room.code);
                w.U8((int)room.mode);
                w.Bool(room.open);
                w.Bool(room.ranked);
                w.Bool(room.quick);
                w.U8(room.host);
                w.U8(room.quick ? (int)Math.Max(0, Math.Min(250, room.startBy - now)) : 255);
                w.U8(room.seats.FindIndex(s => s.c == c));
                w.U8(room.seats.Count);
                foreach (var s in room.seats)
                {
                    w.Str(s.name);
                    w.U8(s.team + 1);
                    w.Bool(s.c != null);
                    w.Bool(s.loaded);
                    w.U16((int)(1000 * (s.c?.rtt ?? 0)));
                    w.U16(s.c?.rank?.rating[(int)room.mode] ?? 0);
                    (s.c?.pick ?? new NetPick()).Write(w);
                }
                w.U16(room.match);
                w.U8(!room.Playing ? 0 : room.go ? 2 : 1);
                if (room.Playing) room.setup.Write(w);
            }
            Send(c.at, w);
        }

        void Send(object to, NetWriter w) => outbox.Add((to, w.ToArray()));
    }
}
