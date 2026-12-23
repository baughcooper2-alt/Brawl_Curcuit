// =============================================================================
// GameUI.cs - menus, controller setup, HUD, pause and results, drawn with
// IMGUI so the project needs no scene/prefab/UI assets.
//
// Look ("circuit"): deep navy, neon cyan edges and hot magenta accents, panels and
// buttons with cut (chamfered) corners, a condensed display face for titles and
// numbers and a plain, very readable face for everything you read (both OS fonts,
// with fallbacks). Every menu can be driven by one controller: GameUI.Nav.cs.
//
//   * Fighter select: a Smash-style portrait grid (StreamingAssets/portraits,
//     rendered by tools/portraits) above one big panel per player. Players
//     pick by carrying a chip there with their hand cursor (GameUI.Select.cs).
//   * Controls: a drawing of the selected controller; click any button on it
//     to change what it does. Buttons light up while held on the real pad.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        readonly GameLoop game;
        GUIStyle title, h2, label, small, button, buttonOn, box, card, pct, banner, mono, tileName, chip, bigName, flat, soon, soonQ;
        bool stylesReady;

        enum Screen { Title, Settings, Select, Controls, Sound, Stages, Rules, Graphics, Story, StoryMap, Hub, Lessons, Online, Quick,
                      HubMain, HubPlay, HubOnline, HubCustom, HubSettings, HubStats, HubTraining, HubPick } // (the Hub* screens last: IsHub)
        Screen screen = Screen.HubMain; // the controller-first main menu (GameUI.Hub.cs); F1 there opens QUICK PLAY, F1 there comes back
        int activePlayer;

        // Controls screen state.
        int controlsDevice = -1;      // deviceId of the pad being edited, -1 = keyboard
        ControlPreset controlsPreset; // named preset being edited (instead of a device)
        string popupPath;             // control whose action menu is open
        Vector2 popupAt;

        // Sequential "press a button for each action" remap (generic controllers).
        InputDevice remapDevice;
        PadMap remapMap;
        int remapStep;
        public bool Remapping => remapDevice != null || screen == Screen.Controls;

        public GameUI(GameLoop g) => game = g;

        // --- Textures ---------------------------------------------------------------------------------
        static readonly Dictionary<Color, Texture2D> texCache = new Dictionary<Color, Texture2D>();
        static Texture2D disc;
        static Texture2D roundTex;
        static GUIStyle roundStyle;
        static readonly Dictionary<string, Texture2D> portraits = new Dictionary<string, Texture2D>();

        static Texture2D Tex(Color c)
        {
            if (texCache.TryGetValue(c, out var cached) && cached != null) return cached;
            var t = new Texture2D(1, 1);
            texCache[c] = t;
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        // Anti-aliased white disc, tinted with GUI.color.
        static Texture2D Disc()
        {
            if (disc != null) return disc;
            const int n = 128;
            disc = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(n / 2f - d));
                }
            disc.SetPixels(px);
            disc.Apply();
            return disc;
        }

        // 9-sliced panel with its corners cut off at 45 degrees (the "circuit" look), tinted with GUI.color.
        // edge > 0: just an outline that wide (a frame).
        const int Cut = 10;
        static readonly Dictionary<int, GUIStyle> chamferStyles = new Dictionary<int, GUIStyle>();

        static Texture2D ChamferTex(float edge, Color fill, Color line)
        {
            const int n = Cut * 2 + 4;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    // distance inside the cut-cornered shape (to the nearest edge or corner cut)
                    float d = Mathf.Min(Mathf.Min(fx, n - fx), Mathf.Min(fy, n - fy));
                    d = Mathf.Min(d, (Mathf.Min(fx, n - fx) + Mathf.Min(fy, n - fy) - Cut) / 1.4142f);
                    float a = Mathf.Clamp01(d + 0.5f);
                    var c = edge > 0 && d > edge ? fill : line;
                    if (edge > 0 && d > edge && d < edge + 1) c = Color.Lerp(line, fill, d - edge);
                    px[y * n + x] = new Color(c.r, c.g, c.b, c.a * a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static GUIStyle Chamfer(int edge)
        {
            if (chamferStyles.TryGetValue(edge, out var st)) return st;
            var tex = ChamferTex(edge, edge > 0 ? new Color(1, 1, 1, 0) : Color.white, Color.white);
            st = new GUIStyle { normal = { background = tex }, border = new RectOffset(Cut + 2, Cut + 2, Cut + 2, Cut + 2) };
            chamferStyles[edge] = st;
            return st;
        }

        static GUIStyle Round() => Chamfer(0);

        // A cut-cornered frame (outline) round a rect: tiles, panels, the focus cursor.
        static void Frame(Rect r, Color c, int width = 3)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            Chamfer(Mathf.Clamp(width, 1, 6)).Draw(r, false, false, false, false);
            GUI.color = old;
        }

        // A button face: a cut-cornered panel in `fill` with a 2px `line` edge.
        static Texture2D ButtonTex(Color fill, Color line) => ChamferTex(2, fill, line);

        static void Fill(Rect r, Color c, bool rounded = true)
        {
            var old = GUI.color;
            GUI.color = c;
            if (rounded) { if (Event.current.type == EventType.Repaint) Round().Draw(r, false, false, false, false); }
            else GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Circle(Vector2 c, float radius, Color col)
        {
            var old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - radius, c.y - radius, radius * 2, radius * 2), Disc());
            GUI.color = old;
        }

        static void Line(Vector2 a, Vector2 b, Color c, float width = 2)
        {
            var m = GUI.matrix;
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            // Rotate about `a` in the UI's own (scaled) coordinates. GUIUtility.RotateAroundPivot
            // takes the pivot in unscaled screen pixels, so with the UI scaled to the screen every
            // angled line landed off its spot (stray strokes around Rick's shot-wheel symbols).
            var p = new Vector3(a.x, a.y, 0);
            GUI.matrix = m * Matrix4x4.Translate(p) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, ang)) * Matrix4x4.Translate(-p);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(a.x, a.y - width / 2, (b - a).magnitude, width), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.matrix = m;
        }

        static Texture2D Portrait(string id)
        {
            if (portraits.TryGetValue(id, out var t)) return t;
            t = null;
            string file = Path.Combine(Application.streamingAssetsPath, "portraits", id + ".png");
            if (File.Exists(file))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (!t.LoadImage(File.ReadAllBytes(file))) t = null;
            }
            if (t == null && id.StartsWith("draft_")) t = Portrait(id.Substring(6)); // (the story's full-size Drafts: theirs)
            portraits[id] = t;
            return t;
        }

        // --- Theme: Smash style, still cheap to draw (static, no animation) -------------------------------
        // Heavy italic lettering with thick dark outlines, red slanted banners, a dark stage with a
        // red glow and diagonal slashes. The font is an OS font (Arial Black / Impact) when present.
        static readonly Color Ink = new Color(0.02f, 0.03f, 0.07f);          // text outline, darkest ink
        static readonly Color Cream = new Color(0.08f, 0.1f, 0.18f, 0.97f);   // panel
        static readonly Color Sun = new Color(1f, 0.84f, 0.25f);             // focus / highlight (the controller's cursor)
        static readonly Color Accent = new Color(0.93f, 0.16f, 0.4f);        // primary accent: hot magenta (white text on it)
        static readonly Color Accent2 = new Color(0.45f, 0.3f, 0.98f);       // secondary accent: electric violet (pressed / on)
        static readonly Color Neon = new Color(0.2f, 0.9f, 1f);              // circuit cyan: lines, edges, labels
        static readonly Color Muted = new Color(0.74f, 0.79f, 0.92f);        // secondary text (still high contrast on navy)
        static Font smashFont;
        static Texture2D slantTex, glowTex;

        static Font bodyFont;

        // The first installed of these OS fonts (null: Unity's default).
        static Font PickFont(string[] names, int size)
        {
            var installed = Font.GetOSInstalledFontNames();
            foreach (var n in names)
                if (System.Array.IndexOf(installed, n) >= 0) return Font.CreateDynamicFontFromOSFont(n, size);
            return null;
        }

        // Display face: tall, condensed and heavy (titles, names, numbers, call-outs).
        static Font LoadSmashFont() => PickFont(new[] { "Arial Black", "Impact", "Futura Condensed ExtraBold", "Helvetica Neue" }, 32);

        // Body face: plain and easy to read at small sizes (labels, hints, stats).
        static Font LoadBodyFont() => null; // Unity's default face: what the menus' text boxes are sized for

        // A bar with a slanted right end (Smash's banners / tabs), drawn tinted.
        static void Slant(Rect r, Color c)
        {
            if (slantTex == null)
            {
                slantTex = new Texture2D(256, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float edge = 256 - (64 - y) * 0.55f; // slanted right edge
                        float a = Mathf.Clamp01(edge - x);
                        slantTex.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                slantTex.Apply();
            }
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, slantTex);
            GUI.color = old;
        }

        // A soft white glow (fading out from the middle), tinted with GUI.color.
        static Texture2D GlowTex()
        {
            if (glowTex != null) return glowTex;
            glowTex = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64)) / 64f;
                    glowTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d)));
                }
            glowTex.Apply();
            return glowTex;
        }

        static void Glow(Vector2 c, float radius, Color col)
        {
            var old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - radius, c.y - radius, radius * 2, radius * 2), GlowTex());
            GUI.color = old;
        }

        // Menu backdrop: deep navy with a faint grid and two soft glows (magenta low left, cyan high right). Still.
        static void Backdrop(float w, float h)
        {
            GUI.DrawTexture(new Rect(0, 0, w, h), Tex(new Color(0.03f, 0.04f, 0.09f)));
            var old = GUI.color;
            GUI.color = new Color(Accent.r, Accent.g, Accent.b, 0.22f);
            GUI.DrawTexture(new Rect(-w * 0.25f, h * 0.35f, w * 0.7f, h * 1.1f), GlowTex());
            GUI.color = new Color(Neon.r, Neon.g, Neon.b, 0.14f);
            GUI.DrawTexture(new Rect(w * 0.55f, -h * 0.45f, w * 0.7f, h * 1.1f), GlowTex());
            GUI.color = old;
            var grid = new Color(Neon.r, Neon.g, Neon.b, 0.035f);
            for (float x = 0; x < w; x += 48) GUI.DrawTexture(new Rect(x, 0, 1, h), Tex(grid));
            for (float y = 0; y < h; y += 48) GUI.DrawTexture(new Rect(0, y, w, 1), Tex(grid));
        }

        const int GridSlots = 20, GridColumns = 10;                         // fighters + "coming soon" slots

        // Text never reacts to the mouse. GUI.Label draws its style's hover look whenever the mouse is over it (Unity's
        // DoLabel), and the hover look kept the skin's own white: an outlined word under the mouse went white all through,
        // its outline gone. So every text style (any without a hover background of its own: everything but the buttons,
        // whose box lights up under the mouse) has its hover, pressed and focused looks the same as its normal one, and
        // TextColor recolours them all together.
        static readonly FieldInfo[] styleFields = System.Array.FindAll(
            typeof(GameUI).GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic),
            f => f.FieldType == typeof(GUIStyle));
        readonly HashSet<GUIStyle> calmed = new HashSet<GUIStyle>();

        // (the styles made as they're first drawn too: each one the event after it appears)
        void CalmStyles()
        {
            foreach (var f in styleFields)
                if (f.GetValue(f.IsStatic ? null : this) is GUIStyle st && calmed.Add(st)) Calm(st);
        }

        static GUIStyle Calm(GUIStyle st)
        {
            if (st.hover.background != null) return st; // (a button)
            var n = st.normal;
            foreach (var s in new[] { st.hover, st.active, st.focused, st.onNormal, st.onHover, st.onActive, st.onFocused })
            {
                s.textColor = n.textColor;
                s.background = n.background;
            }
            return st;
        }

        static void TextColor(GUIStyle st, Color c)
        {
            st.normal.textColor = c;
            if (st.hover.background != null) return;
            st.hover.textColor = st.active.textColor = st.focused.textColor = c;
            st.onNormal.textColor = st.onHover.textColor = st.onActive.textColor = st.onFocused.textColor = c;
        }

        // Label with a 1px drop shadow (two draws) so it reads on any colour.
        static void OutlinedText(Rect r, string text, GUIStyle st, Color fill, float thick = 0, Color? outline = null)
        {
            var old = st.normal.textColor;
            TextColor(st, outline ?? Ink);
            if (thick > 0) // Smash-style thick outline: 8 offsets around, plus a drop shadow
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    GUI.Label(new Rect(r.x + Mathf.Cos(a) * thick, r.y + Mathf.Sin(a) * thick, r.width, r.height), text, st);
                }
            GUI.Label(new Rect(r.x + 1 + thick * 0.6f, r.y + 1 + thick * 0.8f, r.width, r.height), text, st);
            TextColor(st, fill);
            GUI.Label(r, text, st);
            TextColor(st, old);
        }

        // Screen header: the game's name small in cyan, the screen's title big, and a neon trace under it
        // ending in a solder pad (with a magenta tick at its start).
        GUIStyle brandStyle;
        void Title(Vector2 at, string text)
        {
            brandStyle ??= new GUIStyle(h2) { fontSize = 13, normal = { textColor = Neon } };
            GUI.Label(new Rect(at.x + 2, at.y - 2, 400, 18), "B R A W L    C I R C U I T", brandStyle);
            var size = title.CalcSize(new GUIContent(text));
            OutlinedText(new Rect(at.x, at.y + 10, size.x + 20, 46), text, title, Color.white, 1.5f);
            float ly = at.y + 58;
            Fill(new Rect(at.x, ly, 26, 4), Accent, false);
            Fill(new Rect(at.x + 30, ly + 1, size.x + 40, 2), new Color(Neon.r, Neon.g, Neon.b, 0.8f), false);
            Line(new Vector2(at.x + size.x + 70, ly + 2), new Vector2(at.x + size.x + 82, ly - 10), new Color(Neon.r, Neon.g, Neon.b, 0.8f), 2);
            Circle(new Vector2(at.x + size.x + 84, ly - 12), 4, Neon);
        }

        void Styles()
        {
            if (stylesReady) return;
            stylesReady = true;
            var accent = Accent2;
            smashFont = LoadSmashFont();
            bodyFont = LoadBodyFont();
            var heavy = smashFont != null ? FontStyle.Italic : FontStyle.BoldAndItalic;
            title = new GUIStyle(GUI.skin.label) { font = smashFont, fontSize = 34, fontStyle = heavy, normal = { textColor = Color.white } };
            h2 = new GUIStyle(GUI.skin.label) { font = smashFont, fontSize = 14, fontStyle = heavy, normal = { textColor = new Color(0.93f, 0.95f, 1f) } };
            label = new GUIStyle(GUI.skin.label) { font = bodyFont, fontSize = 15, normal = { textColor = Color.white }, wordWrap = true };
            small = new GUIStyle(label) { fontSize = 12, normal = { textColor = Muted } };
            var edge = new Color(Neon.r, Neon.g, Neon.b, 0.45f);
            var btnBorder = new RectOffset(Cut + 2, Cut + 2, Cut + 2, Cut + 2);
            button = new GUIStyle(GUI.skin.button)
            {
                font = smashFont, fontSize = 14, fontStyle = heavy, border = btnBorder, padding = new RectOffset(10, 10, 6, 6),
                normal = { background = ButtonTex(new Color(0.1f, 0.13f, 0.24f, 0.97f), edge), textColor = Color.white },
                hover = { background = ButtonTex(Accent, new Color(1f, 0.6f, 0.75f)), textColor = Color.white },
                active = { background = ButtonTex(Accent2, Neon), textColor = Color.white },
            };
            buttonOn = new GUIStyle(button)
            {
                normal = { background = ButtonTex(Accent2, Neon), textColor = Color.white },
                hover = { background = ButtonTex(Accent, new Color(1f, 0.6f, 0.75f)), textColor = Color.white },
            };
            box = new GUIStyle(GUI.skin.box) { border = btnBorder, normal = { background = ButtonTex(Cream, new Color(Neon.r, Neon.g, Neon.b, 0.35f)) }, padding = new RectOffset(18, 18, 14, 14) };
            card = new GUIStyle(box) { padding = new RectOffset(10, 10, 6, 6) };
            pct = new GUIStyle(GUI.skin.label) { font = smashFont, fontSize = 42, fontStyle = heavy, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            banner = new GUIStyle(GUI.skin.label) { font = smashFont, fontSize = 120, fontStyle = heavy, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            mono = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(0.8f, 1f, 0.93f) } };
            tileName = new GUIStyle(GUI.skin.label) { font = smashFont, fontSize = 11, fontStyle = heavy, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white }, clipping = TextClipping.Clip };
            chip = new GUIStyle(GUI.skin.label) { font = smashFont, fontSize = 12, fontStyle = heavy, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white }, clipping = TextClipping.Clip };
            bigName = new GUIStyle(GUI.skin.label) { font = smashFont, fontSize = 24, fontStyle = heavy, normal = { textColor = Color.white }, clipping = TextClipping.Clip };
            flat = new GUIStyle { normal = { background = null }, hover = { background = null }, active = { background = null } };
            soon = new GUIStyle(tileName) { fontSize = 10, wordWrap = true, normal = { textColor = new Color(1, 1, 1, 0.45f) } };
            soonQ = new GUIStyle(tileName) { fontSize = 30, normal = { textColor = new Color(1, 1, 1, 0.25f) } };
        }

        GUIStyle toastStyle, fightLabel, pickStyle, cursorTag, stageStyle, enterStyle, hintStyle, portStyle, cpuStyle, pickingStyle;

        static Color PortColor(int i) => Mats.Hex(FighterView.PortColors[i % 4]);
        static Color TeamColor(int t) => Mats.Hex(FighterView.TeamColors[((t % 4) + 4) % 4]);
        GUIStyle teamIconStyle;

        // Called from GameLoop.Update (input polling must not run in OnGUI).
        // Drives the menus from controllers and the keyboard; returns true to start the match.
        public bool StartPressedOnPad()
        {
            if (TickWipe()) return false; // (the sweep to the fighter select is up: nothing can be pressed)
            if (remapDevice != null)
            {
                TickRemap();
                return false;
            }
            if (IsHub(screen)) return game.StartingFor < 0 && TickHub(); // (nothing pressed while a match is starting)
            var kb = Keyboard.current;
            if (screen == Screen.Quick) return TickQuick();
            if (screen == Screen.Title && kb != null && kb.f1Key.wasPressedThisFrame) { OpenQuick(); return false; } // (back to QUICK PLAY)
            if (screen == Screen.Controls)
            {
                var (dir, confirm, back) = MenuInputAll();
                if (back)
                {
                    if (popupPath != null) popupPath = null;
                    else screen = settingsBack;
                    return false;
                }
                NavTick(dir, confirm); // move between and press the screen's buttons with the controller
                return false;
            }
            if (screen == Screen.Sound)
            {
                TickSound();
                return false;
            }
            if (screen == Screen.Graphics)
            {
                TickGraphics();
                return false;
            }
            if (screen == Screen.Title)
            {
                TickTitle();
                return false;
            }
            if (screen == Screen.Settings)
            {
                TickSettings();
                return false;
            }
            if (screen == Screen.Rules)
            {
                TickRules();
                return false;
            }
            if (screen == Screen.Stages)
            {
                var (dir, confirm, back) = MenuInputAll();
                if (StagesBusy) return false; // (a stage picked or leaving: its squeeze and fade play out first)
                if (back) LeaveStages();
                else
                {
                    // Y (a controller) / F: SHOW the next kind of stage
                    bool show = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
                    foreach (var g in Gamepad.all) show |= g.buttonNorth.wasPressedThisFrame;
                    if (show) { NextStageFilter(); UiClick(); }
                    NavTick(dir, confirm); // move between the stages and press one with the controller
                }
                return false;
            }
            return TickSelect();
        }

        // Which player a controller belongs to (-1: nobody, so it drives whoever is picking).
        int OwnerOf(InputDevice d)
        {
            for (int i = 0; i < game.players.Count; i++)
            {
                var c = game.players[i].control;
                if (Controllers.Uses(c, d)) return i;
            }
            return -1;
        }

        Vector2 lastMouse;
        bool mouseMoved;

        // Menu buttons that aren't about picking (players, stage, stocks).
        void MenuStep(Controllers.MenuInput mi)
        {
            if (mi.add) AddPlayer();
            if (mi.remove && game.players.Count > 2) RemovePlayer(game.players.Count - 1);
            if (mi.stagePrev) SetStage(StageChoices().IndexOf(game.StageEntry) - 1);
            if (mi.stageNext) SetStage(StageChoices().IndexOf(game.StageEntry) + 1);
            if (mi.stocksDown || mi.stocksUp) StepFooter(mi.stocksUp ? 1 : -1); // (a time battle's time: GameUI.Rules.cs)
        }

        void AddPlayer()
        {
            if (game.players.Count >= 4) return;
            var ids = GameData.CharacterOrder;
            game.players.Add(new PlayerSetup { charId = ids[game.players.Count % ids.Count], control = "cpu", cpuLevel = 3, team = game.players.Count % 2 });
            game.SaveSetup();
        }

        void RemovePlayer(int i)
        {
            if (game.players.Count <= 2 || i < 0 || i >= game.players.Count) return;
            game.players.RemoveAt(i);
            // Slots shift down: chips go back onto their fighters, hands keep their spot.
            for (int k = 0; k < 4; k++) { tokenTile[k] = -1; tokenHeldBy[k] = -1; holding[k] = -1; }
            for (int k = i; k < 3; k++) { handPos[k] = handPos[k + 1]; handPlaced[k] = handPlaced[k + 1]; }
            handPlaced[3] = false;
            if (activePlayer >= game.players.Count) activePlayer = 0;
            game.SaveSetup();
        }

        void TickRemap()
        {
            if (remapDevice == null || !remapDevice.added)
            {
                remapDevice = null;
                return;
            }
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                remapDevice = null;
                return;
            }
            string btn = Controllers.FirstPressedButton(remapDevice);
            if (btn == null) return;
            remapMap.buttons[remapStep] = new[] { btn };
            remapStep++;
            if (remapStep >= 6)
            {
                Controllers.SaveMap(remapDevice, remapMap);
                game.Toast("Saved mapping for " + Controllers.Describe(remapDevice));
                remapDevice = null;
            }
        }

        public void Draw()
        {
            Styles();
            CalmStyles();
            NavBeginDraw();
            DrawScreens();
            NavEndDraw();
        }

        void DrawScreens()
        {
            float s = UnityEngine.Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float w = UnityEngine.Screen.width / s, h = 720;
            // (under the sweep to the fighter select the screens are only drawn: no click or key reaches their buttons)
            if (wipe.Active && Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
            if (game.mode == GameLoop.Mode.Error)
            {
                GUILayout.BeginArea(new Rect(w / 2 - 380, 120, 760, 400), box);
                GUILayout.Label("BRAWL CIRCUIT", title);
                GUILayout.Label(game.error, label);
                GUILayout.EndArea();
                return;
            }
            // On the fighter select the hand is the mouse pointer.
            // (the hub menus: no pointer unless the mouse itself is moving it)
            // (in a match: no pointer either, until the mouse moves; a key or a button hides it again)
            bool handCursor = game.mode == GameLoop.Mode.Menu ? screen == Screen.Select || (IsHub(screen) && !hubMouse) : !PointerMoved();
            if (Cursor.visible == handCursor) Cursor.visible = !handCursor;
            if (game.mode == GameLoop.Mode.Menu)
            {
                if (IsHub(screen)) DrawHub();
                else if (screen == Screen.Quick) { Backdrop(w, h); DrawQuick(w, h); }
                else if (screen == Screen.Title) DrawTitle(w, h);
                else if (screen == Screen.Settings) DrawSettings(w, h);
                else if (screen == Screen.Rules) DrawRules(w, h);
                else
                {
                    if (screen == Screen.Select) SelectBackdrop(w, h);
                    else Backdrop(w, h);
                    if (screen == Screen.Select) DrawSelect(w, h);
                    else if (screen == Screen.Sound) DrawSound(w, h);
                    else if (screen == Screen.Graphics) DrawGraphics(w, h);
                    else if (screen == Screen.Stages) DrawStages(w, h);
                    else DrawControls(w, h);
                }
            }
            else { HubLeave(); DrawMatch(w, h); DrawQuickStrip(w, h); }
            if (!string.IsNullOrEmpty(game.toast) && Time.unscaledTime < game.toastUntil)
                GUI.Label(new Rect(w - 420, 14, 400, 30), game.toast, toastStyle ?? (toastStyle = new GUIStyle(label) { alignment = TextAnchor.UpperRight }));
            if (game.musicOn) DrawNowPlaying(game.mode == GameLoop.Mode.Menu ? 66 : 16);
            DrawWipe(); // over everything
        }

        // "Now playing": as each song starts, a banner slides in from the left with its title
        // (top left: under the screen title on menus), stays a few seconds, then slides away.
        GUIStyle npLabel, npTitle, npSource;

        void DrawNowPlaying(float y)
        {
            var music = game.music;
            var track = music?.Now;
            if (track == null) return;
            float age = Time.unscaledTime - music.startedAt;
            if (age > 5.5f) return;
            float show = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / 0.35f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((age - 4.9f) / 0.5f)));
            if (npTitle == null)
            {
                npLabel = new GUIStyle(h2) { fontSize = 12, normal = { textColor = Sun } };
                npTitle = new GUIStyle(h2) { fontSize = 22, normal = { textColor = Color.white } };
                npSource = new GUIStyle(h2) { fontSize = 14, normal = { textColor = new Color(0.8f, 0.82f, 0.9f) } };
            }
            string title = track.title ?? track.file;
            float tw = npTitle.CalcSize(new GUIContent(title)).x;
            float sw = string.IsNullOrEmpty(track.source) ? 0 : npSource.CalcSize(new GUIContent(track.source)).x + 12;
            float bw = Mathf.Max(tw + sw, 120) + 70, x = -bw * (1 - show);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, show);
            Slant(new Rect(x - 10, y, bw + 10, 54), new Color(0, 0, 0, 0.72f * show)); // Slant sets its own tint
            Slant(new Rect(x - 10, y + 50, bw - 14, 4), new Color(Accent.r, Accent.g, Accent.b, show));
            GUI.Label(new Rect(x + 18, y + 3, 200, 18), "♪  NOW PLAYING", npLabel);
            OutlinedText(new Rect(x + 18, y + 18, tw + 10, 32), title, npTitle, Color.white, 1.5f);
            if (sw > 0) GUI.Label(new Rect(x + 18 + tw + 12, y + 25, sw, 24), track.source, npSource);
            GUI.color = old;
        }

        // --- Fighter select ---------------------------------------------------------------------------------
        List<string> ControlOptions()
        {
            var o = new List<string> { "kbA", "kbB" };
            foreach (var d in Controllers.Pads()) o.Add("pad:" + d.deviceId);
            var jl = Controllers.FindJoyCon(true);
            var jr = Controllers.FindJoyCon(false);
            if (jl != null && jr != null) o.Add("joycons:" + jl.deviceId + ":" + jr.deviceId);
            o.Add("cpu");
            return o;
        }

        static string ControlLabel(string c)
        {
            if (c == "kbA") return "Keyboard A";
            if (c == "kbB") return "Keyboard B";
            if (c == "cpu") return "CPU";
            if (Controllers.IsJoyConPair(c)) return GameLoop.PadMissing(c) ? "Controller: press L + R" : "Joy-Con pair (L+R)";
            if (c.StartsWith("pad:"))
            {
                var d = GameLoop.DeviceById(int.Parse(c.Substring(4)));
                return d != null ? Controllers.Describe(d) : "Controller: press L + R";
            }
            return c;
        }

        void DrawSelect(float w, float h)
        {
            if (Event.current.type == EventType.Repaint) PreloadStagePictures(); // (the stage select's pictures, ahead of it)
            var ids = GameData.CharacterOrder;
            var e = Event.current;
            screenW = w;
            screenH = h;
            SyncTokens();
            if (e.type == EventType.Repaint)
            {
                hotspots.Clear();
                // The mouse only moves its hand when it actually moves, so a mouse
                // left resting somewhere doesn't fight the controllers.
                mouseMoved = (e.mousePosition - lastMouse).sqrMagnitude > 1f;
                lastMouse = e.mousePosition;
            }
            // READY TO FIGHT! (GameUI.Ready.cs): while it's up a click on it starts the match and a right-click anywhere
            // puts it away (the hand still free); once the match is starting, nothing else takes a click
            if (e.type == EventType.MouseDown && (readyAt >= 0 || game.StartingFor >= 0))
            {
                if (game.StartingFor >= 0) e.Use();
                else if (e.button == 1)
                {
                    DismissReady();
                    e.Use();
                }
                else if (e.button == 0 && InBanner(e.mousePosition, w, h))
                {
                    if (!Remapping) startRequested = true;
                    e.Use();
                }
            }

            // Header (GameUI.SelectLook.cs): ◀ back (to the play menu, or the title menu from TRAINING / DEV MODE), BRAWL CIRCUIT / CHOOSE YOUR FIGHTER, then on the right
            // the game mode (solo / team battle on PLAY: click to switch; TRAINING / DEV MODE come from the title menu),
            // SETTINGS (controls, sound, performance) and CONTROLS. (Who the mouse and keys drive is on their player's panel: MOUSE HAND.)
            SelStyles();
            LookArrow(new Rect(20, 20, 30, 38), -1, BackFromSelect);
            var modeR = new Rect(w - 562, 20, 208, 38);
            if (game.training || game.devMode) LookButton(modeR, game.training ? "TRAINING" : "DEV MODE", true, () => { });
            else LookButton(modeR, game.teamBattle ? "TEAM BATTLE" : "SOLO BATTLE", game.teamBattle, () =>
            {
                game.teamBattle = !game.teamBattle;
                game.SaveSetup();
            });
            LookButton(new Rect(w - 340, 20, 142, 38), "SETTINGS", false, () => OpenSettings(Screen.Select));
            LookButton(new Rect(w - 184, 20, 160, 38), "CONTROLS", false, () => OpenControls(Screen.Select));
            {
                // the brand, a slash, the screen's name (shrunk to fit before the mode button on a narrow screen)
                float bx = 60, brandW = selBrand.CalcSize(new GUIContent("BRAWL CIRCUIT")).x;
                LeanText(new Rect(bx, 16, brandW + 10, 40), "BRAWL CIRCUIT", selBrand, Color.white);
                Plate(new Rect(bx + 4, 54, brandW, 4), Accent, Accent, 0);
                float sx = bx + brandW + 22;
                Line(new Vector2(sx, 60), new Vector2(sx + 12, 14), new Color(SelEdge.r, SelEdge.g, SelEdge.b, 0.8f), 2);
                float tx = sx + 24, room = modeR.x - 20 - tx, tw = selHead.CalcSize(new GUIContent("CHOOSE YOUR FIGHTER")).x;
                float k = Mathf.Clamp(room / Mathf.Max(1, tw), 0.35f, 1);
                ScaledAbout(new Vector2(tx, 37), k, () => LeanText(new Rect(tx, 10, tw + 20, 56), "CHOOSE YOUR FIGHTER", selHead, Color.white, 2));
            }

            // Grid of squares: the fighters, "coming soon" slots, and RANDOM last, packed edge to edge like Smash's (no gaps:
            // each square's frame is drawn in a second pass, on top, so a lit one's highlight isn't covered by its neighbour).
            // (more columns as the roster grows, so it stays three rows; the squares shrink if the grid would still push the
            // player cards down into the footer: cards PanelH high, the footer from h - 102)
            int slotsN = GridSlotCount, cols = Mathf.Max(GridColumns, Mathf.CeilToInt(slotsN / 3f)), rows = (slotsN + cols - 1) / cols;
            float gap = 0, y0 = 72;
            float tile = Mathf.Min(104, (w - 60 - (cols - 1) * gap) / cols, (h - 102 - 14 - PanelH - 14 - y0) / rows - gap);
            float gx0 = (w - (cols * tile + (cols - 1) * gap)) / 2;
            if (tiles.Length != slotsN) tiles = new Rect[slotsN];
            for (int i = 0; i < slotsN; i++)
                tiles[i] = new Rect(gx0 + (i % cols) * (tile + gap), y0 + (i / cols) * (tile + gap), tile, tile);
            if (!selectUnder) MouseOnGrid(); // (under a panel: its hands stay put)
            UpdatePreviews();
            UpdateTileHover(); // (each square's eased hover: GameUI.SelectFeel.cs)
            if (Event.current.type == EventType.Repaint) DrawTileGlows();
            for (int i = 0; i < slotsN; i++)
            {
                var r = tiles[i];
                // pointed at: eased in and out like the menu's boxes (GameUI.SelectFeel.cs), in the colour of the hand that lit it
                float hov = i < tileHover.Length ? tileHover[i] : 0;
                int lit = hov > 0.001f ? tileLitBy[i] : -1;
                // coming in: each square pops up in turn (left to right, top to bottom), springing a little past its size
                float k = IntroK(0.05f + Mathf.Min(i * 0.012f, 0.45f), 0.3f);
                var m0 = GUI.matrix;
                var c0 = GUI.color;
                if (k < 1)
                {
                    GUIUtility.ScaleAroundPivot(Vector2.one * Mathf.Max(0.01f, Mathf.LerpUnclamped(0.4f, 1, EaseOutBack(k))), r.center);
                    GUI.color = new Color(1, 1, 1, Mathf.Clamp01(k * 2.5f));
                }
                float squeeze = SelSqueeze("tile" + i); // (a fighter locked in on it)
                if (squeeze < 1) GUIUtility.ScaleAroundPivot(Vector2.one * squeeze, r.center);
                if (i == RandomSlot) DrawRandomTile(r, lit, PickerOf(i), hov);
                else if (i < ids.Count) DrawTile(r, ids[i], lit, PickerOf(i), hov, k < 1); // (its frame below, once it's in)
                else
                {
                    Fill(r, new Color(0.04f, 0.06f, 0.13f, 0.7f), false);
                    Frame(r, new Color(SelEdge.r, SelEdge.g, SelEdge.b, 0.15f), 1);
                    GUI.Label(new Rect(r.x, r.y + 6, r.width, r.height * 0.55f), "?", soonQ);
                    GUI.Label(new Rect(r.x + 4, r.yMax - 32, r.width - 8, 28), "COMING SOON", soon);
                }
                GUI.matrix = m0;
                GUI.color = c0;
            }
            // the squares' frames, over the packed grid: the plain ones first, then the lit / picked ones on top of those
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Mathf.Min(slotsN, ids.Count); i++)
                {
                    if (i == RandomSlot || IntroK(0.05f + Mathf.Min(i * 0.012f, 0.45f), 0.3f) < 1) continue;
                    float hov = i < tileHover.Length ? tileHover[i] : 0;
                    int lit = hov > 0.001f ? tileLitBy[i] : -1;
                    bool raised = lit >= 0 || PickerOf(i) >= 0;
                    if (raised != (pass == 1)) continue;
                    float squeeze = SelSqueeze("tile" + i);
                    var m0 = GUI.matrix;
                    if (squeeze < 1) GUIUtility.ScaleAroundPivot(Vector2.one * squeeze, tiles[i].center);
                    DrawTileFrame(tiles[i], lit, PickerOf(i), hov);
                    GUI.matrix = m0;
                }
            DrawPickTags();

            // Player cards (Smash's): big, side by side, the portrait on the left, the fighter's series logo and name on the
            // right; a small + PLAYER / + CPU pair at their right while there's room for another.
            float py = y0 + rows * (tile + gap) + 14;
            int n = game.players.Count, slots = n;
            float sideAdd = n < 4 ? 98 : 0; // (the add buttons' column)
            float pgap = 14, pw = Mathf.Min(540, (w - 56 - sideAdd - (slots - 1) * pgap) / slots), ph = PanelH;
            float px0 = (w - sideAdd - (slots * pw + (slots - 1) * pgap)) / 2;
            for (int i = 0; i < n; i++) panelRects[i] = new Rect(px0 + i * (pw + pgap), py, pw, ph);
            for (int i = 0; i < n; i++)
            {
                // coming in: the panels rise into place one after another
                float k = EaseOutCubic(IntroK(0.25f + i * 0.07f, 0.4f));
                var m0 = GUI.matrix;
                if (k < 1) GUI.matrix = m0 * Matrix4x4.Translate(new Vector3(0, (1 - k) * 260, 0));
                bool changed = DrawPlayerPanel(panelRects[i], i);
                GUI.matrix = m0;
                if (changed) break;
            }
            if (n < 4)
            {
                // add another: a person (the first keyboard side / controller nobody has) or a CPU; a controller can still join
                // by pressing L + R, and X / Y adds one too
                float hx = px0 + n * (pw + pgap) - pgap + 12, bw = sideAdd - 14, bh = 52;
                float by = py + ph / 2 - bh - 4;
                AddButton(new Rect(hx, by, bw, bh), "+ PLAYER", "add player", AddHumanPlayer);
                AddButton(new Rect(hx, by + bh + 8, bw, bh), "+ CPU", "add cpu", AddPlayer);
                HintAt(hx + 4, by + bh * 2 + 16, "L+R", "Join");
            }

            // Footer: stage, stocks, fight, and the button guide.
            float fy = h - 96;
            LeanText(new Rect(30, fy - 12, 160, 30), "STAGE", selFooter, Color.white);
            int st = StageChoices().IndexOf(game.StageEntry);
            LookArrow(new Rect(28, fy + 18, 40, 40), -1, () => SetStage(st - 1));
            var stR = new Rect(72, fy + 18, 280, 40);
            // the panel itself opens the stage grid (click it, or point a hand at it and press A)
            HotButton(stR, "", flat, () => OpenStages());
            float stH = SelHover("stage", stR.Contains(e.mousePosition) || HandOver(stR, out _), true);
            Plate(stR, SelNavy, Color.Lerp(SelEdge, Sun, stH), stH > 0.5f ? 3 : 2, 0.15f);
            // a little picture of the stage (a "?" for Random), then its name
            var thumbR = new Rect(stR.x + 3, stR.y + 3, 60, 34);
            var thumb = game.stageId == "random" ? null : StageThumb(game.stageId);
            if (thumb != null) GUI.DrawTexture(thumbR, thumb, ScaleMode.ScaleAndCrop);
            else
            {
                Fill(thumbR, new Color(0.25f, 0.25f, 0.32f), false);
                OutlinedText(thumbR, "?", stageQ ?? (stageQ = new GUIStyle(title) { fontSize = 26, alignment = TextAnchor.MiddleCenter }), Color.white, 1.5f);
            }
            string stName = game.stageId == "random" ? "RANDOM" : GameData.Stage(game.stageId).name;
            var stEmb = game.stageId == "random" ? null : StageEmblem(game.stageId, game.stageBf);
            if (stEmb != null) GUI.DrawTexture(new Rect(stR.x + 68, stR.y + 7, 26, 26), stEmb, ScaleMode.ScaleToFit);
            float stNx = stR.x + (stEmb != null ? 98 : 70);
            var stSeries = SeriesEmblem(game.stageId); // (its world's emblem, beside the name; none for a stage tied to no series)
            if (stSeries != null)
            {
                stNx += DrawEmblemAt(stNx, stR.y + 7, 26, stSeries, Color.white, Ink, 1.2f) + 4;
            }
            FitLeanText(new Rect(stNx, stR.y, stR.xMax - 8 - stNx, stR.height), stName.ToUpper(), stageStyle ?? (stageStyle = new GUIStyle(selFooter) { fontSize = 20, alignment = TextAnchor.MiddleCenter }), Color.white, 1);
            LookArrow(new Rect(356, fy + 18, 40, 40), 1, () => SetStage(st + 1));
            HintAt(HintAt(30, fy + 64, "L/R", "Stage") + 14, fy + 64, "A", "All stages");
            DrawRulesFooter(428, fy); // STOCK (or TIME), and the RULES plate (GameUI.Rules.cs)
            // the general prompts, compact, at the bottom right
            Hints(h - 21, w - 220, ("A", "Lock in"), ("B", "Choose again"), ("STICK", "Point"));

            // Once every chip is down, READY TO FIGHT! over everything (GameUI.Ready.cs), and the hands on top of it (they're
            // the cursor); as the match starts they go under its dark.
            if (selectUnder) return; // (under a panel: no banner, no hands)
            bool going = game.StartingFor >= 0;
            if (going) DrawHands();
            DrawReadyBanner(w, h);
            if (!going) DrawHands();
            // back from the stage select: fading up from its dark
            float back = (Time.unscaledTime - selectReturnAt) / StagesFadeTime;
            if (back < 1 && Event.current.type == EventType.Repaint) Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.05f, 1 - SelEase(Mathf.Clamp01(back))), false);
        }

        // Button prompts: a key cap with its label. Hints: a row of them centred on centreX.
        GUIStyle hintKey, hintText;
        void HintStyles()
        {
            hintKey ??= new GUIStyle(chip) { fontSize = 11, normal = { textColor = Ink } };
            hintText ??= new GUIStyle(small) { fontSize = 12, wordWrap = false, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.86f, 0.9f, 1f) } };
        }

        // The glyph family the prompts show: the controller used last (else the first one plugged in) as PlayStation,
        // Nintendo or Xbox (the default for any other pad). Null: no controller, the keyboard's own keys are shown.
        string GlyphFamily()
        {
            var pads = Controllers.Pads();
            var d = hubLastPad != null && pads.Contains(hubLastPad) ? hubLastPad : pads.Count > 0 ? pads[0] : null;
            if (d == null) return null;
            return Controllers.IsPlayStation(d) ? "ps" : Controllers.IsNintendo(d) ? "nintendo" : "xbox";
        }

        // A button's glyph (ui/kit/prompts/<family>-<button>.png) by what it does in the game's own (Xbox) names: a b x y,
        // lb rb lt rt, start select, ls rs, dpad-up / -down / -left / -right. Null: no controller or no picture.
        // (Nintendo pads confirm with A on the right: the game maps it there, so A / B are A / B on every family.)
        Texture2D Glyph(string button)
        {
            string fam = GlyphFamily();
            if (fam == null) return null;
            string n = button.ToLowerInvariant();
            if (fam == "ps")
                n = n switch
                {
                    "a" => "cross", "b" => "circle", "x" => "square", "y" => "triangle", "lb" => "l1", "rb" => "r1", "lt" => "l2", "rt" => "r2",
                    "start" => "options", "select" => "share", "ls" => "l3", "rs" => "r3", _ => n,
                };
            else if (fam == "nintendo")
                n = n switch { "lb" => "l", "rb" => "r", "lt" => "zl", "rt" => "zr", "start" => "plus", "select" => "minus", _ => n };
            if (fam == "xbox") // the 2D asset pack's own gamepad set (generic A / B / X / Y, bumpers, triggers, sticks, d-pad)
            {
                string bn = n == "start" ? "menu" : n == "select" ? "view" : n.StartsWith("dpad") ? "dpad" : n;
                var pk = Kit("bc/Prompts/Gamepad/" + bn + ".png");
                if (pk != null) return pk;
            }
            return Kit("prompts/" + fam + "-" + n + ".png");
        }

        // A hint's key as glyphs ("A", "X/Y", "L / R", "START", "D-PAD"), or null to letter it.
        List<Texture2D> HintGlyphs(string key)
        {
            if (GlyphFamily() == null) return null;
            var list = new List<Texture2D>();
            foreach (var part in key.Split('/'))
            {
                string p = part.Trim().ToUpperInvariant();
                string b = p switch { "L" => "lb", "R" => "rb", "D-PAD" => "dpad-up", _ => p };
                var g = b.Length > 0 ? Glyph(b) : null;
                if (g == null) return null;
                list.Add(g);
            }
            return list;
        }

        const float HintGlyph = 24;

        float HintWidth(string key, string what)
        {
            HintStyles();
            var gl = HintGlyphs(key);
            float kw = gl != null ? gl.Count * (HintGlyph + 2) - 2 : Mathf.Max(22, hintKey.CalcSize(new GUIContent(key)).x + 10);
            return kw + 5 + hintText.CalcSize(new GUIContent(what)).x;
        }

        // One prompt at (x, y); returns where it ends.
        float HintAt(float x, float y, string key, string what)
        {
            HintStyles();
            float tw = hintText.CalcSize(new GUIContent(what)).x;
            var gl = HintGlyphs(key);
            if (gl != null)
            {
                for (int i = 0; i < gl.Count; i++) GUI.DrawTexture(new Rect(x + i * (HintGlyph + 2), y - 2, HintGlyph, HintGlyph), gl[i], ScaleMode.ScaleToFit);
                float gx = x + gl.Count * (HintGlyph + 2) - 2;
                GUI.Label(new Rect(gx + 5, y - 2, tw + 4, 24), what, hintText);
                return gx + 5 + tw;
            }
            float kw = Mathf.Max(22, hintKey.CalcSize(new GUIContent(key)).x + 10);
            var kr = new Rect(x, y, kw, 20);
            Fill(kr, new Color(0.88f, 0.93f, 1f));
            GUI.Label(kr, key, hintKey);
            GUI.Label(new Rect(kr.xMax + 5, y - 2, tw + 4, 24), what, hintText);
            return kr.xMax + 5 + tw;
        }

        void Hints(float y, float centreX, params (string key, string what)[] items)
        {
            // on the keyboard the hints name its keys, not a controller's buttons
            if (Event.current.type == EventType.Repaint) TrackInputDevice();
            if (!UsePadGlyphs)
                for (int i = 0; i < items.Length; i++) items[i].key = KeyboardHint(items[i].key);
            float total = 0;
            foreach (var (k, t) in items) total += HintWidth(k, t) + 16;
            float x = centreX - (total - 16) / 2;
            foreach (var (k, t) in items) x = HintAt(x, y, k, t) + 16;
        }

        static string KeyboardHint(string pad)
        {
            switch (pad)
            {
                case "A": return "ENTER";
                case "B": return "ESC";
                case "START": return "ESC";
                case "D-PAD": return "ARROWS";
                case "STICK": return "MOUSE";
                default: return pad;
            }
        }

        // The stage grid (the stage panel on the fighter select opens it): every stage's picture and name, Random
        // last, the current one framed; pick one to go back with it. The PLATFORMS switch adds the standard
        // platforms to every stage without its own. Mouse or controller (B / Esc: back).
        GUIStyle stageGridHint;
        GUIStyle stageTileName;
        void DrawStages(float w, float h)
        {
            var e = Event.current;
            TickStagesLeave();
            bool busy = StagesBusy; // (a stage picked or leaving: no more picks)
            // coming in from the fighter select: the dark lifts, the squares pop in one after another, the close-up panel
            // slides in from the right (OpenStages)
            float fadeIn = StagesK(0, 0.22f);
            Title(new Vector2(28 - (1 - EaseOutCubic(StagesK(0, 0.3f))) * 60, 10), "CHOOSE A STAGE");
            if (NavButton(new Rect(w - 210, 14, 184, 40), "◄  BACK (Esc · B)", button)) LeaveStages();
            // the stage's form: BATTLEFIELD (its platforms) or FLAT (the main deck alone)
            if (NavButton(new Rect(w - 480, 14, 256, 40), "FORM:  " + (game.stageFlat ? "FLAT" : "BATTLEFIELD"), game.stageFlat ? button : buttonOn))
            {
                game.stageFlat = !game.stageFlat;
                game.SaveSetup();
            }
            // SHOW: every stage and form, or one kind only (Battlefield, Walk-Off, Closed, Open): the button, or Y / F
            string fl = StageFilterName(game.stageFilter);
            var showR = new Rect(w - 840, 14, 344, 40);
            if (NavButton(showR, "      SHOW:  " + fl + "  ▸", game.stageFilter >= 0 ? buttonOn : button)) NextStageFilter();
            if (game.stageFilter >= 0 && EmblemTex(game.stageFilter) is Texture2D sfe) GUI.DrawTexture(new Rect(showR.x + 12, showR.y + 7, 26, 26), sfe, ScaleMode.ScaleToFit);
            var l = StageChoices();
            // the grid of pictures on the left (like Smash: pictures only, the type emblem in a corner), the close-up panel on the right
            float panelW = Mathf.Clamp(w * 0.31f, 300, 520), y0 = 84, bottom = h - 96;
            float gx0 = 28, gx1 = w - panelW - 52;
            // each tile: the stage's picture (16:9) over a band with its name; as big as fits, up to 400 across
            int cols = Mathf.Clamp(l.Count <= 4 ? 2 : 3, 1, 14), rows;
            float gap = 14, tw, th, band;
            while (true)
            {
                rows = (l.Count + cols - 1) / cols;
                tw = Mathf.Min(400, (gx1 - gx0 - (cols - 1) * gap) / cols);
                band = Mathf.Round(Mathf.Clamp(tw * 0.12f, 22, 44));
                th = tw * 0.5625f + band;
                if (rows * (th + gap) > bottom - y0 && cols < 14)
                {
                    // too tall: the same columns, smaller tiles, before another column
                    float fitH = (bottom - y0) / rows - gap;
                    float fitW = (fitH - 22) / 0.5625f;
                    if (fitW >= 200 && fitW < tw) { tw = fitW; band = Mathf.Round(Mathf.Clamp(tw * 0.12f, 22, 44)); th = tw * 0.5625f + band; }
                }
                if (rows * (th + gap) <= bottom - y0 || cols >= 14) break;
                cols++;
            }
            float x0 = gx0 + ((gx1 - gx0) - (cols * tw + (cols - 1) * gap)) / 2;
            string showId = null; bool showBf = false;
            for (int i = 0; i < l.Count; i++)
            {
                var (id, bf) = GameLoop.SplitEntry(l[i]);
                var r = new Rect(x0 + (i % cols) * (tw + gap), y0 + (i / cols) * (th + gap), tw, th);
                bool picked = NavButton(r, "", flat);
                bool hover = !busy && (r.Contains(e.mousePosition) || (navFocus.HasValue && SameRect(navFocus.Value, r)));
                if (hover) { showId = id; showBf = bf; }
                // lit eased in and out like the menu's boxes (GameUI.SelectFeel.cs): it grows a touch, brightens, and eases
                // into its close-up drift; the menu's hover sound as the mouse lands on it; a squeeze when it's picked
                string hk = "stage" + l[i];
                float hv = SelHover(hk, hover || (stagePickId != null && stagePickKey == hk), r.Contains(e.mousePosition));
                float he = SelEase(hv);
                float k = StagesK(0.06f + Mathf.Min(i * 0.012f, 0.4f), 0.26f);
                var m0 = GUI.matrix;
                var c0 = GUI.color;
                if (k < 1)
                {
                    GUIUtility.ScaleAroundPivot(Vector2.one * Mathf.Max(0.01f, Mathf.LerpUnclamped(0.5f, 1, EaseOutBack(k))), r.center);
                    GUI.color = new Color(1, 1, 1, Mathf.Clamp01(k * 2.5f));
                }
                float grow = (SelCalm ? 1 : 1 + 0.035f * he) * SelSqueeze(hk);
                if (grow != 1) GUIUtility.ScaleAroundPivot(Vector2.one * grow, r.center);
                Fill(r, new Color(0.04f, 0.06f, 0.12f, 0.95f));
                var pic = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - band - 2);
                // the name band under the picture: the stage's name, sized to fit, lit with the tile
                var nb = new Rect(r.x + 2, pic.yMax, r.width - 4, band - 2);
                Fill(nb, Color.Lerp(new Color(0.06f, 0.09f, 0.2f, 0.98f), new Color(0.1f, 0.22f, 0.48f, 1f), he), false);
                Fill(new Rect(nb.x, nb.y, nb.width, 2), Color.Lerp(new Color(SelEdge.r, SelEdge.g, SelEdge.b, 0.5f), Neon, he), false);
                string nm = id == "random" ? "RANDOM" : (GameData.Stage(id)?.name ?? id).ToUpperInvariant();
                stageTileName ??= new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, wordWrap = false };
                int fs = Mathf.RoundToInt(band * 0.56f);
                stageTileName.fontSize = fs;
                while (fs > 10 && stageTileName.CalcSize(new GUIContent(nm)).x > nb.width - 12) stageTileName.fontSize = --fs;
                OutlinedText(nb, nm, stageTileName, Color.Lerp(new Color(0.88f, 0.92f, 1f), Color.white, he), 1.5f);
                var thumb = id == "random" ? null : TryStageThumb(id);
                if (thumb != null)
                {
                    // under the pointer the picture comes alive: it drifts slowly across, a little closer
                    float ta = thumb.width / (float)thumb.height, pa = pic.width / pic.height;
                    var tc = ta > pa ? new Rect((1 - pa / ta) / 2, 0, pa / ta, 1) : new Rect(0, (1 - ta / pa) / 2, 1, ta / pa);
                    if (he > 0)
                    {
                        float zk = Mathf.Lerp(1, 0.84f, he), t = Time.unscaledTime * 0.35f;
                        tc = new Rect(tc.x + tc.width * (1 - zk) * (0.5f + 0.5f * Mathf.Sin(t)), tc.y + tc.height * (1 - zk) * (0.5f + 0.35f * Mathf.Sin(t * 0.7f + 1)), tc.width * zk, tc.height * zk);
                    }
                    GUI.DrawTextureWithTexCoords(pic, thumb, tc);
                    if (he > 0) Fill(pic, new Color(1, 1, 1, (SelFeel != null ? SelFeel.hoverBrighten : 0.1f) * 0.9f * he), false); // (the picture's lift)
                }
                else if (id == "random")
                {
                    Fill(pic, new Color(0.08f, 0.14f, 0.4f), false);
                    OutlinedText(pic, "?", stageQ ?? (stageQ = new GUIStyle(title) { fontSize = 26, alignment = TextAnchor.MiddleCenter }), Color.white, 1.5f);
                }
                else Fill(pic, new Color(0.12f, 0.14f, 0.22f, 0.6f + 0.2f * Mathf.Sin(Time.unscaledTime * 5 + i)), false); // (its picture on its way)
                // the stage type's emblem, small, in the bottom-left corner (a Battlefield form wears the Battlefield one)
                if (id != "random" && StageEmblem(id, bf) is Texture2D emb)
                {
                    float es = Mathf.Round(Mathf.Clamp(th * 0.26f, 16, 26));
                    var er = new Rect(pic.x + 3, pic.yMax - es - 3, es, es);
                    Circle(er.center, es * 0.62f, new Color(0, 0, 0, 0.45f));
                    GUI.DrawTexture(er, emb, ScaleMode.ScaleToFit);
                }
                if (id == game.stageId && bf == game.stageBf) Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Sun, 3);
                else if (he > 0.01f)
                {
                    var lit = new Color(Neon.r, Neon.g, Neon.b, 0.6f + 0.3f * Mathf.Sin(Time.unscaledTime * 6));
                    Frame(new Rect(r.x - 3 * he, r.y - 3 * he, r.width + 6 * he, r.height + 6 * he), Color.Lerp(new Color(SelEdge.r, SelEdge.g, SelEdge.b, 0.35f), lit, he), he > 0.5f ? 2 : 1);
                }
                else Frame(r, new Color(SelEdge.r, SelEdge.g, SelEdge.b, 0.35f), 1);
                GUI.matrix = m0;
                GUI.color = c0;
                if (picked && !busy)
                {
                    // picked: it squeezes, then the stage select fades back to the fighter select (TickStagesLeave)
                    stagePickId = id;
                    stagePickBf = bf;
                    stagePickKey = hk;
                    stagePickAt = Time.unscaledTime;
                    SelPressed(hk);
                    if (SelCalm) TickStagesLeave();
                }
            }
            if (showId == null) { showId = game.stageId; showBf = game.stageBf; } // (nothing under the pointer: the stage picked)
            float pk = EaseOutCubic(StagesK(0.12f, 0.35f));
            DrawStagePanel(new Rect(w - panelW - 24 + (1 - pk) * (panelW + 60), y0, panelW, bottom - y0), showId, showBf);
            GUI.Label(new Rect(40, bottom + 10, w - 80, 24), "PLATFORMS adds three standard platforms to every stage without its own. Every walk-off and closed stage has a second tile in its Battlefield form (the Battlefield emblem). SHOW (Y / F) picks which kind of stage is listed.",
                stageGridHint ??= new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            Hints(h - 34, w / 2, ("A", "Pick stage"), ("Y", "Show"), ("B", "Back"), ("STICK", "Move"));
            if (fadeIn < 1 && Event.current.type == EventType.Repaint) Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.05f, 1 - fadeIn), false);
            float leave = StagesLeaveK();
            if (leave > 0 && Event.current.type == EventType.Repaint) Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.05f, SelEase(leave)), false);
        }

        // The close-up of the stage under the pointer (or the one picked): a bigger, closer picture drifting slowly over it, its
        // name, where it's from (its world's emblem and title), its type (emblem and kind) and what it is.
        string panelFor; float panelAt = -9;
        Texture2D panelTex, panelTexWas; // (the close-up's picture now and the one before it: they cross-fade)
        GUIStyle stagePanelName, stagePanelOrigin, stagePanelBody, stagePanelType;
        void DrawStagePanel(Rect pr, string id, bool bf)
        {
            var nowTex = id == "random" ? null : TryStagePreview(id) ?? TryStageThumb(id);
            if (id + bf != panelFor)
            {
                panelFor = id + bf;
                panelAt = Time.unscaledTime;
                panelTexWas = panelTex;
            }
            panelTex = nowTex;
            float fresh = SelEase(Mathf.Clamp01((Time.unscaledTime - panelAt) / 0.24f));
            Plate(new Rect(pr.x + 6, pr.y + 6, pr.width, pr.height), new Color(0, 0, 0, 0.35f), Color.clear, 0, 0.08f);
            Plate(pr, new Color(0.03f, 0.045f, 0.1f, 0.95f), SelEdge, 2, 0.08f);
            var img = new Rect(pr.x + 14, pr.y + 14, pr.width - 28, (pr.width - 28) * 0.6f);
            Fill(img, new Color(0.05f, 0.07f, 0.14f), false);
            if (id == "random")
            {
                Fill(img, new Color(0.08f, 0.14f, 0.4f), false);
                OutlinedText(img, "?", stageQ ?? (stageQ = new GUIStyle(title) { fontSize = 26, alignment = TextAnchor.MiddleCenter }), Color.white, 2);
            }
            else if (nowTex != null)
            {
                // close up: about two thirds of the picture, drifting slowly across it; the last stage's fading out under it
                Rect Close(Texture2D tex)
                {
                    float ta = tex.width / (float)tex.height, pa = img.width / img.height;
                    var tc = ta > pa ? new Rect((1 - pa / ta) / 2, 0, pa / ta, 1) : new Rect(0, (1 - ta / pa) / 2, 1, ta / pa);
                    float zk = 0.66f, t = Time.unscaledTime * 0.18f;
                    return new Rect(tc.x + tc.width * (1 - zk) * (0.5f + 0.5f * Mathf.Sin(t)), tc.y + tc.height * (1 - zk) * (0.45f + 0.3f * Mathf.Sin(t * 0.8f + 2)), tc.width * zk, tc.height * zk);
                }
                var c0 = GUI.color;
                if (fresh < 1 && panelTexWas != null && panelTexWas != nowTex)
                {
                    GUI.color = new Color(1, 1, 1, c0.a * (1 - fresh));
                    GUI.DrawTextureWithTexCoords(img, panelTexWas, Close(panelTexWas));
                }
                GUI.color = new Color(1, 1, 1, c0.a * (panelTexWas == nowTex ? 1 : fresh));
                GUI.DrawTextureWithTexCoords(img, nowTex, Close(nowTex));
                GUI.color = c0;
            }
            Frame(img, new Color(SelEdge.r, SelEdge.g, SelEdge.b, 0.6f), 2);
            Fill(new Rect(img.x, img.yMax + 6, img.width, 4), Accent, false);
            float y = img.yMax + 16;
            // the words slide in a little and fade up with the new picture
            var textWas = GUI.color;
            var textM = GUI.matrix;
            GUI.color = new Color(textWas.r, textWas.g, textWas.b, textWas.a * Mathf.Lerp(0.25f, 1, fresh));
            if (!SelCalm && fresh < 1) GUI.matrix = textM * Matrix4x4.Translate(new Vector3((1 - fresh) * 10, 0, 0));
            stagePanelName ??= new GUIStyle(h2) { fontSize = 28, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
            stagePanelOrigin ??= new GUIStyle(small) { fontSize = 15, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            stagePanelType ??= new GUIStyle(small) { fontSize = 14, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            stagePanelBody ??= new GUIStyle(small) { fontSize = 13, alignment = TextAnchor.UpperLeft, wordWrap = true, normal = { textColor = new Color(0.82f, 0.86f, 0.95f) } };
            var st = id == "random" ? null : GameData.Stage(id);
            FitLeanText(new Rect(img.x, y, img.width, 40), id == "random" ? "RANDOM" : st.name.ToUpper(), stagePanelName, Color.white, 2);
            y += 44;
            if (st != null)
            {
                // where it's from: its world's emblem and title
                float ox = img.x;
                if (SeriesEmblem(id) is Texture2D se) ox += DrawEmblemAt(ox, y, 26, se, Color.white, Ink, 1.2f) + 8;
                GUI.Label(new Rect(ox, y, img.xMax - ox, 26), (Emblems.OriginOf(st) ?? "").ToUpper(), stagePanelOrigin);
                y += 34;
                // its type
                int kind = GameLoop.StageKind(id, bf);
                if (EmblemTex(kind) is Texture2D te) GUI.DrawTexture(new Rect(img.x, y, 24, 24), te, ScaleMode.ScaleToFit);
                string kindName = kind == 1 ? "WALK-OFF: the floor runs off both sides" : kind == 3 ? "CLOSED: walls and a roof" : kind == 2 ? "OPEN: walls both sides, open at the top" : "BATTLEFIELD: a platform with ledges";
                GUI.Label(new Rect(img.x + 32, y, img.width - 32, 24), kindName, stagePanelType);
                y += 34;
                // what it is
                if (!bf && !string.IsNullOrEmpty(st.description))
                    GUI.Label(new Rect(img.x, y, img.width, pr.yMax - 12 - y), st.description, stagePanelBody);
                else if (bf)
                    GUI.Label(new Rect(img.x, y, img.width, pr.yMax - 12 - y), "Its Battlefield form: a platform with a ledge at each end in the same place, open air off both ends.", stagePanelBody);
            }
            else GUI.Label(new Rect(img.x, y, img.width, 60), "A stage is rolled each match from the ones SHOW lists.", stagePanelBody);
            GUI.color = textWas;
            GUI.matrix = textM;
        }

        // --- the way in: OpenStages starts it; StagesK is how far a part of it is (0..1) ---
        float stagesAt = -99;
        Screen stagesBack = Screen.Select; // where picking (or BACK) goes: the fighter select, or the online lobby
        void OpenStages(Screen back = Screen.Select)
        {
            stagesBack = back;
            screen = Screen.Stages;
            navFocus = null;
            stagesAt = Time.unscaledTime;
            stagePickId = null;
            stagesLeaveAt = -1;
        }

        // --- the way out, like the menu's: a picked stage squeezes (Press Time), then the screen fades to dark and the
        // fighter select fades up from it (Fade Time); BACK / Esc / B fade straight away. Reduced motion: at once.
        string stagePickId, stagePickKey; bool stagePickBf; float stagePickAt = -9, stagesLeaveAt = -1;
        bool StagesBusy => stagePickId != null || stagesLeaveAt >= 0;
        float StagesFadeTime => SelFeel != null ? Mathf.Max(0.05f, SelFeel.fadeTime) * 0.8f : 0.16f;
        void LeaveStages()
        {
            if (stagesLeaveAt >= 0) return;
            if (SelCalm) { FinishStagesLeave(); return; }
            stagesLeaveAt = Time.unscaledTime;
        }
        float StagesLeaveK() => stagesLeaveAt < 0 ? 0 : Mathf.Clamp01((Time.unscaledTime - stagesLeaveAt) / StagesFadeTime);
        void TickStagesLeave()
        {
            if (stagePickId != null && stagesLeaveAt < 0)
            {
                float press = SelFeel != null ? SelFeel.pressTime : 0.16f;
                if (SelCalm || Time.unscaledTime - stagePickAt >= press)
                {
                    game.stageId = stagePickId;
                    game.stageBf = stagePickBf;
                    game.SaveSetup();
                    LeaveStages();
                }
            }
            if (stagesLeaveAt >= 0 && StagesLeaveK() >= 1) FinishStagesLeave();
        }
        void FinishStagesLeave()
        {
            if (stagePickId != null)
            {
                game.stageId = stagePickId;
                game.stageBf = stagePickBf;
                game.SaveSetup();
            }
            stagePickId = null;
            stagesLeaveAt = -1;
            screen = stagesBack;
            selectReturnAt = SelCalm || stagesBack != Screen.Select ? -9 : Time.unscaledTime;
        }
        float selectReturnAt = -9; // (back on the fighter select from the stages: it fades up from dark)
        float StagesK(float delay, float dur)
        {
            if (game.reducedMotion) return 1;
            float t = (Time.unscaledTime - stagesAt - delay) / Mathf.Max(0.01f, dur);
            return t >= 1 ? 1 : t <= 0 ? 0 : t;
        }

        // The stage select's choices: every stage and every Battlefield form the SHOW filter lets through, then Random.
        List<string> StageChoices()
        {
            var l = GameLoop.StageEntries(game.stageFilter, game.training);
            l.Add("random");
            return l;
        }

        static string StageFilterName(int f) => f switch { 0 => "BATTLEFIELD", 1 => "WALK-OFF", 3 => "CLOSED", 2 => "OPEN", _ => "ALL STAGES" };

        void NextStageFilter()
        {
            int i = System.Array.IndexOf(GameLoop.StageFilters, game.stageFilter);
            game.stageFilter = GameLoop.StageFilters[(i + 1) % GameLoop.StageFilters.Length];
            game.SaveSetup();
        }

        void SetStage(int i)
        {
            var l = StageChoices();
            int n = l.Count;
            (game.stageId, game.stageBf) = GameLoop.SplitEntry(l[((i % n) + n) % n]);
            game.SaveSetup();
        }

        GUIStyle stageQ;
        static readonly Dictionary<string, Texture2D> stageThumbs = new Dictionary<string, Texture2D>();
        static Texture2D emblemBattlefield, emblemWalkOff, emblemClosed, emblemBox;
        static bool emblemsLoaded;

        // The stage type's emblem (ui/emblem_battlefield.png, emblem_walkoff.png, emblem_closed.png, emblem_box.png:
        // tools/ui/stage_emblems.py), by GameLoop.StageKind: Walk-Off for a stage whose floor runs on past the side blast
        // zones (StageDef.WalkOff), Closed (the box) for one walled in with a roof (StageDef.Boxed), Open (the open box) for
        // one walled in both sides and open at the top (StageDef.Closed), Battlefield for the rest and every Battlefield form.
        Texture2D StageEmblem(string id, bool bf) => EmblemTex(GameLoop.StageKind(id, bf));

        static Texture2D EmblemTex(int kind)
        {
            if (!emblemsLoaded)
            {
                emblemsLoaded = true;
                Texture2D Load(string name)
                {
                    string file = Path.Combine(Application.streamingAssetsPath, "ui", name + ".png");
                    if (!File.Exists(file)) return null;
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                    return t.LoadImage(File.ReadAllBytes(file)) ? t : null;
                }
                emblemBattlefield = Load("emblem_battlefield");
                emblemWalkOff = Load("emblem_walkoff");
                emblemClosed = Load("emblem_closed");
                emblemBox = Load("emblem_box");
            }
            return kind == 1 ? emblemWalkOff : kind == 2 ? emblemClosed : kind == 3 ? emblemBox : emblemBattlefield;
        }

        // A stage's painted backdrop, for the stage select (null if it has none).
        // The stage pictures: a small one for the tiles and the fighter select's stage panel (backdrops/thumbs/<pic>.jpg), a
        // medium one for the close-up (backdrops/previews/<pic>.jpg), made by tools/ui/stage_thumbs.py; the full picture if they
        // aren't there. Try...: at most a few loaded a frame (null until it's this one's turn), so opening the stage select never
        // stalls; the fighter select loads them ahead, two a frame (PreloadStagePictures).
        static readonly Dictionary<string, Texture2D> stagePreviews = new Dictionary<string, Texture2D>();
        static int picFrame = -1, picLoads;
        static bool PicBudget(int max)
        {
            if (Time.frameCount != picFrame) { picFrame = Time.frameCount; picLoads = 0; }
            if (picLoads >= max) return false;
            picLoads++;
            return true;
        }
        static Texture2D LoadStagePic(string id, string sub, bool fallBackToFull)
        {
            var st = GameData.Stage(id);
            string pic = st.thumb ?? st.backdrop; // (a cover picture of its own, else the backdrop)
            if (pic == null) return null;
            string dir = Path.Combine(Application.streamingAssetsPath, "backdrops");
            string file = Path.Combine(dir, sub, pic + ".jpg");
            if (!File.Exists(file)) file = fallBackToFull ? Path.Combine(dir, pic + ".png") : null;
            if (file == null || !File.Exists(file)) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            return t.LoadImage(File.ReadAllBytes(file)) ? t : null;
        }
        static Texture2D StageThumb(string id)
        {
            if (stageThumbs.TryGetValue(id, out var t)) return t;
            return stageThumbs[id] = LoadStagePic(id, "thumbs", true);
        }
        static Texture2D TryStageThumb(string id)
        {
            if (stageThumbs.TryGetValue(id, out var t)) return t;
            return PicBudget(4) ? (stageThumbs[id] = LoadStagePic(id, "thumbs", true)) : null;
        }
        static Texture2D TryStagePreview(string id)
        {
            if (stagePreviews.TryGetValue(id, out var t)) return t;
            return PicBudget(5) ? (stagePreviews[id] = LoadStagePic(id, "previews", false)) : null;
        }
        static void PreloadStagePictures()
        {
            foreach (var id in GameData.StageOrder)
                if (!stageThumbs.ContainsKey(id)) { if (!PicBudget(2)) return; stageThumbs[id] = LoadStagePic(id, "thumbs", true); }
        }

        int FirstPadId()
        {
            var pads = Controllers.Pads();
            return pads.Count > 0 ? pads[0].deviceId : -1;
        }

        void DrawTile(Rect r, string id, int litBy, int pickedBy = -1, float hov = -1, bool ownFrame = true)
        {
            var r0 = r;
            var def = GameData.Character(id);
            var sig = Mats.Hex(def.modelColor);
            // a dark card with a glowing cyan rim, the portrait, a name bar; someone's pick: rimmed and washed in their
            // colour; pointed at: framed in that player's colour and lifted a little, by how lit it is (hov, eased)
            if (hov < 0) hov = litBy >= 0 ? 1 : 0;
            if (litBy < 0) hov = 0;
            r = new Rect(r.x - 2 * hov, r.y - 3 * hov, r.width + 4 * hov, r.height + 4 * hov);
            var rest = pickedBy >= 0 ? PortColor(pickedBy) : SelEdge;
            var rim = litBy >= 0 ? Color.Lerp(rest, PortColor(litBy), hov) : rest;
            Fill(r, Color.Lerp(new Color(0.05f, 0.08f, 0.17f), pickedBy >= 0 ? PortColor(pickedBy) : sig, pickedBy >= 0 ? 0.35f : Mathf.Lerp(0.12f, 0.3f, hov)), false);
            // the portrait (<id>_tile.png: the owner's portrait pack, tools/ui/tiles_from_pack.py) above the name bar,
            // else the old square under it
            var art = Portrait(id + "_tile");
            if (art != null) GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 24), art, ScaleMode.ScaleAndCrop);
            else if (Portrait(id) is Texture2D tex) GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), tex, ScaleMode.ScaleAndCrop);
            if (hov > 0) Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 24), new Color(1, 1, 1, (SelFeel != null ? SelFeel.hoverBrighten : 0.1f) * 1.2f * hov), false); // (the picture's lift, like the menu's boxes)
            Fill(new Rect(r.x + 2, r.yMax - 22, r.width - 4, 20), new Color(0.02f, 0.04f, 0.1f, 0.88f), false);
            Fill(new Rect(r.x + 2, r.yMax - 23, r.width - 4, 2), new Color(rim.r, rim.g, rim.b, 0.9f), false);
            FitLeanText(new Rect(r.x + 3, r.yMax - 22, r.width - 6, 20), def.name.ToUpper(), selTileName, Color.white, 1);
            // (their series' logo is in the portrait's own backdrop, behind them: tools/ui/logo_tiles.py; no corner badge)
            if (game.randomOff.Contains(id)) Fill(r, new Color(0.02f, 0.03f, 0.08f, 0.45f), false); // out of RANDOM's pool: dimmed
            if (ownFrame) DrawTileFrame(r0, litBy, pickedBy, hov);
        }

        // A fighter square's frame (DrawSelect draws them all after the squares, the grid being packed edge to edge): a thin
        // dark seam between plain squares, a rim in the player's colour round one pointed at (lifted, as DrawTile lifts it)
        // or picked.
        void DrawTileFrame(Rect r, int litBy, int pickedBy, float hov)
        {
            if (hov < 0) hov = litBy >= 0 ? 1 : 0;
            if (litBy < 0) hov = 0;
            r = new Rect(r.x - 2 * hov, r.y - 3 * hov, r.width + 4 * hov, r.height + 4 * hov);
            var rest = pickedBy >= 0 ? PortColor(pickedBy) : SelEdge;
            var rim = litBy >= 0 ? Color.Lerp(rest, PortColor(litBy), hov) : rest;
            if (litBy < 0 && pickedBy < 0)
            {
                Frame(r, new Color(0.01f, 0.02f, 0.06f, 1), 2);                 // (the seam)
                Frame(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(rim.r, rim.g, rim.b, 0.35f), 1);
                return;
            }
            Frame(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(rim.r, rim.g, rim.b, 0.35f), 3);
            Frame(r, new Color(rim.r, rim.g, rim.b, pickedBy >= 0 ? 1 : Mathf.Lerp(0.75f, 1, hov)), Mathf.RoundToInt(Mathf.Lerp(pickedBy >= 0 ? 3 : 2, 4, hov)));
        }

        static void Outline(Rect r, Color c, float t)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Tex(c));
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Tex(c));
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Tex(c));
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Tex(c));
        }

        GUIStyle randomQ, selPanelEmbQ, selCardName, selCardPlate, selAddBtn;
        const float PanelH = 262; // a player card's height

        // A player card, as Smash's: their colour, a light slanted band behind the portrait, the portrait big on the left
        // (the select tile: its series logo is in its backdrop), on the right their series' logo big and faint with the
        // fighter's name over it and a PLAYER n / CPU plate under that; a header strip (P n, MOUSE HAND / USE MOUSE, the skin
        // swatch, team, ✕ to remove) and the settings rows (CONTROLS, NAME or CPU LEVEL, tap jump) across the foot.
        // Returns true if the player list changed (stop iterating).
        bool DrawPlayerPanel(Rect r, int i)
        {
            var p = game.players[i];
            // What the card shows: the fighter under this player's carried chip, else the pick.
            string show = preview[i] ?? PickOf(i);
            bool isRandom = show == "random";
            var def = isRandom ? null : GameData.Character(show);
            var pc = PortColor(i);
            bool mouse = i == MouseHand();
            selCardName ??= new GUIStyle(selName) { alignment = TextAnchor.MiddleRight };
            selCardPlate ??= new GUIStyle(selTileName) { alignment = TextAnchor.MiddleCenter };
            // the card: their colour, deeper at the foot; a light band slanting up behind the portrait; a glowing rim
            Fill(r, new Color(pc.r * 0.62f, pc.g * 0.62f, pc.b * 0.62f, 0.97f), false);
            // wide (two or so players): the portrait the card's whole height on the left, the name and the settings stacked on
            // the right; narrow (four): the portrait and the name over the settings, which run across the card's foot
            float fullW = Mathf.Min(r.width * 0.5f, (r.height - 38) * 512f / 428f);
            bool wide = r.width - fullW - 24 >= 220;
            var main = wide ? new Rect(r.x + 6, r.y + 32, r.width - 12, r.height - 38) : new Rect(r.x + 6, r.y + 32, r.width - 12, 132);
            float picW = wide ? fullW : Mathf.Min(main.height * 512f / 428f, main.width * 0.5f);
            GUI.BeginGroup(r);
            {
                if (Event.current.type == EventType.Repaint)
                {
                    // (strips, not a rotated fill: IMGUI's group clip doesn't hold under a rotated matrix, and the rotated
                    // rects spilled out of the card as two big squares)
                    var band = new Color(0.9f, 0.92f, 0.96f, 0.9f);
                    var line = new Color(1, 1, 1, 0.45f);
                    for (float sy = 0; sy < r.height; sy += 3)
                    {
                        float ex = Mathf.Min(r.width, picW + 14 + (r.height * 0.5f - sy) * 0.25f);
                        Fill(new Rect(0, sy, ex, 3), band, false);
                        Fill(new Rect(ex + 6, sy, 6, 3), line, false);
                    }
                }
                if (!wide) Fill(new Rect(0, main.yMax - r.y + 4, r.width, r.height), new Color(0, 0, 0, 0.32f), false); // (the settings' foot)
            }
            GUI.EndGroup();
            Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(pc.r, pc.g, pc.b, 0.3f), 3);
            Frame(r, pc, 2);

            // the portrait: the select tile (<id>_tile.png, the picture the grid shows), whole, on the card's left; else the
            // drawn headshot, the rendered pose shot or the select square. A bloom of light in their colour behind it (flaring
            // as their chip lands).
            bool faded = false;
            bool choosing = tokenHeldBy[i] >= 0;
            float flare = Mathf.Exp(-(Time.unscaledTime - pickedAt[i]) / 0.4f);
            var bloom = Color.Lerp(SelEdge, pc, 0.55f);
            Texture2D pairLead = null, pairPartner = null;
            var art = isRandom ? null : (preview[i] == null ? SkinTile(def, p, out pairLead, out pairPartner) : null) ?? Portrait(show + "_tile");
            var tex = art ?? (isRandom ? null : Portrait(show + "_card") ?? Portrait(show + "_pose") ?? Portrait(show));
            var box = new Rect(main.x, main.y, picW, main.height);
            float sc = tex != null ? Mathf.Min(box.width / tex.width, box.height / tex.height) : 0;
            var picR = tex != null ? new Rect(box.x, box.yMax - tex.height * sc, tex.width * sc, tex.height * sc) : box;
            GUI.BeginGroup(r);
            {
                var gc = new Vector2(picR.center.x - r.x, picR.center.y - r.y);
                float gr = main.height * (0.75f + 0.25f * flare + 0.03f * Mathf.Sin(Time.unscaledTime * 2.2f + i));
                Glow(gc, gr, new Color(bloom.r, bloom.g, bloom.b, 0.45f + 0.35f * flare));
                Glow(gc, gr * 0.42f, new Color(1, 1, 1, 0.08f + 0.5f * flare));
                if (art != null) Fill(new Rect(picR.x - r.x + 5, picR.y - r.y + 4, picR.width, picR.height), new Color(0, 0, 0, 0.5f), false);
            }
            GUI.EndGroup();
            PanelPop(i, show, out float popScale, out float popAlpha); // (a new pick's portrait pops in: GameUI.SelectFeel.cs)
            var popM = GUI.matrix;
            if (popScale != 1) GUIUtility.ScaleAroundPivot(Vector2.one * popScale, new Vector2(picR.center.x, picR.yMax));
            if (tex != null)
            {
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, popAlpha);
                GUI.DrawTexture(picR, tex);
                // an M&M pair of the player's pick: the partner behind on the right, the lead in front on the left
                if (pairPartner != null) GUI.DrawTexture(new Rect(picR.x + picR.width * 0.3f, picR.y, picR.width * 0.72f, picR.height * 0.86f), pairPartner, ScaleMode.ScaleToFit);
                if (pairLead != null) GUI.DrawTexture(new Rect(picR.x - picR.width * 0.04f, picR.y + picR.height * 0.14f, picR.width * 0.76f, picR.height * 0.86f), pairLead, ScaleMode.ScaleToFit);
                GUI.color = old;
                if (art != null) Frame(picR, Color.Lerp(pc, Color.white, 0.25f), 2);
            }
            else if (isRandom)
            {
                Fill(picR, new Color(0.08f, 0.1f, 0.18f, 0.9f), false);
                Frame(picR, Color.Lerp(pc, Color.white, 0.25f), 2);
                LeanText(picR, "?", selRandomQ, Color.white, 3);
            }
            GUI.matrix = popM;
            panelPicRects[i] = picR;
            // choosing: the portrait's frame breathes in their colour; locked in: a READY plate across its foot
            if (choosing)
            {
                float a = 0.45f + 0.45f * Mathf.Sin(Time.unscaledTime * 6 + i);
                Frame(new Rect(picR.x - 3, picR.y - 3, picR.width + 6, picR.height + 6), new Color(1, 1, 1, a), 3);
            }
            else if (p.control != "cpu")
            {
                var rr = new Rect(picR.x + 4, picR.yMax - 26, Mathf.Min(96, picR.width - 8), 22);
                Plate(rr, new Color(0.15f, 0.75f, 0.35f), Color.white, 2);
                LeanText(rr, "READY", selTileName, Color.white, 1);
            }

            // the right: their series' logo big and faint (GameUI.Emblems.cs), the name over it, the PLAYER n / CPU plate
            var side = new Rect(picR.xMax + 12, main.y, main.xMax - picR.xMax - 12, wide ? 120 : main.height);
            if (!isRandom) LogoBehind(side, SeriesLogo(show), Color.white, 0.32f, 0.96f, 0.86f);
            FitLeanText(new Rect(side.x, side.y + side.height * 0.30f, side.width - 2, 40), isRandom ? "RANDOM" : SelectName(def, p).ToUpper(), selCardName, Color.white, 2);
            var tag = new Rect(side.x + Mathf.Max(0, side.width - 170), side.y + side.height * 0.30f + 46, Mathf.Min(170, side.width), 28);
            Fill(tag, new Color(1, 1, 1, 0.9f), false);
            Frame(tag, new Color(0.02f, 0.03f, 0.08f, 0.9f), 2);
            Fill(new Rect(tag.x + 3, tag.y + 3, tag.width - 6, tag.height - 6), new Color(pc.r, pc.g, pc.b, 0.35f), false);
            LeanText(tag, p.control == "cpu" ? "CPU " + (i + 1) : "PLAYER " + (i + 1), selCardPlate, Ink, 0);

            // the header strip: P n in their colour; the mouse; the skin swatch, team icon and ✕ on the right
            Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, 28), new Color(0.02f, 0.03f, 0.08f, 0.55f), false);
            Plate(new Rect(r.x + 4, r.y + 3, 58, 26), pc, Color.white, 1);
            LeanText(new Rect(r.x + 6, r.y - 2, 56, 34), "P" + (i + 1), selPanelP, Color.white, 1.5f);
            var mouseR = new Rect(r.x + 70, r.y + 4, 112, 24);
            if (mouse)
            {
                Chevron(new Vector2(mouseR.x + 8, mouseR.center.y), 1, 12, Sun);
                LeanText(new Rect(mouseR.x + 18, mouseR.y, 120, mouseR.height), "MOUSE HAND", selSmallBtnLeft, Sun, 1);
                Frame(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), Color.white, 2);
            }
            else if (p.control != "cpu") LookButton(mouseR, "USE MOUSE", false, () => activePlayer = i, selSmallBtn);
            float hxr = r.xMax - 4;
            if (game.players.Count > 2)
            {
                var xr = new Rect(hxr - 26, r.y + 3, 26, 26);
                hxr -= 30;
                if (LookButton(xr, "✕", false, () => RemovePlayer(i), selSmallBtn)) return true;
            }
            // team battle: the team icon, clicked to go red -> blue -> green -> yellow
            if (game.teamBattle)
            {
                var tr = new Rect(hxr - 26, r.y + 3, 26, 26);
                hxr -= 30;
                HotButton(tr, "", flat, () => { p.team = (p.team + 1) % 4; game.SaveSetup(); });
                bool over = tr.Contains(Event.current.mousePosition) || HandOver(tr, out _);
                Circle(tr.center + new Vector2(1, 2), 13, new Color(0, 0, 0, 0.35f));
                Circle(tr.center, over ? 14 : 13, over ? Color.white : Ink);
                Circle(tr.center, 10, TeamColor(p.team));
                OutlinedText(tr, "T", teamIconStyle ?? (teamIconStyle = new GUIStyle(chip) { fontSize = 13, alignment = TextAnchor.MiddleCenter }), Color.white, 1.2f);
            }
            // a fighter in several colours or skins (the crewmate's colours, Master Chief's Noble Team, Brotato's looks): the
            // swatch cycles them, the announcer calling a skin by name. The M&M's: a second swatch for the partner.
            if (!isRandom && View.ModelLibrary.Profiles.TryGetValue(def.modelProfile ?? "", out var prof) && prof.skins.Count > 0)
            {
                View.ModelProfile pprof = null;
                bool duoSkins = def.duo?.partnerProfile != null && View.ModelLibrary.Profiles.TryGetValue(def.duo.partnerProfile, out pprof) && pprof.skins.Count > 0;
                // (a second set of its own: Iron Man's Tony Stark beside his suits)
                bool second = !duoSkins && prof.skinProfile2 != null && View.ModelLibrary.Profiles.TryGetValue(prof.skinProfile2, out pprof) && pprof.skins.Count > 0;
                SkinSwatch(new Rect(hxr - 26, r.y + 3, 26, 26), p, prof, false, duoSkins ? pprof : null, Mats.Hex(def.modelColor));
                if (duoSkins || second) SkinSwatch(new Rect(hxr - 56, r.y + 3, 26, 26), p, pprof, true, duoSkins ? prof : null, Mats.Hex(def.modelAccent));
            }

            // Settings across the foot: dark rows, ◀ ▶ at their ends (so hands and the mouse press them alike).
            float rowX = wide ? side.x : r.x + 8, rowW = wide ? side.width : r.width - 16;
            var options = ControlOptions();
            int ci = Mathf.Max(0, options.IndexOf(p.control));
            float cy = wide ? side.yMax + 4 : main.yMax + 8;
            if (wide && Event.current.type == EventType.Repaint) Fill(new Rect(rowX - 4, cy - 4, rowW + 8, r.yMax - cy), new Color(0, 0, 0, 0.28f), false);
            LookRow(new Rect(rowX, cy, rowW, 28), "CONTROLS", ControlLabel(p.control),
                () => SetControl(p, options[(ci - 1 + options.Count) % options.Count]), () => SetControl(p, options[(ci + 1) % options.Count]));
            float oy = cy + 32;
            if (p.control == "cpu")
            {
                // - / + instead of a slider, so a controller's hand can change it too
                LookRow(new Rect(rowX, oy, rowW, 28), "CPU LEVEL", game.training ? "Dummy (training)" : p.cpuLevel == 0 ? "Dummy" : "Level " + p.cpuLevel,
                    () => { p.cpuLevel = Mathf.Max(0, p.cpuLevel - 1); game.SaveSetup(); }, () => { p.cpuLevel = Mathf.Min(9, p.cpuLevel + 1); game.SaveSetup(); });
            }
            else
            {
                // Named control preset (Smash-style name tag): its buttons, tap jump, right stick, rumble.
                var names = new List<string> { "" };
                foreach (var pr in ControlPresets.All) names.Add(pr.name);
                int pi = Mathf.Max(0, names.IndexOf(p.preset ?? ""));
                LookRow(new Rect(rowX, oy, rowW, 28), "NAME", string.IsNullOrEmpty(p.preset) ? "No name" : p.preset,
                    () => { p.preset = names[(pi - 1 + names.Count) % names.Count]; game.SaveSetup(); }, () => { p.preset = names[(pi + 1) % names.Count]; game.SaveSetup(); });
                var pre = ControlPresets.Find(p.preset);
                if (pre != null) LookRow(new Rect(rowX, oy + 32, rowW, 22), "", "Tap jump " + (pre.tapJump ? "on" : "off") + " (name)", null, null);
                else
                {
                    var tj = new Rect(rowX, oy + 32, rowW, 22);
                    HotButton(tj, "", flat, () => { p.tapJump = !p.tapJump; game.SaveSetup(); });
                    bool tjHot = tj.Contains(Event.current.mousePosition) || HandOver(tj, out _);
                    LookRow(tj, "", "Tap jump: " + (p.tapJump ? "ON" : "OFF"), null, null);
                    if (tjHot) Frame(tj, Sun, 2);
                }
            }
            return false;
        }

        // A small add button beside the cards (+ PLAYER / + CPU): eased in on the pointer like the menu's boxes.
        void AddButton(Rect r, string text, string key, System.Action act)
        {
            selAddBtn ??= new GUIStyle(selTileName) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            HotButton(r, "", flat, act);
            float hv = SelHover(key, r.Contains(Event.current.mousePosition) || HandOver(r, out _), true);
            Fill(r, Color.Lerp(new Color(0.05f, 0.08f, 0.16f, 0.85f), new Color(0.12f, 0.16f, 0.3f, 0.95f), hv), false);
            Frame(r, Color.Lerp(new Color(0.45f, 0.55f, 0.72f, 0.7f), Sun, hv), hv > 0.5f ? 3 : 2);
            LeanText(r, text, selAddBtn, hv > 0.5f ? Sun : Color.white, 1);
        }

        // + PLAYER: a person on the first keyboard side or controller nobody has (a CPU if every one is taken).
        void AddHumanPlayer()
        {
            if (game.players.Count >= 4) return;
            AddPlayer();
            var np = game.players[game.players.Count - 1];
            foreach (var c in ControlOptions())
                if (c != "cpu" && !game.players.Exists(q => q != np && q.control == c)) { np.control = c; OnControlChanged(np); break; }
        }

        // Two players can't share one controller or keyboard side: taking one that
        // someone else has swaps controls with them.
        void SetControl(PlayerSetup p, string control)
        {
            foreach (var q in game.players)
                if (q != p && q.control == control && control != "cpu")
                {
                    q.control = p.control;
                    OnControlChanged(q);
                }
            p.control = control;
            OnControlChanged(p);
        }

        void OnControlChanged(PlayerSetup p)
        {
            if (p.control.StartsWith("pad:")) p.tapJump = true;
            else if (p.control.StartsWith("kb")) p.tapJump = false;
            game.SaveSetup();
        }

        // --- Controls screen -------------------------------------------------------------------------------
        static readonly string[] ActionNames = { "ATTACK", "SPECIAL", "JUMP", "SHIELD", "GRAB", "PAUSE" };
        static readonly Color[] ActionColors =
        {
            new Color(1f, 0.36f, 0.36f), new Color(0.72f, 0.45f, 1f), new Color(0.35f, 0.85f, 0.45f),
            new Color(0.35f, 0.7f, 1f), new Color(1f, 0.8f, 0.3f), new Color(0.65f, 0.68f, 0.75f),
        };

        struct Spot
        {
            public string path, label;
            public Vector2 c;       // centre (diagram space)
            public Vector2 size;    // for rounded-rect buttons (0 = round)
            public float radius;
            public int side;        // -1 callout on the left, +1 on the right
            public float chipY;
            public bool move;       // a movement control (fixed, not rebindable)
        }

        static Spot Btn(string path, string label, float x, float y, float r, int side, float chipY) =>
            new Spot { path = path, label = label, c = new Vector2(x, y), radius = r, side = side, chipY = chipY };

        static Spot Bar(string path, string label, float x, float y, float w, float h, int side, float chipY) =>
            new Spot { path = path, label = label, c = new Vector2(x, y), size = new Vector2(w, h), side = side, chipY = chipY };

        static Spot Move(string path, float x, float y, float r, int side, float chipY) =>
            new Spot { path = path, label = "", c = new Vector2(x, y), radius = r, side = side, chipY = chipY, move = true };

        void DrawControls(float w, float h)
        {
            SysStyles();
            Title(new Vector2(28, 10), "CONTROLS");
            if (NavButton(new Rect(w - 210, 14, 184, 40), "◄  BACK", button)) { screen = settingsBack; popupPath = null; }
            SysPanel(new Rect(14, 76, 278, h - 90));          // the devices and names
            SysPanel(new Rect(300, 76, w - 314, h - 90));     // the one picked

            // Device list.
            var pads = Controllers.Pads();
            float ly = 88;
            GUI.Label(new Rect(28, ly, 240, 20), "INPUT DEVICE", sysEyebrow);
            ly += 22;
            if (NavButton(new Rect(28, ly, 250, 40), "Keyboard", controlsDevice == -1 && controlsPreset == null ? buttonOn : button)) { controlsDevice = -1; controlsPreset = null; popupPath = null; }
            ly += 46;
            foreach (var d in pads)
            {
                if (NavButton(new Rect(28, ly, 250, 40), Controllers.Describe(d), controlsDevice == d.deviceId && controlsPreset == null ? buttonOn : button)) { controlsDevice = d.deviceId; controlsPreset = null; popupPath = null; }
                ly += 46;
            }
            if (pads.Count == 0)
            {
                GUI.Label(new Rect(28, ly, 250, 90), "No controllers found. Connect an Xbox / PlayStation pad, a Switch Pro Controller or Joy-Cons (Bluetooth), then press a button on it.", small);
                ly += 94;
            }

            // Named presets (like Smash's name tags): pick one on the fighter select.
            ly += 10;
            GUI.Label(new Rect(28, ly, 240, 20), "PROFILES  (NAMES)", sysEyebrow);
            ly += 22;
            foreach (var pr in ControlPresets.All)
            {
                if (NavButton(new Rect(28, ly, 250, 34), pr.name.ToUpper(), controlsPreset == pr ? buttonOn : button)) { controlsPreset = pr; popupPath = null; }
                ly += 38;
            }
            if (NavButton(new Rect(28, ly, 250, 34), "+  NEW NAME", button))
            {
                var firstPad = pads.Find(d => d is Gamepad);
                controlsPreset = ControlPresets.Create(firstPad != null ? Controllers.MapFor(firstPad) : Controllers.Standard);
                popupPath = null;
            }

            var area = new Rect(316, 88, w - 346, h - 116);
            if (controlsPreset != null && !ControlPresets.All.Contains(controlsPreset)) controlsPreset = null;
            if (controlsPreset != null) { DrawPresetEditor(area, controlsPreset, pads.Find(d => d is Gamepad)); return; }
            InputDevice dev = controlsDevice >= 0 ? GameLoop.DeviceById(controlsDevice) : null;
            if (controlsDevice >= 0 && dev == null) controlsDevice = -1;
            if (dev == null) { DrawKeyboardHelp(area); return; }

            var map = Controllers.MapFor(dev);
            GUI.Label(new Rect(area.x, area.y, area.width, 30), Controllers.Describe(dev), new GUIStyle(h2) { fontSize = 24 });
            GUI.Label(new Rect(area.x, area.y + 30, area.width, 20), map.name + (Controllers.HasCustomMap(dev) ? "  ·  customised" : ""), small);
            float bx = area.xMax - 150;
            if (Controllers.HasCustomMap(dev) && NavButton(new Rect(bx, area.y + 2, 150, 32), "Reset to default", button)) { Controllers.ClearMap(dev); popupPath = null; }
            if (dev is Joystick && NavButton(new Rect(bx - 140, area.y + 2, 130, 32), "Rotate stick", button))
            {
                var m = map.Clone();
                m.rotate = m.rotate == 1 ? -1 : m.rotate == -1 ? 0 : 1;
                Controllers.SaveMap(dev, m);
            }

            Spot[] spots;
            Vector2 size;
            System.Action<Vector2> body;
            int vid = Controllers.VendorId(dev), pid = Controllers.ProductId(dev);
            if (dev is Gamepad) { spots = PadSpots(dev); size = new Vector2(600, 330); body = o => DrawPadBody(o); }
            else if (vid == 0x057e && (pid == 0x2006 || pid == 0x2007)) { spots = JoyConSpots(pid == 0x2006); size = new Vector2(600, 300); body = o => DrawJoyConBody(o, pid == 0x2006); }
            else { DrawGenericRemap(area, dev, map); return; }

            GUI.Label(new Rect(area.x, area.y + 52, area.width, 20),
                "Click a button on the picture (or move to it with the d-pad and press A) to change what it does.  Both sticks move your fighter.  Buttons light up while you hold them.", small);
            var origin = new Vector2(area.x + (area.width - size.x) / 2, area.y + 100);
            bool popupOpen = popupPath != null;
            GUI.enabled = !popupOpen;
            body(origin);
            foreach (var sp in spots) DrawSpot(origin, sp, dev, map, size.x);
            GUI.enabled = true;
            if (popupOpen) DrawActionPopup(map, m => Controllers.SaveMap(dev, m));
        }

        // Editing a named preset: its name, options, and the button layout on a controller
        // diagram (labelled like the first connected pad; it lights up as you press).
        void DrawPresetEditor(Rect area, ControlPreset pr, InputDevice pad)
        {
            GUI.Label(new Rect(area.x, area.y + 4, 70, 30), "NAME", h2);
            string typed = GUI.TextField(new Rect(area.x + 70, area.y, 240, 34), pr.name, 12, new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft });
            if (typed != pr.name)
            {
                string old = pr.name;
                string clean = ControlPresets.Clean(typed);
                if (clean.Length > 0 && clean != old)
                {
                    pr.name = ControlPresets.UniqueName(clean, pr);
                    foreach (var pl in game.players) if (pl.preset == old) pl.preset = pr.name;
                    ControlPresets.Save();
                    game.SaveSetup();
                }
            }
            float bx = area.xMax - 150;
            if (NavButton(new Rect(bx, area.y + 2, 150, 32), "Delete name", button))
            {
                foreach (var pl in game.players) if (pl.preset == pr.name) pl.preset = "";
                ControlPresets.Delete(pr);
                controlsPreset = null;
                popupPath = null;
                game.SaveSetup();
                return;
            }
            // Options.
            float oy = area.y + 46;
            if (NavButton(new Rect(area.x, oy, 170, 32), "TAP JUMP: " + (pr.tapJump ? "ON" : "OFF"), pr.tapJump ? buttonOn : button)) { pr.tapJump = !pr.tapJump; ControlPresets.Save(); }
            // the right stick: moves, or a C-stick for smash attacks or for tilt attacks (each click picks the next)
            string rs = pr.rightStick == ControlPreset.Smash ? "SMASH ATTACKS" : pr.rightStick == ControlPreset.Tilt ? "TILT ATTACKS" : "MOVE";
            if (NavButton(new Rect(area.x + 180, oy, 250, 32), "RIGHT STICK: " + rs, pr.CStick ? buttonOn : button)) { pr.rightStick = (pr.rightStick + 1) % 3; ControlPresets.Save(); }
            if (NavButton(new Rect(area.x + 440, oy, 150, 32), "RUMBLE: " + (pr.rumble ? "ON" : "OFF"), pr.rumble ? buttonOn : button)) { pr.rumble = !pr.rumble; ControlPresets.Save(); }
            // stick sensitivity: LOW, NORMAL, HIGH (each click the next; Controllers.Sensitivity)
            if (NavButton(new Rect(area.x + 600, oy, 170, 32), "STICK: " + ControlPreset.SenseNames[pr.stickSense],
                          pr.stickSense != ControlPreset.SenseNormal ? buttonOn : button)) { pr.stickSense = (pr.stickSense + 1) % 3; ControlPresets.Save(); }
            GUI.Label(new Rect(area.x, oy + 38, area.width, 20),
                "Click any button on the controller to change what it does. Pick this name on the fighter select to play with it.", small);

            var spots = PadSpots(pad);
            var size = new Vector2(600, 330);
            var origin = new Vector2(area.x + (area.width - size.x) / 2, area.y + 130);
            bool popupOpen = popupPath != null;
            GUI.enabled = !popupOpen;
            DrawPadBody(origin);
            foreach (var sp in spots)
            {
                var spot = sp;
                if (pr.CStick && sp.path == "rightStick") spot.label = "C";
                DrawSpot(origin, spot, pad, pr.map, size.x);
            }
            GUI.enabled = true;
            if (popupOpen) DrawActionPopup(pr.map, m => { pr.map = m; ControlPresets.Save(); });
        }

        void DrawSpot(Vector2 o, Spot sp, InputDevice dev, PadMap map, float width)
        {
            var c = o + sp.c;
            bool held = sp.move ? Controllers.StickValue(dev, sp.path).magnitude > 0.3f : Controllers.IsHeld(dev, sp.path);
            int act = sp.move ? -1 : map.ActionOf(sp.path);
            var col = sp.move ? new Color(0.9f, 0.92f, 1f) : act >= 0 ? ActionColors[act] : new Color(0.5f, 0.52f, 0.58f);

            // callout chip + leader line
            float chipW = 128, chipX = sp.side < 0 ? o.x - chipW - 18 : o.x + width + 18;
            var chipR = new Rect(chipX, o.y + sp.chipY - 13, chipW, 26);
            var lineEnd = new Vector2(sp.side < 0 ? chipR.xMax : chipR.x, chipR.center.y);
            Line(c, lineEnd, new Color(col.r, col.g, col.b, 0.55f), 2);
            Fill(chipR, new Color(col.r * 0.35f, col.g * 0.35f, col.b * 0.35f, 0.95f));
            Outline(chipR, col, 1);
            GUI.Label(chipR, sp.move ? (sp.label == "C" ? "SMASH ATTACKS" : "MOVE") : act >= 0 ? ActionNames[act] : "—", chip);

            // the button itself
            var face = held ? Color.white : new Color(0.16f, 0.17f, 0.21f);
            if (sp.size != Vector2.zero)
            {
                var r = new Rect(c.x - sp.size.x / 2, c.y - sp.size.y / 2, sp.size.x, sp.size.y);
                Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), col);
                Fill(r, face);
            }
            else
            {
                Circle(c, sp.radius + 2, col);
                Circle(c, sp.radius, face);
                if (sp.move)
                {
                    var v = Controllers.StickValue(dev, sp.path);
                    Circle(c + new Vector2(v.x, -v.y) * sp.radius * 0.45f, sp.radius * 0.55f, held ? Color.white : new Color(0.3f, 0.32f, 0.38f));
                }
            }
            if (!string.IsNullOrEmpty(sp.label))
                GUI.Label(new Rect(c.x - 30, c.y - 12, 60, 24), sp.label, Calm(new GUIStyle(chip) { fontSize = 14, normal = { textColor = held ? Color.black : Color.white } }));

            if (sp.move) return;
            var hit = sp.size != Vector2.zero ? new Rect(c.x - sp.size.x / 2, c.y - sp.size.y / 2, sp.size.x, sp.size.y)
                                              : new Rect(c.x - sp.radius, c.y - sp.radius, sp.radius * 2, sp.radius * 2);
            // the callout chip is what a controller focuses (A opens the action list); the mouse can click either
            if (NavButton(chipR, "", flat) | GUI.Button(hit, GUIContent.none, flat))
            {
                popupPath = sp.path;
                popupAt = new Vector2(chipR.x + (sp.side < 0 ? 0 : -40), chipR.yMax + 4);
            }
        }

        void DrawActionPopup(PadMap map, System.Action<PadMap> save)
        {
            var r = new Rect(popupAt.x, Mathf.Min(popupAt.y, 720 - 7 * 32 - 20), 170, 7 * 32 + 12);
            Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(1, 1, 1, 0.5f));
            Fill(r, new Color(0.06f, 0.07f, 0.12f, 0.98f));
            int cur = map.ActionOf(popupPath);
            for (int i = 0; i <= 6; i++)
            {
                int a = i < 6 ? i : -1;
                var br = new Rect(r.x + 6, r.y + 6 + i * 32, r.width - 12, 28);
                var st = new GUIStyle(cur == a ? buttonOn : button) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
                if (a >= 0) Fill(new Rect(br.x + 4, br.y + 9, 10, 10), ActionColors[a]);
                if (NavButton(br, "      " + (a >= 0 ? ActionNames[a] : "NOTHING"), st))
                {
                    var m = map.Clone();
                    m.Assign(popupPath, a);
                    save(m);
                    popupPath = null;
                    return;
                }
            }
            if (Event.current.type == EventType.MouseDown && !r.Contains(Event.current.mousePosition))
            {
                popupPath = null;
                Event.current.Use();
            }
        }

        // Pro Controller / Xbox / PlayStation silhouette (600 x 330).
        void DrawPadBody(Vector2 o)
        {
            var ink = new Color(0.02f, 0.02f, 0.03f);
            var shell = new Color(0.2f, 0.22f, 0.27f);
            // grips + body, outline first
            foreach (var (x, y, r) in new[] { (170f, 250f, 92f), (430f, 250f, 92f) }) Circle(o + new Vector2(x, y), r + 4, ink);
            Fill(new Rect(o.x + 76, o.y + 58, 448, 198), ink);
            foreach (var (x, y, r) in new[] { (170f, 250f, 92f), (430f, 250f, 92f) }) Circle(o + new Vector2(x, y), r, shell);
            Fill(new Rect(o.x + 80, o.y + 62, 440, 190), shell);
            // d-pad cross (movement)
            var dp = o + new Vector2(235, 212);
            Fill(new Rect(dp.x - 34, dp.y - 11, 68, 22), new Color(0.12f, 0.13f, 0.16f), false);
            Fill(new Rect(dp.x - 11, dp.y - 34, 22, 68), new Color(0.12f, 0.13f, 0.16f), false);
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

        // Single Joy-Con held sideways (600 x 300).
        void DrawJoyConBody(Vector2 o, bool left)
        {
            var ink = new Color(0.02f, 0.02f, 0.03f);
            var shell = left ? new Color(0.04f, 0.62f, 0.8f) : new Color(0.9f, 0.25f, 0.2f);
            Fill(new Rect(o.x + 56, o.y + 66, 488, 178), ink);
            Fill(new Rect(o.x + 60, o.y + 70, 480, 170), shell);
            Fill(new Rect(o.x + 90, o.y + 52, 420, 20), new Color(0.12f, 0.13f, 0.16f)); // rail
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

        void DrawGenericRemap(Rect area, InputDevice dev, PadMap map)
        {
            float y = area.y + 60;
            if (remapDevice == dev)
            {
                GUI.Label(new Rect(area.x, y, area.width, 30), "Press the button for  " + ActionNames[remapStep] + "   (Esc to cancel)", new GUIStyle(label) { fontSize = 20, fontStyle = FontStyle.Bold });
                return;
            }
            GUI.Label(new Rect(area.x, y, area.width, 20), "This controller has no picture yet: set it up by pressing its buttons.", small);
            y += 28;
            for (int i = 0; i < 6; i++)
            {
                Fill(new Rect(area.x, y + 4, 12, 12), ActionColors[i]);
                GUI.Label(new Rect(area.x + 20, y, 120, 22), ActionNames[i], label);
                GUI.Label(new Rect(area.x + 140, y, 400, 22), string.Join(", ", map.buttons[i] ?? new string[0]), small);
                y += 26;
            }
            if (NavButton(new Rect(area.x, y + 10, 240, 36), "Set by pressing buttons…", button))
            {
                remapDevice = dev;
                remapMap = map.Clone();
                remapStep = 0;
            }
        }

        // The keyboard: both layouts as key caps (each action's cap edged in its colour on the controller pictures),
        // then the tips.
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

        void DrawKeyboardHelp(Rect area)
        {
            GUI.Label(new Rect(area.x, area.y, area.width, 30), "KEYBOARD", new GUIStyle(h2) { fontSize = 24 });
            GUI.Label(new Rect(area.x, area.y + 30, area.width, 20), "Two players can share one keyboard. Pick a controller on the left to see it and change its buttons.", small);
            float cw = (area.width - 16) / 2, top = area.y + 60;
            KeyboardCard(new Rect(area.x, top, cw, 0), "KEYBOARD A", KeyRows(Controllers.LayoutA));
            float bottom = KeyboardCard(new Rect(area.x + cw + 16, top, cw, 0), "KEYBOARD B", KeyRows(Controllers.LayoutB));
            string[] tips =
            {
                "SMASH ATTACKS   tap a direction together with attack, or attack + special.   SHORT HOP   tap jump, or jump + attack.   TECH   shield just before landing.",
                "IN A MATCH   Esc / P pause   ·   2 hitboxes   ·   3 slow motion   ·   4 frame step (5 advances)   ·   0 reset positions",
                "CONTROLLERS   both sticks move; the d-pad moves too.",
            };
            var tr = new Rect(area.x, bottom + 14, area.width, 34 + tips.Length * 26);
            Fill(tr, SysRowA);
            Frame(tr, SysEdge, 2);
            GUI.Label(new Rect(tr.x + 16, tr.y + 8, 300, 22), "QUICK TIPS", sysEyebrow);
            for (int i = 0; i < tips.Length; i++)
                GUI.Label(new Rect(tr.x + 16, tr.y + 30 + i * 26, tr.width - 32, 26), tips[i], sysBody);
        }

        // One layout's card: a striped row per action, its keys as caps. Returns its bottom.
        float KeyboardCard(Rect r, string name, (string action, int color, Key[] keys)[] rows)
        {
            const float rh = 38;
            r.height = 40 + rows.Length * (rh + 4);
            Fill(r, new Color(SysRowB.r, SysRowB.g, SysRowB.b, 0.8f));
            Frame(r, SysEdge, 2);
            GUI.Label(new Rect(r.x + 16, r.y + 6, r.width - 32, 30), name, sysName);
            for (int i = 0; i < rows.Length; i++)
            {
                var (action, color, keys) = rows[i];
                var row = new Rect(r.x + 8, r.y + 40 + i * (rh + 4), r.width - 16, rh);
                SysRow(row, i, false);
                GUI.Label(new Rect(row.x + 12, row.y, 110, rh), action, sysName);
                var edge = color >= 0 ? ActionColors[color] : new Color(Neon.r, Neon.g, Neon.b, 0.6f);
                float kx = row.x + 126;
                foreach (var key in keys)
                {
                    string k = KeyName(key);
                    float kw = Mathf.Max(36, chip.CalcSize(new GUIContent(k)).x + 22);
                    KeyCap(new Rect(kx, row.y + 6, kw, rh - 12), k, edge);
                    kx += kw + 6;
                }
            }
            return r.yMax;
        }

        // --- Character meters ----------------------------------------------------------------------------
        // Under the percent: Rick's four shot charges (selected one outlined), Donny's high meter
        // (flashing at peak high).

        // --- Match HUD (Smash Ultimate style) -----------------------------------------------------------
        GUIStyle hudPctStyle, hudSignStyle, hudNameStyle, hudTagStyle, bannerBig;
        readonly float[] hudLastPct = new float[4];
        readonly float[] hudShakeUntil = new float[4];
        static Texture2D streakTex;

        // Text with a thick outline, an optional thin inner outline, and a two-tone (lit top) fill.
        static void GradientText(Rect r, string text, GUIStyle st, Color top, Color bottom, Color outline, float thick, Color? inner = null, float innerThick = 0)
        {
            var old = st.normal.textColor;
            int steps = thick > 3 ? 20 : 10;
            TextColor(st, outline);
            GUI.Label(new Rect(r.x + thick * 0.5f, r.y + thick * 0.9f, r.width, r.height), text, st); // drop
            for (int k = 0; k < steps; k++)
            {
                float a = k * Mathf.PI * 2 / steps;
                GUI.Label(new Rect(r.x + Mathf.Cos(a) * thick, r.y + Mathf.Sin(a) * thick, r.width, r.height), text, st);
            }
            if (inner.HasValue)
            {
                TextColor(st, inner.Value);
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI / 6;
                    GUI.Label(new Rect(r.x + Mathf.Cos(a) * innerThick, r.y + Mathf.Sin(a) * innerThick, r.width, r.height), text, st);
                }
            }
            TextColor(st, bottom);
            GUI.Label(r, text, st);
            GUI.BeginGroup(new Rect(r.x, r.y, r.width, r.height * 0.53f)); // top half lit
            TextColor(st, Color.Lerp(bottom, top, 0.7f));
            GUI.Label(new Rect(0, 0, r.width, r.height), text, st);
            GUI.EndGroup();
            GUI.BeginGroup(new Rect(r.x, r.y, r.width, r.height * 0.44f));
            TextColor(st, top);
            GUI.Label(new Rect(0, 0, r.width, r.height), text, st);
            GUI.EndGroup();
            TextColor(st, old);
        }

        // The damage number's colour, stepped like Smash's so KO range reads at a glance: white at 0, yellow by 50, orange
        // by 80, red by 110, dark red from 150. (It was one straight white -> red line over 0..150, washed toward white, so
        // 60% and 110% came out the same orange.)
        static readonly (float pct, Color col)[] DamageRamp =
        {
            (0, new Color(1f, 1f, 1f)),
            (50, new Color(1f, 0.9f, 0.35f)),
            (80, new Color(1f, 0.58f, 0.1f)),
            (110, new Color(0.95f, 0.18f, 0.08f)),
            (150, new Color(0.62f, 0.04f, 0.05f)),
        };

        static Color DamageColor(float pct, float alpha)
        {
            var c = DamageRamp[DamageRamp.Length - 1].col;
            for (int k = 1; k < DamageRamp.Length; k++)
                if (pct < DamageRamp[k].pct)
                {
                    var (p0, c0) = DamageRamp[k - 1];
                    var (p1, c1) = DamageRamp[k];
                    c = Color.Lerp(c0, c1, Mathf.InverseLerp(p0, p1, pct));
                    break;
                }
            c.a = alpha;
            return c;
        }

        void DrawFighterHud(Rect r, int i, Fighter f)
        {
            var def = GameData.Character(f.charId);
            var baseDef = GameData.Character(f.baseChar ?? f.charId); // (after a dev swap: still who they were)
            bool gone = f.state == FState.ELIMINATED;
            float fade = gone ? 0.35f : 1f;
            var pc = PortColor(i);
            hudPctStyle ??= new GUIStyle(pct) { fontSize = 58, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Overflow };
            hudSignStyle ??= new GUIStyle(pct) { fontSize = 28, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Overflow };
            hudNameStyle ??= new GUIStyle(h2) { fontSize = 15, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Overflow };
            hudTagStyle ??= new GUIStyle(chip) { fontSize = 11, normal = { textColor = Ink } };

            // round badge in the player's colour, the fighter's portrait on it
            var c = new Vector2(r.x + 48, r.y + 46);
            Circle(c, 46, new Color(0, 0, 0, 0.5f * fade));
            Circle(c, 42, new Color(pc.r * 0.45f, pc.g * 0.45f, pc.b * 0.45f, 0.95f * fade));
            Circle(c, 35, new Color(pc.r, pc.g, pc.b, 0.3f * fade));
            var tex = SkinPortraitId(f) is string spid ? Portrait(spid) : Portrait(baseDef.id);
            var oldColor = GUI.color;
            GUI.color = new Color(1, 1, 1, fade);
            if (tex != null) GUI.DrawTexture(new Rect(c.x - 46, c.y - 50, 92, 92), tex, ScaleMode.ScaleAndCrop);
            GUI.color = oldColor;
            if (!gone && game.world != null && game.world.surge) DrawSurgeRing(c, game.world.SurgeOwner(f)); // the Surge Meter round the badge

            // damage: big shaded italic number, white -> yellow -> orange -> red, jolting when it goes up (M&M's: the one the
            // player has now; both, with who's leading and who's down, on the two pills above: DrawDuo)
            var shown = game.world != null && f.duoMate >= 0 ? game.world.Controlled(i) : f;
            float p = (float)shown.percent;
            if (p > hudLastPct[i] + 0.5f) hudShakeUntil[i] = Time.unscaledTime + 0.3f;
            hudLastPct[i] = p;
            float shake = Mathf.Max(0, hudShakeUntil[i] - Time.unscaledTime) / 0.3f;
            var jolt = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 5 * shake;
            var col = DamageColor(p, fade);
            if (shake > 0.5f) col = Color.Lerp(col, Color.white, 0.5f);
            // the gradient's light top: strong on a low, pale number, faint once it's red, so 60% and 110% never look alike
            float hiLift = Mathf.Lerp(0.45f, 0.12f, Mathf.InverseLerp(40, 120, p));
            string num = gone ? "" : Mathf.FloorToInt(p).ToString();
            // their emblem, just left of the percent: one group, the emblem at a fixed spot and the digits always starting
            // after it (9%, 99%, 199% never reach back over it), filled with the player's slot colour (GameUI.Emblems.cs)
            var hudEmb = FighterEmblem(baseDef.id);
            // (a wide series logo, the Marvel wordmark, up to 1.45x as wide: "199%" still ends inside the gap to the next card)
            const float EmbX = 100, EmbSize = 34;
            float embW = hudEmb != null ? EmblemWidth(hudEmb, EmbSize, 1.45f) : 0;
            if (hudEmb != null)
                DrawEmblem(new Rect(r.x + EmbX, r.y + 10, embW, EmbSize), hudEmb, new Color(Mathf.Lerp(pc.r, 1, 0.12f), Mathf.Lerp(pc.g, 1, 0.12f), Mathf.Lerp(pc.b, 1, 0.12f), fade),
                    new Color(Ink.r, Ink.g, Ink.b, fade), 2f);
            float digitsX = hudEmb != null ? EmbX + embW + 4 : EmbX;
            if (!gone)
            {
                var sz = hudPctStyle.CalcSize(new GUIContent(num));
                var pr = new Rect(r.x + digitsX + jolt.x, r.y - 6 + jolt.y, sz.x + 8, 70);
                var dark = new Color(col.r * 0.62f, col.g * 0.62f, col.b * 0.62f, fade);
                GradientText(pr, num, hudPctStyle, Color.Lerp(col, Color.white, hiLift), dark, new Color(Ink.r, Ink.g, Ink.b, fade), 3.5f);
                GradientText(new Rect(pr.x + sz.x - 4, pr.y + 26, 40, 40), "%", hudSignStyle, Color.Lerp(col, Color.white, hiLift), dark, new Color(Ink.r, Ink.g, Ink.b, fade), 2.2f);
            }

            // stocks as plain circles in the player's colour (a time battle: their KOs), then the name with the player / CPU tag
            bool scoring = game.world != null && game.world.TimeScoring;
            if (scoring && !gone) DrawKoScore(new Vector2(r.x + 102, r.y + 57), f, pc);
            int stocks = scoring ? 0 : Mathf.Min(f.stocks, 6);
            GUI.color = new Color(1, 1, 1, fade);
            for (int s = 0; s < stocks; s++)
            {
                var sc = new Vector2(r.x + 108 + s * 18, r.y + 66);
                Circle(sc, 7.5f, new Color(Ink.r, Ink.g, Ink.b, 0.85f * fade));
                Circle(sc, 5.5f, new Color(pc.r, pc.g, pc.b, fade));
                Circle(sc + new Vector2(-1.5f, -1.5f), 2f, new Color(1, 1, 1, 0.45f * fade)); // a little shine
            }
            if (f.stocks > 6 && !scoring) OutlinedText(new Rect(r.x + 100 + 6 * 20, r.y + 58, 40, 18), "x" + f.stocks, hudNameStyle, Color.white, 1);
            GUI.color = oldColor;
            var tag = new Rect(r.x + 100, r.y + 80, 30, 16);
            Fill(tag, new Color(pc.r, pc.g, pc.b, fade), false);
            bool cpu = i < game.players.Count && game.players[i].control == "cpu";
            GUI.Label(tag, cpu ? "CPU" : "P" + (i + 1), hudTagStyle);
            OutlinedText(new Rect(r.x + 136, r.y + 78, r.width - 136, 22), baseDef.name.ToUpper(), hudNameStyle, new Color(1, 1, 1, fade), 1.5f);
            if (!gone) DrawMeter(new Rect(r.x + 100, r.y + 98, 130, 4), f, def);
            if (!gone && f.duoMate >= 0 && game.world != null) DrawDuo(new Rect(r.x + 100, r.y - 24, 150, 20), f, game.world.fighters[f.duoMate], def);
            if (!gone && def.studs != null) DrawStuds(new Vector2(r.x + 14, r.y - 16), f, def);
            if (!gone && def.dumplings != null) DrawDumplings(new Vector2(r.x + 14, r.y - 16), f, def);
            if (!gone && def.soul != null && def.soul.hud == "cards") DrawCards(new Vector2(r.x + 12, r.y - 34), f, def);
            else if (!gone && def.soul != null) DrawSoul(new Vector2(r.x + 30, r.y - 18), f, def);
            if (!gone && def.jet != null && def.shots.Count > 0)
            {
                var sc = new Vector2(r.x + r.width - 2, r.y + 88);
                var shot = def.shots[Mathf.Clamp(f.shot, 0, def.shots.Count - 1)];
                var gc = Mats.Hex(shot.color);
                float ga = f.ammo[f.shot] < shot.cost ? 0.4f : 1f;
                Circle(sc, 11, new Color(gc.r, gc.g, gc.b, ga));
                Circle(sc, 9, new Color(0.04f, 0.06f, 0.09f, 0.95f));
                ShotIcon(shot.id, sc, 6, new Color(Mathf.Lerp(gc.r, 1, 0.35f), Mathf.Lerp(gc.g, 1, 0.35f), Mathf.Lerp(gc.b, 1, 0.35f), ga), new Color(0.04f, 0.06f, 0.09f));
            }
        }

        // M&M's: a pill each above the percent, in their candy colours: "RED 34%" / "YELLOW 12%", the one the player has now
        // marked ▶ and rimmed white, one knocked out for the stock faded, "DOWN".
        // One skin swatch on a select panel: clicked to the next look (a duo's: never the one its other half is in), the
        // announcer calling it (its "call", or the profile's skinDefaultCall coming back round to its own).
        void SkinSwatch(Rect sr, PlayerSetup p, View.ModelProfile prof, bool partner, View.ModelProfile other, Color own)
        {
            int kinds = prof.skins.Count + 1, raw = partner ? p.skin2 : p.skin;
            bool random = raw == PlayerSetup.SkinRandom;
            int sk = random ? 0 : raw % kinds;
            HotButton(sr, "", flat, () =>
            {
                // its own look, each skin / colour, then RANDOM, round again
                const bool hasRandom = true;
                int oraw = partner ? p.skin : p.skin2;
                string avoid = other != null && oraw != PlayerSetup.SkinRandom ? other.SkinName(oraw % (other.skins.Count + 1)) : null;
                int next;
                if (random) next = 0;
                else
                {
                    next = sk;
                    for (int k = 1; k <= kinds; k++)
                    {
                        next = sk + k;
                        if (next >= kinds) { next = hasRandom ? PlayerSetup.SkinRandom : next % kinds; if (next == PlayerSetup.SkinRandom) break; }
                        if (prof.SkinName(next) != avoid) break;
                    }
                }
                if (next == 0 && prof.SkinName(0) == avoid) next = 1 % kinds; // (round to its own look: the other half has it)
                if (partner) p.skin2 = next; else p.skin = next;
                string call = next == PlayerSetup.SkinRandom ? "skin_random" : next > 0 ? prof.skins[next - 1].call : prof.skinDefaultCall;
                if (!string.IsNullOrEmpty(call)) game.Announce(call);
                game.SaveSetup();
            });
            bool over = sr.Contains(Event.current.mousePosition) || HandOver(sr, out _);
            var skin = random ? null : prof.SkinAt(sk);
            var swatch = own;
            if (skin != null)
            {
                if (skin.swatch != null) swatch = skin.swatch.Value;
                else foreach (var c in skin.colors.Values) { swatch = c; break; }
            }
            Circle(sr.center + new Vector2(1, 2), 13, new Color(0, 0, 0, 0.35f));
            Circle(sr.center, over ? 14 : 13, over ? Color.white : Ink);
            if (random) // RANDOM: a rainbow ring and a "?"
            {
                for (int k = 0; k < 6; k++)
                {
                    float a = (k / 6f + Time.unscaledTime * 0.25f) * Mathf.PI * 2;
                    Circle(sr.center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 5.5f, 4.5f, Rainbow(k / 6f));
                }
                OutlinedText(sr, "?", chip, Color.white, 1.2f);
            }
            else Circle(sr.center, 10, swatch);
            if (over) OutlinedText(new Rect(sr.x - 90, sr.yMax + 2, 116, 18), random ? "RANDOM" : prof.SkinName(sk).ToUpper(), chip, Color.white, 1.2f);
        }

        // A fighter's name on its select panel: an M&M's pair by who's picked ("Brown & Blue"), anyone else's own.
        static string SelectName(CharacterDef def, PlayerSetup p)
        {
            if (def.duo == null || !View.ModelLibrary.Profiles.TryGetValue(def.modelProfile ?? "", out var lp)
                || !View.ModelLibrary.Profiles.TryGetValue(def.duo.partnerProfile ?? "", out var pp) || lp.skins.Count == 0 || pp.skins.Count == 0)
                return def.name;
            string N(View.ModelProfile pr, int v) => v == PlayerSetup.SkinRandom ? "Random" : pr.SkinName(v % (pr.skins.Count + 1));
            return N(lp, p.skin) + " & " + N(pp, p.skin2);
        }

        // The portrait id of the skin a fighter is in this match (its "call": skin_carter...; null: its own look's portrait).
        string SkinPortraitId(Fighter m)
        {
            var cdef = GameData.Character(m.charId);
            if (m.baseChar != null || cdef == null || m.port >= game.fighterAlts.Length) return null;
            string profId = m.duoSecond && cdef.duo?.partnerProfile != null ? cdef.duo.partnerProfile : cdef.modelProfile;
            if (!View.ModelLibrary.Profiles.TryGetValue(profId ?? "", out var prof)) return null;
            int alt = game.fighterAlts[m.port];
            // (an M&M: its own portrait unless the pair is the usual Red and Yellow, whose shared art stays)
            if (cdef.duo != null && alt == 0 && m.duoMate >= 0 && m.duoMate < game.fighterAlts.Length && game.fighterAlts[m.duoMate] == 0) return null;
            string id = alt % 100 > 0 ? prof.SkinAt(alt)?.call : cdef.duo != null ? prof.skinDefaultCall : null;
            if (id == null && alt >= 100 && prof.skinProfile2 != null && View.ModelLibrary.Profiles.TryGetValue(prof.skinProfile2, out var p2))
                id = p2.SkinAt(alt / 100)?.call; // (his own suit, another Tony)
            return id != null && Portrait(id) != null ? id : null;
        }

        // A fighter's portrait: its skin's (Carter's, Demon's, Brown's), else its own.
        Texture2D FighterPortrait(Fighter m) => Portrait(SkinPortraitId(m) ?? m.baseChar ?? m.charId);

        // The select panel's picture for a skin picked there (its own tile), or an M&M pair that isn't Red and Yellow (each
        // one's cut-out over the tiles' backdrop: lead, partner). Null: the fighter's own art.
        Texture2D SkinTile(CharacterDef def, PlayerSetup p, out Texture2D lead, out Texture2D partner)
        {
            lead = partner = null;
            if (!View.ModelLibrary.Profiles.TryGetValue(def.modelProfile ?? "", out var lp) || lp.skins.Count == 0) return null;
            string Call(View.ModelProfile pr, int v) => v == PlayerSetup.SkinRandom ? null : v % (pr.skins.Count + 1) is int a && a > 0 ? pr.skins[a - 1].call : pr.skinDefaultCall;
            if (def.duo != null && View.ModelLibrary.Profiles.TryGetValue(def.duo.partnerProfile ?? "", out var pp) && pp.skins.Count > 0)
            {
                if (p.skin == 0 && p.skin2 == 0) return null;
                string lc = Call(lp, p.skin), pc = Call(pp, p.skin2);
                lead = lc != null ? Portrait(lc) : null;
                partner = pc != null ? Portrait(pc) : null;
                return lead != null || partner != null ? Portrait("skin_back_tile") : null;
            }
            if (p.skin != 0 && p.skin != PlayerSetup.SkinRandom)
                return Call(lp, p.skin) is string c ? Portrait(c + "_tile") : null;
            // (its own suit with a Tony of another look: his)
            if (lp.skinProfile2 != null && View.ModelLibrary.Profiles.TryGetValue(lp.skinProfile2, out var p2) && p2.skins.Count > 0
                && p.skin2 != 0 && p.skin2 != PlayerSetup.SkinRandom && Call(p2, p.skin2) is string c2)
                return Portrait(c2 + "_tile");
            return null;
        }

        // An M&M's own name in the match (the one picked: "Brown"), or the duo's leader / partner name.
        string DuoName(Fighter m, CharacterDef def)
        {
            var alts = game.fighterAlts;
            string n = m.port < alts.Length ? GameLoop.SkinNameOf(m, alts[m.port]) : null;
            return n ?? (m.duoSecond ? def.duo.partner : def.duo.leader);
        }

        // ...and its candy colour (the skin's swatch, else the character's colour / accent).
        Color DuoColor(Fighter m, CharacterDef def)
        {
            var c = Mats.Hex(m.duoSecond ? def.modelAccent : def.modelColor);
            var cdef = def;
            string profId = m.duoSecond ? cdef.duo.partnerProfile : cdef.modelProfile;
            if (m.port < game.fighterAlts.Length && View.ModelLibrary.Profiles.TryGetValue(profId ?? "", out var prof))
            {
                var sk = prof.SkinAt(game.fighterAlts[m.port]);
                if (sk?.swatch != null) c = sk.swatch.Value;
            }
            return c;
        }

        GUIStyle duoPillStyle;
        void DrawDuo(Rect r, Fighter lead, Fighter partner, CharacterDef def)
        {
            duoPillStyle ??= new GUIStyle(hudTagStyle) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            float pw = (r.width - 6) / 2;
            int k = 0;
            foreach (var m in new[] { lead, partner })
            {
                var pr = new Rect(r.x + k * (pw + 6), r.y, pw, r.height);
                var cc = DuoColor(m, def);
                bool down = m.duoOut || !m.IsActive;
                Fill(new Rect(pr.x + 2, pr.y + 2, pr.width, pr.height), new Color(0, 0, 0, 0.45f), false);
                Fill(pr, new Color(cc.r * 0.75f, cc.g * 0.75f, cc.b * 0.75f, down ? 0.35f : 0.95f), false);
                if (m.duoLead && !down) Frame(pr, Color.white, 2);
                string who = DuoName(m, def).ToUpper();
                string text = (m.duoLead && !down ? "▶ " : "") + who + "  " + (down ? "DOWN" : Mathf.FloorToInt((float)m.percent) + "%");
                OutlinedText(pr, text, duoPillStyle, new Color(1, 1, 1, down ? 0.6f : 1), 1.2f);
                k++;
            }
        }

        // Po's bowl, above his portrait: a dumpling and how many are left (the bowl itself once they're gone;
        // faded with nothing left until a KO fills it).
        GUIStyle bowlStyle;
        void DrawDumplings(Vector2 c, Fighter f, CharacterDef def)
        {
            var old = GUI.color;
            bool bowl = f.dumplingsLeft <= 0;
            float a = f.dumplingsLeft < 0 ? 0.35f : 1f;
            if (bowl)
            {
                Circle(c, 12, new Color(Ink.r, Ink.g, Ink.b, 0.9f * a));
                GUI.BeginGroup(new Rect(c.x - 12, c.y - 2, 24, 14)); // the bottom half: a bowl
                Circle(new Vector2(12, 2), 10, new Color(0.78f, 0.42f, 0.2f, a));
                GUI.EndGroup();
                Fill(new Rect(c.x - 11, c.y - 3, 22, 3), new Color(0.9f, 0.55f, 0.3f, a), false);
            }
            else
            {
                Circle(c, 12, new Color(Ink.r, Ink.g, Ink.b, 0.9f));
                Circle(c + new Vector2(0, 1), 10, new Color(0.97f, 0.94f, 0.86f));
                for (int k = -1; k <= 1; k++) Line(c + new Vector2(k * 3, -8), c + new Vector2(k * 1.5f, -2), new Color(0.75f, 0.68f, 0.55f), 1.5f); // pleats
            }
            bowlStyle ??= new GUIStyle(hudNameStyle) { fontSize = 17 };
            OutlinedText(new Rect(c.x + 16, c.y - 11, 80, 22), bowl ? (f.dumplingsLeft < 0 ? "0" : "BOWL") : "x" + f.dumplingsLeft, bowlStyle, new Color(1, 1, 1, a), 1.5f);
            GUI.color = old;
        }

        // The Lego man's studs, above his portrait: a spinning stud (bronze, then silver at 50, gold at
        // 100, blue at 200, purple at 500) and the count, pulsing when he can build his next gear.
        GUIStyle studStyle;

        void DrawStuds(Vector2 c, Fighter f, CharacterDef def)
        {
            int n = Mathf.FloorToInt((float)f.studs);
            Color col = n >= 500 ? new Color(0.66f, 0.36f, 0.96f) : n >= 200 ? new Color(0.25f, 0.56f, 1f)
                : n >= 100 ? new Color(1f, 0.8f, 0.2f) : n >= 50 ? new Color(0.8f, 0.82f, 0.88f) : new Color(0.72f, 0.5f, 0.3f);
            float spin = Mathf.Max(0.12f, Mathf.Abs(Mathf.Cos(Time.unscaledTime * 3f)));
            float rr = 11;
            var old = GUI.color;
            GUI.color = new Color(Ink.r, Ink.g, Ink.b, 0.9f);
            GUI.DrawTexture(new Rect(c.x - (rr + 2) * spin, c.y - rr - 2, (rr + 2) * 2 * spin, (rr + 2) * 2), Disc());
            GUI.color = col * 0.7f + new Color(0, 0, 0, 0.3f);
            GUI.DrawTexture(new Rect(c.x - rr * spin, c.y - rr, rr * 2 * spin, rr * 2), Disc());
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - rr * 0.72f * spin, c.y - rr * 0.72f, rr * 1.44f * spin, rr * 1.44f), Disc());
            GUI.color = new Color(1, 1, 1, 0.6f);
            GUI.DrawTexture(new Rect(c.x - rr * 0.45f * spin, c.y - rr * 0.55f, rr * 0.45f * spin, rr * 0.4f), Disc()); // shine
            GUI.color = old;
            bool ready = f.gearTier < def.studs.tiers.Length && f.studs >= def.studs.tiers[f.gearTier];
            studStyle ??= new GUIStyle(hudNameStyle) { fontSize = 17 };
            var tc = ready ? Color.Lerp(Color.white, col, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8)) : Color.white;
            OutlinedText(new Rect(c.x + 16, c.y - 11, 80, 22), n.ToString(), studStyle, tc, 1.5f);
        }

        // A call-out across the middle of the screen: pops in, with a red-hot speed streak behind it.
        // One of the owner's call-out pictures (ui/kit/callouts/<name>.png: READY, GO!, GAME!, TIME!, SUDDEN DEATH, KO,
        // CIRCUIT BREAKER), `width` wide, centred on (cx, cy), scaled about its centre. False: the picture is missing.
        bool Callout(string name, float cx, float cy, float width, float scale = 1, float alpha = 1)
        {
            var t = Kit("callouts/" + name + ".png");
            if (t == null) return false;
            float hh = width * t.height / t.width;
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * alpha);
            ScaledAbout(new Vector2(cx, cy), scale, () => GUI.DrawTexture(new Rect(cx - width / 2, cy - hh / 2, width, hh), t));
            GUI.color = old;
            return true;
        }

        void Banner(string text, Color top, Color bottom, bool streak, float w, float h, int ageFrames)
        {
            bannerBig ??= new GUIStyle(banner) { fontSize = 138, clipping = TextClipping.Overflow };
            float k = Mathf.Clamp01(ageFrames / 8f);
            float cy = h * 0.42f;
            if (streak)
            {
                if (streakTex == null)
                {
                    streakTex = new Texture2D(256, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                    for (int y = 0; y < 64; y++)
                        for (int x = 0; x < 256; x++)
                        {
                            float v = (y - 31.5f) / 32f, u = x / 255f;
                            float a = Mathf.Exp(-v * v * 6) * Mathf.SmoothStep(0, 1, Mathf.Min(u, 1 - u) * 5);
                            streakTex.SetPixel(x, y, new Color(1, 1, 1, a));
                        }
                    streakTex.Apply();
                }
                float sw = w * (0.35f + 0.95f * k);
                var old = GUI.color;
                GUI.color = new Color(Accent.r, Accent.g, Accent.b, 0.8f);
                GUI.DrawTexture(new Rect(w / 2 - sw / 2, cy - 78, sw, 156), streakTex);
                GUI.color = new Color(Neon.r, Neon.g, Neon.b, 0.85f);
                GUI.DrawTexture(new Rect(w / 2 - sw * 0.47f, cy - 38, sw * 0.94f, 76), streakTex);
                GUI.color = new Color(1, 1, 1, 0.95f);
                GUI.DrawTexture(new Rect(w / 2 - sw * 0.44f, cy - 12, sw * 0.88f, 24), streakTex);
                GUI.color = old;
            }
            var m = GUI.matrix;
            GUIUtility.ScaleAroundPivot(Vector2.one * Mathf.Lerp(1.35f, 1f, Mathf.SmoothStep(0, 1, k)), new Vector2(w / 2, cy));
            // the circuit "glitch": cyan and magenta ghosts split off either side, closing in as it lands
            float split = 3 + 16 * (1 - k);
            var oldTc = bannerBig.normal.textColor;
            TextColor(bannerBig, new Color(Neon.r, Neon.g, Neon.b, 0.75f));
            GUI.Label(new Rect(-split, cy - 95, w, 190), text, bannerBig);
            TextColor(bannerBig, new Color(Accent.r, Accent.g, Accent.b, 0.75f));
            GUI.Label(new Rect(split, cy - 95, w, 190), text, bannerBig);
            TextColor(bannerBig, oldTc);
            GradientText(new Rect(0, cy - 95, w, 190), text, bannerBig, top, bottom, Ink, 9f, Color.white, 4f);
            GUI.matrix = m;
        }

        // The Knight's SOUL vessel (as in Hollow Knight): a round glass over his portrait, filling with white SOUL from the
        // bottom; it glows once there's a spell's worth. His charm's name beside it.
        void DrawSoul(Vector2 c, Fighter f, CharacterDef def)
        {
            const float R = 15;
            float k = Mathf.Clamp01((float)(f.soul / def.soul.max));
            Circle(c, R + 3, new Color(Ink.r, Ink.g, Ink.b, 0.9f));
            Circle(c, R, new Color(0.08f, 0.09f, 0.13f, 0.95f));
            bool ready = f.soul >= def.soul.cost;
            var fill = ready ? Color.Lerp(new Color(0.9f, 0.94f, 1f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5)) : new Color(0.72f, 0.76f, 0.85f);
            float level = c.y + R - 2 * R * k; // the surface of the SOUL in it
            for (float y = c.y - R; y < c.y + R; y += 2)
            {
                if (y + 2 <= level) continue;
                float dy = Mathf.Abs(y + 1 - c.y), half = Mathf.Sqrt(Mathf.Max(0, R * R - dy * dy));
                Fill(new Rect(c.x - half, Mathf.Max(y, level), half * 2, Mathf.Min(2, y + 2 - level)), fill, false);
            }
            if (ready) Circle(c + new Vector2(-5, -6), 3.5f, new Color(1, 1, 1, 0.6f)); // a glint
            var charm = def.Charm(f.charm);
            if (charm != null) OutlinedText(new Rect(c.x + R + 6, c.y - 9, 160, 18), charm.name.ToUpper(), hudNameStyle, new Color(0.9f, 0.94f, 1f), 1.5f);
        }

        // Cuphead's super meter (as in Cuphead): his cards in a row over his portrait. Each fills from the bottom with its red
        // back as his hits land, one at a time; a full one stands a little taller. With all five full they turn round and
        // round on their upright axis, one after another: the Super is ready.
        void DrawCards(Vector2 at, Fighter f, CharacterDef def)
        {
            const float W = 13, H = 19, Gap = 3;
            int n = Mathf.Max(1, Mathf.RoundToInt((float)(def.soul.max / def.soul.cost)));
            bool all = f.soul >= def.soul.max - 1e-6;
            var red = new Color(0.84f, 0.12f, 0.16f);
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Clamp01((float)((f.soul - i * def.soul.cost) / def.soul.cost));
                float cx = at.x + i * (W + Gap) + W / 2;
                float lift = k >= 1 ? 3 : 0;
                float y = at.y - lift;
                float w = W, spin = 1;
                if (all)
                {
                    spin = Mathf.Cos(Time.unscaledTime * 5f - i * 0.6f); // round and round on its upright axis
                    w = Mathf.Max(1.5f, W * Mathf.Abs(spin));
                }
                var card = new Rect(cx - w / 2, y, w, H);
                Fill(new Rect(card.x - 1.5f, card.y - 1.5f, card.width + 3, card.height + 3), new Color(Ink.r, Ink.g, Ink.b, 0.95f), false);
                if (all && spin < 0)
                {
                    // its face, turned to us: white, a red C
                    Fill(card, new Color(0.98f, 0.96f, 0.9f), false);
                    if (w > 6) Circle(new Vector2(cx, y + H / 2), Mathf.Min(w, W) * 0.28f, red);
                    if (w > 6) Circle(new Vector2(cx + w * 0.08f, y + H / 2), Mathf.Min(w, W) * 0.17f, new Color(0.98f, 0.96f, 0.9f));
                    continue;
                }
                Fill(card, new Color(0.1f, 0.08f, 0.1f, 0.9f), false);
                if (k <= 0) continue;
                // the red back rising up it (a full one: its white border and a diamond in the middle)
                float h = H * k;
                Fill(new Rect(card.x, card.yMax - h, card.width, h), k >= 1 ? red : new Color(0.62f, 0.1f, 0.13f), false);
                if (k >= 1)
                {
                    Frame(new Rect(card.x + 1.5f, card.y + 1.5f, card.width - 3, card.height - 3), new Color(1, 0.95f, 0.88f, 0.9f), 1);
                    if (w > 6) Fill(new Rect(cx - 2, y + H / 2 - 2, 4, 4), new Color(1, 0.95f, 0.88f, 0.9f), false);
                }
            }
            if (all) OutlinedText(new Rect(at.x + n * (W + Gap) + 4, at.y, 80, 18), "SUPER!", hudNameStyle, Color.Lerp(new Color(1f, 0.85f, 0.3f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8)), 1.5f);
        }

        void DrawMeter(Rect r, Fighter f, CharacterDef def)
        {
            if (def.shots.Count > 0 && def.jet == null)
            {
                int n = def.shots.Count;
                float bw = (r.width - (n - 1) * 3) / n;
                for (int i = 0; i < n; i++)
                {
                    var b = new Rect(r.x + i * (bw + 3), r.y, bw, r.height);
                    if (i == f.shot) Fill(new Rect(b.x - 2, b.y - 2, b.width + 4, b.height + 4), Color.white, false);
                    Fill(b, new Color(0, 0, 0, 0.6f), false);
                    var c = Mats.Hex(def.shots[i].color);
                    if (f.ammo[i] < def.shots[i].cost) c.a = 0.4f;
                    Fill(new Rect(b.x, b.y, b.width * (float)f.ammo[i] / 100f, b.height), c, false);
                }
            }
            else if (def.stamina != null) // Po's energy: green, yellow, then flashing red once he's tired
            {
                float k = Mathf.Clamp01((float)(f.stamina / def.stamina.max));
                bool tired = SimWorld.Tired(f, def);
                Fill(r, new Color(0, 0, 0, 0.6f), false);
                var c = f.passedOut ? new Color(0.5f, 0.5f, 0.55f)
                    : tired ? Color.Lerp(new Color(0.95f, 0.2f, 0.15f), Color.white, 0.3f + 0.3f * Mathf.Sin(Time.unscaledTime * 12))
                    : Color.Lerp(new Color(1f, 0.82f, 0.2f), new Color(0.42f, 0.86f, 0.3f), Mathf.InverseLerp(0.3f, 0.7f, k));
                Fill(new Rect(r.x, r.y, r.width * k, r.height), c, false);
            }
            else if (def.honey != null) // Grudge's honey jar: a notch for every lick; under it her tier, a pip each
            {
                float k = Mathf.Clamp01((float)(f.honey / def.honey.max));
                Fill(r, new Color(0, 0, 0, 0.6f), false);
                bool ready = f.honey >= def.honey.cost;
                Fill(new Rect(r.x, r.y, r.width * k, r.height), ready ? new Color(1f, 0.70f, 0.12f) : new Color(0.62f, 0.42f, 0.16f), false);
                for (double n = def.honey.cost; n < def.honey.max; n += def.honey.cost)
                    Fill(new Rect(r.x + r.width * (float)(n / def.honey.max) - 1, r.y, 2, r.height), new Color(0.05f, 0.03f, 0.02f), false);
                if (def.grudge != null)
                {
                    int tier = SimWorld.Tier(f, def);
                    var pink = View.EffectsView.GrudgePink;
                    float w = (r.width - 6) / 3, ph = Mathf.Max(3, r.height * 0.6f);
                    for (int i = 0; i < 3; i++)
                    {
                        var c = i > tier ? new Color(0, 0, 0, 0.55f) : tier == 2 ? Color.Lerp(pink, Color.white, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 12)) : tier == 1 ? pink : new Color(0.75f, 0.45f, 0.58f);
                        Fill(new Rect(r.x + i * (w + 3), r.y - ph - 2, w, ph), c, false);
                    }
                }
            }
            else if (def.terraria != null) // Terraria Guy's rocket fuel
            {
                float k = Mathf.Clamp01(f.tgFuel / (float)Mathf.Max(1, def.terraria.fuelFrames));
                Fill(r, new Color(0, 0, 0, 0.6f), false);
                Fill(new Rect(r.x, r.y, r.width * k, r.height), k < 0.3f ? new Color(1f, 0.35f, 0.15f) : new Color(1f, 0.7f, 0.25f), false);
            }
            else if (def.jet != null) // Buzz's jetpack fuel (dims while it's empty)
            {
                float k = Mathf.Clamp01((float)(f.jet / def.jet.max));
                Fill(r, new Color(0, 0, 0, 0.6f), false);
                var c = k < 0.35f ? Color.Lerp(new Color(1f, 0.35f, 0.15f), Color.white, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 10)) : new Color(1f, 0.62f, 0.2f);
                Fill(new Rect(r.x, r.y, r.width * k, r.height), c, false);
            }
            else if (def.jug != null) // Jonesy's chug jug: blue, draining as he drinks (dim once it's empty)
            {
                float k = Mathf.Clamp01((float)(f.jug / def.jug.max));
                Fill(r, new Color(0, 0, 0, 0.6f), false);
                Fill(new Rect(r.x, r.y, r.width * k, r.height), k > 0 ? new Color(0.3f, 0.62f, 1f) : new Color(0.4f, 0.42f, 0.5f), false);
            }
            else if (def.soul != null && def.soul.hud != "cards") // the Knight's SOUL: white, a notch for every spell's worth, glowing where one's ready
            {
                float k = Mathf.Clamp01((float)(f.soul / def.soul.max));
                Fill(r, new Color(0, 0, 0, 0.6f), false);
                bool ready = f.soul >= def.soul.cost;
                var c = ready ? Color.Lerp(new Color(0.93f, 0.96f, 1f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5)) : new Color(0.7f, 0.74f, 0.82f);
                Fill(new Rect(r.x, r.y, r.width * k, r.height), c, false);
                for (double n = def.soul.cost; n < def.soul.max; n += def.soul.cost)
                    Fill(new Rect(r.x + r.width * (float)(n / def.soul.max) - 1, r.y - 1, 2, r.height + 2), new Color(0.05f, 0.05f, 0.08f), false);
            }
            else if (def.battery != null) // Baymax's battery: green, then yellow, then red; flat, an empty red outline flashing
            {
                float k = Mathf.Clamp01((float)(f.battery / def.battery.max));
                Fill(r, new Color(0, 0, 0, 0.6f), false);
                if (k <= 0) Fill(new Rect(r.x, r.y, r.width, r.height), new Color(0.95f, 0.15f, 0.12f, 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 12)), false);
                else
                {
                    var c = k < 0.25f ? new Color(0.95f, 0.25f, 0.18f) : Color.Lerp(new Color(1f, 0.82f, 0.2f), new Color(0.3f, 0.95f, 0.4f), Mathf.InverseLerp(0.25f, 0.6f, k));
                    Fill(new Rect(r.x, r.y, r.width * k, r.height), c, false);
                }
            }
            else if (def.overshield != null) // Master Chief's shield gauge: gold as it fills; his Overshield up, a light blue bar running
            {                                // down with its time (flickering at the end); his two rockets beside it (dim: fired)
                var os = def.overshield;
                int shots = def.pistol?.shots ?? 0;
                var bar = shots > 0 ? new Rect(r.x, r.y, r.width - 9 * shots - 2, r.height) : r;
                Fill(bar, new Color(0, 0, 0, 0.6f), false);
                if (f.overshieldTimer > 0)
                {
                    float k = Mathf.Clamp01(f.overshieldTimer / (float)Mathf.Max(1, os.frames));
                    bool flick = f.overshieldTimer < 60 && (int)(Time.unscaledTime * 10) % 2 == 0;
                    var c = Color.Lerp(new Color(0.55f, 0.8f, 1f), Color.white, flick ? 0.8f : 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 8));
                    Fill(new Rect(bar.x, bar.y, bar.width * k, bar.height), c, false);
                }
                else Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01((float)(f.overshield / os.max)), bar.height), new Color(1f, 0.8f, 0.3f), false);
                for (int i = 0; i < shots; i++)
                    Fill(new Rect(r.xMax - 9 * (shots - i) + 2, r.y, 6, r.height), i < f.bullets ? new Color(0.88f, 0.86f, 0.8f) : new Color(0.3f, 0.3f, 0.34f, 0.8f), false);
            }
            else if (def.sneakers != null) // Jake's Super Sneakers: green, running down while they're on (flickering at the end);
            {                                // then grey, filling back up through the cooldown, bright when they're ready
                var sn = def.sneakers;
                Fill(r, new Color(0, 0, 0, 0.6f), false);
                if (f.sneakers > 0)
                {
                    float k = Mathf.Clamp01(f.sneakers / (float)Mathf.Max(1, sn.frames));
                    bool flick = f.sneakers < 60 && (int)(Time.unscaledTime * 10) % 2 == 0;
                    Fill(new Rect(r.x, r.y, r.width * k, r.height), flick ? Color.white : new Color(0.55f, 1f, 0.35f), false);
                }
                else
                {
                    float k = 1 - Mathf.Clamp01(f.sneakersCD / (float)Mathf.Max(1, sn.cooldown));
                    var c = f.sneakersCD > 0 ? new Color(0.4f, 0.45f, 0.4f) : Color.Lerp(new Color(0.55f, 1f, 0.35f), Color.white, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 5));
                    Fill(new Rect(r.x, r.y, r.width * k, r.height), c, false);
                }
            }
            else if (def.endo != null && def.endo.item == null) // Iron Man's armour: a segment a piece (helmet, gauntlets, chest, boots),
            {                                                    // red and gold while it holds, dark once it's broken; the next to go
                var en = def.endo;                               // flashes once he's within 10% of it
                int n = en.parts.Count;
                float sw = (r.width - (n - 1) * 3) / Mathf.Max(1, n);
                for (int i = 0; i < n; i++)
                {
                    var seg = new Rect(r.x + i * (sw + 3), r.y, sw, r.height);
                    bool broken = f.endoStage > i;
                    bool next = !broken && i == f.endoStage && i < en.stages.Count && f.percent >= en.stages[i] - 10;
                    var c = broken ? new Color(0.25f, 0.25f, 0.28f, 0.8f)
                        : next ? Color.Lerp(new Color(0.85f, 0.12f, 0.12f), Color.white, 0.3f + 0.3f * Mathf.Sin(Time.unscaledTime * 12))
                        : i % 2 == 0 ? new Color(0.78f, 0.12f, 0.14f) : new Color(0.9f, 0.7f, 0.25f);
                    Fill(seg, c, false);
                }
            }
            else if (def.pistol != null && def.pistol.shots > 1) // Master Chief: his rockets, a pip each at the end of the bar (dim: fired);
            {                                                      // before them his bubble shield's cooldown filling (gold: ready)
                int shots = def.pistol.shots;
                var bar = new Rect(r.x, r.y, r.width - 9 * shots - 2, r.height);
                int cd = def.Move("dspecial")?.cooldown ?? 0;
                Fill(bar, new Color(0, 0, 0, 0.6f), false);
                if (cd > 0)
                {
                    float k = 1 - Mathf.Clamp01(f.cooldown / (float)cd);
                    Fill(new Rect(bar.x, bar.y, bar.width * k, bar.height), f.cooldown > 0 ? new Color(0.45f, 0.5f, 0.6f) : new Color(1f, 0.8f, 0.3f), false);
                }
                for (int i = 0; i < shots; i++)
                    Fill(new Rect(r.xMax - 9 * (shots - i) + 2, r.y, 6, r.height), i < f.bullets ? new Color(0.88f, 0.86f, 0.8f) : new Color(0.3f, 0.3f, 0.34f, 0.8f), false);
            }
            else if (def.pistol != null) // Jack's flintlock: its one shot, a dot at the end of the bar (dim: fired, not reloaded yet)
                Circle(new Vector2(r.xMax - 4, r.y + r.height * 0.5f), 4, f.bullets > 0 ? new Color(0.85f, 0.85f, 0.9f) : new Color(0.3f, 0.3f, 0.34f, 0.8f));
            else if (def.high != null)
            {
                bool peak = f.peakTimer > 0 || f.crashPending;
                Fill(r, new Color(0, 0, 0, 0.6f), false);
                var c = peak ? Color.Lerp(new Color(0.62f, 1f, 0.29f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18)) : new Color(0.37f, 0.81f, 0.29f);
                Fill(new Rect(r.x, r.y, r.width * (peak ? 1 : (float)f.high / 100f), r.height), c, false);
            }
        }

        // Rick's shot wheel, drawn around him while he holds B: a round tile per shot type with a
        // symbol (quicker to read mid-fight than names), its charge bar underneath.
        void DrawShotWheel(SimWorld world, float w, float h)
        {
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var f in world.fighters)
            {
                var wm = f.state == FState.SPECIAL ? Actions.MoveOf(f) : null; // Rick's gun (neutral B), Buzz's belt (down B)
                if (wm == null || wm.wheelFrame < 0 || f.subState != 1) continue;
                var def = GameData.Character(f.charId);
                if (def.shots.Count == 0) continue;
                var sp = cam.WorldToScreenPoint(new Vector3((float)f.x, (float)(f.y + def.height * 0.55), 0));
                float s = UnityEngine.Screen.height / 720f;
                var c = new Vector2(sp.x / s, (UnityEngine.Screen.height - sp.y) / s);
                var dark = new Color(0.04f, 0.06f, 0.09f, 0.9f);
                for (int i = 0; i < def.shots.Count; i++)
                {
                    var shot = def.shots[i];
                    var off = shot.dir == "up" ? new Vector2(0, -82) : shot.dir == "down" ? new Vector2(0, 82) : shot.dir == "left" ? new Vector2(-104, 0) : new Vector2(104, 0);
                    bool sel = i == f.shot;
                    float a = f.ammo[i] < shot.cost ? 0.45f : 1f; // not enough charge: faded
                    var col = Mats.Hex(shot.color);
                    var p = c + off;
                    float r = sel ? 36 : 30;
                    Circle(p, r + 3, new Color(col.r, col.g, col.b, a));
                    Circle(p, r, sel ? new Color(col.r, col.g, col.b, a) : new Color(dark.r, dark.g, dark.b, dark.a * a));
                    var ink = sel ? new Color(0.05f, 0.06f, 0.09f, a) : new Color(Mathf.Lerp(col.r, 1, 0.35f), Mathf.Lerp(col.g, 1, 0.35f), Mathf.Lerp(col.b, 1, 0.35f), a);
                    ShotIcon(shot.id, p, r * 0.62f, ink, sel ? new Color(col.r, col.g, col.b, a) : dark);
                    var bar = new Rect(p.x - r, p.y + r + 6, r * 2, 4);
                    Fill(bar, new Color(0, 0, 0, 0.6f * a), false);
                    Fill(new Rect(bar.x, bar.y, bar.width * (float)f.ammo[i] / 100f, bar.height), new Color(col.r, col.g, col.b, a), false);
                }
            }
        }

        // A shot type's symbol, size = its radius: blast = starburst, freeze = snowflake,
        // rocket = a rocket, disintegrate = a skull. bg = the tile colour (for cut-outs).
        static void ShotIcon(string id, Vector2 c, float size, Color ink, Color bg)
        {
            Vector2 P(float x, float y) => c + new Vector2(x, y) * size;
            switch (id)
            {
                case "freeze":
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = k * Mathf.PI / 3 + Mathf.PI / 2;
                        var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        Line(c - d * size, c + d * size, ink, size * 0.16f);
                        foreach (int end in new[] { -1, 1 })
                        {
                            var b = c + d * size * 0.58f * end;
                            foreach (int side in new[] { -1, 1 })
                            {
                                float ta = ang + (end > 0 ? 0 : Mathf.PI) + side * 0.8f;
                                Line(b, b + new Vector2(Mathf.Cos(ta), Mathf.Sin(ta)) * size * 0.34f, ink, size * 0.12f);
                            }
                        }
                    }
                    break;
                case "rocket":
                    Circle(P(-0.78f, 0), size * 0.17f, new Color(1f, 0.6f, 0.15f, ink.a)); // flame
                    Line(P(-0.62f, 0), P(0.3f, 0), ink, size * 0.4f);                     // body
                    Line(P(0.25f, 0), P(0.62f, 0), ink, size * 0.26f);                    // nose
                    Line(P(0.55f, 0), P(0.85f, 0), ink, size * 0.12f);
                    Line(P(-0.4f, -0.16f), P(-0.68f, -0.5f), ink, size * 0.16f);           // fins
                    Line(P(-0.4f, 0.16f), P(-0.68f, 0.5f), ink, size * 0.16f);
                    Circle(P(0.02f, 0), size * 0.1f, bg);                                   // window
                    break;
                case "explosive": // a round bomb with a lit fuse
                    Circle(P(-0.1f, 0.15f), size * 0.62f, ink);
                    Line(P(0.25f, -0.3f), P(0.55f, -0.7f), ink, size * 0.14f);
                    Circle(P(0.6f, -0.78f), size * 0.18f, new Color(1f, 0.7f, 0.2f, ink.a));
                    Circle(P(-0.3f, -0.05f), size * 0.14f, bg); // shine
                    break;
                case "grapple": // a grappling hook on its rope
                    Line(P(0, -0.9f), P(0, 0.35f), ink, size * 0.14f);
                    Line(P(0, 0.35f), P(-0.5f, 0.05f), ink, size * 0.14f);
                    Line(P(0, 0.35f), P(0.5f, 0.05f), ink, size * 0.14f);
                    Line(P(-0.5f, 0.05f), P(-0.5f, -0.25f), ink, size * 0.14f);
                    Line(P(0.5f, 0.05f), P(0.5f, -0.25f), ink, size * 0.14f);
                    break;
                case "shield": // a shield bubble round a little figure
                    Circle(c, size * 0.95f, ink);
                    Circle(c, size * 0.75f, bg);
                    Circle(P(0, -0.25f), size * 0.18f, ink);
                    Line(P(0, -0.05f), P(0, 0.45f), ink, size * 0.2f);
                    break;
                case "disintegrate":
                    Circle(P(0, -0.15f), size * 0.62f, ink);                                // cranium
                    Fill(new Rect(c.x - size * 0.34f, c.y + size * 0.15f, size * 0.68f, size * 0.42f), ink, false); // jaw
                    Circle(P(-0.24f, -0.12f), size * 0.17f, bg);                            // eyes
                    Circle(P(0.24f, -0.12f), size * 0.17f, bg);
                    Circle(P(0, 0.16f), size * 0.07f, bg);                                  // nose
                    foreach (float tx in new[] { -0.12f, 0.12f })                           // teeth
                        Line(P(tx, 0.36f), P(tx, 0.57f), bg, size * 0.06f);
                    break;
                default: // the default blast: a starburst
                    Circle(c, size * 0.34f, ink);
                    for (int k = 0; k < 8; k++)
                    {
                        float ang = k * Mathf.PI / 4;
                        var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        Line(c + d * size * 0.48f, c + d * size * (k % 2 == 0 ? 1f : 0.78f), ink, size * 0.14f);
                    }
                    break;
            }
        }

        // --- Match HUD / pause / results ----------------------------------------------------------------
        GUIStyle subtitleStyle;
        // The stage's title card as a match opens: a slanted dark plate sweeping in at the top left with a magenta bar, the
        // stage type's emblem, its world's emblem and its name, holding ~2.5 s, sweeping
        // back out. Not in the VFX arena.
        SimWorld titleFor;
        float titleT; // how long it's been up (a long frame while the match loads doesn't use it up)
        GUIStyle stageTitleStyle;
        void DrawStageTitle(SimWorld world, float w, float h)
        {
            if (game.arena != null || world.stageId == null || GameData.Stage(world.stageId) is not Sim.StageDef st) return;
            bool bf = world.Stage.battlefieldForm;
            if (titleFor != world) { titleFor = world; titleT = 0; }
            else if (Event.current.type == EventType.Repaint) titleT += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = titleT;
            const float In = 0.4f, Hold = 2.6f, Out = 0.35f;
            if (t < 0 || t > In + Hold + Out || Event.current.type != EventType.Repaint) return;
            float k = t < In ? EaseOutBack(t / In) : t < In + Hold ? 1 : 1 - EaseOutCubic((t - In - Hold) / Out);
            stageTitleStyle ??= new GUIStyle(h2) { fontSize = 30, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
            string name = st.name.ToUpper();
            float tw = stageTitleStyle.CalcSize(new GUIContent(name)).x;
            float pw = Mathf.Min(w - 40, tw + 150), ph = 60;
            var r = new Rect(-pw + (pw + 28) * k, 70, pw, ph); // (below the network's tag)
            Plate(new Rect(r.x + 6, r.y + 6, r.width, r.height), new Color(0, 0, 0, 0.35f), Color.clear, 0);
            Plate(r, new Color(0.04f, 0.05f, 0.12f, 0.92f), Color.clear, 0);
            Plate(new Rect(r.x, r.yMax - 6, r.width, 6), Accent, Color.clear, 0);
            float x = r.x + 22;
            if (EmblemTex(GameLoop.StageKind(st.id, bf)) is Texture2D te) { GUI.DrawTexture(new Rect(x, r.y + 10, 40, 40), te, ScaleMode.ScaleToFit); x += 48; }
            if (SeriesEmblem(st.id) is Texture2D se) x += DrawEmblemAt(x, r.y + 12, 36, se, Color.white, Ink, 1.2f) + 10;
            LeanText(new Rect(x, r.y + 4, tw + 20, 50), name, stageTitleStyle, Color.white, 2);
        }

        void DrawMatch(float w, float h)
        {
            var world = game.world;
            if (world == null) return;
            int n = world.PlayerCount; // (a panel a player: an M&M's partner is on its leader's, after the players in the list)
            float cw = 282, gap = 24, total = n * cw + (n - 1) * gap, x0 = (w - total) / 2; // (room for the emblem and "199%")
            bool arena = game.arena != null; // (the VFX arena: its panels are left and bottom, so the damage cards go on top)
            if (arena) { var va = ViewArea(w, h); x0 = va.x + (va.width - total) / 2; }
            // a Circuit Breaker's cutscene has the whole screen: no HUD over it (GameUI.Breaker.cs)
            if (world.breakerBy >= 0 && world.breakerScene != null && world.breakerScene != "call")
            {
                DrawBreaker(world, w, h);
                if (game.paused) DrawPause(w, h);
                return;
            }
            if (arena)
                for (int i = 0; i < n; i++)
                    DrawFighterHud(new Rect(x0 + i * (cw + gap), 8, cw, 100), i, world.fighters[i]);
            else
            {
                DrawBroadcastHud(world); // the broadcast frames, the network logo, the clock, SUDDEN DEATH (GameUI.HubHud.cs)
            }
            DrawShotWheel(world, w, h);
            DrawBubbles(w, h);
            // a line an entrance has someone say with no recording of it (Beast Boy's "Thanks Mama."): a subtitle
            if (game.EntranceSubtitle is string sub)
            {
                subtitleStyle ??= new GUIStyle(h2) { fontSize = 30, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
                OutlinedText(new Rect(0, h - 190, w, 40), sub, subtitleStyle, Color.white, 2.5f);
            }

            DrawStageTitle(world, w, h);

            // Smash Ultimate style call-outs: 3-2-1 and FIGHT! (with a speed streak); GAME! on the select's red banner.
            if (world.phase == "countdown" && !game.InEntrance) // (the entrances come first)
            {
                double left = Mech.COUNTDOWN_FRAMES - world.phaseFrame;
                if (world.suddenDeath) DrawSuddenDeathTitle(w, h, world.phaseFrame); // (over a new 3-2-1)
                // the animated READY (GameUI.MatchIntro.cs), else the owner's READY call-out (callouts/ready.png) over the
                // whole countdown, else the 3-2-1
                if (!DrawReadyIntro(world.phaseFrame, (int)Mech.COUNTDOWN_FRAMES, w, h)
                    && !Callout("ready", w / 2, h * 0.42f, w * 0.62f, Mathf.Lerp(1.3f, 1f, Mathf.SmoothStep(0, 1, Mathf.Clamp01(world.phaseFrame / 8f)))))
                    Banner(left > 100 ? "3" : left > 50 ? "2" : "1", Color.white, new Color(0.72f, 0.78f, 0.9f), false, w, h, world.phaseFrame % 50);
            }
            else if (world.phase == "playing" && world.phaseFrame < 50 && !arena && DrawFightIntro(world.phaseFrame, w, h)) { } // (GameUI.MatchIntro.cs)
            else if (world.phase == "playing" && world.phaseFrame < 50 && !arena && Kit("callouts/go.png") != null)
                Callout("go", w / 2, h * 0.42f, w * 0.62f, Mathf.Lerp(1.4f, 1f, Mathf.SmoothStep(0, 1, Mathf.Clamp01(world.phaseFrame / 8f))),
                        Mathf.Clamp01((50 - world.phaseFrame) / 10f));
            else if (world.phase == "playing" && world.phaseFrame < 50 && !arena)
                Banner("FIGHT!", new Color(1f, 0.95f, 0.45f), new Color(1f, 0.45f, 0.08f), true, w, h, world.phaseFrame);
            else if (world.phase == "gameover" && !game.resultsShown)
                DrawGameBanner(w, h, world.phaseFrame / 60f, world.timeUp && !world.suddenDeath ? "TIME!" : "GAME!"); // (the fighter select's READY TO FIGHT! banner, GameUI.Ready.cs)

            if (game.showDebug)
            {
                var lines = new System.Text.StringBuilder($"frame {world.frame}  phase {world.phase}  projectiles {world.projectiles.Count}\n");
                foreach (var f in world.fighters)
                    lines.Append($"P{f.port + 1} {f.charId,-7} {f.state,-13} f{f.stateFrame,3} {f.move ?? "",-11} x{f.x,7:0.0} y{f.y,7:0.0} v({f.vx:0.00},{f.vy:0.00}) kb({f.kbx:0.00},{f.kby:0.00}) hs{f.hitstun} hl{f.hitlag} sh{f.shieldHP:0}{(f.grounded ? " G" : "")}\n");
                // each fighter's latest launch (LaunchDebug: its path is drawn in the world too)
                int rows = n;
                foreach (var f in world.fighters)
                    if (game.launchDebug?.Line(f.port) is string ln) { lines.Append(ln).Append('\n'); rows++; }
                if (game.combatDebug != null) { lines.Append(game.combatDebug.Lines(world)); rows += game.combatDebug.Rows(world); } // (View/CombatDebug.cs)
                // each fighter's latest clip change: from > to, fade length, the pose gap it bridged, the motion it carried on
                foreach (var f in world.fighters)
                    if (BrawlCircuit.View.FighterView.MotionLog[f.port % BrawlCircuit.View.FighterView.MotionLog.Length] is string ml) { lines.Append(ml).Append('\n'); rows++; }
                float dx = arena ? ArenaLeftW + 16 : 8, dy = arena ? 116 : 8; // (the arena: right of its panel, under the damage cards)
                GUI.Box(new Rect(dx, dy, 1180, 20 + 16 * rows), "", card);
                GUI.Label(new Rect(dx + 6, dy + 2, 1180, 20 + 16 * rows), lines.ToString(), mono);
            }

            if (game.motionLog && game.FrameLab && !game.paused) DrawMotionLog(world, h); // (GameUI.Training.cs)
            if (arena) DrawArena(w, h);
            else if (game.devMode && !game.paused)
            {
                var tag = new Rect(w - 316, 12, 300, 26);
                Fill(tag, new Color(Accent.r, Accent.g, Accent.b, 0.85f));
                GUI.Label(tag, "DEV MODE  ·  PAUSE FOR THE MENU" + (game.devSpeed < 1 ? "  ·  ×" + game.devSpeed : ""), hudTagStyle ?? chip);
            }
            else if (game.training && !game.paused && !game.resultsShown) DrawTrainingHud(world, w, h); // (GameUI.Training.cs)
            DrawKoCards(w, h);
            if (world.breakerBy >= 0) DrawBreaker(world, w, h); // a Circuit Breaker: the whole screen (GameUI.Breaker.cs)
            BreakerAfterglow(world, w, h);                      // ...and its white-out fading off the game after it
            if (!game.paused && !game.resultsShown && Event.current.type == EventType.Repaint) overlayWas = false;
            if (game.paused) DrawPause(w, h);
            if (game.resultsShown) DrawResults(world, w, h);
        }

        // Off-screen bubbles (like Smash's): a fighter out of the camera's view shows in a round bubble at the
        // nearest screen edge (kept above the damage cards), a live picture of them inside, ringed in their
        // colour, with an arrow pointing to where they are.
        static Material bubbleMat;
        static Texture2D arrowTex;
        const float BubbleR = 38;

        void DrawBubbles(float w, float h)
        {
            var bs = game.bubbles;
            if (bs == null || Event.current.type != EventType.Repaint) return;
            if (bubbleMat == null)
            {
                var sh = Shader.Find("BrawlCircuit/OffscreenBubble");
                if (sh == null) return;
                bubbleMat = new Material(sh);
            }
            arrowTex ??= ArrowTexture();
            float m = BubbleR + 16, bottom = h - 130;
            var view = ViewArea(w, h); // (the 3D view's part of the screen: the VFX arena's is between its panels)
            if (game.arena != null) bottom = view.yMax - m + BubbleR;
            for (int i = 0; i < bs.bubbles.Count; i++)
            {
                var b = bs.bubbles[i];
                if (!b.on) continue;
                var at = new Vector2(view.x + b.viewport.x * view.width, view.y + (1 - b.viewport.y) * view.height); // where they really are (off screen)
                var c = new Vector2(Mathf.Clamp(at.x, view.x + m, view.xMax - m), Mathf.Clamp(at.y, view.y + m, bottom - BubbleR));
                var dir = at - c;
                if (dir.sqrMagnitude < 1) dir = Vector2.up;
                dir.Normalize();
                var col = PortColor(i);
                // the arrow, just outside the ring, pointing their way
                var tip = c + dir * (BubbleR + 9);
                var saved = GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90, tip);
                var old = GUI.color;
                GUI.color = col;
                GUI.DrawTexture(new Rect(tip.x - 11, tip.y - 9, 22, 18), arrowTex);
                GUI.color = old;
                GUI.matrix = saved;
                // a soft shadow, then the picture in its ring
                Circle(c + new Vector2(2, 3), BubbleR + 1, new Color(0, 0, 0, 0.35f));
                bubbleMat.SetColor("_Ring", col);
                Graphics.DrawTexture(new Rect(c.x - BubbleR, c.y - BubbleR, BubbleR * 2, BubbleR * 2), b.tex, bubbleMat);
            }
        }

        // A white arrowhead pointing up (tinted by GUI.color).
        static Texture2D ArrowTexture()
        {
            const int W = 32, H = 26;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // texture rows go up from the bottom: widest at the bottom row, the point at the top
                    float hw = (W / 2f) * (1 - (float)y / (H - 1));
                    float d = Mathf.Abs(x + 0.5f - W / 2f) - hw;
                    float a = Mathf.Clamp01(0.5f - d);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            return t;
        }

        // Pause: a dimmed screen, a panel of three big buttons (a controller moves between them and presses A;
        // shortcuts still work) and the sound levels.
        bool overlayWas; // pause / results were up last draw

        // Pause and results open with the focus frame showing on their first button (for a controller).
        void OverlayOpened()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!overlayWas) navShown = true;
            overlayWas = true;
        }

        void DrawPause(float w, float h)
        {
            if (game.devMode && !pauseSongs) { DrawDevMenu(w, h); return; }
            if (game.training && !pauseSongs) { DrawTrainingMenu(w, h); return; } // (GameUI.Training.cs)
            OverlayOpened();
            Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.05f, 0.55f), false);
            float extra = 0;
            var r = new Rect(w / 2 - 270, 120, 540, 456 + extra);
            // the owner's pause panel (ui/kit/pause: a nine-slice panel, its header plate across the top), else the box
            var pausePanel = Kit("pause/panel.png");
            if (pausePanel != null) Slice9(r, pausePanel, 48, 28);
            else GUI.Box(r, GUIContent.none, box);
            if (pauseSongs)
            {
                DrawPauseSongs(r);
                Hints(r.yMax + 14, w / 2, ("A", "Play / switch"), ("D-PAD", "Move"), ("B", "Back"));
                return;
            }
            var pauseHead = Kit("pause/header.png");
            if (pauseHead != null)
            {
                var hr = new Rect(r.x, r.y - 22, r.width, r.width * 140f / 900f);
                GUI.DrawTexture(hr, pauseHead);
                var pausedWord = Kit("callouts/paused.png"); // (the UI motion pack's lettering; else the font's)
                if (pausedWord != null)
                {
                    float ph = hr.height * 0.95f, pw = Mathf.Min(hr.width * 0.62f, ph * pausedWord.width / pausedWord.height);
                    ph = pw * pausedWord.height / pausedWord.width;
                    GUI.DrawTexture(new Rect(hr.center.x - pw / 2, hr.center.y - ph / 2, pw, ph), pausedWord);
                }
                else HText(hr, "PAUSED", 46, Color.white, TextAnchor.MiddleCenter, false);
            }
            else Title(new Vector2(r.x + 28, r.y + 14), "PAUSED");
            float by = r.y + 96, bw = r.width - 56;
            var resume = new Rect(r.x + 28, by, bw, 52);
            NavDefault(resume);
            if (NavButton(resume, "RESUME", buttonOn)) game.paused = false;
            if (NavButton(new Rect(r.x + 28, by + 62, bw, 46), "RESTART", button)) game.StartMatch();
            if (NavButton(new Rect(r.x + 28, by + 118, bw, 46), "QUIT TO CHARACTER SELECT", button)) game.QuitToMenu();
            DrawPauseSound(new Rect(r.x + 28, by + 186 + extra, bw, 146));
            Hints(r.yMax + 14, w / 2, ("A", "Select"), ("D-PAD", "Move"), ("START", "Resume"), ("X/Y", "Restart"), ("B", "Quit"));
        }
    }
}
