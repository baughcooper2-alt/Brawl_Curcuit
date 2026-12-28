// =============================================================================
// EffectsView.KokoTricks.cs - sparks, dust and fire round Koko's two movesets (tools/anim/koko_tricks.py): the backpack's arms
// planting, clashing and drumming in the Arm Stance; the thrown blaster, the tail's crack and the shots of his flips in the Hand
// Stance. Everything follows the move's own frame and holds still when a hit stops him. The quick cues are in EffectsView.DarwinKoko.cs.
// Places are in the units of characters/duddud.json, forward and up from his feet. Presentation only.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Color KokoSteel = new Color(1f, 0.95f, 0.82f);

        // Steel on steel.
        void Clash(float x, float y, float r, bool big)
        {
            StarBurst(x, y, KokoSteel, r, 9);
            Flash(x, y, DkYellow, r * 1.3f, 8, 0.9f);
            EchoRing(x, y, r * 0.3f, r * 1.5f, DkOrange, big ? 17 : 12, false, 0, big ? 26 : 14);
            Spray(x, y, 90, 180, big ? 16 : 8, r * 0.22f, DkYellow, big ? 22 : 15, r * 0.09f, 0.05f);
            if (big) shakeRequest = Mathf.Max(shakeRequest, 3);
        }

        void KokoTick(Fighter f, float x, float y, float h)
        {
            int n = f.stateFrame, s = f.facing < 0 ? -1 : 1;
            float fwd = s > 0 ? 0 : 180;
            float X(float d) => x + s * d;
            Vector3 Muzzle(string side, float dx, float dy) => bonePos?.Invoke(f.port, "muzzle." + side) ?? new Vector3(X(dx), y + dy, 0);
            void Planted(float r) // both claws on the floor
            {
                foreach (var side in new[] { "l", "r" }) { var m = Muzzle(side, 0, 0); Spray(m.x, y, 90, 80, 5, r * 0.3f, DkYellow, 13, r * 0.11f, 0.06f); Dust(m.x, y, 3, r); }
            }
            switch (f.move)
            {
                // --- Arm Stance
                case "jab3": if (n == 10) Clash(X(8.5f), y + 7.2f, 4.2f, false); break;
                case "dashAttack":
                    if (n == 6) { Planted(4); SharpPuffs(X(3), y, -s, 3, 2.4f, 0.7f); }
                    if (n == 12) Jet(X(4), y + 7, fwd, 9, 0.2f, DkOrange, 11);
                    if (n == 26) { Dust(X(1), y, 8, 6); SharpPuffs(X(2), y, s, 2, 2.2f, 0.6f); }
                    break;
                case "utilt": if (n == 8) Clash(X(0.5f), y + 17.4f, 5, false); break;
                case "dtilt":
                    if (n >= 7 && n <= 15 && n % 2 == 1) { var m = Muzzle("r", 9, 1); Spray(m.x, y + 0.6f, n < 10 ? 180 - fwd : fwd, 40, 4, 1.3f, DkYellow, 12, 0.55f, 0.06f); }
                    if (n == 8) Dust(X(9), y, 5, 4);
                    break;
                case "usmash":
                    if (n == 13) { Planted(5); Dust(x, y, 8, 7); }
                    if (n == 17) { Clash(X(0.4f), y + 20.4f, 7.5f, true); Blast(X(0.4f), y + 20.4f, 6, DkOrange, 14); }
                    break;
                case "dsmash":
                    if (n == 12) { Planted(5); Dust(x, y, 8, 8); }
                    if (n >= 14 && n <= 27 && n % 3 == 0) { Planted(3); EchoRing(x, y + 2.6f, 5, 11.5f - 0.2f * (n - 14), n % 2 == 0 ? DkOrange : DkYellow, 11, true, 0, 16); }
                    break;
                case "nair":
                    if (n >= 7 && n <= 24) foreach (var side in new[] { "l", "r" }) { var m = Muzzle(side, 0, 8); Flash(m.x, m.y, n % 2 == 0 ? DkOrange : DkYellow, 2.6f, 7, 0.55f); }
                    break;
                case "fair": if (n == 14) { Blast(X(8), y + 3.4f, 4, DkOrange, 12); Spray(X(8), y + 3, -90, 50, 7, 1.7f, DkYellow, 15, 0.7f); } break;
                case "bair": if (n == 12) { Smoke(X(-9), y + 10, 5); EchoRing(X(-7), y + 9.6f, 2, 7, DkYellow, 12); shakeRequest = Mathf.Max(shakeRequest, 2); } break;
                case "pogoHop":
                    if (n == 1) { EchoRing(x, y, 2, 8.5f, DkOrange, 14, true, 0, 26); Spray(x, y, 90, 80, 8, 1.6f, DkYellow, 15, 0.7f, 0.05f); SharpPuffs(x, y, s, 2, 2, 0.6f); SharpPuffs(x, y, -s, 2, 2, 0.6f); }
                    break;
                case "fthrow":
                    if (n >= 10 && n <= 28 && n % 4 == 2) { EchoRing(x, y + 7.4f, 6.5f, 9.5f, n % 8 == 2 ? DkOrange : DkYellow, 12, true, 0, 16); Dust(x, y, 2, 6); }
                    if (n == 30) { Jet(X(5), y + 8, fwd, 11, 0.26f, DkOrange, 12); Clash(X(9), y + 8.4f, 4, false); }
                    break;
                case "bthrow": if (n == 19) KitBurst("quake", X(-8.6f), y, 9, s, false); break;
                case "uthrow": if (n == 20) { var m = Muzzle("r", 0.7f, 17); Blast(m.x, m.y + 2, 6.5f, DkOrange, 14); Smoke(m.x, m.y + 4, 4); shakeRequest = Mathf.Max(shakeRequest, 3); } break;
                case "dthrow":
                    if (n == 12 || n == 15 || n == 18 || n == 21) { Clash(X(6.8f), y + 2.4f, 3.2f, false); Dust(X(6.8f), y, 3, 3); }
                    if (n == 25) KitBurst("quake", X(6.8f), y, 7.5f, s, false);
                    break;
                // --- Hand Stance
                case "ftiltH": // the blaster's own wake as it spins out and back
                    if (n == 5) { var m = Muzzle("r", 6, 6); StarBurst(m.x, m.y, DkYellow, 3, 6); }
                    if (n >= 6 && n <= 20) { var m = Muzzle("r", 10, 7); EchoArc(m.x, m.y, n * -70 * s, 130, 14, 1.8f, 2.6f, n % 2 == 0 ? DkOrange : DkYellow, 7, 0, 0, -200 * s, 0.85f); }
                    if (n == 20) StarBurst(X(-4.4f), y + 10, DkYellow, 2.2f, 7);
                    break;
                case "utiltH": if (n == 3) Dust(x, y, 6, 5); if (n == 7) EchoArc(X(1), y + 9, 90 - 15 * s, 70, 26, 5, 6.8f, DkOrange, 12, 0, 0, 120 * s); break;
                case "nairH": if (n >= 5 && n <= 14 && n % 3 == 2) EchoArc(x, y + 7, n * -35 * s, 90, 16, 6, 7.4f, n % 2 == 0 ? DkOrange : DkYellow, 10, 0, 0, -160 * s, 0.7f); break;
                case "fairH": if (n == 7) { StarBurst(X(10), y + 6.6f, KokoSteel, 4, 7); Jet(X(3), y + 6.2f, fwd, 9, 0.10f, DkYellow, 8); EchoRing(X(10), y + 6.6f, 1, 4.5f, DkOrange, 9, false, 0, 10); } break;
                case "bairH": if (n == 7) { StarBurst(X(-7), y + 6.4f, DkYellow, 4, 7); Jet(X(-2), y + 6.4f, 180 - fwd, 7, 0.2f, DkOrange, 9); } break;
                case "usmashH":
                    if (n == 11) Dust(x, y, 8, 6);
                    if (n >= 11 && n <= 24 && n % 2 == 1) { var m = Muzzle(n % 4 == 1 ? "l" : "r", 0, 11); KitBurst("ventUp", m.x, m.y, n >= 21 ? 7.5f : 5.5f, s, false); }
                    if (n >= 12 && n <= 26 && n % 4 == 0) EchoRing(x, y + 1 + (n - 12) * 0.4f, 3, 6.5f, n % 8 == 0 ? DkOrange : DkYellow, 11, true, 0, 14, 0.12f);
                    break;
                case "dsmashH":
                    if (n == 11) { KitBurst("muzzle", X(6), y + 3.4f, 7, s, false); KitBurst("muzzleBack", X(-6), y + 3.4f, 7, s, false); Dust(X(4), y, 5, 4); Dust(X(-4), y, 5, 4); shakeRequest = Mathf.Max(shakeRequest, 2); }
                    break;
                case "bthrowH": if (n == 6) Dust(x, y, 6, 5); if (n == 24) Dust(x, y, 6, 5); break;
                case "uthrowH":
                    if (n == 20 || n == 24 || n == 28 || n == 32 || n == 36)
                        foreach (var side in n == 36 ? new[] { "l", "r" } : new[] { n % 8 == 4 ? "r" : "l" }) { var m = Muzzle(side, 1.5f, 9); KitBurst("ventUp", m.x, m.y, n == 36 ? 8 : 6, s, false); }
                    break;
            }
        }
    }
}
