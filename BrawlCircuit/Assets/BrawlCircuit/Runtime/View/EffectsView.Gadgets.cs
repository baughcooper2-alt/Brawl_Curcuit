// =============================================================================
// EffectsView.Gadgets.cs - the fire, sparks, smoke and thought round Darwin's bare-hand gadget moves (the gadgets themselves
// are props with clips of their own: tools/fighters/darwin/gadgets.py). Everything follows the move's own frame, so nothing
// here needs an event from the sim, and it all holds still with him when a hit stops the clock. Also his grab: a hand of
// thought that flies out, closes, and keeps whoever it caught.
// Places are in his own height (24): forward and up from his feet, as in characters/darwin.json. Presentation only.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Color GadCyan = new Color(0.35f, 0.85f, 1f), GadHot = new Color(1f, 0.93f, 0.72f);

        // A rocket's flame, a tick of it: out of (x, y) toward deg.
        void Burn(float x, float y, float deg, float size, int tick, bool smoke = true)
        {
            Jet(x, y, deg + Random.Range(-7f, 7f), size * Random.Range(1.2f, 1.6f), 0.30f, DkRed, 6);
            Jet(x, y, deg, size, 0.20f, DkOrange, 5, 0, 1, -2.9f);
            Jet(x, y, deg, size * 0.55f, 0.15f, GadHot, 4, 0, 1, -3f);
            if (tick % 2 == 0) Spray(x, y, deg, 16, 2, size * 0.14f, DkYellow, 12, size * 0.06f, 0.02f);
            if (smoke && tick % 3 == 0) { float a = deg * Mathf.Deg2Rad; Smoke(x + Mathf.Cos(a) * size * 1.1f, y + Mathf.Sin(a) * size * 1.1f, size * 0.42f); }
        }

        void Boom(float x, float y, float r)
        {
            Flash(x, y, GadHot, r * 1.2f, 8, 0.95f);
            Blast(x, y, r, DkOrange, 18);
            Blast(x, y, r * 0.65f, DkYellow, 13);
            EchoRing(x, y, r * 0.3f, r * 1.5f, DkOrange, 16);
            Spray(x, y, 90, 180, 14, r * 0.15f, DkYellow, 22, r * 0.07f);
            Smoke(x, y, r * 0.9f);
            shakeRequest = Mathf.Max(shakeRequest, 3.5f);
        }

        void GadgetTick(SimWorld w, Fighter f, float x, float y, float h)
        {
            if (f.move == null || f.move.EndsWith("G1") || f.move.EndsWith("G2")) return;
            int n = f.stateFrame, s = f.facing < 0 ? -1 : 1;
            float fwd = s > 0 ? 0 : 180;
            float own = h / 24; // (the places below are for a body 24 tall)
            float X(float d) => x + s * d * own;
            Vector3 Bone(string b, float dx, float dy) => bonePos?.Invoke(f.port, b) ?? new Vector3(X(dx), y + dy * own, 0);
            switch (f.move)
            {
                case "jab3":
                    if (n == 9)
                    {
                        var b = Bone("brain_dome", 4, 19);
                        Flash(b.x, b.y, DkLilac, 9, 8, 0.9f);
                        for (int i = 0; i < 3; i++) EchoArc(b.x + s * 1.5f, b.y - 1.5f, fwd, 58 - 8 * i, 20 - 5 * i, 4 + i, 13 + 1.5f * i, i == 1 ? DkLilac : DkPurple, 13 + 2 * i, 3, i * 2, 0, 1);
                        KitArcs(X(12), b.y - 2, 5, 4);
                    }
                    break;
                case "dashAttack":
                    if (n == 5) { SharpPuffs(X(-5), y, -s, 4, 3, 0.8f); Flash(X(-6), y + 10 * own, DkOrange, 9, 7, 0.9f); shakeRequest = Mathf.Max(shakeRequest, 1.6f); }
                    if (n >= 6 && n <= 26 && !f.charging) { Burn(X(-8), y + 12.5f * own, 180 - fwd, 9, n); if (n % 2 == 0) Burn(X(-7), y + (9.5f + n % 4) * own, 180 - fwd, 5, 1); }
                    if (n == 26) { Boom(X(-5), y + 11 * own, 7); Debris(X(-5), y + 11 * own, 6, 1.1f, 1.2f); }
                    if (n == 28) { Dust(X(6), y, 9, 8); SharpPuffs(X(9), y, s, 3, 2.4f, 0.7f); }
                    break;
                case "ftilt": if (n == 10) { Spray(X(18), y + 7 * own, fwd + s * -30, 30, 5, 1.6f, GadHot, 12, 0.7f); } break;
                case "utilt":
                {
                    if (n < 10 || n > 24) break;
                    float top = y + 33.5f * own;
                    if (n < 20 && n % 2 == 0) for (int i = 0; i < 3; i++) Crackle(X(0), top, Random.Range(-15f, 195f), Random.Range(8f, 11f), i == 0 ? Color.white : GadCyan, 5, 0.06f);
                    if (n == 10 || n == 13 || n == 16) { Flash(X(0), top, GadCyan, 10, 6, 0.7f); EchoRing(X(0), top, 3, 10, GadCyan, 8); }
                    if (n == 20)
                    {
                        Flash(X(0), top, Color.white, 16, 9, 0.9f); Blast(X(0), top, 9.5f, GadCyan, 14); EchoRing(X(0), top, 4, 15, GadCyan, 14);
                        for (int i = 0; i < 9; i++) Crackle(X(0), top, i * 40 + Random.Range(-14f, 14f), Random.Range(11f, 15f), i % 3 == 0 ? Color.white : GadCyan, 10, 0.07f, i % 2);
                        shakeRequest = Mathf.Max(shakeRequest, 2);
                    }
                    break;
                }
                case "dtilt": if (n == 8) SharpPuffs(X(11), y, s, 3, 1.7f, 0.6f); break;
                case "fsmash":
                {
                    // the hammer's head, past his hand along the shaft: the pose's own places
                    var head = n <= 11 ? new Vector2(-15, 21) : n <= 13 ? new Vector2(-5, 34) : n <= 15 ? new Vector2(14, 27) : new Vector2(21, 9);
                    float back = n <= 11 ? 235 : n <= 13 ? 200 : n <= 15 ? 140 : 90; // (out of its back, against the way it goes)
                    if (s < 0) back = 180 - back;
                    if (f.charging) { float k = Mathf.Clamp01(f.chargeFrames / 60f); if (f.chargeFrames % 2 == 0) Burn(X(head.x), y + head.y * own, back, 4 + 8 * k, f.chargeFrames); if (f.chargeFrames % 12 == 0) SharpPuffs(X(-14), y, -s, 2, 1.5f + 2 * k, 0.5f); }
                    else if (n >= 10 && n <= 17) Burn(X(head.x), y + head.y * own, back, 10 + 5 * Mathf.Clamp01(f.chargeFrames / 60f), n);
                    if (n == 17)
                    {
                        KitBurst("quake", X(20), y, h * 0.85f, s, true);
                        Flash(X(21), y + 3 * own, GadHot, 15, 9, 0.9f); Blast(X(21), y + 4 * own, 9, DkOrange, 15);
                        FloorCrack(X(20), y, 13);
                    }
                    break;
                }
                case "usmash":
                    if (n == 11) { var b = Bone("brain_dome", 0, 21); KitArcs(b.x, b.y, 5, 4); }
                    if (n >= 16 && n <= 25)
                    {
                        float bx = X(0), by = y + 21 * own;
                        if (n == 16)
                        {
                            Column(bx, by, 40, 15, DkPurple, 20); Column(bx, by, 38, 8, DkLilac, 17, 0, 1, -2.8f); Column(bx, by, 34, 3.6f, Color.white, 13, 0, 2, -2.9f);
                            Flash(bx, by, DkLilac, 17, 10, 0.95f); EchoRing(bx, by + 2, 4, 14, DkLilac, 15, true); ThinkHard(bx, by + 16, h, 6);
                            Blast(bx, by + 37, 8, DkPurple, 16, 4);
                            shakeRequest = Mathf.Max(shakeRequest, 3);
                        }
                        if (n % 2 == 0) { EchoRing(bx, by + (n - 15) * 3.6f, 4, 9, n % 4 == 0 ? DkYellow : DkLilac, 10, true); Spray(bx, by + 4, 90, 14, 3, 3.6f, n % 4 == 0 ? DkYellow : DkLilac, 18, 1.2f, 0.09f); }
                        if (n % 3 == 0) Crackle(bx, by, 90 + Random.Range(-10f, 10f), 34, DkLilac, 7, 0.05f);
                    }
                    break;
                case "dsmash":
                    if (n == 15)
                    {
                        KitBurst("floor", X(4), y, h * 0.4f, s, true); Flash(X(4), y + 2 * own, GadHot, 9, 7, 0.8f);
                        foreach (int side in new[] { -1, 1 }) { float px = x + side * 12.6f * own; Clods(px, y, 6, 11, Vector2.zero); Debris(px, y + 1 * own, 6, 1.5f, 1.5f); Dust(px, y, 8, 6); Jet(px, y, 90 - side * 14, 17, 0.2f, DkPurple, 12, 1); }
                        FloorCrack(x, y, 22);
                        shakeRequest = Mathf.Max(shakeRequest, 4);
                    }
                    if (n == 31) { Dust(x + 12.6f * own, y, 5, 5); Dust(x - 12.6f * own, y, 5, 5); }
                    break;
                case "nair": case "nairPlain":
                    if (n == 5) { var b = Bone("brain_dome", 0, 20); KitBurst("brain", b.x, b.y, h * 0.5f, s, true); }
                    if (n >= 5 && n < 15 && n % 3 == 2) EchoRing(x, y + 13 * own, 16.5f, 18.5f, n % 2 == 0 ? DkPurple : DkLilac, 7);
                    if (n >= 15 && n < 23 && n % 2 == 0) EchoRing(x, y + 13 * own, 19 - (n - 15) * 1.2f, 9, DkLilac, 6);
                    if (n == 23)
                    {
                        Flash(x, y + 13 * own, Color.white, 18, 7, 0.8f); Blast(x, y + 13 * own, 14, DkPurple, 17);
                        EchoRing(x, y + 13 * own, 7, 23, DkLilac, 15, false, 0, 30); EchoRing(x, y + 13 * own, 5, 18, DkYellow, 12, false, 2, 10);
                        for (int i = 0; i < 8; i++) Jet(x, y + 13 * own, i * 45 + 22, 18, 0.12f, i % 2 == 0 ? DkLilac : DkPurple, 11);
                        KitArcs(x, y + 13 * own, 11, 8); shakeRequest = Mathf.Max(shakeRequest, 2);
                    }
                    break;
                case "fair":
                    if (n == 3) { Flash(x, y + 29 * own, DkLilac, 10, 9, 0.8f); EchoRing(x, y + 29 * own, 10, 3, DkPurple, 10); KitArcs(x, y + 29 * own, 6, 5); }
                    if (n == 16) RockBreak(X(11), y + 6 * own, 5.6f);
                    break;
                case "bair":
                    if (n == 5) { var b = Bone("foot.r", -2, 7); Flash(b.x, b.y, DkOrange, 6, 6, 0.8f); }
                    if (n >= 9 && n <= 14) Burn(X(-12), y + 10 * own, 180 - fwd, n < 12 ? 9 : 6, n, n < 12);
                    if (n == 9) { KitBurst("muzzleBack", X(-11), y + 10 * own, h * 0.45f, s, false); EchoRing(X(-13), y + 10 * own, 3, 9, DkOrange, 11); }
                    break;
                case "uair":
                    if (n >= 6 && n <= 27 && n % 3 == 0) EchoRing(x, y + 27.5f * own, 9.5f, 10.5f, new Color(0.9f, 0.96f, 1f, 0.8f), 6, true, 0, 8);
                    if (n >= 6 && n <= 24 && n % 4 == 0) Jet(X(Random.Range(-6f, 6f)), y + 25 * own, 270, 13, 0.07f, new Color(0.85f, 0.93f, 1f, 0.7f), 9);
                    if (n == 24) { EchoRing(x, y + 28 * own, 6, 14, Color.white, 11, true); Spray(x, y + 28 * own, 90, 75, 7, 2f, GadHot, 13, 0.8f); }
                    break;
                case "dair":
                    if (n == 4) { Flash(x, y + 4 * own, DkLilac, 9, 8, 0.7f); KitArcs(x, y + 4 * own, 6, 4); }
                    if (n >= 13 && n % 2 == 1) for (int i = -1; i <= 1; i++) Jet(x + i * 5 * own, y + 9 * own, 90, 15 - 3 * Mathf.Abs(i), 0.07f, i == 0 ? GadHot : DkLilac, 8);
                    break;
                case "weightLand":
                    if (n == 1)
                    {
                        KitBurst("quakeL", x, y, h * 0.42f, s, true); KitBurst("quakeR", x, y, h * 0.42f, s, true);
                        FloorCrack(x, y, 24); Debris(x, y + 1 * own, 12, 1.7f, 1.8f); Clods(x, y, 10, 13, Vector2.zero); PropRing(x, y, new Color(1, 0.86f, 0.6f, 0.8f), 20, 16);
                        shakeRequest = Mathf.Max(shakeRequest, 5);
                    }
                    if (n == 24) Smoke(x, y + 5 * own, 7);
                    break;
                case "grab": case "dashGrab": case "pivotGrab":
                {
                    int at = f.move == "dashGrab" ? 10 : 8;
                    if (n == at) { var b = Bone("brain_dome", 2, 21); KitBurst("brain", b.x, b.y, h * 0.32f, s, true); EchoRing(X(18), y + 12 * own, 7, 3, DkLilac, 9); }
                    break;
                }
                case "fthrow":
                    if (n == 8) Dust(X(15.6f), y, 8, 7);
                    if (n == 16) Smoke(X(20), y + 13 * own, 3);
                    if (n >= 18 && n < 33 && n % 2 == 0) Spray(X(7.5f), y + 13 * own, 90, 60, 3, 1.1f, DkYellow, 10, 0.5f);
                    if (n == 34) { MuzzleBlast(X(27), y + 17 * own, new Vector2(s * 0.85f, 0.53f), 11); Boom(X(27), y + 17 * own, 8); Jet(X(26), y + 16 * own, s > 0 ? 32 : 148, 30, 0.24f, DkOrange, 12); Smoke(X(31), y + 20 * own, 9); Smoke(X(26), y + 15 * own, 7); }
                    break;
                case "bthrow":
                    if (n == 9) { var b = Bone("hand.r", 5, 18); StarBurst(b.x, b.y, DkYellow, 4.5f, 8); }
                    if (n == 11) { EchoRing(X(10.8f), y + 0.6f * own, 3, 11, DkLilac, 13, true); Flash(X(10.8f), y + 1 * own, DkPurple, 12, 10, 0.7f); }
                    if (n == 18) { Column(X(10.8f), y, 13, 9, DkPurple, 12); KitArcs(X(10.8f), y + 2 * own, 7, 5); }
                    if (n == 21) { EchoRing(X(-15.6f), y + 15 * own, 2, 11, DkLilac, 13); Flash(X(-15.6f), y + 15 * own, DkPurple, 12, 10, 0.7f); }
                    if (n == 29) { Jet(X(-16), y + 15 * own, s > 0 ? 160 : 20, 20, 0.26f, DkPurple, 12); Jet(X(-16), y + 15 * own, s > 0 ? 160 : 20, 14, 0.14f, DkLilac, 10); EchoRing(X(-17), y + 15 * own, 5, 14, DkLilac, 13); KitArcs(X(-17), y + 15 * own, 8, 6); shakeRequest = Mathf.Max(shakeRequest, 2); }
                    break;
                case "uthrow":
                {
                    float up = n <= 26 ? 0 : 31.5f * Mathf.Pow((n - 26) / 17f, 2);
                    if (n == 5) { Flash(X(12.6f), y + 12 * own, DkLilac, 13, 9, 0.7f); Dust(X(12.6f), y, 5, 5); }
                    if (n == 10) StarBurst(X(12.6f), y + 12 * own, DkYellow, 8, 8);
                    if (n >= 18 && n <= 43) Burn(X(12.6f), y + (1 + up) * own, 270, n < 26 ? 4.5f : 12, n);
                    if (n >= 18 && n < 34 && n % 3 == 0) { Dust(X(12.6f), y, 4, 7); SharpPuffs(X(16), y, s, 2, 2.4f, 0.6f); SharpPuffs(X(9), y, -s, 2, 2.4f, 0.6f); }
                    if (n == 26) { shakeRequest = Mathf.Max(shakeRequest, 2.5f); Blast(X(12.6f), y + 2 * own, 7, DkOrange, 14); }
                    if (n == 43) { Boom(X(12.6f), y + 45 * own, 13); Debris(X(12.6f), y + 45 * own, 12, 1.5f, 1.8f); for (int i = 0; i < 8; i++) Jet(X(12.6f), y + 45 * own, i * 45 + 10, 20, 0.12f, i % 2 == 0 ? DkYellow : DkRed, 14); }
                    break;
                }
                case "dthrow":
                    if (n == 6) Dust(X(11.8f), y, 6, 6);
                    if (n == 17) { var b = Bone("hand.r", 4, 9); Spray(b.x, b.y, 90, 80, 5, 1.2f, GadHot, 11, 0.6f); }
                    if (n >= 18 && n < 35)
                    {
                        if (n % 2 == 0) for (int i = 0; i < 3; i++) Crackle(X(11.8f + Random.Range(-4f, 5f)), y + Random.Range(6f, 24f) * own, Random.Range(0f, 360f), Random.Range(7f, 12f), i == 0 ? Color.white : i == 1 ? GadCyan : DkYellow, 5, 0.07f);
                        if (n % 5 == 3) { Flash(X(11.8f), y + 13 * own, n % 2 == 0 ? GadCyan : DkYellow, 15, 5, 0.75f); EchoRing(X(11.8f), y + 13 * own, 5, 12, GadCyan, 8); }
                    }
                    if (n == 36) { Blast(X(11.8f), y + 10 * own, 9, GadCyan, 14); Flash(X(11.8f), y + 10 * own, Color.white, 14, 7, 0.8f); KitArcs(X(11.8f), y + 12 * own, 9, 7); Smoke(X(11.8f), y + 16 * own, 5); shakeRequest = Mathf.Max(shakeRequest, 2.5f); }
                    break;
            }
        }

        // The hand of thought: out of his palm to the end of its reach and back, then round whoever it caught till he throws them.
        void PsyGrab(SimWorld w, Fighter f, float h, float x, float y)
        {
            int s = f.facing < 0 ? -1 : 1;
            var turn = Quaternion.Euler(0, s > 0 ? 180 : 0, 0); // (it reaches along Unity's -x)
            if (f.state == FState.GRAB && (f.move == "grab" || f.move == "dashGrab" || f.move == "pivotGrab"))
            {
                int at = f.move == "dashGrab" ? 10 : 8, n = f.stateFrame;
                if (n < at - 3 || n > at + 9) return;
                float k = n <= at + 1 ? Mathf.Clamp01((n - at + 4) / 4f) : 1 - Mathf.Clamp01((n - at - 1) / 9f);
                KeepProp("pgrab:" + f.port, "psy_hand_grip", new Color(0.75f, 0.42f, 1f, 0.35f + 0.4f * k), new Vector3(x + s * Mathf.Lerp(4, 11.5f, k) * h / 24, y + 14.5f * h / 24, -3.5f), 9 + 6 * k, turn);
            }
            else if ((f.state == FState.GRAB_HOLD || f.state == FState.PUMMEL || (f.state == FState.THROW && f.stateFrame < 6)) && f.grabPartner >= 0 && f.grabPartner < w.fighters.Count
                     && (f.grabMove == null || f.grabMove.EndsWith("rab")))
            {
                var v = w.fighters[f.grabPartner];
                KeepProp("pgrab:" + f.port, "psy_hand_grip", new Color(0.75f, 0.42f, 1f, 0.42f), new Vector3((float)v.x - s * 6.5f, (float)v.y + HeightOf(v.port) * 0.5f - 2, -3.5f), 17, turn);
            }
        }
    }
}
