// =============================================================================
// GameLoop.Online.cs - online play in the game: the connection (Sim/Net/NetClient.cs over a UdpLink), the server it goes to,
// and the match played through Rollback. The menus are GameUI.Online.cs; docs/ONLINE.md says how the whole of it works.
//
// Which server: the one typed in by the player, else data/online.json's. With neither, the first one found on this network;
// with none there either, making a room starts one here (UdpHost) that others on the network find by themselves.
// =============================================================================
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameLoop
    {
        const string ServerKey = "bc.online.server", SecretKey = "bc.online.secret";
        const float FindEvery = 1.5f;

        public NetClient net { get; private set; }       // null: not connected, not trying
        public UdpHost hosting { get; private set; }     // the server this game runs for its network
        public FindServers finding { get; private set; } // looking round the network
        public bool Connected => net != null && net.where != NetClient.Where.Greeting && net.where != NetClient.Where.Lost;
        public bool Online => online != null;            // a match of it is on (played, or its results up)
        public bool OnlineOver => onlineOver;
        public int OnlineSeat => onlineSeat;
        public bool OnlineWaiting => online != null && !onlineOver && !NetCan; // (for the others: still loading, or too far behind)
        bool NetCan => onlineOver || net?.play != null && net.go && net.play.CanPlay;
        double NetPace => net == null || onlineOver ? 1 : Rollback.Pace(net.ahead);
        public string onlineTrouble = "";                // why the last connection or match ended
        public static string testSecret;                 // (picture runs: a player of their own)

        UdpLink link;
        IPEndPoint serverAt;
        Task<IPEndPoint> resolving;
        float connectSince, nextFind, lastSent;
        NetSetup online;                                 // the match on now
        bool onlineOver;
        int onlineSeat, kept;                            // kept: ticks written into the recording
        string[][] squadSkins;
        List<PlayerSetup> before;                        // the versus setup, put back after
        string beforeStage, beforeLayout;
        bool beforeBf, beforeTeams;
        double Now => Time.realtimeSinceStartupAsDouble;

        // The server's address: what the player typed, else the game's own ("" none).
        public string ServerAddress
        {
            get { var s = PlayerPrefs.GetString(ServerKey, ""); return s.Length > 0 ? s : OnlineFile.Server; }
            set { PlayerPrefs.SetString(ServerKey, value ?? ""); PlayerPrefs.Save(); Disconnect(); }
        }

        // A number only this copy of the game knows: the server tells players apart by it.
        static string Secret
        {
            get
            {
                if (testSecret != null) return testSecret;
                var s = PlayerPrefs.GetString(SecretKey, "");
                if (s.Length >= 32) return s;
                var b = new byte[24];
                using (var g = System.Security.Cryptography.RandomNumberGenerator.Create()) g.GetBytes(b);
                s = Convert.ToBase64String(b);
                PlayerPrefs.SetString(SecretKey, s);
                PlayerPrefs.Save();
                return s;
            }
        }

        // The Online page is up: connect if there's anywhere to, and look round the network.
        public void OnlineOpen()
        {
            if (finding == null)
            {
                try { finding = new FindServers(); } catch (Exception e) { Debug.LogWarning("[BrawlCircuit] can't look round the network: " + e.Message); }
                nextFind = 0;
            }
            if (net != null || resolving != null || Time.unscaledTime - connectSince < 5) return;
            if (ServerAddress.Length > 0) Resolve(ServerAddress);
            else if (finding != null && finding.found.Count > 0) Connect(finding.found[0].at);
        }

        void Resolve(string address)
        {
            connectSince = Time.unscaledTime;
            resolving = Task.Run(() => UdpLink.Resolve(address)); // (a name can take seconds to look up)
        }

        public void Connect(IPEndPoint at)
        {
            Disconnect(true);
            try { link = new UdpLink(); }
            catch (Exception e) { onlineTrouble = "NO NETWORK"; Debug.LogWarning("[BrawlCircuit] online: " + e.Message); return; }
            serverAt = at;
            onlineTrouble = "";
            connectSince = Time.unscaledTime;
            net = new NetClient(Secret) { name = ui.OnlineName, data = DataPrint };
        }

        // A server of this game's own, for the others on the network.
        public bool HostHere()
        {
            if (hosting == null)
                for (int p = 0; p < 3 && hosting == null; p++)
                    try { hosting = new UdpHost(new GameServer(null, ui.OnlineName, Environment.TickCount), UdpLink.DefaultPort + p); }
                    catch (Exception e) { if (p == 2) Debug.LogWarning("[BrawlCircuit] can't host: " + e.Message); }
            if (hosting == null) { onlineTrouble = "THIS PC CAN'T HOST"; return false; }
            Connect(new IPEndPoint(IPAddress.Loopback, hosting.port));
            return true;
        }

        public void Disconnect(bool keepHost = false)
        {
            if (net != null && link != null)
            {
                net.Bye();
                foreach (var d in net.outbox) link.Send(d, serverAt);
            }
            link?.Dispose();
            link = null;
            net = null;
            resolving = null;
            if (!keepHost) { hosting?.Dispose(); hosting = null; }
        }

        void OnlineQuit()
        {
            Disconnect();
            finding?.Dispose();
            finding = null;
        }

        // Every frame, whatever is on the screen.
        void TickOnline()
        {
            if (finding != null)
            {
                finding.Tick();
                if (mode == Mode.Menu && ui.OnlineShown && Time.unscaledTime >= nextFind) { nextFind = Time.unscaledTime + FindEvery; finding.Ask(); }
            }
            if (resolving != null && resolving.IsCompleted)
            {
                var at = resolving.Status == TaskStatus.RanToCompletion ? resolving.Result : null;
                resolving = null;
                if (at != null) Connect(at); else onlineTrouble = "CAN'T FIND THE SERVER";
            }
            if (mode == Mode.Menu && ui.OnlineShown) ui.OnlineTick();
            if (net == null) return;
            double now = Now;
            while (link != null && link.Take(out var data, out int n, out var from)) if (from.Equals(serverAt)) net.Receive(data, n, now);
            net.Tick(now);
            if (net.play != null && !onlineOver && Time.unscaledTime - lastSent > 0.05f) { lastSent = Time.unscaledTime; net.SendInputs(now); } // (the game standing still for a moment: the others still need what they lack)
            Flush();
            if (net.where == NetClient.Where.Lost || net.where == NetClient.Where.Greeting && (net.refused.Length > 0 || Time.unscaledTime - connectSince > 6))
            {
                onlineTrouble = net.where == NetClient.Where.Lost ? "CONNECTION LOST" : net.refused == "version" ? "THE SERVER HAS ANOTHER VERSION" : net.refused == "full" ? "THE SERVER IS FULL" : "THE SERVER DOESN'T ANSWER";
                bool playing = online != null && !onlineOver;
                Disconnect();
                connectSince = Time.unscaledTime;
                if (playing) LeaveOnline("Connection lost");
                return;
            }
            // gone to another page: nobody waits for someone who isn't looking
            if (mode == Mode.Menu && online == null && startFadeAt < 0 && !ui.OnlineShown && (net.where == NetClient.Where.Searching || net.where == NetClient.Where.Room) && !net.Asking("leave")) net.Leave();
            // a match has been made: in
            if (net.setup != null && net.play == null && online == null && mode == Mode.Menu && startFadeAt < 0) EnterOnline();
            // ...and it's gone, without having ended
            if (online != null && !onlineOver && mode == Mode.Match && net.play == null) LeaveOnline("The match was called off");
            if (online != null && !onlineOver && net.apart)
            {
                net.Result(-1);
                LeaveOnline("The match lost its connection");
            }
        }

        void Flush()
        {
            if (net == null || link == null) return;
            foreach (var d in net.outbox) link.Send(d, serverAt);
            net.outbox.Clear();
        }

        // ---------------------------------------------------------------- a match

        void EnterOnline()
        {
            var s = net.setup;
            if (!s.Playable() || net.me >= s.players.Count) { onlineTrouble = "THIS GAME CAN'T PLAY THAT MATCH"; net.Leave(); return; }
            online = s;
            onlineOver = false;
            onlineSeat = net.me;
            kept = 0;
            before = new List<PlayerSetup>(players);
            (beforeStage, beforeLayout, beforeBf, beforeTeams) = (stageId, stageLayout, stageBf, teamBattle);
            Application.runInBackground = true; // (looking at another window mustn't stop the match for everybody)
            players.Clear();
            squadSkins = new string[s.players.Count][];
            for (int i = 0; i < s.players.Count; i++)
            {
                var p = s.players[i];
                squadSkins[i] = p.skins.Split(',');
                players.Add(new PlayerSetup { charId = p.charId, control = i == onlineSeat ? ui.OnlineControl : "net", tag = p.name, skin = SquadSkin(i, 0), team = Mathf.Max(0, p.team),
                                              preset = i == onlineSeat ? ui.OnlinePreset : "" });
            }
            stageId = s.stageId;
            stageBf = s.battlefield;
            stageLayout = s.layout.Length > 0 ? s.layout : null;
            teamBattle = s.players.Exists(p => p.team >= 0);
            training = devMode = showDebug = false;
            run = null;
            rolled = null;
            RequestStart();
        }

        int SquadSkin(int seat, int at) => squadSkins != null && seat < squadSkins.Length && at < squadSkins[seat].Length && int.TryParse(squadSkins[seat][at], out int k) ? Mathf.Clamp(k, 0, 40) : 0;

        // Everyone who can come in, for reading the match ahead (Roll).
        List<string> OnlineCast()
        {
            var l = new List<string>();
            foreach (var p in online.players)
                foreach (var id in (p.squad.Length > 0 ? p.squad : p.charId).Split(',')) if (!l.Contains(id)) l.Add(id);
            return l;
        }

        void LaunchOnline()
        {
            Teardown();
            rolled = null;
            reading = null;
            (matchStageId, matchBf) = (online.stageId, online.battlefield);
            presets.Clear();
            for (int i = 0; i < players.Count; i++) presets.Add(i == onlineSeat ? ControlPresets.Find(players[i].preset) : null);
            var cfg = online.ToConfig();
            Launch(cfg);
            FinishEntrances();
            entranceT = -1;
            BeginRecording(cfg);
            if (net?.setup != null) net.Begin(world); else LeaveOnline("The match was called off");
        }

        // One tick, if the others aren't too far behind. (Tick, instead of polling everyone.)
        void NetTick(bool firstTick, int tickInFrame)
        {
            if (!NetCan) return;
            if (onlineOver) // (decided: what's left of the scene plays out here alone)
            {
                var none = new InputFrame[world.PlayerCount];
                for (int i = 0; i < none.Length; i++) none[i] = InputFrame.Neutral;
                recording?.Add(none);
                RunTick(none, tickInFrame);
                return;
            }
            var play = net.play;
            var input = paused ? InputFrame.Neutral : ui.OnlinePress != null ? ui.OnlinePress(world, onlineSeat) : Poll(onlineSeat, firstTick);
            // where everybody is drawn now: if the past turns out different, they slide over instead of jumping
            int n = world.fighters.Count;
            wasX ??= new double[8];
            wasY ??= new double[8];
            for (int i = 0; i < n && i < 8; i++) { wasX[i] = world.fighters[i].x; wasY[i] = world.fighters[i].y; }
            int before = play.rewinds;
            net.PlayTick(input, Now);
            lastSent = Time.unscaledTime;
            Flush();
            if (world != play.world)
            {
                voiceLines.Carry(play.world);
                ui.Carry(world, play.world);
                world = play.world;
            }
            if (play.rewinds != before)
                for (int i = 0; i < n && i < 8 && i < fighterViews.Count; i++)
                {
                    var f = world.fighters[i];
                    var d = new Vector2((float)(wasX[i] - f.prevX), (float)(wasY[i] - f.prevY));
                    if (d.sqrMagnitude > 1e-4f && d.sqrMagnitude < 90 * 90 && f.IsActive) fighterViews[i].slide += d;
                }
            world.events = new List<SimEvent>(play.events);
            if (recording != null)
            {
                for (; kept < play.Certain; kept++) recording.Add(play.Played(kept));
                if (play.Over) for (; kept < play.tick; kept++) recording.Add(play.Played(kept));
                recording.After(world);
                foreach (int g in play.goneAt) if (g != int.MaxValue) { recording = null; break; } // (someone walked out: inputs alone don't tell that)
            }
            ShowTick(tickInFrame);
            if (!play.Over) return;
            onlineOver = true;
            net.Result(world.teams ? world.winnerTeam : world.winner);
            Flush();
        }

        double[] wasX, wasY;

        // Out of it before its end (the pause menu, or the connection), back to the Online page.
        public void LeaveOnline(string why = null)
        {
            if (online == null) return;
            if (!onlineOver && why == null) net?.Leave(); // (their own choice: the others are told)
            else net?.EndMatch();
            OnlineBack();
            if (why != null) Toast(why, 4);
        }

        // The results are over: the room again, or the Online page.
        public void OnlineBack()
        {
            online = null;
            onlineOver = false;
            startFadeAt = -1;
            recording = null;
            squadSkins = null;
            QuitToMenu();
            Application.runInBackground = false;
            if (before != null)
            {
                players.Clear();
                players.AddRange(before);
                (stageId, stageLayout, stageBf, teamBattle) = (beforeStage, beforeLayout, beforeBf, beforeTeams);
                before = null;
            }
            ui.OnlineReturn();
        }
    }

    // data/online.json.
    public static class OnlineFile
    {
        static string server;
        public static string Server
        {
            get
            {
                if (server != null) return server;
                server = "";
                try
                {
                    var j = Json.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.streamingAssetsPath, "data", "online.json"))) as Dictionary<string, object>;
                    if (j != null && j.TryGetValue("server", out var s) && s is string t) server = t.Trim();
                }
                catch (Exception e) { Debug.LogWarning("[BrawlCircuit] online.json: " + e.Message); }
                return server;
            }
        }
    }
}
