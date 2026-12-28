// =============================================================================
// GameUI.Nav.cs - one controller drives every menu.
//
//   * NavButton: a button the controller can reach. Each repaint registers where
//     it is; the stick / d-pad (or the arrow keys) moves a focus frame to the
//     nearest button in that direction and A / Enter presses it. The mouse still
//     clicks as before (moving it hides the focus frame until a pad is used).
//     Used by the pause and results screens and the Controls screen.
//   * Fighter select: the d-pad snaps a player's hand straight onto the next
//     fighter or button in that direction (the stick still glides it freely).
//   * KO call-outs: a card at the edge a fighter flew out of ("P2  K.O.").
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
        readonly List<Rect> navNow = new List<Rect>();  // buttons registered in this repaint
        readonly List<Rect> navLast = new List<Rect>(); // ...in the last complete one (what input moves between)
        Rect? navFocus;     // the focused button
        Rect? navPress;     // a controller press waiting for its button's next draw
        bool navShown = true; // the focus frame is showing (a controller / the keys were used last; a mouse move hides it)
        Vector2 navMouse;

        static bool SameRect(Rect a, Rect b) => Mathf.Abs(a.x - b.x) < 0.5f && Mathf.Abs(a.y - b.y) < 0.5f && Mathf.Abs(a.width - b.width) < 0.5f;

        // Start / end of each Draw: the finished repaint's buttons become the ones input moves between.
        void NavBeginDraw()
        {
            var e = Event.current;
            if (e.type != EventType.Repaint) return;
            navLast.Clear();
            navLast.AddRange(navNow);
            navNow.Clear();
            if ((e.mousePosition - navMouse).sqrMagnitude > 4) { navShown = false; navMouse = e.mousePosition; }
        }

        // The pointer in a match (pause, results): shown once the mouse moves, hidden by any key or controller button.
        bool pointerMoved;
        Vector2 pointerLast;
        bool PointerMoved()
        {
            var m = Mouse.current;
            if (m != null)
            {
                var p = m.position.ReadValue();
                if ((p - pointerLast).sqrMagnitude > 16) { pointerMoved = pointerLast != Vector2.zero; pointerLast = p; }
            }
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) pointerMoved = false;
            foreach (var g in Gamepad.all)
                if (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame
                    || g.leftStick.ReadValue().sqrMagnitude > 0.25f || g.dpad.ReadValue().sqrMagnitude > 0.25f) pointerMoved = false;
            return pointerMoved;
        }

        void NavEndDraw()
        {
            // always something focused once buttons are up (a controller-first menu): the top-left one to start
            if (Event.current.type == EventType.Repaint && navShown && !navFocus.HasValue && navNow.Count > 0)
            {
                var first = navNow[0];
                foreach (var r in navNow)
                    if (r.y < first.y - 4 || (Mathf.Abs(r.y - first.y) <= 4 && r.x < first.x)) first = r;
                navFocus = first;
            }
            if (Event.current.type == EventType.Repaint) navPress = null; // its button wasn't drawn: drop it
        }

        // Menu sounds (StreamingAssets/sounds/ui): the select blip for every button pressed.
        void UiClick() => game.PlayUi("ui/menu_select", 0.5f);

        // A button a controller can focus and press. Returns true when clicked or pressed with A.
        bool NavButton(Rect r, string text, GUIStyle st)
        {
            if (Event.current.type == EventType.Repaint && GUI.enabled) navNow.Add(r);
            bool focused = navShown && navFocus.HasValue && SameRect(navFocus.Value, r) && GUI.enabled;
            if (focused)
            {
                if (!hoverStyles.TryGetValue(st, out var hs)) hoverStyles[st] = hs = new GUIStyle(st) { normal = st.hover };
                st = hs;
            }
            // lit (pointed at or the controller's): it pops up a little and glows (a soft bloom and a bright edge), eased
            // in and out; a text button only (a tile drawn by its caller, with an empty label, lights itself)
            bool lit = GUI.enabled && (focused || r.Contains(Event.current.mousePosition));
            float he = string.IsNullOrEmpty(text) ? 0 : SelEase(SelHover("nav" + text + "@" + Mathf.Round(r.x / 40) + "," + Mathf.Round(r.y / 40), lit));
            var m0 = GUI.matrix;
            if (he > 0.001f)
            {
                if (Event.current.type == EventType.Repaint)
                {
                    float pulse = SelCalm ? 1 : 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 6);
                    Glow(r.center, Mathf.Max(r.width * 0.62f, r.height * 1.4f), new Color(Neon.r, Neon.g, Neon.b, 0.35f * he * pulse));
                }
                if (!SelCalm) GUIUtility.ScaleAroundPivot(Vector2.one * (1 + 0.06f * he), r.center);
            }
            bool clicked = GUI.Button(r, text, st);
            if (he > 0.001f && Event.current.type == EventType.Repaint)
            {
                Fill(r, new Color(1, 1, 1, 0.1f * he), false);
                Frame(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(Neon.r, Neon.g, Neon.b, 0.9f * he), 2);
            }
            GUI.matrix = m0;
            if (focused) FocusFrame(FocusShown(r)); // (the frame glides from the last button to this one, like the menu's pointer)
            if (navPress.HasValue && SameRect(navPress.Value, r) && GUI.enabled)
            {
                navPress = null;
                clicked = true;
            }
            if (clicked) { navFocus = r; UiClick(); }
            return clicked;
        }

        // Where the controller's frame is drawn: easing from where it was to the focused button (snapping when it's far, stale,
        // or with reduced motion).
        Rect focusShown; int focusShownFrame = -9;
        Rect FocusShown(Rect target)
        {
            if (Event.current.type != EventType.Repaint) return focusShownFrame < 0 ? target : focusShown;
            if (focusShownFrame == Time.frameCount) return focusShown;
            bool snap = Time.frameCount - focusShownFrame > 2 || game.reducedMotion
                        || (focusShown.center - target.center).sqrMagnitude > 900 * 900;
            focusShownFrame = Time.frameCount;
            if (snap) focusShown = target;
            else
            {
                float k = 1 - Mathf.Exp(-Mathf.Min(Time.unscaledDeltaTime, 0.1f) / 0.04f);
                focusShown = new Rect(Mathf.Lerp(focusShown.x, target.x, k), Mathf.Lerp(focusShown.y, target.y, k),
                                      Mathf.Lerp(focusShown.width, target.width, k), Mathf.Lerp(focusShown.height, target.height, k));
            }
            return focusShown;
        }

        // The controller's cursor: a thick yellow cut-cornered frame that pulses.
        static void FocusFrame(Rect r)
        {
            float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6);
            Frame(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(Sun.r, Sun.g, Sun.b, 0.75f + 0.25f * p), 3);
        }

        // Every controller (and the keyboard): a direction step (with repeat), A / Enter, B / Esc.
        (Vector2Int dir, bool confirm, bool back) MenuInputAll()
        {
            var kb = Keyboard.current;
            bool confirm = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
            bool back = kb != null && kb.escapeKey.wasPressedThisFrame;
            foreach (var d in Controllers.Pads())
            {
                var mi = Controllers.PollMenu(d);
                confirm |= mi.confirm;
                back |= mi.back;
            }
            return (MenuNav(), confirm, back);
        }

        // Moves the focus / presses the focused button. Call once a frame (Update) on a nav screen.
        void NavTick(Vector2Int dir, bool confirm)
        {
            if (navLast.Count == 0) return;
            if (dir == Vector2Int.zero && !confirm) return;
            bool known = navFocus.HasValue && navLast.Exists(r => SameRect(r, navFocus.Value));
            if (!known || !navShown)
            {
                // first use: show the cursor where it is (or on the first button) without moving it yet
                if (!known) navFocus = FirstNav();
                navShown = true;
                if (confirm && known) navPress = navFocus;
                return;
            }
            navShown = true;
            if (dir != Vector2Int.zero)
            {
                var from = navFocus.Value.center;
                var d = new Vector2(dir.x, -dir.y); // GUI y runs down
                Rect? best = null;
                float bestScore = float.MaxValue;
                foreach (var r in navLast)
                {
                    var v = r.center - from;
                    float along = Vector2.Dot(v, d);
                    if (along < 6) continue;
                    // (beside it: how far apart they are, not their middles, so a wide button leads to the pair under it)
                    var f = navFocus.Value;
                    float side = dir.y != 0 ? Mathf.Max(0, Mathf.Max(r.xMin - f.xMax, f.xMin - r.xMax)) : Mathf.Max(0, Mathf.Max(r.yMin - f.yMax, f.yMin - r.yMax));
                    float score = along + 2.5f * side + 0.02f * Mathf.Abs(v.x * d.y - v.y * d.x) + (dir.x != 0 ? 2.5f * Mathf.Abs(v.y) + (side > 0 ? 400 : 0) : 0); // (left and right keep to the row while there's anything along it)
                    if (score < bestScore) { bestScore = score; best = r; }
                }
                if (best.HasValue) { navFocus = best; game.PlayUi("ui/menu_move", 0.35f); } // the controller's focus moves on
            }
            if (confirm) navPress = navFocus;
        }

        // Reading order: the topmost, then leftmost button.
        Rect FirstNav()
        {
            var first = navLast[0];
            foreach (var r in navLast)
                if (r.y < first.y - 4 || (Mathf.Abs(r.y - first.y) <= 4 && r.x < first.x)) first = r;
            return first;
        }

        // Puts the focus on a button by its rect (a screen's default: RESUME, REMATCH).
        void NavDefault(Rect r)
        {
            if (!navFocus.HasValue || !navLast.Exists(x => SameRect(x, navFocus.Value))) navFocus = r;
        }

        // Pause / results, from GameLoop.Update while either is up: move and press with any controller.
        public void MatchMenuTick()
        {
            var (dir, confirm, _) = MenuInputAll();
            if (PauseRowStep(dir.x)) dir.x = 0; // (a volume: GameUI.Pause.cs)
            NavTick(dir, confirm);
        }

        // --- Fighter select: the d-pad snaps the hand ---------------------------------------------------------
        // Moves hand h onto the nearest fighter square or button in that direction (the carried chip, if any,
        // onto it). True if it moved.
        bool SnapHand(int h, Vector2Int dir)
        {
            if (dir == Vector2Int.zero) return false;
            if (!handPlaced[h]) return false;
            var from = HotPoint(h);
            var d = new Vector2(dir.x, -dir.y);
            var targets = new List<Rect>();
            int nFighters = GameData.CharacterOrder.Count;
            for (int i = 0; i < tiles.Length; i++) if (i < nFighters || i == RandomSlot) targets.Add(tiles[i]);
            foreach (var (r, _) in hotspots) targets.Add(r);
            Rect? best = null;
            float bestScore = float.MaxValue;
            foreach (var r in targets)
            {
                if (r.Contains(from)) continue;
                var v = r.center - from;
                float along = Vector2.Dot(v, d);
                if (along < 8) continue;
                float score = along + 2.2f * Mathf.Abs(v.x * d.y - v.y * d.x);
                if (score < bestScore) { bestScore = score; best = r; }
            }
            if (!best.HasValue) return false;
            var c = best.Value.center;
            handPos[h] = holding[h] >= 0 ? c - HeldChipOffset : c;
            return true;
        }

        // --- KO call-outs ----------------------------------------------------------------------------------
        // A card slides in at the edge a fighter was knocked out of: their portrait, "P2" in their colour and
        // "KO!", for about two seconds; gone at once when the match ends (GAME! has the screen then).
        // (an M&M knocked out with the other still up: its own name and DOWN, no stock lost)
        readonly List<(int port, string who, Vector2 at, float t, string name, bool down)> koCards = new List<(int, string, Vector2, float, string, bool)>();

        public void OnEvents(SimWorld w)
        {
            foreach (var e in w.events)
                if (e.type == "ko" && e.port >= 0 && e.port < w.fighters.Count)
                {
                    var f = w.fighters[e.port];
                    var duo = GameData.Character(f).duo;
                    string name = duo != null ? DuoName(f, GameData.Character(f)) : GameData.Character(f.baseChar ?? f.charId).name;
                    koCards.Add((f.player, SkinPortraitId(f) ?? f.baseChar ?? f.charId, new Vector2((float)e.x, (float)e.y), Time.unscaledTime, name, e.id == "duoOut"));
                }
        }

        void DrawKoCards(float w, float h)
        {
            if (game.world != null && game.world.phase == "gameover") koCards.Clear();
            koCards.RemoveAll(k => Time.unscaledTime - k.t > 2.2f);
            var cam = Camera.main;
            if (cam == null || koCards.Count == 0) return;
            float s = UnityEngine.Screen.height / 720f;
            for (int i = 0; i < koCards.Count; i++)
            {
                var (port, who, at, t0, name, down) = koCards[i];
                float age = Time.unscaledTime - t0;
                var sp = cam.WorldToScreenPoint(new Vector3(at.x, at.y, 0));
                var p = new Vector2(sp.x / s, (UnityEngine.Screen.height - sp.y) / s);
                const float cw = 250, ch = 72;
                // inside the screen (above the HUD), on the side they flew out of
                float x = Mathf.Clamp(p.x - cw / 2, 16, w - cw - 16), y = Mathf.Clamp(p.y - ch / 2, 70, h - 200) + i * 6;
                float inK = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / 0.18f)), outK = Mathf.Clamp01((2.2f - age) / 0.35f);
                float a = inK * outK;
                var dirIn = new Vector2(p.x < w / 2 ? -1 : 1, 0) * (1 - inK) * 60;
                var r = new Rect(x + dirIn.x, y, cw, ch);
                var keep = GUI.matrix; // (no bigger than the rest of the HUD on a tall screen; it shrinks towards the edge it's at)
                float fit = Mathf.Min(1, w / (h * 16 / 9f));
                var pin = new Vector2(p.x < w / 2 ? r.x : r.xMax, r.center.y);
                GUI.matrix = keep * Matrix4x4.Translate(new Vector3(pin.x, pin.y, 0)) * Matrix4x4.Scale(new Vector3(fit, fit, 1)) * Matrix4x4.Translate(new Vector3(-pin.x, -pin.y, 0));
                var pc = View.FighterView.SideColor(game.world, port);
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, a);
                // READY's plate, small: navy, edged in their colour, their face in it, and a gold KO! that slams on
                const float lean = 0.3f;
                Slant(new Rect(r.x + 4, r.y + 5, r.width, r.height), lean, new Color(0, 0, 0, 0.42f));
                Slant(Grow(r, 2), lean, pc);
                Slant(r, lean, new Color(IntroNavy.r, IntroNavy.g, IntroNavy.b, 1));
                Slant(new Rect(r.x + 8, r.y, 76, ch), lean, new Color(pc.r, pc.g, pc.b, 0.28f));
                var tex = HubPortrait(who) ?? Portrait(who);
                HTex(new Rect(r.x + 14, r.y + 3, 68, ch - 3), tex, Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(r.x + 88, r.y + 4, 56, 32), "P" + (port + 1), 30, Color.Lerp(pc, Color.white, 0.25f), TextAnchor.MiddleLeft);
                FitText(new Rect(r.x + 82, r.y + 38, 150, 26), name.ToUpper(), 22, Color.white, TextAnchor.MiddleLeft);
                if (LCalm || age > 0.12f)
                {
                    float slam = LCalm ? 1 : 1 + 0.6f * (1 - EaseOut((age - 0.12f) / 0.12f));
                    var tab = new Rect(r.xMax - 108, r.y - 10, down ? 104 : 92, 44);
                    ScaledAbout(tab.center, slam, () =>
                    {
                        Slant(Grow(tab, 2), lean, IntroInk);
                        Slant(tab, lean, IntroGold);
                        HText(tab, down ? "DOWN" : "KO!", down ? 28 : 38, IntroInk);
                    });
                }
                GUI.color = old;
                GUI.matrix = keep;
            }
        }
    }
}
