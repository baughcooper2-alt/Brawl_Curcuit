// =============================================================================
// GameUI.HubHud.cs - the match HUD as a sports broadcast, from the owner's broadcast UI pack (broadcast-layout.json,
// 1920 x 1080): the network's logo top centre between a LIVE tag and the match rule; along the bottom player 1's frame,
// the clock panel, player 2's frame. Every value is live text over the pack's sprites: portrait, name, damage (jolting
// when it goes up), stocks, the Surge Meter (the track, its fill cropped to progress, green when full). A 2-vs-2 team
// battle uses the duos frames: both teammates in rows, one shared Surge strip and a TAG READY chip. Each fighter's own
// gauges (shots, stamina, studs...) sit just above their frame. Three networks (BCSN, CAGE, WAC) or a plain frame,
// chosen in SETTINGS > GRAPHICS > MATCH HUD and kept between runs. Matches of 3 or 4 without teams line the solo frames
// up along the bottom. The Move Lab arena keeps the old HUD.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static readonly string[] HudNetworks = { "bcsn", "cage", "wac", "" };
        static readonly string[] HudNetworkNames = { "BCSN", "CAGE", "WAC", "PLAIN" };
        static readonly string[] HudNetworkLogos = { "bcsn-logo", "cage-logo", "wac-network-logo", null };
        const string HudNetworkKey = "bc.hud.network";
        int hudNetwork = -1;

        int HudNetworkIndex
        {
            get
            {
                if (hudNetwork < 0) hudNetwork = Mathf.Clamp(PlayerPrefs.GetInt(HudNetworkKey, 0), 0, HudNetworks.Length - 1);
                return hudNetwork;
            }
        }

        void SetHudNetwork(int i)
        {
            hudNetwork = ((i % HudNetworks.Length) + HudNetworks.Length) % HudNetworks.Length;
            PlayerPrefs.SetInt(HudNetworkKey, hudNetwork);
            PlayerPrefs.Save();
        }

        // The plain choice has no frames of its own: it uses BCSN's, without the logo.
        string HudFrame(int side, bool duos)
        {
            string net = HudNetworks[HudNetworkIndex];
            return "broadcast-" + (net.Length > 0 ? net : "bcsn") + (duos ? "-duos-p" : "-solo-p") + (side + 1);
        }

        // The whole broadcast layer, on the kit's 1920 x 1080 canvas (DrawMatch's own matrix is put back after).
        void DrawBroadcastHud(SimWorld world)
        {
            var keep = GUI.matrix;
            HubCanvas();
            var fs = world.fighters;
            // a 2-vs-2 team battle: the two teams, in port order
            List<int>[] teams = null;
            if (world.teams && fs.Count == 4)
            {
                var a = new List<int>(); var b = new List<int>();
                for (int i = 0; i < 4; i++) (fs[i].team == fs[0].team ? a : b).Add(i);
                if (a.Count == 2 && b.Count == 2) teams = new[] { a, b };
            }
            var solo = new List<int>();
            for (int i = 0; i < fs.Count; i++) if (!fs[i].duoSecond) solo.Add(i);

            // top: LIVE, the network's logo, the match rule
            string logo = HudNetworkLogos[HudNetworkIndex];
            float cx = HW / 2, logoW = logo != null ? 620 : 0;
            if (logo != null) HTex(new Rect(650, 24, 620, 150), Kit("logos/" + logo + ".png"), Color.white, ScaleMode.ScaleToFit);
            var live = new Rect(cx - logoW / 2 - 210, 62, 190, 64);
            Leaning(live.center.y, 0.33f, () => HTex(live, Tex(Color.white), HP1));
            HTex(new Rect(live.x + 22, live.center.y - 11, 22, 22), KitIcon("stock", true), Color.white, ScaleMode.ScaleToFit);
            HText(new Rect(live.x + 50, live.y, live.width - 60, live.height), "LIVE", 46, Color.white, TextAnchor.MiddleLeft, false);
            var rule = new Rect(cx + logoW / 2 + 20, 62, 250, 64);
            Leaning(rule.center.y, 0.33f, () => HTex(rule, Tex(Color.white), new Color(HNavy.r, HNavy.g, HNavy.b, 0.9f)));
            string ruleText = world.suddenDeath ? "SUDDEN DEATH" : world.timeBattle ? "TIME" : "STOCK";
            HText(rule, ruleText, world.suddenDeath ? 36 : 46, world.suddenDeath ? HCoral : Color.white);

            bool two = teams != null || solo.Count == 2;
            if (two)
            {
                // the clock panel between the frames
                var tp = new Rect(800, 868, 320, 170);
                KitDraw(tp, "timer-panel");
                string clock;
                bool last = false;
                if (world.timeLeft >= 0 && !world.suddenDeath)
                {
                    int secs = Mathf.Max(0, world.timeLeft) / 60;
                    last = secs < 10 && world.phase == "playing";
                    clock = (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00");
                }
                else
                {
                    int secs = Mathf.Max(0, world.frame) / 60; // no limit: how long it's been going
                    clock = (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00");
                }
                HText(new Rect(tp.x, tp.y + 16, tp.width, 96), clock, 86, last ? HCoral : Color.white);
                HTex(new Rect(tp.x + 50, tp.y + 124, 60, 3), Tex(Color.white), HGold);
                HTex(new Rect(tp.xMax - 110, tp.y + 124, 60, 3), Tex(Color.white), HGold);
                HText(new Rect(tp.x, tp.y + 102, tp.width, 46), teams != null ? "DUOS" : "SOLO", 40, HGold, TextAnchor.MiddleCenter, false);

                if (teams != null)
                {
                    DrawDuosFrame(new Rect(48, 796, 740, 246), 0, teams[0], world);
                    DrawDuosFrame(new Rect(1132, 796, 740, 246), 1, teams[1], world);
                }
                else
                {
                    DrawSoloFrame(new Rect(48, 868, 740, 170), 0, solo[0], world);
                    DrawSoloFrame(new Rect(1132, 868, 740, 170), 1, solo[1], world);
                }
            }
            else
            {
                // 1, 3 or 4 without teams: the solo frames side by side
                int n = solo.Count;
                float fw = Mathf.Min(740, (1824 - (n - 1) * 16f) / Mathf.Max(1, n)), fh = fw * 170 / 740f;
                float x0 = (HW - (n * fw + (n - 1) * 16)) / 2;
                for (int k = 0; k < n; k++) DrawSoloFrame(new Rect(x0 + k * (fw + 16), HH - fh - 42, fw, fh), k % 2, solo[k], world);
            }
            GUI.matrix = keep;
        }

        // A rect in a frame's own pixels (768 wide), placed on the frame drawn at `r`.
        static Rect In(Rect r, float x, float y, float w, float h, float srcH)
        {
            float u = r.width / 768f, v = r.height / srcH;
            return new Rect(r.x + x * u, r.y + y * v, w * u, h * v);
        }

        // One fighter in a solo frame (broadcast-layout.json "solo_content").
        void DrawSoloFrame(Rect r, int side, int i, SimWorld world)
        {
            var f = world.fighters[i];
            bool gone = f.state == FState.ELIMINATED;
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, gone ? 0.45f : 1);
            KitDraw(r, HudFrame(side, false));
            float k = r.width / 768f;
            HudFighter(i, f, world, In(r, 42, 36, 104, 104, 176), In(r, 166, 24, 300, 40, 176), In(r, 516, 30, 200, 72, 176), In(r, 170, 78, 230, 24, 176), k, gone);
            if (world.surge && !gone) HudSurge(In(r, 170, 120, 540, 40, 176), world.SurgeOwner(f), world.SurgeReady(f), k, null);
            GUI.color = old;
            if (!gone) HudGauges(new Vector2(r.x + 40 * k, r.y - 14), f, world);
        }

        // A team of two in a duos frame (broadcast-layout.json "duos_content"): a row each, the team's Surge strip and
        // TAG READY under them.
        void DrawDuosFrame(Rect r, int side, List<int> team, SimWorld world)
        {
            KitDraw(r, HudFrame(side, true));
            float k = r.width / 768f;
            float[] rowY = { 0, 112 };
            for (int row = 0; row < 2; row++)
            {
                int i = team[row];
                var f = world.fighters[i];
                bool gone = f.state == FState.ELIMINATED;
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, gone ? 0.45f : 1);
                float dy = rowY[row];
                HudFighter(i, f, world, In(r, 42, 28 + dy, 82, 82, 256), In(r, 142, 24 + dy, 320, 32, 256), In(r, 526, 30 + dy, 186, 50, 256), In(r, 144, 70 + dy, 300, 24, 256), k * 0.85f, gone);
                GUI.color = old;
                if (row == 0 && !gone) HudGauges(new Vector2(r.x + 40 * k, r.y - 14), f, world);
            }
            if (world.surge)
            {
                // the team's Surge: whichever teammate's meter is fuller
                var a = world.SurgeOwner(world.fighters[team[0]]); var b = world.SurgeOwner(world.fighters[team[1]]);
                var best = b.surge > a.surge ? b : a;
                bool ready = world.SurgeReady(world.fighters[team[0]]) || world.SurgeReady(world.fighters[team[1]]);
                HudSurge(In(r, 142, 220, 430, 28, 256), best, ready, k, In(r, 588, 220, 130, 28, 256));
            }
        }

        // The live layers for one fighter: portrait, name (with the P1 / CPU tag), damage, stocks or KOs.
        void HudFighter(int i, Fighter f, SimWorld world, Rect portrait, Rect name, Rect damage, Rect stocks, float k, bool gone)
        {
            var baseDef = GameData.Character(f.baseChar ?? f.charId);
            var tex = HubPortrait(baseDef.id) ?? (SkinPortraitId(f) is string spid ? Portrait(spid) : Portrait(baseDef.id));
            HTex(portrait, tex, Color.white, ScaleMode.ScaleToFit);

            var setup = i < game.players.Count ? game.players[i] : null;
            bool cpu = setup != null && setup.control == "cpu";
            var pc = PortColor(i);
            string label = cpu ? "CPU" : setup != null && !string.IsNullOrEmpty(setup.tag) ? setup.tag : "P" + (i + 1);
            var tag = new Rect(name.x, name.y + (name.height - 30 * k) / 2, Mathf.Max(62, 18 + label.Length * 15) * k, 30 * k);
            HTex(tag, Tex(Color.white), pc);
            HText(tag, label, Mathf.RoundToInt(26 * k), Color.white, TextAnchor.MiddleCenter, false);
            HText(new Rect(tag.xMax + 10 * k, name.y - 6 * k, name.width - tag.width - 10 * k, name.height + 12 * k), FighterName(baseDef.id).ToUpperInvariant(),
                  Mathf.RoundToInt(name.height * 1.15f), Color.white, TextAnchor.MiddleLeft);

            if (world.TimeScoring || world.suddenDeath)
                HText(new Rect(stocks.x, stocks.y - 8 * k, stocks.width, stocks.height + 16 * k), "KOs  " + f.stats.kos, Mathf.RoundToInt(stocks.height * 1.3f), Color.white, TextAnchor.MiddleLeft);
            else
            {
                // the fighter's own head (icons/stock-<fighter>.png, untinted), else the kit's stock pip in their colour
                string sid = f.baseChar ?? f.charId;
                var head = Kit("icons/stock-" + (sid == "duddud" ? "koko" : sid) + ".png");
                var stock = head ?? KitIcon("stock", true);
                float d = stocks.height * (head != null ? 1.5f : 1), gap = d * (head != null ? 0.1f : 0.45f), sy = stocks.y - (d - stocks.height) / 2;
                int shown = Mathf.Min(f.stocks, 6);
                for (int s = 0; s < shown; s++) HTex(new Rect(stocks.x + s * (d + gap), sy, d, d), stock, head != null ? Color.white : pc, ScaleMode.ScaleToFit);
                if (f.stocks > 6) HText(new Rect(stocks.x + 6 * (d + gap), stocks.y - 6 * k, 80 * k, d + 12 * k), "x" + f.stocks, Mathf.RoundToInt(d * 1.2f), Color.white, TextAnchor.MiddleLeft);
            }

            if (gone) { HText(damage, "OUT", Mathf.RoundToInt(damage.height * 0.8f), HMuted, TextAnchor.MiddleRight); return; }
            var cur = f.duoMate >= 0 ? world.Controlled(i) : f;
            float p = (float)cur.percent;
            if (p > hudLastPct[i] + 0.5f) hudShakeUntil[i] = Time.unscaledTime + 0.3f;
            hudLastPct[i] = p;
            float shake = Mathf.Max(0, hudShakeUntil[i] - Time.unscaledTime) / 0.3f;
            var jolt = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 7 * shake;
            var col = DamageColor(p, 1);
            if (shake > 0.5f) col = Color.Lerp(col, Color.white, 0.5f);
            int big = Mathf.RoundToInt(damage.height * 1.25f);
            var num = new Rect(damage.x + jolt.x, damage.y + jolt.y, damage.width - damage.height * 0.45f, damage.height);
            HText(num, Mathf.FloorToInt(p).ToString(), big, col, TextAnchor.MiddleRight);
            HText(new Rect(num.xMax + 2, num.y + damage.height * 0.2f, damage.height * 0.5f, damage.height * 0.8f), "%", Mathf.RoundToInt(big * 0.5f), col, TextAnchor.MiddleLeft);
        }

        // SURGE, the track, its fill cropped to progress (green once full). `chip`: where TAG READY goes (duos).
        void HudSurge(Rect r, Fighter owner, bool ready, float k, Rect? chip)
        {
            float fill = Mathf.Clamp01((float)owner.surge / 100f);
            bool full = ready || fill >= 0.999f;
            HText(new Rect(r.x, r.y - 6 * k, 120 * k, r.height + 12 * k), "SURGE", Mathf.RoundToInt(r.height * 0.85f), Color.white, TextAnchor.MiddleLeft);
            var track = new Rect(r.x + 120 * k, r.y + r.height * 0.15f, r.width - 120 * k, r.height * 0.7f);
            KitDraw(track, "surge-track");
            var ft = KitComp(full ? "meter-fill-ready" : "meter-fill-surge");
            if (ft != null && fill > 0 && Event.current.type == EventType.Repaint)
            {
                var inner = new Rect(track.x + 4 * k, track.y + 4 * k, track.width - 8 * k, track.height - 8 * k);
                GUI.DrawTextureWithTexCoords(new Rect(inner.x, inner.y, inner.width * fill, inner.height), ft, new Rect(0, 0, fill, 1));
            }
            if (chip.HasValue)
            {
                if (full)
                {
                    KitDraw(chip.Value, "ready-chip", new Color(1, 1, 1, Pulse));
                    HText(chip.Value, "TAG READY", Mathf.RoundToInt(chip.Value.height * 0.8f), Color.white, TextAnchor.MiddleCenter, false);
                }
            }
            else if (full) HTex(new Rect(track.xMax - 40 * k, track.y - track.height * 0.6f, track.height * 2.2f, track.height * 2.2f), KitIcon("lightning"), new Color(1, 1, 1, Pulse), ScaleMode.ScaleToFit);
        }

        // Each fighter's own gauges (shots, stamina, M&M's pair, studs, dumplings, soul / cards), as on the old HUD, in a
        // strip just above their frame.
        void HudGauges(Vector2 at, Fighter f, SimWorld world)
        {
            var def = GameData.Character(f.charId);
            DrawMeter(new Rect(at.x + 160, at.y, 260, 8), f, def);
            if (f.duoMate >= 0) DrawDuo(new Rect(at.x + 160, at.y - 40, 300, 28), f, world.fighters[f.duoMate], def);
            if (def.studs != null) DrawStuds(new Vector2(at.x + 20, at.y - 10), f, def);
            if (def.dumplings != null) DrawDumplings(new Vector2(at.x + 20, at.y - 10), f, def);
            if (def.soul != null && def.soul.hud == "cards") DrawCards(new Vector2(at.x + 16, at.y - 30), f, def);
            else if (def.soul != null) DrawSoul(new Vector2(at.x + 40, at.y - 14), f, def);
        }
    }
}
