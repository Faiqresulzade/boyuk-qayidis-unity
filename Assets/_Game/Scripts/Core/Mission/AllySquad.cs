// T6.2 — the overwatch stage's friendly squad (the old j2), engine-free: up to four fighters walking a path (the old g3 polyline,
// formation offsets SH), speeding up at 2 m/s² and stopping at 4 m/s², holding (lying down) while a threat is near, one shared
// pool of hit points the enemies' shots chip at (the old tS: a hit chance of .2 / .16 machine gun / .5 sniper, damage the
// difficulty's dmg × .09 / × .35 sniper). Done at the path's end.
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace BQ.Core.Mission
{
    public sealed class AllySquad
    {
        public sealed class Member { public double X, Z, Yaw; }
        static readonly double[][] Slots = { new[] { 0.0, 0 }, new[] { -2.6, 3.2 }, new[] { 2.8, 4.4 }, new[] { -1.2, 7.6 } };

        readonly List<double[]> pts = new List<double[]>(); readonly List<double> cum = new List<double>();
        public readonly List<Member> M = new List<Member>();
        public double VMax, S, Speed, Hp, MaxHp; public bool Hold;
        /// <summary>The enemy the squad faces (x, z) or null.</summary>
        public double[] Threat;
        public double Length => cum[cum.Count - 1];

        public AllySquad(JObject cfg)
        {
            foreach (var p in (JArray)cfg["path"]) pts.Add(new[] { (double)p[0], (double)p[1] });
            cum.Add(0); for (int i = 1; i < pts.Count; i++) cum.Add(cum[i - 1] + Dist(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]));
            VMax = (double?)cfg["speed"] ?? 2.3; Hp = MaxHp = (double?)cfg["hp"] ?? 100;
            int n = Math.Min(4, (int?)cfg["n"] ?? 3); for (int i = 0; i < n; i++) M.Add(new Member());
            Update(0);
        }

        static double Dist(double a, double b) => Math.Sqrt(a * a + b * b);
        public bool Alive => Hp > 0;
        public bool Done => S >= Length - .5;
        public double Progress => Math.Min(1, S / Math.Max(1, Length));
        public Member Anchor => M[0];

        /// <summary>The point on the path s metres along it, and its heading (the old atan2(−dx, −dz)).</summary>
        public void At(double s, out double x, out double z, out double yaw)
        {
            int r = 1; if (s > 0) while (r < pts.Count - 1 && cum[r] < s) r++;
            var a = pts[r - 1]; var o = pts[r]; double l = cum[r] - cum[r - 1]; if (l == 0) l = 1; double c = s <= 0 ? 0 : (s - cum[r - 1]) / l;
            x = a[0] + (o[0] - a[0]) * c; z = a[1] + (o[1] - a[1]) * c; yaw = Math.Atan2(-(o[0] - a[0]), -(o[1] - a[1]));
        }

        public void Update(double t)
        {
            double goal = Hold || Hp <= 0 || Done ? 0 : VMax;
            Speed += Math.Max(-4 * t, Math.Min(2 * t, goal - Speed)); S = Math.Min(Length, S + Speed * t);
            At(S, out double px, out double pz, out double yaw); double c = Math.Cos(yaw), s = Math.Sin(yaw);
            for (int i = 0; i < M.Count; i++)
            {
                var m = M[i]; double h = Slots[i][0], d = Slots[i][1];
                m.X = px + h * c + d * s; m.Z = pz - h * s + d * c;
                m.Yaw = Threat != null ? Math.Atan2(-(Threat[0] - m.X), -(Threat[1] - m.Z)) : yaw;
            }
        }

        /// <summary>The squad's nearest member to (x, z) and the distance.</summary>
        public double DistTo(double x, double z) { double b = 1e9; foreach (var m in M) b = Math.Min(b, Dist(m.X - x, m.Z - z)); return b; }

        /// <summary>One enemy shot at the squad (the old onShot / tS).</summary>
        public void OnShot(bool sniper, string role, double dmgStat, double rand01)
        {
            double chance = sniper ? .5 : role == "mg" ? .16 : .2;
            if (rand01 > chance || Hp <= 0) return;
            Hp = Math.Max(0, Hp - dmgStat * (sniper ? .35 : .09));
        }
    }
}
