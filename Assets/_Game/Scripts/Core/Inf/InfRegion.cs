// Endless regions ("Müharibədən sonra", old game 2.8.0+) — 1:1 port of __infRegion(k) up to the mission builder:
// district, landscape, names, operation name, the canonical layout (u forward / v sideways) and its 8-way world
// transform, roads, sight lines, terrain height / water / no-rock rules, landmarks and the region's fixed fields.
// RNG order is the old game's: everything is drawn from R = __iRng(9001 + 7919k) in the same sequence, so the
// missions (InfMissions, next step) continue from the same R state. Checked against vectors/inf_region.json and
// inf/expected_*.json (30 regions × az/en).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BQ.Core.Inf
{
    public struct UV { public double u, v; public UV(double u, double v) { this.u = u; this.v = v; } }
    public struct XZ { public double x, z; public XZ(double x, double z) { this.x = x; this.z = z; } }

    public sealed class Landmark { public string Id, Name, Text; public double X, Z, R, H; }

    public sealed class InfNames
    {
        public string V1n, H2n, HTn, FMn, OPx, RVn, Dn, OpT; public string[] Ops;
    }

    public sealed class InfRegion
    {
        public const int Base = 17;   // the last campaign operation is "Əməliyyat 17"

        public int K; public bool En; public District D; public string Biome; public bool Heavy; public double Lv;
        public InfNames Names = new InfNames();
        public int S; public bool Sw; public int Su, Sv;
        public readonly Dictionary<string, UV> C = new Dictionary<string, UV>();
        public double RU, RuA, RuB, RuP, BRv;
        public readonly Dictionary<string, XZ> P = new Dictionary<string, XZ>();
        public List<double[]>[] RdC, RD;
        public XZ[] HV; public XZ NEST, G1, G2, GR, EB;
        public List<double[][]> SL;
        public double O1, O2, O3, O4, BH, WL;
        public List<(UV c, double a, double r)> Hills;
        List<(UV c, double r, double k, double t)> FL, FLt; UV nestC; double nestH;
        public List<Landmark> Landmarks;
        public string Coords, Date, OpTitle, Name;
        public int Seed, Order;
        public Rng R, RB;

        public static readonly string[] CanonicalKeys = { "B", "V1", "H2", "HT", "DP", "AR", "OP", "FM", "LZ", "A1", "A2", "A3", "BR" };

        string T(string az, string en) => En ? en : az;

        public static InfRegion Make(int k, bool en)
        {
            var g = new InfRegion { K = k, En = en };
            g.Build();
            return g;
        }

        public XZ W(double u, double v) => Sw ? new XZ(Sv * v, Su * u) : new XZ(Su * u, Sv * v);
        public UV Cc(double x, double z) => Sw ? new UV(z * Su, x * Sv) : new UV(x * Su, z * Sv);
        public double Ru(double v) => RU + RuA * Math.Sin(v * .012 + RuP) + RuB * Math.Sin(v * .031 + 1.3);

        void Build()
        {
            int k = K;
            R = new Rng(9001 + k * 7919); RB = new Rng(4242 + (long)k * 104729);
            D = InfNameGen.District(k); Biome = R.Pick(D.Biomes); Heavy = k % 5 == 0; Lv = Math.Min(1, (k - 1) / 40.0);
            string dn = T(D.N[0], D.N[1]);
            // ---------- names ----------
            var vN = InfNameGen.VillageK(k, 0, R); var hN = InfNameGen.VillageK(k, 1, R); var fN = InfNameGen.VillageK(k, 2, R);
            var htN = InfNameGen.Height(R, Biome); var opsN = InfData.OpNames[InfNameGen.OpOrder[(k - 1) % InfNameGen.OpOrder.Length]];
            var opR = R.Pick(new[] { new[] { "Gözətçi", "Lookout" }, new[] { "Qartal", "Eagle" }, new[] { "Daşlı", "Stony" }, new[] { "Ardıclı", "Juniper" }, new[] { "Sıldırım", "Sheer" }, new[] { "Qızıl", "Red" }, new[] { "Dumanlı", "Misty" } });
            var n = Names;
            n.V1n = T(vN[0], vN[1]); n.H2n = T(hN[0], hN[1]); n.HTn = T(htN[0], htN[1]); n.FMn = T(fN[0] + " ferması", fN[1] + " farm"); n.OPx = T(opR[0] + " qayası", opR[1] + " Rock");
            if (D.Rivers.Length > 0) { var rv = R.Pick(D.Rivers); n.RVn = T(rv[0], rv[1]); }
            n.Dn = dn; n.Ops = opsN;
            n.OpT = T("Əməliyyat «" + opsN[0] + "»", "Operation \"" + opsN[1] + "\"");
            // ---------- canonical layout ----------
            S = R.Next() < .5 ? 1 : -1;
            int s = S;
            UV U(double u, double v) => new UV(u, v);
            C["B"] = U(-215, s * R.J(70, 100));
            { double u = R.J(-62, -38); C["V1"] = U(u, -s * R.J(5, 30)); }
            { double u = R.J(125, 145); C["H2"] = U(u, s * R.J(10, 45)); }
            { double u = R.J(176, 198); C["HT"] = U(u, s * R.J(45, 75)); }
            { double u = R.J(-5, 20); C["DP"] = U(u, -s * R.J(128, 148)); }
            { double u = R.J(140, 160); C["AR"] = U(u, -s * R.J(160, 178)); }
            { double u = R.J(-82, -64); C["OP"] = U(u, s * R.J(158, 172)); }
            { double u = R.J(-132, -112); C["FM"] = U(u, -s * R.J(140, 160)); }
            C["LZ"] = U(-196, -s * R.J(40, 70));
            C["A1"] = U(-150, C["B"].v); C["A2"] = U(-150, C["V1"].v); C["A3"] = U(C["V1"].u - 48, C["V1"].v);
            RU = 58; RuA = R.J(14, 22); RuB = R.J(4, 8); RuP = R.J(0, 6.28);
            BRv = (C["V1"].v + C["H2"].v) / 2; C["BR"] = U(Ru(BRv), BRv);
            Sw = R.Next() < .5; Su = R.Next() < .5 ? 1 : -1; Sv = R.Next() < .5 ? 1 : -1;
            foreach (var q in CanonicalKeys) P[q] = W(C[q].u, C[q].v);
            // roads
            UV c(string q) => C[q];
            RdC = new[]
            {
                L(c("B").u, c("B").v, c("A1").u, c("A1").v, c("A2").u, c("A2").v, c("A3").u, c("A3").v, c("V1").u, c("V1").v, c("BR").u - 16, BRv, c("BR").u + 16, BRv, c("H2").u, c("H2").v, c("HT").u - 24, c("HT").v * .7),
                L(c("V1").u, c("V1").v, (c("V1").u + c("DP").u) / 2 + 8, (c("V1").v + c("DP").v) / 2, c("DP").u, c("DP").v),
                L(c("H2").u, c("H2").v, (c("H2").u + c("AR").u) / 2, (c("H2").v + c("AR").v) / 2 - s * 10, c("AR").u - 10, c("AR").v + s * 8),
                L(255, -s * 150, 200, -s * 120, 150, -s * 110, 110, -s * 80, c("H2").u - 6, c("H2").v - s * 20),
                L(c("FM").u, c("FM").v, (c("FM").u + c("LZ").u) / 2, (c("FM").v + c("LZ").v) / 2 + s * 8, c("LZ").u, c("LZ").v)
            };
            RD = RdC.Select(Lc => Lc.Select(p => { var w = W(p[0], p[1]); return new[] { w.x, w.z }; }).ToList()).ToArray();
            // sight lines
            HV = new XZ[3];
            for (int i = 0; i < 3; i++) { double a = i * 2.1 + R.Next(), r = 4 + R.Next() * 4; HV[i] = new XZ(P["V1"].x + Math.Cos(a) * r, P["V1"].z + Math.Sin(a) * r); }
            NEST = W(C["OP"].u + 4 * Math.Sign(C["V1"].u - C["OP"].u), C["OP"].v - s * 4);
            G1 = W(C["AR"].u - 7, C["AR"].v + s * 3); G2 = W(C["AR"].u + 8, C["AR"].v - s * 4); GR = W(C["AR"].u + 2, C["AR"].v - s * 16);
            SL = new List<double[][]>();
            foreach (var h in HV) SL.Add(new[] { new[] { NEST.x, NEST.z }, new[] { h.x, h.z } });
            foreach (var g in new[] { G1, G2, GR }) SL.Add(new[] { new[] { P["HT"].x, P["HT"].z }, new[] { g.x, g.z } });
            foreach (var uv in new[] { new[] { 200.0, -s * 120 }, new[] { 160.0, -s * 112 }, new[] { 125.0, -s * 90 } }) { var q = W(uv[0], uv[1]); SL.Add(new[] { new[] { P["HT"].x, P["HT"].z }, new[] { q.x, q.z } }); }
            // terrain
            O1 = R.Next() * 50; O2 = R.Next() * 50; O3 = R.Next() * 50; O4 = R.Next() * 50;
            BH = Biome == "mtn" ? 40 : Biome == "riv" ? 18 : 12; WL = BH + 0.2;
            Hills = new List<(UV, double, double)>
            {
                (C["HT"], Biome == "mtn" ? 22 : Biome == "riv" ? 16 : 10, 48),
                (C["OP"], Biome == "mtn" ? 16 : 12, 38),
                (C["AR"], Biome == "pln" ? 5 : 9, 40)
            };
            for (int i = 0; i < 5; i++)
            {
                double hu = R.J(-240, 240), hv = R.J(-240, 240);
                double a = Biome == "mtn" ? R.J(10, 26) : Biome == "riv" ? R.J(6, 14) : R.J(3, 8);
                double r = R.J(50, 110);
                Hills.Add((U(hu, hv), a, r));
            }
            FL = new List<(UV, double, double, double)>();
            foreach (var (q, r, kk) in new[] { ("B", 40.0, 1.0), ("V1", 62.0, .9), ("H2", 40.0, .9), ("DP", 20.0, .85), ("AR", 26.0, .8), ("FM", 28.0, .85), ("LZ", 20.0, 1.0), ("A1", 12.0, .7), ("A2", 12.0, .7) })
                FL.Add((C[q], r, kk, BaseH(C[q].u, C[q].v)));
            FLt = new List<(UV, double, double, double)> { (C["HT"], 13, .85, BaseH(C["HT"].u, C["HT"].v)), (C["OP"], 9, .9, BaseH(C["OP"].u, C["OP"].v)) };
            nestC = Cc(NEST.x, NEST.z); nestH = BaseH(nestC.u, nestC.v);
            EB = W(255, -s * 150);
            // landmarks
            Landmarks = new List<Landmark>
            {
                Lm("v1", n.V1n, "V1", 50, 12, T(dn + " rayonunda kənd. Evlərin çoxu uçulub, küçələrdə köhnə maşınlar qalıb.", "A village in " + dn + " district. Most houses are in ruins; old cars are left in the streets.")),
                Lm("h2", n.H2n, "H2", 32, 10, T("Yolun üstündə kiçik kənd.", "A small village on the road.")),
                Lm("ht", n.HTn, "HT", 24, 12, T("Ətrafa baxan yüksəklik: buradan yol və hər iki kənd görünür.", "A height overlooking the area: the road and both villages can be seen from here.")),
                Lm("op", n.OPx, "OP", 20, 12, T("Kəndə baxan sıldırım qaya.", "A steep rock overlooking the village.")),
                Lm("dp", T("Köhnə anbar", "Old depot"), "DP", 16, 9, T("Tərk edilmiş anbar binaları.", "Abandoned depot buildings.")),
                Lm("fm", n.FMn, "FM", 22, 9, T("Uçulmuş ferma və bağ.", "A ruined farm and orchard."))
            };
            if (n.RVn != null && Biome == "riv")
                Landmarks.Add(Lm("cay", n.RVn + T(" çayı", " river"), "BR", 18, 8, T(n.RVn + " çayı. Keçid yalnız körpüdəndir.", "The " + n.RVn + " river. The only crossing is the bridge.")));
            // region fields
            Name = n.V1n; OpTitle = n.OpT; Order = 1000 + k; Seed = 3000 + k * 13;
            Date = T(dn + " rayonu", dn + " district");
            double lat = D.Lat + (R.Next() - .5) * .08, lon = D.Lon + (R.Next() - .5) * .08;
            Coords = Fixed2(lat) + "°N " + Fixed2(lon) + "°E";
        }

        static List<double[]> L(params double[] a)
        {
            var o = new List<double[]>();
            for (int i = 0; i < a.Length; i += 2) o.Add(new[] { a[i], a[i + 1] });
            return o;
        }

        Landmark Lm(string id, string name, string at, double r, double h, string text) =>
            new Landmark { Id = id, Name = name, X = P[at].x, Z = P[at].z, R = r, H = h, Text = text };

        /// <summary>JS Number.prototype.toFixed(f): decimal rounding of the exact binary value, ties to the larger n.</summary>
        public static string Fixed2(double x) => ToFixed(x, 2);

        public static string ToFixed(double x, int f)
        {
            if (x < 0) return "-" + ToFixed(-x, f);
            long bits = BitConverter.DoubleToInt64Bits(x);
            int ex = (int)((bits >> 52) & 0x7FF); long man = bits & 0xFFFFFFFFFFFFFL;
            if (ex == 0) ex = 1; else man |= 1L << 52;
            ex -= 1075;                                         // x = man · 2^ex
            var scale = System.Numerics.BigInteger.Pow(10, f);
            System.Numerics.BigInteger n;
            if (ex >= 0) n = (new System.Numerics.BigInteger(man) << ex) * scale;
            else
            {
                var num = new System.Numerics.BigInteger(man) * scale; var den = System.Numerics.BigInteger.One << -ex;
                n = System.Numerics.BigInteger.DivRem(num, den, out var rem);
                if (rem * 2 >= den) n += 1;
            }
            string digits = n.ToString(CultureInfo.InvariantCulture).PadLeft(f + 1, '0');
            return f == 0 ? digits : digits.Substring(0, digits.Length - f) + "." + digits.Substring(digits.Length - f);
        }

        // ---------- terrain ----------
        public double BaseH(double u, double v)
        {
            string b = Biome;
            double h = BH + (b == "mtn" ? 14 : b == "riv" ? 8 : 6) * (Noise.Ki(u * .006 + O1, v * .006 + O2, 4) - .5) + (b == "pln" ? 2 : 3) * (Noise.Ki(u * .02 + O3, v * .02 + O4, 3) - .5) + 1.1 * (Noise.Zn(u * .02 + 3, v * .02) - .5);
            foreach (var (c, a, r) in Hills) h += Noise.Fi(u, v, c.u, c.v, r, a);
            if (b == "mtn") { double vc = 40 * Math.Sin(u * .008 + O1), d = Math.Abs(v - vc); h += 60 * Noise.Yt((d - 120) / 170) + 8 * Noise.Yt((d - 40) / 90) * (Noise.Ki(u * .01, v * .01 + O2, 3) - .3); }
            if (b == "riv") { double d = Math.Abs(u - Ru(v)); h = WL + 2.6 + .16 * Math.Max(0, d - 12) + (h - BH) * Math.Min(1, d / 50); }
            double e = Math.Max(Math.Abs(u), Math.Abs(v)) - 292;
            if (e > 0) h += e * (b == "mtn" ? .1 : .06) + (Noise.Ki(u * .006, v * .006, 3) - .42) * e * .14;
            return h;
        }

        public double HC(double u, double v)
        {
            double h = BaseH(u, v);
            foreach (var (c, r, k, t) in FL) h = Noise.Nn(h, u, v, c.u, c.v, r, t, k);
            foreach (var (c, r, k, t) in FLt) h = Noise.Nn(h, u, v, c.u, c.v, r, t, k);
            h = Noise.Nn(h, u, v, nestC.u, nestC.v, 6, nestH, .9);
            if (Biome == "riv") { double d = Math.Abs(u - Ru(v)); if (d < 10) h = Math.Min(h, WL - 1.1 + Math.Max(0, d - 4.5) * .62); }
            return h;
        }

        public double RoadDist(double x, double z) { double d = 1e9; foreach (var Lr in RD) d = Math.Min(d, Noise.Seg(x, z, Lr)); return d; }
        public bool Road(double x, double z) => RoadDist(x, z) < 3.4;
        public bool Sight(double x, double z, double w = 8) => SL.Any(q => Noise.Seg(x, z, q) < w);

        public double Height(double x, double z)
        {
            var c = Cc(x, z);
            double h = HC(c.u, c.v), rd = RoadDist(x, z);
            if (rd < 7) h -= 1.1 * (Noise.Zn(x * .02 + 7, z * .02) - .5) * (1 - Noise.Sm(rd / 7));
            return h;
        }

        public bool HasWater => Biome == "riv";
        public bool IsWater(double x, double z) { if (!HasWater) return false; var c = Cc(x, z); return Math.Abs(c.u - Ru(c.v)) < 6; }

        bool Near(double x, double z, string at, double r) => Noise.G(x - P[at].x, z - P[at].z) < r;
        public bool NoRock(double x, double z) => Road(x, z) || Near(x, z, "B", 50) || Near(x, z, "V1", 60) || Near(x, z, "H2", 40) || Near(x, z, "LZ", 22) || Near(x, z, "FM", 28) || Near(x, z, "DP", 20);
        public bool NoGrass(double x, double z) => Road(x, z) || Near(x, z, "LZ", 9) || Noise.G(x - NEST.x, z - NEST.z) < 8;

        public static readonly Dictionary<string, (string a, string b, string c, double rockSlope, string rockA, string rockB)> Palette = new Dictionary<string, (string, string, string, double, string, string)>
        {
            { "mtn", ("#55683a", "#617040", "#4a5e34", .62, "#8a857c", "#66625b") },
            { "pln", ("#7b7c45", "#8a8550", "#6c7040", .8, "#8f877a", "#6d665c") },
            { "riv", ("#5d7038", "#6a783f", "#526433", .72, "#8a837a", "#69635c") }
        };

        public (double y, double k) Backdrop => Biome == "mtn" ? (30.0, 1.5) : Biome == "riv" ? (16.0, 1.1) : (-4.0, .6);
        public (int craters, int wrecks, double burning, int ruinFires, int rubble, double burnt, double intensity) War =>
            (Biome == "pln" ? 60 : 40, 3, .25, Biome == "pln" ? 2 : 1, Biome == "pln" ? 40 : 26, .1, .5);
    }
}
