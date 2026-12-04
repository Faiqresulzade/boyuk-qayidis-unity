// The old game's collision world, engine-free (T4.1): the exported boxes (world.json) with the house volumes' own pieces
// (props.json kids), the 1 m height grid (height.f32, bilinear like the old Z()), the water mask, barbed-wire lines and the
// map's playable bounds. Queries as the old ones: support height (ro), cylinder push-out (Ig), slope (uv), wire (zH), a ray
// against the boxes (X_ without the ellipsoid rays). Uniform 8 m hash grid like the old Vf.
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace BQ.Core.Player
{
    public sealed class BoxWorld : IMotorWorld
    {
        public struct Box { public double MinX, MinY, MinZ, MaxX, MaxY, MaxZ; public bool Solid; public int[] Kids; }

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

        /// <summary>From the export: world.json, props.json (kids; may be null), height.f32 bytes, water.u8 bytes (may be null),
        /// def_az.json (bounds: def.world).</summary>
        public static BoxWorld FromExport(JObject world, JObject props, byte[] heightF32, byte[] waterU8, JObject def)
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
            for (int i = 0; i < wb.Count; i++)
            {
                var o = (JObject)wb[i]; var mn = (JArray)o["min"]; var mx = (JArray)o["max"];
                var box = new Box { MinX = (double)mn[0], MinY = (double)mn[1], MinZ = (double)mn[2], MaxX = (double)mx[0], MaxY = (double)mx[1], MaxZ = (double)mx[2],
                                    Solid = o["solid"] == null || (bool)o["solid"] };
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
        public static JObject CollisionJson(JObject world, JObject props, JObject def)
        {
            var hh = (JObject)world["height"]; var b = def?["world"] as JObject;
            double x0 = (double)hh["x0"], z0 = (double)hh["z0"]; int w = (int)hh["w"], d = (int)hh["d"];
            var boxes = new JArray(); var kids = new JArray();
            var pb = props?["boxes"] as JArray; var wb = (JArray)world["boxes"];
            for (int i = 0; i < wb.Count; i++)
            {
                var o = (JObject)wb[i]; var mn = (JArray)o["min"]; var mx = (JArray)o["max"];
                int k0 = kids.Count, kn = 0;
                if (pb != null && i < pb.Count && pb[i]["kids"] is JArray ks) foreach (var q in ks) { kids.Add(q); kn++; }
                boxes.Add(new JArray(mn[0], mn[1], mn[2], mx[0], mx[1], mx[2], o["solid"] == null || (bool)o["solid"] ? 1 : 0, k0, kn));
            }
            return new JObject
            {
                ["v"] = 1, ["h"] = new JObject { ["x0"] = x0, ["z0"] = z0, ["w"] = w, ["d"] = d },
                ["bounds"] = new JArray(b?["minX"] ?? x0, b?["maxX"] ?? (x0 + w - 1), b?["minZ"] ?? z0, b?["maxZ"] ?? (z0 + d - 1)),
                ["boxes"] = boxes, ["kids"] = kids, ["wire"] = world["wire"] is JArray wa ? wa : new JArray(),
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
                var box = new Box { MinX = (double)o[0], MinY = (double)o[1], MinZ = (double)o[2], MaxX = (double)o[3], MaxY = (double)o[4], MaxZ = (double)o[5], Solid = (int)o[6] != 0 };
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
        public int Query(double x0, double z0, double x1, double z1, List<int> outIds)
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
                        if (b.Kids == null) { outIds.Add(id); continue; }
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
