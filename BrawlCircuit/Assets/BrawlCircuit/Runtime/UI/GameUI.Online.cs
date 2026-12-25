// =============================================================================
// GameUI.Online.cs - ONLINE in the menus (the connection and the match: GameLoop.Online.cs; the rules of it: Sim/Net).
//   FIND MATCH   the mode, CASUAL or RANKED with the player's rank, and the search
//   ROOMS        make a room, join one by its code or from the list, and which server to use
//   LEADERBOARD  the season's best ten in each mode
//   RULES        the rules a match this player is in charge of is played by (GameUI.RulesPanel.cs)
// In a room (made, joined or found) the page is the room: who's in it, this player's fighters, the stage, READY. The match
// starts by itself once everybody is ready. Squads bring three fighters each, who come in one after another.
// Also here: what the match's HUD adds online (the ping, who is being waited for) and in squads (who is still to come).
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static readonly int[] OnlineTabIds = { 0, 1, 2, 3 };
        static readonly string[] OnlineTabs = { "FIND MATCH", "ROOMS", "LEADERBOARD", "RULES" };
        const int OnlineRulesTab = 3;
        static readonly string[] OnlineModes = { "SOLO", "TEAMS", "SQUADS", "TEAM SQUADS" };
        static readonly string[] OnlineIcons = { "solo", "teams", "squads", "team-squads" };
        static readonly string[] OnlineSizes = { "1 VS 1", "2 VS 2", "1 VS 1, 3 FIGHTERS EACH", "2 VS 2, 3 FIGHTERS EACH" };
        const string TeamKey = "bc.online.team", ModeKey = "bc.online.mode", RankedKey = "bc.online.ranked", OpenKey = "bc.online.open";

        int onlineTab, onlineMode = -1, onlineSlot, onlineStage = -1, onlineTopAsked = -1;
        bool onlineRanked, onlineOpen = true;
        List<string> onlineTeam;                // three fighters: the first alone in SOLO and TEAMS
        NetMode onlineRoomMode;
        string onlineErrorSaid = "", onlineCodeWanted;
        bool onlineCreate;                      // a room to make as soon as the server answers
        float onlineChangeAt = -100;            // a ranked match just moved the rank
        int onlineChange;
        float onlineRoomAt;

        enum Typed { Nothing, Code, Address, Name }
        Typed netTyped;
        readonly TagMenu netText = new TagMenu();

        public Func<SimWorld, int, InputFrame> OnlinePress; // (picture runs: what this player presses)
        public bool OnlineShown => screen == Screen.HubOnline;
        public string OnlineName => PickTag(0).Length > 0 ? PickTag(0) : "PLAYER";
        public string OnlineControl => LeadControl();
        public string OnlinePreset => PickTag(0);

        bool OnlineRoom => screen == Screen.HubOnline && game.net != null && game.net.where == NetClient.Where.Room;
        bool OnlineSearching => screen == Screen.HubOnline && game.net != null && game.net.where == NetClient.Where.Searching;
        bool OnlineModal => screen == Screen.HubOnline && (netTyped != Typed.Nothing || OnlineSearching);

        List<string> OnlineTeam()
        {
            var all = HubRoster();
            if (onlineTeam == null) onlineTeam = new List<string>(PlayerPrefs.GetString(TeamKey, "").Split(','));
            onlineTeam.RemoveAll(id => !all.Contains(id));
            if (onlineTeam.Count == 0 && all.Contains(HomeFighter())) onlineTeam.Add(HomeFighter());
            foreach (var id in all) if (onlineTeam.Count < Net.SquadSize && !onlineTeam.Contains(id)) onlineTeam.Add(id);
            while (onlineTeam.Count > Net.SquadSize) onlineTeam.RemoveAt(onlineTeam.Count - 1);
            return onlineTeam;
        }

        // Back from a match.
        public void OnlineReturn()
        {
            screen = Screen.HubOnline;
            hubFocus = null;
            hubSpots.Clear();
            onlineRoomAt = Time.unscaledTime;
            if (game.net != null && game.net.ranked) onlineChangeAt = Time.unscaledTime;
        }

        static string OnlineSays(string error) => error switch
        {
            "nocode" => "No room with that code",
            "full" => "That room is full",
            "playing" => "They're in a match: try again after it",
            "version" => "That room has another version of the game",
            "toomany" => "Too many players for that",
            "noladder" => "Ranked needs the game's own server",
            "teams" => "Each team needs the same number of players",
            "waiting" => "",
            _ => error.Length > 0 ? "The server said no" : "",
        };

        // Every frame the page is up (GameLoop.TickOnline).
        public void OnlineTick()
        {
            if (onlineMode < 0)
            {
                onlineMode = Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, 0), 0, 3);
                onlineRanked = PlayerPrefs.GetInt(RankedKey, 0) == 1;
                onlineOpen = PlayerPrefs.GetInt(OpenKey, 1) == 1;
            }
            game.OnlineOpen();
            var net = game.net;
            if (net == null || !game.Connected) return;
            if (onlineCreate) { onlineCreate = false; net.Create((NetMode)onlineMode, onlineOpen); }
            if (onlineCodeWanted != null) { net.Join(onlineCodeWanted); onlineCodeWanted = null; }
            if (net.error != onlineErrorSaid)
            {
                onlineErrorSaid = net.error;
                if (OnlineSays(net.error) is var says && says.Length > 0) { game.Toast(says, 3); HubSfx("error", 0.6f); }
            }
            if (net.change != 0 && net.change != onlineChange) onlineChangeAt = Time.unscaledTime;
            onlineChange = net.change;
            net.name = OnlineName;
            if (net.where != NetClient.Where.Room) { onlineRoomAt = Time.unscaledTime; return; }
            if (net.mode != onlineRoomMode) { onlineRoomMode = net.mode; net.mine.ready = false; onlineSlot = 0; }
            var preset = ControlPresets.Find(OnlinePreset);
            var team = OnlineTeam();
            int n = Net.Squads(net.mode) ? Net.SquadSize : 1;
            var skins = new List<string>();
            for (int i = 0; i < n; i++) skins.Add(CustomAlt(team[i]).ToString());
            net.mine.fighters = string.Join(",", team.GetRange(0, n));
            net.mine.skins = string.Join(",", skins);
            net.mine.tapJump = preset != null && preset.tapJump;
            net.mine.cStickTilt = preset != null && preset.CStickTilt;
            var st = QuickStages(false);
            net.mine.stage = onlineStage < 0 || onlineStage >= st.Count ? "random" : st[onlineStage];
            net.mine.rules = RulePresets.Online.Summary.Replace(" · ", ", ");
            // the one in charge starts it: everybody is ready, or a found match's time is up
            if (!net.Hosting || net.setup != null || net.Asking("start") || net.seats.Count < Net.Players(net.mode)) return;
            if (net.seats.TrueForAll(s => s.pick.ready) || net.quick && net.startIn == 0) net.Start(OnlineSetup(net));
        }

        // The match, from what everybody picked and this player's rules.
        public NetSetup OnlineSetup(NetClient net)
        {
            var r = net.ranked ? new MatchRules() : RulePresets.Online;
            var st = QuickStages(false);
            var s = new NetSetup
            {
                seed = (uint)Environment.TickCount, stocks = r.stocks, timeBattle = r.timed, timeLimit = r.TimeLimitSeconds, surge = r.surge, supers = r.Supers, surgeRate = r.SurgeRate,
                launchRate = r.LaunchRate, movement = MatchRules.Movement, hazards = r.hazards, items = r.items,
                stageId = onlineStage >= 0 && onlineStage < st.Count ? st[onlineStage] : st[UnityEngine.Random.Range(0, st.Count)],
            };
            var all = HubRoster();
            int n = Net.Squads(net.mode) ? Net.SquadSize : 1;
            foreach (var seat in net.seats)
            {
                var ids = new List<string>(seat.pick.fighters.Split(','));
                ids.RemoveAll(id => !all.Contains(id));
                foreach (var id in all) if (ids.Count < n && !ids.Contains(id)) ids.Add(id);
                ids = ids.GetRange(0, n);
                s.players.Add(new NetSetup.Player { name = seat.name, charId = ids[0], squad = n > 1 ? string.Join(",", ids) : "", skins = seat.pick.skins, team = seat.team, tapJump = seat.pick.tapJump, cStickTilt = seat.pick.cStickTilt });
            }
            return s;
        }

        // B: out of the typing, the search, the room (false: off the page).
        bool OnlineBackStep()
        {
            if (netTyped != Typed.Nothing) { netTyped = Typed.Nothing; return true; }
            if (OnlineSearching || OnlineRoom)
            {
                if (OnlineRoom && game.net.mine.ready) { game.net.mine.ready = false; return true; } // (first not ready any more)
                game.net.Leave();
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- the page

        void DrawHubOnline()
        {
            if (onlineMode < 0) OnlineTick();
            PageShade();
            if (OnlineRoom) DrawOnlineRoom();
            else
            {
                onlineTab = TabStrip(new Rect(PageX, 176, PageW, 68), "otab", OnlineTabIds, OnlineTabs, onlineTab);
                if (onlineTab == OnlineRulesTab) DrawOnlineRules();
                else if (onlineTab == 1) DrawOnlineRooms();
                else if (onlineTab == 2) DrawOnlineTop();
                else DrawOnlineFind();
            }
            if (OnlineSearching) DrawOnlineSearch();
            if (netTyped != Typed.Nothing) DrawOnlineTyping();
        }

        // Where the connection stands, in a line: a dot, the server, the ping.
        void OnlineLine(Rect r)
        {
            var net = game.net;
            bool there = game.Connected, trying = !there && (net != null || game.onlineTrouble.Length == 0 && game.ServerAddress.Length > 0);
            string says = there ? "CONNECTED TO " + net.serverName.ToUpperInvariant() + (net.rtt > 0 ? "   " + Mathf.Max(1, Mathf.RoundToInt((float)net.rtt * 1000)) + " MS" : "")
                : trying ? "CONNECTING" : game.onlineTrouble.Length > 0 ? game.onlineTrouble : "NO SERVER YET: MAKE A ROOM TO PLAY ON THIS NETWORK";
            Circle(new Vector2(r.x + 16, r.center.y), 9, there ? HReady : trying ? LAmber : HCoral);
            FitText(new Rect(r.x + 40, r.y, r.width - 50, r.height), says, 34, HSilver, TextAnchor.MiddleLeft, false);
        }

        void DrawOnlineFind()
        {
            for (int i = 0; i < 4; i++)
            {
                string id = "online" + i;
                var r = new Rect(PageX + 16 + i % 2 * 534, 266 + i / 2 * 166, 514, 150);
                bool press = HubItem(id, r), chosen = onlineMode == i;
                float f = LFocusAmt(id);
                int mode = i;
                ScaledAbout(r.center, Mathf.Lerp(1, 1.02f, f) * HubSquish(id), () =>
                {
                    CustPlate(r, f, TileLean);
                    var block = new Rect(r.x, r.y, 140, r.height);
                    Slant(block, TileLean, chosen ? LAmber : LCobalt);
                    HTex(new Rect(block.center.x - 42, block.center.y - 42, 84, 84), KitIcon(OnlineIcons[mode], true), chosen ? TileInk : Color.white, ScaleMode.ScaleToFit);
                    FitText(new Rect(r.x + 164, r.y + 14, r.width - 260, 76), OnlineModes[mode], 66, Color.white, TextAnchor.MiddleLeft);
                    FitText(new Rect(r.x + 156, r.y + 92, r.width - 190, 40), OnlineSizes[mode], 32, HSilver, TextAnchor.MiddleLeft, false);
                    if (chosen) CustCheck(new Rect(r.xMax - 78, r.y + 14, 58, 36));
                });
                if (press) { onlineMode = i; PlayerPrefs.SetInt(ModeKey, i); HubSfx("menu_select"); }
            }
            for (int i = 0; i < 2; i++)
            {
                string id = "orank" + i;
                var r = new Rect(PageX + 16 + i * 534, 604, 514, 78);
                bool press = HubItem(id, r), on = onlineRanked == (i == 1);
                float f = LFocusAmt(id);
                int k = i;
                ScaledAbout(r.center, Mathf.Lerp(1, 1.02f, f) * HubSquish(id), () =>
                {
                    CustPlate(r, f, CardLean);
                    if (on) Slant(r, CardLean, LAmber);
                    HText(r, k == 0 ? "CASUAL" : "RANKED", 54, on ? TileInk : Color.white, TextAnchor.MiddleCenter, !on);
                });
                if (press) { onlineRanked = i == 1; PlayerPrefs.SetInt(RankedKey, i); HubSfx("menu_select"); }
            }
            var plate = new Rect(PageX + 16, 702, PageW - 32, 92);
            Slant(plate, CardLean, A(Hex("#081A33"), 0.9f));
            var net = game.net;
            if (onlineRanked && game.Connected && net.ladder) RankLine(plate, onlineMode);
            else if (onlineRanked && game.Connected) FitText(Inset(plate, 0.04f, 0.1f), "RANKED NEEDS THE GAME'S OWN SERVER", 40, HSilver, TextAnchor.MiddleCenter, false);
            else OnlineLine(Inset(plate, 0.03f, 0.1f));
            bool can = game.Connected && (!onlineRanked || net.ladder);
            var b = new Rect(PageX + 16, 814, PageW - 32, 120);
            if (BigButton("find", b, "FIND MATCH", can, 84))
            {
                if (can) { HubSfx("pick_ready"); net.Search((NetMode)onlineMode, onlineRanked); }
                else { HubSfx("error", 0.6f); game.Toast(game.Connected ? "Ranked needs the game's own server" : "Not connected: a room on this network works without a server", 3); }
            }
        }

        static readonly Color[] RankColors = { new Color(0.55f, 0.62f, 0.74f), new Color(0.80f, 0.50f, 0.28f), new Color(0.80f, 0.85f, 0.92f), new Color(1f, 0.79f, 0.24f), new Color(0.35f, 0.86f, 1f), new Color(1f, 0.42f, 0.72f) };

        // A rank's badge: a bolt on a tilted plate, more of a frame the higher it is.
        void RankBadge(Vector2 c, float rad, int rank)
        {
            var col = RankColors[Mathf.Clamp(rank, 0, RankColors.Length - 1)];
            void Tilted(float r, Color k) { var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, 45), Vector3.one); HTex(new Rect(-r, -r, r * 2, r * 2), Tex(Color.white), k); GUI.matrix = m; }
            if (rank >= 4) Tilted(rad * 0.86f, A(col, 0.4f));
            Tilted(rad * 0.74f, Color.Lerp(col, Color.black, 0.45f));
            Tilted(rad * 0.64f, col);
            Tilted(rad * 0.50f, Color.Lerp(col, Color.black, 0.6f));
            HTex(new Rect(c.x - rad * 0.5f, c.y - rad * 0.5f, rad, rad), KitIcon("lightning", true), Color.Lerp(col, Color.white, 0.6f), ScaleMode.ScaleToFit);
        }

        // The player's rank in a mode: the badge, its name, how far up it they are, the rating, what the last match did.
        void RankLine(Rect r, int mode)
        {
            var net = game.net;
            int rating = net.rating[mode], rank = Net.Rank(rating);
            RankBadge(new Vector2(r.x + 70, r.center.y), 46, rank);
            FitText(new Rect(r.x + 132, r.y + 4, 330, 56), Net.Ranks[rank], 52, RankColors[rank], TextAnchor.MiddleLeft);
            var bar = new Rect(r.x + 128, r.y + 66, 330, 12);
            Slant(bar, CardLean, A(HMuted, 0.35f));
            Slant(new Rect(bar.x, bar.y, bar.width * (float)Net.Rung(rating), bar.height), CardLean, RankColors[rank]);
            HText(new Rect(r.x + 490, r.y, 150, r.height), rating.ToString(), 60, Color.white);
            float since = Time.unscaledTime - onlineChangeAt;
            if (net.change != 0 && since < 12) FitText(new Rect(r.x + 634, r.y, 100, r.height), (net.change > 0 ? "+" : "") + net.change, 50, net.change > 0 ? HReady : HCoral, TextAnchor.MiddleCenter);
            FitText(new Rect(r.xMax - 300, r.y + 6, 270, 44), net.wins[mode] + " W   " + net.losses[mode] + " L", 40, Color.white, TextAnchor.MiddleRight, false);
            FitText(new Rect(r.xMax - 316, r.y + 48, 270, 34), Net.SeasonName(net.season), 28, HSilver, TextAnchor.MiddleRight, false);
        }

        // ---------------------------------------------------------------- the search

        void DrawOnlineSearch()
        {
            var net = game.net;
            HTex(new Rect(-960, -540, 3840, 2160), Tex(Color.white), new Color(0.01f, 0.03f, 0.08f, 0.72f));
            var r = new Rect(470, 300, 980, 440);
            Slant(new Rect(r.x + 14, r.y + 16, r.width, r.height), CardLean, new Color(0, 0.02f, 0.08f, 0.5f));
            Slant(Grow(r, 4), CardLean, LCyan);
            Slant(r, CardLean, Hex("#081A33"));
            HText(new Rect(r.x, r.y + 26, r.width, 96), "LOOKING FOR PLAYERS", 86, Color.white);
            int need = Net.Players(net.searchMode), here = Mathf.Clamp(net.searchCount, 1, need);
            float w = 120, x0 = r.center.x - (need * w + (need - 1) * 16) / 2;
            for (int i = 0; i < need; i++)
            {
                var s = new Rect(x0 + i * (w + 16), r.y + 140, w, 84);
                bool on = i < here;
                float beat = !on && !LCalm ? 0.12f + 0.12f * Mathf.Sin(Time.unscaledTime * 5 - i) : 0.12f;
                Slant(Grow(s, 2), CardLean, on ? Color.white : A(LCyan, 0.5f));
                Slant(s, CardLean, on ? LAmber : A(LCyan, beat));
                if (on) HTex(new Rect(s.center.x - 28, s.center.y - 28, 56, 56), KitIcon("solo", true), TileInk, ScaleMode.ScaleToFit);
            }
            HText(new Rect(r.x, r.y + 236, r.width, 50), OnlineModes[(int)net.searchMode] + "   " + (net.searchRanked ? "RANKED" : "CASUAL") + "   " + net.searchSeconds / 60 + ":" + (net.searchSeconds % 60).ToString("00"), 44, HSilver, TextAnchor.MiddleCenter, false);
            if (BigButton("modalStop", new Rect(r.center.x - 200, r.y + 312, 400, 96), "CANCEL", false, 60)) { HubSfx("menu_back", 0.6f); net.Leave(); }
        }

        // ---------------------------------------------------------------- rooms

        void DrawOnlineRooms()
        {
            var net = game.net;
            float w = (PageW - 52) / 2;
            if (BigButton("ocreate", new Rect(PageX + 16, 266, w, 118), "MAKE A ROOM", true, 70))
            {
                HubSfx("menu_select");
                if (game.Connected) net.Create((NetMode)onlineMode, onlineOpen);
                else if (game.HostHere()) onlineCreate = true;
                else game.Toast("This PC can't host: is another copy of the game open?", 3);
            }
            if (BigButton("ojoin", new Rect(PageX + 36 + w, 266, w, 118), "ENTER A CODE", false, 70)) OpenTyping(Typed.Code, "");
            int d = SettingRow("omode", new Rect(PageX + 16, 406, PageW - 32, 56), null, "MODE", OnlineModes[Mathf.Max(0, onlineMode)]);
            if (d != 0) { onlineMode = (onlineMode + d + 4) % 4; PlayerPrefs.SetInt(ModeKey, onlineMode); }
            if (SettingRow("oopen", new Rect(PageX + 16, 472, PageW - 32, 56), null, "SHOW IT IN THE LIST", onlineOpen ? "YES" : "NO", onlineOpen ? 1 : 0) != 0) { onlineOpen = !onlineOpen; PlayerPrefs.SetInt(OpenKey, onlineOpen ? 1 : 0); }

            // the list: rooms on the server, then other games on this network with a server of their own
            float y = 548;
            int shown = 0;
            if (net != null)
                foreach (var o in net.open)
                {
                    if (shown >= 4) break;
                    if (RoomRow("oroom" + shown, new Rect(PageX + 16, y, PageW - 32, 58), o.host, OnlineModes[(int)o.mode], o.players + "/" + Net.Players(o.mode))) { HubSfx("menu_select"); net.Join(o.code); }
                    y += 66;
                    shown++;
                }
            if (game.finding != null)
                foreach (var (at, name) in game.finding.found.ToArray())
                {
                    if (shown >= 4) break;
                    if (game.hosting != null && at.Port == game.hosting.port || game.Connected && net.serverName == name) continue;
                    if (RoomRow("ohere" + shown, new Rect(PageX + 16, y, PageW - 32, 58), name, "ON THIS NETWORK", "")) { HubSfx("menu_select"); game.Connect(at); }
                    y += 66;
                    shown++;
                }
            if (shown == 0) HText(new Rect(PageX + 16, 600, PageW - 32, 120), "NO OPEN ROOMS", 48, HMuted);
            OnlineLine(new Rect(PageX + 24, 820, PageW - 48, 44));
            string at0 = PlayerPrefs.GetString("bc.online.server", "");
            if (SettingButton("oserver", new Rect(PageX + 16, 872, PageW - 32, 58), "SERVER", at0.Length > 0 ? at0.ToUpperInvariant() : "AUTOMATIC")) OpenTyping(Typed.Address, at0.ToUpperInvariant());
        }

        bool RoomRow(string id, Rect r, string host, string mode, string count)
        {
            bool press = HubItem(id, r);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.012f, f) * HubSquish(id), () =>
            {
                CustPlate(r, f, CardLean);
                FitText(new Rect(r.x + 34, r.y, 380, r.height), host, 42, Color.white, TextAnchor.MiddleLeft);
                FitText(new Rect(r.x + 430, r.y, 380, r.height), mode, 36, HSilver, TextAnchor.MiddleLeft, false);
                FitText(new Rect(r.xMax - 230, r.y, 90, r.height), count, 42, Color.white, TextAnchor.MiddleCenter);
                HText(new Rect(r.xMax - 140, r.y, 110, r.height), "JOIN", 40, f > 0.5f ? LAmber : LCyan, TextAnchor.MiddleRight);
            });
            return press;
        }

        // A row that opens something: its name and what it is now.
        bool SettingButton(string id, Rect r, string name, string value)
        {
            bool press = HubItem(id, r);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.012f, f) * HubSquish(id), () =>
            {
                CustPlate(r, f, CardLean);
                HText(new Rect(r.x + 34, r.y, 300, r.height), name, 38, Color.white, TextAnchor.MiddleLeft);
                FitText(new Rect(r.x + 340, r.y, r.width - 380, r.height), value, 38, f > 0.5f ? LAmber : LCyan, TextAnchor.MiddleRight);
            });
            return press;
        }

        // ---------------------------------------------------------------- the room

        void DrawOnlineRoom()
        {
            var net = game.net;
            float now = Time.unscaledTime;
            var head = new Rect(PageX + 16, 52, PageW - 32, 112);
            Slant(Grow(head, 3), CardLean, LCyan);
            Slant(head, CardLean, Hex("#081A33"));
            var tag = new Rect(head.x, head.y, 420, head.height);
            Slant(tag, CardLean, LAmber);
            FitText(Inset(tag, 0.08f, 0.06f), net.quick ? "MATCH FOUND" : net.code, 88, TileInk, TextAnchor.MiddleCenter, false);
            FitText(new Rect(tag.xMax + 30, head.y, 430, head.height), OnlineModes[(int)net.mode], 72, Color.white, TextAnchor.MiddleLeft);
            if (net.startIn >= 0) HText(new Rect(head.xMax - 160, head.y, 130, head.height), net.startIn.ToString(), 92, net.startIn <= 5 ? HCoral : Color.white);

            int need = Net.Players(net.mode);
            float rh = need == 2 ? 180 : 86, gap = need == 2 ? 16 : 10, y = 186;
            for (int i = 0; i < need; i++, y += rh + gap)
                SeatRow(new Rect(PageX + 16, y, PageW - 32, rh), i < net.seats.Count ? net.seats[i] : null, i, net);

            // this player's fighters
            var ids = HubRoster();
            var team = OnlineTeam();
            bool squads = Net.Squads(net.mode);
            const float g = 10, py = 584, ph = 132;
            float pw = (PageW - 44 - g * (ids.Count - 1)) / ids.Count;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = "op" + i, who = ids[i];
                var r = new Rect(PageX + 22 + i * (pw + g), py, pw, ph);
                bool press = HubItem(id, r);
                int at = team.IndexOf(who);
                bool on = squads ? at >= 0 : at == 0;
                float f = LFocusAmt(id);
                ScaledAbout(r.center, Mathf.Lerp(1, 1.04f, f) * HubSquish(id), () =>
                {
                    Slant(Grow(r, Mathf.Lerp(2, 5, f)), TileLean, on ? LAmber : Color.Lerp(A(LCyan, 0.7f), Color.white, f));
                    Slant(r, TileLean, on ? Hex("#134382") : Hex("#0D2547"));
                    HTex(new Rect(r.center.x - 48, r.y + 4, 96, 96), HubPortrait(who), Color.white, ScaleMode.ScaleToFit);
                    var band = new Rect(r.x - (r.height - 30) / 2 * TileLean, r.yMax - 30, r.width, 30);
                    Slant(band, TileLean, on ? LAmber : Hex("#07162C"));
                    FitText(new Rect(band.x + 8, band.y, band.width - 16, band.height), LastWord(FighterName(who)).ToUpperInvariant(), 26, on ? TileInk : Color.white, TextAnchor.MiddleCenter, !on);
                    if (squads && on) { var c = new Vector2(r.x + 26, r.y + 22); Circle(c, 17, LAmber); HText(new Rect(c.x - 17, c.y - 17, 34, 34), (at + 1).ToString(), 30, TileInk, TextAnchor.MiddleCenter, false); }
                });
                if (!press) continue;
                if (net.mine.ready) { HubSfx("error", 0.5f); continue; }
                HubSfx("menu_select");
                int slot = squads ? onlineSlot : 0;
                if (at >= 0) (team[at], team[slot]) = (team[slot], team[at]); else team[slot] = who;
                if (squads) onlineSlot = (onlineSlot + 1) % Net.SquadSize;
                PlayerPrefs.SetString(TeamKey, string.Join(",", team));
            }

            var st = QuickStages(false);
            var row = new Rect(PageX + 16, 736, PageW - 32, 54);
            if (net.Hosting)
            {
                int d = SettingRow("ostage", row, null, "STAGE", onlineStage < 0 || onlineStage >= st.Count ? "RANDOM" : StageName(st[onlineStage]).ToUpperInvariant());
                if (d != 0) onlineStage = (onlineStage + 1 + d + st.Count + 1) % (st.Count + 1) - 1;
            }
            else
            {
                Slant(row, CardLean, A(Hex("#0D2547"), 0.45f));
                string sid = net.host < net.seats.Count ? net.seats[net.host].pick.stage : "";
                HText(new Rect(row.x + 34, row.y, 480, row.height), "STAGE", 34, HSilver, TextAnchor.MiddleLeft, false);
                FitText(new Rect(row.xMax - 466, row.y, 440, row.height), sid.Length == 0 || sid == "random" || !GameData.Stages.ContainsKey(sid) ? "RANDOM" : StageName(sid).ToUpperInvariant(), 34, HSilver, TextAnchor.MiddleCenter, false);
            }
            row.y += 62;
            bool teams = Net.Teams(net.mode) && !net.quick, modes = net.Hosting && !net.quick;
            if (modes)
            {
                var m = row;
                if (teams) m.width -= 330;
                int d = SettingRow("oroommode", m, null, "MODE", OnlineModes[(int)net.mode]);
                if (d != 0) net.SetMode((NetMode)(((int)net.mode + d + 4) % 4));
            }
            else
            {
                string rules = net.ranked ? "3 STOCK, 7:00, SUPERS" : net.host < net.seats.Count ? net.seats[net.host].pick.rules : "";
                var t = row;
                if (teams) t.width -= 330;
                Slant(t, CardLean, A(Hex("#0D2547"), 0.45f));
                HText(new Rect(t.x + 34, t.y, 200, t.height), "RULES", 34, HSilver, TextAnchor.MiddleLeft, false);
                FitText(new Rect(t.x + 220, t.y, t.width - 250, t.height), rules, 34, HSilver, TextAnchor.MiddleRight, false);
            }
            if (teams && RulesButton("oteam", new Rect(row.xMax - 310, row.y, 310, row.height), "SWAP TEAM")) { HubSfx("menu_select"); net.mine.ready = false; net.SwapTeam(); }

            bool ready = net.mine.ready;
            if (BigButton("oready", new Rect(PageX + 16, 868, PageW - 32, 92), ready ? net.seats.Count < need ? "WAITING FOR PLAYERS" : "WAITING FOR THE OTHERS" : "READY", !ready, 66))
            {
                net.mine.ready = !ready;
                HubSfx(ready ? "menu_back" : "pick_ready", ready ? 0.6f : 1);
            }
            if (now - onlineRoomAt < 0.1f && hubFocus == null) hubFocus = "oready";
        }

        void SeatRow(Rect r, NetClient.Seat s, int i, NetClient net)
        {
            bool big = r.height > 120;
            var col = s != null && s.team >= 0 ? TeamColor(s.team) : PortColor(i);
            if (s == null)
            {
                Slant(Grow(r, 2), CardLean, A(LCyan, 0.35f));
                Slant(r, CardLean, A(Hex("#081A33"), 0.75f));
                HText(r, "OPEN SEAT", big ? 56 : 44, HMuted, TextAnchor.MiddleCenter, false);
                return;
            }
            Slant(Grow(r, 2), CardLean, s.pick.ready ? HReady : A(LCyan, 0.7f));
            Slant(r, CardLean, Hex("#0D2547"));
            Slant(new Rect(r.x, r.y, 18, r.height), CardLean, col);
            if (s.team >= 0) TeamShape(new Rect(r.x + 34, r.y + (big ? 26 : 26), 34, 34), s.team, col);
            float tx = r.x + (s.team >= 0 ? 86 : 44);
            FitText(new Rect(tx, r.y + (big ? 14 : 4), 330, big ? 66 : 48), s.name, big ? 60 : 46, i == net.me ? LAmber : Color.white, TextAnchor.MiddleLeft);
            string under = (net.ranked && s.rating > 0 ? Net.Ranks[Net.Rank(s.rating)] + " " + s.rating + "   " : "") + (s.ping > 0 && i != net.me ? s.ping + " MS" : "") + (i == net.host && !net.quick ? "   HOST" : "");
            FitText(new Rect(tx, r.y + (big ? 86 : 50), 330, 32), under.Trim(), big ? 34 : 26, HSilver, TextAnchor.MiddleLeft, false);
            var ids = s.pick.fighters.Split(',');
            int shown = Mathf.Min(ids.Length, Net.Squads(net.mode) ? Net.SquadSize : 1);
            float ps = r.height - (big ? 16 : 8), px = r.xMax - 150 - shown * (ps + 6);
            for (int k = 0; k < shown; k++)
            {
                if (!GameData.Characters.ContainsKey(ids[k])) continue;
                var p = new Rect(px + k * (ps + 6), r.y + (r.height - ps) / 2, ps, ps);
                if (i == net.me && Net.Squads(net.mode) && k == onlineSlot && !s.pick.ready) Slant(p, CardLean, A(LAmber, 0.35f)); // (the one the next press changes)
                HTex(p, HubPortrait(ids[k]), Color.white, ScaleMode.ScaleToFit);
            }
            if (s.pick.ready) CustCheck(new Rect(r.xMax - 116, r.center.y - 28, 84, 56));
        }

        // ---------------------------------------------------------------- the leaderboard

        void DrawOnlineTop()
        {
            var net = game.net;
            int d = SettingRow("otopmode", new Rect(PageX + 16, 266, PageW - 32, 56), null, "MODE", OnlineModes[Mathf.Max(0, onlineMode)]);
            if (d != 0) { onlineMode = (onlineMode + d + 4) % 4; PlayerPrefs.SetInt(ModeKey, onlineMode); }
            if (!game.Connected || !net.ladder)
            {
                onlineTopAsked = -1;
                HText(new Rect(PageX + 16, 470, PageW - 32, 100), "NO LEADERBOARD HERE", 64, HMuted);
                if (game.Connected) HText(new Rect(PageX + 16, 566, PageW - 32, 60), "IT'S KEPT BY THE GAME'S OWN SERVER", 38, HSilver, TextAnchor.MiddleCenter, false);
                else OnlineLine(new Rect(PageX + 24, 872, PageW - 48, 44));
                return;
            }
            if (onlineTopAsked != onlineMode && Event.current.type == EventType.Repaint) { onlineTopAsked = onlineMode; net.AskTop((NetMode)onlineMode); }
            int days = Mathf.Max(0, (int)(Net.SeasonEnds(net.season) - DateTime.UtcNow).TotalDays);
            HText(new Rect(PageX + 34, 330, 500, 42), Net.SeasonName(net.season), 36, LCyan, TextAnchor.MiddleLeft, false);
            HText(new Rect(PageX + PageW - 534, 330, 500, 42), days + (days == 1 ? " DAY LEFT" : " DAYS LEFT"), 36, HSilver, TextAnchor.MiddleRight, false);
            float y = 378;
            for (int i = 0; i < 10; i++, y += 45)
            {
                var r = new Rect(PageX + 16, y, PageW - 32, 41);
                var l = net.topMode == onlineMode && i < net.top.Count ? net.top[i] : null;
                Slant(r, CardLean, l != null && l.me ? A(LAmber, 0.85f) : A(Hex("#0D2547"), l != null ? 0.9f : 0.4f));
                var ink = l != null && l.me ? TileInk : Color.white;
                HText(new Rect(r.x + 14, r.y, 70, r.height), (i + 1).ToString(), 34, l == null ? HMuted : i < 3 && !l.me ? MedalColors[3 - i] : ink, TextAnchor.MiddleCenter, false);
                if (l == null) continue;
                RankBadge(new Vector2(r.x + 124, r.center.y), 20, Net.Rank(l.rating));
                FitText(new Rect(r.x + 168, r.y, 440, r.height), l.name, 36, ink, TextAnchor.MiddleLeft, false);
                HText(new Rect(r.x + 620, r.y, 200, r.height), l.wins + " W", 32, A(ink, 0.8f), TextAnchor.MiddleRight, false);
                HText(new Rect(r.xMax - 200, r.y, 170, r.height), l.rating.ToString(), 38, ink, TextAnchor.MiddleRight, false);
            }
            var plate = new Rect(PageX + 16, 842, PageW - 32, 92);
            Slant(Grow(plate, 2), CardLean, A(LCyan, 0.7f));
            Slant(plate, CardLean, Hex("#081A33"));
            RankLine(plate, onlineMode);
        }

        // ---------------------------------------------------------------- typing a code, an address

        void OpenTyping(Typed what, string text)
        {
            netTyped = what;
            netText.text = text;
            netText.key = 0;
            netText.max = what == Typed.Code ? 8 : what == Typed.Address ? 40 : NameTags.MaxLen;
            netText.colon = what == Typed.Address;
            HubSfx("menu_select");
        }

        // Each frame while typing (TickHub).
        void TickOnlineTyping()
        {
            var (dir, a, b) = MenuInputAll();
            var kb = Keyboard.current;
            bool keys = kb != null && kb.anyKey.wasPressedThisFrame, start = false;
            foreach (var d in GameInput.Controllers.Pads()) start |= GameInput.Controllers.PollMenu(d).start;
            if (keys && kb.vKey.wasPressedThisFrame && kb.ctrlKey.isPressed) // (pasted: a code from a chat, an address)
            {
                foreach (char c in (GUIUtility.systemCopyBuffer ?? "").Trim().ToUpperInvariant())
                    if (netText.text.Length < netText.max && (char.IsLetterOrDigit(c) && c < 128 || c == '.' || c == '-' || c == ':' && netText.colon)) netText.text += c;
                return;
            }
            int done = TypeStep(netText, keys, dir, a, b, start);
            if (done == 0) return;
            var what = netTyped;
            netTyped = Typed.Nothing;
            string text = netText.text.Trim();
            if (done < 0) { HubSfx("menu_back", 0.6f); return; }
            HubSfx("menu_select");
            if (what == Typed.Address) { game.ServerAddress = text.ToLowerInvariant(); return; }
            string code = SessionCode.Normalize(text);
            if (code.Length == 0) return;
            if (game.Connected) game.net.Join(code);
            else if (game.finding != null && game.finding.found.Count > 0) { game.Connect(game.finding.found[0].at); onlineCodeWanted = code; }
            else game.Toast("Not connected, and no room found on this network", 3);
        }

        void DrawOnlineTyping()
        {
            HTex(new Rect(-960, -540, 3840, 2160), Tex(Color.white), new Color(0.01f, 0.03f, 0.08f, 0.86f));
            HText(new Rect(460, 190, 1000, 90), netTyped == Typed.Address ? "SERVER ADDRESS" : "ROOM CODE", 80, Color.white);
            var box = new Rect(netTyped == Typed.Address ? 360 : 560, 300, netTyped == Typed.Address ? 1200 : 800, 120);
            Slant(Grow(box, 3), CardLean, LAmber);
            Slant(box, CardLean, Hex("#081A33"));
            bool caret = Mathf.Repeat(Time.unscaledTime, 1) < 0.6f && netText.text.Length < netText.max;
            FitText(Inset(box, 0.05f, 0.06f), netText.text + (caret ? "_" : " "), 84, Color.white, TextAnchor.MiddleCenter);
            if (UsePadGlyphs)
            {
                DrawTypeKeys(netText, new Rect(540, 460, 840, 370), 38);
                KeyLine(new Rect(540, 850, 840, 60), 36, null, ("start", "DONE"), ("b", "RUB OUT"));
            }
            else HText(new Rect(460, 450, 1000, 60), netTyped == Typed.Address ? "ENTER  SAVE     EMPTY  AUTOMATIC     ESC  CANCEL" : "ENTER  JOIN     CTRL + V  PASTE     ESC  CANCEL", 36, HSilver);
        }

        // ---------------------------------------------------------------- in the match

        float netWaitSince = -1;

        // Under the clock: the ping, and who everybody is waiting for once it's more than a blink.
        void DrawOnlineHud(SimWorld world)
        {
            var net = game.net;
            if (!game.Online || net == null || game.OnlineOver) { netWaitSince = -1; return; }
            var keep = GUI.matrix;
            HubCanvas();
            if (net.rtt > 0)
            {
                int ms = Mathf.Max(1, Mathf.RoundToInt((float)net.rtt * 1000));
                var r = new Rect(HW - 190, 24, 156, 40);
                Slant(r, CardLean, A(Hex("#07162C"), 0.8f));
                Circle(new Vector2(r.x + 26, r.center.y), 7, ms < 80 ? HReady : ms < 150 ? LAmber : HCoral);
                HText(new Rect(r.x + 40, r.y, r.width - 52, r.height), ms + " MS", 28, Color.white, TextAnchor.MiddleCenter, false);
            }
            if (!game.OnlineWaiting) netWaitSince = -1;
            else if (netWaitSince < 0) netWaitSince = Time.unscaledTime;
            if (netWaitSince >= 0 && Time.unscaledTime - netWaitSince > (net.go ? 0.35f : 0))
            {
                string who = "";
                if (!net.go) foreach (var s in net.seats) if (!s.loaded && s.here) who = s.name;
                if (net.go && net.play != null)
                    for (int p = 0; p < net.play.players; p++) if (p != net.me && net.play.goneAt[p] == int.MaxValue && net.play.Known(p) <= net.play.Certain && p < net.seats.Count) who = net.seats[p].name;
                var r = new Rect(HW / 2 - 380, 430, 760, 110);
                Slant(Grow(r, 3), CardLean, LCyan);
                Slant(r, CardLean, A(Hex("#07162C"), 0.94f));
                FitText(Inset(r, 0.06f, 0.1f), "WAITING FOR " + (who.Length > 0 ? who : "THE OTHERS"), 60, Color.white, TextAnchor.MiddleCenter);
            }
            GUI.matrix = keep;
        }

        // SQUADS: who is still to come, small faces over the panel's right end.
        void SquadLine(Rect at, Fighter f)
        {
            if (f.squad == null) return;
            const float s = 44;
            int left = f.squad.Length - 1 - f.squadAt;
            for (int k = 0; k < left; k++)
            {
                var r = new Rect(at.xMax - (left - k) * (s + 6), at.yMax - s, s, s);
                Slant(r, CardLean, A(Hex("#07162C"), 0.9f));
                HTex(r, HubPortrait(f.squad[f.squadAt + 1 + k]), Color.white, ScaleMode.ScaleToFit);
            }
        }
    }
}
