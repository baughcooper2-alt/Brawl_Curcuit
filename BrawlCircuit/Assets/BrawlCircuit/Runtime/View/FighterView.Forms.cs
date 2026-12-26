// =============================================================================
// FighterView.Forms.cs - a fighter with two sets of clips: the states and moves its rig lists under a form's name ("recon:walk", "away:bair")
// stand in for the plain ones, strides and all, while it's in that form. Everything it doesn't list is shared by both.
//   recon:  Kaiser with his goggles down (Fighter.recon; the form's name is CharacterDef.recon.pose)
//   hands:  Koko with both blasters in his own hands (the same flag)
//   away:   Scourge with his anchor out on its chain (Fighter.anchorOut)
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        RigInfo plainRig, formRig;
        Dictionary<string, float> plainStrides, formStrides;

        // Which of the two sets of clips it's on, before this frame's pose is picked.
        void PickForm(Fighter f)
        {
            string prefix = def.recon != null ? def.recon.pose + ":" : def.anchor != null ? "away:" : null;
            if (prefix == null || rig == null) return;
            if (rig != plainRig && rig != formRig) // (the first time, or the Move Lab gave this view a rig of its own)
            {
                plainRig = rig;
                plainStrides ??= strides;
                formRig = new RigInfo { anims = rig.anims, rootBone = rig.rootBone, procedural = rig.procedural, hold = rig.hold, limbs = rig.limbs };
                formStrides = new Dictionary<string, float>(plainStrides);
                Overlay(rig.states, formRig.states, prefix);
                Overlay(rig.moves, formRig.moves, prefix);
                Overlay(plainStrides, formStrides, prefix);
            }
            bool on = !puppet && (f.recon || f.anchorOut); // (a cutscene's puppet moves as its script says)
            rig = on ? formRig : plainRig;
            strides = on ? formStrides : plainStrides;
        }

        static void Overlay<T>(Dictionary<string, T> plain, Dictionary<string, T> form, string prefix)
        {
            foreach (var kv in plain) form[kv.Key] = kv.Value;
            foreach (var kv in plain) if (kv.Key.StartsWith(prefix)) form[kv.Key.Substring(prefix.Length)] = kv.Value;
        }
    }
}
