// =============================================================================
// GameUI.HubSelect.cs - CHARACTER SELECT, what it does: the seats, the hands on them, picking, readying, levels, colours and
// the stage. Its roster, cards and fighters are drawn by GameUI.PickLook.cs. The roster is a grid of 4 x 3 places; blank
// ones never take the focus.
//
//   Seats (Sim/UI/FocusNav.cs PickFlow): P1 is the first controller (the keyboard if there's none; the mouse drives P1
//   too). P2 is a CPU until a second player presses A: a second controller, or the keyboard when P1 is on a controller.
//   A picks the focused fighter, A again is READY; B unreadies, then unpicks, then (nothing picked) goes back. Once P1 is
//   ready against a CPU, P1 picks the CPU's fighter (one A). Both players may pick the same fighter.
//   ADD PLAYER (+ / START, the + key, or a click): a third and a fourth seat, CPUs until someone joins; a controller that
//   presses A with every seat taken by a player adds its own. - / SELECT (the - key, or a CPU's REMOVE) takes the last CPU
//   away. With three or four the roster is smaller, the fighters stand in a row and each has a panel along the bottom.
//   With everyone ready the strip under the grid turns gold: LEFT / RIGHT pick the stage, RB / R opens the RULES, A fights.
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
        bool pickFightClick; // the stage card's FIGHT was clicked: P1's A
        readonly float[] pickPressAt = new float[PickFlow.Slots];
        readonly int[] pickSkin = { -1, -1, -1, -1 }; // each seat's colour (LB / RB, Q / E): -1 the fighter's applied one (CUSTOMIZE), 0 its own look, n its model's skin n

        class PickHand
        {
            public InputDevice pad;   // null: the keyboard
            public Vector2Int held;
            public float next;
        }
        readonly PickHand[] hands = new PickHand[PickFlow.MaxSeats]; // whose hand is on each seat (null: a CPU)

        // Solo (P2 a CPU): the roster on the left, P1's fighter large on the right; versus: the roster between two equal pedestals.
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

        void OpenPick(bool training, Screen back)
        {
            var roster = HubRoster();
            if (roster.Count == 0) { game.Toast("No fighters loaded"); return; }
            pickTraining = training;
            pickRules = pickRulesClick = false;
            pickBack = back;
            if (pick == null || !SameRoster(pick, roster)) pick = new PickFlow(roster);
            while (pick.Count > 2) pick.Remove(pick.Count - 1);
            pickPartner = 0;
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
            bool clicked = pickRulesClick;
            pickRulesClick = false;
            if (clicked && pick.AllReady && !pickTraining) { OpenPickRules(); return false; }
            if (TagClaimPad()) return false;
            if (PickSeatsPressed()) return false;
            if (PickTeamsPressed()) return false;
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
                if (pick.AllReady && !pickTraining && RulesPressed(hand)) { OpenPickRules(); return false; }
                int cycle = SkinCyclePressed(hand);
                if (cycle != 0) { CycleSkin(pick.Active(h), cycle); continue; }
                if (h == 0)
                {
                    var mouse = Mouse.current;
                    if (pickFightClick) a = true;
                    pickFightClick = false;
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
                // UP / DOWN: the stage's layout (Sim StageLayouts)
                game.stageLayout = StageLayouts.Next(LayoutStage, game.stageLayout, dir.y > 0 ? 1 : -1);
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
                    game.ReadAhead(); // (the match's models, while this plays)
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
                    if (f >= 0 && BcOn) BcBurst("Effects/Sheets/ring_pulse.png", TileRect(f).center, TileRect(f).height * 1.5f);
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
                game.players.Add(new PlayerSetup { charId = pick.seats[s].pick, control = cpu ? "cpu" : Control(hands[s]), team = PickTeam(s),
                                                   cpuLevel = pickTraining ? 0 : PickLevels[s], tag = cpu ? "" : PickTag(s), preset = cpu ? "" : PickTag(s), skin = PickAlt(s) });
            }
            game.stageId = st[pickStage % st.Count];
            game.stageBf = false;
            game.teamBattle = PickTeams;
            game.run = null;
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
            cur %= kinds;
            for (int k = 0; k < kinds; k++) { cur = (cur + dir + kinds) % kinds; if (LookOpen(PickShown(seat), cur)) break; } // (past the ones not earned yet)
            pickSkin[seat] = cur;
            HubSfx("pick_move", 0.55f);
        }

        // ---------------------------------------------------------------- drawing

        string PickShown(int seat)
        {
            var s = pick.seats[seat];
            return s.pick ?? (s.focus >= 0 && s.focus < PickFlow.Slots ? pick.slots[s.focus] : null);
        }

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
            HText(head, "STAGE", 34, LAmber, TextAnchor.MiddleLeft);
            if (st.Count > 0) HBody(head, (pickStage % st.Count + 1) + " / " + st.Count, 24, LCyan, TextAnchor.MiddleRight);
            // the picture
            var pic = new Rect(r.x + pad, head.yMax + 4, r.width - pad * 2, r.height - (head.yMax + 4 - r.y) - (pickTraining ? 122 : 176));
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
            // its form (UP / DOWN, or a click) and FIGHT, the one gold thing here
            var foot = new Rect(r.x + pad + 8, nameR.yMax, r.width - pad * 2 - 16, 48);
            var ev2 = Event.current;
            // the rules this match plays by (RB / R, or a click, to change them); training has none to win by
            var rulesR = new Rect(foot.x, foot.y, foot.width, 46);
            if (!pickTraining)
            {
                foot.y += 54;
                bool overRules = hubMouse && !pickRules && rulesR.Contains(ev2.mousePosition);
                Slant(Grow(rulesR, 2), CardLean, overRules ? LAmber : A(LCyan, 0.6f));
                Slant(rulesR, CardLean, Hex("#0E2C54"));
                HText(new Rect(rulesR.x + 22, rulesR.y, 44, rulesR.height), hands[0]?.pad != null ? "RB" : "R", 32, LAmber);
                HText(new Rect(rulesR.x + 76, rulesR.y, 110, rulesR.height), "RULES", 32, Color.white, TextAnchor.MiddleLeft);
                FitText(new Rect(rulesR.x + 180, rulesR.y, rulesR.width - 206, rulesR.height), RulePresets.Current.Summary, 32, LCyan, TextAnchor.MiddleRight);
            }
            var form = new Rect(foot.x, foot.y, foot.width * 0.56f, foot.height);
            bool overForm = hubMouse && form.Contains(ev2.mousePosition);
            Slant(Grow(form, 2), CardLean, overForm ? LAmber : A(LCyan, 0.6f));
            Slant(form, CardLean, Hex("#0E2C54"));
            LayoutMark(new Rect(form.x + 16, form.y + 8, 56, form.height - 16), StageLayouts.Played(id, game.stageLayout), LCyan);
            FitText(new Rect(form.x + 82, form.y, form.width - 98, form.height), StageLayouts.Name(StageLayouts.Played(id, game.stageLayout)), 32, Color.white, TextAnchor.MiddleLeft);
            var fight = new Rect(foot.x + foot.width * 0.6f, foot.y, foot.width * 0.4f, foot.height);
            bool overFight = hubMouse && fight.Contains(ev2.mousePosition);
            float beat = LCalm ? 1 : 1 + 0.025f * Mathf.Sin(Time.unscaledTime * 5);
            ScaledAbout(fight.center, beat, () =>
            {
                Slant(Grow(fight, overFight ? 4 : 2), CardLean, Color.white);
                Slant(fight, CardLean, LAmber);
                FitText(new Rect(fight.x + 18, fight.y, fight.width - 36, fight.height), ConfirmKey(hands[0]) + ": FIGHT!", 38, TileInk, TextAnchor.MiddleCenter, false);
            });
            if (ev2.type != EventType.MouseDown || ev2.button != 0) return;
            if (!pickTraining && rulesR.Contains(ev2.mousePosition)) { pickRulesClick = true; ev2.Use(); }
            else if (fight.Contains(ev2.mousePosition)) { pickFightClick = true; ev2.Use(); }
            else if (form.Contains(ev2.mousePosition)) { game.stageLayout = StageLayouts.Next(LayoutStage, game.stageLayout, 1); game.SaveSetup(); HubSfx("pick_move", 0.5f); ev2.Use(); }
        }

        // The stage whose layout is being picked (none under the cursor: whichever; the layouts run in the same order for all).
        string LayoutStage { get { var st = QuickStages(pickTraining); return st.Count > 0 ? st[Mathf.Clamp(pickStage, 0, st.Count - 1)] : game.stageId; } }

        // A layout drawn small: its deck and platforms where they are, the ones that move with a tick each way they go.
        readonly Dictionary<string, StageDef> layoutMarks = new Dictionary<string, StageDef>();
        void LayoutMark(Rect r, string layout, Color c)
        {
            if (!layoutMarks.TryGetValue(layout, out var st)) layoutMarks[layout] = st = StageLayouts.Apply(GameData.Stage("arena_v2"), layout);
            float k = r.width / 210f, x0 = r.center.x, y0 = r.yMax - 4;
            void Bar(Surface s, float t, Color col, float dx, float dy) => HTex(new Rect(x0 + ((float)s.x1 + dx) * k, y0 - ((float)s.y + dy) * k * 0.95f, (float)(s.x2 - s.x1) * k, t), Tex(Color.white), col);
            foreach (var s in st.surfaces) if (s.solid) Bar(s, 4, c, 0, 0);
            for (int i = 0; i < st.platforms.Count; i++)
            {
                var l = st.lifts?.Find(q => q.platform == i);
                float at = l == null ? 0 : LCalm ? 0 : (float)l.At((int)(Time.unscaledTime * 180));
                if (l != null) Bar(st.platforms[i], 3, A(c, 0.35f), (float)l.dx, (float)l.dy);
                Bar(st.platforms[i], 3, Color.white, l == null ? 0 : (float)l.dx * at, l == null ? 0 : (float)l.dy * at);
            }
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
    }
}
