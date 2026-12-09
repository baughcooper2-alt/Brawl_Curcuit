// =============================================================================
// SimMath.Trig.cs - Sin, Cos, Atan2 and Exp for the simulation, ported from fdlibm 5.3 (Sun Microsystems, freely
// redistributable: "Permission to use, copy, modify, and distribute this software is freely granted, provided that
// this notice is preserved"). Only + - * / and bit moves, so every machine gets the same bits (System.Math's
// versions come from the OS's maths library and can differ in the last bit between macOS and Windows, which
// would pull an online match apart: Sim/Net). Checked against System.Math by OnlineChecks.
// =============================================================================
using System;

namespace BrawlCircuit.Sim
{
    public static partial class SimMath
    {
        static int Hi(double x) => (int)(BitConverter.DoubleToInt64Bits(x) >> 32);
        static uint Lo(double x) => (uint)BitConverter.DoubleToInt64Bits(x);
        static double Words(int hi, uint lo) => BitConverter.Int64BitsToDouble(((long)hi << 32) | lo);

        // --- sin / cos ---------------------------------------------------------------------------------------------
        const double S1 = -1.66666666666666324348e-01, S2 = 8.33333333332248946124e-03, S3 = -1.98412698298579493134e-04,
                     S4 = 2.75573137070700676789e-06, S5 = -2.50507602534068634195e-08, S6 = 1.58969099521155010221e-10;
        const double C1 = 4.16666666666666019037e-02, C2 = -1.38888888888741095749e-03, C3 = 2.48015872894767294178e-05,
                     C4 = -2.75573143513906633035e-07, C5 = 2.08757232129817482790e-09, C6 = -1.13596475577881948265e-11;

        // sin(x + y) for |x| <= pi/4, y the tail of x (iy 0: no tail)
        static double KernelSin(double x, double y, int iy)
        {
            int ix = Hi(x) & 0x7fffffff;
            if (ix < 0x3e400000 && (int)x == 0) return x; // |x| < 2^-27
            double z = x * x, v = z * x;
            double r = S2 + z * (S3 + z * (S4 + z * (S5 + z * S6)));
            if (iy == 0) return x + v * (S1 + z * r);
            return x - ((z * (0.5 * y - v * r) - y) - v * S1);
        }

        // cos(x + y) for |x| <= pi/4
        static double KernelCos(double x, double y)
        {
            int ix = Hi(x) & 0x7fffffff;
            if (ix < 0x3e400000 && (int)x == 0) return 1.0; // |x| < 2^-27
            double z = x * x;
            double r = z * (C1 + z * (C2 + z * (C3 + z * (C4 + z * (C5 + z * C6)))));
            if (ix < 0x3FD33333) return 1.0 - (0.5 * z - (z * r - x * y)); // |x| < 0.3
            double qx = ix > 0x3fe90000 ? 0.28125 : Words(ix - 0x00200000, 0); // x/4, or 0.28125 past 0.78125
            double hz = 0.5 * z - qx, a = 1.0 - qx;
            return a - (hz - (z * r - x * y));
        }

        const double InvPio2 = 6.36619772367581382433e-01, Pio2_1 = 1.57079632673412561417e+00, Pio2_1t = 6.07710050650619224932e-11,
                     Pio2_2 = 6.07710050630396597660e-11, Pio2_2t = 2.02226624879595063154e-21, Pio2_3 = 2.02226624871116645580e-21,
                     Pio2_3t = 8.47842766036889956997e-32;

        // x = n * pi/2 + (y0 + y1), |y0 + y1| <= pi/4; returns n. (fdlibm's medium-size path for every finite x: past
        // 2^19 * pi/2 it loses precision, never determinism; the sim's angles are nowhere near.)
        static int RemPio2(double x, out double y0, out double y1)
        {
            int hx = Hi(x), ix = hx & 0x7fffffff;
            if (ix <= 0x3fe921fb) { y0 = x; y1 = 0; return 0; } // |x| <= pi/4
            if (ix < 0x4002d97c) // |x| < 3pi/4: n = +-1
            {
                if (hx > 0)
                {
                    double z = x - Pio2_1;
                    if (ix != 0x3ff921fb) { y0 = z - Pio2_1t; y1 = (z - y0) - Pio2_1t; }
                    else { z -= Pio2_2; y0 = z - Pio2_2t; y1 = (z - y0) - Pio2_2t; }
                    return 1;
                }
                else
                {
                    double z = x + Pio2_1;
                    if (ix != 0x3ff921fb) { y0 = z + Pio2_1t; y1 = (z - y0) + Pio2_1t; }
                    else { z += Pio2_2; y0 = z + Pio2_2t; y1 = (z - y0) + Pio2_2t; }
                    return -1;
                }
            }
            double t = Math.Abs(x);
            double fn = Math.Floor(t * InvPio2 + 0.5);
            int n = (int)(long)fn;
            double r = t - fn * Pio2_1, w = fn * Pio2_1t; // first round: good to 85 bits
            int j = ix >> 20;
            y0 = r - w;
            int i = j - ((Hi(y0) >> 20) & 0x7ff);
            if (i > 16) // second round: good to 118 bits
            {
                t = r;
                w = fn * Pio2_2;
                r = t - w;
                w = fn * Pio2_2t - ((t - r) - w);
                y0 = r - w;
                i = j - ((Hi(y0) >> 20) & 0x7ff);
                if (i > 49) // third round: 151 bits
                {
                    t = r;
                    w = fn * Pio2_3;
                    r = t - w;
                    w = fn * Pio2_3t - ((t - r) - w);
                    y0 = r - w;
                }
            }
            y1 = (r - y0) - w;
            if (hx < 0) { y0 = -y0; y1 = -y1; return -n; }
            return n;
        }

        public static double Sin(double x)
        {
            int ix = Hi(x) & 0x7fffffff;
            if (ix <= 0x3fe921fb) return KernelSin(x, 0, 0);
            if (ix >= 0x7ff00000) return x - x; // NaN, infinity: NaN
            int n = RemPio2(x, out double y0, out double y1);
            switch (n & 3)
            {
                case 0: return KernelSin(y0, y1, 1);
                case 1: return KernelCos(y0, y1);
                case 2: return -KernelSin(y0, y1, 1);
                default: return -KernelCos(y0, y1);
            }
        }

        public static double Cos(double x)
        {
            int ix = Hi(x) & 0x7fffffff;
            if (ix <= 0x3fe921fb) return KernelCos(x, 0);
            if (ix >= 0x7ff00000) return x - x;
            int n = RemPio2(x, out double y0, out double y1);
            switch (n & 3)
            {
                case 0: return KernelCos(y0, y1);
                case 1: return -KernelSin(y0, y1, 1);
                case 2: return -KernelCos(y0, y1);
                default: return KernelSin(y0, y1, 1);
            }
        }

        // --- atan / atan2 ------------------------------------------------------------------------------------------
        static readonly double[] AtanHi = { 4.63647609000806093515e-01, 7.85398163397448278999e-01, 9.82793723247329054082e-01, 1.57079632679489655800e+00 };
        static readonly double[] AtanLo = { 2.26987774529616870924e-17, 3.06161699786838301793e-17, 1.39033110312309984516e-17, 6.12323399573676603587e-17 };
        static readonly double[] AT =
        {
            3.33333333333329318027e-01, -1.99999999998764832476e-01, 1.42857142725034663711e-01, -1.11111104054623557880e-01,
            9.09088713343650656196e-02, -7.69187620504482999495e-02, 6.66107313738753120669e-02, -5.83357013379057348645e-02,
            4.97687799461593236017e-02, -3.65315727442169155270e-02, 1.62858201153657823623e-02,
        };

        static double Atan(double x)
        {
            int hx = Hi(x), ix = hx & 0x7fffffff, id;
            if (ix >= 0x44100000) // |x| >= 2^66
            {
                if (double.IsNaN(x)) return x + x;
                return hx > 0 ? AtanHi[3] + AtanLo[3] : -AtanHi[3] - AtanLo[3];
            }
            if (ix < 0x3fdc0000) // |x| < 0.4375
            {
                if (ix < 0x3e200000) return x; // |x| < 2^-29
                id = -1;
            }
            else
            {
                x = Math.Abs(x);
                if (ix < 0x3ff30000) // |x| < 1.1875
                {
                    if (ix < 0x3fe60000) { id = 0; x = (2.0 * x - 1.0) / (2.0 + x); } // 7/16 <= |x| < 11/16
                    else { id = 1; x = (x - 1.0) / (x + 1.0); }                       // 11/16 <= |x| < 19/16
                }
                else
                {
                    if (ix < 0x40038000) { id = 2; x = (x - 1.5) / (1.0 + 1.5 * x); } // |x| < 2.4375
                    else { id = 3; x = -1.0 / x; }                                    // 2.4375 <= |x| < 2^66
                }
            }
            double z = x * x, w = z * z;
            double s1 = z * (AT[0] + w * (AT[2] + w * (AT[4] + w * (AT[6] + w * (AT[8] + w * AT[10])))));
            double s2 = w * (AT[1] + w * (AT[3] + w * (AT[5] + w * (AT[7] + w * AT[9]))));
            if (id < 0) return x - x * (s1 + s2);
            z = AtanHi[id] - ((x * (s1 + s2) - AtanLo[id]) - x);
            return hx < 0 ? -z : z;
        }

        const double PiO4 = 7.8539816339744827900E-01, PiO2 = 1.5707963267948965580E+00, Pi = 3.1415926535897931160E+00, PiLo = 1.2246467991473531772E-16;

        public static double Atan2(double y, double x)
        {
            if (double.IsNaN(x) || double.IsNaN(y)) return x + y;
            if (x == 1.0) return Atan(y);
            int hx = Hi(x), ix = hx & 0x7fffffff, hy = Hi(y), iy = hy & 0x7fffffff;
            uint lx = Lo(x), ly = Lo(y);
            int m = ((hy >> 31) & 1) | ((hx >> 30) & 2); // 2 * sign(x) + sign(y)
            if ((iy | (int)ly) == 0) // y = 0
            {
                switch (m)
                {
                    case 0: case 1: return y; // atan(+-0, +anything) = +-0
                    case 2: return Pi;        // atan(+0, -anything) = pi
                    default: return -Pi;      // atan(-0, -anything) = -pi
                }
            }
            if ((ix | (int)lx) == 0) return hy < 0 ? -PiO2 : PiO2; // x = 0
            if (ix == 0x7ff00000) // x = +-inf
            {
                if (iy == 0x7ff00000)
                    switch (m)
                    {
                        case 0: return PiO4;
                        case 1: return -PiO4;
                        case 2: return 3.0 * PiO4;
                        default: return -3.0 * PiO4;
                    }
                switch (m)
                {
                    case 0: return 0.0;
                    case 1: return -0.0;
                    case 2: return Pi;
                    default: return -Pi;
                }
            }
            if (iy == 0x7ff00000) return hy < 0 ? -PiO2 : PiO2; // y = +-inf
            int k = (iy - ix) >> 20;
            double z;
            if (k > 60) z = PiO2 + 0.5 * PiLo;    // |y / x| > 2^60
            else if (hx < 0 && k < -60) z = 0.0;  // |y| / x < -2^60
            else z = Atan(Math.Abs(y / x));
            switch (m)
            {
                case 0: return z;
                case 1: return -z;
                case 2: return Pi - (z - PiLo);
                default: return (z - PiLo) - Pi;
            }
        }

        // --- exp ---------------------------------------------------------------------------------------------------
        const double OThreshold = 7.09782712893383973096e+02, UThreshold = -7.45133219101941108420e+02,
                     Ln2Hi = 6.93147180369123816490e-01, Ln2Lo = 1.90821492927058770002e-10, InvLn2 = 1.44269504088896338700e+00,
                     P1 = 1.66666666666666019037e-01, P2 = -2.77777777770155933842e-03, P3 = 6.61375632143793436117e-05,
                     P4 = -1.65339022054652515390e-06, P5 = 4.13813679705723846039e-08, TwoM1000 = 9.33263618503218878990e-302;

        public static double Exp(double x)
        {
            int hxs = Hi(x);
            int xsb = (hxs >> 31) & 1;
            int hx = hxs & 0x7fffffff;
            if (hx >= 0x40862E42) // |x| >= 709.78...
            {
                if (hx >= 0x7ff00000)
                {
                    if (double.IsNaN(x)) return x + x;
                    return xsb == 0 ? x : 0.0; // exp(+inf) = inf, exp(-inf) = 0
                }
                if (x > OThreshold) return double.PositiveInfinity;
                if (x < UThreshold) return 0.0;
            }
            double hi = 0, lo = 0;
            int k = 0;
            if (hx > 0x3fd62e42) // |x| > 0.5 ln2
            {
                if (hx < 0x3FF0A2B2) // ...and < 1.5 ln2
                {
                    hi = xsb == 0 ? x - Ln2Hi : x + Ln2Hi;
                    lo = xsb == 0 ? Ln2Lo : -Ln2Lo;
                    k = 1 - xsb - xsb;
                }
                else
                {
                    k = (int)(InvLn2 * x + (xsb == 0 ? 0.5 : -0.5));
                    double tk = k;
                    hi = x - tk * Ln2Hi; // exact
                    lo = tk * Ln2Lo;
                }
                x = hi - lo;
            }
            else if (hx < 0x3e300000) return 1.0 + x; // |x| < 2^-28
            double t = x * x;
            double c = x - t * (P1 + t * (P2 + t * (P3 + t * (P4 + t * P5))));
            if (k == 0) return 1.0 - ((x * c) / (c - 2.0) - x);
            double yv = 1.0 - ((lo - (x * c) / (2.0 - c)) - hi);
            if (k >= -1021) return Words(Hi(yv) + (k << 20), Lo(yv)); // y * 2^k
            return Words(Hi(yv) + ((k + 1000) << 20), Lo(yv)) * TwoM1000;
        }
    }
}
