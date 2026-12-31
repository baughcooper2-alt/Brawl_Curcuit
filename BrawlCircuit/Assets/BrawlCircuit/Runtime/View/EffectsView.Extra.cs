// More presentation-only effects (EffectsView's other half):
//   * hit impacts in the Smash Ultimate manner, for every fighter: sharp star bursts (small, white-yellow and quick for
//     light hits; bigger, hotter orange-yellow for heavy ones), smash attacks blowing up into an oversized burst with
//     streaks flying out; a blow on a shield swirling where it struck and a broken shield's burst; launches leaving stretched motion
//     streaks; the finishing blow's burst over the whole screen (FinishBurst.shader; GameLoop freezes and zooms for it) and
//     the speed lines as they launch
//   * the Knight's (Hollow Knight) look: white Nail crescents and black ink spattering off his swings, void smoke (his
//     Shade Cloak, his dive, his throws), the Abyss Shriek's wraiths, Monarch Wings, the Descending Dark's burst, SOUL
//     gathering for Focus, the tendrils of his grab, and his KO dissolving into the void with his mask's silhouette.
// Everything here only reads sim events / state: it never touches the simulation.
using System;
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        SimWorld fxWorld; // the match the events came from (effects that follow a fighter read its position)
        static readonly Color VoidBlack = new Color(0.035f, 0.035f, 0.05f);
        static readonly Color SoulWhite = new Color(0.93f, 0.96f, 1f);
        static readonly Color DreamGold = new Color(1f, 0.86f, 0.48f);
        static Shader trailShader;

        // A mesh effect in the world (in front of the fighters), alpha or additive. Ones with a shared mesh come from a pool by
        // mesh, and go back to it when they're done (a hit mark is dozens of them). ice: drawn as ice (the Ice shader; the
        // crystal meshes always are).
        readonly Dictionary<Mesh, Stack<(GameObject go, Material mat)>> meshPool = new Dictionary<Mesh, Stack<(GameObject, Material)>>();

        Fx MeshFx(Mesh mesh, Color c, bool additive, float life, Action<Fx, float> update, bool owned = false, bool vertexColors = false, bool ice = false)
        {
            if (additive && !owned && !ice && FancyOn && FancyKind(mesh, out var shape) is int kind && kind > 0) return Fancy(kind, shape, c, life, update);
            if (!owned && meshPool.TryGetValue(mesh, out var free))
                while (free.Count > 0)
                {
                    var (pg, pm) = free.Pop();
                    if (pg == null || pm == null) continue; // (destroyed meanwhile)
                    if (ice) pm.SetColor("_Color", c);
                    else if (vertexColors)
                    {
                        pm.SetColor("_Color", c);
                        pm.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    }
                    else Mats.SetUnlit(pm, c, additive);
                    if (!ice) Undress(pm);
                    var tr = pg.transform;
                    tr.localPosition = Vector3.zero;
                    tr.localRotation = Quaternion.identity;
                    tr.localScale = Vector3.one;
                    pg.SetActive(true);
                    var re = new Fx { go = pg, mat = pm, life = life * LifeK, update = update, pooledMesh = mesh };
                    if (!ice) Dress(re, IsGlow(mesh));
                    live.Add(re);
                    return re;
                }
            Material mat;
            if (ice) mat = Mats.Ice(c);
            else if (vertexColors)
            {
                if (trailShader == null) trailShader = Shader.Find("BrawlCircuit/Trail") ?? Shader.Find("Sprites/Default");
                mat = new Material(trailShader);
                mat.SetColor("_Color", c);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            else mat = Mats.Unlit(c, additive);
            var go = new GameObject("fx");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            // (a shared mesh is always drawn the same way, plain, vertex-coloured or ice, so its pool holds one kind of material)
            var fx = new Fx { go = go, mat = mat, life = life * LifeK, update = update, ownedMesh = owned ? mesh : null, pooledMesh = owned ? null : mesh };
            if (!ice) Dress(fx, IsGlow(mesh));
            live.Add(fx);
            return fx;
        }

        static bool IsGlow(Mesh m) => m == GlowDiscMesh() || m == GlowRayMesh();

        Fighter FxFighter(int port) => fxWorld != null && port >= 0 && port < fxWorld.fighters.Count ? fxWorld.fighters[port] : null;

        static bool VoidBody(Fighter f)
        {
            if (f == null) return false;
            var def = GameData.Character(f);
            return def != null && ModelLibrary.Profiles.TryGetValue(def.modelProfile ?? "", out var p) && p.voidForm;
        }

        // --- Smash-style impacts (every fighter) ------------------------------------------------------------------
        // A sharp star: pops out to full size at once, spins a little, fades.
        public void StarBurst(float x, float y, Color c, float size, float life, float z = -3.2f)
        {
            if (whiteSwing) return; // (a swing: only its white arcs, EffectsView.Anime.cs)
            float rot = UnityEngine.Random.Range(0f, 45f), spin = UnityEngine.Random.Range(-40f, 40f);
            MeshFx(StarMesh(), c, true, life, (fx, t) =>
            {
                float pop = t < 0.18f ? 0.35f + 0.65f * t / 0.18f : 1 + (t - 0.18f) * 0.3f;
                fx.go.transform.localPosition = new Vector3(x, y, z);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, rot + spin * t);
                fx.go.transform.localScale = new Vector3(size * pop, size * pop, 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, (1 - t) * (1 - t)));
            });
        }

        // The contact flash: a white-hot disc at full brightness on the hit frame, swelling a touch, gone in `frames` (2-3).
        void ContactFlash(float x, float y, float size, float frames)
        {
            MeshFx(DiscMesh(), Color.white, true, frames, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(x, y, -3.4f);
                fx.go.transform.localScale = Vector3.one * size * (1 + 0.25f * t);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, t < 0.34f ? 1 : 1.5f * (1 - t)));
            });
        }

        // A sharp spike shooting out from (x, y) along dir: full length in a frame and a half, then thinning and fading.
        void Spike(float x, float y, Vector2 dir, float length, float width, Color c, float life)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            MeshFx(StreakMesh(), c, true, life, (fx, t) =>
            {
                float f = t * life, grow = Mathf.Min(1, f / 1.5f);
                fx.go.transform.localPosition = new Vector3(x, y, -3.25f);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                fx.go.transform.localScale = new Vector3(Mathf.Max(0.01f, length * (0.4f + 0.6f * grow)), Mathf.Max(0.02f, width * (1 - t * 0.8f)), 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, (1 - t) * (1 - t)));
            });
        }

        static readonly Color RayBrightYellow = new Color(1f, 0.96f, 0.55f), RayOrange = new Color(1f, 0.58f, 0.18f);

        // Which palette a hit mark takes (SmashPalette): a KO's, an explosion's, a smash attack's, a preset's own, else the
        // style's.
        enum MarkLook { Plain, Smash, Blast, Kill, Tinted }

        // One ray of a hit mark: from r0 out from (x, y) along d, len long, width wide at its base. Full length within a
        // frame, held `hold` frames with a flicker, then shooting outward (its base racing after its tip) as it thins and
        // fades over `fade` frames. A bright (additive) one shines: a soft glow of its own colour round it, over three times
        // as wide (glow false: none, for a core over a ray that already has one).
        // glowColor: the halo's colour (else the ray's own; a solid ray only glows when it's given one).
        void Ray(float x, float y, Vector2 d, float r0, float len, float width, Color c, float hold, float fade, bool additive, float z, float alpha = 1,
                 bool glow = true, Color? glowColor = null)
        {
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, life = hold + fade;
            var dir = new Vector3(d.x, d.y, 0);
            void Pose(Fx fx, float t, float lenK, float widK, float zz, Color col, float a)
            {
                float f = t * life, grow = Mathf.Min(1, 0.4f + f / 1.2f);
                float gone = f <= hold ? 0 : (f - hold) / fade;
                fx.go.transform.localPosition = new Vector3(x, y, zz) + dir * (r0 + len * 0.6f * gone);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                float flicker = f <= hold ? 0.9f + 0.1f * Mathf.Sin(f * 2.6f) : 1;
                fx.go.transform.localScale = new Vector3(Mathf.Max(0.01f, len * lenK * grow * (1 - 0.55f * gone)), Mathf.Max(0.02f, width * widK * flicker * (1 - 0.75f * gone)), 1);
                fx.mat.SetColor("_Color", new Color(col.r, col.g, col.b, a * (f <= hold ? 0.85f + 0.15f * flicker : 1 - gone)));
            }
            const float haloK = 1;
            if (glow && (additive || glowColor != null) && haloK > 0)
            {
                var halo = glowColor ?? c;
                MeshFx(GlowRayMesh(), halo, true, life, (fx, t) => Pose(fx, t, 1.15f, 3.4f * haloK, z + 0.12f, halo, 0.65f * alpha), vertexColors: true);
            }
            MeshFx(StreakMesh(), c, additive, life, (fx, t) => Pose(fx, t, 1, 1, z, c, alpha));
        }

        // A splash: fat sparks thrown up in arcs off a strong hit (leaning the way it sends them), falling back as they fade.
        // amount: how many (an effect preset's splash, or a water style's element).
        void SplashSparks(float x, float y, Vector2 dir, float k, float u, Color a, Color b, float amount = 1)
        {
            int n = SparkCount(Mathf.Max(1, Mathf.RoundToInt((6 + (int)(6 * k)) * amount)));
            float g = 0.16f * u + SparkGravity;
            for (int i = 0; i < n; i++)
            {
                float ang = (90 + UnityEngine.Random.Range(-55f, 55f) - 25 * dir.x) * Mathf.Deg2Rad;
                float v = (2.2f + 2f * k) * u * UnityEngine.Random.Range(0.7f, 1.2f) * SparkSpeed;
                var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * v;
                var c = i % 3 == 0 ? Color.white : i % 3 == 1 ? a : b;
                float life = UnityEngine.Random.Range(14f, 20f) * SparkLife, sz = (1f + k) * u * UnityEngine.Random.Range(0.8f, 1.2f) * SparkSize;
                var p0 = new Vector3(x, y, -3.2f);
                Spawn(PrimitiveType.Cube, c, true, life, (fx, t) =>
                {
                    float f = t * life;
                    fx.go.transform.localPosition = p0 + new Vector3(vel.x * f, vel.y * f - 0.5f * g * f * f, 0);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y - g * f, vel.x) * Mathf.Rad2Deg);
                    fx.go.transform.localScale = new Vector3(sz * 1.6f, sz * 0.45f, sz * 0.45f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t));
                });
            }
        }

        // A quick four-pointed sparkle: two long thin rays crossed, a white heart, over a deeper-coloured rim (alpha) so it
        // reads on a bright stage too; pops out and is gone in `life` frames. size: a ray's reach from the middle.
        void Twinkle(float x, float y, float size, Color c, float life, float angle = 0, float z = -3.4f)
        {
            var deep = new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.6f);
            void Part(Color col, bool add, float sx, float sy, float rot, float zz, float a) =>
                MeshFx(StarMesh(), col, add, life, (fx, t) =>
                {
                    float pop = t < 0.15f ? 0.45f + 0.55f * t / 0.15f : 1 - (t - 0.15f) / 0.85f * 0.75f;
                    fx.go.transform.localPosition = new Vector3(x, y, zz);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, rot + 25 * t);
                    fx.go.transform.localScale = new Vector3(size * sx * pop, size * sy * pop * (1 - 0.6f * t), 1);
                    fx.mat.SetColor("_Color", new Color(col.r, col.g, col.b, a * (1 - t * t)));
                });
            Part(deep, false, 1.12f, 0.5f, angle, z + 0.1f, 0.8f);
            Part(deep, false, 1.12f, 0.5f, angle + 90, z + 0.1f, 0.8f);
            Part(c, true, 1, 0.3f, angle, z, 1);
            Part(c, true, 1, 0.3f, angle + 90, z, 1);
            Part(Color.white, true, 0.35f, 0.35f, angle + 45, z - 0.05f, 1);
        }

        // Sparks that burst out fast and stop dead (they lose a fifth of their speed a frame), shrinking as they go: a
        // crisp pop, not drifting glitter. bias: how many fly along dir (0: all round).
        void BurstSparks(float x, float y, Color c, int count, float speed, Vector2 dir, float bias, float life, float size)
        {
            float a0 = Mathf.Atan2(dir.y, dir.x), grav = SparkGravity;
            const float drag = 0.8f;
            count = SparkCount(count);
            speed *= SparkSpeed;
            life *= SparkLife;
            size *= SparkSize;
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.value < bias ? a0 + UnityEngine.Random.Range(-0.5f, 0.5f) : UnityEngine.Random.value * Mathf.PI * 2;
                float v = speed * (0.55f + UnityEngine.Random.value * 0.7f);
                var vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * v;
                var p0 = new Vector3(x, y, -3);
                float lf = life * UnityEngine.Random.Range(0.75f, 1.15f), sz = size * UnityEngine.Random.Range(0.7f, 1.2f);
                Spawn(PrimitiveType.Cube, c, true, lf, (fx, t) =>
                {
                    float f = t * lf, gone = (1 - Mathf.Pow(drag, f)) / (1 - drag); // distance flown so far, in frames of its first speed
                    fx.go.transform.localPosition = p0 + vel * gone + Vector3.down * (0.5f * grav * f * f);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
                    float streak = Mathf.Pow(drag, f); // long while it's fast, a dot as it stops
                    fx.go.transform.localScale = new Vector3(sz * (0.6f + 2.6f * streak * v / 3f), 0.38f * sz * (1 - t * 0.5f), 0.38f * sz);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t));
                });
            }
        }

        // One of the current effect preset's settings (no preset: `none`, as drawn).
        float Knob(Func<AttackEffectProfile, float> get, float none = 1) => look != null ? get(look) : none;

        // The sparks under an effect preset (AttackEffectProfile's particle settings; no preset: as they are).
        int SparkCount(int n) => look == null ? n : Mathf.Max(0, Mathf.RoundToInt(n * look.count));
        float SparkSpeed => look != null ? look.speed : 1;
        float SparkLife => look != null ? look.lifetime : 1;
        float SparkSize => look != null ? look.size : 1;
        float SparkGravity => look != null ? look.gravity : 0;

        // An exceptional hit (a critical / KO hit, or one at near full strength) gets a variant on top: electric for an
        // energy attack (electric, energy, magic, ice, water, pink: jagged bolts crackling out, mostly along the launch, a
        // pale flash), explosive for everything else (a hot orange pop, fiery spikes, an ink shock ring, a few chunks).
        // amount: how much of it (an effect preset's exceptional: more bolts / spikes, and below 1 smaller).
        void ExceptionalHit(float x, float y, Vector2 dir, float k, string style, Color c1, Color c2, float u, float amount = 1)
        {
            float a0 = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            u *= Mathf.Min(1, amount);
            int Many(int n) => Mathf.Max(1, Mathf.RoundToInt(n * amount));
            bool electric = style == "electric" || style == "energy" || style == "magic" || style == "ice" || style == "water" || style == "pink";
            if (electric)
            {
                var bolt = style == "electric" ? new Color(1f, 0.97f, 0.6f) : Color.Lerp(c2, Color.white, 0.35f);
                Flash(x, y, Color.Lerp(bolt, Color.white, 0.5f), 10 + 10 * k, 5, 0.85f);
                int bolts = Many(6);
                for (int i = 0; i < bolts; i++)
                {
                    bool along = i % 6 < 3;
                    float ang = a0 + (along ? UnityEngine.Random.Range(-30f, 30f) : UnityEngine.Random.Range(60f, 300f));
                    Zap(x, y, ang, (along ? 34 : 20) * (0.7f + 0.6f * k) * u * 1.4f, i % 2 == 0 ? Color.white : bolt, 7);
                }
                BurstSparks(x, y, bolt, Many(14), 4.8f * u, dir, 0.4f, 7, 1.3f * u);
            }
            else
            {
                var hot = new Color(1f, 0.95f, 0.7f);
                Flash(x, y, hot, 12 + 10 * k, 5, 1f);
                Flash(x, y, FireOrange, 16 + 12 * k, 7, 0.6f);
                int spikes = Many(7);
                for (int i = 0; i < spikes; i++)
                {
                    float a = (a0 + i * 360f / spikes + UnityEngine.Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Spike(x, y, d, (18 + 16 * k) * (0.6f + 0.6f * Mathf.Max(0, Vector2.Dot(d, dir))) * u * 1.4f, 3.6f * u, i % 2 == 0 ? hot : FireOrange, 7);
                }
                ShockRing(x, y, 30 + 20 * k, 10, BlastInk, false, false);
                BurstSparks(x, y, FireOrange, Many(16), 4.6f * u, dir, 0.35f, 9, 1.5f * u);
                Debris(x, y, Many(4), 1.2f * u, 1.2f * u);
            }
        }

        // Electricity (the "electric" style): jagged bolts crackling out of the point of contact, white cores in a blue-white
        // glow, the long ones the way the hit sends them, a pale flash and sparks; then, through the hitstop, arcs jumping
        // across the one hit's body every 2 frames (BodyArc: where they are at the time), each with a spark and a faint
        // flicker over them. reach: the longest bolt's length. multi: a rapid run's (one bolt, one arc).
        // el / es: how much of it and how big (an effect preset's element / elementSize): more bolts and arcs and sparks,
        // longer and thicker bolts.
        void ElectricMark(float x, float y, int port, Vector2 dir, float k, float u, float reach, Color c1, Color c2, bool multi, float hold,
                          float el = 1, float es = 1)
        {
            float a0 = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float under = Mathf.Min(1, el);
            reach *= es * under;
            u *= Mathf.Sqrt(es) * under;
            int bolts = Mathf.Max(1, Mathf.RoundToInt((multi ? 1 : 3 + (int)(3 * k)) * el));
            Flash(x, y, Color.Lerp(c2, Color.white, 0.5f), (3 + 4 * k) * u, 4, 0.4f);
            for (int i = 0; i < bolts; i++)
            {
                bool along = i % 2 == 0;
                float ang = a0 + (along ? UnityEngine.Random.Range(-35f, 35f) : UnityEngine.Random.Range(70f, 290f));
                float len = reach * (along ? 0.9f : 0.55f) * UnityEngine.Random.Range(0.8f, 1.2f) * (0.7f + 0.5f * k), life = 6 + 2 * k;
                var kinks = new float[7];
                for (int q = 1; q < kinks.Length; q++) kinks[q] = UnityEngine.Random.Range(-0.14f, 0.14f) * len;
                Zap(x, y, ang, len, c2, life, kinks, 1.6f * u, true, -3.31f);
                Zap(x, y, ang, len, Color.white, life, kinks, 0.55f * u, true, -3.36f);
            }
            BurstSparks(x, y, c1, Mathf.Max(1, Mathf.RoundToInt((8 + (int)(8 * k)) * el)), (3.8f + 2f * k) * u, dir, 0.25f, 6, 1f * u);
            var v = FxFighter(port);
            if (v == null) return;
            float body = (float)GameData.Character(v).height;
            int arcs = Mathf.Max(1, Mathf.RoundToInt((multi ? 1 : Mathf.Clamp(Mathf.RoundToInt(hold / 2), 2, 7)) * el));
            for (int i = 0; i < arcs; i++) Later(i * 2, () => BodyArc(port, body, c1, c2, u));
        }

        void BodyArc(int port, float body, Color c1, Color c2, float u)
        {
            var v = FxFighter(port);
            if (v == null) return;
            Vector2 OnBody() => new Vector2((float)v.x + UnityEngine.Random.Range(-0.28f, 0.28f) * body, (float)v.y + UnityEngine.Random.Range(0.1f, 0.9f) * body);
            Vector2 a = OnBody(), b = OnBody(), d = b - a;
            if (d.magnitude < body * 0.2f) b = a + (d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.up) * body * 0.3f;
            d = b - a;
            float len = d.magnitude, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var kinks = new float[7]; // (both ends on the body: the first and last stay put)
            for (int q = 1; q < kinks.Length - 1; q++) kinks[q] = UnityEngine.Random.Range(-0.2f, 0.2f) * len;
            Zap(a.x, a.y, ang, len, c2, 4, kinks, 1.1f * u, true, -3.31f);
            Zap(a.x, a.y, ang, len, Color.white, 4, kinks, 0.4f * u, true, -3.36f);
            BurstSparks(b.x, b.y, c1, 3, 1.6f * u, d.normalized, 0, 7, 0.7f * u);
            Flash((float)v.x, (float)v.y + body * 0.5f, Color.Lerp(c2, Color.white, 0.3f), body * 0.2f, 3, 0.2f);
        }

        // One jagged bolt crackling out from (x, y) at `angle` (degrees), `length` long: there at once, flickering, gone.
        // kinks / half: its sideways kinks and half-thickness (bolts layered on each other share kinks); additive false: a
        // solid dark bolt (a KO's black and dark red); z: its depth.
        void Zap(float x, float y, float angle, float length, Color c, float life, float[] kinks = null, float half = 0.9f, bool additive = true, float z = -3.3f)
        {
            if (kinks == null)
            {
                kinks = new float[7];
                for (int i = 1; i < kinks.Length; i++) kinks[i] = UnityEngine.Random.Range(-0.12f, 0.12f) * length;
            }
            var mesh = BoltMesh(kinks, half, length);
            MeshFx(mesh, c, additive, life, (fx, t) =>
            {
                float f = t * life;
                fx.go.transform.localPosition = new Vector3(x, y, z);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, angle);
                fx.go.transform.localScale = new Vector3(Mathf.Min(1, f / 1.2f + 0.05f), 1 - t * 0.6f, 1);
                float flick = Mathf.Repeat(f, 2) < 0.6f && t > 0.25f ? 0.35f : 1; // it crackles
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, flick * (1 - t)));
            }, owned: true);
        }

        // A point dz nearer the camera along its line of sight (the same spot on the screen), and how much smaller a thing
        // there is drawn to look the size it would where p is. (The shield bubble is drawn out in front of the body, so what
        // goes on it goes there too: FighterView.UpdateShield.)
        (Vector3 pos, float k) Nearer(Vector3 p, float dz)
        {
            var cam = Camera.main;
            if (cam == null) return (p + new Vector3(0, 0, -dz), 1);
            var camLocal = root.InverseTransformPoint(cam.transform.position);
            var to = camLocal - p;
            float dist = to.magnitude;
            if (dist <= dz * 2) return (p + new Vector3(0, 0, -dz), 1);
            return (p + to * (dz / dist), 1 - dz / dist);
        }

        static Shader swirlShader, burstShader;

        // A blow on a shield (or caught by a parry or a counter): in place of the attacker's hit mark, a swirling white
        // circle where it struck (ShieldSwirl.shader), turning while the blow's freeze lasts and unwinding into rings as it
        // fades; smoke shoved out from their feet, away from the blow (the shield pushes them back along the floor). The
        // bubble itself fills with static, shrinks and leaves a ring where its edge was (FighterView.UpdateShield).
        void ShieldImpact(float x, float y, SimEvent e)
        {
            float k = Mathf.Clamp01((float)e.dmg / 16f);
            var f = FxFighter(e.port);
            var def = f != null ? GameData.Character(f) : null;
            if (swirlShader == null) swirlShader = Shader.Find("BrawlCircuit/ShieldSwirl");
            float shieldR = def != null ? (float)def.shieldR : 12;
            // as big as a third of the bubble it's on (shrunk as the shield wears down); on a parry or a counter, as if it were whole
            float hp = f != null && e.type == "shieldHit" ? (float)(f.shieldHP / Mech.SHIELD_MAX) : 1;
            float size = shieldR * (0.35f + 0.65f * Mathf.Clamp01(hp)) * (0.5f + 0.1f * k);
            float life = Mathf.Max(8, (e.hitlag > 0 ? e.hitlag : 8) + 5);
            // a blow on the shield itself: the art pack's flash with hexagon cells lighting up round it, in the shield's
            // colour (a parry's or a counter's keeps the swirl)
            if (e.type == "shieldHit" && HasSheet("shield-hit"))
            {
                var (hp0, nk0) = Nearer(new Vector3(x, y, 0), shieldR + 0.5f);
                Sheet("shield-hit", hp0.x, hp0.y, size * 3.2f * nk0, PlayerTint(e.port, 0.35f), true, 0, false, 1.2f, hp0.z);
            }
            else if (swirlShader != null)
            {
                var mat = new Material(swirlShader);
                mat.SetColor("_Color", f != null && VoidBody(f) ? SoulWhite : new Color(0.66f, 0.9f, 1f));
                var go = Mats.Primitive(PrimitiveType.Quad, root, mat);
                var (pos, nk) = Nearer(new Vector3(x, y, 0), shieldR + 0.5f);
                float spin0 = UnityEngine.Random.value, turn = UnityEngine.Random.value < 0.5f ? -1 : 1;
                live.Add(new Fx
                {
                    go = go, mat = mat, life = life,
                    update = (fx, t) =>
                    {
                        var cam = Camera.main;
                        if (cam != null) fx.go.transform.rotation = cam.transform.rotation;
                        fx.go.transform.localPosition = pos;
                        fx.go.transform.localScale = Vector3.one * size * 2 * nk * (0.85f + 0.25f * Mathf.Min(1, t * 5));
                        fx.mat.SetFloat("_T", t);
                        fx.mat.SetFloat("_Spin", spin0 + turn * fx.age * 0.055f);
                    },
                });
            }
            else Flash(x, y, Color.white, 3 + 5 * k, 8);
            var a = FxFighter(e.attacker);
            if (f != null && f.grounded)
            {
                float msize = MoveSize(e.port);
                float away = a != null && a.x != f.x ? Mathf.Sign((float)(f.x - a.x)) : -f.facing;
                SharpPuffs((float)f.x + away * msize * 0.3f, (float)f.y, away, SizedCount(1 + (int)(3 * k), msize), msize * MoveDust * (0.7f + 0.4f * k), (0.8f + 1.2f * k) * msize);
            }
        }

        // The shield breaking (ShieldBurst.shader): one sharp burst out of the bubble's centre, 13.5 frames: a white explosion
        // with cyan-blue edges, swelling into a mint-green star in a cyan glow, purple lightning pulsing round it, rays of
        // light at half opacity shooting every way and a white shockwave ring with lime-green edges, all thinning and fading
        // away. (Their dizzy stars burst up out of their head: FighterView.)
        void ShieldShatter(float x, float y, int port)
        {
            var f = FxFighter(port);
            var def = f != null ? GameData.Character(f) : null;
            float cy = y + (def != null ? (float)def.shieldY : 8), r = def != null ? (float)def.shieldR : 20;
            float h = def != null ? (float)def.height : 30;
            if (burstShader == null) burstShader = Shader.Find("BrawlCircuit/ShieldBurst");
            if (burstShader != null)
            {
                var mat = new Material(burstShader);
                mat.SetFloat("_Seed", UnityEngine.Random.value * 50);
                const float quad = 1.5f;
                mat.SetFloat("_Quad", quad);
                var go = Mats.Primitive(PrimitiveType.Quad, root, mat);
                var (pos, nk) = Nearer(new Vector3(x, cy, 0), r);
                float reach = Mathf.Max(h * 0.9f, r * 1.5f); // (the ring's full reach)
                live.Add(new Fx
                {
                    go = go, mat = mat, life = 13.5f,
                    update = (fx, t) =>
                    {
                        var cam = Camera.main;
                        if (cam != null) fx.go.transform.rotation = cam.transform.rotation;
                        fx.go.transform.localPosition = pos;
                        fx.go.transform.localScale = Vector3.one * reach * quad * 2 * nk;
                        fx.mat.SetFloat("_T", t);
                    },
                });
            }
            else
            {
                Flash(x, cy, Color.white, r * 0.9f, 20);
                Ring(x, cy, Color.white, r * 1.6f, 22);
            }
            shakeRequest = Mathf.Max(shakeRequest, 4);
        }

        static Shader slamShader;

        // Falling flat on the floor (the sim's floorSlam: a tumble landing, a broken shield's landing, a down throw's slam), as in
        // Smash Ultimate (FloorSlam.shader, 20 frames): a sharp burst standing on the floor at their feet, flat along it:
        // a tall pink crown of spikes in a bigger yellow burst; the yellow flies off the middle and breaks up; the pink
        // squashes into a wide, low cyan blast with its points angled up and out, a smaller mint-green one under it and a
        // white sliver along the floor reaching a little further; white smoke pushed out to either side. Bigger the harder
        // they came down (e.kb), leaning the way they slid (e.dir).
        void FloorSlam(float x, float y, SimEvent e)
        {
            var f = FxFighter(e.port);
            float h = f != null ? (float)GameData.Character(f).height : 30;
            float k = Mathf.Clamp01(((float)e.kb - 0.6f) / 3f);
            float unit = Mathf.Clamp(h, 22, 60) * (0.55f + 0.3f * k); // (the burst's size: the yellow stands about 1.6 of these tall)
            if (slamShader == null) slamShader = Shader.Find("BrawlCircuit/FloorSlam");
            // the art pack's slam (a flat flash along the floor, cracks with circuit traces running out, debris), its foot on
            // the floor at theirs; without it, the burst shader
            if (HasSheet("floor-slam"))
            {
                var (sp, snk) = Nearer(new Vector3(x, y, 0), h * 0.3f);
                Sheet("floor-slam", sp.x, sp.y, unit * 3.4f * snk, Color.white, false, 0, e.dir < 0, 1, sp.z);
            }
            else if (slamShader != null)
            {
                const float qw = 2.4f, qh = 1.9f;
                var mat = new Material(slamShader);
                mat.SetFloat("_Seed", UnityEngine.Random.value * 50);
                mat.SetFloat("_Dir", e.dir);
                mat.SetFloat("_QuadW", qw);
                mat.SetFloat("_QuadH", qh);
                var go = Mats.Primitive(PrimitiveType.Quad, root, mat);
                // in front of the body lying there; its bottom edge on the floor
                var (pos, nk) = Nearer(new Vector3(x, y, 0), h * 0.3f);
                live.Add(new Fx
                {
                    go = go, mat = mat, life = 20,
                    update = (fx, t) =>
                    {
                        fx.go.transform.localRotation = Quaternion.identity;
                        fx.go.transform.localPosition = pos + new Vector3(0, qh * unit * nk * 0.5f, 0);
                        fx.go.transform.localScale = new Vector3(qw * 2 * unit * nk, qh * unit * nk, 1);
                        fx.mat.SetFloat("_T", t);
                    },
                });
            }
            else Ring(x, y + 0.5f, Color.white, 12, 14, true);
            // white smoke pushed out to either side
            float size = MoveSize(e.port);
            int n = SizedCount(3 + (int)(3 * k), size);
            SharpPuffs(x - size * 0.3f, y, -1, n, size * MoveDust * (1f + 0.4f * k), (1.4f + 1.4f * k) * size);
            SharpPuffs(x + size * 0.3f, y, 1, n, size * MoveDust * (1f + 0.4f * k), (1.4f + 1.4f * k) * size);
            shakeRequest = Mathf.Max(shakeRequest, 1.2f + 1.6f * k);
        }

        // A launch's speed lines (LaunchTrail, every frame it's flying): thin lines stretched back along the way they're
        // going, longer the faster they fly, thicker and more of them the harder the launch (heat 0..1), white turning pink
        // the harder they were hit, and now and then a sparkle left behind.
        void LaunchStreak(Fighter f, float height, float heat)
        {
            var v = new Vector2((float)(f.x - f.prevX), (float)(f.y - f.prevY));
            float sp = v.magnitude;
            if (sp < 0.8f) return;
            var d = v / sp;
            var c = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.75f), heat);
            int lines = heat > 0.5f ? 2 : 1;
            for (int i = 0; i < lines; i++)
            {
                float side = UnityEngine.Random.Range(-0.3f, 0.3f) * height;
                float x = (float)f.x - d.y * side, y = (float)f.y + height * 0.5f + d.x * side;
                Streak(x, y, -d, sp * UnityEngine.Random.Range(2.5f, 4.5f) * (0.8f + 0.5f * heat), 0.4f + 0.6f * heat, c, 8);
                if (i == 0 && UnityEngine.Random.value < 0.35f) Sparks(x, y, c, 1, 0.6f, 14);
            }
        }

        // --- The finishing blow ---------------------------------------------------------------------------------------
        // The hit that ends the match, as in Smash Ultimate's KO zoom (GameLoop stops the action, zooms in on them and hides
        // the stage; they launch `frames` after the hit):
        //   * behind the fighters the whole screen bursts out of the point of impact (FinishBurst.shader, FinishBackdrop): red
        //     rays and cream-yellow flame tongues flaring out, yellow streaks shooting out in pulses, a dark red, almost black
        //     spiky heart in a red glow (growing once the camera swings back out), red, yellow and black lightning cracking
        //     outward, thin white lines round the screen's edges pointing in;
        //   * on the impact a white flash in a pink glow, and white-hot bolts in a red glow cracking out along the hit;
        //   * as they launch it all goes at once (FinishFade frames: the heart swells over the screen, then it fades away),
        //     and faint white lines rush along beside them the way they fly until they're KO'd (SpeedLines).
        // Medium and Low performance (liteFinish): the lower fidelity burst (one ring of flames, the rays, the heart, four bolts
        // at a time; no yellow streaks or edge lines) and two bolts on the impact.
        // preview: the VFX arena's (nobody really launches: the lines come when they would have, for a moment).
        public void FinishBlast(SimWorld w, SimEvent e, float frames, bool preview = false)
        {
            fxWorld = w;
            int port = e.port;
            var at = CombatFeel.ContactPoint(w, e);
            float dir = e.kb > 0 ? (float)e.angle : 45; // (the hit's angle is already the way it sends them)
            var victim = FxFighter(port);
            float body = victim != null ? (float)GameData.Character(victim).height : 50;
            FinishBackdrop(at, frames);
            Flash(at.x, at.y, new Color(1f, 0.3f, 0.4f), body * 0.9f, 16, 0.8f);
            Flash(at.x, at.y, Color.white, body * 0.5f, 10, 1f);
            int zaps = liteFinish ? 2 : 5;
            for (int i = 0; i < zaps; i++)
            {
                float ang = dir + (i < zaps * 0.6f ? 0 : 180) + UnityEngine.Random.Range(-14f, 14f); // (most of them the way it sends them)
                float len = body * UnityEngine.Random.Range(1.1f, 2f);
                var kinks = new float[9];
                for (int k = 1; k < kinks.Length; k++) kinks[k] = UnityEngine.Random.Range(-0.07f, 0.07f) * len;
                Zap(at.x, at.y, ang, len, new Color(1f, 0.12f, 0.15f), 16, kinks, body * 0.05f, true, -4f);
                Zap(at.x, at.y, ang, len, Color.white, 14, kinks, body * 0.016f, true, -4.05f);
            }
            linesPort = -1;
            if (preview)
            {
                var d = new Vector2(Mathf.Cos(dir * Mathf.Deg2Rad), Mathf.Sin(dir * Mathf.Deg2Rad));
                Later(frames, () => SpeedLines(port, d, 50, false));
                return;
            }
            finishPort = port; // (their launch starts the lines: FinishLaunch)
            finishAt = clock + frames;
        }

        // The burst behind the fighters (FinishBurst.shader), drawn small each frame into finishTex (FinishRows rows, the
        // view's shape: every pixel of it is worked out, and drawn at the screen's own size it cost the frame rate) and shown
        // stretched over the view on a quad 120 units behind their plane, refitted to the camera every frame so it fills the
        // view all through the zoom; it bursts from `at` (following it on the screen as the camera moves). Its heart grows
        // over the last third (the camera's back out by then), and once they launch it all goes.
        // warm: a speck for a moment at the match's start, so the shader's ready (compiled, its GPU state made, the texture
        // made) before the finishing blow needs it rather than stalling that first frame.
        static Shader finishShader;
        const float FinishFade = 12;
        const int FinishRows = 760, FinishRowsLite = 540;
        RenderTexture finishTex; // (kept for the match: Clear lets it go)
        Material finishDraw;     // the burst drawn into it

        void FinishBackdrop(Vector2 at, float frames, bool warm = false)
        {
            if (cam == null) return;
            if (finishShader == null) finishShader = Shader.Find("BrawlCircuit/FinishBurst");
            if (finishShader == null) return;
            if (finishDraw == null)
            {
                finishDraw = new Material(finishShader);
                if (liteFinish) finishDraw.EnableKeyword("FINISH_LITE");
            }
            finishDraw.SetFloat("_Seed", UnityEngine.Random.Range(0f, 64f));
            finishDraw.SetFloat("_Alpha", 1);
            var mat = new Material(finishShader); // (the quad's: shows it)
            mat.EnableKeyword("FINISH_SHOW");
            var go = Mats.Primitive(PrimitiveType.Quad, root, mat);
            go.name = "Finish burst";
            float life = warm ? 2 : frames + FinishFade;
            var lanes = new FinishLane[10];
            var rng = new System.Random(UnityEngine.Random.Range(int.MinValue, int.MaxValue)); // (seeded with the rest: the arena's replays)
            for (int i = 0; i < lanes.Length; i++) lanes[i] = new FinishLane { per = Mathf.Lerp(0.2f, 0.34f, (float)rng.NextDouble()), phase = (float)rng.NextDouble() };
            var boltA = new Vector4[lanes.Length];
            var boltB = new Vector4[lanes.Length];
            var fx = new Fx { go = go, mat = mat, life = life };
            fx.update = (f, t) =>
            {
                float age = t * life;
                var ct = cam.transform;
                float plane = ct.forward.z > 0.01f ? -ct.position.z / ct.forward.z : 200;
                float dist = plane + 120 / Mathf.Max(0.2f, ct.forward.z);
                float h = 2 * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.3f / Mathf.Max(0.001f, root.lossyScale.y);
                go.transform.position = ct.position + ct.forward * dist;
                go.transform.rotation = ct.rotation;
                go.transform.localScale = warm ? Vector3.one * h * 0.001f : new Vector3(h * cam.aspect, h, 1);
                var vp = cam.WorldToViewportPoint(root.TransformPoint(new Vector3(at.x, at.y, 0)));
                var c = new Vector2(vp.x * cam.aspect, vp.y);
                finishDraw.SetVector("_Center", c);
                finishDraw.SetFloat("_Aspect", cam.aspect);
                finishDraw.SetFloat("_Age", age / 60);
                FinishBolts(lanes, rng, age / 60, c, cam.aspect, boltA, boltB);
                finishDraw.SetVectorArray("_BoltA", boltA);
                finishDraw.SetVectorArray("_BoltB", boltB);
                finishDraw.SetFloat("_Core", 0.12f + 0.26f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(frames * 0.65f, frames, age)));
                float fade = Mathf.Clamp01((age - frames) / FinishFade);
                finishDraw.SetFloat("_Fade", fade);
                var tex = FinishTex();
                var was = RenderTexture.active;
                Graphics.Blit(Texture2D.blackTexture, tex, finishDraw);
                RenderTexture.active = was;
                mat.SetTexture("_MainTex", tex);
                mat.SetFloat("_Alpha", warm ? 0 : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1, fade))); // (the speck: unseen)
            };
            fx.update(fx, 0); // (fitted and drawn before it's first shown)
            live.Add(fx);
        }

        // The texture the burst's drawn into: FinishRows rows (the lite burst FinishRowsLite; never more than the screen's),
        // as wide as the view; made again if the window's changed shape.
        RenderTexture FinishTex()
        {
            int rows = Mathf.Min(Mathf.Max(16, cam.pixelHeight), liteFinish ? FinishRowsLite : FinishRows);
            int cols = Mathf.Max(16, Mathf.RoundToInt(rows * cam.aspect));
            if (finishTex != null && (finishTex.width != cols || finishTex.height != rows)) ReleaseFinishTex();
            if (finishTex == null)
            {
                finishTex = new RenderTexture(cols, rows, 0, RenderTextureFormat.ARGB32) { name = "Finish burst", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                finishTex.Create();
            }
            return finishTex;
        }

        void ReleaseFinishTex()
        {
            if (finishTex == null) return;
            finishTex.Release();
            UnityEngine.Object.Destroy(finishTex);
            finishTex = null;
        }

        // Ready the finishing blow's burst at the match's start (GameLoop): a speck of it drawn for a moment.
        public void WarmFinish() => FinishBackdrop(Vector2.zero, 0, true);

        static bool koWarm;

        // The first knockout of a run cost 15 ms more than the rest, its code being made ready to run (Mono compiles a method
        // the first time it's called). One is played through and cleared away before the first match is on screen.
        public void WarmKo(SimWorld w)
        {
            if (koWarm || w.fighters.Count == 0) return;
            koWarm = true;
            foreach (Shp shape in Enum.GetValues(typeof(Shp))) // (the hits' cut-out shapes, every version)
                for (int i = 0; i < Versions; i++)
                    if (!shapes.TryGetValue((shape, i), out var made) || made == null) shapes[(shape, i)] = MakeShape(shape);
            for (int kind = 1; kind < fancyCards.Length; kind++) FancyCard(kind);
            var f = w.fighters[0];
            fxWorld = w;
            Seeded(1, () => KoBlast(w, new SimEvent { type = "ko", port = f.port, x = w.Stage.blast.right, y = f.y }));
            for (int i = 0; i < 24; i++) Update(1);
            Clear();
            shakeRequest = 0;
        }

        // The burst's lightning (FinishBurst.shader's _BoltA / _BoltB), rolled here rather than per pixel: ten lanes (the lite
        // burst draws four), each striking every 0.2-0.34 s, eight times in ten, along a new line out of the impact c (screen
        // heights): cream-yellow, red or black, shooting out over the first quarter of its strike from near the impact to
        // about the screen's edge, drifting outward, flickering, fading over its second half.
        class FinishLane { public float per, phase; public int cyc = int.MinValue; public bool on; public float ang, kind, r0, reach, amp, salt, flick; }

        static void FinishBolts(FinishLane[] lanes, System.Random rng, float sec, Vector2 c, float aspect, Vector4[] a, Vector4[] b)
        {
            for (int i = 0; i < lanes.Length; i++)
            {
                var L = lanes[i];
                float tt = sec / L.per + L.phase;
                int cyc = Mathf.FloorToInt(tt);
                float u = tt - cyc;
                if (cyc != L.cyc)
                {
                    L.cyc = cyc;
                    L.on = rng.NextDouble() >= 0.2;
                    L.ang = (float)rng.NextDouble() * Mathf.PI * 2;
                    float kind = (float)rng.NextDouble();
                    L.kind = kind < 0.4f ? 0 : kind < 0.75f ? 1 : 2;
                    L.r0 = Mathf.Lerp(0.05f, 0.3f, (float)rng.NextDouble());
                    L.reach = Mathf.Lerp(0.8f, 1.15f, (float)rng.NextDouble());
                    L.amp = Mathf.Lerp(0.025f, 0.06f, (float)rng.NextDouble());
                    L.salt = (float)rng.NextDouble() * 100;
                    L.flick = (float)rng.NextDouble();
                }
                var d = new Vector2(Mathf.Cos(L.ang), Mathf.Sin(L.ang));
                // how far the screen's edge is from c that way
                float ex = Mathf.Max(0.2f, d.x > 0 ? aspect - c.x : c.x), ey = Mathf.Max(0.2f, d.y > 0 ? 1 - c.y : c.y);
                float edge = Mathf.Min(ex / Mathf.Max(Mathf.Abs(d.x), 0.001f), ey / Mathf.Max(Mathf.Abs(d.y), 0.001f));
                float r0 = L.r0 + u * 0.25f;
                float r1 = r0 + (edge * L.reach - r0) * Mathf.Clamp01(u / 0.25f);
                float flick = Mathf.Repeat(u * 5 + L.flick, 1) >= 0.3f ? 1 : 0.5f; // (it crackles)
                float strength = L.on ? (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1, u))) * flick : 0;
                a[i] = new Vector4(d.x, d.y, r0, r1);
                b[i] = new Vector4(L.amp, L.kind, strength, L.salt);
            }
        }

        public Camera cam; // (set by GameLoop)
        // Where a bone of a fighter's model is now, in the effects' space (set by GameLoop; null: not drawn): what a hand is
        // holding, for effects that come off it.
        public Func<int, string, Vector3?> bonePos;
        // Where the bottom of the prop a fighter's move shows is now (Perry's jetpack: its nozzles), in the effects' space.
        public Func<int, Vector3?> propBottom;
        // Where Scourge's anchor scrapes along the floor now, in the effects' space (null: it doesn't).
        public Func<int, Vector3?> anchorDrag;

        // The finishing blow's launch (their "launch" event, as the burst ends): the speed lines, the way they actually fly.
        int finishPort = -1;
        float finishAt;

        void FinishLaunch(SimEvent e)
        {
            if (e.port != finishPort || clock < finishAt - 20) return;
            finishPort = -1;
            var d = new Vector2((float)e.dx, (float)e.dy);
            if (d.sqrMagnitude < 1e-6f) d = new Vector2(Mathf.Cos((float)e.angle * Mathf.Deg2Rad), Mathf.Sin((float)e.angle * Mathf.Deg2Rad));
            SpeedLines(e.port, d.normalized, 300, true);
        }

        // Faint white lines rushing along the way they fly (d), out to the sides of them: in the two corners either side of
        // the way they go (sent up and right: top left and bottom right; straight up: left and right), a couple more every
        // other frame for `frames` at most, or (follow) until they're KO'd (KoBlast) or stop flying.
        int linesPort = -1;

        void SpeedLines(int port, Vector2 d, float frames, bool follow)
        {
            linesPort = port;
            float until = clock + frames;
            var side = new Vector2(-d.y, d.x);
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            int n = 0;
            void Next()
            {
                var f = FxFighter(port);
                if (linesPort != port || clock > until || follow && (f == null || !f.launching))
                {
                    if (linesPort == port) linesPort = -1;
                    return;
                }
                var view = PlaceKoLayer();
                float aspect = view.width / Mathf.Max(1, view.height);
                // how far the screen reaches across the way they fly, and along it (KO layer units: half its height is 1)
                float across = Mathf.Abs(side.x) * aspect + Mathf.Abs(side.y), along = Mathf.Abs(d.x) * aspect + Mathf.Abs(d.y);
                for (int i = 0; i < 2; i++)
                {
                    float s = ((n + i) % 2 == 0 ? 1 : -1) * across * UnityEngine.Random.Range(0.42f, 0.95f);
                    var from = side * s + d * along * UnityEngine.Random.Range(-1.1f, 0.5f);
                    KoSweep(from, angle + UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(0.45f, 1.1f), UnityEngine.Random.Range(0.006f, 0.016f),
                            Color.white, UnityEngine.Random.Range(0.35f, 0.55f), UnityEngine.Random.Range(7f, 11f), 0, UnityEngine.Random.Range(1.4f, 2.4f));
                }
                n++;
                Later(2, Next);
            }
            Next();
        }

        // A streak flashing across the screen (on the KO layer): after `delay` frames it shoots `travel` half-screens along
        // `angle` over `life` frames, its tail trailing, thinning and fading as it goes.
        void KoSweep(Vector2 from, float angle, float length, float width, Color c, float alpha, float life, float delay, float travel)
        {
            var d = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float total = delay + life;
            KoPiece(StreakMesh(), c, true, 1, total, (fx, t) =>
            {
                float u = (t * total - delay) / life;
                if (u < 0)
                {
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0));
                    return;
                }
                fx.go.transform.localPosition = from + d * travel * u;
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, angle + 180);
                fx.go.transform.localScale = new Vector3(Mathf.Max(0.001f, length * (0.5f + 0.5f * Mathf.Min(1, u * 4))), Mathf.Max(0.001f, width * (1 - 0.7f * u)), 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, alpha * (1 - u * u)));
            });
        }

        static readonly Dictionary<(float, float), Mesh> annuli = new Dictionary<(float, float), Mesh>();

        static Mesh AnnulusMesh(float inner, float outer)
        {
            if (annuli.TryGetValue((inner, outer), out var m)) return m;
            const int n = 64;
            var v = new Vector3[n * 2];
            var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                v[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * outer;
                v[n + i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * inner;
                int j = (i + 1) % n;
                tris[i * 6] = i; tris[i * 6 + 1] = j; tris[i * 6 + 2] = n + i;
                tris[i * 6 + 3] = j; tris[i * 6 + 4] = n + j; tris[i * 6 + 5] = n + i;
            }
            return annuli[(inner, outer)] = MakeMesh(v, tris);
        }

        // --- The Knight ---------------------------------------------------------------------------------------------------
        // Black ink spattered off a swing (as in his art): droplets flung out, falling, shrinking away.
        public void Ink(float x, float y, int count, float speed, float size = 1f, Vector2? bias = null)
        {
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (bias.HasValue) d = (d * 0.6f + bias.Value).normalized;
                float v = speed * UnityEngine.Random.Range(0.4f, 1.2f);
                var pos = new Vector3(x, y, -3);
                var vel = new Vector3(d.x * v, d.y * v + 0.4f, 0);
                float s = size * UnityEngine.Random.Range(0.5f, 1.3f);
                Spawn(PrimitiveType.Sphere, VoidBlack, false, UnityEngine.Random.Range(16f, 28f), (fx, t) =>
                {
                    vel.y -= 0.06f;
                    pos += vel * 0.5f;
                    fx.go.transform.localPosition = pos;
                    fx.go.transform.localScale = new Vector3(s * 1.3f, s, s) * (1 - t * 0.7f);
                    fx.mat.SetColor("_Color", new Color(VoidBlack.r, VoidBlack.g, VoidBlack.b, 1 - t * t));
                });
            }
        }

        // Void smoke: dark, soft puffs swelling and fading.
        public void VoidSmoke(float x, float y, float size, int count = 4)
        {
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector3(x + UnityEngine.Random.Range(-1f, 1f) * size * 0.4f, y + UnityEngine.Random.Range(-1f, 1f) * size * 0.4f, -2.5f);
                var drift = new Vector3(UnityEngine.Random.Range(-0.15f, 0.15f), UnityEngine.Random.Range(0.02f, 0.18f), 0);
                float s = size * UnityEngine.Random.Range(0.6f, 1.1f);
                Spawn(PrimitiveType.Sphere, VoidBlack, false, UnityEngine.Random.Range(18f, 30f), (fx, t) =>
                {
                    pos += drift * 0.5f;
                    fx.go.transform.localPosition = pos;
                    fx.go.transform.localScale = Vector3.one * s * (0.6f + t * 0.9f);
                    fx.mat.SetColor("_Color", new Color(VoidBlack.r, VoidBlack.g, VoidBlack.b, 0.85f * (1 - t)));
                });
            }
        }

        // Two glowing white eyes in the dark (his Shade Cloak, his void form).
        void VoidEyes(float x, float y, int facing, float size)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = x + facing * size * 0.35f + s * size * 0.32f;
                Spawn(PrimitiveType.Sphere, Color.white, true, 8, (fx, t) =>
                {
                    fx.go.transform.localPosition = new Vector3(ex, y, -3.4f);
                    fx.go.transform.localScale = new Vector3(size * 0.28f, size * 0.38f, 0.5f);
                    fx.mat.SetColor("_Color", new Color(1, 1, 1, 1 - t));
                });
            }
        }

        // A crescent: the band an arc a0..a1 (degrees, 0 = forward, 90 = up) sweeps at radius r, thickest in the middle,
        // brightest at its leading edge; mirrored for a fighter facing left. Swells a little and fades.
        void Crescent(float x, float y, float r, float width, float a0, float a1, int facing, Color c, float life, bool additive = true)
        {
            const int n = 24;
            var v = new Vector3[n * 2];
            var col = new Color[n * 2];
            var tris = new int[(n - 1) * 6];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                float a = Mathf.Lerp(a0, a1, u) * Mathf.Deg2Rad;
                float w = width * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 0.95f + 0.04f));
                var d = new Vector3(Mathf.Cos(a) * facing, Mathf.Sin(a), 0);
                v[i * 2] = d * r;
                v[i * 2 + 1] = d * (r - w);
                float lead = 0.35f + 0.65f * u; // the end it swung to is the brightest
                col[i * 2] = new Color(1, 1, 1, lead);
                col[i * 2 + 1] = new Color(1, 1, 1, lead * 0.15f);
                if (i < n - 1)
                {
                    int k = i * 6, b = i * 2;
                    tris[k] = b; tris[k + 1] = b + 1; tris[k + 2] = b + 2;
                    tris[k + 3] = b + 1; tris[k + 4] = b + 3; tris[k + 5] = b + 2;
                }
            }
            var mesh = new Mesh { vertices = v, colors = col, triangles = tris };
            mesh.RecalculateBounds();
            MeshFx(mesh, c, additive, life, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(x, y, -3.1f);
                fx.go.transform.localScale = Vector3.one * (1 + 0.12f * t);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, c.a * (1 - t) * (1 - t)));
            }, true, true);
        }

        int FacingOf(SimEvent e)
        {
            var f = FxFighter(e.port);
            return f != null ? f.facing : e.dx < 0 ? -1 : 1;
        }

        // Monarch Wings: two fans of luminous white feathers out of his back, following him; they open, beat once, and
        // fade away as he reaches the top, shedding glowing feathers.
        void MonarchWings(int port, float scale, float life)
        {
            var f0 = FxFighter(port);
            if (f0 == null) return;
            float h = (float)GameData.Character(f0).height;
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 6; k++)
                {
                    int sd = side, kk = k;
                    float baseAng = 15 + kk * 14; // fanned from out-and-down to up
                    float len = h * scale * (0.45f + 0.35f * Mathf.Sin((kk + 0.5f) / 6f * Mathf.PI));
                    Spawn(PrimitiveType.Sphere, SoulWhite, true, life, (fx, t) =>
                    {
                        var f = FxFighter(port);
                        if (f == null) return;
                        float open = Mathf.Clamp01(t / 0.18f);
                        float beat = t > 0.2f && t < 0.5f ? Mathf.Sin((t - 0.2f) / 0.3f * Mathf.PI) * 35 : 0; // one flap
                        float ang = (baseAng - beat) * open + (1 - open) * -60;
                        var dir = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * sd, Mathf.Sin(ang * Mathf.Deg2Rad), 0);
                        var shoulder = new Vector3((float)f.x - f.facing * h * 0.05f, (float)f.y + h * 0.42f, 2.5f);
                        fx.go.transform.localPosition = shoulder + dir * len * 0.5f * open;
                        fx.go.transform.localRotation = Quaternion.FromToRotation(Vector3.right, dir);
                        fx.go.transform.localScale = new Vector3(len * open, h * 0.07f, h * 0.05f);
                        fx.mat.SetColor("_Color", new Color(SoulWhite.r, SoulWhite.g, SoulWhite.b, 0.9f * (t > 0.6f ? (1 - t) / 0.4f : 1)));
                    });
                }
        }

        // The tendrils of his grab: three thin black whips snaking out from his hand to `reach` and back.
        void Tendrils(int port, float reach, float y0)
        {
            for (int s = 0; s < 3; s++)
            {
                int ss = s;
                float wob = UnityEngine.Random.Range(0f, 6f);
                for (int seg = 0; seg < 9; seg++)
                {
                    int sg = seg;
                    Spawn(PrimitiveType.Cube, VoidBlack, false, 16, (fx, t) =>
                    {
                        var f = FxFighter(port);
                        if (f == null) return;
                        float ext = t < 0.45f ? Mathf.SmoothStep(0, 1, t / 0.45f) : 1 - Mathf.SmoothStep(0, 1, (t - 0.45f) / 0.55f);
                        float u0 = sg / 9f * ext, u1 = (sg + 1) / 9f * ext;
                        Vector3 P(float u) => new Vector3((float)f.x + f.facing * (5 + u * reach), (float)f.y + y0 + (ss - 1) * 2.5f * u
                            + Mathf.Sin(u * 9 + wob + t * 14) * 2.2f * u, -2.8f);
                        var a = P(u0);
                        var b = P(u1);
                        fx.go.transform.localPosition = (a + b) / 2;
                        fx.go.transform.localRotation = Quaternion.FromToRotation(Vector3.right, b - a);
                        fx.go.transform.localScale = new Vector3(Mathf.Max(0.01f, (b - a).magnitude * 1.15f), 0.9f * (1 - sg / 12f), 0.6f);
                        fx.mat.SetColor("_Color", new Color(VoidBlack.r, VoidBlack.g, VoidBlack.b, ext > 0.02f ? 0.95f : 0));
                    });
                }
            }
        }

        // The Abyss Shriek: screaming shadow wraiths erupting upward over his head, wavering, white eyes in them.
        void Shriek(float x, float y, float power)
        {
            for (int i = 0; i < 5; i++)
            {
                float ox = UnityEngine.Random.Range(-9f, 9f) * power, delay = i * 0.08f, rise = UnityEngine.Random.Range(36f, 52f) * power;
                float wob = UnityEngine.Random.Range(0f, 6f), s = UnityEngine.Random.Range(5f, 8f) * power;
                Spawn(PrimitiveType.Sphere, VoidBlack, false, 30, (fx, t) =>
                {
                    float u = Mathf.Clamp01((t - delay) / (1 - delay));
                    fx.go.transform.localPosition = new Vector3(x + ox + Mathf.Sin(u * 12 + wob) * 3, y + u * rise, -2.6f);
                    fx.go.transform.localScale = new Vector3(s, s * (1.6f + u * 1.4f), s);
                    fx.mat.SetColor("_Color", new Color(VoidBlack.r, VoidBlack.g, VoidBlack.b, u > 0 ? 0.9f * (1 - u * u) : 0));
                });
                // its eyes
                for (int e = -1; e <= 1; e += 2)
                {
                    int ee = e;
                    Spawn(PrimitiveType.Sphere, Color.white, true, 30, (fx, t) =>
                    {
                        float u = Mathf.Clamp01((t - delay) / (1 - delay));
                        fx.go.transform.localPosition = new Vector3(x + ox + Mathf.Sin(u * 12 + wob) * 3 + ee * s * 0.25f, y + u * rise + s * 0.5f, -3.4f);
                        fx.go.transform.localScale = new Vector3(s * 0.2f, s * 0.32f, 0.4f);
                        fx.mat.SetColor("_Color", new Color(1, 1, 1, u > 0 ? 1 - u : 0));
                    });
                }
            }
            // the dark column itself, a white streak of energy up its middle
            Spawn(PrimitiveType.Sphere, VoidBlack, false, 24, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(x, y + 22 * power, -2.4f);
                fx.go.transform.localScale = new Vector3(14 * power * (1 - t * 0.5f), 60 * power * (0.5f + t), 6);
                fx.mat.SetColor("_Color", new Color(VoidBlack.r, VoidBlack.g, VoidBlack.b, 0.75f * (1 - t)));
            });
            Streak(x, y, Vector2.up, 60 * power, 1.4f, Color.white, 16);
            Ink(x, y + 6, 10, 2.4f, 1.3f, Vector2.up);
            shakeRequest = Mathf.Max(shakeRequest, 1.5f * power);
        }

        // SOUL motes drawn in to a point (Focus, charging a spell) or flying off one.
        void SoulMotes(float x, float y, int count, float radius, Color c, bool inward, float life = 14)
        {
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2, r0 = radius * UnityEngine.Random.Range(0.7f, 1.2f), swirl = UnityEngine.Random.Range(1.2f, 2.2f);
                float s = UnityEngine.Random.Range(0.6f, 1.2f);
                Spawn(PrimitiveType.Sphere, c, true, life, (fx, t) =>
                {
                    float u = inward ? 1 - t : t;
                    float aa = a + (inward ? t : -t) * swirl;
                    fx.go.transform.localPosition = new Vector3(x + Mathf.Cos(aa) * r0 * u, y + Mathf.Sin(aa) * r0 * u, -3.3f);
                    fx.go.transform.localScale = Vector3.one * s;
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, inward ? 0.3f + 0.7f * t : 1 - t));
                });
            }
        }

        // The Descending Dark landing: the ground flashes white, black shards and tendrils burst out of it.
        void DarkBurst(float x, float y, float size)
        {
            Ring(x, y + 0.5f, Color.white, size * 1.2f, 18, true);
            Ring(x, y + 0.5f, SoulWhite, size * 0.7f, 14, true);
            Flash(x, y + 3, Color.white, size * 0.5f, 10);
            StarBurst(x, y + 4, Color.white, size * 0.8f, 10);
            for (int i = 0; i < 18; i++)
            {
                float a = UnityEngine.Random.Range(10f, 170f) * Mathf.Deg2Rad, v = UnityEngine.Random.Range(1.5f, 4f);
                var pos = new Vector3(x, y + 2, -3);
                var vel = new Vector3(Mathf.Cos(a) * v * 1.4f, Mathf.Sin(a) * v, UnityEngine.Random.Range(-0.4f, 0.4f));
                var axis = UnityEngine.Random.onUnitSphere;
                float s = UnityEngine.Random.Range(1.4f, 3.2f);
                Spawn(PrimitiveType.Cube, VoidBlack, false, UnityEngine.Random.Range(24f, 36f), (fx, t) =>
                {
                    vel.y -= 0.1f;
                    pos += vel * 0.5f;
                    fx.go.transform.localPosition = pos;
                    fx.go.transform.localRotation = Quaternion.AngleAxis(t * 540, axis);
                    fx.go.transform.localScale = new Vector3(s, s * 0.6f, s * 0.4f);
                    fx.mat.SetColor("_Color", new Color(VoidBlack.r, VoidBlack.g, VoidBlack.b, 1 - t * t));
                });
            }
            // tendrils lashing up and out
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Lerp(20f, 160f, i / 7f) + UnityEngine.Random.Range(-8f, 8f);
                VoidStreak(x, y + 1, new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)), size * UnityEngine.Random.Range(0.9f, 1.5f), 1.4f, 18);
            }
            VoidSmoke(x, y + 6, size * 0.4f, 8);
            shakeRequest = Mathf.Max(shakeRequest, 3);
        }

        // A dark streak shooting out (alpha blended: black doesn't show added).
        void VoidStreak(float x, float y, Vector2 dir, float length, float width, float life)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var d = new Vector3(dir.x, dir.y, 0).normalized;
            Spawn(PrimitiveType.Cube, VoidBlack, false, life, (fx, t) =>
            {
                float grow = 1 - (1 - Mathf.Min(1, t * 3)) * (1 - Mathf.Min(1, t * 3));
                fx.go.transform.localPosition = new Vector3(x, y, -3) + d * length * grow * 0.5f;
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                fx.go.transform.localScale = new Vector3(Mathf.Max(0.01f, length * grow), Mathf.Max(0.02f, width * (1 - t)), 0.3f);
                fx.mat.SetColor("_Color", new Color(VoidBlack.r, VoidBlack.g, VoidBlack.b, 0.95f * (1 - t)));
            });
        }

        // The Knight's KO: on the KO layer, a burst of void and the white silhouette of his mask lingering a moment.
        void VoidKo(Vector2 at)
        {
            for (int i = 0; i < 18; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2;
                var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(0.006f, 0.03f);
                var p = at;
                float s = UnityEngine.Random.Range(0.03f, 0.08f);
                KoPiece(DiscMesh(), VoidBlack, false, 3, UnityEngine.Random.Range(30f, 55f), (fx, t) =>
                {
                    p += v;
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localScale = Vector3.one * s * (1 + t);
                    fx.mat.SetColor("_Color", new Color(VoidBlack.r, VoidBlack.g, VoidBlack.b, 0.9f * (1 - t)));
                });
            }
            // the mask: a pale shape with its two black eyes, fading slowly
            KoPiece(DiscMesh(), SoulWhite, false, 4, 60, (fx, t) =>
            {
                fx.go.transform.localPosition = at;
                fx.go.transform.localScale = new Vector3(0.1f, 0.12f, 1) * (1 + t * 0.2f);
                fx.mat.SetColor("_Color", new Color(SoulWhite.r, SoulWhite.g, SoulWhite.b, t < 0.15f ? t / 0.15f : 1 - (t - 0.15f) / 0.85f));
            });
            for (int s = -1; s <= 1; s += 2)
            {
                var eye = at + new Vector2(s * 0.035f, -0.01f);
                KoPiece(DiscMesh(), Color.black, false, 5, 60, (fx, t) =>
                {
                    fx.go.transform.localPosition = eye;
                    fx.go.transform.localScale = new Vector3(0.022f, 0.032f, 1) * (1 + t * 0.2f);
                    fx.mat.SetColor("_Color", new Color(0, 0, 0, t < 0.15f ? t / 0.15f : 1 - (t - 0.15f) / 0.85f));
                });
            }
        }

        // The Knight's effect events (his moves' fx ids, his SOUL events). True when this was one of them.
        bool KnightFx(SimWorld w, SimEvent e)
        {
            float x = (float)e.x, y = (float)e.y, dx = (float)e.dx, dy = (float)e.dy;
            int fc = FacingOf(e);
            var f = FxFighter(e.port);
            switch (e.type)
            {
                case "nailArc": // a Nail swing's white crescent (by the move: e.r), black ink flicked off it
                {
                    float r = 25, wid = 7, cy = y + 13, a0 = 70, a1 = -60;
                    switch ((int)e.r)
                    {
                        case 2: a0 = -60; a1 = 70; break;                               // jab 2: back up
                        case 3: a0 = 65; a1 = -35; r = 29; wid = 9; break;             // forward tilt, dash attack: wide
                        case 4: a0 = -10; a1 = 170; r = 26; cy = y + 12; break;        // up tilt: over his head
                        case 5: a0 = 30; a1 = -20; r = 28; cy = y + 3; wid = 5; break; // down tilt: along the floor
                        case 6: a0 = 110; a1 = -55; r = 27; cy = y + 16; break;        // forward air
                        case 7: a0 = 160; a1 = 200; r = 27; cy = y + 16; break;         // back air, behind him
                        case 8: a0 = 20; a1 = 160; r = 24; cy = y + 20; break;         // up air
                    }
                    Crescent(x, cy, r, wid, a0, a1, fc, Color.white, 10);
                    Ink(x + dx, y + dy, 5, 1.6f, 0.8f, new Vector2(fc * 0.6f, 0.2f));
                    return true;
                }
                case "nailBurst": // the thrust's white burst at its point
                    StarBurst(x + dx, y + dy, Color.white, 9, 9);
                    Ring(x + dx, y + dy, Color.white, 9, 10);
                    Ink(x + dx, y + dy, 8, 2f, 0.9f, new Vector2(fc, 0));
                    return true;
                case "greatSlash": // the Great Slash: a huge crescent out in front, streaks, ink
                    Crescent(x, y + 15, 42, 15, 60, -40, fc, Color.white, 16);
                    Crescent(x, y + 15, 36, 8, 50, -30, fc, SoulWhite, 12);
                    StarBurst(x + dx, y + dy, Color.white, 14, 11);
                    for (int i = 0; i < 5; i++) Streak(x + fc * 10, y + 8 + i * 4, new Vector2(fc, UnityEngine.Random.Range(-0.1f, 0.1f)), 40 + i * 4, 0.8f, Color.white, 12);
                    Ink(x + dx, y + dy, 14, 2.6f, 1.1f, new Vector2(fc, 0.1f));
                    shakeRequest = Mathf.Max(shakeRequest, 2);
                    return true;
                case "shriek": Shriek(x + dx, y + dy, e.r > 0 ? (float)e.r : 1); return true;
                case "nailCircle": // a white circle round him (Cyclone Slash, his spinning neutral air)
                    Crescent(x, y + dy, e.r > 0 ? (float)e.r : 22, 4, 0, 350, fc, Color.white, 9);
                    Ink(x, y + dy, 4, 2.2f, 0.7f);
                    return true;
                case "soulGather": SoulMotes(x + dx, y + dy, 8, 14, SoulWhite, true); return true;
                case "dreamCharge": SoulMotes(x + dx, y + dy, 10, 16, DreamGold, true, 20); Flash(x + dx, y + dy, DreamGold, 5, 20); return true;
                case "dreamSlash":
                    Crescent(x, y + 13, 36, 10, 70, -50, fc, DreamGold, 16);
                    SoulMotes(x + dx, y + dy, 10, 14, DreamGold, false, 18);
                    return true;
                case "shadeCloak": VoidSmoke(x, y + 14, 8, 6); Ink(x, y + 14, 6, 1.8f, 1f, new Vector2(-fc, 0)); return true;
                case "voidDash": // a black streak of smoke with his two white eyes, where his body would be
                    if (f != null)
                    {
                        float fy = (float)f.y;
                        VoidSmoke((float)f.x, fy + 14, 6, 3);
                        Ink((float)f.x, fy + 12, 2, 1.2f, 0.9f, new Vector2(-f.facing, 0));
                        VoidEyes((float)f.x, fy + 22, f.facing, 7);
                    }
                    return true;
                case "voidReform": VoidSmoke(x, y + 14, 9, 7); Ink(x, y + 14, 10, 2.2f, 1f); return true;
                case "voidPuff": VoidSmoke(x, y + 14, 10, 8); return true;
                case "dashWisp": Smoke(x, y + 12, 3); return true;
                case "wingBurst": MonarchWings(e.port, 1f, 30); Flash(x + dx, y + dy, SoulWhite, 8, 10); return true;
                case "voidGather": SoulMotes(x, y + 16, 12, 18, VoidBlack, true, 12); return true;
                case "voidTrail": if (f != null) VoidSmoke((float)f.x, (float)f.y + 20, 5, 2); return true;
                case "darkBurst": DarkBurst(x, y, e.r > 0 ? (float)e.r : 30); return true;
                case "focusGather": SoulMotes(x + dx, y + dy, 6, 16, SoulWhite, true, 12); return true;
                case "tendrils": Tendrils(e.port, dx * fc > 0 ? Mathf.Abs(dx) : 26, dy > 0 ? dy : 14); return true;
                case "tendrilSnap": Flash(x + dx, y + dy, Color.white, 4, 8); StarBurst(x + dx, y + dy, Color.white, 5, 7); Ink(x + dx, y + dy, 4, 1.4f, 0.7f); return true;
                case "pogo": // the pogo off them: a white burst at the Nail's point, a ring flat under it
                    StarBurst(x + dx, y + dy, Color.white, 10, 9);
                    Ring(x + dx, y + dy, Color.white, 12, 12, true);
                    Ink(x + dx, y + dy, 6, 1.8f, 0.8f, Vector2.down);
                    return true;
                case "dust": Dust(x + dx, y, 6, 5); return true;
                case "soulGain": // SOUL taken from a hit: white motes flying off it (gold from the Dream Nail)
                    SoulMotes(x, y, e.heavy ? 12 : 5, e.heavy ? 12 : 7, e.heavy ? DreamGold : SoulWhite, false, 16);
                    if (e.heavy) StarBurst(x, y, DreamGold, 8, 12);
                    return true;
                case "soulSpend": Ring(x, y, SoulWhite, 10, 12); return true;
                case "focusHeal": // healed: a white burst round him, motes rising
                    Flash(x, y, SoulWhite, 10, 14);
                    Ring(x, y, Color.white, 16, 16);
                    SoulMotes(x, y, 10, 16, SoulWhite, false, 22);
                    return true;
                case "focusEmpty": Smoke(x, y, 4); return true;
            }
            return false;
        }
    }
}
