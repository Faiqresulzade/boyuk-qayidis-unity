// Economy rules vs the old game (tools/export/vectors_econ.js → vectors/economy.json, tables/weapons_az.json __SH).
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class EconomyTests
    {
        static JToken V => TestData.Json("vectors/economy.json");
        static JToken SH => TestData.Json("tables/weapons_az.json")["__SH"];

        [Test]
        public void Constants_AsShopTable()
        {
            var sh = SH;
            CollectionAssert.AreEqual(((JArray)sh["UPC"]).Select(x => (int)x).ToArray(), Economy.UpgradeCost);
            Assert.AreEqual((int)sh["AD"], Economy.ShopAdCoins);
            Assert.AreEqual((int)sh["CD"], Economy.ShopAdCooldownMs);
            foreach (var p in ((JObject)sh["WIN"]).Properties()) Assert.AreEqual((int)p.Value, Economy.WinCoinsBy[p.Name], p.Name);
            foreach (var p in ((JObject)sh["KILL"]).Properties()) Assert.AreEqual((int)p.Value, Economy.KillCoins(p.Name), p.Name);
            foreach (var p in ((JObject)sh["V"]).Properties()) Assert.AreEqual((int)p.Value["p"], Economy.VehiclePrice, p.Name);
        }

        [Test]
        public void InfFactor_AsOldGame()
        {
            int n = 0;
            foreach (var r in (JArray)V["inf"])
            {
                if (r["campaign"] != null) { Assert.AreEqual((double)r["campaign"], Economy.InfFactor(false, 0, false, null), 1e-9); continue; }
                int k = (int)r["infK"]; bool heavy = (bool)r["heavy"];
                Assert.AreEqual((double)r["main"], Economy.InfFactor(true, k, heavy, null), 1e-9, "main k=" + k);
                foreach (var m in (JArray)r["mids"])
                    Assert.AreEqual((double)m[1], Economy.InfFactor(true, k, heavy, (string)m[0]), 1e-9, k + " " + m[0]);
                n++;
            }
            Assert.Greater(n, 30);
        }

        [Test]
        public void NewShop_AsOldGame()
        {
            foreach (var s in (JArray)V["shops"])
            {
                var (c, own) = Economy.NewShop((int)s["done"], (int)s["lvl"]);
                string tag = s.ToString(Newtonsoft.Json.Formatting.None);
                Assert.AreEqual((int)s["c"], c, tag);
                CollectionAssert.AreEqual(((JArray)s["own"]).Select(x => (string)x).ToList(), own, tag);
                CollectionAssert.AreEqual(((JArray)s["eq"]).Select(x => (string)x).ToList(), own, tag);
            }
        }

        [Test]
        public void Formulas_Examples()
        {
            Assert.AreEqual(180, Economy.WinCoins("normal", 1));
            Assert.AreEqual(Js.RoundInt(260 * 2.24), Economy.WinCoins("hard", 2.24));
            // 600 s on hard, campaign: 5000 + 1800·2 + 3000
            Assert.AreEqual(11600, Economy.VictoryScore(5000, 600, "hard", 1));
            Assert.AreEqual(Js.RoundInt((1200 + 0 + 1000) * 1.12), Economy.VictoryScore(1200, 3000, "normal", 1.12));
            Assert.AreEqual(4800, Economy.VictoryScore(0, 0.4, "easy", 1));
            Assert.AreEqual(0, Economy.AddCoins(5, -10));
            Assert.AreEqual(8, Economy.AddCoins(5, 2.5));
            Assert.AreEqual(150, Economy.UpgradePrice(0));
            Assert.AreEqual(1200, Economy.UpgradePrice(4));
            Assert.AreEqual(-1, Economy.UpgradePrice(5));
        }
    }
}
