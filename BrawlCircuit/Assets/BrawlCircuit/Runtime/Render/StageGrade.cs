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
// A stage with a "look" block (StageLook) gets its grade from that instead (StageGrade.For): its "bloom" and "grade"
// sub-blocks, plus a bloom knee (how soft the threshold is) and lift / gamma / gain curves per channel.
// Presentation only: nothing in the sim reads it.
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.Render
{
    public class StageGrade
    {
        public float exposure = 1, contrast = 1.04f, saturation = 1.06f, warmth, lift, vignette = 0.1f;
        public float bloom = 0.55f, bloomThreshold = 0.78f, bloomKnee = 0.5f, shoulder = 1, ao = 0.4f;
        public Vector3 lift3 = Vector3.zero, gamma3 = Vector3.one, gain3 = Vector3.one; // the curves (a look's "lift" / "gamma" / "gain")
        public bool curves, fromLook;
        public Color bloomTint = Color.white;
        public float fog = -1, calm = -1, tone = -1, lutAmt = 1, shaftAmt;
        public Color fogColor = new Color(0.7f, 0.78f, 0.9f), shadowTint = Color.white, highTint = Color.white, shaftColor = new Color(1f, 0.95f, 0.8f);
        public bool hasFogColor, hasTints;
        public string lut;
        public Vector3 shaftAt;

        public static StageGrade Default => new StageGrade();

        // The stage's grade: from its look profile if it has one, else its "grade" block (Complete fills in the rest).
        public static StageGrade For(Sim.StageDef st, StageLighting light)
        {
            var look = StageLook.Parse(st.look);
            return look != null ? FromLook(look) : Parse(st.grade).Complete(st, light);
        }

        // A look profile's bloom and grade. Its air is drawn on the set (SceneryLit, StageLighting), so the post stack's
        // depth fog and calm stay off unless the grade asks for calm.
        public static StageGrade FromLook(StageLook l)
        {
            var g = new StageGrade { fromLook = true, fog = 0, calm = 0, tone = 0, bloom = 0.45f, bloomThreshold = 0.85f, bloomKnee = 0.12f };
            if (l.bloom is object b)
            {
                g.bloomThreshold = (float)Json.Num(b, "threshold", g.bloomThreshold);
                g.bloomKnee = (float)Json.Num(b, "knee", g.bloomKnee);
                g.bloom = (float)Json.Num(b, "intensity", g.bloom);
                if (Col(Json.Str(b, "tint"), out var bt)) g.bloomTint = bt;
            }
            if (l.grade is object o)
            {
                g.exposure = (float)Json.Num(o, "exposure", g.exposure);
                g.contrast = (float)Json.Num(o, "contrast", g.contrast);
                g.saturation = (float)Json.Num(o, "saturation", g.saturation);
                g.warmth = (float)Json.Num(o, "warmth", g.warmth);
                g.vignette = (float)Json.Num(o, "vignette", g.vignette);
                g.shoulder = (float)Json.Num(o, "shoulder", g.shoulder);
                g.ao = (float)Json.Num(o, "ao", g.ao);
                g.calm = (float)Json.Num(o, "calm", 0);
                if (Col(Json.Str(o, "shadows"), out var st)) { g.shadowTint = st; g.hasTints = true; }
                if (Col(Json.Str(o, "highlights"), out var ht)) { g.highTint = ht; g.hasTints = true; }
                g.tone = (float)Json.Num(o, "tone", g.hasTints ? 0.12 : 0);
                g.lut = Json.Str(o, "lut");
                g.lutAmt = (float)Json.Num(o, "lutAmount", g.lut != null ? 1 : 0);
                g.lift3 = V3(o, "lift", Vector3.zero); g.gamma3 = V3(o, "gamma", Vector3.one); g.gain3 = V3(o, "gain", Vector3.one);
                g.curves = g.lift3 != Vector3.zero || g.gamma3 != Vector3.one || g.gain3 != Vector3.one;
            }
            return g;
        }

        static Vector3 V3(object o, string k, Vector3 fb)
        {
            var a = Json.Arr(o, k);
            return a != null && a.Count >= 3 ? new Vector3((float)(double)a[0], (float)(double)a[1], (float)(double)a[2]) : fb;
        }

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
            return o == null || InRange(Parse(o), out why);
        }

        public static bool InRange(StageGrade g, out string why)
        {
            why = null;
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
            else if (g.bloomKnee < 0.02f || g.bloomKnee > 0.5f) why = "bloom knee " + g.bloomKnee + " (0.02..0.5)";
            else if (Mathf.Max(Mathf.Abs(g.lift3.x), Mathf.Abs(g.lift3.y), Mathf.Abs(g.lift3.z)) > 0.1f) why = "lift " + g.lift3 + " (-0.1..0.1 each)";
            else if (Mathf.Min(g.gamma3.x, g.gamma3.y, g.gamma3.z) < 0.7f || Mathf.Max(g.gamma3.x, g.gamma3.y, g.gamma3.z) > 1.4f) why = "gamma " + g.gamma3 + " (0.7..1.4 each)";
            else if (Mathf.Min(g.gain3.x, g.gain3.y, g.gain3.z) < 0.7f || Mathf.Max(g.gain3.x, g.gain3.y, g.gain3.z) > 1.3f) why = "gain " + g.gain3 + " (0.7..1.3 each)";
            return why == null;
        }
    }
}
