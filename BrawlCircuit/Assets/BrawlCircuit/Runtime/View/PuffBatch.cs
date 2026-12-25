// Toon smoke (Smash Ultimate style): every puff of smoke, dust, launch trail and explosion cloud is one camera-facing
// quad in a single shared mesh, so all of them together are one draw call (each used to be a sphere with its own
// GameObject and material). The ToonSmoke shader makes each quad a cartoon cloud of round billows that shrink and tear
// into wisps as it ages, so a puff breaks up instead of fading out. Presentation only: EffectsView adds
// the puffs and steps them.
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class PuffBatch
    {
        public struct Puff
        {
            public Vector3 pos, vel;    // vel: units a frame
            public float size, grow;    // radius at birth; how much it grows on top of that by the end (1: twice as big)
            public float life;          // frames
            public float drag;          // share of its speed it keeps each frame (1: none lost)
            public float rise;          // units a frame it floats up (smoke drifts upward)
            public float erodeFrom;     // when (0..1 of its life) it starts breaking up
            public Color lit0, lit1;    // its lit side at birth, and once it has cooled
            public Color shade0, shade1; // its shadow side, the same way
            public float cool;          // when (0..1 of its life) it has cooled to lit1 / shade1 (an explosion's fire going grey)
            public float spin;          // radians a frame
            public float opacity;       // the faint batch only (0: 1): how see-through it is, fading out over its life
            internal float age, seed, rot;
        }

        const int Max = 1024; // puffs on screen at once; more are dropped

        readonly GameObject go;
        readonly Mesh mesh;
        readonly Material mat;
        readonly List<Puff> puffs = new List<Puff>();
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector4> corners = new List<Vector4>(), data = new List<Vector4>(), shades = new List<Vector4>();
        readonly List<Color> cols = new List<Color>();
        readonly List<int> tris = new List<int>();
        static readonly Vector2[] Quad = { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
        readonly bool faint;
        static Shader shader;

        // faint: see-through puffs that fade out (drawn after the solid ones, unsorted: keep them faint)
        public PuffBatch(Transform parent, bool faint = false)
        {
            if (shader == null) shader = Shader.Find("BrawlCircuit/ToonSmoke") ?? Shader.Find("Sprites/Default");
            this.faint = faint;
            mat = new Material(shader);
            if (faint) mat.renderQueue = 3000;
            mesh = new Mesh { name = "toon smoke" };
            mesh.MarkDynamic();
            go = new GameObject("Toon smoke");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public void Add(Puff p)
        {
            if (puffs.Count >= Max) return;
            p.age = 0;
            p.seed = Random.value;
            p.rot = Random.value * Mathf.PI * 2;
            if (p.cool <= 0) p.cool = 1;
            if (p.drag <= 0) p.drag = 1;
            if (p.opacity <= 0 || !faint) p.opacity = 1;
            puffs.Add(p);
        }

        public void Update(float dtFrames)
        {
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                p.age += dtFrames;
                if (p.age >= p.life)
                {
                    puffs[i] = puffs[puffs.Count - 1]; // (Rebuild puts them in order)
                    puffs.RemoveAt(puffs.Count - 1);
                    continue;
                }
                p.pos += (p.vel + new Vector3(0, p.rise, 0)) * dtFrames;
                p.vel *= Mathf.Pow(p.drag, dtFrames);
                p.rot += p.spin * dtFrames;
                puffs[i] = p;
            }
            Rebuild();
        }

        static readonly System.Comparison<Puff> FarFirst = (a, b) => b.pos.z != a.pos.z ? b.pos.z.CompareTo(a.pos.z) : a.seed.CompareTo(b.seed);

        void Rebuild()
        {
            verts.Clear();
            corners.Clear();
            data.Clear();
            cols.Clear();
            shades.Clear();
            mesh.Clear();
            if (puffs.Count == 0) return;
            if (!faint) puffs.Sort(FarFirst); // (soft edges: the nearer ones over the further)
            for (int i = 0; i < puffs.Count; i++)
            {
                var p = puffs[i];
                float t = p.age / p.life;
                // pops out fast, then keeps swelling slowly
                float ease = 1 - (1 - t) * (1 - t);
                float radius = p.size * (0.55f + 0.45f * Mathf.Min(1, t * 6)) * (1 + p.grow * ease);
                float erode = t <= p.erodeFrom ? 0 : Mathf.SmoothStep(0, 1, (t - p.erodeFrom) / (1 - p.erodeFrom));
                float k = Mathf.Min(1, t / p.cool);
                var lit = Color.Lerp(p.lit0, p.lit1, k);
                lit.a = faint ? p.opacity * (1 - t) : 1;
                var shade = Color.Lerp(p.shade0, p.shade1, k);
                for (int c = 0; c < 4; c++)
                {
                    verts.Add(p.pos);
                    corners.Add(new Vector4(Quad[c].x, Quad[c].y, radius, p.rot));
                    data.Add(new Vector4(erode, p.seed, 0, 0));
                    cols.Add(lit);
                    shades.Add(shade);
                }
            }
            for (int q = tris.Count / 6; q < puffs.Count; q++) // (the index list only ever grows: a quad's indices never change)
            {
                int v = q * 4;
                tris.Add(v); tris.Add(v + 1); tris.Add(v + 2);
                tris.Add(v); tris.Add(v + 2); tris.Add(v + 3);
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, data);
            mesh.SetUVs(2, shades);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0, puffs.Count * 6, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000); // (the shader moves the corners out: never cull it)
        }

        public void Clear()
        {
            puffs.Clear();
            mesh.Clear();
        }
    }
}
