// =============================================================================
// GameUI.PickLook.cs - how the CHARACTER SELECT looks, in the match broadcast's language (what its buttons do is in
// GameUI.HubSelect.cs):
//   the roster    big hexagons in a honeycomb, each fighter's head standing out of its frame; the one a player is on lights up
//                 in that player's colour with their tag on its foot (two on one: a ring outside a ring). Art: ui/kit/pick.
//   the fighters  live in 3D, each over their player's card
//   the cards     the fighter's stripe, the player's block, the name (wiping in as it changes) and what that player does next
//   a computer    its level as nine bars, and REMOVE with three or four players
//   solo          the fighter's weight, speed and jumps, measured against the rest of the roster
// Reduced motion: no slides, pulses or glints.
// =============================================================================
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float CardLean = 0.3f;
        readonly float[] pickReadyAt2 = { -10, -10, -10, -10 };

        // Rows of the roster on show: those with a fighter in them, and never fewer than two.
        int PickRows
        {
            get
            {
                int last = 0;
                for (int i = 0; i < PickFlow.Slots; i++) if (pick.slots[i] != null) last = i;
                return Mathf.Max(2, last / PickFlow.Cols + 1);
            }
        }

        // Rows of four, every other one shifted half a hexagon (the grid's steps stay PickFlow's four columns).
        Rect TileRect(int i)
        {
            bool full = PickRows > 2; // (all twelve places taken: smaller, to keep clear of the fighters)
            float w = PickSolo ? full ? 158 : 184 : full ? 138 : PickMany ? 164 : 174, h = w * 166f / 192, step = w + 8;
            int col = i % PickFlow.Cols, row = i / PickFlow.Cols;
            float x = PickSolo ? 60 : 960 - (PickFlow.Cols + 0.5f) * step / 2, y = PickSolo ? 200 : 210;
            return new Rect(x + (col + row % 2 * 0.5f) * step, y + row * (h + 14), w, h);
        }

        // Each player's card along the bottom. Solo: P1's under their fighter, the computer's under its own.
        Rect SeatPanel(int s) => PickMany ? new Rect(56 + s * 460, 828, 424, 118)
            : PickSolo ? s == 0 ? new Rect(890, 838, 610, 118) : new Rect(1546, 604, 326, 92)
            : new Rect(s == 0 ? 60 : 1270, 828, 590, 118);

        // A piece of a leaning card, moved along so its own slant lines up with the card's.
        static Rect OnCard(Rect card, float x, float y, float w, float h)
            => new Rect(card.x + x + (card.height / 2 - (y + h / 2)) * CardLean, card.y + y, w, h);

        // The button that confirms, as it's marked on that player's own controller.
        string ConfirmKey(PickHand h) => h?.pad != null ? RoleKey("a", h.pad).text : "ENTER";

        void DrawPick()
        {
            if (pick == null) return;
            var e = Event.current;
            if (e.type == EventType.Repaint) pickHover = -1;
            if (pickRules && e.type == EventType.MouseDown) e.Use(); // (the rules are over everything here)
            bool solo = PickSolo;
            if (solo)
            {
                LPreview(0, PickShown(0), -1, new Rect(880, 150, 640, 760), 0, PickAlt(0));
                LPreview(1, PickShown(1), -1, new Rect(1540, 170, 340, 420), 1, PickAlt(1));
            }
            else if (PickMany)
                for (int s = 0; s < pick.Count; s++)
                    LPreview(PedSlot(s), PickShown(s), s < 2 ? 1 : -1, new Rect(50 + s * 460 + 40, 330, 360, 430), s, PickAlt(s));
            else
            {
                LPreview(0, PickShown(0), 1, new Rect(40, 180, 520, 600), 0, PickAlt(0));
                LPreview(1, PickShown(1), -1, new Rect(1360, 180, 520, 600), 1, PickAlt(1));
            }

            // in the arena: each platform's lights in its player's colour once they've picked, green once they're ready
            if (menuWorld != null)
                for (int s = 0; s < pick.Count; s++)
                {
                    var st = pick.seats[s];
                    var lc = st.ready ? HReady : st.pick != null ? SeatColor(s) : Color.clear;
                    if (lc.a > 0) menuWorld.Led(WorldSpot(PedSlot(s)), lc);
                }

            // the roster comes in one hexagon after another; once everyone's ready it steps aside for READY TO BRAWL and the stage
            float rosterA = !pick.AllReady ? 1 : LCalm ? 0 : 1 - Mathf.Clamp01((Time.unscaledTime - pickReadyAt) / 0.15f);
            var c0 = GUI.color;
            var m0 = GUI.matrix;
            // (those a player is on last, over their neighbours)
            for (int pass = 0; pass < 2 && rosterA > 0.01f; pass++)
                for (int i = 0; i < PickRows * PickFlow.Cols; i++)
                {
                    if (PickOn(i) != (pass == 1)) continue;
                    float a = rosterA * (LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - hubGoT - i * LRosterStagger) / 0.25f)));
                    GUI.matrix = m0 * Matrix4x4.Translate(new Vector3(0, 24 * (1 - a), 0));
                    GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * a);
                    DrawHexTile(i);
                }
            GUI.matrix = m0;
            if (solo && rosterA > 0.01f)
            {
                GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * rosterA);
                DrawFighterStats(PickShown(pick.Active(0)), new Rect(60, PickRows > 2 ? 660 : 586, 780, 170));
            }
            GUI.color = c0;

            if (pick.AllReady) DrawStageCard(solo ? new Rect(110, 345, 700, 420) : PickMany ? new Rect(690, 365, 540, 390) : new Rect(650, 370, 620, 420));
            else if (!solo)
            {
                int at = pick.Active(0);
                string wait = at > 0 && !pick.seats[at].ready ? "P1: PICK " + SeatName(at) + "'S FIGHTER" : "WAITING FOR PLAYERS";
                var strip = PickMany ? new Rect(710, PickRows > 2 ? 660 : 570, 500, 58) : new Rect(720, PickRows > 2 ? 680 : 600, 480, 58);
                Slant(Grow(strip, 2), CardLean, A(LCyan, 0.7f));
                Slant(strip, CardLean, Hex("#081A33"));
                FitText(new Rect(strip.x + 24, strip.y, strip.width - 48, strip.height), wait, 36, Color.white, TextAnchor.MiddleCenter);
            }

            for (int s = 0; s < pick.Count; s++) DrawSeatCard(s, SeatPanel(s));
            if (PickCanAdd) DrawAddPlayer(solo ? new Rect(1552, 838, 314, 62) : PickMany ? new Rect(SeatPanel(3).x + 20, 852, 384, 70) : new Rect(780, 862, 360, 62));
            for (int s = 0; s < pick.Count; s++)
            {
                var sp = SeatPanel(s);
                if (solo && s == 0) DrawTagPlate(0, new Rect(60, PickRows > 2 ? 860 : 790, 380, 50));
                else DrawTagPlate(s, new Rect(sp.x + 26, sp.y - 60, 340, 48));
                if (!pick.seats[s].cpu) continue;
                if (PickMany) DrawRemove(s, new Rect(sp.x + 26, sp.y - 60, 166, 48));
                DrawLevel(s, solo ? new Rect(1552, 714, 314, 54) : PickMany ? new Rect(sp.x + 204, sp.y - 60, 224, 48) : new Rect(sp.xMax - 304, sp.y - 62, 300, 50));
            }
            if (solo || !PickMany && pick.seats[1].cpu)
            {
                // (the button that joins, as the controller nobody has yet letters it)
                UnityEngine.InputSystem.InputDevice free = null;
                foreach (var d in Controllers.Pads()) if (free == null && d != hands[0]?.pad) free = d;
                var jr = new Rect(1500, 912, 400, 34);
                if (free != null && (hands[0]?.pad != null || UsePadGlyphs))
                    KeyLine(jr, 24, free, LCyan, ("", "PLAYER 2: PRESS"), ("a", hands[0]?.pad != null ? "(OR ENTER) TO JOIN" : "TO JOIN"));
                else if (hands[0]?.pad != null) HBody(jr, "PLAYER 2: PRESS ENTER TO JOIN", 24, LCyan);
            }
            if (pick == null) return;
            for (int s = 0; s < pick.Count; s++) DrawTagMenu(s, solo && s == 0 ? new Rect(60, 850, 600, 118) : SeatPanel(s));
            DrawFightBanner();
            if (pickRules) DrawPickRules(); // (GameUI.RulesPanel.cs)
            DrawVs();
        }

        // The top strip: the logo, SELECT FIGHTER, and how many are playing.
        void LPickHeader()
        {
            HTex(NavLogoRect, LogoTex(false), Color.white, ScaleMode.ScaleToFit);
            var bar = new Rect(316, 40, 560, 70);
            Slant(Grow(bar, 2), CardLean, A(LCyan, 0.85f));
            Slant(bar, CardLean, Hex("#081A33"));
            Slant(new Rect(bar.x, bar.y, 16, bar.height), CardLean, LAmber);
            HText(new Rect(bar.x + 44, bar.y, bar.width - 60, bar.height), "SELECT FIGHTER", 60, Color.white, TextAnchor.MiddleLeft);
            if (pick == null) return;
            if (PickMany) { DrawTeamsChip(new Rect(1370, 40, 500, 70)); return; }
            var chip = new Rect(1560, 40, 310, 70);
            Slant(Grow(chip, 2), CardLean, A(LCyan, 0.85f));
            Slant(chip, CardLean, Hex("#081A33"));
            HTex(new Rect(chip.x + 32, chip.y + 14, 42, 42), KitIcon(PickSolo ? "solo" : "teams"), Color.white, ScaleMode.ScaleToFit);
            FitText(new Rect(chip.x + 88, chip.y, chip.width - 116, chip.height), pickTraining ? "TRAINING" : PickSolo ? "SOLO" : PickMany ? pick.Count + " PLAYERS" : "VERSUS",
                    42, Color.white, TextAnchor.MiddleLeft);
        }

        // ---------------------------------------------------------------- the roster

        // Whether a seat is on hexagon `i`: choosing there (a computer only while P1 picks for it), or has picked its fighter.
        bool SeatOn(int s, int i)
        {
            var seat = pick.seats[s];
            if (pick.slots[i] == null) return false;
            if (seat.pick != null) return seat.pick == pick.slots[i];
            return seat.focus == i && (s == 0 || !seat.cpu || pick.Active(0) == s);
        }

        bool PickOn(int i)
        {
            for (int s = 0; s < pick.Count; s++) if (SeatOn(s, i)) return true;
            return false;
        }

        readonly float[] hexLit = new float[PickFlow.Slots];

        void DrawHexTile(int i)
        {
            var r = TileRect(i);
            float u = r.width / 192;
            Rect Art(Rect q) => Grow(q, 30 * u); // (the pictures' room round the hexagon)
            string id = pick.slots[i];
            var e = Event.current;
            if (id == null)
            {
                HTex(Art(r), Kit("pick/hex-empty.png"), Color.white);
                HTex(new Rect(r.center.x - 18, r.center.y - 18, 36, 36), Bc("Icons/lock.png"), A(HMuted, 0.55f), ScaleMode.ScaleToFit);
                return;
            }
            bool hover = hubMouse && r.Contains(e.mousePosition);
            if (e.type == EventType.Repaint && hover)
            {
                pickHover = i;
                var s = pick.seats[pick.Active(0)];
                if (!s.ready && s.focus != i) { s.focus = i; HubSfx("pick_move", 0.55f); }
            }
            int n = 0, first = -1;
            bool choosing = false;
            for (int s = 0; s < pick.Count; s++)
                if (SeatOn(s, i)) { n++; if (first < 0) first = s; choosing |= pick.seats[s].pick == null; }
            if (e.type == EventType.Repaint)
                hexLit[i] = LCalm ? n > 0 ? 1 : 0 : Mathf.MoveTowards(hexLit[i], n > 0 ? 1 : 0, Time.unscaledDeltaTime / 0.12f);
            float f = EaseOutCubic(hexLit[i]);
            float press = LCalm ? 0 : Mathf.Clamp01(1 - (Time.unscaledTime - pickPressAt[i]) / 0.21f);
            float dip = 1 - 0.06f * Mathf.Sin(press * Mathf.PI);
            ScaledAbout(r.center, (1 + 0.07f * f) * dip, () =>
            {
                HTex(Art(r), Kit("pick/hex-plate.png"), Color.white);
                if (first >= 0)
                {
                    HTex(Art(r), Kit("pick/hex-lit.png"), A(SeatColor(first), 0.8f * f));
                    float beat = choosing && !LCalm ? 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 6) : 1;
                    int ring = 0;
                    for (int s = pick.Count - 1; s >= 0; s--)
                        if (SeatOn(s, i))
                        {
                            int k = n - 1 - ring++; // (the first player's innermost)
                            var rc = A(Color.Lerp(SeatColor(s), Color.white, 0.12f), beat * f);
                            ScaledAbout(r.center, 1 + 0.075f * k, () => HTex(Art(r), Kit("pick/hex-ring.png"), rc));
                        }
                }
                var art = Kit("pick/hex-" + KitId(id) + ".png");
                if (art != null)
                {
                    float k = 1 + 0.05f * f; // (the fighter leans in; their foot stays on the hexagon's)
                    var a = Art(r);
                    HTex(new Rect(a.center.x - a.width * k / 2, r.yMax - (r.yMax - a.y) * k, a.width * k, a.height * k), art, Color.white);
                }
                else if (HubPortrait(id) is Texture2D pic)
                    HTex(new Rect(r.x + r.width * 0.2f, r.y + r.height * 0.1f, r.width * 0.6f, r.height * 0.8f), pic, Color.white, ScaleMode.ScaleToFit);
            });
            // who: their tags across its foot, a check once they've readied
            const float tw = 62, th = 30;
            int j = 0;
            for (int s = 0; s < pick.Count; s++)
            {
                if (!SeatOn(s, i)) continue;
                bool ready = pick.seats[s].ready;
                float x = r.center.x + (j++ - (n - 1) / 2f) * (tw - 6) - tw / 2, y = r.yMax - 16 + 4 * f;
                var t = new Rect(x, y, tw, th);
                Slant(Grow(t, 2), CardLean, Hex("#081A33"));
                Slant(t, CardLean, SeatColor(s));
                if (ready)
                {
                    var c = new Rect(t.center.x - 17, t.y - 26, 40, 24);
                    Slant(Grow(c, 2), CardLean, Hex("#081A33"));
                    Slant(c, CardLean, HReady);
                    HTex(new Rect(c.center.x - 11, c.center.y - 11, 22, 22), Bc("Icons/confirm.png"), Color.white, ScaleMode.ScaleToFit);
                }
                HText(t, pick.seats[s].cpu && pick.Count == 2 ? "CPU" : "P" + (s + 1), 26, Color.white);
            }
        }

        // ---------------------------------------------------------------- the players' cards

        readonly string[] cardId = new string[PickFlow.MaxSeats];
        readonly float[] cardAt = { -10, -10, -10, -10 };

        void DrawSeatCard(int s, Rect r)
        {
            var seat = pick.seats[s];
            string id = PickShown(s);
            if (id != cardId[s]) { cardId[s] = id; cardAt[s] = Time.unscaledTime; }
            bool small = r.width < 400, wide = r.width > 500, cpu = seat.cpu, turn = !seat.ready && (!cpu || pick.Active(0) == s);
            var pc = PickTeams ? TeamColor(PickTeam(s)) : SeatColor(s);
            Slant(new Rect(r.x + 8, r.y + 10, r.width, r.height), CardLean, new Color(0, 0.02f, 0.08f, 0.35f));
            Slant(Grow(r, turn || seat.ready ? 4 : 2), CardLean, seat.ready ? HReady : turn ? pc : A(pc, 0.55f));
            Slant(r, CardLean, Hex("#081A33"));
            Slant(new Rect(r.x + r.width * 0.62f, r.y, r.width * 0.16f, r.height), CardLean, new Color(0.16f, 0.5f, 0.82f, 0.16f));
            float sw = small ? 10 : 14, bw = small ? 66 : wide ? 104 : 80;
            Slant(new Rect(r.x, r.y, sw, r.height), CardLean, id != null ? FighterMarks("bcsn", id, pc).stripe : pc);
            var block = new Rect(r.x + sw + 6, r.y, bw, r.height);
            Slant(block, CardLean, pc);
            if (cpu && PickMany)
            {
                HText(new Rect(block.x, block.y + 16, bw, 50), "P" + (s + 1), 46, Color.white);
                HText(new Rect(block.x - 8, block.y + 64, bw, 34), "CPU", 28, Color.white);
            }
            else HText(block, cpu ? "CPU" : "P" + (s + 1), small ? 32 : cpu ? 46 : 62, Color.white);
            if (PickTeams) TeamBadge(new Vector2(r.xMax - 34, r.y + 30), 36, PickTeam(s));

            float left = sw + bw + 28, nh = r.height * 0.6f;
            float w = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - cardAt[s]) / 0.22f));
            var name = OnCard(r, left, 2, r.width - left - (PickTeams ? 66 : 24), nh);
            name.x += 30 * (1 - w);
            FitText(name, id != null ? FighterName(id).ToUpperInvariant() : "-", small ? 44 : wide ? 76 : 58, A(Color.white, w), TextAnchor.MiddleLeft);

            // what this player does next, gold when it's theirs to do
            string key = ConfirmKey(cpu ? hands[0] : hands[s]);
            bool lockIn = turn && seat.pick != null;
            string status = seat.ready ? "READY" : lockIn ? key + ": READY" : turn ? cpu ? "P1 IS CHOOSING" : "CHOOSING" : "WAITING";
            float h = r.height - nh - 10;
            var bar = OnCard(r, left, nh, small ? 190 : wide ? 250 : 176, h);
            float pulse = lockIn && !LCalm ? 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 / LIdlePulse) : 1;
            Slant(bar, CardLean, seat.ready ? HReady : lockIn ? Color.Lerp(Hex("#C98A10"), LAmber, pulse) : turn ? Hex("#1C5CAE") : Hex("#24364F"));
            FitText(new Rect(bar.x + 14, bar.y, bar.width - 28, bar.height), status, small ? 24 : 30, lockIn ? TileInk : Color.white, TextAnchor.MiddleCenter, !lockIn);

            // the colour, for a fighter with more than one: their head in it and its name
            if (!small && id != null && PickSkins(id) is View.ModelProfile prof)
            {
                int alt = PickAlt(s);
                string pal = (alt == 0 ? prof.skinDefault : prof.skins[alt - 1].name) ?? "";
                var head = Kit("icons/stock-" + KitId(id) + "-" + LookFile(pal) + ".png");
                float x = bar.xMax + 14, room = r.xMax - x - 24;
                if (head != null) { HTex(new Rect(x, bar.center.y - 21, 42, 42), head, Color.white, ScaleMode.ScaleToFit); x += 48; room -= 48; }
                if (room > 40) FitText(new Rect(x, bar.y, room, bar.height), pal.ToUpperInvariant(), 26, Color.white, TextAnchor.MiddleLeft);
                if (turn) HBody(new Rect(r.x, r.yMax + 3, r.width, 28), (cpu ? hands[0] : hands[s])?.pad is UnityEngine.InputSystem.InputDevice cd ? RoleKey("l", cd).text + " / " + RoleKey("r", cd).text + "  COLOUR" : "Q / E  COLOUR", 22, HSilver);
            }

            // READY: a white flash across the card
            float t = (Time.unscaledTime - pickReadyAt2[s]) / 0.35f;
            if (seat.ready && !LCalm && t >= 0 && t < 1) { Slant(r, CardLean, new Color(1, 1, 1, 0.55f * (1 - t))); LGlintBar(r, t, CardLean, 0.6f); }
        }

        // A small button the mouse can press, its controller button or key drawn on it. True: clicked.
        bool PickButton(Rect r, string glyph, string key, string label, int size)
        {
            var e = Event.current;
            bool over = hubMouse && r.Contains(e.mousePosition);
            var ink = over ? TileInk : Color.white;
            Slant(Grow(r, 2), CardLean, over ? Color.white : A(LCyan, 0.8f));
            Slant(r, CardLean, over ? LAmber : Hex("#081A33"));
            float z = r.height * 0.58f;
            var kr = new Rect(r.x + r.height * 0.36f, r.center.y - z / 2, z, z);
            var g = UsePadGlyphs ? Glyph(glyph) : null;
            if (g != null) HTex(kr, g, Color.white, ScaleMode.ScaleToFit);
            else HText(kr, key, Mathf.RoundToInt(z * 1.25f), over ? TileInk : LAmber, TextAnchor.MiddleCenter, false);
            FitText(new Rect(kr.xMax + 12, r.y, r.xMax - kr.xMax - 34, r.height), label, size, ink, TextAnchor.MiddleLeft, !over);
            if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition)) return false;
            e.Use();
            return true;
        }

        void DrawAddPlayer(Rect r) { if (PickButton(r, "start", "+", "ADD PLAYER", 42)) PickAdd(); }

        void DrawRemove(int s, Rect r) { if (PickButton(r, "select", "-", "REMOVE", 28)) PickRemove(s); }

        // A computer's level: nine bars, green to red, an arrow each side for the mouse; edged in gold on the one the buttons change.
        void DrawLevel(int s, Rect r)
        {
            if (pickTraining) return;
            var e = Event.current;
            int lv = PickLevels[s];
            bool mine = LevelSeat() == s;
            Slant(Grow(r, 2), CardLean, mine ? LAmber : A(LCyan, 0.6f));
            Slant(r, CardLean, Hex("#081A33"));
            for (int d = -1; d <= 1; d += 2)
            {
                bool can = d < 0 ? lv > 1 : lv < 9;
                var hit = new Rect(d < 0 ? r.x : r.xMax - 52, r.y, 52, r.height);
                float z = 28 * (can && hubMouse && hit.Contains(e.mousePosition) ? 1.25f : 1);
                HTex(new Rect((d < 0 ? r.x + 26 : r.xMax - 26) - z / 2, r.center.y - z / 2, z, z), KitIcon(d < 0 ? "arrow-left" : "arrow-right", true), can ? Color.white : A(Color.white, 0.25f), ScaleMode.ScaleToFit);
                if (e.type != EventType.MouseDown || e.button != 0 || !hit.Contains(e.mousePosition)) continue;
                SetPickLevel(s, lv + d);
                e.Use();
            }
            var col = lv >= 8 ? HP1 : lv >= 5 ? LAmber : HReady;
            HText(new Rect(r.x + 50, r.y + 1, r.width - 100, r.height * 0.66f), "LEVEL " + lv, 30, Color.white);
            float gap = 3, pw = (r.width - 112 - gap * 8) / 9;
            for (int i = 0; i < 9; i++)
                Slant(new Rect(r.x + 54 + i * (pw + gap), r.yMax - 14, pw, 8), CardLean, i < lv ? col : A(Color.white, 0.16f));
        }

        // Weight, speed and jumps, each bar measured from the roster's lowest to its highest.
        readonly float[] statShown = new float[3];

        void DrawFighterStats(string id, Rect r)
        {
            var def = id != null ? GameData.Character(id) : null;
            if (def == null) return;
            float inn = HomeIn(4);
            var c = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * inn);
            Slant(Grow(r, 2), 0.16f, A(LCyan, 0.55f));
            Slant(r, 0.16f, A(Hex("#081A33"), 0.94f));
            float Rate(System.Func<CharacterDef, double> of)
            {
                double lo = double.MaxValue, hi = double.MinValue;
                foreach (var o in pick.slots)
                    if (o != null && GameData.Character(o) is CharacterDef d) { lo = System.Math.Min(lo, of(d)); hi = System.Math.Max(hi, of(d)); }
                return hi > lo ? Mathf.Lerp(0.2f, 1, (float)((of(def) - lo) / (hi - lo))) : 1;
            }
            var mark = FighterMarks("bcsn", id, LCyan).stripe;
            float cw = (r.width - 110) / 2;
            void Row(int k, string label, float v)
            {
                var q = new Rect(r.x + 40 + k % 2 * (cw + 30) - (k / 2) * 12, r.y + 18 + k / 2 * 70, cw, 60);
                HText(new Rect(q.x, q.y, q.width, 34), label, 30, Color.white, TextAnchor.MiddleLeft);
                if (v < 0) // jumps: one mark each
                {
                    for (int i = 0; i < 1 + def.doubleJumps; i++) Slant(new Rect(q.x + i * 56, q.y + 38, 48, 14), CardLean, mark);
                    return;
                }
                if (Event.current.type == EventType.Repaint) statShown[k] = LCalm ? v : Mathf.Lerp(statShown[k], v, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 16));
                Slant(new Rect(q.x, q.y + 38, q.width, 14), CardLean, A(Color.white, 0.14f));
                Slant(new Rect(q.x, q.y + 38, q.width * statShown[k], 14), CardLean, mark);
            }
            Row(0, "WEIGHT", Rate(d => d.weight));
            Row(1, "RUN SPEED", Rate(d => d.runSpeed));
            Row(2, "AIR SPEED", Rate(d => d.airSpeed));
            Row(3, "JUMPS", -1);
            GUI.color = c;
        }
    }
}
