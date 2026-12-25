// =============================================================================
// GameUI.Rules.cs - the GAME RULES screen (SETTINGS > GAME RULES, or the RULES plate on the fighter select's footer) and
// the rules' part of the footer.
//   * Opened from the fighter select, the settings panel and the rules panel open over it (dimmed, its hands put away),
//     not back on the title art.
//   * RULE SET: the named rule sets (RulePresets.cs): ◀ ▶ pick the one in use, NEW copies it, DELETE removes it, the NAME
//     box renames it (typed with the keyboard).
//   * Its rules, a row each: BATTLE (STOCK / TIME), STOCKS, TIME LIMIT, SURGE METER, SURGE SPEED, LAUNCH RATE, MOVEMENT, HAZARDS. A
//     controller's left / right (or the row's ◀ ▶) change the focused row, A steps it on; what the row does shows under
//     them. Every change is saved at once and is what the next match plays by.
//   * The footer: STOCK (the circles) or, in a time battle, TIME (◀ 3:00 ▶), ZL / ZR either way; then the RULES plate:
//     the rule set's name and what it plays (click it, or a hand + A, for this screen).
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        Screen rulesBack = Screen.Settings;              // where the rules screen's BACK goes (the settings panel, or the select)
        bool selectUnder;                                 // the fighter select drawn under a panel (DrawUnder): no hands, no banner
        bool rulesTyping;                                 // the NAME box has the keyboard (its keys aren't menu keys meanwhile)
        readonly List<(Rect r, Action<int, bool> step, string help)> rulesRows = new List<(Rect, Action<int, bool>, string)>();
        GUIStyle rulesLabel, rulesValue, rulesValueOff, rulesHelp, rulesName;

        void OpenRules(Screen back)
        {
            rulesBack = back;
            screen = Screen.Rules;
            navFocus = null;
            rulesTyping = false;
        }

        // The screen under a panel opened from `home`: the fighter select as it was (drawn, not used), or the title art.
        void DrawUnder(float w, float h, Screen home)
        {
            if (home != Screen.Select)
            {
                DrawTitleArt(w, h, 0.55f);
                return;
            }
            if (Event.current.type == EventType.Repaint) // (only drawn: none of its buttons take a click or a hand)
            {
                selectUnder = true;
                SelectBackdrop(w, h);
                DrawSelect(w, h);
                selectUnder = false;
            }
            Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.06f, 0.62f), false);
        }

        // From GameLoop.Update (via StartPressedOnPad) while the rules screen is up.
        void TickRules()
        {
            if (rulesTyping) return; // (Enter / Esc in the box hand the keys back: DrawRules)
            var (dir, confirm, back) = MenuInputAll();
            if (back)
            {
                screen = rulesBack;
                navFocus = null;
                return;
            }
            // on a row, left / right change it (up / down still move between the rows)
            if (dir.x != 0 && navShown && navFocus.HasValue)
                foreach (var row in rulesRows)
                    if (SameRect(row.r, navFocus.Value))
                    {
                        row.step(dir.x, false);
                        game.PlayUi("ui/menu_move", 0.35f);
                        dir.x = 0;
                        break;
                    }
            NavTick(dir, confirm);
        }

        // A rule changed: kept, and the one the next match plays by.
        static void RulesChanged()
        {
            RulePresets.Current.Clamp();
            RulePresets.Save();
        }

        static int Step(int v, int dir, int lo, int hi, bool wrap) => wrap ? lo + ((v - lo + dir) % (hi - lo + 1) + (hi - lo + 1)) % (hi - lo + 1) : Mathf.Clamp(v + dir, lo, hi);

        void DrawRules(float w, float h)
        {
            DrawUnder(w, h, rulesBack == Screen.Settings ? settingsHome : rulesBack);
            SelStyles();
            var e = Event.current;
            if (e.type == EventType.Repaint) rulesRows.Clear();
            var rules = RulePresets.Current;
            rulesLabel ??= new GUIStyle(h2) { fontSize = 17, alignment = TextAnchor.MiddleLeft };
            rulesValue ??= new GUIStyle(h2) { fontSize = 19, alignment = TextAnchor.MiddleCenter, normal = { textColor = Sun } };
            rulesValueOff ??= new GUIStyle(rulesValue) { normal = { textColor = new Color(0.5f, 0.55f, 0.66f) } };
            rulesHelp ??= new GUIStyle(small) { fontSize = 13, wordWrap = true, alignment = TextAnchor.UpperLeft, normal = { textColor = new Color(0.86f, 0.9f, 1f) } };
            rulesName ??= new GUIStyle(GUI.skin.textField) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
            settingsHead ??= new GUIStyle(title) { fontSize = 40, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleLeft };

            var r = new Rect(w / 2 - 330, h / 2 - 356, 660, 708);
            var nameR = new Rect(r.x + 98, r.y + 150, 250, 34);
            // a click anywhere off the NAME box: done typing (before any button takes the click)
            if (rulesTyping && e.type == EventType.MouseDown && !nameR.Contains(e.mousePosition)) GUI.FocusControl(null);
            Fill(new Rect(r.x + 6, r.y + 8, r.width, r.height), new Color(0, 0, 0, 0.5f));
            Fill(r, Cream);
            Frame(r, new Color(Neon.r, Neon.g, Neon.b, 0.8f), 2);
            OutlinedText(new Rect(r.x + 28, r.y + 14, 400, 60), "GAME RULES", settingsHead, Color.white, 2);
            Fill(new Rect(r.x + 28, r.y + 76, 26, 4), Accent, false);
            Fill(new Rect(r.x + 58, r.y + 77, r.width - 90, 2), new Color(Neon.r, Neon.g, Neon.b, 0.8f), false);
            if (NavButton(new Rect(r.xMax - 212, r.y + 22, 184, 40), BackLabel(), button)) { screen = rulesBack; navFocus = null; return; }

            float x = r.x + 28, rw = r.width - 56, y = r.y + 94;
            string hover = null;
            // the rule sets: which is in use, its name, a new one, delete it
            hover = RuleRow(new Rect(x, y, rw, 46), "RULE SET", rules.name, true, (d, wrap) => RulePresets.Pick(RulePresets.CurrentIndex + d),
                            "Which rules the next match plays by. NEW copies this rule set; type in NAME to rename it.") ?? hover;
            y += 56;
            GUI.Label(new Rect(x, y, 70, 34), "NAME", rulesLabel);
            // (Enter or Esc in the box: done typing)
            if (rulesTyping && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Escape))
            {
                GUI.FocusControl(null);
                e.Use();
            }
            GUI.SetNextControlName("rulesName");
            string typed = GUI.TextField(nameR, rules.name, 12, rulesName);
            if (typed != rules.name) RulePresets.Rename(typed);
            if (e.type == EventType.Repaint) rulesTyping = GUI.GetNameOfFocusedControl() == "rulesName";
            if (NavButton(new Rect(x + 336, y, 130, 34), "+ NEW", button)) RulePresets.AddCopy();
            GUI.enabled = RulePresets.All.Count > 1;
            if (NavButton(new Rect(x + 476, y, rw - 476, 34), "DELETE", button)) RulePresets.DeleteCurrent();
            GUI.enabled = true;
            y += 48;
            Fill(new Rect(x, y, rw, 2), new Color(Neon.r, Neon.g, Neon.b, 0.35f), false);
            y += 12;

            // the rules
            var battle = new Rect(x, y, rw, 38);
            NavDefault(battle);
            hover = RuleRow(battle, "BATTLE", rules.timed ? "TIME" : "STOCK", true, (d, wrap) =>
            {
                rules.timed = !rules.timed;
                rules.minutes = rules.timed ? Mathf.Max(rules.minutes, 3) : 0; // (a time battle needs a clock; a stock one starts with none)
            }, "STOCK: lose every stock and you're out; the last one standing wins.\nTIME: falls cost nothing; the most KOs when time runs out wins.") ?? hover;
            y += 42;
            hover = RuleRow(new Rect(x, y, rw, 38), "STOCKS", rules.timed ? "—" : rules.stocks.ToString(), !rules.timed,
                            (d, wrap) => rules.stocks = Step(rules.stocks, d, 1, MatchRules.MaxStocks, wrap),
                            "How many stocks everyone starts a stock battle with.") ?? hover;
            y += 42;
            hover = RuleRow(new Rect(x, y, rw, 38), "TIME LIMIT", MatchRules.TimeText(rules.minutes), true,
                            (d, wrap) => rules.minutes = Step(rules.minutes, d, rules.timed ? 1 : 0, MatchRules.MaxMinutes, wrap),
                            "TIME battle: how long it lasts. STOCK battle: NONE, or when time runs out the most stocks left wins.\nA tie when time runs out goes to Sudden Death: one stock each, at 300%.") ?? hover;
            y += 42;
            hover = RuleRow(new Rect(x, y, rw, 38), "SURGE METER", rules.surge ? "ON" : "OFF", true, (d, wrap) => rules.surge = !rules.surge,
                            "A meter under each fighter's portrait: it fills as they land hits, and a little as they are hit.\nIts three bars pay for power moves (METER MODE).") ?? hover;
            y += 42;
            hover = RuleRow(new Rect(x, y, rw, 38), "SURGE SPEED", MatchRules.SurgeSpeedNames[rules.surgeSpeed], rules.surge,
                            (d, wrap) => rules.surgeSpeed = Step(rules.surgeSpeed, d, 0, MatchRules.SurgeSpeedNames.Length - 1, wrap),
                            "How fast the Surge Meter fills: SLOW (half), NORMAL, FAST (twice as fast).") ?? hover;
            y += 42;
            hover = RuleRow(new Rect(x, y, rw, 38), "METER MODE", MatchRules.MeterModeNames[rules.meterMode], rules.surge,
                            (d, wrap) => rules.meterMode = Step(rules.meterMode, d, 0, MatchRules.MeterModeNames.Length - 1, wrap),
                            "What the Surge Meter's bars buy.\nCLASSIC (both bumpers): 1 bar amplifies a special, full is the CIRCUIT BREAKER or a combo break.\nSUPERS (right trigger + A): 1 bar is SUPER 1, 2 bars SUPER 2, full the ULTIMATE.") ?? hover;
            y += 42;
            hover = RuleRow(new Rect(x, y, rw, 38), "LAUNCH RATE", rules.LaunchRate.ToString("0.0") + "x", true,
                            (d, wrap) => rules.launchTenths = Step(rules.launchTenths, d, MatchRules.MinLaunch, MatchRules.MaxLaunch, wrap),
                            "How far every hit sends fighters flying (1.0x: as normal). Higher: earlier KOs.") ?? hover;
            y += 42;
            hover = RuleRow(new Rect(x, y, rw, 38), "MOVEMENT", rules.MovementName, true,
                            (d, wrap) => rules.movement = Step(rules.movement, d, 0, Sim.MovementFeel.Presets.Count - 1, wrap),
                            "How everyone moves and hits. SNAP: jumps leap off the floor, hang, then drop; a short hop is a quick tap of jump." + "\n" + "FLOW: more steering in the air. FAST: quicker still. CLASSIC: the old, floatier feel. HALFWAY: in between.") ?? hover;
            y += 42;
            hover = RuleRow(new Rect(x, y, rw, 38), "HAZARDS", rules.hazards ? "ON" : "OFF", true, (d, wrap) => rules.hazards = !rules.hazards,
                            "Every so often the stage strikes: a drone, a falling crate, a wave. A warning always comes first.") ?? hover;
            y += 42;
            hover = RuleRow(new Rect(x, y, rw, 38), "ITEMS", MatchRules.ItemNames[rules.items], true, (d, wrap) => rules.items = Step(rules.items, d, 0, MatchRules.ItemNames.Length - 1, wrap),
                            "Things drop in to eat, wear or throw. Attack picks one up and throws it, Grab puts it down.") ?? hover;
            y += 46;
            GUI.Label(new Rect(x, y, rw, r.yMax - y - 8), hover ?? "Point at a rule to see what it does. Changes are kept, and the next match plays by them.", rulesHelp);
            Hints(r.yMax + 14, w / 2, ("A", "Change"), ("◄ ►", "Change"), ("D-PAD", "Move"), ("B", "Back"));
        }

        // One rule's row: its name on the left, ◀ value ▶ on the right. The row is a NavButton (A steps it on, wrapping);
        // its arrows (drawn first, so they take the click) step it either way. Off: dimmed and unchangeable. Returns its
        // help when it's pointed at or focused.
        string RuleRow(Rect row, string name, string value, bool on, Action<int, bool> step, string help)
        {
            var e = Event.current;
            Action<int, bool> change = (d, wrap) =>
            {
                if (!on) return;
                step(d, wrap);
                RulesChanged();
            };
            if (e.type == EventType.Repaint) rulesRows.Add((row, change, help));
            const float valueW = 220;
            var left = new Rect(row.xMax - valueW - 8, row.y, 36, row.height);
            var right = new Rect(row.xMax - 44, row.y, 36, row.height);
            if (GUI.Button(left, "", flat)) { change(-1, false); HubSfx("slide", 0.7f); }
            if (GUI.Button(right, "", flat)) { change(1, false); HubSfx("slide", 0.7f); }
            if (NavButton(row, "", button)) change(1, true);
            bool hot = row.Contains(e.mousePosition) || (navShown && navFocus.HasValue && SameRect(navFocus.Value, row));
            var dim = new Color(0.5f, 0.55f, 0.66f);
            GUI.Label(new Rect(row.x + 16, row.y, row.width - valueW - 24, row.height), name, rulesLabel);
            if (on)
            {
                Chevron(left.center, -1, 9, left.Contains(e.mousePosition) ? Sun : SelEdge, 2.5f);
                Chevron(right.center, 1, 9, right.Contains(e.mousePosition) ? Sun : SelEdge, 2.5f);
            }
            GUI.Label(new Rect(left.xMax, row.y, right.x - left.xMax, row.height), value, on ? rulesValue : rulesValueOff);
            if (!on) Fill(row, new Color(0.02f, 0.03f, 0.08f, 0.35f));
            return hot ? help : null;
        }

        // The footer's rules (DrawSelect): STOCK (or TIME in a time battle) at x, then the RULES plate.
        GUIStyle footRuleName, footRuleSum, footTime;
        void DrawRulesFooter(float x, float fy)
        {
            var e = Event.current;
            var rules = RulePresets.Current;
            if (rules.timed)
            {
                LeanText(new Rect(x + 2, fy - 12, 160, 30), "TIME", selFooter, Color.white);
                LookArrow(new Rect(x, fy + 18, 40, 40), -1, () => StepFooter(-1));
                var tr = new Rect(x + 44, fy + 18, 122, 40);
                Plate(tr, SelNavy, SelEdge, 2, 0.15f);
                footTime ??= new GUIStyle(selFooter) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
                LeanText(tr, MatchRules.TimeText(rules.minutes), footTime, Color.white, 1);
                LookArrow(new Rect(x + 170, fy + 18, 40, 40), 1, () => StepFooter(1));
                HintAt(x + 2, fy + 64, "ZL/ZR", "Time");
            }
            else
            {
                LeanText(new Rect(x + 2, fy - 12, 160, 30), "STOCK", selFooter, Color.white);
                // 1 to 5 (more from the GAME RULES: the last circle shows them)
                for (int k = 1; k <= 5; k++)
                {
                    int stocks = k;
                    var kr = new Rect(x + (k - 1) * 42, fy + 18, 38, 38);
                    HotButton(kr, "", flat, () => { rules.stocks = stocks; RulesChanged(); });
                    bool on = rules.stocks == k || (k == 5 && rules.stocks > 5), kHot = kr.Contains(e.mousePosition) || HandOver(kr, out _);
                    Circle(kr.center, 19, kHot ? Sun : on ? new Color(0.45f, 0.75f, 1f) : SelEdge);
                    Circle(kr.center, 16.5f, on ? new Color(0.12f, 0.4f, 0.95f) : new Color(0.04f, 0.07f, 0.16f));
                    LeanText(kr, (k == 5 && rules.stocks > 5 ? rules.stocks : k).ToString(), selStock, Color.white, 1);
                }
                HintAt(x + 2, fy + 64, "ZL/ZR", "Stock");
            }
            // RULES: the rule set in use and what it plays; it opens the GAME RULES
            float rx = x + 236;
            LeanText(new Rect(rx + 2, fy - 12, 160, 30), "RULES", selFooter, Color.white);
            var pr = new Rect(rx, fy + 18, 250, 40);
            HotButton(pr, "", flat, () => OpenRules(Screen.Select));
            bool hot = pr.Contains(e.mousePosition) || HandOver(pr, out _);
            Plate(pr, SelNavy, hot ? Sun : SelEdge, hot ? 3 : 2, 0.15f);
            footRuleName ??= new GUIStyle(selFooter) { fontSize = 17, alignment = TextAnchor.UpperCenter };
            footRuleSum ??= new GUIStyle(small) { fontSize = 11, alignment = TextAnchor.LowerCenter, wordWrap = false, clipping = TextClipping.Clip, normal = { textColor = Sun } };
            FitLeanText(new Rect(pr.x + 10, pr.y + 1, pr.width - 20, 22), rules.name, footRuleName, Color.white, 1);
            GUI.Label(new Rect(pr.x + 10, pr.y + 18, pr.width - 20, 20), rules.Summary, footRuleSum);
        }

        // ZL / ZR (and the footer's arrows): the stocks, or a time battle's time.
        void StepFooter(int dir)
        {
            var rules = RulePresets.Current;
            if (rules.timed) rules.minutes = Mathf.Clamp(rules.minutes + dir, 1, MatchRules.MaxMinutes);
            else rules.stocks = Mathf.Clamp(rules.stocks + dir, 1, MatchRules.MaxStocks);
            RulesChanged();
        }
    }
}
