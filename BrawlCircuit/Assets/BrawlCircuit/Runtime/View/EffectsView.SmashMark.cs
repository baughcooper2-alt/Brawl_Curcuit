// The hit mark (EffectsView's part), rebuilt after Super Smash Bros. Ultimate's, studied frame by frame in slow motion.
// Its rules (Sakurai's): flashy enough for the blow, strong contrast and definition (solid shapes, not thin lines or a haze
// of additive glow), at the point of contact, several elements with good timing, not hiding the fighters, short (shorter
// for repeated hits), and both bright and dark parts so it reads on any stage. It keeps moving through the hitstop.
//
// Every piece pops out at the point of contact, holds there through the hitstop, then BREAKS APART: it spreads out from the
// point and goes the way its kind goes, each at its own time (by its size, where it sits and a little chance), never by
// shrinking back into the middle:
//   * the WASH (strong hits): a faint dark tint in the hit's colour on the stage behind the fighters, for the freeze;
//   * the STAR: a four-pointed star with long thin concave points, white at the heart, edged in the hit's colour (red by
//     default) with a little glow of it, the long points across the blow; as it goes its points thin to lines and stretch,
//     then it's gone. Strong hits pop two or three small ones round it that drift outward thinning the same way;
//   * the BURST: separate flame-shaped petals, white-yellow at the base, yellow, orange at the tip, edged in dark ink (the
//     dark behind the bright), fanned out mostly the way the hit sends them with a few shorter ones back the other way,
//     round a solid heart, all BEHIND the fighters so they stay in view. The heart shrinks away first; then each petal
//     flies on outward, the long ones further and later, getting thinner until it's a sliver and gone;
//   * the CRESCENTS (medium and strong): two arcs opening wider and wider, thinning to nothing as they go;
//   * LINES: long thin tapered lines of light through the point (cyan against the warm burst, the hit's colour, white),
//     sliding outward along themselves and thinning away; DOTS: small white dots flying off and shrinking;
//   * on a strong launch, RINGS squashed across it (EffectsView.Layers.cs) and the SPRAY: white jagged wedges thrown out the
//     way they fly as the hitstop ends, stretching and thinning.
// Light hits get a small star, a little burst, a line and dots; a rapid run of hits (a rapid jab) just a tiny star.
// It draws the elemental styles' marks and explosions'; a blunt blow's and a blade's have their own (EffectsView.HitMark.cs:
// BluntMark, BladeMark), which share its palettes (SmashPalette), star, arcs, lines and dots.
// Each style has its own palette (SmashPalette); an effect preset (AttackEffectProfile) can size, count, colour and time
// every piece. Every shape is a mesh built here with vertex colours (the Trail shader), alpha-blended.
using System.Collections.Generic;
using BrawlCircuit.Feel;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        struct SmashColors
        {
            public Color rim;                    // the star's and crescents' edge and glow
            public Color heart, body, tip, ink;  // the burst: its middle, body, tips, and the dark edge round it
            public Color needleA, needleB;       // the lines: the complementary one, and one in the hit's colour
            public Color tint;                   // the stage wash on a strong hit
        }

        static SmashColors SmashPalette(string style, MarkLook mark)
        {
            var p = new SmashColors
            {
                rim = new Color(1f, 0.16f, 0.2f),
                heart = new Color(1f, 0.99f, 0.86f), body = new Color(1f, 0.86f, 0.22f), tip = new Color(1f, 0.48f, 0.08f),
                ink = new Color(0.34f, 0.04f, 0.03f),
                needleA = new Color(0.35f, 0.86f, 1f), needleB = new Color(1f, 0.22f, 0.25f),
                tint = new Color(0.55f, 0.02f, 0.05f),
            };
            if (mark == MarkLook.Kill)
            {
                p.rim = new Color(0.8f, 0.02f, 0.06f);
                p.heart = new Color(1f, 0.92f, 0.86f); p.body = new Color(0.96f, 0.22f, 0.16f); p.tip = new Color(0.5f, 0.02f, 0.04f);
                p.ink = new Color(0.06f, 0.01f, 0.02f);
                p.needleA = Color.white; p.needleB = new Color(1f, 0.15f, 0.15f);
                p.tint = new Color(0.35f, 0f, 0.03f);
                return p;
            }
            if (mark == MarkLook.Blast) { p.rim = new Color(1f, 0.45f, 0.1f); p.needleB = new Color(1f, 0.95f, 0.5f); return p; }
            switch (style)
            {
                case "fire":
                    p.rim = new Color(1f, 0.3f, 0.08f); p.body = new Color(1f, 0.72f, 0.15f); p.tip = new Color(0.95f, 0.25f, 0.05f);
                    p.needleB = new Color(1f, 0.9f, 0.4f); break;
                case "electric":
                    p.rim = new Color(0.82f, 0.32f, 1f);
                    p.heart = new Color(1f, 1f, 0.85f); p.body = new Color(1f, 0.92f, 0.35f); p.tip = new Color(0.62f, 0.38f, 1f); p.ink = new Color(0.16f, 0.04f, 0.32f);
                    p.needleA = new Color(1f, 0.95f, 0.4f); p.needleB = new Color(0.85f, 0.4f, 1f); p.tint = new Color(0.32f, 0.04f, 0.5f); break;
                case "ice":
                    p.rim = new Color(0.35f, 0.82f, 1f);
                    p.heart = Color.white; p.body = new Color(0.78f, 0.94f, 1f); p.tip = new Color(0.35f, 0.62f, 1f); p.ink = new Color(0.04f, 0.12f, 0.32f);
                    p.needleA = new Color(1f, 0.7f, 0.25f); p.needleB = new Color(0.25f, 0.45f, 1f); p.tint = new Color(0.05f, 0.18f, 0.45f); break;
                case "energy":
                    p.rim = new Color(0.2f, 0.75f, 1f);
                    p.heart = new Color(0.9f, 1f, 1f); p.body = new Color(0.3f, 0.85f, 1f); p.tip = new Color(0.45f, 0.3f, 1f); p.ink = new Color(0.05f, 0.06f, 0.3f);
                    p.needleA = new Color(1f, 0.6f, 0.95f); p.needleB = new Color(0.4f, 0.9f, 1f); p.tint = new Color(0.08f, 0.15f, 0.45f); break;
                case "magic":
                    p.rim = new Color(0.78f, 0.35f, 1f);
                    p.heart = Color.white; p.body = new Color(1f, 0.72f, 0.95f); p.tip = new Color(0.72f, 0.3f, 1f); p.ink = new Color(0.2f, 0.04f, 0.3f);
                    p.needleA = new Color(0.5f, 0.95f, 1f); p.needleB = new Color(1f, 0.5f, 0.9f); p.tint = new Color(0.3f, 0.05f, 0.42f); break;
                case "water":
                    p.rim = new Color(0.25f, 0.6f, 1f);
                    p.heart = Color.white; p.body = new Color(0.65f, 0.88f, 1f); p.tip = new Color(0.2f, 0.5f, 1f); p.ink = new Color(0.03f, 0.1f, 0.3f);
                    p.needleA = Color.white; p.needleB = new Color(0.3f, 0.65f, 1f); p.tint = new Color(0.04f, 0.15f, 0.42f); break;
                case "wind":
                    p.rim = new Color(0.4f, 0.95f, 0.8f);
                    p.heart = Color.white; p.body = new Color(0.88f, 1f, 0.95f); p.tip = new Color(0.45f, 0.9f, 0.8f); p.ink = new Color(0.04f, 0.22f, 0.2f);
                    p.needleA = Color.white; p.needleB = new Color(0.4f, 0.95f, 0.8f); p.tint = new Color(0.05f, 0.3f, 0.28f); break;
                case "poison":
                    p.rim = new Color(0.5f, 1f, 0.25f);
                    p.heart = new Color(0.95f, 1f, 0.85f); p.body = new Color(0.7f, 1f, 0.35f); p.tip = new Color(0.3f, 0.75f, 0.1f); p.ink = new Color(0.08f, 0.2f, 0.03f);
                    p.needleA = new Color(0.85f, 0.45f, 1f); p.needleB = new Color(0.55f, 1f, 0.3f); p.tint = new Color(0.12f, 0.3f, 0.05f); break;
                case "pink":
                    p.rim = new Color(1f, 0.4f, 0.72f);
                    p.heart = Color.white; p.body = new Color(1f, 0.75f, 0.88f); p.tip = new Color(1f, 0.4f, 0.65f); p.ink = new Color(0.35f, 0.04f, 0.18f);
                    p.needleA = new Color(0.45f, 0.9f, 1f); p.needleB = new Color(1f, 0.5f, 0.75f); p.tint = new Color(0.45f, 0.05f, 0.25f); break;
                case "rock":
                    p.rim = new Color(1f, 0.42f, 0.12f); p.tip = new Color(0.85f, 0.42f, 0.1f); p.ink = new Color(0.25f, 0.12f, 0.04f); break;
                case "metal":
                    p.rim = new Color(1f, 0.45f, 0.12f); p.heart = Color.white; p.body = new Color(1f, 0.92f, 0.6f); p.needleB = new Color(1f, 0.85f, 0.4f); break;
            }
            return p;
        }

        // The current preset's stagger: how differently the pieces time their going (0 all together, 1 as drawn).
        float Stagger => Knob(q => q.stagger);
        float Vary(float lo, float hi) => Mathf.LerpUnclamped((lo + hi) / 2, Random.Range(lo, hi), Stagger);

        // ---------------------------------------------------------------------------------------------------------------
        // The mark. x, y: the point of contact; blow: the way the strike came in; dir: the way it sends them; body: the one
        // hit's height (times the mark's scale); k: its strength 0..1; hitlag: its hitstop in frames.
        void SmashMark(float x, float y, Vector2 blow, Vector2 dir, float body, float k, float hitlag, SmashColors pal,
                       bool strong, bool medium, bool launched, bool multi, bool jab)
        {
            float across = Mathf.Atan2(blow.y, blow.x) * Mathf.Rad2Deg + 90; // the star's long points go across the blow
            float star = Knob(q => q.star);
            if (multi)
            {
                // a rapid run: just a tiny quick star and a dot or two
                if (star > 0) Sparkle(x, y, body * 0.22f * star, across + Random.Range(-30f, 30f), pal.rim, 1, 3, 0.7f);
                Dots(x, y, dir, body * 0.3f, Mathf.RoundToInt(2 * Knob(q => q.dots)), body * 0.025f);
                return;
            }
            float size = body * (jab ? 0.3f + 0.15f * k : strong ? 0.7f + 0.4f * k : medium ? 0.5f + 0.3f * k : 0.36f + 0.26f * k);
            // H: how long the pieces hold at the point (the hitstop, a little shorter for light hits); after it they break apart
            float H = Mathf.Max(2, Mathf.Min(hitlag, 16) * (strong ? 0.95f : 0.8f)) * Knob(q => q.hold);
            float L = Knob(q => q.linger);
            // the stage behind them tinted, faintly, for a strong hit's freeze
            float wash = Knob(q => q.wash);
            if (strong && wash > 0) SmashTint(x, y, body * Knob(q => q.washSize), pal.tint, H + 3, wash);
            // the star (strong: thinner points, and small ones round it)
            if (star > 0)
            {
                float shortPts = look != null ? look.starShortPoints : strong ? 0.55f : 0.7f;
                Sparkle(x, y, size * star * (strong ? 0.85f : 1), across + Random.Range(-35f, 35f), pal.rim, H * 0.6f + 2, (5 + 3 * k) * L, shortPts);
                int extra = strong ? Mathf.RoundToInt((2 + (k > 0.8f ? 1 : 0)) * Knob(q => q.extraStars)) : 0;
                for (int i = 0; i < extra; i++)
                {
                    var o = Random.insideUnitCircle.normalized * size * Random.Range(0.3f, 0.55f);
                    float s = size * star * Random.Range(0.22f, 0.35f), a = Random.Range(0f, 90f);
                    Later(Vary(1, 4) + i, () => SmallStar(x + o.x, y + o.y, o.normalized, s, a, pal.rim, size));
                }
            }
            // the burst, behind the fighters
            float burst = Knob(q => q.burst);
            if (burst > 0)
            {
                float reach = size * burst * (jab ? 0.6f : strong ? 1.1f : medium ? 0.9f : 0.7f);
                int petals = Mathf.Max(2, Mathf.RoundToInt((jab ? 5 : strong ? 10 : medium ? 8 : 6) * Knob(q => q.petals)));
                Burst(x, y, dir, reach, petals, pal, H, L, jab);
            }
            // the crescents
            float cres = Knob(q => q.crescents);
            if (!jab && (medium || strong) && cres > 0)
                Later(strong ? 2 : 1, () => CrescentRing(x, y, size * cres * (strong ? 0.5f : 0.42f), pal.rim, H * 0.6f + (10 + 4 * k) * L));
            // lines and dots
            int lines = Mathf.RoundToInt((jab ? 1 : strong ? 4 : medium ? 3 : 1) * Knob(q => q.lines));
            float lineLen = Knob(q => q.lineLength);
            for (int i = 0; i < lines; i++)
            {
                var c = i % 3 == 1 ? pal.needleB : i % 3 == 2 ? Color.white : pal.needleA;
                float ang = across + Random.Range(-50f, 50f) + (i % 2) * 90;
                float len = size * Random.Range(1.1f, 1.7f) * (jab ? 0.7f : 1) * lineLen, wid = size * (strong ? 0.07f : 0.06f);
                var off = Random.insideUnitCircle * size * 0.2f;
                float hold = H * Random.Range(0.4f, 0.9f), go = Vary(6, 10) * L;
                bool flip = Random.value < 0.5f;
                Later(Vary(0, 3) + i * 0.8f, () => Needle(x + off.x, y + off.y, ang, len, wid, c, hold, go, flip));
            }
            int dots = Mathf.RoundToInt((jab ? 3 : strong ? 9 : medium ? 6 : 4) * Knob(q => q.dots));
            Dots(x, y, dir, size * Knob(q => q.dotSpeed), dots, body * (strong ? 0.035f : 0.028f));
            if (!launched) return;
            // a launch: the rings (strong ones) and the spray as the hitstop ends
            float rings = Knob(q => q.shockRings);
            if (strong && rings > 0) ShockCones(x, y, dir, body * rings, k, pal.needleA);
            float spray = Knob(q => q.spray);
            if (spray > 0 && (strong || medium))
                Later(Mathf.Max(1, hitlag - 1), () => Spray(x, y, dir, body * spray * (strong ? 0.8f + 0.6f * k : 0.55f), (12 + 4 * k) * L));
        }

        // A faint tint on the stage behind the fighters, round the hit, for a strong hit's freeze.
        void SmashTint(float x, float y, float body, Color c, float life, float amount)
        {
            MeshFx(GlowDiscMesh(), c, false, life, (fx, t) =>
            {
                fx.go.transform.localPosition = new Vector3(x, y, 40);
                fx.go.transform.localScale = Vector3.one * body * (1.7f + 0.3f * t);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.35f * amount * (t < 0.7f ? 1 : 1 - (t - 0.7f) / 0.3f)));
            }, vertexColors: true);
        }

        // The four-pointed star: long thin concave points, white heart, edged and faintly glowing in `rim`. size: its long
        // points' reach; ang: their angle (degrees); hold: frames it holds; go: frames it takes to go; shortPts: its short
        // points' share of the long. Going, its points thin to lines and stretch a little, turning; it never shrinks back.
        void Sparkle(float x, float y, float size, float ang, Color rim, float hold, float go, float shortPts)
        {
            var mesh = SparkleMesh(shortPts, rim, Knob(q => q.starGlow));
            float spin = Random.Range(-25f, 25f) * Knob(q => q.starSpin), life = hold + go;
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float f = t * life, pop = f < 1.5f ? 0.6f + 0.27f * f : 1, e = f <= hold ? 0 : (f - hold) / go;
                fx.go.transform.localPosition = new Vector3(x, y, -3.4f);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang + spin * f / life);
                // going: the long points stretch out as everything thins (x along the long points, y the short ones)
                float thin = 1 - Mathf.Pow(e, 0.7f);
                fx.go.transform.localScale = new Vector3(size * pop * (1 + 0.3f * e), size * pop * Mathf.Max(0.04f, thin), 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, e < 0.8f ? 1 : 1 - (e - 0.8f) / 0.2f));
            }, owned: true, vertexColors: true);
        }

        // A small star popping out round a strong hit's, drifting outward (`away`) as it thins to a line and goes.
        void SmallStar(float x, float y, Vector2 away, float s, float ang, Color rim, float size)
        {
            var mesh = SparkleMesh(0.55f, rim, Knob(q => q.starGlow) * 0.7f);
            float life = Vary(7, 11) * Knob(q => q.linger), drift = size * Random.Range(0.25f, 0.45f);
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float f = t * life, pop = f < 1.5f ? 0.5f + 0.33f * f : 1;
                float gone = drift * (1 - (1 - t) * (1 - t));
                fx.go.transform.localPosition = new Vector3(x + away.x * gone, y + away.y * gone, -3.42f);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang + 40 * t);
                fx.go.transform.localScale = new Vector3(s * pop * (1 + 0.2f * t), s * pop * Mathf.Max(0.04f, 1 - t), 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, t < 0.85f ? 1 : (1 - t) / 0.15f));
            }, owned: true, vertexColors: true);
        }

        static Mesh SparkleMesh(float thin, Color rim, float glow)
        {
            // 4 points: two long (across, length 1) and two short (`thin`), each slightly unequal
            float[] len = { 1f, thin * Random.Range(0.9f, 1.1f), Random.Range(0.85f, 1f), thin * Random.Range(0.8f, 1f) };
            const int n = 96;
            var r = new float[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, best = 0;
                for (int q = 0; q < 4; q++)
                {
                    float d = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, q * 90)) / 90f;
                    best = Mathf.Max(best, 0.07f + (len[q] - 0.07f) * Mathf.Pow(Mathf.Max(0, 1 - d), 3.2f));
                }
                r[i] = best;
            }
            var glowC = new Color(rim.r, rim.g, rim.b, 0);
            return PolarMesh(r, Color.white, Color.white, rim, glowC, 0.42f, 0.74f, glow > 0 ? 1 + 0.1f * glow : 0);
        }

        // ---------------------------------------------------------------------------------------------------------------
        // The burst: separate flame-shaped petals (heart at the base, body, tips; a dark ink edge) round a solid heart, behind
        // the fighters, fanned out mostly along `dir`. They pop out together, hold (each a little restless) through H frames,
        // then break apart: the heart shrinks away first, the petals fly on outward (the long ones further and later),
        // thinning to slivers and gone.
        void Burst(float x, float y, Vector2 dir, float reach, int petals, SmashColors pal, float H, float L, bool jab)
        {
            float a0 = Mathf.Atan2(dir.y, dir.x);
            float fan = 1.3f * Knob(q => q.petalFan), wid = Knob(q => q.petalWidth), jag = Knob(q => q.jagged) * (jab ? 0.7f : 1);
            float fly = Knob(q => q.petalFly), thin = Knob(q => q.petalThin), ink = Knob(q => q.ink);
            int back = Mathf.RoundToInt(2 * Knob(q => q.backPetals));
            // the heart
            float core = Knob(q => q.core);
            if (core > 0)
            {
                var r = BlobOutline(6, 0.22f * jag);
                var fill = PolarMesh(r, pal.heart, pal.heart, pal.body, pal.body, 0.45f, 0.75f, 0);
                var inkM = ink > 0 ? PolarMesh(Scaled(r, 1 + 0.12f * ink), pal.ink, pal.ink, pal.ink, pal.ink, 0.5f, 0.8f, 0) : null;
                float cr = reach * 0.28f * core, go = 3 + 2 * L, life = H + go;
                void Core(Mesh m, float z) => MeshFx(m, Color.white, false, life, (fx, t) =>
                {
                    float f = t * life, s = f < 1.5f ? 0.5f + 0.33f * f : f <= H ? 1 + 0.05f * Mathf.Sin(f * 2.1f) : Mathf.Max(0.02f, 1 - (f - H) / go);
                    fx.go.transform.localPosition = new Vector3(x, y, z);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, f * 4);
                    fx.go.transform.localScale = new Vector3(cr * s, cr * s, 1);
                }, owned: true, vertexColors: true);
                if (inkM != null) Core(inkM, 4.1f);
                Core(fill, 4.05f);
            }
            for (int i = 0; i < petals + back; i++)
            {
                bool isBack = i >= petals;
                float ang = a0 + (isBack ? Mathf.PI + Random.Range(-0.9f, 0.9f) : Random.Range(-fan, fan));
                float len = reach * (isBack ? Random.Range(0.4f, 0.6f) : Random.Range(0.65f, 1f));
                float w = len * Random.Range(0.3f, 0.45f) * wid;
                var shape = PetalOutline(jag);
                var fillM = PetalMesh(shape, pal, false, 0);
                var inkM = ink > 0 ? PetalMesh(shape, pal, true, 0.1f * ink) : null;
                // timing: pops out within a couple of frames, holds, breaks away (the long ones later), flies and thins
                float pop = Vary(0, 1.5f), longK = len / reach;
                float leave = Mathf.Max(1, H * Vary(0.7f, 1.05f) + (isBack ? -1 : 2 * longK) * Stagger);
                float go = (5 + 5 * longK) * L * Vary(0.85f, 1.2f);
                float speed = fly * reach * (0.035f + 0.04f * longK);
                float thinRate = Mathf.Max(0.2f, thin) * Vary(0.8f, 1.25f);
                float life = pop + leave + go;
                float wob = Random.Range(0f, 6f);
                var d = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0);
                float deg = ang * Mathf.Rad2Deg;
                void Piece(Mesh m, float z) => MeshFx(m, Color.white, false, life, (fx, t) =>
                {
                    float f = t * life - pop;
                    if (f < 0) { fx.mat.SetColor("_Color", new Color(1, 1, 1, 0)); return; }
                    float grow = f < 2 ? 0.45f + 0.275f * f : 1;
                    float e = f <= leave ? 0 : Mathf.Clamp01((f - leave) / go);
                    float flown = f <= leave ? 0 : speed * (1 - Mathf.Pow(0.86f, f - leave)) / 0.14f;
                    // restless while it holds: a little sway and breathing
                    float sway = f <= leave ? Mathf.Sin(f * 1.3f + wob) * 3 : 0, breathe = f <= leave ? 1 + 0.04f * Mathf.Sin(f * 2 + wob) : 1;
                    float baseR = len * 0.1f + len * 0.06f * Mathf.Min(1, f / leave) + flown;
                    fx.go.transform.localPosition = new Vector3(x, y, z) + d * baseR;
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, deg + sway);
                    // going: thinner and thinner (faster than it shortens), a little shorter
                    float acrossK = Mathf.Max(0.02f, 1 - Mathf.Clamp01(e * thinRate));
                    float along = 1 - 0.35f * e;
                    fx.go.transform.localScale = new Vector3(len * grow * along * breathe, w * grow * acrossK, 1);
                    fx.mat.SetColor("_Color", new Color(1, 1, 1, e < 0.85f ? 1 : (1 - e) / 0.15f));
                }, owned: true, vertexColors: true);
                if (inkM != null) Piece(inkM, 4.1f + i * 0.002f);
                Piece(fillM, 4.0f + i * 0.002f);
            }
        }

        // A petal's outline: its half-width at 13 steps from the base (0) to the tip (1), each side its own, flame-toothed.
        static (float[] top, float[] bot) PetalOutline(float jag)
        {
            const int n = 13;
            var top = new float[n];
            var bot = new float[n];
            float pt = Random.Range(0f, 1f), pb = Random.Range(0f, 1f), teethT = Random.Range(2f, 3.5f), teethB = Random.Range(2f, 3.5f);
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1), body = Mathf.Pow(1 - u, 0.75f) * Mathf.Min(1, 0.55f + u * 4); // round at the base, pointed at the tip
                float sawT = Mathf.Repeat(u * teethT + pt, 1), sawB = Mathf.Repeat(u * teethB + pb, 1);
                top[i] = 0.5f * body * (1 - 0.32f * jag * sawT * (1 - u * 0.3f));
                bot[i] = 0.5f * body * (1 - 0.32f * jag * sawB * (1 - u * 0.3f));
            }
            return (top, bot);
        }

        // A petal mesh, x 0 (base) to 1 (tip), y across: heart at the base, body, tip colour at the tip; or its ink: the same
        // outline `grow` wider all round, solid.
        static Mesh PetalMesh((float[] top, float[] bot) o, SmashColors pal, bool ink, float grow)
        {
            int n = o.top.Length;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                float x = ink ? Mathf.Lerp(-grow * 0.6f, 1 + grow * 0.6f, u) : u;
                Color col = ink ? pal.ink : u < 0.3f ? Color.Lerp(pal.heart, pal.body, u / 0.3f) : Color.Lerp(pal.body, pal.tip, (u - 0.3f) / 0.7f);
                float ty = o.top[i] + (ink ? grow * 0.5f : 0), by = o.bot[i] + (ink ? grow * 0.5f : 0);
                v.Add(new Vector3(x, ty, 0)); c.Add(col);
                v.Add(new Vector3(x, 0, 0)); c.Add(ink ? col : Color.Lerp(col, pal.heart, 0.25f * (1 - u)));
                v.Add(new Vector3(x, -by, 0)); c.Add(col);
                if (i == 0) continue;
                int b0 = (i - 1) * 3, b1 = i * 3;
                t.AddRange(new[] { b0, b1, b0 + 1, b0 + 1, b1, b1 + 1, b0 + 1, b1 + 1, b0 + 2, b0 + 2, b1 + 1, b1 + 2 });
            }
            return Built("petal", v, c, t);
        }

        // A lumpy round outline (the burst's heart).
        static float[] BlobOutline(int lumps, float jag)
        {
            const int n = 64;
            var r = new float[n];
            float ph = Random.Range(0f, 10f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                r[i] = 1 + jag * (0.5f * Mathf.Sin(a * lumps + ph) + 0.2f * Mathf.Sin(a * (lumps * 2 - 1) + ph * 2));
            }
            return r;
        }

        static float[] Scaled(float[] r, float k)
        {
            var o = new float[r.Length];
            for (int i = 0; i < r.Length; i++) o[i] = r[i] * k;
            return o;
        }

        // ---------------------------------------------------------------------------------------------------------------
        // Two crescents round the point (white, edged in `rim`), opening wider and wider and thinning away to nothing.
        void CrescentRing(float x, float y, float r, Color rim, float life)
        {
            float a0 = Random.Range(0f, 360f), spin = Random.Range(-50f, 50f) * Knob(q => q.crescentSpin);
            for (int i = 0; i < 2; i++)
            {
                float d0 = i * 180 + 15 + Random.Range(-10f, 10f), d1 = i * 180 + 160 + Random.Range(-10f, 10f);
                var mesh = ArcMesh(d0, d1, rim, 1, 1);
                float delay = i * Mathf.Min(1.5f, Stagger);
                MeshFx(mesh, Color.white, false, life, (fx, t) =>
                {
                    float f = t * life - delay;
                    float e = Mathf.Clamp01(f / Mathf.Max(1, life - delay));
                    float open = 1 - (1 - e) * (1 - e);
                    float radius = r * (0.6f + 0.9f * open), band = Mathf.Max(0.02f, 1 - Mathf.Pow(e, 0.8f));
                    ArcMesh(d0, d1, rim, radius, band, mesh); // (re-shaped every frame: wider, thinner)
                    fx.go.transform.localPosition = new Vector3(x, y, -3.3f);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, a0 + spin * open);
                    fx.go.transform.localScale = Vector3.one;
                    fx.mat.SetColor("_Color", new Color(1, 1, 1, f < 0 ? 0 : 1));
                }, owned: true, vertexColors: true);
            }
        }

        // An arc from d0 to d1 degrees at `radius`, its band `band` of its full thickness, white edged in `rim`; into `into`
        // (just its vertices: an existing arc re-shaped) or a new mesh.
        static Mesh ArcMesh(float d0, float d1, Color rim, float radius, float band, Mesh into = null)
        {
            const int n = 28;
            float[] off = { -0.2f, -0.12f, -0.04f, 0.07f, 0.14f, 0.22f };   // across the band (a fraction of the radius)
            var glow = new Color(rim.r, rim.g, rim.b, 0);
            Color[] col = { new Color(rim.r, rim.g, rim.b, 0.0f), rim, Color.white, Color.white, rim, glow };
            var v = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = Mathf.Lerp(d0, d1, u) * Mathf.Deg2Rad;
                // thick in the middle, pointed at both ends (clamped: sin(PI) in floats is a hair below 0, and a negative to the
                // 0.8 is NaN: every arc's end vertices were NaN, its bounds invalid)
                float w = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.8f) * band;
                var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                for (int j = 0; j < off.Length; j++) v.Add(radial * radius * (1 + off[j] * 0.6f * w));
            }
            if (into != null)
            {
                into.SetVertices(Finite(v));
                into.RecalculateBounds();
                return into;
            }
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                for (int j = 0; j < off.Length; j++) c.Add(col[j]);
                if (i == 0) continue;
                int b0 = (i - 1) * off.Length, b1 = i * off.Length;
                for (int j = 0; j < off.Length - 1; j++)
                    t.AddRange(new[] { b0 + j, b1 + j, b0 + j + 1, b0 + j + 1, b1 + j, b1 + j + 1 });
            }
            var m = Built("arc", v, c, t);
            m.MarkDynamic();
            return m;
        }

        // A long thin tapered line of light through (x, y): a white core in `c`. It shoots out from its middle, holds `hold`
        // frames, then slides on outward along itself (`flip`: the other way) thinning away over `go` frames.
        void Needle(float x, float y, float ang, float len, float wid, Color c, float hold, float go, bool flip)
        {
            var mesh = NeedleMesh(c);
            float life = hold + go, slide = len * Random.Range(0.35f, 0.6f) * (flip ? -1 : 1);
            var d = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0);
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float f = t * life, l = f < 2 ? 0.3f + 0.35f * f : 1, e = f <= hold ? 0 : (f - hold) / go;
                fx.go.transform.localPosition = new Vector3(x, y, -3.5f) + d * slide * (1 - (1 - e) * (1 - e));
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                fx.go.transform.localScale = new Vector3(len * l * (1 + 0.25f * e), wid * Mathf.Max(0.03f, 1 - e), 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, e < 0.85f ? 1 : (1 - e) / 0.15f));
            }, owned: true, vertexColors: true);
        }

        static Mesh NeedleMesh(Color c)
        {
            float[] us = { -0.5f, -0.3f, 0f, 0.3f, 0.5f }; // along (its middle at 0), tapering to points at both ends
            float[] across = { -1.6f, -1f, 0, 1f, 1.6f };
            Color[] col = { new Color(c.r, c.g, c.b, 0), c, Color.white, c, new Color(c.r, c.g, c.b, 0) };
            var v = new List<Vector3>();
            var cc = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i < us.Length; i++)
            {
                float u = us[i], hw = Mathf.Max(0.0001f, 0.5f * (1 - Mathf.Abs(u) * 2));
                for (int j = 0; j < across.Length; j++)
                {
                    v.Add(new Vector3(u, across[j] * hw, 0));
                    cc.Add(col[j]);
                }
                if (i == 0) continue;
                int b0 = (i - 1) * across.Length, b1 = i * across.Length;
                for (int j = 0; j < across.Length - 1; j++)
                    t.AddRange(new[] { b0 + j, b1 + j, b0 + j + 1, b0 + j + 1, b1 + j, b1 + j + 1 });
            }
            return Built("needle", v, cc, t);
        }

        // Small round white dots flying out (mostly the way they're sent), slowing and shrinking away.
        void Dots(float x, float y, Vector2 dir, float spread, int n, float r)
        {
            for (int i = 0; i < n; i++)
            {
                var d = (Vector2)(Quaternion.Euler(0, 0, Random.Range(-80f, 80f)) * (Random.value < 0.7f ? dir : -dir));
                float sp = spread * Random.Range(0.06f, 0.14f), life = Vary(10, 17) * Knob(q => q.linger), s = r * Random.Range(0.6f, 1.3f);
                var p = new Vector3(x, y, -3.45f);
                MeshFx(DiscMesh(), Color.white, false, life, (fx, t) =>
                {
                    float f = t * life;
                    fx.go.transform.localPosition = p + (Vector3)(d * sp * (1 - Mathf.Pow(0.82f, f)) / 0.18f);
                    fx.go.transform.localScale = Vector3.one * s * Mathf.Max(0.05f, 1 - t);
                    fx.mat.SetColor("_Color", new Color(1, 1, 1, 1));
                });
            }
        }

        // The spray: white jagged wedges thrown out the way they fly, stretching out and thinning across as they go.
        void Spray(float x, float y, Vector2 dir, float reach, float life)
        {
            const int n = 120;
            var r = new float[n];
            int wedges = 5;
            var wa = new float[wedges];
            var wl = new float[wedges];
            for (int i = 0; i < wedges; i++) { wa[i] = Random.Range(-0.45f, 0.45f); wl[i] = Random.Range(0.55f, 1f); }
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, best = 0;
                for (int q = 0; q < wedges; q++)
                {
                    float d = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, wa[q] * Mathf.Rad2Deg)) / 9f;
                    if (d < 1) best = Mathf.Max(best, wl[q] * (1 - d));
                }
                r[i] = 0.04f + best;
            }
            var shade = new Color(0.82f, 0.87f, 0.95f);
            var mesh = PolarMesh(r, Color.white, Color.white, shade, shade, 0.3f, 0.7f, 0);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float e = 1 - (1 - t) * (1 - t);
                fx.go.transform.localPosition = new Vector3(x, y, -3.2f) + new Vector3(dir.x, dir.y, 0) * reach * 0.35f * e;
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                fx.go.transform.localScale = new Vector3(reach * (0.5f + 0.9f * e), reach * (0.5f + 0.3f * e) * Mathf.Max(0.03f, 1 - t), 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, t < 0.8f ? 1 : (1 - t) / 0.2f));
            }, owned: true, vertexColors: true);
        }

        // --- Mesh building ------------------------------------------------------------------------------------------
        // A shape round its middle from its outline's radius at n even angles, in rings: the heart (core colour) out to
        // coreK of the radius, the body (mid) to midK, the edge colour at the outline, and if haloK > 1 a soft glow out to
        // haloK of it (fading to `halo`).
        static Mesh PolarMesh(float[] r, Color core, Color mid, Color edge, Color halo, float coreK, float midK, float haloK)
        {
            int n = r.Length;
            var ks = new List<float> { coreK, midK, 1 };
            var cs = new List<Color> { core, mid, edge };
            if (haloK > 1) { ks.Add(haloK); cs.Add(halo); }
            var v = new List<Vector3> { Vector3.zero };
            var c = new List<Color> { core };
            var t = new List<int>();
            for (int ring = 0; ring < ks.Count; ring++)
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n;
                    v.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * r[i] * ks[ring]);
                    c.Add(cs[ring]);
                }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                t.AddRange(new[] { 0, 1 + j, 1 + i });
                for (int ring = 1; ring < ks.Count; ring++)
                {
                    int a = 1 + (ring - 1) * n, b = 1 + ring * n;
                    t.AddRange(new[] { a + i, a + j, b + i, a + j, b + j, b + i });
                }
            }
            return Built("polar", v, c, t);
        }

        // An effect mesh's points with any NaN / infinite one put at the middle (a bad number there makes its bounds invalid:
        // "abnormal mesh bounds", and the camera's view broken)
        static List<Vector3> Finite(List<Vector3> v)
        {
            for (int i = 0; i < v.Count; i++)
            {
                var p = v[i];
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) || float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z))
                    v[i] = Vector3.zero;
            }
            return v;
        }

        static Mesh Built(string name, List<Vector3> v, List<Color> c, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(Finite(v));
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
