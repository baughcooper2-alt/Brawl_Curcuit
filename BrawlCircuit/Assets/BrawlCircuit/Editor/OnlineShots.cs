// =============================================================================
// OnlineShots.cs - UIShots' -onlineOnly run: a server in this process (with a made-up ladder), pretend players on it who
// play as computers over real sockets with a real connection's delay and losses, and the game itself against them.
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    // Someone at another machine.
    sealed class OnlineBot : MonoBehaviour
    {
        public NetClient net;
        public IPEndPoint at;
        public float lag = 0.03f, loss = 0.03f;     // each way
        public bool frozen;                         // (their machine has stopped for a moment)
        public int matches;
        public Func<NetClient, NetSetup> make;      // (in charge of a room: the match, as the game makes it)
        UdpLink link;
        CpuController cpu;
        double acc;
        readonly Queue<(double due, byte[] data)> coming = new Queue<(double, byte[])>(), going = new Queue<(double, byte[])>();
        static readonly System.Random Dice = new System.Random(7);

        public static OnlineBot Make(IPEndPoint at, string name, string fighters, ulong data)
        {
            var b = new GameObject("Bot " + name).AddComponent<OnlineBot>();
            b.at = at;
            b.link = new UdpLink();
            b.net = new NetClient("a pretend player called " + name) { name = name, data = data };
            b.net.mine.fighters = fighters;
            b.net.mine.skins = "1,2,3";
            return b;
        }

        void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            while (link.Take(out var d, out int n, out _))
            {
                if (Dice.NextDouble() < loss) continue;
                var c = new byte[n];
                Array.Copy(d, c, n);
                coming.Enqueue((now + lag, c));
            }
            if (frozen) return;
            while (coming.Count > 0 && coming.Peek().due <= now) { var c = coming.Dequeue().data; net.Receive(c, c.Length, now); }
            net.Tick(now);
            if (net.where == NetClient.Where.Room && net.Hosting && net.setup == null && !net.Asking("start") && net.seats.Count == Net.Players(net.mode) && net.seats.TrueForAll(s => s.pick.ready)) net.Start(make(net));
            if (net.setup != null && net.play == null)
            {
                net.Begin(SimWorld.Create(net.setup.ToConfig()));
                cpu = new CpuController(net.me, 7, (uint)net.me + 5);
                acc = 0;
            }
            if (net.play != null && net.go)
            {
                acc += Math.Min(0.1, Time.unscaledDeltaTime) * Rollback.Pace(net.ahead);
                while (net.play != null && acc >= 1 / 60.0)
                {
                    if (!net.play.CanPlay) { acc = 1 / 60.0; net.SendInputs(now); break; }
                    acc -= 1 / 60.0;
                    net.PlayTick(cpu.Think(net.play.world), now);
                    if (net.play.Over) { var w = net.play.world; matches++; net.Result(w.teams ? w.winnerTeam : w.winner); }
                }
            }
            foreach (var p in net.outbox) if (Dice.NextDouble() >= loss) going.Enqueue((now + lag, p));
            net.outbox.Clear();
            while (going.Count > 0 && going.Peek().due <= now) link.Send(going.Dequeue().data, at);
        }

        void OnDestroy() => link?.Dispose();
    }

    sealed class ShotLadder : ILadder
    {
        readonly Dictionary<string, LadderEntry> all = new Dictionary<string, LadderEntry>();

        public ShotLadder()
        {
            var names = new[] { "ROOK", "MOSSBANK", "TINDER", "JUNO 7", "HALFSTEP", "ORLO", "PEPPERCORN", "VESPER", "BIGWIG", "NIX", "TORRENT" };
            for (int i = 0; i < names.Length; i++)
            {
                var e = new LadderEntry { id = "x" + i, name = names[i], season = Net.Season(DateTime.UtcNow) };
                for (int m = 0; m < 4; m++) { e.rating[m] = 1612 - i * 61; e.wins[m] = 60 - i * 4; e.losses[m] = 12 + i * 2; }
                all[e.id] = e;
            }
        }

        public LadderEntry Get(string id) => all.TryGetValue(id, out var e) ? e : all[id] = new LadderEntry { id = id, season = Net.Season(DateTime.UtcNow) };
        public void Put(LadderEntry e) => all[e.id] = e;
        public List<LadderEntry> Top(int mode, int season, int n)
        {
            var l = new List<LadderEntry>();
            foreach (var e in all.Values) if (e.wins[mode] + e.losses[mode] > 0) l.Add(e);
            l.Sort((a, b) => b.rating[mode].CompareTo(a.rating[mode]));
            return l.GetRange(0, Math.Min(n, l.Count));
        }
    }

    static partial class OnlineShots
    {
        // `shot` takes a picture, `set` a field of GameUI, `call` one of its methods.
        public static IEnumerator Run(GameLoop game, GameUI ui, Func<string, IEnumerator> shot, Action<string, object> set, Action<string, object[]> call, Func<string, object> screen)
        {
            var bots = new List<OnlineBot>();
            var host = new UdpHost(new GameServer(new ShotLadder(), "BRAWL CIRCUIT", 3), 47833);
            var at = new IPEndPoint(IPAddress.Loopback, host.port);
            GameLoop.testSecret = "the picture run's own player, nobody else";
            var stocks = RulePresets.Online.stocks;
            RulePresets.Online.stocks = 1;
            CpuController mine = null;
            SimWorld mineFor = null;
            ui.OnlinePress = (w, seat) => { if (mine == null || mineFor == null || w.frame < mineFor.frame - 30) mine = new CpuController(seat, 8, 11); mineFor = w; return mine.Think(w); };
            WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);
            IEnumerator Until(Func<bool> done, float most, string what)
            {
                float t = Time.realtimeSinceStartup;
                while (!done() && Time.realtimeSinceStartup - t < most) yield return null;
                Debug.Log("[UIShots] " + what + ": " + (done() ? "yes" : "NO") + " after " + (Time.realtimeSinceStartup - t).ToString("0.0") + " s");
            }
            void Mode(int m, bool ranked) { set("onlineMode", m); set("onlineRanked", ranked); }

            set("hubTitle", false);
            call("HubGo", new[] { screen("HubOnline"), 1 });
            set("onlineTab", 0);
            game.OnlineOpen();
            yield return Wait(0.8f);
            yield return shot("online_none");
            game.Connect(at);
            yield return Until(() => game.Connected, 5, "connected");
            Mode(0, false);
            yield return Wait(1);
            yield return shot("online_find");
            Mode(0, true);
            yield return Wait(0.4f);
            yield return shot("online_find_ranked");
            set("onlineTab", 2); set("hubFocus", "otopmode");
            yield return Wait(1.2f);
            yield return shot("online_top");

            // rooms: two open ones of other people's
            var a = OnlineBot.Make(at, "ROOK", "kaiser,echo,briggs", game.DataPrint);
            var b = OnlineBot.Make(at, "JUNO 7", "grudge,duddud,kroakus", game.DataPrint);
            bots.Add(a); bots.Add(b);
            a.make = b.make = ui.OnlineSetup;
            a.net.mine.rules = "3 STOCK, 7:00, SUPERS";
            yield return Until(() => a.net.where == NetClient.Where.Idle && b.net.where == NetClient.Where.Idle, 5, "the bots are on");
            a.net.Create(NetMode.Solo, true);
            b.net.Create(NetMode.TeamSquads, true);
            set("onlineTab", 1); set("hubFocus", "ocreate");
            yield return Wait(1.5f);
            yield return shot("online_rooms");
            call("OpenTyping", new object[] { Enum.Parse(typeof(GameUI).GetNestedType("Typed", System.Reflection.BindingFlags.NonPublic), "Code"), "BOLT3" });
            yield return Wait(0.5f);
            yield return shot("online_code");
            call("OnlineBackStep", new object[0]);
            game.net.Join(a.net.code);
            yield return Until(() => game.net.where == NetClient.Where.Room, 4, "in the room");
            yield return Wait(1.2f);
            yield return shot("online_room");
            a.net.mine.ready = true;
            yield return Wait(0.8f);
            game.net.mine.ready = true;
            yield return Wait(0.15f);
            yield return shot("online_room_ready");
            yield return Until(() => game.Online && game.world != null && game.net.go, 40, "the match is on");
            yield return Wait(6);
            yield return shot("online_match");
            a.frozen = true;
            yield return Wait(1.1f);
            yield return shot("online_waiting");
            a.frozen = false;
            yield return Wait(2);
            game.paused = true;
            yield return Wait(0.4f);
            yield return shot("online_pause");
            game.paused = false;
            int deepest = 0, rewinds = 0, ticks = 0;
            bool apart = false;
            float began = Time.realtimeSinceStartup, slowest = 0;
            while (game.Online && !game.OnlineOver && Time.realtimeSinceStartup - began < 120)
            {
                if (game.net?.play is Rollback p) { deepest = p.deepest; rewinds = p.rewinds; ticks = p.tick; apart |= game.net.apart; }
                slowest = Mathf.Max(slowest, Time.unscaledDeltaTime);
                yield return null;
            }
            Debug.Log("[UIShots] online match: " + ticks + " ticks, went back " + rewinds + " times, " + deepest + " at most, came apart: " + apart + ", over: " + game.OnlineOver + ", slowest frame " + (slowest * 1000).ToString("0") + " ms");
            yield return Wait(7);
            yield return shot("online_results");
            game.OnlineBack();
            yield return Wait(1.2f);
            yield return shot("online_room_again");
            game.net.Leave();
            a.net.Leave();
            b.net.Leave();
            yield return Wait(0.8f);

            // ranked, found by searching
            Mode(0, true);
            set("onlineTab", 0);
            game.net.Search(NetMode.Solo, true);
            yield return Wait(1.6f);
            yield return shot("online_search");
            b.net.Search(NetMode.Solo, true);
            yield return Until(() => game.net.where == NetClient.Where.Room, 8, "a match was found");
            yield return Wait(1);
            yield return shot("online_found");
            game.net.mine.ready = b.net.mine.ready = true;
            yield return Until(() => game.Online && game.world != null && game.net.go, 40, "the ranked match is on");
            yield return Wait(4);
            b.net.Leave(); // (walks out: that's a win)
            yield return Until(() => game.OnlineOver, 12, "it's over once they've gone");
            yield return Wait(5);
            game.OnlineBack();
            yield return Wait(1.5f);
            yield return shot("online_ranked_after");

            // team squads
            var c = OnlineBot.Make(at, "HALFSTEP", "darwin,briggs,echo", game.DataPrint);
            bots.Add(c);
            c.make = ui.OnlineSetup;
            set("onlineTeam", new List<string> { "duddud", "kroakus", "darwin" });
            game.net.Create(NetMode.TeamSquads, false);
            yield return Until(() => game.net.where == NetClient.Where.Room && c.net.where == NetClient.Where.Idle, 5, "a room of our own");
            foreach (var x in bots) x.net.Join(game.net.code);
            yield return Until(() => game.net.seats.Count == 4, 5, "all four in it");
            yield return Wait(1);
            yield return shot("online_squads_room");
            foreach (var x in bots) x.net.mine.ready = true;
            game.net.mine.ready = true;
            yield return Until(() => game.Online && game.world != null && game.net.go, 60, "team squads is on");
            yield return Wait(5);
            yield return shot("online_squads_match");
            yield return Until(() => game.world == null || game.world.fighters.Exists(f => f.squadAt > 0 && f.IsActive), 90, "the next one came in");
            slowest = 0;
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 2;) { slowest = Mathf.Max(slowest, Time.unscaledDeltaTime); yield return null; }
            Debug.Log("[UIShots] the frame a new fighter came in on: " + (slowest * 1000).ToString("0") + " ms at most");
            yield return shot("online_squads_next");
            if (game.net?.play is Rollback q) Debug.Log("[UIShots] team squads: " + q.tick + " ticks, went back " + q.rewinds + " times, " + q.deepest + " at most, came apart: " + game.net.apart);
            game.LeaveOnline();
            yield return Wait(1);
            yield return shot("online_left");

            RulePresets.Online.stocks = stocks;
            ui.OnlinePress = null;
            foreach (var x in bots) UnityEngine.Object.Destroy(x.gameObject);
            game.Disconnect();
            host.Dispose();
            GameLoop.testSecret = null;
        }
    }
}
