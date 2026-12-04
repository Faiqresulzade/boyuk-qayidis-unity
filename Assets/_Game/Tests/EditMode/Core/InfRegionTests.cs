// Endless-region generator (Faz 10, part 1: names, layout, terrain) vs the old game:
// vectors/inf_region.json (tools/export/vectors_inf.js), vectors/inf_names.json, inf/expected_{az,en}.json.
using System;
using System.Linq;
using BQ.Core.Inf;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class InfRegionTests
    {
        static JToken V => _v ??= TestData.Json("vectors/inf_region.json");
        static JToken _v;
        const double Eps = 1e-9, EpsH = 1e-6;

        [Test]
        public void Noise_AndRng_AsOldGame()
        {
            var n = V["noise"];
            var r = new Rng(12345);
            foreach (var x in (JArray)n["rng12345"]) Assert.AreEqual((double)x, r.Next(), 0);
            foreach (var p in (JArray)n["zn"]) Assert.AreEqual((double)p[2], Noise.Zn((double)p[0], (double)p[1]), Eps, p.ToString());
            foreach (var p in (JArray)n["ki3"]) Assert.AreEqual((double)p[2], Noise.Ki((double)p[0], (double)p[1]), Eps, p.ToString());
            foreach (var p in (JArray)n["ki4"]) Assert.AreEqual((double)p[2], Noise.Ki((double)p[0], (double)p[1], 4), Eps, p.ToString());
            foreach (var p in (JArray)n["fi"]) Assert.AreEqual((double)p[6], Noise.Fi((double)p[0], (double)p[1], (double)p[2], (double)p[3], (double)p[4], (double)p[5]), Eps);
            foreach (var p in (JArray)n["Nn"]) Assert.AreEqual((double)p[8], Noise.Nn((double)p[0], (double)p[1], (double)p[2], (double)p[3], (double)p[4], (double)p[5], (double)p[6], (double)p[7]), Eps);
        }

        [Test]
        public void Names_Tables_AsOldGame()
        {
            var v = TestData.Json("vectors/inf_names.json");
            var ivl = (JArray)v["IVL"];
            Assert.AreEqual(ivl.Count, InfNameGen.Villages.Length);
            for (int i = 0; i < ivl.Count; i++)
            {
                Assert.AreEqual((string)ivl[i][0], InfNameGen.Villages[i][0], "az " + i);
                Assert.AreEqual((string)ivl[i][1], InfNameGen.Villages[i][1], "en " + i);
            }
            CollectionAssert.AreEqual(((JArray)v["IOPO"]).Select(x => (int)x).ToArray(), InfNameGen.OpOrder);
            var dist = (JArray)v["dist"];
            for (int i = 0; i < dist.Count; i++) Assert.AreEqual((string)dist[i], InfNameGen.District(i + 1).Id, "n=" + (i + 1));
        }

        static void Pt(JToken j, XZ p, string tag) { Assert.AreEqual((double)j["x"], p.x, Eps, tag + ".x"); Assert.AreEqual((double)j["z"], p.z, Eps, tag + ".z"); }

        [Test]
        public void Regions_Layout_AsOldGame([Values("az", "en")] string lang)
        {
            foreach (var r in (JArray)V["regions"][lang])
            {
                int k = (int)r["k"]; string t = lang + " r" + k;
                var g = InfRegion.Make(k, lang == "en");
                Assert.AreEqual((string)r["biome"], g.Biome, t);
                Assert.AreEqual((string)r["district"], g.D.Id, t);
                Assert.AreEqual((string)r["name"], g.Name, t);
                Assert.AreEqual((string)r["opTitle"], g.OpTitle, t);
                Assert.AreEqual((string)r["coords"], g.Coords, t);
                var nm = r["names"];
                Assert.AreEqual((string)nm["V1n"], g.Names.V1n, t); Assert.AreEqual((string)nm["H2n"], g.Names.H2n, t);
                Assert.AreEqual((string)nm["HTn"], g.Names.HTn, t); Assert.AreEqual((string)nm["FMn"], g.Names.FMn, t);
                Assert.AreEqual((string)nm["OPx"], g.Names.OPx, t); Assert.AreEqual((string)nm["RVn"], g.Names.RVn, t);
                Assert.AreEqual((string)nm["dn"], g.Names.Dn, t); Assert.AreEqual((string)nm["opT"], g.Names.OpT, t);
                foreach (var q in InfRegion.CanonicalKeys)
                {
                    Assert.AreEqual((double)r["C"][q]["u"], g.C[q].u, Eps, t + " C." + q);
                    Assert.AreEqual((double)r["C"][q]["v"], g.C[q].v, Eps, t + " C." + q);
                    Pt(r["P"][q], g.P[q], t + " P." + q);
                }
                Assert.AreEqual((double)r["C"]["ruA"], g.RuA, Eps); Assert.AreEqual((double)r["C"]["ruP"], g.RuP, Eps);
                for (int i = 0; i < 3; i++) Pt(r["HV"][i], g.HV[i], t + " HV" + i);
                Pt(r["NEST"], g.NEST, t + " NEST"); Pt(r["G1"], g.G1, t + " G1"); Pt(r["G2"], g.G2, t + " G2"); Pt(r["GR"], g.GR, t + " GR"); Pt(r["EB"], g.EB, t + " EB");
                var rd = (JArray)r["RD"];
                Assert.AreEqual(rd.Count, g.RD.Length, t);
                for (int i = 0; i < rd.Count; i++)
                {
                    Assert.AreEqual(rd[i].Count(), g.RD[i].Count, t + " RD" + i);
                    for (int j = 0; j < g.RD[i].Count; j++) { Assert.AreEqual((double)rd[i][j][0], g.RD[i][j][0], Eps); Assert.AreEqual((double)rd[i][j][1], g.RD[i][j][1], Eps); }
                }
            }
        }

        [Test]
        public void Regions_Terrain_AsOldGame([Values("az", "en")] string lang)
        {
            int n = 0;
            foreach (var r in (JArray)V["regions"][lang])
            {
                int k = (int)r["k"]; string t = lang + " r" + k;
                var g = InfRegion.Make(k, lang == "en");
                var h = (JArray)r["h"]; var w = r["water"] as JArray;
                Assert.AreEqual(w != null, g.HasWater, t);
                for (int i = 0; i <= 20; i++)
                    for (int j = 0; j <= 20; j++)
                    {
                        double x = -300 + 30 * j, z = -300 + 30 * i;
                        Assert.AreEqual((double)h[i][j], g.Height(x, z), EpsH, t + " h(" + x + "," + z + ")");
                        if (w != null) Assert.AreEqual((int)w[i][j] == 1, g.IsWater(x, z), t + " water(" + x + "," + z + ")");
                        n++;
                    }
                foreach (var l in (JArray)r["lmH"])
                {
                    var lm = g.Landmarks.First(q => q.Id == (string)l[0]);
                    Assert.AreEqual((double)l[1], g.Height(lm.X, lm.Z), EpsH, t + " lm " + l[0]);
                }
                foreach (var q in (JArray)r["noRock"]) Assert.AreEqual((bool)q[2], g.NoRock((double)q[0], (double)q[1]), t + " noRock");
            }
            Assert.AreEqual(30 * 441, n);
        }

        [Test]
        public void Regions_Fields_AsExpectedExport([Values("az", "en")] string lang)
        {
            foreach (var r in (JArray)TestData.Json("inf/expected_" + lang + ".json")["regions"])
            {
                int k = (int)r["infK"]; string t = lang + " r" + k;
                var g = InfRegion.Make(k, lang == "en");
                Assert.AreEqual("r" + k, (string)r["id"]);
                Assert.AreEqual((string)r["infBiome"], g.Biome, t); Assert.AreEqual((string)r["infDistrict"], g.D.Id, t);
                Assert.AreEqual((bool)r["heavy"], g.Heavy, t);
                Assert.AreEqual((string)r["name"], g.Name, t); Assert.AreEqual((string)r["opTitle"], g.OpTitle, t);
                Assert.AreEqual((int)r["order"], g.Order, t); Assert.AreEqual((string)r["date"], g.Date, t);
                Assert.AreEqual((string)r["coords"], g.Coords, t); Assert.AreEqual((int)r["seed"], g.Seed, t);
                Assert.AreEqual((double)r["backdrop"]["y"], g.Backdrop.y, t); Assert.AreEqual((double)r["backdrop"]["k"], g.Backdrop.k, t);
                var war = r["war"]; var gw = g.War;
                Assert.AreEqual((int)war["craters"], gw.craters, t); Assert.AreEqual((int)war["rubble"], gw.rubble, t); Assert.AreEqual((int)war["ruinFires"], gw.ruinFires, t);
                var pal = r["terrain"]["palette"]; var gp = InfRegion.Palette[g.Biome];
                Assert.AreEqual((string)pal["grassA"], gp.a, t); Assert.AreEqual((double)pal["rockSlope"], gp.rockSlope, t); Assert.AreEqual((string)pal["rockB"], gp.rockB, t);
                var lms = (JArray)r["landmarks"];
                Assert.AreEqual(lms.Count, g.Landmarks.Count, t);
                for (int i = 0; i < lms.Count; i++)
                {
                    var a = lms[i]; var b = g.Landmarks[i];
                    Assert.AreEqual((string)a["id"], b.Id, t); Assert.AreEqual((string)a["name"], b.Name, t); Assert.AreEqual((string)a["text"], b.Text, t);
                    Assert.AreEqual((double)a["x"], b.X, 1e-4, t + " " + b.Id); Assert.AreEqual((double)a["z"], b.Z, 1e-4, t + " " + b.Id);
                    Assert.AreEqual((double)a["r"], b.R, t); Assert.AreEqual((double)a["h"], b.H, t);
                }
            }
        }

        [Test]
        public void ToFixed_AsJs()
        {
            Assert.AreEqual("39.09", InfRegion.ToFixed(39.085, 2));   // 39.085 is 39.08500000000000085… in binary
            Assert.AreEqual("0.13", InfRegion.ToFixed(0.125, 2));     // exact tie → larger n
            Assert.AreEqual("1.00", InfRegion.ToFixed(0.999, 2));
            Assert.AreEqual("-2.50", InfRegion.ToFixed(-2.5, 2));
        }
    }
}
