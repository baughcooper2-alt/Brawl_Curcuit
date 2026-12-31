// The KO effects a player can have: what bursts back into the screen when they knock somebody out. The standard ones go on
// any fighter; each fighter has one of their own that nobody else gets. Picked in CUSTOMIZE > KO, opened by that fighter's
// mastery (GameUI.Mastery.cs) at the level in the table here. The shapes are KoBurst3D's, thrown by EffectsView.Ko3D.cs.
// A new fighter needs a line in this table and a burst in KoBurst3D.Fighters.cs (KoStyleChecks looks for both).
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public sealed class KoStyle
    {
        public string id, name, fighter;   // fighter: whose own it is (null: a standard one)
        public KoBurst3D.Style burst;
        public int level;                  // the mastery level it opens at (1: from the start)
        public Color glow;                 // the light behind it and its flash over the screen
    }

    public static class KoStyles
    {
        public const string Own = "own";   // (what a fighter's own one is called in the settings, whoever they are)
        const int OwnLevel = 7;

        public static readonly KoStyle[] All =
        {
            Any("circuit", "CIRCUIT BREAKER", KoBurst3D.Style.Circuit, 1, 0.25f, 0.85f, 1f), // (the first: what everybody starts with)
            Any("fire", "FIREBLOOM", KoBurst3D.Style.Fire, 1, 1f, 0.5f, 0.12f),
            Any("ice", "GLACIAL CRASH", KoBurst3D.Style.Ice, 1, 0.55f, 0.88f, 1f),
            Any("water", "TIDAL SURGE", KoBurst3D.Style.Water, 2, 0.2f, 0.85f, 0.85f),
            Any("system", "SYSTEM FAILURE", KoBurst3D.Style.System, 3, 1f, 0.25f, 0.7f),
            Any("reality", "REALITY FRACTURE", KoBurst3D.Style.Reality, 4, 0.72f, 0.3f, 1f),
            Their("darwin", "EUREKA", KoBurst3D.Style.Darwin, 0.2f, 0.8f, 1f),
            Their("duddud", "BANANA BLITZ", KoBurst3D.Style.Koko, 1f, 0.8f, 0.15f),
            Their("kaiser", "TARGET DOWN", KoBurst3D.Style.Kaiser, 1f, 0.3f, 0.2f),
            Their("grudge", "UNHINGED", KoBurst3D.Style.Grudge, 1f, 0.2f, 0.6f),
            Their("echo", "ECHOLOCATION", KoBurst3D.Style.Echo, 0.8f, 0.3f, 1f),
            Their("kroakus", "JADE MOON", KoBurst3D.Style.Kroakus, 0.2f, 0.85f, 0.5f),
            Their("briggs", "CAVE-IN", KoBurst3D.Style.Briggs, 1f, 0.68f, 0.3f),
            Their("finn", "SCHOOL'S OUT", KoBurst3D.Style.Finn, 0.25f, 0.6f, 1f),
            Their("scourge", "ANCHORS AWEIGH", KoBurst3D.Style.Scourge, 1f, 0.35f, 0.3f),
            Their("cairn", "GEODE", KoBurst3D.Style.Tuga, 0.25f, 0.9f, 0.8f),
            Their("maverick", "BOMBS AWAY", KoBurst3D.Style.Maverick, 1f, 0.6f, 0.15f),
            Their("jackpot", "ROYAL FLUSH", KoBurst3D.Style.Jackpot, 1f, 0.8f, 0.25f),
            Their("kurenai", "SEVEN TAILS", KoBurst3D.Style.Kurenai, 1f, 0.3f, 0.25f),
            Their("morana", "DEAD AIR", KoBurst3D.Style.Morana, 0.95f, 0.85f, 0.15f),
        };

        static KoStyle Any(string id, string name, KoBurst3D.Style burst, int level, float r, float g, float b) =>
            new KoStyle { id = id, name = name, burst = burst, level = level, glow = new Color(r, g, b) };
        static KoStyle Their(string fighter, string name, KoBurst3D.Style burst, float r, float g, float b) =>
            new KoStyle { id = Own, name = name, fighter = fighter, burst = burst, level = OwnLevel, glow = new Color(r, g, b) };

        // The one called `id` on this fighter; the first of all for one that isn't there (an older recording, another
        // player's newer game).
        public static KoStyle Of(string id, string fighter)
        {
            foreach (var s in All) if (s.id == id && (s.fighter == null || s.fighter == fighter)) return s;
            return All[0];
        }

        // What this fighter can have, their own first.
        public static List<KoStyle> For(string fighter)
        {
            var l = new List<KoStyle>();
            foreach (var s in All) if (s.fighter == fighter) l.Add(s);
            foreach (var s in All) if (s.fighter == null) l.Add(s);
            return l;
        }
    }
}
