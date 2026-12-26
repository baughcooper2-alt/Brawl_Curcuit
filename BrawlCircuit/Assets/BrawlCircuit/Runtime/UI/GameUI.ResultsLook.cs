// =============================================================================
// GameUI.ResultsLook.cs - how the results look (what they do is in GameUI.Results.cs): the winner's call over their victory,
// the placings as leaning player cards, and the stats as a broadcast table with the best of each row on gold. Drawn on the
// menus' 1920 x 1080 canvas; see docs/ui-guide.md.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float ResLean = 0.1f;                                  // the tall cards lean less than the plates
        const float ResRowsY = 384, ResRowH = 48, ResLabelW = 340;   // the stats table
        static readonly int[] MostIsBest = { 0, 3, 10 }, LeastIsBest = { 1, 2, 4 }; // (rows of StatRows: KOs, damage given, accuracy; falls, self-destructs, damage taken)

        // Draws on the menus' canvas from the match's own coordinates.
        void OnHubCanvas(Action draw)
        {
            var m = GUI.matrix;
            var c = GUI.color;
            HubCanvas();
            try { draw(); }
            finally { GUI.matrix = m; GUI.color = c; }
        }

        // A navy plate with its thin line and a coloured slab at its head, as on every menu.
        static void ResBar(Rect r, Color head, Color line)
        {
            Slant(Grow(r, 2), CardLean, line);
            Slant(r, CardLean, Hex("#081A33"));
            Slant(new Rect(r.x, r.y, 16, r.height), CardLean, head);
        }

        // What each button does, along the bottom right: the first is the way on, in gold.
        void ResPrompts(params (string key, string what)[] items)
        {
            if (Event.current.type != EventType.Repaint) return;
            TrackInputDevice();
            float x = 1864;
            for (int i = items.Length - 1; i >= 0; i--)
            {
                bool pads = UsePadGlyphs;
                var rk = pads ? RoleKey(items[i].key) : default;
                string key = pads ? rk.text : KeyboardHint(items[i].key);
                float kw = rk.tex != null ? 62 : TextWidth(key, 28) + 30, tw = TextWidth(items[i].what, 32) + 34;
                x -= kw + tw;
                var r = new Rect(x, 1008, kw + tw, 46);
                Slant(r, CardLean, A(Hex("#081A33"), 0.92f));
                Slant(new Rect(r.x, r.y, kw, r.height), CardLean, i == 0 ? LAmber : Hex("#24466F"));
                if (rk.tex != null) HTex(new Rect(r.x + kw / 2 - 20, r.y + 3, 40, 40), rk.tex, Color.white, ScaleMode.ScaleToFit);
                else HText(new Rect(r.x, r.y, kw, r.height), key, 28, i == 0 ? TileInk : Color.white, TextAnchor.MiddleCenter, i != 0);
                HText(new Rect(r.x + kw, r.y, tw, r.height), items[i].what, 32, Color.white);
                x -= 18;
            }
        }

        // Lettering for a player's colour: dark on the light ones (P3's yellow).
        static Color ResInk(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.66f ? TileInk : Color.white;

        // ---------------------------------------------------------------- the victory

        // The winner's victory over the whole screen, their call along the bottom on the victory's beat.
        void DrawShowcase(SimWorld world, float w, float h, float t)
        {
            var stage = game.resultsStage;
            var full = new Rect(0, 0, w, h);
            // (the victory set has no sky: the stadium at night goes under it)
            if (stage == null || stage.winnerTex == null || stage.HasSet) HTex(full, Kit("results/background.png"), Color.white, ScaleMode.ScaleAndCrop);
            if (stage != null && stage.winnerTex != null) GUI.DrawTexture(full, stage.winnerTex, ScaleMode.ScaleAndCrop, stage.HasSet);
            var vd = stage?.Victory;
            bool calm = game.reducedMotion;
            if (vd != null && vd.grain) Grain(new Rect(w * 0.36f, 0, w * 0.64f, h), calm);
            // a sequence that starts in the dark: dimmed, lit up again as its light comes on
            if (vd != null && vd.dim0 >= 0 && !stage.Skipped && stage.SeqTime < vd.dim1 + 0.25f)
            {
                float d = stage.SeqTime < vd.dim1 ? 1 : 1 - (stage.SeqTime - vd.dim1) / 0.25f;
                Fill(full, new Color(0, 0, 0.02f, 0.72f * Mathf.Clamp01(d)), false);
            }
            OnHubCanvas(() =>
            {
                if (stage == null || stage.WinsShown)
                    WinnerCall(world, stage == null ? t - 0.3f : calm || stage.Skipped ? 9 : stage.SeqTime - stage.WinsAt);
                // words a sequence puts up, over the left side
                if (stage?.Banners != null)
                    foreach (var (text, bt, dur, col) in stage.Banners)
                    {
                        float u = Mathf.Clamp01((stage.SeqTime - bt) / Mathf.Max(0.01f, dur));
                        GUI.color = new Color(1, 1, 1, Mathf.Min(1, Mathf.Min(u * 8, (1 - u) * 5)));
                        var r = new Rect(110, 450, 660, 84);
                        ResBar(r, col, A(col, 0.85f));
                        FitText(new Rect(r.x + 40, r.y, r.width - 70, r.height), text, 56, Color.white, TextAnchor.MiddleCenter);
                        GUI.color = Color.white;
                    }
                if (t > 0.6f && sweepAt < 0) ResPrompts(("A", stage != null && !stage.Holding ? "SKIP" : "CONTINUE"));
            });
        }

        // The call: the player's block, the fighter's name opening out beside it, then WINS! landing on gold.
        void WinnerCall(SimWorld world, float since)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool team = world.winnerTeam >= 0, none = !team && world.winner < 0;
            var f = team || none ? null : world.fighters[world.winner];
            var wc = none ? HMuted : WinnerColor(world);
            string name = none ? "NO CONTEST" : team ? FighterView.TeamNames[world.winnerTeam % 4].ToUpper() + " TEAM" : Name(f);
            string tag = f != null ? PortTag(f.port).ToUpperInvariant() : "";
            const float H = 132;
            float tagW = f != null ? Mathf.Clamp(TextWidth(tag, 76) + 56, 140, 300) : 34;
            float nameW = Mathf.Clamp(TextWidth(name, 126) + 110, 360, 900), winsW = none ? 0 : 350;
            float slide = EaseOutCubic(Mathf.Clamp01(since / 0.2f)), open = EaseOutCubic(Mathf.Clamp01((since - 0.08f) / 0.22f)), land = Mathf.Clamp01((since - 0.24f) / 0.13f);
            float x = 960 - (tagW + nameW + winsW) / 2 - (1 - slide) * 1500, y = 852;
            var plate = new Rect(x, y, tagW + nameW * open, H);
            Slant(new Rect(plate.x + 10, y + 12, plate.width + winsW * land, H), CardLean, new Color(0, 0.02f, 0.08f, 0.5f));
            Slant(Grow(plate, 4), CardLean, Color.white);
            Slant(plate, CardLean, Hex("#081A33"));
            Slant(new Rect(plate.x, y, tagW, H), CardLean, wc);
            if (f != null)
            {
                Slant(new Rect(plate.x, y, 16, H), CardLean, FighterMarks("bcsn", f.baseChar ?? f.charId, wc).stripe);
                FitText(new Rect(plate.x + 22, y, tagW - 28, H), tag, 76, ResInk(wc), TextAnchor.MiddleCenter, ResInk(wc) == Color.white);
            }
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((open - 0.9f) * 10));
            FitText(new Rect(plate.x + tagW + 30, y, nameW - 60, H), name, 126, Color.white, TextAnchor.MiddleCenter);
            GUI.color = Color.white;
            if (none || land <= 0) return;
            var gold = new Rect(x + tagW + nameW, y - 12, winsW, H + 24);
            ScaledAbout(gold.center, Mathf.Lerp(1.7f, 1, land * land), () =>
            {
                GUI.color = new Color(1, 1, 1, land);
                Slant(Grow(gold, 4), CardLean, Color.white);
                Slant(gold, CardLean, LAmber);
                HText(gold, "WINS!", 132, TileInk, TextAnchor.MiddleCenter, false);
                GUI.color = Color.white;
            });
            LGlintBar(new Rect(plate.x, y, tagW + nameW + winsW, H), (since - 0.4f) / 0.6f, CardLean, 0.5f);
        }

        // ---------------------------------------------------------------- the placings and the stats

        void DrawPlacements(SimWorld world, float w, float h)
        {
            var places = Placings(world);
            var order = ByPlace(world, places);
            int n = order.Count;
            bool calm = game.reducedMotion;
            float since = Time.unscaledTime - resPhaseAt;
            // how far the cards have gone up into the table's head (0 placings, 1 stats)
            float target = resPhase == 3 ? 1 : 0, from = resPrev == 3 ? 1 : resPrev == 2 && resPhase == 3 ? 0 : target;
            float stat = Mathf.Lerp(from, target, calm ? 1 : EaseOutCubic(Mathf.Clamp01(since / 0.4f)));
            bool dealing = resPhase == 2 && resPrev == 0;
            var full = new Rect(0, 0, w, h);
            HTex(full, Kit("results/background.png"), Color.white, ScaleMode.ScaleAndCrop);
            HTex(full, Tex(Color.white), A(LNavy, Mathf.Lerp(0.45f, 0.72f, stat)));
            OnHubCanvas(() =>
            {
                ResHeader(world, dealing && !calm ? EaseOutCubic(Mathf.Clamp01(since / 0.3f)) : 1);
                // the table: its labels, then a column a player, all of it centred
                float colW = Mathf.Min(480, (1808 - ResLabelW - 20 * n) / n), tx = 960 - (ResLabelW + (colW + 20) * n) / 2;
                float cardW = Mathf.Min(620, (1770 - 44 * (n - 1)) / n), cx = 960 - (cardW * n + 44 * (n - 1)) / 2;
                var cards = new Rect[n];
                var alpha = new float[n];
                var pop = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float ch = places[order[i].port] == 1 ? 760 : 680;
                    var card = new Rect(cx + i * (cardW + 44), 958 - ch, cardW, ch);
                    cards[i] = LerpRect(card, new Rect(tx + ResLabelW + 20 + i * (colW + 20), 150, colW, 216), stat);
                    // dealt in from below, the winner's first; each one's placing lands once it has
                    float di = 0.1f + 0.09f * i, pd = dealing && !calm ? Mathf.Clamp01((since - di) / 0.45f) : 1;
                    if (dealing && pd > 0 && i >= panelsSounded) { panelsSounded = i + 1; game.PlayUi("ui/stamp", i == 0 ? 0.6f : 0.4f); }
                    cards[i].y += (1 - EaseOutBack(pd)) * 260;
                    alpha[i] = Mathf.SmoothStep(0, 1, pd * 1.8f);
                    pop[i] = dealing && !calm ? Mathf.Clamp01((since - di - 0.28f) / 0.3f) : 1;
                }
                if (Event.current.type == EventType.Repaint)
                {
                    // (the fighters over every card, so a wing or a gun can cross into the next)
                    for (int i = 0; i < n; i++) { GUI.color = new Color(1, 1, 1, alpha[i]); ResCard(cards[i], order[i], places[order[i].port], pop[i], stat, world); }
                    for (int i = 0; i < n; i++) { GUI.color = new Color(1, 1, 1, alpha[i]); ResFighter(cards[i], order[i], stat); }
                    for (int i = 0; i < n; i++) { GUI.color = new Color(1, 1, 1, alpha[i]); ResPlate(cards[i], order[i], places[order[i].port], pop[i], stat, world); }
                    GUI.color = Color.white;
                    if (stat > 0.01f) StatsTable(world, order, tx, colW, stat, resPrev == 2 && resPhase == 3 ? since : 9);
                }
                if (resPhase == 3) ResPrompts(("A", "OK"), ("B", "BACK"), (UsePadGlyphs ? "STICK" : "UP / DOWN", "MORE STATS"));
                else ResPrompts(("A", "STATS"));
            });
            if (resPhase == 3 && Event.current.type == EventType.ScrollWheel)
            {
                ScrollStats(Event.current.delta.y > 0 ? 1 : -1);
                Event.current.Use();
            }
        }

        // The page's name on the left, the rules and the stage on the right.
        void ResHeader(SimWorld world, float k)
        {
            var bar = new Rect(66 - 700 * (1 - k), 40, 360, 70);
            ResBar(bar, LAmber, A(LCyan, 0.85f));
            HText(new Rect(bar.x + 44, bar.y, bar.width - 60, bar.height), resPhase == 3 ? "STATS" : "RESULTS", 60, Color.white, TextAnchor.MiddleLeft);
            int num = world.timeBattle ? Mathf.Max(1, game.Rules.minutes) : Mathf.Max(1, world.stocks);
            string info = num + (world.timeBattle ? " MIN" : num == 1 ? " STOCK" : " STOCKS") + "  ·  " + StageName(world.stageId).ToUpperInvariant();
            float iw = Mathf.Min(900, TextWidth(info, 42) + 96);
            var chip = new Rect(1854 - iw + 1000 * (1 - k), 40, iw, 70);
            ResBar(chip, LCyan, A(LCyan, 0.85f));
            FitText(new Rect(chip.x + 40, chip.y, chip.width - 64, chip.height), info, 42, Color.white, TextAnchor.MiddleCenter);
        }

        Color ResColor(Fighter f, SimWorld world) => world.teams ? TeamColor(f.team) : PortColor(f.port);

        // The card behind a fighter: the VS screen's panel in the player's colour, edged gold for a winner.
        void ResCard(Rect r, Fighter f, int place, float pop, float stat, SimWorld world)
        {
            bool first = place == 1;
            Slant(new Rect(r.x + 12, r.y + 14, r.width, r.height), ResLean, new Color(0, 0.02f, 0.08f, 0.45f));
            Slant(Grow(r, first ? 7 : 4), ResLean, first ? LAmber : Color.white);
            Skewed(r, ResLean, () => HTex(r, Kit("vs/panel.png"), Color.Lerp(ResColor(f, world), Color.black, first ? 0 : 0.12f)));
            if (first && pop >= 1) LGlintBar(r, Mathf.Repeat(Time.unscaledTime - resPhaseAt, 5) / 0.9f, ResLean, 0.22f);
        }

        // The fighter, live, standing on their name plate (in the table's head only their top half).
        void ResFighter(Rect r, Fighter f, float stat)
        {
            var stage = game.resultsStage;
            Texture img = stage != null && stage.cardTex.TryGetValue(f.port, out var ct) ? ct : (Texture)FighterPortrait(f);
            if (img == null) return;
            float show = Mathf.Lerp(1, 0.7f, stat), foot = r.yMax - ResPlateH(stat);
            float size = Mathf.Lerp(Mathf.Min(r.height * 0.86f, r.width * 1.36f), 290, stat), wide = size * img.width / Mathf.Max(1f, img.height);
            // (their feet are a little up from the picture's foot: brought down onto the plate)
            var at = new Rect(r.center.x - wide / 2, foot - size * show + size * 0.05f * (1 - stat), wide, size * show);
            GUI.DrawTextureWithTexCoords(at, img, new Rect(0, 1 - show, 1, show), true);
        }

        static float ResPlateH(float stat) => Mathf.Lerp(112, 58, stat);

        // Over the fighter: the name plate along the card's foot and the placing in its top corner.
        void ResPlate(Rect r, Fighter f, int place, float pop, float stat, SimWorld world)
        {
            var pc = ResColor(f, world);
            float ph = ResPlateH(stat), shift = (r.height - ph) / 2 * ResLean; // (moved along the card's own slant)
            var p = new Rect(r.x - shift, r.yMax - ph, r.width, ph);
            Slant(p, ResLean, Hex("#081A33"));
            string tag = PortTag(f.port).ToUpperInvariant();
            int ts = Mathf.RoundToInt(ph * 0.5f);
            float bw = Mathf.Clamp(TextWidth(tag, ts) + ph * 0.42f, ph * 0.9f, r.width * 0.4f);
            Slant(new Rect(p.x, p.y, bw, ph), ResLean, pc);
            Slant(new Rect(p.x, p.y, 12, ph), ResLean, FighterMarks("bcsn", f.baseChar ?? f.charId, pc).stripe);
            FitText(new Rect(p.x + 14, p.y, bw - 18, ph), tag, ts, ResInk(pc), TextAnchor.MiddleCenter, ResInk(pc) == Color.white);
            FitText(new Rect(p.x + bw + 12, p.y, p.width - bw - 28, ph), Name(f), 84, Color.white, TextAnchor.MiddleCenter);
            if (pop <= 0) return;
            string ord = Ordinal(place).ToUpperInvariant();
            var c0 = GUI.color;
            float k = Mathf.Lerp(1, 0.44f, stat) * Mathf.Min(1, r.width / 380 + stat);
            var at = new Vector2(r.x + (r.height / 2) * ResLean + 26, r.y + 10); // the card's top left corner, on its slant
            GUI.color = new Color(1, 1, 1, c0.a * pop);
            ScaledAbout(at, k * (1 + 0.8f * (1 - EaseOutBack(pop))), () =>
            {
                float nw = TextWidth(ord.Substring(0, ord.Length - 2), 190);
                var ink = place == 1 ? TileInk : Color.white;
                if (place == 1)
                {
                    // (a winner's on gold, dark: it reads on any player's colour)
                    var slab = new Rect(at.x - 22, at.y + 8, nw + 112, 168);
                    Slant(Grow(slab, 4), ResLean, Color.white);
                    Slant(slab, ResLean, LAmber);
                }
                HText(new Rect(at.x, at.y, nw, 180), ord.Substring(0, ord.Length - 2), 190, ink, TextAnchor.MiddleLeft, place != 1);
                HText(new Rect(at.x + nw + 6, at.y + 18, 90, 70), ord.Substring(ord.Length - 2), 66, ink, TextAnchor.MiddleLeft, place != 1);
            });
            GUI.color = c0;
        }

        // The table under the heads: the rows in one after another, their numbers counting up, the total, and each player's OK.
        void StatsTable(SimWorld world, List<Fighter> order, float x, float colW, float stat, float into)
        {
            bool calm = game.reducedMotion;
            int n = order.Count;
            float wide = ResLabelW + (colW + 20) * n;
            var rows = order.ConvertAll(f => StatRows(f, world));
            Rect Cell(int i, float y, float h) => new Rect(x + ResLabelW + 20 + i * (colW + 20), y, colW, h);
            float count = calm ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((into - 0.25f) / 0.6f));
            for (int v = 0; v < resVisible && resScroll + v < StatRowCount; v++)
            {
                int k = resScroll + v;
                float a = calm ? stat : EaseOutCubic(Mathf.Clamp01((into - 0.12f - 0.035f * v) / 0.22f)) * stat;
                if (a <= 0) continue;
                GUI.color = new Color(1, 1, 1, a);
                var r = new Rect(x - (1 - a) * 60, ResRowsY + v * ResRowH, wide, ResRowH - 5);
                Slant(r, CardLean, A(Hex(k % 2 == 0 ? "#0D2547" : "#081A33"), 0.94f));
                FitText(new Rect(r.x + 28, r.y, ResLabelW - 30, r.height), k == 0 ? "KOs" : rows[0][k].Item1.ToUpperInvariant(), 34, Hex("#BFD6F5"), TextAnchor.MiddleLeft);
                int best = BestIn(rows, k);
                for (int i = 0; i < n; i++)
                {
                    string val = rows[i][k].Item2;
                    if (k <= 2 && int.TryParse(val, out int iv)) val = Mathf.RoundToInt(iv * count).ToString();
                    if ((k == 1 || k == 2) && val != "0") val = "-" + val; // (falls and self-destructs count against)
                    var c = Cell(i, r.y, r.height);
                    if (i == best) Slant(new Rect(c.center.x - Mathf.Min(90, colW / 2 - 6), c.y, Mathf.Min(180, colW - 12), c.height), CardLean, LAmber);
                    FitText(c, val, 38, i == best ? TileInk : Color.white, TextAnchor.MiddleCenter, i != best);
                }
            }
            // where the list is, when there's more of it
            if (resVisible < StatRowCount)
            {
                GUI.color = new Color(1, 1, 1, stat);
                float area = resVisible * ResRowH - 5, bh = area * resVisible / StatRowCount;
                HTex(new Rect(x + wide + 18, ResRowsY, 8, area), Tex(Color.white), new Color(1, 1, 1, 0.18f));
                HTex(new Rect(x + wide + 18, ResRowsY + (area - bh) * resScroll / (StatRowCount - resVisible), 8, bh), Tex(Color.white), LAmber);
            }
            // the total: KOs less falls (a self-destruct is already one of the falls: SimWorld counts both)
            float ta = calm ? stat : Mathf.Clamp01((into - 0.42f) / 0.25f) * stat, ty = ResRowsY + resVisible * ResRowH + 6;
            float tc = calm ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((into - 0.45f) / 0.6f));
            GUI.color = new Color(1, 1, 1, ta);
            var tot = new Rect(x, ty, wide, 60);
            Slant(tot, CardLean, LCobalt);
            Slant(new Rect(tot.x, tot.y, 16, tot.height), CardLean, LAmber);
            HText(new Rect(tot.x + 34, tot.y, ResLabelW - 40, tot.height), "TOTAL", 46, Color.white, TextAnchor.MiddleLeft);
            for (int i = 0; i < n; i++)
            {
                int shown = Mathf.RoundToInt((order[i].stats.kos - order[i].stats.falls) * tc);
                FitText(Cell(i, tot.y, tot.height), (shown > 0 ? "+" : "") + shown, 54, Color.white, TextAnchor.MiddleCenter);
            }
            // each player's OK
            for (int i = 0; i < n; i++)
            {
                int port = order[i].port;
                bool ok = port < ready.Length && ready[port];
                var c = Cell(i, ty + 74, 62);
                float pulse = calm ? 1 : 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 / LIdlePulse);
                Slant(c, CardLean, ok ? HReady : Color.Lerp(Hex("#C98A10"), LAmber, pulse));
                FitText(new Rect(c.x + 14, c.y, c.width - 28, c.height), ok ? "READY" : ResKey(port) + ": OK", 44, TileInk, TextAnchor.MiddleCenter, false);
            }
            GUI.color = Color.white;
        }

        // The button a player says OK with (on their own any of them does: the one last used is named).
        string ResKey(int port)
        {
            int humans = 0;
            foreach (var p in game.players) if (p.control != "cpu" && p.control != "net") humans++;
            string control = port < game.players.Count ? game.players[port].control : "";
            if (humans <= 1) return UsePadGlyphs ? RoleKey("a").text : "ENTER";
            return control == "kbA" ? "ENTER" : control == "kbB" ? "COMMA" : RoleKey("a", PadOf(control)).text;
        }

        // Which player leads a row (-1: the row isn't a contest, or it's shared).
        static int BestIn(List<List<(string, string)>> rows, int k)
        {
            bool most = Array.IndexOf(MostIsBest, k) >= 0;
            if (!most && Array.IndexOf(LeastIsBest, k) < 0) return -1;
            int best = -1;
            float top = 0;
            bool shared = false;
            for (int i = 0; i < rows.Count; i++)
            {
                if (!float.TryParse(rows[i][k].Item2.TrimEnd('%'), out float v)) return -1;
                if (best < 0 || (most ? v > top : v < top)) { best = i; top = v; shared = false; }
                else if (v == top) shared = true;
            }
            return shared ? -1 : best;
        }
    }
}
