// =============================================================================
// StageLighting.cs - the fighters lit by the stage they're on (Smash lights its fighters with the colour of their
// surroundings and aims their rim light from a direction instead of wrapping it round them).
//
//   * The stage's own light, for every stage: a rim of light from behind the fighters, in the stage's colour, from one
//     side and above (Toon.shader's _BC_StageRim / _BC_StageRimDir, added to each fighter's own signature-colour rim).
//   * On a stage with no light of its own (the living stages; SceneryStage's "light" block keeps its say elsewhere), the
//     sun and the ambient are set from the painting: the sky's colour from its top, the ground's from its bottom, the
//     level between, and the sun's colour (and which side it comes from) from its brightest part, so the fighters stand in
//     the painting's light instead of a stock white one.
//   * Stage JSON "lighting" sets any of it by hand: "key" (sun colour), "keyIntensity" (x the scene's), "ambientSky",
//     "ambient", "ambientGround", "rim" (colour), "rimAmt" (0..1.5), "rimSide" (-1 left .. 1 right), "derive" (false: leave
//     the sun and ambient as they are).
//   * Stage JSON "look" (StageLook: docs/rendering-look-plan.md) takes the place of all of that when it's there: the sun's
//     colour, strength and direction, the ambient and the rim as written (nothing bent toward white or grey), a fill light,
//     the shadows' strength and colour, how the set takes the light and its air (the shader globals below, which the set's
//     SceneryLit and the fighters' Toon read; all 0 = off, the look of every stage without a profile).
// Put back as the stage goes (Release). Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit
{
    public class StageLighting
    {
        static readonly int RimId = Shader.PropertyToID("_BC_StageRim"), RimDirId = Shader.PropertyToID("_BC_StageRimDir");
        Light sun;
        float sunWas; Color sunColWas;
        Color skyWas, equatorWas, groundWas;
        UnityEngine.Rendering.AmbientMode modeWas;
        bool lightSet;
        // the look profile's globals (Toon, SceneryLit)
        static readonly int LookId = Shader.PropertyToID("_BC_Look"), FillLightId = Shader.PropertyToID("_BC_FillLight"), FillDirId = Shader.PropertyToID("_BC_FillDir"),
            ShadowTintId = Shader.PropertyToID("_BC_ShadowTint"), LookSetId = Shader.PropertyToID("_BC_LookSet"), LookFogId = Shader.PropertyToID("_BC_LookFog"),
            LookFogColId = Shader.PropertyToID("_BC_LookFogColor"), LookHeightId = Shader.PropertyToID("_BC_LookHeight"), LookGlowId = Shader.PropertyToID("_BC_LookGlow"),
            LookGlowBandId = Shader.PropertyToID("_BC_LookGlowBand"), BackId = Shader.PropertyToID("_BC_LookBack"), BackToneId = Shader.PropertyToID("_BC_LookBackTone"),
            BackSoftId = Shader.PropertyToID("_BC_LookBackSoft"), BounceId = Shader.PropertyToID("_BC_Bounce"), SmoothId = Shader.PropertyToID("_BC_Smooth");
        bool lookSet;
        Quaternion sunRotWas;
        float sunShadowWas;

        public Color Rim { get; private set; }
        public Color Key { get; private set; } = Color.white;

        public StageLighting(StageDef stage)
        {
            object cfg = stage.lighting;
            var sky = Hex(stage.sky, new Color(0.55f, 0.7f, 0.95f));
            var look = StageLook.Parse(stage.look);
            if (look != null) { ApplyLook(look, sky); return; }
            // from the painting, if it's a living stage (its furthest layer or its backdrop)
            Color pSky = sky, pMid = sky, pGround = sky * 0.6f, pKey = Color.white;
            float keySide = 0.4f;
            bool painted = stage.living != null && SamplePainting(stage, out pSky, out pMid, out pGround, out pKey, out keySide);
            bool scenerySetsLight = stage.scenery != null && Json.Obj(stage.scenery, "light") != null;
            bool derive = cfg == null || !Json.Has(cfg, "derive") || Json.Bool(cfg, "derive");
            if (painted && !scenerySetsLight && derive) SetSceneLight(stage, cfg, pSky, pMid, pGround, pKey);
            else if (cfg != null && (Json.Has(cfg, "key") || Json.Has(cfg, "ambient"))) SetSceneLight(stage, cfg, Hex(Json.Str(cfg, "ambientSky"), sky), Hex(Json.Str(cfg, "ambient"), sky * 0.8f), Hex(Json.Str(cfg, "ambientGround"), sky * 0.55f), Hex(Json.Str(cfg, "key"), Color.white));

            // the rim: the painting's sky (or the stage's sky colour), brightened, from the key's side and above
            var rim = painted ? Color.Lerp(pSky, pKey, 0.45f) : sky;
            rim = Color.Lerp(rim, Color.white, 0.25f);
            if (cfg != null && Json.Str(cfg, "rim") is string rs) rim = HexStr(rs, rim);
            float amt = cfg != null ? (float)Json.Num(cfg, "rimAmt", 0.55) : 0.55f;
            float side = cfg != null && Json.Has(cfg, "rimSide") ? (float)Json.Num(cfg, "rimSide") : -keySide; // (rim from the far side of the sun)
            var dir = new Vector3(Mathf.Clamp(side, -1, 1) * 0.8f, 0.55f, 0.6f).normalized; // behind them (z +), up, to a side
            Rim = rim;
            Shader.SetGlobalColor(RimId, new Color(rim.r, rim.g, rim.b, Mathf.Clamp(amt, 0, 1.5f)));
            Shader.SetGlobalVector(RimDirId, new Vector4(dir.x, dir.y, dir.z, 0));
        }

        void SetSceneLight(StageDef stage, object cfg, Color sky, Color mid, Color ground, Color key)
        {
            foreach (var li in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (li.type == LightType.Directional && li.enabled) { sun = li; break; }
            modeWas = RenderSettings.ambientMode;
            skyWas = RenderSettings.ambientSkyColor; equatorWas = RenderSettings.ambientEquatorColor; groundWas = RenderSettings.ambientGroundColor;
            if (sun != null)
            {
                sunWas = sun.intensity; sunColWas = sun.color;
                // the key: the painting's light, kept bright enough that the fighters still read (never below 0.75 of white's
                // brightness), at the scene's intensity
                var k = Color.Lerp(Color.white, key, 0.55f);
                float lum = k.r * 0.299f + k.g * 0.587f + k.b * 0.114f;
                if (lum < 0.75f) k *= 0.75f / Mathf.Max(0.05f, lum);
                sun.color = new Color(Mathf.Clamp01(k.r), Mathf.Clamp01(k.g), Mathf.Clamp01(k.b));
                sun.intensity = sunWas * (cfg != null ? (float)Json.Num(cfg, "keyIntensity", 1) : 1);
                Key = sun.color;
            }
            // the ambient: the painting's own colours, toned down to an ambient's strength and kept from going black
            Color Amb(Color c, float k) { var a = Color.Lerp(c, new Color(0.5f, 0.5f, 0.55f), 0.35f) * k; return new Color(Mathf.Max(a.r, 0.12f), Mathf.Max(a.g, 0.12f), Mathf.Max(a.b, 0.14f)); }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Amb(sky, 0.62f);
            RenderSettings.ambientEquatorColor = Amb(mid, 0.5f);
            RenderSettings.ambientGroundColor = Amb(ground, 0.38f);
            lightSet = true;
        }

        // A look profile: everything as written (StageLook).
        void ApplyLook(StageLook l, Color sky)
        {
            sun = Gfx.sun != null && Gfx.sun.enabled ? Gfx.sun : null;
            if (sun == null)
                foreach (var li in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (li.type == LightType.Directional && li.enabled) { sun = li; break; }
            modeWas = RenderSettings.ambientMode;
            skyWas = RenderSettings.ambientSkyColor; equatorWas = RenderSettings.ambientEquatorColor; groundWas = RenderSettings.ambientGroundColor;
            if (sun != null)
            {
                sunWas = sun.intensity; sunColWas = sun.color; sunRotWas = sun.transform.rotation; sunShadowWas = sun.shadowStrength;
                if (l.hasKey) { sun.color = l.key; sun.intensity = sunWas * l.keyIntensity; }
                if (l.hasDir) sun.transform.rotation = Quaternion.Euler(l.pitch, l.yaw, 0);
                if (l.shadowStrength >= 0) sun.shadowStrength = Mathf.Clamp01(l.shadowStrength);
                Key = sun.color;
            }
            Gfx.stageShadowStrength = l.shadowStrength >= 0 ? Mathf.Clamp01(l.shadowStrength) : -1; // (kept through a settings change)
            if (l.hasAmbient)
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = l.ambSky; RenderSettings.ambientEquatorColor = l.ambEquator; RenderSettings.ambientGroundColor = l.ambGround;
            }
            lightSet = true;

            // the rim (as the plain path's, from the profile)
            var rim = l.hasRim ? l.rim : Color.Lerp(sky, Color.white, 0.25f);
            var dir = new Vector3(Mathf.Clamp(l.rimSide, -1, 1) * 0.8f, 0.55f, 0.6f).normalized;
            Rim = rim;
            Shader.SetGlobalColor(RimId, new Color(rim.r, rim.g, rim.b, Mathf.Clamp(l.rimAmt, 0, 1.5f)));
            Shader.SetGlobalVector(RimDirId, new Vector4(dir.x, dir.y, dir.z, 0));

            // fill, shadow colour, the set, the air
            var fl = l.hasFill ? l.fill * l.fillIntensity : Color.black;
            Shader.SetGlobalColor(FillLightId, new Color(fl.r, fl.g, fl.b, 0));
            Shader.SetGlobalVector(FillDirId, new Vector4(l.fillDir.x, l.fillDir.y, l.fillDir.z, 0));
            // the shade's colour as a multiplier no brighter than 1 (its brightest channel 1): the shade goes darker and
            // toward it, never lighter
            var sc = l.shadowColor;
            float mx = Mathf.Max(0.001f, Mathf.Max(sc.r, Mathf.Max(sc.g, sc.b)));
            Shader.SetGlobalColor(ShadowTintId, new Color(sc.r / mx, sc.g / mx, sc.b / mx, Mathf.Clamp01(l.shadowTint)));
            Shader.SetGlobalVector(LookSetId, new Vector4(l.setShade, Mathf.Clamp01(l.gloss), 0, 0));
            Shader.SetGlobalVector(LookFogId, new Vector4(l.fogNear, Mathf.Max(l.fogNear + 1, l.fogFar), Mathf.Clamp01(l.fogAmt), 0));
            Shader.SetGlobalColor(LookFogColId, l.fogColor);
            Shader.SetGlobalVector(LookHeightId, new Vector4(l.heightTop, Mathf.Min(l.heightTop - 1, l.heightBottom), Mathf.Clamp01(l.heightAmt), 0));
            Shader.SetGlobalColor(LookGlowId, new Color(l.glow.r, l.glow.g, l.glow.b, Mathf.Clamp01(l.glowAmt)));
            Shader.SetGlobalVector(LookGlowBandId, new Vector4(l.glowY, Mathf.Max(1, l.glowWidth), 0, 0));
            Shader.SetGlobalFloat(LookId, 1);
            // the background quieter than the fighters; the floor's light on them; light added up as real light, not as screen
            // brightness (SceneryLit, Toon: _BC_Smooth), in a picture with room above white (Gfx.stageHdr)
            Shader.SetGlobalVector(BackId, new Vector4(l.backNear, Mathf.Max(l.backNear + 1, l.backFar), l.backSat, l.backContrast));
            Shader.SetGlobalColor(BackToneId, new Color(l.backTone.r, l.backTone.g, l.backTone.b, l.backDim));
            Shader.SetGlobalVector(BackSoftId, new Vector4(l.backSoft, 0, 0, 0));
            var bo = l.bounce.linear * l.bounceAmt; // (as light: Toon.shader adds it up with the others)
            Shader.SetGlobalColor(BounceId, new Color(bo.r, bo.g, bo.b, 1 / Mathf.Max(5, l.bounceHeight)));
            Shader.SetGlobalFloat(SmoothId, 1);
            Gfx.StageHdr = true;
            // the contact shadows in the stage's shade colour
            ContactShadows.StageColor = Color.Lerp(new Color(0.02f, 0.03f, 0.08f), sc * 0.5f, l.shadowTint);
            ContactShadows.StageStrength = l.contact >= 0 ? l.contact / 0.62f : 1;
            ContactShadows.StageSize = Mathf.Clamp(l.contactSize, 0.5f, 2);
            if (sun != null) sunRotLook = sun.transform.rotation;
            fillDirLook = l.fillDir;
            rimDirLook = dir;
            lookSet = true;
        }

        // The light turned round with a camera that faces the other way (the menus' rooms, behind their arena): the look's sun,
        // fill and rim, `yaw` degrees about up.
        public void Turn(float yaw)
        {
            if (!lookSet || yaw == turned) return;
            turned = yaw;
            var q = Quaternion.Euler(0, yaw, 0);
            if (sun != null) sun.transform.rotation = q * sunRotLook;
            Shader.SetGlobalVector(FillDirId, q * fillDirLook);
            Shader.SetGlobalVector(RimDirId, q * rimDirLook);
        }
        float turned;
        Quaternion sunRotLook;
        Vector3 fillDirLook, rimDirLook;

        static void ClearLookGlobals()
        {
            Shader.SetGlobalFloat(LookId, 0);
            Shader.SetGlobalColor(FillLightId, Color.clear);
            Shader.SetGlobalColor(ShadowTintId, Color.clear);
            Shader.SetGlobalVector(LookSetId, new Vector4(-1, 0, 0, 0));
            Shader.SetGlobalVector(LookFogId, Vector4.zero);
            Shader.SetGlobalVector(LookHeightId, Vector4.zero);
            Shader.SetGlobalColor(LookGlowId, Color.clear);
            Shader.SetGlobalVector(BackId, new Vector4(0, 0, 1, 1));
            Shader.SetGlobalColor(BackToneId, Color.clear);
            Shader.SetGlobalVector(BackSoftId, Vector4.zero);
            Shader.SetGlobalColor(BounceId, Color.clear);
            Shader.SetGlobalFloat(SmoothId, 0);
        }

        public void Release()
        {
            Shader.SetGlobalColor(RimId, Color.clear);
            if (lookSet)
            {
                ClearLookGlobals();
                Gfx.stageShadowStrength = -1;
                Gfx.StageHdr = false;
                ContactShadows.StageColor = new Color(0.02f, 0.03f, 0.08f); ContactShadows.StageStrength = 1; ContactShadows.StageSize = 1;
                if (sun != null) { sun.transform.rotation = sunRotWas; sun.shadowStrength = sunShadowWas; }
                lookSet = false;
            }
            if (!lightSet) return;
            if (sun != null) { sun.intensity = sunWas; sun.color = sunColWas; }
            RenderSettings.ambientMode = modeWas;
            RenderSettings.ambientSkyColor = skyWas; RenderSettings.ambientEquatorColor = equatorWas; RenderSettings.ambientGroundColor = groundWas;
            lightSet = false;
        }

        // The painting's colours: its top third (sky), middle, bottom third (ground), and its brightest pixels (the key) with
        // which side of the picture they sit on (-1 left .. 1 right). Read off the furthest layer (or the stage's backdrop).
        static bool SamplePainting(StageDef stage, out Color sky, out Color mid, out Color ground, out Color key, out float side)
        {
            sky = mid = ground = key = Color.white; side = 0;
            string file = null;
            var layers = Json.Arr(stage.living, "layers");
            if (layers != null && layers.Count > 0)
            {
                double best = -1;
                foreach (var l in layers) { double z = Json.Num(l, "z", 0); if (z > best) { best = z; file = Json.Str(l, "file"); } }
            }
            var tex = LivingStage.LoadTex(file ?? stage.backdrop, false, TextureWrapMode.Clamp)
                      ?? (stage.backdrop != null ? LivingStage.LoadTex(stage.backdrop, false, TextureWrapMode.Clamp) : null);
            if (tex == null || !tex.isReadable) return false;
            Color32[] px;
            try { px = tex.GetPixels32(); } catch { return false; }
            int w = tex.width, h = tex.height, step = Mathf.Max(1, Mathf.Min(w, h) / 64);
            Vector3 s = Vector3.zero, m = Vector3.zero, g = Vector3.zero; int ns = 0, nm = 0, ng = 0;
            var bright = new List<(float l, Vector3 c, float x)>();
            for (int y = 0; y < h; y += step)
                for (int x = 0; x < w; x += step)
                {
                    var c = px[y * w + x];
                    if (c.a < 128) continue;
                    var v = new Vector3(c.r, c.g, c.b) / 255f;
                    float fy = y / (float)h; // (0 the bottom)
                    if (fy > 0.66f) { s += v; ns++; } else if (fy > 0.33f) { m += v; nm++; } else { g += v; ng++; }
                    bright.Add((v.x * 0.299f + v.y * 0.587f + v.z * 0.114f, v, x / (float)w));
                }
            if (bright.Count < 16) return false;
            bright.Sort((a, b) => b.l.CompareTo(a.l));
            int top = Mathf.Max(4, bright.Count / 20);
            Vector3 kc = Vector3.zero; float kx = 0;
            for (int i = 0; i < top; i++) { kc += bright[i].c; kx += bright[i].x; }
            kc /= top; kx /= top;
            Color C(Vector3 v, int n, Color fb) => n > 0 ? new Color(v.x / n, v.y / n, v.z / n) : fb;
            mid = C(m, nm, Color.gray);
            sky = C(s, ns, mid);
            ground = C(g, ng, mid);
            key = new Color(kc.x, kc.y, kc.z);
            side = Mathf.Clamp((kx - 0.5f) * 2, -1, 1);
            return true;
        }

        static Color Hex(int rgb, Color fb) => rgb <= 0 ? fb : new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        static Color Hex(string s, Color fb) => HexStr(s, fb);
        static Color HexStr(string s, Color fb)
        {
            if (string.IsNullOrEmpty(s)) return fb;
            return ColorUtility.TryParseHtmlString(s.StartsWith("#") ? s : "#" + s, out var c) ? c : fb;
        }
    }
}
