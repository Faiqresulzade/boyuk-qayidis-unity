// Parity tests: BQ.Core must give exactly what the old game (2.9.16) computes. Expected values come from the old
// game's own functions (tools/export/vectors.js, formulas/*.js) — see data/export/vectors/ and audio/vo_lines.json.
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class CoreParityTests
    {
        const double Eps = 1e-9;

        static Dictionary<string, EnemyStats> Yg()
        {
            var yg = (JObject)TestData.Json("tables/enemies_az.json")["yg"];
            return yg.Properties().ToDictionary(p => p.Name, p => new EnemyStats
            {
                Name = (string)p.Value["name"], Acc = (double)p.Value["acc"], Dmg = (double)p.Value["dmg"],
                React = (double)p.Value["react"], Detect = (double)p.Value["detect"], Hp = (double)p.Value["hp"],
                Atk = p.Value["atk"] != null ? (double)p.Value["atk"] : 0,
            });
        }

        [Test]
        public void JsRound_HalvesGoUp()
        {
            Assert.AreEqual(3, Js.Round(2.5));
            Assert.AreEqual(-2, Js.Round(-2.5));
            Assert.AreEqual(1, Js.Round(0.5));
            Assert.AreEqual(0, Js.Round(-0.5));   // JS gives -0, equal to 0
            Assert.AreEqual(1, Js.Round(1.4999999));
            Assert.AreEqual(2, Js.Round(1.5));
        }

        [Test]
        public void VoKey_AllRadioLines()
        {
            var lines = (JArray)TestData.Json("audio/vo_lines.json");
            Assert.AreEqual(256, lines.Count);
            int withDotI = 0;
            foreach (var l in lines)
            {
                string text = (string)l["text"];
                if (text.Contains("İ")) withDotI++;
                Assert.AreEqual((string)l["k"], VoKey.Of(text), text);
            }
            Assert.Greater(withDotI, 0, "test set must contain the Azerbaijani 'İ' case");
        }

        [Test]
        public void Difficulty_MatchesOldGame()
        {
            var yg = Yg();
            var cases = (JArray)TestData.Json("vectors/difficulty.json");
            Assert.Greater(cases.Count, 500);
            foreach (var c in cases)
            {
                var ctx = new DifficultyContext
                {
                    DiffKey = (string)c["diff"], MapId = (string)c["map"], MapOrder = (int)c["order"],
                    NewPlayerLevel = (int)c["nb"], Coop = (bool)c["coop"],
                };
                var got = Difficulty.Resolve(yg, ctx);
                var r = c["r"];
                string where = c.ToString(Newtonsoft.Json.Formatting.None);
                Assert.AreEqual((double)r["acc"], got.Acc, Eps, where);
                Assert.AreEqual((double)r["dmg"], got.Dmg, Eps, where);
                Assert.AreEqual((double)r["react"], got.React, Eps, where);
                Assert.AreEqual((double)r["detect"], got.Detect, Eps, where);
                Assert.AreEqual((double)r["hp"], got.Hp, Eps, where);
                Assert.AreEqual((double)r["atk"], got.Atk, Eps, where);
            }
        }

        [Test]
        public void Squad_Waves_More_MatchOldGame()
        {
            var cases = (JArray)TestData.Json("vectors/squad.json");
            foreach (var c in cases)
            {
                string kind = (string)c["kind"];
                int n = (int)c["n"];
                var ctx = new DifficultyContext
                {
                    DiffKey = (string)c["diff"], Coop = (bool)c["coop"], NewPlayerLevel = (int)c["nb"],
                    Heli = kind == "heli", Tank = kind == "tank", Uav = kind == "uav", Variant = kind == "sniper" ? "sniper" : "std",
                    SquadSize = Difficulty.SquadSize(n <= 4 ? n : 4, n > 4 ? n : 0),
                };
                string where = c.ToString(Newtonsoft.Json.Formatting.None);
                Assert.AreEqual((double)c["sqF"], Difficulty.SquadFactor(ctx), Eps, where);
                foreach (var w in (JArray)c["wv"]) Assert.AreEqual((int)w[1], Difficulty.Wave((int)w[0], ctx), where);
                foreach (var m in (JArray)c["more"]) Assert.AreEqual((int)m[1], Difficulty.ExtraSoldiers((int)m[0], ctx), where);
            }
        }

        [Test]
        public void Ranks_MatchOldGame()
        {
            var rk = ((JArray)TestData.Json("tables/ranks_az.json")["__RK"])
                .Select(r => new Rank { Name = (string)r[0], Xp = (int)r[1], Reward = (string)r[2] }).ToList();
            Assert.AreEqual(19, rk.Count);
            foreach (var v in (JArray)TestData.Json("vectors/ranks.json"))
                Assert.AreEqual((int)v[1], Ranks.Level(rk, (int)v[0]), "xp " + v[0]);
        }

        [Test]
        public void Upgrades_MatchOldGame()
        {
            var j = TestData.Json("vectors/upgrades.json");
            var bases = (JObject)j["base"];
            foreach (var c in (JArray)j["cases"])
            {
                var u = ((JArray)c["u"]).Select(x => (int)x).ToArray();
                foreach (var p in bases.Properties())
                {
                    var b = p.Value;
                    var ws = new WeaponStats
                    {
                        Id = p.Name, Dmg = (double)b["dmg"], MagSize = (int)b["magSize"], Hip = (double)b["hip"],
                        Ads = (double)b["ads"], Recoil = (double)b["recoil"], Reload = (double)b["reload"],
                    };
                    var got = Upgrades.Apply(ws, u);
                    var e = c[p.Name];
                    string where = p.Name + " " + string.Join(",", u);
                    Assert.AreEqual((double)e["dmg"], got.Dmg, Eps, where);
                    Assert.AreEqual((int)e["magSize"], got.MagSize, where);
                    Assert.AreEqual((double)e["hip"], got.Hip, Eps, where);
                    Assert.AreEqual((double)e["ads"], got.Ads, Eps, where);
                    Assert.AreEqual((double)e["recoil"], got.Recoil, Eps, where);
                    Assert.AreEqual((double)e["reload"], got.Reload, Eps, where);
                }
            }
        }
    }
}
