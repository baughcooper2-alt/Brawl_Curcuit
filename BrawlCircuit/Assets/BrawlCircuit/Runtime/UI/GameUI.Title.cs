// =============================================================================
// GameUI.Title.cs - the title screen and the main menu (the first screens).
//   The title: the key art and a pulsing PRESS START. A click, a key or a controller button starts the way in, once:
//   the title swells, a red diagonal sweep crosses the screen, the menu is swapped in under it, its boxes slide in one
//   after another, and only then can anything be pressed.
//   The main menu: seven boxes, each its own shape, picture, border, word and glow:
//     BRAWL    its page: CAMPAIGN (story mode) / BRAWL     GAMES    its page: TRAINING / DEV MODE
//     OPTIONS  its page: GAME RULES, CONTROLS, SOUND, GRAPHICS, REDUCED MOTION     ONLINE / VAULT / DATA / SHOP   in progress (taped off)
//   BRAWL, GAMES and OPTIONS open their page in place: the boxes up wipe away, each the way it came in, the page's own
//   boxes slide in and its name takes MAIN MENU's plate; its BACK box or Esc / B brings the main page back the same way.
//   It is pointer-driven: a box lights only while the pointing-hand cursor is inside its shape, nothing is ever
//   selected for you, a click squeezes the box and its action goes once. BRAWL, TRAINING and DEV MODE go to the fighter
//   select under the same red sweep (Sim/UI/ScreenWipe.cs): the screens swap while it covers everything. A controller's stick moves the same pointer
//   (A clicks). Esc / B on the main page: back to the title.
// The logic (phases, shapes, hit test, click guards) is Sim/UI/MainMenuFlow.cs, checked by Tests/Editor/MenuChecks.cs;
// every timing, sound, the cursor and a UnityEvent per box are on Resources/BrawlCircuit/MainMenuSettings.asset
// (MainMenuSettings.cs). The pictures are StreamingAssets/ui/menu/, cut from the owner's two reference pictures by
// tools/ui/main_menu.py; the pages' are drawn by tools/ui/sub_menus.py. Everything runs on unscaled time.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static Font titleFont; // Passion One (SIL OFL, Resources/BrawlCircuit/Fonts): the panels' heavy rounded letters

        readonly MainMenuFlow menuFlow = new MainMenuFlow();
        readonly ScreenWipe wipe = new ScreenWipe(); // the sweep from the main menu / GAMES panel to the fighter select
        MainMenuSettings menuSet;
        bool menuLoaded;
        Texture2D mTitleBg, mTitleStart, mMenuBg;
        // Each page's boxes' layers ([page][box]) and the pages' header plates (none for the main page: it's in menu_bg).
        sealed class BoxArt { public Texture2D art, label, rim, glow, mask, wip; }
        readonly BoxArt[][] mBox = new BoxArt[MainMenuFlow.Pages.Length][];
        readonly Texture2D[] mHeader = new Texture2D[MainMenuFlow.Pages.Length];
        GUIStyle menuValue; // a page box's setting (GRAPHICS' preset, REDUCED MOTION's ON / OFF), in Passion One
        int menuTickFrame = -10;     // the last frame the title / menu ran (a gap: we've been on another screen)
        Vector2 pointerPx, lastMousePx; // the pointer, in screen pixels from the bottom left
        bool pointerInit;
        float mScale = 1, mOx, mOy;  // menu units (1920 x 1080) -> screen pixels: fitted whole, centred

        // Each box's accent (its glow), page by page (the pages' match their pictures' colours: tools/ui/sub_menus.py).
        static readonly Color Red = new Color(1f, 0.22f, 0.26f), Blue = new Color(0.25f, 0.62f, 1f), Gold = new Color(1f, 0.8f, 0.2f),
                              Teal = new Color(0.2f, 0.95f, 1f), Purple = new Color(0.75f, 0.42f, 1f), Green = new Color(0.3f, 1f, 0.42f);
        static readonly Color[][] TileAccent =
        {
            new[] { Red, Blue, Gold, Teal, Purple, Green, new Color(1f, 0.85f, 0.25f) },
            new[] { new Color(0.62f, 0.32f, 1f), Red, Red },
            new[] { Blue, Green, Red, Red }, // (LESSONS, TRAINING, DEV MODE, BACK)
            new[] { new Color(1f, 0.55f, 0.15f), Blue, Purple, Teal, Green, Red },
        };
        const float LeaveSlide = 4.5f; // how far a box wipes away, in tileSlides (it fades as it goes)

        Screen settingsBack = Screen.Select; // where the controls / sound screens' BACK goes
        Screen settingsHome = Screen.Title;  // where the settings screen's BACK goes (the main menu or the fighter select)
        GUIStyle settingsHead;

        static Texture2D LoadUiTex(string file)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "ui", file);
            if (!File.Exists(path)) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            return t.LoadImage(File.ReadAllBytes(path)) ? t : null;
        }

        void LoadMenu()
        {
            if (menuLoaded) return;
            menuLoaded = true;
            menuSet = MainMenuSettings.Load();
            titleFont = Resources.Load<Font>("BrawlCircuit/Fonts/PassionOne-Bold");
            var missing = new List<string>();
            Texture2D Get(string file)
            {
                var t = LoadUiTex("menu/" + file);
                if (t == null) missing.Add(file);
                return t;
            }
            mTitleBg = Get("title_bg.jpg");
            mTitleStart = Get("title_start.png");
            mMenuBg = Get("menu_bg.jpg");
            for (int p = 0; p < MainMenuFlow.Pages.Length; p++)
            {
                var tiles = MainMenuFlow.Pages[p];
                mBox[p] = new BoxArt[tiles.Length];
                for (int i = 0; i < tiles.Length; i++)
                {
                    string n = tiles[i].name;
                    mBox[p][i] = new BoxArt
                    {
                        art = Get(n + "_art.png"), label = Get(n + "_label.png"), rim = Get(n + "_rim.png"), glow = Get(n + "_glow.png"),
                        mask = Get(n + "_mask.png"),
                        wip = LoadUiTex("menu/" + n + "_wip.png"), // (only the boxes that have ever been in progress have one)
                    };
                }
                if (p != MainMenuFlow.MainPage) mHeader[p] = Get("header_" + MainMenuFlow.PageNames[p] + ".png");
            }
            if (missing.Count > 0) Debug.LogWarning("Main menu: missing StreamingAssets/ui/menu/ " + string.Join(", ", missing) + " (tools/ui/main_menu.py makes them)");
            // The pointing hand: the asset's texture, else ours. With neither the system cursor stays.
            var cur = menuSet.cursorTexture != null ? menuSet.cursorTexture : LoadUiTex("menu/cursor_hand.png");
            if (cur != null) Cursor.SetCursor(cur, menuSet.cursorHotspot, CursorMode.Auto);
            else Debug.LogWarning("Main menu: no cursor texture (MainMenuSettings.cursorTexture or StreamingAssets/ui/menu/cursor_hand.png): the system cursor is used");
        }

        // The asset's numbers into the flow (every frame: they can be changed in the Inspector while playing).
        void ApplyMenuSettings()
        {
            var f = menuFlow;
            var s = menuSet;
            f.confirmTime = s.confirmGrowTime;
            f.sweepTime = s.sweepTime;
            f.tileEnterTime = s.tileEnterTime;
            f.tileStagger = s.tileStagger;
            f.tileLeaveTime = s.tileLeaveTime;
            f.hoverInTime = s.hoverInTime;
            f.hoverOutTime = s.hoverOutTime;
            f.pressTime = s.pressTime;
            f.deniedTime = s.deniedTime;
            f.fadeTime = s.fadeTime;
            f.reducedMotion = s.reducedMotion || game.reducedMotion;
            f.inProgress[MainMenuFlow.Online] = s.onlineInProgress;
            f.inProgress[MainMenuFlow.Vault] = s.vaultInProgress;
            f.inProgress[MainMenuFlow.Data] = s.dataInProgress;
            f.inProgress[MainMenuFlow.Shop] = s.shopInProgress;
        }

        void MenuView()
        {
            MainMenuFlow.Fit(UnityEngine.Screen.width, UnityEngine.Screen.height, out mScale, out mOx, out mOy);
        }

        void MenuSound(string id, float vol)
        {
            if (!string.IsNullOrEmpty(id) && vol > 0) game.PlayUi(id, vol);
        }

        // --- Input (from GameLoop.Update, via StartPressedOnPad) ------------------------------------------------
        void TickTitle()
        {
            LoadMenu();
            ApplyMenuSettings();
            MenuView();
            var f = menuFlow;
            // Back from another screen (or an action that stayed here): the menu starts clean, nothing lit.
            bool gap = Time.frameCount - menuTickFrame > 1;
            menuTickFrame = Time.frameCount;
            if (f.phase == MainMenuFlow.Phase.Away || (gap && (f.phase == MainMenuFlow.Phase.Menu || f.phase == MainMenuFlow.Phase.Picked))) f.EnterMenu();

            var mouse = Mouse.current;
            var kb = Keyboard.current;
            var (_, confirm, back) = MenuInputAll();
            bool keyConfirm = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool held = mouse != null && mouse.leftButton.isPressed;
            bool padAny = false, padHeld = false;
            var stick = Vector2.zero;
            foreach (var g in Gamepad.all)
            {
                stick += g.leftStick.ReadValue() + g.dpad.ReadValue();
                padHeld |= g.buttonSouth.isPressed;
                padAny |= g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame
                          || g.buttonNorth.wasPressedThisFrame || g.startButton.wasPressedThisFrame;
            }
            bool start = click || confirm || padAny || (kb != null && kb.anyKey.wasPressedThisFrame);
            bool padClick = confirm && !keyConfirm; // (a controller's A presses what the pointer is on; Enter / Space don't)

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (mouse != null)
            {
                var mp = mouse.position.ReadValue();
                if (!pointerInit || (mp - lastMousePx).sqrMagnitude > 0.01f) pointerPx = mp; // the mouse moved: the pointer is there
                lastMousePx = mp;
                pointerInit = true;
                if (f.Interactive && stick.sqrMagnitude > 0.06f) // a stick carries the same pointer (the system cursor with it)
                {
                    stick = Vector2.ClampMagnitude(stick, 1);
                    pointerPx += stick * menuSet.stickPointerSpeed * mScale * dt;
                    pointerPx.x = Mathf.Clamp(pointerPx.x, 0, UnityEngine.Screen.width - 1);
                    pointerPx.y = Mathf.Clamp(pointerPx.y, 0, UnityEngine.Screen.height - 1);
                    mouse.WarpCursorPosition(pointerPx);
                }
            }
            bool pointerOn = mouse != null && Application.isFocused && pointerPx.x >= 0 && pointerPx.y >= 0
                             && pointerPx.x < UnityEngine.Screen.width && pointerPx.y < UnityEngine.Screen.height;
            float px = (pointerPx.x - mOx) / mScale, py = (UnityEngine.Screen.height - pointerPx.y - mOy) / mScale;

            f.Tick(dt, start, back, pointerOn, px, py, click || padClick, held || padHeld);
            foreach (var (ev, tile) in f.events)
                switch (ev)
                {
                    case MainMenuFlow.Ev.Confirmed: MenuSound(menuSet.startSound, menuSet.startVolume); break;
                    case MainMenuFlow.Ev.HoverEnter: MenuSound(menuSet.hoverSound, menuSet.hoverVolume); break;
                    case MainMenuFlow.Ev.Click: MenuSound(menuSet.clickSound, menuSet.clickVolume); break;
                    case MainMenuFlow.Ev.Back: MenuSound(menuSet.backSound, menuSet.backVolume); break;
                    case MainMenuFlow.Ev.Denied:
                        MenuSound(menuSet.deniedSound, menuSet.deniedVolume);
                        game.Toast(tile == MainMenuFlow.Online ? menuSet.onlineLine : tile == MainMenuFlow.Vault ? menuSet.vaultLine
                                   : tile == MainMenuFlow.Data ? menuSet.dataLine : menuSet.shopLine);
                        break;
                    case MainMenuFlow.Ev.Action: MenuAction(tile); break;
                }
        }

        // A box's action (once per click: the flow is Away until the menu is back): the game's own, then the asset's event.
        // BRAWL, GAMES and OPTIONS open their pages (the flow does that itself); their events still go.
        void MenuAction(int tile)
        {
            switch (menuFlow.page)
            {
                case MainMenuFlow.MainPage:
                    switch (tile)
                    {
                        case MainMenuFlow.Brawl: menuSet.onBrawl.Invoke(); break;
                        case MainMenuFlow.Games: menuSet.onGames.Invoke(); break;
                        case MainMenuFlow.Options: menuSet.onOptions.Invoke(); break;
                        case MainMenuFlow.Online: menuSet.onOnline.Invoke(); break; // (online play comes later: rollback over Steam)
                        case MainMenuFlow.Vault: menuSet.onVault.Invoke(); break;
                        case MainMenuFlow.Data: menuSet.onData.Invoke(); break;
                        case MainMenuFlow.Shop: menuSet.onShop.Invoke(); break;
                    }
                    break;
                case MainMenuFlow.PlayPage:
                    if (tile == MainMenuFlow.Versus) StartMode(false, false);
                    break;
                case MainMenuFlow.GamesPage:
                    // TRAINING: endless stocks, CPUs as training dummies, the training menu on pause. DEV MODE: an
                    // endless match, the dev menu on pause.
                    if (tile == MainMenuFlow.Training) StartMode(false, true);
                    else if (tile == MainMenuFlow.DevMode) StartMode(true, false);
                    break;
                case MainMenuFlow.OptionsPage:
                    switch (tile)
                    {
                        case MainMenuFlow.Rules: OpenRules(Screen.Title); break;
                        case MainMenuFlow.Controls: OpenControls(Screen.Title); break;
                        case MainMenuFlow.Sound: OpenSound(Screen.Title); break;
                        case MainMenuFlow.Graphics: OpenGraphics(Screen.Title); break; // (the preset and every option under it: GameUI.Graphics.cs)
                        case MainMenuFlow.Motion: // (stays on the page: the victory screen's camera holds still, lighter effects)
                            game.SetReducedMotion(!game.reducedMotion);
                            menuFlow.Resume();
                            break;
                    }
                    break;
            }
        }

        // Back to the main menu on one of its pages (from another screen): it fades up there.
        void ToMenu(int page)
        {
            screen = Screen.Title;
            navFocus = null;
            menuFlow.EnterMenu(page);
        }

        // The fighter select's BACK: the page it came from (BRAWL's PLAY page, or GAMES for training / dev mode).
        void BackFromSelect() => ToMenu(game.training || game.devMode ? MainMenuFlow.GamesPage : MainMenuFlow.PlayPage);

        // To the fighter select (a normal match, training, or dev mode) under the red sweep: the screens swap while it
        // covers everything. Nothing can be pressed until it has left (StartPressedOnPad, DrawScreens), so it starts once.
        void StartMode(bool dev, bool training)
        {
            LoadMenu();
            wipe.time = menuSet.reducedMotion || game.reducedMotion ? menuSet.fadeTime : menuSet.selectSweepTime;
            bool began = wipe.Begin(() =>
            {
                game.devMode = dev;
                game.training = training;
                game.SaveSetup();
                EnterSelect();
            });
            if (began) MenuSound(menuSet.selectSound, menuSet.selectVolume);
        }

        // One frame of the sweep (from StartPressedOnPad). True while it's up: the menus take no input.
        bool TickWipe()
        {
            if (!wipe.Active) return false;
            wipe.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            return true;
        }

        void TickSettings()
        {
            var (dir, confirm, back) = MenuInputAll();
            if (back) { screen = settingsHome; return; }
            NavTick(dir, confirm);
        }

        // The settings panel over the fighter select (its SETTINGS button; the main menu's OPTIONS is a page of its own):
        // GAME RULES, CONTROLS, SOUND, GRAPHICS, REDUCED MOTION.
        void OpenSettings(Screen from)
        {
            settingsHome = from;
            screen = Screen.Settings;
            navFocus = null;
        }

        void OpenControls(Screen back)
        {
            settingsBack = back;
            screen = Screen.Controls;
            controlsDevice = FirstPadId();
            controlsPreset = null;
        }

        void OpenSound(Screen back)
        {
            settingsBack = back;
            screen = Screen.Sound;
            soundRow = 0;
            soundPage = 0;
            allSongs = false;
        }

        // --- Drawing ----------------------------------------------------------------------------------------------
        static Rect BoxRect(MainMenuFlow.Box b) => new Rect(b.x, b.y, b.w, b.h);

        static void Tinted(Rect r, Texture2D tex, Color c)
        {
            if (tex == null || c.a <= 0.003f) return;
            GUI.color = c;
            GUI.DrawTexture(r, tex);
        }

        // A full-screen picture: filling the screen (dimmed: the margins on a screen that isn't 16:9), then whole and
        // centred in menu units. Leaves GUI.matrix in menu units.
        void DrawPlate(Texture2D tex, float swell)
        {
            MenuView();
            float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(0.02f, 0.04f, 0.12f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            if (tex != null)
            {
                GUI.color = new Color(0.4f, 0.4f, 0.45f);
                GUI.DrawTexture(new Rect(0, 0, W, H), tex, ScaleMode.ScaleAndCrop);
            }
            var m = Matrix4x4.TRS(new Vector3(mOx, mOy, 0), Quaternion.identity, new Vector3(mScale, mScale, 1));
            var c = new Vector3(MainMenuFlow.RefW / 2, MainMenuFlow.RefH / 2, 0);
            GUI.matrix = m * Matrix4x4.Translate(c) * Matrix4x4.Scale(new Vector3(swell, swell, 1)) * Matrix4x4.Translate(-c);
            Tinted(new Rect(0, 0, MainMenuFlow.RefW, MainMenuFlow.RefH), tex, Color.white);
        }

        void DrawTitleScreen()
        {
            var f = menuFlow;
            float swell = f.TitleSwell;
            DrawPlate(mTitleBg, 1 + (menuSet.confirmGrowScale - 1) * swell);
            // PRESS START: pulsing gently; bright and a touch bigger once it's been pressed
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * menuSet.promptPulseSpeed);
            bool pressed = f.phase != MainMenuFlow.Phase.Title;
            float a = pressed ? 1 : Mathf.Lerp(menuSet.promptMinAlpha, 1, pulse);
            float grow = pressed ? 1.03f + 0.05f * swell : 1 + (f.reducedMotion ? 0 : 0.02f * pulse);
            var r = BoxRect(MainMenuFlow.StartPlate);
            var m = GUI.matrix;
            var c = new Vector3(r.center.x, r.center.y, 0);
            GUI.matrix = m * Matrix4x4.Translate(c) * Matrix4x4.Scale(new Vector3(grow, grow, 1)) * Matrix4x4.Translate(-c);
            Tinted(r, mTitleStart, new Color(1, 1, 1, a));
            GUI.matrix = m;
            float fade = f.TitleFade; // (coming back to it from the menu)
            if (fade < 1) Tinted(new Rect(-4000, -4000, 9000, 9000), Texture2D.whiteTexture, new Color(0.02f, 0.04f, 0.12f, 1 - fade));
        }

        // The menu, on the page up. `live`: with its hover / click / entrance / page-change state (else every box at rest:
        // under a panel or another screen).
        void DrawMenuScreen(bool live)
        {
            var f = menuFlow;
            DrawPlate(mMenuBg, 1);
            var m = GUI.matrix;
            float time = Time.unscaledTime;
            // the header plate: the page's name over MAIN MENU, cross-fading while the page changes
            float swap = live ? f.LeaveAll : 0;
            Tinted(BoxRect(MainMenuFlow.HeaderPlate), mHeader[f.page], new Color(1, 1, 1, 1 - swap));
            if (swap > 0) Tinted(BoxRect(MainMenuFlow.HeaderPlate), mHeader[f.nextPage], new Color(1, 1, 1, swap));
            int page = f.page;
            var tiles = MainMenuFlow.Pages[page];
            bool still = f.reducedMotion;
            foreach (int i in MainMenuFlow.Order(page))
            {
                var t = tiles[i];
                var art = mBox[page][i];
                float leave = live ? f.Leave(i) : 0;
                float enter = (live ? f.Enter(i) : 1) * (1 - leave), g = live ? f.glow[i] : 0, p = live ? f.press[i] : 0, d = live ? f.deny[i] : 0;
                if (enter <= 0) continue;
                bool wip = page == MainMenuFlow.MainPage && f.inProgress[i];
                float squeeze = p <= 0 ? 0 : p > 0.7f ? (1 - p) / 0.3f : p / 0.7f; // quick in, slower out
                float scale = 1 + (menuSet.hoverScale - 1) * g - (1 - menuSet.pressScale) * squeeze;
                // in from its side; away to the same side, further and faster (reduced motion: they only fade)
                float slide = still ? 0 : leave > 0 ? leave * menuSet.tileSlide * LeaveSlide : (1 - enter) * menuSet.tileSlide;
                var off = new Vector2(t.fromX, t.fromY) * slide;
                off.x += Mathf.Sin(d * Mathf.PI * 5) * 14 * d; // an "in progress" box shaking its head
                var r = BoxRect(t.rect);
                var c = new Vector3(r.center.x, r.center.y, 0);
                GUI.matrix = m * Matrix4x4.Translate(c + (Vector3)off) * Matrix4x4.Scale(new Vector3(scale, scale, 1)) * Matrix4x4.Translate(-c);
                var acc = TileAccent[page][i];
                float flash = p;
                // lit: a wide soft bloom behind it, a pulsing outer halo, then its own glow
                if (g > 0.01f)
                {
                    float pulse = still ? 1 : 0.8f + 0.2f * Mathf.Sin(time * 5.5f);
                    Glow(r.center, Mathf.Max(r.width, r.height) * 0.75f, new Color(acc.r, acc.g, acc.b, 0.45f * g * pulse * enter));
                    float grow = 0.07f * g;
                    var halo = new Rect(r.x - r.width * grow / 2, r.y - r.height * grow / 2, r.width * (1 + grow), r.height * (1 + grow));
                    Tinted(halo, art.glow, new Color(acc.r, acc.g, acc.b, 0.75f * g * pulse * enter));
                }
                Tinted(r, art.glow, new Color(acc.r, acc.g, acc.b, Mathf.Clamp01(g + flash) * enter));
                Tinted(r, art.art, wip ? new Color(0.5f, 0.5f, 0.56f, enter) : new Color(1, 1, 1, enter));
                Tinted(r, art.mask, new Color(1, 1, 1, (menuSet.hoverBrighten * g + 0.45f * flash) * enter));
                if (wip && art.wip != null) // the tape, swaying a little
                    Tinted(new Rect(r.x, r.y + (f.reducedMotion ? 0 : Mathf.Sin(time * 1.6f + i) * 2), r.width, r.height), art.wip, new Color(1, 1, 1, enter));
                var rim = Color.Lerp(Color.white, acc, 0.2f);
                Tinted(r, art.rim, new Color(rim.r, rim.g, rim.b, Mathf.Clamp01(g + flash) * enter));
                var lr = BoxRect(t.label);
                float ls = 1 + (menuSet.hoverLabelScale - 1) * g;
                var lc = new Vector3(lr.center.x, lr.center.y, 0);
                var tm = GUI.matrix;
                GUI.matrix = tm * Matrix4x4.Translate(lc) * Matrix4x4.Scale(new Vector3(ls, ls, 1)) * Matrix4x4.Translate(-lc);
                Tinted(lr, art.label, wip ? new Color(0.82f, 0.82f, 0.86f, enter) : new Color(1, 1, 1, enter));
                if (t.value is MainMenuFlow.Box vb) DrawBoxValue(BoxRect(vb), BoxValue(page, i), enter);
            }
            GUI.matrix = m;
            if (live && f.MenuFade < 1) // (back from another screen: up from the dark)
                Tinted(new Rect(-4000, -4000, 9000, 9000), Texture2D.whiteTexture, new Color(0.02f, 0.04f, 0.12f, (1 - f.MenuFade) * 0.7f));
        }

        // The setting a page box shows under its word (in its leaning gold, Passion One).
        string BoxValue(int page, int tile)
        {
            if (page != MainMenuFlow.OptionsPage) return "";
            if (tile == MainMenuFlow.Graphics) return PresetNames[(int)Render.Gfx.Current.preset];
            if (tile == MainMenuFlow.Motion) return game.reducedMotion ? "ON" : "OFF";
            return "";
        }

        void DrawBoxValue(Rect r, string text, float alpha)
        {
            if (string.IsNullOrEmpty(text)) return;
            menuValue ??= new GUIStyle { font = titleFont, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
            menuValue.fontSize = Mathf.RoundToInt(r.height / 1.3f);
            var m = GUI.matrix;
            var shear = Matrix4x4.identity;
            shear.m01 = -0.2f; // leaning like the words
            var c = new Vector3(r.center.x, r.center.y, 0);
            GUI.matrix = m * Matrix4x4.Translate(c) * shear * Matrix4x4.Translate(-c);
            OutlinedText(r, text, menuValue, new Color(1f, 0.86f, 0.31f, alpha), 4, new Color(0.055f, 0.07f, 0.17f, alpha));
            GUI.matrix = m;
        }

        // The title-to-menu cover, in screen pixels: a red slab with slanted edges crossing left to right (its leading
        // edge in, then its trailing edge out), a white and a red stripe riding each edge; a plain fade with reduced motion.
        void DrawSweep(float cin, float cout, bool reduced, Color? body = null, Color? rim = null)
        {
            if (cin <= 0 || cout >= 1) return;
            float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height;
            GUI.matrix = Matrix4x4.identity;
            if (reduced)
            {
                Tinted(new Rect(0, 0, W, H), Texture2D.whiteTexture, new Color(0.02f, 0.04f, 0.12f, cin * (1 - cout)));
                return;
            }
            const float Lean = 0.45f;
            Color slab = body ?? menuSet.sweepColor, edge = rim ?? menuSet.sweepEdgeColor;
            var shear = Matrix4x4.identity;
            shear.m01 = -Lean; // x - Lean * y: the edges lean like the art's slashes
            GUI.matrix = shear;
            float span = W + Lean * H + 80, u = H / 1080f;
            float lead = Smooth(cin) * span, trail = Smooth(cout) * span - 80;
            Tinted(new Rect(trail, 0, lead - trail, H), Texture2D.whiteTexture, slab);
            var dark = Color.Lerp(slab, Color.black, 0.45f);
            Tinted(new Rect(trail + (lead - trail) * 0.35f, 0, 90 * u, H), Texture2D.whiteTexture, dark); // a darker slash through it
            Tinted(new Rect(lead, 0, 16 * u, H), Texture2D.whiteTexture, edge);
            Tinted(new Rect(lead + 34 * u, 0, 12 * u, H), Texture2D.whiteTexture, slab);
            Tinted(new Rect(trail - 16 * u, 0, 16 * u, H), Texture2D.whiteTexture, edge);
            Tinted(new Rect(trail - 46 * u, 0, 12 * u, H), Texture2D.whiteTexture, slab);
        }

        static float Smooth(float v) => v * v * (3 - 2 * v);

        // The sweep to the fighter select, over whatever screen is up (DrawScreens, last).
        void DrawWipe()
        {
            if (!wipe.Active || Event.current.type != EventType.Repaint) return;
            var m0 = GUI.matrix;
            var c0 = GUI.color;
            DrawSweep(wipe.CoverIn, wipe.CoverOut, menuSet.reducedMotion || game.reducedMotion);
            GUI.matrix = m0;
            GUI.color = c0;
        }

        // The main menu at rest on its page, dimmed: under the rules screen / the settings panel.
        void DrawTitleArt(float w, float h, float dim)
        {
            LoadMenu();
            if (Event.current.type != EventType.Repaint) return;
            var m0 = GUI.matrix;
            var c0 = GUI.color;
            DrawMenuScreen(false);
            GUI.matrix = m0;
            GUI.color = c0;
            if (dim > 0) Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, dim), false);
        }

        void DrawTitle(float w, float h)
        {
            LoadMenu();
            var f = menuFlow;
            if (Event.current.type == EventType.Repaint)
            {
                var m0 = GUI.matrix;
                var c0 = GUI.color;
                // (drawn before the menu has run again after another screen: at rest, so no stale glow shows for a frame)
                // (but under the sweep to the fighter select the clicked box stays lit as it was)
                bool stale = (f.phase == MainMenuFlow.Phase.Away || Time.frameCount - menuTickFrame > 1) && !wipe.Active;
                if (f.ShowsMenu) DrawMenuScreen(!stale);
                else DrawTitleScreen();
                DrawSweep(f.CoverIn, f.CoverOut, f.reducedMotion);
                GUI.matrix = m0;
                GUI.color = c0;
            }
            if (f.Interactive) HintAt(HintAt(HintAt(24, h - 32, "CLICK", "Select") + 18, h - 32, "STICK + A", "Controller") + 18, h - 32, "ESC · B",
                                      f.page == MainMenuFlow.MainPage ? "Title" : "Back");
        }

        void DrawSettings(float w, float h)
        {
            DrawUnder(w, h, settingsHome); // (the fighter select, dimmed, when it's from there: GameUI.Rules.cs)
            var r = new Rect(w / 2 - 210, h / 2 - 270, 420, 540);
            Fill(new Rect(r.x + 6, r.y + 8, r.width, r.height), new Color(0, 0, 0, 0.5f));
            Fill(r, Cream);
            Frame(r, new Color(Neon.r, Neon.g, Neon.b, 0.8f), 2);
            settingsHead ??= new GUIStyle(title) { fontSize = 40, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleLeft };
            OutlinedText(new Rect(r.x + 28, r.y + 14, r.width - 40, 60), "SETTINGS", settingsHead, Color.white, 2);
            Fill(new Rect(r.x + 28, r.y + 76, 26, 4), Accent, false);
            Fill(new Rect(r.x + 58, r.y + 77, r.width - 90, 2), new Color(Neon.r, Neon.g, Neon.b, 0.8f), false);
            float bw = r.width - 56, by = r.y + 100;
            if (NavButton(new Rect(r.x + 28, by, bw, 56), "GAME RULES", button)) { OpenRules(Screen.Settings); return; }
            by += 68;
            if (NavButton(new Rect(r.x + 28, by, bw, 56), "CONTROLS", button)) OpenControls(Screen.Settings);
            if (NavButton(new Rect(r.x + 28, by + 68, bw, 56), "SOUND", button)) OpenSound(Screen.Settings);
            // GRAPHICS: the preset (LOW / MEDIUM / HIGH / ULTRA) and every option under it (GameUI.Graphics.cs)
            if (NavButton(new Rect(r.x + 28, by + 136, bw, 56), "GRAPHICS:  " + PresetNames[(int)Render.Gfx.Current.preset], button)) OpenGraphics(Screen.Settings);
            // REDUCED MOTION: the victory screen's camera holds still (no pushes or bumps), its background too, lighter effects
            if (NavButton(new Rect(r.x + 28, by + 214, bw, 46), "REDUCED MOTION:  " + (game.reducedMotion ? "ON" : "OFF"), button))
            {
                game.SetReducedMotion(!game.reducedMotion);
                game.PlayUi("ui/menu_move", 0.35f);
            }
            // FX ART: the new effect pack, or the old effects (for comparing in a play-test)
            if (NavButton(new Rect(r.x + 28, by + 270, bw, 46), "FX ART:  " + (View.EffectsView.Fx60On ? "NEW" : "OLD"), button))
            {
                game.SetFx60(!View.EffectsView.Fx60On);
                game.PlayUi("ui/menu_move", 0.35f);
            }
            if (NavButton(new Rect(r.x + 28, by + 336, bw, 46), "◄  BACK (Esc · B)", button)) screen = settingsHome;
        }
    }
}
