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
        RigInfo plainRig, reconRig;
        Dictionary<string, float> plainStrides, reconStrides;

        // Which of the two sets of clips he's on, before this frame's pose is picked.
        void ReconRig(Fighter f)
        {
            if (def.recon == null || rig == null) return;
            if (rig != plainRig && rig != reconRig) // (the first time, or the Move Lab gave this view a rig of its own)
            {
                plainRig = rig;
                plainStrides ??= strides;
                string prefix = def.recon.pose + ":";
                reconRig = new RigInfo { anims = rig.anims, rootBone = rig.rootBone, procedural = rig.procedural, moves = new Dictionary<string, (string, float)>(rig.moves), hold = rig.hold, limbs = rig.limbs };
                reconStrides = new Dictionary<string, float>(plainStrides);
                foreach (var kv in rig.states) reconRig.states[kv.Key] = kv.Value;
                foreach (var kv in rig.states) if (kv.Key.StartsWith(prefix)) reconRig.states[kv.Key.Substring(prefix.Length)] = kv.Value;
                foreach (var kv in rig.moves) if (kv.Key.StartsWith(prefix)) reconRig.moves[kv.Key.Substring(prefix.Length)] = kv.Value;
                foreach (var kv in plainStrides) if (kv.Key.StartsWith(prefix)) reconStrides[kv.Key.Substring(prefix.Length)] = kv.Value;
            }
            bool recon = f.recon && !puppet; // (a cutscene's puppet wears them, but moves as its script says)
            rig = recon ? reconRig : plainRig;
            strides = recon ? reconStrides : plainStrides;
        }

        const float FlipFrames = 7, GlowFrames = 9;
        float gogglesDown, gogglesGlow;       // 0 up .. 1 over his eyes; 0 dark .. 1 throwing their light ahead
        bool wornKnown;
        Transform gogglesBone, glowBone;
        (Vector3 p, Quaternion r, Vector3 s) worn, wornGlow;

        // After the pose is set: the goggles over his eyes, whatever clip is playing.
        void WearGoggles(Fighter f, float dtFrames)
        {
            if (def.recon == null || def.recon.pose != "recon" || reconRig == null) return;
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
            var clip = reconRig.states.TryGetValue("walkSlow", out var name) ? ClipOf(name) : null;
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
