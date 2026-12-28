// =============================================================================
// GameUI.BodyCam.cs - a cutscene that is somebody's body-cam footage (BreakerSceneDef.bodyCam: Kaiser's Breach and Clear):
// over the scene's own shaky camera (BreakerScene) a wide lens's dark corners, a cold tint, sensor grain, the recording
// overlay (REC, the date and running clock over the unit's number, in a body camera's own lettering: BodyCamType.cs), what's
// said as a caption, the screen whiting out as the flashbang goes off, and static as the feed opens and cuts out. Drawn off the sim's breakerFrame: it holds with the pause.
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static Texture2D lensTex, sensorTex;
        GUIStyle camCaption;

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

        // A line of the camera's own lettering (BodyCamType).
        static void Stamp(string text, float x, float y, float cap, float alpha)
        {
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            foreach (var (at, uv) in BodyCamType.Lay(text, x, y, cap)) GUI.DrawTextureWithTexCoords(at, BodyCamType.Tex, uv);
            GUI.color = old;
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

            // the stamp real footage carries: date, time and zone over the camera's name and number, both starting on one line, top right
            const float ink = 0.96f;
            float m = h * 0.045f, cap = h * 0.023f;
            int cs = 14 * 3600 + 7 * 60 + 31 + (int)s; // (a time on the clock, running)
            string clock = "2026-08-14 " + (cs / 3600).ToString("00") + ":" + (cs / 60 % 60).ToString("00") + ":" + (cs % 60).ToString("00") + " -0500";
            float left = w - m - Mathf.Max(BodyCamType.Width(clock, cap), BodyCamType.Width(scene.def.bodyCam, cap));
            Stamp(clock, left, m, cap, ink);
            Stamp(scene.def.bodyCam, left, m + cap * BodyCamType.Leading, cap, ink);
            if (f / 30 % 2 == 0) Circle(new Vector2(m + cap * 0.5f, m + cap * 0.5f), cap * 0.42f, new Color(1f, 0.18f, 0.15f, 0.95f));
            Stamp("REC", m + cap * 1.5f, m, cap, ink);

            // (the game's own fonts: one made from the system's drew the match clock's digits in place of every label)
            camCaption ??= new GUIStyle(GUI.skin.label) { font = bodyFont, fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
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
