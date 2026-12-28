// =============================================================================
// GameUI.QuickPlay.cs - QUICK PLAY: the first screen. One panel to get into a
// match: both fighters, who plays player 2 (a CPU and its level, a standing
// dummy, or a second player), the stage, the mode and whether the hitboxes show,
// then START. Drawn with plain panels and text only (no menu art needed), and
// every match comes back here.
//
// In a match from here, a strip along the top lists the testing keys: the
// hitbox view (2), slow motion (3), frame step (4, then 5), the surge meter filled (6, with it on) and reset (0).
// The full title menu is one button away (its art lives in
// StreamingAssets/ui/menu, made by tools/ui/main_menu.py).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.GameInput;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        enum QuickP2 { Cpu, Dummy, Player }
        static readonly string[] QuickModes = { "VERSUS", "TRAINING", "ENDLESS" };
        static readonly string[] QuickModeNotes =
        {
            "Stock match against player 2.",
            "Endless; the training menu on pause (dummy behaviour, percent, reset spot).",
            "Endless match; the dev menu on pause (percents, fighters, CPUs).",
        };

        int quickP1 = -1, quickP2Fighter = -1, quickStage = -1, quickMode, quickLevel = 5, quickStocks = 3;
        QuickP2 quickP2 = QuickP2.Cpu;
        bool quickBoxes = true;
        bool quickSurge;    // the surge meter (and so the Circuit Breakers) on
        bool quickStart;    // START pressed: StartPressedOnPad hands it to the game loop (its fade, then the match)
        public bool QuickTest => quickFrom; // the match came from QUICK PLAY: its testing strip shows
        bool quickFrom;

        // The fighters in the order QUICK PLAY cycles them: the launch roster first, then the extras kept for the sim checks.
        static List<string> QuickFighters()
        {
            var l = new List<string>();
            foreach (var id in new[] { "darwin", "duddud", "kaiser", "grudge", "echo", "kroakus", "briggs", "finn", "scourge", "cairn", "maverick" }) if (GameData.Characters.ContainsKey(id)) l.Add(id);
            foreach (var id in GameData.CharacterOrder) if (!l.Contains(id)) l.Add(id);
            return l;
        }

        static List<string> QuickStages(bool training = false)
        {
            var l = new List<string>();
            foreach (var id in GameData.StageOrder) if (!l.Contains(id)) l.Add(id);
            if (training) foreach (var id in GameData.TrainingStageOrder) if (!l.Contains(id)) l.Add(id); // (the Frame Lab)
            return l;
        }

        static string FighterName(string id) => GameData.Characters.TryGetValue(id, out var c) && !string.IsNullOrEmpty(c.name) ? c.name : id;
        static string StageName(string id) => GameData.Stages.TryGetValue(id, out var s) && !string.IsNullOrEmpty(s.name) ? s.name : id;

        // The picks start from the saved setup (the last match), so a rematch is one press.
        void QuickInit()
        {
            if (quickP1 >= 0) return;
            var f = QuickFighters();
            var st = QuickStages(quickMode == 1);
            var ps = game.players;
            quickP1 = ps.Count > 0 ? Mathf.Max(0, f.IndexOf(ps[0].charId)) : 0;
            quickP2Fighter = ps.Count > 1 ? Mathf.Max(0, f.IndexOf(ps[1].charId)) : Mathf.Min(1, f.Count - 1);
            if (ps.Count > 1)
            {
                quickP2 = ps[1].control == "cpu" ? QuickP2.Cpu : QuickP2.Player;
                quickLevel = Mathf.Clamp(ps[1].cpuLevel, 1, 9);
            }
            quickStage = Mathf.Max(0, st.IndexOf(game.stageId));
            quickMode = game.training ? 1 : game.devMode ? 2 : 0;
            quickStocks = Mathf.Clamp(game.Rules.stocks, 1, 9);
            quickSurge = game.Rules.surge;
        }

        void ToTitle()
        {
            screen = Screen.HubMain; // (the controller-first main menu: GameUI.Hub.cs)
            navFocus = null;
            quickFrom = false; // (a match from the full menu has no testing strip)
        }

        // The Move Lab (make and change moves): straight to its STUDIO and QUICK START.
        void OpenLab()
        {
            quickFrom = false;
            arenaPage = 2;
            labPage = 0;
            game.OpenMoveLab();
        }

        void OpenQuick()
        {
            screen = Screen.Quick;
            navFocus = null;
        }

        // From StartPressedOnPad: keys and controllers. Enter (or Start on a pad) starts; F1 goes to the full title menu.
        bool TickQuick()
        {
            QuickInit();
            var kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) { ToTitle(); return false; }
            bool go = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            foreach (var g in Gamepad.all) go |= g.startButton.wasPressedThisFrame;
            var (dir, confirm, _) = MenuInputAll();
            if (!go) NavTick(dir, confirm && !(kb != null && kb.enterKey.wasPressedThisFrame));
            if (go) QuickGo();
            if (quickStart) { quickStart = false; return true; }
            return false;
        }

        // The picks into the game's setup, then start (GameLoop.RequestStart: the fade, then StartMatch).
        void QuickGo()
        {
            var f = QuickFighters();
            var st = QuickStages(quickMode == 1);
            if (f.Count == 0 || st.Count == 0) { game.Toast("No fighters or stages loaded"); return; }
            var pads = Controllers.Pads();
            string p1 = pads.Count > 0 ? "pad:" + pads[0].deviceId : "kbA";
            string p2 = quickP2 != QuickP2.Player ? "cpu" : pads.Count > 1 ? "pad:" + pads[1].deviceId : pads.Count == 1 ? "kbA" : "kbB";
            game.players.Clear();
            game.players.Add(new PlayerSetup { charId = f[quickP1 % f.Count], control = p1, team = 0 });
            game.players.Add(new PlayerSetup { charId = f[quickP2Fighter % f.Count], control = p2, team = 1,
                                               cpuLevel = quickP2 == QuickP2.Dummy ? 0 : quickLevel });
            game.stageId = st[quickStage % st.Count];
            game.stageBf = false;
            game.teamBattle = false;
            game.training = quickMode == 1;
            game.devMode = quickMode == 2;
            game.Rules.stocks = quickStocks;
            game.Rules.surge = quickSurge;
            game.showDebug = quickBoxes;
            quickFrom = true;
            quickStart = true;
        }

        void DrawQuick(float w, float h)
        {
            QuickInit();
            var f = QuickFighters();
            var st = QuickStages(quickMode == 1);
            float pw = 760, ph = 650, x = (w - pw) / 2, y = (h - ph) / 2 + 10;
            GUI.DrawTexture(new Rect(x - 2, y - 2, pw + 4, ph + 4), Tex(SysEdge));
            GUI.DrawTexture(new Rect(x, y, pw, ph), Tex(SysBg));
            GUI.Label(new Rect(x + 28, y + 14, pw - 56, 50), "QUICK PLAY", title);
            GUI.Label(new Rect(x + 30, y + 62, pw - 60, 24), "Pick, then START (Enter, or Start on a controller).   MOVE LAB: make your own moves.   F1: full menu.", small);

            float ry = y + 100, rh = 50;
            int n = f.Count, ns = st.Count;
            quickP1 = QuickRow(x, ry, "PLAYER 1", f.Count > 0 ? FighterName(f[quickP1 % n]) : "-", quickP1, n); ry += rh;
            quickP2Fighter = QuickRow(x, ry, "PLAYER 2", f.Count > 0 ? FighterName(f[quickP2Fighter % n]) : "-", quickP2Fighter, n); ry += rh;
            string who = quickP2 == QuickP2.Cpu ? "CPU" : quickP2 == QuickP2.Dummy ? "DUMMY (stands still)" : "SECOND PLAYER";
            quickP2 = (QuickP2)QuickRow(x, ry, "P2 IS", who, (int)quickP2, 3); ry += rh;
            if (quickP2 == QuickP2.Cpu) { quickLevel = QuickRow(x, ry, "CPU LEVEL", quickLevel.ToString(), quickLevel - 1, 9) + 1; ry += rh; }
            quickStage = QuickRow(x, ry, "STAGE", ns > 0 ? StageName(st[quickStage % ns]) : "-", quickStage, ns); ry += rh;
            quickMode = QuickRow(x, ry, "MODE", QuickModes[quickMode], quickMode, QuickModes.Length); ry += rh;
            if (quickMode == 0) { quickStocks = QuickRow(x, ry, "STOCKS", quickStocks.ToString(), quickStocks - 1, 9) + 1; ry += rh; }
            quickBoxes = QuickRow(x, ry, "HITBOXES", quickBoxes ? "SHOWN" : "HIDDEN", quickBoxes ? 1 : 0, 2) == 1; ry += rh;
            quickSurge = QuickRow(x, ry, "SURGE METER", quickSurge ? "ON (Circuit Breakers)" : "OFF", quickSurge ? 1 : 0, 2) == 1; ry += rh;
            GUI.Label(new Rect(x + 30, ry + 2, pw - 60, 22), QuickModeNotes[quickMode], small);

            if (NavButton(new Rect(x + pw - 268, y + ph - 76, 240, 56), "START", buttonOn)) QuickGo();
            if (NavButton(new Rect(x + 28, y + ph - 76, 200, 56), "CONTROLS", button)) OpenControls(Screen.Quick);
            if (NavButton(new Rect(x + 240, y + ph - 76, 200, 56), "MOVE LAB", button)) OpenLab();

            string keys = UsePadGlyphs
                ? "P1: your controller.  " + (quickP2 == QuickP2.Player ? "P2: a second controller, else the keyboard (WASD, J K, Space)." : "")
                : "P1 keys: WASD move · J attack · K special · Space jump · L shield · U grab · arrows: smash attacks" +
                  (quickP2 == QuickP2.Player ? "\nP2 keys: arrows move · , attack · . special · / jump · ' shield · ; grab" : "");
            GUI.Label(new Rect(x + 4, y + ph + 12, pw, 44), keys, small);

        }

        // One row: its label, < value >. Returns the new index (wrapping).
        int QuickRow(float x, float y, string name, string value, int index, int count)
        {
            GUI.Label(new Rect(x + 30, y + 10, 180, 30), name, h2);
            if (count <= 0) return 0;
            if (NavButton(new Rect(x + 230, y + 4, 52, 40), "<", button)) index = (index + count - 1) % count;
            GUI.Label(new Rect(x + 292, y + 8, 340, 34), value, h2);
            if (NavButton(new Rect(x + 646, y + 4, 52, 40), ">", button)) index = (index + 1) % count;
            return ((index % count) + count) % count;
        }

        // Over a match from QUICK PLAY: the testing keys, and what's on.
        void DrawQuickStrip(float w, float h)
        {
            if (!quickFrom || game.paused) return;
            string on(bool b) => b ? "ON" : "off";
            string text = "2 hitboxes " + on(game.showDebug) + "   3 slow-mo " + on(game.slowmo) + "   4 frame step " + on(game.stepMode)
                          + (game.stepMode ? " (5: next frame)" : "") + (game.Rules.surge ? "   6 fill P1's meter" : "") + "   0 reset   Esc pause / quit";
            var r = new Rect(12, 8, 860, 24);
            GUI.DrawTexture(new Rect(r.x - 6, r.y - 2, r.width, r.height + 4), Tex(new Color(0, 0, 0, 0.55f)));
            GUI.Label(r, text, small);
        }
    }
}
