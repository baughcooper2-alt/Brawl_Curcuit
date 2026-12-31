// =============================================================================
// GameUI.StatsPage.cs - STATS in the broadcast look: player 1's most played fighter in 3D on the left over their name, the
// totals and the latest matches on the right; all of it, or one mode; REPLAYS is GameUI.Replays.cs. (The numbers are kept by GameUI.Hub.cs.)
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        int statsTab; // 0 overview, 1 brawl, 2 training, 3 replays
        string statsTop; // the most played fighter in the open tab (null: no matches)
        static readonly int[] StatTabIds = { 0, 1, 2, ReplayTabId };
        static readonly string[] StatTabs = { "OVERVIEW", "BRAWL", "TRAINING", "REPLAYS" };

        void DrawHubStats()
        {
            statsTab = TabStrip(new Rect(PageX, 176, PageW, 68), "stab", StatTabIds, StatTabs, statsTab);
            if (statsTab == ReplayTabId) { DrawReplayList(); return; }
            repFiles = null;

            var ms = new List<HubMatch>();
            foreach (var m in Stats().matches) if (statsTab == 0 || m.mode == StatTabs[statsTab]) ms.Add(m);
            int wins = 0, kos = 0, topN = 0;
            var played = new Dictionary<string, int>();
            foreach (var m in ms)
            {
                if (m.win) wins++;
                kos += m.kos;
                played[m.fighter] = (played.TryGetValue(m.fighter, out var n) ? n : 0) + 1;
            }
            statsTop = null;
            foreach (var kv in played) if (kv.Value > topN && HubRoster().Contains(kv.Key)) { statsTop = kv.Key; topN = kv.Value; }

            // the totals
            string[] labels = { "MATCHES", "WINS", "WIN RATE", "KOs" };
            string[] values = { ms.Count.ToString(), wins.ToString(), ms.Count > 0 ? Mathf.RoundToInt(100f * wins / ms.Count) + "%" : "-", kos.ToString() };
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(PageX + 14 + i * 267, 274, 251, 158);
                var swipe = SwipeOn(1, 1 + i * 0.7f, true);
                Shadow(r, ResLean, 0.35f);
                NavyPlate(r, ResLean);
                var head = new Rect(r.x + (r.height - 46) / 2 * ResLean, r.y, r.width, 46);
                var gold = GoldLook(GoldPulse); gold.edgeW = 0;
                Slab(head, ResLean, i == 1 ? gold : BlockLook); // (the wins in gold)
                HText(head, labels[i], 36, i == 1 ? TileInk : Color.white, TextAnchor.MiddleCenter, i != 1);
                FitText(new Rect(r.x + 14, r.y + 48, r.width - 28, 108), values[i], 100, Color.white, TextAnchor.MiddleCenter);
                SwipeEnd(swipe);
            }

            // the latest matches
            if (ms.Count == 0)
            {
                var none = new Rect(PageX + 10, 470, PageW - 20, 120);
                var swipe = SwipeOn(1, 4, true);
                NavyPlate(none, CardLean, 0.96f);
                HText(none, "NO MATCHES YET", 54, HSilver);
                SwipeEnd(swipe);
            }
            else
            {
                float[] at = { 150, 500, 730, 850 };
                string[] cols = { "FIGHTER", "MODE", "KOs", "RESULT" };
                var swipe = SwipeOn(1, 3.5f, true);
                for (int i = 0; i < 4; i++) HText(new Rect(PageX + at[i], 446, i == 2 ? 80 : 180, 40), cols[i], 30, HSilver, i < 2 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
                SwipeEnd(swipe);
                for (int i = 0; i < 6 && i < ms.Count; i++)
                {
                    var m = ms[ms.Count - 1 - i];
                    var r = new Rect(PageX + 10, 490 + i * 78, PageW - 20, 68);
                    float x = PageX;
                    swipe = SwipeOn(1, 4 + i * 0.8f, true);
                    var k = NavyLook(0.96f); k.edge = A(MLine, 0.5f); k.edgeW = 1.5f;
                    Slab(r, CardLean, k);
                    Slab(new Rect(r.x, r.y, 14, r.height), CardLean, Flat(FighterMarks("bcsn", m.fighter, LCyan).stripe));
                    HTex(new Rect(x + 56, r.y + 2, 64, 64), HubPortrait(m.fighter), Color.white, ScaleMode.ScaleToFit);
                    FitText(new Rect(x + at[0], r.y, 330, r.height), FighterName(m.fighter).ToUpperInvariant(), 46, Color.white, TextAnchor.MiddleLeft);
                    HText(new Rect(x + at[1], r.y, 220, r.height), m.mode, 38, HSilver, TextAnchor.MiddleLeft);
                    HText(new Rect(x + at[2], r.y, 80, r.height), m.kos.ToString(), 46, Color.white);
                    var res = new Rect(x + at[3], r.y + 10, 180, r.height - 20);
                    Slab(res, CardLean, m.win ? GoldLook(0.1f) : new Look { top = Hex("#7A2440"), mid = Hex("#5C1A33"), low = Hex("#471429"), edge = Hex("#C4506A"), edgeW = 1.5f });
                    HText(res, m.win ? "WIN" : "LOSS", 38, m.win ? TileInk : Hex("#FFC9D2"), TextAnchor.MiddleCenter, !m.win);
                    SwipeEnd(swipe);
                }
            }

            // whose podium it is
            if (statsTop == null) return;
            var tag = new Rect(180, 838, 220, 44);
            var plate = new Rect(150, 880, 490, 84);
            var on = SwipeOn(-1, 1, false, plate.xMax + 20);
            NamePlate(plate, CardLean, 0);
            var tagLook = GoldLook(0); tagLook.edgeW = 0;
            Slab(tag, CardLean, tagLook);
            HText(tag, "MOST PLAYED", 32, TileInk, TextAnchor.MiddleCenter, false);
            FitText(new Rect(plate.x + 46, plate.y, 232, plate.height), FighterName(statsTop).ToUpperInvariant(), 68, Color.white, TextAnchor.MiddleLeft);
            HText(new Rect(plate.xMax - 212, plate.y, 172, plate.height), topN + (topN == 1 ? " MATCH" : " MATCHES"), 34, HSilver, TextAnchor.MiddleRight);
            SwipeEnd(on);
        }
    }
}
