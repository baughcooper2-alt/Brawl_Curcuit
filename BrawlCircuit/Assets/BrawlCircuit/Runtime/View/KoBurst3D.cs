// The 3D KO bursts' shapes: solid geometry rebuilt every frame, bursting out of the KO point along +x (back into the
// screen), -z toward the camera, 1 unit = half the screen's height. Six styles, after handoff/references-2026-12-23/
// ko-concepts.png: lightning (Circuit Breaker), a torn hole with tentacles and shards (Reality Fracture), flame petals
// (Firebloom), ice spikes that shatter (Glacial Crash), curling waves (Tidal Surge) and breaking blocks (System Failure).
// A seventh, Barrier, is the arena's edge breaking (EffectsView.Barrier.cs): hexagon plates blown off a wall across +x.
// The rest are the fighters' own (KoBurst3D.Fighters.cs). Who plays which, their names and what opens them: KoStyles.cs.
// Plain arithmetic only (no engine calls), so tools/fx/ko_preview can run it outside Unity; EffectsView.Ko3D.cs draws it.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public sealed partial class KoBurst3D
    {
        public enum Style
        {
            Circuit, Reality, Fire, Ice, Water, System, Barrier,
            Darwin, Koko, Kaiser, Grudge, Echo, Kroakus, Briggs, Finn, Scourge, Tuga, Maverick, Jackpot, Kurenai, Morana,
        }
        public const float Life = 84;          // frames, start to nothing left
        const float Out = 13, End = 54;        // out in the first, breaking up from the second

        // the frame's geometry: normals flat or round for the light, smooth outward ones for the outline
        public readonly List<Vector3> verts = new List<Vector3>(), normals = new List<Vector3>(), hull = new List<Vector3>();
        public readonly List<Color> colors = new List<Color>(); // a: how much it glows (0 lit .. 1 pure colour)
        public readonly List<int> tris = new List<int>();

        public readonly Style style;
        readonly Vector3 down;                 // the world's down, in the burst's own space
        readonly List<Strand> strands = new List<Strand>();
        readonly List<Bit> bits = new List<Bit>();
        readonly System.Random rng;

        class Strand
        {
            public Vector3 dir, bend;          // where it heads, and the way it bows
            public float len, width, delay, seed, bow, curl;
            public int kind;
            public Vector3[] nodes;            // a bolt's kinks / a block bar's corners
        }
        class Bit { public Vector3 at, vel, axis; public float size, delay, spin, life, stretch, fall; public Color c; public int shape; }

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static float Clamp01(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static float Sin(float x) => (float)Math.Sin(x);
        static float Cos(float x) => (float)Math.Cos(x);
        static float Pow(float x, float p) => (float)Math.Pow(x, p);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color C(int hex, float glow = 0) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f, glow);
        static Color Mix(Color a, Color b, float t) => new Color(Lerp(a.r, b.r, t), Lerp(a.g, b.g, t), Lerp(a.b, b.b, t), Lerp(a.a, b.a, t));
        static Vector3 Turn(Vector3 v, Vector3 axis, float ang)
        {
            float c = Cos(ang), s = Sin(ang);
            return v * c + Vector3.Cross(axis, v) * s + axis * (Vector3.Dot(axis, v) * (1 - c));
        }
        // shoots past and settles
        static float Pop(float x) { x = Clamp01(x); float y = x - 1; return 1 + 2.2f * y * y * y + 1.2f * y * y; }

        // angle: up from +x in the screen; depth: toward the camera
        static Vector3 Dir(float angle, float depth)
        {
            float a = angle * (float)Math.PI / 180, d = depth * (float)Math.PI / 180;
            return V(Cos(a) * Cos(d), Sin(a) * Cos(d), -Sin(d));
        }

        readonly Color tint;

        // tint: the barrier's colour (the six have their own)
        public KoBurst3D(Style style, int seed, Vector3 down, bool lite = false, Color tint = default)
        {
            this.tint = tint;
            this.style = style; this.down = down; rng = new System.Random(seed);
            switch (style)
            {
                case Style.Circuit: MakeCircuit(lite); break;
                case Style.Reality: MakeReality(lite); break;
                case Style.Fire: MakeFire(lite); break;
                case Style.Ice: MakeIce(lite); break;
                case Style.Water: MakeWater(lite); break;
                case Style.Barrier: MakeBarrier(lite); break;
                case Style.System: MakeSystem(lite); break;
                default: MakeFighter(lite); break;
            }
        }

        public void Build(float age)
        {
            verts.Clear(); normals.Clear(); hull.Clear(); colors.Clear(); tris.Clear();
            foreach (var s in strands)
                switch (style)
                {
                    case Style.Circuit: Bolt(s, age); break;
                    case Style.Reality: if (s.kind == 1) Crack(s, age); else Tentacle(s, age); break;
                    case Style.Fire: Petal(s, age); break;
                    case Style.Ice: Spike(s, age); break;
                    case Style.Water: Wave(s, age); break;
                    default: Bar(s, age); break;
                }
            foreach (var p in parts) p(age);
            foreach (var b in bits) DrawBit(b, age);
        }

        // ---- the six ------------------------------------------------------------------------------------------------

        void MakeCircuit(bool lite)
        {
            int n = lite ? 9 : 14;
            for (int i = 0; i < n; i++)
            {
                float a = Lerp(-33, 33, (i + 0.5f) / n) + R(-3, 3);
                var s = new Strand { dir = Dir(a, R(-26, 34)), len = R(1.35f, 2.15f), width = R(0.055f, 0.095f), delay = R(0, 4), seed = R(0, 100), kind = i % 4 == 1 ? 1 : 0 };
                s.nodes = Kinks(7, 0.17f); strands.Add(s);
                if (lite || i % 2 == 0) continue;     // a thinner fork off its middle
                strands.Add(new Strand { dir = Dir(a + R(-22, 22), R(-20, 30)), len = R(0.6f, 0.9f), width = 0.035f, delay = s.delay + 5, seed = R(0, 100), kind = s.kind, bow = 0.45f, bend = s.dir * s.len * 0.45f, nodes = Kinks(5, 0.16f) });
            }
            for (int i = 0; i < (lite ? 14 : 34); i++)
                AddBit(Dir(R(-55, 55), R(-40, 50)), R(0.5f, 2.4f), R(0.014f, 0.034f), i % 3 == 0 ? C(0xFFE36B, 1) : i % 3 == 1 ? C(0xFFFFFF, 1) : C(0x35D8F5, 1), 0, R(22, 60), R(1, 3.5f));
        }

        Vector3[] Kinks(int n, float k)
        {
            var p = new Vector3[n];
            float side = rng.Next(2) * 2 - 1;
            for (int i = 1; i < n; i++) { p[i] = V(0, side * R(0.35f, 1) * k, R(-1, 1) * k); side = -side; }
            return p;
        }

        // lightning: straight runs between kinks, jumping to new kinks every few frames
        void Bolt(Strand s, float age)
        {
            float g = Pop((age - s.delay) / 8), e = Smooth(End - 6 + s.delay, End + 14 + s.delay, age);
            if (g <= 0 || e >= 1) return;
            int beat = (int)(age / 4), n = s.nodes.Length;
            Basis(s.dir, out var up, out var near);
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f);
                float q = Sin(s.seed + beat * 2.4f + i * 1.9f), q2 = Sin(s.seed * 2 + beat * 3.1f + i * 2.7f);
                var k = s.nodes[i] * (0.75f + 0.35f * q) + V(0, q2 * 0.05f * (i > 0 ? 1 : 0), 0);
                float at = Lerp(e, 1, u) * g;
                pts.Add((s.bow > 0 ? s.bend * Math.Min(1, g) : Vector3.zero) + s.dir * (s.len * at) + (up * k.y + near * k.z) * (g * (0.35f + 0.65f * u)));
                rad.Add(s.width * (i == 0 ? 0.55f : 1) * (1 - 0.75f * u) * (i == n - 1 ? 0.02f : 1) * (1 - e * 0.6f) * (0.85f + 0.3f * ((beat + i) % 2)));
            }
            Color edge = s.kind == 1 ? C(0xF2B62B, 0.45f) : C(0x12A9DA, 0.45f), core = s.kind == 1 ? C(0xFFF3A6, 0.95f) : C(0xD9FBFF, 0.95f), mid = s.kind == 1 ? C(0xFFDB57, 0.7f) : C(0x45DDF7, 0.7f);
            Tube(pts, rad, 6, 0.75f, true, (u, k) => k == 4 || k == 5 ? core : k == 0 || k == 3 ? mid : edge);
        }

        void MakeReality(bool lite)
        {
            float[] a = { 36, 24, 11, 0, -12, -24, -37 };
            for (int i = 0; i < a.Length; i++)
                strands.Add(new Strand { dir = Dir(a[i] * 0.55f, R(-14, 30)), bend = V(0, a[i] >= 0 ? 1 : -1, R(-0.5f, 0.2f)), bow = Math.Abs(a[i]) / 37 * 0.40f, len = R(1.55f, 1.95f), width = R(0.105f, 0.14f), delay = 2 + Math.Abs(a[i]) * 0.09f + R(0, 2), seed = R(0, 100) });
            for (int k = 0; k < 2; k++)             // the torn edges, up and down from the KO point
                strands.Add(new Strand { kind = 1, dir = V(0, k == 0 ? 1 : -1, 0), len = R(0.62f, 0.75f), width = 0.034f, seed = R(0, 100), nodes = Kinks(6, 0.09f) });
            for (int i = 0; i < (lite ? 14 : 30); i++)
                AddBit(Dir(R(-40, 40), R(-35, 50)), R(0.15f, 1.0f), R(0.035f, 0.105f), i % 3 == 0 ? C(0xF6E6FF, 0.5f) : i % 3 == 1 ? C(0xB44DFF, 0.25f) : C(0x7A22C9, 0.1f), 1, R(56, 78), R(1.6f, 2.8f));
        }

        void Tentacle(Strand s, float age)
        {
            float g = Pop((age - s.delay) / Out), e = Smooth(End + 2, End + 24, age - s.delay * 0.5f);
            if (g <= 0 || e >= 1) return;
            const int n = 18;
            var pts = new List<Vector3>(); var rad = new List<float>();
            Basis(s.dir, out var up, out var near);
            for (int i = 0; i < n; i++)
            {
                float u = Lerp(0, 1 - e, i / (n - 1f));   // sucked back into the hole
                float wave = Sin(u * 5.5f - age * 0.16f + s.seed) * 0.055f * u + Sin(u * 9 - age * 0.23f + s.seed) * 0.02f * u;
                pts.Add(s.dir * (s.len * u * g) + s.bend * (s.bow * Sin(Pow(u, 0.8f) * 2.75f) * Math.Min(1, g)) + up * wave + near * (wave * 0.8f));
                float v = i / (n - 1f);
                rad.Add(s.width * (0.35f + 0.65f * Smooth(0, 0.3f, v)) * Pow(1 - v, 0.62f) + 0.002f);
            }
            Color dark = C(0x4B1A8C, 0.05f), body = C(0x7428BE, 0.1f), line = C(0xEE5CEB, 0.8f), lit = C(0x9A45E0, 0.15f);
            Tube(pts, rad, 14, 0.8f, false, (u, k) => k == 10 ? line : k == 9 || k == 11 ? lit : k == 8 || k == 12 ? body : dark);
        }

        void Crack(Strand s, float age)
        {
            float g = Pop(age / 7), e = Smooth(End + 14, Life - 2, age);
            if (g <= 0 || e >= 1) return;
            int n = s.nodes.Length;
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f);
                pts.Add(s.dir * (s.len * u * g * (1 - e)) + V(s.nodes[i].y * 1.1f + 0.02f, 0, s.nodes[i].z));
                rad.Add(s.width * (1 - 0.7f * u) * (1 - e) * (1 + 0.2f * Sin(age * 0.5f + i)));
            }
            Tube(pts, rad, 5, 1, true, (u, k) => k == 3 || k == 4 ? C(0xFFD9FF, 1) : C(0xD94BFF, 0.8f));
            if (s.dir.y < 0) return;                      // the hole itself, once
            float r = 0.21f * g * (1 - e);
            Ball(V(0.0f, 0, 0.12f), V(r * 0.62f, r * 1.9f, r * 0.5f), C(0x14031F, 1), 10, 7);
        }

        void MakeFire(bool lite)
        {
            float[] a = { 30, 21, 12, 3, -5, -13, -22, -31, 7 };
            for (int i = 0; i < a.Length; i++)
                strands.Add(new Strand { dir = Dir(a[i], i == 8 ? 38 : R(-22, 26)), bend = V(0, a[i] > 0 ? 1 : -0.7f, -0.2f), bow = R(0.1f, 0.26f), curl = R(0.12f, 0.3f) * (i % 3 == 2 ? -1 : 1), len = R(1.35f, 1.85f), width = R(0.14f, 0.19f), delay = R(0, 6), seed = R(0, 100) });
            for (int i = 0; i < (lite ? 4 : 7); i++)      // dark red tongues licking up between them
                strands.Add(new Strand { kind = 1, dir = Dir(R(-26, 28), R(10, 36)), bend = V(0, 1, 0), bow = R(0.1f, 0.2f), curl = 0.3f, len = R(0.75f, 1.15f), width = 0.1f, delay = R(4, 10), seed = R(0, 100) });
            for (int i = 0; i < (lite ? 14 : 32); i++)
                AddBit(Dir(R(-42, 46), R(-35, 45)), R(0.5f, 2.1f), R(0.016f, 0.042f), i % 3 == 0 ? C(0xFFF1A8, 1) : i % 3 == 1 ? C(0xFFA024, 0.9f) : C(0xF2551B, 0.8f), 2, R(30, 74), 1.3f);
        }

        void Petal(Strand s, float age)
        {
            float g = Pop((age - s.delay) / Out), e = Smooth(End - 4 + s.delay, End + 22 + s.delay, age);
            if (g <= 0 || e >= 1) return;
            const int n = 18;
            var pts = new List<Vector3>(); var rad = new List<float>();
            Basis(s.dir, out var up, out var near);
            for (int i = 0; i < n; i++)
            {
                float v = i / (n - 1f), u = Lerp(e, 1, v);   // the fire leaves its base and runs out at the tips
                float lick = (Sin(u * 7 - age * 0.34f + s.seed) * 0.06f + Sin(u * 13 - age * 0.5f + s.seed) * 0.022f) * u;
                float tip = Smooth(0.55f, 1, u);
                pts.Add(s.dir * (s.len * u * g) + s.bend * (s.bow * Sin(u * 3.0f)) + up * (lick + s.curl * tip * tip) + near * (lick * 0.7f) - down * (0.16f * e * v));
                float belly = 0.5f + 0.75f * Sin(Pow(v, 0.75f) * 3.1f);
                rad.Add(s.width * belly * Pow(1 - v, 0.45f) * (1 - 0.55f * e) * (1 + 0.1f * Sin(u * 16 - age * 0.45f + s.seed)) + 0.002f);
            }
            if (s.kind == 1) { Tube(pts, rad, 8, 0.7f, false, (u, k) => k >= 5 && k <= 7 ? C(0xE8401A, 0.5f) : C(0xB9200F, 0.3f)); return; }
            Color red = C(0xE2400F, 0.35f), orange = C(0xFF8A12, 0.55f), gold = C(0xFFC23A, 0.75f), hot = C(0xFFF6B0, 1);
            Tube(pts, rad, 12, 0.72f, false, (u, k) => { int d = Math.Abs(k - 9); return Mix(d == 0 ? hot : d == 1 ? gold : d == 2 ? orange : red, d == 0 ? orange : red, Smooth(0.62f, 1, u) * 0.85f); });
        }

        void MakeIce(bool lite)
        {
            int n = lite ? 10 : 16;
            for (int i = 0; i < n; i++)
            {
                float a = Lerp(-24, 27, (i + 0.5f) / n) + R(-3, 3);
                strands.Add(new Strand { dir = Dir(a, R(-24, 32)), len = R(1.15f, 2.15f), width = R(0.075f, 0.135f), delay = (int)(i * 5 % 7) * 0.9f, seed = R(0, 100), kind = i % 3 });
            }
            for (int i = 0; i < (lite ? 12 : 26); i++)
                AddBit(Dir(R(-38, 38), R(-35, 45)), R(0.3f, 1.5f), R(0.02f, 0.06f), i % 2 == 0 ? C(0xE9FBFF, 0.5f) : C(0x7FD6FA, 0.3f), 1, R(40, 76), R(1.2f, 2.2f));
        }

        // ice: hard-edged spikes that stab out one after another, hold, then crack into pieces that tumble away
        void Spike(Strand s, float age)
        {
            float g = Pop((age - s.delay) / 6), e = Clamp01((age - End - s.delay) / 24);
            if (g <= 0 || e >= 1) return;
            Basis(s.dir, out var up, out var near);
            float[] cut = e > 0 ? new[] { 0f, 0.2f, 0.42f, 0.68f, 1f } : new[] { 0f, 1f };
            Color a = C(0x8FDDFB, 0.3f), b = C(0x37AEEE, 0.2f), d = C(0x1D78C6, 0.05f), w = C(0xF4FDFF, 0.6f);
            for (int p = 0; p + 1 < cut.Length; p++)
            {
                var pts = new List<Vector3>(); var rad = new List<float>();
                Vector3 mid = s.dir * (s.len * (cut[p] + cut[p + 1]) * 0.5f), ax = Turn(up, s.dir, s.seed + p * 2);
                Vector3 off = e > 0 ? ax * (0.32f * e) + s.dir * (0.16f * e * p) + down * (0.75f * e * e) : Vector3.zero;
                float turn = e * (2 + p) * (p % 2 == 0 ? 1 : -1), size = e > 0 ? 1 - e * e : 1;
                const int m = 4;
                for (int i = 0; i <= m; i++)
                {
                    float u = Lerp(cut[p], cut[p + 1], i / (float)m);
                    float r = s.width * (u < 0.16f ? Lerp(0.45f, 1, u / 0.16f) : Pow((1 - u) / 0.84f, 0.9f)) + 0.001f;
                    pts.Add((Turn(s.dir * (s.len * u) - mid, ax, turn) * size + mid) * g + off);
                    rad.Add(r * size);
                }
                Tube(pts, rad, 6, 0.8f, true, (u, k) => k == 4 ? (s.kind == 2 ? b : w) : k == 5 ? (s.kind == 0 ? b : a) : k == 3 ? (s.kind == 1 ? b : a) : d, true);
            }
        }

        void MakeWater(bool lite)
        {
            float[] a = { 31, 13, -2, -17, -33 };
            for (int i = 0; i < a.Length; i++)
                strands.Add(new Strand { dir = Dir(a[i], i % 2 == 0 ? R(-16, 4) : R(8, 26)), bend = V(0, a[i] >= 0 ? 1 : -1, 0), bow = 0.05f + Math.Abs(a[i]) / 33 * 0.16f, curl = (a[i] >= 0 ? -1 : 1) * R(2.4f, 3.1f), len = R(1.5f, 1.8f), width = R(0.17f, 0.21f), delay = R(0, 5), seed = R(0, 100) });
            for (int i = 0; i < (lite ? 16 : 40); i++)
                AddBit(Dir(R(-45, 48), R(-40, 45)), R(0.25f, 2.0f), R(0.014f, 0.05f), i % 3 == 0 ? C(0xF1FFFD, 0.6f) : i % 3 == 1 ? C(0x7FF0E4, 0.3f) : C(0x2BB8E0, 0.2f), 2, R(36, 80), 1);
        }

        // water: fat waves whose crests curl over into foam, then sag and pour away
        void Wave(Strand s, float age)
        {
            float g = Pop((age - s.delay) / (Out + 3)), e = Smooth(End - 2 + s.delay, Life - 6, age);
            if (g <= 0 || e >= 1) return;
            const int n = 24;
            var pts = new List<Vector3>(); var rad = new List<float>();
            Basis(s.dir, out var up, out var near);
            var p = Vector3.zero;
            float roll = s.curl * (0.55f + 0.45f * Smooth(6, 30, age)) * (1 + 0.06f * Sin(age * 0.15f + s.seed));
            for (int i = 0; i < n; i++)
            {
                float v = i / (n - 1f), k = Smooth(0.6f, 1, v), ang = roll * k * k * 1.15f;
                float step = s.len * g / (n - 1) * (1 - 0.35f * k);
                if (i > 0) p += (s.dir * Cos(ang) + up * Sin(ang)) * step;
                pts.Add(p + s.bend * (s.bow * Sin(v * 3)) + up * (Sin(v * 8 - age * 0.22f + s.seed) * 0.022f * v) + down * (0.95f * e * e * (0.3f + v)) + s.dir * (0.35f * e * v));
                rad.Add(s.width * (0.32f + 0.95f * Smooth(0, 0.5f, v)) * (v > 0.8f ? Pow(1 - (v - 0.8f) / 0.2f, 0.5f) * 0.96f + 0.04f : 1) * (1 - e) * (1 + 0.05f * Sin(v * 14 - age * 0.35f)) + 0.001f);
            }
            Color deep = C(0x0E63BE, 0.05f), blue = C(0x18A4DE, 0.12f), teal = C(0x35DDD6, 0.25f), mint = C(0x63F2CF, 0.35f), foam = C(0xF4FFFC, 0.6f);
            Tube(pts, rad, 12, 0.85f, false, (u, k) =>
            {
                int d = Math.Abs(k - 9);
                var c = d == 0 ? mint : d == 1 ? teal : d == 2 ? teal : d == 3 ? blue : deep;
                return u > 0.74f + 0.05f * (k % 3) ? Mix(c, foam, d <= 3 ? 1 : 0.5f) : c;
            });
            for (int i = 0; i < 9; i++)                    // foam beading along the crest
            {
                int at = 15 + i; float r = (0.028f + 0.024f * (Sin(s.seed + i * 2.3f) * 0.5f + 0.5f)) * Math.Min(1, g) * (1 - e);
                if (at >= n) break;
                var o = Turn(up, s.dir, Sin(s.seed + i) * 1.2f) * (rad[at] * 0.85f) - V(0, 0, rad[at] * 0.7f);
                Ball(pts[at] + o, V(r, r, r), foam, 7, 5);
            }
        }

        void MakeSystem(bool lite)
        {
            int n = lite ? 9 : 15;
            for (int i = 0; i < n; i++)
            {
                bool big = i % 3 == 0;
                float y = Lerp(-0.68f, 0.68f, (i + 0.5f) / n);
                strands.Add(new Strand { kind = big ? 0 : 1 + (i / 3 + i % 3) % 3, dir = V(1, 0, 0), bend = V(0, y, big ? 0.12f : R(-0.42f, 0.05f)), bow = 0.22f + Math.Abs(y) * 0.32f, len = R(1.25f, 2.0f), width = big ? R(0.075f, 0.105f) : R(0.024f, 0.042f), delay = R(0, 6), seed = R(0, 100) });
            }
            int[] cs = { 0xFFDE3B, 0xFF3FB4, 0x2BE8E4, 0xFFFFFF, 0x3A2BD6 };
            for (int i = 0; i < (lite ? 16 : 42); i++)
                AddBit(Dir(R(-42, 42), R(-30, 45)), R(0.2f, 1.7f), R(0.02f, 0.055f), C(cs[i % 5], i % 5 == 4 ? 0.2f : 0.75f), 3, R(30, 80), i % 4 == 0 ? 2.6f : 1);
        }

        // the plates nearest where they went through go first and fastest, inward and away from it, as many behind the stage as
        // in front of it
        void MakeBarrier(bool lite)
        {
            Color c = tint, pale = Mix(c, C(0xFFFFFF), 0.6f), deep = Mix(c, C(0x0A1440), 0.35f);
            c.a = 0.55f; pale.a = 0.8f; deep.a = 0.3f;
            int n = lite ? 16 : 40;
            for (int i = 0; i < n; i++)
            {
                float a = R(0, 6.283f), r = 0.62f * Pow((i + 0.5f) / n, 0.6f);
                var at = V(0, Cos(a) * r, Sin(a) * r);
                var ax = V(R(-0.4f, 0.4f), R(-1, 1), R(-1, 1)); if (ax.sqrMagnitude < 0.05f) ax = V(0, 1, 0);
                float push = R(0.45f, 1.25f) * (1.25f - r);
                bits.Add(new Bit
                {
                    at = at, vel = V(push, at.y * R(0.5f, 1.4f) + R(-0.1f, 0.25f), at.z * R(0.9f, 2.0f)), axis = ax.normalized, size = R(0.032f, 0.07f),
                    delay = r * 9, spin = R(0.07f, 0.2f) * (rng.Next(2) * 2 - 1), life = R(38, 62), stretch = 1, fall = 0.45f, c = i % 4 == 0 ? pale : i % 4 == 3 ? deep : c, shape = 4,
                });
            }
            for (int i = 0; i < (lite ? 8 : 22); i++)
                AddBit(Dir(R(-60, 60), R(-70, 70)), R(0.5f, 1.6f), R(0.01f, 0.022f), i % 2 == 0 ? C(0xFFFFFF, 1) : pale, 0, R(18, 38), R(1.5f, 3.5f));
        }

        // blocks: square bars that step out diagonally, run straight, lose pieces, and jump about like a broken picture
        void Bar(Strand s, float age)
        {
            float g = Clamp01((age - s.delay) / 9), e = Clamp01((age - End + 4 - s.delay) / 26);
            if (g <= 0 || e >= 1) return;
            g = (float)Math.Ceiling(g * 6) / 6;            // out in steps
            int beat = (int)(age / 3);
            float hop = Sin(s.seed + beat * 7.7f) > 0.72f ? 0.09f * Sin(beat * 3.3f + s.seed) : 0;
            Color c = s.kind == 0 ? C(0x3422C8, 0.15f) : s.kind == 1 ? C(0xFFFFFF, 0.7f) : s.kind == 2 ? C(0xFF37AE, 0.6f) : C(0x27E3E6, 0.6f);
            Color dark = Mix(c, C(0x1A0F6B), 0.45f);
            const int seg = 9;
            Vector3 corner = V(s.bow, s.bend.y, s.bend.z);
            float run = s.len - s.bow, w = s.width;
            var pts = new List<Vector3> { Vector3.zero, corner * Math.Min(1, g * 2) };
            if (e < 0.25f) Tube(pts, new List<float> { w * 0.35f, w }, 4, 1, true, (u, k) => k == 3 ? c : k == 0 ? Mix(c, dark, 0.35f) : dark);
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg, b = (i + 1) / (float)seg;
                if (b > g + 0.001f) break;
                float roll = Sin(s.seed * 3 + i * 12.9f) * 0.5f + 0.5f;
                if (e > roll * 0.9f + 0.05f) continue;     // pieces blinking out
                if (i > 5 && roll < 0.42f) continue;        // gaps toward the ends
                float slip = (i > 3 ? hop : 0) + e * 0.55f * (roll - 0.2f), sq = i >= seg - 2 ? 0.62f : 1;
                Vector3 m = corner + V(run * (a + b) * 0.5f + slip, (i > 5 ? Sin(s.seed + i) * w * 0.5f : 0), 0);
                Box(m, V(run * (b - a) * 0.5f * (i > 5 ? 0.86f : 1.01f), w * sq, w * sq), V(1, 0, 0), V(0, 1, 0), c, dark);
            }
        }

        // ---- loose pieces: 0 spark (long, points the way it flies), 1 shard, 2 drop / ember, 3 cube, 4 hexagon plate -------------------

        void AddBit(Vector3 dir, float dist, float size, Color c, int shape, float life, float stretch)
        {
            var ax = V(R(-1, 1), R(-1, 1), R(-1, 1)); if (ax.sqrMagnitude < 0.01f) ax = V(0, 1, 0);
            float fall = shape == 0 ? 0.05f : style == Style.Fire ? -0.35f : style == Style.Water || style == Style.Finn ? 0.8f : style == Style.Reality ? 0 : style == Style.System ? 0.1f : 0.45f;
            bits.Add(new Bit { at = dir * 0.06f, vel = dir * dist, axis = ax.normalized, size = size, c = c, shape = shape, life = life, stretch = stretch, fall = fall, delay = R(0, 5), spin = R(-0.16f, 0.16f) });
        }

        void DrawBit(Bit b, float age)
        {
            float t = (age - b.delay) / b.life;
            if (t <= 0 || t >= 1) return;
            float o = 1 - (1 - t) * (1 - t) * (1 - t);
            var p = b.at + b.vel * o + down * (b.fall * t * t);
            float r = b.size * Smooth(0, 0.08f, t) * (1 - Smooth(0.6f, 1, t));
            if (style == Style.Reality) p = p * (1 - Smooth(0.72f, 1, t));   // drawn back into the hole
            if (r < 0.002f) return;
            if (b.shape == 2) { Ball(p, V(r, r * b.stretch, r), b.c, 7, 5); return; }
            var d = b.vel.normalized;
            if (b.shape == 3)
            {
                float hop = Sin((int)(age / 3) * 5.1f + b.spin * 90) > 0.8f ? 0.05f : 0;
                Box(p + V(hop, 0, 0), V(r * b.stretch, r, r), V(1, 0, 0), V(0, 1, 0), b.c, Mix(b.c, C(0x1A0F6B), 0.4f)); return;
            }
            if (b.shape == 4)
            {
                float w = b.spin * Math.Max(0, age - b.delay);
                Plate(p, Turn(V(1, 0, 0), b.axis, w), Turn(V(0, 1, 0), b.axis, w), r, r * 0.16f, b.c);
                return;
            }
            if (b.shape == 1) d = Turn(d, b.axis, b.spin * age);
            Basis(d, out var up, out var near);
            Octa(p, d * (r * b.stretch), up * r, near * (r * 0.7f), b.c);
        }

        // ---- solids ----------------------------------------------------------------------------------------------------

        // up: across the way it goes, in the screen; near: toward the camera
        static void Basis(Vector3 d, out Vector3 up, out Vector3 near)
        {
            near = V(0, 0, -1) - d * Vector3.Dot(V(0, 0, -1), d);
            near = near.sqrMagnitude < 0.02f ? V(0, 1, 0) : near.normalized;
            up = Vector3.Cross(near, d).normalized;
            if (up.y < 0 || (up.y == 0 && up.x > 0)) up = -up;
        }

        Vector3[] ring = new Vector3[0], dirs = new Vector3[0]; // Tube's own, kept from frame to frame
        Color[] shade = new Color[0];
        readonly float[] cos = new float[33], sin = new float[33];
        int cosN;

        // Room for m rings of n sides, and the table of the way round one.
        void Room(int m, int n)
        {
            int n1 = n + 1;
            if (ring.Length < m * n1) { ring = new Vector3[m * n1]; dirs = new Vector3[m * n1]; shade = new Color[m * n]; }
            if (shade.Length < m * n) shade = new Color[m * n];
            if (cosN == n) return;
            cosN = n;
            for (int k = 0; k <= n; k++) { cos[k] = Cos((float)(k * Math.PI * 2 / n)); sin[k] = Sin((float)(k * Math.PI * 2 / n)); }
        }

        // A tube along pts. Side k of n faces the angle (k + 0.5) / n round it; 3/4 of the way round is toward the camera.
        // flat: hard edges. caps: closed ends.
        void Tube(List<Vector3> pts, List<float> rad, int n, float squash, bool flat, Func<float, int, Color> colour, bool caps = false)
        {
            int m = pts.Count, n1 = n + 1;
            Room(m, n);
            for (int i = 0; i < m; i++)
            {
                var d = (pts[Math.Min(m - 1, i + 1)] - pts[Math.Max(0, i - 1)]);
                d = d.sqrMagnitude < 1e-10f ? V(1, 0, 0) : d.normalized;
                var away = V(0, 0, 1) - d * d.z; away = away.sqrMagnitude < 0.02f ? V(0, 1, 0) : away.normalized;
                var side = Vector3.Cross(d, away);
                var p = pts[i]; float r = rad[i], u = i / (m - 1f);
                for (int k = 0; k <= n; k++)
                {
                    float c = cos[k], a = sin[k], q = a * squash;
                    dirs[i * n1 + k] = V(side.x * c + away.x * a, side.y * c + away.y * a, side.z * c + away.z * a);
                    ring[i * n1 + k] = V(p.x + (side.x * c + away.x * q) * r, p.y + (side.y * c + away.y * q) * r, p.z + (side.z * c + away.z * q) * r);
                    if (k < n) shade[i * n + k] = colour(u, k);
                }
            }
            for (int i = 0; i + 1 < m; i++)
                for (int k = 0; k < n; k++)
                {
                    int a = i * n1 + k, b = a + n1;
                    Vector3 da = dirs[a], db = dirs[b], dc = dirs[b + 1], dd = dirs[a + 1], face = da + dd;
                    int v = verts.Count;
                    verts.Add(ring[a]); verts.Add(ring[b]); verts.Add(ring[b + 1]); verts.Add(ring[a + 1]);
                    hull.Add(da); hull.Add(db); hull.Add(dc); hull.Add(dd);
                    if (flat) { var f = face.normalized; normals.Add(f); normals.Add(f); normals.Add(f); normals.Add(f); }
                    else { normals.Add(da); normals.Add(db); normals.Add(dc); normals.Add(dd); }
                    Color c1 = shade[i * n + k], c2 = shade[(i + 1) * n + k];
                    colors.Add(c1); colors.Add(c2); colors.Add(c2); colors.Add(c1);
                    Quad(v, face);
                }
            if (!caps) return;
            for (int e = 0; e < 2; e++)
            {
                int i = e == 0 ? 0 : m - 1; var nrm = (pts[i] - pts[e == 0 ? 1 : m - 2]).normalized;
                for (int k = 0; k < n; k++) Tri(pts[i], ring[i * n1 + k], ring[i * n1 + k + 1], nrm, nrm, colour(e, k));
            }
        }

        // two triangles over the last four vertices, wound to face `face`
        void Quad(int v, Vector3 face)
        {
            var w = Vector3.Cross(verts[v + 1] - verts[v], verts[v + 2] - verts[v]) + Vector3.Cross(verts[v + 2] - verts[v], verts[v + 3] - verts[v]);
            if (Vector3.Dot(w, face) >= 0) { tris.Add(v); tris.Add(v + 1); tris.Add(v + 2); tris.Add(v); tris.Add(v + 2); tris.Add(v + 3); }
            else { tris.Add(v); tris.Add(v + 2); tris.Add(v + 1); tris.Add(v); tris.Add(v + 3); tris.Add(v + 2); }
        }

        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 nrm, Vector3 outward, Color col)
        {
            int v = verts.Count;
            bool ok = Vector3.Dot(Vector3.Cross(b - a, c - a), nrm) >= 0;
            verts.Add(a); verts.Add(ok ? b : c); verts.Add(ok ? c : b);
            for (int i = 0; i < 3; i++) { normals.Add(nrm); hull.Add(outward); colors.Add(col); tris.Add(v + i); }
        }

        void Octa(Vector3 p, Vector3 x, Vector3 y, Vector3 z, Color c)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = (i & 1) == 0 ? x : -x, b = (i & 2) == 0 ? y : -y, d = (i & 4) == 0 ? z : -z;
                var nrm = Vector3.Cross(b - a, d - a); if (Vector3.Dot(nrm, a + b + d) < 0) nrm = -nrm;
                nrm = nrm.normalized;
                Tri(p + a, p + b, p + d, nrm, nrm, i % 3 == 0 ? Mix(c, C(0xFFFFFF, 0.6f), 0.35f) : c);
            }
        }

        // a hexagon plate: n through it, u across it to a corner
        void Plate(Vector3 p, Vector3 n, Vector3 u, float r, float thick, Color c)
        {
            var s = Vector3.Cross(n, u);
            Color side = Mix(c, C(0xFFFFFF, 0.9f), 0.5f);
            for (int k = 0; k < 6; k++)
            {
                float a = k * (float)Math.PI / 3, b = (k + 1) * (float)Math.PI / 3;
                Vector3 da = u * Cos(a) + s * Sin(a), db = u * Cos(b) + s * Sin(b), o = (da + db).normalized;
                for (int f = -1; f <= 1; f += 2) Tri(p + n * (thick * f), p + da * r + n * (thick * f), p + db * r + n * (thick * f), n * f, o, c);
                int v = verts.Count;
                verts.Add(p + da * r + n * thick); verts.Add(p + db * r + n * thick); verts.Add(p + db * r - n * thick); verts.Add(p + da * r - n * thick);
                for (int i = 0; i < 4; i++) { normals.Add(o); hull.Add(o); colors.Add(side); }
                Quad(v, o);
            }
        }

        void Box(Vector3 p, Vector3 h, Vector3 x, Vector3 y, Color c, Color dark)
        {
            var z = Vector3.Cross(x, y);
            for (int f = 0; f < 6; f++)
            {
                var n = f < 2 ? x : f < 4 ? y : z; if (f % 2 == 1) n = -n;
                Vector3 a = f < 2 ? y * h.y : f < 4 ? z * h.z : x * h.x, b = f < 2 ? z * h.z : f < 4 ? x * h.x : y * h.y;
                float q = f < 2 ? h.x : f < 4 ? h.y : h.z;
                int v = verts.Count;
                for (int k = 0; k < 4; k++)
                {
                    var o = a * (k == 1 || k == 2 ? 1 : -1) + b * (k >= 2 ? 1 : -1);
                    verts.Add(p + n * q + o); normals.Add(n); hull.Add((n * q + o).normalized); colors.Add(n.z < -0.5f ? c : n.y > 0.5f ? Mix(c, C(0xFFFFFF, 0.7f), 0.4f) : dark);
                }
                Quad(v, n);
            }
        }

        // The ways out of a ball n round and m from pole to pole (its poles along x), worked out once a size.
        static readonly Dictionary<int, Vector3[]> globes = new Dictionary<int, Vector3[]>();
        static Vector3[] Globe(int n, int m)
        {
            if (globes.TryGetValue(n * 100 + m, out var g)) return g;
            g = new Vector3[(m + 1) * (n + 1)];
            for (int i = 0; i <= m; i++)
                for (int k = 0; k <= n; k++)
                {
                    float a = (float)(i * Math.PI / m), b = (float)(k * Math.PI * 2 / n);
                    g[i * (n + 1) + k] = V(Cos(a), Sin(a) * Cos(b), Sin(a) * Sin(b));
                }
            return globes[n * 100 + m] = g;
        }

        void Ball(Vector3 p, Vector3 r, Color c, int n, int m)
        {
            int first = verts.Count;
            var globe = Globe(n, m);
            for (int i = 0; i <= m; i++)
                for (int k = 0; k <= n; k++)
                {
                    var g = globe[i * (n + 1) + k];
                    var d = V(g.y, g.x, g.z);              // (its poles up and down)
                    verts.Add(p + V(d.x * r.x, d.y * r.y, d.z * r.z)); normals.Add(d); hull.Add(d); colors.Add(c);
                }
            for (int i = 0; i < m; i++)
                for (int k = 0; k < n; k++)
                {
                    int v = first + i * (n + 1) + k;       // (wound as Quad winds: outward)
                    tris.Add(v); tris.Add(v + 1); tris.Add(v + n + 1); tris.Add(v + 1); tris.Add(v + n + 2); tris.Add(v + n + 1);
                }
        }
    }
}
