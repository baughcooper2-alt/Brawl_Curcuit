// =============================================================================
// FighterView.Flow.cs - a look that never settles on one colour (SkinProfile.flow, Scourge's AURORA): it fades from its own colours to
// a first table's, on to a second's, and back the same way, so no two neighbours clash. It rests a moment on each. Real
// time drives it (not the match's, which slows and stops), so it never jumps between screens and everybody in that look is in step.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        static readonly int SkinOnId = Shader.PropertyToID("_SkinOn"), SkinMixId = Shader.PropertyToID("_SkinMix"), RimId = Shader.PropertyToID("_Rim");
        List<Material> flowMats;
        float flowSeconds;
        Color flowOwn, flowFirst, flowSecond; // the rim light at each stop

        // How far a look `seconds` long is on to its first table, and from there on to its second.
        public static (float first, float second) FlowAt(float time, float seconds)
        {
            float leg = Mathf.Repeat(time / seconds, 1) * 4; // there in two legs, back in two
            if (leg > 2) leg = 4 - leg;
            return (Mathf.SmoothStep(0, 1, leg), Mathf.SmoothStep(0, 1, leg - 1));
        }

        void FlowOn(Material m, SkinProfile skin, Color sig)
        {
            SkinTable first = SkinTable.Get(skin.flow[0]), second = SkinTable.Get(skin.flow[skin.flow.Length - 1]);
            if (first == null || second == null) return;
            m.SetTexture("_Skin", first.texture);
            m.SetTexture("_SkinTo", second.texture);
            flowSeconds = skin.flowSeconds;
            flowOwn = sig * rimAmt;
            flowFirst = first.Paint(sig) * rimAmt;
            flowSecond = second.Paint(sig) * rimAmt;
            (flowMats ??= new List<Material>()).Add(m);
        }

        void UpdateFlow()
        {
            if (flowMats == null) return;
            var (first, second) = FlowAt(Time.unscaledTime, flowSeconds);
            var rim = Color.Lerp(Color.Lerp(flowOwn, flowFirst, first), flowSecond, second);
            foreach (var m in flowMats)
            {
                m.SetFloat(SkinOnId, first);
                m.SetFloat(SkinMixId, second);
                m.SetColor(RimId, rim);
            }
        }
    }
}
