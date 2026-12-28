// The victory screen's effects (EffectsView's seventh part), for VictorySequence: one entry point, VictoryFx, by kind name
// (the "fx" of an event or emitter in data/victories.json). Built from the match's own pieces (dust, smoke, sparks, stars,
// portals, ice, bills, paint) plus a few of the screen's own: confetti that flutters down, snow, petals, a spotlight cone,
// a scanner line, a warning-light sweep, an orbit of the four elements, a construction outline.
// Positions are the results stage's (game units); size: the fighter's height over 45 (a 45-tall fighter: 1). Behind the
// fighter is +z, in front -z. Presentation only.
using UnityEngine;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        public static readonly string[] VictoryKinds =
        {
            "dust", "dustCloud", "dustDrift", "sparkle", "sparkles", "confetti", "candy", "burst", "goldBurst", "smoke", "puff",
            "flash", "ring", "portal", "chi", "streaks", "ice", "iceTrail", "vapor", "snow", "petals", "bills", "gold", "soul", "spark",
            "glow", "jet", "scan", "sweep", "spot", "stars", "graffiti", "boardSparks", "orbit", "outline", "mist", "bricks", "crack",
            "clicks", "eyeGlow", "explosion", "mushroom", "bubbles", "spray", "splash", "geyser",
        };

        static readonly Color VicGold = new Color(1f, 0.82f, 0.3f), VicPale = new Color(0.85f, 0.95f, 1f);

        // A blow in a cutscene: the match's own hit mark, sized to the one it lands on, with a flash and sparks. k: 0..1 how hard.
        public void SceneBlow(Vector3 p, float degrees, float body, float k)
        {
            var d = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
            Flash(p.x, p.y, Color.white, body * (0.25f + 0.3f * k), 6, 0.8f);
            BluntMark(p.x, p.y, d, d, body * 0.95f, k, 4 + 6 * k, SmashPalette("default", k > 0.7f ? MarkLook.Smash : MarkLook.Plain), k > 0.7f, k > 0.35f, false, false);
            BurstSparks(p.x, p.y, VicGold, lowFx ? 4 : 6 + (int)(8 * k), body * (0.05f + 0.05f * k), d, 0.5f, 16, body * 0.022f);
        }

        // One victory effect at p. c: its colour (white: the effect's own), s: the fighter's scale, n: how many (0: the
        // usual), dur: seconds, for the ones that last (a portal, a spotlight, a scan).
        public void VictoryFx(string kind, Vector3 p, Color c, float s, int n = 0, float dur = 0.6f)
        {
            bool own = c == Color.white;
            float x = p.x, y = p.y;
            switch (kind)
            {
                case "dust": // a puff of floor dust each side (an impact, a landing)
                    FootPuffs(x, y, 0.6f * s, n > 0 ? n : 3, 3.2f * s, 4 * s);
                    FootPuffs(x, y, -0.6f * s, n > 0 ? n : 3, 3.2f * s, 4 * s);
                    break;
                case "dustCloud":
                    DustCloud(x, y, 9 * s);
                    break;
                case "dustHaze": // a thin cloud of plaster dust hanging where something gave way (n puffs, anywhere in depth), slowly spreading
                    for (int i = 0; i < (n > 0 ? n : 8); i++)
                    {
                        var off = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.8f, 1f), Random.Range(-0.6f, 1f));
                        var lit = own ? new Color(0.86f, 0.83f, 0.77f) : c;
                        haze.Add(new PuffBatch.Puff
                        {
                            pos = p + off * 9 * s, vel = off * 0.32f * s, drag = 0.95f, rise = 0.012f * s,
                            size = Random.Range(4f, 7.5f) * s, grow = 1.5f, life = Random.Range(50f, 85f), erodeFrom = 0.1f, opacity = 0.2f,
                            lit0 = lit, lit1 = lit, shade0 = lit * 0.86f, shade1 = lit * 0.86f, spin = Random.Range(-0.01f, 0.01f),
                        });
                    }
                    break;
                case "dustDrift": // faint warm dust drifting past in the light
                    for (int i = 0; i < (n > 0 ? n : 1); i++)
                    {
                        var at = p + new Vector3(Random.Range(-14f, 14f), Random.Range(0f, 40f), Random.Range(2f, 10f)) * s;
                        var col = own ? new Color(1f, 0.85f, 0.6f) : c;
                        float drift = Random.Range(0.08f, 0.2f) * s, sz = Random.Range(0.4f, 0.9f) * s, life = Random.Range(90f, 140f);
                        Spawn(PrimitiveType.Sphere, col, true, life, (fx, t) =>
                        {
                            fx.go.transform.localPosition = at + new Vector3(drift * t * life, Mathf.Sin(t * 6) * 1.5f * s, 0);
                            fx.go.transform.localScale = Vector3.one * sz;
                            fx.mat.SetColor("_Color", new Color(col.r, col.g, col.b, 0.35f * Mathf.Sin(t * Mathf.PI)));
                        });
                    }
                    break;
                case "sparkle": // one star glint (a tooth, a visor, a thumbs-up)
                    Twinkle(x, y, 5 * s, own ? Color.white : c, 16, Random.Range(0f, 45f), p.z - 3.4f);
                    break;
                case "sparkles":
                    for (int i = 0; i < (n > 0 ? n : 6); i++)
                        Twinkle(x + Random.Range(-10f, 10f) * s, y + Random.Range(-6f, 12f) * s, Random.Range(2.5f, 4.5f) * s, own ? VicGold : c, Random.Range(14f, 24f));
                    break;
                case "confetti": // paper bits thrown up, fluttering down (own: every colour; else that colour and white)
                    ThrowConfetti(p, own ? null : (Color?)c, n > 0 ? n : 26, s);
                    break;
                case "candy": // the M&M's: candies thrown up all round
                    Candies(x, y, Vector2.up, n > 0 ? n : 14, 1.3f * s);
                    break;
                case "burst": // a starburst in its colour and gold, sparks out
                    StarBurst(x, y, own ? VicGold : c, 14 * s, 18);
                    BurstSparks(x, y, own ? VicGold : c, n > 0 ? n : 10, 2.4f * s, Vector2.up, 0, 16, 1.2f * s);
                    BurstSparks(x, y, VicGold, 6, 2f * s, Vector2.up, 0, 14, 1f * s);
                    break;
                case "goldBurst":
                    StarBurst(x, y, VicGold, 16 * s, 20);
                    GoldGlints(x, y, n > 0 ? n : 8, 10 * s);
                    break;
                case "smoke":
                    Smoke(x, y, 10 * s);
                    break;
                case "puff": // a transformation's puff of smoke, in its colour
                    Smoke(x, y, 12 * s);
                    Flash(x, y, own ? new Color(0.5f, 1f, 0.45f) : c, 10 * s, 10, 0.7f);
                    Sparks(x, y, own ? new Color(0.5f, 1f, 0.45f) : c, n > 0 ? n : 8, 1.4f * s, 14);
                    break;
                case "explosion": // the match's explosion (a rocket, a grenade): the bigger s, the bigger the blast
                    Explosion(x, y, 20 * s);
                    break;
                case "mushroom": // a bomb going off a planet away, up and to the left; s: how long a unit is (EffectsView.Maverick.cs)
                    Mushroom(p, new Vector3(-0.60f, 0.742f, -0.30f), 45 * s, dur * 60);
                    break;
                case "flash":
                    Flash(x, y, own ? Color.white : c, 9 * s, 10, 0.8f);
                    break;
                case "ring":
                    Ring(x, y, own ? VicPale : c, 8 * s, 18);
                    break;
                case "portal": // Rick's portal, open for dur seconds then shrinking shut
                    VicPortal(p, s, dur);
                    break;
                case "chi": // golden streaks curling round a strike
                    for (int i = 0; i < (n > 0 ? n : 5); i++)
                    {
                        var d = Random.insideUnitCircle.normalized;
                        Streak(x - d.x * 4 * s, y - d.y * 4 * s, d, Random.Range(8f, 14f) * s, 1.1f * s, own ? VicGold : c, 14);
                    }
                    Twinkle(x, y, 4 * s, own ? VicGold : c, 12);
                    break;
                case "streaks": // energy streaks bursting outward (Naruto's orange chakra)
                    for (int i = 0; i < (n > 0 ? n : 8); i++)
                    {
                        float a = i / (float)(n > 0 ? n : 8) * Mathf.PI * 2 + Random.Range(-0.2f, 0.2f);
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Streak(x + d.x * 5 * s, y + d.y * 5 * s, d, Random.Range(12f, 20f) * s, 1.4f * s, own ? new Color(1f, 0.6f, 0.15f) : c, 16);
                    }
                    break;
                case "ice": // a decorative arc of ice behind them (Frozone)
                    VicIceArc(p, 18 * s);
                    break;
                case "iceTrail": // crystals left along the ice they ride
                    for (int i = 0; i < (n > 0 ? n : 2); i++) IceShard(x + Random.Range(-3f, 3f) * s, y + Random.Range(0f, 2f) * s, 1.2f * s);
                    break;
                case "vapor":
                    Mist(x, y, Random.Range(-0.3f, 0.3f), 0.25f);
                    break;
                case "snow": // flakes drifting down over them
                    for (int i = 0; i < (n > 0 ? n : 2); i++) Flake(p + new Vector3(Random.Range(-28f, 28f), Random.Range(36f, 48f), Random.Range(-4f, 8f)) * s, s, own ? Color.white : c, false);
                    break;
                case "petals": // golden petals floating down (Crazy Dave's sunflower glow)
                    for (int i = 0; i < (n > 0 ? n : 2); i++) Flake(p + new Vector3(Random.Range(-20f, 20f), Random.Range(30f, 42f), Random.Range(-4f, 6f)) * s, s, own ? new Color(1f, 0.78f, 0.15f) : c, true);
                    break;
                case "bills": // banknotes falling slowly round them (kept to their side of the screen)
                    for (int i = 0; i < (n > 0 ? n : 2); i++) Note(p + new Vector3(Random.Range(-14f, 22f), Random.Range(40f, 50f), Random.Range(-3f, 6f)) * s, s);
                    break;
                case "gold":
                    GoldGlints(x, y, n > 0 ? n : 5, 6 * s);
                    break;
                case "soul": // pale motes drifting up and away (the Hollow Knight)
                    SoulMotes(x, y, n > 0 ? n : 3, 10 * s, own ? VicPale : c, false, 60);
                    break;
                case "spark": // a little comic spark (a weak one, sputtering)
                    BurstSparks(x, y, own ? new Color(1f, 0.85f, 0.4f) : c, n > 0 ? n : 6, 1.4f * s, Vector2.up, 0.3f, 10, 0.7f * s);
                    Flash(x, y, own ? new Color(1f, 0.9f, 0.6f) : c, 3 * s, 6, 0.8f);
                    break;
                case "glow": // a soft glow at a point (a palm's repulsor, a plant, an arc reactor): kept up by an emitter
                    Flash(x, y, own ? new Color(0.62f, 0.88f, 1f) : c, (n > 0 ? n : 4) * s, 14, 0.45f);
                    break;
                case "eyeGlow": // a faint pair of eyes glowing (Freddy): kept up by an emitter
                    Flash(x - 1.2f * s, y, own ? new Color(0.4f, 0.75f, 1f) : c, 1.4f * s, 14, 0.5f);
                    Flash(x + 1.2f * s, y, own ? new Color(0.4f, 0.75f, 1f) : c, 1.4f * s, 14, 0.5f);
                    break;
                case "jet": // a jet's glow pushing down
                    ThrusterFlame(x, y, Vector2.down, 3 * s);
                    break;
                case "scan": // a scanner line sweeping down over them
                    VicScan(p, s, own ? new Color(0.3f, 1f, 1f) : c, dur);
                    break;
                case "sweep": // a warning light sweeping across behind them, once
                    VicSweep(p, s, own ? new Color(1f, 0.15f, 0.12f) : c, dur);
                    break;
                case "spot": // a spotlight cone down onto them
                    VicSpot(p, s, own ? new Color(1f, 0.95f, 0.8f) : c, dur);
                    break;
                case "stars": // little cartoon stars popping round
                    for (int i = 0; i < (n > 0 ? n : 4); i++)
                        StarBurst(x + Random.Range(-10f, 10f) * s, y + Random.Range(-4f, 10f) * s, own ? VicGold : c, Random.Range(3f, 5f) * s, Random.Range(16f, 24f));
                    break;
                case "graffiti": // a bright streak of spray paint behind them, every colour
                    VicGraffiti(p, s, dur);
                    break;
                case "boardSparks":
                    BurstSparks(x, y, own ? new Color(1f, 0.7f, 0.25f) : c, n > 0 ? n : 5, 1.6f * s, Vector2.down, 0.7f, 10, 0.7f * s);
                    break;
                case "orbit": // air, water, earth and fire circling them, fading
                    VicOrbit(p, s, dur);
                    break;
                case "outline": // a blue construction outline (Jonesy's wall, before it's built)
                    VicOutline(p, s, own ? new Color(0.35f, 0.75f, 1f) : c, dur);
                    break;
                case "mist": // low sea mist drifting along the floor
                    for (int i = 0; i < (n > 0 ? n : 1); i++) LowMist(p + new Vector3(Random.Range(-30f, 10f), Random.Range(0f, 4f), Random.Range(-2f, 8f)) * s, s);
                    break;
                case "bubbles": // under the sea (EffectsView.Finn.cs, as are the next three)
                    SeaBubbles(x, y, n > 0 ? n : 3, 9 * s, 3.4f * s, p.z);
                    break;
                case "spray":
                    SeaSpray(x, y, 16 * s, Vector2.up);
                    break;
                case "splash":
                    SeaSplash(x, y, 2.6f * s);
                    break;
                case "geyser":
                    SeaGeyser(x, y, 120 * s, 26 * s, dur * 60);
                    break;
                case "bricks": // chips off something cracking
                    BrickChunks(x, y, n > 0 ? n : 5, 1.1f * s, 1.2f * s);
                    break;
                case "crack":
                    FloorCrack(x, y, 6 * s);
                    break;
                case "clicks": // a brick snapping on: a tiny yellow glint
                    Twinkle(x, y, 2.4f * s, own ? new Color(1f, 0.9f, 0.3f) : c, 10);
                    break;
                default:
                    Debug.LogWarning("Victory effect not known: " + kind);
                    break;
            }
        }

        // Paper confetti: thrown up, then fluttering down turning over.
        void ThrowConfetti(Vector3 p, Color? only, int count, float s)
        {
            for (int i = 0; i < count; i++)
            {
                var c = only.HasValue ? (i % 2 == 0 ? only.Value : Color.white) : Confetti[i % Confetti.Length];
                var v = new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(1.6f, 2.8f), 0) * s;
                var at = p + new Vector3(0, 0, Random.Range(-4f, 3f));
                var spin = Random.onUnitSphere * Random.Range(8f, 16f);
                float life = Random.Range(70f, 110f), sway = Random.Range(0f, 6f);
                Spawn(PrimitiveType.Quad, c, false, life, (fx, t) =>
                {
                    v.y = Mathf.Max(-0.35f * s, v.y - 0.09f * s);
                    v.x *= 0.96f;
                    at += new Vector3(v.x + Mathf.Sin(t * 18 + sway) * 0.2f * s, v.y, 0);
                    fx.go.transform.localPosition = at;
                    fx.go.transform.localRotation = Quaternion.Euler(spin * t * life);
                    fx.go.transform.localScale = new Vector3(1.2f, 0.7f, 1) * s;
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, t < 0.8f ? 1 : 1 - (t - 0.8f) * 5));
                });
            }
        }

        // A snowflake (or a petal) drifting down, swaying.
        void Flake(Vector3 at, float s, Color c, bool petal)
        {
            float sway = Random.Range(0f, 6f), fall = Random.Range(0.18f, 0.3f) * s, life = Random.Range(160f, 220f), sz = Random.Range(0.5f, 0.9f) * s;
            Spawn(petal ? PrimitiveType.Quad : PrimitiveType.Sphere, c, false, life, (fx, t) =>
            {
                fx.go.transform.localPosition = at + new Vector3(Mathf.Sin(t * 9 + sway) * 2.5f * s, -fall * t * life, 0);
                if (petal) fx.go.transform.localRotation = Quaternion.Euler(t * 300, t * 200 + sway * 30, Mathf.Sin(t * 9 + sway) * 50);
                fx.go.transform.localScale = petal ? new Vector3(sz * 1.6f, sz * 0.8f, 1) : Vector3.one * sz;
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, Mathf.Min(1, Mathf.Min(t * 6, (1 - t) * 5))));
            });
        }

        // A banknote seesawing slowly down.
        void Note(Vector3 at, float s)
        {
            float sway = Random.Range(0f, 6f), fall = Random.Range(0.14f, 0.2f) * s, life = Random.Range(200f, 260f);
            var c = Color.Lerp(new Color(0.42f, 0.7f, 0.38f), new Color(0.6f, 0.82f, 0.5f), Random.value);
            Spawn(PrimitiveType.Cube, c, false, life, (fx, t) =>
            {
                float sw = Mathf.Sin(t * 7 + sway);
                fx.go.transform.localPosition = at + new Vector3(sw * 4 * s, -fall * t * life - Mathf.Abs(sw) * 1.5f * s, 0);
                fx.go.transform.localRotation = Quaternion.Euler(10, sw * 25, sw * 30);
                fx.go.transform.localScale = new Vector3(4.4f, 2f, 0.12f) * s * 0.6f;
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, Mathf.Min(1, Mathf.Min(t * 8, (1 - t) * 6))));
            });
        }

        // Low mist rolling along the floor.
        void LowMist(Vector3 at, float s)
        {
            var c = new Color(0.85f, 0.88f, 0.92f);
            float life = Random.Range(160f, 220f), sz = Random.Range(8f, 14f) * s;
            Spawn(PrimitiveType.Sphere, c, false, life, (fx, t) =>
            {
                fx.go.transform.localPosition = at + new Vector3(t * 22 * s, 0, 0);
                fx.go.transform.localScale = new Vector3(sz * 1.8f, sz * 0.45f, sz);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.22f * Mathf.Sin(t * Mathf.PI)));
            });
        }

        // Rick's portal held open dur seconds: splats open, wobbles, shrinks shut (Portal.shader).
        void VicPortal(Vector3 p, float s, float dur)
        {
            var green = new Color(0.55f, 1f, 0.3f);
            if (portalShader == null) portalShader = Shader.Find("BrawlCircuit/Portal");
            float life = Mathf.Max(20, dur * 60);
            if (portalShader != null)
            {
                var mat = new Material(portalShader);
                mat.SetFloat("_Seed", Random.value * 100);
                var go = Mats.Primitive(PrimitiveType.Quad, root, mat);
                float openT = 9 / life, shutT = 1 - 14 / life;
                live.Add(new Fx
                {
                    go = go, mat = mat, life = life,
                    update = (fx, t) =>
                    {
                        float open = t < openT ? Mathf.Sin(t / openT * Mathf.PI * 0.6f) / Mathf.Sin(Mathf.PI * 0.6f)
                            : t > shutT ? Mathf.SmoothStep(1, 0, (t - shutT) / (1 - shutT)) : 1;
                        float wob = 1 + Mathf.Sin(fx.age * 0.9f) * 0.03f;
                        fx.go.transform.localPosition = p + new Vector3(0, 0, 2);
                        fx.go.transform.localScale = new Vector3(44 * wob, 62 / wob, 1) * s;
                        fx.mat.SetFloat("_Open", Mathf.Max(0, open));
                    },
                });
            }
            Flash(p.x, p.y, green, 12 * s, 12);
            Sparks(p.x, p.y, green, 14, 1.8f * s, 22);
        }

        // Frozone's ice arc thrown up behind him (kept behind: +z).
        void VicIceArc(Vector3 p, float r)
        {
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)n * Mathf.PI, a1 = (i + 1) / (float)n * Mathf.PI;
                var p0 = p + new Vector3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 6);
                var p1 = p + new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 6);
                var dir = (Vector2)(p1 - p0);
                float len = dir.magnitude * 1.15f;
                dir.Normalize();
                float delay = i / (float)n * 0.08f;
                Crystal(i % 2 == 0 ? IceBlue : IceDeep, 150, (fx, t) =>
                {
                    float grow = Mathf.Clamp01((t - delay) / 0.06f), melt = t > 0.75f ? 1 - (t - 0.75f) / 0.25f : 1;
                    Place(fx, p0, dir, len * grow, 2.6f * melt * grow * r / 18f);
                });
            }
        }

        // A thin cyan line sweeping down the body, top to bottom, over dur seconds.
        void VicScan(Vector3 p, float s, Color c, float dur)
        {
            float life = Mathf.Max(12, dur * 60), top = p.y + 52 * s;
            Spawn(PrimitiveType.Cube, c, true, life, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(p.x, Mathf.Lerp(top, p.y, t), p.z - 6);
                fx.go.transform.localScale = new Vector3(34 * s, 0.35f * s, 0.2f);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.85f * Mathf.Sin(t * Mathf.PI)));
            });
            Spawn(PrimitiveType.Cube, c, true, life, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(p.x, Mathf.Lerp(top, p.y, t) + 1.4f * s, p.z - 6);
                fx.go.transform.localScale = new Vector3(34 * s, 2.6f * s, 0.2f);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.18f * Mathf.Sin(t * Mathf.PI)));
            });
        }

        // A warning light's beam sweeping across far behind them, once (not a flash: a soft wide band).
        void VicSweep(Vector3 p, float s, Color c, float dur)
        {
            float life = Mathf.Max(20, dur * 60);
            Spawn(PrimitiveType.Quad, c, true, life, (fx, t) =>
            {
                fx.go.transform.localPosition = p + new Vector3(Mathf.Lerp(-90, 90, t) * s, 30 * s, 40);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, 18);
                fx.go.transform.localScale = new Vector3(26 * s, 130 * s, 1);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.22f * Mathf.Sin(t * Mathf.PI)));
            });
        }

        // A spotlight: a soft cone of light from above down onto them, for dur seconds (fading in and out).
        void VicSpot(Vector3 p, float s, Color c, float dur)
        {
            float life = Mathf.Max(20, dur * 60);
            var mesh = SpotMesh();
            for (int k = 0; k < 2; k++)
            {
                float wide = k == 0 ? 1 : 0.6f, a = k == 0 ? 0.13f : 0.12f;
                MeshFx(mesh, c, true, life, (fx, t) =>
                {
                    float fade = Mathf.Min(1, Mathf.Min(t * life / 12f, (1 - t) * life / 18f));
                    fx.go.transform.localPosition = p + new Vector3(0, 0, 8);
                    fx.go.transform.localScale = new Vector3(30 * s * wide, 80 * s, 1);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, a * fade));
                });
            }
        }

        static Mesh spotMesh;

        // A cone of light seen from the side: narrow at the top (y 1), wide at the floor (y 0).
        internal static Mesh SpotMesh()
        {
            if (spotMesh != null) return spotMesh;
            return spotMesh = MakeMesh(new[] { new Vector3(-0.12f, 1, 0), new Vector3(0.12f, 1, 0), new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 0, 0) },
                                       new[] { 0, 1, 2, 0, 2, 3 });
        }

        // Jake's spray-paint streak behind him: an arc of paint puffs, one colour after the next.
        void VicGraffiti(Vector3 p, float s, float dur)
        {
            Color[] cols = { new Color(1f, 0.25f, 0.55f), new Color(1f, 0.85f, 0.15f), new Color(0.2f, 0.85f, 1f), new Color(0.5f, 1f, 0.35f), new Color(0.75f, 0.4f, 1f) };
            const int n = 18;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                var at = p + new Vector3(Mathf.Lerp(-18, 18, u) * s, (16 + Mathf.Sin(u * Mathf.PI) * 18) * s, 10);
                var c = cols[Mathf.Min(cols.Length - 1, (int)(u * cols.Length))];
                int idx = i;
                later.Add((clock + idx * Mathf.Max(0.5f, dur * 60 / n), () => PaintCloud(at, Vector3.zero, c, 4.5f * s, 1.25f, 140, 0.9f, true, 0.6f)));
            }
        }

        // Aang's elements circling him: a ribbon of air, water drops, pebbles and a little flame, fading after dur seconds.
        void VicOrbit(Vector3 p, float s, float dur)
        {
            float life = Mathf.Max(30, dur * 60);
            var kinds = new[] { (PrimitiveType.Sphere, new Color(0.85f, 0.95f, 1f), 0.9f, true), (PrimitiveType.Sphere, new Color(0.3f, 0.6f, 1f), 1.2f, false),
                                (PrimitiveType.Cube, new Color(0.5f, 0.38f, 0.25f), 1.3f, false), (PrimitiveType.Sphere, new Color(1f, 0.55f, 0.15f), 1.4f, true) };
            for (int k = 0; k < kinds.Length; k++)
            {
                var (shape, c, sz, add) = kinds[k];
                int count = k == 0 ? 10 : 3;
                for (int i = 0; i < count; i++)
                {
                    float a0 = (k * 0.25f + i / (float)count) * Mathf.PI * 2, h = (8 + k * 7) * s, r = (14 + k * 1.5f) * s;
                    Spawn(shape, c, add, life, (fx, t) =>
                    {
                        float a = a0 + t * life * 0.07f;
                        fx.go.transform.localPosition = p + new Vector3(Mathf.Cos(a) * r, h + Mathf.Sin(a * 2) * 2 * s, Mathf.Sin(a) * r * 0.5f);
                        fx.go.transform.localRotation = Quaternion.Euler(t * 400, t * 300, 0);
                        fx.go.transform.localScale = Vector3.one * sz * s * (k == 3 ? 0.8f + 0.3f * Mathf.Sin(t * 60) : 1);
                        float fade = Mathf.Min(1, Mathf.Min(t * 8, (1 - t) * 4));
                        fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, (add ? 0.7f : 1) * fade));
                    });
                }
            }
        }

        // A glowing blue outline of a wall that hasn't been built yet: four bars drawing in, then fading.
        void VicOutline(Vector3 p, float s, Color c, float dur)
        {
            float life = Mathf.Max(20, dur * 60), w = 26 * s, h = 34 * s;
            var corners = new[] { new Vector3(-w / 2, 0), new Vector3(-w / 2, h), new Vector3(w / 2, h), new Vector3(w / 2, 0) };
            for (int i = 0; i < 4; i++)
            {
                var a = p + corners[i] + new Vector3(0, 0, -1);
                var b = p + corners[(i + 1) % 4] + new Vector3(0, 0, -1);
                int idx = i;
                Spawn(PrimitiveType.Cube, c, true, life, (fx, t) =>
                {
                    float grow = Mathf.Clamp01(t * 4 - idx * 0.25f);
                    var end = Vector3.Lerp(a, b, grow);
                    fx.go.transform.localPosition = (a + end) / 2;
                    var d = end - a;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    fx.go.transform.localScale = new Vector3(Mathf.Max(0.01f, d.magnitude), 0.6f * s, 0.6f * s);
                    fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.9f * (t < 0.7f ? 1 : 1 - (t - 0.7f) / 0.3f)));
                });
            }
        }
    }
}
