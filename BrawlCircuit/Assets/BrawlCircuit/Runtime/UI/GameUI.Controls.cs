// =============================================================================
// GameUI.Controls.cs - button mapping, in the broadcast look (SETTINGS > CONTROLS; QUICK PLAY opens it too).
//   On the left the keyboard, each controller plugged in, and the players' names (ControlPresets: a name with its own
//   buttons, worn on the character select). On the right the one picked:
//     a controller   its picture, every button's job beside it: A on one lists the jobs. Buttons light while held.
//     a name         the same, with its options, RENAME (typed, or on the on-screen keyboard) and DELETE (asked twice)
//     the keyboard   both layouts
//     anything else  set up by pressing its buttons one by one (TickRemap)
// Changes are kept at once.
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
        static readonly string[] ActionNames = { "ATTACK", "SPECIAL", "JUMP", "SHIELD", "GRAB", "PAUSE" };
        static readonly Color[] ActionColors =
        {
            new Color(1f, 0.36f, 0.36f), new Color(0.72f, 0.45f, 1f), new Color(0.35f, 0.85f, 0.45f),
            new Color(0.35f, 0.7f, 1f), new Color(1f, 0.8f, 0.3f), new Color(0.65f, 0.68f, 0.75f),
        };
        const float MapX = 560, MapW = 1300; // (the picked one's column)
        const int MapRows = 10;              // (the list's rows on screen)
        int mapFirst;                        // the first of them
        string mapDelete;                    // the name DELETE was pressed on once
        string popupName;                    // the button whose jobs are listed, as its controller letters it
        readonly TagMenu mapName = new TagMenu(); // RENAME's typing (GameUI.HubTags.cs)

        void OpenControls(Screen back)
        {
            settingsBack = back;
            controlsDevice = FirstPadId();
            controlsPreset = null;
            popupPath = mapDelete = null;
            mapName.typing = false;
            mapFirst = 0;
            HubGo(Screen.HubControls);
            hubFocus = null;
        }

        // B: out of the list of jobs, then to the list on the left, then to where the page was opened from.
        void ControlsBack()
        {
            if (popupPath != null) { hubFocus = "map" + popupPath; popupPath = null; return; }
            if (hubFocus != null && !hubFocus.StartsWith("ml") && !IsNavId(hubFocus)) { hubFocus = "ml" + MapOpen(); return; }
            if (IsHub(settingsBack)) { HubGo(settingsBack, -1); return; }
            HubLeave();
            screen = settingsBack;
        }

        // ---------------------------------------------------------------- the list

        // What the list holds: the keyboard (null, null), the controllers, the names.
        List<(InputDevice dev, ControlPreset name)> MapList()
        {
            var l = new List<(InputDevice, ControlPreset)> { (null, null) };
            foreach (var d in Controllers.Pads()) l.Add((d, null));
            if (ControlPresets.All.Count == 0) ControlPresets.Load();
            foreach (var p in ControlPresets.All) l.Add((null, p));
            return l;
        }

        int MapOpen()
        {
            var l = MapList();
            int i = controlsPreset != null ? l.FindIndex(e => e.name == controlsPreset) : l.FindIndex(e => e.name == null && (e.dev?.deviceId ?? -1) == controlsDevice);
            return Mathf.Max(0, i);
        }

        // A box that can't be reached while the list of jobs or the typing is up.
        bool MapItem(string id, Rect r) => popupPath == null && !mapName.typing && remapDevice == null && HubItem(id, r);

        void DrawHubControls()
        {
            var list = MapList();
            int n = list.Count + 1; // (+ NEW NAME)
            int at = hubFocus != null && hubFocus.StartsWith("ml") && int.TryParse(hubFocus.Substring(2), out var fi) ? fi : MapOpen();
            if (Event.current.type == EventType.Repaint)
            {
                if (hubMouse) { if (Mouse.current != null && Mathf.Abs(Mouse.current.scroll.ReadValue().y) > 0.1f) mapFirst -= (int)Mathf.Sign(Mouse.current.scroll.ReadValue().y); }
                else mapFirst = Mathf.Clamp(mapFirst, at - MapRows + 2, Mathf.Max(0, at - 1)); // (always one more in view)
                mapFirst = Mathf.Clamp(mapFirst, 0, Mathf.Max(0, n - MapRows));
            }
            int open = MapOpen();
            for (int i = mapFirst; i < Mathf.Min(n, mapFirst + MapRows); i++)
            {
                string id = "ml" + i;
                var r = new Rect(80, 180 + (i - mapFirst) * 76, 410, 62);
                var swipe = SwipeOn(-1, (i - mapFirst) * 0.8f, false, 500);
                bool add = i == list.Count, press = MapItem(id, r);
                float f = LFocusAmt(id);
                if (!add && i != open && (press || !hubMouse && HubOn(id))) // (the mouse clicks one; the stick only has to reach it)
                {
                    controlsPreset = list[i].name;
                    controlsDevice = list[i].dev?.deviceId ?? -1;
                    mapDelete = null;
                    open = i;
                }
                bool on = !add && i == open;
                CustPlate(r, f, CardLean);
                if (on) Slab(r, CardLean, GoldLook(GoldPulse, 0.4f));
                if (on && f > 0.01f) Slant(new Rect(r.x - 8, r.yMax - 6, r.width, 6), CardLean, A(Color.white, f));
                var ink = on ? TileInk : Color.white;
                HTex(new Rect(r.x + 26, r.center.y - 20, 40, 40), add || list[i].name != null ? Bc("Icons/profile.png") : list[i].dev == null ? Bc("Icons/keyboard.png") : KitIcon("controls", true), ink, ScaleMode.ScaleToFit);
                string label = add ? "+ NEW NAME" : list[i].name != null ? list[i].name.name.ToUpperInvariant() : list[i].dev != null ? Controllers.Describe(list[i].dev).ToUpperInvariant() : "KEYBOARD";
                FitText(new Rect(r.x + 84, r.y, r.width - 110, r.height), label, 38, ink, TextAnchor.MiddleLeft, !on);
                SwipeEnd(swipe);
                if (!add || !press) continue;
                var pad = Controllers.Pads().Find(d => d is Gamepad);
                controlsPreset = ControlPresets.Create(pad != null ? Controllers.MapFor(pad) : Controllers.Standard);
                HubSfx("menu_select");
                StartRename();
            }
            if (mapFirst > 0) HTex(new Rect(265, 146, 40, 30), Bc("Icons/up.png"), LCyan, ScaleMode.ScaleToFit);
            if (mapFirst + MapRows < n) HTex(new Rect(265, 938, 40, 30), Bc("Icons/down.png"), LCyan, ScaleMode.ScaleToFit);

            // the one picked
            if (controlsPreset != null && !ControlPresets.All.Contains(controlsPreset)) controlsPreset = null;
            var dev = controlsDevice >= 0 ? GameLoop.DeviceById(controlsDevice) : null;
            if (controlsDevice >= 0 && dev == null) controlsDevice = -1; // (unplugged)
            if (controlsPreset != null || dev != null)
            {
                var swipe = SwipeOn(1, 1);
                if (controlsPreset != null) DrawNameMap(controlsPreset); else DrawPadMap(dev);
                SwipeEnd(swipe);
            }
            else DrawKeyboardMap();
            if (popupPath != null) DrawJobs();
            if (mapName.typing) DrawRename();
        }

        // A slanted button of this page.
        bool MapButton(string id, Rect r, string label, Color? fill = null, int size = 38)
        {
            bool press = MapItem(id, r);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, HubSquish(id), () =>
            {
                CustPlate(r, f, CardLean);
                if (fill != null) Slant(r, CardLean, fill.Value);
                FitText(new Rect(r.x + 24, r.y, r.width - 48, r.height), label, size, Color.white, TextAnchor.MiddleCenter);
            });
            if (press) HubSfx("menu_select");
            return press;
        }

        // ---------------------------------------------------------------- a controller, a name

        void DrawPadMap(InputDevice dev)
        {
            FitText(new Rect(MapX + 20, 172, 640, 78), Controllers.Describe(dev).ToUpperInvariant(), 64, Color.white, TextAnchor.MiddleLeft);
            var map = Controllers.MapFor(dev);
            if (Controllers.HasCustomMap(dev) && MapButton("reset", new Rect(1570, 178, 270, 66), "RESET")) { Controllers.ClearMap(dev); game.Toast("Back to the usual buttons"); }
            if (dev is Joystick && MapButton("rotate", new Rect(1250, 178, 290, 66), "TURN STICK"))
            {
                var m = map.Clone();
                m.rotate = m.rotate == 1 ? -1 : m.rotate == -1 ? 0 : 1;
                Controllers.SaveMap(dev, m);
            }
            bool jl = Controllers.IsJoyCon(dev, true), jr = Controllers.IsJoyCon(dev, false);
            if (dev is Gamepad) DrawPicture(dev, map, PadSpots(dev), DrawPadBody, null);
            else if (jl || jr) DrawPicture(dev, map, JoyConSpots(jl), () => DrawJoyConBody(jl), null);
            else DrawByPressing(dev, map);
        }

        void DrawNameMap(ControlPreset pr)
        {
            if (MapButton("rename", new Rect(MapX + 20, 176, 560, 70), "", null, 56)) StartRename();
            FitText(new Rect(MapX + 54, 176, 360, 70), pr.name.ToUpperInvariant(), 56, Color.white, TextAnchor.MiddleLeft);
            HText(new Rect(MapX + 400, 176, 150, 70), "RENAME", 30, LCyan, TextAnchor.MiddleRight);
            bool sure = mapDelete == pr.name;
            if (sure && !HubOn("delete")) { mapDelete = null; sure = false; }
            if (MapButton("delete", new Rect(1500, 178, 340, 66), sure ? "DELETE FOR GOOD?" : "DELETE", sure ? HCoral : (Color?)null))
            {
                if (!sure) mapDelete = pr.name;
                else
                {
                    foreach (var pl in game.players) if (pl.preset == pr.name) pl.preset = "";
                    int was = MapOpen();
                    ControlPresets.Delete(pr);
                    game.SaveSetup();
                    mapDelete = null;
                    var l = MapList();
                    int next = Mathf.Min(was, l.Count - 1);
                    controlsPreset = l[next].name;
                    controlsDevice = l[next].dev?.deviceId ?? -1;
                    hubFocus = "ml" + next;
                    return;
                }
            }
            var pad = Controllers.Pads().Find(d => d is Gamepad);
            DrawPicture(pad, pr.map, PadSpots(pad), DrawPadBody, pr);

            // what each press sets to the next
            string rs = pr.rightStick == ControlPreset.Smash ? "SMASH" : pr.rightStick == ControlPreset.Tilt ? "TILT" : "MOVE";
            if (MapOption(0, "TAP JUMP", OnOff(pr.tapJump))) { pr.tapJump = !pr.tapJump; ControlPresets.Save(); }
            if (MapOption(1, "RIGHT STICK", rs)) { pr.rightStick = (pr.rightStick + 1) % 3; ControlPresets.Save(); }
            if (MapOption(2, "RUMBLE", OnOff(pr.rumble))) { pr.rumble = !pr.rumble; ControlPresets.Save(); }
            if (MapOption(3, "STICK SPEED", ControlPreset.SenseNames[pr.stickSense])) { pr.stickSense = (pr.stickSense + 1) % 3; ControlPresets.Save(); }
        }

        bool MapOption(int i, string name, string value)
        {
            string id = "opt" + i;
            var r = new Rect(MapX + 20 + i * 322, 842, 306, 100);
            bool press = MapItem(id, r);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, HubSquish(id), () =>
            {
                CustPlate(r, f, CardLean);
                HText(new Rect(r.x, r.y + 8, r.width, 36), name, 28, HSilver);
                HText(new Rect(r.x, r.y + 40, r.width, 56), value, 48, Color.Lerp(Color.white, LAmber, f));
            });
            if (press) HubSfx("menu_move", 0.6f);
            return press;
        }

        // The controller's picture (600 units wide, drawn 1.3 times that), each button joined to its job on either side.
        void DrawPicture(InputDevice dev, PadMap map, Spot[] spots, Action body, ControlPreset name)
        {
            const float k = 1.3f, cw = 236, ch = 54, pitch = 65;
            var o = new Vector2(MapX + (MapW - 600 * k) / 2, 312);
            var chips = new Dictionary<string, Rect>();
            foreach (int side in new[] { -1, 1 })
            {
                var col = new List<Spot>();
                foreach (var sp in spots) if (sp.side == side) col.Add(sp);
                col.Sort((a, b) => a.chipY.CompareTo(b.chipY));
                float y = 545 - col.Count * pitch / 2;
                foreach (var sp in col) { chips[sp.path] = new Rect(side < 0 ? MapX + 16 : MapX + MapW - 16 - cw, y, cw, ch); y += pitch; }
            }
            Color Col(Spot sp) { int act = sp.move ? -1 : map.ActionOf(sp.path); return sp.move ? HSilver : act >= 0 ? ActionColors[act] : HMuted; }
            bool Held(Spot sp) => sp.move ? Controllers.StickValue(dev, sp.path).magnitude > 0.3f : Controllers.IsHeld(dev, sp.path);

            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(o.x, o.y, 0), Quaternion.identity, new Vector3(k, k, 1));
            body();
            GUI.matrix = m;
            foreach (var sp in spots)
            {
                var c = chips[sp.path];
                Line(o + sp.c * k, new Vector2(sp.side < 0 ? c.xMax : c.x, c.center.y), A(Col(sp), HubOn("map" + sp.path) ? 1 : 0.5f), HubOn("map" + sp.path) ? 5 : 3);
            }
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(o.x, o.y, 0), Quaternion.identity, new Vector3(k, k, 1));
            foreach (var sp in spots)
            {
                bool held = Held(sp);
                var face = held ? Color.white : Hex("#0A1A33");
                if (sp.size != Vector2.zero)
                {
                    var r = new Rect(sp.c.x - sp.size.x / 2, sp.c.y - sp.size.y / 2, sp.size.x, sp.size.y);
                    Fill(Grow(r, 3), Col(sp));
                    Fill(r, face);
                }
                else
                {
                    Circle(sp.c, sp.radius + 3, Col(sp));
                    Circle(sp.c, sp.radius, face);
                    if (sp.move)
                    {
                        var v = Controllers.StickValue(dev, sp.path);
                        Circle(sp.c + new Vector2(v.x, -v.y) * sp.radius * 0.45f, sp.radius * 0.55f, held ? LAmber : Hex("#24466F"));
                    }
                }
                HText(new Rect(sp.c.x - 40, sp.c.y - 14, 80, 28), sp.label, sp.radius > 0 && sp.radius < 14 ? 14 : 19, held ? TileInk : Color.white, TextAnchor.MiddleCenter, false);
            }
            GUI.matrix = m;
            foreach (var sp in spots)
            {
                var r = chips[sp.path];
                string id = "map" + sp.path;
                int act = sp.move ? -1 : map.ActionOf(sp.path);
                bool stick = sp.move && name != null && name.CStick && sp.path == "rightStick";
                string job = stick ? (name.CStickTilt ? "TILT" : "SMASH") : sp.move ? "MOVE" : act >= 0 ? ActionNames[act] : "-";
                bool press = !sp.move && MapItem(id, r);
                float f = LFocusAmt(id);
                if (sp.move) NavyPlate(r, CardLean, 0.95f); // (fixed: no edge, nothing to press)
                else CustPlate(r, f, CardLean);
                Slant(new Rect(r.x, r.y, 12, r.height), CardLean, Col(sp));
                HText(r, job, 36, Held(sp) ? LAmber : Color.white);
                if (!press) continue;
                popupPath = sp.path;
                popupName = sp.label;
                hubFocus = "job" + (act >= 0 ? act : ActionNames.Length);
                HubSfx("menu_select");
            }
        }

        // The jobs a button can have, over the picture.
        void DrawJobs()
        {
            var dev = controlsPreset == null && controlsDevice >= 0 ? GameLoop.DeviceById(controlsDevice) : null;
            if (controlsPreset == null && dev == null) { popupPath = null; return; } // (unplugged)
            var map = controlsPreset != null ? controlsPreset.map : Controllers.MapFor(dev);
            DimWindow(0.82f);
            var head = new Rect(960, 246, 500, 78);
            Slab(head, CardLean, GoldLook());
            HText(head, popupName + " BUTTON", 52, TileInk, TextAnchor.MiddleCenter, false);
            int cur = map.ActionOf(popupPath), n = ActionNames.Length;
            for (int i = 0; i <= n; i++)
            {
                string id = "job" + i;
                int act = i < n ? i : -1;
                var r = new Rect(960, 340 + i * 78, 500, 66);
                bool press = HubItem(id, r);
                CustPlate(r, LFocusAmt(id), CardLean);
                Slant(new Rect(r.x, r.y, 20, r.height), CardLean, act >= 0 ? ActionColors[act] : HMuted);
                HText(new Rect(r.x + 60, r.y, 340, r.height), act >= 0 ? ActionNames[act] : "NOTHING", 44, Color.white, TextAnchor.MiddleLeft);
                if (cur == act) CustCheck(new Rect(r.xMax - 88, r.y + 14, 60, 38));
                if (!press) continue;
                var m = map.Clone();
                m.Assign(popupPath, act);
                if (controlsPreset != null) { controlsPreset.map = m; ControlPresets.Save(); } else Controllers.SaveMap(dev, m);
                hubFocus = "map" + popupPath;
                popupPath = null;
                HubSfx("menu_select");
                return;
            }
        }

        // A controller there's no picture of.
        void DrawByPressing(InputDevice dev, PadMap map)
        {
            bool asking = remapDevice == dev;
            for (int i = 0; i < ActionNames.Length; i++)
            {
                var r = new Rect(MapX + 20, 290 + i * 78, 900, 66);
                bool now = asking && i == remapStep;
                if (now) Slab(r, CardLean, GoldLook(GoldPulse, 0.4f)); else NavyPlate(r, CardLean, 0.95f);
                Slant(new Rect(r.x, r.y, 16, r.height), CardLean, ActionColors[i]);
                HText(new Rect(r.x + 50, r.y, 300, r.height), ActionNames[i], 42, now ? TileInk : Color.white, TextAnchor.MiddleLeft, !now);
                var set = (asking ? remapMap : map).buttons[i] ?? new string[0];
                FitText(new Rect(r.x + 340, r.y, r.width - 380, r.height), now ? "PRESS ITS BUTTON" : string.Join(", ", set).ToUpperInvariant(), 38, now ? TileInk : HSilver, TextAnchor.MiddleRight, !now);
            }
            if (asking) HText(new Rect(MapX + 20, 780, 900, 60), "ESC  CANCEL", 40, HSilver);
            else if (MapButton("press", new Rect(MapX + 20, 780, 900, 84), "SET BY PRESSING BUTTONS", null, 46))
            {
                remapDevice = dev;
                remapMap = map.Clone();
                remapStep = 0;
            }
        }

        // ---------------------------------------------------------------- the keyboard

        // Keys as caps, the last one ending at `right`.
        void KeyCaps(float right, float cy, IList<string> caps, Color? edge = null)
        {
            for (int j = caps.Count - 1; j >= 0; j--)
            {
                float w = Mathf.Max(52, 28 + TextWidth(caps[j], 30));
                right -= w;
                var cap = new Rect(right, cy - 25, w, 50);
                HTex(cap, Tex(Color.white), edge ?? HSilver);
                HTex(Grow(cap, -2), Tex(Color.white), Hex("#081A33"));
                HText(cap, caps[j], 30, Color.white, TextAnchor.MiddleCenter, false);
                right -= 10;
            }
        }

        void DrawKeyboardMap()
        {
            for (int side = 0; side < 2; side++)
            {
                float x = MapX + 20 + side * 646;
                var swipe = SwipeOn(1, side * 1.5f);
                HText(new Rect(x + 10, 172, 600, 78), side == 0 ? "KEYBOARD A" : "KEYBOARD B", 58, Color.white, TextAnchor.MiddleLeft);
                SwipeEnd(swipe);
                var rows = KeyRows(side == 0 ? Controllers.LayoutA : Controllers.LayoutB);
                for (int i = 0; i < rows.Length; i++)
                {
                    var (action, color, keys) = rows[i];
                    var r = new Rect(x, 264 + i * 80, 622, 68);
                    var edge = color >= 0 ? ActionColors[color] : HSilver;
                    swipe = SwipeOn(1, 1 + side * 1.5f + i * 0.6f);
                    NavyPlate(r, CardLean, 0.95f);
                    Slant(new Rect(r.x, r.y, 14, r.height), CardLean, edge);
                    HText(new Rect(r.x + 44, r.y, 220, r.height), action, 40, Color.white, TextAnchor.MiddleLeft);
                    var caps = new List<string>();
                    foreach (var key in keys) caps.Add(KeyName(key));
                    KeyCaps(r.xMax - 26, r.center.y, caps, edge);
                    SwipeEnd(swipe);
                }
            }
            if (Controllers.Pads().Count == 0) HText(new Rect(MapX + 20, 912, MapW - 40, 50), "PLUG IN A CONTROLLER TO CHANGE ITS BUTTONS", 36, LCyan);
        }

        // ---------------------------------------------------------------- RENAME

        void StartRename()
        {
            mapName.typing = true;
            mapName.text = controlsPreset.name;
            mapName.key = 0;
        }

        // Each frame while typing (TickHub).
        void TickRename()
        {
            var (dir, a, b) = MenuInputAll();
            var kb = Keyboard.current;
            bool keys = kb != null && kb.anyKey.wasPressedThisFrame, start = false;
            foreach (var d in Controllers.Pads()) start |= Controllers.PollMenu(d).start;
            int done = TypeStep(mapName, keys, dir, a, b, start);
            if (done == 0) return;
            mapName.typing = false;
            hubFocus = "rename";
            string clean = ControlPresets.Clean(mapName.text), old = controlsPreset?.name;
            if (done < 0 || controlsPreset == null || clean.Length == 0 || clean == old) { HubSfx("menu_back", 0.6f); return; }
            var worn = new List<int>();
            for (int s = 0; s < PickFlow.MaxSeats; s++) if (PickTag(s) == old) worn.Add(s);
            controlsPreset.name = ControlPresets.UniqueName(clean, controlsPreset);
            ControlPresets.Save();
            foreach (var pl in game.players) if (pl.preset == old) pl.preset = controlsPreset.name;
            foreach (int s in worn) SetPickTag(s, controlsPreset.name); // (whoever wears it keeps it)
            game.SaveSetup();
            HubSfx("menu_select");
        }

        void DrawRename()
        {
            DimWindow(0.9f);
            var box = new Rect(790, 260, 840, 110);
            Slant(Grow(box, 3), CardLean, LAmber);
            Slant(box, CardLean, Hex("#081A33"));
            bool caret = Mathf.Repeat(Time.unscaledTime, 1) < 0.6f && mapName.text.Length < NameTags.MaxLen;
            HText(box, mapName.text + (caret ? "_" : " "), 76, Color.white);
            bool pad = UsePadGlyphs;
            if (pad) DrawTypeKeys(mapName, new Rect(790, 410, 840, 370), 38);
            if (pad) KeyLine(new Rect(790, 800, 840, 60), 36, null, ("start", "SAVE"), ("b", "RUB OUT"));
            else HText(new Rect(790, 400, 840, 60), "ENTER  SAVE     ESC  CANCEL", 36, HSilver);
        }

        // ---------------------------------------------------------------- the pictures (600 units wide)

        struct Spot
        {
            public string path, label;
            public Vector2 c;       // centre
            public Vector2 size;    // for bars (0 = round)
            public float radius;
            public int side;        // -1 its job on the left, +1 on the right
            public float chipY;     // the jobs' order down that side
            public bool move;       // a movement control (fixed)
        }

        static Spot Btn(string path, string label, float x, float y, float r, int side, float chipY) =>
            new Spot { path = path, label = label, c = new Vector2(x, y), radius = r, side = side, chipY = chipY };

        static Spot Bar(string path, string label, float x, float y, float w, float h, int side, float chipY) =>
            new Spot { path = path, label = label, c = new Vector2(x, y), size = new Vector2(w, h), side = side, chipY = chipY };

        static Spot Move(string path, float x, float y, float r, int side, float chipY) =>
            new Spot { path = path, label = "", c = new Vector2(x, y), radius = r, side = side, chipY = chipY, move = true };

        void DrawPadBody()
        {
            Color edge = A(LCyan, 1), shell = Hex("#17365F"), dark = Hex("#0A1A33");
            foreach (var x in new[] { 170f, 430f }) Circle(new Vector2(x, 250), 95, edge);
            Fill(new Rect(77, 59, 446, 196), edge);
            foreach (var x in new[] { 170f, 430f }) Circle(new Vector2(x, 250), 92, shell);
            Fill(new Rect(80, 62, 440, 190), shell);
            // the d-pad's cross
            Fill(new Rect(201, 201, 68, 22), dark, false);
            Fill(new Rect(224, 178, 22, 68), dark, false);
        }

        // One Joy-Con held sideways.
        void DrawJoyConBody(bool left)
        {
            Fill(new Rect(57, 67, 486, 176), LCyan);
            Fill(new Rect(60, 70, 480, 170), left ? Hex("#0B6E92") : Hex("#9C2F33"));
            Fill(new Rect(90, 52, 420, 20), Hex("#0A1A33")); // its rail
        }

        Spot[] PadSpots(InputDevice d)
        {
            bool nin = d != null && Controllers.IsNintendo(d), ps = d != null && !nin && Controllers.IsPlayStation(d);
            string N = nin ? "X" : ps ? "△" : "Y", E = nin ? "A" : ps ? "○" : "B", S = nin ? "B" : ps ? "×" : "A", W = nin ? "Y" : ps ? "□" : "X";
            string lb = nin ? "L" : ps ? "L1" : "LB", rb = nin ? "R" : ps ? "R1" : "RB", lt = nin ? "ZL" : ps ? "L2" : "LT", rt = nin ? "ZR" : ps ? "R2" : "RT";
            string st = nin ? "+" : ps ? "OPT" : "≡", se = nin ? "−" : ps ? "SH" : "□";
            return new[]
            {
                Bar("leftTrigger", lt, 155, 22, 110, 26, -1, 22),
                Bar("leftShoulder", lb, 155, 50, 130, 20, -1, 56),
                Btn("select", se, 262, 100, 12, -1, 96),
                Move("leftStick", 175, 142, 34, -1, 142),
                Move("dpad", 235, 212, 20, -1, 212),
                Bar("rightTrigger", rt, 445, 22, 110, 26, 1, 22),
                Bar("rightShoulder", rb, 445, 50, 130, 20, 1, 56),
                Btn("start", st, 338, 100, 12, 1, 90),
                Btn("buttonNorth", N, 427, 106, 19, 1, 124),
                Btn("buttonEast", E, 463, 142, 19, 1, 156),
                Btn("buttonSouth", S, 427, 178, 19, 1, 188),
                Btn("buttonWest", W, 391, 142, 19, 1, 220),
                Move("rightStick", 365, 212, 34, 1, 256),
            };
        }

        Spot[] JoyConSpots(bool left)
        {
            // Sideways: see Controllers.JoyConL / JoyConR for how the report bits land on each face.
            return left
                ? new[]
                {
                    Bar("button5", "SL", 170, 60, 80, 18, -1, 50),
                    Move("hat", 190, 160, 38, -1, 160),
                    Btn("button9", "−", 300, 104, 11, 1, 30),
                    Btn("button2", "▲", 410, 118, 20, 1, 110),
                    Btn("trigger", "►", 450, 158, 20, 1, 145),
                    Btn("button3", "▼", 410, 198, 20, 1, 180),
                    Btn("button4", "◄", 370, 158, 20, 1, 215),
                    Bar("button6", "SR", 430, 60, 80, 18, 1, 70),
                }
                : new[]
                {
                    Bar("button5", "SL", 170, 60, 80, 18, -1, 50),
                    Move("hat", 190, 160, 38, -1, 160),
                    Btn("button10", "+", 300, 104, 11, 1, 30),
                    Btn("button4", "Y", 410, 118, 20, 1, 110),
                    Btn("button2", "X", 450, 158, 20, 1, 145),
                    Btn("trigger", "A", 410, 198, 20, 1, 180),
                    Btn("button3", "B", 370, 158, 20, 1, 215),
                    Bar("button6", "SR", 430, 60, 80, 18, 1, 70),
                };
        }

        // A layout's rows (action, its colour in ActionColors or -1, its keys), read from the layout itself.
        static (string action, int color, Key[] keys)[] KeyRows(Controllers.KeyLayout k) => new[]
        {
            ("MOVE", -1, Concat(k.up, k.left, k.down, k.right)), ("ATTACK", 0, k.attack), ("SPECIAL", 1, k.special),
            ("JUMP", 2, k.jump), ("SHIELD", 3, k.shield), ("GRAB", 4, k.grab), ("SURGE", -1, k.amp), ("WALK", -1, k.walk),
        };

        static Key[] Concat(params Key[][] keys)
        {
            var all = new List<Key>();
            foreach (var ks in keys) all.AddRange(ks);
            return all.ToArray();
        }

        static string KeyName(Key k)
        {
            switch (k)
            {
                case Key.UpArrow: return "▲";
                case Key.DownArrow: return "▼";
                case Key.LeftArrow: return "◄";
                case Key.RightArrow: return "►";
                case Key.LeftShift: return "L SHIFT";
                case Key.RightShift: return "R SHIFT";
                case Key.Comma: return ",";
                case Key.Period: return ".";
                case Key.Slash: return "/";
                case Key.Quote: return "'";
                case Key.Semicolon: return ";";
                case Key.Space: return "SPACE";
            }
            string n = k.ToString();
            return n.StartsWith("Numpad") ? "NUM " + n.Substring(6) : n.ToUpperInvariant();
        }
    }
}
