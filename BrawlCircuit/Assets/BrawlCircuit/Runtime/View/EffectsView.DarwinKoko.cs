using UnityEngine;
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.View
{
    // Darwin's and Koko's own effects, in their own colours (Darwin purple, Koko yellow, orange and red), drawn from the
    // same arcs, rings and sparks as Echo's (EffectsView.Echo.cs) and set on the frames their moves really hit
    // (docs/darwin-koko-moveset-2026-12-22.md, docs/koko-moveset-2026-12-23-stances.md). Three sizes, by how hard the move is: a jab gets a small flash, a tilt a ring,
    // only the smashes and the big finishers shake the camera. Everything fades back to nothing.
    public partial class EffectsView
    {
        static readonly Color DkPurple = new Color(0.62f, 0.25f, 1f), DkYellow = new Color(1f, 0.86f, 0.28f), DkRed = new Color(1f, 0.30f, 0.12f), DkOrange = new Color(1f, 0.50f, 0.08f), DkLilac = new Color(0.80f, 0.52f, 1f);

        // frame -1: the move's first hitbox's start. at: as Cue's (CueAt), a bone too. size: in fighter heights.
        sealed class KitCue { public string ch, move, kind, at; public int f; public float size; }
        static KitCue Q(string ch, string move, int f, string kind, string at, float size) => new KitCue { ch = ch, move = move, f = f, kind = kind, at = at, size = size };

        static readonly KitCue[] KitCues =
        {
            // Darwin
            Q(D, "jab1", -1, "arc", "hand.l", 0.34f), Q(D, "jab2", -1, "arc", "hand.r", 0.34f), Q(D, "jab3", -1, "ring", "front", 0.52f),
            Q(D, "dashAttack", -1, "ring", "front", 0.40f), Q(D, "dashAttack", 20, "dust", "frontFeet", 0.5f),
            Q(D, "ftilt", -1, "floor", "frontFeet", 0.36f), Q(D, "utilt", -1, "wheel", "body", 0.62f), Q(D, "dtilt", -1, "brain", "brain_dome", 0.45f),
            Q(D, "fsmash", -1, "quake", "frontFeet", 0.85f), Q(D, "usmash", -1, "brainBurst", "brain_dome", 0.85f),
            Q(D, "dsmash", -1, "quakeL", "feet", 0.62f), Q(D, "dsmash", -1, "quakeR", "feet", 0.62f),
            Q(D, "nair", -1, "brain", "brain_dome", 0.75f), Q(D, "fair", -1, "trailDown", "front", 0.55f), Q(D, "bair", -1, "arcBack", "hand.r", 0.45f),
            Q(D, "uair", -1, "up", "hand.r", 0.42f), Q(D, "dair", -1, "down", "under", 0.60f),
            // in his gauntlets (EffectsView.Genius.cs has his supers)
            Q(D, "jab1G1", -1, "arc", "hand.r", 0.40f), Q(D, "jab2G1", -1, "up", "hand.r", 0.45f), Q(D, "dashAttackG1", -1, "ring", "hand.r", 0.45f), Q(D, "dashAttackG1", 21, "dust", "frontFeet", 0.5f),
            Q(D, "ftiltG1", -1, "arc", "hand.r", 0.52f), Q(D, "utiltG1", 10, "up", "hand.r", 0.48f), Q(D, "dtiltG1", -1, "floor", "frontFeet", 0.36f),
            Q(D, "fsmashG1", -1, "ring", "hand.r", 0.62f), Q(D, "fsmashG1", -1, "blast", "front", 0.50f), Q(D, "usmashG1", 4, "dust", "feet", 0.4f), Q(D, "usmashG1", 17, "up", "hand.r", 0.70f), Q(D, "usmashG1", 17, "ring", "hand.r", 0.45f),
            Q(D, "dsmashG1", -1, "arc", "hand.r", 0.50f), Q(D, "dsmashG1", 17, "arcBack", "hand.r", 0.50f), Q(D, "nairG1", -1, "arc", "hand.r", 0.42f), Q(D, "fairG1", 13, "trailDown", "front", 0.58f), Q(D, "bairG1", -1, "arcBack", "hand.r", 0.52f),
            Q(D, "uairG1", -1, "up", "hand.r", 0.48f), Q(D, "dairG1", -1, "down", "under", 0.60f),
            Q(D, "jab1G2", -1, "arc", "hand.l", 0.36f), Q(D, "jab2G2", -1, "arc", "hand.r", 0.36f), Q(D, "jab3G2", -1, "up", "hand.l", 0.40f), Q(D, "jab3G2", -1, "up", "hand.r", 0.40f), Q(D, "dashAttackG2", -1, "ring", "front", 0.48f), Q(D, "dashAttackG2", 14, "dust", "feet", 0.4f),
            Q(D, "ftiltG2", 7, "arc", "hand.l", 0.38f), Q(D, "ftiltG2", 13, "arc", "hand.r", 0.52f), Q(D, "utiltG2", -1, "ring", "above", 0.42f), Q(D, "dtiltG2", 6, "floor", "frontFeet", 0.34f), Q(D, "dtiltG2", 12, "quake", "frontFeet", 0.45f),
            Q(D, "fsmashG2", -1, "blast", "front", 0.62f), Q(D, "fsmashG2", 18, "quake", "frontFeet", 0.80f), Q(D, "usmashG2", 12, "up", "hand.r", 0.48f), Q(D, "usmashG2", 18, "up", "hand.l", 0.66f), Q(D, "usmashG2", 18, "ring", "hand.l", 0.45f),
            Q(D, "dsmashG2", -1, "quakeL", "feet", 0.78f), Q(D, "dsmashG2", -1, "quakeR", "feet", 0.78f), Q(D, "nairG2", 7, "wheel", "body", 0.62f), Q(D, "nairG2", 20, "ring", "body", 0.75f), Q(D, "fairG2", 13, "trailDown", "front", 0.66f),
            Q(D, "bairG2", -1, "arcBack", "hand.l", 0.48f), Q(D, "bairG2", -1, "arcBack", "hand.r", 0.48f), Q(D, "uairG2", 6, "up", "hand.r", 0.40f), Q(D, "uairG2", 11, "up", "hand.l", 0.50f), Q(D, "dairG2", -1, "down", "under", 0.80f),
            Q(D, "uspecial", -1, "floor", "frontFeet", 0.45f), Q(D, "uspecialAir", -1, "floor", "under", 0.45f), Q(D, "uspecial", 19, "up", "above", 0.40f), Q(D, "uspecialAir", 19, "up", "above", 0.40f),
            Q(D, "dthrow", 19, "floor", "frontFeet", 0.45f),
            Q(D, "getupAttack", -1, "sweep", "feet", 0.70f), Q(D, "getupAttackDown", -1, "sweep", "feet", 0.70f), Q(D, "getupAttackTrip", -1, "sweep", "feet", 0.62f), Q(D, "ledgeAttack", -1, "arc", "front", 0.50f),
            // Koko: his blasters are on his backpack's arms or in his hands (joints muzzle.l / muzzle.r), his jets on his pack; ...H: the Hand Stance
            Q(K, "jab1", -1, "spark", "hand.l", 0.30f), Q(K, "jab2", -1, "arc", "hand.r", 0.40f), Q(K, "jab3", -1, "muzzle", "muzzle.l", 0.62f), Q(K, "jab3", -1, "muzzle", "muzzle.r", 0.62f),
            Q(K, "rapidJab", 2, "vent", "muzzle.l", 0.34f), Q(K, "rapidJab", 5, "spark", "far", 0.20f), Q(K, "rapidJab", 8, "vent", "muzzle.r", 0.34f), Q(K, "rapidJab", 11, "spark", "far", 0.20f),
            Q(K, "rapidJab", 29, "muzzle", "front", 0.95f), Q(K, "rapidJab", 29, "ring", "far", 0.55f),
            Q(K, "dashAttack", 4, "slide", "feet", 0.7f), Q(K, "dashAttack", 9, "slide", "feet", 0.7f), Q(K, "dashAttack", -1, "arc", "front", 0.50f), Q(K, "ftilt", -1, "metal", "muzzle.r", 0.60f), Q(K, "ftilt", -1, "streak", "front", 0.55f),
            Q(K, "utilt", -1, "metal", "muzzle.r", 0.45f), Q(K, "utilt", 10, "arcUp", "above", 0.62f), Q(K, "dtilt", -1, "metal", "muzzle.l", 0.42f), Q(K, "dtilt", -1, "ribbon", "frontFeet", 0.62f),
            Q(K, "fsmash", 8, "core", "chest", 0.55f), Q(K, "fsmash", 15, "vents", "pack", 0.38f), Q(K, "fsmash", 22, "blast", "front", 0.45f), Q(K, "fsmash", 22, "muzzle", "front", 1.20f), Q(K, "fsmash", 24, "ventsBack", "pack", 0.40f),
            Q(K, "usmash", 10, "core", "chest", 0.45f), Q(K, "usmash", -1, "pillars", "feet", 2.0f), Q(K, "usmash", -1, "blast", "above", 0.5f),
            Q(K, "dsmash", 8, "vents", "pack", 0.40f), Q(K, "dsmash", -1, "sweep", "feet", 1.0f), 
            Q(K, "dtiltH", -1, "ribbon", "frontFeet", 0.42f), Q(K, "nairH", -1, "ring", "body", 0.62f), Q(K, "fairH", -1, "arc", "front", 0.45f),
            Q(K, "nair", -1, "ring", "body", 0.80f), Q(K, "nair", -1, "spokes", "body", 0.60f), Q(K, "fair", -1, "arc", "front", 0.55f), Q(K, "fair", -1, "ventsBack", "pack", 0.60f),
            Q(K, "bair", -1, "muzzleBack", "muzzle.l", 0.80f), Q(K, "bair", -1, "muzzleBack", "muzzle.r", 0.80f), Q(K, "uair", -1, "fan", "above", 0.70f), Q(K, "dair", 12, "muzzleDown", "muzzle.l", 0.80f), Q(K, "dair", 12, "muzzleDown", "muzzle.r", 0.80f),
            Q(K, "nspecial", 19, "muzzle", "muzzle.l", 0.70f), Q(K, "nspecial", 19, "muzzle", "muzzle.r", 0.70f), Q(K, "nspecial", 19, "ring", "far", 0.32f), Q(K, "nspecial", 20, "ventsBack", "pack", 0.38f),
            Q(K, "nspecialH", 10, "vent", "muzzle.r", 0.34f), Q(K, "nspecialH", 14, "vent", "muzzle.l", 0.34f), Q(K, "nspecialH", 18, "vent", "muzzle.r", 0.34f), Q(K, "nspecialH", 22, "vent", "muzzle.l", 0.34f),
            Q(K, "sspecialH", 6, "slide", "feet", 0.7f), Q(K, "sspecialH", 10, "vent", "muzzle.l", 0.38f), Q(K, "sspecialH", 10, "vent", "muzzle.r", 0.38f), Q(K, "sspecialH", 13, "vent", "muzzle.l", 0.38f), Q(K, "sspecialH", 13, "vent", "muzzle.r", 0.38f), Q(K, "sspecialH", 16, "muzzle", "muzzle.l", 0.40f), Q(K, "sspecialH", 16, "muzzle", "muzzle.r", 0.40f), Q(K, "sspecialH", 18, "slide", "feet", 0.6f),
            Q(K, "uspecialH", 11, "floor", "feet", 0.55f), Q(K, "uspecialH", 11, "muzzleDown", "muzzle.l", 0.55f), Q(K, "uspecialH", 11, "muzzleDown", "muzzle.r", 0.55f), Q(K, "uspecialH", 15, "muzzleDown", "muzzle.l", 0.40f), Q(K, "uspecialH", 17, "muzzleDown", "muzzle.r", 0.40f), Q(K, "uspecialH", 19, "muzzleDown", "muzzle.l", 0.40f), Q(K, "uspecialH", 21, "muzzleDown", "muzzle.r", 0.40f), Q(K, "uspecialH", 23, "muzzleDown", "muzzle.l", 0.40f),
            Q(K, "jab1H", -1, "metal", "muzzle.l", 0.30f), Q(K, "jab2H", -1, "metal", "muzzle.r", 0.36f), Q(K, "jab3H", 8, "vent", "muzzle.l", 0.40f), Q(K, "jab3H", 11, "vent", "muzzle.r", 0.40f), Q(K, "jab3H", 14, "muzzle", "muzzle.l", 0.42f), Q(K, "jab3H", 14, "muzzle", "muzzle.r", 0.42f),
            Q(K, "dashAttackH", 4, "slide", "feet", 0.7f), Q(K, "dashAttackH", 9, "slide", "feet", 0.7f), Q(K, "dashAttackH", -1, "ring", "body", 0.40f), Q(K, "dashAttackH", 12, "muzzle", "muzzle.r", 0.45f),
            Q(K, "ftiltH", -1, "metal", "front", 0.45f), Q(K, "ftiltH", -1, "spark", "muzzle.l", 0.30f), Q(K, "utiltH", 5, "ventUp", "muzzle.l", 0.42f), Q(K, "utiltH", 8, "ventUp", "muzzle.r", 0.42f), Q(K, "utiltH", 10, "spark", "above", 0.34f),
            Q(K, "fsmashH", 4, "core", "chest", 0.55f), Q(K, "fsmashH", 15, "blast", "front", 0.45f), Q(K, "fsmashH", 15, "muzzle", "muzzle.l", 0.95f), Q(K, "fsmashH", 15, "muzzle", "muzzle.r", 0.95f), Q(K, "fsmashH", 17, "ventsBack", "pack", 0.38f),
            Q(K, "usmashH", 6, "core", "chest", 0.45f), Q(K, "usmashH", -1, "pillars", "feet", 2.0f), Q(K, "usmashH", -1, "blast", "above", 0.5f), Q(K, "dsmashH", -1, "sweep", "feet", 1.0f), Q(K, "dsmashH", -1, "spark", "muzzle.l", 0.45f), Q(K, "dsmashH", -1, "spark", "muzzle.r", 0.45f),
            Q(K, "bairH", -1, "muzzleBack", "muzzle.l", 0.65f), Q(K, "bairH", -1, "muzzleBack", "muzzle.r", 0.65f), Q(K, "uairH", -1, "fan", "above", 0.65f), Q(K, "dairH", 9, "muzzleDown", "muzzle.l", 0.70f), Q(K, "dairH", 9, "muzzleDown", "muzzle.r", 0.70f),
            Q(K, "grabH", -1, "metal", "far", 0.34f), Q(K, "dashGrabH", 6, "slide", "feet", 0.5f), Q(K, "dashGrabH", -1, "metal", "far", 0.34f), Q(K, "pivotGrabH", -1, "metal", "far", 0.34f),
            Q(K, "fthrowH", 23, "vent", "muzzle.l", 0.5f), Q(K, "fthrowH", 26, "vent", "muzzle.r", 0.5f), Q(K, "bthrowH", -1, "muzzleBack", "body", 0.65f), Q(K, "uthrowH", 33, "fan", "above", 0.55f), Q(K, "dthrowH", 20, "floor", "frontFeet", 0.7f), Q(K, "dthrowH", 23, "muzzleDown", "front", 0.55f),
            Q(K, "super1H", 10, "core", "chest", 0.60f), Q(K, "super1H", 20, "blast", "front", 0.55f), Q(K, "super1H", 36, "blast", "front", 0.55f),
            Q(K, "sspecial", 10, "streak", "front", 0.90f), Q(K, "sspecial", -1, "spark", "far", 0.42f), Q(K, "sspecial", 19, "metal", "front", 0.55f),
            Q(K, "uspecial", 11, "floor", "feet", 0.60f), Q(K, "uspecialAir", 11, "ring", "under", 0.45f),
            Q(K, "dspecialAmp", 6, "ring", "body", 0.75f),
            Q(K, "pivotGrab", -1, "metal", "front", 0.50f), Q(K, "dashGrab", 6, "slide", "feet", 0.5f),
            Q(K, "fthrow", 23, "muzzle", "muzzle.r", 0.85f), Q(K, "bthrow", -1, "muzzleBack", "body", 0.70f), Q(K, "uthrow", 33, "fan", "above", 0.60f), Q(K, "dthrow", 20, "floor", "frontFeet", 0.7f), Q(K, "dthrow", 23, "muzzleDown", "front", 0.60f),
            Q(K, "getupAttack", -1, "sweep", "feet", 0.75f), Q(K, "getupAttackDown", -1, "sweep", "feet", 0.75f), Q(K, "getupAttackTrip", -1, "ribbon", "frontFeet", 0.50f), Q(K, "ledgeAttack", -1, "muzzle", "front", 0.60f),
            Q(K, "super1", 10, "core", "chest", 0.60f), Q(K, "super1", 20, "blast", "front", 0.60f), Q(K, "super1", 36, "blast", "front", 0.60f),
            Q(K, "super2", 12, "core", "chest", 0.60f), Q(K, "super2Combo", 24, "spark", "far", 0.50f), Q(K, "super2Combo", 31, "spark", "far", 0.50f), Q(K, "super2Combo", 41, "ring", "far", 0.50f),
            Q(K, "super2Combo", 60, "muzzle", "front", 0.80f), Q(K, "super2Combo", 68, "muzzle", "front", 0.80f), Q(K, "super2Combo", 92, "boom", "far", 1.30f),
            Q(K, "breaker", 6, "vents", "pack", 0.80f), Q(K, "breaker", 20, "core", "chest", 0.90f), Q(K, "breaker", 36, "blast", "body", 1.10f), Q(K, "breaker", 139, "boom", "body", 1.60f),
            Q(K, "tauntDown", 52, "glint", "front", 0.24f), Q(K, "tauntUp", 26, "glint", "above", 0.20f), Q(K, "tauntSide", 62, "glint", "muzzle.l", 0.20f), Q(K, "tauntSideH", 62, "glint", "muzzle.l", 0.20f), Q(K, "tauntUpH", 30, "glint", "above", 0.20f), Q(K, "tauntDownH", 59, "glint", "front", 0.24f), Q(K, "tauntLeft", 22, "core", "chest", 0.30f), Q(K, "tauntLeft", 36, "core", "chest", 0.40f), Q(K, "tauntLeft", 37, "spark", "muzzle.l", 0.16f), Q(K, "tauntLeft", 37, "spark", "muzzle.r", 0.16f),
        };

        readonly Dictionary<int, (string move, int frame)> kitLast = new Dictionary<int, (string, int)>();

        void KitBurst(string kind, float x, float y, float r, int s, bool darwin)
        {
            Color a = darwin ? DkPurple : DkOrange, b = darwin ? DkLilac : DkYellow, deep = darwin ? DkPurple : DkRed;
            float ahead = s > 0 ? 0 : 180;
            void Arc(float deg, int half, float size, float spin, float life) // a swipe: its body, and the hot thin edge that leads it
            {
                EchoArc(x, y, deg, half, 46, size * 0.86f, size * 1.12f, a, life + 3, 0, 0, spin, 1);
                EchoArc(x, y, deg + spin * 0.12f, (int)(half * 0.8f), 13, size * 0.88f, size * 1.13f, b, life, 0, 0, spin, 1);
            }
            void Muzzle(float deg)
            {
                Jet(x, y, deg, r * 1.5f, 0.26f, deep, 11);
                Jet(x, y, deg, r * 1.15f, 0.17f, a, 9, 0, 1, -2.9f);
                Jet(x, y, deg, r * 0.7f, 0.14f, b, 7, 0, 1, -3f);
                StarBurst(x, y, b, r * 0.5f, 6);
                Spray(x, y, deg, 26, 5, r * 0.22f, b, 13, r * 0.09f, 0.03f);
            }
            switch (kind)
            {
                case "spark":
                    StarBurst(x, y, b, r * 1.25f, 8);
                    Flash(x, y, a, r, 9, 0.8f);
                    Spray(x, y, ahead, 70, 6, r * 0.2f, b, 13, r * 0.12f);
                    break;
                case "arc": case "arcBack": case "metal":
                {
                    float way = kind == "arcBack" ? 180 - ahead : ahead;
                    if (kind == "metal") { a = Color.Lerp(a, new Color(0.85f, 0.88f, 0.95f), 0.2f); b = Color.Lerp(b, Color.white, 0.35f); } // his steel hand
                    x -= Mathf.Cos(way * Mathf.Deg2Rad) * r * 0.7f;
                    Arc(way, 66, r, s * -70, 11);
                    break;
                }
                case "arcUp": y -= r * 0.4f; Arc(90, 62, r, s * 90, 11); break;
                case "ring":
                    Flash(x, y, a, r * 0.9f, 9, 0.8f);
                    EchoRing(x, y, r * 0.35f, r * 1.2f, a, 17, false, 0, 34);
                    EchoRing(x, y, r * 0.25f, r * 0.85f, b, 13, false, 2, 12);
                    Spray(x, y, 90, 180, 9, r * 0.16f, b, 16, r * 0.07f, 0.02f);
                    break;
                case "spokes": // sparks off both arms as he spins
                    for (int i = 0; i < 4; i++) Jet(x, y, i * 90 + 20 * s, r * 1.3f, 0.12f, a, 10, i);
                    break;
                case "wheel":
                    Arc(ahead, 100, r, s * -300, 13);
                    EchoArc(x, y, 180 + ahead, 80, 26, r * 0.9f, r * 1.1f, a, 14, 0, 0, s * -300);
                    break;
                case "dust": Dust(x, y, 8, r * 0.7f); break;
                case "slide": // low along the floor behind him
                    SharpPuffs(x - s * r * 0.4f, y, -s, 3, r * 0.2f, r * 0.05f);
                    Dust(x - s * r * 0.5f, y, 4, r * 0.7f);
                    Spray(x, y + r * 0.08f, 180 - ahead, 14, 4, r * 0.16f, b, 12, r * 0.06f);
                    break;
                case "floor":
                    EchoRing(x, y + 0.6f, r * 0.3f, r * 1.25f, a, 18, true, 0, 36);
                    Blast(x, y + r * 0.15f, r * 0.42f, a, 12);
                    Spray(x, y, 90, 70, 7, r * 0.17f, b, 18, r * 0.08f, 0.06f);
                    Dust(x, y, 8, r * 0.8f);
                    break;
                case "quake":
                    KitCrack(x, y, r, s, 0);
                    Blast(x, y + r * 0.2f, r * 0.6f, a, 17);
                    EchoRing(x, y + 0.6f, r * 0.2f, r * 1.5f, a, 22, true, 0, 40);
                    EchoRing(x, y + 0.7f, r * 0.15f, r * 1.1f, b, 17, true, 3, 14);
                    for (int i = -2; i <= 2; i++) Jet(x + i * r * 0.26f, y, 90 + i * -20, r * (1.15f - 0.2f * Mathf.Abs(i)), 0.11f, a, 15, Mathf.Abs(i), 1, BehindZ - 1);
                    Spray(x, y + 1, 90, 75, 14, r * 0.16f, b, 24, r * 0.07f, 0.07f);
                    Debris(x, y + 0.5f, 7, r * 0.09f, r * 0.055f);
                    Dust(x, y, 12, r);
                    shakeRequest = Mathf.Max(shakeRequest, 3.5f);
                    break;
                case "quakeL": case "quakeR":
                {
                    float px = x + (kind == "quakeL" ? -r : r) * 0.85f;
                    Blast(px, y + r * 0.15f, r * 0.55f, a, 15);
                    EchoRing(px, y + 0.6f, r * 0.2f, r * 1.25f, a, 20, true, 0, 38);
                    Jet(px, y, 90, r * 1.1f, 0.2f, a, 14);
                    Spray(px, y, 90, 65, 7, r * 0.18f, b, 20, r * 0.08f, 0.07f);
                    Debris(px, y + 0.5f, 4, r * 0.1f, r * 0.06f);
                    Dust(px, y, 9, r * 0.8f);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    break;
                }
                case "brain":
                    Flash(x, y, a, r * 0.9f, 11, 0.75f);
                    EchoRing(x, y, r * 0.3f, r * 1.2f, a, 16, false, 0, 30);
                    EchoRing(x, y, r * 0.2f, r * 0.8f, b, 12, false, 3, 10);
                    KitArcs(x, y, r * 0.7f, 5);
                    break;
                case "brainBurst":
                    Blast(x, y, r * 0.85f, a, 18);
                    Flash(x, y, a, r * 1.3f, 13, 0.9f);
                    StarBurst(x, y, b, r * 1.1f, 9);
                    EchoRing(x, y, r * 0.3f, r * 1.45f, a, 20, false, 1, 32);
                    EchoRing(x, y, r * 0.2f, r * 1.1f, b, 16, false, 4, 10);
                    KitArcs(x, y, r, 8);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    break;
                case "trailDown":
                    for (int i = -1; i <= 1; i++) Jet(x + i * r * 0.22f, y - r * 0.5f, 90, r * (1.7f - 0.4f * Mathf.Abs(i)), 0.13f, i == 0 ? b : a, 13, Mathf.Abs(i));
                    EchoArc(x, y + r * 0.2f, -90, 60, 40, r * 0.6f, r * 0.95f, a, 12, r * 0.3f);
                    break;
                case "up": case "down":
                {
                    float deg = kind == "up" ? 90 : -90;
                    Jet(x, y, deg, r * 1.7f, 0.3f, a, 14);
                    Jet(x, y, deg, r * 1.15f, 0.16f, b, 11, 0, 1, -2.9f);
                    EchoArc(x, y, deg, 48, 34, r * 0.4f, r * 1.05f, a, 14, r * 0.5f, 1);
                    Spray(x, y, deg, 34, 8, r * 0.18f, b, 16, r * 0.08f, 0.03f);
                    break;
                }
                case "muzzle": Muzzle(ahead); break;
                case "muzzleBack": Muzzle(180 - ahead); break;
                case "muzzleDown": Muzzle(-90 + s * 8); break;
                case "vent": // a puff of flame out of a forearm's vent
                    Jet(x, y, ahead + s * UnityEngine.Random.Range(-14f, 14f), r * 1.25f, 0.24f, a, 8);
                    Jet(x, y, ahead, r * 0.75f, 0.15f, b, 6, 0, 1, -2.9f);
                    break;
                case "ventUp":
                    Jet(x, y, 90, r * 1.35f, 0.26f, a, 13);
                    Jet(x, y, 90, r * 0.9f, 0.15f, b, 10, 0, 1, -2.9f);
                    Spray(x, y, 90, 30, 5, r * 0.2f, b, 14, r * 0.08f, 0.03f);
                    break;
                case "vents": case "ventsBack": // his pack's vents
                    for (int i = -1; i <= 1; i += 2)
                    {
                        float deg = kind == "vents" ? 90 + i * 32 : 180 - ahead + i * 15;
                        Jet(x, y, deg, r * 1.3f, 0.2f, a, 14);
                        Jet(x, y, deg, r * 0.8f, 0.12f, b, 11, 0, 1, -2.9f);
                    }
                    break;
                case "core": // his chest core flaring
                    Flash(x, y, a, r, 18, 0.7f);
                    StarBurst(x, y, b, r * 0.7f, 14);
                    EchoRing(x, y, r, r * 0.15f, a, 12, false, 0, 14);
                    break;
                case "pillars": // two columns leaning together over his head
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Column(x + i * r * 0.42f, y, r * 1.05f, r * 0.34f, a, 20, i * 20);
                        Column(x + i * r * 0.42f, y, r * 0.95f, r * 0.15f, b, 16, i * 20, 1, -2.8f);
                        EchoRing(x + i * r * 0.42f, y + 0.6f, r * 0.08f, r * 0.3f, a, 15, true, 0, 34);
                        Dust(x + i * r * 0.42f, y, 5, r * 0.2f);
                    }
                    Spray(x, y + r * 0.85f, 90, 120, 10, r * 0.07f, b, 20, r * 0.03f);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    break;
                case "fan": // three tongues of light spread overhead
                    for (int i = -1; i <= 1; i++) Jet(x, y - r * 0.4f, 90 + i * 32, r * (1.6f - 0.25f * Mathf.Abs(i)), 0.2f, i == 0 ? b : a, 13);
                    Flash(x, y, a, r * 0.7f, 9, 0.8f);
                    Spray(x, y, 90, 50, 7, r * 0.18f, b, 16, r * 0.07f, 0.03f);
                    break;
                case "blast":
                    Blast(x, y, r, a, 17);
                    StarBurst(x, y, b, r * 1.25f, 8);
                    EchoRing(x, y, r * 0.3f, r * 1.4f, deep, 19, false, 1, 34);
                    EchoRing(x, y, r * 0.2f, r * 1.05f, b, 15, false, 3, 12);
                    Spray(x, y, 90, 180, 14, r * 0.17f, b, 22, r * 0.075f);
                    shakeRequest = Mathf.Max(shakeRequest, r > 14 ? 6 : 3);
                    break;
                case "boom":
                    Explosion(x, y, r);
                    Blast(x, y, r * 1.25f, a, 24);
                    EchoRing(x, y, r * 0.3f, r * 2f, b, 24, false, 2, 16);
                    break;
                case "ribbon": // low along the floor, in front
                case "sweep": // all the way round him
                {
                    bool all = kind == "sweep";
                    for (int i = 0; i < (all ? 4 : 2); i++)
                    {
                        var c = i % 2 == 0 ? a : b;
                        float off = i >= 2 ? 180 : 0;
                        MeshFx(EchoArcMesh(all ? 66 : 82, i % 2 == 0 ? 48 : 15), c, true, i % 2 == 0 ? 17 : 14, (fx, t) =>
                        {
                            fx.go.transform.localPosition = new Vector3(all ? x : x - s * r * 0.5f, y + 0.8f, -2.7f);
                            fx.go.transform.localRotation = Quaternion.Euler(FloorTilt, 0, ahead + off + s * Mathf.Lerp(80, all ? -160 : -40, Mathf.Sqrt(t)));
                            fx.go.transform.localScale = Vector3.one * r * 1.15f;
                            fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t));
                        });
                    }
                    Spray(x, y + 0.5f, 90, 80, all ? 9 : 5, r * 0.14f, b, 18, r * 0.055f, 0.06f);
                    Dust(x, y, all ? 9 : 6, r * 0.7f);
                    break;
                }
                case "streak":
                    for (int i = -1; i <= 1; i++) Spike(x - s * r * 0.6f, y + i * r * 0.11f, new Vector2(s, 0), r * (1.6f - 0.3f * Mathf.Abs(i)), r * 0.13f, i == 0 ? Color.Lerp(b, Color.white, 0.5f) : a, 10);
                    break;
                case "glint":
                    StarBurst(x, y, Color.Lerp(b, Color.white, 0.5f), r * 1.6f, 14);
                    Flash(x, y, a, r * 1.4f, 13, 0.6f);
                    Spray(x - r * 0.2f, y, 120, 30, 2, r * 0.25f, b, 12, r * 0.14f);
                    Spray(x + r * 0.2f, y, 60, 30, 2, r * 0.25f, b, 12, r * 0.14f);
                    break;
            }
        }

        // Cracks of light running out along the floor from his fist.
        void KitCrack(float x, float y, float r, int s, float wait)
        {
            if (whiteSwing) return;
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? s : -s, len = r * (0.55f + 0.13f * i) * (side == s ? 1 : 0.6f), tilt = (i - 2.5f) * 3;
                Spawn(PrimitiveType.Cube, i % 3 == 0 ? DkLilac : DkPurple, true, 22, (fx, t) =>
                {
                    float grow = Mathf.Min(1, t * 5) * len;
                    fx.go.transform.localPosition = new Vector3(x + side * grow / 2, y + 0.4f, -2.6f + i * 0.05f);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, side * tilt * 0.4f);
                    fx.go.transform.localScale = new Vector3(grow, 0.9f * (1 - t), 0.2f);
                    fx.mat.SetColor("_Color", new Color(DkPurple.r, DkPurple.g, DkPurple.b, 0.9f * (1 - t * t)));
                });
            }
        }

        // Little crackles of static, forking out of the middle, gone in a few frames.
        void KitArcs(float x, float y, float r, int count)
        {
            float a0 = UnityEngine.Random.value * 360;
            for (int i = 0; i < count; i++)
                Crackle(x, y, a0 + (i + UnityEngine.Random.Range(-0.3f, 0.3f)) * 360f / count, r * UnityEngine.Random.Range(0.8f, 1.5f), i % 3 == 2 ? DkLilac : DkPurple, 7, 0.05f, UnityEngine.Random.value * 3);
        }

        // Their own events. True: drawn here and nowhere else.
        bool KitFx(SimEvent e)
        {
            var f = FxFighter(e.port);
            float x = (float)(e.x + e.dx), y = (float)(e.y + e.dy);
            if (GeniusFx(e, f, x, y)) return true; // his supers, and Koko's Swap Blast
            if (e.type == "darwinForge") // the hammering fist on the gauntlet
            {
                Flash(x, y, DkYellow, 3.4f, 6, 0.9f);
                Sparks(x, y, new Color(1f, 0.9f, 0.6f), 7, 1.1f, 14);
                return true;
            }
            if ((e.type == "stanceHands" || e.type == "stanceArms") && f != null) // Koko's blasters change hands: a click of sparks off each, and his chest core lights up for the quick fire
            {
                float h = HeightOf(e.port);
                foreach (var n in new[] { "muzzle.l", "muzzle.r" })
                    if (bonePos?.Invoke(e.port, n) is Vector3 g) { StarBurst(g.x, g.y, DkYellow, h * 0.16f, 6); Flash(g.x, g.y, DkOrange, h * 0.2f, 9, 0.8f); Spray(g.x, g.y, 90, 80, 5, h * 0.05f, DkYellow, 12, h * 0.02f); }
                if (e.type == "stanceHands") { var c = bonePos?.Invoke(e.port, "chest") ?? new Vector3((float)f.x, (float)f.y + h * 0.4f, 0); KitBurst("core", c.x, c.y, h * 0.42f, f.facing, false); }
                return true;
            }
            if (e.type == "cortexHit" && f != null && f.charId == D)
            {
                var b = bonePos?.Invoke(e.port, "brain_dome") ?? new Vector3((float)f.x, (float)f.y + HeightOf(e.port) * 0.9f, 0);
                Flash(b.x, b.y, DkPurple, 6, 8, 0.8f);
                KitArcs(b.x, b.y, 6, 5);
                return false;
            }
            if (e.type == "hit")
            {
                // stacks of Eureka going off round the arm that landed the blow
                var a = FxFighter(e.attacker);
                if (a != null && a.charId == D && a.eurekaLive > 0 && a.eurekaInst == a.moveInstance && e.move != null && !e.move.StartsWith("proj:"))
                {
                    var l = bonePos?.Invoke(a.port, "hand.l"); var r = bonePos?.Invoke(a.port, "hand.r");
                    if (l.HasValue && r.HasValue)
                    {
                        var h = Mathf.Abs(l.Value.x - (float)e.x) < Mathf.Abs(r.Value.x - (float)e.x) ? l.Value : r.Value;
                        float k = 0.7f + 0.3f * a.eurekaLive;
                        Flash(h.x, h.y, DkYellow, 6 * k, 9, 0.9f);
                        Sparks(h.x, h.y, DkPurple, 4 * a.eurekaLive, 1.5f, 18);
                        Sparks(h.x, h.y, DkYellow, 4 * a.eurekaLive, 1.2f, 16);
                    }
                }
                return false;
            }
            if (e.type == "airdodge" && f != null && (f.charId == D || f.charId == K))
            {
                float h = HeightOf(e.port), cy = (float)f.y + h * 0.5f;
                Color a = f.charId == D ? DkPurple : DkOrange;
                Flash((float)f.x, cy, a, h * 0.8f, 18, 0.35f);
                Flash((float)f.x, cy, f.charId == D ? DkLilac : DkYellow, h * 0.5f, 14, 0.3f);
                for (int i = 0; i < 3; i++) EchoRing((float)f.x, cy, h * (0.62f - 0.1f * i), h * (0.4f - 0.08f * i), i == 1 ? DkLilac : a, 18, false, i * 3, 10);
                Spray((float)f.x, cy, 90, 180, 8, h * 0.05f, f.charId == D ? DkLilac : DkYellow, 20, h * 0.035f, 0);
                return false; // (and the ghost of his own shape, DodgeShimmer)
            }
            return false;
        }

        // Each tick: the move cues, what a held charge gathers, the collar's static, the trails of a roll and a sprint.
        void KitTrails(SimWorld w)
        {
            GeniusTick(w);
            foreach (var f in w.fighters)
            {
                bool darwin = f.charId == D;
                if (!darwin && f.charId != K) continue;
                if (!f.IsActive) { kitLast.Remove(f.port); continue; }
                float h = HeightOf(f.port), x = (float)f.x, y = (float)f.y;
                kitLast.TryGetValue(f.port, out var last);
                bool fresh = last.move != f.move || last.frame != f.stateFrame;
                kitLast[f.port] = (f.move, f.stateFrame);
                if (!fresh) continue; // (held still by a hit: nothing drawn twice)
                if (f.move != null && (f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK || f.state == FState.THROW || f.state == FState.GRAB))
                {
                    var m = GameData.Character(f).Move(f.move);
                    foreach (var c in KitCues)
                    {
                        if (c.ch != f.charId || c.move != f.move) continue;
                        int at = c.f >= 0 ? c.f : m != null && m.hitboxes.Count > 0 ? m.hitboxes[0].start : -1;
                        if (f.stateFrame != at) continue;
                        if (Fx60On && System.Array.Exists(Cues, q => !q.loop && q.ch == c.ch && q.move == c.move && System.Math.Abs((q.f < 0 ? at : q.f) - at) <= 2)) continue; // (the art pack draws that one: not both)
                        var p = CueAt(f, c.at, h);
                        bool white = Fx60On && WhiteMove(f.move) && c.kind != "core" && c.kind != "vents"; // (a swing's colour is for when it hits: EffectsView.Anime.cs)
                        if (white && KitSwing(c.kind, p.x, p.y, h * c.size, f.facing < 0 ? -1 : 1)) continue;
                        whiteSwing = white;
                        try { KitBurst(c.kind, p.x, p.y, h * c.size, f.facing < 0 ? -1 : 1, darwin); }
                        finally { whiteSwing = false; }
                    }
                }
                if (f.charging)
                {
                    float k = Mathf.Clamp01(f.chargeFrames / 60f);
                    if (f.chargeFrames % 7 == 1)
                    {
                        if (darwin && f.move == "usmash")
                        {
                            var b = bonePos?.Invoke(f.port, "brain_dome") ?? new Vector3(x, y + h, 0);
                            Flash(b.x, b.y, Color.Lerp(DkPurple, new Color(0.95f, 0.6f, 1f), k), h * (0.22f + 0.3f * k), 10, 0.35f + 0.5f * k);
                            foreach (var n in new[] { "hand.l", "hand.r" })
                                if (bonePos?.Invoke(f.port, n) is Vector3 hp) KitArcs(hp.x, hp.y + h * 0.08f, h * 0.14f, 2);
                        }
                        else if (darwin && f.move.StartsWith("fsmash") && bonePos?.Invoke(f.port, "hand.r") is Vector3 fist)
                        {
                            EchoRing(fist.x, fist.y, h * 0.28f, h * 0.07f, k > 0.6f ? DkYellow : DkPurple, 12, false, 0, 10);
                            KitArcs(fist.x, fist.y, h * 0.14f, 2);
                        }
                    }
                }
                if (darwin && f.eureka > 0 && w.frame % (14 - 3 * f.eureka) == 0) // round his collar while he has stacks
                {
                    var b = bonePos?.Invoke(f.port, "brain_dome") ?? new Vector3(x, y + h * 0.8f, 0);
                    KitArcs(b.x, b.y, h * 0.2f, f.eureka);
                }
                if (Rolling(f.state) && f.stateFrame % 4 == 2)
                {
                    float s = f.vx < 0 ? 180 : 0;
                    EchoArc(x, y + h * 0.35f, s + 180, 70, 12, h * 0.34f, h * 0.26f, f.stateFrame % 8 == 2 ? (darwin ? DkLilac : DkYellow) : darwin ? DkPurple : DkOrange, 14, 0, 0, 0, 0.9f);
                }
                if (darwin) continue;
                float backWay = f.facing > 0 ? 180 : 0;
                if ((f.state == FState.RUN || f.state == FState.DASH) && f.stateFrame % 4 == 1) // exhaust off his pack as he sprints
                {
                    var pk = bonePos?.Invoke(f.port, "pack") ?? new Vector3(x, y + h * 0.6f, 0);
                    Jet(pk.x, pk.y, backWay + f.facing * UnityEngine.Random.Range(-6f, 14f), h * 0.6f, 0.1f, DkOrange, 9, 0, 0.55f, 1);
                }
                if (f.charging && f.chargeFrames % 6 == 1) // a held smash: fire gathering in both forearms
                {
                    float k = Mathf.Clamp01(f.chargeFrames / 60f);
                    foreach (var n in new[] { "muzzle.l", "muzzle.r" })
                        if (bonePos?.Invoke(f.port, n) is Vector3 mp)
                        {
                            EchoRing(mp.x, mp.y, h * (0.3f + 0.12f * k), h * 0.05f, k > 0.6f ? DkYellow : DkOrange, 11, false, 0, 14);
                            Flash(mp.x, mp.y, k > 0.6f ? DkYellow : DkOrange, h * (0.12f + 0.16f * k), 9, 0.8f);
                        }
                }
                if ((f.move == "fsmash" || f.move == "fsmashH") && f.state == FState.ATTACK && f.stateFrame >= 5 && f.stateFrame < (f.move == "fsmashH" ? 15 : 22) || f.move == "nspecial" && f.state == FState.SPECIAL && f.stateFrame >= 7 && f.stateFrame < 19)
                    foreach (var n in new[] { "muzzle.l", "muzzle.r" })
                        if (bonePos?.Invoke(f.port, n) is Vector3 mp)
                            KeepFancy("kch:" + f.port + n, VBall, Vector4.zero, DkOrange, new Vector3(mp.x, mp.y, -2.9f), 0, Vector2.one * h * (0.12f + 0.012f * (f.stateFrame - 6) + 0.03f * Mathf.Sin(w.frame * 1.3f)));
                if (f.move != null && f.move.StartsWith("uspecial") && f.stateFrame >= 11 && f.stateFrame <= 28) // the jets burning
                {
                    var pk = bonePos?.Invoke(f.port, "pack") ?? new Vector3(x, y + h * 0.5f, 0);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        KeepFancy("kjet:" + f.port + i, VJet, new Vector4(0.2f, 0, 0, 0), DkOrange, new Vector3(pk.x + i * h * 0.13f, pk.y - h * 0.1f, 1), -90 + i * 7, new Vector2(1.35f, 0.9f) * h);
                        KeepFancy("kjeth:" + f.port + i, VJet, new Vector4(0.1f, 0, 0, 0), DkYellow, new Vector3(pk.x + i * h * 0.13f, pk.y - h * 0.1f, 0.9f), -90 + i * 7, new Vector2(0.8f, 0.8f) * h);
                    }
                    if (f.stateFrame % 3 == 0) Smoke(x, y - h * 0.3f, h * 0.22f);
                }
            }
            // and his chest core's slow pulse
            foreach (var f in w.fighters)
                if (f.charId == K && f.IsActive && bonePos?.Invoke(f.port, "chest") is Vector3 cp)
                {
                    float beat = 0.5f + 0.5f * Mathf.Sin(w.frame * 0.09f), h = HeightOf(f.port);
                    var c = DkOrange;
                    c.a = 0.22f + 0.2f * beat + (f.recon ? 0.32f : 0);
                    KeepFancy("kcore:" + f.port, VGlow, Vector4.zero, c, new Vector3(cp.x + f.facing * h * 0.1f, cp.y, -2.2f), 0, Vector2.one * h * (0.2f + 0.05f * beat));
                }
        }
    }
}
