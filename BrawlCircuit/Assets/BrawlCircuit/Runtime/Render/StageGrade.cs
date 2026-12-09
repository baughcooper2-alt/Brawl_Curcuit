// A stage's colour grade: how the post-processing stack (PostFx) finishes its picture. Read from the stage JSON's
// "grade" block (every number optional; the defaults are the game's neutral look, a touch of contrast and colour):
//   exposure 1, contrast 1.04, saturation 1.06, warmth 0 (-1 cool .. 1 warm), lift 0 (raises the blacks a little:
//   night sets), vignette 0.1, bloom 0.55 (how strong), bloomThreshold 0.78 (how bright a pixel must be to glow),
//   bloomTint "ffffff", shoulder 1 (highlights roll off instead of clipping), ao 0.4 (how dark the ambient
//   occlusion goes, when it's on).
// And the stage's air and tone (filled in per stage by Complete when not given):
//   fog (0..0.5: how far the far scenery fades toward fogColor, by depth past the fighters), fogColor "rrggbb" (the
//   stage's fog colour), calm (0..0.4: how much the scenery behind the fighters is softened, a little less saturated and
//   contrasty, so they stand out), shadowTint / highTint "rrggbb" + tone (0..0.4: split toning, the shadows and the
//   highlights leaned toward the stage's own colours), lut (a colour lookup strip in StreamingAssets/luts/<name>.png:
//   size² x size, e.g. 1024x32) + lutAmt (0..1), shafts {"at": [x, y, z] the light's world point, "color", "amt" 0..1}
//   (light shafts streaming from it past whatever's in front).
// Presentation only: nothing in the sim reads it.
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Render
{
    public class StageGrade
    {
        public float exposure = 1, contrast = 1.04f, saturation = 1.06f, warmth, lift, vignette = 0.1f;
        public float bloom = 0.55f, bloomThreshold = 0.78f, shoulder = 1, ao = 0.4f;
        public Color bloomTint = Color.white;
        public float fog = -1, calm = -1, tone = -1, lutAmt = 1, shaftAmt;
        public Color fogColor = new Color(0.7f, 0.78f, 0.9f), shadowTint = Color.white, highTint = Color.white, shaftColor = new Color(1f, 0.95f, 0.8f);
        public bool hasFogColor, hasTints;
        public string lut;
        public Vector3 shaftAt;

        public static StageGrade Default => new StageGrade();

        public static StageGrade Parse(object o)
        {
            var g = new StageGrade();
            if (o == null) return g;
            g.exposure = (float)Json.Num(o, "exposure", g.exposure);
            g.contrast = (float)Json.Num(o, "contrast", g.contrast);
            g.saturation = (float)Json.Num(o, "saturation", g.saturation);
            g.warmth = (float)Json.Num(o, "warmth", g.warmth);
            g.lift = (float)Json.Num(o, "lift", g.lift);
            g.vignette = (float)Json.Num(o, "vignette", g.vignette);
            g.bloom = (float)Json.Num(o, "bloom", g.bloom);
            g.bloomThreshold = (float)Json.Num(o, "bloomThreshold", g.bloomThreshold);
            g.shoulder = (float)Json.Num(o, "shoulder", g.shoulder);
            g.ao = (float)Json.Num(o, "ao", g.ao);
            string tint = Json.Str(o, "bloomTint");
            if (!string.IsNullOrEmpty(tint) && ColorUtility.TryParseHtmlString("#" + tint.TrimStart('#'), out var c)) g.bloomTint = c;
            g.fog = (float)Json.Num(o, "fog", -1);
            g.calm = (float)Json.Num(o, "calm", -1);
            g.tone = (float)Json.Num(o, "tone", -1);
            g.lut = Json.Str(o, "lut");
            g.lutAmt = (float)Json.Num(o, "lutAmt", 1);
            if (Col(Json.Str(o, "fogColor"), out var fc)) { g.fogColor = fc; g.hasFogColor = true; }
            if (Col(Json.Str(o, "shadowTint"), out var st)) { g.shadowTint = st; g.hasTints = true; }
            if (Col(Json.Str(o, "highTint"), out var ht)) { g.highTint = ht; g.hasTints = true; }
            var sh = Json.Obj(o, "shafts");
            if (sh != null && Json.Arr(sh, "at") is System.Collections.Generic.List<object> at && at.Count >= 3)
            {
                g.shaftAt = new Vector3((float)(double)at[0], (float)(double)at[1], (float)(double)at[2]);
                g.shaftAmt = (float)Json.Num(sh, "amt", 0.35);
                if (Col(Json.Str(sh, "color"), out var sc)) g.shaftColor = sc;
            }
            return g;
        }

        static bool Col(string s, out Color c)
        {
            c = Color.white;
            return !string.IsNullOrEmpty(s) && ColorUtility.TryParseHtmlString("#" + s.TrimStart('#'), out c);
        }

        // The stage's defaults for what its grade doesn't say: a little depth fog in its fog colour and calm behind the
        // fighters (less on a painted living stage, whose painting has its own air), and a gentle split tone from its light
        // (StageLighting: the shadows toward its sky, the highlights toward its sun).
        public StageGrade Complete(Sim.StageDef st, StageLighting light)
        {
            bool painted = st.living != null;
            if (fog < 0) fog = painted ? 0.05f : 0.1f;
            if (calm < 0) calm = 0.1f;
            if (!hasFogColor) fogColor = st.fog > 0 ? new Color(((st.fog >> 16) & 255) / 255f, ((st.fog >> 8) & 255) / 255f, (st.fog & 255) / 255f) : fogColor;
            if (!hasTints && light != null) { shadowTint = light.Rim; highTint = light.Key; }
            if (tone < 0) tone = hasTints || light != null ? 0.1f : 0;
            return this;
        }

        // Within what the picture can take (a check keeps the stage files inside these too: GraphicsChecks).
        public static bool InRange(object o, out string why)
        {
            why = null;
            if (o == null) return true;
            var g = Parse(o);
            if (g.exposure < 0.5f || g.exposure > 1.6f) why = "exposure " + g.exposure + " (0.5..1.6)";
            else if (g.contrast < 0.8f || g.contrast > 1.3f) why = "contrast " + g.contrast + " (0.8..1.3)";
            else if (g.saturation < 0.5f || g.saturation > 1.5f) why = "saturation " + g.saturation + " (0.5..1.5)";
            else if (g.warmth < -1 || g.warmth > 1) why = "warmth " + g.warmth + " (-1..1)";
            else if (g.lift < 0 || g.lift > 0.12f) why = "lift " + g.lift + " (0..0.12)";
            else if (g.vignette < 0 || g.vignette > 0.4f) why = "vignette " + g.vignette + " (0..0.4)";
            else if (g.bloom < 0 || g.bloom > 1.5f) why = "bloom " + g.bloom + " (0..1.5)";
            else if (g.bloomThreshold < 0.4f || g.bloomThreshold > 1) why = "bloomThreshold " + g.bloomThreshold + " (0.4..1)";
            else if (g.ao < 0 || g.ao > 0.8f) why = "ao " + g.ao + " (0..0.8)";
            else if (g.fog > 0.5f) why = "fog " + g.fog + " (0..0.5)";
            else if (g.calm > 0.4f) why = "calm " + g.calm + " (0..0.4)";
            else if (g.tone > 0.4f) why = "tone " + g.tone + " (0..0.4)";
            else if (g.shaftAmt < 0 || g.shaftAmt > 1) why = "shafts amt " + g.shaftAmt + " (0..1)";
            return why == null;
        }
    }
}
