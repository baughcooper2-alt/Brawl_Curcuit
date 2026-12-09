// The fighters' looks: what the Toon shader's v2 properties are set to for a models.json profile "look" (FighterView.Stylize).
// Every fighter keeps its own model, colours, posterize, rim and tint; the look only decides how the light sits on it:
//   cartoon  Cartman, the M&M's, Pops, Sassy, Ralph, the crewmate...: a soft step between lit and shade, a small plastic
//            highlight, the ink line as it was
//   anime    Naruto, Rock Lee, Aang, Jack: a crisp cel step with a darker second tone in the deepest shade, a tight
//            specular, the ink line tinted toward the colour under it
//   metal    Master Chief, Iron Man, WALL-E, Luxo Jr.: smooth shading, no colour steps, a strong specular and a sheen of
//            the sky and ground at grazing angles (armour, chrome, enamel)
//   fantasy  the Hollow Knight, Po, Cuphead, Bill, Beast Boy, Diamondhead: a soft cel step, a faint second tone, a glossy touch
//   plastic  Buzz, Lego, Brik: a cartoon step with a hard shiny highlight (moulded plastic)
//   pixel    Terraria Guy: nothing added (his flat pixel-art pieces stay flat)
// The speculars and sheen follow the REFLECTIONS setting (Gfx: global _BC_Reflect). Presentation only.
using UnityEngine;

namespace BrawlCircuit.Render
{
    public static class Looks
    {
        public static readonly string[] All = { "cartoon", "anime", "metal", "fantasy", "plastic", "pixel" };

        static readonly int ShadeSoft = Shader.PropertyToID("_ShadeSoft"), Band2 = Shader.PropertyToID("_Band2"), Spec = Shader.PropertyToID("_Spec"),
            Gloss = Shader.PropertyToID("_Gloss"), Cutoff = Shader.PropertyToID("_Cutoff"), Metal = Shader.PropertyToID("_Metal"), OutlineMix = Shader.PropertyToID("_OutlineMix"), Posterize = Shader.PropertyToID("_Posterize");

        public static bool Known(string look) => System.Array.IndexOf(All, look ?? "") >= 0;

        public static void Apply(Material m, string look)
        {
            if (m == null || !m.HasProperty(ShadeSoft)) return;
            bool decal = m.HasProperty(Cutoff) && m.GetFloat(Cutoff) > 0; // (a cut-out card, an eye or a mouth: no highlight across it)
            float soft = 0.1f, band2 = 0, spec = 0.08f, gloss = 26, metal = 0, outMix = 0;
            switch (look)
            {
                case "anime": soft = 0.02f; band2 = 0.8f; spec = 0.18f; gloss = 70; outMix = 0.35f; break;
                case "metal": soft = 0.28f; spec = 0.5f; gloss = 44; metal = 0.5f; break;
                case "fantasy": soft = 0.14f; band2 = 0.35f; spec = 0.12f; gloss = 36; break;
                case "plastic": soft = 0.08f; spec = 0.3f; gloss = 60; break;
                case "pixel": soft = 0; spec = 0; break;
            }
            m.SetFloat(ShadeSoft, soft);
            m.SetFloat(Band2, band2);
            m.SetFloat(Spec, decal ? 0 : spec);
            m.SetFloat(Gloss, gloss);
            m.SetFloat(Metal, decal ? 0 : metal);
            m.SetFloat(OutlineMix, outMix);
            if (look == "metal") m.SetFloat(Posterize, 64); // (no colour steps across a curved plate)
        }
    }
}
