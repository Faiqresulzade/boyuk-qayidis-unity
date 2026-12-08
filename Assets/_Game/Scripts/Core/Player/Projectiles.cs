// T4.6 / B1 — the player's rockets (the old Kd / _E / I7 / EE), engine-free:
//  • RPG-7 ("rocket"): 72 m/s along the aim, gravity 2.5 m/s², 4 s of life; a direct hit on a vehicle 1050, on a soldier 400; the
//    blast R 5.5 (soldiers 260, the player 120);
//  • İqla ("sam"): leaves at 35 m/s, after .25 s speeds up by 300 m/s² to 230; after .18 s it steers (3.2 rad/s) at its target's
//    lead point and climbs away from the ground under it (7 m); 7 s of life; it ignores the world the first .6 s (only the ground);
//    a direct hit 1000 on a helicopter / drone, 300 on anything else; the blast R 3.5 (soldiers 160, the player 90).
// The world (ground, boxes) and the targets (soldiers' spheres, vehicles' boxes) are asked through IRocketWorld; the game applies
// the damage when Exploded fires.
using System;
using System.Collections.Generic;

namespace BQ.Core.Player
{
    public interface IRocketWorld
    {
        double Ground(double x, double z);
        /// <summary>The first solid thing (boxes, rocks, trunks, the ground) along the ray within len: its distance, or −1.</summary>
        double Hit(double x, double y, double z, double dx, double dy, double dz, double len);
        /// <summary>The first target (a soldier, a vehicle) along the ray within len: its distance and an object for the game, or −1.</summary>
        double Target(double x, double y, double z, double dx, double dy, double dz, double len, out object who);
    }

    public sealed class Rocket
    {
        public string Kind;           // "rocket" | "sam"
        public double X, Y, Z, Vx, Vy, Vz, G, Life, Age, Sp;
        /// <summary>İqla's target: its position and velocity now (null: unguided).</summary>
        public Func<double[]> Target;
        public object Tag;            // the game's mesh
    }

    public sealed class Projectiles
    {
        public readonly List<Rocket> Live = new List<Rocket>();
        /// <summary>A rocket went off: the rocket, where (x, y, z), what it hit directly (or null), the direct damage, the blast's R, soldiers' and the player's blast damage.</summary>
        public event Action<Rocket, double[], object, double, double, double, double> Exploded;

        public const double RpgSpeed = 72, RpgGravity = 2.5, RpgLife = 4, SamStart = 35, SamMax = 230, SamLife = 7;

        public Rocket Fire(string kind, double x, double y, double z, double dx, double dy, double dz, Func<double[]> target = null)
        {
            double l = Math.Sqrt(dx * dx + dy * dy + dz * dz); if (l < 1e-9) l = 1; dx /= l; dy /= l; dz /= l;
            var r = kind == "sam"
                ? new Rocket { Kind = "sam", X = x, Y = y, Z = z, Vx = dx * SamStart, Vy = dy * SamStart, Vz = dz * SamStart, G = 0, Life = SamLife, Sp = SamStart, Target = target }
                : new Rocket { Kind = "rocket", X = x, Y = y, Z = z, Vx = dx * RpgSpeed, Vy = dy * RpgSpeed, Vz = dz * RpgSpeed, G = RpgGravity, Life = RpgLife };
            Live.Add(r); return r;
        }

        /// <summary>I7: İqla's speed and steering.</summary>
        static void Guide(Rocket n, double t, IRocketWorld w)
        {
            n.Age += t; if (n.Age > .25) n.Sp = Math.Min(SamMax, n.Sp + 300 * t);
            double e = Math.Sqrt(n.Vx * n.Vx + n.Vy * n.Vy + n.Vz * n.Vz); if (e < 1e-9) e = 1;
            double i = n.Vx / e, s = n.Vy / e, r = n.Vz / e;
            var a = n.Target?.Invoke();
            if (a != null && n.Age > .18)
            {
                double o = Math.Sqrt(Math.Pow(a[0] - n.X, 2) + Math.Pow(a[1] - n.Y, 2) + Math.Pow(a[2] - n.Z, 2)), l = o / SamMax;
                double c = a[0] + (a.Length > 3 ? a[3] : 0) * l - n.X, h = a[1] + (a.Length > 4 ? a[4] : 0) * l - n.Y, d = a[2] + (a.Length > 5 ? a[5] : 0) * l - n.Z, u = Math.Sqrt(c * c + h * h + d * d); if (u < 1e-9) u = 1;
                c /= u; h /= u; d /= u;
                double f = Math.Acos(Math.Max(-1, Math.Min(1, i * c + s * h + r * d))), p = f > 1e-4 ? Math.Min(1, 3.2 * t / f) : 1;
                i += (c - i) * p; s += (h - s) * p; r += (d - r) * p;
                double m = Math.Sqrt(i * i + s * s + r * r); if (m < 1e-9) m = 1; i /= m; s /= m; r /= m;
                double gx = n.X + i * n.Sp * .35, gz = n.Z + r * n.Sp * .35, b = Math.Max(w.Ground(gx, gz), w.Ground(n.X, n.Z));
                if (n.Y + s * n.Sp * .35 < b + 7) { s = Math.Min(.6, s + 2.5 * t); double v = Math.Sqrt(i * i + s * s + r * r); i /= v; s /= v; r /= v; }
            }
            n.Vx = i * n.Sp; n.Vy = s * n.Sp; n.Vz = r * n.Sp;
        }

        /// <summary>EE: every rocket one step; a hit (or the end of its life) explodes it.</summary>
        public void Update(double t, IRocketWorld w)
        {
            for (int k = Live.Count - 1; k >= 0; k--)
            {
                var i = Live[k];
                i.Life -= t; if (i.Kind == "sam") Guide(i, t, w); else i.Age += t;
                i.Vy -= i.G * t;
                double s = Math.Sqrt(i.Vx * i.Vx + i.Vy * i.Vy + i.Vz * i.Vz); if (s < 1e-9) s = 1e-9;
                double r = s * t, a = i.Vx / s, o = i.Vy / s, l = i.Vz / s;
                double c = -1; object who = null;
                if (i.Kind == "sam" && i.Age < .6)
                {   // the first .6 s: only the ground (it leaves over the cover the player stands behind)
                    double gy = w.Ground(i.X + a * r, i.Z + l * r); if (i.Y + o * r <= gy) c = r * .5;
                }
                else c = w.Hit(i.X, i.Y, i.Z, a, o, l, r);
                double tt = w.Target(i.X, i.Y, i.Z, a, o, l, c >= 0 ? c : r, out var tw);
                if (tt >= 0) { c = tt; who = tw; }
                if (c >= 0 || i.Life <= 0)
                {
                    double p = c >= 0 ? c : 0, mx = i.X + a * p, my = i.Y + o * p, mz = i.Z + l * p;
                    Live.RemoveAt(k);
                    bool sam = i.Kind == "sam";
                    double direct = who == null ? 0 : sam ? 0 : 1050;   // (İqla's direct damage depends on what it hit: the game decides, 1000 helicopters / 300)
                    if (sam) Exploded?.Invoke(i, new[] { mx - a * .3, my - o * .3, mz - l * .3 }, who, who == null ? 0 : 300, 3.5, 160, 90);
                    else Exploded?.Invoke(i, new[] { mx - a * .3, my - o * .3, mz - l * .3 }, who, direct, 5.5, 260, 120);
                    continue;
                }
                i.X += i.Vx * t; i.Y += i.Vy * t; i.Z += i.Vz * t;
            }
        }
    }
}
