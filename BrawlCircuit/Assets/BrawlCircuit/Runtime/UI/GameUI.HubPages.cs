// =============================================================================
// GameUI.HubPages.cs - the main menu's pages, from the owner's UI kit (GameUI.Hub.cs has the kit and the focus rules):
//   PLAY       BRAWL (the character select) / STORY (coming soon)
//   ONLINE     SOLO / TEAMS / SQUADS / TEAM SQUADS and FIND MATCH (online play is coming soon: FIND MATCH says so)
//   CUSTOMIZE  GameUI.Lobby.cs (the fighter in 3D, SKINS / COLORS / EMOTES / INTRO)
//   SETTINGS   GameUI.Settings.cs; STATS GameUI.StatsPage.cs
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
            foreach (var id in new[] { "darwin", "duddud", "kaiser", "grudge", "echo" }) if (GameData.Characters.ContainsKey(id)) l.Add(id);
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
