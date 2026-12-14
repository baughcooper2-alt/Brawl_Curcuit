// =============================================================================
// GameUI.Motion.cs - the UI motion pack (ui/kit, the owner's "UI motion" sheets): light that moves on the menus.
//   * Buttons (components/button-shine, -charge, -press: 768 x 224 cells, a main button's own size): a white sweep
//     across a button as it takes the focus (16 frames at 30 a second), gold pulses racing round the border of the
//     focused one (a 16-frame loop at 24 a second), and a burst of sparks off its border when it's pressed (8 frames
//     at 30 a second; its cells are 1024 x 512 with the button in the middle, 128 px of room each side, 144 above and
//     below). All three are light added over the button's own art, nine-sliced so they fit any button's size.
//   * The main menu's stadium (backgrounds/spotlight-beam, crowd-flash, tunnel-glow): two stage lights sweeping slowly
//     from the lamps at the top, cameras flashing in the crowd and the glow at the end of the entrance tunnel pulsing.
//     Placed on the stadium picture by where things are in it, so they stay on them whatever the screen's shape.
//   * The call-out words: READY TO FIGHT! (callouts/ready-to-fight-sheet: in 0-3, a held loop 4-11, out 12-15, at 20 a
//     second), PAUSED and NO CONTEST (still pictures). Their code is where they're drawn (GameUI.Ready.cs, GameUI.cs,
//     GameUI.Results.cs); each falls back to the old drawn text when its picture is missing.
// Reduced motion: no sweeps, pulses, bursts or moving lights (the still words stay). Drawn in OnGUI, Repaint only.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit
{
    public partial class GameUI
    {
        static Material uiLightMat;
        readonly Dictionary<string, float> btnFocusAt = new Dictionary<string, float>();
        readonly Dictionary<string, float> btnPressAt = new Dictionary<string, float>();
        readonly Dictionary<string, int> btnSeen = new Dictionary<string, int>();

        // Light added over the screen (FxSheet with one cell: the source rect picks the part of the sheet). Null without
        // the shader.
        static Material UiLight()
        {
            if (uiLightMat != null) return uiLightMat;
            var sh = Shader.Find("BrawlCircuit/FxSheet");
            if (sh == null) return null;
            uiLightMat = new Material(sh);
            uiLightMat.SetVector("_Frame", new Vector4(1, 1, 0, 0));
            uiLightMat.SetFloat("_Additive", 1);
            uiLightMat.SetFloat("_ZTest", 8); // (Always)
            return uiLightMat;
        }

        // One cell of a cols x rows sheet (row-major from the top left) as a texture rect (Graphics.DrawTexture's: y up).
        static Rect CellUV(int cols, int rows, int frame)
        {
            int col = frame % cols, row = frame / cols;
            return new Rect(col / (float)cols, 1 - (row + 1) / (float)rows, 1f / cols, 1f / rows);
        }

        // Part `uv` of t drawn into r as added light, tinted (alpha fades it).
        static void LightQuad(Rect r, Texture2D t, Rect uv, Color tint)
        {
            var m = UiLight();
            if (m == null || t == null || r.width <= 0 || r.height <= 0) return;
            m.SetColor("_Color", tint);
            Graphics.DrawTexture(r, t, uv, 0, 0, 0, 0, Color.white, m);
        }

        // A cell nine-sliced into r: its edges (bx, by texture pixels of it) kept at `scale` of their size, the middle
        // stretched; so an overlay made for a 768 x 224 button fits a button of any size drawn with the same frame.
        static void LightSliced(Rect r, Texture2D t, Rect cell, float bx, float by, float scale, Color tint)
        {
            if (t == null) return;
            float u = bx / t.width, v = by / t.height;
            float sx = Mathf.Min(bx * scale, r.width / 2), sy = Mathf.Min(by * scale, r.height / 2);
            float[] xs = { r.x, r.x + sx, r.xMax - sx, r.xMax }, ys = { r.y, r.y + sy, r.yMax - sy, r.yMax };
            float[] us = { cell.x, cell.x + u, cell.xMax - u, cell.xMax };
            float[] vs = { cell.yMax, cell.yMax - v, cell.y + v, cell.y }; // (from the top down: the screen's y runs down)
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                    LightQuad(new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]), t,
                              new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]), tint);
        }

        // --- Buttons ------------------------------------------------------------------------------------------------
        // A main button's moving light, drawn after its frame (in the same scaling): `on` it has the focus, `pressed` it
        // was pressed this frame. sliceScale: KitSlice's scale for its frame.
        void ButtonMotion(string id, Rect r, bool on, bool pressed, float sliceScale = 1)
        {
            if (pressed) btnPressAt[id] = Time.unscaledTime;
            if (Event.current.type != EventType.Repaint || game.reducedMotion) return;
            float now = Time.unscaledTime;
            // the focus arriving (this button wasn't focused the last time it was drawn): the shine sweeps across
            bool was = btnSeen.TryGetValue(id, out int seen) && seen == 1;
            btnSeen[id] = on ? 1 : 0;
            if (on && !was) btnFocusAt[id] = now;
            if (on && btnFocusAt.TryGetValue(id, out float fa))
            {
                float age = now - fa;
                int sf = (int)(age * 30);
                if (sf < 16) LightSliced(r, Kit("components/button-shine.png"), CellUV(2, 8, sf), 48, 48, sliceScale, Color.white);
                // the pulses round the border, fading up as the shine goes
                var charge = Kit("components/button-charge.png");
                float ca = Mathf.Clamp01((age - 0.15f) / 0.3f);
                if (ca > 0) LightSliced(r, charge, CellUV(2, 8, (int)(age * 24) % 16), 48, 48, sliceScale, new Color(1, 1, 1, ca));
            }
            if (btnPressAt.TryGetValue(id, out float pa))
            {
                int pf = (int)((now - pa) * 30);
                if (pf >= 8) btnPressAt.Remove(id);
                else
                {
                    // its cell: the button in the middle, room round it for the sparks (128 px each side, 144 above and below)
                    float gx = 128 * sliceScale, gy = 144 * sliceScale;
                    var big = new Rect(r.x - gx, r.y - gy, r.width + 2 * gx, r.height + 2 * gy);
                    LightSliced(big, Kit("components/button-press.png"), CellUV(2, 4, pf), 176, 192, sliceScale, Color.white);
                }
            }
        }

        // --- The stadium --------------------------------------------------------------------------------------------
        struct CrowdFlash { public Vector2 at; public float t0, size; }
        readonly List<CrowdFlash> crowdFlashes = new List<CrowdFlash>();
        float nextFlash;
        static readonly Color BeamCyan = new Color(0.45f, 0.85f, 1f), BeamGold = new Color(1f, 0.8f, 0.35f);

        // Over the stadium picture (drawn into `full` with ScaleAndCrop from a picture iw x ih), in screen pixels.
        void DrawStadiumMotion(Rect full, float iw, float ih)
        {
            if (Event.current.type != EventType.Repaint || game.reducedMotion || UiLight() == null) return;
            float k = Mathf.Max(full.width / iw, full.height / ih);
            float ox = full.x + (full.width - iw * k) / 2, oy = full.y + (full.height - ih * k) / 2;
            Vector2 P(float u, float v) => new Vector2(ox + u * iw * k, oy + v * ih * k); // (u, v: across, down the picture)
            float px = ih * k / 941f; // (one pixel of the 1672 x 941 picture)
            float now = Time.unscaledTime;

            // the tunnel's far end: its glow pulsing out (under the beams)
            var tunnel = Kit("backgrounds/tunnel-glow.png");
            if (tunnel != null)
            {
                var c = P(0.5f, 0.715f);
                float s = 300 * px;
                LightQuad(new Rect(c.x - s / 2, c.y - s / 2, s, s), tunnel, CellUV(4, 4, (int)(now * 20) % 16), new Color(1, 1, 1, 0.75f));
            }

            // the crowd's cameras: a few flashes a second across the stands either side of the tunnel
            var flash = Kit("backgrounds/crowd-flash.png");
            if (flash != null)
            {
                if (now >= nextFlash)
                {
                    nextFlash = now + Random.Range(0.06f, 0.28f);
                    bool left = Random.value < 0.5f;
                    float u = left ? Random.Range(0.01f, 0.33f) : Random.Range(0.67f, 0.99f), v = Random.Range(0.1f, 0.74f);
                    crowdFlashes.Add(new CrowdFlash { at = P(u, v), t0 = now, size = Random.Range(34f, 58f) * px * (0.6f + 0.6f * v) });
                }
                for (int i = crowdFlashes.Count - 1; i >= 0; i--)
                {
                    var f = crowdFlashes[i];
                    int fr = (int)((now - f.t0) * 30);
                    if (fr >= 8) { crowdFlashes.RemoveAt(i); continue; }
                    LightQuad(new Rect(f.at.x - f.size / 2, f.at.y - f.size / 2, f.size, f.size), flash, CellUV(4, 2, fr), new Color(1, 1, 1, 0.9f));
                }
            }

            // the stage lights: one from each lamp cluster at the top, swinging slowly across the floor
            var beam = Kit("backgrounds/spotlight-beam.png");
            if (beam != null)
            {
                int bf = (int)(now * 12) % 8;
                // (aimed in toward the floor, each swinging between nearly straight down and the middle of the floor)
                Beam(beam, bf, P(0.36f, 0.02f), 1050 * px, -(12 + 11 * Mathf.Sin(now * 0.37f)), BeamCyan, 0.7f);
                Beam(beam, (bf + 4) % 8, P(0.64f, 0.02f), 1050 * px, 12 + 11 * Mathf.Sin(now * 0.37f + 1.9f), BeamGold, 0.6f);
            }
        }

        // One beam hanging from `lamp` (its pivot 0.5, 0.02 of the cell), `length` tall, turned `deg` (positive: its foot
        // swings left).
        static void Beam(Texture2D t, int frame, Vector2 lamp, float length, float deg, Color tint, float alpha)
        {
            float wd = length / 4; // (256 x 1024 cells)
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(deg, lamp);
            LightQuad(new Rect(lamp.x - wd / 2, lamp.y - 0.02f * length, wd, length), t, CellUV(4, 2, frame), new Color(tint.r, tint.g, tint.b, alpha));
            GUI.matrix = m;
        }

        // --- READY TO FIGHT! ----------------------------------------------------------------------------------------
        // The words from the sheet on the fighter select's banner (instead of the font's letters): `since` seconds up,
        // `going` seconds into the swipe away (else -1), centred on (cx, cy), `lettersH` tall (the words, without the
        // cell's room round them), turned `deg`. False: no sheet.
        bool ReadySheetWords(float since, float going, float cx, float cy, float lettersH, float maxW, float deg)
        {
            var t = Kit("callouts/ready-to-fight-sheet.png");
            if (t == null) return false;
            int frame;
            if (going >= 0) frame = 12 + Mathf.Min(3, (int)(going * 20));
            else if (game.reducedMotion || since >= 0.2f) frame = game.reducedMotion ? 4 : 4 + (int)((since - 0.2f) * 20) % 8;
            else frame = Mathf.Min(3, (int)(since * 20));
            float ch = lettersH / 0.6f, cw = ch * 4; // (the words fill about 60% of a cell's height and 85% of its width)
            if (cw * 0.85f > maxW) { cw = maxW / 0.85f; ch = cw / 4; }
            float alpha = going >= 0 ? 1 - Mathf.Clamp01(going / 0.25f) : 1;
            var uv = CellUV(4, 4, frame);
            float hx = 0.5f / t.width, hy = 0.5f / t.height; // (half a texel in: no bleed from the next cell)
            uv = new Rect(uv.x + hx, uv.y + hy, uv.width - 2 * hx, uv.height - 2 * hy);
            var m = GUI.matrix;
            var old = GUI.color;
            GUIUtility.RotateAroundPivot(deg, new Vector2(cx, cy));
            GUI.color = new Color(old.r, old.g, old.b, old.a * alpha);
            GUI.DrawTextureWithTexCoords(new Rect(cx - cw / 2, cy - ch / 2, cw, ch), t, uv);
            GUI.color = old;
            GUI.matrix = m;
            return true;
        }
    }
}
