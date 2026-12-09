using BrawlCircuit.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BrawlCircuit.View
{
    // Generic effect helpers shared by moves, victories and entrances.
    public partial class EffectsView
    {
        static readonly Color FxGreen = new Color(0.45f, 0.95f, 0.35f), FxGreenSmoke = new Color(0.62f, 0.86f, 0.55f);
        static readonly Color StinkLine = new Color(0.62f, 0.78f, 0.3f), SpeedBlue = new Color(0.35f, 0.85f, 1f);
        static readonly Color Sand = new Color(0.78f, 0.66f, 0.44f), Gold = new Color(1f, 0.82f, 0.25f), BootFlame = new Color(1f, 0.82f, 0.45f);
        static readonly Color BrickRed = new Color(0.7f, 0.27f, 0.18f), BrickDark = new Color(0.52f, 0.2f, 0.14f), Mortar = new Color(0.68f, 0.64f, 0.58f);
        static readonly Color[] CandyColours =
        {
            new Color(0.85f, 0.1f, 0.12f), new Color(0.95f, 0.76f, 0.05f), new Color(0.12f, 0.42f, 0.88f),
            new Color(0.18f, 0.7f, 0.29f), new Color(0.94f, 0.47f, 0.09f), new Color(0.42f, 0.25f, 0.15f),
        };

        static Color PaintShade(Color c)
        {
            Color.RGBToHSV(c, out var h, out var s, out var v);
            return Color.HSVToRGB(h, Mathf.Min(1, s * 1.15f + 0.1f), v * 0.72f);
        }

        // A change of shape: a quick flash in a puff of smoke as big as the bigger body (white: white flash and smoke).
        public void MorphPuff(float x, float y, float size, bool white = false)
        {
            var flash = white ? Color.white : FxGreen;
            var smoke = white ? new Color(0.97f, 0.97f, 0.97f) : FxGreenSmoke;
            Flash(x, y, flash, size * 0.45f, 10);
            Sparks(x, y, white ? new Color(0.92f, 0.92f, 0.95f) : FxGreen, lowFx ? 6 : 12, 1.6f, 16);
            int n = lowFx ? 4 : 8;
            for (int i = 0; i < n; i++)
            {
                var off = new Vector3(Random.Range(-0.35f, 0.35f) * size, Random.Range(-0.35f, 0.35f) * size, Random.Range(-3f, 2f));
                float s0 = size * Random.Range(0.18f, 0.28f), life = Random.Range(16f, 22f);
                var p0 = new Vector3(x, y, -2) + off * 0.5f;
                Spawn(PrimitiveType.Sphere, smoke, false, life, (fx, t) =>
                {
                    fx.go.transform.localPosition = p0 + off * t * 0.6f + new Vector3(0, t * 3, 0);
                    fx.go.transform.localScale = Vector3.one * s0 * (0.6f + t * 0.8f);
                    fx.mat.SetColor("_Color", new Color(smoke.r, smoke.g, smoke.b, 0.8f * (1 - t * t)));
                });
            }
        }
        // Moving fast: a short streak where the fighter just was (every few frames).
        public void SpeedTrail(float x, float y, float vx, float h)
        {
            if (lowFx) return;
            Streak(x, y + h * Random.Range(0.3f, 0.7f), new Vector2(-Mathf.Sign(vx), 0), Mathf.Min(40, Mathf.Abs(vx) * 7), 1.2f, SpeedBlue, 8);
        }
        // A wisp curling up off a cloud: a short wavy streak drifting up and fading.
        public void StinkWisp(float x, float y)
        {
            float ph = Random.Range(0f, 6.28f), life = Random.Range(22f, 30f);
            var p0 = new Vector3(x, y, -2.5f);
            Spawn(PrimitiveType.Cube, StinkLine, false, life, (fx, t) =>
            {
                fx.go.transform.localPosition = p0 + new Vector3(Mathf.Sin(ph + t * 9) * 2.2f, t * 14, 0);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(ph + t * 9) * 35);
                fx.go.transform.localScale = new Vector3(0.7f, 4.5f * (0.6f + t * 0.5f), 0.4f);
                fx.mat.SetColor("_Color", new Color(StinkLine.r, StinkLine.g, StinkLine.b, 0.75f * Mathf.Sin(Mathf.PI * t)));
            });
        }
        // A cloud of dust billowing out and hanging a while: sandy puffs, growing and thinning.
        void DustCloud(float x, float y, float r)
        {
            for (int i = 0; i < 14; i++)
            {
                var off = new Vector3(UnityEngine.Random.Range(-1f, 1f) * r * 0.7f, UnityEngine.Random.Range(-0.4f, 1f) * r * 0.6f, UnityEngine.Random.Range(-4f, 3f));
                float s0 = r * UnityEngine.Random.Range(0.3f, 0.55f), life = UnityEngine.Random.Range(34f, 46f);
                var c = Color.Lerp(Sand, new Color(0.6f, 0.5f, 0.35f), UnityEngine.Random.value);
                var p0 = new Vector3(x, y, 0) + off * 0.3f;
                Spawn(PrimitiveType.Sphere, c, false, life, (fx, t) =>
                {
                    fx.go.transform.localPosition = p0 + off * Mathf.Sqrt(t) * 0.9f + new Vector3(0, t * 4, 0);
                    fx.go.transform.localScale = Vector3.one * s0 * (1 + t * 1.2f);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.85f * (1 - t * t)));
                });
            }
        }
        // Candies thrown out along dir: squashed spheres in bright colours, arcing and dropping.
        void Candies(float x, float y, Vector2 dir, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                var c = CandyColours[Random.Range(0, CandyColours.Length)];
                var v = (dir + Random.insideUnitCircle * 0.6f).normalized * speed * Random.Range(0.6f, 1.2f) + Vector2.up * 0.8f;
                var p0 = new Vector3(x, y, Random.Range(-3f, 2f));
                var spin = Random.onUnitSphere * Random.Range(10f, 25f);
                float life = Random.Range(26f, 40f);
                Spawn(PrimitiveType.Sphere, c, false, life, (fx, t) =>
                {
                    float f = t * life;
                    fx.go.transform.localPosition = p0 + new Vector3(v.x * f, v.y * f - 0.09f * f * f, 0);
                    fx.go.transform.localRotation = Quaternion.Euler(spin * f);
                    fx.go.transform.localScale = new Vector3(2.4f, 1.2f, 2.4f) * (t < 0.8f ? 1 : 1 - (t - 0.8f) * 5);
                });
            }
        }
        // Gold glints rising off a point.
        void GoldGlints(float x, float y, int count, float spread)
        {
            for (int i = 0; i < count; i++)
                StarBurst(x + UnityEngine.Random.Range(-spread, spread), y + UnityEngine.Random.Range(-spread * 0.5f, spread), Gold, 3, 18);
            Sparks(x, y, Gold, count, 1.1f, 16);
        }
        // A thruster burst along dir: a white-hot flame, smoke pushed out behind it.
        void ThrusterFlame(float x, float y, Vector2 dir, float size)
        {
            Flash(x, y, BootFlame, size * 0.6f, 6);
            for (int i = 0; i < 3; i++) Streak(x, y, (dir + Random.insideUnitCircle * 0.2f).normalized, size * Random.Range(1.2f, 2f), size * 0.18f, BootFlame, 7);
            Smoke(x + dir.x * size, y + dir.y * size, size * 0.4f);
        }
        // Chunks of brick and mortar thrown out from a point, tumbling, shrinking away at the end.
        public void BrickChunks(float x, float y, int count, float size, float speed, float up = 1f, float side = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                var c = i % 4 == 3 ? Mortar : (i % 2 == 0 ? BrickRed : BrickDark);
                float s = size * UnityEngine.Random.Range(0.5f, 1.1f);
                var v = new Vector2(UnityEngine.Random.Range(-1f, 1f) + side, UnityEngine.Random.Range(0.4f, 1.3f) * up) * speed;
                var spin = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(6f, 16f);
                var p0 = new Vector3(x, y, UnityEngine.Random.Range(-4f, 2f));
                float life = UnityEngine.Random.Range(26f, 40f);
                var shape = new Vector3(1.6f, 0.8f, 0.9f) * s;
                Spawn(PrimitiveType.Cube, c, false, life, (fx, t) =>
                {
                    float f = t * life;
                    fx.go.transform.localPosition = p0 + new Vector3(v.x * f, v.y * f - 0.09f * f * f, 0);
                    fx.go.transform.localRotation = Quaternion.Euler(spin * f);
                    fx.go.transform.localScale = shape * (t < 0.75f ? 1 : 1 - (t - 0.75f) * 4);
                });
            }
        }
        // The floor cracking: dark jagged lines radiating along the floor, lingering, then fading.
        void FloorCrack(float x, float y, float size)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = -0.5f + (i % 2 == 0 ? -1 : 1) * UnityEngine.Random.Range(0.05f, 0.45f);
                float len = size * UnityEngine.Random.Range(0.5f, 1f), dir = i % 2 == 0 ? -1 : 1;
                var mid = new Vector3(x + dir * len * 0.5f, y + 0.25f, UnityEngine.Random.Range(-6f, 6f));
                float ang = UnityEngine.Random.Range(-12f, 12f);
                Spawn(PrimitiveType.Cube, new Color(0.16f, 0.12f, 0.1f), false, 90, (fx, t) =>
                {
                    float grow = Mathf.Min(1, t * 12);
                    fx.go.transform.localPosition = mid;
                    fx.go.transform.localRotation = Quaternion.Euler(0, ang, 0);
                    fx.go.transform.localScale = new Vector3(len * grow, 0.3f, 0.6f);
                    fx.mat.SetColor("_Color", new Color(0.16f, 0.12f, 0.1f, t < 0.7f ? 1 : 1 - (t - 0.7f) / 0.3f));
                });
            }
            BrickChunks(x, y, 10, 1.6f, 0.9f, 1.2f);
            Dust(x, y, 10, 18);
        }
        // One puff of paint: its colour lit, a deeper shade in shadow. hot: how much whiter it starts; halo: a soft glow round it.
        void PaintCloud(Vector3 pos, Vector3 vel, Color c, float size, float grow, float life, float drag = 0.88f, bool halo = false, float hot = 0)
        {
            var lit = Color.Lerp(c, Color.white, 0.12f);
            var shade = PaintShade(c);
            puffs.Add(new PuffBatch.Puff
            {
                pos = pos, vel = vel, drag = drag, size = size, grow = grow, life = life, erodeFrom = 0.3f,
                lit0 = Color.Lerp(lit, Color.white, hot), lit1 = lit, cool = 0.35f, shade0 = shade, shade1 = shade,
                spin = Random.Range(-0.04f, 0.04f),
            });
            if (!halo) return;
            var glow = Color.Lerp(c, Color.white, 0.35f);
            haze.Add(new PuffBatch.Puff
            {
                pos = pos + new Vector3(0, 0, 1.5f), vel = vel, drag = drag, size = size * 1.5f, grow = grow, life = life * 0.8f, erodeFrom = 0.2f,
                lit0 = glow, lit1 = glow, shade0 = lit, shade1 = lit, opacity = 0.35f,
            });
        }
    }
}
