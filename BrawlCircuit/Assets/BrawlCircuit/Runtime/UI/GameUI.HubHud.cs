// =============================================================================
// GameUI.HubHud.cs - the match HUD as a sports broadcast, from the owner's scoreboard pack (ui/kit/broadcast: design
// version 4, read from broadcast/scoreboard-layouts.json on the 1920 x 1080 canvas). Four looks: BCSN, CAGE and WAC
// draw one full-width scorebug (player 1 / the red team left, player 2 / the blue team right, the
// clock between), PLAIN separate cards either side of its own clock. Every network is laid out the same: its name
// plate top centre, the scoreboard along the bottom, LIVE and the match rule just above its right end. RANDOM picks one of the four
// for each match. Chosen in SETTINGS > GRAPHICS > MATCH HUD and kept between runs.
// Every value is live and fitted to its box: portrait (cut to the network's octagon, circle or rounded square), the
// player's chip (P1 / CPU / name tag) and the fighter's name, damage (jolting when it goes up), stocks (the fighter's
// own head, sized to fit the box) or KOs, the Surge Meter (cropped to progress, red or blue, the ready fill once full),
// the clock and the match mode, LIVE and the match rule (3 STOCK, TIMED, SUDDEN DEATH). One on one uses the solo
// layout; a 2-vs-2 team battle the duos layout (both teammates side by side on their half, a Surge bar per team and
// TAG READY when a team can tag); 3 or 4 without teams fill the duos layout's four places. Each fighter's own gauges
// sit just above their place. The Move Lab arena keeps the old HUD.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static readonly string[] HudNetworks = { "bcsn", "cage", "wac", "plain", "random" };
        static readonly string[] HudNetworkNames = { "BCSN", "CAGE", "WAC", "PLAIN", "RANDOM" };
        const string HudNetworkKey = "bc.hud.network";
        int hudNetwork = -1;
        SimWorld hudRolledFor; // RANDOM: the match it last picked for, and its pick
        string hudRolled = "bcsn";

        int HudNetworkIndex
        {
            get
            {
                if (hudNetwork < 0) hudNetwork = Mathf.Clamp(PlayerPrefs.GetInt(HudNetworkKey, 0), 0, HudNetworks.Length - 1);
                return hudNetwork;
            }
        }

        void SetHudNetwork(int i)
        {
            hudNetwork = ((i % HudNetworks.Length) + HudNetworks.Length) % HudNetworks.Length;
            PlayerPrefs.SetInt(HudNetworkKey, hudNetwork);
            PlayerPrefs.Save();
        }

        // The network this match is shown on (RANDOM: a new pick for each match, never the same one twice running).
        string HudNet(SimWorld world)
        {
            string net = HudNetworks[HudNetworkIndex];
            if (net != "random") return net;
            // (training keeps the look of the last match, or the flat BCSN one: the HUD never changes style just for training)
            if (game.training) return hudRolled ?? "bcsn";
            if (world != hudRolledFor)
            {
                hudRolledFor = world;
                string was = hudRolled;
                do hudRolled = HudNetworks[Random.Range(0, 4)]; while (hudRolled == was);
            }
            return hudRolled;
        }

        // --- the pack's layout file ------------------------------------------------------------------------------------
        Dictionary<string, object> boards;

        Dictionary<string, object> Boards()
        {
            if (boards != null) return boards;
            boards = new Dictionary<string, object>();
            string f = Path.Combine(Application.streamingAssetsPath, "ui", "kit", "broadcast", "scoreboard-layouts.json");
            try { if (File.Exists(f)) boards = Json.Parse(File.ReadAllText(f)) as Dictionary<string, object> ?? boards; }
            catch (System.Exception e) { Debug.LogWarning("[BrawlCircuit] scoreboard-layouts.json: " + e.Message); }
            return boards;
        }

        static Dictionary<string, object> JObj(object o, string key) =>
            o is Dictionary<string, object> d && d.TryGetValue(key, out var v) ? v as Dictionary<string, object> : null;
        static List<object> JList(object o, string key) =>
            o is Dictionary<string, object> d && d.TryGetValue(key, out var v) ? v as List<object> : null;
        static float JF(object o) => o is double d ? (float)d : o is long l ? l : o is int i ? i : 0;
        static Rect JRect(object o) => o is List<object> l && l.Count >= 4 ? new Rect(JF(l[0]), JF(l[1]), JF(l[2]), JF(l[3])) : default;
        static Vector2 JPt(object o) => o is List<object> l && l.Count >= 2 ? new Vector2(JF(l[0]), JF(l[1])) : default;
        static float JNum(object o, string key, float def) => o is Dictionary<string, object> d && d.TryGetValue(key, out var v) ? JF(v) : def;

        Texture2D Board(string net, string piece) => Kit("broadcast/" + net + "/" + piece + ".png");

        // One fighter's place on the board: the layout's local fields and where its (0, 0) lands on the canvas.
        struct BoardSlot
        {
            public Dictionary<string, object> f;
            public Vector2 at;
            public float k;
            public bool right;
            public Rect R(string key) => f.TryGetValue(key, out var v) && v is List<object> ? Map(JRect(v)) : default;
            public Rect Map(Rect r) => new Rect(at.x + r.x * k, at.y + r.y * k, r.width * k, r.height * k);
            // A text field less its text_inset either side (the design's interior padding).
            public Rect Text(string key)
            {
                var r = R(key);
                float i = (f.TryGetValue("text_inset", out var v) && v is double d ? (float)d : f.TryGetValue("text_inset", out v) && v is long l ? l : 0) * k;
                return new Rect(r.x + i, r.y, Mathf.Max(1, r.width - 2 * i), r.height);
            }
        }

        static readonly Color BoardRed = new Color(1f, 0.51f, 0.6f), BoardBlue = new Color(0.5f, 0.84f, 1f);

        // --- the whole broadcast layer ---------------------------------------------------------------------------------
        void DrawBroadcastHud(SimWorld world)
        {
            var keep = GUI.matrix;
            HubCanvas();
            string net = HudNet(world);
            var nw = JObj(JObj(Boards(), "networks"), net);
            if (nw == null) { GUI.matrix = keep; return; }
            var fs = world.fighters;

            // a 2-vs-2 team battle: the two teams, in port order
            List<int>[] teams = null;
            if (world.teams && fs.Count == 4)
            {
                var a = new List<int>(); var b = new List<int>();
                for (int i = 0; i < 4; i++) (fs[i].team == fs[0].team ? a : b).Add(i);
                if (a.Count == 2 && b.Count == 2) teams = new[] { a, b };
            }
            var solo = new List<int>();
            for (int i = 0; i < fs.Count; i++) if (!fs[i].duoSecond) solo.Add(i);

            DrawBoardHeader(net);

            bool duos = teams != null || solo.Count > 2;
            var lay = JObj(nw, duos ? "duos" : "solo");
            var comps = JObj(nw, "components");
            var slots = new List<BoardSlot>();
            var surges = new List<Rect>(); // the two teams' Surge tracks (duos)
            Rect clock, board;
            if (lay.TryGetValue("file", out var file))
            {
                // one full-width scorebug, its fighters' places at their offsets
                var scr = Top(JRect(lay["screen"]));
                var full = Kit("broadcast/" + file);
                float k = full != null ? scr.width / full.width : scr.width / 1856f;
                HTex(scr, full, Color.white);
                board = scr;
                foreach (var o in JList(lay, "fighter_slots"))
                {
                    var sl = (Dictionary<string, object>)o;
                    var off = JPt(sl["offset"]);
                    slots.Add(new BoardSlot { f = JObj(sl, "fields"), at = new Vector2(scr.x + off.x * k, scr.y + off.y * k), k = k, right = sl["role"] as string == "p2" });
                }
                var cl = JRect(lay["clock"]);
                clock = new Rect(scr.x + cl.x * k, scr.y + cl.y * k, cl.width * k, cl.height * k);
                if (JList(lay, "team_surges") is List<object> ts)
                    foreach (var t in ts) { var r = JRect(t); surges.Add(new Rect(scr.x + r.x * k, scr.y + r.y * k, r.width * k, r.height * k)); }
            }
            else
            {
                // separate cards either side of the network's own clock
                clock = Top(JRect(lay["clock"]));
                HTex(clock, Board(net, duos ? "clock-duos" : "clock-solo"), Color.white);
                board = Rect.MinMaxRect(JRect(lay["left"]).x, clock.y, JRect(lay["right"]).xMax, clock.yMax);
                for (int side = 0; side < 2; side++)
                {
                    var r = Top(JRect(lay[side == 0 ? "left" : "right"]));
                    var c = JObj(comps, (duos ? "duos-team-p" : "solo-player-p") + (side + 1));
                    float k = r.width / JPt(c["size"]).x;
                    HTex(r, Board(net, (duos ? "duos-team-p" : "solo-player-p") + (side + 1)), Color.white);
                    var at = new Vector2(r.x, r.y);
                    if (duos)
                    {
                        foreach (var o in JList(c, "fighters")) slots.Add(new BoardSlot { f = (Dictionary<string, object>)o, at = at, k = k, right = side == 1 });
                        surges.Add(new Rect(r.x + 34 * k, r.y + 166 * k, 740 * k, 6 * k));
                    }
                    else slots.Add(new BoardSlot { f = JObj(c, "fields"), at = at, k = k, right = side == 1 });
                }
            }

            DrawBoardClock(clock, teams != null ? "DUOS" : duos ? "FREE FOR ALL" : "SOLO", world);
            DrawBoardLive(net, board, world);

            // who goes where
            var who = new int[slots.Count];
            for (int s = 0; s < who.Length; s++) who[s] = -1;
            if (teams != null) { who[0] = teams[0][0]; who[1] = teams[0][1]; who[2] = teams[1][0]; who[3] = teams[1][1]; }
            else for (int s = 0; s < who.Length && s < solo.Count; s++) who[s] = solo[s];
            for (int s = 0; s < slots.Count; s++)
                if (who[s] >= 0) BoardFighter(net, slots[s], who[s], world);

            if (world.surge && surges.Count == 2)
            {
                if (teams != null) for (int t = 0; t < 2; t++) TeamSurge(net, surges[t], teams[t], world, t == 1);
                else
                    // 3 or 4 on their own: each half's track split between its two places
                    for (int s = 0; s < who.Length; s++)
                    {
                        if (who[s] < 0 || fs[who[s]].state == FState.ELIMINATED) continue;
                        var tr = surges[s / 2];
                        var r = new Rect(tr.x + (s % 2) * tr.width / 2, tr.y, tr.width / 2 - 8, tr.height);
                        var f = fs[who[s]];
                        BoardSurge(net, r, world.SurgeOwner(f), world.SurgeReady(f), s >= 2);
                    }
            }
            GUI.matrix = keep;
        }

        // Every network is laid out the same: its name top centre, the scoreboard along the bottom where the pack puts it
        // (x 32, y 872, 1856 wide), LIVE and the match rule at the right end just above the scoreboard.
        static readonly Rect NameplateRect = new Rect(700, 6, 520, 130);

        static Rect Top(Rect r) => r; // (the pack's own placement)

        void DrawBoardHeader(string net)
        {
            // the network's name plate (PLAIN has no network: just its plate, with BRAWL CIRCUIT on it)
            var h = NameplateRect;
            HTex(h, Board(net, "header-center"), Color.white);
            var logo = Board(net, "network-logo");
            var inner = new Rect(h.x + h.width * 0.055f, h.y + h.height * 0.0625f, h.width * 0.89f, h.height * 0.8125f);
            if (logo != null) HTex(inner, logo, Color.white, ScaleMode.ScaleToFit);
            else FitText(Inset(h, 0.12f, 0.25f), "BRAWL CIRCUIT", h.height * 0.4f, Color.white, TextAnchor.MiddleCenter);
        }

        // LIVE and the match rule, bottom right: in the corner beside a compact (solo) board, else just above the board's
        // right end.
        void DrawBoardLive(string net, Rect board, SimWorld world)
        {
            const float lw = 180, lh = 72, rw = 250;
            bool beside = HW - board.xMax >= lw + 60;
            var live = beside ? new Rect(HW - 40 - lw, board.yMax - 24 - lh, lw, lh) : new Rect(HW - 40 - 200, board.y - 8 - lh, lw, lh);
            HTex(live, Board(net, "live-plate"), Color.white);
            FitText(Inset(live, 0.15f, 0.22f), "LIVE", live.height * 0.42f, Color.white, TextAnchor.MiddleCenter);
            var rule = beside ? new Rect(HW - 40 - rw, live.y - 10 - 76, rw, 76) : new Rect(live.x - 12 - rw, live.y - 2, rw, 76);
            if (beside && rule.x < board.xMax + 12) { rule.x = board.xMax + 12; rule.width = HW - 20 - rule.x; } // (clear of a wide board)
            HTex(rule, Board(net, "rule-plate"), Color.white);
            string text = world.suddenDeath ? "SUDDEN DEATH" : world.endless ? "ENDLESS" : world.timeBattle ? "TIMED" : world.stocks + " STOCK";
            FitText(Inset(rule, 0.15f, 0.22f), text, rule.height * 0.42f, world.suddenDeath ? HCoral : Color.white, TextAnchor.MiddleCenter);
        }

        float TextWidth(string s, int size) => HFont(size, TextAnchor.MiddleLeft).CalcSize(new GUIContent(s)).x;

        static Rect Inset(Rect r, float fx, float fy) => new Rect(r.x + r.width * fx, r.y + r.height * fy, r.width * (1 - 2 * fx), r.height * (1 - 2 * fy));

        // `s` in box `r`, its size brought down (from `max`) until it fits both ways.
        void FitText(Rect r, string s, float max, Color c, TextAnchor a, bool shadow = true)
        {
            int size = Mathf.RoundToInt(Mathf.Min(max, r.height / 1.05f));
            while (size > 12 && TextWidth(s, size) > r.width - 6) size--;
            HText(r, s, size, c, a, shadow);
        }

        // The clock (time left, or how long it's been going with no limit) over the match mode.
        void DrawBoardClock(Rect r, string mode, SimWorld world)
        {
            bool last = false;
            int secs;
            if (world.timeLeft >= 0 && !world.suddenDeath)
            {
                secs = Mathf.Max(0, world.timeLeft) / 60;
                last = secs < 10 && world.phase == "playing";
            }
            else secs = Mathf.Max(0, world.frame) / 60;
            string clock = (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00");
            FitText(new Rect(r.x + r.width * 0.13f, r.y + r.height * 0.31f, r.width * 0.74f, r.height * 0.38f), clock, r.height * 0.39f, last ? HCoral : Color.white, TextAnchor.MiddleCenter);
            FitText(new Rect(r.x + r.width * 0.1f, r.y + r.height * 0.693f, r.width * 0.8f, r.height * 0.17f), mode, r.height * 0.17f, new Color(0.75f, 0.82f, 0.91f), TextAnchor.MiddleCenter, false);
        }

        // The team's Surge (whichever teammate's meter is fuller) and TAG READY over its end once they can tag.
        void TeamSurge(string net, Rect r, List<int> team, SimWorld world, bool blue)
        {
            var a = world.SurgeOwner(world.fighters[team[0]]); var b = world.SurgeOwner(world.fighters[team[1]]);
            bool ready = world.SurgeReady(world.fighters[team[0]]) || world.SurgeReady(world.fighters[team[1]]);
            BoardSurge(net, r, b.surge > a.surge ? b : a, ready, blue);
            if (!ready) return;
            float h = 36, w = h * 4;
            var chip = new Rect(blue ? r.x : r.xMax - w, r.y - h - 4, w, h);
            HTex(chip, Board(net, "tag-status-frame"), new Color(1, 1, 1, Pulse));
            HTex(new Rect(chip.x + h * 0.25f, chip.y + h * 0.2f, h * 0.6f, h * 0.6f), Kit("broadcast/tag-icon.png"), Color.white, ScaleMode.ScaleToFit);
            FitText(new Rect(chip.x + h, chip.y, chip.width - h * 1.2f, chip.height), "TAG READY", h * 0.5f, Color.white, TextAnchor.MiddleCenter, false);
        }

        // The track, the fill cropped to progress in the side's red or blue (the ready fill, pulsing, once full).
        void BoardSurge(string net, Rect r, Fighter owner, bool ready, bool blue)
        {
            float fill = Mathf.Clamp01((float)owner.surge / 100f);
            bool full = ready || fill >= 0.999f;
            HTex(r, Board(net, "surge-track"), Color.white);
            if (Event.current.type != EventType.Repaint) return;
            DrawBarTicks(r);
            if (fill <= 0) return;
            var fr = new Rect(r.x, r.y, r.width * fill, r.height);
            if (full)
            {
                var ft = Board(net, "surge-ready-fill");
                var o = GUI.color;
                GUI.color = new Color(o.r, o.g, o.b, o.a * Pulse);
                if (ft != null) GUI.DrawTextureWithTexCoords(fr, ft, new Rect(0, 0, fill, 1));
                GUI.color = o;
            }
            else HTex(fr, Tex(Color.white), blue ? BoardBlue : BoardRed);
            DrawBarTicks(r);
            BarFilledSting(r, owner);
        }

        // A Surge bar filling: the move FX pack's bar-filled sting (ui/kit/fx/bar-filled.png, 4 x 4 frames at 30 a
        // second) on the end of the bar that just filled.
        readonly Dictionary<int, int> barsShown = new Dictionary<int, int>();
        readonly Dictionary<int, (float at, int bar)> barSting = new Dictionary<int, (float, int)>();
        void BarFilledSting(Rect r, Fighter owner)
        {
            int n = Mathf.Max(1, (int)Mech.SURGE_BARS);
            int bars = Mathf.Clamp((int)(owner.surge / (100.0 / n) + 1e-6), 0, n);
            if (barsShown.TryGetValue(owner.port, out int was) && bars > was) barSting[owner.port] = (Time.unscaledTime, bars);
            barsShown[owner.port] = bars;
            if (!barSting.TryGetValue(owner.port, out var st)) return;
            int frame = Mathf.FloorToInt((Time.unscaledTime - st.at) * 30);
            if (frame >= 16) { barSting.Remove(owner.port); return; }
            var tex = Kit("fx/bar-filled.png");
            if (tex == null) return;
            float size = r.height * 6, x = r.x + r.width * st.bar / n;
            int col = frame % 4, row = frame / 4;
            GUI.DrawTextureWithTexCoords(new Rect(x - size / 2, r.center.y - size / 2, size, size), tex,
                new Rect(col * 0.25f, 1 - (row + 1) * 0.25f, 0.25f, 0.25f));
        }

        // The dividers between the Surge Meter's bars (Mech.SURGE_BARS).
        void DrawBarTicks(Rect r)
        {
            int n = Mathf.Max(1, (int)Mech.SURGE_BARS);
            float w = Mathf.Max(2, r.height * 0.35f);
            for (int b = 1; b < n; b++)
                HTex(new Rect(r.x + r.width * b / n - w / 2, r.y - r.height * 0.3f, w, r.height * 1.6f), Tex(Color.white), new Color(0.05f, 0.06f, 0.1f, 0.85f));
        }

        // One fighter's live layers in their place: portrait, chip and name, damage (or OUT), stocks or KOs, their own
        // Surge (solo) and gauges.
        void BoardFighter(string net, BoardSlot s, int i, SimWorld world)
        {
            var f = world.fighters[i];
            bool gone = f.state == FState.ELIMINATED;
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, gone ? 0.45f : 1);
            var baseDef = GameData.Character(f.baseChar ?? f.charId);
            var tex = HubPortrait(baseDef.id) ?? (SkinPortraitId(f) is string spid ? Portrait(spid) : Portrait(baseDef.id));
            HTex(s.R("portrait"), ShapeCut(tex, s.f.TryGetValue("portrait_shape", out var shp) ? shp as string : null), Color.white, ScaleMode.ScaleToFit);

            // the name box: the player's chip (P1 / CPU / name tag) on its outer end, the fighter's name in the rest
            var nb = s.Text("name_box");
            bool nameRight = s.f.TryGetValue("name_align", out var na) && na as string == "right";
            var setup = i < game.players.Count ? game.players[i] : null;
            bool cpu = setup != null && setup.control == "cpu";
            string tag = cpu ? "CPU" : setup != null && !string.IsNullOrEmpty(setup.tag) ? setup.tag : "P" + (i + 1);
            float chipH = nb.height * 0.9f;
            int chipPx = Mathf.Max(10, Mathf.RoundToInt(chipH * 0.72f));
            float chipW = Mathf.Min(TextWidth(tag, chipPx) + chipPx * 0.7f, nb.width * 0.45f);
            var chip = new Rect(nameRight ? nb.xMax - chipW : nb.x, nb.center.y - chipH / 2, chipW, chipH);
            HTex(chip, Tex(Color.white), PortColor(i));
            FitText(chip, tag, chipPx, Color.white, TextAnchor.MiddleCenter, false);
            var nameBox = nameRight ? new Rect(nb.x, nb.y, nb.width - chipW - 8 * s.k, nb.height) : new Rect(chip.xMax + 8 * s.k, nb.y, nb.width - chipW - 8 * s.k, nb.height);
            FitText(nameBox, FighterName(baseDef.id).ToUpperInvariant(), JNum(s.f, "name_font_size", 30) * s.k, Color.white, nameRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);

            // stocks: the fighter's own head (else the network's pip), sized to fit the box
            var sb = s.R("stocks");
            if (world.TimeScoring || world.suddenDeath)
                FitText(sb, "KOs  " + f.stats.kos, sb.height * 1.1f, Color.white, TextAnchor.MiddleLeft);
            else if (f.stocks > 0)
            {
                string sid = f.baseChar ?? f.charId;
                string pal = StockPalette(f, sid);
                var head = (pal != null ? Kit("icons/stock-" + KitId(sid) + "-" + pal + ".png") : null) ?? Kit("icons/stock-" + KitId(sid) + ".png");
                var pip = head ?? Board(net, s.right ? "stock-pip-p2" : "stock-pip-p1");
                int n = Mathf.Min(f.stocks, 6);
                float gap = sb.height * 0.15f, d = Mathf.Min(sb.height, (sb.width - (n - 1) * gap) / n);
                if (f.stocks > 6)
                {
                    // too many to show: one head and "x N"
                    HTex(new Rect(sb.x, sb.center.y - sb.height / 2, sb.height, sb.height), pip, Color.white, ScaleMode.ScaleToFit);
                    FitText(new Rect(sb.x + sb.height + gap, sb.y - sb.height * 0.2f, sb.width - sb.height - gap, sb.height * 1.4f), "x" + f.stocks, sb.height * 1.2f, Color.white, TextAnchor.MiddleLeft);
                }
                else for (int k = 0; k < n; k++) HTex(new Rect(sb.x + k * (d + gap), sb.center.y - d / 2, d, d), pip, Color.white, ScaleMode.ScaleToFit);
            }

            var db = s.Text("damage_box");
            var dAnchor = s.f.TryGetValue("damage_align", out var da) && da as string == "left" ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            float dMax = JNum(s.f, "damage_font_size", 56) * s.k;
            if (gone) FitText(db, "OUT", dMax * 0.8f, HMuted, dAnchor);
            else
            {
                var cur = f.duoMate >= 0 ? world.Controlled(i) : f;
                float p = (float)cur.percent;
                if (p > hudLastPct[i] + 0.5f) hudShakeUntil[i] = Time.unscaledTime + 0.3f;
                hudLastPct[i] = p;
                float shake = Mathf.Max(0, hudShakeUntil[i] - Time.unscaledTime) / 0.3f;
                var jolt = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 6 * shake;
                var col = DamageColor(p, 1);
                if (shake > 0.5f) col = Color.Lerp(col, Color.white, 0.5f);
                FitText(new Rect(db.x + jolt.x, db.y + jolt.y, db.width, db.height), Mathf.FloorToInt(p) + "%", dMax, col, dAnchor);
            }

            // the icon slot: how many Surge bars they have to spend (the Surge Meter on)
            var ib = s.R("icon_box");
            if (world.surge && !gone && ib.width > 0)
            {
                int bars = world.SurgeBars(f);
                var ic = Kit("broadcast/surge-icon.png");
                HTex(ib, ic, new Color(1, 1, 1, bars > 0 ? 1 : 0.35f), ScaleMode.ScaleToFit);
                if (bars > 0)
                    FitText(new Rect(ib.x + ib.width * 0.45f, ib.y + ib.height * 0.35f, ib.width * 0.8f, ib.height * 0.8f), bars.ToString(), ib.height * 0.8f,
                        world.SurgeReady(f) ? new Color(1, 0.85f, 0.3f) : Color.white, TextAnchor.MiddleCenter);
            }

            // a solo place has its own Surge track
            if (world.surge && !gone && s.f.TryGetValue("surge", out var sr) && sr is List<object>)
                BoardSurge(net, s.Map(JRect(sr)), world.SurgeOwner(f), world.SurgeReady(f), s.right);
            GUI.color = old;
            if (!gone)
            {
                var pr = s.R("portrait");
                bool stages = world.surge;
                if (stages) SurgeStages(new Rect(s.right ? pr.xMax - StageStripW : pr.x, s.at.y - 8 - StageStripH, StageStripW, StageStripH), world.SurgeOwner(f), s.right, world.supers);
                HudGauges(new Vector2(s.right ? pr.xMax - 440 : pr.x, s.at.y - 14 - (stages ? StageStripH + 8 : 0)), f, world);
            }
        }

        // The Surge Meter's three stages over a fighter's place, beside their portrait and name: SP 1 (one bar: an
        // amplified special), SP 2 (two bars: the combo break) and ULT (every bar: the Circuit Breaker). Each chip fills
        // as its bar does, lights in the side's red or blue once it can be spent, and ULT glows gold, pulsing, when full.
        const float StageStripW = 330, StageStripH = 30;

        void SurgeStages(Rect r, Fighter owner, bool blue, bool supers)
        {
            int n = Mathf.Max(1, (int)Mech.SURGE_BARS);
            float gap = 6, w = (r.width - gap * (n - 1)) / n;
            double bar = 100.0 / n;
            var side = blue ? BoardBlue : BoardRed;
            var gold = new Color(1f, 0.78f, 0.2f);
            // SUPERS mode: the fighter's own supers on the chips (Darwin: DISC TRAP, TWIN DISCS, PORTAL)
            var sup = supers ? GameData.Character(owner.charId)?.supers : null;
            for (int b = 0; b < n; b++)
            {
                var c = new Rect(r.x + b * (w + gap), r.y, w, r.height);
                float fill = Mathf.Clamp01((float)((owner.surge - b * bar) / bar));
                bool lit = fill >= 0.999f, ult = b == n - 1;
                var col = ult ? gold : side;
                HTex(c, Tex(Color.white), new Color(0.04f, 0.05f, 0.09f, 0.85f));                      // the chip
                if (fill > 0)                                                                          // filling, then lit
                {
                    var fc = lit ? col : new Color(col.r, col.g, col.b, 0.45f);
                    if (lit && ult) fc.a = 0.55f + 0.45f * Pulse;
                    HTex(new Rect(c.x, c.y, c.width * fill, c.height), Tex(Color.white), fc);
                }
                var edge = lit ? Color.white : new Color(1, 1, 1, 0.25f);                              // its outline
                HTex(new Rect(c.x, c.y, c.width, 2), Tex(Color.white), edge);
                HTex(new Rect(c.x, c.yMax - 2, c.width, 2), Tex(Color.white), edge);
                HTex(new Rect(c.x, c.y, 2, c.height), Tex(Color.white), edge);
                HTex(new Rect(c.xMax - 2, c.y, 2, c.height), Tex(Color.white), edge);
                string label = sup != null && n == 3 ? sup.names[b] : ult ? "ULT" : "SP " + (b + 1);
                FitText(c, label, c.height * 0.62f, lit ? (ult ? new Color(0.12f, 0.08f, 0f) : Color.white) : new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, lit && !ult);
            }
        }

        // Portraits cut to the network's shape (octagon, circle, rounded square): a copy made once per picture and shape.
        readonly Dictionary<(Texture2D, string), Texture2D> shapeCuts = new Dictionary<(Texture2D, string), Texture2D>();

        Texture2D ShapeCut(Texture2D t, string shape)
        {
            if (t == null || string.IsNullOrEmpty(shape)) return t;
            if (shapeCuts.TryGetValue((t, shape), out var c) && c != null) return c;
            c = t;
            if (t.isReadable)
            {
                int w = t.width, h = t.height;
                var px = t.GetPixels32();
                float half = Mathf.Min(w, h) / 2f, cx = (w - 1) / 2f, cy = (h - 1) / 2f, edge = Mathf.Max(1.5f, half * 0.012f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        // signed distance inside the shape, in pixels (positive: inside)
                        float dx = Mathf.Abs(x - cx), dy = Mathf.Abs(y - cy), inside;
                        if (shape == "circle") inside = half - Mathf.Sqrt(dx * dx + dy * dy);
                        else if (shape == "hexagon") inside = Mathf.Min(half * 0.866f - dy, half * 0.866f - (dx * 0.866f + dy * 0.5f)); // flat top and bottom, points left and right
                        else if (shape == "octagon") inside = Mathf.Min(half - dx, half - dy, (half * 1.76f - dx - dy) * 0.7071f); // corners cut at 12%
                        else
                        {
                            float rad = half * 0.3f, qx = Mathf.Max(dx - (half - rad), 0), qy = Mathf.Max(dy - (half - rad), 0);
                            inside = qx > 0 && qy > 0 ? rad - Mathf.Sqrt(qx * qx + qy * qy) : Mathf.Min(half - dx, half - dy);
                        }
                        float a = Mathf.Clamp01(inside / edge);
                        if (a < 1) { int k = y * w + x; px[k].a = (byte)(px[k].a * a); }
                    }
                c = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
                c.SetPixels32(px);
                c.Apply(true, true);
            }
            shapeCuts[(t, shape)] = c;
            return c;
        }

        // Each fighter's own gauges (shots, stamina, M&M's pair, studs, dumplings, soul / cards), as on the old HUD, in a
        // strip just above their frame.
        void HudGauges(Vector2 at, Fighter f, SimWorld world)
        {
            var def = GameData.Character(f.charId);
            DrawMeter(new Rect(at.x + 160, at.y, 260, 8), f, def);
            if (f.duoMate >= 0) DrawDuo(new Rect(at.x + 160, at.y - 40, 300, 28), f, world.fighters[f.duoMate], def);
            if (def.studs != null) DrawStuds(new Vector2(at.x + 20, at.y - 10), f, def);
            if (def.dumplings != null) DrawDumplings(new Vector2(at.x + 20, at.y - 10), f, def);
            if (def.soul != null && def.soul.hud == "cards") DrawCards(new Vector2(at.x + 16, at.y - 30), f, def);
            else if (def.soul != null) DrawSoul(new Vector2(at.x + 40, at.y - 14), f, def);
        }

        // The palette a fighter is in this match, for its stock heads (ui/kit/icons/stock-<kit>-<palette>.png): "base" for
        // its own look, a palette skin's name ("cobalt"); null for a fighter without palette skins (its plain head).
        string StockPalette(Fighter f, string sid)
        {
            var def = GameData.Character(sid);
            if (def == null || f.port >= game.fighterAlts.Length || !View.ModelLibrary.Profiles.TryGetValue(def.modelProfile ?? "", out var prof)) return null;
            if (prof.skins.Count == 0 || prof.skins[0].texture == null) return null;
            var skin = prof.SkinAt(game.fighterAlts[f.port]);
            return skin == null ? "base" : skin.texture != null ? skin.name.ToLowerInvariant() : null;
        }
    }
}
