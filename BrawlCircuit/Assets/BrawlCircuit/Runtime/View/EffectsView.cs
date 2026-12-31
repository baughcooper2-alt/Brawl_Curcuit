// Presentation-only particles driven by sim events (port of effects.js).
// Uses UnityEngine.Random freely: never touches the simulation.
using System;
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        class Fx
        {
            public GameObject go;
            public Material mat;
            public float age, life;
            public Action<Fx, float> update;
            public Mesh ownedMesh; // made for this effect alone (a lightning bolt): destroyed with it
            public PrimitiveType? prim; // made by Spawn: its object and material go back to the pool when it's done
            public Mesh pooledMesh;     // made by MeshFx with a shared mesh: back to its pool (meshPool) when it's done
            // dressed by an effect preset (Dress): the material's _Tint / _Whiten, faded in / out over its first / last frames
            public bool tinted;
            public Color tint = Color.white;
            public float whiten, fadeIn, fadeOut;
            public int fancy;    // drawn by Vfx.shader: its kind (EffectsView.Fancy.cs)
            public Vector4 shape;
            public float wait;   // frames before it shows
        }

        // The effect preset of the hit being drawn (HitSpark sets it while it draws; Later's actions get the one they were
        // queued under): every piece made meanwhile takes its timing, opacity, glow and brightness, and the sparks its
        // counts, sizes, speeds and directions. null: as drawn.
        AttackEffectProfile look;
        static readonly int TintId = Shader.PropertyToID("_Tint"), WhitenId = Shader.PropertyToID("_Whiten");

        // A new piece under the current preset: its life stretched by the preset's duration, its material dressed.
        // glowMesh: one of the soft glows (they take the preset's glow too).
        void Dress(Fx fx, bool glowMesh)
        {
            if (look == null) return;
            float a = look.opacity, b = look.brightness;
            fx.tint = b < 1 ? new Color(b, b, b, a) : new Color(1, 1, 1, a);
            fx.whiten = b > 1 ? Mathf.Clamp01(b - 1) : 0;
            fx.fadeIn = look.fadeIn;
            fx.fadeOut = look.fadeOut;
            fx.tinted = a != 1 || b != 1 || fx.fadeIn > 0 || fx.fadeOut > 0;
            if (fx.tinted) ApplyTint(fx);
        }

        static void ApplyTint(Fx fx)
        {
            if (fx.mat == null) return;
            var c = fx.tint;
            if (fx.fadeIn > 0) c.a *= Mathf.Clamp01(fx.age / fx.fadeIn);
            if (fx.fadeOut > 0) c.a *= Mathf.Clamp01((fx.life - fx.age) / fx.fadeOut);
            fx.mat.SetColor(TintId, c);
            fx.mat.SetFloat(WhitenId, fx.whiten);
        }

        // A pooled material back to plain (a preset may have dressed it last time).
        static void Undress(Material m)
        {
            m.SetColor(TintId, Color.white);
            m.SetFloat(WhitenId, 0);
        }

        float LifeK => look != null ? look.duration : 1;

        // Spawn's finished objects and their materials, kept to reuse (each puff and spark used to be a new
        // GameObject and Material, destroyed again a few frames later: busy fights hitched on it).
        readonly Dictionary<PrimitiveType, Stack<(GameObject go, Material mat)>> pool = new Dictionary<PrimitiveType, Stack<(GameObject, Material)>>();
        readonly Dictionary<PrimitiveType, Mesh> primMesh = new Dictionary<PrimitiveType, Mesh>();
        const int PoolMax = 256; // per shape

        readonly Transform root;
        readonly List<Fx> live = new List<Fx>();
        readonly PuffBatch puffs; // every smoke / dust / explosion cloud puff, in one draw call (PuffBatch.cs)
        readonly PuffBatch haze;  // ...and the faint see-through ones (the hot smoke off a fighter at high percent)
        public float shakeRequest;
        // Low performance (SETTINGS > PERFORMANCE: LOW, set by GameLoop): abilities drawn with plain balls and blocks, hits with
        // a small simple mark.
        public bool lowFx;
        // Medium and Low performance (set by GameLoop): the finishing blow's lower fidelity burst (FinishBurst.shader's
        // FINISH_LITE) and fewer bolts on the impact.
        public bool liteFinish;
        // A hit's shake, leaning along its direction (CameraRig.Shake), and a quick zoom-in (CameraRig.Punch): the game loop
        // hands the strongest of each frame's to the camera.
        public float shakeToward, punchRequest;
        public Vector2 shakeDir = Vector2.right;

        void ShakeToward(float amount, Vector2 dir)
        {
            if (amount <= shakeToward) return;
            shakeToward = amount;
            shakeDir = dir;
        }
        // What the camera currently shows (set by the game loop); keeps the KO blast on screen.
        public Func<Rect> viewRect;

        public EffectsView(Transform parent)
        {
            root = new GameObject("Effects").transform;
            root.SetParent(parent, false);
            puffs = new PuffBatch(root);
            haze = new PuffBatch(root, faint: true);
        }

        Fx Spawn(PrimitiveType type, Color c, bool additive, float life, Action<Fx, float> update)
        {
            // light drawn as a plain ball or bar: a real one (EffectsView.Fancy.cs)
            if (additive && type == PrimitiveType.Sphere && FancyOn) return Fancy(VBall, Vector4.zero, c, life, update, 0.25f);
            if (additive && type == PrimitiveType.Cube && FancyOn) return Fancy(VBar, Vector4.zero, c, life, update, 0.3f);
            GameObject go = null;
            Material mat = null;
            if (pool.TryGetValue(type, out var free))
                while (free.Count > 0 && go == null)
                {
                    var (pg, pm) = free.Pop();
                    if (pg == null || pm == null) continue; // (destroyed meanwhile)
                    go = pg;
                    mat = Mats.SetUnlit(pm, c, additive);
                    Undress(mat);
                    var tr = go.transform;
                    if (tr.parent != root) tr.SetParent(root, false);
                    tr.localPosition = Vector3.zero;
                    tr.localRotation = Quaternion.identity;
                    tr.localScale = Vector3.one;
                    go.GetComponent<Renderer>().enabled = true;
                    go.SetActive(true);
                }
            if (go == null)
            {
                mat = Mats.Unlit(c, additive);
                go = Mats.Primitive(type, root, mat);
                if (!primMesh.ContainsKey(type)) primMesh[type] = go.GetComponent<MeshFilter>().sharedMesh;
            }
            var fx = new Fx { go = go, mat = mat, life = life * LifeK, update = update, prim = type };
            Dress(fx, false);
            live.Add(fx);
            return fx;
        }

        static readonly Color[] Confetti = { new Color(0.95f, 0.25f, 0.3f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.75f, 1f), new Color(0.45f, 0.9f, 0.4f), new Color(0.8f, 0.45f, 1f) };

        // A flash of light: a soft glow swelling out from (x, y) and fading (bright in the middle, no hard edge).
        void Flash(float x, float y, Color c, float size, float life = 10, float alpha = 0.9f)
        {
            if (whiteSwing) return; // (a swing: only its white arcs, EffectsView.Anime.cs)
            MeshFx(GlowDiscMesh(), c, true, life, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(x, y, size > 6 ? BehindZ + 0.5f : -2);
                fx.go.transform.localScale = Vector3.one * size * (0.6f + t * 1.2f) * 1.35f;
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, Mathf.Min(1, alpha * 1.3f) * (1 - t)));
            }, vertexColors: true);
        }

        // Donny's up smash: a GTA cheat code typed out over his head a letter at a time, held a moment, fading as it drifts up.
        // (Also any shout over a fighter's head: Rock Lee's "THE POWER OF YOUTH!", in its own colour, typed perLetter frames a letter.)
        static Color CardJitsu(string element) => element == "fire" ? new Color(1f, 0.45f, 0.12f) : element == "water" ? new Color(0.2f, 0.6f, 1f) : new Color(0.85f, 0.97f, 1f);

        void CheatCode(float x, float y, string code, Color? colour = null, int life = 44, float perLetter = 2f)
        {
            var go = new GameObject("Cheat " + code);
            go.transform.SetParent(root, false);
            var tm = go.AddComponent<TextMesh>();
            tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 64;
            tm.characterSize = 0.62f;
            var font = FighterView.WorldFont();
            var c = colour ?? new Color(1f, 0.93f, 0.55f);
            Material mat;
            if (font != null)
            {
                tm.font = font;
                mat = new Material(font.material);
            }
            else mat = Mats.Unlit(c);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            live.Add(new Fx
            {
                go = go, mat = mat, life = life, update = (fx, t) =>
                {
                    tm.text = code.Substring(0, Mathf.Clamp(Mathf.CeilToInt(fx.age / perLetter), 0, code.Length));
                    tm.color = new Color(c.r, c.g, c.b, t < 0.75f ? 1 : 1 - (t - 0.75f) / 0.25f);
                    fx.go.transform.localPosition = new Vector3(x, y + t * 6, -3);
                },
            });
        }

        // A shotgun blast (Jonesy's): a flash, a spray of pellets in a cone the way it fires, smoke. big (Donny's sawed-off):
        // a wide yellow blast thrown out of the barrel (MuzzleBurst), the pellets spread twice as wide and flying further,
        // more smoke and a harder kick.
        void ShotgunBlast(float x, float y, float side, float elevation, bool big = false)
        {
            float a0 = elevation * Mathf.Deg2Rad, spread = big ? 0.62f : 0.32f;
            var aim = new Vector2(Mathf.Cos(a0) * side, Mathf.Sin(a0));
            if (big) MuzzleBurst(x, y, aim, 22, false);
            else Flash(x, y, new Color(1f, 0.85f, 0.45f), 10, 8);
            int n = big ? 26 : 14;
            for (int i = 0; i < n; i++)
            {
                float a = a0 + UnityEngine.Random.Range(-spread, spread), v = UnityEngine.Random.Range(3.5f, 6f) * (big ? 1.3f : 1);
                float vx = Mathf.Cos(a) * v * side, vy = Mathf.Sin(a) * v;
                var p = new Vector3(x, y, -3);
                var c = i % 3 == 0 ? new Color(1f, 0.95f, 0.7f) : new Color(1f, 0.7f, 0.25f);
                Spawn(PrimitiveType.Cube, c, true, big ? 12 : 10, (fx, t) =>
                {
                    p += new Vector3(vx, vy, 0) * 0.5f;
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vy, vx) * Mathf.Rad2Deg);
                    fx.go.transform.localScale = new Vector3(3f * (1 - t) + 0.3f, 0.45f, 0.45f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t));
                });
            }
            Smoke(x + aim.x * 6, y + aim.y * 6, big ? 10 : 6);
            if (big) Smoke(x + aim.x * 16, y + aim.y * 16, 7);
            shakeRequest = Mathf.Max(shakeRequest, big ? 2.2f : 1.5f);
        }

        static Shader muzzleShader;

        // A gun's blast thrown out of the barrel (MuzzleBurst.shader, 10 frames), like the game's other bursts: sharp yellow
        // spikes, the edges between them curving in, white-hot at the heart, orange-yellow at the edges, a soft yellow glow;
        // it bursts out in a frame and a half, runs on and thins, comes away from the muzzle and breaks up. Wide (the
        // shotgun's) or long, drawn out along the shot (the sniper's). size: its spikes' reach.
        void MuzzleBurst(float x, float y, Vector2 aim, float size, bool longShot)
        {
            if (muzzleShader == null) muzzleShader = Shader.Find("BrawlCircuit/MuzzleBurst");
            if (muzzleShader == null) { MuzzleBlast(x, y, aim, size * 1.2f); return; }
            float spread = longShot ? 0.6f : 0.95f, count = longShot ? 3 : 5, stretch = longShot ? 2.6f : 1f;
            float back = longShot ? 0.5f : 0.35f, len = longShot ? 3f : 1.5f, wid = longShot ? 0.75f : 1.2f;
            var mat = new Material(muzzleShader);
            mat.SetFloat("_Seed", UnityEngine.Random.value * 50);
            mat.SetFloat("_Spread", spread);
            mat.SetFloat("_Count", count);
            mat.SetFloat("_Stretch", stretch);
            mat.SetFloat("_Back", back);
            mat.SetFloat("_Len", len);
            mat.SetFloat("_Wid", wid);
            var go = Mats.Primitive(PrimitiveType.Quad, root, mat);
            var d = aim.sqrMagnitude > 1e-4f ? aim.normalized : Vector2.right;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            // the quad's middle: (len - back) / 2 ahead of the muzzle
            var mid = new Vector3(x, y, -3.3f) + new Vector3(d.x, d.y, 0) * ((len - back) * 0.5f * size);
            live.Add(new Fx
            {
                go = go, mat = mat, life = 10,
                update = (fx, t) =>
                {
                    fx.go.transform.localPosition = mid;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                    fx.go.transform.localScale = new Vector3((len + back) * size, wid * 2 * size, 1);
                    fx.mat.SetFloat("_T", t);
                },
            });
        }

        // A gun's muzzle blast: a bright yellow star of sharp spikes at the barrel, longest the way it fires (two shorter ones
        // flaring off each side of it, stubs out to the sides and back), a white-hot heart and a yellow glow. size: the
        // long spike's length.
        void MuzzleBlast(float x, float y, Vector2 aim, float size)
        {
            var hot = new Color(1f, 0.9f, 0.25f);
            float a0 = Mathf.Atan2(aim.y, aim.x);
            foreach (var (da, len, wid) in new[] { (0f, 1f, 0.32f), (0.5f, 0.6f, 0.22f), (-0.5f, 0.6f, 0.22f), (1.25f, 0.32f, 0.16f), (-1.25f, 0.32f, 0.16f), (Mathf.PI, 0.18f, 0.14f) })
            {
                var d = new Vector2(Mathf.Cos(a0 + da), Mathf.Sin(a0 + da));
                Spike(x, y, d, size * len, size * wid, hot, 7);
                Spike(x, y, d, size * len * 0.7f, size * wid * 0.45f, Color.white, 5); // its white-hot core
            }
            ContactFlash(x, y, size * 0.32f, 3);
            Flash(x, y, hot, size * 0.55f, 7, 0.95f);
            Twinkle(x + aim.x * size * 0.25f, y + aim.y * size * 0.25f, size * 0.45f, hot, 6, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        }

        // Donny's sniper shot: a long yellow blast drawn out of the barrel (MuzzleBurst), a puff of smoke, a hard kick (the
        // round leaves its own thin smoke trail: ProjectilesView, smokeTrail).
        void SniperBlast(float x, float y, float side)
        {
            var aim = new Vector2(side, 0);
            MuzzleBurst(x, y, aim, 20, true);
            BurstSparks(x, y, new Color(1f, 0.8f, 0.35f), 10, 3.2f, aim, 0.8f, 9, 1f);
            Smoke(x + side * 4, y, 5);
            shakeRequest = Mathf.Max(shakeRequest, 2);
        }

        void Ring(float x, float y, Color c, float size, float life = 16, bool flat = false)
        {
            if (FancyOn)
            {
                EchoRing(x, y, size * 0.35f, size * 1.25f, c, life, flat, 0, 26);
                return;
            }
            Spawn(PrimitiveType.Cylinder, c, true, life, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(x, y, -2);
                fx.go.transform.localRotation = flat ? Quaternion.identity : Quaternion.Euler(90, 0, 0);
                float s = size * (0.3f + t) * 2;
                fx.go.transform.localScale = new Vector3(s, 0.05f, s);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.6f * (1 - t)));
            });
        }

        static Shader portalShader;

        // Rick's portal, as in the show: a swirling green oval (Portal.shader) that
        // splats open with a pop, bubbles while he passes through, then shrinks shut.
        void Portal(float x, float y)
        {
            var green = new Color(0.55f, 1f, 0.3f);
            if (portalShader == null) portalShader = Shader.Find("BrawlCircuit/Portal");
            if (portalShader != null)
            {
                var mat = new Material(portalShader);
                mat.SetFloat("_Seed", UnityEngine.Random.value * 100);
                var go = Mats.Primitive(PrimitiveType.Quad, root, mat);
                live.Add(new Fx
                {
                    go = go, mat = mat, life = 34,
                    update = (fx, t) =>
                    {
                        // Snaps open with a little overshoot, wobbles, then shrinks shut.
                        float open = t < 0.15f ? Mathf.Sin(t / 0.15f * Mathf.PI * 0.6f) / Mathf.Sin(Mathf.PI * 0.6f)
                            : t > 0.72f ? Mathf.SmoothStep(1, 0, (t - 0.72f) / 0.28f) : 1;
                        float wob = 1 + Mathf.Sin(fx.age * 0.9f) * 0.03f;
                        fx.go.transform.localPosition = new Vector3(x, y + 28, -3);
                        fx.go.transform.localScale = new Vector3(44 * wob, 62 / wob, 1);
                        fx.mat.SetFloat("_Open", Mathf.Max(0, open));
                    },
                });
            }
            Flash(x, y + 28, green, 12, 12);
            Sparks(x, y + 28, green, 14, 1.8f, 22);
        }

        // Jonesy's junk rift: a swirling purple tear in the air over them (rings opening and spinning, sparks).
        void JunkRift(float x, float y)
        {
            var purple = new Color(0.62f, 0.35f, 1f);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var col = k == 1 ? new Color(0.35f, 0.75f, 1f) : purple;
                Spawn(PrimitiveType.Cylinder, col, true, 40, (fx, t) =>
                {
                    float open = t < 0.2f ? t / 0.2f : t > 0.75f ? (1 - t) / 0.25f : 1;
                    float sz = (22 - k * 6) * open;
                    fx.go.transform.localPosition = new Vector3(x, y, -3 - k * 0.2f);
                    fx.go.transform.localRotation = Quaternion.Euler(90, 0, fx.age * (12 + k * 6));
                    fx.go.transform.localScale = new Vector3(sz * 2, 0.05f, sz * 1.3f);
                    fx.mat.SetColor("_Color", new Color(col.r, col.g, col.b, 0.75f));
                });
            }
            Sparks(x, y, purple, 18, 1.6f, 26);
        }

        // Jonesy's chug jug: sky-blue drink pouring from the spout down into his mouth and splashing over his face.
        void ChugPour(float x, float y)
        {
            var drink = new Color(0.45f, 0.9f, 1f);
            for (int i = 0; i < 6; i++)
            {
                float delay = i * 0.12f, sx = UnityEngine.Random.Range(-0.8f, 0.8f);
                Spawn(PrimitiveType.Sphere, drink, false, 14, (fx, t) =>
                {
                    float u = Mathf.Clamp01((t - delay) / (1 - delay));
                    fx.go.transform.localPosition = new Vector3(x + sx * u * 2, y - u * u * 9, -2.5f);
                    fx.go.transform.localScale = new Vector3(1.1f, 1.8f, 1.1f) * (u > 0 ? 1 : 0);
                    fx.mat.SetColor("_Color", new Color(drink.r, drink.g, drink.b, 0.9f));
                });
            }
            Sparks(x, y - 8, drink, 4, 0.9f, 12); // splashing on his face
        }

        // Jonesy's boogie bomb: disco lights in four colours flashing round them and a coloured ring on the floor.
        void Boogie(float x, float y)
        {
            var cols = new[] { new Color(1f, 0.3f, 0.8f), new Color(0.3f, 0.8f, 1f), new Color(1f, 0.9f, 0.25f), new Color(0.45f, 1f, 0.45f) };
            for (int i = 0; i < 4; i++)
            {
                float a = (i + UnityEngine.Random.value) * Mathf.PI / 2;
                Flash(x + Mathf.Cos(a) * 16, y + 30 + Mathf.Sin(a) * 18, cols[i], 5, 14);
            }
            Ring(x, y + 0.5f, cols[UnityEngine.Random.Range(0, 4)], 16, 16, true);
        }

        // The crewmate's vent: a metal grate in the floor whose flap springs open, a puff of dust, then it's gone.
        void Vent(float x, float y)
        {
            var steel = new Color(0.42f, 0.45f, 0.5f);
            Spawn(PrimitiveType.Cube, steel, false, 46, (fx, t) =>
            {
                float s = t > 0.8f ? (1 - t) / 0.2f : 1;
                fx.go.transform.localPosition = new Vector3(x, y + 0.4f, 0);
                fx.go.transform.localScale = new Vector3(30 * s, 0.8f, 18 * s);
            });
            Spawn(PrimitiveType.Cube, new Color(0.08f, 0.08f, 0.1f), false, 46, (fx, t) =>
            {
                float s = t > 0.8f ? (1 - t) / 0.2f : 1;
                fx.go.transform.localPosition = new Vector3(x, y + 0.9f, 0);
                fx.go.transform.localScale = new Vector3(24 * s, 0.4f, 13 * s); // the dark hole
            });
            Spawn(PrimitiveType.Cube, steel * 1.15f, false, 46, (fx, t) =>
            {
                // the flap, hinged at the back edge: up fast, then back down
                float open = t < 0.15f ? t / 0.15f : t > 0.6f ? Mathf.Max(0, 1 - (t - 0.6f) / 0.25f) : 1;
                float a = 75 * open, s = t > 0.8f ? (1 - t) / 0.2f : 1;
                var hinge = new Vector3(x, y + 1, 9);
                var rot = Quaternion.Euler(-a, 0, 0);
                fx.go.transform.localRotation = rot;
                fx.go.transform.localPosition = hinge + rot * new Vector3(0, 0, -9 * s);
                fx.go.transform.localScale = new Vector3(28 * s, 0.6f, 18 * s);
            });
            Dust(x, y, 8, 10);
            Smoke(x, y + 4, 6);
        }

        static readonly Color IceBlue = new Color(0.72f, 0.92f, 1f), IceDeep = new Color(0.45f, 0.78f, 0.98f);

        // A crystal of ice (ElementMeshes.Crystal, drawn as ice): placed with Place, its sharp tip out along dir.
        Fx Crystal(Color col, float life, Action<Fx, float> update) => lowFx ? Spawn(PrimitiveType.Cube, col, false, life, update) // (Low performance: a block)
            : MeshFx(ElementMeshes.Crystal(), new Color(col.r, col.g, col.b, 0.88f), false, life, update, ice: true);

        static void Place(Fx fx, Vector3 from, Vector2 dir, float len, float thick, float twist = 0)
        {
            float a = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            fx.go.transform.localPosition = from + new Vector3(dir.x, dir.y, 0) * len * 0.5f;
            fx.go.transform.localRotation = Quaternion.Euler(0, 0, a - 90) * Quaternion.Euler(0, 30 + twist, 0);
            fx.go.transform.localScale = new Vector3(thick, Mathf.Max(0.01f, len), thick);
        }

        // Frozone's neutral air: spikes of ice shooting out all round him, then melting away.
        void IceSpikes(float x, float y, float r)
        {
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2 + UnityEngine.Random.Range(-0.12f, 0.12f);
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float len = r * UnityEngine.Random.Range(0.7f, 1.05f), thick = r * UnityEngine.Random.Range(0.08f, 0.12f);
                var col = i % 2 == 0 ? IceBlue : IceDeep;
                float twist = UnityEngine.Random.Range(0f, 60f);
                Crystal(col, 30, (fx, t) =>
                {
                    float grow = Mathf.Min(1, t / 0.18f), melt = t > 0.6f ? 1 - (t - 0.6f) / 0.4f : 1;
                    Place(fx, new Vector3(x, y, -3), dir, len * grow * melt, thick * 1.6f * melt, twist);
                });
                if (i % 3 == 0) IceFleck(x + dir.x * len, y + dir.y * len, dir * 0.4f, 2.2f, 16);
            }
            Sparks(x, y, IceBlue, 10, 1.6f, 18);
            FrostPuff(x, y, Vector3.zero, r * 0.45f, 18, 0.5f);
        }

        // Frozone's up air: an arc of ice left over his head where his palm swept, melting away after a while.
        void IceArc(float x, float y, float r)
        {
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)n * Mathf.PI, a1 = (i + 1) / (float)n * Mathf.PI;
                var p0 = new Vector3(x + Mathf.Cos(a0) * r, y + Mathf.Sin(a0) * r, -3);
                var p1 = new Vector3(x + Mathf.Cos(a1) * r, y + Mathf.Sin(a1) * r, -3);
                var dir = (Vector2)(p1 - p0);
                float len = dir.magnitude * 1.15f;
                dir.Normalize();
                float delay = i / (float)n * 0.06f; // swept in quickly, one piece after the next
                float twist = i * 23f;
                Crystal(i % 2 == 0 ? IceBlue : IceDeep, 84, (fx, t) =>
                {
                    float grow = Mathf.Clamp01((t - delay) / 0.05f), melt = t > 0.7f ? 1 - (t - 0.7f) / 0.3f : 1;
                    Place(fx, p0 - new Vector3(dir.x, dir.y, 0) * len * 0.12f, dir, len * 1.1f * grow, 4.2f * melt * grow, twist);
                    if (t > 0.7f && UnityEngine.Random.value < 0.02f) Sparks(p0.x, p0.y - 1, IceBlue, 2, 0.6f, 12);
                    if (t > 0.1f && t < 0.7f && UnityEngine.Random.value < 0.006f) IceGlint(p0.x, p0.y, 4);
                });
            }
        }

        // Frozone's up throw: a tall block of ice shooting up out of the floor, then crumbling.
        // (a big crystal in the middle, two smaller ones leaning off it)
        void IcePillar(float x, float y, float h)
        {
            for (int k = 0; k < 3; k++)
            {
                float lean = k == 0 ? 0 : k == 1 ? -16 : 19, hk = k == 0 ? h * 1.15f : h * (k == 1 ? 0.55f : 0.45f);
                float wk = k == 0 ? 17 : 9, ox = k == 0 ? 0 : k == 1 ? -6 : 6;
                Crystal(k == 0 ? IceBlue : IceDeep, 46, (fx, t) =>
                {
                    float rise = Mathf.Min(1, t / 0.12f), gone = t > 0.7f ? 1 - (t - 0.7f) / 0.3f : 1;
                    float hh = hk * rise * gone;
                    var up = Quaternion.Euler(0, 0, lean) * Vector3.up;
                    Place(fx, new Vector3(x + ox, y - hk * 0.12f, -2 + k), up, hh, wk * (0.6f + 0.4f * gone), k * 25);
                });
            }
            Dust(x, y, 8, 8);
            Sparks(x, y + h * 0.5f, IceBlue, 10, 1.4f, 18);
            Later(10, () => IceGlint(x - 3, y + h * 0.7f, 7));
            Later(34, () => IceShards(x, y + h * 0.5f, 8, Vector2.up, Mathf.PI * 0.7f, 1.4f, 6, 26)); // crumbling
        }

        // Frozone's back throw: a thin wall of ice raised behind him (shattered by the throw: IceShatter).
        void IceWall(float x, float y, float h)
        {
            for (int k = 0; k < 3; k++) // a sheet of three crystals side by side, the middle one tallest
            {
                float hk = h * (k == 1 ? 1.1f : 0.8f), z = -1 + (k - 1) * 6;
                Crystal(new Color(0.78f, 0.94f, 1f), 18, (fx, t) =>
                {
                    float rise = Mathf.Min(1, t / 0.25f);
                    fx.go.transform.localPosition = new Vector3(x, y + hk * rise * 0.5f - 2, z);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 90, 0);
                    fx.go.transform.localScale = new Vector3(8, Mathf.Max(0.01f, hk * rise), 4);
                });
            }
        }

        // ...broken: shards of ice flying apart.
        void IceShatter(float x, float y)
        {
            for (int i = 0; i < 4; i++) IceShards(x, y + UnityEngine.Random.Range(-18f, 18f), 4, new Vector2(-0.6f, 0.5f), 1.3f, 2.4f, UnityEngine.Random.Range(4f, 8f), 30);
            for (int i = 0; i < 6; i++) IceFleck(x, y + UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.insideUnitCircle * 1.1f, UnityEngine.Random.Range(1.8f, 3f), 18);
            FrostPuff(x, y, Vector3.zero, 9, 20, 0.5f);
            Sparks(x, y, Color.white, 10, 2f, 16);
            shakeRequest = Mathf.Max(shakeRequest, 1.5f);
        }

        // Frozone's forward smash: a shard of ice punched up out of the floor (bigger ones further out).
        void IceShard(float x, float y, float size)
        {
            float h = 40 * size, w = 10 * size;
            for (int k = 0; k < 2; k++)
            {
                float lean = k == 0 ? -8 : 14;
                var col = k == 0 ? IceBlue : IceDeep;
                float hk = k == 0 ? h : h * 0.7f;
                Crystal(col, 50, (fx, t) =>
                {
                    float rise = Mathf.Min(1, t / 0.08f), sink = t > 0.72f ? 1 - (t - 0.72f) / 0.28f : 1;
                    float hh = hk * 1.15f * rise * sink;
                    var up = Quaternion.Euler(0, 0, lean) * Vector3.up;
                    Place(fx, new Vector3(x, y - hk * 0.1f, -2), up, hh, w * 1.3f * (k == 0 ? 1 : 0.7f), k * 40);
                });
            }
            Later(36, () => IceShards(x, y + h * 0.4f, 5, Vector2.up, Mathf.PI * 0.6f, 1.2f, 5 * size, 22)); // breaking up
            Dust(x, y, 6, 6 * size);
            Sparks(x, y + h * 0.4f, IceBlue, 6, 1.2f, 14);
            shakeRequest = Mathf.Max(shakeRequest, size);
        }

        // Rick's neutral air: his gravity belt throws out a quick blue bubble round his waist.
        void GravPulse(float x, float y, float r)
        {
            var c = new Color(0.4f, 0.75f, 1f);
            Flash(x, y, c, r * 0.8f, 14, 0.6f);
            ShockRing(x, y, r * 1.1f, 14, c, false);
            Later(3, () => ShockRing(x, y, r * 0.8f, 12, Color.white, false));
            Ring(x, y, c, r * 0.9f, 14);
            Sparks(x, y, new Color(0.7f, 0.9f, 1f), 8, 1.6f, 14);
        }

        // The crewmate's up special: a pale beam of light from high above, a few motes rising in it.
        void TractorBeam(float x, float y)
        {
            var c = new Color(0.65f, 0.95f, 1f);
            Spawn(PrimitiveType.Cylinder, c, true, 10, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(x, y + 150, 2);
                fx.go.transform.localScale = new Vector3(34, 160, 4);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.16f * Mathf.Sin(t * Mathf.PI)));
            });
            for (int i = 0; i < 2; i++)
            {
                var p0 = new Vector3(x + UnityEngine.Random.Range(-14f, 14f), y + UnityEngine.Random.Range(0f, 40f), -2);
                Spawn(PrimitiveType.Sphere, Color.white, true, 20, (fx, t) =>
                {
                    fx.go.transform.localPosition = p0 + Vector3.up * t * 30;
                    fx.go.transform.localScale = Vector3.one * 1.6f * (1 - t);
                    fx.mat.SetColor("_Color", new Color(1, 1, 1, 0.8f * (1 - t)));
                });
            }
        }

        // The crewmate's forward smash: a red laser beam straight out from his visor.
        void EyeLaser(float x, float y, float dx)
        {
            var red = new Color(1f, 0.15f, 0.12f);
            float x0 = x + Mathf.Sign(dx) * 8, x1 = x + dx;
            Spawn(PrimitiveType.Cube, red, true, 9, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3((x0 + x1) / 2, y, -3);
                fx.go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), 3.2f * (1 - t * 0.6f), 3.2f);
                fx.mat.SetColor("_Color", new Color(red.r, red.g, red.b, 0.95f * (1 - t)));
            });
            Spawn(PrimitiveType.Cube, Color.white, true, 9, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3((x0 + x1) / 2, y, -3.5f);
                fx.go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), 1.1f, 1.1f);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, 0.9f * (1 - t)));
            });
            Flash(x0, y, red, 5, 8);
            Sparks(x1, y, red, 6, 1.4f, 12);
        }

        // A pop of light and sparks (shots fading out, muzzle flashes).
        // A fighter's entrance before the match (GameLoop: the generic one, until each has their own): a flash of their
        // colour where they appear, high up, as they drop in...
        public void EntranceAppear(float x, float y, float height, Color c)
        {
            Flash(x, y + height * 0.6f, Color.Lerp(c, Color.white, 0.55f), height * 0.45f, 14);
            Sparks(x, y + height * 0.6f, c, 10, 1.6f, 18);
        }

        // ...and the dust and a ring where they land.
        public void EntranceLand(float x, float y, Color c)
        {
            Dust(x, y, 8, 12);
            Ring(x, y + 0.5f, c, 22, 18, true);
        }

        public void Burst(float x, float y, Color c, float size)
        {
            Flash(x, y, Color.Lerp(c, Color.white, 0.5f), size, 10);
            Sparks(x, y, c, 6, 1.4f, 14);
        }

        // Lightning strike: a jagged white-hot bolt down from above onto the spot.
        void Bolt(float x, float y)
        {
            var hot = new Color(1f, 0.97f, 0.7f);
            const int n = 7;
            float top = y + 90, px = x, py = top;
            for (int i = 1; i <= n; i++)
            {
                float nx = i == n ? x : x + UnityEngine.Random.Range(-7f, 7f), ny = top - (top - y) * i / n;
                var a = new Vector3(px, py, -3);
                var b = new Vector3(nx, ny, -3);
                Spawn(PrimitiveType.Cube, hot, true, 12, (fx, t) =>
                {
                    fx.go.transform.localPosition = (a + b) / 2;
                    fx.go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                    fx.go.transform.localScale = new Vector3(2.4f * (1 - t) + 0.4f, (b - a).magnitude, 2.4f * (1 - t) + 0.4f);
                    fx.mat.SetColor("_Color", new Color(hot.r, hot.g, hot.b, t < 0.5f ? 1 : (1 - t) * 2));
                });
                px = nx;
                py = ny;
            }
            Flash(x, y + 4, hot, 12, 14);
            Sparks(x, y + 3, hot, 12, 2.4f, 16);
            shakeRequest = Mathf.Max(shakeRequest, 1.5f);
        }

        // A burst of flames: tongues of fire licking up (big red-orange ones behind, smaller gold ones in front), a few puffs
        // of toon fire rising off them, and embers.
        void Fire(float x, float y, float size)
        {
            if (lowFx) // (Low performance: a few orange-yellow balls rising and shrinking)
            {
                for (int i = 0; i < 4; i++)
                {
                    var c = Color.Lerp(new Color(1f, 0.35f, 0.08f), new Color(1f, 0.85f, 0.25f), UnityEngine.Random.value);
                    var p0 = new Vector3(x + UnityEngine.Random.Range(-1f, 1f) * size * 0.5f, y, -3);
                    float vy = UnityEngine.Random.Range(0.8f, 1.6f), s0 = size * UnityEngine.Random.Range(0.4f, 0.8f);
                    Spawn(PrimitiveType.Sphere, c, true, 22, (fx, t) =>
                    {
                        fx.go.transform.localPosition = p0 + new Vector3(0, vy * 22 * t, 0);
                        fx.go.transform.localScale = Vector3.one * s0 * (1 - t * 0.7f);
                        fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t));
                    });
                }
                return;
            }
            for (int i = 0; i < 7; i++)
            {
                bool front = i >= 4;
                var c = front ? Color.Lerp(FlameGold, FireHot, UnityEngine.Random.value * 0.5f) : Color.Lerp(FlameRed, FireOrange, UnityEngine.Random.value);
                float s0 = size * (front ? UnityEngine.Random.Range(0.25f, 0.4f) : UnityEngine.Random.Range(0.38f, 0.6f));
                var drift = new Vector2(UnityEngine.Random.Range(-0.05f, 0.05f), UnityEngine.Random.Range(0.6f, 1.2f) * size * 0.05f);
                FlameTongue(x + UnityEngine.Random.Range(-0.5f, 0.5f) * size, y + s0 * 0.6f, -Mathf.PI / 2 + UnityEngine.Random.Range(-0.25f, 0.25f), s0, c,
                    UnityEngine.Random.Range(16f, 24f), drift, front ? -3.2f : -2.8f);
            }
            for (int i = 0; i < 3; i++)
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + UnityEngine.Random.Range(-0.4f, 0.4f) * size, y + size * 0.4f, -2.5f),
                    vel = new Vector3(0, size * 0.035f, 0), drag = 0.95f, rise = size * 0.01f,
                    size = size * UnityEngine.Random.Range(0.2f, 0.3f), grow = 0.4f, life = UnityEngine.Random.Range(12f, 16f), erodeFrom = 0.15f, cool = 0.8f,
                    lit0 = FireHot, lit1 = new Color(1f, 0.42f, 0.1f), shade0 = FireOrange, shade1 = new Color(0.6f, 0.14f, 0.04f),
                });
            Embers(x, y + size * 0.5f, new Vector2(0, 0.6f), 2 + (int)(size * 0.25f), Mathf.Max(0.8f, size * 0.09f));
        }

        static readonly Color AirWhite = new Color(0.92f, 0.97f, 1f), Stone = new Color(0.55f, 0.47f, 0.38f);
        static readonly Color Psy = new Color(0xB6 / 255f, 0x5C / 255f, 1f), PsyPale = new Color(0xF0 / 255f, 0xD5 / 255f, 1f); // Darwin's psychic force (his palette: bright particles #B65CFF, impact core #F0D5FF)
        static readonly string[] GateNames = { "GATE OF OPENING!", "GATE OF HEALING!", "GATE OF LIFE!", "GATE OF PAIN!" };

        // Aang's water geyser: a column of blue water shooting up and splashing out.
        void Geyser(float x, float y)
        {
            Droplets(x, y, new Color(0.3f, 0.6f, 1f), 14, Vector2.up, 0.18f, 4.2f, 2.6f, 26, 0.16f);
            Droplets(x, y, new Color(0.7f, 0.9f, 1f), 10, Vector2.up, 0.35f, 3.4f, 1.6f, 24, 0.16f);
            Droplets(x, y + 40, new Color(0.55f, 0.82f, 1f), 10, Vector2.up, 1.3f, 1.8f, 1.5f, 22, 0.14f); // spray off the top
            for (int i = 0; i < 4; i++) // white water foaming at its foot
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + UnityEngine.Random.Range(-5f, 5f), y + 2, -2.5f), vel = new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), 0.3f, 0), drag = 0.9f,
                    size = UnityEngine.Random.Range(2.5f, 4f), grow = 1f, life = UnityEngine.Random.Range(14f, 20f), erodeFrom = 0.2f,
                    lit0 = PuffWhite, lit1 = PuffWhite, shade0 = new Color(0.55f, 0.75f, 0.98f), shade1 = new Color(0.55f, 0.75f, 0.98f),
                });
            Ring(x, y + 1, new Color(0.45f, 0.75f, 1f), 14, 18, true);
            Sparks(x, y + 30, new Color(0.6f, 0.85f, 1f), 12, 2f, 20);
        }

        // Rock Lee's open gates: green flame licking up round him, more of it the more gates are open.
        void GateAura(float x, float y, float height, int gates)
        {
            var c = Color.Lerp(new Color(0.25f, 0.95f, 0.35f), new Color(0.75f, 1f, 0.6f), UnityEngine.Random.value);
            var p0 = new Vector3(x + UnityEngine.Random.Range(-0.3f, 0.3f) * height, y + UnityEngine.Random.Range(0.05f, 0.85f) * height, -3);
            float s0 = height * UnityEngine.Random.Range(0.08f, 0.13f) * (0.8f + gates * 0.1f);
            FlameTongue(p0.x, p0.y, -Mathf.PI / 2 + UnityEngine.Random.Range(-0.3f, 0.3f), s0 * 0.75f, new Color(c.r, c.g, c.b) * 0.8f, 18,
                new Vector2(0, height * 0.35f / 18f), -3);
        }

        // Crazy Dave's fume-shroom: a spurt of purple fumes blown the way he faces, billowing out and fading.
        void Fumes(float x, float y, float dir)
        {
            for (int i = 0; i < 7; i++)
            {
                var p0 = new Vector3(x, y, -3) + new Vector3(UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(-2f, 2f), 0);
                var drift = new Vector3(dir * UnityEngine.Random.Range(22f, 34f), UnityEngine.Random.Range(-5f, 5f), 0);
                float s0 = UnityEngine.Random.Range(5f, 8f), delay = i * 0.06f;
                var c = Color.Lerp(new Color(0.55f, 0.25f, 0.8f), new Color(0.8f, 0.5f, 1f), UnityEngine.Random.value);
                Spawn(PrimitiveType.Sphere, c, false, 26, (fx, t) =>
                {
                    float u = Mathf.Clamp01((t - delay) / (1 - delay));
                    fx.go.transform.localPosition = p0 + drift * Mathf.Sqrt(u);
                    fx.go.transform.localScale = Vector3.one * s0 * (0.6f + u * 1.8f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, t < delay ? 0 : 0.6f * (1 - u)));
                });
            }
        }

        // Hypnotized (Crazy Dave's hypno-shroom): pink and purple spirals swirling round the head.
        void HypnoSwirl(float x, float y, float size)
        {
            for (int i = 0; i < 2; i++)
            {
                float a0 = UnityEngine.Random.value * Mathf.PI * 2, spin = i == 0 ? 1 : -1;
                var c = i == 0 ? new Color(1f, 0.4f, 0.85f) : new Color(0.6f, 0.35f, 1f);
                Spawn(PrimitiveType.Sphere, c, true, 22, (fx, t) =>
                {
                    float a = a0 + spin * t * Mathf.PI * 2.5f, r = size * (0.25f + 0.55f * t);
                    fx.go.transform.localPosition = new Vector3(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r * 0.45f + t * size * 0.3f, -4);
                    fx.go.transform.localScale = Vector3.one * size * 0.14f * (1 - t * 0.6f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.9f * (1 - t)));
                });
            }
        }

        // His chomper's burp: a cloud of green gas.
        void Burp(float x, float y)
        {
            for (int i = 0; i < 8; i++)
            {
                var p0 = new Vector3(x, y, -3);
                var drift = new Vector3(UnityEngine.Random.Range(-8f, 8f), UnityEngine.Random.Range(4f, 14f), 0);
                float s0 = UnityEngine.Random.Range(5f, 9f);
                var c = Color.Lerp(new Color(0.55f, 0.8f, 0.3f), new Color(0.75f, 0.9f, 0.45f), UnityEngine.Random.value);
                Spawn(PrimitiveType.Sphere, c, false, 30, (fx, t) =>
                {
                    fx.go.transform.localPosition = p0 + drift * Mathf.Sqrt(t);
                    fx.go.transform.localScale = Vector3.one * s0 * (0.7f + t * 1.5f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.55f * (1 - t)));
                });
            }
        }

        // A ninja smoke puff: a few grey balls swelling and fading.
        // Frosty mist: pale blue puffs drifting the way it's blown (dx, dy), spreading and fading; frost: Frozone's, with
        // flecks of ice twinkling in it.
        void Mist(float x, float y, float dx, float dy, bool frost = false)
        {
            var dir = new Vector3(dx, dy, 0);
            for (int i = 0; i < (frost ? 6 : 4); i++)
            {
                var off = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), 0) * (frost ? 5f : 4f);
                var drift = dir * UnityEngine.Random.Range(10f, 18f) + new Vector3(dy, dx, 0) * UnityEngine.Random.Range(-5f, 5f);
                float s0 = UnityEngine.Random.Range(5f, 9f);
                // Frozone's frost: thick, foamy white you can hardly see through, over a wider pale haze
                if (frost) FoamPuff(x + off.x, y + off.y, drift * 0.08f, s0 * 0.55f, 26);
                FrostPuff(x + off.x, y + off.y, drift * 0.09f, s0 * (frost ? 0.6f : 0.4f), 24, frost ? 0.75f : 0.6f); // (slowing as it goes: it drifts about 11 frames of that)
                if (frost && i % 2 == 0) IceFleck(x + off.x, y + off.y, drift / 24f, UnityEngine.Random.Range(1.2f, 2f), 20);
            }
        }

        // Dollar bills fluttering out and drifting down, turning over (Mr. Monopoly's money bag, briefcase, Bank Error).
        void Bills(float x, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float vx = UnityEngine.Random.Range(-1.4f, 1.4f), vy = UnityEngine.Random.Range(0.6f, 1.8f), spin = UnityEngine.Random.Range(-14f, 14f);
                var p = new Vector3(x, y, -3 + UnityEngine.Random.Range(-2f, 2f));
                var c = Color.Lerp(new Color(0.42f, 0.7f, 0.38f), new Color(0.6f, 0.82f, 0.5f), UnityEngine.Random.value);
                Spawn(PrimitiveType.Cube, c, false, 46, (fx, t) =>
                {
                    vy = Mathf.Max(-0.45f, vy - 0.06f);
                    vx *= 0.97f;
                    p += new Vector3(vx + Mathf.Sin(t * 14 + spin) * 0.25f, vy, 0) * 0.5f;
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localRotation = Quaternion.Euler(t * spin * 40, t * spin * 25, t * spin * 30);
                    fx.go.transform.localScale = new Vector3(4.4f, 2f, 0.12f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, t < 0.75f ? 1 : 1 - (t - 0.75f) / 0.25f));
                });
            }
        }

        // White feathers shaken loose, drifting down (Mr. Monopoly's angel wings).
        void Feathers(float x, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float vx = UnityEngine.Random.Range(-0.8f, 0.8f), sway = UnityEngine.Random.Range(0f, 6f);
                var p = new Vector3(x + UnityEngine.Random.Range(-6f, 6f), y + UnityEngine.Random.Range(-4f, 4f), -3);
                Spawn(PrimitiveType.Sphere, new Color(1f, 1f, 0.97f), false, 50, (fx, t) =>
                {
                    p += new Vector3(vx + Mathf.Sin(t * 10 + sway) * 0.35f, -0.25f, 0) * 0.5f;
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 10 + sway) * 40);
                    fx.go.transform.localScale = new Vector3(2.6f, 0.7f, 0.3f);
                    fx.mat.SetColor("_Color", new Color(1f, 1f, 0.97f, 1 - t));
                });
            }
        }

        // --- Toon smoke (PuffBatch, the ToonSmoke shader) ---------------------------------------------------------
        // Soft white puffs with cool blue-grey shadows (Smash's smoke), warm grey dust, and explosion fire that cools to
        // dark grey smoke.
        static readonly Color PuffWhite = Color.white, PuffShade = new Color(0.74f, 0.79f, 0.92f);
        static readonly Color DustLit = new Color(0.93f, 0.9f, 0.84f), DustShade = new Color(0.7f, 0.65f, 0.62f);

        // A cloud of a few round puffs swelling out from (x, y), breaking up as they go (more puffs for a bigger cloud).
        public void Smoke(float x, float y, float size)
        {
            int n = Mathf.Clamp(5 + (int)(size * 0.25f), 5, 12);
            for (int i = 0; i < n; i++)
            {
                var off = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-0.6f, 1f), 0) * size * 0.6f;
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x, y, -4 + UnityEngine.Random.Range(-1f, 1f)) + off * 0.6f,
                    vel = off * 0.1f, drag = 0.9f, rise = size * 0.012f,
                    size = size * UnityEngine.Random.Range(0.6f, 1f) * 0.32f, grow = 1.3f,
                    life = 26 * UnityEngine.Random.Range(0.85f, 1.15f), erodeFrom = 0.35f,
                    lit0 = PuffWhite, lit1 = PuffWhite, shade0 = PuffShade, shade1 = PuffShade,
                    spin = UnityEngine.Random.Range(-0.02f, 0.02f),
                });
            }
        }

        // --- Explosions (Smash style) ----------------------------------------------------------------------------------
        // Four beats. The flash: bigger than the blast, rays streaking out white with light blue edges, dark ink streaks
        // between them and shockwave rings so it reads against any background, a flare star, a brief screen flash and a
        // hard shake. The fireball: crisp yellow-white fire bursting out of the middle, cooling to orange, sparks flying.
        // The smoke: black smoke rolling up behind it as the fire dies down, the last flames flickering on in it like
        // echoes. The pop: a few quick flashes as it clears. On the ground the shockwave runs along the floor, dust is
        // pushed out to either side and rubble flies up. r: the blast's radius.
        static readonly Color BlastBlue = new Color(0.55f, 0.82f, 1f), BlastInk = new Color(0.06f, 0.08f, 0.18f);
        static readonly Color FireHot = new Color(1f, 0.97f, 0.7f), FireOrange = new Color(1f, 0.5f, 0.12f);
        static readonly Color SootLit = new Color(0.27f, 0.25f, 0.28f), SootShade = new Color(0.12f, 0.11f, 0.14f);

        void Explosion(float x, float y, float r)
        {
            float s = r / 20;
            float? floor = FloorUnder(x, y, r * 0.6f);
            if (floor != null) y = Mathf.Max(y, floor.Value + r * 0.3f); // (the cloud sits on the floor, not in it)

            // 1. the flash
            Flash(x, y, Color.white, r * 1.4f, 7);
            Flash(x, y, BlastBlue, r * 2f, 11, 0.5f);
            StarBurst(x, y, Color.white, r * 1.2f, 9);
            float a0 = UnityEngine.Random.value * Mathf.PI * 2;
            const int rays = 12;
            for (int i = 0; i < rays; i++)
            {
                float a = a0 + (i + UnityEngine.Random.Range(-0.25f, 0.25f)) * Mathf.PI * 2 / rays;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float len = r * UnityEngine.Random.Range(1.3f, 2.2f);
                Streak(x, y, d, len * 1.08f, 2.6f * s, BlastBlue, 9); // its light blue edge
                Streak(x, y, d, len, 1.2f * s, Color.white, 8);        // the white-hot ray
                if (i % 2 == 0) // a dark ink streak between rays: it reads on a white background too
                {
                    float b = a + Mathf.PI / rays;
                    Streak(x, y, new Vector2(Mathf.Cos(b), Mathf.Sin(b)), len * 0.75f, 0.8f * s, BlastInk, 8, false);
                }
            }
            ShockRing(x, floor ?? y, r * 2.4f, 14, Color.white, floor != null);
            ShockRing(x, floor ?? y, r * 1.6f, 12, BlastInk, floor != null, false);
            ScreenFlash(new Color(0.92f, 0.97f, 1f), Mathf.Clamp(0.12f + 0.006f * r, 0.12f, 0.3f), 5);
            shakeRequest = Mathf.Max(shakeRequest, Mathf.Min(5, 2 + r / 12));

            // 2. the fireball
            Fireball(x, y, r);
            Blast(x, y, r * 1.15f, FireOrange, 20);
            for (int i = 0; i < 5; i++) Jet(x, y, UnityEngine.Random.Range(0f, 360f), r * UnityEngine.Random.Range(1.2f, 1.8f), 0.16f, FireOrange, 14, i);
            Sparks(x, y, FireOrange, 14 + (int)(6 * s), 2.8f * s, 22);
            Sparks(x, y, FireHot, 8, 3.6f * s, 12);

            // 3. the smoke, and the fire's echoes flickering on in it
            Later(4, () => Soot(x, y, r));
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector2(x, y) + UnityEngine.Random.insideUnitCircle * r * 0.45f;
                Later(8 + i * 3 + UnityEngine.Random.Range(0f, 2f), () => FireEcho(p.x, p.y, r));
            }
            // 4. pop-pop as it clears
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector2(x, y + r * 0.3f) + UnityEngine.Random.insideUnitCircle * r * 0.7f;
                Later(26 + i * 3 + UnityEngine.Random.Range(0f, 2f), () =>
                {
                    Flash(p.x, p.y, Color.white, r * 0.18f, 5);
                    StarBurst(p.x, p.y, BlastBlue, r * 0.2f, 6);
                });
            }

            if (floor != null)
            {
                float fy = floor.Value, scale = 4 * s;
                Ring(x, fy + 0.5f, new Color(1f, 0.92f, 0.75f), r * 1.6f, 16, true);
                FootPuffs(x - r * 0.3f, fy, -0.7f * scale, 6, scale * 0.38f, r * 0.3f);
                FootPuffs(x + r * 0.3f, fy, 0.7f * scale, 6, scale * 0.38f, r * 0.3f);
                Debris(x, fy + 1, 10 + (int)(4 * s), 1.1f * s, 1.6f * s);
            }
        }

        // The fireball: hot yellow-white puffs bursting out of the middle, cooling to orange as they break up.
        void Fireball(float x, float y, float r)
        {
            int n = Mathf.Clamp(6 + (int)(r * 0.15f), 6, 12);
            for (int i = 0; i < n; i++)
            {
                var dir = UnityEngine.Random.insideUnitCircle;
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + dir.x * r * 0.25f, y + dir.y * r * 0.25f, -1 + UnityEngine.Random.Range(-1f, 1f)),
                    vel = (Vector3)dir * r * 0.09f, drag = 0.86f, rise = r * 0.006f,
                    size = r * UnityEngine.Random.Range(0.26f, 0.36f), grow = 1.1f,
                    life = UnityEngine.Random.Range(18f, 24f), erodeFrom = 0.35f,
                    lit0 = FireHot, lit1 = new Color(0.95f, 0.42f, 0.12f), cool = 0.7f,
                    shade0 = FireOrange, shade1 = new Color(0.5f, 0.16f, 0.06f),
                    spin = UnityEngine.Random.Range(-0.04f, 0.04f),
                });
            }
        }

        // Black smoke rolling out and up behind the fire, breaking up into its middle.
        void Soot(float x, float y, float r)
        {
            int n = Mathf.Clamp(7 + (int)(r * 0.2f), 7, 15);
            for (int i = 0; i < n; i++)
            {
                float a = (i + UnityEngine.Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2 / n;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x, y, 1.5f + UnityEngine.Random.Range(-1f, 1f)) + dir * r * UnityEngine.Random.Range(0.15f, 0.4f),
                    vel = dir * r * 0.04f, drag = 0.9f, rise = r * 0.015f,
                    size = r * UnityEngine.Random.Range(0.26f, 0.36f), grow = 1.3f,
                    life = UnityEngine.Random.Range(32f, 42f), erodeFrom = 0.35f,
                    lit0 = SootLit, lit1 = SootLit, shade0 = SootShade, shade1 = SootShade,
                    spin = UnityEngine.Random.Range(-0.03f, 0.03f),
                });
            }
        }

        // One of the last flames flickering up in the smoke: a small quick fire puff and its glow.
        void FireEcho(float x, float y, float r)
        {
            puffs.Add(new PuffBatch.Puff
            {
                pos = new Vector3(x, y, -2), vel = new Vector3(0, r * 0.01f, 0),
                size = r * UnityEngine.Random.Range(0.14f, 0.2f), grow = 0.6f,
                life = UnityEngine.Random.Range(9f, 12f), erodeFrom = 0.15f,
                lit0 = new Color(1f, 0.85f, 0.4f), lit1 = new Color(1f, 0.55f, 0.15f),
                shade0 = new Color(0.95f, 0.42f, 0.1f), shade1 = new Color(0.7f, 0.22f, 0.06f),
            });
            Flash(x, y, FireOrange, r * 0.25f, 6, 0.4f);
        }

        // A thin ring sweeping out (an explosion's shockwave); flat: lying along the floor.
        void ShockRing(float x, float y, float size, float life, Color c, bool flat, bool additive = true, float z = -2.5f)
        {
            MeshFx(RingMesh(), c, additive, life, (fx, t) =>
            {
                float e = 1 - (1 - t) * (1 - t);
                fx.go.transform.localPosition = new Vector3(x, y, z);
                fx.go.transform.localRotation = flat ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;
                fx.go.transform.localScale = Vector3.one * size * (0.15f + 0.85f * e);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.85f * (1 - t)));
            });
        }

        // A preset's screen flash (AttackEffectProfile.screenFlash): never brighter than half, never more than one every 12 frames
        // (a flurry of hits doesn't strobe the screen).
        float lastPresetFlash = -99;

        void PresetFlash(AttackEffectProfile p)
        {
            if (clock - lastPresetFlash < 12) return;
            lastPresetFlash = clock;
            ScreenFlash(p.flashColor, Mathf.Min(0.5f, p.screenFlash), 6);
        }

        // The whole screen flashing for a moment (on the KO layer, over everything). Soft: it tints the fight, it never hides it.
        void ScreenFlash(Color c, float alpha, float life)
        {
            if (BrawlCircuit.Render.PostFx.reducedFlashes) return;
            alpha = Mathf.Min(alpha * 0.65f, 0.26f);
            life *= 1.3f;
            PlaceKoLayer();
            KoPiece(DiscMesh(), c, true, -2, life, (fx, t) =>
            {
                fx.go.transform.localPosition = Vector3.zero;
                fx.go.transform.localScale = Vector3.one * 4; // (1 unit is half the screen's height)
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, alpha * (1 - t)));
            });
        }

        // Rubble thrown up off the floor: dark grey and brown chunks tumbling up and falling back.
        static readonly Color[] Rubble = { new Color(0.32f, 0.3f, 0.3f), new Color(0.45f, 0.36f, 0.28f), new Color(0.2f, 0.19f, 0.2f) };

        void Debris(float x, float y, int count, float size, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                var c = Rubble[i % Rubble.Length];
                float sz = size * UnityEngine.Random.Range(0.5f, 1.1f);
                var v = new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(0.8f, 1.8f)) * speed;
                var spin = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(6f, 16f);
                var p0 = new Vector3(x + UnityEngine.Random.Range(-2f, 2f) * size, y, UnityEngine.Random.Range(-4f, 2f));
                float life = UnityEngine.Random.Range(26f, 40f);
                Spawn(PrimitiveType.Cube, c, false, life, (fx, t) =>
                {
                    float f = t * life;
                    fx.go.transform.localPosition = p0 + new Vector3(v.x * f, v.y * f - 0.09f * f * f, 0);
                    fx.go.transform.localRotation = Quaternion.Euler(spin * f);
                    fx.go.transform.localScale = Vector3.one * sz * (t < 0.75f ? 1 : 1 - (t - 0.75f) * 4);
                });
            }
        }

        // Shards of glass (breakable glass walls): thin pale violet / blue / white plates spinning off from a pane, flung
        // `dir` (+1 / -1: along x), falling, glinting as they turn.
        static readonly Color[] GlassTints = { new Color(0.86f, 0.9f, 1f, 0.9f), new Color(0.7f, 0.6f, 0.95f, 0.85f), new Color(0.95f, 0.8f, 1f, 0.85f) };

        void GlassBits(float x, float y, int dir, int count, float power)
        {
            for (int i = 0; i < count; i++)
            {
                var c = GlassTints[i % GlassTints.Length];
                float sz = UnityEngine.Random.Range(2.5f, 9f) * Mathf.Sqrt(power);
                var v = new Vector3(dir * UnityEngine.Random.Range(0.4f, 3.2f) * power, UnityEngine.Random.Range(-0.6f, 1.8f) * power, UnityEngine.Random.Range(-1.2f, 1.2f));
                var spin = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(8f, 22f);
                var p0 = new Vector3(x, y + UnityEngine.Random.Range(-40f, 40f) * power * 0.6f, UnityEngine.Random.Range(-12f, 12f));
                float life = UnityEngine.Random.Range(28f, 54f);
                Spawn(PrimitiveType.Cube, c, false, life, (fx, t) =>
                {
                    float f = t * life;
                    fx.go.transform.localPosition = p0 + new Vector3(v.x * f, v.y * f - 0.06f * f * f, v.z * f);
                    fx.go.transform.localRotation = Quaternion.Euler(spin * f);
                    float s = sz * (t < 0.8f ? 1 : 1 - (t - 0.8f) * 5);
                    fx.go.transform.localScale = new Vector3(s, s * 0.7f, 0.4f);
                });
            }
        }

        // The floor (its height) under (x, y), if it's no more than `within` below; null in the air.
        float? FloorUnder(float x, float y, float within)
        {
            if (fxWorld == null) return null;
            float? best = null;
            foreach (var sf in fxWorld.Stage.surfaces)
            {
                if (x < sf.x1 || x > sf.x2) continue;
                float fy = (float)sf.YAt(x);
                if (y >= fy - 2 && y - fy <= within && (best == null || fy > best.Value)) best = fy;
            }
            return best;
        }

        // Something to do a few frames from now (an explosion's later beats).
        readonly List<(float at, Action act)> later = new List<(float, Action)>();
        float clock;

        void Later(float frames, Action act)
        {
            var queuedUnder = look; // (it's drawn under the preset it was queued under)
            if (queuedUnder != null)
            {
                var plain = act;
                act = () =>
                {
                    var was = look;
                    look = queuedUnder;
                    try { plain(); }
                    finally { look = was; }
                };
            }
            if (seeding > 0) // (queued by a seeded preview: it draws the same every time too)
            {
                int seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
                var unseeded = act;
                act = () => Seeded(seed, unseeded);
            }
            later.Add((clock + frames, act));
        }

        void Sparks(float x, float y, Color c, int count, float speed, float life = 16)
        {
            if (whiteSwing) return; // (a swing: only its white arcs, EffectsView.Anime.cs)
            if (FancyOn) { Spray(x, y, 90, 180, count, speed * 1.1f, c, life * 1.2f, 0.75f + 0.12f * speed, 0.035f); return; }
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2, v = speed * (0.4f + UnityEngine.Random.value * 0.8f);
                float vx = Mathf.Cos(a) * v, vy = Mathf.Sin(a) * v;
                var p = new Vector3(x, y, -3);
                Spawn(PrimitiveType.Cube, c, true, life, (fx, t) =>
                {
                    p += new Vector3(vx, vy, 0) * 0.5f;
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
                    fx.go.transform.localScale = new Vector3(2.2f * (1 - t) + 0.2f, 0.35f, 0.35f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t));
                });
            }
        }

        // Little dust puffs kicked out along the floor (a dash, a landing): they scoot out, swell and break up fast.
        void Dust(float x, float y, int count, float spread = 3)
        {
            for (int i = 0; i < count; i++)
            {
                float side = UnityEngine.Random.value - 0.5f;
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + side * spread, y + 1f, (UnityEngine.Random.value - 0.5f) * 6),
                    vel = new Vector3(side * (0.5f + spread * 0.15f), UnityEngine.Random.value * 0.15f, 0), drag = 0.91f, rise = 0.03f,
                    size = UnityEngine.Random.Range(0.9f, 1.3f) * (0.8f + spread * 0.04f), grow = 1.6f,
                    life = UnityEngine.Random.Range(18f, 24f), erodeFrom = 0.2f,
                    lit0 = DustLit, lit1 = DustLit, shade0 = DustShade, shade1 = DustShade,
                });
            }
        }

        // White dust puffs at the feet pushed along the floor at vx (running, jumping, landing, braking; an explosion on
        // the ground). radius: a puff's size at birth.
        // the ground, pushed sideways: sharp dust flung ahead of it along the floor (DirDust), so it reads as shoved away.
        // Floor dust is soft and see-through, small and quick (8 to 12 frames), and few at a time: it marks the step or the
        // landing without hiding the feet (MultiVersus-style light effects; the solid toon puffs stacked into opaque lumps).
        const int DustMax = 2;             // puffs one call adds at most (a call is one side of one step / landing)
        const float DustSize = 0.75f, DustOpacity = 0.55f;

        void FootPuffs(float x, float y, float vx, int count, float radius, float spread)
        {
            count = Mathf.Min(count, DustMax);
            radius *= DustSize;
            if (Mathf.Abs(vx) > 0.05f) DirDust(x, y, Mathf.Sign(vx), count + 1, Mathf.Abs(vx) * 2f + radius * 0.25f, radius * 0.4f);
            for (int i = 0; i < count; i++)
                haze.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + UnityEngine.Random.Range(-0.5f, 0.5f) * spread, y + radius * 0.6f, UnityEngine.Random.Range(-2f, 2f)),
                    vel = new Vector3(vx * UnityEngine.Random.Range(0.7f, 1.35f), UnityEngine.Random.Range(0.01f, 0.04f) * radius, 0), drag = 0.88f, rise = 0.008f * radius,
                    size = radius * UnityEngine.Random.Range(0.85f, 1.15f), grow = 1.1f,
                    life = UnityEngine.Random.Range(9f, 12f), erodeFrom = 0.3f, opacity = DustOpacity,
                    lit0 = PuffWhite, lit1 = PuffWhite, shade0 = PuffShade, shade1 = PuffShade,
                    spin = UnityEngine.Random.Range(-0.03f, 0.03f),
                });
        }

        // A fighter's size for their movement dust (height / 15), and the size of its puffs at that.
        float MoveSize(int port)
        {
            var f = FxFighter(port);
            return (f != null ? (float)GameData.Character(f).height : 45) / 15f;
        }
        const float MoveDust = 1.5f;

        // How many puffs a fighter of this MoveSize kicks up where an average one (50 tall) kicks up n: a big body raises
        // more smoke as well as bigger puffs (up to half as many again), a small one a little less.
        static int SizedCount(int n, float size) => Mathf.Max(1, Mathf.RoundToInt(n * Mathf.Clamp(size / 3.33f, 0.8f, 1.5f)));

        // Landing on their feet: a cloud thrown well out to either side of them, bigger and slower from high up.
        void LandPuffs(float x, float y, int port, bool heavy)
        {
            float size = MoveSize(port);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                StepCloud(port, x + dir * size * (heavy ? 2.4f : 1.6f), y, dir, heavy ? 1.05f : 0.7f, heavy ? 1 : 1.2f);
                DirDust(x + dir * size, y, dir, heavy ? 4 : 2, 1.8f * size, size * 0.45f);
            }
        }

        // Smoke shoved hard along the floor from the feet, `dir` (+1 / -1): it shoots out and stops dead (a lot of drag) and
        // breaks up quickly (a shield going up, a hit on it). radius: a puff's size at birth.
        void SharpPuffs(float x, float y, float dir, int count, float radius, float speed)
        {
            count = Mathf.Min(count, DustMax);
            radius *= DustSize;
            DirDust(x, y, dir, count + 1, speed * 1.5f, radius * 0.4f);
            for (int i = 0; i < count; i++)
                haze.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + dir * radius * UnityEngine.Random.Range(0.1f, 0.7f), y + radius * 0.55f, UnityEngine.Random.Range(-2f, 2f)),
                    vel = new Vector3(dir * speed * UnityEngine.Random.Range(0.8f, 1.4f), UnityEngine.Random.Range(0f, 0.05f) * radius, 0), drag = 0.82f, rise = 0.004f * radius,
                    size = radius * UnityEngine.Random.Range(0.7f, 1.1f), grow = 1.0f,
                    life = UnityEngine.Random.Range(8f, 11f), erodeFrom = 0.15f, opacity = DustOpacity,
                    lit0 = PuffWhite, lit1 = PuffWhite, shade0 = PuffShade, shade1 = PuffShade,
                    spin = UnityEngine.Random.Range(-0.04f, 0.04f),
                });
        }

        // A quick sharp glint: a faint aura, a little star with thin rays shooting out of it, a few sparkles. Cobalt for a
        // fighter bringing out an item or using an ability (Ability*), yellow-green for picking one up (Pickup*).
        static readonly Color AbilityAura = new Color(0f, 0.28f, 0.8f), AbilityRay = new Color(0.62f, 0.86f, 1f), AbilitySparkle = new Color(0.85f, 0.95f, 1f);
        static readonly Color AbilityTwinkle = new Color(0.35f, 0.7f, 1f);
        static readonly Color PickupAura = new Color(0.72f, 0.95f, 0.25f), PickupRay = new Color(0.62f, 0.86f, 1f), PickupSparkle = new Color(0.65f, 1f, 0.65f);

        // ability: an item brought out / something thrown or fired: a smaller aura, and always one or two quick blue
        // twinkles about as big as it.
        void Glint(float x, float y, float size, Color aura, Color ray, Color sparkle, bool ability = false)
        {
            float auraR = size * (ability ? 1.26f : 1.8f);
            Flash(x, y, aura, auraR, 16, 0.22f);
            if (ability)
            {
                var twinkle = aura == AbilityAura ? AbilityTwinkle : sparkle;
                int n = UnityEngine.Random.value < 0.5f ? 1 : 2;
                for (int i = 0; i < n; i++)
                {
                    float ox = UnityEngine.Random.Range(-0.5f, 0.5f) * size, oy = UnityEngine.Random.Range(-0.5f, 0.5f) * size;
                    float tw = auraR * UnityEngine.Random.Range(1.1f, 1.5f), rot = UnityEngine.Random.Range(-15f, 15f);
                    if (i == 0) Twinkle(x + ox, y + oy, tw, twinkle, 7, rot);
                    else Later(2, () => Twinkle(x + ox, y + oy, tw * 0.8f, twinkle, 6, rot + 20));
                }
            }
            StarBurst(x, y, Color.Lerp(ray, Color.white, 0.5f), size * 0.45f, 9);
            float a0 = UnityEngine.Random.Range(-0.3f, 0.3f);
            for (int i = 0; i < 8; i++)
            {
                float a = a0 + i * Mathf.PI / 4;
                bool main = i % 2 == 0; // four long rays, four short ones between them
                Streak(x, y, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), size * (main ? UnityEngine.Random.Range(1.4f, 1.9f) : UnityEngine.Random.Range(0.6f, 0.9f)),
                    main ? 0.5f : 0.3f, main ? ray : sparkle, main ? 7 : 6);
            }
            Sparks(x, y, sparkle, 5, 1.5f, 9);
        }

        // --- Hit sparks -----------------------------------------------------------------------------------------
        // A spark style's two colours (hitfx.json "spark", or what the attack's element suggests).
        static (Color, Color) SparkColors(string style, float power)
        {
            switch (style)
            {
                case "energy": return (new Color(0.45f, 0.85f, 1f), new Color(0.78f, 0.95f, 1f));
                case "fire": return (new Color(1f, 0.5f, 0.12f), new Color(1f, 0.85f, 0.3f));
                case "ice": return (IceBlue, IceDeep);
                case "electric": return (new Color(1f, 0.95f, 0.35f), new Color(0.55f, 0.8f, 1f));
                case "slash": return (Color.white, new Color(0.8f, 0.9f, 1f));
                case "wind": return (AirWhite, new Color(0.75f, 0.95f, 0.9f));
                case "water": return (new Color(0.3f, 0.65f, 1f), new Color(0.7f, 0.9f, 1f));
                case "rock": return (Stone, new Color(0.85f, 0.75f, 0.55f));
                case "metal": return (new Color(1f, 0.85f, 0.55f), Color.white);
                case "magic": return (new Color(0.8f, 0.5f, 1f), new Color(1f, 0.75f, 1f));
                case "poison": return (new Color(0.45f, 1f, 0.3f), new Color(0.8f, 1f, 0.5f));
                case "pink": return (new Color(1f, 0.55f, 0.78f), new Color(1f, 0.82f, 0.92f)); // Cuphead's parry pink (his glove slap)
            }
            var c = Color.Lerp(new Color(1f, 0.93f, 0.65f), new Color(1f, 0.82f, 0.3f), power); // the classic hot yellow-white
            return (c, c);
        }

        // A hit's mark where it struck (a "hit mark", Smash style): flashy enough to match the impact, high contrast, layered,
        // peaking on the contact frame and holding through the hitstop (the frozen moment is the best time to read it), then
        // gone fast. Sized from the one hit's own body (bigger than they are: the rays reach past them) and how hard it landed
        // (CombatFeel.Strength: the final knockback, or the hit's power if that's bigger):
        //   * the circles: a white-hot contact flash for 2-3 frames, a short coloured bloom, a shock ring (medium and up);
        //   * a bright white glow at its heart, as big and as long as the hit is heavy (CenterFlash);
        //   * the hit mark itself (HitMark): a full glowing burst at the point of contact, like an explosion, and rays of
        //     light coming off it, each glowing its own colour: blue and white, a smash attack's mostly bright yellow with
        //     orange and a little white and blue (and a big neon red spark first), an explosion's almost all bright yellow with orange (and white sparks); short ones all
        //     round, long ones only square across the blow (a jab driven in sideways throws its long rays up and down),
        //     over a dark layer so they read on a bright stage as well as a dark one;
        //   * glowing blue and yellow sparks thrown off the one hit's body (GlowSparks);
        //   * a KO (a launch that carries them out; the one that ends the match also gets the finishing blow's cinematic,
        //     GameLoop / FinishBlast): dark red and white rays with a touch of yellow, dark red and black lightning cracking
        //     out the way they go, glowing red sparks off the body and yellow ones off the hit;
        //   * the star burst (ImpactStars), sparks that burst out and stop dead (BurstSparks), big loose sparks flying out
        //     from round it (LooseSparks), on heavy hits one or two big quick white sparkles and a shock ring in front of
        //     it all, and on strong hits a splash of sparks thrown up in arcs;
        //   * the attack's style on top (fire bursts into flame, rock throws grit...);
        //   * exceptional hits (a critical / KO hit, or near full strength): an electric or an explosive variant.
        // A launch makes all of it much bigger; a hit that doesn't launch them has it all a quarter smaller (circles too),
        // except a jab, whose mark is 30% smaller than a launch's rays; and all of it is 20% under that. A rapid
        // multi-hit's marks are smaller and quicker. A blow on someone held (a pummel, a hit in a throw) gets its own light
        // mark (PummelSpark).
        // The hit's effect preset (hitfx.json "preset", AttackEffectProfile) dresses all of it: everything drawn meanwhile
        // takes its timing, opacity, glow and brightness (look), and here its strength, scale and colours.
        void HitSpark(float x, float y, SimEvent e, AttackInfo info)
        {
            if (e.pummel)
            {
                PummelSpark(e);
                return;
            }
            // a hard launch bends the picture: shockwave, colour fringe, an impact frame on a critical / finishing blow (PostFx)
            if (e.type == "hit" && info.launched && info.power >= BrawlCircuit.Render.PostFx.PunchFrom)
                BrawlCircuit.Render.PostFx.Punch(root.TransformPoint(new Vector3(x, y, 0)), (float)info.power, info.crit && !Fx60On || CombatFeel.IsFinisher(e, info)); // (the anime hits keep the black-and-white frame for the blow that ends it)
            var was = look;
            look = VfxPresets.Get(info.fx?.preset);
            try { if (Fx60On) AnimeHit(x, y, e, info); else DrawHitSpark(x, y, e, info); }
            finally { look = was; }
        }

        void DrawHitSpark(float x, float y, SimEvent e, AttackInfo info)
        {
            float p = (float)info.power, k = CombatFeel.Strength(e, info);
            bool fixedK = look != null && look.fixedStrength; // (drawn as hard as the preset says, whatever its numbers)
            if (fixedK) p = k = look.strength;
            bool strong = k >= 0.62f || (!fixedK && info.tier >= 3), medium = !strong && k >= 0.32f;
            bool heavy = strong || (!fixedK && info.tier >= 2) || k >= 0.42f;
            string style = info.fx?.spark;
            var (c1, c2) = SparkColors(style, p);
            var c3 = SparkAccent(style);
            // a KO (a launch that carries them out): dark red and white, a touch of yellow, yellow and glowing red sparks, dark
            // red and black lightning; else an explosion's: almost all bright yellow, an orange accent, white sparks
            bool noFire = info.fx?.noFire == true, kill = info.lethal, blast = info.explosive && !kill && !noFire;
            if (kill) { c1 = new Color(1f, 0.85f, 0.3f); c2 = new Color(0.55f, 0.03f, 0.06f); c3 = Color.white; }
            else if (blast) { c1 = new Color(1f, 0.92f, 0.4f); c2 = new Color(1f, 0.58f, 0.18f); c3 = Color.white; }
            // a preset's own colours (but a KO still reads as one)
            bool tinted = look != null && look.tint && !kill;
            if (tinted)
            {
                c1 = look.burstColor;
                c2 = look.rimColor;
                c3 = look.lineColor;
            }
            var dir = e.kb > 0 ? new Vector2(Mathf.Cos((float)e.angle * Mathf.Deg2Rad), Mathf.Sin((float)e.angle * Mathf.Deg2Rad)) : new Vector2(e.dir != 0 ? e.dir : 1, 0);
            var victim = FxFighter(e.port);
            float body = victim != null ? (float)GameData.Character(victim).height : 50;
            // a jab's mark is smaller all round; everything else's streaks a little shorter than its size; and everything
            // from a hit that doesn't launch them (but a jab) a quarter smaller again, circles and all
            bool jab = info.kind == AttackKind.Jab, smash = info.kind == AttackKind.Smash;
            var mark = kill ? MarkLook.Kill : tinted ? MarkLook.Tinted : blast ? MarkLook.Blast : smash ? MarkLook.Smash : MarkLook.Plain;
            float g = (jab || info.launched ? 1 : 0.75f) * 0.8f * (look != null ? look.scale : 1); // (and the whole of it 20% under that; a preset's scale)
            float u = body / 50f * (jab ? 0.7f : 1) * g, streak = (jab ? 0.7f : 0.85f) * g;
            // the way the strike came in: from the attacker to the point of contact (else the way it sends them)
            var striker = FxFighter(e.attacker);
            var impact = striker != null ? new Vector2(x - (float)striker.x, y - ((float)striker.y + (float)GameData.Character(striker).height * 0.5f)) : dir;
            impact = impact.sqrMagnitude > 1e-4f ? impact.normalized : dir;
            float size = (5 + 9 * k) * g;
            if (lowFx) // Low performance: a small simple mark (a flash, a star, a few sparks, a ring for a heavy hit)
            {
                Flash(x, y, c1, size * 0.8f, 5, 0.7f);
                StarBurst(x, y, Color.Lerp(Color.white, c1, 0.4f), (4 + 9 * k) * u, 5 + 3 * k);
                BurstSparks(x, y, c1, 3 + (int)(6 * k), (2.4f + 4.4f * k) * u, dir, 0.4f, 8, u);
                if (heavy) Ring(x, y, c2, (8 + 12 * k) * g, 8);
                return;
            }
            // the mark itself (Smash Ultimate's): a blunt blow's (EffectsView.HitMark.cs: the turning red star, the burst blasting
            // apart, the red ring, blue streaks, white ring, wind and twinkles), a blade's (the same file: the yellow-green burst
            // along the swing, orange streaks), else an element's or an explosion's (EffectsView.SmashMark.cs). The style's own
            // part follows it.
            float hold = info.multi ? 1 : Mathf.Clamp(e.hitlag * 0.8f, 2, 14);
            var pal = SmashPalette(style, mark);
            if (tinted)
            {
                pal.rim = look.rimColor; pal.heart = Color.Lerp(look.burstColor, Color.white, 0.75f); pal.body = look.burstColor; pal.tip = look.tipColor;
                pal.ink = look.inkColor; pal.needleA = look.lineColor; pal.needleB = look.rimColor; pal.tint = look.washColor;
            }
            if (!kill && !blast && striker != null && OwnColour(striker.charId, out var ownMain, out var ownLight, out var ownDeep)) // their own colour, whatever the preset's
            {
                c1 = ownLight; c2 = ownMain; c3 = Color.white;
                pal.rim = ownMain; pal.heart = Color.Lerp(ownLight, Color.white, 0.8f); pal.body = ownLight; pal.tip = ownMain; pal.ink = ownDeep;
                pal.needleA = Color.Lerp(ownLight, Color.white, 0.35f); pal.needleB = ownMain; pal.tint = ownDeep;
            }
            float scale = (look != null ? look.scale : 1) * (jab || info.launched ? 1 : 0.85f), lag = Mathf.Clamp(e.hitlag, 0, 20);
            if (style == "slash")
            {
                // the way the blade was moving as it struck (a thrown one: the way it flew)
                var swing = !e.projectile && CombatFeel.SwingDir(e.attacker, out var sd) ? sd : impact;
                BladeMark(x, y, swing, dir, body * scale, k, lag, kill ? BladeKill : tinted ? BladeTinted(look) : BladeDefault, strong, medium, info.multi, jab);
            }
            else if (BluntStyle(style) && !blast) BluntMark(x, y, impact, dir, body * scale, k, lag, pal, strong, medium, info.multi, jab);
            else SmashMark(x, y, impact, dir, body * scale, k, lag, pal, strong, medium, info.launched, info.multi, jab);
            // a KO: dark red and black lightning cracking out of it along the launch
            if (kill && !info.multi)
                for (int i = 0; i < 4; i++)
                {
                    float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + UnityEngine.Random.Range(-50f, 50f) + (i % 2) * 180;
                    float len = body * scale * UnityEngine.Random.Range(0.6f, 1.1f);
                    Later(i, () =>
                    {
                        Zap(x, y, ang, len, new Color(0.06f, 0.01f, 0.02f), 6, null, 1.6f * u, false, -3.3f);
                        Zap(x, y, ang, len, new Color(1f, 0.15f, 0.12f), 6, null, 0.6f * u, true, -3.35f);
                    });
                }
            // the style's own part: el how much of it (counts, and below 1 its size too), es how big each piece is
            float el = Knob(q => q.element), es = Knob(q => q.elementSize), under = Mathf.Min(1, el);
            int times = Mathf.Max(1, Mathf.RoundToInt(el)); // (a one-piece part repeated: two flames, two rings...)
            int Count(int n) => Mathf.Max(1, Mathf.RoundToInt(n * el));
            Vector2 Near(int i) => i == 0 ? Vector2.zero : UnityEngine.Random.insideUnitCircle * body * g * 0.25f;
            if (el > 0)
                switch (style)
                {
                    case "fire": for (int i = 0; i < times; i++) { var o = Near(i); Fire(x + o.x, y + o.y, (3 + 6 * p) * u * es * under); } break;
                    case "wind":
                        for (int i = 0; i < times; i++) ShockRing(x, y, (10 + 12 * k) * g * es * under * (1 + 0.3f * i), 9 + 2 * i, AirWhite, false);
                        Ring(x, y, AirWhite, (5 + 6 * p) * g * es * under, 8);
                        break;
                    case "water": SplashSparks(x, y, Vector2.up, 0.6f, u * es, c2, Color.white, el); break;
                    case "rock": BurstSparks(x, y, Stone, Count(10), 2.4f * u, dir, 0.3f, 12, 1.4f * u * es); Dust(x, y - 2, Count(3), 4 * g * es); break;
                    case "electric": ElectricMark(x, y, e.port, dir, k, u, body * g, c1, c2, info.multi, hold, el, es); break;
                    case "ice":
                        BurstSparks(x, y, IceDeep, Count(10), 2.4f * u, dir, 0.2f, 11, 1.2f * u * es);
                        IceMark(x, y, dir, body * g, k, u, el, es);
                        break;
                    case "magic":
                        for (int i = 0; i < times; i++) Ring(x, y, c2, (5 + 8 * p) * g * es * under * (1 + 0.3f * i), 10 + 2 * i);
                        BurstSparks(x, y, c2, Count(10), 2f * u, dir, 0, 12, 1.2f * u * es);
                        break;
                    case "poison": for (int i = 0; i < times; i++) { var o = Near(i); Smoke(x + o.x, y + o.y, (2 + 2 * p) * g * es * under); } break;
                    case "pink": // a soft pink glow, pink sparks
                        BurstSparks(x, y, c1, Count(12), 2.2f * u, dir, 0.2f, 14, 1.2f * u * es);
                        Ring(x, y, c2, (6 + 9 * p) * g * es * under, 12);
                        break;
                    case "metal": BurstSparks(x, y, new Color(1f, 0.95f, 0.8f), Count(14), 4.2f * u, dir, 0.2f, 7, 1f * u * es); break;
                }
            float exceptional = Knob(q => q.exceptional);
            if (info.crit && !kill && exceptional > 0) ExceptionalHit(x, y, dir, k, style, c1, c2, u, exceptional); // (a critical hit's; a KO has its own lightning)
            if (info.meteor) Spike(x, y, Vector2.down, body * 1.2f * g, 3.6f * u, c1, 9);
            // what it leaves on them: burning, crackling, frost... (EffectsView.Afflict.cs)
            if (victim != null && !(noFire && style == "fire")) Afflict(e.port, style, info.explosive && !noFire, k, info.multi);
        }

        // A blow on someone held (a pummel, a hit in the middle of a throw): a light hit mark on their body, on the side it
        // came from (the sim puts the event at their feet): a little warm flash and white star, a few sparks driven through
        // them, a small white ring. Sized to their body.
        void PummelSpark(SimEvent e)
        {
            var held = FxFighter(e.port);
            var by = FxFighter(e.attacker);
            float body = held != null ? (float)GameData.Character(held).height : 50, u = body / 50f;
            float side = by != null && held != null && by.x != held.x ? Mathf.Sign((float)(by.x - held.x)) : -(e.dir != 0 ? e.dir : 1);
            float x = (float)e.x, y = (float)e.y;
            if (held != null)
            {
                bool lying = held.heldPose != null && held.heldPose.StartsWith("lie"); // (pinned on the floor)
                x = (float)held.x + side * body * 0.12f;
                y = (float)held.y + body * (lying ? 0.2f : 0.55f);
            }
            var dir = new Vector2(-side, 0.25f).normalized; // through them, away from whoever hit them
            Flash(x, y, new Color(1f, 0.93f, 0.75f), 5 * u, 6, 0.8f);
            StarBurst(x, y, Color.white, 6 * u, 6);
            BurstSparks(x, y, new Color(1f, 0.85f, 0.45f), 6, 2.2f * u, dir, 0.6f, 8, 0.8f * u);
            Ring(x, y, Color.white, 4 * u, 7);
        }

        // A spark style's accent: a third colour mixed into its hit marks, so they're full of colour and stand out on any
        // background.
        static Color SparkAccent(string style)
        {
            switch (style)
            {
                case "energy": return new Color(0.78f, 0.45f, 1f);
                case "fire": return new Color(1f, 0.22f, 0.12f);
                case "ice": return new Color(0.95f, 1f, 1f);
                case "electric": return new Color(0.45f, 0.6f, 1f);
                case "slash": return new Color(0.5f, 0.72f, 1f);
                case "wind": return new Color(0.6f, 1f, 0.85f);
                case "water": return new Color(0.2f, 0.45f, 1f);
                case "rock": return new Color(1f, 0.72f, 0.32f);
                case "metal": return new Color(1f, 0.58f, 0.22f);
                case "magic": return new Color(1f, 0.45f, 0.82f);
                case "poison": return new Color(0.85f, 1f, 0.3f);
                case "pink": return new Color(1f, 0.85f, 0.4f);
            }
            return new Color(1f, 0.4f, 0.16f); // punches and kicks: red-orange through the hot yellow
        }

        // A hit that launches them: fast sparks thrown out wider than the rest, leaning the way it sends them. (No long
        // streaks along the launch: they read as a stray spike pointing the way the hit went.)
        // amount: how many: an effect preset's launchStreaks.
        void LaunchSparks(float x, float y, Vector2 dir, float p, Color c, float body, float amount = 1)
        {
            float u = body / 50f;
            BurstSparks(x, y, c, Mathf.Max(1, Mathf.RoundToInt((6 + (int)(8 * p)) * amount)), (4.4f + 3.4f * p) * u, dir, 0.6f, 9, (1.2f + p) * u);
        }

        // Sparks flying out mostly one way (bias 0: all round, 1: all along dir).
        void DirSparks(float x, float y, Color c, int count, float speed, Vector2 dir, float bias, float life)
        {
            float a0 = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.value < bias ? a0 + UnityEngine.Random.Range(-0.55f, 0.55f) : UnityEngine.Random.value * Mathf.PI * 2;
                float v = speed * (0.4f + UnityEngine.Random.value * 0.8f);
                float vx = Mathf.Cos(a) * v, vy = Mathf.Sin(a) * v;
                var pos = new Vector3(x, y, -3);
                Spawn(PrimitiveType.Cube, c, true, life, (fx, t) =>
                {
                    pos += new Vector3(vx, vy, 0) * 0.5f * (1 - t * 0.6f);
                    fx.go.transform.localPosition = pos;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
                    fx.go.transform.localScale = new Vector3(2.4f * (1 - t) + 0.2f, 0.35f, 0.35f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t));
                });
            }
        }

        // A streak shooting out from (x, y) along dir: a speed line, a blade's slash.
        void Streak(float x, float y, Vector2 dir, float length, float width, Color c, float life, bool additive = true)
        {
            if (additive && FancyOn) { Spike(x, y, dir, length, width * 1.6f, c, life); return; }
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var d = new Vector3(dir.x, dir.y, 0).normalized;
            Spawn(PrimitiveType.Cube, c, additive, life, (fx, t) =>
            {
                float grow = 1 - (1 - Mathf.Min(1, t * 4)) * (1 - Mathf.Min(1, t * 4)); // shoots out, then thins away
                fx.go.transform.localPosition = new Vector3(x, y, -3) + d * length * grow * 0.5f;
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                fx.go.transform.localScale = new Vector3(Mathf.Max(0.01f, length * grow), Mathf.Max(0.02f, width * (1 - t)), 0.3f);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.95f * (1 - t)));
            });
        }

        // A landed hit, measured (info), at the point it struck: its mark, the shake leaning the way it sends them, a hard
        // launch's quick zoom-in, its preset's screen flash.
        void ShowHit(SimEvent e, AttackInfo info, Vector2 at)
        {
            var preset = VfxPresets.Get(info.fx?.preset); // (its effect preset: hitfx.json "preset")
            if (preset != null && preset.delay > 0) Later(preset.delay, () => HitSpark(at.x, at.y, e, info));
            else HitSpark(at.x, at.y, e, info);
            if (e.throwing && !e.pummel) ThrownStar(e);
            var hitDir = e.kb > 0 ? new Vector2(Mathf.Cos((float)e.angle * Mathf.Deg2Rad), Mathf.Sin((float)e.angle * Mathf.Deg2Rad)) : new Vector2(e.dir != 0 ? e.dir : 1, 0);
            ShakeToward(CombatFeel.ShakeFor(info) * (preset != null ? preset.shake : 1), hitDir);
            punchRequest = Mathf.Max(punchRequest, CombatFeel.PunchFor(e, info) * (preset != null ? preset.zoom : 1));
            if (preset != null && preset.screenFlash > 0) PresetFlash(preset);
        }

        // --- Previews (the VFX arena: Runtime/Arena) ----------------------------------------------------------------
        // An effect drawn on its own, by the same code as in a fight, with its randomness seeded: the same seed draws exactly
        // the same effect (a replay), beats queued for later included. UnityEngine.Random is put back as it was after.
        int seeding; // >0 while a seeded preview is being drawn: Later gives each beat queued meanwhile a seed of its own

        public void Seeded(int seed, Action draw)
        {
            var was = UnityEngine.Random.state;
            UnityEngine.Random.InitState(seed);
            seeding++;
            try { draw(); }
            finally
            {
                seeding--;
                UnityEngine.Random.state = was;
            }
        }

        // A hit (measured as the arena chose: info) at `at`, as if it had just landed.
        public void PreviewHit(SimWorld w, SimEvent e, AttackInfo info, Vector2 at, int seed)
        {
            fxWorld = w;
            Seeded(seed, () => ShowHit(e, info, at));
        }

        // Any other event's effects (a shield hit, a landing...), as if the sim had just sent it.
        public void PreviewEvent(SimWorld w, SimEvent e, int seed)
        {
            fxWorld = w;
            if (e.type == "floorSlam") slamShown.Remove(e.port); // (each preview is a fall of its own)
            Seeded(seed, () => OnEvent(w, e));
        }

        // How many effect pieces are alive right now (the arena's readout).
        public int Pieces => live.Count;

        public void OnEvents(SimWorld w)
        {
            fxWorld = w;
            slammed.Clear();
            foreach (var e in w.events) OnEvent(w, e);
        }

        // who fell flat on the floor this tick (their floor slam stands in for the knockdown's / bounce's dust)
        readonly HashSet<int> slammed = new HashSet<int>();

        // One sim event's effects (the VFX arena's previews come through here too: PreviewEvent).
        void OnEvent(SimWorld w, SimEvent e)
        {
            NoteLanding(e); // (what sent them to the floor: a floor slam lands softly or hard, EffectsView.HitMark.cs)
            Fx60Event(w, e); // the new pack's character one-shots, over whatever else plays (EffectsView.Fx60.cs)
            if (BreakerFx(w, e)) return; // the Circuit Breakers' (EffectsView.Breaker.cs)
            if (KnightFx(w, e)) return; // the Knight's own (EffectsView.Extra.cs)
            if (GrudgeEvent(w, e)) return; // her claws, honey and bees (EffectsView.Grudge.cs)
            if (KaiserEvent(w, e)) return; // his recon gear (EffectsView.Kaiser.cs)
            if (KroakusEvent(w, e)) return; // his smoke, chain and blades (EffectsView.Kroakus.cs)
            if (e.type == "teamCall") { CheatCode((float)e.x, (float)e.y + 5, "JOIN IN!", ItemGold, 80, 1); Ring((float)e.x, (float)e.y - 10, ItemGold, 26, 20); return; } // (TeamSuper.cs)
            if (e.type == "teamSuper")
            {
                foreach (int p in new[] { e.port, e.attacker })
                {
                    var t = w.fighters[p];
                    float ty = (float)(t.y + GameData.Character(t).height * 0.5);
                    Flash((float)t.x, ty, ItemGold, 46, 18, 0.8f);
                    ShockRing((float)t.x, ty, 44, 20, ItemGold, false);
                    Sparks((float)t.x, ty, ItemGold, 20, 3.4f, 28);
                }
                return;
            }
            if (e.type.StartsWith("item") && ItemEvent(w, e)) return; // what drops in to pick up (EffectsView.Items.cs)
            if (e.type.StartsWith("hazard") && HazardEvent(w, e)) return; // the stage's own dangers (EffectsView.Hazards.cs)
            if (BriggsEvent(w, e)) return; // his dirt, rock and carts (EffectsView.Briggs.cs)
            if (FinnEvent(w, e)) return; // his water (EffectsView.Finn.cs)
            if (CairnEvent(w, e)) return; // his crystal (EffectsView.Cairn.cs)
            if (MaverickEvent(w, e)) return; // his bombs and his wind (EffectsView.Maverick.cs)
            if (JackpotEvent(w, e)) return; // his cards, chips and coins (EffectsView.Jackpot.cs)
            if (DarwinEvent(w, e)) return; // his banana shield, his boots (EffectsView.Darwin.cs)
            if (KurenaiEvent(w, e)) return; // her crescents, petals and copies (EffectsView.Kurenai.cs)
            if (MoranaEvent(w, e)) return; // her gas, resin and needle (EffectsView.Morana.cs)
            if (EchoFx(e)) return; // Echo's (EffectsView.Echo.cs)
            if (KitFx(e)) return; // Darwin's and Koko's colours (EffectsView.DarwinKoko.cs)
            if (ScourgeEvent(w, e)) return; // his anchor, ink and sea (EffectsView.Scourge.cs)
            if (OnMoveEvent(w, e)) return; // Darwin's and Koko's, the Surge Meter's (EffectsView.Moves.cs)
            float x = (float)e.x, y = (float)e.y;
            if (MotionEvent(e, x, y)) return; // grab releases, platform drops, leaving the respawn platform (EffectsView.Motion.cs)
            switch (e.type)
            {
                case "hit":
                {
                    // at the point of contact, in the attack's style, as big as the hit was hard (CombatFeel measured it)
                    if (!CombatFeel.Info(e, out var info)) info = new AttackInfo { power = Mathf.Clamp01((float)e.kb / 200f), fx = HitFx.Empty };
                    var contact = CombatFeel.ContactPoint(w, e);
                    ShowHit(e, info, contact); // (FX ART: NEW: the anime shapes, EffectsView.Anime.cs; OLD: the drawn hit marks)
                    if (!Fx60On) SheetHit(e, info, contact); // (the art pack's spark over it: EffectsView.Sheets.cs)
                    if (info.power >= 0.6f && !Fx60On) PropStar(contact.x, contact.y, (float)info.power); // a hard one: the 3D gold star (EffectsView.Props3D.cs)
                    break;
                }
                case "wallBounce":
                case "ceilingBounce":
                {
                    // slammed into a wall / a ceiling: a burst of dust and grit off it, a jolt
                    float k = Mathf.Clamp01(((float)e.kb - 0.8f) / 3f);
                    Ring(x, y, new Color(0.9f, 0.86f, 0.78f), 8 + 10 * k, 16);
                    Sparks(x, y, Stone, 6 + (int)(8 * k), 1.2f + k, 18);
                    Smoke(x, y, 3 + 3 * k);
                    shakeRequest = Mathf.Max(shakeRequest, 1 + 2 * k);
                    break;
                }
                case "glassCrack":
                {
                    // a slam into breakable glass: a burst of glints off the pane, a few flecks of glass
                    float gx = (float)e.x, gy = (float)e.y;
                    Sparks(gx, gy, new Color(0.85f, 0.92f, 1f), 8 + 4 * (int)e.level, 2.2f, 12);
                    GlassBits(gx, gy, -e.dir, 5 + 3 * (int)e.level, 0.6f);
                    break;
                }
                case "bagAway": // Home-Run: out through the glass
                    GlassBits(x, y, -1, 46, 1.4f);
                    GlassBits(x, y + 26, -1, 16, 1.0f);
                    Sparks(x, y, Color.white, 24, 3.6f, 18);
                    Ring(x, y, new Color(0.72f, 0.45f, 1f), 22, 16);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    break;
                case "bagWall": Ring(x, y, new Color(0.6f, 0.9f, 1f), 16, 14); Sparks(x, y, new Color(0.75f, 0.95f, 1f), 8, 1.8f, 14); break;
                case "bagBounce": Dust(x, y, 10, 10); Ring(x, y + 0.5f, new Color(0.62f, 0.85f, 0.45f), 18, 16, true); break;
                case "bagStop": Dust(x, y, 6, 6); break;
                case "bossRage": // Arcade's champion, half their health gone
                    Ring(x, y, new Color(1f, 0.32f, 0.2f), 36, 26);
                    Ring(x, y, new Color(1f, 0.75f, 0.3f), 22, 20);
                    Sparks(x, y, new Color(1f, 0.5f, 0.2f), 36, 3.2f, 26);
                    shakeRequest = Mathf.Max(shakeRequest, 4);
                    break;
                case "bossDown":
                    Ring(x, y, new Color(1f, 0.82f, 0.35f), 48, 30);
                    Sparks(x, y, new Color(1f, 0.85f, 0.4f), 50, 4f, 34);
                    shakeRequest = Mathf.Max(shakeRequest, 5);
                    break;
                case "glassShatter":
                {
                    // the pane smashed: shards bursting out the way they were flying, glints, a ring of light
                    float gx = (float)e.x, gy = (float)e.y;
                    GlassBits(gx, gy, -e.dir, 46, 1.4f);
                    GlassBits(gx, gy + 60, -e.dir, 20, 1.0f);
                    GlassBits(gx, gy - 50, -e.dir, 20, 1.0f);
                    Sparks(gx, gy, Color.white, 24, 3.6f, 18);
                    Ring(gx, gy, new Color(0.8f, 0.85f, 1f), 70, 14);
                    break;
                }
                case "perryImpactKO":
                {
                    // Perry's Lair: slammed into its wall / roof hard enough to KO: a flash of sparks and a ring off the panel, a
                    // big jolt (the KO's own blast follows from the "ko" event)
                    Sparks(x, y, Color.white, 30, 4f, 18);
                    Sparks(x, y, new Color(0.45f, 0.85f, 0.9f), 18, 2.6f, 22);
                    Ring(x, y, new Color(0.7f, 0.95f, 1f), 70, 14);
                    Smoke(x, y, 7);
                    shakeRequest = Mathf.Max(shakeRequest, 6);
                    break;
                }
                case "roofBreak":
                {
                    // smashed up through a closed box's roof (the living Security Office): plaster and grit bursting upward, a
                    // ring of dust under it, a heavy jolt
                    float k = Mathf.Clamp01(((float)e.kb - 2f) / 6f);
                    Sparks(x, y, Stone, 26, 3.4f + 1.5f * k, 22);
                    Sparks(x, y, new Color(0.5f, 0.42f, 0.38f), 14, 2.2f, 26);
                    Smoke(x - 20, y, 6);
                    Smoke(x + 20, y, 6);
                    Smoke(x, y + 10, 8);
                    Ring(x, y, new Color(0.85f, 0.8f, 0.72f), 50 + 30 * k, 16);
                    shakeRequest = Mathf.Max(shakeRequest, 4 + 3 * k);
                    break;
                }
                case "ventEnter": // (sliding into one of the Security Office's vents: a puff at its mouth)
                    Smoke(x, y, 4);
                    Ring(x, y, new Color(0.25f, 0.22f, 0.2f), 10, 12);
                    break;
                case "doorway":
                {
                    // through a door / vent (the Security Office): a puff of dust where they went in, and where they burst out
                    Smoke(x, y, 4);
                    Ring(x, y, new Color(0.25f, 0.22f, 0.2f), 10, 12);
                    Smoke((float)e.dx, (float)e.dy, 5);
                    Ring((float)e.dx, (float)e.dy, new Color(0.95f, 0.9f, 0.7f), 12, 14);
                    Sparks((float)e.dx, (float)e.dy, Stone, 6, 1.2f, 16);
                    break;
                }
                case "shieldHit": ShieldImpact(x, y, e); break;
                // a parry catching a blow: the blue parry star flashes in front of them and the blow lands as if on their
                // shield (just letting go of the shield shows nothing). A counter move flashes the same star the moment it's
                // pressed (counterReady); a blow it catches lands as if on a shield (EffectsView.Catch.cs).
                case "parry": ShieldImpact(x, y, e); CounterFlash(e.port); Sheet("parry-flash", x, y + HeightOf(e.port) * 0.5f, HeightOf(e.port) * 1.6f, Color.white); break;
                // two blows cancelling out: the X-shaped clank spark with its hexagon ping (the art pack's), a few sparks flying
                case "clank": Sparks(x, y, Color.white, 10, 1.8f); Sheet("clank-spark", x, y, 30, Color.white, true, 0, false, 1.2f, -3.68f); break;
                // Darwin's counter: the art pack's violet flash (an EEG spike snapping across a ring of firing nodes) as he
                // braces, a bigger one where it catches the blow; anyone else's, the blue parry star
                case "counterReady" when DarwinPsyFx && FxFighter(e.port)?.charId == "darwin" && HasSheet("counter-flash"):
                    Sheet("counter-flash", x + (FxFighter(e.port)?.facing ?? 1) * HeightOf(e.port) * 0.3f, y + HeightOf(e.port) * 0.55f, HeightOf(e.port) * 1.1f, Color.white, true, 0, false, 1.3f, -3.6f);
                    break;
                case "counterReady": CounterFlash(e.port); break;
                case "counter" when DarwinPsyFx && FxFighter(e.port)?.charId == "darwin" && HasSheet("counter-flash"):
                    Sheet("counter-flash", x + (float)e.dx, y + (float)e.dy, HeightOf(e.port) * 1.7f, Color.white, true, 0, false, 1, -3.66f);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    break;
                case "counter": ShieldImpact(x + (float)e.dx, y + (float)e.dy, e); break;
                // armour taking a blow without a flinch: the art pack's clang (steel plates snapping together, brass sparks, a
                // glint sweeping across), small (switching on plays it bigger: UpdateMoveLoops)
                case "armor":
                    if (HasSheet("armor-up")) Sheet("armor-up", x, y, HeightOf(e.port) * 0.9f, Color.white, true, 0, false, 1.4f, -3.66f);
                    else Ring(x, y, new Color(1f, 0.44f, 0.12f), 10, 14);
                    break;
                case "ko": KoBlast(w, e); break;
                case "land":
                    LandPuffs(x, y, e.port, e.heavy);
                    if (e.heavy)
                    {
                        Sheet("landing-ring", x, y + 1, MoveSize(e.port) * 9, Color.white, true, 0, false, 1.2f);
                        // the movement pack's cracked-floor burst (dust rolling out both ways, grit thrown up), else the big puff
                        if (HasSheet("land-crack")) Sheet("land-crack", x, y, HeightOf(e.port) * 1.2f, new Color(1, 1, 1, 0.7f), false, 0, false, 1.25f);
                        else Sheet("dust-puff-big", x, y, MoveSize(e.port) * 8, new Color(1, 1, 1, 0.6f), false, 0, false, 1.3f);
                    }
                    break;
                case "pickup": Glint(x, y, 7, PickupAura, PickupRay, PickupSparkle); break;
                case "dash": // dust kicked back off the feet
                {
                    float size = MoveSize(e.port), back = FxFighter(e.port)?.facing ?? 1;
                    StepCloud(e.port, x - back * size * 1.2f, y, -back, 1);
                    DirDust(x - back * size, y, -back, 3, 1.6f * size, size * 0.45f);
                    break;
                }
                case "djump" when FxFighter(e.port)?.charId == "duddud": // Koko: both pistols fired straight down, the recoil his lift
                {
                    if (FancyOn) // (his forearm blasters and his pack's jets, straight down)
                    {
                        float kh = HeightOf(e.port);
                        for (int i = -1; i <= 1; i += 2) KitBurst("muzzleDown", x + i * kh * 0.16f, y + kh * 0.1f, kh * 0.6f, i, false);
                        KitBurst("ring", x, y, kh * 0.32f, 1, false);
                        break;
                    }
                    float gx = 2.2f;
                    MuzzleBurst(x - gx, y - 1, Vector2.down, 7, false);
                    MuzzleBurst(x + gx, y - 1, Vector2.down, 7, false);
                    Flash(x, y - 2, new Color(1f, 0.94f, 0.64f), 6, 8);              // #FFF0A3
                    Sparks(x, y - 2, new Color(1f, 0.42f, 0.09f), 10, 1.6f, 14);     // #FF6B18
                    Smoke(x, y - 3, 4);
                    Sheet("muzzle-flash-side", x - gx, y - 1, 9, Color.white, true, -90, false, 1.3f);
                    Sheet("muzzle-flash-side", x + gx, y - 1, 9, Color.white, true, -90, false, 1.3f);
                    Sheet("barrel-smoke", x, y - 4, 10, new Color(1, 1, 1, 0.7f), false, 0, false, 1.2f);
                    break;
                }
                // Darwin: a violet psychic ring pushed out under his feet (the movement pack's), in place of the white one
                case "djump" when DarwinPsyFx && FxFighter(e.port)?.charId == "darwin" && HasSheet("psy-djump"):
                    Sheet("psy-djump", x, y + 1, HeightOf(e.port) * 0.95f, Color.white, true, 0, false, 1.25f);
                    break;
                case "djump": Ring(x, y + 1, Color.white, 6, 14, true); Sheet("air-jump-ring", x, y + 1, MoveSize(e.port) * 8, Color.white, true, 0, false, 1.3f); if (VoidBody(FxFighter(e.port))) MonarchWings(e.port, 0.75f, 20); break; // the Knight: Monarch Wings flash
                case "chase": // a hit on someone with both off the stage: their jump is back (a ring in their colour at their feet)
                    Ring(x, y + 1, PlayerTint(e.port, 0.35f), MoveSize(e.port) * 6, 16, true);
                    Sheet("air-jump-ring", x, y + 1, MoveSize(e.port) * 9, PlayerTint(e.port, 0.35f), true, 0, false, 1.1f);
                    Sparks(x, y + 1, PlayerTint(e.port, 0.35f), 8, 1.3f, 18);
                    break;
                case "jump": case "shorthop": // a little dust out from under the feet
                {
                    float size = MoveSize(e.port);
                    for (int dir = -1; dir <= 1; dir += 2) StepCloud(e.port, x + dir * size * 0.7f, y, dir, e.type == "jump" ? 0.65f : 0.5f, 1.15f);
                    if (e.type == "jump") Sheet("jump-ring", x, y, size * 7, Color.white, true, 0, false, 1.4f);
                    break;
                }
                // a perfect recovery on the floor: the art pack's flat cyan floor flash (its pivot on the floor) over a soft glow
                case "tech": Flash(x, y + 4, Color.white, 5, 10); Sheet("tech-flash", x, y + 0.5f, HeightOf(e.port) * 1.5f, Color.white, true, 0, false, 1.2f); break;
                case "floorSlam": // falling flat on the floor: after a short launch, a light white landing (EffectsView.HitMark.cs); a hard fall's slam (EffectsView.Extra.cs)
                    // bouncing on in the same fall: only its first touch slams (the bounce's own dust shows); a down throw's always does
                    if (!FirstSlam(e.port) && e.attacker < 0) break;
                    slammed.Add(e.port);
                    if (SoftLand(e)) SoftLanding(x, y, e);
                    else FloorSlam(x, y, e);
                    break;
                case "knockdown": if (slammed.Contains(e.port)) break; Dust(x, y, 8, 8); Ring(x, y + 0.5f, new Color(0.9f, 0.86f, 0.78f), 9, 14, true); break;
                case "bounce": if (slammed.Contains(e.port)) break; Dust(x, y, 10, 10); Ring(x, y + 0.5f, Color.white, 12, 14, true); shakeRequest = Mathf.Max(shakeRequest, 1.5f); break;
                // catching the stage's edge: a glint in the player's colour at the hand on it
                case "ledge":
                {
                    float h = HeightOf(e.port), face = FxFighter(e.port)?.facing ?? 1;
                    Flash(x, y + 14, Color.white, 2, 8);
                    Sheet("ledge-glint", x + face * h * 0.2f, y + h * 0.85f, h * 1.2f, PlayerTint(e.port, 0.4f), true, 0, false, 1.2f, -3.7f);
                    break;
                }
                case "shieldBreak": ShieldShatter(x, y, e.port); Sheet("shield-break-shards", x, y + HeightOf(e.port) * 0.5f, HeightOf(e.port) * 2.2f, Color.white); break;
                case "grab": GrabFlash(e.port); break; // (EffectsView.Catch.cs)
                case "quake": Ring(x, y + 0.5f, new Color(1f, 0.67f, 0.33f), 28, 20, true); Dust(x, y, 14, 20); shakeRequest = Mathf.Max(shakeRequest, 2); break;
                // a dodge: the art pack's hologram shimmer round them (spot dodges and rolls: UpdateMoveLoops)
                case "airdodge":
                    if (HasSheet("dodge-shimmer")) DodgeShimmer(e.port, x, y);
                    else Ring(x, y + 7, new Color(0.75f, 0.9f, 1f), 7, 12);
                    break;
                // back in: the art pack's scan beam dropping onto the pad (its foot on the pad), in the player's colour
                case "respawn":
                    Flash(x, y + 8, Color.white, 10, 20);
                    Sheet("respawn-beam", x, y - 1, HeightOf(e.port) * 1.2f, PlayerTint(e.port, 0.35f), true, 0, false, 1, -3.3f);
                    break;
                // a launch into tumble: the art pack's burst blasting them away, its streaks along the way they fly
                case "launch":
                    StartLaunchTrail(w, e); FinishLaunch(e);
                    if (e.tumble && e.kb >= 100 && !Fx60On) // (the anime hit has its own)
                    {
                        float h = HeightOf(e.port), ang = Mathf.Atan2((float)e.dy, (float)e.dx) * Mathf.Rad2Deg;
                        if (Mathf.Abs((float)e.dx) + Mathf.Abs((float)e.dy) < 1e-6f) ang = (float)e.angle;
                        float k = Mathf.Clamp01(((float)e.kb - 100f) / 200f);
                        var by = e.attacker >= 0 ? FxFighter(e.attacker) : null;
                        bool own = Fx60On && by != null && OwnColour(by.charId, out _, out _, out _);
                        var tint = Color.white;
                        if (own && OwnColour(by.charId, out var main, out var light, out _)) tint = Color.Lerp(main, light, 0.45f);
                        Sheet(own ? "fx60t:shared/smash-launch" : "launch-burst", x, y + h * 0.5f, h * (1.3f + 0.7f * k), tint, true, ang, false, 1.2f, -3.64f);
                    }
                    break;
                // Rick's portals open where the move says (dx / dy from him): ahead of him for
                // the sneak's way in, at his feet and high above for the warp.
                case "portal": Portal(x + (float)e.dx, y + (float)e.dy); break;
                // --- Character specials ---
                // 2026-09-30 reworks: Cartman's spells, Sassy's guitar and bong
                case "lightning": Bolt(x + (float)e.dx, y + (float)e.dy); break;
                // Perry: jetpack flames under him, a parachute popping open on someone (his up throw)
                case "jetFlame": Fire(x + (float)e.dx, y + (float)e.dy, 6); break;
                case "chute": Flash(x, y, Color.white, 10, 12); Smoke(x, y, 8); break;
                case "chuteOff": Smoke(x, y, 6); break;
                // Frozone: frosty mist blown ahead (down special) or down under him (up special)
                case "mist": Mist(x + (float)e.dx, y + (float)e.dy, Mathf.Sign((float)e.dx == 0 ? 1 : (float)e.dx), 0); break;
                // one long cloud from dx out to dx + 52 (the way he faces), puffs all along it
                case "mistDown": // Frozone's frost under his up special (WALL-E's extinguisher spray stays a plain mist)
                    Mist(x + (float)e.dx, y + (float)e.dy, 0, -1, true);
                    break;
                case "iceMelt": Sparks(x, y - 1, new Color(0.8f, 0.95f, 1f), 6, 0.8f, 16); break;
                // Donny's sniper: a glint off the scope while he aims, then the muzzle flash
                case "glint": Flash(x + (float)e.dx, y + (float)e.dy, Color.white, 5, 14); Sparks(x + (float)e.dx, y + (float)e.dy, new Color(0.85f, 0.95f, 1f), 4, 0.8f, 12); break;
                case "muzzle":
                    Flash(x + (float)e.dx, y + (float)e.dy, new Color(1f, 0.85f, 0.45f), 9, 8);
                    Sparks(x + (float)e.dx, y + (float)e.dy, new Color(1f, 0.75f, 0.3f), 8, 2.2f, 10);
                    Smoke(x + (float)e.dx, y + (float)e.dy, 5);
                    shakeRequest = Mathf.Max(shakeRequest, 1);
                    break;
                // Donny's sawed-off: a spray of pellets in a cone, the way sign(dx) and r (degrees up from level) point
                case "shotgunBlast": ShotgunBlast(x + (float)e.dx, y + (float)e.dy, e.dx < 0 ? -1 : 1, (float)e.r); break;
                case "donnyShotgun": ShotgunBlast(x + (float)e.dx, y + (float)e.dy, e.dx < 0 ? -1 : 1, (float)e.r, true); break; // (his: bigger, wider)
                case "donnySniper": SniperBlast(x + (float)e.dx, y + (float)e.dy, e.dx < 0 ? -1 : 1); break;
                case "mistUp": Mist(x + (float)e.dx, y + (float)e.dy, 0, 1, true); break;
                case "frostSpray": Mist(x + (float)e.dx, y + (float)e.dy, e.dx < 0 ? -1 : 1, 0, true); Sparks(x + (float)e.dx, y + (float)e.dy, IceBlue, 4, 1f, 14); break;
                // Frozone's ice block lands: it bursts into chunks both ways
                case "iceBlockCrash":
                    IceShatter(x + (float)e.dx - 10, y + (float)e.dy + 8);
                    IceShatter(x + (float)e.dx + 10, y + (float)e.dy + 8);
                    Dust(x + (float)e.dx, y + (float)e.dy, 14, 30);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    break;
                case "studsSpent": CheatCode(x, y + 6, "-" + Mathf.RoundToInt((float)e.dmg), new Color(1f, 0.82f, 0.3f), 30, 0.01f); break;
                case "flames": Fire(x + (float)e.dx, y + (float)e.dy, 14); break;
                case "spinSpell": Sparks(x, y + 12, new Color(0.75f, 0.45f, 1f), 16, 2f, 26); Ring(x, y + 12, new Color(0.75f, 0.45f, 1f), 16, 20); break;
                case "spellSpike":
                {
                    var purple = new Color(0.72f, 0.35f, 1f);
                    Flash(x + (float)e.dx, y + (float)e.dy + 4, purple, 10, 12);
                    Ring(x + (float)e.dx, y + (float)e.dy + 1, purple, 18, 16, true);
                    Sparks(x + (float)e.dx, y + (float)e.dy + 2, purple, 14, 2.2f, 18);
                    break;
                }
                case "magicBurst":
                {
                    var violet = new Color(0.6f, 0.4f, 1f);
                    Ring(x, y + 1, violet, 30, 20, true);
                    Sparks(x + 14, y + 3, violet, 10, 2f, 18);
                    Sparks(x - 14, y + 3, violet, 10, 2f, 18);
                    Dust(x, y, 8, 16);
                    break;
                }
                case "spellBurst": Flash(x + (float)e.dx, y + (float)e.dy, new Color(0.8f, 0.5f, 1f), 8, 12); Sparks(x + (float)e.dx, y + (float)e.dy, new Color(0.8f, 0.5f, 1f), 10, 1.8f, 16); break;
                // Freddy Fazbear: his song's sonic blast, shocking himself, his Marionette box opening in a
                // burst of confetti, balloons popping, his face mask coming off, the jumpscare and its mask
                // the Among Us crewmate: his vent, tractor beam, eye laser and megaphone blast
                case "vent": Vent(x, y); break;
                // Darwin's psychic force, violet. dx / dy place it (from his feet, forward = his facing), r sizes it.
                // psyBurst: a burst at a point (a fist, a palm); psyRing: a barrier flaring out round a point;
                // psyPillar: a column of force tearing up out of the floor, r high; psyWave: a stomp's shockwave
                // running out along the floor both ways, r far.
                // Darwin's Checkmate: the pulse over the whole stage; each frozen rival's line (they'll be launched along it,
                // dotted out from them, a ring locked on them; sent again every few frames while it lasts); a strike as he
                // darts in; his return for the finish.
                case "checkmate":
                    Flash(x, y + 10, Psy, 40, 14);
                    // the art pack's pulse: a chessboard ring with a crown flash, spreading over the stage as the squares flicker out
                    Sheet("checkmate-pulse", x, y + 10, 640, Color.white, true, 0, false, 0.8f, -3.3f);
                    Ring(x, y + 0.5f, Psy, 240, 30, true);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    break;
                case "mateGrid":
                {
                    float ca = Mathf.Cos((float)e.angle * Mathf.Deg2Rad), sa = Mathf.Sin((float)e.angle * Mathf.Deg2Rad);
                    for (int i = 1; i <= 9; i++) Flash(x + ca * i * 8, y + sa * i * 8, i % 3 == 0 ? PsyPale : Psy, 2.2f - i * 0.12f, 12);
                    Ring(x, y, Psy, 13, 12);
                    Flash(x + ca * 76, y + sa * 76, PsyPale, 5, 12); // where the line runs out
                    break;
                }
                case "mateStrike":
                {
                    // the art pack's dash streak with chessboard shards where it lands, from the side he darts in on
                    var by = FxFighter(e.attacker);
                    bool fromRight = by != null && (float)by.x > x;
                    // (its impact sits about 0.12 of the cell ahead of the middle: set back onto them)
                    if (HasSheet("mate-strike")) Sheet("mate-strike", x + (fromRight ? 1 : -1) * 30 * 0.12f, y, 30, Color.white, true, 0, fromRight, 1, -3.66f);
                    else { Flash(x, y, PsyPale, 12, 8); Ring(x, y, Psy, 18, 12); }
                    Sparks(x, y, Psy, 14, 2.4f, 14);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    break;
                }
                case "mateReturn": Flash(x, y + 10, Psy, 16, 10); Ring(x, y + 10, PsyPale, 20, 12); break;
                case "psyBurst":
                {
                    float px = x + (float)e.dx, py = y + (float)e.dy, s = e.r > 0 ? (float)e.r : 6;
                    // the polished pack's: a strong burst is the telekinetic fist's impact, a light one a curved psychic slash
                    bool pback = (FxFighter(e.port)?.facing ?? 1) < 0;
                    if (FxFighter(e.port)?.move == "fsmash") PsyFist(e.port, px, py); // Mindbreaker Fist: the giant fist itself
                    if (s >= 5) Sheet("psy-fist-impact", px, py, s * 5.5f, Color.white, true, 0, pback);
                    else Sheet("psy-slash", px, py, s * 5f, Color.white, true, 0, pback, 1.2f);
                    Flash(px, py, Psy, s * 1.4f, 10);
                    Ring(px, py, Psy, s * 1.6f, 14);
                    Sparks(px, py, Psy, 10, s * 0.3f, 16);
                    break;
                }
                case "psyRing":
                {
                    float px = x + (float)e.dx, py = y + (float)e.dy, s = e.r > 0 ? (float)e.r : 12;
                    // the art pack's brainwave ring (about as wide as the old pair of rings grew), sparks flicking off it
                    Sheet("psy-ring", px, py, s * 2.4f, Color.white, true, 0, false, 1.2f, -3.62f);
                    Sparks(px, py, Psy, 12, s * 0.18f, 14);
                    break;
                }
                case "psyPillar":
                {
                    float px = x + (float)e.dx, h = e.r > 0 ? (float)e.r : 24;
                    // the art pack's column tearing up out of the floor (its foot on the floor; the art is twice as tall as
                    // wide, its column about 0.9 of that), debris flying
                    if (HasSheet("psy-pillar"))
                    {
                        Sheet("psy-pillar", px, y, h * 0.6f, Color.white, true, 0, false, 1, -3.62f);
                        Dust(px, y, 8, 6);
                        Sparks(px, y + 2, Stone, 8, 1.8f, 18);
                        break;
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        float py = y + h * (i + 0.5f) / 5f;
                        Ring(px, py, i % 2 == 0 ? Psy : PsyPale, 7 - i * 0.6f, 14 + i * 2);
                        Sparks(px, py, Psy, 4, 1.4f, 14 + i * 2);
                    }
                    Dust(px, y, 8, 6);
                    Sparks(px, y + 2, Stone, 8, 1.8f, 18); // debris thrown up with it
                    break;
                }
                case "psyWave":
                {
                    float reach = e.r > 0 ? (float)e.r : 12;
                    // the art pack's floor wave: two violet fronts racing out both ways along the floor (its pivot on the
                    // floor), else a flat ring
                    if (HasSheet("psy-floorwave")) Sheet("psy-floorwave", x, y, reach * 2.4f, Color.white, true, 0, false, 1, -3.62f);
                    else Ring(x, y + 0.5f, Psy, reach * 1.6f, 18, true);
                    PropRing(x, y, new Color(0.75f, 0.45f, 1f, 0.7f), reach * 2.2f, 18); // (EffectsView.Props3D.cs)
                    if (FxFighter(e.port)?.move == "dsmash") PropRocks(x, y, reach * 1.6f);
                    for (int k = -1; k <= 1; k += 2)
                        for (int i = 1; i <= 3; i++)
                        {
                            Dust(x + k * reach * i / 3f, y, 3, 3);
                            Sparks(x + k * reach * i / 3f, y + 1, Psy, 3, 1.2f, 12 + i * 2);
                        }
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    break;
                }
                case "gravPulse": GravPulse(x + (float)e.dx, y + (float)e.dy, e.r > 0 ? (float)e.r : 24); break;
                case "poisoned": Sparks(x, y, new Color(0.45f, 1f, 0.3f), 10, 1.4f, 18); Smoke(x, y, 4); break;
                case "poisonTick": Sparks(x, y, new Color(0.45f, 1f, 0.3f), 3, 0.7f, 14); break; // bubbling green while it eats at them
                // Rick's disintegrator charging: a green throb round the muzzle, bigger each beat (r)
                case "gunCharge":
                {
                    var g = new Color(0.45f, 1f, 0.35f);
                    float gx = x + (float)e.dx, gy = y + (float)e.dy, k = e.r > 0 ? (float)e.r : 1;
                    Flash(gx, gy, g, 3.5f * k, 6);
                    Ring(gx, gy, g, 5 * k, 8);
                    break;
                }
                case "iceSpikes": IceSpikes(x + (float)e.dx, y + (float)e.dy, e.r > 0 ? (float)e.r : 30); break;
                case "iceArc": IceArc(x + (float)e.dx, y + (float)e.dy, e.r > 0 ? (float)e.r : 26); break;
                case "icePillar": IcePillar(x + (float)e.dx, y + (float)e.dy, e.r > 0 ? (float)e.r : 50); break;
                case "iceWallUp": IceWall(x + (float)e.dx, y + (float)e.dy, e.r > 0 ? (float)e.r : 60); break;
                case "iceShatter": IceShatter(x + (float)e.dx, y + (float)e.dy); break;
                case "iceShard": IceShard(x + (float)e.dx, y + (float)e.dy, e.r > 0 ? (float)e.r : 1); break;
                case "bury": Dust(x, y, 12, 10); Ring(x, y + 0.5f, new Color(0.55f, 0.4f, 0.26f), 16, 18, true); shakeRequest = Mathf.Max(shakeRequest, 1.5f); break;
                case "unbury": Dust(x, y, 8, 8); Smoke(x, y + 2, 5); break;
                case "tractorBeam": TractorBeam(x, y); break;
                case "beamed": Ring(x, y, new Color(0.65f, 0.95f, 1f), 12, 14); Flash(x, y, new Color(0.8f, 1f, 1f), 5, 8); break; // caught in his beam
                case "eyeLaser": EyeLaser(x, y + (float)e.dy, (float)e.dx); break;
                case "sonicUp":
                    for (int i = 0; i < 4; i++) Ring(x, y + (float)e.dy + i * 9, i % 2 == 0 ? new Color(0.6f, 0.85f, 1f) : Color.white, 10 + i * 5, 14 + i * 3, true);
                    break;
                case "sonic":
                    for (int i = 0; i < 4; i++)
                        Ring(x + (float)e.dx * (1 + i * 1.5f), y + (float)e.dy, i % 2 == 0 ? new Color(0.6f, 0.85f, 1f) : Color.white, 12 + i * 9, 16 + i * 4);
                    shakeRequest = Mathf.Max(shakeRequest, 2);
                    break;
                case "shock":
                    Bolt(x + (float)e.dx, y + (float)e.dy);
                    Bolt(x + (float)e.dx, y + (float)e.dy);
                    Sparks(x + (float)e.dx, y + (float)e.dy, new Color(0.55f, 0.9f, 1f), 14, 2.2f, 16);
                    Flash(x + (float)e.dx, y + (float)e.dy, new Color(0.7f, 0.95f, 1f), 14, 8);
                    break;
                case "burst":
                    if (e.id == "boxSplash")
                    {
                        foreach (var cc in Confetti) Sparks(x, y, cc, 8, 2.6f, 42);
                        Flash(x, y, Color.white, 14, 10);
                    }
                    break;
                case "pop": Burst(x, y, new Color(0.95f, 0.3f, 0.25f), 6); Sparks(x, y, Color.white, 6, 1.6f, 10); break;
                case "unmask": Flash(x, y, Color.white, 12, 14); Sparks(x, y, new Color(0.9f, 0.75f, 0.4f), 14, 2f, 20); Smoke(x, y, 8); break;
                case "partOff": // another piece of Freddy's costume falling off: fur scraps, sparks off the metal, dust
                    Sparks(x, y, new Color(0.55f, 0.3f, 0.15f), 16, 2.2f, 24);
                    Sparks(x, y, new Color(1f, 0.85f, 0.4f), 8, 1.6f, 14);
                    Smoke(x, y, 9);
                    shakeRequest = Mathf.Max(shakeRequest, 1);
                    break;
                case "scare": Flash(x + (float)e.dx, y + (float)e.dy, Color.white, 30, 10); shakeRequest = Mathf.Max(shakeRequest, 3); break;
                case "masked": Flash(x, y, new Color(1f, 0.35f, 0.25f), 12, 14); break;
                case "maskTick": Sparks(x, y, new Color(1f, 0.3f, 0.25f), 3, 0.8f, 10); break;
                case "maskOff": Smoke(x, y, 6); break;
                case "stun": Flash(x, y, new Color(1f, 0.95f, 0.5f), 10, 12); break;
                // the Surge Meter's amplify / break and the psychic hold's lock: EffectsView.Moves.cs
                case "burstHit": Sparks(x, y, new Color(0.75f, 0.95f, 1f), 8, 1.2f); break;
                // a psychic hold letting go (HitboxDef.hold: Darwin's Neural Lock, his dome)
                // a psychic hold letting go: a flash and the art pack's shatter, the cage breaking up as they're launched
                case "psyRelease":
                    Flash(x, y, new Color(0.75f, 0.55f, 1f), 16, 10);
                    if (HasSheet("lock-release")) Sheet("lock-release", x, y, HeightOf(e.port) * 1.9f, Color.white, true, 0, false, 1.1f, -3.62f);
                    else Sheet("psy-orb-pop", x, y, HeightOf(e.port) * 1.8f, Color.white, true, 0, false, 1.2f, -3.62f);
                    break;
                case "strum": MusicBlast(e); break; // Sassy's guitar (his counter's strum)
                case "jointDrag": JointDrag(e); break; // Sassy drawing on his joint
                case "shatter": // the bong smashing on the floor
                    Sparks(x + (float)e.dx, y + 4, new Color(0.56f, 0.85f, 0.82f), 18, 2.4f, 22);
                    Sparks(x + (float)e.dx, y + 4, new Color(0.37f, 0.62f, 0.23f), 8, 1.6f, 22);
                    Smoke(x + (float)e.dx, y + 10, 12);
                    break;
                case "moScream": CheatCode(x + (float)e.dx, y + (float)e.dy, "!!"); break; // M-O spots the mess
                case "trashGet": Sparks(x, y + 4, new Color(0.6f, 0.95f, 0.45f), 8, 1.2f, 16); Ring(x, y + 4, new Color(0.6f, 0.95f, 0.45f), 6, 12); break; // WALL-E picks up junk
                case "love": Hearts(x, y, 6); Flash(x, y - 10, new Color(1f, 0.5f, 0.75f), 10, 14); break; // stunned in love
                case "loveBurst": Hearts(x + (float)e.dx, y + (float)e.dy, 12); break; // Naruto's Sexy Jutsu blowing a kiss
                case "shadowBomb": // Naruto's smoke bomb: a dark puff, a pop of sparks
                    Flash(x + (float)e.dx, y + (float)e.dy + 10, new Color(0.35f, 0.3f, 0.45f), 14, 14);
                    Smoke(x + (float)e.dx, y + (float)e.dy + 6, 22);
                    Sparks(x + (float)e.dx, y + (float)e.dy + 10, new Color(0.75f, 0.7f, 0.85f), 10, 2f, 20);
                    shakeRequest = Mathf.Max(shakeRequest, 1);
                    break;
                // --- Rock Lee ---
                case "youth": // "The power of youth!": flames in his eyes
                    CheatCode(x, y + (float)e.dy, "THE POWER OF YOUTH!", new Color(1f, 0.6f, 0.25f), 60, 1.2f);
                    Fire(x + 3, y + (float)e.dy - 16, 4);
                    break;
                case "niceGuy": // the Nice Guy pose: his teeth go ping
                    Flash(x + (float)e.dx, y + (float)e.dy, Color.white, 4, 14);
                    Sparks(x + (float)e.dx, y + (float)e.dy, new Color(1f, 1f, 0.85f), 6, 1.2f, 18);
                    Ring(x + (float)e.dx, y + (float)e.dy, Color.white, 4, 14);
                    break;
                case "weightsOff": // the ankle weights hit the floor with a heavy thud
                    Dust(x, y, 12, 10); Ring(x, y + 0.5f, new Color(0.9f, 0.85f, 0.7f), 18, 18, true);
                    shakeRequest = Mathf.Max(shakeRequest, 2.5f);
                    break;
                case "weightsOn": Smoke(x, y + 4, 6); break;
                case "gateOpen": // an Inner Gate opens: a green flash, the stone at his feet cracks
                {
                    var g = new Color(0.35f, 1f, 0.45f);
                    Flash(x, y + 26, g, 20 + 4 * (float)e.level, 18);
                    Ring(x, y + 26, g, 22 + 4 * (float)e.level, 22);
                    Sparks(x, y + 26, g, 16, 2.4f, 24);
                    Sparks(x, y + 1, new Color(0.55f, 0.5f, 0.42f), 12, 2f, 22);
                    Dust(x, y, 10, 14);
                    int lv = Mathf.Clamp((int)e.level, 1, GateNames.Length);
                    CheatCode(x, y + 62, GateNames[lv - 1], g, 50, 1.2f);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f + (float)e.level * 0.5f);
                    break;
                }
                case "gatesClose": Smoke(x, y + 20, 14); Ring(x, y + 26, new Color(0.35f, 1f, 0.45f), 16, 14); break;
                case "leafBlur": Smoke(x, y + (float)e.dy, 8); Dust(x, y, 6, 8); break; // he vanishes from the floor...
                case "bandage": Sparks(x, y + (float)e.dy, new Color(0.95f, 0.93f, 0.85f), 14, 1.8f, 20); Ring(x, y + (float)e.dy, Color.white, 12, 14); break;
                // --- Aang's bending ---
                case "airBlast": // a gust: pale air blown the way he faces
                    Mist(x + (float)e.dx, y + (float)e.dy, Mathf.Sign((float)e.dx == 0 ? 1 : (float)e.dx), 0);
                    Ring(x + (float)e.dx, y + (float)e.dy, AirWhite, 10, 14);
                    break;
                case "airPuff": Ring(x + (float)e.dx, y + (float)e.dy, AirWhite, 6, 10); Sparks(x + (float)e.dx, y + (float)e.dy, AirWhite, 4, 1.4f, 10); break;
                case "airPull": Mist(x + (float)e.dx, y + (float)e.dy, -Mathf.Sign((float)e.dx == 0 ? 1 : (float)e.dx), 0); break; // drawn in toward him
                case "airSpin": // a ring of wind round him
                    Ring(x, y + (float)e.dy, AirWhite, 16, 16, true);
                    Ring(x, y + (float)e.dy + 8, AirWhite, 13, 18, true);
                    break;
                case "tornado":
                    for (int i = 0; i < 4; i++) Ring(x, y + (float)e.dy + i * 9, AirWhite, 8 + i * 4, 20 + i * 2, true);
                    break;
                case "geyser": Geyser(x + (float)e.dx, y + (float)e.dy); break;
                case "rockBurst": // stone breaking up out of the ground
                    Sparks(x + (float)e.dx, y + (float)e.dy + 2, Stone, 14, 2.2f, 22);
                    Dust(x + (float)e.dx, y + (float)e.dy, 10, 12);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    break;
                case "rockRidge": // a ridge of earth running along the floor
                    for (int i = 0; i < 4; i++) Dust(x + (float)e.dx * (0.4f + i * 0.3f), y, 3, 4);
                    Sparks(x + (float)e.dx, y + 2, Stone, 8, 1.6f, 16);
                    break;
                case "marble": Ring(x + (float)e.dx, y + (float)e.dy, AirWhite, 4, 18); Sparks(x + (float)e.dx, y + (float)e.dy, new Color(0.75f, 0.92f, 1f), 5, 0.8f, 18); break;
                case "yipYip": CheatCode(x, y + (float)e.dy, "YIP YIP!", new Color(0.65f, 0.88f, 1f), 50, 1.5f); break;
                // --- Club Penguin ---
                case "startle": CheatCode(x, y + (float)e.dy, "!", new Color(1f, 0.85f, 0.2f), 46, 2f); break; // the down taunt: he's still in a fight!
                case "cjEnchant": // a Card-Jitsu card: the mallet takes on fire, water or snow
                {
                    var cjc = CardJitsu(e.id);
                    Flash(x, y, cjc, 18, 16);
                    Ring(x, y - 10, cjc, 14, 18);
                    Sparks(x, y, cjc, 12, 1.6f, 20);
                    break;
                }
                case "cjHit": // the enchanted mallet head lands: a burst of its element
                    if (e.id == "fire") { Fire(x, y, 18); Flash(x, y, CardJitsu("fire"), 16, 10); }
                    else if (e.id == "water") { Geyser(x, y - 6); Ring(x, y, CardJitsu("water"), 18, 16); Sparks(x, y, CardJitsu("water"), 16, 2.2f, 18); }
                    else { IceShatter(x, y); Sparks(x, y, CardJitsu("snow"), 18, 1.6f, 24); }
                    break;
                case "belt": // an enchanted hit earns his next belt: its name pops up over him in the belt's colour
                {
                    var bc = e.id.StartsWith("YELLOW") ? new Color(1f, 0.85f, 0.15f) : e.id.StartsWith("BLUE") ? new Color(0.25f, 0.55f, 1f)
                        : e.id.StartsWith("BROWN") ? new Color(0.65f, 0.4f, 0.2f) : new Color(0.2f, 0.2f, 0.24f);
                    CheatCode(x, y, e.id, bc, 50, 1.5f);
                    break;
                }
                case "ninja": // black belt: a puff of smoke and he's a ninja
                    Smoke(x, y - 12, 26);
                    Flash(x, y, new Color(0.85f, 0.15f, 0.2f), 20, 14);
                    CheatCode(x, y + 34, "NINJA!", new Color(0.9f, 0.2f, 0.25f), 56, 2f);
                    break;
                case "ninjaOff": Smoke(x, y - 12, 18); break; // the hood comes off
                case "meditate": // the arrows glow, a ring of calm air
                    Flash(x, y + (float)e.dy + 20, new Color(0.55f, 0.85f, 1f), 10, 24);
                    Ring(x, y + 1, new Color(0.55f, 0.85f, 1f), 22, 28, true);
                    break;
                case "cheatCode": CheatCode(x + (float)e.dx, y + (float)e.dy, "JUMPJET"); break; // Donny's up smash
                case "fingerBurn": // Donny's joint burnt down to his fingers
                    Fire(x + (float)e.dx, y + (float)e.dy, 3);
                    Smoke(x + (float)e.dx, y + (float)e.dy, 4);
                    break;
                case "gloveBuff": // ...and his glove's powered up
                    Ring(x, y, new Color(1f, 0.5f, 0.12f), 14, 18);
                    Sparks(x, y, new Color(1f, 0.6f, 0.2f), 12, 1.6f, 20);
                    break;
                case "exhale": // Donny blows out a cloud of bong smoke
                    Smoke(x + (float)e.dx, y + (float)e.dy, 22);
                    break;
                case "high": Ring(x, y + 40, new Color(0.37f, 0.81f, 0.29f), 10, 18); break;
                case "peak":
                {
                    var g = new Color(0.62f, 1f, 0.29f);
                    Flash(x, y + 32, g, 22, 24);
                    Ring(x, y + 32, g, 36, 30);
                    Sparks(x, y + 32, g, 16, 2.2f, 30);
                    break;
                }
                case "crash": Smoke(x, y + 56, 14); break;
                case "chill": Sparks(x, y, new Color(0.75f, 0.96f, 1f), 6 + 3 * e.hits, 1.2f, 18); break;
                case "freeze":
                    Flash(x, y, Color.white, 16, 14);
                    Ring(x, y, new Color(0.62f, 0.91f, 1f), 30, 22);
                    Sparks(x, y, new Color(0.75f, 0.96f, 1f), 20, 2.4f, 24);
                    shakeRequest = Mathf.Max(shakeRequest, 1.5f);
                    break;
                case "iceBreak": Sparks(x, y, new Color(0.9f, 0.98f, 1f), 24, 2.2f, 22); break;
                case "thaw": Sparks(x, y + 28, new Color(0.9f, 0.98f, 1f), 14, 2.2f, 22); break;
                case "explode": // Rick's rocket (a move's fx can set it off away from the fighter: Buzz's up smash)
                {
                    x += (float)e.dx;
                    y += (float)e.dy;
                    Explosion(x, y, e.r > 0 ? (float)e.r : 20);
                    break;
                }
                case "disintegrate": // erased by Rick's disintegrator
                {
                    Flash(x, y, new Color(0.85f, 1f, 0.54f), 26, 20);
                    var cols = new[] { new Color(0.71f, 1f, 0.18f), new Color(0.43f, 1f, 0.29f), Color.white };
                    for (int i = 0; i < 40; i++)
                        Sparks(x + UnityEngine.Random.Range(-15f, 15f), y + UnityEngine.Random.Range(-25f, 25f), cols[i % 3], 1, 1.6f, 40);
                    break;
                }
                case "spill": // the beer mug smashes on the floor
                    Sparks(x, y + 4, new Color(0.95f, 0.89f, 0.72f), 10, 1.6f, 18);
                    Sparks(x, y + 4, new Color(0.91f, 0.65f, 0.18f), 8, 1.2f, 22);
                    break;
                case "slip":
                    Dust(x, y, 8, 12);
                    Sparks(x, y + 4, new Color(0.91f, 0.65f, 0.18f), 8, 1.4f, 18);
                    break;
                case "shotEmpty": Sparks(x, y + 36, Color.white, 4, 0.8f, 10); break;
                // a dev character swap: a green flash in a puff of smoke (Beast Boy's animals have their own: MorphPuff)
                case "transform":
                    Flash(x, y, new Color(0.45f, 0.95f, 0.35f), 22, 14);
                    Sparks(x, y, new Color(0.45f, 0.95f, 0.35f), 16, 2f, 20);
                    Smoke(x, y - 4, 16);
                    break;
                case "flap": Ring(x + (float)e.dx, y + (float)e.dy, new Color(0.75f, 1f, 0.7f), 14, 14, true); Dust(x, y, 4, 6); break; // a wingbeat
                case "compact": Sparks(x, y + 4, new Color(0.7f, 0.6f, 0.45f), 10, 1.4f, 16); Smoke(x, y, 6); break; // an item crushed in WALL-E's compactor
                case "eat": Sparks(x, y + 6, new Color(1f, 0.9f, 0.6f), 10, 1.2f, 18); Flash(x, y + 6, Color.white, 6, 10); break;
                case "refill": Sparks(x, y + 40, new Color(1f, 0.85f, 0.4f), 14, 1.6f, 24); break;
                case "passOut": Smoke(x, y, 8); break;
                case "wake": Ring(x, y + 30, Color.white, 14, 14); break;
                // Buzz's gadget shield
                case "barrierOn": Flash(x, y, new Color(0.45f, 0.85f, 1f), 26, 12); Ring(x, y, new Color(0.45f, 0.85f, 1f), 30, 16); break;
                case "barrierHit": Ring(x, y, new Color(0.45f, 0.85f, 1f), 12, 12); Sparks(x, y, new Color(0.7f, 0.95f, 1f), 8, 1.6f, 14); break;
                case "barrierBreak": Flash(x, y, new Color(0.45f, 0.85f, 1f), 30, 18); Sparks(x, y, new Color(0.45f, 0.85f, 1f), 24, 2.6f, 26); shakeRequest = Mathf.Max(shakeRequest, 2); break;
                case "barrierOff": Sparks(x, y, new Color(0.6f, 0.9f, 1f), 8, 1f, 14); break;
                case "smoke": Smoke(x, y + 24, 16); break;
                case "jutsuPoof": // a transformation jutsu (Naruto's Sexy Jutsu): a big burst of white smoke he appears in
                    for (int i = 0; i < 6; i++) Smoke(x + (i % 3 - 1) * 10, y + 8 + i * 8, 18);
                    Ring(x, y + 28, Color.white, 26, 14);
                    break;
                case "frost": // Frozone's ice: a puff of frost and ice chips at his feet
                    Sparks(x, y + 2, new Color(0.8f, 0.95f, 1f), 6, 1.2f, 18);
                    Ring(x, y + 0.5f, new Color(0.7f, 0.9f, 1f), 7, 14, true);
                    break;
                case "iceWall": Flash(x, y + 24, new Color(0.8f, 0.95f, 1f), 14, 12); Sparks(x, y + 24, new Color(0.85f, 0.97f, 1f), 14, 2f, 20); break;
                case "buildFail": Smoke(x, y, 6); break; // no brick to build onto: a little puff
                // --- Jonesy ---
                case "buildOn": Flash(x, y, new Color(0.35f, 0.7f, 1f), 12, 12); Ring(x, y, new Color(0.35f, 0.7f, 1f), 14, 14); break; // into build mode
                case "buildOff": Flash(x, y, new Color(1f, 0.85f, 0.4f), 10, 10); break;                                              // back to combat
                case "trapBuilt": Sparks(x, y, new Color(0.35f, 0.7f, 1f), 10, 1.4f, 16); Smoke(x, y, 4); break;
                case "padBounce": Ring(x, y + 1, new Color(1f, 0.85f, 0.25f), 14, 14, true); Sparks(x, y + 2, new Color(1f, 0.9f, 0.4f), 8, 1.8f, 14); break;
                case "gliderOff": Smoke(x, y, 5); break;
                case "junkRift": JunkRift(x + (float)e.dx, y + (float)e.dy); break;
                case "chugPour": ChugPour(x + (float)e.dx, y + (float)e.dy); break;
                case "boogieBomb": Flash(x + (float)e.dx, y + (float)e.dy, new Color(1f, 0.4f, 0.9f), 14, 12); Boogie(x + (float)e.dx, y + (float)e.dy); break;
                case "boogie": Boogie(x + (float)e.dx, y + (float)e.dy); break;
                case "impulse": // Jonesy's impulse grenade: a blue shockwave
                    Flash(x + (float)e.dx, y + (float)e.dy, new Color(0.5f, 0.85f, 1f), 16, 12);
                    Ring(x + (float)e.dx, y + (float)e.dy, new Color(0.5f, 0.85f, 1f), 26, 16, true);
                    Ring(x + (float)e.dx, y + (float)e.dy, new Color(0.8f, 0.95f, 1f), 18, 12);
                    shakeRequest = Mathf.Max(shakeRequest, 2);
                    break;
                case "crashPad": // a crash pad pops open under them: a bouncy blue disc and a ring
                    Ring(x + (float)e.dx, y + (float)e.dy + 1, new Color(0.3f, 0.6f, 1f), 16, 18, true);
                    Flash(x + (float)e.dx, y + (float)e.dy + 2, new Color(0.6f, 0.85f, 1f), 12, 10);
                    Dust(x + (float)e.dx, y + (float)e.dy, 8, 12);
                    break;
                case "heal": Sparks(x, y + 30, new Color(1f, 0.55f, 0.8f), 12, 1.4f, 22); Flash(x, y + 30, new Color(1f, 0.8f, 0.9f), 10, 14); break;
                case "build": Sparks(x, y + 24, new Color(1f, 0.85f, 0.2f), 10, 1.6f, 18); Flash(x, y + 24, Color.white, 6, 10); break;
                case "block": Dust(x, y - 10, 6, 10); Flash(x, y, Color.white, 10, 10); break;
                case "blockBreak": Sparks(x, y, new Color(0.9f, 0.3f, 0.2f), 14, 2f, 20); Dust(x, y, 6, 10); break;
                // a shot striking a wall or the floor: the art pack's sparks spraying back off it (the wall on the art's right:
                // the shot flew the way its owner faces)
                case "projectileHitWall":
                    if (HasSheet("wall-hit")) Sheet("wall-hit", x, y, 16, Color.white, true, 0, (FxFighter(e.port)?.facing ?? 1) < 0, 1.2f, -3.66f);
                    else Burst(x, y, Color.white, 6);
                    break;
                // --- Crazy Dave ---
                case "clippings": Sparks(x + (float)e.dx, y + (float)e.dy, new Color(0.35f, 0.75f, 0.25f), 5, 1.6f, 14); Dust(x + (float)e.dx, y, 2, 4); break; // grass flying off the mower
                case "dirt": case "plant": Dust(x + (float)e.dx, y + (float)e.dy, 6, 6); Sparks(x + (float)e.dx, y + (float)e.dy, new Color(0.45f, 0.3f, 0.18f), 6, 1.3f, 16); break;
                case "potBonk": // his saucepan landing
                    Flash(x + (float)e.dx, y + (float)e.dy, Color.white, 10, 8);
                    Ring(x + (float)e.dx, y + (float)e.dy, new Color(0.78f, 0.8f, 0.85f), 14, 12);
                    CheatCode(x + (float)e.dx, y + (float)e.dy + 10, "BONK!", new Color(0.85f, 0.88f, 0.95f), 34, 1.2f);
                    break;
                case "boing": Ring(x + (float)e.dx, y + (float)e.dy, new Color(0.55f, 0.9f, 0.4f), 16, 14, true); CheatCode(x + (float)e.dx, y + (float)e.dy + 8, "BOING!", new Color(0.6f, 0.95f, 0.45f), 30, 1.2f); break;
                // (the cherry bomb going off and the fume-shroom's fumes: EffectsView.Dave.cs)
                case "peaPuff": Burst(x + (float)e.dx, y + (float)e.dy, new Color(0.45f, 0.85f, 0.3f), 5); break;
                case "hypnoGlow": Ring(x + (float)e.dx, y + (float)e.dy, new Color(0.95f, 0.45f, 0.9f), 12, 16); Sparks(x + (float)e.dx, y + (float)e.dy, new Color(0.75f, 0.45f, 1f), 8, 1.2f, 18); break;
                case "hypno": // hypnotized: a flash of spirals round their head
                {
                    Ring(x, y, new Color(1f, 0.45f, 0.85f), 18, 18);
                    Ring(x, y, new Color(0.6f, 0.35f, 1f), 10, 22);
                    for (int k = 0; k < 3; k++) HypnoSwirl(x, y, 16);
                    break;
                }
                case "hypnoOff": Smoke(x, y - 4, 4); break;
                // --- Mr. Monopoly ---
                case "bills": Bills(x + (float)e.dx, y + (float)e.dy, 5); break; // dollar bills flying out of his money bag / briefcase
                case "feathers": Feathers(x + (float)e.dx, y + (float)e.dy, 4); break; // his angel wings flapping
                case "snap": // a snap of his fingers
                    Flash(x + (float)e.dx, y + (float)e.dy, Color.white, 4, 6);
                    CheatCode(x + (float)e.dx, y + (float)e.dy + 6, "SNAP!", new Color(1f, 0.95f, 0.75f), 26, 1f);
                    break;
                case "diceHit": Dust(x + (float)e.dx, y + (float)e.dy - 20, 6, 10); Ring(x + (float)e.dx, y + (float)e.dy, Color.white, 14, 12); shakeRequest = Mathf.Max(shakeRequest, 2); break;
                case "trainHit": // the train ramming the cell
                    Sparks(x + (float)e.dx, y + (float)e.dy, new Color(1f, 0.75f, 0.3f), 18, 2.6f, 22);
                    Smoke(x + (float)e.dx, y + (float)e.dy + 10, 10);
                    CheatCode(x + (float)e.dx, y + (float)e.dy + 30, "CHOO CHOO!", new Color(0.95f, 0.95f, 0.95f), 46, 1.2f);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    break;
                case "noCard": CheatCode(x + (float)e.dx, y + (float)e.dy, "NO CARD...", new Color(0.95f, 0.6f, 0.2f), 40, 1.2f); break;
                case "tokenPick": case "tokenReady": // the token he's picked, shining in his hand
                    Sparks(x + 10 * (w.fighters[e.port].facing), y, new Color(0.9f, 0.92f, 0.96f), 6, 1.2f, 14);
                    if (e.type == "tokenPick" && e.id != null) CheatCode(x, y + 34, e.id.ToUpperInvariant(), new Color(0.85f, 0.88f, 0.94f), 34, 0.8f);
                    break;
                case "tokenHop": Dust(x, y, 2, 4); break;
                case "tokenDone": Smoke(x, y + 4, 4); break;
                case "houseDrop": Dust(x - 6, y, 4, 8); Dust(x + 6, y, 4, 8); break; // a house plopping down, dust out either side
                case "hotelDrop":
                    Dust(x - 12, y, 7, 14); Dust(x + 12, y, 7, 14);
                    CheatCode(x, y + 44, "HOTEL!", new Color(1f, 0.35f, 0.35f), 40, 1.2f);
                    shakeRequest = Mathf.Max(shakeRequest, 2);
                    break;
                case "houseCrush": Smoke(x, y + 8, 6); Sparks(x, y + 8, new Color(0.2f, 0.6f, 0.28f), 8, 1.6f, 18); break;
                case "chanceCard": // the card he drew, read out over his head
                {
                    var cd = e.port >= 0 && e.port < w.fighters.Count ? GameData.Character(w.fighters[e.port]).chance : null;
                    string name = cd != null && e.shot >= 0 && e.shot < cd.cards.Count ? cd.cards[e.shot].name : "CHANCE";
                    Flash(x, y, new Color(1f, 0.6f, 0.15f), 10, 12);
                    CheatCode(x, y + 6, name, new Color(1f, 0.62f, 0.18f), 80, 0.7f);
                    break;
                }
                case "cashHit": Bills(x, y, 7); Sparks(x, y, new Color(1f, 0.85f, 0.25f), 10, 2f, 18); break; // the Bank Error card paying out
                case "pinned": Dust(x, y, 8, 14); CheatCode(x, y + 24, "PRESSED!", new Color(0.85f, 0.88f, 0.94f), 34, 1f); break;
                case "reversed": Ring(x, y, new Color(0.85f, 0.88f, 0.94f), 12, 16); CheatCode(x, y + 8, "REVERSED!", new Color(0.85f, 0.88f, 0.94f), 40, 1f); break;
                case "reverseOff": Smoke(x, y, 3); break;
                case "gulp": Ring(x + (float)e.dx, y + (float)e.dy, new Color(0.5f, 0.8f, 0.35f), 12, 12); CheatCode(x + (float)e.dx, y + (float)e.dy + 14, "GULP!", new Color(0.7f, 0.9f, 0.5f), 30, 1.2f); break;
                case "burp": Burp(x + (float)e.dx, y + (float)e.dy); CheatCode(x + (float)e.dx, y + (float)e.dy + 18, "BURP!", new Color(0.65f, 0.95f, 0.4f), 40, 1.2f); break;
                case "slam": Dust(x + (float)e.dx, y, 10, 10); Ring(x + (float)e.dx, y + 0.5f, new Color(0.55f, 0.4f, 0.26f), 16, 14, true); shakeRequest = Mathf.Max(shakeRequest, 1.5f); break;
                case "wabby": CheatCode(x, y + (float)e.dy, "WABBY WABBO!", new Color(1f, 0.6f, 0.25f), 60, 1.5f); break;
                case "mineArmed": Dust(x, y, 6, 6); Sparks(x, y + 10, new Color(1f, 0.2f, 0.12f), 5, 1f, 14); CheatCode(x, y + 18, "!", new Color(1f, 0.25f, 0.15f), 30, 2f); break;
                case "mineBoom": // the potato mine set off
                    Explosion(x, y + 6, 16);
                    Dust(x, y, 14, 14);
                    Sparks(x, y + 6, new Color(0.73f, 0.54f, 0.3f), 16, 2.4f, 22);
                    CheatCode(x, y + 34, "SPUDOW!", new Color(1f, 0.82f, 0.3f), 50, 1.5f);
                    break;
                case "landBurst": Dust(x, y, 10, 12); Ring(x, y + 0.5f, new Color(0.6f, 0.75f, 0.3f), 20, 16, true); shakeRequest = Mathf.Max(shakeRequest, 1.5f); break;
                // --- Baymax ---
                case "heroLand": // the superhero landing: his fist into the floor, a crater of dust and a shockwave
                    Dust(x + (float)e.dx, y, 16, 16);
                    Ring(x + (float)e.dx, y + 0.5f, new Color(1f, 0.6f, 0.3f), 30, 20, true);
                    Sparks(x + (float)e.dx, y + 2, new Color(0.7f, 0.6f, 0.5f), 12, 2.2f, 18);
                    shakeRequest = Mathf.Max(shakeRequest, 3);
                    break;
                case "karate": Flash(x + (float)e.dx, y + (float)e.dy, Color.white, 8, 8); Ring(x + (float)e.dx, y + (float)e.dy, new Color(1f, 0.95f, 0.8f), 12, 10); break;
                case "fistJet": // a rocket fist (or both) firing off its arm: a flame and a puff (his forward throw's: white smoke off the arm, EffectsView.Baymax.cs)
                    Fire(x + (float)e.dx, y + (float)e.dy, 5);
                    Smoke(x + (float)e.dx, y + (float)e.dy, 4);
                    break;
                case "footJets": // the jets in his feet: flame and smoke under each one
                    Fire(x - 7, y + (float)e.dy, 5);
                    Fire(x + 7, y + (float)e.dy, 5);
                    Smoke(x, y + (float)e.dy - 4, 6);
                    break;
                case "uppercutLaunch": // his up throw's rising fist sending them straight up: a white burst, streaks up, a ring
                    Flash(x + (float)e.dx, y + (float)e.dy, Color.white, 12, 8);
                    Ring(x + (float)e.dx, y + (float)e.dy, new Color(1f, 0.95f, 0.85f), 16, 12);
                    for (int i = 0; i < 4; i++) Streak(x + (float)e.dx + UnityEngine.Random.Range(-6f, 6f), y + (float)e.dy, new Vector2(UnityEngine.Random.Range(-0.2f, 0.2f), 1), UnityEngine.Random.Range(20f, 34f), 1.4f, Color.white, 10);
                    shakeRequest = Mathf.Max(shakeRequest, 1.8f);
                    break;
                case "defib": // his palms on their chest: a crackling electric zap
                {
                    var zap = new Color(0.55f, 0.85f, 1f);
                    Flash(x + (float)e.dx, y + (float)e.dy, zap, 12, 10);
                    Sparks(x + (float)e.dx, y + (float)e.dy, zap, 14, 2.4f, 14);
                    Sparks(x + (float)e.dx, y + (float)e.dy, Color.white, 6, 1.6f, 10);
                    break;
                }
                case "chargeOn": Ring(x, y + 0.5f, new Color(0.45f, 1f, 0.55f), 22, 18, true); break; // the station opening
                case "armorUp": // armour up: a purple flash, purple lightning crackling over him, a ring, and he says so
                    for (int i = 0; i < 3; i++) { int k = i; Later(i * 2, () => BodyArc(e.port, (float)(FxFighter(e.port) is Fighter af ? GameData.Character(af).height : 60), new Color(0.75f, 0.45f, 1f), new Color(0.6f, 0.25f, 1f), 1.4f)); }
                    Flash(x, y, new Color(0.6f, 0.4f, 1f), 26, 12);
                    Ring(x, y, new Color(0.75f, 0.55f, 1f), 30, 16);
                    CheatCode(x, y + 44, "ARMOR UP", new Color(0.8f, 0.65f, 1f), 40, 1.2f);
                    break;
                case "armorOff": Sparks(x, y, new Color(0.75f, 0.55f, 1f), 14, 2f, 18); break; // a hit used it up
                case "batteryFlat": CheatCode(x, y + 10, "LOW BATTERY", new Color(1f, 0.3f, 0.25f), 60, 1.2f); Sparks(x, y, new Color(1f, 0.3f, 0.25f), 8, 1.2f, 16); break;
                case "batteryFull": CheatCode(x, y + 10, "FULLY CHARGED", new Color(0.5f, 1f, 0.55f), 60, 1.2f); Ring(x, y - 20, new Color(0.45f, 1f, 0.55f), 20, 16); break;
                case "recall": Ring(x, y, new Color(1f, 0.55f, 0.25f), 10, 12); break; // calling his rocket fist back
                case "projectile":
                {
                    // Muzzle flash where a shot leaves (or a smoke puff for a shadow clone).
                    var shooter = e.port >= 0 && e.port < w.fighters.Count ? GameData.Character(w.fighters[e.port]) : null;
                    if (shooter != null && e.id != null && shooter.projectiles.TryGetValue(e.id, out var pd))
                    {
                        if (pd.visual == "clone") Smoke(x, y + 4, 14);
                        else if (pd.visual == "kaiser_charge" || pd.visual == "kaiser_flashbang" || e.id == "beeSwarm") { } // thrown by hand (Kaiser), or out of their hive (Grudge)
                        else if (shooter.anchor != null) { } // (Scourge: his own powder and smoke, EffectsView.Scourge.cs)
                        else if (pd.visual == "pvzmelonpultspent" || pd.visual == "pvzmine") { } // set down, not fired (Crazy Dave's catapult, his mine)
                        else if (shooter.id == K && !lowFx) { } // Koko's blasters: their own flashes (EffectsView.DarwinKoko.cs, EffectsView.Fx60.cs)
                        else if (pd.visual == "slowsign") Smoke(x, y - (float)pd.r / 0.255f * 0.78f, 16); // dirt kicked up where it pops out
                        else
                        {
                            // fired holding an item (Sassy blowing out the smoke of his joint): the glint at the hand holding it
                            var holder = FxFighter(e.port);
                            Color aura = AbilityAura, ray = AbilityRay, sparkle = AbilitySparkle; // (in their own colour, if they have one)
                            if (OwnColour(shooter.id, out var own, out var pale, out var deep)) { aura = deep * 1.6f; ray = pale; sparkle = Color.Lerp(own, Color.white, 0.4f); }
                            var hand = holder != null && holder.item != null ? bonePos?.Invoke(e.port, "handslot.r") : null;
                            if (hand.HasValue) Glint(hand.Value.x, hand.Value.y, 6, aura, ray, sparkle, true);
                            else Glint(x, y, (6 + (float)pd.r) * 0.7f, aura, ray, sparkle, true);
                            // the art pack's: a psychic shot's ring, else a muzzle flash (EffectsView.Sheets.cs)
                            if (e.id.StartsWith("psy")) Sheet("psy-ring", x, y, (float)pd.r * 5, Color.white);
                            else
                            {
                                bool back = (FxFighter(e.port)?.facing ?? 1) < 0;
                                // (the new pack: Koko's own muzzle flash; Darwin's shots have theirs in EffectsView.Fx60.cs)
                                if (!Fx60On) Sheet("muzzle-flash-side", x, y, 8 + (float)pd.r * 3f, Color.white, true, 0, back);
                                else if (FxFighter(e.port)?.charId == "duddud") Sheet("fx60:koko/muzzle-right", x, y, 8 + (float)pd.r * 3f, Color.white, true, 0, back);
                                if (FxFighter(e.port)?.charId == "duddud")
                                {
                                    Sheet("barrel-smoke", x, y + 1, 7 + (float)pd.r * 2f, new Color(1, 1, 1, 0.55f), false, 0, back, 1.1f);
                                    ShellCasing(e.port, x - (back ? -1 : 1) * 1.5f, y + 0.5f, back, w.frame); // the spent shell flicked out
                                    if (pd.visual == "beam") PropMuzzle(x, y, back ? -1 : 1, 5 + (float)pd.r * 2.5f); // the 3D cone (EffectsView.Props3D.cs)
                                }
                            }
                        }
                    }
                    break;
                }
            }
        }

        // --- KO blast (like Smash) --------------------------------------------------------------
        // A sharp flash where the fighter left the screen, a long streak in their colour
        // shooting back across it, and a spray of twinkling multicoloured sparkles. The
        // KO point (the blast zone) is usually off camera, so the blast is anchored to
        // the nearest visible screen edge. The pieces live in `koLayer`, which follows
        // the camera every frame (origin = screen centre, 1 unit = half the screen
        // height), so the blast stays pinned to the screen while the camera reframes;
        // they skip the depth test and draw over everything.
        static readonly Color[] SparkleColors =
        {
            new Color(1f, 0.85f, 0.25f), new Color(0.37f, 0.95f, 1f), new Color(1f, 0.37f, 0.82f), new Color(0.62f, 1f, 0.37f), Color.white,
        };
        static Mesh starMesh, streakMesh, discMesh, ringMesh;
        Transform koLayer;

        Rect PlaceKoLayer()
        {
            var v = viewRect != null ? viewRect() : new Rect(-200, -60, 400, 240);
            if (koLayer == null)
            {
                koLayer = new GameObject("KoLayer").transform;
                koLayer.SetParent(root, false);
            }
            koLayer.localPosition = new Vector3(v.center.x, v.center.y, 0);
            koLayer.localScale = Vector3.one * (v.height / 2);
            return v;
        }

        static Mesh MakeMesh(Vector3[] v, int[] tris)
        {
            var m = new Mesh { vertices = v, triangles = tris };
            m.RecalculateBounds();
            return m;
        }

        // A flat polygon fanned from its centre (the unlit shader draws both sides).
        static Mesh FanMesh(Vector2 centre, Vector2[] rim)
        {
            var v = new Vector3[rim.Length + 1];
            v[0] = centre;
            for (int i = 0; i < rim.Length; i++) v[i + 1] = rim[i];
            var tris = new int[rim.Length * 3];
            for (int i = 0; i < rim.Length; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = (i + 1) % rim.Length + 1;
            }
            return MakeMesh(v, tris);
        }

        static Vector2[] Circle(int n, float r)
        {
            var p = new Vector2[n];
            for (int i = 0; i < n; i++) p[i] = new Vector2(Mathf.Cos(i * Mathf.PI * 2 / n), Mathf.Sin(i * Mathf.PI * 2 / n)) * r;
            return p;
        }

        // Four-pointed sparkle, radius 1 (also the fighters' dizzy stars).
        static Mesh heartMesh;
        // A heart, about 2 wide (Naruto's Sexy Jutsu: stunned in love).
        public static Mesh HeartMesh()
        {
            if (heartMesh != null) return heartMesh;
            var rim = new Vector2[32];
            for (int i = 0; i < rim.Length; i++)
            {
                float t = i * Mathf.PI * 2 / rim.Length, s = Mathf.Sin(t);
                rim[i] = new Vector2(16 * s * s * s, 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)) / 16f;
            }
            return heartMesh = FanMesh(new Vector2(0, 0.1f), rim);
        }

        // Pink hearts floating up and fading (stunned in love).
        void Hearts(float x, float y, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("heart");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = HeartMesh();
                var c = new Color(1f, 0.35f + UnityEngine.Random.value * 0.2f, 0.6f);
                var mat = Mats.Unlit(c);
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                var p = new Vector3(x + (UnityEngine.Random.value - 0.5f) * 16, y + (UnityEngine.Random.value - 0.5f) * 10, -3);
                float vx = (UnityEngine.Random.value - 0.5f) * 0.8f, vy = 0.5f + UnityEngine.Random.value * 0.6f, size = 2.5f + UnityEngine.Random.value * 2;
                live.Add(new Fx
                {
                    go = go, mat = mat, life = 40, update = (fx, t) =>
                    {
                        p += new Vector3(vx + Mathf.Sin(fx.age * 0.3f) * 0.2f, vy, 0) * 0.6f;
                        fx.go.transform.localPosition = p;
                        fx.go.transform.localScale = Vector3.one * size * (0.6f + Mathf.Min(1, t * 4) * 0.4f);
                        fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t));
                    },
                });
            }
        }

        // Five-pointed star, radius 1, a point straight up (the fighters' dizzy stars).
        static Mesh star5Mesh;
        public static Mesh Star5Mesh()
        {
            if (star5Mesh != null) return star5Mesh;
            var rim = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2 + i * Mathf.PI / 5;
                rim[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 1 : 0.46f);
            }
            return star5Mesh = FanMesh(Vector2.zero, rim);
        }

        public static Mesh StarMesh()
        {
            if (starMesh != null) return starMesh;
            var rim = new Vector2[8];
            for (int i = 0; i < 8; i++) rim[i] = new Vector2(Mathf.Cos(i * Mathf.PI / 4), Mathf.Sin(i * Mathf.PI / 4)) * (i % 2 == 0 ? 1 : 0.22f);
            return starMesh = FanMesh(Vector2.zero, rim);
        }

        // Blade-shaped streak: full width (1) at x = 0, tapering to a point at x = 1.
        static Mesh StreakMesh()
        {
            if (streakMesh != null) return streakMesh;
            return streakMesh = FanMesh(new Vector2(0.1f, 0), new[]
            {
                new Vector2(-0.06f, 0), new Vector2(0, 0.5f), new Vector2(0.18f, 0.4f), new Vector2(1, 0), new Vector2(0.18f, -0.4f), new Vector2(0, -0.5f),
            });
        }

        internal static Mesh DiscMesh() => discMesh != null ? discMesh : (discMesh = FanMesh(Vector2.zero, Circle(48, 1)));

        // Soft light (vertex alpha, for the Trail shader): a ray's glow, x 0 (its base) to 1 (its tip), 1 wide at the base
        // tapering toward the tip, brightest along its middle and fading to nothing at its edges and ends; and a round glow,
        // radius 1, brightest in the middle.
        static Mesh glowRayMesh, glowDiscMesh;

        static Mesh GlowRayMesh()
        {
            if (glowRayMesh != null) return glowRayMesh;
            float[] us = { -0.1f, 0.08f, 0.35f, 0.7f, 1.06f };
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i < us.Length; i++)
            {
                float u = us[i], hw = 0.5f * Mathf.Lerp(1, 0.25f, Mathf.Clamp01(u)), a = u <= 0 || u >= 1 ? 0 : Mathf.Pow(1 - u, 0.6f);
                v.Add(new Vector3(u, hw, 0)); c.Add(new Color(1, 1, 1, 0));
                v.Add(new Vector3(u, 0, 0)); c.Add(new Color(1, 1, 1, a));
                v.Add(new Vector3(u, -hw, 0)); c.Add(new Color(1, 1, 1, 0));
                if (i == 0) continue;
                int b = (i - 1) * 3;
                t.AddRange(new[] { b, b + 3, b + 1, b + 1, b + 3, b + 4, b + 1, b + 4, b + 2, b + 2, b + 4, b + 5 });
            }
            glowRayMesh = new Mesh { name = "glow ray" };
            glowRayMesh.SetVertices(v);
            glowRayMesh.SetColors(c);
            glowRayMesh.SetTriangles(t, 0);
            glowRayMesh.RecalculateBounds();
            return glowRayMesh;
        }

        internal static Mesh GlowDiscMesh()
        {
            if (glowDiscMesh != null) return glowDiscMesh;
            const int n = 24;
            var v = new List<Vector3> { Vector3.zero };
            var c = new List<Color> { Color.white };
            var t = new List<int>();
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n, r = ring == 0 ? 0.4f : 1;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0));
                    c.Add(new Color(1, 1, 1, ring == 0 ? 0.45f : 0));
                }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                t.AddRange(new[] { 0, 1 + j, 1 + i });                         // the middle
                t.AddRange(new[] { 1 + i, 1 + j, 1 + n + i, 1 + j, 1 + n + j, 1 + n + i }); // out to the edge
            }
            glowDiscMesh = new Mesh { name = "glow disc" };
            glowDiscMesh.SetVertices(v);
            glowDiscMesh.SetColors(c);
            glowDiscMesh.SetTriangles(t, 0);
            glowDiscMesh.RecalculateBounds();
            return glowDiscMesh;
        }

        // Thin ring, outer radius 1.
        static Mesh RingMesh()
        {
            if (ringMesh != null) return ringMesh;
            const int n = 48;
            var outer = Circle(n, 1);
            var inner = Circle(n, 0.8f);
            var v = new Vector3[n * 2];
            var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                v[i] = outer[i];
                v[n + i] = inner[i];
                int j = (i + 1) % n;
                tris[i * 6] = i; tris[i * 6 + 1] = j; tris[i * 6 + 2] = n + i;
                tris[i * 6 + 3] = j; tris[i * 6 + 4] = n + j; tris[i * 6 + 5] = n + i;
            }
            return ringMesh = MakeMesh(v, tris);
        }

        // A KO piece: flat, on the KO layer, drawn over everything in layer order
        // (0 streaks, 1 flashes, 2 rings, 3 sparkles).
        Fx KoPiece(Mesh mesh, Color c, bool additive, int order, float life, Action<Fx, float> update)
        {
            var mat = Mats.Unlit(c, additive);
            mat.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            mat.renderQueue = 3100 + order;
            var go = new GameObject("ko");
            go.transform.SetParent(koLayer, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var fx = new Fx { go = go, mat = mat, life = life, update = update };
            live.Add(fx);
            return fx;
        }

        void KoBlast(SimWorld w, SimEvent e)
        {
            if (e.port == linesPort) linesPort = -1; // (the finishing blow's speed lines stop as they're KO'd)
            var col = FighterView.SideColor(w, e.port);
            // Launch direction: the fighter's last movement, else straight out from the stage.
            var f = e.port >= 0 && e.port < w.fighters.Count ? w.fighters[e.port] : null;
            var dir = f != null ? new Vector2((float)(f.x - f.prevX), (float)(f.y - f.prevY)) : Vector2.zero;
            if (dir.sqrMagnitude < 0.1f) dir = new Vector2((float)e.x, (float)e.y - 30);
            dir.Normalize();
            var back = -dir; // the streak shoots back toward the stage
            var side = new Vector2(-back.y, back.x);
            float ang = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg;
            // Anchor: the KO point pulled inside the screen, in layer units.
            var view = PlaceKoLayer();
            float h = view.height / 2, halfW = view.width / 2 / h;
            var at = new Vector2(Mathf.Clamp(((float)e.x - view.center.x) / h, -halfW + 0.1f, halfW - 0.1f), Mathf.Clamp(((float)e.y - view.center.y) / h, -0.9f, 0.9f));

            BreakWall(w, e, col); // the arena's edge, broken where they went through it (EffectsView.Barrier.cs)
            // the effect of whoever knocked them out; nobody did: their own (KoStyles.cs)
            int by = e.by >= 0 && e.by < w.fighters.Count ? e.by : e.port;
            if (Ko3D(koStyle?.Invoke(by) ?? KoStyles.All[0], at, back, halfW, col)) // the 3D bursts (EffectsView.Ko3D.cs); the flat blast below only without their shader
            {
                if (VoidBody(f)) VoidKo(at);
                shakeRequest = 6;
                return;
            }

            // Impact: a hot white pop fading out through the player's colour (stacked
            // discs make a soft-edged glow), then shock rings.
            KoFlash(at, col, 0.75f, 24, false, 0.3f);
            KoFlash(at, Color.Lerp(col, Color.white, 0.3f), 0.5f, 20, false, 0.55f);
            KoFlash(at, Color.white, 0.34f, 14, true, 0.6f);
            KoFlash(at, Color.white, 0.2f, 10, true, 1f);
            KoRing(at, Color.white, 0.55f, 16);
            KoRing(at, col, 0.9f, 26);
            // Brawl Circuit's own touch: the KO shorts out like a blown circuit. The art pack's blown fuse (ko-short: circuit
            // traces cracking out from a white-hot pop, a hexagon flashing behind them) in the player's colour; without it, a
            // hexagon shockwave spinning out and a jagged bolt of lightning cracking back across the screen.
            var tint = Color.Lerp(col, Color.white, 0.35f);
            if (Fx60On) KoSheet("fx60t:shared/ko-edge-column", at, 1.7f, ang - 90, tint, 1); // the new pack's column, authored pointing up
            if (KoSheet("ko-short", at, 1.5f, 0, tint, 2) == null)
            {
                KoHex(at, Color.Lerp(col, Color.white, 0.4f), 1.25f, 30, 0);
                KoHex(at, col, 0.8f, 22, 30);
                var kinks = BoltKinks(10);
                KoBolt(at, ang, 1.9f, kinks, 0.05f, col, false, 0.9f, 40, 0);
                KoBolt(at, ang, 1.9f, kinks, 0.018f, Color.white, true, 1f, 34, 0);
                KoBolt(at, ang + UnityEngine.Random.Range(-14f, 14f), 1.1f, BoltKinks(7), 0.014f, Color.Lerp(col, Color.white, 0.6f), true, 0.85f, 26, 0.08f);
            }
            // off the top: the pack's far-off ping as well, a spark flashing where they went
            if (dir.y > 0.75f) KoSheet("ko-ping", at, 0.55f, 0, Color.Lerp(col, Color.white, 0.5f), 3);

            // The streak: the art pack's power surge racing back along a cable toward the stage (ko-streak, its pivot the KO
            // point) in the player's colour; without it, big and light blue, a soft halo round a glow, a lighter body and a
            // white-hot core, thin speed lines along it. A light blue flash and a moment's screen flash catch the eye.
            const float L = 2.6f;
            KoFlash(at, KoBlue, 1.1f, 22, true, 0.45f);
            bool streakArt = KoSheet("ko-streak", at, L, ang, tint, 0, 0.9f) != null;
            if (!streakArt) KoStreak(at, ang, L * 1.05f, 1.5f, KoBlue, true, 0.3f, 34, 0);
            if (!streakArt) KoStreak(at, ang, L, 0.95f, KoBlue, false, 0.85f, 50, 0);
            if (!streakArt) KoStreak(at, ang, L * 0.97f, 0.55f, KoPale, false, 0.9f, 46, 0);
            if (!streakArt) KoStreak(at, ang, L * 0.92f, 0.2f, Color.white, true, 1f, 40, 0);
            for (int i = 0; i < (streakArt ? 3 : 7); i++)
            {
                var start = at + side * UnityEngine.Random.Range(-0.45f, 0.45f);
                var c = i % 3 == 0 ? Color.white : i % 3 == 1 ? KoPale : KoBlue;
                KoStreak(start, ang + UnityEngine.Random.Range(-8f, 8f), L * UnityEngine.Random.Range(0.6f, 1.15f), UnityEngine.Random.Range(0.04f, 0.1f), c, true, 0.9f,
                    UnityEngine.Random.Range(26f, 36f), UnityEngine.Random.Range(0.03f, 0.14f));
            }
            ScreenFlash(KoPale, 0.22f, 7);

            // The confetti: the art pack's circuit chips (hexagon chips, bolts, trace bits, microchips, fuse halves...) in the
            // player's colour and a few light blues and whites, tumbling as they fly and fall; most burst out of the impact,
            // the rest scatter along the streak (without the pack: sparkles of every colour and size), then a few big ones.
            for (int i = 0; i < 40; i++)
            {
                float a = (ang + UnityEngine.Random.Range(-85f, 85f)) * Mathf.Deg2Rad;
                var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(0.012f, 0.06f);
                KoChip(at, v, KoChipColor(col), UnityEngine.Random.Range(0.08f, 0.17f), UnityEngine.Random.Range(45f, 80f));
            }
            for (int i = 0; i < 18; i++)
            {
                var p = at + back * L * UnityEngine.Random.Range(0.1f, 0.95f) + side * UnityEngine.Random.Range(-0.4f, 0.4f);
                var v = back * UnityEngine.Random.Range(0.002f, 0.012f) + UnityEngine.Random.insideUnitCircle * 0.008f;
                KoChip(p, v, KoChipColor(col), UnityEngine.Random.Range(0.06f, 0.12f), UnityEngine.Random.Range(35f, 65f));
            }
            for (int i = 0; i < 5; i++)
            {
                var p = at + back * L * UnityEngine.Random.Range(0.05f, 0.6f) + side * UnityEngine.Random.Range(-0.3f, 0.3f);
                Sparkle(p, UnityEngine.Random.insideUnitCircle * 0.01f, i % 2 == 0 ? Color.white : KoPale, UnityEngine.Random.Range(0.14f, 0.2f), UnityEngine.Random.Range(30f, 45f));
            }
            if (VoidBody(f)) VoidKo(at); // the Knight dissolves into the void, his mask's silhouette lingering
            shakeRequest = 6;
        }

        static readonly Color KoBlue = new Color(0.45f, 0.78f, 1f), KoPale = new Color(0.78f, 0.93f, 1f);

        // A KO sparkle: light blues most of all, then the party colours and their own.
        static Color KoSparkleColor(Color player) =>
            UnityEngine.Random.value < 0.35f ? (UnityEngine.Random.value < 0.5f ? KoBlue : KoPale) : SparkleColor(player);

        static Color SparkleColor(Color player) =>
            UnityEngine.Random.value < 0.2f ? player : SparkleColors[UnityEngine.Random.Range(0, SparkleColors.Length)];

        // A KO chip's colour: the player's most of all (lifted a little toward white), then light blues and white.
        static Color KoChipColor(Color player)
        {
            float r = UnityEngine.Random.value;
            return r < 0.6f ? Color.Lerp(player, Color.white, 0.2f) : r < 0.8f ? KoPale : r < 0.9f ? KoBlue : Color.white;
        }

        // One piece of the KO's confetti (the pack's ko-chips: eight pieces, a row of four spin frames each): a random
        // piece flying out from `at` at `vel` a frame (slowing as it goes), falling, spinning through its row, fading at
        // the end. Without the sheet, a sparkle.
        void KoChip(Vector2 at, Vector2 vel, Color c, float size, float life)
        {
            var d = LoadSheet("ko-chips");
            var fx = d != null ? KoSheet("ko-chips", at, size, UnityEngine.Random.Range(0f, 360f), c, 3) : null;
            if (fx == null) { Sparkle(at, vel, KoSparkleColor(c), size * 0.6f, life); return; }
            int row = UnityEngine.Random.Range(0, Mathf.Max(1, d.rows));
            float rate = UnityEngine.Random.Range(0.15f, 0.4f) * (UnityEngine.Random.value < 0.5f ? 1 : -1); // spin frames a tick, either way
            float phase = UnityEngine.Random.Range(0f, 4f), fall = UnityEngine.Random.Range(0.0003f, 0.0008f);
            float s = size * d.scale;
            fx.life = life;
            fx.update = (f, t) =>
            {
                var p = at + vel * life * 0.5f * (1 - (1 - t) * (1 - t)) + Vector2.down * fall * f.age * f.age * 0.5f;
                f.go.transform.localPosition = p;
                f.go.transform.localScale = Vector3.one * s * (t < 0.06f ? t / 0.06f : 1);
                int spin = ((int)Mathf.Floor(phase + f.age * rate) % d.cols + d.cols) % d.cols;
                f.mat.SetVector(FrameId, new Vector4(d.cols, d.rows, row * d.cols + spin, 0));
                f.mat.SetColor(ColorId, new Color(c.r, c.g, c.b, 1 - t * t * t));
            };
            fx.update(fx, 0);
        }

        // Sizes and positions below are in KO-layer units (1 = half the screen height).
        void KoFlash(Vector2 at, Color c, float size, float life, bool additive, float alpha)
        {
            KoPiece(DiscMesh(), c, additive, 1, life, (fx, t) =>
            {
                fx.go.transform.localPosition = at;
                // Snaps to full size almost at once, then swells slightly as it fades.
                fx.go.transform.localScale = Vector3.one * size * (t < 0.1f ? t / 0.1f : 1 + (t - 0.1f) * 0.5f);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, alpha * (1 - t) * (1 - t)));
            });
        }

        void KoRing(Vector2 at, Color c, float size, float life)
        {
            KoPiece(RingMesh(), c, true, 2, life, (fx, t) =>
            {
                fx.go.transform.localPosition = at;
                fx.go.transform.localScale = Vector3.one * size * (0.2f + (1 - (1 - t) * (1 - t)));
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.8f * (1 - t)));
            });
        }

        // A streak from `at` pointing along `angle`: shoots out over the first few
        // frames (after `delay`, a fraction of its life), then thins away.
        void KoStreak(Vector2 at, float angle, float length, float width, Color c, bool additive, float alpha, float life, float delay)
        {
            KoPiece(StreakMesh(), c, additive, 0, life, (fx, t) =>
            {
                float u = Mathf.Clamp01((t - delay) / (1 - delay));
                float grow = 1 - Mathf.Pow(1 - Mathf.Clamp01(u / 0.15f), 3);
                fx.go.transform.localPosition = at;
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, angle);
                fx.go.transform.localScale = new Vector3(Mathf.Max(0.001f, length * grow * (1 + 0.2f * u)), Mathf.Max(0.001f, width * Mathf.Pow(1 - u, 1.3f)), 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, u > 0 ? alpha * (1 - u * u) : 0));
            });
        }

        // A jagged lightning bolt from `at` along `angle`, `length` long, through the given kinks (BoltKinks: the
        // glow and its white core share them), `half` thick each side: it cracks out at once, flickers, thins away.
        void KoBolt(Vector2 at, float angle, float length, float[] kinks, float half, Color c, bool additive, float alpha, float life, float delay)
        {
            var mesh = BoltMesh(kinks, half, length);
            var fx = KoPiece(mesh, c, additive, 0, life, (f, t) =>
            {
                float u = Mathf.Clamp01((t - delay) / (1 - delay));
                f.go.transform.localPosition = at;
                f.go.transform.localRotation = Quaternion.Euler(0, 0, angle);
                float flick = u > 0 && u < 0.6f && Mathf.Repeat(u * 9, 1) < 0.25f ? 0.4f : 1; // it crackles
                f.go.transform.localScale = new Vector3(Mathf.Min(1, u * 8 + 0.001f), Mathf.Max(0.05f, 1 - u * 0.7f), 1);
                f.mat.SetColor("_Color", new Color(c.r, c.g, c.b, u > 0 ? alpha * flick * (1 - u * u) : 0));
            });
            fx.ownedMesh = mesh;
        }

        // Random sideways kinks of a bolt (layer units), first one 0 so it starts at the KO point.
        static float[] BoltKinks(int segs)
        {
            var k = new float[segs + 1];
            for (int i = 1; i <= segs; i++) k[i] = UnityEngine.Random.Range(-0.09f, 0.09f) * (1 - i / (float)segs * 0.4f);
            return k;
        }

        // A zigzag strip from x 0 to `length` through the kinks, `half` thick each side (tapering).
        static Mesh BoltMesh(float[] kinks, float half, float length)
        {
            int segs = kinks.Length - 1;
            var v = new Vector3[(segs + 1) * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs, hw = half * (1 - u * 0.6f);
                v[i * 2] = new Vector3(u * length, kinks[i] + hw, 0);
                v[i * 2 + 1] = new Vector3(u * length, kinks[i] - hw, 0);
                if (i < segs)
                {
                    int k = i * 6, a = i * 2;
                    tris[k] = a; tris[k + 1] = a + 2; tris[k + 2] = a + 1;
                    tris[k + 3] = a + 1; tris[k + 4] = a + 2; tris[k + 5] = a + 3;
                }
            }
            return MakeMesh(v, tris);
        }

        // A hexagon outline that spins and grows out of the KO point.
        void KoHex(Vector2 at, Color c, float size, float life, float spin)
        {
            KoPiece(HexMesh(), c, true, 2, life, (fx, t) =>
            {
                fx.go.transform.localPosition = at;
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, spin + t * 40);
                fx.go.transform.localScale = Vector3.one * size * (0.25f + 0.75f * (1 - (1 - t) * (1 - t)));
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.9f * (1 - t)));
            });
        }

        static Mesh hexMesh;
        static Mesh HexMesh()
        {
            if (hexMesh != null) return hexMesh;
            const int n = 6;
            var outer = Circle(n, 1);
            var inner = Circle(n, 0.86f);
            var v = new Vector3[n * 2];
            var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                v[i] = outer[i];
                v[n + i] = inner[i];
                int j = (i + 1) % n;
                tris[i * 6] = i; tris[i * 6 + 1] = j; tris[i * 6 + 2] = n + i;
                tris[i * 6 + 3] = j; tris[i * 6 + 4] = n + j; tris[i * 6 + 5] = n + i;
            }
            return hexMesh = MakeMesh(v, tris);
        }

        // A four-pointed star that drifts out (slowing down), spins and twinkles as it
        // fades. Solid (not additive) so the colours don't wash out against a bright sky.
        void Sparkle(Vector2 at, Vector2 vel, Color c, float size, float life)
        {
            float phase = UnityEngine.Random.value * Mathf.PI * 2, spin = UnityEngine.Random.Range(-240f, 240f), rate = UnityEngine.Random.Range(0.35f, 0.7f);
            KoPiece(StarMesh(), c, false, 3, life, (fx, t) =>
            {
                // Distance covered with the speed easing to zero: starts at `vel` per frame.
                fx.go.transform.localPosition = at + vel * life * 0.5f * (1 - (1 - t) * (1 - t));
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, spin * t);
                float twinkle = 0.55f + 0.45f * Mathf.Sin(phase + fx.age * rate);
                fx.go.transform.localScale = Vector3.one * size * twinkle * (t < 0.08f ? t / 0.08f : 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t));
            });
        }

        // Skid dust: a puff trail at the feet while a fighter brakes from a run or
        // turns around mid-run (the sim has no event for these, so it's driven
        // from the fighters' states each tick).
        readonly Dictionary<int, FState> lastState = new Dictionary<int, FState>();
        readonly Dictionary<int, float> skidCarry = new Dictionary<int, float>(); // distance slid since the last skid puff

        // Spilled-drink puddles (Peter's beer mug): flat amber pools, drying up at the end. Jack's: his sand (a sandy patch),
        // his banana peel and coconut (their models lying there).
        readonly Dictionary<int, (GameObject go, Material mat)> puddles = new Dictionary<int, (GameObject, Material)>();

        // A puddle's colour by its kind: a spilled beer (amber), Jack's sand from the jar of dirt (sandy), water (blue).
        static Color PuddleColor(string kind) => kind == "sand" ? new Color(0.78f, 0.66f, 0.44f, 0.9f) : kind == "water" ? new Color(0.35f, 0.7f, 1f, 0.7f) // (Club Penguin's water balloon)
            : new Color(0.88f, 0.66f, 0.23f, 0.8f);

        void UpdatePuddles(SimWorld w)
        {
            var seen = new HashSet<int>();
            foreach (var p in w.puddles)
            {
                if (p.kind == SimWorld.Pool) continue; // (Finn's: FinnLoops)
                seen.Add(p.uid);
                if (!puddles.TryGetValue(p.uid, out var pd))
                {
                    var mat = Mats.Unlit(PuddleColor(p.kind));
                    var go = Mats.Primitive(PrimitiveType.Cylinder, root, mat);
                    go.transform.localPosition = new Vector3((float)p.x, (float)p.y + 0.2f, 0);
                    go.transform.localScale = new Vector3((float)p.w * 2, 0.05f, 30);
                    // Jack's banana peel / coconut: the thing itself lying there (its model, 1 across), no pool
                    var item = p.kind == "banana" || p.kind == "coconut" ? ModelLibrary.Get("assets/models/props/js" + p.kind + ".glb") : null;
                    if (item != null)
                    {
                        go.GetComponent<Renderer>().enabled = false;
                        var m = item.Instantiate(root);
                        m.transform.SetParent(go.transform, true);
                        m.transform.localPosition = Vector3.zero;
                        m.transform.position = root.TransformPoint(new Vector3((float)p.x, (float)p.y + (p.kind == "coconut" ? 3.5f : 1.2f), 0));
                        m.transform.localScale = new Vector3(1 / go.transform.localScale.x, 1 / go.transform.localScale.y, 1 / go.transform.localScale.z) * 7f;
                    }
                    pd = (go, mat);
                    puddles[p.uid] = pd;
                }
                var pc = PuddleColor(p.kind);
                pd.mat.SetColor("_Color", new Color(pc.r, pc.g, pc.b, pc.a * Mathf.Min(1, p.life / 60f)));
            }
            var gone = new List<int>();
            foreach (var kv in puddles) if (!seen.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var uid in gone)
            {
                UnityEngine.Object.Destroy(puddles[uid].go);
                UnityEngine.Object.Destroy(puddles[uid].mat);
                puddles.Remove(uid);
            }
        }

        public void OnFighters(SimWorld w)
        {
            UpdateMoveLoops(w); // the move pack's loops: the psychic cage, the dome, the armour's sheen (EffectsView.Moves.cs)
            GrudgeLoops(w); // pink lightning, the swarm, Dash Barrage's bar (EffectsView.Grudge.cs)
            KaiserLoops(w); // the Recon Drone, the Marks, his laser sight (EffectsView.Kaiser.cs)
            UpdateEdgeWalls(w); // the arena's edge lighting up round whoever flies at it (EffectsView.Barrier.cs)
            KroakusLoops(w); // his aim, his launch, where he'll step out of the smoke (EffectsView.Kroakus.cs)
            BriggsLoops(w); // the ridge over him, the ball of rock, sparks and fuses (EffectsView.Briggs.cs)
            FinnLoops(w); // his puddles, the wave under him, spray (EffectsView.Finn.cs)
            ScourgeLoops(w); // ink dripping off somebody (EffectsView.Scourge.cs)
            CairnLoops(w); // his weight, crystal coming off him in the air (EffectsView.Cairn.cs)
            MaverickLoops(w); // where his bombs land, his fuse, the wind he makes (EffectsView.Maverick.cs)
            JackpotLoops(w); // his reels, his joker, his wheel (EffectsView.Jackpot.cs)
            DarwinLoops(w); // his banana shield, his boots (EffectsView.Darwin.cs)
            KurenaiLoops(w); // the fire on her tails, a crescent gathering (EffectsView.Kurenai.cs)
            MoranaLoops(w); // her clouds, the jet off her gun (EffectsView.Morana.cs)
            UpdatePuddles(w);
            UpdateAfflictions(w);
            UpdateBodyFire(w);
            foreach (var f in w.fighters)
            {
                lastState.TryGetValue(f.port, out var prev);
                // (a dash let go of into a stop slides on in IDLE: the view brakes it into the skid pose, so it gets the same dust)
                bool skid = f.state == FState.SKID || f.state == FState.RUN_TURN
                    || (f.state == FState.IDLE && f.grounded && System.Math.Abs(f.vx) > 0.8 && (prev == FState.DASH || prev == FState.RUN || prev == FState.IDLE));
                float size = (float)GameData.Character(f).height / 15f;
                // braking from a run: dust thrown back off the feet as they start to slide, then a puff left behind every so
                // far they slide (none once they've slowed down, so it doesn't pile up at their feet)
                float slideDir = f.vx > 0.05 ? 1 : f.vx < -0.05 ? -1 : f.facing;
                float puff = size * MoveDust;
                // turning round on the spot: a little puff off the pivot foot as the weight swings over it
                if (f.state == FState.TURN && prev != FState.TURN && f.grounded)
                {
                    FootPuffs((float)f.x, (float)f.y, 0, SizedCount(2, size), puff * 0.6f, size * 0.4f);
                    PivotScuff(f, 0, 0.6f); // (a small scuff off the pivot foot: EffectsView.Movement.cs)
                }
                if (skid && prev != f.state && !(f.state == FState.IDLE && prev == FState.IDLE))
                {
                    StepCloud(f.port, (float)f.x + slideDir * size * 1.6f, (float)f.y, slideDir, f.state == FState.RUN_TURN ? 0.7f : 0.55f, 1.25f); // (shoved ahead of the foot that digs in)
                    if (f.state != FState.IDLE) PivotScuff(f, slideDir, f.state == FState.RUN_TURN ? 1.1f : 1); // the planted foot's scuff
                    skidCarry[f.port] = 0;
                }
                else if (skid && System.Math.Abs(f.vx) > 0.4)
                {
                    skidCarry.TryGetValue(f.port, out var carry);
                    carry += Mathf.Abs((float)(f.x - f.prevX));
                    if (carry >= puff * 0.9f)
                    {
                        carry = 0;
                        FootPuffs((float)f.x - slideDir * size * 0.8f, (float)f.y, -slideDir * 0.08f * size, 1, puff * 0.85f, size * 0.4f);
                    }
                    skidCarry[f.port] = carry;
                }
                // putting a shield up: smoke shoved sharply out from the feet both ways; then more of it, all the while it's up
                bool shielding = (f.state == FState.SHIELD || f.state == FState.SHIELD_STUN) && f.grounded;
                if (shielding && prev != FState.SHIELD && prev != FState.SHIELD_STUN)
                {
                    int n = SizedCount(3, size);
                    SharpPuffs((float)f.x - size * 0.5f, (float)f.y, -1, n, puff * 0.85f, 1.3f * size);
                    SharpPuffs((float)f.x + size * 0.5f, (float)f.y, 1, n, puff * 0.85f, 1.3f * size);
                }
                else if (shielding && (w.frame + f.port) % 5 == 0)
                {
                    SharpPuffs((float)f.x - size * 0.5f, (float)f.y, -1, 1, puff * 0.6f, 0.9f * size);
                    SharpPuffs((float)f.x + size * 0.5f, (float)f.y, 1, 1, puff * 0.6f, 0.9f * size);
                }
                MotionFx(f, prev, size, puff); // strong attacks' kick-up, rolls, dodges, get-ups (EffectsView.Motion.cs)
                lastState[f.port] = f.state;
                ChargeSmoke(w, f, size, puff);
                DiArrow(f);
                // knocked along the ground by a hit (a grounded stagger, a slide after a knockdown): a dust trail at the feet
                double slide = f.kbx + (f.state == FState.KNOCKDOWN ? f.vx : 0);
                if (f.grounded && (f.state == FState.HITSTUN || f.state == FState.KNOCKDOWN) && f.hitlag == 0
                    && System.Math.Abs(slide) > CombatFeel.Reaction.slideDustSpeed && (w.frame + f.port) % 3 == 0)
                    Dust((float)f.x - Mathf.Sign((float)slide) * size * 2, (float)f.y, 2, 2 * size);
                LaunchTrail(f, (float)GameData.Character(f).height);
                bool hot = f.IsActive && f.state != FState.RESPAWN && f.percent > 175;
                if (hot && (w.frame + f.port) % 4 == 0) HotSmoke(f, (float)GameData.Character(f).height);
                // Rock Lee: green flame for his open gates; with his weights off, a little dust kicked up as he moves
                bool shown = f.IsActive && f.state != FState.RESPAWN;
                if (shown && f.gates > 0 && (w.frame + f.port) % System.Math.Max(1, 6 - f.gates) == 0)
                    GateAura((float)f.x, (float)f.y, (float)GameData.Character(f).height, f.gates);
                if (shown && f.weightsOff > 0 && f.grounded && System.Math.Abs(f.vx) > 1.5 && w.frame % 5 == 0) Dust((float)f.x, (float)f.y, 1, 2);
                // hypnotized by Crazy Dave's hypno-shroom: spirals going round their head
                if (shown && f.hypnoTimer > 0 && (w.frame + f.port) % 5 == 0)
                    HypnoSwirl((float)f.x, (float)f.y + (float)GameData.Character(f).height + 2, 12);
                SwimLines(w, f, shown);
                ReadyGlints(f, shown);
                // Baymax's armour up: purple lightning streaking across his body now and then, like the shield bubble's
                if (shown && f.armorHits > 0 && f.shrug <= 0 && (w.frame * 7 + f.port * 13) % 17 == 0 && UnityEngine.Random.value < 0.6f)
                    BodyArc(f.port, (float)GameData.Character(f).height, new Color(0.75f, 0.45f, 1f), new Color(0.6f, 0.25f, 1f), 1.2f);
            }
        }

        // Swimming through the air (Sassy's up special, MoveDef.swim; not a plane's level flight): motion lines streaming off
        // behind him the way he's going, from all along his body, and now and then a little bubble left behind.
        void SwimLines(SimWorld w, Fighter f, bool shown)
        {
            if (!shown || f.state != FState.SPECIAL || f.move == null || f.hitlag > 0) return;
            var m = GameData.Character(f).Move(f.move);
            if (m == null || m.swimFrom < 0 || m.swimLevel || f.stateFrame < m.swimFrom || f.stateFrame > m.swimTo) return;
            var v = new Vector2((float)(f.x - f.prevX), (float)(f.y - f.prevY));
            if (v.sqrMagnitude < 0.36f) return;
            float h = (float)GameData.Character(f).height;
            var back = -v.normalized;
            var side = new Vector2(-back.y, back.x);
            float cx = (float)f.x, cy = (float)f.y + h * 0.5f;
            if ((w.frame + f.port) % 2 == 0)
                for (int i = 0; i < 2; i++)
                {
                    float off = UnityEngine.Random.Range(-0.38f, 0.38f) * h, along = UnityEngine.Random.Range(0.1f, 0.35f) * h;
                    var from = new Vector2(cx, cy) + side * off + back * along;
                    Streak(from.x, from.y, back, h * UnityEngine.Random.Range(0.45f, 0.85f), UnityEngine.Random.Range(0.45f, 0.75f),
                        i == 0 ? Color.white : new Color(0.75f, 0.9f, 1f), UnityEngine.Random.Range(7f, 10f), false);
                }
            if ((w.frame + f.port) % 6 == 0)
            {
                var b = new Vector2(cx, cy) + side * UnityEngine.Random.Range(-0.3f, 0.3f) * h + back * h * 0.3f;
                Ring(b.x, b.y, new Color(0.7f, 0.9f, 1f), UnityEngine.Random.Range(1.2f, 2.2f), 14);
            }
        }

        // Bringing a weapon up (MoveDef.ready: Donny's sniper, until it's aimed): the blue "ability" glint at his hands as he
        // pulls it out, then blue twinkles and a faint glow flickering there until he has it up.
        void ReadyGlints(Fighter f, bool shown)
        {
            if (!shown || f.move == null || f.hitlag > 0 || !(f.state == FState.SPECIAL || f.state == FState.ATTACK || f.state == FState.AIR_ATTACK)) return;
            var m = GameData.Character(f).Move(f.move);
            if (m == null || m.readyFrom < 0 || f.stateFrame < m.readyFrom || f.stateFrame > m.readyTo) return;
            float h = (float)GameData.Character(f).height;
            var l = bonePos?.Invoke(f.port, "hand.l");
            var r = bonePos?.Invoke(f.port, "hand.r");
            var at = l.HasValue && r.HasValue ? (l.Value + r.Value) * 0.5f : r ?? l ?? new Vector3((float)f.x + f.facing * h * 0.25f, (float)f.y + h * 0.5f, 0);
            int into = f.stateFrame - m.readyFrom;
            if (into == 0) Glint(at.x, at.y, 7, AbilityAura, AbilityRay, AbilitySparkle, true);
            else if (into % 3 == 0)
            {
                Flash(at.x, at.y, AbilityAura, h * 0.12f, 6, 0.3f);
                Twinkle(at.x + UnityEngine.Random.Range(-0.08f, 0.08f) * h, at.y + UnityEngine.Random.Range(-0.08f, 0.08f) * h,
                    h * UnityEngine.Random.Range(0.1f, 0.15f), AbilityTwinkle, 6, UnityEngine.Random.Range(-20f, 20f));
            }
        }

        // Sassy's guitar strum (his counter catching a blow): a blast of music going out from it: rings of sound, arcs of it
        // sweeping out ahead, and music notes in gold, pink and blue flying out (most of them ahead, at whoever hit him),
        // bobbing, turning, swelling and fading.
        static readonly Color[] NoteColors = { new Color(1f, 0.85f, 0.25f), new Color(1f, 0.45f, 0.75f), new Color(0.45f, 0.8f, 1f), Color.white };

        void MusicBlast(SimEvent e)
        {
            var f = FxFighter(e.port);
            int face = f != null && f.facing < 0 ? -1 : 1;
            float x = (float)e.x + (float)e.dx, y = (float)e.y + (float)e.dy;
            Ring(x, y, new Color(1f, 0.9f, 0.45f), 26, 18);
            Ring(x, y, Color.white, 36, 24);
            Ring(x, y, new Color(1f, 0.9f, 0.45f), 46, 30);
            Flash(x, y, new Color(1f, 0.85f, 0.4f), 18, 10, 0.7f);
            // arcs of sound sweeping out ahead
            for (int i = 0; i < 3; i++)
            {
                float delay = i * 3, k = i;
                Later(delay, () => MeshFx(HalfArcMesh(), new Color(1f, 0.9f, 0.5f), true, 14, (fx, t) =>
                {
                    float r = 14 + 34 * t + 6 * k;
                    fx.go.transform.localPosition = new Vector3(x + face * (6 + 30 * t), y, -3.3f);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, face > 0 ? -90 : 90);
                    fx.go.transform.localScale = new Vector3(r * 0.55f, r, 1);
                    fx.mat.SetColor("_Color", new Color(1f, 0.9f, 0.5f, 1 - t));
                }, vertexColors: true));
            }
            var font = FighterView.BuiltinFont();
            for (int i = 0; i < 16; i++)
            {
                float a = i < 11 ? UnityEngine.Random.Range(-0.7f, 0.7f) : UnityEngine.Random.Range(0f, Mathf.PI * 2); // most ahead
                var dir = new Vector2(Mathf.Cos(a) * (i < 11 ? face : 1), Mathf.Sin(a));
                float speed = UnityEngine.Random.Range(1.6f, 3f), size = UnityEngine.Random.Range(0.45f, 0.75f), spin = UnityEngine.Random.Range(-6f, 6f);
                float bob = UnityEngine.Random.Range(0f, 6f), delay = UnityEngine.Random.Range(0f, 4f);
                var col = NoteColors[i % NoteColors.Length];
                var go = new GameObject("Note");
                go.transform.SetParent(root, false);
                var tm = go.AddComponent<TextMesh>();
                tm.text = i % 3 == 0 ? "\u266B" : "\u266A";
                tm.anchor = TextAnchor.MiddleCenter;
                tm.fontSize = 64;
                tm.fontStyle = FontStyle.Bold;
                Material mat;
                if (font != null) { tm.font = font; mat = new Material(font.material); }
                else mat = Mats.Unlit(col);
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                live.Add(new Fx
                {
                    go = go, mat = mat, life = 30 + delay, update = (fx, t) =>
                    {
                        float u = Mathf.Max(0, fx.age - delay) / 30f;
                        var p = new Vector2(x, y) + dir * (8 + speed * 30 * (1 - (1 - u) * (1 - u))); // shot out, slowing
                        fx.go.transform.localPosition = new Vector3(p.x, p.y + Mathf.Sin(fx.age * 0.5f + bob) * 1.5f, -3.5f);
                        fx.go.transform.localRotation = Quaternion.Euler(0, 0, spin * fx.age);
                        tm.characterSize = size * (u < 0.15f ? u / 0.15f : 1);
                        tm.color = new Color(col.r, col.g, col.b, fx.age < delay ? 0 : u < 0.7f ? 1 : (1 - u) / 0.3f);
                    },
                });
            }
            shakeRequest = Mathf.Max(shakeRequest, 2);
        }

        // Sassy drawing on his joint (his neutral special): the tip glows, embers float up off it and a blue twinkle, at the
        // hand he's smoking it with.
        void JointDrag(SimEvent e)
        {
            var hand = bonePos?.Invoke(e.port, "handslot.r");
            float x = hand?.x ?? (float)e.x + (float)e.dx, y = hand?.y ?? (float)e.y + (float)e.dy;
            Flash(x, y, new Color(1f, 0.5f, 0.15f), 4, 14, 0.8f);
            Embers(x, y, new Vector2(0, 0.5f), 5, 0.9f);
            Twinkle(x, y, 5, AbilityTwinkle, 7, UnityEngine.Random.Range(-15f, 15f));
        }

        // Sharp dust flung along the floor ahead of a push of smoke (dir +1 / -1): thin grains and streaks shooting out low
        // and fast, stretched along their flight, stopping dead (speed x 0.8 a frame), light and dark so they show on any
        // floor. size: a grain's thickness.
        void DirDust(float x, float y, float dir, int count, float speed, float size)
        {
            const float drag = 0.8f;
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.Range(0f, 22f) * Mathf.Deg2Rad, v = speed * UnityEngine.Random.Range(0.8f, 1.6f);
                var vel = new Vector3(Mathf.Cos(a) * dir, Mathf.Sin(a), 0) * v;
                var p0 = new Vector3(x + dir * UnityEngine.Random.Range(0f, 1f) * size, y + UnityEngine.Random.Range(0.2f, 1.2f) * size, UnityEngine.Random.Range(-3f, -1f));
                var c = i % 2 == 0 ? DustLit : DustShade;
                float life = UnityEngine.Random.Range(9f, 14f), sz = size * UnityEngine.Random.Range(0.7f, 1.2f);
                float rot = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
                Spawn(PrimitiveType.Cube, c, false, life, (fx, t) =>
                {
                    float f = t * life, slow = Mathf.Pow(drag, f);
                    fx.go.transform.localPosition = p0 + vel * ((1 - slow) / (1 - drag));
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, rot);
                    fx.go.transform.localScale = new Vector3(sz * (0.8f + 4f * slow), sz * 0.3f * (1 - 0.5f * t), sz * 0.3f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t));
                });
            }
        }

        // Thrown: a quick purple sparkle as big as they are flashes on them, a little toward the one throwing them.
        void ThrownStar(SimEvent e)
        {
            var v = FxFighter(e.port);
            if (v == null) return;
            var a = FxFighter(e.attacker);
            float h = (float)GameData.Character(v).height;
            float side = a != null && a.x != v.x ? Mathf.Sign((float)(a.x - v.x)) : -v.facing;
            Twinkle((float)v.x + side * h * 0.18f, (float)v.y + h * 0.5f, h * 0.55f, new Color(0.72f, 0.38f, 1f), 8, side * 15);
        }

        // The DI indicator (Smash Ultimate's): while someone frozen in a hit's hitstop holds the stick, a short faint blue
        // streak from them the way the launch will go with that DI (Combat.DiAngle: what they'll actually get).
        readonly Dictionary<int, (GameObject go, Transform glow, Transform core)> diArrows = new Dictionary<int, (GameObject, Transform, Transform)>();

        void DiArrow(Fighter f)
        {
            var L = f.pendingLaunch;
            bool on = f.hitlag > 0 && L != null && L.kb > 0 && !L.noPush && SimMath.Hypot(f.input.lx, f.input.ly) > Mech.STICK_DEADZONE;
            if (!diArrows.TryGetValue(f.port, out var arrow))
            {
                if (!on) return;
                var go = new GameObject("DI P" + (f.port + 1));
                go.transform.SetParent(root, false);
                    Transform Part(string name, Color c, float z)
                {
                    var p = new GameObject(name);
                    p.transform.SetParent(go.transform, false);
                    p.transform.localPosition = new Vector3(0, 0, z);
                    p.AddComponent<MeshFilter>().sharedMesh = StreakMesh();
                    p.AddComponent<MeshRenderer>().sharedMaterial = Mats.Unlit(c, true);
                    return p.transform;
                }
                arrow = (go, Part("glow", new Color(0.3f, 0.55f, 1f, 0.35f), 0), Part("core", new Color(0.7f, 0.85f, 1f, 0.45f), -0.05f));
                diArrows[f.port] = arrow;
            }
            if (arrow.go.activeSelf != on) arrow.go.SetActive(on);
            if (!on) return;
            float h = (float)GameData.Character(f).height;
            float ang = (float)Sim.Combat.DiAngle(L.angle, f.input.lx, f.input.ly);
            var d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
            arrow.go.transform.localPosition = new Vector3((float)f.x + d.x * h * 0.25f, (float)f.y + h * 0.5f + d.y * h * 0.25f, -3.6f);
            arrow.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
            arrow.glow.localScale = new Vector3(h * 0.75f, h * 0.12f, 1);
            arrow.core.localScale = new Vector3(h * 0.65f, h * 0.04f, 1);
        }

        // Charging a smash on the ground: smoke pushed out from the feet away from where the blow will go (both ways for one
        // that goes up or down, or out both sides), a gust as the charge starts, then bursts that come faster and push
        // harder the longer it's held.
        readonly HashSet<int> smashCharging = new HashSet<int>(); // fighters charging a smash on the ground (ChargeSmoke)

        void ChargeSmoke(SimWorld w, Fighter f, float size, float puff)
        {
            var def = GameData.Character(f);
            var m = f.charging && f.grounded && f.move != null && f.state == FState.ATTACK ? def.Move(f.move) : null;
            if (m == null || !m.HasCharge || m.kind != "ground")
            {
                smashCharging.Remove(f.port);
                return;
            }
            float k = (float)m.ChargeFraction(f.chargeFrames);
            bool start = smashCharging.Add(f.port);
            int every = Mathf.RoundToInt(Mathf.Lerp(6, 4, k)) * (lowFx ? 2 : 1);
            if (!start && (w.frame + f.port) % every != 0) return;
            // where the blow goes: its hitboxes out in front (smoke goes back), behind (smoke goes forward), or both / neither
            int fwd = 0, bwd = 0;
            foreach (var hb in m.hitboxes)
            {
                if (hb.isGrab) continue;
                if (hb.x > def.height * 0.25) fwd++;
                else if (hb.x < -def.height * 0.25) bwd++;
            }
            int away = fwd > 0 && bwd == 0 ? -f.facing : bwd > 0 && fwd == 0 ? f.facing : 0;
            int n = SizedCount(start ? 4 : k > 0.5f ? 4 : 3, size);
            float speed = (start ? 1.3f : 0.8f + 0.7f * k) * size, r = puff * (1.05f + 0.55f * k);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                bool main = away == 0 || dir == away; // (the side the blow goes to gets a low bank of it, so the feet stand in smoke)
                float x = (float)f.x + dir * size * (main ? 0.9f : 0.6f), share = main ? 1 : 0.55f;
                if (start && main) StepCloud(f.port, x + dir * size * 0.8f, (float)f.y, dir, 0.95f);
                ChargeBillows(x, (float)f.y, dir, main ? n : Mathf.Max(1, n / 2), r * share, speed * share);
            }
        }

        // The charge's own smoke: solid white billows rolling out from the feet that swell to about half the fighter's height
        // and tear up in under half a second, so a held charge keeps a full bank of it going. They stay behind the fighter
        // (only a thin low wisp passes in front), so the pose always reads.
        void ChargeBillows(float x, float y, float dir, int count, float radius, float speed)
        {
            DirDust(x, y, dir, count + 1, speed * 1.6f, radius * 0.35f);
            for (int i = 0; i < count; i++)
            {
                float r = radius * UnityEngine.Random.Range(0.75f, 1.2f);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + dir * radius * UnityEngine.Random.Range(0f, 0.8f), y + r * 0.6f, radius * UnityEngine.Random.Range(2.4f, 3.2f)),
                    vel = new Vector3(dir * speed * UnityEngine.Random.Range(0.7f, 1.4f), UnityEngine.Random.Range(0.02f, 0.09f) * r, 0), drag = 0.86f, rise = 0.018f * r,
                    size = r, grow = 1.0f,
                    life = UnityEngine.Random.Range(20f, 28f), erodeFrom = 0.42f,
                    lit0 = PuffWhite, lit1 = PuffWhite, shade0 = PuffShade, shade1 = PuffShade,
                    spin = UnityEngine.Random.Range(-0.03f, 0.03f),
                });
            }
            haze.Add(new PuffBatch.Puff
            {
                pos = new Vector3(x, y + radius * 0.3f, -2),
                vel = new Vector3(dir * speed * UnityEngine.Random.Range(0.8f, 1.2f), 0, 0), drag = 0.84f, rise = 0.006f * radius,
                size = radius * 0.55f, grow = 0.9f, life = UnityEngine.Random.Range(12f, 16f), erodeFrom = 0.25f, opacity = DustOpacity,
                lit0 = PuffWhite, lit1 = PuffWhite, shade0 = PuffShade, shade1 = PuffShade,
                spin = UnityEngine.Random.Range(-0.04f, 0.04f),
            });
        }

        // Launch smoke (like Smash Ultimate): a fighter sent tumbling leaves a trail of smoke puffs laid along the path they
        // fly, so it trails along with them and a faster launch draws a longer streak; the harder the launch, the thicker
        // it is. Its colour is their percent: white with pale blue shading below 50%, turning a light pinkish white with
        // pink accents by about 130%, deep red only past 200%. It thins out into a ragged mix of big and small puffs as
        // the launch dies down.
        class Launch
        {
            public float power, speed0;
            public float carry;      // distance flown since the last puff
            public Color lit, shade;
        }

        readonly Dictionary<int, Launch> launches = new Dictionary<int, Launch>();
        static readonly Color TrailWhite = Color.white, TrailBlue = new Color(0.84f, 0.9f, 1f);
        static readonly Color TrailPink = new Color(1f, 0.92f, 0.95f), TrailPinkShade = new Color(0.97f, 0.74f, 0.83f);
        static readonly Color TrailRed = new Color(0.86f, 0.15f, 0.13f), TrailRedShade = new Color(0.5f, 0.05f, 0.08f);

        static (Color lit, Color shade) TrailColours(float percent)
        {
            float pink = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(50, 130, percent));
            float red = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(200, 260, percent));
            return (Color.Lerp(Color.Lerp(TrailWhite, TrailPink, pink), TrailRed, red),
                    Color.Lerp(Color.Lerp(TrailBlue, TrailPinkShade, pink), TrailRedShade, red));
        }

        void StartLaunchTrail(SimWorld w, SimEvent e)
        {
            if (!e.tumble || e.port < 0 || e.port >= w.fighters.Count) return;
            var f = w.fighters[e.port];
            var (lit, shade) = TrailColours((float)f.percent);
            launches[e.port] = new Launch
            {
                power = Mathf.Clamp01(((float)e.kb - 80f) / 220f), // 0 at the tumble threshold (80 knockback), 1 at kill-range launches (300+)
                speed0 = Mathf.Max(0.01f, Mathf.Sqrt((float)(f.kbx * f.kbx + f.kby * f.kby))),
                lit = lit, shade = shade,
            };
        }

        void LaunchTrail(Fighter f, float height)
        {
            if (!launches.TryGetValue(f.port, out var L)) return;
            // Keeps trailing into tumble after hitstun ends, until the launch dies down.
            if (!(f.state == FState.HITSTUN && f.tumble) && f.state != FState.TUMBLE)
            {
                launches.Remove(f.port);
                return;
            }
            if (f.hitlag > 0) return;
            var move = new Vector2((float)(f.x - f.prevX), (float)(f.y - f.prevY));
            float fade = Mathf.Sqrt((float)(f.kbx * f.kbx + f.kby * f.kby)) / L.speed0; // the trail thins as the launch decays
            if (fade < 0.12f)
            {
                launches.Remove(f.port);
                return;
            }
            LaunchStreak(f, height, L.power); // a motion line stretched back along the flight
            // a puff every so often along this frame's path (a fast flight lays more of them, further apart in time)
            float size = height * (0.056f + 0.112f * L.power) * (0.6f + 0.4f * fade);
            float spacing = Mathf.Max(0.5f, size * (L.power < 0.25f ? 1.4f : 0.9f));
            float len = move.magnitude;
            L.carry += len;
            for (int n = 0; L.carry >= spacing && n < 5; n++)
            {
                L.carry -= spacing;
                float back = len > 0 ? L.carry / len : 0; // how far back along this frame's path
                SmokePuff((float)f.x - move.x * back, (float)f.y - move.y * back + height * 0.45f, size, L, fade);
            }
            if (L.carry > spacing) L.carry = 0;
        }

        void SmokePuff(float x, float y, float size, Launch L, float fade)
        {
            var pos = new Vector3(x, y, 2) + new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * size * 0.3f;
            var drift = new Vector3(UnityEngine.Random.Range(-0.05f, 0.05f), UnityEngine.Random.Range(0.015f, 0.075f), 0);
            // a mix of bigger and smaller puffs, more ragged toward the end of the trail
            float ragged = 1 - fade;
            float k = UnityEngine.Random.value < 0.25f + 0.25f * ragged ? UnityEngine.Random.Range(0.35f, 0.6f) : UnityEngine.Random.Range(0.85f, 1.15f + 0.3f * ragged);
            puffs.Add(new PuffBatch.Puff
            {
                pos = pos, vel = drift,
                size = size * k, grow = 1.4f,
                life = (20 + 30 * L.power) * UnityEngine.Random.Range(0.85f, 1.15f) * (0.7f + 0.3f * k),
                // light launches' puffs break up sooner: a thin trail; hard ones hold together as a thick one
                erodeFrom = 0.1f + 0.35f * L.power * fade,
                lit0 = L.lit, lit1 = L.lit, shade0 = L.shade, shade1 = L.shade * 0.95f,
                spin = UnityEngine.Random.Range(-0.03f, 0.03f),
            });
        }

        // Past 175% a fighter smokes as if red hot: faint grey wisps rising off them all the time, a little thicker the higher.
        void HotSmoke(Fighter f, float height)
        {
            float k = Mathf.InverseLerp(175, 250, (float)f.percent);
            haze.Add(new PuffBatch.Puff
            {
                pos = new Vector3((float)f.x + UnityEngine.Random.Range(-0.22f, 0.22f) * height, (float)f.y + UnityEngine.Random.Range(0.25f, 0.9f) * height, 1),
                vel = new Vector3(UnityEngine.Random.Range(-0.04f, 0.04f), 0.12f, 0), drag = 0.97f, rise = 0.05f,
                size = height * UnityEngine.Random.Range(0.05f, 0.08f), grow = 1.3f,
                life = UnityEngine.Random.Range(40f, 55f), erodeFrom = 0.3f,
                lit0 = new Color(0.82f, 0.82f, 0.85f), lit1 = new Color(0.82f, 0.82f, 0.85f), shade0 = new Color(0.58f, 0.58f, 0.64f), shade1 = new Color(0.58f, 0.58f, 0.64f),
                opacity = 0.14f + 0.12f * k,
                spin = UnityEngine.Random.Range(-0.02f, 0.02f),
            });
        }

        public void Update(float dtFrames)
        {
            SheetLoader.Pump();
            PlaceKoLayer();
            PlayRequests(); // the steps' puffs and the swing smears FighterView asked for (EffectsView.Movement.cs)
            UpdateBreakerFx(dtFrames); // Donny's volcano, Aang's Avatar State (EffectsView.Breaker.cs)
            if (kraken != null) // (Scourge's Final Smash: KrakenScene.cs)
            {
                kraken.Update(fxWorld, dtFrames);
                if (kraken.Done) ClearScourge();
            }
            clock += dtFrames;
            for (int i = later.Count - 1; i >= 0; i--)
                if (i < later.Count && later[i].at <= clock)
                {
                    var act = later[i].act;
                    later.RemoveAt(i);
                    act();
                }
            puffs.Update(dtFrames);
            haze.Update(dtFrames);
            TickLive(dtFrames);
        }

        void TickLive(float dtFrames)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var fx = live[i];
                fx.age += dtFrames;
                float t = Mathf.Min(1, fx.age / fx.life);
                fx.update(fx, t);
                if (fx.fancy > 0) TickFancy(fx);
                if (fx.tinted && (fx.fadeIn > 0 || fx.fadeOut > 0)) ApplyTint(fx);
                if (fx.age >= fx.life)
                {
                    if (!Recycle(fx))
                    {
                        UnityEngine.Object.Destroy(fx.go);
                        if (fx.ownedMesh != null) UnityEngine.Object.Destroy(fx.ownedMesh);
                        UnityEngine.Object.Destroy(fx.mat);
                    }
                    live.RemoveAt(i);
                }
            }
        }

        // A finished Spawn effect back into the pool, if it's still the plain shape with its own material.
        bool Recycle(Fx fx)
        {
            if (fx.pooledMesh != null && fx.ownedMesh == null && fx.go != null && fx.mat != null)
            {
                if (!meshPool.TryGetValue(fx.pooledMesh, out var mfree)) meshPool[fx.pooledMesh] = mfree = new Stack<(GameObject, Material)>();
                var mr = fx.go.GetComponent<Renderer>();
                var mmf = fx.go.GetComponent<MeshFilter>();
                if (mfree.Count >= PoolMax || mr == null || mr.sharedMaterial != fx.mat || mmf == null || mmf.sharedMesh != fx.pooledMesh
                    || fx.go.transform.childCount > 0) return false;
                fx.go.SetActive(false);
                mfree.Push((fx.go, fx.mat));
                return true;
            }
            if (fx.prim == null || fx.ownedMesh != null || fx.go == null || fx.mat == null) return false;
            var type = fx.prim.Value;
            if (!pool.TryGetValue(type, out var free)) pool[type] = free = new Stack<(GameObject, Material)>();
            if (free.Count >= PoolMax) return false;
            var r = fx.go.GetComponent<Renderer>();
            var mf = fx.go.GetComponent<MeshFilter>();
            if (r == null || r.sharedMaterial != fx.mat || mf == null || !primMesh.TryGetValue(type, out var m) || mf.sharedMesh != m
                || fx.go.transform.childCount > 0) return false;
            fx.go.SetActive(false);
            free.Push((fx.go, fx.mat));
            return true;
        }

        public void Clear()
        {
            ClearKaiser();
            ClearGrudge();
            ClearKroakus(); ClearDarwin(); ClearBriggs(); ClearFinn(); crnSeen.Clear(); ClearMaverick(); ClearJackpot(); ClearMorana(); ClearHazards(); ClearItems();
            edgeWalls.Clear();
            ClearScourge();
            foreach (var fx in live)
            {
                UnityEngine.Object.Destroy(fx.go);
                if (fx.ownedMesh != null) UnityEngine.Object.Destroy(fx.ownedMesh);
            }
            live.Clear();
            puffs.Clear();
            haze.Clear();
            later.Clear();
            launches.Clear();
            smashCharging.Clear();
            afflicted.Clear();
            foreach (var a in diArrows.Values) UnityEngine.Object.Destroy(a.go);
            diArrows.Clear();
            foreach (var pd in puddles.Values) UnityEngine.Object.Destroy(pd.go);
            puddles.Clear();
            ClearBreakerFx();
            ReleaseFinishTex(); // (the finishing blow's burst)
            if (finishDraw != null) UnityEngine.Object.Destroy(finishDraw);
            finishDraw = null;
        }
    }
}
