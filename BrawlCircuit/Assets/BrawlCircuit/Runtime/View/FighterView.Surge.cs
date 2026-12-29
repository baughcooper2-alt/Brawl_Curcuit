// A full Surge Meter (Sim/Engine/Surge.cs; FighterView's part): until they unleash their Circuit Breaker or lose it, the
// fighter pulses and glows through the colours: their rim light and a glow over the body cycle the rainbow, and a light
// in the same colour plays over the stage round them, and thin lightning runs over their skin (SkinCurrent.cs). The beat
// quickens in its last 3 seconds. (The HUD's ring round their badge does the same: GameUI.Breaker.cs.) A fighter whose
// models.json profile has a breakerGlow shines that colour in the same way all through their own Circuit Breaker (Aang's
// Avatar State). Presentation only.
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class FighterView
    {
        public const float SurgeBeat = 6; // how fast it pulses (radians a second)
        // The colour it's glowing at `time`, `off` round the wheel from it.
        public static Color SurgeColor(float time, float off = 0, float saturation = 0.85f) => Color.HSVToRGB(Mathf.Repeat(time * 0.45f + off, 1), saturation, 1);

        Light surgeLight;
        SkinCurrent skinCurrent;
        Color[] rimWas; // each material's own rim light, put back when the glow ends (null: not glowing)

        Color? breakerGlow; // (the models.json profile's: glowing through their own Circuit Breaker)

        // In their own Circuit Breaker's move (a profile with a breakerGlow: Aang's Avatar State), they shine that colour.
        bool InBreaker(Fighter f) => breakerGlow.HasValue && f.IsActive && def.breaker != null && f.move == def.breaker.move
                                     && (f.state == FState.SPECIAL || f.state == FState.THROW);

        // Their lightning made ready, before the meter first fills (GameLoop, as a match loads).
        public void ReadySurge()
        {
            if (skinCurrent == null) skinCurrent = SkinCurrent.Make(root.transform);
            skinCurrent.Ready(Model, (float)def.height);
        }

        // The glow to add to this frame's emission (black: none).
        Color SurgeGlow(Fighter f, float time)
        {
            bool breaker = InBreaker(f), full = f.surge >= 100 - 1e-6 && f.IsActive;
            if (full) (skinCurrent != null ? skinCurrent : skinCurrent = SkinCurrent.Make(root.transform)).Keep(Model, (float)def.height, time);
            else if (skinCurrent != null) skinCurrent.Off();
            if (!full && !breaker)
            {
                if (rimWas != null)
                {
                    for (int i = 0; i < mats.Count && i < rimWas.Length; i++) if (mats[i] != null) mats[i].SetColor("_Rim", rimWas[i]);
                    rimWas = null;
                }
                if (surgeLight != null) surgeLight.enabled = false;
                return Color.black;
            }
            if (rimWas == null)
            {
                rimWas = new Color[mats.Count];
                for (int i = 0; i < mats.Count; i++) rimWas[i] = mats[i] != null && mats[i].HasProperty("_Rim") ? mats[i].GetColor("_Rim") : Color.black;
            }
            float beat = breaker ? 4 : SurgeBeat;
            float p = 0.5f + 0.5f * Mathf.Sin(time * beat);
            var c = breaker ? breakerGlow.Value : SurgeColor(time);
            foreach (var m in mats) if (m != null) m.SetColor("_Rim", c * (1.1f + 0.9f * p));
            if (surgeLight == null)
            {
                var go = new GameObject("Surge glow");
                go.transform.SetParent(root.transform, false);
                surgeLight = go.AddComponent<Light>();
                surgeLight.type = LightType.Point;
                surgeLight.shadows = LightShadows.None;
            }
            float h = (float)def.height;
            surgeLight.enabled = true;
            surgeLight.transform.localPosition = new Vector3(0, h * 0.55f, -h * 0.8f);
            surgeLight.range = h * 3.2f;
            surgeLight.color = c;
            surgeLight.intensity = 1.6f + 1.6f * p;
            return c * (0.16f + 0.28f * p);
        }

        // Charging a smash: the rim light pulses white, quicker and brighter as the charge builds (a light outline, so the
        // pose stays readable; the swirl round them is kept small and faint: EffectsView.Moves.cs). A full Surge Meter owns
        // the rim light, so it wins.
        Color[] chargeRimWas;
        void UpdateChargeRim(Fighter f, float time)
        {
            var mv = f.move != null && f.charging && Swinging(f.state) ? def.Move(f.move) : null;
            bool on = mv != null && mv.HasCharge && rimWas == null;
            if (!on)
            {
                if (chargeRimWas != null)
                {
                    for (int i = 0; i < mats.Count && i < chargeRimWas.Length; i++) if (mats[i] != null) mats[i].SetColor("_Rim", chargeRimWas[i]);
                    chargeRimWas = null;
                }
                return;
            }
            if (chargeRimWas == null)
            {
                chargeRimWas = new Color[mats.Count];
                for (int i = 0; i < mats.Count; i++) chargeRimWas[i] = mats[i] != null && mats[i].HasProperty("_Rim") ? mats[i].GetColor("_Rim") : Color.black;
            }
            float k = (float)mv.ChargeFraction(f.chargeFrames);
            float p = 0.5f + 0.5f * Mathf.Sin(time * (10 + 14 * k));
            var c = Color.Lerp(new Color(1f, 0.95f, 0.75f), Color.white, k) * (0.6f + (0.8f + 0.8f * k) * p);
            for (int i = 0; i < mats.Count; i++) if (mats[i] != null) mats[i].SetColor("_Rim", Color.Lerp(chargeRimWas[i], c, 0.5f + 0.5f * k));
        }
    }
}
