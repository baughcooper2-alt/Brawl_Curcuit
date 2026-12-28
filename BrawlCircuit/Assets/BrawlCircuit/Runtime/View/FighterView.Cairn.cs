// =============================================================================
// FighterView.Cairn.cs - Cairn's own touches on his model (CharacterDef.cairn; Sim/Engine/Cairn.cs):
//   * The crystals on his shell, front, braces and brow stand as tall as his bar is full; for his Circuit Breaker those on his back
//     go on growing until they're the size of him, and at the end there's nothing left of them.
//   * Full Plating: the ones on his front and arms stand far out of him, and he shines a little for as long as it holds.
//   * His Circuit Breaker: the clip of his back turning is held at where it's turned to, each volley shaking him over it.
//   * In his shell, a blow he shrugs off rattles it.
//   * Whoever he has hold of is hauled down onto their knees.
//   * His faces, move by move (as approved: tools/fighters/cairn/faces.py).
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        // each cluster: from where to where of the bar it comes up, how big it is at nothing, on his front (Full Plating), in his Circuit Breaker
        static readonly (string bone, float from, float to, float least, float plated, float massive)[] CairnCrystals =
        {
            ("crystal_main", 0, 0.85f, 0.16f, 1.15f, 3.2f), ("crystal_back", 0.10f, 0.90f, 0.10f, 1.15f, 3.4f), ("crystal_side", 0.25f, 1, 0.10f, 1.15f, 3.4f),
            ("crystal_top", 0.35f, 1, 0.10f, 1.2f, 3.6f), ("crystal_low", 0.45f, 1, 0.10f, 1.15f, 3.4f), ("gems.l", 0, 0.7f, 0.45f, 1.7f, 1), ("gems.r", 0, 0.7f, 0.45f, 1.7f, 1),
            ("crystal_front_a", 0.2f, 0.8f, 0.4f, 2.4f, 1), ("crystal_front_b", 0.3f, 0.9f, 0.4f, 2.4f, 1), ("crystal_front_c", 0.4f, 1, 0.4f, 2.4f, 1), ("crystal_brow", 0, 0.6f, 0.7f, 1.7f, 1),
        };
        static readonly (int from, int to, float size)[] CairnHeaves = { (126, 134, 0.3f), (141, 149, 0.65f), (156, 164, 1) }; // it comes out of him in three goes (breaker)
        const int RattleFor = 16, ShotFor = 16;
        static readonly Color CairnShine = new Color(0.015f, 0.11f, 0.105f);

        float cairnBar = 1, cairnPlate, cairnHurt = -1, cairnRattle = 99;
        readonly Dictionary<Transform, (Vector3 p, Quaternion r)> cairnPose = new Dictionary<Transform, (Vector3, Quaternion)>(), cairnFrom = new Dictionary<Transform, (Vector3, Quaternion)>();

        // Hauled down by him: from the moment he has them till he throws them (whoever they are, in their own crouch).
        bool onKnees;
        static bool HauledDown(Fighter f, Fighter partner) => f.state == FState.GRABBED && partner != null && (partner.state == FState.GRAB_HOLD || partner.state == FState.PUMMEL)
            && GameData.Character(partner)?.cairn != null;

        // The clips the game holds or swaps itself.
        bool CairnSel(Fighter f, float fr, out Sel sel)
        {
            sel = default;
            if (def.cairn == null || f.state != FState.SPECIAL) return false;
            if (f.move == def.cairn.turret.aim)
            {
                string key = f.facing < 0 && rig.moves.ContainsKey(f.move + "Left") ? f.move + "Left" : f.move;
                sel = new Sel { key = "move:" + key, clip = rig.moves[key].Item1, value = Mathf.Clamp01(((float)f.backAngle + 90) / 180) };
                return true;
            }
            if (f.move != def.cairn.geode.hold || cairnRattle >= RattleFor) return false;
            sel = State("geodeHit", false, cairnRattle / RattleFor);
            return true;
        }

        // After the pose: his crystals as tall as they are, and the kick of a volley.
        void CairnLook(Fighter f, float dtFrames)
        {
            if (def.cairn == null || body == null) return;
            var s = def.cairn;
            bool match = !puppet && showClip == null; // (a menu, a portrait: as he was made)
            bool special = match && f.state == FState.SPECIAL;
            if ((float)f.percent > cairnHurt && cairnHurt >= 0 && special && f.move == s.geode.hold) cairnRattle = 0; else if (f.hitlag <= 0) cairnRattle += dtFrames;
            cairnHurt = (float)f.percent;

            float want = match ? (float)(f.crystal / s.bar.full) : 1, big = 0;
            if (special && def.breaker != null && f.move == def.breaker.move)
            {
                float was = 0;
                foreach (var (from, to, size) in CairnHeaves) { big = Mathf.Lerp(big, size, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, f.stateFrame + subFrame))); was = size; }
                want = Mathf.Max(want, big / Mathf.Max(0.01f, was));
            }
            else if (special && f.move == s.turret.aim) { want = 1; big = 0.55f + 0.45f * (float)(f.crystal / s.bar.full); }
            cairnBar = Mathf.Lerp(cairnBar, want, 1 - Mathf.Pow(want < cairnBar ? 0.55f : 0.8f, dtFrames));
            cairnPlate = Mathf.MoveTowards(cairnPlate, match && f.plating > 0 ? 1 : 0, dtFrames / 8f);

            float shot = special && f.move == s.turret.aim ? (f.loopFrames + s.turret.every - 1) % s.turret.every + subFrame : ShotFor;
            if (shot < ShotFor) CairnKick(shot);
            float kick = 1 + 0.10f * Mathf.Clamp01(1 - shot / 8);
            foreach (var c in CairnCrystals)
            {
                var b = Bone(c.bone);
                if (b == null) continue;
                float k = Mathf.Lerp(c.least, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(c.from, c.to, cairnBar)));
                k = Mathf.Lerp(k, Mathf.Max(k, c.plated), Mathf.SmoothStep(0, 1, cairnPlate));
                if (big > 0) k *= Mathf.Lerp(1, c.massive, big) * (c.massive > 1 ? kick : 1);
                b.localScale = Vector3.one * k;
            }
        }

        // The shot's clip laid over the aim: how far each bone is in it from where it starts.
        void CairnKick(float at)
        {
            var clip = rig.states.TryGetValue("breakerShot", out var name) ? ClipOf(name) : null;
            if (clip == null) return;
            cairnPose.Clear();
            cairnFrom.Clear();
            foreach (var b in bones.Values) if (b != null) cairnPose[b] = (b.localPosition, b.localRotation);
            clip.Apply(bones, 0);
            foreach (var b in cairnPose.Keys) cairnFrom[b] = (b.localPosition, b.localRotation);
            clip.Apply(bones, at / ShotFor * clip.duration * 0.999f);
            foreach (var kv in cairnPose)
            {
                var from = cairnFrom[kv.Key];
                kv.Key.localRotation = kv.Value.r * (Quaternion.Inverse(from.r) * kv.Key.localRotation);
                kv.Key.localPosition = kv.Value.p + (kv.Key.localPosition - from.p);
            }
        }

        // Full Plating's shine (running out: it flutters).
        Color CairnGlow(Fighter f, float time)
        {
            if (def.cairn == null || cairnPlate <= 0) return Color.black;
            bool last = f.plating > 0 && f.plating < 60;
            return CairnShine * (cairnPlate * (last && !PostFxCalm ? 0.5f + 0.5f * Mathf.Sin(time * 26) : 0.85f + 0.15f * Mathf.Sin(time * 3)));
        }

        // --- His faces ---------------------------------------------------------------------------------------------------------
        static readonly Dictionary<string, (int from, string look)[]> CairnFaces = new Dictionary<string, (int, string)[]>
        {
            ["jab5"] = new[] { (0, "Strain"), (10, "Screwed"), (22, "Wince"), (34, "Calm") },
            ["dashAttack"] = new[] { (0, "Set"), (11, "Screwed"), (24, "Furious"), (46, "Strain"), (56, "Calm") },
            ["fsmash"] = new[] { (0, "Squint"), (18, "Strain"), (24, "Roar"), (38, "Set"), (56, "Calm") },
            ["usmash"] = new[] { (0, "Strain"), (19, "Roar"), (33, "Set"), (50, "Calm") },
            ["dsmash"] = new[] { (0, "Strain"), (22, "Glare"), (28, "Screwed"), (42, "Furious"), (62, "Strain"), (76, "Calm") },
            ["dair"] = new[] { (0, "Set"), (14, "Roar") },
            ["dairLand"] = new[] { (0, "Screwed"), (9, "Strain"), (24, "Calm") },
            ["grab"] = new[] { (0, "Set"), (13, "Bored") },
            ["dashGrab"] = new[] { (0, "Set"), (16, "Bored") },
            ["pivotGrab"] = new[] { (0, "Set"), (15, "Bored") },
            ["pummel"] = new[] { (0, "Bored") },
            ["fthrow"] = new[] { (0, "Bored"), (12, "Strain"), (22, "Shout"), (34, "Calm") },
            ["bthrow"] = new[] { (0, "Strain"), (33, "Screwed"), (48, "Set"), (62, "Calm") },
            ["uthrow"] = new[] { (0, "Strain"), (22, "Shout"), (34, "Smug"), (52, "Calm") },
            ["dthrow"] = new[] { (0, "Bored"), (24, "Glare"), (43, "Roar"), (58, "Bored"), (78, "Calm") },
            ["nspecial"] = new[] { (0, "Set"), (8, "Glare") },
            ["geode"] = new[] { (0, "Glare") },
            ["geodeOut"] = new[] { (0, "Glare"), (8, "Shout"), (15, "Calm") },
            ["sspecial"] = new[] { (0, "Strain"), (13, "Wince"), (19, "Squint"), (32, "Set"), (46, "Calm") },
            ["uspecial"] = new[] { (0, "Strain"), (15, "Screwed"), (28, "Furious") },
            ["dspecial"] = new[] { (0, "Strain"), (25, "Roar"), (40, "Strain"), (60, "Calm") },
            ["dspecialAir"] = new[] { (0, "Strain"), (17, "Roar") },
            ["dspecialLand"] = new[] { (0, "Roar"), (9, "Strain"), (34, "Calm") },
            ["super2"] = new[] { (0, "Screwed"), (29, "Roar"), (46, "Smug"), (66, "Calm") },
            ["breaker"] = new[] { (0, "Set"), (12, "Strain"), (22, "Roar"), (62, "Wince"), (78, "Strain"), (128, "Screwed"), (138, "Strain"), (143, "Screwed"), (153, "Strain"), (159, "Roar"), (184, "Glare") },
            ["breakerAim"] = new[] { (0, "Glare") },
            ["breakerEnd"] = new[] { (0, "Wince"), (24, "Dazed"), (48, "Disgust"), (66, "Calm") },
            ["ledgeAttack"] = new[] { (0, "Strain"), (25, "Roar"), (38, "Strain"), (52, "Calm") },
            ["tauntUp"] = new[] { (0, "Glare"), (22, "Smug"), (66, "Wince"), (76, "Smug"), (112, "Calm") },
            ["tauntDown"] = new[] { (0, "Strain"), (30, "Smug"), (76, "Bored"), (150, "Strain"), (178, "Calm") },
            ["tauntSide"] = new[] { (0, "Set"), (44, "Squint"), (74, "Wince"), (84, "Disgust"), (112, "Smug"), (138, "Calm") },
        };

        float CairnFace(Fighter f)
        {
            if (!CairnFaces.TryGetValue(f.move, out var when)) return 0;
            string look = when[0].look;
            foreach (var (from, l) in when) if (f.stateFrame >= from) look = l;
            if (f.move == def.cairn.geode.hold && cairnRattle < 6) look = "Shut";
            if (f.move == def.cairn.turret.aim && f.loopFrames % def.cairn.turret.every < 8) look = "Strain";
            switch (look)
            {
                case "Set": F(BrowDown, 0.8f); F(Cheek, 0.2f); Lids(0.18f); break;
                case "Strain": F(BrowDown, 1f); F(LipDown, 0.5f); F(Cheek, 0.7f); F(Narrow, 0.2f); Lids(0.34f); break;
                case "Shout": F(BrowDown, 0.95f); F(Jaw, 0.55f); F(LipDown, 0.3f); F(Cheek, 0.4f); break;
                case "Roar": F(BrowDown, 1.1f); F(Jaw, 1f); F(LipDown, 0.4f); F(Cheek, 0.6f); Lids(0.1f); break;
                case "Screwed": F(BrowDown, 1.1f); F(Cheek, 0.9f); F(LipDown, 0.4f); Lids(1f); break;
                case "Wince": F(BrowSad, 0.8f); F(Frown, 0.7f); F(Cheek, 0.7f); F(Jaw, 0.18f); faceTo[LidL] = 1f; faceTo[LidR] = 0.7f; break;
                case "Furious": F(BrowDown, 1f); F(Jaw, 0.45f); F(Frown, 0.5f); Lids(0.05f); break;
                case "Bored": F(Frown, 0.35f); Lids(0.5f); break;
                case "Glare": F(BrowDown, 1f); F(Narrow, 0.2f); Lids(0.36f); break;
                case "Smug": F(BrowCock, 1f); F(Frown, 0.2f); Lids(0.34f); break;
                case "Squint": F(BrowDown, 0.7f); F(Cheek, 0.5f); faceTo[LidL] = 0.92f; faceTo[LidR] = 0.12f; break;
                case "Disgust": F(BrowDown, 0.6f); F(Frown, 1f); F(LipUp, 0.5f); Lids(0.42f); break;
                case "Dazed": F(BrowSad, 0.9f); F(Frown, 0.6f); F(Jaw, 0.3f); faceTo[LidL] = 0.55f; faceTo[LidR] = 0.42f; break;
                case "Shut": F(Cheek, 0.4f); Lids(1); break;
            }
            return look == "Calm" ? 0.14f : 0.45f;
        }
    }
}
