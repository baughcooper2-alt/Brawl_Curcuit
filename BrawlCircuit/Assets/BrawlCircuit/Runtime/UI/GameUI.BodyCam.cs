// =============================================================================
// GameUI.BodyCam.cs - a cutscene that is somebody's body-cam footage (BreakerSceneDef.bodyCam: Kaiser's Breach and Clear):
// over the scene's own shaky camera (BreakerScene) a wide lens's dark corners, a cold tint, sensor grain, the recording
// overlay (REC, the unit, the clock running), what's said as a caption, the screen whiting out as the flashbang goes off, and
// static as the feed opens and cuts out. Drawn off the sim's breakerFrame: it holds with the pause.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static Texture2D lensTex, sensorTex;
        GUIStyle camText, camCaption;

        // Clear in the middle, near black at the corners.
        static Texture2D LensTex()
        {
            if (lensTex != null) return lensTex;
            const int n = 128;
            lensTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1;
                    float d = Mathf.Sqrt(u * u + v * v * 0.8f);
                    px[y * n + x] = new Color(0, 0, 0, 0.94f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.72f, 1.3f, d)));
                }
            lensTex.SetPixels(px);
            lensTex.Apply();
            return lensTex;
        }

        static Texture2D SensorTex()
        {
            if (sensorTex != null) return sensorTex;
            const int n = 256;
            sensorTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int i = 0; i < px.Length; i++)
            {
                float g = Hash(i, 3), a = Hash(i, 5);
                px[i] = new Color(g > 0.5f ? 1 : 0, g > 0.5f ? 1 : 0, g > 0.5f ? 1 : 0, a * a * 0.16f);
            }
            sensorTex.SetPixels(px);
            sensorTex.Apply();
            return sensorTex;
        }

        void DrawBodyCam(SimWorld world, int f, float w, float h)
        {
            var scene = game.breakerScene;
            float s = f / 60f;
            var all = new Rect(0, 0, w, h);
            Fill(all, new Color(0.04f, 0.1f, 0.12f, 0.16f), false); // (a cheap sensor's cold cast)
            GUI.DrawTextureWithTexCoords(all, SensorTex(), new Rect(Hash(f, 1), Hash(f, 2), w / 420f, h / 420f));
            GUI.DrawTexture(all, LensTex());

            float white = scene.White(s);
            if (white > 0) Fill(all, new Color(1, 1, 1, white), false);

            // (the game's own fonts: one made from the system's drew the match clock's digits in place of every label)
            camText ??= new GUIStyle(GUI.skin.label) { font = bodyFont, fontSize = 20, alignment = TextAnchor.UpperRight, clipping = TextClipping.Overflow, wordWrap = false };
            camCaption ??= new GUIStyle(GUI.skin.label) { font = bodyFont, fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            var ink = new Color(0.92f, 0.96f, 0.97f, 0.92f);
            float m = h * 0.055f;
            int cs = 14 * 3600 + 7 * 60 + 31 + (int)s; // (a time on the clock, running)
            string clock = (cs / 3600).ToString("00") + ":" + (cs / 60 % 60).ToString("00") + ":" + (cs % 60).ToString("00") + "." + (f % 60 * 100 / 60).ToString("00");
            camText.alignment = TextAnchor.UpperRight;
            OutlinedText(new Rect(w - m - 500, m, 500, 26), clock, camText, ink, 1);
            OutlinedText(new Rect(w - m - 500, m + 26, 500, 26), scene.def.bodyCam, camText, ink, 1);
            camText.alignment = TextAnchor.UpperLeft;
            if (f / 30 % 2 == 0) Circle(new Vector2(m + 8, m + 12), 7, new Color(1f, 0.18f, 0.15f, 0.95f));
            OutlinedText(new Rect(m + 24, m, 200, 26), "REC", camText, ink, 1);

            if (scene.Seq != null)
                foreach (var (text, bt, dur, col) in scene.Seq.banners)
                {
                    if (s < bt || s > bt + dur) continue;
                    var size = camCaption.CalcSize(new GUIContent(text));
                    var r = new Rect((w - size.x) / 2 - 16, h * 0.84f, size.x + 32, size.y + 12);
                    Fill(r, new Color(0, 0, 0, 0.62f), false);
                    OutlinedText(r, text, camCaption, col, 1);
                }

            float st = scene.Static(s);
            if (f < 7) st = 1 - f / 7f;
            if (st > 0) DrawStatic(w, h, st);
        }
    }
}
