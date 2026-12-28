// Elemental effects (EffectsView's part): fire, acid, frost and energy, built from flame tongues, toon fire and smoke,
// embers, droplets, ice crystals, frost flecks and sparks of different sizes and colours instead of round blobs.
//   * what a shot sheds as it flies (ProjectilesView calls these every frame or so: FireTrail, AcidTrail, FrostTrail,
//     EnergyTrail) and how it bursts when it hits or runs out (FireBurst, AcidSplat, IceBurst, EnergyBurst)
//   * the pieces: FlameTongue, Embers, Droplets, IceShards, IceFleck, IceGlint (also Fire, Frozone's crystals, ...)
// Low performance (lowFx): the trails, embers, flecks and shards are skipped and the bursts are a plain pop (Burst).
// Presentation only: it never touches the simulation.
using UnityEngine;
using Random = UnityEngine.Random;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        static readonly Color FlameRed = new Color(1f, 0.26f, 0.05f), FlameGold = new Color(1f, 0.8f, 0.25f), EmberDark = new Color(0.55f, 0.08f, 0.02f);
        static readonly Color AcidGreen = new Color(0.45f, 0.95f, 0.18f), AcidDark = new Color(0.14f, 0.5f, 0.06f), AcidPale = new Color(0.86f, 1f, 0.62f);
        static readonly Color FrostPale = new Color(0.9f, 0.97f, 1f), FrostShade = new Color(0.62f, 0.8f, 0.96f);
        static readonly Color IceTint = new Color(0.82f, 0.95f, 1f, 0.85f);

        // --- Fire -------------------------------------------------------------------------------------------------
        // A tongue of flame at (x, y), its round head toward `heading` (radians; its tail licks back the other way),
        // flickering as it drifts and shrinking away. Additive: overlapping tongues burn brighter.
        void FlameTongue(float x, float y, float heading, float size, Color c, float life, Vector2 drift, float z = -3)
        {
            float phase = Random.value * 10, deg = heading * Mathf.Rad2Deg;
            MeshFx(ElementMeshes.Flame(), c, true, life, (fx, t) =>
            {
                float f = t * life;
                float flick = 1 + 0.2f * Mathf.Sin(phase + f * 1.9f) + 0.1f * Mathf.Sin(phase * 2 + f * 3.3f);
                float s = size * (t < 0.15f ? 0.55f + 3f * t : 1 - (t - 0.15f) * 0.8f);
                fx.go.transform.localPosition = new Vector3(x + drift.x * f, y + drift.y * f, z);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, deg + Mathf.Sin(phase + f * 0.8f) * 9);
                fx.go.transform.localScale = new Vector3(s * flick, s * (1.6f - 0.6f * flick), 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t));
            }, vertexColors: true);
        }

        // Embers: tiny hot sparks floating off along `drift` (units a frame), wavering, cooling from gold to dark red.
        public void Embers(float x, float y, Vector2 drift, int n, float size)
        {
            if (lowFx) return; // (Low performance: none)
            for (int i = 0; i < n; i++)
            {
                var c = Color.Lerp(FireHot, FlameGold, Random.value);
                var v = drift + Random.insideUnitCircle * 0.5f;
                var p = new Vector3(x + Random.Range(-1f, 1f) * size, y + Random.Range(-1f, 1f) * size, -3.2f);
                float s = size * Random.Range(0.35f, 0.8f), life = Random.Range(16f, 30f), phase = Random.value * 9, spin = Random.Range(-12f, 12f);
                Spawn(PrimitiveType.Cube, c, true, life, (fx, t) =>
                {
                    float f = t * life;
                    p += new Vector3(v.x + Mathf.Sin(phase + f * 0.4f) * 0.15f, v.y + 0.03f, 0) * 0.6f;
                    fx.go.transform.localPosition = p;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, 45 + spin * f);
                    float tw = 0.7f + 0.3f * Mathf.Sin(phase + f * 1.3f);
                    fx.go.transform.localScale = new Vector3(s, s, 0.3f) * tw * (1 - t * 0.6f);
                    var col = Color.Lerp(c, t < 0.5f ? FlameRed : EmberDark, t);
                    fx.mat.SetColor("_Color", new Color(col.r, col.g, col.b, 1 - t * t));
                });
            }
        }

        // A puff of toon fire, hot yellow-white cooling to red, and sometimes an ember: what a fireball leaves behind it
        // each frame (vel: the shot's, units a frame; r its size).
        public void FireTrail(float x, float y, Vector2 vel, float r)
        {
            if (lowFx) return; // (Low performance: none)
            var back = vel.sqrMagnitude > 1e-4f ? -vel.normalized : Vector2.zero;
            var jit = Random.insideUnitCircle * r * 0.35f;
            puffs.Add(new PuffBatch.Puff
            {
                pos = new Vector3(x + back.x * r * 0.7f + jit.x, y + back.y * r * 0.7f + jit.y, -1.5f + Random.Range(-1f, 1f)),
                vel = (Vector3)(back * 0.35f + vel * 0.15f), drag = 0.88f, rise = r * 0.012f,
                size = r * Random.Range(0.32f, 0.55f), grow = 0.5f,
                life = Random.Range(9f, 14f), erodeFrom = 0.15f, cool = 0.75f,
                lit0 = FireHot, lit1 = new Color(1f, 0.42f, 0.1f), shade0 = FireOrange, shade1 = new Color(0.6f, 0.14f, 0.04f),
                spin = Random.Range(-0.06f, 0.06f),
            });
            if (Random.value < 0.4f) Embers(x + back.x * r, y + back.y * r, back * 0.6f + Vector2.up * 0.2f, 1, r * 0.22f);
            if (Random.value < 0.12f) // a wisp of dark smoke coming off the tail
                puffs.Add(new PuffBatch.Puff
                {
                    pos = new Vector3(x + back.x * r * 1.8f, y + back.y * r * 1.8f + r * 0.3f, 1),
                    vel = (Vector3)(back * 0.15f), drag = 0.9f, rise = r * 0.02f,
                    size = r * Random.Range(0.2f, 0.32f), grow = 1.2f, life = Random.Range(16f, 22f), erodeFrom = 0.3f,
                    lit0 = SootLit, lit1 = SootLit, shade0 = SootShade, shade1 = SootShade,
                });
        }

        // A fireball bursting: tongues of flame flaring out all round, a ball of toon fire, embers and a little smoke.
        public void FireBurst(float x, float y, float r)
        {
            if (lowFx) { Burst(x, y, FireOrange, r); return; } // (Low performance: a plain pop)
            Flash(x, y, FireOrange, r * 1.4f, 9, 0.7f);
            Fireball(x, y, r * 1.2f);
            for (int i = 0; i < 7; i++)
            {
                float a = (i + Random.Range(-0.3f, 0.3f)) * Mathf.PI * 2 / 7;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                FlameTongue(x + d.x * r * 0.3f, y + d.y * r * 0.3f, a, r * Random.Range(0.35f, 0.55f), i % 2 == 0 ? FlameGold : FireOrange, Random.Range(12f, 17f), d * r * 0.05f);
            }
            Embers(x, y, Vector2.up * 0.5f, 6, r * 0.25f);
            for (int i = 0; i < 6; i++) Embers(x, y, Random.insideUnitCircle.normalized * Random.Range(1f, 2f), 1, r * 0.2f);
            Later(4, () => Soot(x, y + r * 0.3f, r * 0.6f));
        }

        // --- Acid / goo -------------------------------------------------------------------------------------------
        // Drops flung out from (x, y) around `dir` (spread: radians either side), falling, stretched along their flight.
        public void Droplets(float x, float y, Color c, int n, Vector2 dir, float spread, float speed, float size, float life, float gravity = 0.14f)
        {
            float a0 = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < n; i++)
            {
                float a = a0 + Random.Range(-spread, spread), sp = speed * Random.Range(0.45f, 1.1f);
                var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp;
                var p0 = new Vector3(x, y, -3 + Random.Range(-1f, 1f));
                float s = size * Random.Range(0.55f, 1.2f), lf = life * Random.Range(0.7f, 1.15f);
                var col = Color.Lerp(c, Color.white, Random.value * 0.15f);
                Spawn(PrimitiveType.Sphere, col, false, lf, (fx, t) =>
                {
                    float f = t * lf;
                    var vel = new Vector2(v.x, v.y - gravity * f);
                    fx.go.transform.localPosition = p0 + new Vector3(v.x * f, v.y * f - 0.5f * gravity * f * f, 0);
                    if (vel.sqrMagnitude > 1e-6f) fx.go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, vel);
                    float stretch = 1 + Mathf.Min(1.8f, vel.magnitude * 0.45f), k = t < 0.75f ? 1 : 1 - (t - 0.75f) * 4;
                    fx.go.transform.localScale = new Vector3(s, s * stretch, s) * Mathf.Max(0.05f, k);
                    fx.mat.SetColor("_Color", new Color(col.r, col.g, col.b, 0.95f));
                });
            }
        }

        // A little bubble on the goo swelling and popping (a ring that widens and is gone).
        void Bubble(float x, float y, float size, Color c)
        {
            MeshFx(RingMesh(), c, false, 10, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(x, y + t * size, -3.3f);
                fx.go.transform.localScale = Vector3.one * size * (0.3f + 0.7f * Mathf.Sqrt(t));
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, t < 0.8f ? 0.9f : (1 - t) * 4.5f));
            });
        }

        // A wisp of sickly green vapour fizzing up off the acid.
        void AcidFume(float x, float y, float size)
        {
            haze.Add(new PuffBatch.Puff
            {
                pos = new Vector3(x, y, -2), vel = new Vector3(Random.Range(-0.1f, 0.1f), 0.12f, 0), drag = 0.95f, rise = 0.04f,
                size = size * Random.Range(0.7f, 1.1f), grow = 1.4f, life = Random.Range(18f, 26f), erodeFrom = 0.25f,
                lit0 = AcidPale, lit1 = AcidPale, shade0 = AcidGreen, shade1 = AcidGreen, opacity = 0.55f,
            });
        }

        // What a ball of acid leaves as it flies: drips falling off it, bubbles popping on it, a fizz of vapour.
        public void AcidTrail(float x, float y, Vector2 vel, float r)
        {
            if (lowFx) return; // (Low performance: none)
            if (Random.value < 0.3f) Droplets(x + Random.Range(-0.5f, 0.5f) * r, y - r * 0.6f, AcidGreen, 1, new Vector2(-vel.x * 0.3f, -1), 0.4f, 0.4f, r * 0.28f, 24, 0.12f);
            if (Random.value < 0.2f) { var b = Random.insideUnitCircle * r * 0.8f; Bubble(x + b.x, y + b.y, r * Random.Range(0.18f, 0.3f), AcidPale); }
            if (Random.value < 0.15f) AcidFume(x - vel.x * 2, y - vel.y * 2, r * 0.45f);
        }

        // The acid splattering: goo flung out and dripping down, a flat splat on whatever it hit, bubbles and a hiss of fumes.
        public void AcidSplat(float x, float y, float r)
        {
            if (lowFx) { Burst(x, y, AcidGreen, r); return; } // (Low performance: a plain pop)
            Flash(x, y, AcidGreen, r * 1.2f, 8, 0.45f);
            Droplets(x, y, AcidGreen, 14, Vector2.up, Mathf.PI * 0.85f, 2.2f, r * 0.32f, 30);
            Droplets(x, y, AcidDark, 6, Vector2.up, Mathf.PI * 0.6f, 1.6f, r * 0.4f, 28);
            Droplets(x, y, AcidPale, 6, Vector2.up, Mathf.PI, 3f, r * 0.18f, 18);
            StarBurst(x, y, AcidGreen, r * 1.3f, 8);
            for (int i = 0; i < 5; i++)
            {
                var b = Random.insideUnitCircle * r;
                Later(Random.Range(0f, 14f), () => Bubble(x + b.x, y + b.y, r * Random.Range(0.25f, 0.4f), AcidPale));
            }
            for (int i = 0; i < 4; i++) AcidFume(x + Random.Range(-1f, 1f) * r, y + Random.Range(0f, 0.6f) * r, r * 0.6f);
        }

        // --- Frost / ice ------------------------------------------------------------------------------------------
        // A fleck of frost: a tiny twinkling four-point star drifting along `vel` and slowing.
        public void IceFleck(float x, float y, Vector2 vel, float size, float life = 18)
        {
            if (lowFx) return; // (Low performance: none)
            float phase = Random.value * 9, spin = Random.Range(-8f, 8f);
            var c = Random.value < 0.5f ? Color.white : FrostPale;
            MeshFx(StarMesh(), c, true, life, (fx, t) =>
            {
                float f = t * life;
                fx.go.transform.localPosition = new Vector3(x + vel.x * f * (1 - t * 0.5f), y + vel.y * f * (1 - t * 0.5f) - 0.01f * f * f, -3.4f);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, spin * f);
                fx.go.transform.localScale = Vector3.one * size * (0.6f + 0.4f * Mathf.Sin(phase + f * 0.9f)) * (t < 0.1f ? t * 10 : 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 1 - t * t));
            });
        }

        // A glint on the ice: a sharp white star flaring and gone.
        public void IceGlint(float x, float y, float size)
        {
            float rot = Random.Range(0f, 45f);
            MeshFx(StarMesh(), Color.white, true, 14, (fx, t) =>
            {
                float k = Mathf.Sin(t * Mathf.PI);
                fx.go.transform.localPosition = new Vector3(x, y, -9);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, rot + t * 50);
                fx.go.transform.localScale = new Vector3(size * k, size * k * 1.4f, 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, k));
            });
        }

        // A puff of frosty vapour (see-through).
        void FrostPuff(float x, float y, Vector3 vel, float size, float life, float opacity)
        {
            haze.Add(new PuffBatch.Puff
            {
                pos = new Vector3(x, y, -2), vel = vel, drag = 0.92f, rise = 0.01f,
                size = size, grow = 1.3f, life = life, erodeFrom = 0.3f,
                lit0 = FrostPale, lit1 = FrostPale, shade0 = FrostShade, shade1 = FrostShade, opacity = opacity,
            });
        }

        // A dense puff of frost (Frozone's mist): solid white, faintly blue in its shadows, its edges breaking up like foam.
        static readonly Color FoamShade = new Color(0.8f, 0.9f, 0.99f);
        void FoamPuff(float x, float y, Vector3 vel, float size, float life)
        {
            puffs.Add(new PuffBatch.Puff
            {
                pos = new Vector3(x, y, -2.2f + Random.Range(-0.5f, 0.5f)), vel = vel, drag = 0.9f, rise = 0.012f,
                size = size * Random.Range(0.8f, 1.15f), grow = 1.45f, life = life * Random.Range(0.85f, 1.15f), erodeFrom = 0.5f,
                lit0 = Color.white, lit1 = Color.white, shade0 = FoamShade, shade1 = FoamShade, spin = Random.Range(-0.03f, 0.03f),
            });
        }

        // What an ice shot leaves as it flies: a thin frosty vapour and twinkling flecks.
        public void FrostTrail(float x, float y, Vector2 vel, float r)
        {
            if (lowFx) return; // (Low performance: none)
            var back = vel.sqrMagnitude > 1e-4f ? -vel.normalized : Vector2.zero;
            if (Random.value < 0.5f) FrostPuff(x + back.x * r, y + back.y * r, (Vector3)(back * 0.2f), r * Random.Range(0.4f, 0.7f), Random.Range(12f, 18f), 0.45f);
            if (Random.value < 0.6f)
            {
                var j = Random.insideUnitCircle * r * 0.6f;
                IceFleck(x + back.x * r * 0.8f + j.x, y + back.y * r * 0.8f + j.y, back * 0.25f + Random.insideUnitCircle * 0.15f, r * Random.Range(0.25f, 0.5f));
            }
        }

        // Shards of ice (the crystal) flung out from (x, y) around dir, tumbling, falling and shrinking away.
        // (tints: other colours than ice: Cairn's crystal.)
        public void IceShards(float x, float y, int n, Vector2 dir, float spread, float speed, float size, float life = 28, Color[] tints = null)
        {
            if (lowFx) return; // (Low performance: none)
            float a0 = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < n; i++)
            {
                float a = a0 + Random.Range(-spread, spread), sp = speed * Random.Range(0.5f, 1.1f);
                var v = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * sp;
                var p0 = new Vector3(x, y, -2.5f + Random.Range(-2f, 2f));
                float len = size * Random.Range(0.6f, 1.3f), thick = len * Random.Range(0.3f, 0.45f), lf = life * Random.Range(0.75f, 1.15f);
                var spin = Random.rotation;
                var axis = Random.onUnitSphere * Random.Range(8f, 20f);
                MeshFx(ElementMeshes.Crystal(), tints != null ? tints[i % tints.Length] : i % 3 == 0 ? new Color(0.68f, 0.88f, 1f, 0.9f) : IceTint, false, lf, (fx, t) =>
                {
                    float f = t * lf;
                    fx.go.transform.localPosition = p0 + v * f + new Vector3(0, -0.07f * f * f, 0);
                    fx.go.transform.localRotation = spin * Quaternion.Euler(axis * f);
                    float k = t < 0.7f ? 1 : 1 - (t - 0.7f) / 0.3f;
                    fx.go.transform.localScale = new Vector3(thick, len, thick) * Mathf.Max(0.02f, k);
                }, ice: true);
            }
        }

        // An ice shot breaking: shards of crystal flying apart, a puff of frost, flecks and a white glint.
        public void IceBurst(float x, float y, float r)
        {
            if (lowFx) { Burst(x, y, IceBlue, r); return; } // (Low performance: a plain pop)
            IceShards(x, y, 7, Vector2.up, Mathf.PI, 1.6f, r * 0.9f, 26);
            for (int i = 0; i < 3; i++) FrostPuff(x + Random.Range(-1f, 1f) * r * 0.5f, y + Random.Range(-1f, 1f) * r * 0.5f, Random.insideUnitCircle * 0.2f, r * 0.8f, 20, 0.55f);
            for (int i = 0; i < 6; i++) IceFleck(x, y, Random.insideUnitCircle * 0.9f, r * Random.Range(0.3f, 0.55f), 20);
            StarBurst(x, y, FrostPale, r * 1.5f, 8);
            IceGlint(x, y, r * 1.1f);
        }

        // --- Energy -----------------------------------------------------------------------------------------------
        // What an energy shot sheds: little sparks crackling off behind it.
        public void EnergyTrail(float x, float y, Vector2 vel, Color c, float r)
        {
            if (lowFx) return; // (Low performance: none)
            var back = vel.sqrMagnitude > 1e-4f ? -vel.normalized : Random.insideUnitCircle.normalized;
            if (Random.value < 0.5f) DirSparks(x + back.x * r * 0.5f, y + back.y * r * 0.5f, Random.value < 0.4f ? Color.white : c, 1, 1.2f, back, 0.7f, 10);
            if (Random.value < 0.3f) IceFleck(x + back.x * r, y + back.y * r, back * 0.3f, r * 0.3f, 12); // a white twinkle
        }

        // An energy shot bursting: a sharp star in its colour with a white heart, a ring and sparks.
        public void EnergyBurst(float x, float y, Color c, float r)
        {
            if (lowFx) { Burst(x, y, c, r); return; } // (Low performance: a plain pop)
            Flash(x, y, c, r * 1.3f, 9, 0.7f);
            StarBurst(x, y, c, r * 1.8f, 8);
            StarBurst(x, y, Color.white, r * 0.9f, 6, -3.3f);
            Ring(x, y, c, r * 1.2f, 12);
            Sparks(x, y, c, 8, 1.8f, 14);
            Sparks(x, y, Color.white, 4, 2.4f, 10);
        }
    }
}
