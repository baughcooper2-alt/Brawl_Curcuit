// =============================================================================
// BodyCamType.cs - the lettering a body camera burns into its footage (GameUI.BodyCam.cs): heavy capitals and figures, all one
// width, a stroke through the zero, white inside a thin soft black edge so it reads over anything. Drawn here from strokes (our
// own, no font file) into one small texture the first time it's needed.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit
{
    static class BodyCamType
    {
        // each letter's strokes on a grid 4 wide and 6 high ("xy" points, bottom left 00; | lifts the pen)
        static readonly Dictionary<char, string> Strokes = new Dictionary<char, string>
        {
            ['0'] = "10 01 05 16 36 45 41 30 10|12 34", ['1'] = "05 26 20|00 40", ['2'] = "05 16 36 45 44 00 40", ['3'] = "05 16 36 45 44 33 13|33 42 41 30 10 01", ['4'] = "30 36 02 42",
            ['5'] = "46 06 04 34 43 41 30 10 01", ['6'] = "36 16 05 01 10 30 41 42 33 03", ['7'] = "06 46 10", ['8'] = "13 04 05 16 36 45 44 33 13 02 01 10 30 41 42 33", ['9'] = "10 30 41 45 36 16 05 04 13 43",
            ['A'] = "00 26 40|12 32", ['B'] = "00 06 36 45 44 33 03|33 42 41 30 00", ['C'] = "45 36 16 05 01 10 30 41", ['D'] = "00 06 26 44 42 20 00", ['E'] = "46 06 00 40|03 33", ['F'] = "46 06 00|03 33",
            ['G'] = "45 36 16 05 01 10 30 41 43 23", ['H'] = "00 06|40 46|03 43", ['I'] = "06 46|00 40|26 20", ['J'] = "46 41 30 10 01", ['K'] = "00 06|46 03 40", ['L'] = "06 00 40", ['M'] = "00 06 23 46 40",
            ['N'] = "00 06 40 46", ['O'] = "10 01 05 16 36 45 41 30 10", ['P'] = "00 06 36 45 44 33 03", ['Q'] = "10 01 05 16 36 45 41 30 10|22 40", ['R'] = "00 06 36 45 44 33 03|23 40",
            ['S'] = "45 36 16 05 04 13 33 42 41 30 10 01", ['T'] = "06 46|26 20", ['U'] = "06 01 10 30 41 46", ['V'] = "06 20 46", ['W'] = "06 10 23 30 46", ['X'] = "00 46|06 40", ['Y'] = "06 23 46|23 20",
            ['Z'] = "06 46 00 40", ['-'] = "03 43", ['+'] = "03 43|21 25", [':'] = "21 21|24 24", ['.'] = "20 20",
        };

        const int Px = 8, Cols = 8;                                  // texture pixels to a grid step; letters to a row
        const float Pen = 0.70f, Edge = 0.42f, Soft = 0.30f;         // half a stroke's width, the black round it, how far that fades (grid steps)
        const int CellW = 7, CellH = 9;                              // a letter's box, its edge included
        public const float Advance = 6f / 6f, Leading = 9.4f / 6f;   // to the next letter and the next line, in capitals' heights
        static readonly List<char> order = new List<char>(Strokes.Keys);
        static Texture2D tex;

        public static Texture2D Tex
        {
            get
            {
                if (tex != null) return tex;
                int rows = (order.Count + Cols - 1) / Cols, w = Cols * CellW * Px, h = rows * CellH * Px;
                var px = new Color32[w * h];
                for (int i = 0; i < order.Count; i++)
                {
                    var segs = new List<(Vector2 a, Vector2 b)>();
                    foreach (var line in Strokes[order[i]].Split('|'))
                    {
                        var p = line.Split(' ');
                        for (int k = 1; k < p.Length; k++) segs.Add((At(p[k - 1]), At(p[k])));
                    }
                    int x0 = i % Cols * CellW * Px, y0 = i / Cols * CellH * Px;
                    for (int y = 0; y < CellH * Px; y++)
                        for (int x = 0; x < CellW * Px; x++)
                        {
                            var q = new Vector2((x + 0.5f) / Px - 1.5f, (y + 0.5f) / Px - 1.5f);
                            float d = 99;
                            foreach (var (a, b) in segs)
                            {
                                var ab = b - a;
                                float t = ab.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                                d = Mathf.Min(d, (q - a - ab * t).magnitude);
                            }
                            float white = Mathf.Clamp01((Pen - d) * Px + 0.5f), dark = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Pen + Edge - Soft, Pen + Edge + Soft, d));
                            byte v = (byte)(white * 255);
                            px[(y0 + y) * w + x0 + x] = new Color32(v, v, v, (byte)(Mathf.Max(white, dark) * 255));
                        }
                }
                tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, name = "body cam lettering" };
                tex.SetPixels32(px);
                tex.Apply(true);
                return tex;
            }
        }

        static Vector2 At(string p) => new Vector2(p[0] - '0', p[1] - '0');

        public static float Width(string text, float cap) => Mathf.Max(0, text.Length * Advance * cap - (Advance - 5f / 6f) * cap);

        // Where each letter of a line goes and which part of Tex it is. (x, y): the capitals' top left; cap: their height.
        public static IEnumerable<(Rect at, Rect uv)> Lay(string text, float x, float y, float cap)
        {
            float u = cap / 7f; // (a stroke's width is on top of the 6 steps)
            float step = Advance * cap, rows = (order.Count + Cols - 1) / Cols;
            for (int i = 0; i < text.Length; i++)
            {
                int k = order.IndexOf(char.ToUpperInvariant(text[i]));
                if (k < 0) continue; // (a space)
                yield return (new Rect(x + i * step - u, y - u, CellW * u, CellH * u), new Rect(k % Cols / (float)Cols, k / Cols / rows, 1f / Cols, 1f / rows));
            }
        }
    }
}
