// =============================================================================
// SceneLight.cs - a cutscene's own light (breakers.json "light"): put on for its camera's picture alone and taken off right after it, so the
// stage's light (StageLighting) is never disturbed and the cutscene looks the same whichever stage the match is on.
// =============================================================================
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlCircuit.View
{
    public class SceneLight : MonoBehaviour
    {
        // the stage's own additions, all off here
        static readonly string[] Off = { "_BC_Look", "_BC_FillLight", "_BC_ShadowTint", "_BC_LookFog", "_BC_LookHeight", "_BC_LookGlow", "_BC_LookBackTone",
                                         "_BC_LookBackSoft", "_BC_Bounce", "_BC_Cloud", "_BC_Smooth", "_BC_SpotN", "_BC_EnvAmt" };
        static readonly bool[] IsFloat = { true, false, false, false, false, false, false, false, false, false, true, true, true };
        static readonly int RimId = Shader.PropertyToID("_BC_StageRim"), RimDirId = Shader.PropertyToID("_BC_StageRimDir"),
            DarkId = Shader.PropertyToID("_BC_Dark"), SetId = Shader.PropertyToID("_BC_LookSet"), BackId = Shader.PropertyToID("_BC_LookBack");
        readonly Vector4[] was = new Vector4[13];
        Vector4 rimWas, rimDirWas, setWas, backWas;
        Color sunCol, sky, mid, ground, rim, sunColWas, skyWas, midWas, groundWas;
        float power, sunWas, rimAmt;
        Quaternion dir, dirWas;
        AmbientMode modeWas;
        Light sun;
        bool on, fogWas;
        public Vector4 glowAt; // a light someone carries (world place, reach; 0: none), and its colour
        public Color glow;
        public float lit = 1, edge = 1; // how much of its light, and of its rim, there is now (a scene going dark: BreakerScene's "dim")

        public void Set(object o)
        {
            sunCol = Hex(Json.Str(o, "sun", "#ffffff"));
            sky = Hex(Json.Str(o, "sky", "#808080"));
            mid = Hex(Json.Str(o, "mid", "#606060"));
            ground = Hex(Json.Str(o, "ground", "#404040"));
            rim = Hex(Json.Str(o, "rim", "#ffffff"));
            rimAmt = (float)Json.Num(o, "rimAmt", 0.5);
            power = (float)Json.Num(o, "power", 1);
            dir = Quaternion.Euler((float)Json.Num(o, "pitch", 45), (float)Json.Num(o, "yaw", 0), 0);
        }

        static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.gray;

        void OnPreCull()
        {
            if (on) return;
            on = true;
            sun = Gfx.sun != null && Gfx.sun.enabled ? Gfx.sun : null;
            if (sun == null)
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional && l.enabled) { sun = l; break; }
            if (sun != null)
            {
                sunColWas = sun.color; sunWas = sun.intensity; dirWas = sun.transform.rotation;
                sun.color = sunCol; sun.intensity = power; sun.transform.rotation = dir;
            }
            modeWas = RenderSettings.ambientMode; skyWas = RenderSettings.ambientSkyColor; midWas = RenderSettings.ambientEquatorColor; groundWas = RenderSettings.ambientGroundColor;
            fogWas = RenderSettings.fog;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = mid; RenderSettings.ambientGroundColor = ground;
            Shader.SetGlobalVector("_BC_GlowAt", glowAt);
            Shader.SetGlobalVector("_BC_GlowCol", glow);
            Shader.SetGlobalFloat(DarkId, 1 - lit); // (the paint evens out however strong the light is, so the dark is a number of its own)
            for (int i = 0; i < Off.Length; i++)
                if (IsFloat[i]) { was[i].x = Shader.GetGlobalFloat(Off[i]); Shader.SetGlobalFloat(Off[i], 0); }
                else { was[i] = Shader.GetGlobalVector(Off[i]); Shader.SetGlobalVector(Off[i], Vector4.zero); }
            rimWas = Shader.GetGlobalVector(RimId); rimDirWas = Shader.GetGlobalVector(RimDirId); setWas = Shader.GetGlobalVector(SetId); backWas = Shader.GetGlobalVector(BackId);
            Shader.SetGlobalVector(RimId, new Vector4(rim.r, rim.g, rim.b, rimAmt * edge));
            Shader.SetGlobalVector(RimDirId, new Vector3(0.25f, 0.6f, 0.75f).normalized); // (from the moon: behind them, and up)
            Shader.SetGlobalVector(SetId, new Vector4(-1, 0, 0, 0));
            Shader.SetGlobalVector(BackId, new Vector4(0, 0, 1, 1));
        }

        void OnPostRender() => Back();
        void OnDisable() => Back();

        void Back()
        {
            if (!on) return;
            on = false;
            if (sun != null) { sun.color = sunColWas; sun.intensity = sunWas; sun.transform.rotation = dirWas; }
            Shader.SetGlobalFloat(DarkId, 0);
            Shader.SetGlobalVector("_BC_GlowAt", Vector4.zero);
            RenderSettings.fog = fogWas;
            RenderSettings.ambientMode = modeWas;
            RenderSettings.ambientSkyColor = skyWas; RenderSettings.ambientEquatorColor = midWas; RenderSettings.ambientGroundColor = groundWas;
            for (int i = 0; i < Off.Length; i++)
                if (IsFloat[i]) Shader.SetGlobalFloat(Off[i], was[i].x); else Shader.SetGlobalVector(Off[i], was[i]);
            Shader.SetGlobalVector(RimId, rimWas); Shader.SetGlobalVector(RimDirId, rimDirWas); Shader.SetGlobalVector(SetId, setWas); Shader.SetGlobalVector(BackId, backWas);
        }
    }
}
