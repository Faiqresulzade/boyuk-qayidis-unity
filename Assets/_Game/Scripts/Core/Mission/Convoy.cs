// T6.2 / E2 — the escort stage's convoy (the old vp), engine-free: its vehicles (types, default a BTR and a truck) along the path
// (the old g3 polyline), gap metres apart, at most `speed` m/s (5.5), speeding up at 1.4 m/s² and braking at 3.2; stopping while an
// ambush is near or the player has fallen behind; one pool of hit points the enemies' rounds chip at (the old tS, as the overwatch
// squad). A turret vehicle (BTR, tank) turns its turret on the threat while the convoy stands and fires bursts of five (.13 s
// apart, 1.8–3.2 s between) once it is on it; each round has a 3 % chance to hit for 60. A following escort stage extends the
// path (the old extend: the progress counts from there).
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace BQ.Core.Mission
{
    public sealed class Convoy
    {
        public sealed class Vehicle
        {
            public string Type; public double X, Z, Yaw, TurretYaw, FireT = -1; public int Burst;
            public bool Turret => Type == "btr" || Type == "tank";
        }

        readonly List<double[]> pts = new List<double[]>(); readonly List<double> cum = new List<double>();
        public readonly List<Vehicle> V = new List<Vehicle>();
        public JObject Cfg { get; private set; }
        public double VMax, S, Speed, Hp, MaxHp, Gap; double s0;
        public bool Hold;
        /// <summary>The ambusher the convoy faces (x, z) or null.</summary>
        public double[] Threat;
        /// <summary>A turret round: the vehicle, whether it hit the threat (3 %).</summary>
        public event Action<Vehicle, bool> TurretFired;

        public Convoy(JObject cfg, JArray typesFallback = null)
        {
            Cfg = cfg; SetPath((JArray)cfg["path"]);
            Gap = (double?)cfg["gap"] ?? 13; VMax = (double?)cfg["speed"] ?? 5.5; Hp = MaxHp = (double?)cfg["hp"] ?? 100;
            var types = cfg["types"] as JArray ?? typesFallback;   // (an export "$ref" to an earlier stage's list)
            if (types == null || types.Count == 0) types = new JArray("btr", "truck");
            foreach (var t in types) V.Add(new Vehicle { Type = (string)t });
            Update(0);
        }

        void SetPath(JArray path)
        {
            pts.Clear(); cum.Clear();
            foreach (var p in path) pts.Add(new[] { (double)p[0], (double)p[1] });
            cum.Add(0); for (int i = 1; i < pts.Count; i++) cum.Add(cum[i - 1] + Dist(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]));
        }

        /// <summary>extend: the next escort stage's path joined on (its first point dropped when it is the last one), its speed if it has one.</summary>
        public void Extend(JObject cfg)
        {
            var full = new JArray(); foreach (var p in pts) full.Add(new JArray(p[0], p[1]));
            var add = (JArray)cfg["path"]; int k = 0;
            if (add.Count > 0 && Dist((double)add[0][0] - pts[pts.Count - 1][0], (double)add[0][1] - pts[pts.Count - 1][1]) < 1) k = 1;
            for (int i = k; i < add.Count; i++) full.Add(add[i]);
            SetPath(full); Cfg = cfg; s0 = S;
            if (cfg["speed"] != null) VMax = (double)cfg["speed"];
        }

        static double Dist(double a, double b) => Math.Sqrt(a * a + b * b);
        static double Wrap(double v) { while (v > Math.PI) v -= 2 * Math.PI; while (v <= -Math.PI) v += 2 * Math.PI; return v; }
        public double Length => cum[cum.Count - 1];
        public bool Alive => Hp > 0;
        public bool Done => S >= Length - .5;
        public double Progress => Math.Min(1, (S - s0) / Math.Max(1, Length - s0));
        public Vehicle Anchor => V[0];

        void At(double s, out double x, out double z, out double yaw)
        {
            int r = 1; if (s > 0) while (r < pts.Count - 1 && cum[r] < s) r++;
            var a = pts[r - 1]; var o = pts[r]; double l = cum[r] - cum[r - 1]; if (l == 0) l = 1; double c = s <= 0 ? 0 : Math.Min(1, (s - cum[r - 1]) / l);
            x = a[0] + (o[0] - a[0]) * c; z = a[1] + (o[1] - a[1]) * c; yaw = Math.Atan2(-(o[0] - a[0]), -(o[1] - a[1]));
        }

        public void Update(double t, Func<double> rand = null)
        {
            double goal = Hold || Hp <= 0 || Done ? 0 : VMax;
            Speed += Math.Max(-3.2 * t, Math.Min(1.4 * t, goal - Speed)); S = Math.Min(Length, S + Speed * t);
            for (int i = 0; i < V.Count; i++)
            {
                var v = V[i]; At(S - i * Gap, out double x, out double z, out double yaw);
                v.Yaw = t > 0 ? v.Yaw + Wrap(yaw - v.Yaw) * Math.Min(1, t * 2.5) : yaw; v.X = x; v.Z = z;
                if (t > 0 && v.Turret) TurretStep(v, t, rand ?? (() => .5));
            }
        }

        void TurretStep(Vehicle v, double t, Func<double> rand)
        {
            var th = Threat;
            double want = th != null && Speed < .6 ? Wrap(Math.Atan2(-(th[0] - v.X), -(th[1] - v.Z)) - v.Yaw) : 0;
            v.TurretYaw += Wrap(want - v.TurretYaw) * Math.Min(1, t * 1.6);
            if (v.FireT < 0) v.FireT = 1 + rand();
            v.FireT -= t;
            if (th == null || Speed >= .6 || Math.Abs(Wrap(want - v.TurretYaw)) > .12) { v.Burst = 0; return; }
            if (v.FireT > 0) return;
            if (v.Burst <= 0) v.Burst = 5;
            v.FireT = .13; v.Burst--; if (v.Burst <= 0) v.FireT = 1.8 + rand() * 1.4;
            TurretFired?.Invoke(v, rand() < .03);
        }

        /// <summary>The nearest vehicle to (x, z) and the distance (the old target()).</summary>
        public double DistTo(double x, double z) { double b = 1e9; foreach (var v in V) b = Math.Min(b, Dist(v.X - x, v.Z - z)); return b; }

        /// <summary>One enemy round at the convoy (the old onShot / tS: a hit chance of .2 / .16 machine gun / .5 sniper, damage × .09 / × .35).</summary>
        public void OnShot(bool sniper, string role, double dmgStat, double rand01)
        {
            double chance = sniper ? .5 : role == "mg" ? .16 : .2;
            if (rand01 > chance || Hp <= 0) return;
            Hp = Math.Max(0, Hp - dmgStat * (sniper ? .35 : .09));
        }
    }
}
