// The anime hit effects: what a landed blow looks like, in every fighter's own style, and the plain white arcs of a swing.
//
// The rule (Smash Ultimate's): a swing that misses only draws a clean white trail of where it went (SwingTrail's "clean" look
// and WhiteArc here). Colour is what a hit earns. A hit is several solid, hard-edged shapes, each with its own timing, dark
// ones behind bright ones so they read on any stage (AnimeFx.shader: flat bands of colour, eaten away, never a soft haze):
//   * the SPLAT: a big dark ragged shape behind the fighters, torn full of holes as it goes;
//   * the BURST: the bright shape on top of it, still behind the fighters, leaning the way the blow sends them;
//   * the FLASH: a small white many-pointed star in front, at the point of contact, there for a few frames;
//   * the SHARDS: the fighter's own pieces flying out (Motif): Darwin's lightning bolts, Koko's tongues of flame, Kaiser's
//     black fangs and white petals, Grudge's claw cuts, Echo's bat-winged sound waves...;
//   * POLYGON SPARKS: little triangles and slivers, bright and dark, tumbling out;
//   * on strong hits a ragged RING, two long GLINTS of light crossed through the point, and a TAIL back along the blow.
// How big, how many and how long go by how hard it landed; a KO is the same in red and black. Every shape is one of a few
// built once and shared (meshPool), so a hit builds no new meshes. Presentation only.
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        enum Motif { Bolt, Flame, Fang, Claw, Sound, Chunk, Slash, Wind }

        // A fighter's hit colours and pieces.
        class AnimeLook
        {
            public Motif motif;
            public Color rim, body, hot;     // the flash's and burst's outline, body and middle
            public Color ink, inkRim;        // the dark splat and its outline
            public Color shard, shardHot;    // the pieces' outline and middle
            public Color glint;              // the crossed lines of light (best a colour against the burst's)
        }

        static Color Hx(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;

        static AnimeLook Look(Motif m, string rim, string body, string hot, string ink, string inkRim, string shard, string shardHot, string glint) => new AnimeLook
        {
            motif = m, rim = Hx(rim), body = Hx(body), hot = Hx(hot), ink = Hx(ink), inkRim = Hx(inkRim),
            shard = Hx(shard), shardHot = Hx(shardHot), glint = Hx(glint),
        };

        static readonly Dictionary<string, AnimeLook> AnimeLooks = new Dictionary<string, AnimeLook>
        {
            // Darwin: violet, cracking with golden lightning
            ["darwin"] = Look(Motif.Bolt, "#7a2cff", "#c48bff", "#ffffff", "#1d0a3d", "#5a1fb8", "#ffb800", "#fff7c4", "#ffe45c"),
            // Koko: fire, orange and yellow over scorched red, a cold blue glint through it
            ["duddud"] = Look(Motif.Flame, "#ff5a00", "#ffc21f", "#fffbe0", "#4a0f0a", "#a32410", "#ff6a00", "#ffe65c", "#7fe4ff"),
            // Kaiser: a yellow blast ringed by black fangs and white petals
            ["kaiser"] = Look(Motif.Fang, "#e0a100", "#ffe52e", "#ffffff", "#17150d", "#4a4216", "#dfe6d2", "#ffffff", "#b6ff5a"),
            // Grudge: hot pink claw cuts over dark plum
            ["grudge"] = Look(Motif.Claw, "#ff1f7d", "#ff8cc2", "#ffffff", "#2b0620", "#8a0f55", "#ff1f7d", "#ffffff", "#ffd23d"),
            // Echo: sound, icy teal waves out of a violet burst
            ["echo"] = Look(Motif.Sound, "#8f3dff", "#dcb8ff", "#ffffff", "#0c1240", "#3a2a9e", "#19d3c5", "#e6fffb", "#7dfff0"),
            // Master Kroakus: jade blade cuts, a hot orange glint off his headband
            ["kroakus"] = Look(Motif.Slash, "#1fae62", "#9dffc4", "#ffffff", "#07231a", "#14583a", "#c8702c", "#ffe6c4", "#ff8a3c"),
            // Briggs: rock and dust, a flash of gold ore through it
            ["briggs"] = Look(Motif.Chunk, "#c8761c", "#ffc94a", "#fff6dc", "#2a1a12", "#6b4a30", "#8c8078", "#ffe9b8", "#ff5a48"),
            // Finn: splashes, white foam off deep blue
            ["finn"] = Look(Motif.Wind, "#1c7dff", "#8fe4ff", "#ffffff", "#06143f", "#123f9e", "#19c8ff", "#e8fbff", "#7dffe9"),
            // Scourge: deep yellow, iron-heavy chunks out of a burnt amber blast
            ["scourge"] = Look(Motif.Chunk, "#f06b05", "#ffb70a", "#fff3b8", "#2a1204", "#7a3a06", "#ffbd0d", "#fff0a0", "#ffed8c"),
            // Cairn: lumps of blue and turquoise crystal out of a sea-blue blast, green light through it
            ["cairn"] = Look(Motif.Chunk, "#0f74e0", "#38ddd4", "#f4fffd", "#062033", "#0f4f6b", "#17cfc4", "#d6fff4", "#5cffa0"),
            // Maverick: white wind and white feathers, nothing else
            ["maverick"] = Look(Motif.Wind, "#c4d2ea", "#ffffff", "#ffffff", "#1d2432", "#4a566e", "#ffffff", "#ffffff", "#ffffff"),
            // ... but his bombs and dynamite: fire over the purple-grey of their smoke, nothing white in it (the blast: EffectsView.Maverick.cs)
            ["maverick:fire"] = Look(Motif.Flame, "#ff5a00", "#ffb51f", "#fff3a6", "#352a40", "#6e5f7c", "#ff6a00", "#ffe04d", "#ffd23d"),
            // Jackpot: gold chips and coins out of a table-green blast, a wink of card red
            ["jackpot"] = Look(Motif.Chunk, "#0f8f4c", "#ffcf3a", "#fffbe6", "#0c1f16", "#14623a", "#ffbe2e", "#fff3c0", "#ff4a62"),
            // Kurenai: thin red cuts with white down the middle, black ink behind them
            ["kurenai"] = Look(Motif.Slash, "#e8152f", "#ff6a72", "#ffffff", "#1a0508", "#6a0d1c", "#ff2a40", "#fff0ec", "#ffffff"),
            // Morana: a black-edged yellow sting, bits of comb, the yellow of what is in her barrel
            ["morana"] = Look(Motif.Claw, "#e6a800", "#ffe21a", "#fffdb2", "#231a03", "#6b5206", "#ffd60a", "#fffbd0", "#fff26a"),
            // the rest of the roster
            ["brik"] = Look(Motif.Chunk, "#d9591c", "#ffb347", "#fff4dc", "#3a1a0c", "#7a3a18", "#b5501f", "#ffc98a", "#ffe08a"),
            ["marrow"] = Look(Motif.Slash, "#3f7fe0", "#a9d0ff", "#ffffff", "#0e1a38", "#2a4a8c", "#5b9bff", "#ffffff", "#e8f3ff"),
            ["nib"] = Look(Motif.Chunk, "#e0c400", "#fff36b", "#ffffff", "#14120a", "#4a4410", "#1c1a10", "#fff36b", "#ffffff"),
            ["pip"] = Look(Motif.Flame, "#f03a14", "#ff9a4d", "#fff3dc", "#3d0a0a", "#8c1f12", "#ff4a1f", "#ffd27a", "#8ff0ff"),
            ["rattle"] = Look(Motif.Bolt, "#e8b400", "#ffee58", "#ffffff", "#23200a", "#6b5c10", "#29c4ff", "#eafcff", "#8fe8ff"),
            ["rivet"] = Look(Motif.Chunk, "#d96a10", "#ffc27a", "#ffffff", "#24201c", "#5c4a3a", "#9aa4b0", "#ffffff", "#8fd8ff"),
            ["sable"] = Look(Motif.Claw, "#6d3dff", "#c4abff", "#ffffff", "#120a26", "#3e2480", "#7d4dff", "#ffffff", "#ff9ad5"),
            ["talon"] = Look(Motif.Fang, "#d98a00", "#ffcf5c", "#ffffff", "#2e1a08", "#75440f", "#ffb52e", "#ffffff", "#9fe6ff"),
            ["vanta"] = Look(Motif.Slash, "#2a55c8", "#7fb8ff", "#ffffff", "#070a18", "#1f2f66", "#3f7bff", "#ffffff", "#ff7fae"),
            ["vesper"] = Look(Motif.Sound, "#4a3de0", "#a89dff", "#ffffff", "#0c0a2e", "#2e2690", "#8a7dff", "#ffffff", "#ffd98a"),
            ["zeph"] = Look(Motif.Wind, "#12b8a6", "#a4fff4", "#ffffff", "#06302e", "#0f7068", "#2fe0cf", "#ffffff", "#fff3a0"),
        };
        static readonly AnimeLook AnimePlain = Look(Motif.Fang, "#ff5a1f", "#ffd23d", "#ffffff", "#2e0d0a", "#7a2413", "#ffffff", "#ffffff", "#7fe4ff");

        // The colour a fighter's white trail is edged in once it has hit.
        public static Color HitRim(string charId) => AnimeLooks.TryGetValue(charId ?? "", out var l) ? l.rim : AnimePlain.rim;

        // A KO: red and black, whoever's (their own pieces keep their shape, and their own colour through the glints).
        static AnimeLook KillLook(AnimeLook l) => new AnimeLook
        {
            motif = l.motif, rim = Hx("#e00020"), body = Hx("#ff4a3d"), hot = Color.white, ink = Hx("#0d0206"), inkRim = Hx("#7a0014"),
            shard = Hx("#ff1430"), shardHot = Color.white, glint = l.rim,
        };

        // --- Shapes ------------------------------------------------------------------------------------------------------
        // Each kind has a few versions, built the first time they're wanted from their own random numbers (never the game's).
        enum Shp { Star, Splat, Burst, Bolt, Flame, Fang, Claw, Wave, Jag, Chunk, Spark, Needle, Ring, Gust }
        static readonly Dictionary<(Shp, int), Mesh> shapes = new Dictionary<(Shp, int), Mesh>();
        const int Versions = 7;
        static System.Random dice = new System.Random(20);
        static float Dice(float lo, float hi) => Mathf.Lerp(lo, hi, (float)dice.NextDouble());

        static Mesh Shape(Shp s)
        {
            var key = (s, Random.Range(0, Versions));
            if (shapes.TryGetValue(key, out var m) && m != null) return m;
            return shapes[key] = MakeShape(s);
        }

        static Mesh MakeShape(Shp s)
        {
            switch (s)
            {
                case Shp.Star: return Spikes(dice.Next(8, 11), 0.5f, 0.3f, 0.42f, 0.05f);
                case Shp.Burst: return Spikes(dice.Next(9, 13), 0.62f, 0.46f, 0.62f, 0.12f);
                case Shp.Splat: return Spikes(dice.Next(10, 14), 0.6f, 0.42f, 0.66f, 0.26f);
                case Shp.Chunk: case Shp.Spark:
                {
                    int n = s == Shp.Chunk ? dice.Next(5, 7) : dice.Next(3, 5);
                    var o = new List<Vector2>();
                    float a0 = Dice(0, 6);
                    for (int i = 0; i < n; i++)
                    {
                        float a = a0 + (i + Dice(-0.22f, 0.22f)) * Mathf.PI * 2 / n, r = 0.5f * Dice(0.7f, 1f);
                        o.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * (s == Shp.Spark ? 0.62f : 0.85f)));
                    }
                    return Fan(o, Vector2.zero);
                }
                case Shp.Jag: // a feather of broken glass: a point at the blow, torn into teeth at the far end
                {
                    float J() => Dice(-0.025f, 0.025f);
                    var o = new List<Vector2>
                    {
                        new Vector2(0, 0), new Vector2(0.3f, -0.1f + J()), new Vector2(0.42f, -0.065f), new Vector2(0.72f + J(), -0.2f + J()), new Vector2(0.69f, -0.08f),
                        new Vector2(0.95f + J(), -0.13f + J()), new Vector2(0.82f, -0.01f), new Vector2(1, 0.07f + J()), new Vector2(0.74f, 0.075f), new Vector2(0.8f + J(), 0.19f + J()),
                        new Vector2(0.52f, 0.085f), new Vector2(0.48f + J(), 0.16f + J()), new Vector2(0.27f, 0.07f),
                    };
                    return Fan(o, new Vector2(0.55f, 0));
                }
                case Shp.Bolt: // lightning: straight runs that jump sideways, each thinner than the last
                {
                    var rows = new List<(Vector2 p, float w)>();
                    int n = dice.Next(3, 5);
                    float y = 0, side = dice.Next(2) == 0 ? 1 : -1;
                    for (int i = 0; i < n; i++)
                    {
                        float x0 = i / (float)n, x1 = (i + 1) / (float)n, w = 0.13f * (1 - 0.72f * x0);
                        float y1 = y + side * Dice(0.05f, 0.11f);
                        rows.Add((new Vector2(x0 + 0.015f, y), i == 0 ? 0.01f : w));
                        if (i == 0) rows.Add((new Vector2(0.13f, y + (y1 - y) * 0.4f), w));
                        rows.Add((new Vector2(x1 + 0.03f, y1), i == n - 1 ? 0.002f : w * 0.55f));
                        y = y1 - side * Dice(0.09f, 0.16f);
                        side = -side * (dice.Next(4) == 0 ? -1 : 1);
                    }
                    return Strip(rows);
                }
                case Shp.Flame: // a tongue of fire: a fat curling body with teeth down one side
                {
                    var rows = new List<(Vector2 p, float w)>();
                    float curl = Dice(0.1f, 0.24f) * (dice.Next(2) == 0 ? 1 : -1), teeth = Dice(2.2f, 3.4f), ph = Dice(0, 1);
                    for (int i = 0; i <= 22; i++)
                    {
                        float u = i / 22f, body = Mathf.Pow(Mathf.Sin(Mathf.Pow(u, 0.6f) * Mathf.PI), 0.9f) * 0.17f;
                        float saw = Mathf.Repeat(u * teeth + ph, 1);
                        rows.Add((new Vector2(u, curl * (u * u - 0.35f * Mathf.Sin(u * 6))), Mathf.Max(0.002f, body * (1 - 0.5f * saw * Mathf.Min(1, u * 2)))));
                    }
                    return Strip(rows);
                }
                case Shp.Fang: // a curved tooth: wide at the root, a needle at the tip
                {
                    var rows = new List<(Vector2 p, float w)>();
                    float curl = Dice(0.05f, 0.16f) * (dice.Next(2) == 0 ? 1 : -1);
                    for (int i = 0; i <= 10; i++) { float u = i / 10f; rows.Add((new Vector2(u, curl * u * u), Mathf.Max(0.002f, 0.17f * Mathf.Pow(1 - u, 1.25f) * Mathf.Min(1, 0.3f + u * 6)))); }
                    return Strip(rows);
                }
                case Shp.Claw: case Shp.Gust: // a cut: a long thin crescent, sharp at both ends
                {
                    var rows = new List<(Vector2 p, float w)>();
                    float bow = s == Shp.Claw ? Dice(0.1f, 0.17f) : Dice(0.2f, 0.32f), fat = s == Shp.Claw ? 0.055f : 0.05f, at = Dice(0.6f, 0.75f);
                    for (int i = 0; i <= 18; i++)
                    {
                        float u = i / 18f, w = u < at ? Mathf.Pow(u / at, 1.3f) : Mathf.Pow((1 - u) / (1 - at), 0.8f);
                        rows.Add((new Vector2(u - 0.5f, bow * (1 - 4 * (u - 0.5f) * (u - 0.5f))), Mathf.Max(0.0015f, fat * w)));
                    }
                    return Strip(rows);
                }
                case Shp.Wave: return WingArc(Dice(48, 62), dice.Next(3, 5));
                case Shp.Needle:
                {
                    var rows = new List<(Vector2 p, float w)>();
                    for (int i = 0; i <= 8; i++) { float u = i / 8f; rows.Add((new Vector2(u - 0.5f, 0), Mathf.Max(0.0005f, 0.5f * Mathf.Pow(1 - Mathf.Abs(u * 2 - 1), 1.6f)))); }
                    return Strip(rows);
                }
                default: return RagRing();
            }
        }

        // Sharp points all round, their lengths lo..1, the valleys between them deepLo..deepHi out, each point bent round by up to
        // `lean` (a flame's lick).
        static Mesh Spikes(int n, float lo, float deepLo, float deepHi, float lean)
        {
            var o = new List<Vector2>();
            float a0 = Dice(0, 6), step = Mathf.PI * 2 / n;
            int big = dice.Next(n), big2 = (big + n / 2 + dice.Next(-1, 2)) % n;
            Vector2 P(float a, float r) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            for (int i = 0; i < n; i++)
            {
                float a = a0 + (i + Dice(-0.2f, 0.2f)) * step, r = i == big || i == big2 ? 1 : Dice(lo, 0.88f), l = Dice(-lean, lean) * step * 2;
                float deep = Dice(deepLo, deepHi);
                o.Add(P(a - step * 0.24f, Mathf.Lerp(deep, r, 0.34f)));
                o.Add(P(a + l, r));
                o.Add(P(a + step * 0.24f, Mathf.Lerp(deep, r, 0.34f)));
                o.Add(P(a + step * 0.5f, deep));
            }
            return Fan(o, Vector2.zero);
        }

        static void Cel(Mesh m, List<Vector3> v, List<Vector4> uv, List<int> t)
        {
            m.SetVertices(Finite(v));
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
        }

        // An outline filled from a point inside it that sees all of it.
        static Mesh Fan(List<Vector2> o, Vector2 mid)
        {
            var v = new List<Vector3> { mid };
            var uv = new List<Vector4> { new Vector4(1, 0.5f, mid.x, mid.y) };
            var t = new List<int>();
            for (int i = 0; i < o.Count; i++)
            {
                v.Add(o[i]);
                uv.Add(new Vector4(0, Mathf.Clamp01(o[i].x), o[i].x, o[i].y));
                t.Add(0); t.Add(1 + i); t.Add(1 + (i + 1) % o.Count);
            }
            var m = new Mesh { name = "anime" };
            Cel(m, v, uv, t);
            return m;
        }

        // A band along a line: at each point, half as wide as w either side.
        static Mesh Strip(List<(Vector2 p, float w)> rows)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector4>();
            var t = new List<int>();
            for (int i = 0; i < rows.Count; i++)
            {
                var (p, w) = rows[i];
                var d = (rows[Mathf.Min(rows.Count - 1, i + 1)].p - rows[Mathf.Max(0, i - 1)].p).normalized;
                var n = new Vector2(-d.y, d.x) * w;
                float u = i / (float)(rows.Count - 1), deep = Mathf.Min(1, Mathf.Min(u, 1 - u) * 7);
                foreach (var (q, k) in new[] { (p + n, 0f), (p, deep), (p - n, 0f) }) { v.Add(q); uv.Add(new Vector4(k, u, q.x, q.y)); }
                if (i == 0) continue;
                int a = (i - 1) * 3, b = i * 3;
                t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1, a + 1, b + 1, a + 2, a + 2, b + 1, b + 2 });
            }
            var m = new Mesh { name = "anime" };
            Cel(m, v, uv, t);
            return m;
        }

        // Echo's wave: an arc facing +x (radius 1) whose front is scalloped to points like a bat's wing.
        static Mesh WingArc(float half, int lobes)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector4>();
            var t = new List<int>();
            const int n = 48;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = Mathf.Lerp(-half, half, u) * Mathf.Deg2Rad, ends = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.6f);
                float scallop = 1 - Mathf.Abs(Mathf.Sin(u * Mathf.PI * lobes)); // (a sharp point between each pair of scoops)
                float outR = 0.86f + (0.03f + 0.2f * Mathf.Pow(scallop, 1.4f)) * ends, inR = 0.86f - 0.1f * ends, midR = Mathf.Lerp(inR, outR, 0.5f);
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                foreach (var (r, k) in new[] { (inR, 0f), (midR, Mathf.Min(1, ends * 1.3f)), (outR, 0f) }) { var q = d * r; v.Add(q); uv.Add(new Vector4(k, 1, q.x, q.y)); }
                if (i == 0) continue;
                int b0 = (i - 1) * 3, b1 = i * 3;
                t.AddRange(new[] { b0, b1, b0 + 1, b0 + 1, b1, b1 + 1, b0 + 1, b1 + 1, b0 + 2, b0 + 2, b1 + 1, b1 + 2 });
            }
            var m = new Mesh { name = "anime" };
            Cel(m, v, uv, t);
            return m;
        }

        // A ring (radius 1) of uneven thickness, broken in two or three places.
        static Mesh RagRing()
        {
            var v = new List<Vector3>();
            var uv = new List<Vector4>();
            var t = new List<int>();
            const int n = 72;
            float p1 = Dice(0, 6), p2 = Dice(0, 6);
            int gaps = dice.Next(2, 4);
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                float w = Mathf.Max(0, 0.055f * (Mathf.Abs(Mathf.Sin(a * gaps * 0.5f + p1)) * 1.25f - 0.2f) * (0.8f + 0.2f * Mathf.Sin(a * 5 + p2)));
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                foreach (var (r, k) in new[] { (1 - w * 1.5f, 0f), (1 - w * 0.3f, 1f), (1 + w * 0.5f, 0f) }) { var q = d * r; v.Add(q); uv.Add(new Vector4(k, 1, q.x, q.y)); }
                if (i == 0) continue;
                int b0 = (i - 1) * 3, b1 = i * 3;
                t.AddRange(new[] { b0, b1, b0 + 1, b0 + 1, b1, b1 + 1, b0 + 1, b1 + 1, b0 + 2, b0 + 2, b1 + 1, b1 + 2 });
            }
            var m = new Mesh { name = "anime" };
            Cel(m, v, uv, t);
            return m;
        }

        // --- Drawing one -------------------------------------------------------------------------------------------------
        static Shader animeShader;
        static readonly int RimId = Shader.PropertyToID("_Rim"), BodyId = Shader.PropertyToID("_Body"), CoreId = Shader.PropertyToID("_Core"), BandsId = Shader.PropertyToID("_Bands"),
            ErodeId = Shader.PropertyToID("_Erode"), WipeId = Shader.PropertyToID("_Wipe"), GrainId = Shader.PropertyToID("_Grain"), AnimeSeedId = Shader.PropertyToID("_Seed"), AlphaId = Shader.PropertyToID("_Alpha");

        // update gets the frame it's on as well as 0..1 of its life. bandBody, bandHot: how deep in the body and the middle start.
        void Cel(Mesh mesh, Color rim, Color body, Color hot, float bandBody, float bandHot, float grain, float life, System.Action<Transform, Material, float, float> update)
        {
            GameObject go = null;
            Material mat = null;
            if (meshPool.TryGetValue(mesh, out var free))
                while (free.Count > 0 && go == null)
                {
                    var (pg, pm) = free.Pop();
                    if (pg != null && pm != null) { go = pg; mat = pm; go.SetActive(true); }
                }
            if (go == null)
            {
                if (animeShader == null) animeShader = Shader.Find("BrawlCircuit/AnimeFx");
                mat = new Material(animeShader);
                go = new GameObject("anime fx");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            mat.SetColor(RimId, rim);
            mat.SetColor(BodyId, body);
            mat.SetColor(CoreId, hot);
            mat.SetVector(BandsId, new Vector4(bandBody, bandHot, 0, 0));
            mat.SetFloat(GrainId, grain);
            mat.SetFloat(AnimeSeedId, Random.value);
            mat.SetFloat(ErodeId, 0);
            mat.SetFloat(WipeId, 0);
            mat.SetFloat(AlphaId, 1);
            var fx = new Fx { go = go, mat = mat, life = life, pooledMesh = mesh, update = (f, t) => update(f.go.transform, f.mat, t * life, t) };
            update(go.transform, mat, 0, 0); // (placed at once: it's drawn before the next tick)
            live.Add(fx);
        }

        // popping out: past full size on the second frame, then settling
        static float PopOut(float f) => f < 1 ? Mathf.Lerp(0.6f, 1.14f, f) : f < 3 ? Mathf.Lerp(1.14f, 1, (f - 1) / 2) : 1;

        static void Put(Transform t, float x, float y, float z, float deg, float sx, float sy)
        {
            t.localPosition = new Vector3(x, y, z);
            t.localRotation = Quaternion.Euler(0, 0, deg);
            t.localScale = new Vector3(sx, sy, 1);
        }

        // A piece flying out from (x, y) along `deg`: starts `from` out, flies `fly` further (slowing), `len` long and `wide`
        // times its usual width; whole until `hold`, then eaten from the tail.
        void CelShard(Shp s, float x, float y, float deg, float from, float fly, float len, float wide, Color rim, Color body, Color hot, float life, float z, float turn = 0)
        {
            var d = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
            float flip = Random.value < 0.5f ? -1 : 1;
            Cel(Shape(s), rim, body, hot, 0.2f, 0.52f, 5, life, (tr, m, f, t) =>
            {
                float e = 1 - (1 - t) * (1 - t) * (1 - t), at = from + fly * e, go = Mathf.Clamp01((t - 0.4f) / 0.6f);
                Put(tr, x + d.x * at, y + d.y * at, z, deg + turn * e, len * PopOut(f) * (1 + 0.12f * t), len * wide * flip * PopOut(f) * (1 - 0.65f * go * go));
                m.SetFloat(WipeId, go * 0.8f);
                m.SetFloat(ErodeId, go * go * 0.45f);
            });
        }

        // Little triangles and slivers tumbling out: most bright, some dark.
        void CelSparks(float x, float y, Vector2 dir, int n, float reach, float size, AnimeLook l)
        {
            float a0 = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < n; i++)
            {
                float a = Random.value < 0.55f ? a0 + Random.Range(-0.8f, 0.8f) : Random.Range(0f, 6.28f), far = reach * Random.Range(0.55f, 1.25f), s = size * Random.Range(0.5f, 1.25f);
                float life = Random.Range(11f, 20f), spin = Random.Range(-28f, 28f), r0 = Random.Range(0f, 360f), drop = Random.Range(0.006f, 0.02f) * reach / 20f, wide = Random.Range(0.55f, 1.2f);
                float vx = Mathf.Cos(a), vy = Mathf.Sin(a);
                bool dark = i % 3 == 2;
                Color c = dark ? l.ink : i % 3 == 0 ? l.hot : l.shard;
                Cel(Shape(Shp.Spark), dark ? l.ink : l.rim, c, c, dark ? 0 : 0.24f, 0.9f, 1, life, (tr, m, f, t) =>
                {
                    float e = 1 - Mathf.Pow(1 - t, 3), k = t < 0.55f ? 1 : 1 - (t - 0.55f) / 0.45f;
                    Put(tr, x + vx * far * (0.2f + 0.8f * e), y + vy * far * (0.2f + 0.8f * e) - drop * f * f, dark ? -3.1f : -3.3f, r0 + spin * f, s * k, s * wide * k);
                });
            }
        }

        // A long thin line of light through the point, stretching as it thins.
        void CelGlint(float x, float y, float deg, float len, float wide, Color c, float life)
        {
            Cel(Shape(Shp.Needle), c, Color.Lerp(c, Color.white, 0.75f), Color.white, 0.25f, 0.5f, 1, life, (tr, m, f, t) =>
                Put(tr, x, y, -3.6f, deg, len * (f < 1.5f ? 0.45f + 0.37f * f : 1 + 0.25f * t), wide * Mathf.Max(0.02f, 1 - t * t)));
        }

        // --- The hit -----------------------------------------------------------------------------------------------------
        // Where and how as for the other marks (BluntMark): blow the way it came in, dir the way it sends them, k its strength.
        void AnimeHit(float x, float y, SimEvent e, AttackInfo info)
        {
            float k = CombatFeel.Strength(e, info);
            bool strong = k >= 0.62f || info.tier >= 3, medium = !strong && k >= 0.32f, jab = info.kind == AttackKind.Jab, kill = info.lethal;
            var by = FxFighter(e.attacker);
            var victim = FxFighter(e.port);
            var l = by != null && AnimeLooks.TryGetValue(by.charId, out var own) ? own : AnimePlain;
            bool burns = info.fx?.spark == "fire" && by != null && AnimeLooks.ContainsKey(by.charId + ":fire"); // (a fighter whose fire doesn't look like their blows)
            if (burns) l = AnimeLooks[by.charId + ":fire"];
            if (kill) l = KillLook(l);
            var dir = e.kb > 0 ? new Vector2(Mathf.Cos((float)e.angle * Mathf.Deg2Rad), Mathf.Sin((float)e.angle * Mathf.Deg2Rad)) : new Vector2(e.dir != 0 ? e.dir : 1, 0);
            var blow = by != null && !e.projectile ? new Vector2(x - (float)by.x, (y - ((float)by.y + HeightOf(by.port) * 0.5f)) * 0.7f) : dir;
            if (!e.projectile && CombatFeel.SwingDir(e.attacker, out var sd) && sd.sqrMagnitude > 1e-4f) blow = blow.normalized + sd.normalized * 0.8f;
            blow = blow.sqrMagnitude > 1e-4f ? blow.normalized : dir;
            float body = Mathf.Clamp(victim != null ? HeightOf(e.port) : 20, 17, 26);
            float S = body * (info.multi ? 0.34f : jab ? 0.44f + 0.12f * k : strong ? 0.56f + 0.2f * k : medium ? 0.5f + 0.2f * k : 0.44f + 0.2f * k) * (kill || info.crit ? 1.2f : 1);
            float hold = Mathf.Clamp(e.hitlag * 0.5f, 1, 7), dd = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, bd = Mathf.Atan2(blow.y, blow.x) * Mathf.Rad2Deg;

            CelFlash(x, y, S * (info.multi ? 0.8f : strong ? 0.52f : 0.62f), l, 3 + hold * 0.7f);
            if (lowFx || info.multi)
            {
                CelSparks(x, y, dir, 3, S * 1.3f, S * 0.16f, l);
                return;
            }
            if (!jab) CelSplat(x, y, S * (strong ? 1.12f : 0.95f), dd, l, hold + (strong ? 13 : 9));
            CelBurst(x, y, S * (jab ? 0.7f : strong ? 0.8f : 0.72f), dd, l, hold + (strong ? 7 : 5));
            CelPieces(x, y, S, dir, blow, k, l, jab, strong, medium, hold);
            CelSparks(x, y, dir, jab ? 4 : strong ? 15 : medium ? 10 : 6, S * 1.5f, S * (strong ? 0.12f : 0.14f), l);
            if (!strong) return;
            float ringS = S * 1.25f;
            Color ring = burns ? l.body : Color.white;
            Cel(Shape(Shp.Ring), l.rim, ring, ring, 0.3f, 0.6f, 4, 11, (tr, m, f, t) =>
            {
                float g = 1 - (1 - t) * (1 - t) * (1 - t);
                Put(tr, x, y, BehindZ - 2.4f, bd + 60 * g, ringS * (0.45f + 0.75f * g), ringS * (0.45f + 0.75f * g));
                m.SetFloat(ErodeId, Mathf.Max(0, t - 0.35f) * 1.4f);
            });
            CelGlint(x, y, bd + Random.Range(-7f, 7f), S * 3.6f, S * 0.12f, l.glint, 7 + hold);
            CelGlint(x, y, bd + 90 + Random.Range(-12f, 12f), S * 2.6f, S * 0.1f, l.glint, 6 + hold);
        }

        // The flash: a white star with a thin coloured edge, turning a little; its points draw to slivers and it's gone.
        void CelFlash(float x, float y, float r, AnimeLook l, float life)
        {
            float a = Random.Range(0f, 360f), spin = Random.Range(12f, 26f) * (Random.value < 0.5f ? 1 : -1);
            Cel(Shape(Shp.Star), l.rim, l.hot, l.hot, 0.17f, 0.4f, 2, life, (tr, m, f, t) =>
            {
                float go = Mathf.Clamp01((t - 0.5f) / 0.5f), s = r * PopOut(f) * (1 - 0.35f * go);
                Put(tr, x, y, -3.5f, a + spin * t, s, s);
                m.SetVector(BandsId, new Vector4(Mathf.Lerp(0.17f, 0.4f, go), 0.5f, 0, 0));
                m.SetFloat(ErodeId, go * 0.9f);
            });
        }

        void CelSplat(float x, float y, float r, float deg, AnimeLook l, float life)
        {
            float a = Random.Range(0f, 360f);
            Cel(Shape(Shp.Splat), l.inkRim, l.ink, l.ink, 0.1f, 0.9f, 3.2f, life, (tr, m, f, t) =>
            {
                float s = r * PopOut(f * 0.8f) * (1 + 0.16f * t);
                Put(tr, x + Mathf.Cos(deg * Mathf.Deg2Rad) * r * 0.12f * t, y + Mathf.Sin(deg * Mathf.Deg2Rad) * r * 0.12f * t, BehindZ, a, s, s);
                m.SetFloat(ErodeId, Mathf.Pow(Mathf.Clamp01((t - 0.12f) / 0.88f), 1.15f));
            });
        }

        void CelBurst(float x, float y, float r, float deg, AnimeLook l, float life)
        {
            float cx = Mathf.Cos(deg * Mathf.Deg2Rad), cy = Mathf.Sin(deg * Mathf.Deg2Rad);
            Cel(Shape(Shp.Burst), l.rim, l.body, l.hot, 0.2f, 0.48f, 3.4f, life, (tr, m, f, t) =>
            {
                float s = r * PopOut(f), go = Mathf.Clamp01((t - 0.25f) / 0.75f);
                Put(tr, x + cx * r * (0.14f + 0.12f * t), y + cy * r * (0.14f + 0.12f * t), BehindZ - 1.2f, deg, s * 1.16f, s * 0.92f);
                m.SetVector(BandsId, new Vector4(0.2f + 0.16f * go, 0.48f + 0.35f * go, 0, 0)); // (cooling: the white middle goes first)
                m.SetFloat(ErodeId, go);
            });
        }

        // The fighter's own pieces.
        void CelPieces(float x, float y, float S, Vector2 dir, Vector2 blow, float k, AnimeLook l, bool jab, bool strong, bool medium, float hold)
        {
            float dd = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, bd = Mathf.Atan2(blow.y, blow.x) * Mathf.Rad2Deg;
            int n = jab ? 3 : strong ? 7 : medium ? 5 : 4;
            float life = 8 + hold + (strong ? 4 : 0), off = Random.Range(0f, 360f);
            // round the point, evenly but not too evenly; the ones the way they're sent longer
            float Ang(int i) => off + (i + Random.Range(-0.28f, 0.28f)) * 360f / n;
            float Long(float a) => 0.78f + 0.34f * Mathf.Cos((a - dd) * Mathf.Deg2Rad);
            switch (l.motif)
            {
                case Motif.Bolt:
                    for (int i = 0; i < n; i++)
                    {
                        float a = Ang(i), len = S * 0.95f * Long(a) * Random.Range(0.8f, 1.15f), w = Random.Range(0.95f, 1.35f);
                        Later(i % 3, () => CelShard(Shp.Bolt, x, y, a, S * 0.22f, S * 0.5f, len, w, l.shard, l.shardHot, Color.white, life, -3.4f));
                    }
                    break;
                case Motif.Flame:
                    for (int i = 0; i < n + 1; i++)
                    {
                        float a = Ang(i), len = S * 1.05f * Long(a) * Random.Range(0.75f, 1.1f), w = Random.Range(0.95f, 1.3f);
                        bool front = i % 3 == 0;
                        CelShard(Shp.Flame, x, y, a, S * 0.2f, S * 0.45f, len, w, l.shard, l.shardHot, l.hot, life + 2, front ? -3.4f : BehindZ - 1.6f, Random.Range(-16f, 16f));
                    }
                    break;
                case Motif.Fang:
                    for (int i = 0; i < n + 3; i++) // black teeth close in, white petals further out between them
                    {
                        float a = off + (i + Random.Range(-0.2f, 0.2f)) * 360f / (n + 3), len = S * 0.62f * Long(a) * Random.Range(0.85f, 1.2f);
                        CelShard(Shp.Fang, x, y, a, S * 0.42f, S * 0.22f, len, 1.25f, l.ink, l.ink, l.ink, life, BehindZ - 1.5f);
                        if (i % 2 == 1) continue;
                        float a2 = a + 180f / (n + 3), len2 = S * 0.8f * Long(a2);
                        Later(1, () => CelShard(Shp.Jag, x, y, a2, S * 0.5f, S * 0.5f, len2, 1.25f, l.shard, l.shardHot, Color.white, life, BehindZ - 1.7f));
                    }
                    break;
                case Motif.Claw:
                {
                    // three cuts side by side raked along the swing, one after another
                    float along = Mathf.Abs(Mathf.Sin(bd * Mathf.Deg2Rad)) < 0.3f ? bd + (blow.x >= 0 ? -28 : 28) : bd;
                    var u = new Vector2(Mathf.Cos(along * Mathf.Deg2Rad), Mathf.Sin(along * Mathf.Deg2Rad));
                    var side = new Vector2(-u.y, u.x);
                    for (int i = -1; i <= 1; i++)
                    {
                        float len = S * (i == 0 ? 2.15f : 1.7f) * (jab ? 0.9f : 1), px = x + side.x * i * S * 0.3f, py = y + side.y * i * S * 0.3f, flip = blow.x >= 0 ? 1 : -1;
                        Later((i + 1) * 1.2f, () => Cel(Shape(Shp.Claw), l.shard, l.shardHot, Color.white, 0.34f, 0.6f, 5, life, (tr, m, f, t) =>
                        {
                            float g = Mathf.Min(1, f / 2), go = Mathf.Clamp01((t - 0.4f) / 0.6f);
                            Put(tr, px + u.x * S * 0.2f * t, py + u.y * S * 0.2f * t, -3.45f, along, len * (0.4f + 0.6f * g) * (1 + 0.12f * t), len * 1.25f * flip * (1 - 0.8f * go));
                            m.SetFloat(WipeId, go * 0.85f);
                        }));
                    }
                    for (int i = 0; i < n - 1; i++)
                    {
                        float a = Ang(i), len = S * 0.55f * Long(a);
                        CelShard(Shp.Jag, x, y, a, S * 0.4f, S * 0.6f, len, 1.1f, l.inkRim, l.rim, l.body, life, BehindZ - 1.6f);
                    }
                    break;
                }
                case Motif.Sound:
                {
                    int waves = jab ? 1 : strong ? 3 : 2;
                    for (int i = 0; i < waves; i++) // waves pushed out the way they're sent, one inside the other
                    {
                        float a = dd + Random.Range(-8f, 8f), size = S * (0.62f + 0.24f * i);
                        var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                        Later(i * 1.8f, () => Cel(Shape(Shp.Wave), l.shard, l.shardHot, Color.white, 0.3f, 0.7f, 4, life, (tr, m, f, t) =>
                        {
                            float g = 1 - (1 - t) * (1 - t);
                            Put(tr, x + d.x * S * 0.45f * g, y + d.y * S * 0.45f * g, -3.4f, a, size * PopOut(f) * (0.8f + 0.5f * g), size * PopOut(f) * (0.8f + 0.55f * g));
                            m.SetFloat(ErodeId, Mathf.Clamp01((t - 0.3f) / 0.7f));
                        }));
                    }
                    for (int i = 0; i < n - 1; i++)
                    {
                        float a = Ang(i), len = S * 0.85f * Long(a);
                        Later(1 + i % 2, () => CelShard(Shp.Jag, x, y, a, S * 0.35f, S * 0.55f, len, 1.15f, l.shard, l.shardHot, Color.white, life, i % 2 == 0 ? -3.35f : BehindZ - 1.6f));
                    }
                    break;
                }
                case Motif.Chunk:
                    for (int i = 0; i < n + 1; i++)
                    {
                        float a = Ang(i), s = S * Random.Range(0.2f, 0.36f), far = S * Random.Range(0.9f, 1.5f), spin = Random.Range(-16f, 16f), r0 = Random.Range(0f, 360f), vx = Mathf.Cos(a * Mathf.Deg2Rad), vy = Mathf.Sin(a * Mathf.Deg2Rad);
                        Cel(Shape(Shp.Chunk), l.ink, l.shard, l.shardHot, 0.18f, 0.5f, 4, life + 5, (tr, m, f, t) =>
                        {
                            float g = 1 - (1 - t) * (1 - t);
                            Put(tr, x + vx * far * g, y + vy * far * g - 0.02f * f * f, -3.4f, r0 + spin * f, s * (1 - 0.5f * t * t), s * (1 - 0.5f * t * t));
                            m.SetFloat(ErodeId, Mathf.Clamp01((t - 0.6f) / 0.4f));
                        });
                    }
                    break;
                case Motif.Slash: case Motif.Wind:
                {
                    bool wind = l.motif == Motif.Wind;
                    for (int i = 0; i < (wind ? n : strong ? 3 : 2); i++)
                    {
                        float a = wind ? Ang(i) : bd + (i - 0.5f) * 38, len = S * (wind ? 1.1f : 2.4f - 0.5f * i), at = wind ? S * 0.55f : 0, px = x + Mathf.Cos(a * Mathf.Deg2Rad) * at, py = y + Mathf.Sin(a * Mathf.Deg2Rad) * at;
                        Later(i, () => Cel(Shape(wind ? Shp.Gust : Shp.Claw), l.shard, l.shardHot, Color.white, 0.3f, 0.6f, 4, life, (tr, m, f, t) =>
                        {
                            float g = Mathf.Min(1, f / 2), go = Mathf.Clamp01((t - 0.35f) / 0.65f);
                            Put(tr, px, py, -3.45f, a + (wind ? 80 + 60 * t : 0), len * (0.4f + 0.6f * g), len * 1.1f * (1 - 0.8f * go));
                            m.SetFloat(WipeId, go * 0.85f);
                        }));
                    }
                    for (int i = 0; i < n - 1; i++) { float a = Ang(i); CelShard(Shp.Jag, x, y, a, S * 0.4f, S * 0.5f, S * 0.6f * Long(a), 1.05f, l.shard, l.shardHot, Color.white, life, BehindZ - 1.6f); }
                    break;
                }
            }
            // the tail: the blow's own way in, streaming back behind the point
            if (strong)
                for (int i = 0; i < 2; i++)
                {
                    float a = bd + 180 + (i == 0 ? Random.Range(2f, 9f) : Random.Range(-9f, -2f)), len = S * (1.35f - 0.35f * i);
                    CelShard(Shp.Flame, x, y, a, S * 0.15f, S * 0.12f, len, 0.6f, l.rim, l.body, l.hot, life - 2, BehindZ - 1.4f);
                }
        }

        // --- A swing's white arcs ------------------------------------------------------------------------------------------
        // Drawing a swing (hit or miss, it doesn't know): its arcs and rings come out plain white, and its flashes, stars, jets
        // and sparks don't come out at all (EchoArc, EchoRing, Flash... ask this).
        bool whiteSwing;

        // A move whose swing is drawn white: everything but the supers, a Circuit Breaker, a taunt.
        static bool WhiteMove(string move) => move != null && !move.StartsWith("super") && !move.StartsWith("breaker") && !move.StartsWith("taunt");

        // What a cue of Darwin's or Koko's (KitCues) is on a white swing: his limb's trail shows it already (nothing here), a white arc
        // of its own, or a blaster really going off (drawn in colour, hard-edged). False: drawn as it is.
        bool KitSwing(string kind, float x, float y, float r, int s)
        {
            float ahead = s > 0 ? 0 : 180;
            switch (kind)
            {
                case "spark": case "arc": case "arcBack": case "metal": case "arcUp": case "trailDown": case "up": case "down": case "fan": case "streak": case "blast":
                    return true;
                case "spokes": WhiteArc(x, y, ahead, 80, 0.2f, r * 1.1f, r * 1.4f, 12, 0, 0, s * -240); return true;
                case "ribbon": WhiteArc(x - s * r * 0.5f, y + 0.8f, ahead, 82, 0.2f, r * 1.1f, r * 1.25f, 12, 0, 0, s * -90, true); return true;
                case "sweep":
                    for (int i = 0; i < 2; i++) WhiteArc(x, y + 0.8f, ahead + i * 180, 80, 0.2f, r * 1.05f, r * 1.25f, 14, 0, 0, s * -200, true);
                    return true;
                case "muzzle": CelMuzzle(x, y, ahead, r); return true;
                case "muzzleBack": CelMuzzle(x, y, 180 - ahead, r); return true;
                case "muzzleDown": CelMuzzle(x, y, -90 + s * 8, r); return true;
                case "vent": CelMuzzle(x, y, ahead, r * 0.75f); return true;
                case "ventsBack": CelMuzzle(x, y, 180 - ahead, r * 0.6f); return true;
                case "ventUp": CelMuzzle(x, y, 90, r * 0.8f); return true;
                case "pillars":
                    for (int i = -1; i <= 1; i += 2) { CelMuzzle(x + i * r * 0.42f, y, 90 + i * 20, r * 0.55f); Dust(x + i * r * 0.42f, y, 5, r * 0.2f); }
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    return true;
            }
            return false;
        }
        static readonly Color SwingWhite = new Color(1, 1, 1), SwingShade = new Color(0.62f, 0.72f, 0.88f);

        // An arc (half: half its angle, 180 a whole ring) growing from `from` to `to`, thick a share of its radius; tapered at its
        // tail, wiped away from it as it goes. flat: lying on the floor.
        void WhiteArc(float x, float y, float deg, int half, float thick, float from, float to, float life, float slide, float wait, float spin, bool flat = false, float rise = 0, float squash = 1, AnimeLook own = null)
        {
            var mesh = WhiteArcMesh(half, spin >= 0);
            var d = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
            float th = Mathf.Clamp(thick, 0.06f, 0.26f);
            void Go() => Cel(mesh, own?.rim ?? SwingShade, own?.body ?? SwingWhite, own?.body ?? SwingWhite, 0.22f, 0.6f, 3, life, (tr, m, f, t) =>
            {
                float e = 1 - (1 - t) * (1 - t), r = Mathf.Lerp(from, to, e);
                tr.localPosition = new Vector3(x + d.x * slide * e, y + d.y * slide * e + rise * e, flat || Mathf.Max(from, to) < 7 ? -2.7f : BehindZ);
                tr.localRotation = flat ? Quaternion.Euler(FloorTilt, 0, deg + spin * (e - 0.5f)) : Quaternion.Euler(0, 0, deg + spin * (e - 0.5f));
                tr.localScale = new Vector3(r, r * (flat ? FloorDeep : squash), 1);
                m.SetVector(BandsId, new Vector4(0.22f + 0.5f * t, 0.9f, 0, 0));
                m.SetFloat(WipeId, half >= 180 ? 0 : t * 0.9f);
                m.SetFloat(ErodeId, half >= 180 ? Mathf.Max(0, t - 0.15f) * 1.1f : t * t * 0.5f);
                m.SetFloat(AlphaId, 0.86f);
            });
            if (wait > 0) Later(wait, Go); else Go();
        }

        // A poke whose fist or foot hardly crosses the picture (straight ahead, or swung at the camera) leaves next to no trail:
        // as its hitbox comes out, a white crescent goes out where it reaches instead. One all round the body: a turning one.
        void PokeArc(Fighter f, MoveDef m, float h)
        {
            if (m == null || m.hitboxes.Count == 0 || !WhiteMove(f.move) || f.charId == "echo") return; // (his moves send out arcs of their own)
            int start = int.MaxValue;
            foreach (var hb in m.hitboxes) if (!hb.isGrab) start = Mathf.Min(start, hb.start);
            if (f.stateFrame != start) return;
            float x = 0, y = 0, r = 0, far = -1;
            foreach (var hb in m.hitboxes) // the one that reaches furthest from his middle
            {
                if (hb.isGrab || hb.start != start) continue;
                float d = new Vector2((float)hb.x, (float)hb.y - h * 0.5f).magnitude;
                if (d <= far) continue;
                far = d; x = (float)hb.x; y = (float)hb.y; r = (float)hb.r;
            }
            if (far < 0 || CombatFeel.SwingSpan(f.port) > Mathf.Max(h * 1.1f, r * 2.5f)) return;
            int s = f.facing < 0 ? -1 : 1;
            bool jab = f.move.StartsWith("jab");
            var own = HitFx.Resolve(f.charId, f.move)?.trailOwn == true && AnimeLooks.TryGetValue(f.charId, out var look) ? look : null; // (Scourge's swings are his own yellow: hitfx.json trailOwn)
            if (far < r * 0.6f)
            {
                WhiteArc((float)f.x + x * s, (float)f.y + y, 0, 80, 0.2f, r * 1.05f, r * 1.2f, 11, 0, 0, s * -230, own: own);
                return;
            }
            float deg = Mathf.Atan2(y - h * 0.5f, x * s) * Mathf.Rad2Deg, size = r * (jab ? 1.35f : 1.8f);
            var o = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
            WhiteArc((float)f.x + x * s - o.x * size * 0.55f, (float)f.y + y - o.y * size * 0.55f, deg, 62, 0.2f, size * 0.8f, size, jab ? 7 : 10, r * 0.5f, 0, s * -36, own: own);
        }

        static readonly Dictionary<(int, bool), Mesh> whiteArcs = new Dictionary<(int, bool), Mesh>();
        static Mesh WhiteArcMesh(int half, bool ccw)
        {
            if (whiteArcs.TryGetValue((half, ccw), out var had) && had != null) return had;
            var v = new List<Vector3>();
            var uv = new List<Vector4>();
            var t = new List<int>();
            int n = Mathf.Max(12, half / 3);
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = Mathf.Lerp(-half, half, ccw ? u : 1 - u) * Mathf.Deg2Rad;
                // thin at the tail, fattest near its head, then a point (a ring: even all round, a little uneven)
                float w = half >= 180 ? 0.07f * (0.75f + 0.25f * Mathf.Sin(a * 3)) : 0.17f * (u < 0.8f ? Mathf.Pow(u / 0.8f, 1.2f) : Mathf.Sqrt((1 - u) / 0.2f));
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                foreach (var (r, k) in new[] { (1 - w * 1.4f, 0f), (1 - w * 0.25f, 1f), (1f, 0.75f) }) { var q = d * r; v.Add(q); uv.Add(new Vector4(k, u, q.x, q.y)); }
                if (i == 0) continue;
                int b0 = (i - 1) * 3, b1 = i * 3;
                t.AddRange(new[] { b0, b1, b0 + 1, b0 + 1, b1, b1 + 1, b0 + 1, b1 + 1, b0 + 2, b0 + 2, b1 + 1, b1 + 2 });
            }
            var m = new Mesh { name = "white arc" };
            Cel(m, v, uv, t);
            return whiteArcs[(half, ccw)] = m;
        }

        // A blaster going off (Koko's): a hard-edged star at the muzzle and tongues of flame out of it. Not a hit: his gun fired.
        void CelMuzzle(float x, float y, float deg, float r)
        {
            var l = AnimeLooks["duddud"];
            CelShard(Shp.Flame, x, y, deg, 0, r * 0.25f, r * 1.7f, 1.15f, l.shard, l.shardHot, l.hot, 9, -3f);
            for (int i = -1; i <= 1; i += 2) CelShard(Shp.Flame, x, y, deg + i * 27, 0, r * 0.2f, r * 0.95f, 1, l.shard, l.shardHot, l.hot, 7, -2.95f);
            CelFlash(x, y, r * 0.42f, l, 5);
        }
    }
}
