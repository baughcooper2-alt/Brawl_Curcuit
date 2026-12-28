// =============================================================================
// FighterView.Jackpot.cs - Jackpot's own touches on his model (CharacterDef.jackpot; Sim/Engine/Jackpot.cs):
//   * What the slot machine paid stays in his hands whatever he's doing: his attacks with it carry it themselves, and in everything
//     else (running, jumping, being hit) it's held the way he stands with it. A lid that's out on its way round isn't there.
//   * The umbrella open over him while he floats.
//   * The fist of chips for his forward smash grows for as long as he holds it.
//   * His faces, move by move (docs/jackpot-motion.md): a gambler who doesn't know what the dice will say either.
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        static readonly string[] JunkBone = { null, "brolly", "lid", "bag" }, JunkClip = { null, "Umbrella_", "Lid_", "Bag_" };
        static readonly string[] JunkIdle = { null, "junkIdle1", "junkIdle2", "junkIdle3" };
        readonly (Vector3 p, Quaternion r, Vector3 s)?[] junkHold = new (Vector3, Quaternion, Vector3)?[4];
        float junkShown;

        // The clips the game swaps for what he's holding.
        bool JackpotSel(Fighter f, float time, out Sel sel)
        {
            sel = default;
            if (def.jackpot == null) return false;
            if (f.floating && f.state == FState.AIR && HasState("brollyFloat")) { sel = State("brollyFloat", true, time); return true; }
            if (f.junk > 0 && !f.lidOut && f.state == FState.IDLE && f.grounded && HasState(JunkIdle[f.junk]) && f.stateFrame > 3) { sel = State(JunkIdle[f.junk], true, time); return true; }
            return false;
        }

        // After the pose.
        void JackpotLook(Fighter f, string clip, float dtFrames)
        {
            if (def.jackpot == null || body == null) return;
            bool match = !puppet && showClip == null;
            if (match && f.state == FState.ATTACK && f.move == "fsmash" && Bone("fist") is Transform fist)
                fist.localScale *= 1 + 1.1f * (float)(def.Move("fsmash")?.ChargeFraction(f.chargeFrames) ?? 0);
            bool has = match && f.junk > 0 && !f.lidOut;
            junkShown = Mathf.MoveTowards(junkShown, has ? 1 : 0, dtFrames / 5f);
            if (!has || f.floating || clip != null && clip.Contains(JunkClip[f.junk]) || clip != null && clip.Contains("Idle" + (f.junk == SimWorld.Umbrella ? "Umbrella" : f.junk == SimWorld.Lid ? "Lid" : "Bag"))) return;
            var b = Bone(JunkBone[f.junk]);
            var hand = Bone("hand.r");
            if (b == null || hand == null || JunkGrip(f.junk) is not (Vector3 p, Quaternion r, Vector3 s)) return;
            b.rotation = hand.rotation * r;
            b.position = hand.TransformPoint(p);
            b.localScale = s * Mathf.SmoothStep(0, 1, junkShown);
        }

        // How it sits in his hand when he's just standing with it.
        (Vector3 p, Quaternion r, Vector3 s)? JunkGrip(int what)
        {
            if (junkHold[what] != null) return junkHold[what];
            var clip = rig.states.TryGetValue(JunkIdle[what], out var name) ? ClipOf(name) : null;
            var b = Bone(JunkBone[what]);
            var hand = Bone("hand.r");
            if (clip == null || b == null || hand == null) return null;
            var was = new Dictionary<Transform, (Vector3, Quaternion, Vector3)>();
            foreach (var t in bones.Values) if (t != null) was[t] = (t.localPosition, t.localRotation, t.localScale);
            clip.Apply(bones, 0);
            junkHold[what] = (hand.InverseTransformPoint(b.position), Quaternion.Inverse(hand.rotation) * b.rotation, b.localScale);
            foreach (var kv in was) { kv.Key.localPosition = kv.Value.Item1; kv.Key.localRotation = kv.Value.Item2; kv.Key.localScale = kv.Value.Item3; }
            return junkHold[what];
        }

        // --- His faces ---------------------------------------------------------------------------------------------------------
        static readonly Dictionary<string, (int from, string look)[]> JackpotFaces = new Dictionary<string, (int, string)[]>
        {
            ["jab1"] = new[] { (0, "Sneer") }, ["jab2"] = new[] { (0, "Sneer") }, ["jab3"] = new[] { (0, "Sneer"), (8, "Grin"), (26, "Smirk") },
            ["dashAttack"] = new[] { (0, "Bite"), (7, "Sneer"), (22, "Smirk") },
            ["ftilt"] = new[] { (0, "Bite"), (7, "Shout"), (14, "Smirk") },
            ["utilt"] = new[] { (0, "Bite"), (6, "Shout"), (14, "Smirk") },
            ["dtilt"] = new[] { (0, "Sneer"), (10, "Smirk") },
            ["fsmash"] = new[] { (0, "Greed"), (15, "Roar"), (30, "Grin"), (44, "Smirk") },
            ["usmash"] = new[] { (0, "Greed"), (11, "Joy"), (36, "Smirk") },
            ["dsmash"] = new[] { (0, "Greed"), (9, "Grin"), (26, "Roar"), (38, "Smirk") },
            ["nair"] = new[] { (0, "Bite"), (6, "Grin"), (30, "Smirk") }, ["fair"] = new[] { (0, "Bite"), (10, "Shout"), (20, "Sneer") }, ["bair"] = new[] { (0, "Sneer"), (8, "Shout"), (16, "Smirk") },
            ["uair"] = new[] { (0, "Bite"), (7, "Shout"), (18, "Smirk") }, ["dair"] = new[] { (0, "Greed"), (14, "Roar") }, ["dairLand"] = new[] { (0, "Bite"), (8, "Smirk") },
            ["grab"] = new[] { (0, "Sneer"), (16, "Oops"), (28, "Smirk") }, ["dashGrab"] = new[] { (0, "Sneer"), (22, "Oops"), (36, "Smirk") }, ["pivotGrab"] = new[] { (0, "Sneer"), (18, "Oops"), (32, "Smirk") },
            ["pummel"] = new[] { (0, "Smirk"), (4, "Grin") },
            ["fthrow"] = new[] { (0, "Smirk"), (14, "Shout"), (24, "Grin") }, ["bthrow"] = new[] { (0, "Smirk"), (26, "Shout"), (34, "Smirk") },
            ["uthrow"] = new[] { (0, "Smirk"), (16, "Bite"), (27, "Joy"), (42, "Smirk") }, ["dthrow"] = new[] { (0, "Smirk"), (14, "Bite"), (19, "Roar"), (32, "Smirk") },
            ["nspecial"] = new[] { (0, "Hope"), (16, "Bite"), (20, "Hope"), (34, "Smirk") },
            ["sspecial"] = new[] { (0, "Hope"), (9, "Sneer"), (15, "Grin"), (30, "Smirk") },
            ["uspecial"] = new[] { (0, "Bite"), (9, "Joy"), (34, "Oops") },
            ["dspecial"] = new[] { (0, "Smirk"), (12, "Bite"), (18, "Hope"), (40, "Pray"), (52, "Hope") },
            ["slotWin"] = new[] { (0, "Joy"), (22, "Greed") }, ["slotLose"] = new[] { (0, "Flat") },
            ["super1"] = new[] { (0, "Sneer"), (12, "Greed"), (28, "Roar"), (86, "Grin"), (98, "Smirk") },
            ["super2"] = new[] { (0, "Bite"), (16, "Greed"), (80, "Bite"), (84, "Roar"), (96, "Smirk") },
            ["breaker"] = new[] { (0, "Smirk"), (8, "Greed"), (15, "Sneer"), (34, "Grin"), (54, "Smirk") },
            ["breakerThrow"] = new[] { (0, "Greed"), (30, "Joy"), (62, "Smirk") },
            ["getupAttack"] = new[] { (0, "Bite") }, ["getupAttackDown"] = new[] { (0, "Bite") }, ["getupAttackTrip"] = new[] { (0, "Bite") }, ["ledgeAttack"] = new[] { (0, "Bite"), (20, "Sneer"), (32, "Smirk") },
            ["tauntUp"] = new[] { (0, "Smirk"), (40, "Shut"), (84, "Smirk") },
            ["tauntDown"] = new[] { (0, "Hope"), (64, "Grin"), (76, "Shock"), (92, "Flat"), (108, "Smirk") },
            ["tauntSide"] = new[] { (0, "Smirk"), (27, "Hope"), (66, "Pray"), (80, "Grin"), (110, "Smirk") },
            ["tauntLeft"] = new[] { (0, "Smirk"), (62, "Grin"), (90, "Smirk") },
        };

        float JackpotFace(Fighter f, MoveDef m)
        {
            string key = SimWorld.JunkMove(f.move) ? f.move.Substring(0, f.move.Length - 2) : f.move;
            if (!JackpotFaces.TryGetValue(key, out var when)) return 0;
            // with something in his hands: the same feelings, but on this move's own beat (it's quicker or slower than his own)
            string look = when[0].look;
            if (key != f.move)
            {
                int hit = int.MaxValue, last = 0;
                foreach (var hb in m.hitboxes) { hit = Mathf.Min(hit, hb.start); last = Mathf.Max(last, hb.end); }
                if (hit == int.MaxValue) { hit = 9; last = 14; }
                bool smash = key.EndsWith("smash");
                look = f.stateFrame < hit - 1 ? smash ? "Greed" : "Bite" : f.stateFrame <= last + 4 ? smash || f.junk == SimWorld.Bag ? "Roar" : "Shout" : "Smirk";
            }
            else foreach (var (from, l) in when) if (f.stateFrame >= from) look = l;
            float full = m.HasCharge && f.move == "fsmash" ? (float)m.ChargeFraction(f.chargeFrames) : 0;
            switch (look)
            {
                case "Smirk": F(Smile, 0.75f); F(BrowCock, 0.8f); Lids(0.30f); break;
                case "Sneer": F(BrowDown, 0.9f); F(LipUp, 0.7f); F(Smile, 0.4f); F(BrowCock, 0.3f); Lids(0.20f); break;
                case "Bite": F(BrowDown, 1f); F(LipUp, 0.6f); F(LipDown, 0.5f); F(Cheek, 0.4f); Lids(0.22f); break;
                case "Shout": F(BrowDown, 0.9f); F(Jaw, 0.65f); F(LipUp, 0.4f); Lids(0.05f); break;
                case "Roar": F(BrowDown, 1.1f); F(Jaw, 1f); F(LipUp, 0.6f); F(LipDown, 0.4f); Lids(0); break;
                case "Grin": F(Smile, 1f); F(LipUp, 0.7f); F(Cheek, 0.5f); F(BrowDown, 0.4f); F(Jaw, 0.12f); Lids(0.22f); break;
                case "Greed": F(Smile, 0.7f + 0.3f * full); F(LipUp, 0.4f + 0.6f * full); F(LipDown, 0.5f * full); F(BrowDown, 0.7f); F(BrowCock, 0.4f); F(Iris, -0.3f * full); Lids(0.14f - 0.20f * full); break;
                case "Joy": F(Smile, 1f); F(Jaw, 0.8f); F(BrowUp, 0.8f); F(Cheek, 0.5f); Lids(-0.05f); break;
                case "Hope": F(BrowUp, 0.9f); F(Jaw, 0.16f); F(BrowSad, 0.2f); Lids(-0.15f); break;
                case "Pray": F(BrowSad, 0.9f); F(LipDown, 0.4f); F(Cheek, 0.6f); Lids(0.85f); break;
                case "Oops": F(BrowUp, 0.6f); F(BrowCock, 0.7f); F(Frown, 0.4f); Lids(0.10f); break;
                case "Flat": F(BrowCock, 1f); F(Frown, 0.7f); Lids(0.42f); break;
                case "Shock": F(BrowUp, 1f); F(Jaw, 0.7f); Lids(-0.2f); break;
                case "Shut": F(Smile, 0.6f); Lids(1); break;
            }
            return look == "Smirk" ? 0.16f : 0.45f;
        }
    }
}
