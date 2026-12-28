// An attack's swing trail (Smash style): the band a weapon or a limb sweeps through an attack's active frames, drawn as a
// bright ribbon that tapers and fades behind it, so the swing reads at a glance. Two shapes:
//   * a sweep (weapons): between the blade's grip end and its tip, so a slash leaves a curved crescent: faint at the grip,
//     bright at the edge, thinning toward the tip as it ages; a big jump between two frames is filled in round the arc;
//   * a streak (fists, feet): a ribbon `width` wide centred on the path the fist / foot takes, narrowing to a line behind it.
// Either way it starts narrow, its newest stretch is the brightest (whitened), and it's gone within `life` frames. Alpha-
// blended (solid on any stage) unless it's made additive (a glowing inner arc). Flash
// pops a tiny star (the furthest point of a jab). Presentation only: FighterView feeds it the points each frame.
// A trail can take one of Smash Ultimate's looks (`style`, drawn by the Trail shader): standard (a solid band, white along
// the edge: Lucina), edge (a hard bright rim: Marth's strong tip), heavy (ragged hot streaks: Ike), blunt (rough streaks: a
// strike more than a cut), twotone (the edge and grip in a second colour: Pit), electric (jagged crackling lines: Shulk),
// wind (broken wisps in two colours: Bayonetta), flame (a burning tail: Pyra) and beam (a light that doesn't fade: Travis).
// And clean, which every swing takes now (EffectsView.Anime.cs): flat white with hard edges, a solid leading band and a tail cut
// into speed lines, its path rounded off between frames; the rim colour tints its outside once the swing has hit.
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class SwingTrail
    {
        struct Sample { public Vector3 a, b; public float age, ramp, s, seed; public bool start; } // start: a new swing (not joined to the last); s: how far along it

        readonly GameObject go;
        readonly Mesh mesh;
        readonly Material mat;
        readonly List<Sample> pts = new List<Sample>();
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color> cols = new List<Color>();
        readonly List<Vector4> uvs = new List<Vector4>();
        readonly List<int> tris = new List<int>();
        public float life = 9;          // frames a stretch of the trail lasts
        public Color color = Color.white;
        public float hot = 0.6f;        // how far the newest stretch is whitened
        public float slim;              // the clean streak is never wider than this share of how far its stroke goes (0: as wide as it's told)
        public bool streak;             // a fist / foot's streak (centred on its path) rather than a blade's sweep
        public Color rim = Color.white; // a style's second colour (a two-tone edge, a heavy blade's hot inside, a flame's tips)
        int style;                      // Styles index (0: plain)
        bool emitting;
        float pathS, seed;              // how far along this swing the newest sample is; this swing's random number
        int run;                        // samples since this swing started (it widens over the first few)
        Vector3 lastTip;

        // the tip flash
        readonly GameObject star;
        readonly Material starMat;
        float starAge = 99, starLife = 5, starSize;
        Color starColor;

        static Shader shader;

        // The looks a trail can take (hitfx.json / an effect preset's "trailStyle"), in the Trail shader's order.
        public static readonly string[] Styles = { "plain", "standard", "edge", "heavy", "blunt", "twotone", "electric", "wind", "flame", "beam", "clean" };
        public static int StyleIndex(string name) => name == null ? -1 : System.Array.IndexOf(Styles, name);

        // This trail's look (a Styles name; unknown or null: plain). It applies to the whole trail, the part still fading too.
        public string Style
        {
            get => Styles[style];
            set
            {
                int i = Mathf.Max(0, StyleIndex(value));
                if (i == style) return;
                style = i;
                mat.SetFloat("_Style", i);
            }
        }

        // additive: glows over what's behind it (a white inner arc); else alpha-blended, so it reads solid on any stage.
        public SwingTrail(Transform parent, bool additive = false)
        {
            if (shader == null) shader = Shader.Find("BrawlCircuit/Trail") ?? Shader.Find("Sprites/Default");
            mat = new Material(shader);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mesh = new Mesh { name = "swing trail" };
            mesh.MarkDynamic();
            go = new GameObject("Swing trail");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            starMat = Mats.Unlit(Color.white, true);
            star = new GameObject("Trail tip");
            star.transform.SetParent(go.transform, false);
            star.AddComponent<MeshFilter>().sharedMesh = EffectsView.StarMesh();
            star.AddComponent<MeshRenderer>().sharedMaterial = starMat;
            star.SetActive(false);
        }

        // A sweep: a, the blade's grip end, b, its tip (world space); emit: it's swinging now.
        public void Step(bool emit, Vector3 a, Vector3 b, float dtFrames)
        {
            Age(dtFrames);
            if (emit)
            {
                a = go.transform.InverseTransformPoint(a); // (drawn in the view root's space)
                b = go.transform.InverseTransformPoint(b);
                if (emitting && pts.Count > 0)
                {
                    // a fast slash: fill in round the arc (the tip swung about the hand), so it's still a smooth crescent
                    var last = pts[pts.Count - 1];
                    Vector3 d0 = last.b - last.a, d1 = b - a;
                    float ang = Vector3.Angle(d0, d1);
                    int steps = Mathf.Min(10, Mathf.FloorToInt(ang / 9f));
                    for (int k = 1; k <= steps; k++)
                    {
                        float t = k / (float)(steps + 1);
                        var pa = Vector3.Lerp(last.a, a, t);
                        var dir = Vector3.Slerp(d0.normalized, d1.normalized, t) * Mathf.Lerp(d0.magnitude, d1.magnitude, t);
                        pts.Add(new Sample { a = pa, b = pa + dir, age = (1 - t) * dtFrames, ramp = Ramp(run + t), s = pathS++, seed = seed });
                    }
                }
                else { run = 0; pathS = 0; seed = Random.value; }
                pts.Add(new Sample { a = a, b = b, age = 0, ramp = Ramp(++run), start = run == 1, s = pathS++, seed = seed });
            }
            emitting = emit;
            Rebuild();
        }

        // A streak: the fist / foot's end at `tip` (world space), the ribbon `width` wide across the way it's moving (`from`:
        // the elbow / knee, for which way is across before it has moved).
        public void StepStreak(bool emit, Vector3 tip, Vector3 from, float width, float dtFrames)
        {
            if (!emit)
            {
                Step(false, tip, tip, dtFrames);
                return;
            }
            var move = emitting ? tip - lastTip : tip - from;
            move.z = 0;
            if (move.sqrMagnitude < 1e-6f) move = Vector3.right;
            var across = new Vector3(-move.y, move.x, 0).normalized * width * 0.5f;
            // a fast punch: fill in straight along the path, so the streak stays solid
            if (emitting)
            {
                float jump = (tip - lastTip).magnitude;
                int steps = Mathf.Min(6, Mathf.FloorToInt(jump / Mathf.Max(0.5f, width)));
                Age(dtFrames);
                for (int k = 1; k <= steps; k++)
                {
                    float t = k / (float)(steps + 1);
                    var p = go.transform.InverseTransformPoint(Vector3.Lerp(lastTip, tip, t));
                    pts.Add(new Sample { a = p - across, b = p + across, age = (1 - t) * dtFrames, ramp = Ramp(run + t), s = pathS++, seed = seed });
                }
                dtFrames = 0; // (aged already)
            }
            lastTip = tip;
            Step(true, tip - across, tip + across, dtFrames);
        }

        static float Ramp(float n) => Mathf.Clamp01(n / 2.5f); // the first samples of a swing are narrow

        // A tiny star at `at` (world), popping out and gone in a few frames: the furthest point of a jab, a hit confirmed.
        public void Flash(Vector3 at, float size, Color c, float frames = 5)
        {
            star.transform.localPosition = go.transform.InverseTransformPoint(at) + new Vector3(0, 0, -0.5f);
            star.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 45f));
            starSize = size;
            starColor = c;
            starLife = frames;
            starAge = 0;
            star.SetActive(true);
        }

        void Age(float dtFrames)
        {
            for (int i = pts.Count - 1; i >= 0; i--)
            {
                var p = pts[i];
                p.age += dtFrames;
                if (p.age >= life) pts.RemoveAt(i);
                else pts[i] = p;
            }
            if (starAge < starLife)
            {
                starAge += dtFrames;
                float t = Mathf.Clamp01(starAge / starLife);
                star.transform.localScale = Vector3.one * starSize * (t < 0.25f ? 0.5f + 2 * t : 1 - (t - 0.25f));
                starMat.SetColor("_Color", new Color(starColor.r, starColor.g, starColor.b, 1 - t * t));
                if (starAge >= starLife) star.SetActive(false);
            }
        }

        void Rebuild()
        {
            verts.Clear();
            cols.Clear();
            uvs.Clear();
            tris.Clear();
            mat.SetFloat("_Symmetric", streak ? 1 : 0);
            mat.SetColor("_Rim", rim);
            if (style == Clean) Smooth();
            var line = style == Clean ? smooth : pts;
            float across = slim > 0 && style == Clean ? slim * Reach(line) : float.MaxValue;
            for (int i = 0; i < line.Count; i++)
            {
                var p = line[i];
                float k = Mathf.Clamp01(1 - p.age / life);
                float shape = style == Clean ? Taper(i) * Mathf.Sqrt(k) : 0;
                Vector3 a, b;
                // (a beam doesn't fade: it's solid until its last stretch)
                float alpha = style == Clean ? color.a : (style == 9 ? Mathf.Clamp01(k / 0.3f) : Mathf.Pow(k, 1.4f)) * color.a, inner;
                if (streak)
                {
                    // narrowing to a line behind the fist
                    var mid = (p.a + p.b) * 0.5f;
                    float w = style == Clean ? shape : p.ramp * (0.25f + 0.75f * k);
                    if (across < float.MaxValue) w *= Mathf.Min(1, across / Mathf.Max(0.01f, (p.b - p.a).magnitude));
                    a = Vector3.Lerp(mid, p.a, w);
                    b = Vector3.Lerp(mid, p.b, w);
                    inner = alpha;
                }
                else
                {
                    // the tail thins toward the tip (a crescent) and fades; the grip end is fainter, the edge bright
                    a = Vector3.Lerp(p.a, p.b, style == Clean ? 1 - 0.9f * shape : 1 - (1 - (0.1f + 0.5f * (1 - k))) * p.ramp);
                    b = p.b;
                    inner = style > 0 ? alpha : alpha * 0.4f; // (a style shades across the band itself)
                }
                // the newest stretch is the brightest (whitened)
                var c = Color.Lerp(color, Color.white, Mathf.Clamp01(1 - p.age / 1.5f) * hot);
                verts.Add(a);
                verts.Add(b);
                cols.Add(new Color(c.r, c.g, c.b, inner));
                cols.Add(new Color(c.r, c.g, c.b, alpha));
                uvs.Add(new Vector4(1 - k, 0, p.s, p.seed));
                uvs.Add(new Vector4(1 - k, 1, p.s, p.seed));
                if (i > 0 && !p.start)
                {
                    int v = i * 2;
                    tris.Add(v - 2); tris.Add(v - 1); tris.Add(v);
                    tris.Add(v - 1); tris.Add(v + 1); tris.Add(v);
                }
            }
            mesh.Clear();
            if (line.Count < 2) return;
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        // The samples with the path rounded between them (a curve through every one), so a fast swing is an arc and not a few
        // straight runs.
        const int Clean = 10;
        readonly List<Sample> smooth = new List<Sample>();
        void Smooth()
        {
            smooth.Clear();
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0 && !pts[i].start)
                {
                    var p1 = pts[i - 1]; var p2 = pts[i];
                    var p0 = !p1.start && i > 1 ? pts[i - 2] : p1;
                    var p3 = i + 1 < pts.Count && !pts[i + 1].start ? pts[i + 1] : p2;
                    for (int q = 1; q < 4; q++)
                    {
                        float t = q / 4f;
                        smooth.Add(new Sample
                        {
                            a = Curve(p0.a, p1.a, p2.a, p3.a, t), b = Curve(p0.b, p1.b, p2.b, p3.b, t), age = Mathf.Lerp(p1.age, p2.age, t),
                            ramp = Mathf.Lerp(p1.ramp, p2.ramp, t), s = Mathf.Lerp(p1.s, p2.s, t), seed = p2.seed,
                        });
                    }
                }
                smooth.Add(pts[i]);
            }
            // how far along its stroke each one is, measured on the picture (across it: the view looks down z)
            along.Clear();
            Span = 0;
            for (int i = 0; i < smooth.Count;)
            {
                int j = i;
                float len = 0;
                along.Add(0);
                for (j = i + 1; j < smooth.Count && !smooth[j].start; j++)
                {
                    var d = streak ? (smooth[j].a + smooth[j].b - smooth[j - 1].a - smooth[j - 1].b) * 0.5f : smooth[j].b - smooth[j - 1].b;
                    len += new Vector2(d.x, d.y).magnitude;
                    along.Add(len);
                }
                for (int q = i; q < j; q++) along[q] = len > 1e-3f ? along[q] / len : 0;
                Span = len;
                i = j;
            }
        }
        readonly List<float> along = new List<float>();

        // The clean trail's outline: a needle of a tail filling out to its fattest behind the fist, rounded off at the front.
        float Taper(int i)
        {
            float f = along[i];
            return Mathf.Pow(Mathf.Clamp01(f / 0.82f), 0.8f) * Mathf.Sqrt(Mathf.Clamp01((1 - f) / 0.14f));
        }

        // How far off the end of the stroke its furthest point is (a fist shaking on the spot while a hit freezes goes nowhere).
        static float Reach(List<Sample> line)
        {
            float far = 0;
            for (int i = 0; i < line.Count; i++)
            {
                var d = (line[i].a + line[i].b - line[line.Count - 1].a - line[line.Count - 1].b) * 0.5f;
                far = Mathf.Max(far, new Vector2(d.x, d.y).sqrMagnitude);
            }
            return Mathf.Sqrt(far);
        }

        // How far the stroke being drawn has gone across the picture (the clean trail only).
        public float Span { get; private set; }

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));

        // The next sample starts a new swing (a new move): the last one fades on by itself, not joined to it.
        public void Break() => emitting = false;

        public void Clear()
        {
            pts.Clear();
            emitting = false;
            run = 0;
            mesh.Clear();
            starAge = 99;
            star.SetActive(false);
        }

        public void Destroy()
        {
            Object.Destroy(go);
            Object.Destroy(mesh);
            Object.Destroy(mat);
            Object.Destroy(starMat);
        }
    }
}
