// =============================================================================
// GameUI.HubHud.cs - the match HUD as a sports broadcast, from the owner's scoreboard pack (ui/kit/broadcast: design
// version 3). Four looks, each with its own pieces and placements, read from broadcast/scoreboard-layouts.json on the
// 1920 x 1080 canvas: BCSN (angular navy and gold strips, header top centre), CAGE (riveted steel, octagon clock,
// stacked team panels, header top left), WAC (cobalt capsules, round portraits, header top right) and PLAIN (compact
// charcoal panels, no network). RANDOM picks one of the four for each match. Chosen in SETTINGS > GRAPHICS > MATCH HUD
// and kept between runs.
// Every value is live over the pack's pictures: portrait, name (with the P1 / CPU / name-tag chip), damage (jolting
// when it goes up, shrunk to fit its space), stocks (the fighter's own head) or KOs, the Surge Meter (its fill cropped
// to progress, the ready fill once full), the clock and the match mode, LIVE and the match rule (3 STOCK, TIMED,
// SUDDEN DEATH). One on one uses the solo panels; a 2-vs-2 team battle the network's duos layout (a panel per fighter
// and a Surge bar per team, or CAGE's stacked team panels) with TAG READY when a team can tag; 3 or 4 without teams
// line the single-fighter panels up either side of the clock. Each fighter's own gauges sit just above their panel.
// The Move Lab arena keeps the old HUD.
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

        // A component's placement: its own pixels -> the canvas rect it is drawn at.
        struct BoardPlace
        {
            public Rect r; public float sx, sy;
            public BoardPlace(Rect r, Vector2 size) { this.r = r; sx = r.width / size.x; sy = r.height / size.y; }
            public Rect R(Rect f) => new Rect(r.x + f.x * sx, r.y + f.y * sy, f.width * sx, f.height * sy);
            public Vector2 P(Vector2 p) => new Vector2(r.x + p.x * sx, r.y + p.y * sy);
        }

        // One fighter's live layers, in canvas space.
        struct Slot
        {
            public Rect portrait, stocks;
            public Vector2 name, damage; // text baselines: the name starts (P1) or ends (P2) at `name`; damage ends at `damage`
            public float nameSize, damageSize, damageMax;
            public Color text;
            public bool right, round;
        }

        static Color Hex(object o, Color def) => o is string s && ColorUtility.TryParseHtmlString(s, out var c) ? c : def;

        Slot SlotFrom(BoardPlace pl, Dictionary<string, object> f, bool right)
        {
            return new Slot
            {
                portrait = pl.R(JRect(f["portrait"])), stocks = pl.R(JRect(f["stocks"])),
                name = pl.P(JPt(f["name"])), damage = pl.P(JPt(f["damage"])),
                nameSize = JNum(f, "name_font_size", 30) * pl.sy, damageSize = JNum(f, "damage_font_size", 60) * pl.sy,
                damageMax = JNum(f, "damage_max_width", 200) * pl.sx,
                text = Hex(f.TryGetValue("text_color", out var tc) ? tc : null, Color.white), right = right,
                round = f.TryGetValue("portrait_clip", out var clip) && clip as string == "circle",
            };
        }

        // A component of the network drawn at `r` (its native size from the layout file), and where it went.
        BoardPlace DrawPiece(string net, string comp, Rect r, out Dictionary<string, object> fields)
        {
            var c = JObj(JObj(JObj(Boards(), "networks"), net), comp);
            fields = JObj(c, "fields") ?? new Dictionary<string, object>();
            var size = c != null ? JPt(c["size"]) : new Vector2(r.width, r.height);
            HTex(r, Board(net, comp), Color.white);
            return new BoardPlace(r, size);
        }

        // Text sitting on a baseline (the pack's anchors are baselines): `a` left, centre or right of x.
        void BaseText(Vector2 at, string s, float size, Color c, TextAnchor a)
        {
            int px = Mathf.Max(8, Mathf.RoundToInt(size));
            float w = 1400;
            float x = a == TextAnchor.MiddleLeft ? at.x : a == TextAnchor.MiddleRight ? at.x - w : at.x - w / 2;
            HText(new Rect(x, at.y - size * 0.36f - size, w, size * 2), s, px, c, a);
        }

        float TextWidth(string s, int size) => HFont(size, TextAnchor.MiddleLeft).CalcSize(new GUIContent(s)).x;

        // --- the whole broadcast layer ---------------------------------------------------------------------------------
        void DrawBroadcastHud(SimWorld world)
        {
            var keep = GUI.matrix;
            HubCanvas();
            string net = HudNet(world);
            var screen = JObj(JObj(Boards(), "screen_layouts"), net);
            if (screen == null) { GUI.matrix = keep; return; }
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

            DrawBoardHeader(net, JObj(screen, "header"), world);

            Color label = net == "wac" ? Hex("#83CEFF", Color.white) : net == "plain" ? Hex("#B2BBC7", Color.white) : Hex("#FFD13D", Color.white);
            Color text = net == "wac" ? Hex("#EAF6FF", Color.white) : Color.white;
            if (teams != null)
            {
                var duos = JObj(screen, "duos");
                DrawBoardClock(net, "clock-duos", JRect(duos["clock"]), "DUOS", world, text, label);
                if (duos.TryGetValue("style", out var st) && st as string == "stacked")
                    for (int t = 0; t < 2; t++) DrawTeamPanel(net, JRect(duos[t == 0 ? "left" : "right"]), t, teams[t], world);
                else
                {
                    var spots = JList(duos, "fighters"); var bars = JList(duos, "surges");
                    for (int t = 0; t < 2; t++)
                    {
                        for (int row = 0; row < 2; row++)
                            DrawFighterPanel(net, "duos-fighter-p" + (t + 1), JRect(spots[t * 2 + row]), t == 1, teams[t][row], world, false);
                        if (world.surge) TeamSurge(net, JRect(bars[t]), teams[t], world);
                    }
                }
            }
            else if (solo.Count == 2 || solo.Count == 1)
            {
                var so = JObj(screen, "solo");
                DrawBoardClock(net, "clock-solo", JRect(so["clock"]), "SOLO", world, text, label);
                DrawFighterPanel(net, "solo-player-p1", JRect(so["left"]), false, solo[0], world, true);
                if (solo.Count == 2) DrawFighterPanel(net, "solo-player-p2", JRect(so["right"]), true, solo[1], world, true);
            }
            else
            {
                // 3 or 4 without teams: the single-fighter panels, half each side of the clock
                var duos = JObj(screen, "duos");
                var clock = JRect(duos["clock"]);
                DrawBoardClock(net, "clock-duos", clock, "FFA", world, text, label);
                var comp = JObj(JObj(JObj(Boards(), "networks"), net), "duos-fighter-p1");
                var size = comp != null ? JPt(comp["size"]) : new Vector2(384, 176);
                int n = solo.Count, left = (n + 1) / 2;
                float gap = 16, room = clock.x - 40 - gap;
                float w = Mathf.Min(360, (room - (left - 1) * gap) / left), h = w * size.y / size.x;
                float y = HH - h - (world.surge ? 34 : 20);
                for (int k = 0; k < n; k++)
                {
                    bool right = k >= left;
                    float x = right ? HW - 40 - (n - k) * w - (n - k - 1) * gap : 40 + k * (w + gap);
                    var r = new Rect(x, y, w, h);
                    DrawFighterPanel(net, right ? "duos-fighter-p2" : "duos-fighter-p1", r, right, solo[k], world, false);
                    if (world.surge && fs[solo[k]].state != FState.ELIMINATED)
                    {
                        var f = fs[solo[k]];
                        BoardSurge(net, new Rect(r.x + w * 0.08f, r.yMax + 4, w * 0.84f, 20), world.SurgeOwner(f), world.SurgeReady(f));
                    }
                }
            }
            GUI.matrix = keep;
        }

        // LIVE, the network's header and logo, and the match rule.
        void DrawBoardHeader(string net, Dictionary<string, object> h, SimWorld world)
        {
            if (h == null) return;
            Color text = net == "wac" ? Hex("#EAF6FF", Color.white) : Color.white;
            if (h.TryGetValue("center", out var c)) HTex(JRect(c), Board(net, "header-center"), Color.white);
            if (h.TryGetValue("logo", out var lg)) HTex(JRect(lg), Board(net, "network-logo"), Color.white, ScaleMode.ScaleToFit);
            if (h.TryGetValue("live", out var lv))
            {
                var r = JRect(lv);
                HTex(r, Board(net, "live-plate"), Color.white);
                HText(r, "LIVE", Mathf.RoundToInt(r.height * 0.43f), text);
            }
            if (h.TryGetValue("rule", out var ru))
            {
                var r = JRect(ru);
                HTex(r, Board(net, "rule-plate"), Color.white);
                string rule = world.suddenDeath ? "SUDDEN DEATH" : world.endless ? "ENDLESS" : world.timeBattle ? "TIMED" : world.stocks + " STOCK";
                int size = Mathf.RoundToInt(r.height * 0.43f);
                while (size > 10 && TextWidth(rule, size) > r.width * 0.8f) size--;
                HText(r, rule, size, world.suddenDeath ? HCoral : text);
            }
        }

        // The clock panel: time left (or how long it's been going, with no limit) over the match mode.
        void DrawBoardClock(string net, string piece, Rect r, string mode, SimWorld world, Color text, Color label)
        {
            HTex(r, Board(net, piece), Color.white);
            bool last = false;
            int secs;
            if (world.timeLeft >= 0 && !world.suddenDeath)
            {
                secs = Mathf.Max(0, world.timeLeft) / 60;
                last = secs < 10 && world.phase == "playing";
            }
            else secs = Mathf.Max(0, world.frame) / 60;
            string clock = (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00");
            float big = r.height * (net == "cage" ? 0.40f : 0.47f), mid = r.height * (net == "cage" ? 0.47f : 0.45f);
            HText(new Rect(r.x, r.y + mid - big, r.width, big * 2), clock, Mathf.RoundToInt(big), last ? HCoral : text);
            float small = r.height * 0.18f;
            HText(new Rect(r.x, r.y + r.height * 0.78f - small, r.width, small * 2), mode, Mathf.RoundToInt(small), label, TextAnchor.MiddleCenter, false);
        }

        // A one-fighter panel (solo-player-pN, or duos-fighter-pN): `surge` draws the fighter's Surge inside it.
        void DrawFighterPanel(string net, string comp, Rect r, bool right, int i, SimWorld world, bool surge)
        {
            var f = world.fighters[i];
            bool gone = f.state == FState.ELIMINATED;
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, gone ? 0.45f : 1);
            var pl = DrawPiece(net, comp, r, out var fields);
            if (fields.ContainsKey("portrait")) BoardFighter(net, SlotFrom(pl, fields, right), i, world, gone);
            if (surge && world.surge && !gone && fields.TryGetValue("surge", out var sr))
                BoardSurge(net, pl.R(JRect(sr)), world.SurgeOwner(f), world.SurgeReady(f));
            GUI.color = old;
            if (!gone) HudGauges(new Vector2(r.x + (right ? r.width - 480 : 20), r.y - 14), f, world);
        }

        // CAGE's stacked team panel: both teammates in rows and the team's Surge along the bottom.
        void DrawTeamPanel(string net, Rect r, int side, List<int> team, SimWorld world)
        {
            var pl = DrawPiece(net, "duos-team-p" + (side + 1), r, out var f);
            var portraits = JList(f, "portraits"); var names = JList(f, "names"); var damages = JList(f, "damages"); var stocks = JList(f, "stocks");
            if (portraits == null || names == null || damages == null || stocks == null) return;
            for (int row = 0; row < 2; row++)
            {
                int i = team[row];
                var fi = world.fighters[i];
                bool gone = fi.state == FState.ELIMINATED;
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, gone ? 0.45f : 1);
                var slot = new Slot
                {
                    portrait = pl.R(JRect(portraits[row])), stocks = pl.R(JRect(stocks[row])),
                    name = pl.P(JPt(names[row])), damage = pl.P(JPt(damages[row])),
                    nameSize = JNum(f, "name_font_size", 34) * pl.sy, damageSize = JNum(f, "damage_font_size", 70) * pl.sy,
                    damageMax = r.width * 0.3f, text = Hex(f.TryGetValue("text_color", out var tc) ? tc : null, Color.white), right = side == 1,
                };
                BoardFighter(net, slot, i, world, gone);
                GUI.color = old;
                if (row == 0 && !gone) HudGauges(new Vector2(r.x + (side == 1 ? r.width - 480 : 20), r.y - 14), fi, world);
            }
            if (world.surge && f.TryGetValue("surge", out var sr)) TeamSurge(net, pl.R(JRect(sr)), team, world);
        }

        // The team's Surge (whichever teammate's meter is fuller) and TAG READY over its end once they can tag.
        void TeamSurge(string net, Rect r, List<int> team, SimWorld world)
        {
            var a = world.SurgeOwner(world.fighters[team[0]]); var b = world.SurgeOwner(world.fighters[team[1]]);
            bool ready = world.SurgeReady(world.fighters[team[0]]) || world.SurgeReady(world.fighters[team[1]]);
            BoardSurge(net, r, b.surge > a.surge ? b : a, ready);
            if (!ready) return;
            float h = Mathf.Clamp(r.height * 1.6f, 34, 48), w = h * 4;
            var chip = new Rect(r.xMax - w, r.y - h - 4, w, h);
            HTex(chip, Board(net, "tag-status-frame"), new Color(1, 1, 1, Pulse));
            HTex(new Rect(chip.x + h * 0.25f, chip.y + h * 0.2f, h * 0.6f, h * 0.6f), Kit("broadcast/tag-icon.png"), Color.white, ScaleMode.ScaleToFit);
            HText(new Rect(chip.x + h, chip.y, chip.width - h * 1.2f, chip.height), "TAG READY", Mathf.RoundToInt(h * 0.5f), Color.white, TextAnchor.MiddleCenter, false);
        }

        // The track, the fill cropped to progress (the ready fill, pulsing, once full).
        void BoardSurge(string net, Rect r, Fighter owner, bool ready)
        {
            float fill = Mathf.Clamp01((float)owner.surge / 100f);
            bool full = ready || fill >= 0.999f;
            HTex(r, Board(net, "surge-track"), Color.white);
            var ft = Board(net, full ? "surge-ready-fill" : "surge-fill");
            if (ft != null && fill > 0 && Event.current.type == EventType.Repaint)
            {
                var o = GUI.color;
                if (full) GUI.color = new Color(o.r, o.g, o.b, o.a * Pulse);
                GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, r.width * fill, r.height), ft, new Rect(0, 0, fill, 1));
                GUI.color = o;
            }
        }

        // The live layers for one fighter: portrait, name chip and name, damage (or OUT), stocks or KOs.
        void BoardFighter(string net, Slot s, int i, SimWorld world, bool gone)
        {
            var f = world.fighters[i];
            var baseDef = GameData.Character(f.baseChar ?? f.charId);
            var tex = HubPortrait(baseDef.id) ?? (SkinPortraitId(f) is string spid ? Portrait(spid) : Portrait(baseDef.id));
            if (s.round) tex = RoundCut(tex);
            HTex(s.portrait, tex, Color.white, ScaleMode.ScaleToFit);

            // name, with the player's chip (P1 / CPU / their name tag) on the panel's inside edge
            var setup = i < game.players.Count ? game.players[i] : null;
            bool cpu = setup != null && setup.control == "cpu";
            string tag = cpu ? "CPU" : setup != null && !string.IsNullOrEmpty(setup.tag) ? setup.tag : "P" + (i + 1);
            int chipPx = Mathf.Max(10, Mathf.RoundToInt(s.nameSize * 0.62f));
            float chipW = TextWidth(tag, chipPx) + chipPx * 0.8f, chipH = s.nameSize * 0.8f;
            string name = FighterName(baseDef.id).ToUpperInvariant();
            int namePx = Mathf.Max(10, Mathf.RoundToInt(s.nameSize));
            float nameW = TextWidth(name, namePx);
            float chipX = s.right ? s.name.x - nameW - 10 - chipW : s.name.x;
            var chip = new Rect(chipX, s.name.y - s.nameSize * 0.36f - chipH / 2, chipW, chipH);
            HTex(chip, Tex(Color.white), PortColor(i));
            HText(chip, tag, chipPx, Color.white, TextAnchor.MiddleCenter, false);
            BaseText(new Vector2(s.right ? s.name.x : chip.xMax + 10, s.name.y), name, s.nameSize, s.text, s.right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);

            // stocks: the fighter's own head (else the network's pip), as many as fit the box, then "x N"
            if (world.TimeScoring || world.suddenDeath)
                BaseText(new Vector2(s.stocks.x, s.stocks.yMax), "KOs  " + f.stats.kos, s.stocks.height * 1.2f, s.text, TextAnchor.MiddleLeft);
            else
            {
                string sid = f.baseChar ?? f.charId;
                var head = Kit("icons/stock-" + KitId(sid) + ".png");
                var pip = head ?? Board(net, s.right ? "stock-pip-p2" : "stock-pip-p1");
                float d = s.stocks.height * (head != null ? 1.4f : 1), gap = d * 0.15f, sy = s.stocks.center.y - d / 2;
                int fit = Mathf.Max(1, Mathf.FloorToInt((s.stocks.width + gap) / (d + gap)));
                int shown = f.stocks <= fit ? f.stocks : 1;
                for (int k = 0; k < shown; k++) HTex(new Rect(s.stocks.x + k * (d + gap), sy, d, d), pip, Color.white, ScaleMode.ScaleToFit);
                if (shown < f.stocks)
                    BaseText(new Vector2(s.stocks.x + d + gap, s.stocks.center.y + d * 0.36f), "x" + f.stocks, d, s.text, TextAnchor.MiddleLeft);
            }

            if (gone) { BaseText(s.damage, "OUT", s.damageSize * 0.8f, HMuted, TextAnchor.MiddleRight); return; }
            var cur = f.duoMate >= 0 ? world.Controlled(i) : f;
            float p = (float)cur.percent;
            if (p > hudLastPct[i] + 0.5f) hudShakeUntil[i] = Time.unscaledTime + 0.3f;
            hudLastPct[i] = p;
            float shake = Mathf.Max(0, hudShakeUntil[i] - Time.unscaledTime) / 0.3f;
            var jolt = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 7 * shake;
            var col = DamageColor(p, 1);
            if (shake > 0.5f) col = Color.Lerp(col, Color.white, 0.5f);
            string dmg = Mathf.FloorToInt(p) + "%";
            float size = s.damageSize;
            while (size > 12 && TextWidth(dmg, Mathf.RoundToInt(size)) > s.damageMax) size -= 2;
            BaseText(s.damage + jolt, dmg, size, col, TextAnchor.MiddleRight);
        }

        // WAC's round portraits: a copy of the picture cut to a circle (made once per picture).
        readonly Dictionary<Texture2D, Texture2D> roundCuts = new Dictionary<Texture2D, Texture2D>();

        Texture2D RoundCut(Texture2D t)
        {
            if (t == null) return null;
            if (roundCuts.TryGetValue(t, out var c)) return c;
            c = t;
            if (t.isReadable)
            {
                int w = t.width, h = t.height;
                var px = t.GetPixels32();
                float cx = (w - 1) / 2f, cy = (h - 1) / 2f, rad = Mathf.Min(w, h) / 2f, edge = Mathf.Max(1.5f, rad * 0.01f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float a = Mathf.Clamp01((rad - Mathf.Sqrt(dx * dx + dy * dy)) / edge);
                        if (a < 1) { int k = y * w + x; px[k].a = (byte)(px[k].a * a); }
                    }
                c = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
                c.SetPixels32(px);
                c.Apply(true, true);
            }
            roundCuts[t] = c;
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
    }
}
