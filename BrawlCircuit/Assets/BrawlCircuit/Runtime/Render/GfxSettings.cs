// =============================================================================
// GfxSettings.cs - the graphics settings (SETTINGS > GRAPHICS), saved between runs (PlayerPrefs "bc.gfx.*").
//
// Presentation only: nothing here reaches the sim (hitboxes, knockback, physics, timings all live in Sim/ and read none
// of it). Four presets (LOW, MEDIUM, HIGH, ULTRA) set every option at once; changing any one option makes the preset
// CUSTOM. Apply pushes them into Unity: QualitySettings (shadows, MSAA, texture mip limit, anisotropy, vsync), the
// screen (resolution, display mode), the frame cap, the sun's shadows, the post-processing stack (PostFx: bloom,
// grading, FXAA, ambient occlusion), the model loader (texture compression) and the shaders' global switches (the
// fighters' speculars and sheen: _BC_Reflect). The old PERFORMANCE slider (LOW / MEDIUM / HIGH: the particle and
// effect fidelity, GameLoop.performance) lives on as the PARTICLES row.
//
// The Built-in Render Pipeline has no render-scale of its own: RENDER SCALE uses dynamic resolution, which Unity only
// offers on DirectX 12, Vulkan and Metal, so the row is hidden elsewhere (Gfx.RenderScaleSupported).
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlCircuit.Render
{
    public enum GfxPreset { Low, Medium, High, Ultra, Custom }
    public enum AaMode { Off, Fxaa, Msaa2, Msaa4, Msaa8 }
    public enum ShadowMode { Off, Hard, Soft }
    public enum DisplayMode { Windowed, Borderless, Fullscreen }

    public class GfxSettings
    {
        public GfxPreset preset = GfxPreset.High;
        public int resW, resH;            // 0: the screen's own
        public DisplayMode display = DisplayMode.Borderless;
        public bool vsync = true;
        public int fpsCap;                // 0: none (vsync paces it), else 60 / 120 / 144 / 240
        public float renderScale = 1;     // 0.5 .. 1 (dynamic resolution, where the graphics API has it)
        public AaMode aa = AaMode.Msaa4;
        public ShadowMode shadows = ShadowMode.Soft;
        public int shadowRes = 2;         // 0 low (512) .. 3 very high (4096)
        public bool ao;                   // screen-space ambient occlusion (contact shade under the fighters and against the set)
        public bool bloom = true;         // soft glow off bright light: energy shots, sparks, the sets' lamps
        public bool post = true;          // the colour grading and tonemapping pass (bloom and FXAA ride on it)
        public int textureQuality = 2;    // 0 half-size compressed, 1 full-size compressed, 2 full-size as supplied
        public int particles = 2;         // the old PERFORMANCE slider: GameLoop.PerformanceLow / Medium / High
        public int envDetail = 1;         // 0: fewer petals, clouds, birds and streaks in the sets; 1: all of them
        public bool reflections = true;   // the fighters' speculars and metal sheen, the water's glints

        public const int FpsCapOptions = 5;
        public static readonly int[] FpsCaps = { 0, 60, 120, 144, 240 };

        public GfxSettings Clone() => (GfxSettings)MemberwiseClone();

        public static GfxSettings Preset(GfxPreset p)
        {
            var s = new GfxSettings { preset = p };
            switch (p)
            {
                case GfxPreset.Low:
                    s.aa = AaMode.Off; s.shadows = ShadowMode.Hard; s.shadowRes = 0; s.ao = false; s.bloom = false; s.post = false;
                    s.textureQuality = 1; s.particles = 0; s.envDetail = 0; s.reflections = false;
                    break;
                case GfxPreset.Medium:
                    s.aa = AaMode.Fxaa; s.shadows = ShadowMode.Soft; s.shadowRes = 1; s.ao = false; s.bloom = true; s.post = true;
                    s.textureQuality = 1; s.particles = 1; s.envDetail = 1; s.reflections = true;
                    break;
                case GfxPreset.High:
                    s.aa = AaMode.Msaa4; s.shadows = ShadowMode.Soft; s.shadowRes = 2; s.ao = false; s.bloom = true; s.post = true;
                    s.textureQuality = 2; s.particles = 2; s.envDetail = 1; s.reflections = true;
                    break;
                case GfxPreset.Ultra:
                    s.aa = AaMode.Msaa8; s.shadows = ShadowMode.Soft; s.shadowRes = 3; s.ao = true; s.bloom = true; s.post = true;
                    s.textureQuality = 2; s.particles = 2; s.envDetail = 1; s.reflections = true;
                    break;
            }
            return s;
        }

        // The preset this matches exactly (the display settings aside), else Custom.
        public GfxPreset MatchingPreset()
        {
            for (var p = GfxPreset.Low; p <= GfxPreset.Ultra; p++)
            {
                var q = Preset(p);
                if (q.aa == aa && q.shadows == shadows && q.shadowRes == shadowRes && q.ao == ao && q.bloom == bloom && q.post == post
                    && q.textureQuality == textureQuality && q.particles == particles && q.envDetail == envDetail && q.reflections == reflections
                    && Mathf.Approximately(renderScale, 1)) return p;
            }
            return GfxPreset.Custom;
        }

        // Preset options applied onto this (the display settings kept: resolution, mode, vsync, cap).
        public void UsePreset(GfxPreset p)
        {
            if (p == GfxPreset.Custom) { preset = p; return; }
            var q = Preset(p);
            preset = p; renderScale = 1; aa = q.aa; shadows = q.shadows; shadowRes = q.shadowRes; ao = q.ao; bloom = q.bloom; post = q.post;
            textureQuality = q.textureQuality; particles = q.particles; envDetail = q.envDetail; reflections = q.reflections;
        }

        // --- Persistence --------------------------------------------------------------------------------------------
        const string K = "bc.gfx.";

        public static GfxSettings Load()
        {
            var d = Preset(GfxPreset.High);
            // the old PERFORMANCE slider carries over as the particle level
            d.particles = Mathf.Clamp(PlayerPrefs.GetInt("bc.performance", 2), 0, 2);
            if (!PlayerPrefs.HasKey(K + "v")) { d.preset = d.MatchingPreset(); return d; }
            var s = new GfxSettings
            {
                preset = (GfxPreset)Mathf.Clamp(PlayerPrefs.GetInt(K + "preset", (int)GfxPreset.High), 0, (int)GfxPreset.Custom),
                resW = PlayerPrefs.GetInt(K + "resW", 0),
                resH = PlayerPrefs.GetInt(K + "resH", 0),
                display = (DisplayMode)Mathf.Clamp(PlayerPrefs.GetInt(K + "display", (int)DisplayMode.Borderless), 0, 2),
                vsync = PlayerPrefs.GetInt(K + "vsync", 1) == 1,
                fpsCap = PlayerPrefs.GetInt(K + "fpsCap", 0),
                renderScale = Mathf.Clamp(PlayerPrefs.GetFloat(K + "renderScale", 1), 0.5f, 1),
                aa = (AaMode)Mathf.Clamp(PlayerPrefs.GetInt(K + "aa", (int)d.aa), 0, (int)AaMode.Msaa8),
                shadows = (ShadowMode)Mathf.Clamp(PlayerPrefs.GetInt(K + "shadows", (int)d.shadows), 0, (int)ShadowMode.Soft),
                shadowRes = Mathf.Clamp(PlayerPrefs.GetInt(K + "shadowRes", d.shadowRes), 0, 3),
                ao = PlayerPrefs.GetInt(K + "ao", d.ao ? 1 : 0) == 1,
                bloom = PlayerPrefs.GetInt(K + "bloom", d.bloom ? 1 : 0) == 1,
                post = PlayerPrefs.GetInt(K + "post", d.post ? 1 : 0) == 1,
                textureQuality = Mathf.Clamp(PlayerPrefs.GetInt(K + "tex", d.textureQuality), 0, 2),
                particles = Mathf.Clamp(PlayerPrefs.GetInt(K + "particles", d.particles), 0, 2),
                envDetail = Mathf.Clamp(PlayerPrefs.GetInt(K + "env", d.envDetail), 0, 1),
                reflections = PlayerPrefs.GetInt(K + "reflections", d.reflections ? 1 : 0) == 1,
            };
            return s;
        }

        public void Save()
        {
            PlayerPrefs.SetInt(K + "v", 1);
            PlayerPrefs.SetInt(K + "preset", (int)preset);
            PlayerPrefs.SetInt(K + "resW", resW);
            PlayerPrefs.SetInt(K + "resH", resH);
            PlayerPrefs.SetInt(K + "display", (int)display);
            PlayerPrefs.SetInt(K + "vsync", vsync ? 1 : 0);
            PlayerPrefs.SetInt(K + "fpsCap", fpsCap);
            PlayerPrefs.SetFloat(K + "renderScale", renderScale);
            PlayerPrefs.SetInt(K + "aa", (int)aa);
            PlayerPrefs.SetInt(K + "shadows", (int)shadows);
            PlayerPrefs.SetInt(K + "shadowRes", shadowRes);
            PlayerPrefs.SetInt(K + "ao", ao ? 1 : 0);
            PlayerPrefs.SetInt(K + "bloom", bloom ? 1 : 0);
            PlayerPrefs.SetInt(K + "post", post ? 1 : 0);
            PlayerPrefs.SetInt(K + "tex", textureQuality);
            PlayerPrefs.SetInt(K + "particles", particles);
            PlayerPrefs.SetInt(K + "env", envDetail);
            PlayerPrefs.SetInt(K + "reflections", reflections ? 1 : 0);
            PlayerPrefs.SetInt("bc.performance", particles); // (the old slider's key: older builds read it)
            PlayerPrefs.Save();
        }
    }

    // The settings in force, and pushing them into Unity (GameLoop owns the camera and the sun; it calls Apply on boot
    // and after every change, and UpdateShadowDistance each frame once the camera has moved).
    public static class Gfx
    {
        public static GfxSettings Current { get; private set; } = GfxSettings.Preset(GfxPreset.High);
        public static PostFx post;      // the camera's post-processing stack (null until the camera exists)
        public static Light sun;        // the match's directional light
        public static Camera cam;
        public static float stageShadowStrength = -1; // a stage's look profile's shadow strength while it's up (StageLighting; -1: the default)
        // A stage with a look profile is up: its picture is drawn with room above white (HDR), so bright light rolls off
        // instead of clipping. Not on LOW or MEDIUM, nor with POST-PROCESSING off (nothing would roll it off).
        static bool stageHdr;
        public static bool StageHdr { get => stageHdr; set { stageHdr = value; ApplyHdr(); } }
        static void ApplyHdr()
        {
            if (cam == null) return;
            cam.allowHDR = stageHdr && Current.post && Current.preset != GfxPreset.Low && Current.preset != GfxPreset.Medium
                           && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR);
        }
        public static event Action Changed; // after Apply (the game loop maps PARTICLES onto its performance level)

        public static bool RenderScaleSupported =>
            SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12 || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Vulkan
            || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal;

        public static bool ExclusiveFullscreenSupported => Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;

        // Environment detail as a share (SceneryStage / LivingStage scale their petal, cloud, bird and streak counts by it).
        public static float EnvDetail => Current.envDetail >= 1 ? 1 : 0.5f;
        public static bool CompressTextures => Current.textureQuality < 2;

        static readonly List<(int w, int h)> resolutions = new List<(int, int)>();
        static bool screenApplied;

        // Every distinct resolution the display offers (largest last), the native one always among them.
        public static List<(int w, int h)> Resolutions()
        {
            if (resolutions.Count > 0) return resolutions;
            var seen = new HashSet<long>();
            foreach (var r in Screen.resolutions)
            {
                if (r.width < 960 || r.height < 540) continue;
                if (seen.Add((long)r.width << 20 | (uint)r.height)) resolutions.Add((r.width, r.height));
            }
            int nw = Display.main.systemWidth, nh = Display.main.systemHeight;
            if (nw > 0 && nh > 0 && seen.Add((long)nw << 20 | (uint)nh)) resolutions.Add((nw, nh));
            if (resolutions.Count == 0) resolutions.Add((1920, 1080));
            resolutions.Sort((a, b) => a.w != b.w ? a.w.CompareTo(b.w) : a.h.CompareTo(b.h));
            return resolutions;
        }

        public static void Load() => Current = GfxSettings.Load();

        public static void Set(GfxSettings s, bool save = true)
        {
            Current = s;
            s.preset = s.MatchingPreset() == GfxPreset.Custom && s.preset != GfxPreset.Custom ? GfxPreset.Custom : s.preset;
            Apply();
            if (save) s.Save();
        }

        // Push the current settings into Unity. Safe to call any time (between frames); nothing in it touches the sim.
        public static void Apply()
        {
            var s = Current;
            // --- quality (shadows, AA, textures) ---
            QualitySettings.shadows = s.shadows == ShadowMode.Off ? ShadowQuality.Disable : s.shadows == ShadowMode.Hard ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowResolution = (ShadowResolution)Mathf.Clamp(s.shadowRes, 0, 3); // Low 512 .. VeryHigh 4096 (for the one directional light)
            QualitySettings.shadowCascades = s.shadowRes >= 3 ? 4 : s.shadowRes >= 1 ? 2 : 1;
            QualitySettings.shadowProjection = ShadowProjection.StableFit; // (the camera moves every frame: no edge crawl)
            QualitySettings.shadowNearPlaneOffset = 3;
            QualitySettings.shadowmaskMode = ShadowmaskMode.Shadowmask;
            QualitySettings.antiAliasing = s.aa == AaMode.Msaa2 ? 2 : s.aa == AaMode.Msaa4 ? 4 : s.aa == AaMode.Msaa8 ? 8 : 0;
#if UNITY_2022_2_OR_NEWER
            QualitySettings.globalTextureMipmapLimit = s.textureQuality == 0 ? 1 : 0; // (Unity 6's name)
#else
            QualitySettings.masterTextureLimit = s.textureQuality == 0 ? 1 : 0; // (the old name: the cloud compile check builds against Unity 2021's modules)
#endif
            QualitySettings.anisotropicFiltering = s.textureQuality == 0 ? AnisotropicFiltering.Enable : AnisotropicFiltering.ForceEnable;
            QualitySettings.softParticles = false;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.lodBias = 1.5f;
            QualitySettings.skinWeights = SkinWeights.FourBones;
            // The graphics card draws one frame while the game works out the next. (With 1, meant to save a frame of input lag,
            // each waited for the other: 8 ms of game and 9 of drawing made a 17 ms frame, so 60 Hz fell to 30.)
            QualitySettings.maxQueuedFrames = 2;
            UnityEngine.InputSystem.InputSystem.pollingFrequency = 120; // (polled pads, XInput, read twice a tick: less input jitter)
            // --- pacing ---
            QualitySettings.vSyncCount = s.vsync ? 1 : 0;
            Application.targetFrameRate = s.vsync ? -1 : (s.fpsCap > 0 ? s.fpsCap : -1);
            // --- the screen ---
            ApplyScreen(s);
            // --- the sun ---
            if (sun != null)
            {
                sun.shadows = s.shadows == ShadowMode.Off ? LightShadows.None : s.shadows == ShadowMode.Hard ? LightShadows.Hard : LightShadows.Soft;
                sun.shadowStrength = stageShadowStrength >= 0 ? stageShadowStrength : 0.68f;
                sun.shadowBias = 0.06f;
                sun.shadowNormalBias = 0.5f;
                sun.shadowNearPlane = 0.5f;
            }
            // --- the camera's post stack ---
            if (cam != null)
            {
                cam.allowMSAA = QualitySettings.antiAliasing > 0;
                ApplyHdr(); // (off but for a stage with a look profile: the shaders are made for an LDR gamma picture)
                cam.allowDynamicResolution = RenderScaleSupported && s.renderScale < 0.999f;
            }
            if (RenderScaleSupported)
            {
                float k = Mathf.Clamp(s.renderScale, 0.5f, 1);
                ScalableBufferManager.ResizeBuffers(k, k);
            }
            if (post != null)
            {
                post.bloom = s.bloom;
                post.grade = s.post;
                post.fxaa = s.aa == AaMode.Fxaa;
                post.ao = s.ao;
                post.enabled = post.bloom || post.grade || post.fxaa || post.ao;
            }
            // --- the shaders' global switches ---
            Shader.SetGlobalFloat("_BC_Reflect", s.reflections ? 1 : 0);
            Changed?.Invoke();
        }

        static void ApplyScreen(GfxSettings s)
        {
            var mode = s.display == DisplayMode.Windowed ? FullScreenMode.Windowed
                : s.display == DisplayMode.Fullscreen && ExclusiveFullscreenSupported ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow;
            int w = s.resW, h = s.resH;
            if (w <= 0 || h <= 0) { w = Display.main.systemWidth; h = Display.main.systemHeight; }
            if (w <= 0 || h <= 0) { w = 1920; h = 1080; }
            if (Application.isEditor) return; // (the Game view sets its own size)
            if (!screenApplied || Screen.width != w || Screen.height != h || Screen.fullScreenMode != mode)
                Screen.SetResolution(w, h, mode);
            screenApplied = true;
        }

        // The sun's shadows reach as far as the camera is from the fighters' plane, and a little past it (the deck, the
        // nearest scenery): the whole shadow map's resolution goes on what's in play. Call each frame after the camera moves.
        public static float shadowReach; // the menus' arena: its own reach (0: a match's, below)
        public static void UpdateShadowDistance(Camera c)
        {
            if (shadowReach > 0) { QualitySettings.shadowDistance = shadowReach; return; }
            if (c == null) return;
            float d = Mathf.Abs(c.transform.position.z) + 110;
            QualitySettings.shadowDistance = Mathf.Clamp(d, 160, 900);
        }
    }
}
