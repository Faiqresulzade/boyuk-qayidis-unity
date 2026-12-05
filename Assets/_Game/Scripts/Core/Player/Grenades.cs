// T4.6 — hand grenades as the old game: the throw (G frag / T smoke: 0.6 s, the grenade leaves 0.3 s in, from the eye
// + .5 m along the view, 17 m/s along the view (12 prone) + 4 up + the player's speed; frag fuse 2.8 s, smoke 2.2 s),
// the flight (zE: three substeps, gravity 18, boxes bounce it — top: vy × .3 and slide × .6, sides: × −.45 —, the ground
// at height + .09: vy × .3, slide × .55, rest under .6 m/s) and the blast (Dr: radius 7.5; the player takes
// 150 · (1 − d/R)^1.3 from his own, 110 from the enemy's; soldiers 220 · (1 − d/R)^1.1; a wall between: × .25;
// soldiers within 2.2 R are pinned down). Engine-free, parity-tested against the old zE on Shusha.
using System;
using System.Collections.Generic;

namespace BQ.Core.Player
{
    public sealed class Grenade
    {
        public double X, Y, Z, Vx, Vy, Vz, Fuse; public bool Rest, Smoke, ByPlayer; public int Bounces; public object Owner;
    }

    public sealed class Grenades
    {
        public readonly List<Grenade> Live = new List<Grenade>();
        public int Frags = 3, Smokes = 2;
        public double ThrowT; public bool ThrowingSmoke;
        /// <summary>A grenade went off (frag) or started smoking (smoke).</summary>
        public event Action<Grenade> Exploded;
        /// <summary>A bounce worth a sound (the first six).</summary>
        public event Action<Grenade> Bounced;
        readonly List<int> q = new List<int>();

        /// <summary>The old throwGrenadeStart: one of the grenades (if any), 0.6 s of throwing.</summary>
        public bool StartThrow(bool smoke)
        {
            if (ThrowT > 0) return false;
            if (smoke) { if (Smokes <= 0) return false; Smokes--; } else { if (Frags <= 0) return false; Frags--; }
            ThrowingSmoke = smoke; ThrowT = .6;
            return true;
        }

        /// <summary>The throw's clock (the player's updateWeapons): the grenade leaves when 0.3 s are left.</summary>
        public Grenade UpdateThrow(double t, PlayerMotor m)
        {
            if (ThrowT <= 0) return null;
            double r = ThrowT; ThrowT -= t;
            if (r > .3 && ThrowT <= .3)
            {
                double cp = Math.Cos(m.Pitch), ex = -Math.Sin(m.Yaw) * cp, ey = Math.Sin(m.Pitch), ez = -Math.Cos(m.Yaw) * cp, k = m.ProneT > .5 ? 12 : 17;
                return Spawn(m.HeadX + ex * .5, m.HeadY + ey * .5 - .1, m.HeadZ + ez * .5, ex * k + m.Vx, ey * k + 4 + m.Vy, ez * k + m.Vz, ThrowingSmoke ? 2.2 : 2.8, ThrowingSmoke, true);
            }
            return null;
        }

        public Grenade Spawn(double x, double y, double z, double vx, double vy, double vz, double fuse, bool smoke, bool byPlayer)
        {
            var g = new Grenade { X = x, Y = y, Z = z, Vx = vx, Vy = vy, Vz = vz, Fuse = fuse, Smoke = smoke, ByPlayer = byPlayer };
            Live.Add(g); return g;
        }

        /// <summary>The old zE: every grenade's flight for one frame; the ones whose fuse ran out go off (and leave the list).</summary>
        public void Update(double n, BoxWorld w)
        {
            for (int t = Live.Count - 1; t >= 0; t--)
            {
                var e = Live[t];
                e.Fuse -= n;
                if (!e.Rest)
                    for (int s = 0; s < 3; s++)
                    {
                        double r = n / 3;
                        e.Vy -= 18 * r;
                        double a = e.X + e.Vx * r, o = e.Y + e.Vy * r, l = e.Z + e.Vz * r;
                        w.Query(a - .2, l - .2, a + .2, l + .2, q);
                        foreach (int id in q)
                        {
                            var u = w.Boxes[id];
                            if (u.Solid && a > u.MinX - .09 && a < u.MaxX + .09 && l > u.MinZ - .09 && l < u.MaxZ + .09 && o > u.MinY && o < u.MaxY + .09)
                            {
                                bool F(double p, double mn, double mx) => p > mn - .09 && p < mx + .09;
                                if (F(e.X, u.MinX, u.MaxX))
                                {
                                    if (F(e.Z, u.MinZ, u.MaxZ)) { o = u.MaxY + .09; e.Vy = Math.Abs(e.Vy) * .3; e.Vx *= .6; e.Vz *= .6; }
                                    else { e.Vz *= -.45; l = e.Z; }
                                }
                                else { e.Vx *= -.45; a = e.X; }
                                if (e.Bounces++ < 6) Bounced?.Invoke(e);
                            }
                        }
                        double h = w.Ground(a, l) + .09;
                        if (o < h)
                        {
                            o = h;
                            if (Math.Abs(e.Vy) > 1.5 && e.Bounces++ < 6) Bounced?.Invoke(e);
                            e.Vy = Math.Abs(e.Vy) * .3; e.Vx *= .55; e.Vz *= .55;
                            if (Math.Sqrt(e.Vx * e.Vx + e.Vy * e.Vy + e.Vz * e.Vz) < .6) e.Rest = true;
                        }
                        e.X = a; e.Y = o; e.Z = l;
                    }
                if (e.Fuse <= 0) { Live.RemoveAt(t); Exploded?.Invoke(e); }
            }
        }

        public const double Radius = 7.5;

        /// <summary>The old Dr() damage at distance d (to the body centre, y + 1) from a blast: the player (own / enemy
        /// grenade) or a soldier; covered = a box or the ground between (the old ms test) → × .25. 0 outside the radius.</summary>
        public static double Damage(double d, bool toPlayer, bool byPlayer, bool covered, double radius = Radius)
        {
            if (d >= radius) return 0;
            double k = covered ? .25 : 1;
            return toPlayer ? (byPlayer ? 150 : 110) * Math.Pow(1 - d / radius, 1.3) * k : 220 * Math.Pow(1 - d / radius, 1.1) * k;
        }
    }
}
