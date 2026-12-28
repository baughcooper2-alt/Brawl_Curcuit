// =============================================================================
// FighterView.Forms.cs - a fighter with more than one set of clips: the states and moves its rig lists under a form's name ("recon:walk", "away:bair")
// stand in for the plain ones, strides and all, while it's in that form. Everything it doesn't list is shared by all.
//   recon:  Kaiser with his goggles down (Fighter.recon; the form's name is CharacterDef.recon.pose)
//   hands:  Koko with both blasters in his own hands (the same flag)
//   g1, g2: Darwin with one gauntlet on, or both (Fighter.gauntletL / gauntletR)
//   away:   Scourge with his anchor out on its chain (Fighter.anchorOut)
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        RigInfo plainRig;
        Dictionary<string, float> plainStrides;
        readonly Dictionary<string, (RigInfo rig, Dictionary<string, float> strides)> formRigs = new(); // each form's own set of clips, once worn

        // The form whose clips it moves by; null: its plain ones.
        string FormOf(Fighter f)
        {
            if (puppet) return null; // (a cutscene's puppet moves as its script says)
            if (def.recon != null) return f.recon ? def.recon.pose : null;
            if (def.anchor != null) return f.anchorOut ? "away" : null;
            if (def.gauntlets == null) return null;
            int on = (f.gauntletR > 0 ? 1 : 0) + (f.gauntletL > 0 ? 1 : 0);
            return on == 0 ? null : on == 1 ? "g1" : "g2";
        }

        // Which of its sets of clips it's on, before this frame's pose is picked.
        void PickForm(Fighter f)
        {
            if (def.recon == null && def.anchor == null && def.gauntlets == null || rig == null) return;
            bool known = rig == plainRig;
            foreach (var kv in formRigs) known |= kv.Value.rig == rig;
            if (!known) // (the first time, or the Move Lab gave this view a rig of its own)
            {
                plainRig = rig;
                plainStrides ??= strides;
                formRigs.Clear();
            }
            string form = FormOf(f);
            if (form == null) { rig = plainRig; strides = plainStrides; return; }
            if (!formRigs.TryGetValue(form, out var s))
            {
                string prefix = form + ":";
                s.rig = new RigInfo { anims = plainRig.anims, rootBone = plainRig.rootBone, procedural = plainRig.procedural, hold = plainRig.hold, limbs = plainRig.limbs };
                s.strides = new Dictionary<string, float>();
                Overlay(plainRig.states, s.rig.states, prefix);
                Overlay(plainRig.moves, s.rig.moves, prefix);
                Overlay(plainStrides, s.strides, prefix);
                formRigs[form] = s;
            }
            rig = s.rig;
            strides = s.strides;
        }

        static void Overlay<T>(Dictionary<string, T> plain, Dictionary<string, T> form, string prefix)
        {
            foreach (var kv in plain) form[kv.Key] = kv.Value;
            foreach (var kv in plain) if (kv.Key.StartsWith(prefix)) form[kv.Key.Substring(prefix.Length)] = kv.Value;
        }
    }
}
