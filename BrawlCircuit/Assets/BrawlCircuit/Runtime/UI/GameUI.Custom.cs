// =============================================================================
// GameUI.Custom.cs - CUSTOMIZE: the roster as hexagons down the left, the fighter in their own room (LB / RB, Q / E or a
// mouse drag turn them) over their name, and what can be changed on the right. Only what the game has gets a tab:
//   SKINS    the fighter's look.
//   COLORS   a model's palette skins (models.json "skins"; no tab while a fighter has none). One previews when focused and is
//            kept only by APPLY (PlayerPrefs "bc.cos.<id>.alt", which the character select starts from).
//   EMOTES   the fighter's own taunts, played on the pedestal.
//   PROFILE  the player's banner, icon and title (GameUI.Profile.cs).
// Leaving drops whatever wasn't applied.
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
        const int CustSkins = 0, CustColors = 1, CustEmotes = 2, CustProfile = 3;
        static readonly string[] CustTabs = { "SKINS", "COLORS", "EMOTES", "PROFILE" };
        const float CustX = 1190, CustW = 660; // (the right-hand column)
        static readonly string[] TauntIds = { "tauntUp", "tauntSide", "tauntDown", "tauntLeft" };
        static readonly string[] TauntNames = { "UP TAUNT", "SIDE TAUNT", "DOWN TAUNT", "LEFT TAUNT" };
        int custTab, custPickAlt = -1, custHoverAlt = -1;
        string custPlay; float custPlayAt = -10; // (the emote being shown, and since when)
        float custYaw, custYawVel;
        bool custDrag;
        float custDragX;
        string custYawFor;

        // A fighter's applied colour (0: their own look; n: their model's palette skin n), kept by APPLY.
        static int CustomAlt(string id)
        {
            var prof = PickSkins(id);
            if (prof == null) return 0;
            return Mathf.Clamp(PlayerPrefs.GetInt("bc.cos." + id + ".alt", 0), 0, prof.skins.Count); // (only an open one is ever saved)
        }

        // Leaving CUSTOMIZE: nothing half-chosen stays (the applied colour shows again), the turn goes.
        void LeaveCustom()
        {
            custPickAlt = custHoverAlt = -1;
            custPlay = null;
            ProfCancel();
            custYaw = custYawVel = 0;
            custDrag = false;
            pedestals?.SetYaw(5, 0);
        }

        void DrawHubCustom()
        {
            var roster = HubRoster();
            if (customId == null || !roster.Contains(customId)) customId = roster.Count > 0 ? roster[0] : null;
            if (customId == null) return;
            var def = GameData.Character(customId);
            var prof = PickSkins(customId);
            var tabs = new List<int> { prof != null ? CustColors : CustSkins }; // (a fighter with colours has their own look among them)
            foreach (var tid in TauntIds) if (def?.Move(tid) != null) { tabs.Add(CustEmotes); break; }
            tabs.Add(CustProfile);
            if (!tabs.Contains(custTab)) custTab = tabs[0];
            if (custYawFor != customId) { custYawFor = customId; custYaw = CustFaceYaw(customId); custYawVel = 0; custPickAlt = -1; custPlay = null; }
            if (Event.current.type == EventType.Repaint && hubFocus == null && !hubMouse) hubFocus = "cf" + roster.IndexOf(customId);

            // the room, darker behind the roster and the right-hand column
            HTex(new Rect(0, 112, 420, 870), Grad(A(LNavy, 0.85f), A(LNavy, 0)), Color.white);
            HTex(new Rect(1020, 112, 900, 970), Grad(A(LNavy, 0), A(LNavy, 0.92f)), Color.white);

            // the fighter, turned by LB / RB (Q / E) or a drag, eased; never on its own
            var stage = new Rect(430, 170, 740, 690);
            if (Event.current.type == EventType.Repaint) TurnCustom(stage);
            int applied = CustomAlt(customId), shownAlt = custPickAlt >= 0 ? custPickAlt : custHoverAlt >= 0 ? custHoverAlt : applied;
            LPreview(5, customId, 1, stage, 0, shownAlt);
            pedestals?.SetYaw(5, custYaw); // (after the preview: its pedestal exists by now)
            custHoverAlt = -1;

            CustRoster(roster);
            CustName();
            int tab = TabStrip(new Rect(CustX, 176, CustW, 68), "ctab", tabs, CustTabs, custTab);
            if (tab != custTab) { custTab = tab; custPickAlt = -1; custPlay = null; }
            switch (custTab)
            {
                case CustSkins: CustSkin(); break;
                case CustColors: CustColorGrid(prof, applied); break;
                case CustEmotes: CustEmoteRows(def); break;
                default: DrawProfileTab(new Rect(CustX, 276, CustW, 520)); break;
            }

            // APPLY, where there is something to choose
            if (custTab != CustColors && custTab != CustProfile) return;
            bool can = custTab == CustColors ? custPickAlt >= 0 && custPickAlt != applied : ProfDirty;
            if (!CustApply(can)) return;
            if (custTab == CustProfile)
            {
                ProfApply();
                game.Toast("Profile updated");
            }
            else
            {
                PlayerPrefs.SetInt("bc.cos." + customId + ".alt", custPickAlt);
                PlayerPrefs.Save();
                custPickAlt = -1;
                game.Toast(FighterName(customId) + "'s colour applied");
            }
        }

        // LEFT and RIGHT between the roster and the right-hand column (`to`: where the nearest box would have been): from a
        // fighter to the open tab, and from the column's left edge back to the fighter in the room, never up to the pages.
        int CustAcross(int from, int dx, int to)
        {
            string id = hubSpots[from].id;
            if (IsNavId(id)) return to;
            if (id.StartsWith("cf")) // (the roster's own columns first)
            {
                int beside = hubSpots.FindIndex(s => s.id == "cf" + (int.Parse(id.Substring(2)) + CustPerColumn * dx));
                return beside >= 0 || dx < 0 ? beside : hubSpots.FindIndex(s => s.id == "ctab" + custTab);
            }
            bool inColumn = to >= 0 && !IsNavId(hubSpots[to].id) && !hubSpots[to].id.StartsWith("cf")
                            && hubSpots[to].id.StartsWith("ctab") == id.StartsWith("ctab");
            if (inColumn) return to;
            return dx > 0 ? -1 : hubSpots.FindIndex(s => s.id == "cf" + HubRoster().IndexOf(customId));
        }

        // The roster down the left, in the character select's honeycomb, three columns of up to five: gold round the one in the room,
        // white round the focus. Those two are drawn last, over their neighbours.
        const int CustPerColumn = 5;
        void CustRoster(List<string> roster)
        {
            const float w = 148, h = w * 166f / 192, u = w / 192;
            Rect At(int i) => new Rect(48 + i / CustPerColumn * w * 0.75f, 190 + (i % CustPerColumn + i / CustPerColumn % 2 * 0.5f) * h, w, h);
            for (int i = 0; i < roster.Count; i++)
            {
                // (the middle of the hexagon takes the mouse: that much of each never overlaps another)
                var r = At(i);
                if (HubItem("cf" + i, new Rect(r.x + w * 0.125f, r.y, w * 0.75f, h)) && roster[i] != customId) { customId = roster[i]; HubSfx("menu_select"); }
            }
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < roster.Count; i++)
                {
                    string id = "cf" + i, who = roster[i];
                    bool on = who == customId;
                    float f = LFocusAmt(id);
                    if ((on || HubOn(id)) != (pass == 1)) continue;
                    var r = At(i);
                    var a = Grow(r, 30 * u); // (the pictures' room round the hexagon)
                    ScaledAbout(r.center, (1 + 0.07f * f) * HubSquish(id), () =>
                    {
                        HTex(a, Kit("pick/hex-plate.png"), Color.white);
                        if (on) HTex(a, Kit("pick/hex-lit.png"), A(LAmber, 0.8f));
                        var art = Kit("pick/hex-" + KitId(who) + ".png");
                        if (art != null) HTex(a, art, Color.white);
                        else HTex(new Rect(r.x + r.width * 0.2f, r.y + r.height * 0.1f, r.width * 0.6f, r.height * 0.8f), HubPortrait(who), Color.white, ScaleMode.ScaleToFit);
                        HTex(a, Kit("pick/hex-frame.png"), Color.white);
                        if (on) HTex(a, Kit("pick/hex-ring.png"), LAmber);
                        if (f > 0.01f) ScaledAbout(r.center, on ? 1.1f : 1, () => HTex(a, Kit("pick/hex-ring.png"), A(Color.white, f)));
                    });
                }
        }

        // Whose room this is, under them.
        void CustName()
        {
            var r = new Rect(520, 866, 560, 96);
            Slant(Grow(r, 2), CardLean, A(LCyan, 0.85f));
            Slant(r, CardLean, Hex("#081A33"));
            Slant(new Rect(r.x, r.y, 18, r.height), CardLean, FighterMarks("bcsn", customId, LCyan).stripe);
            // their mastery: the level, and a bar toward the next
            int xp = MasteryOf(customId).xp;
            var lv = new Rect(r.x + 16, r.y - 48, 210, 40);
            var bar = new Rect(lv.xMax + 6, lv.y, r.width - 210 - 22, 40);
            Slant(Grow(lv, 2), CardLean, A(LCyan, 0.7f));
            Slant(lv, CardLean, LAmber);
            FitText(new Rect(lv.x + 10, lv.y, lv.width - 20, lv.height), "MASTERY " + MasteryLevel(xp), 34, TileInk, TextAnchor.MiddleCenter, false);
            Slant(Grow(bar, 2), CardLean, A(LCyan, 0.7f));
            Slant(bar, CardLean, Hex("#081A33"));
            Slant(new Rect(bar.x + 4, bar.y + 12, (bar.width - 8) * MasteryPart(xp), 16), CardLean, LAmber);
            float w = LCalm ? 1 : EaseOutCubic(Mathf.Clamp01(LSwapAge(5) / 0.22f));
            FitText(new Rect(r.x + 40 + 40 * (1 - w), r.y, r.width - 70, r.height), FighterName(customId).ToUpperInvariant(), 84, A(Color.white, w), TextAnchor.MiddleCenter);
        }

        // A row or card's plate: a cyan line, gold and lit when focused.
        void CustPlate(Rect r, float f, float lean)
        {
            Slant(Grow(r, Mathf.Lerp(2, 5, f)), lean, Color.Lerp(A(LCyan, 0.7f), LAmber, f));
            Slant(r, lean, Color.Lerp(Hex("#081A33"), Hex("#134382"), f));
        }

        // A green check: the one in use.
        void CustCheck(Rect r)
        {
            Slant(Grow(r, 2), CardLean, Hex("#081A33"));
            Slant(r, CardLean, HReady);
            float s = r.height * 0.72f;
            HTex(new Rect(r.center.x - s / 2, r.center.y - s / 2, s, s), Bc("Icons/confirm.png"), Color.white, ScaleMode.ScaleToFit);
        }

        void CustSkin()
        {
            const string id = "skin0";
            var r = new Rect(CustX + 40, 292, CustW - 80, 640);
            if (HubItem(id, r)) HubSfx("menu_select", 0.5f);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, HubSquish(id), () =>
            {
                CustPlate(r, f, ResLean);
                Skewed(r, ResLean, () => HTex(r, Kit("vs/panel.png"), Color.Lerp(FighterMarks("bcsn", customId, LCyan).stripe, LCobalt, 0.55f)));
                var foot = new Rect(r.x - (r.height - 96) / 2 * ResLean, r.yMax - 96, r.width, 96);
                var art = Kit("characters/" + KitId(customId) + "-full.png") ?? HubPortrait(customId);
                HTex(new Rect(r.x - 10, r.y + 26, r.width + 20, foot.y - r.y - 20), art, Color.white, ScaleMode.ScaleToFit);
                Slant(foot, ResLean, Hex("#081A33"));
                HText(new Rect(foot.x + 40, foot.y, 330, foot.height), "ORIGINAL", 72, Color.white, TextAnchor.MiddleLeft);
                CustCheck(new Rect(foot.xMax - 130, foot.y + 22, 92, 52));
            });
        }

        void CustColorGrid(View.ModelProfile prof, int applied)
        {
            for (int a = 0; a <= prof.skins.Count && a < 6; a++)
            {
                string pal = a == 0 ? prof.skinDefault ?? "ORIGINAL" : prof.skins[a - 1].name, id = "col" + a;
                var r = new Rect(CustX + 14 + a % 3 * 220, 286 + a / 3 * 270, 200, 244);
                bool press = HubItem(id, r), chosen = (custPickAlt >= 0 ? custPickAlt : applied) == a;
                float f = LFocusAmt(id);
                var pic = Kit("icons/stock-" + KitId(customId) + "-" + LookFile(pal) + ".png") ?? HubPortrait(customId);
                bool open = LookOpen(customId, a);
                int level = LookLevel(prof, a);
                ScaledAbout(r.center, Mathf.Lerp(1, LFocusScale, f) * HubSquish(id), () =>
                {
                    CustPlate(r, f, ResLean);
                    HTex(new Rect(r.x + 14, r.y + 14, r.width - 28, r.height - 82), pic, open ? Color.white : new Color(0.16f, 0.2f, 0.3f, 1), ScaleMode.ScaleToFit);
                    if (!open) HText(new Rect(r.x, r.y + 60, r.width, 70), "LEVEL " + level, 50, LAmber);
                    var foot = new Rect(r.x - (r.height - 58) / 2 * ResLean, r.yMax - 58, r.width, 58);
                    Slant(foot, ResLean, chosen ? LAmber : Hex("#0D2547"));
                    FitText(new Rect(foot.x + 12, foot.y, foot.width - 24, foot.height), pal.ToUpperInvariant(), 38, chosen ? TileInk : Color.white, TextAnchor.MiddleCenter, !chosen);
                    if (applied == a) CustCheck(new Rect(r.xMax - 52, r.y + 10, 50, 34));
                });
                if (press) { if (open) custPickAlt = a; HubSfx(open ? "menu_select" : "error"); }
                if (HubOn(id)) custHoverAlt = a;
            }
        }

        // The fighter's taunts: A plays one on the pedestal, a gold line running along its row for as long as it lasts.
        void CustEmoteRows(CharacterDef def)
        {
            float y = 286;
            for (int k = 0; k < TauntIds.Length; k++)
            {
                var move = def?.Move(TauntIds[k]);
                if (move == null) continue;
                string id = "emote" + k;
                var r = new Rect(CustX + 10, y, CustW - 20, 112);
                y += 132;
                bool press = HubItem(id, r);
                float f = LFocusAmt(id), at = custPlay == TauntIds[k] ? (Time.unscaledTime - custPlayAt) * 60 / Mathf.Max(1, move.total) : 9;
                bool playing = at < 1;
                ScaledAbout(r.center, Mathf.Lerp(1, 1.02f, f) * HubSquish(id), () =>
                {
                    CustPlate(r, f, CardLean);
                    var block = new Rect(r.x, r.y, 124, r.height);
                    Slant(block, CardLean, playing || f > 0.5f ? LAmber : LCobalt);
                    HTex(new Rect(block.center.x - 30, block.center.y - 30, 60, 60), Bc("Icons/play.png"), playing || f > 0.5f ? TileInk : Color.white, ScaleMode.ScaleToFit);
                    HText(new Rect(r.x + 160, r.y, r.width - 180, r.height), TauntNames[k], 60, Color.white, TextAnchor.MiddleLeft);
                    if (playing)
                    {
                        // (along the row's foot, where the slant puts it)
                        float x0 = r.x + 124 - (r.height - 8) / 2 * CardLean;
                        Slant(new Rect(x0, r.yMax - 8, (r.width - 124) * at, 8), CardLean, LAmber);
                    }
                });
                if (press && pedestals != null && pedestals.Play(5, TauntIds[k])) { custPlay = TauntIds[k]; custPlayAt = Time.unscaledTime; HubSfx("menu_select"); }
            }
        }

        // APPLY, gold once something has changed; until then it says so quietly and does nothing.
        bool CustApply(bool can)
        {
            const string id = "apply";
            var r = new Rect(CustX + 10, 846, CustW - 20, 104);
            if (!can)
            {
                if (hubFocus == id) hubFocus = custTab == CustProfile ? "prof2" : "col" + CustomAlt(customId); // (just applied: back to the choices)
                Slant(Grow(r, 2), CardLean, A(HMuted, 0.6f));
                Slant(r, CardLean, Hex("#081A33"));
                HText(r, "APPLIED", 56, HSilver);
                return false;
            }
            bool press = HubItem(id, r);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.03f, f) * HubSquish(id), () =>
            {
                Slant(Grow(r, Mathf.Lerp(2, 6, f)), CardLean, Color.white);
                Slant(r, CardLean, LAmber);
                LGlintBar(r, f > 0.5f ? LGlint(id) : Mathf.Repeat(Time.unscaledTime, LIdlePulse * 2) / 0.6f, CardLean, 0.4f);
                HText(r, "APPLY", 80, TileInk, TextAnchor.MiddleCenter, false);
            });
            if (press) HubSfx("menu_select");
            return press;
        }

        // CUSTOMIZE's turn: LB / RB or the right stick (Q / E on the keyboard) spin the fighter, a mouse drag over them
        // turns them by hand (nothing turns them on its own); the speed eases in and out.
        // The turn that has a fighter face the customize camera when they come on (0 left them showing their back).
        // The fighters' own rooms open the other way from the arena: whoever has none stands in the arena, half a turn round.
        static float CustFaceYaw(string id) => string.IsNullOrEmpty(View.MenuEnvironments.For(id)?.room) ? 20 : -160;

        void TurnCustom(Rect stage)
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime), want = 0;
            foreach (var d in Controllers.Pads())
            {
                // LB / RB (any controller: Controllers.ShoulderHeld), the right stick
                if (Controllers.ShoulderHeld(d, -1)) want -= 1;
                if (Controllers.ShoulderHeld(d, 1)) want += 1;
                float rx = Controllers.StickValue(d, "rightStick").x;
                if (Mathf.Abs(rx) > 0.2f) want += rx;
            }
            var kb = Keyboard.current;
            if (kb != null) { if (kb.qKey.isPressed) want -= 1; if (kb.eKey.isPressed) want += 1; }
            want = Mathf.Clamp(want, -1, 1) * 200;
            var mouse = Mouse.current;
            var mp = Event.current.mousePosition;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && stage.Contains(mp)) { custDrag = true; custDragX = mp.x; }
            if (custDrag && (mouse == null || !mouse.leftButton.isPressed)) custDrag = false;
            if (custDrag)
            {
                custYaw += (mp.x - custDragX) * 0.5f;
                custDragX = mp.x;
                custYawVel = 0;
                return;
            }
            custYawVel = LCalm ? want : Mathf.MoveTowards(custYawVel, want, 900 * dt);
            custYaw = Mathf.Repeat(custYaw + custYawVel * dt + 180, 360) - 180;
        }
    }
}
