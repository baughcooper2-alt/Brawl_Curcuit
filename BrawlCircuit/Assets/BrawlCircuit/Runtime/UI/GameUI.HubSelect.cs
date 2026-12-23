// =============================================================================
// GameUI.HubSelect.cs - CHARACTER SELECT, from the owner's handoff (character-select-spec.json): a centred 4 x 3 grid
// of square tiles, Darwin and Koko in the first two and the other ten blank (blank slots never take the focus). Each
// player's fighter stands on their pedestal in 3D, in their idle (PedestalStage): P1 red on the left, P2 blue on the
// right, showing what they're on (or have picked).
//
//   Seats (Sim/UI/FocusNav.cs PickFlow): P1 is the first controller (the keyboard if there's none; the mouse drives P1
//   too). P2 is a CPU until a second player presses A: a second controller, or the keyboard when P1 is on a controller.
//   A picks the focused fighter, A again is READY; B unreadies, then unpicks, then (nothing picked) goes back. Once P1 is
//   ready against a CPU, P1 picks the CPU's fighter (one A). Both players may pick the same fighter.
//   ADD PLAYER (+ / START, the + key, or a click): a third and a fourth seat, CPUs until someone joins; a controller that
//   presses A with every seat taken by a player adds its own. - / SELECT (the - key, or a CPU's REMOVE) takes the last CPU
//   away. With three or four the roster is smaller, the fighters stand in a row and each has a panel along the bottom.
//   With everyone ready the strip under the grid turns gold: LEFT / RIGHT pick the stage, A fights.
//   Tile states: AVAILABLE (silver), FOCUSED (cyan frame and corner brackets, the focusing player's tag), SELECTED (the
//   player's colour, their tag and a check), READY (plus a green READY chip), PRESSED (a quick dip).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        PickFlow pick;
        bool pickTraining;
        Screen pickBack = Screen.HubPlay;
        int pickStage, pickHover = -1;
        readonly float[] pickPressAt = new float[PickFlow.Slots];
        readonly int[] pickSkin = { -1, -1, -1, -1 }; // each seat's colour (LB / RB, Q / E): -1 the fighter's applied one (CUSTOMIZE), 0 its own look, n its model's skin n

        class PickHand
        {
            public InputDevice pad;   // null: the keyboard
            public Vector2Int held;
            public float next;
        }
        readonly PickHand[] hands = new PickHand[PickFlow.MaxSeats]; // whose hand is on each seat (null: a CPU)

        // Grid geometry: the spec's (character-select-spec.json, 1920 x 1080).
        // Solo (P2 a CPU): the grid on the left, P1's fighter large on the right (the lobby brief); versus: centred
        // between two equal pedestals.
        const float GridX = 604, GridY = 240, SoloGridX = 90, SoloGridY = 200, Tile = 160, Gap = 24;
        bool PickSolo => pick != null && pick.Count == 2 && pick.seats[1].cpu;
        bool PickMany => pick != null && pick.Count > 2;
        bool PickCanAdd => pick != null && !pickTraining && pick.Count < PickFlow.MaxSeats;

        static readonly Color HP3 = Hex("#FFD23F"), HP4 = Hex("#4BD66B"); // (FighterView.PortColors)
        static Color SeatColor(int s) => s == 0 ? HP1 : s == 1 ? HP2 : s == 2 ? HP3 : HP4;
        static int PedSlot(int seat) => seat < 2 ? seat : seat + 4; // (pedestals 2 to 5 are other screens')
        string SeatName(int s) => pick.seats[s].cpu ? PickMany ? "CPU " + (s + 1) : "CPU" : "P" + (s + 1);

        // The seat a controller is on, or -1.
        int HandOf(InputDevice d)
        {
            for (int h = 0; h < hands.Length; h++) if (hands[h] != null && hands[h].pad == d) return h;
            return -1;
        }

        // The asset pack's roster: six-sided tiles (384 x 332) in rows of four, every other row shifted half a tile (a
        // honeycomb; the grid's steps stay PickFlow's four columns, so the controls don't change).
        const float HexW = 168, HexH = HexW * 332f / 384f, HexGap = 8;

        Rect TileRect(int i)
        {
            if (BcOn)
            {
                int col = i % PickFlow.Cols, row = i / PickFlow.Cols;
                if (PickMany)
                {
                    const float w = 130, h = w * 332f / 384f, st = w + 6;
                    return new Rect(960 - (PickFlow.Cols + 0.5f) * st / 2 + (col + (row % 2) * 0.5f) * st, 235 + row * (h + 8), w, h);
                }
                float step = HexW + HexGap, gw = PickFlow.Cols * step + step / 2;
                float hx = PickSolo ? 60 : (1920 - gw) / 2, hy = PickSolo ? 190 : 230;
                return new Rect(hx + col * step + (row % 2 == 1 ? step / 2 : 0), hy + row * (HexH + HexGap), HexW, HexH);
            }
            float gx = PickSolo ? SoloGridX : GridX, gy = PickSolo ? SoloGridY : GridY;
            return new Rect(gx + (i % PickFlow.Cols) * (Tile + Gap), gy + (i / PickFlow.Cols) * (Tile + Gap), Tile, Tile);
        }

        void OpenPick(bool training, Screen back)
        {
            var roster = HubRoster();
            if (roster.Count == 0) { game.Toast("No fighters loaded"); return; }
            pickTraining = training;
            pickBack = back;
            if (pick == null || !SameRoster(pick, roster)) pick = new PickFlow(roster);
            while (pick.Count > 2) pick.Remove(pick.Count - 1);
            pick.Reset();
            pick.Drop(1);
            for (int s = 0; s < pickSkin.Length; s++) { pickSkin[s] = -1; tagMenus[s].open = false; }
            // player 1: whoever pressed A to get here (the keyboard, or that controller)
            var pads = Controllers.Pads();
            hands[0] = new PickHand { pad = !hubLastKeys && hubLastPad != null && pads.Contains(hubLastPad) ? hubLastPad : null };
            for (int h = 1; h < hands.Length; h++) hands[h] = null;
            var st = QuickStages(pickTraining);
            pickStage = Mathf.Clamp(Mathf.Max(0, st.IndexOf(game.stageId)), 0, Mathf.Max(0, st.Count - 1));
            HubGo(Screen.HubPick);
        }

        static bool SameRoster(PickFlow f, List<string> roster)
        {
            for (int i = 0; i < PickFlow.Slots; i++)
                if (f.slots[i] != (i < roster.Count ? roster[i] : null)) return false;
            return true;
        }

        // One hand's step (with repeat), A and B this frame.
        (Vector2Int dir, bool a, bool b) HandInput(PickHand h)
        {
            Vector2 v = Vector2.zero;
            bool a = false, b = false;
            if (h.pad != null)
            {
                var mi = Controllers.PollMenu(h.pad);
                v = mi.stick;
                a = mi.confirm;
                b = mi.back;
            }
            else
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.upArrowKey.isPressed || kb.wKey.isPressed) v.y = 1;
                    else if (kb.downArrowKey.isPressed || kb.sKey.isPressed) v.y = -1;
                    if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) v.x = -1;
                    else if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) v.x = 1;
                    a = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                    b = kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                }
            }
            var dir = new Vector2Int(Mathf.Abs(v.x) > 0.6f ? (int)Mathf.Sign(v.x) : 0, Mathf.Abs(v.y) > 0.6f ? (int)Mathf.Sign(v.y) : 0);
            if (dir == Vector2Int.zero || dir != h.held)
            {
                h.held = dir;
                h.next = Time.unscaledTime + 0.35f;
                return (dir, a, b);
            }
            if (Time.unscaledTime < h.next) return (Vector2Int.zero, a, b);
            h.next = Time.unscaledTime + 0.09f;
            return (dir, a, b);
        }

        bool TickPick()
        {
            if (pick == null) { HubGo(Screen.HubMain); return false; }
            if (vsLeaving && game.StartingFor < 0) { vsAt = -1; vsLeaving = false; } // (back from the match)
            if (vsAt >= 0) return !vsLeaving && TickVs(); // (leaving: it stays up under the fade to black)
            // another player joins: a free controller's A, or the keyboard's when nobody's on it
            foreach (var d in Controllers.Pads())
                if (HandOf(d) < 0 && Controllers.PollMenu(d).confirm && JoinHand(new PickHand { pad = d })) return false;
            var keys = Keyboard.current;
            bool keysFree = true;
            foreach (var h in hands) keysFree &= h == null || h.pad != null;
            if (keysFree && keys != null && (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) && JoinHand(new PickHand())) return false;
            if (TagClaimPad()) return false;
            if (PickSeatsPressed()) return false;
            PickLevelPressed();
            for (int h = 0; h < pick.Count; h++)
            {
                var hand = hands[h];
                if (hand == null) continue;
                var (dir, a, b) = HandInput(hand);
                if (dir != Vector2Int.zero || a || b) hubMouse = false;
                // the NAME menu: open, it takes the hand's input; Y / TAB opens it (a player, not the CPU)
                if (TagMenuOpen(h)) { TagStep(h, hand, dir, a, b); continue; }
                if (TagOpenPressed(hand) && !pick.seats[h].cpu) { OpenTagMenu(h); continue; }
                int cycle = SkinCyclePressed(hand);
                if (cycle != 0) { CycleSkin(pick.Active(h), cycle); continue; }
                if (h == 0)
                {
                    var mouse = Mouse.current;
                    if (mouse != null && hubMouse)
                    {
                        if (mouse.leftButton.wasPressedThisFrame && pickHover >= 0) { pick.seats[pick.Active(0)].focus = pickHover; a = true; }
                        if (mouse.rightButton.wasPressedThisFrame) b = true;
                    }
                }
                if (PickStep(h, dir, a, b)) return true;
                if (screen != Screen.HubPick) return false; // (B left the screen)
            }
            return false;
        }

        // A player sits down: at the first CPU's seat, else at a new one. False: every seat has a player.
        bool JoinHand(PickHand h)
        {
            int seat = -1;
            for (int s = 1; s < pick.Count && seat < 0; s++) if (pick.seats[s].cpu) seat = s;
            if (seat < 0 && PickCanAdd) seat = pick.Add();
            if (seat < 0) return false;
            hands[seat] = h;
            pick.Join(seat);
            HubSfx("pick_select");
            return true;
        }

        // ADD PLAYER: one more CPU seat (a player can take it by pressing A).
        void PickAdd()
        {
            if (!PickCanAdd) return;
            int s = pick.Add();
            hands[s] = null;
            pickSkin[s] = -1;
            PickLevels[s] = PickLevels[s - 1];
            tagMenus[s].open = false;
            HubSfx("pick_select");
        }

        // A seat goes; the ones after it move up, each with its hand, colour and name.
        void PickRemove(int seat)
        {
            if (!pick.Remove(seat)) return;
            PickTag(0); // (the names read in)
            int last = PickFlow.MaxSeats - 1;
            for (int s = seat; s < last; s++) { hands[s] = hands[s + 1]; pickSkin[s] = pickSkin[s + 1]; pickTags[s] = pickTags[s + 1]; PickLevels[s] = PickLevels[s + 1]; }
            hands[last] = null;
            pickSkin[last] = -1;
            pickTags[last] = NameTags.Seat(last);
            for (int s = seat; s <= last; s++) tagMenus[s].open = false;
            HubSfx("pick_back", 0.6f);
        }

        // + / START and - / SELECT on a seated controller, + and - on the keyboard (not while a name is being typed).
        bool PickSeatsPressed()
        {
            bool add = false, remove = false;
            for (int h = 0; h < pick.Count; h++)
            {
                if (hands[h]?.pad == null || TagMenuOpen(h)) continue;
                var mi = Controllers.PollMenu(hands[h].pad);
                add |= mi.start;
                remove |= mi.remove;
            }
            bool typing = false;
            foreach (var m in tagMenus) typing |= m.open;
            var kb = Keyboard.current;
            if (kb != null && !typing)
            {
                add |= kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame;
                remove |= kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame;
            }
            if (add && PickCanAdd) { PickAdd(); return true; }
            if (remove && PickMany)
                for (int s = pick.Count - 1; s > 0; s--) if (pick.seats[s].cpu) { PickRemove(s); return true; }
            return false;
        }

        // --- CPU LEVEL, 1 (gentle) to 9 (as good as it gets), each computer player's own; kept between runs. The arrows on its plate,
        // or LT / RT, or 1-9 on the keyboard for the CPU P1 is on.
        const string PrefCpuLevels = "bc.cpuLevels";
        int[] pickLevels;
        int[] PickLevels
        {
            get
            {
                if (pickLevels != null) return pickLevels;
                pickLevels = new[] { 5, 5, 5, 5 };
                var saved = PlayerPrefs.GetString(PrefCpuLevels, "").Split(',');
                for (int s = 0; s < pickLevels.Length && s < saved.Length; s++)
                    if (int.TryParse(saved[s], out int v)) pickLevels[s] = Mathf.Clamp(v, 1, 9);
                return pickLevels;
            }
        }

        void SetPickLevel(int seat, int level)
        {
            level = Mathf.Clamp(level, 1, 9);
            if (PickLevels[seat] == level) return;
            PickLevels[seat] = level;
            PlayerPrefs.SetString(PrefCpuLevels, string.Join(",", PickLevels));
            HubSfx("pick_move", 0.55f);
        }

        // The CPU the level buttons change: the one P1 is picking for, else the first (-1: none, or training's dummy).
        int LevelSeat()
        {
            if (pickTraining) return -1;
            int at = pick.Active(0);
            if (at > 0 && pick.seats[at].cpu) return at;
            for (int s = 1; s < pick.Count; s++) if (pick.seats[s].cpu) return s;
            return -1;
        }

        void PickLevelPressed()
        {
            int s = LevelSeat();
            if (s < 0) return;
            var h = hands[0];
            if (h?.pad != null && !TagMenuOpen(0))
            {
                var mi = Controllers.PollMenu(h.pad);
                if (mi.stocksDown) SetPickLevel(s, PickLevels[s] - 1);
                if (mi.stocksUp) SetPickLevel(s, PickLevels[s] + 1);
            }
            foreach (var m in tagMenus) if (m.open) return; // (numbers go in the name)
            var kb = Keyboard.current;
            if (kb == null) return;
            for (int d = 1; d <= 9; d++)
                if (kb[Key.Digit1 + (d - 1)].wasPressedThisFrame || kb[Key.Numpad1 + (d - 1)].wasPressedThisFrame) SetPickLevel(s, d);
        }

        // One player's input. True: start the match.
        bool PickStep(int human, Vector2Int dir, bool a, bool b)
        {
            int seat = pick.Active(human);
            if (pick.AllReady && dir.x != 0 && dir.y == 0)
            {
                var st = QuickStages(pickTraining);
                if (st.Count > 0) { pickStage = (pickStage + dir.x + st.Count) % st.Count; HubSfx("pick_move", 0.5f); }
                dir = Vector2Int.zero;
            }
            else if (pick.AllReady && dir.y != 0 && dir.x == 0)
            {
                // UP / DOWN: the stage's form, BATTLEFIELD (its three platforms) or FLAT (the main deck alone)
                game.stageFlat = !game.stageFlat;
                game.SaveSetup();
                HubSfx("pick_move", 0.5f);
                dir = Vector2Int.zero;
            }
            if (dir != Vector2Int.zero && pick.Move(seat, dir.x, -dir.y) == PickFlow.Out.Moved) HubSfx("pick_move", 0.55f);
            if (a)
            {
                int f = pick.seats[seat].focus;
                var o = pick.Confirm(seat);
                if (o == PickFlow.Out.Start)
                {
                    PickStart();
                    // the VS screen first (not for training, nor without its art): the match starts when it's done
                    if (pickTraining || Kit("backgrounds/loading.png") == null) return true;
                    vsAt = Time.unscaledTime;
                    HubSfx("menu_select");
                    game.Announce("enter_circuit"); // "Enter the Circuit!" over the VS screen
                    return false;
                }
                if (o == PickFlow.Out.Picked)
                {
                    HubSfx("pick_select");
                    if (f >= 0) pickPressAt[f] = Time.unscaledTime;
                    if (pick.seats[seat].pick != null) game.Announce(pick.seats[seat].pick); // the announcer calls the fighter (once, on the pick)
                }
                else if (o == PickFlow.Out.Readied)
                {
                    HubSfx("pick_ready");
                    if (f >= 0) pickPressAt[f] = Time.unscaledTime;
                    pickReadyAt2[seat] = Time.unscaledTime;
                    if (f >= 0 && BcOn) BcBurst("Effects/Sheets/ring_pulse.png", TileRect(f).center, HexH * 1.5f);
                    pedestals?.Play(PedSlot(seat), Cfg(pick.seats[seat].pick).ready); // their ready pose (a taunt of their own: GameUI.Lobby.cs)
                }
            }
            if (b)
            {
                var o = pick.Back(seat);
                if (o == PickFlow.Out.Leave)
                {
                    if (human > 0 && PickMany) PickRemove(human);
                    else if (human > 0) { pick.Drop(human); hands[human] = null; HubSfx("pick_back", 0.6f); }
                    else HubBack();
                }
                else HubSfx("pick_back", 0.6f);
            }
            return false;
        }

        // Everyone's ready and A was pressed: the picks into the game's setup, then the match (its fade, then StartMatch).
        void PickStart()
        {
            var st = QuickStages(pickTraining);
            if (st.Count == 0) { game.Toast("No stages loaded"); return; }
            string Control(PickHand h) => h == null ? "cpu" : h.pad != null ? "pad:" + h.pad.deviceId : "kbA";
            game.players.Clear();
            for (int s = 0; s < pick.Count; s++)
            {
                bool cpu = pick.seats[s].cpu;
                game.players.Add(new PlayerSetup { charId = pick.seats[s].pick, control = cpu ? "cpu" : Control(hands[s]), team = s,
                                                   cpuLevel = pickTraining ? 0 : PickLevels[s], tag = cpu ? "" : PickTag(s), preset = cpu ? "" : PickTag(s), skin = PickAlt(s) });
            }
            game.stageId = st[pickStage % st.Count];
            game.stageBf = false;
            game.teamBattle = false;
            game.training = pickTraining;
            game.devMode = false;
            game.showDebug = false;
            quickFrom = false;
            HubSfx("menu_select");
            HubLeave();
        }

        // A fighter's model profile when it comes in palette colours (models.json "skins"), else null.
        static View.ModelProfile PickSkins(string id)
        {
            var def = id != null ? GameData.Character(id) : null;
            return def != null && View.ModelLibrary.Profiles.TryGetValue(def.modelProfile ?? "", out var prof) && prof.skins.Count > 0 ? prof : null;
        }

        // A seat's colour for the fighter it shows: 0 its own, n its skin n (0 for a fighter with none).
        int PickAlt(int seat)
        {
            string id = PickShown(seat);
            var prof = PickSkins(id);
            if (prof == null) return 0;
            return (pickSkin[seat] < 0 ? CustomAlt(id) : pickSkin[seat]) % (prof.skins.Count + 1);
        }

        // LB / RB on a controller, Q / E on the keyboard: -1 / +1, else 0.
        static int SkinCyclePressed(PickHand h)
        {
            if (h.pad != null)
            {
                var mi = Controllers.PollMenu(h.pad);
                return mi.stagePrev ? -1 : mi.stageNext ? 1 : 0;
            }
            var kb = Keyboard.current;
            return kb == null ? 0 : kb.qKey.wasPressedThisFrame ? -1 : kb.eKey.wasPressedThisFrame ? 1 : 0;
        }

        void CycleSkin(int seat, int dir)
        {
            var prof = PickSkins(PickShown(seat));
            if (prof == null || pick.seats[seat].ready) return;
            int kinds = prof.skins.Count + 1;
            int cur = pickSkin[seat] < 0 ? CustomAlt(PickShown(seat)) : pickSkin[seat];
            pickSkin[seat] = (cur % kinds + dir + kinds) % kinds;
            HubSfx("pick_move", 0.55f);
        }

        // ---------------------------------------------------------------- drawing

        string PickShown(int seat)
        {
            var s = pick.seats[seat];
            return s.pick ?? (s.focus >= 0 && s.focus < PickFlow.Slots ? pick.slots[s.focus] : null);
        }

        void DrawPick()
        {
            if (pick == null) return;
            var e = Event.current;
            if (e.type == EventType.Repaint) pickHover = -1;

            bool solo = PickSolo;
            // the pedestals: each player's fighter in 3D. Solo: P1 large on the right, the CPU small beyond; versus: equal.
            if (solo)
            {
                LPreview(0, PickShown(0), -1, new Rect(880, 150, 640, 760), 0, PickAlt(0));
                LPreview(1, PickShown(1), -1, new Rect(1540, 170, 340, 420), 1, PickAlt(1));
            }
            else if (PickMany)
                for (int s = 0; s < pick.Count; s++)
                    LPreview(PedSlot(s), PickShown(s), s < 2 ? 1 : -1, new Rect(SeatPanel(s).x + 40, 330, 360, 430), s, PickAlt(s));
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

            // the tiles come in one after another as the screen opens; once everyone's ready the roster steps aside (back
            // when anyone un-readies) and its place holds READY TO BRAWL and the stage card, clear of the fighters
            float rosterA = !pick.AllReady ? 1 : LCalm ? 0 : 1 - Mathf.Clamp01((Time.unscaledTime - pickReadyAt) / 0.15f);
            for (int i = 0; i < PickFlow.Slots && rosterA > 0.01f; i++)
            {
                float a = rosterA * (LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - hubGoT - i * LRosterStagger) / 0.25f)));
                var m0 = GUI.matrix;
                var c0 = GUI.color;
                GUI.matrix = m0 * Matrix4x4.Translate(new Vector3(0, 24 * (1 - a), 0));
                GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * a);
                DrawPickTile(i);
                GUI.color = c0;
                GUI.matrix = m0;
            }
            if (solo) DrawSoloPanels();

            // the status strip: waiting, or everyone's ready (the stage, then A to fight)
            var strip = solo ? new Rect(940, 880, 520, 90) : PickMany ? new Rect(680, 640, 560, 80) : new Rect(700, 800, 520, 96);
            if (pick.AllReady) DrawStageCard(solo ? new Rect(110, 345, 700, 400) : PickMany ? new Rect(690, 365, 540, 380) : new Rect(650, 370, 620, 410));
            else if (!solo)
            {
                KitSlice(strip, "button-small-disabled", 0.7f);
                string wait = pick.Active(0) > 0 && !pick.seats[pick.Active(0)].ready ? "P1: PICK " + SeatName(pick.Active(0)) + "'S FIGHTER" : "WAITING FOR PLAYERS";
                HText(strip, wait, HFit(wait, 40, strip.width - 50), HSilver);
            }

            for (int s = 0; s < pick.Count; s++) if (s == 0 || !solo) DrawPickPanel(s, SeatPanel(s));
            // ADD PLAYER: under the CPU (solo), in the middle (versus), in the fourth panel's place (three players)
            if (solo && pick.seats[1].cpu) DrawLevel(1, new Rect(1545, 878, 330, 60));
            if (PickCanAdd) DrawAddPlayer(solo ? new Rect(1545, 790, 330, 76) : PickMany ? new Rect(SeatPanel(3).x + 10, 826, 420, 112) : new Rect(765, 902, 390, 72));
            for (int s = 0; s < pick.Count; s++)
            {
                DrawTagPlate(s, SeatPanel(s));
                if (PickMany && pick.seats[s].cpu) DrawRemove(s, SeatPanel(s));
                if (!solo && pick.seats[s].cpu)
                {
                    var sp = SeatPanel(s);
                    DrawLevel(s, PickMany ? new Rect(sp.x + 206, sp.y - 58, 224, 50) : new Rect(sp.xMax - 320, sp.y - 58, 300, 50));
                }
            }
            if (pick == null) return;
            for (int s = 0; s < pick.Count; s++) DrawTagMenu(s, SeatPanel(s));
            DrawFightBanner();
            DrawVs();

            // the mode chip
            var chip = new Rect(1560, 24, 320, 104);
            KitSlice(chip, "button-small-idle", 0.75f);
            HTex(new Rect(chip.x + 28, chip.y + 22, 60, 60), KitIcon(solo ? "solo" : "teams"), Color.white, ScaleMode.ScaleToFit);
            string mode = pickTraining ? "TRAINING" : solo ? "SOLO" : PickMany ? pick.Count + " PLAYERS" : "VERSUS";
            HText(new Rect(chip.x + 104, chip.y, chip.width - 120, chip.height), mode, HFit(mode, 48, chip.width - 130), Color.white, TextAnchor.MiddleLeft);
        }

        // A seat's panel along the bottom: two wide ones, or four places for three or four players.
        Rect SeatPanel(int s) => PickMany ? new Rect(50 + s * 460, 814, 440, 138) : new Rect(s == 0 ? 60 : 1260, 814, 600, 138);

        // A small menu button the mouse can press (its controller button or key drawn on it). True: clicked.
        bool PickButton(Rect r, string glyph, string key, string label, int size)
        {
            var e = Event.current;
            bool over = hubMouse && r.Contains(e.mousePosition);
            KitSlice(r, over ? "button-small-focused" : "button-small-idle", Mathf.Min(0.7f, r.height / 130f));
            float z = r.height * 0.56f;
            var kr = new Rect(r.x + r.height * 0.34f, r.center.y - z / 2, z, z);
            var g = UsePadGlyphs ? Glyph(glyph) : null;
            if (g != null) HTex(kr, g, Color.white, ScaleMode.ScaleToFit);
            else HText(kr, key, Mathf.RoundToInt(z * 1.25f), LAmber, TextAnchor.MiddleCenter, false);
            var lr = new Rect(kr.xMax + 14, r.y, r.xMax - kr.xMax - 34, r.height);
            HText(lr, label, HFit(label, size, lr.width - 4), Color.white, TextAnchor.MiddleLeft);
            if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition)) return false;
            e.Use();
            return true;
        }

        void DrawAddPlayer(Rect r) { if (PickButton(r, "start", "+", "ADD PLAYER", 48)) PickAdd(); }

        // A CPU's REMOVE, where a player's NAME plate would be.
        void DrawRemove(int s, Rect panel) { if (PickButton(new Rect(panel.x + 10, panel.y - 58, 190, 50), "select", "-", "REMOVE", 30)) PickRemove(s); }

        // A CPU's LEVEL plate: an arrow each side for the mouse; brighter on the one the buttons change.
        void DrawLevel(int s, Rect r)
        {
            if (pickTraining) return;
            var e = Event.current;
            int lv = PickLevels[s];
            bool mine = LevelSeat() == s;
            KitSlice(r, mine ? "button-small-focused" : "button-small-idle", Mathf.Min(0.7f, r.height / 130f));
            for (int d = -1; d <= 1; d += 2)
            {
                bool can = d < 0 ? lv > 1 : lv < 9;
                var hit = new Rect(d < 0 ? r.x : r.xMax - r.width * 0.3f, r.y, r.width * 0.3f, r.height);
                float z = r.height * 0.56f * (can && hubMouse && hit.Contains(e.mousePosition) ? 1.2f : 1);
                HTex(new Rect((d < 0 ? r.x + 30 : r.xMax - 30) - z / 2, r.center.y - z / 2, z, z), KitIcon(d < 0 ? "arrow-left" : "arrow-right", true), can ? Color.white : A(Color.white, 0.25f), ScaleMode.ScaleToFit);
                if (e.type != EventType.MouseDown || e.button != 0 || !hit.Contains(e.mousePosition)) continue;
                SetPickLevel(s, lv + d);
                e.Use();
            }
            HText(new Rect(r.x + 48, r.y, r.width - 96, r.height), "LEVEL " + lv, HFit("LEVEL " + lv, 36, r.width - 100), lv >= 8 ? HP1 : lv >= 5 ? LAmber : HReady);
        }

        readonly float[] pickReadyAt2 = { -10, -10, -10, -10 };

        // Solo's extras (the lobby brief): the READY plate beside P1's panel, P1's fighter's name banner under their
        // pedestal (until the stage strip takes its place), the CPU's plate under theirs with P2's join line.
        void DrawSoloPanels()
        {
            var s0 = pick.seats[0];
            var rr = new Rect(700, 836, 300, 100);
            float rk = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - pickReadyAt2[0]) / 0.25f));
            if (s0.ready && Bc("Fighter_Select/ready_stamp.png") != null)
                ScaledAbout(rr.center, Mathf.Lerp(1.25f, 1, rk), () => HTex(rr, Bc("Fighter_Select/ready_stamp.png"), A(Color.white, rk), ScaleMode.ScaleToFit));
            else if (s0.ready)
            {
                ScaledAbout(rr.center, Mathf.Lerp(1.12f, 1, rk), () => LPlate(rr, HReady, A(Color.white, 0.9f)));
                HText(rr, "READY!", 60, LNavy, TextAnchor.MiddleCenter, false);
            }
            else if (s0.pick != null)
            {
                float pulse = LCalm ? 1 : 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 / LIdlePulse);
                LPlate(rr, A(LAmber, pulse), A(Color.white, 0.8f));
                LGlintBar(rr, Mathf.Repeat(Time.unscaledTime, LIdlePulse) / 0.6f, 0.22f, 0.35f);
                HText(rr, "A  READY", 56, LNavy, TextAnchor.MiddleCenter, false);
            }
            else
            {
                LPlate(rr, A(LNavy, 0.75f), A(LCyan, 0.8f));
                HText(rr, "A  CONFIRM", 50, LWhite);
            }
            string p1 = PickShown(0);
            if (BcOn)
            {
                BcNameplate(0, new Rect(1020, 880, 500, 98), p1, false);
            }
            else if (p1 != null)
            {
                var nb = new Rect(1040, 880, 460, 90);
                LPlate(nb, new Color(0.62f, 0.08f, 0.12f, 0.95f), HP1);
                LPlate(new Rect(nb.x - 24, nb.y, 12, nb.height), HP1, Color.clear);
                HText(nb, FighterName(p1).ToUpperInvariant(), 70, LWhite);
            }
            string cpu = PickShown(1);
            var cr = new Rect(1560, 600, 300, 62);
            if (BcOn) BcNameplate(1, cr, cpu, true);
            else
            {
                LPlate(new Rect(cr.x - 10, cr.y, 90, cr.height), A(LCyan, 0.95f), Color.clear);
                HText(new Rect(cr.x - 10, cr.y, 90, cr.height), "CPU", 36, LNavy, TextAnchor.MiddleCenter, false);
                LPlate(new Rect(cr.x + 90, cr.y, cr.width - 90, cr.height), A(LNavy, 0.9f), A(LAmber, 0.9f));
                HText(new Rect(cr.x + 90, cr.y, cr.width - 90, cr.height), cpu != null ? FighterName(cpu).ToUpperInvariant() : "-", 44, LWhite);
            }
            string line = pick.seats[1].ready ? "READY" : s0.ready ? "P1: PICK THE CPU'S FIGHTER" : "WAITING";
            HBody(new Rect(cr.x - 20, cr.yMax + 6, cr.width + 40, 30), line, 24, pick.seats[1].ready ? HReady : HSilver);
            bool pads = UsePadGlyphs;
            string join = hands[0] != null && hands[0].pad != null ? (Controllers.Pads().Count > 1 ? "PLAYER 2: PRESS A (OR ENTER) TO JOIN" : "PLAYER 2: PRESS ENTER TO JOIN")
                                                                   : pads ? "PLAYER 2: PRESS A TO JOIN" : "";
            if (join.Length > 0) HBody(new Rect(cr.x - 60, cr.yMax + 40, cr.width + 80, 60), join, 24, LCyan);
        }

        // One tile, layered as the spec says: background, the portrait inside [36,36,440,360] of the 512 component, the state
        // frame, then the live name, P1 / P2 and READY labels. Blank slots: tile-empty alone.
        void DrawPickTile(int i)
        {
            if (BcOn) { DrawHexTile(i); return; }
            var r = TileRect(i);
            string id = pick.slots[i];
            if (id == null) { KitDraw(r, "tile-empty"); return; }
            var e = Event.current;
            if (e.type == EventType.Repaint && hubMouse && r.Contains(e.mousePosition))
            {
                pickHover = i;
                var s = pick.seats[pick.Active(0)];
                if (!s.ready && s.focus != i) { s.focus = i; HubSfx("pick_move", 0.55f); }
            }
            bool[] focusBy = new bool[4], pickBy = new bool[4], readyBy = new bool[4];
            for (int s = 0; s < pick.Count; s++)
            {
                var seat = pick.seats[s];
                bool driven = s == 0 || !seat.cpu || pick.Active(0) == s;
                focusBy[s] = driven && seat.focus == i && !seat.ready;
                pickBy[s] = seat.pick == id;
                readyBy[s] = pickBy[s] && seat.ready;
            }
            bool picked = System.Array.IndexOf(pickBy, true) >= 0, focused = System.Array.IndexOf(focusBy, true) >= 0;
            float press = Mathf.Clamp01(1 - (Time.unscaledTime - pickPressAt[i]) / 0.15f);
            string frame = press > 0 ? "tile-pressed"
                : pickBy[0] && pickBy[1] ? (readyBy[0] ? "tile-ready-p1" : readyBy[1] ? "tile-ready-p2" : "tile-selected-both")
                : pickBy[0] ? (readyBy[0] ? "tile-ready-p1" : "tile-selected-p1")
                : pickBy[1] ? (readyBy[1] ? "tile-ready-p2" : "tile-selected-p2")
                : focused ? "tile-focused" : "tile-available";
            ScaledAbout(r.center, 1 - 0.06f * press, () =>
            {
                float u = r.width / 512f;
                KitDraw(r, "tile-background");
                var portrait = new Rect(r.x + 36 * u, r.y + 36 * u, 440 * u, 360 * u);
                var pic = HubPortrait(id);
                if (pic != null && e.type == EventType.Repaint)
                {
                    GUI.BeginGroup(portrait);
                    float ps = Mathf.Min(portrait.width, portrait.height); // contain, bottom aligned, never stretched
                    GUI.DrawTexture(new Rect((portrait.width - ps) / 2, portrait.height - ps, ps, ps), pic, ScaleMode.ScaleToFit, true);
                    GUI.EndGroup();
                }
                KitDraw(r, frame);
                // a focus on a tile someone has picked: the brackets over its picked frame
                if (focused && picked && press <= 0) KitDraw(r, "focus-brackets", new Color(1, 1, 1, Pulse));
                HText(new Rect(r.x + 44 * u, r.y + 408 * u, 424 * u, 64 * u), FighterName(id).ToUpperInvariant(), Mathf.RoundToInt(56 * u), Color.white);
                // the picked frames' corner tab: who (both: P1 then P2)
                if (picked && press <= 0)
                {
                    string who = pickBy[0] && pickBy[1] ? "P1 P2" : SeatName(System.Array.IndexOf(pickBy, true));
                    HText(new Rect(r.x + 20 * u, r.y + 36 * u, 120 * u, 60 * u), who, Mathf.RoundToInt(40 * u), Color.white, TextAnchor.MiddleCenter, false);
                }
                if (System.Array.IndexOf(readyBy, true) >= 0 && press <= 0)
                    HText(new Rect(r.x + 300 * u, r.y + 340 * u, 170 * u, 56 * u), "READY", Mathf.RoundToInt(34 * u), Color.white, TextAnchor.MiddleCenter, false);
            });
            // who's focusing (the focus frame has no tab): their tag just above the tile, in their colour
            float tx = r.x;
            for (int s = 0; s < pick.Count; s++)
            {
                if (!focusBy[s] || pickBy[s]) continue;
                var tag = new Rect(tx, r.y - 34, 56, 30);
                HTex(tag, Tex(Color.white), SeatColor(s));
                bool cpuSeat = pick.seats[s].cpu;
                HText(tag, cpuSeat ? "CPU" : "P" + (s + 1), 26, Color.white, TextAnchor.MiddleCenter, false);
                // the pack's pointer on the tile, in the seat's colour (cursor-p1 / -p2 / -cpu), one beside the other
                var cur = s > 1 ? null : Kit("components/cursor-" + (cpuSeat ? "cpu" : "p" + (s + 1)) + ".png");
                if (cur != null) HTex(new Rect(r.xMax - 78 - (tx - r.x), r.yMax - 82, 64, 64), cur, Color.white, ScaleMode.ScaleToFit);
                tx += 62;
            }
        }

        // One hex tile (the asset pack): portrait only, never a name (that's on the nameplate under the podium). Layers:
        // the fighter's roster_tile art (a fighter without pack art: the plain hex with their kit portrait), then the state
        // frame - confirmed (ready), P1 gold / P2 cyan (picked or focused; both players on one tile: both frames), the
        // mouse's cyan hover - with the cyan pulse on a focused tile, and each player's badge above it, side by side.
        // An empty slot: the locked frame and a lock.
        void DrawHexTile(int i)
        {
            var r = TileRect(i);
            string id = pick.slots[i];
            var e = Event.current;
            if (id == null)
            {
                HTex(r, Bc("Fighter_Select/Hex_Frames/hex_locked.png"), A(Color.white, 0.85f), ScaleMode.ScaleToFit);
                HTex(new Rect(r.center.x - 22, r.center.y - 22, 44, 44), Bc("Icons/lock.png"), A(HMuted, 0.9f), ScaleMode.ScaleToFit);
                return;
            }
            bool hover = false;
            if (e.type == EventType.Repaint && hubMouse && r.Contains(e.mousePosition))
            {
                pickHover = i;
                hover = true;
                var s = pick.seats[pick.Active(0)];
                if (!s.ready && s.focus != i) { s.focus = i; HubSfx("pick_move", 0.55f); }
            }
            bool[] focusBy = new bool[4], pickBy = new bool[4], readyBy = new bool[4];
            for (int s = 0; s < pick.Count; s++)
            {
                var seat = pick.seats[s];
                bool driven = s == 0 || !seat.cpu || pick.Active(0) == s;
                focusBy[s] = driven && seat.focus == i && !seat.ready;
                pickBy[s] = seat.pick == id;
                readyBy[s] = pickBy[s] && seat.ready;
            }
            bool focused = System.Array.IndexOf(focusBy, true) >= 0;
            float press = Mathf.Clamp01(1 - (Time.unscaledTime - pickPressAt[i]) / 0.21f);
            float sq = press <= 0 || LCalm ? 1 : press > 0.62f ? Mathf.Lerp(1, 0.95f, (1 - press) / 0.38f) : Mathf.Lerp(0.95f, 1, 1 - press / 0.62f);
            float grow = focused && !LCalm ? 1.04f : 1;
            ScaledAbout(r.center, grow * sq, () =>
            {
                var art = BcPortrait(id, "roster_tile.png");
                if (art != null) HTex(r, art, Color.white, ScaleMode.ScaleToFit);
                else
                {
                    HTex(r, Bc("Fighter_Select/Hex_Frames/hex_default.png"), Color.white, ScaleMode.ScaleToFit);
                    var pic = HubPortrait(id);
                    if (pic != null) HTex(new Rect(r.x + r.width * 0.2f, r.y + r.height * 0.12f, r.width * 0.6f, r.height * 0.76f), pic, Color.white, ScaleMode.ScaleToFit);
                }
                if (PickMany)
                {
                    // three or four players: each one's own colour, one frame outside another when they share a tile
                    int ring = 0;
                    for (int s = 0; s < pick.Count; s++)
                        if (focusBy[s] || pickBy[s])
                        {
                            var fr = Bc("Fighter_Select/Seats/hex_" + (s + 1) + ".png");
                            ScaledAbout(r.center, 1 + 0.07f * ring++, () => HTex(r, fr, Color.white, ScaleMode.ScaleToFit));
                        }
                    if (ring == 0) HTex(r, Bc("Fighter_Select/Hex_Frames/" + (hover ? "hex_focused" : "hex_default") + ".png"), Color.white, ScaleMode.ScaleToFit);
                    if (focused && !LCalm) BcSheet("Effects/Sheets/cyan_hex_focus_pulse.png", r, Time.unscaledTime, A(Color.white, 0.6f));
                    return;
                }
                bool p1 = focusBy[0] || pickBy[0], p2 = focusBy[1] || pickBy[1];
                string frame = readyBy[0] || readyBy[1] ? "hex_confirmed" : p1 ? "hex_player1" : p2 ? "hex_player2" : hover ? "hex_focused" : "hex_default";
                HTex(r, Bc("Fighter_Select/Hex_Frames/" + frame + ".png"), Color.white, ScaleMode.ScaleToFit);
                if (p1 && p2 && !(readyBy[0] || readyBy[1])) // both on one tile: P2's frame just outside P1's
                    ScaledAbout(r.center, 1.07f, () => HTex(r, Bc("Fighter_Select/Hex_Frames/hex_player2.png"), Color.white, ScaleMode.ScaleToFit));
                if (focused && !LCalm) BcSheet("Effects/Sheets/cyan_hex_focus_pulse.png", r, Time.unscaledTime, A(Color.white, 0.6f));
            });
            // the players' badges above the tile (P1 / P2 / CPU), one beside the other when both are here
            int n = 0;
            for (int s = 0; s < pick.Count; s++) if (focusBy[s] || pickBy[s]) n++;
            int k = 0;
            for (int s = 0; s < pick.Count; s++)
            {
                if (!(focusBy[s] || pickBy[s])) continue;
                if (PickMany)
                {
                    const float w = 50, h = w * 115f / 144f;
                    var br = new Rect(r.center.x - w / 2 + (k++ - (n - 1) / 2f) * Mathf.Min(48, 144f / n), r.y - h + 12 + (LCalm || pickBy[s] ? 0 : 3 * Mathf.Sin(Time.unscaledTime * 6 + s)), w, h);
                    HTex(br, Bc("Fighter_Select/Seats/badge_" + (s + 1) + ".png"), Color.white, ScaleMode.ScaleToFit);
                    HText(new Rect(br.x, br.y, w, h * 0.72f), "P" + (s + 1), 22, SeatColor(s), TextAnchor.MiddleCenter, false);
                    continue;
                }
                bool cpuSeat = s == 1 && pick.seats[1].cpu;
                var cur = Bc("Fighter_Select/Cursors/cursor_" + (cpuSeat ? "cpu" : "p" + (s + 1)) + ".png");
                float bw = 62, bh = bw * 115f / 144f, bx = r.center.x - bw / 2 + (n > 1 ? (k == 0 ? -34 : 34) : 0);
                float bob = LCalm || pickBy[s] ? 0 : 3 * Mathf.Sin(Time.unscaledTime * 6 + s);
                HTex(new Rect(bx, r.y - bh + 10 + bob, bw, bh), cur, Color.white, ScaleMode.ScaleToFit);
                k++;
            }
        }

        // The nameplate under a podium (the pack's nameplate_p1 / p2 / cpu): the seat's tag in its colour band, the
        // fighter's name beside it, sliding and fading in whenever the fighter shown changes.
        readonly string[] plateId = new string[2];
        readonly float[] plateAt = { -10, -10 };

        void BcNameplate(int seat, Rect r, string id, bool cpu)
        {
            if (id != plateId[seat]) { plateId[seat] = id; plateAt[seat] = Time.unscaledTime; }
            if (id == null) return;
            float k = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - plateAt[seat]) / 0.22f));
            var rr = new Rect(r.x + 40 * (1 - k), r.y, r.width, r.height);
            var c0 = GUI.color;
            GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * k);
            HTex(rr, Bc("Panels/nameplate_" + (cpu ? "cpu" : seat == 0 ? "p1" : "p2") + ".png"), Color.white, ScaleMode.StretchToFill);
            float band = rr.width * 0.2f;
            HText(new Rect(rr.x + 6, rr.y, band, rr.height), cpu ? "CPU" : "P" + (seat + 1), Mathf.RoundToInt(rr.height * 0.5f), cpu ? LWhite : LNavy, TextAnchor.MiddleCenter, false);
            HText(new Rect(rr.x + band + 10, rr.y, rr.width - band - 30, rr.height), FighterName(id).ToUpperInvariant(), Mathf.RoundToInt(rr.height * 0.62f), LWhite, TextAnchor.MiddleCenter);
            GUI.color = c0;
        }

        // A player's panel (the kit's player-panel-p1 / p2): P1 / P2 (or CPU), their fighter and SELECTING / LOCKED IN / READY.
        // The stage card once everyone's ready: the stage's picture (cropped to fill, sliding in as it changes) between
        // LEFT / RIGHT arrows (clickable), its name under it, then its form and A to fight; every line is sized down until
        // it fits inside the card.
        string stageCardFor;
        float stageCardAt, stageCardDir;
        void DrawStageCard(Rect r)
        {
            var st = QuickStages(pickTraining);
            string id = st.Count > 0 ? st[pickStage % st.Count] : null;
            if (id != stageCardFor) { stageCardDir = stageCardFor == null ? 0 : Mathf.Sign(st.IndexOf(id) - st.IndexOf(stageCardFor) == 0 ? 1 : st.IndexOf(id) - st.IndexOf(stageCardFor)); stageCardFor = id; stageCardAt = Time.unscaledTime; }
            float k = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - stageCardAt) / 0.2f));
            // the card: a drop shadow, navy, a gold edge with a thin cyan line inside it
            HTex(new Rect(r.x + 8, r.y + 10, r.width, r.height), Tex(Color.white), new Color(0, 0, 0, 0.4f));
            HTex(r, Tex(Color.white), A(LNavy, 0.94f));
            Border(r, LAmber, 3);
            Border(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), A(LCyan, 0.45f), 1);
            float pad = 18;
            // the heading: STAGE, and where this one is in the list
            var head = new Rect(r.x + pad, r.y + 10, r.width - pad * 2, 40);
            HText(head, "SELECT STAGE", HFit("SELECT STAGE", 28, head.width * 0.6f), LAmber, TextAnchor.MiddleLeft);
            if (st.Count > 0) HBody(head, (pickStage % st.Count + 1) + " / " + st.Count, 24, LCyan, TextAnchor.MiddleRight);
            // the picture
            var pic = new Rect(r.x + pad, head.yMax + 4, r.width - pad * 2, r.height - (head.yMax + 4 - r.y) - 112);
            HTex(pic, Tex(Color.white), new Color(0.05f, 0.07f, 0.14f));
            var tex = id == null || id == "random" ? null : TryStagePreview(id) ?? TryStageThumb(id);
            if (tex != null && Event.current.type == EventType.Repaint)
            {
                float ta = tex.width / (float)tex.height, pa = pic.width / pic.height;
                var uv = ta > pa ? new Rect((1 - pa / ta) / 2, 0, pa / ta, 1) : new Rect(0, (1 - ta / pa) / 2, 1, ta / pa);
                var c0 = GUI.color;
                GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * k);
                GUI.BeginClip(pic);
                GUI.DrawTextureWithTexCoords(new Rect(stageCardDir * (1 - k) * 60, 0, pic.width, pic.height), tex, uv);
                GUI.EndClip();
                GUI.color = c0;
            }
            else if (id == "random") HText(pic, "?", 120, LWhite);
            else if (id != null) HBody(pic, "NO PICTURE YET", 26, HMuted);
            Border(pic, A(LCyan, 0.7f), 2);
            // the arrows over the picture's edges, on dark discs (a click steps the stage too)
            for (int side = -1; side <= 1; side += 2)
            {
                var ar = new Rect(side < 0 ? pic.x + 10 : pic.xMax - 62, pic.center.y - 26, 52, 52);
                HTex(ar, Tex(Color.white), new Color(0, 0.02f, 0.08f, 0.55f));
                HTex(new Rect(ar.x + 8, ar.y + 8, 36, 36), BcOn ? Bc(side < 0 ? "Focus/arrow_left.png" : "Focus/arrow_right.png") : KitIcon(side < 0 ? "arrow-left" : "arrow-right", true), Color.white, ScaleMode.ScaleToFit);
                var ev = Event.current;
                if (st.Count > 0 && ev.type == EventType.MouseDown && ev.button == 0 && ar.Contains(ev.mousePosition))
                {
                    pickStage = (pickStage + side + st.Count) % st.Count;
                    HubSfx("pick_move", 0.5f);
                    ev.Use();
                }
            }
            // the name, as big as fits
            string nm = id != null ? StageName(id).ToUpperInvariant() : "NO STAGES";
            var nameR = new Rect(r.x + pad, pic.yMax + 6, r.width - pad * 2, 56);
            HText(nameR, nm, HFit(nm, 50, nameR.width - 10), LWhite);
            // the form (UP / DOWN) and A to fight, each in its own half
            var foot = new Rect(r.x + pad, nameR.yMax + 2, r.width - pad * 2, 40);
            HTex(new Rect(foot.x, foot.y - 2, foot.width, 2), Tex(Color.white), A(LCyan, 0.35f));
            string form = (game.stageFlat ? "FLAT" : "BATTLEFIELD") + "  (UP / DOWN)";
            var lh = new Rect(foot.x + 4, foot.y, foot.width * 0.6f - 8, foot.height);
            var rh = new Rect(foot.x + foot.width * 0.6f, foot.y, foot.width * 0.4f - 4, foot.height);
            HBody(lh, form, HFit(form, 24, lh.width, 14, true), LCyan, TextAnchor.MiddleLeft);
            HText(rh, "A  FIGHT!", HFit("A  FIGHT!", 30, rh.width), LAmber, TextAnchor.MiddleRight);
        }

        void Border(Rect r, Color c, float t)
        {
            HTex(new Rect(r.x, r.y, r.width, t), Tex(Color.white), c);
            HTex(new Rect(r.x, r.yMax - t, r.width, t), Tex(Color.white), c);
            HTex(new Rect(r.x, r.y, t, r.height), Tex(Color.white), c);
            HTex(new Rect(r.xMax - t, r.y, t, r.height), Tex(Color.white), c);
        }

        // The biggest size up to `max` at which `s` fits in `width` (headline type, or body type).
        int HFit(string s, int max, float width, int min = 16, bool body = false)
        {
            int z = max;
            while (z > min && HFont(z, TextAnchor.MiddleCenter, body).CalcSize(new GUIContent(s)).x > width) z -= 2;
            return z;
        }

        void DrawPickPanel(int s, Rect r)
        {
            var seat = pick.seats[s];
            KitDraw(r, "player-panel-p" + (s + 1));
            bool cpu = seat.cpu, many = PickMany;
            float u = r.width / 768f;
            var block = new Rect(r.x + 30 * u, r.y, 120 * u, r.height);
            if (many && cpu)
            {
                HText(new Rect(block.x, block.y + 22, block.width, 56), "P" + (s + 1), 44, Color.white);
                HText(new Rect(block.x - 6, block.y + 72, block.width, 40), "CPU", 30, Color.white);
            }
            else HText(block, cpu ? "CPU" : "P" + (s + 1), cpu || many ? 46 : 58, Color.white);
            string shown = PickShown(s);
            HText(new Rect(r.x + 180 * u, r.y + 6, r.width - 220 * u, 80), shown != null ? FighterName(shown).ToUpperInvariant() : "-", 70, Color.white, TextAnchor.MiddleLeft);
            string status; Color sc;
            if (seat.ready) { status = "READY"; sc = HReady; }
            else if (seat.pick != null) { status = "LOCKED IN"; sc = SeatColor(s); }
            else if (cpu && pick.Active(0) != s) { status = "WAITING"; sc = HMuted; }
            else { status = "SELECTING"; sc = HCyan; }
            var chip = new Rect(r.x + 180 * u, r.y + 84, many ? 160 : 300, 42);
            if (seat.ready) KitDraw(chip, "ready-chip");
            else Leaning(chip.center.y, 0.33f, () => HTex(chip, Tex(Color.white), sc));
            HText(chip, status, many ? 28 : 34, Color.white, TextAnchor.MiddleCenter, false);
            // the colour (a fighter with palette skins): its stock head and name beside the chip; LB / RB changes it until READY
            if (shown != null && PickSkins(shown) is View.ModelProfile prof)
            {
                int alt = PickAlt(s);
                string pal = alt == 0 ? prof.skinDefault : prof.skins[alt - 1].name;
                var head = Kit("icons/stock-" + KitId(shown) + "-" + pal.ToLowerInvariant() + ".png");
                var cr = new Rect(chip.xMax + 12, chip.y - 4, r.xMax - chip.xMax - 16, 50);
                if (head != null) HTex(new Rect(cr.x, cr.y, 50, 50), head, Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(cr.x + 54, cr.y, cr.width - 54, cr.height), pal.ToUpperInvariant(), HFit(pal.ToUpperInvariant(), 26, cr.width - 74), Color.white, TextAnchor.MiddleLeft, false);
                if (!seat.ready && !(cpu && pick.Active(0) != s))
                    HBody(new Rect(r.x, r.yMax + 2, r.width, 30), "LB / RB  (Q / E):  COLOUR" + (cpu && !pickTraining ? "     LT / RT  (1 - 9):  LEVEL" : ""), many && cpu ? 18 : 22, HSilver);
            }
            if (cpu && !many)
            {
                bool pads = UsePadGlyphs;
                string join = hands[0] != null && hands[0].pad != null ? (Controllers.Pads().Count > 1 ? "PLAYER 2: PRESS A (OR ENTER) TO JOIN" : "PLAYER 2: PRESS ENTER TO JOIN")
                                                                       : pads ? "PLAYER 2: PRESS A TO JOIN" : "";
                if (join.Length > 0) HBody(new Rect(r.x, r.y - 98, r.width, 36), join, 26, HSilver);
            }
        }
    }
}
