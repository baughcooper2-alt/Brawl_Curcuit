// =============================================================================
// GameUI.Settings.cs - SETTINGS in the broadcast look: the home fighter on their podium on the left, a strip of tabs and
// slanted rows on the right.
//   DISPLAY   the window, V-sync, the frame cap, the match HUD's network, reduced motion, reduce flashes
//   QUALITY   the preset and every option under it
//   AUDIO     the volumes
//   CONTROLS  the button mapping screen, and player 1's keys
// A row's value: LEFT / RIGHT, A for the next one, or the mouse (its arrows; a volume is dragged).
// Also here: TabStrip and PageStep, shared with CUSTOMIZE and STATS.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using BrawlCircuit.Render;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float PageX = 770, PageW = 1080; // (the right-hand column of SETTINGS and STATS)
        int hubTab; // SETTINGS' open tab
        static readonly int[] SetTabIds = { 0, 1, 2, 3 };
        static readonly string[] SetTabs = { "DISPLAY", "QUALITY", "AUDIO", "CONTROLS" };
        static readonly string[] DisplayRows = { "RESOLUTION", "DISPLAY MODE", "V-SYNC", "FRAME CAP" };
        static readonly string[] VolumeNames = { "MUSIC", "SOUND EFFECTS", "HITS", "VOICES", "CROWD" };
        string rowDrag; // the volume row the mouse is dragging
        readonly Dictionary<string, float> rowEase = new Dictionary<string, float>(); // (switches and bars glide to their value)

        // ---------------------------------------------------------------- shared by the pages with tabs

        // Tabs as the strip of pages is: gold on the open one. Focusing one opens it; returns the open one.
        int TabStrip(Rect bar, string prefix, IList<int> tabs, string[] names, int open)
        {
            var swipe = SwipeOn(1, 0);
            NavyPlate(bar, CardLean);
            float w = bar.width / tabs.Count;
            for (int i = 0; i < tabs.Count; i++)
            {
                int tab = tabs[i];
                var r = new Rect(bar.x + i * w, bar.y, w, bar.height);
                string id = prefix + tab;
                HubItem(id, r);
                float f = LFocusAmt(id);
                if (HubOn(id)) open = tab;
                bool on = open == tab;
                if (on)
                {
                    var k = GoldLook(GoldPulse, 0.4f + 0.5f * f);
                    k.glint = LCalm ? 0 : LGlint(id);
                    Slab(r, CardLean, k);
                    TabFoot(r, CardLean);
                    if (f > 0.01f) Slab(Grow(r, 2), CardLean, LineLook(A(Color.white, f), 3)); // (focus: a white line round it)
                }
                else if (i > 0 && open != tabs[i - 1]) Slab(new Rect(r.x - 1, r.y, 2, r.height), CardLean, Flat(MLine));
                HText(r, names[tab], 38, on ? TileInk : Color.white, TextAnchor.MiddleCenter, !on);
            }
            SwipeEnd(swipe);
            SwipeTab(open);
            return open;
        }

        static bool IsTabId(string id) => id.StartsWith("tab") || id.StartsWith("stab") || id.StartsWith("ctab") || id.StartsWith("otab");

        // Where a direction leads on a page with tabs (`to`: the nearest box that way). Into the tabs: to the open one, as
        // focusing another would open it. Up from a tab: to this page's own name in the strip of pages. Sideways never
        // leaves the page.
        int PageStep(int from, int dx, int dy, int to)
        {
            string open = screen == Screen.HubCustom ? "ctab" + custTab : screen == Screen.HubSettings ? "tab" + hubTab : screen == Screen.HubStats ? "stab" + statsTab : screen == Screen.HubOnline ? "otab" + onlineTab : null;
            if (dx != 0 && dy != 0) return to;
            string id = hubSpots[from].id, dest = to >= 0 ? hubSpots[to].id : "";
            int page = hubSpots.FindIndex(s => s.id == NavHere);
            if (screen == Screen.HubControls)
            {
                int list = hubSpots.FindIndex(s => s.id == "ml" + MapOpen());
                bool inList = id.StartsWith("ml"), toList = dest.StartsWith("ml");
                if (popupPath != null) return dest.StartsWith("job") ? to : -1;
                if (IsNavId(id)) return dy > 0 ? list : IsNavId(dest) ? to : -1;
                if (dx == 0) return dy < 0 && (to < 0 || IsNavId(dest)) ? page : toList == inList && !IsNavId(dest) ? to : -1;
                if (inList) return dx < 0 ? -1 : to >= 0 && !toList && !IsNavId(dest) ? to : hubSpots.FindIndex(s => !IsNavId(s.id) && !s.id.StartsWith("ml"));
                // across the picture: RENAME to DELETE, a job to the one level with it on the other side
                if (id == "rename" && dx > 0) return hubSpots.FindIndex(s => s.id == "delete");
                if (id == "delete") return dx < 0 ? hubSpots.FindIndex(s => s.id == "rename") : -1;
                if (id.StartsWith("map"))
                {
                    int over = -1;
                    for (int i = 0; i < hubSpots.Count; i++)
                        if (hubSpots[i].id.StartsWith("map") && (hubSpots[i].r.x - hubSpots[from].r.x) * dx > 100
                            && (over < 0 || Mathf.Abs(hubSpots[i].r.y - hubSpots[from].r.y) < Mathf.Abs(hubSpots[over].r.y - hubSpots[from].r.y))) over = i;
                    return over >= 0 || dx > 0 ? over : list;
                }
                return dx < 0 && (to < 0 || IsNavId(dest) || toList) ? list : IsNavId(dest) ? -1 : to;
            }
            if (screen == Screen.HubPlay || screen == Screen.HubTraining)
                return IsNavId(id) == IsNavId(dest) ? to : dx != 0 ? -1 : dy < 0 && to >= 0 ? page : to;
            if (pickRules && dx != 0) // (the rules' buttons, drawn last, left to right)
            {
                bool Button(int i) => i >= 0 && i < hubSpots.Count && (hubSpots[i].id == "ruNew" || hubSpots[i].id == "ruDelete" || hubSpots[i].id == "ruDone");
                return Button(from) && Button(from + dx) ? from + dx : -1;
            }
            if (screen == Screen.HubSocial) return dy < 0 && IsNavId(dest) && !IsNavId(id) ? page : dx != 0 && IsNavId(id) != IsNavId(dest) ? -1 : to;
            if (open == null) return to;
            if (dx != 0)
            {
                if (IsNavId(id)) return IsNavId(dest) ? to : -1;
                if (screen == Screen.HubCustom) return CustAcross(from, dx, to); // (GameUI.Custom.cs)
                if (!IsTabId(id)) return screen == Screen.HubOnline && !IsNavId(dest) && !IsTabId(dest) ? to : -1; // (ONLINE's modes are side by side)
                int next = from + dx; // (the tabs are drawn left to right)
                return next >= 0 && next < hubSpots.Count && IsTabId(hubSpots[next].id) ? next : -1;
            }
            if (dy < 0 && IsTabId(id)) return page;
            if (IsTabId(id) && dest.StartsWith("cf")) return -1; // (INFO has nothing to press: DOWN isn't the roster)
            bool fromNav = dy > 0 && IsNavId(id) && !dest.StartsWith("cf");
            if (fromNav || (!IsTabId(id) && IsTabId(dest))) return hubSpots.FindIndex(s => s.id == open);
            return to;
        }

        // Which way a pressed row steps: A or ENTER the next value; a click on its left arrow the one before.
        int RowPress(bool press, float middle) => !press ? 0 : hubMouse && Event.current.mousePosition.x < middle && Event.current.mousePosition.x > middle - 300 ? -1 : 1;

        float Eased(string id, float to)
        {
            if (LCalm || !rowEase.TryGetValue(id, out var v)) v = to;
            if (Event.current.type == EventType.Repaint) rowEase[id] = v = Mathf.Lerp(v, to, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            return v;
        }

        // ---------------------------------------------------------------- SETTINGS

        void DrawHubSettings()
        {
            hubTab = TabStrip(new Rect(PageX, 176, PageW, 68), "tab", SetTabIds, SetTabs, hubTab);
            switch (hubTab)
            {
                case 0: DrawDisplayRows(); break;
                case 1: DrawQualityRows(); break;
                case 2: DrawAudioRows(); break;
                default: DrawControlRows(); break;
            }
        }

        static Rect SetRow(int i) => new Rect(PageX + 10, 280 + i * 108, PageW - 20, 90);

        static string RowIcon(string name) =>
            name == "DISPLAY MODE" ? "graphics" : name == "RESOLUTION" ? "resolution" : name == "V-SYNC" ? "v-sync" : "settings";

        void GfxRowAt(int i, Rect r, string icon)
        {
            var row = gfxRows[i];
            string v = row.value(Gfx.Current);
            int d = SettingRow("gfx" + i, r, icon, row.name, v, v == "ON" ? 1 : v == "OFF" && row.name != "FRAME CAP" ? 0 : -1);
            if (d == 0) return;
            var c = Gfx.Current.Clone();
            row.step(c, d);
            Gfx.Set(c);
        }

        void DrawDisplayRows()
        {
            gfxRows ??= BuildGfxRows();
            int n = 0;
            Rect Row(int i) => new Rect(PageX + 10, 272 + i * 93, PageW - 20, 80); // (seven of them: a little closer than the other tabs')
            for (int i = 0; i < gfxRows.Count; i++)
                if (Array.IndexOf(DisplayRows, gfxRows[i].name) >= 0) GfxRowAt(i, Row(n++), RowIcon(gfxRows[i].name));
            // the match HUD's broadcast network (GameUI.HubHud.cs)
            int nd = SettingRow("network", Row(n++), "lightning", "MATCH HUD", HudNetworkNames[HudNetworkIndex]);
            if (nd != 0) SetHudNetwork(HudNetworkIndex + nd);
            if (SettingRow("flashes", Row(n + 1), "lightning", "REDUCE FLASHES", OnOff(game.reducedFlashes), game.reducedFlashes ? 1 : 0) != 0) game.SetReducedFlashes(!game.reducedFlashes);
            if (SettingRow("calm", Row(n), "layers", "REDUCED MOTION", OnOff(game.reducedMotion), game.reducedMotion ? 1 : 0) != 0) game.SetReducedMotion(!game.reducedMotion);
        }

        // Every option the presets set. (SELECT BACKGROUND belongs to the old character select: not here.)
        void DrawQualityRows()
        {
            gfxRows ??= BuildGfxRows();
            float y = 272;
            for (int i = 0; i < gfxRows.Count; i++)
            {
                if (gfxRows[i].name == "SELECT BACKGROUND" || Array.IndexOf(DisplayRows, gfxRows[i].name) >= 0) continue;
                bool preset = gfxRows[i].name == "PRESET";
                GfxRowAt(i, new Rect(PageX + 10, y, PageW - 20, preset ? 70 : 48), null);
                y += preset ? 84 : 57;
            }
        }

        void DrawAudioRows()
        {
            for (int i = 0; i < VolumeNames.Length; i++)
            {
                float v = Volume(i);
                int d = SettingRow("vol" + i, SetRow(i), "audio", VolumeNames[i], Mathf.RoundToInt(v * 100) + "%", -1, v, out float slid);
                float to = slid >= 0 ? slid : v + d * 0.05f;
                if (d != 0 || slid >= 0) to = Mathf.Clamp01(Mathf.Round(to * 20) / 20);
                if (Mathf.Abs(to - v) < 0.001f) continue;
                Nudge(i, to - v); // (heard at once, and kept)
                if (slid >= 0) HubMoveSfx();
            }
        }

        void DrawControlRows()
        {
            const string id = "mapping";
            var r = SetRow(0);
            var swipe = SwipeOn(1, SwipeTurn(r), true);
            bool press = HubItem(id, r);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.012f, f) * HubSquish(id), () =>
            {
                RowPlate(r, f, "controls", "BUTTON MAPPING");
                Arrow(new Vector2(r.xMax - 60, r.center.y), 38, 1, f);
            });
            SwipeEnd(swipe);
            if (press) { HubSfx("menu_select"); OpenControls(Screen.HubSettings); }

            // player 1's keys, as the game reads them
            var k = Controllers.LayoutA;
            (string what, Key[] keys)[] rows =
            {
                ("MOVE", new[] { k.up[0], k.left[0], k.down[0], k.right[0] }), ("JUMP", k.jump), ("ATTACK", k.attack), ("SPECIAL", k.special), ("SMASH", null),
                ("SHIELD", k.shield), ("GRAB", k.grab), ("SURGE", k.amp), ("WALK", k.walk),
            };
            swipe = SwipeOn(1, 2, true);
            HText(new Rect(PageX + 24, 392, 700, 60), "PLAYER 1 KEYBOARD", 44, MGold, TextAnchor.MiddleLeft);
            SwipeEnd(swipe);
            for (int i = 0; i < rows.Length; i++)
            {
                float cw = (PageW - 40) / 2;
                var c = new Rect(PageX + 10 + i / 5 * (cw + 20), 460 + i % 5 * 92, cw, 76);
                swipe = SwipeOn(1, SwipeTurn(c), true);
                NavyPlate(c, CardLean, 0.96f);
                HText(new Rect(c.x + 30, c.y, 200, c.height), rows[i].what, 42, Color.white, TextAnchor.MiddleLeft);
                var caps = new List<string>();
                if (rows[i].keys == null) caps.Add("ARROWS"); else foreach (var key in rows[i].keys) caps.Add(KeyName(key));
                KeyCaps(c.xMax - 30, c.center.y, caps); // (GameUI.Controls.cs)
                SwipeEnd(swipe);
            }
        }

        void RowPlate(Rect r, float f, string icon, string name)
        {
            CustPlate(r, f, CardLean);
            float tx = r.x + 34;
            if (icon != null)
            {
                var block = new Rect(r.x, r.y, 112, r.height);
                Slab(block, CardLean, f > 0.5f ? GoldLook(GoldPulse) : BlockLook);
                HTex(new Rect(block.center.x - 26, block.center.y - 26, 52, 52), KitIcon(icon, true), Color.Lerp(Color.white, TileInk, f), ScaleMode.ScaleToFit);
                tx = r.x + 146;
            }
            PlateArrows(r, CardLean, f, Mathf.Min(54, r.height * 0.62f), r.center.y);
            HText(new Rect(tx, r.y, 480, r.height), name, Mathf.RoundToInt(Mathf.Clamp(r.height * 0.6f, 32, 50)), Color.white, TextAnchor.MiddleLeft);
        }

        static Look PipLook(Color top, Color mid, Color low, float a) => new Look { top = A(top, a), mid = A(mid, a), low = A(low, a) };

        int SettingRow(string id, Rect r, string icon, string name, string value, int toggle = -1) => SettingRow(id, r, icon, name, value, toggle, -1, out _);

        // A row: its name, then < VALUE >, a switch (`toggle` 0 / 1) or a volume bar (`fill` 0..1; `slid`: where the mouse
        // put it, else -1). Returns -1 / 0 / +1, the way it was stepped.
        int SettingRow(string id, Rect r, string icon, string name, string value, int toggle, float fill, out float slid)
        {
            slid = -1;
            var swipe = SwipeOn(1, SwipeTurn(r), true);
            bool press = HubItem(id, r, true);
            int d = HubSideOf(id);
            float f = LFocusAmt(id), vw = 440, vx = r.xMax - vw - 26;
            const int pips = 20;
            const float step = 16.5f;
            if (fill >= 0)
            {
                var m = Mouse.current;
                float mx = Event.current.mousePosition.x;
                if (press && hubMouse && mx > vx - 20) rowDrag = id;
                if (rowDrag == id && Event.current.type == EventType.Repaint)
                {
                    if (m != null && (m.leftButton.isPressed || press)) slid = Mathf.Clamp01((mx - vx) / (pips * step));
                    if (m == null || !m.leftButton.isPressed) rowDrag = null;
                }
            }
            else if (d == 0) d = RowPress(press, vx + vw / 2);

            int size = Mathf.RoundToInt(Mathf.Clamp(r.height * 0.52f, 32, 46));
            ScaledAbout(r.center, Mathf.Lerp(1, 1.012f, f) * HubSquish(id), () =>
            {
                RowPlate(r, f, icon, name);
                if (fill >= 0)
                {
                    float shown = Eased(id, fill) * pips;
                    for (int i = 0; i < pips; i++)
                    {
                        var p = new Rect(vx + i * step, r.center.y - 21, step - 4, 42);
                        float full = Mathf.Clamp01(shown - i);
                        Slab(p, CardLean, Flat(Hex("#17294A")));
                        if (full > 0) Slab(p, CardLean, f > 0.5f ? PipLook(MGoldPale, MGold, MGoldLow, full) : PipLook(Hex("#8CCBEC"), Hex("#3E8FD0"), Hex("#2668A8"), full));
                    }
                    HText(new Rect(vx + pips * step, r.y, vw - pips * step, r.height), value, size, Color.white, TextAnchor.MiddleRight);
                }
                else if (toggle >= 0)
                {
                    float h = Mathf.Min(46, r.height - 14), on = Eased(id, toggle);
                    var track = new Rect(vx + vw - 130, r.center.y - h / 2, 124, h);
                    Slab(track, CardLean, NavyLook());
                    if (on > 0.01f) { var k = GoldLook(GoldPulse * f); k.top.a = k.mid.a = k.low.a = k.edge.a = on; Slab(track, CardLean, k); }
                    Slab(new Rect(track.x + 5 + on * 60, track.y + 5, 54, h - 10), CardLean, Flat(Color.Lerp(Hex("#7E9BBC"), Color.white, on)));
                    HText(new Rect(vx, r.y, vw - 156, r.height), value, size, toggle == 1 ? Color.white : HSilver, TextAnchor.MiddleRight);
                }
                else
                {
                    float ah = Mathf.Min(34, r.height * 0.62f);
                    Arrow(new Vector2(vx + 20, r.center.y), ah, -1, f);
                    FitText(new Rect(vx + 46, r.y, vw - 92, r.height), value, size, Color.white, TextAnchor.MiddleCenter);
                    Arrow(new Vector2(vx + vw - 20, r.center.y), ah, 1, f);
                }
            });
            SwipeEnd(swipe);
            if (d != 0) HubSfx(toggle == 1 ? "toggle_off" : toggle == 0 ? "toggle_on" : "slide", 0.7f);
            return d;
        }
    }
}
