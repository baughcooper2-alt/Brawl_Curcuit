// =============================================================================
// GameUI.Mastery.cs - each fighter's mastery: matches, KOs and wins with them raise their level, and levels open looks. The
// original and the first three colours are free; the fourth opens at level 5 and the golden CHAMPION look at level 10.
// =============================================================================
using System;
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        [Serializable] class HubMastery { public string fighter; public int xp; }
        public static bool allLooks; // (the picture tools: every look open)
        const int FreeLooks = 3, FourthLevel = 5, ChampionLevel = 10, TopMastery = 20;

        // What a match is worth: played, won, and each KO.
        static int MatchXp(HubMatch m) => m.mode == "TRAINING" ? 0 : 10 + (m.win ? 10 : 0) + 3 * Mathf.Min(m.kos, 12);
        // The points a level starts at: 0, 40, 90, 150, 220...
        static int MasteryAt(int level) => (level - 1) * 40 + 5 * (level - 1) * (level - 2);

        HubMastery MasteryOf(string id)
        {
            var s = Stats();
            if (s.mastery.Count == 0) // (matches played before there was mastery count too)
                foreach (var m in s.matches) Entry(s, m.fighter).xp += MatchXp(m);
            return Entry(s, id);
        }

        static HubMastery Entry(HubStatsData s, string id)
        {
            var e = s.mastery.Find(x => x.fighter == id);
            if (e == null) s.mastery.Add(e = new HubMastery { fighter = id });
            return e;
        }

        static int MasteryLevel(int xp)
        {
            int l = 1;
            while (l < TopMastery && xp >= MasteryAt(l + 1)) l++;
            return l;
        }

        // How far along the way to the next level (0..1).
        static float MasteryPart(int xp)
        {
            int l = MasteryLevel(xp);
            return l >= TopMastery ? 1 : Mathf.InverseLerp(MasteryAt(l), MasteryAt(l + 1), xp);
        }

        // The level a look opens at (0: free). alt: 0 their own, n their palette n.
        static int LookLevel(View.ModelProfile prof, int alt) =>
            alt <= FreeLooks ? 0 : alt - 1 < prof.skins.Count && prof.skins[alt - 1].gold ? ChampionLevel : FourthLevel;

        bool LookOpen(string id, int alt)
        {
            var prof = PickSkins(id);
            return prof == null || allLooks || LookLevel(prof, alt) <= MasteryLevel(MasteryOf(id).xp);
        }

        // A look's name as its pictures' files spell it.
        static string LookFile(string look) => look.ToLowerInvariant().Replace(' ', '-');

        // A picture of a fighter in the colours they wear this match.
        Texture2D InLook(Fighter f, string id, Texture2D pic)
        {
            if (f.port >= game.fighterAlts.Length || game.fighterAlts[f.port] == 0) return pic;
            return View.SkinTable.Get(PickSkins(id)?.SkinAt(game.fighterAlts[f.port])?.table)?.Picture(pic) ?? pic;
        }

        // After a match: the points, and what they opened.
        void AddMastery(HubMatch m)
        {
            var e = MasteryOf(m.fighter);
            int before = MasteryLevel(e.xp);
            e.xp += MatchXp(m);
            int now = MasteryLevel(e.xp);
            if (now == before) return;
            string opened = null;
            if (PickSkins(m.fighter) is View.ModelProfile prof)
                for (int a = 1; a <= prof.skins.Count; a++)
                {
                    int at = LookLevel(prof, a);
                    if (at > before && at <= now) opened = prof.skins[a - 1].name;
                }
            string who = FighterName(m.fighter);
            game.Toast(opened != null ? who + " mastery " + now + ": " + opened + " look unlocked" : who + " mastery " + now);
            if (opened != null) HubSfx("unlock");
        }
    }
}
