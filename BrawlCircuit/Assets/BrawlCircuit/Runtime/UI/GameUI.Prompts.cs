// =============================================================================
// GameUI.Prompts.cs - button prompts that show the button that really does it.
//   A prompt names what a button does: "a" confirms, "b" goes back, "x" / "y" are the jump buttons, "l" / "r" the shoulders,
//   "start", "select". RoleKey finds the button for it on the controller in hand (its own button map, then what is printed on
//   it: Controllers.ButtonId), as a picture or, where there is none, its letters.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        struct KeyArt { public Texture2D tex; public string text; }

        InputDevice hintPad; // the controller used last (TrackInputDevice): the prompts show its buttons

        InputDevice HintPad()
        {
            var pads = Controllers.Pads();
            return hintPad != null && pads.Contains(hintPad) ? hintPad : hubLastPad != null && pads.Contains(hubLastPad) ? hubLastPad : pads.Count > 0 ? pads[0] : null;
        }

        static string FamilyOf(InputDevice d) => Controllers.IsPlayStation(d) ? "ps" : Controllers.IsNintendo(d) ? "nintendo" : "xbox";

        // The controller a player's `control` names (null: the keyboard, a pair of Joy-Cons, or gone).
        static InputDevice PadOf(string control) =>
            control != null && control.StartsWith("pad:") && int.TryParse(control.Substring(4), out int id) ? GameLoop.DeviceById(id) : null;

        // How a marking (Controllers.ButtonId) reads as text on that family.
        static string Marking(string id, string fam)
        {
            if (id.StartsWith("dpad")) return "D-PAD";
            if (id == "ls") return "L STICK";
            if (id == "rs") return "R STICK";
            if (fam == "ps") return id switch { "a" => "CROSS", "b" => "CIRCLE", "x" => "SQUARE", "y" => "TRIANGLE", "lb" => "L1", "rb" => "R1", "lt" => "L2", "rt" => "R2",
                                                "start" => "OPTIONS", "select" => "SHARE", _ => id.ToUpperInvariant() };
            if (fam == "nintendo") return id switch { "lb" => "L", "rb" => "R", "lt" => "ZL", "rt" => "ZR", "start" => "+", "select" => "−", _ => id.ToUpperInvariant() };
            return id.ToUpperInvariant();
        }

        // The button at `path` on controller `d`.
        KeyArt PadKey(InputDevice d, string path)
        {
            string id = Controllers.ButtonId(d, path);
            if (id != null) { string fam = FamilyOf(d); return new KeyArt { tex = Glyph(id, fam), text = Marking(id, fam) }; }
            if (string.IsNullOrEmpty(path)) return new KeyArt { text = "NOT SET" };
            return new KeyArt { text = path == "trigger" ? "BUTTON 1" : path.StartsWith("button") ? "BUTTON " + path.Substring(6) : path.ToUpperInvariant() };
        }

        // The button for what a prompt names, on `d` (null: the controller used last).
        KeyArt RoleKey(string role, InputDevice d = null)
        {
            string r = role.Trim().ToLowerInvariant();
            d ??= HintPad();
            if (d == null) return new KeyArt { text = KeyboardHint(role.Trim()) };
            bool pad = d is Gamepad;
            switch (r)
            {
                case "a": return PadKey(d, Controllers.PathOf(d, ActionId.Attack));
                case "b": return PadKey(d, Controllers.PathOf(d, ActionId.Special));
                case "y": return PadKey(d, Controllers.PathOf(d, ActionId.Jump));
                case "x": return PadKey(d, Controllers.PathOf(d, ActionId.Jump, 1));
                // (the menus read these where they are on a gamepad, and by the button map on anything else: Controllers.PollMenu)
                case "r": case "rb": return PadKey(d, pad ? "rightShoulder" : Controllers.PathOf(d, ActionId.Grab));
                case "l": case "lb": return PadKey(d, pad ? "leftShoulder" : Controllers.PathOf(d, ActionId.Grab));
                case "zl": case "lt": return PadKey(d, pad ? "leftTrigger" : Controllers.PathOf(d, ActionId.Shield));
                case "zr": case "rt": return PadKey(d, pad ? "rightTrigger" : Controllers.PathOf(d, ActionId.Shield));
                case "start": return PadKey(d, pad ? "start" : Controllers.PathOf(d, ActionId.Pause));
                case "select": return PadKey(d, pad ? "select" : null);
                case "d-pad": case "dpad": return new KeyArt { tex = Glyph("dpad-up", FamilyOf(d)), text = "D-PAD" };
                default: return new KeyArt { text = role.Trim() };
            }
        }

        // The button that opens a player's names (GameUI.HubTags.cs PadY: the top one, whatever its button map says).
        KeyArt TagKey(InputDevice d) => PadKey(d, d is Gamepad ? "buttonNorth" : Controllers.PathOf(d, ActionId.Jump));

        // A button drawn in `r`: its picture, else its letters on a cap.
        void DrawKey(Rect r, KeyArt k)
        {
            if (k.tex != null) { HTex(r, k.tex, Color.white, ScaleMode.ScaleToFit); return; }
            Slant(r, CardLean, Hex("#24466F"));
            FitText(Inset(r, 0.06f, 0.1f), k.text, r.height * 0.6f, Color.white, TextAnchor.MiddleCenter, false);
        }

        float KeyWidth(KeyArt k, float h) => k.tex != null ? h : Mathf.Max(h, TextWidth(k.text, Mathf.RoundToInt(h * 0.6f)) + h * 0.6f);

        // A line of prompts, centred in `r`: each button, then what it does. ("" for the button: words alone.)
        void KeyLine(Rect r, int size, InputDevice d, params (string role, string what)[] items) => KeyLine(r, size, d, HSilver, items);

        void KeyLine(Rect r, int size, InputDevice d, Color ink, params (string role, string what)[] items)
        {
            if (Event.current.type != EventType.Repaint) return;
            var st = HFont(size, TextAnchor.MiddleLeft, true);
            float h = size * 1.35f, total = 0;
            var line = new List<(KeyArt key, bool word, string what, float w)>();
            foreach (var (role, what) in items)
            {
                bool word = role.Length == 0;
                var k = word ? default : RoleKey(role, d);
                float w = (word ? 0 : KeyWidth(k, h) + size * 0.3f) + st.CalcSize(new GUIContent(what)).x + 2;
                line.Add((k, word, what, w));
                total += w + (line.Count < items.Length ? (word ? size * 0.35f : size) : 0);
            }
            float x = r.center.x - total / 2;
            foreach (var (k, word, what, w) in line)
            {
                float tx = x;
                if (!word) { float kw = KeyWidth(k, h); DrawKey(new Rect(x, r.center.y - h / 2, kw, h), k); tx += kw + size * 0.3f; }
                HBody(new Rect(tx, r.y, w + 40, r.height), what, size, ink, TextAnchor.MiddleLeft);
                x += w + (word ? size * 0.35f : size);
            }
        }

        // A BACK button's words: the key and the button that go back.
        string BackLabel() => "◄  BACK (Esc" + (HintPad() != null ? " · " + RoleKey("b").text : "") + ")";
    }
}
