// =============================================================================
// GameUI.Wash.cs - water over the whole screen, into an underwater cutscene and out of it again (BreakerSceneDef.wash; Finn's ultimate): it
// rises over the match while the wave has them, clears once they are under, rises again with the geyser and runs off the match. No cut.
// =============================================================================
using BrawlCircuit.Sim;
using BrawlCircuit.View;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static Texture2D washTex;
        float washOutAt = -1;
        bool washWas, washBlast;
        const int WashFrom = 9, WashFull = 25; // (frames of the throw before its cutscene)

        // A sheet of water: foam along an uneven top edge, bands of blue under it.
        static Texture2D WashTex()
        {
            if (washTex != null) return washTex;
            const int W = 512, H = 256;
            washTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color[W * H];
            for (int x = 0; x < W; x++)
            {
                float a = x / (float)W * Mathf.PI * 2, top = 0.90f + 0.045f * Mathf.Sin(a * 2) + 0.022f * Mathf.Sin(a * 5 + 1) + 0.012f * Mathf.Sin(a * 11 + 2);
                for (int y = 0; y < H; y++)
                {
                    float v = y / (H - 1f), d = top - v; // (how far under the edge)
                    float band = Mathf.Sin(v * 21 + 1.6f * Mathf.Sin(a * 3) + Mathf.Sin(a * 7 + v * 9));
                    var c = Color.Lerp(new Color(0.02f, 0.20f, 0.62f), new Color(0.07f, 0.50f, 0.95f), Mathf.Clamp01(v * 1.1f));
                    if (band > 0.72f) c = Color.Lerp(c, new Color(0.35f, 0.80f, 1), 0.55f);
                    if (d < 0.05f + 0.02f * Mathf.Sin(a * 9)) c = new Color(0.90f, 0.98f, 1);
                    c.a = Mathf.Clamp01(d * H * 0.5f);
                    px[y * W + x] = c;
                }
            }
            washTex.SetPixels(px);
            washTex.Apply(false, true);
            return washTex;
        }

        // `up`: how much of the screen it has covered, from the bottom; `a`: how solid.
        void DrawWash(float w, float h, float up, float a)
        {
            if (up <= 0 || a <= 0 || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            float t = game.reducedMotion ? 0 : Time.unscaledTime;
            for (int i = 0; i < 2; i++) // (a paler one a little ahead of it)
            {
                float k = Mathf.Clamp01(up * (i == 0 ? 1.12f : 1)), tall = h * 1.35f;
                GUI.color = new Color(1, 1, 1, a * (i == 0 ? 0.55f : 1));
                GUI.DrawTextureWithTexCoords(new Rect(0, h - tall * k, w, tall), WashTex(), new Rect(t * (i == 0 ? 0.55f : -0.35f) + i * 0.4f, 0, 1.3f, 1));
            }
            GUI.color = old;
        }

        // Over the cutscene, frame f of `total`.
        void DrawWashScene(int f, int total, float w, float h)
        {
            if (f < 34) DrawWash(w, h, 1, 1 - Mathf.SmoothStep(0, 1, (f - 4) / 30f));
            if (Blasts(game.breakerScene?.def)) WhiteOut(w, h, Mathf.Max(game.breakerScene.White(f / 60f), 1 - (total - f - 4) / 14f)); // (it ends in an explosion)
            else DrawWash(w, h, Mathf.SmoothStep(0, 1, 1 - (total - f - 3) / 30f), 1);
        }

        static bool Blasts(BreakerSceneDef d) => d != null && d.white.Count > 0;

        // Over the match, before it and after it.
        void DrawWashMatch(SimWorld world, float w, float h)
        {
            bool on = world.breakerBy >= 0 && world.breakerScene != null && BreakerScenes.For(world.breakerScene)?.wash == true;
            if (on) washBlast = Blasts(BreakerScenes.For(world.breakerScene));
            if (washWas && !on && !washBlast) washOutAt = Time.unscaledTime;
            washWas = on;
            if (on) { washOutAt = -1; return; }
            if (washOutAt >= 0)
            {
                float k = (Time.unscaledTime - washOutAt) / 0.55f;
                if (k >= 1) washOutAt = -1;
                else { DrawWash(w, h, 1 - k * k, 1); return; }
            }
            foreach (var f in world.fighters)
                if (f.tide > 0 && f.state == FState.THROW && f.stateFrame > WashFrom)
                    DrawWash(w, h, Mathf.SmoothStep(0, 1, (f.stateFrame - WashFrom) / (float)(WashFull - WashFrom)), 1);
        }
    }
}
