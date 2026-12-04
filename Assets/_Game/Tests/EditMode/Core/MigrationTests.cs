// Migration from the old game's localStorage (Q5): lossless copy, legacy fixes, rank conversion (__rkMig vectors).
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class MigrationTests
    {
        static List<Rank> Ranks_() => ((JArray)TestData.Json("tables/ranks_az.json")["__RK"])
            .Select(r => new Rank { Name = (string)r[0], Xp = (int)r[1], Reward = (string)r[2] }).ToList();
        static JToken Mig => TestData.Json("vectors/rkmig.json");
        static int[] Ints(JToken a) => ((JArray)a).Select(x => (int)x).ToArray();

        static MigrationResult Run(Dictionary<string, string> old) =>
            Migration.FromOld(old, Ranks_(), Ints(Mig["RKO"]), Ints(Mig["RKOM"]));

        [Test]
        public void RankMigration_MatchesOldGame()
        {
            var ranks = Ranks_(); var rko = Ints(Mig["RKO"]); var rkom = Ints(Mig["RKOM"]);
            foreach (var c in (JArray)Mig["cases"]) Assert.AreEqual((int)c[1], BQ.Core.Ranks.MigrateOldXp((int)c[0], rko, rkom, ranks), "xp " + c[0]);
        }

        [Test]
        public void RealProfile_IsCopiedLosslessly()
        {
            var old = ((JObject)TestData.Json("save/localStorage_after.json")).Properties().ToDictionary(p => p.Name, p => (string)p.Value);
            var r = Run(old);
            foreach (var kv in old)
            {
                if (!kv.Key.StartsWith("bq_")) { Assert.IsFalse(r.Save.Has(kv.Key), kv.Key); continue; }
                Assert.AreEqual(kv.Value, r.Save.Get(kv.Key), kv.Key);
            }
            Assert.AreEqual(766, r.Coins);
            Assert.AreEqual(2, r.MapsDone);          // murovdag, mercanli
            Assert.AreEqual(4, r.KeysDone);
            Assert.AreEqual(0, r.RankLevel);
            Assert.AreEqual(1, r.SkinsOwned);
            Assert.IsNull(r.OldRankXp);
            var back = SaveStore.Deserialize(r.Save.Serialize());
            CollectionAssert.AreEqual(r.Save.Keys.ToList(), back.Keys.ToList());
            foreach (var k in back.Keys) Assert.AreEqual(r.Save.Get(k), back.Get(k));
        }

        [Test]
        public void Legacy_Shusha_And_OldRank_And_BadCoins()
        {
            var r = Run(new Dictionary<string, string>
            {
                { "bq_shusha", "true" }, { "bq_done", "{\"murovdag\":true,\"murovdag:yargan\":0}" },
                { "bq_rank", "{\"xp\":3500}" }, { "bq_shop", "{\"v\":1,\"c\":-40,\"own\":{\"svd\":1,\"pkm\":0},\"veh\":{\"heli\":1}}" },
                { "bq_room:abc", "{}" }, { "firebase:x", "1" },
            });
            CollectionAssert.AreEquivalent(new[] { "murovdag", "shusha" }, r.Save.DoneKeys());
            Assert.IsFalse(r.Save.Has("bq_shusha"));
            Assert.IsFalse(r.Save.Has("bq_room:abc"));
            Assert.AreEqual(2, r.MapsDone);
            Assert.AreEqual(3500, r.OldRankXp);
            int expect = ((JArray)Mig["cases"]).Where(c => (int)c[0] == 3500).Select(c => (int)c[1]).DefaultIfEmpty(-1).First();
            if (expect >= 0) Assert.AreEqual(expect, r.RankXp);
            Assert.AreEqual(2, (int)((JObject)r.Save.GetJson("bq_rank"))["v"]);
            Assert.AreEqual(0, r.Coins);
            Assert.AreEqual(1, r.WeaponsOwned);
            Assert.AreEqual(1, r.VehiclesOwned);
        }
    }
}
