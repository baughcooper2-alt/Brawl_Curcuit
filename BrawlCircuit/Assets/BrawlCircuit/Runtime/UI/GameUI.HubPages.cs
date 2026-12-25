// =============================================================================
// GameUI.HubPages.cs - the main menu's mode pages in the broadcast look: home's fighter on their podium on the left, the
// modes on the right, the one that can be played on the big gold tile.
//   PLAY       BRAWL (the character select) / STORY (GameUI.Story.cs)
//   ONLINE     two tabs: FIND MATCH (SOLO / TEAMS / SQUADS / TEAM SQUADS; online play is coming soon, and is marked so)
//              and PREFERRED RULES (GameUI.RulesPanel.cs)
//   GAME MODES  DUMMY MODE (the character select, then a match against a standing dummy) / HOW TO PLAY (GameUI.Lesson.cs) /
//              ARCADE and HOME-RUN (GameUI.Arcade.cs)
// CUSTOMIZE is GameUI.Custom.cs, SETTINGS GameUI.Settings.cs, STATS GameUI.StatsPage.cs, button mapping GameUI.Controls.cs.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        void Soon(string what) => game.Toast(what + " is coming soon");

        void SoonChip(Rect r, int size = 34)
        {
            Slant(r, CardLean, LAmber);
            HText(r, "SOON", size, TileInk, TextAnchor.MiddleCenter, false);
        }

        // The mode to play: HOME's gold tile, larger, its name beside `who` (the second one turned to face the first).
        bool HeroTile(string id, string name, int size, params string[] who) =>
            HomeTile(id, "play", null, new Rect(PageX, 196, PageW, 392), 0, 0, (r, f) =>
            {
                float h = 440 * (1 + 0.03f * f);
                for (int i = 0; i < who.Length; i++)
                {
                    var t = Kit("characters/" + KitId(who[i]) + "-full.png");
                    if (t == null || Event.current.type != EventType.Repaint) continue;
                    float w = h * t.width / t.height, cx = r.x + (who.Length == 1 ? 800 : 620 + i * 250);
                    GUI.DrawTextureWithTexCoords(new Rect(cx - w / 2, r.yMax - 12 - h, w, h), t, i == 1 ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1));
                }
                FitText(new Rect(r.x + 74, r.y + 60, who.Length == 1 ? 520 : 335, 272), name, size, TileInk, TextAnchor.MiddleLeft, false);
            });

        // A mode still to come: dimmed, marked SOON.
        bool SoonTile(string id, string art, string name, int at = 0, int of = 1) => ModeTile(id, art, name, at, of, true);

        // A mode: its picture, its name on a band across the foot. `of`: that many side by side, this the `at`th.
        bool ModeTile(string id, string art, string name, int at = 0, int of = 1, bool soon = false)
        {
            const float gap = 24;
            float tw = (PageW - 44 - gap * (of - 1)) / of;
            var r = new Rect(PageX + 22 + at * (tw + gap), 632, tw, 270);
            bool press = HubItem(id, r);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.02f, f) * HubSquish(id), () =>
            {
                Slant(Grow(r, Mathf.Lerp(2, 5, f)), TileLean, Color.Lerp(A(LCyan, 0.7f), Color.white, f));
                var pic = Kit("card-art/" + art + ".png");
                if (pic != null && Event.current.type == EventType.Repaint) Skewed(r, TileLean, () =>
                {
                    // (the picture's window in its file: 916 x 438 at 24, 24 of 960 x 640; as much of its height as fits)
                    float u = 912f / 960, v = 912 * r.height / r.width / 640, mid = 1 - 243f / 640;
                    if (v > 438f / 640) { u *= 438f / 640 / v; v = 438f / 640; } // (a narrower tile: its sides cut instead)
                    var was = GUI.color;
                    GUI.color = was * (soon ? Color.Lerp(new Color(0.5f, 0.55f, 0.65f), new Color(0.8f, 0.82f, 0.88f), f) : Color.Lerp(new Color(0.86f, 0.88f, 0.92f), Color.white, f));
                    GUI.DrawTextureWithTexCoords(r, pic, new Rect(480f / 960 - u / 2, mid - v / 2, u, v));
                    GUI.color = was;
                });
                var band = new Rect(r.x - (r.height - 80) / 2 * TileLean, r.yMax - 80, r.width, 80);
                Slant(band, TileLean, Color.Lerp(Hex("#07162C"), LAmber, f));
                FitText(new Rect(band.x + 34, band.y, band.width - 60, band.height), name, 60, f > 0.5f ? TileInk : Color.white, TextAnchor.MiddleLeft, f <= 0.5f);
                if (soon) SoonChip(new Rect(r.x + 44, r.y + 18, 120, 46));
            });
            if (press) HubSfx(soon ? "error" : "menu_select", soon ? 0.6f : 1); // (not open yet)
            return press;
        }

        void DrawHubPlay()
        {
            PageShade();
            if (HeroTile("brawl", "BRAWL", 170, "darwin", "duddud")) OpenPick(false, Screen.HubPlay);
            if (ModeTile("story", "story", "STORY")) { story = null; talk = null; storyLit = -1; HubGo(Screen.HubStory); StoryView(); }
        }

        void DrawHubTraining()
        {
            PageShade();
            if (HeroTile("dummy", "DUMMY MODE", 130, "kaiser")) OpenPick(true, Screen.HubTraining);
            if (ModeTile("lesson", "dummy-mode", "HOW TO PLAY", 0, 3)) StartLesson();
            if (ModeTile("arcade", "arcade", "ARCADE", 1, 3)) HubGo(Screen.HubArcade);
            if (ModeTile("homerun", "home-run", "HOME-RUN", 2, 3)) HubGo(Screen.HubHomeRun);
        }

        int onlineMode;
        static readonly string[] OnlineModes = { "SOLO", "TEAMS", "SQUADS", "TEAM SQUADS" };
        static readonly string[] OnlineIcons = { "solo", "teams", "squads", "team-squads" };

        void DrawHubOnline()
        {
            PageShade();
            onlineTab = TabStrip(new Rect(PageX, 176, PageW, 68), "otab", OnlineTabIds, OnlineTabs, onlineTab);
            if (onlineTab == 1) { DrawOnlineRules(); return; }
            for (int i = 0; i < 4; i++)
            {
                string id = "online" + i;
                var r = new Rect(PageX + 16 + i % 2 * 534, 276 + i / 2 * 240, 514, 216);
                bool press = HubItem(id, r), chosen = onlineMode == i;
                float f = LFocusAmt(id);
                int mode = i;
                ScaledAbout(r.center, Mathf.Lerp(1, 1.02f, f) * HubSquish(id), () =>
                {
                    CustPlate(r, f, TileLean);
                    var block = new Rect(r.x, r.y, 170, r.height);
                    Slant(block, TileLean, chosen ? LAmber : LCobalt);
                    HTex(new Rect(block.center.x - 52, block.center.y - 52, 104, 104), KitIcon(OnlineIcons[mode], true), chosen ? TileInk : Color.white, ScaleMode.ScaleToFit);
                    FitText(new Rect(r.x + 196, r.y, r.width - 230, r.height), OnlineModes[mode], 72, Color.white, TextAnchor.MiddleLeft);
                    if (chosen) CustCheck(new Rect(r.xMax - 82, r.y + 16, 64, 40));
                });
                if (press) { onlineMode = i; HubSfx("menu_select"); }
            }
            const string find = "find";
            var b = new Rect(PageX + 16, 764, PageW - 32, 146);
            bool go = HubItem(find, b);
            float ff = LFocusAmt(find);
            ScaledAbout(b.center, Mathf.Lerp(1, 1.012f, ff) * HubSquish(find), () =>
            {
                CustPlate(b, ff, CardLean);
                HText(b, "FIND MATCH", 84, Color.white);
                SoonChip(new Rect(b.xMax - 190, b.center.y - 25, 132, 50));
            });
            if (go) { HubSfx("error", 0.6f); Soon("Online play"); }
        }

        // ---------------------------------------------------------------- the fighters

        string customId;

        List<string> HubRoster()
        {
            var l = new List<string>();
            foreach (var id in new[] { "darwin", "duddud", "kaiser", "grudge", "echo", "kroakus", "briggs" }) if (GameData.Characters.ContainsKey(id)) l.Add(id);
            if (l.Count == 0) foreach (var id in GameData.CharacterOrder) if (l.Count < 2) l.Add(id);
            return l;
        }

        // A pedestal: the owner's 3D pedestal with the fighter on it (PedestalStage), else the owner's platform sprite (ui/kit/platforms: P1 red, P2 blue, 3:1, the feet's spot on its standing
        // surface at 37% of its height) and, standing on it, `id`'s model in its idle (PedestalStage, a texture of its own).
        // If the 3D can't be shown, the kit's full-body picture stands there instead.
        void HubPedestal(int slot, string id, int facing, Rect area, int player, int alt = 0)
        {
            pedestals?.Show(slot, id, facing, alt);
            if (pedestals?.world != null) { pedestals.SetSpot(slot, WorldSpot(slot)); return; } // (they stand in the 3D arena)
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
    }
}
