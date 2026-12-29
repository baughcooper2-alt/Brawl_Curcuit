// =============================================================================
// ProjectilesView.Kurenai.cs - what Kurenai sends out: the red crescent off a drawn blade, as big as it was charged, and the three
// copies of herself of her first Power (her own body in a pose of hers: FighterView.Kurenai.cs).
// =============================================================================
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class ProjectilesView
    {
        static Mesh krMoon;
        static readonly Color KrTrail = new Color(1f, 0.16f, 0.25f, 0.42f);

        static bool KurenaiShot(string visual) => visual != null && visual.StartsWith("kurenai_");

        // A crescent one unit in radius, opening backward: white along its middle, red to its edges, gone at the points.
        internal static Mesh KrMoon()
        {
            if (krMoon != null) return krMoon;
            const int n = 28;
            var v = new Vector3[(n + 1) * 5];
            var c = new Color[(n + 1) * 5];
            var t = new int[n * 24];
            Color red = EffectsView.KrRed, hot = new Color(1f, 0.96f, 0.93f), deep = new Color(0.72f, 0.02f, 0.10f);
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = Mathf.Lerp(-78, 78, u) * Mathf.Deg2Rad, w = 0.42f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * u)), 0.8f) + 0.01f;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 1.25f, 0);
                float ends = Mathf.Clamp01(Mathf.Sin(Mathf.PI * u) * 2.2f);
                float[] at = { 1.04f, 0.97f, 0.97f - w * 0.35f, 0.97f - w * 0.7f, 0.97f - w * 1.25f };
                Color[] col = { new Color(red.r, red.g, red.b, 0), new Color(red.r, red.g, red.b, ends), new Color(hot.r, hot.g, hot.b, ends), new Color(red.r, red.g, red.b, 0.9f * ends), new Color(deep.r, deep.g, deep.b, 0) };
                for (int k = 0; k < 5; k++) { v[i * 5 + k] = d * at[k]; c[i * 5 + k] = col[k]; }
                if (i == n) continue;
                for (int k = 0; k < 4; k++)
                {
                    int o = (i * 4 + k) * 6, p = i * 5 + k;
                    t[o] = p; t[o + 1] = p + 5; t[o + 2] = p + 1; t[o + 3] = p + 1; t[o + 4] = p + 5; t[o + 5] = p + 6;
                }
            }
            krMoon = new Mesh { name = "kurenai crescent", vertices = v, colors = c, triangles = t };
            krMoon.RecalculateBounds();
            return krMoon;
        }

        // The same moon as a plain solid shape, fatter: the sign over her head. Six indices for each step from its lower point up.
        internal const int MoonSegs = 24;
        static Mesh moonShape;
        internal static Mesh MoonShape()
        {
            if (moonShape != null) return moonShape;
            var v = new Vector3[(MoonSegs + 1) * 2];
            var t = new int[MoonSegs * 6];
            for (int i = 0; i <= MoonSegs; i++)
            {
                float u = i / (float)MoonSegs, a = Mathf.Lerp(-112, 112, u) * Mathf.Deg2Rad, w = 0.62f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * u)), 0.75f);
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                v[i * 2] = d; v[i * 2 + 1] = d * (1 - w);
                if (i == MoonSegs) break;
                int o = i * 6, p = i * 2;
                t[o] = p; t[o + 1] = p + 1; t[o + 2] = p + 2; t[o + 3] = p + 2; t[o + 4] = p + 1; t[o + 5] = p + 3;
            }
            moonShape = new Mesh { name = "kurenai moon", vertices = v, triangles = t };
            moonShape.RecalculateNormals();
            moonShape.RecalculateBounds();
            return moonShape;
        }

        void CreateKurenai(Entry e)
        {
            e.model = new GameObject("model").transform;
            e.model.SetParent(e.go.transform, false);
            bool whole = e.visual == "kurenai_fullmoon"; // (all the sword could hold)
            if (e.visual != "kurenai_crescent" && !whole) return;
            for (int i = 0; i < (whole ? 4 : 2); i++) // the blade of it, and fainter ones behind
            {
                var g = new GameObject("crescent");
                g.transform.SetParent(e.model, false);
                g.transform.localPosition = new Vector3(-0.45f * i, 0, 0.1f * i);
                g.transform.localScale = Vector3.one * (1 - 0.18f * i);
                g.AddComponent<MeshFilter>().sharedMesh = KrMoon();
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = Shared(Mat.GlowAlpha, i == 0 ? Color.white : new Color(1, 1, 1, i == 1 && whole ? 0.6f : 0.35f / Mathf.Max(1, i - 1)));
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            AddTrail(e.go, KrTrail, A(KrTrail, 0), whole ? 0.13f : 0.16f, e.r * (whole ? 1.0f : 1.7f), 0, true);
        }

        // True: this shot is one of hers, placed.
        bool UpdateKurenai(Entry e, Projectile p, ProjectileDef pd, float x, float y, Vector2 vel, float alpha)
        {
            if (!KurenaiShot(e.visual)) return false;
            float age = p.age + alpha;
            e.go.transform.localPosition = new Vector3(x, y, -1.5f);
            if (e.visual == "kurenai_clone")
            {
                FighterView.Fox(p.owner)?.DrawClone(p.id == "clone0" ? 0 : p.id == "clone1" ? 1 : 2, age, (float)pd.life, x, y, p.facing);
                return true;
            }
            float a = vel.sqrMagnitude > 1e-4f ? Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg : p.facing > 0 ? 0 : 180;
            e.model.localRotation = Quaternion.Euler(0, 0, a);
            float grow = Mathf.Clamp01((age + 1) / 4f), end = Mathf.Clamp01(((float)pd.life - age) / 6f);
            if (e.visual == "kurenai_fullmoon" && p.age != e.krAge && p.age % 2 == 0) effects.KrWake(x, y, e.r, p.facing);
            e.krAge = p.age;
            e.model.localScale = new Vector3(1, 1, 1) * e.r * (0.55f + (float)p.power) * grow * (0.35f + 0.65f * end) * (1 + 0.05f * Mathf.Sin(age * 0.9f));
            return true;
        }
    }
}
