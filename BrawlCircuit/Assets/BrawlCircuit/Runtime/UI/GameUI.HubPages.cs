// =============================================================================
// GameUI.HubPages.cs - the main menu's mode pages in the broadcast look: home's fighter on their podium on the left, the
// modes on the right, the one that can be played on the big gold tile.
//   PLAY       BRAWL (the character select) / STORY (GameUI.Story.cs; marked SOON until StoryReady)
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
            Slab(r, CardLean, GoldLook(0.2f));
            HText(r, "SOON", size, TileInk, TextAnchor.MiddleCenter, false);
        }

        // The mode to play: HOME's gold tile, larger, its name on the band along its foot beside `who` (the second one turned to face the first).
        bool HeroTile(string id, string name, int size, params string[] who) =>
            HomeTile(id, "play", null, new Rect(PageX, 196, PageW, 392), 0, 0, (r, f) =>
            {
                float h = (who.Length == 1 ? 440 : 400) * (1 + 0.03f * f);
                for (int i = 0; i < who.Length; i++)
                {
                    var t = Kit("characters/" + KitId(who[i]) + "-full.png");
                    if (t == null || Event.current.type != EventType.Repaint) continue;
                    float w = h * t.width / t.height, cx = PageX + (who.Length == 1 ? 850 : 655 + i * 205);
                    GUI.DrawTextureWithTexCoords(new Rect(cx - w / 2, r.yMax - 6 - h, w, h), t, i == 1 ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1));
                }
                GoldBand(r, name, size, size + 18, 0.66f);
            }, 1);

        // A mode still to come: dimmed, marked SOON.
        bool SoonTile(string id, string art, string name, int at = 0, int of = 1) => ModeTile(id, art, name, at, of, true);

        // A mode: its picture, its name on a band across the foot. `of`: that many side by side, this the `at`th.
        bool ModeTile(string id, string art, string name, int at = 0, int of = 1, bool soon = false)
        {
            const float gap = 24;
            const float h = 270, lean = h * HomeLean; // (their boxes overlap by the lean: the gap between them is even)
            float tw = (PageW - lean - gap * (of - 1)) / of;
            var r = new Rect(PageX + lean / 2 + at * (tw + gap), 632, tw, h);
            var swipe = SwipeOn(1, 2 + at * 1.2f);
            bool press = HubItem(id, r);
            float f = LFocusAmt(id);
            ScaledAbout(r.center, Mathf.Lerp(1, 1.02f, f) * HubSquish(id), () =>
            {
                if (f < 0.99f) Shadow(r, HomeLean, 0.4f * (1 - f));
                GoldDepth(r, HomeLean, f, 7);
                // (the picture upright behind the leaning plate; its window in its file: 916 x 438 at 24, 24 of 960 x 640)
                var pic = Kit("card-art/" + art + ".png");
                float wide = r.width + r.height * HomeLean, scale = Mathf.Max(wide / 912, r.height / 438), pw = 960 * scale, ph = 640 * scale;
                var look = Pic(Flat(Hex("#0B2344")), pic, new Rect(r.center.x - pw / 2, r.center.y - 243 * scale, pw, ph));
                Slab(r, HomeLean, look);
                float dim = soon ? 0.62f - 0.25f * f : 0.12f * (1 - f);
                Slab(r, HomeLean, Flat(new Color(0.02f, 0.06f, 0.14f, dim)));
                NameBand(r, f, name, 80, HomeLean, 60, soon);
                GoldFrame(r, HomeLean, f, 7);
                if (soon) Ribbon(Grow(r, -2), HomeLean, "SOON", 196, 68, 42, true);
                Brackets(Grow(r, 4), HomeLean, f);
            });
            if (at == 0) PlateArrows(Grow(r, 18), HomeLean, f, 74, r.yMax - 52);
            SwipeEnd(swipe);
            if (press) HubSfx(soon ? "error" : "menu_select", soon ? 0.6f : 1); // (not open yet)
            return press;
        }

        // STORY waits for its real story: the map, the talks and the fights work (GameUI.Story.cs), but every word in
        // data/story.json is a draft. true opens it to players.
        static readonly bool StoryReady = false;

        void DrawHubPlay()
        {
            if (HeroTile("brawl", "BRAWL", 170, "darwin", "duddud")) OpenPick(false, Screen.HubPlay);
            if (!StoryReady) { if (SoonTile("story", "story", "STORY")) Soon("STORY"); }
            else if (ModeTile("story", "story", "STORY")) { story = null; talk = null; storyLit = -1; HubGo(Screen.HubStory); StoryView(); }
        }

        void DrawHubTraining()
        {
            if (HeroTile("dummy", "DUMMY MODE", 130, "kaiser")) OpenPick(true, Screen.HubTraining);
            if (ModeTile("lesson", "dummy-mode", "HOW TO PLAY", 0, 3)) StartLesson();
            if (ModeTile("arcade", "arcade", "ARCADE", 1, 3)) HubGo(Screen.HubArcade);
            if (ModeTile("homerun", "home-run", "HOME-RUN", 2, 3)) HubGo(Screen.HubHomeRun);
        }

        // ---------------------------------------------------------------- the fighters

        string customId;

        // Everyone in roster.json's "characters", in its order: a new fighter is in every menu as soon as they are on that list.
        static List<string> HubRoster() => new List<string>(GameData.CharacterOrder);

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
