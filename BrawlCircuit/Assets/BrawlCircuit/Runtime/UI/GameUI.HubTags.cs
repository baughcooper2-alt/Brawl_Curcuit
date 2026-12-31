// =============================================================================
// GameUI.HubTags.cs - the NAME plate on each player's panel of the fighter select, and its menu (NameTags.cs).
//   Y (X on a PlayStation pad, the Jump button) or TAB (the keyboard) or a click on the plate opens it: NO NAME, the
//   saved names, + NEW NAME. UP / DOWN choose, A wears it, B closes, SELECT / DELETE removes a saved name.
//   + NEW NAME opens the on-screen keyboard: the stick moves over the keys, A types one (DEL, SPACE, DONE on the last
//   row), START or DONE saves, B rubs out a letter and, with none left, closes. On the keyboard, type the name, ENTER
//   saves, BACKSPACE rubs out, ESC closes.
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
        sealed class TagMenu
        {
            public bool open, typing;
            public int idx;      // the list's focus: 0 NO NAME, 1.. the names, last + NEW NAME
            public int key;      // the on-screen keyboard's focus (KeyRows)
            public string text = "";
            public int max = NameTags.MaxLen; // letters at most
            public bool colon;   // an address: "!" is ":"
        }

        readonly TagMenu[] tagMenus = { new TagMenu(), new TagMenu(), new TagMenu(), new TagMenu() };
        string[] pickTags; // the name each seat wears ("" none)

        // the on-screen keyboard: four rows of ten letters, then DEL / SPACE / DONE
        const int KeyCols = 10;
        static readonly string[] KeyActions = { "DEL", "SPACE", "DONE" };
        static int KeyCount => NameTags.Keys.Length + KeyActions.Length;

        string PickTag(int seat)
        {
            if (pickTags == null) pickTags = new[] { NameTags.Seat(0), NameTags.Seat(1), NameTags.Seat(2), NameTags.Seat(3) };
            if (seat >= pickTags.Length) return "";
            if (pickTags[seat].Length > 0 && !NameTags.All.Contains(pickTags[seat])) pickTags[seat] = ""; // (deleted on the Controls screen)
            return pickTags[seat];
        }

        void SetPickTag(int seat, string tag)
        {
            PickTag(seat);
            pickTags[seat] = tag ?? "";
            NameTags.SetSeat(seat, pickTags[seat]);
        }

        bool TagMenuOpen(int seat) => tagMenus[seat].open;

        void OpenTagMenu(int seat)
        {
            var m = tagMenus[seat];
            m.open = true;
            m.typing = false;
            int at = NameTags.All.IndexOf(PickTag(seat));
            m.idx = at >= 0 ? at + 1 : 0;
            HubSfx("pick_select", 0.6f);
        }

        // The Y / TAB press that opens a hand's menu this frame.
        bool TagOpenPressed(PickHand h)
        {
            if (h.pad != null) return PadY(h.pad) || !PickMany && Controllers.PollMenu(h.pad).add; // (with three or four, X picks the teams)
            var kb = Keyboard.current;
            return kb != null && kb.tabKey.wasPressedThisFrame;
        }

        // Y (or X) on a controller as laid out, whatever its button map says
        bool PadY(InputDevice d) =>
            d is Gamepad g ? g.buttonNorth.wasPressedThisFrame || !PickMany && g.buttonWest.wasPressedThisFrame : Controllers.PollMenu(d).add;

        // P1 on the keyboard (they got here with the mouse or keys) and a free controller presses Y: P1 takes that
        // controller and their NAME menu opens. True: it did.
        bool TagClaimPad()
        {
            if (hands[0] == null || hands[0].pad != null) return false;
            foreach (var d in Controllers.Pads())
            {
                if (HandOf(d) >= 0) continue;
                if (!PadY(d)) continue;
                hands[0].pad = d;
                hubLastPad = d;
                if (!TagMenuOpen(0)) OpenTagMenu(0);
                return true;
            }
            return false;
        }

        // One hand's input while its menu is open (the hand's own seat: a player names themself).
        void TagStep(int seat, PickHand h, Vector2Int dir, bool a, bool b)
        {
            var m = tagMenus[seat];
            var kb = Keyboard.current;
            bool keys = h.pad == null;
            var mi = h.pad != null ? Controllers.PollMenu(h.pad) : default;
            if (!m.typing)
            {
                int n = NameTags.All.Count + 2;
                if (dir.y != 0) { m.idx = (m.idx - dir.y + n) % n; HubSfx("pick_move", 0.5f); }
                bool del = keys ? kb != null && kb.deleteKey.wasPressedThisFrame : mi.remove;
                if (del && m.idx >= 1 && m.idx <= NameTags.All.Count)
                {
                    string gone = NameTags.All[m.idx - 1];
                    NameTags.Remove(gone);
                    for (int s = 0; s < PickFlow.MaxSeats; s++) if (PickTag(s) == gone) SetPickTag(s, "");
                    m.idx = Mathf.Min(m.idx, NameTags.All.Count + 1);
                    HubSfx("menu_back", 0.6f);
                }
                else if (a)
                {
                    if (m.idx == n - 1) { m.typing = true; m.text = ""; m.key = 0; HubSfx("pick_select", 0.6f); }
                    else
                    {
                        SetPickTag(seat, m.idx == 0 ? "" : NameTags.All[m.idx - 1]);
                        m.open = false;
                        HubSfx("pick_select");
                    }
                }
                else if (b || TagOpenPressed(h)) { m.open = false; HubSfx("menu_back", 0.6f); }
                return;
            }

            // typing a new name
            int done = TypeStep(m, keys, dir, a, b, mi.start);
            if (done < 0) { m.typing = false; HubSfx("menu_back", 0.6f); }
            if (done <= 0) return;
            string tag = NameTags.Add(m.text);
            if (tag == null) { HubSfx("menu_back", 0.6f); if (NameTags.Clean(m.text).Length == 0) m.typing = false; return; }
            SetPickTag(seat, tag);
            m.typing = m.open = false;
            HubSfx("pick_select");
        }

        // One frame of typing a name, on the keyboard (`keys`) or over the on-screen one. 1: save it, -1: given up, else 0.
        int TypeStep(TagMenu m, bool keys, Vector2Int dir, bool a, bool b, bool start)
        {
            var kb = Keyboard.current;
            bool save = false;
            if (keys)
            {
                if (kb == null) return 0;
                for (Key k = Key.A; k <= Key.Z; k++) if (kb[k].wasPressedThisFrame) TagType(m, (char)('A' + (k - Key.A)));
                for (int d = 0; d <= 9; d++)
                    if (kb[d == 0 ? Key.Digit0 : Key.Digit1 + (d - 1)].wasPressedThisFrame) TagType(m, (char)('0' + d));
                if (kb.spaceKey.wasPressedThisFrame) TagType(m, ' ');
                if (m.colon && kb.semicolonKey.wasPressedThisFrame) TagType(m, ':');
                if (kb.minusKey.wasPressedThisFrame) TagType(m, '-');
                if (kb.periodKey.wasPressedThisFrame) TagType(m, '.');
                if (kb.backspaceKey.wasPressedThisFrame && m.text.Length > 0) m.text = m.text.Substring(0, m.text.Length - 1);
                if (kb.escapeKey.wasPressedThisFrame) return -1;
                save = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            }
            else
            {
                if (dir != Vector2Int.zero) { m.key = KeyMove(m.key, dir); HubSfx("pick_move", 0.4f); }
                if (a)
                {
                    int letters = NameTags.Keys.Length;
                    if (m.key < letters) TagType(m, NameTags.Keys[m.key]);
                    else if (m.key == letters) { if (m.text.Length > 0) m.text = m.text.Substring(0, m.text.Length - 1); }
                    else if (m.key == letters + 1) TagType(m, ' ');
                    else save = true;
                }
                if (b)
                {
                    if (m.text.Length > 0) m.text = m.text.Substring(0, m.text.Length - 1);
                    else return -1;
                }
                save |= start;
            }
            return save ? 1 : 0;
        }

        static void TagType(TagMenu m, char c)
        {
            if (m.text.Length >= m.max) return;
            if (m.colon && c == '!') c = ':';
            if (c == ' ' && (m.text.Length == 0 || m.text[m.text.Length - 1] == ' ')) return; // (no leading or double spaces)
            m.text += c;
        }

        // The keyboard focus moved one key (rows wrap; the action row has three wide keys).
        static int KeyMove(int key, Vector2Int dir)
        {
            int letters = NameTags.Keys.Length, rows = (letters + KeyCols - 1) / KeyCols;
            int row = key < letters ? key / KeyCols : rows, col = key < letters ? key % KeyCols : (key - letters) * KeyCols / KeyActions.Length + 1;
            if (dir.x != 0)
            {
                if (row == rows) return letters + (key - letters + dir.x + KeyActions.Length) % KeyActions.Length;
                int width = Mathf.Min(KeyCols, letters - row * KeyCols);
                return row * KeyCols + (col + dir.x + width) % width;
            }
            row = (row - dir.y + rows + 1) % (rows + 1);
            if (row == rows) return letters + Mathf.Clamp(col * KeyActions.Length / KeyCols, 0, KeyActions.Length - 1);
            return Mathf.Min(row * KeyCols + Mathf.Min(col, KeyCols - 1), letters - 1);
        }

        // The NAME plate above a player's panel: their name (or + NAME) and the button that opens the menu.
        void DrawTagPlate(int seat, Rect r)
        {
            var hand = hands[seat];
            if (hand == null || pick.seats[seat].cpu) return;
            bool lit = tagMenus[seat].open || seat == 0 && hubMouse && !pickRules && r.Contains(Event.current.mousePosition);
            string tag = PickTag(seat);
            CustPlate(r, PickOver("tag" + seat, lit), CardLean);
            var g = hand.pad != null ? TagKey(hand.pad).tex : null;
            var key = new Rect(r.x + 22, r.center.y - 17, 34, 34);
            if (g != null) HTex(key, g, Color.white, ScaleMode.ScaleToFit);
            else HText(new Rect(r.x + 18, r.y, 60, r.height), "TAB", 26, MGold, TextAnchor.MiddleCenter, false);
            float tx = g != null ? key.xMax + 12 : r.x + 90;
            FitText(new Rect(tx, r.y, r.xMax - tx - 20, r.height), tag.Length > 0 ? tag : "+ NAME", 34, tag.Length > 0 ? Color.white : HSilver, TextAnchor.MiddleLeft, false);
            var e = Event.current;
            if (seat == 0 && e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition) && !tagMenus[0].open)
            {
                OpenTagMenu(0);
                e.Use();
            }
        }

        // The open menu over a player's pedestal: the list of names, or the keyboard.
        void DrawTagMenu(int seat, Rect panel)
        {
            var m = tagMenus[seat];
            if (!m.open) return;
            float bw = Mathf.Clamp(panel.width, 372, 500), side = panel.width < 480 ? 14 : 30; // (four players' boxes stand side by side)
            var box = new Rect(Mathf.Clamp(panel.center.x - bw / 2, 20, HW - 20 - bw), panel.y - 540, bw, 456);
            Shadow(box, 0, 0.6f);
            Slab(box, 0, NavyLook(0.97f));
            GoldFrame(box, 0, 0);
            bool pad = hands[seat]?.pad != null;
            if (!m.typing)
            {
                HText(new Rect(box.x, box.y + 10, box.width, 50), "P" + (seat + 1) + " NAME", 42, Color.white, TextAnchor.MiddleCenter);
                var items = new List<string> { "NO NAME" };
                items.AddRange(NameTags.All);
                items.Add("+ NEW NAME");
                const int shown = 6;
                int first = Mathf.Clamp(m.idx - shown / 2, 0, Mathf.Max(0, items.Count - shown));
                for (int i = first; i < Mathf.Min(items.Count, first + shown); i++)
                {
                    var row = new Rect(box.x + side + 8, box.y + 70 + (i - first) * 54, box.width - side * 2 - 16, 46);
                    bool on = i == m.idx;
                    if (on) Slab(row, 0.2f, GoldLook(GoldPulse, 0.7f)); else CustPlate(row, 0, 0.2f);
                    bool worn = i > 0 && i < items.Count - 1 && items[i] == PickTag(seat) || i == 0 && PickTag(seat).Length == 0;
                    HText(row, items[i] + (worn ? "  ✓" : ""), 30, on ? TileInk : Color.white, TextAnchor.MiddleCenter, false);
                }
                var foot = new Rect(box.x, box.yMax - 44, box.width, 36);
                if (pad) KeyLine(foot, 22, hands[seat].pad, ("a", "WEAR"), ("b", "CLOSE"), ("select", "DELETE"));
                else HBody(foot, "ENTER  WEAR     ESC  CLOSE     DEL  DELETE", 22, HSilver);
                return;
            }
            HText(new Rect(box.x, box.y + 10, box.width, 46), "NEW NAME", 36, Color.white, TextAnchor.MiddleCenter);
            var field = new Rect(box.x + 60, box.y + 60, box.width - 120, 56);
            CustPlate(field, 0.6f, 0);
            bool caret = Mathf.Repeat(Time.unscaledTime, 1) < 0.6f;
            HText(field, m.text + (caret && m.text.Length < NameTags.MaxLen ? "_" : " "), 40, Color.white, TextAnchor.MiddleCenter, false);
            if (pad)
            {
                DrawTypeKeys(m, new Rect(box.x + side, box.y + 132, box.width - side * 2, 256), 26);
                KeyLine(new Rect(box.x, box.yMax - 44, box.width, 36), 22, hands[seat].pad, ("a", "TYPE"), ("b", "RUB OUT"), ("start", "SAVE"));
            }
            else HBody(new Rect(box.x, box.yMax - 60, box.width, 50), "TYPE A NAME     ENTER  SAVE     ESC  BACK", 24, HSilver);
        }

        // The on-screen keyboard filling `r`.
        void DrawTypeKeys(TagMenu m, Rect r, int size)
        {
            int letters = NameTags.Keys.Length, rows = (letters + KeyCols - 1) / KeyCols + 1;
            float kw = r.width / KeyCols, kh = r.height / rows, aw = r.width / KeyActions.Length;
            for (int i = 0; i < KeyCount; i++)
            {
                bool letter = i < letters;
                var kr = letter ? new Rect(r.x + i % KeyCols * kw, r.y + i / KeyCols * kh, kw - 6, kh - 6) : new Rect(r.x + (i - letters) * aw, r.y + (rows - 1) * kh, aw - 6, kh - 6);
                string label = !letter ? KeyActions[i - letters] : NameTags.Keys[i] == ' ' ? "␣" : m.colon && NameTags.Keys[i] == '!' ? ":" : NameTags.Keys[i].ToString();
                bool on = i == m.key;
                if (on) Slab(kr, 0, GoldLook(GoldPulse, 0.7f)); else { var key = NavyLook(); key.edge = A(MLine, 0.5f); key.edgeW = 1.5f; Slab(kr, 0, key); }
                HText(kr, label, size, on ? TileInk : Color.white, TextAnchor.MiddleCenter, false);
            }
        }
    }
}
