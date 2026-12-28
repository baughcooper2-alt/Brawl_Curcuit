// =============================================================================
// PostFx.cs - the post-processing stack for the Built-in Render Pipeline (one image effect on the match camera).
//
// In order: ambient occlusion (a contact shade from the camera's depth + normals, half resolution, blurred), bloom
// (the bright pixels, thresholded with a soft knee, blurred down four levels and added back), the grade (exposure,
// contrast, saturation, warmth, lift, a highlight shoulder so nothing clips to flat white, a faint vignette) and FXAA
// (when MSAA is off), with a look profile's lift / gamma / gain curves. Each stage can set its grade (StageGrade: stage
// JSON "look" or "grade"; the bloom's soft knee is part of it); the match hands it over as it
// starts. The game's screen is LDR gamma (ProjectSettings: Gamma), and the shader is written for it.
//
// Nothing here changes a pixel's place in ordinary play: no blur in motion, no depth of field, no grain (the fighters
// stay sharp and readable). A hard launch is the exception, for a fraction of a second (PostFx.Punch, called by
// EffectsView's hit spark; rides on the grade, so POST-PROCESSING off turns it off): a shockwave ring bending the
// picture outward from the blow, a pulse of colour fringing toward the screen's edges, and on a critical or finishing
// blow an impact frame (the picture pushed to stark black and white for 3 frames, at most one every half second).
// A Circuit Breaker set off glitches the picture (PostFx.Glitch). None of them play with Reduced Motion on. Presentation only: the sim never sees it. Settings: Gfx (bloom / grade / fxaa /
// ao); when all four are off the component disables itself and the frame goes straight to the screen.
// =============================================================================
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlCircuit.Render
{
    [RequireComponent(typeof(Camera))]
    public class PostFx : MonoBehaviour
    {
        public bool bloom = true, grade = true, fxaa, ao;
        public StageGrade stage = StageGrade.Default;
        [Range(0.5f, 1)] public float aoRadius = 1; // (a share of the default: 9 units, a sixth of a fighter)

        Camera cam;
        Material mat;
        static readonly int LowerId = Shader.PropertyToID("_Lower"), BloomTexId = Shader.PropertyToID("_BloomTex"), AoTexId = Shader.PropertyToID("_AoTex");
        static readonly int ParamsId = Shader.PropertyToID("_Params"), GradeAId = Shader.PropertyToID("_GradeA"), GradeBId = Shader.PropertyToID("_GradeB"), BloomTintId = Shader.PropertyToID("_BloomTint");
        static readonly int AoParamsId = Shader.PropertyToID("_AoParams");
        static readonly int WaveId = Shader.PropertyToID("_Wave"), FxId = Shader.PropertyToID("_Fx");
        static readonly int FogId = Shader.PropertyToID("_FogParams"), FogColId = Shader.PropertyToID("_FogColor");
        static readonly int ToneId = Shader.PropertyToID("_Tone"), ShadowTintId = Shader.PropertyToID("_ShadowTint"), HighTintId = Shader.PropertyToID("_HighTint");
        static readonly int LutId = Shader.PropertyToID("_LutTex"), LutParamsId = Shader.PropertyToID("_LutParams");
        static readonly int ShaftTexId = Shader.PropertyToID("_ShaftTex"), ShaftId = Shader.PropertyToID("_Shaft"), ShaftColId = Shader.PropertyToID("_ShaftColor");
        static readonly int HdrId = Shader.PropertyToID("_Hdr");
        static readonly int SharpenId = Shader.PropertyToID("_Sharpen");
        static readonly int LiftId = Shader.PropertyToID("_Lift"), GammaId = Shader.PropertyToID("_InvGamma"), GainId = Shader.PropertyToID("_Gain");
        // F8 in a match: the picture in black and white, to check it reads by light and dark alone (Sakurai's habit)
        public static bool mono;
        // after FXAA, a light sharpen that wins back the crispness it softens (0: off)
        public float sharpen = 0.3f;
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> luts = new System.Collections.Generic.Dictionary<string, Texture2D>();
        const int BloomLevels = 4;

        // --- the hit punch: shockwave, colour fringe, impact frame (unscaled time: they play through hitstop) ---
        public const float PunchFrom = 0.5f;      // a launched hit's power (0..1) from which it shows
        const float WaveTime = 0.3f, WaveReach = 0.42f, WaveAmp = 0.014f; // seconds, how far it spreads (screen heights), its bend (uv)
        const float FringeTime = 0.22f, FringeAmp = 0.007f;
        const float ImpactTime = 0.05f, ImpactGap = 0.5f, ImpactAmt = 0.7f;
        const float GlitchTime = 0.4f;
        public static bool reducedMotion;         // SETTINGS > Reduced Motion: none of these play
        public static bool reducedFlashes;        // SETTINGS > Reduce Flashes: no impact frame, no full-screen flash (EffectsView.ScreenFlash)
        float glitchStart = -10;
        static PostFx live;
        Vector2 waveAt;
        float waveStart = -10, waveAmp, fringeStart = -10, fringeAmp, impactStart = -10;

        // A hard hit at this world point: power 0..1, impact for a critical or finishing blow.
        public static void Punch(Vector3 world, float power, bool impact)
        {
            var p = live;
            if (reducedMotion || p == null || !p.isActiveAndEnabled || !p.grade || p.cam == null || power < PunchFrom) return;
            var v = p.cam.WorldToViewportPoint(world);
            if (v.z <= 0) return;
            float k = Mathf.Clamp01((power - PunchFrom) / (1 - PunchFrom)) * 0.65f + 0.35f; // 0.35 at the least hit that shows .. 1
            if (impact) k = 1;
            float now = Time.unscaledTime;
            p.waveAt = new Vector2(v.x, v.y); p.waveStart = now; p.waveAmp = WaveAmp * k;
            p.fringeStart = now; p.fringeAmp = FringeAmp * k;
            if (impact && !reducedFlashes && now - p.impactStart >= ImpactGap) p.impactStart = now;
        }
        readonly RenderTexture[] chain = new RenderTexture[BloomLevels];

        // A Circuit Breaker set off: rows of the picture jump sideways, with scanlines and a colour split, for 0.4 s.
        public static void Glitch()
        {
            if (reducedMotion || live == null || !live.grade) return;
            live.glitchStart = Time.unscaledTime;
        }

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            live = this;
            if (mat == null)
            {
                var sh = Shader.Find("BrawlCircuit/PostFx");
                if (sh == null || !sh.isSupported) { Debug.LogWarning("Brawl Circuit: the PostFx shader is missing or unsupported; post-processing is off."); enabled = false; return; }
                mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
        }

        void OnDisable()
        {
            if (cam != null) cam.depthTextureMode &= ~DepthTextureMode.DepthNormals;
            if (live == this) live = Gfx.post != this ? Gfx.post : null; // (the menus' camera has a stack of its own: back to the match's)
        }

        // a tint as a multiplier with its brightness taken out (only its hue and strength of colour lean the picture)
        static Color Norm(Color c)
        {
            float l = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            return l > 0.01f ? new Color(c.r / l, c.g / l, c.b / l, 1) : Color.white;
        }

        // a stage's colour lookup strip (StreamingAssets/luts/<name>.png, size² wide by size tall), loaded once
        static Texture2D Lut(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (luts.TryGetValue(name, out var t)) return t;
            string file = System.IO.Path.Combine(Application.streamingAssetsPath, "luts", name + ".png");
            t = null;
            if (System.IO.File.Exists(file))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                if (!t.LoadImage(System.IO.File.ReadAllBytes(file)) || t.width != t.height * t.height) { Destroy(t); t = null; }
            }
            luts[name] = t;
            return t;
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }

        void OnPreCull()
        {
            // the AO pass needs the depth + normals of the opaque scene (an extra pass over it, so only when it's on)
            if (ao) cam.depthTextureMode |= DepthTextureMode.DepthNormals;
            else cam.depthTextureMode &= ~DepthTextureMode.DepthNormals;
            // the depth fog, the calm behind the fighters and the light shafts read the scene's depth
            var g = stage;
            if (grade && g != null && (g.fog > 0 || g.calm > 0 || g.shaftAmt > 0)) cam.depthTextureMode |= DepthTextureMode.Depth;
            else cam.depthTextureMode &= ~DepthTextureMode.Depth;
        }

        RenderTexture Temp(RenderTexture like, int w, int h, RenderTextureFormat fmt)
        {
            var d = like.descriptor;
            d.width = Mathf.Max(1, w); d.height = Mathf.Max(1, h);
            d.depthBufferBits = 0; d.msaaSamples = 1; d.colorFormat = fmt; d.useMipMap = false; d.autoGenerateMips = false;
            d.useDynamicScale = like.useDynamicScale;
            var rt = RenderTexture.GetTemporary(d);
            rt.filterMode = FilterMode.Bilinear;
            rt.wrapMode = TextureWrapMode.Clamp;
            return rt;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null || !(bloom || grade || fxaa || ao)) { Graphics.Blit(src, dst); return; }
            var g = stage ?? StageGrade.Default;
            int w = src.width, h = src.height;
            // an HDR picture (a look stage: Gfx.StageHdr): the glow keeps its range in a format no bigger than the plain one's;
            // the grade brings everything back under white, so what comes after it is plain
            bool hdr = src.format != RenderTextureFormat.ARGB32 && cam.allowHDR;
            var fmt = !hdr ? src.format : SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float) ? RenderTextureFormat.RGB111110Float : src.format;
            var outFmt = hdr ? RenderTextureFormat.ARGB32 : fmt;
            mat.SetFloat(HdrId, hdr ? 1 : 0);

            // --- ambient occlusion (half resolution, blurred) ---
            RenderTexture aoTex = null;
            if (ao && (cam.depthTextureMode & DepthTextureMode.DepthNormals) != 0)
            {
                var aoFmt = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8) ? RenderTextureFormat.R8 : fmt;
                var raw = Temp(src, w / 2, h / 2, aoFmt);
                aoTex = Temp(src, w / 2, h / 2, aoFmt);
                // x: radius (world units), y: strength, z: fade start (world units from the camera), w: fade length
                mat.SetVector(AoParamsId, new Vector4(9f * aoRadius, Mathf.Clamp01(g.ao), 420, 320));
                Graphics.Blit(src, raw, mat, 5);
                Graphics.Blit(raw, aoTex, mat, 6);
                RenderTexture.ReleaseTemporary(raw);
            }

            // --- bloom: threshold + downsample, blur down the chain, add back up it ---
            RenderTexture bloomTex = null;
            if (bloom && g.bloom > 0.001f)
            {
                mat.SetVector(ParamsId, new Vector4(g.bloomThreshold, Mathf.Clamp(g.bloomKnee, 0.02f, 0.5f), 0, 0)); // threshold, knee (a share of the threshold)
                int cw = w / 2, ch = h / 2;
                RenderTexture last = null;
                for (int i = 0; i < BloomLevels && cw >= 8 && ch >= 8; i++)
                {
                    chain[i] = Temp(src, cw, ch, fmt);
                    Graphics.Blit(last == null ? src : last, chain[i], mat, last == null ? 0 : 1);
                    last = chain[i];
                    cw /= 2; ch /= 2;
                }
                int levels = 0;
                while (levels < BloomLevels && chain[levels] != null) levels++;
                for (int i = levels - 2; i >= 0; i--)
                {
                    var up = Temp(src, chain[i].width, chain[i].height, fmt);
                    mat.SetTexture(LowerId, chain[i + 1]);
                    Graphics.Blit(chain[i], up, mat, 2);
                    RenderTexture.ReleaseTemporary(chain[i]);
                    chain[i] = up;
                }
                bloomTex = chain[0];
                for (int i = 1; i < levels; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
                chain[0] = null;
            }

            // --- light shafts: the bright far scenery round the light, blurred out from it (quarter resolution) ---
            RenderTexture shaftTex = null;
            float shaftVis = 0;
            float planeDist = Mathf.Max(1, -cam.transform.position.z); // (the fighters' plane, z 0)
            if (grade && g.shaftAmt > 0 && (cam.depthTextureMode & DepthTextureMode.Depth) != 0)
            {
                var lp = cam.WorldToViewportPoint(g.shaftAt);
                // fading out as the light leaves the screen (well past its edges: gone)
                float off = Mathf.Max(Mathf.Max(-lp.x, lp.x - 1), Mathf.Max(-lp.y, lp.y - 1));
                shaftVis = lp.z > 0 ? Mathf.Clamp01(1 - off / 0.6f) : 0;
                if (shaftVis > 0.01f)
                {
                    var a = Temp(src, w / 4, h / 4, fmt);
                    var b = Temp(src, w / 4, h / 4, fmt);
                    mat.SetVector(ShaftId, new Vector4(lp.x, lp.y, planeDist + 120, 0.86f));
                    Graphics.Blit(src, a, mat, 7);          // the bright far pixels (sky past the fighters)
                    mat.SetVector(ShaftId, new Vector4(lp.x, lp.y, 0.5f, 0));
                    Graphics.Blit(a, b, mat, 8);            // smeared toward the light...
                    mat.SetVector(ShaftId, new Vector4(lp.x, lp.y, 0.25f, 0));
                    Graphics.Blit(b, a, mat, 8);            // ...twice, finer
                    RenderTexture.ReleaseTemporary(b);
                    shaftTex = a;
                }
            }

            // --- composite: bloom, AO, the grade ---
            bool neutral = !grade;
            mat.SetVector(GradeAId, neutral ? new Vector4(1, 1, 1, 0) : new Vector4(g.exposure, g.contrast, g.saturation, g.warmth));
            mat.SetVector(ParamsId, new Vector4(g.bloomThreshold, Mathf.Clamp(g.bloomKnee, 0.02f, 0.5f), bloomTex != null ? g.bloom : 0, aoTex != null ? 1 : 0));
            mat.SetColor(BloomTintId, g.bloomTint);
            if (bloomTex != null) mat.SetTexture(BloomTexId, bloomTex);
            if (aoTex != null) mat.SetTexture(AoTexId, aoTex);
            mat.SetVector(GradeBId, new Vector4(neutral ? 0 : g.lift, neutral ? 0 : g.vignette, neutral ? 0 : g.shoulder, cam.aspect));

            // the hit punch (all zero when nothing is playing)
            float now = Time.unscaledTime;
            float wt = (now - waveStart) / WaveTime, ft = (now - fringeStart) / FringeTime;
            bool on = grade;
            float wAmp = on && wt >= 0 && wt < 1 ? waveAmp * (1 - wt) * (1 - wt) : 0;
            float fAmp = on && ft >= 0 && ft < 1 ? fringeAmp * (1 - ft) : 0;
            float imp = on && now - impactStart >= 0 && now - impactStart < ImpactTime ? ImpactAmt : 0;
            mat.SetVector(WaveId, new Vector4(waveAt.x, waveAt.y, Mathf.Sqrt(Mathf.Clamp01(wt)) * WaveReach, wAmp));
            float gt = (now - glitchStart) / GlitchTime;
            float gl = on && gt >= 0 && gt < 1 ? 1 - gt * gt : 0;
            mat.SetVector(FxId, new Vector4(fAmp, imp, cam.aspect, gl));
            // the stage's air: depth fog / calm past the fighters (from the plane on out), its tone, its lookup table, shafts
            bool depthOn = (cam.depthTextureMode & DepthTextureMode.Depth) != 0;
            mat.SetVector(FogId, new Vector4(planeDist + 60, planeDist + 1400, on && depthOn ? Mathf.Clamp01(g.fog) : 0, on && depthOn ? Mathf.Clamp01(g.calm) : 0));
            mat.SetColor(FogColId, g.fogColor);
            mat.SetFloat(ToneId, on ? Mathf.Clamp(g.tone, 0, 0.4f) : 0);
            // a look's lift / gamma / gain curves (w: on)
            bool curves = on && g.curves;
            mat.SetVector(LiftId, new Vector4(g.lift3.x, g.lift3.y, g.lift3.z, 0));
            mat.SetVector(GammaId, new Vector4(1 / Mathf.Max(0.1f, g.gamma3.x), 1 / Mathf.Max(0.1f, g.gamma3.y), 1 / Mathf.Max(0.1f, g.gamma3.z), 0));
            mat.SetVector(GainId, new Vector4(g.gain3.x, g.gain3.y, g.gain3.z, curves ? 1 : 0));
            mat.SetColor(ShadowTintId, Norm(g.shadowTint));
            mat.SetColor(HighTintId, Norm(g.highTint));
            var lut = on ? Lut(g.lut) : null;
            mat.SetVector(LutParamsId, lut != null ? new Vector4(lut.height, Mathf.Clamp01(g.lutAmt), mono ? 1 : 0, 0) : new Vector4(0, 0, mono ? 1 : 0, 0));
            if (lut != null) mat.SetTexture(LutId, lut);
            mat.SetVector(ShaftId, new Vector4(0, 0, 0, shaftTex != null ? g.shaftAmt * shaftVis : 0));
            mat.SetColor(ShaftColId, g.shaftColor);
            if (shaftTex != null) mat.SetTexture(ShaftTexId, shaftTex);

            if (fxaa)
            {
                var mid = Temp(src, w, h, outFmt);
                Graphics.Blit(src, mid, mat, 3);
                if (sharpen > 0.01f)
                {
                    // FXAA, then the light sharpen over it
                    var mid2 = Temp(src, w, h, outFmt);
                    Graphics.Blit(mid, mid2, mat, 4);
                    mat.SetFloat(SharpenId, sharpen);
                    Graphics.Blit(mid2, dst, mat, 9);
                    RenderTexture.ReleaseTemporary(mid2);
                }
                else Graphics.Blit(mid, dst, mat, 4);
                RenderTexture.ReleaseTemporary(mid);
            }
            else Graphics.Blit(src, dst, mat, 3);
            if (shaftTex != null) RenderTexture.ReleaseTemporary(shaftTex);

            if (bloomTex != null) RenderTexture.ReleaseTemporary(bloomTex);
            if (aoTex != null) RenderTexture.ReleaseTemporary(aoTex);
        }
    }
}
