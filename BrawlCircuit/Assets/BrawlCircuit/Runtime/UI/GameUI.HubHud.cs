// =============================================================================
// GameUI.HubHud.cs - the match HUD as a sports broadcast, after the owner's BCSN, CAGE and WAC boards of 2026-12-23. Four
// looks (and RANDOM, a new one each match): BCSN navy and cyan, CAGE worn steel and red, WAC indigo and lavender, PLAIN.
// Chosen in SETTINGS > GRAPHICS > MATCH HUD and kept between runs. All four are laid out the same: the network's tag top
// left, the clock top centre, and a slanted panel a fighter along the bottom, every one reading left to right: portrait
// with the fighter's stripe, name / damage / stocks, the fighter's own gauges, the Surge Meter's three bars (PWR 1, PWR 2,
// ULT). One on one: two wide panels; three or four players, or 2 vs 2: slim ones with the Surge along the bottom.
// Every value is read live from the match. The Move Lab arena keeps the old HUD. See docs/ui-guide.md.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.GameInput;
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

        // Online: the same match goes on in another copy of its world (Sim/Net/Rollback.cs).
        public void Carry(SimWorld was, SimWorld to)
        {
            if (hudRolledFor == was) hudRolledFor = to;
            if (titleFor == was) titleFor = to;
        }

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

        // --- the looks ---------------------------------------------------------------------------------------------------
        // Everything on the 1920 x 1080 canvas; the art (ui/kit/broadcast/v5, twice this size) is drawn by
        // tools/ui/broadcast_art.py, whose measurements these must match.
        const float WideW = 912, WideH = 136, WideOpenW = 672, SlimW = 452, SlimH = 130, SlimOpenH = 100;
        const float WideLean = 0.42f, SlimLean = 0.2f, SegLean = 0.42f, ArtPad = 8;

        class NetLook { public Color line, slash, seg, frame, soft; public bool boxed; }
        static readonly Color HudGold = new Color(1f, 0.79f, 0.2f), HudPercent = new Color(1f, 0.84f, 0.16f);
        static readonly Dictionary<string, NetLook> NetLooks = new Dictionary<string, NetLook>
        {
            ["bcsn"] = new NetLook { line = Hex("#28E0F6"), slash = Hex("#28E0F6"), seg = Hex("#FFB51F"), frame = Hex("#F4E3B0"), soft = Hex("#A9C6DC") },
            ["cage"] = new NetLook { line = Hex("#B4B6BC"), slash = Hex("#E8202E"), seg = Hex("#E8202E"), frame = Hex("#9A9CA4"), soft = Hex("#C4C5CA"), boxed = true },
            ["wac"] = new NetLook { line = Hex("#C4BCFA"), slash = Hex("#A79BF0"), seg = Hex("#B4A2FF"), frame = Hex("#D6CEFF"), soft = Hex("#C6BFEA") },
            ["plain"] = new NetLook { line = Hex("#8C96A8"), slash = Hex("#8C96A8"), seg = Hex("#E8ECF4"), frame = Hex("#8C96A8"), soft = Hex("#B4BCC8") },
        };

        // The stripe beside a fighter's portrait and their stock dots, as on the owner's boards.
        static readonly Color CPink = Hex("#FF2E9A"), CCyan = Hex("#28E0F6"), CLime = Hex("#A8F03C"), CYellow = Hex("#FFC928"), CRed = Hex("#F0263A"),
            CMagenta = Hex("#E044FF"), CHoney = Hex("#FFA61E"), CJade = Hex("#3FE08A"), CTeal = Hex("#35E6C8"), CCrystal = Hex("#2FE6CC"), CBomb = Hex("#FF4B33"), CGas = Hex("#F5E11A");

        static (Color stripe, Color dots) FighterMarks(string net, string id, Color port)
        {
            var (s, d) = id switch
            {
                "grudge" => (net == "cage" ? CRed : CPink, CCyan),
                "kaiser" => (net == "cage" ? CLime : CCyan, CLime),
                "duddud" => (CYellow, CYellow),
                "echo" => (CMagenta, CMagenta),
                "darwin" => (CCyan, CCyan),
                "kroakus" => (CJade, CJade),
                "briggs" => (CHoney, CRed),
                "finn" => (CCyan, CCyan),
                "scourge" => (CHoney, CHoney),
                "cairn" => (CCrystal, CCrystal),
                "maverick" => (CBomb, CHoney),
                "jackpot" => (CYellow, CLime),
                "kurenai" => (CRed, CRed),
                "morana" => (CGas, CHoney),
                _ => (port, port),
            };
            return (s, net == "cage" ? CRed : d);
        }

        Texture2D V5(string piece) => Kit("broadcast/v5/" + piece + ".png");

        // The match's own pictures (plates, clocks, busts, a bar filling), read as it's set up: one read as it first showed
        // held up that frame.
        public void WarmHud()
        {
            foreach (var _ in WarmHudPieces()) { }
            foreach (var f in game.world.fighters) FighterPortrait(f);
            WarmFloods(game.world);
        }

        // Its pictures, one a piece (GameLoop.Loading.cs spreads them over the loading).
        public System.Collections.Generic.IEnumerable<bool> WarmHudPieces()
        {
            string dir = System.IO.Path.Combine(Application.streamingAssetsPath, "ui", "kit", "broadcast", "v5");
            if (System.IO.Directory.Exists(dir))
                foreach (var f in System.IO.Directory.GetFiles(dir, "*.png")) { V5(System.IO.Path.GetFileNameWithoutExtension(f)); yield return true; }
            Kit("fx/bar-filled.png");
            Kit("broadcast/tag-icon.png");
            Kit("callouts/sudden-death.png");
        }

        // Every letter a match can write, read out of the fonts as the game opens: the first use of each looked its kerning up, 15..20 ms
        // a time, on whichever frame a new letter came up.
        void WarmFonts()
        {
            var chars = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++) chars.Append(c);
            chars.Append("\u00b7\u00d7\u2013\u2014\u2019\u2026");
            var all = new GUIContent(chars.ToString());
            HFont(27, TextAnchor.MiddleLeft).CalcSize(all);
            HFont(27, TextAnchor.MiddleLeft, true).CalcSize(all);
            foreach (var st in new[] { title, h2, label, pct, banner, chip, bigName }) st.CalcSize(all);
        }
        void V5Art(float x, float y, float w, float h, string piece) => HTex(new Rect(x - ArtPad, y - ArtPad, w + 2 * ArtPad, h + 2 * ArtPad), V5(piece), Color.white);
        static bool smoothSlants; // (true while a menu page draws: its edges by the shader, GameUI.Slab.cs)
        static void Slant(Rect r, float lean, Color c)
        {
            if (smoothSlants) Slab(r, lean, Flat(c));
            else Skewed(r, lean, () => HTex(r, Tex(Color.white), c));
        }

        // --- the whole broadcast layer ---------------------------------------------------------------------------------
        const float HudPanelFoot = 26; // (the panels' gap from the bottom of the screen)
        const float HudTab = 34;       // (a panel's P1 tab, standing on its top edge, and a little air)
        static float HudPanelH(int shown, SimWorld world) => shown <= 2 ? WideH : world.surge ? SlimH : SlimOpenH;

        // How much of the screen, up from the bottom (0..1), is under the fighters' panels: the camera keeps everyone above it
        // (CameraRig.hudCover). None in the VFX arena, whose panels are along the top.
        public float HudCover(SimWorld world)
        {
            if (world == null || game.arena != null) return 0;
            if (game.HomeRunNow != null) return 0.14f;
            int shown = 0;
            foreach (var f in world.fighters) if (!f.duoSecond) shown++;
            if (shown == 0) return 0;
            float sw = UnityEngine.Screen.width, sh = Mathf.Max(1, UnityEngine.Screen.height), k = Mathf.Min(sw / HW, sh / HH); // (HubCanvas)
            return ((sh - HH * k) / 2 + (HudPanelH(shown, world) + HudPanelFoot + HudTab) * k) / sh;
        }

        void DrawBroadcastHud(SimWorld world)
        {
            var keep = GUI.matrix;
            HubCanvas();
            string net = HudNet(world);
            var look = NetLooks[net];
            var fs = world.fighters;

            // who is shown, left to right: everyone, or (2 vs 2) one team after the other
            var who = new List<int>();
            bool teams = false;
            if (world.teams && fs.Count == 4)
            {
                var a = new List<int>(); var b = new List<int>();
                for (int i = 0; i < 4; i++) (fs[i].team == fs[0].team ? a : b).Add(i);
                if (teams = a.Count == 2 && b.Count == 2) { who.AddRange(a); who.AddRange(b); }
            }
            if (!teams) for (int i = 0; i < fs.Count; i++) if (!fs[i].duoSecond) who.Add(i);

            BoardBug(net);
            BoardClock(net, look, teams ? "DUOS" : who.Count > 2 ? "FREE FOR ALL" : who.Count == 2 ? "SOLO" : "", world);

            bool wide = who.Count <= 2;
            TickFloods(world, wide);
            float w = wide ? world.surge ? WideW : WideOpenW : SlimW, h = HudPanelH(who.Count, world);
            float gap = wide ? world.surge ? 32 : 60 : 18, y = HH - h - HudPanelFoot;
            float x = (HW - who.Count * w - (who.Count - 1) * gap) / 2;
            for (int s = 0; s < who.Count; s++, x += w + gap)
            {
                if (wide) WidePanel(net, look, x, y, who[s], world); else SlimPanel(net, look, x, y, h, who[s], world);
                if (teams && s % 2 == 0 && world.surge && (world.SurgeReady(fs[who[s]]) || world.SurgeReady(fs[who[s + 1]])))
                    TagReady(look, new Rect(x + w - 204, y - 42, 192, 36));
            }
            GUI.matrix = keep;
            DrawOnlineHud(world);
        }

        // The network's tag, top left. (PLAIN has none.)
        void BoardBug(string net)
        {
            if (net == "plain") return;
            V5Art(32, 20, 300, 66, net + "-bug");
            var r = net == "bcsn" ? new Rect(112, 24, 148, 56) : net == "cage" ? new Rect(120, 22, 150, 54) : new Rect(124, 20, 160, 62);
            FitText(r, net.ToUpperInvariant(), 52, Color.white, TextAnchor.MiddleCenter);
        }

        // Top centre: the time left (or how long it's been going with no limit) over the mode, or the rule that matters more.
        void BoardClock(string net, NetLook look, string mode, SimWorld world)
        {
            bool last = false;
            int secs = Mathf.Max(0, world.frame) / 60;
            if (world.timeLeft >= 0 && !world.suddenDeath)
            {
                secs = Mathf.Max(0, world.timeLeft) / 60;
                last = secs < 10 && world.phase == "playing";
            }
            float x = HW / 2 - 130;
            V5Art(x, 14, 260, 78, net + "-clock");
            HText(new Rect(x, 18, 260, 46), (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00"), 46, last ? HCoral : Color.white);
            string under = world.suddenDeath ? "SUDDEN DEATH" : game.run is FirstLesson ? "LESSON" : game.run is ArcadeRun ar ? StopName(ar.Now.kind) : game.run is StoryRun ? "STORY" : game.Online ? game.net != null && game.net.ranked ? "RANKED" : "ONLINE" : game.training ? "TRAINING" : world.endless ? "ENDLESS" : mode;
            HText(new Rect(x, 62, 260, 24), under, 21, world.suddenDeath ? HCoral : look.soft, TextAnchor.MiddleCenter, false);
        }

        void TagReady(NetLook look, Rect r)
        {
            Slant(r, SegLean, new Color(0.04f, 0.05f, 0.1f, 0.94f));
            Slant(new Rect(r.x, r.yMax - 4, r.width, 4), SegLean, new Color(HudGold.r, HudGold.g, HudGold.b, Pulse));
            HTex(new Rect(r.x + 18, r.y + 5, 26, 26), Kit("broadcast/tag-icon.png"), Color.white, ScaleMode.ScaleToFit);
            FitText(new Rect(r.x + 48, r.y, r.width - 62, r.height), "TAG READY", 24, HudGold, TextAnchor.MiddleCenter, false);
        }

        // --- a fighter's panel -------------------------------------------------------------------------------------------

        // One on one: portrait | NAME / 117% / dots over the fighter's own gauges / Surge.
        void WidePanel(string net, NetLook look, float x, float y, int i, SimWorld world)
        {
            var f = world.fighters[i];
            bool gone = f.state == FState.ELIMINATED;
            string id = f.baseChar ?? f.charId;
            var (stripe, dots) = FighterMarks(net, id, PortColor(i));
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, gone ? 0.5f : 1);
            PlayerTab(new Rect(x + 62, y - 26, 0, 27), i, world, WideLean);
            SquadLine(new Rect(x, y - 60, WideOpenW, 52), f);
            V5Art(x, y, world.surge ? WideW : WideOpenW, WideH, net + (world.surge ? "-wide" : "-wide-open"));
            var face = new Rect(x + 13, y + 2, 172 * 132f / 136, 132);
            Slant(new Rect(face.x + 132 * WideLean / 2, face.y, face.width - 132 * WideLean, 132), WideLean, A(stripe, 0.2f)); // (their colour behind them)
            Bust(face, f, id, "wide");
            Slant(new Rect(x + WideH * WideLean / 2, y + 2, 13, WideH - 4), WideLean, stripe);
            FitText(new Rect(x + 188, y + 12, 188, 54), SeatName(f), 48, Color.white, TextAnchor.MiddleLeft);
            Slant(new Rect(x + 384, y + 20, 4, 40), WideLean, look.slash);
            Percent(new Rect(x + 392, y + 8, 122, 60), i, f, world, 60, TextAnchor.MiddleCenter);
            if (!world.endless) Slant(new Rect(x + 518, y + 20, 4, 40), WideLean, look.slash);
            Stocks(new Rect(x + 532, y + 28, 72, 24), f, world, dots);
            if (!gone) KitState(new Rect(x + 176, y + 77, 408, 46), look, f, world);
            if (world.surge && !gone)
            {
                var owner = world.SurgeOwner(f);
                var names = SuperNames(owner, world);
                if (names != null)
                {
                    int buy = SuperBuy(owner, world);
                    SurgeSegments(look, new Rect(x + 628, y + 18, 262, 46), owner, world, world.SurgeReady(f), SuperLabels(names), Vector2.zero, buy);
                    SuperLine(look, new Rect(x + 600, y + 76, 262, 46), i, names, buy);
                }
                else
                {
                bool word = net == "bcsn";
                if (word) FitText(new Rect(x + 626, y + 40, 78, 38), "SURGE", 30, Color.white, TextAnchor.MiddleLeft);
                float sx = word ? x + 712 : x + 636;
                SurgeSegments(look, new Rect(sx, y + 42, x + 878 - sx, 33), owner, world, world.SurgeReady(f), null, new Vector2(-17, 40));
                }
            }
            GUI.color = old;
            if (world.surge && !gone)
            {
                DrawFlood(net, new Rect(x, y, WideW, WideH), WideLean, f, id, i, new Rect(x + 628, y + 18, 262, 46));
                if (floods.ContainsKey(i)) PlayerTab(new Rect(x + 62, y - 26, 0, 27), i, world, WideLean); // (whose it is, over their picture)
            }
            if (!gone && !HasKitState(id)) HudGauges(new Vector2(x + 150, y - 40), f, world);
        }

        // Three or four: portrait | NAME, dots / 117%, gauges / the Surge.
        void SlimPanel(string net, NetLook look, float x, float y, float h, int i, SimWorld world)
        {
            var f = world.fighters[i];
            bool gone = f.state == FState.ELIMINATED;
            string id = f.baseChar ?? f.charId;
            var (stripe, dots) = FighterMarks(net, id, PortColor(i));
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, gone ? 0.5f : 1);
            PlayerTab(new Rect(x + 44, y - 26, 0, 27), i, world, SlimLean);
            SquadLine(new Rect(x, y - 60, SlimW - 10, 52), f);
            V5Art(x, y, SlimW, h, net + (world.surge ? "-slim" : "-slim-open"));
            float bh = h - 4; // (the portrait as tall as the panel, the rest beside it)
            Slant(new Rect(x + 9 + bh * SlimLean / 2, y + 2, bh - bh * SlimLean, bh), SlimLean, A(stripe, 0.2f));
            Bust(new Rect(x + 9, y + 2, bh, bh), f, id, "slim");
            float tx = x + bh + 24; // where the words start
            Slant(new Rect(x + h * SlimLean / 2, y + 2, 9, h - 4), SlimLean, stripe);
            FitText(new Rect(tx + 6, y + 2, x + 346 - tx, 34), SeatName(f), 34, Color.white, TextAnchor.MiddleLeft);
            Stocks(new Rect(x + 356, y + 9, 72, 20), f, world, dots);
            Percent(new Rect(tx - 4, y + 36, 126, 58), i, f, world, 58, TextAnchor.MiddleLeft);
            if (!gone) KitState(new Rect(tx + 128, y + 46, x + 430 - tx - 128, 40), look, f, world, true);
            if (world.surge && !gone)
            {
                var owner = world.SurgeOwner(f);
                var names = SuperNames(owner, world);
                bool supers = names != null;
                SurgeSegments(look, new Rect(tx - 14, y + 94, x + 420 - tx + 14, 30), owner, world, world.SurgeReady(f), supers ? SuperLabels(names) : null, Vector2.zero, supers ? SuperBuy(owner, world) : 0);
            }
            GUI.color = old;
            if (world.surge && !gone)
            {
                DrawFlood(net, new Rect(x, y, SlimW, h), SlimLean, f, id, i, new Rect(tx - 14, y + 94, x + 420 - tx + 14, 30));
                if (floods.ContainsKey(i)) PlayerTab(new Rect(x + 44, y - 26, 0, 27), i, world, SlimLean);
            }
            if (!gone && !HasKitState(id)) HudGauges(new Vector2(x + 60, y - 40), f, world);
        }

        static List<string> SuperNames(Fighter owner, SimWorld world)
        {
            var n = world.surge ? GameData.Character(owner)?.supers?.names : null; // (either METER MODE: the trigger + A buys them in both)
            return n != null && n.Length >= (int)Mech.SURGE_BARS ? new List<string>(n) : null;
        }

        // The bars' names. No name for the first super: the fighter has none, their cheapest takes two bars (Cairn). None for the second: their
        // meter is two halves, a super and the ultimate (Morana).
        static readonly List<string> AllSupers = new List<string> { "SUPER 1", "SUPER 2", "ULT" }, NoFirstSuper = new List<string> { "", "SUPER 2", "ULT" }, Halves = new List<string> { "SUPER", "ULT" };
        static List<string> SuperLabels(List<string> names) => names[0] == "" ? NoFirstSuper : names[1] == "" ? Halves : AllSupers;

        // Which super the meter would play now (Sim/Engine/Meter.cs): 1, 2, 3 (the ultimate), 0 none yet.
        static int SuperBuy(Fighter owner, SimWorld world)
        {
            if (world.SurgeReady(owner)) return 3;
            int bars = Mathf.Min(2, world.SurgeBars(owner));
            return bars == 1 && GameData.Character(owner)?.supers?.super1 == null ? 0 : bars;
        }

        // Under the bars: the buttons (a player's own) and the move they'd play now; nothing filled yet: the first, in grey.
        void SuperLine(NetLook look, Rect r, int i, List<string> names, int buy)
        {
            string name = buy > 0 ? names[buy - 1] : names[0] != "" ? names[0] : names[1];
            if (buy == 0) { FitText(r, name, 32, A(look.soft, 0.6f), TextAnchor.MiddleCenter, false); return; }
            var setup = i < game.players.Count ? game.players[i] : null;
            var art = new List<Texture2D>();
            string key = null;
            if (setup != null && setup.control != "cpu")
            {
                string fam = PadFamily(setup.control);
                if (fam != null) { art.Add(Glyph("rt", fam)); art.Add(Glyph("a", fam)); art.RemoveAll(t => t == null); }
                else if (setup.control.StartsWith("kb")) key = KeyName((setup.control.StartsWith("kbB") ? Controllers.LayoutB : Controllers.LayoutA).amp[0]);
            }
            float gw = art.Count > 0 ? art.Count * 38 : key != null ? 40 : 0, size = 36;
            while (size > 16 && TextWidth(name, (int)size) > r.width - gw - 6) size--;
            float x = r.x + Mathf.Max(0, (r.width - gw - TextWidth(name, (int)size) - 8) / 2);
            foreach (var t in art) { HTex(new Rect(x - 4, r.center.y - 21, 42, 42), t, Color.white, ScaleMode.ScaleToFit); x += 38; }
            if (key != null)
            {
                Slant(new Rect(x, r.center.y - 15, 32, 30), SegLean, Color.white);
                FitText(new Rect(x - 4, r.center.y - 15, 40, 30), key, 24, Hex("#0B1830"), TextAnchor.MiddleCenter, false);
                x += 40;
            }
            FitText(new Rect(x, r.y, r.xMax - x + 6, r.height), name, size, buy == 3 ? HudGold : Color.white, TextAnchor.MiddleLeft);
        }

        // A player's controller as a glyph family (Glyph): null for the keyboard.
        static string PadFamily(string control)
        {
            if (Controllers.IsJoyConPair(control)) return "nintendo";
            if (!control.StartsWith("pad:") || !int.TryParse(control.Substring(4), out int id)) return null;
            foreach (var d in Controllers.Pads())
                if (d.deviceId == id) return FamilyOf(d);
            return null;
        }

        // P1 / CPU / the player's name tag, in their (or their team's) colour, standing on the panel: two of the same fighter stay apart.
        void PlayerTab(Rect r, int i, SimWorld world, float lean)
        {
            var setup = i < game.players.Count ? game.players[i] : null;
            string tag = setup != null && setup.control == "cpu" ? "CPU" : setup != null && !string.IsNullOrEmpty(setup.tag) ? setup.tag : "P" + (i + 1);
            float badge = world.teams ? 26 : 0; // (the team's shape beside it: the teams are told apart without their colours)
            r.width = Mathf.Clamp(TextWidth(tag, 22) + 26 + badge, 54, 226);
            Slant(r, lean, world.teams ? TeamColor(world.fighters[i].team) : PortColor(i));
            FitText(new Rect(r.x + badge, r.y, r.width - badge, r.height), tag, 22, Color.white, TextAnchor.MiddleCenter);
            if (badge > 0) TeamShape(new Rect(r.x + 11, r.center.y - 9, 18, 18), world.fighters[i].team, Color.white);
        }

        // The fighter's face, cut to the panel's slant (a fighter without its own cut: their portrait as it is).
        void Bust(Rect r, Fighter f, string id, string kind)
        {
            var cut = V5("bust-" + KitId(id) + "-" + kind);
            if (cut != null) { HTex(r, InLook(f, id, cut), Color.white); return; }
            var tex = InLook(f, id, HubPortrait(id)) ?? (SkinPortraitId(f) is string spid ? Portrait(spid) : Portrait(id));
            HTex(new Rect(r.x + 14, r.y, r.width - 28, r.height), tex, Color.white, ScaleMode.ScaleToFit);
        }

        // The damage, jolting when it goes up.
        void Percent(Rect r, int i, Fighter f, SimWorld world, float size, TextAnchor a)
        {
            if (f.state == FState.ELIMINATED) { FitText(r, "OUT", size * 0.8f, HMuted, a); return; }
            var cur = f.duoMate >= 0 ? world.Controlled(i) : f;
            if (cur.hpMax > 0) // (a boss: what's left of their health, not a percent)
            {
                if (cur.hp < hudLastPct[i] - 0.5f) hudShakeUntil[i] = Time.unscaledTime + 0.3f;
                hudLastPct[i] = (float)cur.hp;
                FitText(r, Mathf.CeilToInt((float)cur.hp) + " HP", size * 0.72f, cur.hp < cur.hpMax * 0.5 ? HCoral : LAmber, a);
                return;
            }
            float p = (float)cur.percent;
            if (p > hudLastPct[i] + 0.5f) hudShakeUntil[i] = Time.unscaledTime + 0.3f;
            hudLastPct[i] = p;
            float shake = Mathf.Max(0, hudShakeUntil[i] - Time.unscaledTime) / 0.3f;
            var jolt = LCalm ? Vector2.zero : new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 6 * shake;
            // the boards' yellow, warming to orange and red as they get easier to launch
            var col = Color.Lerp(HudPercent, new Color(1f, 0.36f, 0.27f), Mathf.InverseLerp(100, 160, p));
            if (shake > 0.5f) col = Color.Lerp(col, Color.white, 0.5f);
            FitText(new Rect(r.x + jolt.x, r.y + jolt.y, r.width, r.height), Mathf.FloorToInt(p) + "%", size, col, a);
        }

        // Stocks left as round lamps, the lost ones dark; many: one lamp and a number; a time battle: KOs.
        void Stocks(Rect r, Fighter f, SimWorld world, Color c)
        {
            if (world.TimeScoring || world.suddenDeath) { FitText(Grow(r, 6), f.stats.kos + " KO", 28, Color.white, TextAnchor.MiddleCenter); return; }
            if (world.endless) return;
            var dot = V5("icon-dot");
            float d = Mathf.Min(r.height, 22);
            int total = Mathf.Max(game.run?.Line is List<RunSeat> seats && f.port < seats.Count ? seats[f.port].stocks : world.stocks, f.stocks);
            if (total > 3)
            {
                HTex(new Rect(r.x, r.center.y - d / 2, d, d), dot, c);
                FitText(new Rect(r.x + d + 4, r.y - 8, r.width - d, r.height + 16), "×" + f.stocks, 32, Color.white, TextAnchor.MiddleLeft);
                return;
            }
            for (int k = 0; k < total; k++)
            {
                var lamp = new Rect(r.x + k * (d + 4), r.center.y - d / 2, d, d);
                if (k < f.stocks) HTex(lamp, dot, c);
                else { HTex(lamp, dot, new Color(0.62f, 0.66f, 0.74f, 0.55f)); HTex(Grow(lamp, -3), dot, new Color(0.06f, 0.07f, 0.12f, 1)); }
            }
        }

        // The Surge Meter's bars: slanted lamps filling left to right. Each names what it buys: PWR 1 (an amplified special),
        // PWR 2 (a second one), ULT (every bar: the Circuit Breaker, or a break out of a combo), or the fighter's own supers. All full: gold, glowing.
        // `under`: the names below the lamps, moved by this much; zero: inside them. `buy`: the one a press would play now, ringed white.
        void SurgeSegments(NetLook look, Rect r, Fighter owner, SimWorld world, bool ready, List<string> names, Vector2 under, int buy = 0)
        {
            int n = world.BarsOf(owner);
            const float gap = 7;
            float w = (r.width - gap * (n - 1)) / n;
            double bar = 100.0 / n;
            bool full = ready || owner.surge >= 99.9;
            float glow = LCalm ? 1 : Pulse;
            for (int b = 0; b < n; b++)
            {
                var c = new Rect(r.x + b * (w + gap), r.y, w, r.height);
                float fill = full ? 1 : Mathf.Clamp01((float)((owner.surge - b * bar) / bar));
                bool lit = fill >= 0.999f, next = buy == (b == n - 1 ? 3 : b + 1);
                var col = full && !look.boxed ? HudGold : look.seg; // (CAGE's stay red inside the gold)
                Skewed(c, SegLean, () =>
                {
                    var white = Tex(Color.white);
                    if (full) { HTex(Grow(c, 6), white, A(HudGold, 0.16f * glow)); HTex(Grow(c, 4), white, A(HudGold, 0.3f * glow)); }
                    if (next) { HTex(Grow(c, 6), white, A(Color.white, 0.22f * glow)); HTex(Grow(c, 2.5f), white, Color.white); }
                    HTex(c, white, next ? Color.white : lit ? full ? look.boxed ? HudGold : new Color(1f, 0.95f, 0.72f) : look.frame : A(look.frame, 0.55f)); // the frame
                    var inner = Grow(c, -2.5f);
                    HTex(inner, white, new Color(0.03f, 0.035f, 0.06f, 1)); HTex(inner, white, new Color(1, 1, 1, 0.1f));                                       // the dark lamp
                    if (fill <= 0) return;
                    var on = new Rect(inner.x, inner.y, inner.width * fill, inner.height);
                    HTex(on, white, lit ? col : A(col, 0.72f));
                    HTex(new Rect(on.x, on.y, on.width, on.height * 0.38f), white, new Color(1, 1, 1, full ? 0.38f : 0.22f)); // its shine
                    HTex(new Rect(on.x, on.yMax - on.height * 0.22f, on.width, on.height * 0.22f), white, new Color(0, 0, 0, 0.2f));
                });
                string label = names != null ? names[b] : b == n - 1 ? "ULT" : "PWR " + (b + 1);
                if (under != Vector2.zero)
                    FitText(new Rect(c.x + under.x - 2, c.y + under.y, c.width + 4, 26), label, 21, lit ? Color.white : look.soft, TextAnchor.MiddleCenter, false);
                else FitText(c, label, 25, lit && !look.boxed ? new Color(0.09f, 0.05f, 0.04f) : fill > 0.35f ? Color.white : lit ? Color.white : look.soft, TextAnchor.MiddleCenter, !lit || look.boxed);
            }
            BarFilledSting(r, owner, n);
        }

        // --- the fighter's own gauges --------------------------------------------------------------------------------------
        // Read live from the fighter: lit in its colour while it's in play, grey while it isn't. `small`: no words.
        static bool HasKitState(string id) => id is "grudge" or "kaiser" or "duddud" or "echo" or "darwin" or "kroakus" or "briggs" or "finn" or "scourge" or "cairn" or "maverick" or "jackpot" or "kurenai" or "morana";
        readonly float[] crystalWas = new float[8]; // where each one's crystal bar was a moment ago: what a move just took shows pale, then goes
        readonly float[] kitWide = new float[8]; // how wide each fighter's row came out last time: too wide for its place, it's drawn smaller

        void KitState(Rect r, NetLook look, Fighter f, SimWorld world, bool small = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            var m = GUI.matrix;
            float fit = Mathf.Min(1, r.width / Mathf.Max(1, kitWide[f.port % 8]));
            if (fit < 1) GUI.matrix = m * Matrix4x4.Translate(new Vector3(r.x, r.center.y, 0)) * Matrix4x4.Scale(new Vector3(fit, fit, 1)) * Matrix4x4.Translate(new Vector3(-r.x, -r.center.y, 0));
            kitWide[f.port % 8] = KitStateRow(r, look, f, world, small);
            GUI.matrix = m;
        }

        float KitStateRow(Rect r, NetLook look, Fighter f, SimWorld world, bool small)
        {
            var def = GameData.Character(f);
            float x = r.x;
            bool first = true;
            float gap = small ? 7 : 14;

            // the next item's box, `w` wide, with the network's slash before it (or, on CAGE, a frame round it)
            Rect Next(float w, bool lit, Color c, bool framed = true)
            {
                if (!first)
                {
                    if (!look.boxed && !small) { Slant(new Rect(x + gap - 1.5f, r.y + 8, 3, r.height - 16), SegLean, A(look.slash, 0.8f)); x += gap; }
                    x += gap;
                }
                first = false;
                float pad = look.boxed && framed ? small ? 7 : 16 : 0;
                var box = new Rect(x, r.y, w + pad * 2, r.height);
                if (pad > 0)
                {
                    Slant(box, small ? 0.2f : SegLean, A(lit ? c : look.frame, lit ? 0.95f : 0.4f));
                    Slant(Grow(box, -2), small ? 0.2f : SegLean, new Color(0.05f, 0.05f, 0.06f, 1));
                }
                x += box.width;
                return new Rect(box.x + pad, box.y, w, box.height);
            }
            void Icon(string name, float aspect, bool lit, Color c, string word = null)
            {
                float ih = r.height - (small ? look.boxed ? 14 : 8 : 10), iw = ih * aspect;
                float ww = word != null ? TextWidth(word, small ? 24 : 27) + 8 : 0;
                float k = small ? Mathf.Min(1, 72 / iw) : 1;
                var b = Next(iw * k + ww, lit, c);
                HTex(new Rect(b.x, b.center.y - ih * k / 2, iw * k, ih * k), V5("icon-" + name), lit ? c : A(look.soft, 0.42f));
                if (word != null) HText(new Rect(b.x + iw * k + 7, b.y, ww, b.height), word, small ? 24 : 27, lit ? Color.white : look.soft, TextAnchor.MiddleLeft);
            }
            // a filled, slanted chip: the state itself
            void Chip(string name, float aspect, bool lit, Color c, string word)
            {
                if (small || look.boxed) { Icon(name, aspect, lit, c, small ? null : word); return; } // (CAGE's chips are outlined)
                float ih = r.height - 16, iw = ih * aspect, tw = TextWidth(word, 27);
                var b = Next(iw + tw + 38, lit, c, false);
                var ink = new Color(0.06f, 0.05f, 0.08f);
                bool dark = lit && c.g > 0.7f; // (dark type on the light colours)
                Slant(b, SegLean, lit ? c : A(look.frame, 0.5f));
                if (!lit) Slant(new Rect(b.x + 2, b.y + 2, b.width - 4, b.height - 4), SegLean, ink);
                var tc = dark ? ink : lit ? Color.white : look.soft;
                HTex(new Rect(b.x + 15, b.center.y - ih / 2, iw, ih), V5("icon-" + name), tc);
                HText(new Rect(b.x + 15 + iw + 7, b.y, tw + 4, b.height), word, 27, tc, TextAnchor.MiddleLeft, lit && !dark);
            }

            // a slanted bar, `fill` of it full, cut at `marks`; `was`: it was this full a moment ago
            void Track(Rect track, float fill, Color c, float was, params float[] marks) => Skewed(track, SegLean, () =>
            {
                var white = Tex(Color.white);
                Color dark = new Color(0.04f, 0.04f, 0.07f);
                float full = track.width - 4;
                HTex(track, white, A(look.frame, 0.7f));
                HTex(Grow(track, -2), white, dark);
                if (was > fill) HTex(new Rect(track.x + 2, track.y + 2, full * was, track.height - 4), white, new Color(1, 1, 1, 0.75f));
                HTex(new Rect(track.x + 2, track.y + 2, full * fill, track.height - 4), white, c);
                foreach (float m in marks) HTex(new Rect(track.x + track.width * m - 1, track.y + 2, 2, track.height - 4), white, A(dark, 0.8f));
            });

            switch (f.baseChar ?? f.charId)
            {
                case "grudge":
                {
                    int tier = SimWorld.Tier(f, def);
                    Chip("claws", 1, tier > 0, tier == 2 ? CPink : CHoney, tier == 2 ? "UNHINGED" : tier == 1 ? "RILED" : "SCRAPPY");
                    if (def.honey != null)
                    {
                        float fill = Mathf.Clamp01((float)(f.honey / def.honey.max));
                        bool can = f.honey >= def.honey.cost; // enough for one use
                        float ih = small ? 30 : 34, bw = small ? 34 : 96;
                        var b = Next(ih + 8 + bw, can, CHoney);
                        HTex(new Rect(b.x, b.center.y - ih / 2, ih, ih), V5("icon-honey"), can ? CHoney : A(look.soft, 0.6f));
                        var uses = new List<float>();
                        for (double c = def.honey.cost; c < def.honey.max - 1; c += def.honey.cost) uses.Add((float)(c / def.honey.max));
                        Track(new Rect(b.x + ih + 8, b.center.y - 8, bw, 16), fill, can ? CHoney : A(CHoney, 0.6f), 0, uses.ToArray());
                    }
                    Icon("shield", 1, f.armorHits > 0 || def.grudge != null && f.percent >= def.grudge.armorAt, CCyan);
                    break;
                }
                case "kaiser":
                {
                    Chip("waves", 1.5f, f.recon, CLime, "RECON");
                    bool marked = false;
                    foreach (var o in world.fighters) marked |= o != f && o.markTimer > 0 && o.markBy == f.port;
                    Icon("target", 1, marked, CRed);
                    bool up = f.droneLeft > 0;
                    Icon("drone", 1.5f, up, CLime, up ? Mathf.CeilToInt(f.droneLeft / 60f) + "s" : null);
                    break;
                }
                case "duddud":
                    // where his blasters are: on the backpack's arms, or in his hands
                    if (f.recon) Icon("blasters", 2, true, CYellow, small ? null : "HANDS"); else Icon("arms", 2, true, CYellow, small ? null : "ARMS");
                    // his cannon: how loaded, then full until the big shot is fired
                    if (def.overcharge != null && def.overcharge.load > 0)
                        Chip("cannon", 1, f.overcharge > 0 || f.cannonLoad > 0, f.overcharge > 0 ? CRed : CHoney, f.overcharge > 0 ? "FULL" : f.cannonLoad + "/" + def.overcharge.load);
                    break;
                case "echo":
                {
                    bool disc = false;
                    foreach (var p in world.projectiles) disc |= p.owner == f.port && p.id == "sonarDisc";
                    Icon("waves", 1.5f, disc, CMagenta, small ? null : "SONAR");
                    break;
                }
                case "kroakus":
                {
                    // his crescent: on his back, out there, or on its way home; his chain: on his hip, thrown, or being hauled in
                    int blade = world.BladeState(f, def), chain = SimWorld.KunaiState(f);
                    Chip("crescent", 1, blade != 1, blade == 2 ? CHoney : CJade, blade == 0 ? "READY" : blade == 1 ? "OUT" : "RETURNING");
                    Icon("kunai", 1, true, chain == 0 ? CJade : chain == 1 ? CRed : CHoney, small ? null : chain == 0 ? "READY" : chain == 1 ? "ATTACHED" : "RETRACTING");
                    break;
                }
                case "briggs":
                {
                    // who's in his crate and for how much longer; his boulder, how big it's got
                    float left = (float)world.CargoLeft(f, def), grown = 0;
                    foreach (var p in world.projectiles) if (p.owner == f.port && p.id == "boulder" && !p.dead) grown = Mathf.Max(grown, (float)p.big);
                    Chip("crate", 1, left > 0, left > 0.35f ? CHoney : CRed, left > 0 ? Mathf.CeilToInt(left * 100) + "%" : "EMPTY");
                    Icon("rock", 1, grown > 0, CHoney, grown > 0 ? "×" + grown.ToString("0.0") : null);
                    break;
                }
                case "finn":
                {
                    // his puddles still lying about; what's in his belly, ready to spit
                    int pools = 0;
                    foreach (var p in world.puddles) if (p.kind == SimWorld.Pool && p.owner == f.port) pools++;
                    Icon("drop", 1, pools > 0, f.swift > 0 ? CLime : CCyan, pools > 0 ? "×" + pools : null);
                    Icon("bubble", 1, f.belly != 0, CHoney, f.belly != 0 && !small ? "FULL" : null);
                    break;
                }
                case "scourge":
                    // his anchor: on his arm, or out there on its chain (he's lighter and quicker without it)
                    Chip("anchor", 1, !f.anchorOut, f.anchorOut ? CRed : CTeal, f.anchorOut ? "OUT" : "HOME");
                    break;
                case "cairn":
                {
                    // his crystal, cut in thirds (the biggest shard takes one); its icon is grey while a blow has stopped it growing.
                    // Plated: for how much longer
                    if (def.cairn == null) break;
                    int slot = f.port % 8;
                    float fill = Mathf.Clamp01((float)(f.crystal / def.cairn.bar.full));
                    crystalWas[slot] = Mathf.Max(fill, Mathf.MoveTowards(Mathf.Min(1, crystalWas[slot]), fill, Time.unscaledDeltaTime * 0.5f));
                    bool full = fill >= 0.999f, growing = f.crystalWait <= 0 && f.plating <= 0 || full;
                    float ih = small ? 30 : 34, bw = small ? 96 : f.plating > 0 ? 200 : 280, bh = small ? 20 : 24;
                    var b = Next(ih + 8 + bw, full, CCrystal);
                    HTex(new Rect(b.x, b.center.y - ih / 2, ih, ih), V5("icon-crystal"), growing ? CCrystal : A(look.soft, 0.6f));
                    Track(new Rect(b.x + ih + 8, b.center.y - bh / 2, bw, bh), fill, full ? Color.Lerp(CCrystal, Color.white, 0.35f) : CCrystal, crystalWas[slot], 1 / 3f, 2 / 3f);
                    if (f.plating > 0) Icon("shield", 1, true, CCyan, small ? null : Mathf.CeilToInt(f.plating / 60f) + "s");
                    break;
                }
                case "maverick":
                {
                    // his rack, bomb by bomb; on solid ground the next one fills from the bottom while it's on its way
                    if (def.maverick == null) break;
                    int full = def.maverick.bombs;
                    float ih = r.height - (small ? look.boxed ? 16 : 12 : 10), step = ih * 0.86f;
                    if (small) step *= Mathf.Min(1, 96 / (step * full));
                    var b = Next(step * (full - 1) + ih, f.bombs > 0, CBomb);
                    var icon = V5("icon-bomb");
                    float next = world.Reloading(f, def.maverick) ? 1 - Mathf.Clamp01(f.bombWait / (float)def.maverick.reload) : 0;
                    for (int i = 0; i < full; i++)
                    {
                        var at = new Rect(b.x + i * step, b.center.y - ih / 2, ih, ih);
                        HTex(at, icon, i < f.bombs ? CBomb : A(look.soft, 0.34f));
                        if (i != f.bombs || next <= 0) continue;
                        var was = GUI.color;
                        GUI.color = was * CHoney; // (the part of it that's there)
                        GUI.DrawTextureWithTexCoords(new Rect(at.x, at.yMax - ih * next, ih, ih * next), icon, new Rect(0, 0, 1, next));
                        GUI.color = was;
                    }
                    break;
                }
                case "kurenai": // the moon in her sword (or how long her ghost has left), her spirit fire
                {
                    var moon = def.kurenai.moon;
                    Icon("moon", 1, f.moon > 0, f.moon >= moon.full ? CYellow : CPink, f.ghostOn ? Mathf.CeilToInt(f.moon / 60f) + "s" : f.moon > 0 ? Mathf.FloorToInt(f.moon * 100f / moon.full) + "%" : null);
                    Icon("foxfire", 1, f.spiritLeft > 0, CRed, f.spiritLeft > 0 ? Mathf.CeilToInt(f.spiritLeft / 60f) + "s" : null);
                    break;
                }
                case "morana":
                {
                    // what is left on her back for this life: her tank, her globs of resin; and her mask, until it goes
                    var kit = def.morana;
                    float ih = small ? 30 : 34, bw = small ? 62 : 150, fill = Mathf.Clamp01(f.gas / (float)kit.tank);
                    var b = Next(ih + 8 + bw, f.gas > 0, CGas);
                    HTex(new Rect(b.x, b.center.y - ih / 2, ih, ih), V5("icon-tank"), f.gas > 0 ? CGas : A(look.soft, 0.42f));
                    Track(new Rect(b.x + ih + 8, b.center.y - 9, bw, 18), fill, fill > 0.25f ? CGas : CHoney, 0);
                    Icon("resin", 1, f.resin > 0, CGas, small ? f.resin.ToString() : "\u00d7" + f.resin);
                    Icon("gasmask", 1, !f.unmasked, CGas, small || !f.unmasked ? null : "OFF");
                    break;
                }
                case "jackpot":
                {
                    // what the slot machine paid and how many hits it's good for; his dice, while they're out
                    if (f.junk > 0) Chip(f.junk == SimWorld.Umbrella ? "umbrella" : f.junk == SimWorld.Lid ? "lid" : "bag", 1, !f.lidOut, f.lidOut ? CCyan : CYellow, f.lidOut ? "OUT" : "×" + f.junkHits);
                    bool rolling = false;
                    foreach (var p in world.projectiles) if (!p.dead && p.owner == f.port && p.id == "die") rolling = true;
                    Icon("dice", 1, rolling, CLime);
                    break;
                }
                case "darwin":
                {
                    int punches = Mathf.Max(0, f.gauntletR) + Mathf.Max(0, f.gauntletL);
                    Icon("fist", 1, punches > 0, CMagenta, punches > 0 ? "×" + punches : null);
                    Icon("brain", 1, f.eureka > 0, CPink, f.eureka > 0 ? "×" + f.eureka : null);
                    // his banana shield: up, on its way back (seconds), ready; his boots: one, both, seconds left while they're on
                    Icon("banana", 1, f.wardCool <= 0, CYellow, f.wardOn != 0 ? "OUT" : f.wardCool > 0 ? Mathf.CeilToInt(f.wardCool / 60f) + "s" : null);
                    Icon("boot", 1, f.bootR || f.bootL, CCyan, f.bootsOn ? Mathf.CeilToInt(f.bootsLeft / 60f) + "s" : f.bootR && !f.bootL ? "1/2" : null);
                    break;
                }
            }
            return x - r.x;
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

        // A Surge bar filling: the move FX pack's bar-filled sting (ui/kit/fx/bar-filled.png, 4 x 4 frames at 30 a
        // second) on the end of the bar that just filled.
        readonly Dictionary<int, int> barsShown = new Dictionary<int, int>();
        readonly Dictionary<int, (float at, int bar)> barSting = new Dictionary<int, (float, int)>();
        void BarFilledSting(Rect r, Fighter owner, int n)
        {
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

        // Each fighter's own gauges (shots, stamina, M&M's pair, studs, dumplings, soul / cards), as on the old HUD, in a
        // strip just above their frame.
        void HudGauges(Vector2 at, Fighter f, SimWorld world)
        {
            var def = GameData.Character(f);
            DrawMeter(new Rect(at.x + 160, at.y, 260, 8), f, def);
            if (f.duoMate >= 0) DrawDuo(new Rect(at.x + 160, at.y - 40, 300, 28), f, world.fighters[f.duoMate], def);
            if (def.studs != null) DrawStuds(new Vector2(at.x + 20, at.y - 10), f, def);
            if (def.dumplings != null) DrawDumplings(new Vector2(at.x + 20, at.y - 10), f, def);
            if (def.soul != null && def.soul.hud == "cards") DrawCards(new Vector2(at.x + 16, at.y - 30), f, def);
            else if (def.soul != null) DrawSoul(new Vector2(at.x + 40, at.y - 14), f, def);
        }
    }
}
