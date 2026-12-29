// =============================================================================
// GameUI.PausePages.cs - the pause menu's MOVES and CONTROLS, over the frozen match on the menus' 1920 x 1080 canvas.
//   MOVES      every fighter in the match, one at a time: specials, supers and what each attack is called
//              (data/movelist.json), beside the buttons of whoever plays them
//   CONTROLS   every person's buttons, by their own map, and what they do together
// The shoulders, the stick or a click change whose; back returns to the pause menu.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        enum PausePage { None, Moves, Controls }
        PausePage pausePage;
        int pauseWho;       // whose page, among PauseWho()
        float pauseWhoAt;   // when it last changed
        public bool PausePageOpen => pausePage != PausePage.None;

        void OpenPausePage(PausePage page)
        {
            pausePage = page;
            pauseWho = 0;
            pauseWhoAt = Time.unscaledTime;
            // it opens on whoever asked for it
            var who = PauseWho();
            var d = UsePadGlyphs ? HintPad() : null;
            for (int i = 0; i < who.Count; i++)
            {
                string c = ControlOf(who[i]);
                if (d != null ? PadOf(c) == d : c.StartsWith("kb")) { pauseWho = i; break; }
            }
        }

        // Back to the pause menu (true if a page was open).
        public bool ClosePausePage()
        {
            if (!PausePageOpen) return false;
            pausePage = PausePage.None;
            navFocus = null;
            return true;
        }

        // From GameLoop.Update while a page is up.
        public void PausePageTick()
        {
            var (dir, _, back) = MenuInputAll();
            var kb = Keyboard.current;
            int step = dir.x;
            foreach (var d in Controllers.Pads())
            {
                var mi = Controllers.PollMenu(d);
                if (mi.stagePrev) step = -1;
                if (mi.stageNext) step = 1;
            }
            if (kb != null && kb.qKey.wasPressedThisFrame) step = -1;
            if (kb != null && kb.eKey.wasPressedThisFrame) step = 1;
            if (step != 0) PauseStep(step);
            if (back && ClosePausePage()) HubSfx("menu_back", 0.6f);
        }

        void PauseStep(int by)
        {
            int n = PauseWho().Count;
            if (n < 2) return;
            pauseWho = ((pauseWho + by) % n + n) % n;
            pauseWhoAt = Time.unscaledTime;
            HubSfx("menu_move", 0.55f);
        }

        string ControlOf(Fighter f) => f.player >= 0 && f.player < game.players.Count ? game.players[f.player].control : "cpu"; // ("net": someone at another machine)

        // MOVES: everyone fighting. CONTROLS: the people (nobody: the first fighter, on the keyboard's or the first pad's buttons).
        List<Fighter> PauseWho()
        {
            var l = new List<Fighter>();
            if (game.world == null) return l;
            foreach (var f in game.world.fighters)
                if (!f.duoSecond && (pausePage == PausePage.Moves || ControlOf(f) != "cpu" && ControlOf(f) != "net")) l.Add(f);
            if (l.Count == 0 && game.world.fighters.Count > 0) l.Add(game.world.fighters[0]);
            return l;
        }

        // ---------------------------------------------------------------- whose buttons

        // A set of buttons to name: a controller (`pad`), else a keyboard layout.
        struct Buttons { public InputDevice pad; public Controllers.KeyLayout keys; }

        // Theirs; for a computer (or a pair of Joy-Cons), whatever was used last.
        Buttons ButtonsOf(string control)
        {
            var d = PadOf(control);
            if (d != null && d.added) return new Buttons { pad = d };
            if (control != null && control.StartsWith("kb")) return new Buttons { keys = control.StartsWith("kbB") ? Controllers.LayoutB : Controllers.LayoutA };
            return UsePadGlyphs ? new Buttons { pad = HintPad() } : new Buttons { keys = Controllers.LayoutA };
        }

        KeyArt ActionKey(Buttons b, ActionId a, int which = 0)
        {
            if (b.pad != null) return PadKey(b.pad, Controllers.PathOf(b.pad, a, which));
            var k = a switch
            {
                ActionId.Attack => b.keys.attack, ActionId.Special => b.keys.special, ActionId.Jump => b.keys.jump, ActionId.Shield => b.keys.shield,
                ActionId.Grab => b.keys.grab, _ => new[] { Key.Escape },
            };
            return new KeyArt { text = KeyName(k[Mathf.Min(which, k.Length - 1)]) };
        }

        // The best filled super's button(s): the trigger and the button marked A, or the keyboard's key (Btn.Super, Btn.Amp).
        void SuperKeys(Buttons b, List<object> into)
        {
            if (b.pad == null) { into.Add(new KeyArt { text = KeyName(b.keys.amp[0]) }); return; }
            string fam = FamilyOf(b.pad);
            into.Add(new KeyArt { tex = Glyph("rt", fam), text = Marking("rt", fam) });
            into.Add("+");
            into.Add(new KeyArt { tex = Glyph("a", fam), text = Marking("a", fam) });
        }

        // The two buttons her ghost attacks with.
        object[] GhostKeys(Buttons b)
        {
            if (b.pad == null) return new object[] { new KeyArt { text = KeyName(b.keys.ghostQuick[0]) }, new KeyArt { text = KeyName(b.keys.ghostStrong[0]) } };
            var (x, y) = Controllers.GhostButtons(b.pad);
            return new object[] { PadKey(b.pad, x), PadKey(b.pad, y) };
        }

        KeyArt DirKey(Buttons b, char dir)
        {
            if (b.pad != null) return new KeyArt { text = "dir" + dir };
            var k = dir switch { 'u' => b.keys.up, 'd' => b.keys.down, 'b' => b.keys.left, _ => b.keys.right };
            return new KeyArt { text = KeyName(k[0]) };
        }

        // Buttons in a row from x: KeyArt, or a string for the word between them. Returns where they end.
        float DrawKeys(float x, float midY, float h, List<object> keys)
        {
            foreach (var o in keys)
            {
                if (o is string s)
                {
                    float w = TextWidth(s, Mathf.RoundToInt(h * 0.6f));
                    HText(new Rect(x, midY - h / 2, w + 4, h), s, Mathf.RoundToInt(h * 0.6f), HSilver, TextAnchor.MiddleLeft, false);
                    x += w + 8;
                    continue;
                }
                var k = (KeyArt)o;
                if (k.tex == null && k.text != null && k.text.StartsWith("dir")) { DrawDir(new Rect(x, midY - h / 2, h, h), k.text[3]); x += h + 6; continue; }
                float kw = KeyWidth(k, h);
                DrawKey(new Rect(x, midY - h / 2, kw, h), k);
                x += kw + 6;
            }
            return x;
        }

        // The stick pushed one way: an arrow on a disc.
        void DrawDir(Rect r, char dir)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Tex(Color.white), ScaleMode.StretchToFill, true, 0, Hex("#24466F"), 0, r.height / 2);
            var m = GUI.matrix;
            // (turned inside the canvas's own matrix: RotateAroundPivot takes its pivot on the screen)
            var c = new Vector3(r.center.x, r.center.y, 0);
            GUI.matrix = m * Matrix4x4.Translate(c) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, dir switch { 'u' => -90, 'd' => 90, 'b' => 180, _ => 0 })) * Matrix4x4.Translate(-c);
            HTex(Inset(r, 0.2f, 0.2f), KitIcon("arrow-right", true), Color.white, ScaleMode.ScaleToFit);
            GUI.matrix = m;
        }

        // ---------------------------------------------------------------- the move list

        class MoveText { public string input, name, note; }
        class MoveSheet { public List<MoveText> specials = new List<MoveText>(); public List<string> supers = new List<string>(); public Dictionary<string, string> names = new Dictionary<string, string>(); }
        Dictionary<string, MoveSheet> moveSheets;

        MoveSheet SheetOf(string id)
        {
            if (moveSheets == null)
            {
                moveSheets = new Dictionary<string, MoveSheet>();
                try
                {
                    var j = Json.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "data", "movelist.json")));
                    var order = Json.Arr(j, "attacks");
                    foreach (var o in Json.Arr(j, "fighters"))
                    {
                        var f = (Dictionary<string, object>)o;
                        var sh = new MoveSheet();
                        foreach (var s in Json.Arr(f, "specials"))
                        {
                            var d = (Dictionary<string, object>)s;
                            sh.specials.Add(new MoveText { input = Json.Str(d, "input"), name = Json.Str(d, "name"), note = Json.Str(d, "note") });
                        }
                        foreach (var s in Json.Arr(f, "supers")) sh.supers.Add((string)s);
                        var names = Json.Arr(f, "names");
                        for (int i = 0; i < order.Count && i < names.Count; i++) sh.names[(string)order[i]] = (string)names[i];
                        moveSheets[Json.Str(f, "id")] = sh;
                    }
                }
                catch (Exception e) { Debug.LogWarning("[BrawlCircuit] movelist.json: " + e.Message + " (the pause menu's MOVES page is empty)"); }
            }
            return moveSheets.TryGetValue(id, out var sheet) ? sheet : null;
        }

        // ---------------------------------------------------------------- drawing

        void DrawPausePage()
        {
            var m0 = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            HTex(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), Tex(Color.white), new Color(0.01f, 0.03f, 0.08f, 0.88f));
            HubCanvas();
            if (Event.current.type == EventType.Repaint) TrackInputDevice();
            var who = PauseWho();
            if (who.Count == 0) { GUI.matrix = m0; return; }
            pauseWho = Mathf.Clamp(pauseWho, 0, who.Count - 1);
            PauseTabs(who);
            var f = who[pauseWho];
            float inn = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - pauseWhoAt) / 0.18f));
            var c0 = GUI.color;
            var m1 = GUI.matrix;
            GUI.color = new Color(c0.r, c0.g, c0.b, c0.a * inn);
            GUI.matrix = m1 * Matrix4x4.Translate(new Vector3(36 * (1 - inn), 0, 0));
            if (pausePage == PausePage.Moves) DrawMoves(f); else DrawButtons(f);
            GUI.matrix = m1;
            GUI.color = c0;
            // the way back, and the other fighters
            var back = new Rect(70, 992, 230, 58);
            bool over = back.Contains(Event.current.mousePosition);
            Slant(back, CardLean, over ? LAmber : Hex("#10294A"));
            DrawKey(new Rect(back.x + 26, back.center.y - 21, UsePadGlyphs ? 42 : 66, 42), UsePadGlyphs ? RoleKey("b") : new KeyArt { text = "ESC" });
            HText(new Rect(back.x + (UsePadGlyphs ? 84 : 106), back.y, 130, back.height), "BACK", 38, over ? TileInk : Color.white, TextAnchor.MiddleLeft, !over);
            if (GUI.Button(back, GUIContent.none, GUIStyle.none) && ClosePausePage()) HubSfx("menu_back", 0.6f);
            GUI.matrix = m0;
        }

        // Everyone the page can show, along the top.
        void PauseTabs(List<Fighter> who)
        {
            const float w = 380, h = 84, gap = 14;
            float x = 960 - (who.Count * w + (who.Count - 1) * gap) / 2;
            if (who.Count > 1)
            {
                var l = UsePadGlyphs ? RoleKey("lb") : new KeyArt { text = "Q" };
                var r = UsePadGlyphs ? RoleKey("rb") : new KeyArt { text = "E" };
                DrawKey(new Rect(x - 78, 62, 52, 52), l);
                DrawKey(new Rect(x + who.Count * (w + gap) + 12, 62, 52, 52), r);
            }
            for (int i = 0; i < who.Count; i++)
            {
                var f = who[i];
                var r = new Rect(x + i * (w + gap), 46, w, h);
                bool on = i == pauseWho, over = r.Contains(Event.current.mousePosition);
                var pc = PortColor(f.player);
                Slant(Grow(r, on ? 4 : 2), CardLean, on ? Color.white : A(pc, over ? 1 : 0.7f));
                Slant(r, CardLean, on ? LAmber : Hex("#081A33"));
                string id = f.baseChar ?? f.charId;
                Slant(new Rect(r.x + 4, r.y, 12, r.height), CardLean, pc);
                HTex(new Rect(r.x + 26, r.y + 4, h - 8, h - 8), HubPortrait(id), Color.white, ScaleMode.ScaleToFit);
                bool cpu = ControlOf(f) == "cpu";
                HText(new Rect(r.x + 114, r.y + 6, 60, r.height - 12), cpu ? "CPU" : "P" + (f.player + 1), 30, on ? TileInk : LWhite, TextAnchor.MiddleLeft, false);
                FitText(new Rect(r.x + 172, r.y + 6, w - 200, r.height - 12), GameData.Character(id).name.ToUpper(), 42, on ? TileInk : Color.white, TextAnchor.MiddleLeft, !on);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !on) { pauseWho = i; pauseWhoAt = Time.unscaledTime; HubSfx("menu_move", 0.55f); }
            }
        }

        void DrawMoves(Fighter f)
        {
            string id = f.baseChar ?? f.charId;
            var sheet = SheetOf(id);
            var def = GameData.Character(id);
            var b = ButtonsOf(ControlOf(f));
            if (sheet == null) { HText(new Rect(0, 480, 1920, 80), "NO MOVE LIST", 60, HSilver); return; }

            // specials, then supers with the bars each takes
            const float left = 70, lw = 860, rh = 92;
            float y = 172;
            var keys = new List<object>();
            void Big(string name, string note, int bars)
            {
                var r = new Rect(left, y, lw, rh - 8);
                Slant(r, 0.1f, A(bars > 0 ? Hex("#2A1E05") : Hex("#0C2242"), 0.96f));
                Slant(new Rect(r.x, r.y, 10, r.height), 0.1f, bars > 0 ? LAmber : LCyan);
                DrawKeys(r.x + 34, r.center.y, 50, keys);
                float tx = r.x + (b.pad == null && bars == 0 ? 210 : 190);
                FitText(new Rect(tx, r.y + 4, r.xMax - tx - 130, 46), name, 42, Color.white, TextAnchor.MiddleLeft);
                HBody(new Rect(tx, r.y + 48, r.xMax - tx - 20, 32), note, 25, HSilver, TextAnchor.MiddleLeft);
                for (int i = 0; i < bars; i++) Slant(new Rect(r.xMax - 40 - (bars - i) * 28, r.y + 16, 22, 20), 0.3f, LAmber);
                y += rh;
            }
            foreach (var s in sheet.specials)
            {
                keys.Clear();
                if (s.input == "g") keys.AddRange(GhostKeys(b)); // (Kurenai's ghost)
                else
                {
                    if (s.input != "n") keys.Add(DirKey(b, s.input[0]));
                    keys.Add(ActionKey(b, ActionId.Special));
                }
                Big(s.name, s.note, 0);
            }
            if (game.world.surge && def.supers?.names != null)
                for (int i = 0; i < 3 && i < sheet.supers.Count; i++)
                {
                    if (def.supers.names[i] == "") continue; // (none for this many bars: Cairn)
                    keys.Clear();
                    SuperKeys(b, keys);
                    Big(def.supers.names[i], sheet.supers[i], i + 1);
                }

            // the attacks: where, the buttons, what it is
            const float right = 980, rw = 870, sh = 47;
            y = 172;
            var attack = ActionKey(b, ActionId.Attack);
            void Row(string tag, string move, params object[] k)
            {
                if (!sheet.names.TryGetValue(move, out string name)) return;
                var r = new Rect(right, y, rw, sh - 5);
                Slant(r, 0.1f, A(Hex("#0C2242"), 0.96f));
                HBody(new Rect(r.x + 26, r.y, 110, r.height), tag, 25, LCyan, TextAnchor.MiddleLeft);
                keys.Clear();
                keys.AddRange(k);
                DrawKeys(r.x + 142, r.center.y, 36, keys);
                FitText(new Rect(r.x + 330, r.y, rw - 350, r.height), name, 32, Color.white, TextAnchor.MiddleLeft);
                y += sh;
            }
            Row("GROUND", "jab", attack);
            Row("RUNNING", "dash", attack);
            Row("GROUND", "ftilt", DirKey(b, 's'), attack);
            Row("GROUND", "utilt", DirKey(b, 'u'), attack);
            Row("GROUND", "dtilt", DirKey(b, 'd'), attack);
            object[] Smash(char d) => b.pad != null && !string.IsNullOrEmpty(Controllers.MapFor(b.pad).cstick) ? new object[] { new KeyArt { tex = Glyph("rs", FamilyOf(b.pad)), text = "R STICK" }, DirKey(b, d) }
                : b.keys != null && b.keys.cRight.Length > 0 ? new object[] { new KeyArt { text = KeyName(d == 'u' ? b.keys.cUp[0] : d == 'd' ? b.keys.cDown[0] : b.keys.cRight[0]) } }
                : new object[] { "FLICK", DirKey(b, d), attack };
            Row("SMASH", "fsmash", Smash('s'));
            Row("SMASH", "usmash", Smash('u'));
            Row("SMASH", "dsmash", Smash('d'));
            Row("AIR", "nair", attack);
            Row("AIR", "fair", DirKey(b, 's'), attack);
            Row("AIR", "bair", DirKey(b, 'b'), attack);
            Row("AIR", "uair", DirKey(b, 'u'), attack);
            Row("AIR", "dair", DirKey(b, 'd'), attack);
            var grab = ActionKey(b, ActionId.Grab);
            Row("THROW", "fthrow", grab, DirKey(b, 's'));
            Row("THROW", "bthrow", grab, DirKey(b, 'b'));
            Row("THROW", "uthrow", grab, DirKey(b, 'u'));
            Row("THROW", "dthrow", grab, DirKey(b, 'd'));
        }

        void DrawButtons(Fighter f)
        {
            var b = ButtonsOf(ControlOf(f));
            const float rh = 78;
            float y = 180, x = 70, w = 760;
            var keys = new List<object>();
            void Row(string what, params object[] k)
            {
                var r = new Rect(x, y, w, rh - 10);
                Slant(r, 0.1f, A(Hex("#0C2242"), 0.96f));
                Slant(new Rect(r.x, r.y, 10, r.height), 0.1f, LCyan);
                keys.Clear();
                keys.AddRange(k);
                HText(new Rect(r.x + 36, r.y, 420, r.height), what, 40, Color.white, TextAnchor.MiddleLeft);
                DrawKeys(r.x + (x < 500 ? 330 : 470), r.center.y, 50, keys);
                y += rh;
            }
            KeyArt K(ActionId a, int n = 0) => ActionKey(b, a, n);
            // both buttons an action is on, or the one
            object[] Both(ActionId a) => K(a, 1).text == K(a).text ? new object[] { K(a) } : new object[] { K(a), K(a, 1) };
            bool pad = b.pad != null;
            string fam = pad ? FamilyOf(b.pad) : null;
            KeyArt Raw(string id, string text) => new KeyArt { tex = Glyph(id, fam), text = text };
            if (pad) Row("MOVE", Raw("ls", "L STICK"));
            else Row("MOVE", new KeyArt { text = KeyName(b.keys.up[0]) }, new KeyArt { text = KeyName(b.keys.left[0]) }, new KeyArt { text = KeyName(b.keys.down[0]) }, new KeyArt { text = KeyName(b.keys.right[0]) });
            Row("JUMP", Both(ActionId.Jump));
            Row("ATTACK", K(ActionId.Attack));
            Row("SPECIAL", K(ActionId.Special));
            Row("SHIELD", Both(ActionId.Shield));
            Row("GRAB", Both(ActionId.Grab));
            bool cstick = pad ? !string.IsNullOrEmpty(Controllers.MapFor(b.pad).cstick) : b.keys.cRight.Length > 0;
            if (pad && cstick) Row("SMASH ATTACK", Raw("rs", "R STICK"));
            else if (cstick) Row("SMASH ATTACK", new KeyArt { text = KeyName(b.keys.cUp[0]) }, new KeyArt { text = KeyName(b.keys.cLeft[0]) }, new KeyArt { text = KeyName(b.keys.cDown[0]) }, new KeyArt { text = KeyName(b.keys.cRight[0]) });
            if (pad) Row("TAUNT", Raw("dpad-up", "D-PAD"));
            else if (b.keys.taunt.Length > 0) Row("TAUNT", System.Array.ConvertAll(b.keys.taunt, k => (object)new KeyArt { text = KeyName(k) }));
            if (!pad) Row("WALK", "HOLD", new KeyArt { text = KeyName(b.keys.walk[0]) });
            Row("PAUSE", pad ? PadKey(b.pad, Controllers.PathOf(b.pad, ActionId.Pause)) : new KeyArt { text = "ESC" });

            x = 890; w = 960; y = 180;
            var shield = K(ActionId.Shield);
            Row("DODGE ROLL", shield, "+", DirKey(b, 'b'), DirKey(b, 's'));
            Row("DODGE ON THE SPOT", shield, "+", DirKey(b, 'd'));
            Row("AIR DODGE", shield, "IN THE AIR");
            Row("SMALL JUMP", "TAP", K(ActionId.Jump));
            Row("FALL FASTER", DirKey(b, 'd'), "IN THE AIR");
            Row("DROP THROUGH", DirKey(b, 'd'), "ON A PLATFORM");
            Row("CHARGE A SMASH", "HOLD", K(ActionId.Attack));
            if (game.world.surge)
            {
                var s = new List<object>();
                SuperKeys(b, s);
                Row("SUPER", s.ToArray());
                if (pad) Row("BREAK A COMBO", K(ActionId.Grab), "+", K(ActionId.Grab, 1), "FULL METER");
                else Row("BREAK A COMBO", new KeyArt { text = KeyName(b.keys.amp[0]) }, "FULL METER");
            }
        }
    }
}
