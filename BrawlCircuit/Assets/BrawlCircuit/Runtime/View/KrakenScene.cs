// =============================================================================
// KrakenScene.cs - what Scourge's Final Smash looks like (Sim/Engine/Kraken.cs has the rules):
//   * The sky goes dark: storm cloud rolls in behind the stage, lightning in it. The sea comes up to just under the main floor.
//   * He comes up out of it behind the stage, the size of a cliff: his face fills most of the screen, his shoulders stay under,
//     and his eyes are plain burning yellow.
//   * His tentacles: some always swaying up out of the water round the stage; the one the stick calls down rears over it and comes
//     down along the floor, lies there a moment and slides back.
// The camera holds still on the whole stage, a little lower than usual, looking up at him. Presentation only.
// =============================================================================
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        class KrakenScene
        {
            const float Tall = 1.184f, Waterline = 0.815f;          // his height, and how much of him the sea hides (model metres)
            const float HeadGrows = 1.32f, HeadLifts = 0.080f;      // (he sticks his neck out: the face big over the water, the shoulders not)
            const float Behind = 168, SkyAt = 460, EyeSize = 0.0405f, Up = 17;
            static readonly Color Skin = new Color(0.60f, 0.09f, 0.16f), SkinDark = new Color(0.30f, 0.04f, 0.10f), Under = new Color(0.86f, 0.52f, 0.42f), Glare = new Color(1f, 0.86f, 0.12f);

            readonly EffectsView fx;
            readonly GameObject go, sky, sea, him;
            readonly Material skyMat, seaMat;
            readonly List<Material> skin = new List<Material>(), halos = new List<Material>();
            readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
            readonly GlbClip clip;
            readonly Transform head;
            readonly Quaternion straight = Quaternion.identity;
            readonly float mid, half, top, scale, dist;
            readonly List<Tentacle> idle = new List<Tentacle>();
            readonly Tentacle[] arms = new Tentacle[2];
            readonly int port;
            float age, level = -1e9f, lean, weight, flash, nextFlash = 40, flickers, over;
            Vector2 flashAt = new Vector2(0.4f, 0.75f);

            public bool Done => over > 45;

            public KrakenScene(EffectsView fx, Transform root, SimWorld w, int port)
            {
                this.fx = fx;
                this.port = port;
                var (x1, x2, floor) = w.SolidFloor();
                mid = (float)(x1 + x2) / 2;
                half = Mathf.Max(60, (float)(x2 - x1) / 2);
                top = (float)floor;
                dist = Mathf.Max(200, half * 2.75f);                // (wide enough to see whoever's gone in off either end)
                scale = (dist + Behind) * 0.90f;                    // (the view is 0.69 of that high out there: his face most of it)
                go = new GameObject("Kraken");
                go.transform.SetParent(root, false);

                skyMat = new Material(Shader.Find("BrawlCircuit/Storm"));
                sky = Quad("Storm", skyMat, new Vector3(mid, top + 40, SkyAt), (dist + SkyAt) * 2.1f, (dist + SkyAt) * 1.15f);
                skyMat.SetFloat("_Horizon", 0.42f);

                seaMat = new Material(Shader.Find("BrawlCircuit/Sea"));
                sea = new GameObject("Sea");
                sea.transform.SetParent(go.transform, false);
                sea.AddComponent<MeshFilter>().sharedMesh = Grid(-(dist + SkyAt) * 0.95f, (dist + SkyAt) * 0.95f, -dist * 0.92f, SkyAt - 6);
                sea.AddComponent<MeshRenderer>().sharedMaterial = seaMat;

                him = new GameObject("Him");
                him.transform.SetParent(go.transform, false);
                var def = GameData.Character(w.fighters[port].charId);
                var asset = ModelLibrary.Get("assets/models/" + def.id + ".glb");
                if (asset != null)
                {
                    var body = asset.Instantiate(him.transform);
                    foreach (var t in body.GetComponentsInChildren<Transform>(true))
                    {
                        bones[t.name] = t;
                        bones[t.name.Replace(".", "")] = t;
                    }
                    foreach (var r in body.GetComponentsInChildren<Renderer>(true))
                    {
                        var ms = r.materials;
                        foreach (var m in ms)
                        {
                            BrawlCircuit.Render.Looks.Apply(m, "painted");
                            m.SetFloat("_Dim", 0.74f);
                            m.SetColor("_Rim", new Color(0.22f, 0.30f, 0.42f));
                            skin.Add(m);
                        }
                        r.materials = ms;
                    }
                    clip = asset.Clip("Scourge_Idle");
                    clip?.Apply(bones, 0);
                    // his face square on to the camera, however his head's turned in the clip (and level: straight = how it's put right)
                    if (bones.TryGetValue("head", out head) && bones.TryGetValue("eye.l", out var el) && bones.TryGetValue("eye.r", out var er))
                    {
                        var across = el.position - er.position;
                        him.transform.localRotation = Quaternion.FromToRotation(new Vector3(across.x, 0, across.z).normalized, Vector3.right);
                        across = el.position - er.position;
                        straight = Quaternion.FromToRotation(across.normalized, Vector3.right);
                    }
                    foreach (var side in new[] { ".l", ".r" })
                        if (bones.TryGetValue("eye" + side, out var eye)) BurningEye(eye);
                }
                him.transform.localScale = Vector3.one * scale;

                float[] at = { -1.42f, -1.12f, 1.10f, 1.46f }, back = { 26, 92, 100, 34 }, high = { 74, 118, 126, 66 };
                for (int i = 0; i < at.Length; i++) idle.Add(new Tentacle(go.transform, Skin, SkinDark, Under) { home = new Vector3(mid + at[i] * half, 0, back[i]), high = high[i], phase = i * 1.9f, side = at[i] < 0 ? -1 : 1, girth = i == 1 || i == 2 ? 11 : 8 });
                for (int i = 0; i < 2; i++) arms[i] = new Tentacle(go.transform, Skin, SkinDark, Under) { girth = 11.5f };
                Place(-1e4f, 0);
            }

            // The whites and all: a plain burning ball in each socket, and the glare off it.
            void BurningEye(Transform eye)
            {
                var ball = Mats.Primitive(PrimitiveType.Sphere, eye, Mats.Unlit(Glare));
                ball.transform.localScale = Vector3.one * EyeSize * 2;
                var hot = Mats.Primitive(PrimitiveType.Sphere, eye, Mats.Unlit(new Color(1f, 0.97f, 0.62f)));
                hot.transform.localScale = Vector3.one * EyeSize * 1.6f;
                hot.transform.localPosition = eye.InverseTransformDirection(Vector3.back).normalized * EyeSize * 0.42f;
                var halo = new GameObject("glare");
                halo.transform.SetParent(eye, false);
                halo.AddComponent<MeshFilter>().sharedMesh = GlowDiscMesh();
                var m = Mats.Glow(new Color(1f, 0.72f, 0.05f, 0.5f));
                halo.AddComponent<MeshRenderer>().sharedMaterial = m;
                halos.Add(m);
            }

            GameObject Quad(string name, Material m, Vector3 at, float wide, float high)
            {
                var q = new GameObject(name);
                q.transform.SetParent(go.transform, false);
                q.transform.localPosition = at;
                q.AddComponent<MeshFilter>().sharedMesh = new Mesh
                {
                    vertices = new[] { new Vector3(-wide / 2, -high / 2), new Vector3(wide / 2, -high / 2), new Vector3(wide / 2, high / 2), new Vector3(-wide / 2, high / 2) },
                    uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                    triangles = new[] { 0, 2, 1, 0, 3, 2 },
                };
                q.AddComponent<MeshRenderer>().sharedMaterial = m;
                return q;
            }

            // A flat sheet, finer near the stage.
            static Mesh Grid(float x1, float x2, float z1, float z2)
            {
                const int nx = 150, nz = 120;
                var v = new Vector3[(nx + 1) * (nz + 1)];
                var t = new int[nx * nz * 6];
                int k = 0;
                for (int j = 0; j <= nz; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        float u = i / (float)nx * 2 - 1, f = j / (float)nz;
                        v[j * (nx + 1) + i] = new Vector3((x1 + x2) / 2 + (0.45f * u + 0.55f * u * u * u) * (x2 - x1) / 2, 0, Mathf.Lerp(z1, z2, f * (0.6f + 0.4f * f)));
                        if (i == nx || j == nz) continue;
                        int a = j * (nx + 1) + i, b = a + nx + 1;
                        t[k++] = a; t[k++] = b; t[k++] = b + 1;
                        t[k++] = a; t[k++] = b + 1; t[k++] = a + 1;
                    }
                var m = new Mesh { name = "sea", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, triangles = t };
                m.RecalculateNormals();
                m.bounds = new Bounds(m.bounds.center, m.bounds.size + Vector3.up * 60);
                return m;
            }

            public bool Camera(out Vector3 pose, out float k)
            {
                pose = new Vector3(mid, top + dist * 0.185f, dist);
                k = weight;
                return weight > 0;
            }

            public void Update(SimWorld w, float dtFrames)
            {
                age += dtFrames;
                bool up = w.krakenBy == port;
                if (up) level = (float)w.SeaY();
                else { level -= 6 * dtFrames; over += dtFrames; }
                float come = up ? Mathf.Min(w.krakenAge / (float)SimWorld.KRAKEN_RISE, w.krakenLeft / (float)SimWorld.KRAKEN_SINK) : 1 - over / 45;
                come = Mathf.SmoothStep(0, 1, Mathf.Clamp01(come));
                weight = come;
                Lightning(dtFrames, come);
                float t = age / 60;
                skyMat.SetFloat("_Fade", Mathf.Clamp01(come * 1.35f));
                skyMat.SetFloat("_T", t);
                skyMat.SetVector("_Flash", new Vector4(flashAt.x, flashAt.y, 0.22f, flash));
                seaMat.SetFloat("_T", t);
                seaMat.SetFloat("_Lit", flash);
                Place(level, come);

                bool slapping = up && w.slapAge > 0;
                lean = Mathf.Lerp(lean, slapping ? w.slapSide : 0, 1 - Mathf.Pow(0.92f, dtFrames));
                foreach (var a in idle) a.Sway(level, come, t);
                if (!slapping) { foreach (var a in arms) a.Show(false); return; }
                var (x1, x2, floor) = w.SolidFloor();
                float at = w.slapAge;
                if (w.slapSide != 0)
                {
                    arms[0].Strike(new Vector3((float)(w.slapSide < 0 ? x1 : x2) + w.slapSide * 34, level, 20), new Vector3((float)w.SlapX(1, x1, x2) - w.slapSide * 5, (float)floor, 0), w.slapSide, at, t);
                    arms[1].Show(false);
                }
                else
                    for (int s = 0; s < 2; s++)
                    {
                        int d = s == 0 ? -1 : 1;
                        double wide = x2 - x1, c = (x1 + x2) / 2;
                        arms[s].Strike(new Vector3((float)(c + d * wide * 0.30), level, 62), new Vector3((float)(c + d * 3), (float)floor, 0), d, at + (s == 1 ? 1.5f : 0), t);
                    }
            }

            void Place(float sea0, float come)
            {
                float t = age / 60;
                sea.transform.localPosition = new Vector3(mid, sea0, 0);
                if (him == null) return;
                if (clip != null) clip.Apply(bones, Mathf.Repeat(t * 0.42f, clip.duration));
                float rise = 1 - Mathf.Pow(1 - come, 2);
                him.transform.localPosition = new Vector3(mid + lean * 9, sea0 - Waterline * scale - (1 - rise) * 0.75f * scale + Mathf.Sin(t * 0.9f) * 3.5f, Behind);
                if (head != null)
                {
                    head.localScale = Vector3.one * HeadGrows;
                    head.position += him.transform.TransformVector(Vector3.up * HeadLifts);
                    head.rotation = Quaternion.Euler(Up, lean * 7, -lean * 8) * straight * head.rotation; // (chin up so both eyes clear his brow; following his arm)
                }
                foreach (var m in skin) m.SetColor("_Emission", new Color(0.16f, 0.20f, 0.27f) * flash);
                for (int i = 0; i < halos.Count; i++)
                {
                    var h = bones[i == 0 ? "eye.l" : "eye.r"].Find("glare");
                    float beat = 1 + 0.12f * Mathf.Sin(t * 5.1f + i);
                    h.position = h.parent.position + go.transform.TransformVector(Vector3.back * scale * 0.075f);
                    h.rotation = go.transform.rotation;
                    h.localScale = Vector3.one * EyeSize * 4.6f * beat;
                    halos[i].SetColor("_Color", new Color(1f, 0.70f, 0.04f, 0.42f * come * beat));
                }
            }

            // A flicker in the cloud every couple of seconds; now and then the bolt itself.
            void Lightning(float dtFrames, float come)
            {
                flash *= Mathf.Pow(0.82f, dtFrames);
                nextFlash -= dtFrames;
                if (nextFlash > 0 || come < 0.35f) return;
                if (flickers <= 0)
                {
                    flickers = Random.Range(2, 5);
                    flashAt = new Vector2(Random.Range(0.14f, 0.86f), Random.Range(0.55f, 0.85f));
                    if (Random.value < 0.6f)
                    {
                        float wide = (dist + SkyAt) * 2.1f, high = (dist + SkyAt) * 1.15f, x = mid + (flashAt.x - 0.5f) * wide, y = top + 40 + (flashAt.y - 0.5f) * high;
                        float len = y - (top - 30), a = -90 + Random.Range(-12f, 12f);
                        var kinks = new float[12];
                        for (int i = 1; i < kinks.Length; i++) kinks[i] = Random.Range(-0.05f, 0.05f) * len;
                        fx.Zap(x, y, a, len, new Color(0.55f, 0.70f, 1f), 13, kinks, 5.0f, true, SkyAt - 14);
                        fx.Zap(x, y, a, len, Color.white, 11, kinks, 1.9f, true, SkyAt - 15);
                    }
                }
                flash = Random.Range(0.45f, 0.85f);
                nextFlash = --flickers > 0 ? Random.Range(3, 8) : Random.Range(70, 190);
            }

            public void Destroy()
            {
                foreach (var m in skin) Object.Destroy(m);
                Object.Destroy(sky.GetComponent<MeshFilter>().sharedMesh);
                Object.Destroy(sea.GetComponent<MeshFilter>().sharedMesh);
                Object.Destroy(skyMat);
                Object.Destroy(seaMat);
                foreach (var a in idle) a.Destroy();
                foreach (var a in arms) a.Destroy();
                Object.Destroy(go);
            }
        }

        // One of the Kraken's tentacles: a tapering tube along a curve, two rows of suckers down its underside.
        class Tentacle
        {
            const int Rings = 40, Sides = 14, Cups = 26, CupSides = 8;
            public Vector3 home;
            public float high, phase, girth;
            public int side = 1;
            readonly GameObject go;
            readonly Mesh mesh = new Mesh { name = "tentacle" };
            readonly Material back, cup;
            readonly Texture2D tex;
            readonly Vector3[] spine = new Vector3[Rings], v, n;

            public Tentacle(Transform parent, Color skin, Color dark, Color under)
            {
                go = new GameObject("Tentacle");
                go.transform.SetParent(parent, false);
                int cupV = CupSides * 2 + 1;
                v = new Vector3[Rings * (Sides + 1) + Cups * 2 * cupV];
                n = new Vector3[v.Length];
                var uv = new Vector2[v.Length];
                var t = new List<int>();
                for (int i = 0; i < Rings; i++)
                    for (int j = 0; j <= Sides; j++)
                    {
                        uv[i * (Sides + 1) + j] = new Vector2(j / (float)Sides, i / (float)(Rings - 1));
                        if (i == Rings - 1 || j == Sides) continue;
                        int a = i * (Sides + 1) + j, b = a + Sides + 1;
                        t.AddRange(new[] { a, b + 1, b, a, a + 1, b + 1 });
                    }
                var c = new List<int>();
                for (int q = 0; q < Cups * 2; q++)
                {
                    int o = Rings * (Sides + 1) + q * cupV;
                    for (int j = 0; j < CupSides; j++)
                    {
                        int k = (j + 1) % CupSides;
                        c.AddRange(new[] { o + j, o + k, o + CupSides + k, o + j, o + CupSides + k, o + CupSides + j, o + CupSides + j, o + CupSides + k, o + CupSides * 2 });
                    }
                }
                mesh.MarkDynamic();
                mesh.vertices = v;
                mesh.uv = uv;
                mesh.subMeshCount = 2;
                mesh.SetTriangles(t, 0);
                mesh.SetTriangles(c, 1);
                tex = Hide(skin, dark, under);
                back = Mats.Model(Color.white, tex);
                cup = Mats.Model(Color.Lerp(under, Color.white, 0.18f), null);
                foreach (var m in new[] { back, cup })
                {
                    m.SetFloat("_Sat", 1.1f);
                    m.SetFloat("_ShadeSoft", 0.22f);
                    m.SetFloat("_Spec", 0.35f);
                    m.SetFloat("_Gloss", 34);
                    m.SetFloat("_Dim", 0.86f);
                    m.SetFloat("_Outline", 0.0014f);
                    m.SetFloat("_Cull", 0);
                    m.SetColor("_Rim", new Color(0.20f, 0.27f, 0.38f));
                }
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = new[] { back, cup };
                go.SetActive(false);
            }

            // Round it: dark and blotched along the back, pale underneath (u 0.5).
            static Texture2D Hide(Color skin, Color dark, Color under)
            {
                const int W = 96, H = 256;
                var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
                var px = new Color[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = x / (float)W, down = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.20f, 0.06f, Mathf.Abs(u - 0.5f)));
                        float a = u * Mathf.PI * 2, nx = Mathf.Cos(a) * 1.6f + 7, ny = Mathf.Sin(a) * 1.6f + 7, v = y / (float)H * 15;
                        float blot = Mathf.PerlinNoise(nx + v, ny + v * 0.7f) * 0.6f + Mathf.PerlinNoise(nx * 2.7f + v * 2.3f, ny * 2.7f - v * 1.9f) * 0.4f;
                        var c = Color.Lerp(dark, skin, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.30f, 0.56f, blot)));
                        px[y * W + x] = Color.Lerp(c, under, down);
                    }
                t.SetPixels(px);
                t.Apply();
                return t;
            }

            public void Show(bool on) { if (go.activeSelf != on) go.SetActive(on); }
            public void Destroy() { Object.Destroy(mesh); Object.Destroy(back); Object.Destroy(cup); Object.Destroy(tex); Object.Destroy(go); }

            static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u) { float w = 1 - u; return a * w * w * w + b * 3 * w * w * u + c * 3 * w * u * u + d * u * u * u; }

            // Up out of the water, swaying: slow waves run up it to the tip, which curls.
            public void Sway(float sea, float come, float t)
            {
                Show(come > 0.05f);
                if (!go.activeSelf) return;
                float up = high * Mathf.SmoothStep(0, 1, come), curl = 0.55f + 0.25f * Mathf.Sin(t * 0.7f + phase);
                var root = new Vector3(home.x, sea - 14, home.z);
                for (int i = 0; i < Rings; i++)
                {
                    float u = i / (Rings - 1f);
                    float wave = Mathf.Sin(t * 1.5f + phase - u * 4.2f) * 13 * u + Mathf.Sin(t * 0.8f + phase * 2 - u * 2) * 9 * u;
                    float hook = Mathf.Max(0, u - 0.55f) / 0.45f;
                    float a = hook * hook * Mathf.PI * 1.5f * curl, r = high * 0.17f;
                    spine[i] = root + new Vector3(wave - side * (u * u * high * 0.22f + r * Mathf.Sin(a) * hook), (up + 14) * Mathf.Min(u, 0.55f + (u - 0.55f) * 0.55f) + r * (Mathf.Cos(a) - 1) * hook * 0.8f, Mathf.Cos(t * 1.1f + phase - u * 3) * 6 * u);
                }
                Skin(side);
            }

            // Reared over them (to SLAP_DOWN), down along the floor, a moment there, and back into the sea. s: the side it's from.
            public void Strike(Vector3 from, Vector3 to, int s, float at, float t)
            {
                Show(true);
                float down = SimWorld.SLAP_DOWN, all = SimWorld.SLAP_ALL;
                from.y -= 12;
                float reach = Mathf.Abs(to.x - from.x), fall = to.y + girth * 0.55f;
                for (int i = 0; i < Rings; i++)
                {
                    float u = i / (Rings - 1f);
                    // the tip comes last out of the water, last down (a whip), and is the last to go
                    float rise = Mathf.SmoothStep(0, 1, (at + 1 - u * 3) / 10f);
                    float hit = Mathf.Clamp01((at - (down - 7) + (1 - u) * 1.5f - u * 1.0f) / 6f);
                    hit = hit * hit * hit;
                    float gone = Mathf.SmoothStep(0, 1, (at - 33 - (1 - u) * 1.5f) / (all - 35));
                    var under = from + new Vector3(s * 6, -30 - 40 * (1 - u), 0);
                    var reared = Curve(from, from + new Vector3(s * 26, 74, -4), new Vector3(from.x - s * reach * 0.10f, to.y + 132, from.z * 0.6f), new Vector3(to.x + s * reach * 0.42f, to.y + 92, 4), u);
                    var lying = Curve(from, new Vector3(from.x + s * 2, fall + 26, from.z), new Vector3(from.x - s * reach * 0.30f, fall + 1, 2), new Vector3(to.x, fall, 0), u);
                    lying.y = Mathf.Max(lying.y, u > 0.42f ? fall * 1 : lying.y) + (hit >= 1 ? 1.4f * Mathf.Sin(u * 9 - at * 0.9f) * Mathf.Exp(-(at - down) * 0.12f) * u : 0);
                    var p = Vector3.Lerp(under, reared, rise);
                    p = Vector3.Lerp(p, lying, hit);
                    spine[i] = Vector3.Lerp(p, from + new Vector3(s * (10 + 16 * u), -34 - 8 * u, 0), gone) + new Vector3(0, 0, Mathf.Sin(t * 3 + u * 5) * 1.2f * u);
                }
                Skin(s);
            }

            void Skin(int s)
            {
                float Thick(float u) => girth * Mathf.Lerp(1, 0.16f, Mathf.Pow(u, 0.85f));
                int o = Rings * (Sides + 1), cupV = CupSides * 2 + 1;
                float along = 0;
                int q = 0;
                float next = girth * 0.7f;
                for (int i = 0; i < Rings; i++)
                {
                    float u = i / (Rings - 1f), r = Thick(u);
                    var ahead = (spine[Mathf.Min(Rings - 1, i + 1)] - spine[Mathf.Max(0, i - 1)]).normalized;
                    var under = Vector3.Cross(ahead, Vector3.forward).normalized * -s;     // (lying from its side toward the middle: down)
                    var across = Vector3.Cross(ahead, under).normalized;
                    for (int j = 0; j <= Sides; j++)
                    {
                        float a = (j / (float)Sides - 0.5f) * Mathf.PI * 2;
                        var d = under * Mathf.Cos(a) + across * Mathf.Sin(a);
                        float flat = Mathf.Cos(a) > 0 ? 1 - 0.22f * Mathf.Cos(a) : 1;
                        v[i * (Sides + 1) + j] = spine[i] + d * r * flat;
                        n[i * (Sides + 1) + j] = d;
                    }
                    if (i > 0) along += (spine[i] - spine[i - 1]).magnitude;
                    if (along >= next && q < Cups)
                    {
                        for (int e = -1; e <= 1; e += 2) Cup(o + (q * 2 + (e > 0 ? 1 : 0)) * cupV, spine[i], (under + across * e * 0.52f).normalized, ahead, r);
                        q++;
                        next = along + r * 0.95f;
                    }
                }
                for (; q < Cups; q++) for (int i = 0; i < 2 * cupV; i++) v[o + q * 2 * cupV + i] = spine[Rings - 1];
                mesh.vertices = v;
                mesh.normals = n;
                mesh.RecalculateBounds();
            }

            void Cup(int o, Vector3 mid, Vector3 outward, Vector3 ahead, float r)
            {
                var side = Vector3.Cross(outward, ahead).normalized;
                float size = r * 0.36f;
                for (int j = 0; j < CupSides; j++)
                {
                    float a = j * Mathf.PI * 2 / CupSides;
                    var d = ahead * Mathf.Cos(a) + side * Mathf.Sin(a);
                    v[o + j] = mid + outward * r * 0.74f + d * size;
                    n[o + j] = d;
                    v[o + CupSides + j] = mid + outward * r * 0.97f + d * size * 0.78f;
                    n[o + CupSides + j] = (outward + d * 0.5f).normalized;
                }
                v[o + CupSides * 2] = mid + outward * r * 0.80f;
                n[o + CupSides * 2] = outward;
            }
        }
    }
}
