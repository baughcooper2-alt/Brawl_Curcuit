// The hit marks for blunt blows and blades, and the light landing (EffectsView's part), rebuilt from Super Smash Bros.
// Ultimate's, studied frame by frame in slow-motion clips (Mario's punch on Bowser, Donkey Kong's punch and a kick on Samus;
// Ike's, Pit's and Link's sword hits; Mario and Samus landing after a short launch).
//
// BLUNT (fists, feet, clubs: the default, rock and metal styles; BluntMark), in order:
//   1. the STAR: a glowing red four-pointed star, two opposite points much longer than the other two, turning 90 degrees as
//      it swells a little; once round, its long points draw in to the short ones' length and it fades. A big faint red GLOW
//      on the stage behind the fighters round the point;
//   2. as the star finishes turning, the BURST: a big yellow-orange shape (sharp points joined by inward curves, each its own
//      curvature, a red-orange glow round it) swelling out of the middle and blasting apart into three pieces: one toward the
//      one hit and up, two back up and back down. A red RING forms round the star and breaks up;
//   3. once the star is gone: bright blue STREAKS out of the middle every way, each its own length and speed; a thin white
//      spinning RING (a shockwave seen edge-on, across the blow) widening and thinning away; the WIND: one big faint white
//      sharp shape blasting toward the one hit, quick; and the three pieces break into smaller sharp pieces that fly on,
//      stretching thinner until they're slivers and gone;
//   4. as it all goes, little sparkles in different colours twinkle round it.
//
// BLADE (the slash style; BladeMark): a bright sharp yellow burst edged in a lime-green glow explodes out of the point, mostly
// three ways: the biggest part on along the swing and up, leaning the way it sends them; one back along the blade's path; one
// across. They hold a moment, then fly apart into smaller jagged pieces. Brief orange streaks shoot out of the middle the way
// they're sent, a few at a time; a long thin green line runs through the point along the swing; white dots fly. Its shape and
// direction follow the swing (CombatFeel.SwingDir: the way the blade was moving as it struck). A preset's own colours turn
// it (Jack Sparrow's purple: burst, edge, glow and streaks from its burst / tip / rim / line colours).
//
// LIGHT LANDING (SoftLanding): falling flat after a short launch: a sharp upward burst of white points out of the floor, its
// points opening out flatter and flatter, a quick flat shockwave at its base, big smoke puffs pushed out along the floor. A
// hard fall keeps the coloured floor slam (EffectsView.Extra.cs FloorSlam).
//
// Every mark varies: each piece's size, angle and curvature and how many small pieces break off are picked anew each hit.
// An effect preset (AttackEffectProfile) sizes, counts and times the pieces with the knobs the hit mark always had: star,
// starShortPoints, starSpin, starGlow; burst, petals (how many points and small pieces), petalWidth, petalFan, backPetals,
// jagged, petalFly, petalThin, core, ink (the glow round the burst); crescents (the red ring), crescentSpin; lines and
// lineLength (the blue / orange streaks, a blade's green line); dots; extraStars (the twinkles); wash / washSize (the red
// glow); shockRings (the white ring); spray (the wind); hold, linger, stagger. Every shape is a mesh built here with vertex
// colours (the Trail shader), alpha-blended.
using System.Collections.Generic;
using BrawlCircuit.Feel;
using BrawlCircuit.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BrawlCircuit.View
{
    public partial class EffectsView
    {
        // --- Shapes ------------------------------------------------------------------------------------------------------
        // A spiky shape round (0, 0): sharp points joined by flanks that curve inward (each its own curve), dipping to a valley
        // between each pair. Its numbers are picked once and the outline can be drawn again with the points moved (the light
        // landing opening out) without changing the mesh's layout.
        class Spiky
        {
            public readonly float[] a, len;          // each point's angle (radians, counter-clockwise) and length
            public readonly float[] valleyAt, depth; // the valley after each point: where between it and the next (0..1), how deep (a share of the shorter one)
            public readonly float[] bendOut, bendIn; // its two flanks' inward curve (0 straight .. 0.7 deep)
            public const int Steps = 4;              // outline points along each flank

            public Spiky(int n)
            {
                a = new float[n]; len = new float[n]; valleyAt = new float[n]; depth = new float[n]; bendOut = new float[n]; bendIn = new float[n];
                for (int i = 0; i < n; i++) valleyAt[i] = Random.Range(0.3f, 0.7f);
            }

            public int Count => a.Length;

            // Round in angle order (the outline goes round once, counter-clockwise).
            public void Sort()
            {
                int n = a.Length;
                for (int i = 0; i < n; i++) a[i] = Mathf.Repeat(a[i], Mathf.PI * 2);
                for (int i = 1; i < n; i++)
                    for (int j = i; j > 0 && a[j - 1] > a[j]; j--)
                    {
                        (a[j - 1], a[j]) = (a[j], a[j - 1]);
                        (len[j - 1], len[j]) = (len[j], len[j - 1]);
                    }
            }

            public void Outline(List<Vector2> o)
            {
                o.Clear();
                int n = a.Length;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    float a0 = a[i], a1 = a[j] + (j == 0 ? Mathf.PI * 2 : 0);
                    var p0 = Polar(a0, len[i]);
                    var p2 = Polar(a1, len[j]);
                    var v = Polar(Mathf.Lerp(a0, a1, valleyAt[i]), Mathf.Min(len[i], len[j]) * depth[i]);
                    o.Add(p0);
                    Flank(o, p0, v, bendOut[i], true);
                    Flank(o, v, p2, bendIn[i], false);
                }
            }

            // A flank from `from` to `to`, curving in toward the middle by `bend` (its end point only if `end`).
            static void Flank(List<Vector2> o, Vector2 from, Vector2 to, float bend, bool end)
            {
                var mid = (from + to) * 0.5f;
                float m = mid.magnitude, pull = Mathf.Min(bend * (to - from).magnitude * 0.6f, m * 0.8f);
                var ctrl = m > 1e-5f ? mid * (1 - pull / m) : mid;
                for (int k = 1; k <= (end ? Steps : Steps - 1); k++)
                {
                    float u = k / (float)Steps;
                    o.Add((1 - u) * (1 - u) * from + 2 * (1 - u) * u * ctrl + u * u * to);
                }
            }

            static Vector2 Polar(float ang, float r) => new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
        }

        // A cluster of sharp points fanned round `dir` (radians): `points` of them within +/-fan (the first, the longest, near
        // dir), lengths lo..1, and `back` short ones (about backLen) round the rest so its base is round; valleys deepLo..deepHi
        // of the shorter point, flanks curving in by bendLo..bendHi.
        static Spiky Cluster(float dir, float fan, int points, float lo, int back, float backLen, float deepLo, float deepHi, float bendLo, float bendHi)
        {
            var s = new Spiky(points + back);
            for (int i = 0; i < points; i++)
            {
                s.a[i] = dir + (i == 0 ? Random.Range(-0.15f, 0.15f) : Random.Range(-1f, 1f)) * fan;
                s.len[i] = i == 0 ? 1 : Random.Range(lo, 1f);
            }
            float span = Mathf.PI * 2 - 2 * fan; // (the back: what the fan doesn't cover, shared evenly so no gap reaches half a turn)
            for (int i = 0; i < back; i++)
            {
                s.a[points + i] = dir + fan + span * (i + 1) / (back + 1) + Random.Range(-0.12f, 0.12f);
                s.len[points + i] = backLen * Random.Range(0.75f, 1.25f);
            }
            for (int i = 0; i < s.Count; i++)
            {
                s.depth[i] = Random.Range(deepLo, deepHi);
                s.bendOut[i] = Random.Range(bendLo, bendHi);
                s.bendIn[i] = Random.Range(bendLo, bendHi);
            }
            s.Sort();
            return s;
        }

        // A shape's colours: its middle, most of it, its outline, the glow round it (glowW wide, in the shape's units).
        struct ShapeColors { public Color core, body, edge, glow; public float glowW; }

        static readonly List<Vector2> outlineBuf = new List<Vector2>();
        static readonly float[] ShapeRings = { 0.3f, 0.86f, 1f };

        // A filled shape from its outline (round (0, 0), counter-clockwise): core at the middle, body most of the way out, the
        // edge colour at the outline, then the glow fading out to clear. into: an existing one re-shaped (the same outline
        // length).
        static Mesh ShapeMesh(List<Vector2> o, ShapeColors c, Mesh into = null)
        {
            int n = o.Count;
            var v = new List<Vector3>(1 + n * 5) { Vector3.zero };
            for (int ring = 0; ring < ShapeRings.Length; ring++)
                for (int i = 0; i < n; i++) v.Add(o[i] * ShapeRings[ring]);
            for (int g = 1; g <= 2; g++)
                for (int i = 0; i < n; i++)
                {
                    var t = o[(i + 1) % n] - o[(i + n - 1) % n];
                    var nrm = new Vector2(t.y, -t.x).normalized;
                    v.Add(o[i] + nrm * c.glowW * (g == 1 ? 0.35f : 1));
                }
            if (into != null)
            {
                into.SetVertices(v);
                into.RecalculateBounds();
                return into;
            }
            var glowIn = new Color(c.glow.r, c.glow.g, c.glow.b, c.glow.a * 0.75f);
            var glowOut = new Color(c.glow.r, c.glow.g, c.glow.b, 0);
            Color[] ringCol = { c.core, c.body, c.edge, glowIn, glowOut };
            var cols = new List<Color>(v.Count) { c.core };
            foreach (var rc in ringCol)
                for (int i = 0; i < n; i++) cols.Add(rc);
            var tris = new List<int>(n * 27);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                tris.AddRange(new[] { 0, 1 + j, 1 + i });
                for (int ring = 1; ring < ringCol.Length; ring++)
                {
                    int r0 = 1 + (ring - 1) * n, r1 = 1 + ring * n;
                    tris.AddRange(new[] { r0 + i, r0 + j, r1 + i, r0 + j, r1 + j, r1 + i });
                }
            }
            var m = Built("shape", v, cols, tris);
            m.MarkDynamic();
            return m;
        }

        static Mesh ShapeMesh(Spiky s, ShapeColors c)
        {
            s.Outline(outlineBuf);
            return ShapeMesh(outlineBuf, c, null);
        }

        // How fast a hit's mark plays: a light hit's quicker, a heavy hit's (a long hitstop) longer.
        static float MarkPace(float hitlag) => Mathf.Lerp(0.75f, 1.25f, Mathf.Clamp01(hitlag / 16f));

        // --- Blunt -------------------------------------------------------------------------------------------------------
        // The blunt styles (fists, feet, clubs, metal): no style, the default, rock and metal. The rest are elements.
        static bool BluntStyle(string style) => string.IsNullOrEmpty(style) || style == "default" || style == "rock" || style == "metal";

        static readonly Color[] TwinkleColors =
        {
            new Color(1f, 0.92f, 0.3f), new Color(0.45f, 1f, 0.45f), Color.white, new Color(0.45f, 0.9f, 1f), new Color(1f, 0.5f, 0.8f),
        };

        // x, y: the point of contact; blow: the way the strike came in; dir: the way it sends them; body: the one hit's height
        // (times the mark's scale); k: its strength 0..1; hitlag: its hitstop in frames.
        void BluntMark(float x, float y, Vector2 blow, Vector2 dir, float body, float k, float hitlag, SmashColors pal,
                       bool strong, bool medium, bool multi, bool jab)
        {
            float across = Mathf.Atan2(blow.y, blow.x) * Mathf.Rad2Deg + 90; // the star's long points start across the blow
            float star = Knob(q => q.star);
            if (multi)
            {
                // a rapid run: just a tiny quick star and a dot or two
                if (star > 0) Sparkle(x, y, body * 0.22f * star, across + Random.Range(-30f, 30f), pal.rim, 1, 3, 0.7f);
                Dots(x, y, dir, body * 0.3f, Mathf.RoundToInt(2 * Knob(q => q.dots)), body * 0.025f);
                return;
            }
            float size = body * (jab ? 0.32f + 0.15f * k : strong ? 0.75f + 0.4f * k : medium ? 0.55f + 0.3f * k : 0.4f + 0.25f * k);
            float p = MarkPace(hitlag), hold = Knob(q => q.hold), L = Knob(q => q.linger);
            // the beats: the star turns (spin), draws its long points in (draw) and goes (fade); the burst and red ring come
            // as it finishes turning (tB), the streaks, white ring and wind once it's going (tS)
            float spin = 3f * p * hold, draw = 1.8f * p * hold, fade = 3f * p * L;
            float tB = spin, tS = spin + draw + 0.4f * fade;
            // 1. the big faint red glow behind them, and the star
            float wash = Knob(q => q.wash);
            if (wash > 0)
                RedGlow(x, y, size * (strong ? 2.6f : medium ? 2.1f : 1.6f) * Knob(q => q.washSize), Color.Lerp(pal.rim, pal.tint, 0.35f),
                        spin + draw + fade + 4 * p, wash * (strong ? 1 : medium ? 0.8f : jab ? 0.45f : 0.6f));
            if (star > 0)
            {
                float shortPts = look != null ? look.starShortPoints : 0.5f;
                TurningStar(x, y, size * star * (strong ? 0.95f : 0.85f), across + Random.Range(-30f, 30f), shortPts, pal.rim, spin, draw, fade);
            }
            // 2. the burst blasting apart, the red ring
            float burst = Knob(q => q.burst);
            if (burst > 0)
            {
                float reach = size * burst * (jab ? 0.65f : strong ? 1.05f : medium ? 0.9f : 0.75f);
                Later(tB, () => BluntBurst(x, y, blow, reach, pal, strong, jab, p));
            }
            float cres = Knob(q => q.crescents);
            if (!jab && cres > 0) Later(tB, () => RedRing(x, y, size * cres * (strong ? 0.55f : medium ? 0.48f : 0.4f), pal.rim, (6 + 3 * k) * p * L));
            // 3. the blue streaks every way, the white spinning ring, the wind
            int streaks = Mathf.RoundToInt((jab ? 2 : strong ? 11 : medium ? 7 : 4) * Knob(q => q.lines) * Random.Range(0.85f, 1.2f));
            float lineLen = Knob(q => q.lineLength);
            for (int i = 0; i < streaks; i++)
            {
                float ang = Random.Range(0f, 360f), len = size * Random.Range(0.45f, 1.5f) * lineLen, wid = size * Random.Range(0.035f, 0.06f);
                float travel = size * Random.Range(0.35f, 1.2f), life = Random.Range(5f, 9f) * p * L;
                var c = Random.value < 0.75f ? pal.needleA : Color.Lerp(pal.needleA, Color.white, 0.45f);
                Later(tS + Vary(0, 2.5f) * p, () => LightStreak(x, y, ang, len, wid, travel, life, c, -3.5f));
            }
            float bd = Mathf.Atan2(blow.y, blow.x) * Mathf.Rad2Deg;
            float rings = Knob(q => q.shockRings);
            if ((strong || medium) && rings > 0)
            {
                float r = size * rings * (strong ? 1.05f : 0.85f), life = (8 + 3 * k) * p * L;
                Later(tS, () => SpinRing(x, y, bd, r, life));
                if (strong) Later(tS + 1.5f * p, () => SpinRing(x, y, bd, r * 0.8f, life * 0.9f));
            }
            float spray = Knob(q => q.spray);
            if (!jab && spray > 0)
            {
                float reach = size * spray * (strong ? 1.35f : medium ? 1.15f : 0.85f), ang = bd + Random.Range(-12f, 12f);
                Later(tS - 1, () => WindBlast(x, y, ang, reach, (strong ? 8 : 6.5f) * p * L));
            }
            // 4. the twinkles as it goes, and a few dots
            int tw = Mathf.RoundToInt((jab ? 1 : strong ? Random.Range(3, 6) : medium ? Random.Range(2, 4) : Random.Range(1, 3)) * Knob(q => q.extraStars));
            for (int i = 0; i < tw; i++)
            {
                var o = Random.insideUnitCircle * size * 1.15f;
                float s = body * Random.Range(0.05f, 0.09f) * (strong ? 1.15f : 1), rot = Random.Range(0f, 90f), life = Random.Range(5f, 8f);
                var c = TwinkleColors[Random.Range(0, TwinkleColors.Length)];
                Later(tS + Vary(2, 9) * p, () => Twinkle(x + o.x, y + o.y, s, c, life, rot));
            }
            int dots = Mathf.RoundToInt((strong ? 3 : medium ? 2 : 1) * Knob(q => q.dots));
            if (dots > 0) Later(tS, () => Dots(x, y, dir, size * Knob(q => q.dotSpeed), dots, body * 0.025f));
        }

        // The big faint glow on the stage behind the fighters round the hit (Smash's red), for the first beats.
        void RedGlow(float x, float y, float r, Color c, float life, float amount)
        {
            MeshFx(GlowDiscMesh(), c, false, life, (fx, t) =>
            {
                float f = t * life, a = f < 1 ? f : t < 0.55f ? 1 : 1 - (t - 0.55f) / 0.45f;
                fx.go.transform.localPosition = new Vector3(x, y, 40);
                fx.go.transform.localScale = Vector3.one * r * (0.85f + 0.25f * t);
                fx.mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.42f * amount * a));
            }, vertexColors: true);
        }

        // The red star: long points across, turning 90 degrees over `spin` frames as it swells a little; then its long points
        // draw in to the short ones' length (`draw` frames) and it shrinks and fades (`fade`).
        void TurningStar(float x, float y, float size, float ang, float shortPts, Color rim, float spin, float draw, float fade)
        {
            var mesh = SparkleMesh(shortPts, rim, Knob(q => q.starGlow));
            float turn = 90 * (Random.value < 0.5f ? 1 : -1) * Knob(q => q.starSpin), life = spin + draw + fade;
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float f = t * life;
                float u = Mathf.Clamp01(f / spin), turned = 1 - (1 - u) * (1 - u);
                float w = Mathf.Clamp01((f - spin) / draw), g = Mathf.Clamp01((f - spin - draw) / fade);
                float longK = Mathf.Lerp(1, shortPts, w * w * (3 - 2 * w)); // (x runs along the long points)
                float s = size * (0.72f + 0.33f * turned) * (1 - 0.55f * g);
                fx.go.transform.localPosition = new Vector3(x, y, -3.4f);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang + turn * turned + 0.15f * turn * g);
                fx.go.transform.localScale = new Vector3(s * longK, s, 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, g < 0.3f ? 1 : 1 - (g - 0.3f) / 0.7f));
            }, owned: true, vertexColors: true);
        }

        // The burst: a heart swelling out of the middle and three sharp pieces blasting apart from it (toward the one hit and
        // up, back up, back down; a jab's two), each breaking into smaller sharp pieces. reach: the biggest piece's length.
        void BluntBurst(float x, float y, Vector2 blow, float reach, SmashColors pal, bool strong, bool jab, float p)
        {
            var c = new ShapeColors
            {
                core = pal.heart, body = pal.body, edge = pal.tip,
                glow = Color.Lerp(pal.rim, pal.ink, 0.25f), glowW = 0.06f * Knob(q => q.ink),
            };
            float b = Mathf.Atan2(blow.y, blow.x), up = blow.x >= 0 ? 1 : -1; // (turning by `up` tips a direction upward)
            float backK = Knob(q => q.backPetals), wid = Knob(q => q.petalWidth);
            var pieces = new List<(float a, float k)> { (b + up * Random.Range(0.2f, 0.55f), 1f) };
            if (backK > 0)
            {
                pieces.Add((b + Mathf.PI - up * Random.Range(0.45f, 0.95f), Random.Range(0.62f, 0.85f) * Mathf.Min(1, backK)));
                if (!jab) pieces.Add((b + Mathf.PI + up * Random.Range(0.45f, 0.95f), Random.Range(0.5f, 0.75f) * Mathf.Min(1, backK)));
            }
            if (strong) // (now and then a smaller fourth or fifth)
                for (int i = Random.Range(0, 3); i > 0; i--) pieces.Add((Random.Range(0f, Mathf.PI * 2), Random.Range(0.35f, 0.5f)));
            // the heart: a round spiky blob bridging them at first, shrinking away as they leave
            float core = Knob(q => q.core);
            if (core > 0)
            {
                var hs = Cluster(Random.Range(0f, 6.3f), Mathf.PI * 0.85f, Random.Range(6, 9), 0.55f, 1, 0.5f, 0.45f, 0.65f, 0.1f, 0.35f);
                var mesh = ShapeMesh(hs, c);
                float hr = reach * 0.42f * core, life = 4.5f * p;
                MeshFx(mesh, Color.white, false, life, (fx, t) =>
                {
                    float f = t * life, s = f < 1.5f ? 0.45f + 0.37f * f : Mathf.Max(0.02f, 1 - (f - 1.5f) / (life - 1.5f));
                    fx.go.transform.localPosition = new Vector3(x, y, -3.05f);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, f * 6);
                    fx.go.transform.localScale = new Vector3(hr * s, hr * s, 1);
                }, owned: true, vertexColors: true);
            }
            int pts = Mathf.Max(2, Mathf.RoundToInt((jab ? 2 : 3) * Knob(q => q.jagged)));
            for (int i = 0; i < pieces.Count; i++)
            {
                var (a, sk) = pieces[i];
                float len = reach * sk;
                var s = Cluster(0, 0.9f * Knob(q => q.petalFan) * Random.Range(0.8f, 1.15f), pts + Random.Range(0, 3), 0.4f, 3, 0.22f, 0.45f, 0.72f, 0.1f, 0.5f);
                int shards = Mathf.RoundToInt((jab ? Random.Range(1, 3) : Random.Range(2, 5) + (strong ? 1 : 0)) * Knob(q => q.petals));
                BurstPiece(x, y, a, len, len * Random.Range(0.8f, 1f) * wid, s, c, Vary(4, 6) * p * Knob(q => q.hold), p, shards, false, -3.0f - i * 0.002f);
            }
        }

        // One piece of a burst: swelling out at (x, y) and flying out along `ang` (radians), `len` long and `wide` across; at
        // `split` frames it breaks into `shards` smaller sharp pieces flying on (bolt: a blade's jagged slivers) as it shrinks
        // away.
        void BurstPiece(float x, float y, float ang, float len, float wide, Spiky s, ShapeColors c, float split, float p, int shards, bool bolt, float z)
        {
            var mesh = ShapeMesh(s, c);
            float deg = ang * Mathf.Rad2Deg, speed = len * Random.Range(0.08f, 0.12f) * Knob(q => q.petalFly);
            var d = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0);
            float go = 2.5f * p, life = split + go, wob = Random.Range(0f, 6f);
            float Flown(float f) => speed * (1 - Mathf.Pow(0.82f, f)) / 0.18f;
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float f = t * life;
                float pop = f < 2 ? 0.35f + 0.35f * f : 1.05f - 0.05f * Mathf.Min(1, (f - 2) / 2); // (swells out a touch past full)
                float e = f <= split ? 0 : (f - split) / go;
                fx.go.transform.localPosition = new Vector3(x, y, z) + d * Flown(f);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, deg + Mathf.Sin(f * 1.1f + wob) * 3);
                fx.go.transform.localScale = new Vector3(len * pop * (1 - 0.5f * e), wide * pop * (1 - 0.85f * e), 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, 1 - e * e));
            }, owned: true, vertexColors: true);
            if (shards <= 0) return;
            Later(split, () =>
            {
                var at = new Vector2(x, y) + (Vector2)d * Flown(split);
                float keep = speed * Mathf.Pow(0.82f, split);
                var rot = Quaternion.Euler(0, 0, deg);
                for (int i = 0; i < shards; i++)
                {
                    // off one of its points (the longer ones more often), on the way that point goes
                    int tip = Random.Range(0, s.Count);
                    for (int tries = 0; tries < 3 && s.len[tip] < 0.45f; tries++) tip = Random.Range(0, s.Count);
                    float ta = s.a[tip], along = s.len[tip] * Random.Range(0.35f, 0.7f);
                    var local = new Vector2(Mathf.Cos(ta) * along * len, Mathf.Sin(ta) * along * wide);
                    var pos = at + (Vector2)(rot * local);
                    float sa = deg + Mathf.Atan2(Mathf.Sin(ta) * wide, Mathf.Cos(ta) * len) * Mathf.Rad2Deg + Random.Range(-14f, 14f);
                    float sz = len * Mathf.Max(0.3f, s.len[tip]) * Random.Range(0.28f, 0.5f);
                    float sp = keep + len * Random.Range(0.035f, 0.07f), life2 = Vary(6, 10) * p * Knob(q => q.linger);
                    var shape = bolt
                        ? Cluster(0, 0.3f, Random.Range(2, 4), 0.3f, 2, Random.Range(0.4f, 0.6f), 0.25f, 0.45f, 0.2f, 0.55f)
                        : Cluster(0, 0.38f, Random.Range(2, 4), 0.4f, 2, 0.3f, 0.3f, 0.5f, 0.15f, 0.5f);
                    Shard(pos.x, pos.y, sa, sp, sz, sz * Random.Range(bolt ? 0.4f : 0.5f, bolt ? 0.55f : 0.75f), life2, shape, c, z - 0.01f);
                }
            });
        }

        // A small sharp piece broken off a burst: flying from (x, y) along `ang` (degrees) at `speed` (slowing), `len` by
        // `wide`, stretching longer and thinner until it's a sliver and gone.
        void Shard(float x, float y, float ang, float speed, float len, float wide, float life, Spiky s, ShapeColors c, float z)
        {
            var mesh = ShapeMesh(s, c);
            var d = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0);
            float thin = Mathf.Max(0.2f, Knob(q => q.petalThin)) * Random.Range(0.85f, 1.2f);
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float f = t * life, pop = f < 1 ? 0.6f + 0.4f * f : 1;
                float acrossK = Mathf.Max(0.03f, 1 - Mathf.Pow(Mathf.Clamp01(t * thin), 1.3f));
                fx.go.transform.localPosition = new Vector3(x, y, z) + d * speed * (1 - Mathf.Pow(0.84f, f)) / 0.16f;
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                fx.go.transform.localScale = new Vector3(len * pop * (1 + 0.35f * t), wide * pop * acrossK, 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, t < 0.8f ? 1 : (1 - t) / 0.2f));
            }, owned: true, vertexColors: true);
        }

        // The red ring round the star: three arcs (white at their heart, edged in `rim`) opening out and breaking up.
        void RedRing(float x, float y, float r, Color rim, float life)
        {
            float a0 = Random.Range(0f, 360f), spin = Random.Range(-40f, 40f) * Knob(q => q.crescentSpin);
            for (int i = 0; i < 3; i++)
            {
                float d0 = a0 + i * 120 + Random.Range(4f, 12f), d1 = a0 + (i + 1) * 120 - Random.Range(4f, 12f);
                var mesh = ArcMesh(d0, d1, rim, r, 1);
                MeshFx(mesh, Color.white, false, life, (fx, t) =>
                {
                    float open = 1 - (1 - t) * (1 - t);
                    ArcMesh(d0, d1, rim, r * (0.7f + 0.45f * open), Mathf.Max(0.02f, 1.2f * (1 - Mathf.Pow(t, 0.7f))), mesh);
                    fx.go.transform.localPosition = new Vector3(x, y, -3.3f);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, spin * open);
                    fx.go.transform.localScale = Vector3.one;
                    fx.mat.SetColor("_Color", new Color(1, 1, 1, t < 0.7f ? 1 : (1 - t) / 0.3f));
                }, owned: true, vertexColors: true);
            }
        }

        // A streak of light out of (x, y) along `ang` (degrees): a white core in `c`, growing out to `len` as it shoots
        // `travel` further out, thinning and shortening away over `life` frames.
        void LightStreak(float x, float y, float ang, float len, float wid, float travel, float life, Color c, float z)
        {
            var mesh = NeedleMesh(c);
            var d = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0);
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float f = t * life, g = Mathf.Min(1, f / 1.5f), e = 1 - (1 - t) * (1 - t);
                float l = len * (0.35f + 0.65f * g) * (1 - 0.45f * t);
                fx.go.transform.localPosition = new Vector3(x, y, z) + d * (l * 0.5f + travel * e);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                fx.go.transform.localScale = new Vector3(l, wid * Mathf.Max(0.05f, 1 - t * t), 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, t < 0.75f ? 1 : (1 - t) / 0.25f));
            }, owned: true, vertexColors: true);
        }

        // The thin white shockwave: a broken ring seen edge-on (squashed along the blow, `blowDeg`), its two arcs spinning
        // round it as it widens and thins away.
        void SpinRing(float x, float y, float blowDeg, float r, float life)
        {
            var rim = new Color(0.78f, 0.9f, 1f);
            float a0 = Random.Range(0f, 360f), gap = Random.Range(25f, 55f), spin = Random.Range(140f, 220f) * (Random.value < 0.5f ? 1 : -1);
            float squash = Random.Range(0.32f, 0.45f);
            for (int i = 0; i < 2; i++)
            {
                float d0 = a0 + i * 180 + gap / 2, d1 = a0 + i * 180 + 180 - gap / 2;
                var mesh = ArcMesh(d0, d1, rim, r * 0.25f, 0.3f);
                MeshFx(mesh, Color.white, false, life, (fx, t) =>
                {
                    float e = 1 - (1 - t) * (1 - t), off = spin * e;
                    ArcMesh(d0 + off, d1 + off, rim, r * (0.25f + 0.85f * e), 0.3f * Mathf.Max(0.05f, 1 - Mathf.Pow(t, 0.8f)), mesh);
                    fx.go.transform.localPosition = new Vector3(x, y, -3.3f);
                    fx.go.transform.localRotation = Quaternion.Euler(0, 0, blowDeg);
                    fx.go.transform.localScale = new Vector3(squash, 1, 1);
                    fx.mat.SetColor("_Color", new Color(1, 1, 1, t < 0.7f ? 1 : (1 - t) / 0.3f));
                }, owned: true, vertexColors: true);
            }
        }

        // The wind: one big faint white sharp shape blasting out along `ang` (degrees), quick, stretching and thinning away.
        void WindBlast(float x, float y, float ang, float reach, float life)
        {
            var s = Cluster(0, 0.55f, Random.Range(4, 7), 0.45f, 2, 0.12f, 0.35f, 0.55f, 0.15f, 0.5f);
            var mesh = ShapeMesh(s, new ShapeColors
            {
                core = new Color(1, 1, 1, 0.62f), body = new Color(1, 1, 1, 0.55f), edge = new Color(0.88f, 0.92f, 0.97f, 0.5f),
                glow = new Color(0.9f, 0.94f, 1f, 0.3f), glowW = 0.05f,
            });
            var d = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0);
            float wide = reach * Random.Range(0.5f, 0.7f);
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float f = t * life, pop = f < 1.2f ? 0.5f + 0.42f * f : 1, e = 1 - (1 - t) * (1 - t);
                fx.go.transform.localPosition = new Vector3(x, y, -3.15f) + d * reach * (0.15f + 0.75f * e);
                fx.go.transform.localRotation = Quaternion.Euler(0, 0, ang);
                fx.go.transform.localScale = new Vector3(reach * pop * (1 + 0.5f * e), wide * pop * (1 - 0.6f * e), 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, t < 0.35f ? 1 : 1 - (t - 0.35f) / 0.65f));
            }, owned: true, vertexColors: true);
        }

        // --- Blade -------------------------------------------------------------------------------------------------------
        // A blade mark's colours: the burst (its middle, body, edge, glow), the streaks out of it, the long line along the swing.
        struct BladeColors { public ShapeColors burst; public Color streak, line; }

        static readonly BladeColors BladeDefault = new BladeColors
        {
            burst = new ShapeColors
            {
                core = new Color(1f, 1f, 0.8f), body = new Color(1f, 0.96f, 0.22f), edge = new Color(0.78f, 1f, 0.2f),
                glow = new Color(0.3f, 0.95f, 0.3f, 0.9f), glowW = 0.07f,
            },
            streak = new Color(1f, 0.55f, 0.1f), line = new Color(0.35f, 1f, 0.3f),
        };

        // A KO's: red-hot, dark red glow, white streaks.
        static readonly BladeColors BladeKill = new BladeColors
        {
            burst = new ShapeColors
            {
                core = new Color(1f, 0.93f, 0.88f), body = new Color(1f, 0.35f, 0.25f), edge = new Color(0.85f, 0.05f, 0.08f),
                glow = new Color(0.4f, 0f, 0.03f, 0.9f), glowW = 0.07f,
            },
            streak = new Color(1f, 0.9f, 0.6f), line = new Color(1f, 0.15f, 0.15f),
        };

        // A preset's own colours (Jack Sparrow's purple): its burst colour (toward white at the middle), its tips' at the edge,
        // its rim's glow, its line colour's streaks.
        static BladeColors BladeTinted(AttackEffectProfile p) => new BladeColors
        {
            burst = new ShapeColors
            {
                core = Color.Lerp(p.burstColor, Color.white, 0.72f), body = Color.Lerp(p.burstColor, Color.white, 0.15f), edge = p.tipColor,
                glow = new Color(p.rimColor.r, p.rimColor.g, p.rimColor.b, 0.9f), glowW = 0.07f,
            },
            streak = p.lineColor, line = Color.Lerp(p.rimColor, Color.white, 0.25f),
        };

        // x, y: the point of contact; swing: the way the blade was moving as it struck; dir: the way it sends them; body: the
        // one hit's height (times the mark's scale); k: its strength 0..1; hitlag: its hitstop in frames.
        void BladeMark(float x, float y, Vector2 swing, Vector2 dir, float body, float k, float hitlag, BladeColors c,
                       bool strong, bool medium, bool multi, bool jab)
        {
            float size = body * (multi ? 0.3f : jab ? 0.38f + 0.15f * k : strong ? 0.8f + 0.4f * k : medium ? 0.6f + 0.3f * k : 0.45f + 0.25f * k);
            float p = MarkPace(hitlag), L = Knob(q => q.linger);
            float sw = Mathf.Atan2(swing.y, swing.x), ld = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            // the biggest part: on along the swing, leaning the way it sends them and a little up
            var mainV = swing + dir * 0.6f + Vector2.up * 0.25f;
            float main = mainV.sqrMagnitude > 1e-4f ? Mathf.Atan2(mainV.y, mainV.x) : sw;
            float hold = (multi ? 1 : Mathf.Max(1.5f, Mathf.Min(hitlag, 14) * 0.45f)) * Knob(q => q.hold);
            Flash(x, y, Color.white, size * 0.3f, 3, 0.85f);
            float burst = Knob(q => q.burst);
            if (burst > 0)
            {
                float reach = size * burst, wid = Knob(q => q.petalWidth), fan = 0.6f * Knob(q => q.petalFan);
                int pts = Mathf.Max(2, Mathf.RoundToInt(3 * Knob(q => q.jagged)));
                var pieces = new List<(float a, float k)> { (main + Random.Range(-0.12f, 0.12f), 1f) };
                if (Knob(q => q.backPetals) > 0)
                {
                    // back along the blade's path, and across it on the far side from the biggest (down if it went up)
                    pieces.Add((sw + Mathf.PI + Random.Range(-0.45f, 0.45f), Random.Range(0.5f, 0.72f)));
                    if (!multi)
                    {
                        float turn = Random.Range(1.75f, 2.6f), a1 = main + turn, a2 = main - turn;
                        pieces.Add((Mathf.Sin(a1) < Mathf.Sin(a2) ? a1 : a2, Random.Range(0.42f, 0.65f)));
                    }
                }
                if (strong && Random.value < 0.6f) pieces.Add((main + Random.Range(-1.2f, 1.2f), Random.Range(0.3f, 0.45f)));
                for (int i = 0; i < pieces.Count; i++)
                {
                    var (a, sk) = pieces[i];
                    float len = reach * sk * (multi ? 0.6f : 1);
                    var s = Cluster(0, fan * Random.Range(0.8f, 1.2f), pts + Random.Range(0, 3), 0.35f, 2, 0.18f, 0.35f, 0.6f, 0.15f, 0.55f);
                    int shards = multi ? 0 : Mathf.RoundToInt((jab ? Random.Range(1, 3) : Random.Range(2, 5)) * Knob(q => q.petals));
                    float split = hold + Vary(1, 2.5f) * p;
                    BurstPiece(x, y, a, len, len * Random.Range(0.6f, 0.85f) * wid, s, c.burst, split, p, shards, true, -3.05f - i * 0.002f);
                }
            }
            // the orange streaks the way it sends them: a few at a time over several frames
            int streaks = Mathf.RoundToInt((multi ? 1 : jab ? 2 : strong ? 7 : medium ? 5 : 3) * Knob(q => q.lines) * Random.Range(0.8f, 1.25f));
            for (int i = 0; i < streaks; i++)
            {
                float at = i == 0 ? 0.5f : Vary(0.5f, 6f) * p, ang = ld + Random.Range(-28f, 28f);
                float len = size * Random.Range(0.25f, 0.6f) * Knob(q => q.lineLength), wid = size * Random.Range(0.03f, 0.05f);
                float travel = size * Random.Range(0.9f, 1.7f), life = Random.Range(4.5f, 7f) * L;
                Later(at, () => LightStreak(x, y, ang, len, wid, travel, life, c.streak, -3.5f));
            }
            if (multi) return;
            // the long thin line through the point along the swing
            int lines = Mathf.RoundToInt((jab ? 0 : strong ? 2 : 1) * Knob(q => q.lines));
            for (int i = 0; i < lines; i++)
            {
                var off = Random.insideUnitCircle * size * 0.12f;
                float len = size * Random.Range(2.2f, 3.2f) * Knob(q => q.lineLength), lh = hold * Random.Range(0.6f, 1f), go = Vary(6, 9) * L;
                Needle(x + off.x, y + off.y, sw * Mathf.Rad2Deg + Random.Range(-6f, 6f), len, size * 0.035f, c.line, lh, go, Random.value < 0.5f);
            }
            int dots = Mathf.RoundToInt((strong ? 4 : medium ? 3 : 2) * Knob(q => q.dots));
            Dots(x, y, dir, size * Knob(q => q.dotSpeed), dots, body * 0.025f);
        }

        // --- Landing -----------------------------------------------------------------------------------------------------
        // What last sent each fighter to the floor: the knockback of the tumble launch flying them, or MaxValue for a broken
        // shield (its fall is a hard one). A floor slam after a launch lighter than SoftLaunchKb lands softly (SoftLanding).
        const float SoftLaunchKb = 125;
        readonly Dictionary<int, float> landFrom = new Dictionary<int, float>();
        // Who has already hit the floor flat this fall: a fall bounces off the floor (the sim sends a floorSlam each time it
        // touches), but only the first touch slams (FirstSlam). A new fall (a launch, a broken shield) or being back on their
        // feet (a landing, a tech, a respawn, a KO) starts afresh.
        readonly HashSet<int> slamShown = new HashSet<int>();

        void NoteLanding(SimEvent e)
        {
            switch (e.type)
            {
                case "launch":
                    if (e.tumble) landFrom[e.port] = (float)e.kb;
                    else landFrom.Remove(e.port);
                    slamShown.Remove(e.port);
                    break;
                case "shieldBreak": landFrom[e.port] = float.MaxValue; slamShown.Remove(e.port); break;
                case "land": case "tech": case "respawn": case "ko": landFrom.Remove(e.port); slamShown.Remove(e.port); break;
            }
        }

        // This floor slam is the fall's first touch of the floor (and counts it); false: a bounce of one already shown.
        bool FirstSlam(int port) => slamShown.Add(port);

        // A light landing: not a down throw's slam (it has an attacker) or a broken shield's fall, not driven into the floor
        // (coming down well past their own fall speed), after a launch lighter than SoftLaunchKb (nothing launched them, as in
        // the VFX arena's preview: light).
        bool SoftLand(SimEvent e)
        {
            if (e.attacker >= 0) return false;
            var f = FxFighter(e.port);
            float fall = f != null ? (float)GameData.Character(f.charId).maxFall : 2;
            if ((float)e.kb > fall * 1.35f) return false;
            return !landFrom.TryGetValue(e.port, out var kb) || kb < SoftLaunchKb;
        }

        // Falling flat after a short launch: a crown of sharp white points bursting up out of the floor at their feet, opening
        // out flatter and flatter (the points sweeping out toward the floor) and going; a quick flat shockwave at its base; big
        // smoke puffs pushed out along the floor both ways.
        void SoftLanding(float x, float y, SimEvent e)
        {
            var who = FxFighter(e.port);
            float h = who != null ? (float)GameData.Character(who.charId).height : 30;
            float k = Mathf.Clamp01(((float)e.kb - 0.5f) / 2f);
            float unit = Mathf.Clamp(h, 22, 60) * (0.62f + 0.22f * k) * Random.Range(0.92f, 1.08f);
            // the crown: points spread over the upper half (`spread` of the way from straight up), two flat along the floor,
            // and a few tiny ones under it so its bottom stays flat
            int up = Random.Range(6, 10);
            var s = new Spiky(up + 2 + 3);
            var spread = new float[up];
            var len0 = new float[up];
            for (int i = 0; i < up; i++)
            {
                spread[i] = Mathf.Lerp(-1, 1, (i + Random.Range(0.15f, 0.85f)) / up);
                len0[i] = Random.Range(0.55f, 1f) * (1 - 0.3f * Mathf.Abs(spread[i]));
            }
            float sideL = Random.Range(0.5f, 0.75f), sideR = Random.Range(0.5f, 0.75f);
            for (int i = 0; i < s.Count; i++)
            {
                s.depth[i] = Random.Range(0.45f, 0.7f);
                s.bendOut[i] = Random.Range(0.1f, 0.45f);
                s.bendIn[i] = Random.Range(0.1f, 0.45f);
            }
            float lean = e.dir * 0.12f; // (leaning the way they slid)
            void Shape(float open, float flat)
            {
                // open 0..1: the points from a tight upward burst out toward the floor; flat: the side points longer, the
                // upright ones shorter
                s.a[0] = 0; s.len[0] = sideR * (0.4f + 0.9f * flat);
                for (int i = 0; i < up; i++)
                {
                    float sp = spread[i], a = Mathf.PI / 2 + sp * Mathf.Lerp(0.5f, 1.35f, open) - lean; // (right to left: round in angle order)
                    s.a[1 + i] = Mathf.Clamp(a, 0.05f, Mathf.PI - 0.05f);
                    s.len[1 + i] = len0[i] * (1 - 0.5f * flat * (1 - Mathf.Abs(sp)) + 0.45f * flat * Mathf.Abs(sp));
                }
                s.a[up + 1] = Mathf.PI; s.len[up + 1] = sideL * (0.4f + 0.9f * flat);
                for (int i = 0; i < 3; i++) { s.a[up + 2 + i] = Mathf.PI * (1.2f + 0.3f * i); s.len[up + 2 + i] = 0.025f; }
                s.Outline(outlineBuf);
            }
            var colors = new ShapeColors
            {
                core = Color.white, body = Color.white, edge = new Color(0.86f, 0.9f, 0.96f),
                glow = new Color(0.72f, 0.8f, 0.9f, 0.55f), glowW = 0.035f,
            };
            Shape(0, 0);
            var mesh = ShapeMesh(outlineBuf, colors);
            var (pos, nk) = Nearer(new Vector3(x, y, 0), h * 0.3f);
            float life = Random.Range(15f, 18f);
            MeshFx(mesh, Color.white, false, life, (fx, t) =>
            {
                float f = t * life, open = 1 - Mathf.Pow(1 - t, 2.2f), flat = Mathf.Clamp01((t - 0.12f) / 0.6f);
                Shape(open, flat);
                ShapeMesh(outlineBuf, colors, mesh);
                float pop = f < 2 ? 0.35f + 0.325f * f : 1;
                fx.go.transform.localPosition = pos;
                fx.go.transform.localRotation = Quaternion.identity;
                fx.go.transform.localScale = new Vector3(unit * nk * pop * (1 + 0.5f * open), unit * nk * pop * (1 - 0.45f * t), 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, t < 0.6f ? 1 : (1 - t) / 0.4f));
            }, owned: true, vertexColors: true);
            // the quick flat shockwave at its base
            float ringR = unit * Random.Range(1.4f, 1.8f), ringLife = Random.Range(7f, 9f);
            MeshFx(RingMesh(), Color.white, false, ringLife, (fx, t) =>
            {
                float e2 = 1 - (1 - t) * (1 - t), r = ringR * (0.25f + 0.75f * e2);
                fx.go.transform.localPosition = pos + new Vector3(0, 0.3f, 0);
                fx.go.transform.localRotation = Quaternion.identity;
                fx.go.transform.localScale = new Vector3(r * nk, r * nk * 0.14f, 1);
                fx.mat.SetColor("_Color", new Color(1, 1, 1, 0.75f * (1 - t)));
            });
            // big smoke pushed out along the floor both ways
            float size = MoveSize(e.port);
            int n = SizedCount(Random.Range(2, 4), size);
            FootPuffs(x - size * 0.5f, y, -(0.7f + 0.5f * k) * size, n, size * MoveDust * Random.Range(1.4f, 1.7f), size * 0.6f);
            FootPuffs(x + size * 0.5f, y, (0.7f + 0.5f * k) * size, n, size * MoveDust * Random.Range(1.4f, 1.7f), size * 0.6f);
            shakeRequest = Mathf.Max(shakeRequest, 0.5f + 0.5f * k);
        }
    }
}
