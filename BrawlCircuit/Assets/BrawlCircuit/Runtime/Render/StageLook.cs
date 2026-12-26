// =============================================================================
// StageLook.cs - a stage's whole look in one block (stage JSON "look"; docs/rendering-look-plan.md): its light, its
// shadows, its air, its bloom and its grade. A new map needs only this block. Every field is optional; a stage
// without the block renders exactly as before (the older "lighting" and "grade" blocks still work, and every shader
// input this sets is 0 = off).
//
//   "key":     {"color", "intensity" (x the scene's), "pitch", "yaw" (the sun's direction, degrees)}
//   "fill":    {"color", "intensity", "dir": [x, y, z] (toward the fill)}: a shadowless wrap light from the other side,
//              a shader term (Toon, SceneryLit), not a second Light: no extra draw call
//   "ambient": {"sky", "equator", "ground"}: the trilight ambient, as written
//   "rim":     {"color", "amount" (0..1.5), "side" (-1 left .. 1 right)}: the stage rim on the fighters
//   "shadows": {"strength" (0..1), "color" (what shade leans toward), "tint" (0..1, how far), "contact" (the discs
//              under the fighters, 0..1), "contactSize" (x their usual size)}
//   "set":     {"shade" (0..1, how much the light shapes the set; else each material's own), "gloss" (0..1, a sheen
//              on up-facing surfaces)}
//   "fog":     {"color", "near", "far" (depth behind the fighters' plane), "amount" (0..1), "heightTop",
//              "heightBottom" (world y: fog thickens below the top, full at the bottom), "heightAmount" (0..1),
//              "glow", "glowY", "glowWidth", "glowAmount" (a band of light in the air at a height)}
//   "back":    {"near", "far" (depth: from where the set counts as background, fully by far), "saturation", "contrast",
//              "dim" (0.2..1 each: how much of its colour, contrast and light the background keeps), "tone" (the colour its
//              contrast closes in on), "crowd" (0.2..1, the crowd's own dimming on top), "soft" (0..3, texture detail
//              softened, in mip levels), "sky" (0.2..1.2, the painted sky's light)}: quieter than the fighters
//   "bounce":  {"color", "amount" (0..1), "height"}: the floor's light coming back up onto the fighters, gone "height" up
//   "bloom":   {"threshold" (0.4..1), "knee" (0.02..0.5), "intensity" (0..1.5), "tint"}
//   "grade":   {"exposure", "contrast", "saturation", "warmth", "vignette", "shoulder", "calm", "shadows" / "highlights"
//              (split tone colours) + "tone", "lift" / "gamma" / "gain" ([r, g, b] curves), "lut" + "lutAmount"}
// StageLighting applies the light, shadows, set and fog (shader globals, put back as the stage goes); StageGrade.For
// turns the bloom and grade into the post stack's settings. Presentation only: the sim never reads it.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Render
{
    public class StageLook
    {
        // the light
        public bool hasKey, hasDir, hasFill, hasAmbient, hasRim;
        public Color key = Color.white; public float keyIntensity = 1, pitch = 50, yaw = -30;
        public Color fill = Color.black; public float fillIntensity; public Vector3 fillDir = new Vector3(0.7f, 0.15f, -0.7f);
        public Color ambSky, ambEquator, ambGround;
        public Color rim = Color.white; public float rimAmt = 0.55f, rimSide = -0.4f;
        // shadows
        public float shadowStrength = -1, shadowTint, contact = -1, contactSize = 1;
        public Color shadowColor = new Color(0.05f, 0.07f, 0.16f);
        // the set
        public float setShade = -1, gloss;
        // the air
        public Color fogColor = new Color(0.5f, 0.55f, 0.65f), glow = Color.black;
        public float fogNear = 150, fogFar = 1400, fogAmt, heightTop = -20, heightBottom = -260, heightAmt, glowY, glowWidth = 60, glowAmt;
        // the background, quieter than the fighters
        public float backNear = 90, backFar = 320, backSat = 1, backContrast = 1, backDim = 1, backCrowd = 1, backSoft, backSky = 1;
        public Color backTone = new Color(0.4f, 0.42f, 0.48f);
        // the floor's light on the fighters
        public Color bounce = Color.black; public float bounceAmt, bounceHeight = 40;
        // the post stack's part (StageGrade.For)
        public object bloom, grade;

        public static StageLook Parse(object o)
        {
            if (o == null) return null;
            var l = new StageLook { bloom = Json.Obj(o, "bloom"), grade = Json.Obj(o, "grade") };
            if (Json.Obj(o, "key") is object k)
            {
                l.hasKey = true;
                l.key = Col(k, "color", l.key);
                l.keyIntensity = F(k, "intensity", 1);
                l.hasDir = Json.Has(k, "pitch") || Json.Has(k, "yaw");
                l.pitch = F(k, "pitch", l.pitch); l.yaw = F(k, "yaw", l.yaw);
            }
            if (Json.Obj(o, "fill") is object f)
            {
                l.hasFill = true;
                l.fill = Col(f, "color", Color.white);
                l.fillIntensity = F(f, "intensity", 0.3f);
                l.fillDir = V3(f, "dir", l.fillDir).normalized;
            }
            if (Json.Obj(o, "ambient") is object a)
            {
                l.hasAmbient = true;
                l.ambEquator = Col(a, "equator", new Color(0.45f, 0.48f, 0.6f));
                l.ambSky = Col(a, "sky", l.ambEquator * 1.15f);
                l.ambGround = Col(a, "ground", l.ambEquator * 0.7f);
            }
            if (Json.Obj(o, "rim") is object r)
            {
                l.hasRim = true;
                l.rim = Col(r, "color", l.rim);
                l.rimAmt = F(r, "amount", l.rimAmt);
                l.rimSide = F(r, "side", l.rimSide);
            }
            if (Json.Obj(o, "shadows") is object s)
            {
                l.shadowStrength = F(s, "strength", -1);
                l.shadowColor = Col(s, "color", l.shadowColor);
                l.shadowTint = F(s, "tint", Json.Has(s, "color") ? 0.6f : 0);
                l.contact = F(s, "contact", -1);
                l.contactSize = F(s, "contactSize", 1);
            }
            if (Json.Obj(o, "set") is object st)
            {
                l.setShade = F(st, "shade", -1);
                l.gloss = F(st, "gloss", 0);
            }
            if (Json.Obj(o, "fog") is object fg)
            {
                l.fogColor = Col(fg, "color", l.fogColor);
                l.fogNear = F(fg, "near", l.fogNear); l.fogFar = F(fg, "far", l.fogFar);
                l.fogAmt = F(fg, "amount", 0);
                l.heightTop = F(fg, "heightTop", l.heightTop); l.heightBottom = F(fg, "heightBottom", l.heightBottom);
                l.heightAmt = F(fg, "heightAmount", 0);
                l.glow = Col(fg, "glow", l.fogColor);
                l.glowY = F(fg, "glowY", 0); l.glowWidth = F(fg, "glowWidth", 60);
                l.glowAmt = F(fg, "glowAmount", 0);
            }
            if (Json.Obj(o, "back") is object bk)
            {
                l.backNear = F(bk, "near", l.backNear); l.backFar = F(bk, "far", l.backFar);
                l.backSat = F(bk, "saturation", 1); l.backContrast = F(bk, "contrast", 1); l.backDim = F(bk, "dim", 1);
                l.backCrowd = F(bk, "crowd", 1); l.backSoft = F(bk, "soft", 0); l.backSky = F(bk, "sky", 1);
                l.backTone = Col(bk, "tone", l.backTone);
            }
            if (Json.Obj(o, "bounce") is object bc)
            {
                l.bounce = Col(bc, "color", Color.gray);
                l.bounceAmt = F(bc, "amount", 0.4f);
                l.bounceHeight = F(bc, "height", l.bounceHeight);
            }
            return l;
        }

        // Within what the picture can take (the stage files are checked against these: Tests GraphicsChecks).
        public static bool InRange(object o, out string why)
        {
            why = null;
            if (o == null) return true;
            var l = Parse(o);
            bool Out(float v, float lo, float hi) => v < lo || v > hi;
            if (Out(l.keyIntensity, 0.3f, 2)) why = "key intensity " + l.keyIntensity + " (0.3..2)";
            else if (Out(l.pitch, 10, 89)) why = "key pitch " + l.pitch + " (10..89)";
            else if (Out(l.fillIntensity, 0, 1)) why = "fill intensity " + l.fillIntensity + " (0..1)";
            else if (Out(l.rimAmt, 0, 1.5f)) why = "rim amount " + l.rimAmt + " (0..1.5)";
            else if (l.shadowStrength >= 0 && l.shadowStrength > 1) why = "shadow strength " + l.shadowStrength + " (0..1)";
            else if (Out(l.shadowTint, 0, 1)) why = "shadow tint " + l.shadowTint + " (0..1)";
            else if (l.contact > 1) why = "contact " + l.contact + " (0..1)";
            else if (Out(l.contactSize, 0.5f, 2)) why = "contactSize " + l.contactSize + " (0.5..2)";
            else if (l.setShade > 1) why = "set shade " + l.setShade + " (0..1)";
            else if (Out(l.gloss, 0, 1)) why = "set gloss " + l.gloss + " (0..1)";
            else if (Out(l.fogAmt, 0, 1) || Out(l.heightAmt, 0, 1) || Out(l.glowAmt, 0, 1)) why = "fog amounts (0..1)";
            else if (l.fogFar <= l.fogNear) why = "fog far " + l.fogFar + " must be past near " + l.fogNear;
            else if (l.heightTop <= l.heightBottom) why = "fog heightTop " + l.heightTop + " must be above heightBottom " + l.heightBottom;
            else if (l.backFar <= l.backNear) why = "back far " + l.backFar + " must be past near " + l.backNear;
            else if (Out(l.backSat, 0.2f, 1) || Out(l.backContrast, 0.2f, 1) || Out(l.backDim, 0.2f, 1) || Out(l.backCrowd, 0.2f, 1)) why = "back saturation / contrast / dim / crowd (0.2..1)";
            else if (Out(l.backSoft, 0, 3) || Out(l.backSky, 0.2f, 1.2f)) why = "back soft (0..3) / sky (0.2..1.2)";
            else if (Out(l.bounceAmt, 0, 1) || Out(l.bounceHeight, 5, 200)) why = "bounce amount (0..1) / height (5..200)";
            else StageGrade.InRange(StageGrade.FromLook(l), out why);
            return why == null;
        }

        static float F(object o, string k, float fb) => (float)Json.Num(o, k, fb);
        static Color Col(object o, string k, Color fb)
        {
            string s = Json.Str(o, k);
            return !string.IsNullOrEmpty(s) && ColorUtility.TryParseHtmlString("#" + s.TrimStart('#'), out var c) ? c : fb;
        }
        static Vector3 V3(object o, string k, Vector3 fb)
        {
            var a = Json.Arr(o, k);
            return a != null && a.Count >= 3 ? new Vector3((float)(double)a[0], (float)(double)a[1], (float)(double)a[2]) : fb;
        }
        internal static Color RgbArr(List<object> a, Color fb) => a != null && a.Count >= 3 ? new Color((float)(double)a[0], (float)(double)a[1], (float)(double)a[2]) : fb;
    }
}
