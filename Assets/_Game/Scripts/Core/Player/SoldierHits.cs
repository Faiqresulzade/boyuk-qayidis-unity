// T4.4 — where a bullet hits a soldier and what it does, as the old game: five spheres along the body (old hitSpheres
// without the animated skeleton: head .17, chest .28, belly .27, thighs .26, shins .22 at the standing / crouched
// heights, the head .05 m forward), the ray–sphere test (GM), and the damage (vE): the gun's damage × 3.2 head,
// × .75 legs, × .85 beyond 60 m; health 100 (machine-gunner 130), × 1.3 on hard.
using System;

namespace BQ.Core.Player
{
    public static class SoldierHits
    {
        public static readonly double[] R = { .17, .28, .27, .26, .22 };
        public static readonly string[] Part = { "head", "body", "body", "legs", "legs" };
        static readonly double[] Stand = { 1.66, 1.34, 1.05, .62, .25 }, Crouch = { 1.16, .9, .68, .35, .15 };

        public static double Health(bool mg, bool hard) => (mg ? 130 : 100) * (hard ? 1.3 : 1);

        /// <summary>Sphere centre i for a soldier at (x, y, z) facing yaw (old radians), crouch 0..1.</summary>
        public static void Sphere(int i, double x, double y, double z, double yaw, double crouch, out double cx, out double cy, out double cz)
        {
            cx = x; cz = z; cy = y + Stand[i] + (Crouch[i] - Stand[i]) * crouch;
            if (i == 0) { cx += -Math.Sin(yaw) * .05; cz += -Math.Cos(yaw) * .05; }
        }

        /// <summary>The old GM: distance along the (unit) ray to the sphere, or −1.</summary>
        public static double Ray(double ox, double oy, double oz, double dx, double dy, double dz, double cx, double cy, double cz, double r)
        {
            double h = cx - ox, d = cy - oy, u = cz - oz, f = h * dx + d * dy + u * dz;
            if (f < 0) return -1;
            double p = h * h + d * d + u * u - f * f;
            return p > r * r ? -1 : f - Math.Sqrt(r * r - p);
        }

        /// <summary>The nearest sphere a ray hits on this soldier within maxT: its distance and part index, or −1.</summary>
        public static int Hit(double ox, double oy, double oz, double dx, double dy, double dz, double maxT,
                              double x, double y, double z, double yaw, double crouch, out double t)
        {
            t = maxT; int best = -1;
            for (int i = 0; i < 5; i++)
            {
                Sphere(i, x, y, z, yaw, crouch, out var cx, out var cy, out var cz);
                double s = Ray(ox, oy, oz, dx, dy, dz, cx, cy, cz, R[i]);
                if (s >= 0 && s < t) { t = s; best = i; }
            }
            return best;
        }

        /// <summary>The old bullet damage to a soldier: gun damage by part and distance.</summary>
        public static double Damage(double gunDmg, int part, double dist)
        {
            double a = gunDmg * (Part[part] == "head" ? 3.2 : Part[part] == "legs" ? .75 : 1);
            return dist > 60 ? a * .85 : a;
        }
    }
}
