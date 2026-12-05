// The old game's collision world, engine-free (T4.1): the exported boxes (world.json) with the house volumes' own pieces
// (props.json kids), the 1 m height grid (height.f32, bilinear like the old Z()), the water mask, barbed-wire lines and the
// map's playable bounds. Queries as the old ones: support height (ro), cylinder push-out (Ig), slope (uv), wire (zH), a ray
// against the boxes (X_ without the ellipsoid rays). Uniform 8 m hash grid like the old Vf.
using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace BQ.Core.Player
{
    public sealed class BoxWorld : IMotorWorld
    {
        /// <summary>A collision box. Ray (bullets only): rocks an ellipsoid [0, x, y, z, rx, ry, rz], trees a trunk cone
        /// [1, x, z, y0, y1, r0, r1] — the old box.ray, used instead of the box itself.</summary>
        public struct Box { public double MinX, MinY, MinZ, MaxX, MaxY, MaxZ; public bool Solid; public int[] Kids; public string Mat; public double[] Ray; }

        /// <summary>Where a bullet stops (old ao()): distance, surface normal, terrain or a box (index, its material).</summary>
        public struct BulletHit { public double T, Nx, Ny, Nz; public bool Terrain; public int Box; public string Mat; }

        const double Cell = 8;
        readonly List<Box> boxes = new List<Box>();
        readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
        readonly float[] h; readonly int hw, hd; readonly double hx0, hz0;
        readonly byte[] water;
        readonly double[][] wire;
        int stamp; int[] stamps = new int[0];

        public double MinX { get; }
        public double MaxX { get; }
        public double MinZ { get; }
        public double MaxZ { get; }
        public IReadOnlyList<Box> Boxes => boxes;

        public BoxWorld(float[] height, int w, int d, double x0, double z0, byte[] waterMask, double[][] wireLines,
                        double minX, double maxX, double minZ, double maxZ)
        {
            h = height; hw = w; hd = d; hx0 = x0; hz0 = z0; water = waterMask; wire = wireLines ?? new double[0][];
            MinX = minX; MaxX = maxX; MinZ = minZ; MaxZ = maxZ;
        }

        /// <summary>From the export: world.json, props.json (kids, rock rays; may be null), height.f32 bytes, water.u8 bytes
        /// (may be null), def_az.json (bounds: def.world), trees.json (trunk rays; may be null).</summary>
        public static BoxWorld FromExport(JObject world, JObject props, byte[] heightF32, byte[] waterU8, JObject def, JObject trees = null)
        {
            var hh = (JObject)world["height"];
            int w = (int)hh["w"], d = (int)hh["d"];
            var H = new float[w * d];
            Buffer.BlockCopy(heightF32, 0, H, 0, Math.Min(heightF32.Length, H.Length * 4));
            var wires = new List<double[]>();
            if (world["wire"] is JArray wa) foreach (var s in wa) if (s is JArray q && q.Count >= 4) wires.Add(new[] { (double)q[0], (double)q[1], (double)q[2], (double)q[3] });
            var b = def?["world"] as JObject;
            double x0 = (double)hh["x0"], z0 = (double)hh["z0"];
            var bw = new BoxWorld(H, w, d, x0, z0, waterU8 != null && waterU8.Length >= w * d ? waterU8 : null, wires.ToArray(),
                b?["minX"] != null ? (double)b["minX"] : x0, b?["maxX"] != null ? (double)b["maxX"] : x0 + w - 1,
                b?["minZ"] != null ? (double)b["minZ"] : z0, b?["maxZ"] != null ? (double)b["maxZ"] : z0 + d - 1);
            var pb = props?["boxes"] as JArray;
            var wb = (JArray)world["boxes"];
            var trunks = Trunks(trees);
            for (int i = 0; i < wb.Count; i++)
            {
                var o = (JObject)wb[i]; var mn = (JArray)o["min"]; var mx = (JArray)o["max"];
                var box = new Box { MinX = (double)mn[0], MinY = (double)mn[1], MinZ = (double)mn[2], MaxX = (double)mx[0], MaxY = (double)mx[1], MaxZ = (double)mx[2],
                                    Solid = o["solid"] == null || (bool)o["solid"], Mat = (string)o["mat"] };
                if (pb != null && i < pb.Count && pb[i]["ray"] is JObject ry)
                    box.Ray = new[] { 0, (double)ry["x"], (double)ry["y"], (double)ry["z"], (double)ry["rx"], (double)ry["ry"], (double)ry["rz"] };
                if (trunks.TryGetValue(CentreKey(box), out var tr)) box.Ray = tr;
                if (pb != null && i < pb.Count && pb[i]["kids"] is JArray ks)
                {
                    var kid = new int[ks.Count];
                    for (int k = 0; k < ks.Count; k++)
                    {
                        var q = (JArray)ks[k];
                        kid[k] = bw.AddRaw(new Box { MinX = (double)q[0], MinY = (double)q[1], MinZ = (double)q[2], MaxX = (double)q[3], MaxY = (double)q[4], MaxZ = (double)q[5],
                                                     Solid = q.Count < 7 || (int)q[6] != 0 }, false);
                    }
                    box.Kids = kid;
                }
                bw.AddRaw(box, true);
            }
            return bw;
        }

        /// <summary>The runtime form (map Data/collision.json): just what the queries need, from world.json + props.json + def.
        /// {v, h:{x0,z0,w,d}, bounds:[minX,maxX,minZ,maxZ], boxes:[[minX,minY,minZ,maxX,maxY,maxZ,solid,kid0,kidN]],
        /// kids:[[minX,minY,minZ,maxX,maxY,maxZ,solid]], wire:[[x0,z0,x1,z1]]}</summary>
        public static JObject CollisionJson(JObject world, JObject props, JObject def, JObject trees = null)
        {
            var trunks = Trunks(trees);
            var hh = (JObject)world["height"]; var b = def?["world"] as JObject;
            double x0 = (double)hh["x0"], z0 = (double)hh["z0"]; int w = (int)hh["w"], d = (int)hh["d"];
            var boxes = new JArray(); var kids = new JArray();
            var pb = props?["boxes"] as JArray; var wb = (JArray)world["boxes"];
            for (int i = 0; i < wb.Count; i++)
            {
                var o = (JObject)wb[i]; var mn = (JArray)o["min"]; var mx = (JArray)o["max"];
                int k0 = kids.Count, kn = 0;
                if (pb != null && i < pb.Count && pb[i]["kids"] is JArray ks) foreach (var q in ks) { kids.Add(q); kn++; }
                var row = new JArray(mn[0], mn[1], mn[2], mx[0], mx[1], mx[2], o["solid"] == null || (bool)o["solid"] ? 1 : 0, k0, kn, (string)o["mat"] ?? "");
                double[] ray = null;
                if (pb != null && i < pb.Count && pb[i]["ray"] is JObject ry)
                    ray = new[] { 0, (double)ry["x"], (double)ry["y"], (double)ry["z"], (double)ry["rx"], (double)ry["ry"], (double)ry["rz"] };
                var cb = new Box { MinX = (double)mn[0], MaxX = (double)mx[0], MinZ = (double)mn[2], MaxZ = (double)mx[2] };
                if (trunks.TryGetValue(CentreKey(cb), out var tr)) ray = tr;
                if (ray != null) row.Add(new JArray(ray));
                boxes.Add(row);
            }
            return new JObject
            {
                ["v"] = 1, ["h"] = new JObject { ["x0"] = x0, ["z0"] = z0, ["w"] = w, ["d"] = d },
                ["bounds"] = new JArray(b?["minX"] ?? x0, b?["maxX"] ?? (x0 + w - 1), b?["minZ"] ?? z0, b?["maxZ"] ?? (z0 + d - 1)),
                ["boxes"] = boxes, ["kids"] = kids, ["wire"] = world["wire"] is JArray wa ? wa : new JArray(),
                // T5.1: the old nav grid's frame (its cells are walk.u8) and the cover points [x, z, nx, nz, low, px, pz]
                ["walk"] = world["walk"] is JObject wk ? new JObject { ["x0"] = wk["x0"], ["z0"] = wk["z0"], ["cs"] = wk["cs"], ["w"] = wk["w"], ["d"] = wk["d"] } : null,
                ["cover"] = new JArray(((world["cover"] as JArray) ?? new JArray()).OfType<JObject>().Select(c =>
                    new JArray((double)c["x"], (double)c["z"], (double)c["nx"], (double)c["nz"], c["low"] != null && (bool)c["low"] ? 1 : 0, (double?)c["px"] ?? 0, (double?)c["pz"] ?? 0))),
            };
        }

        /// <summary>The runtime loader: collision.json + height.f32 bytes + water.u8 bytes (may be null).</summary>
        public static BoxWorld FromCollision(JObject col, byte[] heightF32, byte[] waterU8)
        {
            var hh = (JObject)col["h"]; int w = (int)hh["w"], d = (int)hh["d"];
            var H = new float[w * d];
            Buffer.BlockCopy(heightF32, 0, H, 0, Math.Min(heightF32.Length, H.Length * 4));
            var wires = new List<double[]>();
            foreach (var s in (JArray)col["wire"] ?? new JArray()) if (s is JArray q && q.Count >= 4) wires.Add(new[] { (double)q[0], (double)q[1], (double)q[2], (double)q[3] });
            var bd = (JArray)col["bounds"];
            var bw = new BoxWorld(H, w, d, (double)hh["x0"], (double)hh["z0"], waterU8 != null && waterU8.Length >= w * d ? waterU8 : null, wires.ToArray(),
                                  (double)bd[0], (double)bd[1], (double)bd[2], (double)bd[3]);
            var kids = (JArray)col["kids"];
            foreach (JArray o in (JArray)col["boxes"])
            {
                var box = new Box { MinX = (double)o[0], MinY = (double)o[1], MinZ = (double)o[2], MaxX = (double)o[3], MaxY = (double)o[4], MaxZ = (double)o[5], Solid = (int)o[6] != 0,
                                    Mat = o.Count > 9 ? (string)o[9] : null };
                if (o.Count > 10 && o[10] is JArray ra) { box.Ray = new double[ra.Count]; for (int r = 0; r < ra.Count; r++) box.Ray[r] = (double)ra[r]; }
                int k0 = (int)o[7], kn = (int)o[8];
                if (kn > 0)
                {
                    box.Kids = new int[kn];
                    for (int k = 0; k < kn; k++)
                    {
                        var q = (JArray)kids[k0 + k];
                        box.Kids[k] = bw.AddRaw(new Box { MinX = (double)q[0], MinY = (double)q[1], MinZ = (double)q[2], MaxX = (double)q[3], MaxY = (double)q[4], MaxZ = (double)q[5],
                                                          Solid = q.Count < 7 || (int)q[6] != 0 }, false);
                    }
                }
                bw.AddRaw(box, true);
            }
            return bw;
        }

        static long CentreKey(Box b) => (long)Math.Round((b.MinX + b.MaxX) * 50) * 1000003 + (long)Math.Round((b.MinZ + b.MaxZ) * 50);

        /// <summary>Trunk cones by tree centre (old m_ → d(): r0/r1 = f · width + .01, from ground − .5 to ground + k · height).</summary>
        static Dictionary<long, double[]> Trunks(JObject trees)
        {
            var map = new Dictionary<long, double[]>();
            if (trees == null) return map;
            foreach (var (key, f0, f1, k) in new[] { ("dec", .24, .13, 2.7), ("con", .17, .08, 3.2), ("brn", .22, .09, 3.0) })
                foreach (var t in (JArray)trees[key] ?? new JArray())
                {
                    double x = (double)t[0], y = (double)t[1], z = (double)t[2], sx = (double)t[3], sy = (double)t[4];
                    var b = new Box { MinX = x, MaxX = x, MinZ = z, MaxZ = z };
                    map[CentreKey(b)] = new[] { 1, x, z, y - .5, y + k * sy, f0 * sx + .01, f1 * sx + .01 };
                }
            return map;
        }

        /// <summary>The old bullet ray (ao: X_ boxes / rock ellipsoids / tree trunks, then Lg terrain march .8 m with 6 halvings).
        /// Direction normalised. False when nothing within len.</summary>
        public bool Bullet(double x, double y, double z, double dx, double dy, double dz, double len, out BulletHit hit)
        {
            hit = default;
            int bi = BoxRay(x, y, z, dx, dy, dz, len, out double best, out double nx, out double ny, out double nz);
            // the terrain, marched up to the box hit (or the range)
            double? tt = TerrainRay(x, y, z, dx, dy, dz, bi >= 0 ? best : len, .8);
            if (tt.HasValue && (bi < 0 || tt.Value < best))
            {
                double hx = x + dx * tt.Value, hz = z + dz * tt.Value, u = .5;
                double fx = Ground(hx - u, hz) - Ground(hx + u, hz), fz = Ground(hx, hz - u) - Ground(hx, hz + u), m = Math.Sqrt(fx * fx + 4 * u * u + fz * fz);
                hit = new BulletHit { T = tt.Value, Terrain = true, Box = -1, Nx = fx / m, Ny = 2 * u / m, Nz = fz / m, Mat = Water(hx, hz) ? "water" : "dirt" };
                return true;
            }
            if (bi < 0) return false;
            hit = new BulletHit { T = best, Box = bi, Nx = nx, Ny = ny, Nz = nz, Mat = string.IsNullOrEmpty(boxes[bi].Mat) ? "stone" : boxes[bi].Mat };
            return true;
        }

        /// <summary>The old ms(): is the sight line from (x,y,z) to (tx,ty,tz) blocked? Boxes / rocks / trunks up to 5 cm short of
        /// the target (X_), the terrain marched in 1.5 m steps up to 30 cm short (Lg). Foliage never blocks.</summary>
        public bool Blocked(double x, double y, double z, double tx, double ty, double tz)
        {
            double ax = tx - x, ay = ty - y, az = tz - z, c = Math.Sqrt(ax * ax + ay * ay + az * az);
            if (c < .01) return false;
            double dx = ax / c, dy = ay / c, dz = az / c;
            return BoxRay(x, y, z, dx, dy, dz, c - .05, out _, out _, out _, out _) >= 0 || TerrainRay(x, y, z, dx, dy, dz, c - .3, 1.5).HasValue;
        }

        /// <summary>X_: the nearest solid box / ray shape along a normalised ray within len (-1 = none).</summary>
        public int BoxRay(double x, double y, double z, double dx, double dy, double dz, double len, out double best, out double nx, out double ny, out double nz)
        {
            best = len; int bi = -1; nx = ny = nz = 0;
            if (len <= 0) return -1;
            Query(Math.Min(x, x + dx * len) - 1, Math.Min(z, z + dz * len) - 1, Math.Max(x, x + dx * len) + 1, Math.Max(z, z + dz * len) + 1, q);
            foreach (int id in q)
            {
                var b = boxes[id];
                if (!b.Solid) continue;
                double t, ax = 0, ay = 0, az = 0;
                if (b.Ray != null)
                {
                    if (!RayShape(b.Ray, x, y, z, dx, dy, dz, best, out t, out ax, out ay, out az)) continue;
                }
                else
                {
                    double tmin = 0, tmax = best; int axis = -1, sign = 0;
                    if (!Dd(x, dx, b.MinX, b.MaxX, 0, ref tmin, ref tmax, ref axis, ref sign) || !Dd(y, dy, b.MinY, b.MaxY, 1, ref tmin, ref tmax, ref axis, ref sign)
                        || !Dd(z, dz, b.MinZ, b.MaxZ, 2, ref tmin, ref tmax, ref axis, ref sign) || axis < 0) continue;
                    t = tmin; if (axis == 0) ax = sign; else if (axis == 1) ay = sign; else az = sign;
                }
                if (bi < 0 || t < best) { best = t; bi = id; nx = ax; ny = ay; nz = az; }
            }
            return bi;
        }

        /// <summary>Lg: where a ray first goes under the terrain, marched in `step` with 6 halvings (null = never within len).</summary>
        public double? TerrainRay(double x, double y, double z, double dx, double dy, double dz, double len, double step)
        {
            double prev = 0;
            for (double c = step; c <= len + step; c += step)
            {
                double s = Math.Min(c, len);
                if (y + dy * s < Ground(x + dx * s, z + dz * s))
                {
                    double lo = prev, hi = s;
                    for (int g = 0; g < 6; g++) { double m = (lo + hi) / 2; if (y + dy * m < Ground(x + dx * m, z + dz * m)) hi = m; else lo = m; }
                    return hi;
                }
                prev = s; if (s >= len) break;
            }
            return null;
        }

        static bool Dd(double o, double d, double lo, double hi, int ax, ref double tmin, ref double tmax, ref int axis, ref int sign)
        {
            if (d > -1e-9 && d < 1e-9) return o >= lo && o <= hi;
            double r = 1 / d, a = (lo - o) * r, b = (hi - o) * r; int l = -1;
            if (a > b) { var c = a; a = b; b = c; l = 1; }
            if (a > tmin) { tmin = a; axis = ax; sign = l; }
            if (b < tmax) tmax = b;
            return tmin <= tmax;
        }

        /// <summary>The old NL(): a trunk cone (k 1, refined 4×) or an ellipsoid.</summary>
        static bool RayShape(double[] a, double n, double t, double e, double i, double s, double r, double o, out double hitT, out double nx, out double ny, out double nz)
        {
            hitT = 0; nx = ny = nz = 0;
            if (a[0] == 1)
            {
                double X = a[1], Z = a[2], y0 = a[3], y1 = a[4], r0 = a[5], r1 = a[6];
                double A = n - X, zz = e - Z, E = i * i + r * r;
                if (E < 1e-9) return false;
                double M = r0, S = 0;
                for (int B = 0; B < 4; B++)
                {
                    double W = A * i + zz * r, Xq = A * A + zz * zz - M * M, st = W * W - E * Xq;
                    if (st < 0 || Xq < 0) return false;
                    S = (-W - Math.Sqrt(st)) / E;
                    if (S < 0 || S > o) return false;
                    double ot = Math.Min(1, Math.Max(0, (t + s * S - y0) / (y1 - y0))), ft = r0 + (r1 - r0) * ot;
                    if (Math.Abs(ft - M) < .004) break;
                    M = ft;
                }
                double k = t + s * S;
                if (k < y0 || k > y1) return false;
                double C = A + i * S, I = zz + r * S, D = Math.Sqrt(C * C + I * I); if (D == 0) D = 1;
                hitT = S; nx = C / D; nz = I / D; return true;
            }
            double rx = a[4], ry = a[5], rz = a[6];
            double l = (n - a[1]) / rx, c = (t - a[2]) / ry, h = (e - a[3]) / rz, dd = i / rx, u = s / ry, f = r / rz;
            double p = dd * dd + u * u + f * f, m = l * dd + c * u + h * f, g = l * l + c * c + h * h - 1, yq = m * m - p * g;
            if (yq < 0 || g < 0) return false;
            double bb = (-m - Math.Sqrt(yq)) / p;
            if (bb < 0 || bb > o) return false;
            double v = (l + dd * bb) / rx, w = (c + u * bb) / ry, q2 = (h + f * bb) / rz, T = Math.Sqrt(v * v + w * w + q2 * q2); if (T == 0) T = 1;
            hitT = bb; nx = v / T; ny = w / T; nz = q2 / T; return true;
        }

        /// <summary>Adds a box; indexed boxes are found by the grid (kids are reached through their parent).</summary>
        public int AddRaw(Box b, bool index)
        {
            int id = boxes.Count; boxes.Add(b);
            if (index)
                for (long gx = (long)Math.Floor(b.MinX / Cell); gx <= (long)Math.Floor(b.MaxX / Cell); gx++)
                    for (long gz = (long)Math.Floor(b.MinZ / Cell); gz <= (long)Math.Floor(b.MaxZ / Cell); gz++)
                    {
                        long key = gx * 100003 + gz;
                        if (!grid.TryGetValue(key, out var l)) grid[key] = l = new List<int>();
                        l.Add(id);
                    }
            return id;
        }

        /// <summary>Boxes over a rect, house volumes replaced by their overlapping pieces (old jc with r = true).</summary>
        public int Query(double x0, double z0, double x1, double z1, List<int> outIds) => Query(x0, z0, x1, z1, outIds, true);

        /// <summary>Boxes over a rect; expand false keeps house volumes whole (old jc with r = false).</summary>
        public int Query(double x0, double z0, double x1, double z1, List<int> outIds, bool expand)
        {
            outIds.Clear();
            if (stamps.Length < boxes.Count) stamps = new int[boxes.Count + 64];
            stamp++;
            for (long gx = (long)Math.Floor(x0 / Cell); gx <= (long)Math.Floor(x1 / Cell); gx++)
                for (long gz = (long)Math.Floor(z0 / Cell); gz <= (long)Math.Floor(z1 / Cell); gz++)
                {
                    if (!grid.TryGetValue(gx * 100003 + gz, out var l)) continue;
                    foreach (int id in l)
                    {
                        if (stamps[id] == stamp) continue;
                        stamps[id] = stamp;
                        var b = boxes[id];
                        if (b.Kids == null || !expand) { outIds.Add(id); continue; }
                        if (x1 < b.MinX || x0 > b.MaxX || z1 < b.MinZ || z0 > b.MaxZ) continue;
                        foreach (int k in b.Kids)
                        {
                            var c = boxes[k];
                            if (x1 >= c.MinX && x0 <= c.MaxX && z1 >= c.MinZ && z0 <= c.MaxZ) outIds.Add(k);
                        }
                    }
                }
            return outIds.Count;
        }

        readonly List<int> q = new List<int>();

        /// <summary>The 1 m height grid, bilinear (the old Z()).</summary>
        public double Ground(double x, double z)
        {
            double e = Math.Max(0, Math.Min(hw - 1.001, x - hx0)), i = Math.Max(0, Math.Min(hd - 1.001, z - hz0));
            int s = (int)Math.Floor(e), r = (int)Math.Floor(i);
            double a = e - s, o = i - r;
            double v00 = h[r * hw + s], v10 = h[r * hw + s + 1], v01 = h[(r + 1) * hw + s], v11 = h[(r + 1) * hw + s + 1];
            return v00 + (v10 - v00) * a + (v01 - v00) * o + (v00 - v10 - v01 + v11) * a * o;
        }

        /// <summary>The old W_(): the material of a solid box top within .2 m of y under (x, z) (metal / wood / dirt kept, the
        /// rest stone), null on the ground.</summary>
        public string TopMat(double x, double z, double y)
        {
            Query(x - .2, z - .2, x + .2, z + .2, q);
            string s = null; double r = -1e9;
            foreach (int id in q)
            {
                var o = boxes[id];
                if (!o.Solid || x < o.MinX || x > o.MaxX || z < o.MinZ || z > o.MaxZ) continue;
                if (Math.Abs(o.MaxY - y) < .2 && o.MaxY > r) { r = o.MaxY; s = string.IsNullOrEmpty(o.Mat) ? "stone" : o.Mat; }
            }
            if (s == null || r <= Ground(x, z) + .05) return null;
            return s == "metal" || s == "wood" || s == "dirt" ? s : "stone";
        }

        public double Support(double x, double z, double y, double r)
        {
            double top = Ground(x, z);
            Query(x - r, z - r, x + r, z + r, q);
            foreach (int id in q)
            {
                var c = boxes[id];
                if (!c.Solid) continue;
                if (x + r * .5 < c.MinX || x - r * .5 > c.MaxX || z + r * .5 < c.MinZ || z - r * .5 > c.MaxZ) continue;
                if (c.MaxY <= y + .5 && c.MaxY > top) top = c.MaxY;
            }
            return top;
        }

        public void Slope(double x, double z, out double dx, out double dz, out double m)
        {
            dx = (Ground(x + .4, z) - Ground(x - .4, z)) / .8;
            dz = (Ground(x, z + .4) - Ground(x, z - .4)) / (2 * .4);
            m = Math.Sqrt(dx * dx + dz * dz);
        }

        public bool Water(double x, double z)
        {
            if (water == null) return false;
            int i = (int)Math.Round(x - hx0), j = (int)Math.Round(z - hz0);
            return i >= 0 && j >= 0 && i < hw && j < hd && water[j * hw + i] != 0;
        }

        public bool Wire(double x, double z)
        {
            foreach (var s in wire)
            {
                double r = s[0], a = s[1], o = s[2] - r, l = s[3] - a, c = o * o + l * l;
                if (c == 0) c = 1;
                double hh = ((x - r) * o + (z - a) * l) / c; hh = hh < 0 ? 0 : hh > 1 ? 1 : hh;
                double d = r + o * hh - x, u = a + l * hh - z;
                if (d * d + u * u < .3) return true;
            }
            return false;
        }

        /// <summary>The old Ig: two passes; boxes under feet + 0.45 or above the head are skipped.</summary>
        public void Collide(ref double x, ref double z, double t, double e, double i)
        {
            const double s = .45;
            Query(x - t, z - t, x + t, z + t, q);
            for (int pass = 0; pass < 2; pass++)
                foreach (int id in q)
                {
                    var hb = boxes[id];
                    if (!hb.Solid || e + s >= hb.MaxY || i <= hb.MinY) continue;
                    double d = Math.Max(hb.MinX, Math.Min(x, hb.MaxX)), u = Math.Max(hb.MinZ, Math.Min(z, hb.MaxZ));
                    double f = x - d, p = z - u, m = f * f + p * p;
                    if (m >= t * t) continue;
                    if (m > 1e-8) { double g = Math.Sqrt(m); x += f / g * (t - g); z += p / g * (t - g); }
                    else
                    {
                        double g = x - hb.MinX, y = hb.MaxX - x, b = z - hb.MinZ, v = hb.MaxZ - z, w = Math.Min(Math.Min(g, y), Math.Min(b, v));
                        if (w == g) x = hb.MinX - t; else if (w == y) x = hb.MaxX + t; else if (w == b) z = hb.MinZ - t; else z = hb.MaxZ + t;
                    }
                }
        }

        /// <summary>First solid box along a horizontal ray within len, or −1 (slab test).</summary>
        public double Ray(double x, double y, double z, double dx, double dz, double len)
        {
            Query(Math.Min(x, x + dx * len), Math.Min(z, z + dz * len), Math.Max(x, x + dx * len), Math.Max(z, z + dz * len), q);
            double best = -1;
            foreach (int id in q)
            {
                var b = boxes[id];
                if (!b.Solid || y < b.MinY || y > b.MaxY) continue;
                double t0 = 0, t1 = len;
                if (!Slab(x, dx, b.MinX, b.MaxX, ref t0, ref t1) || !Slab(z, dz, b.MinZ, b.MaxZ, ref t0, ref t1)) continue;
                if (best < 0 || t0 < best) best = t0;
            }
            return best;
        }

        static bool Slab(double o, double d, double lo, double hi, ref double t0, ref double t1)
        {
            if (Math.Abs(d) < 1e-9) return o >= lo && o <= hi;
            double a = (lo - o) / d, b = (hi - o) / d;
            if (a > b) { var c = a; a = b; b = c; }
            if (a > t0) t0 = a; if (b < t1) t1 = b;
            return t0 <= t1;
        }
    }
}
