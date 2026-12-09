// The stage's air, for every stage (StageView): presentation only, the sim never sees it.
//
//   * Ledge glints: while anyone is off the stage, each ledge glows and twinkles (brightest on the side they're out on),
//     so a recovering fighter can see where to grab (Smash lights its ledges for the same reason).
//   * Motes (stage JSON "atmosphere": {"motes": ...}): "dust" (warm specks drifting in the light, indoors), "embers"
//     (sparks rising off lava), "fireflies" (blinking yellow-green dots at night), "snow" (flakes drifting down),
//     "sparkle" (candy-coloured glints), "petals" (pink, blowing across).
//   * Weather ("weather": "rain" | "snow"): rain streaking down in front of and behind the fighters with little splash
//     rings on the floor; heavy snow.
//   * Cloud shadows ("clouds": 0..1, outdoor stages): soft shadows drifting over the floor, the sets and the fighters (a
//     tiling noise texture handed to the shaders as _BC_CloudTex / _BC_Cloud: Toon, StageArt, SceneryLit darken the sun's
//     light under it).
// Counts follow the graphics settings' environment detail (GfxSettings.EnvDetail); nothing at all with Reduced Motion's
// cloud drift kept slow.
using System.Collections.Generic;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public class StageAtmosphere
    {
        readonly StageDef stage;
        readonly SpriteBatch back, front; // behind the fighters / in front of them
        readonly string motes, weather;
        readonly float clouds;
        readonly System.Random rng = new System.Random(11);
        float moteAcc, rainAcc, glintT, last = -1;
        readonly float[] ledgeGlow;
        static Texture2D cloudTex;
        static readonly int CloudTexId = Shader.PropertyToID("_BC_CloudTex"), CloudId = Shader.PropertyToID("_BC_Cloud");

        public StageAtmosphere(Transform root, StageDef stage)
        {
            this.stage = stage;
            var cfg = stage.atmosphere;
            motes = cfg != null ? Json.Str(cfg, "motes") : null;
            weather = cfg != null ? Json.Str(cfg, "weather") : null;
            clouds = cfg != null ? Mathf.Clamp01((float)Json.Num(cfg, "clouds", 0)) : 0;
            back = new SpriteBatch(root, 2990);
            front = new SpriteBatch(root, 3030);
            ledgeGlow = new float[stage.ledges.Count];
            if (clouds > 0)
            {
                Shader.SetGlobalTexture(CloudTexId, CloudTex());
                Shader.SetGlobalVector(CloudId, new Vector4(clouds * 0.42f, 900, 0, 0));
            }
            else Shader.SetGlobalVector(CloudId, Vector4.zero);
        }

        public void Release()
        {
            Shader.SetGlobalVector(CloudId, Vector4.zero);
        }

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public void Update(float time, Camera cam, SimWorld w)
        {
            float dt = last < 0 ? 0 : Mathf.Clamp(time - last, 0, 0.1f);
            last = time;
            if (cam == null) return;
            float env = Render.Gfx.EnvDetail;
            // cloud shadows drift with the wind
            if (clouds > 0)
                Shader.SetGlobalVector(CloudId, new Vector4(clouds * 0.42f, 900, time * 0.006f, time * 0.0025f));
            Ledges(dt, w);
            if (!string.IsNullOrEmpty(motes))
            {
                moteAcc += dt * MoteRate(motes) * env;
                while (moteAcc >= 1) { moteAcc -= 1; SpawnMote(cam); }
            }
            if (weather == "rain")
            {
                rainAcc += dt * 70 * env;
                while (rainAcc >= 1) { rainAcc -= 1; SpawnRain(cam); }
            }
            else if (weather == "snow")
            {
                rainAcc += dt * 26 * env;
                while (rainAcc >= 1) { rainAcc -= 1; SpawnFlake(cam, true); }
            }
            var wind = new Vector3(weather == "rain" ? -40 : 14, 0, 0);
            back.Step(dt, wind);
            front.Step(dt, wind);
            back.Build(cam);
            front.Build(cam);
        }

        // --- ledges --------------------------------------------------------------------------------------------------------
        void Ledges(float dt, SimWorld w)
        {
            if (ledgeGlow.Length == 0 || w == null) return;
            var st = w.Stage;
            if (st.ledges.Count != ledgeGlow.Length) return;
            glintT += dt;
            for (int i = 0; i < ledgeGlow.Length; i++)
            {
                var lg = st.ledges[i];
                // someone off the stage (in the air past the floor's ends, or below its top), not KO'd / respawning: every
                // ledge lights, the one on their side fully
                float want = 0;
                if (lg.solidIndex >= 0 && lg.solidIndex < st.solids.Count)
                {
                    var so = st.solids[lg.solidIndex];
                    foreach (var f in w.fighters)
                    {
                        if (!f.IsActive || f.state == FState.RESPAWN || f.grounded) continue;
                        bool beyond = f.x < so.x1 - 2 || f.x > so.x2 + 2 || f.y < so.y2 - 10;
                        if (!beyond) continue;
                        bool mySide = lg.side < 0 ? f.x < (so.x1 + so.x2) / 2 : f.x > (so.x1 + so.x2) / 2;
                        want = Mathf.Max(want, mySide ? 1 : 0.45f);
                    }
                }
                ledgeGlow[i] = Mathf.MoveTowards(ledgeGlow[i], want, dt * (want > ledgeGlow[i] ? 4 : 1.5f));
                float g = ledgeGlow[i];
                if (g <= 0.01f) continue;
                float pulse = 0.6f + 0.4f * Mathf.Sin(glintT * 7 + i * 1.7f);
                var at = new Vector3((float)lg.x, (float)lg.y, -6);
                // the glow (a soft dot, refreshed every frame) and now and then a twinkle
                front.Add(new SpriteBatch.P { pos = at, size = 7 + 3 * pulse, life = 0.05f, fade = 0.01f, cell = 0,
                    col = new Color(1f, 0.95f, 0.6f, 0.55f * g * pulse) });
                front.Add(new SpriteBatch.P { pos = at, size = 2.6f, life = 0.05f, fade = 0.01f, cell = 0, col = new Color(1, 1, 1, 0.9f * g) });
                if (rng.NextDouble() < dt * 3 * g)
                    front.Add(new SpriteBatch.P { pos = at + new Vector3(R(-3, 3), R(-2, 4), 0), vel = new Vector3(0, R(4, 10), 0), size = R(1.2f, 2.2f),
                        life = R(0.4f, 0.7f), cell = 0, col = new Color(1, 0.92f, 0.55f, 0.85f * g) });
            }
        }

        // --- motes ---------------------------------------------------------------------------------------------------------
        static float MoteRate(string kind) => kind switch
        {
            "dust" => 6, "embers" => 14, "fireflies" => 3, "snow" => 10, "sparkle" => 7, "petals" => 5, _ => 0,
        };

        void SpawnMote(Camera cam)
        {
            bool inFront = rng.NextDouble() < 0.18;
            float z = inFront ? R(-90, -20) : R(30, 420);
            var v = ViewAt(cam, z);
            var b = inFront ? front : back;
            var pos = new Vector3(R(v.xMin, v.xMax), R(v.yMin, v.yMax), z);
            switch (motes)
            {
                case "dust":
                    b.Add(new SpriteBatch.P { pos = pos, vel = new Vector3(R(-3, 3), R(-1, 2), 0), size = R(0.8f, 1.8f), life = R(4, 8), fade = 0.4f,
                        cell = 0, col = new Color(1f, 0.92f, 0.75f, R(0.25f, 0.5f)), wobble = R(2, 5) });
                    break;
                case "embers":
                    pos.y = v.yMin - 10;
                    b.Add(new SpriteBatch.P { pos = pos, vel = new Vector3(R(-8, 8), R(25, 60), 0), size = R(0.8f, 2f), life = R(2.5f, 5), fade = 0.3f,
                        cell = 0, col = Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.85f, 0.3f), R(0, 1)) * new Color(1, 1, 1, R(0.6f, 0.95f)), wobble = R(6, 14) });
                    break;
                case "fireflies":
                    b.Add(new SpriteBatch.P { pos = pos, vel = new Vector3(R(-6, 6), R(-3, 3), 0), size = R(1.4f, 2.4f), life = R(3, 6), fade = 0.5f,
                        cell = 0, col = new Color(0.85f, 1f, 0.45f, R(0.6f, 0.95f)), wobble = R(8, 16) });
                    break;
                case "snow":
                    SpawnFlake(cam, false);
                    break;
                case "sparkle":
                    b.Add(new SpriteBatch.P { pos = pos, vel = new Vector3(0, R(-2, 4), 0), size = R(1, 2.4f), grow = 0.6f, life = R(0.8f, 1.6f), fade = 0.45f,
                        cell = 0, col = Color.HSVToRGB(R(0, 1), 0.45f, 1) * new Color(1, 1, 1, 0.8f) });
                    break;
                case "petals":
                    pos.x = v.xMin - 10;
                    b.Add(new SpriteBatch.P { pos = pos, vel = new Vector3(R(18, 40), R(-10, -3), 0), size = R(1.6f, 2.8f), life = R(6, 10), cell = rng.NextDouble() < 0.5 ? 1 : 2,
                        col = Color.Lerp(new Color(1f, 0.72f, 0.82f), new Color(1f, 0.88f, 0.92f), R(0, 1)), spin = R(-4, 4), flutter = R(5, 9), wobble = R(6, 12) });
                    break;
            }
        }

        void SpawnFlake(Camera cam, bool heavy)
        {
            bool inFront = rng.NextDouble() < (heavy ? 0.3 : 0.15);
            float z = inFront ? R(-90, -20) : R(20, 380);
            var v = ViewAt(cam, z);
            (inFront ? front : back).Add(new SpriteBatch.P
            {
                pos = new Vector3(R(v.xMin - 30, v.xMax), v.yMax + 10, z), vel = new Vector3(R(-4, 8), R(-26, -14) * (heavy ? 1.3f : 1), 0),
                size = R(0.9f, heavy ? 2.6f : 2f), life = R(8, 14), fade = 0.12f, cell = 0, col = new Color(1, 1, 1, R(0.6f, 0.9f)),
                wobble = R(4, 10), killBelow = v.yMin - 20,
            });
        }

        void SpawnRain(Camera cam)
        {
            bool inFront = rng.NextDouble() < 0.3;
            float z = inFront ? R(-80, -15) : R(20, 300);
            var v = ViewAt(cam, z);
            var floorY = stage.solids.Count > 0 ? (float)stage.solids[0].y2 : 0;
            (inFront ? front : back).Add(new SpriteBatch.P
            {
                pos = new Vector3(R(v.xMin, v.xMax + 60), v.yMax + 10, z), vel = new Vector3(-60, R(-420, -340), 0), size = R(1.4f, 2.4f),
                life = 1.6f, fade = 0.05f, cell = 4, col = new Color(0.78f, 0.86f, 1f, R(0.25f, 0.45f)), killBelow = Mathf.Max(v.yMin - 10, floorY - 2),
            });
            // a splash ring on the floor now and then
            if (stage.solids.Count > 0 && rng.NextDouble() < 0.18)
            {
                var so = stage.solids[0];
                back.Add(new SpriteBatch.P { pos = new Vector3(R((float)so.x1, (float)so.x2), floorY + 0.4f, R(-20, 30)), size = 1.5f, grow = 2.5f, life = 0.35f, fade = 0.3f,
                    cell = 7, flat = true, col = new Color(0.85f, 0.9f, 1f, 0.45f) });
            }
        }

        static Rect ViewAt(Camera cam, float depth)
        {
            var p = cam.transform.position;
            float d = depth - p.z, halfH = d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), halfW = halfH * cam.aspect;
            var f = cam.transform.forward;
            float cy = p.y + f.y / Mathf.Max(f.z, 0.01f) * d, cx = p.x + f.x / Mathf.Max(f.z, 0.01f) * d;
            return new Rect(cx - halfW, cy - halfH, halfW * 2, halfH * 2);
        }

        // A soft, tiling cloud pattern (three octaves of value noise), made once.
        static Texture2D CloudTex()
        {
            if (cloudTex != null) return cloudTex;
            const int N = 128;
            cloudTex = new Texture2D(N, N, TextureFormat.R8, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "cloud shadows" };
            var rnd = new System.Random(3);
            float[][] grids = new float[3][];
            int[] cells = { 4, 8, 16 };
            for (int o = 0; o < 3; o++)
            {
                grids[o] = new float[cells[o] * cells[o]];
                for (int i = 0; i < grids[o].Length; i++) grids[o][i] = (float)rnd.NextDouble();
            }
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float v = 0, amp = 0.55f, sum = 0;
                    for (int o = 0; o < 3; o++)
                    {
                        int c = cells[o];
                        float fx = x / (float)N * c, fy = y / (float)N * c;
                        int x0 = (int)fx, y0 = (int)fy;
                        float tx = Mathf.SmoothStep(0, 1, fx - x0), ty = Mathf.SmoothStep(0, 1, fy - y0);
                        float G(int gx, int gy) => grids[o][((gy % c + c) % c) * c + (gx % c + c) % c];
                        float a = Mathf.Lerp(G(x0, y0), G(x0 + 1, y0), tx), b = Mathf.Lerp(G(x0, y0 + 1), G(x0 + 1, y0 + 1), tx);
                        v += Mathf.Lerp(a, b, ty) * amp; sum += amp; amp *= 0.5f;
                    }
                    v /= sum;
                    px[y * N + x] = new Color(v, v, v, 1);
                }
            cloudTex.SetPixels(px);
            cloudTex.Apply(true, true);
            return cloudTex;
        }
    }
}
