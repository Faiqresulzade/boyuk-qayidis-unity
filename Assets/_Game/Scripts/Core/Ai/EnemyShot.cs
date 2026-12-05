// One enemy round at the player — the old M2(enemy, accMul, dmgMul, sniper, blindAt):
//   aim point: torso (65 % of the way feet→head in x/z, 80 % of the eye height); blind fire at the last-known spot ≥ 2.5 m
//   off the player never hits (acc 0) and aims there (+1.1 m).
//   blocked: the sight line to the aim point AND to the head both blocked (ms), or smoke on the line (jo) → never hits.
//   chance y = acc·accMul · (sniper: d<200 ? .85 : .6, else clamp(1.12 − d/105, .14, 1))
//             · clamp((now − seenStart)/1.8, .3, 1) · (moving > 1.5 m/s: sprint .45 / walk .65) · (prone .55 / crouch .7)
//             · (lean .75) · (1 − suppression·.65) · (first round of a burst .5)
//   hit  → part head (sniper 30 % / rifle 12 %), torso (to 70 %), limb; damage dmg·dmgMul·(sniper 3.5)·(.85 … 1.15)
//   miss → aim point + a ring of .6 … 2.4 m (y squashed .6), ray to it +30 m: impact where it lands; a near miss within 2.5 m
//          of the player's chest whizzes and suppresses him (sniper .6, rifle .25). The tracer stops 2.5 m short of a
//          player it would pass within 3 m of.
using System;
using BQ.Core.Player;

namespace BQ.Core.Ai
{
    public static class EnemyShot
    {
        public struct Result
        {
            public bool Hit;
            public string Part;                 // head / torso / limb
            public double Damage;
            public double Mx, My, Mz;           // muzzle
            public double Ex, Ey, Ez;           // tracer end
            public bool Impact; public BoxWorld.BulletHit Surface; public double Ix, Iy, Iz;
            public bool Whiz; public double Suppress;
            public double Chance;
        }

        /// <summary>The chance part of M2 (pure; tested).</summary>
        public static double Chance(double acc, double accMul, bool sniper, double dist, double seenFor, bool moving, bool sprinting,
            bool prone, bool crouch, bool leaning, double suppression, int burstIdx)
        {
            double y = acc * accMul;
            y *= sniper ? (dist < 200 ? .85 : .6) : Math.Max(.14, Math.Min(1, 1.12 - dist / 105));
            y *= Math.Max(.3, Math.Min(1, seenFor / 1.8));
            if (moving) y *= sprinting ? .45 : .65;
            if (prone) y *= .55; else if (crouch) y *= .7;
            if (leaning) y *= .75;
            y *= 1 - suppression * .65;
            if (burstIdx == 0) y *= .5;
            return y;
        }

        public static Result Fire(IAiWorld w, EnemyBrain n, double accMul, double dmgMul, bool sniper, bool blind)
        {
            var r = w.Player; var st = w.Stats;
            double a = n.MuzzleX, o = n.MuzzleY, l = n.MuzzleZ;
            double t = accMul;
            if (blind && AiMath.G(n.LastX - r.X, n.LastZ - r.Z) > 2.5) t = 0;
            double c = r.X + (r.HeadX - r.X) * .65, h = r.Z + (r.HeadZ - r.Z) * .65;
            bool off = blind && t == 0;
            double d = off ? n.LastX : c, u = off ? n.LastY + 1.1 : r.Y + r.EyeH * .8, f = off ? n.LastZ : h;
            double p = Len(d - a, u - o, f - l);
            bool m = (w.Blocked(a, o, l, d, u, f) && w.Blocked(a, o, l, r.HeadX, r.HeadY, r.HeadZ)) || w.Smoke(a, o, l, d, u, f);
            double y = Chance(st.Acc, t, sniper, p, w.Time - (n.SeenStart ?? w.Time), AiMath.G(r.Vx, r.Vz) > 1.5, r.Sprinting,
                r.Prone, r.Crouch, Math.Abs(r.LeanT) > .5, n.Suppression, n.BurstIdx);
            var res = new Result { Mx = a, My = o, Mz = l, Chance = m ? 0 : y };
            double v, ww, _z;
            if (!m && w.Rand() < y)
            {
                v = d; ww = u; _z = f;
                double T = w.Rand();
                res.Hit = true;
                res.Part = T < (sniper ? .3 : .12) ? "head" : T < .7 ? "torso" : "limb";
                res.Damage = st.Dmg * dmgMul * (sniper ? 3.5 : 1) * (.85 + w.Rand() * .3);
            }
            else
            {
                double T = .6 + w.Rand() * 1.8, A = w.Rand() * Math.PI * 2;
                double z = d + Math.Cos(A) * T, E = u + Math.Sin(A) * T * .6, M = f + Math.Sin(A) * T;
                double S = z - a, k = E - o, C = M - l, I = Len(S, k, C);
                S /= I; k /= I; C /= I;
                bool hit = w.Bullet(a, o, l, S, k, C, I + 30, out var D);
                double B = hit ? D.T : I + 30;
                v = a + S * B; ww = o + k * B; _z = l + C * B;
                if (hit) { res.Impact = true; res.Surface = D; res.Ix = v; res.Iy = ww; res.Iz = _z; }
                double W = r.X, X = r.Y + r.EyeH * .8, sz = r.Z;
                double Mt = (W - a) * S + (X - o) * k + (sz - l) * C;
                if (Mt > 0 && Mt < B && Len(a + S * Mt - W, o + k * Mt - X, l + C * Mt - sz) < 2.5) { res.Whiz = true; res.Suppress = sniper ? .6 : .25; }
            }
            {
                double T = v - a, A = ww - o, z = _z - l, E = Len(T, A, z); if (E == 0) E = 1;
                T /= E; A /= E; z /= E;
                double M = r.X, S = r.Y + r.EyeH, k = r.Z;
                double C = (M - a) * T + (S - o) * A + (k - l) * z, I = Len(a + T * C - M, o + A * C - S, l + z * C - k);
                if (C > 0 && C < E && I < 3) { double D = Math.Max(0, C - 2.5); v = a + T * D; ww = o + A * D; _z = l + z * D; }
            }
            res.Ex = v; res.Ey = ww; res.Ez = _z;
            return res;
        }

        static double Len(double x, double y, double z) => Math.Sqrt(x * x + y * y + z * z);
    }
}
