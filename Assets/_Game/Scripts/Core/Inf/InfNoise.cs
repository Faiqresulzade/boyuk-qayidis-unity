// Seeded RNG and value noise of the old game, bit-for-bit (JS int32 maths via unchecked int):
//   __iRng (mulberry32 variant), bg (hash → [0,1]), zn (smooth value noise), ki (fBm, ×2.03 per octave),
//   Yt (clamped smoothstep), fi (radial bump), Nn (radial flatten toward a height), G (2D length).
using System;
using System.Collections.Generic;

namespace BQ.Core.Inf
{
    public sealed class Rng
    {
        int _a;
        public Rng(long seed) { uint s = (uint)seed; _a = s == 0 ? 1 : (int)s; }

        public double Next()
        {
            unchecked
            {
                _a = _a + 0x6D2B79F5;
                int a = _a;
                int t = (a ^ (int)((uint)a >> 15)) * (1 | a);
                t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t;
                return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
            }
        }

        public T Pick<T>(IList<T> a) => a[(int)Math.Floor(Next() * a.Count) % a.Count];
        public double J(double a, double b) => a + (b - a) * Next();

        /// <summary>The game's in-place Fisher–Yates (i from the end, j = floor(R·(i+1))).</summary>
        public void Shuffle<T>(IList<T> o)
        {
            for (int i = o.Count - 1; i > 0; i--)
            {
                int j = (int)Math.Floor(Next() * (i + 1));
                (o[i], o[j]) = (o[j], o[i]);
            }
        }
    }

    public static class Noise
    {
        public static double G(double x, double z) => Math.Sqrt(x * x + z * z);
        static double Clamp01(double n) => n < 0 ? 0 : n > 1 ? 1 : n;
        public static double Yt(double n) { n = Clamp01(n); return n * n * (3 - 2 * n); }
        public static double Sm(double t) => t <= 0 ? 0 : t >= 1 ? 1 : t * t * (3 - 2 * t);

        static int ToInt32(double d) => (int)(long)d;   // floor()ed values in range; JS n|0

        public static double Bg(double n, double t)
        {
            unchecked
            {
                int e = ToInt32(n) * 374761393 + ToInt32(t) * 668265263;
                e = (e ^ (int)((uint)e >> 13)) * 1274126177;
                e ^= (int)((uint)e >> 16);
                return (uint)e / 4294967295.0;
            }
        }

        public static double Zn(double n, double t)
        {
            double e = Math.Floor(n), i = Math.Floor(t), s = n - e, r = t - i, a = s * s * (3 - 2 * s), o = r * r * (3 - 2 * r);
            double l = Bg(e, i), c = Bg(e + 1, i), h = Bg(e, i + 1), d = Bg(e + 1, i + 1);
            return l + (c - l) * a + (h - l) * o + (l - c - h + d) * a * o;
        }

        public static double Ki(double n, double t, int e = 3)
        {
            double i = 0, s = .5, r = 1, a = 0;
            for (int o = 0; o < e; o++) { i += Zn(n * r, t * r) * s; a += s; s *= .5; r *= 2.03; }
            return i / a;
        }

        public static double Fi(double n, double t, double e, double i, double s, double r)
        {
            double a = G(n - e, t - i) / s;
            return a >= 1 ? 0 : r * (1 - Yt(a));
        }

        public static double Nn(double n, double t, double e, double i, double s, double r, double a, double o = 1)
        {
            double l = G(t - i, e - s) / r, c = l >= 1 ? 0 : (1 - Yt(l)) * o;
            return n + (a - n) * c;
        }

        /// <summary>Distance from (x,z) to a polyline (__iSeg).</summary>
        public static double Seg(double x, double z, IList<double[]> P)
        {
            double d = 1e9;
            for (int i = 0; i + 1 < P.Count; i++)
            {
                double a = P[i][0], b = P[i][1], c = P[i + 1][0], e = P[i + 1][1], dx = c - a, dz = e - b, L2 = dx * dx + dz * dz;
                if (L2 == 0) L2 = 1;
                double t = ((x - a) * dx + (z - b) * dz) / L2;
                t = t < 0 ? 0 : t > 1 ? 1 : t;
                double px = a + dx * t - x, pz = b + dz * t - z;
                d = Math.Min(d, px * px + pz * pz);
            }
            return Math.Sqrt(d);
        }

        /// <summary>Yaw from (x,z) toward (tx,tz), the game's N().</summary>
        public static double Yaw(double x, double z, double tx, double tz) => Math.Atan2(-(tx - x), -(tz - z));
    }
}
