using System;
using System.Collections.Generic;

namespace BrawlCircuit.Sim
{
    // The title screen and main menu's logic, with no drawing and no Unity in it (so the checks can run it:
    // Tests/Editor/MenuChecks.cs): PRESS START, the sweep across to the menu, which box the pointer is over, a click on
    // it, coming back. Runtime/UI/GameUI.Title.cs feeds it the pointer and the buttons once a frame and draws what it
    // says. Presentation only: nothing in the sim reads it.
    //
    // The menu has pages: the main one, and the page behind each of BRAWL (PLAY: CAMPAIGN / BRAWL), GAMES (LESSONS /
    // TRAINING / DEV MODE) and OPTIONS (GAME RULES, CONTROLS, SOUND, GRAPHICS, REDUCED MOTION). Clicking one of those three boxes,
    // or a page's BACK box / Esc / B, swaps the page in place: the boxes up wipe away (each the way it came in from), then
    // the new page's slide in (Leave, Arrive). The pages' pictures: tools/ui/sub_menus.py.
    //
    // The menu is pointer-driven: a box is lit only while the pointer is inside its shape (`hover`), nothing is ever
    // selected for the player, and a press only counts once the button has been let go since the menu came up (so the
    // click that left the title, or a BACK button on another screen, can't press a box).
    //
    // Everything is in the menu's own units: 1920 x 1080, fitted to the screen by the view.
    public sealed class MainMenuFlow
    {
        public const float RefW = 1920, RefH = 1080;

        public enum Phase
        {
            Title,   // PRESS START
            Confirm, // start accepted: the title swells
            Cover,   // the sweep comes across (the title still under it)
            Reveal,  // the sweep leaves, the boxes come in (the menu under it; nothing can be pressed yet)
            Leave,   // a page change: the page's boxes wipe away (`page` is still the old one)
            Arrive,  // the new page's boxes slide in (nothing can be pressed yet)
            Menu,    // the pointer is live
            Picked,  // a box was clicked: its press plays out, then its action goes
            Away,    // the action went (another screen is up); EnterMenu() comes back
        }

        public enum Ev { Confirmed, Switched, Ready, HoverEnter, Click, Denied, Action, Back }

        public struct Box { public float x, y, w, h; }

        public sealed class Tile
        {
            public string name;
            public float[] poly;          // x, y pairs (null: an ellipse)
            public float cx, cy, rx, ry;  // the ellipse
            public Box rect;              // where its layers draw (the shape's bounds and room for the glow)
            public Box label;             // where its word draws
            public Box? value;            // where the game writes the box's setting (GRAPHICS' preset, REDUCED MOTION's ON / OFF)
            public float fromX, fromY;    // the way it slides in from and wipes away to

            public Tile From(float x, float y) { fromX = x; fromY = y; return this; }

            public Tile(string name, float[] poly, Box rect, Box label) { this.name = name; this.poly = poly; this.rect = rect; this.label = label; }
            public Tile(string name, float cx, float cy, float rx, float ry, Box rect, Box label)
            {
                this.name = name; this.cx = cx; this.cy = cy; this.rx = rx; this.ry = ry; this.rect = rect; this.label = label;
            }

            public bool Contains(float x, float y)
            {
                if (poly == null)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    return dx * dx + dy * dy <= 1;
                }
                bool inside = false;
                for (int i = 0, j = poly.Length - 2; i < poly.Length; j = i, i += 2)
                {
                    float xi = poly[i], yi = poly[i + 1], xj = poly[j], yj = poly[j + 1];
                    if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
                }
                return inside;
            }
        }

        public const int Brawl = 0, Games = 1, Online = 2, Options = 3, Vault = 4, Data = 5, Shop = 6;

        // The boxes: the outer edge of each one's white border in the art (printed by tools/ui/main_menu.py --cs, which
        // cuts their pictures to the same shapes; change them there).
        public static readonly Tile[] Tiles =
        {
            new Tile("brawl", Poly(101.1f, 111.4f, 1344.7f, 111.4f, 1102.4f, 499.5f, -43.6f, 499.5f), R(-82.7f, 72.3f, 1466.4f, 466.2f), R(34.4f, 346.8f, 587.9f, 151.6f)).From(-1, 0),
            new Tile("games", Poly(1363.1f, 111.4f, 1908.5f, 111.4f, 1817.8f, 499.5f, 1117.3f, 499.5f), R(1078.3f, 72.3f, 869.3f, 466.2f), R(1196.6f, 365.2f, 443.3f, 133.2f)).From(1, 0),
            new Tile("online", 258.9f, 713.7f, 233.7f, 226.2f, R(-13.8f, 447.8f, 545.5f, 531.7f), R(94.2f, 774f, 339.9f, 112.5f)).From(-1, 0),
            new Tile("options", Poly(438.7f, 513.3f, 1259.7f, 513.3f, 1136.8f, 824.5f, 470.8f, 824.5f, 481.1f, 803.8f, 489.2f, 780.9f, 494.9f, 757.9f, 499.5f, 729.2f, 501.8f, 700.5f, 500.7f, 671.8f, 494.9f, 643.1f, 489.2f, 622.4f, 477.7f, 597.1f, 438.7f, 531.7f), R(399.6f, 474.3f, 899.1f, 389.3f), R(503f, 709.7f, 447.8f, 114.8f)).From(0, 1),
            new Tile("vault", Poly(1271.2f, 513.3f, 1913.1f, 513.3f, 1846.5f, 823.3f, 1150.6f, 823.3f), R(1111.6f, 474.3f, 840.6f, 388.1f), R(1203.4f, 714.3f, 356f, 110.2f)).From(1, 0),
            new Tile("data", Poly(469.7f, 834.8f, 1164.4f, 834.8f, 1077.1f, 1003.6f, 294f, 1003.6f), R(254.9f, 795.8f, 948.5f, 246.9f), R(774f, 895.7f, 284.8f, 112.5f)).From(0, 1),
            new Tile("shop", Poly(1179.3f, 834.8f, 1848.8f, 834.8f, 1804f, 1003.6f, 1086.3f, 1003.6f), R(1047.3f, 795.8f, 840.6f, 246.9f), R(1141.4f, 900.3f, 289.4f, 107.9f)).From(0.6f, 1),
        };

        // --- The pages ------------------------------------------------------------------------------------------------
        public const int MainPage = 0, PlayPage = 1, GamesPage = 2, OptionsPage = 3;
        public static readonly string[] PageNames = { "main", "play", "games", "options" };
        // Their boxes (printed by tools/ui/sub_menus.py --cs, which draws their pictures; change them there). Each page's
        // last box is its BACK.
        public const int Campaign = 0, Versus = 1;                                  // PLAY
        public const int Lessons = 0, Training = 1, DevMode = 2;                    // GAMES
        public const int Rules = 0, Controls = 1, Sound = 2, Graphics = 3, Motion = 4; // OPTIONS
        public static readonly Tile[] PlayTiles =
        {
            new Tile("play_campaign", Poly(172.2f, 119.4f, 971.5f, 119.4f, 817.5f, 994.4f, 18.2f, 994.4f), R(-21.8f, 80.4f, 1032.3f, 953.1f), R(56.3f, 769.4f, 575.3f, 209f)).From(-1, 0),
            new Tile("play_brawl", Poly(989.9f, 119.4f, 1897f, 119.4f, 1743f, 994.4f, 835.9f, 994.4f), R(795.8f, 80.4f, 1140.3f, 953.1f), R(873.9f, 769.4f, 416.8f, 209f)).From(1, 0),
            new Tile("play_back", Poly(1557.1f, 1010.5f, 1782.2f, 1010.5f, 1768.5f, 1063.3f, 1543.4f, 1063.3f), R(1504.3f, 971.5f, 316.9f, 130.9f), R(1561.7f, 1000.2f, 192.9f, 76.9f)).From(0, 1),
        };
        public static readonly Tile[] GamesTiles =
        {
            new Tile("games_lessons", Poly(172.2f, 119.4f, 741.8f, 119.4f, 587.8f, 994.4f, 18.2f, 994.4f), R(-21.8f, 80.4f, 802.7f, 953.1f), R(56.3f, 769.4f, 489.2f, 209f)).From(-1, 0),
            new Tile("games_training", Poly(760.2f, 119.4f, 1322.9f, 119.4f, 1168.9f, 994.4f, 606.2f, 994.4f), R(566.1f, 80.4f, 795.8f, 953.1f), R(644.2f, 769.4f, 535.1f, 209f)).From(0, 1),
            new Tile("games_devmode", Poly(1341.2f, 119.4f, 1897f, 119.4f, 1743f, 994.4f, 1187.2f, 994.4f), R(1147.2f, 80.4f, 788.9f, 953.1f), R(1225.3f, 769.4f, 561.5f, 209f)).From(1, 0),
            new Tile("games_back", Poly(1557.1f, 1010.5f, 1782.2f, 1010.5f, 1768.5f, 1063.3f, 1543.4f, 1063.3f), R(1504.3f, 971.5f, 316.9f, 130.9f), R(1561.7f, 1000.2f, 192.9f, 76.9f)).From(0, 1),
        };
        public static readonly Tile[] OptionsTiles =
        {
            new Tile("options_rules", Poly(110.2f, 119.4f, 960f, 119.4f, 889.7f, 519f, 39.9f, 519f), R(0f, 80.4f, 999f, 477.7f), R(78.1f, 359.4f, 462.8f, 150.4f)).From(-1, 0),
            new Tile("options_controls", Poly(978.4f, 119.4f, 1897f, 119.4f, 1826.7f, 519f, 908f, 519f), R(868.1f, 80.4f, 1067.9f, 477.7f), R(946.2f, 359.4f, 396.2f, 150.4f)).From(1, 0),
            new Tile("options_sound", Poly(119.4f, 537.4f, 712f, 537.4f, 631.5f, 994.4f, 39f, 994.4f), R(-1.1f, 498.4f, 752.2f, 535.1f), R(76.9f, 834.8f, 299.7f, 150.4f)).From(-1, 0.4f),
            new Tile("options_graphics", Poly(730.3f, 537.4f, 1322.9f, 537.4f, 1242.4f, 994.4f, 649.9f, 994.4f), R(609.8f, 498.4f, 752.2f, 535.1f), R(687.8f, 800.4f, 393.9f, 184.9f)) { value = R(724.6f, 881.9f, 367.5f, 59.7f) }.From(0, 1),
            new Tile("options_motion", Poly(1341.2f, 537.4f, 1897f, 537.4f, 1816.6f, 994.4f, 1260.8f, 994.4f), R(1220.7f, 498.4f, 715.4f, 535.1f), R(1298.8f, 753.3f, 338.8f, 232f)) { value = R(1335f, 883.1f, 367.5f, 59.7f) }.From(1, 0.4f),
            new Tile("options_back", Poly(1557.1f, 1010.5f, 1782.2f, 1010.5f, 1768.5f, 1063.3f, 1543.4f, 1063.3f), R(1504.3f, 971.5f, 316.9f, 130.9f), R(1561.7f, 1000.2f, 192.9f, 76.9f)).From(0, 1),
        };
        public static readonly Tile[][] Pages = { Tiles, PlayTiles, GamesTiles, OptionsTiles };
        // The header plate (top right) a page's name is drawn on in place of MAIN MENU (sub_menus.py: header_<page>.png).
        public static readonly Box HeaderPlate = R(1513.5f, 0f, 406.5f, 96.5f);

        // The page a main menu box opens (-1: none, its action goes).
        public static int PageOf(int tile) => tile == Brawl ? PlayPage : tile == Games ? GamesPage : tile == Options ? OptionsPage : -1;
        // A page's BACK box (-1 on the main page).
        public static int BackOf(int page) => page == MainPage ? -1 : Pages[page].Length - 1;
        // The order a page's boxes are drawn in (later on top).
        public static int[] Order(int page) => page == MainPage ? DrawOrder : Seq[page];
        static readonly int[][] Seq = { null, new[] { 0, 1, 2 }, new[] { 0, 1, 2, 3 }, new[] { 0, 1, 2, 3, 4, 5 } };

        // Where the title's PRESS START plate draws (same script).
        public static readonly Box StartPlate = R(640.8f, 923.3f, 656.8f, 144.7f);

        static float[] Poly(params float[] p) => p;
        static Box R(float x, float y, float w, float h) => new Box { x = x, y = y, w = w, h = h };

        // The order the boxes are drawn in: the round ONLINE last, on top (its ring crosses BRAWL's bottom edge).
        public static readonly int[] DrawOrder = { Brawl, Games, Options, Vault, Data, Shop, Online };

        // Which of a page's boxes the point is in: the one drawn on top there (-1: a gap, a clipped corner, off the boxes).
        public static int HitTest(float x, float y) => HitTest(MainPage, x, y);

        public static int HitTest(int page, float x, float y)
        {
            var order = Order(page);
            for (int k = order.Length - 1; k >= 0; k--) if (Pages[page][order[k]].Contains(x, y)) return order[k];
            return -1;
        }

        // The menu fitted whole and centred on a screen W x H pixels: menu units * scale + (ox, oy) = pixels.
        public static void Fit(float W, float H, out float scale, out float ox, out float oy)
        {
            scale = Math.Min(W / RefW, H / RefH);
            ox = (W - RefW * scale) / 2;
            oy = (H - RefH * scale) / 2;
        }

        // --- Timing (seconds; the view copies its settings asset's numbers in) -----------------------------------------
        public float confirmTime = 0.12f;  // the title swelling
        public float sweepTime = 0.45f;    // the sweep, across and away (the screens swap half way, fully covered)
        public float tileEnterTime = 0.24f;
        public float tileStagger = 0.045f; // between one box starting in and the next
        public float tileLeaveTime = 0.18f; // a box wiping away on a page change
        public float hoverInTime = 0.1f, hoverOutTime = 0.14f;
        public float pressTime = 0.16f;    // a clicked box's squeeze, before its action goes
        public float deniedTime = 0.32f;   // an "in progress" box's shake
        public float fadeTime = 0.2f;      // reduced motion's fade in place of the sweep; coming back to the menu
        public bool reducedMotion;

        // --- State --------------------------------------------------------------------------------------------------
        public Phase phase = Phase.Title;
        public float t;                    // seconds into the phase
        public int page;                   // the page up (MainPage, PlayPage...): its boxes are the ones lit, pressed, drawn
        public int nextPage;               // where a page change (Leave) is going
        public int hover = -1;             // the box under the pointer right now (only ever from the pointer)
        public int picked = -1;
        public readonly float[] glow = new float[Tiles.Length];  // 0..1: each box's lit amount
        public readonly float[] press = new float[Tiles.Length]; // 1 at the click, down to 0 over pressTime
        public readonly float[] deny = new float[Tiles.Length];  // 1 at a refused click, down to 0 over deniedTime
        public readonly bool[] inProgress = new bool[Tiles.Length]; // boxes with nothing behind them yet: a click is refused
        public readonly List<(Ev ev, int tile)> events = new List<(Ev, int)>(); // what happened this Tick
        bool armed;        // the button has been up since the menu came up
        float titleLock;   // the title ignores start for a moment after coming back to it

        float Half => (reducedMotion ? fadeTime : sweepTime) * 0.5f;
        float EnterStart(int i) => Half * 0.3f + i * tileStagger;
        float RevealTime => reducedMotion ? Half : Math.Max(Half, EnterStart(Tiles.Length - 1) + tileEnterTime);

        public bool ShowsMenu => phase >= Phase.Reveal;
        public Tile[] Boxes => Pages[page];

        // A page change's two halves (reduced motion: one short fade each, every box together).
        float LeaveStagger => reducedMotion ? 0 : tileStagger * 0.6f;
        float LeaveEach => reducedMotion ? fadeTime * 0.5f : tileLeaveTime;
        float LeaveTime => LeaveEach + (Boxes.Length - 1) * LeaveStagger;
        float ArriveStagger => reducedMotion ? 0 : tileStagger;
        float ArriveEach => reducedMotion ? fadeTime * 0.5f : tileEnterTime;
        float ArriveTime => ArriveEach + (Boxes.Length - 1) * ArriveStagger;
        public bool Interactive => phase == Phase.Menu;

        // 0..1: how far the sweep has come across (Cover), how far it has left (Reveal).
        public float CoverIn => phase == Phase.Cover ? Clamp01(t / Half) : phase == Phase.Reveal ? 1 : 0;
        public float CoverOut => phase == Phase.Reveal ? Clamp01(t / Half) : phase == Phase.Cover ? 0 : 1;

        // 0..1: the title's swell (held through the sweep).
        public float TitleSwell => phase == Phase.Confirm ? EaseOut(Clamp01(t / Math.Max(confirmTime, 1e-4f))) : phase == Phase.Cover ? 1 : 0;

        // 0..1: how far box i has come in (eased; 1 once the menu is up).
        public float Enter(int i)
        {
            if (phase == Phase.Reveal && !reducedMotion) return EaseOut(Clamp01((t - EnterStart(i)) / Math.Max(tileEnterTime, 1e-4f)));
            if (phase == Phase.Arrive) return EaseOut(Clamp01((t - i * ArriveStagger) / Math.Max(ArriveEach, 1e-4f)));
            return phase < Phase.Reveal ? 0 : 1;
        }

        // 0..1: how far box i of the page up has wiped away (eased in: it picks up speed as it goes).
        public float Leave(int i) => phase == Phase.Leave ? EaseIn(Clamp01((t - i * LeaveStagger) / Math.Max(LeaveEach, 1e-4f))) : 0;

        // 0..1: how far through the page change's wipe-away (the headers cross-fade on it).
        public float LeaveAll => phase == Phase.Leave ? Clamp01(t / Math.Max(LeaveTime, 1e-4f)) : 0;

        // 0..1: the menu fading up after coming back to it from another screen.
        public float MenuFade { get; private set; } = 1;

        // 0..1: the title fading up after BACK.
        public float TitleFade => phase == Phase.Title ? 1 - Clamp01(titleLock / Math.Max(fadeTime, 1e-4f)) : 1;

        public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float EaseOut(float v) { float u = 1 - v; return 1 - u * u * u; }
        public static float EaseIn(float v) => v * v * v;

        // Back on the menu from another screen (or after an action that stayed on it): nothing lit, nothing selected; the
        // next Tick lights a box only if the pointer is really on it.
        public void EnterMenu(int onPage)
        {
            page = onPage;
            EnterMenu();
        }

        public void EnterMenu()
        {
            phase = Phase.Menu;
            t = 0;
            hover = picked = -1;
            armed = false;
            MenuFade = 0;
            Array.Clear(glow, 0, glow.Length);
            Array.Clear(press, 0, press.Length);
            Array.Clear(deny, 0, deny.Length);
        }

        // One frame. `start`: any key / click / button went down. `back`: Esc / B. `pointerOn`: the pointer is over the
        // window; (px, py) where, in menu units. `clickDown`: the pointer's button went down this frame; `held`: is down.
        public void Tick(float dt, bool start, bool back, bool pointerOn, float px, float py, bool clickDown, bool held)
        {
            events.Clear();
            if (dt < 0) dt = 0;
            switch (phase)
            {
                case Phase.Title:
                    if (titleLock > 0) titleLock = Math.Max(0, titleLock - dt);
                    else if (start) // once: every later press lands in a phase that ignores it
                    {
                        Go(Phase.Confirm);
                        events.Add((Ev.Confirmed, -1));
                    }
                    break;
                case Phase.Confirm:
                    t += dt;
                    if (reducedMotion || t >= confirmTime) Go(Phase.Cover);
                    break;
                case Phase.Cover:
                    t += dt;
                    if (t >= Half)
                    {
                        Go(Phase.Reveal);
                        events.Add((Ev.Switched, -1));
                    }
                    break;
                case Phase.Reveal:
                    t += dt;
                    if (t >= RevealTime)
                    {
                        Go(Phase.Menu);
                        armed = !held;
                        MenuFade = 1;
                        events.Add((Ev.Ready, -1));
                    }
                    break;
                case Phase.Menu:
                    t += dt;
                    MenuFade = Clamp01(MenuFade + dt / Math.Max(fadeTime, 1e-4f));
                    bool wasArmed = armed;
                    if (!held) armed = true;
                    SetHover(pointerOn ? HitTest(page, px, py) : -1);
                    if (clickDown && wasArmed && hover >= 0)
                    {
                        if (page == MainPage && inProgress[hover])
                        {
                            if (deny[hover] < 0.4f) // (a hammering of clicks: one shake at a time)
                            {
                                deny[hover] = 1;
                                events.Add((Ev.Denied, hover));
                            }
                        }
                        else
                        {
                            picked = hover;
                            press[hover] = 1;
                            Go(Phase.Picked);
                            events.Add((Ev.Click, picked));
                        }
                    }
                    else if (back && page != MainPage)
                    {
                        GoToPage(MainPage);
                        events.Add((Ev.Back, -1));
                    }
                    else if (back)
                    {
                        Go(Phase.Title);
                        titleLock = fadeTime;
                        SetHover(-1);
                        Array.Clear(glow, 0, glow.Length);
                        events.Add((Ev.Back, -1));
                    }
                    break;
                case Phase.Picked: // (no more clicks: the action goes once)
                    t += dt;
                    SetHover(pointerOn ? HitTest(page, px, py) : -1, false);
                    if (t >= pressTime)
                    {
                        int p = picked;
                        if (page == MainPage && PageOf(p) > 0) // (its page slides in; the action still goes, for its event)
                        {
                            GoToPage(PageOf(p));
                            events.Add((Ev.Action, p));
                        }
                        else if (p == BackOf(page)) GoToPage(MainPage);
                        else
                        {
                            Go(Phase.Away);
                            events.Add((Ev.Action, p));
                        }
                    }
                    break;
                case Phase.Leave:
                    t += dt;
                    if (t >= LeaveTime)
                    {
                        page = nextPage;
                        hover = picked = -1;
                        Array.Clear(glow, 0, glow.Length);
                        Array.Clear(press, 0, press.Length);
                        Array.Clear(deny, 0, deny.Length);
                        Go(Phase.Arrive);
                    }
                    break;
                case Phase.Arrive:
                    t += dt;
                    if (t >= ArriveTime)
                    {
                        Go(Phase.Menu);
                        armed = !held;
                        MenuFade = 1;
                        events.Add((Ev.Ready, -1));
                    }
                    break;
                case Phase.Away:
                    hover = -1;
                    break;
            }
            for (int i = 0; i < Tiles.Length; i++)
            {
                bool lit = hover == i && (phase == Phase.Menu || phase == Phase.Picked);
                glow[i] = lit ? Math.Min(1, glow[i] + dt / Math.Max(hoverInTime, 1e-4f)) : Math.Max(0, glow[i] - dt / Math.Max(hoverOutTime, 1e-4f));
                press[i] = Math.Max(0, press[i] - dt / Math.Max(pressTime, 1e-4f));
                deny[i] = Math.Max(0, deny[i] - dt / Math.Max(deniedTime, 1e-4f));
            }
        }

        // A page change: the page's boxes wipe away, then `to`'s slide in.
        public void GoToPage(int to)
        {
            nextPage = to;
            SetHover(-1);
            Go(Phase.Leave);
        }

        // An action that stays on the menu (REDUCED MOTION's switch): live again, its box still lit, the button let go first.
        public void Resume()
        {
            Go(Phase.Menu);
            armed = false;
        }

        void Go(Phase p)
        {
            phase = p;
            t = 0;
        }

        void SetHover(int h, bool announce = true)
        {
            if (h == hover) return;
            hover = h;
            if (h >= 0 && announce) events.Add((Ev.HoverEnter, h));
        }
    }
}
