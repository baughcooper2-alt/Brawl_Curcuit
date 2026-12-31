// =============================================================================
// EffectsView.Finn.cs - Finn's water, drawn from the sim's state and events (Sim/Engine/Finn.cs):
//   * his puddles: a moving pool with a foam edge, spreading as it lands and drying up at the end
//   * jets out of his mouth and gills, splashes, rings, geysers, the whirlpool's funnel
//   * the wave he rides (and the one that goes on without him: ProjectilesView draws it with the same mesh)
//   * the bubbles of his emotes, spray off his feet when he runs through his own water
// Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Render;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        public static readonly Color Sea = new Color(0.10f, 0.56f, 1f), SeaPale = new Color(0.62f, 0.93f, 1f), SeaDeep = new Color(0.03f, 0.22f, 0.78f), SeaFoam = new Color(0.92f, 0.99f, 1f);

        static Shader seaShader;
        static Mesh spoutMesh, geyserMesh, waveMesh, funnelMesh, poolMesh;
        static readonly int SeaFade = Shader.PropertyToID("_Fade"), SeaFrom = Shader.PropertyToID("_From"), SeaTo = Shader.PropertyToID("_To"), SeaT = Shader.PropertyToID("_T");

        public static Material SeaMat(float across, float along, float flow, float round = 0, float crest = 0.86f, float lines = 0.6f, bool disc = false)
        {
            if (seaShader == null) seaShader = Shader.Find("BrawlCircuit/SeaWater");
            var m = new Material(seaShader != null ? seaShader : Shader.Find("Sprites/Default"));
            m.SetVector("_Tile", new Vector4(across, along, 0, 0));
            m.SetVector("_Flow", new Vector4(flow, round, 0, 0));
            m.SetFloat("_Crest", crest);
            m.SetFloat("_Lines", lines);
            m.SetFloat("_Disc", disc ? 1 : 0);
            return m;
        }

        // Rows of points joined into a sheet; uv.x along a row, uv.y from row to row.
        static Mesh SeaSheet(string name, int rows, int cols, System.Func<float, float, Vector3> at)
        {
            var v = new Vector3[(rows + 1) * (cols + 1)];
            var uv = new Vector2[v.Length];
            var t = new List<int>();
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j <= cols; j++)
                {
                    int k = i * (cols + 1) + j;
                    uv[k] = new Vector2(j / (float)cols, i / (float)rows);
                    v[k] = at(uv[k].x, uv[k].y);
                    if (i < rows && j < cols) t.AddRange(new[] { k, k + cols + 1, k + 1, k + 1, k + cols + 1, k + cols + 2 });
                }
            var m = new Mesh { name = name, vertices = v, uv = uv };
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // A jet: from the origin along +x, 1 long, opening from a third of its width to all of it (radius 1 at the end), rounded off
        // (more rows toward its end, where it turns) and a little uneven round, so it reads as water and not as glass.
        static Mesh SpoutMesh()
        {
            if (spoutMesh != null) return spoutMesh;
            spoutMesh = SeaSheet("finn spout", 26, 28, (u, k) =>
            {
                float s = 1 - (1 - k) * (1 - k), a = u * Mathf.PI * 2, cap = Mathf.Clamp01((1 - s) / 0.16f);
                float r = (0.34f + 0.66f * Mathf.Pow(s, 0.7f)) * Mathf.Sqrt(Mathf.Max(0.0004f, 1 - (1 - cap) * (1 - cap))) * Mathf.Min(1, 0.6f + s * 6);
                r *= 1 + 0.07f * Mathf.Sin(a * 3 + s * 9) + 0.04f * Mathf.Sin(a * 5 - s * 14);
                return new Vector3(s, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            });
            AlongX(spoutMesh);
            return spoutMesh;
        }

        // A geyser: the same way round, wide where it leaves the water, then a column that opens at the top and falls back over itself.
        static readonly Vector2[] GeyserLine = { new Vector2(0, 1.25f), new Vector2(0.05f, 0.86f), new Vector2(0.16f, 0.66f), new Vector2(0.40f, 0.58f), new Vector2(0.65f, 0.60f), new Vector2(0.84f, 0.66f), new Vector2(0.94f, 0.80f), new Vector2(0.985f, 1.04f), new Vector2(0.985f, 1.26f), new Vector2(0.95f, 1.42f), new Vector2(0.90f, 1.48f) };
        static Mesh GeyserMesh() => geyserMesh != null ? geyserMesh : (geyserMesh = SeaSheet("finn geyser", 44, 36, (u, k) =>
        {
            float at = k * (GeyserLine.Length - 1), a = u * Mathf.PI * 2;
            int i = Mathf.Min(GeyserLine.Length - 2, (int)at);
            float t = at - i;
            Vector2 p1 = GeyserLine[i], p2 = GeyserLine[i + 1], p0 = i > 0 ? GeyserLine[i - 1] : p1, p3 = i + 2 < GeyserLine.Length ? GeyserLine[i + 2] : p2;
            var p = 0.5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t * t * t);
            float r = p.y * (1 + 0.06f * Mathf.Sin(a * 3 + k * 11) + (0.03f + 0.09f * k * k) * Mathf.Sin(a * 6 + 1.3f)), drop = k > 0.75f ? (k - 0.75f) * 0.16f * (0.5f + 0.5f * Mathf.Sin(a * 6 + 0.4f)) : 0;
            return new Vector3(p.x - drop, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }));

        // uv.y: how far along x, however the rows are spread.
        static void AlongX(Mesh m)
        {
            var v = m.vertices;
            var uv = m.uv;
            for (int i = 0; i < v.Length; i++) uv[i].y = v[i].x;
            m.uv = uv;
        }

        // The wave: going +x, standing on the floor, 1 high at its crest, curling over in front of whoever's on it; 2 wide (z), lower at its ends.
        public static Mesh WaveMesh() => waveMesh != null ? waveMesh : (waveMesh = SeaSheet("finn wave", 26, 18, (u, s) =>
        {
            float z = u * 2 - 1, side = Mathf.Sqrt(Mathf.Clamp01(1 - z * z * 0.86f));
            Vector2 p;
            if (s < 0.55f) // up its back
            {
                float k = s / 0.55f;
                p = new Vector2(-1.55f + 1.85f * k, 0.86f * Mathf.Pow(k, 1.7f));
            }
            else // over the top and round
            {
                float k = (s - 0.55f) / 0.45f, a = Mathf.Lerp(118, -95, k) * Mathf.Deg2Rad, r = Mathf.Lerp(0.42f, 0.24f, k);
                p = new Vector2(0.50f + Mathf.Cos(a) * r, 0.49f + Mathf.Sin(a) * r);
            }
            return new Vector3(p.x - 0.35f * z * z, p.y * side, z * 1.1f);
        }));

        // A whirlpool: 1 high, from a narrow foot to a mouth of radius 1.
        static Mesh FunnelMesh() => funnelMesh != null ? funnelMesh : (funnelMesh = SeaSheet("finn funnel", 18, 40, (u, s) =>
        {
            float a = u * Mathf.PI * 2, r = 0.42f + 0.58f * s * s;
            return new Vector3(Mathf.Cos(a) * r, s + 0.05f * Mathf.Sin(a * 3) * s, Mathf.Sin(a) * r);
        }));

        // Flat on the floor, 2 x 2, for the puddle's own drawing in the shader.
        static Mesh PoolMesh() => poolMesh != null ? poolMesh : (poolMesh = SeaSheet("finn pool", 1, 1, (u, s) => new Vector3(u * 2 - 1, 0, s * 2 - 1)));

        static float SeaClock => PostFx.reducedMotion ? Time.time * 0.4f : Time.time;

        // A piece of water that lives `life` frames.
        void SeaFx(Mesh mesh, Material mat, float life, System.Action<Fx, float> update)
        {
            var go = new GameObject("finn water");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            live.Add(new Fx { go = go, mat = mat, life = life, update = (fx, t) => { mat.SetFloat(SeaT, SeaClock); update(fx, t); } });
        }

        // Water out of him from (x, y) along `dir`: it shoots out to `length`, thick as `width`, and runs out from behind.
        void SeaJet(float x, float y, Vector2 dir, float length, float width, float life)
        {
            var mat = SeaMat(5, 2.4f, 7, 0.4f, 0.90f, 0.75f);
            float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            SeaFx(SpoutMesh(), mat, life, (fx, t) =>
            {
                float outTo = Mathf.Min(1, t / 0.22f), gone = Mathf.Clamp01((t - 0.42f) / 0.58f);
                fx.go.transform.localPosition = new Vector3(x, y, -2.2f);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, deg);
                fx.go.transform.localScale = new Vector3(length * (0.35f + 0.65f * outTo) * (1 + 0.12f * gone), width * (0.7f + 0.3f * outTo), width * 0.8f);
                mat.SetFloat(SeaFrom, gone * 1.15f - 0.12f);
            });
            Droplets(x + dir.x * length * 0.3f, y + dir.y * length * 0.3f, SeaPale, lowFx ? 4 : 9, dir, 0.40f, 0.15f * length, 0.16f * width + 0.4f, 20);
            Later(4, () => SeaSpray(x + dir.x * length, y + dir.y * length, width * 0.9f, dir));
        }

        // Where it hits: white water and drops.
        void SeaSpray(float x, float y, float size, Vector2 dir)
        {
            int n = lowFx ? 4 : 8;
            for (int i = 0; i < n; i++)
            {
                var d = Turn(dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.up, Random.Range(-75f, 75f)) * size * Random.Range(0.05f, 0.13f);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + Random.Range(-0.3f, 0.3f) * size, y + Random.Range(-0.3f, 0.3f) * size, -3), vel = new Vector3(d.x, d.y, 0), drag = 0.86f,
                    size = size * Random.Range(0.18f, 0.34f), grow = 0.7f, life = Random.Range(11f, 19f), erodeFrom = 0.15f,
                    lit0 = Color.white, lit1 = SeaFoam, shade0 = SeaPale, shade1 = SeaPale, spin = Random.Range(-0.05f, 0.05f),
                });
            }
            Droplets(x, y, SeaPale, lowFx ? 3 : 7, dir.sqrMagnitude > 0.01f ? dir : Vector2.up, 1.0f, size * 0.22f, size * 0.09f + 0.5f, 22);
        }

        // Something heavy into water: a crown of it up off the floor.
        void SeaSplash(float x, float y, float v)
        {
            var mat = SeaMat(9, 1.2f, 3, 0, 0.72f, 0.5f);
            SeaFx(FunnelMesh(), mat, 17, (fx, t) =>
            {
                float up = Mathf.Sin(Mathf.Min(1, t * 1.15f) * Mathf.PI * 0.5f), r = (4 + 8 * Mathf.Sqrt(t)) * v;
                fx.go.transform.localPosition = new Vector3(x, y, -0.5f);
                fx.go.transform.localScale = new Vector3(r, Mathf.Max(0.05f, 8.5f * v * up * (1 - t * t)), r * 0.7f);
                mat.SetFloat(SeaFrom, t * 1.05f - 0.25f);
            });
            SeaFlat(x, y, 9 * v, 15);
            Droplets(x, y + 1, SeaPale, lowFx ? 5 : 12, Vector2.up, 0.85f, 1.9f * Mathf.Sqrt(v), 1.3f * v, 28);
            for (int s = -1; s <= 1; s += 2) SeaSpray(x + s * 4 * v, y + 1, 5 * v, new Vector2(s, 0.7f));
        }

        // Water swept round him, low along the floor (his down smash): a bowl of it, turning as fast as he does.
        void SeaSwirl(float x, float y, float size, float dir, float life)
        {
            var mat = SeaMat(7, 1.1f, 1, -5 * dir, 0.74f, 0.6f);
            SeaFx(FunnelMesh(), mat, life, (fx, t) =>
            {
                float r = size * (0.45f + 0.55f * Mathf.Sqrt(t));
                fx.go.transform.localPosition = new Vector3(x, y - 0.3f, -0.2f);
                fx.go.transform.localRotation = Quaternion.Euler(0, -dir * t * life * 17, 0);
                fx.go.transform.localScale = new Vector3(r, Mathf.Max(0.05f, size * 0.30f * (1 - t * t)), r * 0.72f);
                mat.SetFloat(SeaFrom, t * 1.1f - 0.3f);
            });
        }

        // A ring of foam running out over the floor.
        void SeaFlat(float x, float y, float size, float life)
        {
            ShockRing(x, y + 0.3f, size * 1.9f, life, SeaFoam, true, false);
            ShockRing(x, y + 0.3f, size * 1.4f, life * 0.8f, Sea, true, false);
        }

        // A column of water straight up out of the floor, `high` and `wide`.
        void SeaGeyser(float x, float y, float high, float wide, float life)
        {
            for (int k = 0; k < 2; k++)
            {
                float w = wide * (k == 0 ? 1 : 0.62f), h = high * (k == 0 ? 0.80f : 1), z = k == 0 ? 0.4f : -1.4f;
                var mat = SeaMat(6, 3, 6, 0.3f, 0.88f, 0.7f);
                SeaFx(GeyserMesh(), mat, life, (fx, t) =>
                {
                    float up = 1 - Mathf.Pow(1 - Mathf.Min(1, t * 3.4f), 3), gone = Mathf.Clamp01((t - 0.5f) * 2);
                    fx.go.transform.localPosition = new Vector3(x, y - 1, z);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    fx.go.transform.localScale = new Vector3(Mathf.Max(0.1f, h * up), w * (0.75f + 0.25f * Mathf.Sin(t * 9)), w * 0.8f);
                    mat.SetFloat(SeaFrom, gone * 1.15f - 0.12f);
                });
            }
            SeaSplash(x, y, wide * 0.16f);
            Later(life * 0.25f, () => { SeaSpray(x, y + high * 0.9f, wide * 1.3f, Vector2.up); Droplets(x, y + high * 0.85f, SeaPale, lowFx ? 6 : 14, Vector2.up, 1.3f, 2.2f, 1.5f, 34); });
            shakeRequest = Mathf.Max(shakeRequest, wide * 0.22f);
        }

        // ...in a colour of its own, faint enough to see through (the currents in the dark of his ultimate).
        public static void TintSea(Material m, Color c)
        {
            m.SetColor("_Deep", new Color(c.r * 0.10f, c.g * 0.12f, c.b * 0.30f, 0.07f));
            m.SetColor("_Mid", new Color(c.r * 0.30f, c.g * 0.35f, c.b * 0.55f, 0.12f));
            m.SetColor("_Foam", new Color(c.r, c.g, c.b, 0.55f));
        }

        // Moving water for a cutscene's set (BreakerScene.cs): 1 high (or long), sized by its piece.
        public static Material SeaPiece(Transform holder, string kind)
        {
            var mat = kind == "funnel" ? SeaMat(8, 2.6f, 0.8f, -5, 0.93f, 0.6f) : kind == "geyser" ? SeaMat(8, 5, 4.5f, 1.2f, 0.90f, 0.8f) : kind == "spout" ? SeaMat(7, 4, 5, 1.6f, 0.93f, 0.7f) : SeaMat(9, 9, 0.35f, 0.2f, 2, 0.5f);
            mat.SetFloat(SeaFade, kind == "top" ? 0.9f : 0.62f);
            var go = new GameObject("water");
            go.transform.SetParent(holder, false);
            go.AddComponent<MeshFilter>().sharedMesh = kind == "funnel" ? FunnelMesh() : kind == "spout" ? SpoutMesh() : kind == "geyser" ? GeyserMesh() : PoolMesh();
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return mat;
        }

        // --- Bubbles --------------------------------------------------------------------------------------------------
        static Shader bubbleShader;
        public static Material BubbleMat(Color c)
        {
            if (bubbleShader == null) bubbleShader = Shader.Find("BrawlCircuit/Bubble");
            var m = bubbleShader != null ? new Material(bubbleShader) : Mats.Unlit(new Color(c.r, c.g, c.b, 0.3f));
            m.SetColor("_Color", new Color(c.r, c.g, c.b, 0.30f));
            m.SetFloat("_RimPower", 1.7f);
            return m;
        }

        // Small ones drifting up.
        void SeaBubbles(float x, float y, int n, float spread, float size, float z = -3)
        {
            if (lowFx) n = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                float px = x + Random.Range(-spread, spread), py = y + Random.Range(-0.3f, 0.6f) * spread, s = size * Random.Range(0.5f, 1.2f), ph = Random.value * 6.28f, rise = Random.Range(8f, 16f), lf = Random.Range(26f, 48f);
                var mat = BubbleMat(SeaPale);
                var go = Mats.Primitive(PrimitiveType.Sphere, root, mat);
                live.Add(new Fx { go = go, mat = mat, life = lf, update = (fx, t) =>
                {
                    fx.go.transform.localPosition = new Vector3(px + Mathf.Sin(ph + t * 8) * 0.8f, py + rise * t, z);
                    fx.go.transform.localScale = Vector3.one * s * Mathf.Min(1, t * 6) * (t > 0.93f ? 1.3f : 1);
                } });
            }
        }

        public void SeaPop(float x, float y, float r)
        {
            Ring(x, y, SeaPale, r * 1.6f, 9);
            SeaSpray(x, y, r * 1.2f, Vector2.zero);
            Droplets(x, y, SeaPale, lowFx ? 5 : 11, Vector2.up, Mathf.PI, 0.9f + r * 0.13f, 0.5f + r * 0.09f, 20);
            StarBurst(x, y, SeaFoam, r * 1.1f, 7);
        }

        // --- What his moves ask for -----------------------------------------------------------------------------------
        bool FinnEvent(SimWorld w, SimEvent e)
        {
            if (e.type == "explode" && (e.id == "bubbleSplash" || e.id == "whirlBlast")) // his bubbles, his whirlpool: water, no fire
            {
                float big = Mathf.Max(6, (float)e.r);
                SeaPop((float)e.x, (float)e.y, big * 0.9f);
                Ring((float)e.x, (float)e.y, Sea, big * 1.7f, 14);
                SeaSplash((float)e.x, (float)e.y - big * 0.45f, big * 0.11f);
                shakeRequest = Mathf.Max(shakeRequest, big * 0.16f);
                return true;
            }
            if (!e.type.StartsWith("fin") && !(e.type == "puddle" && e.id == SimWorld.Pool) && !(e.type == "spill" && e.id == SimWorld.Pool)) return false;
            float x = (float)e.x, y = (float)e.y, fx = x + (float)e.dx, fy = y + (float)e.dy, v = Mathf.Max(0.4f, (float)e.r);
            var f = FxFighter(e.port);
            float dir = Mathf.Abs((float)e.dx) > 0.5f ? Mathf.Sign((float)e.dx) : f != null ? f.facing : 1;
            switch (e.type)
            {
                case "puddle": SeaFlat(x, y, 4 + (float)e.level * 0.5f, 14); SeaSpray(x, y + 0.6f, 3.5f, Vector2.up); return true;
                case "spill": return true;
                case "finWet": SeaSpray(x, y + 0.6f, 4, new Vector2(-dir, 0.6f)); return true;
                case "finSplash": SeaSplash(fx, fy, v); shakeRequest = Mathf.Max(shakeRequest, 1.4f * v); return true;
                case "finSquirt": SeaJet(x + dir * 9, y + 5.5f, new Vector2(dir, -0.20f).normalized, 17 * v, 3.0f * v, 17); return true;
                case "finBlast":
                    SeaJet(x + dir * 11, fy, new Vector2(dir, 0), 34, 7.5f, 27);
                    SeaJet(x + dir * 11, fy, new Vector2(dir, 0.02f), 40, 4.2f, 22);
                    Flash(x + dir * 14, fy, SeaPale, 14, 8, 0.6f);
                    SeaSpray(x + dir * 12, fy, 9, new Vector2(-dir, 0.4f));
                    shakeRequest = Mathf.Max(shakeRequest, 3.2f);
                    return true;
                case "finTwin": // up out of both gills, meeting over his head
                    for (int s = -1; s <= 1; s += 2) SeaJet(x + s * 8.5f * v, fy - 2, Turn(Vector2.up, s * 17), 29 * v, 4.4f * v, 28);
                    Later(5, () => { SeaPop(x, fy + 25 * v, 9 * v); SeaSpray(x, fy + 27 * v, 11 * v, Vector2.up); });
                    shakeRequest = Mathf.Max(shakeRequest, 2.6f);
                    return true;
                case "finRing":
                    SeaSwirl(x, y, 17 * v, dir, 22);
                    for (int s = -1; s <= 1; s += 2) SeaSpray(x + s * 15 * v, y + 2, 5 * v, new Vector2(s, 0.5f));
                    SeaFlat(x, y, 15 * v, 18);
                    return true;
                case "finBurst": SeaPop(fx, fy, 10 * v); Ring(fx, fy, Sea, 17 * v, 13); return true;
                case "finJetUp": SeaJet(fx, fy, Turn(Vector2.up, -dir * 9), 21 * v, 4.4f * v, 20); return true;
                case "finPop": SeaPop(fx, fy, 6 * v); return true;
                case "finFountain":
                    SeaJet(fx, fy, Turn(Vector2.up, -dir * 4), 26 * v, 3.6f * v, 30);
                    Later(7, () => Droplets(fx, fy + 24, SeaPale, lowFx ? 6 : 16, Vector2.up, 1.2f, 1.6f, 1.4f, 40));
                    return true;
                case "finSneeze": SeaJet(fx - dir * 2, fy, new Vector2(dir, -0.12f).normalized, 13 * v, 4 * v, 13); SeaBubbles(fx + dir * 8, fy, 5, 4, 1.6f); return true;
                case "finInhale": return true; // (FinnLoops, for as long as it goes on)
                case "finSpit": SeaJet(fx - dir * 3, fy, new Vector2(dir, 0.04f), 12 * v, 3.2f * v, 13); return true;
                case "finSlam": SeaSplash(fx, fy, 1.5f * v); SeaFlat(fx, fy, 22 * v, 20); shakeRequest = Mathf.Max(shakeRequest, 3.6f * v); return true;
                case "finWhirl": Whirl(w, e.port); return true;
                case "finCall": // his yell: rings of light off him, and the sea answering
                    for (int i = 0; i < 4; i++) { float s = 14 + i * 9; Later(i * 5, () => Ring(fx, fy, i % 2 == 0 ? Sea : SeaPale, s * v, 16)); }
                    Droplets(fx, fy - 8, SeaPale, lowFx ? 6 : 16, Vector2.up, 1.4f, 1.6f, 1.5f, 34);
                    shakeRequest = Mathf.Max(shakeRequest, 2.4f);
                    return true;
                case "finBite": // the last bite of his ultimate going off: light in every direction, and the sea that came with it
                    for (int i = 0; i < 4; i++) { float s = 26 + i * 16; Later(i * 4, () => Ring(fx, fy, i % 2 == 0 ? Color.white : Sea, s * v, 18)); }
                    Droplets(fx, fy, SeaPale, lowFx ? 10 : 30, Vector2.up, 3.1f, 3.4f, 2.0f, 44);
                    shakeRequest = Mathf.Max(shakeRequest, 6);
                    return true;
                case "finGeyser": SeaGeyser(fx, fy, 38 * v, 9 * v, 40); return true;
                case "finGulp": Ring(x, y, SeaPale, 8, 10); SeaBubbles(x, y, 6, 4, 1.6f); return true;
                case "finHop": SeaSplash(x, y, 0.9f); return true;
                case "finBreak": SeaSplash(x, y, 1.6f); SeaSpray(x, y + 5, 11, new Vector2(-dir, 0.7f)); shakeRequest = Mathf.Max(shakeRequest, 2.4f); return true;
                case "finTauntBubble": TauntBubble(e.port, fx - x, fy - y); return true;
                case "finRainbow": return true; // (his spots: FighterView.Finn.cs)
            }
            return false;
        }

        // Somebody shot out of his mouth, n frames ago: a blast of water with them, then it streams off them as they fly.
        void SpitOut(SimWorld w, Fighter f, int n, float x, float y, float dir)
        {
            if (n < 1 || n > 15) return;
            if (n == 1)
            {
                var d = f.move == "fthrow" ? new Vector2(dir, 0.10f) : f.move == "dthrow" ? new Vector2(dir * 0.75f, -0.65f) : new Vector2(dir * 0.12f, 1);
                d.Normalize();
                float mx = x + dir * (f.move == "fthrow" || f.move == "dthrow" ? 11 : 6), my = y + (f.move == "fthrow" ? 7.5f : f.move == "dthrow" ? 5.5f : 15);
                SeaJet(mx - d.x * 3, my - d.y * 3, d, f.move == "dthrow" ? 11 : 20, 5.5f, 12);
                SeaPop(mx, my, 6);
                Flash(mx, my, SeaPale, 17, 7, 0.75f);
                Ring(mx + d.x * 4, my + d.y * 4, SeaPale, 15, 12);
                SeaSpray(mx + d.x * 2, my + d.y * 2, 6.5f, d);
                for (int i = -2; i <= 2; i++) { var s = Turn(d, i * 21); Streak(mx + s.x * 6, my + s.y * 6, s, 17 - Mathf.Abs(i) * 3, 1.1f, SeaPale, 11); }
                shakeRequest = Mathf.Max(shakeRequest, 3.6f);
            }
            if (n < 4 || n % 3 != 0) return;
            foreach (var v in w.fighters)
            {
                if (v == f || v.state != FState.THROWN || Mathf.Abs((float)(v.x - f.x)) > 45) continue;
                var back = new Vector2(-(float)(v.x - v.prevX), -(float)(v.y - v.prevY));
                float vy = (float)(v.y + GameData.Character(v).height * 0.45);
                SeaSpray((float)v.x + back.x * 2, vy + back.y * 2, 3.4f, back);
                Droplets((float)v.x, vy, SeaPale, lowFx ? 2 : 5, back.sqrMagnitude > 0.01f ? back.normalized : Vector2.up, 0.7f, 0.9f, 1.2f, 26);
            }
        }

        // The bubble he blows, watches, chases and at last pops on his nose.
        void TauntBubble(int port, float dx, float dy)
        {
            var mat = BubbleMat(new Color(0.7f, 0.95f, 1f));
            var go = Mats.Primitive(PrimitiveType.Sphere, root, mat);
            Fx self = null;
            bool popped = false;
            float bx = 0, by = 0;
            self = new Fx { go = go, mat = mat, life = 118, update = (fx, t) =>
            {
                var f = FxFighter(port);
                float fr = t * 118;
                if (f == null || f.move != "tauntUp") { if (!popped && bx != 0) { popped = true; SeaPop(bx, by, 3); } fx.go.SetActive(false); return; }
                float grow = Mathf.SmoothStep(0, 1, fr / 20), hop = Mathf.Abs(Mathf.Sin(fr * 0.098f)) * 2.2f;
                bx = (float)f.x + f.facing * (Mathf.Abs(dx) + 1.5f * Mathf.Sin(fr * 0.05f));
                by = (float)f.y + dy + 6 * Mathf.SmoothStep(0, 1, (fr - 16) / 22) + hop - Mathf.Max(0, fr - 100) * 0.35f;
                fx.go.transform.localPosition = new Vector3(bx, by, -2);
                float wob = 0.05f * Mathf.Sin(fr * 0.5f);
                fx.go.transform.localScale = new Vector3(1 + wob, 1 - wob, 1) * 6.4f * grow;
                if (fr > 116.5f && !popped) { popped = true; SeaPop(bx, by, 4); fx.go.SetActive(false); }
            } };
            live.Add(self);
        }

        // His second Power: round and round him, higher and wider, till he goes up through the middle of it.
        void Whirl(SimWorld w, int port)
        {
            const float Life = 104;
            for (int k = 0; k < 3; k++)
            {
                float wide = 21 - 5 * k, tall = 25 + 5 * k, spin = 5.5f + 2.5f * k;
                var mat = SeaMat(8, 2.2f, 0.9f, -spin * 0.8f, 0.90f, 0.62f);
                mat.SetFloat(SeaFade, k == 0 ? 0.62f : 0.5f);
                SeaFx(FunnelMesh(), mat, Life, (fx, t) =>
                {
                    var f = FxFighter(port);
                    if (f == null || f.move != "super2") { mat.SetFloat(SeaFade, 0); return; }
                    float up = Mathf.SmoothStep(0, 1, t * 1.9f), end = Mathf.Clamp01((t - 0.86f) / 0.14f);
                    fx.go.transform.localPosition = new Vector3((float)f.x, (float)f.y - 0.5f - end * 6, 0);
                    fx.go.transform.localRotation = Quaternion.Euler(Mathf.Sin(t * 21) * 2.5f, t * Life * spin * 1.6f, Mathf.Cos(t * 17) * 2.5f);
                    fx.go.transform.localScale = new Vector3(wide * (0.35f + 0.65f * up), Mathf.Max(0.1f, tall * up * (1 - 0.6f * end)), wide * 0.75f * (0.35f + 0.65f * up));
                    if (end > 0) mat.SetFloat(SeaFade, 0.55f * (1 - end));
                });
            }
        }

        // --- What goes on while he's doing something --------------------------------------------------------------------
        class FinnPool { public GameObject go; public Material mat; public float age, w; }
        readonly Dictionary<int, FinnPool> finnPools = new Dictionary<int, FinnPool>();
        readonly Dictionary<int, (GameObject go, Material mat, float up)> finnWaves = new Dictionary<int, (GameObject, Material, float)>();

        void FinnLoops(SimWorld w)
        {
            List<int> gone = null;
            foreach (var kv in finnPools) if (w.puddles.Find(p => p.uid == kv.Key) == null) (gone ??= new List<int>()).Add(kv.Key);
            if (gone != null) foreach (int uid in gone) { Object.Destroy(finnPools[uid].go); Object.Destroy(finnPools[uid].mat); finnPools.Remove(uid); }
            foreach (var p in w.puddles)
            {
                if (p.kind != SimWorld.Pool) continue;
                if (!finnPools.TryGetValue(p.uid, out var q))
                {
                    q = new FinnPool { mat = SeaMat(1, 1, 1, 0, 0.9f, 0.7f, true), go = new GameObject("finn puddle"), w = (float)p.w };
                    q.go.transform.SetParent(root, false);
                    q.go.AddComponent<MeshFilter>().sharedMesh = PoolMesh();
                    q.go.AddComponent<MeshRenderer>().sharedMaterial = q.mat;
                    finnPools[p.uid] = q;
                }
                q.age++;
                float spread = 1 - Mathf.Pow(1 - Mathf.Min(1, q.age / 14f), 3), dry = Mathf.Clamp01(p.life / 50f);
                q.go.transform.localPosition = new Vector3((float)p.x, (float)p.y + 0.16f, 0);
                q.go.transform.localScale = new Vector3((float)p.w * 1.08f * (0.3f + 0.7f * spread) * (0.6f + 0.4f * dry), 1, Mathf.Min(11, (float)p.w * 0.8f + 2.5f) * (0.3f + 0.7f * spread) * (0.6f + 0.4f * dry));
                q.mat.SetFloat(SeaT, SeaClock + p.uid * 1.7f);
                q.mat.SetFloat(SeaFade, 0.9f * Mathf.Min(1, dry * 2));
            }
            foreach (var f in w.fighters)
            {
                var def = GameData.Character(f);
                if (def?.finn == null) continue;
                float x = (float)f.x, y = (float)f.y, dir = f.facing;
                DrawTide(w, f);
                bool on = f.IsActive && f.surfing;
                if (on || finnWaves.ContainsKey(f.port))
                {
                    if (!finnWaves.TryGetValue(f.port, out var q))
                    {
                        var go = new GameObject("finn wave P" + (f.port + 1));
                        go.transform.SetParent(root, false);
                        q = (go, SeaMat(4, 4, 1.6f, 0, 0.90f, 0.55f), 0);
                        go.AddComponent<MeshFilter>().sharedMesh = WaveMesh();
                        go.AddComponent<MeshRenderer>().sharedMaterial = q.mat;
                    }
                    q.up = on ? Mathf.MoveTowards(q.up, 1, 0.14f) : 0;
                    q.go.SetActive(on);
                    q.mat.SetFloat(SeaT, SeaClock);
                    PoseWave(q.go.transform, x + dir * 1.5f, y, dir, 9.5f * q.up, w.frame);
                    finnWaves[f.port] = q;
                }
                if (!f.IsActive || f.hitlag > 0) continue;
                if (on && w.frame % 3 == 0) { SeaSpray(x + dir * 9, y + 4, 4.5f, new Vector2(-dir * 0.4f, 1)); SeaSpray(x - dir * 13, y + 0.5f, 3.4f, new Vector2(-dir, 0.5f)); }
                // through his own water at a run: it flies up behind him
                if (f.swift > 0 && f.grounded && (f.state == FState.RUN || f.state == FState.DASH) && w.frame % 4 == 0) SeaSpray(x - dir * 6, y + 0.4f, 3.6f, new Vector2(-dir, 0.8f));
                if (f.state == FState.GRAB_HOLD && w.frame % 14 == 0) Droplets(x + dir * 12, y + 5, SeaPale, 2, Vector2.down, 0.5f, 0.5f, 0.9f, 22); // (his mouth's too full)
                if (f.state == FState.THROW && f.move != null && def.Move(f.move) is MoveDef tm && tm.victimHide) SpitOut(w, f, f.stateFrame - tm.victimHideTo, x, y, dir);
                if (f.state != FState.SPECIAL && f.state != FState.ATTACK) continue;
                if (f.move == def.finn.inhale.move && f.stateFrame >= def.finn.inhale.from && w.frame % 2 == 0) Suck(x + dir * 9, y + (float)def.finn.inhale.y, dir);
                if (f.move == "uspecial" && f.stateFrame >= 12 && f.stateFrame < 38 && w.frame % 2 == 0) { SeaSpray(x, y + 1, 5, Vector2.down); Droplets(x, y + 2, SeaPale, 3, Vector2.down, 0.35f, 1.6f, 1.3f, 20); }
                if (f.move == "dspecial" && f.stateFrame > 16 && w.frame % 2 == 0) Streak(x + Random.Range(-7f, 7f), y + 9, Vector2.up, 9, 0.8f, SeaPale, 8);
                if (f.move == "tauntDown" && f.stateFrame > 56 && f.stateFrame < 168 && w.frame % 27 == 0) SeaBubbles(x + dir * 9, y + 5, 1, 0.5f, 2.6f);
                if (f.move == "super2" && f.stateFrame > 16 && f.stateFrame < 112 && w.frame % 4 == 0)
                {
                    float a = w.frame * 0.4f;
                    SeaSpray(x + Mathf.Cos(a) * 19, y + 2 + Random.value * 18, 4, new Vector2(-Mathf.Sin(a), 0.4f));
                }
            }
        }

        // The wave of his ultimate: up out of nothing behind him, across the stage, and over its end, where it sinks and thins away.
        readonly Dictionary<int, (GameObject go, Material mat, Material mat2)> finnTides = new Dictionary<int, (GameObject, Material, Material)>();
        void DrawTide(SimWorld w, Fighter f)
        {
            bool on = f.tide > 0;
            if (!on && !finnTides.ContainsKey(f.port)) return;
            if (!finnTides.TryGetValue(f.port, out var q))
            {
                q = (new GameObject("finn tide P" + (f.port + 1)), SeaMat(9, 6, 2.6f, 0, 0.88f, 0.65f), SeaMat(7, 5, 1.8f, 0, 0.90f, 0.5f));
                q.go.transform.SetParent(root, false);
                for (int i = 0; i < 2; i++) // one, and another close behind it
                {
                    var g = new GameObject("wave");
                    g.transform.SetParent(q.go.transform, false);
                    g.AddComponent<MeshFilter>().sharedMesh = WaveMesh();
                    g.AddComponent<MeshRenderer>().sharedMaterial = i == 0 ? q.mat : q.mat2;
                }
                finnTides[f.port] = q;
            }
            q.go.SetActive(on);
            if (!on) return;
            float x = (float)f.tideX, y = (float)f.tideY, dir = f.tideDir;
            float up = Mathf.SmoothStep(0, 1, f.tide / 18f), gone = Mathf.Clamp01(f.tideOut / (float)SimWorld.TideGone), high = 33 * up * (1 - 0.80f * Mathf.Pow(gone, 1.3f));
            float sink = 26 * gone * gone;
            PoseWave(q.go.transform.GetChild(0), x - dir * 6, y - sink, dir, high, w.frame);
            PoseWave(q.go.transform.GetChild(1), x - dir * 24, y - sink - 1, dir, high * 0.72f, w.frame + 9);
            foreach (var m in new[] { q.mat, q.mat2 })
            {
                m.SetFloat(SeaT, SeaClock);
                m.SetFloat(SeaFade, 0.95f * (1 - gone * gone));
                m.SetFloat(SeaFrom, gone * 0.9f - 0.12f);
            }
            if (w.breakerBy >= 0) return;
            if (w.frame % 3 == 0 && gone < 0.7f)
            {
                SeaSpray(x + dir * high * 0.45f, y - sink + high * 0.92f, 8 * (1 - gone), new Vector2(dir, 0.7f));
                SeaSpray(x + dir * high * 0.30f, y - sink + 1.5f, 7 * (1 - gone), new Vector2(dir, 0.5f));
            }
            if (f.tideOut == 1) { SeaSplash((float)f.tideEdge, y, 2.2f); shakeRequest = Mathf.Max(shakeRequest, 3); } // (over the end)
            if (f.tideOut == 0) shakeRequest = Mathf.Max(shakeRequest, 0.7f);
        }

        public static void PoseWave(Transform t, float x, float y, float dir, float high, int frame)
        {
            t.localPosition = new Vector3(x, y - 0.3f, 0.5f);
            t.localRotation = Quaternion.Euler(0, dir > 0 ? 0 : 180, 0);
            float bob = PostFx.reducedMotion ? 1 : 1 + 0.05f * Mathf.Sin(frame * 0.33f);
            t.localScale = new Vector3(high * 1.05f, Mathf.Max(0.05f, high * bob), high * 0.95f);
        }

        // Everything in front of him on its way into his mouth.
        void Suck(float x, float y, float dir)
        {
            for (int i = 0; i < 2; i++)
            {
                float far = Random.Range(11f, 24f), off = Random.Range(-0.55f, 0.55f) * far, lf = Random.Range(9f, 14f);
                MeshFx(StreakMesh(), SeaPale, true, lf, (fx, t) =>
                {
                    float u = 1 - t * t, px = x + dir * far * u, py = y + off * u * u;
                    fx.go.transform.localPosition = new Vector3(px, py, -3);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(off * 2 * u, dir * far) * Mathf.Rad2Deg);
                    fx.go.transform.localScale = new Vector3(5 * (0.4f + u), 0.7f, 1);
                    fx.mat.SetColor("_Color", new Color(SeaPale.r, SeaPale.g, SeaPale.b, Mathf.Min(1, t * 4) * 0.8f));
                });
            }
        }

        void ClearFinn()
        {
            foreach (var q in finnPools.Values) { Object.Destroy(q.go); Object.Destroy(q.mat); }
            finnPools.Clear();
            foreach (var q in finnWaves.Values) { Object.Destroy(q.go); Object.Destroy(q.mat); }
            finnWaves.Clear();
            foreach (var q in finnTides.Values) { Object.Destroy(q.go); Object.Destroy(q.mat); Object.Destroy(q.mat2); }
            finnTides.Clear();
        }
    }
}
