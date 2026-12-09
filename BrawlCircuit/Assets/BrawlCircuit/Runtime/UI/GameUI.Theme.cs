// =============================================================================
// GameUI.Theme.cs - the dark look of the system screens (LESSONS, CONTROLS, SOUND, GRAPHICS), after the owner's
// "System screens - dark mode" reference: deep navy panels on a faint grid with a teal edge, striped rows, cyan for
// navigation and edges, the violet gradient for the selected row / slider fill, gold for current values, completion
// and the header banner. Drawing only: the screens' logic and controller focus are their own.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static readonly Color SysBg = new Color32(0x07, 0x12, 0x26, 0xf0);       // panel
        static readonly Color SysEdge = new Color32(0x1a, 0x73, 0x98, 0xff);     // panel edge
        static readonly Color SysGrid = new Color32(0x2b, 0x55, 0x90, 0x2e);     // the panel's grid
        static readonly Color SysRowA = new Color32(0x13, 0x1f, 0x3d, 0xff);     // striped rows
        static readonly Color SysRowB = new Color32(0x0d, 0x18, 0x31, 0xff);
        static readonly Color SysTrack = new Color32(0x28, 0x36, 0x53, 0xff);    // a slider's empty track
        static readonly Color SysBannerFill = new Color32(0x20, 0x23, 0x3a, 0xff);
        static readonly Color SysGoldEdge = new Color32(0xc5, 0x9c, 0x2c, 0xff);
        static readonly Color SysSelA = new Color32(0x30, 0x59, 0xff, 0xff);     // the selected gradient, left to right
        static readonly Color SysSelB = new Color32(0x7b, 0x43, 0xf3, 0xff);
        static readonly Color SysCyan = new Color32(0x2b, 0xe6, 0xff, 0xff);

        GUIStyle sysName, sysValue, sysEyebrow, sysArrow, sysBody;

        void SysStyles()
        {
            sysName ??= new GUIStyle(h2) { fontSize = 15, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, normal = { textColor = new Color(0.92f, 0.95f, 1f) } };
            sysValue ??= new GUIStyle(h2) { fontSize = 15, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, normal = { textColor = Sun } };
            sysEyebrow ??= new GUIStyle(h2) { fontSize = 12, alignment = TextAnchor.MiddleLeft, normal = { textColor = Neon } };
            sysArrow ??= new GUIStyle(flat) { font = h2.font, fontSize = 16, fontStyle = h2.fontStyle, alignment = TextAnchor.MiddleCenter, normal = { textColor = Neon } };
            sysBody ??= new GUIStyle(label) { fontSize = 13, wordWrap = true, alignment = TextAnchor.UpperLeft, normal = { textColor = Muted } };
        }

        // A screen's panel: deep navy on a faint 32-unit grid, a teal cut-cornered edge.
        static void SysPanel(Rect r)
        {
            Fill(r, SysBg);
            if (Event.current.type == EventType.Repaint)
            {
                var g = Tex(SysGrid);
                for (float x = r.x + 32; x < r.xMax - 6; x += 32) GUI.DrawTexture(new Rect(x, r.y + 4, 1, r.height - 8), g);
                for (float y = r.y + 32; y < r.yMax - 6; y += 32) GUI.DrawTexture(new Rect(r.x + 4, y, r.width - 8, 1), g);
            }
            Frame(r, SysEdge, 2);
        }

        // The gold-edged strip that heads a screen's panel (the lesson banner, MUSIC, the graphics preset).
        static void SysBanner(Rect r)
        {
            Fill(r, SysBannerFill);
            Frame(r, SysGoldEdge, 2);
        }

        // A list row: striped by its index; the controller's row (`cursor`) the violet gradient with a cyan edge, or with
        // controls of its own inside it (`busy`: sliders, buttons) a violet tint with the cyan edge so they still read.
        static void SysRow(Rect r, int i, bool cursor, bool busy = false)
        {
            if (cursor && !busy) { if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, SysSelTex(r)); return; }
            Fill(r, i % 2 == 0 ? SysRowA : SysRowB);
            if (!cursor) return;
            Fill(r, new Color(SysSelB.r, SysSelB.g, SysSelB.b, 0.28f));
            Frame(r, SysCyan, 2);
        }

        // A volume-style slider: a rounded track, the violet gradient up to `v`, a cyan knob.
        static void SysSlider(Rect bar, float v, bool dim)
        {
            float rad = bar.height / 2, cy = bar.center.y;
            Pill(bar, SysTrack);
            v = Mathf.Clamp01(v);
            float end = bar.x + bar.width * v;
            if (v > 0)
            {
                var a = dim ? new Color(0.45f, 0.47f, 0.55f) : SysSelA;
                Circle(new Vector2(bar.x + rad, cy), rad, a);
                if (end > bar.x + rad && Event.current.type == EventType.Repaint)
                {
                    var fr = new Rect(bar.x + rad, bar.y, end - bar.x - rad, bar.height);
                    if (dim) GUI.DrawTexture(fr, Tex(a));
                    else GUI.DrawTextureWithTexCoords(fr, SysGradStrip(), new Rect(rad / bar.width, 0, v - rad / bar.width, 1));
                }
            }
            var knob = new Vector2(Mathf.Clamp(end, bar.x + rad, bar.xMax - rad), cy);
            Circle(knob, rad + 5, dim ? new Color(0.6f, 0.63f, 0.7f) : SysCyan);
            Circle(knob, rad - 1, new Color(1, 1, 1, 0.9f));
        }

        static void Pill(Rect r, Color c)
        {
            float rad = r.height / 2;
            Circle(new Vector2(r.x + rad, r.center.y), rad, c);
            Circle(new Vector2(r.xMax - rad, r.center.y), rad, c);
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(r.x + rad, r.y, r.width - 2 * rad, r.height), Tex(c));
        }

        // A key cap ("J", "SPACE"): a dark chip with an edge in its action's colour.
        void KeyCap(Rect r, string key, Color edge)
        {
            Fill(r, SysRowB);
            Frame(r, edge, 2);
            GUI.Label(r, key, chip);
        }

        // A gold pill with dark letters ("✓ DONE").
        void GoldTag(Rect r, string text)
        {
            devTag ??= new GUIStyle(chip) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = Ink } };
            Pill(r, Sun);
            GUI.Label(r, text, devTag);
        }

        // --- textures --------------------------------------------------------------------------------------
        static Texture2D sysGrad;
        static readonly Dictionary<long, Texture2D> sysSel = new Dictionary<long, Texture2D>();

        // The selected gradient as a 64 x 1 strip (a slider's fill: drawn with its own texture coordinates).
        static Texture2D SysGradStrip()
        {
            if (sysGrad != null) return sysGrad;
            sysGrad = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++) sysGrad.SetPixel(x, 0, Color.Lerp(SysSelA, SysSelB, x / 63f));
            sysGrad.Apply();
            return sysGrad;
        }

        // The selected gradient in a cut-cornered panel with a cyan edge, made at the rect's size (a 9-slice would
        // squash the gradient into its ends); one per size, the rows come in a few sizes.
        static Texture2D SysSelTex(Rect r)
        {
            int w = Mathf.Max(2 * Cut + 4, Mathf.RoundToInt(r.width)), h = Mathf.Max(2 * Cut + 4, Mathf.RoundToInt(r.height));
            long key = ((long)w << 20) | (uint)h;
            if (sysSel.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float ex = Mathf.Min(fx, w - fx), ey = Mathf.Min(fy, h - fy);
                    float d = Mathf.Min(Mathf.Min(ex, ey), (ex + ey - Cut) / 1.4142f);
                    var c = d > 2 ? Color.Lerp(SysSelA, SysSelB, fx / w) : SysCyan;
                    if (d > 2 && d < 3) c = Color.Lerp(SysCyan, c, d - 2);
                    px[y * w + x] = new Color(c.r, c.g, c.b, Mathf.Clamp01(d + 0.5f));
                }
            t.SetPixels(px);
            t.Apply();
            sysSel[key] = t;
            return t;
        }
    }
}
