// A living stage's little moving things (LivingStage): leaves, sand grains, dust, mist, spray, splash rings, birds,
// clouds, and anime wind lines, all quads and strips in one mesh with one material (StageSprite.shader on a small
// atlas drawn here), stepped and rebuilt every frame facing the camera. Presentation only.
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class SpriteBatch
    {
        // Atlas cells (4 x 4): 0 soft dot, 1 / 2 leaves, 3 sand grains, 4 drop, 5 / 6 bird (wings up / down), 7 ring, 8 cloud
        public struct P
        {
            public Vector3 pos, vel;   // units, units a second
            public float size, grow;   // half size at birth; how much more by the end (1: twice as big)
            public float life, age;    // seconds
            public int cell;
            public Color col;
            public float spin, rot;    // radians a second; current
            public float flutter;      // a leaf turning over: how fast its width swings (0: flat on)
            public float wobble;       // a leaf's side to side drift (units a second)
            public float windK;        // how much the wind carries it (0..1)
            public float drag;         // how fast it settles into the wind's speed (per second)
            public float gravity;      // units a second squared (negative: down)
            public float flap;         // a bird's wingbeats a second
            public bool flat, mirror;  // lying flat (a ring on the water) / flipped (a bird flying left)
            public float stretch;      // wider than tall (a cloud)
            public float fade;         // share of its life it fades in and out over (0: 0.15)
            public float killBelow;    // gone when it drops below this height (0: never)
            internal float seed;
        }

        // An anime wind line: a thin curve that draws itself across and trails away.
        public struct Line
        {
            public Vector3 start;
            public float length, amp, waves, phase, width, life, curl, alpha;
            internal float age;
        }

        const int MaxQuads = 2400, Segs = 28;
        readonly List<P> ps = new List<P>();
        readonly List<Line> lines = new List<Line>();
        readonly Mesh mesh;
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> cols = new List<Color>();
        readonly List<int> tris = new List<int>();
        static Texture2D atlas;
        public readonly Material mat;

        public SpriteBatch(Transform parent, int queue)
        {
            mat = new Material(Shader.Find("BrawlCircuit/StageSprite") ?? Shader.Find("Sprites/Default")) { mainTexture = Atlas };
            mat.renderQueue = queue;
            mesh = new Mesh { name = "stage sprites" };
            mesh.MarkDynamic();
            var go = new GameObject("Stage sprites");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public int Count => ps.Count;

        public void Add(P p)
        {
            if (ps.Count >= MaxQuads) return;
            p.age = 0;
            p.seed = Random.value * 100;
            if (p.drag <= 0 && p.windK > 0) p.drag = 1;
            ps.Add(p);
        }

        public void AddLine(Line l)
        {
            l.age = 0;
            lines.Add(l);
        }

        public void Step(float dt, Vector3 wind)
        {
            for (int i = ps.Count - 1; i >= 0; i--)
            {
                var p = ps[i];
                p.age += dt;
                if (p.age >= p.life || (p.killBelow != 0 && p.pos.y < p.killBelow)) { ps.RemoveAt(i); continue; }
                if (p.windK > 0) p.vel += (wind * p.windK - new Vector3(p.vel.x, 0, p.vel.z)) * Mathf.Min(1, p.drag * dt);
                else if (p.drag > 0) p.vel *= Mathf.Max(0, 1 - p.drag * dt);
                p.vel.y += p.gravity * dt;
                p.pos += p.vel * dt;
                if (p.wobble > 0) p.pos.x += Mathf.Sin(p.age * 2.3f + p.seed) * p.wobble * dt;
                p.rot += p.spin * dt;
                ps[i] = p;
            }
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i];
                l.age += dt;
                if (l.age >= l.life) lines.RemoveAt(i);
                else lines[i] = l;
            }
        }

        public void Build(Camera cam)
        {
            verts.Clear(); uvs.Clear(); cols.Clear(); tris.Clear();
            var right = cam.transform.right;
            var up = cam.transform.up;
            var fwd = cam.transform.forward;
            foreach (var p in ps)
            {
                float k = p.age / p.life, fade = p.fade > 0 ? p.fade : 0.15f;
                float a = Mathf.Clamp01(Mathf.Min(k / fade, (1 - k) / fade));
                var c = p.col;
                c.a *= a;
                float s = p.size * (1 + p.grow * k);
                int cell = p.cell;
                if (p.flap > 0) cell = Mathf.Sin(p.age * p.flap * Mathf.PI * 2 + p.seed) > 0 ? 5 : 6;
                Vector3 rx, ry;
                if (p.flat) { rx = Vector3.right; ry = Vector3.forward; }
                else
                {
                    float cs = Mathf.Cos(p.rot), sn = Mathf.Sin(p.rot);
                    rx = right * cs + up * sn;
                    ry = -right * sn + up * cs;
                }
                float w = s * (p.stretch > 0 ? p.stretch : 1);
                if (p.flutter > 0) w *= 0.25f + 0.75f * Mathf.Abs(Mathf.Cos(p.age * p.flutter + p.seed));
                if (p.mirror) w = -w;
                Quad(p.pos, rx * w, ry * s, cell, c);
            }
            foreach (var l in lines) Strip(l, fwd);
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); // (always drawn: they're all over the stage)
        }

        static Vector2 CellUV(int cell, float u, float v) => new Vector2(((cell % 4) + u) / 4f, (3 - cell / 4 + v) / 4f);

        void Quad(Vector3 c, Vector3 rx, Vector3 ry, int cell, Color col)
        {
            int b = verts.Count;
            verts.Add(c - rx - ry); verts.Add(c + rx - ry); verts.Add(c + rx + ry); verts.Add(c - rx + ry);
            uvs.Add(CellUV(cell, 0.02f, 0.02f)); uvs.Add(CellUV(cell, 0.98f, 0.02f)); uvs.Add(CellUV(cell, 0.98f, 0.98f)); uvs.Add(CellUV(cell, 0.02f, 0.98f));
            for (int i = 0; i < 4; i++) cols.Add(col);
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 1); tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
        }

        // A wind line: its head runs along the curve over the first 60% of its life, its tail follows; tapered at both
        // ends, the soft dot's middle row across its width (soft edges).
        void Strip(Line l, Vector3 fwd)
        {
            float k = l.age / l.life;
            float head = Mathf.Clamp01(k / 0.6f), tail = Mathf.Clamp01((k - 0.3f) / 0.7f);
            head = 1 - (1 - head) * (1 - head);
            tail = tail * tail;
            if (head - tail < 0.01f) return;
            Vector3 At(float s)
            {
                var p = l.start + new Vector3(s * l.length, Mathf.Sin(s * l.waves * Mathf.PI * 2 + l.phase) * l.amp, 0);
                if (l.curl > 0 && s > 0.8f) // the tip curls round
                {
                    float a = (s - 0.8f) / 0.2f * Mathf.PI * 1.4f;
                    var tip = l.start + new Vector3(0.8f * l.length, Mathf.Sin(0.8f * l.waves * Mathf.PI * 2 + l.phase) * l.amp, 0);
                    p = tip + new Vector3(Mathf.Sin(a) * l.curl, (1 - Mathf.Cos(a)) * l.curl, 0);
                }
                return p;
            }
            int b = verts.Count;
            for (int i = 0; i <= Segs; i++)
            {
                float s = Mathf.Lerp(tail, head, i / (float)Segs);
                var p = At(s);
                var d = At(Mathf.Min(1, s + 0.01f)) - At(Mathf.Max(0, s - 0.01f));
                var side = Vector3.Cross(d, fwd).normalized;
                float taper = Mathf.Sin(i / (float)Segs * Mathf.PI);
                float w = l.width * (0.25f + 0.75f * taper);
                verts.Add(p - side * w); verts.Add(p + side * w);
                uvs.Add(CellUV(0, 0.5f, 0.02f)); uvs.Add(CellUV(0, 0.5f, 0.98f));
                var c = new Color(1, 1, 1, l.alpha * taper * Mathf.Clamp01((1 - k) * 4));
                cols.Add(c); cols.Add(c);
                if (i > 0)
                {
                    int q = b + (i - 1) * 2;
                    tris.Add(q); tris.Add(q + 2); tris.Add(q + 1); tris.Add(q + 1); tris.Add(q + 2); tris.Add(q + 3);
                }
            }
        }

        public void Destroy()
        {
            Object.Destroy(mesh);
            Object.Destroy(mat);
        }

        // The atlas, drawn once: white shapes (the vertex colour tints them).
        static Texture2D Atlas => atlas != null ? atlas : (atlas = MakeAtlas());

        static Texture2D MakeAtlas()
        {
            const int C = 64, N = 4 * C;
            var px = new Color[N * N];
            void Cell(int cell, System.Func<float, float, Color> f)
            {
                int cx = cell % 4, cy = 3 - cell / 4;
                for (int y = 0; y < C; y++)
                    for (int x = 0; x < C; x++)
                        px[(cy * C + y) * N + cx * C + x] = f((x + 0.5f) / C * 2 - 1, (y + 0.5f) / C * 2 - 1);
            }
            Color A(float a, float v = 1) => new Color(v, v, v, Mathf.Clamp01(a));
            Cell(0, (x, y) => A(Mathf.Pow(Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y)), 1.6f)));
            // leaves: pointed ovals with a darker midrib
            Cell(1, (x, y) =>
            {
                float w = 0.42f * (1 - y * y) * (1 - 0.25f * y);
                float edge = w - Mathf.Abs(x);
                return A(edge * 24, Mathf.Abs(x) < 0.03f ? 0.7f : 0.95f - 0.15f * Mathf.Abs(x) / Mathf.Max(w, 0.01f));
            });
            Cell(2, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x / 0.32f + y * y / 0.8f);
                float stem = (Mathf.Abs(x) < 0.04f && y < -0.75f) ? 1 : 0;
                return A(Mathf.Max((1 - d) * 18, stem), Mathf.Abs(x + y * 0.1f) < 0.03f ? 0.72f : 0.92f);
            });
            Cell(3, (x, y) =>
            {
                float a = 0;
                for (int i = 0; i < 7; i++)
                {
                    float gx = Mathf.Sin(i * 2.4f) * 0.6f, gy = Mathf.Cos(i * 3.7f) * 0.6f;
                    a = Mathf.Max(a, 1 - Mathf.Sqrt((x - gx) * (x - gx) + (y - gy) * (y - gy)) / 0.16f);
                }
                return A(a * 3);
            });
            Cell(4, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                return A((1 - d) * 5, d < 0.35f ? 1 : 0.85f);
            });
            // a bird: a flat V, wings up (5) and down (6)
            for (int k = 0; k < 2; k++)
            {
                float lift = k == 0 ? 0.55f : -0.35f;
                Cell(5 + k, (x, y) =>
                {
                    float wing = lift * Mathf.Abs(x) - 0.25f * x * x * Mathf.Sign(lift);
                    float body = Mathf.Abs(x) < 0.12f ? Mathf.Clamp01(1 - Mathf.Abs(y + 0.05f) / 0.14f) : 0;
                    float a = Mathf.Abs(x) < 0.95f ? Mathf.Clamp01(1 - Mathf.Abs(y - wing) / (0.1f * (1 - Mathf.Abs(x)) + 0.02f)) : 0;
                    return A(Mathf.Max(a, body) * 1.6f);
                });
            }
            Cell(7, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                return A(Mathf.Clamp01(1 - Mathf.Abs(d - 0.82f) / 0.1f));
            });
            // a soft lumpy cloud
            Cell(8, (x, y) =>
            {
                float a = 0;
                float[,] blobs = { { -0.45f, -0.1f, 0.42f }, { 0.05f, 0.1f, 0.55f }, { 0.5f, -0.12f, 0.4f }, { -0.15f, -0.25f, 0.45f }, { 0.3f, 0.25f, 0.35f } };
                for (int i = 0; i < 5; i++)
                {
                    float dx = x - blobs[i, 0], dy = y - blobs[i, 1];
                    a = Mathf.Max(a, 1 - Mathf.Sqrt(dx * dx + dy * dy) / blobs[i, 2]);
                }
                return A(Mathf.SmoothStep(0, 1, a * 1.8f), 0.97f + 0.03f * y);
            });
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }
    }
}
