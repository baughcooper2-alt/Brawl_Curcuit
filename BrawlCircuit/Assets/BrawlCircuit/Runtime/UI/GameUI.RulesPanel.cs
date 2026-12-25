// =============================================================================
// GameUI.RulesPanel.cs - the match's rules in the broadcast look, in two places with the same rows:
//   * LOCAL PLAY: over the character select once everyone's ready (the stage card's RULES plate, RB or R): the rule set in
//     use (RulePresets.Current), which the next match plays by. NEW SET copies it, DELETE SET (pressed twice) removes it.
//   * ONLINE > PREFERRED RULES: the rules this player would like online (RulePresets.Online), apart from the local ones.
// Every change is kept at once. A rule that does nothing with the others as they are (stocks in a time battle, the meter's
// speed with it off) is dimmed and takes no focus.
// =============================================================================
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        bool pickRules, pickRulesClick; // the rules are open over the character select; the stage card's RULES was clicked
        bool rulesSure;                 // DELETE SET was pressed once
        int onlineTab;
        static readonly int[] OnlineTabIds = { 0, 1 };
        static readonly string[] OnlineTabs = { "FIND MATCH", "PREFERRED RULES" };

        // R on the keyboard, RB on a controller (its colour button does nothing once ready).
        static bool RulesPressed(PickHand h) =>
            h.pad != null ? GameInput.Controllers.PollMenu(h.pad).stageNext
                          : UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.rKey.wasPressedThisFrame;

        void OpenPickRules()
        {
            foreach (var m in tagMenus) if (m.open) return; // (someone is choosing a name)
            pickRules = true;
            rulesSure = false;
            hubFocus = "ruBATTLE";
            hubPress = hubSideId = null;
            hubHover = null;
            hubSpots.Clear();
            HubSfx("menu_select");
        }

        void ClosePickRules()
        {
            pickRules = false;
            hubFocus = hubPress = hubSideId = hubHover = null;
            hubSpots.Clear();
        }

        // The rules, a row each from `at` down, `step` apart. True: one was changed (clamped, not yet saved).
        bool RuleRows(MatchRules r, Rect at, float step, out string help)
        {
            bool changed = false;
            string says = null;
            int Row(string name, string value, string what, bool on = true, int toggle = -1)
            {
                var b = at;
                at.y += step;
                if (!on)
                {
                    // (as a row is laid out, with no edge and its type faint)
                    int size = Mathf.RoundToInt(Mathf.Clamp(b.height * 0.6f, 32, 50));
                    Slant(b, CardLean, A(Hex("#0D2547"), 0.45f));
                    HText(new Rect(b.x + 34, b.y, 480, b.height), name, size, A(HMuted, 0.6f), TextAnchor.MiddleLeft, false);
                    HText(new Rect(b.xMax - 466, b.y, 440, b.height), "-", size, A(HMuted, 0.6f), TextAnchor.MiddleCenter, false);
                    return 0;
                }
                int d = SettingRow("ru" + name, b, null, name, value, toggle);
                if (HubOn("ru" + name)) says = what;
                changed |= d != 0;
                return d;
            }

            if (Row("BATTLE", r.timed ? "TIME" : "STOCK", r.timed ? "Most KOs when time runs out wins." : "Lose every stock and you're out. Last one standing wins.") != 0)
            {
                r.timed = !r.timed;
                r.minutes = r.timed ? Mathf.Max(r.minutes, 3) : 0; // (a time battle needs a clock; a stock one starts with none)
            }
            r.stocks = Step(r.stocks, Row("STOCKS", r.stocks.ToString(), "Lives each fighter starts with.", !r.timed), 1, MatchRules.MaxStocks, true);
            r.minutes = Step(r.minutes, Row("TIME LIMIT", MatchRules.TimeText(r.minutes), "A tie when time runs out goes to Sudden Death."), r.timed ? 1 : 0, MatchRules.MaxMinutes, true);
            if (Row("SURGE METER", OnOff(r.surge), "Fills as you land hits, and pays for power moves.", true, r.surge ? 1 : 0) != 0) r.surge = !r.surge;
            r.surgeSpeed = Step(r.surgeSpeed, Row("SURGE SPEED", MatchRules.SurgeSpeedNames[r.surgeSpeed], "How fast the Surge Meter fills.", r.surge), 0, MatchRules.SurgeSpeedNames.Length - 1, true);
            r.meterMode = Step(r.meterMode, Row("METER MODE", MatchRules.MeterModeNames[r.meterMode],
                r.Supers ? "Right trigger + A plays the best super you have filled." : "Spend the meter on stronger specials, combo breaks and the Circuit Breaker.", r.surge), 0, MatchRules.MeterModeNames.Length - 1, true);
            r.launchTenths = Step(r.launchTenths, Row("LAUNCH RATE", r.LaunchRate.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "x", "How far hits send fighters flying. Higher means earlier KOs."), MatchRules.MinLaunch, MatchRules.MaxLaunch, true);
            r.movement = Step(r.movement, Row("MOVEMENT", r.MovementName, "How everyone runs, jumps and falls."), 0, Sim.MovementFeel.Presets.Count - 1, true);
            if (Row("HAZARDS", OnOff(r.hazards), "Every so often the stage strikes. A warning always comes first.", true, r.hazards ? 1 : 0) != 0) r.hazards = !r.hazards;
            r.items = Step(r.items, Row("ITEMS", MatchRules.ItemNames[r.items], "Things drop in to eat, wear or throw."), 0, MatchRules.ItemNames.Length - 1, true);
            if (changed) r.Clamp();
            help = says;
            return changed;
        }

        // A slanted button of the rules' (gold: the main one).
        bool RulesButton(string id, Rect b, string text, bool gold = false)
        {
            bool press = HubItem(id, b);
            float f = LFocusAmt(id);
            ScaledAbout(b.center, Mathf.Lerp(1, 1.03f, f) * HubSquish(id), () =>
            {
                if (gold) { Slant(Grow(b, Mathf.Lerp(2, 5, f)), CardLean, Color.white); Slant(b, CardLean, LAmber); }
                else CustPlate(b, f, CardLean);
                FitText(new Rect(b.x + 24, b.y, b.width - 48, b.height), text, 40, gold ? TileInk : Color.white, TextAnchor.MiddleCenter, !gold);
            });
            return press;
        }

        // Over the character select.
        void DrawPickRules()
        {
            HTex(new Rect(-2000, -2000, 5920, 5080), Tex(Color.white), new Color(0, 0.02f, 0.07f, 0.72f));
            var p = new Rect(420, 122, 1080, 862);
            HTex(new Rect(p.x + 8, p.y + 10, p.width, p.height), Tex(Color.white), new Color(0, 0, 0, 0.4f));
            HTex(p, Tex(Color.white), A(LNavy, 0.98f));
            Border(p, LAmber, 3);
            HText(new Rect(p.x + 40, p.y + 10, 500, 66), "RULES", 56, LAmber, TextAnchor.MiddleLeft);

            const float step = 55;
            var row = new Rect(p.x + 40, p.y + 78, p.width - 80, 48);
            int d = SettingRow("ruSET", row, null, "RULE SET", RulePresets.Current.name);
            if (d != 0) RulePresets.Pick(RulePresets.CurrentIndex + d);
            string help = HubOn("ruSET") ? "Changes are kept in the set you pick." : null;
            row.y += step;
            if (RuleRows(RulePresets.Current, row, step, out var says)) RulePresets.Save();
            HBody(new Rect(row.x, p.yMax - 126, row.width, 36), says ?? help, 26, LCyan);

            float by = p.yMax - 86, bw = (row.width - 40) / 3;
            if (RulesButton("ruNew", new Rect(row.x, by, bw, 66), "NEW SET")) { RulePresets.AddCopy(); HubSfx("menu_select"); }
            if (!HubOn("ruDelete")) rulesSure = false;
            if (RulePresets.All.Count > 1 && RulesButton("ruDelete", new Rect(row.x + bw + 20, by, bw, 66), rulesSure ? "DELETE? PRESS AGAIN" : "DELETE SET"))
            {
                if (rulesSure) RulePresets.DeleteCurrent();
                rulesSure = !rulesSure;
                HubSfx(rulesSure ? "menu_select" : "menu_back");
            }
            if (RulesButton("ruDone", new Rect(row.x + (bw + 20) * 2, by, bw, 66), "DONE", true)) { HubSfx("menu_back"); ClosePickRules(); }
        }

        // ONLINE > PREFERRED RULES.
        void DrawOnlineRules()
        {
            var row = new Rect(PageX + 10, 262, PageW - 20, 50);
            if (RuleRows(RulePresets.Online, row, 58, out var help)) RulePresets.SaveOnline();
            if (RulesButton("ruReset", new Rect(PageX + PageW - 330, 862, 310, 66), "RESET"))
            {
                RulePresets.ResetOnline();
                HubSfx("menu_select");
            }
            HBody(new Rect(PageX + 24, 862, 690, 66), help, 26, LCyan, TextAnchor.MiddleLeft);
        }
    }
}
