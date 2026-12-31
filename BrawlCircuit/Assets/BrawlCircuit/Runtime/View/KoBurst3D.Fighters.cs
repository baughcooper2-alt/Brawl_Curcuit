// The fighters' own KO bursts (KoStyles.cs says whose is whose and what opens them), in KoBurst3D's space and out of its
// solids: out of the KO point along +x, 1 unit = half the screen's height, 84 frames. Each is a list of `parts`, drawn every
// frame by its age. A KO off the right-hand side turns the whole burst half round, so anything with a right way up
// (Finn's sharks, falling rock) goes by Up, never by +y. lite: the smaller fan that comes at the camera.
// Plain arithmetic only, as KoBurst3D is.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrawlCircuit.View
{
    public sealed partial class KoBurst3D
    {
        const float Pi = (float)Math.PI, Tau = Pi * 2;
        readonly List<Action<float>> parts = new List<Action<float>>();
        Vector3 Up => -down;

        void MakeFighter(bool lite)
        {
            switch (style)
            {
                case Style.Darwin: MakeDarwin(lite); break;
                case Style.Koko: MakeKoko(lite); break;
                case Style.Kaiser: MakeKaiser(lite); break;
                case Style.Grudge: MakeGrudge(lite); break;
                case Style.Echo: MakeEcho(lite); break;
                case Style.Kroakus: MakeKroakus(lite); break;
                case Style.Briggs: MakeBriggs(lite); break;
                case Style.Finn: MakeFinn(lite); break;
                case Style.Scourge: MakeScourge(lite); break;
                case Style.Tuga: MakeTuga(lite); break;
                case Style.Maverick: MakeMaverick(lite); break;
                case Style.Jackpot: MakeJackpot(lite); break;
                case Style.Kurenai: MakeKurenai(lite); break;
                case Style.Morana: MakeMorana(lite); break;
            }
        }

        // ---- Darwin, EUREKA: atoms, the brain at the heart of the big one, and what fell off the machine --------------------

        void MakeDarwin(bool lite)
        {
            Atom(V(0.86f, 0, -0.05f), 0.74f, 0, lite ? 2 : 3);
            if (!lite) { Atom(Dir(25, -12) * 1.72f, 0.31f, 5, 2); Atom(Dir(-26, 12) * 1.62f, 0.27f, 8, 2); }
            for (int i = 0; i < (lite ? 3 : 7); i++)
            {
                var c = i % 2 == 0 ? C(0x8FA3BC, 0.1f) : C(0xC58A4A, 0.15f);
                Throw(Dir(R(-42, 42), R(-30, 40)), R(0.7f, 1.9f), R(0.1f, 0.16f), R(0, 6), R(54, 74), 0.4f, R(0.08f, 0.16f), true,
                      (p, x, y, r) => { Cut(p, x, y, GearRim, r, r * 0.16f, c, Mix(c, C(0xFFFFFF), 0.4f)); Ball(p, V(r, r, r) * 0.3f, C(0x2B3A55), 7, 5); });
            }
            for (int i = 0; i < (lite ? 12 : 30); i++)
                AddBit(Dir(R(-55, 55), R(-40, 50)), R(0.5f, 2.3f), R(0.014f, 0.032f), i % 3 == 0 ? C(0xFF7FA0, 1) : i % 3 == 1 ? C(0xFFFFFF, 1) : C(0x35D8F5, 1), 0, R(22, 60), R(1, 3.2f));
        }

        void Atom(Vector3 at, float size, float delay, int orbits)
        {
            float seed = R(0, 3);
            var lobes = new Vector3[9];
            for (int i = 0; i < lobes.Length; i++) lobes[i] = V(R(-1, 1), R(-1, 1), R(-1, 0.4f)).normalized * R(0.09f, 0.15f);
            Color ring = C(0x28CDF6, 0.7f), hot = C(0xD8FBFF, 1), spark = C(0xFFE36B, 1), pink = C(0xFF5C80, 0.25f), pale = C(0xFF9DB2, 0.4f);
            parts.Add(age =>
            {
                float g = Pop((age - delay) / Out), e = Smooth(End - 4 + delay, End + 20 + delay, age);
                if (g <= 0 || e >= 1) return;
                var c = at * Math.Min(1.05f, g);
                float s = size * g * (1 + 0.6f * e);
                for (int o = 0; o < orbits; o++)
                {
                    float tilt = o * Pi / orbits + seed + age * 0.014f, run = age * 0.36f + o * 2.1f;
                    Vector3 x = V(Cos(tilt), Sin(tilt), 0), y = V(-Sin(tilt) * 0.36f, Cos(tilt) * 0.36f, -0.93f).normalized;
                    Loop(c, x, y, s, s, size * 0.042f * (1 - e), 0, Tau, size > 0.5f ? 40 : 22, 6, (u, k) => k == 0 || k == 5 ? hot : ring);
                    Loop(c, x, y, s, s, size * 0.075f * (1 - e), run - 1.1f, run, 10, 6, (u, k) => spark, u => u);
                    float b = size * 0.115f * (1 - e);
                    Ball(c + (x * Cos(run) + y * Sin(run)) * s, V(b, b, b), spark, 9, 7);
                }
                float beat = 1 + 0.08f * Sin(age * 0.7f);
                for (int i = 0; i < lobes.Length; i++)
                {
                    float r = size * 0.155f * beat * (1 - e) * Math.Min(1, g);
                    Ball(c + lobes[i] * (size * (1.25f + 5 * e)), V(r, r, r), i % 3 == 0 ? pale : pink, 9, 7);
                }
            });
        }

        static readonly Vector2[] GearRim = Rim(32, a => (int)(a / Tau * 32) % 4 < 2 ? 1 : 0.72f);

        // ---- Koko, BANANA BLITZ: both blasters, then the lunch -----------------------------------------------------------------

        void MakeKoko(bool lite)
        {
            for (int k = 0; k < 2; k++)
            {
                var dir = Dir(k == 0 ? 10 : -10, k == 0 ? 6 : -6);
                float delay = k * 3;
                Color core = C(0xFFF8C2, 1), mid = C(0xFFC22E, 0.9f), edge = C(0xFF5320, 0.75f);
                parts.Add(age =>
                {
                    float g = Smooth(0, 7, age - delay), e = Smooth(16, 40, age - delay);
                    if (g <= 0 || e >= 1) return;
                    var pts = new List<Vector3>(); var rad = new List<float>();
                    for (int i = 0; i <= 14; i++)
                    {
                        float v = i / 14f;
                        pts.Add(dir * (2.25f * Lerp(e, 1, v) * g));
                        rad.Add(0.1f * (1 - e * 0.7f) * (0.75f + 0.25f * Sin(v * 26 - age * 1.3f)) * (v > 0.9f ? (1 - v) * 10 : 1) + 0.002f);
                    }
                    Tube(pts, rad, 12, 1, false, (u, i) => i == 8 || i == 9 ? core : i == 7 || i == 10 ? mid : edge);
                });
            }
            int n = lite ? 6 : 13;
            for (int i = 0; i < n; i++)
                Throw(Dir(Lerp(-38, 38, (i * 5 % n + 0.5f) / n) + R(-3, 3), R(-26, 34)), R(0.65f, 1.95f), R(0.23f, 0.33f), R(1, 9), R(60, 76), 0.35f, R(0.1f, 0.2f) * (i % 2 * 2 - 1), true, Banana);
            for (int i = 0; i < (lite ? 12 : 30); i++)
                AddBit(Dir(R(-46, 46), R(-35, 45)), R(0.5f, 2.2f), R(0.014f, 0.034f), i % 3 == 0 ? C(0xFFF1A8, 1) : i % 3 == 1 ? C(0xFFB52E, 0.9f) : C(0xFF5320, 0.9f), 0, R(24, 60), R(1, 3));
        }

        void Banana(Vector3 p, Vector3 x, Vector3 y, float r)
        {
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int i = 0; i <= 11; i++)
            {
                float v = i / 11f, a = Lerp(-1.15f, 1.15f, v);
                pts.Add(p + x * (Sin(a) * r) + y * ((0.72f - Cos(a)) * r));
                rad.Add(r * (v < 0.1f ? 0.085f : v > 0.97f ? 0.05f : 0.06f + 0.24f * Hump(Clamp01((v - 0.04f) / 0.96f), 0.6f)));
            }
            Color skin = C(0xFFCB1A, 0.3f), lit = C(0xFFEE80, 0.6f), shade = C(0xE59A12, 0.15f), end = C(0x5A3A14, 0.05f);
            Tube(pts, rad, 6, 0.9f, true, (u, k) => u < 0.1f || u > 0.95f ? end : k == 4 ? lit : k == 3 || k == 5 ? skin : shade, true);
        }

        // ---- Kaiser, TARGET DOWN: the sight closes in and locks, then the whole magazine --------------------------------------------

        void MakeKaiser(bool lite)
        {
            var c = V(0.92f, 0, -0.08f);
            Color lime = C(0x9DF53C, 0.9f), red = C(0xFF3B30, 0.95f), white = C(0xFFFFFF, 1);
            parts.Add(age =>
            {
                float g = Smooth(0, 11, age), e = Smooth(End - 4, End + 20, age);
                if (g <= 0 || e >= 1) return;
                float s = Lerp(2.1f, 1, g) * (1 + 0.45f * e), w = 0.034f * (1 - e) * (0.4f + 0.6f * g), turn = age < 12 ? age * 0.16f : 1.92f + (age - 12) * 0.018f;
                var col = age < 12 ? lime : age < 16 ? white : red;
                for (int i = 0; i < 4; i++) Loop(c, V(1, 0, 0), V(0, 1, 0), 0.66f * s, 0.66f * s, w, turn + i * Pi / 2 + 0.22f, turn + (i + 1) * Pi / 2 - 0.22f, 12, 6, (u, k) => col);
                for (int i = 0; i < 3; i++) Loop(c, V(1, 0, 0), V(0, 1, 0), 0.4f * s, 0.4f * s, w * 0.8f, -turn * 1.4f + i * Tau / 3 + 0.3f, -turn * 1.4f + (i + 1) * Tau / 3 - 0.3f, 10, 6, (u, k) => col);
                for (int i = 0; i < 4; i++)
                {
                    var d = V(Cos(i * Pi / 2), Sin(i * Pi / 2), 0);
                    Box(c + d * (0.68f * s), V(0.17f * s, w * 0.75f, w * 0.75f), d, V(-d.y, d.x, 0), col, col);
                }
                // the paw in the middle of it
                float r = 0.21f * Math.Min(1, g * 1.4f) * (1 - e) * (age > 11 && age < 18 ? 1.25f : 1);
                var up = Upright(out var side);
                Egg(c - up * (r * 0.3f), side * (r * 0.62f), up * (r * 0.5f), V(0, 0, r * 0.3f), _ => col, 9, 7);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i - 1.5f) * 0.52f;
                    Egg(c + side * (Sin(a) * r * 0.98f) + up * (Cos(a) * r * 0.98f - r * 0.22f), side * (r * 0.21f), up * (r * 0.3f), V(0, 0, r * 0.2f), _ => col, 7, 5);
                }
            });
            int n = lite ? 8 : 16;
            for (int i = 0; i < n; i++)
            {
                var dir = Dir(Lerp(-27, 27, (i * 7 % n + 0.5f) / n) + R(-2, 2), R(-18, 24));
                float delay = 9 + i * (lite ? 3.4f : 2.1f);
                Color hot = C(0xFFFBE0, 1), tracer = C(0xFFA62B, 0.95f);
                parts.Add(age =>
                {
                    float u = (age - delay) / 13;
                    if (u <= 0 || u >= 1.45f) return;
                    float a = 2.45f * Math.Max(0, u - 0.45f), b = 2.45f * Math.Min(1, u);
                    Tube(new List<Vector3> { dir * a, dir * Lerp(a, b, 0.82f), dir * b }, new List<float> { 0.003f, 0.034f, 0.004f }, 6, 1, true, (v, k) => k == 4 || k == 3 ? hot : tracer);
                });
            }
            for (int i = 0; i < (lite ? 5 : 14); i++)     // the empties
                Throw(Dir(R(-60, 60), R(-20, 55)), R(0.3f, 1.3f), R(0.06f, 0.085f), 8 + i * 2, R(40, 58), 0.9f, R(0.25f, 0.45f), false, (p, x, y, r) =>
                    Tube(new List<Vector3> { p - x * r, p + x * (r * 0.5f), p + x * (r * 0.62f), p + x * r }, new List<float> { r * 0.42f, r * 0.4f, r * 0.3f, r * 0.28f }, 7, 1, true, (u, k) => k == 4 || k == 5 ? C(0xFFE3A0, 0.5f) : C(0xD2952E, 0.2f), true));
        }

        // ---- Grudge, UNHINGED: four claws one way, four back the other ------------------------------------------------------------

        void MakeGrudge(bool lite)
        {
            for (int set = 0; set < (lite ? 1 : 2); set++)
                for (int i = 0; i < 4; i++)
                {
                    float off = (i - 1.5f) * 0.27f, lean = (set == 0 ? -17 : 17) * Pi / 180, delay = set * 11 + i * 1.6f, bow = set == 0 ? 0.24f : -0.24f, len = 2.0f - Math.Abs(i - 1.5f) * 0.16f, w = 0.105f - set * 0.02f;
                    Color hot = C(0xFFF0F8, 1), pink = C(0xFF2E9A, 0.85f), deep = C(0x8E0E52, 0.4f);
                    parts.Add(age =>
                    {
                        float h = Smooth(0, 8, age - delay), e = Smooth(End - 12, End + 14, age - delay * 0.6f);
                        if (h <= 0 || e >= 1) return;
                        var pts = new List<Vector3>(); var rad = new List<float>();
                        const int n = 18;
                        for (int q = 0; q <= n; q++)
                        {
                            float v = Lerp(e, h, q / (float)n);
                            float x = 0.02f + len * v, y = off * (0.75f + 0.5f * v) + bow * Sin(Pi * v);
                            pts.Add(V(x * Cos(lean) - y * Sin(lean), x * Sin(lean) + y * Cos(lean), -0.22f * Sin(Pi * v) + set * 0.1f));
                            rad.Add(w * Hump(0.06f + v * 0.94f, 0.8f) * Math.Min(1, 6 * (1 - q / (float)n) + 0.02f) * (1 - 0.5f * e) + 0.001f);
                        }
                        Tube(pts, rad, 4, 0.55f, true, (u, k) => k == 2 ? hot : k == 3 ? pink : deep);
                    });
                }
            for (int i = 0; i < (lite ? 6 : 18); i++)     // what they tore out, and the studs off her collar
            {
                bool stud = i % 3 == 2;
                var c = i % 3 == 0 ? C(0xFF2E9A, 0.6f) : C(0x4A2138, 0.1f);
                Throw(Dir(R(-44, 44), R(-30, 45)), R(0.4f, 1.8f), stud ? R(0.05f, 0.075f) : R(0.07f, 0.14f), R(2, 16), R(44, 66), 0.4f, R(0.12f, 0.3f), false, (p, x, y, r) =>
                {
                    if (stud) Octa(p, x * (r * 1.7f), y * r, Vector3.Cross(x, y) * r, C(0xC9D2E0, 0.3f));
                    else Cut(p, x, y, ShredRim, r, r * 0.12f, c, Mix(c, C(0xFFFFFF, 0.8f), 0.5f));
                });
            }
        }

        static readonly Vector2[] ShredRim = { new Vector2(1.2f, 0.1f), new Vector2(0.2f, 0.5f), new Vector2(-0.9f, 0.35f), new Vector2(-0.5f, -0.1f), new Vector2(-0.8f, -0.55f), new Vector2(0.25f, -0.35f) };

        // ---- Echo, ECHOLOCATION: rings of sound opening as they go, and the colony riding them ----------------------------------------

        void MakeEcho(bool lite)
        {
            for (int i = 0; i < (lite ? 4 : 7); i++)
            {
                float delay = i * (lite ? 7 : 5.5f);
                Color rim = i % 2 == 0 ? C(0xE044FF, 0.8f) : C(0x7C3BF0, 0.7f), hot = C(0xFBE6FF, 1);
                parts.Add(age =>
                {
                    float t = (age - delay) / 46;
                    if (t <= 0 || t >= 1) return;
                    float o = 1 - (1 - t) * (1 - t), x = 0.06f + 1.9f * o;
                    Loop(V(x, 0, 0), V(0, 1, 0), V(0, 0, 1), 0.13f + 0.42f * x, 0.13f + 0.42f * x, 0.05f * Smooth(0, 0.08f, t) * Pow(1 - t, 0.7f), 0, Tau, 48, 6,
                         (u, k) => k == 0 || k == 5 ? hot : rim, null, 0.07f, 9, age * 0.7f);
                });
            }
            int n = lite ? 5 : 11;
            for (int i = 0; i < n; i++)
            {
                var dir = Dir(Lerp(-36, 36, (i * 4 % n + 0.5f) / n) + R(-3, 3), R(-20, 36));
                float far = R(0.8f, 2.0f), size = R(0.17f, 0.27f), delay = R(1, 14), seed = R(0, 6);
                parts.Add(age =>
                {
                    float t = (age - delay) / 66;
                    if (t <= 0 || t >= 1) return;
                    float o = 1 - (1 - t) * (1 - t) * (1 - t), r = size * Smooth(0, 0.12f, t) * (1 - Smooth(0.78f, 1, t));
                    if (r > 0.01f) Bat(dir * (0.1f + far * o) + V(0, Sin(age * 0.17f + seed) * 0.07f, 0), r, Sin(age * 0.62f + seed) * 0.75f + 0.1f);
                });
            }
            for (int i = 0; i < (lite ? 8 : 20); i++)
                AddBit(Dir(R(-48, 48), R(-40, 45)), R(0.5f, 2.1f), R(0.012f, 0.026f), i % 2 == 0 ? C(0xF6C8FF, 1) : C(0xE044FF, 0.9f), 0, R(24, 56), R(1, 2.6f));
        }

        // facing us, wings up by `flap` (radians)
        void Bat(Vector3 p, float r, float flap)
        {
            var up = Upright(out var side);
            Color wing = C(0x9A4FE6, 0.3f), rim = C(0xDDA6FF, 0.7f), fur = C(0x5A3796, 0.1f), eye = C(0xFF7BFF, 1);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 wx = side * (s * Cos(flap)) + up * Sin(flap), wy = up * Cos(flap) - side * (s * Sin(flap));
                Cut(p + wx * (r * 0.62f) + wy * (r * 0.1f), wx, wy, WingRim, r, r * 0.035f, wing, rim);
                Octa(p + up * (r * 0.42f) + side * (s * r * 0.15f), up * (r * 0.26f), side * (r * 0.1f), V(0, 0, r * 0.08f), fur);
                Ball(p + side * (s * r * 0.09f) + up * (r * 0.2f) - V(0, 0, r * 0.2f), V(r, r, r) * 0.055f, eye, 6, 4);
            }
            Egg(p, side * (r * 0.2f), up * (r * 0.34f), V(0, 0, r * 0.2f), _ => fur, 9, 7);
        }

        // (one wing round its own middle, the body to its left)
        static readonly Vector2[] WingRim =
        {
            new Vector2(-0.55f, 0.02f), new Vector2(-0.12f, 0.36f), new Vector2(0.62f, 0.44f), new Vector2(0.78f, -0.18f), new Vector2(0.46f, -0.04f),
            new Vector2(0.3f, -0.36f), new Vector2(0.02f, -0.1f), new Vector2(-0.18f, -0.4f), new Vector2(-0.4f, -0.14f),
        };

        // ---- Kroakus, JADE MOON: his crescents go out and come home; kunai, trailing his scarf, don't ------------------------------------

        void MakeKroakus(bool lite)
        {
            int n = lite ? 2 : 4;
            for (int i = 0; i < n; i++)
            {
                var dir = Dir(Lerp(-20, 20, i / (n - 1f)), i % 2 == 0 ? -10 : 18);
                float reach = R(1.45f, 1.95f), wide = (i % 2 == 0 ? 1 : -1) * R(0.3f, 0.45f), size = R(0.27f, 0.38f), delay = i * 3;
                parts.Add(age =>
                {
                    float t = (age - delay) / 66;
                    if (t <= 0 || t >= 1) return;
                    Basis(dir, out var up, out _);
                    float grow = Smooth(0, 0.1f, t) * (1 - Smooth(0.9f, 1, t));
                    for (int q = 0; q < (lite ? 1 : 3); q++) // itself, and where it just was
                    {
                        float w = t - q * 0.035f;
                        if (w <= 0) break;
                        Crescent(dir * (reach * Hump(w, 0.75f)) + up * (wide * Sin(Tau * w)) + V(0, 0, q * 0.05f), age * 0.5f - q * 0.55f, size * grow * (1 - q * 0.2f), q);
                    }
                });
            }
            for (int i = 0; i < (lite ? 4 : 8); i++)
            {
                var dir = Dir(Lerp(-34, 34, (i + 0.5f) / (lite ? 4 : 8)) + R(-3, 3), R(-22, 30));
                float far = R(1.2f, 2.1f), size = R(0.16f, 0.21f), delay = R(0, 7), seed = R(0, 6);
                Color steel = C(0x9FB4BE, 0.2f), scarf = C(0xF26A1F, 0.35f), scarfLit = C(0xFFA04D, 0.6f);
                parts.Add(age =>
                {
                    float g = Pop((age - delay) / 9), e = Smooth(End - 6, End + 14, age - delay);
                    if (g <= 0 || e >= 1) return;
                    Basis(dir, out var up, out var near);
                    float r = size * (1 - e) * Math.Min(1, g * 1.5f);
                    var p = dir * (far * g + 0.12f * age / Life);
                    Octa(p, dir * r, up * (r * 0.3f), near * (r * 0.14f), steel);
                    Tube(new List<Vector3> { p - dir * (r * 0.7f), p - dir * (r * 1.35f) }, new List<float> { r * 0.09f, r * 0.09f }, 6, 1, false, (u, k) => C(0x3A2B22));
                    Loop(p - dir * (r * 1.5f), dir, up, r * 0.17f, r * 0.17f, r * 0.05f, 0, Tau, 12, 5, (u, k) => steel);
                    var pts = new List<Vector3>(); var rad = new List<float>();
                    for (int q = 0; q <= 9; q++)
                    {
                        float v = q / 9f;
                        pts.Add(p - dir * (r * 1.6f + 0.42f * v * Math.Min(1, g)) + up * (Sin(v * 7 - age * 0.5f + seed) * 0.05f * v));
                        rad.Add(r * 0.16f * (1 - 0.8f * v) + 0.001f);
                    }
                    Tube(pts, rad, 6, 0.5f, false, (u, k) => k == 4 ? scarfLit : scarf);
                });
            }
            for (int i = 0; i < (lite ? 5 : 11); i++) Puff(Dir(R(-60, 60), R(-40, 40)) * R(0.08f, 0.6f), R(0.1f, 0.21f), R(0, 8), R(34, 60), i % 2 == 0 ? C(0x2F7A5A, 0.3f) : C(0x59B48A, 0.4f));
        }

        void Crescent(Vector3 p, float turn, float r, int ghost)
        {
            if (r < 0.01f) return;
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int i = 0; i <= 18; i++)
            {
                float v = i / 18f, a = turn + Lerp(-1.95f, 1.95f, v), o = Hump(v, 1);
                pts.Add(p + V(Cos(a), Sin(a), 0) * (r * (1 - 0.16f * o)));
                rad.Add(r * 0.34f * Pow(o, 0.85f) + 0.001f);
            }
            Color edge = C(0xE4FFF0, 0.95f), jade = C(0x35D983, 0.5f), dark = C(0x12734A, 0.2f), trail = C(0x37D586, 0.85f);
            Tube(pts, rad, 4, 0.4f, true, (u, k) => ghost > 0 ? trail : k == 2 ? jade : k == 3 ? edge : dark);
        }

        // ---- Briggs, CAVE-IN: the mine, all of it --------------------------------------------------------------------------------------

        void MakeBriggs(bool lite)
        {
            int n = lite ? 8 : 17;
            for (int i = 0; i < n; i++)
            {
                var shape = RockShape();
                bool ore = i % 3 == 0;
                Color c = i % 3 == 1 ? C(0x8B7359, 0.05f) : i % 3 == 2 ? C(0x5E4C3E, 0.02f) : C(0x75614E, 0.05f);
                float big = i < n / 3 ? R(0.24f, 0.33f) : R(0.09f, 0.19f);
                Throw(Dir(Lerp(-40, 40, (i * 5 % n + 0.5f) / n), R(-28, 36)), R(0.45f, 1.85f), big, R(0, 9), R(62, 78), 0.85f, R(0.04f, 0.12f), false, (p, x, y, r) =>
                {
                    Rock(p, x, y, r, shape, c);
                    if (!ore) return;
                    var z = Vector3.Cross(x, y);
                    Octa(p + (x - z) * (r * 0.55f), (x - z) * (r * 0.36f), y * (r * 0.17f), (x + z) * (r * 0.12f), C(0xFFB02E, 0.95f));
                    Octa(p + (y * 0.8f - x) * (r * 0.6f), (y - x) * (r * 0.3f), z * (r * 0.17f), (x + y) * (r * 0.12f), C(0xFFD36B, 1));
                });
            }
            for (int i = 0; i < (lite ? 2 : 5); i++)      // the props that held it up
                Throw(Dir(R(-32, 32), R(-20, 30)), R(0.6f, 1.6f), R(0.27f, 0.38f), R(0, 6), R(60, 74), 0.7f, R(0.05f, 0.1f) * (i % 2 * 2 - 1), true, (p, x, y, r) =>
                {
                    Box(p, V(r, r * 0.17f, r * 0.17f), x, y, C(0xA36B36, 0.1f), C(0x5F3B1D));
                    for (int s = -1; s <= 1; s += 2) Box(p + x * (s * r * 0.78f), V(r * 0.07f, r * 0.2f, r * 0.2f), x, y, C(0x9AA5B5, 0.15f), C(0x4B5566));
                });
            for (int i = 0; i < (lite ? 1 : 2); i++)
                Throw(Dir(i == 0 ? 17 : -19, 24), i == 0 ? 1.35f : 1.0f, 0.36f, 3 + i * 4, 72, 0.5f, i == 0 ? -0.2f : 0.17f, true, Pickaxe);
            for (int i = 0; i < (lite ? 5 : 11); i++) Puff(Dir(R(-62, 62), R(-40, 20)) * R(0.08f, 0.75f), R(0.1f, 0.2f), R(0, 9), R(36, 62), i % 2 == 0 ? C(0xB4946C, 0.35f) : C(0xD9BE94, 0.45f));
        }

        void Pickaxe(Vector3 p, Vector3 x, Vector3 y, float r)
        {
            Box(p, V(r * 0.95f, r * 0.075f, r * 0.075f), x, y, C(0xB67A3E, 0.1f), C(0x6B4322));
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int i = 0; i <= 8; i++)
            {
                float v = i / 4f - 1;
                pts.Add(p + x * (r * (0.92f - 0.24f * v * v)) + y * (r * 0.72f * v));
                rad.Add(r * (0.13f - 0.115f * Math.Abs(v)));
            }
            Tube(pts, rad, 5, 0.9f, true, (u, k) => k == 3 ? C(0xE3EBF5, 0.45f) : k == 4 || k == 2 ? C(0x9DAABB, 0.15f) : C(0x5F6B7C), true);
        }

        // ---- Finn, SCHOOL'S OUT: a whole class of little whale sharks jumping for joy ----------------------------------------------------

        void MakeFinn(bool lite)
        {
            int n = lite ? 3 : 6;
            for (int i = 0; i < n; i++)
            {
                var dir = Dir(Lerp(-23, 23, (i * 5 % n + 0.5f) / n), i % 2 == 0 ? R(-16, -4) : R(8, 24));
                var arch = Up - dir * Vector3.Dot(Up, dir);
                arch = arch.sqrMagnitude < 0.15f ? V(0, 1, 0) : arch.normalized;
                float far = R(1.55f, 2.3f), high = R(0.34f, 0.56f), size = R(0.52f, 0.72f), delay = i * 3.6f, seed = R(0, 6);
                parts.Add(age =>
                {
                    float t = (age - delay) / 58;
                    if (t <= 0 || t >= 1) return;
                    var d = (dir * far + arch * (high * Pi * Cos(Pi * t))).normalized;
                    float r = size * Smooth(0, 0.1f, t) * (1 - Smooth(0.86f, 1, t));
                    if (r > 0.02f) Shark(dir * (far * t) + arch * (high * Sin(Pi * t) - 0.16f), d, arch, r, age * 0.55f + seed);
                });
            }
            float[] a = lite ? new[] { 30f, -28f } : new[] { 37f, 12f, -13f, -38f };
            foreach (float ang in a)
            {
                var s = new Strand { dir = Dir(ang, R(-12, 12)), bend = V(0, ang >= 0 ? 1 : -1, 0), bow = 0.1f, curl = (ang >= 0 ? -1 : 1) * R(2.3f, 3.0f), len = R(0.8f, 1.15f), width = R(0.12f, 0.16f), delay = R(0, 4), seed = R(0, 100) };
                parts.Add(age => Wave(s, age));
            }
            for (int i = 0; i < (lite ? 14 : 38); i++)
                AddBit(Dir(R(-50, 50), R(-40, 45)), R(0.25f, 2.1f), R(0.016f, 0.05f), i % 3 == 0 ? C(0xF1FFFD, 0.6f) : i % 3 == 1 ? C(0x6CE9FF, 0.4f) : C(0x2A7BF0, 0.2f), 2, R(36, 78), 1);
        }

        void Shark(Vector3 p, Vector3 d, Vector3 up, float r, float beat)
        {
            up = (up - d * Vector3.Dot(up, d)).normalized;
            var side = Vector3.Cross(up, d); if (side.z > 0) side = -side; // (the one turned to us)
            float[] fat = { 0.1f, 0.165f, 0.205f, 0.215f, 0.2f, 0.17f, 0.13f, 0.09f, 0.055f, 0.034f };
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int i = 0; i < fat.Length; i++)
            {
                float v = i / (fat.Length - 1f);
                pts.Add(p + d * (r * (0.5f - v)) + up * (Sin(beat - v * 2.4f) * 0.09f * v * v * r));
                rad.Add(fat[i] * r);
            }
            // (Tube counts its sides from Cross(forward, away from us): which of them is his back?)
            var away = V(0, 0, 1) - d * d.z; away = away.sqrMagnitude < 0.02f ? V(0, 1, 0) : away.normalized;
            bool back0 = Vector3.Dot(Vector3.Cross(-d, away), up) > 0;
            Color blue = C(0x2458E6, 0.18f), light = C(0x4C86FF, 0.35f), white = C(0xF4FAFF, 0.45f), spot = C(0x62EEFF, 1);
            Tube(pts, rad, 12, 1, false, (u, k) =>
            {
                int f = back0 ? k : (k + 6) % 12;          // 0 and 11: along his back; 5 and 6: his belly
                return f >= 4 && f <= 7 ? white : f == 3 || f == 8 ? light : blue;
            }, true);
            var tail = pts[pts.Count - 1];
            Cut(tail - d * (r * 0.07f), -d, up, TailRim, r, r * 0.016f, blue, light);
            Cut(p + up * (r * 0.26f) - d * (r * 0.05f), -d, up, FinRim, r, r * 0.016f, blue, light);
            var flap = (side * 0.75f - up * 0.65f + up * (0.3f * Sin(beat))).normalized;
            Cut(p + d * (r * 0.1f) + flap * (r * 0.25f), -d, flap, FinRim, r * 1.1f, r * 0.016f, light, blue);
            var eye = p + d * (r * 0.34f) + side * (r * 0.155f) + up * (r * 0.045f);
            Ball(eye, V(r, r, r) * 0.058f, C(0xFFFFFF, 0.8f), 8, 6);
            Ball(eye + side * (r * 0.032f) + d * (r * 0.008f), V(r, r, r) * 0.038f, C(0x0B1230, 0.5f), 7, 5);
            for (int i = 0; i < 6; i++)
            {
                float v = 0.24f + i * 0.095f, w = r * (0.026f - i * 0.0022f);
                int at = (int)(v * (fat.Length - 1));
                var o = (side * 0.72f + up * (i % 2 == 0 ? 0.68f : 0.32f)).normalized;
                Ball(Vector3.Lerp(pts[at], pts[at + 1], v * (fat.Length - 1) - at) + o * (Lerp(fat[at], fat[at + 1], v * (fat.Length - 1) - at) * r), V(w, w, w), spot, 6, 4);
            }
        }

        static readonly Vector2[] FinRim = { new Vector2(-0.11f, -0.1f), new Vector2(0.02f, 0.05f), new Vector2(0.15f, 0.16f), new Vector2(0.12f, -0.1f) };
        static readonly Vector2[] TailRim = { new Vector2(-0.07f, 0), new Vector2(0.07f, 0.13f), new Vector2(0.2f, 0.25f), new Vector2(0.1f, 0.0f), new Vector2(0.17f, -0.19f), new Vector2(0.05f, -0.1f) };

        // ---- Scourge, ANCHORS AWEIGH: the anchor slung out to the end of its chain and hauled back, his arms after it ---------------------

        void MakeScourge(bool lite)
        {
            float lean = R(-5, 5);
            parts.Add(age =>
            {
                float g = Pop(age / 15), e = Smooth(End - 2, End + 24, age);
                if (g <= 0 || e >= 1) return;
                float reach = 1.0f * g * (1 - e);
                var d = Dir(lean + 9 * Sin(age * 0.15f), -4);
                Basis(d, out var up, out var near);
                int i = 0;
                for (float s = reach; s > -0.05f; s -= 0.098f, i++)
                    Loop(d * s + down * (0.07f * Sin(Pi * Clamp01(s / Math.Max(0.1f, reach)))), d, i % 2 == 0 ? up : near, 0.068f, 0.043f, 0.0165f, 0, Tau, 10, 5, (u, k) => k == 0 || k == 4 ? C(0xC3CEDD, 0.3f) : C(0x6A788E, 0.05f));
                Anchor(d * reach, d, up, near, (lite ? 0.72f : 0.8f) * Math.Min(1, g * 1.2f));
            });
            float[] a = lite ? new[] { 34f, -34f } : new[] { 42f, 25f, -25f, -42f, 33f, -33f };
            for (int i = 0; i < a.Length; i++)
            {
                var dir = Dir(a[i], i < 4 ? R(-16, 6) : 30);
                float len = R(1.15f, 1.6f) * (i < 4 ? 1 : 0.75f), w = R(0.105f, 0.135f), delay = 2 + i * 1.5f, seed = R(0, 100), curl = (a[i] > 0 ? 1 : -1) * R(3.2f, 4.6f);
                parts.Add(age => Arm(dir, len, w, delay, seed, curl, age));
            }
            for (int i = 0; i < (lite ? 6 : 16); i++)
                Throw(Dir(R(-46, 46), R(-30, 45)), R(0.4f, 1.9f), R(0.05f, 0.085f), R(2, 14), R(46, 68), 0.75f, R(0.15f, 0.35f), false, Coin);
        }

        void Anchor(Vector3 p, Vector3 d, Vector3 up, Vector3 near, float r)
        {
            Color iron = C(0x7487A3, 0.08f), lit = C(0xCBD8EA, 0.35f), dark = C(0x43516A, 0.02f), gold = C(0xF2B93B, 0.4f);
            Loop(p, d, up, r * 0.13f, r * 0.13f, r * 0.035f, 0, Tau, 16, 6, (u, k) => gold);
            var crown = p + d * r;
            Tube(new List<Vector3> { p + d * (r * 0.12f), p + d * (r * 0.5f), crown }, new List<float> { r * 0.06f, r * 0.066f, r * 0.085f }, 6, 1, true, (u, k) => k == 4 ? lit : k == 3 || k == 5 ? iron : dark, true);
            Box(p + d * (r * 0.27f), V(r * 0.3f, r * 0.045f, r * 0.045f), up, d, iron, dark);
            for (int s = -1; s <= 1; s += 2) Ball(p + d * (r * 0.27f) + up * (s * r * 0.31f), V(r, r, r) * 0.065f, gold, 8, 6);
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int i = 0; i <= 14; i++)
            {
                float b = i / 7f - 1;
                pts.Add(crown + up * (b * r * 0.52f) - d * (b * b * r * 0.36f));
                rad.Add(r * (0.095f - 0.045f * Math.Abs(b)));
            }
            Tube(pts, rad, 6, 0.85f, true, (u, k) => k == 4 ? lit : k == 3 || k == 5 ? iron : dark, true);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 y = (up * (s * 0.62f) - d * 0.78f).normalized, x = Vector3.Cross(y, near).normalized;
                Cut(crown + up * (s * r * 0.5f) - d * (r * 0.36f), x, y, FlukeRim, r, r * 0.04f, iron, lit);
            }
            Ball(crown, V(r, r, r) * 0.1f, gold, 9, 7);
        }

        static readonly Vector2[] FlukeRim = { new Vector2(0, 0.24f), new Vector2(-0.17f, -0.09f), new Vector2(0, -0.04f), new Vector2(0.17f, -0.09f) };

        void Arm(Vector3 dir, float len, float w, float delay, float seed, float curl, float age)
        {
            float g = Pop((age - delay) / (Out + 2)), e = Smooth(End, End + 24, age - delay * 0.5f);
            if (g <= 0 || e >= 1) return;
            const int n = 22;
            var pts = new List<Vector3>(); var rad = new List<float>();
            Basis(dir, out var up, out var near);
            var p = Vector3.zero;
            float roll = curl * (0.7f + 0.3f * Smooth(4, 34, age)), l = len * (1 - e);
            for (int i = 0; i < n; i++)
            {
                float v = i / (n - 1f), k = Smooth(0.45f, 1, v), ang = roll * k * k + Sin(v * 6 - age * 0.2f + seed) * 0.28f * v;
                if (i > 0) p += (dir * Cos(ang) + up * Sin(ang)) * (l * g / (n - 1) * (1 - 0.45f * k));
                pts.Add(p);
                rad.Add(w * (0.55f + 0.45f * Smooth(0, 0.25f, v)) * Pow(1 - v, 0.7f) * (1 - 0.5f * e) + 0.003f);
            }
            Color skin = C(0xE0404A, 0.12f), lit = C(0xFF8176, 0.35f), deep = C(0x9A2038, 0.05f), cup = C(0xFFD9C2, 0.45f);
            Tube(pts, rad, 10, 0.85f, false, (u, k) => k == 7 ? lit : k == 6 || k == 8 ? skin : deep);
            for (int i = 2; i < n - 5; i += 2)              // the suckers, on the inside of the curl
            {
                var d = (pts[i + 1] - pts[i - 1]).normalized;
                var under = Vector3.Cross(d, V(0, 0, -1)).normalized * (curl > 0 ? -1 : 1);
                float r = rad[i] * 0.42f;
                Ball(pts[i] + (under * 0.62f + V(0, 0, -0.62f)) * rad[i], V(r, r, r), cup, 7, 5);
            }
        }

        void Coin(Vector3 p, Vector3 x, Vector3 y, float r)
        {
            Cut(p, x, y, RoundRim, r, r * 0.13f, C(0xFFC62E, 0.4f), C(0xFFF0A8, 0.8f));
            Cut(p, x, y, RoundRim, r * 0.62f, r * 0.19f, C(0xFFE27A, 0.6f), C(0xC98A17, 0.2f));
        }

        static readonly Vector2[] RoundRim = Rim(12, _ => 1);

        // ---- Tuga, GEODE: his shell cracks off and what is growing under it comes out ----------------------------------------------------------

        void MakeTuga(bool lite)
        {
            int n = lite ? 7 : 13;
            for (int i = 0; i < n; i++)
            {
                float a = Lerp(-52, 52, (i * 5 % n + 0.5f) / n) + R(-3, 3);
                var dir = Dir(a, R(-26, 34));
                float len = R(1.0f, 1.75f) * (1 - 0.35f * Math.Abs(a) / 52), w = R(0.1f, 0.165f), delay = i % 5 * 1.7f, seed = R(0, 6);
                parts.Add(age => Crystal(Vector3.zero, dir, len, w, delay, seed, age));
                Basis(dir, out var up, out _);
                for (int s = 0; s < (lite ? 1 : 2); s++)        // the ones that grow on it
                {
                    var side = Turn(up, dir, R(-1.9f, 1.9f) + (s == 0 ? 0 : Pi));
                    Vector3 from = dir * (len * R(0.35f, 0.6f)), way = (dir * 0.75f + side * 0.65f).normalized;
                    float l2 = len * R(0.26f, 0.4f), w2 = w * R(0.5f, 0.68f), d2 = delay + 7 + s * 3, seed2 = R(0, 6);
                    parts.Add(age => Crystal(from, way, l2, w2, d2, seed2, age));
                }
                for (int q = 0; q < (lite ? 2 : 4); q++)         // ...and what is left of it: diamonds
                    bits.Add(new Bit { at = dir * (len * R(0.35f, 0.95f)), vel = dir * R(0.1f, 0.35f) + V(R(-0.2f, 0.2f), R(-0.2f, 0.2f), R(-0.2f, 0.2f)), axis = V(R(-1, 1), 1, R(-1, 1)).normalized, size = R(0.026f, 0.05f), delay = End + delay + R(-2, 6), spin = R(0.1f, 0.3f), life = R(16, 24), stretch = 1.5f, c = q % 2 == 0 ? C(0xE9FFFB, 0.9f) : C(0x3EEBD3, 0.7f), shape = 1, fall = 0.25f });
            }
            for (int i = 0; i < (lite ? 5 : 11); i++)
            {
                var c = i % 3 == 0 ? C(0xC7B083, 0.05f) : i % 3 == 1 ? C(0x9A8560, 0.02f) : C(0x7C93A3, 0.04f);
                Throw(Dir(R(-52, 52), R(-32, 42)), R(0.7f, 1.95f), R(0.11f, 0.2f), R(0, 4), R(54, 72), 0.6f, R(0.08f, 0.18f), false, (p, x, y, r) => Plate(p, Vector3.Cross(x, y), x, r, r * 0.2f, c));
            }
        }

        // a six-sided column with a cut point; it ends by flashing white and going to pieces
        void Crystal(Vector3 from, Vector3 dir, float len, float w, float delay, float seed, float age)
        {
            float g = Pop((age - delay) / 7), e = Smooth(End - 5, End + 5, age - delay);
            if (g <= 0 || e >= 1) return;
            g *= 1 + 0.05f * age / Life;
            var pts = new List<Vector3> { from, from + dir * (len * 0.12f * g), from + dir * (len * 0.76f * g), from + dir * (len * g) };
            var rad = new List<float> { w * 0.7f, w * g, w * 1.05f * g, 0.002f };
            Color white = C(0xFFFFFF, 1), lit = Mix(C(0xCFFFF6, 0.75f), white, e), teal = Mix(C(0x2FDCC4, 0.35f), white, e), deep = Mix(C(0x118C86, 0.15f), white, e), dark = Mix(C(0x0B5C66, 0.05f), white, e);
            int tilt = (int)seed % 3;
            Tube(pts, rad, 6, 0.95f, true, (u, k) => k == 4 ? (tilt == 0 ? lit : teal) : k == 3 ? (tilt == 1 ? lit : deep) : k == 5 ? (tilt == 2 ? lit : u > 0.7f ? teal : deep) : dark);
        }

        // ---- Maverick, BOMBS AWAY: a run of them, one after another, all the way out ------------------------------------------------------------

        void MakeMaverick(bool lite)
        {
            int n = lite ? 4 : 8;
            for (int i = 0; i < n; i++)
            {
                float along = (i + 0.4f) / n;
                var at = V(0.32f + 1.55f * along, (i % 2 == 0 ? 1 : -1) * R(0.12f, 0.5f) * (0.5f + 0.6f * along), R(-0.25f, 0.25f));
                float when = 7 + i * (lite ? 9 : 5), size = R(0.21f, 0.31f), seed = R(0, 6);
                parts.Add(age =>
                {
                    float t = (age - when + 15) / 15;
                    if (t <= 0 || t >= 1) return;
                    var arch = Up * (0.55f * t * (1 - t));
                    Bomb(at * t + arch, (at + Up * (0.55f * (1 - 2 * t))).normalized, 0.13f * Smooth(0, 0.2f, t));
                });
                var lumps = new Vector3[lite ? 6 : 10];
                for (int q = 0; q < lumps.Length; q++) lumps[q] = q == 0 ? Vector3.zero : V(R(-1, 1), R(-1, 1), R(-1, 1)).normalized * R(0.5f, 0.95f);
                parts.Add(age => Boom(at, (age - when) / 36, size, lumps, seed));
            }
            for (int i = 0; i < (lite ? 3 : 9); i++)      // (he sheds a bit)
                Throw(Dir(R(-48, 48), R(-20, 45)), R(0.4f, 1.6f), R(0.12f, 0.17f), R(4, 24), R(46, 58), 0.3f, R(0.06f, 0.14f), true, (p, x, y, r) => Cut(p, x, y, FeatherRim, r, r * 0.05f, C(0xF7F4EC, 0.4f), C(0xC9C2B4, 0.1f)));
            for (int i = 0; i < (lite ? 10 : 28); i++)
                AddBit(Dir(R(-46, 46), R(-35, 45)), R(0.5f, 2.1f), R(0.016f, 0.036f), i % 2 == 0 ? C(0xFFE58A, 1) : C(0xFF7A1F, 0.9f), 0, R(30, 72), R(1, 2.6f));
        }

        static readonly Vector2[] FeatherRim = { new Vector2(1.05f, 0.05f), new Vector2(0.55f, 0.27f), new Vector2(-0.35f, 0.24f), new Vector2(-1, 0.03f), new Vector2(-0.35f, -0.17f), new Vector2(0.1f, -0.1f), new Vector2(0.55f, -0.2f) };

        void Bomb(Vector3 p, Vector3 d, float r)
        {
            if (r < 0.01f) return;
            Basis(d, out var up, out var near);
            Color shell = C(0x4A5262, 0.08f), band = C(0xFF4B33, 0.6f);
            Egg(p, d * (r * 1.15f), up * (r * 0.62f), near * (r * 0.62f), v => v.x > 0.3f && v.x < 0.72f ? band : shell, 10, 9);
            for (int i = 0; i < 2; i++) Cut(p - d * (r * 1.15f), -d, i == 0 ? up : near, VaneRim, r, r * 0.05f, band, shell);
        }

        static readonly Vector2[] VaneRim = { new Vector2(-0.3f, 0), new Vector2(0.15f, 0.55f), new Vector2(0.45f, 0.55f), new Vector2(0.3f, 0), new Vector2(0.45f, -0.55f), new Vector2(0.15f, -0.55f) };

        void Boom(Vector3 at, float t, float size, Vector3[] lumps, float seed)
        {
            if (t <= 0 || t >= 1) return;
            float swell = Pop(t * 4.5f), fade = 1 - Smooth(0.5f, 1, t);
            for (int i = 0; i < lumps.Length; i++)
            {
                // white-hot, then fire, then smoke, the outside of it cooling first
                float heat = t + (i == 0 ? -0.12f : 0.07f * Sin(seed + i * 2.1f));
                var c = heat < 0.1f ? C(0xFFFFFF, 1) : heat < 0.3f ? Mix(C(0xFFFBD0, 1), C(0xFFC22E, 0.9f), (heat - 0.1f) / 0.2f) : heat < 0.52f ? Mix(C(0xFFC22E, 0.9f), C(0xF2531A, 0.6f), (heat - 0.3f) / 0.22f) : Mix(C(0xF2531A, 0.6f), C(0x54484C, 0.02f), Clamp01((heat - 0.52f) / 0.16f));
                float r = size * (i == 0 ? 0.92f : 0.62f + 0.14f * Sin(seed * 3 + i * 1.7f)) * swell * fade;
                if (r > 0.004f) Ball(at + lumps[i] * (size * (0.35f + 0.75f * swell + 0.5f * t)) + Up * (0.2f * t * t), V(r, r, r), c, 9, 7);
            }
            float ring = Smooth(0, 0.34f, t);
            if (ring < 1) Loop(at, V(1, 0, 0), V(0, 1, 0), size * (0.8f + 2.0f * ring), size * (0.8f + 2.0f * ring), 0.032f * (1 - ring), 0, Tau, 26, 5, (u, k) => C(0xFFF2B8, 1));
        }

        // ---- Jackpot, ROYAL FLUSH: the hand laid down, the dice after it, and the house pays -------------------------------------------------------

        void MakeJackpot(bool lite)
        {
            int n = lite ? 3 : 5;
            for (int i = 0; i < n; i++)
            {
                int card = i;
                float to = Lerp(-38, 38, i / (n - 1f)) * Pi / 180, delay = i * 1.7f, spin = R(0.8f, 1.8f) * (i % 2 * 2 - 1), size = lite ? 0.9f : 1;
                parts.Add(age =>
                {
                    float g = Pop((age - delay) / Out), e = Smooth(End - 4, End + 24, age - delay);
                    if (g <= 0 || e >= 1) return;
                    float a = to * Smooth(3, 17, age - delay) + 0.03f * Sin(age * 0.12f + card);
                    Vector3 d = V(Cos(a), Sin(a), 0), x = V(-Sin(a), Cos(a), 0);
                    var p = d * (1.06f * g * size + 0.9f * e * e) + V(0, 0, 0.1f - 0.05f * card);
                    if (e > 0) { d = Turn(d, V(0.3f, 0.2f, 1).normalized, spin * e); x = Turn(x, V(0.3f, 0.2f, 1).normalized, spin * e); }
                    Card(p, x, d, size * (1 - e * e) * Math.Min(1, 0.4f + 0.6f * g), card);
                });
            }
            for (int i = 0; i < (lite ? 1 : 3); i++)
                Throw(Dir(i == 0 ? 6 : i == 1 ? 31 : -30, 32), i == 0 ? 1.85f : 1.6f, R(0.105f, 0.13f), 4 + i * 3, 70, 0.55f, R(0.1f, 0.17f), false, Die);
            for (int i = 0; i < (lite ? 8 : 22); i++)
                Throw(Dir(R(-52, 52), R(-35, 45)), R(0.5f, 2.1f), R(0.05f, 0.085f), R(0, 14), R(46, 70), 0.75f, R(0.15f, 0.35f), false, Coin);
            for (int i = 0; i < (lite ? 6 : 16); i++)
                AddBit(Dir(R(-50, 50), R(-35, 45)), R(0.5f, 2.2f), R(0.014f, 0.03f), i % 2 == 0 ? C(0xFFF3B0, 1) : C(0x3BE07F, 0.9f), 0, R(24, 60), R(1, 2.4f));
        }

        static readonly Vector2[] CardRim = CardShape(0.235f, 0.335f, 0.045f), CardFace = CardShape(0.2f, 0.3f, 0.03f);
        static Vector2[] CardShape(float w, float h, float c) => new[]
        {
            new Vector2(w, h - c), new Vector2(w - c * 0.3f, h - c * 0.3f), new Vector2(w - c, h), new Vector2(-w + c, h), new Vector2(-w + c * 0.3f, h - c * 0.3f), new Vector2(-w, h - c),
            new Vector2(-w, -h + c), new Vector2(-w + c * 0.3f, -h + c * 0.3f), new Vector2(-w + c, -h), new Vector2(w - c, -h), new Vector2(w - c * 0.3f, -h + c * 0.3f), new Vector2(w, -h + c),
        };

        void Card(Vector3 p, Vector3 x, Vector3 y, float r, int suit)
        {
            if (r < 0.02f) return;
            var n = Vector3.Cross(x, y).normalized; if (n.z > 0) n = -n; // (its face: toward us)
            Cut(p, x, y, CardRim, r, r * 0.011f, C(0xF2B93B, 0.45f), C(0xFFE9A6, 0.8f));
            Cut(p + n * (r * 0.006f), x, y, CardFace, r, r * 0.011f, C(0xFFFBF0, 0.55f), C(0xFFFFFF, 0.6f));
            // which way is up for whoever is looking
            if (Vector3.Dot(y, Up) < 0) { y = -y; x = -x; }
            var front = n * (r * 0.02f);
            Pip(p + front, x, y, r * 0.135f, suit);
            Pip(p + front + y * (r * 0.23f) - x * (r * 0.14f), x, y, r * 0.042f, suit);
            Pip(p + front - y * (r * 0.23f) + x * (r * 0.14f), -x, -y, r * 0.042f, suit);
        }

        // spade, heart, club, diamond and his own lucky star
        void Pip(Vector3 p, Vector3 x, Vector3 y, float r, int suit)
        {
            Color red = C(0xE01F35, 0.35f), black = C(0x1B2036, 0.2f), green = C(0x149450, 0.35f);
            float thin = r * 0.05f;
            switch (suit % 5)
            {
                case 0: Cut(p + y * (r * 0.1f), x, -y, HeartRim, r, thin, black, black); Cut(p - y * (r * 0.72f), x, y, StemRim, r, thin, black, black); break;
                case 1: Cut(p, x, y, HeartRim, r, thin, red, red); break;
                case 2: Cut(p, x, y, StarRim, r * 1.15f, thin, green, green); break;
                case 3: Cut(p, x, y, GemRim, r, thin, red, red); break;
                default:
                    Cut(p + y * (r * 0.45f), x, y, RoundRim, r * 0.46f, thin, black, black);
                    Cut(p + x * (r * 0.48f) - y * (r * 0.2f), x, y, RoundRim, r * 0.46f, thin, black, black);
                    Cut(p - x * (r * 0.48f) - y * (r * 0.2f), x, y, RoundRim, r * 0.46f, thin, black, black);
                    Cut(p - y * (r * 0.55f), x, y, StemRim, r * 1.1f, thin, black, black);
                    break;
            }
        }

        static readonly Vector2[] HeartRim =
        {
            new Vector2(0, 0.5f), new Vector2(0.24f, 0.82f), new Vector2(0.6f, 0.88f), new Vector2(0.9f, 0.62f), new Vector2(0.92f, 0.22f), new Vector2(0.62f, -0.28f), new Vector2(0, -0.95f),
            new Vector2(-0.62f, -0.28f), new Vector2(-0.92f, 0.22f), new Vector2(-0.9f, 0.62f), new Vector2(-0.6f, 0.88f), new Vector2(-0.24f, 0.82f),
        };
        static readonly Vector2[] StemRim = { new Vector2(0.08f, 0.35f), new Vector2(0.36f, -0.3f), new Vector2(-0.36f, -0.3f), new Vector2(-0.08f, 0.35f) };
        static readonly Vector2[] GemRim = { new Vector2(0.72f, 0), new Vector2(0, 1), new Vector2(-0.72f, 0), new Vector2(0, -1) };
        static readonly Vector2[] StarRim = StarShape();
        static Vector2[] StarShape()
        {
            var s = new Vector2[10];
            for (int i = 0; i < 10; i++) { float a = Pi / 2 + i * Pi / 5, r = i % 2 == 0 ? 1 : 0.46f; s[i] = new Vector2(Cos(a) * r, Sin(a) * r); }
            return s;
        }

        void Die(Vector3 p, Vector3 x, Vector3 y, float r)
        {
            var z = Vector3.Cross(x, y);
            Box(p, V(r, r, r), x, y, C(0x1FAF5E, 0.2f), C(0x14824A, 0.1f));
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = f < 2 ? x : f < 4 ? y : z, a = f < 2 ? y : f < 4 ? z : x, b = f < 2 ? z : f < 4 ? x : y;
                if (f % 2 == 1) n = -n;
                int spots = f == 0 ? 1 : f == 1 ? 6 : f == 2 ? 2 : f == 3 ? 5 : f == 4 ? 3 : 4;
                if (n.z > 0.3f) continue;                    // (turned well away)
                for (int i = 0; i < 9; i++)
                {
                    int u = i % 3 - 1, v = i / 3 - 1;
                    bool on = u == 0 && v == 0 ? spots % 2 == 1 : u != 0 && v != 0 ? (u == v ? spots > 1 : spots > 3) : v == 0 && spots == 6;
                    if (on) Egg(p + n * r + (a * u + b * v) * (r * 0.52f), a * (r * 0.17f), b * (r * 0.17f), n * (r * 0.06f), _ => C(0xFFF6D8, 0.8f), 7, 4);
                }
            }
        }

        // ---- Kurenai, SEVEN TAILS: one cut, then all seven of them -----------------------------------------------------------------------------------

        void MakeKurenai(bool lite)
        {
            int n = lite ? 5 : 7;
            for (int i = 0; i < n; i++)
            {
                float a = Lerp(-40, 40, i / (n - 1f)), mid = Math.Abs(i - (n - 1) / 2f);
                var dir = Dir(a * 0.92f, i % 2 == 0 ? R(-16, -2) : R(8, 24));
                float len = 1.85f - mid * 0.12f + R(-0.05f, 0.05f), w = R(0.135f, 0.165f), delay = 1 + mid * 2, seed = i * 0.9f, bow = (a >= 0 ? 1 : -1) * (0.05f + mid * 0.05f);
                parts.Add(age => Tail(dir, len, w, delay, seed, bow, age));
            }
            parts.Add(age =>
            {
                float h = Smooth(0, 7, age), e = Smooth(9, 26, age);
                if (h <= 0 || e >= 1) return;
                Loop(V(-0.42f, 0, -0.3f), V(1, 0, 0), V(0, 1, 0), 1.5f, 1.05f, 0.075f * (1 - e * 0.5f), Lerp(1.15f, -1.15f, h), 1.15f - 2.3f * e * h, 26, 5, (u, k) => k == 0 || k == 4 ? C(0xFFFFFF, 1) : C(0xFF4A52, 0.95f), u => Hump(u, 0.7f));
            });
            for (int i = 0; i < (lite ? 5 : 12); i++)     // foxfire
            {
                var at = Dir(R(-42, 42), R(-20, 45)) * R(0.45f, 2.0f);
                float size = R(0.07f, 0.125f), delay = 6 + R(0, 16), seed = R(0, 6), life = R(44, 60);
                parts.Add(age =>
                {
                    float t = (age - delay) / life;
                    if (t <= 0 || t >= 1) return;
                    float r = size * Pop(t * 5) * (1 - Smooth(0.6f, 1, t));
                    if (r > 0.004f) Flame(at + Up * (0.22f * t) + V(Sin(age * 0.13f + seed), Cos(age * 0.11f + seed), 0) * 0.04f, r, age, seed);
                });
            }
        }

        void Tail(Vector3 dir, float len, float w, float delay, float seed, float bow, float age)
        {
            float g = Pop((age - delay) / (Out + 1)), e = Smooth(End, End + 24, age - delay * 0.5f);
            if (g <= 0 || e >= 1) return;
            const int n = 22;
            var pts = new List<Vector3>(); var rad = new List<float>();
            Basis(dir, out var up, out var near);
            for (int i = 0; i < n; i++)
            {
                float v = i / (n - 1f);
                float sway = (Sin(v * 4.4f - age * 0.15f + seed) * 0.1f + Sin(v * 8 - age * 0.24f + seed) * 0.025f) * v;
                pts.Add(dir * (len * v * g * (1 - 0.75f * e)) + up * (sway + bow * Sin(v * 2.6f)) + near * (sway * 0.6f));
                rad.Add(w * (0.3f + 0.85f * Hump(Pow(v, 1.25f), 1)) * Pow(1 - v, 0.32f) * (1 - e) * (1 + 0.05f * (i % 2)) + 0.002f);
            }
            Color fur = C(0xFBF6F2, 0.4f), shade = C(0xDCC3CB, 0.12f), red = C(0xE0182E, 0.3f), deep = C(0x9C0F26, 0.12f), lick = C(0xFF6A3C, 0.9f);
            Tube(pts, rad, 12, 0.85f, false, (u, k) =>
            {
                bool tip = u > 0.52f + 0.1f * (k % 3), lit = k >= 7 && k <= 11;
                var c = tip ? (lit ? red : deep) : lit ? fur : shade;
                return e > 0 ? Mix(c, lick, Clamp01(e * 1.6f)) : c;
            });
        }

        void Flame(Vector3 p, float r, float age, float seed)
        {
            var pts = new List<Vector3>(); var rad = new List<float>();
            var up = Upright(out var side);
            for (int i = 0; i <= 8; i++)
            {
                float v = i / 8f;
                pts.Add(p + up * (r * (2.7f * v - 0.9f)) + side * (Sin(v * 4 - age * 0.45f + seed) * r * 0.42f * v * v));
                rad.Add(r * (v < 0.3f ? Pow(Sin(Pi / 2 * v / 0.3f), 0.6f) : Pow((1 - v) / 0.7f, 0.85f)) * 0.85f + 0.001f);
            }
            Color hot = C(0xFFF3D0, 1), mid = C(0xFF8A4A, 0.95f), edge = C(0xE8203A, 0.8f);
            Tube(pts, rad, 10, 1, false, (u, k) => { int d = Math.Min(Math.Abs(k - 7), 3); return u > 0.62f ? (d < 1 ? mid : edge) : d == 0 ? hot : d == 1 ? mid : edge; });
        }

        // ---- Morana, DEAD AIR: the gas rolls out, and the hive comes apart in it ------------------------------------------------------------------------

        void MakeMorana(bool lite)
        {
            int n = lite ? 10 : 24;
            for (int i = 0; i < n; i++)
            {
                var dir = Dir(Lerp(-34, 34, (i * 7 % n + 0.5f) / n) + R(-5, 5), R(-30, 20));
                float far = Lerp(0.25f, 1.8f, (i + 0.5f) / n), size = Lerp(0.14f, 0.21f, Sin(Pi * (i + 0.5f) / n)) * R(0.85f, 1.15f), delay = far * 5, seed = R(0, 6);
                var lumps = Lumps(4);
                Color c = i % 4 == 0 ? C(0xFFF58A, 0.6f) : i % 4 == 1 ? C(0xD0B51A, 0.35f) : i % 4 == 2 ? C(0xEBD41E, 0.45f) : C(0xF7E53E, 0.5f);
                parts.Add(age =>
                {
                    float g = Pop((age - delay) / 15), e = Smooth(End - 10 + delay, Life - 4, age);
                    if (g <= 0 || e >= 1) return;
                    float r = size * g * (1 - e) * (1 + 0.07f * Sin(age * 0.2f + seed));
                    var p = dir * (far * Math.Min(1.02f, g) + 0.12f * age / Life) + V(Cos(age * 0.07f + seed), Sin(age * 0.07f + seed), 0) * 0.045f + Up * (0.16f * e);
                    Cloud(p, r, lumps, c);
                });
            }
            for (int i = 0; i < (lite ? 4 : 8); i++)      // the comb
            {
                bool full = i % 2 == 0;
                Throw(Dir(R(-46, 46), R(6, 44)), R(0.6f, 1.95f), R(0.085f, 0.125f), R(2, 10), R(58, 74), 0.5f, R(0.05f, 0.11f), true, (p, x, y, r) =>
                {
                    Color wax = C(0xF08C1A, 0.25f), honey = C(0xFFC545, 0.75f);
                    for (int q = 0; q < 3; q++)
                    {
                        float a = q * Tau / 3;
                        var c = p + (x * Cos(a) + y * Sin(a)) * (r * 1.02f);
                        Loop(c, x, y, r, r, r * 0.17f, 0, Tau, 6, 4, (u, k) => wax);
                        if (full && q > 0) Plate(c, Vector3.Cross(x, y), x, r * 0.86f, r * 0.08f, honey);
                    }
                });
            }
            for (int i = 0; i < (lite ? 5 : 10); i++)     // stingers
            {
                var dir = Dir(Lerp(-31, 31, (i * 3 % 10 + 0.5f) / 10), R(-10, 34));
                float far = R(1.3f, 2.2f), delay = 3 + i * 1.8f, r = R(0.17f, 0.23f);
                parts.Add(age =>
                {
                    float g = Pop((age - delay) / 9), e = Smooth(End - 10, End + 12, age - delay);
                    if (g <= 0 || e >= 1) return;
                    var pts = new List<Vector3>(); var rad = new List<float>();
                    float s = r * (1 - e);
                    var p = dir * (far * g);
                    for (int q = 0; q < 14; q++) { float v = (q + 1) / 2 / 7f; pts.Add(p + dir * (s * (2 * v - 1))); rad.Add(s * 0.24f * (v < 0.25f ? 0.55f + 1.8f * v : Pow((1 - v) / 0.75f, 0.9f)) + 0.001f); } // (two to an edge, so the bands are hard)
                    Tube(pts, rad, 8, 1, true, (u, k) => (int)(u * 13 + 0.5f) / 2 % 2 == 0 && u < 0.7f ? C(0xFFC81E, 0.45f) : C(0x2C2A33, 0.05f), true);
                });
            }
        }

        // ---- what they share -----------------------------------------------------------------------------------------------------------------------------

        // Nothing, up to 1 half way, nothing again; p under 1: fuller.
        static float Hump(float x, float p) => Pow(Math.Max(0, Sin(Pi * x)), p);

        // Up as it can be seen in the burst's own picture, and across it.
        Vector3 Upright(out Vector3 side)
        {
            var up = V(Up.x, Up.y, 0);
            up = up.sqrMagnitude < 0.1f ? V(0, 1, 0) : up.normalized;
            side = V(up.y, -up.x, 0);
            return up;
        }

        // Something thrown out of the KO point: `draw` gets where it is, two of its own axes and its size. flat: it turns
        // face on to us; otherwise it tumbles.
        void Throw(Vector3 dir, float dist, float size, float delay, float life, float fall, float spin, bool flat, Action<Vector3, Vector3, Vector3, float> draw)
        {
            var ax = flat ? V(R(-0.25f, 0.25f), R(-0.25f, 0.25f), 1) : V(R(-1, 1), R(-1, 1), R(-1, 1));
            ax = ax.sqrMagnitude < 0.05f ? V(0, 1, 0) : ax.normalized;
            float from = R(0, Tau);
            parts.Add(age =>
            {
                float t = (age - delay) / life;
                if (t <= 0 || t >= 1) return;
                float o = 1 - (1 - t) * (1 - t) * (1 - t), r = size * Smooth(0, 0.1f, t) * (1 - Smooth(0.7f, 1, t));
                if (r < 0.006f) return;
                float a = from + spin * (age - delay);
                draw(dir * (0.06f + dist * o) + down * (fall * t * t), Turn(V(1, 0, 0), ax, a), Turn(V(0, 1, 0), ax, a), r);
            });
        }

        // A puff of smoke or dust: swells where it is, drifts on a little and is gone.
        void Puff(Vector3 at, float size, float delay, float life, Color c)
        {
            var lumps = Lumps(4);
            parts.Add(age =>
            {
                float t = (age - delay) / life;
                if (t <= 0 || t >= 1) return;
                Cloud(at * (1 + 0.6f * t) + Up * (0.08f * t), size * 0.72f * Pop(t * 4) * (1 - Smooth(0.4f, 1, t)), lumps, c);
            });
        }

        Vector3[] Lumps(int n) { var l = new Vector3[n]; for (int i = 0; i < n; i++) l[i] = V(R(-1, 1), R(-1, 1), R(-1, 0.6f)).normalized * R(0.7f, 1.0f); return l; }

        // one ball and the lumps on it
        void Cloud(Vector3 p, float r, Vector3[] lumps, Color c)
        {
            if (r < 0.004f) return;
            Ball(p, V(r, r, r), c, 9, 7);
            for (int i = 0; i < lumps.Length; i++) { float q = r * (0.76f - 0.1f * (i % 3)); Ball(p + lumps[i] * r, V(q, q, q), c, 8, 6); }
        }

        // An outline n points round, `r` out at each angle.
        static Vector2[] Rim(int n, Func<float, float> r)
        {
            var p = new Vector2[n];
            for (int i = 0; i < n; i++) { float a = (i + 0.5f) * Tau / n; p[i] = new Vector2(Cos(a) * r(a), Sin(a) * r(a)); }
            return p;
        }

        // A flat shape cut out of a sheet: `rim` round its middle (in x and y, times r), `thick` either side of p.
        void Cut(Vector3 p, Vector3 x, Vector3 y, Vector2[] rim, float r, float thick, Color face, Color side)
        {
            var z = Vector3.Cross(x, y);
            for (int k = 0; k < rim.Length; k++)
            {
                Vector2 a = rim[k], b = rim[(k + 1) % rim.Length];
                Vector3 pa = x * (a.x * r) + y * (a.y * r), pb = x * (b.x * r) + y * (b.y * r), oa = pa.normalized, ob = pb.normalized;
                for (int f = -1; f <= 1; f += 2)
                {
                    var n = z * f; int v = verts.Count;
                    bool ok = Vector3.Dot(Vector3.Cross(pa, pb), n) >= 0;
                    verts.Add(p + n * thick); verts.Add(p + (ok ? pa : pb) + n * thick); verts.Add(p + (ok ? pb : pa) + n * thick);
                    hull.Add(n); hull.Add(((ok ? oa : ob) + n * 0.4f).normalized); hull.Add(((ok ? ob : oa) + n * 0.4f).normalized);
                    for (int i = 0; i < 3; i++) { normals.Add(n); colors.Add(face); tris.Add(v + i); }
                }
                var o = Vector3.Cross(pb - pa, z); if (Vector3.Dot(o, pa + pb) < 0) o = -o;
                o = o.normalized;
                int q = verts.Count;
                verts.Add(p + pa + z * thick); verts.Add(p + pb + z * thick); verts.Add(p + pb - z * thick); verts.Add(p + pa - z * thick);
                hull.Add(oa); hull.Add(ob); hull.Add(ob); hull.Add(oa);
                for (int i = 0; i < 4; i++) { normals.Add(o); colors.Add(side); }
                Quad(q, o);
            }
        }

        // A ring round c in the plane of x and y, rx by ry and r thick, or the part of it from a0 to a1 (radians). `thick`:
        // how thick along it (0..1 of r). wave / waves / phase: the ring itself rippling. With seg 6 it is a hexagon.
        void Loop(Vector3 c, Vector3 x, Vector3 y, float rx, float ry, float r, float a0, float a1, int seg, int sides, Func<float, int, Color> colour, Func<float, float> thick = null, float wave = 0, float waves = 0, float phase = 0)
        {
            if (r < 0.0015f) return;
            int n1 = sides + 1, m = seg + 1;
            Room(m, sides);
            var z = Vector3.Cross(x, y).normalized;
            for (int i = 0; i < m; i++)
            {
                float u = i / (float)seg, b = Lerp(a0, a1, u), cb = Cos(b), sb = Sin(b), w = 1 + (wave == 0 ? 0 : wave * Sin(b * waves - phase)), t = r * (thick != null ? thick(u) : 1);
                Vector3 p = c + (x * (cb * rx) + y * (sb * ry)) * w, o = (x * (cb * ry) + y * (sb * rx)).normalized;
                for (int k = 0; k < n1; k++) { var d = o * cos[k] + z * sin[k]; dirs[i * n1 + k] = d; ring[i * n1 + k] = p + d * t; }
                for (int k = 0; k < sides; k++) shade[i * sides + k] = colour(u, k);
            }
            for (int i = 0; i < seg; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = i * n1 + k, b = a + n1, v = verts.Count;
                    verts.Add(ring[a]); verts.Add(ring[b]); verts.Add(ring[b + 1]); verts.Add(ring[a + 1]);
                    normals.Add(dirs[a]); normals.Add(dirs[b]); normals.Add(dirs[b + 1]); normals.Add(dirs[a + 1]);
                    hull.Add(dirs[a]); hull.Add(dirs[b]); hull.Add(dirs[b + 1]); hull.Add(dirs[a + 1]);
                    Color c0 = shade[i * sides + k], c1 = shade[(i + 1) * sides + k];
                    colors.Add(c0); colors.Add(c1); colors.Add(c1); colors.Add(c0);
                    Quad(v, dirs[a] + dirs[b + 1]);
                }
        }

        // A ball stretched along its own three axes (their lengths: its size). colour: by the way out of it, in those axes.
        void Egg(Vector3 p, Vector3 x, Vector3 y, Vector3 z, Func<Vector3, Color> colour, int n, int m)
        {
            Vector3 nx = x / Math.Max(1e-8f, x.sqrMagnitude), ny = y / Math.Max(1e-8f, y.sqrMagnitude), nz = z / Math.Max(1e-8f, z.sqrMagnitude);
            int first = verts.Count;
            var globe = Globe(n, m);
            for (int i = 0; i <= m; i++)
                for (int k = 0; k <= n; k++)
                {
                    var d = globe[i * (n + 1) + k];
                    var o = (nx * d.x + ny * d.y + nz * d.z).normalized;
                    verts.Add(p + x * d.x + y * d.y + z * d.z); normals.Add(o); hull.Add(o); colors.Add(colour(d));
                }
            for (int i = 0; i < m; i++)
                for (int k = 0; k < n; k++)
                {
                    int v = first + i * (n + 1) + k;
                    Face(v, v + 1, v + n + 2); Face(v, v + n + 2, v + n + 1);
                }
        }

        // three vertices already there, wound to face the way their normals do
        void Face(int a, int b, int c)
        {
            bool ok = Vector3.Dot(Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]), normals[a] + normals[b] + normals[c]) >= 0;
            tris.Add(a); tris.Add(ok ? b : c); tris.Add(ok ? c : b);
        }

        // Broken rock: a twenty-sided lump, each corner pushed in or out by its own amount.
        float[] RockShape() { var s = new float[12]; for (int i = 0; i < 12; i++) s[i] = R(0.72f, 1.12f); return s; }

        void Rock(Vector3 p, Vector3 x, Vector3 y, float r, float[] shape, Color c)
        {
            var z = Vector3.Cross(x, y);
            Vector3 At(int i) { var q = RockAt[i] * (shape[i] * r); return p + x * q.x + y * q.y + z * q.z; }
            for (int i = 0; i < RockFaces.Length; i += 3)
            {
                Vector3 a = At(RockFaces[i]), b = At(RockFaces[i + 1]), d = At(RockFaces[i + 2]), o = (a + b + d) / 3 - p;
                var n = Vector3.Cross(b - a, d - a); if (Vector3.Dot(n, o) < 0) n = -n;
                n = n.normalized;
                int v = verts.Count;
                bool ok = Vector3.Dot(Vector3.Cross(b - a, d - a), n) >= 0;
                verts.Add(a); verts.Add(ok ? b : d); verts.Add(ok ? d : b);
                hull.Add((a - p).normalized); hull.Add(((ok ? b : d) - p).normalized); hull.Add(((ok ? d : b) - p).normalized);
                var col = i % 9 == 0 ? Mix(c, C(0xFFFFFF, 0.1f), 0.18f) : i % 9 == 3 ? Mix(c, C(0x1A1420), 0.18f) : c;
                for (int k = 0; k < 3; k++) { normals.Add(n); colors.Add(col); tris.Add(v + k); }
            }
        }

        const float Ga = 0.5257f, Gb = 0.8507f;
        static readonly Vector3[] RockAt =
        {
            new Vector3(-Ga, Gb, 0), new Vector3(Ga, Gb, 0), new Vector3(-Ga, -Gb, 0), new Vector3(Ga, -Gb, 0), new Vector3(0, -Ga, Gb), new Vector3(0, Ga, Gb),
            new Vector3(0, -Ga, -Gb), new Vector3(0, Ga, -Gb), new Vector3(Gb, 0, -Ga), new Vector3(Gb, 0, Ga), new Vector3(-Gb, 0, -Ga), new Vector3(-Gb, 0, Ga),
        };
        static readonly int[] RockFaces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };
    }
}
