// =============================================================================
// FighterView.Grudge.cs - Grudge's claws on her model: her percent is her power meter, and they glow brighter as she climbs
// (Scrappy hardly at all, Riled steadily, Unhinged hot and flickering). Presentation only.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        const string ClawGlow = "Grudge_Glow";
        Material clawMat;
        Color clawColor;
        bool clawKnown;
        float clawLit;

        void LightClaws(Fighter f, float time, float dtFrames)
        {
            if (def.grudge == null || body == null) return;
            if (!clawKnown)
            {
                clawKnown = true;
                foreach (var r in body.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith(ClawGlow) && r.sharedMaterial != null) { clawMat = r.sharedMaterial; clawColor = clawMat.GetColor("_Color"); }
            }
            if (clawMat == null) return;
            int tier = SimWorld.Tier(f, def);
            // (each tier a step up, and a little more with every percent inside it)
            float inTier = tier == 0 ? (float)(f.percent / def.grudge.at[0]) : tier == 1 ? (float)((f.percent - def.grudge.at[0]) / (def.grudge.at[1] - def.grudge.at[0])) : 1;
            float want = tier == 0 ? 0.10f + 0.10f * inTier : tier == 1 ? 0.45f + 0.15f * inTier : 0.95f;
            clawLit = Mathf.MoveTowards(clawLit, want, dtFrames * 0.05f);
            float flicker = tier == 2 ? 0.85f + 0.15f * Mathf.Sin(time * 22) * Mathf.Sin(time * 7) : tier == 1 ? 0.92f + 0.08f * Mathf.Sin(time * 5) : 1;
            var c = Color.Lerp(clawColor, new Color(1, 0.75f, 0.9f), tier == 2 ? 0.25f : 0);
            clawMat.SetColor("_Color", new Color(c.r, c.g, c.b, clawLit * flicker));
        }
    }
}
