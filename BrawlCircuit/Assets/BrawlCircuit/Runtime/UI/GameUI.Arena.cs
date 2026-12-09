// =============================================================================
// GameUI.Arena.cs - the Combat VFX Test Arena's panels (Runtime/Arena/VfxArena.cs,
// docs/VFX_ARENA.md), drawn over the match in place of the pause menu:
//   * left: your fighter and the dummy (and what it does), the effects to
//     preview by group, the effect presets, a note on the one picked;
//   * right (TUNE): the preset picked, on its working copy: every setting of an
//     AttackEffectProfile, read off the class itself (its [Header] sections,
//     [Range]s and [Tooltip]s, so a new setting shows up here with nothing to
//     add), SAVE / DUPLICATE (the Unity editor only), RESET TO SAVED / DEFAULT,
//     NEW PRESET;
//   * bottom: the preview's strength and target (the marker or the dummy),
//     SHOW / REPLAY, the playback (pause, step, speed), the marker, music, and a
//     readout of what the preview lands with and what's on screen.
// The arena itself (the 3D view) gets the middle: the main camera draws only
// there (VfxArena.viewport). Plain GUI.Buttons (not
// NavButton): no menu click over the sounds being tried out. The bottom bar's
// controls wrap onto more rows on a narrow screen.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BrawlCircuit.Arena;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        // The side panels' widths: drag their inner edges (double-click one: back to its first width); remembered
        // (bc.arena.leftW / rightW).
        const float LeftW0 = 280, RightW0 = 320, PanelMin = 220, ViewMin = 240;
        float arenaLeftW = -1, arenaRightW = -1;
        int arenaDrag; // 1: the left panel's edge, 2: the right's
        float ArenaLeftW => arenaLeftW;
        float ArenaRightW => arenaRightW;
        int arenaTab;                  // 0: effects, 1: presets, 2: abilities
        string arenaPresetFind = "", arenaAbilityFind = "", arenaEffectFind = ""; // the searches (PRESETS; ABILITIES)
        string arenaRenameText;        // the new name being typed (null: not renaming)
        GUIStyle arenaTabStyle, arenaTabOn, arenaField, arenaValueLeft, arenaNoteLine;
        Vector2 arenaScroll, arenaPickScroll;
        int arenaPicking = -1;         // picking the fighter for slot 0 (you) / 1 (the dummy)
        int arenaMovePick;             // picking a move: 1 the REAL ATTACKS one, 2 the CHARGE one (0: not)
        GUIStyle arenaTitle, arenaHead, arenaNote, arenaItem, arenaItemOn, arenaMono, arenaLabel, arenaValue, arenaSection, arenaTip, arenaName;
        Rect arenaLeft, arenaRight, arenaBottom, arenaPick; // (where the panels are: a click there doesn't move the marker)
        Rect arenaView;                // the 3D view's part of the screen, between the panels

        // Where the 3D view is on the screen (GUI space): all of it, but in the arena.
        Rect ViewArea(float w, float h) => game.arena != null && arenaView.width > 0 ? arenaView : new Rect(0, 0, w, h);

        void ArenaStyles()
        {
            if (arenaTitle != null) return;
            arenaTitle = new GUIStyle(h2) { fontSize = 22, normal = { textColor = Color.white } };
            // (no padding, centred on the line, never clipped: the menu font's top-aligned padding cut a short row's lettering
            // through the middle)
            arenaHead = new GUIStyle(h2) { fontSize = 12, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0), clipping = TextClipping.Overflow, wordWrap = false, normal = { textColor = Neon } };
            arenaNote = new GUIStyle(small) { fontSize = 12, wordWrap = true };
            arenaLabel = new GUIStyle(h2) { fontSize = 12, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0), wordWrap = false, normal = { textColor = Muted } }; // (clipped at its sides only: its rows are tall enough)
            arenaValue = new GUIStyle(arenaLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Sun } };
            arenaItem = new GUIStyle(button) { fontSize = 12, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 6, 2, 2) };
            arenaItemOn = new GUIStyle(buttonOn) { fontSize = 12, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 6, 2, 2) };
            arenaMono = new GUIStyle(mono) { fontSize = 12, wordWrap = true };
            arenaSection = new GUIStyle(arenaHead) { alignment = TextAnchor.MiddleLeft, hover = { textColor = Color.white } };
            arenaTip = new GUIStyle(arenaNote) { normal = { textColor = new Color(0.9f, 0.93f, 1f) } };
            arenaName = new GUIStyle(arenaHead) { fontSize = 14, normal = { textColor = Color.white } };
            arenaTabStyle = new GUIStyle(button) { fontSize = 11, padding = new RectOffset(2, 2, 4, 4) };
            arenaValueLeft = new GUIStyle(arenaValue) { alignment = TextAnchor.MiddleLeft };
            arenaNoteLine = new GUIStyle(arenaNote) { wordWrap = false, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0), clipping = TextClipping.Overflow };
            arenaTabOn = new GUIStyle(buttonOn) { fontSize = 11, padding = new RectOffset(2, 2, 4, 4) };
            arenaField = new GUIStyle(GUI.skin.textField) { fontSize = 13, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(6, 6, 4, 4) };
        }

        void DrawArena(float w, float h)
        {
            var arena = game.arena;
            if (arena == null || game.world == null) return;
            ArenaStyles();
            ArenaResize(w, h);
            // the keyboard goes to a search / rename box only while it has focus: a click elsewhere or Esc lets it go
            var ev = Event.current;
            if (ev.type == EventType.MouseDown) GUI.FocusControl(null);
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape && GUIUtility.keyboardControl != 0)
            {
                GUI.FocusControl(null);
                arenaRenameText = null;
                ev.Use();
            }
            arena.typing = GUIUtility.keyboardControl != 0 || arenaRenameText != null;
            // the pages (GameUI.MoveStudio.cs): the home screen's two boxes, the VFX ARENA, the MOVE LAB (its STUDIO, or in a match)
            if (arenaPage == 0)
            {
                if (arena.studio.Open) arena.studio.Close();
                DrawArenaHome(arena, w, h);
                if (game.labFromMenu && GUI.Button(new Rect(16, 16, 170, 34), new GUIContent("◄ QUICK PLAY", "Back to QUICK PLAY (save first: unsaved changes are lost)."), arenaTabStyle))
                    game.CloseMoveLab();
                return;
            }
            if (arenaPage == 2 && labPage == 0) { DrawStudio(arena, w, h); return; }
            if (arena.studio.Open) arena.studio.Close();
            if (arenaPicking >= 0) { DrawArenaPicker(arena, w, h); return; } // (the fighter select over everything: nothing under it takes a click)
            ArenaMarkerClick(arena);
            ArenaCamera(arena);
            DrawArenaLeft(arena, h);
            DrawArenaRight(arena, w, h);
            DrawArenaBottom(arena, w, h);
            // the 3D view: between the side panels, above the bottom one
            arenaView = new Rect(ArenaLeftW + 16, 0, w - ArenaLeftW - ArenaRightW - 32, arenaBottom.y - 8);
            if (Event.current.type == EventType.Repaint)
                arena.viewport = new Rect(arenaView.x / w, (h - arenaView.yMax) / h, arenaView.width / w, arenaView.height / h);
            if (arenaPicking >= 0) DrawArenaPicker(arena, w, h);
            else if (arenaMovePick != 0) DrawMovePicker(arena, w, h);
            else if (labPicking != 0) DrawLabPicker(arena, w, h);
            else arenaPick = Rect.zero;
            ArenaGrips(w, h);
        }

        // Resizing the side panels: a press on a panel's inner edge (its grip) and a drag sets its width (keeping the 3D view
        // at least ViewMin wide); a double-click puts it back.
        Rect LeftGrip(float h) => new Rect(8 + arenaLeftW - 5, 8, 12, h - 16);
        Rect RightGrip(float w, float h) => new Rect(w - arenaRightW - 8 - 7, 8, 12, h - 16);

        void ArenaResize(float w, float h)
        {
            if (arenaLeftW < 0)
            {
                arenaLeftW = PlayerPrefs.GetFloat("bc.arena.leftW", LeftW0);
                arenaRightW = PlayerPrefs.GetFloat("bc.arena.rightW", RightW0);
            }
            float room = w - 32 - ViewMin;
            arenaLeftW = Mathf.Clamp(arenaLeftW, PanelMin, Mathf.Max(PanelMin, room - arenaRightW));
            arenaRightW = Mathf.Clamp(arenaRightW, PanelMin, Mathf.Max(PanelMin, room - arenaLeftW));
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                int which = LeftGrip(h).Contains(ev.mousePosition) ? 1 : RightGrip(w, h).Contains(ev.mousePosition) ? 2 : 0;
                if (which == 0) return;
                if (ev.clickCount == 2)
                {
                    if (which == 1) arenaLeftW = LeftW0;
                    else arenaRightW = RightW0;
                    SavePanelWidths();
                }
                else arenaDrag = which;
                ev.Use();
            }
            else if (arenaDrag != 0 && ev.type == EventType.MouseDrag)
            {
                if (arenaDrag == 1) arenaLeftW = Mathf.Clamp(ev.mousePosition.x - 8, PanelMin, Mathf.Max(PanelMin, room - arenaRightW));
                else arenaRightW = Mathf.Clamp(w - 8 - ev.mousePosition.x, PanelMin, Mathf.Max(PanelMin, room - arenaLeftW));
                ev.Use();
            }
            else if (arenaDrag != 0 && ev.rawType == EventType.MouseUp)
            {
                arenaDrag = 0;
                SavePanelWidths();
                ev.Use();
            }
        }

        void SavePanelWidths()
        {
            PlayerPrefs.SetFloat("bc.arena.leftW", arenaLeftW);
            PlayerPrefs.SetFloat("bc.arena.rightW", arenaRightW);
            PlayerPrefs.Save();
        }

        // The grips: a bar of dots down each panel's inner edge, brighter under the pointer or while dragged.
        void ArenaGrips(float w, float h)
        {
            if (Event.current.type != EventType.Repaint) return;
            var mouse = Event.current.mousePosition;
            void Grip(Rect r, bool active)
            {
                var c = active ? Sun : r.Contains(mouse) ? Color.white : new Color(Neon.r, Neon.g, Neon.b, 0.55f);
                float cx = r.center.x - 1.5f, cy = r.center.y;
                for (int i = -3; i <= 3; i++) Fill(new Rect(cx, cy + i * 9 - 1.5f, 3, 3), c, false);
                if (active || r.Contains(mouse)) Fill(new Rect(cx + 0.5f, r.y + 6, 2, r.height - 12), new Color(c.r, c.g, c.b, 0.35f), false);
            }
            Grip(LeftGrip(h), arenaDrag == 1);
            Grip(RightGrip(w, h), arenaDrag == 2);
        }

        // The free camera, with the mouse over the 3D view: the scroll wheel zooms in and out toward the pointer, a right-
        // (or middle-) drag moves the view, Alt + a drag (left or right) turns round the point looked at. Any of them frees
        // the camera from the fight's framing (CAMERA: FREE; FOLLOW gives it back, RESET VIEW starts again from it).
        int arenaCamDrag; // 1 moving, 2 turning

        void ArenaCamera(VfxArena arena)
        {
            var ev = Event.current;
            var p = ev.mousePosition;
            float s = UnityEngine.Screen.height / 720f;
            bool over = arenaView.Contains(p) && !arenaPick.Contains(p) && arenaPicking < 0 && arenaMovePick == 0;
            switch (ev.type)
            {
                case EventType.ScrollWheel when over:
                    arena.CameraZoom(Mathf.Pow(1.12f, Mathf.Clamp(ev.delta.y, -6, 6)), new Vector2(p.x * s, UnityEngine.Screen.height - p.y * s));
                    ev.Use();
                    break;
                case EventType.MouseDown when over && (ev.button == 1 || ev.button == 2 || (ev.button == 0 && ev.alt && !arena.placingMarker)):
                    arenaCamDrag = ev.alt ? 2 : 1;
                    ev.Use();
                    break;
                case EventType.MouseDrag when arenaCamDrag != 0:
                    var d = new Vector2(ev.delta.x * s, -ev.delta.y * s);
                    if (arenaCamDrag == 2) arena.CameraOrbit(d);
                    else arena.CameraPan(d, arenaView.height * s);
                    ev.Use();
                    break;
                case EventType.MouseUp when arenaCamDrag != 0:
                    arenaCamDrag = 0;
                    ev.Use();
                    break;
            }
        }

        // Moving the marker: after MOVE MARKER, a click on the arena (not on a panel) puts it there.
        void ArenaMarkerClick(VfxArena arena)
        {
            var ev = Event.current;
            if (!arena.placingMarker || ev.type != EventType.MouseDown || ev.button != 0) return;
            var p = ev.mousePosition;
            if (!arenaView.Contains(p) || arenaPick.Contains(p)) return;
            float s = UnityEngine.Screen.height / 720f;
            arena.PlaceMarkerAt(new Vector2(p.x * s, UnityEngine.Screen.height - p.y * s));
            ev.Use();
        }

        // --- Left: the fighters, the effects, the presets ----------------------------------------------------------------
        void DrawArenaLeft(VfxArena arena, float h)
        {
            var r = arenaLeft = new Rect(8, 8, ArenaLeftW, h - 16);
            GUI.Box(r, GUIContent.none, box);
            float x = r.x + 14, y = r.y + 10, cw = r.width - 28;
            GUI.Label(new Rect(x, y, cw, 28), arenaPage == 2 ? "MOVE LAB" : "VFX ARENA", arenaTitle);
            y += 30;
            GUI.Label(new Rect(x, y, cw, 32), "Effects drawn by the game's own code. A preview never touches the fight: no damage, no hitstop.", arenaNote);
            y += 38;
            for (int slot = 0; slot < 2; slot++)
            {
                GUI.Label(new Rect(x, y, cw, 16), slot == 0 ? "YOU" : "THE DUMMY", arenaHead);
                y += 17;
                if (GUI.Button(new Rect(x, y, 30, 28), "◄", button)) arena.CycleFighter(slot, -1);
                if (GUI.Button(new Rect(x + 34, y, cw - 68, 28), GameData.Character(arena.FighterIn(slot)).name.ToUpper(), arenaPicking == slot ? buttonOn : button))
                {
                    arenaPicking = arenaPicking == slot ? -1 : slot;
                    arenaMovePick = 0;
                }
                if (GUI.Button(new Rect(x + cw - 30, y, 30, 28), "►", button)) arena.CycleFighter(slot, 1);
                y += 33;
            }
            GUI.Label(new Rect(x, y, cw, 16), "THE DUMMY DOES", arenaHead);
            y += 17;
            if (GUI.Button(new Rect(x, y, 30, 28), "◄", button)) arena.CycleDummyDoes(-1);
            GUI.Label(new Rect(x + 34, y, cw - 68, 28), BehaviorName(arena.dummyDoes), arenaValue);
            if (GUI.Button(new Rect(x + cw - 30, y, 30, 28), "►", button)) arena.CycleDummyDoes(1);
            y += 34;
            // the dummy's damage, and statuses put on it the way the attacks that cause them do
            GUI.Label(new Rect(x, y, cw, 16), "THE DUMMY'S DAMAGE", arenaHead);
            y += 17;
            float bw = (cw - 3 * 4) / 4;
            if (GUI.Button(new Rect(x, y, bw, 26), "−10", button)) arena.SetDummyPercent(arena.DummyPercent - 10);
            GUI.Label(new Rect(x + (bw + 4), y, bw, 26), arena.DummyPercent.ToString("0") + "%", arenaValue);
            if (GUI.Button(new Rect(x + (bw + 4) * 2, y, bw, 26), "+10", button)) arena.SetDummyPercent(arena.DummyPercent + 10);
            if (GUI.Button(new Rect(x + (bw + 4) * 3, y, bw, 26), "0%", button)) arena.SetDummyPercent(0);
            y += 30;
            float sw = (cw - 2 * 4) / 3;
            if (GUI.Button(new Rect(x, y, sw, 26), new GUIContent("FREEZE", "Encases the dummy in ice (as a freezing attack does)."), button)) arena.DummyStatus("freeze");
            if (GUI.Button(new Rect(x + sw + 4, y, sw, 26), new GUIContent("DIZZY", "Stuns the dummy (as a stunning attack does)."), button)) arena.DummyStatus("dizzy");
            if (GUI.Button(new Rect(x + (sw + 4) * 2, y, sw, 26), new GUIContent("POISON", "Poisons the dummy (as a poison attack does): it bubbles green while it eats at its damage."), button)) arena.DummyStatus("poison");
            y += 32;
            if (GUI.Button(new Rect(x, y, cw, 28), "RESET POSITIONS", button)) arena.ResetPositions();
            y += 38;
            float tw = (cw - 8) / 3;
            string[] tabNames = { "EFFECTS", "PRESETS", "ABILITIES" };
            for (int t = 0; t < 3; t++)
                if (GUI.Button(new Rect(x + t * (tw + 4), y, tw, 28), tabNames[t], arenaTab == t ? arenaTabOn : arenaTabStyle)) { arenaTab = t; arenaScroll = Vector2.zero; }
            y += 34;
            const float noteH = 70;
            var list = new Rect(x, y, cw, r.yMax - 10 - noteH - y);
            if (arenaTab == 0) ArenaEffectList(arena, list);
            else if (arenaTab == 1) ArenaPresetList(arena, list);
            else ArenaAbilityList(arena, list);
            var note = new Rect(x, list.yMax + 6, cw, noteH);
            Fill(note, new Color(0.02f, 0.03f, 0.08f, 0.6f));
            string noteText = arenaTab == 0 ? arena.effect.note : arenaTab == 1 ? PresetSummary(arena.preset)
                : "Every move of theirs and the preset it has (else its own look, and its style). Click one: its preset is picked to tune, and ASSIGN in TUNE points at it.";
            GUI.Label(new Rect(note.x + 8, note.y + 4, note.width - 16, note.height - 8), noteText, arenaNote);
        }

        void ArenaEffectList(VfxArena arena, Rect area)
        {
            const float itemH = 26, headH = 22;
            string group = null;
            float height = 0;
            foreach (var fx in VfxArena.Effects)
            {
                if (fx.group != group) { group = fx.group; height += headH; }
                height += itemH + 3;
            }
            arenaScroll = GUI.BeginScrollView(area, arenaScroll, new Rect(0, 0, area.width - 16, height));
            float y = 0;
            group = null;
            foreach (var fx in VfxArena.Effects)
            {
                if (fx.group != group)
                {
                    group = fx.group;
                    GUI.Label(new Rect(2, y + 4, area.width - 20, 16), group, arenaHead);
                    y += headH;
                }
                string tag = fx.onDummy ? "   · dummy" : "";
                if (GUI.Button(new Rect(0, y, area.width - 18, itemH), fx.name.ToUpper() + tag, arena.effect == fx ? arenaItemOn : arenaItem)) arena.effect = fx;
                y += itemH + 3;
            }
            GUI.EndScrollView();
        }

        // A search box: a label, the text typed, ✕ to clear it. Returns the text (what's typed, as it is).
        string ArenaSearch(Rect r, string label, string text)
        {
            GUI.Label(new Rect(r.x, r.y, 58, r.height), label, arenaLabel);
            text = GUI.TextField(new Rect(r.x + 60, r.y, r.width - 60 - (text.Length > 0 ? 28 : 0), r.height), text, arenaField);
            if (text.Length > 0 && GUI.Button(new Rect(r.xMax - 26, r.y, 26, r.height), "✕", arenaTabStyle)) text = "";
            return text;
        }

        static bool Matches(string text, string find) => find.Length == 0 || (text != null && text.IndexOf(find.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);

        void ArenaPresetList(VfxArena arena, Rect area)
        {
            const float itemH = 26;
            arenaPresetFind = ArenaSearch(new Rect(area.x, area.y, area.width, 24), "FIND", arenaPresetFind);
            area = new Rect(area.x, area.y + 30, area.width, area.height - 30);
            var names = new List<string>();
            foreach (var n in VfxPresets.All.Keys)
                if (Matches(n, arenaPresetFind) || Matches(VfxPresets.Get(n).style, arenaPresetFind)) names.Add(n);
            names.Sort(StringComparer.Ordinal);
            if (arenaPresetFind.Length == 0) names.Insert(0, "");
            arenaScroll = GUI.BeginScrollView(area, arenaScroll, new Rect(0, 0, area.width - 16, names.Count * (itemH + 3)));
            for (int i = 0; i < names.Count; i++)
            {
                string n = names[i];
                string label = n.Length == 0 ? "(NO PRESET)" : n + (arena.Unsaved(n) ? "   ● unsaved" : "");
                // ✕: delete it (a saved one: the editor asks, then it goes to the trash) or drop it (a new one never saved)
                bool canGo = n.Length > 0 && (arena.IsNew(n) || arena.CanDelete);
                float bw = area.width - 18 - (canGo ? 30 : 0);
                if (GUI.Button(new Rect(0, i * (itemH + 3), bw, itemH), label, arena.preset == n ? arenaItemOn : arenaItem)) arena.SelectPreset(n);
                if (canGo && GUI.Button(new Rect(bw + 4, i * (itemH + 3), 26, itemH), new GUIContent("✕", arena.IsNew(n) ? "Drop this new preset (never saved)" : "Delete this preset (asks first; it goes to the trash)"), button))
                    arena.Delete(n);
            }
            GUI.EndScrollView();
        }

        // ABILITIES: a character (◄ ►), searches by ability and by effect, every move of theirs with its preset.
        void ArenaAbilityList(VfxArena arena, Rect area)
        {
            float y = area.y;
            if (GUI.Button(new Rect(area.x, y, 26, 24), "◄", arenaTabStyle)) arena.CycleAbilitiesChar(-1);
            GUI.Label(new Rect(area.x + 28, y, area.width - 56, 24), GameData.Character(arena.abilitiesChar).name.ToUpper(), arenaValue);
            if (GUI.Button(new Rect(area.xMax - 26, y, 26, 24), "►", arenaTabStyle)) arena.CycleAbilitiesChar(1);
            y += 28;
            arenaAbilityFind = ArenaSearch(new Rect(area.x, y, area.width, 24), "ABILITY", arenaAbilityFind);
            y += 28;
            arenaEffectFind = ArenaSearch(new Rect(area.x, y, area.width, 24), "EFFECT", arenaEffectFind);
            y += 30;
            var shown = arena.Abilities().FindAll(a => Matches(a.move, arenaAbilityFind)
                && (arenaEffectFind.Length == 0 || Matches(a.preset, arenaEffectFind) || (a.preset == null && Matches("own " + a.style, arenaEffectFind))));
            var view = new Rect(area.x, y, area.width, area.yMax - y);
            const float rowH = 42;
            arenaScroll = GUI.BeginScrollView(view, arenaScroll, new Rect(0, 0, view.width - 16, Math.Max(1, shown.Count) * (rowH + 3)));
            if (shown.Count == 0) GUI.Label(new Rect(4, 4, view.width - 24, 40), "Nothing matches.", arenaNote);
            for (int i = 0; i < shown.Count; i++)
            {
                var a = shown[i];
                var row = new Rect(0, i * (rowH + 3), view.width - 18, rowH);
                bool on = arena.assignChar == arena.abilitiesChar && arena.assignMove == a.move;
                if (GUI.Button(row, GUIContent.none, on ? arenaItemOn : arenaItem)) arena.PickAbility(a);
                GUI.Label(new Rect(row.x + 10, row.y + 3, row.width - 16, 18), a.move, arenaName);
                string fx = a.preset != null ? a.preset + (a.from.Length > 0 ? "  (" + a.from + ")" : "") : "own look · " + a.style;
                GUI.Label(new Rect(row.x + 10, row.y + 21, row.width - 16, 18), fx, a.preset != null ? arenaValueLeft : arenaNoteLine);
            }
            GUI.EndScrollView();
        }

        static string PresetSummary(string name)
        {
            if (string.IsNullOrEmpty(name)) return "No preset: each effect as the game draws it for a hit of that strength. Pick one to see it on top (on hits; shield and movement effects don't take presets).";
            var p = VfxPresets.Get(name);
            if (p == null) return name + " isn't loaded.";
            return $"{name}: style {(p.style.Length > 0 ? p.style : "(the effect's)")}"
                   + (p.fixedStrength ? $" · strength {p.strength:0.00} (fixed)" : "") + (p.scale != 1 ? $" · scale {p.scale:0.##}" : "")
                   + (p.tint ? " · own colours" : "") + (p.shake != 1 ? $" · shake ×{p.shake:0.##}" : "")
                   + (p.impactLayer.Length > 0 ? " · sound " + p.impactLayer : "") + ". Its style wins over the effect's.";
        }

        // --- Right: tuning the preset picked (its working copy, VfxArena.Tuning) ------------------------------------------
        // Every setting of AttackEffectProfile, in its declaration order, under its [Header]s (each a section that folds),
        // with its [Range] and [Tooltip]: the panel needs nothing added when the profile gains a setting.
        struct ProfileField { public string section, label, tip; public FieldInfo f; public RangeAttribute range; }
        static List<ProfileField> profileFields;
        static string[] layerChoices, swingChoices, trailStyleChoices;
        readonly HashSet<string> arenaFolded = new HashSet<string>();
        readonly Dictionary<string, Vector3> arenaHsv = new Dictionary<string, Vector3>(); // (a colour's hue kept while it's grey)
        Vector2 arenaTuneScroll;
        bool arenaAssignOpen = true;

        // A note at the end of a section.
        static readonly Dictionary<string, string> SectionNotes = new Dictionary<string, string>
        {
            { "Camera", "Hitstop isn't a preset setting: it's gameplay (the sim's hitlag; one attack's own: its hitbox's \"hitlag\" in the character data)." },
        };

        static List<ProfileField> ProfileFields()
        {
            if (profileFields != null) return profileFields;
            profileFields = new List<ProfileField>();
            var fields = new List<FieldInfo>(typeof(AttackEffectProfile).GetFields(BindingFlags.Public | BindingFlags.Instance));
            fields.Sort((a, b) => a.MetadataToken.CompareTo(b.MetadataToken)); // (as declared)
            string section = "";
            foreach (var f in fields)
            {
                var head = f.GetCustomAttribute<HeaderAttribute>();
                if (head != null) section = head.header;
                var t = f.FieldType;
                if (t != typeof(float) && t != typeof(bool) && t != typeof(string) && t != typeof(Color)) continue;
                profileFields.Add(new ProfileField { section = section, f = f, label = NiceName(f.Name), range = f.GetCustomAttribute<RangeAttribute>(),
                                                     tip = f.GetCustomAttribute<TooltipAttribute>()?.tooltip ?? "" });
            }
            return profileFields;
        }

        // "fadeIn" -> "Fade in"
        static string NiceName(string id)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (i == 0) sb.Append(char.ToUpperInvariant(c));
                else if (char.IsUpper(c)) sb.Append(' ').Append(char.ToLowerInvariant(c));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        // The choices for a text setting ("": the attack's own; "none": none), else null (shown as it is).
        static string[] ChoicesFor(string field)
        {
            switch (field)
            {
                case "style": return AttackEffectProfile.Styles;
                case "impactLayer": return layerChoices ??= SoundChoices("mat_");
                case "swingSound": return swingChoices ??= SoundChoices("swing_");
                case "trailStyle": // ("": the attack's own)
                    if (trailStyleChoices == null)
                    {
                        trailStyleChoices = new string[View.SwingTrail.Styles.Length + 1];
                        trailStyleChoices[0] = "";
                        View.SwingTrail.Styles.CopyTo(trailStyleChoices, 1);
                    }
                    return trailStyleChoices;
            }
            return null;
        }

        // The sound categories with that prefix in StreamingAssets/sounds/combat (<category>_<n>.wav).
        static string[] SoundChoices(string prefix)
        {
            var found = new List<string>();
            try
            {
                foreach (var file in Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "sounds", "combat"), prefix + "*.wav"))
                {
                    string n = Path.GetFileNameWithoutExtension(file);
                    int u = n.LastIndexOf('_');
                    if (u > 0 && int.TryParse(n.Substring(u + 1), out _)) n = n.Substring(0, u);
                    if (!found.Contains(n)) found.Add(n);
                }
            }
            catch (Exception) { } // (no folder to list: just the two below)
            found.Sort(StringComparer.Ordinal);
            found.Insert(0, "none");
            found.Insert(0, "");
            return found.ToArray();
        }

        const float TuneRowH = 24, TuneColourRowH = 18, TuneHeadH = 24, TuneNoteH = 40;

        void DrawArenaRight(VfxArena arena, float w, float h)
        {
            var r = arenaRight = new Rect(w - ArenaRightW - 8, 8, ArenaRightW, h - 16);
            GUI.Box(r, GUIContent.none, box);
            float x = r.x + 14, y = r.y + 10, cw = r.width - 28, half = (cw - 6) / 2;
            // the MOVE LAB in a match (GameUI.MoveLab.cs), or the VFX ARENA's effect presets; HOME: back to the two boxes
            if (arenaPage == 2)
            {
                LabPageTabs(x, ref y, cw);
                DrawMoveLab(arena, r, x, y, cw);
                return;
            }
            if (GUI.Button(new Rect(x, y, 84, 28), new GUIContent("◄ HOME", "Back to the start: VFX ARENA or MOVE LAB."), arenaTabStyle)) arenaPage = 0;
            y += 34;
            GUI.Label(new Rect(x, y, cw, 28), "TUNE", arenaTitle);
            y += 30;
            var p = arena.Tuning;
            if (p == null)
            {
                GUI.Label(new Rect(x, y, cw, 84), "Pick a preset in the PRESETS list to tune it here, or start a new one. A change shows on the next preview (and in fights here) at once; the preset asset only changes when you SAVE.", arenaNote);
                y += 90;
                if (GUI.Button(new Rect(x, y, cw, 30), "NEW PRESET", buttonOn)) { arena.NewPreset(); arenaTab = 1; }
                return;
            }
            if (arenaRenameText == null)
            {
                GUI.Label(new Rect(x, y, cw - 84, 22), p.name, arenaName);
                GUI.enabled = arena.CanRename;
                if (GUI.Button(new Rect(x + cw - 80, y, 80, 22), new GUIContent("RENAME", "A new name for it: the moves using it keep it (hitfx.json is renamed with it)."), arenaTabStyle))
                    arenaRenameText = p.name;
                GUI.enabled = true;
            }
            else
            {
                GUI.SetNextControlName("arena rename");
                arenaRenameText = GUI.TextField(new Rect(x, y, cw - 112, 22), arenaRenameText, arenaField);
                GUI.FocusControl("arena rename");
                bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
                if (GUI.Button(new Rect(x + cw - 108, y, 52, 22), "OK", arenaTabOn) || enter) { arena.Rename(arenaRenameText); arenaRenameText = null; }
                else if (GUI.Button(new Rect(x + cw - 52, y, 52, 22), "✕", arenaTabStyle)) arenaRenameText = null;
            }
            y += 22;
            string state = arena.TuningIsNew ? "new: not saved yet" : arena.TuningDirty ? "● changed: not saved" : "as saved";
            GUI.Label(new Rect(x, y, cw, 18), state, arenaNote);
            y += 22;
            if (arena.CanSave)
            {
                if (GUI.Button(new Rect(x, y, half, 28), "SAVE", arena.TuningDirty ? buttonOn : button)) arena.Save();
                if (GUI.Button(new Rect(x + half + 6, y, half, 28), "DUPLICATE…", button)) arena.Duplicate();
            }
            else GUI.Label(new Rect(x, y, cw, 28), "Saving presets: in the Unity editor only.", arenaNote);
            y += 32;
            if (GUI.Button(new Rect(x, y, half, 28), "RESET TO SAVED", button)) arena.ResetToSaved();
            if (GUI.Button(new Rect(x + half + 6, y, half, 28), "RESET TO DEFAULT", button)) arena.ResetToDefaults();
            y += 32;
            if (GUI.Button(new Rect(x, y, half, 28), "NEW PRESET", button)) arena.NewPreset();
            if (arena.TuningIsNew) { if (GUI.Button(new Rect(x + half + 6, y, half, 28), new GUIContent("DISCARD", "Drop this new preset (it was never saved)."), button)) arena.Delete(p.name); }
            else if (arena.CanDelete && GUI.Button(new Rect(x + half + 6, y, half, 28), new GUIContent("DELETE…", "Delete the preset (asks first, naming the moves that use it; it goes to the trash)."), button))
                arena.Delete(p.name);
            y += 32;
            if (GUI.Button(new Rect(x, y, cw, 28), new GUIContent(arena.tryOnMine ? "TRY ON MY ATTACKS: ON" : "TRY ON MY ATTACKS: OFF",
                    "ON: every attack of your fighter's uses this preset (over its own look and sound), so REAL ATTACKS and your own hits show it. Nothing is saved."),
                    arena.tryOnMine ? buttonOn : button)) arena.ToggleTry();
            y += 34;
            y = DrawAssign(arena, p, x, y, cw);

            // the settings
            const float tipH = 58;
            var area = new Rect(x, y, cw, r.yMax - 10 - tipH - 6 - y);
            var fields = ProfileFields();
            float height = 0;
            string section = null;
            foreach (var pf in fields)
            {
                if (pf.section != section)
                {
                    if (section != null && SectionNotes.ContainsKey(section) && !arenaFolded.Contains(section)) height += TuneNoteH;
                    section = pf.section;
                    height += TuneHeadH;
                }
                if (arenaFolded.Contains(section)) continue;
                height += pf.f.FieldType == typeof(Color) ? TuneRowH + 3 * TuneColourRowH + 4 : TuneRowH + 3;
            }
            if (section != null && SectionNotes.ContainsKey(section) && !arenaFolded.Contains(section)) height += TuneNoteH;
            float iw = area.width - 18;
            arenaTuneScroll = GUI.BeginScrollView(area, arenaTuneScroll, new Rect(0, 0, iw, height));
            float ry = 0;
            section = null;
            bool changed = false;
            foreach (var pf in fields)
            {
                if (pf.section != section)
                {
                    if (section != null) ry = TuneNote(section, iw, ry);
                    section = pf.section;
                    bool folded = arenaFolded.Contains(section);
                    if (GUI.Button(new Rect(0, ry + 2, iw, TuneHeadH - 4), (folded ? "▸  " : "▾  ") + section.ToUpper(), arenaSection))
                    {
                        if (folded) arenaFolded.Remove(section);
                        else arenaFolded.Add(section);
                    }
                    ry += TuneHeadH;
                }
                if (arenaFolded.Contains(section)) continue;
                changed |= TuneRow(p, pf, iw, ref ry);
            }
            if (section != null) TuneNote(section, iw, ry);
            GUI.EndScrollView();
            if (changed) arena.Edited();
            // what the setting under the pointer does
            var tipBox = new Rect(x, r.yMax - 10 - tipH, cw, tipH);
            Fill(tipBox, new Color(0.02f, 0.03f, 0.08f, 0.6f));
            string tip = GUI.tooltip;
            GUI.Label(new Rect(tipBox.x + 8, tipBox.y + 4, tipBox.width - 16, tipBox.height - 8),
                      tip.Length > 0 ? tip : "Point at a setting to see what it does. Changes apply to the next preview.", tip.Length > 0 ? arenaTip : arenaNote);
        }

        // ASSIGN TO A MOVE (folds): a character and one of their moves (or all their attacks, or a shot), what hitfx.json gives
        // it now, ASSIGN (this preset) / REMOVE. The Unity editor writes hitfx.json (VfxArena.DoAssign); a build can't.
        float DrawAssign(VfxArena arena, AttackEffectProfile p, float x, float y, float cw)
        {
            if (GUI.Button(new Rect(x, y, cw, 22), (arenaAssignOpen ? "▾  " : "▸  ") + "ASSIGN TO A MOVE", arenaSection)) arenaAssignOpen = !arenaAssignOpen;
            y += 24;
            if (!arenaAssignOpen) return y + 4;
            if (!arena.CanAssign)
            {
                GUI.Label(new Rect(x, y, cw, 30), "Assigning presets (hitfx.json): in the Unity editor only.", arenaNote);
                return y + 34;
            }
            if (GUI.Button(new Rect(x, y, 26, 24), "◄", button)) arena.CycleAssignChar(-1);
            GUI.Label(new Rect(x + 28, y, cw - 56, 24), GameData.Character(arena.assignChar).name.ToUpper(), arenaValue);
            if (GUI.Button(new Rect(x + cw - 26, y, 26, 24), "►", button)) arena.CycleAssignChar(1);
            y += 27;
            if (GUI.Button(new Rect(x, y, 26, 24), "◄", button)) arena.CycleAssignMove(-1);
            GUI.Label(new Rect(x + 28, y, cw - 56, 24), new GUIContent(arena.assignMove.Length == 0 ? "(ALL ATTACKS)" : arena.assignMove,
                "The move (its id in the character's data), a shot (proj:...), or all their attacks (a move's own preset still wins)."), arenaValue);
            if (GUI.Button(new Rect(x + cw - 26, y, 26, 24), "►", button)) arena.CycleAssignMove(1);
            y += 26;
            string now = arena.AssignedNow;
            GUI.Label(new Rect(x, y, cw, 18), "now: " + (now ?? "no preset (its own look)"), arenaNote);
            y += 20;
            float half = (cw - 6) / 2;
            bool same = now == p.name;
            if (GUI.Button(new Rect(x, y, half, 28), new GUIContent(same ? "ASSIGNED" : "ASSIGN", "Give it this preset in hitfx.json (asks first if it has another)."), same ? buttonOn : button) && !same)
                arena.Assign();
            GUI.enabled = now != null;
            if (GUI.Button(new Rect(x + half + 6, y, half, 28), new GUIContent("REMOVE", "Take its preset off in hitfx.json (asks first)."), button)) arena.Unassign();
            GUI.enabled = true;
            return y + 36;
        }

        float TuneNote(string section, float iw, float ry)
        {
            if (!SectionNotes.TryGetValue(section, out var note) || arenaFolded.Contains(section)) return ry;
            GUI.Label(new Rect(4, ry, iw - 4, TuneNoteH - 4), note, arenaNote);
            return ry + TuneNoteH;
        }

        // One setting's row (a colour: its swatch, then hue / saturation / value sliders). True if it was changed.
        bool TuneRow(AttackEffectProfile p, ProfileField pf, float iw, ref float ry)
        {
            const float valueW = 44;
            float labelW = Mathf.Max(104, iw * 0.42f); // (a wider panel: more of a long name shows)
            var label = new GUIContent(pf.label, pf.tip);
            var f = pf.f;
            GUI.Label(new Rect(0, ry, labelW, TuneRowH), label, arenaLabel);
            float cx = labelW + 4, cwid = iw - cx;
            bool changed = false;
            if (f.FieldType == typeof(float))
            {
                float v = (float)f.GetValue(p), min = pf.range != null ? pf.range.min : 0, max = pf.range != null ? pf.range.max : Mathf.Max(1, v * 2);
                float nv = GUI.HorizontalSlider(new Rect(cx, ry + 7, cwid - valueW - 6, 12), v, min, max);
                GUI.Label(new Rect(iw - valueW, ry, valueW, TuneRowH), new GUIContent(v.ToString("0.##"), pf.tip), arenaValue);
                if (nv != v) { f.SetValue(p, Mathf.Round(nv * 100) / 100); changed = true; } // (moved: to the nearest 0.01)
                ry += TuneRowH + 3;
            }
            else if (f.FieldType == typeof(bool))
            {
                bool v = (bool)f.GetValue(p);
                if (GUI.Button(new Rect(cx, ry + 1, 70, TuneRowH - 2), new GUIContent(v ? "ON" : "OFF", pf.tip), v ? buttonOn : button)) { f.SetValue(p, !v); changed = true; }
                ry += TuneRowH + 3;
            }
            else if (f.FieldType == typeof(string))
            {
                string v = (string)f.GetValue(p) ?? "";
                var choices = ChoicesFor(f.Name);
                string shown = v.Length == 0 ? "(the attack's)" : v;
                if (choices == null) GUI.Label(new Rect(cx, ry, cwid, TuneRowH), shown, arenaValue);
                else
                {
                    int i = Array.IndexOf(choices, v);
                    if (GUI.Button(new Rect(cx, ry + 1, 26, TuneRowH - 2), "◄", button)) { f.SetValue(p, choices[((i < 0 ? 0 : i) - 1 + choices.Length) % choices.Length]); changed = true; }
                    GUI.Label(new Rect(cx + 28, ry, cwid - 56, TuneRowH), new GUIContent(shown, pf.tip), arenaValue);
                    if (GUI.Button(new Rect(iw - 26, ry + 1, 26, TuneRowH - 2), "►", button)) { f.SetValue(p, choices[(i + 1) % choices.Length]); changed = true; }
                }
                ry += TuneRowH + 3;
            }
            else if (f.FieldType == typeof(Color))
            {
                var c = (Color)f.GetValue(p);
                Fill(new Rect(cx, ry + 3, cwid, TuneRowH - 6), new Color(c.r, c.g, c.b, 1), false);
                ry += TuneRowH;
                // hue, saturation, value (the hue kept while the colour is grey, so dragging the saturation back up finds it)
                string key = p.name + "." + f.Name;
                Color.RGBToHSV(c, out float hh, out float ss, out float vv);
                if (arenaHsv.TryGetValue(key, out var kept) && Color.HSVToRGB(kept.x, kept.y, kept.z) == new Color(c.r, c.g, c.b)) (hh, ss, vv) = (kept.x, kept.y, kept.z);
                float nh = HsvSlider("hue", hh, iw, ref ry, pf.tip), ns = HsvSlider("saturation", ss, iw, ref ry, pf.tip), nvv = HsvSlider("value", vv, iw, ref ry, pf.tip);
                ry += 4;
                if (nh != hh || ns != ss || nvv != vv)
                {
                    arenaHsv[key] = new Vector3(nh, ns, nvv);
                    var nc = Color.HSVToRGB(nh, ns, nvv);
                    f.SetValue(p, new Color(nc.r, nc.g, nc.b, c.a));
                    changed = true;
                }
            }
            return changed;
        }

        float HsvSlider(string name, float v, float iw, ref float ry, string tip)
        {
            GUI.Label(new Rect(16, ry, 88, TuneColourRowH), new GUIContent(name, tip), arenaNote);
            float nv = GUI.HorizontalSlider(new Rect(108, ry + 4, iw - 108 - 50, 10), v, 0, 1);
            GUI.Label(new Rect(iw - 44, ry, 44, TuneColourRowH), (nv * 100).ToString("0"), arenaNote);
            ry += TuneColourRowH;
            return nv != v ? Mathf.Round(nv * 1000) / 1000 : v;
        }

        // --- The fighter picker (over the arena) -------------------------------------------------------------------------
        void DrawArenaPicker(VfxArena arena, float w, float h)
        {
            string picked = FighterGrid(w, h, arenaPicking == 0 ? "PICK YOUR FIGHTER" : "PICK THE DUMMY", arena.FighterIn(arenaPicking)); // (GameUI.MoveStudio.cs)
            if (picked == null) return;
            int slot = arenaPicking;
            arenaPicking = -1;
            if (picked.Length > 0) arena.SetFighter(slot, picked);
        }

        // Your fighter's moves to pick from: every one the REAL ATTACKS tab can do (1), or the ones that charge (2).
        void DrawMovePicker(VfxArena arena, float w, float h)
        {
            bool charge = arenaMovePick == 2;
            string who = GameData.Character(arena.fighter).name.ToUpper();
            string picked = PickerGrid(w, h, (charge ? "A MOVE OF " + who + "'S THAT CHARGES" : who + "'S MOVES"), charge ? arena.ChargeMoves() : arena.Moves(),
                                       id => id, charge ? arena.chargeMove : arena.testMove);
            if (picked == null) return;
            arenaMovePick = 0;
            if (picked.Length == 0) return;
            if (charge) arena.chargeMove = picked;
            else arena.testMove = picked;
        }

        // A grid of choices over the 3D view (the fighters, a fighter's moves), the current one lit: the one clicked, "" for
        // CANCEL, null while it's still open.
        string PickerGrid(float w, float h, string title, IList<string> ids, Func<string, string> label, string current)
        {
            var view = ViewArea(w, h);
            float pw = Mathf.Min(view.width - 16, 900), ph = Mathf.Clamp(view.height - 130, 200, 470);
            var r = arenaPick = new Rect(view.x + (view.width - pw) / 2, 116, pw, ph);
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(new Rect(r.x + 18, r.y + 10, pw - 160, 28), title, arenaTitle);
            if (GUI.Button(new Rect(r.xMax - 128, r.y + 10, 110, 28), "CANCEL", button)) return "";
            const float bw = 168, bh = 30;
            var area = new Rect(r.x + 16, r.y + 48, pw - 32, ph - 60);
            int cols = Mathf.Max(1, Mathf.FloorToInt((area.width - 16) / (bw + 6)));
            int rows = (ids.Count + cols - 1) / cols;
            string picked = null;
            arenaPickScroll = GUI.BeginScrollView(area, arenaPickScroll, new Rect(0, 0, area.width - 16, rows * (bh + 6)));
            for (int i = 0; i < ids.Count && picked == null; i++)
                if (GUI.Button(new Rect(i % cols * (bw + 6), i / cols * (bh + 6), bw, bh), label(ids[i]), ids[i] == current ? arenaItemOn : arenaItem)) picked = ids[i];
            GUI.EndScrollView();
            return picked;
        }

        // --- Bottom: preview, playback, readout --------------------------------------------------------------------------
        // One control of the bottom bar: its width, and how to draw it there. A null draw: a label.
        struct ArenaItem
        {
            public float w;
            public string label;
            public Action<Rect> draw;
        }

        static ArenaItem Item(float w, Action<Rect> draw) => new ArenaItem { w = w, draw = draw };
        static ArenaItem Lbl(float w, string text) => new ArenaItem { w = w, label = text };

        // The bottom bar's modes: an effect shown on its own (nothing happens in the fight), real attacks through the combat
        // system, charging.
        int arenaMode;
        static readonly string[] ArenaModes = { "ISOLATED PREVIEW", "REAL ATTACKS", "CHARGE" };

        void DrawArenaBottom(VfxArena arena, float w, float h)
        {
            var tabs = new List<ArenaItem>();
            for (int i = 0; i < ArenaModes.Length; i++)
            {
                int m = i;
                tabs.Add(Item(168, r => { if (GUI.Button(r, ArenaModes[m], arenaMode == m ? buttonOn : button)) arenaMode = m; }));
            }
            var controls = arenaMode == 0 ? PreviewControls(arena) : arenaMode == 1 ? RealControls(arena) : ChargeControls(arena);

            var playback = new List<ArenaItem>
            {
                Item(112, r => { if (GUI.Button(r, arena.Paused ? "▶  PLAY" : "❚❚  PAUSE", arena.Paused ? buttonOn : button)) arena.TogglePlay(); }),
                Item(96, r => { if (GUI.Button(r, "STEP  ▸", button)) arena.Step(); }),
                Lbl(56, "SPEED"),
            };
            foreach (var sp in VfxArena.Speeds)
            {
                float v = sp;
                playback.Add(Item(64, r => { if (GUI.Button(r, "×" + v.ToString("0.##"), Mathf.Approximately(arena.Speed, v) ? buttonOn : button)) arena.SetSpeed(v); }));
            }
            playback.Add(Item(150, r => { if (GUI.Button(r, arena.showMarker ? "MARKER: SHOWN" : "MARKER: HIDDEN", arena.showMarker ? buttonOn : button)) arena.showMarker = !arena.showMarker; }));
            playback.Add(Item(150, r => { if (GUI.Button(r, arena.FreeCamera ? "CAMERA: FREE" : "CAMERA: FOLLOW", arena.FreeCamera ? buttonOn : button)) arena.ToggleFreeCamera(); }));
            playback.Add(Item(118, r => { if (GUI.Button(r, "RESET VIEW", button)) arena.ResetView(); }));
            playback.Add(Item(126, r => { if (GUI.Button(r, arena.MusicOn ? "MUSIC: ON" : "MUSIC: OFF", arena.MusicOn ? buttonOn : button)) arena.ToggleMusic(); }));

            // lay the groups out (each on its own row, wrapping when the screen is narrow), then draw them over the panel
            float x0 = ArenaLeftW + 16, width = w - x0 - ArenaRightW - 16, inner = width - 24;
            const float rowH = 30, gap = 6;
            var placed = new List<(Rect r, ArenaItem it)>();
            float y = 0;
            foreach (var group in new[] { tabs, controls, playback })
            {
                float x = 0;
                foreach (var it in group)
                {
                    if (x > 0 && x + it.w > inner) { x = 0; y += rowH + gap; }
                    placed.Add((new Rect(x, y, it.w, rowH), it));
                    x += it.w + gap;
                }
                y += rowH + gap;
            }
            float readH = 40, ph = 12 + y + readH + 8;
            var r0 = arenaBottom = new Rect(x0, h - 8 - ph, width, ph);
            GUI.Box(r0, GUIContent.none, box);
            foreach (var (rr, it) in placed)
            {
                var at = new Rect(r0.x + 12 + rr.x, r0.y + 12 + rr.y, rr.width, rr.height);
                if (it.draw != null) it.draw(at);
                else GUI.Label(at, it.label, arenaLabel);
            }
            var world = game.world;
            string state = $"frame {world.frame} · {game.EffectPieces} effect pieces · {arena.Fps:0} fps"
                           + (arena.Paused ? " · PAUSED (STEP: one frame)" : arena.Speed < 1 ? $" · ×{arena.Speed:0.##}" : "")
                           + (arena.status.Length > 0 ? " · " + arena.status : "");
            string what = arenaMode == 0 ? "ISOLATED (nothing happens in the fight) · " + arena.Describe()
                        : arenaMode == 1 ? "REAL · " + (arena.lastReal.Length > 0 ? "last: " + arena.lastReal : "your last real hit shows here")
                        : ChargeLine(arena);
            GUI.Label(new Rect(r0.x + 12, r0.y + 12 + y, r0.width - 24, readH), what + "\n" + state, arenaMono);
        }

        List<ArenaItem> PreviewControls(VfxArena arena)
        {
            var preview = new List<ArenaItem> { Lbl(74, "STRENGTH") };
            bool usesStrength = arena.effect.strength;
            for (int i = 0; i < VfxArena.Strengths.Length; i++)
            {
                int k = i;
                preview.Add(Item(80, r =>
                {
                    GUI.enabled = usesStrength;
                    if (GUI.Button(r, VfxArena.Strengths[k].name, usesStrength && arena.strength == k ? buttonOn : button)) arena.strength = k;
                    GUI.enabled = true;
                }));
            }
            bool fixedDummy = arena.effect.onDummy;
            preview.Add(Lbl(30, "ON"));
            preview.Add(Item(86, r =>
            {
                GUI.enabled = !fixedDummy;
                if (GUI.Button(r, "MARKER", !fixedDummy && !arena.onDummy ? buttonOn : button)) arena.onDummy = false;
                GUI.enabled = true;
            }));
            preview.Add(Item(86, r =>
            {
                GUI.enabled = !fixedDummy;
                if (GUI.Button(r, "DUMMY", fixedDummy || arena.onDummy ? buttonOn : button)) arena.onDummy = true;
                GUI.enabled = true;
            }));
            preview.Add(Item(126, r => { if (GUI.Button(r, arena.placingMarker ? "CLICK THE ARENA" : "MOVE MARKER", arena.placingMarker ? buttonOn : button)) arena.placingMarker = !arena.placingMarker; }));
            preview.Add(Item(150, r => { if (GUI.Button(r, "▶  SHOW EFFECT", buttonOn)) arena.Preview(); }));
            preview.Add(Item(108, r =>
            {
                GUI.enabled = arena.CanReplay;
                if (GUI.Button(r, "↻  REPLAY", button)) arena.Replay();
                GUI.enabled = true;
            }));
            return preview;
        }

        // Real attacks: your fighter (and the dummy, on its shield) driven through the real combat system (VfxArena.Tests).
        List<ArenaItem> RealControls(VfxArena arena)
        {
            var items = new List<ArenaItem>
            {
                Lbl(66, "ATTACK"),
                Item(80, r => { if (GUI.Button(r, "LIGHT", button)) arena.Light(); }),
                Item(86, r => { if (GUI.Button(r, "MEDIUM", button)) arena.Medium(); }),
                Item(80, r => { if (GUI.Button(r, "HEAVY", button)) arena.Heavy(); }),
                Item(116, r => { if (GUI.Button(r, $"SMASH {arena.chargeLevel * 100:0}%", button)) arena.Smash(); }),
                Lbl(50, "MOVE"),
                Item(30, r => { if (GUI.Button(r, "◄", button)) arena.CycleMove(false, -1); }),
                Item(104, r => { if (GUI.Button(r, new GUIContent(arena.testMove, "Every move of theirs: click to pick one"), arenaMovePick == 1 ? arenaTabOn : arenaTabStyle)) { arenaPicking = -1; arenaMovePick = arenaMovePick == 1 ? 0 : 1; arenaPickScroll = Vector2.zero; } }),
                Item(30, r => { if (GUI.Button(r, "►", button)) arena.CycleMove(false, 1); }),
                Item(80, r => { if (GUI.Button(r, "DO IT", buttonOn)) arena.Attack(arena.testMove); }),
                Lbl(86, "ON SHIELD"),
                Item(110, r => { if (GUI.Button(r, "SHIELD HIT", button)) arena.ShieldTest("hit"); }),
                Item(124, r => { if (GUI.Button(r, "SHIELD BREAK", button)) arena.ShieldTest("break"); }),
                Item(80, r => { if (GUI.Button(r, "PARRY", button)) arena.ShieldTest("parry"); }),
                Lbl(96, "MOVE ABOUT"),
            };
            foreach (var (label, kind) in new[] { ("JUMP", "jump"), ("DASH", "dash"), ("SPOT DODGE", "dodge"), ("ROLL", "roll"), ("AIR DODGE", "airdodge"), ("LAND", "land") })
                items.Add(Item(label.Length * 9 + 30, r => { if (GUI.Button(r, label, button)) arena.Movement(kind); }));
            items.Add(Item(120, r => { if (GUI.Button(r, arena.stepIn ? "STEP IN: ON" : "STEP IN: OFF", arena.stepIn ? buttonOn : button)) arena.stepIn = !arena.stepIn; }));
            return items;
        }

        List<ArenaItem> ChargeControls(VfxArena arena)
        {
            var moves = arena.ChargeMoves();
            if (moves.Count == 0) return new List<ArenaItem> { Lbl(420, GameData.Character(arena.fighter).name.ToUpper() + " HAS NO MOVE THAT CHARGES") };
            return new List<ArenaItem>
            {
                Lbl(68, "CHARGE"),
                Item(30, r => { if (GUI.Button(r, "◄", button)) arena.CycleMove(true, -1); }),
                Item(104, r => { if (GUI.Button(r, new GUIContent(arena.chargeMove, "Their moves that charge: click to pick one"), arenaMovePick == 2 ? arenaTabOn : arenaTabStyle)) { arenaPicking = -1; arenaMovePick = arenaMovePick == 2 ? 0 : 2; arenaPickScroll = Vector2.zero; } }),
                Item(30, r => { if (GUI.Button(r, "►", button)) arena.CycleMove(true, 1); }),
                Lbl(66, "HOLD AT"),
                Item(170, r => arena.chargeLevel = Mathf.Round(GUI.HorizontalSlider(new Rect(r.x, r.y + 10, r.width, 12), arena.chargeLevel, 0, 1) * 100) / 100),
                Item(48, r => GUI.Label(r, (arena.chargeLevel * 100).ToString("0") + "%", arenaValue)),
                Item(140, r => { if (GUI.Button(r, "START CHARGE", arena.HoldingCharge ? button : buttonOn)) arena.StartCharge(); }),
                Item(110, r =>
                {
                    GUI.enabled = arena.HoldingCharge;
                    if (GUI.Button(r, "RELEASE", arena.HoldingCharge ? buttonOn : button)) arena.ReleaseCharge();
                    GUI.enabled = true;
                }),
                Item(100, r =>
                {
                    GUI.enabled = arena.HoldingCharge;
                    if (GUI.Button(r, "CANCEL", button)) arena.CancelCharge();
                    GUI.enabled = true;
                }),
            };
        }

        static string ChargeLine(VfxArena arena)
        {
            double now = arena.ChargeNow;
            return "REAL CHARGE · " + (now >= 0 ? $"{arena.chargeMove} charging: {now * 100:0}% (HOLD AT moves it; RELEASE lets it go)"
                : arena.HoldingCharge ? $"{arena.chargeMove}: starting..." : "START CHARGE: your fighter starts the move and holds it at HOLD AT; the glints follow what strikes")
                + (arena.lastReal.Length > 0 ? " · last: " + arena.lastReal : "");
        }
    }
}
