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
            PageShade();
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
                Slant(Grow(r, 2), ResLean, A(LCyan, 0.7f));
                Slant(r, ResLean, Hex("#081A33"));
                var head = new Rect(r.x + (r.height - 46) / 2 * ResLean, r.y, r.width, 46);
                Slant(head, ResLean, i == 1 ? HReady : LCobalt);
                HText(head, labels[i], 36, Color.white);
                FitText(new Rect(r.x + 14, r.y + 48, r.width - 28, 108), values[i], 100, Color.white, TextAnchor.MiddleCenter);
            }

            // the latest matches
            if (ms.Count == 0)
            {
                var none = new Rect(PageX + 10, 470, PageW - 20, 120);
                Slant(none, CardLean, A(Hex("#0D2547"), 0.95f));
                HText(none, "NO MATCHES YET", 54, HSilver);
            }
            else
            {
                float[] at = { 150, 500, 730, 850 };
                string[] cols = { "FIGHTER", "MODE", "KOs", "RESULT" };
                for (int i = 0; i < 4; i++) HText(new Rect(PageX + at[i], 446, i == 2 ? 80 : 180, 40), cols[i], 30, HSilver, i < 2 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
                for (int i = 0; i < 6 && i < ms.Count; i++)
                {
                    var m = ms[ms.Count - 1 - i];
                    var r = new Rect(PageX + 10, 490 + i * 78, PageW - 20, 68);
                    float x = PageX;
                    Slant(r, CardLean, A(Hex(i % 2 == 0 ? "#0D2547" : "#081A33"), 0.96f));
                    Slant(new Rect(r.x, r.y, 14, r.height), CardLean, FighterMarks("bcsn", m.fighter, LCyan).stripe);
                    HTex(new Rect(x + 56, r.y + 2, 64, 64), HubPortrait(m.fighter), Color.white, ScaleMode.ScaleToFit);
                    FitText(new Rect(x + at[0], r.y, 330, r.height), FighterName(m.fighter).ToUpperInvariant(), 46, Color.white, TextAnchor.MiddleLeft);
                    HText(new Rect(x + at[1], r.y, 220, r.height), m.mode, 38, HSilver, TextAnchor.MiddleLeft);
                    HText(new Rect(x + at[2], r.y, 80, r.height), m.kos.ToString(), 46, Color.white);
                    var res = new Rect(x + at[3], r.y + 10, 180, r.height - 20);
                    Slant(res, CardLean, m.win ? HReady : HCoral);
                    HText(res, m.win ? "WIN" : "LOSS", 38, Color.white);
                }
            }

            // whose podium it is
            if (statsTop == null) return;
            var tag = new Rect(180, 838, 220, 44);
            var plate = new Rect(150, 880, 490, 84);
            Slant(Grow(plate, 2), CardLean, A(LCyan, 0.85f));
            Slant(plate, CardLean, Hex("#081A33"));
            Slant(new Rect(plate.x, plate.y, 16, plate.height), CardLean, FighterMarks("bcsn", statsTop, LCyan).stripe);
            Slant(tag, CardLean, LAmber);
            HText(tag, "MOST PLAYED", 32, TileInk, TextAnchor.MiddleCenter, false);
            FitText(new Rect(plate.x + 38, plate.y, 240, plate.height), FighterName(statsTop).ToUpperInvariant(), 68, Color.white, TextAnchor.MiddleLeft);
            HText(new Rect(plate.xMax - 200, plate.y, 172, plate.height), topN + (topN == 1 ? " MATCH" : " MATCHES"), 34, HSilver, TextAnchor.MiddleRight);
        }
    }
}
