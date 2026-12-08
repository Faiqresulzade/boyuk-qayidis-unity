// T4.6 / B1 — the rockets (the old Kd / _E / I7 / EE) over a flat field: the RPG's flight (72 m/s, drop under gravity 2.5), a wall
// and a target in the way, the life running out; İqla's speed-up to 230 and its steering onto a moving target.
using System;
using System.Collections.Generic;
using BQ.Core.Player;
using NUnit.Framework;

namespace BQ.Tests
{
    public class ProjectileTests
    {
        sealed class Field : IRocketWorld
        {
            public double WallX = 1e9;                 // a wall across the field at x = WallX
            public double[] Aim; public double TargetR = 1;   // a sphere (x, y, z)
            public double Ground(double x, double z) => 0;
            public double Hit(double x, double y, double z, double dx, double dy, double dz, double len)
            {
                double best = -1;
                if (dy < 0) { double t = -y / dy; if (t <= len) best = t; }
                if (dx > 0 && x < WallX) { double t = (WallX - x) / dx; if (t <= len && (best < 0 || t < best)) best = t; }
                return best;
            }
            public double Target(double x, double y, double z, double dx, double dy, double dz, double len, out object who)
            {
                who = null; if (Aim == null) return -1;
                double ox = x - Aim[0], oy = y - Aim[1], oz = z - Aim[2], b = ox * dx + oy * dy + oz * dz, c = ox * ox + oy * oy + oz * oz - TargetR * TargetR, h = b * b - c;
                if (h < 0) return -1; double t = -b - Math.Sqrt(h); if (t < 0 || t > len) return -1;
                who = "target"; return t;
            }
        }

        static List<(double[] at, object who, double direct, double r)> Run(Projectiles p, Field w, double secs)
        {
            var got = new List<(double[], object, double, double)>();
            p.Exploded += (rk, at, who, direct, r, d, pd) => got.Add((at, who, direct, r));
            for (double t = 0; t < secs && p.Live.Count > 0; t += 1 / 60.0) p.Update(1 / 60.0, w);
            return got;
        }

        [Test]
        public void Rpg_FliesDrops_HitsTheWall_OrTheTarget_OrRunsOut()
        {
            var p = new Projectiles(); var w = new Field { WallX = 100 };
            var r = p.Fire("rocket", 0, 3, 0, 1, 0, 0);   // (from 1.6 m it drops into the ground at 81 m)
            Assert.AreEqual(72, r.Vx, 1e-9);
            var got = Run(p, w, 5);
            Assert.AreEqual(1, got.Count); Assert.AreEqual(100 - .3, got[0].at[0], .5, "the wall at 100 m");
            Assert.AreEqual(3 - .5 * 2.5 * Math.Pow(100 / 72.0, 2), got[0].at[1], .12, "the drop over 100 m");
            Assert.AreEqual(5.5, got[0].r); Assert.IsNull(got[0].who);
            // a target 40 m out: hit directly (1050 for a vehicle)
            var p2 = new Projectiles(); var w2 = new Field { Aim = new[] { 40, 1.55, 0.0 } };
            p2.Fire("rocket", 0, 1.6, 0, 1, 0, 0); var g2 = Run(p2, w2, 5);
            Assert.AreEqual("target", g2[0].who); Assert.AreEqual(1050, g2[0].direct);
            // nothing in the way, aimed up: 4 s of life, then it goes off in the air
            var p3 = new Projectiles(); var r3 = p3.Fire("rocket", 0, 1.6, 0, 1, .5, 0); var g3 = Run(p3, new Field(), 6);
            Assert.AreEqual(1, g3.Count); Assert.Greater(g3[0].at[1], 20);
        }

        [Test]
        public void Iqla_SpeedsUp_AndSteersOntoAMovingTarget()
        {
            var p = new Projectiles(); var w = new Field();
            double tx = 300, ty = 60, tz = 120, vx = -40, vz = 0, time = 0;
            w.Aim = new[] { tx, ty, tz }; w.TargetR = 3;
            var r = p.Fire("sam", 0, 1.6, 0, 1, .3, 0, () => new[] { tx + vx * time, ty, tz + vz * time, vx, 0, vz });
            var got = new List<object>(); double maxSp = 0;
            p.Exploded += (rk, at, who, direct, rr, d, pd) => got.Add(who);
            for (int k = 0; k < 600 && p.Live.Count > 0; k++)
            {
                time += 1 / 60.0; w.Aim = new[] { tx + vx * time, ty, tz + vz * time };
                p.Update(1 / 60.0, w); maxSp = Math.Max(maxSp, r.Sp);
            }
            Assert.AreEqual(230, maxSp, 1e-6, "top speed 230");
            Assert.AreEqual(1, got.Count); Assert.AreEqual("target", got[0], "İqla hədəfə çatmadı");
        }
    }
}
