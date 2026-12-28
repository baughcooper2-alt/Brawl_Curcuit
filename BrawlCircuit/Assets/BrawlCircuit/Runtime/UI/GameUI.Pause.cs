// =============================================================================
// GameUI.Pause.cs - the pause menu in the menus' own look, on their 1920 x 1080 canvas over the dimmed match: slanted
// plates, the picked one gold-edged and a little larger. The controller's focus is GameUI.Nav.cs's (rects registered as
// they're drawn); on a slider, left / right change it. TRAINING's menu (GameUI.Training.cs) is drawn with the same parts.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        // ---------------------------------------------------------------- the parts

        // The rows left / right change instead of leaving (this draw's; MatchMenuTick reads them).
        readonly List<(Rect r, Action<int> step)> pauseRows = new List<(Rect, Action<int>)>();

        // A box the controller's focus and the mouse can pick. lit: 0..1, eased. True when it's pressed.
        bool PauseHit(string key, Rect r, out float lit)
        {
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint && GUI.enabled) navNow.Add(r);
            bool over = !navShown && r.Contains(Event.current.mousePosition);
            if (over && repaint && !(navFocus.HasValue && SameRect(navFocus.Value, r))) { navFocus = r; game.PlayUi("ui/menu_move", 0.3f); }
            bool on = GUI.enabled && (over || navShown && navFocus.HasValue && SameRect(navFocus.Value, r));
            lit = SelEase(SelHover("pz" + key, on));
            bool press = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (navPress.HasValue && SameRect(navPress.Value, r) && GUI.enabled) { navPress = null; press = true; }
            if (press) { navFocus = r; SelPressed("pz" + key); UiClick(); }
            return press;
        }

        // A slanted button. gold: the main one. state: 1 on, 0 off, -1 not a switch.
        bool PauseButton(string key, Rect r, string text, bool gold = false, int state = -1)
        {
            bool press = PauseHit(key, r, out float f);
            if (Event.current.type != EventType.Repaint) return press;
            float dim = GUI.enabled ? 1 : 0.4f;
            ScaledAbout(r.center, (LCalm ? 1 : Mathf.Lerp(1, 1.025f, f)) * SelSqueeze("pz" + key), () =>
            {
                if (gold) { Slant(Grow(r, Mathf.Lerp(2, 5, f)), CardLean, Color.white); Slant(r, CardLean, LAmber); }
                else CustPlate(r, f, CardLean);
                float size = Mathf.Min(42, r.height * 0.66f);
                if (state >= 0)
                {
                    var lamp = new Rect(r.xMax - r.height * 0.95f, r.center.y - r.height * 0.2f, r.height * 0.5f, r.height * 0.4f);
                    Slant(Grow(lamp, 2), CardLean, A(Color.white, 0.55f));
                    Slant(lamp, CardLean, state == 1 ? HReady : Hex("#081A33"));
                    FitText(new Rect(r.x + 22, r.y, r.width - r.height - 32, r.height), text, size, state == 1 ? Color.white : HSilver, TextAnchor.MiddleCenter);
                }
                else FitText(new Rect(r.x + 24, r.y, r.width - 48, r.height), text, size, A(gold ? TileInk : Color.white, dim), TextAnchor.MiddleCenter, !gold);
            });
            return press;
        }

        // A small arrow beside a value.
        bool PauseArrow(string key, Rect r, bool right)
        {
            bool press = PauseHit(key, r, out float f);
            if (Event.current.type != EventType.Repaint) return press;
            Slant(Grow(r, Mathf.Lerp(0, 3, f)), CardLean, Color.Lerp(A(Hex("#1B4A86"), 0.9f), LAmber, f));
            HText(new Rect(r.x, r.y - r.height * 0.06f, r.width, r.height), right ? "›" : "‹", Mathf.RoundToInt(r.height * 1.05f), f > 0.5f ? TileInk : Color.white, TextAnchor.MiddleCenter, f <= 0.5f);
            return press;
        }

        // What it is, then < value >: -1 / 0 / +1, the arrow pressed.
        int PauseStepper(string key, Rect r, string label, string value, float labelW)
        {
            Slant(r, CardLean, A(Hex("#081A33"), 0.96f));
            float a = r.height - 10;
            HBody(new Rect(r.x + 20, r.y, labelW, r.height), label, 24, LCyan, TextAnchor.MiddleLeft);
            var left = new Rect(r.x + 24 + labelW, r.y + 5, a, a);
            var right = new Rect(r.xMax - a - 10, r.y + 5, a, a);
            int d = 0;
            if (PauseArrow(key + "<", left, false)) d = -1;
            FitText(new Rect(left.xMax + 6, r.y, right.x - left.xMax - 12, r.height), value, 32, Color.white, TextAnchor.MiddleCenter);
            if (PauseArrow(key + ">", right, true)) d = 1;
            return d;
        }

        // A slider in 5% steps: its name, twenty bars and the number. Left / right on it, or the mouse along its bars.
        // set is given any step from 0 to 1 and keeps to its own range. off: greyed (the music, switched off).
        string sliderDrag;
        void PauseSlider(string key, Rect r, string name, float labelW, float value, Action<float> set, string unit = "", bool off = false)
        {
            const int pips = 20;
            float bx = r.x + labelW, step = (r.width - labelW - 100) / pips;
            PauseHit(key, r, out float f);
            var e = Event.current;
            if (e.type != EventType.Repaint) return;
            pauseRows.Add((r, d => set(Mathf.Clamp01((Mathf.Round(value * pips) + d) / pips))));
            // (held and drawn along the bars: the mouse's own events, as the button under it takes only clicks)
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null)
            {
                if (m.leftButton.wasPressedThisFrame && r.Contains(e.mousePosition) && e.mousePosition.x > bx - 20) sliderDrag = key;
                if (!m.leftButton.isPressed) { if (sliderDrag == key) sliderDrag = null; }
                else if (sliderDrag == key)
                {
                    float to = Mathf.Round(Mathf.Clamp01((e.mousePosition.x - bx) / (pips * step)) * pips) / pips;
                    if (Mathf.Abs(to - value) > 0.001f) set(to);
                }
            }
            CustPlate(r, f, CardLean);
            HText(new Rect(r.x + 34, r.y, labelW - 40, r.height), name, 32, Color.white, TextAnchor.MiddleLeft);
            float shown = Eased("pz" + key, value) * pips;
            for (int i = 0; i < pips; i++)
                Slant(new Rect(bx + i * step, r.center.y - 15, step - 4, 30), CardLean,
                      Color.Lerp(A(HMuted, 0.35f), off ? HMuted : Color.Lerp(LCyan, LAmber, f), Mathf.Clamp01(shown - i)));
            HText(new Rect(bx + pips * step, r.y, r.xMax - bx - pips * step - 24, r.height), Mathf.RoundToInt(value * 100) + unit, 32, off ? HSilver : Color.white, TextAnchor.MiddleRight);
        }

        // The match behind, dimmed, and a navy panel with its title: everything after is on the canvas. Give the matrix back.
        Matrix4x4 PausePanel(Rect p, string title)
        {
            var m0 = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            HTex(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), Tex(Color.white), new Color(0, 0.02f, 0.07f, 0.62f));
            HubCanvas();
            if (Event.current.type == EventType.Repaint) { TrackInputDevice(); pauseRows.Clear(); }
            HTex(new Rect(p.x + 8, p.y + 10, p.width, p.height), Tex(Color.white), new Color(0, 0, 0, 0.4f));
            HTex(p, Tex(Color.white), A(LNavy, 0.98f));
            Border(p, LAmber, 3);
            HText(new Rect(p.x + 40, p.y + 12, 700, 70), title, 60, LAmber, TextAnchor.MiddleLeft);
            return m0;
        }

        // The buttons, on a dark strip along the bottom (over the nameplates).
        void PauseKeys(params (string role, string what)[] items)
        {
            HTex(new Rect(-2000, 1000, HW + 4000, 600), Tex(Color.white), A(LNavy, 0.96f));
            HTex(new Rect(-2000, 997, HW + 4000, 3), Tex(Color.white), LAmber);
            KeyLine(new Rect(0, 1014, HW, 50), 34, null, Color.white, items);
        }

        // Pause and results, from MatchMenuTick: left / right on a slider change it (true: taken).
        bool PauseRowStep(int by)
        {
            if (by == 0 || !game.paused || !navShown || !navFocus.HasValue) return false;
            foreach (var row in pauseRows)
                if (SameRect(row.r, navFocus.Value))
                {
                    row.step(by);
                    game.PlayUi("ui/menu_move", 0.35f);
                    return true;
                }
            return false;
        }

        // ---------------------------------------------------------------- the menu

        void DrawPause(float w, float h)
        {
            if (PausePageOpen) { DrawPausePage(); return; } // MOVES, CONTROLS (GameUI.PausePages.cs)
            if (game.devMode && !pauseSongs) { DrawDevMenu(w, h); return; }
            if (game.training && !pauseSongs && game.run == null) { DrawTrainingMenu(); return; } // (GameUI.Training.cs)
            OverlayOpened();
            if (pauseSongs) { DrawPauseSongs(); return; }

            // (Arcade, Story: a fight isn't played over for nothing; online: nor for the others)
            bool lesson = game.run is FirstLesson, climb = game.run is ArcadeRun || game.run is StoryRun || game.Online;
            float tall = climb ? 730 : 802;
            var p = new Rect(560, 530 - tall / 2, 800, tall);
            var m0 = PausePanel(p, "PAUSED");
            const float bh = 62, gap = 10;
            float x = p.x + 40, bw = p.width - 80, half = (bw - 16) / 2, y = p.y + 96;
            bool gone = false; // (the match was left or begun again: nothing more to draw)

            var resume = new Rect(x, y, bw, bh);
            NavDefault(resume);
            if (PauseButton("resume", resume, "RESUME", true)) game.paused = false;
            y += bh + gap;
            if (PauseButton("moves", new Rect(x, y, half, bh), "MOVES")) OpenPausePage(PausePage.Moves);
            if (PauseButton("controls", new Rect(x + half + 16, y, half, bh), "CONTROLS")) OpenPausePage(PausePage.Controls);
            y += bh + gap;
            if (climb)
            {
                if (PauseButton("leave", new Rect(x, y, bw, bh), game.Online ? "LEAVE MATCH" : "GIVE UP")) { if (game.Online) game.LeaveOnline(); else game.LeaveRun(); gone = true; }
            }
            else
            {
                if (PauseButton("again", new Rect(x, y, bw, bh), lesson ? "SKIP THIS STEP" : "RESTART")) { if (lesson) SkipLesson(); else { game.StartMatch(); gone = true; } }
                y += bh + gap;
                if (!gone && PauseButton("leave", new Rect(x, y, bw, bh), game.run != null ? "LEAVE" : "QUIT TO CHARACTER SELECT")) { if (game.run != null) game.LeaveRun(); else game.QuitToMenu(); gone = true; }
            }
            if (gone) { GUI.matrix = m0; return; }
            y += bh + 28;

            if (PauseButton("music", new Rect(x, y, half, 54), "MUSIC", false, game.musicOn ? 1 : 0)) SetMusic(!game.musicOn);
            if (PauseButton("songs", new Rect(x + half + 16, y, half, 54), "SONGS")) { pauseSongs = true; navFocus = null; }
            y += 62;
            string[] names = { "MUSIC VOLUME", "EFFECTS", "HIT SOUNDS", "VOICES", "CROWD" };
            for (int i = 0; i < names.Length; i++, y += 56)
            {
                int which = i;
                PauseSlider("vol" + i, new Rect(x, y, bw, 50), names[i], 270, Volume(i), v => Nudge(which, v - Volume(which)), "", i == 0 && !game.musicOn);
            }

            if (climb || !UsePadGlyphs) PauseKeys(("A", "SELECT"), ("B", "RESUME"));
            else PauseKeys(("A", "SELECT"), ("B", "RESUME"), ("Y", lesson ? "SKIP STEP" : "RESTART"));
            GUI.matrix = m0;
        }

        // The playlist (SONGS): a song's name plays it now, its switch puts it in or out of the cycle.
        void DrawPauseSongs()
        {
            var music = game.music;
            int n = SongCount, cols = n > 9 ? 2 : 1, per = Mathf.CeilToInt(n / (float)cols);
            float rh = Mathf.Min(64, 640f / Mathf.Max(1, per)), wide = cols == 1 ? 900 : 1400, tall = 96 + per * rh + 96;
            var p = new Rect(960 - wide / 2, 530 - tall / 2, wide, tall);
            var m0 = PausePanel(p, "SONGS");
            if (PauseButton("shuffle", new Rect(p.xMax - 40 - 260, p.y + 22, 260, 54), "SHUFFLE", false, game.shuffle ? 1 : 0)) SetShuffle(!game.shuffle);
            float cw = (wide - 80 - (cols - 1) * 24) / cols;
            for (int i = 0; i < n; i++)
            {
                var t = music.Tracks[i];
                bool playing = music.Current == i && game.musicOn;
                var r = new Rect(p.x + 40 + i / per * (cw + 24), p.y + 96 + i % per * rh, cw - 134, rh - 10);
                if (i == 0) NavDefault(r);
                if (PauseButton("song" + i, r, (t.title ?? t.file).ToUpper(), playing)) PlaySong(i);
                if (PauseButton("cycle" + i, new Rect(r.xMax + 16, r.y, 118, r.height), music.InCycle(i) ? "ON" : "OFF", false, music.InCycle(i) ? 1 : 0)) ToggleSong(i);
            }
            if (PauseButton("back", new Rect(p.x + 40, p.yMax - 80, 260, 58), "BACK")) ClosePauseSongs();
            PauseKeys(("A", "SELECT"), ("B", "BACK"));
            GUI.matrix = m0;
        }
    }
}
