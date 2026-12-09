using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    // Breakable glass walls (stage JSON "glass": Titans Tower: Inside's windows), as the sim has them (SimWorld.glassHits /
    // glassBroken, Physics.TryGlass). Each slam ("glassCrack") leaves a star of cracks on that pane where it struck, lying
    // in the glass; every crack on a pane grows longer and brighter with its hits, so the next slam reads as the one
    // before it breaks. A broken pane's set node (the JSON's "nodes", e.g. "wall_l") is hidden and its cracks go (its
    // shards fly from EffectsView, "glassShatter"). Drawn from the world's state every frame, so a rolled-back or replayed
    // match, a respawn or a new match (whole glass) always shows what the sim has.
    public class GlassWalls
    {
        readonly Transform root;
        readonly GlassDef def;
        readonly double[] face;          // each wall's inner face (x)
        readonly int[] side;             // -1: the left wall (the room to its right), +1: the right wall
        readonly List<Transform>[] panes;
        readonly List<(GameObject go, Material m, int atHit)>[] cracks;
        static Texture2D crackTex;
        static Shader shader;

        public GlassWalls(Transform root, StageDef stage, SceneryStage scenery)
        {
            this.root = root;
            def = stage.glass;
            int n = def.solids.Count;
            face = new double[n];
            side = new int[n];
            panes = new List<Transform>[n];
            cracks = new List<(GameObject, Material, int)>[n];
            for (int i = 0; i < n; i++)
            {
                int si = def.solids[i];
                var s = si >= 0 && si < stage.solids.Count ? stage.solids[si] : null;
                bool left = s != null && (s.x1 + s.x2) / 2 < 0;
                side[i] = left ? -1 : 1;
                face[i] = s == null ? 0 : left ? s.x2 : s.x1;
                panes[i] = new List<Transform>();
                cracks[i] = new List<(GameObject, Material, int)>();
                string nm = i < def.nodes.Count ? def.nodes[i] : (left ? "wall_l" : "wall_r");
                var t = scenery?.Node(nm);
                if (t != null) panes[i].Add(t);
                else if (stage.living != null) // (a living stage's panes: nodes of its platform model, the Titans' living room)
                    foreach (var candidate in root.GetComponentsInChildren<Transform>(true))
                        if (candidate.name == nm) panes[i].Add(candidate);
            }
        }

        // this tick's slams: a crack where each struck
        public void OnEvents(SimWorld w)
        {
            foreach (var e in w.events)
                if (e.type == "glassCrack" && e.hits >= 0 && e.hits < cracks.Length) AddCrack(e.hits, (float)e.y, (int)e.level, (float)e.kb);
        }

        public void Sync(SimWorld w, Camera cam)
        {
            if (w == null || w.glassHits == null) return;
            for (int i = 0; i < cracks.Length && i < w.glassHits.Length; i++)
            {
                bool broken = w.glassBroken[i];
                foreach (var p in panes[i]) if (p != null && p.gameObject.activeSelf == broken) p.gameObject.SetActive(!broken);
                int hits = w.glassHits[i];
                // gone, or rolled back to fewer hits than drawn: drop the cracks it no longer has
                for (int k = cracks[i].Count - 1; k >= 0; k--)
                    if (broken || cracks[i][k].atHit > hits)
                    {
                        Object.Destroy(cracks[i][k].go);
                        Object.Destroy(cracks[i][k].m);
                        cracks[i].RemoveAt(k);
                    }
                // more hits, more pronounced: every crack on the pane spreads and brightens toward the break
                float k01 = def.hits <= 1 ? 1 : Mathf.Clamp01((hits - 1f) / (def.hits - 1f));
                foreach (var (go, m, atHit) in cracks[i])
                {
                    var cs = go.GetComponent<CrackSize>();
                    float grow = 1 + 0.55f * (hits - atHit);
                    if (cs != null && !Mathf.Approximately(cs.grow, grow)) { cs.grow = grow; go.transform.localScale = new Vector3(cs.size * grow, cs.size * grow, 1); }
                    m.color = new Color(0.92f, 0.96f, 1f, Mathf.Lerp(0.6f, 1f, k01));
                }
            }
        }

        void AddCrack(int i, float y, int hits, float speed)
        {
            crackTex ??= MakeCrackTex();
            shader ??= Shader.Find("Sprites/Default");
            if (shader == null) return;
            var m = new Material(shader) { mainTexture = crackTex, color = new Color(0.92f, 0.96f, 1f, 0.6f) };
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.name = "Glass crack";
            go.transform.SetParent(root, false);
            // lying in the pane (the plane x = its face, a hair inside the room), where they struck, turned a random way
            go.transform.localPosition = new Vector3((float)face[i] - side[i] * 0.6f, y, Random.Range(-6f, 6f));
            go.transform.localRotation = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            float size = Mathf.Clamp(46 + speed * 9, 50, 110);
            go.transform.localScale = new Vector3(size, size, 1);
            go.AddComponent<CrackSize>().size = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            cracks[i].Add((go, m, Mathf.Max(1, hits)));
        }

        public void Destroy()
        {
            foreach (var l in cracks)
                foreach (var (go, m, _) in l) { Object.Destroy(go); Object.Destroy(m); }
        }

        // A star of cracks (drawn once): jagged lines out from a crushed middle, broken rings round it, white with a faint
        // blue edge, on clear.
        static Texture2D MakeCrackTex()
        {
            const int N = 256;
            var px = new Color32[N * N];
            var rng = new System.Random(7);
            void Dot(float x, float y, float r, byte a)
            {
                for (int yy = (int)(y - r - 1); yy <= (int)(y + r + 1); yy++)
                    for (int xx = (int)(x - r - 1); xx <= (int)(x + r + 1); xx++)
                    {
                        if (xx < 0 || yy < 0 || xx >= N || yy >= N) continue;
                        float d = Mathf.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y));
                        if (d > r + 1) continue;
                        byte aa = (byte)(a * Mathf.Clamp01(r + 1 - d));
                        int j = yy * N + xx;
                        if (aa > px[j].a) px[j] = new Color32(255, 255, 255, aa);
                    }
            }
            void Line(Vector2 a, Vector2 b, float w, byte alpha)
            {
                int steps = Mathf.CeilToInt((b - a).magnitude);
                for (int s = 0; s <= steps; s++) { var p = Vector2.Lerp(a, b, s / (float)Mathf.Max(1, steps)); Dot(p.x, p.y, w, alpha); }
            }
            var c = new Vector2(N / 2f, N / 2f);
            int arms = 11;
            var ends = new List<Vector2>[arms];
            for (int k = 0; k < arms; k++)
            {
                float ang = k * Mathf.PI * 2 / arms + (float)rng.NextDouble() * 0.35f;
                var p = c;
                ends[k] = new List<Vector2> { p };
                float len = N * (0.32f + (float)rng.NextDouble() * 0.16f);
                int segs = 6;
                for (int s = 1; s <= segs; s++)
                {
                    float a2 = ang + ((float)rng.NextDouble() - 0.5f) * 0.5f;
                    var q = c + new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * len * s / segs;
                    Line(p, q, Mathf.Lerp(2.2f, 0.7f, s / (float)segs), (byte)Mathf.Lerp(255, 170, s / (float)segs));
                    p = q;
                    ends[k].Add(q);
                    if (s == 3 && rng.NextDouble() < 0.6) // (a fork)
                    {
                        float fa = a2 + (rng.NextDouble() < 0.5 ? 0.6f : -0.6f);
                        Line(q, q + new Vector2(Mathf.Cos(fa), Mathf.Sin(fa)) * len * 0.3f, 0.8f, 170);
                    }
                }
            }
            foreach (int ring in new[] { 2, 4 }) // (broken rings joining neighbouring arms)
                for (int k = 0; k < arms; k++)
                    if (rng.NextDouble() < 0.75) Line(ends[k][ring], ends[(k + 1) % arms][ring], 0.9f, 200);
            for (int k = 0; k < 30; k++) // (the crushed middle)
            {
                float a3 = (float)rng.NextDouble() * Mathf.PI * 2, r3 = (float)rng.NextDouble() * 14;
                Line(c, c + new Vector2(Mathf.Cos(a3), Mathf.Sin(a3)) * r3, 1.4f, 255);
            }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }

    // A crack's own size (before it grows with its pane's later hits).
    public class CrackSize : MonoBehaviour { public float size, grow = 1; }
}
