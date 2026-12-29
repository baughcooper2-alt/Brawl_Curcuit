// =============================================================================
// Controllers.cs - physical input -> Sim.InputFrame (Unity Input System).
// Port of src/input/devices.js + src/input/gamepads.js.
//
//   * Keyboard A / B layouts (same keys as the web build), last-pressed-wins
//     for opposite directions, walk/tilt modifier, taps latched between ticks.
//   * Gamepads, by position: bottom (Xbox A / Cross / Switch B) = special, right (Xbox B / Circle / Switch A) = attack,
//     top and left = jump, triggers = shield / dodge, bumpers = grab, right stick = smash attacks (a C-stick), and
//     both bumpers together = the Surge Meter (Btn.Amp, Sim/Engine/Meter.cs), right trigger + the button marked A (Cross) =
//     the best super it has filled (Btn.Super)
//       Xbox / PlayStation : A/Cross (bottom) = special, B/Circle (right) = attack
//       Switch Pro (Unity's SwitchProControllerHID, Win/Mac) and other
//       Nintendo pads: A (right) = attack, B (bottom) = special, X/Y = jump,
//       L/R = grab, ZL/ZR = shield, + = pause
//   * Joy-Cons are not built into the Input System on desktop: they appear as
//     generic HID joysticks ("trigger", "button2".."button16", "hat"). A
//     sideways single Joy-Con (L 0x2006 / R 0x2007) gets a preset based on the
//     documented simple-HID report (button N = report bit N-1); anything
//     that doesn't match can be fixed with in-game Remap (saved per device).
//   * Rumble via Gamepad.SetMotorSpeeds (where the device supports it).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Text;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace BrawlCircuit.GameInput
{
    public enum ActionId { Attack, Special, Jump, Shield, Grab, Pause }

    public class PadMap
    {
        public string name;
        public string[][] buttons = new string[6][]; // per ActionId: control paths relative to the device
        public string stick = "leftStick", altStick = "dpad", cstick = "rightStick";
        public int rotate; // 0, 1 = 90deg CW, -1 = 90deg CCW (sideways Joy-Cons)

        public PadMap Clone()
        {
            var m = (PadMap)MemberwiseClone();
            m.buttons = new string[6][];
            for (int i = 0; i < 6; i++) m.buttons[i] = buttons[i] == null ? null : (string[])buttons[i].Clone();
            return m;
        }

        public string Serialize()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < 6; i++) sb.Append(((ActionId)i).ToString()).Append('=').Append(string.Join(",", buttons[i] ?? new string[0])).Append(';');
            sb.Append("stick=").Append(stick).Append(";alt=").Append(altStick).Append(";c=").Append(cstick).Append(";rotate=").Append(rotate);
            return sb.ToString();
        }

        // Which action a control is bound to (-1: none).
        public int ActionOf(string path)
        {
            for (int i = 0; i < 6; i++)
                if (buttons[i] != null && Array.IndexOf(buttons[i], path) >= 0) return i;
            return -1;
        }

        // Bind a control to one action (or to nothing with action = -1).
        public void Assign(string path, int action)
        {
            for (int i = 0; i < 6; i++)
            {
                if (buttons[i] == null) continue;
                var keep = new List<string>();
                foreach (var p in buttons[i]) if (p != path) keep.Add(p);
                buttons[i] = keep.ToArray();
            }
            if (action >= 0)
            {
                var list = new List<string>(buttons[action] ?? new string[0]) { path };
                buttons[action] = list.ToArray();
            }
        }

        public static PadMap Deserialize(string s, PadMap fallback)
        {
            var m = fallback.Clone();
            foreach (var part in s.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq < 0) continue;
                string k = part.Substring(0, eq), v = part.Substring(eq + 1);
                if (Enum.TryParse(k, out ActionId a)) m.buttons[(int)a] = v.Length == 0 ? new string[0] : v.Split(',');
                else if (k == "stick") m.stick = v;
                else if (k == "alt") m.altStick = v;
                else if (k == "c") m.cstick = v;
                else if (k == "rotate") int.TryParse(v, out m.rotate);
            }
            return m;
        }
    }

    public static class Controllers
    {
        // --- Profiles ------------------------------------------------------------------------
        static PadMap Make(string name, string[] attack, string[] special, string[] jump, string[] shield, string[] grab, string[] pause,
            string stick = "leftStick", string alt = "dpad", string c = "rightStick")
        {
            var m = new PadMap { name = name, stick = stick, altStick = alt, cstick = c };
            m.buttons[(int)ActionId.Attack] = attack;
            m.buttons[(int)ActionId.Special] = special;
            m.buttons[(int)ActionId.Jump] = jump;
            m.buttons[(int)ActionId.Shield] = shield;
            m.buttons[(int)ActionId.Grab] = grab;
            m.buttons[(int)ActionId.Pause] = pause;
            return m;
        }

        public static readonly PadMap Standard = Make("Standard (Xbox / PlayStation)",
            new[] { "buttonEast" }, new[] { "buttonSouth" }, new[] { "buttonNorth", "buttonWest" },
            new[] { "leftTrigger", "rightTrigger" }, new[] { "leftShoulder", "rightShoulder" }, new[] { "start" });

        public static readonly PadMap Nintendo = Make("Nintendo Switch (Pro Controller)",
            new[] { "buttonEast" }, new[] { "buttonSouth" }, new[] { "buttonNorth", "buttonWest" },
            new[] { "leftTrigger", "rightTrigger" }, new[] { "leftShoulder", "rightShoulder" }, new[] { "start", "select" });

        // Sideways single Joy-Con (simple HID report 0x3F: button N = bit N-1).
        // L: bits 0 Down,1 Right,2 Left,3 Up,4 SL,5 SR,8 Minus. Held sideways the
        //    arrows become right=Down, top=Right, left=Up, bottom=Left.
        public static readonly PadMap JoyConL = Make("Joy-Con (L) sideways",
            new[] { "trigger" }, new[] { "button3" }, new[] { "button2", "button4" }, new[] { "button5" }, new[] { "button6" }, new[] { "button9" },
            "hat", "stick", "");

        // R: bits 0 A,1 X,2 B,3 Y,4 SL,5 SR,9 Plus. Sideways: right=X, bottom=A, top=Y, left=B.
        public static readonly PadMap JoyConR = Make("Joy-Con (R) sideways",
            new[] { "button2" }, new[] { "trigger" }, new[] { "button3", "button4" }, new[] { "button5" }, new[] { "button6" }, new[] { "button10" },
            "hat", "stick", "");

        public static readonly PadMap GenericHid = Make("Generic controller",
            new[] { "trigger" }, new[] { "button2" }, new[] { "button3", "button4" }, new[] { "button5", "button7" }, new[] { "button6", "button8" },
            new[] { "button10" }, "stick", "hat", "");

        // An 8BitDo Ultimate 2C over Bluetooth, laid out as a Gamepad is: A special, B attack, X / Y jump, the triggers shield, the bumpers
        // grab. (GenericHid's button 10, pause, is its right trigger.)
        public static readonly PadMap EightBitDo2C = Make("8BitDo Ultimate 2C",
            new[] { "button2" }, new[] { "trigger" }, new[] { "button5", "button4" }, new[] { "button9", "button10" }, new[] { "button7", "button8" },
            new[] { "button12" }, "stick", "hat", "");

        public static int VendorId(InputDevice d) => Capability(d, "vendorId");
        public static int ProductId(InputDevice d) => Capability(d, "productId");

        static int Capability(InputDevice d, string key)
        {
            var caps = d.description.capabilities;
            if (string.IsNullOrEmpty(caps)) return -1;
            int i = caps.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (i < 0) return -1;
            i = caps.IndexOf(':', i) + 1;
            int end = i;
            while (end < caps.Length && (char.IsDigit(caps[end]) || caps[end] == ' ')) end++;
            return int.TryParse(caps.Substring(i, end - i).Trim(), out int v) ? v : -1;
        }

        public static bool IsNintendo(InputDevice d) =>
            VendorId(d) == 0x057e || (d.description.manufacturer ?? "").IndexOf("Nintendo", StringComparison.OrdinalIgnoreCase) >= 0 ||
            d.GetType().Name.Contains("SwitchPro");

        public static PadMap DefaultMap(InputDevice d)
        {
            if (d is Gamepad) return IsNintendo(d) ? Nintendo : Standard;
            if (VendorId(d) == 0x057e && ProductId(d) == 0x2006) return JoyConL;
            if (VendorId(d) == 0x057e && ProductId(d) == 0x2007) return JoyConR;
            if (VendorId(d) == 0x2dc8 && ProductId(d) == 0x301b) return EightBitDo2C;
            return GenericHid;
        }

        public static string DeviceKey(InputDevice d) => d.layout + ":" + VendorId(d) + ":" + ProductId(d);

        public static PadMap MapFor(InputDevice d)
        {
            string key = "bc.padmap." + DeviceKey(d);
            string saved = PlayerPrefs.GetString(key, "");
            if (saved.Length == 0) return DefaultMap(d);
            var m = PadMap.Deserialize(saved, DefaultMap(d));
            // A map saved before the new default layout (A special / B attack) that only kept the old default's A attack /
            // B special: moved to the new default once. A map the player laid out differently is left alone.
            if (d is Gamepad && !IsNintendo(d) && !PlayerPrefs.HasKey(key + ".v2"))
            {
                PlayerPrefs.SetInt(key + ".v2", 1);
                if (MigrateOldDefault(m)) PlayerPrefs.SetString(key, m.Serialize());
                PlayerPrefs.Save();
            }
            return m;
        }

        // The old default's attack / special (A attack, B special) swapped to the new default's (A special, B attack).
        public static bool MigrateOldDefault(PadMap m)
        {
            bool Is(string[] a, string p) => a != null && a.Length == 1 && a[0] == p;
            if (!Is(m.buttons[(int)ActionId.Attack], "buttonSouth") || !Is(m.buttons[(int)ActionId.Special], "buttonEast")) return false;
            m.buttons[(int)ActionId.Attack] = new[] { "buttonEast" };
            m.buttons[(int)ActionId.Special] = new[] { "buttonSouth" };
            return true;
        }

        public static bool HasCustomMap(InputDevice d) => PlayerPrefs.HasKey("bc.padmap." + DeviceKey(d));

        public static void SaveMap(InputDevice d, PadMap m)
        {
            PlayerPrefs.SetString("bc.padmap." + DeviceKey(d), m.Serialize());
            PlayerPrefs.Save();
        }

        public static void ClearMap(InputDevice d)
        {
            PlayerPrefs.DeleteKey("bc.padmap." + DeviceKey(d));
            PlayerPrefs.Save();
        }

        public static string Describe(InputDevice d)
        {
            if (d == null) return "(disconnected)";
            int vid = VendorId(d), pid = ProductId(d);
            if (vid == 0x057e && pid == 0x2009) return "Switch Pro Controller";
            if (vid == 0x057e && pid == 0x2006) return "Joy-Con (L)";
            if (vid == 0x057e && pid == 0x2007) return "Joy-Con (R)";
            if (vid == 0x057e && pid == 0x200e) return "Joy-Con (L+R) grip";
            if (vid == 0x2dc8) return "8BitDo controller"; // (some give only their numbers as a name)
            string n = d.description.product;
            if (string.IsNullOrEmpty(n)) n = d.displayName;
            return n.Length > 30 ? n.Substring(0, 30) + "…" : n;
        }

        // All controllers the player could pick (gamepads + HID joysticks).
        public static List<InputDevice> Pads()
        {
            var list = new List<InputDevice>();
            foreach (var d in InputSystem.devices)
                if ((d is Gamepad || d is Joystick) && d.added) list.Add(d);
            return list;
        }

        // --- Reading controls ----------------------------------------------------------------
        static InputControl Ctl(InputDevice d, string path) => string.IsNullOrEmpty(path) ? null : d.TryGetChildControl(path);

        static bool Pressed(InputDevice d, string[] paths, bool includeTap)
        {
            if (paths == null) return false;
            foreach (var p in paths)
            {
                if (Ctl(d, p) is ButtonControl b && (b.isPressed || (includeTap && b.wasPressedThisFrame))) return true;
            }
            return false;
        }

        // Live state for the controller diagram (reading state is safe from OnGUI).
        public static bool IsHeld(InputDevice d, string path) => d != null && Ctl(d, path) is ButtonControl b && b.isPressed;

        public static Vector2 StickValue(InputDevice d, string path) => d == null ? Vector2.zero : ReadStick(d, path);

        public static bool IsPlayStation(InputDevice d) =>
            d.GetType().Name.Contains("DualShock") || d.GetType().Name.Contains("DualSense") ||
            (d.description.manufacturer ?? "").IndexOf("Sony", StringComparison.OrdinalIgnoreCase) >= 0;

        // --- What a button is marked ------------------------------------------------------------
        // The marking of the button at `path`, in the names GameUI.Glyph draws: Xbox's a b x y lb rb lt rt start select ls rs
        // (PlayStation's cross is "a"), and on a Nintendo pad its own letters (its A is on the right). Null: not known.
        public static string ButtonId(InputDevice d, string path)
        {
            if (d == null || string.IsNullOrEmpty(path)) return null;
            if (d is Gamepad)
            {
                bool nin = IsNintendo(d);
                switch (path)
                {
                    case "buttonSouth": return nin ? "b" : "a";
                    case "buttonEast": return nin ? "a" : "b";
                    case "buttonNorth": return nin ? "x" : "y";
                    case "buttonWest": return nin ? "y" : "x";
                    case "leftShoulder": return "lb";
                    case "rightShoulder": return "rb";
                    case "leftTrigger": return "lt";
                    case "rightTrigger": return "rt";
                    case "leftStickPress": return "ls";
                    case "rightStickPress": return "rs";
                    case "start": case "select": return path;
                    default: return path.StartsWith("dpad/") ? "dpad-" + path.Substring(5) : null;
                }
            }
            int vid = VendorId(d), pid = ProductId(d);
            if (vid == 0x2dc8) // an 8BitDo's numbered buttons (EightBitDo2C)
                return path switch
                {
                    "trigger" => "a", "button2" => "b", "button4" => "x", "button5" => "y", "button7" => "lb", "button8" => "rb",
                    "button9" => "lt", "button10" => "rt", "button11" => "select", "button12" => "start", _ => null,
                };
            if (vid == 0x057e && pid == 0x2006) // a Joy-Con (L) held sideways: its arrows as they then point
                return path switch { "button2" => "dpad-up", "trigger" => "dpad-right", "button3" => "dpad-down", "button4" => "dpad-left", "button9" => "select", _ => null };
            if (vid == 0x057e && pid == 0x2007)
                return path switch { "trigger" => "a", "button2" => "x", "button3" => "b", "button4" => "y", "button10" => "start", _ => null };
            return null;
        }

        // The control `action` is on, by the player's own button map (null: on none).
        public static string PathOf(InputDevice d, ActionId action, int which = 0)
        {
            var paths = MapFor(d).buttons[(int)action];
            return paths == null || paths.Length == 0 ? null : paths[Math.Min(which, paths.Length - 1)];
        }

        // --- Menu navigation ------------------------------------------------------------------
        public struct MenuInput
        {
            public Vector2 stick;                       // strongest of both sticks and the d-pad
            public bool confirm, back, add, remove, start, stagePrev, stageNext, stocksDown, stocksUp, randomPool;
        }

        static bool Tapped(InputDevice d, string[] paths)
        {
            if (paths == null) return false;
            foreach (var p in paths) if (Ctl(d, p) is ButtonControl b && b.wasPressedThisFrame) return true;
            return false;
        }

        static bool TappedRaw(InputDevice d, string path) => Ctl(d, path) is ButtonControl b && b.wasPressedThisFrame;

        // Menu reading for one controller, labelled like the game: A = pick
        // (the Attack button), B = back (Special), X/Y = add player (Jump),
        // - / Select = remove player, + / Start = fight, L/R = stage, ZL/ZR = stocks,
        // a stick click = the fighter under the hand in / out of RANDOM's pool.
        public static MenuInput PollMenu(InputDevice d)
        {
            var m = new MenuInput();
            if (d == null || !d.added) return m;
            var map = MapFor(d);
            var v = ReadStick(d, map.stick);
            foreach (var p in new[] { RightStickPath(d, map), map.altStick })
            {
                var w = ReadStick(d, p);
                if (w.sqrMagnitude > v.sqrMagnitude) v = w;
            }
            if (map.rotate != 0) v = map.rotate > 0 ? new Vector2(v.y, -v.x) : new Vector2(-v.y, v.x);
            m.stick = v;
            m.confirm = Tapped(d, map.buttons[(int)ActionId.Attack]);
            m.back = Tapped(d, map.buttons[(int)ActionId.Special]);
            m.add = Tapped(d, map.buttons[(int)ActionId.Jump]);
            m.start = Tapped(d, map.buttons[(int)ActionId.Pause]);
            if (d is Gamepad)
            {
                // Nintendo maps both + and - to pause; in menus only + / Start fights, - removes.
                m.start = TappedRaw(d, "start");
                m.remove = TappedRaw(d, "select");
                m.stagePrev = TappedRaw(d, "leftShoulder");
                m.stageNext = TappedRaw(d, "rightShoulder");
                m.stocksDown = TappedRaw(d, "leftTrigger");
                m.stocksUp = TappedRaw(d, "rightTrigger");
                m.randomPool = TappedRaw(d, "rightStickPress") || TappedRaw(d, "leftStickPress");
            }
            else
            {
                m.stageNext = Tapped(d, map.buttons[(int)ActionId.Grab]);
                m.stocksUp = Tapped(d, map.buttons[(int)ActionId.Shield]);
                m.randomPool = Tapped(d, HidStickClicks(map));
            }
            return m;
        }

        // A generic HID pad's stick clicks (a guess, from where its Start sits): Start on button12 (the
        // GameSir's, Switch-style: ... 11 -, 12 +, 13 Home) puts them on 14 / 15; Start on button10 (DirectInput
        // order) on 11 / 12. Never a button the map already uses.
        static string[] HidStickClicks(PadMap map)
        {
            var pause = map.buttons[(int)ActionId.Pause];
            var guess = pause != null && Array.IndexOf(pause, "button12") >= 0 ? new[] { "button14", "button15" } : new[] { "button11", "button12" };
            return Array.FindAll(guess, b =>
            {
                foreach (var paths in map.buttons) if (paths != null && Array.IndexOf(paths, b) >= 0) return false;
                return true;
            });
        }

        // The d-pad (or hat) as menu steps: a direction on the frame it's pressed, then repeating while held
        // (after 0.32 s, every 0.11 s). held: it's pressed at all (the select screen then snaps instead of
        // gliding). Only for controllers whose d-pad isn't also their move stick (a sideways Joy-Con's).
        class DpadState { public int frame; public Vector2Int held, step; public float next; }
        static readonly Dictionary<int, DpadState> dpads = new Dictionary<int, DpadState>();

        public static Vector2Int DpadStep(InputDevice d, out bool held)
        {
            held = false;
            if (d == null || !d.added) return Vector2Int.zero;
            var map = MapFor(d);
            if (string.IsNullOrEmpty(map.altStick) || map.altStick == map.stick) return Vector2Int.zero;
            if (!dpads.TryGetValue(d.deviceId, out var st)) dpads[d.deviceId] = st = new DpadState();
            if (st.frame == Time.frameCount) { held = st.held != Vector2Int.zero; return st.step; } // already read this frame
            st.frame = Time.frameCount;
            var v = ReadStick(d, map.altStick);
            if (map.rotate != 0) v = map.rotate > 0 ? new Vector2(v.y, -v.x) : new Vector2(-v.y, v.x);
            var dir = Mathf.Abs(v.x) >= Mathf.Abs(v.y)
                ? new Vector2Int(Mathf.Abs(v.x) > 0.5f ? (int)Mathf.Sign(v.x) : 0, 0)
                : new Vector2Int(0, Mathf.Abs(v.y) > 0.5f ? (int)Mathf.Sign(v.y) : 0);
            st.step = Vector2Int.zero;
            if (dir != st.held) { st.step = dir; st.next = Time.unscaledTime + 0.32f; }
            else if (dir != Vector2Int.zero && Time.unscaledTime >= st.next) { st.step = dir; st.next = Time.unscaledTime + 0.11f; }
            st.held = dir;
            held = dir != Vector2Int.zero;
            return st.step;
        }

        public static bool PausePressed(InputDevice d)
        {
            var map = MapFor(d);
            var paths = map.buttons[(int)ActionId.Pause];
            if (paths == null) return false;
            foreach (var p in paths) if (Ctl(d, p) is ButtonControl b && b.wasPressedThisFrame) return true;
            return false;
        }

        // A stick path is one Vector2 control ("rightStick", "hat"), or two axes as
        // "x,y" with "-" to flip one ("z,-rz": a generic HID pad's right stick).
        static Vector2 ReadStick(InputDevice d, string path)
        {
            if (string.IsNullOrEmpty(path)) return Vector2.zero;
            int comma = path.IndexOf(',');
            if (comma > 0) return new Vector2(ReadAxis(d, path.Substring(0, comma)), ReadAxis(d, path.Substring(comma + 1)));
            var c = Ctl(d, path);
            if (c is Vector2Control v) return v.ReadValue();
            return Vector2.zero;
        }

        static float ReadAxis(InputDevice d, string path)
        {
            bool flip = path.StartsWith("-");
            if (flip) path = path.Substring(1);
            float v = Ctl(d, path) is AxisControl a ? a.ReadValue() : 0f;
            return flip ? -v : v;
        }

        // The second stick: the map's, or for a generic HID pad (GameSir, 8BitDo, DualShock
        // over HID...) the axes its right stick usually reports: Z / Rz (Unity doesn't flip Rz,
        // so up comes out negative), else Rx / Ry (Unity already flips Ry).
        public static string RightStickPath(InputDevice d, PadMap map)
        {
            if (!string.IsNullOrEmpty(map.cstick) || d == null || d is Gamepad) return map.cstick;
            if (Ctl(d, "z") is AxisControl && Ctl(d, "rz") is AxisControl) return "z,-rz";
            if (Ctl(d, "rx") is AxisControl && Ctl(d, "ry") is AxisControl) return "rx,ry";
            return "";
        }

        static Vector2 Radial(Vector2 v, float dead)
        {
            float m = v.magnitude;
            if (m < dead) return Vector2.zero;
            return v * (Mathf.Min(1, (m - dead) / (1 - dead)) / m);
        }

        // preset: a player's named control preset (ControlPresets), used instead of the
        // controller's own mapping. Its right-stick option can turn the second stick
        // back into a C-stick (smash or tilt attacks on the ground, aerials in the air).
        // ghost: a ghost of this player's fighter is out (Kurenai's), so the pad's X and Y are its attacks and don't jump.
        public static InputFrame PollPad(InputDevice d, bool firstTickOfFrame, ControlPreset preset = null, bool ghost = false)
        {
            if (d == null || !d.added) return InputFrame.Neutral;
            // A preset's button layout is laid out for gamepads (other controllers keep their
            // own buttons); its right-stick setting works on everything.
            var map = preset != null && d is Gamepad ? preset.map : MapFor(d);
            // the right stick: a preset's setting, else smash attacks on a gamepad (the default layout)
            bool cstick = preset != null ? preset.CStick : d is Gamepad;
            // Both sticks move: whichever is pushed further wins.
            // The second stick is no longer a C-stick, so smash attacks come from
            // direction + attack (or attack + special).
            var s = Radial(ReadStick(d, map.stick), 0.15f);
            var s2 = Radial(ReadStick(d, RightStickPath(d, map)), 0.15f);
            var c = Vector2.zero;
            if (cstick) c = s2;
            else if (s2.sqrMagnitude > s.sqrMagnitude) s = s2;
            // The d-pad taunts (up / side / down) instead of moving: in a match it doesn't move the fighter, unless it's
            // this controller's only stick (a sideways Joy-Con's). Menus still use it (PollMenu, DpadStep).
            bool dpadIsStick = string.IsNullOrEmpty(map.altStick) || map.altStick == map.stick;
            if (s == Vector2.zero && dpadIsStick) s = ReadStick(d, map.altStick);
            if (map.rotate != 0) s = map.rotate > 0 ? new Vector2(s.y, -s.x) : new Vector2(-s.y, s.x);
            if (preset != null) { s = Sensitivity(s, preset.stickSense); c = Sensitivity(c, preset.stickSense); }
            int b = 0;
            if (!dpadIsStick)
            {
                var dp = ReadStick(d, map.altStick);
                if (map.rotate != 0) dp = map.rotate > 0 ? new Vector2(dp.y, -dp.x) : new Vector2(-dp.y, dp.x);
                if (dp.y > 0.5f) b |= Btn.Taunt;
                else if (dp.y < -0.5f) b |= Btn.TauntDown;
                else if (dp.x > 0.5f) b |= Btn.TauntSide;
                else if (dp.x < -0.5f) b |= Btn.TauntLeft; // (a fighter without a left taunt does their side one)
            }
            if (Pressed(d, map.buttons[(int)ActionId.Attack], firstTickOfFrame)) b |= Btn.Attack;
            if (Pressed(d, map.buttons[(int)ActionId.Special], firstTickOfFrame)) b |= Btn.Special;
            var (quick, strong) = ghost ? GhostButtons(d, map) : (null, null);
            foreach (var p in map.buttons[(int)ActionId.Jump] ?? new string[0])
                if (p != quick && p != strong && Ctl(d, p) is ButtonControl j && (j.isPressed || (firstTickOfFrame && j.wasPressedThisFrame))) b |= Btn.Jump;
            if (quick != null && Pressed(d, new[] { quick }, firstTickOfFrame)) b |= Btn.GhostQuick;
            if (strong != null && Pressed(d, new[] { strong }, firstTickOfFrame)) b |= Btn.GhostStrong;
            if (Pressed(d, map.buttons[(int)ActionId.Shield], firstTickOfFrame)) b |= Btn.Shield;
            if (Pressed(d, map.buttons[(int)ActionId.Grab], firstTickOfFrame)) b |= Btn.Grab;
            if (BumpersHeld(d, map)) b |= Btn.Amp;
            if (SuperHeld(d, map)) b |= Btn.Super;
            return InputFrame.Make(s.x, s.y, c.x, c.y, b);
        }

        // The buttons a ghost's two attacks are on: the ones marked X and Y (Square and Triangle on a PlayStation pad). One of them that the
        // player has attacks or specials on stays theirs, and the ghost takes another face button; on a pad with no markings, the two that jump.
        public static (string quick, string strong) GhostButtons(InputDevice d, PadMap map)
        {
            var taken = new List<string>();
            foreach (var a in new[] { ActionId.Attack, ActionId.Special }) if (map.buttons[(int)a] != null) taken.AddRange(map.buttons[(int)a]);
            string Marked(string id)
            {
                foreach (var p in new[] { "buttonWest", "buttonNorth", "buttonSouth", "buttonEast", "trigger", "button2", "button3", "button4", "button5" })
                    if (ButtonId(d, p) == id && Ctl(d, p) is ButtonControl && !taken.Contains(p)) return p;
                return null;
            }
            string x = Marked("x"), y = Marked("y");
            var spare = new List<string>(map.buttons[(int)ActionId.Jump] ?? new string[0]);
            foreach (var id in new[] { "a", "b" }) if (Marked(id) is string p) spare.Add(p);
            spare.RemoveAll(p => p == x || p == y || taken.Contains(p));
            if (x == null && spare.Count > 0) { x = spare[0]; spare.RemoveAt(0); }
            if (y == null && spare.Count > 0) y = spare[0];
            return (x, y);
        }
        public static (string quick, string strong) GhostButtons(InputDevice d) => GhostButtons(d, MapFor(d));

        // The right trigger and A held (Btn.Super): the button marked A, on the right on a Nintendo pad, at the bottom (Cross) on a
        // PlayStation one. Any other pad may be either kind underneath (an 8BitDo says it's an Xbox pad with its A on the
        // right), so there both count.
        // A controller Windows gives us as a plain HID one (an 8BitDo Ultimate 2C over Bluetooth...) has only numbered buttons: its
        // trigger is the button that shields, or R2's usual number; A is the first button on an 8BitDo, else the special or attack one.
        static bool SuperHeld(InputDevice d, PadMap map)
        {
            if (!(d is Gamepad))
            {
                if (!AnyHeld(d, map.buttons[(int)ActionId.Shield]) && !(VendorId(d) == 0x2dc8 && IsHeld(d, "button10"))) return false;
                if (VendorId(d) == 0x2dc8) return IsHeld(d, "trigger");
                return AnyHeld(d, map.buttons[(int)ActionId.Special]) || AnyHeld(d, map.buttons[(int)ActionId.Attack]);
            }
            if (!IsHeld(d, "rightTrigger")) return false;
            if (IsNintendo(d)) return IsHeld(d, "buttonEast");
            return IsHeld(d, "buttonSouth") || (!IsPlayStation(d) && IsHeld(d, "buttonEast"));
        }

        static bool AnyHeld(InputDevice d, string[] paths)
        {
            if (paths != null) foreach (var p in paths) if (IsHeld(d, p)) return true;
            return false;
        }

        // Both bumpers held (a gamepad's L and R shoulders; another controller's first two grab buttons, or its shield and
        // grab buttons): the Surge Meter's button (Btn.Amp).
        static bool BumpersHeld(InputDevice d, PadMap map)
        {
            if (d is Gamepad) return IsHeld(d, "leftShoulder") && IsHeld(d, "rightShoulder");
            var gr = map.buttons[(int)ActionId.Grab];
            var sh = map.buttons[(int)ActionId.Shield];
            string l = gr != null && gr.Length > 1 ? gr[0] : sh != null && sh.Length > 0 ? sh[0] : null;
            string r = gr != null && gr.Length > 1 ? gr[1] : gr != null && gr.Length > 0 ? gr[0] : null;
            return l != null && r != null && l != r && IsHeld(d, l) && IsHeld(d, r);
        }

        // One bumper pressed this frame (side -1: left, +1: right): a gamepad's shoulder; another controller's grab / shield
        // buttons as BumpersHeld pairs them. (The menus' pages.)
        public static bool ShoulderTapped(InputDevice d, int side)
        {
            if (d == null) return false;
            if (d is Gamepad) return TappedRaw(d, side < 0 ? "leftShoulder" : "rightShoulder");
            var map = MapFor(d);
            var gr = map.buttons[(int)ActionId.Grab];
            var sh = map.buttons[(int)ActionId.Shield];
            string l = gr != null && gr.Length > 1 ? gr[0] : sh != null && sh.Length > 0 ? sh[0] : null;
            string r = gr != null && gr.Length > 1 ? gr[1] : gr != null && gr.Length > 0 ? gr[0] : null;
            string b = side < 0 ? l : r;
            return b != null && TappedRaw(d, b);
        }

        // --- Joy-Con pair (L + R held together, vertically) ------------------------------------
        // Simple-HID bits held vertically: R: 0 A, 1 X, 2 B, 3 Y, 9 Plus, 14 R, 15 ZR.
        // L: 8 Minus, 14 L, 15 ZL; each half's hat is the stick (rotation from the
        // L half's saved map, since the simple report is oriented for sideways play).
        public static InputDevice FindJoyCon(bool left)
        {
            foreach (var d in Pads())
                if (VendorId(d) == 0x057e && ProductId(d) == (left ? 0x2006 : 0x2007)) return d;
            return null;
        }

        public static bool IsJoyCon(InputDevice d, bool left) => d != null && VendorId(d) == 0x057e && ProductId(d) == (left ? 0x2006 : 0x2007);

        // Both bumpers held together, one of them pressed this frame: L + R on a pad, SL + SR on a sideways Joy-Con
        // (its shield / grab buttons), like the Switch's "press L + R" screen. How a controller joins on the
        // fighter select.
        public static bool BumpersJoin(InputDevice d)
        {
            if (d == null || !d.added) return false;
            string l, r;
            if (d is Gamepad) { l = "leftShoulder"; r = "rightShoulder"; }
            else
            {
                var map = MapFor(d);
                var sh = map.buttons[(int)ActionId.Shield];
                var gr = map.buttons[(int)ActionId.Grab];
                l = sh != null && sh.Length > 0 ? sh[0] : null;
                r = gr != null && gr.Length > 0 ? gr[0] : null;
                if (l == null || r == null || l == r) return false;
            }
            return IsHeld(d, l) && IsHeld(d, r) && (TappedRaw(d, l) || TappedRaw(d, r));
        }

        // L on the left Joy-Con / R on the right (simple-HID bit 14): pressing both together
        // pairs them as one player, like the Switch's "press L + R" screen.
        public static bool JoyConShoulderHeld(InputDevice d) => IsHeld(d, "button15");
        public static bool JoyConShoulderTapped(InputDevice d) => TappedRaw(d, "button15");

        // "joycons:<left id>:<right id>" (or the old "joyconpair": the first L and R found).
        public static (InputDevice l, InputDevice r) JoyConsOf(string control)
        {
            if (control == "joyconpair") return (FindJoyCon(true), FindJoyCon(false));
            var p = control.Split(':');
            if (p.Length != 3 || !int.TryParse(p[1], out int l) || !int.TryParse(p[2], out int r)) return (null, null);
            return (ById(l), ById(r));
        }

        public static bool IsJoyConPair(string control) => control == "joyconpair" || control.StartsWith("joycons:");

        static InputDevice ById(int id)
        {
            foreach (var d in InputSystem.devices) if (d.deviceId == id && d.added) return d;
            return null;
        }

        // A control preset's stick sensitivity, on the stick before the sim sees it. The sim counts a push past 0.8
        // (STICK_SMASH) within a few frames as a flick: LOW needs 0.9 of the stick's travel for that, HIGH only 0.7. Each
        // axis is reshaped in two straight pieces, so a full push is still 1 and a light one still walks.
        public static Vector2 Sensitivity(Vector2 v, int sense)
        {
            if (sense == ControlPreset.SenseNormal) return v;
            float knee = sense == ControlPreset.SenseLow ? 0.9f : 0.7f;
            float Shape(float a)
            {
                float m = Mathf.Abs(a);
                float o = m <= knee ? m * 0.8f / knee : 0.8f + (m - knee) * 0.2f / (1 - knee);
                return Mathf.Sign(a) * Mathf.Min(1, o);
            }
            return new Vector2(Shape(v.x), Shape(v.y));
        }

        // Whether a player's control setting uses this device.
        public static bool Uses(string control, InputDevice d)
        {
            if (d == null) return false;
            if (control == "pad:" + d.deviceId) return true;
            if (!IsJoyConPair(control)) return false;
            var (l, r) = JoyConsOf(control);
            return d == l || d == r;
        }

        // cstick: the right Joy-Con's stick does smash attacks (a preset's right-stick setting)
        // instead of moving.
        public static InputFrame PollJoyConPair(InputDevice l, InputDevice r, bool firstTickOfFrame, bool cstick = false, bool ghost = false)
        {
            if (l == null || r == null || !l.added || !r.added) return InputFrame.Neutral;
            var lm = MapFor(l);
            int rot = lm.rotate != 0 ? lm.rotate : -1;
            Vector2 Rot(Vector2 v) => rot > 0 ? new Vector2(v.y, -v.x) : new Vector2(-v.y, v.x);
            // Both sticks move (the right one is mirrored because that half is held the other way round).
            var s = Rot(ReadStick(l, "hat"));
            var s2 = -Rot(ReadStick(r, "hat"));
            var c = Vector2.zero;
            if (cstick) c = s2;
            else if (s2.sqrMagnitude > s.sqrMagnitude) s = s2;
            int b = 0;
            bool t = firstTickOfFrame;
            if (Pressed(r, new[] { "trigger" }, t)) b |= Btn.Attack;
            if (Pressed(r, new[] { "button3" }, t)) b |= Btn.Special;
            if (ghost) // (its X and Y: PollPad)
            {
                if (Pressed(r, new[] { "button2" }, t)) b |= Btn.GhostQuick;
                if (Pressed(r, new[] { "button4" }, t)) b |= Btn.GhostStrong;
            }
            else if (Pressed(r, new[] { "button2", "button4" }, t)) b |= Btn.Jump;
            if (Pressed(r, new[] { "button16" }, t) || Pressed(l, new[] { "button16" }, t)) b |= Btn.Shield;
            if (Pressed(r, new[] { "button15" }, t) || Pressed(l, new[] { "button15" }, t)) b |= Btn.Grab;
            if (IsHeld(r, "button15") && IsHeld(l, "button15")) b |= Btn.Amp; // (L + R: the Surge Meter)
            if (IsHeld(r, "button16") && IsHeld(r, "trigger")) b |= Btn.Super; // (ZR + A: a super)
            return InputFrame.Make(s.x, s.y, c.x, c.y, b);
        }

        public static bool PairPausePressed(InputDevice l, InputDevice r)
        {
            foreach (var d in new[] { l, r })
            {
                if (d == null) continue;
                foreach (var p in new[] { "button9", "button10" })
                    if (Ctl(d, p) is ButtonControl b && b.wasPressedThisFrame) return true;
            }
            return false;
        }

        // First button pressed this frame on a device (for remapping).
        public static string FirstPressedButton(InputDevice d)
        {
            foreach (var c in d.allControls)
            {
                if (c is ButtonControl b && !c.synthetic && b.wasPressedThisFrame)
                {
                    // Skip stick/d-pad directions: they aren't buttons for mapping purposes.
                    string rel = c.path.Substring(d.path.Length + 1);
                    if (rel.Contains("/")) continue;
                    return rel;
                }
            }
            return null;
        }

        // --- Keyboard ----------------------------------------------------------------------------
        public class KeyLayout
        {
            public Key[] left, right, up, down, attack, special, jump, shield, grab, walk, cLeft, cRight, cUp, cDown;
            public Key[] amp = new Key[0]; // the Surge Meter (a pad's both bumpers)
            public Key[] ghostQuick = new Key[0], ghostStrong = new Key[0]; // a ghost's attacks (a pad's X and Y, Btn.GhostQuick)
            public Key[] taunt = new Key[0]; // up, side, down, left (a pad's d-pad), or none
        }

        public static readonly KeyLayout LayoutA = new KeyLayout
        {
            left = new[] { Key.A }, right = new[] { Key.D }, up = new[] { Key.W }, down = new[] { Key.S },
            attack = new[] { Key.J }, special = new[] { Key.K }, jump = new[] { Key.Space, Key.I }, shield = new[] { Key.L },
            grab = new[] { Key.U }, walk = new[] { Key.LeftShift }, amp = new[] { Key.O },
            ghostQuick = new[] { Key.N }, ghostStrong = new[] { Key.M },
            taunt = new[] { Key.Z, Key.X, Key.C, Key.V },
            cLeft = new[] { Key.LeftArrow }, cRight = new[] { Key.RightArrow }, cUp = new[] { Key.UpArrow }, cDown = new[] { Key.DownArrow },
        };

        public static readonly KeyLayout LayoutB = new KeyLayout
        {
            left = new[] { Key.LeftArrow }, right = new[] { Key.RightArrow }, up = new[] { Key.UpArrow }, down = new[] { Key.DownArrow },
            attack = new[] { Key.Comma, Key.Numpad1 }, special = new[] { Key.Period, Key.Numpad2 }, jump = new[] { Key.Slash, Key.Numpad0 },
            shield = new[] { Key.Quote, Key.Numpad3 }, grab = new[] { Key.Semicolon, Key.Numpad5 }, walk = new[] { Key.RightShift },
            amp = new[] { Key.Backslash, Key.Numpad6 }, ghostQuick = new[] { Key.LeftBracket, Key.Numpad7 }, ghostStrong = new[] { Key.RightBracket, Key.Numpad8 },
            cLeft = new Key[0], cRight = new Key[0], cUp = new Key[0], cDown = new Key[0],
        };

        static readonly Dictionary<Key, int> pressOrder = new Dictionary<Key, int>();
        static int pressCounter;

        // Call once per rendered frame (before ticking) to track press order.
        public static void BeginFrame()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            foreach (var k in kb.allKeys)
                if (k != null && k.wasPressedThisFrame) pressOrder[k.keyCode] = ++pressCounter;
        }

        static bool KeyDown(Keyboard kb, Key[] keys, bool includeTap)
        {
            foreach (var k in keys)
            {
                var c = kb[k];
                if (c.isPressed || (includeTap && c.wasPressedThisFrame)) return true;
            }
            return false;
        }

        static int Newest(Keyboard kb, Key[] keys, bool includeTap)
        {
            int best = 0;
            foreach (var k in keys)
                if ((kb[k].isPressed || (includeTap && kb[k].wasPressedThisFrame)) && pressOrder.TryGetValue(k, out int o) && o > best) best = o;
            return best;
        }

        static float Axis(Keyboard kb, Key[] neg, Key[] pos, bool tap)
        {
            int n = Newest(kb, neg, tap), p = Newest(kb, pos, tap);
            if (n > 0 && p > 0) return p > n ? 1 : -1;
            if (p > 0) return 1;
            if (n > 0) return -1;
            return 0;
        }

        public static InputFrame PollKeyboard(KeyLayout L, bool cstick, bool firstTickOfFrame, bool ghost = false)
        {
            var kb = Keyboard.current;
            if (kb == null) return InputFrame.Neutral;
            bool tap = firstTickOfFrame;
            float x = Axis(kb, L.left, L.right, tap), y = Axis(kb, L.down, L.up, tap);
            if (x != 0 && y != 0)
            {
                x *= 0.7071f;
                y *= 0.7071f;
            }
            if (KeyDown(kb, L.walk, false))
            {
                x *= 0.6f;
                y *= 0.6f;
            }
            float cx = 0, cy = 0;
            if (cstick)
            {
                cx = Axis(kb, L.cLeft, L.cRight, tap);
                cy = Axis(kb, L.cDown, L.cUp, tap);
            }
            int b = 0;
            if (KeyDown(kb, L.attack, tap)) b |= Btn.Attack;
            if (KeyDown(kb, L.special, tap)) b |= Btn.Special;
            if (KeyDown(kb, L.jump, tap)) b |= Btn.Jump;
            if (KeyDown(kb, L.shield, tap)) b |= Btn.Shield;
            if (KeyDown(kb, L.grab, tap)) b |= Btn.Grab;
            if (ghost && KeyDown(kb, L.ghostQuick, tap)) b |= Btn.GhostQuick;
            if (ghost && KeyDown(kb, L.ghostStrong, tap)) b |= Btn.GhostStrong;
            if (KeyDown(kb, L.amp, tap)) b |= Btn.Amp | Btn.Super | Btn.Grab; // (as both bumpers and the trigger + A: a grab too, unless the meter takes it)
            for (int i = 0; i < L.taunt.Length; i++)
                if (kb[L.taunt[i]].isPressed || (tap && kb[L.taunt[i]].wasPressedThisFrame)) { b |= Taunts[i]; break; }
            return InputFrame.Make(x, y, cx, cy, b);
        }
        static readonly int[] Taunts = { Btn.Taunt, Btn.TauntSide, Btn.TauntDown, Btn.TauntLeft }; // (KeyLayout.taunt's order)

        // --- Rumble ------------------------------------------------------------------------------
        // Each pad's buzz: full strength for the first part, then fading out (a thump, not a buzzer cutting off).
        struct Buzz { public float strength, start, until, sent; }
        static readonly Dictionary<Gamepad, Buzz> rumbles = new Dictionary<Gamepad, Buzz>();
        const float RumbleHold = 0.35f; // the share of the buzz at full strength before it fades

        static float Level(Buzz b, float now)
        {
            float u = (now - b.start) / Mathf.Max(0.001f, b.until - b.start);
            if (u >= 1) return 0;
            if (u <= RumbleHold) return b.strength;
            float k = 1 - (u - RumbleHold) / (1 - RumbleHold);
            return b.strength * k * k;
        }

        public static void Rumble(InputDevice d, float strength, float seconds)
        {
            if (!(d is Gamepad g)) return;
            float now = Time.unscaledTime;
            strength = Mathf.Clamp01(strength);
            // a lighter hit landing while a heavier buzz is still going doesn't cut it short
            if (rumbles.TryGetValue(g, out var cur))
            {
                float left = Level(cur, now);
                if (left > strength) { strength = left; seconds = Mathf.Max(seconds, cur.until - now); }
            }
            var b = new Buzz { strength = strength, start = now, until = now + seconds, sent = -1 };
            if (Send(g, strength)) { b.sent = strength; rumbles[g] = b; }
        }

        // false: the device has no haptics
        static bool Send(Gamepad g, float level)
        {
            try { g.SetMotorSpeeds(Mathf.Clamp01(level * 0.7f), Mathf.Clamp01(level)); return true; }
            catch (Exception) { return false; }
        }

        public static void UpdateRumble()
        {
            if (rumbles.Count == 0) return;
            float now = Time.unscaledTime;
            List<Gamepad> done = null, changed = null;
            foreach (var kv in rumbles)
            {
                float level = Level(kv.Value, now);
                if (level <= 0.01f) (done ??= new List<Gamepad>()).Add(kv.Key);
                else if (Mathf.Abs(level - kv.Value.sent) > 0.03f) (changed ??= new List<Gamepad>()).Add(kv.Key);
            }
            if (changed != null)
                foreach (var g in changed)
                {
                    var b = rumbles[g];
                    b.sent = Level(b, now);
                    Send(g, b.sent);
                    rumbles[g] = b;
                }
            if (done != null)
                foreach (var g in done)
                {
                    Send(g, 0);
                    rumbles.Remove(g);
                }
        }

        public static void StopAllRumble()
        {
            foreach (var g in rumbles.Keys) try { g.ResetHaptics(); } catch (Exception) { }
            rumbles.Clear();
        }
    }
}
