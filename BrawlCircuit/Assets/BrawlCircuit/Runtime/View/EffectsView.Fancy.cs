// The shared look of the fight's effects (Vfx.shader): every flash, ring, swipe, star, spark and streak EffectsView draws
// from one of its flat shapes is drawn here inside a card by that shader instead: white-hot heart, the effect's own colour,
// a deep rim that reads on a bright stage, torn by noise and eaten away as it goes. The callers don't change: MeshFx and
// Spawn hand over the shape, Update hands over its age. (Low performance keeps the plain shapes.)
// And the pieces only this shader can draw: Jet (fire, exhaust, muzzle flashes), Blast (an impact's ball), Column (a pillar
// of energy), Crackle (lightning), Spray (sparks that slow and fall), and KeepFancy (one held while it's wanted: shots).
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        const int VRing = 1, VArc = 2, VSpike = 3, VStar = 4, VContact = 5, VGlow = 6, VBall = 7, VCloud = 8, VBar = 9, VJet = 10, VBlast = 11, VBolt = 12, VColumn = 13;

        static Shader fancyShader;
        static readonly int KindId = Shader.PropertyToID("_Kind"), ShapeId = Shader.PropertyToID("_P"), AgeId = Shader.PropertyToID("_Age"),
            SeedId = Shader.PropertyToID("_Seed"), CoverId = Shader.PropertyToID("_Cover");
        static readonly Mesh[] fancyCards = new Mesh[14];

        // The card each kind is drawn in: room round the shape for its glow.
        static Mesh FancyCard(int kind)
        {
            if (fancyCards[kind] != null) return fancyCards[kind];
            Vector4 b; // x0, x1, y0, y1
            switch (kind)
            {
                case VRing: case VArc: b = new Vector4(-1.12f, 1.12f, -1.12f, 1.12f); break;
                case VSpike: b = new Vector4(-0.1f, 1.02f, -0.9f, 0.9f); break;
                case VContact: b = new Vector4(-1.45f, 1.45f, -1.45f, 1.45f); break;
                case VBall: case VCloud: b = new Vector4(-0.86f, 0.86f, -0.86f, 0.86f); break;
                case VBar: b = new Vector4(-1.6f, 1.6f, -1.6f, 1.6f); break;
                case VJet: b = new Vector4(-0.14f, 1.02f, -1f, 1f); break;
                case VBlast: b = new Vector4(-1.35f, 1.35f, -1.35f, 1.35f); break;
                case VBolt: b = new Vector4(0, 1, -1, 1); break;
                case VColumn: b = new Vector4(-1.1f, 1.1f, 0, 1.02f); break;
                default: b = new Vector4(-1, 1, -1, 1); break;
            }
            var m = MakeMesh(new[] { new Vector3(b.x, b.z, 0), new Vector3(b.y, b.z, 0), new Vector3(b.y, b.w, 0), new Vector3(b.x, b.w, 0) }, new[] { 0, 1, 2, 0, 2, 3 });
            m.name = "vfx card " + kind;
            return fancyCards[kind] = m;
        }

        // How a flat shape is drawn: its kind and settings (0: as it is).
        static int FancyKind(Mesh mesh, out Vector4 shape)
        {
            shape = Vector4.zero;
            if (mesh == null) return 0;
            if (mesh == glowDiscMesh) return VGlow;
            if (mesh == ringMesh) { shape.y = 0.24f; return VRing; }
            if (mesh == streakMesh) return VSpike;
            if (mesh == starMesh) return VStar;
            if (mesh == discMesh) return VContact;
            foreach (var kv in echoArcs)
                if (kv.Value == mesh)
                {
                    shape = new Vector4(kv.Key.Item1 * Mathf.Deg2Rad, kv.Key.Item2 / 100f, 0, 0);
                    return kv.Key.Item1 >= 180 ? VRing : VArc;
                }
            return 0;
        }

        bool FancyOn => !lowFx && (fancyShader != null || (fancyShader = Shader.Find("BrawlCircuit/Vfx")) != null);

        // A ring of light for something that keeps its own object (Echo's shots): its card and a material for it (null: draw it plain).
        public static bool FancyRing(float thickness, Color c, out Mesh card, out Material mat)
        {
            card = null;
            mat = null;
            if (fancyShader == null) fancyShader = Shader.Find("BrawlCircuit/Vfx");
            if (fancyShader == null) return false;
            card = FancyCard(VRing);
            mat = new Material(fancyShader);
            mat.SetFloat(KindId, VRing);
            mat.SetVector(ShapeId, new Vector4(0, thickness, 0, 0));
            mat.SetFloat(SeedId, Random.value * 10);
            mat.SetColor("_Color", c);
            return true;
        }

        // A piece drawn by the shader. update sets its place and colour each frame, as any other's.
        Fx Fancy(int kind, Vector4 shape, Color c, float life, Action<Fx, float> update, float cover = 0.45f)
        {
            var card = FancyCard(kind);
            GameObject go = null;
            Material mat = null;
            if (meshPool.TryGetValue(card, out var free))
                while (free.Count > 0 && go == null)
                {
                    var (pg, pm) = free.Pop();
                    if (pg == null || pm == null) continue;
                    go = pg;
                    mat = pm;
                    Undress(mat);
                    go.transform.localPosition = Vector3.zero;
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;
                    go.SetActive(true);
                }
            if (go == null)
            {
                mat = new Material(fancyShader);
                go = new GameObject("vfx");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = card;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            mat.SetFloat(KindId, kind);
            mat.SetVector(ShapeId, shape);
            mat.SetFloat(AgeId, 0);
            mat.SetFloat(SeedId, Random.value * 10);
            mat.SetFloat(CoverId, cover);
            mat.SetColor("_Color", c);
            var fx = new Fx { go = go, mat = mat, life = life * LifeK, update = update, pooledMesh = card, fancy = kind, shape = shape };
            Dress(fx, kind == VGlow);
            live.Add(fx);
            return fx;
        }

        // Each frame, once it's placed: its age (from when it shows: `wait` frames in), the time its noise runs on.
        void TickFancy(Fx fx)
        {
            fx.mat.SetFloat(AgeId, fx.life > 1e6f ? 0 : Mathf.Clamp01((fx.age - fx.wait) / Mathf.Max(0.01f, fx.life - fx.wait)));
            if (fx.fancy == VBar)
            {
                var s = fx.go.transform.localScale;
                float ax = Mathf.Abs(s.x), ay = Mathf.Max(1e-4f, Mathf.Abs(s.y));
                fx.shape.y = ay > ax ? 1 : 0; // (long along y: turned)
                fx.shape.x = Mathf.Clamp(2 * Mathf.Max(ax, ay) / Mathf.Max(1e-4f, Mathf.Min(ax, ay)), 2, 60);
            }
            else if (fx.fancy < VJet) return;
            fx.shape.w = clock / 60f;
            fx.mat.SetVector(ShapeId, fx.shape);
        }

        static Vector3 Toward(float deg) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0);
        static float Out(float t) => 1 - (1 - t) * (1 - t) * (1 - t);

        // A jet out of (x, y) toward deg: a muzzle flash, a vent's puff of flame, exhaust. width: how wide it opens (0.1 thin .. 0.4).
        void Jet(float x, float y, float deg, float length, float width, Color c, float life = 10, float wait = 0, float alpha = 1, float z = -2.8f)
        {
            if (whiteSwing) return; // (a swing: only its white arcs, EffectsView.Anime.cs)
            if (!FancyOn) { if (wait <= 0) Spike(x, y, Toward(deg), length, length * width, c, life); return; }
            var fx = Fancy(VJet, new Vector4(width, 0, 0, 0), c, life + wait, (f, t) =>
            {
                float u = Mathf.Clamp01((f.age - wait) / life), len = length * (0.45f + 0.55f * Out(Mathf.Min(1, u * 2.5f)));
                f.go.transform.localPosition = new Vector3(x, y, z);
                f.go.transform.localRotation = Quaternion.Euler(0, 0, deg);
                f.go.transform.localScale = new Vector3(len, length * (1 - 0.3f * u), 1);
                f.mat.SetColor("_Color", new Color(c.r, c.g, c.b, f.age < wait ? 0 : alpha * (1 - u * u * 0.6f)));
            }, 0.5f);
            fx.wait = wait;
        }

        // An impact's ball: bursts out to r, then is eaten from the middle.
        void Blast(float x, float y, float r, Color c, float life = 16, float wait = 0, float z = BehindZ - 0.5f)
        {
            if (whiteSwing) return; // (a swing: only its white arcs, EffectsView.Anime.cs)
            if (!FancyOn) { Flash(x, y, c, r, life); return; }
            float rot = Random.Range(0f, 360f);
            var fx = Fancy(VBlast, Vector4.zero, c, life + wait, (f, t) =>
            {
                float u = Mathf.Clamp01((f.age - wait) / life);
                f.go.transform.localPosition = new Vector3(x, y, z);
                f.go.transform.localRotation = Quaternion.Euler(0, 0, rot);
                f.go.transform.localScale = Vector3.one * r * (0.4f + 0.7f * Out(Mathf.Min(1, u * 1.6f)));
                f.mat.SetColor("_Color", new Color(c.r, c.g, c.b, f.age < wait ? 0 : 1));
            }, 0.7f);
            fx.wait = wait;
        }

        // A column of energy standing at (x, y), leaning `lean` degrees off straight up.
        void Column(float x, float y, float height, float width, Color c, float life = 18, float lean = 0, float wait = 0, float z = -2.7f)
        {
            if (!FancyOn) { Spike(x, y, Toward(90 + lean), height, width, c, life); return; }
            var fx = Fancy(VColumn, Vector4.zero, c, life + wait, (f, t) =>
            {
                float u = Mathf.Clamp01((f.age - wait) / life), up = Out(Mathf.Min(1, u * 3.2f));
                f.go.transform.localPosition = new Vector3(x, y, z);
                f.go.transform.localRotation = Quaternion.Euler(0, 0, lean);
                f.go.transform.localScale = new Vector3(width * (1.15f - 0.35f * u), height * (0.2f + 0.8f * up), 1);
                f.mat.SetColor("_Color", new Color(c.r, c.g, c.b, f.age < wait ? 0 : 1));
            }, 0.55f);
            fx.wait = wait;
        }

        // Lightning from (x, y) toward deg.
        void Crackle(float x, float y, float deg, float length, Color c, float life = 8, float thick = 0.05f, float wait = 0, float z = -2.9f)
        {
            if (whiteSwing) return; // (a swing: only its white arcs, EffectsView.Anime.cs)
            if (!FancyOn) { Zap(x, y, deg, length, c, life); return; }
            var fx = Fancy(VBolt, new Vector4(0, thick, 0, 0), c, life + wait, (f, t) =>
            {
                float u = Mathf.Clamp01((f.age - wait) / life);
                f.go.transform.localPosition = new Vector3(x, y, z);
                f.go.transform.localRotation = Quaternion.Euler(0, 0, deg);
                f.go.transform.localScale = new Vector3(length * Mathf.Min(1, 0.4f + u * 4), length * 0.55f, 1);
                f.mat.SetColor("_Color", new Color(c.r, c.g, c.b, f.age < wait ? 0 : 1 - u * u));
            }, 0.25f);
            fx.wait = wait;
        }

        // Sparks thrown toward deg within +/- spread degrees: fast at first, slowing, then falling; long while they're quick.
        void Spray(float x, float y, float deg, float spread, int count, float speed, Color c, float life = 18, float size = 1, float gravity = 0.05f)
        {
            if (whiteSwing) return; // (a swing: only its white arcs, EffectsView.Anime.cs)
            for (int i = 0; i < count; i++)
            {
                float a = (deg + Random.Range(-spread, spread)) * Mathf.Deg2Rad, v = speed * Random.Range(0.45f, 1.2f), lf = life * Random.Range(0.6f, 1.15f), w = size * Random.Range(0.6f, 1.15f);
                var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v;
                SparkFx(x, y, vel, w, c, lf, gravity);
            }
        }

        void SparkFx(float x, float y, Vector2 vel, float size, Color c, float life, float gravity)
        {
            const float drag = 0.88f;
            var p0 = new Vector3(x, y, -3 - Random.value * 0.3f);
            MeshFx(StreakMesh(), c, true, life, (fx, t) =>
            {
                float f = t * life, k = Mathf.Pow(drag, f), gone = (1 - k) / (1 - drag);
                var now = new Vector2(vel.x * k, vel.y * k - gravity * f);
                float len = size * (0.9f + 1.5f * now.magnitude);
                float ang = Mathf.Atan2(now.y, now.x) * Mathf.Rad2Deg;
                fx.go.transform.localPosition = p0 + new Vector3(vel.x * gone, vel.y * gone - 0.5f * gravity * f * f, 0);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang + 180); // (its thick end leads)
                fx.go.transform.localScale = new Vector3(len, size * 0.62f * (1 - t * t * 0.8f), 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t * t));
            });
        }

        // A piece held in place while something asks for it each tick (a shot's fire): gone the tick nothing does (the loops of
        // EffectsView.Moves.cs).
        void KeepFancy(string key, int kind, Vector4 shape, Color c, Vector3 at, float deg, Vector2 scale, float cover = 0.5f)
        {
            if (!FancyOn) return;
            loopsWanted.Add(key);
            if (!moveLoops.TryGetValue(key, out var l) || l.fx == null || l.fx.go == null)
            {
                l = (Fancy(kind, shape, c, 1e7f, (f, t) => { }, cover), Vector2.zero);
                moveLoops[key] = l;
            }
            l.fx.mat.SetColor("_Color", c);
            l.fx.go.transform.localPosition = at;
            l.fx.go.transform.localRotation = Quaternion.Euler(0, 0, deg);
            l.fx.go.transform.localScale = new Vector3(scale.x, scale.y, 1);
        }

        // Koko's shots: balls of fire trailing flame, and his beams (one, or two side by side). true: drawn here.
        readonly Dictionary<string, Vector2> beamFrom = new Dictionary<string, Vector2>(); // where each of his beams left the barrels
        bool KokoShot(string key, string id, float x, float y, Vector2 v, float big)
        {
            if (!FancyOn || id == null) return false;
            float deg = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            var d = Toward(deg);
            var side = new Vector3(-d.y, d.x, 0);
            var at = new Vector3(x, y, -3.4f);
            if (id == "twinBeam" || id == "blazeBeam" || id == "megaBeam")
            {
                bool mega = id == "megaBeam";
                float len = (mega ? 90 : 40) * big, th = (mega ? 9f : id == "blazeBeam" ? 2.3f : 1.9f) * big, gap = mega ? 0 : id == "blazeBeam" ? 1.2f : 1.7f * big;
                if (!beamFrom.TryGetValue(key, out var from)) { if (beamFrom.Count > 40) beamFrom.Clear(); beamFrom[key] = from = new Vector2(x, y); }
                if (!mega) len = Mathf.Min(len, 7 + (new Vector2(x, y) - from).magnitude / 0.82f); // (it grows out of the barrels, never back through him)
                for (int i = 0; i < (mega ? 1 : 2); i++)
                {
                    var o = at + side * (gap * (i * 2 - 1)) - d * len * 0.32f;
                    KeepFancy(key + "b" + i, VBar, Vector4.zero, mega ? DkYellow : DkOrange, o, deg, new Vector2(len, th));
                    KeepFancy(key + "j" + i, VJet, new Vector4(0.12f, 0, 0, 0), DkRed, o + d * len * 0.5f + new Vector3(0, 0, 0.1f), deg + 180, new Vector2(len, th * 4.2f), 0.4f);
                }
                KeepFancy(key + "h", VBlast, Vector4.zero, DkOrange, at + d * len * 0.18f, clock * 9, Vector2.one * th * (mega ? 0.95f : 1.5f), 0.5f);
                return true;
            }
            if (id == "bolt" || id == "heavyBolt" || LightRound(id) || id.StartsWith("boltUp") || id.StartsWith("cone") || id.StartsWith("ult") || id == "bullet" || id == "bulletDown")
            {
                float s = (big > 1 ? 1.5f : 1) * (id.StartsWith("ult") ? 1.25f : id == "heavyBolt" ? 1.65f : LightRound(id) ? 0.72f : 0.92f);
                if (id == "heavyBolt") KeepFancy(key + "g", VBlast, Vector4.zero, DkRed, at + new Vector3(0, 0, 0.2f), clock * 7, Vector2.one * 5.5f, 0.45f);
                KeepFancy(key + "t", VJet, new Vector4(0.2f, 0, 0, 0), DkOrange, at + d * 1.2f * s + new Vector3(0, 0, 0.1f), deg + 180, new Vector2(10.5f, 7) * s);
                KeepFancy(key + "h", VBall, Vector4.zero, DkYellow, at + d * 0.6f * s, deg, new Vector2(3.6f, 2.7f) * s, 0.4f);
                return true;
            }
            return false;
        }

        // The quick, light rounds of his Hand Stance.
        static bool LightRound(string id) => id == "quickBolt" || id.StartsWith("jabBolt") || id.StartsWith("fanBolt") || id.StartsWith("flare");

        // Whose blows land in their own colour, and which: Darwin and Echo purple, Koko yellow-orange.
        static bool OwnColour(string charId, out Color main, out Color light, out Color deep)
        {
            switch (charId)
            {
                case D: main = DkPurple; light = DkLilac; deep = new Color(0.2f, 0.03f, 0.42f); return true;
                case "echo": main = EchoViolet; light = EchoPale; deep = new Color(0.16f, 0.02f, 0.36f); return true;
                case "briggs": main = new Color(1f, 0.62f, 0.2f); light = new Color(1f, 0.93f, 0.76f); deep = new Color(0.3f, 0.13f, 0.04f); return true;
                case "finn": main = Sea; light = SeaPale; deep = new Color(0.02f, 0.10f, 0.42f); return true;
                case "kroakus": main = new Color(0.16f, 0.78f, 0.42f); light = JadePale; deep = new Color(0.02f, 0.2f, 0.12f); return true;
                case "kurenai": main = KrRed; light = KrPale; deep = KrDeep; return true;
                case "morana": main = MorGold; light = MorCore; deep = MorDeep; return true;
                case "jackpot": main = JkGold; light = JkPale; deep = new Color(0.03f, 0.26f, 0.13f); return true;
                case "cairn": main = CrnTeal; light = CrnPale; deep = new Color(0.02f, 0.16f, 0.34f); return true;
                case "maverick": main = MavWind; light = Color.white; deep = new Color(0.30f, 0.34f, 0.44f); return true;
                case "scourge": main = DeepYellow; light = HotYellow; deep = new Color(0.36f, 0.14f, 0.01f); return true;
                case K: main = DkOrange; light = DkYellow; deep = new Color(0.42f, 0.07f, 0.01f); return true;
            }
            main = light = deep = Color.white;
            return false;
        }
    }
}
