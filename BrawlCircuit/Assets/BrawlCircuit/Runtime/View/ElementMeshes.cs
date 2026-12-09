// Shapes for elemental effects and shots (fire, ice, energy), shared by EffectsView and ProjectilesView:
//   * Crystal: a six-sided shard of ice, flat-shaded so each facet catches the light on its own (the Ice shader)
//   * Flame: a tongue of fire facing the camera, its round head at the origin, its tail licking back along -X
//   * GlowLens: a soft bolt of light along Y, pointed at both ends (laser shots)
// Each is built once and shared.
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public static class ElementMeshes
    {
        static Mesh crystal, flame, glowLens;

        // An ice shard along Y, -0.5 (its short back point) to 0.5 (its sharp tip), 1 across at its widest: a hexagonal
        // body narrowing a little toward the tip, its rings a touch uneven and twisted so the facets don't line up.
        public static Mesh Crystal()
        {
            if (crystal != null) return crystal;
            const int sides = 6;
            var rng = new System.Random(7);
            float J() => 0.86f + 0.14f * (float)rng.NextDouble();
            var back = new Vector3(0, -0.5f, 0);
            var tip = new Vector3(0, 0.5f, 0);
            var ringA = new Vector3[sides];
            var ringB = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = a + 0.18f;
                ringA[i] = new Vector3(Mathf.Cos(a) * 0.46f * J(), -0.3f, Mathf.Sin(a) * 0.46f * J());
                ringB[i] = new Vector3(Mathf.Cos(b) * 0.5f * J(), 0.12f, Mathf.Sin(b) * 0.5f * J());
            }
            var tris = new List<(Vector3, Vector3, Vector3)>();
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                tris.Add((back, ringA[i], ringA[j]));
                tris.Add((ringA[i], ringB[i], ringB[j]));
                tris.Add((ringA[i], ringB[j], ringA[j]));
                tris.Add((ringB[i], tip, ringB[j]));
            }
            return crystal = Faceted("ice crystal", tris);
        }

        // Triangles, each with its own vertices and its face's normal (flat shading), turned to face out from the Y axis.
        internal static Mesh Faceted(string name, List<(Vector3 a, Vector3 b, Vector3 c)> tris)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var col = new List<Color>();
            var t = new List<int>();
            foreach (var (a, b0, c0) in tris)
            {
                var b = b0;
                var c = c0;
                var mid = (a + b + c) / 3;
                var fn = Vector3.Cross(b - a, c - a).normalized;
                var outward = new Vector3(mid.x, 0, mid.z);
                if (outward.sqrMagnitude < 1e-6f) outward = new Vector3(0, mid.y, 0);
                if (Vector3.Dot(fn, outward) < 0) { (b, c) = (c, b); fn = -fn; }
                int k = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(fn); n.Add(fn); n.Add(fn);
                col.Add(Color.white); col.Add(Color.white); col.Add(Color.white);
                t.Add(k); t.Add(k + 1); t.Add(k + 2);
            }
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(col);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        // A flame (vertex alpha, the Trail shader): a round head of radius 1 at the origin, solid through its middle,
        // its edges going ragged and see-through along the tail, which licks out to x = -3.
        public static Mesh Flame()
        {
            if (flame != null) return flame;
            var rim = new List<Vector2>();
            var alpha = new List<float>();
            for (int i = 0; i <= 8; i++) // the head, round at the front
            {
                float a = -Mathf.PI / 2 + i * Mathf.PI / 8;
                rim.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                alpha.Add(0.9f);
            }
            const int n = 10;
            for (int i = 1; i < n; i++) // the top edge, back to the tail, licking up and down
            {
                float u = i / (float)n;
                rim.Add(new Vector2(-3f * u, Mathf.Pow(1 - u, 1.3f) * (1 + 0.22f * Mathf.Sin(u * 9f))));
                alpha.Add(0.9f * Mathf.Pow(1 - u, 1.4f));
            }
            rim.Add(new Vector2(-3.1f, 0.05f));
            alpha.Add(0);
            for (int i = n - 1; i >= 1; i--) // the bottom edge, back to the head
            {
                float u = i / (float)n;
                rim.Add(new Vector2(-2.6f * u, -Mathf.Pow(1 - u, 1.2f) * (1 + 0.25f * Mathf.Sin(u * 7f + 1.3f))));
                alpha.Add(0.9f * Mathf.Pow(1 - u, 1.4f));
            }
            var v = new List<Vector3> { new Vector3(-0.15f, 0, 0) };
            var c = new List<Color> { Color.white };
            var t = new List<int>();
            int m = rim.Count;
            for (int i = 0; i < m; i++) { v.Add(rim[i] * 0.55f + new Vector2(-0.07f, 0)); c.Add(new Color(1, 1, 1, Mathf.Lerp(1, alpha[i], 0.3f))); }
            for (int i = 0; i < m; i++) { v.Add(rim[i]); c.Add(new Color(1, 1, 1, alpha[i] * 0.85f)); }
            for (int i = 0; i < m; i++)
            {
                int j = (i + 1) % m;
                t.AddRange(new[] { 0, 1 + i, 1 + j });
                t.AddRange(new[] { 1 + i, 1 + m + i, 1 + j, 1 + j, 1 + m + i, 1 + m + j });
            }
            flame = new Mesh { name = "flame" };
            flame.SetVertices(v);
            flame.SetColors(c);
            flame.SetTriangles(t, 0);
            flame.RecalculateBounds();
            return flame;
        }

        // A soft bolt of light (vertex alpha) along Y, -1 to 1, 1 across in the middle: brightest down its middle,
        // fading to nothing at its edges, pointed at both ends.
        public static Mesh GlowLens()
        {
            if (glowLens != null) return glowLens;
            const int rows = 11;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i < rows; i++)
            {
                float y = -1 + 2f * i / (rows - 1), s = 1 - y * y;
                float hw = 0.5f * Mathf.Pow(s, 0.7f), a = Mathf.Pow(s, 0.45f);
                v.Add(new Vector3(-hw, y, 0)); c.Add(new Color(1, 1, 1, 0));
                v.Add(new Vector3(0, y, 0)); c.Add(new Color(1, 1, 1, a));
                v.Add(new Vector3(hw, y, 0)); c.Add(new Color(1, 1, 1, 0));
                if (i == 0) continue;
                int b = (i - 1) * 3;
                t.AddRange(new[] { b, b + 3, b + 1, b + 1, b + 3, b + 4, b + 1, b + 4, b + 2, b + 2, b + 4, b + 5 });
            }
            glowLens = new Mesh { name = "glow lens" };
            glowLens.SetVertices(v);
            glowLens.SetColors(c);
            glowLens.SetTriangles(t, 0);
            glowLens.RecalculateBounds();
            return glowLens;
        }
    }
}
