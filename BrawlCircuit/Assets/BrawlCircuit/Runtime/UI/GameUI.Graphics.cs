// The GRAPHICS screen (SETTINGS > GRAPHICS): the preset and every option on its own row, LEFT / RIGHT (or the arrows) to
// change it, applied and saved at once (Runtime/Render/GfxSettings.cs). Rows the machine can't use are left out (RENDER
// SCALE needs DirectX 12 / Vulkan / Metal; exclusive fullscreen is Windows'). Nothing here reaches the sim.
using System;
using System.Collections.Generic;
using BrawlCircuit.Render;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        int gfxRow;
        struct GfxRow
        {
            public string name;
            public Func<GfxSettings, string> value;
            public Action<GfxSettings, int> step; // dir: -1 / +1
        }
        List<GfxRow> gfxRows;

        static readonly string[] PresetNames = { "LOW", "MEDIUM", "HIGH", "ULTRA", "CUSTOM" };
        static readonly string[] AaNames = { "OFF", "FXAA", "MSAA 2x", "MSAA 4x", "MSAA 8x" };
        static readonly string[] ShadowNames = { "OFF", "HARD", "SOFT" };
        static readonly string[] ShadowResNames = { "LOW", "MEDIUM", "HIGH", "VERY HIGH" };
        static readonly string[] DisplayNames = { "WINDOWED", "BORDERLESS", "FULLSCREEN" };
        static readonly string[] TexNames = { "LOW", "MEDIUM", "HIGH" };
        static readonly string[] LevelNames = { "LOW", "MEDIUM", "HIGH" };
        static readonly string[] EnvNames = { "LOW", "HIGH" };

        void OpenGraphics(Screen back)
        {
            settingsBack = back;
            screen = Screen.Graphics;
            gfxRow = 0;
            gfxRows = null;
        }

        static string OnOff(bool b) => b ? "ON" : "OFF";
        static int Wrap(int v, int n) => ((v % n) + n) % n;

        List<GfxRow> BuildGfxRows()
        {
            var rows = new List<GfxRow>
            {
                new GfxRow { name = "PRESET",
                    value = s => PresetNames[(int)s.preset],
                    step = (s, d) => { int p = s.preset == GfxPreset.Custom ? (d > 0 ? 0 : 3) : Wrap((int)s.preset + d, 4); s.UsePreset((GfxPreset)p); } },
                new GfxRow { name = "RESOLUTION",
                    value = s => s.resW > 0 ? s.resW + " x " + s.resH : "NATIVE",
                    step = (s, d) =>
                    {
                        var list = Gfx.Resolutions();
                        int i = list.FindIndex(r => r.w == s.resW && r.h == s.resH);
                        if (i < 0) i = list.Count; // NATIVE sits after the list
                        i = Wrap(i + d, list.Count + 1);
                        if (i == list.Count) { s.resW = 0; s.resH = 0; } else { s.resW = list[i].w; s.resH = list[i].h; }
                    } },
                new GfxRow { name = "DISPLAY MODE",
                    value = s => DisplayNames[(int)s.display],
                    step = (s, d) => { int n = Gfx.ExclusiveFullscreenSupported ? 3 : 2; s.display = (DisplayMode)Wrap((int)s.display + d, n); } },
                new GfxRow { name = "V-SYNC",
                    value = s => OnOff(s.vsync), step = (s, d) => s.vsync = !s.vsync },
                new GfxRow { name = "FRAME CAP",
                    value = s => s.fpsCap <= 0 ? "OFF" : s.fpsCap.ToString(),
                    step = (s, d) => { int i = Array.IndexOf(GfxSettings.FpsCaps, s.fpsCap); s.fpsCap = GfxSettings.FpsCaps[Wrap((i < 0 ? 0 : i) + d, GfxSettings.FpsCaps.Length)]; } },
            };
            if (Gfx.RenderScaleSupported)
                rows.Add(new GfxRow { name = "RENDER SCALE",
                    value = s => Mathf.RoundToInt(s.renderScale * 100) + "%",
                    step = (s, d) => { int pct = Mathf.RoundToInt(s.renderScale * 100); pct = Mathf.Clamp(pct + d * 10, 50, 100); s.renderScale = pct / 100f; s.preset = GfxPreset.Custom; } });
            rows.AddRange(new[]
            {
                new GfxRow { name = "ANTI-ALIASING",
                    value = s => AaNames[(int)s.aa], step = (s, d) => { s.aa = (AaMode)Wrap((int)s.aa + d, 5); s.preset = GfxPreset.Custom; } },
                new GfxRow { name = "SHADOWS",
                    value = s => ShadowNames[(int)s.shadows], step = (s, d) => { s.shadows = (ShadowMode)Wrap((int)s.shadows + d, 3); s.preset = GfxPreset.Custom; } },
                new GfxRow { name = "SHADOW RESOLUTION",
                    value = s => ShadowResNames[s.shadowRes], step = (s, d) => { s.shadowRes = Wrap(s.shadowRes + d, 4); s.preset = GfxPreset.Custom; } },
                new GfxRow { name = "AMBIENT OCCLUSION",
                    value = s => OnOff(s.ao), step = (s, d) => { s.ao = !s.ao; s.preset = GfxPreset.Custom; } },
                new GfxRow { name = "BLOOM",
                    value = s => OnOff(s.bloom), step = (s, d) => { s.bloom = !s.bloom; s.preset = GfxPreset.Custom; } },
                new GfxRow { name = "COLOUR GRADING",
                    value = s => OnOff(s.post), step = (s, d) => { s.post = !s.post; s.preset = GfxPreset.Custom; } },
                new GfxRow { name = "TEXTURE QUALITY",
                    value = s => TexNames[s.textureQuality], step = (s, d) => { s.textureQuality = Wrap(s.textureQuality + d, 3); s.preset = GfxPreset.Custom; } },
                new GfxRow { name = "PARTICLES",
                    value = s => LevelNames[s.particles], step = (s, d) => { s.particles = Wrap(s.particles + d, 3); s.preset = GfxPreset.Custom; } },
                new GfxRow { name = "ENVIRONMENT DETAIL",
                    value = s => EnvNames[s.envDetail], step = (s, d) => { s.envDetail = Wrap(s.envDetail + d, 2); s.preset = GfxPreset.Custom; } },
                new GfxRow { name = "REFLECTIONS",
                    value = s => OnOff(s.reflections), step = (s, d) => { s.reflections = !s.reflections; s.preset = GfxPreset.Custom; } },
                // (the game's own setting, not part of the presets: the fighter select's background moving or a still picture)
                new GfxRow { name = "SELECT BACKGROUND",
                    value = s => game.selectBgStill ? "STILL" : game.performance < GameLoop.PerformanceHigh ? "STILL (PARTICLES)" : "MOVING",
                    step = (s, d) => game.SetSelectBgStill(!game.selectBgStill) },
            });
            return rows;
        }

        void StepGfx(int row, int dir)
        {
            var s = Gfx.Current.Clone();
            gfxRows[row].step(s, dir);
            Gfx.Set(s);
            game.PlayUi("sfx/UI/rollover2", 0.35f);
        }

        void TickGraphics()
        {
            var (dir, confirm, back) = MenuInputAll();
            if (back) { screen = settingsBack; return; }
            gfxRows ??= BuildGfxRows();
            if (dir.y != 0) { gfxRow = Wrap(gfxRow - dir.y, gfxRows.Count); game.PlayUi("sfx/UI/rollover2", 0.35f); } // (up is +1)
            if (dir.x != 0) StepGfx(gfxRow, dir.x);
            else if (confirm) StepGfx(gfxRow, 1);
        }

        // The preset in the gold banner on top, the other rows in two columns under it (down runs on from the bottom of the
        // left column to the top of the right), the controller's row in the violet gradient, each value in gold.
        void DrawGraphics(float w, float h)
        {
            gfxRows ??= BuildGfxRows();
            SysStyles();
            Title(new Vector2(28, 10), "GRAPHICS");
            if (GUI.Button(new Rect(w - 210, 14, 184, 40), "◄  BACK", button)) screen = settingsBack;

            float pw = Mathf.Min(1180, w - 56), px = (w - pw) / 2, y0 = 84;
            int rest = gfxRows.Count - 1, perCol = (rest + 1) / 2;
            const float rh = 38, gap = 4, pad = 18;
            var panel = new Rect(px, y0, pw, pad + 50 + 14 + perCol * (rh + gap) - gap + pad);
            SysPanel(panel);
            var e = Event.current;
            float colW = (pw - pad * 2 - 16) / 2;
            for (int i = 0; i < gfxRows.Count; i++)
            {
                Rect row;
                if (i == 0) row = new Rect(px + pad, y0 + pad, pw - pad * 2, 50);
                else
                {
                    int k = i - 1, col = k / perCol;
                    row = new Rect(px + pad + col * (colW + 16), y0 + pad + 64 + (k % perCol) * (rh + gap), colW, rh);
                }
                bool on = i == gfxRow;
                if (i == 0) { if (on) SysRow(row, 0, true); else SysBanner(row); }
                else SysRow(row, i, on);
                if (e.type == EventType.MouseDown && e.button == 0 && row.Contains(e.mousePosition)) gfxRow = i;
                GUI.Label(new Rect(row.x + 16, row.y, row.width * 0.5f, row.height), i == 0 ? "QUALITY PRESET" : gfxRows[i].name, sysName);
                float vw = Mathf.Min(260, row.width * 0.44f), vx = row.xMax - vw - 8;
                TextColor(sysValue, on ? Color.white : Sun);
                if (GUI.Button(new Rect(vx, row.y + 3, 30, row.height - 6), "‹", sysArrow)) { gfxRow = i; StepGfx(i, -1); }
                GUI.Label(new Rect(vx + 30, row.y, vw - 60, row.height), gfxRows[i].value(Gfx.Current), sysValue);
                if (GUI.Button(new Rect(vx + vw - 30, row.y + 3, 30, row.height - 6), "›", sysArrow)) { gfxRow = i; StepGfx(i, 1); }
            }
            TextColor(sysValue, Sun);
            Hints(h - 46, w / 2, ("D-PAD", "Navigate"), ("◄ ►", "Change"), ("A", "Next option"), ("B", "Back"));
        }
    }
}
