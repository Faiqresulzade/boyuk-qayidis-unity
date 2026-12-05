// The old navigation grid (pi: 1.5 m cells, block = 1 where a soldier cannot stand: the map's blocked water, slopes over
// .8, nav boxes taller than .4 m grown by .45 m) exported as walk.u8, and its A* (Ug): 8 neighbours, no corner cutting,
// octile heuristic ×1.05, a node budget per frame (Ng), the nearest free cell around blocked ends (Z_), then the path
// string-pulled with the straight walk test (Wf, ±.35 m). Cover points (world.json cover, those on free cells) in 16 m
// buckets for findCover.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BQ.Core.Ai
{
    public sealed class NavGrid
    {
        public readonly double X0, Z0, Cs; public readonly int W, D;
        public readonly byte[] Block;
        double left = 1e9;                       // Fg.left: A* nodes still allowed this frame

        public NavGrid(double x0, double z0, double cs, int w, int d, byte[] block)
        {
            X0 = x0; Z0 = z0; Cs = cs; W = w; D = d; Block = block;
            if (block == null || block.Length != w * d) throw new ArgumentException("walk grid size");
        }

        /// <summary>From collision.json's "walk" frame and walk.u8 (null when the map has none).</summary>
        public static NavGrid FromCollision(JObject col, byte[] walkU8)
        {
            if (walkU8 == null || !(col["walk"] is JObject k)) return null;
            int w = (int)k["w"], d = (int)k["d"];
            if (walkU8.Length != w * d) return null;
            return new NavGrid((double)k["x0"], (double)k["z0"], (double)k["cs"], w, d, (byte[])walkU8.Clone());
        }

        /// <summary>Ng(n): the per-frame node budget (weak 2000, touch 3500, desktop 7000).</summary>
        public void Budget(double n) => left = n;

        /// <summary>$i(x, z)</summary>
        public bool Free(double x, double z)
        {
            int e = (int)Math.Floor((x - X0) / Cs), i = (int)Math.Floor((z - Z0) / Cs);
            return e >= 0 && i >= 0 && e < W && i < D && Block[i * W + e] == 0;
        }

        bool FreeCell(int n, int t) => n >= 0 && t >= 0 && n < W && t < D && Block[t * W + n] == 0;

        /// <summary>Av(): block a rectangle grown by s (vehicles, placed obstacles).</summary>
        public void BlockRect(double x0, double z0, double x1, double z1, double s = .45)
        {
            int h = Math.Max(0, (int)Math.Floor((x0 - s - X0) / Cs)), d = Math.Min(W - 1, (int)Math.Floor((x1 + s - X0) / Cs));
            int u = Math.Max(0, (int)Math.Floor((z0 - s - Z0) / Cs)), f = Math.Min(D - 1, (int)Math.Floor((z1 + s - Z0) / Cs));
            for (int p = u; p <= f; p++) for (int m = h; m <= d; m++) Block[p * W + m] = 1;
        }

        /// <summary>Wf(): can a soldier walk straight from (x,z) to (tx,tz)? Samples every .75 m, ±.35 m to the sides.</summary>
        public bool Line(double n, double t, double e, double i)
        {
            double s = Math.Sqrt((e - n) * (e - n) + (i - t) * (i - t)); int r = (int)Math.Ceiling(s / (Cs * .5));
            for (int a = 0; a <= r; a++)
            {
                double o = (double)a / Math.Max(1, r), l = n + (e - n) * o, c = t + (i - t) * o;
                if (!Free(l, c) || !Free(l + .35, c) || !Free(l - .35, c) || !Free(l, c + .35) || !Free(l, c - .35)) return false;
            }
            return true;
        }

        static readonly int[] VL = { 1, -1, 0, 0, 1, 1, -1, -1 }, WL = { 0, 0, 1, -1, 1, -1, 1, -1 };
        static readonly double[] XL = { 1, 1, 1, 1, Math.Sqrt(2), Math.Sqrt(2), Math.Sqrt(2), Math.Sqrt(2) };
        float[] gh; int[] dg; uint[] bg, hg; uint jc;
        readonly Heap heap = new Heap();

        /// <summary>Ug(): a path of waypoints from (n,t) to (e,i), or null when either end has no free cell near it. When the goal
        /// is not reached within the budget the path leads to the explored cell nearest to it.</summary>
        public List<double[]> Path(double n, double t, double e, double i, double maxNodes = 4000)
        {
            int r = W, a = D, o = r * a;
            if (gh == null || gh.Length != o) { gh = new float[o]; dg = new int[o]; bg = new uint[o]; hg = new uint[o]; jc = 1; }
            jc++;
            int l = (int)Math.Floor((n - X0) / Cs), c = (int)Math.Floor((t - Z0) / Cs), h = (int)Math.Floor((e - X0) / Cs), d = (int)Math.Floor((i - Z0) / Cs);
            var u = Nearest(l, c, 4); var f = Nearest(h, d, 10);
            if (u == null || f == null) return null;
            l = u[0]; c = u[1]; h = f[0]; d = f[1];
            int p = c * r + l, m = d * r + h; double g = Math.Sqrt(2) - 2;
            double Y(int qx, int qz) { int bx = qx > h ? qx - h : h - qx, bz = qz > d ? qz - d : d - qz; return bx + bz + g * (bx < bz ? bx : bz); }
            heap.Clear(); hg[p] = jc; gh[p] = 0; dg[p] = -1; heap.Push(p, Y(l, c));
            double b = Math.Max(600, Math.Min(maxNodes, left)); int v = 0; bool w = false; int best = p; double T = Y(l, c);
            while (heap.Count > 0)
            {
                int I = heap.Pop();
                if (bg[I] == jc) continue;
                bg[I] = jc;
                if (I == m) { w = true; break; }
                if (++v > b) break;
                int D_ = I % r, B = I / r; double Wd = Y(D_, B);
                if (Wd < T) { T = Wd; best = I; }
                double X = gh[I];
                for (int st = 0; st < 8; st++)
                {
                    int ft = D_ + VL[st], Mt = B + WL[st];
                    if (ft < 0 || Mt < 0 || ft >= r || Mt >= a) continue;
                    int tt = Mt * r + ft;
                    if (Block[tt] != 0 || (st >= 4 && (Block[B * r + ft] != 0 || Block[Mt * r + D_] != 0)) || bg[tt] == jc) continue;
                    double ut = X + XL[st];
                    if (hg[tt] != jc || ut < gh[tt]) { hg[tt] = jc; gh[tt] = (float)ut; dg[tt] = I; heap.Push(tt, ut + Y(ft, Mt) * 1.05); }
                }
            }
            left = Math.Max(0, left - v);
            int z = w ? m : best; var E = new List<int>();
            while (z != -1) { E.Add(z); if (z == p) break; z = dg[z]; }
            E.Reverse();
            var M = new List<double[]>(E.Count);
            foreach (int I in E) M.Add(new[] { X0 + (I % r + .5) * Cs, Z0 + (I / r + .5) * Cs });
            if (w && Free(e, i) && M.Count > 0) M[M.Count - 1] = new[] { e, i };
            var S = new List<double[]>(); double[] k = { n, t }; int C = 0;
            while (C < M.Count)
            {
                int I = C;
                for (int D_ = Math.Min(M.Count - 1, C + 24); D_ > C; D_--) if (Line(k[0], k[1], M[D_][0], M[D_][1])) { I = D_; break; }
                S.Add(M[I]); k = M[I]; C = I + 1;
            }
            return S;
        }

        /// <summary>Z_(): the cell itself if free, else the first free cell on growing square rings (up to e).</summary>
        int[] Nearest(int n, int t, int e)
        {
            if (FreeCell(n, t)) return new[] { n, t };
            for (int i = 1; i <= e; i++)
                for (int s = -i; s <= i; s++)
                    for (int r = -i; r <= i; r++)
                        if (!(Math.Abs(s) != i && Math.Abs(r) != i) && FreeCell(n + s, t + r)) return new[] { n + s, t + r };
            return null;
        }

        /// <summary>The old binary heap (ca, j_, GL): ties keep insertion order the same way.</summary>
        sealed class Heap
        {
            int[] n = new int[4096]; float[] f = new float[4096]; public int Count;
            public void Clear() => Count = 0;
            public void Push(int id, double pri)
            {
                if (Count >= n.Length) { Array.Resize(ref n, n.Length * 2); Array.Resize(ref f, f.Length * 2); }
                float t = (float)pri; int s = Count++;
                while (s > 0) { int r = (s - 1) >> 1; if (f[r] <= t) break; n[s] = n[r]; f[s] = f[r]; s = r; }
                n[s] = id; f[s] = t;
            }
            public int Pop()
            {
                int e = n[0], i = --Count;
                if (i > 0)
                {
                    int s = n[i]; float r = f[i]; int a = 0;
                    for (;;)
                    {
                        int o = 2 * a + 1; if (o >= i) break;
                        int l = o + 1, c = l < i && f[l] < f[o] ? l : o;
                        if (f[c] >= r) break;
                        n[a] = n[c]; f[a] = f[c]; a = c;
                    }
                    n[a] = s; f[a] = r;
                }
                return e;
            }
        }
    }

    /// <summary>A cover point (city.coverPoints): position, the normal pointing away from the cover (nx, nz), low (crouch
    /// behind it) or tall (peek from the side at px, pz × 1.2), who holds it and until when it is marked bad.</summary>
    public sealed class CoverPoint
    {
        public double X, Z, Nx, Nz, Px, Pz; public bool Low;
        public EnemyBrain Occ; public double Bad;
    }

    public sealed class CoverGrid
    {
        public const double C = 16;
        readonly Dictionary<long, List<CoverPoint>> g = new Dictionary<long, List<CoverPoint>>();
        public readonly List<CoverPoint> All = new List<CoverPoint>();

        /// <summary>Only the points on free cells, like x.coverPoints.</summary>
        public CoverGrid(IEnumerable<CoverPoint> pts, NavGrid nav)
        {
            foreach (var l in pts)
            {
                if (nav != null && !nav.Free(l.X, l.Z)) continue;
                All.Add(l);
                long c = (long)Math.Floor(l.X / C) * 100003 + (long)Math.Floor(l.Z / C);
                if (!g.TryGetValue(c, out var h)) g[c] = h = new List<CoverPoint>();
                h.Add(l);
            }
        }

        /// <summary>collision.json's "cover" rows, those on free cells.</summary>
        public static CoverGrid FromCollision(JObject col, NavGrid nav)
        {
            var pts = new List<CoverPoint>();
            if (col["cover"] is JArray a)
                foreach (JArray r in a.OfType<JArray>())
                    pts.Add(new CoverPoint { X = (double)r[0], Z = (double)r[1], Nx = (double)r[2], Nz = (double)r[3], Low = (int)r[4] == 1, Px = (double)r[5], Pz = (double)r[6] });
            return new CoverGrid(pts, nav);
        }

        public List<CoverPoint> Cell(long gx, long gz) => g.TryGetValue(gx * 100003 + gz, out var l) ? l : null;
        public void Reset() { foreach (var p in All) { p.Occ = null; p.Bad = 0; } }
    }
}
