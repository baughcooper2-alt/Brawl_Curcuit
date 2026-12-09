using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    // A storm's lightning striking a stage's water (scenery "lightning": Loot Lake). Now and then ("every": [min, max]
    // seconds; "double": the chance of a second strike close after) a jagged bolt cracks down from the clouds ("top": the
    // height it starts) to a random point of the water ("area" [x0, x1, z0, z1] at height "y", never inside "avoid"
    // [x, z, r]: the hole under the island), flickering a few times; that patch of water lights up ("flash": its radius)
    // and a ring ripples out from it ("ripple": how far it spreads). All in the set's own space (model units), drawn as
    // see-through light behind the fighters: the flash stays on that patch, never the screen. Background only: nothing in
    // the sim knows about it.
    public class SceneryLightning
    {
        readonly Transform space;
        readonly Vector2 every;
        readonly Vector4 area, avoid;
        readonly float waterY, top, flashR, rippleR, width, twice;
        readonly Color col;
        readonly System.Random rng = new System.Random(12);
        readonly Material boltGlow, boltCore, flashMat, rippleMat;
        readonly MeshFilter boltGlowMf, boltCoreMf;
        readonly Transform boltT, flashT, rippleT;
        readonly Mesh glowMesh = new Mesh { name = "Lightning glow" }, coreMesh = new Mesh { name = "Lightning core" };
        static Texture2D discTex, ringTex;

        float wait = 2.5f, t = -1, secondIn = -1;
        Vector3 at;
        const float BoltLife = 0.42f, FlashLife = 0.9f, RippleLife = 2.2f;

        public SceneryLightning(Transform space, object cfg)
        {
            this.space = space;
            var ev = Json.Arr(cfg, "every");
            every = ev != null && ev.Count == 2 ? new Vector2((float)(double)ev[0], (float)(double)ev[1]) : new Vector2(4, 10);
            var ar = Json.Arr(cfg, "area");
            area = ar != null && ar.Count == 4 ? new Vector4((float)(double)ar[0], (float)(double)ar[1], (float)(double)ar[2], (float)(double)ar[3]) : new Vector4(-500, 500, 300, 1200);
            var av = Json.Arr(cfg, "avoid");
            avoid = av != null && av.Count == 3 ? new Vector4((float)(double)av[0], (float)(double)av[1], (float)(double)av[2], 1) : Vector4.zero;
            waterY = (float)Json.Num(cfg, "y", 0);
            top = (float)Json.Num(cfg, "top", 900);
            flashR = (float)Json.Num(cfg, "flash", 70);
            rippleR = (float)Json.Num(cfg, "ripple", 150);
            width = (float)Json.Num(cfg, "width", 5);
            twice = (float)Json.Num(cfg, "double", 0.3);
            col = ColorUtility.TryParseHtmlString("#" + (Json.Str(cfg, "color") ?? "e8c8ff"), out var c) ? c : new Color(0.9f, 0.8f, 1f);

            boltGlow = Mats.Unlit(new Color(col.r, col.g, col.b, 0.45f), true);
            boltCore = Mats.Unlit(new Color(1, 1, 1, 0.95f), true);
            var sprite = Shader.Find("Sprites/Default");
            discTex ??= Radial(false);
            ringTex ??= Radial(true);
            flashMat = new Material(sprite) { mainTexture = discTex };
            rippleMat = new Material(sprite) { mainTexture = ringTex };
            // (Sprites/Default blends by alpha: the flash and ripple are light-coloured and soft, so they read as light)

            boltT = new GameObject("Lightning").transform;
            boltT.SetParent(space, false);
            var g = new GameObject("Bolt glow");
            g.transform.SetParent(boltT, false);
            boltGlowMf = g.AddComponent<MeshFilter>();
            g.AddComponent<MeshRenderer>().sharedMaterial = boltGlow;
            var k = new GameObject("Bolt core");
            k.transform.SetParent(boltT, false);
            boltCoreMf = k.AddComponent<MeshFilter>();
            k.AddComponent<MeshRenderer>().sharedMaterial = boltCore;
            boltGlowMf.sharedMesh = glowMesh;
            boltCoreMf.sharedMesh = coreMesh;
            flashT = Flat("Strike flash", flashMat);
            rippleT = Flat("Strike ripple", rippleMat);
            boltT.gameObject.SetActive(false);
            flashT.gameObject.SetActive(false);
            rippleT.gameObject.SetActive(false);
        }

        Transform Flat(string name, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
            go.name = name;
            go.transform.SetParent(space, false);
            go.transform.localRotation = Quaternion.Euler(90, 0, 0); // (lying on the water)
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        void Strike()
        {
            for (int tries = 0; tries < 12; tries++)
            {
                at = new Vector3(R(area.x, area.y), waterY + 0.6f, R(area.z, area.w));
                if (avoid.w == 0 || new Vector2(at.x - avoid.x, at.z - avoid.y).magnitude > avoid.z) break;
            }
            BuildBolt();
            t = 0;
            boltT.gameObject.SetActive(true);
            flashT.gameObject.SetActive(true);
            rippleT.gameObject.SetActive(true);
            flashT.localPosition = at;
            rippleT.localPosition = at + Vector3.up * 0.2f;
        }

        // The bolt: a jagged line down from the clouds to the strike point, a branch or two forking off it, as camera-facing
        // ribbons (in the stage's xy plane at the strike's depth: the camera looks along +z), a thin white core in a wide glow.
        void BuildBolt()
        {
            var lines = new List<List<Vector3>>();
            var main = new List<Vector3>();
            var start = new Vector3(at.x + R(-120, 120), top, at.z + R(-40, 40));
            int n = 16;
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                var p = Vector3.Lerp(start, at, k);
                if (i > 0 && i < n) p += new Vector3(R(-1, 1) * 38 * (1 - k * 0.5f), R(-8, 8), 0);
                main.Add(p);
            }
            lines.Add(main);
            int branches = 1 + rng.Next(3);
            for (int b = 0; b < branches; b++)
            {
                int from = 2 + rng.Next(n / 2);
                var br = new List<Vector3> { main[from] };
                var dir = new Vector3(R(-1, 1) > 0 ? 1 : -1, -1.2f, 0).normalized;
                var p = main[from];
                for (int i = 0; i < 5; i++) { p += dir * R(28, 60) + new Vector3(R(-14, 14), 0, 0); br.Add(p); }
                lines.Add(br);
            }
            Ribbons(glowMesh, lines, width * 4.5f);
            Ribbons(coreMesh, lines, width);
        }

        static void Ribbons(Mesh mesh, List<List<Vector3>> lines, float w)
        {
            var vs = new List<Vector3>();
            var tris = new List<int>();
            for (int l = 0; l < lines.Count; l++)
            {
                var pts = lines[l];
                float lw = l == 0 ? w : w * 0.55f;
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    var a = pts[i]; var b = pts[i + 1];
                    var d = (b - a); d.z = 0;
                    var side = new Vector3(-d.y, d.x, 0).normalized * lw * 0.5f * (1 - 0.4f * i / pts.Count);
                    int o = vs.Count;
                    vs.Add(a - side); vs.Add(a + side); vs.Add(b + side); vs.Add(b - side);
                    tris.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
                }
            }
            mesh.Clear();
            mesh.SetVertices(vs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        public void Step(float dt)
        {
            if (t < 0)
            {
                wait -= dt;
                if (secondIn > 0) { secondIn -= dt; if (secondIn <= 0) { secondIn = -1; Strike(); } return; }
                if (wait > 0) return;
                wait = R(every.x, every.y);
                if (rng.NextDouble() < twice) secondIn = R(0.35f, 0.8f);
                Strike();
                return;
            }
            t += dt;
            // the bolt: on, a flicker off, on again, gone
            bool on = t < BoltLife && !(t > 0.08f && t < 0.13f) && !(t > 0.24f && t < 0.28f);
            boltT.gameObject.SetActive(on);
            float boltA = 1 - t / BoltLife;
            boltCore.color = new Color(1, 1, 1, 0.95f * boltA);
            boltGlow.color = new Color(col.r, col.g, col.b, 0.5f * boltA);
            // the patch of water it hit lights up, and a ring spreads out from it
            float fk = Mathf.Clamp01(t / FlashLife);
            flashT.localScale = Vector3.one * flashR * 2 * (0.8f + 0.4f * fk);
            flashMat.color = new Color(Mathf.Lerp(col.r, 1, 0.4f), Mathf.Lerp(col.g, 1, 0.4f), 1, (1 - fk) * (1 - fk) * (on ? 0.95f : 0.75f));
            flashT.gameObject.SetActive(fk < 1);
            float rk = Mathf.Clamp01(t / RippleLife);
            rippleT.localScale = Vector3.one * Mathf.Lerp(flashR * 0.4f, rippleR * 2, 1 - (1 - rk) * (1 - rk));
            rippleMat.color = new Color(0.85f, 0.85f, 1, 0.7f * (1 - rk));
            rippleT.gameObject.SetActive(rk < 1);
            // the water itself lights up round the strike and sends a ring out (Water.shader reads _BC_Lightning: x, z,
            // radius in world units, strength)
            var wp = flashT.position;
            Shader.SetGlobalVector(LightningId, new Vector4(wp.x, wp.z, flashR * 1.6f * flashT.lossyScale.x / Mathf.Max(flashT.localScale.x, 1e-3f), (1 - fk) * (1 - fk)));
            if (t > RippleLife) { t = -1; Shader.SetGlobalVector(LightningId, Vector4.zero); }
        }

        static readonly int LightningId = Shader.PropertyToID("_BC_Lightning");

        public void Release()
        {
            Shader.SetGlobalVector(LightningId, Vector4.zero);
            Object.Destroy(boltGlow); Object.Destroy(boltCore); Object.Destroy(flashMat); Object.Destroy(rippleMat);
            Object.Destroy(glowMesh); Object.Destroy(coreMesh);
        }

        // A soft disc (the flash) or a soft ring (the ripple), white on clear.
        static Texture2D Radial(bool ring)
        {
            const int N = 128;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = new Vector2(x - N / 2f + 0.5f, y - N / 2f + 0.5f).magnitude / (N / 2f);
                    float a = ring ? Mathf.Clamp01(1 - Mathf.Abs(d - 0.86f) / 0.1f) * (d < 1 ? 1 : 0)
                                   : Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d) ;
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }
}
