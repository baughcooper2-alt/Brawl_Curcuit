// =============================================================================
// GameUI.Slice.cs - a cutscene shot like a film (BreakerSceneDef.cinema: Kurenai's courtyard): wide black bars, a flash on its biggest blows,
// and its end. As the last strike lands a line of light crosses the picture along it; on the next frame the match is back, its last blow landing, with
// the courtyard's last picture flying off it in two halves. Reduced motion: no halves, the plain fade every other cutscene ends with
// (GameUI.Breaker.cs). Reduced flashes: no flash, a dimmer line.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        const float SliceTime = 0.40f, SliceDeg = 62, CinemaBar = 0.105f; // (degrees, down the screen: her sword's fall, from the upper left)
        const int SliceLine = 7;                                          // the frames the line takes to cross
        RenderTexture sliceStill;
        float sliceAt;
        Material sliceMat;

        public void StartSlice(RenderTexture still)
        {
            EndSlice();
            sliceStill = still;
            sliceAt = Time.unscaledTime;
        }

        void EndSlice()
        {
            if (sliceStill == null) return;
            sliceStill.Release();
            Object.Destroy(sliceStill);
            sliceStill = null;
        }

        void CinemaBars(float w, float h, float k)
        {
            float b = h * CinemaBar * Mathf.SmoothStep(0, 1, k);
            if (b <= 0) return;
            Fill(new Rect(-40, -40, w + 80, b + 40), Color.black, false);
            Fill(new Rect(-40, h - b, w + 80, b + 40), Color.black, false);
        }

        // Over the scene, frame f of it.
        void DrawCinema(SimWorld world, int f, float w, float h)
        {
            float flash = game.breakerScene.White(f / 60f);
            if (flash > 0 && !game.reducedFlashes) Fill(new Rect(-40, -40, w + 80, h + 80), new Color(1f, 0.86f, 0.86f, 0.8f * Mathf.Clamp01(flash)), false);
            CinemaBars(w, h, f / 16f);
            int left = world.breakerFrames - f;
            if (game.reducedMotion) { if (left < 18) WhiteOut(w, h, 1 - (left - 4) / 14f); }
            else if (left <= SliceLine) SliceStreak(w, h, 1 - (left - 1) / (float)SliceLine, 1);
        }

        static Vector2 SliceDir => new Vector2(Mathf.Cos(SliceDeg * Mathf.Deg2Rad), Mathf.Sin(SliceDeg * Mathf.Deg2Rad));

        // The line of light, `reach` of the way across, `a` as bright.
        void SliceStreak(float w, float h, float reach, float a)
        {
            if (reach <= 0 || a <= 0) return;
            var d = SliceDir;
            Vector2 c = new Vector2(w / 2, h / 2), from = c - d * w * 0.62f, to = Vector2.Lerp(from, c + d * w * 0.62f, reach);
            if (game.reducedFlashes) a *= 0.5f;
            Line(from, to, new Color(1f, 0.10f, 0.18f, 0.35f * a), 26);
            Line(from, to, new Color(1f, 0.22f, 0.28f, 0.8f * a), 10);
            Line(from, to, new Color(1f, 0.95f, 0.93f, a), 4);
        }

        // Over the match again: the two halves going, the bars drawing back.
        void DrawSlice(float w, float h)
        {
            if (sliceStill == null || Event.current.type != EventType.Repaint) return;
            float u = (Time.unscaledTime - sliceAt) / SliceTime;
            if (u >= 1) { EndSlice(); return; }
            if (sliceMat == null) sliceMat = new Material(Shader.Find("Hidden/BlitCopy"));
            float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height, s = H / h;
            var d = SliceDir;
            var n = new Vector2(-d.y, d.x);                      // (down the screen from the line)
            float go = (0.3f + 0.7f * u) * u, apart = go * 0.62f * (Mathf.Abs(n.x) * W + Mathf.Abs(n.y) * H), along = go * W * 0.10f;
            sliceMat.mainTexture = sliceStill;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, W, H, 0);
            sliceMat.SetPass(0);
            GL.Begin(GL.TRIANGLES);
            for (int side = -1; side <= 1; side += 2) Half(W, H, n * side, n * (side * apart) + d * (side * along));
            GL.End();
            GL.PopMatrix();
            Vector2 mid = new Vector2(w / 2, h / 2);
            for (int side = -1; side <= 1; side += 2)            // each half's edge still burning
            {
                Vector2 o = (n * (side * apart) + d * (side * along)) / s, a = mid + o - d * w * 0.7f, b = mid + o + d * w * 0.7f;
                Line(a, b, new Color(1f, 0.12f, 0.2f, 0.55f * (1 - u)), 12);
                Line(a, b, new Color(1f, 0.92f, 0.9f, 1 - u), 3);
            }
            if (!game.reducedFlashes)
            {
                float k = 1 - u * SliceTime / 0.13f;
                if (k > 0) Fill(new Rect(-40, -40, w + 80, h + 80), new Color(1f, 0.80f, 0.80f, 0.6f * k * k), false);
            }
            CinemaBars(w, h, 1 - u * 1.4f);
        }

        // The part of the screen on the `n` side of the line through its middle, drawn `off` away (pixels, y down).
        static readonly Vector2[] sliceCut = new Vector2[8];
        static void Half(float W, float H, Vector2 n, Vector2 off)
        {
            var c = new Vector2(W / 2, H / 2);
            int m = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = Corner(i, W, H), b = Corner((i + 1) % 4, W, H);
                float da = Vector2.Dot(a - c, n), db = Vector2.Dot(b - c, n);
                if (da >= 0) sliceCut[m++] = a;
                if (da >= 0 != db >= 0) sliceCut[m++] = Vector2.Lerp(a, b, da / (da - db));
            }
            for (int i = 1; i + 1 < m; i++)
                foreach (var p in new[] { sliceCut[0], sliceCut[i], sliceCut[i + 1] })
                {
                    GL.TexCoord2(p.x / W, 1 - p.y / H);
                    GL.Vertex3(p.x + off.x, p.y + off.y, 0);
                }
        }

        static Vector2 Corner(int i, float W, float H) => new Vector2(i == 1 || i == 2 ? W : 0, i >= 2 ? H : 0);
    }
}
