// =============================================================================
// FighterView.Recon.cs - Kaiser's Recon Mode on his model (CharacterDef.recon, Fighter.recon):
//   * While his goggles are down, the states his rig lists as "recon:<state>" (the crouched stack walk, the upright run...) stand
//     in for the plain ones, strides and all. Everything else is shared by both modes.
//   * The goggles themselves are worn over his eyes in every pose, his shared normals included: the goggles bone is set as his
//     recon walk wears it, eased down (or back up) as he flips them. The glow they throw ahead shows while he's on the prowl
//     (standing, moving, crouching), not in the middle of a kick.
// Koko's Hand Stance (pose "hands") is the same swap, his moves too: a move listed as "hands:<clip key>" is the way he does it with
// both blasters in his own hands.
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        RigInfo plainRig;
        Dictionary<string, float> plainStrides;
        readonly Dictionary<string, (RigInfo rig, Dictionary<string, float> strides)> stanceRigs = new(); // each stance's own set of clips, once worn

        // Which stance's clips he moves by: the goggles', Koko's hands, Darwin with one gauntlet on or both ("g1", "g2"). Null: his plain ones.
        string StanceOf(Fighter f)
        {
            if (puppet) return null; // (a cutscene's puppet wears them, but moves as its script says)
            if (def.recon != null) return f.recon ? def.recon.pose : null;
            int on = (f.gauntletR > 0 ? 1 : 0) + (f.gauntletL > 0 ? 1 : 0);
            return on == 0 ? null : on == 1 ? "g1" : "g2";
        }

        // Which of his sets of clips he's on, before this frame's pose is picked.
        void ReconRig(Fighter f)
        {
            if (def.recon == null && def.gauntlets == null || rig == null) return;
            bool known = rig == plainRig;
            foreach (var kv in stanceRigs) known |= kv.Value.rig == rig;
            if (!known) // (the first time, or the Move Lab gave this view a rig of its own)
            {
                plainRig = rig;
                plainStrides ??= strides;
                stanceRigs.Clear();
            }
            string stance = StanceOf(f);
            if (stance == null) { rig = plainRig; strides = plainStrides; return; }
            if (!stanceRigs.TryGetValue(stance, out var s))
            {
                string prefix = stance + ":";
                s.rig = new RigInfo { anims = plainRig.anims, rootBone = plainRig.rootBone, procedural = plainRig.procedural, moves = new Dictionary<string, (string, float)>(plainRig.moves), hold = plainRig.hold, limbs = plainRig.limbs };
                s.strides = new Dictionary<string, float>(plainStrides);
                foreach (var kv in plainRig.states) s.rig.states[kv.Key] = kv.Value;
                foreach (var kv in plainRig.states) if (kv.Key.StartsWith(prefix)) s.rig.states[kv.Key.Substring(prefix.Length)] = kv.Value;
                foreach (var kv in plainRig.moves) if (kv.Key.StartsWith(prefix)) s.rig.moves[kv.Key.Substring(prefix.Length)] = kv.Value;
                foreach (var kv in plainStrides) if (kv.Key.StartsWith(prefix)) s.strides[kv.Key.Substring(prefix.Length)] = kv.Value;
                stanceRigs[stance] = s;
            }
            rig = s.rig;
            strides = s.strides;
        }

        const float FlipFrames = 7, GlowFrames = 9;
        float gogglesDown, gogglesGlow;       // 0 up .. 1 over his eyes; 0 dark .. 1 throwing their light ahead
        bool wornKnown;
        Transform gogglesBone, glowBone;
        (Vector3 p, Quaternion r, Vector3 s) worn, wornGlow;

        // After the pose is set: the goggles over his eyes, whatever clip is playing.
        void WearGoggles(Fighter f, float dtFrames)
        {
            if (def.recon == null || def.recon.pose != "recon") return;
            gogglesDown = Mathf.MoveTowards(gogglesDown, f.recon ? 1 : 0, puppet ? 1 : dtFrames / FlipFrames);
            bool prowling = f.recon && !puppet && (f.state == FState.IDLE || f.state == FState.WALK || f.state == FState.DASH || f.state == FState.RUN || f.state == FState.CROUCH || f.state == FState.TURN);
            gogglesGlow = Mathf.MoveTowards(gogglesGlow, prowling ? 1 : 0, dtFrames / GlowFrames);
            if (gogglesDown <= 0) return;
            if (!wornKnown) LearnGoggles();
            if (gogglesBone == null) return;
            float k = Mathf.SmoothStep(0, 1, gogglesDown);
            gogglesBone.localPosition = Vector3.Lerp(gogglesBone.localPosition, worn.p, k);
            gogglesBone.localRotation = Quaternion.Slerp(gogglesBone.localRotation, worn.r, k);
            gogglesBone.localScale = Vector3.Lerp(gogglesBone.localScale, worn.s, k);
            if (glowBone == null) return;
            glowBone.localPosition = wornGlow.p;
            glowBone.localRotation = wornGlow.r;
            glowBone.localScale = Vector3.Max(wornGlow.s * (k * gogglesGlow), Vector3.one * 0.01f);
        }

        // How his recon walk wears them (read once; every bone put back).
        void LearnGoggles()
        {
            wornKnown = true;
            var clip = rig.states.TryGetValue(def.recon.pose + ":walkSlow", out var name) ? ClipOf(name) : null;
            if (clip == null || !bones.TryGetValue("goggles", out var g) || g == null) return;
            bones.TryGetValue("goggle_beam", out glowBone);
            var saved = new List<(Transform t, Vector3 p, Quaternion r, Vector3 s)>();
            foreach (var t in bones.Values) if (t != null) saved.Add((t, t.localPosition, t.localRotation, t.localScale));
            clip.Apply(bones, 0);
            worn = (g.localPosition, g.localRotation, g.localScale);
            if (glowBone != null) wornGlow = (glowBone.localPosition, glowBone.localRotation, glowBone.localScale);
            foreach (var (t, p, r, s) in saved) { t.localPosition = p; t.localRotation = r; t.localScale = s; }
            gogglesBone = g;
        }
    }
}
