// =============================================================================
// GameUI.PickLook.cs - how the CHARACTER SELECT looks, in the menus' look (GameUI.Slab.cs; what its buttons do is in
// GameUI.HubSelect.cs):
//   the roster    in the middle, always: one honeycomb of steel-framed hexagons, edge to edge, a fighter's face filling each;
//                 the one a player is on lights up in that player's colour with their tag on its foot and an arrow bobbing over
//                 it (two on one: a ring outside a ring). Art: ui/kit/pick.
//   the fighters  live in 3D: P1 on the left, the other player on the right. A third and a fourth stand out beyond them, P3 by
//                 P1 and P4 by P2: the camera pulls back until their platforms are in (View/MenuWorld.cs), and the roster and the
//                 cards make room with it (PickRoom).
//   the cards     under them, in the same order: the player's block, the name (wiping in as it changes) and what that player does
//                 next; framed in pulsing gold while it is theirs to choose
//   a computer    its level as nine bars, and REMOVE with three or four players
//   one player    the fighter's weight, speed and jumps, measured against the rest of the roster, under the roster
// Everything swipes on from its own side. Reduced motion: no slides, pulses, arrows bobbing or glints.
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

        // How far the screen has made room for a third and a fourth player, 0..1, in step with the camera.
        float pickRoom;
        float PickRoom => Mathf.SmoothStep(0, 1, pickRoom);
        static Rect Mix(Rect a, Rect b, float t) => new Rect(Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.width, b.width, t), Mathf.Lerp(a.height, b.height, t));

        // Where slot `i` is in the honeycomb (PickFlow's cells): neighbours share a whole edge.
        Rect TileRect(int i)
        {
            float w = Mathf.Lerp(164, 148, PickRoom), h = w * 166f / 192;
            float x = 960 - w * (0.75f * PickFlow.Columns + 0.25f) / 2, y = Mathf.Lerp(176, 190, PickRoom);
            return new Rect(x + PickFlow.CellX(i) * w * 0.75f, y + PickFlow.CellY(i) * h / 2, w, h);
        }

        // Inside the hexagon itself: the corners of its box belong to its neighbours.
        static bool InHex(Rect r, Vector2 p)
        {
            float dx = Mathf.Abs(p.x - r.center.x) / (r.width / 2), dy = Mathf.Abs(p.y - r.center.y) / (r.height / 2);
            return dy <= 1 && dx + dy / 2 <= 1;
        }

        // Which side of the roster a player is on: P1 and P3 left, P2 and P4 right.
        static int SeatSide(int s) => s % 2 == 0 ? -1 : 1;

        // Each player's card along the bottom, under their fighter.
        Rect SeatPanel(int s)
        {
            const float w = 344, y = 818, h = 118;
            var many = new Rect(s == 0 ? 398 : s == 1 ? 1178 : s == 2 ? 34 : 1542, y, w, h);
            return s > 1 ? many : Mix(new Rect(s == 0 ? 60 : 1270, y, 590, h), many, PickRoom);
        }

        // When each player's card last came on: with the page, or when they were added.
        readonly float[] seatAt = new float[PickFlow.MaxSeats];
        int seatsWere;

        // A piece of a leaning card, moved along so its own slant lines up with the card's.
        static Rect OnCard(Rect card, float x, float y, float w, float h)
            => new Rect(card.x + x + (card.height / 2 - (y + h / 2)) * CardLean, card.y + y, w, h);

        // The button that confirms, as it's marked on that player's own controller.
        string ConfirmKey(PickHand h) => h?.pad != null ? RoleKey("a", h.pad).text : "ENTER";

        void DrawPick()
        {
            if (pick == null) return;
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                pickHover = -1;
                float room = PickMany ? 1 : 0;
                bool arriving = Time.unscaledTime - hubGoT < 0.05f;
                pickRoom = LCalm || arriving ? room : Mathf.MoveTowards(pickRoom, room, Time.unscaledDeltaTime / LCameraBlend);
                for (int s = 0; s < seatAt.Length; s++) if (arriving) seatAt[s] = hubGoT + 0.1f; else if (s >= seatsWere && s < pick.Count) seatAt[s] = Time.unscaledTime;
                seatsWere = pick.Count;
                if (pick.AllReady && !pickWasReady) pickReadyAt = Time.unscaledTime;
                pickWasReady = pick.AllReady;
            }
            if (pickRules && e.type == EventType.MouseDown) e.Use(); // (the rules are over everything here)
            bool solo = PickSolo;
            for (int s = 0; s < pick.Count; s++)
                LPreview(PedSlot(s), PickShown(s), -SeatSide(s), PickMany ? new Rect(SeatPanel(s).x, 330, 344, 430) : new Rect(s == 0 ? 40 : 1360, 180, 520, 600), s, PickAlt(s));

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
                for (int i = 0; i < PickFlow.Slots; i++)
                {
                    if (PickOn(i) != (pass == 1)) continue;
                    float a = rosterA * (LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - hubGoT - i * LRosterStagger) / 0.25f)));
                    GUI.matrix = m0 * Matrix4x4.Translate(new Vector3(0, 24 * (1 - a), 0));
                    GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * a);
                    DrawHexTile(i);
                }
            GUI.matrix = m0;
            if (rosterA > 0.01f)
            {
                GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * rosterA);
                if (solo) DrawFighterStats(PickShown(pick.Active(0)), new Rect(560, 712, 800, 96), 4);
                else
                {
                    int at = pick.Active(0);
                    string wait = at > 0 && !pick.seats[at].ready ? "P1: PICK " + SeatName(at) + "'S FIGHTER" : "WAITING FOR PLAYERS";
                    var strip = new Rect(700, Mathf.Lerp(724, 680, PickRoom), 520, 58);
                    CustPlate(strip, 0, CardLean);
                    FitText(new Rect(strip.x + 24, strip.y, strip.width - 48, strip.height), wait, 36, Color.white, TextAnchor.MiddleCenter);
                }
            }
            GUI.color = c0;
            if (pick.AllReady) DrawStageCard(new Rect(640, 312, 640, 502));

            if (PickCanAdd) // (under the cards: it passes behind them)
            {
                var many = SeatPanel(3);
                var add = Mix(new Rect(780, 836, 360, 64), new Rect(many.x + 10, 845, 324, 64), PickRoom);
                var swipe = SwipeOn(1, 6, false, add.x);
                DrawAddPlayer(add);
                SwipeEnd(swipe);
            }
            for (int s = 0; s < pick.Count; s++)
            {
                var sp = SeatPanel(s);
                var swipe = SwipeSince(SeatSide(s), Time.unscaledTime - seatAt[s], SeatSide(s) < 0 ? sp.xMax : sp.x);
                DrawSeatCard(s, sp);
                // over it: the name they play under, or the computer's REMOVE and level
                float y = sp.y - 62;
                if (!pick.seats[s].cpu) DrawTagPlate(s, new Rect(sp.x + 18, y, Mathf.Lerp(380, 270, PickRoom), 50));
                else if (PickMany)
                {
                    DrawRemove(s, new Rect(sp.x + 18, y, 160, 50));
                    if (s < pick.Count) DrawLevel(s, new Rect(sp.x + 190, y, 172, 50));
                }
                else DrawLevel(s, new Rect(sp.xMax - 362, y, 380, 50));
                SwipeEnd(swipe);
            }
            if (PickSolo)
            {
                // (the button that joins, as the controller nobody has yet letters it)
                UnityEngine.InputSystem.InputDevice free = null;
                foreach (var d in Controllers.Pads()) if (free == null && d != hands[0]?.pad) free = d;
                var jr = new Rect(680, 914, 560, 36);
                if (free != null && (hands[0]?.pad != null || UsePadGlyphs))
                    KeyLine(jr, 26, free, LCyan, ("", "PLAYER 2: PRESS"), ("a", hands[0]?.pad != null ? "(OR ENTER) TO JOIN" : "TO JOIN"));
                else if (hands[0]?.pad != null) HBody(jr, "PLAYER 2: PRESS ENTER TO JOIN", 26, LCyan);
            }
            if (pick == null) return;
            for (int s = 0; s < pick.Count; s++) DrawTagMenu(s, SeatPanel(s));
            DrawFightBanner();
            if (pickRules) DrawPickRules(); // (GameUI.RulesPanel.cs)
            DrawVs();
        }

        // The top strip: the logo, SELECT FIGHTER, and who is playing (three or four: the teams).
        void LPickHeader()
        {
            HTex(NavLogoRect, LogoTex(false), Color.white, ScaleMode.ScaleToFit);
            var bar = new Rect(362, 40, 470, 70);
            var swipe = SwipeOn(-1, 0, false, bar.xMax);
            NavyPlate(bar, CardLean);
            GoldText(new Rect(bar.x + 46, bar.y, bar.width - 60, bar.height), "SELECT FIGHTER", 60);
            TabLights(bar, CardLean);
            SwipeEnd(swipe);
            if (pick == null) return;
            var chip = PickMany ? new Rect(1370, 40, 500, 70) : new Rect(1560, 40, 310, 70);
            swipe = SwipeOn(1, 0, false, chip.x);
            if (PickMany) DrawTeamsChip(chip);
            else
            {
                NavyPlate(chip, CardLean);
                HTex(new Rect(chip.x + 40, chip.y + 14, 42, 42), KitIcon(PickSolo ? "solo" : "teams"), Color.white, ScaleMode.ScaleToFit);
                FitText(new Rect(chip.x + 96, chip.y, chip.width - 124, chip.height), pickTraining ? "TRAINING" : PickSolo ? "SOLO" : "VERSUS", 42, Color.white, TextAnchor.MiddleLeft);
            }
            SwipeEnd(swipe);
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
                HTex(Art(r), Kit("pick/hex-frame.png"), new Color(0.62f, 0.66f, 0.74f, 1));
                HTex(new Rect(r.center.x - 18, r.center.y - 18, 36, 36), Bc("Icons/lock.png"), A(HMuted, 0.55f), ScaleMode.ScaleToFit);
                return;
            }
            bool hover = hubMouse && InHex(r, e.mousePosition);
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
                if (first >= 0) HTex(Art(r), Kit("pick/hex-lit.png"), A(SeatColor(first), 0.8f * f));
                var art = Kit("pick/hex-" + KitId(id) + ".png");
                if (art != null) HTex(Art(r), art, Color.white);
                else if (HubPortrait(id) is Texture2D pic)
                    HTex(new Rect(r.x + r.width * 0.2f, r.y + r.height * 0.1f, r.width * 0.6f, r.height * 0.8f), pic, Color.white, ScaleMode.ScaleToFit);
                HTex(Art(r), Kit("pick/hex-frame.png"), Color.white);
                if (first < 0) return;
                float beat = choosing ? 0.72f + 0.28f * GoldPulse : 1;
                int ring = 0;
                for (int s = pick.Count - 1; s >= 0; s--)
                    if (SeatOn(s, i))
                    {
                        int k = n - 1 - ring++; // (the first player's innermost)
                        var rc = A(Color.Lerp(SeatColor(s), Color.white, 0.12f), beat * f);
                        ScaledAbout(r.center, 1 + 0.1f * k, () => HTex(Art(r), Kit("pick/hex-ring.png"), rc));
                    }
            });
            // who: their tags across its foot, a check once they've readied; an arrow over it for each still choosing there
            const float tw = 66, th = 32;
            int j = 0;
            for (int s = 0; s < pick.Count; s++)
            {
                if (!SeatOn(s, i)) continue;
                float x = r.center.x + (j++ - (n - 1) / 2f) * (tw - 6), y = r.yMax - 15 + 4 * f;
                var t = new Rect(x - tw / 2, y, tw, th);
                Slab(t, CardLean, ColorLook(SeatColor(s), pick.seats[s].pick == null ? GoldPulse : 0));
                HText(t, pick.seats[s].cpu && pick.Count == 2 ? "CPU" : "P" + (s + 1), 26, Color.white);
                if (pick.seats[s].ready)
                {
                    var c = new Rect(x - 17, t.y - 28, 40, 26);
                    Slab(c, CardLean, ColorLook(HReady));
                    HTex(new Rect(c.center.x - 11, c.center.y - 11, 22, 22), Bc("Icons/confirm.png"), Color.white, ScaleMode.ScaleToFit);
                }
                else if (pick.seats[s].pick == null) DownArrow(new Vector2(x, r.y - 8 * f + 5 * Sway(s * 0.2f)), 38, SeatColor(s), f);
            }
        }

        // A plate of a player's (or a state's) own colour, lit as the gold ones are.
        static Look ColorLook(Color c, float lit = 0) => new Look
        {
            top = Color.Lerp(c, Color.white, 0.22f + 0.2f * lit), mid = Color.Lerp(c, Color.white, 0.12f * lit), low = Color.Lerp(c, Color.black, 0.26f - 0.16f * lit),
            edge = Color.Lerp(c, Color.white, 0.55f), edgeW = 1.5f, glow = A(c, 0.55f * lit), glowW = 16,
        };

        // An arrow of colour `c` pointing down at `tip`, `w` wide.
        void DownArrow(Vector2 tip, float w, Color c, float a)
        {
            if (a < 0.01f) return;
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(tip, Quaternion.Euler(0, 0, 90), Vector3.one);
            var k = ColorLook(c, GoldPulse);
            k.top = k.low = A(k.mid, a); k.mid = A(k.mid, a); k.edge = A(Color.white, a); k.edgeW = 2.5f; k.glow = A(k.glow, k.glow.a * a);
            k.point = w * 0.5f;
            Slab(new Rect(-w * 0.80f, -w / 2, w * 0.50f, w), 0, k);
            GUI.matrix = m;
        }

        // ---------------------------------------------------------------- the players' cards

        readonly string[] cardId = new string[PickFlow.MaxSeats];
        readonly float[] cardAt = { -10, -10, -10, -10 };

        void DrawSeatCard(int s, Rect r)
        {
            var seat = pick.seats[s];
            string id = PickShown(s);
            if (id != cardId[s]) { cardId[s] = id; cardAt[s] = Time.unscaledTime; }
            bool wide = r.width > 480, cpu = seat.cpu, turn = !seat.ready && (!cpu || pick.Active(0) == s);
            var pc = PickTeams ? TeamColor(PickTeam(s)) : SeatColor(s);
            if (Event.current.type == EventType.Repaint) cardLit[s] = LCalm ? turn ? 1 : 0 : Mathf.MoveTowards(cardLit[s], turn ? 1 : 0, Time.unscaledDeltaTime / 0.18f);
            float f = EaseOutCubic(cardLit[s]);
            Shadow(r, CardLean);
            var body = NavyLook();
            if (seat.ready) { body.edge = HReady; body.edgeW = 4; body.glow = A(HReady, 0.5f); body.glowW = 22; body.inner = 0.2f; }
            else body.inner = f * (0.2f + 0.12f * GoldPulse);
            Slab(r, CardLean, body);
            float bw = wide ? 112 : 84;
            var block = new Rect(r.x, r.y, bw, r.height);
            Slab(block, CardLean, ColorLook(pc));
            if (cpu && PickMany)
            {
                HText(new Rect(block.x + 2, block.y + 14, bw, 50), "P" + (s + 1), 46, Color.white);
                HText(new Rect(block.x - 8, block.y + 62, bw, 34), "CPU", 30, Color.white);
            }
            else HText(block, cpu ? "CPU" : "P" + (s + 1), cpu ? 50 : wide ? 66 : 54, Color.white);
            if (!seat.ready && f > 0.01f) GoldFrame(r, CardLean, f, 8);
            if (PickTeams) TeamBadge(new Vector2(r.xMax - 30, r.y + 30), 36, PickTeam(s));

            float left = bw + 22, nh = r.height * 0.58f;
            float w = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - cardAt[s]) / 0.22f));
            var name = OnCard(r, left, 3, r.width - left - (PickTeams ? 66 : 28), nh);
            name.x += 30 * (1 - w);
            FitText(name, id != null ? FighterName(id).ToUpperInvariant() : "-", wide ? 76 : 58, A(Color.white, w), TextAnchor.MiddleLeft);

            // what this player does next, gold when it's theirs to do
            string key = ConfirmKey(cpu ? hands[0] : hands[s]);
            bool lockIn = turn && seat.pick != null;
            string status = seat.ready ? "READY" : lockIn ? key + ": READY" : turn ? cpu ? "P1 IS CHOOSING" : "CHOOSING" : "WAITING";
            float h = r.height - nh - 14;
            var bar = OnCard(r, left, nh, wide ? 250 : 164, h);
            var idle = NavyLook(); idle.edge = A(MLine, 0.6f); idle.edgeW = 1.5f;
            Slab(bar, CardLean, seat.ready ? ColorLook(Color.Lerp(HReady, Color.black, 0.18f)) : lockIn ? GoldLook(GoldPulse, 0.7f) : turn ? ColorLook(Hex("#1F6FD0")) : idle);
            FitText(new Rect(bar.x + 14, bar.y, bar.width - 28, bar.height), status, 30, lockIn ? TileInk : turn || seat.ready ? Color.white : HSilver, TextAnchor.MiddleCenter, !lockIn);

            // the colour, for a fighter with more than one: their head in it and its name
            if (id != null && PickSkins(id) is View.ModelProfile prof)
            {
                int alt = PickAlt(s);
                string pal = (alt == 0 ? prof.skinDefault : prof.skins[alt - 1].name) ?? "";
                var head = Kit("icons/stock-" + KitId(id) + "-" + LookFile(pal) + ".png");
                float x = bar.xMax + 12, room = r.xMax - x - 28;
                if (head != null) { HTex(new Rect(x, bar.center.y - 21, 42, 42), head, Color.white, ScaleMode.ScaleToFit); x += 48; room -= 48; }
                if (room > 60) FitText(new Rect(x, bar.y, room, bar.height), pal.ToUpperInvariant(), 28, Color.white, TextAnchor.MiddleLeft);
                if (turn)
                {
                    var hint = new Rect(r.x + (wide ? 150 : 76), r.yMax + 9, 190, 30);
                    Slab(hint, CardLean, Flat(A(MNavy, 0.82f)));
                    HBody(hint, (cpu ? hands[0] : hands[s])?.pad is UnityEngine.InputSystem.InputDevice cd ? RoleKey("l", cd).text + " / " + RoleKey("r", cd).text + "  COLOUR" : "Q / E  COLOUR", 25, Color.white);
                }
            }

            // READY: a white flash across the card
            float t = (Time.unscaledTime - pickReadyAt2[s]) / 0.35f;
            if (seat.ready && !LCalm && t >= 0 && t < 1) { Slant(r, CardLean, new Color(1, 1, 1, 0.55f * (1 - t))); LGlintBar(r, t, CardLean, 0.6f); }
        }
        readonly float[] cardLit = new float[PickFlow.MaxSeats];

        // How far the mouse has lit one of this screen's own buttons, 0..1 (the players' hands never focus them).
        readonly System.Collections.Generic.Dictionary<string, float> pickOver = new System.Collections.Generic.Dictionary<string, float>();
        float PickOver(string id, bool over)
        {
            pickOver.TryGetValue(id, out var v);
            if (Event.current.type == EventType.Repaint) pickOver[id] = v = LCalm ? over ? 1 : 0 : Mathf.MoveTowards(v, over ? 1 : 0, Time.unscaledDeltaTime / LFocusTime);
            return v;
        }

        // A small button the mouse can press, its controller button or key drawn on it. True: clicked.
        bool PickButton(string id, Rect r, string glyph, string key, string label, int size)
        {
            var e = Event.current;
            float f = PickOver(id, hubMouse && !pickRules && r.Contains(e.mousePosition));
            CustPlate(r, f, CardLean);
            float z = r.height * 0.58f;
            var kr = new Rect(r.x + r.height * 0.36f, r.center.y - z / 2, z, z);
            var g = UsePadGlyphs ? Glyph(glyph) : null;
            if (g != null) HTex(kr, g, Color.white, ScaleMode.ScaleToFit);
            else HText(kr, key, Mathf.RoundToInt(z * 1.25f), MGold, TextAnchor.MiddleCenter, false);
            FitText(new Rect(kr.xMax + 10, r.y, r.xMax - kr.xMax - 26, r.height), label, size, Color.white, TextAnchor.MiddleLeft);
            if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition)) return false;
            e.Use();
            return true;
        }

        void DrawAddPlayer(Rect r) { if (PickButton("add", r, "start", "+", "ADD PLAYER", 42)) PickAdd(); }

        void DrawRemove(int s, Rect r) { if (PickButton("remove" + s, r, "select", "-", "REMOVE", 32)) PickRemove(s); }

        // A computer's level: nine bars, green to red, an arrow each side for the mouse; edged in gold on the one the buttons change.
        void DrawLevel(int s, Rect r)
        {
            if (pickTraining) return;
            var e = Event.current;
            int lv = PickLevels[s];
            bool mine = LevelSeat() == s;
            float f = PickOver("level" + s, mine);
            CustPlate(r, f, CardLean);
            for (int d = -1; d <= 1; d += 2)
            {
                bool can = d < 0 ? lv > 1 : lv < 9;
                var hit = new Rect(d < 0 ? r.x : r.xMax - 46, r.y, 46, r.height);
                float z = 26 * (can && hubMouse && hit.Contains(e.mousePosition) ? 1.25f : 1);
                Arrow(new Vector2(d < 0 ? r.x + 27 : r.xMax - 27, r.center.y), z, d, can ? f : 0, can ? 0.95f : 0.25f);
                if (e.type != EventType.MouseDown || e.button != 0 || !hit.Contains(e.mousePosition)) continue;
                SetPickLevel(s, lv + d);
                e.Use();
            }
            var col = lv >= 8 ? HP1 : lv >= 5 ? LAmber : HReady;
            FitText(new Rect(r.x + 42, r.y + 2, r.width - 84, r.height * 0.66f), "LEVEL " + lv, 31, Color.white, TextAnchor.MiddleCenter);
            float gap = 3, pw = (r.width - 96 - gap * 8) / 9;
            for (int i = 0; i < 9; i++)
                Slab(new Rect(r.x + 46 + i * (pw + gap), r.yMax - 14, pw, 8), CardLean, Flat(i < lv ? col : A(Color.white, 0.16f)));
        }

        // Weight, speed and jumps (here and on CUSTOMIZE > INFO), each bar measured from the roster's lowest to its highest.
        readonly float[] statShown = new float[3];

        void DrawFighterStats(string id, Rect r, int across = 2)
        {
            var def = id != null ? GameData.Character(id) : null;
            if (def == null) return;
            float inn = HomeIn(4);
            var c = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * inn);
            float Rate(System.Func<CharacterDef, double> of)
            {
                double lo = double.MaxValue, hi = double.MinValue;
                foreach (var o in HubRoster())
                    if (GameData.Character(o) is CharacterDef d) { lo = System.Math.Min(lo, of(d)); hi = System.Math.Max(hi, of(d)); }
                return hi > lo ? Mathf.Lerp(0.2f, 1, (float)((of(def) - lo) / (hi - lo))) : 1;
            }
            NavyPlate(r, across == 2 ? 0.16f : CardLean, 0.94f);
            var mark = FighterMarks("bcsn", id, LCyan).stripe;
            float cw = (r.width - 50 - 30 * across) / across, down = 52 + 70 * (3 / across), top = (r.height - down) / 2 + 3;
            void Row(int k, string label, float v)
            {
                var q = new Rect(r.x + 40 + k % across * (cw + 30) - (k / across) * 12, r.y + top + k / across * 70, cw, 60);
                HText(new Rect(q.x, q.y, q.width, 34), label, 30, Color.white, TextAnchor.MiddleLeft);
                if (v < 0) // jumps: one mark each
                {
                    for (int i = 0; i < 1 + def.doubleJumps; i++) Slab(new Rect(q.x + i * 56, q.y + 38, 48, 14), CardLean, ColorLook(mark));
                    return;
                }
                if (Event.current.type == EventType.Repaint) statShown[k] = LCalm ? v : Mathf.Lerp(statShown[k], v, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 16));
                Slab(new Rect(q.x, q.y + 38, q.width, 14), CardLean, Flat(A(Color.white, 0.14f)));
                Slab(new Rect(q.x, q.y + 38, q.width * statShown[k], 14), CardLean, ColorLook(mark));
            }
            Row(0, "WEIGHT", Rate(d => d.weight));
            Row(1, "RUN SPEED", Rate(d => d.runSpeed));
            Row(2, "AIR SPEED", Rate(d => d.airSpeed));
            Row(3, "JUMPS", -1);
            GUI.color = c;
        }
    }
}
