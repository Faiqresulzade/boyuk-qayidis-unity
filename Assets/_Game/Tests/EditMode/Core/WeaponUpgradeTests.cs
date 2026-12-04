// Upgraded weapon stats vs the old game's __shopStats (vectors/shopstats.json: 40 random upgrade sets, 25 weapons).
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class WeaponUpgradeTests
    {
        static WeaponStats W(JToken o) => new WeaponStats
        {
            Id = (string)o["id"], Name = (string)o["name"], Dmg = (double)o["dmg"], Hip = (double)o["hip"], Ads = (double)o["ads"], Recoil = (double)o["recoil"], Reload = (double)o["reload"],
            Rate = (double)o["rate"], MagSize = (int)o["magSize"], ReserveMax = (int)o["reserveMax"], Noise = (int)o["noise"]
        };

        static void Same(JToken e, WeaponStats a, string t)
        {
            Assert.AreEqual((double)e["dmg"], a.Dmg, 1e-12, t + " dmg"); Assert.AreEqual((int)e["magSize"], a.MagSize, t + " mag");
            Assert.AreEqual((double)e["hip"], a.Hip, 1e-15, t + " hip"); Assert.AreEqual((double)e["ads"], a.Ads, 1e-15, t + " ads");
            Assert.AreEqual((double)e["recoil"], a.Recoil, 1e-15, t + " recoil"); Assert.AreEqual((double)e["reload"], a.Reload, 1e-12, t + " reload");
            Assert.AreEqual((double)e["rate"], a.Rate, 0, t + " rate"); Assert.AreEqual((int)e["reserveMax"], a.ReserveMax, t + " reserve");
            Assert.AreEqual((int)e["noise"], a.Noise, t + " noise"); Assert.AreEqual((string)e["name"], a.Name, t + " name");
        }

        [Test]
        public void ShopStats_AsOldGame()
        {
            var tab = TestData.Json("tables/weapons_az.json");
            var rifle = W(tab["Hr"][0]); var pistol = W(tab["Hr"][1]);
            var z = tab["__ZAF"];
            var zaf = new WeaponStats { Noise = (int)z["noise"], MagSize = (int)z["magSize"], ReserveMax = (int)z["reserveMax"], Rate = (double)z["rate"], Dmg = (double)z["dmg"], Hip = (double)z["hip"], Ads = (double)z["ads"], Recoil = (double)z["recoil"], Reload = (double)z["reload"] };
            string zafName = (string)tab["__SL"]["names"]["zafar"];
            var pws = ((JObject)tab["PWS"]).Properties().ToDictionary(p => p.Name, p => W(p.Value));
            int n = 0;
            foreach (var c in (JArray)TestData.Json("vectors/shopstats.json"))
            {
                var up = ((JObject)c["up"]).Properties().ToDictionary(p => p.Name, p => p.Value.Select(x => (int)x).ToArray());
                up.TryGetValue("rifle", out var ur);
                Same(c["hr"][0], WeaponUpgrades.Apply(rifle, ur), "rifle #" + n);
                Same(c["hr"][1], WeaponUpgrades.Pistol(pistol, zaf, zafName, (string)c["pi"], (bool)c["ownZafar"], up), "pistol #" + n);
                foreach (var p in ((JObject)c["pw"]).Properties()) { up.TryGetValue(p.Name, out var u); Same(p.Value, WeaponUpgrades.Apply(pws[p.Name], u), p.Name + " #" + n); }
                n++;
            }
            Assert.AreEqual(40, n);
        }
    }
}
