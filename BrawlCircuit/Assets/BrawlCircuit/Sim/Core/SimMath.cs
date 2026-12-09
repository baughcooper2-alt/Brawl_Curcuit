// =============================================================================
// SimMath.cs - every numeric helper the simulation uses (port of
// src/core/mathutil.js). Functions that JavaScript defines differently from
// .NET (Math.round, Math.hypot) are reimplemented to match V8 bit-for-bit, so
// the C# sim reproduces the JS prototype exactly (see the parity tests).
// Sin, Cos, Atan2 and Exp are fdlibm's, written out in plain arithmetic (SimMath.Trig.cs): System.Math hands them
// to the machine's own maths library, which can round the last bit differently on a Mac and a Windows PC, and an
// online match (Sim/Net) needs both machines to get the very same numbers. The sim never calls System.Math for them.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public static partial class SimMath
    {
        public const double Deg2Rad = Math.PI / 180.0;

        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;

        public static int Sign(double v) => v > 0 ? 1 : v < 0 ? -1 : 0;

        public static double Approach(double v, double target, double step)
        {
            if (v < target) return Math.Min(v + step, target);
            if (v > target) return Math.Max(v - step, target);
            return v;
        }

        public static double CosDeg(double a) => Cos(a * Deg2Rad);
        public static double SinDeg(double a) => Sin(a * Deg2Rad);

        // JavaScript Math.round: round half toward +infinity.
        public static double JsRound(double x)
        {
            double r = Math.Floor(x);
            return (x - r >= 0.5) ? r + 1 : r;
        }

        // V8's Math.hypot (Kahan-compensated, scaled by the max).
        // 0 to 1 eased in and out (u clamped to 0..1): 3u² - 2u³
        public static double SmoothStep(double u)
        {
            u = u < 0 ? 0 : u > 1 ? 1 : u;
            return u * u * (3 - 2 * u);
        }

        public static double Hypot(double a, double b)
        {
            a = Math.Abs(a);
            b = Math.Abs(b);
            if (double.IsInfinity(a) || double.IsInfinity(b)) return double.PositiveInfinity;
            if (double.IsNaN(a) || double.IsNaN(b)) return double.NaN;
            double max = Math.Max(a, b);
            if (max == 0) return 0;
            double sum = 0, compensation = 0;
            double n = a / max;
            double summand = n * n - compensation;
            double preliminary = sum + summand;
            compensation = (preliminary - sum) - summand;
            sum = preliminary;
            n = b / max;
            summand = n * n - compensation;
            preliminary = sum + summand;
            sum = preliminary;
            return Math.Sqrt(sum) * max;
        }

        public static double Lerp(double a, double b, double t) => a + (b - a) * t;

        public static double DistSqPointSeg(double px, double py, double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay;
            double len = dx * dx + dy * dy;
            double t = len > 0 ? ((px - ax) * dx + (py - ay) * dy) / len : 0;
            t = Clamp(t, 0, 1);
            double cx = ax + dx * t - px;
            double cy = ay + dy * t - py;
            return cx * cx + cy * cy;
        }

        static bool SegsIntersect(double ax, double ay, double bx, double by, double cx, double cy, double dx, double dy)
        {
            double d1 = (dx - cx) * (ay - cy) - (dy - cy) * (ax - cx);
            double d2 = (dx - cx) * (by - cy) - (dy - cy) * (bx - cx);
            double d3 = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
            double d4 = (bx - ax) * (dy - ay) - (by - ay) * (dx - ax);
            return ((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) && ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0));
        }

        public static double DistSqSegSeg(double ax, double ay, double bx, double by, double cx, double cy, double dx, double dy)
        {
            if (SegsIntersect(ax, ay, bx, by, cx, cy, dx, dy)) return 0;
            return Math.Min(
                Math.Min(DistSqPointSeg(ax, ay, cx, cy, dx, dy), DistSqPointSeg(bx, by, cx, cy, dx, dy)),
                Math.Min(DistSqPointSeg(cx, cy, ax, ay, bx, by), DistSqPointSeg(dx, dy, ax, ay, bx, by)));
        }
    }
}
