// The entrances' effects (EffectsView's tenth part; Runtime/View/Entrance*.cs asks for them): a giant's landing dust (at any
// depth: Gamabunta lands behind the fighters), drifting motes (the bench forming and breaking up, dust in the lamplight),
// low fog, the swirl of air that softens a landing, streaks of wind off a flying bison, a smoke bomb's cloud (Rock Lee), a
// dark portal's wisps (Raven), a smile's ping and a burst of spirit energy (Po's dragon), a crate's splinters (Donny), feathers
// (Peter's chicken), a burst of snow and the wisps off it melting (Club Penguin's igloo), an eye's red glint (Freddy) and a
// piece clicking into place (Lego Man). Presentation only.
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Color LandDustLit = new Color(0.86f, 0.8f, 0.7f), LandDustShade = new Color(0.56f, 0.5f, 0.44f);

        // A heavy landing: a ring of dust rolling out along the floor (and in depth), grit thrown up.
        public void LandingDust(Vector3 at, float size)
        {
            int n = lowFx ? 10 : 22;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2 + Random.Range(-0.1f, 0.1f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a) * 0.6f);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = at + dir * size * 0.3f + Vector3.up * size * 0.05f, vel = dir * size * Random.Range(0.025f, 0.045f) + Vector3.up * size * 0.004f,
                    drag = 0.93f, rise = size * 0.002f, size = size * Random.Range(0.1f, 0.16f), grow = 1.4f, life = Random.Range(34f, 50f), erodeFrom = 0.3f,
                    lit0 = LandDustLit, lit1 = LandDustLit, shade0 = LandDustShade, shade1 = LandDustShade,
                });
            }
            Debris(at.x, at.y, lowFx ? 4 : 10, size * 0.03f, 1.6f);
        }

        // Motes: n small glowing specks round `at` (within spread), drifting by `drift` units a frame (rising), fading over life
        // frames. gather: they start out at the spread and close in on `at` instead (something forming out of them).
        public void Motes(Vector3 at, Vector3 spread, int n, Color c, Vector3 drift, float life, bool gather = false, float size = 0.9f)
        {
            if (lowFx) n = Mathf.Max(1, n / 2);
            for (int i = 0; i < n; i++)
            {
                var off = new Vector3(Random.Range(-1f, 1f) * spread.x, Random.Range(-1f, 1f) * spread.y, Random.Range(-1f, 1f) * spread.z);
                var vel = drift + Random.insideUnitSphere * drift.magnitude * 0.5f;
                float l = life * Random.Range(0.7f, 1.2f), s = size * Random.Range(0.6f, 1.3f);
                float ph = Random.value * 6.28f;
                Spawn(PrimitiveType.Sphere, c, true, l, (fx, t) =>
                {
                    var p = gather ? at + off * (1 - Ease01(t)) : at + off + vel * t * l;
                    p.x += Mathf.Sin(ph + t * 9) * 0.6f;
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localScale = Vector3.one * s * (gather ? 0.5f + t * 0.5f : 1 - t * 0.5f);
                    float a = gather ? Mathf.Clamp01(t * 3) * (1 - t * 0.4f) : (t < 0.2f ? t / 0.2f : 1 - (t - 0.2f) / 0.8f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, a * c.a));
                });
            }
        }

        static float Ease01(float t) => t * t * (3 - 2 * t);

        // A burst of spirit energy (Po's dragon striking the floor): a white-gold flash, rings of light rolling out along
        // the floor, a star of rays and a fountain of golden motes.
        public void SpiritBurst(Vector3 at, float size, Color c)
        {
            Flash(at.x, at.y + size * 0.25f, Color.white, size * 0.9f, 12);
            Flash(at.x, at.y + size * 0.2f, c, size * 1.3f, 18, 0.6f);
            Ring(at.x, at.y + 0.5f, c, size * 1.4f, 22, true);
            Ring(at.x, at.y + 0.5f, Color.white, size * 0.8f, 14, true);
            StarBurst(at.x, at.y + size * 0.2f, c, size * 0.9f, 18);
            Motes(at + Vector3.up * size * 0.2f, new Vector3(size * 0.5f, size * 0.15f, size * 0.3f), 30, c, new Vector3(0, size * 0.012f, 0), 40, false, size * 0.035f);
        }

        // Low fog drifting over the floor, faint and blue-grey, across `width`.
        public void Fog(Vector3 at, float width, int n, Color c)
        {
            for (int i = 0; i < n; i++)
                haze.Add(new PuffBatch.Puff
                {
                    pos = at + new Vector3(Random.Range(-0.5f, 0.5f) * width, Random.Range(0, 6f), Random.Range(-12f, 14f)),
                    vel = new Vector3(Random.Range(0.03f, 0.08f), 0.005f, 0), drag = 1, size = Random.Range(8f, 14f), grow = 0.5f,
                    life = Random.Range(140f, 220f), erodeFrom = 0.6f, lit0 = c, lit1 = c, shade0 = c * 0.8f, shade1 = c * 0.8f, opacity = 0.18f,
                });
        }

        // The cushion of swirling air under a landing: rings spinning out round the feet, a soft lift of mist and dust.
        public void AirCushion(float x, float y, float size)
        {
            for (int i = 0; i < 4; i++)
            {
                float k = i;
                Spawn(PrimitiveType.Cylinder, AirWhite, true, 22 + i * 3, (fx, t) =>
                {
                    float s = size * (0.5f + k * 0.18f) * (0.4f + t);
                    fx.go.transform.localPosition = new Vector3(x, y + 1 + k * 2.5f + t * 4, -2);
                    fx.go.transform.localRotation = Quaternion.Euler(0, t * 300 * (k % 2 == 0 ? 1 : -1), 0);
                    fx.go.transform.localScale = new Vector3(s, 0.05f, s);
                    fx.mat.SetColor("_Color", new Color(AirWhite.r, AirWhite.g, AirWhite.b, 0.6f * (1 - t)));
                });
            }
            Mist(x, y + 2, 0, 0.3f);
            Dust(x, y, 6, size * 0.4f);
        }

        static readonly Color BombLit = new Color(0.82f, 0.82f, 0.84f), BombShade = new Color(0.5f, 0.5f, 0.55f);

        // A smoke bomb going off (Rock Lee's entrance): a thick ball of grey smoke `size` across that billows out a little and
        // hangs there `hold` frames before it thins away (more of it: call again to keep it thick).
        public void SmokeCloud(Vector3 at, float size, float hold)
        {
            int n = lowFx ? 8 : 18;
            for (int i = 0; i < n; i++)
            {
                var dir = UnityEngine.Random.insideUnitSphere;
                dir.z *= 0.4f;
                puffs.Add(new PuffBatch.Puff
                {
                    pos = at + dir * size * 0.25f + Vector3.up * size * 0.25f, vel = dir * size * 0.012f, drag = 0.9f, rise = size * 0.0015f,
                    size = size * UnityEngine.Random.Range(0.28f, 0.42f), grow = 1.25f, life = hold * UnityEngine.Random.Range(0.85f, 1.15f), erodeFrom = 0.55f,
                    lit0 = BombLit, lit1 = BombLit, shade0 = BombShade, shade1 = BombShade, spin = UnityEngine.Random.Range(-0.01f, 0.01f),
                });
            }
        }

        // Dark violet wisps curling up off a portal's rim (Raven's): `n` of them round `at`, `r` across.
        public void PortalWisps(Vector3 at, float r, int n, Color c)
        {
            if (lowFx) n = Mathf.Max(1, n / 2);
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2;
                var p0 = at + new Vector3(Mathf.Cos(a) * r, 0.5f, Mathf.Sin(a) * r * 0.4f);
                float life = UnityEngine.Random.Range(18f, 30f), s = r * UnityEngine.Random.Range(0.08f, 0.14f), ph = UnityEngine.Random.value * 6.28f;
                Spawn(PrimitiveType.Sphere, c, true, life, (fx, t) =>
                {
                    fx.go.transform.localPosition = p0 + new Vector3(Mathf.Sin(ph + t * 7) * 2, t * r * 0.9f, 0);
                    fx.go.transform.localScale = Vector3.one * s * (1 - t * 0.6f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.8f * (1 - t)));
                });
            }
        }

        // A smile's ping (Rock Lee's thumbs-up): a little white flash and a few sparkles at `at`.
        public void Ping(float x, float y)
        {
            Flash(x, y, Color.white, 4, 14);
            Sparks(x, y, new Color(1f, 1f, 0.85f), 6, 1.2f, 18);
            Ring(x, y, Color.white, 4, 14);
        }

        // Streaks of wind blown off something big flying (Appa): pale lines along `dir`.
        public void WindStreaks(Vector3 at, Vector2 dir, float spread, int n)
        {
            dir.Normalize();
            for (int i = 0; i < n; i++)
            {
                var p0 = at + new Vector3(Random.Range(-1f, 1f) * spread, Random.Range(-1f, 1f) * spread * 0.5f, Random.Range(-6f, 6f));
                float len = Random.Range(10f, 22f);
                Spawn(PrimitiveType.Cube, AirWhite, true, 18, (fx, t) =>
                {
                    var p = p0 + new Vector3(dir.x, dir.y, 0) * t * 40;
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                    fx.go.transform.localScale = new Vector3(len * (1 - t * 0.5f), 0.35f, 0.35f);
                    fx.mat.SetColor("_Color", new Color(AirWhite.r, AirWhite.g, AirWhite.b, 0.5f * (1 - t)));
                });
            }
        }

        static readonly Color[] Wood = { new Color(0.74f, 0.54f, 0.31f), new Color(0.52f, 0.35f, 0.19f), new Color(0.86f, 0.67f, 0.43f) };

        // Splinters of wood (Donny's crate bursting): pale and dark chips flung out of `at` (in depth too), tumbling, falling.
        public void Splinters(Vector3 at, int count, float size, float speed)
        {
            if (lowFx) count = Mathf.Max(4, count / 2);
            for (int i = 0; i < count; i++)
            {
                var c = Wood[i % Wood.Length];
                var shape = new Vector3(Random.Range(1.4f, 2.6f), 0.35f, 0.35f) * size * Random.Range(0.6f, 1.1f);
                var v = new Vector3(Random.Range(-1f, 1f), Random.Range(0.4f, 1.5f), Random.Range(-0.6f, 0.6f)) * speed;
                var spin = Random.onUnitSphere * Random.Range(6f, 18f);
                float life = Random.Range(28f, 44f);
                Spawn(PrimitiveType.Cube, c, false, life, (fx, t) =>
                {
                    float f = t * life;
                    fx.go.transform.localPosition = at + new Vector3(v.x * f, v.y * f - 0.09f * f * f, v.z * f);
                    fx.go.transform.localRotation = Quaternion.Euler(spin * f);
                    fx.go.transform.localScale = shape * (t < 0.75f ? 1 : 1 - (t - 0.75f) * 4);
                });
            }
        }

        // Feathers (Peter's tussle with the chicken): white ones knocked loose round `at`, fluttering down, rocking as they go.
        public void Feathers(Vector3 at, int count, float size)
        {
            if (lowFx) count = Mathf.Max(2, count / 2);
            for (int i = 0; i < count; i++)
            {
                var p0 = at + new Vector3(Random.Range(-1f, 1f) * size * 2, Random.Range(-0.5f, 1f) * size, Random.Range(-3f, 1f));
                var v = new Vector2(Random.Range(-1f, 1f), Random.Range(0.3f, 1f)) * size * 0.12f;
                float life = Random.Range(50f, 80f), ph = Random.value * 6.28f;
                var shade = Random.value < 0.3f ? new Color(0.88f, 0.86f, 0.8f) : new Color(0.98f, 0.97f, 0.94f);
                Spawn(PrimitiveType.Cube, shade, false, life, (fx, t) =>
                {
                    float f = t * life, k = Mathf.Exp(-f * 0.08f);
                    var p = p0 + new Vector3(v.x * (1 - k) / 0.08f + Mathf.Sin(ph + f * 0.14f) * size * 0.3f, v.y * (1 - k) / 0.08f - f * size * 0.012f, 0);
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(ph + f * 0.14f) * 50 + 20);
                    fx.go.transform.localScale = new Vector3(size * 0.7f, size * 0.22f, 0.1f) * (t < 0.8f ? 1 : 1 - (t - 0.8f) * 5);
                });
            }
        }

        static readonly Color SnowLit = new Color(0.96f, 0.98f, 1f), SnowShade = new Color(0.7f, 0.8f, 0.92f);

        // A heap of snow coming down (Club Penguin's igloo collapsing): a burst of powder rolling out along the floor, flakes thrown up.
        public void SnowBurst(Vector3 at, float size)
        {
            int n = lowFx ? 10 : 22;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2 + Random.Range(-0.15f, 0.15f);
                var dir = new Vector3(Mathf.Cos(a), Random.Range(0.1f, 0.5f), Mathf.Sin(a) * 0.6f);
                puffs.Add(new PuffBatch.Puff
                {
                    pos = at + dir * size * 0.3f + Vector3.up * size * 0.1f, vel = dir * size * Random.Range(0.02f, 0.04f), drag = 0.93f, rise = size * 0.001f,
                    size = size * Random.Range(0.12f, 0.2f), grow = 1.3f, life = Random.Range(36f, 54f), erodeFrom = 0.3f,
                    lit0 = SnowLit, lit1 = SnowLit, shade0 = SnowShade, shade1 = SnowShade,
                });
            }
            Motes(at + Vector3.up * size * 0.3f, new Vector3(size * 0.6f, size * 0.3f, size * 0.3f), lowFx ? 8 : 18, SnowLit, new Vector3(0, -size * 0.004f, 0), 50, false, size * 0.03f);
        }

        // Wisps of vapour rising off something melting (the snow heap), across `width`: faint, slow, thinning as they go.
        public void MeltWisps(Vector3 at, float width, int n)
        {
            if (lowFx) n = Mathf.Max(1, n / 2);
            for (int i = 0; i < n; i++)
                haze.Add(new PuffBatch.Puff
                {
                    pos = at + new Vector3(Random.Range(-0.5f, 0.5f) * width, Random.Range(0, 3f), Random.Range(-6f, 6f)),
                    vel = new Vector3(Random.Range(-0.03f, 0.03f), 0.12f, 0), drag = 1, size = Random.Range(2.5f, 4.5f), grow = 1.2f,
                    life = Random.Range(50f, 80f), erodeFrom = 0.4f, lit0 = SnowLit, lit1 = SnowLit, shade0 = SnowShade, shade1 = SnowShade, opacity = 0.3f,
                });
        }

        // The glint of an eye lighting up (Freddy's, red): a hot little flash at (x, y), its glow wider round it.
        public void EyeGlint(float x, float y, Color c, float size)
        {
            Flash(x, y, Color.white, size * 0.5f, 6, 0.8f);
            Flash(x, y, c, size, 14, 0.85f);
        }

        // A piece clicking into place (Lego Man's bricks): a small bright ring and a flash at (x, y).
        public void Snap(float x, float y, float size)
        {
            Flash(x, y, Color.white, size, 8, 0.6f);
            Ring(x, y, new Color(1f, 0.95f, 0.7f), size, 12);
        }
            // --- The 2026-11-16 entrances ----------------------------------------------------------------------------------
        static readonly Color StoneLit = new Color(0.62f, 0.6f, 0.56f), StoneShade = new Color(0.4f, 0.39f, 0.37f);

        // The ground breaking up round something rising out of it (Bill's statue): a few clods and grit kicked up, dust.
        public void GroundRumble(float x, float y, float width)
        {
            Debris(x + Random.Range(-1f, 1f) * width, y + 1, lowFx ? 1 : 3, width * 0.08f, 0.5f);
            Dust(x, y, lowFx ? 2 : 4, width * 0.1f);
        }

        // A stone shell shattering off whatever was inside it (Bill's statue): grey chunks flung out every way, a puff of stone dust.
        public void StoneBurst(Vector3 at, float w, float h)
        {
            int n = lowFx ? 12 : 26;
            for (int i = 0; i < n; i++)
            {
                var c = i % 3 == 0 ? StoneShade : StoneLit;
                float s = Mathf.Max(w, h) * Random.Range(0.06f, 0.14f);
                var p0 = at + new Vector3(Random.Range(-0.5f, 0.5f) * w, Random.Range(-0.5f, 0.5f) * h, Random.Range(-4f, 2f));
                var dir = ((Vector2)(p0 - at)).normalized + Random.insideUnitCircle * 0.4f;
                var v = dir * Random.Range(0.8f, 1.8f) + Vector2.up * 0.6f;
                var spin = Random.onUnitSphere * Random.Range(6f, 16f);
                float life = Random.Range(30f, 46f);
                var shape = new Vector3(Random.Range(0.7f, 1.4f), Random.Range(0.5f, 1f), Random.Range(0.6f, 1.1f)) * s;
                Spawn(PrimitiveType.Cube, c, false, life, (fx, t) =>
                {
                    float f = t * life;
                    fx.go.transform.localPosition = p0 + new Vector3(v.x * f, v.y * f - 0.07f * f * f, 0);
                    fx.go.transform.localRotation = Quaternion.Euler(spin * f);
                    fx.go.transform.localScale = shape * (t < 0.75f ? 1 : 1 - (t - 0.75f) * 4);
                });
            }
            SmokeCloud(at, Mathf.Max(w, h) * 0.6f, 0.3f);
            Dust(at.x, at.y - h * 0.5f, lowFx ? 3 : 6, w * 0.15f);
        }

        // Soapy foam bubbling up off the top of a head (Cuphead blowing into his thumb): white bubbles swelling, wobbling up, popping.
        public void HeadFoam(float x, float y, float size)
        {
            int n = lowFx ? 1 : 3;
            for (int i = 0; i < n; i++)
            {
                var p0 = new Vector3(x + Random.Range(-0.4f, 0.4f) * size, y, Random.Range(-3f, 1f));
                float s = size * Random.Range(0.12f, 0.26f), life = Random.Range(16f, 28f), wob = Random.Range(0f, 6.28f);
                var drift = new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.25f, 0.45f)) * size;
                Spawn(PrimitiveType.Sphere, new Color(1f, 1f, 1f, 0.85f), false, life, (fx, t) =>
                {
                    fx.go.transform.localPosition = p0 + new Vector3(drift.x * t + Mathf.Sin(t * 10 + wob) * size * 0.05f, drift.y * t, 0);
                    fx.go.transform.localScale = Vector3.one * s * (0.5f + t * 0.8f) * (t < 0.9f ? 1 : 1.5f);
                    fx.mat.SetColor("_Color", new Color(1f, 1f, 1f, t < 0.9f ? 0.85f : 0));
                });
            }
        }

        // A fart (Eric Cartman): a greenish cloud puffing out behind, a few stink lines wafting up off it.
        public void FartCloud(float x, float y, float dir, float size)
        {
            var green = new Color(0.62f, 0.72f, 0.3f);
            int n = lowFx ? 4 : 8;
            for (int i = 0; i < n; i++)
            {
                var p0 = new Vector3(x, y, Random.Range(-3f, 1f));
                var v = new Vector2(dir * Random.Range(0.5f, 1.1f), Random.Range(-0.15f, 0.35f)) * size;
                float s = size * Random.Range(0.25f, 0.45f), life = Random.Range(40f, 60f);
                Spawn(PrimitiveType.Sphere, green, false, life, (fx, t) =>
                {
                    float k = 1 - Mathf.Exp(-t * 4);
                    fx.go.transform.localPosition = p0 + new Vector3(v.x * k, v.y * k + t * size * 0.2f, 0);
                    fx.go.transform.localScale = Vector3.one * s * (0.4f + k * 1.1f);
                    fx.mat.SetColor("_Color", new Color(green.r, green.g, green.b, 0.55f * (1 - t)));
                });
            }
            for (int i = 0; i < 3; i++)
            {
                float sx = x + dir * size * (0.3f + 0.25f * i), sy = y + size * 0.2f;
                Later(i * 4f, () => StinkWisp(sx, sy));
            }
        }

        // Banknotes thrown up, fluttering down on the wind (Mr. Monopoly): little green notes rocking and spinning as they drift.
        public void CashBills(Vector3 at, int count, float size, float wind)
        {
            if (lowFx) count = Mathf.Max(4, count / 2);
            var note = new Color(0.55f, 0.78f, 0.45f);
            for (int i = 0; i < count; i++)
            {
                var p0 = at + new Vector3(Random.Range(-1f, 1f) * size, Random.Range(-0.5f, 0.5f) * size, Random.Range(-6f, 3f));
                var v = new Vector2(Random.Range(-1f, 1f) * 0.5f, Random.Range(0.4f, 1.2f)) * size * 0.25f;
                float life = Random.Range(90f, 140f), ph = Random.value * 6.28f, rate = Random.Range(0.08f, 0.16f);
                var shade = Random.value < 0.35f ? new Color(0.45f, 0.68f, 0.38f) : note;
                Spawn(PrimitiveType.Cube, shade, false, life, (fx, t) =>
                {
                    float f = t * life, k = Mathf.Exp(-f * 0.06f);
                    var p = p0 + new Vector3(v.x * (1 - k) / 0.06f + wind * f + Mathf.Sin(ph + f * rate) * size * 0.4f,
                                             v.y * (1 - k) / 0.06f - f * size * 0.012f, 0);
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localRotation = Quaternion.Euler(Mathf.Sin(ph + f * rate * 1.3f) * 70, f * 3 + ph * 57, Mathf.Sin(ph + f * rate) * 40);
                    fx.go.transform.localScale = new Vector3(size * 0.5f, size * 0.24f, 0.08f) * (t < 0.85f ? 1 : 1 - (t - 0.85f) * 6.6f);
                });
            }
        }
            // Rick's portal held open for an entrance (his victory's: Portal.shader), its middle at p, s times his usual one.
        public void EntrancePortal(Vector3 p, float s, float seconds) => VicPortal(p, s, seconds);
    }
}
