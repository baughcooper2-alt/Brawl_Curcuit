// =============================================================================
// SkinTable.cs - a palette look's colour table (tools/fighters/palettes/palettes.py): every colour of a fighter's own paint
// and what it becomes, 32 steps a side. The fighter's shader reads it as a 3D texture (Toon.shader _Skin); pictures of the
// fighter (the HUD's face, the select screen's hexagon) go through it once on the processor.
// =============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class SkinTable
    {
        const int N = 32;
        public Texture3D texture;
        Color32[] cells; // red fastest, then green, then blue
        static readonly Dictionary<string, SkinTable> loaded = new Dictionary<string, SkinTable>();

        // The table in StreamingAssets/<file> (null when there is none), read once.
        public static SkinTable Get(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            if (loaded.TryGetValue(file, out var t) && (t == null || t.texture != null)) return t;
            t = null;
            string path = Path.Combine(Application.streamingAssetsPath, file);
            var flat = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (File.Exists(path) && flat.LoadImage(File.ReadAllBytes(path)) && flat.width == N * N && flat.height == N)
            {
                var px = flat.GetPixels32(); // (rows from the bottom up)
                t = new SkinTable { cells = new Color32[N * N * N] };
                for (int b = 0; b < N; b++)
                    for (int g = 0; g < N; g++)
                        for (int r = 0; r < N; r++) t.cells[r + N * (g + N * b)] = px[(N - 1 - g) * N * N + b * N + r];
                t.texture = new Texture3D(N, N, N, TextureFormat.RGBA32, false) { name = file, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                t.texture.SetPixels32(t.cells);
                t.texture.Apply(false, true);
            }
            else Debug.LogWarning("[BrawlCircuit] Palette table missing: " + path);
            Object.Destroy(flat);
            loaded[file] = t;
            return t;
        }

        public Color Paint(Color c)
        {
            float r = Mathf.Clamp01(c.r) * (N - 1), g = Mathf.Clamp01(c.g) * (N - 1), b = Mathf.Clamp01(c.b) * (N - 1);
            int ri = Mathf.Min((int)r, N - 2), gi = Mathf.Min((int)g, N - 2), bi = Mathf.Min((int)b, N - 2);
            r -= ri; g -= gi; b -= bi;
            Color Row(int y, int z) { int k = ri + N * (y + N * z); return Color.LerpUnclamped(cells[k], cells[k + 1], r); }
            var o = Color.LerpUnclamped(Color.LerpUnclamped(Row(gi, bi), Row(gi + 1, bi), g), Color.LerpUnclamped(Row(gi, bi + 1), Row(gi + 1, bi + 1), g), b);
            o.a = c.a;
            return o;
        }

        readonly Dictionary<Texture2D, Texture2D> pictures = new Dictionary<Texture2D, Texture2D>();

        // A picture of the fighter in this palette, painted once and kept (the picture itself when it can't be read).
        public Texture2D Picture(Texture2D of)
        {
            if (of == null || !of.isReadable) return of;
            if (pictures.TryGetValue(of, out var t) && t != null) return t;
            var px = of.GetPixels32();
            for (int i = 0; i < px.Length; i++) if (px[i].a > 0) px[i] = Paint(px[i]);
            t = new Texture2D(of.width, of.height, TextureFormat.RGBA32, true) { name = of.name + " painted", wrapMode = of.wrapMode, filterMode = of.filterMode, anisoLevel = of.anisoLevel };
            t.SetPixels32(px);
            t.Apply(true, true);
            return pictures[of] = t;
        }
    }
}
