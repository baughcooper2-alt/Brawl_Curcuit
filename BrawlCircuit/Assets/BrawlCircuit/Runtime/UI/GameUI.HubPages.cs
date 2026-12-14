// =============================================================================
// GameUI.HubPages.cs - the main menu's pages, from the owner's UI kit (GameUI.Hub.cs has the kit and the focus rules):
//   PLAY       BRAWL (the character select) / STORY (coming soon)
//   ONLINE     SOLO / TEAMS / SQUADS / TEAM SQUADS and FIND MATCH (online play is coming soon: FIND MATCH says so)
//   CUSTOMIZE  the roster, the fighter in 3D on the pedestal; APPEARANCE / OUTFIT / COLORS shown greyed (not built yet)
//   SETTINGS   GRAPHICS (the main options, the match HUD's network, MORE OPTIONS for the full list), AUDIO (the
//              volumes), CONTROLS (the button mapping screen)
//   STATS      player 1's matches, wins, win rate, KOs, recent matches and most played fighter, by mode
//   TRAINING   DUMMY MODE (the character select, then a match against a standing dummy) / HOME-RUN (coming soon)
// Rectangles are the kit's screen-layouts.json (1920 x 1080).
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        void Soon(string what) => game.Toast(what + " is coming soon");

        // A mode card (PLAY, TRAINING): the art in its window (cut to it by the installer), the frame for its state, the
        // icon and the live label and line in its strip.
        bool HubCard(string id, Rect r, string art, string icon, string name, string line, bool soon = false)
        {
            bool press = HubItem(id, r);
            bool on = HubOn(id);
            float squish = HubSquish(id);
            ScaledAbout(r.center, (on ? 1.025f : 1) * squish, () =>
            {
                HTex(r, Kit("card-art/" + art + ".png"), Color.white);
                float u = r.width / 960f;
                var window = new Rect(r.x + 22 * u, r.y + 22 * u, 916 * u, 438 * u);
                if (soon)
                {
                    HTex(window, Tex(Color.white), new Color(0, 0.03f, 0.1f, 0.5f));
                    var tag = new Rect(window.center.x - 190, window.center.y - 50, 380, 100);
                    KitSlice(tag, "button-small-primary", 0.6f);
                    HText(tag, "COMING SOON", 50, HNavy, TextAnchor.MiddleCenter, false);
                }
                KitDraw(r, "mode-card-" + (squish < 0.995f ? "pressed" : on ? "focused" : "idle"));
                var strip = new Rect(r.x + 22 * u, r.y + 460 * u, 916 * u, 158 * u);
                HTex(new Rect(strip.x + 30, strip.y + 18, 80, 80), KitIcon(icon), Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(strip.x + 130, strip.y + 2, strip.width - 160, 84), name, 76, Color.white, TextAnchor.MiddleLeft);
                HBody(new Rect(strip.x + 132, strip.y + 74, strip.width - 160, 40), line, 30, HSilver, TextAnchor.MiddleLeft);
            });
            if (press) HubSfx("menu_select");
            return press;
        }

        // The gold call-to-action under the focused card.
        void HubCta(Rect card, string text)
        {
            var r = new Rect(card.center.x - 220, card.yMax + 30, 440, 100);
            KitSlice(r, "button-small-primary", 0.7f);
            HText(r, text, 50, HNavy, TextAnchor.MiddleCenter, false);
        }

        // ---------------------------------------------------------------- PLAY

        void DrawHubPlay()
        {
            var brawl = new Rect(200, 250, 700, 467);
            var story = new Rect(1020, 250, 700, 467);
            if (HubCard("brawl", brawl, "brawl", "brawl", "BRAWL", "Local battles. Your rules.")) OpenPick(false, Screen.HubPlay);
            if (HubCard("story", story, "story", "story", "STORY", "Fight your way through the league.", true)) Soon("Story mode");
            if (HubOn("brawl")) HubCta(brawl, "SELECT MODE");
        }

        // ---------------------------------------------------------------- ONLINE

        int onlineMode;
        static readonly string[] OnlineModes = { "SOLO", "TEAMS", "SQUADS", "TEAM SQUADS" };
        static readonly string[] OnlineIcons = { "solo", "teams", "squads", "team-squads" };

        void DrawHubOnline()
        {
            var chip = new Rect(1580, 136, 300, 70);
            KitSlice(chip, "button-small-disabled", 0.5f);
            HTex(new Rect(chip.x + 26, chip.y + 23, 24, 24), KitIcon("connected", true), HMuted, ScaleMode.ScaleToFit);
            HText(new Rect(chip.x + 64, chip.y, chip.width - 80, chip.height), "OFFLINE", 36, HMuted, TextAnchor.MiddleLeft);
            Rect[] rects = { new Rect(250, 215, 650, 290), new Rect(1020, 215, 650, 290), new Rect(250, 535, 650, 290), new Rect(1020, 535, 650, 290) };
            for (int i = 0; i < 4; i++)
            {
                var r = rects[i];
                string id = "online" + i;
                bool press = HubItem(id, r);
                bool on = HubOn(id);
                float squish = HubSquish(id);
                int mode = i;
                ScaledAbout(r.center, (on ? 1.025f : 1) * squish, () =>
                {
                    KitSlice(r, "button-main-" + (squish < 0.995f ? "pressed" : on ? "focused" : "idle"));
                    ButtonMotion(id, r, on, press);
                    HTex(new Rect(r.x + 50, r.y + 50, 200, r.height - 100), KitIcon(OnlineIcons[mode]), Color.white, ScaleMode.ScaleToFit);
                    HText(new Rect(r.x + 280, r.y, r.width - 310, r.height), OnlineModes[mode], mode == 3 ? 72 : 90, Color.white, TextAnchor.MiddleLeft);
                    if (onlineMode == mode) HTex(new Rect(r.xMax - 90, r.y + 34, 54, 54), KitIcon("check"), Color.white, ScaleMode.ScaleToFit);
                });
                if (press) { onlineMode = mode; HubSfx("menu_select"); }
            }
            if (HubButton("find", new Rect(700, 852, 520, 104), "FIND MATCH", "online", 60, false, true, 0.8f)) Soon("Online play");
        }

        // ---------------------------------------------------------------- CUSTOMIZE

        string customId;

        List<string> HubRoster()
        {
            var l = new List<string>();
            foreach (var id in new[] { "darwin", "duddud" }) if (GameData.Characters.ContainsKey(id)) l.Add(id);
            if (l.Count == 0) foreach (var id in GameData.CharacterOrder) if (l.Count < 2) l.Add(id);
            return l;
        }

        void DrawHubCustom()
        {
            var roster = HubRoster();
            if (customId == null || !roster.Contains(customId)) customId = roster.Count > 0 ? roster[0] : null;
            var list = new Rect(80, 190, 520, 680);
            KitSlice(list, "panel-medium");
            HText(new Rect(list.x + 50, list.y + 22, 420, 80), "CHARACTERS", 60, Color.white, TextAnchor.MiddleLeft);
            for (int i = 0; i < roster.Count; i++)
            {
                string id = roster[i];
                var r = new Rect(list.x + 30, list.y + 120 + i * 118, list.width - 60, 104);
                string fid = "cust:" + id;
                bool press = HubItem(fid, r);
                bool on = HubOn(fid);
                if (on && customId != id) customId = id; // (the preview follows the focus)
                KitSlice(r, "button-small-" + (on ? "focused" : "idle"), 0.7f);
                HTex(new Rect(r.x + 22, r.y + 8, 88, 88), HubPortrait(id), Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(r.x + 130, r.y, r.width - 150, r.height), FighterName(id).ToUpperInvariant(), 56, Color.white, TextAnchor.MiddleLeft);
                if (press) HubSfx("menu_select");
            }

            // the fighter on the pedestal, in 3D
            var stage = new Rect(640, 190, 680, 760);
            KitSlice(stage, "panel-large");
            if (customId != null)
            {
                HText(new Rect(stage.x, stage.y + 20, stage.width, 90), FighterName(customId).ToUpperInvariant(), 80, Color.white);
                HubPedestal(2, customId, 1, new Rect(stage.center.x - 260, stage.y + 110, 520, stage.height - 140), 0);
            }

            // the options to come (the kit's note: only real options are offered, so these can't be focused yet)
            string[] names = { "APPEARANCE", "OUTFIT", "COLORS" };
            string[] icons = { "appearance", "outfit", "colors" };
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(1370, 230 + i * 150, 470, 120);
                KitSlice(r, "tab-disabled", 0.8f);
                HTex(new Rect(r.x + 36, r.y + 28, 64, 64), KitIcon(icons[i], true), HMuted, ScaleMode.ScaleToFit);
                HText(new Rect(r.x + 122, r.y, r.width - 140, r.height), names[i], 52, HMuted, TextAnchor.MiddleLeft);
            }
            HBody(new Rect(1370, 690, 470, 80), "Appearance, outfits and colours are coming soon.", 30, HMuted, TextAnchor.UpperLeft);
        }

        // A pedestal: the owner's 3D pedestal with the fighter on it (PedestalStage), else the owner's platform sprite (ui/kit/platforms: P1 red, P2 blue, 3:1, the feet's spot on its standing
        // surface at 37% of its height) and, standing on it, `id`'s model in its idle (PedestalStage, a texture of its own).
        // If the 3D can't be shown, the kit's full-body picture stands there instead.
        void HubPedestal(int slot, string id, int facing, Rect area, int player, int alt = 0)
        {
            pedestals?.Show(slot, id, facing, alt);
            var tex3 = pedestals?.Tex(slot);
            if (tex3 != null && pedestals.HasPlatform(slot))
            {
                // the fighter on the owner's 3D pedestal, both in the texture: it fills the area, standing on its floor
                float th = area.height, tw = th * 0.75f;
                HTex(new Rect(area.center.x - tw / 2, area.yMax - th, tw, th), tex3, Color.white);
                return;
            }
            float pw = area.width, ph = pw / 3f;
            var ped = new Rect(area.center.x - pw / 2, area.yMax - ph, pw, ph);
            HTex(ped, Kit(player == 0 ? "platforms/platform-p1-red.png" : "platforms/platform-p2-blue.png"), Color.white);
            float feetY = ped.y + ph * 0.37f;
            var tex = pedestals?.Tex(slot);
            float h = area.height - ph * 0.55f;
            if (tex != null)
            {
                // the camera frames the fighter so their feet are 8% above the texture's bottom: stand them on the platform
                float w = h * 0.75f;
                HTex(new Rect(area.center.x - w / 2, feetY - h * 0.917f, w, h), tex, Color.white);
            }
            else if (id != null)
            {
                var full = Kit("characters/" + KitId(id) + "-full.png");
                if (full != null)
                {
                    float w = Mathf.Min(area.width, h * full.width / full.height), fh = w * full.height / full.width;
                    HTex(new Rect(area.center.x - w / 2, feetY - fh * 0.97f, w, fh), full, Color.white);
                }
            }
        }

        // ---------------------------------------------------------------- SETTINGS

        int hubTab; // 0 graphics, 1 audio, 2 controls
        static readonly string[] SetTabs = { "GRAPHICS", "AUDIO", "CONTROLS" };
        static readonly string[] SetIcons = { "graphics", "audio", "controls" };
        static readonly string[] SetNotes =
        {
            "Choose how the game appears on your display.",
            "Set how loud each part of the game is.",
            "Map the buttons on each controller and see the keyboard keys.",
        };

        void DrawHubSettings()
        {
            for (int i = 0; i < 3; i++)
            {
                string id = "tab" + i;
                if (HubOn(id) && hubTab != i) hubTab = i; // (the panel follows the focused tab)
                var r = new Rect(90, 250 + i * 160, 470, 130);
                bool press = HubItem(id, r);
                bool on = HubOn(id);
                string st = HubSquish(id) < 0.995f ? "pressed" : on ? "focused" : hubTab == i ? "primary" : "idle";
                KitSlice(r, "tab-" + st, 0.9f);
                bool dark = st == "primary";
                HTex(new Rect(r.x + 40, r.y + 30, 70, 70), KitIcon(SetIcons[i], dark), dark ? HNavy : Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(r.x + 132, r.y, r.width - 150, r.height), SetTabs[i], 60, dark ? HNavy : Color.white, TextAnchor.MiddleLeft, !dark);
                if (press) { hubTab = i; HubSfx("menu_select"); }
            }
            var panel = new Rect(620, 200, 1220, 740);
            KitSlice(panel, "panel-large");
            HText(new Rect(panel.x + 60, panel.y + 22, 700, 100), SetTabs[hubTab], 84, Color.white, TextAnchor.MiddleLeft);
            float y = panel.y + 110;
            if (hubTab == 0) DrawGfxRows(panel, ref y);
            else if (hubTab == 1) DrawAudioRows(panel, ref y);
            else
            {
                if (HubButton("mapping", new Rect(panel.x + 50, y, 640, 120), "BUTTON MAPPING", "controls", 56, false, false, 0.8f)) OpenControls(Screen.HubSettings);
                HBody(new Rect(panel.x + 60, y + 150, panel.width - 120, 200),
                      "Menus: stick or d-pad to move, A to select, B to go back. Keyboard: arrows or WASD, Enter, Esc.\n" +
                      "Player 1 in a match: WASD move, J attack, K special, Space jump, L shield, U grab.", 32, HSilver, TextAnchor.UpperLeft);
            }
            HTex(new Rect(panel.x + 50, panel.yMax - 96, panel.width - 100, 2), Tex(Color.white), new Color(1, 1, 1, 0.2f));
            HBody(new Rect(panel.x + 60, panel.yMax - 88, panel.width - 120, 64), SetNotes[hubTab], 32, Color.white, TextAnchor.MiddleLeft);
        }

        // A settings row: its icon and name, then the value (< VALUE >, a toggle, or a slider). LEFT / RIGHT change it;
        // returns -1 / 0 / +1. `fill` >= 0: a slider; `toggle`: an ON / OFF switch.
        int HubRow(string id, Rect r, string icon, string name, string value, float fill = -1, int toggle = -1)
        {
            HubItem(id, r, true);
            bool on = HubOn(id);
            int d = HubSideOf(id);
            KitSlice(r, on ? "settings-row-focused" : "settings-row-idle", 0.85f);
            if (icon != null) HTex(new Rect(r.x + 34, r.y + 20, r.height - 40, r.height - 40), KitIcon(icon, !on), Color.white, ScaleMode.ScaleToFit);
            HText(new Rect(r.x + 50 + r.height - 40, r.y, 460, r.height), name, 46, Color.white, TextAnchor.MiddleLeft);
            float vx = r.xMax - 470, vw = 420;
            if (fill >= 0)
            {
                var track = new Rect(vx, r.center.y - 14, 300, 28);
                KitDraw(track, "slider-track");
                var fillTex = KitComp("meter-fill-p2");
                if (fillTex != null && Event.current.type == EventType.Repaint && fill > 0)
                    GUI.DrawTextureWithTexCoords(new Rect(track.x, track.y, track.width * fill, track.height), fillTex, new Rect(0, 0, fill, 1));
                KitDraw(new Rect(track.x + track.width * fill - 28, r.center.y - 28, 56, 56), "slider-knob");
                HText(new Rect(vx + 320, r.y, 100, r.height), value, 42, Color.white, TextAnchor.MiddleRight);
            }
            else if (toggle >= 0)
            {
                KitDraw(new Rect(vx + vw - 150, r.center.y - 37, 150, 75), toggle == 1 ? "toggle-on" : "toggle-off");
                HText(new Rect(vx, r.y, vw - 170, r.height), value, 42, Color.white, TextAnchor.MiddleRight);
            }
            else
            {
                HTex(new Rect(vx, r.center.y - 22, 44, 44), KitIcon("arrow-left", !on), Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(vx + 50, r.y, vw - 100, r.height), value, 44, Color.white);
                HTex(new Rect(vx + vw - 44, r.center.y - 22, 44, 44), KitIcon("arrow-right", !on), Color.white, ScaleMode.ScaleToFit);
            }
            if (d != 0) HubSfx("menu_move", 0.5f);
            return d;
        }

        static string RowIcon(string name) =>
            name.Contains("DISPLAY") ? "graphics" : name.Contains("RESOLUTION") ? "resolution" : name.Contains("SYNC") ? "v-sync"
            : name.Contains("PRESET") || name.Contains("QUALITY") ? "layers" : name.Contains("BRIGHT") ? "brightness" : "settings";

        void DrawGfxRows(Rect panel, ref float y)
        {
            if (gfxRows == null) gfxRows = BuildGfxRows();
            var s = Gfx.Current;
            int shown = Mathf.Min(4, gfxRows.Count);
            for (int i = 0; i < shown; i++)
            {
                var row = gfxRows[i];
                string v = row.value(s);
                int d = HubRow("gfx" + i, new Rect(panel.x + 50, y, panel.width - 100, 80), RowIcon(row.name), row.name, v, -1, v == "ON" ? 1 : v == "OFF" ? 0 : -1);
                if (d != 0)
                {
                    var c = Gfx.Current.Clone();
                    row.step(c, d);
                    Gfx.Set(c);
                }
                y += 88;
            }
            // the match HUD's broadcast network (GameUI.HubHud.cs)
            int nd = HubRow("network", new Rect(panel.x + 50, y, panel.width - 100, 80), "lightning", "MATCH HUD", HudNetworkNames[HudNetworkIndex]);
            if (nd != 0) SetHudNetwork(HudNetworkIndex + nd);
            y += 92;
            if (gfxRows.Count > shown && HubButton("moregfx", new Rect(panel.x + 50, y, 420, 84), "MORE OPTIONS", "graphics", 42, false, false, 0.6f))
                OpenGraphics(Screen.HubSettings);
        }

        static readonly string[] VolumeNames = { "MUSIC", "SOUND EFFECTS", "HITS", "VOICES", "CROWD" };

        void DrawAudioRows(Rect panel, ref float y)
        {
            for (int i = 0; i < VolumeNames.Length; i++)
            {
                float v = Volume(i);
                int d = HubRow("vol" + i, new Rect(panel.x + 50, y, panel.width - 100, 80), "audio", VolumeNames[i], Mathf.RoundToInt(v * 100) + "%", v);
                if (d != 0) SetVolume(i, Mathf.Clamp01(Mathf.Round((v + d * 0.05f) * 20) / 20));
                y += 88;
            }
        }

        // ---------------------------------------------------------------- STATS

        int statsTab; // 0 overview, 1 brawl, 2 training
        static readonly string[] StatTabs = { "OVERVIEW", "BRAWL", "TRAINING" };
        static readonly string[] StatTabIcons = { "stats", "brawl", "training" };

        void DrawHubStats()
        {
            for (int i = 0; i < StatTabs.Length; i++)
            {
                string id = "stab" + i;
                if (HubOn(id) && statsTab != i) statsTab = i;
                var r = new Rect(80 + i * 420, 190, 400, 110);
                bool press = HubItem(id, r);
                bool on = HubOn(id);
                bool dark = !on && statsTab == i;
                KitSlice(r, "tab-" + (on ? "focused" : dark ? "primary" : "idle"), 0.85f);
                HTex(new Rect(r.x + 36, r.y + 25, 60, 60), KitIcon(StatTabIcons[i], dark), dark ? HNavy : Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(r.x + 112, r.y, r.width - 130, r.height), StatTabs[i], 50, dark ? HNavy : Color.white, TextAnchor.MiddleLeft, !dark);
                if (press) { statsTab = i; HubSfx("menu_select"); }
            }
            var all = Stats().matches;
            var ms = new List<HubMatch>();
            foreach (var m in all) if (statsTab == 0 || m.mode == StatTabs[statsTab]) ms.Add(m);
            int wins = 0, kos = 0;
            var played = new Dictionary<string, int>();
            foreach (var m in ms)
            {
                if (m.win) wins++;
                kos += m.kos;
                played[m.fighter] = (played.TryGetValue(m.fighter, out var n) ? n : 0) + 1;
            }
            string[] labels = { "MATCHES", "WINS", "WIN RATE", "KOs" };
            string[] values = { ms.Count.ToString(), wins.ToString(), ms.Count > 0 ? Mathf.RoundToInt(100f * wins / ms.Count) + "%" : "-", kos.ToString() };
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(80 + i * 445, 330, 425, 200);
                KitSlice(r, "panel-medium", 0.8f);
                HText(new Rect(r.x, r.y + 16, r.width, 60), labels[i], 46, HSilver);
                HText(new Rect(r.x, r.y + 70, r.width, 120), values[i], 110, Color.white);
            }
            var recent = new Rect(80, 560, 1050, 400);
            KitSlice(recent, "panel-large", 0.8f);
            HText(new Rect(recent.x + 50, recent.y + 18, 700, 80), "RECENT MATCHES", 60, Color.white, TextAnchor.MiddleLeft);
            float[] cols = { recent.x + 60, recent.x + 420, recent.x + 700 };
            HText(new Rect(cols[0], recent.y + 100, 300, 44), "MODE", 34, HMuted, TextAnchor.MiddleLeft);
            HText(new Rect(cols[1], recent.y + 100, 240, 44), "RESULT", 34, HMuted, TextAnchor.MiddleLeft);
            HText(new Rect(cols[2], recent.y + 100, 300, 44), "FIGHTER", 34, HMuted, TextAnchor.MiddleLeft);
            if (ms.Count == 0) HBody(new Rect(recent.x, recent.y + 190, recent.width, 100), "No matches yet: play one and it shows up here.", 36, HMuted);
            for (int i = 0; i < 4 && i < ms.Count; i++)
            {
                var m = ms[ms.Count - 1 - i];
                float y = recent.y + 150 + i * 58;
                HText(new Rect(cols[0], y, 320, 54), m.mode, 42, Color.white, TextAnchor.MiddleLeft);
                var res = new Rect(cols[1], y + 6, 150, 44);
                HTex(res, Tex(Color.white), m.win ? HReady : HCoral);
                HText(res, m.win ? "WIN" : "LOSS", 36, Color.white);
                HText(new Rect(cols[2], y, 300, 54), FighterName(m.fighter).ToUpperInvariant(), 42, Color.white, TextAnchor.MiddleLeft);
            }
            var most = new Rect(1160, 560, 680, 400);
            KitSlice(most, "panel-large", 0.8f);
            HText(new Rect(most.x + 50, most.y + 18, 600, 80), "MOST PLAYED", 60, Color.white, TextAnchor.MiddleLeft);
            string top = null;
            int topN = 0;
            foreach (var kv in played) if (kv.Value > topN) { top = kv.Key; topN = kv.Value; }
            if (top == null) HText(new Rect(most.x, most.y + 160, most.width, 100), "-", 60, HMuted);
            else
            {
                HTex(new Rect(most.x + 30, most.y + 100, 290, 290), HubPortrait(top), Color.white, ScaleMode.ScaleToFit);
                HText(new Rect(most.x + 340, most.y + 130, 320, 100), FighterName(top).ToUpperInvariant(), 80, Color.white, TextAnchor.MiddleLeft);
                var n = new Rect(most.x + 340, most.y + 250, 300, 90);
                KitSlice(n, "button-small-focused", 0.6f);
                HText(n, topN + (topN == 1 ? " MATCH" : " MATCHES"), 46, Color.white);
            }
        }

        // ---------------------------------------------------------------- TRAINING

        void DrawHubTraining()
        {
            var dummy = new Rect(200, 250, 700, 467);
            var homerun = new Rect(1020, 250, 700, 467);
            if (HubCard("dummy", dummy, "dummy-mode", "training", "DUMMY MODE", "Practice attacks and perfect your combos.")) OpenPick(true, Screen.HubTraining);
            if (HubCard("homerun", homerun, "home-run", "home-run", "HOME-RUN", "Build damage. Launch for distance.", true)) Soon("Home-Run");
            if (HubOn("dummy")) HubCta(dummy, "START TRAINING");
        }
    }
}
