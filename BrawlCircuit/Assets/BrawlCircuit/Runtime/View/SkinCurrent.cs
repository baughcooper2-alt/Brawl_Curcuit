// The electricity running over a fighter whose Surge Meter is full (FighterView.Surge.cs keeps it going): thin threads of many
// lengths and widths that run along their skin, up and down the limbs and body, in the colours they pulse, and throw a few small
// sparks where they end. Points are picked evenly over the model's surface once and followed as it moves, each joined to the
// ones near it; a thread is a walk from point to point, so it stays on the body in any pose. Presentation only.
using System.Collections.Generic;
using BrawlCircuit.Render;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class SkinCurrent : MonoBehaviour
    {
        // (all lengths are parts of the fighter's height)
        const float Spacing = 0.055f;            // between the points on the skin
        const float Reach = 0.15f, Torn = 0.20f; // how far apart joined points can be, and how far a pose can pull them before the thread breaks
        const float Width = 0.040f;              // a thread's half width, glow and all (the line itself is a fifth of it)
        const float Shown = 0.35f;               // how much of its path a thread covers as it runs
        const int Samples = 4000, MaxNear = 9, MaxSparks = 40, Kinks = 3;

        struct SkinPoint { public Renderer on; public Transform a, b; public Matrix4x4 bindA, bindB; public Vector3 at, normal; public float weightA; public int[] near; }
        struct Spark { public Vector3 at, v; public float age, life, size, hue; }
        class Thread { public readonly List<int> path = new List<int>(); public float born, life, width, hue; public int seed; }

        Transform model;
        float height, time, last;
        bool wanted, looked; // (looked: for this model's skin, once, if it wasn't made ready)
        Mesh mesh;
        Material mat;
        MeshRenderer rend;
        float owedThreads, owedSparks;
        readonly List<SkinPoint> points = new List<SkinPoint>();
        readonly List<Thread> threads = new List<Thread>();
        readonly List<Spark> sparks = new List<Spark>();
        readonly List<Vector3> line = new List<Vector3>(), verts = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> tris = new List<int>();

        // Made under a fighter's root, for the model they wear.
        public static SkinCurrent Make(Transform root)
        {
            var go = new GameObject("Skin current");
            go.transform.SetParent(root, false);
            var s = go.AddComponent<SkinCurrent>();
            s.mesh = new Mesh();
            s.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = s.mesh;
            s.rend = go.AddComponent<MeshRenderer>();
            s.rend.sharedMaterial = s.mat = new Material(Shader.Find("BrawlCircuit/SkinBolt"));
            s.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.rend.receiveShadows = false;
            s.rend.enabled = false;
            return s;
        }

        // The model's skin looked over before it's needed: it takes some hundredths of a second, so while a match loads.
        public void Ready(Transform on, float bodyHeight)
        {
            Wear(on);
            height = bodyHeight;
            FindPoints();
        }

        void Wear(Transform on)
        {
            if (model == on) return;
            model = on;
            looked = false;
            points.Clear();
            threads.Clear();
            sparks.Clear();
        }

        // On, on this model, with the clock the colours pulse on (each frame it moves on). Off puts it out.
        public void Keep(Transform on, float bodyHeight, float now)
        {
            Wear(on);
            height = bodyHeight;
            time = now;
            wanted = true;
        }

        public void Off() => wanted = false;

        void OnDestroy()
        {
            Destroy(mesh);
            Destroy(mat);
        }

        // After the frame's poses are done.
        void LateUpdate()
        {
            float dt = Mathf.Clamp(time - last, 0, 0.05f);
            last = time;
            bool on = wanted && model != null;
            if (on && points.Count == 0 && !looked) { looked = true; FindPoints(); }
            rend.enabled = on && points.Count > 0;
            if (!rend.enabled)
            {
                threads.Clear();
                sparks.Clear();
                return;
            }
            // drawn in the stage's space, not the fighter's: a spark let go of is left behind
            var stage = transform.parent.parent;
            transform.SetPositionAndRotation(stage != null ? stage.position : Vector3.zero, stage != null ? stage.rotation : Quaternion.identity);
            verts.Clear();
            uvs.Clear();
            colors.Clear();
            tris.Clear();
            bool low = Gfx.Current.particles == GameLoop.PerformanceLow, calm = PostFx.reducedMotion;
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * FighterView.SurgeBeat);
            for (int i = threads.Count - 1; i >= 0; i--)
            {
                var th = threads[i];
                if (time - th.born <= th.life && time >= th.born) continue;
                threads.RemoveAt(i);
                if (!low && Random.value < 0.9f && Where(points[th.path[th.path.Count - 1]], out var end, out var n))
                    for (int k = 0; k < 3; k++) Throw(end + n * height * 0.02f, n, th.hue);
            }
            owedThreads += dt * (13 + 11 * pulse) * (low || calm ? 0.5f : 1);
            for (; owedThreads > 1; owedThreads--) Begin();
            if (!low) owedSparks += dt * 2;
            for (; owedSparks > 1; owedSparks--)
                if (Where(points[Pick()], out var at, out var n)) Throw(at + n * height * 0.015f, n, Random.Range(-0.1f, 0.14f));
            int flicker = calm ? 0 : Mathf.FloorToInt(time * 22); // (its kinks jump this often)
            foreach (var th in threads) Draw(th, pulse, flicker);
            for (int i = sparks.Count - 1; i >= 0; i--) DrawSpark(i, dt);
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
        }

        // ---- the skin ------------------------------------------------------------------------------------------------------

        // Points evenly over the model's surface, and which are near which.
        void FindPoints()
        {
            var dice = new System.Random(5);
            var taken = new HashSet<Vector3Int>();
            var at = new List<Vector3>();
            float cell = height * Spacing;
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                var m = smr.sharedMesh;
                if (!smr.enabled || m == null || !m.isReadable) continue;
                var v = m.vertices;
                var n = m.normals;
                var w = m.boneWeights;
                var binds = m.bindposes;
                var bones = smr.bones;
                if (v.Length == 0 || w.Length != v.Length || n.Length != v.Length) continue;
                var now = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++) if (bones[i] != null) now[i] = bones[i].localToWorldMatrix * binds[i];
                for (int i = 0; i < Samples; i++)
                {
                    int k = dice.Next(v.Length), a = w[k].boneIndex0, b = w[k].boneIndex1;
                    float sum = w[k].weight0 + w[k].weight1;
                    if (sum < 0.01f || bones[a] == null || bones[b] == null) continue;
                    float wa = w[k].weight0 / sum;
                    var p = now[a].MultiplyPoint3x4(v[k]) * wa + now[b].MultiplyPoint3x4(v[k]) * (1 - wa);
                    if (!taken.Add(Vector3Int.FloorToInt(p / cell))) continue;
                    points.Add(new SkinPoint { on = smr, a = bones[a], b = bones[b], bindA = binds[a], bindB = binds[b], at = v[k], normal = n[k], weightA = wa });
                    at.Add(p);
                }
            }
            var close = new List<(float d, int i)>();
            float far = height * height * Reach * Reach, least = height * height * 0.0009f;
            for (int i = 0; i < points.Count; i++)
            {
                close.Clear();
                for (int j = 0; j < points.Count; j++)
                {
                    float d = (at[i] - at[j]).sqrMagnitude;
                    if (d < far && d > least) close.Add((d, j));
                }
                close.Sort((x, y) => x.d.CompareTo(y.d));
                var p = points[i];
                p.near = new int[Mathf.Min(MaxNear, close.Count)];
                for (int j = 0; j < p.near.Length; j++) p.near[j] = close[j].i;
                points[i] = p;
            }
        }

        // Where a point of the skin is now, and which way it faces (false: that part isn't showing).
        bool Where(in SkinPoint p, out Vector3 at, out Vector3 normal)
        {
            at = normal = Vector3.zero;
            if (p.on == null || !p.on.enabled || !p.on.gameObject.activeInHierarchy) return false;
            var a = p.a.localToWorldMatrix * p.bindA;
            var world = a.MultiplyPoint3x4(p.at);
            var facing = a.MultiplyVector(p.normal);
            if (p.weightA < 0.98f)
            {
                var b = p.b.localToWorldMatrix * p.bindB;
                world = Vector3.Lerp(b.MultiplyPoint3x4(p.at), world, p.weightA);
                facing = Vector3.Lerp(b.MultiplyVector(p.normal), facing, p.weightA);
            }
            at = transform.InverseTransformPoint(world);
            normal = transform.InverseTransformDirection(facing).normalized;
            return true;
        }

        // A point facing the camera.
        int Pick()
        {
            int best = 0;
            float most = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                int k = Random.Range(0, points.Count);
                if (!Where(points[k], out _, out var n)) continue;
                float score = Mathf.Min(0.35f, -n.z) + Random.value * 0.25f;
                if (score > most) { most = score; best = k; }
            }
            return best;
        }

        // ---- threads -------------------------------------------------------------------------------------------------------

        // A new one: over the skin from neighbour to neighbour, roughly up or down the body.
        void Begin()
        {
            var th = new Thread { born = time, life = Random.Range(0.35f, 0.85f), width = Random.Range(0.6f, 1.35f), seed = Random.Range(0, 99999),
                                  hue = Random.Range(0.03f, 0.15f) * (Random.value < 0.5f ? -1 : 1) };
            var way = new Vector3(Random.Range(-0.7f, 0.7f), Random.value < 0.5f ? 1 : -1, 0).normalized;
            int k = Pick(), steps = Random.Range(7, 16);
            if (!Where(points[k], out var here, out _)) return;
            th.path.Add(k);
            while (th.path.Count <= steps)
            {
                int best = -1;
                float most = float.MinValue;
                Vector3 next = here;
                foreach (int j in points[k].near)
                {
                    if (th.path.Contains(j) || !Where(points[j], out var at, out var n) || (at - here).sqrMagnitude > height * height * 0.029f) continue;
                    float score = Vector3.Dot((at - here).normalized, way) + Random.value * 0.7f - (n.z > 0.1f ? 0.8f : 0); // (not round the back)
                    if (score > most) { most = score; best = j; next = at; }
                }
                if (best < 0) break;
                th.path.Add(k = best);
                here = next;
            }
            if (th.path.Count > 1) threads.Add(th);
        }

        // The length of it that shows now, running along its path.
        void Draw(Thread th, float pulse, int flicker)
        {
            float age = (time - th.born) / th.life, head = age * (1 + Shown);
            int seed = th.seed + flicker, last = (th.path.Count - 1) * Kinks;
            int from = Mathf.Max(0, Mathf.FloorToInt((head - Shown) * last)), to = Mathf.Min(last, Mathf.CeilToInt(head * last));
            if (to <= from) return;
            line.Clear();
            Vector3 was = Vector3.zero;
            for (int i = from / Kinks; i <= (to + Kinks - 1) / Kinks; i++)
            {
                if (!Where(points[th.path[i]], out var at, out var n)) return;
                at += n * height * 0.016f + Vector3.back * height * 0.085f; // (just off the skin, clear of the body's bulges)
                if (i > from / Kinks)
                {
                    float far = (at - was).magnitude;
                    if (far > height * Torn) return; // (the pose has pulled the two apart)
                    var side = Vector3.Cross((at - was).normalized, Vector3.forward);
                    for (int k = 1; k < Kinks; k++)
                    {
                        int id = (i - 1) * Kinks + k;
                        if (id >= from && id <= to) line.Add(Vector3.Lerp(was, at, k / (float)Kinks) + (side * Dice(seed, id) * 0.13f + (n + Vector3.back * 0.4f) * 0.06f) * far);
                    }
                }
                if (i * Kinks >= from && i * Kinks <= to) line.Add(at);
                was = at;
            }
            var c = Hue(th.hue, Mathf.Clamp01((1 + Shown - head) * 4));
            float w = height * Width * th.width * (0.80f + 0.35f * pulse);
            Ribbon(w, c, 0.05f, 0.8f, 0.1f);
            if (Dice(th.seed, -1) < 0) return; // (half of them spit at the tip)
            var tip = line[line.Count - 1];
            line.Clear();
            line.Add(tip);
            line.Add(tip + new Vector3(Dice(seed, -2), Dice(seed, -3), 0) * height * 0.035f);
            Ribbon(w * 0.6f, c, 1, 0.1f, 1);
        }

        // ---- sparks --------------------------------------------------------------------------------------------------------

        void Throw(Vector3 at, Vector3 way, float hue)
        {
            if (sparks.Count >= MaxSparks) return;
            var v = (way * Random.Range(0.4f, 1.1f) + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.2f, 1f), 0) * 0.6f) * height;
            v.z = -Mathf.Abs(v.z) * 0.3f; // (toward us, never into the body)
            sparks.Add(new Spark { at = at, v = v, life = Random.Range(0.18f, 0.55f), size = Random.Range(0.45f, 1.25f), hue = hue });
        }

        void DrawSpark(int i, float dt)
        {
            var s = sparks[i];
            s.age += dt;
            if (s.age >= s.life) { sparks.RemoveAt(i); return; }
            s.v = s.v * Mathf.Exp(-2.2f * dt) + Vector3.down * height * 1.9f * dt;
            s.at += s.v * dt;
            sparks[i] = s;
            float left = 1 - s.age / s.life;
            var tail = s.at - s.v * 0.035f - s.v.normalized * height * 0.006f;
            tail.z = s.at.z;
            line.Clear();
            line.Add(tail);
            line.Add(Vector3.Lerp(tail, s.at, 0.6f));
            line.Add(s.at);
            Ribbon(height * 0.032f * s.size * (0.4f + 0.6f * left), Hue(s.hue, Mathf.Min(1, left * 1.8f)), 0.1f, 0.7f, 1);
        }

        // ---- drawing -------------------------------------------------------------------------------------------------------

        // `off` round the colour wheel from the colour they're glowing.
        Color Hue(float off, float strength)
        {
            var c = FighterView.SurgeColor(time, off, 0.78f);
            c.a = strength;
            return c;
        }

        // -1..1, the same for the same numbers.
        static float Dice(int seed, int i)
        {
            uint n = unchecked((uint)(seed * 374761393 + i * 668265263));
            n = unchecked((n ^ (n >> 13)) * 1274126177u);
            n ^= n >> 16;
            return (n & 0xffff) / 32768f - 1;
        }

        // `line` as a ribbon facing the camera, narrowed to `tail` of its width at its start and `tip` at its end, its start `faint`.
        void Ribbon(float w, Color c, float tail, float tip, float faint)
        {
            int n = line.Count, first = verts.Count;
            if (n < 2) return;
            for (int i = 0; i < n; i++)
            {
                Vector2 along = line[Mathf.Min(n - 1, i + 1)] - line[Mathf.Max(0, i - 1)];
                along = along.sqrMagnitude < 1e-9f ? Vector2.up : along.normalized;
                float u = i / (n - 1f), k = w * Mathf.Lerp(tail, 1, Mathf.Clamp01(u * 3)) * Mathf.Lerp(tip, 1, Mathf.Clamp01((1 - u) * 2));
                var side = new Vector3(-along.y, along.x, 0) * k;
                var cc = c;
                cc.a *= Mathf.Lerp(faint, 1, u * 1.5f);
                verts.Add(line[i] - side); verts.Add(line[i]); verts.Add(line[i] + side);
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.zero);
                colors.Add(cc); colors.Add(cc); colors.Add(cc);
                if (i == n - 1) break;
                int q = first + i * 3;
                tris.Add(q); tris.Add(q + 3); tris.Add(q + 4); tris.Add(q); tris.Add(q + 4); tris.Add(q + 1);
                tris.Add(q + 1); tris.Add(q + 4); tris.Add(q + 5); tris.Add(q + 1); tris.Add(q + 5); tris.Add(q + 2);
            }
        }
    }
}
