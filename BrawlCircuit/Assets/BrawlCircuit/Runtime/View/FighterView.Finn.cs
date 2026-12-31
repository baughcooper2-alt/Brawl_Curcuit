// =============================================================================
// FighterView.Finn.cs - Finn, the whale shark on four legs (Sim/Engine/Finn.cs, EffectsView.Finn.cs):
//   * his face in his own moves: cheeks full of water, eyes shut for a slam, asleep, up on the wave having the time of his life
//   * his gills and spots: brighter while he's about to let water go, through every colour in his neutral emote
//   * whoever he has in his mouth isn't drawn while he holds them (a throw's own `victimHide` takes over from there)
// Presentation only.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // In Finn's mouth: from when it shuts till he throws them.
        static bool InHisMouth(Fighter f, Fighter partner)
        {
            if (partner == null || f.state != FState.GRABBED || GameData.Character(partner)?.finn == null) return false;
            return partner.state == FState.PUMMEL || partner.state == FState.GRAB_HOLD && partner.stateFrame >= 3;
        }

        // Somebody in his mouth: it's as big as they are. They kick at his cheeks from inside, it swells as he winds up to throw
        // them, they're squeezed up against his lips, and it's flat again the moment they're out.
        float Mouthful(Fighter f, float time, float speed)
        {
            bool held = f.state == FState.GRAB_HOLD || f.state == FState.PUMMEL;
            var m = f.state == FState.THROW && f.move != null ? def.Move(f.move) : null;
            if (m != null && !m.victimHide) m = null;
            if (!held && m == null) return speed;
            float t = f.stateFrame, big = 1, kick = 0.8f;
            if (m != null)
            {
                float left = m.victimHideTo - t; // (frames till they're out)
                if (left < 0) { faceNow[Stuffed] = faceNow[KickL] = faceNow[KickR] = faceNow[KickF] = 0; return speed; }
                big = 1 + 0.4f * Mathf.Clamp01(1 - left / 12f);
                kick = 1.1f;
                if (left < 5) F(KickF, 1.5f);
            }
            else if (f.state == FState.PUMMEL) { big = 1.12f; kick = 1.5f; }
            else if (t < 9) big = 1.25f; // (gulp: they're in)
            F(Stuffed, big + 0.05f * Mathf.Sin(time * 11));
            float a = time * 7.5f;
            F(KickL, kick * Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), 3));
            F(KickR, kick * Mathf.Pow(Mathf.Max(0, Mathf.Sin(a + 2.3f)), 3));
            F(KickF, 0.8f * kick * Mathf.Pow(Mathf.Max(0, Mathf.Sin(a * 0.7f + 4)), 4));
            faceTo[Smile] = 0; faceTo[Jaw] = 0; faceTo[Cheek] = 0;
            F(BrowUp, 0.7f); F(BrowSad, 0.35f); Lids(f.state == FState.PUMMEL ? 0.35f : 0.05f);
            return 0.5f;
        }

        // Out of his mouth: they come through his lips small and stretched the way they fly, and are themselves again a few
        // frames on, head over heels.
        bool spatOut;
        void OutOfHisMouth(Fighter f, Fighter partner, float alpha)
        {
            var m = partner != null && f.state == FState.THROWN && partner.state == FState.THROW && partner.move != null && GameData.Character(partner)?.finn != null
                ? GameData.Character(partner).Move(partner.move) : null;
            float t = m != null && m.victimHide ? partner.stateFrame + Mathf.Clamp01(alpha) - m.victimHideTo - 1 : -1;
            if (t < 0)
            {
                if (spatOut) { root.transform.localScale = Vector3.one; spatOut = false; }
                return;
            }
            spatOut = true;
            float u = Mathf.Clamp01(t / 8f), size = Mathf.Lerp(0.34f, 1, 1 - (1 - u) * (1 - u)), pull = 1 + 0.75f * (1 - u) - 0.16f * Mathf.Sin(Mathf.Clamp01((t - 5) / 9f) * Mathf.PI);
            bool up = partner.move == "uthrow" || partner.move == "bthrow";
            float thin = 1 / Mathf.Sqrt(pull);
            root.transform.localScale = new Vector3(up ? thin : pull, up ? pull : thin, thin) * size;
            root.transform.localPosition += Vector3.up * (1 - size) * (float)def.height * 0.5f; // (their middle at his lips, not their feet)
            float turns = partner.move == "dthrow" ? 0 : partner.move == "bthrow" ? 1.5f : 1, over = Mathf.Max(6, m.throwData.frame - m.victimHideTo - 1);
            float v = Mathf.Clamp01(t / over);
            var yaw = root.transform.localRotation;
            pivot.localRotation = Quaternion.Inverse(yaw) * Quaternion.AngleAxis(360 * Mathf.Floor(turns) * v * partner.facing, Vector3.back) * yaw * pivot.localRotation;
        }

        // How his moves look on his face; returned: how fast it gets there, 0 for a move that's happy with everyone's.
        float FinnFace(Fighter f, MoveDef m, float time)
        {
            float t = f.stateFrame;
            void Joy(float k) { F(Smile, k); F(BrowUp, 0.75f * k); F(Cheek, 0.45f * k); Lids(-0.06f); }
            void Full() { F(Shut, 0.9f); F(Cheek, 1); F(BrowUp, 0.5f); F(Narrow, 0.35f); Lids(0.02f); } // a mouthful of water
            void Tight() { Lids(1); F(BrowDown, 0.5f); F(Cheek, 0.7f); F(Shut, 0.4f); }                 // here it comes
            void Spout(float k) { F(Jaw, k); F(BrowDown, 0.45f); F(Narrow, 0.7f); F(Cheek, 0.3f); Lids(0.25f); }
            int first = 9999, last = -1;
            foreach (var hb in m.hitboxes) { first = Mathf.Min(first, hb.start); last = Mathf.Max(last, hb.end); }
            switch (f.move)
            {
                case "usmash": case "dsmash": // filled up at the gills, then all of it at once
                    if (f.charging || t < first - 2) { Full(); return 0.35f; }
                    if (t <= last + 3) { Tight(); return 0.7f; }
                    return 0;
                case "fsmash": case "bthrow": case "fthrow":
                    if (f.charging || t < (first < 9999 ? first - 2 : 14)) { Full(); return 0.35f; }
                    if (t <= (first < 9999 ? last + 8 : 26)) { Spout(1); return 0.8f; }
                    F(Jaw, 0.25f); F(BrowUp, 0.4f); Lids(0.3f); // (phew)
                    return 0.15f;
                case "utilt": case "dair": case "dashAttack": case "dthrow":
                    if (t >= first - 3 && t <= last + 5) { Tight(); return 0.7f; }
                    return 0;
                case "nair": case "fair": case "bair":
                    Joy(0.9f); F(Jaw, 0.35f);
                    return 0.35f;
                case "nspecial": // everything in front of him, please
                    if (f.belly != 0) { Full(); return 0.5f; }
                    F(Jaw, 1); F(BrowUp, 0.55f); Lids(0.35f);
                    return 0.4f;
                case "gulp":
                    Full();
                    return 0.6f;
                case "spit": case "squirt":
                    Spout(0.8f);
                    return 0.7f;
                case "sspecial": case "waveRide":
                    Joy(1); F(Jaw, 0.55f + 0.18f * Mathf.Sin(time * 14)); F(BrowCock, 0.4f);
                    return 0.35f;
                case "uspecial":
                    Lids(0.35f); F(BrowDown, 0.3f); F(Shut, 0.4f); F(Cheek, 0.7f);
                    return 0.4f;
                case "dspecial":
                    if (t < first) { F(BrowDown, 0.9f); F(LipUp, 0.7f); F(Shut, 0.3f); return 0.4f; }
                    Tight();
                    return 0.7f;
                case "super2": // eyes round and round
                    if (t < 108) { Joy(0.8f); F(Jaw, 0.6f); gaze = new Vector2(Mathf.Cos(time * 13), Mathf.Sin(time * 13)); return 0.4f; }
                    return 0;
                case "tauntUp": // a bubble! there it goes... pop
                    if (t < 22) { Full(); return 0.4f; }
                    if (t < 116) { Joy(0.9f); F(Jaw, 0.2f + 0.1f * Mathf.Sin(time * 9)); gaze = new Vector2(0.5f, 0.6f); return 0.25f; }
                    if (t < 130) { Lids(1); F(BrowUp, 0.8f); F(Jaw, 0.3f); return 0.9f; }
                    Joy(1); F(Jaw, 0.6f + 0.15f * Mathf.Sin(time * 17));
                    return 0.3f;
                case "tauntDown": // asleep; then one eye, then the other
                {
                    int end = Mathf.RoundToInt(m.total);
                    if (t < 26) { F(Jaw, 0.9f * Mathf.Sin(t / 26 * Mathf.PI)); Lids(0.4f + 0.5f * t / 26); F(BrowUp, 0.5f); return 0.3f; } // a yawn
                    if (t < end - 34) { Lids(1); F(Smile, 0.3f); F(Jaw, 0.10f + 0.08f * Mathf.Sin(time * 2.4f)); return 0.2f; }
                    if (t < end - 18) { faceTo[LidL] = 1; faceTo[LidR] = 0.4f; F(BrowCock, 0.6f); return 0.3f; }
                    Joy(0.6f);
                    return 0.3f;
                }
                case "tauntSide":
                    F(Smile, 0.9f); F(Cheek, 0.4f); F(BrowUp, 0.3f); Lids(0.3f);
                    return 0.14f;
                case "tauntLeft": // after that tail
                    Joy(1); F(Jaw, 0.45f + 0.2f * Mathf.Sin(time * 16));
                    if (t > m.total * 0.72f) { gaze = new Vector2(Mathf.Cos(time * 9), Mathf.Sin(time * 9)); F(Jaw, 0.5f); Lids(0.3f); }
                    return 0.35f;
            }
            return 0;
        }

        static readonly int LampTint = Shader.PropertyToID("_LampTint"), LampAmt = Shader.PropertyToID("_LampAmt");
        float gillGlow;
        bool gillLit;
        public float sceneLamp; // a cutscene's say over them: brighter by, or below 0 darker (-1.45: out)

        // His spots and gills are lamps in his paint (Toon.shader): how bright, and in his neutral emote what colour.
        void UpdateFinnGlow(Fighter f, float time, float dtFrames)
        {
            if (def.finn == null) return;
            float want = 0;
            Color c = Color.white;
            bool doing = f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.THROW;
            var m = doing && f.move != null ? def.Move(f.move) : null;
            if (m != null && f.move == "tauntSide")
            {
                float k = Mathf.Clamp01(f.stateFrame / 14f) * Mathf.Clamp01((m.total - f.stateFrame) / 16f);
                c = Color.Lerp(Color.white, Color.HSVToRGB(Mathf.Repeat(f.stateFrame / 62f, 1), 0.85f, 1), k);
                want = 0.55f * k;
            }
            else if (m != null && f.move.StartsWith("super")) want = 0.9f;
            else if (m != null && (f.charging || f.move == "nspecial" || f.move == "uspecial")) want = 0.6f;
            if (m != null && (f.move == "breaker" || f.move == "breakerRide")) // calling the sea: all of him alight, blue
            {
                float k = f.move == "breaker" ? Mathf.Clamp01(f.stateFrame / 12f) : 1;
                want = 1.3f * k + 0.25f * Mathf.Sin(time * 14) * k;
                c = Color.Lerp(Color.white, new Color(0.10f, 0.55f, 1), k);
            }
            if (f.belly != 0) want = Mathf.Max(want, 0.35f + 0.2f * Mathf.Sin(time * 8));
            if (f.state == FState.HITSTUN || f.state == FState.DOWN_WAIT) want = -0.35f; // (knocked out of him)
            gillGlow = Mathf.MoveTowards(gillGlow, want, dtFrames * 0.08f);
            if (sceneLamp != 0) { gillGlow = sceneLamp > 0 ? sceneLamp * 0.25f : sceneLamp; if (sceneLamp > 0) c = Color.Lerp(new Color(0.05f, 0.42f, 1), new Color(0.72f, 0.92f, 1), (sceneLamp - 7) / 7); } // (blue, and not so bright that it turns white)
            bool on = Mathf.Abs(gillGlow) > 0.004f || c != Color.white;
            if (!on && !gillLit) return;
            gillLit = on;
            foreach (var mat in mats) { mat.SetColor(LampTint, c); mat.SetFloat(LampAmt, gillGlow); }
        }
    }
}
