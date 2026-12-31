// =============================================================================
// GameUI.Hub.cs - the controller-first menus, built from the owner's UI kit (StreamingAssets/ui/kit, installed by
// tools/ui/hub_assets.py): MAIN MENU and its pages PLAY, ONLINE, CUSTOMIZE, SETTINGS, STATS, TRAINING, and the
// character select (GameUI.HubSelect.cs). The kit's sprites are stacked on its 1920 x 1080 canvas (fitted to the
// screen, letterboxed), with every word drawn live in its Barlow Condensed fonts.
//
//   * Something is always focused. The stick / d-pad (or the arrow keys / WASD) moves the focus to the nearest box in
//     that direction (Sim/UI/FocusNav.cs), A / Enter presses it, B / Esc goes back. There is no pointer: the mouse
//     cursor only appears once the mouse itself moves (hovering then moves the focus, a click presses), and hides again
//     as soon as a controller or a key is used.
//   * Sounds (synthesised by tools/ui/hub_assets.py, StreamingAssets/sounds/ui): a glassy blip to move and a rising
//     chime to select on the main menu and its pages; wooden pops on the character select.
//   * F1 opens QUICK PLAY (the testing panel, not named on screen); F1 there comes back here.
// The pages are GameUI.HubPages.cs; the match's broadcast HUD is GameUI.HubHud.cs; the stats are kept here.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float HW = 1920, HH = 1080;
        // the kit's colours (asset-manifest.json)
        static readonly Color HNavy = Hex("#071B3B"), HSilver = Hex("#B4C7E9"), HCyan = Hex("#36EDFF"), HGold = Hex("#FFC52D"),
                              HP1 = Hex("#FF334E"), HP2 = Hex("#23B9FF"), HReady = Hex("#67E533"), HMuted = Hex("#7D92B1"),
                              HLime = Hex("#9AFF20"), HCoral = Hex("#FF686C"), HViolet = Hex("#BA76F4");

        static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;
        static bool IsHub(Screen s) => s >= Screen.HubMain;

        // ---------------------------------------------------------------- the canvas, sprites, text

        void HubCanvas()
        {
            float k = Mathf.Min(UnityEngine.Screen.width / HW, UnityEngine.Screen.height / HH);
            var o = new Vector3((UnityEngine.Screen.width - HW * k) / 2, (UnityEngine.Screen.height - HH * k) / 2, 0);
            GUI.matrix = Matrix4x4.TRS(o, Quaternion.identity, new Vector3(k, k, 1));
        }

        readonly Dictionary<string, Texture2D> kitTex = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, GUIStyle> kitSlices = new Dictionary<string, GUIStyle>();

        // A kit picture by its path under ui/kit ("components/button-main-idle.png"); null (and a warning once) if missing.
        Texture2D Kit(string rel)
        {
            if (kitTex.TryGetValue(rel, out var t)) return t;
            string path = Path.Combine(Application.streamingAssetsPath, "ui", "kit", rel);
            t = null;
            try
            {
                if (File.Exists(path))
                {
                    t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
                    if (!t.LoadImage(File.ReadAllBytes(path))) t = null;
                }
            }
            catch (Exception e) { Debug.LogWarning("[BrawlCircuit] UI kit picture failed to load: " + path + " - " + e.Message); }
            if (t == null) Debug.LogWarning("[BrawlCircuit] Missing UI kit picture " + path + " (tools/ui/hub_assets.py installs the kit)");
            kitTex[rel] = t;
            return t;
        }

        Texture2D KitComp(string name) => Kit("components/" + name + ".png");
        Texture2D KitIcon(string name, bool white = false) => Kit("icons/" + name + (white ? "-white" : "-color") + ".png");
        // the kit names the monkey koko; his id is still duddud
        static string KitId(string id) => id == "duddud" ? "koko" : id;
        Texture2D HubPortrait(string id) => Kit("portraits/" + KitId(id) + ".png");

        // A picture stretched to `r`, tinted.
        static void HTex(Rect r, Texture t, Color c, ScaleMode mode = ScaleMode.StretchToFill)
        {
            if (t == null || Event.current.type != EventType.Repaint) return;
            var o = GUI.color;
            GUI.color = new Color(c.r * o.r, c.g * o.g, c.b * o.b, c.a * o.a);
            GUI.DrawTexture(r, t, mode, true);
            GUI.color = o;
        }

        void KitDraw(Rect r, string comp, Color? tint = null, ScaleMode mode = ScaleMode.StretchToFill) => HTex(r, KitComp(comp), tint ?? Color.white, mode);

        // A nine-slice component (the kit's 48 px borders) stretched to `r`, its corners kept. `scale` shrinks the borders
        // for small boxes (the canvas draws them 1:1).
        void KitSlice(Rect r, string comp, float scale = 1, Color? tint = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            var t = KitComp(comp);
            if (t == null) return;
            if (!kitSlices.TryGetValue(comp, out var st)) kitSlices[comp] = st = new GUIStyle { normal = { background = t }, border = new RectOffset(48, 48, 48, 48) };
            if (scale != 1)
            {
                // GUIStyle draws borders at their texture size: scale the GUI about r's corner instead
                var m = GUI.matrix;
                GUI.matrix = m * Matrix4x4.Translate(new Vector3(r.x, r.y, 0)) * Matrix4x4.Scale(new Vector3(scale, scale, 1));
                var c0 = GUI.color;
                if (tint.HasValue) GUI.color = tint.Value;
                st.Draw(new Rect(0, 0, r.width / scale, r.height / scale), false, false, false, false);
                GUI.color = c0;
                GUI.matrix = m;
                return;
            }
            var c = GUI.color;
            if (tint.HasValue) GUI.color = tint.Value;
            st.Draw(r, false, false, false, false);
            GUI.color = c;
        }

        static Rect Grow(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + by * 2, r.height + by * 2);
        static float Pulse => 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5);

        static Font kitHead, kitBody;
        readonly Dictionary<int, GUIStyle> hFonts = new Dictionary<int, GUIStyle>();

        GUIStyle HFont(int size, TextAnchor a, bool body = false)
        {
            if (kitHead == null) kitHead = Resources.Load<Font>("BrawlCircuit/Fonts/BarlowCondensed-ExtraBoldItalic");
            if (kitBody == null) kitBody = Resources.Load<Font>("BrawlCircuit/Fonts/BarlowCondensed-SemiBold");
            int key = (size * 16 + (int)a) * 2 + (body ? 1 : 0);
            if (!hFonts.TryGetValue(key, out var st))
                hFonts[key] = st = new GUIStyle
                {
                    font = body ? kitBody ?? kitHead : kitHead, fontSize = size, alignment = a, clipping = TextClipping.Overflow,
                    wordWrap = body, normal = { textColor = Color.white },
                };
            return st;
        }

        // Heading / label type (ExtraBoldItalic) with a soft drop shadow.
        void HText(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool shadow = true)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(s)) return;
            var st = HFont(size, a);
            if (shadow)
            {
                float d = Mathf.Max(2, size * 0.05f);
                TextColor(st, new Color(0, 0.02f, 0.08f, 0.6f * c.a));
                GUI.Label(new Rect(r.x + d * 0.6f, r.y + d, r.width, r.height), s, st);
            }
            TextColor(st, c);
            GUI.Label(r, s, st);
            TextColor(st, Color.white);
        }

        // Body type (SemiBold), wrapping.
        void HBody(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(s)) return;
            var st = HFont(size, a, true);
            TextColor(st, c);
            GUI.Label(r, s, st);
            TextColor(st, Color.white);
        }

        // ---------------------------------------------------------------- sounds

        void HubSfx(string name, float vol = 0.8f) => game.PlayUi("ui/" + name, vol);
        void HubMoveSfx() => HubSfx(screen == Screen.HubPick ? "pick_move" : "menu_move", 0.55f);

        // ---------------------------------------------------------------- focus

        struct HubSpot { public string id; public Rect r; public bool side; }
        readonly List<HubSpot> hubSpots = new List<HubSpot>(); // the boxes the last repaint drew (input moves between them)
        readonly Dictionary<Screen, string> hubMem = new Dictionary<Screen, string>();
        bool hubModal; // a card is up over the page: only its own buttons (their ids start "modal")
        string hubFocus, hubPress, hubHover, hubSideId, hubPressedId;
        int hubSide, hubTickFrame = -10;
        float hubPressedAt = -9;
        bool hubMouse, hubMouseInit, hubLastKeys = true;
        InputDevice hubLastPad; // the controller that pressed A last (hubLastKeys: the keyboard or mouse did)
        Vector2 hubMousePx;

        // A box the focus can land on. Returns true (once) when it's pressed. `side`: LEFT / RIGHT change its value
        // (HubSideOf) instead of moving the focus.
        bool HubItem(string id, Rect r, bool side = false)
        {
            var e = Event.current;
            if (e.type != EventType.Repaint) return false;
            if (hubModal && !id.StartsWith("modal")) return false;
            hubSpots.Add(new HubSpot { id = id, r = r, side = side });
            if (hubMouse && r.Contains(e.mousePosition + new Vector2(swipeShift, 0)))
            {
                hubHover = id;
                if (hubFocus != id) { hubFocus = id; HubMoveSfx(); }
            }
            if (hubPress != id) return false;
            hubPress = null;
            hubPressedId = id;
            hubPressedAt = Time.unscaledTime;
            return true;
        }

        bool HubOn(string id) => hubFocus == id;

        // The prompts show a controller's buttons only while a controller is the thing being used: the device that last
        // pressed something wins (0 nothing yet: a controller if one is plugged in).
        int hubLastInput;
        bool UsePadGlyphs => Controllers.Pads().Count > 0 && hubLastInput != 2;

        void TrackInputDevice()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if ((kb != null && kb.anyKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame)) hubLastInput = 2;
            foreach (var d in Controllers.Pads())
            {
                var m = Controllers.PollMenu(d);
                if (m.confirm || m.back || m.start || m.stagePrev || m.stageNext || m.stick.sqrMagnitude > 0.4f) { hubLastInput = 1; hintPad = d; }
            }
        }
        static bool IsNavId(string id) => id != null && id.StartsWith("nav");

        // The press feedback: a quick squeeze (1 = none).
        // A press: down to 0.95 over 0.08 s, then back over 0.13 s (the asset pack's spec).
        float HubSquish(string id)
        {
            if (hubPressedId != id || game.reducedMotion) return 1;
            float t = Time.unscaledTime - hubPressedAt;
            if (t < 0.08f) return 1 - 0.05f * EaseOutCubic(t / 0.08f);
            if (t < 0.21f) return 0.95f + 0.05f * EaseOutCubic((t - 0.08f) / 0.13f);
            return 1;
        }

        // LEFT / RIGHT on a `side` box: -1 / +1 once, else 0.
        int HubSideOf(string id)
        {
            if (hubSideId != id || Event.current.type != EventType.Repaint) return 0;
            int s = hubSide;
            hubSide = 0;
            hubSideId = null;
            return s;
        }

        // The screen change's start (unscaled seconds) and way (1 deeper, -1 back): the new screen slides in from that side
        // and fades up out of the stadium (DrawHub).
        float hubGoT = -10;
        int hubGoDir = 1;
        const float HubSlide = 0.30f, HubSlideX = 32; // (Menu_Motion_Spec.json: panelSlide, panelOffsetPx)

        void HubGo(Screen s, int dir = 1)
        {
            if (s != screen) { hubGoT = Time.unscaledTime; hubGoDir = dir; }
            if (screen == Screen.HubCustom && s != screen) LeaveCustom(); // (an unapplied colour doesn't stay: GameUI.Lobby.cs)
            if (screen == Screen.HubSocial && s != screen) ProfCancel(); // (nor does an unapplied banner)
            // (a nav tab isn't remembered as a screen's focus: it was pressed to leave, and ENTER on coming back would
            // press it again and jump to that tab)
            hubMem[screen] = IsNavId(hubFocus) ? null : hubFocus;
            screen = s;
            hubFocus = hubMem.TryGetValue(s, out var f) && !IsNavId(f) ? f : null;
            hubPress = hubSideId = null;
            hubSide = 0;
            hubSpots.Clear();
        }

        void HubBack()
        {
            switch (screen)
            {
                case Screen.HubMain when hubModal: LessonAnswered(); HubSfx("menu_back", 0.6f); return;
                case Screen.HubMain: return; // (the main menu is the top)
                case Screen.HubSettings when hubFocus == null || !hubFocus.StartsWith("tab"):
                    hubFocus = "tab" + hubTab; // (B in the settings panel: back to its tab first)
                    HubSfx("menu_back", 0.6f);
                    return;
                case Screen.HubStats when RepCard: CloseReplayCard(); HubSfx("menu_back", 0.6f); return;
                case Screen.HubArcade when ArcBack(): return;
                case Screen.HubOnline when OnlineBackStep(): HubSfx("menu_back", 0.6f); return;
                case Screen.HubStory when StoryBack(): return;
                case Screen.HubStory: HubGo(Screen.HubPlay, -1); break;
                case Screen.HubArcade: case Screen.HubHomeRun: HubGo(Screen.HubTraining, -1); break;
                case Screen.HubControls: ControlsBack(); HubSfx("menu_back", 0.6f); return;
                case Screen.HubPick when pickRules: ClosePickRules(); HubSfx("menu_back", 0.6f); return;
                case Screen.HubPick: HubGo(pickBack, -1); break;
                default: HubGo(Screen.HubMain, -1); break;
            }
            HubSfx(screen == Screen.HubPick ? "pick_back" : "menu_back", 0.6f);
        }

        // Each frame on a hub screen (from StartPressedOnPad). True: start the match.
        bool TickHub()
        {
            if (Time.frameCount - hubTickFrame > 2) HubResume(); // (back from a match or another screen)
            hubTickFrame = Time.frameCount;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var p = mouse.position.ReadValue();
                if (!hubMouseInit) { hubMousePx = p; hubMouseInit = true; }
                else if ((p - hubMousePx).sqrMagnitude > 16) { hubMouse = true; hubMousePx = p; }
            }
            TrackInputDevice();
            if (kb != null && kb.f1Key.wasPressedThisFrame) { HubLeave(); OpenQuick(); return false; }
            HubPedestals();
            if (screen == Screen.HubPick && !pickRules) return TickPick(); // (its rules, open, work as a page does)
            if (screen == Screen.HubControls && mapName.typing) { TickRename(); return false; } // (letters are for the name)
            if (screen == Screen.HubOnline && netTyped != Typed.Nothing) { TickOnlineTyping(); return false; }

            var (dir, confirm, back) = MenuInputAll();
            if (dir != Vector2Int.zero || confirm || back) hubMouse = false;
            // who pressed A last: they're player 1 on the character select
            foreach (var d in Controllers.Pads()) if (Controllers.PollMenu(d).confirm) { hubLastPad = d; hubLastKeys = false; }
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) hubLastKeys = true;
            if (mouse != null && hubMouse)
            {
                if (mouse.leftButton.wasPressedThisFrame && hubHover != null) { hubFocus = hubHover; confirm = true; hubLastKeys = true; }
                if (mouse.rightButton.wasPressedThisFrame) back = true;
            }
            if (back) { HubBack(); return false; }
            if (NavBumpers()) return false; // (GameUI.Lobby.cs)
            // nothing focused yet (a fresh screen): the first press of a direction or ENTER lands on the screen's first box
            // (not a nav tab) instead of doing nothing, or pressing something unseen
            if (hubFocus == null && (dir != Vector2Int.zero || confirm))
            {
                int fi = hubSpots.FindIndex(sp => !IsNavId(sp.id));
                if (fi < 0 && hubSpots.Count > 0) fi = 0;
                if (fi >= 0) { hubFocus = hubSpots[fi].id; HubMoveSfx(); }
                return false;
            }
            int cur = hubSpots.FindIndex(s => s.id == hubFocus);
            if (dir != Vector2Int.zero && cur >= 0)
            {
                if (hubSpots[cur].side && dir.x != 0 && dir.y == 0)
                {
                    hubSide = dir.x;
                    hubSideId = hubFocus;
                }
                else
                {
                    var items = new List<FocusNav.Item>(hubSpots.Count);
                    foreach (var s in hubSpots) items.Add(new FocusNav.Item(s.r.x, s.r.y, s.r.width, s.r.height));
                    int to = FocusNav.Step(items, cur, dir.x, -dir.y);
                    to = PageStep(cur, dir.x, -dir.y, to); // (GameUI.Settings.cs)
                    if (to >= 0) { hubFocus = hubSpots[to].id; HubMoveSfx(); }
                }
            }
            if (confirm && hubFocus != null) hubPress = hubFocus;
            return false;
        }

        // Coming back to a hub screen from elsewhere: nothing half-pressed, the character select's players unready.
        void HubResume()
        {
            hubPress = hubSideId = null;
            hubSide = 0;
            if (pickRules) ClosePickRules();
            if (pick != null) foreach (var s in pick.seats) s.ready = false;
        }

        // Leaving the hub screens (a match, QUICK PLAY): the 3D pedestals go.
        internal void HubLeave()
        {
            LeaveCustomKo();
            pedestals?.Destroy();
            pedestals = null;
            menuWorld?.Destroy();
            menuWorld = null;
        }

        // The menus' 3D arena (View/MenuWorld.cs), up under every hub screen; null if it couldn't be built (then the
        // stadium picture and the pedestals' own pictures, as before).
        View.MenuWorld menuWorld;
        bool menuWorldBroken;

        // The arena's framing for this screen.
        View.MenuWorld.Shot WorldShot()
        {
            if (hubTitle && screen == Screen.HubMain) return View.MenuWorld.Shot.Title;
            switch (screen)
            {
                case Screen.HubMain: return View.MenuWorld.Shot.Home;
                case Screen.HubPick: return PickMany ? View.MenuWorld.Shot.Four : View.MenuWorld.Shot.Versus;
                case Screen.HubCustom: return View.MenuWorld.Shot.Customize;
                default: return View.MenuWorld.Shot.Page;
            }
        }

        // The fighter this screen features (their environment lights the arena, their particles float round them):
        // home's fighter, the one in CUSTOMIZE, P1's pick on the solo select; none (the default look) elsewhere.
        void WorldFeature(out string id, out View.MenuWorld.Spot spot)
        {
            id = null;
            spot = View.MenuWorld.Spot.Home;
            if (hubTitle && screen == Screen.HubMain) return;
            if (screen == Screen.HubMain) id = HomeFighter();
            else if (screen == Screen.HubCustom) { id = customId; spot = View.MenuWorld.Spot.Workshop; }
            else if (screen == Screen.HubPick && pick != null && PickSolo) { id = pick.seats[0].pick; spot = View.MenuWorld.Spot.TitleLeft; }
        }

        // Where pedestal `slot` stands in the arena on this screen (GameUI.Lobby.cs / HubSelect.cs use these slots).
        View.MenuWorld.Spot WorldSpot(int slot)
        {
            switch (slot)
            {
                case 0: return View.MenuWorld.Spot.TitleLeft;
                case 1: return View.MenuWorld.Spot.TitleRight;
                case 6: return View.MenuWorld.Spot.AddedLeft; // (the select's players 3 and 4: PedSlot)
                case 7: return View.MenuWorld.Spot.AddedRight;
                case 2: return View.MenuWorld.Spot.Home;
                case 3: return View.MenuWorld.Spot.TitleLeft;
                case 4: return View.MenuWorld.Spot.TitleRight;
                default: return View.MenuWorld.Spot.Workshop;
            }
        }

        PedestalStage pedestals;

        // The 3D fighters on the character select's pedestals and CUSTOMIZE's preview, only while those screens are up.
        void HubPedestals()
        {
            bool want = IsHub(screen) && game.StartingFor < 0 && vsAt < 0; // (not under the VS screen)
            if (!want) { HubLeave(); return; }
            if (menuWorld == null && !menuWorldBroken)
            {
                try { menuWorld = new View.MenuWorld(game.transform) { Blend = LCameraBlend }; }
                catch (Exception e) { menuWorldBroken = true; Debug.LogWarning("[BrawlCircuit] Menu arena turned off: " + e); menuWorld = null; }
                pedestals?.Destroy();
                pedestals = null;
            }
            if (pedestals == null) pedestals = menuWorld != null ? new PedestalStage(game.transform, menuWorld) : new PedestalStage(game.transform);
            pedestals.Update(Time.unscaledTime, Time.unscaledDeltaTime);
            TickKoShow();
            pedestals.calm = LCalm;
            if (menuWorld != null)
            {
                menuWorld.Added = screen == Screen.HubPick && pick != null ? pick.Count - 2 : 0;
                menuWorld.Go(WorldShot());
                WorldFeature(out var fid, out var fspot);
                // (a fighter's own room only in CUSTOMIZE; everywhere else the main arena)
                menuWorld.SetEnvironment(fid != null ? View.MenuEnvironments.For(fid) : View.MenuEnvironments.Default, fspot,
                                         fid != null && screen == Screen.HubCustom);
                menuWorld.Update(Time.unscaledTime, Time.unscaledDeltaTime, LCalm);
            }
        }

        // The fighter beside a page's column: STATS' most played one, else home's.
        void DrawPageFighter()
        {
            string who = screen == Screen.HubStats && statsTop != null ? statsTop : OnlineRoom ? OnlineTeam()[0] : screen == Screen.HubArcade || screen == Screen.HubHomeRun ? ModeFighter() : HomeFighter();
            if (who == null) return;
            LPreview(3, who, 1, new Rect(40, 240, 660, 800), 0);
            LFidget(3, who);
        }

        // ---------------------------------------------------------------- drawing

        void DrawHub()
        {
            var keep = GUI.matrix;
            var e = Event.current;
            if (e.type == EventType.Repaint) { hubSpots.Clear(); hubHover = null; }
            GUI.matrix = Matrix4x4.identity;
            // the stadium, covering the whole screen (the canvas inside it is letterboxed)
            if (e.type == EventType.Repaint)
            {
                var bg = menuWorld != null ? null : Kit("backgrounds/menu-stadium.png"); // (the 3D arena: nothing over it)
                if (menuWorld != null) { }
                else if (bg != null)
                {
                    var framed = LBgRect(); // (each screen's framing of the stadium, blended: GameUI.Lobby.cs)
                    GUI.DrawTexture(framed, bg, ScaleMode.ScaleAndCrop, false);
                    DrawStadiumMotion(framed, bg.width, bg.height); // (GameUI.Motion.cs)
                }
                else GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), Tex(HNavy));
            }
            HubCanvas();
            hubModal = LessonOffer || ArcPanel || StoryLost || RepCard || OnlineModal;
            // the screen change: the page slides the last HubSlideX px in (eased out) while the stadium over it fades away
            float u = Mathf.Clamp01((Time.unscaledTime - hubGoT) / HubSlide);
            float ease = 1 - (1 - u) * (1 - u) * (1 - u);
            var canvas = GUI.matrix;
            swiping = 0;
            swipeShift = 0;
            smoothSlants = true;
            bool panels = !(hubTitle && screen == Screen.HubMain) && !(screen == Screen.HubPick && vsAt >= 0) && screen != Screen.HubStory && !ArcFull;
            if (panels) DrawSidePanels(); // (GameUI.SideBars.cs)
            else if (u < 1) GUI.matrix = canvas * Matrix4x4.Translate(new Vector3(hubGoDir * HubSlideX * (1 - ease), 0, 0)); // (their buttons swipe on: GameUI.Slab.cs)
            switch (screen)
            {
                case Screen.HubMain: if (hubTitle) DrawHubTitle(); else DrawHubMain(); break;
                case Screen.HubPlay: DrawHubPlay(); break;
                case Screen.HubOnline: DrawHubOnline(); break;
                case Screen.HubCustom: DrawHubCustom(); break;
                case Screen.HubSettings: DrawHubSettings(); break;
                case Screen.HubSocial: DrawHubSocial(); break;
                case Screen.HubStats: DrawHubStats(); break;
                case Screen.HubTraining: DrawHubTraining(); break;
                case Screen.HubArcade: DrawHubArcade(); break;
                case Screen.HubHomeRun: DrawHubHomeRun(); break;
                case Screen.HubStory: DrawHubStory(); break;
                case Screen.HubControls: DrawHubControls(); break;
                case Screen.HubPick: DrawPick(); break;
            }
            if (menuWorld != null && !(hubTitle && screen == Screen.HubMain) && WorldShot() == View.MenuWorld.Shot.Page && screen != Screen.HubControls && !ArcFull) DrawPageFighter();
            GUI.matrix = canvas;
            if (u < 1 && e.type == EventType.Repaint && menuWorld == null)
            {
                GUI.matrix = Matrix4x4.identity;
                var bg = Kit("backgrounds/menu-stadium.png");
                var full = new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height);
                var c0 = GUI.color;
                GUI.color = new Color(1, 1, 1, 1 - ease);
                if (bg != null) GUI.DrawTexture(LBgRect(), bg, ScaleMode.ScaleAndCrop, true);
                else GUI.DrawTexture(full, Tex(HNavy));
                GUI.color = c0;
                GUI.matrix = canvas;
            }
            if (!(hubTitle && screen == Screen.HubMain) && !(screen == Screen.HubPick && vsAt >= 0)) HubChrome(); // (nothing over the VS screen)
            if (RepCard) DrawReplayCard(); // (GameUI.Replays.cs)
            if (LessonOffer) DrawLessonOffer(); // (GameUI.Lesson.cs)
            BcDrawBursts(); // (the asset pack's press bursts and ring pulses, over everything)
            bool typing = screen == Screen.HubControls && (mapName.typing || remapDevice != null); // (the box it came from is back after)
            if (e.type == EventType.Repaint && !typing && hubSpots.Count > 0 && !hubSpots.Exists(s => s.id == hubFocus))
            {
                // always something focused: where this screen last was, else its first box
                string mem = screen == Screen.HubControls ? "ml" + MapOpen() : hubMem.TryGetValue(screen, out var m) ? m : null;
                hubFocus = mem != null && hubSpots.Exists(s => s.id == mem) ? mem : hubSpots[0].id;
            }
            smoothSlants = false;
            GUI.matrix = keep;
        }

        static readonly Dictionary<Screen, string> HubTitles = new Dictionary<Screen, string>
        {
            { Screen.HubMain, "MAIN MENU" }, { Screen.HubPlay, "MAIN MENU / PLAY" }, { Screen.HubOnline, "MAIN MENU / ONLINE" },
            { Screen.HubCustom, "MAIN MENU / CUSTOMIZE" }, { Screen.HubSettings, "MAIN MENU / SETTINGS" }, { Screen.HubStats, "MAIN MENU / STATS" }, { Screen.HubSocial, "MAIN MENU / SOCIAL" },
            { Screen.HubTraining, "MAIN MENU / GAME MODES" }, { Screen.HubArcade, "MAIN MENU / GAME MODES / ARCADE" }, { Screen.HubHomeRun, "MAIN MENU / GAME MODES / HOME-RUN" }, { Screen.HubStory, "MAIN MENU / PLAY / STORY" }, { Screen.HubControls, "MAIN MENU / SETTINGS / BUTTON MAPPING" }, { Screen.HubPick, "CHARACTER SELECT" },
        };

        // The header plate (where you are), the logo, the player chip, and the footer's button prompts.
        void HubChrome()
        {
            // the lobby's header: the logo, the top nav and the player chip; SELECT FIGHTER on the character select
            if (screen == Screen.HubPick) LPickHeader(); else if (!ArcFull && !OnlineRoom) LNav(); // (GameUI.Lobby.cs)

            var foot = new Rect(0, HH - 100, 1024, 100);
            FootBar(foot.y);
            bool pads = UsePadGlyphs;
            float x = 56, y = foot.y + 24;
            bool onPick = screen == Screen.HubPick && !pickRules;
            x = HubPrompt(x, y, "a", pads ? null : "ENTER", talk != null ? "NEXT" : onPick ? "CONFIRM" : "SELECT");
            if (screen != Screen.HubMain) x = HubPrompt(x + 30, y, "b", pads ? null : "ESC", talk != null ? "SKIP" : onPick ? "CANCEL" : "BACK");
            if (screen == Screen.HubCustom)
            {
                HTex(new Rect(x + 24, y + 2, 3, 52), Tex(Color.white), HMuted);
                HText(new Rect(x + 44, y, 340, 56), pads ? "R STICK  ROTATE" : "Q / E  ROTATE", 38, Color.white, TextAnchor.MiddleLeft);
            }
            bool change = onPick || pickRules || screen == Screen.HubSettings || screen == Screen.HubSocial || (screen == Screen.HubOnline && onlineTab == OnlineRulesTab && !OnlineRoom) || (ReplayTab && repFiles != null && repFiles.Count > RepRows);
            if (change)
            {
                HTex(new Rect(x + 24, y + 2, 3, 52), Tex(Color.white), HMuted);
                HTex(new Rect(x + 44, y + 6, 44, 44), KitIcon("arrow-left", true), Color.white, ScaleMode.ScaleToFit);
                HTex(new Rect(x + 84, y + 6, 44, 44), KitIcon("arrow-right", true), Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(x + 140, y, 260, 56), onPick ? "NAVIGATE" : "CHANGE", 38, Color.white, TextAnchor.MiddleLeft);
            }
            footEnd = x + (screen == Screen.HubCustom ? 330 : change ? 300 : screen == Screen.HubMain ? 110 : 60);
            // (no BCSN logo in the menus: the network's mark is on the fight HUD only)
        }

        // The bar the prompts stand on: from the window's own left edge to just past them, its gold line stepping down at the end.
        float footEnd = 700, footNow = 700;
        void FootBar(float y)
        {
            if (Event.current.type != EventType.Repaint) return;
            footNow = LCalm ? footEnd : Mathf.Lerp(footNow, footEnd, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
            float h = HH + TopRoom - y, left = -SideRoom - 200;
            const float lean = -1.15f;
            var r = new Rect(left, y, footNow + h * 0.575f - left, h);
            Slab(r, lean, new Look { top = Hex("#0E3264"), mid = Hex("#08204A"), low = Hex("#051330") });
            var gold = Flat(Hex("#F2C04A"));
            Slab(new Rect(left, y - 1.5f, footNow - left, 3.5f), 0, gold);
            float step = h * 0.88f;
            Slab(new Rect(footNow + step * 0.575f - 2.6f, y - 1, 5.2f, step), lean, gold);
            Slab(new Rect(footNow + step * 1.15f - 1, y + step - 2.5f, 58, 3.5f), 0, gold);
        }

        // A button prompt: the controller's own button for `role` (RoleKey) or a key cap (the keyboard), then what it does.
        float HubPrompt(float x, float y, string role, string key, string what)
        {
            Rect r;
            if (key == null)
            {
                // (Xbox / PlayStation / Nintendo, by the pad used last)
                r = new Rect(x, y, 56, 56);
                DrawKey(r, RoleKey(role));
            }
            else
            {
                // the 2D asset pack's own key (Enter, Esc, Tab, arrows, letters...), else a lettered cap
                string kn = key.ToLowerInvariant() switch { "esc" => "escape", "←" => "left", "→" => "right", "↑" => "up", "↓" => "down", var o => o };
                var packKey = Kit("bc/Prompts/Keyboard/" + kn + ".png");
                if (packKey != null)
                {
                    r = new Rect(x, y + 2, 52 * packKey.width / (float)packKey.height, 52);
                    HTex(r, packKey, Color.white, ScaleMode.ScaleToFit);
                    HText(new Rect(r.xMax + 14, y - 4, 240, 64), what, 40, Color.white, TextAnchor.MiddleLeft);
                    return r.xMax + 24 + what.Length * 21;
                }
                r = new Rect(x, y + 4, 30 + key.Length * 18, 48);
                var cap = Kit(key.Length > 2 ? "prompts/keyboard-wide.png" : "prompts/keyboard-blank.png");
                if (cap != null) HTex(r, cap, Color.white, ScaleMode.StretchToFill);
                else KitSlice(r, "button-small-idle", 0.4f);
                HText(r, key, 26, Color.white, TextAnchor.MiddleCenter, false);
            }
            HText(new Rect(r.xMax + 14, y - 4, 240, 64), what, 40, Color.white, TextAnchor.MiddleLeft);
            return r.xMax + 24 + what.Length * 21;
        }

        // ---------------------------------------------------------------- MAIN MENU (screen-layouts.json "main")

        // ---------------------------------------------------------------- stats (kept between runs)

        [Serializable] class HubMatch { public string mode, fighter; public bool win; public int kos; }
        [Serializable] class HubStatsData { public List<HubMatch> matches = new List<HubMatch>(); public List<HubMastery> mastery = new List<HubMastery>(); }
        HubStatsData hubStats;
        const string StatsKey = "bc.hub.stats";

        HubStatsData Stats()
        {
            if (hubStats != null) return hubStats;
            try { hubStats = JsonUtility.FromJson<HubStatsData>(PlayerPrefs.GetString(StatsKey, "")); } catch { hubStats = null; }
            return hubStats ??= new HubStatsData();
        }

        // As a match ends (the results come up): player 1's result goes into the stats.
        public void RecordMatch(SimWorld w)
        {
            if (game.HomeRunNow != null) return; // (nobody was fought)
            if (w == null || w.fighters.Count == 0 || game.players.Count == 0 || quickFrom) return; // (not QUICK PLAY's test matches)
            int seat = game.Online ? Mathf.Min(game.OnlineSeat, w.fighters.Count - 1) : 0; // (online, player 1 may be someone else)
            var me = w.fighters[seat];
            bool win = w.winner == seat || (w.winnerTeam >= 0 && game.teamBattle && game.players[seat].team == w.winnerTeam);
            var s = Stats();
            var m = new HubMatch { mode = game.Online ? "ONLINE" : game.training ? "TRAINING" : "BRAWL", fighter = me.baseChar ?? me.charId, win = win, kos = me.stats.kos };
            AddMastery(m); // (before it joins the list: an old save's mastery is counted from the list)
            s.matches.Add(m);
            if (s.matches.Count > 2000) s.matches.RemoveRange(0, s.matches.Count - 2000);
            PlayerPrefs.SetString(StatsKey, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }
    }
}
