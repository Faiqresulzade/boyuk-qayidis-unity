// Unlock rules vs the old game (tools/export/vectors_progress.js: 60 profiles × every map and mission).
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class ProgressTests
    {
        static ProgressRules Rules(JToken v) => new ProgressRules(((JArray)v["maps"]).Select(m => new MapRule
        {
            Id = (string)m["id"], CampaignIndex = (int)m["campaignIndex"], Special = (bool)m["special"], Inf = (bool)m["inf"],
            Xt = (bool)m["xt"], Zr = (bool)m["zr"], Jet = (bool)m["jet"], Br = (bool)m["br"], Heli = (bool)m["heli"],
            Tank = (bool)m["tank"], Uav = (bool)m["uav"],
            Sides = ((JArray)m["sides"]).Select(x => (string)x).ToList(), Missions = ((JArray)m["q3"]).Select(x => (string)x).ToList(),
        }));

        static string S(Status s) => s == Status.Done ? "done" : s == Status.Open ? "open" : "locked";

        [Test]
        public void SixtyProfiles_EveryMapAndMission()
        {
            var v = TestData.Json("vectors/progress.json");
            var rules = Rules(v);
            CollectionAssert.AreEqual(((JArray)v["order"]).Select(x => (string)x).ToList(), rules.Campaign.Select(m => m.Id).ToList());
            int checks = 0;
            foreach (var p in (JArray)v["profiles"])
            {
                var done = ProgressRules.EffectiveDone(((JObject)p["done"]).Properties().Where(x => (bool)x.Value).Select(x => x.Name), (bool)p["legacyShusha"]);
                foreach (var s in ((JObject)p["s0"]).Properties())
                {
                    Assert.AreEqual((string)s.Value, S(rules.MapStatus(rules.Map(s.Name), done)), "S0 " + s.Name); checks++;
                }
                foreach (var x in ((JObject)p["px"]).Properties())
                {
                    var parts = x.Name.Split('|');
                    Assert.AreEqual((string)x.Value, S(rules.Mission(rules.Map(parts[0]), parts[1], done)), "Px " + x.Name); checks++;
                }
                Assert.AreEqual(p["aw"].Type == JTokenType.Null ? null : (string)p["aw"], rules.FirstOpen(done));
                foreach (var x in ((JObject)p["v6"]).Properties())
                    Assert.AreEqual((string)x.Value, rules.NextMission(rules.Map(x.Name), done), "V6 " + x.Name);
            }
            Assert.Greater(checks, 7000);
        }
    }
}
