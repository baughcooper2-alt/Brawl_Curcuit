// =============================================================================
// GameUI.Select.cs - fighter picking by pointing: every player has a hand cursor, and while they're CHOOSING, whatever
// fighter their hand is over is their pick (their panel shows it at once, the square glows in their colour). A (a
// click) LOCKS IN the fighter under the hand; B (a right-click) unlocks you to choose again. The hand is also the cursor
// for the rest of the screen (buttons, stage, stocks), and moving it off the grid keeps the last fighter it was over.
// Coming in, every human is choosing; once everyone's locked in, READY TO FIGHT! comes up (GameUI.Ready.cs).
// (Underneath, a player's "token" is still what's locked: held by a hand = choosing, down on a square = locked. None
// is drawn: the squares glow in the colours of whoever's on them, with a P1..P4 tag each.)
//
//   * Controllers move their own player's hand with the stick / d-pad (A: lock in / press; B: unlock, else back to
//     the play menu). With READY TO FIGHT! up, A starts; B puts the banner away.
//   * The mouse and keyboard drive the "mouse hand" (the panel marked MOUSE): point to choose, click to lock in,
//     right-click to choose again.
//   * A free hand can choose for a CPU: A / click on the CPU's portrait in its panel, point at a fighter, lock it in.
//   * The last square of the grid is RANDOM: a fighter is rolled each match.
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
        // RANDOM is always the last tile: after the "coming soon" slots, or right after the fighters once they fill the grid
        static int GridSlotCount => Mathf.Max(GridSlots, GameData.CharacterOrder.Count + 1);
        static int RandomSlot => GridSlotCount - 1;
        const float ChipSize = 40, HandDraw = 110;
        static readonly Vector2 HeldChipOffset = Vector2.zero; // (no chip in the hand: the fingertip itself points)
        static readonly Vector2[] ChipSpots = { new Vector2(0.3f, 0.34f), new Vector2(0.7f, 0.34f), new Vector2(0.3f, 0.62f), new Vector2(0.7f, 0.62f) };

        // Tokens, one per player slot: placed on a tile (tile index + spot on it, 0..1) or held by a hand.
        readonly int[] tokenTile = { -1, -1, -1, -1 };
        readonly Vector2[] tokenAt = new Vector2[4];
        readonly int[] tokenHeldBy = { -1, -1, -1, -1 };
        readonly string[] tokenPick = new string[4];       // what the placed chip stands for (a fighter id or "random")
        readonly int[] returnTile = { -1, -1, -1, -1 };    // where a picked-up chip came from (B puts it back)
        readonly Vector2[] returnAt = new Vector2[4];
        readonly (bool random, string id)[] returnPick = new (bool, string)[4];

        // Hands, one per human player (plus the mouse hand): fingertip position in GUI space.
        readonly Vector2[] handPos = new Vector2[4];
        readonly bool[] handPlaced = new bool[4];
        readonly int[] holding = { -1, -1, -1, -1 };
        readonly string[] preview = new string[4];         // fighter under a carried chip, shown in its panel

        Rect[] tiles = new Rect[0];
        readonly Rect[] panelRects = new Rect[4];
        readonly List<(Rect r, Action act)> hotspots = new List<(Rect, Action)>();
        float screenW = 1280, screenH = 720;
        bool startRequested;
        Vector2 dragFrom;
        bool gridDrag; // a left click went down on the grid: its release may drop the chip (any other release is a button's)

        string PickOf(int p) => game.players[p].random ? "random" : game.players[p].charId;

        int TileOfPick(string pick)
        {
            if (pick == "random") return RandomSlot;
            return Mathf.Max(0, GameData.CharacterOrder.IndexOf(pick));
        }

        // The hand the mouse and keyboard move: the chosen player if human, else the first human.
        int MouseHand()
        {
            int n = game.players.Count;
            if (activePlayer < n && game.players[activePlayer].control != "cpu") return activePlayer;
            for (int i = 0; i < n; i++) if (game.players[i].control != "cpu") return i;
            return 0;
        }

        bool HasHand(int p) => p < game.players.Count && (game.players[p].control != "cpu" || p == MouseHand());

        Vector2 HotPoint(int h) => holding[h] >= 0 ? handPos[h] + HeldChipOffset : handPos[h];

        // Keeps tokens consistent with the players (joined, left, switched to CPU, changed elsewhere).
        void SyncTokens()
        {
            int n = game.players.Count;
            if (activePlayer >= n) activePlayer = 0;
            for (int h = 0; h < 4; h++)
                if (holding[h] >= 0 && (!HasHand(h) || holding[h] >= n))
                {
                    int t = holding[h];
                    holding[h] = -1;
                    if (t < 4) tokenHeldBy[t] = -1;
                }
            for (int p = 0; p < 4; p++)
            {
                if (p >= n)
                {
                    tokenTile[p] = -1;
                    tokenHeldBy[p] = -1;
                    handPlaced[p] = false;
                    continue;
                }
                if (tokenHeldBy[p] >= 0 && holding[tokenHeldBy[p]] != p) tokenHeldBy[p] = -1;
                if (tokenHeldBy[p] < 0 && (tokenTile[p] < 0 || tokenPick[p] != PickOf(p)))
                {
                    tokenTile[p] = TileOfPick(PickOf(p));
                    tokenAt[p] = ChipSpots[p];
                    tokenPick[p] = PickOf(p);
                }
            }
        }

        // START (a controller's, or Enter) with chips still carried: each goes down on the fighter its player has now, so
        // READY TO FIGHT! comes up (put away with B, it comes back) and the next START starts. (Before, START did nothing
        // until every chip was put down.)
        void PutChipsDown()
        {
            for (int h = 0; h < 4; h++)
            {
                int t = holding[h];
                if (t < 0) continue;
                holding[h] = -1;
                if (t < 4) tokenHeldBy[t] = -1;
            }
            readyDismissed = false;
            game.PlayUi("combat/land_thud_2", 0.4f);
        }

        // Selectable tile under a point (a fighter or RANDOM), or -1.
        int TileAt(Vector2 pt)
        {
            int nFighters = GameData.CharacterOrder.Count;
            for (int i = 0; i < tiles.Length; i++)
                if (tiles[i].Contains(pt)) return i < nFighters || i == RandomSlot ? i : -1;
            return -1;
        }

        Vector2 TokenCenter(int t)
        {
            if (tokenTile[t] < 0 || tokenTile[t] >= tiles.Length) return new Vector2(-999, -999);
            var r = tiles[tokenTile[t]];
            return r.position + Vector2.Scale(tokenAt[t], r.size);
        }

        // A CPU whose portrait (in its panel) is under a point: a hand pressing there chooses for it. -1: none.
        int TokenUnder(Vector2 pt)
        {
            for (int t = game.players.Count - 1; t >= 0; t--)
                if (tokenHeldBy[t] < 0 && game.players[t].control == "cpu" && panelPicRects[t].Contains(pt)) return t;
            return -1;
        }
        readonly Rect[] panelPicRects = new Rect[4]; // (each panel's portrait, as last drawn)

        // Pointing while choosing: the fighter under the hand is the pick, there and then (a tick, their panel's bloom
        // flares); nothing's saved or announced until it's locked in (Place).
        void HoverPick(int t, int tile)
        {
            var p = game.players[t];
            string was = PickOf(t);
            if (tile == RandomSlot) p.random = true;
            else { p.random = false; p.charId = GameData.CharacterOrder[tile]; }
            if (PickOf(t) == was) return;
            pickedAt[t] = Time.unscaledTime;
            readyDismissed = false;
            game.PlayUi("sfx/UI/click1", 0.22f);
        }

        bool CanTake(int h, int t) => tokenHeldBy[t] < 0 && (t == h || game.players[t].control == "cpu" || !HasHand(t));

        Vector2 SpotIn(int tile, Vector2 pt)
        {
            var r = tiles[tile];
            var a = new Vector2((pt.x - r.x) / r.width, (pt.y - r.y) / r.height);
            return new Vector2(Mathf.Clamp(a.x, 0.22f, 0.78f), Mathf.Clamp(a.y, 0.22f, 0.7f));
        }

        void Place(int t, int tile, Vector2 at)
        {
            var p = game.players[t];
            if (tile == RandomSlot) p.random = true;
            else
            {
                p.random = false;
                p.charId = GameData.CharacterOrder[tile];
            }
            tokenTile[t] = tile;
            tokenAt[t] = at;
            tokenPick[t] = PickOf(t);
            pickedAt[t] = Time.unscaledTime;
            readyDismissed = false; // (a chip set down: READY TO FIGHT! can come up again)
            game.SaveSetup();
            SelPressed("tile" + tile); // (the square squeezes: GameUI.SelectFeel.cs)
            game.PlayUi("ui/system_fixed_s"); // locked in
            if (!p.random) game.Announce(p.charId); // the announcer calls the fighter, like Smash (their own line comes at the match's entrance)
        }

        // Middle-click a fighter (or point a hand at them and click a stick / press X): in or out of RANDOM's
        // pool (an out one's square is dimmed).
        void ToggleRandomPool(int tile)
        {
            if (tile < 0 || tile >= GameData.CharacterOrder.Count) return;
            string id = GameData.CharacterOrder[tile];
            if (!game.randomOff.Remove(id)) game.randomOff.Add(id);
            game.SaveSetup();
            UiClick();
        }

        void Grab(int h, int t)
        {
            readyDismissed = false;
            holding[h] = t;
            tokenHeldBy[t] = h;
            returnTile[t] = tokenTile[t];
            returnAt[t] = tokenAt[t];
            returnPick[t] = (game.players[t].random, game.players[t].charId); // (B goes back to it)
            tokenTile[t] = -1;
        }

        void Drop(int h, int tile, Vector2 pt)
        {
            int t = holding[h];
            holding[h] = -1;
            tokenHeldBy[t] = -1;
            Place(t, tile, SpotIn(tile, pt));
        }

        // A / click: drop the carried chip on a fighter, pick a chip up, or press what's under the hand.
        void HandConfirm(int h, bool fromPad)
        {
            if (holding[h] >= 0)
            {
                int tile = TileAt(HotPoint(h));
                if (tile >= 0) Drop(h, tile, HotPoint(h));
                else if (TokenUnder(handPos[h]) is int cpu && cpu >= 0 && CanTake(h, cpu))
                {
                    // on a CPU's portrait while choosing: what this hand was choosing stays as it is (locked in), and the
                    // hand chooses for the CPU now
                    int mine = holding[h];
                    holding[h] = -1;
                    tokenHeldBy[mine] = -1;
                    tokenTile[mine] = TileOfPick(PickOf(mine));
                    Grab(h, cpu);
                }
                else if (fromPad) PressHotspot(HotPoint(h));
                return;
            }
            int tok = TokenUnder(handPos[h]);
            if (tok >= 0 && CanTake(h, tok))
            {
                Grab(h, tok);
                return;
            }
            int ti = TileAt(handPos[h]);
            if (ti >= 0)
            {
                // Quick pick: pointing at a fighter with an empty hand moves your own chip there.
                if (tokenHeldBy[h] < 0) Place(h, ti, SpotIn(ti, handPos[h]));
                return;
            }
            if (fromPad) PressHotspot(handPos[h]);
        }

        // Right-click: put a carried chip back where it was, or take your own chip back into the hand.
        void HandBack(int h)
        {
            if (PutBack(h)) return;
            if (h < game.players.Count && tokenHeldBy[h] < 0) Grab(h, h);
        }

        // A carried chip back where it was picked up from; false: the hand was empty.
        bool PutBack(int h)
        {
            if (holding[h] < 0) return false;
            int t = holding[h];
            holding[h] = -1;
            tokenHeldBy[t] = -1;
            // the fighter they had before they started choosing again (pointing had changed it)
            if (returnPick[t].id != null) { game.players[t].random = returnPick[t].random; game.players[t].charId = returnPick[t].id; }
            tokenTile[t] = returnTile[t];
            tokenAt[t] = returnAt[t];
            if (tokenTile[t] < 0) tokenTile[t] = TileOfPick(PickOf(t));
            return true;
        }

        // B (a controller, K / Backspace): a carried chip goes back; an empty hand leaves (to the main menu's page it came
        // from: PLAY, or GAMES from TRAINING / DEV MODE). True: left.
        bool BackOut(int h)
        {
            if (PutBack(h)) return false;
            BackFromSelect();
            return true;
        }

        // A with READY TO FIGHT! up: a chip under the hand that it may take is picked up (to move it); otherwise it's go.
        bool ReadyConfirm(int h)
        {
            int tok = TokenUnder(handPos[h]);
            if (tok < 0 || !CanTake(h, tok)) return true;
            Grab(h, tok);
            return false;
        }

        void PressHotspot(Vector2 pt)
        {
            for (int i = hotspots.Count - 1; i >= 0; i--)
                if (hotspots[i].r.Contains(pt))
                {
                    hotspots[i].act();
                    UiClick();
                    return;
                }
        }

        bool HandOver(Rect r, out int hand)
        {
            for (int h = 0; h < game.players.Count; h++)
                if (HasHand(h) && handPlaced[h] && r.Contains(HotPoint(h))) { hand = h; return true; }
            hand = -1;
            return false;
        }

        // A button a controller's hand can press too (registered as a hotspot each repaint).
        readonly Dictionary<GUIStyle, GUIStyle> hoverStyles = new Dictionary<GUIStyle, GUIStyle>();

        bool HotButton(Rect r, string text, GUIStyle st, Action act)
        {
            if (Event.current.type == EventType.Repaint) hotspots.Add((r, act));
            if (HandOver(r, out _))
            {
                if (!hoverStyles.TryGetValue(st, out var hs))
                    hoverStyles[st] = hs = new GUIStyle(st) { normal = st.hover };
                st = hs;
            }
            if (!GUI.Button(r, text, st)) return false;
            act();
            UiClick();
            return true;
        }

        void MoveHand(int h, Vector2 v, float dt)
        {
            float m = v.magnitude;
            if (m < 0.2f) return;
            if (m > 1) { v /= m; m = 1; }
            float speed = 120 + 880 * Mathf.Pow((m - 0.2f) / 0.8f, 1.5f); // GUI units (720 tall) per second
            var p = handPos[h] + new Vector2(v.x, -v.y) / m * speed * dt;
            handPos[h] = new Vector2(Mathf.Clamp(p.x, 0, screenW), Mathf.Clamp(p.y, 0, screenH));
            handPlaced[h] = true;
        }

        // A new controller (both bumpers held) takes, in order: a slot waiting for a controller (saved or
        // unplugged), the keyboard player's slot if no controller is playing yet (picking
        // one up to play), a CPU slot, or a new player slot. False if all 4 are humans.
        bool JoinPad(InputDevice d) => Join("pad:" + d.deviceId, Controllers.Describe(d), -1);

        bool Join(string control, string what, int slot)
        {
            var ps = game.players;
            if (slot < 0) slot = ps.FindIndex(p => GameLoop.PadMissing(p.control));
            bool anyPad = ps.Exists(p => (p.control.StartsWith("pad:") || Controllers.IsJoyConPair(p.control)) && !GameLoop.PadMissing(p.control));
            if (slot < 0 && !anyPad && MouseHand() < ps.Count && ps[MouseHand()].control.StartsWith("kb")) slot = MouseHand();
            if (slot < 0) slot = ps.FindIndex(p => p.control == "cpu");
            if (slot < 0 && ps.Count < 4)
            {
                AddPlayer();
                slot = ps.Count - 1;
            }
            if (slot < 0) return false;
            string before = ps[slot].control;
            ps[slot].control = control;
            OnControlChanged(ps[slot]);
            handPlaced[slot] = false; // its hand appears over its own panel
            // a new hand starts with its chip in it, ready to pick (a player just switching controllers keeps their pick)
            bool newHand = !(before.StartsWith("pad:") || Controllers.IsJoyConPair(before)) || GameLoop.PadMissing(before);
            SyncTokens();
            if (newHand && tokenHeldBy[slot] < 0 && holding[slot] < 0) Grab(slot, slot);
            game.Toast(what + " joined as P" + (slot + 1));
            return true;
        }

        // Coming in from the title menu: every human is choosing (their hand over their last fighter: point to change,
        // A / click to lock in), the CPUs locked on theirs; the screen's parts come in one after another (SelectIntro).
        void EnterSelect()
        {
            screen = Screen.Select;
            for (int h = 0; h < 4; h++) PutBack(h);
            SyncTokens();
            for (int p = 0; p < game.players.Count; p++)
            {
                handPlaced[p] = false;
                if (game.players[p].control != "cpu" && HasHand(p) && tokenHeldBy[p] < 0 && holding[p] < 0) Grab(p, p);
            }
            readyDismissed = false;
            selectIntroAt = Time.unscaledTime;
        }

        // --- the select's way in: the squares pop in one after another, the panels rise, after the sweep -------------------
        float selectIntroAt = -99;
        float IntroK(float delay, float dur)
        {
            if (game.reducedMotion) return 1;
            float t = (Time.unscaledTime - selectIntroAt - delay) / Mathf.Max(0.01f, dur);
            return t >= 1 ? 1 : t <= 0 ? 0 : t;
        }
        static float EaseOutBack(float t) { const float c1 = 1.70158f, c3 = c1 + 1; float u = t - 1; return 1 + c3 * u * u * u + c1 * u * u; }
        static float EaseOutCubic(float t) { float u = 1 - t; return 1 - u * u * u; }

        // Switch-style pairing: L on a left Joy-Con + R on a right one, held together, joins the
        // two as one player (or turns a player on one of them, sideways, into the pair).
        // Returns the two Joy-Cons so their presses do nothing else this frame.
        (InputDevice, InputDevice) JoinJoyConPairs()
        {
            InputDevice l = null, r = null;
            bool tapped = false;
            foreach (var d in Controllers.Pads())
            {
                int owner = OwnerOf(d);
                if (owner >= 0 && !game.players[owner].control.StartsWith("pad:")) continue; // already in a pair
                if (!Controllers.JoyConShoulderHeld(d)) continue;
                if (Controllers.IsJoyCon(d, true) && l == null) l = d;
                else if (Controllers.IsJoyCon(d, false) && r == null) r = d;
                else continue;
                tapped |= Controllers.JoyConShoulderTapped(d);
            }
            if (l == null || r == null || !tapped) return (null, null);
            int lOwner = OwnerOf(l), rOwner = OwnerOf(r);
            if (lOwner >= 0 && rOwner >= 0 && lOwner != rOwner) return (null, null); // both already playing, separately
            Join("joycons:" + l.deviceId + ":" + r.deviceId, "Joy-Con pair", lOwner >= 0 ? lOwner : rOwner);
            return (l, r);
        }

        // Called from StartPressedOnPad (Update) on the select screen. True: start the match (pressed on READY TO FIGHT!).
        bool TickSelect()
        {
            if (Time.frameCount - selectFrame > 1) readyAt = -1; // just back on the select: the banner comes in again
            selectFrame = Time.frameCount;
            if (game.StartingFor >= 0)
            {
                // the match is starting: the banner's on its way out (with a whoosh), hands off
                if (!bannerLeaving) game.PlayUi("combat/launch_whoosh_1", 0.5f);
                bannerLeaving = true;
                return false;
            }
            bannerLeaving = false;
            bool ready = readyAt >= 0, start = false; // READY TO FIGHT! is up: confirm starts the match, back puts it away
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            SyncTokens();
            var (pairL, pairR) = JoinJoyConPairs();
            foreach (var d in Controllers.Pads())
            {
                if (d == pairL || d == pairR) continue;
                var mi = Controllers.PollMenu(d);
                int owner = OwnerOf(d);
                // A controller nobody has joins by holding both bumpers (L + R, like the Switch): it takes the first
                // slot waiting for a controller, then a CPU's (P2 on CPU becomes this controller), then a new slot.
                // Until then it does nothing, so a guest's presses can't move anyone's hand or the stage.
                if (owner < 0)
                {
                    if (Controllers.BumpersJoin(d)) JoinPad(d);
                    continue;
                }
                int h = owner;
                // the d-pad jumps the hand from fighter to fighter / button to button; the stick glides it
                var step = Controllers.DpadStep(d, out bool dpadHeld);
                if (step != Vector2Int.zero) SnapHand(h, step);
                if (!dpadHeld) MoveHand(h, mi.stick, dt);
                if (ready)
                {
                    if (mi.start || (mi.confirm && ReadyConfirm(h))) start = true;
                    else if (mi.back) DismissReady(); // (the banner put away, the hand still free)
                }
                else
                {
                    if (mi.start) PutChipsDown(); // (START with a chip still carried: every chip down on its fighter)
                    else if (mi.confirm) HandConfirm(h, true);
                    if (mi.back && BackOut(h)) return false;
                }
                if (mi.randomPool) ToggleRandomPool(TileAt(HotPoint(h)));
                MenuStep(mi);
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                var v = Vector2.zero;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) v.x -= 1;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) v.x += 1;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) v.y += 1;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) v.y -= 1;
                int h = MouseHand();
                MoveHand(h, v * 0.8f, dt);
                bool enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                bool confirm = kb.spaceKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame || enter;
                bool back = kb.kKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                if (ready)
                {
                    if (confirm && ReadyConfirm(h)) start = true;
                    else if (back || kb.escapeKey.wasPressedThisFrame) DismissReady();
                }
                else
                {
                    if (enter && (!AllChipsDown() || readyDismissed)) PutChipsDown(); // (Enter is START: chips carried go down, the banner comes back)
                    else if (confirm) HandConfirm(h, true);
                    if (back && BackOut(h)) return false;
                    if (kb.escapeKey.wasPressedThisFrame) { BackFromSelect(); return false; } // back to the menu page it came from (GameUI.Title.cs)
                }
                if (kb.xKey.wasPressedThisFrame) ToggleRandomPool(TileAt(HotPoint(h)));
                MenuStep(new Controllers.MenuInput
                {
                    add = kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame,
                    remove = kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame,
                    stagePrev = kb.qKey.wasPressedThisFrame,
                    stageNext = kb.eKey.wasPressedThisFrame,
                });
            }
            if (startRequested) // (a click on the banner)
            {
                startRequested = false;
                start |= ready;
            }
            start &= AllChipsDown(); // (someone took their chip back this same frame)
            TickReady();
            return start;
        }

        // Mouse on the grid: the mouse hand follows the pointer; click picks up / drops chips
        // (or drag a chip and let go on a fighter); right-click takes your chip back.
        void MouseOnGrid()
        {
            var e = Event.current;
            int mh = MouseHand();
            if (e.type == EventType.Repaint && mouseMoved)
            {
                handPos[mh] = e.mousePosition;
                handPlaced[mh] = true;
            }
            bool onGrid = TileAt(e.mousePosition) >= 0 || TokenUnder(e.mousePosition) >= 0
                          || (holding[mh] >= 0 && TileAt(e.mousePosition + HeldChipOffset) >= 0);
            if (e.type == EventType.MouseDown && onGrid)
            {
                handPos[mh] = e.mousePosition;
                handPlaced[mh] = true;
                if (e.button == 0)
                {
                    HandConfirm(mh, false);
                    dragFrom = e.mousePosition;
                    gridDrag = true;
                }
                else if (e.button == 1) HandBack(mh);
                else if (e.button == 2) ToggleRandomPool(TileAt(e.mousePosition));
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0)
            {
                // only a drag that started on the grid ends here: a click that went down on a button (the stage panel, its
                // arrows, RULES...) keeps its release, or the button would never fire while the hand is still choosing
                bool fromGrid = gridDrag;
                gridDrag = false;
                if (fromGrid && holding[mh] >= 0 && (e.mousePosition - dragFrom).magnitude > 14)
                {
                    handPos[mh] = e.mousePosition;
                    int tile = TileAt(HotPoint(mh));
                    if (tile >= 0) Drop(mh, tile, HotPoint(mh));
                    e.Use();
                }
            }
        }

        // Each choosing hand picks whatever it's over (HoverPick); panels show the picks themselves (no previews now).
        void UpdatePreviews()
        {
            for (int t = 0; t < 4; t++) preview[t] = null;
            for (int h = 0; h < game.players.Count; h++)
            {
                if (holding[h] < 0 || !handPlaced[h]) continue;
                int tile = TileAt(HotPoint(h));
                if (tile >= 0) HoverPick(holding[h], tile);
            }
        }

        // --- Drawing -----------------------------------------------------------------------------------
        GUIStyle chipLabel, handLabel;

        void DrawChip(Vector2 c, int p, bool lifted)
        {
            float size = ChipSize * (lifted ? 1.12f : 1f);
            var sh = lifted ? new Vector2(7, 11) : new Vector2(2, 3);
            Circle(c + sh, size * 0.5f, new Color(0, 0, 0, lifted ? 0.28f : 0.45f));
            var r = new Rect(c.x - size / 2, c.y - size / 2, size, size);
            var old = GUI.color;
            GUI.color = PortColor(p);
            GUI.DrawTexture(r, ChipTint());
            GUI.color = Color.white;
            GUI.DrawTexture(r, ChipOverlay());
            GUI.color = old;
            chipLabel ??= new GUIStyle(chip) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            string text = game.players[p].control == "cpu" ? "CPU" : "P" + (p + 1);
            OutlinedText(new Rect(r.x, r.y, r.width, r.height), text, chipLabel, Color.white, 1.2f);
        }

        // Who's on each square: a tag per player (P1.. / CPU) in their colour along its top, pulsing while they're choosing,
        // solid once locked in.
        GUIStyle pickTag;
        void DrawPickTags()
        {
            pickTag ??= new GUIStyle(chip) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
            var count = new Dictionary<int, int>();
            for (int t = 0; t < game.players.Count; t++)
            {
                int tile = TileOfPick(PickOf(t));
                if (tile < 0 || tile >= tiles.Length) continue;
                count.TryGetValue(tile, out int k);
                count[tile] = k + 1;
                var r = tiles[tile];
                var tr = new Rect(r.x + 3 + k * 30, r.y + 3, 28, 16);
                var pc = PortColor(t);
                bool choosing = tokenHeldBy[t] >= 0;
                float a = choosing ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 7 + t) : 1;
                Fill(new Rect(tr.x + 1, tr.y + 2, tr.width, tr.height), new Color(0, 0, 0, 0.4f * a), false);
                Fill(tr, new Color(pc.r, pc.g, pc.b, a), false);
                OutlinedText(tr, game.players[t].control == "cpu" ? "CPU" : "P" + (t + 1), pickTag, Color.white, 1);
            }
        }

        // The glow under the squares: each player's pick in their colour (breathing; brighter while they're still choosing),
        // and the square under each hand lit in that hand's colour.
        void DrawTileGlows()
        {
            for (int t = 0; t < game.players.Count; t++)
            {
                int tile = TileOfPick(PickOf(t));
                if (tile < 0 || tile >= tiles.Length) continue;
                var pc = PortColor(t);
                bool choosing = tokenHeldBy[t] >= 0;
                float breathe = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (choosing ? 5f : 2.2f) + t * 1.3f);
                float flare = Mathf.Exp(-(Time.unscaledTime - pickedAt[t]) / 0.35f);
                var r = tiles[tile];
                Glow(r.center, r.width * (0.78f + 0.08f * breathe + 0.25f * flare), new Color(pc.r, pc.g, pc.b, 0.45f + 0.25f * breathe + 0.3f * flare));
            }
            // (eased in and out with the square's hover: GameUI.SelectFeel.cs)
            for (int i = 0; i < tiles.Length && i < tileHover.Length; i++)
            {
                float hv = tileHover[i];
                if (hv <= 0.001f || tileLitBy[i] < 0 || TileAt(tiles[i].center) < 0) continue;
                var pc = PortColor(tileLitBy[i]);
                Glow(tiles[i].center, tiles[i].width * (0.6f + 0.1f * hv), new Color(pc.r, pc.g, pc.b, 0.4f * SelEase(hv)));
            }
        }

        void DrawHands()
        {
            for (int h = 0; h < game.players.Count; h++)
            {
                if (!HasHand(h)) continue;
                if (!handPlaced[h])
                {
                    // a new hand appears pointing at its own fighter (ready to move or confirm)
                    int ti = TileOfPick(PickOf(h));
                    var pr = ti >= 0 && ti < tiles.Length ? tiles[ti] : panelRects[h];
                    handPos[h] = new Vector2(pr.x + pr.width * 0.5f, pr.y + pr.height * 0.55f);
                    handPlaced[h] = true;
                    handShownFrame[h] = -1; // (appears there, no glide)
                }
                var tip = HandShown(h); // (a controller's hand glides; the mouse's follows exactly: GameUI.SelectFeel.cs)
                // choosing for a CPU: its tag rides on the hand
                if (holding[h] >= 0 && holding[h] != h)
                {
                    pickTag ??= new GUIStyle(chip) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
                    var cr = new Rect(tip.x + 18, tip.y + 4, 40, 18);
                    Fill(cr, PortColor(holding[h]), false);
                    OutlinedText(cr, "CPU", pickTag, Color.white, 1);
                }
                var r = new Rect(tip.x - HandTip.x * HandDraw, tip.y - HandTip.y * HandDraw, HandDraw, HandDraw);
                var old = GUI.color;
                GUI.color = new Color(0, 0, 0, 0.25f);
                GUI.DrawTexture(new Rect(r.x + 5, r.y + 7, r.width, r.height), HandTex(), ScaleMode.StretchToFill);
                GUI.color = Color.white;
                GUI.DrawTexture(r, HandTex());
                GUI.color = PortColor(h);
                GUI.DrawTexture(r, CuffTex());
                GUI.color = old;
                handLabel ??= new GUIStyle(chip) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
                var lc = new Vector2(r.x + HandLabel.x * HandDraw, r.y + HandLabel.y * HandDraw);
                OutlinedText(new Rect(lc.x - 20, lc.y - 11, 40, 22), "P" + (h + 1), handLabel, PortColor(h), 1.5f);
            }
        }

        GUIStyle randomTileQ;

        // The RANDOM square: a big slanted question mark on a deep blue card.
        void DrawRandomTile(Rect r, int litBy, int pickedBy = -1, float hov = -1)
        {
            if (hov < 0) hov = litBy >= 0 ? 1 : 0;
            if (litBy < 0) hov = 0;
            r = new Rect(r.x - 2 * hov, r.y - 3 * hov, r.width + 4 * hov, r.height + 4 * hov);
            var rest = pickedBy >= 0 ? PortColor(pickedBy) : SelEdge;
            var rim = litBy >= 0 ? Color.Lerp(rest, PortColor(litBy), hov) : rest;
            Fill(r, pickedBy >= 0 ? new Color(0.1f, 0.2f, 0.5f) : Color.Lerp(new Color(0.06f, 0.12f, 0.34f), new Color(0.1f, 0.2f, 0.5f), hov), false);
            randomTileQ ??= new GUIStyle(selTileQ) { fontSize = Mathf.RoundToInt(r.height * 0.72f) };
            LeanText(new Rect(r.x, r.y, r.width, r.height - 20), "?", randomTileQ, Color.white, 2);
            Fill(new Rect(r.x + 2, r.yMax - 22, r.width - 4, 20), new Color(0.02f, 0.04f, 0.1f, 0.88f), false);
            LeanText(new Rect(r.x, r.yMax - 22, r.width, 20), "RANDOM", selTileName, Color.white, 1);
            Frame(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(rim.r, rim.g, rim.b, 0.25f), 3);
            Frame(r, rim, Mathf.RoundToInt(Mathf.Lerp(pickedBy >= 0 ? 3 : 2, 4, hov)));
        }

        // --- Procedural textures: a white cartoon glove pointing up-left, and a poker chip ---------------
        static Texture2D handTex, cuffTex, chipTint, chipOverlay;
        static Vector2 HandTip, HandLabel; // fingertip / back-of-hand label, as fractions of the texture

        static float SdCapsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var pa = p - a;
            var ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
            return (pa - ba * t).magnitude - r;
        }

        static float SdRoundBox(Vector2 p, Vector2 c, Vector2 half, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(r, r);
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
        }

        static Texture2D HandTex() { if (handTex == null) BuildHand(); return handTex; }
        static Texture2D CuffTex() { if (cuffTex == null) BuildHand(); return cuffTex; }

        static void BuildHand()
        {
            const int N = 160;
            var origin = new Vector2(40, 38);           // fingertip, texture pixels (y down)
            float ang = -28 * Mathf.Deg2Rad;             // finger tilted to point up-left
            float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
            // Shapes in the hand's own frame: fingertip at (0,0), finger pointing up (-v).
            var palmC = new Vector2(12, 70);
            var knuckles = new[] { (new Vector2(27, 50), 10f), (new Vector2(31, 62), 9.5f), (new Vector2(32, 74), 9f) };
            handTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            cuffTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var hp = new Color[N * N];
            var cp = new Color[N * N];
            const float T = 5; // ink outline width (texture pixels)
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var w = new Vector2(x + 0.5f, y + 0.5f) - origin;
                    var q = new Vector2(w.x * cs + w.y * sn, -w.x * sn + w.y * cs); // world -> hand frame
                    float finger = SdCapsule(q, new Vector2(0, 9), new Vector2(0, 46), 9);
                    float palm = SdRoundBox(q, palmC, new Vector2(21, 19), 13);
                    float thumb = SdCapsule(q, new Vector2(-9, 70), new Vector2(-15, 55), 8f); // tucked against the palm
                    float glove = Mathf.Min(Mathf.Min(finger, palm), thumb);
                    float seams = 99;
                    foreach (var (c, r) in knuckles)
                    {
                        float k = (q - c).magnitude - r;
                        glove = Mathf.Min(glove, k);
                        if (palm > -1) seams = Mathf.Min(seams, Mathf.Abs(k));
                    }
                    if (palm > -2) seams = Mathf.Min(seams, Mathf.Abs(thumb));
                    float cuff = SdRoundBox(q, new Vector2(13, 97), new Vector2(23, 9), 5);
                    float d = Mathf.Min(glove, cuff);
                    float alpha = Mathf.Clamp01(T + 0.5f - d);
                    float shade = Mathf.Clamp01(-d / 16f);
                    var fill = Color.Lerp(new Color(0.76f, 0.78f, 0.88f), Color.white, shade);
                    if (seams < 1.4f && d < -1) fill = Color.Lerp(Ink, fill, seams / 1.4f);
                    if (Mathf.Abs(cuff) < 2.2f && glove < 0) fill = Ink;
                    var col = Color.Lerp(Ink, fill, Mathf.Clamp01(0.5f - d));
                    int i = (N - 1 - y) * N + x;
                    hp[i] = new Color(col.r, col.g, col.b, alpha);
                    float ca = Mathf.Clamp01(-cuff - 1.8f);
                    float cshade = Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(-cuff / 7f));
                    cp[i] = new Color(cshade, cshade, cshade, ca);
                }
            handTex.SetPixels(hp);
            handTex.Apply();
            cuffTex.SetPixels(cp);
            cuffTex.Apply();
            HandTip = new Vector2(origin.x / N, (origin.y - 1) / N);
            var lp = palmC + new Vector2(-2, 2);
            var lw = new Vector2(lp.x * cs - lp.y * sn, lp.x * sn + lp.y * cs) + origin; // hand frame -> world
            HandLabel = new Vector2(lw.x / N, lw.y / N);
        }

        static Texture2D ChipTint() { if (chipTint == null) BuildChip(); return chipTint; }
        static Texture2D ChipOverlay() { if (chipOverlay == null) BuildChip(); return chipOverlay; }

        static void BuildChip()
        {
            const int N = 128;
            const float R = 60, c = N / 2f;
            chipTint = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            chipOverlay = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var tp = new Color[N * N];
            var op = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var v = new Vector2(x + 0.5f - c, y + 0.5f - c); // y down
                    float r = v.magnitude;
                    int i = (N - 1 - y) * N + x;
                    tp[i] = new Color(1, 1, 1, Mathf.Clamp01(R - 2.5f - r));
                    // overlay: white edge inserts, an inner ring, ink rims and a little shading
                    float a = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + 22.5f;
                    float seg = Mathf.Abs(Mathf.Repeat(a, 45) - 22.5f);            // 0 at the middle of each insert
                    float insert = Mathf.Clamp01(8.5f - seg) * Mathf.Clamp01(r - 43.5f) * Mathf.Clamp01(R - 5 - r);
                    float ring = Mathf.Clamp01(1.6f - Mathf.Abs(r - 37.5f));
                    float ink = Mathf.Max(Mathf.Clamp01(1.5f - Mathf.Abs(r - (R - 2))), Mathf.Clamp01(1.1f - Mathf.Abs(r - 43)) * 0.6f);
                    float lit = Mathf.Clamp01(Vector2.Dot(v / R, new Vector2(0.55f, 0.83f)));  // lower-right in shadow
                    var col = new Color(1, 1, 1, Mathf.Max(insert, ring * 0.9f));
                    col = Color.Lerp(col, new Color(Ink.r, Ink.g, Ink.b, 1), ink);
                    if (col.a < 0.2f && r < R) col = new Color(0, 0, 0, lit * 0.22f);
                    if (r > R + 0.5f) col.a = 0;
                    op[i] = col;
                }
            chipTint.SetPixels(tp);
            chipTint.Apply();
            chipOverlay.SetPixels(op);
            chipOverlay.Apply();
        }
    }
}
