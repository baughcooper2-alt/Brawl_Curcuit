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
        readonly int[] pickSkin = new int[2]; // each seat's colour (LB / RB, Q / E): 0 its own look, n its model's skin n

        class PickHand
        {
            public InputDevice pad;   // null: the keyboard
            public Vector2Int held;
            public float next;
        }
        readonly PickHand[] hands = new PickHand[2];

        // Grid geometry: the spec's (character-select-spec.json, 1920 x 1080).
        const float GridX = 604, GridY = 240, Tile = 160, Gap = 24;

        static Rect TileRect(int i) => new Rect(GridX + (i % PickFlow.Cols) * (Tile + Gap), GridY + (i / PickFlow.Cols) * (Tile + Gap), Tile, Tile);

        void OpenPick(bool training, Screen back)
        {
            var roster = HubRoster();
            if (roster.Count == 0) { game.Toast("No fighters loaded"); return; }
            pickTraining = training;
            pickBack = back;
            if (pick == null || !SameRoster(pick, roster)) pick = new PickFlow(roster);
            else pick.Reset();
            pick.Drop(1);
            // player 1: whoever pressed A to get here (the keyboard, or that controller)
            var pads = Controllers.Pads();
            hands[0] = new PickHand { pad = !hubLastKeys && hubLastPad != null && pads.Contains(hubLastPad) ? hubLastPad : null };
            hands[1] = null;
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
            // a second player joins: another controller, or the keyboard when P1 is on a controller
            if (hands[1] == null)
            {
                foreach (var d in Controllers.Pads())
                    if (d != hands[0].pad && Controllers.PollMenu(d).confirm) { JoinP2(new PickHand { pad = d }); break; }
                var kb = Keyboard.current;
                if (hands[1] == null && hands[0].pad != null && kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) JoinP2(new PickHand());
                if (hands[1] != null) return false;
            }
            if (TagClaimPad()) return false;
            for (int h = 0; h < 2; h++)
            {
                var hand = hands[h];
                if (hand == null) continue;
                var (dir, a, b) = HandInput(hand);
                if (dir != Vector2Int.zero || a || b) hubMouse = false;
                // the NAME menu: open, it takes the hand's input; Y / TAB opens it (a player, not the CPU)
                if (TagMenuOpen(h)) { TagStep(h, hand, dir, a, b); continue; }
                if (TagOpenPressed(hand) && !(h == 1 && pick.seats[1].cpu)) { OpenTagMenu(h); continue; }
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

        void JoinP2(PickHand h)
        {
            hands[1] = h;
            pick.Join(1);
            HubSfx("pick_select");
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
                    return false;
                }
                if (o == PickFlow.Out.Picked) { HubSfx("pick_select"); if (f >= 0) pickPressAt[f] = Time.unscaledTime; }
                else if (o == PickFlow.Out.Readied) { HubSfx("pick_ready"); if (f >= 0) pickPressAt[f] = Time.unscaledTime; }
            }
            if (b)
            {
                var o = pick.Back(seat);
                if (o == PickFlow.Out.Leave)
                {
                    if (human == 1) { pick.Drop(1); hands[1] = null; HubSfx("pick_back", 0.6f); }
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
            game.players.Add(new PlayerSetup { charId = pick.seats[0].pick, control = Control(hands[0]), team = 0, tag = PickTag(0), preset = PickTag(0), skin = PickAlt(0) });
            bool cpu = pick.seats[1].cpu;
            game.players.Add(new PlayerSetup { charId = pick.seats[1].pick, control = cpu ? "cpu" : Control(hands[1]), team = 1,
                                               cpuLevel = pickTraining ? 0 : 5, tag = cpu ? "" : PickTag(1), preset = cpu ? "" : PickTag(1), skin = PickAlt(1) });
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
            var prof = PickSkins(PickShown(seat));
            return prof == null ? 0 : pickSkin[seat] % (prof.skins.Count + 1);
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
            pickSkin[seat] = (pickSkin[seat] % kinds + dir + kinds) % kinds;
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

            // the pedestals: each player's fighter in 3D (the spec's preview areas)
            HubPedestal(0, PickShown(0), 1, new Rect(40, 180, 520, 600), 0, PickAlt(0));
            HubPedestal(1, PickShown(1), -1, new Rect(1360, 180, 520, 600), 1, PickAlt(1));

            for (int i = 0; i < PickFlow.Slots; i++) DrawPickTile(i);

            // the status strip: waiting, or everyone's ready (the stage, then A to fight)
            var strip = new Rect(700, 800, 520, 96);
            if (pick.AllReady)
            {
                var st = QuickStages(pickTraining);
                KitSlice(strip, "button-small-primary", 0.7f);
                HTex(new Rect(strip.x + 22, strip.center.y - 20, 40, 40), KitIcon("arrow-left", true), HNavy, ScaleMode.ScaleToFit);
                HTex(new Rect(strip.xMax - 62, strip.center.y - 20, 40, 40), KitIcon("arrow-right", true), HNavy, ScaleMode.ScaleToFit);
                HText(new Rect(strip.x + 60, strip.y, strip.width - 120, 56), st.Count > 0 ? StageName(st[pickStage % st.Count]).ToUpperInvariant() : "NO STAGES", 40, HNavy, TextAnchor.MiddleCenter, false);
                HText(new Rect(strip.x, strip.y + 46, strip.width, 46), (game.stageFlat ? "▲▼ FLAT" : "▲▼ BATTLEFIELD") + "      A: FIGHT!", 30, HNavy, TextAnchor.MiddleCenter, false);
            }
            else
            {
                KitSlice(strip, "button-small-disabled", 0.7f);
                string wait = pick.seats[0].ready && pick.seats[1].cpu ? "P1: PICK THE CPU'S FIGHTER" : "WAITING FOR PLAYERS";
                HText(strip, wait, 40, HSilver);
            }

            DrawPickPanel(0, new Rect(60, 814, 600, 138));
            DrawPickPanel(1, new Rect(1260, 814, 600, 138));
            for (int s = 0; s < 2; s++)
            {
                var pr = new Rect(s == 0 ? 60 : 1260, 814, 600, 138);
                DrawTagPlate(s, pr);
                DrawTagMenu(s, pr);
            }
            DrawFightBanner();
            DrawVs();

            // the mode chip
            var chip = new Rect(1560, 24, 320, 104);
            KitSlice(chip, "button-small-idle", 0.75f);
            HTex(new Rect(chip.x + 28, chip.y + 22, 60, 60), KitIcon(pick.seats[1].cpu ? "solo" : "teams"), Color.white, ScaleMode.ScaleToFit);
            HText(new Rect(chip.x + 104, chip.y, chip.width - 120, chip.height), pickTraining ? "TRAINING" : pick.seats[1].cpu ? "SOLO" : "VERSUS", 48, Color.white, TextAnchor.MiddleLeft);
        }

        // One tile, layered as the spec says: background, the portrait inside [36,36,440,360] of the 512 component, the state
        // frame, then the live name, P1 / P2 and READY labels. Blank slots: tile-empty alone.
        void DrawPickTile(int i)
        {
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
            bool[] focusBy = new bool[2], pickBy = new bool[2], readyBy = new bool[2];
            for (int s = 0; s < 2; s++)
            {
                var seat = pick.seats[s];
                bool driven = s == 0 || !seat.cpu || pick.Active(0) == 1;
                focusBy[s] = driven && seat.focus == i && !seat.ready;
                pickBy[s] = seat.pick == id;
                readyBy[s] = pickBy[s] && seat.ready;
            }
            bool picked = pickBy[0] || pickBy[1], focused = focusBy[0] || focusBy[1];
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
                    string who = pickBy[0] && pickBy[1] ? "P1 P2" : pickBy[0] ? "P1" : (pick.seats[1].cpu ? "CPU" : "P2");
                    HText(new Rect(r.x + 20 * u, r.y + 36 * u, 120 * u, 60 * u), who, Mathf.RoundToInt(40 * u), Color.white, TextAnchor.MiddleCenter, false);
                }
                if ((readyBy[0] || readyBy[1]) && press <= 0)
                    HText(new Rect(r.x + 300 * u, r.y + 340 * u, 170 * u, 56 * u), "READY", Mathf.RoundToInt(34 * u), Color.white, TextAnchor.MiddleCenter, false);
            });
            // who's focusing (the focus frame has no tab): their tag just above the tile, in their colour
            float tx = r.x;
            for (int s = 0; s < 2; s++)
            {
                if (!focusBy[s] || pickBy[s]) continue;
                var tag = new Rect(tx, r.y - 34, 56, 30);
                HTex(tag, Tex(Color.white), s == 0 ? HP1 : HP2);
                bool cpuSeat = s == 1 && pick.seats[1].cpu;
                HText(tag, cpuSeat ? "CPU" : "P" + (s + 1), 26, Color.white, TextAnchor.MiddleCenter, false);
                // the pack's pointer on the tile, in the seat's colour (cursor-p1 / -p2 / -cpu), one beside the other
                var cur = Kit("components/cursor-" + (cpuSeat ? "cpu" : "p" + (s + 1)) + ".png");
                if (cur != null) HTex(new Rect(r.xMax - 78 - (tx - r.x), r.yMax - 82, 64, 64), cur, Color.white, ScaleMode.ScaleToFit);
                tx += 62;
            }
        }

        // A player's panel (the kit's player-panel-p1 / p2): P1 / P2 (or CPU), their fighter and SELECTING / LOCKED IN / READY.
        void DrawPickPanel(int s, Rect r)
        {
            var seat = pick.seats[s];
            KitDraw(r, s == 0 ? "player-panel-p1" : "player-panel-p2");
            bool cpu = s == 1 && seat.cpu;
            float u = r.width / 768f;
            var block = new Rect(r.x + 30 * u, r.y, 120 * u, r.height);
            HText(block, cpu ? "CPU" : "P" + (s + 1), cpu ? 46 : 58, Color.white);
            string shown = PickShown(s);
            HText(new Rect(r.x + 180 * u, r.y + 6, r.width - 220 * u, 80), shown != null ? FighterName(shown).ToUpperInvariant() : "-", 70, Color.white, TextAnchor.MiddleLeft);
            string status; Color sc;
            if (seat.ready) { status = "READY"; sc = HReady; }
            else if (seat.pick != null) { status = "LOCKED IN"; sc = s == 0 ? HP1 : HP2; }
            else if (cpu && pick.Active(0) != 1) { status = "WAITING"; sc = HMuted; }
            else { status = "SELECTING"; sc = HCyan; }
            var chip = new Rect(r.x + 180 * u, r.y + 84, 300, 42);
            if (seat.ready) KitDraw(chip, "ready-chip");
            else Leaning(chip.center.y, 0.33f, () => HTex(chip, Tex(Color.white), sc));
            HText(chip, status, 34, Color.white, TextAnchor.MiddleCenter, false);
            // the colour (a fighter with palette skins): its stock head and name beside the chip; LB / RB changes it until READY
            if (shown != null && PickSkins(shown) is View.ModelProfile prof)
            {
                int alt = PickAlt(s);
                string pal = alt == 0 ? prof.skinDefault : prof.skins[alt - 1].name;
                var head = Kit("icons/stock-" + KitId(shown) + "-" + pal.ToLowerInvariant() + ".png");
                var cr = new Rect(chip.xMax + 12, chip.y - 4, r.xMax - chip.xMax - 16, 50);
                if (head != null) HTex(new Rect(cr.x, cr.y, 50, 50), head, Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(cr.x + 54, cr.y, cr.width - 54, cr.height), pal.ToUpperInvariant(), 26, Color.white, TextAnchor.MiddleLeft, false);
                if (!seat.ready && !(cpu && pick.Active(0) != 1))
                    HBody(new Rect(r.x, r.yMax + 2, r.width, 30), "LB / RB  (Q / E):  COLOUR", 22, HSilver);
            }
            if (cpu)
            {
                bool pads = Controllers.Pads().Count > 0;
                string join = hands[0] != null && hands[0].pad != null ? (Controllers.Pads().Count > 1 ? "PLAYER 2: PRESS A (OR ENTER) TO JOIN" : "PLAYER 2: PRESS ENTER TO JOIN")
                                                                       : pads ? "PLAYER 2: PRESS A TO JOIN" : "";
                if (join.Length > 0) HBody(new Rect(r.x, r.y - 40, r.width, 36), join, 26, HSilver);
            }
        }
    }
}
